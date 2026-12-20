// Aubelia - integration packs Unity Asset Store gratuits (2026-12-16).
// Prepare localement SANS PC : aucun pack n'est inclus ici (les packages
// Store sont lies au compte Unity de Dave). Ces menus ne servent qu'APRES
// l'ajout au compte (prix 0,00 $, aucun label "Restricted") et le backup
// date + MD5 (Tools/store-packs-20261216/backup-avant-import.ps1).
//
// Regles Dave appliquees par construction :
// - import SELECTIF seulement (fenetre Unity, cases a cocher), un pack
//   a la fois, jamais les scenes demo ;
// - aucun asset original du pack n'est modifie : on cree des copies
//   "wrapper" Aubelia (materiaux clones recolores, colliders) a cote ;
// - aucune scene de Dave n'est touchee : scenes de test separees ;
// - aucune sauvegarde de partie lue/ecrite ;
// - le code ne dessine rien : catalogue, ancrage, echelle, securite.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aubelia.StorePacks.Editor
{
    public sealed class PackStore
    {
        public string Id;
        public string Nom;
        public string Url;
        public string[] MotsCles;      // recherche AssetDatabase (nom)
        public string[] Dossiers;      // dossiers racine reels apres import (2026-12-16 PC)
        public string[] FiltreChemin;  // si non vide : le chemin doit contenir un de ces mots
        public string Usage;
        public string Risque;
    }

    public static class CatalogueStoreAubelia
    {
        public const string Racine = "Assets/Aubelia/StorePacks";
        public const string PrefabsAubelia = Racine + "/PrefabsAubelia";
        public const string MateriauxAubelia = Racine + "/MateriauxAubelia";
        public const string ScenesTest = Racine + "/ScenesTest";
        public const string Rapports = Racine + "/Rapports";

        public static readonly PackStore[] Packs =
        {
            new PackStore {
                Id = "shoreline", Nom = "ShoreLine: Stylized Water for URP",
                Url = "https://assetstore.unity.com/packages/package/432064",
                MotsCles = new[] { "ShoreLine", "Shoreline" },
                Dossiers = new[] { "Assets/HardArtcore/ShoreLine" },
                Usage = "Riviere/lac : profondeur, ecume de rive, ripples au contact. Fontaine et cascade gardent l'art Aubelia.",
                Risque = "Style stylise a comparer aux references ; tester en scene copie." },
            new PackStore {
                Id = "rocks", Nom = "Rocks and Terrains Pack - Low Poly",
                Url = "https://assetstore.unity.com/packages/3d/environments/rocks-and-terrains-pack-low-poly-281733",
                MotsCles = new[] { "Rocks and Terrains", "RocksAndTerrains", "Low Poly Rocks" },
                Dossiers = new[] { "Assets/HQP STUDIOS/Rocks and Terrains Pack - Low Poly" },
                Usage = "Anneaux de montagnes/falaises en bordure des maps, centres degages, sud bas (camera basse).",
                Risque = "Low-poly : recoloration gris-bleute/olive obligatoire, jamais lime." },
            new PackStore {
                Id = "village", Nom = "Free Medieval Village Pack Vol.1",
                Url = "https://assetstore.unity.com/packages/package/374316",
                MotsCles = new[] { "Medieval Village", "MedievalVillage" },
                Dossiers = new[] { "Assets/MyDreamGameStudio/Medieval Village Pack Vol.1" },
                Usage = "Silhouettes dediees (bibliotheque, boulangerie) et props ; enseignes et placements de Dave intacts.",
                Risque = "Fiche 6000.4 vs projet 6000.0.23 : import a tester en copie, un pack a la fois." },
            new PackStore {
                Id = "village-repli", Nom = "Slavic Medieval Village Free (repli)",
                Url = "https://assetstore.unity.com/packages/3d/environments/fantasy/free-fantasy-medieval-houses-and-props-pack-167010",
                MotsCles = new[] { "Slavic", "Fantasy Medieval Houses" },
                Dossiers = new[] { "Assets/EmaceArt/Slavic World Free" },
                Usage = "Props rustiques de repli si Vol.1 refuse l'import.",
                Risque = "Cree 2021.3 : conversion URP requise, low-poly." },
            new PackStore {
                Id = "anim-sort", Nom = "Human Spellcasting Animations FREE (Kevin Iglesias)",
                Url = "https://assetstore.unity.com/packages/3d/animations/human-spellcasting-animations-free-326043",
                MotsCles = new[] { "Spellcasting", "Human Spellcasting" },
                Dossiers = new[] { "Assets/Kevin Iglesias/Human Animations" },
                FiltreChemin = new[] { "spell", "magic", "cast" },
                Usage = "Incantation, seulement si le clip gagne en zoom contre UAL CC0 deja branche.",
                Risque = "Avatar Humanoid a mapper ; fiche 6000.0.59 > 6000.0.23, tester en copie." },
            new PackStore {
                Id = "anim-melee", Nom = "Human Melee Animations FREE (Kevin Iglesias)",
                Url = "https://assetstore.unity.com/packages/3d/animations/human-melee-animations-free-165785",
                MotsCles = new[] { "Human Melee", "Melee Animations" },
                Dossiers = new[] { "Assets/Kevin Iglesias/Human Animations" },
                FiltreChemin = new[] { "melee", "combat", "sword", "shield", "axe", "spear", "bow" },
                Usage = "Melee 1M/2M/bouclier, seulement si le clip gagne en zoom contre UAL CC0.",
                Risque = "Avatar Humanoid a mapper sur le rig Quaternius." },
            new PackStore {
                Id = "anim-rpg", Nom = "RPG_Animations_Pack_FREE",
                Url = "https://assetstore.unity.com/packages/3d/animations/rpg-animations-pack-free-288783",
                MotsCles = new[] { "RPG_Animations", "RPG Animations" },
                Dossiers = new[] { "Assets/DoubleL" },
                Usage = "Recolte/dialogue PNJ, seulement si le clip gagne en zoom contre UAL CC0.",
                Risque = "Avatar Humanoid a mapper ; verifier license.txt." },
            new PackStore {
                Id = "vfx-hovl", Nom = "Magic Effects FREE (Hovl Studio)",
                Url = "https://assetstore.unity.com/packages/vfx/particles/spells/magic-effects-free-247933",
                MotsCles = new[] { "Hovl", "Magic Effects" },
                Dossiers = new[] { "Assets/Hovl Studio/Magic effects pack" },
                Usage = "Ingredients sorts via Resources/AubeliaVfxStore (impact torse, depart arme).",
                Risque = "Fiche ancienne URP : shaders a valider sous Unity 6 ; style a comparer." },
            new PackStore {
                Id = "vfx-cartoon", Nom = "Cartoon FX Remaster Free",
                Url = "https://assetstore.unity.com/packages/vfx/particles/cartoon-fx-remaster-free-109565",
                MotsCles = new[] { "Cartoon FX", "CartoonFX" },
                Dossiers = new[] { "Assets/JMO Assets/Cartoon FX Remaster" },
                Usage = "Impacts stylises via Resources/AubeliaVfxStore.",
                Risque = "Style cartoon a comparer ; shaders a valider sous Unity 6." },
            new PackStore {
                Id = "vfx-particle", Nom = "Particle Pack (Unity Technologies)",
                Url = "https://assetstore.unity.com/packages/p/particle-pack-127325",
                MotsCles = new[] { "Particle Pack", "ParticlePack" },
                Dossiers = new[] { "Assets/UnityTechnologies/ParticlePack" },
                Usage = "Base feu/fumee/etincelles, import tres selectif (gros pack).",
                Risque = "Ne jamais tout importer : quelques prefabs seulement." },
            new PackStore {
                Id = "vfx-cercle", Nom = "Free Game VFX - Magic Circle (URP)",
                Url = "https://assetstore.unity.com/packages/vfx/particles/free-game-vfx-magic-circle-urp-344984",
                MotsCles = new[] { "Magic Circle", "MagicCircle" },
                Dossiers = new[] { "Assets/Eric VFX Studio" },
                Usage = "Anneaux d'incantation/telegraphes doux, ellipse plate au sol, bottes visibles.",
                Risque = "Zone au sol non adoptee tant que back/front n'est pas prouve en Play." },
        };

        public static PackStore ParId(string id)
        {
            return Packs.FirstOrDefault(p => p.Id == id);
        }

        // Chemins d'assets du pack (hors nos wrappers, hors scenes demo
        // pour les prefabs, mais les licences sont rapportees).
        public static List<string> CheminsDuPack(PackStore pack, string filtreType)
        {
            var trouves = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            // 1) Dossiers racine reels (verifies sur le PC 2026-12-16) :
            //    FindAssets par mot-cle ne cherche que le NOM, pas le chemin,
            //    donc "Rocks and Terrains" ne trouvait aucun prefab.
            if (pack.Dossiers != null)
            {
                var dossiers = pack.Dossiers
                    .Where(d => AssetDatabase.IsValidFolder(d)).ToArray();
                if (dossiers.Length > 0)
                {
                    foreach (var guid in AssetDatabase.FindAssets("", dossiers))
                    {
                        var chemin = AssetDatabase.GUIDToAssetPath(guid);
                        if (string.IsNullOrEmpty(chemin)) continue;
                        if (AssetDatabase.IsValidFolder(chemin)) continue;
                        if (!TypeCorrespond(chemin, filtreType)) continue;
                        trouves.Add(chemin);
                    }
                }
            }
            // 2) Repli mots-cles (nom) si le dossier a bouge.
            if (trouves.Count == 0)
            {
                foreach (var mot in pack.MotsCles)
                {
                    foreach (var guid in AssetDatabase.FindAssets(mot + filtreType))
                    {
                        var chemin = AssetDatabase.GUIDToAssetPath(guid);
                        if (string.IsNullOrEmpty(chemin)) continue;
                        trouves.Add(chemin);
                    }
                }
            }
            return trouves.Where(chemin =>
                !chemin.StartsWith(Racine, StringComparison.OrdinalIgnoreCase) &&
                !chemin.StartsWith("Assets/Resources/AubeliaVfxStore",
                    StringComparison.OrdinalIgnoreCase) &&
                (pack.FiltreChemin == null || pack.FiltreChemin.Length == 0 ||
                 pack.FiltreChemin.Any(m => chemin.IndexOf(m,
                     StringComparison.OrdinalIgnoreCase) >= 0)))
                .ToList();
        }

        static bool TypeCorrespond(string chemin, string filtreType)
        {
            if (string.IsNullOrEmpty(filtreType)) return true;
            var type = filtreType.Replace(" t:", "").Trim();
            if (type == "Prefab")
                return chemin.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase);
            if (type == "Material")
                return chemin.EndsWith(".mat", StringComparison.OrdinalIgnoreCase);
            if (type == "AnimationClip")
            {
                // Clips souvent en sous-assets de FBX : verifier le contenu.
                if (chemin.EndsWith(".anim", StringComparison.OrdinalIgnoreCase))
                    return true;
                if (!chemin.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
                    return false;
                return AssetDatabase.LoadAllAssetsAtPath(chemin)
                    .Any(a => a is AnimationClip);
            }
            var principal = AssetDatabase.GetMainAssetTypeAtPath(chemin);
            return principal != null && principal.Name == type;
        }

        public static bool EstSceneDemo(string chemin)
        {
            var bas = chemin.ToLowerInvariant();
            return bas.EndsWith(".unity")
                || bas.Contains("/demo") || bas.Contains("demo_")
                || bas.Contains("/sample") || bas.Contains("/example");
        }

        public static void AssurerDossiers()
        {
            foreach (var d in new[] { Racine, PrefabsAubelia, MateriauxAubelia,
                                      ScenesTest, Rapports })
                Directory.CreateDirectory(d);
            AssetDatabase.Refresh();
        }

        public static string EcrireRapport(string nom, string contenu)
        {
            AssurerDossiers();
            var horodatage = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            var chemin = Rapports + "/" + nom + "-" + horodatage + ".md";
            File.WriteAllText(chemin, contenu, new UTF8Encoding(false));
            AssetDatabase.Refresh();
            Debug.Log("[StorePacks] Rapport ecrit : " + chemin);
            return chemin;
        }

        // Mode batch QA : aucun dialogue modal (automation bloquee par
        // les dialogues Unity, constate 2026-12-16 soir).
        public static bool SansDialogue;

        public static bool Confirmer(string titre, string message)
        {
            if (SansDialogue)
            {
                Debug.Log("[StorePacks] Batch sans dialogue, confirme : " + titre);
                return true;
            }
            return EditorUtility.DisplayDialog(titre, message, "Continuer", "Annuler");
        }
    }

    public static class MenusStoreAubelia
    {
        [MenuItem("Aubelia/Store packs/0 - Audit des packs importes (rapport)")]
        public static void Audit()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Audit packs Store Aubelia - " +
                          DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            sb.AppendLine("Projet Unity " + Application.unityVersion +
                          ". Lecture seule : rien n'est modifie.");
            sb.AppendLine();
            foreach (var pack in CatalogueStoreAubelia.Packs)
            {
                var tout = CatalogueStoreAubelia.CheminsDuPack(pack, "");
                var licences = tout.Where(c =>
                    Path.GetFileName(c).ToLowerInvariant().Contains("licen")).ToList();
                var prefabs = CatalogueStoreAubelia.CheminsDuPack(pack, " t:Prefab")
                    .Where(c => !CatalogueStoreAubelia.EstSceneDemo(c)).ToList();
                var clips = CatalogueStoreAubelia.CheminsDuPack(pack, " t:AnimationClip");
                var materiaux = CatalogueStoreAubelia.CheminsDuPack(pack, " t:Material");
                sb.AppendLine("## " + pack.Nom + " (`" + pack.Id + "`)");
                sb.AppendLine("- Fiche : " + pack.Url);
                sb.AppendLine("- Usage Aubelia : " + pack.Usage);
                sb.AppendLine("- Risque : " + pack.Risque);
                sb.AppendLine("- Etat : " + (tout.Count == 0
                    ? "**NON IMPORTE** (normal tant que Dave ne l'a pas ajoute a son compte)"
                    : tout.Count + " assets trouves"));
                sb.AppendLine("- Prefabs (hors demo) : " + prefabs.Count +
                              " ; clips : " + clips.Count +
                              " ; materiaux : " + materiaux.Count);
                sb.AppendLine("- Licence dans le package : " +
                    (licences.Count == 0 ? "**ABSENTE - verifier avant tout usage**"
                                         : string.Join(", ", licences)));
                foreach (var c in tout.Take(60)) sb.AppendLine("  - `" + c + "`");
                if (tout.Count > 60)
                    sb.AppendLine("  - ... +" + (tout.Count - 60) + " autres");
                sb.AppendLine();
            }
            var chemin = CatalogueStoreAubelia.EcrireRapport("audit-store", sb.ToString());
            EditorUtility.DisplayDialog("Audit Store packs",
                "Rapport ecrit :\n" + chemin +
                "\n\nUn pack a 0 asset = pas encore ajoute/importe depuis le compte de Dave. C'est l'etat attendu avant le passage sur le PC.",
                "OK");
        }

        [MenuItem("Aubelia/Store packs/0 - Importer un .unitypackage en SELECTIF...")]
        public static void ImportSelectif()
        {
            if (!CatalogueStoreAubelia.Confirmer("Import selectif - garde-fous",
                "Avant de continuer, verifier :\n" +
                "1. Backup date + MD5 faits (Tools/store-packs-20261216/backup-avant-import.ps1) ;\n" +
                "2. Pack ajoute au compte de Dave a 0,00 $, sans label Restricted ;\n" +
                "3. UN seul pack a la fois.\n\n" +
                "La fenetre Unity suivante permet de DECOCHER : decocher toutes les scenes demo/sample et tout ce qui n'est pas necessaire. Ne jamais ecraser un asset Aubelia existant (decocher en cas de conflit)."))
                return;
            var chemin = EditorUtility.OpenFilePanel(
                "Choisir le .unitypackage telecharge (My Assets)", "", "unitypackage");
            if (string.IsNullOrEmpty(chemin)) return;
            Debug.Log("[StorePacks] Import selectif demande : " + chemin +
                      " (fenetre interactive Unity, rien n'est importe sans cocher)");
            // interactive:true = fenetre de selection Unity, import selectif.
            AssetDatabase.ImportPackage(chemin, true);
        }

        [MenuItem("Aubelia/Store packs/0 - Ouvrir le protocole Play (Docs)")]
        public static void OuvrirProtocole()
        {
            var chemin = "Tools/store-packs-20261216/protocole-play.md";
            if (File.Exists(chemin))
                EditorUtility.OpenWithDefaultApp(Path.GetFullPath(chemin));
            else
                EditorUtility.DisplayDialog("Protocole introuvable",
                    chemin + " absent du projet transfere.", "OK");
        }

        // Scene de test separee : jamais une scene de Dave. Demande de
        // sauvegarder le travail en cours avant de changer de scene.
        public static Scene NouvelleSceneTest(string nom)
        {
            if (CatalogueStoreAubelia.SansDialogue)
            {
                var actuelle = EditorSceneManager.GetActiveScene();
                if (actuelle.isDirty)
                {
                    // Sauvegarde silencieuse seulement pour une scene de
                    // test Store ; une scene de Dave modifiee bloque.
                    if (actuelle.path != null &&
                        actuelle.path.Contains("/ScenesTest/"))
                        EditorSceneManager.SaveScene(actuelle);
                    else
                    {
                        Debug.LogError("[StorePacks] Batch annule : scene " +
                            "modifiee hors ScenesTest (" + actuelle.path + ").");
                        return default(Scene);
                    }
                }
            }
            else if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return default(Scene);
            CatalogueStoreAubelia.AssurerDossiers();
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var soleil = new GameObject("Soleil test (scene jetable)");
            var lumiere = soleil.AddComponent<Light>();
            lumiere.type = LightType.Directional;
            lumiere.intensity = 1.1f;
            soleil.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            var cam = new GameObject("Camera test basse MMORPG");
            var camera = cam.AddComponent<Camera>();
            camera.fieldOfView = 40f;
            cam.transform.position = new Vector3(0f, 6f, -14f);
            cam.transform.rotation = Quaternion.Euler(24f, 0f, 0f);
            var sol = GameObject.CreatePrimitive(PrimitiveType.Plane);
            sol.name = "Sol test neutre (pas un design)";
            sol.transform.localScale = new Vector3(8f, 1f, 8f);
            // Sol chaud doux : le blanc par defaut brulait les captures.
            var matSol = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            matSol.color = new Color(0.52f, 0.48f, 0.40f);
            sol.GetComponent<Renderer>().sharedMaterial = matSol;
            var chemin = CatalogueStoreAubelia.ScenesTest + "/" + nom + ".unity";
            EditorSceneManager.SaveScene(scene, chemin);
            Debug.Log("[StorePacks] Scene de test creee : " + chemin +
                      " (aucune scene de Dave touchee)");
            return scene;
        }

        // Wrapper Aubelia : copie du prefab, materiaux clones recolores,
        // collider statique. L'original du pack n'est jamais modifie.
        public static string CreerWrapper(string cheminPrefab, string packId,
                                          Color teinte, float desaturation,
                                          bool colliderStatique)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(cheminPrefab);
            if (source == null) return null;
            var dossier = CatalogueStoreAubelia.PrefabsAubelia + "/" + packId;
            Directory.CreateDirectory(dossier);
            Directory.CreateDirectory(CatalogueStoreAubelia.MateriauxAubelia + "/" + packId);
            var nom = "Aubelia_" + source.name;
            var destination = dossier + "/" + nom + ".prefab";
            if (File.Exists(destination))
            {
                Debug.Log("[StorePacks] Wrapper deja present, inchange : " + destination);
                return destination;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            instance.name = nom;
            foreach (var rendu in instance.GetComponentsInChildren<Renderer>(true))
            {
                var mats = rendu.sharedMaterials;
                for (var i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    mats[i] = ClonerMateriau(mats[i], packId, teinte, desaturation);
                }
                rendu.sharedMaterials = mats;
            }
            if (colliderStatique)
            {
                foreach (var filtre in instance.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filtre.sharedMesh == null) continue;
                    if (filtre.GetComponent<Collider>() != null) continue;
                    var col = filtre.gameObject.AddComponent<MeshCollider>();
                    col.sharedMesh = filtre.sharedMesh;
                    col.convex = false; // statique : vraie forme, pas de boite
                }
            }
            PrefabUtility.SaveAsPrefabAsset(instance, destination);
            UnityEngine.Object.DestroyImmediate(instance);
            Debug.Log("[StorePacks] Wrapper cree : " + destination +
                      " (original intact : " + cheminPrefab + ")");
            return destination;
        }

        static Material ClonerMateriau(Material source, string packId,
                                       Color teinte, float desaturation)
        {
            var dossier = CatalogueStoreAubelia.MateriauxAubelia + "/" + packId;
            var chemin = dossier + "/" + source.name + "_Aubelia.mat";
            var existant = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (existant != null) return existant;
            var clone = new Material(source) { name = source.name + "_Aubelia" };
            // Recoloration douce palette Aubelia : desaturer puis teinter,
            // jamais lime, contraste doux (regle Dave).
            foreach (var propriete in new[] { "_BaseColor", "_Color" })
            {
                if (!clone.HasProperty(propriete)) continue;
                var c = clone.GetColor(propriete);
                var gris = c.grayscale;
                var doux = Color.Lerp(c, new Color(gris, gris, gris, c.a),
                                      Mathf.Clamp01(desaturation));
                clone.SetColor(propriete, doux * teinte);
            }
            AssetDatabase.CreateAsset(clone, chemin);
            return clone;
        }

        public static Bounds Bornes(GameObject go)
        {
            var rendus = go.GetComponentsInChildren<Renderer>(true);
            if (rendus.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rendus[0].bounds;
            foreach (var r in rendus.Skip(1)) b.Encapsulate(r.bounds);
            return b;
        }

        public static int Triangles(GameObject go)
        {
            var total = 0;
            foreach (var filtre in go.GetComponentsInChildren<MeshFilter>(true))
                if (filtre.sharedMesh != null)
                    total += filtre.sharedMesh.triangles.Length / 3;
            foreach (var peau in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (peau.sharedMesh != null)
                    total += peau.sharedMesh.triangles.Length / 3;
            return total;
        }
    }
}
