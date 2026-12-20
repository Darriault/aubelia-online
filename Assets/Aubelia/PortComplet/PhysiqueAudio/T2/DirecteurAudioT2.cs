// Aubelia Online — Port complet T2, lot Physique/Elements/Son.
// Directeur audio foret / falaises / crypte / boss / meteo, sur la banque
// EXISTANTE de 62 clips reels (verifiee disque = registre : 4 musiques
// Kevin MacLeod CC BY 4.0 credit obligatoire, 28 Freesound CC0, 30 Kenney
// CC0 ; Audio/CREDITS-AUDIO.md). Aucun nouveau clip, aucun synthetise :
// ce qui n'a pas d'enregistrement reel honnete reste SILENCIEUX et nomme
// (SilencieuxT2), jamais remplace par un son d'epee deguise.
// - Foret : exploration Pippin, oiseaux jour / grillons nuit (heure),
//   riviere en emetteurs 3D le long du cours d'eau, vent de sous-bois.
// - Falaises : vent fort en nappe + emetteurs de couloir dont le volume
//   suit les rafales reelles (FalaisesT2.VentCourantMax), oiseaux rares.
// - Crypte : musique coupee (silence + gouttes manquantes nommees),
//   nappe repli amb_vent tres bas, torches/braises amb_feu 3D courtes.
// - Boss de zone : Clash Defiant prioritaire, retour exploration apres
//   6 s sans coup (meme regle T1), impacts lourds sur la cible.
// - Meteo : pluie reelle amb_pluie (SetRain), vent selon zone.
// Emetteurs : mono 3D, rolloff logarithmique, ancres posees par la scene.
using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.PortComplet.PhysiqueAudio.T1;

namespace Aubelia.PortComplet.PhysiqueAudio.T2
{
    public enum ZoneT2 { Foret, Falaises, Crypte }

    public class DirecteurAudioT2 : MonoBehaviour
    {
        [Header("Ancres emetteurs reels (posees par la scene)")]
        [Tooltip("Points le long de la riviere (amb_riviere, 4-36 m).")]
        public Transform[] ancresRiviere;
        [Tooltip("Braises/torches crypte et clairiere (amb_feu, 1,5-14 m).")]
        public Transform[] ancresFeu;
        [Tooltip("Couloirs de vent falaises (amb_vent 3D, volume = rafales).")]
        public Transform[] ancresVentFalaises;

        [Header("Branchements physique T2 (optionnels, volume vivant)")]
        public FalaisesT2 falaises;

        [Header("Musique / transitions")]
        public ZoneT2 zoneDepart = ZoneT2.Foret;
        public float fonduZone = 2.5f;
        public float fonduCombatEntree = 1.2f;
        public float fonduCombatSortie = 3f;
        public float delaiSortieCombat = 6f;

        public ZoneT2 ZoneActuelle { get; private set; }
        public bool EnCombatBoss { get; private set; }
        public event Action<ZoneT2> ZoneChangee;

        readonly List<AudioSource> _emetteursVent = new List<AudioSource>();
        readonly List<string> _rapport = new List<string>();
        AudioSource _nappeCrypte;
        float _timerCombat, _heure = 12f, _pluie;

        void Start()
        {
            ZoneActuelle = zoneDepart;
            AppliquerNappesZone();
            AppliquerMusiqueZone(fonduZone);
            InstallerEmetteurs("emetteur/riviere", ancresRiviere, 4f, 36f, null);
            InstallerEmetteurs("emetteur/feu", ancresFeu, 1.5f, 14f, null);
            InstallerEmetteurs("nappe/vent", ancresVentFalaises, 3f, 30f,
                _emetteursVent);
            // Nappe crypte : repli reel amb_vent tres bas (carte
            // nappe/crypte-brume), seulement audible en crypte.
            var clipVent = AubeliaAudio.Engine.Get("amb_vent");
            if (clipVent != null)
            {
                _nappeCrypte = gameObject.AddComponent<AudioSource>();
                _nappeCrypte.clip = clipVent;
                _nappeCrypte.loop = true;
                _nappeCrypte.playOnAwake = false;
                _nappeCrypte.spatialBlend = 0f;
                _nappeCrypte.volume = 0f;
                _nappeCrypte.dopplerLevel = 0f;
                _nappeCrypte.Play();
            }
            foreach (var ligne in _rapport)
                Debug.LogWarning("[T2/Audio] " + ligne);
        }

        void Update()
        {
            if (EnCombatBoss)
            {
                _timerCombat -= Time.deltaTime;
                if (_timerCombat <= 0f) DefinirCombatBoss(false);
            }
            // Volume des couloirs = rafale reelle (0,45..1 de la base).
            if (falaises != null && _emetteursVent.Count > 0)
            {
                float facteur = Mathf.Clamp01(0.35f +
                    falaises.VentCourantMax / 6f);
                foreach (var src in _emetteursVent)
                    if (src != null) src.volume = 0.5f * facteur;
            }
            if (_nappeCrypte != null)
            {
                float cible = ZoneActuelle == ZoneT2.Crypte ? 0.16f : 0f;
                _nappeCrypte.volume = Mathf.MoveTowards(
                    _nappeCrypte.volume, cible, Time.deltaTime * 0.08f);
            }
        }

        // ---------------------------------------------------------- Zones
        public void DefinirZone(ZoneT2 zone)
        {
            if (zone == ZoneActuelle) return;
            ZoneActuelle = zone;
            ZoneChangee?.Invoke(zone);
            AppliquerNappesZone();
            if (!EnCombatBoss) AppliquerMusiqueZone(fonduZone);
        }

        // Crypte = sous terre : nappes exterieures (oiseaux,
        // grillons, vent, pluie) coupees ; la nappe crypte et les
        // emetteurs feu/caverne portent l'ambiance. Avant, seuls
        // musique et pluie (si DefinirPluie rappele) se coupaient.
        void AppliquerNappesZone()
        {
            if (ZoneActuelle == ZoneT2.Crypte)
            {
                AubeliaAudio.SetAmbienceBeds(0f, 0f, 0f);
                AubeliaAudio.SetRain(0f);
            }
            else
            {
                AubeliaAudio.ClearAmbienceBeds();
                AubeliaAudio.SetRain(_pluie);
            }
        }

        void AppliquerMusiqueZone(float fondu)
        {
            // Foret/falaises : exploration reelle existante. Crypte :
            // silence musical assume (aucune piste crypte reelle dans les
            // 62) — nappes et emetteurs portent l'ambiance, pas une
            // musique de ville detournee.
            AubeliaAudio.SetMusic(
                ZoneActuelle == ZoneT2.Crypte ? MusicState.Aucune
                                              : MusicState.Exploration,
                fondu);
        }

        /// <summary>Boss de zone : a chaque coup donne/recu (lot combat).</summary>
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
            if (combat) AubeliaAudio.SetMusic(MusicState.Combat, fonduCombatEntree);
            else AppliquerMusiqueZone(fonduCombatSortie);
        }

        // --------------------------------------------------------- Meteo
        /// <summary>Heure du jour : oiseaux le jour, grillons la nuit (reels).</summary>
        public void DefinirHeure(float heure)
        {
            _heure = heure;
            AubeliaAudio.SetHourOfDay(heure);
        }

        /// <summary>Pluie reelle amb_pluie ; en crypte, pluie coupee (sous terre).</summary>
        public void DefinirPluie(float quantite01)
        {
            _pluie = Mathf.Clamp01(quantite01);
            AubeliaAudio.SetRain(ZoneActuelle == ZoneT2.Crypte ? 0f : _pluie);
        }

        // ------------------------------------------------------ Emetteurs
        void InstallerEmetteurs(string evenementId, Transform[] ancres,
            float distanceMin, float distanceMax, List<AudioSource> suivi)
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
                var go = new GameObject("EmetteurT2_" +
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
                suivi?.Add(source);
            }
        }

        // ------------------------------------------------------ Evenements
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

        // Hooks T2 nommes (combat/monde/elements appellent ceux-ci).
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
        public bool EntreeEau(Vector3 position) => Jouer("physique/entree-eau", position);
        public bool SortieEau(Vector3 position) => Jouer("physique/sortie-eau", position);
        public bool Atterrissage(Vector3 position, float vitesseImpact)
            => Jouer("physique/atterrissage", position,
                     Mathf.Clamp01(vitesseImpact / 14f));
        public bool ImpactObjet(Vector3 position, float impulsion)
            => Jouer("physique/objet-impact", position,
                     Mathf.Clamp01(0.3f + impulsion / 20f));
        public bool ObjetDansEau(Vector3 position) => Jouer("physique/objet-eau", position);

        /// <summary>
        /// Ouverture de gate selon le type, duree = 6 etapes x 0,34 s :
        /// ronces = boucle reelle amb_feu en emetteur temporaire spatial
        /// (fondu de sortie, jamais la boucle longue en one-shot), rocher
        /// = impact lourd reel a la pose, brume = amb_vent repli temporaire,
        /// glace = SILENCIEUX (gel sans clip reel) — false, assume et nomme.
        /// </summary>
        public bool PorteOuverture(TypePorteElementaire type, Vector3 position)
        {
            float duree = GatesElementairesT2.Etapes *
                          GatesElementairesT2.DureeParEtape;
            switch (type)
            {
                case TypePorteElementaire.Ronces:
                    return JouerBoucleTemporaire("amb_feu", position, 0.65f, duree);
                case TypePorteElementaire.Rocher:
                    return Jouer("combat/impact-critique", position, 0.8f);
                case TypePorteElementaire.Brume:
                    return JouerBoucleTemporaire("amb_vent", position, 0.3f, duree);
                default: // Glace : physique/gel manquant, silence honnete
                    return Jouer("physique/gel", position);
            }
        }

        bool JouerBoucleTemporaire(string clipNom, Vector3 position,
            float volume, float duree)
        {
            var clip = AubeliaAudio.Engine.Get(clipNom);
            if (clip == null) return false;
            var go = new GameObject("GateT2_" + clipNom);
            go.transform.position = position;
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 2f;
            source.maxDistance = 20f;
            source.volume = volume;
            source.dopplerLevel = 0f;
            source.Play();
            StartCoroutine(FondreEtDetruire(source, volume, duree));
            return true;
        }

        System.Collections.IEnumerator FondreEtDetruire(AudioSource source,
            float volumeDepart, float duree)
        {
            float fondu = 0.5f;
            yield return new WaitForSeconds(Mathf.Max(0f, duree - fondu));
            float t = 0f;
            while (t < fondu && source != null)
            {
                t += Time.deltaTime;
                source.volume = volumeDepart * Mathf.Clamp01(1f - t / fondu);
                yield return null;
            }
            if (source != null) Destroy(source.gameObject);
        }

        public bool PorteRefus() => Jouer("porte/refus", Vector3.zero);
        /// <summary>Sort elementaire : toujours silencieux (aucun clip reel).</summary>
        public bool SortElementaire(Vector3 position)
            => Jouer("sort/elementaire", position);

        // ------------------------------------------------- Silencieux T2
        /// <summary>
        /// Silencieux nommes T2 : evenements manquants de la carte + trous
        /// propres aux zones T2. A enregistrer/licencier CC0/CC BY, jamais
        /// synthetiser ni detourner un clip voisin qui ment.
        /// </summary>
        public static List<string> SilencieuxT2()
        {
            var liste = DirecteurAudioT1.EvenementsSilencieux();
            liste.AddRange(new[]
            {
                "crypte/gouttes-echo — aucune nappe de caverne reelle (nappe/mines manquante)",
                "crypte/toile-dechiree — aucun dechirement reel dans les 62 clips",
                "crypte/grille-grincement — repli ui_porte seulement",
                "crypte/cristal — aucun son de cristal reel",
                "foret/abeilles-ruche — aucun bourdonnement reel",
                "foret/branche-craque — aucun craquement de bois reel dedie",
                "falaises/tonnerre-orage — pluie reelle oui, tonnerre non",
                "falaises/chute-cri-vent — aucun clip de chute/vent en one-shot",
                "boss/cris — aucun cri de monstre reel (impacts/mort seulement)",
                "musique/crypte + musique/falaises — pistes par biome a licencier " +
                    "(exploration reelle en attendant, silence en crypte)",
            });
            return liste;
        }

        public static List<string> ReplisT2() => DirecteurAudioT1.EvenementsEnRepli();
        public IReadOnlyList<string> RapportBranchement() => _rapport;
    }
}
