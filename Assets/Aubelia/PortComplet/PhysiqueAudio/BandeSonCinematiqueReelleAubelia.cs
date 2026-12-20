// Aubelia Online — Port complet, lot Physique/Elements/Son.
// Bande-son de la cinematique d'ouverture (40,1 s) montee UNIQUEMENT avec
// les enregistrements/compositions reels existants. La piste AAC generee
// du mp4 est coupee des que le VideoPlayer est trouve ; les reperes
// ci-dessous sont cales sur le deroule decrit par Dave (personnages,
// monstres, boss, elements) et restent reglables dans l'inspecteur apres
// visionnage sur le PC — aucun timecode n'est presente comme verifie en
// moteur (Unity absent de la VM, aucun Play pretendu).
// Musiques CC BY 4.0 Kevin MacLeod : credit obligatoire (voir
// CarteEvenementsAudioAubelia.CreditMusique). Effets/ambiances CC0.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Video;
using Aubelia.Audio;

namespace Aubelia.PortComplet.PhysiqueAudio
{
    [Serializable]
    public sealed class RepereBandeSonAubelia
    {
        public float TempsSecondes;
        public string Clip;             // nom Resources/AubeliaAudio, reel seulement
        [Range(0f, 1f)] public float Volume = 0.7f;
        public bool Boucle;             // nappes/musique : boucle jusqu'a la fin
        public string Note;

        public RepereBandeSonAubelia() { }
        public RepereBandeSonAubelia(float temps, string clip, float volume,
            bool boucle, string note)
        {
            TempsSecondes = temps; Clip = clip; Volume = volume;
            Boucle = boucle; Note = note;
        }
    }

    public class BandeSonCinematiqueReelleAubelia : MonoBehaviour
    {
        [Header("Reperes (reglables apres visionnage, clips reels seulement)")]
        public RepereBandeSonAubelia[] reperes =
        {
            new RepereBandeSonAubelia(0f, "amb_vent", 0.35f, true, "Ouverture : vent reel."),
            new RepereBandeSonAubelia(0f, "amb_oiseaux", 0.3f, true, "Monde vivant."),
            new RepereBandeSonAubelia(1f, "mus_exploration_pippin", 0.4f, true,
                "Theme exploration (CC BY Kevin MacLeod)."),
            new RepereBandeSonAubelia(8f, "amb_riviere", 0.4f, true, "Element eau."),
            new RepereBandeSonAubelia(14f, "amb_feu", 0.45f, true, "Element feu / braise."),
            new RepereBandeSonAubelia(18f, "cbt_epee_1", 0.7f, false, "Premier choc."),
            new RepereBandeSonAubelia(19f, "cbt_impact_1", 0.8f, false, "Impact sur le monstre."),
            new RepereBandeSonAubelia(20f, "mus_combat_clash-defiant", 0.45f, true,
                "Boss (CC BY Kevin MacLeod) ; remplace l'exploration (Jouer coupe la musique precedente)."),
            new RepereBandeSonAubelia(26f, "cbt_epee_2", 0.7f, false, "Enchainement."),
            new RepereBandeSonAubelia(27f, "cbt_impact_lourd_1", 0.9f, false, "Coup critique."),
            new RepereBandeSonAubelia(33f, "cbt_mort", 0.8f, false, "Chute du boss."),
            // Pas de repere musique ville : la video mesure 35,9 s
            // (ancien repere a 36 s jamais atteint) et Terminer()
            // relance la musique ville du moteur en fondu.
        };

        [Tooltip("Coupe la musique de zone pendant la cinematique, la remet apres.")]
        public bool gererMusiqueDeZone = true;

        VideoPlayer _video;
        readonly List<AudioSource> _sources = new List<AudioSource>();
        readonly HashSet<int> _joues = new HashSet<int>();
        bool _enCours, _musiqueCoupee;

        void Update()
        {
            if (_video == null)
                _video = FindFirstObjectByType<VideoPlayer>();
            if (_video == null) return;

            if (_video.isPlaying)
            {
                if (!_enCours) Demarrer();
                // Piste generee du mp4 : coupee a chaque frame (le lecteur
                // est cree par FluxAccueilAubelia, hors de ce lot).
                _video.SetDirectAudioMute(0, true);
                float t = (float)_video.time;
                for (int i = 0; i < reperes.Length; i++)
                {
                    if (_joues.Contains(i) || t < reperes[i].TempsSecondes) continue;
                    _joues.Add(i);
                    Jouer(reperes[i]);
                }
            }
            else if (_enCours)
            {
                Terminer(); // fin, skip (Passer la cinematique) ou stop
            }
        }

        void Demarrer()
        {
            _enCours = true;
            _joues.Clear();
            if (gererMusiqueDeZone)
            {
                AubeliaAudio.SetMusic(MusicState.Aucune, 0.6f);
                _musiqueCoupee = true;
            }
        }

        void Terminer()
        {
            _enCours = false;
            foreach (var source in _sources)
                if (source != null)
                {
                    source.Stop();
                    Destroy(source.gameObject);
                }
            _sources.Clear();
            if (_musiqueCoupee)
            {
                AubeliaAudio.SetMusic(MusicState.Ville, 2.5f);
                _musiqueCoupee = false;
            }
        }

        void Jouer(RepereBandeSonAubelia repere)
        {
            // Une seule musique a la fois : exploration (1 s) et
            // combat (20 s) se chevauchaient jusqu'a la fin.
            if (repere.Clip != null && repere.Clip.StartsWith("mus_"))
                foreach (var s in _sources)
                    if (s != null && s.clip != null
                        && s.clip.name.StartsWith("mus_"))
                        s.Stop();
            var clip = AubeliaAudio.Engine.Get(repere.Clip);
            if (clip == null)
            {
                Debug.LogWarning("[PhysiqueAudio] Repere cinematique sans clip reel : " +
                                 repere.Clip + " (silence assume, aucun son genere).");
                return;
            }
            var go = new GameObject("BandeSon_" + repere.Clip);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = repere.Volume
                * (repere.Clip.StartsWith("mus_")
                    ? ReglagesAubelia.VolumeMusique
                    : ReglagesAubelia.VolumeEffets);
            source.loop = repere.Boucle;
            source.spatialBlend = 0f; // bande-son 2D de cinematique
            source.playOnAwake = false;
            source.Play();
            _sources.Add(source);
        }

        void OnDisable()
        {
            if (_enCours) Terminer();
        }
    }
}
