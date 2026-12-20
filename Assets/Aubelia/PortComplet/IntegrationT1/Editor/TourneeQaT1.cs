// Aubelia Online — T1 Intégration, outil QA (2026-12-15).
// Menu Aubelia > T1 > QA tournée ville Abords captures : EN PLAY
// SEULEMENT, séquence automatique de points de vue ville + Abords
// (place sud/nord/est/ouest, rues auberge/forge/sud, porte sud des
// deux côtés, entrée/croisement/centre des Abords, packs, camp des
// maîtres, camp gobelins, pont, lisière, sortie forêt). À chaque
// point : téléportation propre du JoueurT1 via
// MoteurPhysiquePersonnage.Teleporter (CharacterController désactivé/
// réactivé par le moteur, vélocité remise à zéro — jamais de
// transform.position direct), orientation caméra via l'API publique
// CameraRig.CadrerYawInitial (snap pivot/yaw au frame suivant, preset
// pitch/distance/FOV du joueur inchangés), attente de stabilisation
// (au sol, vitesse faible, yaw caméra atteint, délai minimal), puis
// capture PNG au nom unique horodaté dans
// Captures/tournee-qa-AAAAMMJJ-HHMMSS/ (à la racine du projet, même
// convention que CaptureAubelia/UiAudioDemoBootstrap) + journal.txt
// (position cible/réelle, yaw demandé/réel, pitch, distance, fichier).
// À la fin (ou annulation) : joueur et caméra restaurés à leur état
// d'origine. Si Play s'arrête pendant la tournée, elle est annulée
// proprement (journal partiel conservé, rien à restaurer : la scène
// Play est détruite par Unity).
//
// Positions : ancrages PointAncrageMonde EN SCÈNE d'abord (les
// placements de Dave font foi), repli sur les données
// DonneesAncragesT1 / AncragesIntegrationT1 si l'ancrage est absent.
// Points packs décalés de ~10-12 m du centre du pack : hors rayon
// d'aggro maximal T1 (gobelin 8,5 m, pack en anneau de 2,2 m) pour
// ne pas déclencher de combat pendant la tournée.
// Outil QA editor-only : aucun design, aucun asset, aucune écriture
// dans la scène. Unity absent de la VM : jamais exécuté ici, verdict
// Play sur le PC de Dave.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.Personnage;
using Aubelia.PortComplet.IntegrationArt;
using Aubelia.Physique;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T1;

namespace Aubelia.PortComplet.IntegrationT1.Editor
{
    public static class TourneeQaT1
    {
        // Un point de vue : où poser le joueur, vers quoi regarder.
        // Ancrage + décalage (repli = position monde si ancrage absent) ;
        // le regard vise un second ancrage (ou une position monde), le
        // yaw caméra en est déduit — cadrage garanti même si Dave a
        // déplacé l'ancrage dans l'éditeur.
        sealed class PointDeVue
        {
            public string Slug;
            public string Ancrage;        // null = RepliPos directement
            public Vector3 Decalage;
            public Vector3 RepliPos;
            public string AncrageRegard;  // null = RegardPos directement
            public Vector3 DecalageRegard;
            public Vector3 RegardPos;
            public string Note;
        }

        static PointDeVue P(string slug, string ancrage, Vector3 decalage,
                            Vector3 repli, string ancrageRegard,
                            Vector3 decalageRegard, Vector3 regard,
                            string note)
            => new PointDeVue
            {
                Slug = slug, Ancrage = ancrage, Decalage = decalage,
                RepliPos = repli, AncrageRegard = ancrageRegard,
                DecalageRegard = decalageRegard, RegardPos = regard,
                Note = note,
            };

        static Vector3 V(float x, float z) => new Vector3(x, 0f, z);

        // Ordre de tournée = progression ville -> porte sud -> Abords
        // nord -> sud (aucun aller-retour, comme la trame de quêtes).
        static readonly PointDeVue[] Points =
        {
            // --- Ville : place, 4 angles vers la fontaine ---
            P("01-place-sud-spawn", "spawn_joueur", V(0f, 0f), V(0.5f, -4.5f),
              "poi_fontaine", V(0f, 0f), DonneesAncragesT1.CentreFontaine,
              "spawn, fontaine entière dans le cadre (cadrage de référence)"),
            P("02-place-nord", "poi_fontaine", V(0f, 9f), V(-4.5f, 12f),
              "poi_fontaine", V(0f, 0f), DonneesAncragesT1.CentreFontaine,
              "bord nord de la place, regard sud sur fontaine + place"),
            P("03-place-est", "poi_fontaine", V(10f, 0f), V(5.5f, 3f),
              "poi_fontaine", V(0f, 0f), DonneesAncragesT1.CentreFontaine,
              "bord est (étals/marchand), regard ouest"),
            P("04-place-ouest", "poi_fontaine", V(-10f, 0f), V(-14.5f, 3f),
              "poi_fontaine", V(0f, 0f), DonneesAncragesT1.CentreFontaine,
              "bord ouest (aubergiste), regard est"),
            // --- Noms PNJ + enseignes dédiées (tranche 2026-12-16) ---
            P("04b-noms-pnj-place", null, V(0f, 0f), V(-8f, 5f),
              "pnj_aubergiste", V(0f, 0f),
              V(PlanVilleVasteT1.PnjAubergiste.x, PlanVilleVasteT1.PnjAubergiste.y),
              "nom PNJ lisible à ~10 m, fondu/occlusion noms"),
            // Lot 13 (tournée lot 12 : musée caméra dans le toit de
            // l'auberge, enseignes peu visibles) : joueur à 6,5 m
            // de l'enseigne/façade, angle <= 35° de la normale,
            // segment caméra (13,1 m derrière le joueur, preset
            // basse 15 m/29°) vérifié hors moteur à >= 6,2 m de
            // tout centre de bâtiment voisin, caméra dans
            // l'enceinte. Regard = enseigne/portail existant.
            P("04c-enseigne-forge", null, V(0f, 0f), V(-29.6f, -11.1f),
              null, V(0f, 0f),
              V(PlanVilleVasteT1.PortailForge.x, PlanVilleVasteT1.PortailForge.y),
              "enseigne forge à 6,5 m, caméra rue dégagée"),
            P("04d-enseigne-musee", null, V(0f, 0f), V(-32.0f, 18.4f),
              null, V(0f, 0f),
              V(PlanVilleVasteT1.PortailMusee.x, PlanVilleVasteT1.PortailMusee.y),
              "enseigne musée à 6,5 m, caméra hors toit auberge"),
            P("04e-enseigne-maison", null, V(0f, 0f), V(-26.4f, -15.6f),
              null, V(0f, 0f),
              V(PlanVilleVasteT1.PortailMaison.x, PlanVilleVasteT1.PortailMaison.y),
              "enseigne maison à 6,5 m, porte et allée libres"),
            P("04f-enseigne-bibliotheque", null, V(0f, 0f),
              V(-14.6f, 24.1f), null, V(0f, 0f), V(-19.1f, 28.8f),
              "enseigne bibliothèque à 6,5 m, façade Savoir"),
            P("04g-enseigne-cartographe", null, V(0f, 0f),
              V(-29.0f, 8.5f), null, V(0f, 0f), V(-35.2f, 10.6f),
              "enseigne cartographe à 6,5 m, façade Savoir"),
            P("04h-enseigne-boulangerie", null, V(0f, 0f),
              V(23.6f, 27.4f), null, V(0f, 0f), V(30.1f, 27.5f),
              "enseigne boulangerie à 6,5 m, façade nord-est"),
            P("04i-enseigne-marche", null, V(0f, 0f),
              V(18.5f, -12.6f), null, V(0f, 0f), V(24.3f, -9.7f),
              "enseigne marché à 6,5 m, front libre"),
            P("04j-enseigne-atelier-cuir", null, V(0f, 0f),
              V(-9.8f, -6.2f), null, V(0f, 0f), V(-13f, -11.8f),
              "enseigne atelier du cuir à 6,5 m, façade Artisans"),
            P("04k-enseigne-scierie", null, V(0f, 0f),
              V(-26.9f, -18.9f), null, V(0f, 0f), V(-29.9f, -24.6f),
              "enseigne scierie à 6,5 m, façade Artisans"),
            P("04l-enseigne-armurerie", null, V(0f, 0f),
              V(-7.4f, -22.6f), null, V(0f, 0f), V(-10.8f, -28.1f),
              "enseigne armurerie à 6,5 m, caméra rue ouverte"),
            P("04m-enseigne-ecuries", null, V(0f, 0f),
              V(11.5f, -13.8f), null, V(0f, 0f), V(15.9f, -18.6f),
              "enseigne écuries à 6,5 m, front couvert libre"),
            // --- Ville : rues ---
            P("05-rue-auberge", "porte_auberge", V(8f, -3f), V(-11.5f, 8f),
              "porte_auberge", V(0f, 0f),
              V(PlanVilleVasteT1.PortailAuberge.x, PlanVilleVasteT1.PortailAuberge.y),
              "rue ouest, regard sur le seuil de l'auberge"),
            P("06-rue-taverne", "porte_forge", V(-8f, -3f), V(11.5f, 8.2f),
              "porte_forge", V(0f, 0f),
              V(PlanVilleVasteT1.PortailTaverne.x, PlanVilleVasteT1.PortailTaverne.y),
              "rue est, regard sur le seuil forge/taverne"),
            P("07-rue-sud", null, V(0f, 0f), V(0f, -26f),
              "portail_abords", V(0f, 0f),
              V(PlanVilleVasteT1.PorteSud.x, PlanVilleVasteT1.PorteSud.y),
              "rue sud entre place et porte, regard sur la porte sud"),
            P("08-porte-sud-ville", "portail_abords", V(0f, 7f), V(0f, -38f),
              "portail_abords", V(0f, 0f),
              V(PlanVilleVasteT1.PorteSud.x, PlanVilleVasteT1.PorteSud.y),
              "porte sud forteresse côté ville, chemin continu sans rond, garde visible"),
            P("08b-rue-anneau-est", null, V(0f, 0f), V(37f, 2f),
              "poi_fontaine", V(0f, 0f), DonneesAncragesT1.CentreFontaine,
              "rue en anneau terre douce bord pierre discret, maisons intermédiaire, cours terre douce"),
            P("08c-porte-sud-exterieur", null, V(0f, 0f), V(0f, -52f),
              "portail_abords", V(0f, 0f),
              V(PlanVilleVasteT1.PorteSud.x, PlanVilleVasteT1.PorteSud.y),
              "forteresse vue des Abords, porte unique, aucun mur dans la rue"),
            // --- Abords : entrée, croisement, centre ---
            P("09-abords-entree", "spawn_depuis_ville", V(0f, 0f), V(0f, -63f),
              null, V(0f, 0f), DonneesAncragesT1.CentreAbords,
              "entrée nord des Abords, regard sud sur le champ"),
            P("10-abords-croisement", "poi_panneau_croisement", V(-4f, 4f),
              V(0f, -71f), "pnj_fermiere", V(0f, 0f), V(7f, -71f),
              "croisement nord : panneau, fermière, caisses"),
            P("11-abords-centre", null, V(0f, 0f),
              DonneesAncragesT1.CentreAbords,
              null, V(0f, 0f), V(0f, -128f),
              "centre dégagé (règle RO3), regard sud : camp ouest, " +
              "gobelins est en bord de cadre"),
            // --- Abords : packs (hors aggro, voir en-tête) ---
            P("12-pack-scarabees", "monstres_scarabees", V(-8f, 7f),
              V(9f, -70f), "monstres_scarabees", V(0f, 0f), V(17f, -77f),
              "pack nord-est scarabées, vu du nord-ouest"),
            P("13-pack-slimes", "monstres_slimes", V(8f, 7f), V(-12f, -86f),
              "monstres_slimes", V(0f, 0f), V(-20f, -93f),
              "pack ouest slimes, vu du nord-est"),
            P("14-pack-lapins", "monstres_lapins", V(-8f, 7f), V(11f, -92f),
              "monstres_lapins", V(0f, 0f), V(19f, -99f),
              "pack est lapins, vu du nord-ouest"),
            P("15-camp-maitres", "poi_camp_maitres", V(8f, 5f), V(-4f, -107f),
              "poi_camp_maitres", V(0f, 0f), V(-12f, -112f),
              "camp des quatre maîtres, vu de l'est"),
            P("16-camp-gobelins", "monstres_gobelins", V(-9f, 8f),
              V(15f, -119f), "monstres_gobelins", V(0f, 0f), V(24f, -127f),
              "camp gobelins sud-est, vu du nord-ouest (hors aggro 8,5 m)"),
            P("17-pack-loups", "monstres_loups", V(9f, 7f), V(-14f, -122f),
              "monstres_loups", V(0f, 0f), V(-23f, -129f),
              "pack loups sud-ouest, vu du nord-est"),
            // --- Abords : sud de la trame ---
            P("18-pont", "poi_pont_riviere", V(0f, 9f), V(2f, -123f),
              "poi_pont_riviere", V(0f, 0f), V(2f, -132f),
              "pont de planches sur le chemin sud, regard sud"),
            P("19-lisiere", "poi_lisiere_foret", V(-7f, 7f), V(5f, -135f),
              "poi_lisiere_foret", V(0f, 0f), V(12f, -142f),
              "lisière de la forêt sud-est, regard sud-est"),
            P("20-sortie-foret", "poi_entree_crypte", V(0f, 8f), V(2f, -137f),
              "portail_foret", V(0f, 0f), V(2f, -146f),
              "entrée Crypte d'attente + portail forêt, regard sud"),
        };

        const float DelaiMinStabilisation = 0.9f;  // s réelles min/point
        const float DelaiMaxStabilisation = 4f;    // capture quand même après
        const float DelaiMaxCapture = 6f;          // écriture PNG par Unity
        const float HauteurPose = 0.25f;           // au-dessus du sol détecté

        enum Phase { Stabilisation, Capture }

        static bool _enCours;
        static bool _attenteVille;
        static double _debutAttenteVille;
        static Phase _phase;
        static int _index;
        static double _debutPhase;      // EditorApplication.timeSinceStartup
        static string _dossier;         // Captures/tournee-qa-... absolu
        static string _fichierEnCours;  // PNG attendu (phase Capture)
        static long _tailleVue;         // stabilité d'écriture du PNG
        static JoueurT1 _joueur;
        static CameraRig _rig;
        static Vector3 _posOrigine;
        static Quaternion _rotOrigine;
        static float _yawOrigine;
        static bool _joueurEtaitActif;
        static Vector3 _ciblePoint;     // position demandée du point courant
        static float _yawPoint;         // yaw demandé du point courant
        static readonly List<string> _avertissements = new List<string>();

        [MenuItem("Aubelia/T1/QA tournée ville Abords captures")]
        static void Lancer()
        {
            if (_enCours || _attenteVille) return;
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[T1/QA tournée] Play seulement : lance " +
                    "la scène T1 en Play, puis relance ce menu.");
                return;
            }
            if (EditorApplication.isPaused)
            {
                Debug.LogWarning("[T1/QA tournée] Play est en pause : " +
                    "reprends la lecture avant la tournée.");
                return;
            }
            if (!SceneManager.GetActiveScene().name.Contains("Ville"))
            {
                // La sauvegarde peut rediriger Play vers forêt/falaises/
                // crypte même depuis T1VilleAbords. Arriver en ville par
                // le portail explicite, puis enchaîner la tournée seule.
                Debug.Log("[T1/QA tournée] Scène "
                    + SceneManager.GetActiveScene().name
                    + " : arrivée explicite en ville d'abord, tournée "
                    + "enchaînée automatiquement.");
                if (!PortailsInterieursArt.DemanderChargement(
                        "ville", "spawn_devant_taverne"))
                    return;
                _attenteVille = true;
                _debutAttenteVille = EditorApplication.timeSinceStartup;
                EditorApplication.update += TickAttenteVille;
                EditorApplication.playModeStateChanged += SurChangementPlay;
                return;
            }
            Demarrer();
        }

        static void TickAttenteVille()
        {
            double ecoule = EditorApplication.timeSinceStartup
                            - _debutAttenteVille;
            bool enVille = SceneManager.GetActiveScene().name
                               .Contains("Ville")
                && UnityEngine.Object.FindFirstObjectByType<JoueurT1>()
                   != null
                && UnityEngine.Object.FindFirstObjectByType<CameraRig>()
                   != null;
            if (!enVille && ecoule < 30.0
                && EditorApplication.isPlaying) return;
            EditorApplication.update -= TickAttenteVille;
            EditorApplication.playModeStateChanged -= SurChangementPlay;
            _attenteVille = false;
            if (!enVille)
            {
                Debug.LogError("[T1/QA tournée] ÉCHEC : ville/joueur "
                    + "introuvable après 30 s (scène "
                    + SceneManager.GetActiveScene().name + ").");
                return;
            }
            Demarrer();
        }

        static void Demarrer()
        {
            _joueur = UnityEngine.Object.FindFirstObjectByType<JoueurT1>();
            _rig = UnityEngine.Object.FindFirstObjectByType<CameraRig>();
            if (_joueur == null || _joueur.Moteur == null)
            {
                Debug.LogError("[T1/QA tournée] JoueurT1 introuvable en " +
                    "Play (scène T1 complète ? BootstrapT1Combat pose le " +
                    "joueur au Start) : tournée annulée.");
                return;
            }
            if (_rig == null)
            {
                Debug.LogError("[T1/QA tournée] CameraRig introuvable " +
                    "en Play : tournée annulée.");
                return;
            }

            string horodatage = DateTime.Now.ToString(
                "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            // Racine du projet = parent de Assets (convention Captures/).
            _dossier = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "Captures",
                "tournee-qa-" + horodatage));
            Directory.CreateDirectory(_dossier);

            _posOrigine = _joueur.transform.position;
            _rotOrigine = _joueur.transform.rotation;
            _yawOrigine = _rig.yawDeg;
            _joueurEtaitActif = _joueur.enabled;
            // Entrées joueur coupées pendant la tournée (pas de
            // déplacement/attaque parasite) ; le moteur physique et
            // l'animateur sprite restent actifs (gravité, pose idle).
            _joueur.enabled = false;

            Journaliser("Tournée QA ville + Abords — " +
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss",
                    CultureInfo.InvariantCulture) +
                " — " + Points.Length + " points, dossier " + _dossier);
            Journaliser("Origine joueur " + Fmt(_posOrigine) +
                ", yaw caméra " + Fmt(_yawOrigine) + "°, pitch " +
                Fmt(_rig.pitchDeg) + "°, distance " + Fmt(_rig.distance) +
                " m (preset du joueur conservé).");

            _enCours = true;
            _index = -1;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += SurChangementPlay;
            Debug.Log("[T1/QA tournée] Départ : " + Points.Length +
                " points de vue, captures dans " + _dossier);
            PointSuivant();
        }

        [MenuItem("Aubelia/T1/QA tournée ville Abords captures", true)]
        static bool ValiderLancer()
            => EditorApplication.isPlaying && !_enCours && !_attenteVille;

        [MenuItem("Aubelia/T1/QA tournée — annuler")]
        static void AnnulerMenu()
        {
            if (_attenteVille)
            {
                EditorApplication.update -= TickAttenteVille;
                EditorApplication.playModeStateChanged -= SurChangementPlay;
                _attenteVille = false;
                Debug.Log("[T1/QA tournée] Attente d'arrivée en ville "
                    + "annulée par le menu.");
                return;
            }
            if (_enCours) Terminer("annulée par le menu", restaurer: true);
        }

        [MenuItem("Aubelia/T1/QA tournée — annuler", true)]
        static bool ValiderAnnuler() => _enCours || _attenteVille;

        static void SurChangementPlay(PlayModeStateChange etat)
        {
            // Play s'arrête : la scène Play va être détruite, rien à
            // restaurer ; on coupe la machine à états et on garde le
            // journal partiel.
            if (etat == PlayModeStateChange.ExitingPlayMode
                && _attenteVille)
            {
                EditorApplication.update -= TickAttenteVille;
                EditorApplication.playModeStateChanged -= SurChangementPlay;
                _attenteVille = false;
                return;
            }
            if (etat == PlayModeStateChange.ExitingPlayMode && _enCours)
                Terminer("annulée : Play arrêté", restaurer: false);
        }

        static void Tick()
        {
            if (!_enCours) return;
            if (!EditorApplication.isPlaying || _joueur == null ||
                _rig == null)
            {
                Terminer("annulée : Play arrêté ou objets détruits",
                    restaurer: false);
                return;
            }
            double ecoule = EditorApplication.timeSinceStartup - _debutPhase;
            if (_phase == Phase.Stabilisation) TickStabilisation(ecoule);
            else TickCapture(ecoule);
        }

        static void PointSuivant()
        {
            _index++;
            if (_index >= Points.Length)
            {
                Terminer("terminée", restaurer: true);
                return;
            }
            var point = Points[_index];
            _avertissements.Clear();

            Vector3 pos = PositionAncrage(point.Ancrage, point.RepliPos)
                          + point.Decalage;
            Vector3 regard = PositionAncrage(point.AncrageRegard,
                                 point.RegardPos) + point.DecalageRegard;
            pos.y = HauteurSol(pos);
            _ciblePoint = pos;

            Vector3 dir = regard - pos; dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f)
            {
                _avertissements.Add("regard confondu avec la position, " +
                    "yaw conservé");
                _yawPoint = _rig.yawDeg;
                dir = Quaternion.Euler(0f, _yawPoint, 0f) * Vector3.forward;
            }
            else
            {
                dir.Normalize();
                // Convention CameraRig : yaw 0 = caméra au sud du joueur,
                // regard vers le nord (+Z) ; yaw = atan2(dx, dz).
                _yawPoint = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            }

            // Téléportation propre : le moteur désactive/réactive le
            // CharacterController et remet vélocité/impulsions à zéro.
            _joueur.Moteur.Teleporter(pos + Vector3.up * HauteurPose);
            _joueur.transform.rotation =
                Quaternion.LookRotation(dir, Vector3.up);
            if (_joueur.Anim != null)
            {
                _joueur.Anim.Moving = false;
                _joueur.Anim.VitesseHorizontale = 0f;
                _joueur.Anim.VitesseVerticale = 0f;
                _joueur.Anim.EnLAir = false;
                _joueur.Anim.FaceTowards(dir);
            }
            // API publique : snap yaw + pivot au prochain LateUpdate,
            // preset pitch/distance/FOV inchangés.
            _rig.CadrerYawInitial(_yawPoint);

            _phase = Phase.Stabilisation;
            _debutPhase = EditorApplication.timeSinceStartup;
            Debug.Log("[T1/QA tournée] " + (_index + 1) + "/" +
                Points.Length + " " + point.Slug + " -> " + Fmt(pos) +
                ", yaw " + Fmt(_yawPoint) + "°");
        }

        static void TickStabilisation(double ecoule)
        {
            bool delaiMin = ecoule >= DelaiMinStabilisation;
            bool auSol = _joueur.Moteur.AuSol;
            bool immobile = _joueur.Moteur.VitesseHorizontale < 0.35f;
            bool yawAtteint = Mathf.Abs(Mathf.DeltaAngle(
                _rig.yawDeg, _yawPoint)) < 1.5f;
            if (delaiMin && auSol && immobile && yawAtteint)
            {
                Capturer();
                return;
            }
            if (ecoule < DelaiMaxStabilisation) return;
            // Ne jamais bloquer la tournée : capture quand même, défaut
            // nommé au journal (pente, eau, collision caméra...).
            if (!auSol) _avertissements.Add("pas au sol après " +
                Fmt(DelaiMaxStabilisation) + " s (état " +
                _joueur.Moteur.Etat + ")");
            if (!immobile) _avertissements.Add("vitesse horizontale " +
                Fmt(_joueur.Moteur.VitesseHorizontale) + " m/s");
            if (!yawAtteint) _avertissements.Add("yaw caméra " +
                Fmt(_rig.yawDeg) + "° au lieu de " + Fmt(_yawPoint) + "°");
            Capturer();
        }

        static void Capturer()
        {
            var point = Points[_index];
            string nom = point.Slug + "-" + DateTime.Now.ToString(
                "HHmmss-fff", CultureInfo.InvariantCulture) + ".png";
            _fichierEnCours = Path.Combine(_dossier, nom);
            _tailleVue = -1;
            // Écriture asynchrone en fin de frame par Unity ; on attend
            // le fichier complet avant le point suivant.
            QaBatchSoir.CapturerPng(_fichierEnCours);
            _phase = Phase.Capture;
            _debutPhase = EditorApplication.timeSinceStartup;
        }

        static void TickCapture(double ecoule)
        {
            long taille = -1;
            try
            {
                var info = new FileInfo(_fichierEnCours);
                if (info.Exists) taille = info.Length;
            }
            catch (IOException) { /* fichier en cours d'écriture */ }

            // Complet = taille > 0 et stable entre deux ticks espacés.
            if (taille > 0 && taille == _tailleVue && ecoule > 0.3)
            {
                JournaliserPoint(Path.GetFileName(_fichierEnCours));
                PointSuivant();
                return;
            }
            if (taille > 0) _tailleVue = taille;
            if (ecoule < DelaiMaxCapture) return;
            _avertissements.Add("PNG non confirmé après " +
                Fmt(DelaiMaxCapture) + " s : " + _fichierEnCours);
            JournaliserPoint(Path.GetFileName(_fichierEnCours) +
                " (non confirmé)");
            PointSuivant();
        }

        static void JournaliserPoint(string fichier)
        {
            var point = Points[_index];
            Vector3 reelle = _joueur.transform.position;
            float ecart = Vector2.Distance(
                new Vector2(reelle.x, reelle.z),
                new Vector2(_ciblePoint.x, _ciblePoint.z));
            if (ecart > 1.5f)
                _avertissements.Add("position réelle écartée de " +
                    Fmt(ecart) + " m de la cible (collision/pente ?)");
            string ligne = (_index + 1).ToString("00",
                    CultureInfo.InvariantCulture) + " " + point.Slug +
                " | cible " + Fmt(_ciblePoint) +
                " | réelle " + Fmt(reelle) +
                " | yaw demandé " + Fmt(_yawPoint) + "° réel " +
                Fmt(_rig.yawDeg) + "°" +
                " | pitch " + Fmt(_rig.pitchDeg) + "° distance " +
                Fmt(_rig.distance) + " m" +
                " | " + fichier +
                " | " + point.Note +
                (_avertissements.Count > 0
                    ? " | AVERTISSEMENTS : " +
                      string.Join(" ; ", _avertissements)
                    : "");
            Journaliser(ligne);
            Debug.Log("[T1/QA tournée] Capture " + ligne);
        }

        static void Terminer(string raison, bool restaurer)
        {
            if (!_enCours) return;
            _enCours = false;
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= SurChangementPlay;

            if (restaurer && _joueur != null && _rig != null &&
                EditorApplication.isPlaying)
            {
                _joueur.Moteur.Teleporter(_posOrigine);
                _joueur.transform.rotation = _rotOrigine;
                _rig.CadrerYawInitial(_yawOrigine);
                _joueur.enabled = _joueurEtaitActif;
            }
            Journaliser("Tournée " + raison + " après " +
                Math.Max(0, _index) + " point(s) commencé(s). Dossier : " +
                _dossier);
            Debug.Log("[T1/QA tournée] " + raison + ". Captures + " +
                "journal.txt dans " + _dossier +
                (restaurer ? " ; joueur et caméra restaurés." : "."));
            _joueur = null;
            _rig = null;
        }

        // Ancrage en scène d'abord (placements de Dave), sinon données
        // T1 (Monde puis Intégration), sinon repli du point.
        static Vector3 PositionAncrage(string nom, Vector3 repli)
        {
            if (string.IsNullOrEmpty(nom)) return repli;
            foreach (var a in UnityEngine.Object
                         .FindObjectsByType<PointAncrageMonde>(
                             FindObjectsSortMode.None))
                if (a.Nom == nom) return a.transform.position;
            return AncragesIntegrationT1.Position(nom, repli);
        }

        // Sol sous le point : raycast descendant en ignorant les
        // colliders du joueur et les triggers (portails, zones).
        static float HauteurSol(Vector3 pos)
        {
            var hits = Physics.RaycastAll(pos + Vector3.up * 30f,
                Vector3.down, 80f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            float meilleurSol = float.NegativeInfinity;
            float meilleur = float.NegativeInfinity;
            foreach (var hit in hits)
            {
                Transform t = hit.collider.transform;
                if (_joueur != null &&
                    (t == _joueur.transform ||
                     t.IsChildOf(_joueur.transform)))
                    continue;
                string nom = hit.collider.gameObject.name;
                bool sol = hit.collider is TerrainCollider
                    || nom.IndexOf("Sol", StringComparison.OrdinalIgnoreCase) >= 0
                    || nom.IndexOf("Terrain", StringComparison.OrdinalIgnoreCase) >= 0
                    || nom.IndexOf("Prairie", StringComparison.OrdinalIgnoreCase) >= 0
                    || nom.IndexOf("Cour ", StringComparison.OrdinalIgnoreCase) >= 0
                    || nom.IndexOf("Rue ", StringComparison.OrdinalIgnoreCase) >= 0
                    || nom.IndexOf("Allée ", StringComparison.OrdinalIgnoreCase) >= 0
                    || nom.IndexOf("Dalle", StringComparison.OrdinalIgnoreCase) >= 0;
                // Terrain/sols nommés d'abord, même au-dessus de y=2 :
                // le marché de l'Est tombait à y=-108 parce que son
                // sol réel dépassait l'ancien plafond pos.y+2
                // (tournée 2026-12-16 07:13).
                if (sol && hit.point.y <= pos.y + 8f
                    && hit.point.y > meilleurSol)
                    meilleurSol = hit.point.y;
                // Repli historique : sol le plus haut sous le point
                // de pose (toit/prop haut écarté par pos.y + 2 m).
                if (hit.point.y <= pos.y + 2f && hit.point.y > meilleur)
                    meilleur = hit.point.y;
            }
            if (!float.IsNegativeInfinity(meilleurSol))
                return meilleurSol;
            return float.IsNegativeInfinity(meilleur) ? pos.y : meilleur;
        }

        static void Journaliser(string ligne)
        {
            try
            {
                File.AppendAllText(Path.Combine(_dossier, "journal.txt"),
                    ligne + Environment.NewLine);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[T1/QA tournée] Journal illisible : " +
                    e.Message);
            }
        }

        static string Fmt(Vector3 v)
            => "(" + Fmt(v.x) + ", " + Fmt(v.y) + ", " + Fmt(v.z) + ")";

        static string Fmt(float f)
            => f.ToString("0.00", CultureInfo.InvariantCulture);
    }
}
