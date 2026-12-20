// Aubelia Online — Blueprint lot B, audits (2026-12-17) :
// ancrage (volants/enfoncés/penchés/dynamiques/dalles/
// empreintes, récoltes, défilés, triggers, LOD, effets non
// classés, territoires une espèce par pack) et RTX 3050
// (<= 420 draws scène avant culling, modèle Z1 v11 : batching
// par matériau découpé en chunks ceil(sommets/64000),
// instancing sauf SRP Batcher, terrain couches/arbres/détails,
// directionnelle unique Soft, shadowDistance URP <= 70 m,
// couches terrain <= 4, racine lot B présente). Estimation
// statique éditeur seulement : le verdict fps se fait au
// Profiler en Play sur le PC de Dave, jamais prétendu ici.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T4;

namespace Aubelia.Blueprint.Editor
{
    public static partial class BlueprintLotB
    {
        [MenuItem("Aubelia/Blueprint/Lot B — Audit ancrage (scène active)")]
        public static void AuditAncrageLotB()
        {
            var carte = CarteSceneActive();
            if (carte == null) return;
            var racine = TrouverRacineLotB(carte);
            var lignes = new List<string>();
            int total = 0, volants = 0, enfonces = 0, penches = 0,
                dynamiques = 0, dalles = 0, empreintes = 0;
            if (racine != null)
                foreach (Transform groupe in racine.transform)
                    foreach (Transform t in groupe)
                    {
                        var go = t.gameObject;
                        // Un groupe défilé n'est pas un objet :
                        // ses roches sont vérifiées plus bas.
                        if (go.name.StartsWith("Défilé rocheux"))
                            continue;
                        var b = BoundsDe(go);
                        if (b.size == Vector3.one &&
                            go.GetComponentInChildren<Renderer>(true)
                                == null) continue;
                        total++;
                        float solHaut = Sol(b.center.x, b.center.z);
                        float solBas = solHaut;
                        foreach (float cx in new[] { b.min.x, b.max.x })
                            foreach (float cz in new[] { b.min.z, b.max.z })
                            {
                                solHaut = Mathf.Max(solHaut, Sol(cx, cz));
                                solBas = Mathf.Min(solBas, Sol(cx, cz));
                            }
                        float ecart = b.min.y - solHaut;
                        bool dalle = go.name.Contains("_Block_") ||
                            go.name.Contains("_Square_") ||
                            go.name.Contains("_Tile_");
                        float empreinte = Mathf.Max(b.size.x, b.size.z);
                        bool tropLarge = empreinte > 6.5f &&
                            !go.name.Contains("Mountain_L");
                        if (dalle) dalles++;
                        if (tropLarge) empreintes++;
                        float haut = Vector3.Dot(t.up, Vector3.up);
                        // Prefabs bakés X-90 : haut exactement 0 =
                        // pose correcte, mesh debout (leçon Z1).
                        if (Mathf.Abs(haut) < 0.05f) haut = 1f;
                        bool dyn = go.GetComponentInChildren<
                            Rigidbody>(true) != null;
                        if (ecart > 0.12f) volants++;
                        if (b.max.y < solBas + 0.05f) enfonces++;
                        if (haut < 0.85f) penches++;
                        if (dyn) dynamiques++;
                        if (ecart > 0.12f || dalle || tropLarge ||
                            b.max.y < solBas + 0.05f ||
                            haut < 0.85f || dyn)
                            lignes.Add(go.name + " écartSol=" +
                                ecart.ToString("0.00") + "m haut=" +
                                haut.ToString("0.00") +
                                (dyn ? " DYNAMIQUE" : "") +
                                (dalle ? " DALLE-INTERDITE" : "") +
                                " empreinte=" +
                                empreinte.ToString("0.0") + "m pos=" +
                                t.position);
                    }
            else
                lignes.Add("RACINE-ABSENTE " + carte.NomRacine +
                    " : appliquer le lot B d'abord.");

            // Effets : aucun effet de sort en décor. Liste
            // blanche nommée des particules d'ambiance
            // légitimes ; tout le reste actif est compté.
            string[] effetsAutorises =
            {
                "TinyFlames", "MediumFlames", "Brasero",
                "SmokeEffect", "GroundFog", "FireFlies",
                "DustMotesEffect", "Candles", "Vie ",
                "Fontaine", "Eclaboussure", "Motes",
                "Feu de camp", "feu_camp", "fumee_camp",
                "brume_sol", "pollen", "lucioles", "bougies",
                "RisingSteam", "PressurisedSteam",
            };
            int effetsInterdits = 0, effetsNonClasses = 0;
            var effetsComptes = new HashSet<int>();
            foreach (var pr in Object.FindObjectsByType<ParticleSystemRenderer>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                string nom = pr.gameObject.name;
                if (!pr.enabled ||
                    !pr.gameObject.activeInHierarchy) continue;
                if (nom.Contains("Crystal effect") ||
                    nom.Contains("Freeze circle") ||
                    nom.Contains("Snow AOE") ||
                    nom.Contains("Magic circle"))
                {
                    if (effetsComptes.Add(pr.gameObject.GetInstanceID()))
                    {
                        effetsInterdits++;
                        lignes.Add("EFFET-SORT-EN-DECOR " + nom +
                            " pos=" + pr.transform.position);
                    }
                    continue;
                }
                bool autorise = false;
                foreach (string ok in effetsAutorises)
                    if (nom.Contains(ok)) { autorise = true; break; }
                if (!autorise)
                {
                    effetsNonClasses++;
                    if (effetsNonClasses <= 30)
                        lignes.Add("EFFET-NON-CLASSE " + nom +
                            " pos=" + pr.transform.position);
                }
            }

            int horizonColliders = 0, lumieresOmbre = 0;
            if (racine != null)
                foreach (var c in racine.GetComponentsInChildren<Collider>(true))
                {
                    if (!c.enabled) continue;
                    bool horizon = false;
                    for (var x = c.transform; x != null; x = x.parent)
                        if (x.name.Contains("Mountain_L") ||
                            x.name.StartsWith("Horizon"))
                            horizon = true;
                    if (horizon)
                    {
                        horizonColliders++;
                        lignes.Add("HORIZON-COLLIDER " +
                            c.gameObject.name);
                    }
                }
            foreach (var l in Object.FindObjectsByType<Light>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (l.type != LightType.Directional &&
                    l.shadows != LightShadows.None &&
                    !SousDave(l.transform))
                {
                    lumieresOmbre++;
                    lignes.Add("LUMIERE-LOCALE-AVEC-OMBRES " +
                        l.gameObject.name);
                }

            // Récoltes / défilés / anciens portails / triggers.
            int recoltesAttendues = 0, portailsAttendus = 0;
            foreach (var a in _zone.Ancrages)
            {
                if (a.Nom.StartsWith("poi_recolte_"))
                    recoltesAttendues++;
                if (a.Type == TypeAncrage.Portail)
                    portailsAttendus++;
            }
            int recoltesVisibles = 0, defiles = 0,
                rochesDefile = 0, defileBlocsPlats = 0;
            if (racine != null)
                foreach (var t in racine.GetComponentsInChildren<
                             Transform>(true))
                {
                    if (t.name.StartsWith("Gisement minerai visible") ||
                        t.name.StartsWith("Rack cuir visible") ||
                        t.name.StartsWith("Cristal visible"))
                        recoltesVisibles++;
                    if (t.name.StartsWith("Défilé rocheux — "))
                    {
                        defiles++;
                        int rochesIci = 0;
                        foreach (var enfant in t
                                     .GetComponentsInChildren<Transform>(true))
                            if (enfant.name.StartsWith("Roche défilé "))
                                rochesIci++;
                        if (rochesIci < 18)
                            lignes.Add("DEFILE-ROCHES-MANQUANTES " +
                                t.name + " : " + rochesIci +
                                "/22 roche(s) présente(s)");
                    }
                    if (t.name.StartsWith("Roche défilé "))
                    {
                        rochesDefile++;
                        if (t.name.Contains("_Flat_") ||
                            t.name.Contains("Stonehenge") ||
                            t.name.Contains("cliff_"))
                            defileBlocsPlats++;
                    }
                }
            if (recoltesVisibles < recoltesAttendues)
                lignes.Add("RECOLTE-INVISIBLE " + recoltesVisibles +
                    "/" + recoltesAttendues + " visuel(s) présent(s)");
            if (defiles < portailsAttendus)
                lignes.Add("DEFILE-ROCHEUX-MANQUANT " + defiles +
                    "/" + portailsAttendus + " défilé(s) présent(s)");
            if (defileBlocsPlats > 0)
                lignes.Add("DEFILE-BLOCS-PLATS " + defileBlocsPlats +
                    " paroi(s) Flat/Stonehenge/cliff (attendu 0)");

            int anciensPortailsActifs = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (t.gameObject.activeInHierarchy &&
                    t.name.StartsWith("Portail portail_") &&
                    t.name.Contains("(piliers pierre + linteau)"))
                    anciensPortailsActifs++;
            if (anciensPortailsActifs > 0)
                lignes.Add("ANCIEN-PORTAIL-ACTIF " +
                    anciensPortailsActifs +
                    " groupe(s) piliers/linteau encore visible(s)");

            int triggers = 0;
            foreach (var a in AncragesScene())
            {
                if (a.Type != TypeAncrage.Portail) continue;
                var col = a.GetComponent<BoxCollider>();
                var transition = a.GetComponent<TransitionZoneT4>();
                if (a.gameObject.activeInHierarchy && col != null &&
                    col.enabled && col.isTrigger &&
                    col.size.x >= 7f && col.size.z >= 6f &&
                    transition != null && transition.enabled &&
                    transition.zoneCible == a.ZoneCible)
                    triggers++;
                else
                    lignes.Add("TRIGGER-DEFILE-ABSENT " + a.Nom +
                        " -> " + a.ZoneCible);
            }
            if (triggers > portailsAttendus)
                lignes.Add("TRIGGERS-EN-TROP " + triggers + "/" +
                    portailsAttendus + " : doublon d'ancrage ?");

            // LOD pop-in + caméras.
            int lodGroupes = 0, lodCullTropTot = 0, lodDave = 0;
            float seuilCullMax = 0f;
            foreach (var groupe in Object.FindObjectsByType<LODGroup>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                var lods = groupe.GetLODs();
                if (lods.Length == 0) continue;
                if (SousDave(groupe.transform)) { lodDave++; continue; }
                lodGroupes++;
                float seuil = lods[lods.Length - 1]
                    .screenRelativeTransitionHeight;
                seuilCullMax = Mathf.Max(seuilCullMax, seuil);
                if (seuil > 0.004f)
                {
                    lodCullTropTot++;
                    lignes.Add("LOD-CULL-TROP-TOT " + groupe.name +
                        " racine=" + groupe.transform.root.name +
                        " seuil=" + (seuil * 100f).ToString("0.00") +
                        " %");
                }
            }
            foreach (var cam in Object.FindObjectsByType<Camera>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (!SousDave(cam.transform) &&
                    (cam.useOcclusionCulling || cam.farClipPlane < 450f))
                    lignes.Add("CAMERA-AFFICHAGE " + cam.name +
                        " far=" + cam.farClipPlane.ToString("0") +
                        " occlusion=" + cam.useOcclusionCulling);

            // Territoires : une espèce par pack, distances
            // chemin/place mesurées sur les ancrages de scène.
            var packsLignes = new List<string>();
            int packsSurChemin = 0;
            foreach (var a in AncragesScene())
            {
                if (a.Type != TypeAncrage.Monstre) continue;
                var p = XZ(a.transform);
                float dChemin = DistanceChemins(p);
                if (dChemin < 5f) packsSurChemin++;
                packsLignes.Add(a.Nom + " espèce=" +
                    EspecePack(a.Note) + " chemin=" +
                    dChemin.ToString("0.0") + "m place=" +
                    (DansPlace(p, 0f) ? "DEDANS" : "hors") +
                    " pos=(" + p.x.ToString("0") + "," +
                    p.y.ToString("0") + ")");
            }

            string rapport = "[Blueprint lot B audit ancrage] " +
                _zone.Nom + " (" + carte.Scene + ") : " + total +
                " objet(s) lot B, " + volants + " volant(s) " +
                "(>0,12 m), " + enfonces + " enfoncé(s), " +
                dalles + " dalle(s) interdite(s), " + empreintes +
                " empreinte(s) >6,5 m, " + penches + " penché(s), " +
                dynamiques + " dynamique(s), " + effetsInterdits +
                " effet(s) de sort en décor, " + effetsNonClasses +
                " effet(s) non classé(s), " + horizonColliders +
                " collider(s) horizon, " + lumieresOmbre +
                " lumière(s) locale(s) avec ombres, récoltes " +
                recoltesVisibles + "/" + recoltesAttendues +
                ", défilés " + defiles + "/" + portailsAttendus +
                " (" + rochesDefile + " roches, " +
                defileBlocsPlats + " bloc(s) plat(s)), anciens " +
                "portails actifs " + anciensPortailsActifs +
                ", triggers " + triggers + "/" + portailsAttendus +
                ", LODGroup " + lodGroupes + " seuil cull max " +
                (seuilCullMax * 100f).ToString("0.00") +
                " % écran (" + lodCullTropTot + " cull trop tôt, " +
                lodDave + " Dave* exclu(s)), packs sur chemin " +
                packsSurChemin + ". Territoires : " +
                string.Join(" ; ", packsLignes) + "." +
                (lignes.Count > 0
                    ? "\n" + string.Join("\n", lignes) : "");
            Debug.Log(rapport);
            string dossier = "Assets/Aubelia/Blueprint/Rapports";
            if (!AssetDatabase.IsValidFolder(dossier))
                AssetDatabase.CreateFolder(
                    "Assets/Aubelia/Blueprint", "Rapports");
            System.IO.File.WriteAllText(dossier +
                "/audit-ancrage-lotb-" + carte.Scene + ".txt",
                rapport);
            AssetDatabase.Refresh();
        }

        [MenuItem("Aubelia/Blueprint/Lot B — Audit RTX 3050 (scène active)")]
        public static void AuditRtxLotB()
        {
            var carte = CarteSceneActive();
            if (carte == null) return;
            const int plafond = 420;
            var urp = GraphicsSettings.currentRenderPipeline
                as UniversalRenderPipelineAsset;
            bool srpBatcher = urp != null && urp.useSRPBatcher;
            int cascades = urp != null
                ? Mathf.Max(1, urp.shadowCascadeCount) : 1;

            var lodZero = new HashSet<Renderer>();
            var lodSecondaires = new HashSet<Renderer>();
            foreach (var groupe in Object.FindObjectsByType<LODGroup>(
                         FindObjectsSortMode.None))
            {
                var lods = groupe.GetLODs();
                for (int i = 0; i < lods.Length; i++)
                    foreach (var r in lods[i].renderers)
                        if (r != null)
                            (i == 0 ? lodZero : lodSecondaires).Add(r);
            }
            lodSecondaires.ExceptWith(lodZero);

            int renderers = 0, lanceursOmbre = 0, slotsBruts = 0;
            long triangles = 0, trianglesOmbre = 0;
            var groupesScene = new Dictionary<string, int>();
            var groupesOmbre = new Dictionary<string, int>();
            var sommetsBatch = new Dictionary<string, long>();
            int slotIndiv = 0;

            foreach (var r in Object.FindObjectsByType<Renderer>(
                         FindObjectsSortMode.None))
            {
                if (!r.gameObject.activeInHierarchy || !r.enabled ||
                    r.forceRenderingOff || lodSecondaires.Contains(r))
                    continue;
                renderers++;
                bool projette = r.shadowCastingMode !=
                                ShadowCastingMode.Off;
                bool dessine = r.shadowCastingMode !=
                               ShadowCastingMode.ShadowsOnly;
                if (projette) lanceursOmbre++;
                var mf = r as MeshRenderer != null
                    ? r.GetComponent<MeshFilter>() : null;
                Mesh mesh = mf != null ? mf.sharedMesh : null;
                var smr = r as SkinnedMeshRenderer;
                if (mesh == null && smr != null) mesh = smr.sharedMesh;
                bool meshFixe = r is MeshRenderer && mf != null &&
                                mf.sharedMesh != null;
                long tris = 0;
                if (mesh != null)
                    for (int i = 0; i < mesh.subMeshCount; i++)
                        if (mesh.GetTopology(i) == MeshTopology.Triangles)
                            tris += (long)mesh.GetIndexCount(i) / 3;
                if (dessine) triangles += tris;
                if (projette) trianglesOmbre += tris;

                var flags = GameObjectUtility.GetStaticEditorFlags(
                    r.gameObject);
                bool batchable = (flags &
                    StaticEditorFlags.BatchingStatic) != 0 &&
                    meshFixe && !r.HasPropertyBlock();
                var mats = r.sharedMaterials;
                int nbSlots = Mathf.Max(1, mats.Length);
                if (mesh != null)
                    nbSlots = Mathf.Max(nbSlots, mesh.subMeshCount);
                if (dessine) slotsBruts += nbSlots;
                for (int slot = 0; slot < nbSlots; slot++)
                {
                    Material mat = mats.Length > 0
                        ? mats[Mathf.Min(slot, mats.Length - 1)]
                        : null;
                    string cle;
                    if (batchable && mat != null)
                    {
                        cle = "B:" + mat.GetInstanceID() + ":" +
                              r.lightmapIndex;
                        long sommets;
                        sommetsBatch.TryGetValue(cle, out sommets);
                        sommetsBatch[cle] = sommets + mesh.vertexCount;
                    }
                    else if (meshFixe && mat != null &&
                             mat.enableInstancing &&
                             !r.HasPropertyBlock() && !srpBatcher)
                        cle = "I:" + mesh.GetInstanceID() + ":" +
                              mat.GetInstanceID() + ":" + slot;
                    else
                        cle = "U:" + (slotIndiv++);
                    if (dessine)
                    {
                        int n;
                        groupesScene.TryGetValue(cle, out n);
                        groupesScene[cle] = n + 1;
                    }
                    if (projette)
                    {
                        int n;
                        groupesOmbre.TryGetValue(cle, out n);
                        groupesOmbre[cle] = n + 1;
                    }
                }
            }

            int drawsScene = 0, drawsOmbre = 0;
            foreach (var kv in groupesScene)
                drawsScene += DrawsGroupeLotB(kv.Key, kv.Value,
                                              sommetsBatch);
            foreach (var kv in groupesOmbre)
                drawsOmbre += DrawsGroupeLotB(kv.Key, kv.Value,
                                              sommetsBatch);

            int couchesMax = 0, drawsTerrain = 0;
            long arbresTerrain = 0, detailsTerrain = 0;
            foreach (var terrain in Object.FindObjectsByType<Terrain>(
                         FindObjectsSortMode.None))
            {
                if (!terrain.gameObject.activeInHierarchy ||
                    !terrain.enabled || terrain.terrainData == null)
                    continue;
                var td = terrain.terrainData;
                int couches = td.terrainLayers.Length;
                couchesMax = Mathf.Max(couchesMax, couches);
                drawsTerrain += couches;
                var instances = td.treeInstances;
                arbresTerrain += instances.Length;
                if (instances.Length > 0)
                    drawsTerrain += terrain.drawInstanced
                        ? Mathf.Max(1, td.treePrototypes.Length)
                        : instances.Length;
                for (int i = 0; i < td.detailPrototypes.Length; i++)
                {
                    int n = 0;
                    var carteDetails = td.GetDetailLayer(
                        0, 0, td.detailWidth, td.detailHeight, i);
                    foreach (int v in carteDetails) n += v;
                    detailsTerrain += n;
                    if (n > 0) drawsTerrain++;
                }
            }
            drawsScene += drawsTerrain;

            int directionnelles = 0, directionnellesSoft = 0,
                localesOmbre = 0;
            foreach (var l in Object.FindObjectsByType<Light>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!l.gameObject.activeInHierarchy || !l.enabled)
                    continue;
                if (l.type == LightType.Directional)
                {
                    directionnelles++;
                    if (l.shadows == LightShadows.Soft)
                        directionnellesSoft++;
                }
                else if (l.shadows != LightShadows.None)
                    localesOmbre++;
            }

            var racine = TrouverRacineLotB(carte);
            var raisons = new List<string>();
            if (drawsScene > plafond)
                raisons.Add("draws scène " + drawsScene + " > " +
                            plafond);
            if (directionnelles != 1 || directionnellesSoft != 1)
                raisons.Add("directionnelles actives " +
                    directionnelles + " dont Soft " +
                    directionnellesSoft + " (attendu 1 Soft)");
            if (urp == null)
                raisons.Add("asset URP courant introuvable");
            else if (urp.shadowDistance > 70f)
                raisons.Add("shadowDistance URP " +
                    urp.shadowDistance + " m > 70 m (appliquer " +
                    "le préréglage Moyen en Play)");
            if (couchesMax > 4)
                raisons.Add("couches terrain " + couchesMax + " > 4");
            if (racine == null)
                raisons.Add("racine " + carte.NomRacine + " absente");
            if (localesOmbre > 0)
                raisons.Add(localesOmbre +
                    " lumière(s) locale(s) avec ombres");

            string rapport = "[Blueprint lot B audit RTX 3050] " +
                _zone.Nom + " (" + carte.Scene + ") : verdict " +
                (raisons.Count == 0
                    ? "conforme"
                    : "NON conforme (" +
                      string.Join(" ; ", raisons) + ")") +
                ". Draws scène estimés avant culling " + drawsScene +
                " / " + plafond + " (terrain inclus " +
                drawsTerrain + "), passe ombre estimée " +
                drawsOmbre + " (borne haute x cascades " +
                cascades + " = " + drawsOmbre * cascades +
                "), renderers LOD0 " + renderers + ", slots " +
                "bruts " + slotsBruts + ", triangles LOD0 " +
                triangles + " (ombre " + trianglesOmbre +
                "), lanceurs d'ombre " + lanceursOmbre +
                ", couches terrain max " + couchesMax +
                ", arbres terrain " + arbresTerrain +
                ", détails terrain " + detailsTerrain +
                ", SRP Batcher " + (srpBatcher ? "actif" : "inactif") +
                (srpBatcher
                    ? " (slots instancing comptés individuels, " +
                      "setpass réduit non modélisé)" : "") +
                ", asset URP " +
                (urp != null
                    ? "« " + urp.name + " » ombres " +
                      urp.shadowDistance + " m cascades " +
                      urp.shadowCascadeCount
                    : "introuvable") +
                ". Estimation statique avant frustum/occlusion/" +
                "distance d'ombre : dépasser 420 ici ne prouve " +
                "pas un dépassement en Play, passer sous ne " +
                "prouve pas le 60 fps (Profiler sur le PC).";
            Debug.Log(rapport);
            string dossier = "Assets/Aubelia/Blueprint/Rapports";
            if (!AssetDatabase.IsValidFolder(dossier))
                AssetDatabase.CreateFolder(
                    "Assets/Aubelia/Blueprint", "Rapports");
            System.IO.File.WriteAllText(dossier +
                "/audit-rtx-lotb-" + carte.Scene + ".txt", rapport);
            AssetDatabase.Refresh();
        }

        static int DrawsGroupeLotB(string cle, int membres,
            Dictionary<string, long> sommetsBatch)
        {
            if (cle.StartsWith("B:"))
            {
                long sommets;
                sommetsBatch.TryGetValue(cle, out sommets);
                return Mathf.Max(1,
                    (int)System.Math.Ceiling(sommets / 64000.0));
            }
            if (cle.StartsWith("I:"))
                return Mathf.Max(1,
                    (int)System.Math.Ceiling(membres / 1023.0));
            return membres;
        }
    }
}
