// Aubelia Online — PERF/LOD (2026-12-15, local, aucun transfert).
// Application du constat T5 (Docs/port-complet-20261215/
// t5-parite-perf-durcissement.md : aucun LODGroup, instancing limite)
// sans degrader le design valide et sans toucher aux placements de
// Dave : LOD nature dans NatureVolumetriqueP1, fusion = static
// batching (fusion au build, pieces toujours editables dans
// l'editeur, jamais de mesh fusionne destructeur), instancing sur
// materiaux partages. Budgets RTX 3050 : ville 350 / foret 400 draw
// calls (BudgetsPerfMondeT5). Unity absent de la VM : audit editeur
// et estimations seulement, aucun fps pretendu, verdict Play sur le
// PC de Dave. Detail : Docs/perf-lod.md.
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aubelia.PortComplet.Monde.PerfLod.Editor
{
    public static class OptimisationPerfLod
    {
        /// <summary>Fusion statique (static batching) d'un decor fixe.
        /// BatchingStatic seulement : pas d'occlusion/GI imposes, la
        /// piece reste deplacable dans l'editeur (fusion recalculee
        /// au build/Play). Ne jamais appliquer a un objet anime,
        /// physique ou interactif mobile (volant de vanne, portes
        /// battantes, PNJ, objets ramassables).</summary>
        public static void MarquerFusionStatique(GameObject go)
        {
            if (go == null) return;
            var flags = GameObjectUtility.GetStaticEditorFlags(go);
            GameObjectUtility.SetStaticEditorFlags(go,
                flags | StaticEditorFlags.BatchingStatic);
        }

        public static bool EstFusionStatique(GameObject go)
        {
            return go != null && (GameObjectUtility
                .GetStaticEditorFlags(go)
                & StaticEditorFlags.BatchingStatic) != 0;
        }

        [MenuItem("Aubelia/Perf LOD/Auditer la scene ouverte (budgets RTX 3050)")]
        public static void AuditerScene()
        {
            // Renderers LOD1+ exclus du compte courant (un seul niveau
            // dessine a la fois) ; le pire cas LOD0 est estime.
            var horsLod0 = new HashSet<Renderer>();
            var groupes = Object.FindObjectsByType<LODGroup>(
                FindObjectsSortMode.None);
            foreach (var g in groupes)
            {
                var lods = g.GetLODs();
                for (int i = 1; i < lods.Length; i++)
                    foreach (var r in lods[i].renderers)
                        if (r != null) horsLod0.Add(r);
            }

            int rendus = 0, sousMeshes = 0, statiques = 0;
            long triangles = 0;
            var materiaux = new HashSet<Material>();
            // Estimation apres batching : un groupe (mesh+materiau)
            // instancie ou statique compte pour 1 draw call par
            // sous-mesh ; le reste compte plein tarif. Estimation
            // editeur, a confirmer au Frame Debugger en Play.
            var groupesBatch = new HashSet<string>();
            int nonBatches = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(
                         FindObjectsSortMode.None))
            {
                if (horsLod0.Contains(r) || !r.gameObject.activeInHierarchy)
                    continue;
                rendus++;
                var filtre = r.GetComponent<MeshFilter>();
                var mesh = filtre != null ? filtre.sharedMesh : null;
                int nbSous = mesh != null ? mesh.subMeshCount : 1;
                sousMeshes += nbSous;
                if (mesh != null)
                    for (int i = 0; i < mesh.subMeshCount; i++)
                        triangles += (long)mesh.GetIndexCount(i) / 3;
                bool statique = EstFusionStatique(r.gameObject);
                if (statique) statiques++;
                for (int i = 0; i < r.sharedMaterials.Length; i++)
                {
                    var m = r.sharedMaterials[i];
                    if (m == null) continue;
                    materiaux.Add(m);
                    bool batchable = statique || m.enableInstancing;
                    if (batchable && mesh != null)
                        groupesBatch.Add(mesh.GetInstanceID() + ":"
                            + m.GetInstanceID() + ":" + i);
                    else
                        nonBatches++;
                }
            }
            int estimation = groupesBatch.Count + nonBatches;
            int vents = Object.FindObjectsByType<VentNature>(
                FindObjectsSortMode.None).Length;
            Debug.Log("[Perf LOD] Scene ouverte (pire cas LOD0, hors "
                + "ombres/UI/particules) : " + rendus + " rendus, "
                + sousMeshes + " sous-meshes bruts, ~" + estimation
                + " draw calls apres instancing/fusion statique ("
                + groupesBatch.Count + " groupes batches + "
                + nonBatches + " non batches), " + materiaux.Count
                + " materiaux, " + (triangles / 1000) + " k triangles, "
                + groupes.Length + " LODGroup, " + statiques
                + " rendus fusion statique, " + vents + " VentNature. "
                + "Budgets RTX 3050 Moyen : ville 350, foret 400, "
                + "carte elementaire 420 draw calls vue pic. "
                + "Estimation editeur : confirmer Profiler + Frame "
                + "Debugger en Play sur le PC de Dave.");
        }

        [MenuItem("Aubelia/Perf LOD/Appliquer fusion+instancing a la selection")]
        public static void AppliquerSelection()
        {
            int marques = 0, ignores = 0;
            var materiaux = new HashSet<Material>();
            foreach (var racine in Selection.gameObjects)
            {
                foreach (var r in racine
                             .GetComponentsInChildren<MeshRenderer>(true))
                {
                    // Garde-fous : jamais de fusion sur anime/physique/
                    // vent/LOD (nature deja optimisee par son builder).
                    if (r.GetComponentInParent<Rigidbody>() != null
                        || r.GetComponentInParent<Animator>() != null
                        || r.GetComponentInParent<VentNature>() != null
                        || r.GetComponentInParent<LODGroup>() != null)
                    { ignores++; continue; }
                    Undo.RecordObject(r.gameObject, "Perf LOD fusion");
                    MarquerFusionStatique(r.gameObject);
                    marques++;
                    foreach (var m in r.sharedMaterials)
                        if (m != null) materiaux.Add(m);
                }
            }
            foreach (var m in materiaux)
            {
                if (m.enableInstancing) continue;
                Undo.RecordObject(m, "Perf LOD instancing");
                m.enableInstancing = true;
                EditorUtility.SetDirty(m);
            }
            Debug.Log("[Perf LOD] Selection : " + marques
                + " rendus marques fusion statique, " + materiaux.Count
                + " materiaux instancing actif, " + ignores
                + " ignores (anime/physique/vent/LOD). Placements "
                + "inchages, annulable (Ctrl+Z).");
        }

        /// <summary>Checklist ProjectSettings en LECTURE SEULE :
        /// compare l'etat du projet ouvert aux cibles perf-lod.md,
        /// n'ecrit rien (ne jamais ecraser les reglages du PC de
        /// Dave depuis la VM ; ProjectSettings/ ne contient que
        /// ProjectVersion.txt cote VM).</summary>
        [MenuItem("Aubelia/Perf LOD/Verifier ProjectSettings (lecture seule)")]
        public static void VerifierProjectSettings()
        {
            var lignes = new List<string>();
            lignes.Add("Produit : " + PlayerSettings.productName
                + " (cible : Aubelia Online)");
            lignes.Add("Resolution defaut : "
                + PlayerSettings.defaultScreenWidth + "x"
                + PlayerSettings.defaultScreenHeight
                + " (cible : 1920x1080, fenetre plein ecran)");
            lignes.Add("Niveaux qualite : "
                + string.Join(", ", QualitySettings.names)
                + " ; actif index " + QualitySettings.GetQualityLevel()
                + " (cible : 4 niveaux Faible/Moyen/Eleve/Ultra, "
                + "defaut Moyen, prereglages T5)");
            lignes.Add("Ombres distance : "
                + QualitySettings.shadowDistance
                + " m (cible Moyen 70, Faible 45, Eleve 100)");
            lignes.Add("LOD bias : " + QualitySettings.lodBias
                + " (cible Moyen 1,0 ; Faible 0,7 ; Eleve 1,4)");
            lignes.Add("Texture mipmap limite : "
                + QualitySettings.globalTextureMipmapLimit
                + " (cible 0 = sols HQ 2K pleins, Faible seul = 1)");
            lignes.Add("VSync : " + QualitySettings.vSyncCount
                + " (cible Moyen 1, plafond 60 fps)");

            var pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline == null)
                lignes.Add("URP : aucun asset pipeline assigne "
                    + "(a brancher sur le PC, voir Docs/perf-lod.md)");
            else
            {
                lignes.Add("URP asset : " + pipeline.name
                    + " (cibles Moyen : render scale 1,0, MSAA 2x, "
                    + "ombres 70 m cascades 2-4, SRP Batcher ON, "
                    + "HDR off sauf besoin prouve)");
                foreach (var prop in new[] { "renderScale",
                             "msaaSampleCount", "shadowDistance",
                             "supportsHDR" })
                {
                    var pi = pipeline.GetType().GetProperty(prop,
                        BindingFlags.Public | BindingFlags.Instance);
                    if (pi != null)
                        lignes.Add("  URP." + prop + " = "
                            + pi.GetValue(pipeline));
                }
            }

            int scenes = 0;
            foreach (var s in EditorBuildSettings.scenes)
                if (s.enabled) scenes++;
            lignes.Add("BuildSettings : " + scenes
                + " scenes activees (cible : accueil + 27 scenes T4, "
                + "generees par builders sur le PC)");
            lignes.Add("Lecture seule : rien n'a ete modifie.");
            Debug.Log("[Perf LOD] ProjectSettings vs cibles :\n- "
                + string.Join("\n- ", lignes));
        }
    }
}
