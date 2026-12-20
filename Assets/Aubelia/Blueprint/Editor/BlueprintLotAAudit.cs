// Aubelia Online — Blueprint lot A, audit complet (2026-12-17).
// Même esprit que les audits Z1 v11 : chiffres attendus nommés,
// défauts listés un par un, aucun verdict inventé. Estimation
// draws statique éditeur (LOD0 actifs, regroupement batching /
// instancing comme l'audit Z1) : plafond avant culling, le
// verdict 60 fps RTX 3050 se fait au Profiler en Play sur le PC.
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aubelia.PortComplet.Monde;

namespace Aubelia.Blueprint.Editor
{
    public static partial class BlueprintLotA
    {
        const int PlafondDraws = 420;

        [MenuItem("Aubelia/Blueprint/Lot A — audit complet (scène active)")]
        public static void AuditComplet()
        {
            var carte = CarteDeLaSceneActive();
            if (carte == null)
            {
                EditorUtility.DisplayDialog("Blueprint lot A",
                    "Ouvre d'abord une des 4 scènes du lot A " +
                    "(T1VilleAbords, T2Foret, T2Falaises, " +
                    "T2Crypte), idéalement après Appliquer + " +
                    "Ctrl+S.", "Compris");
                return;
            }
            _carte = carte;
            var sb = new StringBuilder();
            sb.AppendLine("[Blueprint lot A — audit] " + carte.Nom +
                " (" + carte.CheminScene + ")");

            // Racine couche
            var racines = RacinesLotA(carte);
            sb.AppendLine("Racine lot A : " + racines.Count +
                " (attendu 1 : " + carte.NomRacine + ")");

            // Défilés : groupes + roches par défilé
            int defiles = 0, roches = 0;
            var rochesParDefile = new List<string>();
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!SousRacineLotA(t)) continue;
                if (t.name.StartsWith("Défilé rocheux — "))
                {
                    defiles++;
                    int r = 0;
                    foreach (var e in t
                                 .GetComponentsInChildren<Transform>(
                                     true))
                        if (e.name.StartsWith("Roche défilé "))
                            r++;
                    roches += r;
                    rochesParDefile.Add(t.name + " : " + r +
                        " roche(s)");
                }
            }
            int defilesAttendus = SeuilsDeLaCarte().Length;
            sb.AppendLine("Défilés rocheux : " + defiles + "/" +
                defilesAttendus + ", " + roches + " roche(s) de " +
                "paroi. " + string.Join(" ; ", rochesParDefile));

            // Anciens portails piliers encore actifs
            int anciensActifs = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (t.gameObject.activeInHierarchy &&
                    !SousDave(t) &&
                    t.name.StartsWith("Portail ") &&
                    t.name.Contains(
                        "(piliers pierre + linteau haut + lanternes)"))
                    anciensActifs++;
            sb.AppendLine("Anciens portails piliers/linteau " +
                "actifs : " + anciensActifs + " (attendu 0)");

            // Récoltes / territoires posés sous la racine
            int recoltes = 0, territoires = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!SousRacineLotA(t)) continue;
                if (t.name.StartsWith("Récolte visible — "))
                    recoltes++;
                if (t.name.StartsWith("Territoire "))
                    territoires++;
            }
            sb.AppendLine("Récoltes visibles : " + recoltes + "/" +
                RecoltesDeLaCarte().Length +
                " ; territoires animaux : " + territoires + "/" +
                TerritoiresDeLaCarte().Length);

            // Composition des packs (miroir du runtime : le lot
            // ne peut pas la changer depuis l'éditeur, il la nomme)
            sb.AppendLine(CompositionPacks());

            // Ancrage : volants / enfoncés (hors horizon,
            // lumières, particules, sprites, Dave*)
            int volants = 0, enfonces = 0;
            var exemples = new List<string>();
            foreach (var r in Object.FindObjectsByType<Renderer>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                if (!(r is MeshRenderer)) continue;
                if (SousDave(r.transform)) continue;
                string nom = r.transform.root.name;
                if (nom.Contains("Mountain_L") ||
                    nom.StartsWith("Horizon") ||
                    nom.StartsWith("Store montagnes") ||
                    nom.StartsWith("Grands décors")) continue;
                var b = r.bounds;
                if (b.size.y < 0.3f) continue;
                // Penché baké X-90 : haut exactement ~0, exempté
                // (faux positif connu de l'audit Z1).
                if (Mathf.Abs(b.size.y) < 0.01f) continue;
                float sol = Sol(b.center.x, b.center.z);
                float ecart = b.min.y - sol;
                if (ecart > 0.45f)
                {
                    volants++;
                    if (exemples.Count < 15)
                        exemples.Add("VOLANT " + r.name + " +" +
                            ecart.ToString("0.00") + " m à (" +
                            b.center.x.ToString("0") + "," +
                            b.center.z.ToString("0") + ")");
                }
                else if (ecart < -1.2f && b.size.y < 4f)
                {
                    enfonces++;
                    if (exemples.Count < 15)
                        exemples.Add("ENFONCÉ " + r.name + " " +
                            ecart.ToString("0.00") + " m à (" +
                            b.center.x.ToString("0") + "," +
                            b.center.z.ToString("0") + ")");
                }
            }
            sb.AppendLine("Ancrage : volants " + volants +
                ", enfoncés " + enfonces +
                " (attendu 0/0 hors supports voulus : ponts, " +
                "linteaux, toits — relire les exemples).");
            foreach (var e in exemples) sb.AppendLine("  " + e);

            // Effets : sort en décor actifs + non classés
            int effetsSort = 0, effetsNonClasses = 0;
            var effetsExemples = new List<string>();
            foreach (var ps in Object.FindObjectsByType
                         <ParticleSystem>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!ps.gameObject.activeInHierarchy) continue;
                if (SousDave(ps.transform)) continue;
                if (EstEffetSortDecor(ps.transform))
                {
                    effetsSort++;
                    if (effetsExemples.Count < 15)
                        effetsExemples.Add("EFFET-SORT " + ps.name);
                }
                else
                {
                    string chemin = "";
                    for (var x = ps.transform; x != null;
                         x = x.parent)
                        chemin += x.name.ToLowerInvariant() + "/";
                    bool blanc = false;
                    foreach (var mot in EffetsBlancs)
                        if (chemin.Contains(mot)) blanc = true;
                    if (!blanc)
                    {
                        effetsNonClasses++;
                        if (effetsExemples.Count < 15)
                            effetsExemples.Add(
                                "EFFET-NON-CLASSE " + ps.name +
                                " à " + ps.transform.position);
                    }
                }
            }
            sb.AppendLine("Effets particules actifs : sort en " +
                "décor " + effetsSort + " (attendu 0), non " +
                "classés " + effetsNonClasses + ".");
            foreach (var e in effetsExemples)
                sb.AppendLine("  " + e);

            // LOD cull / lumières / triggers portails
            float seuilMax = 0f;
            int lodTropTot = 0;
            foreach (var groupe in Object.FindObjectsByType<LODGroup>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(groupe.transform)) continue;
                var lods = groupe.GetLODs();
                if (lods.Length == 0) continue;
                float seuil = lods[lods.Length - 1]
                    .screenRelativeTransitionHeight;
                seuilMax = Mathf.Max(seuilMax, seuil);
                if (seuil > 0.004f) lodTropTot++;
            }
            int dirActives = 0, dirSoft = 0, localesOmbres = 0;
            foreach (var l in Object.FindObjectsByType<Light>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!l.gameObject.activeInHierarchy) continue;
                if (l.type == LightType.Directional)
                {
                    dirActives++;
                    if (l.shadows == LightShadows.Soft) dirSoft++;
                }
                else if (l.shadows != LightShadows.None)
                    localesOmbres++;
            }
            int portails = 0, triggers = 0;
            foreach (var a in Object.FindObjectsByType
                         <PointAncrageMonde>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (a.Type != TypeAncrage.Portail) continue;
                // Ville/Abords contigus : ancrages logiques sans
                // téléporteur, exclus du compte attendu.
                if (a.Nom == "portail_abords" &&
                    carte.Id == "t1") continue;
                if (a.Nom == "portail_ville" &&
                    carte.Id == "t1") continue;
                portails++;
                bool trigger = false;
                foreach (var c in a
                             .GetComponentsInChildren<Collider>(true))
                    if (c.isTrigger) trigger = true;
                if (trigger) triggers++;
            }
            sb.AppendLine("Pop-in : LOD cull trop tôt " +
                lodTropTot + " (attendu 0), seuil cull max " +
                (seuilMax * 100f).ToString("0.00") +
                " % écran (attendu ≤ 0,40 %).");
            sb.AppendLine("Lumières : directionnelles actives " +
                dirActives + " dont Soft " + dirSoft +
                " (attendu 1/1), locales avec ombres " +
                localesOmbres + " (attendu 0).");
            sb.AppendLine("Portails (hors ville/Abords continu) : " +
                portails + ", avec trigger " + triggers +
                " (attendu égalité : marcher dans le défilé " +
                "déclenche la transition existante).");

            // Draws estimés + verdict RTX 3050
            sb.AppendLine(EstimerDraws(racines.Count));

            sb.AppendLine("RAPPEL runtime nommé : " +
                "CielPortailsForteresseAubelia pose encore rond " +
                "animé + arche sur les portails hors Z1 et " +
                "ville/Abords. Tant que le correctif hors lot " +
                "(lotA.md) n'est pas appliqué, le rond peut " +
                "réapparaître en Play dans les défilés de cette " +
                "carte. Ne pas déclarer « sans rond » en Play " +
                "avant ce correctif.");
            Debug.Log(sb.ToString());
        }

        // Miroir honnête de la composition runtime connue
        // (BootstrapT1Combat / DirecteurCombatT2, lus le
        // 2026-12-17). Le lot éditeur ne peut pas la réécrire.
        static string CompositionPacks()
        {
            switch (_carte.Id)
            {
                case "t1":
                    return "Packs (runtime BootstrapT1Combat) : " +
                        "scarabées/slimes/lapins/gobelins/loups, " +
                        "une espèce par ancrage, territoires " +
                        "séparés : conforme.";
                case "foret":
                    return "Packs (runtime DirecteurCombatT2) : " +
                        "loups x2, dryades x2, loutres, loup " +
                        "alpha, araignée boss : une espèce par " +
                        "ancrage, territoires séparés : conforme.";
                case "falaises":
                    return "Packs (runtime DirecteurCombatT2) : " +
                        "NON CONFORME, 4 ancrages mélangent deux " +
                        "espèces — monstres_dryades_sud_ouest " +
                        "(dryade+loup), " +
                        "monstres_chauves_centre_nord " +
                        "(chauves+dryade), " +
                        "monstres_loups_sud_centre (loups+" +
                        "dryade), monstres_dryades_sud_est " +
                        "(dryade+loup). Correctif hors lot : " +
                        "une seule espèce par EntreePack dans " +
                        "DirecteurCombatT2.Table(\"falaises\") " +
                        "(effectifs conservés sur l'espèce du " +
                        "nom d'ancrage). Habitat posé pour " +
                        "l'espèce du nom en attendant.";
                case "crypte":
                    return "Packs (runtime DirecteurCombatT2) : " +
                        "rats x2, chauves, slimes de cendre x2, " +
                        "slimes de cristal x2 (+élite même " +
                        "espèce), seuil, Veilleur boss : une " +
                        "espèce par ancrage : conforme.";
                default: return "";
            }
        }

        static string EstimerDraws(int racinesLotA)
        {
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
                            (i == 0 ? lodZero : lodSecondaires)
                                .Add(r);
            }
            lodSecondaires.ExceptWith(lodZero);

            var groupesScene = new HashSet<string>();
            var groupesOmbre = new HashSet<string>();
            var sommetsBatch = new Dictionary<string, long>();
            int renderers = 0, lanceurs = 0, slotsIndiv = 0;
            int slotsIndivOmbre = 0;
            long triangles = 0;
            int couchesTerrainMax = 0;

            foreach (var terrain in Object.FindObjectsByType<Terrain>(
                         FindObjectsSortMode.None))
                if (terrain.terrainData != null)
                    couchesTerrainMax = Mathf.Max(couchesTerrainMax,
                        terrain.terrainData.terrainLayers.Length);

            foreach (var r in Object.FindObjectsByType<Renderer>(
                         FindObjectsSortMode.None))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                if (!r.enabled) continue;
                if (lodSecondaires.Contains(r)) continue;
                if (r is ParticleSystemRenderer) continue;
                renderers++;
                bool ombre = r.shadowCastingMode !=
                             ShadowCastingMode.Off;
                if (ombre) lanceurs++;
                var mesh = MeshDe(r);
                if (mesh != null)
                    triangles += mesh.triangles.Length / 3;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var mat = mats[i];
                    bool batching = (GameObjectUtility
                        .GetStaticEditorFlags(r.gameObject) &
                        StaticEditorFlags.BatchingStatic) != 0 &&
                        r is MeshRenderer;
                    bool instancing = !srpBatcher && mat != null &&
                        mat.enableInstancing &&
                        r is MeshRenderer && mesh != null;
                    string cle;
                    if (batching)
                    {
                        cle = "B:" + (mat != null
                            ? mat.GetInstanceID().ToString()
                            : "null");
                        long sommets;
                        sommetsBatch.TryGetValue(cle, out sommets);
                        sommetsBatch[cle] = sommets +
                            (mesh != null ? mesh.vertexCount : 0);
                    }
                    else if (instancing)
                    {
                        cle = "I:" + mesh.GetInstanceID() + ":" +
                            mat.GetInstanceID() + ":" + i;
                    }
                    else
                    {
                        slotsIndiv++;
                        if (ombre) slotsIndivOmbre++;
                        continue;
                    }
                    groupesScene.Add(cle);
                    if (ombre) groupesOmbre.Add(cle);
                }
            }

            // Chunks batching : ceil(sommets/64000) par matériau.
            int drawsBatch = 0;
            foreach (var kv in sommetsBatch)
                drawsBatch += Mathf.Max(1,
                    (int)System.Math.Ceiling(kv.Value / 64000.0));
            int groupesNonBatch = 0;
            foreach (var cle in groupesScene)
                if (!cle.StartsWith("B:")) groupesNonBatch++;
            int drawsScene = drawsBatch + groupesNonBatch +
                             slotsIndiv;
            int drawsOmbre = groupesOmbre.Count + slotsIndivOmbre;

            var raisons = new List<string>();
            if (drawsScene > PlafondDraws)
                raisons.Add("draws scène estimés " + drawsScene +
                    " > " + PlafondDraws);
            if (urp == null)
                raisons.Add("asset URP courant introuvable");
            else if (urp.shadowDistance > 70f)
                raisons.Add("shadowDistance URP " +
                    urp.shadowDistance + " m > 70 m (appliquer " +
                    "le préréglage Moyen en Play)");
            if (couchesTerrainMax > 4)
                raisons.Add("couches terrain " + couchesTerrainMax +
                    " > 4");
            if (racinesLotA != 1)
                raisons.Add("racine lot A = " + racinesLotA +
                    " (attendu 1, appliquer le lot d'abord)");

            return "Audit RTX 3050 (estimation statique avant " +
                "culling, LOD0 actifs) : " + renderers +
                " renderer(s), " + lanceurs + " lanceur(s) " +
                "d'ombre, " + triangles + " triangle(s), draws " +
                "scène estimés " + drawsScene + " / " +
                PlafondDraws + " (batching " + drawsBatch +
                " en chunks 64k sommets, groupes instancing " +
                groupesNonBatch + ", slots individuels " +
                slotsIndiv + (srpBatcher
                    ? ", SRP Batcher actif : instancing compté " +
                      "individuel, setpass réduit non modélisé"
                    : "") + "), draws ombre estimés " +
                drawsOmbre + " (borne haute x" + cascades +
                " cascades = " + drawsOmbre * cascades +
                "), couches terrain max " + couchesTerrainMax +
                ". Verdict : " + (raisons.Count == 0
                    ? "conforme au plafond blueprint (le 60 fps " +
                      "reste à prouver au Profiler en Play)."
                    : "NON conforme / à corriger : " +
                      string.Join(" ; ", raisons) + ".");
        }

        static Mesh MeshDe(Renderer r)
        {
            var mf = r.GetComponent<MeshFilter>();
            if (mf != null) return mf.sharedMesh;
            var skinned = r as SkinnedMeshRenderer;
            return skinned != null ? skinned.sharedMesh : null;
        }
    }
}
