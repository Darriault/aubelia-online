// Aubelia Online — Port complet T3, lot Physique/Son (Mines).
// Directeur audio des Mines, sur la banque EXISTANTE de 62 clips reels
// (4 musiques Kevin MacLeod CC BY 4.0 credit obligatoire, 28 Freesound
// CC0, 30 Kenney CC0). Aucun nouveau clip, aucun synthetise : la nappe
// de mines/caverne est MANQUANTE dans la carte (nappe/mines) et reste
// silencieuse et nommee, jamais remplacee par forge/riviere detournees.
// Reels utilises honnetement : enclume cbt_enclume + amb_forge aux
// forges de mine, amb_feu aux nappes de lave/braises, impacts reels
// eboulis/wagonnet/filon (repli nomme pour la pioche), ui_porte repli
// grilles, musique combat boss Clash Defiant, silence musical en
// galerie (aucune piste mines reelle, pas de ville detournee).
using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.PortComplet.PhysiqueAudio.T1;
using Aubelia.PortComplet.PhysiqueAudio.T2;

namespace Aubelia.PortComplet.PhysiqueAudio.T3
{
    public class DirecteurAudioT3 : MonoBehaviour
    {
        [Header("Ancres emetteurs reels (posees par la scene)")]
        [Tooltip("Forges de mine (amb_forge, 2-24 m).")]
        public Transform[] ancresForge;
        [Tooltip("Nappes de lave / braises (amb_feu, 1,5-16 m).")]
        public Transform[] ancresLave;
        [Tooltip("Torches/braseros de galerie (amb_feu, 1,5-12 m).")]
        public Transform[] ancresTorches;

        [Header("Etage / boss")]
        public int etageDepart = 1;
        public float fonduCombatEntree = 1.2f;
        public float fonduCombatSortie = 3f;
        public float delaiSortieCombat = 6f;

        public int EtageActuel { get; private set; }
        public bool EnCombatBoss { get; private set; }
        public event Action<int> EtageChange;

        readonly List<string> _rapport = new List<string>();
        float _timerCombat;

        void Start()
        {
            EtageActuel = Mathf.Clamp(etageDepart,
                EtagesMinesT3.EtageMin, EtagesMinesT3.EtageMax);
            // Sous terre : pas de pluie, pas d'oiseaux, silence musical
            // assume hors boss (nappe/mines manquante, nommee).
            AubeliaAudio.SetRain(0f);
            AubeliaAudio.SetAmbienceBeds(0f, 0f, 0f);
            AubeliaAudio.SetMusic(MusicState.Aucune, 2.5f);
            InstallerEmetteurs("emetteur/forge", ancresForge, 2f, 24f);
            InstallerEmetteurs("emetteur/feu", ancresLave, 1.5f, 16f);
            InstallerEmetteurs("emetteur/feu", ancresTorches, 1.5f, 12f);
            foreach (var ligne in _rapport)
                Debug.LogWarning("[T3/Audio] " + ligne);
        }

        void Update()
        {
            if (!EnCombatBoss) return;
            _timerCombat -= Time.deltaTime;
            if (_timerCombat <= 0f) DefinirCombatBoss(false);
        }

        public void DefinirEtage(int etage)
        {
            etage = Mathf.Clamp(etage, EtagesMinesT3.EtageMin,
                EtagesMinesT3.EtageMax);
            if (etage == EtageActuel) return;
            EtageActuel = etage;
            EtageChange?.Invoke(etage);
            // Boss-gate : la musique combat ne part qu'au combat reel
            // (SignalerCombatBoss), pas a la simple entree d'arene.
        }

        /// <summary>Boss-gate : a chaque coup donne/recu (lot combat).</summary>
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
                combat ? MusicState.Combat : MusicState.Aucune,
                combat ? fonduCombatEntree : fonduCombatSortie);
        }

        void InstallerEmetteurs(string evenementId, Transform[] ancres,
            float distanceMin, float distanceMax)
        {
            if (ancres == null || ancres.Length == 0)
            {
                _rapport.Add(evenementId + " : aucune ancre posee, emetteur absent.");
                return;
            }
            var ev = CarteEvenementsAudioAubelia.Trouver(evenementId);
            if (ev == null || ev.Clips.Length == 0)
            {
                _rapport.Add(evenementId + " : aucun clip reel dans la carte.");
                return;
            }
            var clip = AubeliaAudio.Engine.Get(ev.Clips[0]);
            if (clip == null)
            {
                _rapport.Add(evenementId + " : clip introuvable " + ev.Clips[0]);
                return;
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
                var go = new GameObject("EmetteurT3_" +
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
            }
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

        // Hooks mines nommes (gameplay/combat appellent ceux-ci).
        /// <summary>Coup d'enclume REEL (cbt_enclume, ldezem CC0).</summary>
        public bool CoupEnclume(Vector3 forge) => Jouer("monde/forge-coup", forge);
        /// <summary>Pioche sur filon : impact roche reel en repli nomme ;
        /// le tintement metal de la pioche reste silencieux (nomme).</summary>
        public bool CoupPioche(Vector3 filon, bool cristal)
            => cristal ? false  // eclat cristal : aucun clip reel, silence
                       : Jouer("combat/impact-critique", filon, 0.55f);
        public bool EclatRamasse(Vector3 position) => Jouer("monde/ramassage", position);
        public bool ImpactEboulis(Vector3 position, float vitesse)
            => Jouer("combat/impact-critique", position,
                     Mathf.Clamp01(0.3f + vitesse / 14f));
        public bool ChocWagonnet(Vector3 position, float vitesse)
            => Jouer("physique/objet-impact", position,
                     Mathf.Clamp01(0.3f + vitesse / 8f));
        /// <summary>Grille boss-gate/ascenseur : repli ui_porte reel ;
        /// le grincement metal lourd reste silencieux (nomme).</summary>
        public bool Grille(Vector3 position) => Jouer("monde/porte-batiment", position, 0.8f);
        public bool GrilleRefus() => Jouer("porte/refus", Vector3.zero);
        public bool Levier() => Jouer("ui/clic", Vector3.zero, 0.7f);
        public bool BalayageArme(Vector3 lanceur)
        { SignalerCombatBoss(); return Jouer("combat/balayage", lanceur); }
        public bool ImpactCible(Vector3 cible, bool critique = false)
        {
            SignalerCombatBoss();
            return Jouer(critique ? "combat/impact-critique" : "combat/impact", cible);
        }
        public bool MortBoss(Vector3 boss)
        {
            bool joue = Jouer("combat/impact-critique", boss);
            joue |= Jouer("combat/mort-monstre", boss);
            DefinirCombatBoss(false);
            return joue;
        }
        /// <summary>Nappe de mines : toujours silencieuse (carte manquante).</summary>
        public bool NappeMines() => Jouer("nappe/mines", Vector3.zero);

        /// <summary>Silencieux nommes T3 : a enregistrer/licencier
        /// CC0/CC BY, jamais synthetiser ni detourner un clip voisin.</summary>
        public static List<string> SilencieuxT3()
        {
            var liste = DirecteurAudioT2.SilencieuxT2();
            liste.AddRange(new[]
            {
                "mines/nappe-caverne-gouttes-echo — nappe/mines manquante " +
                    "dans la carte (Godot procedural, aucun equivalent reel)",
                "mines/pioche-metal — tintement pioche sur minerai absent " +
                    "(impact roche reel en repli nomme seulement)",
                "mines/cristal-eclat — aucun son de cristal reel",
                "mines/wagonnet-roulement-rails — aucun roulement metal reel",
                "mines/ascenseur-chaine-poulie — aucune chaine reelle",
                "mines/grille-lourde-grincement — repli ui_porte seulement",
                "mines/eboulis-gresillement — aucun gravier qui tombe reel " +
                    "(impacts lourds reels a la chute seulement)",
                "mines/lave-bulles — amb_feu reel en emetteur, bulles absentes",
                "mines/glace-craquement — physique/gel manquant",
                "mines/pas-metal-rails — repli pas pierre nomme",
                "musique/mines — aucune piste mines reelle (silence galerie, " +
                    "Clash Defiant boss seulement)",
                "boss/cris-mines — aucun cri de boss reel (impacts/mort seulement)",
            });
            return liste;
        }

        public static List<string> ReplisT3() => DirecteurAudioT1.EvenementsEnRepli();
        public IReadOnlyList<string> RapportBranchement() => _rapport;
    }
}
