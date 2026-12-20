// Aubelia Online — T3 Monde : ambiance souterraine des Mines (2026-12-15).
//
// Identité par palier reprise de Godot (mines.gd vague 5) : entrée chaude,
// galeries neutres froides, palier sûr chaud, énigme ambrée, cristaux
// bleutés, salle du boss rougeâtre — toujours LISIBLE, contraste doux,
// jamais noir dur (règle Dave) : ambiance relevée, brume souterraine légère
// teintée, pas de cycle jour/nuit sous terre. L'éclairage chaud vient des
// braseros/torches posés par le builder (PointLights sans ombres) ; ici on
// règle seulement l'ambiance globale de la scène-tranche et on expose
// l'identité de l'étage courant pour l'intégration (musique/ambiance
// réelles au lot audio : amb_feu, pas_pierre existants, aucun son par code).
// Itération 2 sols/parois (Play réel t3-nuit2) : brume allégée pour
// que parois hautes et voûte de bordure se lisent en arrière-plan à
// 35-50 m (à 0,0105 elles disparaissaient du cadre), directionnelle
// chaude légèrement relevée pour modeler la roche, sans noir dur.
using System;
using UnityEngine;

namespace Aubelia.PortComplet.Monde.T3
{
    public sealed class AmbianceMinesT3 : MonoBehaviour
    {
        public int trancheIndex;
        public int etageCourant = 1;
        [Tooltip("Lumière directionnelle douce de la scène (posée par le builder).")]
        public Light lumiereDouce;

        /// <summary>L'intégration change d'étage : identité à appliquer.</summary>
        public static event Action<int, Color, Color> OnIdentiteEtage;

        void Start() { AppliquerEtage(etageCourant); }

        /// <summary>Couleurs d'identité d'un étage (brume, ambiance),
        /// douces et lisibles : aucune composante proche de 0.</summary>
        public static void CouleursEtage(int etage, out Color brume,
                                         out Color ambiance)
        {
            int position = DonneesMinesT3.PositionDansTranche(etage);
            int tranche = DonneesMinesT3.TrancheIndexPourEtage(etage);
            // Base qui refroidit/approfondit avec la tranche, sans noir dur.
            float froid = tranche * 0.03f;
            if (position == 1 || position == 5)
            {   // entrée / palier sûr : chaud accueillant
                brume = new Color(0.27f, 0.21f, 0.16f);
                ambiance = new Color(0.48f, 0.41f, 0.32f);
            }
            else if (position == 7)
            {   // énigme : ambré
                brume = new Color(0.29f, 0.22f, 0.13f);
                ambiance = new Color(0.50f, 0.40f, 0.27f);
            }
            else if (position == 8 || position == 9)
            {   // cristaux : bleuté doux
                brume = new Color(0.17f, 0.21f, 0.30f);
                ambiance = new Color(0.37f, 0.41f, 0.54f);
            }
            else if (position == 10)
            {   // boss : rougeâtre contenu
                brume = new Color(0.30f, 0.18f, 0.14f);
                ambiance = new Color(0.48f, 0.34f, 0.29f);
            }
            else
            {   // galeries : neutre froid lisible
                brume = new Color(0.19f - froid * 0.3f, 0.20f, 0.25f + froid);
                ambiance = new Color(0.38f, 0.39f, 0.45f + froid);
            }
        }

        public void AppliquerEtage(int etage)
        {
            etageCourant = Mathf.Clamp(etage, 1, 50);
            Color brume, ambiance;
            CouleursEtage(etageCourant, out brume, out ambiance);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = brume;
            RenderSettings.fogDensity = 0.0072f;
            RenderSettings.ambientLight = ambiance;
            if (lumiereDouce != null)
            {
                lumiereDouce.intensity = 0.26f;
                lumiereDouce.color = new Color(0.98f, 0.85f, 0.68f);
            }
            if (OnIdentiteEtage != null)
                OnIdentiteEtage(etageCourant, brume, ambiance);
        }
    }
}
