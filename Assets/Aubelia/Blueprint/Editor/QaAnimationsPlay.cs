// Aubelia Online — QA animations en Play, automatisée (2026-12-17).
//
// Demande de Dave : tester AVANT envoi, en vrai Play, jambes
// normales, marche continue sans arrêt pendant l'attaque, attaque
// normale. Le turntable ne prouve rien de tout ça : cet outil joue
// la séquence dans le jeu, caméra cadrée sur le joueur en profil
// (jambes lisibles), captures PNG + journal chiffré à l'appui.
//
// Menu : Aubelia/QA/Animations Play captures
// Méthode publique (batchmode possible, sans -quit, l'outil sort
// de Play puis quitte Unity avec 0 = OK, 1 = échecs, 2 = refus) :
//   Unity -batchmode -projectPath <proj> -executeMethod
//     Aubelia.Blueprint.Editor.QaAnimationsPlay.Lancer
//
// Déroulement : ouvre Assets/Scenes/PortComplet/T1VilleAbords.unity,
// entre en Play, puis ATTEND la fin de la continuité de sauvegarde :
// scène + joueur + rig + animator inchangés, joueur au sol et
// immobile pendant 3 s continues (Play réel du 2026-12-17 15 h 17 :
// la continuité a chargé Val de Givre et recréé le joueur APRÈS
// l'ancienne installation immédiate ; l'arène fixe (-22,-105) y
// tombait dans le vide jusqu'à y=-23, rescue au spawn, trajectoire
// dans les arbres/props, captures illisibles). L'arène est ensuite
// CHERCHÉE dans la scène réellement chargée, autour du joueur
// stabilisé : raycasts sol plat/continu (largeur ±1,05 m), couloir
// joueur et couloir caméra sans obstacle, hors packs/aggro et
// portails, surface non glissante de préférence ; couloir ~46 m
// utilisables en une trajectoire (est préféré), sinon couloir
// >= 19 m avec réinstallation au départ entre chaque phase, sinon
// échec nommé sans téléportation. Caméra QA propre : CameraRig
// désactivé pendant la QA (restauré à la sortie), caméra posée par
// le harnais à 5,6 m, pitch 26°, profil strict en déplacement et
// trois-quarts avant (-28°) à l'idle/arrêt/incantation, personnage
// entier bottes visibles, aucune collision caméra qui zoome dans
// la tête (combo2/3 du 15 h 17). Séquence : idle 2 s, marche,
// course, combo attaque x3 EN AVANÇANT après élan (clics espacés
// de 0,95 s, recharge attaque de base 0,9 s), attaque à l'arrêt,
// saut en avançant avec Espace TENU jusqu'après le sommet (saut
// variable : l'impulsion 2 frames du 15 h 17 coupait la montée,
// hauteur mesurée 0,44 m), incantation prouvée (injection Digit
// répétée avec relâchements, puis API publique nommée
// JoueurT1.LancerSortBarre si l'injection reste sans effet —
// petit_soin jamais vu le 15 h 17 malgré Digit1 — avec SP/recharge
// journalisés avant/après, captures incantation + résolution).
// Captures PNG horodatées noms uniques dans
// Captures/qa-animations-<AAAAMMJJ-HHMMSS>/ (racine du projet,
// même convention que TourneeQaT1/QaP0AnimationsVille) via
// ScreenCapture.CaptureScreenshot ; en batchmode seulement,
// ScreenCapture n'écrit rien (prouvé par QaBatchSoir le
// 2026-12-16), repli rendu Camera.main -> RenderTexture 1920x1080
// nommé au journal. Journal.txt : état Animator (courant +
// transition), paramètre Vitesse, Moving/Attacking du
// DirectionalSpriteAnimator, vitesse moteur réelle, positions
// pieds/bassin/mains relatives au joueur (os Humanoid si avatar
// humain, sinon os cherchés par nom sous RacineSculptee), mesures
// par phase et BILAN avec échecs nommés (vitesse minimale et
// temps arrêté pendant le combo, écart maximal des pieds en
// marche/course, hauteur de saut, états Attaque/Attaque2/
// Attaque3 vus ou non).
//
// Pilotage, aucun faux : clavier + souris VIRTUELS du vrai Input
// System (InputSystem.AddDevice<Keyboard/Mouse> +
// QueueStateEvent), donc EntreesAubelia -> JoueurT1.Update ->
// MoteurPhysiquePersonnage -> DirectionalSpriteAnimator ->
// PresentationSculptee, exactement le chemin du joueur (caméra
// profil orientée pour que D avance le long du couloir validé,
// est préféré ; Shift course ; clic gauche attaque de base,
// Espace TENU jusqu'après le sommet du saut ; touche 1-5 sort en
// tentatives tenues/relâchées). Ne pas toucher au vrai
// clavier/souris pendant la QA : un événement réel reprendrait
// Keyboard.current. Si l'injection ne fait pas bouger le joueur
// (vitesse < 0,8 m/s après 0,6 s de marche), repli NOMMÉ au
// journal et au bilan : API moteur existante
// (MoteurPhysiquePersonnage.DefinirIntention + JoueurT1.
// AttaqueBase/LancerSortBarre publics, JoueurT1 désactivé pour
// ne pas écraser l'intention puis réactivé pour l'incantation,
// queue de JoueurT1.Deplacement reproduite : blocage incantation
// seulement, marche continue pendant l'attaque).
//
// Sauvegarde : cet outil n'écrit ni scène, ni sauvegarde, ni
// réglage (AppliquerPreset jamais appelé, progression du
// personnage jamais modifiée, aucun portail forcé : si la
// continuité redirige Play hors T1VilleAbords — Val de Givre le
// 2026-12-17 — la QA accepte la scène réellement chargée et y
// cherche son arène, sans chargement forcé). Sur le PC, le
// protocole QA garde en plus la sauvegarde en lecture seule.
// Échecs jambes nommés : pied sous -0,15 m rel. joueur, bassin
// d'attaque sous 0,65 m, foulée/jambe figée en locomotion
// (trajet des pieds + plus long gel mesurés), en plus des seuils
// vitesse/combo/saut/incantation existants.
// Sortie Play propre en fin de séquence, d'annulation (menu
// Aubelia/QA/Animations Play — annuler) ou d'échec ; appareils
// virtuels retirés avant la sortie. Unity absent de la VM :
// jamais exécuté ici, verdict Play sur le PC de Dave.
//
// Robustesse joueur recréé (2026-12-17, Play PC : après 2
// captures idle, MissingReferenceException JoueurT1 détruit à
// ResumerPhase, répétée en boucle à chaque tick éditeur car la
// phase ne changeait jamais) : références re-trouvées et
// vérifiées (== null Unity) à CHAQUE tick, joueur remplacé =
// réinstallation complète de la séquence (arène/caméra), absence
// > 15 s = abandon propre nommé, Tick protégé : une
// MissingReferenceException force une re-recherche (max 3),
// toute autre exception termine proprement. Jamais de boucle.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Aubelia.Personnage;
using Aubelia.Personnage3D.Sculpte;
using Aubelia.Physique;
using Aubelia.PortComplet.Gameplay;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Gameplay.T3Combat;

namespace Aubelia.Blueprint.Editor
{
    [InitializeOnLoad]
    public static class QaAnimationsPlay
    {
        const string CheminScene =
            "Assets/Scenes/PortComplet/T1VilleAbords.unity";
        const string CleActif = "QaAnimationsPlayActif";
        const string CleDossier = "QaAnimationsPlayDossier";
        const float DelaiMaxAttenteJoueur = 60f;   // s en Play
        const float DelaiMaxEntreePlay = 90f;      // s depuis Lancer
        const float DelaiMaxSequence = 240f;       // garde-fou global
        const float DelaiMaxAbsenceJoueur = 15f;   // s, après install.
        const int MaxRecreationsJoueur = 3;
        const int MaxExceptionsRecuperables = 3;
        // Stabilité avant installation : la continuité de
        // sauvegarde peut charger une autre scène et recréer le
        // joueur après l'entrée en Play (prouvé 2026-12-17
        // 15 h 17). Aucune installation tant que scène/joueur/
        // rig/animator n'ont pas tenu, joueur au sol immobile,
        // pendant cette durée continue.
        const float DureeStabiliteRequise = 3.0f;
        // Arène cherchée dans la scène réellement chargée (plus
        // aucune coordonnée fixe : (-22,-105) est un trou dans
        // Val de Givre). Longueurs utilisables après marge de
        // fin de couloir : trajectoire unique ~46 m, sinon
        // réinstallation entre phases dès 19 m.
        const float LongueurCouloirCherchee = 48f;
        const float LongueurTrajectoireUnique = 44f;
        const float LongueurMinReinstallation = 19f;
        // Caméra QA : 5,6 m, pitch 26°, cible à 0,95 m — tête et
        // bottes dans le cadre avec marge, jambes lisibles.
        const float DistanceCameraQa = 5.6f;
        const float PitchCameraQaDeg = 26f;
        const float HauteurCibleCameraQa = 0.95f;
        const float DecalageTroisQuartsDeg = -28f;

        enum Phase
        {
            Aucune, AttenteJoueur, Installation, Repositionnement,
            Idle, Marche, Course, ComboAvancant, AttaqueArret,
            Saut, Incantation, FinAttente,
        }

        // Couloir candidat évalué par raycasts dans la scène
        // réellement chargée (voir ChercherArene).
        sealed class Couloir
        {
            public Vector3 Depart;       // sol au départ
            public Vector3 Direction;    // unitaire XZ
            public float LongueurValide; // m depuis le départ
            public float Score;
            public float FacteurVitesse = 1f; // surface dominante
            public string SurfaceDominante = "?";
            public string ObstacleFin = "couloir complet";
        }

        // Mesures d'une phase : preuves chiffrées du bilan.
        sealed class Mesures
        {
            public Vector3 PosDepart;
            public float VitesseMin = float.MaxValue;
            public float VitesseMax;
            public float TempsArret;        // s sous 0,35 m/s
            public float EcartPiedsMax;     // m, horizontal
            public float PiedYMin = float.MaxValue; // rel. joueur
            public float BassinYMin = float.MaxValue;
            public float BassinYMax;
            public float HauteurMax;        // posY - posY départ
            public bool MovingVu;
            public bool AttackingVu;
            public bool EnLAirVu;
            // Jambe figée : trajet cumulé des pieds rel. joueur
            // et plus long intervalle sans mouvement des pieds
            // pendant que le personnage avance (poses identiques
            // échantillon après échantillon le 2026-12-17).
            public float TrajetPieds;
            public float TempsPiedsFiges;
            public float TempsPiedsFigesMax;
            public Vector3 DernierPiedGRel;
            public Vector3 DernierPiedDRel;
            public bool PiedsEchantillonnes;
            public int DernierFramePieds = -1;
            public readonly HashSet<string> EtatsVus =
                new HashSet<string>();
        }

        static bool _branche;
        static Phase _phase = Phase.Aucune;
        static double _debutLancer;       // timeSinceStartup
        static double _debutPhase;
        static double _debutPlayVu;       // 0 = Play pas encore vu
        static double _dernierEchantillonJournal;
        static double _dernierTick;
        static string _dossier;
        static JoueurT1 _joueur;
        static CameraRig _rig;
        static PresentationSculptee _pres;
        static Animator _animator;
        static bool _aParamVitesse;
        static Transform _piedG, _piedD, _bassin, _mainG, _mainD;
        static float _solAreneY;
        // Stabilité continuité/scène avant installation.
        static string _signatureStabilite = "";
        static double _debutStabilite;
        static Vector3 _ancreStabilite;
        static double _dernierJournalAttente;
        // Arène validée dans la scène réellement chargée.
        static string _sceneArene = "";
        static Vector3 _departArene;
        static Vector3 _directionArene = Vector3.right;
        static Vector3 _avantProfilCamera = Vector3.forward;
        static float _longueurArene;
        static bool _reinstallerEntrePhases;
        static float _facteurVitesseArene = 1f;
        static Phase _phaseApresReposition = Phase.Idle;
        static bool _repositionTeleportFait;
        static double _teleportQaJusqua;
        static Vector3 _posPrecedente;
        static bool _posPrecedenteValide;
        // Caméra QA propre (rig désactivé pendant la QA).
        static Camera _cameraQa;
        static bool _rigEtaitActif = true;
        static bool _cameraQaPrise;
        static float _fovOrigineCamera = 45f;
        static float _decalageYawCamera;
        static float _decalageYawCible;
        static double _dernierSolEchantillon;
        static float _solSousJoueurY;
        static bool _solSousJoueurValide;
        static Keyboard _clavierVirtuel;
        static Mouse _sourisVirtuelle;
        static bool _repliApi;
        static string _modePilotage = "injection Input System";
        static readonly HashSet<Key> _touchesTenues = new HashSet<Key>();
        static int _clicFramesRestantes;
        static int _dernierFrameQueue = -1;
        static Vector3 _intentionRepli = Vector3.zero;
        static bool _courirRepli;
        static bool _sautRepli;
        static Mesures _mesures = new Mesures();
        static Mesures _mesuresCombo;
        static readonly List<string> _echecs = new List<string>();
        static readonly List<string> _avertissements =
            new List<string>();
        static readonly HashSet<string> _capturesFaites =
            new HashSet<string>();
        static readonly List<string> _fichiersCaptures =
            new List<string>();
        static bool _clicCombo1, _clicCombo2, _clicCombo3;
        static bool _clicArretFait;
        static double _tClicArret;
        // Preuve de clic : Attacking vu après le clic, sinon
        // re-clic borné journalisé (jamais supposé).
        static bool _clicPreuveEnAttente;
        static bool _attaquePreuveVue;
        static double _tClicPreuve;
        static int _retriesClic;
        static bool _sautDeclenche;
        static bool _sautTenu;          // Espace tenu jusqu'au sommet
        static bool _sautEnAirVu;
        static bool _sautSommetVu;
        static double _tSaut;
        static int _toucheSort;
        static string _slugSort;
        static float _incantationSort;
        static int _coutSort;
        static float _rechargeSort;
        static bool _sortDeclenche;
        static double _tSort;           // début des tentatives
        static double _tSortProuve;     // incantation réellement vue
        static bool _incantationVue;
        static bool _resolutionVue;
        static Key? _toucheSortTenue;
        static int _tentativesSort;
        static double _tTentativeSort;
        static int _frameProchaineTentativeSort;
        static bool _sortApiEssayee;
        static string _barreExtension;
        static int _spAvantSort;
        static float _rechargeAvantSort;
        static string _dernierEtatJournal = "";
        static bool _installationFaite;
        static bool _reinstallationEnAttente;
        static bool _terminaisonEnCours;
        static double _debutAbsenceJoueur; // 0 = présent
        static double _dernierEssaiOs;
        static int _idJoueur, _idRig, _idPres, _idAnimator;
        static int _recreationsJoueur;
        static int _exceptionsRecuperables;

        static QaAnimationsPlay()
        {
            Brancher();
        }

        static void Brancher()
        {
            if (_branche) return;
            _branche = true;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += SurChangementPlay;
        }

        [MenuItem("Aubelia/QA/Animations Play captures")]
        public static void Lancer()
        {
            Brancher();
            if (SessionState.GetBool(CleActif, false))
            {
                Debug.LogWarning("[QA animations] Déjà en cours, " +
                    "relance ignorée (menu Annuler pour arrêter).");
                return;
            }
            string horodatage = DateTime.Now.ToString(
                "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string racine = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "Captures"));
            _dossier = Path.Combine(racine,
                "qa-animations-" + horodatage);
            // Nom unique même en relance dans la même seconde.
            int suffixe = 1;
            while (Directory.Exists(_dossier))
                _dossier = Path.Combine(racine, "qa-animations-" +
                    horodatage + "-" + (++suffixe).ToString(
                        CultureInfo.InvariantCulture));
            Directory.CreateDirectory(_dossier);
            SessionState.SetString(CleDossier, _dossier);
            SessionState.SetBool(CleActif, true);
            InitialiserRuntime();
            _debutLancer = EditorApplication.timeSinceStartup;
            Journal("QA animations Play — " + DateTime.Now.ToString(
                "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) +
                " — dossier " + _dossier);
            Journal("Pilotage : clavier/souris virtuels Input System " +
                "(vrai chemin EntreesAubelia -> JoueurT1). Ne pas " +
                "toucher au vrai clavier/souris, garder Unity au " +
                "premier plan pendant la séquence.");
            Journal("Sauvegarde/scène/réglages : aucune écriture " +
                "par cet outil (lecture seule côté PC en plus).");

            if (EditorApplication.isPlaying)
            {
                Journal("Déjà en Play (scène " +
                    SceneManager.GetActiveScene().name +
                    ") : séquence dans ce Play, sortie Play à la fin.");
                _phase = Phase.AttenteJoueur;
                _debutPhase = _debutLancer;
                return;
            }
            if (EditorApplication.isPaused)
                EditorApplication.isPaused = false;
            var sceneActive = SceneManager.GetActiveScene();
            if (sceneActive.isDirty)
            {
                if (Application.isBatchMode)
                {
                    Echec("refus batchmode : scène active dirty (" +
                        sceneActive.name + "), rien n'est jeté");
                    Terminer("refusée : scène dirty en batchmode", 2);
                    return;
                }
                if (!EditorSceneManager
                        .SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    Echec("annulée : sauvegarde de la scène " +
                        "courante refusée par l'utilisateur");
                    Terminer("annulée avant ouverture de scène", 1);
                    return;
                }
            }
            Journal("Ouverture " + CheminScene + " puis Play.");
            EditorSceneManager.OpenScene(CheminScene);
            _phase = Phase.AttenteJoueur;
            _debutPhase = EditorApplication.timeSinceStartup;
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("Aubelia/QA/Animations Play captures", true)]
        static bool ValiderLancer()
            => !SessionState.GetBool(CleActif, false);

        [MenuItem("Aubelia/QA/Animations Play — annuler")]
        public static void Annuler()
        {
            if (!SessionState.GetBool(CleActif, false)) return;
            Echec("annulée par le menu");
            Terminer("annulée par le menu", 1);
        }

        [MenuItem("Aubelia/QA/Animations Play — annuler", true)]
        static bool ValiderAnnuler()
            => SessionState.GetBool(CleActif, false);

        static void InitialiserRuntime()
        {
            _phase = Phase.Aucune;
            _debutPlayVu = 0;
            _dernierEchantillonJournal = 0;
            _dernierTick = EditorApplication.timeSinceStartup;
            _joueur = null; _rig = null; _pres = null;
            _animator = null; _aParamVitesse = false;
            _piedG = _piedD = _bassin = _mainG = _mainD = null;
            _signatureStabilite = "";
            _debutStabilite = 0;
            _ancreStabilite = Vector3.zero;
            _dernierJournalAttente = 0;
            _sceneArene = "";
            _departArene = Vector3.zero;
            _directionArene = Vector3.right;
            _avantProfilCamera = Vector3.forward;
            _longueurArene = 0f;
            _reinstallerEntrePhases = false;
            _facteurVitesseArene = 1f;
            _phaseApresReposition = Phase.Idle;
            _repositionTeleportFait = false;
            _teleportQaJusqua = 0;
            _posPrecedenteValide = false;
            _cameraQa = null;
            _cameraQaPrise = false;
            _decalageYawCamera = 0f;
            _decalageYawCible = 0f;
            _dernierSolEchantillon = 0;
            _solSousJoueurValide = false;
            _clavierVirtuel = null; _sourisVirtuelle = null;
            _repliApi = false;
            _modePilotage = "injection Input System";
            _touchesTenues.Clear();
            _clicFramesRestantes = 0;
            _dernierFrameQueue = -1;
            _intentionRepli = Vector3.zero;
            _courirRepli = false; _sautRepli = false;
            _mesures = new Mesures();
            _mesuresCombo = null;
            _echecs.Clear();
            _avertissements.Clear();
            _capturesFaites.Clear();
            _fichiersCaptures.Clear();
            _clicCombo1 = _clicCombo2 = _clicCombo3 = false;
            _clicArretFait = false;
            _clicPreuveEnAttente = false;
            _attaquePreuveVue = false;
            _retriesClic = 0;
            _sautDeclenche = false;
            _sautTenu = false;
            _sautEnAirVu = false;
            _sautSommetVu = false;
            _toucheSort = 0; _slugSort = null;
            _incantationSort = 0f;
            _coutSort = 0;
            _rechargeSort = 0f;
            _sortDeclenche = false;
            _tSortProuve = 0;
            _incantationVue = false;
            _resolutionVue = false;
            _toucheSortTenue = null;
            _tentativesSort = 0;
            _frameProchaineTentativeSort = 0;
            _sortApiEssayee = false;
            _dernierEtatJournal = "";
            _installationFaite = false;
            _reinstallationEnAttente = false;
            _terminaisonEnCours = false;
            _debutAbsenceJoueur = 0;
            _dernierEssaiOs = 0;
            _idJoueur = _idRig = _idPres = _idAnimator = 0;
            _recreationsJoueur = 0;
            _exceptionsRecuperables = 0;
        }

        static void SurChangementPlay(PlayModeStateChange etat)
        {
            if (etat != PlayModeStateChange.ExitingPlayMode) return;
            if (!SessionState.GetBool(CleActif, false)) return;
            // Play arrêté à la main pendant la QA : la scène Play
            // va être détruite, journal partiel conservé, appareils
            // virtuels retirés, rien à restaurer.
            _dossier = SessionState.GetString(CleDossier, _dossier);
            Journal("BILAN QA animations play : INTERROMPUE " +
                "(Play arrêté manuellement), captures=" +
                _fichiersCaptures.Count + ", dossier " + _dossier);
            _sautTenu = false;
            _toucheSortTenue = null;
            RelacherCameraQa();
            RetirerAppareilsVirtuels();
            SessionState.SetBool(CleActif, false);
            _phase = Phase.Aucune;
            _joueur = null; _rig = null; _pres = null;
            _animator = null;
            _piedG = _piedD = _bassin = _mainG = _mainD = null;
        }

        static void Tick()
        {
            // Jamais de boucle d'exceptions : EditorApplication.
            // update rappelle Tick à chaque tick éditeur, une
            // exception non rattrapée en phase bloquée se répète
            // indéfiniment (bug Play PC du 2026-12-17).
            try { TickInterne(); }
            catch (MissingReferenceException e)
            { RecupererReferenceDetruite(e); }
            catch (Exception e)
            { AbandonnerSurException(e); }
        }

        static void TickInterne()
        {
            if (!SessionState.GetBool(CleActif, false)) return;
            if (_dossier == null)
                _dossier = SessionState.GetString(CleDossier, null);
            if (_phase == Phase.Aucune)
            {
                // Rechargement de domaine à l'entrée en Play : les
                // statiques sont repartis de zéro, SessionState +
                // dossier portent la reprise.
                InitialiserRuntime();
                _debutLancer = EditorApplication.timeSinceStartup;
                _phase = Phase.AttenteJoueur;
                _debutPhase = _debutLancer;
                Journal("Reprise après rechargement de domaine, " +
                    "attente du joueur sculpté.");
            }
            double maintenant = EditorApplication.timeSinceStartup;
            double dtBrut = Math.Max(0.0,
                maintenant - _dernierTick);
            float dt = Mathf.Clamp((float)dtBrut, 0f, 0.1f);
            _dernierTick = maintenant;
            if (maintenant - _debutLancer > DelaiMaxSequence &&
                _phase != Phase.AttenteJoueur)
            {
                Echec("timeout global " + Fmt(DelaiMaxSequence) +
                    " s en phase " + _phase);
                Terminer("timeout global", 1);
                return;
            }
            if (!EditorApplication.isPlaying)
            {
                if (maintenant - _debutLancer > DelaiMaxEntreePlay)
                {
                    Echec("Play jamais atteint après " +
                        Fmt(DelaiMaxEntreePlay) + " s");
                    Terminer("Play jamais atteint", 1);
                }
                return;
            }
            if (_debutPlayVu <= 0)
            {
                _debutPlayVu = maintenant;
                _debutPhase = maintenant;
                Journal("Play atteint, scène " +
                    SceneManager.GetActiveScene().name + ".");
            }
            if (EditorApplication.isPaused)
            {
                Journal("Play en pause : reprise forcée pour la QA.");
                EditorApplication.isPaused = false;
            }
            if (_phase != Phase.AttenteJoueur &&
                _phase != Phase.FinAttente)
            {
                // Re-trouver joueur/presentation/animator/rig à
                // chaque tick : le bootstrap/continuité peut
                // détruire et recréer le joueur en pleine
                // séquence (prouvé en Play PC après l'idle).
                if (!RetrouverJoueurEtDependances())
                {
                    // Phase gelée pendant l'absence : son
                    // horloge ne consomme pas l'attente.
                    _debutPhase += dtBrut;
                    if (_phase == Phase.AttenteJoueur)
                        return; // recréation : réinstallation
                    if (_phase == Phase.Aucune)
                        return; // abandon déjà prononcé
                    if (_debutAbsenceJoueur <= 0)
                    {
                        _debutAbsenceJoueur = maintenant;
                        Journal("Joueur/presentation/animator " +
                            "absent en phase " + _phase +
                            " : attente re-recherche (max " +
                            Fmt(DelaiMaxAbsenceJoueur) + " s).");
                    }
                    else if (maintenant - _debutAbsenceJoueur >
                             DelaiMaxAbsenceJoueur)
                    {
                        Echec("joueur/presentation/animator " +
                            "absent plus de " +
                            Fmt(DelaiMaxAbsenceJoueur) +
                            " s en phase " + _phase +
                            ", abandon propre");
                        Terminer("joueur absent, abandon", 1);
                    }
                    return;
                }
                _debutAbsenceJoueur = 0;
            }
            // Garde-fous continuité en pleine séquence : scène
            // changée sous nos pieds ou téléportation non-QA
            // (rescue anti-chute, portail) = réinstallation
            // complète avec re-stabilisation, jamais la suite de
            // la séquence dans une arène qui n'existe plus.
            if (_installationFaite &&
                _phase != Phase.AttenteJoueur &&
                _phase != Phase.FinAttente &&
                _joueur != null)
            {
                string sceneNow =
                    SceneManager.GetActiveScene().name;
                if (_sceneArene.Length > 0 &&
                    sceneNow != _sceneArene)
                {
                    Journal("Scène changée en pleine séquence (" +
                        _sceneArene + " -> " + sceneNow +
                        ") : réinstallation complète.");
                    _recreationsJoueur++;
                    if (_recreationsJoueur >
                        MaxRecreationsJoueur)
                    {
                        Echec("scène/joueur recréés plus de " +
                            MaxRecreationsJoueur + " fois");
                        Terminer("continuité en boucle", 1);
                        return;
                    }
                    PreparerReinstallation();
                    return;
                }
                Vector3 posNow = _joueur.transform.position;
                // Seuil proportionnel au dt éditeur : un hitch
                // en course (6,8 m/s) n'est pas une téléportation.
                float seuilSautPos = Mathf.Max(4f,
                    (float)dtBrut * 14f + 2f);
                if (_posPrecedenteValide &&
                    maintenant > _teleportQaJusqua &&
                    Vector3.Distance(posNow, _posPrecedente) >
                        seuilSautPos)
                {
                    Journal("Téléportation non-QA détectée (" +
                        Fmt(_posPrecedente) + " -> " +
                        Fmt(posNow) + ", rescue/portail ?) : " +
                        "réinstallation complète.");
                    _recreationsJoueur++;
                    if (_recreationsJoueur >
                        MaxRecreationsJoueur)
                    {
                        Echec("téléportations non-QA répétées " +
                            "plus de " + MaxRecreationsJoueur +
                            " fois");
                        Terminer("rescue en boucle", 1);
                        return;
                    }
                    PreparerReinstallation();
                    return;
                }
                _posPrecedente = posNow;
                _posPrecedenteValide = true;
            }
            double t = maintenant - _debutPhase;
            switch (_phase)
            {
                case Phase.AttenteJoueur: TickAttente(t); break;
                case Phase.Installation: TickInstallation(t); break;
                case Phase.Repositionnement:
                    TickRepositionnement(t); break;
                case Phase.Idle: TickIdle(t); break;
                case Phase.Marche: TickMarche(t); break;
                case Phase.Course: TickCourse(t); break;
                case Phase.ComboAvancant: TickCombo(t); break;
                case Phase.AttaqueArret: TickAttaqueArret(t); break;
                case Phase.Saut: TickSaut(t); break;
                case Phase.Incantation: TickIncantation(t); break;
                case Phase.FinAttente:
                    if (t >= 1.2) BilanEtTerminer();
                    break;
            }
            // Après le pilotage de la phase : file d'événements
            // virtuels (une fois par frame joueur) ou repli API.
            if (SessionState.GetBool(CleActif, false) &&
                _phase != Phase.AttenteJoueur &&
                _phase != Phase.Aucune)
            {
                // Caméra QA posée avant le rendu de la frame :
                // 5,6 m profil/trois-quarts, sans collision.
                PositionnerCameraQa(dt);
                if (_repliApi &&
                    _phase != Phase.Incantation)
                    AppliquerRepliApi();
                else if (!_repliApi)
                    QueueAppareilsVirtuels();
                // En repli API + incantation, JoueurT1 est
                // réactivé : son Update fait vivre
                // LanceurSorts.Tick (résolution du sort) et
                // bloque le déplacement pendant l'incantation,
                // exactement comme en jeu.
                Echantillonner(dt);
            }
        }

        static void ChangerPhase(Phase phase)
        {
            _phase = phase;
            _debutPhase = EditorApplication.timeSinceStartup;
            // Drapeaux de phase repartis propres (réinstallation
            // entre phases, reprise marche en repli API).
            if (phase == Phase.ComboAvancant)
            {
                _clicCombo1 = _clicCombo2 = _clicCombo3 = false;
                _mesuresCombo = null;
                _clicPreuveEnAttente = false;
            }
            if (phase == Phase.AttaqueArret)
            {
                _clicArretFait = false;
                _clicPreuveEnAttente = false;
            }
            if (phase == Phase.Saut)
            {
                _sautDeclenche = false;
                _sautTenu = false;
                _sautEnAirVu = false;
                _sautSommetVu = false;
            }
            if (phase == Phase.Incantation)
            {
                _sortDeclenche = false;
                _incantationVue = false;
                _resolutionVue = false;
                _toucheSortTenue = null;
                _tentativesSort = 0;
                _sortApiEssayee = false;
                _barreExtension = null;
            }
            _mesures = new Mesures
            {
                PosDepart = _joueur != null
                    ? _joueur.transform.position : Vector3.zero,
            };
            Journal("Phase " + phase + " pos=" +
                Fmt(_mesures.PosDepart) + " etat=" + EtatAnimator() +
                " vitesse=" + Fmt(VitesseMoteur()) + " m/s");
        }

        // Re-trouve joueur/rig/presentation/animator et vérifie
        // chaque référence avec == null (sémantique Unity : un
        // objet détruit compare == null mais lève
        // MissingReferenceException au premier déréférencement,
        // et ?? / ?. ne voient pas ce faux null). Retourne vrai
        // seulement si tout est vivant et sculpté actif. Un
        // joueur remplacé après installation relance la
        // séquence (réinstallation) et retourne faux ce tick.
        static bool RetrouverJoueurEtDependances()
        {
            if (_joueur == null)
            {
                var trouve = UnityEngine.Object
                    .FindFirstObjectByType<JoueurT1>();
                if (trouve == null) return false;
                bool recreation = _installationFaite &&
                    _idJoueur != 0 &&
                    trouve.GetInstanceID() != _idJoueur;
                _joueur = trouve;
                _idJoueur = trouve.GetInstanceID();
                _pres = null; _idPres = 0;
                _animator = null; _idAnimator = 0;
                _piedG = _piedD = _bassin = _mainG = _mainD = null;
                if (recreation)
                {
                    _recreationsJoueur++;
                    Journal("Joueur recréé détecté (n°" +
                        _recreationsJoueur + ") : l'ancien " +
                        "JoueurT1 a été détruit (bootstrap/" +
                        "continuité), réinstallation complète.");
                    if (_recreationsJoueur > MaxRecreationsJoueur)
                    {
                        Echec("joueur recréé plus de " +
                            MaxRecreationsJoueur +
                            " fois, abandon propre");
                        Terminer("recréations joueur en boucle", 1);
                        return false;
                    }
                    PreparerReinstallation();
                    return false;
                }
            }
            if (_rig == null)
            {
                _rig = UnityEngine.Object
                    .FindFirstObjectByType<CameraRig>();
                if (_rig != null &&
                    _rig.GetInstanceID() != _idRig)
                {
                    bool nouveau = _installationFaite &&
                        _idRig != 0;
                    _idRig = _rig.GetInstanceID();
                    if (nouveau)
                    {
                        Journal("CameraRig recréé : caméra QA " +
                            "reprise (rig désactivé, 5,6 m " +
                            "profil/trois-quarts).");
                        _cameraQaPrise = false;
                        PrendreCameraQa();
                    }
                }
            }
            if (_pres == null ||
                _pres.gameObject != _joueur.gameObject)
            {
                _pres = _joueur
                    .GetComponent<PresentationSculptee>();
                _idPres = _pres != null
                    ? _pres.GetInstanceID() : 0;
                _animator = null; _idAnimator = 0;
            }
            if (_pres != null && _pres.AnimatorSculpte != null &&
                (_animator == null ||
                 _pres.AnimatorSculpte.GetInstanceID() !=
                     _idAnimator))
            {
                bool remplacement = _installationFaite &&
                    _idAnimator != 0;
                _animator = _pres.AnimatorSculpte;
                _idAnimator = _animator.GetInstanceID();
                _aParamVitesse = false;
                foreach (var p in _animator.parameters)
                    if (p.name == "Vitesse" &&
                        p.type ==
                            AnimatorControllerParameterType.Float)
                        _aParamVitesse = true;
                TrouverOs();
                if (remplacement)
                    Journal("Animator sculpté remplacé : os " +
                        "re-trouvés, séquence poursuivie.");
            }
            bool pret = _joueur != null &&
                _joueur.Moteur != null && _joueur.Anim != null &&
                _rig != null && _pres != null &&
                _pres.SculpteActif && _animator != null &&
                _animator == _pres.AnimatorSculpte;
            if (!pret) return false;
            // Os détruits avec l'ancienne instance sculptée :
            // re-recherche throttlée (jamais ?? : faux null).
            if ((_piedG == null || _piedD == null ||
                 _bassin == null) &&
                EditorApplication.timeSinceStartup -
                    _dernierEssaiOs > 1.0)
            {
                _dernierEssaiOs =
                    EditorApplication.timeSinceStartup;
                TrouverOs();
            }
            return true;
        }

        static void PreparerReinstallation()
        {
            _reinstallationEnAttente = true;
            _debutAbsenceJoueur =
                EditorApplication.timeSinceStartup;
            // Séquence repartie de zéro sur le nouveau joueur :
            // les captures déjà prises restent sur disque, leurs
            // slugs sont libérés pour être reprises (noms de
            // fichiers horodatés uniques, aucun écrasement).
            _capturesFaites.Clear();
            _clicCombo1 = _clicCombo2 = _clicCombo3 = false;
            _clicArretFait = false;
            _clicPreuveEnAttente = false;
            _attaquePreuveVue = false;
            _retriesClic = 0;
            _sautDeclenche = false;
            _sautTenu = false;
            _sautEnAirVu = false;
            _sautSommetVu = false;
            _toucheSort = 0; _slugSort = null;
            _incantationSort = 0f;
            _coutSort = 0;
            _rechargeSort = 0f;
            _sortDeclenche = false;
            _tSortProuve = 0;
            _incantationVue = false;
            _resolutionVue = false;
            _toucheSortTenue = null;
            _tentativesSort = 0;
            _sortApiEssayee = false;
            // Stabilité et arène à re-prouver dans la nouvelle
            // scène / sur le nouveau joueur, caméra QA relâchée
            // (le rig de la nouvelle scène repart libre).
            _signatureStabilite = "";
            _debutStabilite = 0;
            _sceneArene = "";
            _longueurArene = 0f;
            _posPrecedenteValide = false;
            RelacherCameraQa();
            _mesuresCombo = null;
            _mesures = new Mesures();
            _touchesTenues.Clear();
            _clicFramesRestantes = 0;
            _intentionRepli = Vector3.zero;
            _courirRepli = false; _sautRepli = false;
            _phase = Phase.AttenteJoueur;
            _debutPhase = EditorApplication.timeSinceStartup;
        }

        static void RecupererReferenceDetruite(
            MissingReferenceException e)
        {
            _exceptionsRecuperables++;
            Journal("MissingReferenceException rattrapée en " +
                "phase " + _phase + " (" + e.Message + ") n°" +
                _exceptionsRecuperables + "/" +
                MaxExceptionsRecuperables + " : références " +
                "invalidées, re-recherche au prochain tick.");
            // Ne garder que les IDs : ils distinguent l'ancien
            // joueur d'un éventuel remplaçant.
            _joueur = null; _pres = null; _animator = null;
            _rig = null;
            _piedG = _piedD = _bassin = _mainG = _mainD = null;
            if (_exceptionsRecuperables >
                MaxExceptionsRecuperables)
            {
                Echec("MissingReferenceException répétée plus " +
                    "de " + MaxExceptionsRecuperables + " fois");
                Terminer("références détruites en boucle", 1);
            }
        }

        static void AbandonnerSurException(Exception e)
        {
            try
            {
                Echec("exception inattendue en phase " + _phase +
                    " : " + e.GetType().Name + " " + e.Message);
                Terminer("exception QA, abandon propre", 1);
            }
            catch (Exception)
            {
                // Dernier recours : couper la QA pour ne jamais
                // reboucler sur l'exception à chaque tick.
                SessionState.SetBool(CleActif, false);
                _phase = Phase.Aucune;
                try { RetirerAppareilsVirtuels(); }
                catch (Exception) { }
            }
        }

        static void TickAttente(double t)
        {
            string scene = SceneManager.GetActiveScene().name;
            bool pret = RetrouverJoueurEtDependances();
            if (_phase != Phase.AttenteJoueur) return; // terminé
            double maintenant = EditorApplication.timeSinceStartup;
            float delai = DelaiMaxAttenteJoueur;
            if (!pret)
            {
                _signatureStabilite = "";
                _debutStabilite = 0;
                if (maintenant - _dernierJournalAttente > 2.0)
                {
                    _dernierJournalAttente = maintenant;
                    Journal("Attente continuité : scène=" + scene +
                        " joueur=" + (_joueur != null) +
                        " sculpteActif=" +
                        (_pres != null && _pres.SculpteActif) +
                        " animator=" + (_animator != null) +
                        " t=" + Fmt((float)t) + " s");
                }
                if (t < delai) return;
                Echec("joueur sculpté introuvable après " +
                    Fmt(delai) + " s : scène=" + scene +
                    " joueur=" + (_joueur != null) + " moteur=" +
                    (_joueur != null && _joueur.Moteur != null) +
                    " anim=" +
                    (_joueur != null && _joueur.Anim != null) +
                    " rig=" + (_rig != null) + " presentation=" +
                    (_pres != null) + " sculpteActif=" +
                    (_pres != null && _pres.SculpteActif) +
                    " animator=" + (_animator != null) +
                    " reinstallation=" + _reinstallationEnAttente +
                    " raisonRepli=" +
                    (_pres != null ? _pres.RaisonRepli : "n/a"));
                Terminer("joueur sculpté introuvable", 1);
                return;
            }
            // Fin de continuité prouvée, pas supposée : même
            // scène (nom + nombre de scènes chargées), même
            // joueur/rig/animator, joueur AU SOL (état AuSol,
            // pas en l'air ni dans l'eau), immobile, sans
            // dérive de position, pendant DureeStabiliteRequise
            // secondes continues. Tout changement (chargement
            // Val de Givre, joueur recréé, chute, rescue)
            // remet le compteur à zéro. La scène réellement
            // chargée est acceptée telle quelle : aucun
            // chargement forcé, sauvegarde intacte.
            var moteur = _joueur.Moteur;
            string signature = scene + "|" +
                SceneManager.sceneCount + "|" + _idJoueur + "|" +
                _idRig + "|" + _idAnimator;
            bool auSolImmobile =
                moteur.Etat == EtatPersonnage.AuSol &&
                !moteur.DansEau &&
                VitesseMoteur() < 0.35f &&
                // Le moteur colle le personnage aux pentes avec
                // Velocite.y = -2 au sol : exiger |vy| < 0,5
                // rendait la stabilité impossible (Play
                // 2026-12-17 15 h 31, AuSol immobile rejeté
                // pendant 60 s). On rejette seulement une montée
                // franche ou une chute réelle.
                moteur.Velocite.y < 0.5f &&
                moteur.Velocite.y > -2.5f &&
                !_joueur.EnIncantation;
            Vector3 pos = _joueur.transform.position;
            if (signature != _signatureStabilite ||
                !auSolImmobile ||
                Vector3.Distance(pos, _ancreStabilite) > 0.75f)
            {
                if (signature != _signatureStabilite)
                    Journal("Attente stabilité : signature " +
                        signature + " pos=" + Fmt(pos) +
                        " auSol=" + moteur.AuSol + " état=" +
                        moteur.Etat + " vitesse=" +
                        Fmt(VitesseMoteur()) +
                        " (compteur remis à zéro)");
                _signatureStabilite = signature;
                _ancreStabilite = pos;
                _debutStabilite = maintenant;
                if (t >= delai)
                {
                    Echec("continuité/scène jamais stabilisée " +
                        "après " + Fmt(delai) + " s : scène=" +
                        scene + " pos=" + Fmt(pos) + " état=" +
                        moteur.Etat + " vitesse=" +
                        Fmt(VitesseMoteur()));
                    Terminer("scène jamais stable", 1);
                }
                return;
            }
            double stableDepuis = maintenant - _debutStabilite;
            if (maintenant - _dernierJournalAttente > 2.0)
            {
                _dernierJournalAttente = maintenant;
                Journal("Stabilité en cours : scène=" + scene +
                    " pos=" + Fmt(pos) + " stable=" +
                    Fmt((float)stableDepuis) + "/" +
                    Fmt(DureeStabiliteRequise) + " s");
            }
            if (stableDepuis < DureeStabiliteRequise)
            {
                if (t >= delai)
                {
                    Echec("stabilité incomplète après " +
                        Fmt(delai) + " s en scène " + scene);
                    Terminer("scène jamais stable", 1);
                }
                return;
            }
            Journal("Continuité terminée, scène stable : " +
                scene + " joueur au sol immobile depuis " +
                Fmt((float)stableDepuis) + " s pos=" + Fmt(pos) +
                " niveau=" + _joueur.Niveau + " classe=" +
                _joueur.ClasseId);
            _debutAbsenceJoueur = 0;
            Installer();
        }

        static void Installer()
        {
            if (_joueur == null || _joueur.Moteur == null ||
                _joueur.Anim == null || _rig == null ||
                _pres == null || _pres.AnimatorSculpte == null)
            {
                Journal("Installation reportée : joueur/" +
                    "presentation/animator absent, attente.");
                // Horloge d'attente NON remise à zéro : les
                // timeouts de TickAttente restent souverains.
                _phase = Phase.AttenteJoueur;
                return;
            }
            _animator = _pres.AnimatorSculpte;
            _idJoueur = _joueur.GetInstanceID();
            _idRig = _rig.GetInstanceID();
            _idPres = _pres.GetInstanceID();
            _idAnimator = _animator.GetInstanceID();
            var nomsParams = new List<string>();
            foreach (var p in _animator.parameters)
            {
                nomsParams.Add(p.name + ":" + p.type);
                if (p.name == "Vitesse" &&
                    p.type == AnimatorControllerParameterType.Float)
                    _aParamVitesse = true;
            }
            Journal("Joueur sculpté prêt : niveau " + _joueur.Niveau +
                " classe " + _joueur.ClasseId + " prefab=" +
                _pres.CheminPrefabActuel + " animationsStore=" +
                _pres.AnimationsStoreActives + " avatarHumain=" +
                (_animator.avatar != null && _animator.avatar.isHuman) +
                " parametres=" + string.Join(",", nomsParams.ToArray()));
            foreach (string requis in new[]
                     { "Vitesse", "Attaque", "Attaque2", "Attaque3" })
            {
                bool present = false;
                foreach (var p in _animator.parameters)
                    if (p.name == requis) present = true;
                if (!present)
                    Echec("paramètre Animator " + requis +
                        " absent (mapper Attaque/2/3 non appliqué ?)");
            }
            for (int i = 1; i <= 5; i++)
                Journal("Barre sort " + i + " = " +
                    (_joueur.SortBarre(i) ?? "(vide)"));
            if (_joueur.Cible != null)
                Avertir("cible déjà verrouillée : " +
                    _joueur.Cible.name);
            TrouverOs();
            Journal("Os : piedG=" + NomOs(_piedG) + " piedD=" +
                NomOs(_piedD) + " bassin=" + NomOs(_bassin) +
                " mainG=" + NomOs(_mainG) + " mainD=" + NomOs(_mainD));
            if (_piedG == null || _piedD == null || _bassin == null)
                Avertir("os pieds/bassin introuvables : positions " +
                    "jambes non journalisées, captures seulement");

            // Appareils virtuels du vrai Input System.
            if (_clavierVirtuel == null)
                _clavierVirtuel = InputSystem.AddDevice<Keyboard>(
                    "QaAnimationsClavier");
            if (_sourisVirtuelle == null)
                _sourisVirtuelle = InputSystem.AddDevice<Mouse>(
                    "QaAnimationsSouris");
            Journal("Appareils virtuels ajoutés : clavier=" +
                _clavierVirtuel.name + " souris=" +
                _sourisVirtuelle.name + " Keyboard.current=" +
                (Keyboard.current != null
                    ? Keyboard.current.name : "null"));

            // Arène cherchée dans la scène réellement chargée,
            // autour du joueur stabilisé : sol plat/continu,
            // couloirs joueur + caméra dégagés, hors packs et
            // portails. Aucune coordonnée fixe, aucun trou.
            Vector3 ancre = _joueur.transform.position;
            Couloir couloir = ChercherArene(ancre);
            if (couloir == null)
            {
                Echec("aucune arène sûre dans la scène " +
                    SceneManager.GetActiveScene().name +
                    " autour de " + Fmt(ancre) +
                    " (couloir dégagé >= " +
                    Fmt(LongueurMinReinstallation) +
                    " m introuvable, voir journal arène)");
                Terminer("arène sûre introuvable", 1);
                return;
            }
            _sceneArene = SceneManager.GetActiveScene().name;
            _departArene = couloir.Depart;
            _directionArene = couloir.Direction;
            // Avant caméra profil : D doit valoir la direction
            // du couloir. EntreesAubelia : droite caméra =
            // (avant.z, 0, -avant.x) ; donc avant =
            // (-direction.z, 0, direction.x) donne droite =
            // direction (est -> avant nord, caméra au sud).
            _avantProfilCamera = new Vector3(
                -_directionArene.z, 0f, _directionArene.x);
            _longueurArene = couloir.LongueurValide - 2f;
            _reinstallerEntrePhases =
                _longueurArene < LongueurTrajectoireUnique;
            _facteurVitesseArene = couloir.FacteurVitesse;
            _solAreneY = couloir.Depart.y;
            Journal("Arène retenue scène=" + _sceneArene +
                " départ=" + Fmt(_departArene) + " direction=" +
                Fmt(_directionArene) + " longueurValide=" +
                Fmt(couloir.LongueurValide) + " m utilisable=" +
                Fmt(_longueurArene) + " m mode=" +
                (_reinstallerEntrePhases
                    ? "réinstallation entre phases"
                    : "trajectoire unique") + " surface=" +
                couloir.SurfaceDominante + " facteurVitesse=" +
                Fmt(_facteurVitesseArene) + " finCouloir=" +
                couloir.ObstacleFin);
            PrendreCameraQa();
            _decalageYawCamera = DecalageTroisQuartsDeg;
            _decalageYawCible = DecalageTroisQuartsDeg;
            TeleporterAuDepartArene("installation");
            if (_repliApi) _joueur.enabled = false;
            _installationFaite = true;
            _reinstallationEnAttente = false;
            _debutAbsenceJoueur = 0;
            ChangerPhase(Phase.Installation);
        }

        // Téléporte au départ validé de l'arène et arme le
        // garde-fou anti-rescue (ce saut-ci est le nôtre).
        static void TeleporterAuDepartArene(string raison)
        {
            Vector3 pos = _departArene + Vector3.up * 0.12f;
            _joueur.Moteur.Teleporter(pos);
            _joueur.transform.rotation = Quaternion.LookRotation(
                _directionArene, Vector3.up);
            _joueur.Anim.Moving = false;
            _joueur.Anim.VitesseHorizontale = 0f;
            _joueur.Anim.VitesseVerticale = 0f;
            _joueur.Anim.FaceTowards(_directionArene);
            Arreter();
            _sautTenu = false;
            _toucheSortTenue = null;
            _teleportQaJusqua =
                EditorApplication.timeSinceStartup + 0.75;
            _posPrecedente = pos;
            _posPrecedenteValide = true;
            Journal("Téléportation QA (" + raison + ") départ " +
                "arène pos=" + Fmt(pos) + " direction=" +
                Fmt(_directionArene));
            PositionnerCameraQa(0f);
        }

        static void TickInstallation(double t)
        {
            if (_joueur == null || _joueur.Moteur == null) return;
            Arreter();
            bool pose = _joueur.Moteur.Etat ==
                    EtatPersonnage.AuSol &&
                !_joueur.Moteur.DansEau &&
                VitesseMoteur() < 0.35f &&
                Vector3.Distance(_joueur.transform.position,
                    _departArene + Vector3.up * 0.12f) < 1.25f;
            if (t >= 0.7 && pose)
            {
                Journal("Installation posée au sol pos=" +
                    Fmt(_joueur.transform.position) +
                    " Keyboard.current=" +
                    (Keyboard.current != null
                        ? Keyboard.current.name : "null") +
                    " (virtuel attendu : QaAnimationsClavier) " +
                    "caméra QA dist=" +
                    Fmt(DistanceCameraJoueur()) + " m");
                ChangerPhase(Phase.Idle);
                return;
            }
            if (t >= 4.0)
            {
                // Jamais la suite en chute libre : l'ancien
                // repli « t>=4 on continue » a produit la chute
                // à y=-23 puis le rescue du 2026-12-17.
                Echec("installation non posée au sol après 4 s : " +
                    "pos=" + Fmt(_joueur.transform.position) +
                    " état=" + _joueur.Moteur.Etat + " vitesse=" +
                    Fmt(VitesseMoteur()) + " départArène=" +
                    Fmt(_departArene));
                Terminer("installation non posée", 1);
            }
        }

        // Transition vers une phase : réinstallation au départ
        // de l'arène si le couloir est court (mode
        // réinstallation) ou s'il ne reste pas la longueur
        // requise devant le joueur. La continuité mesurée
        // (combo en avançant) reste intacte à l'intérieur de
        // chaque phase.
        static void AllerPhase(Phase phase, float besoinMetres)
        {
            float parcouru = Vector3.Dot(
                _joueur.transform.position - _departArene,
                _directionArene);
            float restant = _longueurArene - parcouru;
            bool dejaAuDepart =
                Vector3.Distance(_joueur.transform.position,
                    _departArene) < 1.25f &&
                VitesseMoteur() < 0.35f;
            bool repositionner = !dejaAuDepart &&
                (_reinstallerEntrePhases ||
                 restant < besoinMetres);
            if (!repositionner)
            {
                ChangerPhase(phase);
                return;
            }
            _phaseApresReposition = phase;
            _repositionTeleportFait = false;
            Journal("Réinstallation avant " + phase +
                " : parcouru=" + Fmt(parcouru) + " m restant=" +
                Fmt(restant) + " m besoin=" + Fmt(besoinMetres) +
                " m mode=" + (_reinstallerEntrePhases
                    ? "couloir court" : "fin de couloir"));
            ChangerPhase(Phase.Repositionnement);
        }

        static void TickRepositionnement(double t)
        {
            if (_joueur == null || _joueur.Moteur == null) return;
            Arreter();
            if (!_repositionTeleportFait)
            {
                _repositionTeleportFait = true;
                // Profil strict avant toute phase de déplacement
                // (D = direction du couloir, sans swing caméra).
                if (_phaseApresReposition == Phase.Marche ||
                    _phaseApresReposition == Phase.Course ||
                    _phaseApresReposition ==
                        Phase.ComboAvancant ||
                    _phaseApresReposition == Phase.Saut)
                {
                    _decalageYawCamera = 0f;
                    _decalageYawCible = 0f;
                }
                TeleporterAuDepartArene("avant " +
                    _phaseApresReposition);
                return;
            }
            bool pose = _joueur.Moteur.Etat ==
                    EtatPersonnage.AuSol &&
                !_joueur.Moteur.DansEau &&
                VitesseMoteur() < 0.35f &&
                Vector3.Distance(_joueur.transform.position,
                    _departArene + Vector3.up * 0.12f) < 1.25f;
            if (t >= 0.55 && pose)
            {
                ChangerPhase(_phaseApresReposition);
                return;
            }
            if (t >= 3.5)
            {
                Echec("repositionnement avant " +
                    _phaseApresReposition +
                    " non posé au sol après 3,5 s : pos=" +
                    Fmt(_joueur.transform.position) + " état=" +
                    _joueur.Moteur.Etat + " vitesse=" +
                    Fmt(VitesseMoteur()));
                Terminer("repositionnement non posé", 1);
            }
        }

        // --- Caméra QA propre ---
        // Le CameraRig de jeu (collision douce, presets,
        // dégagements) a produit le 2026-12-17 : personnage
        // minuscule au loin, puis zoom collision dans la tête
        // aux combo2/3. Le harnais prend donc la caméra : rig
        // désactivé pendant la QA seulement, restauré à la
        // sortie, aucun réglage sauvegardé, aucun preset touché.
        // Le couloir caméra est validé dégagé par ChercherArene,
        // donc pas de collision à résoudre.
        static void PrendreCameraQa()
        {
            if (_cameraQaPrise && _cameraQa != null) return;
            _cameraQa = _rig != null
                ? _rig.GetComponent<Camera>() : null;
            if (_cameraQa == null) _cameraQa = Camera.main;
            if (_cameraQa == null)
            {
                Avertir("caméra QA introuvable (ni rig ni " +
                    "Camera.main) : captures au cadrage du jeu");
                return;
            }
            _fovOrigineCamera = _cameraQa.fieldOfView;
            _cameraQa.fieldOfView = 42f;
            if (_rig != null)
            {
                _rigEtaitActif = _rig.enabled;
                _rig.enabled = false;
            }
            _cameraQaPrise = true;
            Journal("Caméra QA prise : " + _cameraQa.name +
                " dist=" + Fmt(DistanceCameraQa) + " m pitch=" +
                Fmt(PitchCameraQaDeg) + "° FOV 42 (rig " +
                "désactivé pendant la QA, restauré à la sortie)");
            PositionnerCameraQa(0f);
        }

        static void RelacherCameraQa()
        {
            if (!_cameraQaPrise) return;
            _cameraQaPrise = false;
            if (_cameraQa != null)
                _cameraQa.fieldOfView = _fovOrigineCamera;
            if (_rig != null) _rig.enabled = _rigEtaitActif;
            _cameraQa = null;
        }

        static float DistanceCameraJoueur()
        {
            if (_cameraQa == null || _joueur == null) return -1f;
            return Vector3.Distance(_cameraQa.transform.position,
                _joueur.transform.position +
                Vector3.up * HauteurCibleCameraQa);
        }

        static void PositionnerCameraQa(float dt)
        {
            if (!_cameraQaPrise || _cameraQa == null ||
                _joueur == null)
                return;
            if (_rig != null && _rig.enabled)
                _rig.enabled = false; // un système l'a réactivé
            // Swing trois-quarts <-> profil, borné et rapide ;
            // les phases de déplacement partent déjà en profil
            // strict (snap au repositionnement / fin d'idle).
            float pas = 160f * Mathf.Max(dt, 0f);
            _decalageYawCamera = Mathf.MoveTowardsAngle(
                _decalageYawCamera, _decalageYawCible, pas);
            Vector3 avant = Quaternion.Euler(
                0f, _decalageYawCamera, 0f) * _avantProfilCamera;
            Vector3 posJoueur = _joueur.transform.position;
            // Suivi vertical partiel : le saut monte dans le
            // cadre sans sortir tête/bottes du champ.
            float solY = _solSousJoueurValide
                ? _solSousJoueurY : _solAreneY;
            float hauteurSuivie = Mathf.Max(0f,
                posJoueur.y - solY) * 0.55f;
            Vector3 cible = new Vector3(posJoueur.x,
                solY + HauteurCibleCameraQa + hauteurSuivie,
                posJoueur.z);
            float pitch = PitchCameraQaDeg * Mathf.Deg2Rad;
            Vector3 posCamera = cible
                - avant * (DistanceCameraQa * Mathf.Cos(pitch))
                + Vector3.up *
                    (DistanceCameraQa * Mathf.Sin(pitch));
            _cameraQa.transform.position = posCamera;
            _cameraQa.transform.rotation = Quaternion.LookRotation(
                cible - posCamera, Vector3.up);
        }

        // --- Recherche d'arène dans la scène chargée ---
        static readonly RaycastHit[] _touchesSol =
            new RaycastHit[64];
        static readonly Collider[] _chevauchementsArene =
            new Collider[64];
        static readonly RaycastHit[] _touchesSegment =
            new RaycastHit[32];

        // Sol plausible sous un point : hit descendant le plus
        // haut qui soit un vrai sol (normale montante, surface
        // assez large ou Terrain, pas un prop/toit), hors
        // joueur, surface physique lue si SurfaceAuSol présent.
        static bool EssayerSol(Vector3 point, float yReference,
            out float solY, out Collider solCollider,
            out TypeSurface surface)
        {
            solY = 0f;
            solCollider = null;
            surface = TypeSurface.Herbe;
            Vector3 origine = new Vector3(point.x,
                yReference + 28f, point.z);
            int n = Physics.RaycastNonAlloc(origine,
                Vector3.down, _touchesSol, 70f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            float meilleur = float.NegativeInfinity;
            for (int i = 0; i < n; i++)
            {
                var hit = _touchesSol[i];
                if (hit.collider == null) continue;
                if (_joueur != null &&
                    (hit.transform == _joueur.transform ||
                     hit.transform.IsChildOf(
                         _joueur.transform)))
                    continue;
                if (hit.normal.y < 0.72f) continue;
                if (hit.point.y > yReference + 4f) continue;
                Bounds b = hit.collider.bounds;
                bool terrain =
                    hit.collider is TerrainCollider;
                if (!terrain &&
                    Mathf.Max(b.size.x, b.size.z) < 1.8f)
                    continue; // prop, caisse, tonneau : pas un sol
                if (hit.point.y <= meilleur) continue;
                meilleur = hit.point.y;
                solCollider = hit.collider;
            }
            if (solCollider == null) return false;
            solY = meilleur;
            var surf = solCollider.GetComponentInParent<
                SurfaceAuSol>();
            if (surf != null) surface = surf.type;
            return true;
        }

        static bool SurfaceInterdite(TypeSurface surface)
            => surface == TypeSurface.EauProfonde ||
               surface == TypeSurface.Feu ||
               surface == TypeSurface.Lave ||
               surface == TypeSurface.Boue ||
               surface == TypeSurface.Glace;

        static float PenaliteSurface(TypeSurface surface)
        {
            switch (surface)
            {
                case TypeSurface.Neige: return 0.85f;
                case TypeSurface.Sable: return 0.9f;
                case TypeSurface.EauPeuProfonde: return 1.1f;
                default: return 0f;
            }
        }

        static bool EstSolIgnorable(Collider col, float solY,
            Collider solCollider)
        {
            if (col == null || col.isTrigger) return true;
            if (col == solCollider) return true;
            if (col is TerrainCollider) return true;
            if (_joueur != null &&
                (col.transform == _joueur.transform ||
                 col.transform.IsChildOf(_joueur.transform)))
                return true;
            Bounds b = col.bounds;
            // Dalle/plaque de sol : dessus au niveau du sol.
            if (b.max.y <= solY + 0.30f) return true;
            // Grande plaque plate (sol construit) : large des
            // deux côtés et mince.
            if (b.size.x > 10f && b.size.z > 10f &&
                b.size.y < 1.2f)
                return true;
            return false;
        }

        // Évalue un couloir : longueur valide continue depuis
        // le départ, obstacle de fin nommé. detailed=false :
        // centreline sol seulement (tri rapide des candidats) ;
        // detailed=true : largeur, couloir joueur, couloir
        // caméra, packs, portails.
        static Couloir EvaluerCouloir(Vector3 departXZ,
            Vector3 direction, float yReference, bool detailed,
            List<Vector3> monstres, List<float> rayonsAggro)
        {
            var couloir = new Couloir
            {
                Depart = departXZ,
                Direction = direction,
            };
            Vector3 perpendiculaire = new Vector3(
                -direction.z, 0f, direction.x);
            float pas = detailed ? 1.5f : 3f;
            float solPrecedent = 0f;
            float solMin = float.MaxValue, solMax = float.MinValue;
            float penalites = 0f;
            var surfaces = new Dictionary<TypeSurface, int>();
            for (float s = 0f; s <= LongueurCouloirCherchee;
                 s += pas)
            {
                Vector3 point = departXZ + direction * s;
                float solY;
                Collider solCol;
                TypeSurface surface;
                if (!EssayerSol(point, yReference, out solY,
                        out solCol, out surface))
                {
                    couloir.ObstacleFin = "trou/sans sol à " +
                        Fmt(s) + " m";
                    break;
                }
                if (s == 0f)
                {
                    if (Mathf.Abs(solY - yReference) > 3.5f)
                    {
                        couloir.ObstacleFin =
                            "départ hors niveau (sol " +
                            Fmt(solY) + " vs joueur " +
                            Fmt(yReference) + ")";
                        break;
                    }
                    couloir.Depart = new Vector3(
                        point.x, solY, point.z);
                }
                else if (Mathf.Abs(solY - solPrecedent) > 0.80f)
                {
                    couloir.ObstacleFin = "rupture de sol " +
                        Fmt(solPrecedent) + " -> " + Fmt(solY) +
                        " à " + Fmt(s) + " m";
                    break;
                }
                if (SurfaceInterdite(surface))
                {
                    couloir.ObstacleFin = "surface " + surface +
                        " à " + Fmt(s) + " m";
                    break;
                }
                penalites += PenaliteSurface(surface) *
                    (pas / 1.5f);
                int compte;
                surfaces.TryGetValue(surface, out compte);
                surfaces[surface] = compte + 1;
                solMin = Mathf.Min(solMin, solY);
                solMax = Mathf.Max(solMax, solY);
                if (detailed)
                {
                    string obstacle = ObstacleCouloir(
                        new Vector3(point.x, solY, point.z),
                        direction, perpendiculaire, yReference,
                        solCol, monstres, rayonsAggro);
                    if (obstacle != null)
                    {
                        couloir.ObstacleFin = obstacle + " à " +
                            Fmt(s) + " m";
                        break;
                    }
                }
                solPrecedent = solY;
                couloir.LongueurValide = s + pas;
            }
            if (couloir.LongueurValide >
                LongueurCouloirCherchee)
                couloir.LongueurValide = LongueurCouloirCherchee;
            float bonusDirection =
                direction.x > 0.92f ? 8f :
                direction.x > 0.6f ? 4f :
                Mathf.Abs(direction.z) > 0.92f ? 2f : 0f;
            float pente = solMax == float.MinValue
                ? 0f : solMax - solMin;
            couloir.Score = couloir.LongueurValide +
                bonusDirection - penalites -
                Mathf.Max(0f, pente - 1.5f) * 1.5f;
            TypeSurface dominante = TypeSurface.Herbe;
            int meilleurCompte = -1;
            foreach (var paire in surfaces)
                if (paire.Value > meilleurCompte)
                {
                    meilleurCompte = paire.Value;
                    dominante = paire.Key;
                }
            couloir.SurfaceDominante = dominante.ToString();
            couloir.FacteurVitesse =
                Surfaces.De(dominante).vitesseMaxMult;
            return couloir;
        }

        // Obstacle détaillé à un échantillon du couloir, ou
        // null si dégagé : largeur de sol, capsule joueur,
        // tronc/canopée proche, couloir + segment caméra,
        // pack à portée d'aggro/cible, portail.
        static string ObstacleCouloir(Vector3 pointSol,
            Vector3 direction, Vector3 perpendiculaire,
            float yReference, Collider solCol,
            List<Vector3> monstres, List<float> rayonsAggro)
        {
            float solY = pointSol.y;
            // Largeur : sol continu de part et d'autre (pas un
            // bord de falaise / une passerelle étroite).
            foreach (float cote in new[] { -1.05f, 1.05f })
            {
                float yCote;
                Collider colCote;
                TypeSurface surfCote;
                if (!EssayerSol(pointSol +
                        perpendiculaire * cote, yReference,
                        out yCote, out colCote, out surfCote) ||
                    Mathf.Abs(yCote - solY) > 0.90f)
                    return "bord de sol à " + Fmt(cote) + " m";
            }
            // Capsule joueur (rayon 0,52, bottes à tête).
            int n = Physics.OverlapCapsuleNonAlloc(
                pointSol + Vector3.up * 0.45f,
                pointSol + Vector3.up * 1.55f, 0.52f,
                _chevauchementsArene,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var col = _chevauchementsArene[i];
                if (EstSolIgnorable(col, solY, solCol)) continue;
                if (col.bounds.max.y < solY + 0.34f) continue;
                return "obstacle joueur " + col.name;
            }
            // Tronc proche : canopée sans collider qui avalerait
            // le cadre même si le tronc ne bloque pas la capsule.
            n = Physics.OverlapSphereNonAlloc(
                pointSol + Vector3.up * 1.2f, 1.7f,
                _chevauchementsArene,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var col = _chevauchementsArene[i];
                if (!(col is CapsuleCollider)) continue;
                if (EstSolIgnorable(col, solY, solCol)) continue;
                Bounds b = col.bounds;
                if (b.size.y >= 2.6f &&
                    Mathf.Max(b.size.x, b.size.z) <= 1.6f)
                    return "arbre proche " + col.name;
            }
            // Portail / transition dans le couloir : jamais
            // traverser un changement de zone pendant la QA.
            n = Physics.OverlapSphereNonAlloc(
                pointSol + Vector3.up * 1.0f, 0.85f,
                _chevauchementsArene,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var col = _chevauchementsArene[i];
                if (!col.isTrigger) continue;
                if (_joueur != null &&
                    col.transform.IsChildOf(_joueur.transform))
                    continue;
                string nom = col.name.ToLowerInvariant();
                if (nom.Contains("portail") ||
                    nom.Contains("portal") ||
                    nom.Contains("transition") ||
                    nom.Contains("teleport") ||
                    nom.Contains("changement"))
                    return "portail " + col.name;
            }
            // Packs : hors aggro et hors cible d'attaque (6 m).
            for (int i = 0; i < monstres.Count; i++)
            {
                float dx = monstres[i].x - pointSol.x;
                float dz = monstres[i].z - pointSol.z;
                float rayon = Mathf.Max(6.8f,
                    rayonsAggro[i] + 1.2f);
                if (dx * dx + dz * dz < rayon * rayon)
                    return "pack/monstre à " +
                        Fmt(Mathf.Sqrt(dx * dx + dz * dz)) + " m";
            }
            // Couloir caméra : position caméra profil et segment
            // torse -> caméra dégagés (arbres/props du premier
            // plan qui rendaient les captures illisibles).
            Vector3 avant = new Vector3(
                -direction.z, 0f, direction.x);
            float pitch = PitchCameraQaDeg * Mathf.Deg2Rad;
            Vector3 cible = pointSol +
                Vector3.up * HauteurCibleCameraQa;
            Vector3 posCamera = cible
                - avant * (DistanceCameraQa * Mathf.Cos(pitch))
                + Vector3.up *
                    (DistanceCameraQa * Mathf.Sin(pitch));
            float solCameraY;
            Collider solCameraCol;
            TypeSurface surfCamera;
            if (EssayerSol(posCamera, yReference,
                    out solCameraY, out solCameraCol,
                    out surfCamera) &&
                solCameraY > posCamera.y - 0.75f)
                return "caméra dans le relief (sol caméra " +
                    Fmt(solCameraY) + ")";
            n = Physics.OverlapSphereNonAlloc(posCamera, 1.05f,
                _chevauchementsArene,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var col = _chevauchementsArene[i];
                if (EstSolIgnorable(col, solY, solCol)) continue;
                if (col.bounds.max.y < posCamera.y - 1.25f)
                    continue;
                return "obstacle caméra " + col.name;
            }
            Vector3 versCamera = posCamera - cible;
            float distCamera = versCamera.magnitude;
            int touches = Physics.SphereCastNonAlloc(cible,
                0.32f, versCamera / distCamera, _touchesSegment,
                distCamera, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < touches; i++)
            {
                var col = _touchesSegment[i].collider;
                if (EstSolIgnorable(col, solY, solCol)) continue;
                if (col.bounds.max.y < solY + 0.34f) continue;
                return "premier plan caméra " + col.name;
            }
            return null;
        }

        static Couloir ChercherArene(Vector3 ancre)
        {
            var monstres = new List<Vector3>();
            var rayonsAggro = new List<float>();
            foreach (var monstre in UnityEngine.Object
                         .FindObjectsByType<MonstreT1>(
                             FindObjectsSortMode.None))
            {
                if (!monstre.Vivant) continue;
                monstres.Add(monstre.transform.position);
                rayonsAggro.Add(monstre.Definition != null
                    ? monstre.Definition.RayonAggro : 0f);
            }
            // 8 directions, est préféré par le score.
            var directions = new List<Vector3>();
            foreach (float angleDeg in new[]
                     { 0f, 45f, -45f, 90f, -90f, 135f, -135f,
                       180f })
            {
                float a = angleDeg * Mathf.Deg2Rad;
                directions.Add(new Vector3(
                    Mathf.Cos(a), 0f, Mathf.Sin(a)));
            }
            // Candidats : couloirs décalés autour de l'ancre
            // (alignement fin sur un chemin, pas de 2 m en
            // perpendiculaire) + grille large pour les
            // clairières voisines.
            var candidats = new List<Couloir>();
            var departsVus = new HashSet<string>();
            foreach (var direction in directions)
            {
                Vector3 perpendiculaire = new Vector3(
                    -direction.z, 0f, direction.x);
                for (float perp = -18f; perp <= 18f; perp += 2f)
                for (float along = -12f; along <= 12f;
                     along += 4f)
                {
                    Vector3 depart = ancre +
                        perpendiculaire * perp +
                        direction * along;
                    string cle = Fmt(depart.x) + "|" +
                        Fmt(depart.z) + "|" + Fmt(direction.x) +
                        "|" + Fmt(direction.z);
                    if (!departsVus.Add(cle)) continue;
                    var couloir = EvaluerCouloir(depart,
                        direction, ancre.y, false,
                        monstres, rayonsAggro);
                    couloir.Score -= Vector3.Distance(
                        new Vector3(depart.x, 0f, depart.z),
                        new Vector3(ancre.x, 0f, ancre.z)) *
                        0.12f;
                    candidats.Add(couloir);
                }
            }
            foreach (var direction in directions)
            {
                if (Mathf.Abs(direction.x) < 0.92f &&
                    Mathf.Abs(direction.z) < 0.92f)
                    continue; // grille large : cardinales
                for (float dx = -32f; dx <= 32f; dx += 8f)
                for (float dz = -32f; dz <= 32f; dz += 8f)
                {
                    if (dx * dx + dz * dz > 38f * 38f) continue;
                    Vector3 depart = ancre +
                        new Vector3(dx, 0f, dz);
                    string cle = Fmt(depart.x) + "|" +
                        Fmt(depart.z) + "|" + Fmt(direction.x) +
                        "|" + Fmt(direction.z);
                    if (!departsVus.Add(cle)) continue;
                    var couloir = EvaluerCouloir(depart,
                        direction, ancre.y, false,
                        monstres, rayonsAggro);
                    couloir.Score -= Mathf.Sqrt(dx * dx + dz * dz) *
                        0.12f;
                    candidats.Add(couloir);
                }
            }
            candidats.Sort((a, b) => b.Score.CompareTo(a.Score));
            Journal("Arène : " + candidats.Count +
                " couloirs candidats (sol centreline), " +
                "validation détaillée des meilleurs…");
            Couloir meilleur = null;
            int aValider = Mathf.Min(28, candidats.Count);
            for (int i = 0; i < aValider; i++)
            {
                var brut = candidats[i];
                if (brut.LongueurValide < 12f && i > 6) break;
                Vector3 departXZ = new Vector3(
                    brut.Depart.x, ancre.y, brut.Depart.z);
                var detaille = EvaluerCouloir(departXZ,
                    brut.Direction, ancre.y, true,
                    monstres, rayonsAggro);
                detaille.Score -= Vector3.Distance(
                    new Vector3(departXZ.x, 0f, departXZ.z),
                    new Vector3(ancre.x, 0f, ancre.z)) * 0.12f;
                Journal("Arène candidat " + (i + 1) +
                    " départ=" + Fmt(detaille.Depart) +
                    " dir=" + Fmt(detaille.Direction) +
                    " valide=" + Fmt(detaille.LongueurValide) +
                    " m surface=" + detaille.SurfaceDominante +
                    " score=" + Fmt(detaille.Score) + " fin=" +
                    detaille.ObstacleFin);
                if (meilleur == null ||
                    detaille.Score > meilleur.Score)
                    meilleur = detaille;
                // Couloir unique déjà excellent : inutile de
                // valider les 28.
                if (meilleur != null &&
                    meilleur.LongueurValide - 2f >=
                        LongueurTrajectoireUnique &&
                    meilleur.FacteurVitesse >= 0.95f)
                    break;
            }
            if (meilleur == null ||
                meilleur.LongueurValide - 2f <
                    LongueurMinReinstallation)
            {
                Journal("Arène : meilleur couloir " +
                    (meilleur == null
                        ? "aucun"
                        : Fmt(meilleur.LongueurValide) + " m (" +
                          meilleur.ObstacleFin + ")") +
                    ", minimum requis " +
                    Fmt(LongueurMinReinstallation + 2f) + " m");
                return null;
            }
            return meilleur;
        }

        static void TickIdle(double t)
        {
            if (_joueur == null) return;
            Arreter();
            _decalageYawCible = DecalageTroisQuartsDeg;
            CaptureA("00-idle-trois-quarts", t, 1.0);
            CaptureA("01-idle-fin", t, 1.9);
            if (t < 2.0) return;
            ResumerPhase("idle");
            if (!_mesures.EtatsVus.Contains("Idle"))
                Echec("état Idle jamais vu pendant l'idle (états : " +
                    EtatsVusTexte() + ")");
            if (_mesures.VitesseMax > 0.6f)
                Echec("idle non immobile, vitesse max " +
                    Fmt(_mesures.VitesseMax) + " m/s");
            VerifierJambes("idle", attaque: false,
                locomotion: false);
            // Profil strict dès le premier pas : snap caméra,
            // D = direction du couloir sans swing.
            _decalageYawCamera = 0f;
            _decalageYawCible = 0f;
            AllerPhase(Phase.Marche, 12f);
        }

        static void TickMarche(double t)
        {
            if (_joueur == null) return;
            Avancer(courir: false);
            // Preuve d'injection : 0,6 s suffit largement pour
            // dépasser 0,8 m/s si le D virtuel arrive à JoueurT1
            // (même sur neige, accélération 17 m/s²).
            if (!_repliApi && t >= 0.6 && _mesures.VitesseMax < 0.8f)
            {
                ActiverRepliApi("marche virtuelle sans effet après " +
                    "0,6 s (vitesse max " + Fmt(_mesures.VitesseMax) +
                    " m/s, Keyboard.current=" +
                    (Keyboard.current != null
                        ? Keyboard.current.name : "null") + ")");
                _capturesFaites.RemoveWhere(
                    slug => slug.StartsWith("02-marche") ||
                            slug.StartsWith("03-marche") ||
                            slug.StartsWith("04-marche"));
                ChangerPhase(Phase.Marche);
                return;
            }
            CaptureA("02-marche-depart", t, 0.7);
            CaptureA("03-marche-foulee", t, 1.3);
            CaptureA("04-marche-foulee-2", t, 1.9);
            if (t < 2.4) return;
            ResumerPhase("marche");
            float seuilMarche = 4.2f * _facteurVitesseArene *
                0.82f;
            if (_mesures.VitesseMax < seuilMarche)
                Echec("marche trop lente, vitesse max " +
                    Fmt(_mesures.VitesseMax) + " m/s (attendu " +
                    ">= " + Fmt(seuilMarche) + ", marche 4,2 x " +
                    "surface " + Fmt(_facteurVitesseArene) + ")");
            if (!_mesures.MovingVu)
                Echec("Moving jamais vrai en marche");
            if (!EtatLocomotionVu())
                Echec("aucun état Marche/Course vu en marche (états : " +
                    EtatsVusTexte() + ")");
            VerifierJambes("marche", attaque: false,
                locomotion: true);
            AllerPhase(Phase.Course, 15f);
        }

        static void TickCourse(double t)
        {
            if (_joueur == null) return;
            Avancer(courir: true);
            CaptureA("05-course-foulee", t, 0.6);
            CaptureA("06-course-foulee-2", t, 1.2);
            CaptureA("07-course-fin", t, 1.7);
            if (t < 1.8) return;
            ResumerPhase("course");
            float seuilCourse = 6.8f * _facteurVitesseArene *
                0.82f;
            if (_mesures.VitesseMax < seuilCourse)
                Echec("course trop lente, vitesse max " +
                    Fmt(_mesures.VitesseMax) + " m/s (attendu " +
                    ">= " + Fmt(seuilCourse) + ", course 6,8 x " +
                    "surface " + Fmt(_facteurVitesseArene) +
                    ", endurance ?)");
            if (!_mesures.EtatsVus.Contains("Sprint") &&
                !_mesures.EtatsVus.Contains("Course"))
                Echec("aucun état Course/Sprint vu en course (états : " +
                    EtatsVusTexte() + ")");
            VerifierJambes("course", attaque: false,
                locomotion: true);
            _mesuresCombo = null;
            AllerPhase(Phase.ComboAvancant, 17f);
        }

        // Preuve de clic bornée : si Attacking n'est pas vu
        // 0,32 s après le clic, re-clic journalisé (max 2),
        // jamais un combo supposé.
        static void VerifierPreuveClic(string contexte)
        {
            if (!_clicPreuveEnAttente || _attaquePreuveVue)
                return;
            double ecoule = EditorApplication.timeSinceStartup -
                _tClicPreuve;
            if (ecoule < 0.32) return;
            if (_retriesClic >= 2)
            {
                Journal("Clic " + contexte + " sans Attacking " +
                    "après 2 re-clics : échec porté par les " +
                    "états Attaque non vus.");
                _clicPreuveEnAttente = false;
                return;
            }
            _retriesClic++;
            Journal("Clic " + contexte + " sans preuve " +
                "Attacking après " + Fmt((float)ecoule) +
                " s : re-clic n°" + _retriesClic);
            ClicAttaque();
        }

        static void TickCombo(double t)
        {
            if (_joueur == null) return;
            Avancer(courir: false); // marche tenue, clics par-dessus
            // Élan 0,75 s avant le clic 1 : vitesse de marche
            // pleine établie, la fenêtre mesurée prouve la
            // continuité pendant les coups, pas le démarrage.
            if (!_clicCombo1 && t >= 0.75)
            {
                _clicCombo1 = true;
                _mesuresCombo = new Mesures
                {
                    PosDepart = _joueur.transform.position,
                };
                _retriesClic = 0;
                ClicAttaque();
                Journal("Combo clic 1 à t=" + Fmt((float)t) +
                    " vitesse=" + Fmt(VitesseMoteur()) + " cible=" +
                    (_joueur.Cible != null
                        ? _joueur.Cible.name : "aucune"));
            }
            if (!_clicCombo2 && t >= 1.70)
            {
                _clicCombo2 = true;
                _retriesClic = 0;
                ClicAttaque();
                Journal("Combo clic 2 vitesse=" +
                    Fmt(VitesseMoteur()) + " etat=" + EtatAnimator());
            }
            if (!_clicCombo3 && t >= 2.65)
            {
                _clicCombo3 = true;
                _retriesClic = 0;
                ClicAttaque();
                Journal("Combo clic 3 vitesse=" +
                    Fmt(VitesseMoteur()) + " etat=" + EtatAnimator());
            }
            VerifierPreuveClic("combo");
            CaptureA("08-combo-coup1", t, 0.97);
            CaptureA("09-combo-coup2", t, 1.92);
            CaptureA("10-combo-coup3", t, 2.87);
            CaptureA("11-combo-retour-marche", t, 3.55);
            if (t < 3.9) return;
            ResumerPhase("combo en avançant");
            var m = _mesuresCombo ?? _mesures;
            Vector3 posActuelle = _joueur.transform.position;
            float distance = Vector3.Distance(
                new Vector3(m.PosDepart.x, 0f, m.PosDepart.z),
                new Vector3(posActuelle.x, 0f, posActuelle.z));
            Journal("Combo fenêtre clic1->fin : distance=" +
                Fmt(distance) + " m vitesseMin=" +
                Fmt(m.VitesseMin == float.MaxValue
                    ? 0f : m.VitesseMin) + " m/s tempsArret(<0,35)=" +
                Fmt(m.TempsArret) + " s états=" + EtatsVusTexte());
            foreach (string etat in new[]
                     { "Attaque", "Attaque2", "Attaque3" })
                if (!_mesures.EtatsVus.Contains(etat))
                    Echec("état " + etat + " jamais vu dans le " +
                        "combo (mapper Attaque/2/3, états : " +
                        EtatsVusTexte() + ")");
            // Exigence Dave : marche continue SANS ARRÊT pendant
            // l'attaque (vitesse min 4,20 prouvée le 2026-12-17,
            // à conserver). Seuil relatif à la surface.
            float seuilContinuite = Mathf.Max(1.0f,
                4.2f * _facteurVitesseArene * 0.45f);
            if (m.VitesseMin < seuilContinuite)
                Echec("marche interrompue pendant le combo : " +
                    "vitesse minimale " + Fmt(m.VitesseMin) +
                    " m/s après le clic 1 (seuil " +
                    Fmt(seuilContinuite) + ")");
            if (m.TempsArret > 0.15f)
                Echec("personnage arrêté " + Fmt(m.TempsArret) +
                    " s pendant le combo en avançant");
            float distanceMin = 4f * _facteurVitesseArene;
            if (distance < distanceMin)
                Echec("distance combo seulement " + Fmt(distance) +
                    " m en 3,15 s de marche tenue (arrêts ?)");
            VerifierJambes("combo", attaque: true,
                locomotion: true);
            _decalageYawCible = DecalageTroisQuartsDeg;
            AllerPhase(Phase.AttaqueArret, 5f);
        }

        static void TickAttaqueArret(double t)
        {
            if (_joueur == null) return;
            Arreter();
            _decalageYawCible = DecalageTroisQuartsDeg;
            if (!_clicArretFait)
            {
                if (VitesseMoteur() >= 0.35f && t < 1.5) return;
                _clicArretFait = true;
                _tClicArret = EditorApplication.timeSinceStartup;
                _retriesClic = 0;
                ClicAttaque();
                Journal("Attaque arrêt clic vitesse=" +
                    Fmt(VitesseMoteur()));
                return;
            }
            VerifierPreuveClic("attaque arrêt");
            double tc = EditorApplication.timeSinceStartup -
                        _tClicArret;
            CaptureA("12-attaque-arret", tc, 0.22);
            CaptureA("13-attaque-arret-fin", tc, 0.50);
            if (tc < 1.1) return;
            ResumerPhase("attaque arrêt");
            if (!_mesures.EtatsVus.Contains("Attaque"))
                Echec("état Attaque jamais vu à l'arrêt (états : " +
                    EtatsVusTexte() + ")");
            if (!_mesures.AttackingVu)
                Echec("Attacking jamais vrai à l'arrêt");
            VerifierJambes("attaque arrêt", attaque: true,
                locomotion: false);
            _decalageYawCamera = 0f;
            _decalageYawCible = 0f;
            AllerPhase(Phase.Saut, 10f);
        }

        static void TickSaut(double t)
        {
            if (_joueur == null || _joueur.Moteur == null) return;
            Avancer(courir: false);
            var moteur = _joueur.Moteur;
            if (!_sautDeclenche)
            {
                // Élan jusqu'à vitesse de marche établie, au sol.
                bool pret = t >= 0.75 &&
                    moteur.Etat == EtatPersonnage.AuSol &&
                    VitesseMoteur() >=
                        3.0f * _facteurVitesseArene;
                if (!pret && t < 1.4) return;
                if (moteur.Etat != EtatPersonnage.AuSol)
                {
                    if (t < 2.5) return;
                    Echec("saut jamais déclenchable : état=" +
                        moteur.Etat + " vitesse=" +
                        Fmt(VitesseMoteur()));
                    AllerPhase(Phase.Incantation, 5f);
                    return;
                }
                _sautDeclenche = true;
                _tSaut = EditorApplication.timeSinceStartup;
                // Espace TENU jusqu'après le sommet : le saut
                // variable coupe la montée au relâchement
                // (vy x 0,45 si vy > 2,5) — l'impulsion 2 frames
                // donnait 0,44 m au lieu de 1,35 m.
                _sautTenu = true;
                if (_repliApi) _sautRepli = true;
                Journal("Saut déclenché, Espace tenu vitesse=" +
                    Fmt(VitesseMoteur()) + " auSol=" + moteur.AuSol);
                return;
            }
            double ts = EditorApplication.timeSinceStartup - _tSaut;
            if (moteur.Etat == EtatPersonnage.EnLAir)
                _sautEnAirVu = true;
            if (_sautTenu && _sautEnAirVu &&
                moteur.Velocite.y <= 0.2f)
            {
                _sautSommetVu = true;
                _sautTenu = false; // relâchement après le sommet
                Journal("Sommet du saut passé à t=" +
                    Fmt((float)ts) + " s vy=" +
                    Fmt(moteur.Velocite.y) +
                    " : Espace relâché, hauteurAuDessusSol=" +
                    Fmt(_mesures.HauteurMax) + " m");
            }
            if (_sautTenu && ts > 1.0)
            {
                _sautTenu = false;
                Journal("Espace relâché par timeout saut à t=" +
                    Fmt((float)ts) + " s état=" + moteur.Etat);
            }
            CaptureA("14-saut-montee", ts, 0.24);
            CaptureA("15-saut-sommet-chute", ts, 0.46);
            CaptureA("16-saut-atterrissage", ts, 0.95);
            bool atterri = _sautEnAirVu &&
                moteur.Etat == EtatPersonnage.AuSol && ts > 0.55;
            if (!atterri && ts < 1.9) return;
            _sautTenu = false;
            ResumerPhase("saut");
            if (!_mesures.EnLAirVu && !_sautEnAirVu)
                Echec("jamais EnLAir pendant le saut");
            if (_mesures.HauteurMax < 0.95f)
                Echec("hauteur de saut seulement " +
                    Fmt(_mesures.HauteurMax) +
                    " m au-dessus du sol (hauteurSaut moteur " +
                    "1,35, Espace tenu jusqu'au sommet=" +
                    _sautSommetVu + ")");
            if (!_mesures.EtatsVus.Contains("Saut"))
                Avertir("état Saut jamais échantillonné (états : " +
                    EtatsVusTexte() + ")");
            VerifierJambes("saut", attaque: false,
                locomotion: false);
            _decalageYawCible = DecalageTroisQuartsDeg;
            AllerPhase(Phase.Incantation, 5f);
        }

        static void TickIncantation(double t)
        {
            if (_joueur == null || _joueur.Anim == null) return;
            Arreter();
            _decalageYawCible = DecalageTroisQuartsDeg;
            if (!_sortDeclenche)
            {
                if (VitesseMoteur() >= 0.35f && t < 1.5) return;
                if (_joueur.Anim.Attacking && t < 2.5) return;
                ChoisirSort();
                if (_toucheSort <= 0)
                {
                    Journal("Incantation sautée : aucun sort à " +
                        "incantation lançable dans la barre actuelle " +
                        "(niveau " + _joueur.Niveau + " classe " +
                        _joueur.ClasseId + " SP=" + _joueur.Sp +
                        "/" + _joueur.SpMax +
                        "), progression non modifiée pour la QA.");
                    ChangerPhase(Phase.FinAttente);
                    return;
                }
                _sortDeclenche = true;
                _tSort = EditorApplication.timeSinceStartup;
                _spAvantSort = _joueur.Sp;
                _rechargeAvantSort =
                    _joueur.RechargeRestante(_slugSort);
                _tentativesSort = 0;
                _frameProchaineTentativeSort = Time.frameCount;
                _barreExtension = BarrePriseParExtension(
                    _toucheSort);
                if (_barreExtension != null)
                    Journal("Barre touche " + _toucheSort +
                        " prise par " + _barreExtension +
                        " : injection Digit sautée (elle partirait " +
                        "dans l'extension, SP/recharge T1 " +
                        "inchangeables), API JoueurT1 nommée " +
                        "directement.");
                Journal("Incantation à prouver : sort " +
                    _slugSort + " touche " + _toucheSort +
                    " incantation=" + Fmt(_incantationSort) +
                    " s coutSP=" + _coutSort + " rechargeSort=" +
                    Fmt(_rechargeSort) + " SP avant=" +
                    _spAvantSort + " recharge avant=" +
                    Fmt(_rechargeAvantSort) + " enIncantation=" +
                    _joueur.EnIncantation + " attacking=" +
                    _joueur.Anim.Attacking + " etat=" +
                    EtatAnimator());
                return;
            }
            // Preuve d'incantation, quelle que soit la voie :
            // EnIncantation / présentation / état Incantation.
            bool enIncantation = _joueur.EnIncantation ||
                _joueur.Anim.EnIncantationPresentation ||
                _mesures.EtatsVus.Contains("Incantation");
            if (enIncantation && !_incantationVue)
            {
                _incantationVue = true;
                _tSortProuve =
                    EditorApplication.timeSinceStartup;
                _toucheSortTenue = null;
                Journal("Incantation VUE pour " + _slugSort +
                    " (tentatives injection=" + _tentativesSort +
                    " apiEssayee=" + _sortApiEssayee + ") SP=" +
                    _joueur.Sp + " (avant " + _spAvantSort +
                    ") recharge=" +
                    Fmt(_joueur.RechargeRestante(_slugSort)) +
                    " etat=" + EtatAnimator());
            }
            if (!_incantationVue)
            {
                // Injection répétée avec relâchements francs
                // (front montant à chaque tentative, au moins
                // 4 frames joueur entre tentatives), puis API
                // publique nommée si l'injection reste muette.
                double ecoule =
                    EditorApplication.timeSinceStartup - _tSort;
                if (!_repliApi && _tentativesSort < 3 &&
                    _barreExtension == null)
                {
                    if (_toucheSortTenue.HasValue)
                    {
                        if (EditorApplication.timeSinceStartup -
                                _tTentativeSort > 0.18)
                        {
                            _toucheSortTenue = null;
                            _frameProchaineTentativeSort =
                                Time.frameCount + 4;
                        }
                    }
                    else if (Time.frameCount >=
                             _frameProchaineTentativeSort)
                    {
                        _tentativesSort++;
                        _tTentativeSort =
                            EditorApplication.timeSinceStartup;
                        _toucheSortTenue =
                            Key.Digit1 + (_toucheSort - 1);
                        Journal("Tentative injection sort n°" +
                            _tentativesSort + " touche " +
                            _toucheSortTenue.Value +
                            " tenue, Keyboard.current=" +
                            (Keyboard.current != null
                                ? Keyboard.current.name : "null") +
                            " SP=" + _joueur.Sp + " recharge=" +
                            Fmt(_joueur.RechargeRestante(
                                _slugSort)));
                    }
                    return;
                }
                _toucheSortTenue = null;
                if (!_sortApiEssayee)
                {
                    _sortApiEssayee = true;
                    if (_repliApi)
                    {
                        // Réactiver JoueurT1 : LanceurSorts.Tick
                        // vit dans son Update, la résolution
                        // doit vivre comme en jeu.
                        _joueur.enabled = true;
                        Journal("Repli API : JoueurT1 réactivé " +
                            "pour l'incantation (LanceurSorts." +
                            "Tick dans Update).");
                    }
                    bool ok = _joueur.LancerSortBarre(_toucheSort);
                    Journal("API publique nommée JoueurT1." +
                        "LancerSortBarre(" + _toucheSort + ")=" +
                        ok + " sort=" + _slugSort + " SP=" +
                        _joueur.Sp + " (avant " + _spAvantSort +
                        ", cout " + _coutSort + ") recharge=" +
                        Fmt(_joueur.RechargeRestante(_slugSort)) +
                        " (avant " + Fmt(_rechargeAvantSort) +
                        ") enIncantation=" +
                        _joueur.EnIncantation + " attacking=" +
                        _joueur.Anim.Attacking + " etat=" +
                        EtatAnimator());
                    if (ok && !_incantationVue)
                    {
                        _incantationVue = true;
                        _tSortProuve =
                            EditorApplication.timeSinceStartup;
                    }
                    return;
                }
                if (ecoule > 2.5)
                {
                    Echec("incantation jamais vue pour " +
                        _slugSort + " malgré injection x" +
                        _tentativesSort + " + API LancerSortBarre" +
                        " (SP=" + _joueur.Sp + "/" + _coutSort +
                        " recharge=" +
                        Fmt(_joueur.RechargeRestante(_slugSort)) +
                        " attacking=" + _joueur.Anim.Attacking +
                        " états : " + EtatsVusTexte() + ")");
                    ChangerPhase(Phase.FinAttente);
                }
                return;
            }
            double ts = EditorApplication.timeSinceStartup -
                _tSortProuve;
            CaptureA("17-incantation-milieu", ts,
                Math.Max(0.12, _incantationSort * 0.5));
            CaptureA("18-incantation-resolution", ts,
                _incantationSort + 0.32);
            bool resolu = ts >= _incantationSort &&
                !_joueur.EnIncantation;
            if (resolu && !_resolutionVue)
            {
                _resolutionVue = true;
                Journal("Résolution incantation " + _slugSort +
                    " à t=" + Fmt((float)ts) + " s SP=" +
                    _joueur.Sp + " (avant " + _spAvantSort +
                    ") recharge=" +
                    Fmt(_joueur.RechargeRestante(_slugSort)) +
                    " etatSortVu=" +
                    _mesures.EtatsVus.Contains("Sort") +
                    " etat=" + EtatAnimator());
            }
            if (ts < _incantationSort + 1.1) return;
            ResumerPhase("incantation");
            if (!_resolutionVue)
                Echec("résolution d'incantation jamais vue pour " +
                    _slugSort + " (enIncantation=" +
                    _joueur.EnIncantation + ")");
            bool spDepense = _joueur.Sp < _spAvantSort ||
                _joueur.RechargeRestante(_slugSort) > 0f;
            if (!spDepense)
                Echec("sort " + _slugSort + " non prouvé par " +
                    "SP/recharge : SP=" + _joueur.Sp + " (avant " +
                    _spAvantSort + ") recharge=" +
                    Fmt(_joueur.RechargeRestante(_slugSort)));
            if (!_mesures.EtatsVus.Contains("Sort"))
                Avertir("état Sort de résolution non échantillonné");
            VerifierJambes("incantation", attaque: false,
                locomotion: false);
            ChangerPhase(Phase.FinAttente);
        }

        // Une extension T2/T3 qui possède la barre écoute aussi
        // Digit1-5 et consomme la touche (JoueurT1 désactivé le
        // temps d'une frame) : l'injection prouverait alors le
        // sort de l'extension, pas celui de JoueurT1, et le
        // SP/recharge T1 resteraient inchangés. Détecté et
        // journalisé, API nommée directement dans ce cas.
        static string BarrePriseParExtension(int touche1a5)
        {
            if (_joueur == null) return null;
            var t2 = _joueur.GetComponent<ExtensionJoueurT2>();
            if (t2 != null && t2.enabled && t2.PrendreBarre &&
                !string.IsNullOrEmpty(t2.SortBarre(touche1a5)))
                return "ExtensionJoueurT2 (" +
                    t2.SortBarre(touche1a5) + ")";
            var t3 = _joueur.GetComponent<ExtensionJoueurT3>();
            if (t3 != null && t3.enabled && t3.PrendreBarre &&
                !string.IsNullOrEmpty(t3.SortBarre(touche1a5)))
                return "ExtensionJoueurT3 (" +
                    t3.SortBarre(touche1a5) + ")";
            return null;
        }

        static void ChoisirSort()
        {
            _toucheSort = 0;
            if (_joueur == null) return;
            var catalogue = CatalogueGameplay.Charger();
            for (int touche = 1; touche <= 5; touche++)
            {
                string slug = _joueur.SortBarre(touche);
                if (string.IsNullOrEmpty(slug)) continue;
                var sort = catalogue.Sort(slug);
                if (sort == null) continue;
                Journal("Sort barre " + touche + " " + slug +
                    " placement=" + sort.placement + " incantation=" +
                    Fmt(sort.incantation) + " coutSP=" +
                    sort.coutSP + " SP=" + _joueur.Sp +
                    " recharge=" + Fmt(sort.recharge) +
                    " rechargeRestante=" +
                    Fmt(_joueur.RechargeRestante(slug)));
                // Non offensif seulement : un sort target sans
                // monstre à portée est refusé par LancerSortBarre,
                // et l'arène QA est volontairement sans monstre.
                // SP suffisant et recharge écoulée exigés pour
                // que la preuve SP/recharge soit sans ambiguïté.
                bool offensif = sort.placement == "target" ||
                    (sort.placement == "front" &&
                     sort.impactCentreTorse);
                if (!offensif && sort.incantation > 0.2f &&
                    _joueur.Sp >= sort.coutSP &&
                    _joueur.RechargeRestante(slug) <= 0f &&
                    _toucheSort <= 0)
                {
                    _toucheSort = touche;
                    _slugSort = slug;
                    _incantationSort = sort.incantation;
                    _coutSort = sort.coutSP;
                    _rechargeSort = sort.recharge;
                }
            }
        }

        // Seuils jambes nommés (Dave, 2026-12-17) : pied sous
        // -0,15 m rel. joueur = jambes enterrées ; bassin
        // d'attaque sous 0,65 m = personnage écrasé dans le
        // sol pendant le coup (0,55 m mesuré au combo3 du
        // 15 h 17, pied -0,26 m : échecs d'animation à montrer,
        // pas à masquer) ; jambe figée en locomotion = trajet
        // des pieds quasi nul ou gel > 0,20 s en avançant
        // (QA 15 h 35 : gel 0,83 s marche / 0,54 s course
        // passait sous l'ancien seuil 0,85 s, bilan OK a tort,
        // pose split figee en translation captures 03/04,
        // 06/07 ; cause loopTime absent des clips *_Loop).
        static void VerifierJambes(string phase, bool attaque,
            bool locomotion)
        {
            if (_piedG == null || _piedD == null)
            {
                Avertir(phase + " : jambes non mesurées (os absents)");
                return;
            }
            if (locomotion && _mesures.EcartPiedsMax < 0.30f)
                Echec(phase + " : écart maximal des pieds seulement " +
                    Fmt(_mesures.EcartPiedsMax) +
                    " m, foulée jambes quasi figée ?");
            if (_mesures.PiedYMin < -0.15f)
                Echec(phase + " : pied le plus bas à " +
                    Fmt(_mesures.PiedYMin) +
                    " m sous l'origine joueur (seuil -0,15, " +
                    "jambes enterrées)");
            if (_mesures.BassinYMin != float.MaxValue)
            {
                if (attaque && _mesures.BassinYMin < 0.65f)
                    Echec(phase + " : bassin d'attaque à " +
                        Fmt(_mesures.BassinYMin) +
                        " m rel. joueur (seuil 0,65, personnage " +
                        "écrasé pendant le coup)");
                else if (_mesures.BassinYMax > 1.35f)
                    Avertir(phase + " : bassin rel. joueur entre " +
                        Fmt(_mesures.BassinYMin) + " et " +
                        Fmt(_mesures.BassinYMax) +
                        " m, à comparer visuellement aux captures");
            }
            if (locomotion)
            {
                if (_mesures.TrajetPieds < 1.0f)
                    Echec(phase + " : jambe figée, trajet des " +
                        "pieds rel. joueur seulement " +
                        Fmt(_mesures.TrajetPieds) +
                        " m sur la phase");
                if (_mesures.TempsPiedsFigesMax > 0.20f)
                    Echec(phase + " : pieds figés " +
                        Fmt(_mesures.TempsPiedsFigesMax) +
                        " s en avançant (seuil 0,20 s, pose " +
                        "gelée/glissement, boucle clip ?)");
            }
        }

        static bool EtatLocomotionVu()
            => _mesures.EtatsVus.Contains("Marche") ||
               _mesures.EtatsVus.Contains("Course") ||
               _mesures.EtatsVus.Contains("Sprint");

        static string EtatsVusTexte()
        {
            var liste = new List<string>(_mesures.EtatsVus);
            liste.Sort();
            return liste.Count == 0 ? "aucun"
                : string.Join(",", liste.ToArray());
        }

        static void ResumerPhase(string nom)
        {
            var m = _mesures;
            Vector3 posActuelle = _joueur != null
                ? _joueur.transform.position : m.PosDepart;
            float distance = Vector3.Distance(
                new Vector3(m.PosDepart.x, 0f, m.PosDepart.z),
                new Vector3(posActuelle.x, 0f, posActuelle.z));
            Journal("Résumé " + nom + " : distance=" + Fmt(distance) +
                " m vitesseMin=" + Fmt(m.VitesseMin == float.MaxValue
                    ? 0f : m.VitesseMin) + " vitesseMax=" +
                Fmt(m.VitesseMax) + " tempsArret=" +
                Fmt(m.TempsArret) + " s ecartPiedsMax=" +
                Fmt(m.EcartPiedsMax) + " m piedYMin=" +
                Fmt(m.PiedYMin == float.MaxValue ? 0f : m.PiedYMin) +
                " bassinY=[" + Fmt(m.BassinYMin == float.MaxValue
                    ? 0f : m.BassinYMin) + "," + Fmt(m.BassinYMax) +
                "] hauteurAuDessusSolMax=" + Fmt(m.HauteurMax) +
                " trajetPieds=" + Fmt(m.TrajetPieds) +
                " gelPiedsMax=" + Fmt(m.TempsPiedsFigesMax) +
                " s movingVu=" + m.MovingVu + " attackingVu=" +
                m.AttackingVu + " états=" + EtatsVusTexte());
        }

        // --- Pilotage unifié : injection virtuelle ou repli API ---
        static void Avancer(bool courir)
        {
            _intentionRepli = _directionArene;
            _courirRepli = courir;
            _touchesTenues.Clear();
            // Caméra profil : droite caméra = direction du
            // couloir (voir Installer), donc D avance le long
            // du couloir quelle que soit son orientation.
            _touchesTenues.Add(Key.D);
            if (courir) _touchesTenues.Add(Key.LeftShift);
        }

        static void Arreter()
        {
            _intentionRepli = Vector3.zero;
            _courirRepli = false;
            _touchesTenues.Clear();
            // Espace tenu / touche de sort tenue ne sont PAS
            // relâchés ici : leur relâchement est explicite
            // (sommet du saut, fin de tentative de sort).
        }

        static void ClicAttaque()
        {
            _clicPreuveEnAttente = true;
            _attaquePreuveVue = false;
            _tClicPreuve = EditorApplication.timeSinceStartup;
            if (_repliApi)
            {
                // API publique existante, nommée : même chemin que
                // le clic dans JoueurT1.Update, sans l'événement.
                if (_joueur != null) _joueur.AttaqueBase();
                return;
            }
            _clicFramesRestantes = 2;
        }

        static void QueueAppareilsVirtuels()
        {
            if (_clavierVirtuel == null || _sourisVirtuelle == null)
                return;
            if (Time.frameCount == _dernierFrameQueue) return;
            _dernierFrameQueue = Time.frameCount;
            var touches = new List<Key>(_touchesTenues);
            // Touches tenues hors déplacement : Espace jusqu'après
            // le sommet, Digit du sort pendant la tentative.
            if (_sautTenu && !touches.Contains(Key.Space))
                touches.Add(Key.Space);
            if (_toucheSortTenue.HasValue &&
                !touches.Contains(_toucheSortTenue.Value))
                touches.Add(_toucheSortTenue.Value);
            InputSystem.QueueStateEvent(_clavierVirtuel,
                new KeyboardState(touches.ToArray()));
            // Position centre écran : aucun bouton HUD visé, seul
            // ClicGaucheAppuye compte pour l'attaque de base.
            var souris = new MouseState
            {
                position = new Vector2(960f, 540f),
                buttons = (ushort)(_clicFramesRestantes > 0 ? 1 : 0),
            };
            if (_clicFramesRestantes > 0) _clicFramesRestantes--;
            InputSystem.QueueStateEvent(_sourisVirtuelle, souris);
        }

        static void ActiverRepliApi(string raison)
        {
            _repliApi = true;
            _modePilotage = "REPLI API MOTEUR (injection échouée)";
            Journal("REPLI API MOTEUR activé : " + raison);
            Journal("Repli = MoteurPhysiquePersonnage." +
                "DefinirIntention + JoueurT1.AttaqueBase/" +
                "LancerSortBarre publics ; JoueurT1 désactivé pour " +
                "ne pas écraser l'intention (réactivé pour " +
                "l'incantation), queue de Deplacement reproduite " +
                "(Moving/Vitesse/EnLAir, blocage incantation " +
                "seulement, marche continue pendant l'attaque).");
            _touchesTenues.Clear();
            _sautTenu = false;
            _toucheSortTenue = null;
            _clicFramesRestantes = 0;
            RetirerAppareilsVirtuels();
            if (_joueur != null) _joueur.enabled = false;
        }

        static void AppliquerRepliApi()
        {
            if (_joueur == null || _joueur.Moteur == null ||
                _joueur.Anim == null) return;
            var moteur = _joueur.Moteur;
            var anim = _joueur.Anim;
            // Miroir exact de JoueurT1.Deplacement actuel :
            // seule l'incantation bloque le déplacement, la
            // marche continue pendant l'attaque de base (Dave,
            // 2026-12-17). Espace tenu = monter tenu jusqu'après
            // le sommet, relâchement seulement ensuite.
            bool bloque = _joueur.EnIncantation;
            moteur.DefinirIntention(
                bloque ? Vector3.zero : _intentionRepli,
                _courirRepli && !bloque,
                _sautRepli && !bloque,
                monter: _sautTenu,
                descendre: false,
                sautRelache: false);
            _sautRepli = false;
            if (_intentionRepli.sqrMagnitude > 0.01f && !bloque)
            {
                float vitesseAngulaire = moteur.AuSol ? 720f : 540f;
                _joueur.transform.rotation = Quaternion.RotateTowards(
                    _joueur.transform.rotation,
                    Quaternion.LookRotation(_intentionRepli),
                    vitesseAngulaire * Time.deltaTime);
                anim.FaceTowards(_intentionRepli);
            }
            else if (moteur.VitesseHorizontale > 1.2f)
                anim.FaceTowards(moteur.Velocite);
            anim.Moving = moteur.VitesseHorizontale > 0.35f;
            anim.VitesseHorizontale = moteur.VitesseHorizontale;
            anim.VitesseVerticale = moteur.Velocite.y;
            anim.EnLAir = moteur.Etat == EtatPersonnage.EnLAir;
            anim.Nage = moteur.Etat == EtatPersonnage.Nage ||
                        moteur.Etat == EtatPersonnage.SousLEau;
            anim.Glisse = moteur.Glisse;
            anim.Enfoncement = moteur.AuSol
                ? moteur.Proprietes.enfoncement : 0f;
            anim.HauteurAuDessusSol = moteur.HauteurAuDessusSol;
        }

        static void RetirerAppareilsVirtuels()
        {
            try
            {
                if (_clavierVirtuel != null)
                {
                    InputSystem.QueueStateEvent(_clavierVirtuel,
                        new KeyboardState());
                    InputSystem.RemoveDevice(_clavierVirtuel);
                }
                if (_sourisVirtuelle != null)
                {
                    InputSystem.QueueStateEvent(_sourisVirtuelle,
                        new MouseState
                        {
                            position = new Vector2(960f, 540f),
                            buttons = 0,
                        });
                    InputSystem.RemoveDevice(_sourisVirtuelle);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[QA animations] Retrait appareils " +
                    "virtuels : " + e.Message);
            }
            _clavierVirtuel = null;
            _sourisVirtuelle = null;
        }

        // --- Échantillonnage état + os ---
        static float VitesseMoteur()
            => _joueur != null && _joueur.Moteur != null
                ? _joueur.Moteur.VitesseHorizontale : 0f;

        static readonly string[] NomsEtats =
        {
            "Idle", "Marche", "Course", "Sprint", "Attaque",
            "Attaque2", "Attaque3", "Incantation", "Sort", "Touche",
            "Esquive", "Atterrissage", "Saut", "NageIdle", "Nage",
            "Mort",
        };

        static string NomEtat(AnimatorStateInfo info)
        {
            foreach (string nom in NomsEtats)
                if (info.IsName(nom)) return nom;
            return "hash" + info.shortNameHash.ToString(
                CultureInfo.InvariantCulture);
        }

        static string EtatAnimator()
        {
            if (_animator == null) return "absent";
            if (_animator.runtimeAnimatorController == null)
                return "sans-controleur";
            var courant = _animator.GetCurrentAnimatorStateInfo(0);
            string texte = NomEtat(courant) + " norm=" +
                Fmt(courant.normalizedTime);
            if (_animator.IsInTransition(0))
                texte += "->" + NomEtat(
                    _animator.GetNextAnimatorStateInfo(0));
            return texte;
        }

        static void Echantillonner(float dt)
        {
            if (_joueur == null || _animator == null ||
                _joueur.Moteur == null || _joueur.Anim == null ||
                _animator.runtimeAnimatorController == null)
                return;
            float vitesse = VitesseMoteur();
            if (_joueur.Anim.Attacking && _clicPreuveEnAttente)
            {
                _attaquePreuveVue = true;
                _clicPreuveEnAttente = false;
            }
            // Sol sous le joueur (throttlé) : hauteur de saut
            // mesurée au-dessus du sol réel, pas relative au
            // départ de phase (pente du couloir).
            double maintenant = EditorApplication.timeSinceStartup;
            if (maintenant - _dernierSolEchantillon > 0.05)
            {
                _dernierSolEchantillon = maintenant;
                float solY;
                Collider solCol;
                TypeSurface surface;
                Vector3 pos = _joueur.transform.position;
                if (EssayerSol(pos, pos.y, out solY, out solCol,
                        out surface))
                {
                    _solSousJoueurY = solY;
                    _solSousJoueurValide = true;
                }
            }
            var courant = _animator.GetCurrentAnimatorStateInfo(0);
            string nomCourant = NomEtat(courant);
            string nomSuivant = _animator.IsInTransition(0)
                ? NomEtat(_animator.GetNextAnimatorStateInfo(0))
                : null;
            foreach (var m in new[] { _mesures, _mesuresCombo })
            {
                if (m == null) continue;
                if (m == _mesuresCombo && !_clicCombo1) continue;
                m.VitesseMin = Mathf.Min(m.VitesseMin, vitesse);
                m.VitesseMax = Mathf.Max(m.VitesseMax, vitesse);
                if (vitesse < 0.35f) m.TempsArret += dt;
                if (_joueur.Anim.Moving) m.MovingVu = true;
                if (_joueur.Anim.Attacking) m.AttackingVu = true;
                if (_joueur.Moteur.Etat == EtatPersonnage.EnLAir)
                    m.EnLAirVu = true;
                m.EtatsVus.Add(nomCourant);
                if (nomSuivant != null) m.EtatsVus.Add(nomSuivant);
                if (_solSousJoueurValide)
                    m.HauteurMax = Mathf.Max(m.HauteurMax,
                        _joueur.transform.position.y -
                        _solSousJoueurY);
                if (_piedG != null && _piedD != null)
                {
                    Vector3 ecart = _piedG.position - _piedD.position;
                    ecart.y = 0f;
                    m.EcartPiedsMax = Mathf.Max(
                        m.EcartPiedsMax, ecart.magnitude);
                    float piedY = Mathf.Min(
                        _piedG.position.y, _piedD.position.y) -
                        _joueur.transform.position.y;
                    m.PiedYMin = Mathf.Min(m.PiedYMin, piedY);
                    // Trajet + gel des pieds rel. joueur, une
                    // fois par frame joueur (l'éditeur peut
                    // ticker plusieurs fois par frame).
                    if (Time.frameCount != m.DernierFramePieds)
                    {
                        m.DernierFramePieds = Time.frameCount;
                        Vector3 relG = _joueur.transform
                            .InverseTransformPoint(
                                _piedG.position);
                        Vector3 relD = _joueur.transform
                            .InverseTransformPoint(
                                _piedD.position);
                        if (m.PiedsEchantillonnes)
                        {
                            float deplacement =
                                Vector3.Distance(relG,
                                    m.DernierPiedGRel) +
                                Vector3.Distance(relD,
                                    m.DernierPiedDRel);
                            m.TrajetPieds += deplacement;
                            if (vitesse > 2f &&
                                deplacement < 0.004f)
                            {
                                m.TempsPiedsFiges +=
                                    Mathf.Max(dt, 1f / 120f);
                                m.TempsPiedsFigesMax = Mathf.Max(
                                    m.TempsPiedsFigesMax,
                                    m.TempsPiedsFiges);
                            }
                            else
                                m.TempsPiedsFiges = 0f;
                        }
                        m.DernierPiedGRel = relG;
                        m.DernierPiedDRel = relD;
                        m.PiedsEchantillonnes = true;
                    }
                }
                if (_bassin != null)
                {
                    float bassinY = _bassin.position.y -
                                    _joueur.transform.position.y;
                    m.BassinYMin = Mathf.Min(m.BassinYMin, bassinY);
                    m.BassinYMax = Mathf.Max(m.BassinYMax, bassinY);
                }
            }
            bool changementEtat = nomCourant != _dernierEtatJournal;
            if (!changementEtat &&
                maintenant - _dernierEchantillonJournal < 0.25)
                return;
            _dernierEtatJournal = nomCourant;
            _dernierEchantillonJournal = maintenant;
            Journal("ech phase=" + _phase + " etat=" +
                EtatAnimator() + " paramVitesse=" +
                (_aParamVitesse
                    ? Fmt(_animator.GetFloat("Vitesse")) : "absent") +
                " vitesseMoteur=" + Fmt(vitesse) + " Moving=" +
                _joueur.Anim.Moving + " Attacking=" +
                _joueur.Anim.Attacking + " enIncantation=" +
                _joueur.EnIncantation + " auSol=" +
                _joueur.Moteur.AuSol + " pos=" +
                Fmt(_joueur.transform.position) +
                " piedG=" + PosRel(_piedG) + " piedD=" +
                PosRel(_piedD) + " bassin=" + PosRel(_bassin) +
                " mainG=" + PosRel(_mainG) + " mainD=" +
                PosRel(_mainD) + " camDist=" +
                Fmt(DistanceCameraJoueur()));
        }

        static string PosRel(Transform os)
        {
            if (os == null || _joueur == null) return "absent";
            return Fmt(_joueur.transform.InverseTransformPoint(
                os.position));
        }

        static string NomOs(Transform os)
            => os != null ? os.name : "absent";

        static void TrouverOs()
        {
            _piedG = _piedD = _bassin = _mainG = _mainD = null;
            if (_animator != null && _animator.avatar != null &&
                _animator.avatar.isHuman)
            {
                try
                {
                    _piedG = _animator.GetBoneTransform(
                        HumanBodyBones.LeftFoot);
                    _piedD = _animator.GetBoneTransform(
                        HumanBodyBones.RightFoot);
                    _bassin = _animator.GetBoneTransform(
                        HumanBodyBones.Hips);
                    _mainG = _animator.GetBoneTransform(
                        HumanBodyBones.LeftHand);
                    _mainD = _animator.GetBoneTransform(
                        HumanBodyBones.RightHand);
                }
                catch (Exception e)
                {
                    Journal("GetBoneTransform Humanoid en échec (" +
                        e.Message + "), repli recherche par nom.");
                }
            }
            Transform racine = _pres != null
                ? _pres.RacineSculptee : null;
            if (racine == null && _joueur != null)
                racine = _joueur.transform;
            if (racine == null) return;
            // Jamais ?? sur un Transform : un os détruit est un
            // faux null Unity que ?? laisserait passer.
            if (_piedG == null)
                _piedG = ChercherOs(racine, "foot_l", "Foot_L",
                    "LeftFoot", "mixamorig:LeftFoot");
            if (_piedD == null)
                _piedD = ChercherOs(racine, "foot_r", "Foot_R",
                    "RightFoot", "mixamorig:RightFoot");
            if (_bassin == null)
                _bassin = ChercherOs(racine, "hips", "Hips",
                    "pelvis", "Pelvis", "mixamorig:Hips");
            if (_mainG == null)
                _mainG = ChercherOs(racine, "hand_l", "Hand_L",
                    "LeftHand", "mixamorig:LeftHand");
            if (_mainD == null && _pres != null)
                _mainD = _pres.OsMainArme;
            if (_mainD == null)
                _mainD = ChercherOs(racine, "hand_r", "Hand_R",
                    "RightHand", "mixamorig:RightHand");
        }

        static Transform ChercherOs(Transform racine,
                                    params string[] noms)
        {
            if (racine == null) return null;
            foreach (string nom in noms)
                foreach (var t in racine.GetComponentsInChildren
                             <Transform>(true))
                    if (t.name == nom) return t;
            return null;
        }

        // --- Captures ---
        static void CaptureA(string slug, double t, double quand)
        {
            if (t >= quand) Capturer(slug);
        }

        static void Capturer(string slug)
        {
            if (!_capturesFaites.Add(slug)) return;
            // Cadrage prouvé à la capture : caméra QA à
            // 5,6 m, bottes et tête dans le cadre. Un écart
            // est un échec nommé, pas une capture illisible
            // découverte après coup sur la planche.
            PositionnerCameraQa(0f);
            string cadrage = "caméra QA absente";
            if (_cameraQa != null && _joueur != null)
            {
                Vector3 pos = _joueur.transform.position;
                Vector3 bottes = _cameraQa.WorldToViewportPoint(
                    pos + Vector3.up * 0.05f);
                Vector3 tete = _cameraQa.WorldToViewportPoint(
                    pos + Vector3.up * 1.85f);
                float dist = DistanceCameraJoueur();
                cadrage = "camDist=" + Fmt(dist) +
                    " bottesVP=(" + Fmt(bottes.x) + "," +
                    Fmt(bottes.y) + ") teteVP=(" + Fmt(tete.x) +
                    "," + Fmt(tete.y) + ")";
                bool lisible = dist >= 4.8f && dist <= 6.4f &&
                    bottes.z > 0f && tete.z > 0f &&
                    bottes.x > 0.04f && bottes.x < 0.96f &&
                    tete.x > 0.04f && tete.x < 0.96f &&
                    bottes.y > 0.04f && bottes.y < 0.96f &&
                    tete.y > 0.04f && tete.y < 0.98f;
                if (!lisible)
                    Echec("capture " + slug + " cadrage " +
                        "illisible : " + cadrage);
            }
            string nom = slug + "-" + DateTime.Now.ToString(
                "HHmmss-fff", CultureInfo.InvariantCulture) + ".png";
            string chemin = Path.Combine(_dossier, nom);
            if (!Application.isBatchMode)
            {
                // Vrai ScreenCapture, écriture fin de frame.
                ScreenCapture.CaptureScreenshot(chemin);
            }
            else
            {
                // Batchmode : ScreenCapture n'écrit rien (prouvé
                // QaBatchSoir 2026-12-16), rendu caméra QA.
                var cam = _cameraQa != null
                    ? _cameraQa : Camera.main;
                if (cam == null)
                {
                    Echec("capture batchmode impossible, " +
                        "Camera.main absente : " + nom);
                    return;
                }
                var rt = new RenderTexture(1920, 1080, 24);
                var ancienne = cam.targetTexture;
                var actif = RenderTexture.active;
                try
                {
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;
                    var tex = new Texture2D(1920, 1080,
                        TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                    tex.Apply();
                    File.WriteAllBytes(chemin, tex.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(tex);
                }
                finally
                {
                    cam.targetTexture = ancienne;
                    RenderTexture.active = actif;
                    rt.Release();
                    UnityEngine.Object.DestroyImmediate(rt);
                }
            }
            _fichiersCaptures.Add(chemin);
            Journal("capture " + nom + " phase=" + _phase +
                " etat=" + EtatAnimator() + " vitesse=" +
                Fmt(VitesseMoteur()) + " Moving=" +
                (_joueur != null && _joueur.Anim != null
                    ? _joueur.Anim.Moving.ToString() : "absent") +
                " Attacking=" +
                (_joueur != null && _joueur.Anim != null
                    ? _joueur.Anim.Attacking.ToString()
                    : "absent") + " pos=" +
                (_joueur != null
                    ? Fmt(_joueur.transform.position) : "absent") +
                " piedG=" +
                PosRel(_piedG) + " piedD=" + PosRel(_piedD) +
                " bassin=" + PosRel(_bassin) + " " + cadrage);
        }

        // --- Bilan / sortie ---
        static void BilanEtTerminer()
        {
            int presentes = 0;
            foreach (string chemin in _fichiersCaptures)
            {
                try
                {
                    var info = new FileInfo(chemin);
                    if (info.Exists && info.Length > 0) presentes++;
                    else Avertir("capture non confirmée sur disque : " +
                        Path.GetFileName(chemin));
                }
                catch (IOException) { /* écriture en cours */ }
            }
            if (_fichiersCaptures.Count == 0)
                Echec("aucune capture prise");
            Journal("Captures confirmées " + presentes + "/" +
                _fichiersCaptures.Count + " dans " + _dossier);
            Journal("Mode pilotage final : " + _modePilotage);
            if (_avertissements.Count > 0)
                Journal("Avertissements : " + string.Join(" | ",
                    _avertissements.ToArray()));
            Terminer(_echecs.Count == 0 ? "terminée OK"
                                         : "terminée avec échecs",
                     _echecs.Count == 0 ? 0 : 1);
        }

        static void Terminer(string raison, int codeSortie)
        {
            if (_terminaisonEnCours) return;
            _terminaisonEnCours = true;
            // Journal du bilan AVANT sortie Play : marqueur stable
            // pour la détection batchmode côté parent.
            Journal("BILAN QA animations play : " +
                (_echecs.Count == 0
                    ? "OK"
                    : "ÉCHECS " + string.Join(" | ",
                        _echecs.ToArray())) +
                " | " + raison + " | pilotage=" + _modePilotage +
                " | captures=" + _fichiersCaptures.Count +
                " | dossier=" + _dossier);
            Arreter();
            _sautTenu = false;
            _toucheSortTenue = null;
            RelacherCameraQa();
            RetirerAppareilsVirtuels();
            SessionState.SetBool(CleActif, false);
            _phase = Phase.Aucune;
            if (EditorApplication.isPlaying)
                EditorApplication.ExitPlaymode();
            Debug.Log("[QA animations] " + raison + ". Captures + " +
                "journal.txt dans " + _dossier);
            if (Application.isBatchMode)
                EditorApplication.Exit(codeSortie);
        }

        static void Echec(string raison)
        {
            _echecs.Add(raison);
            Journal("ÉCHEC " + raison);
        }

        static void Avertir(string texte)
        {
            _avertissements.Add(texte);
            Journal("AVERTISSEMENT " + texte);
        }

        static void Journal(string texte)
        {
            Debug.Log("[QA animations] " + texte);
            if (_dossier == null) return;
            try
            {
                File.AppendAllText(
                    Path.Combine(_dossier, "journal.txt"),
                    texte + Environment.NewLine);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[QA animations] Journal " +
                    "illisible : " + e.Message);
            }
        }

        static string Fmt(float v)
            => v.ToString("0.00", CultureInfo.InvariantCulture);

        static string Fmt(Vector3 v)
            => "(" + Fmt(v.x) + ", " + Fmt(v.y) + ", " +
               Fmt(v.z) + ")";
    }
}
