// Remplissage visible v2 (2026-12-18) : corrige les vues spawn/centre
// apres relecture zoom Dave/parent : centre clairseme, cadre et
// cloture flottants mines, lanternes murales sans support, buisson
// geant sur la place du Givre, tonneau couche, joueur sur roche plate.
// Listes exactes de modeles + groupes logiques poses a la main.
// vides signalees par Dave sur T2Foret, T3Mines1_10 et
// T4ValDeGivre. Couche additive idempotente, modeles existants
// seulement, clusters lisibles autour spawn/chemins/place et en
// bordures, couloirs de marche degages. Declencheur :
// RemplissageVisible.trigger, ligne 1 = audit|appliquer,
// ligne 2 = nom de scene.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Aubelia.PortComplet.Monde;

namespace Aubelia.Blueprint.Editor
{
    [InitializeOnLoad]
    public static class RemplissageVisible20261218
    {
        static double _prochain;
        static string Racine =>
            Directory.GetParent(Application.dataPath).FullName;
        static string Dossier => Path.Combine(Racine, "Captures",
            "remplissage-visible-20261218");

        static RemplissageVisible20261218()
        {
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            double t = EditorApplication.timeSinceStartup;
            if (t < _prochain) return;
            _prochain = t + 2.0;
            if (EditorApplication.isPlaying ||
                EditorApplication.isCompiling) return;
            string trigger = Path.Combine(Racine,
                "RemplissageVisible.trigger");
            if (!File.Exists(trigger)) return;
            string[] lignes = File.ReadAllLines(trigger);
            try { File.Delete(trigger); } catch { }
            if (lignes.Length < 1) return;
            string mode = lignes[0].Trim().ToLowerInvariant();
            if (mode == "appliquer3")
            {
                AppliquerTroisCartesBatch();
                return;
            }
            if (lignes.Length < 2) return;
            string nom = lignes[1].Trim();
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (!s.enabled) continue;
                if (Path.GetFileNameWithoutExtension(s.path) != nom)
                    continue;
                EditorSceneManager.OpenScene(s.path,
                    OpenSceneMode.Single);
                Directory.CreateDirectory(Dossier);
                if (mode == "audit") Auditer(nom);
                else
                {
                    Appliquer(nom);
                    var sceneActive = SceneManager.GetActiveScene();
                    EditorSceneManager.MarkSceneDirty(sceneActive);
                    bool sauve = EditorSceneManager.SaveScene(sceneActive);
                    Log(nom + " sauvegarde scene=" + sauve + " dirty=" +
                        sceneActive.isDirty);
                }
                EditorSceneManager.OpenScene(
                    "Assets/Scenes/PortComplet/T5Accueil.unity",
                    OpenSceneMode.Single);
                Log("=== " + nom + " " + mode + " termine, retour T5Accueil");
                return;
            }
            Debug.LogError("[Remplissage] Scene introuvable : " + nom);
        }

        // Application rapide des 3 cartes preparees, sans Play :
        // Unity -batchmode -nographics -projectPath <projet>
        //   -executeMethod
        //   Aubelia.Blueprint.Editor.RemplissageVisible20261218.AppliquerTroisCartesBatch
        // Ne pas ajouter -quit : cette methode quitte elle-meme
        // Unity en batchmode avec 0 si les 3 scenes sont sauvees.
        public static void AppliquerTroisCartesBatch()
        {
            string[] noms =
            {
                "T2Foret",
                "T3Mines1_10",
                "T4ValDeGivre"
            };
            int echecs = 0;
            foreach (string nom in noms)
            {
                string chemin = "Assets/Scenes/PortComplet/" +
                    nom + ".unity";
                try
                {
                    EditorSceneManager.OpenScene(chemin,
                        OpenSceneMode.Single);
                    Appliquer(nom);
                    var sceneActive = SceneManager.GetActiveScene();
                    EditorSceneManager.MarkSceneDirty(sceneActive);
                    bool sauve =
                        EditorSceneManager.SaveScene(sceneActive);
                    Log(nom + " sauvegarde scene=" + sauve +
                        " dirty=" + sceneActive.isDirty);
                    if (!sauve) echecs++;
                }
                catch (Exception ex)
                {
                    echecs++;
                    Log(nom + " ECHEC " + ex.GetType().Name +
                        " : " + ex.Message);
                }
            }
            try
            {
                EditorSceneManager.OpenScene(
                    "Assets/Scenes/PortComplet/T5Accueil.unity",
                    OpenSceneMode.Single);
            }
            catch (Exception ex)
            {
                echecs++;
                Log("Retour T5Accueil ECHEC " +
                    ex.GetType().Name + " : " + ex.Message);
            }
            Log("=== AppliquerTroisCartesBatch termine, echecs=" +
                echecs);
            if (Application.isBatchMode)
                EditorApplication.Exit(echecs == 0 ? 0 : 1);
        }

        static void Log(string s)
        {
            Directory.CreateDirectory(Dossier);
            try
            {
                File.AppendAllText(Path.Combine(Dossier, "journal.txt"),
                    DateTime.Now.ToString("HH:mm:ss ") + s + "\n");
            }
            catch { }
            Debug.Log("[Remplissage] " + s);
        }

        static bool SousDave(Transform t)
        {
            for (var c = t; c != null; c = c.parent)
                if (c.name.StartsWith("Dave",
                        StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        static string Bas(string s) => (s ?? "").ToLowerInvariant();

        static bool Contient(string s, params string[] motifs)
        {
            foreach (string m in motifs)
                if (s.Contains(m)) return true;
            return false;
        }

        sealed class Categorie
        {
            public string Nom;
            public string[] Motifs;
            public int Cible;
            public float RayonMin, RayonMax;
            public float HauteurMin, HauteurMax;
            public float EmpreinteMax;
            public string[] NomsExactes;
            public float Espacement = 1.6f;
            public List<GameObject> Prefabs = new List<GameObject>();
            public int Poses;
        }

        static Categorie[] CategoriesPour(string scene)
        {
            // v2 : listes exactes seulement. Les motifs par sous-chaine
            // attrapaient logo/sign/stand/fence et les variantes couchees
            // ou en bourgeons (Bush_04/05, Barrel_01d) vues en zoom.
            if (scene == "T2Foret")
                return new[]
                {
                    new Categorie { Nom="arbres", Cible=44, Espacement=3.4f,
                        NomsExactes=new[]{"Aubelia_EA03_Nature_Tree_01b_PRE","Aubelia_EA03_Nature_Tree_02b_PRE","Aubelia_EA03_Nature_Tree_02c_PRE","Aubelia_EA03_Nature_Tree_03b_PRE","Aubelia_EA03_Nature_Tree_03c_PRE","Aubelia_EA03_Nature_Tree_05a_PRE"},
                        RayonMin=8f, RayonMax=19f, HauteurMin=5f, HauteurMax=9.5f, EmpreinteMax=7f },
                    new Categorie { Nom="sous-bois", Cible=88, Espacement=1.25f,
                        NomsExactes=new[]{"Aubelia_EA03_Nature_Bush_01a_PRE","Aubelia_EA03_Nature_Bush_01b_PRE","Aubelia_EA03_Nature_Bush_01c_PRE","Aubelia_EA03_Nature_Bush_01d_PRE","Aubelia_EA03_Nature_Bush_02a_PRE","Aubelia_EA03_Nature_Bush_02b_PRE","Aubelia_EA03_Nature_Bush_03a_PRE","Aubelia_EA03_Nature_Bush_03b_PRE","Aubelia_EA03_Nature_Bush_03c_PRE","Aubelia_EA03_Nature_Bush_03d_PRE"},
                        RayonMin=3.2f, RayonMax=12.5f, HauteurMin=0.7f, HauteurMax=1.9f, EmpreinteMax=3.2f },
                    new Categorie { Nom="details-foret", Cible=0, Espacement=1.7f,
                        NomsExactes=new[]{"Aubelia_Stump_A_URP","Aubelia_EA03_Prop_Tool_Stump_02a_PRE","CC0_QuaterniusNatureMegaKit_Rock_Medium_1","CC0_QuaterniusNatureMegaKit_Rock_Medium_2","CC0_QuaterniusNatureMegaKit_Rock_Medium_3","CC0_KenneyCastleKit_rocks-small"},
                        RayonMin=4.5f, RayonMax=11f, HauteurMin=0.35f, HauteurMax=1.4f, EmpreinteMax=3f },
                };
            if (scene == "T3Mines1_10")
                return new[]
                {
                    new Categorie { Nom="roches-mine", Cible=0, Espacement=1.8f,
                        NomsExactes=new[]{"Aubelia_Square_Rock_15","Aubelia_Square_Rock_17","Aubelia_Square_Rock_18","Aubelia_Square_Rock_19","CC0_QuaterniusNatureMegaKit_Rock_Medium_1","Aubelia_Square_Rock_21","Aubelia_Square_Rock_22","Aubelia_Square_Rock_23","CC0_QuaterniusNatureMegaKit_Rock_Medium_2","Aubelia_Square_Rock_25","Aubelia_Square_Rock_26","CC0_QuaterniusNatureMegaKit_Rock_Medium_3","Aubelia_Square_Rock_28","Aubelia_Square_Rock_29","CC0_KenneyCastleKit_rocks-small","Aubelia_Square_Rock_31","Aubelia_Square_Rock_32"},
                        RayonMin=3.4f, RayonMax=12f, HauteurMin=0.6f, HauteurMax=2.6f, EmpreinteMax=4f },
                    new Categorie { Nom="camp-mine", Cible=48, Espacement=1.15f,
                        NomsExactes=new[]{"Aubelia_EA03_Prop_Container_Crate_01a_PRE","Aubelia_EA03_Prop_Container_Crate_02a_PRE","Aubelia_EA03_Prop_Container_Crate_03a_PRE","Aubelia_Wooden_Barrel_URP","Aubelia_Wooden_Bucket_URP","Aubelia_EA03_Prop_Container_Bag_02a_PRE","Aubelia_EA03_Prop_Container_Basket_01a_PRE","Aubelia_EA03_Prop_Vegetable_Bag_02_PRE"},
                        RayonMin=3.2f, RayonMax=11f, HauteurMin=0.5f, HauteurMax=1.6f, EmpreinteMax=2.5f },
                    new Categorie { Nom="chariots-mine", Cible=4, Espacement=4f,
                        NomsExactes=new[]{"Aubelia_Wooden_Cart_URP"},
                        RayonMin=6f, RayonMax=12f, HauteurMin=1f, HauteurMax=2.2f, EmpreinteMax=4.5f },
                    new Categorie { Nom="tables-mine", Cible=6, Espacement=2.4f,
                        NomsExactes=new[]{"Aubelia_Wooden_Table_URP","Aubelia_EA03_Prop_Stool_01a_PRE","Aubelia_EA03_Prop_Stool_02a_PRE"},
                        RayonMin=5f, RayonMax=11f, HauteurMin=0.4f, HauteurMax=1.4f, EmpreinteMax=3f },
                };
            return new[]
            {
                new Categorie { Nom="etals-place", Cible=0, Espacement=4.5f,
                    NomsExactes=new[]{"CC0_QuaterniusFantasyProps_Stall_Empty","CC0_QuaterniusFantasyProps_Stall_Cart_Empty"},
                    RayonMin=10f, RayonMax=15f, HauteurMin=2.2f, HauteurMax=3.8f, EmpreinteMax=6f },
                new Categorie { Nom="vie-place", Cible=64, Espacement=1.15f,
                    NomsExactes=new[]{"Aubelia_EA03_Prop_Container_Crate_01a_PRE","Aubelia_EA03_Prop_Container_Crate_02a_PRE","Aubelia_EA03_Prop_Container_Crate_03a_PRE","Aubelia_Wooden_Bucket_URP","Aubelia_EA03_Prop_Vegetable_Bag_02_PRE","Aubelia_EA03_Prop_Vegetable_Basket_01a_PRE"},
                    RayonMin=6.5f, RayonMax=15f, HauteurMin=0.5f, HauteurMax=1.8f, EmpreinteMax=3.5f },
                new Categorie { Nom="nature-givre", Cible=20, Espacement=1.6f,
                    NomsExactes=new[]{"Aubelia_EA03_Nature_Bush_01a_PRE","Aubelia_EA03_Nature_Bush_01b_PRE","Aubelia_EA03_Nature_Bush_02a_PRE","Aubelia_EA03_Nature_Bush_02b_PRE","Aubelia_EA03_Nature_Bush_03a_PRE","Aubelia_EA03_Nature_Bush_03b_PRE"},
                    RayonMin=17f, RayonMax=25f, HauteurMin=0.7f, HauteurMax=1.6f, EmpreinteMax=3f },
            };
        }

        static Bounds Bornes(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0)
                return new Bounds(go.transform.position, Vector3.zero);
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static int ScoreChemin(string chemin)
        {
            string c = Bas(chemin);
            int s = 0;
            if (c.Contains("prefabsaubelia")) s += 50;
            if (c.Contains("storepacks")) s += 35;
            if (c.Contains("quaternius")) s += 25;
            if (c.Contains("kenney")) s += 20;
            if (c.Contains("nature")) s += 15;
            if (c.Contains("fantasyprops")) s += 15;
            if (c.Contains("polyhaven")) s += 10;
            if (c.Contains("demo") || c.Contains("sample")) s -= 80;
            return s;
        }

        static void ChargerPrefabs(Categorie[] cats)
        {
            var chemins = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab"))
                chemins.Add(AssetDatabase.GUIDToAssetPath(guid));
            chemins.Sort((a, b) =>
                ScoreChemin(b).CompareTo(ScoreChemin(a)));
            foreach (var cat in cats)
            {
                var vus = new HashSet<string>();
                foreach (string chemin in chemins)
                {
                    string nom = Bas(Path.GetFileNameWithoutExtension(chemin));
                    string tout = Bas(chemin);
                    if (cat.NomsExactes != null && cat.NomsExactes.Length > 0)
                    {
                        bool exact = false;
                        foreach (string n in cat.NomsExactes)
                            if (nom == Bas(n)) exact = true;
                        if (!exact) continue;
                    }
                    else if (!Contient(nom, cat.Motifs)) continue;
                    if (Contient(tout, "joueur", "player", "pnj",
                            "monstre", "monster", "boss", "vfx",
                            "effect", "canvas", "sculpte", "classe_",
                            "aura", "projectile", "demo", "sample",
                            "house", "maison", "building", "batiment",
                            "mountain", "cliff", "ui/", "/ui",
                            "fire", "explosion", "trail", "cfxr",
                            "cartoon fx", "moss_rock",
                            "weapon_stand", "bookstand", "sign_",
                            "logo", "spinning", "wood_tyre"))
                        continue;
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                    if (prefab == null) continue;
                    if (prefab.GetComponentInChildren<Renderer>(true) == null)
                        continue;
                    if (prefab.GetComponentInChildren<Animator>(true) != null)
                        continue;
                    // Bornes prefab : via instance temporaire hors scene.
                    var tmp = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                    tmp.hideFlags = HideFlags.HideAndDontSave;
                    tmp.transform.position = Vector3.zero;
                    Bounds b = Bornes(tmp);
                    UnityEngine.Object.DestroyImmediate(tmp);
                    if (b.size.y < 0.15f || b.size.y > 18f) continue;
                    if (Mathf.Max(b.size.x, b.size.z) > 14f) continue;
                    string cle = nom.StartsWith("aubelia_") ? nom.Substring(8) : nom;
                    if (!vus.Add(cle)) continue;
                    cat.Prefabs.Add(prefab);
                    if (cat.Prefabs.Count >= 36) break;
                }
            }
        }

        static List<PointAncrageMonde> Ancrages()
        {
            var liste = new List<PointAncrageMonde>(
                UnityEngine.Object.FindObjectsByType<PointAncrageMonde>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None));
            liste.Sort((a, b) => string.Compare(a.Nom, b.Nom,
                StringComparison.Ordinal));
            return liste;
        }

        static void Auditer(string nom)
        {
            var scene = SceneManager.GetActiveScene();
            Log("=== AUDIT " + nom + " racines=" +
                scene.GetRootGameObjects().Length);
            foreach (var a in Ancrages())
                Log("  ancrage " + a.Type + " " + a.Nom + " zone=" +
                    a.ZoneId + " pos=" + a.transform.position.ToString("0.0") +
                    " note=" + a.Note);
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                Log("  lumiere " + l.type + " " + l.name + " pos=" +
                    l.transform.position.ToString("0.0") + " intensite=" +
                    l.intensity.ToString("0.00") + " range=" +
                    l.range.ToString("0.0") + " ombres=" + l.shadows +
                    " actif=" + l.gameObject.activeInHierarchy);
            int acteurs = 0;
            foreach (var racine in scene.GetRootGameObjects())
            foreach (var t in racine.GetComponentsInChildren<Transform>(true))
            {
                string n = Bas(t.name);
                if (!Contient(n, "pnj", "monstre", "loup", "loutre",
                        "slime", "mineur", "marchand", "villageois",
                        "animal", "chauve", "dryade", "gobelin"))
                    continue;
                if (++acteurs > 90) break;
                var comps = new List<string>();
                foreach (var c in t.GetComponents<Component>())
                    if (c != null) comps.Add(c.GetType().Name);
                Log("  acteur-scene " + t.name + " pos=" +
                    t.position.ToString("0.0") + " actif=" +
                    t.gameObject.activeInHierarchy + " comps=" +
                    string.Join(",", comps));
            }
            var cats = CategoriesPour(nom);
            ChargerPrefabs(cats);
            foreach (var cat in cats)
            {
                Log("  categorie " + cat.Nom + " prefabs=" + cat.Prefabs.Count);
                foreach (var p in cat.Prefabs)
                    Log("    prefab " + p.name + " chemin=" +
                        AssetDatabase.GetAssetPath(p));
            }
            var terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            Log("  terrain=" + (terrain != null
                ? terrain.name + " pos=" + terrain.transform.position.ToString("0.0") +
                  " taille=" + terrain.terrainData.size.ToString("0.0")
                : "aucun") +
                " ambient=" + RenderSettings.ambientLight +
                " ambientIntensite=" + RenderSettings.ambientIntensity +
                " fog=" + RenderSettings.fog + " densite=" +
                RenderSettings.fogDensity);
        }

        sealed class Focal
        {
            public Vector3 Pos;
            public string Nom;
            public int Poids;
        }

        static List<Focal> Focaux(string scene)
        {
            var focaux = new List<Focal>();
            void Ajouter(string nom, float x, float y, float z, int poids)
            {
                for (int i = 0; i < poids; i++)
                    focaux.Add(new Focal { Pos = new Vector3(x, y, z),
                        Nom = nom, Poids = poids });
            }
            if (scene == "T2Foret")
            {
                Ajouter("centre-capture-pont", 12f, 1f, -2f, 11);
                Ajouter("poi_pont", 33f, 1f, 8f, 8);
                Ajouter("berge-ouest", 24f, 1f, -10f, 6);
                Ajouter("spawn_depuis_abords", -58f, 1.1f, 0f, 5);
                Ajouter("monstres_dryades_centre", -8f, 1.1f, -18f, 4);
                Ajouter("monstres_loups_ouest", -38f, 1.1f, 16f, 3);
                Ajouter("poi_camp_ruine", 51f, 1f, 10f, 3);
                Ajouter("poi_vanne", 30f, 1f, 28f, 3);
            }
            else if (scene == "T3Mines1_10")
            {
                Ajouter("centre-etage1-capture", 0f, 0f, -4f, 13);
                Ajouter("spawn_etage_1", 15.2f, 0f, -34.1f, 7);
                Ajouter("pnj_guide_mines_e1", 20.2f, 0f, -28.7f, 4);
                Ajouter("monstres_e1_pack1", 17.8f, 0f, -7f, 4);
                Ajouter("monstres_e1_pack2", 8.5f, 0f, 14.9f, 4);
                Ajouter("monstres_e1_pack3", -16.3f, 0f, 9.4f, 3);
                Ajouter("palier-e5", 0f, -56f, 5f, 4);
                Ajouter("spawn-joueur-alias", 15.2f, 0f, -34.1f, 2);
            }
            else
            {
                Ajouter("place-givreval", -50f, 1.7f, 16f, 13);
                Ajouter("poi_fontaine", -50f, 1.7f, 12f, 6);
                Ajouter("pnj_aubergiste", -55.9f, 1.7f, 23f, 4);
                Ajouter("pnj_forgeron", -40.5f, 1.7f, 21.5f, 4);
                Ajouter("pnj_habitante", -55.5f, 1.7f, 8.8f, 3);
                Ajouter("spawn_ouest", -72f, 1.8f, -28f, 4);
                Ajouter("monstres_pack3", 2f, 2f, -10f, 2);
            }
            return focaux;
        }

        static List<Bounds> ZonesEviter(string scene)
        {
            var zones = new List<Bounds>();
            foreach (var racine in SceneManager.GetActiveScene()
                         .GetRootGameObjects())
            {
                if (racine.name == "RemplissageVisible20261218" ||
                    racine.name == "Rework20261217") continue;
                foreach (var r in racine.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.enabled || SousDave(r.transform)) continue;
                    string n = Bas(r.name);
                    bool eviter = Contient(n, "chemin", "path", "route",
                        "riviere", "river", "eau_", "_eau", "water",
                        "fontaine", "porte", "door", "portail",
                        "teleport", "defile", "pont", "bridge",
                        "maison", "house", "building", "batiment",
                        "auberge", "forge", "moulin");
                    if (!eviter) continue;
                    Bounds b = r.bounds;
                    if (b.size.x > 90f || b.size.z > 90f) continue;
                    float marge = Contient(n, "chemin", "path", "route")
                        ? 1.1f : 0.7f;
                    b.Expand(new Vector3(marge * 2f, 4f, marge * 2f));
                    zones.Add(b);
                }
            }
            Log(scene + " zones a eviter (chemins/eau/portes/batiments)=" +
                zones.Count);
            return zones;
        }

        static bool DansZones(Vector3 p, List<Bounds> zones, float yRef)
        {
            foreach (var b in zones)
                if (yRef >= b.min.y - 3f && yRef <= b.max.y + 3f &&
                    p.x >= b.min.x && p.x <= b.max.x &&
                    p.z >= b.min.z && p.z <= b.max.z)
                    return true;
            return false;
        }

        static float SolY(Vector3 p, Terrain terrain, float yRef)
        {
            if (terrain != null)
            {
                Vector3 tp = terrain.transform.position;
                Vector3 ts = terrain.terrainData.size;
                if (p.x >= tp.x && p.x <= tp.x + ts.x &&
                    p.z >= tp.z && p.z <= tp.z + ts.z)
                    return terrain.SampleHeight(p) + tp.y;
            }
            var hits = Physics.RaycastAll(p + Vector3.up * 35f,
                Vector3.down, 70f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            float meilleur = yRef;
            float meilleurScore = float.MaxValue;
            foreach (var h in hits)
            {
                if (h.normal.y < 0.55f) continue;
                string n = Bas(h.collider.name);
                float score = Mathf.Abs(h.point.y - yRef);
                if (Contient(n, "sol", "ground", "terrain", "place",
                        "pave", "neige", "terre", "plancher", "dalle"))
                    score -= 3f;
                if (score < meilleurScore)
                { meilleurScore = score; meilleur = h.point.y; }
            }
            return meilleur;
        }

        static void Appliquer(string nom)
        {
            var scene = SceneManager.GetActiveScene();
            Log("=== APPLIQUER " + nom);
            foreach (var racine in scene.GetRootGameObjects())
                if (racine.name == "RemplissageVisible20261218")
                    UnityEngine.Object.DestroyImmediate(racine);

            var focaux = Focaux(nom);
            var zones = ZonesEviter(nom);
            var ancrages = Ancrages();
            var terrain = UnityEngine.Object.FindFirstObjectByType<Terrain>();
            var cats = CategoriesPour(nom);
            ChargerPrefabs(cats);
            foreach (var cat in cats)
                Log(nom + " " + cat.Nom + " prefabs=" + cat.Prefabs.Count +
                    " cible=" + cat.Cible);
            Log(nom + " focaux ponderes=" + focaux.Count);
            foreach (var a in ancrages)
                Log("  ancrage " + a.Type + " " + a.Nom + " " +
                    a.transform.position.ToString("0.0"));

            var racineFill = new GameObject("RemplissageVisible20261218");
            SceneManager.MoveGameObjectToScene(racineFill, scene);
            var rng = new System.Random(20261218 + nom.GetHashCode());
            var positions = new List<Vector3>();
            var lumieresPosees = new List<Vector3>();

            foreach (var cat in cats)
            {
                int essais = 0;
                while (cat.Poses < cat.Cible && essais < cat.Cible * 90 &&
                       cat.Prefabs.Count > 0 && focaux.Count > 0)
                {
                    essais++;
                    var focal = focaux[rng.Next(focaux.Count)];
                    // Angle dore + jitter : anneaux lisibles, pas de grille.
                    float angle = (float)((cat.Poses * 2.399963f +
                        rng.NextDouble() * 0.9) % (Math.PI * 2));
                    float u = (float)rng.NextDouble();
                    float rayon = cat.RayonMin +
                        (cat.RayonMax - cat.RayonMin) * Mathf.Sqrt(u);
                    Vector3 pos = focal.Pos + new Vector3(
                        Mathf.Cos(angle) * rayon, 0,
                        Mathf.Sin(angle) * rayon);
                    // Couloirs : spawn degage, portails degages.
                    bool bloque = false;
                    foreach (var a in ancrages)
                    {
                        float d = Vector2.Distance(
                            new Vector2(pos.x, pos.z),
                            new Vector2(a.transform.position.x,
                                a.transform.position.z));
                        if (a.Type == TypeAncrage.SpawnJoueur && d < 2.8f)
                            bloque = true;
                        if (a.Type == TypeAncrage.Portail && d < 4.2f)
                            bloque = true;
                        if (a.Type == TypeAncrage.Pnj && d < 1.8f)
                            bloque = true;
                    }
                    // Points joueur/capture : aucun prop sous les bottes
                    // (roche plate foret) ni au centre de la place.
                    Vector3[] centres = nom == "T2Foret"
                        ? new[]{ new Vector3(0.5f,0,-4.5f) }
                        : nom == "T3Mines1_10"
                        ? new[]{ new Vector3(0.5f,0,-4.5f) }
                        : new[]{ new Vector3(-50f,0,16f), new Vector3(-50f,0,12f) };
                    foreach (var c in centres)
                        if (Vector2.Distance(new Vector2(pos.x,pos.z),
                                new Vector2(c.x,c.z)) < 3.6f) bloque = true;
                    if (nom == "T2Foret" && cat.Nom == "arbres")
                    {
                        Vector3[] couloir = {
                            new Vector3(-20f,0,-6f), new Vector3(-10f,0,-8f),
                            new Vector3(0f,0,-4.5f), new Vector3(6f,0,-10f),
                            new Vector3(16f,0,-9f), new Vector3(24f,0,-2f),
                            new Vector3(30f,0,7f) };
                        foreach (var c in couloir)
                            if (Vector2.Distance(new Vector2(pos.x,pos.z),
                                    new Vector2(c.x,c.z)) < 4.5f) bloque = true;
                    }
                    if (bloque || DansZones(pos, zones, focal.Pos.y)) continue;
                    foreach (var p in positions)
                        if (Vector2.Distance(new Vector2(pos.x, pos.z),
                                new Vector2(p.x, p.z)) < cat.Espacement)
                        { bloque = true; break; }
                    if (bloque) continue;

                    var prefab = cat.Prefabs[rng.Next(cat.Prefabs.Count)];
                    var instance = (GameObject)PrefabUtility
                        .InstantiatePrefab(prefab, scene);
                    if (instance == null) continue;
                    instance.name = "Fill_" + cat.Nom + "_" + cat.Poses +
                        "_" + prefab.name;
                    instance.transform.SetParent(racineFill.transform, false);
                    instance.transform.position = pos;
                    instance.transform.rotation = Quaternion.Euler(0,
                        (float)rng.NextDouble() * 360f, 0);
                    Bounds b0 = Bornes(instance);
                    // Echelle native des modeles : jamais de
                    // normalisation qui transforme un seau ou une
                    // enclume en monument.
                    if (b0.size.y > cat.HauteurMax * 1.5f ||
                        b0.size.y < cat.HauteurMin * 0.3f ||
                        Mathf.Max(b0.size.x, b0.size.z) >
                            cat.EmpreinteMax * 1.5f)
                    {
                        UnityEngine.Object.DestroyImmediate(instance);
                        continue;
                    }
                    float facteur = 0.82f +
                        (float)rng.NextDouble() * 0.38f;
                    instance.transform.localScale =
                        prefab.transform.localScale * facteur;
                    Bounds b1 = Bornes(instance);
                    float sol = SolY(pos, terrain, focal.Pos.y);
                    instance.transform.position = new Vector3(pos.x,
                        sol - (b1.min.y - instance.transform.position.y) -
                        0.04f, pos.z);
                    Bounds b2 = Bornes(instance);
                    // Rejet si le modele final mord un chemin/batiment
                    // ou flotte loin du sol de reference.
                    if (DansZones(b2.center, zones, focal.Pos.y) ||
                        Mathf.Abs(b2.min.y - sol) > 0.18f)
                    {
                        UnityEngine.Object.DestroyImmediate(instance);
                        continue;
                    }
                    bool gros = cat.Nom != "arbres" && cat.Nom != "sous-bois" &&
                        cat.Nom != "nature-givre" && b2.size.y > 1.25f &&
                        Mathf.Max(b2.size.x, b2.size.z) > 0.55f;
                    if (gros &&
                        instance.GetComponentInChildren<Collider>() == null)
                    {
                        var col = instance.AddComponent<BoxCollider>();
                        col.center = instance.transform
                            .InverseTransformPoint(b2.center);
                        col.size = new Vector3(
                            Mathf.Max(0.35f, b2.size.x * 0.72f),
                            b2.size.y,
                            Mathf.Max(0.35f, b2.size.z * 0.72f));
                    }
                    foreach (var r in instance
                                 .GetComponentsInChildren<Renderer>(true))
                    {
                        r.shadowCastingMode = b2.size.y > 1.6f
                            ? ShadowCastingMode.On
                            : ShadowCastingMode.Off;
                        GameObjectUtility.SetStaticEditorFlags(
                            r.gameObject,
                            StaticEditorFlags.BatchingStatic);
                    }
                    positions.Add(pos);
                    cat.Poses++;
                    if (nom == "T3Mines1_10" &&
                        cat.Nom == "lumieres-mine" &&
                        lumieresPosees.Count < 12)
                    {
                        bool loin = true;
                        foreach (var lp in lumieresPosees)
                            if (Vector3.Distance(lp, pos) < 7f) loin = false;
                        if (loin)
                        {
                            var go = new GameObject("Fill_LumiereMine_" +
                                lumieresPosees.Count);
                            go.transform.SetParent(racineFill.transform, false);
                            go.transform.position = new Vector3(pos.x,
                                b2.max.y + 0.35f, pos.z);
                            var li = go.AddComponent<Light>();
                            li.type = LightType.Point;
                            li.color = new Color(1f, 0.72f, 0.42f);
                            li.intensity = 5f;
                            li.range = 8f;
                            li.shadows = LightShadows.None;
                            lumieresPosees.Add(pos);
                        }
                    }
                }
                Log(nom + " " + cat.Nom + " poses=" + cat.Poses + "/" +
                    cat.Cible + " essais=" + essais);
            }

            if (nom == "T3Mines1_10")
            {
                // Spawn lisible : lumiere chaude au-dessus, sans ombre.
                foreach (var a in ancrages)
                {
                    if (a.Type != TypeAncrage.SpawnJoueur) continue;
                    var go = new GameObject("Fill_LumiereSpawnMine");
                    go.transform.SetParent(racineFill.transform, false);
                    go.transform.position = a.transform.position +
                        Vector3.up * 4.2f;
                    var li = go.AddComponent<Light>();
                    li.type = LightType.Point;
                    li.color = new Color(1f, 0.76f, 0.48f);
                    li.intensity = 14f;
                    li.range = 12f;
                    li.shadows = LightShadows.None;
                    break;
                }
                RenderSettings.ambientIntensity = Mathf.Max(
                    RenderSettings.ambientIntensity, 0.85f);
            }

            int posesCuratees = PoserGroupesLogiques(nom, racineFill, terrain, positions);
            Log(nom + " groupes logiques poses=" + posesCuratees);
            int total = posesCuratees;
            foreach (var cat in cats) total += cat.Poses;
            // Audit densite visible pres des focaux principaux.
            foreach (var a in ancrages)
            {
                if (a.Type != TypeAncrage.SpawnJoueur &&
                    a.Type != TypeAncrage.PointInteret &&
                    a.Type != TypeAncrage.Pnj) continue;
                int pres15 = 0, pres25 = 0;
                foreach (var p in positions)
                {
                    float d = Vector2.Distance(
                        new Vector2(p.x, p.z),
                        new Vector2(a.transform.position.x,
                            a.transform.position.z));
                    if (d <= 15f) pres15++;
                    if (d <= 25f) pres25++;
                }
                Log(nom + " densite " + a.Nom + " fill<=15m=" + pres15 +
                    " <=25m=" + pres25);
            }
            Log(nom + " TOTAL poses=" + total + " lumieresAjoutees=" +
                lumieresPosees.Count + " (spawn mine en plus si Mines)");
        }
        static GameObject PrefabExact(string nom)
        {
            foreach (string guid in AssetDatabase.FindAssets(nom + " t:Prefab"))
            {
                string chemin = AssetDatabase.GUIDToAssetPath(guid);
                if (Bas(Path.GetFileNameWithoutExtension(chemin)) == Bas(nom))
                    return AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            }
            Log("PREFAB INTROUVABLE " + nom);
            return null;
        }

        static GameObject PoserExact(string nomPrefab, Vector3 pos,
            float rotY, float echelle, GameObject parent, Terrain terrain,
            float yRef, float dy = 0f, bool sansCollider = false)
        {
            var prefab = PrefabExact(nomPrefab);
            if (prefab == null) return null;
            var scene = SceneManager.GetActiveScene();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = "FillGroupe_" + nomPrefab;
            instance.transform.SetParent(parent.transform, false);
            instance.transform.position = pos;
            instance.transform.rotation = Quaternion.Euler(0, rotY, 0);
            instance.transform.localScale = prefab.transform.localScale * echelle;
            Bounds b = Bornes(instance);
            float sol = SolY(pos, terrain, yRef);
            instance.transform.position = new Vector3(pos.x,
                sol - (b.min.y - instance.transform.position.y) - 0.05f + dy,
                pos.z);
            Bounds b2 = Bornes(instance);
            bool gros = !sansCollider && b2.size.y > 1.25f &&
                Mathf.Max(b2.size.x, b2.size.z) > 0.55f;
            if (gros && instance.GetComponentInChildren<Collider>() == null)
            {
                var col = instance.AddComponent<BoxCollider>();
                col.center = instance.transform.InverseTransformPoint(b2.center);
                col.size = new Vector3(Mathf.Max(0.35f, b2.size.x * 0.72f),
                    b2.size.y, Mathf.Max(0.35f, b2.size.z * 0.72f));
            }
            foreach (var r in instance.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = b2.size.y > 1.6f
                    ? ShadowCastingMode.On : ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(r.gameObject,
                    StaticEditorFlags.BatchingStatic);
            }
            return instance;
        }

        // Lanterne posee sur caisse : jamais de lanterne flottante
        // ni de poutre horizontale geante (defauts zoom v2/v3).
        static int PoserLanternesSurPoteaux(Vector3[] points, float yRef,
            GameObject parent, Terrain terrain, bool lumiere)
        {
            int n = 0;
            foreach (var pos in points)
            {
                var caisse = PoserExact(
                    "Aubelia_EA03_Prop_Container_Crate_01a_PRE",
                    pos, 15f, 1f, parent, terrain, yRef);
                if (caisse == null) continue;
                Bounds bc = Bornes(caisse);
                float hauteur = Mathf.Clamp(bc.size.y, 0.6f, 1.2f);
                n++;
                if (lumiere)
                {
                    var go = new GameObject("FillGroupe_LumiereLanterne");
                    go.transform.SetParent(parent.transform, false);
                    go.transform.position = pos + new Vector3(0.35f,
                        hauteur + 0.45f, 0f);
                    var li = go.AddComponent<Light>();
                    li.type = LightType.Point;
                    li.color = new Color(1f, 0.72f, 0.42f);
                    li.intensity = 5f;
                    li.range = 8f;
                    li.shadows = LightShadows.None;
                }
                n++;
            }
            return n;
        }

        static int PoserGroupesLogiques(string nom, GameObject parent,
            Terrain terrain, List<Vector3> positions)
        {
            int n = 0;
            void P(string prefab, float x, float y, float z, float rot,
                float ech = 1f, float dy = 0f)
            {
                var go = PoserExact(prefab, new Vector3(x, y, z), rot, ech,
                    parent, terrain, y, dy, prefab.Contains("Bush"));
                if (go != null) { n++; positions.Add(new Vector3(x, y, z)); }
            }
            if (nom == "T3Mines1_10")
            {
                // Camp de mine lisible autour du centre vide, couloir
                // nord-sud x[-2.5,2.5] degage pour marcher/combattre.
                n += PoserLanternesSurPoteaux(new[]{
                    new Vector3(-5.5f,0,-9f), new Vector3(5.5f,0,-9f),
                    new Vector3(-5.5f,0,1f), new Vector3(5.5f,0,1f),
                    new Vector3(-5.5f,0,-19f), new Vector3(5.5f,0,-19f),
                    new Vector3(10f,0,-30f), new Vector3(-8f,0,10f) },
                    0f, parent, terrain, true);
                P("Aubelia_Wooden_Cart_URP", -4.8f, 0, -4f, 90f);
                P("Aubelia_EA03_Prop_Container_Crate_01a_PRE", 4.6f, 0, -5.2f, 12f);
                P("Aubelia_EA03_Prop_Container_Crate_02a_PRE", 5.5f, 0, -4.2f, -18f);
                P("Aubelia_EA03_Prop_Container_Crate_03a_PRE", 4.9f, 0, -4.6f, 30f, 0.9f, 0.78f);
                P("Aubelia_Wooden_Barrel_URP", -4.9f, 0, 2.6f, 0f);
                P("Aubelia_Wooden_Barrel_URP", -4.2f, 0, 3.3f, 40f);
                P("Aubelia_Wooden_Bucket_URP", -5.6f, 0, 2.2f, 0f);
                P("Aubelia_Wooden_Table_URP", 4.9f, 0, 2.8f, -90f);
                P("Aubelia_EA03_Prop_Stool_01a_PRE", 6.0f, 0, 2.0f, 20f);
                P("Aubelia_EA03_Prop_Stool_02a_PRE", 7.8f, 0, 3.6f, -30f);
                P("Aubelia_EA03_Prop_Container_Bag_02a_PRE", -4.4f, 0, -6.4f, 15f);
                P("Aubelia_EA03_Prop_Container_Basket_01a_PRE", 4.3f, 0, -6.6f, 0f);
                P("Aubelia_Wooden_Cart_URP", 16f, 0, -21f, 35f);
                P("Aubelia_EA03_Prop_Container_Crate_01a_PRE", 17.4f, 0, -23.5f, 10f);
                P("Aubelia_Wooden_Barrel_URP", 15f, 0, -24.5f, 0f);
            }
            else if (nom == "T4ValDeGivre")
            {
                // Vie de place en bordure de fontaine : etals, bancs,
                // caisses/sacs pres des etals, lanternes aux coins.
                // Aucun buisson ni tonneau couche au centre pave.
                n += PoserLanternesSurPoteaux(new[]{
                    new Vector3(-57f,1.7f,9f), new Vector3(-43f,1.7f,9f),
                    new Vector3(-57f,1.7f,23f), new Vector3(-43f,1.7f,23f) },
                    1.7f, parent, terrain, true);
                P("Aubelia_EA03_Prop_Container_Crate_01a_PRE", -57f, 1.7f, 11.8f, 15f);
                P("Aubelia_EA03_Prop_Container_Crate_02a_PRE", -56.1f, 1.7f, 12.6f, -20f);
                P("Aubelia_Wooden_Barrel_URP", -57.6f, 1.7f, 18.4f, 0f);
                P("Aubelia_Wooden_Barrel_URP", -56.7f, 1.7f, 19.1f, 30f);
                P("Aubelia_EA03_Prop_Vegetable_Bag_02_PRE", -55.8f, 1.7f, 13.2f, 0f);
                P("Aubelia_EA03_Prop_Vegetable_Basket_01a_PRE", -55.2f, 1.7f, 17f, 0f);
                P("Aubelia_EA03_Prop_Container_Crate_03a_PRE", -43f, 1.7f, 11.8f, -12f);
                P("Aubelia_EA03_Prop_Container_Crate_01a_PRE", -43.9f, 1.7f, 12.6f, 22f);
                P("Aubelia_Wooden_Barrel_URP", -42.4f, 1.7f, 18.4f, 0f);
                P("Aubelia_Wooden_Bucket_URP", -43.3f, 1.7f, 19.1f, 0f);
                P("Aubelia_EA03_Prop_Vegetable_Basket_01a_PRE", -44.6f, 1.7f, 13.4f, 0f);
                P("Aubelia_EA03_Prop_Vegetable_Bag_02_PRE", -44.8f, 1.7f, 17f, 0f);
                P("Aubelia_Wooden_Cart_URP", -37.5f, 1.7f, 27f, 70f);
                P("Aubelia_EA03_Prop_Container_Crate_02a_PRE", -36.2f, 1.7f, 25.8f, 8f);
                // Bordure seulement (capture 2026-12-18 : tonneaux en
                // anneau dans la place = defaut). Aucun cluster a
                // moins de 7 m du centre (-50,16) ni de la fontaine.
                float[][] anneau = {
                    new[]{-58f,10f}, new[]{-42f,10f}, new[]{-58f,22f},
                    new[]{-42f,22f}, new[]{-59f,16f}, new[]{-41f,16f},
                    new[]{-53f,7f}, new[]{-47f,7f},
                    new[]{-53f,25f}, new[]{-47f,25f} };
                int j = 0;
                foreach (var a in anneau)
                {
                    P("Aubelia_EA03_Prop_Container_Crate_01a_PRE", a[0], 1.7f, a[1], j * 37f);
                    P("Aubelia_EA03_Prop_Vegetable_Basket_01a_PRE", a[0] + 0.9f, 1.7f, a[1] + 0.5f, 0f);
                    P("Aubelia_EA03_Prop_Vegetable_Bag_02_PRE", a[0] - 0.8f, 1.7f, a[1] + 0.6f, 0f);
                    j++;
                }
            }
            else if (nom == "T2Foret")
            {
                // Sous-bois en grappes le long du bord est du chemin et
                // de la berge, couloir du chemin degage a l'ouest.
                float[][] grappes = {
                    new[]{7f,-11f}, new[]{9f,-7f}, new[]{7.5f,-1f},
                    new[]{10f,3f}, new[]{8f,7f}, new[]{13f,-13f},
                    new[]{15f,-4f}, new[]{14f,6f}, new[]{19f,-8f},
                    new[]{20f,2f}, new[]{24f,-6f}, new[]{25f,4f},
                    new[]{-6f,-10f}, new[]{2f,-12f}, new[]{6f,-14f},
                    new[]{-4f,4f}, new[]{4f,6f}, new[]{-9f,-3f},
                    new[]{-5f,-9f}, new[]{5f,-11f}, new[]{-6f,1f},
                    new[]{6f,3f}, new[]{0f,-13f}, new[]{1f,7f} };
                string[] buissons = {
                    "Aubelia_EA03_Nature_Bush_01b_PRE",
                    "Aubelia_EA03_Nature_Bush_02a_PRE",
                    "Aubelia_EA03_Nature_Bush_03a_PRE",
                    "Aubelia_EA03_Nature_Bush_01c_PRE" };
                int i = 0;
                foreach (var g in grappes)
                {
                    P(buissons[i % buissons.Length], g[0], 1f, g[1], i * 47f, 1.05f);
                    P(buissons[(i + 1) % buissons.Length], g[0] + 1.5f, 1f, g[1] + 0.9f, i * 31f, 0.9f);
                    P(buissons[(i + 2) % buissons.Length], g[0] - 0.6f, 1f, g[1] + 1.7f, i * 59f, 0.85f);
                    i++;
                }
            }
            return n;
        }

    }
}
