// Aubelia Online — Port complet T3, lot Physique/Son (Mines).
// Etiquette de surface T3 a poser sur un sol deja construit (roche,
// rails, dalle boss, croute de lave...) : physique personnage + pas
// reel + friction objet en une pose. Volumes lave/brume/glace :
// ZonesElementairesMinesT3. Meme principe que T1/T2.
using UnityEngine;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T3
{
    [RequireComponent(typeof(Collider))]
    public class EtiquetteSurfaceT3 : MonoBehaviour
    {
        public SurfaceT3 surface = SurfaceT3.RocheGalerie;
        public bool appliquerFrictionObjet = true;

        void Awake() => Appliquer();

        public void Appliquer()
        {
            var definition = CatalogueSurfacesT3.De(surface);
            var sol = GetComponent<SurfaceAuSol>();
            if (sol == null) sol = gameObject.AddComponent<SurfaceAuSol>();
            sol.type = definition.Physique;

            if (surface == SurfaceT3.TraversesBois &&
                GetComponent<MarqueurPasBoisAubelia>() == null)
                gameObject.AddComponent<MarqueurPasBoisAubelia>();

            if (appliquerFrictionObjet)
            {
                var collider = GetComponent<Collider>();
                if (collider != null && !collider.isTrigger)
                    collider.sharedMaterial =
                        CatalogueSurfacesT3.MateriauPhysique(surface);
            }
        }

        /// <summary>Changement dynamique (croute cassee -> lave dessous,
        /// galerie gelee par un sort -> glace souterraine).</summary>
        public void ChangerSurface(SurfaceT3 nouvelle)
        {
            surface = nouvelle;
            Appliquer();
        }
    }
}
