// Aubelia Online — T1 Intégration (2026-12-15).
// PONT entre les lots Combat / Quêtes-UI-Sauvegarde / Physique-Son :
//   EvenementsCombatT1.MonstreTue        -> EvenementsT1.SignalerMonstreMort
//   EvenementsCombatT1.ButinTombe        -> ButinAuSolT1 physique (arc réel)
//                                           + hook Accepter -> or/inventaire
//   EvenementsCombatT1.InteractionPnj    -> CoordinateurT1.ParlerPnj
//   EvenementsCombatT1.ExperienceGagnee  -> EvenementsT1.SignalerExperience
//   DeclencheurZoneQueteT1 (porte sud…)  -> SignalerZone + musique + minimap
//
// SOURCE UNIQUE d'expérience/niveau : EtatJoueurT1 (lot Quêtes, seuils de
// la trame + sauvegarde). JoueurT1 (combat) gagne son exp de monstre et la
// publie ; le pont la transmet UNE fois au coordinateur, puis resynchronise
// JoueurT1.Niveau/ClasseId sur l'état quêtes (DefinirProgression). L'exp de
// quête ne repasse jamais par le hub combat : pas de double exp possible.
// PV/SP : le combat est la source pendant le fight, l'état quêtes miroite
// en proportion pour HUD/sauvegarde ; un soin d'inventaire (potion) qui
// remonte l'état au-dessus du combat est répercuté sur JoueurT1.
// Touches : F = forge (AssembleurT1), attaque de base = clic gauche
// (JoueurT1.AttaqueBaseSurToucheF coupé ici) ; E = PNJ à proximité
// seulement (AssembleurT1.InteractionDonneurDistance coupé par le builder).
// Unity absent de la VM : aucun Play prétendu, verdict sur le PC de Dave.
using System.Collections.Generic;
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.IntegrationArt;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T1; // plan ville intermédiaire
using Aubelia.PortComplet.PhysiqueAudio.T1;
using Aubelia.UI.T1;

namespace Aubelia.PortComplet.IntegrationT1
{
    [DefaultExecutionOrder(500)]
    public sealed class PontEvenementsT1 : MonoBehaviour, IPositionJoueurT1
    {
        [Tooltip("Vide = premier AssembleurT1 de la scène.")]
        public AssembleurT1 assembleur;
        [Tooltip("Vide = premier DirecteurAudioT1 de la scène.")]
        public DirecteurAudioT1 directeurAudio;

        public string ZoneActuelleId { get; private set; } = "zone_auberge";

        /// <summary>Zone réelle de la scène (intérieurs Art P2 :
        /// minimap/quêtes ne doivent pas hériter du défaut forêt).</summary>
        public void DefinirZoneActuelle(string zoneId)
        {
            if (string.IsNullOrEmpty(zoneId)) return;
            ZoneActuelleId = zoneId;
            // Minimaps T1/T2 lisent EtatJoueur.ZoneId : sans ce sync,
            // sortir d'un intérieur en ville gardait « Forêt et
            // rivière » de la sauvegarde (QA entrée 2026-12-16).
            if (_coord != null && _coord.Joueur != null)
                _coord.Joueur.ZoneId = zoneId;
        }
        public bool Initialise { get; private set; }

        CoordinateurT1 _coord;
        JoueurT1 _joueur;
        int _dernierNiveauSync = -1;
        string _derniereClasseSync = "";
        string _derniereEvolutionSync = "";
        int _dernierPv = -1;
        float _timerPosition, _timerCombat;
        readonly Dictionary<ButinAuSolT1, ButinT1> _butinsEnAttente =
            new Dictionary<ButinAuSolT1, ButinT1>();

        // ---- IPositionJoueurT1 : sauvegarde position/zone réelles ----
        string IPositionJoueurT1.ZoneId => ZoneActuelleId;
        Vector3 IPositionJoueurT1.Position =>
            _joueur != null ? _joueur.transform.position : Vector3.zero;
        float IPositionJoueurT1.RotationY =>
            _joueur != null ? _joueur.transform.eulerAngles.y : 0f;
        void IPositionJoueurT1.Teleporter(string zoneId, Vector3 position,
                                          float rotationY)
        {
            if (_joueur == null) return;
            ZoneActuelleId = string.IsNullOrEmpty(zoneId) ? ZoneActuelleId : zoneId;
            if (_coord != null && _coord.Joueur != null)
                _coord.Joueur.ZoneId = ZoneActuelleId;
            // Recalage au sol reel (tournee T5 2026-12-16) : une
            // position sauvee sous le terrain = chute infinie.
            float solY = float.NaN;
            var departRayon = new Vector3(position.x,
                Mathf.Max(position.y, 40f) + 30f, position.z);
            foreach (var touche in Physics.RaycastAll(
                         departRayon, Vector3.down,
                         160f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (touche.transform.IsChildOf(_joueur.transform))
                    continue;
                if (float.IsNaN(solY) || touche.point.y > solY)
                    solY = touche.point.y;
            }
            if (!float.IsNaN(solY) && position.y < solY + 0.1f)
                position.y = solY + 0.1f;
            _joueur.Moteur.Teleporter(position + Vector3.up * 0.2f);
            _joueur.transform.rotation = Quaternion.Euler(0f, rotationY, 0f);
        }

        void OnEnable()
        {
            EvenementsCombatT1.MonstreTue += SurMonstreTue;
            EvenementsCombatT1.ButinTombe += SurButinTombe;
            EvenementsCombatT1.ExperienceGagnee += SurExperienceCombat;
            EvenementsCombatT1.RessourcesJoueurChangees += SurRessources;
            EvenementsCombatT1.InteractionPnjDemandee += SurInteractionPnj;
            EvenementsCombatT1.JoueurMort += SurJoueurMort;
            EvenementsT1.ZoneAtteinte += SurZoneAtteinte;
        }

        // Dave 2026-12-17 : glace -> ville, puis Play revenait a
        // la glace. Cause : ZoneActuelleId restait la zone quittee
        // (foret/elem_hiver, posee au premier placement depuis la
        // sauvegarde) et CoordinateurT1.Sauver() recopiait cette
        // zone perimee par-dessus la destination a chaque save en
        // ville. Toute entree de zone ville/Abords/interieur
        // synchronise maintenant la zone reelle de la scene.
        void SurZoneAtteinte(string zoneId)
        {
            if (string.IsNullOrEmpty(zoneId)) return;
            string zone = zoneId == "abords" ? "zone_lisiere_foret"
                : zoneId == "ville" ? "zone_fontaine" : zoneId;
            if (!zone.StartsWith("zone_")
                && !zone.StartsWith("interieur_")) return;
            ZoneActuelleId = zone;
            if (_coord != null && _coord.Joueur != null)
                _coord.Joueur.ZoneId = zone;
        }

        void OnDisable()
        {
            EvenementsCombatT1.MonstreTue -= SurMonstreTue;
            EvenementsCombatT1.ButinTombe -= SurButinTombe;
            EvenementsCombatT1.ExperienceGagnee -= SurExperienceCombat;
            EvenementsCombatT1.RessourcesJoueurChangees -= SurRessources;
            EvenementsCombatT1.InteractionPnjDemandee -= SurInteractionPnj;
            EvenementsCombatT1.JoueurMort -= SurJoueurMort;
            EvenementsT1.ZoneAtteinte -= SurZoneAtteinte;
            if (_coord != null) _coord.EtatChange -= SurEtatChange;
        }

        void Update()
        {
            if (!Initialise) { EssayerInitialiser(); return; }
            // Position réelle -> état (minimap joueur + sauvegarde).
            _timerPosition -= Time.deltaTime;
            if (_timerPosition <= 0f && _joueur != null)
            {
                _timerPosition = 0.25f;
                var p = _joueur.transform.position;
                _coord.Joueur.PosX = p.x; _coord.Joueur.PosY = p.y;
                _coord.Joueur.PosZ = p.z;
                _coord.Joueur.RotationY = _joueur.transform.eulerAngles.y;
            }
            if (_timerCombat > 0f)
            {
                _timerCombat -= Time.deltaTime;
                if (_timerCombat <= 0f) _coord.EnCombat = false;
            }
        }

        void EssayerInitialiser()
        {
            if (assembleur == null)
                assembleur = FindFirstObjectByType<AssembleurT1>();
            if (directeurAudio == null)
                directeurAudio = FindFirstObjectByType<DirecteurAudioT1>();
            _joueur = FindFirstObjectByType<JoueurT1>();
            if (assembleur == null || assembleur.Coordinateur == null ||
                _joueur == null)
                return; // Bootstrap/Assembleur pas encore passés : on réessaie
            _coord = assembleur.Coordinateur;
            Initialise = true;

            // Pousseur d'objets sur le joueur runtime (CharacterController
            // ne pousse pas les Rigidbody tout seul, lot Physique).
            if (_joueur.GetComponent<PousseurObjetsT1>() == null)
                _joueur.gameObject.AddComponent<PousseurObjetsT1>();
            _joueur.tag = "Player"; // triggers portails/transitions
            _joueur.AttaqueBaseSurToucheF = false; // F = forge, clic = attaque
            _coord.PositionJoueur = this;
            _coord.EtatChange += SurEtatChange;

            // Portail intérieur (intégration art) : le spawn d'arrivée
            // prime sur la position sauvée, qui appartient à l'autre
            // scène (ville <-> auberge/forge).
            var etat = _coord.Joueur;
            bool arriveePortail = false;
            string sceneActuelle = UnityEngine.SceneManagement
                .SceneManager.GetActiveScene().name;
            if (PortailsInterieursArt.ConsommerEnAttente(sceneActuelle,
                    out string zonePortail, out string spawnPortail))
            {
                foreach (var a in FindObjectsByType<PointAncrageMonde>(
                             FindObjectsSortMode.None))
                {
                    if (a.Nom != spawnPortail) continue;
                    ((IPositionJoueurT1)this).Teleporter(
                        PortailsInterieursArt.ZoneApresArrivee(zonePortail),
                        a.transform.position, a.transform.eulerAngles.y);
                    _joueur.PointReapparition = a.transform.position
                                                + Vector3.up * 0.2f;
                    arriveePortail = true;
                    break;
                }
                if (!arriveePortail)
                    Debug.LogError("[T1/Intégration] Spawn portail "
                        + "intérieur absent : " + spawnPortail + " ("
                        + sceneActuelle + ") — position sauvée gardée.");
            }
            // Chargement déjà fait par AssembleurT1.Awake : replacer le
            // joueur à la position sauvée. Personnage existant : sa
            // vraie position fait foi, où qu'elle soit. Nouveau
            // personnage (naissance ville écrite à la création,
            // Dave 2026-12-17) ou ancien défaut « pos 0 » en zone
            // ville : spawn_joueur de la place, jamais la forêt.
            // Zone hors ville + position invalide : on ne déplace
            // rien ici, la continuité T2/T3/T4 tranche.
            var posSauvee = new Vector3(etat.PosX, etat.PosY, etat.PosZ);
            if (arriveePortail) { /* spawn portail déjà appliqué */ }
            else if (!EtatJoueurT1.PositionInvalide(
                         etat.PosX, etat.PosY, etat.PosZ))
                ((IPositionJoueurT1)this).Teleporter(etat.ZoneId, posSauvee,
                                                     etat.RotationY);
            else if (EtatJoueurT1.EstZoneVille(etat.ZoneId))
            {
                etat.PlacerNaissance();
                var naissance = AncrageSpawnVille();
                ((IPositionJoueurT1)this).Teleporter(etat.ZoneId,
                    naissance, etat.RotationY);
                _joueur.PointReapparition = naissance + Vector3.up * 0.2f;
                Debug.Log("[T1/Intégration] Premier placement : "
                          + "naissance ville au spawn_joueur "
                          + naissance + ".");
            }
            else
                ZoneActuelleId = etat.ZoneId;

            SyncProgression(annoncer: false);
            RafraichirMarqueursEtMinimap();
            Debug.Log("[T1/Intégration] Pont branché : combat -> quêtes/" +
                      "inventaire, exp source unique EtatJoueurT1, zone " +
                      ZoneActuelleId + ".");
        }

        // Ancrage spawn_joueur DE LA VILLE (place/fontaine) ;
        // repli = coordonnées de naissance. Le filtre zone évite
        // un homonyme posé dans une autre racine de la scène.
        static Vector3 AncrageSpawnVille()
        {
            Vector3 repli = new Vector3(EtatJoueurT1.PosNaissanceX,
                EtatJoueurT1.PosNaissanceY, EtatJoueurT1.PosNaissanceZ);
            Vector3 sansZone = repli;
            bool trouveSansZone = false;
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
            {
                if (a.Nom != "spawn_joueur") continue;
                if (a.ZoneId == "ville") return a.transform.position;
                if (string.IsNullOrEmpty(a.ZoneId) && !trouveSansZone)
                { sansZone = a.transform.position; trouveSansZone = true; }
            }
            return sansZone;
        }

        // ---- Combat -> Quêtes ----
        void SurMonstreTue(MortMonstreT1 e)
        {
            if (!Initialise) return;
            string cible = MapperCibleQuete(e.MonstreId);
            EvenementsT1.SignalerMonstreMort(cible,
                ZoneQueteDepuisPosition(e.Position));
            if (directeurAudio != null)
            {
                directeurAudio.SignalerCombat();
                directeurAudio.MortMonstre(e.Position);
            }
            MarquerCombat();
        }

        // Les packs ambiants comptent pour l'objectif de la quête active :
        // slimes de la fontaine = slime_ombre (q01), gobelins des Abords =
        // gobelin_bottes (q04). Les monstres de quête posés par
        // DirecteurQuetesT1 portent déjà leur cibleId, identité sinon.
        string MapperCibleQuete(string monstreId)
        {
            var q = _coord != null ? _coord.Chaine.Courante : null;
            if (q == null || !_coord.Chaine.Active) return monstreId;
            if (q.id == "q01_ombre_partie" && monstreId == "slime")
                return "slime_ombre";
            if (q.id == "q04_pas_sans_pieds" && monstreId == "gobelin")
                return "gobelin_bottes";
            return monstreId;
        }

        static string ZoneQueteDepuisPosition(Vector3 p)
        {
            if (p.z > -45f) return "zone_fontaine";
            if (p.z > -100f) return "zone_abords_sud";
            if (p.z > -125f) return "zone_camp_maitres";
            if (p.z > -138f) return "zone_pont_riviere";
            return "zone_lisiere_foret";
        }

        // ---- Butin physique -> inventaire/or ----
        void SurButinTombe(ButinT1 butin)
        {
            if (!Initialise) return;
            ButinAuSolT1 libre = null;
            foreach (var b in FindObjectsByType<ButinAuSolT1>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!b.gameObject.activeSelf) { libre = b; break; }
            if (libre == null)
            {
                // Pool épuisé/absent : crédit direct, jamais de butin perdu.
                Debug.LogWarning("[T1/Intégration] Aucun ButinAuSolT1 libre " +
                                 "dans le pool : butin crédité directement.");
                CrediterButin(butin);
                return;
            }
            _butinsEnAttente[libre] = butin;
            libre.joueur = _joueur != null ? _joueur.transform : null;
            libre.Accepter = AccepterButin;
            libre.gameObject.SetActive(true);
            string premier = butin.Items != null && butin.Items.Length > 0
                ? butin.Items[0].ItemId : "";
            libre.LancerDepuis(butin.Position, premier,
                butin.Items != null && butin.Items.Length > 0
                    ? butin.Items[0].Quantite : 1,
                butin.Or, "Butin");
        }

        // Hook inventaire du lot Physique : on accepte toujours en T1
        // (pas de limite de sac), on crédite or + items + objectifs.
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
            {
                _coord.Joueur.Inventaire.AjouterOr(butin.Or);
                if (directeurAudio != null) directeurAudio.Or();
            }
            if (butin.Items != null)
                foreach (var ligne in butin.Items)
                    EvenementsT1.SignalerLoot(ligne.ItemId, ligne.Quantite,
                        ZoneActuelleId);
        }

        // ---- Expérience : source unique EtatJoueurT1 ----
        void SurExperienceCombat(ExperienceT1 e)
        {
            if (!Initialise) return;
            // Seule l'exp de monstre traverse le pont ; l'exp de quête est
            // octroyée directement par le coordinateur (jamais doublée).
            if (e.Source != null && e.Source.StartsWith("monstre:"))
                EvenementsT1.SignalerExperience(e.Montant, e.Source);
            SyncProgression(annoncer: true);
        }

        void SyncProgression(bool annoncer)
        {
            if (_coord == null || _joueur == null) return;
            int niveau = _coord.Joueur.Niveau;
            string classe = _coord.Joueur.ClasseId;
            // Évolution incluse dans la garde : le choix q10 (et sa
            // restauration au chargement) change la tenue sculptée
            // sans changer niveau ni classe de base. Ce sync est le
            // point unique choix classe/évolution + Charger +
            // NouveauPersonnage (tous via CoordinateurT1.EtatChange,
            // plus le sync initial de EssayerInitialiser).
            string evolution = _coord.Joueur.EvolutionId ?? "";
            if (niveau == _dernierNiveauSync && classe == _derniereClasseSync
                && evolution == _derniereEvolutionSync)
                return;
            bool monte = annoncer && _dernierNiveauSync > 0 &&
                         niveau > _dernierNiveauSync;
            _dernierNiveauSync = niveau;
            _derniereClasseSync = classe;
            _derniereEvolutionSync = evolution;
            _joueur.DefinirProgression(niveau, classe, evolution);
            if (monte && directeurAudio != null) directeurAudio.Niveau();
            RafraichirMarqueursEtMinimap();
        }

        // ---- PV/SP combat -> HUD/sauvegarde (miroir en proportion) ----
        void SurRessources(RessourcesJoueurT1 r)
        {
            if (!Initialise) return;
            var etat = _coord.Joueur;
            if (r.PvMax > 0) etat.Vie = etat.VieMax * (float)r.Pv / r.PvMax;
            if (r.SpMax > 0) etat.Mana = etat.ManaMax * (float)r.Sp / r.SpMax;
            if (_dernierPv >= 0 && r.Pv < _dernierPv)
            {
                MarquerCombat();
                if (directeurAudio != null && _joueur != null)
                    directeurAudio.DegatsRecus(_joueur.transform.position);
            }
            _dernierPv = r.Pv;
        }

        void SurJoueurMort()
        {
            // Réapparition au spawn ville gérée par JoueurT1 ; on resynchronise
            // zone/musique, la vie remonte via RessourcesJoueurChangees.
            SignalerEntreeZone("zone_auberge", ZoneT1.Ville);
        }

        void MarquerCombat()
        {
            if (_coord == null) return;
            _coord.EnCombat = true;
            _timerCombat = 6f;
        }

        // ---- État quêtes -> combat (soin potion, niveau, marqueurs) ----
        void SurEtatChange()
        {
            if (!Initialise) return;
            SyncProgression(annoncer: true);
            // Potion/inventaire : si l'état dépasse le combat, soigner.
            var etat = _coord.Joueur;
            if (_joueur != null && etat.VieMax > 0 && _joueur.PvMax > 0)
            {
                float proportionEtat = etat.Vie / etat.VieMax;
                float proportionCombat = (float)_joueur.Pv / _joueur.PvMax;
                if (proportionEtat > proportionCombat + 0.02f)
                    _joueur.Soigner(Mathf.RoundToInt(
                        (proportionEtat - proportionCombat) * _joueur.PvMax));
            }
            RafraichirMarqueursEtMinimap();
        }

        // ---- PNJ : ids combat -> ids donneurs RegistreT1 ----
        static string IdQuetePnj(string idCombat) => idCombat switch
        {
            "aubergiste" => "pnj_aubergiste",
            "boulangere" => "pnj_boulangere",
            "bram_forgeron" => "pnj_bram_forgeron",
            "bram_camp" => "pnj_bram_forgeron",
            "maitre_ecuyer" => "pnj_maitre_ecuyer",
            "maitre_chasseur" => "pnj_maitre_chasseur",
            "maitre_runiste" => "pnj_maitre_runiste",
            "maitre_pelerin" => "pnj_maitre_pelerin",
            "noe_apprenti" => "pnj_noe",
            "stele_brume" => "interactable_stele_brume",
            "collecteur" => "pnj_collecteur",
            "ombre_joueur" => "interactable_ombre_joueur",
            _ => "",
        };

        void SurInteractionPnj(PnjT1 pnj)
        {
            if (!Initialise || pnj == null) return;
            // Objectif q07 : rejoindre Noé sur le pont (pas un donneur).
            if (pnj.Id == "noe_pont")
            {
                EvenementsT1.SignalerPnj("noe_pont");
                pnj.AfficherBulle("Tu m'as suivi ! Les pas, derrière moi…");
                RafraichirMarqueursEtMinimap();
                return;
            }
            string idQuete = IdQuetePnj(pnj.Id);
            bool traite = idQuete.Length > 0 && _coord.ParlerPnj(idQuete);
            if (!traite)
            {
                // PNJ d'ambiance / donneur pas encore au tour : une ligne.
                pnj.AfficherBulle(pnj.Id switch
                {
                    "marchand" => "Regarde mes étals, voyageur.",
                    "conservateur" => "La place des maîtres t'attend, en temps voulu.",
                    "herboriste" => "Les herbes des Abords sont fraîches, ce matin.",
                    "tavernier" => "Une chope ? Les rumeurs sont gratuites.",
                    "voyageur" => "Belle ville. La route m'a crevé.",
                    "clerc_archives" => "Le maire est en ville. Je garde les registres.",
                    "habitante" => "Entre, le feu est allumé.",
                    "pnj_garde_porte_sud" => "Les Abords sont au sud. Reste sur le chemin, au début.",
                    "pnj_fermiere" => "Les scarabées mangent mes récoltes, à l'est.",
                    _ => "Pas maintenant — ta quête d'abord.",
                });
            }
            RafraichirMarqueursEtMinimap();
        }

        // ---- Zones (porte sud, POI) : quêtes + musique + minimap ----
        public void SignalerEntreeZone(string zoneQueteId, ZoneT1 zoneAudio)
        {
            if (string.IsNullOrEmpty(zoneQueteId) ||
                zoneQueteId == ZoneActuelleId)
            {
                if (directeurAudio != null) directeurAudio.DefinirZone(zoneAudio);
                return;
            }
            ZoneActuelleId = zoneQueteId;
            EvenementsT1.SignalerZone(zoneQueteId); // objectif q04 + ZoneId save
            if (directeurAudio != null) directeurAudio.DefinirZone(zoneAudio);
            if (assembleur != null && assembleur.Minimap != null)
            {
                bool abords = zoneAudio == ZoneT1.Abords;
                // Ville intermédiaire : minimap centrée forteresse,
                // rayon couvrant l'enceinte 56x52 (62 m) ; Abords
                // inchangés.
                assembleur.Minimap.CentreMonde = abords
                    ? new Vector3(0f, 0f, -105f)
                    : new Vector3(PlanVilleVasteT1.CentreForteresse.x, 0f,
                                  PlanVilleVasteT1.CentreForteresse.y);
                assembleur.Minimap.RayonMonde = 62f; // ville intermédiaire et Abords
            }
            RafraichirMarqueursEtMinimap();
        }

        // Marqueurs ! sur le donneur courant + points minimap réels (PNJ
        // posés en scène + POI de la trame), via MinimapT1.DefinirPoints.
        void RafraichirMarqueursEtMinimap()
        {
            if (_coord == null) return;
            var q = _coord.Chaine.Courante;
            var donneurs = q != null
                ? RegistreT1.Donneurs(q.id)
                : System.Array.Empty<DonneurT1>();
            foreach (var pnj in PnjT1.Tous)
            {
                string idQuete = IdQuetePnj(pnj.Id);
                bool estDonneur = false;
                foreach (var d in donneurs)
                    if (d.PnjId == idQuete) estDonneur = true;
                // Sémantique WoW (Dave, 2026-12-19) : ! doré =
                // nouvelle quête, ? gris = en cours pas prête,
                // ? doré = prête à remettre, ! gris = niveau
                // insuffisant.
                bool prete = _coord.Chaine.PreteARendre;
                pnj.DefinirMarqueur(!estDonneur
                    ? EtatMarqueurQuete.Aucun
                    : _coord.Chaine.Disponible
                        ? EtatMarqueurQuete.DisponibleHistoire
                    : prete
                        ? EtatMarqueurQuete.PretARendre
                    : _coord.Chaine.Active
                        ? EtatMarqueurQuete.EnCours
                    : _coord.Chaine.EnAttenteNiveau
                        ? EtatMarqueurQuete.NiveauInsuffisant
                        : EtatMarqueurQuete.Aucun, "t1");
            }
            if (assembleur == null || assembleur.Minimap == null) return;
            var points = new List<PointMinimap>();
            var dore = new Color(0.95f, 0.80f, 0.45f);
            var creme = new Color(1f, 0.96f, 0.88f);
            foreach (var pnj in PnjT1.Tous)
                points.Add(new PointMinimap(pnj.Id, pnj.NomAffiche,
                    pnj.transform.position, dore));
            foreach (var nom in new[]
                     {
                         "poi_fontaine", "poi_camp_maitres", "poi_entree_mines",
                         "poi_pont_riviere", "poi_steles_falaises",
                         "poi_lisiere_foret", "poi_entree_crypte",
                         "portail_abords",
                     })
                points.Add(new PointMinimap(nom, nom,
                    AncragesIntegrationT1.Position(nom, Vector3.zero), creme));
            assembleur.Minimap.DefinirPoints(points);
        }
    }
}
