// Aubelia Online — Port complet T2, lot Physique/Elements/Son.
// Declencheur de zone audio T2 : a poser aux seuils (entree foret, col
// des falaises, porte de la crypte). Meme principe que T1 ; le lot Monde
// peut aussi appeler DirecteurAudioT2.DefinirZone depuis ses portails.
using UnityEngine;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T2
{
    [RequireComponent(typeof(Collider))]
    public class DeclencheurZoneAudioT2 : MonoBehaviour
    {
        public ZoneT2 zone = ZoneT2.Foret;
        [Tooltip("Vide = premier DirecteurAudioT2 de la scene.")]
        public DirecteurAudioT2 directeur;
        [Tooltip("Seul le joueur change la musique (transform du joueur).")]
        public Transform joueur;

        void Awake()
        {
            var collider = GetComponent<Collider>();
            if (collider != null) collider.isTrigger = true;
            if (directeur == null)
                directeur = FindFirstObjectByType<DirecteurAudioT2>();
        }

        void OnTriggerEnter(Collider autre)
        {
            if (directeur == null) return;
            if (autre.GetComponentInParent<MoteurPhysiquePersonnage>() == null) return;
            if (joueur != null && autre.transform != joueur &&
                !autre.transform.IsChildOf(joueur)) return;
            directeur.DefinirZone(zone);
        }
    }
}
