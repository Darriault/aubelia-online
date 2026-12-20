// Aubelia Online — Port complet T1, lot Physique/Elements/Son.
// Declencheur de zone audio/musique : a poser aux seuils (porte auberge,
// porte forge, sortie sud vers les Abords). Quand un personnage physique
// entre, le DirecteurAudioT1 change de zone (musique en fondu). Le lot
// Monde peut aussi appeler DirecteurAudioT1.DefinirZone directement depuis
// ses portails : ce declencheur est le branchement simple, pas obligatoire.
using UnityEngine;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T1
{
    [RequireComponent(typeof(Collider))]
    public class DeclencheurZoneAudioT1 : MonoBehaviour
    {
        public ZoneT1 zone = ZoneT1.Abords;
        [Tooltip("Vide = premier DirecteurAudioT1 de la scene.")]
        public DirecteurAudioT1 directeur;
        [Tooltip("Seul le joueur change la musique (pas les PNJ/monstres). " +
                 "Identifier le joueur par ce transform si assigne.")]
        public Transform joueur;

        void Awake()
        {
            var collider = GetComponent<Collider>();
            if (collider != null) collider.isTrigger = true;
            if (directeur == null)
                directeur = FindFirstObjectByType<DirecteurAudioT1>();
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
