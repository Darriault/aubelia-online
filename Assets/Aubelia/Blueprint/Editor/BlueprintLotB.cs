// Aubelia Online — Blueprint lot B (2026-12-17) : Forêt profonde,
// Clairière de Sève, Nid des Racines, Marais de brume, Tourbières
// du Voile, Voile Perdu. Même méthode que le pilote Z1 validé par
// Dave (verification-complete-v11) : scènes séparées existantes,
// assets existants seulement (catalogue PrefabsAubelia prouvé par
// Docs/store-integration-20261216-soir), aucun design par
// primitives, aucun effet de sort en décor, flags element_env_* /
// exploration_* jamais renommés, défilés rocheux chemin continu
// sans rond (anciens piliers/linteau désactivés réversiblement,
// trigger invisible armé dans l'axe), territoires une espèce par
// pack (espèce lue dans la note de l'ancrage, comme
// DirecteurCombatT4), récoltes visibles centrées sur l'ancrage,
// pop-in LOD retuné et enregistré, audit RTX 3050 <= 420 draws,
// ancrage par bounds au point de terrain le plus bas.
// Couche additive idempotente : une racine BlueprintLotB_<scène>
// par carte, régénérée à chaque application, refus si Dave*
// dedans, Dave* préservé par ascendance partout.
// LIMITE NOMMÉE : le runtime CielPortailsForteresseAubelia ne
// connaît le passage rocheux que pour T4ValDeGivre ; dans ces
// 6 scènes il posera encore rond + arche en Play tant que sa
// condition de scène n'est pas étendue (hors périmètre lot B :
// nouveaux fichiers BlueprintLotB*.cs seulement). Les défilés,
// triggers et désactivations ci-dessous sont prêts pour ce
// branchement.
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
    public static partial class BlueprintLotB
    {
        const string Rocks =
            "Assets/Aubelia/StorePacks/PrefabsAubelia/rocks/";
        const string Village =
            "Assets/Aubelia/StorePacks/PrefabsAubelia/village/";
        const string Repli =
            "Assets/Aubelia/StorePacks/PrefabsAubelia/village-repli/";
        const string Fantasy =
            "Assets/Aubelia/AssetsExternesGratuits/" +
            "CC0VillageMontagnes/Prefabs/";
        const string Candles =
            "Assets/UnityTechnologies/ParticlePack/EffectExamples/" +
            "Misc Effects/Prefabs/Candles.prefab";

        enum ThemeLotB { Foret, Marais, Voile }

        sealed class CarteLotB
        {
            public string Id;          // id DonneesMondeT4
            public string Scene;       // scène séparée existante
            public ThemeLotB Theme;
            public int Graine;
            public int Densite;        // poses de densité visées
            public Color TeinteHorizon;
            public Color TeinteCristal;
            public string RocheDefile; // famille Sharp_* volumétrique
            public string SolDefile;   // famille Flat_* au sol
            public string NomRacine =>
                "BlueprintLotB_" + Scene;
            public string CheminScene =>
                "Assets/Scenes/PortComplet/" + Scene + ".unity";
        }

        static readonly CarteLotB[] Cartes =
        {
            new CarteLotB { Id = "foret_profonde",
                Scene = "T4ForetProfonde", Theme = ThemeLotB.Foret,
                Graine = 2401, Densite = 78,
                TeinteHorizon = new Color(0.55f, 0.66f, 0.58f),
                TeinteCristal = new Color(0.55f, 0.85f, 0.70f),
                RocheDefile = "Sharp_Moss_Rock",
                SolDefile = "Flat_Moss_Rock" },
            new CarteLotB { Id = "clairiere_seve",
                Scene = "T4ClairiereSeve", Theme = ThemeLotB.Foret,
                Graine = 2602, Densite = 68,
                TeinteHorizon = new Color(0.58f, 0.68f, 0.56f),
                TeinteCristal = new Color(0.95f, 0.78f, 0.45f),
                RocheDefile = "Sharp_Moss_Rock",
                SolDefile = "Flat_Moss_Rock" },
            new CarteLotB { Id = "nid_racines",
                Scene = "T4NidRacines", Theme = ThemeLotB.Foret,
                Graine = 2803, Densite = 74,
                TeinteHorizon = new Color(0.52f, 0.63f, 0.55f),
                TeinteCristal = new Color(0.60f, 0.88f, 0.68f),
                RocheDefile = "Sharp_Moss_Rock",
                SolDefile = "Flat_Moss_Rock" },
            new CarteLotB { Id = "brume",
                Scene = "T4MaraisDeBrume", Theme = ThemeLotB.Marais,
                Graine = 3204, Densite = 72,
                TeinteHorizon = new Color(0.58f, 0.64f, 0.78f),
                TeinteCristal = new Color(0.55f, 0.75f, 0.95f),
                RocheDefile = "Sharp_Moss_Rock",
                SolDefile = "Flat_Moss_Rock" },
            new CarteLotB { Id = "tourbieres_voile",
                Scene = "T4TourbieresVoile", Theme = ThemeLotB.Marais,
                Graine = 3405, Densite = 66,
                TeinteHorizon = new Color(0.60f, 0.65f, 0.80f),
                TeinteCristal = new Color(0.60f, 0.80f, 0.98f),
                RocheDefile = "Sharp_Moss_Rock",
                SolDefile = "Flat_Moss_Rock" },
            new CarteLotB { Id = "voile_perdu",
                Scene = "T4VoilePerdu", Theme = ThemeLotB.Voile,
                Graine = 3606, Densite = 60,
                TeinteHorizon = new Color(0.62f, 0.60f, 0.82f),
                TeinteCristal = new Color(0.72f, 0.62f, 0.98f),
                RocheDefile = "Sharp_Rock",
                SolDefile = "Flat_Rock" },
        };

        static CarteLotB _carte;
        static ZoneElementaireMondeT4 _zone;
        static Terrain _terrain;
        static int _poses, _manquants;
        static readonly List<string> _absents = new List<string>();

        [MenuItem("Aubelia/Blueprint/Lot B — Forêt profonde (appliquer)")]
        public static void AppliquerForetProfonde() => Appliquer(Cartes[0]);
        [MenuItem("Aubelia/Blueprint/Lot B — Clairière de Sève (appliquer)")]
        public static void AppliquerClairiereSeve() => Appliquer(Cartes[1]);
        [MenuItem("Aubelia/Blueprint/Lot B — Nid des Racines (appliquer)")]
        public static void AppliquerNidRacines() => Appliquer(Cartes[2]);
        [MenuItem("Aubelia/Blueprint/Lot B — Marais de brume (appliquer)")]
        public static void AppliquerMaraisDeBrume() => Appliquer(Cartes[3]);
        [MenuItem("Aubelia/Blueprint/Lot B — Tourbières du Voile (appliquer)")]
        public static void AppliquerTourbieresVoile() => Appliquer(Cartes[4]);
        [MenuItem("Aubelia/Blueprint/Lot B — Voile Perdu (appliquer)")]
        public static void AppliquerVoilePerdu() => Appliquer(Cartes[5]);

        static void Appliquer(CarteLotB carte)
        {
            _carte = carte;
            _zone = DonneesMondeT4.ParId(carte.Id);
            if (_zone == null || _zone.Scene != carte.Scene)
            {
                EditorUtility.DisplayDialog("Blueprint lot B",
                    "Données DonneesMondeT4 introuvables ou " +
                    "incohérentes pour " + carte.Scene +
                    " : rien n'a été modifié.", "Compris");
                return;
            }
            if (!OuvrirScene(carte)) return;
            var anciennes = RacinesLotB(carte);
            foreach (var ancienne in anciennes)
                foreach (var t in ancienne
                             .GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Dave"))
                    {
                        EditorUtility.DisplayDialog(
                            "Blueprint lot B",
                            "La racine " + carte.NomRacine +
                            " contient un objet Dave* (" + t.name +
                            ") : rien n'a été modifié.", "Compris");
                        return;
                    }
            foreach (var ancienne in anciennes)
                Object.DestroyImmediate(ancienne);
            if (anciennes.Count > 1)
                Debug.Log("[Blueprint lot B] " + anciennes.Count +
                    " racines " + carte.NomRacine +
                    " trouvées (doublons inclus) : remplacées " +
                    "par une seule.");

            _terrain = Object.FindFirstObjectByType<Terrain>();
            _poses = 0; _manquants = 0; _absents.Clear();
            _teintes.Clear();

            // Territoires d'abord : packs décalés hors chemin
            // avant que la densité ne réserve leurs clairières.
            int packsDecales = DecalerPacksHorsChemin();
            var racine = new GameObject(carte.NomRacine);
            HorizonLotB(racine.transform);
            DensiteLotB(racine.transform);
            CoursVillageLotB(racine.transform);
            MicroScenesLotB(racine.transform);
            RecoltesVisiblesLotB(racine.transform);
            ParvisPortailsLotB(racine.transform);
            int anciensPortails = DesactiverAnciensPortailsLotB();
            DefilesPortailsLotB(racine.transform);
            FlancsGateLotB(racine.transform);
            int triggers = ArmerTriggersPortailsLotB();
            PerfSceneLotB();
            int figes = FigerGrossesStructuresLotB();

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            Debug.Log("[Blueprint lot B] " + _zone.Nom + " (" +
                carte.Scene + ") appliqué : " + _poses +
                " prefab(s) existant(s) posé(s), " +
                packsDecales + " pack(s) décalé(s) hors chemin, " +
                anciensPortails + " ancien(s) portail(s) " +
                "piliers/linteau désactivé(s) au profit des " +
                "défilés rocheux, " + triggers +
                " trigger(s) invisible(s) de défilé armé(s), " +
                figes + " grosse(s) structure(s) figée(s), " +
                _manquants + " absent(s)" +
                (_absents.Count > 0
                    ? " (" + string.Join(", ", _absents) + ")" : "") +
                ". Sauvegarde la scène (Ctrl+S), puis lance " +
                "Aubelia > Blueprint > Lot B — Audit ancrage " +
                "(scène active) et Lot B — Audit RTX 3050 " +
                "(scène active). RAPPEL : le rond/arche runtime " +
                "de CielPortailsForteresseAubelia reste actif " +
                "dans cette scène tant que sa condition " +
                "passage rocheux (aujourd'hui T4ValDeGivre " +
                "seulement) n'est pas étendue aux 6 scènes du " +
                "lot B — hors périmètre de ce lot.");
        }

        [MenuItem("Aubelia/Blueprint/Lot B — retirer la couche (scène active)")]
        public static void Retirer()
        {
            var carte = CarteSceneActive();
            if (carte == null) return;
            var racines = RacinesLotB(carte);
            if (racines.Count == 0)
            {
                Debug.Log("[Blueprint lot B] Aucune couche " +
                    carte.NomRacine + " à retirer.");
                return;
            }
            foreach (var racine in racines)
                foreach (var t in racine
                             .GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Dave"))
                    {
                        EditorUtility.DisplayDialog(
                            "Blueprint lot B",
                            "La racine contient un objet Dave* (" +
                            t.name + ") : rien n'a été retiré.",
                            "Compris");
                        return;
                    }
            foreach (var racine in racines)
                Object.DestroyImmediate(racine);
            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            Debug.Log("[Blueprint lot B] " + racines.Count +
                " racine(s) " + carte.NomRacine + " retirée(s). " +
                "PAS entièrement réversible : persistent hors " +
                "racine les anciens portails piliers/linteau " +
                "désactivés, les triggers de défilé armés, les " +
                "packs décalés hors chemin, les ombres coupées " +
                "(lumières locales, horizon, petits props), les " +
                "seuils LOD abaissés, les distances terrain, " +
                "les caméras far 450 m sans occlusion et les " +
                "grosses structures figées. Réactiver/régler à " +
                "la main dans la hiérarchie si besoin ; " +
                "sauvegarde Dave jamais touchée.");
        }

        static CarteLotB CarteSceneActive()
        {
            string chemin = EditorSceneManager.GetActiveScene().path;
            foreach (var c in Cartes)
                if (c.CheminScene == chemin)
                {
                    _carte = c;
                    _zone = DonneesMondeT4.ParId(c.Id);
                    _terrain = Object.FindFirstObjectByType<Terrain>();
                    return c;
                }
            EditorUtility.DisplayDialog("Blueprint lot B",
                "La scène active n'est pas une des 6 cartes du " +
                "lot B (T4ForetProfonde, T4ClairiereSeve, " +
                "T4NidRacines, T4MaraisDeBrume, " +
                "T4TourbieresVoile, T4VoilePerdu) : rien fait.",
                "Compris");
            return null;
        }

        static bool OuvrirScene(CarteLotB carte)
        {
            var active = EditorSceneManager.GetActiveScene();
            if (active.path == carte.CheminScene) return true;
            if (!EditorSceneManager
                    .SaveCurrentModifiedScenesIfUserWantsTo())
                return false;
            EditorSceneManager.OpenScene(carte.CheminScene);
            return true;
        }

        static List<GameObject> RacinesLotB(CarteLotB carte)
        {
            var liste = new List<GameObject>();
            foreach (var go in EditorSceneManager.GetActiveScene()
                         .GetRootGameObjects())
                if (go.name == carte.NomRacine) liste.Add(go);
            return liste;
        }

        static GameObject TrouverRacineLotB(CarteLotB carte)
        {
            var racines = RacinesLotB(carte);
            foreach (var r in racines)
                if (r.activeInHierarchy) return r;
            return racines.Count > 0 ? racines[0] : null;
        }

        // Dave* préservé par ascendance (leçon Z1 v11).
        static bool SousDave(Transform t)
        {
            for (var x = t; x != null; x = x.parent)
                if (x.name.StartsWith("Dave")) return true;
            return false;
        }

        // Modification scriptée d'une instance prefab existante
        // = override d'instance enregistré, sinon revert
        // silencieux à la réouverture (leçon pop-in Z1 v11).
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

        // -----------------------------------------------------
        // Géométrie des données de carte (chemins/place/ancrages)
        // -----------------------------------------------------
        static float DistanceSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = ab.sqrMagnitude < 0.001f ? 0f :
                Mathf.Clamp01(Vector2.Dot(p - a, ab) /
                              ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        static float DistanceChemins(Vector2 p)
        {
            float d = float.MaxValue;
            if (_zone.Chemins == null) return d;
            foreach (var chemin in _zone.Chemins)
                for (int i = 0; i + 1 < chemin.Length; i++)
                    d = Mathf.Min(d, DistanceSegment(
                        p, chemin[i], chemin[i + 1]));
            return d;
        }

        // Point le plus proche sur les chemins + direction du
        // segment qui le porte (sert aux défilés, aux récoltes
        // décalées et aux packs hors chemin).
        static Vector2 PointCheminProche(Vector2 p,
            out Vector2 directionSegment)
        {
            directionSegment = Vector2.up;
            var meilleur = p;
            float dMin = float.MaxValue;
            if (_zone.Chemins == null) return meilleur;
            foreach (var chemin in _zone.Chemins)
                for (int i = 0; i + 1 < chemin.Length; i++)
                {
                    var a = chemin[i];
                    var ab = chemin[i + 1] - a;
                    float t = ab.sqrMagnitude < 0.001f ? 0f :
                        Mathf.Clamp01(Vector2.Dot(p - a, ab) /
                                      ab.sqrMagnitude);
                    var q = a + ab * t;
                    float d = Vector2.Distance(p, q);
                    if (d < dMin)
                    {
                        dMin = d;
                        meilleur = q;
                        if (ab.sqrMagnitude > 0.001f)
                            directionSegment = ab.normalized;
                    }
                }
            return meilleur;
        }

        static bool DansPlace(Vector2 p, float marge)
        {
            return Mathf.Abs(p.x - _zone.PlazaCentre.x) <
                       _zone.PlazaTaille.x * 0.5f + marge &&
                   Mathf.Abs(p.y - _zone.PlazaCentre.y) <
                       _zone.PlazaTaille.y * 0.5f + marge;
        }

        static bool DansCarte(Vector2 p, float inset)
        {
            return Mathf.Abs(p.x) < _zone.Largeur * 0.5f - inset &&
                   Mathf.Abs(p.y) < _zone.Profondeur * 0.5f - inset;
        }

        // Ancrages de scène de la zone (positions réelles, packs
        // déjà décalés inclus), retrouvés par ZoneId.
        static List<PointAncrageMonde> AncragesScene()
        {
            var liste = new List<PointAncrageMonde>();
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (a.ZoneId == _zone.ZoneId) liste.Add(a);
            return liste;
        }

        static Vector2 XZ(Transform t) =>
            new Vector2(t.position.x, t.position.z);

        // Exclusions densité/micro-scènes : place dégagée,
        // chemins libres, clairières de packs, seuils de
        // défilé, récoltes et postes PNJ réservés.
        static bool ExcluLotB(Vector2 p)
        {
            if (!DansCarte(p, 3f)) return true;
            if (DansPlace(p, 3f)) return true;
            if (DistanceChemins(p) < 6f) return true;
            foreach (var a in _zone.Ancrages)
            {
                float rayon;
                switch (a.Type)
                {
                    case TypeAncrage.Monstre:
                    case TypeAncrage.Boss: rayon = 11f; break;
                    case TypeAncrage.Portail:
                    case TypeAncrage.SpawnJoueur: rayon = 13f; break;
                    case TypeAncrage.Pnj: rayon = 5f; break;
                    default:
                        rayon = a.Nom.StartsWith("poi_recolte_")
                            ? 5f : 6f;
                        break;
                }
                if (Vector2.Distance(p, new Vector2(
                        a.Position.x, a.Position.z)) < rayon)
                    return true;
            }
            // Positions de scène (packs décalés) aussi réservées.
            foreach (var a in AncragesScene())
                if ((a.Type == TypeAncrage.Monstre ||
                     a.Type == TypeAncrage.Boss) &&
                    Vector2.Distance(p, XZ(a.transform)) < 11f)
                    return true;
            if (_zone.Barrieres != null)
                foreach (var b in _zone.Barrieres)
                    if (Mathf.Abs(p.x - b.x) < b.z * 0.5f + 2f &&
                        Mathf.Abs(p.y - b.y) < b.w * 0.5f + 2f)
                        return true;
            return false;
        }

        // -----------------------------------------------------
        // Territoires : une espèce par pack (donnée + runtime
        // déjà alignés), packs décalés hors du chemin quand la
        // donnée schématique des branches les pose dessus
        // (mesuré : jusqu'à 0,0 m du chemin). Décalage
        // perpendiculaire déterministe vers 9 m, destination
        // validée (carte, place, autres packs, chemins) ;
        // idempotent (un pack à >= 5 m ne bouge plus).
        // -----------------------------------------------------
        static int DecalerPacksHorsChemin()
        {
            int decales = 0;
            var ancrages = AncragesScene();
            foreach (var a in ancrages)
            {
                if (a.Type != TypeAncrage.Monstre) continue;
                if (SousDave(a.transform)) continue;
                var p = XZ(a.transform);
                if (DistanceChemins(p) >= 5f) continue;
                var proche = PointCheminProche(p, out var dirSeg);
                var perp = new Vector2(-dirSeg.y, dirSeg.x);
                // Côté actuel du chemin, sinon côté opposé à la
                // place (territoire loin du village).
                float cote = Vector2.Dot(p - proche, perp);
                if (Mathf.Abs(cote) < 0.5f)
                    cote = Vector2.Dot(p - _zone.PlazaCentre, perp);
                float signe = cote >= 0f ? 1f : -1f;
                bool place = false;
                // Candidats : perpendiculaire 7,5/9/11 m, décalés
                // le long du chemin au besoin (marais : rayons de
                // chemins, le 9 m pur tombait sur un autre pack
                // ou un portail, mesuré hors moteur).
                var candidats = new List<Vector2>();
                foreach (float dist in new[] { 7.5f, 9f, 11f })
                    foreach (float s in new[] { signe, -signe })
                        foreach (float along in new[] { 0f, 6f, -6f })
                            candidats.Add(proche + perp * (s * dist) +
                                          dirSeg * along);
                foreach (var cible in candidats)
                {
                    if (!DansCarte(cible, 8f)) continue;
                    if (DansPlace(cible, 4f)) continue;
                    if (DistanceChemins(cible) < 6f) continue;
                    bool tropPres = false;
                    foreach (var autre in ancrages)
                    {
                        if (autre == a) continue;
                        if (autre.Type != TypeAncrage.Monstre &&
                            autre.Type != TypeAncrage.Boss &&
                            autre.Type != TypeAncrage.Portail)
                            continue;
                        if (Vector2.Distance(cible,
                                XZ(autre.transform)) < 12f)
                            tropPres = true;
                    }
                    if (tropPres) continue;
                    a.transform.position = new Vector3(
                        cible.x, Sol(cible.x, cible.y), cible.y);
                    EnregistrerModifications(a.gameObject);
                    Debug.Log("[Blueprint lot B] Pack " + a.Nom +
                        " (" + EspecePack(a.Note) + ") décalé " +
                        "hors chemin : (" + p.x.ToString("0") +
                        "," + p.y.ToString("0") + ") -> (" +
                        cible.x.ToString("0") + "," +
                        cible.y.ToString("0") + "). Donnée " +
                        "DonneesMondeT4 inchangée : un rebuild " +
                        "T4 reposerait l'ancrage d'origine.");
                    decales++;
                    place = true;
                    break;
                }
                if (!place)
                    Debug.LogWarning("[Blueprint lot B] Pack " +
                        a.Nom + " sur le chemin mais aucune " +
                        "destination valide : laissé tel " +
                        "quel, nommé pour correction de donnée.");
            }
            return decales;
        }

        // Espèce entre parenthèses dans la note (« Loup (loup)
        // niv. 24… »), même lecture que DirecteurCombatT4.
        static string EspecePack(string note)
        {
            if (string.IsNullOrEmpty(note)) return "?";
            int i = note.IndexOf('(');
            int j = note.IndexOf(')');
            if (i >= 0 && j > i + 1)
                return note.Substring(i + 1, j - i - 1);
            return "?";
        }

        // -----------------------------------------------------
        // Pose d'un prefab existant : échelle uniforme vers la
        // hauteur cible (0 = native), empreinte bornée 6,5 m,
        // rotation d'origine préservée (baked X-90), ancrage au
        // point de terrain le plus bas sous l'empreinte,
        // rigidbody retiré, ombres coupées sous 4 m / horizon,
        // flags statiques en OR, overrides enregistrés.
        // Dalles Block/Square/Tile interdites (leçon Z1 v4,
        // toutes variantes Moss/Rock/Snow).
        // -----------------------------------------------------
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
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f) *
                                    prefab.transform.rotation;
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
                // Mountain_L : tuile large et basse, largeur
                // bornée en proportion de la hauteur demandée,
                // jamais d'écrasement.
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
            // Jamais d'enableInstancing sur les matériaux
            // partagés du prefab (mutation d'asset globale) ;
            // seuls les clones de teinte du lot l'ont.
            foreach (var l in go.GetComponentsInChildren<Light>(true))
                l.shadows = LightShadows.None;
            if (horizon)
                foreach (var c in go.GetComponentsInChildren<Collider>(true))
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

        // Bounds mesh LOD0 seulement (particules/LOD secondaires
        // faussaient l'ancrage en Z1).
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

        static bool EstBatiment(Transform t)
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

        static int FigerGrossesStructuresLotB()
        {
            int figes = 0;
            foreach (var rb in Object.FindObjectsByType<Rigidbody>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (rb.isKinematic) continue;
                if (SousDave(rb.transform)) continue;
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

        // Recoloration par clones de matériaux partagés par
        // teinte (aucun matériau d'origine modifié, batching et
        // instancing préservés, leçon Z1 v6).
        static readonly Dictionary<string, Material> _teintes =
            new Dictionary<string, Material>();
        static void Teinter(GameObject go, Color teinte)
        {
            if (go == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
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
                        clone.name = mats[i].name + " (teinte lot B)";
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
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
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

        // -----------------------------------------------------
        // Perf / pop-in (recette Z1 v11) : lumières locales sans
        // ombres, directionnelle Soft, cast coupé horizon et
        // petits props, LOD cull final 0,15 % écran crossfade
        // enregistré, terrain détails/arbres 240 m, caméras far
        // 450 m sans occlusion (aucun bake validé), asset URP
        // lu et nommé sans mutation.
        // -----------------------------------------------------
        static void PerfSceneLotB()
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
                        !EstBatiment(r.transform))) &&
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
            Debug.Log("[Blueprint lot B] Perf " + _carte.Scene +
                " : " + points + " lumière(s) locale(s) " +
                "passée(s) en LightShadows.None. " + urpLu +
                ". " + AffichageCarteCompleteLotB());
        }

        static string AffichageCarteCompleteLotB()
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
                Debug.LogWarning("[Blueprint lot B] LOD encore " +
                    "culled au-dessus de 0,4 % après retune : " +
                    string.Join(", ", lodRestants));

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
                " restant(s) >0,4 % relu(s), " + lodDaveIgnores +
                " groupe(s) Dave* intact(s)), terrain " +
                "détails/arbres 240 m, " + cameras +
                " caméra(s) far 450 m sans occlusion ni cull " +
                "par layer, " + skinned +
                " skinned bounds toujours actifs.";
        }
    }
}
