// Aubelia - integration packs Store en batchmode (2026-12-16 soir).
// ExecuteMethod : Aubelia.StorePacks.Editor.StorePacksBatchAubelia.ToutIntegrer
// Aucun dialogue, aucune scene de Dave touchee, aucune sauvegarde lue/ecrite.
// Wrappers Rocks/Village, copies VFX sanitisees, audits et rapports.
// Les scenes de test et la tournee Play se font ensuite (QA separee).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aubelia.StorePacks.Editor
{
    public static class StorePacksBatchAubelia
    {
        [MenuItem("Aubelia/Store packs/9 - Tout integrer (batch, sans dialogue)")]
        public static void ToutIntegrer()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Integration batch packs Store - " +
                          DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("Unity " + Application.unityVersion +
                          " - aucun dialogue, scenes de Dave intactes.");
            sb.AppendLine();
            try
            {
                Audit(sb);
                Wrappers(sb, "rocks", new Color(0.82f, 0.88f, 0.95f, 1f), 0.55f, false);
                Wrappers(sb, "village", new Color(0.96f, 0.92f, 0.86f, 1f), 0.35f, true);
                Wrappers(sb, "village-repli", new Color(0.96f, 0.92f, 0.86f, 1f), 0.35f, true);
                Animations(sb);
                Vfx(sb);
                ShoreLine(sb);
            }
            catch (Exception e)
            {
                sb.AppendLine("## ERREUR BATCH");
                sb.AppendLine(e.ToString());
                Debug.LogError("[StorePacksBatch] " + e);
            }
            var rapport = CatalogueStoreAubelia.EcrireRapport("integration-batch", sb.ToString());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[StorePacksBatch] TERMINE rapport=" + rapport);
        }

        [MenuItem("Aubelia/Store packs/10 - Scenes de test (batch, sans dialogue)")]
        public static void ScenesDeTest()
        {
            CatalogueStoreAubelia.SansDialogue = true;
            try
            {
                MenusEauMontagnesVillage.RocksSceneTest();
                SauverSceneTest();
                MenusEauMontagnesVillage.VillageSceneTest();
                SauverSceneTest();
                MenusEauMontagnesVillage.ShoreLineSceneTest();
                SauverSceneTest();
                MenusAnimationsVfx.ControllerTest();
                SauverSceneTest();
                Debug.Log("[StorePacksBatch] SCENES TEST TERMINEES");
            }
            catch (Exception e)
            {
                Debug.LogError("[StorePacksBatch] Scenes test : " + e);
            }
            finally
            {
                CatalogueStoreAubelia.SansDialogue = false;
            }
        }

        [MenuItem("Aubelia/Store packs/11 - Ouvrir test Rocks")]
        public static void OuvrirRocks() { OuvrirTest("TestStore_RocksAnneau"); }
        [MenuItem("Aubelia/Store packs/12 - Ouvrir test Village")]
        public static void OuvrirVillage() { OuvrirTest("TestStore_VillageRue"); }
        [MenuItem("Aubelia/Store packs/13 - Ouvrir test ShoreLine")]
        public static void OuvrirShoreLine() { OuvrirTest("TestStore_ShoreLine"); }
        [MenuItem("Aubelia/Store packs/14 - Ouvrir test Animations")]
        public static void OuvrirAnimations() { OuvrirTest("TestStore_Animations"); }

        static void OuvrirTest(string nom)
        {
            SauverSceneTest();
            EditorSceneManager.OpenScene(
                CatalogueStoreAubelia.ScenesTest + "/" + nom + ".unity");
            Debug.Log("[StorePacksBatch] Scene test ouverte : " + nom);
        }

        static void SauverSceneTest()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != null && scene.path.Contains("/ScenesTest/"))
                EditorSceneManager.SaveScene(scene);
        }

        static void Audit(StringBuilder sb)
        {
            sb.AppendLine("## Audit (dossiers reels)");
            foreach (var pack in CatalogueStoreAubelia.Packs)
            {
                var tout = CatalogueStoreAubelia.CheminsDuPack(pack, "");
                var prefabs = CatalogueStoreAubelia.CheminsDuPack(pack, " t:Prefab")
                    .Where(c => !CatalogueStoreAubelia.EstSceneDemo(c)).ToList();
                var clips = CatalogueStoreAubelia.CheminsDuPack(pack, " t:AnimationClip");
                var mats = CatalogueStoreAubelia.CheminsDuPack(pack, " t:Material");
                sb.AppendLine("- `" + pack.Id + "` " + pack.Nom + " : " +
                    tout.Count + " assets, " + prefabs.Count + " prefabs, " +
                    clips.Count + " fichiers clips, " + mats.Count + " materiaux");
            }
            sb.AppendLine();
        }

        static void Wrappers(StringBuilder sb, string packId, Color teinte,
                             float desaturation, bool ancreEnseigne)
        {
            var pack = CatalogueStoreAubelia.ParId(packId);
            var prefabs = CatalogueStoreAubelia.CheminsDuPack(pack, " t:Prefab")
                .Where(c => !CatalogueStoreAubelia.EstSceneDemo(c)).ToList();
            sb.AppendLine("## Wrappers " + pack.Nom + " : " + prefabs.Count + " prefabs");
            sb.AppendLine("| Prefab | Taille (m) | Triangles | LOD | Wrapper |");
            sb.AppendLine("|---|---|---|---|---|");
            var faits = 0;
            foreach (var chemin in prefabs)
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                if (source == null) continue;
                string wrapper;
                try
                {
                    wrapper = MenusStoreAubelia.CreerWrapper(
                        chemin, pack.Id, teinte, desaturation, true);
                    if (ancreEnseigne) MenusEauMontagnesVillage.AjouterAncreEnseigne(wrapper);
                }
                catch (Exception e)
                {
                    sb.AppendLine("| " + source.name + " | ECHEC " + e.Message + " | | | |");
                    continue;
                }
                faits++;
                var b = MenusStoreAubelia.Bornes(source);
                var lod = source.GetComponentInChildren<LODGroup>(true) != null ? "oui" : "non";
                sb.AppendLine("| " + source.name + " | " +
                    b.size.x.ToString("0.0") + "x" + b.size.y.ToString("0.0") + "x" +
                    b.size.z.ToString("0.0") + " | " +
                    MenusStoreAubelia.Triangles(source) + " | " + lod +
                    " | `" + wrapper + "` |");
            }
            sb.AppendLine("- Wrappers presents : " + faits + "/" + prefabs.Count);
            sb.AppendLine();
            AssetDatabase.SaveAssets();
        }

        static void Animations(StringBuilder sb)
        {
            sb.AppendLine("## Animations Store (clips reels, sous-assets FBX inclus)");
            foreach (var id in new[] { "anim-sort", "anim-melee", "anim-rpg" })
            {
                var pack = CatalogueStoreAubelia.ParId(id);
                var fichiers = CatalogueStoreAubelia.CheminsDuPack(pack, " t:AnimationClip");
                var clips = fichiers
                    .SelectMany(c => AssetDatabase.LoadAllAssetsAtPath(c)
                        .OfType<AnimationClip>()
                        .Select(clip => new { Chemin = c, Clip = clip }))
                    .ToList();
                sb.AppendLine("### " + pack.Nom + " : " + clips.Count + " clips (" +
                    clips.Count(c => c.Clip.isHumanMotion) + " Humanoid)");
                foreach (var c in clips.Take(80))
                    sb.AppendLine("- `" + c.Clip.name + "` " +
                        c.Clip.length.ToString("0.00") + "s boucle=" +
                        (c.Clip.isLooping ? "oui" : "non") + " humanoid=" +
                        (c.Clip.isHumanMotion ? "oui" : "NON") + " root=" +
                        (c.Clip.hasRootCurves ? "oui" : "non") +
                        " <- `" + c.Chemin + "`");
                if (clips.Count > 80)
                    sb.AppendLine("- ... +" + (clips.Count - 80) + " autres clips");
            }
            var avatars = AssetDatabase.FindAssets("t:Avatar")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !p.StartsWith(CatalogueStoreAubelia.Racine)).ToList();
            sb.AppendLine("- Avatars Humanoid dans le projet : " + avatars.Count);
            foreach (var a in avatars.Take(20)) sb.AppendLine("  - `" + a + "`");
            sb.AppendLine("- Adoption : seulement si le clip gagne en zoom contre UAL CC0.");
            sb.AppendLine();
        }

        static void Vfx(StringBuilder sb)
        {
            sb.AppendLine("## VFX Store -> Resources/AubeliaVfxStore (sanitises)");
            Directory.CreateDirectory("Assets/Resources/AubeliaVfxStore");
            var faits = new HashSet<string>();
            foreach (var id in new[] { "vfx-hovl", "vfx-cartoon", "vfx-particle", "vfx-cercle" })
            {
                var pack = CatalogueStoreAubelia.ParId(id);
                var prefabs = CatalogueStoreAubelia.CheminsDuPack(pack, " t:Prefab")
                    .Where(c => !CatalogueStoreAubelia.EstSceneDemo(c)).ToList();
                var particules = 0;
                foreach (var chemin in prefabs)
                {
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                    if (source == null) continue;
                    var ps = source.GetComponentsInChildren<ParticleSystem>(true);
                    if (ps.Length == 0) continue;
                    particules++;
                    var cible = MenusAnimationsVfx.NomCible(source.name);
                    if (faits.Contains(cible)) continue;
                    var destination = "Assets/Resources/AubeliaVfxStore/" + cible + ".prefab";
                    if (File.Exists(destination))
                    {
                        sb.AppendLine("- `" + cible + "` deja present, inchange (candidat " +
                                      pack.Id + " ignore : " + chemin + ")");
                        faits.Add(cible);
                        continue;
                    }
                    if (!AssetDatabase.CopyAsset(chemin, destination))
                    {
                        sb.AppendLine("- ECHEC copie " + chemin);
                        continue;
                    }
                    MenusAnimationsVfx.Sanitiser(destination);
                    faits.Add(cible);
                    sb.AppendLine("- `" + cible + "` <- " + chemin +
                        " (maxParticles source " + ps.Sum(p => p.main.maxParticles) +
                        ", plafonne 600/systeme)");
                }
                sb.AppendLine("- " + pack.Nom + " : " + prefabs.Count +
                              " prefabs, " + particules + " avec particules");
            }
            sb.AppendLine("- Noms cibles traites : " + faits.Count +
                          " ; validation Play : impact torse, depart arme, bottes visibles.");
            sb.AppendLine();
            AssetDatabase.SaveAssets();
        }

        static void ShoreLine(StringBuilder sb)
        {
            var pack = CatalogueStoreAubelia.ParId("shoreline");
            var mats = CatalogueStoreAubelia.CheminsDuPack(pack, " t:Material");
            var prefabs = CatalogueStoreAubelia.CheminsDuPack(pack, " t:Prefab");
            sb.AppendLine("## ShoreLine");
            sb.AppendLine("- Prefabs : " + prefabs.Count + " ; materiaux : " + mats.Count);
            foreach (var m in mats.Take(30)) sb.AppendLine("  - `" + m + "`");
            sb.AppendLine("- API ripples : voir rapport shoreline-api (reflection).");
            sb.AppendLine("- Fontaine/cascade gardent l'art Aubelia ; ShoreLine = riviere/lac a valider en Play.");
            sb.AppendLine();
        }
    }
}
