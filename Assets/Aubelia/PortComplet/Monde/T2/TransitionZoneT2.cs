// Aubelia Online — T2 Monde : transition de zone (hook, 2026-12-15).
//
// Posé par les builders T2 sur chaque ancrage portail (avec PointAncrageMonde).
// Le changement de scène et le repositionnement du joueur appartiennent au
// lot système/intégration : ici on détecte l'entrée, on vérifie le gate via
// un délégué branché par le lot quêtes (quete:araignee_canopees,
// objet:cle_brume, accordage:glace, tranche:T3), et on émet l'événement.
// chargerSceneAutomatiquement reste FAUX par défaut : charger une scène T2
// sans joueur/sauvegarde branchés casserait la boucle T1 validée en attente
// du verdict de Dave. L'intégration T2 l'activera (ou écoutera l'événement)
// quand spawn + sauvegarde seront branchés. Aucun son par code : refus =
// ui_erreur réel existant.
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.Audio;
using Aubelia.PortComplet.Gameplay.T1Combat;

namespace Aubelia.PortComplet.Monde.T2
{
    public sealed class TransitionZoneT2 : MonoBehaviour
    {
        [Header("Graphe (DonneesAncragesT2)")]
        public string zoneSource;
        public string zoneCible;
        public string spawnCible;
        public string gate = "";
        [TextArea] public string messageRefus = "";

        [Header("Intégration (lot système)")]
        [Tooltip("Faux par défaut : émet l'événement seulement. À activer par " +
                 "l'intégration quand joueur + sauvegarde sont branchés.")]
        public bool chargerSceneAutomatiquement = false;
        public float delaiAntiRebond = 2f;

        /// <summary>Transition acceptée (gate OK) : l'intégration charge la
        /// scène cible et pose le joueur sur spawnCible.</summary>
        public static event Action<TransitionZoneT2> OnTransitionDemandee;
        /// <summary>Gate refusé : le lot quêtes affiche messageRefus.</summary>
        public static event Action<TransitionZoneT2> OnGateRefusee;
        /// <summary>Vérificateur de gate branché par le lot quêtes/sauvegarde.
        /// Reçoit la chaîne gate ("quete:...", "objet:...", "accordage:...",
        /// "tranche:..."), retourne vrai si le passage est ouvert. Sans
        /// vérificateur branché, un gate non vide REFUSE (jamais ouvert en
        /// silence) ; un gate vide passe toujours.</summary>
        public static Func<string, bool> VerificateurGate;

        float _dernierDeclenchement = -100f;

        void OnTriggerEnter(Collider autre)
        {
            if (!EstJoueur(autre)) return;
            Demander();
        }

        // Filet : si le pont d'integration n'etait pas encore
        // initialise a l'entree (scene rechargee, systemes poses
        // au runtime), rester dans le cercle reessaie au lieu de
        // laisser un teleporteur mort. Gates fermees exclues :
        // pas de message de refus en boucle en restant dedans.
        void OnTriggerStay(Collider autre)
        {
            if (!EstJoueur(autre) || !string.IsNullOrEmpty(gate))
                return;
            Demander();
        }

        static bool EstJoueur(Collider autre) =>
            autre.CompareTag("Player")
            || autre.GetComponentInParent<JoueurT1>() != null;

        /// <summary>Point d'entrée aussi pour l'interaction (touche E du lot
        /// système) sur les portes qui demandent une action explicite.</summary>
        public bool Demander()
        {
            if (Time.time - _dernierDeclenchement < delaiAntiRebond) return false;
            _dernierDeclenchement = Time.time;

            if (!string.IsNullOrEmpty(gate))
            {
                bool ouvert = VerificateurGate != null && VerificateurGate(gate);
                if (!ouvert)
                {
                    AubeliaAudio.Ui("ui_erreur", 0.7f);
                    Debug.Log("[T2] Passage fermé " + zoneSource + " -> " + zoneCible +
                              " (gate " + gate + ") : " + messageRefus);
                    if (OnGateRefusee != null) OnGateRefusee(this);
                    return false;
                }
            }

            Debug.Log("[T2] Transition " + zoneSource + " -> " + zoneCible +
                      " (spawn " + spawnCible + ")");
            if (OnTransitionDemandee != null) OnTransitionDemandee(this);

            if (chargerSceneAutomatiquement)
            {
                string scene = DonneesAncragesT2.ScenePourZone(zoneCible);
                if (string.IsNullOrEmpty(scene))
                {
                    // Mines T3 / élémentaire T4 : jamais un chargement cassé.
                    Debug.LogWarning("[T2] Zone " + zoneCible + " pas encore " +
                                     "construite (tranche future) : transition en attente.");
                    return false;
                }
                SceneManager.LoadScene(scene);
            }
            return true;
        }
    }
}
