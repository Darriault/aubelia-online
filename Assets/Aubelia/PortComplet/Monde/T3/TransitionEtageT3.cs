// Aubelia Online — T3 Monde : transition d'étage des Mines (hook, 2026-12-15).
//
// Posé par le builder T3 sur chaque ancrage portail (avec PointAncrageMonde) :
// Crypte -> étage 1, échelles haut/bas entre étages et entre tranches,
// ascenseurs des paliers sûrs (x5) et des galeries profondes (x9).
// Gates : "boss:mines_10" (descente verrouillée tant que le boss de tranche
// vit, règle Godot), "enigme:leviers_e7", "palier:mines" (ascenseur).
// Le changement de scène, le spawn et la sauvegarde appartiennent au lot
// intégration T3 : chargerSceneAutomatiquement reste FAUX par défaut, on
// émet l'événement. Sans vérificateur branché, un gate non vide REFUSE
// (jamais ouvert en silence). Aucun son par code : refus = ui_erreur réel.
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.Audio;
using Aubelia.PortComplet.Gameplay.T1Combat;

namespace Aubelia.PortComplet.Monde.T3
{
    public sealed class TransitionEtageT3 : MonoBehaviour
    {
        [Header("Graphe (DonneesMinesT3)")]
        public int etageSource;
        public int etageCible; // 0 = hors Mines (Crypte)
        public string zoneCible = "mines";
        public string spawnCible = "";
        public string gate = "";
        [TextArea] public string messageRefus = "";

        [Header("Intégration (lot système)")]
        [Tooltip("Faux par défaut : émet l'événement seulement. À activer " +
                 "par l'intégration quand joueur + sauvegarde sont branchés.")]
        public bool chargerSceneAutomatiquement = false;
        public float delaiAntiRebond = 2f;

        /// <summary>Transition acceptée : l'intégration charge la scène de
        /// la tranche cible et pose le joueur sur spawnCible.</summary>
        public static event Action<TransitionEtageT3> OnTransitionDemandee;
        /// <summary>Gate refusé : le lot quêtes affiche messageRefus.</summary>
        public static event Action<TransitionEtageT3> OnGateRefusee;
        /// <summary>Vérificateur de gate branché par le lot quêtes/sauvegarde
        /// ("boss:mines_10", "enigme:leviers_e7", "palier:mines").</summary>
        public static Func<string, bool> VerificateurGate;

        float _dernierDeclenchement = -100f;

        void OnTriggerEnter(Collider autre)
        {
            if (!EstJoueur(autre)) return;
            Demander();
        }

        void OnTriggerStay(Collider autre)
        {
            if (!EstJoueur(autre) || !string.IsNullOrEmpty(gate))
                return;
            Demander();
        }

        static bool EstJoueur(Collider autre) =>
            autre.CompareTag("Player")
            || autre.GetComponentInParent<JoueurT1>() != null;

        /// <summary>Point d'entrée aussi pour l'interaction (touche E du
        /// lot système) : échelles et ascenseurs demandent une action.</summary>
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
                    Debug.Log("[T3] Passage fermé étage " + etageSource +
                              " -> " + zoneCible + "/" + spawnCible +
                              " (gate " + gate + ") : " + messageRefus);
                    if (OnGateRefusee != null) OnGateRefusee(this);
                    return false;
                }
            }

            Debug.Log("[T3] Transition étage " + etageSource + " -> " +
                      zoneCible + " étage " + etageCible +
                      " (spawn " + spawnCible + ")");
            if (OnTransitionDemandee != null) OnTransitionDemandee(this);

            if (chargerSceneAutomatiquement)
            {
                string scene = zoneCible == "crypte"
                    ? "T2Crypte"
                    : DonneesMinesT3.NomScenePourEtage(etageCible);
                SceneManager.LoadScene(scene);
            }
            return true;
        }
    }
}
