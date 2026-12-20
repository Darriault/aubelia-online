// Aubelia Online — menu du jeu ESC façon WoW (Dave,
// 2026-12-19 22 h 09 : « Le menu je veux ça pas un gros menu
// comme tu as fais, je veux vraiment chaque catégorie
// séparé »). Remplace le menu complet une page 1560x960 :
//   - petit panneau vertical centré « Menu du jeu », boutons
//     pleine largeur en groupes séparés : Options / Interface /
//     Touches, puis Personnage / Quêtes / Inventaire / Carte /
//     Compétences, puis Sélection de personnage / Quitter le
//     jeu / Retour au jeu ;
//   - chaque catégorie ouvre SA page séparée (titre centré,
//     bouton Retour au menu) : Options = graphiques +
//     accessibilité + personnages sculptés/sprites + animations
//     + crédits ; Interface = suivi de quête,
//     minimap, zoom minimap, taille des textes, taille des
//     dégâts ; Touches = 12 raccourcis rebindables +
//     réinitialiser + touches fixes ;
//   - Échap (ou P, ou bouton Paramètres bas-gauche) ouvre le
//     menu ; Échap sur une page revient au menu vertical,
//     Échap sur le menu ferme ;
//   - Sélection de personnage et Quitter passent par une
//     confirmation et sauvegardent avant (PontEvenementsT5.
//     SauverTout, verrou de sauvegarde respecté : si la
//     sauvegarde est refusée, rien ne se ferme) ;
//   - aucun choix de caméra dans les menus (caméra MMORPG
//     normale seulement, Dave 2026-12-19).
// Réutilise les réglages/fonctions existants (préréglages
// graphiques, ReglagesAubelia, AccessibiliteT5,
// OuvertureFenetresAubelia, crédits audio CC BY/CC0).
// Contraste doux obsidienne/or, titres centrés, marges
// intérieures, aucun texte qui dépasse. Unity absent de la
// VM : aucun Play prétendu, verdict sur le PC de Dave.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.PortComplet.Monde.T5;
using Aubelia.PortComplet.PhysiqueAudio.T5;
using Aubelia.StorePacks;
using Aubelia.UI;
using Aubelia.UI.T5;

namespace Aubelia.PortComplet.IntegrationT5
{
    public sealed class FenetreParametresCreditsT5 : MonoBehaviour
    {
        enum Page
        {
            Menu, Options, Interface, Touches, Credits,
            ConfirmationSelection, ConfirmationQuitter,
        }

        // Scène d'accueil existante (cinématique → menu →
        // sélection de personnage). Aucun retour direct à la
        // sélection n'existait : on repasse par ce flux.
        const string SceneAccueil = "T5Accueil";

        GameObject _root;
        Image _win;
        Text _titre;
        RectTransform _contenu;
        Text _message;
        Page _page = Page.Menu;
        string _captureAction = "";
        readonly List<GameObject> _lignes = new List<GameObject>();

        public bool EstOuverte => _root != null && _root.activeSelf;

        void Start() => Construire();

        void Update()
        {
            if (_root == null) return;
            if (_captureAction.Length > 0)
            {
                var kb = Keyboard.current;
                if (kb == null) return;
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    UiFactory.ConsommerEscape();
                    _captureAction = "";
                    AccessibiliteT5.CaptureEnCours = false;
                    _message.text = "Assignation annulée.";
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
            if (AccessibiliteT5.Appuyee("parametres")) Basculer();
            // Échap : page séparée -> retour au menu vertical ;
            // menu vertical -> fermeture. EscapeFerme consomme
            // l'appui (une seule action par frame).
            if (EstOuverte && UiFactory.EscapeFerme())
            {
                if (_page == Page.Menu) Fermer();
                else AllerPage(PageRetour());
            }
        }

        Page PageRetour() =>
            _page == Page.Credits ? Page.Options : Page.Menu;

        void AllerPage(Page page)
        {
            _page = page;
            Rafraichir();
        }

        /// <summary>Ouvre le menu vertical du jeu (Échap, bouton
        /// Paramètres bas-gauche, Options de l'accueil).</summary>
        public void OuvrirMenu()
        {
            if (_root == null) Construire();
            _page = Page.Menu;
            _root.SetActive(true);
            Rafraichir();
        }

        // Compatibilité (anciens appels) : ouvrir = menu vertical.
        public void Ouvrir() => OuvrirMenu();

        public void OuvrirCredits()
        {
            if (_root == null) Construire();
            _page = Page.Credits;
            _root.SetActive(true);
            Rafraichir();
        }

        public void Fermer()
        {
            _captureAction = "";
            AccessibiliteT5.CaptureEnCours = false;
            _page = Page.Menu;
            if (_root != null) _root.SetActive(false);
        }

        // Remplacee/desactivee par une autre tranche : jamais
        // affichee figee (audit interface 2026-12-16).
        void OnDisable() { if (_root != null) _root.SetActive(false); }

        public void Basculer()
        {
            if (EstOuverte) Fermer(); else OuvrirMenu();
        }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaParametresT5Canvas",
                typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 46;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var pal = AccessibiliteT5.Palette;
            UiFactory.Voile(canvasGo.transform);
            _win = UiFactory.FramedPanel(canvasGo.transform,
                "FenetreParametresT5", pal.FondProfond,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-235, -420), new Vector2(235, 420), pal.Or);
            HabillageMenuAubelia.Panneau(_win);
            HabillageMenuAubelia.BarreTitre(_win.transform,
                "BarreTitreParametresT5", new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(112, -66),
                new Vector2(-112, -14));
            HabillageMenuAubelia.ImagePeinte(_win.transform,
                "IconeReglagesT5", "icone-reglages",
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(56, -62), new Vector2(104, -18));
            _titre = UiFactory.CentrerTitreFenetre(UiFactory.Label(
                _win.transform, "Menu du jeu", 27, pal.Or,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(110, -62), new Vector2(-110, -18),
                TextAnchor.MiddleCenter, FontStyle.Bold), 110f, 18);
            var fermer = UiFactory.Button(_win.transform, "X", 18,
                new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-92, -60), new Vector2(-56, -24));
            fermer.onClick.AddListener(Fermer);
            _message = UiFactory.Label(_win.transform, "", 15,
                pal.TexteSecondaire,
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(64, 18), new Vector2(-64, 54),
                TextAnchor.MiddleCenter);
            // Marges contenu 64 : hors bordure peinte (40) avec
            // de l'air, aucun élément collé au cadre.
            _contenu = UiFactory.Rect(_win.transform, "Contenu",
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(64, 64), new Vector2(-64, -80));
            HabillageMenuAubelia.Cadre(_win.transform,
                                       "CadreParametresT5");
            _root = canvasGo;
            _root.SetActive(false);
        }

        // Redimensionne le panneau selon la page (petit menu
        // vertical, pages séparées plus larges) et pose le
        // titre centré de la page.
        void Dimensionner(string titre, float largeur, float hauteur)
        {
            _titre.text = titre;
            var rt = _win.rectTransform;
            rt.offsetMin = new Vector2(-largeur / 2f, -hauteur / 2f);
            rt.offsetMax = new Vector2(largeur / 2f, hauteur / 2f);
            UiFactory.ContenirFenetre(_win.gameObject, largeur, hauteur);
        }

        void Ligne(string texte, int taille, Color couleur, float y,
                   float hauteur = 30f, FontStyle style = FontStyle.Normal,
                   float x = 0f, float largeur = 342f,
                   TextAnchor alignement = TextAnchor.UpperLeft)
        {
            var t = UiFactory.Label(_contenu, texte, taille, couleur,
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(x, y - hauteur), new Vector2(x + largeur, y),
                alignement, style);
            _lignes.Add(t.gameObject);
        }

        void BoutonLigne(string texte, float y, float xMin, float xMax,
                         UnityEngine.Events.UnityAction action,
                         bool actif = false, float hauteur = 48f)
        {
            var b = UiFactory.Button(_contenu, texte, 17,
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(xMin, y - hauteur), new Vector2(xMax, y));
            HabillageMenuAubelia.Bouton(b.GetComponent<Image>(),
                actif ? HabillageMenuAubelia.TeinteChoisie
                      : HabillageMenuAubelia.TeinteNormale);
            if (actif)
                b.GetComponentInChildren<Text>().color =
                    AubeliaPalette.GoldBright;
            b.onClick.AddListener(action);
            _lignes.Add(b.gameObject);
        }

        // Séparateur de groupe du menu vertical (ligne or douce,
        // contenue dans les marges).
        void Separateur(float y, float largeur)
        {
            var pal = AccessibiliteT5.Palette;
            var img = UiFactory.Panel(_contenu, "Separateur",
                new Color(pal.Or.r, pal.Or.g, pal.Or.b, 0.45f),
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(24, y - 2), new Vector2(largeur - 24, y));
            img.raycastTarget = false;
            _lignes.Add(img.gameObject);
        }

        void BoutonRetour(float y, float largeur)
        {
            BoutonLigne("Retour au menu", y, 0, largeur,
                        () => AllerPage(PageRetour()));
        }

        void Rafraichir()
        {
            foreach (var go in _lignes) Destroy(go);
            _lignes.Clear();
            switch (_page)
            {
                case Page.Options: PageOptions(); break;
                case Page.Interface: PageInterface(); break;
                case Page.Touches: PageTouches(); break;
                case Page.Credits: PageCredits(); break;
                case Page.ConfirmationSelection:
                    PageConfirmation(
                        "Sélection de personnage",
                        "Retourner à la sélection de personnage ?\n"
                        + "Ta partie est sauvegardée avant de sortir.",
                        "Oui, sauvegarder et sortir",
                        ConfirmerSelection);
                    break;
                case Page.ConfirmationQuitter:
                    PageConfirmation(
                        "Quitter le jeu",
                        "Quitter Aubelia Online ?\n"
                        + "Ta partie est sauvegardée avant de quitter.",
                        "Oui, sauvegarder et quitter",
                        ConfirmerQuitter);
                    break;
                default: PageMenu(); break;
            }
        }

        // ===== Menu vertical façon WoW =====
        void PageMenu()
        {
            Dimensionner("Menu du jeu", 470f, 856f);
            const float L = 342f; // 470 - marges 64x2
            float y = 0f;
            // Groupe réglages : chaque catégorie séparée.
            BoutonLigne("Options", y, 0, L,
                        () => AllerPage(Page.Options)); y -= 58;
            BoutonLigne("Interface", y, 0, L,
                        () => AllerPage(Page.Interface)); y -= 58;
            BoutonLigne("Touches", y, 0, L,
                        () => AllerPage(Page.Touches)); y -= 58;
            Separateur(y - 6, L); y -= 30;
            // Groupe fenêtres du jeu.
            BoutonLigne("Personnage", y, 0, L, () =>
                OuvrirFenetreJeu(OuvertureFenetresAubelia.Personnage,
                                 "Personnage")); y -= 58;
            BoutonLigne("Quêtes", y, 0, L, () =>
                OuvrirFenetreJeu(OuvertureFenetresAubelia.Quetes,
                                 "Quêtes")); y -= 58;
            BoutonLigne("Inventaire", y, 0, L, () =>
                OuvrirFenetreJeu(OuvertureFenetresAubelia.Inventaire,
                                 "Inventaire")); y -= 58;
            BoutonLigne("Carte", y, 0, L, () =>
                OuvrirFenetreJeu(OuvertureFenetresAubelia.Carte,
                                 "Carte")); y -= 58;
            BoutonLigne("Compétences", y, 0, L, () =>
                OuvrirFenetreJeu(OuvertureFenetresAubelia.Competences,
                                 "Compétences")); y -= 58;
            Separateur(y - 6, L); y -= 30;
            // Groupe sortie.
            BoutonLigne("Sélection de personnage", y, 0, L,
                        () => AllerPage(
                            Page.ConfirmationSelection)); y -= 58;
            BoutonLigne("Quitter le jeu", y, 0, L,
                        () => AllerPage(
                            Page.ConfirmationQuitter)); y -= 58;
            BoutonLigne("Retour au jeu", y, 0, L, Fermer,
                        actif: true);
        }

        // Ouvre la fenêtre existante et ferme le menu ; si la
        // fenêtre est absente (accueil), le menu reste ouvert
        // avec le message visible (avant : menu fermé puis
        // message posé sur une fenêtre invisible).
        void OuvrirFenetreJeu(System.Func<bool> ouvrir, string nom)
        {
            if (ouvrir()) Fermer();
            else _message.text = nom + " : entre en jeu d'abord.";
        }

        // ===== Options : graphiques + accessibilité =====
        void PageOptions()
        {
            Dimensionner("Options", 880f, 700f);
            var pal = AccessibiliteT5.Palette;
            const float L = 752f; // 880 - marges 64x2
            float y = 0f;

            Ligne("Graphiques — préréglage (RTX 3050 : Moyen conseillé)",
                  19, pal.Or, y, 30, FontStyle.Bold, 0, L); y -= 38;
            int actuel = PrereglagesGraphiquesT5.Actuel;
            for (int i = 0; i < PrereglagesGraphiquesT5.Tous.Length; i++)
            {
                var p = PrereglagesGraphiquesT5.Tous[i];
                int idx = i;
                BoutonLigne((i == actuel ? "● " : "○ ") + p.Nom, y,
                            i * 190, i * 190 + 178, () =>
                            {
                                var applique =
                                    PrereglagesGraphiquesT5.Appliquer(idx);
                                _message.text = "Graphismes : "
                                    + applique.Nom + " — "
                                    + applique.Description;
                                Rafraichir();
                            }, actif: i == actuel);
            }
            y -= 56;
            var courant = PrereglagesGraphiquesT5.Tous[actuel];
            Ligne(courant.Description
                  + " Ombres " + courant.OmbresDistanceM + " m, "
                  + "plafond " + (courant.FpsPlafond < 0
                      ? "libre" : courant.FpsPlafond + " fps") + ".",
                  14, pal.TexteSecondaire, y, 40, largeur: L);
            y -= 52;

            Ligne("Personnages", 19, pal.Or, y, 30, FontStyle.Bold,
                  0, L);
            y -= 38;
            bool sculptes = ReglagesAubelia.PersonnagesSculptes;
            BoutonLigne(sculptes
                            ? "●  Personnages sculptés 3D (par défaut)"
                            : "○  Personnages en sprites",
                        y, 0, L, () =>
                        {
                            ReglagesAubelia.DefinirPersonnagesSculptes(
                                !ReglagesAubelia.PersonnagesSculptes);
                            Rafraichir();
                        }, actif: sculptes);
            y -= 56;
            bool animations = AnimationsStoreFlagAubelia.Active;
            BoutonLigne(animations
                            ? "●  Animations Store (par défaut)"
                            : "○  Animations UAL (base)",
                        y, 0, L, () =>
                        {
                            AnimationsStoreFlagAubelia.Definir(
                                !AnimationsStoreFlagAubelia.Active);
                            Rafraichir();
                        }, actif: animations);
            y -= 64;

            Ligne("Accessibilité", 19, pal.Or, y, 30, FontStyle.Bold,
                  0, L);
            y -= 38;
            BoutonLigne("Contraste : " + AccessibiliteT5.Contraste,
                        y, 0, 368, () =>
                        {
                            int v = ((int)AccessibiliteT5.Contraste
                                     + 1) % 3;
                            AccessibiliteT5.Contraste =
                                (ContrasteT5)v;
                            Rafraichir();
                        });
            bool flashs = AccessibiliteT5.ReduireFlashs;
            BoutonLigne(flashs ? "●  Flashs réduits"
                               : "○  Flashs normaux",
                        y, 384, L, () =>
                        {
                            AccessibiliteT5.ReduireFlashs =
                                !AccessibiliteT5.ReduireFlashs;
                            Rafraichir();
                        }, actif: flashs);
            y -= 64;
            BoutonLigne("Crédits", y, 0, L,
                        () => AllerPage(Page.Credits));
            y -= 64;
            BoutonRetour(y, L);
        }

        // ===== Interface : quoi afficher + tailles =====
        void PageInterface()
        {
            Dimensionner("Interface", 880f, 560f);
            var pal = AccessibiliteT5.Palette;
            const float L = 752f;
            float y = 0f;

            Ligne("Affichage", 19, pal.Or, y, 30, FontStyle.Bold,
                  0, L);
            y -= 38;
            bool suivi = ReglagesAubelia.SuiviQuetesVisible;
            BoutonLigne(suivi ? "●  Suivi des quêtes affiché"
                              : "○  Suivi des quêtes masqué",
                        y, 0, L, () =>
                        {
                            ReglagesAubelia.DefinirSuiviQuetesVisible(
                                !ReglagesAubelia.SuiviQuetesVisible);
                            Rafraichir();
                        }, actif: suivi);
            y -= 56;
            bool minimap = ReglagesAubelia.MinimapVisible;
            BoutonLigne(minimap ? "●  Minimap affichée"
                                : "○  Minimap masquée",
                        y, 0, 368, () =>
                        {
                            ReglagesAubelia.DefinirMinimapVisible(
                                !ReglagesAubelia.MinimapVisible);
                            Rafraichir();
                        }, actif: minimap);
            BoutonLigne("Zoom minimap : "
                        + CarteAubeliaCommune.TexteZoomMinimap,
                        y, 384, L, () =>
                        {
                            CarteAubeliaCommune.BasculerZoomMinimap();
                            Rafraichir();
                        });
            y -= 64;

            Ligne("Tailles", 19, pal.Or, y, 30, FontStyle.Bold, 0, L);
            y -= 38;
            Ligne("Taille des textes (interface)  ×"
                  + AccessibiliteT5.EchelleInterface.ToString("0.00"),
                  16, pal.Texte, y, 44, largeur: 500);
            BoutonLigne("−", y, 516, 624, () =>
            {
                AccessibiliteT5.EchelleInterface -= 0.05f;
                Rafraichir();
            });
            BoutonLigne("+", y, 640, L, () =>
            {
                AccessibiliteT5.EchelleInterface += 0.05f;
                Rafraichir();
            });
            y -= 56;
            Ligne("Taille des nombres de dégâts  ×"
                  + AccessibiliteT5.EchelleDegats.ToString("0.00"),
                  16, pal.Texte, y, 44, largeur: 500);
            BoutonLigne("−", y, 516, 624, () =>
            {
                AccessibiliteT5.EchelleDegats -= 0.1f;
                Rafraichir();
            });
            BoutonLigne("+", y, 640, L, () =>
            {
                AccessibiliteT5.EchelleDegats += 0.1f;
                Rafraichir();
            });
            y -= 64;
            BoutonRetour(y, L);
        }

        // ===== Touches / raccourcis clavier =====
        void PageTouches()
        {
            Dimensionner("Touches", 880f, 820f);
            var pal = AccessibiliteT5.Palette;
            const float L = 752f;
            float y = 0f;
            Ligne("Clique une touche, puis appuie sur la nouvelle "
                  + "(Échap annule)",
                  16, pal.TexteSecondaire, y, 30, largeur: L);
            y -= 38;
            foreach (var action in AccessibiliteT5.Actions)
            {
                string id = action.Id;
                Ligne(action.Libelle, 16, pal.Texte, y, 36,
                      largeur: 500);
                bool capture = _captureAction == id;
                BoutonLigne(capture ? "… appuie sur une touche"
                                    : AccessibiliteT5.Touche(id)
                                          .ToString(),
                            y, 516, L, () =>
                            {
                                _captureAction = id;
                                AccessibiliteT5.CaptureEnCours = true;
                                _message.text =
                                    "Nouvelle touche pour « "
                                    + action.Libelle
                                    + " » (Échap annule).";
                                Rafraichir();
                            }, actif: capture, hauteur: 36f);
                y -= 42;
            }
            y -= 8;
            BoutonLigne("Réinitialiser les touches", y, 0, 368,
                () =>
                {
                    AccessibiliteT5.ReinitialiserTouches();
                    _message.text = "Touches réinitialisées.";
                    Rafraichir();
                });
            Ligne("Fixes : WASD bouger · Espace saut · Tab cible · "
                  + "1-5 sorts · J suivi · B sac · Échap menu",
                  13, pal.TexteSecondaire, y, 48,
                  x: 384, largeur: 368);
            y -= 64;
            BoutonRetour(y, L);
        }

        // ===== Crédits (depuis Options) =====
        void PageCredits()
        {
            Dimensionner("Crédits", 1100f, 860f);
            var pal = AccessibiliteT5.Palette;
            const float L = 972f; // 1100 - marges 64x2
            float y = 0f;
            Ligne("Crédits — jeu, assets et audio (sons réels seulement)",
                  20, pal.Or, y, 32, FontStyle.Bold, 0, L); y -= 42;
            // Vrai défilement : un seul texte dans un ScrollRect
            // + barre or/brun (audit D-13).
            string texte = "Aubelia Online — Dave Barriault\n"
                + "Assets 3D : Quaternius (CC0), Poly Haven (CC0), "
                + "Kenney (CC0).\n\n"
                + CreditsAudioT5.TexteCreditsJeu();
            var fondScroll = UiFactory.FramedPanel(_contenu,
                "CreditsScroll", AubeliaPalette.Panel,
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(0, y - 560), new Vector2(L, y));
            _lignes.Add(fondScroll.gameObject);
            var scrollGo = UiFactory.Rect(fondScroll.transform,
                "Scroll", Vector2.zero, Vector2.one,
                new Vector2(10, 8), new Vector2(-26, -8));
            var scroll = scrollGo.gameObject.AddComponent<ScrollRect>();
            var viewport = UiFactory.Rect(scrollGo, "Viewport",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            viewport.gameObject.AddComponent<RectMask2D>();
            int lignesEst = 0;
            foreach (string l in texte.Split('\n'))
                lignesEst += 1 + l.Length / 110;
            float hauteur = lignesEst * 21f + 24f;
            var contenu = UiFactory.Rect(viewport, "TexteCredits",
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -hauteur), Vector2.zero);
            var label = UiFactory.Label(contenu, texte, 15, pal.Texte,
                Vector2.zero, Vector2.one,
                new Vector2(6, 6), new Vector2(-6, -6),
                TextAnchor.UpperLeft);
            label.verticalOverflow = VerticalWrapMode.Truncate;
            scroll.viewport = viewport; scroll.content = contenu;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            UiFactory.BarreDefilement(scroll, fondScroll.transform);
            y -= 576;
            BoutonLigne("Retour aux options", y, 0, L,
                        () => AllerPage(Page.Options));
        }

        // ===== Confirmations sélection / quitter =====
        void PageConfirmation(string titre, string question,
                              string libelleOui,
                              UnityEngine.Events.UnityAction confirmer)
        {
            Dimensionner(titre, 620f, 440f);
            var pal = AccessibiliteT5.Palette;
            const float L = 492f; // 620 - marges 64x2
            float y = -16f;
            Ligne(question, 18, pal.Texte, y, 84, largeur: L,
                  alignement: TextAnchor.UpperCenter);
            y -= 108;
            BoutonLigne(libelleOui, y, 0, L, confirmer, actif: true);
            y -= 64;
            BoutonLigne("Annuler", y, 0, L,
                        () => AllerPage(Page.Menu));
        }

        // Sauvegarde avant sortie via le pont existant. Sans
        // pont (accueil, aucun personnage chargé), rien à
        // sauver. Sauvegarde refusée (verrou) = sortie annulée,
        // message visible, fichier intact.
        bool SauverAvantSortie()
        {
            var pont = PontEvenementsT5.Instance;
            if (pont == null) return true;
            if (pont.SauverTout()) return true;
            _message.text = "Sauvegarde refusée : sortie annulée, "
                            + "ta partie reste ouverte.";
            return false;
        }

        void ConfirmerSelection()
        {
            if (!SauverAvantSortie()) return;
            Fermer();
            SceneManager.LoadScene(SceneAccueil);
        }

        void ConfirmerQuitter()
        {
            if (!SauverAvantSortie()) return;
            OuvertureFenetresAubelia.Quitter();
        }
    }
}
