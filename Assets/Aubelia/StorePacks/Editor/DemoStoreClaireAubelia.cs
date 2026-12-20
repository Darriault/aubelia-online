// Aubelia - scene demo claire des elements Store (Dave, 2026-12-16).
// Une seule scene de test lisible : maisons medievales, maisons slaves,
// montagnes/rochers, eau ShoreLine, animations sur mannequins des packs,
// effets en boucle, joueur sculpte Aubelia comme echelle partout.
// Aucune vraie map touchee, aucune sauvegarde lue/ecrite.
// Menu : Aubelia > Store packs > 15 - Scene demo claire (elements)
//        Aubelia > Store packs > 16 - Tournee Play demo claire (captures)
// Automation sans dialogue : deposer Captures/demo-store-clair-flag.txt
// dans le projet, l'editeur cree la scene, entre en Play, capture
// 7 grandes vues 1920x1080, ressort et laisse la scene ouverte.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aubelia.StorePacks.Runtime;

namespace Aubelia.StorePacks.Editor
{
    [InitializeOnLoad]
    public static class DemoStoreClaireAubelia
    {
        const string NomScene = "DemoStore_ElementsClairs";
        const string CheminScene =
            CatalogueStoreAubelia.ScenesTest + "/" + NomScene + ".unity";
        const string DossierDemo = CatalogueStoreAubelia.Racine + "/DemoClaire";

        static double _prochainControleFlag;
        static readonly List<string> _rapport = new List<string>();
        static readonly List<string> _manquants = new List<string>();

        static string FichierFlag => Path.GetFullPath(Path.Combine(
            Application.dataPath, "..", "Captures",
            "demo-store-clair-flag.txt"));

        static DemoStoreClaireAubelia()
        {
            EditorApplication.update += Tick;
        }

        [MenuItem("Aubelia/Store packs/15 - Scene demo claire (elements)")]
        public static void MenuCreer()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("[DemoStore] Sortir du Play avant de creer la demo.");
                return;
            }
            CreerScene();
        }

        [MenuItem("Aubelia/Store packs/16 - Tournee Play demo claire (captures)")]
        public static void MenuTournee()
        {
            SessionState.SetBool("DemoStoreDemarrage", true);
        }

        static void Tick()
        {
            try
            {
                if (EditorApplication.timeSinceStartup >= _prochainControleFlag)
                {
                    _prochainControleFlag =
                        EditorApplication.timeSinceStartup + 0.5;
                    if (File.Exists(FichierFlag) &&
                        !EditorApplication.isCompiling &&
                        !EditorApplication.isUpdating)
                    {
                        File.Delete(FichierFlag);
                        SessionState.SetBool("DemoStoreDemarrage", true);
                        Debug.Log("[DemoStore] Flag recu : creation + tournee Play.");
                    }
                }

                if (SessionState.GetBool("DemoStoreDemarrage", false) &&
                    !EditorApplication.isCompiling &&
                    !EditorApplication.isUpdating)
                {
                    if (EditorApplication.isPlaying)
                    {
                        EditorApplication.ExitPlaymode();
                        return;
                    }
                    SessionState.SetBool("DemoStoreDemarrage", false);
                    if (!CreerScene()) return;
                    var horodatage = DateTime.Now.ToString("yyyyMMdd-HHmm");
                    var dossier = Path.GetFullPath(Path.Combine(
                        Application.dataPath, "..", "Captures",
                        "demo-store-clair-" + horodatage));
                    Directory.CreateDirectory(dossier);
                    SessionState.SetString("DemoStoreDossier", dossier);
                    SessionState.SetInt("DemoStoreVue", 0);
                    SessionState.SetInt("DemoStorePhase", 0);
                    SessionState.SetFloat("DemoStoreDebutEtape", 0f);
                    SessionState.SetString("DemoStoreJournal",
                        "Demo Store claire - tournee Play " + horodatage + "\n");
                    SessionState.SetBool("DemoStoreTournee", true);
                    EditorApplication.EnterPlaymode();
                    return;
                }

                if (SessionState.GetBool("DemoStoreTournee", false) &&
                    EditorApplication.isPlaying)
                    TickTournee();

                if (SessionState.GetBool("DemoStoreRouvrir", false) &&
                    !EditorApplication.isPlaying &&
                    !EditorApplication.isCompiling)
                {
                    SessionState.SetBool("DemoStoreRouvrir", false);
                    EditorSceneManager.OpenScene(CheminScene);
                    Debug.Log("[DemoStore] Scene demo rouverte pour Dave : " +
                              CheminScene);
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[DemoStore] " + e);
                SessionState.SetBool("DemoStoreDemarrage", false);
                SessionState.SetBool("DemoStoreTournee", false);
                if (EditorApplication.isPlaying)
                    EditorApplication.ExitPlaymode();
            }
        }

        // ------------------------------------------------------ Tournee
        static readonly (string Fichier, int Vue, float Attente)[] VuesTournee =
        {
            ("01-vue-ensemble.jpg", 0, 2.5f),
            ("02-maisons-medievales.jpg", 1, 0.9f),
            ("03-maisons-slaves.jpg", 2, 0.9f),
            ("04-montagnes-rochers.jpg", 3, 0.9f),
            ("05-eau-shoreline.jpg", 4, 1.2f),
            ("06-animations.jpg", 5, 1.15f),
            ("07-effets.jpg", 6, 0.55f),
        };

        static void TickTournee()
        {
            var runtime = UnityEngine.Object
                .FindAnyObjectByType<DemoStoreClaireRuntime>();
            if (runtime == null || runtime.cameraDemo == null) return;
            var index = SessionState.GetInt("DemoStoreVue", 0);
            var phase = SessionState.GetInt("DemoStorePhase", 0);
            var dossier = SessionState.GetString("DemoStoreDossier", "");

            if (index >= VuesTournee.Length)
            {
                var journal = SessionState.GetString("DemoStoreJournal", "");
                journal += "TOURNEE TERMINEE - " + VuesTournee.Length +
                           " captures 1920x1080 dans " + dossier + "\n";
                File.WriteAllText(Path.Combine(dossier, "journal.txt"),
                                  journal, new UTF8Encoding(false));
                Debug.Log("[DemoStore] TOURNEE TERMINEE dossier=" + dossier);
                SessionState.SetBool("DemoStoreTournee", false);
                SessionState.SetBool("DemoStoreRouvrir", true);
                EditorApplication.ExitPlaymode();
                return;
            }

            if (phase == 0)
            {
                var vue = VuesTournee[index];
                runtime.AllerVue(vue.Vue);
                if (vue.Vue == 5) runtime.MontrerAnimationsPourCapture();
                if (vue.Vue == 6) runtime.RelancerEffets();
                SessionState.SetFloat("DemoStoreDebutEtape",
                    (float)EditorApplication.timeSinceStartup);
                SessionState.SetInt("DemoStorePhase", 1);
                return;
            }

            var debut = SessionState.GetFloat("DemoStoreDebutEtape", 0f);
            if (EditorApplication.timeSinceStartup - debut <
                VuesTournee[index].Attente) return;

            var chemin = Path.Combine(dossier, VuesTournee[index].Fichier);
            Capturer(runtime.cameraDemo, chemin);
            var ligne = "Capture " + VuesTournee[index].Fichier +
                        " vue=" + VuesTournee[index].Vue +
                        " camera=" + runtime.cameraDemo.transform.position;
            Debug.Log("[DemoStore] " + ligne);
            SessionState.SetString("DemoStoreJournal",
                SessionState.GetString("DemoStoreJournal", "") + ligne + "\n");
            SessionState.SetInt("DemoStoreVue", index + 1);
            SessionState.SetInt("DemoStorePhase", 0);
        }

        static void Capturer(Camera camera, string chemin)
        {
            const int largeur = 1920;
            const int hauteur = 1080;
            var rt = new RenderTexture(largeur, hauteur, 24);
            var ancien = camera.targetTexture;
            var actif = RenderTexture.active;
            var ancienAspect = camera.aspect;
            try
            {
                camera.aspect = (float)largeur / hauteur;
                camera.targetTexture = rt;
                camera.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(largeur, hauteur,
                                        TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, largeur, hauteur), 0, 0);
                tex.Apply();
                File.WriteAllBytes(chemin, tex.EncodeToJPG(92));
                UnityEngine.Object.DestroyImmediate(tex);
            }
            finally
            {
                camera.targetTexture = ancien;
                camera.aspect = ancienAspect;
                RenderTexture.active = actif;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }

        // ------------------------------------------------------ Scene
        static bool CreerScene()
        {
            var actuelle = EditorSceneManager.GetActiveScene();
            if (actuelle.isDirty && actuelle.path != null &&
                !actuelle.path.Contains("/ScenesTest/"))
            {
                Debug.LogError("[DemoStore] Annule : scene modifiee hors " +
                               "ScenesTest (" + actuelle.path + ").");
                return false;
            }
            if (actuelle.isDirty && actuelle.path != null &&
                actuelle.path.Contains("/ScenesTest/") &&
                actuelle.path != CheminScene)
                EditorSceneManager.SaveScene(actuelle);

            _rapport.Clear();
            _manquants.Clear();
            CatalogueStoreAubelia.AssurerDossiers();
            Directory.CreateDirectory(DossierDemo + "/Materiaux");
            Directory.CreateDirectory(DossierDemo + "/Controllers");
            AssetDatabase.Refresh();

            if (File.Exists(CheminScene) && actuelle.path != CheminScene)
            {
                var copie = CatalogueStoreAubelia.ScenesTest + "/" + NomScene +
                            "_avant-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") +
                            ".unity";
                AssetDatabase.CopyAsset(CheminScene, copie);
                _rapport.Add("Ancienne demo copiee : " + copie);
            }

            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.fog = false;
            RenderSettings.ambientMode =
                UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.58f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.32f, 0.25f);
            RenderSettings.ambientIntensity = 0.85f;

            var racine = new GameObject("DEMO STORE - elements clairs");
            var soleil = new GameObject("Soleil demo");
            soleil.transform.SetParent(racine.transform, false);
            var lumiere = soleil.AddComponent<Light>();
            lumiere.type = LightType.Directional;
            lumiere.intensity = 1.25f;
            lumiere.color = new Color(1f, 0.94f, 0.84f);
            lumiere.shadows = LightShadows.Soft;
            soleil.transform.rotation = Quaternion.Euler(52f, -32f, 0f);

            var camGo = new GameObject("Camera demo libre");
            camGo.transform.SetParent(racine.transform, false);
            camGo.tag = "MainCamera";
            var camera = camGo.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.58f, 0.74f, 0.90f);
            camera.fieldOfView = 50f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 500f;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 20f, -72f);
            camGo.transform.LookAt(new Vector3(0f, 5f, 0f));

            var runtimeGo = new GameObject("Demo Store - controles et boucles");
            runtimeGo.transform.SetParent(racine.transform, false);
            var runtime = runtimeGo.AddComponent<DemoStoreClaireRuntime>();
            runtime.cameraDemo = camera;

            // Sol et zones : aplats de presentation seulement, aucun
            // design d'asset par code.
            Plan(racine.transform, "Sol demo", Vector3.zero, 240f, 190f,
                 new Color(0.30f, 0.38f, 0.23f), 0f);
            Plan(racine.transform, "Zone montagnes", new Vector3(0f, 0.02f, 52f),
                 150f, 42f, new Color(0.36f, 0.42f, 0.30f), 0f);
            Plan(racine.transform, "Zone maisons", new Vector3(0f, 0.03f, 20f),
                 132f, 30f, new Color(0.52f, 0.46f, 0.35f), 0f);
            Plan(racine.transform, "Zone animations", new Vector3(-34f, 0.04f, -18f),
                 52f, 18f, new Color(0.55f, 0.50f, 0.42f), 0f);
            Plan(racine.transform, "Zone effets", new Vector3(-25f, 0.05f, -36f),
                 66f, 16f, new Color(0.38f, 0.40f, 0.44f), 0f);
            Plan(racine.transform, "Chemin central", new Vector3(0f, 0.06f, -4f),
                 7f, 92f, new Color(0.70f, 0.62f, 0.48f), 0f);

            var zoneMontagnes = Groupe(racine.transform, "2 - MONTAGNES ET ROCHERS");
            var zoneMaisons = Groupe(racine.transform, "1 - MAISONS");
            var zoneEau = Groupe(racine.transform, "3 - EAU SHORELINE");
            var zoneAnimations = Groupe(racine.transform, "4 - ANIMATIONS");
            var zoneEffets = Groupe(racine.transform, "5 - EFFETS");

            PoserMontagnes(zoneMontagnes);
            PoserMaisons(zoneMaisons);
            PoserEau(zoneEau);
            PoserAnimations(zoneAnimations, runtime);
            PoserEffets(zoneEffets, runtime);

            // Joueur Aubelia principal + echelle au depart.
            PoserJoueurEchelle(racine.transform, "Joueur Aubelia (echelle depart)",
                               new Vector3(14f, 0f, -48f), 0f);
            Panneau(racine.transform, "DEMO PACKS STORE\n1 maisons  2 montagnes  3 eau\n4 animations  5 effets",
                    new Vector3(14f, 3.4f, -60f), 15f, 3.2f, 0.62f);

            EditorSceneManager.SaveScene(scene, CheminScene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var rapport = new StringBuilder();
            rapport.AppendLine("Demo Store claire - " +
                               DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            rapport.AppendLine("Scene : " + CheminScene);
            foreach (var ligne in _rapport) rapport.AppendLine("- " + ligne);
            rapport.AppendLine("Assets manquants : " +
                               (_manquants.Count == 0 ? "aucun"
                                : string.Join(", ", _manquants)));
            var cheminRapport = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "Captures",
                "demo-store-clair-rapport-creation.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(cheminRapport));
            File.WriteAllText(cheminRapport, rapport.ToString(),
                              new UTF8Encoding(false));
            Debug.Log("[DemoStore] Scene creee : " + CheminScene +
                      " rapport=" + cheminRapport +
                      " manquants=" + _manquants.Count);
            Selection.activeGameObject = camGo;
            return true;
        }

        static Transform Groupe(Transform parent, string nom)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static void PoserMontagnes(Transform parent)
        {
            Panneau(parent, "2 - MONTAGNES / ROCHERS\nRocks and Terrains",
                    new Vector3(0f, 11f, 48f), 20f, 3.6f, 0.78f);
            var montagnes = new[]
            {
                ("Aubelia_Mountain_L_01", -55f, 8f),
                ("Aubelia_Mountain_L_03", -18f, 9f),
                ("Aubelia_Mountain_L_05", 18f, 8.5f),
                ("Aubelia_Mountain_L_08", 55f, 10f),
                ("Aubelia_Mountain_L_11", 0f, 7.5f),
            };
            foreach (var m in montagnes)
                PoserPrefab(parent,
                    CatalogueStoreAubelia.PrefabsAubelia + "/rocks/" + m.Item1 + ".prefab",
                    m.Item1, new Vector3(m.Item2, 0f, 72f), 0f,
                    m.Item3, 105f, false);
            var rochers = new[]
            {
                ("Aubelia_Block_Rock_1", -48f, 3f),
                ("Aubelia_Block_Moss_Rock_1", -16f, 3.4f),
                ("Aubelia_Flat_Rock_1", 16f, 1.2f),
                ("Aubelia_Block_Snow_Rock_1", 48f, 3f),
            };
            foreach (var r in rochers)
                PoserPrefab(parent,
                    CatalogueStoreAubelia.PrefabsAubelia + "/rocks/" + r.Item1 + ".prefab",
                    r.Item1, new Vector3(r.Item2, 0f, 43f), 15f,
                    r.Item3, 10f, false);
            PoserJoueurEchelle(parent, "Joueur Aubelia (echelle montagnes)",
                               new Vector3(0f, 0f, 36f), 0f);
            Etiquette(parent, "Joueur Aubelia = echelle",
                      new Vector3(0f, 2.6f, 35.4f), 0.42f);
        }

        static void PoserMaisons(Transform parent)
        {
            Panneau(parent, "1A - MAISONS MEDIEVALES\nFree Medieval Village Vol.1",
                    new Vector3(-31f, 10.5f, 32f), 22f, 3.6f, 0.78f);
            Panneau(parent, "1B - MAISONS SLAVES\nSlavic Medieval Village Free",
                    new Vector3(31f, 10.5f, 32f), 22f, 3.6f, 0.78f);
            var medievales = new[]
            {
                ("Aubelia_WindMill_URP", -62f, 13f),
                ("Aubelia_Tavern_URP", -49f, 8f),
                ("Aubelia_House_1_URP", -37f, 7.5f),
                ("Aubelia_Blacksmith_URP", -25f, 7.5f),
                ("Aubelia_House_6_URP", -13f, 7.5f),
                ("Aubelia_Water_Wheel_URP", -2f, 7f),
            };
            foreach (var maison in medievales)
                PoserPrefab(parent,
                    CatalogueStoreAubelia.PrefabsAubelia + "/village/" +
                    maison.Item1 + ".prefab",
                    maison.Item1, new Vector3(maison.Item2, 0f, 21f), 180f,
                    maison.Item3, 11.5f, true);
            var slaves = new[]
            {
                ("Aubelia_EA03_Town_House_Comp_01a_PRE", 10f),
                ("Aubelia_EA03_Town_House_Comp_02a_PRE", 23f),
                ("Aubelia_EA03_Town_Building_Administrative _01a_PRE", 37f),
                ("Aubelia_EA03_Village_OutBuilding_Shed_01a_PRE", 51f),
            };
            foreach (var maison in slaves)
                PoserPrefab(parent,
                    CatalogueStoreAubelia.PrefabsAubelia + "/village-repli/" +
                    maison.Item1 + ".prefab",
                    maison.Item1, new Vector3(maison.Item2, 0f, 21f), 180f,
                    8f, 12f, true);

            // Props a taille humaine devant les maisons.
            PoserPrefab(parent,
                CatalogueStoreAubelia.PrefabsAubelia +
                "/village/Aubelia_Wooden_Cart_URP.prefab",
                "Charrette medievale", new Vector3(-31f, 0f, 12f), 25f,
                1.6f, 3.2f, false);
            PoserPrefab(parent,
                CatalogueStoreAubelia.PrefabsAubelia +
                "/village/Aubelia_Wooden_Barrel_URP.prefab",
                "Tonneau medieval", new Vector3(-19f, 0f, 12f), 0f,
                1.05f, 1f, false);
            PoserJoueurEchelle(parent, "Joueur Aubelia (echelle maisons medievales)",
                               new Vector3(-37f, 0f, 12.5f), 180f);
            PoserJoueurEchelle(parent, "Joueur Aubelia (echelle maisons slaves)",
                               new Vector3(23f, 0f, 12.5f), 180f);
            Etiquette(parent, "Joueur Aubelia", new Vector3(-37f, 2.6f, 11.8f), 0.42f);
            Etiquette(parent, "Joueur Aubelia", new Vector3(23f, 2.6f, 11.8f), 0.42f);
        }

        static void PoserEau(Transform parent)
        {
            Panneau(parent, "3 - EAU SHORELINE\npreset Lake + bateau",
                    new Vector3(12f, 3.6f, -29f), 16f, 3.2f, 0.72f);
            // Bassin sableux puis grand plan d'eau subdivise.
            Plan(parent, "Berge sable ShoreLine", new Vector3(36f, 0.07f, -13f),
                 50f, 31f, new Color(0.72f, 0.63f, 0.45f), 0f);
            var eau = GameObject.CreatePrimitive(PrimitiveType.Plane);
            eau.name = "Eau ShoreLine - Water_Lake";
            eau.transform.SetParent(parent, false);
            eau.transform.position = new Vector3(36f, 0.22f, -13f);
            eau.transform.localScale = new Vector3(4.4f, 1f, 2.5f);
            var materiau = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/HardArtcore/ShoreLine/Materials/Presets/Water_Lake.mat");
            if (materiau != null)
                eau.GetComponent<Renderer>().sharedMaterial = materiau;
            else
                _manquants.Add("Water_Lake.mat");
            var collider = eau.GetComponent<Collider>();
            if (collider != null) UnityEngine.Object.DestroyImmediate(collider);
            AjouterComposantParNom(eau, "HardArtcore.ShoreLine.WaterSurface");
            _rapport.Add("Eau ShoreLine Water_Lake 44x25 m + WaterSurface");

            PoserPrefab(parent, "Assets/HardArtcore/ShoreLine/Props/Boat.fbx",
                        "Bateau ShoreLine", new Vector3(43f, 0.25f, -11f),
                        -35f, 3.2f, 10f, false);
            PoserPrefab(parent,
                CatalogueStoreAubelia.PrefabsAubelia +
                "/rocks/Aubelia_Block_Moss_Rock_2.prefab",
                "Rocher berge ouest", new Vector3(15f, 0f, -5f), 20f,
                2.2f, 6f, false);
            PoserPrefab(parent,
                CatalogueStoreAubelia.PrefabsAubelia +
                "/rocks/Aubelia_Flat_Rock_2.prefab",
                "Rocher berge est", new Vector3(57f, 0f, -20f), -15f,
                1f, 6f, false);
            PoserJoueurEchelle(parent, "Joueur Aubelia (echelle eau)",
                               new Vector3(22f, 0f, -27.5f), 0f);
            Etiquette(parent, "Joueur Aubelia au bord",
                      new Vector3(22f, 2.6f, -28.1f), 0.42f);
        }

        static void PoserAnimations(Transform parent,
                                    DemoStoreClaireRuntime runtime)
        {
            Panneau(parent, "4 - ANIMATIONS STORE\nmannequins des packs en boucle",
                    new Vector3(-62f, 4.2f, -18f), 22f, 3.6f, 0.78f);
            var cheminFemme =
                "Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/" +
                "Human Melee Animations/Prefabs/Characters/HumanF_Dummy_Red.prefab";
            var cheminHomme =
                "Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/" +
                "Human Melee Animations/Prefabs/Characters/" +
                "HumanM_Dummy_Red - Sword and Shield.prefab";
            var cheminDoubleL = "Assets/DoubleL/Model/Armature (1).prefab";

            AjouterAnimation(parent, runtime, "Kevin - incantation",
                cheminFemme, cheminFemme, new Vector3(-50f, 0f, -18f),
                new[]
                {
                    "Assets/Kevin Iglesias/Human Animations/Animations/Female/Combat/Spellcasting/HumanF@CastingIdle01.fbx",
                    "Assets/Kevin Iglesias/Human Animations/Animations/Female/Combat/Spellcasting/MagicAttacks/Directional/HumanF@MagicAttackDirect1H01_R - Cast.fbx",
                    "Assets/Kevin Iglesias/Human Animations/Animations/Female/Combat/Spellcasting/MagicAttacks/Omnidirectional/HumanF@MagicAttackOmni01 - Cast.fbx",
                    "Assets/Kevin Iglesias/Human Animations/Animations/Female/Combat/Spellcasting/HumanF@CastingExit01.fbx",
                });
            AjouterAnimation(parent, runtime, "Kevin - melee epee/bouclier",
                cheminHomme, cheminHomme, new Vector3(-42f, 0f, -18f),
                new[]
                {
                    "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/1H/HumanM@CombatIdle1H01.fbx",
                    "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Shield/HumanM@AttackShield01.fbx",
                    "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/1H/HumanM@Attack1H01_R.fbx",
                    "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/HumanM@CombatDamage01.fbx",
                });
            AjouterAnimation(parent, runtime, "DoubleL - dialogue PNJ",
                cheminDoubleL, cheminHomme, new Vector3(-34f, 0f, -18f),
                new[]
                {
                    "Assets/DoubleL/FBX Unity/NPC/Dialogue/Dialogue_1.fbx",
                    "Assets/DoubleL/FBX Unity/NPC/Dialogue/Dialogue_3.fbx",
                    "Assets/DoubleL/FBX Unity/NPC/Dialogue/Dialogue_5.fbx",
                });
            AjouterAnimation(parent, runtime, "DoubleL - combo 3 coups",
                cheminDoubleL, cheminHomme, new Vector3(-26f, 0f, -18f),
                new[]
                {
                    "Assets/DoubleL/FBX Unity/One Hand Up/Movement/Idle/Idle/1Hand_Up_Stand_Idle_A_2.fbx",
                    "Assets/DoubleL/FBX Unity/One Hand Up/Attack_A/InPlace/1Hand_Up_Attack_A_1_InPlace.fbx",
                    "Assets/DoubleL/FBX Unity/One Hand Up/Attack_A/InPlace/1Hand_Up_Attack_A_2_InPlace.fbx",
                    "Assets/DoubleL/FBX Unity/One Hand Up/Attack_A/InPlace/1Hand_Up_Attack_A_3_InPlace.fbx",
                });
            PoserJoueurEchelle(parent, "Joueur Aubelia (echelle animations)",
                               new Vector3(-18f, 0f, -18f), 180f);
            Etiquette(parent, "Joueur Aubelia actuel",
                      new Vector3(-18f, 2.6f, -18.7f), 0.42f);
        }

        static void AjouterAnimation(Transform parent,
                                     DemoStoreClaireRuntime runtime,
                                     string nom, string cheminModele,
                                     string cheminRepli, Vector3 position,
                                     string[] cheminsClips)
        {
            var instance = PoserPrefab(parent, cheminModele, nom, position,
                                       180f, 1.75f, 10f, false);
            if (instance == null ||
                instance.GetComponentsInChildren<Renderer>(true).Length == 0)
            {
                if (instance != null)
                    UnityEngine.Object.DestroyImmediate(instance);
                _rapport.Add(nom + " : modele sans mesh, repli mannequin Kevin");
                instance = PoserPrefab(parent, cheminRepli, nom, position,
                                       180f, 1.75f, 10f, false);
            }
            if (instance == null) return;
            NettoyerPersonnage(instance);

            var clips = new List<AnimationClip>();
            foreach (var chemin in cheminsClips)
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(chemin)
                    .OfType<AnimationClip>()
                    .FirstOrDefault(c => !c.name.Contains("__preview"));
                if (clip == null) _manquants.Add(chemin);
                else clips.Add(clip);
            }
            if (clips.Count == 0) return;

            var nomSur = string.Concat(nom.Select(c =>
                char.IsLetterOrDigit(c) ? c : '_'));
            var cheminController = DossierDemo + "/Controllers/" + nomSur +
                                   ".controller";
            if (File.Exists(cheminController))
                AssetDatabase.DeleteAsset(cheminController);
            var controller = AnimatorController
                .CreateAnimatorControllerAtPath(cheminController);
            var machine = controller.layers[0].stateMachine;
            var etats = new List<string>();
            var durees = new List<float>();
            AnimatorState premier = null;
            foreach (var clip in clips)
            {
                var etat = machine.AddState(clip.name);
                etat.motion = clip;
                if (premier == null) premier = etat;
                etats.Add(clip.name);
                durees.Add(clip.length);
            }
            machine.defaultState = premier;
            var animator = instance.GetComponentInChildren<Animator>(true);
            if (animator == null) animator = instance.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            runtime.animations.Add(new DemoStoreClaireRuntime.EntreeAnimation
            {
                animator = animator,
                etats = etats.ToArray(),
                durees = durees.ToArray(),
            });
            Etiquette(parent, nom + "\n" + clips.Count + " clips en boucle",
                      position + new Vector3(0f, 2.75f, -0.7f), 0.40f);
            _rapport.Add(nom + " : " + clips.Count + " clips, avatar=" +
                         (animator.avatar != null ? animator.avatar.name : "ABSENT"));
        }

        static void PoserEffets(Transform parent,
                                DemoStoreClaireRuntime runtime)
        {
            Panneau(parent, "5 - EFFETS STORE\nen boucle, joueur comme echelle",
                    new Vector3(7f, 4.2f, -36f), 22f, 3.6f, 0.78f);
            var effets = new[]
            {
                ("Hovl - cercle magique",
                 "Assets/Hovl Studio/Magic effects pack/Prefabs/Magic circles/Magic circle.prefab",
                 -50f, 0.12f, 2.2f),
                ("Hovl - soin / aura",
                 "Assets/Hovl Studio/Magic effects pack/Prefabs/Character auras/Healing.prefab",
                 -40f, 0.1f, 1.8f),
                ("Hovl - explosion",
                 "Assets/Hovl Studio/Magic effects pack/Prefabs/Hits and explosions/Explosion.prefab",
                 -30f, 1.2f, 2f),
                ("Hovl - slash bleu",
                 "Assets/Hovl Studio/Magic effects pack/Prefabs/Slash effects/Charge slash blue.prefab",
                 -20f, 1.2f, 2f),
                ("Cartoon FX - feu",
                 "Assets/JMO Assets/Cartoon FX Remaster/CFXR Prefabs/Fire/CFXR Fire.prefab",
                 -10f, 0.15f, 2f),
                ("Eric - cercle de glace",
                 "Assets/Eric VFX Studio/Game VFX - Magic Circle(Free)/Prefabs/FX_MagicCircle_Icearrow01.prefab",
                 0f, 0.12f, 1.7f),
            };
            var racines = new List<Transform>();
            foreach (var effet in effets)
            {
                var instance = PoserPrefabBrut(parent, effet.Item2, effet.Item1,
                    new Vector3(effet.Item3, effet.Item4, -36f), 0f,
                    effet.Item5);
                if (instance == null) continue;
                foreach (var col in instance
                             .GetComponentsInChildren<Collider>(true))
                    col.enabled = false;
                foreach (var ps in instance
                             .GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = ps.main;
                    main.maxParticles = Mathf.Min(main.maxParticles, 900);
                    main.playOnAwake = true;
                }
                foreach (var lumiere in instance
                             .GetComponentsInChildren<Light>(true))
                {
                    lumiere.intensity = Mathf.Min(lumiere.intensity, 2.5f);
                    lumiere.range = Mathf.Min(lumiere.range, 7f);
                    lumiere.shadows = LightShadows.None;
                }
                racines.Add(instance.transform);
                Etiquette(parent, effet.Item1,
                          new Vector3(effet.Item3, 3.1f, -37.2f), 0.40f);
            }
            runtime.racinesEffets = racines.ToArray();
            PoserJoueurEchelle(parent, "Joueur Aubelia (echelle aura soin)",
                               new Vector3(-40f, 0f, -36f), 180f);
            PoserJoueurEchelle(parent, "Joueur Aubelia (echelle slash)",
                               new Vector3(-20f, 0f, -36f), 180f);
        }

        // ------------------------------------------------------ Helpers
        static GameObject PoserJoueurEchelle(Transform parent, string nom,
                                             Vector3 position, float yaw)
        {
            var instance = PoserPrefab(parent,
                "Assets/Resources/AubeliaSculpte/JoueurSculpte.prefab",
                nom, position, yaw, 1.75f, 10f, false);
            if (instance != null) NettoyerPersonnage(instance);
            return instance;
        }

        static void NettoyerPersonnage(GameObject instance)
        {
            foreach (var col in instance.GetComponentsInChildren<Collider>(true))
                col.enabled = false;
            foreach (var corps in instance.GetComponentsInChildren<Rigidbody>(true))
                corps.isKinematic = true;
            foreach (var behaviour in instance
                         .GetComponentsInChildren<MonoBehaviour>(true))
                behaviour.enabled = false;
            var animator = instance.GetComponentInChildren<Animator>(true);
            if (animator != null)
            {
                animator.enabled = true;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
        }

        static GameObject PoserPrefabBrut(Transform parent, string chemin,
                                          string nom, Vector3 position,
                                          float yaw, float echelle)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (asset == null)
            {
                _manquants.Add(chemin);
                return null;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            instance.name = nom;
            instance.transform.SetParent(parent, false);
            instance.transform.position = position;
            instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            instance.transform.localScale *= echelle;
            _rapport.Add(nom + " <- " + chemin);
            return instance;
        }

        // Pose un prefab a la base au sol. Si preserverNatif et que la
        // hauteur native est deja plausible pour une maison, on garde
        // l'echelle du pack (jugement d'echelle honnete); sinon on
        // normalise a la hauteur cible, largeur plafonnee.
        static GameObject PoserPrefab(Transform parent, string chemin,
                                      string nom, Vector3 position, float yaw,
                                      float hauteurCible, float largeurMax,
                                      bool preserverNatif)
        {
            var instance = PoserPrefabBrut(parent, chemin, nom, position,
                                           yaw, 1f);
            if (instance == null) return null;
            var bornes = Bornes(instance);
            var facteur = 1f;
            if (bornes.size.y > 0.01f)
            {
                var natifPlausible = preserverNatif &&
                                     bornes.size.y >= 6f &&
                                     bornes.size.y <= 10f;
                if (!natifPlausible)
                    facteur = hauteurCible / bornes.size.y;
                if (bornes.size.x * facteur > largeurMax)
                    facteur = largeurMax / bornes.size.x;
                instance.transform.localScale *= facteur;
            }
            var apres = Bornes(instance);
            var pos = instance.transform.position;
            pos.y += position.y - apres.min.y;
            instance.transform.position = pos;
            var finales = Bornes(instance);
            _rapport.Add(nom + " taille=" +
                         finales.size.x.ToString("0.0") + "x" +
                         finales.size.y.ToString("0.0") + "x" +
                         finales.size.z.ToString("0.0") +
                         " m facteur=" + facteur.ToString("0.00"));
            return instance;
        }

        static Bounds Bornes(GameObject instance)
        {
            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return new Bounds(instance.transform.position, Vector3.zero);
            var bornes = renderers[0].bounds;
            foreach (var rendu in renderers.Skip(1))
                bornes.Encapsulate(rendu.bounds);
            return bornes;
        }

        static void AjouterComposantParNom(GameObject cible, string nomType)
        {
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType(nomType))
                .FirstOrDefault(t => t != null);
            if (type == null)
            {
                _manquants.Add(nomType);
                return;
            }
            if (cible.GetComponent(type) == null) cible.AddComponent(type);
        }

        static Material MateriauDemo(string nom, Color couleur)
        {
            var chemin = DossierDemo + "/Materiaux/" + nom + ".mat";
            var existant = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (existant != null)
            {
                existant.color = couleur;
                return existant;
            }
            var shader = Shader.Find("Universal Render Pipeline/Lit") ??
                         Shader.Find("Standard");
            var materiau = new Material(shader) { name = nom, color = couleur };
            AssetDatabase.CreateAsset(materiau, chemin);
            return materiau;
        }

        static void Plan(Transform parent, string nom, Vector3 position,
                         float largeur, float profondeur, Color couleur,
                         float yaw)
        {
            var plan = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plan.name = nom;
            plan.transform.SetParent(parent, false);
            plan.transform.position = position;
            plan.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            plan.transform.localScale =
                new Vector3(largeur / 10f, 1f, profondeur / 10f);
            var nomMat = "Demo_" + string.Concat(nom.Select(c =>
                char.IsLetterOrDigit(c) ? c : '_'));
            plan.GetComponent<Renderer>().sharedMaterial =
                MateriauDemo(nomMat, couleur);
            var col = plan.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
        }

        static void Panneau(Transform parent, string texte, Vector3 position,
                            float largeur, float hauteur, float tailleTexte)
        {
            var lignesPanneau = texte.Split('\n');
            largeur = lignesPanneau.Max(l => l.Length) * 0.34f + 1.2f;
            hauteur = lignesPanneau.Length * 0.78f + 0.55f;
            var groupe = new GameObject("Panneau - " + texte.Split('\n')[0]);
            groupe.transform.SetParent(parent, false);
            groupe.transform.position = position;
            var fond = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fond.name = "Fond panneau";
            fond.transform.SetParent(groupe.transform, false);
            fond.transform.localScale = new Vector3(largeur, hauteur, 0.22f);
            fond.GetComponent<Renderer>().sharedMaterial =
                MateriauDemo("Demo_PanneauCharbon",
                             new Color(0.16f, 0.13f, 0.10f));
            var col = fond.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            // Poteaux sobres.
            foreach (var x in new[] { -largeur * 0.38f, largeur * 0.38f })
            {
                var poteau = GameObject.CreatePrimitive(PrimitiveType.Cube);
                poteau.name = "Poteau panneau";
                poteau.transform.SetParent(groupe.transform, false);
                poteau.transform.localPosition =
                    new Vector3(x, -hauteur * 0.5f - position.y * 0.5f, 0.1f);
                poteau.transform.localScale =
                    new Vector3(0.28f, position.y, 0.28f);
                poteau.GetComponent<Renderer>().sharedMaterial =
                    MateriauDemo("Demo_PoteauBois",
                                 new Color(0.36f, 0.27f, 0.18f));
                var colPoteau = poteau.GetComponent<Collider>();
                if (colPoteau != null)
                    UnityEngine.Object.DestroyImmediate(colPoteau);
            }
            Texte(groupe.transform, texte, new Vector3(0f, 0f, -0.18f),
                  tailleTexte);
        }

        static void Etiquette(Transform parent, string texte,
                              Vector3 position, float tailleTexte)
        {
            var groupe = new GameObject("Etiquette - " + texte.Split('\n')[0]);
            groupe.transform.SetParent(parent, false);
            groupe.transform.position = position;
            var lignes = texte.Split('\n').Length;
            var largeur = Mathf.Max(3.2f,
                texte.Split('\n').Max(l => l.Length) * 0.20f);
            var fond = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fond.name = "Fond etiquette";
            fond.transform.SetParent(groupe.transform, false);
            fond.transform.localScale =
                new Vector3(largeur, lignes * tailleTexte * 1.55f, 0.14f);
            fond.GetComponent<Renderer>().sharedMaterial =
                MateriauDemo("Demo_EtiquetteCharbon",
                             new Color(0.18f, 0.15f, 0.12f));
            var col = fond.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            Texte(groupe.transform, texte, new Vector3(0f, 0f, -0.14f),
                  tailleTexte);
        }

        static void Texte(Transform parent, string texte, Vector3 position,
                          float taille)
        {
            var go = new GameObject("Texte");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var mesh = go.AddComponent<TextMesh>();
            mesh.text = texte;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontSize = 64;
            mesh.characterSize = taille * 0.14f;
            mesh.color = new Color(1f, 0.95f, 0.82f);
            var rendu = go.GetComponent<MeshRenderer>();
            if (rendu != null) rendu.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
