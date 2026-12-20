using System.Collections.Generic;
using Aubelia.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Aubelia.Quetes
{
    /// <summary>
    /// Bandeau de dialogue court, habillé du kit peint Godot porté
    /// (audit A 2026-12-17 : panel_background obsidienne/or en
    /// 9-slice, icône menu_quetes, repli aplat charbon chaud si
    /// asset absent) et fidèle à la boîte Godot (hud.gd) : nom du
    /// locuteur doré au-dessus du texte crème doux, une ligne à la
    /// fois, bas d'écran, Espace/clic sur le bandeau pour avancer,
    /// Échap pour fermer, compteur de lignes discret. Jamais un mur
    /// de texte : la trame garantit 2 lignes max à l'ouverture, 1 à
    /// la fin. Le locuteur est lu dans la ligne quand elle porte le
    /// préfixe Godot « Nom : … » (dialogueIntro/Fin), ou fourni par
    /// Show(lignes, locuteur) ; sinon aucun nom inventé.
    /// Lignes spéciales lisibles d'un coup d'œil (WoW/ESO) :
    /// récompense (« +100 XP », « Récompense… ») en or, rappel
    /// d'objectif (« Objectif… », progression « (2/5) ») en crème
    /// atténué — le texte parlé reste crème plein.
    /// </summary>
    public class QuestDialogueUi : MonoBehaviour
    {
        readonly Queue<string> _lines = new();
        GameObject _panel;
        Text _text, _locuteur, _compteur, _invite;
        string _locuteurForce = "";
        int _total, _vues;
        bool _built;

        public bool IsShowing => _panel != null && _panel.activeSelf;

        public void Show(IEnumerable<string> lignes)
            => Show(lignes, "");

        public void Show(IEnumerable<string> lignes, string locuteur)
        {
            if (!string.IsNullOrWhiteSpace(locuteur))
                _locuteurForce = locuteur.Trim();
            int ajoutees = 0;
            foreach (var l in lignes)
                if (!string.IsNullOrWhiteSpace(l))
                { _lines.Enqueue(l.Trim()); ajoutees++; }
            if (ajoutees == 0) return;
            if (!_built) Build();
            if (!IsShowing)
            { _total = ajoutees; _vues = 0; Next(); }
            else _total += ajoutees;
        }

        void Update()
        {
            if (!IsShowing) return;
            if (UiFactory.EscapeFerme()) { Fermer(); return; }
            // Clic seulement SUR le bandeau (avant : tout clic gauche
            // avancait le dialogue, y compris un clic d'attaque ou de
            // fenetre, audit sorts P2-4).
            bool clicBandeau = false;
            if (Mouse.current != null
                && Mouse.current.leftButton.wasPressedThisFrame)
            {
                var rt = _panel.GetComponent<RectTransform>();
                clicBandeau = RectTransformUtility
                    .RectangleContainsScreenPoint(
                        rt, Mouse.current.position.ReadValue(), null);
            }
            if (UiFactory.KeyPressed(Key.Space) || clicBandeau) Next();
        }

        void Fermer()
        {
            _lines.Clear();
            _locuteurForce = "";
            _panel.SetActive(false);
        }

        void Next()
        {
            if (_lines.Count == 0) { Fermer(); return; }
            string ligne = _lines.Dequeue();
            _vues++;
            string locuteur = _locuteurForce;
            // Préfixe Godot « L'aubergiste : … » : nom court sans
            // ponctuation de phrase, le reste est la réplique.
            int sep = ligne.IndexOf(" : ", System.StringComparison.Ordinal);
            if (sep > 0 && sep <= 30
                && ligne.IndexOfAny(new[] { '.', '!', '?', ',' }) is var p
                && (p < 0 || p > sep))
            {
                locuteur = ligne.Substring(0, sep).Trim();
                ligne = ligne.Substring(sep + 3).Trim();
            }
            _locuteur.text = locuteur;
            _locuteur.gameObject.SetActive(locuteur.Length > 0);
            _text.text = ligne;
            _text.color = CouleurLigne(ligne);
            _text.fontStyle = EstRecompense(ligne)
                ? FontStyle.Bold : FontStyle.Normal;
            _compteur.text = _total > 1 ? _vues + "/" + _total : "";
            _invite.text = _lines.Count > 0
                ? "Espace / clic ▸" : "Espace / clic ✕";
            _panel.SetActive(true);
        }

        static bool EstRecompense(string l)
            => l.StartsWith("+") || l.StartsWith("Récompense")
               || l.StartsWith("Recompense");

        static Color CouleurLigne(string l)
        {
            if (EstRecompense(l)) return AubeliaPalette.GoldBright;
            // Rappel d'objectif / progression : secondaire, pas parlé.
            if (l.StartsWith("Objectif") || l.Contains(" — ")
                && l.Contains("/"))
                return AubeliaPalette.CreamDim;
            return AubeliaPalette.Cream;
        }

        void Build()
        {
            _built = true;
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaDialogueCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40; // au-dessus du HUD quêtes (30)
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Compteur/invite remontes a 16-42 (etaient a 8-32, coupes
            // par le liseret bas du fond peint, capture Dave
            // 2026-12-17) ; texte principal borne 44..-60.
            // Bandeau 1120x168 (QA interface 2026-12-17 : l'ancien
            // 1040x114 habille panel_background bordure 90 donnait
            // un ovale noir etire, coins ecrases, nom colle au
            // liseret et texte 21 illisible a ~0,72 d'echelle en
            // Game view reduite). Meme fond peint que la barre
            // d'action HUD (FondPanneauHud, bordure 22, teinte
            // chaude douce) : rectangle arrondi net, pas d'ovale.
            var bg = CarteAubeliaCommune.FondPanneauHud(
                canvasGo.transform, new Vector2(0.5f, 0),
                new Vector2(0.5f, 0), new Vector2(-560, 196),
                new Vector2(560, 364));
            if (bg.sprite == null) // repli charbon chaud, jamais vide
                bg.color = new Color(AubeliaPalette.PanelDeep.r,
                    AubeliaPalette.PanelDeep.g,
                    AubeliaPalette.PanelDeep.b, 0.94f);
            bg.raycastTarget = true; // bloque les clics vers le monde
            _panel = bg.gameObject;

            // Icône quêtes peinte à gauche (menu_quetes Godot) :
            // repère « ceci est un dialogue de quête » sans texte.
            var icone = UiFactory.Panel(bg.transform, "IconeDialogue",
                Color.white, new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(24, -40), new Vector2(104, 40));
            icone.raycastTarget = false;
            if (!UiFactory.HabillerPeint(icone, "menu_quetes",
                    Vector4.zero, Color.white))
                icone.gameObject.SetActive(false);

            _locuteur = UiFactory.Label(bg.transform, "", 20,
                AubeliaPalette.GoldBright,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(124, -56), new Vector2(-40, -20),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            _text = UiFactory.Label(bg.transform, "", 25, AubeliaPalette.Cream,
                Vector2.zero, Vector2.one, new Vector2(124, 44), new Vector2(-40, -60),
                TextAnchor.MiddleLeft);
            _compteur = UiFactory.Label(bg.transform, "", 15,
                AubeliaPalette.CreamDim,
                new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(124, 16), new Vector2(220, 42),
                TextAnchor.MiddleLeft);
            UiFactory.ContenirUneLigne(_locuteur, 14);
            UiFactory.Contenir(_text, 18);
            UiFactory.ContenirUneLigne(_compteur, 12);
            _invite = UiFactory.Label(bg.transform, "Espace / clic ▸", 16,
                AubeliaPalette.CreamDim,
                new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-260, 16), new Vector2(-40, 42),
                TextAnchor.MiddleRight);
            UiFactory.ContenirUneLigne(_invite, 12);
            _panel.SetActive(false);
        }
    }
}
