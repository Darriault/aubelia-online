using Aubelia.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aubelia.Quetes
{
    /// <summary>
    /// Démo autonome de la trame : poser sur un GameObject vide, Play.
    /// HUD de suivi + dialogues courts + déblocages journalisés.
    /// Touches de test (prototype seulement) :
    ///   F6 = simuler +1 sur le premier objectif non terminé (combat/objet/personnage)
    ///   F7 = simuler le choix en attente (classe Écuyer, élément Braise, évolution)
    ///   F8 = niveau +1        F10 = réinitialiser la progression de quêtes
    /// En jeu réel, remplacer F6/F7 par les appels Report()/Choose() des systèmes concernés.
    /// </summary>
    public class QuestDemoBootstrap : MonoBehaviour
    {
        QuestRuntime _runtime;

        void Start()
        {
            var hud = gameObject.AddComponent<QuestHud>();
            var dialogue = gameObject.AddComponent<QuestDialogueUi>();
            _runtime = gameObject.AddComponent<QuestRuntime>();
            _runtime.Hud = hud;
            _runtime.Dialogue = dialogue;
            _runtime.OnQuestStarted += q =>
                Debug.Log($"[Aubelia] Quête niv.{q.niveau} « {q.titre} » — {q.lieuDepart} → {q.lieuFin}");
            _runtime.OnQuestCompleted += q =>
                Debug.Log($"[Aubelia] Terminée « {q.titre} » : +{q.xp} XP, +{q.or} or" +
                          (string.IsNullOrEmpty(q.recompenseObjet) ? "" : $", objet {q.recompenseObjet}") +
                          $" | {q.accroche}");
            _runtime.OnUnlock += (u, valeur) =>
                Debug.Log($"[Aubelia] DÉBLOCAGE : {u}" + (string.IsNullOrEmpty(valeur) ? "" : $" = {valeur}"));
            // Le runtime démarre sa première quête dans son Start ; si l'ordre d'exécution
            // l'a fait passer avant ce branchement, le HUD/dialogue restent branchés pour la suite.
        }

        void Update()
        {
            if (_runtime == null) return;
            if (UiFactory.KeyPressed(Key.F8))
            {
                _runtime.SetLevel(_runtime.PlayerLevel + 1);
                Debug.Log($"[Aubelia] Niveau {_runtime.PlayerLevel}");
            }
            if (UiFactory.KeyPressed(Key.F10)) _runtime.ResetProgress();
            var q = _runtime.Current;
            if (q == null) return;
            if (UiFactory.KeyPressed(Key.F6))
                for (int i = 0; i < q.objectifs.Length; i++)
                {
                    var o = q.objectifs[i];
                    if (o.Type != QuestObjectiveType.Choix && _runtime.ProgressOf(i) < o.quantite)
                    { _runtime.Report(o.Type, o.cibleId); break; }
                }
            if (UiFactory.KeyPressed(Key.F7))
                for (int i = 0; i < q.objectifs.Length; i++)
                {
                    var o = q.objectifs[i];
                    if (o.Type == QuestObjectiveType.Choix && _runtime.ProgressOf(i) < o.quantite)
                    {
                        _runtime.Choose(o.cibleId, o.cibleId switch
                        {
                            "classe" => "Ecuyer",
                            "element" => "Braise",
                            _ => "Evolution1"
                        });
                        break;
                    }
                }
        }
    }
}
