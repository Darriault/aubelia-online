// Aubelia Online — Port complet T4, lot Physique/Elements/Son.
// Etiquette de surface T4 a poser sur un sol deja construit (glace
// de lac, croute de lave, tourbe, dalle...) : physique personnage +
// pas reel + friction objet en une pose. Volumes lave/brume/vent/
// eau : EnvironnementsElementairesT4. Meme principe que T1/T2/T3.
using UnityEngine;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T4
{
    [RequireComponent(typeof(Collider))]
    public class EtiquetteSurfaceT4 : MonoBehaviour
    {
        public SurfaceT4 surface = SurfaceT4.HerbeAube;
        public bool appliquerFrictionObjet = true;

        void Awake() => Appliquer();

        public void Appliquer()
        {
            var definition = CatalogueSurfacesT4.De(surface);
            var sol = GetComponent<SurfaceAuSol>() ??
                gameObject.AddComponent<SurfaceAuSol>();
            sol.type = definition.Physique;

            if (surface == SurfaceT4.PlanchesVillage &&
                GetComponent<MarqueurPasBoisAubelia>() == null)
                gameObject.AddComponent<MarqueurPasBoisAubelia>();

            if (appliquerFrictionObjet)
            {
                var collider = GetComponent<Collider>();
                if (collider != null && !collider.isTrigger)
                    collider.sharedMaterial =
                        CatalogueSurfacesT4.MateriauPhysique(surface);
            }
        }

        /// <summary>Changement dynamique (glace fondue -> eau peu
        /// profonde, croute cassee -> lave dessous, ronces brulees ->
        /// cendre chaude puis terre).</summary>
        public void ChangerSurface(SurfaceT4 nouvelle)
        {
            surface = nouvelle;
            Appliquer();
        }
    }
}
