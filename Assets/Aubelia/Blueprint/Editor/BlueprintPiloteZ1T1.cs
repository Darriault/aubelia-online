// Aubelia Online — Blueprint pilote Z1 Val de Givre + demi-transition
// T1 (Cols de Vapeur), 2026-12-17. Source : Docs/WorldBlueprint.md
// lu en entier (332 lignes). Une seule zone pilote, scène séparée
// existante T4ValDeGivre, couche additive idempotente et réversible
// (racine BlueprintPilote_Z1_T1). Aucun design par primitives : seuls
// des prefabs/matériaux/VFX déjà présents (section 1 du blueprint)
// sont posés, alignés, ancrés au terrain et recolorés au besoin.
// Aucun flag renommé : element_env_hiver_glace et exploration_*
// restent tels quels ; TransitionZoneT4 n'est pas touchée (le graphe
// réel Z1 -> Forêt profonde est conservé, T1 est le demi-corridor
// visuel vapeur/glace au portail est). Placements Dave* préservés :
// on ne supprime que notre propre racine, et on refuse si elle
// contient un objet Dave*.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aubelia.PortComplet.Monde.GrandsDecors;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T4;
using Aubelia.Physique;
using Aubelia.EnvironnementVivant;

namespace Aubelia.Blueprint.Editor
{
    public static partial class BlueprintPiloteZ1T1
    {
        public const string NomRacine = "BlueprintPilote_Z1_T1";
        const string CheminScene =
            "Assets/Scenes/PortComplet/T4ValDeGivre.unity";
        const string Rocks =
            "Assets/Aubelia/StorePacks/PrefabsAubelia/rocks/";
        const string Village =
            "Assets/Aubelia/StorePacks/PrefabsAubelia/village/";
        const string Repli =
            "Assets/Aubelia/StorePacks/PrefabsAubelia/village-repli/";
        const string Fantasy =
            "Assets/Aubelia/AssetsExternesGratuits/" +
            "CC0VillageMontagnes/Prefabs/";
        const string Steam =
            "Assets/UnityTechnologies/ParticlePack/EffectExamples/" +
            "Smoke & Steam Effects/Prefabs/";

        static Terrain _terrain;
        static int _poses, _manquants;
        static readonly List<string> _absents = new List<string>();

        [MenuItem("Aubelia/Blueprint/Pilote Z1 Val de Givre + T1 (appliquer)")]
        public static void Appliquer()
        {
            if (!OuvrirScenePilote()) return;
            // V11 : TOUTES les racines pilote (inactives incluses),
            // doublons détruits ; refus si un Dave* vit dedans.
            var anciennes = RacinesPilote();
            foreach (var ancienne in anciennes)
                foreach (var t in ancienne.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Dave"))
                    {
                        EditorUtility.DisplayDialog("Blueprint pilote Z1",
                            "Une racine pilote contient un objet Dave* (" +
                            t.name + ") : rien n'a été modifié.",
                            "Compris");
                        return;
                    }
            foreach (var ancienne in anciennes)
                Object.DestroyImmediate(ancienne);
            if (anciennes.Count > 1)
                Debug.Log("[Blueprint Z1 v11] " + anciennes.Count +
                    " racines pilote trouvées (doublons inclus) : " +
                    "toutes remplacées par une seule.");

            _terrain = Object.FindFirstObjectByType<Terrain>();
            _poses = 0; _manquants = 0; _absents.Clear();
            int mauvaisRetires = RetirerMauvaisBlocsGlace();
            var racine = new GameObject(NomRacine);

            // V2 (2026-12-17, verdict Dave « à améliorer de
            // beaucoup, l'idée est là ») : neige froide + chemins
            // peints au splat, horizon 2 rangées recoloré, densité
            // blueprint en grappes, cours de maisons vivantes,
            // micro-scènes tous les ~45 m. Même couche additive
            // idempotente, mêmes règles blueprint.
            AmbianceEtSplatNeige();
            HorizonV2(racine.transform);
            DemiTransitionT1(racine.transform);
            MicroScenes(racine.transform);
            MicroScenesV2(racine.transform);
            MaisonsV2(racine.transform);
            DensiteV2(racine.transform);
            // V7 (Dave 2026-12-17 13 h 10) : chaque point de
            // récolte a un visuel reconnaissable, et les parvis
            // de portails ne sont plus des places vides.
            RecoltesVisuelles(racine.transform);
            ParvisPortails(racine.transform);
            // V8 (Dave 13 h 21) : les seuils ne sont plus un
            // rond + arche seule. Chaque portail devient un
            // defile dans la roche ou le chemin continue.
            int anciensPortails = DesactiverAnciensPortailsZ1();
            PassagesRocheuxPortails(racine.transform);
            Vista(racine.transform);
            PerfScene();
            int ancragesCorriges = CorrigerAncragesZ1();
            int vivants = VivifierVillageZ1(racine.transform);
            int figes = FigerGrossesStructures();

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            Debug.Log("[Blueprint Z1+T1] Pilote appliqué : " + _poses +
                " prefab(s) existant(s) posé(s), " +
                mauvaisRetires + " mauvais bloc(s) glace " +
                "Block/Square/Tile désactivé(s), " +
                anciensPortails + " ancien(s) portail(s) piliers/" +
                "linteau désactivé(s) au profit des défilés " +
                "rocheux, " +
                ancragesCorriges + " ancrage(s) replacé(s), " +
                vivants + " correction(s) village vivant, " + figes +
                " grosse(s) structure(s) figée(s) kinématique(s), " +
                _manquants +
                " absent(s)" +
                (_absents.Count > 0
                    ? " (" + string.Join(", ", _absents) + ")" : "") +
                ". Sauvegarde la scène (Ctrl+S), puis lance " +
                "Aubelia > Blueprint > Audit ancrage Z1 (volants) " +
                "et Audit pilote Z1 (RTX 3050). Affichage : " +
                "occlusion caméra coupée tant qu'aucun bake " +
                "n'est validé, pour ne plus faire popper la carte.");
        }

        [MenuItem("Aubelia/Blueprint/Pilote Z1 (retirer la couche)")]
        public static void Retirer()
        {
            // V11 : même garde que Appliquer (scène Z1 + Dave*),
            // toutes les racines inactives incluses, et log
            // honnête : retirer la racine ne défait PAS les
            // modifications hors racine du pilote.
            if (!OuvrirScenePilote()) return;
            var racines = RacinesPilote();
            if (racines.Count == 0)
            {
                Debug.Log("[Blueprint Z1] Aucune couche pilote à retirer.");
                return;
            }
            foreach (var racine in racines)
                foreach (var t in racine.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Dave"))
                    {
                        EditorUtility.DisplayDialog("Blueprint pilote Z1",
                            "Une racine pilote contient un objet Dave* (" +
                            t.name + ") : rien n'a été retiré.",
                            "Compris");
                        return;
                    }
            foreach (var racine in racines)
                Object.DestroyImmediate(racine);
            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            Debug.Log("[Blueprint Z1 v11] " + racines.Count +
                " racine(s) pilote retirée(s). PAS entièrement " +
                "réversible : persistent hors racine l'alphamap " +
                "neige tassée, les remaps des couches T4_hiver_*, " +
                "l'ambiance RenderSettings, les désactivations " +
                "(dalles Block/Square/Tile, anciens portails " +
                "piliers/linteau, rubans/berge de terre, rocher " +
                "limite glace du gate), les ancrages replacés et " +
                "triggers de défilé armés, les ombres coupées " +
                "(lumières locales, horizon, petits props), les " +
                "seuils LOD abaissés, les distances terrain, les " +
                "caméras far 450 m sans occlusion, les grosses " +
                "structures figées, la zone patauge fontaine " +
                "resserrée et le scintillement du brasero. " +
                "Réactiver/régler à la main dans la hiérarchie " +
                "si besoin ; sauvegarde Dave jamais touchée.");
        }

        // V11 : toutes les racines pilote de la scène active,
        // inactives incluses (GameObject.Find les ratait et un
        // doublon inactif survivait à chaque réapplication).
        static System.Collections.Generic.List<GameObject> RacinesPilote()
        {
            var liste = new System.Collections.Generic.List<GameObject>();
            foreach (var go in EditorSceneManager.GetActiveScene()
                         .GetRootGameObjects())
                if (go.name == NomRacine) liste.Add(go);
            return liste;
        }

        static GameObject TrouverRacinePilote()
        {
            var racines = RacinesPilote();
            foreach (var r in racines)
                if (r.activeInHierarchy) return r;
            return racines.Count > 0 ? racines[0] : null;
        }

        // V11 : Dave* préservé par ASCENDANCE, pas seulement par
        // le nom de l'objet touché (un enfant mal nommé d'un
        // placement Dave* restait modifiable).
        static bool SousDave(Transform t)
        {
            for (var x = t; x != null; x = x.parent)
                if (x.name.StartsWith("Dave")) return true;
            return false;
        }

        // V11 pop-in : une modification scriptée d'une instance
        // prefab existante (LOD, ombre, désactivation, ancrage,
        // rigidbody, caméra) doit être ENREGISTRÉE comme override
        // d'instance, sinon elle peut revert à la sauvegarde /
        // réouverture et le pop-in revient sans trace.
        static void EnregistrerInstance(Object o)
        {
            if (o == null) return;
            if (PrefabUtility.IsPartOfPrefabInstance(o))
                PrefabUtility.RecordPrefabInstancePropertyModifications(o);
            EditorUtility.SetDirty(o);
        }

        static void EnregistrerModifications(GameObject go)
        {
            if (go == null) return;
            EnregistrerInstance(go);
            foreach (var c in go.GetComponentsInChildren<Component>(true))
                if (c != null) EnregistrerInstance(c);
        }

        static bool OuvrirScenePilote()
        {
            var active = EditorSceneManager.GetActiveScene();
            if (active.path == CheminScene) return true;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return false;
            EditorSceneManager.OpenScene(CheminScene);
            return true;
        }

        // Étape 1 blueprint : silhouettes d'horizon LOD sans colliders,
        // sud bas/loin pour la caméra basse, trouée au portail est.
        static void Horizon(Transform parent)
        {
            var groupe = Groupe(parent, "Horizon LOD (sans colliders)");
            // x, z, hauteur cible, prefab Mountain_L
            var pics = new[]
            {
                new Vector4(-150f, 95f, 62f, 1f),
                new Vector4(-70f, 125f, 72f, 4f),   // L1 Pic du Givre
                new Vector4(25f, 130f, 66f, 2f),
                new Vector4(120f, 105f, 58f, 5f),
                new Vector4(165f, 55f, 50f, 3f),
                new Vector4(-175f, 10f, 54f, 6f),
                new Vector4(-140f, -105f, 34f, 2f),
                new Vector4(60f, -125f, 30f, 1f),
            };
            foreach (var p in pics)
            {
                var go = Poser(groupe,
                    Rocks + "Aubelia_Mountain_L_0" + (int)p.w + "_LOD.prefab",
                    p.x, p.y, p.z, p.x * 0.7f, true);
                if (go == null) continue;
                foreach (var c in go.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // Demi-transition T1 (30-50 m côté Z1) au portail est
        // (80,32) : glace fendue au nord, roche sombre braise au sud,
        // vapeur entre les deux. Centre du chemin (z=32) dégagé.
        static void DemiTransitionT1(Transform parent)
        {
            var groupe = Groupe(parent, "Demi-transition T1 Cols de Vapeur");
            var matBraise = AssetDatabase.LoadAssetAtPath<Material>(
                "Assets/Aubelia/PortComplet/Monde/T4/Materiaux/" +
                "T4_Rocher_braise.mat");
            float[] xs = { 50f, 58f, 66f, 74f };
            for (int i = 0; i < xs.Length; i++)
            {
                Poser(groupe, Rocks + "Aubelia_Sharp_Snow_Rock_" +
                    (2 + i * 2) + ".prefab",
                    xs[i], 38.5f + (i % 2) * 2f, 3.2f + i * 0.4f,
                    40f * i, false);
                var sombre = Poser(groupe, Rocks + "Aubelia_Sharp_Rock_" +
                    (2 + i * 2) + ".prefab",
                    xs[i] + 3f, 25.5f - (i % 2) * 2f, 2.8f + i * 0.35f,
                    -35f * i, false);
                if (sombre != null && matBraise != null)
                    foreach (var r in sombre.GetComponentsInChildren<Renderer>(true))
                    {
                        var mats = r.sharedMaterials;
                        for (int m = 0; m < mats.Length; m++)
                            mats[m] = matBraise;
                        r.sharedMaterials = mats;
                    }
                // Sources reculées à 6 m de l'axe (avant 4 m : le
                // panache traversait le chemin) et physique réelle :
                // colonne de vapeur qui pousse vers le haut si on
                // saute dedans, comme EauSurLave (+5 m/s²).
                float zVapeur = i % 2 == 0 ? 38f : 26f;
                var vapeur = Poser(groupe, Steam +
                    (i % 2 == 0 ? "RisingSteam.prefab"
                                : "PressurisedSteam.prefab"),
                    xs[i] + 1.5f, zVapeur, 0f, 0f, false);
                if (vapeur != null)
                {
                    BornerVfx(vapeur, 140);
                    var zoneVapeur = ZoneSurface.Creer(
                        "Vapeur T1 (poussée réelle)",
                        TypeSurface.Neige,
                        new Vector3(xs[i] + 1.5f,
                            Sol(xs[i] + 1.5f, zVapeur) + 2f, zVapeur),
                        new Vector3(2.4f, 4f, 2.4f),
                        vent: Vector3.up * 5f);
                    zoneVapeur.transform.SetParent(groupe, true);
                }
            }
            // Arche de stalactites de substitution (blueprint 1.7) :
            // Sharp_Snow_Rock tête en bas, hors axe de marche.
            var arche = Poser(groupe, Rocks + "Aubelia_Sharp_Snow_Rock_5.prefab",
                70f, 39f, 4.5f, 15f, false);
            if (arche != null)
            {
                arche.transform.rotation =
                    Quaternion.Euler(180f, 15f, 0f);
                // Ré-ancrage après retournement : avant, le pivot
                // retourné laissait l'arche volante ou enfoncée.
                var ba = BoundsDe(arche);
                var pa = arche.transform.position;
                pa.y += Sol(70f, 39f) - 0.25f - ba.min.y;
                arche.transform.position = pa;
            }
        }

        // Règle ESO 45 m : micro-scènes de 4-8 props existants en
        // bordure de route, jamais sur le chemin ni la place.
        static void MicroScenes(Transform parent)
        {
            var groupe = Groupe(parent, "Micro-scènes (règle 45 m)");
            // Convoi enlisé près du spawn ouest, hors chemin.
            Poser(groupe, Village + "Aubelia_Wooden_Cart_URP.prefab",
                -64f, -22f, 1.5f, 35f, false);
            Poser(groupe, Village + "Aubelia_Wooden_Barrel_URP.prefab",
                -61.5f, -20.5f, 1f, 0f, false);
            Poser(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                -62.5f, -24f, 0.9f, 20f, false);
            Poser(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Bag.prefab",
                -60.8f, -23f, 0.7f, -15f, false);
            // Fumoir + chaudron en bordure de Givreval (place dégagée).
            Poser(groupe, Village + "Aubelia_Smoker_URP.prefab",
                -30f, 15f, 2.2f, 180f, false);
            Poser(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Cauldron.prefab",
                -27.5f, 14f, 0.9f, 0f, false);
            Poser(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Banner_1.prefab",
                -32f, 13.5f, 2.6f, 170f, false);
            // Camp de mineur au sud, près de la récolte cristal.
            Poser(groupe, Repli +
                "Aubelia_EA03_Prop_Container_Crate_01a_PRE.prefab",
                35f, -14f, 0.9f, 10f, false);
            Poser(groupe, Village + "Aubelia_Wooden_Bucket_URP.prefab",
                36.5f, -15f, 0.55f, 0f, false);
            Poser(groupe, Village + "Aubelia_Stump_A_URP.prefab",
                34f, -16f, 0.7f, 0f, false);
            Poser(groupe, Repli +
                "Aubelia_EA03_Prop_House_Stove_01b_PRE.prefab",
                37f, -12.5f, 1.1f, -30f, false);
        }

        // Densité Z1 blueprint : rochers neigeux en bordures,
        // arbres dénudés rares, buissons clairsemés. Exclusions :
        // place (-50,20) 48x32, chemins, packs monstres, portails.
        static void Bordures(Transform parent)
        {
            var groupe = Groupe(parent, "Bordures neige (densité Z1)");
            var rng = new System.Random(1712);
            int poses = 0, essais = 0;
            while (poses < 30 && essais++ < 300)
            {
                float x = -78f + (float)rng.NextDouble() * 150f;
                float z = -44f + (float)rng.NextDouble() * 88f;
                if (Exclu(x, z)) continue;
                // V4 : Block/Square/Tile = dalles modulaires
                // blanches volantes sur capture Dave, interdites.
                string famille = poses % 2 == 0 ? "Sharp" : "Flat";
                int n = 1 + rng.Next(famille == "Sharp" ? 11 : 12);
                var go = Poser(groupe, Rocks + "Aubelia_" + famille +
                    "_Snow_Rock_" + n + ".prefab", x, z,
                    0.8f + (float)rng.NextDouble() * 1.8f,
                    (float)rng.NextDouble() * 360f, false);
                if (go != null) poses++;
            }
            float[,] arbres = { { -70f, 38f }, { -18f, 40f },
                { 18f, -40f }, { 58f, 8f }, { -44f, -38f } };
            for (int i = 0; i < arbres.GetLength(0); i++)
            {
                Poser(groupe, Repli +
                    "Aubelia_EA03_Nature_Tree_06b_PRE.prefab",
                    arbres[i, 0], arbres[i, 1], 6.5f, i * 63f, false);
                Poser(groupe, Rocks + "Aubelia_Flat_Snow_Rock_" +
                    (3 + i) + ".prefab",
                    arbres[i, 0] + 1.6f, arbres[i, 1] + 1f, 0.8f,
                    i * 40f, false);
            }
            float[,] buissons = { { -56f, -8f }, { -6f, 38f },
                { 26f, 12f }, { 62f, -34f }, { 8f, -14f } };
            for (int i = 0; i < buissons.GetLength(0); i++)
                Poser(groupe, Repli +
                    "Aubelia_EA03_Nature_Bush_04a_PRE.prefab",
                    buissons[i, 0], buissons[i, 1], 1.1f, i * 51f, false);
        }

        // Vista V1 : marches Flat_Snow_Rock ancrées bounds (Tile
        // = dalle modulaire retirée v4 ; pas <= 0,35 m de montée
        // par marche via enfoncement, jamais d'écrasement) + coffre
        // existant. Flag exploration_vista_givre, une fois par perso.
        static void Vista(Transform parent)
        {
            foreach (var r in Object.FindObjectsByType<RecompenseExploration>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (r.id == "vista_givre")
                {
                    // V11 : déjà présente (hors racine régénérée) =
                    // non dupliquée, mais ré-ancrée quand même
                    // (coffre volant +0,47 m mesuré à 67,-24).
                    if (!SousDave(r.transform))
                    {
                        var coffreExistant = r.gameObject;
                        var p0 = coffreExistant.transform.position;
                        float support = Sol(p0.x, p0.z);
                        foreach (var t in Object.FindObjectsByType<
                                     Transform>(
                                     FindObjectsInactive.Include,
                                     FindObjectsSortMode.None))
                        {
                            if (!t.name.Contains("Flat_Snow_Rock"))
                                continue;
                            if (Mathf.Abs(t.position.x - p0.x) > 3f ||
                                Mathf.Abs(t.position.z - p0.z) > 3f)
                                continue;
                            support = Mathf.Max(support,
                                HauteurSurfaceSous(t.gameObject,
                                    p0.x, p0.z, 0.55f));
                        }
                        var b0 = BoundsDe(coffreExistant);
                        p0.y += (support - 0.03f) - b0.min.y;
                        coffreExistant.transform.position = p0;
                        EnregistrerModifications(coffreExistant);
                    }
                    Debug.Log("[Blueprint Z1] Vista déjà présente " +
                        "(exploration_vista_givre) : non dupliquée, " +
                        "coffre ré-ancré sur sa plateforme.");
                    return;
                }
            var groupe = Groupe(parent, "Vista V1 banquise");
            float bx = 56f, bz = -30f;
            float sol = Sol(bx, bz);
            for (int i = 0; i < 6; i++)
            {
                // Marches de plus en plus hautes, base toujours au
                // sol (avant : même rocher levé en l'air, marches
                // volantes sans support). Montée ~0,35 m par pas.
                var marche = Poser(groupe, Rocks +
                    "Aubelia_Flat_Snow_Rock_" + (2 + i) + ".prefab",
                    bx + i * 1.7f, bz + i * 0.9f,
                    0.9f + i * 0.35f, i * 24f, false);
                if (marche == null) continue;
                if (marche.GetComponentInChildren<Collider>() == null)
                {
                    var col = marche.AddComponent<BoxCollider>();
                    col.size = new Vector3(1.8f, 0.5f, 1.8f);
                    col.center = new Vector3(0f, -0.1f, 0f);
                }
            }
            // Plateforme rocheuse pleine sous le coffre (avant :
            // coffre levé à +2,1 m sans support).
            var plateforme = Poser(groupe, Rocks +
                "Aubelia_Flat_Snow_Rock_4.prefab",
                bx + 11f, bz + 6f, 2.3f, 35f, false);
            var coffre = Poser(groupe, Repli +
                "Aubelia_EA03_Prop_Container_Chest_02a_PRE.prefab",
                bx + 11f, bz + 6f, 0.9f, -120f, false);
            if (coffre == null) return;
            // V11 : le coffre flottait de +0,47 m (67,-24) — le
            // max des bounds de la plateforme est un pic latéral,
            // pas la surface sous le coffre. Ré-ancrage par la
            // surface réelle (sommets du mesh plateforme près de
            // l'axe du coffre), repli bounds puis sol.
            float sommet = plateforme != null
                ? HauteurSurfaceSous(plateforme,
                      bx + 11f, bz + 6f, 0.55f)
                : sol + 2.1f;
            var bc = BoundsDe(coffre);
            var pos = coffre.transform.position;
            pos.y += (sommet - 0.03f) - bc.min.y;
            coffre.transform.position = pos;
            EnregistrerModifications(coffre);
            var recompense = coffre.AddComponent<RecompenseExploration>();
            recompense.id = "vista_givre";
            recompense.libelle = "Coffre du point de vue — Val de Givre";
            recompense.or = 25 + 20 * 4;   // formule DonneesGrandsDecors
            recompense.xp = 20 + 20 * 3;
            recompense.itemId = "potion_sante";
            recompense.itemQte = 2;
            recompense.automatique = false;
        }

        // Surface réelle d'un objet sous un point (x,z) : plus
        // haut sommet de mesh dans le rayon donné. Repli :
        // bounds max. Sert au coffre vista (plateforme rocheuse
        // irrégulière : les bounds seuls le faisaient flotter).
        static float HauteurSurfaceSous(GameObject go,
            float x, float z, float rayon)
        {
            float meilleur = float.NegativeInfinity;
            float r2 = rayon * rayon;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                // Mesh énorme : les bounds suffisent, pas de scan.
                if (mf.sharedMesh.vertexCount > 20000) continue;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var monde = mf.transform.TransformPoint(v);
                    float dx = monde.x - x, dz = monde.z - z;
                    if (dx * dx + dz * dz <= r2 &&
                        monde.y > meilleur)
                        meilleur = monde.y;
                }
            }
            if (float.IsNegativeInfinity(meilleur))
                meilleur = BoundsDe(go).max.y;
            return meilleur;
        }

        // V4 : désactiver (réversible, jamais détruire) toute
        // dalle modulaire Block/Square/Tile Snow_Rock déjà dans
        // la scène, pilote ou couche environnement existante.
        // Dave* jamais touché. Le pilote régénéré ne les repose
        // plus (garde dans Poser + familles Sharp/Flat).
        static int RetirerMauvaisBlocsGlace()
        {
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!t.gameObject.activeSelf) continue;
                string nom = t.name;
                if (SousDave(t)) continue;
                if (!nom.Contains("_Block_Snow_Rock_") &&
                    !nom.Contains("_Square_Snow_Rock_") &&
                    !nom.Contains("_Tile_Snow_Rock_")) continue;
                t.gameObject.SetActive(false);
                EnregistrerInstance(t.gameObject);
                n++;
            }
            if (n > 0)
                Debug.Log("[Blueprint Z1 v4] " + n +
                    " dalle(s) Block/Square/Tile désactivée(s) " +
                    "(réversible dans la hiérarchie).");
            return n;
        }

        // V6 tour complet : ancrages système replacés aux postes
        // logiques (données DonneesMondeT4 mises à jour en miroir).
        // Tomas devant son brasero/enclume, Sève-Louise près de
        // l'étal de marché sud, pack2 hors du chemin de l'est
        // (combat dans le chemin = contraire aux règles).
        static int CorrigerAncragesZ1()
        {
            var cibles = new System.Collections.Generic.Dictionary<string, Vector2>
            {
                { "pnj_forgeron", new Vector2(-40.5f, 21.5f) },
                { "pnj_habitante", new Vector2(-55.5f, 8.8f) },
                // Territoires animaux séparés (Dave 13 h 37 :
                // « trop partout et mêlangés ») : meute nord,
                // loutres berges NE, slimes lac gelé, meute
                // plaine SE, chauves-souris falaises SE.
                { "monstres_pack1", new Vector2(-6f, 38f) },
                { "monstres_pack2", new Vector2(40f, 40f) },
                { "monstres_pack3", new Vector2(2f, -10f) },
                { "monstres_pack4", new Vector2(24f, -42f) },
                { "monstres_pack5", new Vector2(62f, -30f) },
            };
            int n = 0;
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (a.ZoneId != "elem_hiver") continue;
                if (!cibles.TryGetValue(a.Nom, out var xz)) continue;
                // V11 : jamais écraser un ancrage sous Dave*.
                if (SousDave(a.transform)) continue;
                a.transform.position = new Vector3(
                    xz.x, Sol(xz.x, xz.y), xz.y);
                EnregistrerModifications(a.gameObject);
                n++;
            }
            // Défilés : le rond visuel a disparu, pas le
            // téléporteur. Trigger invisible large dans l'axe
            // du chemin sur chaque ancrage portail Z1.
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (a.ZoneId != "elem_hiver" ||
                    a.Type != TypeAncrage.Portail) continue;
                if (SousDave(a.transform)) continue;
                a.gameObject.SetActive(true);
                a.enabled = true;
                var col = a.GetComponent<BoxCollider>();
                if (col == null)
                    col = a.gameObject.AddComponent<BoxCollider>();
                col.enabled = true;
                col.isTrigger = true;
                col.size = new Vector3(7.5f, 4f, 7f);
                col.center = Vector3.up * 2f;
                var transition =
                    a.GetComponent<TransitionZoneT4>();
                if (transition == null)
                    transition = a.gameObject
                        .AddComponent<TransitionZoneT4>();
                transition.enabled = true;
                transition.zoneSource = a.ZoneId;
                transition.zoneCible = a.ZoneCible;
                transition.spawnCible = a.SpawnCible;
                transition.gate = a.Gate ?? "";
                EnregistrerModifications(a.gameObject);
                n++;
            }
            return n;
        }

        // V6 : village vivant — flamme réelle existante sur le
        // brasero de forge + scintillement de sa lumière, zone
        // patauge de fontaine resserrée au bassin rond (avant :
        // carré 3,9 m, eau peu profonde sur les pavés aux coins).
        static int VivifierVillageZ1(Transform parent)
        {
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(t)) continue;
                if (t.name.StartsWith("Brasero forge accordage"))
                {
                    var flamme = Poser(parent,
                        "Assets/UnityTechnologies/ParticlePack/" +
                        "EffectExamples/Fire & Explosion Effects/" +
                        "Prefabs/TinyFlames.prefab",
                        t.position.x, t.position.z, 0f, 0f, false);
                    if (flamme != null)
                    {
                        // Sur les braises (coupe à +1,24 m), pas au sol.
                        var pf = flamme.transform.position;
                        pf.y = t.position.y + 1.25f;
                        flamme.transform.position = pf;
                        BornerVfx(flamme, 80);
                        n++;
                    }
                }
                if (t.name.StartsWith("Lumière brasero"))
                {
                    var lumiere = t.GetComponent<Light>();
                    if (lumiere != null &&
                        t.GetComponent<ScintillementFeuAubelia>() == null)
                    {
                        var s = t.gameObject
                            .AddComponent<ScintillementFeuAubelia>();
                        s.intensiteBase = lumiere.intensity;
                        EnregistrerModifications(t.gameObject);
                        n++;
                    }
                }
                if (t.name.StartsWith("Zone eau fontaine village"))
                {
                    var col = t.GetComponent<BoxCollider>();
                    if (col != null)
                    {
                        // V11 : patauge <= 2,5 m, coins dans le
                        // bassin (2,4 m de côté = coin à 1,70 m
                        // du centre ; avant 2,9 m, eau peu
                        // profonde sur les pavés aux coins).
                        // Gerbe T1 (FontaineEau) NON branchée :
                        // composant de la fontaine ville avec
                        // matériaux/audio dédiés, pas réutilisable
                        // sans risque sur le décor Z1 — restant nommé.
                        col.size = new Vector3(2.4f, col.size.y, 2.4f);
                        EnregistrerModifications(t.gameObject);
                        n++;
                    }
                }
            }
            return n;
        }

        // Budget RTX 3050 (blueprint section 0/2) : points/spots sans
        // ombres, directionnelle Soft, ombres 70 m, instancing sur
        // les matériaux du pilote, caméras occlusion activée.
        static void PerfScene()
        {
            int points = 0;
            // V11 : inactives incluses (une lumière locale
            // réactivée plus tard ne doit pas ramener ses ombres),
            // Dave* préservé, overrides d'instance enregistrés.
            foreach (var l in Object.FindObjectsByType<Light>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(l.transform)) continue;
                if (l.type == LightType.Directional)
                {
                    if (l.shadows == LightShadows.Hard)
                    {
                        l.shadows = LightShadows.Soft;
                        EnregistrerInstance(l);
                    }
                }
                else if (l.shadows != LightShadows.None)
                {
                    l.shadows = LightShadows.None;
                    EnregistrerInstance(l);
                    points++;
                }
            }
            // Audit scène PC : 90 % des renderers lançaient des
            // ombres (horizon Store 24/24, galets, petits props).
            // Couper le cast sur horizon/grands décors et tout
            // renderer < 2,2 m hors bâtiments ; Dave* intact.
            foreach (var r in Object.FindObjectsByType<Renderer>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                bool horizon = false;
                for (var x = r.transform; x != null; x = x.parent)
                    if (x.name.Contains("Mountain_L") ||
                        x.name.StartsWith("Store montagnes") ||
                        x.name.StartsWith("Grands décors") ||
                        x.name.StartsWith("Horizon")) horizon = true;
                if (SousDave(r.transform)) continue;
                if ((horizon || (r.bounds.size.y < 2.2f &&
                        !EstBatiment(r.transform))) &&
                    r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    EnregistrerInstance(r);
                }
            }
            // Particules d'ambiance vie sans plafond (feu/fumée/
            // pollen) bornées comme le reste du pilote.
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (ps.gameObject.name.StartsWith("Vie "))
                    BornerVfx(ps.gameObject, 120);
            // Rocher « limite glace » en plein passage du gate
            // (65,32,7) : désactivé réversiblement, les 13 autres
            // limites de l'anneau restent.
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(t)) continue;
                var p = t.position;
                if (Mathf.Abs(p.x - 65f) < 1.5f &&
                    Mathf.Abs(p.z - 32.7f) < 1.5f &&
                    t.gameObject.activeSelf &&
                    t.GetComponentInChildren<Renderer>(true) != null)
                {
                    t.gameObject.SetActive(false);
                    EnregistrerInstance(t.gameObject);
                }
            }
            // V11 URP : QualitySettings.shadowDistance est un
            // no-op en URP et le pilote éditeur n'écrit plus les
            // QualitySettings globaux. L'asset URP partagé n'est
            // pas muté ici : le préréglage runtime
            // (PrereglagesGraphiquesT5.Appliquer, Moyen = ombres
            // 70 m, cascades 2, shadowmap 2048, MSAA 2, render
            // scale 1) le règle en Play. Ici on LIT et on nomme.
            string urpLu = "asset URP courant introuvable";
            if (GraphicsSettings.currentRenderPipeline
                    is UniversalRenderPipelineAsset urp)
                urpLu = "asset URP « " + urp.name + " » lu sans " +
                    "mutation : ombres " + urp.shadowDistance +
                    " m, cascades " + urp.shadowCascadeCount +
                    ", shadowmap " +
                    urp.mainLightShadowmapResolution + ", MSAA " +
                    urp.msaaSampleCount + ", renderScale " +
                    urp.renderScale + " (cible Moyen runtime : " +
                    "70 m / 2 / 2048 / 2 / 1)";
            string affichage = AffichageCarteComplete();
            Debug.Log("[Blueprint Z1] Perf : " + points +
                " lumière(s) locale(s) passée(s) en LightShadows.None. " +
                urpLu + ". " + affichage);
        }

        // V8 pop-in (Dave 2026-12-17 13 h 21 : « beaucoup
        // d'items apparaissent vraiment quand on est a cote,
        // je veux que tout s'affiche dans la carte »).
        // Causes mesurees dans la scene PC : 83 LODGroup nature
        // culled a 2 % de hauteur ecran (un buisson de 0,5 m
        // disparaissait vers 30 m), 20 horizon a 1,2 %, terrain
        // details 80 m, arbres billboard des 50 m, camera
        // occlusion activee sans aucune donnee bakee. On garde
        // le budget RTX 3050 par les ombres courtes et le
        // batching/instancing, pas par des objets qui poppent.
        static string AffichageCarteComplete()
        {
            int lodGroupes = 0, lodSeuils = 0, lodDaveIgnores = 0;
            var lodRestants = new System.Collections.Generic.List<string>();
            foreach (var groupe in Object.FindObjectsByType<LODGroup>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(groupe.transform))
                { lodDaveIgnores++; continue; }
                var lods = groupe.GetLODs();
                if (lods.Length == 0) continue;
                for (int i = 0; i < lods.Length; i++)
                {
                    float avant = lods[i].screenRelativeTransitionHeight;
                    // Dernier niveau : presque jamais culled dans
                    // une carte de 168x96 m + horizon. Niveaux
                    // pleins : gardes beaucoup plus loin, puis
                    // fondu croise au lieu d'un saut visible.
                    float cible = i == lods.Length - 1
                        ? 0.0015f
                        : i == 0 ? 0.10f : 0.035f;
                    if (avant > cible)
                    {
                        lods[i].screenRelativeTransitionHeight = cible;
                        lodSeuils++;
                    }
                    lods[i].fadeTransitionWidth = 0.25f;
                }
                groupe.SetLODs(lods);
                groupe.fadeMode = LODFadeMode.CrossFade;
                groupe.animateCrossFading = true;
                groupe.RecalculateBounds();
                // V11 : sans enregistrement d'instance, les
                // seuils retunés sur les prefabs existants
                // pouvaient revert à la réouverture (pop-in
                // revenu). Puis relecture de contrôle.
                EnregistrerInstance(groupe);
                var relus = groupe.GetLODs();
                if (relus.Length > 0)
                {
                    float seuilFinal = relus[relus.Length - 1]
                        .screenRelativeTransitionHeight;
                    if (seuilFinal > 0.004f)
                        lodRestants.Add(groupe.name + " (racine " +
                            groupe.transform.root.name + ", seuil " +
                            (seuilFinal * 100f).ToString("0.00") +
                            " %)");
                }
                lodGroupes++;
            }
            if (lodRestants.Count > 0)
                Debug.LogWarning("[Blueprint Z1 v11] LOD encore " +
                    "culled au-dessus de 0,4 % après retune : " +
                    string.Join(", ", lodRestants));

            // Personnages/monstres animes : bounds toujours a
            // jour, jamais culled parce que le squelette bouge.
            int skinned = 0;
            foreach (var r in Object.FindObjectsByType<
                         SkinnedMeshRenderer>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(r.transform)) continue;
                if (!r.updateWhenOffscreen)
                {
                    r.updateWhenOffscreen = true;
                    EnregistrerInstance(r);
                    skinned++;
                }
            }

            if (_terrain != null)
            {
                _terrain.detailObjectDistance = 240f;
                _terrain.detailObjectDensity = 1f;
                _terrain.treeDistance = 600f;
                _terrain.treeBillboardDistance = 240f;
                _terrain.treeMaximumFullLODCount = Mathf.Max(
                    _terrain.treeMaximumFullLODCount, 512);
                _terrain.heightmapPixelError = Mathf.Min(
                    _terrain.heightmapPixelError, 3f);
                _terrain.basemapDistance = 240f;
                EditorUtility.SetDirty(_terrain);
            }

            int cameras = 0;
            foreach (var cam in Object.FindObjectsByType<Camera>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(cam.transform)) continue;
                cam.farClipPlane = Mathf.Max(cam.farClipPlane, 450f);
                // Aucun bake d'occlusion dans Z1 : desactive
                // jusqu'a un vrai bake valide en Play. Le
                // frustum culling normal reste actif.
                cam.useOcclusionCulling = false;
                cam.layerCullSpherical = false;
                cam.layerCullDistances = new float[32];
                EnregistrerInstance(cam);
                cameras++;
            }
            // V11 : QualitySettings.lodBias global retiré du
            // pilote éditeur (le préréglage runtime Moyen pose
            // 1,6 ; Faible 0,7 = pop-in assumé et signalé).
            return "Affichage carte complete : " + lodGroupes +
                " LODGroup retunes et enregistres (" + lodSeuils +
                " seuil(s) abaisses, cull final 0,15 % ecran, " +
                "crossfade, " + lodRestants.Count +
                " restant(s) >0,4 % relus, " + lodDaveIgnores +
                " groupe(s) Dave* intact(s)), terrain " +
                "details/arbres 240 m, " +
                cameras + " camera(s) far 450 m sans occlusion " +
                "ni cull par layer, " + skinned +
                " skinned bounds toujours actifs.";
        }

        static bool Exclu(float x, float z)
        {
            // Place de Givreval 48x32 centrée (-50,20) + marge.
            if (Mathf.Abs(x + 50f) < 27f && Mathf.Abs(z - 20f) < 19f)
                return true;
            var zone = DonneesMondeT4.ParId("hiver");
            if (zone == null) return false;
            foreach (var a in zone.Ancrages)
                if (Vector2.Distance(new Vector2(x, z),
                        new Vector2(a.Position.x, a.Position.z)) < 11f)
                    return true;
            foreach (var chemin in zone.Chemins)
                for (int i = 0; i + 1 < chemin.Length; i++)
                    if (DistanceSegment(new Vector2(x, z),
                            chemin[i], chemin[i + 1]) < 6f)
                        return true;
            return false;
        }

        static float DistanceSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = ab.sqrMagnitude < 0.001f ? 0f :
                Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        static Transform Groupe(Transform parent, string nom)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static float Sol(float x, float z)
        {
            if (_terrain == null) return 0f;
            return _terrain.SampleHeight(new Vector3(x, 0f, z)) +
                   _terrain.transform.position.y;
        }

        // Pose un prefab existant, échelle UNIFORME vers la hauteur
        // cible (0 = échelle native), ancré au sol par ses bounds.
        static GameObject Poser(Transform parent, string chemin,
            float x, float z, float hauteurCible, float yaw,
            bool horizon)
        {
            // V4 (captures Dave 12 h 27) : Block/Square/Tile
            // Snow_Rock sont des dalles modulaires blanches à
            // empreinte énorme, pas des rochers. Interdites
            // partout dans le pilote, même si un appel futur
            // les redemande.
            if (chemin.Contains("_Block_Snow_Rock_") ||
                chemin.Contains("_Square_Snow_Rock_") ||
                chemin.Contains("_Tile_Snow_Rock_"))
            {
                _manquants++;
                if (!_absents.Contains(chemin + " (dalle interdite v4)"))
                    _absents.Add(chemin + " (dalle interdite v4)");
                return null;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (prefab == null)
            {
                _manquants++;
                if (!_absents.Contains(chemin)) _absents.Add(chemin);
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, Sol(x, z), z);
            // V3 ancrage (Dave : objets à terre mauvaise
            // orientation, poutre horizontale) : préserver la
            // rotation d'origine du prefab (certains sont bakés
            // X -90 FBX ; l'écraser en yaw pur les couchait).
            // Le yaw demandé tourne AUTOUR de cette pose.
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f)
                * prefab.transform.rotation;
            if (hauteurCible > 0f)
            {
                var bounds = BoundsDe(go);
                if (bounds.size.y > 0.01f)
                {
                    float s = Mathf.Clamp(
                        hauteurCible / bounds.size.y, 0.02f, 8f);
                    go.transform.localScale *= s;
                }
            }
            if (!horizon)
            {
                // V4 : borner l'EMPREINTE, pas seulement la
                // hauteur. Un prefab plat scalé sur sa hauteur
                // cible devenait une dalle de 6-10 m de large.
                // Plafond : 6,5 m absolu et 4x la hauteur cible
                // (2,4 m mini pour les petits props), échelle
                // uniforme seulement, jamais d'écrasement.
                var bf = BoundsDe(go);
                float empreinte = Mathf.Max(bf.size.x, bf.size.z);
                float plafond = hauteurCible > 0f
                    ? Mathf.Clamp(hauteurCible * 4f, 2.4f, 6.5f)
                    : 6.5f;
                if (empreinte > plafond)
                    go.transform.localScale *= plafond / empreinte;
            }
            if (horizon)
            {
                // Mountain_L est une tuile large et basse
                // (~100 m x ~8 m) : la scaler à 62 m de haut la
                // rendait ~700 m large, par-dessus la carte
                // (pilote Z1, joueur invisible / cadre bouché).
                // Silhouette d'horizon = largeur bornée, hauteur
                // réduite en proportion, jamais d'écrasement.
                var bh = BoundsDe(go);
                float largeur = Mathf.Max(bh.size.x, bh.size.z);
                // Plafond par rangée (audit : 190 m partout =
                // tous les pics écrasés à ~15 m, rangée lointaine
                // plus petite que la proche). Largeur cible
                // proportionnelle à la hauteur demandée.
                float plafondLargeur = Mathf.Clamp(
                    hauteurCible * 3.2f, 120f, 280f);
                if (largeur > plafondLargeur)
                    go.transform.localScale *= plafondLargeur / largeur;
            }
            // Ancrer v3 : bas des bounds sur le point de terrain
            // LE PLUS BAS sous l'empreinte (coins + centre), pas
            // seulement le centre — sur pente, l'objet flottait
            // côté aval (blocs de glace volants). Enfoncement
            // proportionnel : 6 cm petit prop, jusqu'à 35 cm
            // gros rocher (neige accumulée à la base).
            var b = BoundsDe(go);
            float solBas = Sol(x, z);
            foreach (float cx in new[] { b.min.x, b.max.x })
                foreach (float cz in new[] { b.min.z, b.max.z })
                    solBas = Mathf.Min(solBas, Sol(cx, cz));
            float enfonce = horizon ? 2f
                : Mathf.Clamp(0.06f + b.size.y * 0.04f, 0.06f, 0.35f);
            var p = go.transform.position;
            p.y += solBas - b.min.y - enfonce;
            go.transform.position = p;

            // Physique statique v3 (Dave : maison qui bouge) :
            // le décor pilote ne doit jamais être dynamique.
            // Rigidbody retiré, colliders gardés statiques.
            foreach (var rb in go.GetComponentsInChildren<Rigidbody>(true))
                Object.DestroyImmediate(rb);

            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                if (b.size.y < 4f || horizon)
                    r.shadowCastingMode = ShadowCastingMode.Off;
            // V11 : plus d'enableInstancing sur les matériaux
            // PARTAGÉS du prefab (mutation d'asset globale, toutes
            // scènes, et incompatible SRP Batcher). L'instancing
            // ne se pose que sur les clones de teinte du pilote.
            foreach (var l in go.GetComponentsInChildren<Light>(true))
                l.shadows = LightShadows.None;
            // Horizon LOD : aucun collider, jamais.
            if (horizon)
                foreach (var c in go.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
            // Flags statiques sur TOUTE la hiérarchie (avant :
            // racine seulement, les renderers enfants ne batchaient
            // pas). Horizon : Occludee seulement (silhouette géante
            // + LODGroup = batching/occlusion ruineux).
            // V11 : OccluderStatic pas sur les petits props (ils
            // n'occultent rien et gonflent le bake), et flags en
            // OR avec l'existant, jamais écrasés.
            bool petitProp = b.size.y < 2.5f;
            var flags = horizon
                ? StaticEditorFlags.OccludeeStatic
                : StaticEditorFlags.BatchingStatic |
                  StaticEditorFlags.OccludeeStatic |
                  (petitProp ? 0 : StaticEditorFlags.OccluderStatic);
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(
                    t.gameObject,
                    GameObjectUtility.GetStaticEditorFlags(
                        t.gameObject) | flags);
            EnregistrerModifications(go);
            _poses++;
            return go;
        }

        // Bounds v3 : mesh seulement. Les ParticleSystemRenderer
        // (bounds énormes/animés) et les LOD > 0 faussaient
        // l'ancrage (objet posé trop haut = volant, ou échelle
        // calculée sur la mauvaise hauteur).
        static Bounds BoundsDe(GameObject go)
        {
            var lod0 = new System.Collections.Generic.HashSet<Renderer>();
            foreach (var groupe in
                     go.GetComponentsInChildren<LODGroup>(true))
            {
                var lods = groupe.GetLODs();
                if (lods.Length > 0)
                    foreach (var r in lods[0].renderers)
                        if (r != null) lod0.Add(r);
            }
            bool init = false;
            var bounds = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer) &&
                    !(r is SkinnedMeshRenderer)) continue;
                if (lod0.Count > 0 && !lod0.Contains(r) &&
                    r.GetComponentInParent<LODGroup>() != null)
                    continue;
                if (!init) { bounds = r.bounds; init = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (!init)
                return new Bounds(go.transform.position, Vector3.one);
            return bounds;
        }

        // V3 : grosses structures de la scène (maisons du build
        // T4 incluses) jamais dynamiques. Audit scène PC :
        // 26 Rigidbody non-kinématiques (tonneaux/caisses de
        // physique voulue + instances prefab) ; seuls les gros
        // volumes / noms de bâtiment sont figés, les petits
        // props physiques gardent leur comportement.
        static bool EstBatiment(Transform t)
        {
            // V5 : ascendance complète. Une petite pièce de glace
            // ou un enfant mal nommé d'une maison ne doit pas
            // échapper au figement parce que son propre nom et
            // ses bounds sont petits.
            for (var x = t; x != null; x = x.parent)
            {
                string n = x.name.ToLowerInvariant();
                if (n.Contains("maison") || n.Contains("house") ||
                    n.Contains("auberge") || n.Contains("forge") ||
                    n.Contains("moulin") || n.Contains("taverne") ||
                    n.Contains("bâtiment") ||
                    n.Contains("batiment"))
                    return true;
            }
            return false;
        }

        static int FigerGrossesStructures()
        {
            int figes = 0;
            foreach (var rb in Object.FindObjectsByType<Rigidbody>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (rb.isKinematic) continue;
                if (SousDave(rb.transform)) continue;
                // Audit tour complet : ne figer que l'ascendance
                // bâtiment prouvée. La taille seule gelait un
                // boss/élite ou un prop de Dave (FreezeAll).
                if (!EstBatiment(rb.transform)) continue;
                rb.isKinematic = true;
                rb.useGravity = false;
                rb.constraints = RigidbodyConstraints.FreezeAll;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                EnregistrerInstance(rb);
                figes++;
            }
            return figes;
        }

        // Audit ancrage v3 : objets pilote volants / enfoncés /
        // penchés / dynamiques, rapport texte + log. À lancer
        // après Appliquer, avant Play.
        [MenuItem("Aubelia/Blueprint/Audit ancrage Z1 (volants)")]
        public static void AuditAncrage()
        {
            if (!OuvrirScenePilote()) return;
            _terrain = Object.FindFirstObjectByType<Terrain>();
            var racine = TrouverRacinePilote();
            var lignes = new System.Collections.Generic.List<string>();
            // V11 : supports possibles (plateforme vista) et
            // dédup des effets comptés deux fois (mesh+particules).
            var supports = new System.Collections.Generic.List<
                System.Collections.Generic.KeyValuePair<string, Bounds>>();
            if (racine != null)
                foreach (Transform g0 in racine.transform)
                    foreach (Transform t0 in g0)
                        supports.Add(new System.Collections.Generic
                            .KeyValuePair<string, Bounds>(
                                t0.name, BoundsDe(t0.gameObject)));
            var effetsComptes = new System.Collections.Generic
                .HashSet<int>();
            int effetsNonClasses = 0;
            int total = 0, volants = 0, enfonces = 0, penches = 0,
                dynamiques = 0, dalles = 0, empreintes = 0;
            if (racine != null)
                foreach (Transform groupe in racine.transform)
                    foreach (Transform t in groupe)
                    {
                        var go = t.gameObject;
                        var b = BoundsDe(go);
                        if (b.size == Vector3.one &&
                            go.GetComponentInChildren<Renderer>(true)
                                == null) continue;
                        total++;
                        // Vrai écart volant : bas des bounds vs
                        // point de terrain LE PLUS HAUT sous
                        // l'empreinte (contact possible). L'ancien
                        // écart au centre signalait de faux
                        // enfoncés sur pente et ratait les dalles.
                        float solHaut = Sol(b.center.x, b.center.z);
                        float solBasAudit = solHaut;
                        foreach (float cx in new[] { b.min.x, b.max.x })
                            foreach (float cz in new[] { b.min.z, b.max.z })
                            {
                                solHaut = Mathf.Max(solHaut, Sol(cx, cz));
                                solBasAudit = Mathf.Min(
                                    solBasAudit, Sol(cx, cz));
                            }
                        float ecart = b.min.y - solHaut;
                        bool dalle = go.name.Contains("_Block_Snow_Rock_") ||
                            go.name.Contains("_Square_Snow_Rock_") ||
                            go.name.Contains("_Tile_Snow_Rock_");
                        float empreinte = Mathf.Max(b.size.x, b.size.z);
                        // V11 : un groupe défilé n'est pas un objet,
                        // son empreinte (le passage entier) ne compte
                        // pas ; ses roches sont vérifiées plus bas.
                        bool groupeDefile =
                            go.name.StartsWith("Défilé rocheux");
                        bool tropLarge = empreinte > 6.5f &&
                            !go.name.Contains("Mountain_L") &&
                            !groupeDefile;
                        if (dalle) dalles++;
                        if (tropLarge) empreintes++;
                        float haut = Vector3.Dot(t.up, Vector3.up);
                        // Exemptions audit : arche retournée voulue,
                        // prefabs bakés X-90 (haut exactement 0 :
                        // pose correcte v3, le mesh est debout),
                        // plateforme/coffre vista soutenus.
                        bool exempte = go.name.Contains("Sharp_Snow_Rock_5") &&
                            Mathf.Abs(t.position.x - 70f) < 2f;
                        if (exempte || Mathf.Abs(haut) < 0.05f)
                            haut = 1f;
                        bool dyn = go.GetComponentInChildren<
                            Rigidbody>(true) != null;
                        // V11 : volant AVEC support (coffre vista sur
                        // sa plateforme Flat) n'est pas un volant.
                        bool soutenu = false;
                        if (ecart > 0.12f)
                            foreach (var sup in supports)
                            {
                                if (sup.Key == go.name) continue;
                                if (!sup.Key.Contains("Flat_Snow_Rock"))
                                    continue;
                                var sb2 = sup.Value;
                                if (b.center.x >= sb2.min.x &&
                                    b.center.x <= sb2.max.x &&
                                    b.center.z >= sb2.min.z &&
                                    b.center.z <= sb2.max.z &&
                                    sb2.max.y >= b.min.y - 0.7f &&
                                    sb2.min.y < b.min.y)
                                { soutenu = true; break; }
                            }
                        if (ecart > 0.12f && !soutenu) volants++;
                        if (b.max.y < solBasAudit + 0.05f) enfonces++;
                        if (haut < 0.85f) penches++;
                        if (dyn) dynamiques++;
                        if ((ecart > 0.12f && !soutenu) || dalle ||
                            tropLarge ||
                            b.max.y < solBasAudit + 0.05f ||
                            haut < 0.85f || dyn)
                            lignes.Add(go.name + " écartSol=" +
                                ecart.ToString("0.00") + "m haut=" +
                                haut.ToString("0.00") +
                                (dyn ? " DYNAMIQUE" : "") +
                                (dalle ? " DALLE-INTERDITE" : "") +
                                " empreinte=" +
                                empreinte.ToString("0.0") + "m" +
                                " pos=" + t.position);
                    }
            // V5 : contrôles des trois défauts signalés par Dave
            // le 2026-12-17 12 h 33. Attendu après Appliquer :
            // terre active 0, centres non-neige 0, effets bleus
            // interdits 0, bâtiments dynamiques 0. Le compteur
            // « exclus eau animée » prouve que murs/toits/chemins
            // T4_*_eau sont protégés du défilement de texture.
            int terreActive = 0, centresNonNeige = 0,
                effetsBleus = 0, batimentsDynamiques = 0,
                exclusEauAnimee = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                string nom = r.gameObject.name;
                bool visible = r.enabled &&
                    r.gameObject.activeInHierarchy;
                if (visible &&
                    (nom.StartsWith("Berge de glace") ||
                     nom.StartsWith("Fondu de place") ||
                     nom.Contains("(bord fondu)") ||
                     nom.Contains("(terre sombre")))
                {
                    terreActive++;
                    lignes.Add("TERRE-ACTIVE " + nom + " pos=" +
                        r.transform.position);
                }
                // V7 : plus aucun ruban mesh de chemin visible.
                // Le tracé vient de l'alphamap neige tassée, dont
                // les bords fondent ; le ruban opaque coupait net
                // sous les arches (captures Dave 13 h 09-13 h 10).
                if (visible &&
                    (nom.Contains("(chemin_terre)") ||
                     nom.StartsWith("Couronne terre battue")))
                {
                    centresNonNeige++;
                    lignes.Add("RUBAN-CHEMIN-VISIBLE " + nom +
                        " pos=" + r.transform.position);
                }
                if (visible &&
                    (nom.Contains("Crystal effect blue") ||
                     nom.Contains("Freeze circle") ||
                     nom.Contains("Snow AOE")) &&
                    effetsComptes.Add(r.gameObject.GetInstanceID()))
                {
                    effetsBleus++;
                    lignes.Add("EFFET-INTERDIT " + nom +
                        " pos=" + r.transform.position);
                }
                foreach (var mat in r.sharedMaterials)
                {
                    if (mat == null) continue;
                    string mn = mat.name.ToLowerInvariant();
                    if (mn.StartsWith("t4_mur_") ||
                        mn.StartsWith("t4_toit_") ||
                        mn.StartsWith("t4_chemin") ||
                        mn.StartsWith("blueprint_z1_chemin"))
                    {
                        exclusEauAnimee++;
                        break;
                    }
                }
            }
            foreach (var rb in Object.FindObjectsByType<Rigidbody>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!rb.isKinematic && EstBatiment(rb.transform))
                {
                    batimentsDynamiques++;
                    lignes.Add("BATIMENT-DYNAMIQUE " +
                        rb.gameObject.name + " pos=" +
                        rb.transform.position);
                }
            }
            // V6 : les effets particules échappaient au scan
            // MeshRenderer ; horizon sans colliders et lumières
            // locales sans ombres vérifiés aussi.
            // V11 liste blanche NOMMÉE des particules d'ambiance
            // légitimes en Z1 (aucun effet de sort en décor) :
            // vapeur T1, brasero, environnement vivant, fontaine,
            // motes/poudreuse des passages. Tout le reste actif
            // est compté EFFET-NON-CLASSE, jamais en silence.
            string[] effetsAutorises =
            {
                "RisingSteam", "PressurisedSteam", "Vapeur T1",
                "TinyFlames", "MediumFlames", "Brasero",
                "SmokeEffect", "GroundFog", "FireFlies",
                "DustMotesEffect", "Candles", "Vie ",
                "Fontaine", "Eclaboussure", "Poudreuse",
                "Motes", "Feu de camp", "feu_camp", "fumee_camp",
                "brume_sol", "pollen", "lucioles", "bougies",
            };
            foreach (var pr in Object.FindObjectsByType<ParticleSystemRenderer>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                string nom = pr.gameObject.name;
                if (!pr.enabled ||
                    !pr.gameObject.activeInHierarchy) continue;
                if (nom.Contains("Crystal effect") ||
                    nom.Contains("Freeze circle") ||
                    nom.Contains("Snow AOE"))
                {
                    // Pas de double compte mesh+particules.
                    if (effetsComptes.Add(
                            pr.gameObject.GetInstanceID()))
                    {
                        effetsBleus++;
                        lignes.Add("EFFET-PARTICULES-INTERDIT " +
                            nom + " pos=" + pr.transform.position);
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
            int horizonColliders = 0, lumieresOmbre = 0,
                horizonNonMountain = 0;
            if (racine != null)
                foreach (var c in racine.GetComponentsInChildren<Collider>(true))
                {
                    if (!c.enabled) continue;
                    // V11 : horizon = Mountain_L seulement. Les
                    // Stonehenge/tour/Flat du groupe Horizon sont
                    // comptés à part (leurs colliders sont
                    // désactivés à l'application, attendu 0).
                    bool mountain = false, groupeHorizon = false;
                    for (var x = c.transform; x != null; x = x.parent)
                    {
                        if (x.name.Contains("Mountain_L"))
                            mountain = true;
                        if (x.name.StartsWith("Horizon"))
                            groupeHorizon = true;
                    }
                    if (mountain)
                    {
                        horizonColliders++;
                        lignes.Add("HORIZON-COLLIDER " +
                            c.gameObject.name);
                    }
                    else if (groupeHorizon)
                    {
                        horizonNonMountain++;
                        lignes.Add("HORIZON-NONMOUNTAIN-COLLIDER " +
                            c.gameObject.name +
                            " (attendu 0 après Appliquer v11)");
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
                        l.gameObject.name +
                        (l.gameObject.activeInHierarchy
                            ? "" : " (inactive)"));
                }
            // V7 : récoltes visibles 3/3 et parvis meublés.
            int recoltesVisibles = 0, propsParvis = 0;
            if (racine != null)
                foreach (var t in racine.GetComponentsInChildren<
                             Transform>(true))
                {
                    if (t.name.StartsWith("Gisement minerai visible") ||
                        t.name.StartsWith("Rack cuir visible") ||
                        t.name.StartsWith("Cristal visible"))
                        recoltesVisibles++;
                    if (t.parent != null &&
                        t.parent.name.StartsWith("Parvis portails"))
                        propsParvis++;
                }
            if (recoltesVisibles < 3)
                lignes.Add("RECOLTE-INVISIBLE " + recoltesVisibles +
                    "/3 visuel(s) de récolte présent(s)");
            // V8 : defiles rocheux 4/4, anciens piliers/linteaux
            // coupes, affichage carte complete mesure.
            int defiles = 0, rochesDefile = 0,
                defileBlocsPlats = 0,
                anciensPortailsActifs = 0, lodGroupes = 0,
                lodCullTropTot = 0;
            float seuilCullMax = 0f;
            if (racine != null)
                foreach (var t in racine.GetComponentsInChildren<
                             Transform>(true))
                {
                    if (t.name.StartsWith("Défilé rocheux — "))
                    {
                        defiles++;
                        // V11 : le groupe seul ne prouve rien —
                        // ses roches doivent être présentes
                        // (22 attendues : 16 parois/épaules +
                        // 4 masses externes + 2 épaules sortie).
                        int rochesIci = 0;
                        foreach (var enfant in t
                                     .GetComponentsInChildren<
                                         Transform>(true))
                            if (enfant.name.StartsWith(
                                    "Roche défilé "))
                                rochesIci++;
                        if (rochesIci < 18)
                            lignes.Add("DEFILE-ROCHES-MANQUANTES " +
                                t.name + " : " + rochesIci +
                                "/22 roche(s) présente(s)");
                    }
                    if (t.name.StartsWith("Roche défilé "))
                    {
                        rochesDefile++;
                        // V9 (capture Lac Miroir) : aucune dalle
                        // Flat, aucun panneau Stonehenge, aucun
                        // cliff Kenney comme paroi de défilé.
                        if (t.name.Contains("_Flat_") ||
                            t.name.Contains("Stonehenge") ||
                            t.name.Contains("cliff_"))
                            defileBlocsPlats++;
                    }
                }
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (t.gameObject.activeInHierarchy &&
                    t.name.StartsWith("Portail portail_") &&
                    t.name.Contains("(piliers pierre + linteau)"))
                    anciensPortailsActifs++;
            int lodDave = 0;
            foreach (var groupe in Object.FindObjectsByType<LODGroup>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                var lods = groupe.GetLODs();
                if (lods.Length == 0) continue;
                // V11 : aligné sur Appliquer — Dave* intact, donc
                // hors compteur cull (sinon faux positifs).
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
                        " seuil=" +
                        (seuil * 100f).ToString("0.00") + " %");
                }
            }
            int triggersDefile = 0;
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (a.ZoneId != "elem_hiver" ||
                    a.Type != TypeAncrage.Portail) continue;
                var col = a.GetComponent<BoxCollider>();
                var transition =
                    a.GetComponent<TransitionZoneT4>();
                if (a.gameObject.activeInHierarchy && col != null &&
                    col.enabled && col.isTrigger &&
                    col.size.x >= 7f && col.size.z >= 6f &&
                    transition != null && transition.enabled &&
                    transition.zoneCible == a.ZoneCible)
                    triggersDefile++;
                else
                    lignes.Add("TRIGGER-DEFILE-ABSENT " + a.Nom +
                        " -> " + a.ZoneCible);
            }
            if (defiles < 4)
                lignes.Add("DEFILE-ROCHEUX-MANQUANT " + defiles +
                    "/4 défilé(s) de portail présent(s)");
            if (defileBlocsPlats > 0)
                lignes.Add("DEFILE-BLOCS-PLATS " +
                    defileBlocsPlats +
                    " paroi(s) Flat/Stonehenge/cliff dans les " +
                    "défilés (attendu 0, pics Sharp seulement)");
            if (anciensPortailsActifs > 0)
                lignes.Add("ANCIEN-PORTAIL-ACTIF " +
                    anciensPortailsActifs +
                    " groupe(s) piliers/linteau encore visible(s)");
            if (lodCullTropTot > 0)
                lignes.Add("LOD-CULL-TROP-TOT-TOTAL " +
                    lodCullTropTot +
                    " groupe(s) culled au-dessus de 0,4 % écran " +
                    "(détail ci-dessus, Dave* exclu : " + lodDave +
                    " groupe(s))");
            if (triggersDefile > 4)
                lignes.Add("TRIGGERS-DEFILE-EN-TROP " +
                    triggersDefile +
                    "/4 trigger(s) armé(s) : doublon d'ancrage " +
                    "portail à vérifier");
            if (effetsNonClasses > 0)
                lignes.Add("EFFETS-NON-CLASSES-TOTAL " +
                    effetsNonClasses +
                    " ParticleSystemRenderer actif(s) hors liste " +
                    "blanche nommée (attendu 0, sinon les nommer)");
            string affichageAudit = _terrain == null
                ? "terrain absent"
                : "terrain détails " +
                  _terrain.detailObjectDistance.ToString("0") +
                  " m, arbres billboard " +
                  _terrain.treeBillboardDistance.ToString("0") +
                  " m";
            foreach (var cam in Object.FindObjectsByType<Camera>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (cam.useOcclusionCulling ||
                    cam.farClipPlane < 450f)
                    lignes.Add("CAMERA-AFFICHAGE " + cam.name +
                        " far=" + cam.farClipPlane.ToString("0") +
                        " occlusion=" + cam.useOcclusionCulling);
            string rapport = "[Blueprint Z1 audit ancrage] " +
                total + " objet(s) pilote, " + volants +
                " volant(s) (>0,12 m), " + enfonces +
                " enfoncé(s), " + dalles +
                " dalle(s) interdite(s), " + empreintes +
                " empreinte(s) >6,5 m, " + penches +
                " penché(s), " + dynamiques + " dynamique(s). " +
                "V11 : " + effetsNonClasses +
                " effet(s) non classé(s) hors liste blanche, " +
                horizonNonMountain +
                " collider(s) horizon non-Mountain actif(s) " +
                "(attendu 0). V5 : " + terreActive +
                " anneau(x)/bord(s) terre actif(s), " +
                centresNonNeige +
                " ruban(s) chemin visible(s) (attendu 0), " +
                effetsBleus + " effet(s) bleu(s) interdit(s), " +
                batimentsDynamiques +
                " bâtiment(s) dynamique(s), " +
                exclusEauAnimee +
                " pièce(s) mur/toit/chemin exclue(s) de " +
                "l'eau animée. V6 : " + horizonColliders +
                " collider(s) horizon, " + lumieresOmbre +
                " lumière(s) locale(s) avec ombres. V7 : " +
                recoltesVisibles +
                "/3 visuel(s) de récolte (minerai/cuir/cristal), " +
                propsParvis + " prop(s) de parvis de portails. " +
                "V8 : " + defiles +
                "/4 défilé(s) rocheux de portail, " +
                rochesDefile + " roche(s) de défilé, " +
                defileBlocsPlats +
                " bloc(s) plat(s) de défilé (attendu 0), " +
                anciensPortailsActifs +
                " ancien(s) portail(s) piliers/linteau actif(s) " +
                "(attendu 0), " + triggersDefile +
                "/4 trigger(s) invisible(s) de défilé armé(s), " +
                lodGroupes +
                " LODGroup, seuil cull max " +
                (seuilCullMax * 100f).ToString("0.00") +
                " % écran, " + lodCullTropTot +
                " cull trop tôt, " + affichageAudit + "." +
                (lignes.Count > 0
                    ? "\n" + string.Join("\n", lignes) : "");
            Debug.Log(rapport);
            string dossier = "Assets/Aubelia/Blueprint/Rapports";
            if (!AssetDatabase.IsValidFolder(dossier))
                AssetDatabase.CreateFolder(
                    "Assets/Aubelia/Blueprint", "Rapports");
            System.IO.File.WriteAllText(dossier +
                "/audit-ancrage-z1.txt", rapport);
            AssetDatabase.Refresh();
        }

        static void BornerVfx(GameObject go, int maxParticules)
        {
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                if (main.maxParticles > maxParticules)
                    main.maxParticles = maxParticules;
                // Débit borné aussi : maxParticles seul laissait
                // un émetteur saturer en continu.
                var emission = ps.emission;
                float dureeVie = main.startLifetime.constantMax;
                if (dureeVie > 0.01f &&
                    emission.rateOverTime.constantMax >
                    maxParticules / dureeVie)
                {
                    var debit = emission.rateOverTime;
                    debit.constantMax = maxParticules / dureeVie;
                    debit.constantMin = Mathf.Min(
                        debit.constantMin, debit.constantMax);
                    emission.rateOverTime = debit;
                }
                var rendu = ps.GetComponent<ParticleSystemRenderer>();
                if (rendu != null)
                    rendu.shadowCastingMode = ShadowCastingMode.Off;
                EnregistrerInstance(ps);
                if (rendu != null) EnregistrerInstance(rendu);
            }
        }
    }
}
