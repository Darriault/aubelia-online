using UnityEngine;

namespace Aubelia.Physique
{
    /// <summary>
    /// Volume d'effet (trigger) : mare/lac, nappe de feu ou de lave,
    /// couloir de vent, courant de riviere... Le moteur physique detecte
    /// les zones qui contiennent les pieds du personnage et applique :
    /// - eau : niveau d'eau (Y monde de la surface), courant horizontal ;
    /// - feu/lave : degats + brulure persistante (EffetsElementaires) ;
    /// - vent : force horizontale qui pousse le personnage (plus fort en l'air).
    /// Le visuel (plan d'eau, braises...) est construit a cote, par la scene.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class ZoneSurface : MonoBehaviour
    {
        public TypeSurface type = TypeSurface.EauProfonde;
        [Tooltip("Eau seulement : Y monde de la surface de l'eau.")]
        public float niveauEau = 0f;
        [Tooltip("Eau seulement : courant (m/s) qui entraine le nageur.")]
        public Vector3 courant = Vector3.zero;
        [Tooltip("Vent : acceleration horizontale appliquee au personnage (m/s2).")]
        public Vector3 vent = Vector3.zero;
        [Tooltip("Priorite si plusieurs zones se chevauchent (eau > feu > vent).")]
        public int priorite = 0;

        public bool EstEau => type == TypeSurface.EauProfonde || type == TypeSurface.EauPeuProfonde;
        public bool EstVent => vent.sqrMagnitude > 0.01f;

        void Awake()
        {
            var col = GetComponent<BoxCollider>();
            col.isTrigger = true;
        }

        /// <summary>Cree une zone boite aux dimensions donnees (centre + taille monde).</summary>
        public static ZoneSurface Creer(string nom, TypeSurface type, Vector3 centre, Vector3 taille,
                                        float niveauEau = 0f, Vector3 courant = default, Vector3 vent = default)
        {
            var go = new GameObject(nom);
            go.transform.position = centre;
            var col = go.AddComponent<BoxCollider>();
            col.size = taille;
            col.isTrigger = true;
            var z = go.AddComponent<ZoneSurface>();
            z.type = type; z.niveauEau = niveauEau; z.courant = courant; z.vent = vent;
            z.priorite = z.EstEau ? 30 : (type == TypeSurface.Feu || type == TypeSurface.Lave) ? 20
                       : z.EstVent ? 10 : 0;
            return z;
        }
    }
}
