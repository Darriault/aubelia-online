// Aubelia Online — T2 Monde : jour/nuit + météo de zone (hooks, 2026-12-15).
//
// Reprise de Godot day_night.gd : journée complète 360 s, phases nuit/aube/
// jour/crépuscule aux mêmes bornes, lumière dorée chaude à midi, nuit bleue
// douce avec plancher de lisibilité (jamais noir dur, contraste doux Dave).
// Ici le cycle pilote la lumière directionnelle de la scène, la brume
// (RenderSettings) et l'ambiance sonore RÉELLE existante (AubeliaAudio :
// SetHourOfDay -> oiseaux le jour, grillons la nuit ; SetRain -> amb_pluie).
// Météo de zone : Clair / Brume / Pluie / Vent — ajuste densité de brume et
// pluie sonore, émet OnMeteoChangee pour le lot effets (particules de pluie
// = art à produire, aucun design par code ici). Crypte : interieurFixe,
// lumière et brume constantes, pas de cycle (comme les Mines Godot).
// L'heure survit aux changements de scène si le lot système conserve ce
// composant (DontDestroyOnLoad à sa charge) ou réapplique DefinirHeure.
using System;
using UnityEngine;
using Aubelia.Audio;

namespace Aubelia.PortComplet.Monde.T2
{
    public enum MeteoZoneT2 { Clair, Brume, Pluie, Vent }

    public sealed class AmbianceZoneT2 : MonoBehaviour
    {
        [Header("Zone")]
        public string zoneId = "foret";
        public Light soleil;
        [Tooltip("Crypte : lumière/brume fixes, aucun cycle jour/nuit.")]
        public bool interieurFixe = false;

        [Header("Jour/nuit (Godot day_night.gd : 360 s par journée)")]
        [Range(0f, 24f)] public float heure = 10f;
        public bool cycleActif = true;
        public float dureeJourSecondes = 360f;

        [Header("Brume de zone")]
        public Color brumeJour = new Color(0.74f, 0.78f, 0.80f);
        public Color brumeNuit = new Color(0.30f, 0.34f, 0.46f);
        public float densiteBrumeBase = 0.0045f;
        public MeteoZoneT2 meteo = MeteoZoneT2.Clair;
        [Tooltip("Teinte solaire de zone (blanc = clés jour/nuit " +
                 "telles quelles ; froid bleuté pour la neige Z1).")]
        public Color teinteSoleil = Color.white;

        public string Phase { get; private set; } = "jour";
        public event Action<string> OnPhaseChangee;
        public event Action<MeteoZoneT2> OnMeteoChangee;

        int _derniereMinuteAudio = -1;

        void Start()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            Appliquer();
        }

        void Update()
        {
            if (interieurFixe || !cycleActif) return;
            heure = (heure + Time.deltaTime * 24f /
                     Mathf.Max(10f, dureeJourSecondes)) % 24f;
            Appliquer();
        }

        public void DefinirHeure(float nouvelleHeure)
        {
            heure = Mathf.Repeat(nouvelleHeure, 24f);
            Appliquer();
        }

        public void DefinirMeteo(MeteoZoneT2 nouvelle)
        {
            if (meteo == nouvelle) return;
            meteo = nouvelle;
            Appliquer();
            if (OnMeteoChangee != null) OnMeteoChangee(meteo);
        }

        // Clés de lumière Godot (fraction de journée -> teinte), adaptées en
        // couleur/intensité de soleil Unity. Plancher nuit lisible.
        static readonly float[] HeuresCles = { 0f, 4.8f, 6f, 7.2f, 12f, 16.8f, 18f, 18.7f, 19.2f, 24f };
        static readonly Color[] CouleursCles =
        {
            new Color(0.55f, 0.62f, 0.85f), // nuit bleue douce
            new Color(0.58f, 0.65f, 0.87f),
            new Color(1.00f, 0.72f, 0.42f), // aube chaude
            new Color(1.00f, 0.90f, 0.72f),
            new Color(1.00f, 0.93f, 0.78f), // midi doré (Godot A07)
            new Color(1.00f, 0.92f, 0.76f),
            new Color(1.00f, 0.72f, 0.52f), // crépuscule
            new Color(0.98f, 0.62f, 0.60f),
            new Color(0.62f, 0.62f, 0.82f),
            new Color(0.55f, 0.62f, 0.85f),
        };
        static readonly float[] IntensitesCles =
            { 0.32f, 0.34f, 0.75f, 1.10f, 1.18f, 1.12f, 0.80f, 0.55f, 0.36f, 0.32f };

        void Appliquer()
        {
            if (interieurFixe)
            {
                // Crypte : teinte froide douce constante (Godot 0,74/0,72/0,88).
                RenderSettings.fogColor = new Color(0.16f, 0.15f, 0.22f);
                RenderSettings.fogDensity = densiteBrumeBase;
                RenderSettings.ambientLight = new Color(0.30f, 0.29f, 0.38f);
                if (soleil != null) soleil.intensity = 0.25f;
                AubeliaAudio.SetRain(0f);
                return;
            }

            Color couleur = Interpoler(CouleursCles);
            float intensite = Interpoler(IntensitesCles);
            float jour = Mathf.Clamp01((intensite - 0.32f) / 0.86f);

            if (soleil != null)
            {
                // Course du soleil : est le matin, ouest le soir, bas la nuit
                // (lumière de lune douce, jamais éteinte : lisibilité).
                float angle = (heure - 6f) / 12f * 180f;
                soleil.transform.rotation =
                    Quaternion.Euler(Mathf.Clamp(angle, 8f, 172f) * 0.55f,
                                     -35f + angle * 0.35f, 0f);
                soleil.color = couleur * teinteSoleil;
                soleil.intensity = intensite;
            }
            RenderSettings.fogColor = Color.Lerp(brumeNuit, brumeJour, jour);
            float densite = densiteBrumeBase;
            if (meteo == MeteoZoneT2.Brume) densite *= 2.4f;
            else if (meteo == MeteoZoneT2.Pluie) densite *= 1.7f;
            else if (meteo == MeteoZoneT2.Vent) densite *= 0.75f;
            RenderSettings.fogDensity = densite;
            RenderSettings.ambientLight =
                Color.Lerp(new Color(0.30f, 0.33f, 0.45f),
                           new Color(0.62f, 0.60f, 0.54f), jour);

            string phase = heure < 5f || heure >= 19f ? "nuit"
                         : heure < 7f ? "aube"
                         : heure < 17f ? "jour" : "crepuscule";
            if (phase != Phase)
            {
                Phase = phase;
                if (OnPhaseChangee != null) OnPhaseChangee(phase);
            }

            // Ambiance sonore réelle : heure (oiseaux/grillons) + pluie.
            int minute = Mathf.FloorToInt(heure * 60f);
            if (minute != _derniereMinuteAudio)
            {
                _derniereMinuteAudio = minute;
                AubeliaAudio.SetHourOfDay(heure);
            }
            AubeliaAudio.SetRain(meteo == MeteoZoneT2.Pluie ? 0.8f : 0f);
        }

        Color Interpoler(Color[] valeurs)
        {
            for (int i = 0; i < HeuresCles.Length - 1; i++)
            {
                if (heure > HeuresCles[i + 1]) continue;
                float t = Mathf.InverseLerp(HeuresCles[i], HeuresCles[i + 1], heure);
                return Color.Lerp(valeurs[i], valeurs[i + 1], t);
            }
            return valeurs[valeurs.Length - 1];
        }

        float Interpoler(float[] valeurs)
        {
            for (int i = 0; i < HeuresCles.Length - 1; i++)
            {
                if (heure > HeuresCles[i + 1]) continue;
                float t = Mathf.InverseLerp(HeuresCles[i], HeuresCles[i + 1], heure);
                return Mathf.Lerp(valeurs[i], valeurs[i + 1], t);
            }
            return valeurs[valeurs.Length - 1];
        }
    }
}
