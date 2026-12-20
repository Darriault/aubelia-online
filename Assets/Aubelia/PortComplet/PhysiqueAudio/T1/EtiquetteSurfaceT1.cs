// Aubelia Online — Port complet T1, lot Physique/Elements/Son.
// Etiquette de surface a poser sur un sol DEJA construit par les builders
// (place pavee, chemin de terre, plancher bois, plaque de glace...) : branche
// en une fois la physique personnage (SurfaceAuSol), le pas reel (marqueur
// bois si besoin) et la friction des objets (PhysicsMaterial du collider).
// Pour l'eau et le feu en volume, utiliser ZoneElementaireT1 / ZoneSurface.
using UnityEngine;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T1
{
    [RequireComponent(typeof(Collider))]
    public class EtiquetteSurfaceT1 : MonoBehaviour
    {
        public SurfaceT1 surface = SurfaceT1.Herbe;
        [Tooltip("Appliquer aussi la friction objet au collider du sol.")]
        public bool appliquerFrictionObjet = true;

        void Awake() => Appliquer();

        public void Appliquer()
        {
            var definition = CatalogueSurfacesT1.De(surface);
            var sol = GetComponent<SurfaceAuSol>() ?? gameObject.AddComponent<SurfaceAuSol>();
            sol.type = definition.Physique;

            if (surface == SurfaceT1.Bois)
            {
                if (GetComponent<MarqueurPasBoisAubelia>() == null)
                    gameObject.AddComponent<MarqueurPasBoisAubelia>();
            }

            if (appliquerFrictionObjet)
            {
                var collider = GetComponent<Collider>();
                if (collider != null && !collider.isTrigger)
                    collider.sharedMaterial =
                        CatalogueSurfacesT1.MateriauPhysique(surface);
            }
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            // Apercu editeur sans lancer Play : l'etiquette reste la source.
            var sol = GetComponent<SurfaceAuSol>();
            if (sol != null) sol.type = CatalogueSurfacesT1.De(surface).Physique;
        }
#endif
    }
}
