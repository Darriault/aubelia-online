using UnityEngine;

// Vent doux de la nature peinte : balancement ancré au sol (pivot à la base),
// amplitude croissante avec la hauteur via le parent, jamais de déformation
// de l'art ni de pied qui glisse. Le personnage dessiné n'est pas touché.
public class VentNature : MonoBehaviour {
    public float amplitude = 0.6f;   // degrés, très doux
    public float vitesse = 0.9f;
    float phase;
    void Start() { phase = (transform.position.x * 0.37f + transform.position.z * 0.53f); }
    void Update() {
        float t = Time.time * vitesse + phase;
        float a = Mathf.Sin(t) * amplitude + Mathf.Sin(t * 2.7f) * amplitude * 0.25f;
        transform.localRotation = Quaternion.Euler(0f, 0f, a);
    }
}
