using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Aubelia.UI
{
    [Serializable]
    public class QuestObjective
    {
        public string label;
        public int current, target = 1;
        public bool Done => current >= target;
        public QuestObjective(string label, int current, int target)
        { this.label = label; this.current = current; this.target = target; }
    }

    [Serializable]
    public class TrackedQuest
    {
        public string title, zone;
        public List<QuestObjective> objectives = new();
        public float distanceMeters = -1f; // -1 = inconnu
        // Guidage boussole/flèche (Dave, 2026-12-19) : cible
        // réelle de la prochaine étape (donneur à rencontrer ou
        // premier objectif non terminé). Le HUD de guidage
        // résout cet id dans la scène courante ; aucun point
        // inventé si la cible est dans une autre scène.
        public string guidanceQuestId = "";
        public string guidanceTargetId = "";
        public string guidanceLabel = "";
        public bool guidanceIsGiver;
        public bool guidanceReady; // prête à rendre : ? doré, pas !
        public int guidancePriority = 1; // 0 = sélectionnée au livre
        public bool AllDone => objectives.TrueForAll(o => o.Done);
        public TrackedQuest(string title, string zone) { this.title = title; this.zone = zone; }
    }

    /// <summary>
    /// HUD de suivi de quetes (style WoW, couleurs Aubelia contraste
    /// doux, fond panel_background peint du kit Godot) : panneau a
    /// droite SOUS la minimap, exactement la meme largeur (260) et
    /// les memes bords gauche/droit qu'elle, texte centre, objectifs
    /// avec progression, distance reelle quand fournie, coche quand
    /// termine, toast title_bar discret. Masque si aucune quete
    /// suivie (centre/droite degages, principe ESO/GW2), repli en
    /// en-tete seul. Touche J = replier/deplier (raccourci existant
    /// preserve). Brancher : SetQuests(...), NotifyProgress(...).
    /// </summary>
    public class QuestHud : MonoBehaviour
    {
        public int MaxTracked = 5; // coherent avec SuiviMax des chaines
        readonly List<TrackedQuest> _quests = new();
        RectTransform _panel;
        GameObject _panelGo;
        Text _body, _header;
        GameObject _toast;
        Text _toastText;
        float _toastUntil;
        bool _collapsed;

        /// <summary>Quêtes suivies courantes, lues par le guidage
        /// boussole/flèche du HUD combat.</summary>
        public IReadOnlyList<TrackedQuest> QuetesSuivies => _quests;

        public void SetQuests(IEnumerable<TrackedQuest> quests)
        {
            _quests.Clear(); _quests.AddRange(quests);
            Refresh();
        }

        /// <summary>Met a jour un objectif et affiche un toast doux (pas de flash).</summary>
        public void NotifyProgress(string questTitle, string objectiveLabel, int current)
        {
            var q = _quests.Find(x => x.title == questTitle);
            var o = q?.objectives.Find(x => x.label == objectiveLabel);
            if (o == null) return;
            o.current = current;
            Refresh();
            ShowToast(o.Done ? $"Objectif terminé : {o.label}" : $"{o.label} ({o.current}/{o.target})");
        }

        void Awake()
        {
            Build();
            ReglagesAubelia.InterfaceChangee += Refresh;
        }

        void OnDestroy() =>
            ReglagesAubelia.InterfaceChangee -= Refresh;

        float _hauteurCanvasVue;
        void Update()
        {
            // Échelle d'interface / Game view changée en cours de
            // partie : recalculer le plafond du tracker.
            var parent = _panel != null
                ? _panel.parent as RectTransform : null;
            if (parent != null && _quests.Count > 0
                && Mathf.Abs(parent.rect.height
                    - _hauteurCanvasVue) > 1f)
            {
                _hauteurCanvasVue = parent.rect.height;
                Refresh();
            }
            if (UiFactory.KeyPressed(Key.J)) { _collapsed = !_collapsed; Refresh(); }
            if (_toast != null && _toast.activeSelf && Time.unscaledTime > _toastUntil)
                _toast.SetActive(false);
        }

        void Build()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaQuestCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            CarteAubeliaCommune.ConfigurerEchelleHud(scaler);

            // Dave 2026-12-19 : meme largeur que la minimap.
            // Cadre minimap T1-T4 : -284..-24 (260 de large),
            // bas a -366 ; tracker aligne sur les deux bords,
            // haut a -382 (16 de respiration), texte centre.
            // Police reduite avant tout debordement (regle Dave).
            var bg = CarteAubeliaCommune.FondPanneauHud(
                canvasGo.transform, new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-284, -446), new Vector2(-24, -382));
            if (bg.sprite != null)
                bg.color = new Color(0.92f, 0.84f, 0.68f, 0.98f);
            _panel = bg.rectTransform;
            _panelGo = bg.gameObject;

            var bandeau = CarteAubeliaCommune.ImageHud(bg.transform,
                "title_bar", new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(10, -58), new Vector2(-10, -10),
                bordure: 36f);
            if (bandeau.sprite != null)
                bandeau.color = new Color(1f, 0.92f, 0.76f, 0.88f);

            // Dave 2026-12-19 : tracker de droite, texte centre
            // dans son cadre, meme largeur que la minimap.
            // Pas d'icone a gauche : a 260 de large elle
            // chevauchait le titre centre (zoom QA 17 h 14).
            _header = UiFactory.Label(bg.transform,
                "QUÊTES SUIVIES  (J)", 16, AubeliaPalette.GoldBright,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(28, -52), new Vector2(-28, -12),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.ContenirUneLigne(_header, 12);
            _body = UiFactory.Label(bg.transform, "", 14, AubeliaPalette.Cream,
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(28, 18), new Vector2(-28, -68),
                TextAnchor.UpperCenter);
            _body.supportRichText = true;
            _body.lineSpacing = 0.96f;
            // Anti-depassement : wrap centre dans les marges,
            // puis police reduite (14 -> 11) avant troncature
            // quand le plafond d'ecran borne la hauteur.
            UiFactory.Contenir(_body, 11);

            // Toast centre-bas sur bandeau title_bar peint, au-dessus
            // du dialogue PNJ (196..364) : à 204 il le recouvrait.
            var toastBg = CarteAubeliaCommune.ImageHud(
                canvasGo.transform, "title_bar",
                new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(-310, 374), new Vector2(310, 432),
                bordure: 55f);
            if (toastBg.sprite != null)
                toastBg.color = new Color(1f, 0.93f, 0.84f, 0.94f);
            _toast = toastBg.gameObject;
            // Inset 64 : la title_bar peinte a ses ornements
            // d'extremite, l'ancien 16 posait le texte dessus.
            _toastText = UiFactory.Label(toastBg.transform, "", 21, AubeliaPalette.Cream,
                Vector2.zero, Vector2.one, new Vector2(72, 4), new Vector2(-72, -4), TextAnchor.MiddleCenter);
            UiFactory.Contenir(_toastText, 17);
            _toast.SetActive(false);
        }

        void Refresh()
        {
            if (_body == null) return;
            // Aucune quete suivie ou suivi masqué dans les
            // paramètres Interface : panneau masqué.
            bool montrer = _quests.Count > 0
                && ReglagesAubelia.SuiviQuetesVisible;
            if (_panelGo != null && _panelGo.activeSelf != montrer)
                _panelGo.SetActive(montrer);
            if (_quests.Count == 0) return;
            _header.text = "QUÊTES SUIVIES  " +
                Mathf.Min(_quests.Count, MaxTracked) + "/" + MaxTracked +
                (_collapsed ? "  (J : déplier)" : "  (J)");
            if (_collapsed)
            {
                _body.text = "";
                _panel.offsetMin = new Vector2(-284, -446);
                return;
            }
            var lines = new List<string>();
            int shown = 0;
            foreach (var q in _quests)
            {
                if (shown++ >= MaxTracked) break;
                string dist = q.distanceMeters >= 0 ? $"  <color=#CBBFA6>{q.distanceMeters:0} m</color>" : "";
                lines.Add($"<size=15><color=#E3C078><b>{q.title}</b></color></size>{dist}");
                if (!string.IsNullOrEmpty(q.zone))
                    lines.Add($"<color=#CBBFA6>{q.zone}</color>");
                foreach (var o in q.objectives)
                {
                    lines.Add(o.Done
                        ? $"<color=#9DBE7A>[x] {o.label} ({o.target}/{o.target})</color>"
                        : $"• {o.label} <color=#E3C078>({o.current}/{o.target})</color>");
                }
                lines.Add("");
            }
            _body.text = string.Join("\n", lines);
            // Hauteur selon le wrap REEL (avant : lignes logiques
            // x27, un titre/objectif long wrappe debordait sous le
            // panneau, Dave 2026-12-17). preferredHeight tient
            // compte de la largeur du corps (204, tracker 260) ;
            // Truncate de UiFactory contient le reste.
            // Plafond aussi borné par le bas de l'écran : à
            // échelle 1,30 (canvas ~831 de haut), 382+540 sortait
            // sous l'écran. Marge basse 24, jamais sous 180.
            var parent = _panel.parent as RectTransform;
            float plafond = parent != null
                ? Mathf.Clamp(parent.rect.height - 382f - 24f,
                              180f, 680f)
                : 680f;
            float h = Mathf.Min(88f + _body.preferredHeight, plafond);
            _panel.offsetMin = new Vector2(-284, -382f - h);
        }

        void ShowToast(string msg)
        {
            _toastText.text = msg;
            _toast.SetActive(true);
            _toastUntil = Time.unscaledTime + 3.2f;
        }
    }
}
