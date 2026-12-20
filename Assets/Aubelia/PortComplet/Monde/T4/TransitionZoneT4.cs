// Aubelia Online — T4 Monde élémentaire : transition de zone (hook).
// Même contrat que TransitionZoneT2, graphe T4 (18 cartes + retour
// forêt T2). Gate "flag:element_env_<zone>_<kind>" : la sortie
// suivante exige le flag de la gate d'accordage ouverte (Godot :
// exit.requires_flag, aucun contournement silencieux). Sans
// vérificateur branché par l'intégration, un gate non vide REFUSE.
// chargerSceneAutomatiquement reste FAUX jusqu'à l'intégration T4
// (joueur + sauvegarde branchés) : T1 attend le verdict de Dave.
using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.Audio;
using Aubelia.PortComplet.Gameplay.T1Combat;

namespace Aubelia.PortComplet.Monde.T4
{
    public sealed class TransitionZoneT4 : MonoBehaviour
    {
        [Header("Graphe (DonneesMondeT4)")]
        public string zoneSource;
        public string zoneCible;
        public string spawnCible;
        public string gate = "";
        [TextArea] public string messageRefus = "";

        [Header("Intégration (lot système)")]
        public bool chargerSceneAutomatiquement = false;
        public float delaiAntiRebond = 2f;

        public static event Action<TransitionZoneT4> OnTransitionDemandee;
        public static event Action<TransitionZoneT4> OnGateRefusee;
        /// <summary>Vérificateur branché par l'intégration (flags/quêtes).
        /// Reçoit "flag:element_env_..." ; sans vérificateur, refus nommé.</summary>
        public static Func<string, bool> VerificateurGate;

        float _dernierDeclenchement = -100f;
        float _dernierEssaiStay = -100f;
        int _essaisStay;

        void OnTriggerEnter(Collider autre)
        {
            if (!EstJoueur(autre)) return;
            _essaisStay = 0;
            Demander();
        }

        void OnTriggerStay(Collider autre)
        {
            if (!EstJoueur(autre)) return;
            // V11 : retry BORNÉ dans le trigger (gate ouverte
            // pendant qu'on est dedans, pont pas encore
            // initialisé à l'entrée) — 1 essai/s, 8 max, et en
            // silence : le toast de refus vient de l'Enter,
            // jamais en boucle pendant qu'on reste dans le
            // défilé.
            if (Time.time - _dernierEssaiStay < 1f) return;
            if (_essaisStay >= 8) return;
            _dernierEssaiStay = Time.time;
            _essaisStay++;
            Demander(silencieux: true);
        }

        void OnTriggerExit(Collider autre)
        {
            if (EstJoueur(autre)) _essaisStay = 0;
        }

        static bool EstJoueur(Collider autre) =>
            autre.CompareTag("Player")
            || autre.GetComponentInParent<JoueurT1>() != null;

        public bool Demander(bool silencieux = false)
        {
            if (Time.time - _dernierDeclenchement < delaiAntiRebond) return false;

            if (!string.IsNullOrEmpty(gate))
            {
                bool ouvert = VerificateurGate != null && VerificateurGate(gate);
                if (!ouvert)
                {
                    if (!silencieux)
                    {
                        _dernierDeclenchement = Time.time;
                        AubeliaAudio.Ui("ui_erreur", 0.7f);
                        Debug.Log("[T4] Passage fermé " + zoneSource + " -> " + zoneCible +
                                  " (gate " + gate + ") : " + messageRefus);
                        if (OnGateRefusee != null) OnGateRefusee(this);
                    }
                    return false;
                }
            }
            _dernierDeclenchement = Time.time;

            Debug.Log("[T4] Transition " + zoneSource + " -> " + zoneCible +
                      " (spawn " + spawnCible + ")");
            if (OnTransitionDemandee != null) OnTransitionDemandee(this);

            if (chargerSceneAutomatiquement)
            {
                string scene = DonneesMondeT4.ScenePourZone(zoneCible);
                if (string.IsNullOrEmpty(scene))
                {
                    Debug.LogWarning("[T4] Zone " + zoneCible +
                                     " hors graphe T4 : transition en attente.");
                    return false;
                }
                SceneManager.LoadScene(scene);
            }
            return true;
        }
    }
}
