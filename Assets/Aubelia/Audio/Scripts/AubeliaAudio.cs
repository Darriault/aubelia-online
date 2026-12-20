using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.Audio
{
    public enum MusicState { Aucune, Ville, Exploration, Auberge, Combat }
    public enum FootSurface { Herbe, Gravier, Terre, Bois, Pierre, Eau }

    /// <summary>
    /// Point d'entree audio Aubelia. AUCUN son genere par code : tous les clips sont de
    /// vrais enregistrements / compositions sous licence libre, charges depuis
    /// Assets/Aubelia/Audio/Resources/AubeliaAudio (voir CREDITS-AUDIO.md a cote).
    /// - Musique 2D en fondu croise (ville / exploration / auberge / combat).
    /// - Ambiances : nappes de zone + emetteurs 3D via SpatialAmbience (spatialBlend=1,
    ///   rolloff logarithmique, occlusion passe-bas). Les emetteurs sont MONO pour une
    ///   vraie spatialisation ; les nappes et la musique restent stereo.
    /// - One-shots 3D en pool (pas, epee sur le lanceur, impact sur la cible, selon la
    ///   regle de Dave : l'effet d'arme sur le personnage, l'impact sur le monstre).
    /// - Interface 2D (clic, selection, confirmation, erreur, ouvrir/fermer, pieces...).
    /// Usage : AubeliaAudio.SetMusic(MusicState.Ville); AubeliaAudio.Footstep(...);
    /// AubeliaAudio.Swing(pos); AubeliaAudio.Impact(pos, crit); AubeliaAudio.Ui("ui_clic");
    /// </summary>
    public static class AubeliaAudio
    {
        static AubeliaAudioEngine _engine;

        public static AubeliaAudioEngine Engine
        {
            get
            {
                if (_engine == null)
                {
                    var go = new GameObject("AubeliaAudio");
                    Object.DontDestroyOnLoad(go);
                    _engine = go.AddComponent<AubeliaAudioEngine>();
                }
                return _engine;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoInstall() => _ = Engine; // nappes + musique des le lancement

        public static void SetMusic(MusicState state, float fadeSeconds = 2.5f)
            => Engine.SetMusic(state, fadeSeconds);
        public static void SetRain(float amount01) => Engine.SetRain(amount01);
        /// <summary>Nappes extérieures étouffées dedans (1 = dehors,
        /// ~0,12 = intérieur). Sans moteur créé, ne crée rien
        /// (appel OnDestroy en fin de scène/jeu).</summary>
        public static void SetInteriorFactor(float factor)
        {
            if (_engine != null) _engine.SetInteriorFactor(factor);
        }
        public static void SetHourOfDay(float hour) => Engine.SetHourOfDay(hour);
        /// <summary>Nappes extérieures forcées par le directeur de
        /// zone (crypte/mines : 0,0,0 — pas d'oiseaux sous terre).</summary>
        public static void SetAmbienceBeds(float wind, float birds, float crickets)
            => Engine.SetAmbienceBeds(wind, birds, crickets);
        public static void ClearAmbienceBeds() => Engine.ClearAmbienceBeds();

        /// <summary>Pose les emetteurs 3D du monde (fontaine, forge, riviere, marche, feu).
        /// A appeler par la scene qui connait les vraies positions des batiments.</summary>
        public static void InstallEmitters(Vector3 fontaine, Vector3 forge,
            Vector3 riviere, Vector3 marche, Vector3 feu)
            => Engine.InstallEmitters(fontaine, forge, riviere, marche, feu);

        public static void Footstep(FootSurface surface, Vector3 position, float volume = 0.5f)
            => Engine.Footstep(surface, position, volume);
        /// <summary>Balayage d'arme, sur le lanceur.</summary>
        public static void Swing(Vector3 position) => Engine.PlayAtRandom(
            new[] { "cbt_epee_1", "cbt_epee_2", "cbt_lame_1", "cbt_lame_2" }, position, 0.65f);
        /// <summary>Impact, centre sur la cible touchee (jamais sur le lanceur).</summary>
        public static void Impact(Vector3 position, bool crit = false) => Engine.PlayAtRandom(
            crit ? new[] { "cbt_impact_lourd_1", "cbt_impact_lourd_2" }
                 : new[] { "cbt_impact_1", "cbt_impact_2", "cbt_impact_3" },
            position, crit ? 0.9f : 0.7f);
        public static void Hurt(Vector3 position)
            => Engine.PlayAtRandom(new[] { "cbt_impact_mou_1", "cbt_impact_mou_2" }, position, 0.6f);
        public static void Ui(string clipName, float volume = 0.8f)
            => Engine.PlayUi(clipName, volume);
        public static void PlayAt(string clipName, Vector3 position, float volume = 0.8f)
            => Engine.PlayAt(clipName, position, volume);
    }
}
