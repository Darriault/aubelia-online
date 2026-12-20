using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace Aubelia.Audio
{
    /// <summary>
    /// Ambiance sonore SPATIALE Aubelia.
    /// - Emetteurs 3D places dans le monde (fontaine, forge, riviere, foret, marche...) :
    ///   spatialBlend = 1, rolloff logarithmique, doppler coupe, distances min/max par source.
    /// - Nappes de zone (vent, oiseaux le jour / grillons la nuit) en fondu croise selon
    ///   la position du joueur et l'heure, jamais de coupure nette.
    /// - Occlusion simple optionnelle : passe-bas quand un mur bloque la ligne vers l'emetteur.
    /// Clips = vrais enregistrements libres de droits (voir ../CREDITS-AUDIO.md),
    /// charges par AubeliaAudio depuis Resources/AubeliaAudio. Aucun son genere par code.
    /// </summary>
    public class SpatialAmbience : MonoBehaviour
    {
        [Header("Joueur / ecoute")]
        public Transform Listener;              // camera ou personnage (AudioListener)
        [Range(0f, 24f)] public float HourOfDay = 12f;

        [Header("Nappes de zone (2D, fondu croise)")]
        public AudioClip WindClip, BirdsClip, CricketsClip, RainClip;
        [Range(0f, 1f)] public float MasterAmbienceVolume = 0.8f;
        public float CrossfadeSpeed = 0.6f;     // par seconde
        [Range(0f, 1f)] public float RainAmount = 0f; // pluie forcee (meteo), 0 = zones seulement
        [Tooltip("1 = dehors ; ~0,12 = intérieur (murs : oiseaux/vent/" +
                 "grillons étouffés, pluie moins coupée). Posé par " +
                 "SystemeInterieurArt, restauré à la sortie.")]
        [Range(0f, 1f)] public float FacteurInterieur = 1f;

        [Header("Occlusion")]
        public bool UseOcclusion = true;
        public LayerMask OccluderMask = ~0;
        public float OccludedCutoff = 900f;

        class Zone
        {
            public string name; public Bounds bounds;
            public float wind, birds, crickets, rain;
        }
        class Emitter
        {
            public AudioSource src; public AudioLowPassFilter lp; public float baseVolume;
        }

        readonly List<Zone> _zones = new();
        readonly List<Emitter> _emitters = new();
        // Profil forcé par le directeur de zone (crypte/mines :
        // oiseaux/grillons/vent extérieurs coupés, la nappe caverne
        // et les émetteurs portent l'ambiance). null = zones.
        float? _profilVent, _profilOiseaux, _profilGrillons;
        AudioSource _wind, _birds, _crickets, _rain;
        float _occlusionTimer;

        void Awake()
        {
            RefreshBeds();
            if (Listener == null && Camera.main != null) Listener = Camera.main.transform;
        }

        /// <summary>(Re)cree les nappes avec les clips courants. A appeler apres avoir
        /// assigne WindClip/BirdsClip/CricketsClip/RainClip hors inspecteur.</summary>
        public void RefreshBeds()
        {
            _wind = RefreshBed(_wind, WindClip); _birds = RefreshBed(_birds, BirdsClip);
            _crickets = RefreshBed(_crickets, CricketsClip); _rain = RefreshBed(_rain, RainClip);
        }

        AudioSource RefreshBed(AudioSource src, AudioClip clip)
        {
            if (src == null) return MakeBed(clip);
            if (src.clip != clip) { src.Stop(); src.clip = clip; src.volume = 0f; }
            if (clip != null && !src.isPlaying) src.Play();
            return src;
        }

        AudioSource MakeBed(AudioClip clip)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = clip; src.loop = true; src.playOnAwake = false;
            src.spatialBlend = 0f;              // nappe globale, pas un point du monde
            src.volume = 0f; src.dopplerLevel = 0f;
            if (clip != null) src.Play();
            return src;
        }

        /// <summary>Declare une zone d'ambiance (village, foret, bord de riviere...).</summary>
        public void AddZone(string name, Bounds bounds, float wind, float birds, float crickets, float rain = 0f)
            => _zones.Add(new Zone { name = name, bounds = bounds, wind = wind, birds = birds, crickets = crickets, rain = rain });

        /// <summary>
        /// Cree un emetteur 3D a une position du monde (fontaine, forge, chute, marche).
        /// minDistance = rayon plein volume, maxDistance = portee d'extinction.
        /// </summary>
        public AudioSource AddEmitter(string name, Vector3 position, AudioClip clip,
            float volume = 0.7f, float minDistance = 3f, float maxDistance = 28f, float pitch = 1f)
        {
            var go = new GameObject("Ambience_" + name);
            go.transform.SetParent(transform, false);
            go.transform.position = position;
            var src = go.AddComponent<AudioSource>();
            src.clip = clip; src.loop = true; src.playOnAwake = false;
            src.spatialBlend = 1f;                                   // 100 % 3D
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = minDistance; src.maxDistance = maxDistance;
            src.volume = volume; src.pitch = pitch;
            src.dopplerLevel = 0f;                                   // pas d'effet sirene en marchant
            src.spread = 60f;                                        // source large, pas un point dur
            var lp = go.AddComponent<AudioLowPassFilter>();
            lp.cutoffFrequency = 22000f;
            _emitters.Add(new Emitter { src = src, lp = lp, baseVolume = volume });
            if (clip != null) src.Play();
            return src;
        }

        /// <summary>Force les poids des nappes extérieures
        /// (0 = coupées sous terre). Pluie gérée à part (SetRain).</summary>
        public void SetBedProfile(float wind, float birds, float crickets)
        {
            _profilVent = Mathf.Clamp01(wind);
            _profilOiseaux = Mathf.Clamp01(birds);
            _profilGrillons = Mathf.Clamp01(crickets);
        }

        /// <summary>Retour aux nappes selon la zone du joueur.</summary>
        public void ClearBedProfile()
            => _profilVent = _profilOiseaux = _profilGrillons = null;

        void Update()
        {
            UpdateBeds();
            _occlusionTimer -= Time.deltaTime;
            if (UseOcclusion && _occlusionTimer <= 0f)
            {
                _occlusionTimer = 0.25f; // 4x/s suffit, aucun cout par frame
                UpdateOcclusion();
            }
        }

        void UpdateBeds()
        {
            // Poids de la zone contenant le joueur (sinon defaut campagne douce)
            float wind = 0.25f, birds = 0.3f, crickets = 0.15f, rain = 0f;
            if (Listener != null)
                foreach (var z in _zones)
                    if (z.bounds.Contains(Listener.position))
                    { wind = z.wind; birds = z.birds; crickets = z.crickets; rain = z.rain; break; }
            if (_profilVent.HasValue)
            {
                wind = _profilVent.Value;
                birds = _profilOiseaux.Value;
                crickets = _profilGrillons.Value;
            }

            // Jour = oiseaux, nuit = grillons, transitions douces a l'aube/au crepuscule
            float day = Mathf.Clamp01(Mathf.Sin((HourOfDay - 6f) / 12f * Mathf.PI));
            float k = CrossfadeSpeed * Time.deltaTime * MasterAmbienceVolume;
            float dedans = FacteurInterieur;
            Fade(_wind, wind * MasterAmbienceVolume * dedans, k);
            Fade(_birds, birds * day * MasterAmbienceVolume * dedans, k);
            Fade(_crickets, crickets * (1f - day) * MasterAmbienceVolume * dedans, k);
            // Pluie sur le toit : atténuée, pas coupée comme les oiseaux.
            Fade(_rain, Mathf.Max(rain, RainAmount) * MasterAmbienceVolume
                        * Mathf.Max(dedans, 0.25f), k);
        }

        static void Fade(AudioSource src, float target, float step)
        {
            if (src == null || src.clip == null) return;
            src.volume = Mathf.MoveTowards(src.volume, target, step);
            if (!src.isPlaying && src.volume > 0.001f) src.Play();
        }

        void UpdateOcclusion()
        {
            if (Listener == null) return;
            Vector3 ear = Listener.position;
            foreach (var e in _emitters)
            {
                Vector3 to = e.src.transform.position - ear;
                float dist = to.magnitude;
                bool blocked = dist > e.src.minDistance &&
                    Physics.Raycast(ear, to / dist, dist - 0.5f, OccluderMask,
                        QueryTriggerInteraction.Ignore);
                float target = blocked ? OccludedCutoff : 22000f;
                e.lp.cutoffFrequency = Mathf.MoveTowards(
                    e.lp.cutoffFrequency, target, 8000f * 0.25f);
            }
        }
    }
}
