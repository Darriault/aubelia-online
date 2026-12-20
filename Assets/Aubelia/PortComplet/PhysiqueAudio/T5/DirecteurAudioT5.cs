// Aubelia Online — Port complet T5 FINAL, lot Physique/Elements/Son.
// Directeur audio final : transitions musicales combat / boss /
// endgame + branchement des replis reels de l'audit T5, sur la
// banque de 78 clips reels (4 musiques Kevin MacLeod CC BY 4.0
// credit obligatoire, 44 Freesound CC0 dont 16 sorts/arc/caverne
// Art P1, 30 Kenney CC0). Aucun synthetise, aucun repli qui ment.
// Machine a etats musicale (hysteresis anti-papillonnage) :
// - Calme de zone : ville/auberge/exploration reelles, ou Silence
//   assume (crypte, mines, sanctuaire : choix T2/T3/T4 conserve).
// - Combat ordinaire : Clash Defiant seulement si le combat dure
//   (delai d'entree), jamais pour un slime tue en un coup.
// - Boss : Clash Defiant immediat, sortie lente apres la mort.
// - Endgame : contrats calmes = exploration, contrats/boss =
//   combat, victoire/defaite/eveil = replis reels nommes.
// Les coups signalent le combat (SignalerCoup) ; sans coup pendant
// delaiSortieCombat, retour au calme de la zone. Unity absent de la
// VM : aucun Play pretendu, verdict sur le PC de Dave.
using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.PortComplet.Monde;

namespace Aubelia.PortComplet.PhysiqueAudio.T5
{
    public enum ContexteMusiqueT5
    {
        Ville, Auberge, Exploration, Silence, // calmes de zone
        Combat, Boss,                          // Clash Defiant reel
        EndgameCalme, EndgameCombat,           // contrats/eveil
        Cinematique                            // bande-son reelle existante
    }

    public class DirecteurAudioT5 : MonoBehaviour
    {
        [Header("Zone / calme de retour")]
        public ContexteMusiqueT5 contexteCalme = ContexteMusiqueT5.Exploration;

        [Header("Transitions (secondes)")]
        [Tooltip("Combat ordinaire : le combat doit durer ce delai avant " +
                 "Clash Defiant (pas de musique pour un slime).")]
        public float delaiEntreeCombat = 2.5f;
        public float fonduEntreeCombat = 1.2f;
        [Tooltip("Sans coup pendant ce delai, retour au calme.")]
        public float delaiSortieCombat = 6f;
        public float fonduSortieCombat = 3f;
        [Tooltip("Boss : entree immediate, sortie plus lente apres mort.")]
        public float fonduEntreeBoss = 0.8f;
        public float delaiSortieBoss = 10f;
        public float fonduChangementZone = 2.5f;

        [Header("Ancres emetteurs reels (posees par la scene)")]
        public Transform[] ancresForge;   // amb_forge 2-24 m
        public Transform[] ancresFeu;     // amb_feu 1,5-16 m
        public Transform[] ancresEau;     // amb_riviere 4-36 m
        public Transform[] ancresMarche;  // amb_marche 3-28 m
        public Transform[] ancresVent;    // amb_vent 3-30 m
        public Transform[] ancresCaverne; // amb_caverne 3-30 m (mines/crypte/donjons)

        public ContexteMusiqueT5 Contexte { get; private set; }
            = ContexteMusiqueT5.Exploration;
        public bool EnCombat => Contexte == ContexteMusiqueT5.Combat ||
                                Contexte == ContexteMusiqueT5.Boss ||
                                Contexte == ContexteMusiqueT5.EndgameCombat;
        public event Action<ContexteMusiqueT5> ContexteChange;

        readonly List<string> _rapport = new List<string>();
        float _timerSansCoup;
        float _timerCombatNaissant;
        bool _combatNaissant;
        bool _bossActif;
        bool _endgame;

        /// <summary>Scène intérieure Art P2 : SystemeInterieurArt
        /// possède les émetteurs dedans ; ce directeur garde la
        /// musique calme corrigée (forge = silence, autres =
        /// auberge calme), même si la scène a été construite avec
        /// l'ancien contexte Ville (musée/mairie/maison/forge).</summary>
        public static bool SceneInterieure()
            => UnityEngine.SceneManagement.SceneManager
                   .GetActiveScene().name.StartsWith("Interieur");

        static ContexteMusiqueT5 CalmeInterieur()
            => UnityEngine.SceneManagement.SceneManager
                   .GetActiveScene().name.Contains("Forge")
                ? ContexteMusiqueT5.Silence
                : ContexteMusiqueT5.Auberge;

        void Start()
        {
            if (SceneInterieure())
            {
                contexteCalme = CalmeInterieur();
                AppliquerMusique(contexteCalme, fonduChangementZone);
                Debug.Log("[T5/Audio] Scène intérieure : contexte "
                    + contexteCalme + ", émetteurs laissés à "
                    + "SystemeInterieurArt (aucun doublon, aucun "
                    + "warning d'ancre générique dedans).");
                return;
            }
            AppliquerMusique(contexteCalme, fonduChangementZone);
            if (contexteCalme == ContexteMusiqueT5.Silence)
                AubeliaAudio.SetAmbienceBeds(0f, 0f, 0f);
            else
                AubeliaAudio.ClearAmbienceBeds();
            InstallerEmetteurs("emetteur/forge", ancresForge, 2f, 24f);
            InstallerEmetteurs("emetteur/feu", ancresFeu, 1.5f, 16f);
            InstallerEmetteurs("emetteur/riviere", ancresEau, 4f, 36f);
            InstallerEmetteurs("emetteur/marche", ancresMarche, 3f, 28f);
            InstallerEmetteurs("nappe/vent", ancresVent, 3f, 30f);
            // Ancres caverne (integration art) : posees par le builder
            // jeu complet (PoseSystemesT5) ; repli runtime si la scene
            // Mines/Crypte a ete construite avant la couture.
            if (ancresCaverne == null || ancresCaverne.Length == 0)
                ancresCaverne = AncresCaverneDepuisScene();
            if (ancresCaverne.Length > 0)
                InstallerEmetteurs("nappe/mines", ancresCaverne, 3f, 30f);
            foreach (var ligne in _rapport)
                Debug.LogWarning("[T5/Audio] " + ligne);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_combatNaissant && !EnCombat)
            {
                _timerCombatNaissant -= dt;
                if (_timerCombatNaissant <= 0f)
                {
                    _combatNaissant = false;
                    AppliquerMusique(_endgame
                        ? ContexteMusiqueT5.EndgameCombat
                        : ContexteMusiqueT5.Combat, fonduEntreeCombat);
                }
            }
            if (EnCombat)
            {
                _timerSansCoup -= dt;
                if (_timerSansCoup <= 0f) SortirCombat();
            }
        }

        // ------------------------------------------------- Transitions
        /// <summary>Changement de zone : calme de retour + fondu doux.
        /// Ne coupe jamais un boss en cours.</summary>
        public void DefinirZone(ContexteMusiqueT5 calme, bool endgame = false)
        {
            // Dedans, le calme intérieur prime : un niveau 50 ne
            // transforme pas la taverne en exploration/endgame.
            if (SceneInterieure())
            {
                contexteCalme = CalmeInterieur();
                _endgame = false;
                if (!_bossActif)
                {
                    _combatNaissant = false;
                    AppliquerMusique(contexteCalme,
                                     fonduChangementZone);
                }
                return;
            }
            contexteCalme = calme;
            _endgame = endgame;
            if (_bossActif) return;
            _combatNaissant = false;
            AppliquerMusique(endgame ? ContexteMusiqueT5.EndgameCalme
                                     : calme, fonduChangementZone);
        }

        /// <summary>A chaque coup donne/recu reel (combat).</summary>
        public void SignalerCoup(bool boss = false)
        {
            _timerSansCoup = boss || _bossActif
                ? delaiSortieBoss : delaiSortieCombat;
            if (boss && !_bossActif)
            {
                _bossActif = true;
                _combatNaissant = false;
                AppliquerMusique(ContexteMusiqueT5.Boss, fonduEntreeBoss);
                return;
            }
            if (!EnCombat && !_combatNaissant)
            {
                _combatNaissant = true;
                _timerCombatNaissant = delaiEntreeCombat;
            }
        }

        /// <summary>Mort du boss : impacts reels, sortie lente.</summary>
        public bool MortBoss(Vector3 position)
        {
            bool joue = Jouer("combat/impact-critique", position);
            joue |= Jouer("combat/mort-monstre", position);
            _bossActif = false;
            _timerSansCoup = Mathf.Min(_timerSansCoup, 3f);
            return joue;
        }

        public void SortirCombat()
        {
            _bossActif = false;
            _combatNaissant = false;
            AppliquerMusique(_endgame ? ContexteMusiqueT5.EndgameCalme
                                      : contexteCalme,
                             fonduSortieCombat);
        }

        void AppliquerMusique(ContexteMusiqueT5 contexte, float fondu)
        {
            Contexte = contexte;
            MusicState etat;
            switch (contexte)
            {
                case ContexteMusiqueT5.Ville: etat = MusicState.Ville; break;
                case ContexteMusiqueT5.Auberge: etat = MusicState.Auberge; break;
                case ContexteMusiqueT5.Combat:
                case ContexteMusiqueT5.Boss:
                case ContexteMusiqueT5.EndgameCombat:
                    etat = MusicState.Combat; break;
                case ContexteMusiqueT5.Silence:
                case ContexteMusiqueT5.Cinematique:
                    etat = MusicState.Aucune; break;
                default: etat = MusicState.Exploration; break;
            }
            AubeliaAudio.SetMusic(etat, fondu);
            ContexteChange?.Invoke(contexte);
        }

        // ------------------------------------------------- Evenements
        /// <summary>Evenement de la carte ; manquant = false, silence assume.</summary>
        public bool Jouer(string evenementId, Vector3 position,
            float multiplicateurVolume = 1f)
        {
            var ev = CarteEvenementsAudioAubelia.Trouver(evenementId);
            if (ev == null || ev.Clips.Length == 0 ||
                ev.Etat == EtatEvenementAudioAubelia.ManquantAEnregistrer)
                return false;
            string clip = ev.Clips[UnityEngine.Random.Range(0, ev.Clips.Length)];
            float volume = Mathf.Clamp01(ev.Volume * multiplicateurVolume);
            if (ev.Spatial3D) AubeliaAudio.PlayAt(clip, position, volume);
            else AubeliaAudio.Ui(clip, volume);
            return true;
        }

        /// <summary>
        /// Joue la disposition T5 d'un evenement audite : repli reel
        /// branche si honnete, false (silence assume) sinon. C'est le
        /// branchement final des replis, toutes zones.
        /// </summary>
        public bool JouerAudit(string idAudit, Vector3 position)
        {
            var entree = AuditEvenementsSilencieuxT5.De(idAudit);
            if (entree == null ||
                entree.Disposition != DispositionAudioT5.RepliReelBranche)
                return false;
            return Jouer(entree.EvenementRepli, position, entree.VolumeRepli);
        }

        // Hooks nommes (gameplay/combat/scene appellent ceux-ci).
        public bool BalayageArme(Vector3 lanceur, bool boss = false)
        { SignalerCoup(boss); return Jouer("combat/balayage", lanceur); }
        public bool ImpactCible(Vector3 cible, bool critique = false,
            bool boss = false)
        {
            SignalerCoup(boss);
            return Jouer(critique ? "combat/impact-critique"
                                  : "combat/impact", cible);
        }
        /// <summary>
        /// Sort reel par element (Art P1) : feu/glace/foudre/terre/
        /// eau/vent/nature/soin/lumiere/bouclier/rune/ultime/echo.
        /// Ombre et element inconnu = false, silence assume nomme
        /// (jamais un son deguise) ; impact reel centre cible a cote.
        /// </summary>
        public bool SortParElement(string element, Vector3 lanceur,
            bool boss = false)
        {
            SignalerCoup(boss);
            switch ((element ?? "").ToLowerInvariant())
            {
                case "feu": return Jouer("sort/feu", lanceur);
                case "glace": return Jouer("sort/glace", lanceur);
                case "foudre": return Jouer("sort/foudre", lanceur);
                case "terre": return Jouer("sort/terre", lanceur);
                case "eau": return Jouer("sort/eau", lanceur);
                case "vent": return Jouer("sort/vent", lanceur);
                case "nature": return Jouer("sort/nature", lanceur);
                case "soin": return Jouer("sort/soin", lanceur);
                case "lumiere": return Jouer("sort/lumiere", lanceur);
                case "bouclier": return Jouer("sort/bouclier", lanceur);
                case "rune": return Jouer("sort/rune", lanceur);
                case "ultime": return Jouer("sort/ultime", lanceur);
                case "echo": return Jouer("sort/echo", lanceur);
                default: return false; // ombre : silence assume
            }
        }
        /// <summary>Compat : parapluie elementaire reel (preferer
        /// SortParElement, dedie par matiere).</summary>
        public bool SortElementaire(Vector3 lanceur)
            => Jouer("sort/elementaire", lanceur);
        /// <summary>Arc reel decoche sur le lanceur (Art P1).</summary>
        public bool Arc(Vector3 lanceur, bool boss = false)
        { SignalerCoup(boss); return Jouer("combat/arc", lanceur); }
        public bool CoupEnclume(Vector3 forge)
            => Jouer("monde/forge-coup", forge);
        public bool PlaqueOuPiege(Vector3 position)
            => JouerAudit("donjon/pieges-mecanismes", position);
        public bool Pioche(Vector3 filon)
            => JouerAudit("mines/pioche-metal", filon);
        public bool Vapeur(Vector3 position)
            => JouerAudit("elementaire/vapeur-eau-lave", position);

        // Progression / endgame : replis reels nommes, fanfares absentes.
        public bool NiveauOuEveil()
            => JouerAudit("progression/niveau-evolution-eveil", Vector3.zero);
        public bool ContratAccepte()
        {
            bool joue = Jouer("ui/livre", Vector3.zero, 0.8f);
            joue |= JouerAudit("progression/quete-contrat", Vector3.zero);
            return joue;
        }
        public bool ContratTermine()
        {
            bool joue = JouerAudit("progression/quete-contrat", Vector3.zero);
            joue |= Jouer("monde/or", Vector3.zero);
            SortirCombat();
            return joue;
        }
        public bool Defaite(Vector3 joueur)
        {
            bool joue = Jouer("combat/degats-recus", joueur);
            joue |= Jouer("combat/mort-monstre", joueur, 0.7f);
            SortirCombat();
            return joue;
        }

        /// <summary>Ancres d'emetteurs amb_caverne reel depuis les
        /// ancrages Monde de la scene ouverte (integration art) :
        /// Mines = spawns d'etage + coeurs + boss-gates, Crypte =
        /// entree/coeur/braseros ; plafonne (12) et espace pour ne
        /// pas empiler les boucles. Vide hors caverne.</summary>
        public static Transform[] AncresCaverneDepuisScene()
        {
            string scene = UnityEngine.SceneManagement.SceneManager
                .GetActiveScene().name;
            bool mines = scene.IndexOf("Mines",
                StringComparison.OrdinalIgnoreCase) >= 0;
            bool crypte = scene.IndexOf("Crypte",
                StringComparison.OrdinalIgnoreCase) >= 0;
            if (!mines && !crypte) return new Transform[0];
            var candidates = new List<PointAncrageMonde>();
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
            {
                string n = a.Nom ?? "";
                bool retenue = mines
                    ? n.StartsWith("spawn_haut_e")
                      || n == "spawn_etage_1"
                      || n.StartsWith("poi_coeur_profondeurs")
                      || n.StartsWith("boss_e")
                    : n == "spawn_gate" || n == "poi_coeur_brume"
                      || n == "poi_braseros_seuil";
                if (retenue) candidates.Add(a);
            }
            candidates.Sort((x, y) => string.Compare(x.Nom, y.Nom,
                StringComparison.Ordinal));
            var choisies = new List<Transform>();
            int pas = Math.Max(1, candidates.Count / 12);
            for (int i = 0; i < candidates.Count
                 && choisies.Count < 12; i += pas)
                choisies.Add(candidates[i].transform);
            return choisies.ToArray();
        }

        List<AudioSource> InstallerEmetteurs(string evenementId,
            Transform[] ancres, float distanceMin, float distanceMax)
        {
            var sources = new List<AudioSource>();
            if (ancres == null || ancres.Length == 0)
            {
                _rapport.Add(evenementId + " : aucune ancre posee, " +
                             "emetteur absent (scene a brancher).");
                return sources;
            }
            var ev = CarteEvenementsAudioAubelia.Trouver(evenementId);
            if (ev == null || ev.Clips.Length == 0)
            {
                _rapport.Add(evenementId + " : aucun clip reel dans la carte.");
                return sources;
            }
            var clip = AubeliaAudio.Engine.Get(ev.Clips[0]);
            if (clip == null)
            {
                _rapport.Add(evenementId + " : clip introuvable " + ev.Clips[0]);
                return sources;
            }
            foreach (var ancre in ancres)
            {
                if (ancre == null) continue;
                // Anti-doublon inter-directeurs : même boucle déjà
                // posée à moins de 1 m (T1 ville, etc.).
                bool doublon = false;
                foreach (var s in FindObjectsByType<AudioSource>(
                             FindObjectsSortMode.None))
                    if (s.loop && s.clip == clip
                        && Vector3.Distance(s.transform.position,
                                            ancre.position) < 1f)
                        doublon = true;
                if (doublon) continue;
                var go = new GameObject("EmetteurT5_" +
                                        evenementId.Replace('/', '_'));
                go.transform.SetParent(ancre, false);
                var source = go.AddComponent<AudioSource>();
                source.clip = clip;
                source.loop = true;
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.minDistance = distanceMin;
                source.maxDistance = distanceMax;
                source.volume = ev.Volume;
                source.dopplerLevel = 0f;
                source.Play();
                sources.Add(source);
            }
            return sources;
        }

        public IReadOnlyList<string> RapportBranchement() => _rapport;
    }
}
