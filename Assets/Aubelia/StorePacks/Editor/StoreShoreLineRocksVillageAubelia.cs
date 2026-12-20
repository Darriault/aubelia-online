// Aubelia - menus ShoreLine (eau), Rocks (montagnes), Village (2026-12-16).
// Chaque menu commence par detecter le pack : absent = message clair,
// rien n'est cree. Present = wrappers Aubelia + scene de test separee +
// rapport. Aucune pose dans les vraies maps sans verdict Play de Dave.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using Aubelia.StorePacks.Runtime;

namespace Aubelia.StorePacks.Editor
{
    public static class MenusEauMontagnesVillage
    {
        static bool PackAbsent(PackStore pack, List<string> prefabs)
        {
            if (prefabs.Count > 0) return false;
            EditorUtility.DisplayDialog(pack.Nom + " - pas encore importe",
                "Aucun prefab trouve pour ce pack.\n\n" +
                "1. Ajouter le pack au compte Unity de Dave (0,00 $, sans label Restricted) :\n" + pack.Url + "\n" +
                "2. Backup date + MD5 (backup-avant-import.ps1) ;\n" +
                "3. Package Manager > My Assets, ou menu Aubelia > Store packs > Importer en SELECTIF ;\n" +
                "4. Relancer ce menu.\n\nRien n'a ete modifie.", "OK");
            return true;
        }

        // ---------- ShoreLine : eau ripples ----------
        [MenuItem("Aubelia/Store packs/ShoreLine eau/1 - Detecter API ripples (rapport)")]
        public static void ShoreLineApi()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# ShoreLine - detection API (reflection, sans dependance compilee)");
            sb.AppendLine("Aucun appel n'est fait ici : on liste seulement ce que le pack expose,");
            sb.AppendLine("pour brancher ContactRipplesStoreAubelia sur la vraie API apres import.");
            sb.AppendLine();
            var types = new List<Type>();
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type[] candidats;
                try { candidats = asm.GetTypes(); }
                catch (ReflectionTypeLoadException e)
                { candidats = e.Types.Where(t => t != null).ToArray(); }
                types.AddRange(candidats.Where(t =>
                    t.FullName != null &&
                    (t.FullName.IndexOf("Shore", StringComparison.OrdinalIgnoreCase) >= 0 ||
                     t.FullName.IndexOf("SurfaceEffect", StringComparison.OrdinalIgnoreCase) >= 0)));
            }
            if (types.Count == 0)
                sb.AppendLine("**Aucun type ShoreLine charge** : pack non importe (etat attendu avant le PC).");
            foreach (var t in types.OrderBy(t => t.FullName))
            {
                sb.AppendLine("## `" + t.FullName + "` (" + t.Assembly.GetName().Name + ")");
                foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance |
                                               BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    var n = m.Name.ToLowerInvariant();
                    if (n.Contains("ripple") || n.Contains("wake") ||
                        n.Contains("surface") || n.Contains("height") ||
                        n.Contains("splash") || n.Contains("effect"))
                        sb.AppendLine("- `" + m.Name + "(" +
                            string.Join(", ", m.GetParameters()
                                .Select(p => p.ParameterType.Name + " " + p.Name)) + ")`");
                }
                sb.AppendLine();
            }
            var chemin = CatalogueStoreAubelia.EcrireRapport("shoreline-api", sb.ToString());
            EditorUtility.DisplayDialog("ShoreLine API",
                types.Count == 0
                    ? "Pack non importe : aucun type ShoreLine. Rapport : " + chemin
                    : types.Count + " types trouves. Rapport : " + chemin, "OK");
        }

        [MenuItem("Aubelia/Store packs/ShoreLine eau/2 - Scene test riviere + contact ripples")]
        public static void ShoreLineSceneTest()
        {
            var pack = CatalogueStoreAubelia.ParId("shoreline");
            var prefabs = CatalogueStoreAubelia.CheminsDuPack(pack, " t:Prefab")
                .Where(c => !CatalogueStoreAubelia.EstSceneDemo(c)).ToList();
            var materiaux = CatalogueStoreAubelia.CheminsDuPack(pack, " t:Material");
            if (prefabs.Count == 0 && materiaux.Count == 0)
            { PackAbsent(pack, prefabs); return; }
            if (!CatalogueStoreAubelia.Confirmer("Scene test ShoreLine",
                "Cree une scene de TEST separee (riviere ShoreLine + zone de contact ripples). " +
                "Fontaine, cascade et maps de Dave intacts. La pose reelle attend le verdict Play."))
                return;
            var scene = MenusStoreAubelia.NouvelleSceneTest("TestStore_ShoreLine");
            if (!scene.IsValid()) return;
            GameObject eau = null;
            if (prefabs.Count > 0)
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(prefabs[0]);
                eau = (GameObject)PrefabUtility.InstantiatePrefab(source);
                eau.name = "Eau ShoreLine (test, prefab du pack)";
            }
            else
            {
                eau = GameObject.CreatePrimitive(PrimitiveType.Plane);
                eau.name = "Eau ShoreLine (test, materiau du pack sur plan)";
                eau.GetComponent<Renderer>().sharedMaterial =
                    AssetDatabase.LoadAssetAtPath<Material>(materiaux[0]);
            }
            eau.transform.position = new Vector3(0f, 0.05f, 0f);
            eau.transform.localScale = new Vector3(2.4f, 1f, 1.2f);
            // Zone de contact : le pont runtime cherche l'API ripples du
            // pack par reflection au contact personnage/Rigidbody, sinon
            // il ne fait rien (EauAnimeeAubelia reste la base validee).
            var zone = new GameObject("Contact ripples (trigger, pont reflection)");
            zone.transform.position = new Vector3(0f, 0.4f, 0f);
            var boite = zone.AddComponent<BoxCollider>();
            boite.isTrigger = true;
            boite.size = new Vector3(20f, 1.2f, 10f);
            zone.AddComponent<ContactRipplesStoreAubelia>();
            var sb = new StringBuilder();
            sb.AppendLine("# ShoreLine - scene test");
            sb.AppendLine("- Prefab/materiau pose : " +
                (prefabs.Count > 0 ? prefabs[0] : materiaux[0]));
            sb.AppendLine("- Autres prefabs du pack : " + Math.Max(0, prefabs.Count - 1));
            sb.AppendLine("- A verifier en Play : ecume de rive, profondeur, caustiques,");
            sb.AppendLine("  ripples au pas/saut, perf RTX 3050, style vs references Corepunk/RO3.");
            sb.AppendLine("- Fontaine et cascade : art Aubelia inchange, jamais remplace par ce test.");
            CatalogueStoreAubelia.EcrireRapport("shoreline-scene-test", sb.ToString());
            Selection.activeGameObject = eau;
        }

        // ---------- Rocks : montagnes ----------
        [MenuItem("Aubelia/Store packs/Rocks montagnes/1 - Wrappers recolorés + catalogue")]
        public static void RocksWrappers()
        {
            var pack = CatalogueStoreAubelia.ParId("rocks");
            var prefabs = CatalogueStoreAubelia.CheminsDuPack(pack, " t:Prefab")
                .Where(c => !CatalogueStoreAubelia.EstSceneDemo(c)).ToList();
            if (PackAbsent(pack, prefabs)) return;
            if (!CatalogueStoreAubelia.Confirmer("Wrappers Rocks",
                prefabs.Count + " prefabs trouves. Creer les copies Aubelia " +
                "(materiaux clones gris-bleute/olive desatures, colliders statiques, LOD conserve) ? " +
                "Originaux intacts, aucune pose dans les maps."))
                return;
            // Teinte gris-bleute douce, desaturation forte : jamais lime.
            var teinte = new Color(0.82f, 0.88f, 0.95f, 1f);
            var sb = new StringBuilder();
            sb.AppendLine("# Rocks and Terrains - catalogue wrappers Aubelia");
            sb.AppendLine("| Prefab | Taille (m) | Triangles | LOD | Wrapper |");
            sb.AppendLine("|---|---|---|---|---|");
            foreach (var chemin in prefabs)
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                if (source == null) continue;
                var wrapper = MenusStoreAubelia.CreerWrapper(
                    chemin, pack.Id, teinte, 0.55f, true);
                var b = MenusStoreAubelia.Bornes(source);
                var lod = source.GetComponentInChildren<LODGroup>(true) != null
                    ? "oui" : "**NON - a surveiller perf**";
                sb.AppendLine("| " + source.name + " | " +
                    b.size.x.ToString("0.0") + "x" + b.size.y.ToString("0.0") +
                    "x" + b.size.z.ToString("0.0") + " | " +
                    MenusStoreAubelia.Triangles(source) + " | " + lod +
                    " | `" + wrapper + "` |");
            }
            sb.AppendLine();
            sb.AppendLine("Pose future (apres verdict Play) : anneaux en bordure seulement,");
            sb.AppendLine("sud bas pour la camera basse, centres de combat/place/portails degages,");
            sb.AppendLine("place presque sans vegetation (regle Dave), repetition cassee par rotation/echelle.");
            var rapport = CatalogueStoreAubelia.EcrireRapport("rocks-catalogue", sb.ToString());
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Rocks wrappers",
                "Termine. Catalogue : " + rapport, "OK");
        }

        [MenuItem("Aubelia/Store packs/Rocks montagnes/2 - Scene test anneau de montagnes")]
        public static void RocksSceneTest()
        {
            SceneTestGrille("rocks", "TestStore_RocksAnneau", 16, 34f, 18f,
                "Anneau de test : verifier silhouette, recoloration, LOD et perf. " +
                "Aucune map reelle touchee.");
        }

        // ---------- Village ----------
        [MenuItem("Aubelia/Store packs/Village/1 - Wrappers recolorés + catalogue")]
        public static void VillageWrappers()
        {
            var pack = CatalogueStoreAubelia.ParId("village");
            var prefabs = CatalogueStoreAubelia.CheminsDuPack(pack, " t:Prefab")
                .Where(c => !CatalogueStoreAubelia.EstSceneDemo(c)).ToList();
            if (prefabs.Count == 0)
            {
                pack = CatalogueStoreAubelia.ParId("village-repli");
                prefabs = CatalogueStoreAubelia.CheminsDuPack(pack, " t:Prefab")
                    .Where(c => !CatalogueStoreAubelia.EstSceneDemo(c)).ToList();
            }
            if (PackAbsent(pack, prefabs)) return;
            if (!CatalogueStoreAubelia.Confirmer("Wrappers Village",
                prefabs.Count + " prefabs (" + pack.Nom + "). Creer les copies Aubelia " +
                "(materiaux clones palette douce, colliders statiques, ancre enseigne/porte) ? " +
                "Ville de Dave, enseignes et placements intacts."))
                return;
            var teinte = new Color(0.96f, 0.92f, 0.86f, 1f); // chaud doux Aubelia
            var sb = new StringBuilder();
            sb.AppendLine("# Village - catalogue wrappers Aubelia (" + pack.Nom + ")");
            sb.AppendLine("Echelle a comparer au joueur (~1,7 m) et aux portes Aubelia en Play.");
            sb.AppendLine("| Prefab | Taille (m) | Triangles | Wrapper |");
            sb.AppendLine("|---|---|---|---|");
            foreach (var chemin in prefabs)
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                if (source == null) continue;
                var wrapper = MenusStoreAubelia.CreerWrapper(
                    chemin, pack.Id, teinte, 0.35f, true);
                AjouterAncreEnseigne(wrapper);
                var b = MenusStoreAubelia.Bornes(source);
                sb.AppendLine("| " + source.name + " | " +
                    b.size.x.ToString("0.0") + "x" + b.size.y.ToString("0.0") +
                    "x" + b.size.z.ToString("0.0") + " | " +
                    MenusStoreAubelia.Triangles(source) + " | `" + wrapper + "` |");
            }
            sb.AppendLine();
            sb.AppendLine("Pose future (apres verdict Play) : silhouettes dediees seulement,");
            sb.AppendLine("espacement juste milieu (ni serre ni trop loin, correction 16 dec.),");
            sb.AppendLine("sol moins mineral que la nappe pierre rejetee, place degagee.");
            var rapport = CatalogueStoreAubelia.EcrireRapport("village-catalogue", sb.ToString());
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Village wrappers",
                "Termine. Catalogue : " + rapport, "OK");
        }

        [MenuItem("Aubelia/Store packs/Village/2 - Scene test rue de village")]
        public static void VillageSceneTest()
        {
            var id = CatalogueStoreAubelia.CheminsDuPack(
                        CatalogueStoreAubelia.ParId("village"), " t:Prefab").Count > 0
                ? "village" : "village-repli";
            SceneTestGrille(id, "TestStore_VillageRue", 12, 16f, 7f,
                "Rue de test : verifier echelle portes/joueur, palette, silhouettes. " +
                "Ville reelle intacte.");
        }

        internal static void AjouterAncreEnseigne(string cheminWrapper)
        {
            if (string.IsNullOrEmpty(cheminWrapper)) return;
            var contenu = PrefabUtility.LoadPrefabContents(cheminWrapper);
            try
            {
                if (contenu.transform.Find("AncreEnseignePorte") != null) return;
                var b = MenusStoreAubelia.Bornes(contenu);
                var ancre = new GameObject("AncreEnseignePorte");
                ancre.transform.SetParent(contenu.transform, false);
                // Devant la facade (+Z local), hauteur enseigne ~2,4 m.
                ancre.transform.localPosition =
                    new Vector3(0f, 2.4f, b.extents.z + 0.15f);
                PrefabUtility.SaveAsPrefabAsset(contenu, cheminWrapper);
            }
            finally { PrefabUtility.UnloadPrefabContents(contenu); }
        }

        static void SceneTestGrille(string packId, string nomScene,
                                    int maxPoses, float rayon,
                                    float hauteurCible, string note)
        {
            var dossier = CatalogueStoreAubelia.PrefabsAubelia + "/" + packId;
            var wrappers = Directory.Exists(dossier)
                ? Directory.GetFiles(dossier, "*.prefab")
                    .Select(p => p.Replace("\\", "/")).ToList()
                : new List<string>();
            if (wrappers.Count == 0)
            {
                EditorUtility.DisplayDialog("Wrappers absents",
                    "Lancer d'abord le menu 1 (wrappers) de ce pack. Rien n'a ete modifie.", "OK");
                return;
            }
            if (!CatalogueStoreAubelia.Confirmer(nomScene, note)) return;
            var scene = MenusStoreAubelia.NouvelleSceneTest(nomScene);
            if (!scene.IsValid()) return;
            // Plus gros volumes d'abord : l'alphabetique donnait des
            // petits blocs de mousse (verifie en Play 2026-12-16 soir).
            var poses = wrappers
                .Select(p => new
                {
                    Chemin = p,
                    Volume = VolumePrefab(p)
                })
                .OrderByDescending(x => x.Volume)
                .Take(maxPoses)
                .Select(x => x.Chemin)
                .ToList();
            for (var i = 0; i < poses.Count; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(poses[i]);
                if (prefab == null) continue;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                // Hauteur normalisee : les montagnes L du pack depassent
                // 60 m et avalaient la camera (Play 2026-12-16 soir).
                var bornes = MenusStoreAubelia.Bornes(instance);
                var plusGrande = Mathf.Max(bornes.size.x,
                    Mathf.Max(bornes.size.y, bornes.size.z));
                if (plusGrande > 0.01f)
                    instance.transform.localScale *=
                        hauteurCible / plusGrande;
                var angle = i * Mathf.PI * 2f / poses.Count;
                instance.transform.position = new Vector3(
                    Mathf.Cos(angle) * rayon, 0f, Mathf.Sin(angle) * rayon);
                instance.transform.LookAt(Vector3.zero);
                // Sud (camera basse) : elements bas seulement, pas de mur
                // devant la camera (regle grands decors Dave).
                if (instance.transform.position.z < -rayon * 0.6f)
                    instance.transform.localScale *= 0.4f;
                // Base posee au sol apres mise a l'echelle.
                var b2 = MenusStoreAubelia.Bornes(instance);
                var pos = instance.transform.position;
                pos.y -= b2.min.y;
                instance.transform.position = pos;
            }
            var camTest = GameObject.Find("Camera test basse MMORPG");
            if (camTest != null)
            {
                camTest.transform.position = new Vector3(0f, 9f, -26f);
                camTest.transform.rotation = Quaternion.Euler(18f, 0f, 0f);
            }
            Debug.Log("[StorePacks] " + nomScene + " : " + poses.Count +
                      " wrappers poses en anneau de test.");
        }

        static float VolumePrefab(string chemin)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (prefab == null) return 0f;
            var bornes = new Bounds();
            var premier = true;
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                if (premier) { bornes = r.bounds; premier = false; }
                else bornes.Encapsulate(r.bounds);
            }
            if (premier) return 0f;
            var t = bornes.size;
            return t.x * t.y * t.z;
        }
    }
}
