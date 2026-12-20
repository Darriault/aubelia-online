// Aubelia Online — Blueprint lot D (2026-12-17) : T4LacMiroir,
// T4CrevasseGivre, T4CoeurElementaire, T4JardinsAurore,
// T4SanctuaireSept + Mines T3 (T3Mines1_10 ... T3Mines41_50).
// Même contrat que le pilote Z1 validé par Dave
// (verification-complete-v11-20261217) : assets existants
// seulement, aucun design par primitives, aucun flag
// element_env_*/exploration_*/boss_*/mines_* renommé, couche
// additive idempotente et réversible (une racine
// BlueprintLotD_<Scene> par scène), défilés rocheux à chemin
// continu sans rond, territoires une espèce par pack hors
// chemins/place, récoltes visibles, pop-in LOD retuné et
// enregistré, audit RTX 3050 <= 420 draws, ancrage par bounds,
// aucun effet de sort en décor. Tout est piloté par
// DonneesMondeT4 / DonneesMinesT3 (ancrages, chemins, place,
// portails, récoltes, étages) : aucune coordonnée de carte en
// dur ici, seuls thème (neige/lumière/mines), teintes et graine
// sont propres à chaque scène. Placements Dave* préservés par
// ascendance (SousDave) partout ; refus si un Dave* vit dans
// notre racine. Aucun backup .cs sous Assets. Aucun transfert,
// aucun contrôle PC : verdict en Play sur le PC de Dave.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T3;
using Aubelia.PortComplet.Monde.T4;

namespace Aubelia.Blueprint.Editor
{
    public static partial class BlueprintLotD
    {
        // Chemins d'assets prouvés par le pilote Z1 v11 (mêmes
        // prefabs existants sur le PC, aucun nouvel asset créé).
        const string Rocks =
            "Assets/Aubelia/StorePacks/PrefabsAubelia/rocks/";
        const string Village =
            "Assets/Aubelia/StorePacks/PrefabsAubelia/village/";
        const string Repli =
            "Assets/Aubelia/StorePacks/PrefabsAubelia/village-repli/";
        const string Fantasy =
            "Assets/Aubelia/AssetsExternesGratuits/" +
            "CC0VillageMontagnes/Prefabs/";

        enum ThemeLotD { Neige, Lumiere, Mines }

        // Une scène du lot : id DonneesMondeT4 (T4) ou index de
        // tranche (Mines). Scène/zone/ancrages viennent des
        // données, jamais d'ici.
        sealed class SceneLotD
        {
            public string Id;          // lac_miroir... ("" = Mines)
            public int Tranche = -1;   // 0..4 Mines, -1 = T4
            public ThemeLotD Theme;
            public int Graine;
            public Color TeinteHorizon;
            public bool EstMines { get { return Tranche >= 0; } }
            public string Scene
            {
                get
                {
                    if (EstMines)
                        return DonneesMinesT3.NomScenePourEtage(
                            DonneesMinesT3.Tranches[Tranche].Debut);
                    var z = DonneesMondeT4.ParId(Id);
                    return z != null ? z.Scene : Id;
                }
            }
            public string CheminScene
            {
                get
                {
                    return EstMines
                        ? DonneesMinesT3.ScenesTranches[Tranche]
                        : DonneesMondeT4.DossierScenes + Scene +
                          ".unity";
                }
            }
            public string Racine
            { get { return "BlueprintLotD_" + Scene; } }
        }

        static readonly SceneLotD[] Scenes =
        {
            new SceneLotD { Id = "lac_miroir",
                Theme = ThemeLotD.Neige, Graine = 4101,
                TeinteHorizon = new Color(0.82f, 0.88f, 0.98f) },
            new SceneLotD { Id = "crevasse_givre",
                Theme = ThemeLotD.Neige, Graine = 4102,
                TeinteHorizon = new Color(0.78f, 0.85f, 0.97f) },
            new SceneLotD { Id = "coeur",
                Theme = ThemeLotD.Lumiere, Graine = 4201,
                TeinteHorizon = new Color(0.78f, 0.72f, 0.88f) },
            new SceneLotD { Id = "jardins_aurore",
                Theme = ThemeLotD.Lumiere, Graine = 4202,
                TeinteHorizon = new Color(0.82f, 0.76f, 0.90f) },
            new SceneLotD { Id = "sanctuaire_sept",
                Theme = ThemeLotD.Lumiere, Graine = 4203,
                TeinteHorizon = new Color(0.74f, 0.70f, 0.86f) },
            new SceneLotD { Tranche = 0, Theme = ThemeLotD.Mines,
                Graine = 4301 },
            new SceneLotD { Tranche = 1, Theme = ThemeLotD.Mines,
                Graine = 4302 },
            new SceneLotD { Tranche = 2, Theme = ThemeLotD.Mines,
                Graine = 4303 },
            new SceneLotD { Tranche = 3, Theme = ThemeLotD.Mines,
                Graine = 4304 },
            new SceneLotD { Tranche = 4, Theme = ThemeLotD.Mines,
                Graine = 4305 },
        };

        static SceneLotD _scene;
        static ZoneElementaireMondeT4 _zone;   // null en Mines
        static Terrain _terrain;               // null en Mines
        static int _poses, _manquants;
        static readonly List<string> _absents = new List<string>();
        // Packs après correction territoires : les exclusions de
        // décor suivent la position réelle, pas la donnée brute.
        static readonly Dictionary<string, Vector2> _packsReels =
            new Dictionary<string, Vector2>();

        // ------------------------------------------------ menus
        [MenuItem("Aubelia/Blueprint/Lot D/T4LacMiroir (appliquer)")]
        public static void AppliquerLac() { Appliquer(Scenes[0]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T4CrevasseGivre (appliquer)")]
        public static void AppliquerCrevasse() { Appliquer(Scenes[1]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T4CoeurElementaire (appliquer)")]
        public static void AppliquerCoeur() { Appliquer(Scenes[2]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T4JardinsAurore (appliquer)")]
        public static void AppliquerJardins() { Appliquer(Scenes[3]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T4SanctuaireSept (appliquer)")]
        public static void AppliquerSanctuaire() { Appliquer(Scenes[4]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T3Mines1_10 (appliquer)")]
        public static void AppliquerMines1() { Appliquer(Scenes[5]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T3Mines11_20 (appliquer)")]
        public static void AppliquerMines11() { Appliquer(Scenes[6]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T3Mines21_30 (appliquer)")]
        public static void AppliquerMines21() { Appliquer(Scenes[7]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T3Mines31_40 (appliquer)")]
        public static void AppliquerMines31() { Appliquer(Scenes[8]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T3Mines41_50 (appliquer)")]
        public static void AppliquerMines41() { Appliquer(Scenes[9]); }

        [MenuItem("Aubelia/Blueprint/Lot D/T4LacMiroir (retirer)")]
        public static void RetirerLac() { Retirer(Scenes[0]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T4CrevasseGivre (retirer)")]
        public static void RetirerCrevasse() { Retirer(Scenes[1]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T4CoeurElementaire (retirer)")]
        public static void RetirerCoeur() { Retirer(Scenes[2]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T4JardinsAurore (retirer)")]
        public static void RetirerJardins() { Retirer(Scenes[3]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T4SanctuaireSept (retirer)")]
        public static void RetirerSanctuaire() { Retirer(Scenes[4]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T3Mines1_10 (retirer)")]
        public static void RetirerMines1() { Retirer(Scenes[5]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T3Mines11_20 (retirer)")]
        public static void RetirerMines11() { Retirer(Scenes[6]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T3Mines21_30 (retirer)")]
        public static void RetirerMines21() { Retirer(Scenes[7]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T3Mines31_40 (retirer)")]
        public static void RetirerMines31() { Retirer(Scenes[8]); }
        [MenuItem("Aubelia/Blueprint/Lot D/T3Mines41_50 (retirer)")]
        public static void RetirerMines41() { Retirer(Scenes[9]); }

        [MenuItem("Aubelia/Blueprint/Lot D/Audit ancrage T4LacMiroir")]
        public static void AuditLac() { AuditAncrage(Scenes[0]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit ancrage T4CrevasseGivre")]
        public static void AuditCrevasse() { AuditAncrage(Scenes[1]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit ancrage T4CoeurElementaire")]
        public static void AuditCoeur() { AuditAncrage(Scenes[2]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit ancrage T4JardinsAurore")]
        public static void AuditJardins() { AuditAncrage(Scenes[3]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit ancrage T4SanctuaireSept")]
        public static void AuditSanctuaire() { AuditAncrage(Scenes[4]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit ancrage T3Mines1_10")]
        public static void AuditMines1() { AuditAncrage(Scenes[5]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit ancrage T3Mines11_20")]
        public static void AuditMines11() { AuditAncrage(Scenes[6]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit ancrage T3Mines21_30")]
        public static void AuditMines21() { AuditAncrage(Scenes[7]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit ancrage T3Mines31_40")]
        public static void AuditMines31() { AuditAncrage(Scenes[8]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit ancrage T3Mines41_50")]
        public static void AuditMines41() { AuditAncrage(Scenes[9]); }

        [MenuItem("Aubelia/Blueprint/Lot D/Audit RTX 3050 T4LacMiroir")]
        public static void RtxLac() { AuditRtx(Scenes[0]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit RTX 3050 T4CrevasseGivre")]
        public static void RtxCrevasse() { AuditRtx(Scenes[1]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit RTX 3050 T4CoeurElementaire")]
        public static void RtxCoeur() { AuditRtx(Scenes[2]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit RTX 3050 T4JardinsAurore")]
        public static void RtxJardins() { AuditRtx(Scenes[3]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit RTX 3050 T4SanctuaireSept")]
        public static void RtxSanctuaire() { AuditRtx(Scenes[4]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit RTX 3050 T3Mines1_10")]
        public static void RtxMines1() { AuditRtx(Scenes[5]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit RTX 3050 T3Mines11_20")]
        public static void RtxMines11() { AuditRtx(Scenes[6]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit RTX 3050 T3Mines21_30")]
        public static void RtxMines21() { AuditRtx(Scenes[7]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit RTX 3050 T3Mines31_40")]
        public static void RtxMines31() { AuditRtx(Scenes[8]); }
        [MenuItem("Aubelia/Blueprint/Lot D/Audit RTX 3050 T3Mines41_50")]
        public static void RtxMines41() { AuditRtx(Scenes[9]); }

        // ------------------------------------------------ appliquer
        static void Appliquer(SceneLotD scene)
        {
            _scene = scene;
            _zone = scene.EstMines
                ? null : DonneesMondeT4.ParId(scene.Id);
            if (!scene.EstMines && _zone == null)
            {
                Debug.LogError("[Blueprint Lot D] Zone introuvable " +
                    "dans DonneesMondeT4 : " + scene.Id);
                return;
            }
            if (!OuvrirScene(scene)) return;
            var anciennes = RacinesLotD(scene);
            foreach (var ancienne in anciennes)
                foreach (var t in ancienne
                             .GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Dave"))
                    {
                        EditorUtility.DisplayDialog(
                            "Blueprint lot D — " + scene.Scene,
                            "Une racine lot D contient un objet Dave* (" +
                            t.name + ") : rien n'a été modifié.",
                            "Compris");
                        return;
                    }
            foreach (var ancienne in anciennes)
                Object.DestroyImmediate(ancienne);
            if (anciennes.Count > 1)
                Debug.Log("[Blueprint Lot D] " + scene.Scene + " : " +
                    anciennes.Count + " racines lot D trouvées " +
                    "(doublons inclus), remplacées par une seule.");

            _terrain = scene.EstMines
                ? null : Object.FindFirstObjectByType<Terrain>();
            _poses = 0; _manquants = 0; _absents.Clear();
            _teintes.Clear();
            _packsReels.Clear();

            int effetsRetires = DesactiverEffetsSortDecor();
            int anciensPortails = DesactiverAnciensPortails();
            int dalles = scene.EstMines
                ? 0 : DesactiverDallesInterdites();
            int packsDeplaces = scene.EstMines
                ? 0 : CorrigerTerritoires();
            var racine = new GameObject(scene.Racine);

            string bilanChemins = "sans terrain (Mines)";
            int triggers;
            if (scene.EstMines)
            {
                DefilesGaleriesMines(racine.transform);
                RecoltesVisiblesMines(racine.transform);
                ParvisAscenseursMines(racine.transform);
                triggers = VerifierTriggersMines();
            }
            else
            {
                bilanChemins = CheminsAlphamapEtRubans();
                HorizonLotD(racine.transform);
                DensiteBorduresLotD(racine.transform);
                CoursVillageLotD(racine.transform);
                MicroScenesLotD(racine.transform);
                RecoltesVisuellesLotD(racine.transform);
                ParvisPortailsLotD(racine.transform);
                PassagesRocheuxLotD(racine.transform);
                triggers = ArmerTriggersDefilesT4();
            }

            PerfSceneLotD();
            int figes = FigerGrossesStructuresLotD();

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            Debug.Log("[Blueprint Lot D] " + scene.Scene +
                (_zone != null ? " (" + _zone.Nom + ")" : "") +
                " appliqué : " + _poses +
                " prefab(s) existant(s) posé(s), " +
                anciensPortails + " ancien(s) portail(s) " +
                "piliers/linteau désactivé(s) au profit des " +
                "défilés rocheux, " + effetsRetires +
                " effet(s) de sort en décor désactivé(s), " +
                dalles + " dalle(s) Block/Square/Tile " +
                "désactivée(s), " + packsDeplaces +
                " pack(s) déplacé(s) hors chemin/place " +
                "(territoires une espèce, détail ci-dessus), " +
                triggers + " trigger(s) de défilé armé(s)/" +
                "vérifié(s), " + figes +
                " grosse(s) structure(s) figée(s), chemins : " +
                bilanChemins + ", " + _manquants + " absent(s)" +
                (_absents.Count > 0
                    ? " (" + string.Join(", ", _absents) + ")" : "") +
                ". Sauvegarde la scène (Ctrl+S), puis lance " +
                "Aubelia > Blueprint > Lot D > Audit ancrage " +
                scene.Scene + " et Audit RTX 3050 " + scene.Scene +
                ". RAPPEL runtime : le rond au sol n'est supprimé " +
                "que pour T4ValDeGivre dans " +
                "CielPortailsForteresseAubelia — étendre sa " +
                "condition passage rocheux aux 10 scènes du lot D " +
                "(T4 + Mines, ascenseurs inclus) avant Play, " +
                "sinon le rond + l'arche reviennent dans les " +
                "défilés (hors périmètre lot D, fichier runtime).");
        }

        static void Retirer(SceneLotD scene)
        {
            _scene = scene;
            _zone = scene.EstMines
                ? null : DonneesMondeT4.ParId(scene.Id);
            if (!OuvrirScene(scene)) return;
            var racines = RacinesLotD(scene);
            if (racines.Count == 0)
            {
                Debug.Log("[Blueprint Lot D] " + scene.Scene +
                    " : aucune couche lot D à retirer.");
                return;
            }
            foreach (var racine in racines)
                foreach (var t in racine
                             .GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Dave"))
                    {
                        EditorUtility.DisplayDialog(
                            "Blueprint lot D — " + scene.Scene,
                            "Une racine lot D contient un objet Dave* (" +
                            t.name + ") : rien n'a été retiré.",
                            "Compris");
                        return;
                    }
            foreach (var racine in racines)
                Object.DestroyImmediate(racine);
            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            Debug.Log("[Blueprint Lot D] " + scene.Scene + " : " +
                racines.Count + " racine(s) lot D retirée(s). PAS " +
                "entièrement réversible : persistent hors racine " +
                "l'alphamap des chemins (T4), les désactivations " +
                "(anciens portails piliers/linteau, effets de " +
                "sort en décor, dalles, rubans de chemin), les " +
                "packs déplacés hors chemin/place, les triggers " +
                "de défilé armés, les ombres coupées (lumières " +
                "locales, horizon, petits props), les seuils LOD " +
                "abaissés, les distances terrain, les caméras " +
                "far 450 m sans occlusion et les grosses " +
                "structures figées. Réactiver/régler à la main " +
                "dans la hiérarchie si besoin ; sauvegarde Dave " +
                "jamais touchée.");
        }

        static List<GameObject> RacinesLotD(SceneLotD scene)
        {
            var liste = new List<GameObject>();
            foreach (var go in EditorSceneManager.GetActiveScene()
                         .GetRootGameObjects())
                if (go.name == scene.Racine) liste.Add(go);
            return liste;
        }

        static GameObject TrouverRacineLotD(SceneLotD scene)
        {
            var racines = RacinesLotD(scene);
            foreach (var r in racines)
                if (r.activeInHierarchy) return r;
            return racines.Count > 0 ? racines[0] : null;
        }

        static bool OuvrirScene(SceneLotD scene)
        {
            var active = EditorSceneManager.GetActiveScene();
            if (active.path == scene.CheminScene) return true;
            if (!EditorSceneManager
                    .SaveCurrentModifiedScenesIfUserWantsTo())
                return false;
            if (AssetDatabase.LoadAssetAtPath<Object>(
                    scene.CheminScene) == null)
            {
                Debug.LogError("[Blueprint Lot D] Scène absente " +
                    "sur ce poste : " + scene.CheminScene +
                    " (la construire d'abord par son builder, " +
                    "rien n'a été modifié).");
                return false;
            }
            EditorSceneManager.OpenScene(scene.CheminScene);
            return true;
        }

        // Dave* préservé par ASCENDANCE (leçon v11).
        static bool SousDave(Transform t)
        {
            for (var x = t; x != null; x = x.parent)
                if (x.name.StartsWith("Dave")) return true;
            return false;
        }

        // Modification scriptée d'une instance prefab existante =
        // override enregistré, sinon revert silencieux (v11).
        static void EnregistrerInstance(Object o)
        {
            if (o == null) return;
            if (PrefabUtility.IsPartOfPrefabInstance(o))
                PrefabUtility
                    .RecordPrefabInstancePropertyModifications(o);
            EditorUtility.SetDirty(o);
        }

        static void EnregistrerModifications(GameObject go)
        {
            if (go == null) return;
            EnregistrerInstance(go);
            foreach (var c in go.GetComponentsInChildren<Component>(true))
                if (c != null) EnregistrerInstance(c);
        }

        // Ancrages de scène de la carte courante, par nom.
        static Dictionary<string, PointAncrageMonde> AncragesScene()
        {
            var d = new Dictionary<string, PointAncrageMonde>();
            string zoneId = _scene.EstMines ? "mines" : _zone.ZoneId;
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (a.ZoneId == zoneId && !d.ContainsKey(a.Nom))
                    d[a.Nom] = a;
            return d;
        }

        // ------------------------------------------------ territoires
        // Une espèce par pack (note DonneesMondeT4, lue par
        // DirecteurCombatT4.IndexEspecePack : jamais mélangée),
        // packs espacés, chemins et place dégagés : un pack à
        // moins de 7 m d'un chemin ou dans la place est déplacé
        // vers le premier territoire libre (anneaux
        // déterministes), logué un par un. Le boss n'est jamais
        // déplacé : le chemin mène à son arène dégagée. Ancrage
        // de scène seulement, comme Z1 ; aucun flag touché.
        // Mines : salles séparées >= 18 m déjà validées par le
        // builder T3, une famille par pack (FamillePack) : rien
        // à déplacer, l'audit le recompte.
        static int CorrigerTerritoires()
        {
            var ancragesScene = AncragesScene();
            foreach (var a in _zone.Ancrages)
            {
                if (a.Type != TypeAncrage.Monstre &&
                    a.Type != TypeAncrage.Boss) continue;
                PointAncrageMonde sceneA;
                Vector2 pos = ancragesScene.TryGetValue(
                        a.Nom, out sceneA)
                    ? new Vector2(sceneA.transform.position.x,
                                  sceneA.transform.position.z)
                    : new Vector2(a.Position.x, a.Position.z);
                _packsReels[a.Nom] = pos;
            }

            int deplaces = 0;
            foreach (var a in _zone.Ancrages)
            {
                if (a.Type != TypeAncrage.Monstre) continue;
                PointAncrageMonde sceneA;
                if (!ancragesScene.TryGetValue(a.Nom, out sceneA))
                {
                    Debug.LogWarning("[Blueprint Lot D] " +
                        _scene.Scene + " : ancrage pack absent de " +
                        "la scène : " + a.Nom + " (territoire non " +
                        "vérifié, décor exclu à la position donnée).");
                    continue;
                }
                if (SousDave(sceneA.transform)) continue;
                Vector2 pos = _packsReels[a.Nom];
                if (DistanceChemins(pos) >= 7f &&
                    !DansPlace(pos, 2f)) continue;
                Vector2 cible;
                if (!ChercherTerritoire(a.Nom, pos, out cible))
                {
                    Debug.LogWarning("[Blueprint Lot D] " +
                        _scene.Scene + " : aucun territoire libre " +
                        "trouvé pour " + a.Nom + " (" +
                        Espece(a.Note) + ") à " + pos +
                        " (chemin " +
                        DistanceChemins(pos).ToString("0.0") +
                        " m) — pack laissé en place, nommé ici.");
                    continue;
                }
                sceneA.transform.position = new Vector3(
                    cible.x, Sol(cible.x, cible.y), cible.y);
                EnregistrerModifications(sceneA.gameObject);
                _packsReels[a.Nom] = cible;
                deplaces++;
                Debug.Log("[Blueprint Lot D] " + _scene.Scene +
                    " : territoire " + a.Nom + " (" +
                    Espece(a.Note) + ") déplacé " + pos + " -> " +
                    cible + " (chemin " +
                    DistanceChemins(cible).ToString("0.0") +
                    " m, hors place, pack le plus proche >= 14 m).");
            }
            return deplaces;
        }

        static bool ChercherTerritoire(string nom, Vector2 depart,
            out Vector2 cible)
        {
            cible = depart;
            float meilleur = float.MaxValue;
            bool trouve = false;
            for (float r = 8f; r <= 30f; r += 3.5f)
                for (int k = 0; k < 20; k++)
                {
                    float ang = k * Mathf.PI * 2f / 20f +
                                _scene.Graine * 0.01f;
                    var p = depart + new Vector2(
                        Mathf.Cos(ang), Mathf.Sin(ang)) * r;
                    if (Mathf.Abs(p.x) > _zone.Largeur / 2f - 8f ||
                        Mathf.Abs(p.y) > _zone.Profondeur / 2f - 8f)
                        continue;
                    if (DistanceChemins(p) < 8f) continue;
                    if (DansPlace(p, 3f)) continue;
                    bool ok = true;
                    foreach (var kv in _packsReels)
                    {
                        if (kv.Key == nom) continue;
                        if (Vector2.Distance(p, kv.Value) < 14f)
                        { ok = false; break; }
                    }
                    if (!ok) continue;
                    foreach (var a in _zone.Ancrages)
                        if (a.Type == TypeAncrage.Portail &&
                            Vector2.Distance(p, new Vector2(
                                a.Position.x, a.Position.z)) < 13f)
                        { ok = false; break; }
                    if (!ok) continue;
                    float score = Vector2.Distance(depart, p);
                    if (score < meilleur)
                    { meilleur = score; cible = p; trouve = true; }
                }
            return trouve;
        }

        // Famille entre parenthèses dans la note (même lecture
        // que DirecteurCombatT4 : une espèce par pack).
        static string Espece(string note)
        {
            if (string.IsNullOrEmpty(note)) return "?";
            int debut = note.IndexOf('(');
            int fin = debut >= 0 ? note.IndexOf(')', debut) : -1;
            return fin > debut + 1
                ? note.Substring(debut + 1, fin - debut - 1).Trim()
                : note;
        }

        // ------------------------------------------------ seuils
        // Anciens portails piliers/linteau (T4 : "Portail
        // portail_X (piliers pierre + linteau)" ; Mines :
        // "portail_X (piliers pierre + linteau haut +
        // lanternes)") désactivés au profit des défilés
        // rocheux. Échelles/portes pleines/cages Mines intactes.
        static int DesactiverAnciensPortails()
        {
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!t.gameObject.activeSelf) continue;
                if (SousDave(t)) continue;
                if (!t.name.Contains("(piliers pierre + linteau"))
                    continue;
                t.gameObject.SetActive(false);
                EnregistrerInstance(t.gameObject);
                n++;
            }
            return n;
        }

        // Dalles modulaires Block/Square/Tile (leçon Z1 v4) :
        // jamais des rochers, désactivées réversiblement.
        static int DesactiverDallesInterdites()
        {
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!t.gameObject.activeSelf) continue;
                if (SousDave(t)) continue;
                if (!t.name.Contains("_Block_Snow_Rock_") &&
                    !t.name.Contains("_Square_Snow_Rock_") &&
                    !t.name.Contains("_Tile_Snow_Rock_") &&
                    !t.name.Contains("_Block_Rock_") &&
                    !t.name.Contains("_Square_Rock_") &&
                    !t.name.Contains("_Tile_Rock_")) continue;
                t.gameObject.SetActive(false);
                EnregistrerInstance(t.gameObject);
                n++;
            }
            return n;
        }

        // Défilés T4 : le rond visuel disparaît, pas le
        // téléporteur. Trigger invisible large dans l'axe du
        // chemin sur chaque ancrage portail, destination/spawn/
        // gate repris de l'ancrage, jamais renommés.
        static int ArmerTriggersDefilesT4()
        {
            int n = 0;
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (a.ZoneId != _zone.ZoneId ||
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

        // Mines : transitions/échelles/ascenseurs existants
        // vérifiés contre DonneesMinesT3, gates inchangées
        // (boss:mines_X, enigme:leviers_eX, palier:mines).
        // Un composant absent est reposé depuis la donnée
        // (chargerSceneAutomatiquement laissé faux, comme le
        // builder : l'intégration T3 l'active), logué.
        static int VerifierTriggersMines()
        {
            int n = 0;
            var ancragesScene = AncragesScene();
            foreach (var etage in DonneesMinesT3.GenererTranche(
                         _scene.Tranche))
                foreach (var a in etage.Ancrages)
                {
                    if (a.Type != TypeAncrage.Portail) continue;
                    PointAncrageMonde sceneA;
                    if (!ancragesScene.TryGetValue(a.Nom, out sceneA))
                    {
                        Debug.LogWarning("[Blueprint Lot D] " +
                            _scene.Scene + " : ancrage portail " +
                            "absent de la scène : " + a.Nom +
                            " (défilé posé à la position donnée, " +
                            "trigger non vérifié).");
                        continue;
                    }
                    if (SousDave(sceneA.transform)) continue;
                    sceneA.gameObject.SetActive(true);
                    sceneA.enabled = true;
                    var col = sceneA.GetComponent<BoxCollider>();
                    if (col == null)
                    {
                        col = sceneA.gameObject
                            .AddComponent<BoxCollider>();
                        col.size = new Vector3(6f, 3.5f, 2.5f);
                        col.center = Vector3.up * 1.75f;
                    }
                    col.enabled = true;
                    col.isTrigger = true;
                    var transition =
                        sceneA.GetComponent<TransitionEtageT3>();
                    if (transition == null)
                    {
                        transition = sceneA.gameObject
                            .AddComponent<TransitionEtageT3>();
                        transition.etageSource = a.Etage;
                        transition.etageCible = a.EtageCible;
                        transition.zoneCible = a.ZoneCible;
                        transition.spawnCible = a.SpawnCible;
                        transition.gate = a.Gate ?? "";
                        Debug.LogWarning("[Blueprint Lot D] " +
                            _scene.Scene + " : TransitionEtageT3 " +
                            "absente reposée sur " + a.Nom +
                            " (gate « " + transition.gate +
                            " » de la donnée, chargement auto " +
                            "laissé faux comme le builder).");
                    }
                    else if ((transition.gate ?? "") != (a.Gate ?? ""))
                        Debug.LogWarning("[Blueprint Lot D] " +
                            _scene.Scene + " : gate de " + a.Nom +
                            " en scène « " + transition.gate +
                            " » != donnée « " + a.Gate +
                            " » — scène conservée, rien renommé.");
                    transition.enabled = true;
                    EnregistrerModifications(sceneA.gameObject);
                    n++;
                }
            return n;
        }

        // ------------------------------------------------ effets décor
        // Aucun effet de sort en décor (règle Dave) : les trois
        // familles prouvées en Z1 sont désactivées
        // réversiblement ; le reste est compté par l'audit en
        // EFFET-NON-CLASSE, jamais supprimé en silence.
        static bool EstEffetSortInterdit(string nom)
        {
            return nom.Contains("Crystal effect") ||
                   nom.Contains("Freeze circle") ||
                   nom.Contains("Snow AOE");
        }

        static int DesactiverEffetsSortDecor()
        {
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!t.gameObject.activeSelf) continue;
                if (SousDave(t)) continue;
                if (!EstEffetSortInterdit(t.name)) continue;
                t.gameObject.SetActive(false);
                EnregistrerInstance(t.gameObject);
                n++;
                Debug.Log("[Blueprint Lot D] " + _scene.Scene +
                    " : effet de sort en décor désactivé : " +
                    t.name + " à " + t.position + ".");
            }
            return n;
        }

        // ------------------------------------------------ perf / pop-in
        // Budget RTX 3050 : points/spots sans ombres,
        // directionnelle Soft (T4 ; Mines souterraines : la
        // directionnelle douce sans ombres du builder est
        // conservée, une ombre à travers 10 étages serait
        // fausse), horizon/petits props sans cast, LOD
        // retunés enregistrés, tout le décor visible de loin.
        static void PerfSceneLotD()
        {
            int points = 0;
            foreach (var l in Object.FindObjectsByType<Light>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(l.transform)) continue;
                if (l.type == LightType.Directional)
                {
                    if (!_scene.EstMines &&
                        l.shadows == LightShadows.Hard)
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
            int horizonColliders = 0;
            foreach (var c in Object.FindObjectsByType<Collider>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!c.enabled || c.isTrigger) continue;
                if (SousDave(c.transform)) continue;
                bool mountain = false;
                for (var x = c.transform; x != null; x = x.parent)
                    if (x.name.Contains("Mountain_L"))
                    { mountain = true; break; }
                if (!mountain) continue;
                c.enabled = false;
                EnregistrerInstance(c);
                horizonColliders++;
            }
            foreach (var r in Object.FindObjectsByType<Renderer>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(r.transform)) continue;
                bool horizon = false;
                for (var x = r.transform; x != null; x = x.parent)
                    if (x.name.Contains("Mountain_L") ||
                        x.name.StartsWith("Store montagnes") ||
                        x.name.StartsWith("Grands décors") ||
                        x.name.StartsWith("Horizon"))
                    { horizon = true; break; }
                if ((horizon || (r.bounds.size.y < 2.2f &&
                        !EstBatimentLotD(r.transform))) &&
                    r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    EnregistrerInstance(r);
                }
            }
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
            string affichage = AffichageCarteCompleteLotD();
            Debug.Log("[Blueprint Lot D] " + _scene.Scene +
                " perf : " + points + " lumière(s) locale(s) " +
                "passée(s) en LightShadows.None, " +
                horizonColliders + " collider(s) horizon " +
                "Mountain_L désactivé(s). " + urpLu + ". " +
                affichage);
        }

        // Pop-in (Dave Z1 : tout doit s'afficher dans la carte) :
        // seuils LOD abaissés + crossfade + enregistrement
        // d'instance + relecture, terrain loin, caméras far
        // 450 m sans occlusion ni cull par layer, skinned
        // toujours à jour. Budget tenu par ombres/batching.
        static string AffichageCarteCompleteLotD()
        {
            int lodGroupes = 0, lodSeuils = 0, lodDaveIgnores = 0;
            var lodRestants = new List<string>();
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
                Debug.LogWarning("[Blueprint Lot D] " + _scene.Scene +
                    " LOD encore culled au-dessus de 0,4 % après " +
                    "retune : " + string.Join(", ", lodRestants));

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
                cam.useOcclusionCulling = false;
                cam.layerCullSpherical = false;
                cam.layerCullDistances = new float[32];
                EnregistrerInstance(cam);
                cameras++;
            }
            return "Affichage carte complète : " + lodGroupes +
                " LODGroup retunés et enregistrés (" + lodSeuils +
                " seuil(s) abaissé(s), cull final 0,15 % écran, " +
                "crossfade, " + lodRestants.Count +
                " restant(s) >0,4 % relus, " + lodDaveIgnores +
                " groupe(s) Dave* intact(s)), " +
                (_terrain != null
                    ? "terrain détails/arbres 240 m, "
                    : "sans terrain (Mines), ") +
                cameras + " caméra(s) far 450 m sans occlusion " +
                "ni cull par layer, " + skinned +
                " skinned bounds toujours actifs.";
        }

        static bool EstBatimentLotD(Transform t)
        {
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

        static int FigerGrossesStructuresLotD()
        {
            int figes = 0;
            foreach (var rb in Object.FindObjectsByType<Rigidbody>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (rb.isKinematic) continue;
                if (SousDave(rb.transform)) continue;
                if (!EstBatimentLotD(rb.transform)) continue;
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

        // ------------------------------------------------ géométrie
        static bool DansPlace(Vector2 p, float marge)
        {
            if (_zone == null) return false;
            return Mathf.Abs(p.x - _zone.PlazaCentre.x) <
                       _zone.PlazaTaille.x / 2f + marge &&
                   Mathf.Abs(p.y - _zone.PlazaCentre.y) <
                       _zone.PlazaTaille.y / 2f + marge;
        }

        static float DistanceChemins(Vector2 p)
        {
            float d = float.MaxValue;
            if (_zone == null) return d;
            foreach (var chemin in _zone.Chemins)
                for (int i = 0; i + 1 < chemin.Length; i++)
                    d = Mathf.Min(d, DistanceSegment(
                        p, chemin[i], chemin[i + 1]));
            return d;
        }

        static Vector2 PointCheminProche(Vector2 p)
        {
            var proche = p;
            float d = float.MaxValue;
            if (_zone == null) return proche;
            foreach (var chemin in _zone.Chemins)
                for (int i = 0; i + 1 < chemin.Length; i++)
                {
                    var q = PointSegmentProche(
                        p, chemin[i], chemin[i + 1]);
                    float dq = Vector2.Distance(p, q);
                    if (dq < d) { d = dq; proche = q; }
                }
            return proche;
        }

        static Vector2 PointSegmentProche(Vector2 p, Vector2 a,
            Vector2 b)
        {
            var ab = b - a;
            float t = ab.sqrMagnitude < 0.001f ? 0f :
                Mathf.Clamp01(Vector2.Dot(p - a, ab) /
                              ab.sqrMagnitude);
            return a + ab * t;
        }

        static float DistanceSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            return Vector2.Distance(p, PointSegmentProche(p, a, b));
        }

        // Direction de sortie d'un portail T4 : si le chemin
        // n'atteint pas le seuil (ex. Jardins d'Aurore au
        // Cœur, 43 m), la liaison peinte définit l'axe ; sinon
        // prolongement du segment qui touche le seuil, à
        // défaut loin de la place.
        static Vector2 DirectionSortie(AncrageT4 portail)
        {
            var p = new Vector2(portail.Position.x,
                                portail.Position.z);
            var proche = PointCheminProche(p);
            if (Vector2.Distance(p, proche) > 6f)
                return (p - proche).normalized;
            Vector2 meilleur = Vector2.zero;
            float dMeilleur = float.MaxValue;
            foreach (var chemin in _zone.Chemins)
                for (int i = 0; i + 1 < chemin.Length; i++)
                {
                    float d = DistanceSegment(
                        p, chemin[i], chemin[i + 1]);
                    if (d >= dMeilleur) continue;
                    dMeilleur = d;
                    // Sens du segment orienté vers le seuil :
                    // l'extrémité la plus proche du portail est
                    // l'aval, la sortie continue dans ce sens.
                    var dir = chemin[i + 1] - chemin[i];
                    if (Vector2.Distance(p, chemin[i]) <
                        Vector2.Distance(p, chemin[i + 1]))
                        dir = -dir;
                    if (dir.sqrMagnitude > 0.01f)
                        meilleur = dir.normalized;
                }
            if (meilleur != Vector2.zero &&
                Vector2.Dot(meilleur, p - _zone.PlazaCentre) > -0.2f)
                return meilleur;
            var loin = p - _zone.PlazaCentre;
            return loin.sqrMagnitude > 0.01f
                ? loin.normalized : Vector2.right;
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
    }
}
