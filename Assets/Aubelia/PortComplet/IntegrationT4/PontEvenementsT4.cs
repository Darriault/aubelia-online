// Aubelia Online — T4 Intégration (2026-12-15, local seulement).
// COUTURE centrale des 4 lots T4 (Monde 18 cartes/384 ancrages,
// Combat spécialisation 30 + boss/donjons, Quêtes Acte II 35-50 +
// sauvegarde v4, Physique/environnements/gates/puzzles/audio) entre
// eux et avec T1/T2/T3, sans modifier aucun fichier T1/T2/T3/T4.
// Trois modes, posés par le builder unique :
//  - Carte (18 scènes T4) : pont complet, comme PontT3 en tranche
//    Mines mais carte par carte — kills/butin/exp/PNJ avec la zone
//    quête exacte, transitions cartes/branches (spawn sauvegarde
//    v4), gates d'accordage vérifiées (flag element_env_* = chaîne
//    GatesOuvertes = registre persistant partagé), boss Gardien ->
//    éveil (flag coeur_elementaire_vaincu + déblocage eveil de la
//    quête), donjons groupe/solo aile par aile, puzzles
//    multi-éléments par E + réactions physiques, carte/journal
//    points réels, mort -> village/camp de la carte.
//  - Foret (racine additive dans T2Foret) : ouvre le portail
//    élémentaire existant (gate accordage:glace) seulement quand
//    l'Acte II l'est (boss Mines 50 + spécialisation + niveau 35 +
//    accordage de rosée, refus nommé sinon, jamais ouvert en
//    silence), charge le Val de Givre sur spawn_ouest. PontT2 reste
//    maître de la forêt ; son avertissement « zone elem_hiver pas
//    encore construite » sur la même transition est une couture
//    nommée (aucun fichier T2 touché, même précédent que Crypte T3).
//  - Ville (racine additive légère) : continuité de sauvegarde
//    seulement — une partie sauvée dans le monde élémentaire y
//    retourne à sa position, jamais des coordonnées élémentaires
//    téléportées en ville.
// Extension v4 : AssembleurT4 crée CoordinateurT4 mais ne charge
// jamais le sidecar ; ce pont charge v2 + v3 + v4 une fois
// (migrations posées, sans recharger le v1 : forge intacte),
// réinjecte les flags dérivés des quêtes (gates, boss, puzzles) et
// resynchronise extensions combat + spécialisation sur l'état
// quêtes, source de vérité sauvegarde.
// Unity absent de la VM : aucun Play prétendu, verdict PC de Dave.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Gameplay.T2Quetes;
using Aubelia.PortComplet.Gameplay.T3Combat;
using Aubelia.PortComplet.Gameplay.T3Quetes;
using Aubelia.PortComplet.Gameplay.T4Combat;
using Aubelia.PortComplet.Gameplay.T4Quetes;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.PortComplet.IntegrationT2;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T2;
using Aubelia.PortComplet.Monde.T4;
using Aubelia.PortComplet.PhysiqueAudio;
using Aubelia.PortComplet.PhysiqueAudio.T1;
using Aubelia.PortComplet.PhysiqueAudio.T4;
using Aubelia.UI.T4;

namespace Aubelia.PortComplet.IntegrationT4
{
    public enum ModePontT4 { Carte, Foret, Ville }

    [DefaultExecutionOrder(800)]
    public sealed class PontEvenementsT4 : MonoBehaviour,
                                           IPositionJoueurT1
    {
        [Tooltip("Carte (18 scènes T4) / Foret (additif) / Ville " +
                 "(continuité).")]
        public ModePontT4 mode = ModePontT4.Carte;
        [Tooltip("Carte Monde de la scène (hiver, lac_miroir…).")]
        public string carteId = "hiver";
        public DirecteurAudioT4 directeurAudioT4;
        public EnvironnementsElementairesT4 environnementT4;

        public static PontEvenementsT4 Instance { get; private set; }
        public bool Initialise { get; private set; }
        public RegistreFlagsT2 Flags { get; private set; }
        public SessionDonjonT4 SessionDonjon { get; private set; }

        /// <summary>Hook groupe donjon : l'intégration/réseau fournit
        /// les membres (1-4). Null = solo, toujours possible.</summary>
        public static ISourceGroupeT4 SourceGroupe;

        // Transition en attente (survit au chargement de scène).
        static string _carteEnAttente = "";
        static string _spawnEnAttente = "";
        static bool _positionEnAttente;
        static Vector3 _posEnAttente;
        static float _rotEnAttente;
        static bool _retourForetEnAttente;

        CoordinateurT1 _coord1;
        CoordinateurT2 _coord2;
        CoordinateurT3 _coord3;
        CoordinateurT4 _coord4;
        AssembleurT3 _assembleur3;
        AssembleurT4 _assembleur4;
        JoueurT1 _joueur;
        DirecteurCombatT4 _combat;
        DirecteurQuetesT4 _quetes;
        int _dernierPv = -1;
        float _timerPosition, _timerCombat, _timerSauvegarde;
        int _aileDonjonEnCours = -1;
        int _monstresAileRestants;
        bool _bossDonjonPose;
        readonly Dictionary<ButinAuSolT1, ButinT1> _butinsEnAttente =
            new Dictionary<ButinAuSolT1, ButinT1>();

        ZoneElementaireMondeT4 Carte => DonneesMondeT4.ParId(carteId);
        string ZoneQuete => Carte != null
            ? DirecteurCombatT4.ZoneQuete(Carte) : carteId;

        // ---- IPositionJoueurT1 (mode Carte seulement) ----
        string IPositionJoueurT1.ZoneId => ZoneQuete;
        Vector3 IPositionJoueurT1.Position =>
            _joueur != null ? _joueur.transform.position : Vector3.zero;
        float IPositionJoueurT1.RotationY =>
            _joueur != null ? _joueur.transform.eulerAngles.y : 0f;
        void IPositionJoueurT1.Teleporter(string zone, Vector3 position,
                                          float rotationY)
        {
            if (_joueur == null) return;
            _joueur.Moteur.Teleporter(position + Vector3.up * 0.2f);
            _joueur.transform.rotation =
                Quaternion.Euler(0f, rotationY, 0f);
        }

        void Awake() => Instance = this;

        void OnEnable()
        {
            if (mode == ModePontT4.Carte)
            {
                TransitionZoneT4.OnTransitionDemandee += SurTransition;
                TransitionZoneT4.OnGateRefusee += SurGateRefusee;
                TransitionZoneT4.VerificateurGate = VerifierGate;
                GateAccordageT4.OnGateOuverte += SurGateOuverte;
                GateAccordageT4.OnGateIndice += SurGateIndice;
                GateAccordageT4.ElementAccordageActuel =
                    ElementAccordageActuel;
                GateAccordageT4.FlagDejaOuvert = FlagDejaOuvert;
                EvenementsCombatT1.MonstreTue += SurMonstreTue;
                EvenementsCombatT1.ButinTombe += SurButinTombe;
                EvenementsCombatT1.ExperienceGagnee +=
                    SurExperienceCombat;
                EvenementsCombatT1.RessourcesJoueurChangees +=
                    SurRessources;
                EvenementsCombatT1.InteractionPnjDemandee +=
                    SurInteractionPnj;
                EvenementsCombatT1.JoueurMort += SurJoueurMort;
            }
            if (mode == ModePontT4.Foret)
            {
                // Le portail élémentaire de la forêt T2 (gate
                // accordage:glace) : ce pont devient le vérificateur
                // Acte II et le chargeur du Val de Givre. Exécution
                // 800 > PontT2 (700) : le vérificateur posé ici gagne.
                TransitionZoneT2.OnTransitionDemandee +=
                    SurTransitionForet;
                TransitionZoneT2.VerificateurGate = VerifierGateForet;
            }
            EvenementsCombatT2.BossVaincu += SurBossVaincu;
            EvenementsCombatT2.PhaseBossChangee += SurPhaseBoss;
            EvenementsCombatT2.ClasseChangee += SurClasseChangee;
            EvenementsCombatT2.AccordageChange += SurAccordageChange;
            EvenementsCombatT2.SortAppris += SurSortAppris;
            EvenementsCombatT4.BossElementaireVaincu +=
                SurBossElementaireVaincu;
            EvenementsCombatT4.ElementBossChange += SurElementBoss;
            EvenementsCombatT4.SpecialisationChangee +=
                SurSpecialisationChangee;
        }

        void OnDisable()
        {
            if (mode == ModePontT4.Carte)
            {
                TransitionZoneT4.OnTransitionDemandee -= SurTransition;
                TransitionZoneT4.OnGateRefusee -= SurGateRefusee;
                if (TransitionZoneT4.VerificateurGate == VerifierGate)
                    TransitionZoneT4.VerificateurGate = null;
                GateAccordageT4.OnGateOuverte -= SurGateOuverte;
                GateAccordageT4.OnGateIndice -= SurGateIndice;
                if (GateAccordageT4.ElementAccordageActuel
                    == ElementAccordageActuel)
                    GateAccordageT4.ElementAccordageActuel = null;
                if (GateAccordageT4.FlagDejaOuvert == FlagDejaOuvert)
                    GateAccordageT4.FlagDejaOuvert = null;
                EvenementsCombatT1.MonstreTue -= SurMonstreTue;
                EvenementsCombatT1.ButinTombe -= SurButinTombe;
                EvenementsCombatT1.ExperienceGagnee -=
                    SurExperienceCombat;
                EvenementsCombatT1.RessourcesJoueurChangees -=
                    SurRessources;
                EvenementsCombatT1.InteractionPnjDemandee -=
                    SurInteractionPnj;
                EvenementsCombatT1.JoueurMort -= SurJoueurMort;
            }
            if (mode == ModePontT4.Foret)
            {
                TransitionZoneT2.OnTransitionDemandee -=
                    SurTransitionForet;
                if (TransitionZoneT2.VerificateurGate
                    == VerifierGateForet)
                    TransitionZoneT2.VerificateurGate = null;
            }
            EvenementsCombatT2.BossVaincu -= SurBossVaincu;
            EvenementsCombatT2.PhaseBossChangee -= SurPhaseBoss;
            EvenementsCombatT2.ClasseChangee -= SurClasseChangee;
            EvenementsCombatT2.AccordageChange -= SurAccordageChange;
            EvenementsCombatT2.SortAppris -= SurSortAppris;
            EvenementsCombatT4.BossElementaireVaincu -=
                SurBossElementaireVaincu;
            EvenementsCombatT4.ElementBossChange -= SurElementBoss;
            EvenementsCombatT4.SpecialisationChangee -=
                SurSpecialisationChangee;
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (!Initialise) { EssayerInitialiser(); return; }
            if (_timerSauvegarde > 0f)
            {
                _timerSauvegarde -= Time.deltaTime;
                if (_timerSauvegarde <= 0f && _coord4 != null)
                    _coord4.Sauver(); // v1 + v2 + v3 + v4
            }
            if (mode != ModePontT4.Carte || _joueur == null) return;
            _timerPosition -= Time.deltaTime;
            if (_timerPosition <= 0f)
            {
                _timerPosition = 0.25f;
                var p = _joueur.transform.position;
                _coord1.Joueur.PosX = p.x; _coord1.Joueur.PosY = p.y;
                _coord1.Joueur.PosZ = p.z;
                _coord1.Joueur.RotationY =
                    _joueur.transform.eulerAngles.y;
                _coord1.Joueur.ZoneId = ZoneQuete;
            }
            if (_timerCombat > 0f)
            {
                _timerCombat -= Time.deltaTime;
                if (_timerCombat <= 0f) _coord1.EnCombat = false;
            }
        }

        void EssayerInitialiser()
        {
            var assembleur1 = FindFirstObjectByType<AssembleurT1>();
            var assembleur2 = FindFirstObjectByType<AssembleurT2>();
            _assembleur3 = FindFirstObjectByType<AssembleurT3>();
            _assembleur4 = FindFirstObjectByType<AssembleurT4>();
            _joueur = FindFirstObjectByType<JoueurT1>();
            if (assembleur1 == null || assembleur1.Coordinateur == null
                || assembleur2 == null
                || assembleur2.Coordinateur == null || _joueur == null)
                return;
            if (mode == ModePontT4.Carte
                && (_assembleur3 == null
                    || _assembleur3.Coordinateur == null
                    || _assembleur4 == null
                    || _assembleur4.Coordinateur == null))
                return; // assembleurs T3/T4 pas encore branchés (retry)
            _coord1 = assembleur1.Coordinateur;
            _coord2 = assembleur2.Coordinateur;
            _coord3 = _assembleur3 != null
                ? _assembleur3.Coordinateur : null;
            _coord4 = _assembleur4 != null
                ? _assembleur4.Coordinateur : null;
            _combat = FindFirstObjectByType<DirecteurCombatT4>();
            _quetes = FindFirstObjectByType<DirecteurQuetesT4>();
            if (directeurAudioT4 == null)
                directeurAudioT4 =
                    FindFirstObjectByType<DirecteurAudioT4>();
            if (environnementT4 == null)
                environnementT4 =
                    FindFirstObjectByType<EnvironnementsElementairesT4>();
            Initialise = true;

            if (mode == ModePontT4.Ville)
            {
                RedirigerSiSauvegardeElementaire();
                return;
            }
            if (mode == ModePontT4.Foret)
            {
                BrancherFlagsPartages();
                if (_retourForetEnAttente)
                {
                    _retourForetEnAttente = false;
                    StartCoroutine(PlacerRetourForet());
                }
                Debug.Log("[T4/Intégration] Pont forêt branché "
                          + "(portail élémentaire Acte II), niveau "
                          + _coord1.Joueur.Niveau + ".");
                return;
            }
            EnregistrerNoeudsRecolte();
            ChargerExtensionsEtFlags();
            BrancherPhysiqueEtAmbiance();
            BrancherModeCarte();
            PlacerJoueur();
            SynchroniserExtensions();
            RafraichirMarqueursEtCarte();
            if (_coord4 != null)
                _coord4.EtatChange += RafraichirMarqueursEtCarte;
            Debug.Log("[T4/Intégration] Pont branché, carte " + carteId
                      + " (" + ZoneQuete + "), niveau "
                      + _coord1.Joueur.Niveau + ".");
        }

        // Registre partagé avec PontT2 (même fichier t2-flags : les
        // flags element_env_*, boss_*_vaincu, puzzle_* y vivent).
        void BrancherFlagsPartages()
        {
            var pont2 = PontEvenementsT2.Instance;
            Flags = pont2 != null && pont2.Flags != null
                ? pont2.Flags
                : new RegistreFlagsT2(_coord1.Emplacement,
                                      _coord1.Joueur.Nom)
                  { EcritureAutorisee = _coord1.SauvegardeAutorisee };
            RegistreFlagsPhysiqueAudio.Courant = Flags;
        }

        // ---- Sauvegarde v2 + v3 + v4, flags alignés ----
        void EnregistrerNoeudsRecolte()
        {
            if (_coord4 == null) return;
            foreach (var point in FindObjectsByType<PointInteractionT4>(
                         FindObjectsSortMode.None))
            {
                if (point.mode != ModeInteractionT4.Recolte) continue;
                // parametre = id nœud, libellé porte le matériau
                // (posé par le builder, voir PoseSystemesT4).
                string materiau = MateriauRecolte(point.parametre);
                _coord4.PoserNoeudRecolte(new NoeudRecolteT4(
                    point.parametre, materiau, ZoneQuete));
            }
        }

        /// <summary>Matériau d'un nœud de récolte posé par le builder :
        /// id = recolte_&lt;carte&gt;_&lt;famille&gt;_&lt;n&gt;, matériau
        /// = source Acte II de la famille dans la zone, sinon palier
        /// quête de la famille (jamais un matériau inventé).</summary>
        public string MateriauRecolte(string noeudId)
        {
            string famille = noeudId.Contains("_minerai_") ? "minerai"
                : noeudId.Contains("_cuir_") ? "cuir" : "cristal";
            foreach (var s in MateriauxT4.SourcesZone(ZoneQuete))
                if (FamilleMateriau(s.MateriauId) == famille)
                    return s.MateriauId;
            var z = DefinitionsQuetesT4.ZoneParId(ZoneQuete);
            int palier = z != null ? z.PalierMateriaux : 4;
            return CatalogueElementaireT4.Materiau(famille, palier);
        }

        static string FamilleMateriau(string materiauId)
        {
            foreach (string m in CatalogueElementaireT4.Minerais)
                if (m == materiauId) return "minerai";
            foreach (string m in CatalogueElementaireT4.Cuirs)
                if (m == materiauId) return "cuir";
            return "cristal";
        }

        void ChargerExtensionsEtFlags()
        {
            int emplacement = _coord1.Emplacement;
            BrancherFlagsPartages();
            if (_coord1.Sauvegarde.Existe(emplacement))
            {
                // v2 puis v3 puis v4, sans recharger le v1 (forge
                // T1 intacte) ; migrations posées à la sauvegarde.
                var d2 = _coord2.Sauvegarde.ChargerExtension(emplacement,
                    out string msg2, out bool migree2);
                if (d2 != null)
                {
                    _coord2.MarquerExtensionChargee(emplacement,
                                                    _coord1.Joueur.Nom);
                    SauvegardeT2.VersEtat(d2, _coord1.Joueur, _coord2.Chaine,
                                          _coord2.Competences,
                                          _coord2.ZonesVisitees);
                    if (migree2)
                    {
                        _coord2.Competences.ReprendreDepuisT1(
                            _coord1.Joueur);
                        _timerSauvegarde = 0.5f;
                    }
                    Debug.Log("[T4/Intégration] Extension v2 : " + msg2);
                }
                else
                {
                    _coord2.MarquerExtensionRefusee(emplacement, msg2);
                    Debug.LogWarning("[T4/Intégration] Extension v2 " +
                                      "refusée : " + msg2);
                }
                var d3 = _coord3.Sauvegarde.ChargerExtension(emplacement,
                    out string msg3, out bool migree3);
                if (d3 != null)
                {
                    _coord3.MarquerExtensionChargee(emplacement,
                                                    _coord1.Joueur.Nom);
                    SauvegardeT3.VersEtat(d3, _coord1.Joueur, _coord3.Chaine,
                                          _coord3);
                    if (migree3) _timerSauvegarde = 0.5f;
                    Debug.Log("[T4/Intégration] Extension v3 : " + msg3);
                }
                else
                {
                    _coord3.MarquerExtensionRefusee(emplacement, msg3);
                    Debug.LogWarning("[T4/Intégration] Extension v3 " +
                                      "refusée : " + msg3);
                }
                var d4 = _coord4.Sauvegarde.ChargerExtension(emplacement,
                    out string msg4, out bool migree4);
                if (d4 != null)
                {
                    _coord4.MarquerExtensionChargee(emplacement,
                                                    _coord1.Joueur.Nom);
                    SauvegardeT4.VersEtat(d4, _coord1.Joueur, _coord4.Chaine,
                                          _coord4);
                    if (migree4) _timerSauvegarde = 0.5f;
                    Debug.Log("[T4/Intégration] Extension v4 : " + msg4);
                }
                else
                {
                    _coord4.MarquerExtensionRefusee(emplacement, msg4);
                    Debug.LogWarning("[T4/Intégration] Extension v4 " +
                                      "refusée : " + msg4);
                }
            }
            // Flags dérivés des quêtes (source de vérité = chaîne T4).
            foreach (string zoneGate in _coord4.Chaine.GatesOuvertes)
            {
                string flag = FlagGate(zoneGate);
                if (flag.Length > 0)
                    Flags.DefinirSilencieux(flag, true);
            }
            // Boss élémentaires : registre -> BossElementairesT4, et
            // quête terminée -> flag (Gardien -> éveil inclus).
            var flagsBoss = new List<string>();
            foreach (var c in CatalogueElementaireT4.Cartes)
            {
                if (string.IsNullOrEmpty(c.FlagBoss)) continue;
                if (Flags.Lire(c.FlagBoss)) flagsBoss.Add(c.FlagBoss);
            }
            if (_coord4.Chaine.Terminees.Contains("gardien_du_coeur"))
            {
                Flags.DefinirSilencieux("coeur_elementaire_vaincu", true);
                if (!flagsBoss.Contains("coeur_elementaire_vaincu"))
                    flagsBoss.Add("coeur_elementaire_vaincu");
                _coord1.Joueur.AppliquerDeblocage("eveil");
            }
            BossElementairesT4.Restaurer(flagsBoss);
            var manquants = _coord4.DeblocagesManquants();
            if (manquants.Count > 0)
                Debug.Log("[T4/Intégration] Acte II verrouillé, il "
                          + "manque : " + string.Join(", ", manquants));
        }

        /// <summary>Flag Godot de la gate d'une zone quête.</summary>
        public static string FlagGate(string zoneQuete)
        {
            var z = DefinitionsQuetesT4.ZoneParId(zoneQuete);
            if (z == null || z.Gate.Length == 0) return "";
            string idCarte = zoneQuete.StartsWith("elem_")
                ? zoneQuete.Substring(5) : zoneQuete;
            return "element_env_" + idCarte + "_" + z.Gate;
        }

        bool GateOuverte(string zoneQuete) =>
            (_coord4 != null && _coord4.GateOuverte(zoneQuete))
            || (Flags != null && Flags.Lire(FlagGate(zoneQuete)));

        bool FlagDejaOuvert(string flag) =>
            Flags != null && Flags.Lire(flag);

        /// <summary>Gate de la carte courante déjà ouverte
        /// (prompt du point d'interaction, v11).</summary>
        public bool GateOuverteCourante =>
            Initialise && GateOuverte(ZoneQuete);

        // V11 : tous les retours joueur du pont passent par le
        // toast HUD (avant : gate/récolte/repos seulement dans
        // le log, Dave ne voyait rien en Play).
        float _dernierToastInit = -100f;
        void Toast(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            Debug.Log("[T4] " + message);
            var assembleur = FindFirstObjectByType<AssembleurT1>();
            if (assembleur != null)
                assembleur.AfficherToast(message);
        }

        void ToastInit()
        {
            // Retry Stay borné côté trigger ; ici aussi, pas de
            // boucle de toast pendant l'initialisation.
            if (Time.time - _dernierToastInit < 5f) return;
            _dernierToastInit = Time.time;
            Toast("Le passage se prépare encore — réessaie " +
                  "dans un instant.");
        }

        string ElementAccordageActuel() =>
            _coord1 != null ? _coord1.Joueur.Forge.ElementAccordage()
                            : "";

        void BrancherPhysiqueEtAmbiance()
        {
            // Gates déjà ouvertes : le composant Monde lit
            // FlagDejaOuvert à son Start ; si son Start a précédé le
            // branchement, on ouvre ici sans animation.
            foreach (var gate in FindObjectsByType<GateAccordageT4>(
                         FindObjectsSortMode.None))
                if (!gate.Ouverte && FlagDejaOuvert(gate.flagId))
                {
                    // Gate déjà ouverte dans la sauvegarde : frame
                    // ouverte + barrières retirées, même si la lame a
                    // changé d'accordage depuis (logique quête T4).
                    if (gate.rendu != null && gate.frames != null
                        && gate.frames.Length > 0)
                        gate.rendu.sprite =
                            gate.frames[gate.frames.Length - 1];
                    if (gate.barrieres != null)
                        foreach (var b in gate.barrieres)
                            if (b != null) b.SetActive(false);
                    var col = gate.GetComponent<Collider>();
                    if (col != null) col.enabled = false;
                }
            foreach (var puzzle in FindObjectsByType<
                         PuzzleMultiElementsT4>(FindObjectsSortMode.None))
            {
                puzzle.Message += m => Debug.Log("[T4] " + m);
                puzzle.ResoluEvenement += SurPuzzleResolu;
            }
            foreach (var plaque in FindObjectsByType<PlaquePressionT4>(
                         FindObjectsSortMode.None))
                plaque.Changement += enfoncee =>
                {
                    if (directeurAudioT4 != null)
                        directeurAudioT4.PlaquePression(
                            plaque.transform.position);
                    Debug.Log("[T4] Plaque de pression "
                              + (enfoncee ? "enfoncée sous le poids réel."
                                          : "relâchée."));
                };
            if (environnementT4 != null)
            {
                environnementT4.VapeurDeclenchee += z =>
                    Debug.Log("[T4] Vapeur eau-sur-lave : " + z.Nom);
                environnementT4.EboulisDeclenche += z =>
                    Debug.Log("[T4] Éboulis libéré : " + z.Nom);
            }
        }

        void BrancherModeCarte()
        {
            if (_joueur.GetComponent<PousseurObjetsT1>() == null)
                _joueur.gameObject.AddComponent<PousseurObjetsT1>();
            _joueur.tag = "Player"; // triggers TransitionZoneT4
            _joueur.AttaqueBaseSurToucheF = false; // F = forge
            _coord1.PositionJoueur = this;
            _coord1.Joueur.ZoneId = ZoneQuete;
            if (directeurAudioT4 != null)
                directeurAudioT4.DefinirCarte(Carte.ZoneId, false);
        }

        // ---- Spawn / continuité ----
        void PlacerJoueur()
        {
            var etat = _coord1.Joueur;
            if (_positionEnAttente && _carteEnAttente == carteId)
            {
                _positionEnAttente = false;
                _carteEnAttente = "";
                Teleporter(_posEnAttente, _rotEnAttente);
                SignalerArrivee();
                return;
            }
            if (_carteEnAttente == carteId
                && !string.IsNullOrEmpty(_spawnEnAttente))
            {
                string spawn = _spawnEnAttente;
                _carteEnAttente = ""; _spawnEnAttente = "";
                var ancrage = Ancrage(spawn);
                if (ancrage != null)
                    Teleporter(ancrage.position, ancrage.eulerAngles.y);
                else Debug.LogError("[T4/Intégration] Spawn cible "
                                    + "absent : " + carteId + "/"
                                    + spawn + ".");
                SignalerArrivee();
                return;
            }
            // Position sauvée sur cette carte : on y retourne.
            if (DefinitionsQuetesT4.NormaliserZone(etat.ZoneId)
                    == ZoneQuete
                && new Vector3(etat.PosX, etat.PosY, etat.PosZ)
                       .sqrMagnitude > 1f)
            {
                Teleporter(new Vector3(etat.PosX, etat.PosY, etat.PosZ),
                           etat.RotationY);
                SignalerArrivee();
                return;
            }
            // Test direct d'une scène carte : spawn_ouest.
            var defaut = Ancrage("spawn_ouest");
            if (defaut != null)
                Teleporter(defaut.position, defaut.eulerAngles.y);
            SignalerArrivee();
        }

        void Teleporter(Vector3 position, float rotationY)
        {
            // Recalage au sol reel (tournee T5 2026-12-16) : une
            // position sauvee sous le terrain ou en pleine chute
            // traversait le sol en chute infinie.
            // Correctif pilote Z1 (2026-12-17) : ne plus prendre
            // la touche LA PLUS HAUTE (toit, canopée, rocher
            // d'horizon au-dessus du spawn = joueur posé dessus /
            // dedans, invisible et coincé). Sol plausible =
            // touche la plus haute à <= +0,5 m de l'ancrage ou de
            // la position sauvée (marche/plateforme/pont gardés),
            // terrain en repli.
            float solY = float.NaN;
            float terrainY = float.NaN;
            var departRayon = new Vector3(position.x,
                Mathf.Max(position.y, 40f) + 30f, position.z);
            foreach (var touche in Physics.RaycastAll(
                         departRayon, Vector3.down,
                         160f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (_joueur != null && touche.transform
                        .IsChildOf(_joueur.transform)) continue;
                if (touche.collider is TerrainCollider
                    && (float.IsNaN(terrainY)
                        || touche.point.y > terrainY))
                    terrainY = touche.point.y;
                if (touche.point.y <= position.y + 0.5f
                    && (float.IsNaN(solY)
                        || touche.point.y > solY))
                    solY = touche.point.y;
            }
            if (float.IsNaN(solY)) solY = terrainY;
            if (!float.IsNaN(solY) && position.y < solY + 0.1f)
                position.y = solY + 0.1f;
            else if (float.IsNaN(solY))
            {
                // Aucun sol sous le point (position d'une autre
                // carte) : repli sur le premier ancrage spawn.
                foreach (var a in FindObjectsByType<PointAncrageMonde>(
                             FindObjectsSortMode.None))
                    if (a.Nom != null && a.Nom.StartsWith("spawn"))
                    { position = a.transform.position; break; }
            }
            // Contrôles toujours réarmés à l'arrivée (pilote Z1 :
            // « je peux rien faire ») : joueur, moteur physique
            // et capsule actifs avant le téléport.
            _joueur.enabled = true;
            if (_joueur.Moteur != null)
                _joueur.Moteur.enabled = true;
            var capsule = _joueur
                .GetComponent<CharacterController>();
            if (capsule != null) capsule.enabled = true;
            _joueur.Moteur.Teleporter(position + Vector3.up * 0.2f);
            _joueur.transform.rotation =
                Quaternion.Euler(0f, rotationY, 0f);
            _joueur.PointReapparition = position + Vector3.up * 0.2f;
            // Caméra recentrée sur le torse du joueur à chaque
            // arrivée de carte, derrière sa direction d'arrivée :
            // jamais un pivot resté sur l'ancien placement.
            var rig = FindFirstObjectByType<CameraRig>();
            if (rig != null)
            {
                var cible = _joueur.transform
                    .Find("Cible caméra (torse)");
                if (cible == null)
                {
                    var go = new GameObject("Cible caméra (torse)");
                    go.transform.SetParent(_joueur.transform, false);
                    cible = go.transform;
                }
                cible.localPosition = new Vector3(0f, 1.05f, 0f);
                rig.enabled = true;
                rig.target = cible;
                rig.CadrerYawInitial(rotationY);
            }
            Debug.Log("[T4/Intégration] Joueur placé à ("
                      + position.x.ToString("0.0") + ", "
                      + position.y.ToString("0.0") + ", "
                      + position.z.ToString("0.0")
                      + "), caméra torse, contrôles actifs. "
                      + "Clique dans la vue Game pour WASD.");
        }

        Transform Ancrage(string nom)
        {
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (a.Nom == nom && a.ZoneId == Carte.ZoneId)
                    return a.transform;
            return null;
        }

        // Arrivée sur la carte : packs/donneurs aux ancrages, quête
        // (Atteindre), audio village/carte, sauvegarde différée.
        void SignalerArrivee()
        {
            bool eprouve = _coord1.Joueur.ADeblocage("eprouve");
            var defCarte = CatalogueElementaireT4.Carte(carteId);
            bool contratBoss = _coord4 != null
                && ContratBossActif(ZoneQuete);
            bool bossVaincu = defCarte != null
                && BossElementairesT4.EstVaincu(defCarte)
                && !contratBoss;
            if (_combat != null)
                _combat.PoserCarte(_joueur, eprouve, bossVaincu);
            if (_quetes != null) _quetes.PoserCarte(_joueur);
            _coord1.Joueur.ZoneId = ZoneQuete;
            EvenementsT1.SignalerZone(ZoneQuete);
            if (directeurAudioT4 != null)
                directeurAudioT4.DefinirCarte(Carte.ZoneId, false);
            SauverArriveeImmediat(ZoneQuete);
            RafraichirMarqueursEtCarte();
        }

        // Dave 2026-12-17 : arrivee explicite > sauvegarde de
        // position. Save immediat zone+position reelles, aucun
        // timer de 0,5 s pendant lequel stopper Play relancait
        // la continuite vers la carte quittee.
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
            _timerSauvegarde = 0f;
            if (_coord4 != null) _coord4.Sauver();
            else if (_coord2 != null) _coord2.Sauver();
            Debug.Log("[T4/Intégration] Arrivée sauvée immédiatement : "
                      + zoneArrivee + " (" + etat.PosX.ToString("0.0")
                      + ", " + etat.PosZ.ToString("0.0") + ").");
        }

        // Destination d'abord avant LoadScene : zone/spawn
        // d'arrivee ecrits dans la sauvegarde, PositionJoueur
        // coupe pour que CoordinateurT1.Sauver() ne recopie pas
        // la zone perimee du pont courant (glace quittee).
        void SauverDestination(string zoneArrivee, Vector3 pos,
                               float rotationY)
        {
            if (_coord1 == null || _coord1.Joueur == null) return;
            var etat = _coord1.Joueur;
            etat.ZoneId = zoneArrivee;
            etat.PosX = pos.x; etat.PosY = pos.y; etat.PosZ = pos.z;
            etat.RotationY = rotationY;
            _coord1.PositionJoueur = null;
            if (_coord4 != null) _coord4.Sauver();
            else if (_coord2 != null) _coord2.Sauver();
            Debug.Log("[T4/Intégration] Destination sauvée avant "
                      + "chargement : " + zoneArrivee + " (" + pos.x
                      + ", " + pos.z + ").");
        }

        bool ContratBossActif(string zoneQuete)
        {
            if (_coord4 == null) return false;
            foreach (var q in DefinitionsQuetesT4.Secondaires)
                if (q.ZoneId == zoneQuete
                    && _coord4.Chaine.Actives.Contains(q.Id))
                    return true;
            return false;
        }

        void RedirigerSiSauvegardeElementaire()
        {
            // Arrivee explicite ville/Abords en attente : elle
            // prime, la continuite elementaire ne redirige pas
            // vers la carte quittee (glace -> ville -> glace).
            if (PontEvenementsT2.ArriveeSceneT1EnAttente) return;
            var etat = _coord1.Joueur;
            string zone = DefinitionsQuetesT4.NormaliserZone(
                etat.ZoneId);
            if (zone.Length == 0) return;
            var carte = CartePourZoneQuete(zone);
            if (carte == null) return;
            if (!Application.CanStreamedLevelBeLoaded(carte.Scene))
            {
                Debug.LogWarning("[T4/Intégration] Sauvegarde en "
                    + zone + " mais scène " + carte.Scene + " absente "
                    + "des BuildSettings : relancer Aubelia > T4 > "
                    + "Construire T4 complet jouable.");
                return;
            }
            _carteEnAttente = carte.Id;
            _positionEnAttente = true;
            _posEnAttente = new Vector3(etat.PosX, etat.PosY,
                                        etat.PosZ);
            _rotEnAttente = etat.RotationY;
            SceneManager.LoadScene(carte.Scene);
        }

        static ZoneElementaireMondeT4 CartePourZoneQuete(string zone)
        {
            foreach (var c in DonneesMondeT4.Toutes)
                if (DirecteurCombatT4.ZoneQuete(c) == zone) return c;
            return null;
        }

        IEnumerator PlacerRetourForet()
        {
            // PontT2 place d'abord (spawn défaut forêt), puis on
            // ramène au portail élémentaire sud-est, là d'où le
            // joueur revient du Val de Givre (logique réelle).
            yield return new WaitForSeconds(0.6f);
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (a.Nom == "portail_elementaire" && _joueur != null)
                {
                    Teleporter(a.transform.position
                               + new Vector3(-4f, 0f, 0f),
                               a.transform.eulerAngles.y);
                    SauverArriveeImmediat("foret");
                    break;
                }
        }

        // ---- Extensions combat + spécialisation synchronisées ----
        void SynchroniserExtensions()
        {
            var etat = _coord1.Joueur;
            _joueur.DefinirProgression(etat.Niveau, etat.ClasseId,
                                       etat.EvolutionId);
            bool ligneeT3 = etat.ClasseId == "runiste"
                            || etat.ClasseId == "pelerin";
            var ext3 = _joueur.GetComponent<ExtensionJoueurT3>();
            var ext2 = _joueur.GetComponent<ExtensionJoueurT2>();
            if (ligneeT3 && ext3 != null)
            {
                ext3.enabled = true;
                ext3.PrendreBarre = true;
                ext3.DefinirProgressionT3(etat.Niveau, etat.ClasseId,
                                          etat.EvolutionId);
                if (!string.IsNullOrEmpty(etat.ElementChoisi))
                    ext3.ChoisirAccordage(etat.ElementChoisi);
                ext3.DefinirEprouve(etat.ADeblocage("eprouve"));
                if (ext2 != null)
                { ext2.PrendreBarre = false; ext2.enabled = false; }
            }
            else if (ext2 != null)
            {
                ext2.enabled = true;
                ext2.PrendreBarre = true;
                string classeBase = etat.ClasseId == "chasseur"
                    ? "chasseur" : "ecuyer";
                ext2.DefinirProgressionT2(etat.Niveau, classeBase,
                                          etat.EvolutionId);
                if (!string.IsNullOrEmpty(etat.ElementChoisi))
                    ext2.ChoisirAccordage(etat.ElementChoisi);
                if (ext3 != null)
                { ext3.PrendreBarre = false; ext3.enabled = false; }
            }
            SynchroniserSpecialisation();
        }

        void SynchroniserSpecialisation()
        {
            var ext = _joueur.GetComponent<ExtensionSpecialisationT4>();
            if (ext == null || _coord4 == null) return;
            var etat = _coord1.Joueur;
            ext.Niveau = etat.Niveau;
            ext.Restaurer(etat.EvolutionId,
                          _coord4.Specialisation.BrancheId,
                          etat.ADeblocage("specialisation"));
            ext.AccordageId = etat.Forge.AccordageActuel;
            ext.Synchroniser();
            // Synchroniser relit l'extension T2/T3 : réinjecter la
            // branche sauvegardée v4 après (source de vérité).
            ext.Gestion.Restaurer(etat.EvolutionId,
                                  _coord4.Specialisation.BrancheId);
        }

        // ---- Transitions cartes/branches (hooks Monde T4) ----
        bool VerifierGate(string gate)
        {
            if (string.IsNullOrEmpty(gate)) return true;
            if (!Initialise) return false;
            if (gate.StartsWith("flag:"))
                return Flags != null && Flags.Lire(gate.Substring(5));
            Debug.LogWarning("[T4/Intégration] Gate inconnu : " + gate);
            return false;
        }

        void SurGateRefusee(TransitionZoneT4 t)
        {
            // V11 : refus d'initialisation distinct du refus de
            // gate (avant, même message trompeur pendant que les
            // assembleurs se branchent).
            if (!Initialise)
                ToastInit();
            else
                Toast(t.messageRefus);
            if (directeurAudioT4 != null) directeurAudioT4.GateRefus();
        }

        void SurTransition(TransitionZoneT4 t)
        {
            if (mode != ModePontT4.Carte) return;
            if (!Initialise)
            {
                ToastInit();
                return;
            }
            if (t.zoneCible == "foret")
            {
                // Destination foret (portail elementaire 60,-34,
                // arrivee -4 m a l'ouest) ecrite avant chargement :
                // plus jamais de retour glace au Play suivant.
                SauverDestination("foret",
                    new Vector3(56f, 1f, -34f), 270f);
                _retourForetEnAttente = true;
                SceneManager.LoadScene("T2Foret");
                return;
            }
            var cible = DonneesMondeT4.ParId(t.zoneCible);
            if (cible == null)
            {
                Debug.LogError("[T4/Intégration] Zone cible inconnue : "
                               + t.zoneCible);
                Toast("Ce passage ne mène nulle part pour " +
                      "l'instant.");
                return;
            }
            // V11 : une branche ne s'ouvre que depuis SA carte
            // parente (un trigger mal branché ou un retour de
            // branche ne doit pas téléporter en travers).
            if (cible.Branche && cible.Parent != carteId)
            {
                Toast(cible.Nom + " s'atteint depuis " +
                      (DonneesMondeT4.ParId(cible.Parent)?.Nom
                       ?? cible.Parent) + ", pas d'ici.");
                if (directeurAudioT4 != null)
                    directeurAudioT4.GateRefus();
                return;
            }
            // Carte principale suivante : débloquée par la gate
            // d'histoire (le flag est déjà vérifié par la
            // transition) ; branche : parente débloquée.
            // Branche : si le joueur est déjà physiquement sur la
            // carte parente, le défilé vers sa branche (Lac Miroir,
            // Crevasse…) doit téléporter. Avant, un test direct de
            // Z1 sans T3 terminé refusait en silence dans le log :
            // Dave lisait « y'a pu de téléporteur ». La carte
            // principale suivante reste verrouillée par sa gate.
            if (!cible.Branche && _coord4 != null
                && !_coord4.Chaine.CarteDebloquee(
                       DirecteurCombatT4.ZoneQuete(cible))
                && !GateOuverte(ZoneQuete))
            {
                string refus = cible.Nom + " verrouillée : " +
                    "termine la gate de " + Carte.Nom + " d'abord.";
                Toast(refus);
                if (directeurAudioT4 != null)
                    directeurAudioT4.GateRefus();
                return;
            }
            if (!Application.CanStreamedLevelBeLoaded(cible.Scene))
            {
                Debug.LogError("[T4/Intégration] Scène " + cible.Scene
                    + " absente des BuildSettings : relancer le "
                    + "builder T4.");
                return;
            }
            _carteEnAttente = cible.Id;
            _spawnEnAttente = t.spawnCible;
            _positionEnAttente = false;
            var posDest = new Vector3(
                _coord1.Joueur.PosX, 1f, _coord1.Joueur.PosZ);
            float rotDest = _coord1.Joueur.RotationY;
            foreach (var a in cible.Ancrages)
                if (a.Nom == t.spawnCible)
                {
                    posDest = new Vector3(a.Position.x, 1f,
                                          a.Position.z);
                    rotDest = a.YawDeg;
                    break;
                }
            SauverDestination(
                DirecteurCombatT4.ZoneQuete(cible), posDest, rotDest);
            SceneManager.LoadScene(cible.Scene);
        }

        // ---- Forêt -> Val de Givre (portail élémentaire T2) ----
        bool VerifierGateForet(string gate)
        {
            if (string.IsNullOrEmpty(gate)) return true;
            if (!Initialise) return false;
            int sep = gate.IndexOf(':');
            if (sep < 0) return false;
            string type = gate.Substring(0, sep);
            string valeur = gate.Substring(sep + 1);
            switch (type)
            {
                case "accordage":
                    // Portail élémentaire : Acte II complet requis,
                    // pas seulement l'accordage de rosée (niveau 8).
                    if (valeur == "glace" || valeur == "eau")
                        return ManquantsActe2().Count == 0
                            && AccordageActuelId() == "rosee";
                    string requis = valeur switch
                    {
                        "feu" => "braise",
                        "ombre" => "brume",
                        "terre" => "pierre",
                        _ => valeur,
                    };
                    return _coord1.Joueur.Niveau >= 8
                           && AccordageActuelId() == requis;
                case "quete":
                    return _coord2.Chaine.Terminees.Contains(valeur);
                case "objet":
                    return _coord1.Joueur.ObjetsQuete.Contains(valeur)
                           || (Flags != null
                               && Flags.Lire(valeur + "_obtenue"))
                           || _coord2.Chaine.Terminees.Contains(valeur);
                case "tranche":
                    return false; // T3/T4 : jamais ouvert en silence
                default:
                    return false;
            }
        }

        string AccordageActuelId()
        {
            string actuel = _coord1.Joueur.Forge.AccordageActuel;
            return !string.IsNullOrEmpty(actuel)
                ? actuel : _coord1.Joueur.ElementChoisi;
        }

        List<string> ManquantsActe2()
        {
            var manquants = new List<string>();
            var j = _coord1.Joueur;
            bool boss50 = Flags != null
                && Flags.Lire("mines_boss_50_vaincu");
            if (!boss50)
                manquants.Add("descente des Mines complète "
                              + "(boss étage 50, T3)");
            if (!j.ADeblocage("specialisation"))
                manquants.Add("spécialisation (Gardien de l'étage 30, "
                              + "niveau 30)");
            if (j.Niveau < 35)
                manquants.Add("niveau 35 (tu es niveau " + j.Niveau
                              + ")");
            return manquants;
        }

        void SurTransitionForet(TransitionZoneT2 t)
        {
            if (!Initialise || t.zoneCible != "elem_hiver") return;
            var manquants = ManquantsActe2();
            if (manquants.Count > 0 || AccordageActuelId() != "rosee")
            {
                Toast("Route du Val de Givre fermée : "
                      + (manquants.Count > 0
                          ? string.Join(", ", manquants)
                          : "accordage de rosée requis sur ta lame")
                      + ".");
                return;
            }
            var hiver = DonneesMondeT4.ParId("hiver");
            if (!Application.CanStreamedLevelBeLoaded(hiver.Scene))
            {
                Debug.LogError("[T4/Intégration] Scène " + hiver.Scene
                    + " absente des BuildSettings : relancer Aubelia "
                    + "> T4 > Construire T4 complet jouable.");
                return;
            }
            _carteEnAttente = "hiver";
            _spawnEnAttente = "spawn_ouest";
            _positionEnAttente = false;
            SauverDestination("elem_hiver",
                new Vector3(-72f, 1f, -28f), 90f);
            SceneManager.LoadScene(hiver.Scene);
        }

        // ---- Gates, boss, spécialisation : pont -> quête/save ----
        void SurGateOuverte(GateAccordageT4 gate)
        {
            if (!Initialise || Flags == null) return;
            Flags.Ecrire(gate.flagId, true);
            // Chaîne quête : accordage vérifié par le coordinateur
            // (déjà vrai ici, la gate Monde vient de s'ouvrir).
            if (_coord4 != null) _coord4.TraverserGate(ZoneQuete);
            EvenementsCombatT4.PublierGate(new GateElementaireT4
            {
                CarteId = carteId, GateId = gate.kind,
                AccordageRequis = gate.accordage,
                ElementRequis = gate.elementRequis,
                FlagGodot = gate.flagId, Ouverte = true,
            });
            if (directeurAudioT4 != null)
                directeurAudioT4.CoupEnclume(gate.transform.position);
            // L'ouverture elle-même est toastée via OnGateIndice
            // (messageOuvert) juste avant cet événement.
            _timerSauvegarde = 0.5f;
            RafraichirMarqueursEtCarte();
        }

        // Indice gate, mauvais accordage, ouverture et déjà
        // ouverte : tous toastés (v11, avant log seulement).
        void SurGateIndice(GateAccordageT4 gate, string texte) =>
            Toast(texte);

        void SurBossVaincu(BossVaincuT2 e)
        {
            if (directeurAudioT4 != null && mode == ModePontT4.Carte)
                directeurAudioT4.MortBoss(e.Position);
            _timerSauvegarde = 0.5f;
            RafraichirMarqueursEtCarte();
        }

        void SurPhaseBoss(PhaseBossT2 e)
        {
            if (directeurAudioT4 != null && mode == ModePontT4.Carte)
                directeurAudioT4.SignalerCombatBoss();
        }

        void SurBossElementaireVaincu(BossElementaireVaincuT4 e)
        {
            if (!Initialise || Flags == null) return;
            Flags.Ecrire(e.FlagGodot, true);
            if (e.CarteId == "coeur")
            {
                // Pont Gardien -> éveil : flag Godot + déblocage de
                // la quête finale (Octroyer l'applique aussi).
                _coord1.Joueur.AppliquerDeblocage("eveil");
                Debug.Log("[T4] Gardien du Cœur vaincu : éveil "
                          + "débloqué (niveau 50, contenu T5).");
            }
            _timerSauvegarde = 0.5f;
            RafraichirMarqueursEtCarte();
        }

        void SurElementBoss(ElementBossT4 e) =>
            Debug.Log("[T4] " + e.NomAffiche + " passe à l'élément "
                      + e.ElementId + " (phase " + e.Phase
                      + ") : change d'accordage à la forge du Seuil "
                      + "si tu veux l'avantage.");

        void SurSpecialisationChangee(ChoixSpecialisationT4 e)
        {
            if (!Initialise) return;
            Debug.Log("[T4] Spécialisation : "
                      + (string.IsNullOrEmpty(e.BrancheId)
                          ? "refus — " + e.Raison
                          : e.NomBranche));
            _timerSauvegarde = 0.5f;
            RafraichirMarqueursEtCarte();
        }

        void SurClasseChangee(ClasseT2 e)
        {
            if (!Initialise) return;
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
            if (!Initialise || string.IsNullOrEmpty(e.AccordageId))
                return;
            if (_coord1.Joueur.ElementChoisi != e.AccordageId)
            {
                _coord1.Joueur.ElementChoisi = e.AccordageId;
                _timerSauvegarde = 0.5f;
            }
        }

        void SurSortAppris(string slug) => _timerSauvegarde = 0.5f;

        // ---- Combat -> quêtes (zone quête exacte) ----
        void SurMonstreTue(MortMonstreT1 e)
        {
            if (!Initialise) return;
            string zone = ZoneQuete;
            // Objectifs ordonnés du Gardien : braseros -> tuer ->
            // relique. Foncé sans braseros : la victoire compte le
            // rituel (boss sans réapparition, sinon chaîne bloquée).
            if (e.MonstreId == "gardien_coeur_elementaire")
            {
                _coord4.Chaine.Signaler(TypeObjectifT1.Parler,
                    "brasero_coeur", 1, "");
                EvenementsT1.SignalerMonstreMort(e.MonstreId, zone);
                EvenementsT1.SignalerObjetQuete(
                    "relique_coeur_elementaire");
                var defCarte = CatalogueElementaireT4.Carte("coeur");
                BossElementairesT4.MarquerVaincu(defCarte, e.Position);
            }
            else if (EstBossDeCarte(e.MonstreId))
            {
                EvenementsT1.SignalerMonstreMort(e.MonstreId, zone);
                string relique = ReliqueBoss(zone);
                if (relique.Length > 0)
                    EvenementsT1.SignalerObjetQuete(relique);
                var defCarte = CatalogueElementaireT4.Carte(carteId);
                if (defCarte != null)
                    BossElementairesT4.MarquerVaincu(defCarte,
                                                     e.Position);
            }
            else EvenementsT1.SignalerMonstreMort(e.MonstreId, zone);
            if (SessionDonjon != null && SessionDonjon.Ouverte
                && _aileDonjonEnCours >= 0)
            {
                _monstresAileRestants--;
                if (_monstresAileRestants <= 0)
                    TerminerAileDonjon();
            }
            else if (SessionDonjon != null && SessionDonjon.Ouverte
                     && _bossDonjonPose && EstBossDeCarte(e.MonstreId))
            {
                SessionDonjon.MarquerBossVaincu();
                SessionDonjon.Fermer();
                _bossDonjonPose = false;
                Debug.Log("[T4] Donjon " + SessionDonjon.Donjon.Nom
                          + " terminé.");
            }
            MarquerCombat();
            RafraichirMarqueursEtCarte();
        }

        bool EstBossDeCarte(string monstreId)
        {
            var defCarte = CatalogueElementaireT4.Carte(carteId);
            return defCarte != null
                && !string.IsNullOrEmpty(defCarte.BossNom)
                && monstreId
                   == CatalogueElementaireT4.IdQueteBoss(defCarte);
        }

        static string ReliqueBoss(string zoneQuete) => zoneQuete switch
        {
            "crevasse_givre" => "relique_crevasse",
            "fournaise_ancienne" => "relique_fournaise",
            "tombe_tailleur" => "relique_tombe",
            "sanctuaire_sept" => "relique_sanctuaire",
            _ => "",
        };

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
                Debug.LogWarning("[T4/Intégration] Pool butin épuisé : "
                                 + "butin crédité directement.");
                CrediterButin(butin);
                return;
            }
            _butinsEnAttente[libre] = butin;
            libre.joueur = _joueur.transform;
            libre.Accepter = AccepterButin;
            libre.gameObject.SetActive(true);
            string premier = butin.Items != null
                && butin.Items.Length > 0 ? butin.Items[0].ItemId : "";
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
            if (butin.Or > 0)
                _coord1.Joueur.Inventaire.AjouterOr(butin.Or);
            if (butin.Items != null)
                foreach (var ligne in butin.Items)
                {
                    _coord1.Joueur.Inventaire.Ajouter(ligne.ItemId,
                                                      ligne.Quantite);
                    EvenementsT1.SignalerLoot(ligne.ItemId,
                                              ligne.Quantite,
                                              ZoneQuete);
                }
            RafraichirMarqueursEtCarte();
        }

        void SurExperienceCombat(ExperienceT1 e)
        {
            if (!Initialise) return;
            if (e.Source != null && e.Source.StartsWith("monstre:"))
                EvenementsT1.SignalerExperience(e.Montant, e.Source);
            var etat = _coord1.Joueur;
            if (_joueur.Niveau != etat.Niveau)
            {
                _joueur.DefinirProgression(etat.Niveau, etat.ClasseId,
                                           etat.EvolutionId);
                SynchroniserExtensions();
            }
        }

        void SurRessources(RessourcesJoueurT1 r)
        {
            if (!Initialise) return;
            var etat = _coord1.Joueur;
            if (r.PvMax > 0)
                etat.Vie = etat.VieMax * (float)r.Pv / r.PvMax;
            if (r.SpMax > 0)
                etat.Mana = etat.ManaMax * (float)r.Sp / r.SpMax;
            if (_dernierPv >= 0 && r.Pv < _dernierPv) MarquerCombat();
            _dernierPv = r.Pv;
        }

        void SurJoueurMort()
        {
            // Mort dans le monde élémentaire = retour au village/camp
            // de la carte (place), jamais en ville.
            var plaza = Ancrage("poi_plaza");
            if (plaza != null)
            {
                Teleporter(plaza.position, plaza.eulerAngles.y);
                Debug.Log("[T4] Tu te réveilles à " + Carte.Village
                          + ".");
            }
            _timerSauvegarde = 0.5f;
        }

        void MarquerCombat()
        {
            _coord1.EnCombat = true;
            _timerCombat = 6f;
            if (directeurAudioT4 != null)
                directeurAudioT4.SignalerCombatBoss();
        }

        // ---- PNJ : ids donneurs/services T4 directs ----
        void SurInteractionPnj(PnjT1 pnj)
        {
            if (!Initialise || pnj == null) return;
            // T5 partage les donneurs T4 (éveil/contrats) : son
            // coordinateur cascade vers T4/T3/T2/T1, remise incluse.
            var coord5 = FindFirstObjectByType<CoordinateurT5>();
            bool traite = coord5 != null && coord5.Chaine != null
                ? coord5.ParlerPnj(pnj.Id)
                : _coord4.ParlerPnj(pnj.Id);
            // Première quête : l'objectif Atteindre déjà vrai est
            // re-signalé après le démarrage chez l'éclaireuse.
            if (pnj.Id == "pnj_eclaireuse_mines")
                EvenementsT1.SignalerZone(ZoneQuete);
            // Marchand de village : fenêtre villages en plus du
            // dialogue/quête.
            var village = DefinitionsQuetesT4.VillageParZone(ZoneQuete);
            if (village != null && pnj.Id == village.MarchandId
                && _assembleur4 != null && _assembleur4.Villages != null)
                _assembleur4.Villages.Ouvrir("Marchands");
            if (!traite)
                pnj.AfficherBulle("La route d'abord — ta quête te "
                                  + "dira où aller. [V] services, "
                                  + "[K] spécialisation.");
            RafraichirMarqueursEtCarte();
        }

        // ---- Interactions E (PointInteractionT4) ----
        public void Interagir(PointInteractionT4 point)
        {
            if (!Initialise || point == null) return;
            switch (point.mode)
            {
                case ModeInteractionT4.Gate: InteragirGate(point); break;
                case ModeInteractionT4.Forge: InteragirForge(point); break;
                case ModeInteractionT4.Auberge:
                    string repos = _coord4.Reposer(ZoneQuete);
                    Toast(repos);
                    if (repos.Contains("restaurés"))
                        _joueur.Soigner(100000);
                    break;
                case ModeInteractionT4.Marchand:
                    if (_assembleur4 != null
                        && _assembleur4.Villages != null)
                        _assembleur4.Villages.Ouvrir("Marchands");
                    break;
                case ModeInteractionT4.Panneau:
                    if (_assembleur4 != null
                        && _assembleur4.Villages != null)
                        _assembleur4.Villages.Ouvrir("Services");
                    break;
                case ModeInteractionT4.Recolte:
                    string msg = _coord4.Recolter(point.parametre);
                    Toast(msg);
                    if (directeurAudioT4 != null)
                        directeurAudioT4.Jouer("monde/recolte",
                                               point.transform.position);
                    break;
                case ModeInteractionT4.Brasero:
                    // Brasero rituel : objectif Parler brasero_coeur
                    // (ou braseros du sanctuaire), feu réel allumé.
                    EvenementsT1.SignalerObjetQuete(point.parametre);
                    _coord4.Chaine.Signaler(TypeObjectifT1.Parler,
                        point.parametre, 1, "");
                    Debug.Log("[T4] Brasero allumé : le rituel peut "
                              + "commencer.");
                    break;
                case ModeInteractionT4.Puzzle: InteragirPuzzle(point);
                    break;
                case ModeInteractionT4.Donjon: InteragirDonjon(point);
                    break;
                case ModeInteractionT4.Coffre: InteragirCoffre(point);
                    break;
            }
            _timerSauvegarde = 0.5f;
            RafraichirMarqueursEtCarte();
        }

        void InteragirGate(PointInteractionT4 point)
        {
            if (GateOuverte(ZoneQuete))
            {
                Toast("Gate déjà ouverte : la route vers la " +
                      "carte suivante est libre.");
                return;
            }
            var gate = FindFirstObjectByType<GateAccordageT4>();
            if (gate != null) gate.Interagir(); // indice ou ouverture
            else
            {
                Debug.LogWarning("[T4/Intégration] Gate Monde absente "
                                  + "sur " + carteId + ".");
                Toast("La gate ne répond pas pour l'instant.");
            }
        }

        void InteragirForge(PointInteractionT4 point)
        {
            // Objectif Parler forge_<village> de la chaîne Acte II.
            _coord4.Chaine.Signaler(TypeObjectifT1.Parler,
                point.parametre, 1, "");
            // Accordage gratuit à la forge du village/camp, comme en
            // ville (décision T2/T3) ; accordage d'histoire exigé par
            // la gate signalé, jamais imposé en silence.
            var z = DefinitionsQuetesT4.ZoneParId(ZoneQuete);
            if (z != null && z.Gate.Length > 0 && !GateOuverte(ZoneQuete)
                && AccordageActuelId() != z.AccordageGate)
                Toast("Forge : la gate de " + z.Nom
                      + " demande l'accordage « " + z.AccordageGate
                      + " » — choisis-le ici avant d'y aller.");
            else Debug.Log("[T4] Forge d'accordage de " + Carte.Village
                           + " (choix gratuit, [F] en ville aussi).");
            if (_assembleur3 != null && _assembleur3.ForgeMarchands != null)
                _assembleur3.ForgeMarchands.Ouvrir("Forge");
            else if (_assembleur4 != null && _assembleur4.Villages != null)
                _assembleur4.Villages.Ouvrir("Services");
            if (directeurAudioT4 != null)
                directeurAudioT4.CoupEnclume(_joueur.transform.position);
        }

        // ---- Puzzles multi-éléments (Physique) ----
        void InteragirPuzzle(PointInteractionT4 point)
        {
            PuzzleMultiElementsT4 puzzle = null;
            foreach (var p in FindObjectsByType<PuzzleMultiElementsT4>(
                         FindObjectsSortMode.None))
                if (p.puzzleId == point.parametre) { puzzle = p; break; }
            if (puzzle == null)
            {
                Debug.LogWarning("[T4/Intégration] Puzzle absent : "
                                 + point.parametre);
                return;
            }
            if (puzzle.Resolu)
            {
                Debug.Log("[T4] Puzzle déjà résolu : le coffre "
                          + "t'attend près du mécanisme.");
                return;
            }
            var accordage = ElementsAccordagesAubelia
                .AccordageDepuisIdGodot(AccordageActuelId());
            var def = CataloguePuzzlesT4.De(point.parametre);
            // Plaque réelle : si l'étape suivante est une plaque, elle
            // doit être physiquement enfoncée sous un poids réel.
            if (def != null && puzzle.EtapeCourante < def.Etapes.Length
                && def.Etapes[puzzle.EtapeCourante].Action
                       == ActionPuzzleT4.PousserRocher)
            {
                bool enfoncee = false;
                foreach (var plaque in FindObjectsByType<
                             PlaquePressionT4>(FindObjectsSortMode.None))
                    enfoncee |= plaque.Enfoncee;
                if (!enfoncee)
                {
                    Debug.Log("[T4] La plaque attend un poids réel "
                              + "(40 kg) : pousse un tonneau ou un "
                              + "bloc dessus, puis reviens.");
                    return;
                }
            }
            var action = def != null
                && puzzle.EtapeCourante < def.Etapes.Length
                ? def.Etapes[puzzle.EtapeCourante].Action
                : ActionPuzzleT4.Bruler;
            if (!puzzle.SignalerAction(action, accordage))
                Debug.Log("[T4] Rien ne bouge : relis l'indice — "
                          + "l'accordage porté compte.");
            else
            {
                // Réaction physique réelle selon l'action réussie.
                if (environnementT4 != null)
                {
                    if (action == ActionPuzzleT4.Vapeur
                        || action == ActionPuzzleT4.Eteindre)
                        foreach (var z in environnementT4.zones)
                            if (z.Type == TypeZoneT4.Lave)
                                environnementT4.EauSurLave(z);
                    if (action == ActionPuzzleT4.Fondre)
                        environnementT4.FondreGlace();
                    if (action == ActionPuzzleT4.RevelerBrume)
                        environnementT4.RevelerBrume();
                    if (action == ActionPuzzleT4.Bruler)
                        environnementT4.EteindreRonces();
                    if (action == ActionPuzzleT4.PousserRocher)
                        foreach (var z in environnementT4.zones)
                            if (z.Type == TypeZoneT4.Eboulis)
                                environnementT4.LibererEboulis(z);
                }
            }
        }

        void SurPuzzleResolu(PuzzleT4 puzzle)
        {
            if (Flags != null)
                Flags.Ecrire(CataloguePuzzlesT4.FlagDe(puzzle), true);
            foreach (var point in FindObjectsByType<PointInteractionT4>(
                         FindObjectsSortMode.None))
                if (point.mode == ModeInteractionT4.Coffre
                    && point.parametre == puzzle.Id)
                    point.gameObject.SetActive(true);
            _timerSauvegarde = 0.5f;
            Debug.Log("[T4] Puzzle résolu : coffre de récompense "
                      + "ouvert près du mécanisme.");
        }

        void InteragirCoffre(PointInteractionT4 point)
        {
            string flag = "coffre_puzzle_" + point.parametre + "_pris";
            if (Flags != null && Flags.Lire(flag))
            {
                Debug.Log("[T4] Coffre déjà vidé.");
                point.gameObject.SetActive(false);
                return;
            }
            Flags?.Ecrire(flag, true);
            string materiau = MateriauRecolte(
                "recolte_" + carteId + "_cristal_1");
            _coord1.Joueur.Inventaire.Ajouter(materiau, 2);
            _coord1.Joueur.Inventaire.AjouterOr(120);
            EvenementsT1.SignalerLoot(materiau, 2, ZoneQuete);
            Debug.Log("[T4] Coffre : " + materiau + " x2, 120 or.");
            point.gameObject.SetActive(false);
        }

        // ---- Donjons groupe/solo (Combat) ----
        void InteragirDonjon(PointInteractionT4 point)
        {
            if (SessionDonjon != null && SessionDonjon.Ouverte)
            {
                Debug.Log("[T4] Donjon déjà ouvert : ailes restantes "
                          + "d'abord.");
                return;
            }
            var def = CatalogueDonjonsT4.ParId(point.parametre);
            if (def == null)
            {
                Debug.LogWarning("[T4/Intégration] Donjon inconnu : "
                                 + point.parametre);
                return;
            }
            SessionDonjon = new SessionDonjonT4();
            if (!SessionDonjon.Ouvrir(def,
                    SourceGroupe ?? SourceSolo(), out string raison))
            {
                Debug.Log("[T4] Donjon fermé : " + raison);
                SessionDonjon = null;
                return;
            }
            _aileDonjonEnCours = 0;
            _bossDonjonPose = false;
            Debug.Log("[T4] Donjon " + SessionDonjon.Donjon.Nom
                      + " ouvert (" + SessionDonjon.Membres.Length
                      + " membre(s), solo toujours possible).");
            PoserAileCourante();
        }

        ISourceGroupeT4 SourceSolo()
        {
            var j = _coord1.Joueur;
            return new SourceGroupeFixeT4(new MembreGroupeT4
            {
                Id = "joueur", Niveau = j.Niveau,
                ClasseEvolutionId = j.EvolutionId,
                AccordageId = AccordageActuelId(),
                SpecialisationId = _coord4 != null
                    ? _coord4.Specialisation.BrancheId : "",
                Role = "degats",
            });
        }

        void PoserAileCourante()
        {
            if (_combat == null || SessionDonjon == null) return;
            _monstresAileRestants = _combat.PoserAileDonjon(
                SessionDonjon, _aileDonjonEnCours, _joueur,
                _coord1.Joueur.ADeblocage("eprouve"));
            var aile = SessionDonjon.Donjon.Ailes[_aileDonjonEnCours];
            Debug.Log("[T4] Aile " + (_aileDonjonEnCours + 1) + "/"
                      + SessionDonjon.Donjon.Ailes.Length + " : "
                      + aile.Nom + " (" + _monstresAileRestants
                      + " monstres).");
        }

        void TerminerAileDonjon()
        {
            SessionDonjon.MarquerAileTerminee(
                SessionDonjon.Donjon.Ailes[_aileDonjonEnCours]);
            _aileDonjonEnCours++;
            if (_aileDonjonEnCours
                < SessionDonjon.Donjon.Ailes.Length)
            {
                var aile = SessionDonjon.Donjon.Ailes[_aileDonjonEnCours];
                bool portee = SessionDonjon.PorteAileOuverte(aile,
                    out string raisonPorte);
                Debug.Log("[T4] Porte d'accordage « "
                          + aile.AccordagePorte + " » : "
                          + (portee
                              ? "un membre la porte, la porte s'ouvre."
                              : "personne ne la porte — forge du camp "
                                + "avant de continuer."));
                if (portee) PoserAileCourante();
                else StartCoroutine(AttendreAccordageAile(
                         aile.AccordagePorte));
                return;
            }
            _aileDonjonEnCours = -1;
            _bossDonjonPose = true;
            _combat.PoserBossDonjon(SessionDonjon, _joueur,
                _coord1.Joueur.ADeblocage("eprouve"));
            var carteBoss = CatalogueElementaireT4.Carte(
                SessionDonjon.Donjon.CarteBossId);
            Debug.Log("[T4] Boss du donjon : "
                      + (carteBoss != null ? carteBoss.BossNom
                                           : SessionDonjon.Donjon.Nom)
                      + ".");
            if (directeurAudioT4 != null)
                directeurAudioT4.DefinirCombatBoss(true);
        }

        bool PorteOuverte()
        {
            var aile = SessionDonjon.Donjon.Ailes[_aileDonjonEnCours];
            return SessionDonjon.PorteAileOuverte(aile, out _);
        }

        IEnumerator AttendreAccordageAile(string accordageRequis)
        {
            // Jamais bloqué en silence : dès qu'un membre porte
            // l'accordage (forge du camp), l'aile suivante se pose.
            while (SessionDonjon != null && SessionDonjon.Ouverte
                   && !PorteOuverte())
            {
                if (AccordageActuelId() == accordageRequis)
                    SessionDonjon.Membres[0].AccordageId =
                        accordageRequis;
                yield return new WaitForSeconds(1f);
            }
            if (SessionDonjon != null && SessionDonjon.Ouverte)
                PoserAileCourante();
        }

        // ---- Marqueurs donneurs + carte points réels ----
        void RafraichirMarqueursEtCarte()
        {
            if (!Initialise || mode != ModePontT4.Carte) return;
            if (_coord4 != null && _quetes != null)
                _quetes.RafraichirMarqueurs(_coord4);
            if (_assembleur4 == null || _assembleur4.Carte == null)
                return;
            var points = new List<PointMondeT4>();
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
            {
                if (a.ZoneId != Carte.ZoneId) continue;
                if (a.Nom == "poi_plaza")
                    points.Add(new PointMondeT4
                    {
                        Id = "village_" + carteId,
                        ZoneId = ZoneQuete, Libelle = Carte.Village,
                        Type = TypePointMondeT4.Village,
                    });
                else if (a.Nom.StartsWith("boss_"))
                    points.Add(new PointMondeT4
                    {
                        Id = "boss_" + carteId, ZoneId = ZoneQuete,
                        Libelle = "Boss de " + Carte.Nom,
                        Type = TypePointMondeT4.Boss,
                    });
                else if (a.Nom.StartsWith("poi_gate_"))
                    points.Add(new PointMondeT4
                    {
                        Id = "gate_" + carteId, ZoneId = ZoneQuete,
                        Libelle = "Gate d'accordage de " + Carte.Nom,
                        Type = TypePointMondeT4.Gate,
                    });
                else if (a.Nom.StartsWith("poi_recolte_"))
                    points.Add(new PointMondeT4
                    {
                        Id = a.Nom + "_" + carteId, ZoneId = ZoneQuete,
                        Libelle = "Récolte (" + Carte.Nom + ")",
                        Type = TypePointMondeT4.Recolte,
                    });
            }
            // Donneur de la quête courante de la zone, s'il est ici.
            foreach (var q in ToutesQuetesT4())
                if (_coord4.Chaine.Actives.Contains(q.Id)
                    && q.ZoneId == ZoneQuete
                    && !string.IsNullOrEmpty(q.DonneurId))
                    foreach (var pnj in PnjT1.Tous)
                        if (pnj != null && pnj.Id == q.DonneurId)
                            points.Add(new PointMondeT4
                            {
                                Id = "donneur_" + q.Id,
                                ZoneId = ZoneQuete,
                                Libelle = q.Titre + " — "
                                          + q.DonneurNom,
                                Type = TypePointMondeT4.Donneur,
                            });
            _assembleur4.Carte.DefinirPoints(points);
        }

        static IEnumerable<QueteT4> ToutesQuetesT4()
        {
            foreach (var q in DefinitionsQuetesT4.Histoire) yield return q;
            foreach (var q in DefinitionsQuetesT4.Secondaires)
                yield return q;
        }
    }
}
