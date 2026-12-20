// Aubelia Online — Blueprint lot C (2026-12-17) : Terres de braise,
// Champs de Cendre, Fournaise Ancienne, Hautes-Pierres, Carrière
// d'Adamantite, Tombe du Tailleur. Même contrat que le pilote Z1
// validé par Dave (verification-complete-v11) : assets existants
// seulement, aucun design par primitives, aucun flag
// element_env_*/exploration_*/boss_* renommé, couche additive
// idempotente et réversible (une racine BlueprintLotC_<Scene> par
// carte), défilés rocheux à chemin continu sans rond, territoires
// une espèce par pack hors chemins/place, récoltes visibles,
// pop-in LOD retuné et enregistré, audit RTX 3050 <= 420 draws,
// ancrage par bounds, aucun effet de sort en décor.
// Tout est piloté par DonneesMondeT4 (ancrages, chemins, place,
// portails, récoltes) : aucune coordonnée de carte en dur ici,
// seuls le thème (feu/pierre), les teintes et la graine sont
// propres à chaque carte. Placements Dave* préservés par
// ascendance (SousDave) partout ; refus si un Dave* vit dans
// notre racine. Aucun backup .cs sous Assets.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T4;

namespace Aubelia.Blueprint.Editor
{
    public static partial class BlueprintLotC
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
        const string Steam =
            "Assets/UnityTechnologies/ParticlePack/EffectExamples/" +
            "Smoke & Steam Effects/Prefabs/";
        const string Candles =
            "Assets/UnityTechnologies/ParticlePack/EffectExamples/" +
            "Misc Effects/Prefabs/Candles.prefab";
        const string TinyFlames =
            "Assets/UnityTechnologies/ParticlePack/EffectExamples/" +
            "Fire & Explosion Effects/Prefabs/TinyFlames.prefab";
        const string MatBraise =
            "Assets/Aubelia/PortComplet/Monde/T4/Materiaux/" +
            "T4_Rocher_braise.mat";

        // Une carte du lot : id DonneesMondeT4 + thème. La scène,
        // la zone, les ancrages et les chemins viennent des
        // données, jamais d'ici.
        sealed class CarteLotC
        {
            public string Id;          // braise, champs_cendre, ...
            public bool Feu;           // true = feu, false = pierre
            public int Graine;
            public Color TeinteHorizon;
            public Color TeinteHorizonLointain;
            public Color TeinteRoche;  // grappes/défilés, douce
            public string Racine
            {
                get
                {
                    var z = DonneesMondeT4.ParId(Id);
                    return "BlueprintLotC_" +
                        (z != null ? z.Scene : Id);
                }
            }
            public string CheminScene
            {
                get
                {
                    var z = DonneesMondeT4.ParId(Id);
                    return DonneesMondeT4.DossierScenes +
                        (z != null ? z.Scene : Id) + ".unity";
                }
            }
        }

        static readonly CarteLotC[] Cartes =
        {
            new CarteLotC { Id = "braise", Feu = true, Graine = 3101,
                TeinteHorizon = new Color(0.72f, 0.52f, 0.44f),
                TeinteHorizonLointain = new Color(0.80f, 0.62f, 0.55f),
                TeinteRoche = new Color(0.82f, 0.66f, 0.58f) },
            new CarteLotC { Id = "champs_cendre", Feu = true,
                Graine = 3102,
                TeinteHorizon = new Color(0.74f, 0.55f, 0.46f),
                TeinteHorizonLointain = new Color(0.82f, 0.65f, 0.57f),
                TeinteRoche = new Color(0.84f, 0.68f, 0.60f) },
            new CarteLotC { Id = "fournaise_ancienne", Feu = true,
                Graine = 3103,
                TeinteHorizon = new Color(0.68f, 0.48f, 0.42f),
                TeinteHorizonLointain = new Color(0.78f, 0.60f, 0.54f),
                TeinteRoche = new Color(0.78f, 0.62f, 0.56f) },
            new CarteLotC { Id = "pierre", Feu = false, Graine = 3201,
                TeinteHorizon = new Color(0.66f, 0.64f, 0.60f),
                TeinteHorizonLointain = new Color(0.76f, 0.75f, 0.71f),
                TeinteRoche = new Color(0.88f, 0.86f, 0.82f) },
            new CarteLotC { Id = "carriere_adamantite", Feu = false,
                Graine = 3202,
                TeinteHorizon = new Color(0.68f, 0.66f, 0.62f),
                TeinteHorizonLointain = new Color(0.78f, 0.77f, 0.73f),
                TeinteRoche = new Color(0.90f, 0.88f, 0.84f) },
            new CarteLotC { Id = "tombe_tailleur", Feu = false,
                Graine = 3203,
                TeinteHorizon = new Color(0.62f, 0.60f, 0.58f),
                TeinteHorizonLointain = new Color(0.74f, 0.73f, 0.70f),
                TeinteRoche = new Color(0.84f, 0.82f, 0.79f) },
        };

        static CarteLotC _carte;
        static ZoneElementaireMondeT4 _zone;
        static Terrain _terrain;
        static int _poses, _manquants;
        static readonly List<string> _absents = new List<string>();
        // Positions de packs après correction territoires : les
        // exclusions de décor suivent la position réelle, pas
        // seulement la donnée d'origine.
        static readonly Dictionary<string, Vector2> _packsReels =
            new Dictionary<string, Vector2>();

        // ------------------------------------------------ menus
        [MenuItem("Aubelia/Blueprint/Lot C/T4TerresDeBraise (appliquer)")]
        public static void AppliquerBraise() { Appliquer(Cartes[0]); }
        [MenuItem("Aubelia/Blueprint/Lot C/T4ChampsCendre (appliquer)")]
        public static void AppliquerChamps() { Appliquer(Cartes[1]); }
        [MenuItem("Aubelia/Blueprint/Lot C/T4FournaiseAncienne (appliquer)")]
        public static void AppliquerFournaise() { Appliquer(Cartes[2]); }
        [MenuItem("Aubelia/Blueprint/Lot C/T4HautesPierres (appliquer)")]
        public static void AppliquerPierres() { Appliquer(Cartes[3]); }
        [MenuItem("Aubelia/Blueprint/Lot C/T4CarriereAdamantite (appliquer)")]
        public static void AppliquerCarriere() { Appliquer(Cartes[4]); }
        [MenuItem("Aubelia/Blueprint/Lot C/T4TombeTailleur (appliquer)")]
        public static void AppliquerTombe() { Appliquer(Cartes[5]); }

        [MenuItem("Aubelia/Blueprint/Lot C/T4TerresDeBraise (retirer)")]
        public static void RetirerBraise() { Retirer(Cartes[0]); }
        [MenuItem("Aubelia/Blueprint/Lot C/T4ChampsCendre (retirer)")]
        public static void RetirerChamps() { Retirer(Cartes[1]); }
        [MenuItem("Aubelia/Blueprint/Lot C/T4FournaiseAncienne (retirer)")]
        public static void RetirerFournaise() { Retirer(Cartes[2]); }
        [MenuItem("Aubelia/Blueprint/Lot C/T4HautesPierres (retirer)")]
        public static void RetirerPierres() { Retirer(Cartes[3]); }
        [MenuItem("Aubelia/Blueprint/Lot C/T4CarriereAdamantite (retirer)")]
        public static void RetirerCarriere() { Retirer(Cartes[4]); }
        [MenuItem("Aubelia/Blueprint/Lot C/T4TombeTailleur (retirer)")]
        public static void RetirerTombe() { Retirer(Cartes[5]); }

        [MenuItem("Aubelia/Blueprint/Lot C/Audit ancrage T4TerresDeBraise")]
        public static void AuditBraise() { AuditAncrage(Cartes[0]); }
        [MenuItem("Aubelia/Blueprint/Lot C/Audit ancrage T4ChampsCendre")]
        public static void AuditChamps() { AuditAncrage(Cartes[1]); }
        [MenuItem("Aubelia/Blueprint/Lot C/Audit ancrage T4FournaiseAncienne")]
        public static void AuditFournaise() { AuditAncrage(Cartes[2]); }
        [MenuItem("Aubelia/Blueprint/Lot C/Audit ancrage T4HautesPierres")]
        public static void AuditPierres() { AuditAncrage(Cartes[3]); }
        [MenuItem("Aubelia/Blueprint/Lot C/Audit ancrage T4CarriereAdamantite")]
        public static void AuditCarriere() { AuditAncrage(Cartes[4]); }
        [MenuItem("Aubelia/Blueprint/Lot C/Audit ancrage T4TombeTailleur")]
        public static void AuditTombe() { AuditAncrage(Cartes[5]); }

        [MenuItem("Aubelia/Blueprint/Lot C/Audit RTX 3050 T4TerresDeBraise")]
        public static void RtxBraise() { AuditRtx(Cartes[0]); }
        [MenuItem("Aubelia/Blueprint/Lot C/Audit RTX 3050 T4ChampsCendre")]
        public static void RtxChamps() { AuditRtx(Cartes[1]); }
        [MenuItem("Aubelia/Blueprint/Lot C/Audit RTX 3050 T4FournaiseAncienne")]
        public static void RtxFournaise() { AuditRtx(Cartes[2]); }
        [MenuItem("Aubelia/Blueprint/Lot C/Audit RTX 3050 T4HautesPierres")]
        public static void RtxPierres() { AuditRtx(Cartes[3]); }
        [MenuItem("Aubelia/Blueprint/Lot C/Audit RTX 3050 T4CarriereAdamantite")]
        public static void RtxCarriere() { AuditRtx(Cartes[4]); }
        [MenuItem("Aubelia/Blueprint/Lot C/Audit RTX 3050 T4TombeTailleur")]
        public static void RtxTombe() { AuditRtx(Cartes[5]); }

        // ------------------------------------------------ appliquer
        static void Appliquer(CarteLotC carte)
        {
            _carte = carte;
            _zone = DonneesMondeT4.ParId(carte.Id);
            if (_zone == null)
            {
                Debug.LogError("[Blueprint Lot C] Zone introuvable " +
                    "dans DonneesMondeT4 : " + carte.Id);
                return;
            }
            if (!OuvrirScene(carte)) return;
            var anciennes = RacinesLotC(carte);
            foreach (var ancienne in anciennes)
                foreach (var t in ancienne
                             .GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Dave"))
                    {
                        EditorUtility.DisplayDialog(
                            "Blueprint lot C — " + _zone.Scene,
                            "Une racine lot C contient un objet Dave* (" +
                            t.name + ") : rien n'a été modifié.",
                            "Compris");
                        return;
                    }
            foreach (var ancienne in anciennes)
                Object.DestroyImmediate(ancienne);
            if (anciennes.Count > 1)
                Debug.Log("[Blueprint Lot C] " + _zone.Scene + " : " +
                    anciennes.Count + " racines lot C trouvées " +
                    "(doublons inclus), remplacées par une seule.");

            _terrain = Object.FindFirstObjectByType<Terrain>();
            _poses = 0; _manquants = 0; _absents.Clear();
            _teintes.Clear();
            _packsReels.Clear();

            int effetsRetires = DesactiverEffetsSortDecor();
            int anciensPortails = DesactiverAnciensPortails();
            int packsDeplaces = CorrigerTerritoires();
            var racine = new GameObject(carte.Racine);

            HorizonLotC(racine.transform);
            DensiteLotC(racine.transform);
            CoursVillageLotC(racine.transform);
            MicroScenesLotC(racine.transform);
            RecoltesVisuellesLotC(racine.transform);
            ParvisPortailsLotC(racine.transform);
            PassagesRocheuxLotC(racine.transform);
            AmbianceFeuPierreLotC(racine.transform);

            PerfSceneLotC();
            int triggers = ArmerTriggersDefiles();
            int figes = FigerGrossesStructuresLotC();

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            Debug.Log("[Blueprint Lot C] " + _zone.Scene + " (" +
                _zone.Nom + ") appliqué : " + _poses +
                " prefab(s) existant(s) posé(s), " + anciensPortails +
                " ancien(s) portail(s) piliers/linteau désactivé(s) " +
                "au profit des défilés rocheux, " + effetsRetires +
                " effet(s) de sort en décor désactivé(s), " +
                packsDeplaces + " pack(s) déplacé(s) hors chemin/" +
                "place (territoires une espèce, détail ci-dessus), " +
                triggers + " trigger(s) invisible(s) de défilé " +
                "armé(s), " + figes + " grosse(s) structure(s) " +
                "figée(s), " + _manquants + " absent(s)" +
                (_absents.Count > 0
                    ? " (" + string.Join(", ", _absents) + ")" : "") +
                ". Sauvegarde la scène (Ctrl+S), puis lance " +
                "Aubelia > Blueprint > Lot C > Audit ancrage " +
                _zone.Scene + " et Audit RTX 3050 " + _zone.Scene +
                ". RAPPEL runtime : le rond au sol n'est supprimé " +
                "que pour T4ValDeGivre dans " +
                "CielPortailsForteresseAubelia — étendre sa liste " +
                "aux 6 scènes du lot C avant Play, sinon le rond " +
                "revient dans les défilés (hors périmètre lot C).");
        }

        static void Retirer(CarteLotC carte)
        {
            _carte = carte;
            _zone = DonneesMondeT4.ParId(carte.Id);
            if (_zone == null) return;
            if (!OuvrirScene(carte)) return;
            var racines = RacinesLotC(carte);
            if (racines.Count == 0)
            {
                Debug.Log("[Blueprint Lot C] " + _zone.Scene +
                    " : aucune couche lot C à retirer.");
                return;
            }
            foreach (var racine in racines)
                foreach (var t in racine
                             .GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Dave"))
                    {
                        EditorUtility.DisplayDialog(
                            "Blueprint lot C — " + _zone.Scene,
                            "Une racine lot C contient un objet Dave* (" +
                            t.name + ") : rien n'a été retiré.",
                            "Compris");
                        return;
                    }
            foreach (var racine in racines)
                Object.DestroyImmediate(racine);
            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            Debug.Log("[Blueprint Lot C] " + _zone.Scene + " : " +
                racines.Count + " racine(s) lot C retirée(s). PAS " +
                "entièrement réversible : persistent hors racine " +
                "les désactivations (anciens portails piliers/" +
                "linteau, effets de sort en décor), les packs " +
                "déplacés hors chemin/place, les triggers de " +
                "défilé armés, les ombres coupées (lumières " +
                "locales, horizon, petits props), les seuils LOD " +
                "abaissés, les distances terrain, les caméras " +
                "far 450 m sans occlusion et les grosses " +
                "structures figées. Réactiver/régler à la main " +
                "dans la hiérarchie si besoin ; sauvegarde Dave " +
                "jamais touchée.");
        }

        static List<GameObject> RacinesLotC(CarteLotC carte)
        {
            var liste = new List<GameObject>();
            foreach (var go in EditorSceneManager.GetActiveScene()
                         .GetRootGameObjects())
                if (go.name == carte.Racine) liste.Add(go);
            return liste;
        }

        static GameObject TrouverRacineLotC(CarteLotC carte)
        {
            var racines = RacinesLotC(carte);
            foreach (var r in racines)
                if (r.activeInHierarchy) return r;
            return racines.Count > 0 ? racines[0] : null;
        }

        static bool OuvrirScene(CarteLotC carte)
        {
            var active = EditorSceneManager.GetActiveScene();
            if (active.path == carte.CheminScene) return true;
            if (!EditorSceneManager
                    .SaveCurrentModifiedScenesIfUserWantsTo())
                return false;
            EditorSceneManager.OpenScene(carte.CheminScene);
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

        // ------------------------------------------------ territoires
        // Une espèce par pack (donnée DonneesMondeT4, jamais
        // mélangée ici), packs espacés, chemins et place dégagés :
        // un pack à moins de 7 m d'un chemin ou dans la place est
        // déplacé vers le premier territoire libre (recherche en
        // anneaux déterministe), logué un par un. Le boss n'est
        // jamais déplacé : le chemin mène à son arène dégagée.
        // L'élite gardienne reste près de sa gate/boss si elle est
        // déjà hors chemin. Ancrage de scène seulement, comme Z1 ;
        // aucun flag touché.
        static int CorrigerTerritoires()
        {
            var ancragesScene = new Dictionary<string, PointAncrageMonde>();
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (a.ZoneId == _zone.ZoneId && !ancragesScene
                        .ContainsKey(a.Nom))
                    ancragesScene[a.Nom] = a;

            // Positions de départ : scène si présente, sinon donnée.
            foreach (var a in _zone.Ancrages)
            {
                if (a.Type != TypeAncrage.Monstre &&
                    a.Type != TypeAncrage.Boss) continue;
                PointAncrageMonde scene;
                Vector2 pos = ancragesScene.TryGetValue(a.Nom, out scene)
                    ? new Vector2(scene.transform.position.x,
                                  scene.transform.position.z)
                    : new Vector2(a.Position.x, a.Position.z);
                _packsReels[a.Nom] = pos;
            }

            int deplaces = 0;
            foreach (var a in _zone.Ancrages)
            {
                if (a.Type != TypeAncrage.Monstre) continue;
                PointAncrageMonde scene;
                if (!ancragesScene.TryGetValue(a.Nom, out scene))
                {
                    Debug.LogWarning("[Blueprint Lot C] " +
                        _zone.Scene + " : ancrage pack absent de la " +
                        "scène : " + a.Nom + " (territoire non " +
                        "vérifié, décor exclu à la position donnée).");
                    continue;
                }
                if (SousDave(scene.transform)) continue;
                Vector2 pos = _packsReels[a.Nom];
                if (DistanceChemins(pos) >= 7f && !DansPlace(pos, 2f) &&
                    !DansDefile(pos, true))
                    continue;
                Vector2 cible;
                if (!ChercherTerritoire(a, pos, out cible))
                {
                    Debug.LogWarning("[Blueprint Lot C] " +
                        _zone.Scene + " : aucun territoire libre " +
                        "trouvé pour " + a.Nom + " à " + pos +
                        " (chemin " +
                        DistanceChemins(pos).ToString("0.0") +
                        " m) — pack laissé en place, nommé ici.");
                    continue;
                }
                scene.transform.position = new Vector3(
                    cible.x, Sol(cible.x, cible.y), cible.y);
                EnregistrerModifications(scene.gameObject);
                _packsReels[a.Nom] = cible;
                deplaces++;
                Debug.Log("[Blueprint Lot C] " + _zone.Scene +
                    " territoire " + a.Nom + " (" + Espece(a.Note) +
                    ") : " + pos + " -> " + cible + " (chemin " +
                    DistanceChemins(cible).ToString("0.0") +
                    " m, place dégagée, une espèce par pack).");
            }
            return deplaces;
        }

        static string Espece(string note)
        {
            if (string.IsNullOrEmpty(note)) return "espèce inconnue";
            int o = note.IndexOf('('), f = note.IndexOf(')');
            return o >= 0 && f > o
                ? note.Substring(o + 1, f - o - 1) : note;
        }

        static bool ChercherTerritoire(AncrageT4 pack, Vector2 depart,
            out Vector2 cible)
        {
            cible = depart;
            float meilleurScore = float.MaxValue;
            bool trouve = false;
            for (float rayon = 6f; rayon <= 24f; rayon += 2f)
                for (int i = 0; i < 24; i++)
                {
                    float angle = i * (Mathf.PI * 2f / 24f);
                    var candidat = depart + new Vector2(
                        Mathf.Cos(angle) * rayon,
                        Mathf.Sin(angle) * rayon);
                    if (Mathf.Abs(candidat.x) >
                            _zone.Largeur / 2f - 8f ||
                        Mathf.Abs(candidat.y) >
                            _zone.Profondeur / 2f - 8f) continue;
                    float dChemin = DistanceChemins(candidat);
                    if (dChemin < 7.5f) continue;
                    if (DansPlace(candidat, 4f)) continue;
                    if (DansDefile(candidat, false)) continue;
                    bool libre = true;
                    foreach (var kv in _packsReels)
                    {
                        if (kv.Key == pack.Nom) continue;
                        if (Vector2.Distance(candidat, kv.Value) < 16f)
                        { libre = false; break; }
                    }
                    if (!libre) continue;
                    foreach (var a in _zone.Ancrages)
                    {
                        if (a.Nom == pack.Nom) continue;
                        float seuil = a.Type == TypeAncrage.Portail ||
                                      a.Type == TypeAncrage.SpawnJoueur ||
                                      a.Type == TypeAncrage.Pnj
                            ? 14f : 8f;
                        if (a.Type == TypeAncrage.Monstre ||
                            a.Type == TypeAncrage.Boss) continue;
                        if (Vector2.Distance(candidat,
                                new Vector2(a.Position.x,
                                            a.Position.z)) < seuil)
                        { libre = false; break; }
                    }
                    if (!libre) continue;
                    float score = rayon -
                        Mathf.Min(dChemin, 14f) * 0.35f;
                    if (score < meilleurScore)
                    {
                        meilleurScore = score;
                        cible = candidat;
                        trouve = true;
                    }
                }
            return trouve;
        }

        // ------------------------------------------------ seuils
        static int DesactiverAnciensPortails()
        {
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!t.gameObject.activeSelf) continue;
                if (SousDave(t)) continue;
                if (!t.name.StartsWith("Portail portail_") ||
                    !t.name.Contains("(piliers pierre + linteau)"))
                    continue;
                t.gameObject.SetActive(false);
                EnregistrerInstance(t.gameObject);
                n++;
            }
            return n;
        }

        // Le défilé remplace le rond visuel, jamais le téléporteur :
        // trigger invisible large dans l'axe sur chaque ancrage
        // portail de la carte, destination/spawn/gate inchangés.
        static int ArmerTriggersDefiles()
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
                var transition = a.GetComponent<TransitionZoneT4>();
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

        // Aucun effet de sort en décor de monde : désactivation
        // réversible des effets nommés comme des sorts, liste
        // blanche d'ambiance légitime (flammes, vapeur, bougies,
        // environnement vivant) jamais touchée. On ne classe
        // jamais par suffixe de matériau (piège eau animée v11).
        static readonly string[] EffetsSortInterdits =
        {
            "Crystal effect", "Freeze circle", "Snow AOE",
            "Magic circle", "MagicCircle", "AOE", "Explosion",
            "Slash", "Healing", "Character aura", "Fire circle",
            "Ice circle",
        };
        static readonly string[] EffetsAmbianceAutorises =
        {
            "RisingSteam", "PressurisedSteam", "TinyFlames",
            "MediumFlames", "Brasero", "SmokeEffect", "GroundFog",
            "FireFlies", "DustMotesEffect", "Candles", "Vie ",
            "Fontaine", "Eclaboussure", "Poudreuse", "Motes",
            "Feu de camp", "feu_camp", "fumee_camp", "brume_sol",
            "pollen", "lucioles", "bougies", "Vapeur",
            "BlueprintLotC",
        };

        static bool EstEffetSortInterdit(string nom)
        {
            foreach (string ok in EffetsAmbianceAutorises)
                if (nom.Contains(ok)) return false;
            foreach (string interdit in EffetsSortInterdits)
                if (nom.Contains(interdit)) return true;
            return false;
        }

        static int DesactiverEffetsSortDecor()
        {
            int n = 0;
            foreach (var pr in Object
                         .FindObjectsByType<ParticleSystemRenderer>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
            {
                if (!pr.gameObject.activeSelf) continue;
                if (SousDave(pr.transform)) continue;
                if (!EstEffetSortInterdit(pr.gameObject.name)) continue;
                pr.gameObject.SetActive(false);
                EnregistrerInstance(pr.gameObject);
                n++;
                Debug.Log("[Blueprint Lot C] " + _zone.Scene +
                    " effet de sort en décor désactivé " +
                    "(réversible) : " + pr.gameObject.name +
                    " pos=" + pr.transform.position);
            }
            return n;
        }

        // ------------------------------------------------ perf / pop-in
        static void PerfSceneLotC()
        {
            int points = 0;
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
                        !EstBatimentLotC(r.transform))) &&
                    r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    EnregistrerInstance(r);
                }
            }
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (ps.gameObject.name.StartsWith("Vie "))
                    BornerVfx(ps.gameObject, 120);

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
            Debug.Log("[Blueprint Lot C] " + _zone.Scene +
                " perf : " + points + " lumière(s) locale(s) " +
                "passée(s) en LightShadows.None. " + urpLu + ". " +
                AffichageCarteCompleteLotC());
        }

        // Pop-in (Dave Z1 13 h 21) : tout le décor de la carte
        // visible de loin, budget tenu par ombres courtes et
        // batching, pas par disparition. Seuils LOD abaissés,
        // crossfade, overrides enregistrés puis relus.
        static string AffichageCarteCompleteLotC()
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
                    float avant = lods[i]
                        .screenRelativeTransitionHeight;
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
                Debug.LogWarning("[Blueprint Lot C] " + _zone.Scene +
                    " LOD encore culled au-dessus de 0,4 % après " +
                    "retune : " + string.Join(", ", lodRestants));

            int skinned = 0;
            foreach (var r in Object
                         .FindObjectsByType<SkinnedMeshRenderer>(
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
                " groupe(s) Dave* intact(s)), terrain " +
                "détails/arbres 240 m, " + cameras +
                " caméra(s) far 450 m sans occlusion ni cull par " +
                "layer, " + skinned + " skinned bounds toujours " +
                "actifs.";
        }

        static bool EstBatimentLotC(Transform t)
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

        static int FigerGrossesStructuresLotC()
        {
            int figes = 0;
            foreach (var rb in Object.FindObjectsByType<Rigidbody>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (rb.isKinematic) continue;
                if (SousDave(rb.transform)) continue;
                if (!EstBatimentLotC(rb.transform)) continue;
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

        // ------------------------------------------------ géométrie carte
        static bool DansPlace(Vector2 p, float marge)
        {
            return Mathf.Abs(p.x - _zone.PlazaCentre.x) <
                       _zone.PlazaTaille.x / 2f + marge &&
                   Mathf.Abs(p.y - _zone.PlazaCentre.y) <
                       _zone.PlazaTaille.y / 2f + marge;
        }

        static float DistanceChemins(Vector2 p)
        {
            float d = float.MaxValue;
            if (_zone.Chemins == null) return d;
            foreach (var chemin in _zone.Chemins)
                for (int i = 0; i + 1 < chemin.Length; i++)
                    d = Mathf.Min(d, DistanceSegment(p,
                        chemin[i], chemin[i + 1]));
            return d;
        }

        static float DistanceSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = ab.sqrMagnitude < 0.001f ? 0f :
                Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        // Exclusion décor générique : place + marge, ancrages
        // 11 m (packs à leur position réelle), chemins 6 m.
        // Les poses intentionnelles (récoltes, parvis, cours,
        // défilés) n'utilisent pas cette exclusion.
        static bool ExcluLotC(float x, float z)
        {
            var p = new Vector2(x, z);
            if (DansPlace(p, 3f)) return true;
            foreach (var a in _zone.Ancrages)
            {
                Vector2 pos;
                if (!_packsReels.TryGetValue(a.Nom, out pos))
                    pos = new Vector2(a.Position.x, a.Position.z);
                float rayon = a.Type == TypeAncrage.Boss ? 15f
                    : a.Type == TypeAncrage.Monstre ? 11f : 11f;
                if (Vector2.Distance(p, pos) < rayon) return true;
            }
            if (_zone.GateKind != "" &&
                Vector2.Distance(p, _zone.GatePos) < 9f) return true;
            if (DansDefile(p, false)) return true;
            return DistanceChemins(p) < 6f;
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

        // Pose un prefab existant, échelle UNIFORME vers la
        // hauteur cible (0 = native), ancré par bounds au point
        // de terrain le plus bas sous l'empreinte. Mêmes gardes
        // que Z1 v11 : dalles Block/Square/Tile interdites,
        // empreinte bornée 6,5 m, horizon largeur bornée,
        // rotation d'origine préservée (FBX bakés X-90),
        // rigidbody retiré, ombres coupées petit/horizon,
        // flags statiques en OR, aucun enableInstancing sur
        // matériau partagé.
        static GameObject Poser(Transform parent, string chemin,
            float x, float z, float hauteurCible, float yaw,
            bool horizon)
        {
            if (chemin.Contains("_Block_") ||
                chemin.Contains("_Square_") ||
                chemin.Contains("_Tile_"))
            {
                _manquants++;
                if (!_absents.Contains(chemin + " (dalle interdite)"))
                    _absents.Add(chemin + " (dalle interdite)");
                return null;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                chemin);
            if (prefab == null)
            {
                _manquants++;
                if (!_absents.Contains(chemin)) _absents.Add(chemin);
                return null;
            }
            var go = (GameObject)PrefabUtility
                .InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, Sol(x, z), z);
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
                var bf = BoundsDe(go);
                float empreinte = Mathf.Max(bf.size.x, bf.size.z);
                float plafond = hauteurCible > 0f
                    ? Mathf.Clamp(hauteurCible * 4f, 2.4f, 6.5f)
                    : 6.5f;
                if (empreinte > plafond)
                    go.transform.localScale *= plafond / empreinte;
            }
            else
            {
                var bh = BoundsDe(go);
                float largeur = Mathf.Max(bh.size.x, bh.size.z);
                float plafondLargeur = Mathf.Clamp(
                    hauteurCible * 3.2f, 120f, 280f);
                if (largeur > plafondLargeur)
                    go.transform.localScale *= plafondLargeur / largeur;
            }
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

            foreach (var rb in go.GetComponentsInChildren<Rigidbody>(true))
                Object.DestroyImmediate(rb);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                if (b.size.y < 4f || horizon)
                    r.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var l in go.GetComponentsInChildren<Light>(true))
                l.shadows = LightShadows.None;
            if (horizon)
                foreach (var c in go
                             .GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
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

        static GameObject PoserPetit(Transform parent, string chemin,
            float x, float z, float hauteurCible, float yaw)
        {
            var go = Poser(parent, chemin, x, z, hauteurCible, yaw,
                false);
            if (go != null && hauteurCible < 4f) OmbresOff(go);
            return go;
        }

        static void OmbresOff(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                if (r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    EnregistrerInstance(r);
                }
        }

        // Bounds mesh seulement, LOD0 seulement (v11).
        static Bounds BoundsDe(GameObject go)
        {
            var lod0 = new HashSet<Renderer>();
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

        // Teinte par clones partagés par (matériau, teinte) :
        // aucun matériau d'origine modifié, instancing sur le
        // clone seulement, batching préservé (pas de
        // MaterialPropertyBlock).
        static readonly Dictionary<string, Material> _teintes =
            new Dictionary<string, Material>();
        static void Teinter(GameObject go, Color teinte)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string cle = mats[i].GetInstanceID() + ":" +
                        teinte.r.ToString("0.00") + "," +
                        teinte.g.ToString("0.00") + "," +
                        teinte.b.ToString("0.00");
                    Material clone;
                    if (!_teintes.TryGetValue(cle, out clone) ||
                        clone == null)
                    {
                        clone = new Material(mats[i]);
                        clone.name = mats[i].name + " (teinte Lot C)";
                        if (clone.HasProperty("_BaseColor"))
                            clone.SetColor("_BaseColor", teinte);
                        if (clone.HasProperty("_Color"))
                            clone.SetColor("_Color", teinte);
                        clone.enableInstancing = true;
                        _teintes[cle] = clone;
                    }
                    mats[i] = clone;
                }
                r.sharedMaterials = mats;
                r.SetPropertyBlock(null);
                EnregistrerInstance(r);
            }
        }

        static void BornerVfx(GameObject go, int maxParticules)
        {
            foreach (var ps in go
                         .GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                if (main.maxParticles > maxParticules)
                    main.maxParticles = maxParticules;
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
