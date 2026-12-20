// Aubelia Online — Audit pilote Blueprint Z1 (RTX 3050), 2026-12-17.
// Complète AuditPerfRtx3050 (textures/snapshot) par le contrat du
// blueprint : <= 420 draw calls par scène séparée, 1 lumière
// directionnelle Soft, points/spots LightShadows.None, ombres 70 m,
// horizon LOD sans colliders, BatchingStatic + instancing.
//
// Estimation statique éditeur seulement : le verdict 60 fps se fait
// au Profiler en Play sur le PC de Dave, jamais prétendu ici.
//
// Correctif 2026-12-17 (audit réel Dave 12 h 13 : 2970 draw calls
// estimés / 420, 2837 renderers LOD0, 4,17 M triangles, 65
// matériaux, BatchingStatic 2683/2837, 2703 lanceurs d'ombre) :
// l'ancienne estimation additionnait les slots matériaux bruts,
// comme si aucun regroupement n'existait. Elle ignorait le static
// batching (les renderers BatchingStatic se combinent par matériau)
// et l'instancing (même mesh + même matériau = 1 draw), d'où un
// verdict faussement catastrophique. Les triangles et les lanceurs
// d'ombre, eux, étaient réels et restent signalés tels quels.
//
// Modèle d'estimation (hypothèses explicites, voir rapport) :
// - BatchingStatic (MeshRenderer) : 1 draw par matériau batché
//   (par lightmap si lightmappé), + 1 draw d'ombre par matériau
//   si au moins un membre projette. Plancher : le découpage en
//   chunks quand la géométrie combinée dépasse la limite de
//   sommets d'un mesh combiné n'est pas modélisé.
// - Instancing (non statique, matériau enableInstancing,
//   MeshRenderer) : 1 draw par (mesh, matériau, sous-mesh),
//   découpé par tranches de 1023 instances (limite GPU instancing).
// - Reste (skinned, particules, trails, sprites, matériaux sans
//   instancing, property blocks...) : 1 draw par slot matériau.
// - Passe ombre estimée séparément, même regroupement appliqué
//   aux seuls lanceurs (shadowCastingMode != Off ; ShadowsOnly
//   ne compte qu'en ombre, pas en scène).
// - Plafond blueprint 420 : hypothèse = draws FRAME de la passe
//   scène seulement, hors passe ombre, hors UI/post-traitement/
//   depth prepass. L'estimation compte tous les LOD0 actifs sans
//   frustum/occlusion culling ni distance d'ombre : c'est un
//   plafond avant culling, pas le draw count d'une frame réelle.
//   Dépasser 420 ici ne prouve pas un dépassement en Play ;
//   passer sous 420 ici ne prouve pas le 60 fps.
// - SRP Batcher non modélisé : il réduit les setpass calls, pas
//   les draw calls, donc hors périmètre de ce plafond.
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor.SceneManagement;

namespace Aubelia.Blueprint.Editor
{
    public static class AuditPiloteZ1Rtx3050
    {
        const int PlafondDrawsScene = 420;
        const int InstancesParDraw = 1023;

        // Statistiques par racine top-level (transform.root).
        // DrawsScene/DrawsOmbre sont des draws ATTRIBUÉS : le draw
        // d'un groupe partagé est réparti également entre ses
        // membres, donc la somme des racines = total estimé.
        sealed class StatsRacine
        {
            public string Nom;
            public int Renderers;
            public int LanceursOmbre;
            public int SlotsBruts;
            public long Triangles;
            public long TrianglesOmbre;
            public double DrawsScene;
            public double DrawsOmbre;
        }

        const string CheminSceneZ1 =
            "Assets/Scenes/PortComplet/T4ValDeGivre.unity";

        [MenuItem("Aubelia/Blueprint/Audit pilote Z1 (RTX 3050)")]
        public static void Auditer()
        {
            // V11 : ouvrir/vérifier la scène Z1 comme les autres
            // menus Blueprint (avant, l'audit mesurait la scène
            // ouverte, quelle qu'elle soit).
            var active = EditorSceneManager.GetActiveScene();
            if (active.path != CheminSceneZ1)
            {
                if (!EditorSceneManager
                        .SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                EditorSceneManager.OpenScene(CheminSceneZ1);
            }
            var scene = EditorSceneManager.GetActiveScene();

            // Asset URP courant LU (jamais muté par l'audit) :
            // shadowDistance/cascades/SRP Batcher du verdict.
            var urp = GraphicsSettings.currentRenderPipeline
                as UniversalRenderPipelineAsset;
            bool srpBatcher = urp != null && urp.useSRPBatcher;
            int cascades = urp != null
                ? Mathf.Max(1, urp.shadowCascadeCount) : 1;

            // LOD0 seulement : les LOD secondaires sont enabled dans
            // l'éditeur mais jamais dessinés en même temps que le
            // LOD0 (les compter donnait 4203 draws / 307 M triangles,
            // faux verdict). Un renderer présent à la fois en LOD0 et
            // en LOD secondaire reste compté (il est dessiné en LOD0).
            var lodZero = new HashSet<Renderer>();
            var lodSecondaires = new HashSet<Renderer>();
            foreach (var groupe in Object
                         .FindObjectsByType<LODGroup>(
                             FindObjectsSortMode.None))
            {
                var lods = groupe.GetLODs();
                for (int i = 0; i < lods.Length; i++)
                    foreach (var r in lods[i].renderers)
                        if (r != null)
                            (i == 0 ? lodZero : lodSecondaires).Add(r);
            }
            lodSecondaires.ExceptWith(lodZero);

            int renderers = 0, lanceursOmbre = 0, batching = 0;
            int slotsBruts = 0, slotsBatch = 0, slotsInst = 0;
            int slotsIndiv = 0, slotsSansMateriau = 0,
                slotsInstSrp = 0;
            long triangles = 0, trianglesOmbre = 0;
            var materiaux = new HashSet<Material>();
            int materiauxInstancing = 0;

            // Groupes de draws : clé -> membres (racine de chaque
            // slot membre, pour l'attribution répartie). Scène et
            // ombre séparés ; préfixe B = batché, I = instancié,
            // U = individuel (clé unique par slot).
            var groupesScene = new Dictionary<string, List<StatsRacine>>();
            var groupesOmbre = new Dictionary<string, List<StatsRacine>>();
            var racines = new Dictionary<int, StatsRacine>();
            // Slots individuels répétés même mesh+matériau sans
            // instancing : gisement d'optimisation actionnable.
            var repetitionsIndiv = new Dictionary<string, int>();
            // Sommets combinés par matériau batché : signale le
            // risque de découpage en chunks (non modélisé).
            var sommetsBatch = new Dictionary<string, long>();

            foreach (var r in Object.FindObjectsByType<Renderer>(
                         FindObjectsSortMode.None))
            {
                if (!r.gameObject.activeInHierarchy || !r.enabled
                    || r.forceRenderingOff
                    || lodSecondaires.Contains(r))
                    continue;
                renderers++;

                var racineGo = r.transform.root.gameObject;
                StatsRacine stats;
                if (!racines.TryGetValue(racineGo.GetInstanceID(),
                        out stats))
                {
                    stats = new StatsRacine { Nom = racineGo.name };
                    racines.Add(racineGo.GetInstanceID(), stats);
                }
                stats.Renderers++;

                bool projette = r.shadowCastingMode
                    != ShadowCastingMode.Off;
                bool dessineScene = r.shadowCastingMode
                    != ShadowCastingMode.ShadowsOnly;
                if (projette)
                {
                    lanceursOmbre++;
                    stats.LanceursOmbre++;
                }

                var mf = r as MeshRenderer != null
                    ? r.GetComponent<MeshFilter>() : null;
                Mesh mesh = mf != null ? mf.sharedMesh : null;
                var smr = r as SkinnedMeshRenderer;
                if (mesh == null && smr != null)
                    mesh = smr.sharedMesh;
                // Le static batching et l'instancing de renderer ne
                // s'appliquent qu'aux MeshRenderer à mesh fixe.
                bool meshFixe = r is MeshRenderer && mf != null
                    && mf.sharedMesh != null;
                if (meshFixe) mesh = mf.sharedMesh;

                long trisRenderer = 0;
                if (mesh != null)
                    for (int i = 0; i < mesh.subMeshCount; i++)
                        if (mesh.GetTopology(i)
                            == MeshTopology.Triangles)
                            trisRenderer += (long)mesh
                                .GetIndexCount(i) / 3;
                if (dessineScene)
                {
                    triangles += trisRenderer;
                    stats.Triangles += trisRenderer;
                }
                if (projette)
                {
                    trianglesOmbre += trisRenderer;
                    stats.TrianglesOmbre += trisRenderer;
                }

                var flags = GameObjectUtility.GetStaticEditorFlags(
                    r.gameObject);
                bool statique = (flags
                    & StaticEditorFlags.BatchingStatic) != 0;
                if (statique) batching++;
                bool batchable = statique && meshFixe
                    && !r.HasPropertyBlock();

                var mats = r.sharedMaterials;
                // Unity dessine chaque sous-mesh ; s'il y a moins de
                // matériaux que de sous-meshes, le dernier matériau
                // sert pour les sous-meshes restants.
                int nbSlots = Mathf.Max(1, mats.Length);
                if (mesh != null)
                    nbSlots = Mathf.Max(nbSlots, mesh.subMeshCount);
                if (dessineScene)
                {
                    slotsBruts += nbSlots;
                    stats.SlotsBruts += nbSlots;
                }

                for (int slot = 0; slot < nbSlots; slot++)
                {
                    Material mat = mats.Length > 0
                        ? mats[Mathf.Min(slot, mats.Length - 1)]
                        : null;
                    if (mat == null) slotsSansMateriau++;
                    else if (materiaux.Add(mat)
                             && mat.enableInstancing)
                        materiauxInstancing++;

                    string cle;
                    if (batchable && mat != null)
                    {
                        // 1 draw par matériau batché (scindé par
                        // lightmap : Unity ne combine pas à travers
                        // les lightmaps).
                        cle = "B:" + mat.GetInstanceID() + ":"
                            + r.lightmapIndex;
                        if (dessineScene) slotsBatch++;
                        long sommets;
                        sommetsBatch.TryGetValue(cle, out sommets);
                        sommetsBatch[cle] = sommets
                            + mesh.vertexCount;
                    }
                    else if (meshFixe && mat != null
                             && mat.enableInstancing
                             && !r.HasPropertyBlock() && !srpBatcher)
                    {
                        cle = "I:" + mesh.GetInstanceID() + ":"
                            + mat.GetInstanceID() + ":" + slot;
                        if (dessineScene) slotsInst++;
                    }
                    else if (meshFixe && mat != null
                             && mat.enableInstancing
                             && !r.HasPropertyBlock() && srpBatcher)
                    {
                        // V11 : SRP Batcher actif = GPU instancing
                        // contourné sur les shaders compatibles ;
                        // slots comptés INDIVIDUELS (le gain est en
                        // setpass calls, pas en draw calls).
                        cle = "U:" + r.GetInstanceID() + ":" + slot;
                        if (dessineScene)
                        { slotsIndiv++; slotsInstSrp++; }
                    }
                    else
                    {
                        cle = "U:" + r.GetInstanceID() + ":" + slot;
                        if (dessineScene) slotsIndiv++;
                        if (meshFixe && mat != null
                            && !mat.enableInstancing)
                        {
                            string cleRep = mesh.GetInstanceID()
                                + ":" + mat.GetInstanceID()
                                + ":" + slot;
                            int n;
                            repetitionsIndiv.TryGetValue(cleRep,
                                out n);
                            repetitionsIndiv[cleRep] = n + 1;
                        }
                    }
                    if (dessineScene)
                        AjouterMembre(groupesScene, cle, stats);
                    if (projette)
                        AjouterMembre(groupesOmbre, cle, stats);
                }
            }

            // Terrains : plancher = 1 draw par couche (les patches
            // de terrain multiplient en réalité ; non modélisé).
            // Triangles de terrain exclus du total LOD0.
            int nbTerrains = 0, couchesTerrain = 0, couchesMax = 0;
            int drawsTerrain = 0;
            long arbresTerrain = 0, detailsTerrain = 0;
            int drawsArbres = 0, drawsDetails = 0;
            bool terrainDrawInstanced = false;
            foreach (var terrain in Object
                         .FindObjectsByType<Terrain>(
                             FindObjectsSortMode.None))
            {
                if (!terrain.gameObject.activeInHierarchy
                    || !terrain.enabled
                    || terrain.terrainData == null)
                    continue;
                nbTerrains++;
                int couches = terrain.terrainData
                    .terrainLayers.Length;
                couchesTerrain += couches;
                couchesMax = Mathf.Max(couchesMax, couches);
                drawsTerrain += couches;
                // V11 : arbres et détails du terrain comptés
                // (avant : invisibles dans l'estimation).
                var td = terrain.terrainData;
                terrainDrawInstanced |= terrain.drawInstanced;
                var instances = td.treeInstances;
                arbresTerrain += instances.Length;
                var prototypesUtilises =
                    new System.Collections.Generic.HashSet<int>();
                foreach (var inst in instances)
                    prototypesUtilises.Add(inst.prototypeIndex);
                int drawsArbresIci = terrain.drawInstanced
                    ? prototypesUtilises.Count : instances.Length;
                drawsArbres += drawsArbresIci;
                for (int couche = 0;
                     couche < td.detailPrototypes.Length; couche++)
                {
                    var grille = td.GetDetailLayer(0, 0,
                        td.detailWidth, td.detailHeight, couche);
                    long n = 0;
                    foreach (int v in grille) n += v;
                    detailsTerrain += n;
                    if (n > 0) { drawsDetails++; drawsTerrain++; }
                }
                drawsTerrain += drawsArbresIci;
                var racineGo = terrain.transform.root.gameObject;
                StatsRacine stats;
                if (!racines.TryGetValue(racineGo.GetInstanceID(),
                        out stats))
                {
                    stats = new StatsRacine { Nom = racineGo.name };
                    racines.Add(racineGo.GetInstanceID(), stats);
                }
                stats.DrawsScene += couches;
                stats.SlotsBruts += couches;
            }

            int drawsScene = CompterDraws(groupesScene, true,
                    sommetsBatch)
                + drawsTerrain;
            int drawsOmbre = CompterDraws(groupesOmbre, false,
                sommetsBatch);
            int drawsBatchScene = CompterDrawsPrefixe(groupesScene,
                "B:", sommetsBatch);
            int drawsInstScene = CompterDrawsPrefixe(groupesScene,
                "I:", sommetsBatch);
            int drawsIndivScene = CompterDrawsPrefixe(groupesScene,
                "U:", sommetsBatch);
            int drawsTotal = drawsScene + drawsOmbre;
            // Borne haute ombre : la passe ombre se répète par
            // cascade (le chiffre simple la sous-estime).
            int drawsOmbreHaute = drawsOmbre * cascades;

            // Gisement instancing : slots individuels répétés >= 4
            // fois même mesh+matériau (matériau sans instancing).
            int slotsRepetables = 0, groupesRepetables = 0;
            foreach (var kv in repetitionsIndiv)
                if (kv.Value >= 4)
                {
                    slotsRepetables += kv.Value;
                    groupesRepetables++;
                }
            long sommetsBatchMax = 0;
            foreach (var kv in sommetsBatch)
                sommetsBatchMax = System.Math.Max(sommetsBatchMax,
                    kv.Value);

            // Top 8 racines contributrices (draws attribués
            // scène+ombre, triangles en colonne).
            var topRacines = new List<StatsRacine>(racines.Values);
            topRacines.Sort((a, b) =>
            {
                int cmp = (b.DrawsScene + b.DrawsOmbre).CompareTo(
                    a.DrawsScene + a.DrawsOmbre);
                return cmp != 0 ? cmp
                    : b.Triangles.CompareTo(a.Triangles);
            });
            if (topRacines.Count > 8)
                topRacines.RemoveRange(8, topRacines.Count - 8);

            int directionnelles = 0, directionnellesSoft = 0,
                localesOmbre = 0;
            foreach (var l in Object.FindObjectsByType<Light>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional)
                {
                    if (!l.isActiveAndEnabled) continue;
                    directionnelles++;
                    if (l.shadows == LightShadows.Soft)
                        directionnellesSoft++;
                    else
                        Debug.LogWarning("[Audit Z1] Directionnelle " +
                            l.name + " en " + l.shadows +
                            " (cible Soft).");
                }
                else if (l.shadows != LightShadows.None)
                    localesOmbre++;
            }

            GameObject racinePilote = null;
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == BlueprintPiloteZ1T1.NomRacine &&
                    (racinePilote == null ||
                     go.activeInHierarchy))
                    racinePilote = go;
            int collidersHorizon = 0, objetsPilote = 0;
            if (racinePilote != null)
            {
                objetsPilote = racinePilote
                    .GetComponentsInChildren<Transform>(true).Length;
                // V11 : un seul passage, Mountain_L seulement
                // (avant : somme par groupe Horizon imbriqué =
                // double compte, et Stonehenge/tour/Flat inclus).
                foreach (var c in racinePilote
                             .GetComponentsInChildren<Collider>(true))
                {
                    if (!c.enabled) continue;
                    for (var x = c.transform; x != null;
                         x = x.parent)
                        if (x.name.Contains("Mountain_L"))
                        { collidersHorizon++; break; }
                }
            }

            bool budgetOk = drawsScene <= PlafondDrawsScene;
            var sb = new StringBuilder();
            sb.AppendLine("Audit pilote Blueprint Z1 — " + scene.name);
            sb.AppendLine("Hypothèse plafond : " + PlafondDrawsScene
                + " = draws frame de la passe SCÈNE seulement (hors "
                + "ombre, UI, post, depth prepass), estimation avant "
                + "culling (tous LOD0 actifs comptés).");
            sb.AppendLine("Draws scène estimés : " + drawsScene
                + " / " + PlafondDrawsScene + " "
                + (budgetOk ? "OK (avant culling)"
                            : "DÉPASSEMENT de l'estimation sans "
                              + "culling — pas un verdict frame")
                + " | draws ombre estimés : " + drawsOmbre
                + " | total scène+ombre : " + drawsTotal);
            sb.AppendLine("Détail scène : batchés " + drawsBatchScene
                + " (pour " + slotsBatch + " slots) + instanciés "
                + drawsInstScene + " (pour " + slotsInst
                + " slots) + individuels " + drawsIndivScene
                + " (pour " + slotsIndiv + " slots)"
                + " + terrain " + drawsTerrain
                + " ; slots bruts avant regroupement : "
                + slotsBruts);
            sb.AppendLine("Renderers actifs (LOD0) : " + renderers
                + " (LOD secondaires ignorés : "
                + lodSecondaires.Count + ")"
                + " | triangles LOD0 (hors terrain) : " + triangles
                + " | matériaux uniques : " + materiaux.Count
                + " (instancing " + materiauxInstancing + ")"
                + (slotsSansMateriau > 0
                    ? " | slots sans matériau : "
                      + slotsSansMateriau : ""));
            sb.AppendLine("BatchingStatic : " + batching + "/"
                + renderers + " renderers | lanceurs d'ombre : "
                + lanceursOmbre + "/" + renderers
                + " | triangles repassés en ombre : "
                + trianglesOmbre
                + " (charge sommets scène+ombre ≈ "
                + (triangles + trianglesOmbre) + ")");
            sb.AppendLine("Top racines (draws attribués = part "
                + "répartie des groupes partagés, somme = total) :");
            foreach (var s in topRacines)
                sb.AppendLine("  - " + s.Nom + " : draws scène ≈ "
                    + s.DrawsScene.ToString("0.0") + " + ombre ≈ "
                    + s.DrawsOmbre.ToString("0.0")
                    + " | triangles " + s.Triangles
                    + " (ombre " + s.TrianglesOmbre + ")"
                    + " | renderers " + s.Renderers
                    + " | lanceurs " + s.LanceursOmbre
                    + " | slots bruts " + s.SlotsBruts);
            sb.AppendLine("Lumières directionnelles actives : "
                + directionnelles + " dont Soft "
                + directionnellesSoft + " (cible exactement 1 Soft)"
                + " | locales avec ombres (inactives incluses) : "
                + localesOmbre + " (cible 0)");
            sb.AppendLine("URP asset courant (lu, non muté) : "
                + (urp != null
                    ? "« " + urp.name + " » ombres "
                      + urp.shadowDistance + " m (cible <= 70 au "
                      + "Moyen), cascades " + cascades
                      + ", shadowmap "
                      + urp.mainLightShadowmapResolution
                      + ", MSAA " + urp.msaaSampleCount
                      + ", renderScale " + urp.renderScale
                      + ", SRP Batcher "
                      + (srpBatcher ? "ACTIF" : "inactif")
                    : "INTROUVABLE (GraphicsSettings.current"
                      + "RenderPipeline non-URP)"));
            if (srpBatcher)
                sb.AppendLine("SRP Batcher actif : " + slotsInstSrp
                    + " slot(s) instancing compté(s) en draws "
                    + "individuels (le SRP Batcher réduit les "
                    + "setpass calls, pas les draw calls ; "
                    + "l'instancing GPU est contourné).");
            sb.AppendLine("Ombre borne haute : " + drawsOmbreHaute
                + " draws (x" + cascades + " cascade(s)) pour "
                + drawsOmbre + " estimé simple.");
            sb.AppendLine("Terrains : " + nbTerrains
                + " | TerrainLayers total " + couchesTerrain
                + ", max/terrain " + couchesMax + " (cible <= 4) "
                + "| arbres " + arbresTerrain + " instance(s), "
                + drawsArbres + " draw(s) (drawInstanced "
                + (terrainDrawInstanced ? "oui" : "NON") + ")"
                + " | détails " + detailsTerrain
                + " instance(s), " + drawsDetails
                + " couche(s) dessinée(s) (plancher par couche)"
                + " | couche pilote : "
                + (racinePilote != null
                    ? objetsPilote + " objets" : "ABSENTE")
                + " | colliders horizon Mountain_L actifs : "
                + collidersHorizon + " (cible 0)");
            sb.AppendLine("Limites de l'estimation : plancher pour "
                + "le batché (découpage en chunks si géométrie "
                + "combinée trop grosse, modélisé en chunks de "
                + "64000 sommets — plus gros matériau batché "
                + "≈ " + sommetsBatchMax + " sommets comptés avec "
                + "répétitions), terrain en plancher par couche "
                + "(patches non comptés), probes/transparents "
                + "non distingués au-delà de la lightmap, "
                + "instancing supposé supporté par le shader, "
                + "aucun culling. Le Frame Debugger / "
                + "Profiler en Play tranche.");

            if (!budgetOk)
            {
                sb.AppendLine("ACTIONS si le dépassement se "
                    + "confirme en Play :");
                for (int i = 0; i < Mathf.Min(3,
                         topRacines.Count); i++)
                {
                    var s = topRacines[i];
                    sb.AppendLine("  - Racine « " + s.Nom + " » : ≈ "
                        + (s.DrawsScene + s.DrawsOmbre)
                            .ToString("0.0")
                        + " draws attribués, " + s.Triangles
                        + " triangles, " + s.Renderers
                        + " renderers — fusionner/batcher/"
                        + "instancier là d'abord, ou scinder la "
                        + "scène.");
                }
                if (drawsOmbre > 0)
                    sb.AppendLine("  - Ombres : " + drawsOmbre
                        + " draws et " + trianglesOmbre
                        + " triangles pour " + lanceursOmbre
                        + " lanceurs — couper castShadows sur "
                        + "petits props/herbe/décor lointain, "
                        + "vérifier la distance d'ombre (cible "
                        + "70 m) ; la passe ombre ne compte pas "
                        + "dans le plafond 420 mais coûte en GPU.");
                if (slotsRepetables > 0)
                    sb.AppendLine("  - Instancing à activer : "
                        + slotsRepetables + " slots individuels "
                        + "répétés même mesh+matériau en "
                        + groupesRepetables + " groupes "
                        + "(matériaux sans enableInstancing) — "
                        + "les passer en instancing ou en "
                        + "BatchingStatic si immobiles.");
            }
            else if (slotsRepetables > 0)
                sb.AppendLine("Gisement (budget OK) : "
                    + slotsRepetables + " slots individuels "
                    + "répétés même mesh+matériau sans instancing "
                    + "(" + groupesRepetables + " groupes).");

            var raisons = new List<string>();
            if (!budgetOk) raisons.Add("draws scène > "
                + PlafondDrawsScene + " avant culling");
            if (localesOmbre > 0) raisons.Add(localesOmbre
                + " lumière(s) locale(s) avec ombres");
            if (collidersHorizon > 0) raisons.Add(
                collidersHorizon + " collider(s) horizon "
                + "Mountain_L actif(s)");
            if (directionnelles != 1 || directionnellesSoft != 1)
                raisons.Add("directionnelles actives "
                    + directionnelles + " dont Soft "
                    + directionnellesSoft + " (cible 1 Soft)");
            if (urp == null) raisons.Add("asset URP courant "
                + "introuvable");
            else if (urp.shadowDistance > 70f) raisons.Add(
                "shadowDistance URP " + urp.shadowDistance
                + " m > 70 (appliquer le préréglage Moyen en "
                + "Play ou régler l'asset nommé ci-dessus)");
            if (couchesMax > 4) raisons.Add("couches terrain "
                + couchesMax + " > 4");
            if (racinePilote == null) raisons.Add(
                "racine pilote ABSENTE (lancer Pilote appliquer)");
            sb.AppendLine("Verdict statique : " +
                (raisons.Count == 0
                    ? "conforme au contrat blueprint (estimation "
                      + "avant culling, directionnelle 1 Soft, "
                      + "URP <= 70 m, couches <= 4, racine pilote "
                      + "présente)"
                    : "à corriger : " + string.Join(" ; ", raisons)) +
                ". Reste à prouver en Play (Profiler RTX 3050, " +
                "1080p Moyen) : fps réels, draw calls frame, " +
                "affichage complet sans pop-in. Occlusion " +
                "volontairement coupée en Z1 tant qu'aucun bake " +
                "n'est validé (Dave : tout doit s'afficher).");
            string rapport = sb.ToString();
            Debug.Log("[Audit Z1 RTX 3050]\n" + rapport);
            if (!budgetOk)
                Debug.LogWarning("[Audit Z1] Draws scène estimés "
                    + drawsScene + " > " + PlafondDrawsScene
                    + " avant culling (ombre " + drawsOmbre
                    + " en plus, " + lanceursOmbre + " lanceurs, "
                    + triangles + " triangles LOD0). Racines "
                    + "fautives et actions dans le rapport.");
            string dossier = "Assets/Aubelia/Blueprint/Rapports";
            Directory.CreateDirectory(dossier);
            string chemin = dossier + "/audit-pilote-z1-" +
                System.DateTime.Now.ToString("yyyyMMdd-HHmmss")
                + ".txt";
            File.WriteAllText(chemin, rapport);
            AssetDatabase.Refresh();
            Debug.Log("[Audit Z1] Rapport écrit : " + chemin);
        }

        static void AjouterMembre(
            Dictionary<string, List<StatsRacine>> groupes,
            string cle, StatsRacine stats)
        {
            List<StatsRacine> membres;
            if (!groupes.TryGetValue(cle, out membres))
            {
                membres = new List<StatsRacine>();
                groupes.Add(cle, membres);
            }
            membres.Add(stats);
        }

        // Nombre de draws d'un groupe : instancing par tranches
        // de 1023 instances ; batché découpé en chunks de
        // 64000 sommets combinés (limite mesh combiné, v11 :
        // avant, 1 draw quel que soit le volume).
        static int DrawsGroupe(string cle, int membres,
            Dictionary<string, long> sommetsBatch)
        {
            if (cle.StartsWith("I:"))
                return (membres + InstancesParDraw - 1)
                    / InstancesParDraw;
            if (cle.StartsWith("B:") && sommetsBatch != null)
            {
                long sommets;
                if (sommetsBatch.TryGetValue(cle, out sommets) &&
                    sommets > 0)
                    return (int)System.Math.Max(1,
                        (sommets + 63999) / 64000);
            }
            return 1;
        }

        // Total des draws + attribution répartie aux racines
        // (chaque membre reçoit draws/membres).
        static int CompterDraws(
            Dictionary<string, List<StatsRacine>> groupes,
            bool scene, Dictionary<string, long> sommetsBatch)
        {
            int total = 0;
            foreach (var kv in groupes)
            {
                int draws = DrawsGroupe(kv.Key, kv.Value.Count,
                    sommetsBatch);
                total += draws;
                double part = (double)draws / kv.Value.Count;
                foreach (var stats in kv.Value)
                    if (scene) stats.DrawsScene += part;
                    else stats.DrawsOmbre += part;
            }
            return total;
        }

        static int CompterDrawsPrefixe(
            Dictionary<string, List<StatsRacine>> groupes,
            string prefixe, Dictionary<string, long> sommetsBatch)
        {
            int total = 0;
            foreach (var kv in groupes)
                if (kv.Key.StartsWith(prefixe))
                    total += DrawsGroupe(kv.Key, kv.Value.Count,
                        sommetsBatch);
            return total;
        }
    }
}
