// Aubelia Online — Port complet T4, lot Physique/Elements/Son.
// Directeur audio des cartes elementaires 6+12, sur la banque
// EXISTANTE de 62 clips reels (4 musiques Kevin MacLeod CC BY 4.0
// credit obligatoire, 28 Freesound CC0, 30 Kenney CC0). Aucun
// nouveau clip, aucun synthetise. Par environnement, honnetement :
// - Villages/camps : musique ville (Village Consort) au village,
//   exploration (Pippin) sur la carte, marche/forge/feu en
//   emetteurs 3D reels poses par la scene.
// - Glace : vent reel en nappe, riviere/lac en emetteurs ; le
//   craquement de glace reste SILENCIEUX nomme (physique/gel
//   manquant), jamais un impact deguise.
// - Lave/braise : emetteurs amb_feu reels ; bulles de lave
//   silencieuses nommees.
// - Brume : nappe vent tres basse en repli nomme (comme crypte T2),
//   grillons la nuit ; aucun son de brume reel invente.
// - Terre/cime : vent dont le volume suit les rafales physiques
//   reelles (EnvironnementsElementairesT4.VentCourantMax).
// - Coeur/lumiere : exploration + oiseaux le jour ; aucune piste
//   sanctuaire reelle, silence musical assume au puzzle final.
// - Boss de zone : Clash Defiant au combat reel seulement.
using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.PortComplet.PhysiqueAudio.T1;
using Aubelia.PortComplet.PhysiqueAudio.T3;

namespace Aubelia.PortComplet.PhysiqueAudio.T4
{
    public class DirecteurAudioT4 : MonoBehaviour
    {
        [Header("Carte chargee")]
        public string carteId = "elem_hiver";
        [Tooltip("Dans le village/camp (musique ville) ou sur la carte.")]
        public bool auVillage;

        [Header("Ancres emetteurs reels (posees par la scene)")]
        [Tooltip("Forges de village, accordages (amb_forge, 2-24 m).")]
        public Transform[] ancresForge;
        [Tooltip("Braseros, nappes de lave, ronces (amb_feu, 1,5-16 m).")]
        public Transform[] ancresFeu;
        [Tooltip("Lac, riviere, tourbieres (amb_riviere, 4-36 m).")]
        public Transform[] ancresEau;
        [Tooltip("Place du village/camp (amb_marche, 3-28 m).")]
        public Transform[] ancresMarche;
        [Tooltip("Couloirs de vent cime/crevasse (amb_vent, 3-30 m) : " +
                 "volume = rafales physiques reelles.")]
        public Transform[] ancresVent;

        [Header("Boss de zone")]
        public float fonduCombatEntree = 1.2f;
        public float fonduCombatSortie = 3f;
        public float delaiSortieCombat = 6f;

        [Tooltip("Environnement physique de la carte (vent reel -> audio).")]
        public EnvironnementsElementairesT4 environnement;

        public CarteT4 Carte => CartesElementairesT4.De(carteId);
        public bool EnCombatBoss { get; private set; }
        public event Action<string> CarteChange;

        readonly List<string> _rapport = new List<string>();
        readonly List<AudioSource> _emetteursVent = new List<AudioSource>();
        float _timerCombat;

        void Start()
        {
            AppliquerCarte();
            InstallerEmetteurs("emetteur/forge", ancresForge, 2f, 24f);
            InstallerEmetteurs("emetteur/feu", ancresFeu, 1.5f, 16f);
            InstallerEmetteurs("emetteur/riviere", ancresEau, 4f, 36f);
            InstallerEmetteurs("emetteur/marche", ancresMarche, 3f, 28f);
            _emetteursVent.AddRange(InstallerEmetteurs("nappe/vent",
                ancresVent, 3f, 30f));
            foreach (var ligne in _rapport)
                Debug.LogWarning("[T4/Audio] " + ligne);
        }

        void Update()
        {
            if (EnCombatBoss)
            {
                _timerCombat -= Time.deltaTime;
                if (_timerCombat <= 0f) DefinirCombatBoss(false);
            }
            // Le vent entendu = le vent physique reel de la carte.
            if (environnement != null && _emetteursVent.Count > 0)
            {
                float facteur = Mathf.Clamp01(0.35f +
                    environnement.VentCourantMax / 6f);
                foreach (var src in _emetteursVent)
                    if (src != null) src.volume = 0.5f * facteur;
            }
        }

        public void DefinirCarte(string id, bool village)
        {
            carteId = id;
            auVillage = village;
            AppliquerCarte();
            CarteChange?.Invoke(id);
        }

        void AppliquerCarte()
        {
            var carte = Carte;
            if (carte == null)
            {
                _rapport.Add("carteId inconnu : " + carteId);
                return;
            }
            // Pluie coupee en cartes feu/glace (elle eteindrait tout /
            // gelerait) ; meteo reelle branchee par le lot Monde sinon.
            if (carte.Environnement == EnvironnementT4.Lave ||
                carte.Environnement == EnvironnementT4.Glace)
                AubeliaAudio.SetRain(0f);
            // Cartes exterieures : nappes de zone (annule un profil
            // crypte/mines laisse par la scene precedente, le moteur
            // audio survivant aux changements de scene).
            AubeliaAudio.ClearAmbienceBeds();
            AubeliaAudio.SetMusic(
                auVillage ? MusicState.Ville : MusicState.Exploration, 2.5f);
        }

        /// <summary>Boss de zone : a chaque coup donne/recu (combat).</summary>
        public void SignalerCombatBoss()
        {
            _timerCombat = delaiSortieCombat;
            if (!EnCombatBoss) DefinirCombatBoss(true);
        }

        public void DefinirCombatBoss(bool combat)
        {
            if (combat == EnCombatBoss)
            {
                if (combat) _timerCombat = delaiSortieCombat;
                return;
            }
            EnCombatBoss = combat;
            AubeliaAudio.SetMusic(
                combat ? MusicState.Combat
                       : auVillage ? MusicState.Ville
                                   : MusicState.Exploration,
                combat ? fonduCombatEntree : fonduCombatSortie);
        }

        List<AudioSource> InstallerEmetteurs(string evenementId, Transform[] ancres,
            float distanceMin, float distanceMax)
        {
            var sources = new List<AudioSource>();
            if (ancres == null || ancres.Length == 0)
            {
                _rapport.Add(evenementId + " : aucune ancre posee, " +
                    "emetteur absent (carte " + carteId + ").");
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
                // Anti-doublon inter-directeurs (T5 pose par-dessus
                // T1-T4, ordre de Start libre) : meme boucle deja
                // posee a moins de 1 m = on ne reempile pas.
                bool doublon = false;
                foreach (var s in FindObjectsByType<AudioSource>(
                             FindObjectsSortMode.None))
                    if (s.loop && s.clip == clip
                        && Vector3.Distance(s.transform.position,
                                            ancre.position) < 1f)
                        doublon = true;
                if (doublon) continue;
                var go = new GameObject("EmetteurT4_" +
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

        // Hooks T4 nommes (gameplay/combat/scene appellent ceux-ci).
        /// <summary>Coup d'enclume REEL aux forges de village.</summary>
        public bool CoupEnclume(Vector3 forge) => Jouer("monde/forge-coup", forge);
        /// <summary>Gate d'accordage : ouverture reelle de la carte,
        /// refus reel ; le son elementaire dedie reste silencieux.</summary>
        public bool GateRefus() => Jouer("porte/refus", Vector3.zero);
        public bool ImpactEboulis(Vector3 position, float vitesse)
            => Jouer("combat/impact-critique", position,
                     Mathf.Clamp01(0.3f + vitesse / 14f));
        public bool ChocObjetVillage(Vector3 position, float vitesse)
            => Jouer("physique/objet-impact", position,
                     Mathf.Clamp01(0.3f + vitesse / 8f));
        public bool ObjetDansEau(Vector3 position)
            => Jouer("physique/objet-eau", position);
        public bool PlaquePression(Vector3 position)
            => Jouer("combat/impact-critique", position, 0.35f);
        /// <summary>Glace qui craque / gele : toujours silencieux
        /// (physique/gel manquant dans la carte, nomme).</summary>
        public bool CraquementGlace(Vector3 position)
            => Jouer("physique/gel", position);
        /// <summary>Brulure : toujours silencieux (physique/brulure
        /// manquant ; amb_feu en emetteur seulement).</summary>
        public bool Brulure(Vector3 position)
            => Jouer("physique/brulure", position);
        public bool BalayageArme(Vector3 lanceur)
        { SignalerCombatBoss(); return Jouer("combat/balayage", lanceur); }
        public bool ImpactCible(Vector3 cible, bool critique = false)
        {
            SignalerCombatBoss();
            return Jouer(critique ? "combat/impact-critique"
                                  : "combat/impact", cible);
        }
        public bool MortBoss(Vector3 boss)
        {
            bool joue = Jouer("combat/impact-critique", boss);
            joue |= Jouer("combat/mort-monstre", boss);
            DefinirCombatBoss(false);
            return joue;
        }

        /// <summary>Silencieux nommes T4 : a enregistrer/licencier
        /// CC0/CC BY, jamais synthetiser ni detourner un clip voisin.</summary>
        public static List<string> SilencieuxT4()
        {
            var liste = DirecteurAudioT3.SilencieuxT3();
            liste.AddRange(new[]
            {
                "elementaire/glace-craquement-gel — physique/gel manquant " +
                    "(lac gele, pont de gate, bloc de glace silencieux)",
                "elementaire/lave-bulles — amb_feu reel en emetteur, " +
                    "bulles de lave absentes",
                "elementaire/brume-nappe — repli nappe vent tres bas " +
                    "nomme, aucune brume reelle enregistree",
                "elementaire/ronces-crepitement — amb_feu reel seulement, " +
                    "pas de crepitement de ronces dedie",
                "elementaire/vapeur-eau-lave — aucun sifflement de vapeur reel",
                "elementaire/vent-cime-sifflement — nappe vent reelle, " +
                    "sifflement de crete absent",
                "elementaire/pierre-runique-cristal — aucun son de cristal reel",
                "elementaire/plaque-pression-mecanisme — impact roche " +
                    "reel en repli nomme seulement",
                "elementaire/seau-tonneau-eau — eclaboussure objet-eau " +
                    "reelle, tintement metal absent",
                "musique/cartes-elementaires — aucune piste par biome " +
                    "reelle (exploration/ville reelles, boss Clash Defiant)",
                "musique/sanctuaire-coeur — silence assume au puzzle final",
                "boss/cris-elementaires — aucun cri de boss reel " +
                    "(impacts/mort seulement)",
                "pas/glace-neige-boue-dedies — replis gravier/terre nommes",
            });
            return liste;
        }

        public static List<string> ReplisT4() =>
            DirecteurAudioT1.EvenementsEnRepli();
        public IReadOnlyList<string> RapportBranchement() => _rapport;
    }
}
