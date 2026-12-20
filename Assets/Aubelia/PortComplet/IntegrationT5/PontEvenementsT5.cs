// Aubelia Online — T5 Intégration finale, pont d'événements
// (2026-12-15, local, aucun transfert : verdicts T1-T4 d'abord).
// Branche les 4 lots T5 entre eux et avec T1-T4, sans modifier
// aucun fichier T1-T4 ni des lots T5 :
//   - éveil quête (7 quêtes, drapeaux eveil_<élément>/eveil_complet)
//     aligné éveil combat (16 voies, ultimes éveillés) : la voie se
//     choisit après l'éveil complet (alignement d'intégration,
//     proposition à valider par Dave) ;
//   - contrats : journal/carte endgame (18 contrats Standard/Éprouvé,
//     lot quêtes) + panneau combat (12 contrats chasse/collecte/boss,
//     paliers 1-3, lot combat) — récompenses versées ici (or, XP ou
//     éclats d'éveil au niveau 50, matériau), items de collecte
//     consommés à la remise, réapparition contractuelle des boss
//     déjà vaincus sans reposer leur flag, scaling endgame appliqué
//     à la pose contractuelle ;
//   - sauvegarde v5 chargée (migration v4) quand le coordinateur T5
//     est branché (cartes élémentaires) ; voie d'éveil + compteurs
//     de contrats combat + éclats dans un sidecar d'intégration
//     (la v5 du lot quêtes ne les porte pas — couture nommée) ;
//   - DirecteurAudioT5 (musique combat/boss/endgame, replis réels),
//     préréglages graphiques appliqués, accessibilité lue par les
//     fenêtres T5 (contraste, taille des dégâts en hook publié).
// Posé par le builder dans chaque scène de jeu (racine additive T5,
// idempotent). Unity absent de la VM : aucun Play prétendu.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Gameplay.T3Combat;
using Aubelia.PortComplet.Gameplay.T4Quetes;
using Aubelia.PortComplet.Gameplay.T4Combat;
using Aubelia.PortComplet.Gameplay.T5Combat;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.PortComplet.IntegrationT4;
using Aubelia.Personnage;
using Aubelia.PortComplet.Monde;
using Aubelia.UI.T5;
using Aubelia.PortComplet.Monde.T5;
using Aubelia.PortComplet.PhysiqueAudio.T5;

namespace Aubelia.PortComplet.IntegrationT5
{
    public sealed class PontEvenementsT5 : MonoBehaviour
    {
        [Tooltip("Carte combat de la scène (coeur, sanctuaire_sept, " +
                 "mines, ville…), posée par le builder.")]
        public string carteId = "";
        [Tooltip("Contexte musique calme de la scène (lot physique/son).")]
        public ContexteMusiqueT5 contexteCalme =
            ContexteMusiqueT5.Exploration;

        public static PontEvenementsT5 Instance { get; private set; }
        public bool Initialise { get; private set; }
        public CoordinateurT1 Coord1 { get; private set; }
        public CoordinateurT5 Coord5 { get; private set; }
        public ExtensionEveilT5 Eveil { get; private set; }
        public DirecteurAudioT5 Audio5 { get; private set; }
        public JoueurT1 Joueur { get; private set; }

        /// <summary>Messages joueur (toast) — la fenêtre éveil et le
        /// journal les affichent ; jamais de refus silencieux.</summary>
        public event Action<string> Message;
        public event Action EtatChange;

        bool _v5Chargee, _sidecarCharge, _audioBranche;
        bool _attenteSignalee;
        float _timerSauvegarde = -1f, _attenteDepuis;
        readonly HashSet<string> _bossContractuelsPoses =
            new HashSet<string>();

        void Awake() => Instance = this;

        void OnDestroy()
        {
            EvenementsCombatT5.ContratChange -= SurContratCombat;
            EvenementsCombatT5.EveilChange -= SurEveilChange;
            EvenementsCombatT1.MonstreTue -= SurMonstreTueAudio;
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (!Initialise) EssayerInitialiser();
            if (_timerSauvegarde > 0f)
            {
                _timerSauvegarde -= Time.deltaTime;
                if (_timerSauvegarde <= 0f) SauverTout();
            }
        }

        void EssayerInitialiser()
        {
            var assembleur1 = FindFirstObjectByType<AssembleurT1>();
            Joueur = FindFirstObjectByType<JoueurT1>();
            if (assembleur1 == null || assembleur1.Coordinateur == null
                || Joueur == null)
            {
                // Retry, mais jamais silencieux au-delà de 5 s (P0).
                if (_attenteDepuis == 0f) _attenteDepuis = Time.unscaledTime;
                else if (!_attenteSignalee
                         && Time.unscaledTime - _attenteDepuis > 5f)
                {
                    _attenteSignalee = true;
                    Debug.LogWarning("[T5/Intégration] Pont en attente : "
                        + "AssembleurT1/JoueurT1 introuvable, "
                        + "emplacement choisi non vérifié.");
                }
                return;
            }
            Coord1 = assembleur1.Coordinateur;
            Initialise = true;

            // Filet de sécurité (P0) : l'AssembleurT1 charge déjà
            // l'emplacement choisi dès Awake. On ne recharge que si
            // l'état est incohérent (autre emplacement ou verrouillé)
            // et qu'un fichier existe sur l'emplacement choisi.
            int choisi = EmplacementsAubelia.Borner(
                PlayerPrefs.GetInt(AccueilT5.CleEmplacement, 1));
            if ((choisi != Coord1.Emplacement
                 || !Coord1.SauvegardeAutorisee)
                && Coord1.Sauvegarde.Existe(choisi))
            {
                if (!Coord1.Charger(choisi))
                    Message?.Invoke("Emplacement " + choisi
                        + " illisible : sauvegarde verrouillée, "
                        + "fichier intact.");
            }
            else if (!Coord1.SauvegardeAutorisee)
                Debug.LogWarning("[T5/Intégration] Aucun personnage "
                    + "cohérent chargé (emplacement " + choisi
                    + ") : sauvegarde verrouillée.");

            // Préréglages graphiques : choix sauvegardé ou Moyen
            // RTX 3050 par défaut (lot parité/perf).
            PrereglagesGraphiquesT5.AppliquerSauvegarde();

            // Extension éveil sur le joueur existant (lot combat).
            Eveil = Joueur.GetComponent<ExtensionEveilT5>()
                    ?? Joueur.gameObject.AddComponent<ExtensionEveilT5>();

            // Coordinateur T5 si l'AssembleurT5 a pu se brancher
            // (cartes élémentaires : AssembleurT4 présent). En ville/
            // forêt/mines, pont léger : voie/contrats combat/audio/
            // paramètres restent actifs, journal/carte endgame
            // attendent les cartes (décision T4 conservée).
            var assembleur5 = FindFirstObjectByType<AssembleurT5>();
            if (assembleur5 != null && assembleur5.Coordinateur != null)
            {
                Coord5 = assembleur5.Coordinateur;
                ChargerV5();
                Coord5.DeblocageObtenu += SurDeblocageT5;
                Coord5.EtatChange += () => EtatChange?.Invoke();
                // Signes !/? T5 sur les donneurs T4 partagés :
                // rafraîchis à chaque changement d'état T5 (prête
                // ? doré incluse), pas seulement aux événements T4.
                Coord5.EtatChange += () =>
                {
                    var directeur =
                        FindFirstObjectByType<DirecteurQuetesT4>();
                    if (directeur != null && Coord5.T4 != null)
                        directeur.RafraichirMarqueurs(Coord5.T4);
                };
                AlimenterCarteEndgame(assembleur5);
            }

            ChargerSidecar();
            AlignerDrapeauxEveil();
            BrancherAudio();
            EvenementsCombatT5.ContratChange += SurContratCombat;
            EvenementsCombatT5.EveilChange += SurEveilChange;
            EvenementsCombatT1.MonstreTue += SurMonstreTueAudio;
            Debug.Log("[T5/Intégration] Pont branché, carte "
                      + (carteId.Length > 0 ? carteId : "(hors carte)")
                      + ", niveau " + Coord1.Joueur.Niveau
                      + ", éveil complet : "
                      + Coord1.Joueur.ADeblocage("eveil_complet")
                      + ", voie : "
                      + (Eveil.VoieId.Length > 0 ? Eveil.VoieId : "—")
                      + ".");
            EtatChange?.Invoke();
        }

        // ---- Sauvegarde v5 + sidecar intégration ----

        void ChargerV5()
        {
            if (_v5Chargee || Coord5 == null) return;
            _v5Chargee = true;
            int emplacement = Coord1.Emplacement;
            if (!Coord1.Sauvegarde.Existe(emplacement)) return;
            var d = Coord5.Sauvegarde.ChargerExtension(
                emplacement, out string msg, out bool migree);
            if (d == null)
            {
                Coord5.MarquerExtensionRefusee(emplacement, msg);
                Debug.LogWarning("[T5/Intégration] Extension v5 "
                                 + "refusée : " + msg);
                Message?.Invoke(msg);
                return;
            }
            Coord5.MarquerExtensionChargee(emplacement,
                                           Coord1.Joueur.Nom);
            SauvegardeT5.VersEtat(d, Coord1.Joueur, Coord5.Chaine,
                                  Coord5);
            Debug.Log("[T5/Intégration] Extension v5 : "
                      + (migree ? msg : "chargée."));
            if (migree) _timerSauvegarde = 0.5f; // pose le sidecar v5
        }

        [Serializable]
        sealed class SidecarIntegrationT5
        {
            public string nom = "";
            public string voieId = "";
            public string[] compteursCles = Array.Empty<string>();
            public int[] compteursValeurs = Array.Empty<int>();
        }

        string CheminSidecar()
        {
            string dossier = Path.Combine(
                Application.persistentDataPath, "AubeliaUnity",
                "Sauvegardes");
            return Path.Combine(dossier,
                "aubelia-unity-personnage-" + Coord1.Emplacement
                + "-t5-integration.json");
        }

        void ChargerSidecar()
        {
            if (_sidecarCharge) return;
            _sidecarCharge = true;
            if (!Coord1.SauvegardeAutorisee) return; // état incohérent
            try
            {
                string chemin = CheminSidecar();
                if (!File.Exists(chemin)) return;
                var s = JsonUtility.FromJson<SidecarIntegrationT5>(
                    File.ReadAllText(chemin));
                if (s == null || s.nom != Coord1.Joueur.Nom) return;
                var compteurs = new List<KeyValuePair<string, int>>();
                for (int i = 0; i < s.compteursCles.Length
                     && i < s.compteursValeurs.Length; i++)
                    compteurs.Add(new KeyValuePair<string, int>(
                        s.compteursCles[i], s.compteursValeurs[i]));
                Eveil.Contrats.RestaurerCompletions(compteurs);
                if (!string.IsNullOrEmpty(s.voieId))
                    Eveil.Restaurer(Coord1.Joueur.EvolutionId, s.voieId,
                                    Eveil.BrancheSpecialisationId,
                                    Eveil.DeblocageEveil);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[T5/Intégration] Sidecar illisible, "
                                 + "voie/compteurs vierges : "
                                 + e.Message);
            }
        }

        void SauverSidecar()
        {
            // Verrou P0 : jamais réécrire le sidecar d'intégration
            // depuis un état par défaut/incohérent.
            if (Coord1 == null || Eveil == null
                || !Coord1.SauvegardeAutorisee
                || Coord1.Verrou.Nom != Coord1.Joueur.Nom)
            {
                Debug.LogWarning("[T5/Intégration] Sidecar non sauvé : "
                                 + "état incohérent, fichier intact.");
                return;
            }
            try
            {
                var cles = new List<string>();
                var valeurs = new List<int>();
                foreach (var kv in Eveil.Contrats.CompteursJour)
                {
                    cles.Add(kv.Key);
                    valeurs.Add(kv.Value);
                }
                var s = new SidecarIntegrationT5
                {
                    nom = Coord1.Joueur.Nom,
                    voieId = Eveil.VoieId,
                    compteursCles = cles.ToArray(),
                    compteursValeurs = valeurs.ToArray(),
                };
                string chemin = CheminSidecar();
                Directory.CreateDirectory(Path.GetDirectoryName(chemin));
                string tmp = chemin + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(s, true));
                if (File.Exists(chemin))
                    File.Replace(tmp, chemin, chemin + ".bak");
                else File.Move(tmp, chemin);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[T5/Intégration] Sidecar non sauvé : "
                                 + e.Message);
            }
        }

        /// <summary>Sauve tout : T1-T5 si le coordinateur T5 est là,
        /// sinon T1 (+ sidecars des ponts antérieurs) et le sidecar
        /// d'intégration. Jamais la sauvegarde Godot.</summary>
        public bool SauverTout()
        {
            if (Coord1 == null || !Coord1.SauvegardeAutorisee)
            {
                Message?.Invoke(Coord1 != null
                    ? Coord1.RaisonVerrouSauvegarde
                    : "Sauvegarde bloquée : aucun personnage chargé.");
                return false;
            }
            SauverSidecar();
            return Coord5 != null ? Coord5.Sauver() : Coord1.Sauver();
        }

        // ---- Alignement des drapeaux d'éveil ----

        /// <summary>Alignement quête ↔ combat : le drapeau « eveil »
        /// (Gardien du Cœur, T4) ouvre la tournée des éléments ;
        /// « eveil_complet » (7e quête T5) débloque le choix de voie
        /// et le palier Éveil des contrats combat, comme le palier
        /// Éprouvé du journal. Proposition à valider par Dave.</summary>
        public void AlignerDrapeauxEveil()
        {
            var j = Coord1.Joueur;
            if (Coord5 != null && Coord5.Chaine.EveilComplet)
                j.AppliquerDeblocage("eveil_complet");
            Eveil.Synchroniser();
            Eveil.DeblocageEveil = j.ADeblocage("eveil_complet");
            if (string.IsNullOrEmpty(Eveil.ClasseEvolutionId))
                Eveil.ClasseEvolutionId = j.EvolutionId;
            Eveil.Niveau = j.Niveau;
        }

        void SurDeblocageT5(string id)
        {
            AlignerDrapeauxEveil();
            if (id == "eveil_complet")
            {
                Audio5?.NiveauOuEveil();
                Message?.Invoke("Éveil complet ! Choisis ta voie "
                                + "d'éveil (touche U).");
                var fenetre = FindFirstObjectByType<
                    FenetreEveilContratsT5>();
                if (fenetre != null && !Eveil.EveilChoisi)
                    fenetre.Ouvrir();
            }
            _timerSauvegarde = 0.5f;
            EtatChange?.Invoke();
        }

        void SurEveilChange(ChoixEveilT5 choix)
        {
            if (!string.IsNullOrEmpty(choix.VoieId))
            {
                Message?.Invoke("Voie d'éveil : " + choix.NomVoie
                                + " — ultime éveillé dans "
                                + "l'emplacement ult.");
                Audio5?.NiveauOuEveil();
                _timerSauvegarde = 0.5f;
            }
            EtatChange?.Invoke();
        }

        /// <summary>Choix/changement de voie avec la bourse réelle.
        /// Premier choix gratuit ; changement à la forge d'un village
        /// (3 000 or, proposition Dave) — aLaForge décidé par
        /// l'appelant (proximité forge ou fenêtre ouverte au village).</summary>
        public string ChoisirVoie(string voieId, bool aLaForge)
        {
            AlignerDrapeauxEveil();
            var j = Coord1.Joueur;
            bool ok = Eveil.ChoisirVoie(voieId, aLaForge,
                                        (int)Math.Min(int.MaxValue,
                                                      j.Inventaire.Or),
                                        out int orDepense,
                                        out string raison);
            if (!ok) return raison;
            if (orDepense > 0 && !j.Inventaire.DepenserOr(orDepense))
                return "Or insuffisant pour le changement de voie.";
            return "";
        }

        // ---- Contrats combat : versement + réapparition boss ----

        void SurContratCombat(ContratT5 c)
        {
            if (c.Etape == "termine")
            {
                VerserRecompensesContrat(c);
                Audio5?.ContratTermine();
                _timerSauvegarde = 0.5f;
            }
            else if (c.Etape == "accepte")
            {
                Audio5?.ContratAccepte();
                PreparerCibleContrat(c);
            }
            else if (c.Etape == "refuse" && c.Raison.Length > 0)
                Message?.Invoke(c.Raison);
            EtatChange?.Invoke();
        }

        void VerserRecompensesContrat(ContratT5 c)
        {
            var j = Coord1.Joueur;
            var def = CatalogueContratsT5.ParId(c.ContratId);
            if (c.Or > 0) j.Inventaire.AjouterOr(c.Or);
            // XP : avant le plafond elle fait monter ; au niveau 50
            // elle est déjà convertie en éclats par le lot combat
            // (100 XP = 1 éclat), pas de double versement.
            if (c.Experience > 0 && j.Niveau < 50)
                j.GagnerExperience(c.Experience);
            if (c.EclatsEveil > 0)
                j.Inventaire.Ajouter(
                    CatalogueContratsT5.ItemEclatEveil, c.EclatsEveil);
            if (def != null && def.MateriauId.Length > 0
                && def.MateriauQuantite > 0)
                j.Inventaire.Ajouter(def.MateriauId,
                                     def.MateriauQuantite);
            // Collecte : les items livrés sont consommés à la remise.
            if (def != null && def.Type == "collecte")
                j.Inventaire.Retirer(def.CibleId, def.Objectif);
            Message?.Invoke("Contrat terminé : " + c.NomContrat
                            + " (+" + c.Or + " or"
                            + (c.EclatsEveil > 0
                                ? ", +" + c.EclatsEveil
                                  + " éclats d'éveil" : "")
                            + ").");
        }

        /// <summary>Boss de contrat : s'il est déjà vaincu (flag posé,
        /// pas de réapparition T4), on le repose en réapparition
        /// contractuelle à l'ancrage boss/élite, scaling endgame
        /// appliqué, sans toucher son flag. Chasse : scaling publié
        /// pour l'UI, les packs déjà posés gardent leurs PV courants
        /// (couture nommée : rescale à la prochaine pose).</summary>
        void PreparerCibleContrat(ContratT5 c)
        {
            var def = CatalogueContratsT5.ParId(c.ContratId);
            if (def == null || def.ZoneId != carteId) return;
            if (def.Type != "boss") return;
            foreach (var m in FindObjectsByType<MonstreT2>(
                         FindObjectsSortMode.None))
                if (m.Definition != null
                    && m.Definition.IdEffectif == def.CibleId && m.Vivant)
                    return; // déjà là : le contrat le vise tel quel
            if (_bossContractuelsPoses.Contains(def.Id)) return;
            var carte = CatalogueElementaireT4.Carte(def.ZoneId);
            if (carte == null || string.IsNullOrEmpty(carte.BossNom))
            {
                // Mines (gardien_50) : pose par le directeur Mines T3,
                // couture nommée — le contrat compte la mort quand le
                // boss-gate 50 est refait.
                Message?.Invoke("Contrat boss : refais le boss-gate "
                                + "de l'étage 50, sa mort comptera.");
                return;
            }
            Transform ancre = null;
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
            {
                if (a.Type == TypeAncrage.Boss) { ancre = a.transform; break; }
                if (a.Type == TypeAncrage.Monstre
                    && a.Nom == "monstres_elite") ancre = a.transform;
            }
            if (ancre == null)
            {
                Message?.Invoke("Ancrage boss introuvable sur cette "
                                + "carte (défaut nommé).");
                return;
            }
            var defBoss = CatalogueElementaireT4.CreerBoss(carte, false);
            defBoss.ZoneId = carteId;
            CatalogueContratsT5.AppliquerScalingEndgame(
                defBoss, c.Palier, TailleGroupe(), ancre.position);
            var go = new GameObject("BossContractuelT5_" + def.CibleId);
            go.transform.SetParent(transform, false);
            go.transform.position = ancre.position + Vector3.up * 0.1f;
            go.AddComponent<DirectionalSpriteAnimator>();
            var vfx3 = Joueur.GetComponent<PresentateurVfxT3>();
            go.AddComponent<MonstreT2>().Initialiser(
                defBoss, Joueur,
                vfx3 != null ? vfx3.T2
                             : Joueur.GetComponent<PresentateurVfxT2>());
            _bossContractuelsPoses.Add(def.Id);
            Message?.Invoke(def.CibleNom + " réapparaît pour le "
                            + "contrat (palier " + c.Palier + ").");
        }

        int TailleGroupe()
        {
            var source = PontEvenementsT4Source();
            return source > 0 ? source : 1; // solo toujours possible
        }

        static int PontEvenementsT4Source()
        {
            // Source groupe T4 (hook statique) si un groupe existe.
            var src = Aubelia.PortComplet.IntegrationT4
                .PontEvenementsT4.SourceGroupe;
            return src != null && src.Membres() != null
                ? Math.Max(1, src.Membres().Length) : 1;
        }

        /// <summary>Jour courant pour la rotation/dégressivité des
        /// contrats combat (jour calendaire local).</summary>
        public static int JourCourant =>
            (int)(DateTime.Now.Date - new DateTime(2026, 1, 1))
                .TotalDays;

        // ---- Audio T5 + carte endgame ----

        void BrancherAudio()
        {
            if (_audioBranche) return;
            _audioBranche = true;
            bool audioNeuf = GetComponent<DirecteurAudioT5>() == null;
            Audio5 = GetComponent<DirecteurAudioT5>()
                     ?? gameObject.AddComponent<DirecteurAudioT5>();
            bool endgame = Coord1.Joueur.Niveau >= 50;
            Audio5.DefinirZone(contexteCalme, endgame);
            // Ancres émetteurs : seulement si le directeur vient
            // d'être créé (son Start, au frame suivant, les lira).
            // S'il était sérialisé par le builder, son Start les a
            // déjà consommées : réécrire après coup ne posait aucun
            // émetteur et masquait les vraies ancres (2026-12-16).
            if (audioNeuf)
            {
                Audio5.ancresForge = AncresParNom("forge");
                Audio5.ancresFeu = AncresParNom("feu", "brasero", "cheminee", "salon");
                Audio5.ancresEau = AncresParNom("riviere", "fontaine");
                Audio5.ancresMarche = AncresParNom("marche", "plaza");
                Audio5.ancresVent = AncresParNom("vent");
            }
        }

        static Transform[] AncresParNom(params string[] fragments)
        {
            var liste = new List<Transform>();
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
            {
                // Un portail/spawn n'est jamais une source sonore
                // (portail_interieur_forge/spawn_devant_forge
                // empilaient amb_forge sur la porte, 2026-12-16).
                if (a.Nom.StartsWith("portail_")
                    || a.Nom.StartsWith("spawn_")) continue;
                foreach (string f in fragments)
                    if (a.Nom.IndexOf(f, StringComparison.OrdinalIgnoreCase)
                        >= 0)
                    { liste.Add(a.transform); break; }
            }
            return liste.ToArray();
        }

        void SurMonstreTueAudio(MortMonstreT1 e)
        {
            // Mort réelle : impact/mort réels via le directeur T5 ;
            // la musique de combat retombe après son délai (6 s).
            Audio5?.SignalerCoup(false);
        }

        void AlimenterCarteEndgame(AssembleurT5 assembleur5)
        {
            if (assembleur5.Carte == null) return;
            var points = new List<PointMondeT5>();
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
            {
                if (a.Type != TypeAncrage.Pnj
                    && a.Type != TypeAncrage.Boss) continue;
                // Zone réelle de l'ancrage, normalisée vers l'id
                // carte (elem_*) : avant, la zone brute du joueur
                // (zone_fontaine…) ne matchait aucune colonne de la
                // carte endgame, les points n'apparaissaient jamais.
                string zonePoint =
                    DefinitionsQuetesT4.NormaliserZone(a.ZoneId);
                if (zonePoint.Length == 0)
                    zonePoint = DefinitionsQuetesT4.NormaliserZone(
                        Coord1.Joueur.ZoneId);
                points.Add(new PointMondeT5
                {
                    Id = a.Nom,
                    ZoneId = zonePoint,
                    Libelle = a.Note.Length > 0 ? a.Note : a.Nom,
                    Type = a.Type == TypeAncrage.Boss
                        ? TypePointMondeT5.Boss
                        : TypePointMondeT5.Donneur,
                });
            }
            assembleur5.Carte.DefinirPoints(points);
        }

        /// <summary>Hook taille des dégâts (accessibilité) pour le
        /// présentateur de nombres du lot combat : critique plus gros,
        /// jamais noir/blanc pur (palette douce).</summary>
        public int TailleDegats(int tailleBase, bool critique) =>
            AccessibiliteT5.TailleDegats(tailleBase, critique);
    }
}
