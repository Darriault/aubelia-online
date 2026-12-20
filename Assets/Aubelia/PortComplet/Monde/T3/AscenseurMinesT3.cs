// Aubelia Online — T3 Monde : ascenseur des Mines (hook, 2026-12-15).
//
// Godot : paliers sûrs 5/15/25/35/45 avec ascenseur vers la surface,
// ascenseurs des galeries profondes 9/19/29/39/49, mort dans les Mines =
// retour au dernier palier sûr atteint. Ici seulement le hook : destinations
// possibles (surface + paliers débloqués, vérifiés par le lot sauvegarde),
// événement pour l'intégration qui charge la scène et pose le joueur.
// Aucune animation/son par code : plateforme et cage en supports texturés
// posés par le builder, sons réels au lot audio.
using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Audio;

namespace Aubelia.PortComplet.Monde.T3
{
    public sealed class AscenseurMinesT3 : MonoBehaviour
    {
        public int etageSource = 5;

        /// <summary>Destination demandée (0 = surface/Crypte, sinon palier
        /// sûr) : l'intégration effectue le voyage.</summary>
        public static event Action<int, int> OnVoyageDemande;
        /// <summary>Palier débloqué ? Branché par le lot sauvegarde
        /// (mines_safe_landings Godot). Sans branchement : seul le palier
        /// de la tranche courante et la surface sont offerts.</summary>
        public static Func<int, bool> PalierDebloque;

        /// <summary>Destinations offertes depuis cet ascenseur.</summary>
        public List<int> Destinations()
        {
            var destinations = new List<int> { 0 }; // surface (Crypte)
            foreach (var tranche in DonneesMinesT3.Tranches)
            {
                int palier = tranche.PalierSur;
                if (palier == etageSource) continue;
                bool debloque = PalierDebloque != null
                    ? PalierDebloque(palier)
                    : palier < etageSource;
                if (debloque) destinations.Add(palier);
            }
            return destinations;
        }

        public bool DemanderVoyage(int destination)
        {
            if (!Destinations().Contains(destination))
            {
                AubeliaAudio.Ui("ui_erreur", 0.7f);
                Debug.Log("[T3] Ascenseur étage " + etageSource +
                          " : destination " + destination + " verrouillée " +
                          "(palier sûr pas encore atteint).");
                return false;
            }
            AubeliaAudio.Ui("ui_confirmation", 0.7f);
            Debug.Log("[T3] Ascenseur étage " + etageSource + " -> " +
                      (destination == 0 ? "surface (Crypte)"
                                        : "palier sûr " + destination));
            if (OnVoyageDemande != null) OnVoyageDemande(etageSource, destination);
            return true;
        }
    }
}
