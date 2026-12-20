// Aubelia Online — Port complet T2, lot Physique/Elements/Son.
// Etiquette de surface T2 a poser sur un sol deja construit (eboulis,
// dalle de crypte, pont de glace...) : physique personnage + pas reel +
// friction objet en une pose. Eau/feu en volume : RiviereForetT2 /
// BraisesCrypteT2. Meme principe que EtiquetteSurfaceT1.
using UnityEngine;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T2
{
    [RequireComponent(typeof(Collider))]
    public class EtiquetteSurfaceT2 : MonoBehaviour
    {
        public SurfaceT2 surface = SurfaceT2.HerbeForet;
        public bool appliquerFrictionObjet = true;

        void Awake() => Appliquer();

        public void Appliquer()
        {
            var definition = CatalogueSurfacesT2.De(surface);
            var sol = GetComponent<SurfaceAuSol>() ?? gameObject.AddComponent<SurfaceAuSol>();
            sol.type = definition.Physique;

            if (surface == SurfaceT2.BoisPontCorde &&
                GetComponent<MarqueurPasBoisAubelia>() == null)
                gameObject.AddComponent<MarqueurPasBoisAubelia>();

            if (appliquerFrictionObjet)
            {
                var collider = GetComponent<Collider>();
                if (collider != null && !collider.isTrigger)
                    collider.sharedMaterial =
                        CatalogueSurfacesT2.MateriauPhysique(surface);
            }
        }

        /// <summary>Changement dynamique (pluie : sentier -> boue, MeteoT2).</summary>
        public void ChangerSurface(SurfaceT2 nouvelle)
        {
            surface = nouvelle;
            Appliquer();
        }
    }
}
