// Fenêtre Forge + Marchands + Matériaux + Kits T3 (touche F, remplace
// la fenêtre forge T1). Onglet Forge refait façon Diablo 4
// (2026-12-17) : grand slot central « enclume » où l'on glisse une
// pièce depuis la liste (drag-drop réel + clic secours), choix à
// droite (amélioration +10 : chance, avant/après, matériaux
// possédés/requis, or, confirmer, échec doux ; accordage/
// sertissage existant), feedback succès/échec. Onglets Marchands
// (ville + comptoirs 15/25/45, achat/vente, stocks), Matériaux
// (T1-T6, sources, sac) et Kits inchangés. Économie existante
// ForgeAubelia/ForgeT3 via CoordinateurT3, aucun prix inventé.
// Polish : kit peint récent obsidienne/or chaud
// (HabillageMenuAubelia), icônes/lueurs peintes existantes
// (AubeliaItems, AubeliaForge, item_slot) : aucun design par code.
// Débordements corrigés 2026-12-17 (capture Dave 19 h 05) : tous les
// textes contenus dans leurs cadres (wrap + best-fit borné + truncate,
// labels de boutons/onglets/X dés-insetés), icône matériau peinte sur
// la ligne de coût d'amélioration et dans les listes Marchands/
// Matériaux (37 icônes Godot copiées dans AubeliaItems), cartes
// d'accordage rééquilibrées (coût 2 lignes jamais coupé), pied de
// liste des pièces sur une ligne contenue.
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T3Quetes;
using Aubelia.UI.T5;
using Aubelia.PortComplet.InterfaceEquipement;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Aubelia.UI.T3
{
    public class FenetreForgeMarchandsT3 : MonoBehaviour
    {
        CoordinateurT3 _coord;
        GameObject _root;
        GameObject _forgeRoot;
        GameObject _fondListeGo, _fondDetailGo;
        Canvas _canvasForge;
        RectTransform _liste;
        Text _titre, _message, _or, _detail;
        readonly List<GameObject> _lignes = new List<GameObject>();
        string _onglet = "Forge";
        string _marchandId = "marchand_ville";
        string _pieceSelectionnee = "";
        readonly System.Collections.Generic.List<Button> _boutonsOnglets =
            new System.Collections.Generic.List<Button>();
        static readonly string[] Onglets =
            { "Forge", "Marchands", "Matériaux", "Kits" };

        /// <summary>Forge verrouillee (quete de Bram, niveau 3) :
        /// l'assembleur/toast l'annonce, la fenetre ne s'ouvre pas
        /// par F avant le deblocage (meme regle que la forge T1).</summary>
        public event System.Action<string> MessageVerrou;

        public bool EstOuverte => _root != null && _root.activeSelf;

        // Contenir un texte dans son cadre (même correction locale
        // que l'inventaire, UiFactory/HUD inchangés) : UiFactory
        // laisse verticalOverflow=Overflow et inset les labels de
        // boutons de 18 px par côté (X de 36 px = label de 0 px).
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

        bool _branche;
        public void Brancher(CoordinateurT3 coord)
        {
            _coord = coord;
            if (_root == null) Construire();
            if (!_branche) // pas d'abonnements empiles (audit P2-5)
            {
                _branche = true;
                _coord.EtatChange += () => { if (EstOuverte) Rafraichir(); };
            }
            Rafraichir();
        }

        public void Ouvrir(string onglet = "Forge")
        {
            if (_root == null) Construire();
            _onglet = onglet; _root.SetActive(true); Rafraichir();
        }
        public void Fermer() { if (_root != null) _root.SetActive(false); }

        // Remplacee/desactivee par une autre tranche : jamais
        // affichee figee (audit interface 2026-12-16).
        void OnDisable() { if (_root != null) _root.SetActive(false); }
        public void Basculer()
        {
            if (EstOuverte) { Fermer(); return; }
            if (_coord != null && _coord.Joueur != null
                && !_coord.Joueur.ADeblocage("forge"))
            {
                MessageVerrou?.Invoke(
                    "Forge verrouillée — quête de Bram, niveau 3.");
                return;
            }
            Ouvrir();
        }

        void Update()
        {
            if (_root == null) return;
            if (EstOuverte) AjusterForgeDiablo();
            if (AccessibiliteT5.Appuyee("forge")) Basculer();
            if (EstOuverte && UiFactory.EscapeFerme()) Fermer();
        }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaForgeT3Canvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            _canvasForge = canvas;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 46;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f; // hauteur: fenetre 960 jamais coupee en large

            var win = UiFactory.FramedPanel(canvasGo.transform, "ForgeMarchandsT3",
                AubeliaPalette.PanelDeep, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-620, -480),
                new Vector2(620, 480), AubeliaPalette.Gold);
            UiFactory.ContenirFenetre(win.gameObject, 1240f, 960f);
            _root = win.gameObject;
            // Kit peint récent (polish 2026-12-17) : panneau
            // obsidienne/or chaud + barre de titre ornementale.
            HabillageMenuAubelia.Panneau(win);
            HabillageMenuAubelia.BarreTitre(win.transform,
                "BarreTitreForge", new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(24, -66), new Vector2(-24, -14));
            _titre = UiFactory.Label(win.transform, "Forge des Mines",
                27, AubeliaPalette.GoldBright, new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(56, -62), new Vector2(-360, -18),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.CentrerTitreFenetre(_titre, 240f, 16);
            _or = UiFactory.Label(win.transform, "", 19,
                AubeliaPalette.GoldBright, new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-340, -62), new Vector2(-124, -18),
                TextAnchor.MiddleRight, FontStyle.Bold);
            UiFactory.ContenirUneLigne(_or, 13);
            var fermer = UiFactory.Button(win.transform, "X", 18,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-92, -60),
                new Vector2(-56, -24));
            ContenirBouton(fermer, 14);
            fermer.onClick.AddListener(Fermer);

            for (int i = 0; i < Onglets.Length; i++)
            {
                string o = Onglets[i];
                var b = UiFactory.Button(win.transform, o, 16,
                    new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(64 + i * 154, -118),
                    new Vector2(206 + i * 154, -78));
                HabillageMenuAubelia.Onglet(b.GetComponent<Image>());
                ContenirBouton(b, 12);
                b.onClick.AddListener(() => { _onglet = o; Rafraichir(); });
                _boutonsOnglets.Add(b);
            }

            var fond = UiFactory.FramedPanel(win.transform, "Liste",
                AubeliaPalette.Panel, new Vector2(0, 0), new Vector2(0, 1),
                new Vector2(64, 28), new Vector2(760, -128));
            _fondListeGo = fond.gameObject;
            HabillageMenuAubelia.Panneau(fond);
            var scrollGo = UiFactory.Rect(fond.transform, "Scroll",
                Vector2.zero, Vector2.one, new Vector2(6, 6), new Vector2(-6, -6));
            var scroll = scrollGo.gameObject.AddComponent<ScrollRect>();
            var viewport = UiFactory.Rect(scrollGo, "Viewport",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            viewport.gameObject.AddComponent<RectMask2D>();
            _liste = UiFactory.Rect(viewport, "Lignes",
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -600),
                Vector2.zero);
            scroll.viewport = viewport; scroll.content = _liste;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            UiFactory.BarreDefilement(scroll, fond.transform);

            var fondDetail = UiFactory.FramedPanel(win.transform, "Detail",
                AubeliaPalette.Panel, new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(776, 96), new Vector2(-64, -128));
            _fondDetailGo = fondDetail.gameObject;
            HabillageMenuAubelia.Panneau(fondDetail);
            // Inset haut renforcé : la première ligne touchait le
            // cadre ornemental du panneau (capture 2026-12-17).
            _detail = UiFactory.Label(fondDetail.transform, "", 15,
                AubeliaPalette.Cream, Vector2.zero, Vector2.one,
                new Vector2(16, 14), new Vector2(-16, -20),
                TextAnchor.UpperLeft);
            Contenir(_detail, 12);
            _message = UiFactory.Label(win.transform, "", 16,
                AubeliaPalette.GoldBright, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(776, 28), new Vector2(-64, 90),
                TextAnchor.UpperLeft);
            Contenir(_message, 12);
            // Racine de l'onglet Forge (enclume Diablo 4) : même
            // emprise que liste+détail, affichée seulement en Forge.
            // Contenu Diablo dessiné en 1208x832 fixe : racine
            // ancrée haut-gauche à cette taille, mise à l'échelle
            // contenue par AjusterForgeDiablo quand la fenêtre est
            // clampée (échelle interface 1,30 : zone ~671 de haut,
            // le bas sortait de la fenêtre).
            var forgeRt = UiFactory.Rect(win.transform, "ForgeDiablo",
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(64, -960), new Vector2(1272, -128));
            forgeRt.pivot = new Vector2(0, 1);
            _forgeRoot = forgeRt.gameObject;
            _forgeRoot.SetActive(false);
            HabillageMenuAubelia.Cadre(win.transform, "CadreForge");
            _root.SetActive(false);
        }

        // ---- Fabrique de lignes ----
        float Ligne(float y, string texte, Color couleur, string bouton,
                    System.Action action, string icone = null,
                    string lueur = null, float alphaLueur = 0f,
                    bool actif = true, bool selectionnee = false)
        {
            // Hauteur selon le contenu (audit P1-5 : lignes fixes
            // 62 px, accordages/kits/materiaux debordaient sur les
            // voisines). Estimation : lignes explicites + wraps a
            // ~58 caracteres (texte 15 px, bouton a droite).
            int lignesEst = 0;
            foreach (string partie in texte.Split('\n'))
                lignesEst += 1 + partie.Length / 58;
            float hauteur = Mathf.Clamp(24f + lignesEst * 19f, 62f, 156f);
            var fond = UiFactory.FramedPanel(_liste, "Ligne",
                selectionnee ? AubeliaPalette.Hex("5A4832")
                             : AubeliaPalette.Slot,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(4, y - hauteur), new Vector2(-4, y),
                selectionnee ? AubeliaPalette.GoldBright
                             : AubeliaPalette.Border);
            _lignes.Add(fond.gameObject);
            float xTexte = 12f;
            if (!string.IsNullOrEmpty(icone))
            {
                var tex = Resources.Load<Texture2D>(icone);
                if (tex != null)
                {
                    var img = UiFactory.Panel(fond.transform, "Icone",
                        Color.white, new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                        new Vector2(8, -24), new Vector2(56, 24));
                    img.sprite = Sprite.Create(tex,
                        new Rect(0, 0, tex.width, tex.height),
                        new Vector2(0.5f, 0.5f));
                    img.preserveAspect = true; img.raycastTarget = false;
                    xTexte = 66f;
                    if (!string.IsNullOrEmpty(lueur) && alphaLueur > 0f)
                    {
                        var texLueur = Resources.Load<Texture2D>(lueur);
                        if (texLueur != null)
                        {
                            var imgLueur = UiFactory.Panel(fond.transform,
                                "Lueur",
                                new Color(1f, 1f, 1f, Mathf.Min(1f, alphaLueur * 2.5f)),
                                new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                                new Vector2(7, -27), new Vector2(61, 27));
                            imgLueur.sprite = Sprite.Create(texLueur,
                                new Rect(0, 0, texLueur.width, texLueur.height),
                                new Vector2(0.5f, 0.5f));
                            imgLueur.preserveAspect = true;
                            imgLueur.raycastTarget = false;
                        }
                    }
                }
            }
            Contenir(UiFactory.Label(fond.transform, texte, 15, couleur,
                Vector2.zero, Vector2.one,
                new Vector2(xTexte, 3), new Vector2(bouton != null ? -176 : -8, -3),
                TextAnchor.MiddleLeft), 12);
            if (bouton != null)
            {
                var b = UiFactory.Button(fond.transform, bouton, 15,
                    new Vector2(1, 0.5f), new Vector2(1, 0.5f),
                    new Vector2(-168, -20), new Vector2(-8, 20));
                ContenirBouton(b, 12);
                b.interactable = actif;
                b.onClick.AddListener(() => { action?.Invoke(); Rafraichir(); });
            }
            return y - hauteur - 6f;
        }

        float TitreSection(float y, string texte)
        {
            var fond = UiFactory.Panel(_liste, "Section",
                AubeliaPalette.PanelDeep, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(4, y - 34), new Vector2(-4, y));
            _lignes.Add(fond.gameObject);
            Contenir(UiFactory.Label(fond.transform, texte, 16,
                AubeliaPalette.GoldBright, Vector2.zero, Vector2.one,
                new Vector2(12, 2), new Vector2(-8, -2),
                TextAnchor.MiddleLeft, FontStyle.Bold), 12);
            return y - 40f;
        }

        // Échelle contenue du contenu Diablo (1208x832 dessiné) :
        // jamais plus grand que la zone libre de la fenêtre
        // clampée, centré horizontalement, haut sous les onglets.
        void AjusterForgeDiablo()
        {
            if (_forgeRoot == null || _root == null) return;
            var rt = _forgeRoot.GetComponent<RectTransform>();
            var win = _root.GetComponent<RectTransform>();
            if (rt == null || win == null) return;
            float libreW = Mathf.Max(320f, win.rect.width - 128f);
            float libreH = Mathf.Max(280f, win.rect.height - 156f);
            float e = Mathf.Min(1f, libreW / 1208f, libreH / 832f);
            rt.localScale = new Vector3(e, e, 1f);
            float x = (win.rect.width - 1208f * e) * 0.5f;
            rt.offsetMin = new Vector2(x, -128f - 832f);
            rt.offsetMax = new Vector2(x + 1208f, -128f);
        }

        public void Rafraichir()
        {
            if (_coord == null || _root == null) return;
            AjusterForgeDiablo();
            foreach (var l in _lignes) Destroy(l);
            _lignes.Clear();
            var j = _coord.Joueur;
            _titre.text = _onglet switch
            {
                "Marchands" => "Marchands et comptoirs des Mines",
                "Matériaux" => "Matériaux T1-T6 — minerai · cuir · cristal",
                "Kits" => "Kits cohérents — progression 20-35",
                _ => "Forge — améliorations +10 et accordages",
            };
            _or.text = $"{j.Inventaire.Or:N0} or";
            for (int i = 0; i < _boutonsOnglets.Count && i < Onglets.Length; i++)
            {
                bool actif = Onglets[i] == _onglet;
                _boutonsOnglets[i].GetComponent<Image>().color = actif
                    ? HabillageMenuAubelia.TeinteChoisie
                    : HabillageMenuAubelia.TeinteAttenuee;
                _boutonsOnglets[i].GetComponentInChildren<Text>().color =
                    actif ? AubeliaPalette.GoldBright : AubeliaPalette.Cream;
            }
            bool forge = _onglet == "Forge";
            if (_forgeRoot != null) _forgeRoot.SetActive(forge);
            if (_fondListeGo != null) _fondListeGo.SetActive(!forge);
            if (_fondDetailGo != null) _fondDetailGo.SetActive(!forge);
            if (_message != null)
                _message.gameObject.SetActive(!forge);
            if (forge) { RafraichirForgeDiablo(); return; }
            float y = _onglet switch
            {
                "Marchands" => RafraichirMarchands(-6f),
                "Matériaux" => RafraichirMateriaux(-6f),
                _ => RafraichirKits(-6f),
            };
            _liste.offsetMin = new Vector2(0, y - 8);
            _liste.offsetMax = Vector2.zero;
        }

        // ---- Onglet Forge façon Diablo 4 (2026-12-17) ----
        // Grand slot central : on glisse une pièce depuis la liste
        // de gauche (drag-drop réel, GlisserPieceForgeT3) ou on la
        // clique (secours). À droite, les choix disponibles :
        // amélioration +10 (chance, avant/après, matériaux
        // possédés/requis, or, échec doux) et accordage/sertissage
        // existant (4 éléments, lame palier >= 2). Économie 100 %
        // existante : ForgeAubelia/ForgeT3 via CoordinateurT3,
        // aucun prix inventé. Art : kit peint récent
        // (HabillageMenuAubelia obsidienne/or chaud), icônes et
        // lueurs peintes existantes — code = layout/intégration.
        string _modeForge = "Amélioration";
        string _accordageChoisi = "";
        string _messageForgeTexte = "";
        Color _messageForgeCouleur = AubeliaPalette.Cream;
        float _scrollForgePos = 1f;
        RectTransform _slotContenuRect;
        readonly Dictionary<string, Sprite> _spritesForge =
            new Dictionary<string, Sprite>();

        Sprite SpriteForge(string ressource)
        {
            if (_spritesForge.TryGetValue(ressource, out var sp))
                return sp;
            var tex = Resources.Load<Texture2D>(ressource);
            sp = tex == null ? null : Sprite.Create(tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f));
            _spritesForge[ressource] = sp;
            return sp;
        }

        // Rect en coordonnées haut-gauche du parent (x, yTop<=0, w, h).
        static RectTransform RectTL(Transform parent, string nom,
            float x, float yTop, float w, float h)
        {
            return UiFactory.Rect(parent, nom, new Vector2(0, 1),
                new Vector2(0, 1), new Vector2(x, yTop - h),
                new Vector2(x + w, yTop));
        }

        Image PanneauForge(Transform parent, string nom, float x,
            float yTop, float w, float h)
        {
            var rt = RectTL(parent, nom, x, yTop, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = AubeliaPalette.Panel;
            var ol = rt.gameObject.AddComponent<Outline>();
            ol.effectColor = AubeliaPalette.Border;
            ol.effectDistance = new Vector2(1.2f, -1.2f);
            HabillageMenuAubelia.Panneau(img);
            HabillageMenuAubelia.Profondeur(rt);
            return img;
        }

        Text TexteForge(Transform parent, string texte, int taille,
            Color couleur, float x, float yTop, float w, float h,
            TextAnchor ancre = TextAnchor.UpperLeft,
            FontStyle style = FontStyle.Normal)
        {
            var rt = RectTL(parent, "Texte", x, yTop, w, h);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = UiFactory.Font; t.text = texte;
            t.fontSize = taille; t.color = couleur;
            t.alignment = ancre; t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            // Contenu dans son cadre : rétrécit borné plutôt que
            // déborder/couper (noms de pièces longs, coûts, cartes).
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Max(10, taille - 4);
            t.resizeTextMaxSize = taille;
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.14f, 0.10f, 0.07f, 0.78f);
            sh.effectDistance = new Vector2(1.4f, -1.4f);
            t.raycastTarget = false;
            return t;
        }

        Button BoutonForge(Transform parent, string texte, int taille,
            float x, float yTop, float w, float h, bool primaire,
            System.Action action)
        {
            var b = UiFactory.Button(parent, texte, taille,
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(x, yTop - h), new Vector2(x + w, yTop));
            HabillageMenuAubelia.Bouton(b.GetComponent<Image>(),
                primaire ? HabillageMenuAubelia.TeintePrimaire
                         : HabillageMenuAubelia.TeinteNormale);
            ContenirBouton(b, Mathf.Max(11, taille - 4));
            var label = b.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.fontStyle = FontStyle.Bold;
                label.color = primaire ? AubeliaPalette.GoldBright
                                       : AubeliaPalette.Cream;
            }
            if (action != null) b.onClick.AddListener(() => action());
            return b;
        }

        void SelectionnerPieceForge(string itemId)
        {
            _pieceSelectionnee = itemId ?? "";
            Rafraichir();
        }

        // Dépôt drag-drop : rafraîchir à la fin de la frame pour
        // laisser OnEndDrag détruire le fantôme avant le rebuild
        // des tuiles (sinon fantôme orphelin possible).
        void DeposerPieceForge(string itemId)
        {
            _pieceSelectionnee = itemId ?? "";
            StartCoroutine(RafraichirFinFrame());
        }

        System.Collections.IEnumerator RafraichirFinFrame()
        {
            yield return new WaitForEndOfFrame();
            if (EstOuverte) Rafraichir();
        }

        void RafraichirForgeDiablo()
        {
            var j = _coord.Joueur;
            // Pièce sélectionnée encore possédée ? Sinon slot vide.
            if (!string.IsNullOrEmpty(_pieceSelectionnee)
                && !j.Inventaire.Porte(_pieceSelectionnee)
                && j.Inventaire.Compte(_pieceSelectionnee) <= 0)
                _pieceSelectionnee = "";
            for (int i = _forgeRoot.transform.childCount - 1; i >= 0; i--)
                Destroy(_forgeRoot.transform.GetChild(i).gameObject);
            _slotContenuRect = null;

            ConstruireListePiecesForge(j);
            ConstruireSlotCentralForge(j);
            ConstruireChoixForge(j);

            // Feedback succès/échec doux, sous le slot et les choix.
            var fondMsg = PanneauForge(_forgeRoot.transform,
                "MessageForge", 348, -760, 860, 72);
            TexteForge(fondMsg.transform,
                string.IsNullOrEmpty(_messageForgeTexte)
                    ? "Échec doux : jamais de destruction ni de recul — " +
                      "seuls les matériaux et l'or de la tentative sont consommés."
                    : _messageForgeTexte,
                16, string.IsNullOrEmpty(_messageForgeTexte)
                    ? AubeliaPalette.CreamDim : _messageForgeCouleur,
                18, -10, 824, 54, TextAnchor.MiddleLeft);
        }

        void ConstruireListePiecesForge(EtatJoueurT1 j)
        {
            var panneau = PanneauForge(_forgeRoot.transform,
                "PiecesForge", 0, 0, 332, 832);
            TexteForge(panneau.transform, "Tes pièces", 21,
                AubeliaPalette.GoldBright, 18, -12, 296, 30,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            TexteForge(panneau.transform,
                "Glisse une pièce sur l'enclume, ou clique-la.",
                14, AubeliaPalette.CreamDim, 18, -42, 296, 24);

            var scrollRt = RectTL(panneau.transform, "ScrollPieces",
                10, -72, 312, 706);
            var scroll = scrollRt.gameObject.AddComponent<ScrollRect>();
            var viewport = UiFactory.Rect(scrollRt, "Viewport",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            viewport.gameObject.AddComponent<RectMask2D>();
            var contenu = UiFactory.Rect(viewport, "Tuiles",
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -400), Vector2.zero);
            scroll.viewport = viewport; scroll.content = contenu;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            UiFactory.BarreDefilement(scroll, panneau.transform);

            // Portées d'abord (ordre des slots), puis sac.
            var ids = new List<string>();
            var portees = new HashSet<string>();
            foreach (var slot in CatalogueItems.Slots)
                if (j.Inventaire.Equipe.TryGetValue(slot, out var id)
                    && !string.IsNullOrEmpty(id) && !ids.Contains(id))
                { ids.Add(id); portees.Add(id); }
            foreach (var kv in j.Inventaire.Sac)
                if (kv.Value > 0 && CatalogueItems.EstEquipement(kv.Key)
                    && !ids.Contains(kv.Key))
                    ids.Add(kv.Key);

            float y = -4f;
            foreach (var id in ids)
            {
                string capture = id;
                int plus = j.Inventaire.Plus(id);
                var def = CatalogueItems.Def(id);
                bool selectionnee = _pieceSelectionnee == id;
                var tuile = UiFactory.FramedPanel(contenu, "Tuile_" + id,
                    selectionnee ? AubeliaPalette.Hex("5A4832")
                                 : AubeliaPalette.Slot,
                    new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(2, y - 62), new Vector2(-20, y),
                    selectionnee ? AubeliaPalette.GoldBright
                                 : AubeliaPalette.Border);
                var icone = SpriteForge("AubeliaItems/" + id);
                if (icone != null)
                {
                    var fondIcone = UiFactory.Panel(tuile.transform,
                        "FondIcone", Color.white, new Vector2(0, 0.5f),
                        new Vector2(0, 0.5f), new Vector2(12, -22),
                        new Vector2(56, 22));
                    var slotSprite = SpriteForge("AubeliaUiPeint/item_slot");
                    if (slotSprite != null)
                    {
                        fondIcone.sprite = slotSprite;
                        fondIcone.preserveAspect = true;
                    }
                    fondIcone.raycastTarget = false;
                    var img = UiFactory.Panel(tuile.transform, "Icone",
                        Color.white, new Vector2(0, 0.5f),
                        new Vector2(0, 0.5f), new Vector2(16, -18),
                        new Vector2(52, 18));
                    img.sprite = icone; img.preserveAspect = true;
                    img.raycastTarget = false;
                    float alpha = ForgeAubelia.AlphaLueur(plus);
                    var lueur = alpha > 0f
                        ? SpriteForge(j.Forge.LueurResources(id)) : null;
                    if (lueur != null)
                    {
                        var imgLueur = UiFactory.Panel(tuile.transform,
                            "Lueur",
                            new Color(1f, 1f, 1f,
                                Mathf.Min(1f, alpha * 2.5f)),
                            new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                            new Vector2(7, -27), new Vector2(61, 27));
                        imgLueur.sprite = lueur;
                        imgLueur.preserveAspect = true;
                        imgLueur.raycastTarget = false;
                    }
                }
                TexteForge(tuile.transform,
                    CatalogueItems.NomAffiche(id, plus), 15,
                    selectionnee ? AubeliaPalette.GoldBright
                                 : AubeliaPalette.Cream,
                    68, -6, 214, 28, TextAnchor.MiddleLeft,
                    FontStyle.Bold);
                TexteForge(tuile.transform,
                    (def != null
                        ? CatalogueItems.NomsSlots[def.Slot] : "") +
                    (portees.Contains(id) ? " · portée" : " · sac") +
                    " · " + ForgeT3.PalierLueur(plus),
                    13, AubeliaPalette.CreamDim, 68, -34, 214, 22,
                    TextAnchor.MiddleLeft);
                var glisser = tuile.gameObject
                    .AddComponent<PieceGlissableForge>();
                glisser.ItemId = capture;
                glisser.Icone = icone;
                glisser.CanvasRacine = _canvasForge;
                glisser.SurSelection = SelectionnerPieceForge;
                y -= 68f;
            }
            if (ids.Count == 0)
                TexteForge(contenu,
                    "Aucune pièce d'équipement sur toi pour l'instant.",
                    15, AubeliaPalette.CreamDim, 12, -12, 272, 60);
            contenu.offsetMin = new Vector2(0, y - 4);
            contenu.offsetMax = Vector2.zero;
            scroll.verticalNormalizedPosition = _scrollForgePos;
            scroll.onValueChanged.AddListener(
                v => _scrollForgePos = v.y);
            TexteForge(panneau.transform,
                "Équipement seulement ici.",
                13, AubeliaPalette.CreamDim, 18, -786, 296, 24,
                TextAnchor.MiddleLeft);
        }

        void ConstruireSlotCentralForge(EtatJoueurT1 j)
        {
            var panneau = PanneauForge(_forgeRoot.transform,
                "EnclumeForge", 348, 0, 404, 748);
            TexteForge(panneau.transform, "L'enclume", 21,
                AubeliaPalette.GoldBright, 18, -12, 368, 30,
                TextAnchor.MiddleCenter, FontStyle.Bold);

            // Grand slot central peint (item_slot du kit), dépôt.
            var slotRt = RectTL(panneau.transform, "GrandSlot",
                78, -56, 248, 248);
            var slotImg = slotRt.gameObject.AddComponent<Image>();
            var slotSprite = SpriteForge("AubeliaUiPeint/item_slot");
            if (slotSprite != null)
            {
                slotImg.sprite = slotSprite;
                slotImg.preserveAspect = true;
            }
            else slotImg.color = AubeliaPalette.SlotEmpty;
            var depot = slotRt.gameObject.AddComponent<SlotDepotForge>();
            depot.Fond = slotImg;
            depot.TeinteNormale = slotImg.color;
            depot.SurDepot = DeposerPieceForge;

            string id = _pieceSelectionnee;
            if (string.IsNullOrEmpty(id))
            {
                TexteForge(slotRt, "Glisse une pièce ici\n— ou clique-la à gauche —",
                    17, AubeliaPalette.CreamDim, 24, -96, 200, 64,
                    TextAnchor.MiddleCenter);
                TexteForge(panneau.transform,
                    "La forge montrera ensuite l'amélioration +10 et " +
                    "l'accordage disponibles pour cette pièce, avec " +
                    "coûts et chances avant de confirmer.",
                    15, AubeliaPalette.CreamDim, 28, -330, 348, 90,
                    TextAnchor.UpperCenter);
                return;
            }

            int plus = j.Inventaire.Plus(id);
            var def = CatalogueItems.Def(id);
            var contenuRt = RectTL(slotRt, "PieceSlot", 24, -24, 200, 200);
            _slotContenuRect = contenuRt;
            float alpha = ForgeAubelia.AlphaLueur(plus);
            var lueur = alpha > 0f
                ? SpriteForge(j.Forge.LueurResources(id)) : null;
            if (lueur != null)
            {
                float e = ForgeAubelia.EchelleLueur(plus);
                var imgLueur = UiFactory.Panel(contenuRt, "Lueur",
                    new Color(1f, 1f, 1f, Mathf.Min(1f, alpha * 2.2f)),
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-110 * e, -110 * e),
                    new Vector2(110 * e, 110 * e));
                imgLueur.sprite = lueur; imgLueur.preserveAspect = true;
                imgLueur.raycastTarget = false;
            }
            var icone = SpriteForge("AubeliaItems/" + id);
            if (icone != null)
            {
                var img = UiFactory.Panel(contenuRt, "Icone", Color.white,
                    Vector2.zero, Vector2.one,
                    new Vector2(14, 14), new Vector2(-14, -14));
                img.sprite = icone; img.preserveAspect = true;
                img.raycastTarget = false;
            }

            TexteForge(panneau.transform,
                CatalogueItems.NomAffiche(id, plus), 24,
                def != null ? AubeliaPalette.Rarity(def.Rarete)
                            : AubeliaPalette.Cream,
                18, -318, 368, 36, TextAnchor.MiddleCenter,
                FontStyle.Bold);
            TexteForge(panneau.transform,
                (def != null
                    ? CatalogueItems.NomsRaretes[def.Rarete] + " · " +
                      CatalogueItems.NomsSlots[def.Slot] +
                      " · niveau " + def.Niveau
                    : "") +
                (j.Inventaire.Porte(id) ? " · portée" : " · sac"),
                15, AubeliaPalette.CreamDim, 18, -354, 368, 26,
                TextAnchor.MiddleCenter);
            TexteForge(panneau.transform,
                "Amélioration +" + plus + " / +" + ForgeAubelia.PlusMax +
                " — " + ForgeT3.PalierLueur(plus),
                16, AubeliaPalette.GoldBright, 18, -384, 368, 28,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            string stats = CatalogueItems.TexteStats(id, plus);
            TexteForge(panneau.transform,
                string.IsNullOrEmpty(stats) ? "—" : stats, 16,
                AubeliaPalette.Cream, 28, -420, 348, 76,
                TextAnchor.UpperCenter);
            TexteForge(panneau.transform, ForgeT3.ConseilKit(
                    j.Inventaire, j.Forge),
                13, AubeliaPalette.CreamDim, 28, -506, 348, 84,
                TextAnchor.UpperCenter);
            BoutonForge(panneau.transform, "Retirer de l'enclume", 15,
                102, -676, 200, 44, false,
                () => SelectionnerPieceForge(""));
        }

        void ConstruireChoixForge(EtatJoueurT1 j)
        {
            var panneau = PanneauForge(_forgeRoot.transform,
                "ChoixForge", 768, 0, 440, 748);
            bool amelioration = _modeForge == "Amélioration";
            var bAmel = BoutonForge(panneau.transform, "Amélioration",
                17, 14, -12, 200, 48, amelioration,
                () => { _modeForge = "Amélioration"; Rafraichir(); });
            var bAcc = BoutonForge(panneau.transform, "Accordage",
                17, 226, -12, 200, 48, !amelioration,
                () => { _modeForge = "Accordage"; Rafraichir(); });
            if (!amelioration)
                HabillageMenuAubelia.Bouton(
                    bAmel.GetComponent<Image>(),
                    HabillageMenuAubelia.TeinteAttenuee);
            else
                HabillageMenuAubelia.Bouton(
                    bAcc.GetComponent<Image>(),
                    HabillageMenuAubelia.TeinteAttenuee);

            if (amelioration) ConstruireChoixAmelioration(j, panneau);
            else ConstruireChoixAccordage(j, panneau);
        }

        // Ligne de coût : libellé + possédé/requis, vert si assez,
        // rouge doux si manque (jamais noir/blanc dur).
        void LigneCoutForge(Transform parent, string libelle,
            long possede, long requis, float yTop, string icone = null)
        {
            bool assez = possede >= requis;
            float x = 22f;
            var sprite = icone != null ? SpriteForge(icone) : null;
            if (sprite != null)
            {
                var img = UiFactory.Panel(parent, "IconeCout",
                    Color.white, new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(22, yTop - 30), new Vector2(52, yTop));
                img.sprite = sprite; img.preserveAspect = true;
                img.raycastTarget = false;
                x = 62f;
            }
            TexteForge(parent, libelle, 16, AubeliaPalette.Cream,
                x, yTop, 292 - x, 32, TextAnchor.MiddleLeft);
            TexteForge(parent, possede.ToString("N0") + " / " +
                requis.ToString("N0"), 17,
                assez ? AubeliaPalette.Done
                      : AubeliaPalette.Hex("D98C7A"),
                300, yTop, 118, 32, TextAnchor.MiddleRight,
                FontStyle.Bold);
        }

        void ConstruireChoixAmelioration(EtatJoueurT1 j, Image panneau)
        {
            string id = _pieceSelectionnee;
            if (string.IsNullOrEmpty(id))
            {
                TexteForge(panneau.transform,
                    "Pose une pièce sur l'enclume : la forge affichera " +
                    "le prochain + (jusqu'à +10), sa chance de réussite, " +
                    "les statistiques avant/après et les matériaux " +
                    "nécessaires avant que tu confirmes.",
                    16, AubeliaPalette.CreamDim, 22, -84, 396, 130);
                var bVide = BoutonForge(panneau.transform,
                    "Forger", 19, 22, -672, 396, 56, true, null);
                bVide.interactable = false;
                return;
            }

            int plus = j.Inventaire.Plus(id);
            var cout = j.Forge.CoutProchainPlus(id);
            if (cout == null)
            {
                TexteForge(panneau.transform,
                    CatalogueItems.NomAffiche(id, plus) +
                    " est au maximum (+10), lueur éclatante.",
                    18, AubeliaPalette.GoldBright, 22, -84, 396, 70,
                    TextAnchor.UpperLeft, FontStyle.Bold);
                TexteForge(panneau.transform,
                    CatalogueItems.TexteStats(id, plus), 16,
                    AubeliaPalette.Cream, 22, -160, 396, 70);
                var bMax = BoutonForge(panneau.transform,
                    "+10 atteint", 19, 22, -672, 396, 56, true, null);
                bMax.interactable = false;
                return;
            }

            TexteForge(panneau.transform,
                "Améliorer +" + plus + "  →  +" + cout.Cible, 22,
                AubeliaPalette.GoldBright, 22, -78, 396, 34,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            TexteForge(panneau.transform,
                cout.Chance + " % de réussite", 20,
                cout.Chance >= 75 ? AubeliaPalette.Done
                    : cout.Chance >= 50 ? AubeliaPalette.GoldBright
                    : AubeliaPalette.Hex("D98C7A"),
                22, -114, 396, 32, TextAnchor.MiddleLeft,
                FontStyle.Bold);

            TexteForge(panneau.transform, "Avant", 14,
                AubeliaPalette.CreamDim, 22, -156, 396, 22,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            TexteForge(panneau.transform,
                CatalogueItems.TexteStats(id, plus), 16,
                AubeliaPalette.Cream, 22, -178, 396, 52);
            TexteForge(panneau.transform,
                "Après (si réussite) — " +
                ForgeT3.PalierLueur(cout.Cible), 14,
                AubeliaPalette.CreamDim, 22, -232, 396, 22,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            TexteForge(panneau.transform,
                CatalogueItems.TexteStats(id, cout.Cible), 16,
                AubeliaPalette.GoldBright, 22, -254, 396, 52);

            TexteForge(panneau.transform, "Coût de la tentative", 15,
                AubeliaPalette.CreamDim, 22, -316, 396, 24,
                TextAnchor.MiddleLeft, FontStyle.Bold);
            LigneCoutForge(panneau.transform,
                MateriauxT3.NomAffiche(cout.Materiau) +
                " ×" + cout.Nombre,
                j.Inventaire.Compte(cout.Materiau), cout.Nombre, -342,
                "AubeliaItems/" + cout.Materiau);
            LigneCoutForge(panneau.transform, "Or", j.Inventaire.Or,
                cout.Or, -378, "AubeliaUiPeint/icon_gold");
            TexteForge(panneau.transform,
                "Source : " + cout.Source + ".", 13,
                AubeliaPalette.CreamDim, 22, -414, 396, 44);

            // Table compacte +1..+10 et coût attendu (ForgeT3).
            var chances = new List<string>();
            foreach (var l in ForgeT3.TableComplete(id))
                chances.Add("+" + l.Cible + " " + l.Chance + "%");
            TexteForge(panneau.transform,
                "Chances : " + string.Join(" · ", chances), 13,
                AubeliaPalette.CreamDim, 22, -464, 396, 48);
            var attendu = ForgeT3.CoutAttendu(id, plus);
            TexteForge(panneau.transform,
                "Jusqu'à +10 (attendu, échecs inclus) : " +
                attendu.or.ToString("N0") + " or, " +
                attendu.materiaux.ToString("N0") + " matériaux.",
                13, AubeliaPalette.CreamDim, 22, -516, 396, 44);

            bool assezMateriau =
                j.Inventaire.Compte(cout.Materiau) >= cout.Nombre;
            bool assezOr = j.Inventaire.Or >= cout.Or;
            bool debloquee = j.Forge.AmeliorationsDebloquees;
            string raison = !debloquee
                ? "Améliorations verrouillées — le forgeron te " +
                  "l'apprendra (quête de Bram)."
                : !assezMateriau
                    ? "Il te manque des matériaux (voir ci-dessus)."
                    : !assezOr ? "Il te manque de l'or."
                    : "Échec doux : pièce intacte, sans recul.";
            TexteForge(panneau.transform, raison, 14,
                debloquee && assezMateriau && assezOr
                    ? AubeliaPalette.CreamDim
                    : AubeliaPalette.Hex("D98C7A"),
                22, -624, 396, 40, TextAnchor.MiddleCenter);
            string capture = id;
            var bouton = BoutonForge(panneau.transform,
                "Forger vers +" + cout.Cible + " (" + cout.Chance + " %)",
                19, 22, -672, 396, 56, true,
                () => ConfirmerAmelioration(capture));
            bouton.interactable = debloquee && assezMateriau && assezOr;
        }

        void ConstruireChoixAccordage(EtatJoueurT1 j, Image panneau)
        {
            TexteForge(panneau.transform,
                "Sertissage élémentaire de ta lame — palier " +
                j.Forge.PalierLame + "/" + ForgeAubelia.PalierLameMax +
                " (requis " + ForgeAubelia.PalierMinAccordage + ") · " +
                "actuel : " + j.Forge.NomAccordage(),
                14, AubeliaPalette.CreamDim, 22, -72, 396, 46);
            var accordages = ForgeT3.AccordagesVisibles(j.Forge);
            if (string.IsNullOrEmpty(_accordageChoisi)
                || accordages.TrueForAll(a => a.Id != _accordageChoisi))
            {
                var actif = accordages.Find(a => a.Actif);
                _accordageChoisi = actif != null ? actif.Id
                    : accordages.Count > 0 ? accordages[0].Id : "";
            }

            float y = -124f;
            AccordageVisibleT3 choisi = null;
            foreach (var a in accordages)
            {
                if (a.Id == _accordageChoisi) choisi = a;
                string capture = a.Id;
                bool selectionne = a.Id == _accordageChoisi;
                var carte = UiFactory.FramedPanel(panneau.transform,
                    "Accordage_" + a.Id,
                    selectionne ? AubeliaPalette.Hex("5A4832")
                                : AubeliaPalette.Slot,
                    new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(14, y - 112), new Vector2(426, y),
                    selectionne ? AubeliaPalette.GoldBright
                                : AubeliaPalette.Border);
                var lueur = SpriteForge(a.LueurResources);
                if (lueur != null)
                {
                    var img = UiFactory.Panel(carte.transform, "Lueur",
                        new Color(1f, 1f, 1f, a.Actif ? 0.95f : 0.55f),
                        new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                        new Vector2(8, -34), new Vector2(76, 34));
                    img.sprite = lueur; img.preserveAspect = true;
                    img.raycastTarget = false;
                }
                TexteForge(carte.transform,
                    a.Nom + " (" + a.Element + ")" +
                    (a.Actif ? " — ACTIF" : ""), 16,
                    a.Actif ? AubeliaPalette.GoldBright
                            : AubeliaPalette.Cream,
                    84, -6, 316, 24, TextAnchor.MiddleLeft,
                    FontStyle.Bold);
                TexteForge(carte.transform, a.Description, 13,
                    AubeliaPalette.CreamDim, 84, -30, 316, 38);
                bool assezMat = j.Inventaire.Compte(a.MateriauId)
                    >= a.Nombre;
                bool assezOr = j.Inventaire.Or >= a.Or;
                TexteForge(carte.transform,
                    a.MateriauNom + " " +
                    j.Inventaire.Compte(a.MateriauId) + "/" + a.Nombre +
                    " · " + a.Or.ToString("N0") + " or (tu as " +
                    j.Inventaire.Or.ToString("N0") + ")" +
                    (!a.Disponible ? "\n" + a.RaisonIndisponible : ""),
                    13, a.Disponible && assezMat && assezOr
                        ? AubeliaPalette.Done
                        : AubeliaPalette.Hex("D98C7A"),
                    84, -68, 316, 40);
                var boutonCarte = carte.gameObject.AddComponent<Button>();
                boutonCarte.targetGraphic = carte;
                UiFactory.EtatsBouton(boutonCarte);
                boutonCarte.onClick.AddListener(() =>
                { _accordageChoisi = capture; Rafraichir(); });
                y -= 120f;
            }

            string raison = "";
            bool confirmable = false;
            if (choisi != null)
            {
                if (choisi.Actif)
                    raison = "Ta lame porte déjà cet accordage.";
                else if (!choisi.Disponible)
                    raison = choisi.RaisonIndisponible;
                else if (j.Inventaire.Compte(choisi.MateriauId)
                         < choisi.Nombre)
                    raison = "Il te manque des matériaux.";
                else if (j.Inventaire.Or < choisi.Or)
                    raison = "Il te manque de l'or.";
                else
                {
                    confirmable = true;
                    raison = "Le changement coûte le même prix à " +
                             "chaque fois.";
                }
            }
            TexteForge(panneau.transform, raison, 14,
                confirmable ? AubeliaPalette.CreamDim
                            : AubeliaPalette.Hex("D98C7A"),
                22, -624, 396, 40, TextAnchor.MiddleCenter);
            string captureChoisi = _accordageChoisi;
            var bouton = BoutonForge(panneau.transform,
                choisi != null ? "Accorder : " + choisi.Nom
                               : "Accorder",
                18, 22, -672, 396, 56, true,
                () => ConfirmerAccordage(captureChoisi));
            bouton.interactable = confirmable;
        }

        void ConfirmerAmelioration(string itemId)
        {
            var j = _coord.Joueur;
            int plusAvant = j.Inventaire.Plus(itemId);
            long orAvant = j.Inventaire.Or;
            // Le coordinateur émet EtatChange -> Rafraichir (rebuild)
            // et le toast partagé ; le message forge est posé après.
            string message = _coord.TenterAmelioration(itemId);
            bool succes = j.Inventaire.Plus(itemId) > plusAvant;
            bool echecDoux = !succes && j.Inventaire.Or < orAvant;
            _messageForgeTexte = message;
            _messageForgeCouleur = succes ? AubeliaPalette.Done
                : echecDoux ? AubeliaPalette.Hex("D98C7A")
                : AubeliaPalette.Cream;
            Rafraichir();
            if (_slotContenuRect != null)
                StartCoroutine(PulsionSlot(succes));
        }

        void ConfirmerAccordage(string accordageId)
        {
            var j = _coord.Joueur;
            string avant = j.Forge.AccordageActuel;
            string message = _coord.TenterAccordage(accordageId);
            bool succes = j.Forge.AccordageActuel != avant;
            _messageForgeTexte = message;
            _messageForgeCouleur = succes ? AubeliaPalette.Done
                : AubeliaPalette.Cream;
            Rafraichir();
            if (succes && _slotContenuRect != null)
                StartCoroutine(PulsionSlot(true));
        }

        // Feedback doux : la pièce pulse sur l'enclume (succès) ou
        // s'affaisse à peine (échec doux, pièce intacte).
        System.Collections.IEnumerator PulsionSlot(bool succes)
        {
            var rt = _slotContenuRect;
            if (rt == null) yield break;
            float duree = 0.38f, t = 0f;
            float amplitude = succes ? 0.13f : -0.04f;
            while (t < duree && rt != null)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Sin(Mathf.Clamp01(t / duree)
                                    * Mathf.PI);
                float s = 1f + amplitude * k;
                rt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
            if (rt != null) rt.localScale = Vector3.one;
        }

        float RafraichirMarchands(float y)
        {
            var j = _coord.Joueur;
            foreach (var m in EconomieT3.Marchands)
            {
                string capture = m.Id;
                y = Ligne(y, $"{m.Nom} — {m.Lieu}" +
                             (m.Id == _marchandId ? " (sélectionné)" : ""),
                    m.Id == _marchandId ? AubeliaPalette.GoldBright
                                        : AubeliaPalette.Cream,
                    "Ouvrir", () => _marchandId = capture);
            }
            var marchand = EconomieT3.MarchandParId(_marchandId);
            y = TitreSection(y, $"Acheter — {marchand.Nom} " +
                                "(T5/T6 jamais en vente : récolte et boss)");
            foreach (var a in marchand.Catalogue)
            {
                int stock = _coord.Economie.StockRestant(marchand, a);
                string capture = a.ItemId;
                y = Ligne(y,
                    $"{MateriauxT3.NomAffiche(a.ItemId)} — {a.Prix:N0} or" +
                    (stock >= 0 ? $" · stock {stock}" : "") +
                    $" · sac {j.Inventaire.Compte(a.ItemId)}",
                    AubeliaPalette.Cream, "Acheter",
                    () => _message.text = _coord.Acheter(_marchandId, capture),
                    "AubeliaItems/" + a.ItemId);
            }
            y = TitreSection(y, "Vendre — revente 40 % de la valeur " +
                                "(+15 % par + sur l'équipement)");
            foreach (var (id, quantite, prix) in _coord.Economie.Vendables())
            {
                string capture = id;
                y = Ligne(y,
                    $"{MateriauxT3.NomAffiche(id)} x{quantite} — " +
                    $"{prix:N0} or/pièce",
                    AubeliaPalette.Cream, "Vendre 1",
                    () => _message.text = _coord.Vendre(capture),
                    "AubeliaItems/" + id);
            }
            _detail.text = "Économie : l'or vient des quêtes histoire " +
                "(22 000 or sur la descente), des contrats répétables et de " +
                "la vente des surplus de récolte.\n\n" +
                $"Gagné (quêtes) : {_coord.OrGagneQuetes:N0} or\n" +
                $"Gagné (ventes) : {_coord.Economie.OrGagneVentes:N0} or\n" +
                $"Dépensé (achats) : {_coord.Economie.OrDepenseAchats:N0} or\n" +
                $"Dépensé (forge) : {_coord.OrDepenseForge:N0} or " +
                $"({_coord.TentativesForge} tentatives)";
            return y;
        }

        float RafraichirMateriaux(float y)
        {
            var j = _coord.Joueur;
            string famille = "";
            foreach (var m in MateriauxT3.Tous)
            {
                if (m.Famille != famille)
                {
                    famille = m.Famille;
                    y = TitreSection(y, famille switch
                    {
                        "minerai" => "Minerai — filons à la pioche",
                        "cuir" => "Cuir — bêtes des galeries et des champs",
                        _ => "Cristal — gisements chantants",
                    });
                }
                y = Ligne(y,
                    $"T{m.Palier} {m.Nom} — sac {j.Inventaire.Compte(m.Id)} · " +
                    $"vente {m.PrixVente:N0} or\n{m.Source} (étages {m.EtageMin}-{m.EtageMax})",
                    AubeliaPalette.Cream, null, null,
                    "AubeliaItems/" + m.Id);
            }
            _detail.text = "Récolte : filons, gisements et bêtes à charges " +
                "limitées qui se rechargent (3 charges, recharge 3 min, " +
                "+1 bonus 1 fois sur 4).\n\n" +
                $"Récoltes faites : {_coord.Recoltes}\n" +
                "Les matériaux de forge suivent le palier de la pièce " +
                "(T1 pièces niv. 1-5 … T6 niv. 36+).";
            return y;
        }

        float RafraichirKits(float y)
        {
            var j = _coord.Joueur;
            foreach (var r in ForgeT3.TousKits(j.Inventaire, j.Forge))
            {
                var manquantes = new List<string>();
                foreach (var id in r.Manquantes)
                    manquantes.Add(MateriauxT3.NomAffiche(id));
                y = Ligne(y,
                    $"Kit {r.KitNom} — {r.Matiere}, accent {r.Accent}\n" +
                    $"Portées {r.PiecesPortees}/{r.PiecesTotal} · " +
                    $"possédées {r.PiecesPossedees} · + moyen {r.PlusMoyen:0.0}\n" +
                    (manquantes.Count > 0
                        ? "Manquantes : " + string.Join(", ", manquantes)
                        : "Kit complet possédé.") +
                    $"\nProchain palier (+1 partout) ≈ {r.OrAttenduProchainPalier:N0} or · " +
                    $"kit +10 ≈ {r.OrAttenduPlus10:N0} or (attendu, échecs inclus)",
                    r.CompletPorte ? AubeliaPalette.GoldBright
                                   : AubeliaPalette.Cream, null, null);
            }
            _detail.text = ForgeT3.ConseilKit(j.Inventaire, j.Forge) +
                "\n\nProgression 20-35 : compléter UN kit cohérent, monter " +
                "ses + de façon égale (la lueur grandit en ensemble), " +
                "accorder la lame. Aucune pièce nouvelle inventée : un kit " +
                "20-35 demanderait de nouvelles images.";
            return y;
        }
    }
}
