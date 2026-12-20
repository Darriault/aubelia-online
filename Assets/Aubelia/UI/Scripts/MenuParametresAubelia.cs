using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Aubelia.StorePacks;
using Aubelia.UI.T5;
using Aubelia.PortComplet.IntegrationT5;

namespace Aubelia.UI
{
    /// <summary>
    /// Fenêtre Paramètres Aubelia (obsidienne et or, contraste doux).
    ///
    /// Décision de Dave (2026-12-15) : caméra basse MMORPG par défaut, avec
    /// l'option pour le joueur de choisir dans les paramètres. Cette fenêtre
    /// offre les trois vues (isométrique / basse / intermédiaire), applique
    /// le choix immédiatement en jeu et le sauvegarde (ReglagesAubelia).
    ///
    /// Accès : Échap en jeu, ou bouton « Options » du menu d'accueil.
    /// Construite au runtime comme l'inventaire Flyff, aucun prefab requis.
    /// Le composant se crée tout seul au besoin (AssurerPresent) : la scène
    /// déjà construite sur le PC n'a pas à être reconstruite.
    /// </summary>
    public class MenuParametresAubelia : MonoBehaviour
    {
        static MenuParametresAubelia _instance;

        GameObject _root;
        readonly Button[] _boutonsCamera = new Button[3];
        readonly Text[] _textesCamera = new Text[3];
        Text _description;
        Button _boutonSculptes;
        Text _texteSculptes;
        Button _boutonAnimations;
        Text _texteAnimations;

        public bool EstOuvert => _root != null && _root.activeSelf;

        /// <summary>Crée le menu s'il n'existe pas encore (une seule instance, persistante).</summary>
        public static MenuParametresAubelia AssurerPresent()
        {
            if (_instance != null) return _instance;
            _instance = FindAnyObjectByType<MenuParametresAubelia>();
            if (_instance == null)
            {
                var go = new GameObject("MenuParametresAubelia");
                _instance = go.AddComponent<MenuParametresAubelia>();
            }
            return _instance;
        }

        /// <summary>Ouvre le menu du jeu vertical façon WoW
        /// (bouton Options de l'accueil, etc. ; Dave
        /// 2026-12-19 : catégories séparées, pas un gros menu).
        /// Repli sur cette fenêtre seulement si le menu du jeu
        /// est introuvable.</summary>
        public static void Ouvrir()
        {
            if (!OuvertureFenetresAubelia.MenuJeu())
                AssurerPresent().OuvrirFenetre();
        }

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);
            Construire();
            ReglagesAubelia.CameraChangee += SurCameraChangee;
        }

        void OnDestroy()
        {
            ReglagesAubelia.CameraChangee -= SurCameraChangee;
            if (_instance == this) _instance = null;
        }

        void Update()
        {
            if (!UiFactory.KeyPressed(Key.Escape)) return;
            if (EstOuvert)
            {
                Fermer();
                return;
            }
            // Echap = UNE action (audit 2026-12-16) : si une fenetre de
            // jeu est ouverte, Echap la ferme (EscapeFerme consomme
            // l'appui) et les parametres ne s'ouvrent pas par-dessus
            // dans la meme frame, quel que soit l'ordre des Update.
            // Pendant une saisie texte, Echap defocus le champ.
            if (UiFactory.EscapeConsomme() ||
                UiFactory.SaisieTexteEnCours() ||
                UiFactory.FenetreSystemeOuverte())
                return;
            // Sur la sélection, Échap = retour à l'accueil
            // (lot B), jamais les Paramètres par-dessus.
            var accueil = FindAnyObjectByType<CinematiqueOuvertureT5>();
            if (accueil != null && accueil.SelectionVisible) return;
            // Menu du jeu vertical façon WoW (Dave,
            // 2026-12-19 22 h 09) : Échap ouvre le petit panneau
            // à catégories séparées ; Échap sur une page revient
            // au menu, Échap sur le menu ferme (géré par
            // FenetreParametresCreditsT5). Si déjà ouvert, son
            // propre Échap agit — ne pas rouvrir ici.
            var complet = FindAnyObjectByType<
                FenetreParametresCreditsT5>();
            if (complet != null && complet.EstOuverte) return;
            if (OuvertureFenetresAubelia.MenuJeu()) return;
            OuvrirFenetre();
        }

        public void OuvrirFenetre()
        {
            RafraichirSelection();
            _root.SetActive(true);
        }

        public void Fermer() => _root.SetActive(false);

        void SurCameraChangee(int preset)
        {
            if (EstOuvert) RafraichirSelection();
        }

        void ChoisirCamera(int preset)
        {
            // Sauvegarde + événement : CameraRig applique la vue tout de suite.
            ReglagesAubelia.DefinirPresetCamera(preset);
            RafraichirSelection();
        }

        void RafraichirSelection()
        {
            int actif = ReglagesAubelia.PresetCamera;
            for (int i = 0; i < _boutonsCamera.Length; i++)
            {
                bool choisi = i == actif;
                var fond = _boutonsCamera[i].GetComponent<Image>();
                fond.color = choisi
                    ? HabillageMenuAubelia.TeinteChoisie
                    : HabillageMenuAubelia.TeinteNormale;
                var contour = _boutonsCamera[i].GetComponent<Outline>();
                if (contour != null)
                    contour.effectColor = choisi ? AubeliaPalette.GoldBright
                                                 : AubeliaPalette.Border;
                _textesCamera[i].text = "●  MMORPG normale";
                _textesCamera[i].color = choisi ? AubeliaPalette.GoldBright
                                                : AubeliaPalette.Cream;
            }
            _description.text = ReglagesAubelia.DescriptionsCamera[actif];

            // Personnages sculptes (defaut) ou sprites : bascule
            // immediate en jeu, repli sprite automatique si un prefab
            // sculpte est absent (PresentationSculptee).
            if (_boutonSculptes != null)
            {
                bool sculptes = ReglagesAubelia.PersonnagesSculptes;
                _boutonSculptes.GetComponent<Image>().color = sculptes
                    ? HabillageMenuAubelia.TeinteChoisie
                    : HabillageMenuAubelia.TeinteNormale;
                var contour = _boutonSculptes.GetComponent<Outline>();
                if (contour != null)
                    contour.effectColor = sculptes
                        ? AubeliaPalette.GoldBright : AubeliaPalette.Border;
                _texteSculptes.text = sculptes
                    ? "●  Personnages sculptés 3D (par défaut)"
                    : "○  Personnages en sprites";
                _texteSculptes.color = sculptes
                    ? AubeliaPalette.GoldBright : AubeliaPalette.Cream;
            }

            // Animations Store (Kevin/DoubleL, defaut depuis le
            // 2026-12-17) ou UAL CC0 : bascule immediate en jeu sur
            // le joueur/la joueuse, repli UAL automatique si les
            // assets Store sont absents (AnimationsStoreFlagAubelia).
            if (_boutonAnimations != null)
            {
                bool store = AnimationsStoreFlagAubelia.Active;
                _boutonAnimations.GetComponent<Image>().color = store
                    ? HabillageMenuAubelia.TeinteChoisie
                    : HabillageMenuAubelia.TeinteNormale;
                var contour = _boutonAnimations.GetComponent<Outline>();
                if (contour != null)
                    contour.effectColor = store
                        ? AubeliaPalette.GoldBright : AubeliaPalette.Border;
                _texteAnimations.text = store
                    ? "●  Animations Store (par défaut)"
                    : "○  Animations UAL (base)";
                _texteAnimations.color = store
                    ? AubeliaPalette.GoldBright : AubeliaPalette.Cream;
            }
        }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaParametresCanvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60; // au-dessus de l'inventaire (40)
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Fond peint du menu Échap Godot (fond_menu_esc,
            // village au crépuscule) atténué, repli voile doux.
            var voile = UiFactory.Panel(canvasGo.transform, "VoileParametres",
                new Color(0.16f, 0.13f, 0.10f, 0.55f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _root = voile.gameObject;
            var fond = HabillageMenuAubelia.ImagePeinte(
                _root.transform, "FondMenuEsc", "fond-menu-esc",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.66f, 0.62f, 0.58f, 0.90f));
            if (fond != null) fond.preserveAspect = false;

            // Marges contenu 52 : la bordure peinte du panneau
            // fait 40 px, l'ancien contenu a 28 vivait sur le
            // cadre/les ornements (debordement Dave 2026-12-17).
            // Hauteur 800 (etait 720) : place pour le bouton
            // Animations Store/UAL sous Personnages sculptes, sans
            // toucher aux ancrages existants (haut/bas inchanges).
            var fenetre = UiFactory.FramedPanel(_root.transform, "Parametres",
                AubeliaPalette.PanelDeep, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-330, -400), new Vector2(330, 400), AubeliaPalette.Gold);
            UiFactory.ContenirFenetre(fenetre.gameObject, 660f, 800f);
            HabillageMenuAubelia.Panneau(fenetre);
            HabillageMenuAubelia.BarreTitre(fenetre.transform,
                "BarreTitreParametres", new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(90, -66),
                new Vector2(-90, -14));
            HabillageMenuAubelia.ImagePeinte(fenetre.transform,
                "IconeReglages", "icone-reglages",
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(56, -62), new Vector2(104, -18));

            UiFactory.CentrerTitreFenetre(UiFactory.Label(
                fenetre.transform, "Paramètres", 32,
                AubeliaPalette.GoldBright,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(60, -62), new Vector2(-60, -18),
                TextAnchor.MiddleCenter, FontStyle.Bold), 60f, 20);

            var fermerX = UiFactory.Button(fenetre.transform, "X", 18,
                new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-92, -60), new Vector2(-56, -24));
            fermerX.onClick.AddListener(Fermer);

            UiFactory.Label(fenetre.transform, "Caméra", 24, AubeliaPalette.Gold,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(64, -102), new Vector2(-64, -68),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            // Caméra MMORPG normale seulement (Dave, 2026-12-19) :
            // les autres choix sont retirés des menus.
            for (int i = 0; i < _boutonsCamera.Length; i++)
            {
                int preset = ReglagesAubelia.CameraBasse;
                float haut = -116f;
                var bouton = UiFactory.Button(fenetre.transform,
                    "MMORPG normale", 22,
                    new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(64, haut - 64f), new Vector2(-64, haut));
                bouton.onClick.AddListener(() => ChoisirCamera(preset));
                _boutonsCamera[i] = bouton;
                _textesCamera[i] = bouton.GetComponentInChildren<Text>();
                _textesCamera[i].alignment = TextAnchor.MiddleLeft;
                if (i > 0) bouton.gameObject.SetActive(false);
            }

            _description = UiFactory.Label(fenetre.transform, "", 19,
                AubeliaPalette.CreamDim,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(64, -278), new Vector2(-64, -198),
                TextAnchor.UpperLeft);

            UiFactory.Label(fenetre.transform, "Personnages", 24,
                AubeliaPalette.Gold,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(64, -472), new Vector2(-64, -438),
                TextAnchor.MiddleLeft, FontStyle.Bold);

            _boutonSculptes = UiFactory.Button(fenetre.transform,
                "Personnages sculptés 3D", 22,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(64, -540), new Vector2(-64, -478));
            _boutonSculptes.onClick.AddListener(() =>
            {
                ReglagesAubelia.DefinirPersonnagesSculptes(
                    !ReglagesAubelia.PersonnagesSculptes);
                RafraichirSelection();
            });
            _texteSculptes = _boutonSculptes.GetComponentInChildren<Text>();
            _texteSculptes.alignment = TextAnchor.MiddleLeft;

            _boutonAnimations = UiFactory.Button(fenetre.transform,
                "Animations Store", 22,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(64, -616), new Vector2(-64, -554));
            _boutonAnimations.onClick.AddListener(() =>
            {
                AnimationsStoreFlagAubelia.Definir(
                    !AnimationsStoreFlagAubelia.Active);
                RafraichirSelection();
            });
            _texteAnimations =
                _boutonAnimations.GetComponentInChildren<Text>();
            _texteAnimations.alignment = TextAnchor.MiddleLeft;

            // Pont vers l'autre fenetre Parametres (audit D-07 : deux
            // fenetres disjointes, le joueur ne savait pas ou vit
            // quoi). Meme contenu desormais des deux cotes pour
            // camera/personnages ; graphiques/credits/touches en P.
            var versComplet = UiFactory.Button(fenetre.transform,
                "Menu du jeu…", 18,
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(64, 124), new Vector2(-64, 170));
            versComplet.onClick.AddListener(() =>
            {
                if (OuvertureFenetresAubelia.MenuJeu()) Fermer();
                else _description.text =
                    "Menu du jeu (touche P) absent de cette scène.";
            });

            UiFactory.Label(fenetre.transform,
                "Caméra MMORPG normale. Échap ouvre ces paramètres.",
                17, AubeliaPalette.Cream,
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(64, 76), new Vector2(-64, 118),
                TextAnchor.MiddleCenter);

            var fermer = UiFactory.Button(fenetre.transform, "Fermer", 22,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(-110, 28), new Vector2(110, 76));
            fermer.onClick.AddListener(Fermer);
            HabillageMenuAubelia.BoutonsSous(fenetre.transform);
            HabillageMenuAubelia.Profondeur(fenetre.transform);
            HabillageMenuAubelia.Cadre(fenetre.transform,
                                       "CadreParametres", 40f);

            _root.SetActive(false);
        }
    }
}
