// Aubelia Online — T3 Intégration (2026-12-15, local seulement).
// COUTURE centrale des 4 lots T3 (Monde Mines 576 ancrages, Combat
// classes restantes + boss-gates, Quêtes/économie/forge sauvegarde
// v3, Physique/son) entre eux et avec T1/T2, sans modifier aucun
// fichier T1/T2/T3. Trois modes, posés par le builder unique :
//  - Mines (5 scènes-tranches) : pont complet, comme PontT2 en zone
//    T2 mais étage par étage — kills/butin/exp/PNJ avec la zone de
//    tranche exacte, mort -> dernier palier sûr atteint (règle
//    Godot), transitions d'étage (téléportation dans la tranche,
//    chargement entre tranches et vers la Crypte), gates boss/
//    énigme/palier vérifiés ici, flags persistants alignés
//    mines_boss_<N>_vaincu (Physique) = GatesMinesT3 (Combat) =
//    bossGatesVaincus v3 (Quêtes), récolte filons -> nœuds ->
//    inventaire/matériaux, carte des Mines points réels, audio.
//  - Crypte (racine additive dans T2Crypte) : ouvre le gate
//    tranche:T3 du portail Mines scellé quand l'épilogue T2 +
//    Éprouvé + niveau 20 sont là (refus nommé sinon, jamais ouvert
//    en silence), charge la tranche 1-10 sur spawn_etage_1.
//    PontT2 reste maître de la Crypte ; son avertissement « zone
//    mines pas encore construite » sur la même transition est une
//    couture nommée (aucun fichier T2 touché).
//  - Ville (racine additive légère) : continuité de sauvegarde
//    seulement — une partie sauvée dans les Mines y retourne à sa
//    position, jamais des coordonnées de mine téléportées en ville.
// Extension v3 : AssembleurT3 crée CoordinateurT3 mais ne charge
// jamais le sidecar ; ce pont charge v2 + v3 une fois (migration
// v2->v3 posée), réinjecte les flags dérivés des quêtes et
// resynchronise l'extension combat (classe/évolution/accordage/
// Éprouvé) sur l'état quêtes, source de vérité sauvegarde.
// Unity absent de la VM : aucun Play prétendu, verdict PC de Dave.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Gameplay.T2Quetes;
using Aubelia.PortComplet.Gameplay.T3Combat;
using Aubelia.PortComplet.Gameplay.T3Quetes;
using Aubelia.PortComplet.IntegrationT2;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T2;
using Aubelia.PortComplet.Monde.T3;
using Aubelia.PortComplet.PhysiqueAudio;
using Aubelia.PortComplet.PhysiqueAudio.T1;
using Aubelia.PortComplet.PhysiqueAudio.T3;
using Aubelia.UI.T3;

namespace Aubelia.PortComplet.IntegrationT3
{
    public enum ModePontT3 { Mines, Crypte, Ville }

    [DefaultExecutionOrder(750)]
    public sealed class PontEvenementsT3 : MonoBehaviour, IPositionJoueurT1
    {
        [Tooltip("Mines / Crypte (additif) / Ville (continuité).")]
        public ModePontT3 mode = ModePontT3.Mines;
        [Tooltip("Tranche de la scène Mines (0..4).")]
        public int trancheIndex;
        public DirecteurAudioT3 directeurAudioT3;

        public static PontEvenementsT3 Instance { get; private set; }
        public bool Initialise { get; private set; }
        public RegistreFlagsT2 Flags { get; private set; }
        public int EtageCourant { get; private set; }

        // Transition en attente (survit au chargement de scène).
        static int _etageEnAttente;          // 0 = aucune
        static string _spawnEnAttente = "";
        static bool _positionEnAttente;
        static Vector3 _posEnAttente;
        static float _rotEnAttente;

        CoordinateurT1 _coord1;
        CoordinateurT2 _coord2;
        CoordinateurT3 _coord3;
        AssembleurT3 _assembleur3;
        JoueurT1 _joueur;
        DirecteurCombatT3 _combat;
        DirecteurQuetesT3 _quetes;
        int _dernierPv = -1;
        float _timerPosition, _timerCombat, _timerSauvegarde;
        bool _voyageAscenseur;
        readonly Dictionary<ButinAuSolT1, ButinT1> _butinsEnAttente =
            new Dictionary<ButinAuSolT1, ButinT1>();
        readonly Dictionary<string, RecolteFilonT3> _filons =
            new Dictionary<string, RecolteFilonT3>();

        string ZoneTranche => "mines_"
            + DonneesMinesT3.Tranches[trancheIndex].Debut + "_"
            + DonneesMinesT3.Tranches[trancheIndex].Fin;

        // ---- IPositionJoueurT1 (mode Mines seulement) ----
        string IPositionJoueurT1.ZoneId => ZoneTranche;
        Vector3 IPositionJoueurT1.Position =>
            _joueur != null ? _joueur.transform.position : Vector3.zero;
        float IPositionJoueurT1.RotationY =>
            _joueur != null ? _joueur.transform.eulerAngles.y : 0f;
        void IPositionJoueurT1.Teleporter(string zone, Vector3 position,
                                          float rotationY)
        {
            if (_joueur == null) return;
            Teleporter(position, rotationY);
        }

        void Awake() => Instance = this;

        void OnEnable()
        {
            TransitionEtageT3.OnTransitionDemandee += SurTransitionEtage;
            TransitionEtageT3.OnGateRefusee += SurGateEtageRefusee;
            TransitionEtageT3.VerificateurGate = VerifierGateEtage;
            AscenseurMinesT3.OnVoyageDemande += SurVoyageAscenseur;
            AscenseurMinesT3.PalierDebloque = PalierDebloque;
            EnigmeLeviersT3.OnEnigmeResolue += SurEnigmeResolue;
            EvenementsCombatT3.GateChangee += SurGateCombatChangee;
            EvenementsCombatT2.BossVaincu += SurBossVaincu;
            EvenementsCombatT2.PhaseBossChangee += SurPhaseBoss;
            EvenementsCombatT2.ClasseChangee += SurClasseChangee;
            EvenementsCombatT2.AccordageChange += SurAccordageChange;
            EvenementsCombatT2.SortAppris += SurSortAppris;
            if (mode == ModePontT3.Crypte)
            {
                // Le portail Mines de la Crypte T2 (gate tranche:T3) :
                // ce pont devient le vérificateur et le chargeur.
                TransitionZoneT2.OnTransitionDemandee += SurTransitionCrypte;
                TransitionZoneT2.VerificateurGate = VerifierGateCrypte;
            }
            if (mode != ModePontT3.Mines) return;
            EvenementsCombatT1.MonstreTue += SurMonstreTue;
            EvenementsCombatT1.ButinTombe += SurButinTombe;
            EvenementsCombatT1.ExperienceGagnee += SurExperienceCombat;
            EvenementsCombatT1.RessourcesJoueurChangees += SurRessources;
            EvenementsCombatT1.InteractionPnjDemandee += SurInteractionPnj;
            EvenementsCombatT1.JoueurMort += SurJoueurMort;
        }

        void OnDisable()
        {
            TransitionEtageT3.OnTransitionDemandee -= SurTransitionEtage;
            TransitionEtageT3.OnGateRefusee -= SurGateEtageRefusee;
            if (TransitionEtageT3.VerificateurGate == VerifierGateEtage)
                TransitionEtageT3.VerificateurGate = null;
            AscenseurMinesT3.OnVoyageDemande -= SurVoyageAscenseur;
            if (AscenseurMinesT3.PalierDebloque == PalierDebloque)
                AscenseurMinesT3.PalierDebloque = null;
            EnigmeLeviersT3.OnEnigmeResolue -= SurEnigmeResolue;
            EvenementsCombatT3.GateChangee -= SurGateCombatChangee;
            EvenementsCombatT2.BossVaincu -= SurBossVaincu;
            EvenementsCombatT2.PhaseBossChangee -= SurPhaseBoss;
            EvenementsCombatT2.ClasseChangee -= SurClasseChangee;
            EvenementsCombatT2.AccordageChange -= SurAccordageChange;
            EvenementsCombatT2.SortAppris -= SurSortAppris;
            if (mode == ModePontT3.Crypte)
                TransitionZoneT2.OnTransitionDemandee -= SurTransitionCrypte;
            if (Instance == this) Instance = null;
            if (mode != ModePontT3.Mines) return;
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
                if (_timerSauvegarde <= 0f && _coord3 != null)
                    _coord3.Sauver(); // v1 + v2 + v3
            }
            if (mode != ModePontT3.Mines || _joueur == null) return;
            _timerPosition -= Time.deltaTime;
            if (_timerPosition <= 0f)
            {
                _timerPosition = 0.25f;
                var p = _joueur.transform.position;
                _coord1.Joueur.PosX = p.x; _coord1.Joueur.PosY = p.y;
                _coord1.Joueur.PosZ = p.z;
                _coord1.Joueur.RotationY = _joueur.transform.eulerAngles.y;
                _coord1.Joueur.ZoneId = ZoneTranche;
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
            _joueur = FindFirstObjectByType<JoueurT1>();
            if (assembleur1 == null || assembleur1.Coordinateur == null
                || assembleur2 == null || assembleur2.Coordinateur == null
                || _joueur == null)
                return;
            if (mode != ModePontT3.Ville
                && (_assembleur3 == null || _assembleur3.Coordinateur == null))
                return; // AssembleurT3 pas encore branché (retry)
            _coord1 = assembleur1.Coordinateur;
            _coord2 = assembleur2.Coordinateur;
            _coord3 = _assembleur3 != null ? _assembleur3.Coordinateur : null;
            _combat = FindFirstObjectByType<DirecteurCombatT3>();
            _quetes = FindFirstObjectByType<DirecteurQuetesT3>();
            if (directeurAudioT3 == null)
                directeurAudioT3 = FindFirstObjectByType<DirecteurAudioT3>();
            Initialise = true;

            if (mode == ModePontT3.Ville)
            {
                RedirigerSiSauvegardeMines();
                return;
            }
            EnregistrerNoeudsRecolte();
            ChargerExtensionsEtFlags();
            BrancherPhysiqueEtAmbiance();
            if (mode == ModePontT3.Mines) BrancherModeMines();
            PlacerJoueur();
            SynchroniserExtensions();
            RafraichirMarqueursEtCarte();
            if (_coord3 != null) _coord3.EtatChange += RafraichirMarqueursEtCarte;
            Debug.Log("[T3/Intégration] Pont branché, mode " + mode
                      + (mode == ModePontT3.Mines
                         ? ", tranche " + ZoneTranche
                           + ", étage " + EtageCourant : "")
                      + ", niveau " + _coord1.Joueur.Niveau + ".");
        }

        // ---- Sauvegarde v2 + v3, flags alignés ----
        void EnregistrerNoeudsRecolte()
        {
            if (_coord3 == null) return;
            foreach (var filon in FindObjectsByType<RecolteFilonT3>(
                         FindObjectsSortMode.None))
            {
                string id = filon.gameObject.name;
                _filons[id] = filon;
                // Nœud quête aligné sur le filon physique : 3 charges
                // des deux côtés (builder), respawn du nœud 180 s.
                _coord3.PoserNoeudRecolte(new NoeudRecolteT3(
                    id, filon.Materiau, filon.etage));
                filon.CoupReussi += SurCoupFilon;
            }
        }

        void ChargerExtensionsEtFlags()
        {
            int emplacement = _coord1.Emplacement;
            // Registre partagé avec PontT2 en Crypte (même fichier
            // t2-flags : les flags mines_boss_N y vivent aussi).
            var pont2 = PontEvenementsT2.Instance;
            Flags = pont2 != null && pont2.Flags != null
                ? pont2.Flags
                : new RegistreFlagsT2(emplacement, _coord1.Joueur.Nom)
                  { EcritureAutorisee = _coord1.SauvegardeAutorisee };
            RegistreFlagsPhysiqueAudio.Courant = Flags;

            if (_coord1.Sauvegarde.Existe(emplacement))
            {
                // v2 d'abord (sans recharger le v1 : forge T1 intacte).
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
                        _coord2.Competences.ReprendreDepuisT1(_coord1.Joueur);
                        _timerSauvegarde = 0.5f;
                    }
                    Debug.Log("[T3/Intégration] Extension v2 : " + msg2);
                }
                else
                {
                    _coord2.MarquerExtensionRefusee(emplacement, msg2);
                    Debug.LogWarning("[T3/Intégration] Extension v2 " +
                                      "refusée : " + msg2);
                }
                // v3 (migration v2->v3 si sidecar absent).
                var d3 = _coord3.Sauvegarde.ChargerExtension(emplacement,
                    out string msg3, out bool migree3);
                if (d3 != null)
                {
                    _coord3.MarquerExtensionChargee(emplacement,
                                                    _coord1.Joueur.Nom);
                    SauvegardeT3.VersEtat(d3, _coord1.Joueur, _coord3.Chaine,
                                          _coord3);
                    if (migree3) _timerSauvegarde = 0.5f;
                    Debug.Log("[T3/Intégration] Extension v3 : " + msg3);
                }
                else
                {
                    _coord3.MarquerExtensionRefusee(emplacement, msg3);
                    Debug.LogWarning("[T3/Intégration] Extension v3 " +
                                      "refusée : " + msg3);
                }
            }
            // Flags dérivés des quêtes (source de vérité = chaîne T3).
            var vaincus = _coord3.Chaine.BossGatesVaincus();
            GatesMinesT3.Restaurer(vaincus);
            foreach (int etageBoss in vaincus)
                Flags.DefinirSilencieux(FlagBoss(etageBoss), true);
            if (_coord3.Chaine.Terminees.Contains("leviers_profondeurs"))
                Flags.DefinirSilencieux(FlagEnigme(7), true);
            foreach (int palier in DefinitionsQuetesT3.PaliersSurs)
                if (_coord3.EtageMaxAtteint >= palier)
                    Flags.DefinirSilencieux(FlagPalier(palier), true);
            var manquants = _coord3.DeblocagesManquants();
            if (manquants.Count > 0 && _coord1.Joueur.Niveau >= 17)
                Debug.Log("[T3/Intégration] Mines verrouillées, il manque : "
                          + string.Join(", ", manquants));
        }

        public static string FlagBoss(int etageBoss) =>
            "mines_boss_" + etageBoss + "_vaincu";
        public static string FlagEnigme(int etage) =>
            "mines_leviers_e" + etage + "_resolue";
        public static string FlagPalier(int palier) =>
            "mines_palier_" + palier + "_atteint";

        bool BossVaincu(int etageBoss) =>
            GatesMinesT3.GateOuverte(etageBoss)
            || (Flags != null && Flags.Lire(FlagBoss(etageBoss)))
            || (_coord3 != null
                && _coord3.Chaine.BossGatesVaincus().Contains(etageBoss));

        bool PalierDebloque(int palier) =>
            Flags != null && Flags.Lire(FlagPalier(palier));

        void BrancherPhysiqueEtAmbiance()
        {
            // Énigmes déjà résolues : rocher déjà glissé au chargement.
            foreach (var enigme in FindObjectsByType<EnigmeLeviersT3>(
                         FindObjectsSortMode.None))
                if (Flags.Lire(FlagEnigme(enigme.etage)))
                    enigme.DefinirResolue(true, immediat: true);
            // Portes boss-gate : la porte physique lit le registre ;
            // si son Awake a précédé le branchement, on ouvre ici.
            foreach (var porte in FindObjectsByType<PorteBossGateT3>(
                         FindObjectsSortMode.None))
            {
                porte.Refus += (p, raison) => Debug.Log("[T3] " + raison);
                if (BossVaincu(porte.etageBoss) && !porte.Ouverte)
                    porte.SignalerBossVaincu();
            }
            foreach (var eboulis in FindObjectsByType<EboulisMinesT3>(
                         FindObjectsSortMode.None))
                eboulis.ImpactFort += (rb, vitesse) =>
                {
                    if (directeurAudioT3 != null)
                        directeurAudioT3.ImpactEboulis(rb.position, vitesse);
                    // Dégâts par vitesse réelle, jamais scriptés.
                    if (_joueur != null && vitesse > 6f
                        && Vector3.Distance(rb.position,
                               _joueur.transform.position) < 1.6f)
                        _joueur.RecevoirDegats(
                            Mathf.RoundToInt((vitesse - 5f) * 4f));
                };
            foreach (var wagon in FindObjectsByType<WagonnetRailsT3>(
                         FindObjectsSortMode.None))
            {
                wagon.ButoirAtteint += w =>
                {
                    if (directeurAudioT3 != null)
                        directeurAudioT3.ChocWagonnet(w.transform.position,
                                                      3f);
                };
                wagon.ChocFort += (w, vitesse) =>
                {
                    if (directeurAudioT3 != null)
                        directeurAudioT3.ChocWagonnet(w.transform.position,
                                                      vitesse);
                    if (_joueur != null
                        && Vector3.Distance(w.transform.position,
                               _joueur.transform.position) < 1.8f)
                        _joueur.RecevoirDegats(
                            Mathf.RoundToInt(vitesse * 3f));
                };
            }
        }

        void BrancherModeMines()
        {
            if (_joueur.GetComponent<PousseurObjetsT1>() == null)
                _joueur.gameObject.AddComponent<PousseurObjetsT1>();
            _joueur.tag = "Player"; // triggers TransitionEtageT3 (Monde)
            _joueur.AttaqueBaseSurToucheF = false; // F = forge T3
            _coord1.PositionJoueur = this;
            _coord1.Joueur.ZoneId = ZoneTranche;
        }

        // ---- Spawn / continuité ----
        void PlacerJoueur()
        {
            if (mode != ModePontT3.Mines) return;
            var etat = _coord1.Joueur;
            if (_positionEnAttente)
            {
                _positionEnAttente = false;
                int etage = EtageDepuisY(_posEnAttente.y);
                Teleporter(_posEnAttente, _rotEnAttente);
                SignalerArriveeEtage(etage);
                return;
            }
            if (_etageEnAttente > 0
                && DonneesMinesT3.TrancheIndexPourEtage(_etageEnAttente)
                   == trancheIndex)
            {
                int etage = _etageEnAttente;
                string spawn = _spawnEnAttente;
                _etageEnAttente = 0; _spawnEnAttente = "";
                var ancrage = Ancrage(spawn);
                if (ancrage != null)
                    Teleporter(ancrage.position, ancrage.eulerAngles.y);
                else Debug.LogError("[T3/Intégration] Spawn cible absent : "
                                    + spawn + " (étage " + etage + ").");
                SignalerArriveeEtage(etage);
                return;
            }
            // Position sauvée dans cette tranche : on y retourne.
            if (DefinitionsQuetesT3.NormaliserZone(etat.ZoneId) == ZoneTranche
                && new Vector3(etat.PosX, etat.PosY, etat.PosZ)
                       .sqrMagnitude > 1f)
            {
                Teleporter(new Vector3(etat.PosX, etat.PosY, etat.PosZ),
                           etat.RotationY);
                SignalerArriveeEtage(EtageDepuisY(etat.PosY));
                return;
            }
            // Test direct d'une scène-tranche : spawn du premier étage.
            int premier = DonneesMinesT3.Tranches[trancheIndex].Debut;
            string spawnDefaut = premier == 1
                ? "spawn_etage_1" : "spawn_haut_e" + premier;
            var defaut = Ancrage(spawnDefaut);
            if (defaut != null)
                Teleporter(defaut.position, defaut.eulerAngles.y);
            SignalerArriveeEtage(premier);
        }

        int EtageDepuisY(float y)
        {
            int position = Mathf.RoundToInt(y / DonneesMinesT3.PasVertical)
                           + 1;
            return Mathf.Clamp(
                DonneesMinesT3.Tranches[trancheIndex].Debut + position - 1,
                DonneesMinesT3.Tranches[trancheIndex].Debut,
                DonneesMinesT3.Tranches[trancheIndex].Fin);
        }

        void Teleporter(Vector3 position, float rotationY)
        {
            // Recalage au sol reel (tournee T5 2026-12-16) : une
            // position sauvee sous le terrain ou en pleine chute
            // traversait le sol en chute infinie.
            float solY = float.NaN;
            // Mines empilees : partir juste au-dessus de la
            // cible, sinon le rayon choisit le plancher de
            // l'etage 1 et remonte le joueur (marche portails
            // 2026-12-19, bas e1-e6 tous revenus y=0).
            var departRayon = new Vector3(position.x,
                position.y + 2f, position.z);
            foreach (var touche in Physics.RaycastAll(
                         departRayon, Vector3.down,
                         8f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (_joueur != null && touche.transform
                        .IsChildOf(_joueur.transform)) continue;
                if (float.IsNaN(solY) || touche.point.y > solY)
                    solY = touche.point.y;
            }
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
            _joueur.Moteur.Teleporter(position + Vector3.up * 0.2f);
            _joueur.transform.rotation = Quaternion.Euler(0f, rotationY, 0f);
            _joueur.PointReapparition = position + Vector3.up * 0.2f;
        }

        Transform Ancrage(string nom)
        {
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (a.Nom == nom) return a.transform;
            return null;
        }

        // Arrivée à un étage : packs/donneurs de l'étage, quête
        // (palier atteint), audio, ambiance, sauvegarde différée.
        void SignalerArriveeEtage(int etage)
        {
            EtageCourant = etage;
            bool eprouve = _coord1.Joueur.ADeblocage("eprouve");
            bool contratGardien = etage == 10 && _coord3 != null
                && _coord3.Chaine.Actives.Contains("contrat_gardien");
            if (_combat != null)
                _combat.PoserEtage(etage, _joueur, eprouve,
                    BossVaincu(etage) && !contratGardien);
            if (_quetes != null) _quetes.PoserEtage(etage, _joueur);
            if (_coord3 != null)
            {
                _coord3.SignalerEtage(etage);
                if (etage % 10 == 5)
                    Flags.Ecrire(FlagPalier(etage), true);
            }
            EvenementsT1.SignalerZone("mines_etage_" + etage);
            if (directeurAudioT3 != null)
                directeurAudioT3.DefinirEtage(etage);
            var ambiance = FindFirstObjectByType<AmbianceMinesT3>();
            if (ambiance != null) ambiance.AppliquerEtage(etage);
            _timerSauvegarde = 0.5f;
            RafraichirMarqueursEtCarte();
        }

        void RedirigerSiSauvegardeMines()
        {
            var etat = _coord1.Joueur;
            string zone = DefinitionsQuetesT3.NormaliserZone(etat.ZoneId);
            if (!zone.StartsWith("mines_")) return;
            int debut = int.Parse(zone.Split('_')[1]);
            string scene = DonneesMinesT3.NomScenePourEtage(debut);
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogWarning("[T3/Intégration] Sauvegarde en " + zone
                    + " mais scène " + scene + " absente des " +
                    "BuildSettings : relancer Aubelia > T3 > " +
                    "Construire T3 complet jouable.");
                return;
            }
            _positionEnAttente = true;
            _posEnAttente = new Vector3(etat.PosX, etat.PosY, etat.PosZ);
            _rotEnAttente = etat.RotationY;
            SceneManager.LoadScene(scene);
        }

        // ---- Extensions combat synchronisées sur l'état quêtes ----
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
                if (ext2 != null) { ext2.PrendreBarre = false; ext2.enabled = false; }
            }
            else if (ext2 != null)
            {
                // Écuyer/Chasseur (Pisteur/Fauconnier T2) : T2 garde
                // la barre, T3 sert au bestiaire/boss/Éprouvé.
                ext2.enabled = true;
                ext2.PrendreBarre = true;
                string classeBase = etat.ClasseId == "chasseur"
                    ? "chasseur" : "ecuyer";
                ext2.DefinirProgressionT2(etat.Niveau, classeBase,
                                          etat.EvolutionId);
                if (!string.IsNullOrEmpty(etat.ElementChoisi))
                    ext2.ChoisirAccordage(etat.ElementChoisi);
                if (ext3 != null) { ext3.PrendreBarre = false; ext3.enabled = false; }
            }
        }

        // ---- Gates et transitions d'étage (hooks Monde T3) ----
        bool VerifierGateEtage(string gate)
        {
            if (string.IsNullOrEmpty(gate)) return true;
            if (!Initialise) return false;
            if (gate.StartsWith("boss:mines_"))
            {
                int etageBoss = int.Parse(gate.Substring("boss:mines_".Length));
                return BossVaincu(etageBoss);
            }
            if (gate.StartsWith("enigme:leviers_e"))
            {
                int etage = int.Parse(
                    gate.Substring("enigme:leviers_e".Length));
                return Flags != null && Flags.Lire(FlagEnigme(etage));
            }
            if (gate == "palier:mines")
                return true; // destinations vérifiées par l'ascenseur
            Debug.LogWarning("[T3/Intégration] Gate étage inconnu : " + gate);
            return false;
        }

        void SurGateEtageRefusee(TransitionEtageT3 t)
        {
            if (!string.IsNullOrEmpty(t.messageRefus))
            {
                Debug.Log("[T3] " + t.messageRefus);
                var assembleur = FindFirstObjectByType<AssembleurT1>();
                if (assembleur != null)
                    assembleur.AfficherToast(t.messageRefus);
            }
            if (directeurAudioT3 != null) directeurAudioT3.GrilleRefus();
        }

        void SurTransitionEtage(TransitionEtageT3 t)
        {
            if (!Initialise || mode != ModePontT3.Mines) return;
            // Ascenseurs : voyage par E seulement (trigger désactivé
            // par le builder), jamais en marchant dedans.
            if (t.gate == "palier:mines") return;
            if (t.zoneCible == "crypte")
            {
                _coord3.Sauver();
                _etageEnAttente = 0;
                SceneManager.LoadScene("T2Crypte");
                return;
            }
            int cible = t.etageCible;
            if (cible < 1 || cible > 50) return;
            if (_coord3 != null && !_coord3.Chaine.EtageAccessible(cible)
                && !BossVaincu(cible - cible % 10))
            {
                Debug.Log("[T3] Étage " + cible + " verrouillé : vaincs " +
                          "le boss-gate d'abord.");
                if (directeurAudioT3 != null) directeurAudioT3.GrilleRefus();
                return;
            }
            if (DonneesMinesT3.TrancheIndexPourEtage(cible) == trancheIndex)
            {
                // Même scène-tranche : téléportation à l'échelle cible.
                var ancrage = Ancrage(t.spawnCible);
                if (ancrage == null)
                {
                    Debug.LogError("[T3/Intégration] Spawn étage absent : "
                                   + t.spawnCible);
                    return;
                }
                Teleporter(ancrage.position, ancrage.eulerAngles.y);
                SignalerArriveeEtage(cible);
                return;
            }
            string scene = DonneesMinesT3.NomScenePourEtage(cible);
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError("[T3/Intégration] Scène " + scene +
                    " absente des BuildSettings : relancer le builder T3.");
                return;
            }
            _etageEnAttente = cible;
            _spawnEnAttente = t.spawnCible;
            _positionEnAttente = false;
            _coord3.Sauver(); // v1+v2+v3 avant de changer de tranche
            SceneManager.LoadScene(scene);
        }

        // ---- Crypte -> Mines (gate tranche:T3 du Monde T2) ----
        bool VerifierGateCrypte(string gate)
        {
            if (string.IsNullOrEmpty(gate)) return true;
            if (!Initialise) return false;
            int sep = gate.IndexOf(':');
            if (sep < 0) return false;
            string type = gate.Substring(0, sep);
            string valeur = gate.Substring(sep + 1);
            switch (type)
            {
                case "tranche":
                    // T3 ouverte quand la chaîne Mines l'est ; T4
                    // jamais ouvert en silence.
                    return valeur == "T3" && _coord3 != null
                           && _coord3.DeblocagesManquants().Count == 0;
                case "quete":
                    return _coord2.Chaine.Terminees.Contains(valeur);
                case "objet":
                    return _coord1.Joueur.ObjetsQuete.Contains(valeur)
                           || (Flags != null
                               && Flags.Lire(valeur + "_obtenue"))
                           || _coord2.Chaine.Terminees.Contains(valeur);
                case "accordage":
                    string requis = valeur switch
                    {
                        "glace" or "eau" => "rosee",
                        "feu" => "braise",
                        "ombre" => "brume",
                        "terre" => "pierre",
                        _ => valeur,
                    };
                    return _coord1.Joueur.Niveau >= 8
                           && _coord1.Joueur.ElementChoisi == requis;
                default:
                    return false;
            }
        }

        void SurTransitionCrypte(TransitionZoneT2 t)
        {
            if (!Initialise || t.zoneCible != "mines") return;
            string scene = DonneesMinesT3.NomScenePourEtage(1);
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError("[T3/Intégration] Scène " + scene +
                    " absente des BuildSettings : relancer Aubelia > " +
                    "T3 > Construire T3 complet jouable.");
                return;
            }
            _etageEnAttente = 1;
            _spawnEnAttente = "spawn_etage_1";
            _positionEnAttente = false;
            _coord3.Sauver();
            SceneManager.LoadScene(scene);
        }

        // ---- Ascenseurs (hook Monde + plateforme physique) ----
        void SurVoyageAscenseur(int etageSource, int destination)
        {
            if (!Initialise || mode != ModePontT3.Mines || _voyageAscenseur)
                return;
            StartCoroutine(VoyageAscenseur(etageSource, destination));
        }

        IEnumerator VoyageAscenseur(int etageSource, int destination)
        {
            _voyageAscenseur = true;
            // Plateforme physique : elle monte pour de vrai (profil
            // accel/décél du lot Physique) ; le voyage logique suit.
            // Portage du personnage par VitessePlateforme non branché
            // au moteur joueur : couture nommée, pas un téléport sec.
            AscenseurPhysiqueMinesT3 plateforme = null;
            foreach (var a in FindObjectsByType<AscenseurPhysiqueMinesT3>(
                         FindObjectsSortMode.None))
                if (a.etageBas == etageSource) plateforme = a;
            if (plateforme != null)
            {
                plateforme.AllerA(true);
                yield return new WaitForSeconds(2.5f);
                plateforme.AllerA(false);
            }
            else yield return new WaitForSeconds(0.6f);
            _voyageAscenseur = false;

            if (destination == 0)
            {
                _coord3.Sauver();
                SceneManager.LoadScene("T2Crypte"); // surface
                yield break;
            }
            string spawn = "spawn_haut_e" + destination;
            if (DonneesMinesT3.TrancheIndexPourEtage(destination)
                == trancheIndex)
            {
                var ancrage = Ancrage(spawn);
                if (ancrage != null)
                {
                    Teleporter(ancrage.position, ancrage.eulerAngles.y);
                    SignalerArriveeEtage(destination);
                }
                yield break;
            }
            _etageEnAttente = destination;
            _spawnEnAttente = spawn;
            _positionEnAttente = false;
            _coord3.Sauver();
            SceneManager.LoadScene(
                DonneesMinesT3.NomScenePourEtage(destination));
        }

        // ---- Énigme, boss, gates : pont événements -> quête/save ----
        void SurEnigmeResolue(int etage)
        {
            if (!Initialise || Flags == null) return;
            Flags.Ecrire(FlagEnigme(etage), true);
            _timerSauvegarde = 0.5f;
            RafraichirMarqueursEtCarte();
        }

        void SurGateCombatChangee(GateMinesT3 e)
        {
            if (!Initialise || Flags == null || !e.Ouverte) return;
            Flags.Ecrire(FlagBoss(e.EtageBoss), true);
            foreach (var porte in FindObjectsByType<PorteBossGateT3>(
                         FindObjectsSortMode.None))
                if (porte.etageBoss == e.EtageBoss && !porte.Ouverte)
                    porte.SignalerBossVaincu();
            _timerSauvegarde = 0.5f;
            RafraichirMarqueursEtCarte();
        }

        void SurBossVaincu(BossVaincuT2 e)
        {
            if (directeurAudioT3 != null && mode == ModePontT3.Mines)
            {
                directeurAudioT3.MortBoss(e.Position);
                directeurAudioT3.DefinirCombatBoss(false);
            }
            _timerSauvegarde = 0.5f;
            RafraichirMarqueursEtCarte();
        }

        void SurPhaseBoss(PhaseBossT2 e)
        {
            if (directeurAudioT3 != null && mode == ModePontT3.Mines)
                directeurAudioT3.SignalerCombatBoss();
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
            if (!Initialise || string.IsNullOrEmpty(e.AccordageId)) return;
            if (_coord1.Joueur.ElementChoisi != e.AccordageId)
            {
                _coord1.Joueur.ElementChoisi = e.AccordageId;
                _timerSauvegarde = 0.5f;
            }
        }

        void SurSortAppris(string slug) => _timerSauvegarde = 0.5f;

        // ---- Combat -> quêtes (mode Mines, zone de tranche exacte) ----
        void SurMonstreTue(MortMonstreT1 e)
        {
            if (!Initialise) return;
            string zone = string.IsNullOrEmpty(e.ZoneId)
                ? ZoneTranche : e.ZoneId;
            // Boss-gate : objectifs ordonnés braseros -> tuer ->
            // relique. Si le joueur a foncé sans allumer les
            // braseros, la victoire compte le rituel (sinon boss
            // sans réapparition = chaîne bloquée, logique Dave).
            int etageBoss = EtageCourant % 10 == 0 ? EtageCourant : 0;
            if (etageBoss > 0
                && e.MonstreId == DirecteurCombatT3.CibleBoss(etageBoss))
            {
                _coord3.Chaine.Signaler(TypeObjectifT1.Parler,
                    "brasero_gardien", 2, "");
                EvenementsT1.SignalerMonstreMort(e.MonstreId, zone);
                EvenementsT1.SignalerObjetQuete(
                    DirecteurCombatT3.ReliqueBoss(etageBoss));
                GatesMinesT3.OuvrirGate(etageBoss);
                Flags.Ecrire(FlagBoss(etageBoss), true);
            }
            else EvenementsT1.SignalerMonstreMort(e.MonstreId, zone);
            if (directeurAudioT3 != null)
                directeurAudioT3.SignalerCombatBoss();
            MarquerCombat();
            RafraichirMarqueursEtCarte();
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
                Debug.LogWarning("[T3/Intégration] Pool butin épuisé : " +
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
                {
                    _coord1.Joueur.Inventaire.Ajouter(ligne.ItemId,
                                                      ligne.Quantite);
                    EvenementsT1.SignalerLoot(ligne.ItemId, ligne.Quantite,
                                              ZoneTranche);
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
            if (r.PvMax > 0) etat.Vie = etat.VieMax * (float)r.Pv / r.PvMax;
            if (r.SpMax > 0) etat.Mana = etat.ManaMax * (float)r.Sp / r.SpMax;
            if (_dernierPv >= 0 && r.Pv < _dernierPv) MarquerCombat();
            _dernierPv = r.Pv;
        }

        void SurJoueurMort()
        {
            // Mort dans les Mines = retour au dernier palier sûr
            // atteint (règle Godot), sinon entrée de la tranche.
            int palier = 0;
            foreach (int p in DefinitionsQuetesT3.PaliersSurs)
                if (PalierDebloque(p)) palier = p;
            if (palier > 0
                && DonneesMinesT3.TrancheIndexPourEtage(palier)
                   == trancheIndex)
            {
                var ancrage = Ancrage("spawn_haut_e" + palier);
                if (ancrage != null)
                {
                    Teleporter(ancrage.position, ancrage.eulerAngles.y);
                    SignalerArriveeEtage(palier);
                    return;
                }
            }
            if (palier > 0)
            {
                _etageEnAttente = palier;
                _spawnEnAttente = "spawn_haut_e" + palier;
                _positionEnAttente = false;
                SceneManager.LoadScene(
                    DonneesMinesT3.NomScenePourEtage(palier));
                return;
            }
            int premier = DonneesMinesT3.Tranches[trancheIndex].Debut;
            var defaut = Ancrage(premier == 1
                ? "spawn_etage_1" : "spawn_haut_e" + premier);
            if (defaut != null)
            {
                Teleporter(defaut.position, defaut.eulerAngles.y);
                SignalerArriveeEtage(premier);
            }
        }

        void MarquerCombat()
        {
            _coord1.EnCombat = true;
            _timerCombat = 6f;
        }

        // ---- PNJ : ids donneurs T3 directs (pnj_*) ----
        void SurInteractionPnj(PnjT1 pnj)
        {
            if (!Initialise || pnj == null) return;
            bool traite = _coord3.ParlerPnj(pnj.Id);
            if (!traite)
                pnj.AfficherBulle("La descente d'abord — ta quête " +
                                  "te dira où aller.");
            RafraichirMarqueursEtCarte();
        }

        // ---- Récolte filons -> nœuds -> inventaire/matériaux ----
        void SurCoupFilon(RecolteFilonT3 filon, string materiau,
                          int eclats)
        {
            if (!Initialise || _coord3 == null) return;
            // Le nœud quête crédite l'inventaire et signale la
            // collecte dans la tranche ; l'éclat physique éjecté
            // est le visuel réel du coup (jamais perdu dans la lave).
            string message = _coord3.Recolter(filon.gameObject.name);
            Debug.Log("[T3] " + message);
            if (directeurAudioT3 != null)
            {
                directeurAudioT3.CoupPioche(filon.transform.position,
                    filon.type == TypeFilonT3.Cristal);
                directeurAudioT3.EclatRamasse(filon.transform.position);
            }
            _timerSauvegarde = 0.5f;
            RafraichirMarqueursEtCarte();
        }

        // ---- Interactions E (PointInteractionT3) ----
        public bool Interagir(PointInteractionT3 point)
        {
            if (!Initialise || point == null) return false;
            switch (point.mode)
            {
                case ModeInteractionT3.Levier:
                    return InteragirLevier(point);
                case ModeInteractionT3.Tablette:
                    Debug.Log("[T3] Tablette : Pioche, Cristal, Flamme.");
                    if (directeurAudioT3 != null) directeurAudioT3.Levier();
                    return true;
                case ModeInteractionT3.Brasero:
                    _coord3.Chaine.Signaler(TypeObjectifT1.Parler,
                        "brasero_gardien", 1, "");
                    if (directeurAudioT3 != null)
                        directeurAudioT3.Levier();
                    RafraichirMarqueursEtCarte();
                    return true;
                case ModeInteractionT3.Fourneau:
                    _coord3.ParlerPnj("fourneau_eteint");
                    if (directeurAudioT3 != null)
                        directeurAudioT3.CoupEnclume(point.transform.position);
                    RafraichirMarqueursEtCarte();
                    return true;
                case ModeInteractionT3.PorteCinquante:
                    _coord3.ParlerPnj("porte_cinquante");
                    if (directeurAudioT3 != null)
                        directeurAudioT3.Grille(point.transform.position);
                    RafraichirMarqueursEtCarte();
                    return true;
                case ModeInteractionT3.Recolte:
                    return InteragirRecolte(point);
                case ModeInteractionT3.Ascenseur:
                    return InteragirAscenseur(point);
                case ModeInteractionT3.Comptoir:
                    _coord3.ParlerPnj("pnj_marchand_mines");
                    if (_assembleur3 != null
                        && _assembleur3.ForgeMarchands != null)
                        _assembleur3.ForgeMarchands.Ouvrir("Marchands");
                    RafraichirMarqueursEtCarte();
                    return true;
                case ModeInteractionT3.Forge:
                    if (_assembleur3 != null
                        && _assembleur3.ForgeMarchands != null)
                        _assembleur3.ForgeMarchands.Ouvrir("Forge");
                    return true;
                case ModeInteractionT3.FeuPalier:
                    _joueur.Soigner(9999);
                    _coord1.Joueur.RestaurerTout();
                    _timerSauvegarde = 0.5f;
                    Debug.Log("[T3] Repos au palier sûr : PV/SP pleins, " +
                              "sauvegarde.");
                    return true;
                case ModeInteractionT3.Coffre:
                    return InteragirCoffre(point);
                case ModeInteractionT3.Ramasser:
                    _coord1.Joueur.Inventaire.Ajouter(point.parametre, 1);
                    EvenementsT1.SignalerLoot(point.parametre, 1,
                                              ZoneTranche);
                    RafraichirMarqueursEtCarte();
                    return true;
                case ModeInteractionT3.Wagonnet:
                    return InteragirWagonnet(point);
                case ModeInteractionT3.Eboulis:
                    return InteragirEboulis(point);
                case ModeInteractionT3.Echelle:
                    return InteragirEchelle(point);
                default:
                    return false;
            }
        }

        bool InteragirLevier(PointInteractionT3 point)
        {
            EnigmeLeviersT3 enigme = null;
            foreach (var e in FindObjectsByType<EnigmeLeviersT3>(
                         FindObjectsSortMode.None))
                if (e.etage == point.etage) enigme = e;
            if (enigme == null) return false;
            bool avance = enigme.ActionnerLevier(point.parametre);
            if (directeurAudioT3 != null) directeurAudioT3.Levier();
            // Objectif Parler seulement quand la séquence avance
            // (ordre Pioche -> Cristal -> Flamme, objectifs ordonnés).
            if (avance)
                _coord3.Chaine.Signaler(TypeObjectifT1.Parler,
                    "levier_" + point.parametre, 1, "");
            RafraichirMarqueursEtCarte();
            return avance;
        }

        bool InteragirRecolte(PointInteractionT3 point)
        {
            if (!_filons.TryGetValue(point.parametre, out var filon))
                return false;
            if (filon.Epuise)
            {
                Debug.Log("[T3] Filon épuisé : il repoussera.");
                return false;
            }
            Vector3 dir = filon.transform.position
                          - _joueur.transform.position;
            return filon.Frapper(dir) >= 0;
        }

        bool InteragirAscenseur(PointInteractionT3 point)
        {
            AscenseurMinesT3 hook = null;
            foreach (var a in FindObjectsByType<AscenseurMinesT3>(
                         FindObjectsSortMode.None))
                if (a.etageSource == point.etage) hook = a;
            if (hook == null) return false;
            bool maj = EntreesAubelia.Enfoncee(Key.LeftShift)
                       || EntreesAubelia.Enfoncee(Key.RightShift);
            int destination;
            if (maj)
            {
                // Palier sûr le plus profond débloqué, autre que l'actuel.
                destination = -1;
                foreach (int d in hook.Destinations())
                    if (d > 0 && d != point.etage) destination = d;
                if (destination < 0)
                {
                    Debug.Log("[T3] Aucun autre palier sûr débloqué : " +
                              "descends d'abord, l'ascenseur suivra.");
                    if (directeurAudioT3 != null)
                        directeurAudioT3.GrilleRefus();
                    return false;
                }
            }
            else if (point.etage % 10 == 9)
                destination = DonneesMinesT3
                    .Tranches[DonneesMinesT3.TrancheIndexPourEtage(
                        point.etage)].PalierSur;
            else
                destination = 0; // palier sûr -> surface (Crypte)
            return hook.DemanderVoyage(destination);
        }

        bool InteragirCoffre(PointInteractionT3 point)
        {
            string flag = "mines_coffre_e" + point.etage + "_ouvert";
            if (Flags.Lire(flag))
            {
                Debug.Log("[T3] Coffre déjà vidé.");
                return false;
            }
            Flags.Ecrire(flag, true);
            var etage = DonneesMinesT3.GenererEtage(point.etage);
            string materiau = DonneesMinesT3.Minerais[
                etage.PalierMinerai - 1];
            _coord1.Joueur.Inventaire.Ajouter(materiau, 2);
            _coord1.Joueur.Inventaire.AjouterOr(40 + point.etage * 5);
            EvenementsT1.SignalerLoot(materiau, 2, ZoneTranche);
            if (directeurAudioT3 != null)
                directeurAudioT3.Grille(point.transform.position);
            _timerSauvegarde = 0.5f;
            Debug.Log("[T3] Coffre d'alcôve : 2 x "
                      + MateriauxT3.NomAffiche(materiau) + ", or.");
            RafraichirMarqueursEtCarte();
            return true;
        }

        bool InteragirWagonnet(PointInteractionT3 point)
        {
            WagonnetRailsT3 wagon = null;
            float meilleur = float.MaxValue;
            foreach (var w in FindObjectsByType<WagonnetRailsT3>(
                         FindObjectsSortMode.None))
            {
                float d = Vector3.Distance(w.transform.position,
                                           point.transform.position);
                if (d < meilleur) { meilleur = d; wagon = w; }
            }
            if (wagon == null) return false;
            if (wagon.EnMouvement)
            {
                wagon.SerrerFrein(true);
                Debug.Log("[T3] Frein du wagonnet serré : il s'arrêtera " +
                          "long, comme en vrai.");
            }
            else
            {
                // Poussée dans le sens du regard du joueur.
                Vector3 avant = _joueur.transform.forward;
                int sens = Vector3.Dot(avant, wagon.transform.forward)
                           >= 0f ? 1 : -1;
                wagon.Pousser(300f, sens);
                Debug.Log("[T3] Wagonnet poussé (300 N) : frein [E] " +
                          "pendant qu'il roule.");
            }
            return true;
        }

        bool InteragirEboulis(PointInteractionT3 point)
        {
            foreach (var eboulis in FindObjectsByType<EboulisMinesT3>(
                         FindObjectsSortMode.None))
            {
                if (eboulis.Declenche) continue;
                if (Vector3.Distance(eboulis.transform.position,
                        point.transform.position) > 12f) continue;
                Debug.Log("[T3] La poutre d'étai cède : éboulis !");
                return eboulis.Liberer();
            }
            Debug.Log("[T3] L'éboulis est déjà tombé.");
            return false;
        }

        bool InteragirEchelle(PointInteractionT3 point)
        {
            foreach (var t in FindObjectsByType<TransitionEtageT3>(
                         FindObjectsSortMode.None))
                if (t.gameObject.name == point.parametre)
                    return t.Demander();
            return false;
        }


        // ---- Marqueurs donneur + points carte des Mines réels ----
        void RafraichirMarqueursEtCarte()
        {
            if (!Initialise || _coord3 == null) return;
            var courante = _coord3.Chaine.HistoireCourante;
            foreach (var pnj in PnjT1.Tous)
            {
                // Toutes les quêtes du donneur (histoire, habitants,
                // contrats parallèles) : ? doré prête > ! doré
                // nouvelle > ? gris en cours (Dave, WoW, 2026-12-19).
                var marqueur = EtatMarqueurQuete.Aucun;
                foreach (var q in _coord3.Chaine.Toutes)
                {
                    if (q.DonneurId != pnj.Id) continue;
                    if (_coord3.Chaine.PreteARendre(q))
                        marqueur = EtatMarqueurQuete.PretARendre;
                    else if (_coord3.Chaine.Disponible(q)
                             && marqueur
                                != EtatMarqueurQuete.PretARendre)
                        marqueur =
                            EtatMarqueurQuete.DisponibleHistoire;
                    else if (_coord3.Chaine.Etat(q)
                                 == EtatQueteT3.EnCours
                             && marqueur == EtatMarqueurQuete.Aucun)
                        marqueur = EtatMarqueurQuete.EnCours;
                }
                pnj.DefinirMarqueur(marqueur, "t3");
            }
            if (_assembleur3 == null || _assembleur3.Carte == null) return;
            var points = new List<PointMinesT3>();
            if (mode == ModePontT3.Mines)
            {
                // Points réels de la tranche : boss, paliers, récolte,
                // donneur courant — par étage, pour le schéma vertical.
                foreach (var etage in DonneesMinesT3.GenererTranche(
                             trancheIndex))
                foreach (var a in etage.Ancrages)
                {
                    TypePointMinesT3? type = null;
                    if (a.Type == TypeAncrage.Boss)
                        type = TypePointMinesT3.Boss;
                    else if (a.Nom.StartsWith("poi_feu_palier"))
                        type = TypePointMinesT3.Palier;
                    else if (a.Nom.StartsWith("poi_filon_")
                             || a.Nom.StartsWith("poi_cristal")
                             || a.Nom.Contains("cristal_")
                             || a.Nom.Contains("eclat_")
                             || a.Nom.Contains("coeur_etoile"))
                        type = TypePointMinesT3.Recolte;
                    else if (a.Type == TypeAncrage.Pnj)
                        type = TypePointMinesT3.Donneur;
                    if (type == null) continue;
                    points.Add(new PointMinesT3
                    {
                        Id = a.Nom, Libelle = a.Note,
                        Etage = a.Etage, Type = type.Value,
                    });
                }
                if (courante != null)
                    points.Add(new PointMinesT3
                    {
                        Id = "quete_courante",
                        Libelle = courante.Titre + " — "
                                  + courante.DonneurNom,
                        Etage = Mathf.Clamp(courante.EtageMin, 1, 50),
                        Type = TypePointMinesT3.Objectif,
                    });
            }
            _assembleur3.Carte.DefinirPoints(points);
        }
    }
}
