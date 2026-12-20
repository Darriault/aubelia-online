// Marqueur posé par les builders Monde : les lots PNJ/monstres/portails
// retrouvent leurs points par Nom, sans dépendre de positions en dur.
using UnityEngine;

namespace Aubelia.PortComplet.Monde
{
    public sealed class PointAncrageMonde : MonoBehaviour
    {
        public string ZoneId;
        public string Nom;
        public TypeAncrage Type;
        public string Note;
        [Header("Portail seulement")]
        public string ZoneCible;
        public string SpawnCible;
        public string Gate;

        void OnDrawGizmos()
        {
            // Gizmo éditeur seulement (pas un asset de jeu) : crème doux, jamais blanc dur.
            Gizmos.color = Type == TypeAncrage.Portail
                ? new Color(0.95f, 0.80f, 0.45f, 0.9f)
                : new Color(0.92f, 0.88f, 0.78f, 0.7f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.9f, 0.45f);
            Gizmos.DrawLine(transform.position, transform.position + transform.forward * 1.2f);
        }
    }
}
