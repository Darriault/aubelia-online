using System;
using System.Collections.Generic;
using Aubelia.UI;
using UnityEngine;

namespace Aubelia.Quetes
{
    /// <summary>
    /// Moteur de la trame « La première minute volée » (prototype Unity).
    /// PROTOTYPE DÉMO seulement (QuestDemoBootstrap) : fin automatique
    /// sur place. Le jeu réel utilise les chaînes T1-T5 avec retour
    /// au donneur (Dave, 2026-12-19) — ne pas brancher ceci en jeu.
    ///
    /// Branchement gameplay (une ligne par système) :
    ///   mort d'un monstre  -> Report(QuestObjectiveType.Combat, "slime_ombre")
    ///   objet ramassé      -> Report(QuestObjectiveType.Objet, "carnet_noe")
    ///   PNJ rejoint        -> Report(QuestObjectiveType.Personnage, "noe_pont")
    ///   choix de classe    -> Choose("classe", "Ecuyer")   (idem "element", "evolution")
    ///   niveau du joueur   -> SetLevel(n)  (débloque la quête suivante si le niveau est atteint)
    /// Récompenses/déblocages : écouter OnUnlock / OnQuestCompleted (XP, or, objet dans QuestData).
    /// HUD : assigner un QuestHud, le suivi se met à jour tout seul.
    /// </summary>
    public class QuestRuntime : MonoBehaviour
    {
        public QuestHud Hud;
        public QuestDialogueUi Dialogue;

        public event Action<QuestData> OnQuestStarted;
        public event Action<QuestData> OnQuestCompleted;
        public event Action<QuestUnlock, string> OnUnlock; // déblocage + valeur choisie (classe/élément/évolution)
        public event Action<string[]> OnDialogue;          // lignes courtes à afficher

        public QuestData Current { get; private set; }
        public int PlayerLevel { get; private set; } = 1;
        public HashSet<QuestUnlock> Unlocks { get; } = new();
        public Dictionary<string, string> Choices { get; } = new();

        QuestData[] _quests = Array.Empty<QuestData>();
        int _index;
        int[] _progress = Array.Empty<int>();
        bool _waitingLevel;

        const string SaveKey = "aubelia_quetes_v1";

        [Serializable]
        class SaveData
        {
            public int index, level;
            public int[] progress;
            public string[] unlocks, choiceKeys, choiceValues;
        }

        void Awake()
        {
            _quests = QuestCatalog.Load().quetes;
            LoadSave();
        }

        void Start() => TryStartCurrent();

        /// <summary>Le système de niveau appelle ceci ; une quête en attente démarre dès que le niveau suffit.</summary>
        public void SetLevel(int level)
        {
            PlayerLevel = Mathf.Max(1, level);
            if (_waitingLevel) TryStartCurrent();
            Save();
        }

        public bool IsUnlocked(QuestUnlock u) => Unlocks.Contains(u);

        /// <summary>Progression de l'objectif i de la quête active (0 si aucun).</summary>
        public int ProgressOf(int i) => _progress.Length > i ? _progress[i] : 0;

        void TryStartCurrent()
        {
            if (Current != null || _index >= _quests.Length) return;
            var q = _quests[_index];
            if (PlayerLevel < q.niveau)
            {
                _waitingLevel = true;
                PushHud(q, $"Atteindre le niveau {q.niveau}");
                return;
            }
            _waitingLevel = false;
            Current = q;
            if (_progress.Length != q.objectifs.Length) _progress = new int[q.objectifs.Length];
            OnQuestStarted?.Invoke(q);
            ShowDialogue(q.dialogueIntro);
            PushHud(q, null);
            Save();
        }

        /// <summary>Rapporte un progrès de gameplay. Ignore tout ce qui ne concerne pas la quête active.</summary>
        public void Report(QuestObjectiveType type, string cibleId, int amount = 1)
        {
            if (Current == null || amount <= 0) return;
            bool changed = false;
            for (int i = 0; i < Current.objectifs.Length; i++)
            {
                var o = Current.objectifs[i];
                if (o.Type != type || o.cibleId != cibleId) continue;
                if (_progress[i] >= o.quantite) continue;
                _progress[i] = Mathf.Min(o.quantite, _progress[i] + amount);
                changed = true;
                Hud?.NotifyProgress(Current.titre, o.label, _progress[i]);
            }
            if (!changed) return;
            PushHud(Current, null);
            if (AllDone()) CompleteCurrent();
            else Save();
        }

        /// <summary>Choix structurant : "classe" (Ecuyer/Chasseur/Runiste/Pelerin), "element" (Braise/Rosee/Brume/Pierre), "evolution".</summary>
        public void Choose(string cibleId, string valeur)
        {
            Choices[cibleId] = valeur;
            Report(QuestObjectiveType.Choix, cibleId);
        }

        bool AllDone()
        {
            for (int i = 0; i < Current.objectifs.Length; i++)
                if (_progress[i] < Current.objectifs[i].quantite) return false;
            return true;
        }

        void CompleteCurrent()
        {
            var q = Current;
            Current = null;
            _index++;
            _progress = Array.Empty<int>();
            ShowDialogue(q.dialogueFin);
            if (q.Deblocage != QuestUnlock.Aucun)
            {
                Unlocks.Add(q.Deblocage);
                string valeur = q.Deblocage switch
                {
                    QuestUnlock.Classe => Choices.GetValueOrDefault("classe", ""),
                    QuestUnlock.Elements => Choices.GetValueOrDefault("element", ""),
                    QuestUnlock.Evolution => Choices.GetValueOrDefault("evolution", ""),
                    _ => ""
                };
                OnUnlock?.Invoke(q.Deblocage, valeur);
            }
            OnQuestCompleted?.Invoke(q);
            Save();
            TryStartCurrent(); // la suivante commence ici même, dialogue d'ouverture enchaîné
        }

        void ShowDialogue(string[] lignes)
        {
            if (lignes == null || lignes.Length == 0) return;
            OnDialogue?.Invoke(lignes);
            Dialogue?.Show(lignes);
        }

        void PushHud(QuestData q, string objectifAttente)
        {
            if (Hud == null) return;
            var tracked = new TrackedQuest(q.titre, $"{q.chapitre} — {q.lieuFin}");
            if (objectifAttente != null)
            {
                tracked.objectives.Add(new QuestObjective(objectifAttente, PlayerLevel, q.niveau));
            }
            else
            {
                for (int i = 0; i < q.objectifs.Length; i++)
                    tracked.objectives.Add(new QuestObjective(
                        q.objectifs[i].label, _progress.Length > i ? _progress[i] : 0, q.objectifs[i].quantite));
            }
            Hud.SetQuests(new[] { tracked });
        }

        void Save()
        {
            var data = new SaveData
            {
                index = _index,
                level = PlayerLevel,
                progress = _progress,
                unlocks = new List<QuestUnlock>(Unlocks).ConvertAll(u => u.ToString()).ToArray(),
                choiceKeys = new List<string>(Choices.Keys).ToArray(),
                choiceValues = new List<string>(Choices.Values).ToArray(),
            };
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        void LoadSave()
        {
            if (!PlayerPrefs.HasKey(SaveKey)) return;
            var data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
            if (data == null) return;
            _index = Mathf.Clamp(data.index, 0, _quests.Length);
            PlayerLevel = Mathf.Max(1, data.level);
            _progress = data.progress ?? Array.Empty<int>();
            foreach (var u in data.unlocks ?? Array.Empty<string>())
                if (Enum.TryParse(u, out QuestUnlock parsed)) Unlocks.Add(parsed);
            var keys = data.choiceKeys ?? Array.Empty<string>();
            var values = data.choiceValues ?? Array.Empty<string>();
            for (int i = 0; i < Mathf.Min(keys.Length, values.Length); i++) Choices[keys[i]] = values[i];
        }

        /// <summary>Repartir de zéro (nouveau personnage).</summary>
        public void ResetProgress()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            _index = 0; PlayerLevel = 1; Current = null;
            _progress = Array.Empty<int>();
            Unlocks.Clear(); Choices.Clear();
            TryStartCurrent();
        }
    }
}
