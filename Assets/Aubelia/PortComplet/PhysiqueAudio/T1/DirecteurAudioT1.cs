// Aubelia Online — Port complet T1, lot Physique/Elements/Son.
// Directeur audio T1 ville/Abords : branche les evenements reels de la carte
// (62 clips, licences verifiees) sur la boucle ville -> Abords.
// - Musique : ville / auberge / exploration (Abords) / combat, fondus
//   croises du moteur existant, combat prioritaire avec retour doux.
// - Emetteurs 3D reels : forge, marche, feu, riviere (mono, rolloff log).
//   La fontaine garde SA boucle (FontaineEau + FontaineT1) : jamais de
//   double boucle, donc pas d'InstallEmitters ici.
// - Evenements : Jouer(id) passe par la carte ; un evenement Manquant
//   retourne false et reste SILENCIEUX (jamais synthetise, jamais un son
//   d'epee deguise en sort). Liste des silencieux : EvenementsSilencieux().
// - Credits : CreditsTexte() genere les credits CC BY obligatoires (4
//   musiques Kevin MacLeod) + resume CC0, depuis le registre verifie.
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using Aubelia.Audio;

namespace Aubelia.PortComplet.PhysiqueAudio.T1
{
    public enum ZoneT1 { Ville, Auberge, ForgeInterieur, Abords }

    public class DirecteurAudioT1 : MonoBehaviour
    {
        [Header("Ancrages emetteurs reels (poses par la scene)")]
        public Transform ancreForge;
        public Transform ancreMarche;
        public Transform ancreFeu;       // brasero / atre
        public Transform ancreRiviere;
        [Tooltip("Fontaine : informatif seulement, boucle geree par FontaineEau.")]
        public Transform ancreFontaine;

        [Header("Musique / transitions")]
        public ZoneT1 zoneDepart = ZoneT1.Ville;
        public float fonduZone = 2.5f;
        public float fonduCombatEntree = 1.2f;
        public float fonduCombatSortie = 3f;
        [Tooltip("Secondes sans combat avant retour a la musique de zone.")]
        public float delaiSortieCombat = 6f;

        public ZoneT1 ZoneActuelle { get; private set; }
        public bool EnCombat { get; private set; }
        public event Action<ZoneT1> ZoneChangee;
        public event Action<bool> CombatChange;

        float _timerCombat;
        readonly List<string> _rapport = new List<string>();

        /// <summary>Scène intérieure Art P2 : SystemeInterieurArt
        /// possède musique + émetteurs dedans (2026-12-16), ce
        /// directeur ne pose rien en double ; ses one-shots Jouer()
        /// restent actifs.</summary>
        public static bool SceneInterieure()
            => UnityEngine.SceneManagement.SceneManager
                   .GetActiveScene().name.StartsWith("Interieur");

        void Start()
        {
            ZoneActuelle = zoneDepart;
            if (SceneInterieure())
            {
                Debug.Log("[T1/Audio] Scène intérieure : musique/"
                    + "émetteurs laissés à SystemeInterieurArt "
                    + "(aucun doublon T1).");
                return;
            }
            // Ville/Abords exterieurs : nappes de zone (annule un
            // profil crypte/mines de la scene precedente).
            AubeliaAudio.ClearAmbienceBeds();
            AppliquerMusiqueZone(fonduZone);
            InstallerEmetteur("emetteur/forge", ancreForge, 3f, 30f);
            InstallerEmetteur("emetteur/marche", ancreMarche, 5f, 32f);
            InstallerEmetteur("emetteur/feu", ancreFeu, 1.5f, 16f);
            InstallerEmetteur("emetteur/riviere", ancreRiviere, 4f, 36f);
            if (ancreFontaine == null)
                _rapport.Add("ancreFontaine non assignee (boucle FontaineEau quand meme).");
            foreach (var ligne in _rapport)
                Debug.LogWarning("[T1/Audio] " + ligne);
        }

        void Update()
        {
            if (!EnCombat) return;
            _timerCombat -= Time.deltaTime;
            if (_timerCombat <= 0f) DefinirCombat(false);
        }

        // ---------------------------------------------------------- Zones
        /// <summary>Appele par portails/declencheurs (lot Monde) ou l'interieur.</summary>
        public void DefinirZone(ZoneT1 zone)
        {
            if (zone == ZoneActuelle) return;
            ZoneActuelle = zone;
            ZoneChangee?.Invoke(zone);
            if (!EnCombat && !SceneInterieure())
                AppliquerMusiqueZone(fonduZone);
        }

        void AppliquerMusiqueZone(float fondu)
        {
            MusicState etat;
            switch (ZoneActuelle)
            {
                case ZoneT1.Auberge: etat = MusicState.Auberge; break;
                case ZoneT1.Abords: etat = MusicState.Exploration; break;
                // Forge intérieure : pas de musique par-dessus le
                // vrai forgeron en boucle (amb_forge).
                case ZoneT1.ForgeInterieur: etat = MusicState.Aucune; break;
                default: etat = MusicState.Ville; break;
            }
            AubeliaAudio.SetMusic(etat, fondu);
        }

        /// <summary>A appeler a chaque coup donne/recu (lot combat) : refresh.</summary>
        public void SignalerCombat()
        {
            _timerCombat = delaiSortieCombat;
            if (!EnCombat) DefinirCombat(true);
        }

        public void DefinirCombat(bool combat)
        {
            if (combat == EnCombat) { if (combat) _timerCombat = delaiSortieCombat; return; }
            EnCombat = combat;
            CombatChange?.Invoke(combat);
            if (SceneInterieure()) return; // pièce paisible, pas de bascule
            if (combat) AubeliaAudio.SetMusic(MusicState.Combat, fonduCombatEntree);
            else AppliquerMusiqueZone(fonduCombatSortie);
        }

        // ------------------------------------------------------- Emetteurs
        void InstallerEmetteur(string evenementId, Transform ancre,
            float distanceMin, float distanceMax)
        {
            if (ancre == null)
            {
                _rapport.Add(evenementId + " : ancre non assignee, emetteur absent.");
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
            // Anti-doublon inter-directeurs (T1/T5 ville) : même
            // boucle déjà posée à moins de 1 m = on ne réempile pas.
            foreach (var s in FindObjectsByType<AudioSource>(
                         FindObjectsSortMode.None))
                if (s.loop && s.clip == clip
                    && Vector3.Distance(s.transform.position,
                                        ancre.position) < 1f)
                {
                    _rapport.Add(evenementId
                        + " : boucle déjà présente à l'ancre, "
                        + "doublon évité.");
                    return;
                }
            var go = new GameObject("EmetteurT1_" + evenementId.Replace('/', '_'));
            go.transform.SetParent(ancre, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 1f;   // mono 3D reel
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = distanceMin;
            source.maxDistance = distanceMax;
            source.volume = ev.Volume;
            source.dopplerLevel = 0f;
            source.Play();
        }

        public void DefinirHeure(float heure) => AubeliaAudio.SetHourOfDay(heure);
        public void DefinirPluie(float quantite01) => AubeliaAudio.SetRain(quantite01);

        // ------------------------------------------------------ Evenements
        /// <summary>
        /// Joue un evenement de la carte a une position. Retourne false si
        /// l'evenement est manquant/silencieux (aucun son invente).
        /// </summary>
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

        // Hooks nommes T1 (combat/interface/monde appellent ceux-ci).
        public bool BalayageArme(Vector3 lanceur)
        { SignalerCombat(); return Jouer("combat/balayage", lanceur); }
        public bool ImpactCible(Vector3 cible, bool critique = false)
        {
            SignalerCombat();
            return Jouer(critique ? "combat/impact-critique" : "combat/impact", cible);
        }
        public bool DegatsRecus(Vector3 personnage)
        { SignalerCombat(); return Jouer("combat/degats-recus", personnage); }
        public bool MortMonstre(Vector3 monstre) => Jouer("combat/mort-monstre", monstre);
        public bool CoupForge(Vector3 forge) => Jouer("monde/forge-coup", forge);
        public bool PorteBatiment(Vector3 porte) => Jouer("monde/porte-batiment", porte);
        public bool Ramassage(Vector3 position) => Jouer("monde/ramassage", position);
        public bool Or() => Jouer("monde/or", Vector3.zero);
        public bool Quete() => Jouer("monde/quete", Vector3.zero);
        public bool Niveau() => Jouer("monde/niveau", Vector3.zero);
        public bool InterfaceClic() => Jouer("ui/clic", Vector3.zero);
        public bool InterfaceFenetre() => Jouer("ui/fenetre", Vector3.zero);
        public bool InterfaceLivre() => Jouer("ui/livre", Vector3.zero);
        /// <summary>Sort elementaire : SILENCIEUX en T1 (aucun clip reel). false.</summary>
        public bool SortElementaire(Vector3 position) => Jouer("sort/elementaire", position);

        // ------------------------------------------------- Silencieux/credits
        /// <summary>Evenements encore silencieux (a enregistrer/licencier, jamais synthetiser).</summary>
        public static List<string> EvenementsSilencieux()
        {
            var liste = new List<string>();
            foreach (var ev in CarteEvenementsAudioAubelia.Evenements)
                if (ev.Etat == EtatEvenementAudioAubelia.ManquantAEnregistrer)
                    liste.Add(ev.Id + " — " + ev.Note);
            return liste;
        }

        /// <summary>Evenements en repli reel assume (a remplacer par du dedie).</summary>
        public static List<string> EvenementsEnRepli()
        {
            var liste = new List<string>();
            foreach (var ev in CarteEvenementsAudioAubelia.Evenements)
                if (ev.Etat == EtatEvenementAudioAubelia.RepliReel)
                    liste.Add(ev.Id + " -> " + string.Join(", ", ev.Clips));
            return liste;
        }

        /// <summary>Credits a afficher dans le jeu (CC BY obligatoire + CC0).</summary>
        public static string CreditsTexte()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Musique (CC BY 4.0, credit obligatoire) :");
            foreach (var clip in CarteEvenementsAudioAubelia.RegistreClips)
                if (clip.CreditObligatoire)
                    sb.AppendLine("- " + CarteEvenementsAudioAubelia.CreditMusique(clip.Nom));
            sb.AppendLine();
            sb.AppendLine("Ambiances, pas, combat, interface : enregistrements reels CC0 " +
                          "(Freesound + Kenney), detail dans Audio/CREDITS-AUDIO.md.");
            sb.AppendLine("Aucun son genere par code.");
            return sb.ToString();
        }

        public IReadOnlyList<string> RapportBranchement() => _rapport;
    }
}
