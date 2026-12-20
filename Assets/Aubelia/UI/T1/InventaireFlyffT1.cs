// Inventaire Flyff T1 RÉEL, branché sur l'état porté (EtatInventaire-
// Equipement + CatalogueItems 66 équipements/6 kits + ForgeAubelia lueur).
// Structure Flyff validée par Dave : fenêtre verticale, équipement de
// CHAQUE CÔTÉ du personnage, recherche, grille avec quantités, or en bas.
// Différence avec InventoryFlyffWindow existante (8 cases, données
// d'exemple) : ici les 11 slots Godot (masque/cape/ceinture inclus),
// icônes réelles, badge +N, lueur dessinée, tooltip complet, équiper/
// retirer/utiliser en un clic. Couleurs obsidienne/or contraste doux.
// Fini Flyff 2026-12-17 soir (Dave : « pas l'apparence Flyff,
// feel pas fini ») : fenêtre verticale 640 cadre ornemental
// window_frame + double liseret, plaque titre centrée, scène
// inset peinte (village de nuit) + socle/halo sous le VRAI
// personnage sculpté, cases item_slot carrées peintes partout
// (4+4 côtés, rangée 3 du bas, sac 6 colonnes cases 80, icônes
// du bas), aucun label dans les cases pleines (survol+détail),
// recherche inset icône+X, onglets peints, détail inset, grand
// cadre or + boutons icônes filtres. Assets peints existants
// seulement (window_frame_slice = redimensionnement 9-slice de
// l'art Godot), code = layout/teinte, UiFactory inchangé.
// (ApercuPersonnageInventaireAubelia : sexe/classe/cheveux +
// équipement porté sur les pièces réelles du rig, glisser = tourner)
// au lieu de l'ancien portrait sprite fixe.
// Grille du sac comme Godot/Flyff : 6 colonnes de cases CARRÉES
// égales de gauche à droite, toujours au moins 24 cases (4 rangées,
// vides comprises), écart 7, quantité verte en bas à gauche.
// Touche I / B. Aucun design par code : art peint + modèle existants,
// palette + icônes/lueurs images, code = intégration/recoloration.
// Débordements corrigés 2026-12-17 (capture Dave 19 h 05) : labels de
// slots lisibles (cases élargies, 13 px), icônes matériaux/consommables
// Godot copiées dans AubeliaItems (37 manquantes, plus de noms en texte
// dans les cases), détail du bas contenu (wrap + best-fit + truncate,
// jamais sur l'or ni le bouton), labels de boutons/onglets/X contenus
// (l'inset 18 d'UiFactory écrasait les petits boutons).
using System;
using System.Collections.Generic;
using System.Linq;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.PortComplet.InterfaceEquipement;
using Aubelia.UI.T5;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Aubelia.UI.T1
{
    public class InventaireFlyffT1 : MonoBehaviour
    {
        CoordinateurT1 _coord;
        GameObject _root;
        RectTransform _grille;
        Text _or, _tooltip, _titrePerso, _kitTexte;
        Button _boutonAction;
        InputField _champRecherche;
        ApercuPersonnageInventaireAubelia _apercu;
        readonly List<Button> _boutonsOnglets = new();
        readonly List<(Button bouton, string filtre)> _boutonsIcones = new();
        readonly Dictionary<string, Sprite> _iconesHud = new();
        ScrollRect _scrollSac;
        string _selectionId = "", _recherche = "", _filtre = "Tout";
        readonly List<GameObject> _cellules = new();
        readonly Dictionary<string, Sprite> _icones = new();

        static readonly (string libelle, string filtre)[] Onglets =
        { ("Tout","Tout"), ("Arme","arme"), ("Équip.","armure"),
          ("Conso.","consommable"), ("Mater.","materiau"), ("Divers","divers") };
        // Flyff : 4 cases carrées de chaque côté du personnage,
        // rangée de 3 sous lui (11 slots Godot, aucun label dans
        // les cases pleines : nom au survol + détail au clic).
        static readonly string[] Gauche =
            { "arme", "coiffe", "masque", "armure" };
        static readonly string[] Droite =
            { "bouclier", "collier", "anneau", "cape" };
        static readonly string[] Bas =
            { "gants", "ceinture", "bottes" };
        // Grille du sac (Godot hud.gd : INV_SLOT carré, 6 colonnes,
        // séparation 7, grille toujours pleine jusqu'à 24 cases).
        // Largeur utile : fenêtre 548 - marges sac 28 - inset scroll
        // 16 - réserve barre de défilement 18 = 486. La case est
        // calculée depuis cette largeur pour remplir exactement de
        // gauche à droite, sans dépasser sous la barre.
        const int ColonnesSac = 6;
        const int CasesMinSac = 24;
        const float EcartCasesSac = 7f;
        const float LargeurGrilleSac = 529f; // 6 cases de 80 + écarts
        const float CaseSac =
            (LargeurGrilleSac - (ColonnesSac + 1) * EcartCasesSac)
            / ColonnesSac; // 80 : largeur = hauteur, partout

        // Contenir un texte dans son cadre : wrap + réduction auto
        // bornée + troncature verticale. UiFactory.Label laisse
        // verticalOverflow=Overflow (le texte déborde sur les voisins)
        // et UiFactory.Button inset le label de 18 px par côté (onglet
        // de 83 px = label de 47 px, X de 36 px = label de 0 px).
        // Correction LOCALE inventaire, UiFactory/HUD inchangés.
        static void Contenir(Text t, int min = 10)
        {
            if (t == null) return;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = min;
            t.resizeTextMaxSize = t.fontSize;
        }
        static void ContenirBouton(Button b, int min = 11)
        {
            var t = b != null ? b.GetComponentInChildren<Text>() : null;
            if (t == null) return;
            float insetX = (t.text ?? "").Trim().Length <= 1 ? 6f : 16f;
            t.rectTransform.offsetMin = new Vector2(insetX, 6);
            t.rectTransform.offsetMax = new Vector2(-insetX, -6);
            Contenir(t, min);
        }


        // ===== Fini Flyff peint (2026-12-17 soir, Dave : « pas
        // l'apparence Flyff, feel pas fini ») : seuls les assets
        // peints existants sont posés (item_slot, window_frame,
        // panel/bouton/titre du kit, icônes HUD, fond village du
        // menu Échap), le code ne fait que layout/teinte. =====
        static readonly Color TeinteCaseVide =
            new Color(0.60f, 0.56f, 0.52f, 0.94f);
        static readonly Color TeinteCasePleine =
            new Color(1.06f, 0.99f, 0.89f, 1f);
        static readonly Color TeinteCaseChoisie =
            new Color(1.50f, 1.28f, 0.82f, 1f);

        // Teinte de case selon rareté : le cadre doré peint prend
        // la couleur du palier (rare bleu, épique violet,
        // légendaire or éclatant), commun = or Aubelia d'origine.
        static Color TeinteCase(ItemDef def,
                                bool selectionne)
        {
            if (selectionne) return TeinteCaseChoisie;
            if (def == null) return TeinteCasePleine;
            return def.Rarete switch
            {
                1 => new Color(0.82f, 0.95f, 1.28f, 1f),
                2 => new Color(1.05f, 0.88f, 1.30f, 1f),
                >= 3 => new Color(1.38f, 1.20f, 0.80f, 1f),
                _ => TeinteCasePleine,
            };
        }

        // Case carrée item_slot peinte (équipement = sac = icônes
        // du bas, même art, même taille de famille Flyff).
        static Image CasePeinte(Transform parent, string nom,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax,
            Color teinte)
        {
            var img = UiFactory.Panel(parent, nom, teinte,
                                      aMin, aMax, oMin, oMax);
            var sp = UiFactory.SpritePeint("item_slot");
            if (sp != null) { img.sprite = sp; img.type = Image.Type.Simple; }
            var ombre = img.gameObject.AddComponent<Shadow>();
            ombre.effectColor = new Color(0.10f, 0.07f, 0.05f, 0.45f);
            ombre.effectDistance = new Vector2(2.5f, -3.5f);
            ombre.useGraphicAlpha = true;
            return img;
        }

        // Panneau inset peint (profondeur) : fond de zone/recherche/
        // détail/or, jamais un aplat plat.
        static Image Plaque(Transform parent, string nom,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax,
            Color? teinte = null)
        {
            var img = UiFactory.FramedPanel(parent, nom,
                AubeliaPalette.Panel, aMin, aMax, oMin, oMax);
            HabillageMenuAubelia.Panneau(img,
                teinte ?? new Color(0.98f, 0.91f, 0.83f, 0.98f));
            return img;
        }

        // Cadre ornemental window_frame (dérivé 9-slice par
        // redimensionnement de l'art Godot existant) en surimpression.
        static Image CadreOrnemental(Transform parent, string nom,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax,
            float bordure = 36f)
        {
            var img = UiFactory.Panel(parent, nom,
                new Color(1.12f, 1.02f, 0.88f, 1f),
                aMin, aMax, oMin, oMax);
            var sp = UiFactory.SpritePeint("window_frame_slice",
                new Vector4(bordure, bordure, bordure, bordure));
            if (sp != null) { img.sprite = sp; img.type = Image.Type.Sliced; }
            else img.color = new Color(0, 0, 0, 0);
            img.raycastTarget = false;
            return img;
        }

        Sprite IconeHud(string nom)
        {
            if (!_iconesHud.TryGetValue(nom, out var sp))
            {
                var tex = Resources.Load<Texture2D>("AubeliaHud/" + nom);
                sp = tex == null ? null : Sprite.Create(tex,
                    new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f), 100f);
                _iconesHud[nom] = sp;
            }
            return sp;
        }

        Image PoseIconeHud(Transform parent, string nom,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var img = UiFactory.Panel(parent, "Icone_" + nom,
                Color.white, aMin, aMax, oMin, oMax);
            img.sprite = IconeHud(nom);
            img.preserveAspect = true;
            img.raycastTarget = false;
            if (img.sprite == null) img.gameObject.SetActive(false);
            return img;
        }

        // Tooltip au survol (Flyff) : le nom vit ici et dans le
        // détail du bas, plus en label dans la case.
        void Survol(GameObject go, Func<string> texte)
        {
            var declencheur = go.AddComponent<EventTrigger>();
            var entree = new EventTrigger.Entry
                { eventID = EventTriggerType.PointerEnter };
            entree.callback.AddListener(_ =>
            { if (_tooltip != null) _tooltip.text = texte(); });
            declencheur.triggers.Add(entree);
        }

        public bool EstOuvert => _root != null && _root.activeSelf;
        public event Action<string> Message;

        public void Brancher(CoordinateurT1 coord)
        {
            _coord = coord;
            if (_root == null) Construire();
            Rafraichir();
        }
        public void Ouvrir() { _root.SetActive(true); Rafraichir(); }
        public void Fermer()
        {
            if (_apercu != null) _apercu.Masquer();
            if (_root != null) _root.SetActive(false);
        }

        // Remplacee/desactivee par une autre tranche : jamais
        // affichee figee (audit interface 2026-12-16).
        void OnDisable()
        {
            if (_apercu != null) _apercu.Masquer();
            if (_root != null) _root.SetActive(false);
        }
        public void Basculer() { if (EstOuvert) Fermer(); else Ouvrir(); }

        void Update()
        {
            if (_root == null) return;
            // Saisie recherche : les lettres vont au champ (taper
            // "bottes"/"potion" ne ferme plus via B/I), Echap defocus
            // d'abord, un second Echap ferme la fenetre.
            if (_champRecherche != null && _champRecherche.isFocused)
            {
                if (UiFactory.KeyPressed(Key.Escape))
                {
                    UiFactory.ConsommerEscape();
                    _champRecherche.DeactivateInputField();
                }
                return;
            }
            if (AccessibiliteT5.Appuyee("inventaire")
                || UiFactory.KeyPressed(Key.B)) Basculer(); // B = alias sac
            if (EstOuvert && UiFactory.EscapeFerme()) Fermer();
        }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaInventaireT1Canvas", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Fenêtre verticale Flyff 640 de large, hauteur étirée
            // sur l'écran (marges 16) : titre/or jamais coupés,
            // seule la grille du sac absorbe la différence.
            var win = UiFactory.FramedPanel(canvasGo.transform, "Inventaire",
                AubeliaPalette.PanelDeep, new Vector2(1, 0), new Vector2(1, 1),
                new Vector2(-672, 16), new Vector2(-32, -16), AubeliaPalette.Gold);
            _root = win.gameObject;
            // Kit peint Flyff/Godot : panneau profondeur relevé chaud
            // (plus le noir plat), double liseret intérieur + grain,
            // cadre ornemental window_frame par-dessus les marges,
            // plaque de titre centrée à ornements d'extrémité.
            HabillageMenuAubelia.Panneau(win,
                new Color(1.20f, 1.07f, 0.90f, 1f));
            HabillageMenuAubelia.Profondeur(win.transform, 10f);
            CadreOrnemental(win.transform, "CadreFenetreFlyff",
                Vector2.zero, Vector2.one,
                new Vector2(3, 3), new Vector2(-3, -3));
            // Géométrie titre standardisée 2026-12-17 soir (même
            // que UiFactory.BarreTitreFenetre) : barre -14..-66
            // (marge haute claire 14, pas collée au liseret du
            // cadre), titre -18..-62, X centré sur la barre.
            var plaqueTitre = HabillageMenuAubelia.BarreTitre(
                win.transform, "BarreTitreInventaire",
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(86, -66), new Vector2(-86, -14));
            if (plaqueTitre != null)
                plaqueTitre.color = new Color(1.16f, 1.05f, 0.90f, 1f);
            UiFactory.CentrerTitreFenetre(UiFactory.Label(win.transform, "Inventaire", 32,
                AubeliaPalette.GoldBright,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(86, -62),
                new Vector2(-86, -18), TextAnchor.MiddleCenter,
                FontStyle.Bold), 86f, 20);
            // X dans une case item_slot peinte, comme les slots.
            var caseX = CasePeinte(win.transform, "Fermer",
                new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-54, -60), new Vector2(-14, -20),
                TeinteCasePleine);
            Contenir(UiFactory.Label(caseX.transform, "X", 19,
                AubeliaPalette.Cream, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter,
                FontStyle.Bold), 14);
            var fermer = caseX.gameObject.AddComponent<Button>();
            fermer.targetGraphic = caseX;
            UiFactory.EtatsBouton(fermer);
            fermer.onClick.AddListener(Fermer);
            Survol(caseX.gameObject, () => "Fermer l'inventaire (I)");

            ConstruirePaperDoll(win.transform);
            ConstruireRecherche(win.transform);
            ConstruireGrille(win.transform);
            ConstruirePied(win.transform);
            _root.SetActive(false);
        }

        void ConstruirePaperDoll(Transform win)
        {
            // Zone personnage Flyff : scène inset au centre (fond
            // village peint du menu Échap, cadre ornemental), cases
            // carrées 64 de chaque côté + rangée du bas, plaque
            // nom/kit sous la scène. Hauteur 400.
            var zone = Plaque(win, "Personnage",
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(14, -464), new Vector2(-14, -70),
                new Color(0.96f, 0.89f, 0.81f, 0.98f));
            // Scène présentable derrière le vrai personnage 3D :
            // peinture du village de nuit (asset existant), recadrée
            // par UV sans déformation, teinte douce chaude.
            var fondTex = Resources.Load<Texture2D>(
                "MenuAccueil/fond-menu-esc");
            if (fondTex != null)
            {
                var fondRt = UiFactory.Rect(zone.transform, "ScenePersonnage",
                    new Vector2(0, 0), new Vector2(1, 1),
                    new Vector2(86, 152), new Vector2(-86, -12));
                var fond = fondRt.gameObject.AddComponent<RawImage>();
                fond.texture = fondTex;
                fond.uvRect = new Rect(0f, 0.023f, 1f, 0.954f);
                fond.color = new Color(0.94f, 0.90f, 0.88f, 1f);
                fond.raycastTarget = false;
            }
            CadreOrnemental(zone.transform, "CadreScene",
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(82, 148), new Vector2(-82, -8), 30f);
            // Vrai personnage sculpté porté (socle/halo peints dans
            // l'aperçu), look équipement conservé, glisser = tourner.
            _apercu = zone.gameObject
                .AddComponent<ApercuPersonnageInventaireAubelia>();
            _apercu.Construire(zone.transform);
            // Plaque nom/kit sous la scène, au-dessus de la rangée
            // d'équipement du bas (jamais sur les bottes).
            var plaqueNom = HabillageMenuAubelia.BarreTitre(
                zone.transform, "PlaqueNom",
                new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(-196, 100), new Vector2(196, 146));
            if (plaqueNom != null)
                plaqueNom.color = new Color(1.10f, 1.0f, 0.88f, 1f);
            _titrePerso = UiFactory.Label(zone.transform, "", 17,
                AubeliaPalette.Cream,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(-186, 123), new Vector2(186, 145),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.ContenirUneLigne(_titrePerso, 12);
            _kitTexte = UiFactory.Label(zone.transform, "", 13,
                AubeliaPalette.CreamDim,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(-186, 99), new Vector2(186, 120),
                TextAnchor.MiddleCenter);
            UiFactory.ContenirUneLigne(_kitTexte, 11);
            zone.gameObject.name = "Personnage";
            _zonePaperDoll = zone.transform;
        }
        Transform _zonePaperDoll;

        void ConstruireRecherche(Transform win)
        {
            // Recherche inset peinte : icône sac à gauche, champ
            // intégré, X d'effacement à droite (Flyff).
            var fond = Plaque(win, "Recherche",
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(14, -514), new Vector2(-14, -474));
            PoseIconeHud(fond.transform, "icon_bag",
                new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(9, -15), new Vector2(39, 15));
            var input = fond.gameObject.AddComponent<InputField>();
            _champRecherche = input;
            var ph = UiFactory.Label(fond.transform,
                "Rechercher un objet...", 16,
                AubeliaPalette.CreamDim, Vector2.zero, Vector2.one,
                new Vector2(48, 0), new Vector2(-48, 0));
            var txt = UiFactory.Label(fond.transform, "", 16,
                AubeliaPalette.Cream, Vector2.zero, Vector2.one,
                new Vector2(48, 0), new Vector2(-48, 0));
            UiFactory.ContenirUneLigne(ph, 12); UiFactory.ContenirUneLigne(txt, 12);
            input.textComponent = txt; input.placeholder = ph;
            input.onValueChanged.AddListener(v =>
            {
                _recherche = v ?? "";
                if (_scrollSac != null)
                    _scrollSac.verticalNormalizedPosition = 1f;
                Rafraichir();
            });
            var effacer = UiFactory.Button(fond.transform, "X", 15,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f),
                new Vector2(-42, -16), new Vector2(-8, 16));
            ContenirBouton(effacer, 12);
            effacer.onClick.AddListener(() =>
            { _champRecherche.text = ""; });
            Survol(effacer.gameObject, () => "Effacer la recherche");
            // Onglets filtres peints (art bouton du kit, teinte
            // d'état : actif or chaud, inactif atténué).
            float w = 612f / Onglets.Length; // 102, fenêtre 640
            for (int i = 0; i < Onglets.Length; i++)
            {
                string filtre = Onglets[i].filtre;
                var b = UiFactory.Button(win, Onglets[i].libelle, 15,
                    new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(14 + i * w, -558),
                    new Vector2(14 + (i + 1) * w, -520));
                HabillageMenuAubelia.Bouton(b.GetComponent<Image>(),
                    HabillageMenuAubelia.TeinteAttenuee);
                b.onClick.AddListener(() =>
                {
                    _filtre = filtre;
                    if (_scrollSac != null)
                        _scrollSac.verticalNormalizedPosition = 1f;
                    Rafraichir();
                });
                ContenirBouton(b, 11);
                _boutonsOnglets.Add(b);
            }
        }

        void ConstruireGrille(Transform win)
        {
            // Sac inset peint avec profondeur intérieure, grille
            // 6 colonnes de cases carrées 80 centrée, barre de
            // défilement or à droite.
            var fond = Plaque(win, "Sac",
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(14, 150), new Vector2(-14, -566),
                new Color(0.94f, 0.88f, 0.80f, 0.98f));
            HabillageMenuAubelia.Profondeur(fond.transform, 8f);
            var scrollGo = UiFactory.Rect(fond.transform, "Scroll",
                Vector2.zero, Vector2.one, new Vector2(10, 8),
                new Vector2(-26, -8));
            var scroll = scrollGo.gameObject.AddComponent<ScrollRect>();
            var viewport = UiFactory.Rect(scrollGo, "Viewport",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            viewport.gameObject.AddComponent<RectMask2D>();
            var surfaceDepot = viewport.gameObject.AddComponent<Image>();
            surfaceDepot.color = new Color(1f, 1f, 1f, 0f);
            surfaceDepot.raycastTarget = true;
            viewport.gameObject.AddComponent<DeposerDansSacFlyffT1>()
                .Configurer(this);
            // Contenu ancré/pivoté en haut, centré dans le viewport
            // (576 - 529 = 47, marge 23) : jamais collé en bas ni
            // sous la barre de défilement.
            _grille = UiFactory.Rect(viewport, "Grille",
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(23, -400),
                new Vector2(23 + LargeurGrilleSac, 0));
            _grille.pivot = new Vector2(0, 1);
            scroll.viewport = viewport; scroll.content = _grille;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            _scrollSac = scroll;
            UiFactory.BarreDefilement(scroll, fond.transform);
        }

        void ConstruirePied(Transform win)
        {
            // Détail inset peint + bouton d'action peint : nom/
            // stats/kit/comparaison contenus, jamais sur l'or.
            Plaque(win, "Detail",
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(14, 64), new Vector2(-14, 142));
            _tooltip = UiFactory.Label(win,
                "Clique pour le détail.\nGlisse une pièce sur son slot pour l'équiper.",
                13, AubeliaPalette.Cream, new Vector2(0, 0),
                new Vector2(1, 0), new Vector2(32, 82),
                new Vector2(-204, 132), TextAnchor.UpperLeft);
            Contenir(_tooltip, 11);
            _boutonAction = UiFactory.Button(win, "Équiper", 17,
                new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-174, 76), new Vector2(-28, 126));
            ContenirBouton(_boutonAction, 13);
            _boutonAction.onClick.AddListener(ActionSelection);
            _boutonAction.interactable = false; // rien de selectionne
            HabillageMenuAubelia.Bouton(
                _boutonAction.GetComponent<Image>(),
                HabillageMenuAubelia.TeintePrimaire);
            // Barre du bas Flyff : grand cadre or à gauche (icône
            // peinte + montant), boutons icônes carrés à droite
            // (raccourcis filtres réels, synchronisés aux onglets).
            Plaque(win, "CadreOr",
                new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(14, 10), new Vector2(403, 58),
                new Color(1.12f, 1.02f, 0.86f, 1f));
            var iconeOr = UiFactory.Panel(win, "IconeOr", Color.white,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(26, 15),
                new Vector2(62, 51));
            iconeOr.sprite = UiFactory.SpritePeint("icon_gold");
            iconeOr.preserveAspect = true;
            iconeOr.raycastTarget = false;
            if (iconeOr.sprite == null)
                iconeOr.gameObject.SetActive(false);
            Contenir(UiFactory.Label(win, "Or", 19, AubeliaPalette.Gold,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(68, 12),
                new Vector2(108, 54), TextAnchor.MiddleCenter,
                FontStyle.Bold), 13);
            _or = UiFactory.Label(win, "0", 25, AubeliaPalette.GoldBright,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(112, 10),
                new Vector2(391, 56), TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.ContenirUneLigne(_or, 14);
            var iconesBas = new[]
            {
                ("icon_bag", "Tout", "Sac — tout afficher"),
                ("icon_attack", "arme", "Armes seulement"),
                ("icon_parry", "armure", "Équipement seulement"),
                ("icon_journal", "divers", "Divers seulement"),
            };
            for (int i = 0; i < iconesBas.Length; i++)
            {
                float x = 415 + i * 55; // dernier bouton finit à 626, dans la fenêtre
                var (icone, filtre, aide) = iconesBas[i];
                var caseBas = CasePeinte(win, "BoutonBas_" + filtre,
                    new Vector2(0, 0), new Vector2(0, 0),
                    new Vector2(x, 10), new Vector2(x + 46, 56),
                    TeinteCasePleine);
                PoseIconeHud(caseBas.transform, icone,
                    Vector2.zero, Vector2.one,
                    new Vector2(7, 7), new Vector2(-7, -7));
                var b = caseBas.gameObject.AddComponent<Button>();
                b.targetGraphic = caseBas;
                UiFactory.EtatsBouton(b);
                string captureFiltre = filtre, captureAide = aide;
                b.onClick.AddListener(() =>
                {
                    _filtre = captureFiltre;
                    _tooltip.text = captureAide;
                    if (_scrollSac != null)
                        _scrollSac.verticalNormalizedPosition = 1f;
                    Rafraichir();
                });
                Survol(caseBas.gameObject, () => captureAide);
                _boutonsIcones.Add((b, filtre));
            }
        }

        Sprite Icone(string itemId)
        {
            if (!_icones.TryGetValue(itemId, out var sp))
            { sp = AdaptateurInventaireFlyff.Icone(itemId); _icones[itemId] = sp; }
            return sp;
        }

        // Case d'équipement carrée 64 item_slot peinte, même art
        // que le sac. Pleine : icône seule centrée (Flyff), nom au
        // survol/détail. Vide : micro-libellé atténué en bas pour
        // retrouver le slot, cadre atténué.
        void CaseEquipement(string slot, Vector2 ancre,
                            Vector2 oMin, Vector2 oMax)
        {
            var etat = _coord.Joueur.Inventaire;
            etat.Equipe.TryGetValue(slot, out string itemId);
            var def = itemId != null ? CatalogueItems.Def(itemId) : null;
            bool selectionne = itemId != null && itemId == _selectionId
                               && _slotSelection == slot;
            var cellule = CasePeinte(_zonePaperDoll, "Equip_" + slot,
                ancre, ancre, oMin, oMax,
                def == null ? TeinteCaseVide
                            : TeinteCase(def, selectionne));
            _cellules.Add(cellule.gameObject);
            if (def != null)
            {
                var ic = UiFactory.Panel(cellule.transform, "Icone",
                    Color.white, new Vector2(0.5f, 0.5f),
                    new Vector2(0.5f, 0.5f),
                    new Vector2(-23, -23), new Vector2(23, 23));
                ic.sprite = Icone(itemId); ic.preserveAspect = true;
                ic.raycastTarget = false;
                LueurEtBadge(cellule.transform, itemId);
                cellule.gameObject.AddComponent<GlisserItemFlyffT1>()
                    .Configurer(itemId, Icone(itemId), slot);
            }
            else
                Contenir(UiFactory.Label(cellule.transform,
                    CatalogueItems.NomsSlots[slot], 9,
                    new Color(AubeliaPalette.CreamDim.r,
                              AubeliaPalette.CreamDim.g,
                              AubeliaPalette.CreamDim.b, 0.75f),
                    new Vector2(0, 0), new Vector2(1, 0),
                    new Vector2(13, 6), new Vector2(-13, 23),
                    TextAnchor.MiddleCenter), 8);
            var btn = cellule.gameObject.AddComponent<Button>();
            btn.targetGraphic = cellule;
            UiFactory.EtatsBouton(btn);
            cellule.gameObject.AddComponent<DeposerEquipementFlyffT1>()
                .Configurer(this, slot);
            string captureSlot = slot, captureItem = itemId;
            Survol(cellule.gameObject, () => captureItem != null
                ? NomItem(captureItem) + " — "
                  + CatalogueItems.NomsSlots[captureSlot] + " porté · glisser vers le sac pour retirer"
                : CatalogueItems.NomsSlots[captureSlot]
                  + " : emplacement vide");
            btn.onClick.AddListener(() =>
            {
                if (captureItem != null) Selectionner(captureItem, captureSlot);
                else _tooltip.text = CatalogueItems.NomsSlots[captureSlot] +
                                     " : emplacement vide";
            });
        }

        void LueurEtBadge(Transform parent, string itemId)
        {
            int plus = _coord.Joueur.Inventaire.Plus(itemId);
            if (plus <= 0) return;
            var lueur = AdaptateurInventaireFlyff.Lueur(_coord.Joueur.Forge, itemId);
            if (lueur != null)
            {
                var li = UiFactory.Panel(parent, "Lueur",
                    new Color(1f, 1f, 1f,
                        Mathf.Min(0.85f, ForgeAubelia.AlphaLueur(plus) * 2.5f)),
                    Vector2.zero, Vector2.one, new Vector2(-4, -4), new Vector2(4, 4));
                li.sprite = lueur; li.preserveAspect = true; li.raycastTarget = false;
            }
            // Badge haut-droit : la quantite xN garde le bas-droit
            // (avant les deux se chevauchaient, audit P2-1).
            Contenir(UiFactory.Label(parent, "+" + plus, 14,
                AubeliaPalette.GoldBright,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-34, -22),
                new Vector2(-3, -2), TextAnchor.MiddleRight, FontStyle.Bold), 11);
        }

        string Categorie(string itemId)
        {
            var def = CatalogueItems.Def(itemId);
            if (def != null)
                return def.Slot == "consommable" ? "consommable"
                     : def.Slot == "arme" ? "arme" : "armure";
            if (EtatInventaireEquipement.Consommables.ContainsKey(itemId))
                return "consommable";
            if (EtatInventaireEquipement.ValeursMateriaux.ContainsKey(itemId) ||
                EtatInventaireEquipement.PrixBoutique.ContainsKey(itemId))
                return "materiau";
            return "divers";
        }

        string NomItem(string itemId)
        {
            var def = CatalogueItems.Def(itemId);
            return def != null
                ? CatalogueItems.NomAffiche(itemId, _coord.Joueur.Inventaire.Plus(itemId))
                : NomJoueurAubelia.Nom(itemId);
        }

        // Recherche sans accents/casse : "epee" trouve "Epee",
        // "minerai de fer" trouve le materiau (nom affiche, pas id).
        static string Normaliser(string texte)
        {
            if (string.IsNullOrEmpty(texte)) return "";
            var sb = new System.Text.StringBuilder(texte.Length);
            foreach (char c in texte.Normalize(
                         System.Text.NormalizationForm.FormD))
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)
                    != System.Globalization.UnicodeCategory.NonSpacingMark)
                    sb.Append(char.ToLowerInvariant(c));
            return sb.ToString();
        }

        void Selectionner(string itemId, string slotPorte = null)
        {
            _selectionId = itemId;
            var def = CatalogueItems.Def(itemId);
            var etat = _coord.Joueur.Inventaire;
            if (def != null)
            {
                string kitNom = "";
                foreach (var kit in CatalogueItems.Kits)
                    if (kit.Id == def.Kit) kitNom = kit.Nom;
                // Kit + comparaison sur UNE ligne : le détail tient
                // dans son cadre du bas sans ligne coupée.
                string comparaison = ComparaisonPorte(itemId, def.Slot,
                    slotPorte).TrimStart('\n');
                string kitEtComparaison = string.Join(" · ",
                    new[] { string.IsNullOrEmpty(def.Kit) ? ""
                                : "Kit " + (kitNom.Length > 0 ? kitNom : def.Kit),
                            comparaison }
                    .Where(t => t.Length > 0));
                _tooltip.text =
                    $"{NomItem(itemId)}  [{CatalogueItems.NomsRaretes[def.Rarete]} · " +
                    $"{CatalogueItems.NomsSlots[def.Slot]} · Niv. {def.Niveau}]\n" +
                    CatalogueItems.TexteStats(itemId, etat.Plus(itemId)) +
                    (kitEtComparaison.Length > 0
                        ? "\n" + kitEtComparaison : "");
                // Stats en creme lisible ; la rarete est nommee en
                // texte et portee par le contour de la case.
                _tooltip.color = AubeliaPalette.Cream;
                _boutonAction.interactable = true;
                _boutonAction.GetComponentInChildren<Text>().text =
                    slotPorte != null ? "Retirer" : "Équiper";
            }
            else if (EtatInventaireEquipement.Consommables.TryGetValue(itemId, out var c))
            {
                _tooltip.text = $"{NomItem(itemId)} x{etat.Compte(itemId)}\n{c.Libelle}";
                _tooltip.color = AubeliaPalette.Cream;
                _boutonAction.interactable = true;
                _boutonAction.GetComponentInChildren<Text>().text = "Utiliser";
            }
            else
            {
                _tooltip.text = $"{NomItem(itemId)} x{etat.Compte(itemId)}\n" +
                    $"Revente : {etat.PrixRevente(itemId)} or pièce (marchand)";
                _tooltip.color = AubeliaPalette.Cream;
                _boutonAction.interactable = false; // materiau : rien a faire ici
                _boutonAction.GetComponentInChildren<Text>().text = "—";
            }
            _slotSelection = slotPorte;
            Rafraichir(); // surlignage de la case selectionnee
        }
        string _slotSelection;

        /// <summary>Équipe une pièce déposée sur son slot, via le vrai inventaire.</summary>
        public void DeposerSurSlot(string itemId, string slot)
            => DeposerSurSlot(itemId, slot, null);

        public void DeposerSurSlot(string itemId, string slot,
                                   string slotOrigine)
        {
            if (_coord == null || string.IsNullOrEmpty(itemId)) return;
            var def = CatalogueItems.Def(itemId);
            if (def == null || !CatalogueItems.EstEquipement(itemId)) return;
            if (!string.Equals(def.Slot, slot, StringComparison.Ordinal))
            {
                _tooltip.text = $"{NomItem(itemId)} ne va pas dans ce slot.";
                _tooltip.color = AubeliaPalette.Cream;
                return;
            }
            var etat = _coord.Joueur.Inventaire;
            if (slotOrigine == slot) return;
            if (slotOrigine != null
                && (!etat.Equipe.TryGetValue(slotOrigine, out var equipe)
                    || equipe != itemId)) return;
            if (slotOrigine != null) etat.RetirerSlot(slotOrigine);
            string message = etat.Equiper(itemId);
            Message?.Invoke(message);
            _selectionId = "";
            _slotSelection = null;
            Rafraichir();
        }

        public void DeposerDansSac(string itemId, string slotOrigine)
        {
            if (_coord == null || string.IsNullOrEmpty(slotOrigine)) return;
            var etat = _coord.Joueur.Inventaire;
            if (!etat.Equipe.TryGetValue(slotOrigine, out var equipe)
                || equipe != itemId) return;
            string message = etat.RetirerSlot(slotOrigine);
            Message?.Invoke(message);
            _selectionId = "";
            _slotSelection = null;
            Rafraichir();
        }

        /// <summary>Delta vs piece portee du meme slot (central dans
        /// un inventaire Flyff/MMORPG, absent avant : audit P1-7).</summary>
        string ComparaisonPorte(string itemId, string slot, string slotPorte)
        {
            if (slotPorte != null) return ""; // deja portee
            var etat = _coord.Joueur.Inventaire;
            if (!etat.Equipe.TryGetValue(slot, out string porteId)
                || string.IsNullOrEmpty(porteId) || porteId == itemId)
                return "\nSlot libre : rien de porté à comparer.";
            var candidat = CatalogueItems.StatsAvecPlus(
                itemId, etat.Plus(itemId));
            var porte = CatalogueItems.StatsAvecPlus(
                porteId, etat.Plus(porteId));
            var deltas = new List<string>();
            var cles = new HashSet<string>(candidat.Keys);
            cles.UnionWith(porte.Keys);
            foreach (string cle in cles)
            {
                int d = (candidat.TryGetValue(cle, out int c) ? c : 0)
                      - (porte.TryGetValue(cle, out int p) ? p : 0);
                if (d == 0) continue;
                string libelle = CatalogueItems.LibellesStats
                    .TryGetValue(cle, out var l) ? l : cle;
                deltas.Add((d > 0 ? "+" : "") + d + " " + libelle);
            }
            return $"\nPorté : {NomItem(porteId)} → " +
                   (deltas.Count > 0 ? string.Join(", ", deltas)
                                     : "stats identiques");
        }

        void ActionSelection()
        {
            if (string.IsNullOrEmpty(_selectionId) || _coord == null) return;
            string msg;
            if (_slotSelection != null)
                msg = _coord.Joueur.Inventaire.RetirerSlot(_slotSelection);
            else if (CatalogueItems.EstEquipement(_selectionId))
                msg = _coord.Joueur.Inventaire.Equiper(_selectionId);
            else if (EtatInventaireEquipement.Consommables.ContainsKey(_selectionId))
                msg = _coord.UtiliserConsommable(_selectionId);
            else return;
            Message?.Invoke(msg);
            _tooltip.text = msg;
            // Selection effacee apres action (audit P1-7 : recliquer
            // visait un slot vide, voire la NOUVELLE piece du slot).
            _selectionId = ""; _slotSelection = null;
            _boutonAction.interactable = false;
            _boutonAction.GetComponentInChildren<Text>().text = "—";
            Rafraichir();
        }

        public void Rafraichir()
        {
            if (_coord == null || _root == null) return;
            foreach (var c in _cellules) Destroy(c);
            _cellules.Clear();
            var j = _coord.Joueur;
            string classe = _coord.Catalogue.Classe(
                string.IsNullOrEmpty(j.EvolutionId) ? j.ClasseId : j.EvolutionId)?.nom
                ?? j.ClasseId;
            _titrePerso.text = $"{j.Nom} — {classe} — Niv. {j.Niveau}";
            // Vrai modèle : sexe/classe/évolution/cheveux +
            // équipement porté (différé si fenêtre fermée).
            if (_apercu != null) _apercu.Afficher(j, EstOuvert);
            for (int i = 0; i < _boutonsOnglets.Count && i < Onglets.Length; i++)
            {
                bool actif = Onglets[i].filtre == _filtre;
                _boutonsOnglets[i].GetComponent<Image>().color = actif
                    ? new Color(1.38f, 1.20f, 0.84f, 1f)
                    : new Color(0.80f, 0.76f, 0.72f, 0.96f);
                _boutonsOnglets[i].GetComponentInChildren<Text>().color =
                    actif ? AubeliaPalette.GoldBright : AubeliaPalette.Cream;
            }
            foreach (var (bouton, filtre) in _boutonsIcones)
                bouton.GetComponent<Image>().color = filtre == _filtre
                    ? TeinteCaseChoisie : TeinteCasePleine;
            // Cohérence de kit (règle Dave : kits complets même gamme)
            string meilleurKit = ""; int meilleur = 0;
            foreach (var kit in CatalogueItems.Kits)
            {
                int n = j.Inventaire.PiecesDuKit(kit.Id);
                if (n > meilleur) { meilleur = n; meilleurKit = kit.Nom; }
            }
            _kitTexte.text = meilleur > 0
                ? $"Kit {meilleurKit} {meilleur}/11 · " +
                  $"Atk +{j.Inventaire.StatEquipement("atk")} · " +
                  $"Déf +{j.Inventaire.StatEquipement("def")}"
                : "Aucune pièce de kit portée";
            for (int i = 0; i < Gauche.Length; i++)
                CaseEquipement(Gauche[i], new Vector2(0, 1),
                    new Vector2(12, -76 - i * 71),
                    new Vector2(76, -12 - i * 71));
            for (int i = 0; i < Droite.Length; i++)
                CaseEquipement(Droite[i], new Vector2(1, 1),
                    new Vector2(-76, -76 - i * 71),
                    new Vector2(-12, -12 - i * 71));
            for (int i = 0; i < Bas.Length; i++)
                CaseEquipement(Bas[i], new Vector2(0.5f, 0),
                    new Vector2(-106 + i * 74, 28),
                    new Vector2(-42 + i * 74, 92));

            // Grille du sac
            var affiches = new List<KeyValuePair<string, int>>();
            foreach (var kv in j.Inventaire.Sac)
            {
                if (_filtre != "Tout" && Categorie(kv.Key) != _filtre) continue;
                if (!string.IsNullOrEmpty(_recherche) &&
                    Normaliser(NomItem(kv.Key)).IndexOf(
                        Normaliser(_recherche),
                        StringComparison.Ordinal) < 0) continue;
                affiches.Add(kv);
            }
            affiches.Sort((a, b) => string.Compare(NomItem(a.Key), NomItem(b.Key),
                                                    StringComparison.Ordinal));
            // Cases carrées égales de gauche à droite, grille
            // toujours pleine comme Godot : au moins 24 cases
            // (4 rangées de 6, vides comprises), puis rangées
            // complètes supplémentaires au besoin.
            int cases = Math.Max(CasesMinSac,
                Mathf.CeilToInt(affiches.Count / (float)ColonnesSac)
                * ColonnesSac);
            int lignes = cases / ColonnesSac;
            _grille.offsetMin = new Vector2(23,
                -(lignes * (CaseSac + EcartCasesSac) + EcartCasesSac));
            _grille.offsetMax = new Vector2(23 + LargeurGrilleSac, 0);
            for (int i = 0; i < cases; i++)
            {
                int col = i % ColonnesSac, ligne = i / ColonnesSac;
                var pos = new Vector2(
                    EcartCasesSac + col * (CaseSac + EcartCasesSac),
                    -EcartCasesSac - ligne * (CaseSac + EcartCasesSac));
                var coinBas = pos + new Vector2(0, -CaseSac);
                var coinHaut = pos + new Vector2(CaseSac, 0);
                if (i >= affiches.Count)
                {
                    // Case vide : même carré, fond atténué, ne capte
                    // pas les clics (le défilement reste libre).
                    var vide = CasePeinte(_grille,
                        "CaseVide_" + i,
                        new Vector2(0, 1), new Vector2(0, 1),
                        coinBas, coinHaut, TeinteCaseVide);
                    vide.raycastTarget = false;
                    _cellules.Add(vide.gameObject);
                    continue;
                }
                string itemId = affiches[i].Key;
                var def = CatalogueItems.Def(itemId);
                bool selectionne = itemId == _selectionId;
                var cellule = CasePeinte(_grille, "Item_" + itemId,
                    new Vector2(0, 1), new Vector2(0, 1),
                    coinBas, coinHaut, TeinteCase(def, selectionne));
                _cellules.Add(cellule.gameObject);
                var icone = Icone(itemId);
                if (icone != null)
                {
                    // Icône carrée centrée, place gardée en bas pour
                    // la quantité (Godot : 40x40 dans un slot 56).
                    var ic = UiFactory.Panel(cellule.transform, "Icone", Color.white,
                        new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        new Vector2(-24, -20), new Vector2(24, 28));
                    ic.sprite = icone; ic.preserveAspect = true; ic.raycastTarget = false;
                    LueurEtBadge(cellule.transform, itemId);
                }
                else
                    // Repli texte seulement si aucune icône peinte
                    // n'existe (objet de quête inconnu) : contenu
                    // dans la case, au-dessus de la quantité.
                    Contenir(UiFactory.Label(cellule.transform,
                        NomItem(itemId), 12,
                        AubeliaPalette.Cream, Vector2.zero, Vector2.one,
                        new Vector2(10, 24), new Vector2(-10, -8),
                        TextAnchor.MiddleCenter), 10);
                if (affiches[i].Value > 1)
                    // Quantité verte en bas à gauche, comme Godot.
                    Contenir(UiFactory.Label(cellule.transform,
                        "x" + affiches[i].Value, 16,
                        AubeliaPalette.Hex("8FE388"),
                        new Vector2(0, 0), new Vector2(0, 0),
                        new Vector2(14, 5), new Vector2(61, 27),
                        TextAnchor.MiddleLeft, FontStyle.Bold), 11);
                var btn = cellule.gameObject.AddComponent<Button>();
                btn.targetGraphic = cellule;
                UiFactory.EtatsBouton(btn);
                string capture = itemId;
                int captureQte = affiches[i].Value;
                cellule.gameObject.AddComponent<GlisserItemFlyffT1>()
                    .Configurer(capture, icone);
                Survol(cellule.gameObject, () => NomItem(capture)
                    + (captureQte > 1 ? " x" + captureQte : "")
                    + " — clic : détail · glisser sur un slot : équiper · double-clic : utiliser");
                float dernierClic = -1f;
                btn.onClick.AddListener(() =>
                {
                    Selectionner(capture);
                    if (Time.unscaledTime - dernierClic < 0.35f) ActionSelection();
                    dernierClic = Time.unscaledTime;
                });
            }
            _or.text = j.Inventaire.Or.ToString("N0");
        }
    }

}
