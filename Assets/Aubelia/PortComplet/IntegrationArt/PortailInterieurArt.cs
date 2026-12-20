// Aubelia Online — Intégration art (2026-12-15, local). Voir
// PortailsInterieursArt.cs pour la couture complète.
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;

namespace Aubelia.PortComplet.IntegrationArt
{
    /// <summary>Trigger de portail intérieur : le joueur (JoueurT1,
    /// tag Player pas garanti en ville/intérieur) qui entre charge
    /// la scène cible. Anti-rebond + spawns hors triggers des deux
    /// côtés : pas d'aller-retour en boucle.</summary>
    public sealed class PortailInterieurArt : MonoBehaviour
    {
        public string zoneSource;
        public string zoneCible;
        public string spawnCible;

        void OnTriggerEnter(Collider autre)
        {
            if (!autre.CompareTag("Player")
                && autre.GetComponentInParent<JoueurT1>() == null)
                return;
            // Sauvegarde avant de quitter (meme contrat que les
            // transitions T2) : zone/position courantes, l'arrivee
            // repose le spawn cible par-dessus.
            var assembleur = FindFirstObjectByType<AssembleurT1>();
            if (assembleur != null && assembleur.Coordinateur != null)
                assembleur.Coordinateur.Sauver();
            PortailsInterieursArt.DemanderChargement(zoneCible,
                                                     spawnCible);
        }
    }
}
