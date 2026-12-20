// Fenêtre Accessibilité T5 — contraste (Doux validé par défaut /
// Renforcé / Très renforcé), taille des dégâts avec aperçu, échelle
// d'interface, réduction des flashs, rebinding des touches réelles
// du jeu (conflits refusés avec message). Couleurs obsidienne/or,
// contraste doux. Touche accessibilité rebindable (défaut O), Échap
// ferme. Réglages persistés (AccessibiliteT5, PlayerPrefs + v5).
using Aubelia.PortComplet.Gameplay.T5Quetes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Aubelia.UI.T5
{
    public class FenetreAccessibiliteT5 : MonoBehaviour
    {
        GameObject _root;
        Text _message, _apercuDegats, _valeurs;
        Transform _zoneTouches;
        string _captureAction = ""; // action en attente de touche
        bool _branche;
        float _prochaineEchelle;
        readonly System.Collections.Generic.List<Button> _boutonsContraste =
            new System.Collections.Generic.List<Button>();
        Button _boutonFlashs;

        public bool EstOuverte => _root != null && _root.activeSelf;

        public void Brancher()
        {
            if (_root == null) Construire();
            // Garde anti-double-abonnement (audit D-15 : Brancher()
            // etait rappelee a chaque clic Accessibilite de l'accueil
            // et empilait les rafraichissements).
            if (!_branche)
            {
                _branche = true;
                AccessibiliteT5.ReglagesChanges += () =>
                { if (EstOuverte) Rafraichir(); };
            }
            // Echelle d'interface persistee : appliquee des l'arrivee
            // dans la scene (cette fenetre existe partout, D-08).
            AccessibiliteT5.AppliquerEchelleInterface();
            Rafraichir();
        }
        public void Ouvrir()
        {
            if (_root == null) Construire();
            _root.SetActive(true); Rafraichir();
        }
        public void Fermer()
        {
            _captureAction = "";
            AccessibiliteT5.CaptureEnCours = false;
            if (_root != null) _root.SetActive(false);
        }

        // Remplacee/desactivee par une autre tranche : jamais
        // affichee figee (audit interface 2026-12-16).
        void OnDisable()
        {
            _captureAction = "";
            AccessibiliteT5.CaptureEnCours = false;
            if (_root != null) _root.SetActive(false);
        }
        public void Basculer() { if (EstOuverte) Fermer(); else Ouvrir(); }

        float _hauteurZoneVue;
        void Update()
        {
            if (_root == null) return;
            var zoneRt = _zoneTouches as RectTransform;
            if (EstOuverte && zoneRt != null
                && Mathf.Abs(zoneRt.rect.height
                    - _hauteurZoneVue) > 1f)
            {
                _hauteurZoneVue = zoneRt.rect.height;
                Rafraichir();
            }
            // Canvas crees apres coup (dialogue, fenetres paresseuses) :
            // re-appliquer l'echelle periodiquement si elle differe de 1.
            if (AccessibiliteT5.EchelleInterface != 1f
                && Time.unscaledTime >= _prochaineEchelle)
            {
                _prochaineEchelle = Time.unscaledTime + 1f;
                AccessibiliteT5.AppliquerEchelleInterface();
            }
            if (_captureAction.Length > 0)
            {
                // Capture de la prochaine touche (Échap annule).
                var kb = Keyboard.current;
                if (kb == null) return;
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    UiFactory.ConsommerEscape();
                    _captureAction = "";
                    AccessibiliteT5.CaptureEnCours = false;
                    _message.text = "Rebinding annulé.";
                    Rafraichir();
                    return;
                }
                foreach (var touche in kb.allKeys)
                {
                    if (!touche.wasPressedThisFrame) continue;
                    _message.text = AccessibiliteT5.DefinirTouche(
                        _captureAction, touche.keyCode);
                    _captureAction = "";
                    AccessibiliteT5.CaptureEnCours = false;
                    Rafraichir();
                    return;
                }
                return;
            }
            if (AccessibiliteT5.Appuyee("accessibilite")) Basculer();
            if (EstOuverte && UiFactory.EscapeFerme()) Fermer();
        }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaAccessibiliteT5Canvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var pal = AccessibiliteT5.Palette;
            UiFactory.Voile(canvasGo.transform);
            // Hauteur 840 (QA interface 2026-12-17 : 960 coupait le
            // bas en Game view reduite 1622x667, echelle canvas
            // ~0,72 -> 693 px > 667 ; 840 -> 607 px, marge ~30 px
            // haut/bas, et le contenu reel finit a ~810 : la zone
            // touches garde 300 pour 270 de boutons, plus le vide
            // de 150 sous les touches vu en capture).
            var win = UiFactory.FramedPanel(canvasGo.transform,
                "AccessibiliteT5", pal.FondProfond,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-520, -420), new Vector2(520, 420), pal.Or);
            UiFactory.ContenirFenetre(win.gameObject, 1040f, 840f);
            HabillageMenuAubelia.Panneau(win);
            HabillageMenuAubelia.BarreTitre(win.transform,
                "BarreTitreAccessibilite", new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(200, -66),
                new Vector2(-200, -14));
            _root = canvasGo; // voile + fenetre basculent ensemble
            // Titre centré sur la barre peinte (comme Paramètres) :
            // à gauche, il chevauchait son ornement d'extrémité.
            UiFactory.CentrerTitreFenetre(UiFactory.Label(
                win.transform, "Accessibilité",
                27, AubeliaPalette.GoldBright, new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(200, -62), new Vector2(-200, -18),
                TextAnchor.MiddleCenter, FontStyle.Bold), 200f, 18);
            var fermer = UiFactory.Button(win.transform, "X", 18,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-92, -60),
                new Vector2(-56, -24));
            fermer.onClick.AddListener(Fermer);

            float y = -76f;
            y = Section(win.transform, "Contraste (fenêtres système et accueil)", y);
            string[] contrastes = { "Doux (Aubelia)", "Renforcé",
                                    "Très renforcé" };
            for (int i = 0; i < contrastes.Length; i++)
            {
                var mode = (ContrasteT5)i;
                var b = UiFactory.Button(win.transform, contrastes[i], 16,
                    new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(52 + i * 220, y - 40),
                    new Vector2(262 + i * 220, y));
                b.onClick.AddListener(() =>
                { AccessibiliteT5.Contraste = mode; Rafraichir(); });
                _boutonsContraste.Add(b);
            }
            y -= 56f;
            y = Section(win.transform, "Taille des dégâts", y);
            BoutonPas(win.transform, "−", 52, y,
                      () => AccessibiliteT5.EchelleDegats -= 0.1f);
            BoutonPas(win.transform, "+", 142, y,
                      () => AccessibiliteT5.EchelleDegats += 0.1f);
            _apercuDegats = UiFactory.Label(win.transform, "", 20,
                AubeliaPalette.Cream, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(242, y - 44), new Vector2(-52, y),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            y -= 60f;
            y = Section(win.transform, "Échelle d'interface · flashs", y);
            BoutonPas(win.transform, "−", 52, y,
                      () => AccessibiliteT5.EchelleInterface -= 0.05f);
            BoutonPas(win.transform, "+", 142, y,
                      () => AccessibiliteT5.EchelleInterface += 0.05f);
            var flash = UiFactory.Button(win.transform,
                "Réduire les flashs (fondus)", 16,
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(242, y - 40), new Vector2(572, y));
            _boutonFlashs = flash;
            flash.onClick.AddListener(() =>
            {
                AccessibiliteT5.ReduireFlashs =
                    !AccessibiliteT5.ReduireFlashs;
                Rafraichir();
            });
            y -= 56f;
            _valeurs = UiFactory.Label(win.transform, "", 16,
                AubeliaPalette.CreamDim, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(52, y - 28), new Vector2(-52, y),
                TextAnchor.MiddleLeft);
            y -= 44f;
            y = Section(win.transform,
                        "Touches (cliquer une action, puis presser la touche)",
                        y);
            _zoneTouches = UiFactory.Rect(win.transform, "Touches",
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(46, 96), new Vector2(-46, y));
            _message = UiFactory.Label(win.transform, "", 16,
                AubeliaPalette.Cream, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(52, 52), new Vector2(-330, 92),
                TextAnchor.MiddleLeft);
            var reset = UiFactory.Button(win.transform,
                "Réinitialiser les touches", 16,
                new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-320, 48), new Vector2(-52, 90));
            reset.onClick.AddListener(() =>
            {
                AccessibiliteT5.ReinitialiserTouches();
                _message.text = "Touches réinitialisées aux défauts.";
                Rafraichir();
            });
            HabillageMenuAubelia.BoutonsSous(win.transform);
            foreach (var b in _boutonsContraste)
                HabillageMenuAubelia.Onglet(b.GetComponent<Image>());
            HabillageMenuAubelia.Profondeur(win.transform);
            HabillageMenuAubelia.Cadre(win.transform,
                                       "CadreAccessibilite", 40f);
            _root.SetActive(false);
        }

        float Section(Transform parent, string texte, float y)
        {
            UiFactory.Label(parent, texte, 20, AubeliaPalette.Gold,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(52, y - 30), new Vector2(-52, y),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            return y - 38f;
        }

        void BoutonPas(Transform parent, string texte, float x, float y,
                       System.Action action)
        {
            var b = UiFactory.Button(parent, texte, 20,
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(x, y - 40), new Vector2(x + 80, y));
            b.onClick.AddListener(() => { action(); Rafraichir(); });
        }

        public void Rafraichir()
        {
            if (_root == null) return;
            int taille = AccessibiliteT5.TailleDegats(28, false);
            int tailleCrit = AccessibiliteT5.TailleDegats(28, true);
            _apercuDegats.fontSize = taille;
            _apercuDegats.text =
                $"128   <color=#E3C078>{tailleCrit} critique !</color>" +
                $"   (échelle x{AccessibiliteT5.EchelleDegats:0.0})";
            _valeurs.text =
                $"Contraste : {AccessibiliteT5.Contraste} · " +
                $"interface x{AccessibiliteT5.EchelleInterface:0.00} · " +
                $"flashs réduits : {(AccessibiliteT5.ReduireFlashs ? "oui" : "non")}";
            // Etats actifs visibles (avant : aucun retour sur le mode
            // de contraste choisi ni sur les flashs).
            for (int i = 0; i < _boutonsContraste.Count; i++)
            {
                bool actif = i == (int)AccessibiliteT5.Contraste;
                _boutonsContraste[i].GetComponent<Image>().color = actif
                    ? HabillageMenuAubelia.TeinteChoisie
                    : HabillageMenuAubelia.TeinteNormale;
                _boutonsContraste[i].GetComponentInChildren<Text>().color =
                    actif ? AubeliaPalette.GoldBright : AubeliaPalette.Cream;
            }
            if (_boutonFlashs != null)
            {
                bool actif = AccessibiliteT5.ReduireFlashs;
                _boutonFlashs.GetComponent<Image>().color = actif
                    ? HabillageMenuAubelia.TeinteChoisie
                    : HabillageMenuAubelia.TeinteNormale;
                _boutonFlashs.GetComponentInChildren<Text>().text =
                    actif ? "●  Flashs réduits (fondus)"
                          : "○  Réduire les flashs (fondus)";
                _boutonFlashs.GetComponentInChildren<Text>().color =
                    actif ? AubeliaPalette.GoldBright : AubeliaPalette.Cream;
            }
            foreach (Transform enfant in _zoneTouches)
                Destroy(enfant.gameObject);
            // (boutons de touches repeints après reconstruction,
            // voir fin de Rafraichir)
            // Pas adaptatif : à échelle 1,30 la fenêtre clampée
            // perd ~41 px, 6 rangées fixes de 46 débordaient sur
            // le message du bas. La zone absorbe la différence.
            int rangees = (AccessibiliteT5.Actions.Length + 1) / 2;
            var zoneRt = _zoneTouches as RectTransform;
            float pas = zoneRt != null && zoneRt.rect.height > 0f
                ? Mathf.Min(46f, zoneRt.rect.height / rangees)
                : 46f;
            float hauteurBouton = Mathf.Max(30f, pas - 6f);
            float y = 0f;
            int moitie = rangees;
            for (int i = 0; i < moitie; i++)
            {
                var action = AccessibiliteT5.Actions[i];
                string capture = action.Id;
                bool enCapture = _captureAction == action.Id;
                var b = UiFactory.Button(_zoneTouches,
                    $"{action.Libelle} : " +
                    (enCapture ? "presse une touche… (Échap annule)"
                               : AccessibiliteT5.Touche(action.Id).ToString()),
                    16, new Vector2(0, 1), new Vector2(0.5f, 1),
                    new Vector2(6, y - hauteurBouton), new Vector2(-6, y));
                b.onClick.AddListener(() =>
                {
                    _captureAction = capture;
                    AccessibiliteT5.CaptureEnCours = true;
                    _message.text =
                        $"Nouvelle touche pour « {action.Libelle} »…";
                    Rafraichir();
                });
                y -= pas;
            }
            // Deuxième colonne : moitié restante du catalogue
            // (12 actions depuis éveil/paramètres, 6 par colonne).
            float y2 = 0f;
            for (int i = (AccessibiliteT5.Actions.Length + 1) / 2;
                 i < AccessibiliteT5.Actions.Length; i++)
            {
                var action = AccessibiliteT5.Actions[i];
                string capture = action.Id;
                bool enCapture = _captureAction == action.Id;
                var b = UiFactory.Button(_zoneTouches,
                    $"{action.Libelle} : " +
                    (enCapture ? "presse une touche…"
                               : AccessibiliteT5.Touche(action.Id).ToString()),
                    16, new Vector2(0.5f, 1), new Vector2(1, 1),
                    new Vector2(6, y2 - hauteurBouton), new Vector2(-6, y2));
                b.onClick.AddListener(() =>
                {
                    _captureAction = capture;
                    AccessibiliteT5.CaptureEnCours = true;
                    _message.text =
                        $"Nouvelle touche pour « {action.Libelle} »…";
                    Rafraichir();
                });
                y2 -= pas;
            }
            HabillageMenuAubelia.BoutonsSous(_zoneTouches);
            if (_captureAction.Length > 0)
                foreach (var b in _zoneTouches
                             .GetComponentsInChildren<Button>())
                    if (b.GetComponentInChildren<Text>().text
                            .Contains("presse une touche"))
                        b.GetComponent<Image>().color =
                            HabillageMenuAubelia.TeintePrimaire;
        }
    }
}
