// Aubelia Online — Environnement vivant (2026-12-17, local).
// Runtime minimal : scintillement doux de la lumière d'un feu de
// camp / d'une lanterne posés par le builder EnvironnementVivant.
// Aucun design par code : la flamme vient du prefab particules
// existant (ParticlePack Unity, importé sur le PC de Dave) ; ce
// composant ne fait que moduler l'intensité de la PointLight
// d'appoint, sans ombre, pour le côté « vivant » en caméra basse.
using UnityEngine;

namespace Aubelia.EnvironnementVivant
{
    public sealed class ScintillementFeuAubelia : MonoBehaviour
    {
        public float intensiteBase = 1.6f;
        public float amplitude = 0.35f;   // fraction de l'intensité
        public float vitesse = 7f;
        float graine;
        Light lumiere;

        void Awake()
        {
            lumiere = GetComponent<Light>();
            // Graine stable par position : deux feux voisins ne
            // scintillent pas en phase, aucun hasard à chaque Play.
            graine = transform.position.x * 12.9898f
                   + transform.position.z * 78.233f;
        }

        void Update()
        {
            if (lumiere == null) return;
            float t = Time.time * vitesse + graine;
            float bruit = Mathf.PerlinNoise(t, graine) * 0.7f
                        + Mathf.PerlinNoise(t * 2.7f, graine + 40f) * 0.3f;
            lumiere.intensity = intensiteBase
                * (1f - amplitude + amplitude * 2f * bruit);
        }
    }
}
