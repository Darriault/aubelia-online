using UnityEngine;

namespace Aubelia.Physique
{
    /// <summary>
    /// A poser sur tout sol solide (mesh avec collider) : dit au moteur
    /// physique sur quoi le personnage marche. Sans ce composant = Herbe.
    /// </summary>
    public class SurfaceAuSol : MonoBehaviour
    {
        public TypeSurface type = TypeSurface.Herbe;
    }
}
