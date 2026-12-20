// Aubelia Online — T2 Intégration (2026-12-15, local seulement).
// COUTURE centrale des 4 lots T2 (Monde / Combat / Quêtes-Interface /
// Physique-Son) entre eux et avec T1, sans modifier aucun fichier T1
// ni T2. Deux modes, posés par le builder unique :
//  - modeComplet (scènes T2Foret/T2Falaises/T2Crypte) : ce pont tient
//    tout ce que PontEvenementsT1 tient en ville, mais avec les zones
//    T2. PontEvenementsT1 n'est PAS posé en scène T2 : sa zone déduite
//    de la position z (zone_fontaine/zone_abords_sud…) fausserait le
//    filtre de zone des quêtes T2, son mapping PNJ ignore les donneurs
//    T2 et sa mort renvoie en ville.
//  - mode ville (scène T1VilleAbords, racine T2 additive) : PontT1
//    garde la main (kills/loot/exp/PNJ T1) ; ce pont ajoute seulement
//    transitions forêt/raccourci, gates, donneurs T2 de l'épilogue,
//    chargement de l'extension v2 et continuité de sauvegarde.
//
// Transitions : TransitionZoneT2 (hooks Monde, chargement auto faux)
// -> vérificateur de gate branché ici (quete:/objet:/accordage:/
// tranche:) -> sauvegarde v1+v2 -> chargement de scène -> spawn sur
// l'ancrage cible + signal de zone aux quêtes + musique de zone.
// Spawn : transition en attente > position sauvée si la zone sauvée
// est cette scène > spawn par défaut de la zone (test direct d'une
// scène T2). En ville, une sauvegarde en zone T2 redirige vers cette
// scène à la position sauvée (continuité, jamais des coordonnées T2
// téléportées dans la ville par PontT1).
//
// Extension v2 : AssembleurT2 crée CoordinateurT2 mais ne charge
// jamais le sidecar ; ce pont le charge une fois (sans recharger le
// v1, la forge d'AssembleurT1 reste branchée) et réinjecte les flags
// dérivés des quêtes (rivière détournée, clé) dans RegistreFlagsT2.
// Événements boss/classe/accordage/sort appris -> sauvegarde v2.
// Unity absent de la VM : aucun Play prétendu, verdict PC de Dave.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Gameplay.T2Quetes;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T2;
using Aubelia.PortComplet.PhysiqueAudio;
using Aubelia.PortComplet.PhysiqueAudio.T1;
using Aubelia.PortComplet.PhysiqueAudio.T2;
using Aubelia.UI.T2;

namespace Aubelia.PortComplet.IntegrationT2
{
    [DefaultExecutionOrder(700)]
    public sealed class PontEvenementsT2 : MonoBehaviour, IPositionJoueurT1
    {
        [Tooltip("foret / falaises / crypte / ville (posé par le builder).")]
        public string zoneId = "foret";
        [Tooltip("Vrai en scène T2 (pont complet), faux en ville (additif).")]
        public bool modeComplet = true;
        [Tooltip("Ancrage de spawn par défaut de la zone.")]
        public string spawnDefaut = "spawn_depuis_abords";
        public DirecteurAudioT2 directeurAudioT2;
        public DirecteurAudioT1 directeurAudioT1;

        public static PontEvenementsT2 Instance { get; private set; }
        public bool Initialise { get; private set; }
        public RegistreFlagsT2 Flags { get; private set; }

        // Transition en attente (survit au chargement de scène).
        static string _zoneEnAttente = "";
        static string _spawnEnAttente = "";
        static bool _positionEnAttente;
        /// <summary>Arrivée explicite ville/Abords en attente de
        /// consommation : la continuité T4 en ville ne doit pas
        /// rediriger vers la carte élémentaire quittée.</summary>
        public static bool ArriveeSceneT1EnAttente =>
            _zoneEnAttente == "abords" || _zoneEnAttente == "ville";
        static Vector3 _posEnAttente;
        static float _rotEnAttente;

        CoordinateurT1 _coord1;
        CoordinateurT2 _coord2;
        AssembleurT2 _assembleur2;
        JoueurT1 _joueur;
        ExtensionJoueurT2 _extension;
        int _dernierPv = -1;
        float _timerPosition, _timerCombat, _timerSauvegarde;
        float _timerToastVanne; // message d'état différé à l'arrivée
        readonly Dictionary<ButinAuSolT1, ButinT1> _butinsEnAttente =
            new Dictionary<ButinAuSolT1, ButinT1>();

        // ---- IPositionJoueurT1 (mode complet seulement) ----
        string IPositionJoueurT1.ZoneId => zoneId;
        Vector3 IPositionJoueurT1.Position =>
            _joueur != null ? _joueur.transform.position : Vector3.zero;
        float IPositionJoueurT1.RotationY =>
            _joueur != null ? _joueur.transform.eulerAngles.y : 0f;
        void IPositionJoueurT1.Teleporter(string zone, Vector3 position,
                                          float rotationY)
        {
            if (_joueur == null) return;
            // Meme recalage au sol que Teleporter() : le coordinateur
            // T1 teleporte la position sauvee par cette interface a
            // l'init (chute infinie tournee T5 2026-12-16).
            Teleporter(position, rotationY);
        }

        void Awake()
        {
            Instance = this;
            // Garde naissance ville (Dave, 2026-12-17) : dans la
            // scène ville, ce pont est TOUJOURS additif. Une racine
            // reposée avec les défauts du champ (zoneId "foret",
            // modeComplet vrai, spawn forêt) forçait le premier
            // placement en forêt et réécrivait la zone sauvée.
            // Corrigé dès Awake, avant les abonnements OnEnable.
            string scene = SceneManager.GetActiveScene().name ?? "";
            if (scene.IndexOf("VilleAbords",
                    System.StringComparison.OrdinalIgnoreCase) >= 0
                && (modeComplet || zoneId != "ville"))
            {
                Debug.LogWarning("[T2/Intégration] Pont mal posé en "
                    + "ville (zone " + zoneId + ", modeComplet "
                    + modeComplet + ") : forcé additif ville/"
                    + "spawn_joueur, naissance en ville préservée.");
                zoneId = "ville";
                modeComplet = false;
                spawnDefaut = "spawn_joueur";
            }
        }

        void OnEnable()
        {
            TransitionZoneT2.OnTransitionDemandee += SurTransition;
            TransitionZoneT2.OnGateRefusee += SurGateRefusee;
            TransitionZoneT2.VerificateurGate = VerifierGate;
            EvenementsCombatT2.BossVaincu += SurBossVaincu;
            EvenementsCombatT2.PhaseBossChangee += SurPhaseBoss;
            EvenementsCombatT2.ClasseChangee += SurClasseChangee;
            EvenementsCombatT2.AccordageChange += SurAccordageChange;
            EvenementsCombatT2.SortAppris += SurSortAppris;
            if (!modeComplet)
            {
                // Ville : PontT1 garde kills/loot/PNJ T1 ; on ajoute
                // seulement la chaîne T2 (épilogue) sur l'interaction.
                EvenementsCombatT1.InteractionPnjDemandee +=
                    SurInteractionPnjVille;
                return;
            }
            EvenementsCombatT1.MonstreTue += SurMonstreTue;
            EvenementsCombatT1.ButinTombe += SurButinTombe;
            EvenementsCombatT1.ExperienceGagnee += SurExperienceCombat;
            EvenementsCombatT1.RessourcesJoueurChangees += SurRessources;
            EvenementsCombatT1.InteractionPnjDemandee += SurInteractionPnj;
            EvenementsCombatT1.JoueurMort += SurJoueurMort;
        }

        void OnDisable()
        {
            TransitionZoneT2.OnTransitionDemandee -= SurTransition;
            TransitionZoneT2.OnGateRefusee -= SurGateRefusee;
            if (TransitionZoneT2.VerificateurGate == VerifierGate)
                TransitionZoneT2.VerificateurGate = null;
            EvenementsCombatT2.BossVaincu -= SurBossVaincu;
            EvenementsCombatT2.PhaseBossChangee -= SurPhaseBoss;
            EvenementsCombatT2.ClasseChangee -= SurClasseChangee;
            EvenementsCombatT2.AccordageChange -= SurAccordageChange;
            EvenementsCombatT2.SortAppris -= SurSortAppris;
            if (Instance == this) Instance = null;
            if (!modeComplet)
            {
                EvenementsCombatT1.InteractionPnjDemandee -=
                    SurInteractionPnjVille;
                return;
            }
            EvenementsCombatT1.MonstreTue -= SurMonstreTue;
            EvenementsCombatT1.ButinTombe -= SurButinTombe;
            EvenementsCombatT1.ExperienceGagnee -= SurExperienceCombat;
            EvenementsCombatT1.RessourcesJoueurChangees -= SurRessources;
            EvenementsCombatT1.InteractionPnjDemandee -= SurInteractionPnj;
            EvenementsCombatT1.JoueurMort -= SurJoueurMort;
        }

        void Update()
        {
            if (!Initialise) { EssayerInitialiser(); return; }
            if (_timerSauvegarde > 0f)
            {
                _timerSauvegarde -= Time.deltaTime;
                if (_timerSauvegarde <= 0f && _coord2 != null)
                    _coord2.Sauver();
            }
            if (!modeComplet || _joueur == null) return;
            _timerPosition -= Time.deltaTime;
            if (_timerPosition <= 0f)
            {
                _timerPosition = 0.25f;
                var p = _joueur.transform.position;
                _coord1.Joueur.PosX = p.x; _coord1.Joueur.PosY = p.y;
                _coord1.Joueur.PosZ = p.z;
                _coord1.Joueur.RotationY = _joueur.transform.eulerAngles.y;
                _coord1.Joueur.ZoneId = zoneId;
            }
            if (_timerCombat > 0f)
            {
                _timerCombat -= Time.deltaTime;
                if (_timerCombat <= 0f) _coord1.EnCombat = false;
            }
            if (_timerToastVanne > 0f)
            {
                _timerToastVanne -= Time.deltaTime;
                if (_timerToastVanne <= 0f)
                {
                    var assembleur = FindFirstObjectByType<AssembleurT1>();
                    if (assembleur != null)
                        assembleur.AfficherToast(
                            "La rivière est détournée par la vanne de " +
                            "l'écluse, au nord-est. Tourne-la pour la " +
                            "refaire couler.");
                }
            }
        }

        void EssayerInitialiser()
        {
            var assembleur1 = FindFirstObjectByType<AssembleurT1>();
            _assembleur2 = FindFirstObjectByType<AssembleurT2>();
            _joueur = FindFirstObjectByType<JoueurT1>();
            if (assembleur1 == null || assembleur1.Coordinateur == null ||
                _assembleur2 == null || _assembleur2.Coordinateur == null ||
                _joueur == null)
                return; // assembleurs/bootstraps pas encore passés
            _coord1 = assembleur1.Coordinateur;
            _coord2 = _assembleur2.Coordinateur;
            if (directeurAudioT2 == null)
                directeurAudioT2 = FindFirstObjectByType<DirecteurAudioT2>();
            if (directeurAudioT1 == null)
                directeurAudioT1 = FindFirstObjectByType<DirecteurAudioT1>();
            Initialise = true;

            ChargerExtensionEtFlags();
            BrancherPhysiqueEtAmbiance();
            if (modeComplet) BrancherModeComplet();
            PlacerJoueur();
            SynchroniserExtension();
            RafraichirMarqueursEtMinimap();
            _coord2.EtatChange += RafraichirMarqueursEtMinimap;
            Debug.Log("[T2/Intégration] Pont branché, zone " + zoneId +
                      (modeComplet ? " (complet)" : " (ville, additif)") +
                      ", niveau " + _coord1.Joueur.Niveau + ".");
        }

        // Sidecar v2 chargé une fois, sans recharger le v1.
        void ChargerExtensionEtFlags()
        {
            int emplacement = _coord1.Emplacement;
            Flags = new RegistreFlagsT2(emplacement, _coord1.Joueur.Nom)
            { EcritureAutorisee = _coord1.SauvegardeAutorisee };
            RegistreFlagsPhysiqueAudio.Courant = Flags;
            if (_coord1.Sauvegarde.Existe(emplacement))
            {
                var d = _coord2.Sauvegarde.ChargerExtension(emplacement,
                    out string msg, out bool migree);
                if (d != null)
                {
                    _coord2.MarquerExtensionChargee(emplacement,
                                                    _coord1.Joueur.Nom);
                    SauvegardeT2.VersEtat(d, _coord1.Joueur, _coord2.Chaine,
                                          _coord2.Competences,
                                          _coord2.ZonesVisitees);
                    if (migree)
                    {
                        _coord2.Competences.ReprendreDepuisT1(_coord1.Joueur);
                        _timerSauvegarde = 0.5f; // pose le sidecar migré
                    }
                    Debug.Log("[T2/Intégration] Extension v2 : " + msg);
                }
                else
                {
                    _coord2.MarquerExtensionRefusee(emplacement, msg);
                    Debug.LogWarning("[T2/Intégration] Extension v2 " +
                                      "refusée : " + msg);
                }
            }
            // Flags dérivés des quêtes (source de vérité = chaîne T2).
            if (_coord2.Chaine.Terminees.Contains("secret_chute"))
                Flags.DefinirSilencieux("riviere_detournee", true);
            if (_coord1.Joueur.ObjetsQuete.Contains("cle_brume") ||
                _coord2.Chaine.Terminees.Contains("cle_brume"))
                Flags.DefinirSilencieux("cle_brume_obtenue", true);
            var manquants = _coord2.DeblocagesManquants();
            if (manquants.Count > 0 && _coord1.Joueur.Niveau >= 10)
                Debug.Log("[T2/Intégration] T2 verrouillée, il manque : " +
                          string.Join(", ", manquants));
        }

        void BrancherModeComplet()
        {
            if (_joueur.GetComponent<PousseurObjetsT1>() == null)
                _joueur.gameObject.AddComponent<PousseurObjetsT1>();
            _joueur.tag = "Player"; // triggers TransitionZoneT2 (Monde)
            _joueur.AttaqueBaseSurToucheF = false; // F = forge, clic = attaque
            _coord1.PositionJoueur = this;
            _coord1.Joueur.ZoneId = zoneId;
            if (directeurAudioT2 != null)
                directeurAudioT2.DefinirZone(ZoneAudio(zoneId));
        }

        static ZoneT2 ZoneAudio(string zone) => zone switch
        {
            "falaises" => ZoneT2.Falaises,
            "crypte" => ZoneT2.Crypte,
            _ => ZoneT2.Foret,
        };

        // Spawn : transition > position sauvée (même zone) > défaut.
        void PlacerJoueur()
        {
            // Arrivée explicite par portail intérieur (ville ou
            // intérieur) : le spawn portail du pont T1 prime, la
            // zone sauvée ne redirige pas (taverne -> ville ne
            // renvoie plus en forêt, Play 2026-12-16).
            if (IntegrationArt.PortailsInterieursArt
                    .ArriveeExpliciteRecente(
                        UnityEngine.SceneManagement.SceneManager
                            .GetActiveScene().name))
                return;
            var etat = _coord1.Joueur;
            string zoneSauvee = DefinitionsQuetesT2.NormaliserZone(etat.ZoneId);
            if (_zoneEnAttente == zoneId && _positionEnAttente)
            {
                Teleporter(_posEnAttente, _rotEnAttente);
                _positionEnAttente = false; _zoneEnAttente = "";
                SignalerArrivee();
                return;
            }
            // Ville et Abords partagent la scène T1 mais pas le
            // zoneId du pont ville ("ville") : un retour forêt ->
            // Abords pose _zoneEnAttente="abords", qui n'égalait
            // jamais zoneId. Le spawn n'était consommé par personne
            // et la continuité rechargeait la forêt dans le trigger
            // retour = boucle de rebond (audit 2026-12-16, P0).
            bool arriveeSceneT1 = !modeComplet &&
                (_zoneEnAttente == "abords" || _zoneEnAttente == "ville");
            if ((_zoneEnAttente == zoneId || arriveeSceneT1) &&
                !string.IsNullOrEmpty(_spawnEnAttente))
            {
                string zoneArrivee = _zoneEnAttente;
                var ancrage = Ancrage(_spawnEnAttente);
                if (ancrage != null)
                    Teleporter(ancrage.position,
                               ancrage.eulerAngles.y);
                else Debug.LogError("[T2/Intégration] Spawn cible absent : " +
                                    zoneArrivee + "/" + _spawnEnAttente);
                _spawnEnAttente = ""; _zoneEnAttente = "";
                if (arriveeSceneT1)
                {
                    // Zone sauvée = arrivée, jamais la forêt quittée :
                    // la continuité ne doit pas rediriger en arrière.
                    etat.ZoneId = zoneArrivee == "abords"
                        ? "zone_lisiere_foret" : "zone_fontaine";
                    EvenementsT1.SignalerZone(etat.ZoneId);
                    SauverArriveeImmediat(etat.ZoneId);
                    RafraichirMarqueursEtMinimap();
                }
                else SignalerArrivee();
                return;
            }
            // Naissance ville (Dave, 2026-12-17) : un personnage
            // neuf (niveau 1, 0 XP, aucune quête T1 terminée) dans
            // un état incohérent — zone T2/intérieur sans position
            // valide, ou zone ville chargée dans une scène T2 —
            // naît sur la place de la ville, jamais au spawn
            // forêt par défaut. Un personnage existant (toute
            // progression, ou vraie position sauvée en forêt)
            // n'est jamais déplacé par ce repli : la continuité
            // ci-dessous garde la main.
            bool personnageNeuf = etat.Niveau <= 1
                && etat.Experience == 0
                && _coord1.Chaine.Terminees.Count == 0;
            bool positionInvalide = EtatJoueurT1.PositionInvalide(
                etat.PosX, etat.PosY, etat.PosZ);
            bool zoneHorsVille = zoneSauvee == "foret"
                || zoneSauvee == "falaises" || zoneSauvee == "crypte"
                || (zoneSauvee != null
                    && zoneSauvee.StartsWith("interieur_"));
            if (personnageNeuf
                && ((zoneHorsVille && positionInvalide)
                    || (modeComplet
                        && EtatJoueurT1.EstZoneVille(etat.ZoneId))))
            {
                NaissanceVille(etat);
                return;
            }
            if (!modeComplet && zoneSauvee != null &&
                zoneSauvee.StartsWith("interieur_"))
            {
                // Continuite integration art : partie sauvee dans un
                // interieur Art P2, on y retourne par son entree
                // (spawn en attente consomme par le pont T1 dedans).
                string sceneInterieur =
                    IntegrationArt.PortailsInterieursArt
                        .ScenePourZone(zoneSauvee);
                if (Application.CanStreamedLevelBeLoaded(sceneInterieur))
                    IntegrationArt.PortailsInterieursArt
                        .DemanderChargement(zoneSauvee,
                            IntegrationArt.PortailsInterieursArt
                                .SpawnEntree(zoneSauvee));
                else Debug.LogWarning("[T2/Intégration] Sauvegarde en "
                    + zoneSauvee + " mais scène " + sceneInterieur
                    + " absente des BuildSettings : relancer le "
                    + "builder jeu complet (intérieurs Art P2).");
                return;
            }
            if (!modeComplet &&
                (zoneSauvee == "foret" || zoneSauvee == "falaises" ||
                 zoneSauvee == "crypte"))
            {
                // Continuité : la partie était en zone T2, on y retourne
                // à la position sauvée (PontT1 a pu téléporter les
                // coordonnées T2 dans la ville : on corrige en chargeant
                // la bonne scène, si elle est dans les BuildSettings).
                string scene = DonneesAncragesT2.ScenePourZone(zoneSauvee);
                if (!string.IsNullOrEmpty(scene) &&
                    Application.CanStreamedLevelBeLoaded(scene))
                {
                    _zoneEnAttente = zoneSauvee;
                    _positionEnAttente = true;
                    _posEnAttente = new Vector3(etat.PosX, etat.PosY,
                                                etat.PosZ);
                    _rotEnAttente = etat.RotationY;
                    SceneManager.LoadScene(scene);
                }
                else Debug.LogWarning("[T2/Intégration] Sauvegarde en " +
                    zoneSauvee + " mais scène " + scene + " absente des " +
                    "BuildSettings : relancer le builder T2 complet.");
                return;
            }
            if (modeComplet && zoneSauvee == zoneId &&
                new Vector3(etat.PosX, etat.PosY, etat.PosZ).sqrMagnitude > 1f)
            {
                var posSauvee = new Vector3(etat.PosX, etat.PosY,
                                            etat.PosZ);
                // Garde-fou (tournee T5 2026-12-16) : une position
                // sauvee hors sol (teleport QA, ancienne carte)
                // faisait tomber le joueur dans le vide a l'infini.
                // Pas de sol sous le point = spawn par defaut.
                float solY = float.NaN;
                foreach (var touche in Physics.RaycastAll(
                             posSauvee + Vector3.up * 30f, Vector3.down,
                             80f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (_joueur != null && touche.transform
                            .IsChildOf(_joueur.transform)) continue;
                    if (float.IsNaN(solY) || touche.point.y > solY)
                        solY = touche.point.y;
                }
                bool solSous = !float.IsNaN(solY);
                Debug.Log("[T2/Intégration] Spawn position sauvée "
                    + posSauvee + " sol=" + solY);
                if (solSous)
                {
                    // Recaler sur le sol reel : une position sauvee
                    // sous le terrain traversait le sol en chute.
                    posSauvee.y = solY + 0.1f;
                    Teleporter(posSauvee, etat.RotationY);
                    SignalerArrivee();
                    return;
                }
                Debug.LogWarning("[T2/Intégration] Position sauvée "
                    + "sans sol " + posSauvee + " en " + zoneId
                    + " : spawn par défaut.");
            }
            if (modeComplet)
            {
                var ancrage = Ancrage(spawnDefaut);
                if (ancrage != null)
                    Teleporter(ancrage.position, ancrage.eulerAngles.y);
                SignalerArrivee();
            }
        }

        // Repli naissance : état posé au spawn ville, puis
        // placement immédiat (scène ville) ou chargement de la
        // scène ville (scène T2). La sauvegarde suit par le timer
        // habituel, zone/position ville cette fois.
        void NaissanceVille(EtatJoueurT1 etat)
        {
            etat.PlacerNaissance();
            Debug.Log("[T2/Intégration] Personnage neuf, état "
                      + "incohérent : naissance ville au "
                      + "spawn_joueur (place/fontaine).");
            if (!modeComplet)
            {
                var ancrage = Ancrage("spawn_joueur");
                Vector3 cible = ancrage != null
                    ? ancrage.position
                    : new Vector3(EtatJoueurT1.PosNaissanceX,
                                  EtatJoueurT1.PosNaissanceY,
                                  EtatJoueurT1.PosNaissanceZ);
                Teleporter(cible, etat.RotationY);
                etat.PosX = cible.x; etat.PosY = cible.y;
                etat.PosZ = cible.z;
                EvenementsT1.SignalerZone(etat.ZoneId);
                _timerSauvegarde = 0.5f;
                RafraichirMarqueursEtMinimap();
                return;
            }
            if (Application.CanStreamedLevelBeLoaded("T1VilleAbords"))
            {
                _zoneEnAttente = ""; _spawnEnAttente = "";
                _positionEnAttente = false;
                SceneManager.LoadScene("T1VilleAbords");
            }
            else
                Debug.LogError("[T2/Intégration] Naissance ville "
                    + "impossible : scène T1VilleAbords absente des "
                    + "BuildSettings, relancer le builder jeu complet.");
        }

        void Teleporter(Vector3 position, float rotationY)
        {
            // Recalage au sol reel (tournee T5 2026-12-16) : la
            // position sauvee y=0 sous le terrain (sol 2,76 au spawn
            // foret) traversait le sol en chute infinie, y compris
            // via la position en attente de transition ville->foret.
            float solY = float.NaN;
            // Depart du rayon toujours au-dessus du terrain : une
            // position sauvee en pleine chute (y=-142, sauvegardee
            // par le timer pendant la chute) ne trouvait aucun sol.
            var departRayon = new Vector3(position.x,
                Mathf.Max(position.y, 40f) + 30f, position.z);
            foreach (var touche in Physics.RaycastAll(
                         departRayon, Vector3.down,
                         160f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (_joueur != null && touche.transform
                        .IsChildOf(_joueur.transform)) continue;
                if (float.IsNaN(solY) || touche.point.y > solY)
                    solY = touche.point.y;
            }
            if (!float.IsNaN(solY) && position.y < solY + 0.1f)
                position.y = solY + 0.1f;
            Debug.Log("[T2/Intégration] Teleporter " + position
                      + " sol=" + solY);
            _joueur.Moteur.Teleporter(position + Vector3.up * 0.2f);
            _joueur.transform.rotation = Quaternion.Euler(0f, rotationY, 0f);
            _joueur.PointReapparition = position + Vector3.up * 0.2f;
        }

        // Arrivée dans la zone : objectif Atteindre + zone visitée +
        // musique + sauvegarde de la nouvelle zone/position.
        void SignalerArrivee()
        {
            if (modeComplet)
            {
                _coord1.Joueur.ZoneId = zoneId;
                EvenementsT1.SignalerZone(zoneId);
                if (directeurAudioT2 != null)
                    directeurAudioT2.DefinirZone(ZoneAudio(zoneId));
                SauverArriveeImmediat(zoneId);
            }
            RafraichirMarqueursEtMinimap();
        }

        // Dave 2026-12-17 : l'arrivee explicite prime sur la
        // sauvegarde de position. Avant, save differe de 0,5 s +
        // zone perimee recopiee par CoordinateurT1.Sauver() :
        // stopper Play apres l'arrivee en ville relancait la
        // continuite vers la zone quittee (glace/foret). Ici :
        // zone + position reelles synchronisees, pont T1 aligne,
        // sauvegarde immediate, aucun timer.
        void SauverArriveeImmediat(string zoneArrivee)
        {
            if (_coord1 == null || _coord1.Joueur == null) return;
            var etat = _coord1.Joueur;
            etat.ZoneId = zoneArrivee;
            if (_joueur != null)
            {
                var p = _joueur.transform.position;
                etat.PosX = p.x; etat.PosY = p.y; etat.PosZ = p.z;
                etat.RotationY = _joueur.transform.eulerAngles.y;
            }
            var pont1 = FindFirstObjectByType<
                IntegrationT1.PontEvenementsT1>();
            if (pont1 != null
                && (zoneArrivee.StartsWith("zone_")
                    || zoneArrivee.StartsWith("interieur_")))
                pont1.DefinirZoneActuelle(zoneArrivee);
            _timerSauvegarde = 0f;
            if (_coord2 != null) _coord2.Sauver();
            Debug.Log("[T2/Intégration] Arrivée sauvée immédiatement : "
                      + zoneArrivee + " (" + etat.PosX.ToString("0.0")
                      + ", " + etat.PosZ.ToString("0.0") + ").");
        }

        Transform Ancrage(string nom)
        {
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (a.Nom == nom && (a.ZoneId == zoneId || !modeComplet))
                    return a.transform;
            return null;
        }

        // ---- Transitions et gates (hooks Monde) ----
        bool VerifierGate(string gate)
        {
            if (string.IsNullOrEmpty(gate)) return true;
            if (!Initialise || _coord2 == null) return false;
            int sep = gate.IndexOf(':');
            if (sep < 0) return false;
            string type = gate.Substring(0, sep);
            string valeur = gate.Substring(sep + 1);
            switch (type)
            {
                case "quete":
                    return _coord2.Chaine.Terminees.Contains(valeur);
                case "objet":
                    return _coord1.Joueur.ObjetsQuete.Contains(valeur) ||
                           (Flags != null &&
                            Flags.Lire(valeur + "_obtenue")) ||
                           _coord2.Chaine.Terminees.Contains(valeur);
                case "accordage":
                    // accordage:glace = élément eau = accordage rosée
                    // (message Godot du portail élémentaire).
                    string requis = valeur switch
                    {
                        "glace" or "eau" => "rosee",
                        "feu" => "braise",
                        "ombre" => "brume",
                        "terre" => "pierre",
                        _ => valeur,
                    };
                    return _coord1.Joueur.Niveau >= 8 &&
                           _coord1.Joueur.ElementChoisi == requis;
                case "tranche":
                    return false; // T3/T4 : jamais ouvert en silence
                default:
                    Debug.LogWarning("[T2/Intégration] Gate inconnu : " + gate);
                    return false;
            }
        }

        void SurGateRefusee(TransitionZoneT2 t)
        {
            if (!string.IsNullOrEmpty(t.messageRefus))
            {
                Debug.Log("[T2] " + t.messageRefus);
                var assembleur = FindFirstObjectByType<AssembleurT1>();
                if (assembleur != null)
                    assembleur.AfficherToast(t.messageRefus);
            }
            if (directeurAudioT2 != null) directeurAudioT2.PorteRefus();
        }

        void SurTransition(TransitionZoneT2 t)
        {
            if (!Initialise) return;
            string scene = DonneesAncragesT2.ScenePourZone(t.zoneCible);
            if (string.IsNullOrEmpty(scene))
            {
                Debug.LogWarning("[T2/Intégration] Zone " + t.zoneCible +
                    " pas encore construite (tranche future) : " +
                    "transition en attente, aucun chargement cassé.");
                return;
            }
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError("[T2/Intégration] Scène " + scene +
                    " absente des BuildSettings : relancer " +
                    "Aubelia > T2 > Construire T2 complet jouable.");
                return;
            }
            // Objectifs ordonnés : ouvrir la porte compte avant
            // d'atteindre la Crypte, même en traversant le trigger.
            if (t.zoneCible == "crypte")
                _coord2.ParlerPnj("interactable_porte_crypte");
            _zoneEnAttente = t.zoneCible;
            _spawnEnAttente = t.spawnCible;
            _positionEnAttente = false;
            // Destination d'abord (Dave 2026-12-17) : la
            // sauvegarde ecrite avant le chargement porte la
            // zone/spawn d'ARRIVEE, jamais la zone quittee.
            // Stopper Play pendant/apres le chargement ne peut
            // plus renvoyer a la glace/foret de depart.
            // PositionJoueur coupe : CoordinateurT1.Sauver()
            // recopiait sinon la zone perimee du pont courant.
            var etat = _coord1.Joueur;
            if (t.zoneCible == "ville")
            {
                etat.ZoneId = "zone_fontaine";
                etat.PosX = EtatJoueurT1.PosNaissanceX;
                etat.PosY = EtatJoueurT1.PosNaissanceY;
                etat.PosZ = EtatJoueurT1.PosNaissanceZ;
                etat.RotationY = EtatJoueurT1.RotationNaissance;
            }
            else if (t.zoneCible == "abords")
            {
                etat.ZoneId = "zone_lisiere_foret";
                etat.PosX = 2f; etat.PosY = 1f; etat.PosZ = -143f;
            }
            else
            {
                etat.ZoneId = t.zoneCible;
                foreach (var a in DonneesAncragesT2.PourZone(
                             t.zoneCible))
                    if (a.Nom == t.spawnCible)
                    {
                        etat.PosX = a.Position.x;
                        etat.PosY = 1f;
                        etat.PosZ = a.Position.z;
                        etat.RotationY = a.YawDeg;
                        break;
                    }
            }
            _coord1.PositionJoueur = null;
            _coord2.Sauver(); // v1 + v2, destination deja ecrite
            SceneManager.LoadScene(scene);
        }

        // ---- Interactions E (PointInteractionT2) ----
        // Vanne REVERSIBLE (2026-12-17) : tourner dans un sens
        // detourne (lit sec, grotte ouverte), tourner dans l'autre
        // refait couler la riviere. Deux flags distincts :
        // riviere_detournee = accomplissement de quete secret_chute,
        // jamais efface ; vanne_detournee (+ vanne_position_connue)
        // = position physique actuelle, seule relue au chargement.
        // Avant : vanne a sens unique, une sauvegarde detournee
        // restait a lit sec pour toujours (riviere "invisible").
        public void InteragirVanne()
        {
            if (!Initialise) return;
            var vanne = FindFirstObjectByType<VanneRiviereT2>();
            if (vanne == null) return;
            bool cibleDetournee = !vanne.Detournee;
            if (!vanne.DemanderBasculer()) return; // manoeuvre en cours
            var assembleurToast = FindFirstObjectByType<AssembleurT1>();
            if (assembleurToast != null)
                assembleurToast.AfficherToast(cibleDetournee
                    ? "Vanne tournée : la rivière part par le canal, " +
                      "le lit s'assèche."
                    : "Vanne remise normale : la rivière refait couler.");
            Flags.Ecrire("vanne_position_connue", true);
            Flags.Ecrire("vanne_detournee", cibleDetournee);
            if (cibleDetournee)
            {
                Flags.Ecrire("riviere_detournee", true);
                _coord2.ParlerPnj("interactable_vanne_riviere");
                Debug.Log("[T2] Vanne tournee : la riviere se detourne, " +
                          "le lit s'asseche.");
            }
            else
            {
                // Retour a la normale : pas de ParlerPnj (l'objectif
                // secret_chute ne se valide qu'au detournement), le
                // flag de quete reste acquis.
                Debug.Log("[T2] Vanne remise normale : la riviere " +
                          "refait couler, cascade et courant reviennent.");
            }
            _timerSauvegarde = 0.5f;
        }

        public void InteragirPorteCrypte()
        {
            if (!Initialise) return;
            if (!VerifierGate("objet:cle_brume"))
            {
                Debug.Log("[T2] Une porte de pierre scellée, serrure en " +
                          "forme de brume. Il faut la clé de brume.");
                if (directeurAudioT2 != null) directeurAudioT2.PorteRefus();
                return;
            }
            _coord2.ParlerPnj("interactable_porte_crypte");
            foreach (var t in FindObjectsByType<TransitionZoneT2>(
                         FindObjectsSortMode.None))
                if (t.zoneCible == "crypte") { t.Demander(); return; }
        }

        public void ChangerAccordageStele(string accordageId)
        {
            if (!Initialise) return;
            var etat = _coord1.Joueur;
            if (etat.Niveau < 8 || !etat.ADeblocage("accordage"))
            {
                Debug.Log("[T2] Les stèles dorment : accordages au " +
                          "niveau 8 (quête des éléments).");
                return;
            }
            etat.ElementChoisi = accordageId;
            if (_extension != null) _extension.ChoisirAccordage(accordageId);
            etat.NotifierChange();
            _timerSauvegarde = 0.5f;
            Debug.Log("[T2] Accordage : " + accordageId + " (stèle).");
        }

        public void InteragirGateElementaire(string flag)
        {
            if (!Initialise) return;
            var gate = GatesElementairesT2.De(flag);
            if (gate == null)
            {
                Debug.LogWarning("[T2/Intégration] Gate hors catalogue " +
                                 "T2 : " + flag);
                return;
            }
            if (Flags.Lire(flag))
            {
                Debug.Log("[T2] " + gate.Libelle + " : déjà ouvert.");
                return;
            }
            var porte = TrouverPorte(flag);
            var accordage = ElementsAccordagesAubelia
                .AccordageDepuisIdGodot(_coord1.Joueur.ElementChoisi);
            bool debloque = _coord1.Joueur.Niveau >= 8 &&
                            _coord1.Joueur.ADeblocage("accordage");
            if (porte != null)
            {
                // Porte posée en scène (étapes visuelles réelles) : sa
                // mécanique 6 étapes fait foi, flag écrit par elle.
                porte.Configurer(Flags);
                porte.Interagir("joueur", accordage, debloque);
                return;
            }
            // Pas de porte en scène (art 6 étapes absent, défaut nommé) :
            // diagnostic logique seulement, jamais une ouverture
            // silencieuse sans le bon accordage.
            var requis = ElementsAccordagesAubelia.DefinitionDe(gate.Type)
                .AccordageRequis;
            if (!debloque || accordage != requis)
            {
                Debug.Log("[T2] " + gate.Libelle + " : " +
                    ElementsAccordagesAubelia.DefinitionDe(gate.Type).Indice);
                if (directeurAudioT2 != null) directeurAudioT2.PorteRefus();
                return;
            }
            Flags.Ecrire(flag, true);
            AppliquerGateOuverte(flag);
            _timerSauvegarde = 0.5f;
        }

        PorteElementaireAubelia TrouverPorte(string flag)
        {
            foreach (var p in FindObjectsByType<PorteElementaireAubelia>(
                         FindObjectsSortMode.None))
                if (p.Flag == flag) return p;
            return null;
        }

        // Branchement physique d'une gate ouverte (catalogue Physique).
        void AppliquerGateOuverte(string flag)
        {
            if (directeurAudioT2 != null && _joueur != null)
            {
                var gate = GatesElementairesT2.De(flag);
                if (gate != null)
                    directeurAudioT2.PorteOuverture(gate.Type,
                        _joueur.transform.position);
            }
            switch (flag)
            {
                case "element_env_glace":
                    var riviere = FindFirstObjectByType<RiviereForetT2>();
                    if (riviere != null) riviere.Geler();
                    break;
                case "element_env_brume":
                case "foret_gate_brume":
                    foreach (var brume in FindObjectsByType<ZoneBrumeT2>(
                                 FindObjectsSortMode.None))
                        brume.Dissiper();
                    break;
            }
        }

        // ---- Physique / ambiance : réapplication au chargement ----
        void BrancherPhysiqueEtAmbiance()
        {
            var vanne = FindFirstObjectByType<VanneRiviereT2>();
            if (vanne != null)
            {
                vanne.OnDetournement += SurDetournement;
                // Position physique : flag dedie si deja ecrit, sinon
                // ancienne sauvegarde = riviere_detournee fait foi
                // (etat de Dave preserve tel quel, aucun reset).
                bool positionDetournee = Flags.Lire("vanne_position_connue")
                    ? Flags.Lire("vanne_detournee")
                    : Flags.Lire("riviere_detournee");
                if (positionDetournee != vanne.Detournee)
                    vanne.DefinirDetournee(positionDetournee,
                                           immediat: true);
                else
                    SurDetournement(positionDetournee);
                // État par défaut compréhensible : sauvegarde
                // détournée = message à l'arrivée en forêt, aucun
                // flag touché, quête secret_chute intacte.
                if (positionDetournee && zoneId == "foret")
                    _timerToastVanne = 1.4f;
            }
            foreach (var gate in GatesElementairesT2.Toutes)
                if (Flags.Lire(gate.Flag)) AppliquerGateOuverte(gate.Flag);
            foreach (var porte in FindObjectsByType<PorteElementaireAubelia>(
                         FindObjectsSortMode.None))
            {
                porte.Configurer(Flags);
                porte.AppliquerEtatDepuisFlag();
                porte.Ouverte += p =>
                {
                    AppliquerGateOuverte(p.Flag);
                    _timerSauvegarde = 0.5f;
                };
            }
            // Ambiance Monde (jour/nuit, météo) -> audio réel + physique.
            var ambiance = FindFirstObjectByType<AmbianceZoneT2>();
            if (ambiance != null)
            {
                ambiance.OnMeteoChangee += meteo =>
                {
                    if (directeurAudioT2 != null)
                        directeurAudioT2.DefinirPluie(
                            meteo == MeteoZoneT2.Pluie ? 0.8f : 0f);
                    var meteoPhysique = FindFirstObjectByType<MeteoT2>();
                    if (meteoPhysique != null)
                        meteoPhysique.DefinirMeteo(meteo switch
                        {
                            MeteoZoneT2.Pluie => MeteoPhysiqueT2.Pluie,
                            MeteoZoneT2.Brume => MeteoPhysiqueT2.BrumeMatinale,
                            _ => MeteoPhysiqueT2.Clair,
                        });
                };
            }
            // Brume Crypte : regen par hook (PV combat), visibilité IA
            // lue par les monstres via FacteurVisibilite si branchée.
            foreach (var brume in FindObjectsByType<ZoneBrumeT2>(
                         FindObjectsSortMode.None))
                brume.PersonnageSejour += (moteur, dt, regen) =>
                {
                    if (_joueur != null && moteur != null &&
                        moteur.gameObject == _joueur.gameObject)
                        _joueur.Soigner(Mathf.RoundToInt(regen));
                };
        }

        // Vanne detournee : les segments de riviere (zones creees par
        // RiviereForetT2) se coupent, le lit devient boue praticable.
        // Vanne normale : les zones reviennent (nage/patauge/courant/
        // ripples), la boue se coupe. Avant 2026-12-17 le retour
        // etait un no-op : zones mortes et boue permanente meme si
        // le visuel revenait. Le segment gele (porte glace) reste
        // coupe tant que le gel tient.
        void SurDetournement(bool detournee)
        {
            var riviere = FindFirstObjectByType<RiviereForetT2>();
            if (riviere == null) return;
            string nomSegmentGele = null;
            if (riviere.Gelee && riviere.segments != null
                && riviere.segmentGele >= 0
                && riviere.segmentGele < riviere.segments.Length
                && riviere.segments[riviere.segmentGele] != null)
                nomSegmentGele = "RiviereT2_"
                    + riviere.segments[riviere.segmentGele].Nom;
            foreach (Transform enfant in riviere.transform)
                if (enfant.name.StartsWith("RiviereT2_"))
                    enfant.gameObject.SetActive(
                        !detournee && enfant.name != nomSegmentGele);
            var boueExistante = riviere.transform.Find("LitBoueT2");
            if (detournee && boueExistante == null)
            {
                var boue = Aubelia.Physique.ZoneSurface.Creer("LitBoueT2",
                    Aubelia.Physique.TypeSurface.Boue,
                    new Vector3(33f, 0f, -4f), new Vector3(13f, 2f, 82f));
                boue.transform.SetParent(riviere.transform, true);
            }
            else if (boueExistante != null)
                boueExistante.gameObject.SetActive(detournee);
        }

        // ---- Extension combat synchronisée sur l'état quêtes ----
        void SynchroniserExtension()
        {
            _extension = _joueur.GetComponent<ExtensionJoueurT2>();
            if (_extension == null) return;
            var etat = _coord1.Joueur;
            string classeBase = etat.ClasseId;
            if (classeBase != "ecuyer" && classeBase != "chasseur")
            {
                // Runiste/Pèlerin : classes T3, sorts T2 en repli nommé.
                Debug.Log("[T2/Intégration] Classe " + classeBase +
                    " : sorts T3 pas encore portés, barre T2 en repli.");
                classeBase = "ecuyer";
            }
            _extension.DefinirProgressionT2(etat.Niveau, classeBase,
                                            etat.EvolutionId);
            if (!string.IsNullOrEmpty(etat.ElementChoisi))
                _extension.ChoisirAccordage(etat.ElementChoisi);
            // Tenue sculptée : évolution réelle (pas le repli
            // ecuyer des sorts T2 ci-dessus).
            _joueur.DefinirProgression(etat.Niveau, etat.ClasseId,
                                       etat.EvolutionId);
        }

        // ---- Événements combat T2 -> sauvegarde v2 / audio ----
        void SurBossVaincu(BossVaincuT2 e)
        {
            if (directeurAudioT2 != null)
            {
                directeurAudioT2.MortBoss(e.Position);
                directeurAudioT2.DefinirCombatBoss(false);
            }
            _timerSauvegarde = 0.5f;
            RafraichirMarqueursEtMinimap();
        }

        void SurPhaseBoss(PhaseBossT2 e)
        {
            if (directeurAudioT2 != null)
                directeurAudioT2.SignalerCombatBoss();
        }

        void SurClasseChangee(ClasseT2 e)
        {
            if (!Initialise) return;
            // L'évolution choisie en combat se reflète dans l'état
            // quêtes (source sauvegarde), jamais l'inverse en silence.
            if (!string.IsNullOrEmpty(e.ClasseEvolutionId))
            {
                if (_coord1.Joueur.EvolutionId != e.ClasseEvolutionId)
                {
                    _coord1.Joueur.EvolutionId = e.ClasseEvolutionId;
                    _timerSauvegarde = 0.5f;
                }
                // Tenue sculptée d'évolution, tout de suite.
                if (_joueur != null)
                    _joueur.DefinirClasseSculptee(
                        _coord1.Joueur.ClasseId, e.ClasseEvolutionId);
            }
        }

        void SurAccordageChange(AccordageT2 e)
        {
            if (!Initialise || string.IsNullOrEmpty(e.AccordageId)) return;
            if (_coord1.Joueur.ElementChoisi != e.AccordageId)
            {
                _coord1.Joueur.ElementChoisi = e.AccordageId;
                _timerSauvegarde = 0.5f;
            }
        }

        void SurSortAppris(string slug) => _timerSauvegarde = 0.5f;

        // ---- Combat -> quêtes (mode complet, zones T2) ----
        void SurMonstreTue(MortMonstreT1 e)
        {
            if (!Initialise) return;
            // IdEffectif déjà la cible de quête (araignee_mere, veilleur…)
            // et ZoneId la zone du monstre : filtre T2 exact.
            EvenementsT1.SignalerMonstreMort(e.MonstreId,
                string.IsNullOrEmpty(e.ZoneId) ? zoneId : e.ZoneId);
            if (directeurAudioT2 != null)
                directeurAudioT2.SignalerCombatBoss();
            MarquerCombat();
            RafraichirMarqueursEtMinimap();
        }

        void SurButinTombe(ButinT1 butin)
        {
            if (!Initialise) return;
            ButinAuSolT1 libre = null;
            foreach (var b in FindObjectsByType<ButinAuSolT1>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (!b.gameObject.activeSelf) { libre = b; break; }
            if (libre == null)
            {
                Debug.LogWarning("[T2/Intégration] Pool butin épuisé : " +
                                 "butin crédité directement.");
                CrediterButin(butin);
                return;
            }
            _butinsEnAttente[libre] = butin;
            libre.joueur = _joueur.transform;
            libre.Accepter = AccepterButin;
            libre.gameObject.SetActive(true);
            string premier = butin.Items != null && butin.Items.Length > 0
                ? butin.Items[0].ItemId : "";
            libre.LancerDepuis(butin.Position, premier,
                butin.Items != null && butin.Items.Length > 0
                    ? butin.Items[0].Quantite : 1, butin.Or, "Butin");
        }

        bool AccepterButin(ButinAuSolT1 auSol)
        {
            if (_butinsEnAttente.TryGetValue(auSol, out var butin))
            {
                _butinsEnAttente.Remove(auSol);
                CrediterButin(butin);
            }
            return true;
        }

        void CrediterButin(ButinT1 butin)
        {
            if (butin.Or > 0) _coord1.Joueur.Inventaire.AjouterOr(butin.Or);
            if (butin.Items != null)
                foreach (var ligne in butin.Items)
                    EvenementsT1.SignalerLoot(ligne.ItemId, ligne.Quantite,
                                              zoneId);
            RafraichirMarqueursEtMinimap();
        }

        void SurExperienceCombat(ExperienceT1 e)
        {
            if (!Initialise) return;
            if (e.Source != null && e.Source.StartsWith("monstre:"))
                EvenementsT1.SignalerExperience(e.Montant, e.Source);
            // Niveau/classe : l'état quêtes fait foi, resync combat.
            var etat = _coord1.Joueur;
            if (_joueur.Niveau != etat.Niveau)
            {
                _joueur.DefinirProgression(etat.Niveau, etat.ClasseId,
                                           etat.EvolutionId);
                if (_extension != null &&
                    _extension.Niveau != etat.Niveau)
                    SynchroniserExtension();
                if (directeurAudioT1 != null) directeurAudioT1.Niveau();
            }
        }

        void SurRessources(RessourcesJoueurT1 r)
        {
            if (!Initialise) return;
            var etat = _coord1.Joueur;
            if (r.PvMax > 0) etat.Vie = etat.VieMax * (float)r.Pv / r.PvMax;
            if (r.SpMax > 0) etat.Mana = etat.ManaMax * (float)r.Sp / r.SpMax;
            if (_dernierPv >= 0 && r.Pv < _dernierPv) MarquerCombat();
            _dernierPv = r.Pv;
        }

        void SurJoueurMort()
        {
            // Réapparition au spawn de la zone (pas en ville : la route
            // T2 se refait depuis l'entrée, logique de zone).
            var ancrage = Ancrage(spawnDefaut);
            if (ancrage != null)
                Teleporter(ancrage.position, ancrage.eulerAngles.y);
            if (directeurAudioT2 != null)
                directeurAudioT2.DefinirZone(ZoneAudio(zoneId));
        }

        void MarquerCombat()
        {
            _coord1.EnCombat = true;
            _timerCombat = 6f;
        }

        // ---- PNJ : ids combat -> ids donneurs quêtes T2/T1 ----
        static string IdQuetePnj(string idCombat) => idCombat switch
        {
            "aubergiste" => "pnj_aubergiste",
            "boulangere" => "pnj_boulangere",
            "bram_forgeron" or "bram_camp" => "pnj_bram_forgeron",
            "marchand" => "pnj_marchand",
            "conservateur" or "conservateur_coeur" => "pnj_conservateur",
            "herboriste" or "herboriste_foret" => "pnj_herboriste",
            "cartographe" or "cartographe_sommet" or
                "cartographe_falaises" => "pnj_cartographe",
            "bibliothecaire" => "pnj_bibliothecaire",
            "charpentier" => "pnj_charpentier",
            "maitre_chasseur" => "pnj_maitre_chasseur",
            "maitre_ecuyer" => "pnj_maitre_ecuyer",
            "maitre_runiste" => "pnj_maitre_runiste",
            "maitre_pelerin" => "pnj_maitre_pelerin",
            "noe_apprenti" => "pnj_noe",
            _ => "",
        };

        void SurInteractionPnj(PnjT1 pnj)
        {
            if (!Initialise || pnj == null) return;
            string idQuete = IdQuetePnj(pnj.Id);
            bool traite = idQuete.Length > 0 && _coord2.ParlerPnj(idQuete);
            if (!traite)
                pnj.AfficherBulle("Pas maintenant — ta quête d'abord.");
            RafraichirMarqueursEtMinimap();
        }

        // En ville, PontT1 appelle déjà CoordinateurT1.ParlerPnj :
        // ici seulement la chaîne T2 (épilogue), pas de double T1.
        void SurInteractionPnjVille(PnjT1 pnj)
        {
            if (!Initialise || pnj == null) return;
            string idQuete = IdQuetePnj(pnj.Id);
            if (idQuete.Length > 0
                && !_coord2.Chaine.ParlerPnj(idQuete))
                _coord2.Chaine.EssayerRappel(idQuete); // ? gris
            RafraichirMarqueursEtMinimap();
        }


        // ---- Marqueurs donneur + points minimap/carte réels ----
        void RafraichirMarqueursEtMinimap()
        {
            if (!Initialise || _coord2 == null) return;
            var courante = _coord2.Chaine.HistoireCourante;
            foreach (var pnj in PnjT1.Tous)
            {
                string idQuete = IdQuetePnj(pnj.Id);
                // Toutes les quêtes du donneur (histoire, habitants,
                // répétables parallèles) : ? doré prête > ! doré
                // nouvelle > ? gris en cours (Dave, WoW, 2026-12-19).
                var marqueur = EtatMarqueurQuete.Aucun;
                foreach (var q in _coord2.Chaine.Toutes)
                {
                    if (q.DonneurId != idQuete) continue;
                    if (_coord2.Chaine.PreteARendre(q))
                        marqueur = EtatMarqueurQuete.PretARendre;
                    else if (_coord2.Chaine.Disponible(q)
                             && marqueur
                                != EtatMarqueurQuete.PretARendre)
                        marqueur =
                            EtatMarqueurQuete.DisponibleHistoire;
                    else if (_coord2.Chaine.Etat(q)
                                 == EtatQueteT2.EnCours
                             && marqueur == EtatMarqueurQuete.Aucun)
                        marqueur = EtatMarqueurQuete.EnCours;
                }
                pnj.DefinirMarqueur(marqueur, "t2");
            }
            if (_assembleur2 == null || _assembleur2.Carte == null) return;
            var points = new List<PointCarteT2>();
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
            {
                if (modeComplet && a.ZoneId != zoneId) continue;
                var type = a.Type switch
                {
                    TypeAncrage.Portail => TypePointCarte.Portail,
                    TypeAncrage.Boss => TypePointCarte.Boss,
                    TypeAncrage.Pnj => TypePointCarte.Pnj,
                    TypeAncrage.PointInteret => TypePointCarte.Objectif,
                    _ => (TypePointCarte?)null,
                };
                if (type == null) continue;
                points.Add(new PointCarteT2(a.Nom, a.Nom, a.ZoneId,
                    a.transform.position, type.Value));
            }
            foreach (var pnj in PnjT1.Tous)
            {
                string idQuete = IdQuetePnj(pnj.Id);
                bool donneur = courante != null &&
                               courante.DonneurId == idQuete;
                points.Add(new PointCarteT2(pnj.Id, pnj.NomAffiche, zoneId,
                    pnj.transform.position,
                    donneur ? TypePointCarte.Donneur : TypePointCarte.Pnj));
            }
            _assembleur2.Carte.DefinirPoints(points);
        }
    }
}
