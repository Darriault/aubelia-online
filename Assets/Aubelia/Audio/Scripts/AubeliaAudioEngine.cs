using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.Audio
{
    public class AubeliaAudioEngine : MonoBehaviour
    {
        [Range(0f, 1f)] public float MusicVolume = 0.32f;
        [Range(0f, 1f)] public float SfxVolume = 0.9f;
        [Range(0f, 1f)] public float UiVolume = 0.8f;

        readonly Dictionary<string, AudioClip> _clips = new();
        readonly List<AudioSource> _pool3d = new();
        readonly List<AudioSource> _poolUi = new();
        AudioSource _musicA, _musicB;
        MusicState _musicState = MusicState.Aucune;
        MusicState _musicStateSortant = MusicState.Aucune;
        float _musicFade = 1f, _musicFadeSpeed = 0.4f;
        SpatialAmbience _ambience;
        bool _emittersInstalled;

        static readonly Dictionary<MusicState, string> MusicClips = new()
        {
            { MusicState.Ville, "mus_ville_village-consort" },
            { MusicState.Exploration, "mus_exploration_pippin" },
            { MusicState.Auberge, "mus_auberge_teller-of-the-tales" },
            { MusicState.Combat, "mus_combat_clash-defiant" },
        };

        // Gain par piste mesuré hors moteur (ffmpeg volumedetect,
        // 2026-12-16) : moyenne ville -11,7 dB, combat -12,0,
        // exploration -18,9, auberge -24,8. À MusicVolume égal,
        // l'auberge sonnait ~13 dB sous la ville. Référence = ville
        // (niveau déjà entendu par Dave), les pistes calmes sont
        // relevées, jamais au-delà de 0,85 de volume source.
        static float GainMusique(MusicState state) => state switch
        {
            MusicState.Exploration => 1.45f,
            MusicState.Auberge => 2.2f,
            _ => 1f,
        };

        float VolumeMusiqueEffectif(MusicState state)
            => Mathf.Min(0.85f, MusicVolume * GainMusique(state)
                                 * ReglagesAubelia.VolumeMusique);

        void Awake()
        {
            foreach (var clip in Resources.LoadAll<AudioClip>("AubeliaAudio"))
                _clips[clip.name] = clip;
            if (_clips.Count == 0)
                Debug.LogWarning("[AubeliaAudio] Aucun clip dans Resources/AubeliaAudio");

            _musicA = MakeSource(spatial: false); _musicB = MakeSource(spatial: false);
            _musicA.loop = _musicB.loop = true;

            _ambience = gameObject.AddComponent<SpatialAmbience>();
            _ambience.WindClip = Get("amb_vent");
            _ambience.BirdsClip = Get("amb_oiseaux");
            _ambience.CricketsClip = Get("amb_grillons");
            _ambience.RainClip = Get("amb_pluie");
            _ambience.MasterAmbienceVolume =
                0.8f * ReglagesAubelia.VolumeAmbiance;
            _ambience.RefreshBeds();
            _ambience.AddZone("Village", new Bounds(Vector3.zero, new Vector3(70, 30, 70)),
                wind: 0.18f, birds: 0.4f, crickets: 0.12f);
            _ambience.AddZone("Foret", new Bounds(new Vector3(80, 0, 0), new Vector3(120, 30, 140)),
                wind: 0.5f, birds: 0.55f, crickets: 0.3f);

            for (int i = 0; i < 16; i++) _pool3d.Add(MakeSource(spatial: true));
            for (int i = 0; i < 4; i++) _poolUi.Add(MakeSource(spatial: false));

            AppliquerVolumes();
            ReglagesAubelia.VolumesChanges += AppliquerVolumes;
            SetMusic(MusicState.Ville, 4f);
        }

        void OnDestroy()
            => ReglagesAubelia.VolumesChanges -= AppliquerVolumes;

        /// <summary>Volumes joueur persistés (ReglagesAubelia) :
        /// général sur l'AudioListener (couvre directeurs/fontaine),
        /// ambiance sur les nappes ; musique/effets/interface sont
        /// relus à chaque lecture/fondu.</summary>
        void AppliquerVolumes()
        {
            AudioListener.volume = ReglagesAubelia.VolumeGeneral;
            if (_ambience != null)
                _ambience.MasterAmbienceVolume =
                    0.8f * ReglagesAubelia.VolumeAmbiance;
            if (_musicFade >= 1f && _musicA != null)
                _musicA.volume = VolumeMusiqueEffectif(_musicState);
        }

        AudioSource MakeSource(bool spatial)
        {
            // Les sources 3D vivent sur des enfants pour etre positionnees une a une.
            GameObject host = gameObject;
            if (spatial)
            {
                host = new GameObject("OneShot3D");
                host.transform.SetParent(transform, false);
            }
            var src = host.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = spatial ? 1f : 0f;
            src.rolloffMode = AudioRolloffMode.Logarithmic;
            src.minDistance = 2f; src.maxDistance = 30f;
            src.dopplerLevel = 0f;
            return src;
        }

        public AudioClip Get(string name)
            => _clips.TryGetValue(name, out var c) ? c : null;

        void Update()
        {
            if (_ambience.Listener == null && Camera.main != null)
                _ambience.Listener = Camera.main.transform;
            if (_musicFade < 1f)
            {
                _musicFade = Mathf.Min(1f, _musicFade + _musicFadeSpeed * Time.deltaTime);
                _musicB.volume = VolumeMusiqueEffectif(_musicState) * _musicFade;
                _musicA.volume = VolumeMusiqueEffectif(_musicStateSortant)
                                 * (1f - _musicFade);
                if (_musicFade >= 1f) { _musicA.Stop(); (_musicA, _musicB) = (_musicB, _musicA); }
            }
        }

        public void SetMusic(MusicState state, float fadeSeconds = 2.5f)
        {
            if (state == _musicState) return;
            _musicStateSortant = _musicState;
            _musicState = state;
            _musicFadeSpeed = 1f / Mathf.Max(0.1f, fadeSeconds);
            _musicFade = 0f;
            _musicB.clip = state == MusicState.Aucune ? null : Get(MusicClips[state]);
            _musicB.volume = 0f;
            if (_musicB.clip != null) _musicB.Play();
        }

        public void SetRain(float amount01) => _ambience.RainAmount = Mathf.Clamp01(amount01);
        public void SetInteriorFactor(float factor)
            => _ambience.FacteurInterieur = Mathf.Clamp01(factor);
        public void SetHourOfDay(float hour) => _ambience.HourOfDay = hour;
        public void SetAmbienceBeds(float wind, float birds, float crickets)
            => _ambience.SetBedProfile(wind, birds, crickets);
        public void ClearAmbienceBeds() => _ambience.ClearBedProfile();

        public void InstallEmitters(Vector3 fontaine, Vector3 forge,
            Vector3 riviere, Vector3 marche, Vector3 feu)
        {
            if (_emittersInstalled) return;
            _emittersInstalled = true;
            _ambience.AddEmitter("Fontaine", fontaine, Get("amb_fontaine"), 0.75f, 2.5f, 24f);
            _ambience.AddEmitter("Forge", forge, Get("amb_forge"), 1.0f, 3f, 30f);
            _ambience.AddEmitter("Riviere", riviere, Get("amb_riviere"), 0.8f, 4f, 36f);
            _ambience.AddEmitter("Marche", marche, Get("amb_marche"), 0.55f, 5f, 32f);
            _ambience.AddEmitter("Feu", feu, Get("amb_feu"), 0.6f, 1.5f, 16f);
        }

        public void Footstep(FootSurface surface, Vector3 position, float volume = 0.5f)
        {
            string prefix = surface switch
            {
                FootSurface.Herbe => "pas_herbe",
                FootSurface.Gravier => "pas_gravier",
                FootSurface.Terre => "pas_terre",
                FootSurface.Bois => "pas_bois",
                FootSurface.Eau => "pas_eau",
                _ => "pas_pierre",
            };
            PlayAtRandom(new[] { prefix + "_1", prefix + "_2", prefix + "_3", prefix + "_4" },
                position, volume);
        }

        public void PlayAtRandom(string[] names, Vector3 position, float volume)
            => PlayAt(names[Random.Range(0, names.Length)], position, volume);

        // Gain par clip mesuré hors moteur (ffmpeg volumedetect,
        // audit nuit 2026-12-17, Docs/audit-nuit-sons-perf-finition-
        // 20261217.md) : variantes d'une même famille à ~6 dB sous
        // leurs sœurs (pas qui « disparaissent » un pas sur quatre)
        // relevées, sort_terre ~10 dB au-dessus des autres sorts
        // abaissé. Aucun fichier ré-encodé, réversible ici.
        static float GainClip(string clipName) => clipName switch
        {
            "pas_eau_2" => 1.9f,     // moyenne -38,6 dB vs ~-33 sœurs
            "pas_herbe_1" => 1.8f,   // -27,9 vs ~-21,5
            "pas_gravier_2" => 1.9f, // -29,7 vs ~-22,6
            "sort_terre" => 0.55f,   // -13,8 vs ~-24 autres sorts
            _ => 1f,
        };

        public void PlayAt(string clipName, Vector3 position, float volume = 0.8f)
        {
            var clip = Get(clipName);
            if (clip == null) return;
            var src = FreeSource(_pool3d);
            src.transform.position = position; // pool sur le GO moteur : repositionner via clip 3D
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume * SfxVolume
                * ReglagesAubelia.VolumeEffets * GainClip(clipName)
                * Random.Range(0.9f, 1.05f));
            src.pitch = Random.Range(0.92f, 1.08f); // variation anti-repetition
            src.Play();
        }

        public void PlayUi(string clipName, float volume = 0.8f)
        {
            var clip = Get(clipName);
            if (clip == null) return;
            var src = FreeSource(_poolUi);
            src.clip = clip;
            src.volume = volume * UiVolume * ReglagesAubelia.VolumeInterface;
            src.pitch = Random.Range(0.97f, 1.03f);
            src.Play();
        }

        static AudioSource FreeSource(List<AudioSource> pool)
        {
            foreach (var s in pool) if (!s.isPlaying) return s;
            return pool[0]; // pool plein : voler la plus ancienne
        }
    }
}
