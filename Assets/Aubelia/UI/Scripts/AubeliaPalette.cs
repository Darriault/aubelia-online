using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using Aubelia.PortComplet.Gameplay.T5Quetes;

namespace Aubelia.UI
{
    /// <summary>
    /// Palette Aubelia "obsidienne et or" a contraste DOUX (regle Dave 2026-12-15) :
    /// jamais de noir dur sur blanc dur ni l'inverse. Texte creme doux sur charbon
    /// chaud brun releve, or adouci, contours bruns translucides fins.
    /// </summary>
    public static class AubeliaPalette
    {
        public static readonly Color Panel      = Hex("40342C"); // charbon chaud brun
        public static readonly Color PanelDeep  = Hex("352B26"); // fond fenetre (pas noir pur)
        public static readonly Color PanelLight = Hex("54453A"); // cases / survol
        public static readonly Color Slot       = Hex("504136");
        public static readonly Color SlotEmpty  = Hex("3D332C");
        public static readonly Color Cream      = Hex("F0E4CC"); // texte principal (pas blanc pur)
        public static readonly Color CreamDim   = Hex("CBBFA6"); // texte secondaire
        public static readonly Color Gold       = Hex("D2AC62"); // or adouci
        public static readonly Color GoldBright = Hex("E3C078");
        public static readonly Color Border     = new Color(0.72f, 0.56f, 0.36f, 0.52f); // brun translucide fin
        public static readonly Color Hp         = Hex("B8544E"); // rouge adouci
        public static readonly Color Sp         = Hex("5E7FB8"); // bleu adouci
        public static readonly Color Xp         = Hex("8FA653");
        public static readonly Color Done       = Hex("9DBE7A");

        // Palette nature / monde (fusionnée 2026-12-15 : une seule AubeliaPalette
        // dans tout le projet, l'ancienne classe globale NaturePeinte est retirée
        // car elle masquait celle-ci dans les namespaces Aubelia.*).
        public static readonly Color Obsidienne   = Hex("2A2233"); // ombres profondes
        public static readonly Color CharbonChaud = Hex("2E2620"); // contours, ombres nature
        public static readonly Color Creme        = Hex("F3E5C3"); // lumières douces
        public static readonly Color OrDoux       = Hex("D9B45B"); // accents, soleil
        public static readonly Color OrProfond    = Hex("B98A2F"); // bordures, détails
        public static readonly Color Soleil       = Hex("FFE3B3"); // lumière directionnelle
        public static readonly Color CielCreme    = Hex("CFE0EA"); // ciel/brume lointaine
        public static readonly Color HerbeLumiere = Hex("A8C256"); // herbe au soleil
        public static readonly Color HerbeOmbre   = Hex("4A6B2F"); // herbe à l'ombre
        public static readonly Color TerreChemin  = Hex("D8B98A"); // chemin beige-crème

        // Raretes du catalogue : 0 Commun / 1 Rare / 2 Epique /
        // 3 Legendaire (CatalogueItems.NomsRaretes). Commun = gris-brun
        // doux NEUTRE, jamais vert (audit interface 2026-12-16 : l'ancien
        // decalage +1 affichait tout le Commun en vert "peu commun",
        // un palier qui n'existe pas dans le jeu).
        public static Color Rarity(int tier) => tier switch
        {
            1 => Hex("7FA8C9"), // rare
            2 => Hex("B08CC9"), // epique
            >= 3 => GoldBright, // legendaire
            _ => Hex("A89880")  // commun : neutre, visible, pas de couleur
        };

        public static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h.TrimStart('#'), out var c);
            return c;
        }
    }

    /// <summary>Fabrique UGUI minimale : aucun prefab binaire, tout est construit au runtime.</summary>
    public static class UiFactory
    {
        /// <summary>Vrai pendant une saisie texte (recherche inventaire,
        /// nom de personnage) : les lettres vont au champ, pas aux
        /// raccourcis de fenetres/sorts (audit 2026-12-16 : taper
        /// "bottes" fermait l'inventaire via B/I).</summary>
        public static bool SaisieTexteEnCours()
        {
            var es = EventSystem.current;
            var sel = es != null ? es.currentSelectedGameObject : null;
            if (sel == null) return false;
            var champ = sel.GetComponent<InputField>();
            return champ != null && champ.isFocused;
        }

        public static bool KeyPressed(Key key)
        {
            if (Keyboard.current == null ||
                !Keyboard.current[key].wasPressedThisFrame)
                return false;
            // Pendant la saisie, seule Echap reste lue (elle defocus le
            // champ, voir InventaireFlyffT1) ; tout le reste est tape.
            // Pendant une capture de rebind, idem : la touche pressee
            // assigne, elle n'ouvre pas une fenetre (audit D-04).
            if (key != Key.Escape && AccessibiliteT5.CaptureEnCours)
                return false;
            return key == Key.Escape || !SaisieTexteEnCours();
        }

        // ---- Echap : une seule action par frame (audit 2026-12-16) ----
        // La fenetre du dessus qui ferme sur Echap passe par
        // EscapeFerme() : l'appui est consomme pour la frame, donc les
        // Parametres (MenuParametresAubelia) ne s'ouvrent pas par-dessus
        // la fermeture, quel que soit l'ordre des Update. Le menu
        // verifie EN PLUS FenetreSystemeOuverte() au cas ou son Update
        // passerait avant celui de la fenetre ouverte.
        static int _frameEscapeConsomme = -1;
        public static bool EscapeConsomme() =>
            _frameEscapeConsomme == Time.frameCount;
        public static bool EscapeFerme()
        {
            if (SaisieTexteEnCours()) return false; // Echap defocus d'abord
            if (!KeyPressed(Key.Escape) || EscapeConsomme()) return false;
            _frameEscapeConsomme = Time.frameCount;
            return true;
        }
        /// <summary>Echap deja utilise cette frame hors fenetre
        /// (annulation capture de touche, annulation visee de zone) :
        /// les Parametres ne s'ouvrent pas par-dessus.</summary>
        public static void ConsommerEscape() =>
            _frameEscapeConsomme = Time.frameCount;

        /// <summary>Une fenetre de jeu est-elle ouverte ? (Echap doit la
        /// fermer, pas ouvrir les Parametres par-dessus.) Verifie a
        /// l'appui seulement, jamais par frame.</summary>
        public static bool FenetreSystemeOuverte()
        {
            return Ouverte<T1.InventaireFlyffT1>(f => f.EstOuvert)
                || Ouverte<T1.JournalQuetesT1>(f => f.EstOuvert)
                || Ouverte<T1.FenetreChoixT1>(f => f.EstOuvert)
                || Ouverte<T2.LivreQuetesT2>(f => f.EstOuvert)
                || Ouverte<T2.CarteMinimapT2>(f => f.CarteOuverte)
                || Ouverte<T2.FenetreCompetencesT2>(f => f.EstOuvert)
                || Ouverte<T3.JournalMinesT3>(f => f.EstOuvert)
                || Ouverte<T3.CarteMinesT3>(f => f.EstOuverte)
                || Ouverte<T3.FenetreForgeMarchandsT3>(f => f.EstOuverte)
                || Ouverte<T4.JournalActe2T4>(f => f.EstOuvert)
                || Ouverte<T4.CarteMondeT4>(f => f.EstOuverte)
                || Ouverte<T4.FenetreVillagesT4>(f => f.EstOuverte)
                || Ouverte<T4.FenetreSpecialisationT4>(f => f.EstOuverte)
                || Ouverte<T5.JournalEndgameT5>(f => f.EstOuvert)
                || Ouverte<T5.CarteEndgameT5>(f => f.EstOuverte)
                || Ouverte<T5.FenetreAccessibiliteT5>(f => f.EstOuverte)
                || Ouverte<T5.CreationPersonnageT5UI>(f => f.EstOuvert)
                || Ouverte<InventoryFlyffWindow>(f => f.IsOpen)
                || Ouverte<Aubelia.PortComplet.InterfaceEquipement
                       .FenetreForgeBoutique>(f => f.EstOuverte)
                || Ouverte<Aubelia.PortComplet.IntegrationT5
                       .FenetreEveilContratsT5>(f => f.EstOuverte)
                || Ouverte<Aubelia.PortComplet.IntegrationT5
                       .FenetreParametresCreditsT5>(f => f.EstOuverte);
        }

        static bool Ouverte<T>(System.Func<T, bool> estOuverte)
            where T : MonoBehaviour
        {
            var f = Object.FindAnyObjectByType<T>();
            return f != null && estOuverte(f);
        }

        // Version cachee (0,15 s) pour les prompts monde appeles
        // chaque frame par plusieurs points d'interaction : sans
        // cache, FenetreSystemeOuverte ferait ~20 recherches
        // d'objets par prompt et par frame.
        static float _fenetreCacheJusqua = -1f;
        static bool _fenetreCacheValeur;
        public static bool FenetreSystemeOuverteCachee()
        {
            // realtimeSinceStartup, pas unscaledTime : en editeur,
            // unscaledTime repart a ~0 a chaque Play sans reload de
            // domaine, le cache restait fige sur l'ancienne valeur
            // (QA 2026-12-17 : prompt masque a tort en 2e Play).
            float t = Time.realtimeSinceStartup;
            if (t < _fenetreCacheJusqua) return _fenetreCacheValeur;
            _fenetreCacheJusqua = t + 0.15f;
            _fenetreCacheValeur = FenetreSystemeOuverte();
            return _fenetreCacheValeur;
        }

        /// <summary>Prompt d'interaction contenu : retour a la
        /// ligne aux espaces pour ne jamais depasser maxParLigne
        /// caracteres par ligne (avant : « Récolter (famille) —
        /// carte [E] » debordait de son fond, largeur clampee).
        /// Le fond se dimensionne sur la plus longue ligne.</summary>
        public static string PromptContenu(string texte,
            int maxParLigne, out int lignes, out int plusLongue)
        {
            lignes = 1; plusLongue = 0;
            if (string.IsNullOrEmpty(texte)) return texte ?? "";
            var mots = texte.Split(' ');
            var sb = new System.Text.StringBuilder();
            int longueurLigne = 0;
            foreach (var mot in mots)
            {
                if (mot.Length == 0) continue;
                if (longueurLigne > 0 &&
                    longueurLigne + 1 + mot.Length > maxParLigne)
                {
                    plusLongue = System.Math.Max(plusLongue,
                                                 longueurLigne);
                    sb.Append('\n');
                    lignes++;
                    longueurLigne = 0;
                }
                if (longueurLigne > 0) { sb.Append(' '); longueurLigne++; }
                sb.Append(mot);
                longueurLigne += mot.Length;
            }
            plusLongue = System.Math.Max(plusLongue, longueurLigne);
            return sb.ToString();
        }

        /// <summary>EventSystem requis pour boutons/champ de recherche (Input System).</summary>
        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Object.DontDestroyOnLoad(go);
        }

        public static Font Font => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // ---- Kit UI peint porte de Godot (audit A 2026-12-17) ----
        // Assets valides Dave copies tels quels dans
        // UI/Resources/AubeliaUiPeint (panel_background, window_frame,
        // title_bar, button, tab, item_slot, parchemin_quetes,
        // icon_gold, icon_journal, menu_quetes, portrait_ring,
        // minimap_bezel + marqueurs !/? peints). Chargement
        // Texture2D + Sprite.Create (patron existant du projet :
        // l'import par defaut n'est pas Sprite), cache par nom+bordure
        // pour ne jamais recreer de sprite par frame/ouverture.
        static readonly System.Collections.Generic.Dictionary<string, Sprite>
            _spritesPeints = new System.Collections.Generic.Dictionary<string, Sprite>();

        public static Sprite SpritePeint(string nom, Vector4 bordure = default)
        {
            string cle = nom + "|" + bordure;
            if (_spritesPeints.TryGetValue(cle, out var cache)) return cache;
            var tex = Resources.Load<Texture2D>("AubeliaUiPeint/" + nom);
            Sprite sp = tex == null ? null : Sprite.Create(tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, bordure);
            _spritesPeints[cle] = sp; // null cache aussi : pas de Load repete
            return sp;
        }

        /// <summary>Habillage peint d'un panneau existant : sprite
        /// 9-slice si l'asset est present, sinon l'aplat actuel reste
        /// (jamais de fenetre cassee pour un asset manquant). Teinte
        /// chaude douce par defaut : l'obsidienne Godot relevee vers
        /// le charbon chaud Aubelia (contraste doux Dave).</summary>
        public static bool HabillerPeint(Image img, string nom,
            Vector4 bordure, Color? teinte = null)
        {
            if (img == null) return false;
            var sp = SpritePeint(nom, bordure);
            if (sp == null) return false;
            img.sprite = sp;
            img.type = bordure == Vector4.zero
                ? Image.Type.Simple : Image.Type.Sliced;
            img.color = teinte ?? new Color(1.22f, 1.08f, 0.90f, 0.98f);
            // Profondeur (Dave 2026-12-17) : ombre portée douce
            // sous tout panneau peint du HUD/menus.
            var ombre = img.GetComponent<Shadow>();
            if (ombre == null) ombre = img.gameObject.AddComponent<Shadow>();
            ombre.effectColor = new Color(0.10f, 0.07f, 0.05f, 0.42f);
            ombre.effectDistance = new Vector2(3.5f, -5f);
            ombre.useGraphicAlpha = true;
            return true;
        }

        // ---- Barre de titre de fenetre (Dave 2026-12-17 soir :
        // « les titres debordent en haut » sur la planche QA).
        // Cause commune : aucun helper partage, chaque fenetre
        // posait son titre a la main a -8/-10 (ou -24 sur les
        // fonds peints), donc SUR le liseret dore du cadre peint
        // (panel_background 9-slice bordure 48 : liseret ~40 px
        // du bord), glyphes a cheval sur la bordure. Geometrie
        // unique desormais, en unites canvas 1920x1080 :
        // barre peinte title_bar a -14..-66 (marge haute claire
        // de 14 px sous le bord de la fenetre, bas a -66 flush
        // avec le contenu qui commence a -66/-68), titre dans
        // -18..-62, bouton X 36x36 centre sur la barre a
        // -24..-60. Ne pas toucher au HUD : helper fenetres
        // seulement, aucun appelant HUD.
        public const float BarreTitreHaut = -16f;
        public const float BarreTitreBas = -68f;
        public const float TitreFenetreHaut = -21f;
        public const float TitreFenetreBas = -63f;
        public const float FermerFenetreHaut = -26f;
        public const float FermerFenetreBas = -62f;

        /// <summary>Barre de titre peinte (title_bar du kit
        /// Godot, 9-slice : ornements d'extremite preserves)
        /// derriere le titre d'une fenetre systeme. A poser
        /// AVANT le label du titre et le bouton X, qui se
        /// placent ensuite a TitreFenetreHaut/Bas et
        /// FermerFenetreHaut/Bas. Repli sans art : bandeau
        /// charbon chaud borde, jamais de titre sur le cadre.</summary>
        public static Image BarreTitreFenetre(Transform parent,
            float margeX = 112f)
        {
            var img = Panel(parent, "BarreTitreFenetre",
                AubeliaPalette.Panel,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(margeX, BarreTitreBas),
                new Vector2(-margeX, BarreTitreHaut));
            img.raycastTarget = false;
            // Meme derive *-slice que les menus (HabillageMenu) :
            // la title_bar brute 1920x393 en bordure (90,26)
            // donnait, a 52 px de haut, les liserets haut+bas
            // joints au centre = ligne doree a travers le titre
            // (QA Play 2026-12-17 20 h 39, livre/carte/sorts).
            // barre-titre-slice 768x144 bordure (76,22) laisse
            // un centre plat derriere le texte, comme
            // Parametres/Forge deja valides en capture.
            const string cle = "MenuAccueil/barre-titre-slice|76,22";
            if (!_spritesPeints.TryGetValue(cle, out var sp))
            {
                var tex = Resources.Load<Texture2D>(
                    "MenuAccueil/barre-titre-slice");
                sp = tex == null ? null : Sprite.Create(tex,
                    new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f), 100f, 0,
                    SpriteMeshType.FullRect,
                    new Vector4(76, 22, 76, 22));
                _spritesPeints[cle] = sp;
            }
            if (sp != null)
            {
                img.sprite = sp;
                img.type = Image.Type.Sliced;
                img.color = new Color(1.04f, 1.0f, 0.94f, 1f);
            }
            else
            {
                var ol = img.gameObject.AddComponent<Outline>();
                ol.effectColor = AubeliaPalette.Border;
                ol.effectDistance = new Vector2(1.2f, -1.2f);
            }
            return img;
        }

        public static RectTransform Rect(Transform parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            return rt;
        }

        public static Image Panel(Transform parent, string name, Color color,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var rt = Rect(parent, name, aMin, aMax, oMin, oMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            return img;
        }

        /// <summary>Panneau borde : fond + liseret brun fin (Outline doux, jamais noir epais).</summary>
        public static Image FramedPanel(Transform parent, string name, Color fill,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color? border = null)
        {
            var img = Panel(parent, name, fill, aMin, aMax, oMin, oMax);
            var ol = img.gameObject.AddComponent<Outline>();
            ol.effectColor = border ?? AubeliaPalette.Border;
            ol.effectDistance = new Vector2(1.2f, -1.2f);
            var ombre = img.gameObject.AddComponent<Shadow>();
            ombre.effectColor = new Color(0.10f, 0.07f, 0.05f, 0.34f);
            ombre.effectDistance = new Vector2(2.5f, -4f);
            ombre.useGraphicAlpha = true;
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color color,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax,
            TextAnchor anchor = TextAnchor.MiddleLeft, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(parent, "Label", aMin, aMax, oMin, oMax);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font; t.text = text; t.fontSize = size; t.color = color;
            t.alignment = anchor; t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            // Contenu dans son cadre, toujours (Dave 2026-12-17 :
            // « elements debordent des cadres pas mal partout »).
            // L'ancien Overflow laissait tout texte trop long
            // sortir de son panneau (parametres, carte, minimap,
            // dialogues...). Truncate = filet de securite ; les
            // ecrans corriges dimensionnent leurs cadres pour que
            // rien d'utile ne soit coupe. Conflit signale : fabrique
            // partagee HUD/inventaire/forge, meme filet benefique
            // (leurs details etaient deja en Truncate).
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.lineSpacing = 0.95f;
            var sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0.14f, 0.10f, 0.07f, 0.78f); // ombre brune douce
            sh.effectDistance = new Vector2(1.4f, -1.4f);
            return t;
        }

        /// <summary>Texte contenu dans son rect : best-fit borne
        /// (retrecit jusqu'a minSize, jamais en dessous) + truncate.
        /// Pour titres, noms de zone/emplacement, libelles courts
        /// dynamiques qui doivent tenir sur une ligne dans leur
        /// cadre (debordements Dave 2026-12-17).</summary>
        public static Text Contenir(Text t, int minSize = 12)
        {
            if (t == null) return t;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Min(minSize, t.fontSize);
            t.resizeTextMaxSize = t.fontSize;
            t.lineSpacing = Mathf.Min(t.lineSpacing, 0.95f);
            return t;
        }

        /// <summary>Une ligne qui ne peut jamais sortir de son
        /// cadre : pas de wrap parasite, best-fit borné et
        /// troncature verticale. À utiliser pour noms, titres,
        /// valeurs et libellés courts dynamiques.</summary>
        public static Text ContenirUneLigne(Text t, int minSize = 12)
        {
            if (t == null) return t;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return Contenir(t, minSize);
        }

        /// <summary>Titre de fenetre centre geometriquement
        /// (Dave 2026-12-19 : titres centres partout), marges
        /// symetriques pour ne jamais toucher X/or/icone, une
        /// ligne contenue par best-fit borne.</summary>
        public static Text CentrerTitreFenetre(Text t,
            float margeX = 104f, int minSize = 14)
        {
            if (t == null) return t;
            t.gameObject.name = "TitreFenetre";
            t.alignment = TextAnchor.MiddleCenter;
            var rt = t.rectTransform;
            // Dave 2026-12-19 : centré ne suffit pas, les glyphes
            // doivent rester loin des bordures peintes et du X.
            // Marge symétrique minimale 104 ; un titre long part
            // déjà en police plus petite, puis le best-fit borné
            // peut encore descendre jusqu'à 14.
            float marge = Mathf.Max(margeX, 104f);
            rt.offsetMin = new Vector2(marge, TitreFenetreBas);
            rt.offsetMax = new Vector2(-marge, TitreFenetreHaut);
            int longueur = (t.text ?? "").Length;
            if (longueur > 38) t.fontSize = Mathf.Min(t.fontSize, 21);
            else if (longueur > 28) t.fontSize = Mathf.Min(t.fontSize, 24);
            else if (longueur > 20) t.fontSize = Mathf.Min(t.fontSize, 27);
            return ContenirUneLigne(t, Mathf.Min(minSize, 14));
        }

        /// <summary>Clamp responsive d'une fenêtre centrée :
        /// dimensions souhaitées au maximum, jamais plus que le
        /// canvas moins 32 px. Corrige les fenêtres fixes
        /// 1240x960 coupées quand l'échelle d'interface dépasse
        /// 100 % ou quand la Game view est plus petite.</summary>
        public static void ContenirFenetre(GameObject fenetre,
            float largeurMax, float hauteurMax)
        {
            if (fenetre == null) return;
            var garde = fenetre.GetComponent<FenetreContenue>();
            if (garde == null)
                garde = fenetre.AddComponent<FenetreContenue>();
            garde.LargeurMax = largeurMax;
            garde.HauteurMax = hauteurMax;
            garde.AjusterMaintenant();
        }

        /// <summary>Hauteur de ligne de liste selon le wrap estime
        /// (caracteres/ligne a la taille de police donnee) : une
        /// ligne de journal grandit au lieu de laisser son titre
        /// long deborder sur la suivante (Dave 2026-12-17).</summary>
        public static float HauteurLigne(string texte,
            int caracteresParLigne, float hauteurParLigne,
            float hauteurBase)
        {
            int lignes = 0;
            foreach (string l in (texte ?? "").Split('\n'))
                lignes += Mathf.Max(1,
                    Mathf.CeilToInt((float)l.Length
                                    / caracteresParLigne));
            return Mathf.Max(hauteurBase,
                lignes * hauteurParLigne + 10f);
        }

        public static Button Button(Transform parent, string text, int size,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, Color? fill = null)
        {
            var img = FramedPanel(parent, "Button_" + text, fill ?? AubeliaPalette.PanelLight, aMin, aMax, oMin, oMax);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.transition = Selectable.Transition.ColorTint;
            EtatsBouton(btn);
            // Dave 2026-12-19 : le libellé ne doit pas seulement
            // tenir, il doit respirer loin des bordures. Inset
            // 16/6 pour boutons et onglets ; X reste l'exception
            // compacte 6/6. Best-fit plus bas pour les textes
            // longs plutôt que des glyphes collés au cadre.
            bool compact = (text ?? "").Trim().Length <= 1;
            float insetX = compact ? 6f : 16f;
            var libelle = Label(img.transform, text, size,
                AubeliaPalette.Cream,
                Vector2.zero, Vector2.one, new Vector2(insetX, 6),
                new Vector2(-insetX, -6), TextAnchor.MiddleCenter);
            Contenir(libelle, Mathf.Max(10, size - 8));
            return btn;
        }

        /// <summary>Voile doux plein ecran derriere une fenetre
        /// systeme (charbon translucide, jamais noir dur) : bloque
        /// les clics vers le monde pendant que la fenetre est
        /// ouverte (audit D-11, fenetres U/P/O). A poser AVANT la
        /// fenetre dans le meme canvas, sous le meme root bascule.</summary>
        public static Image Voile(Transform parent)
        {
            return Panel(parent, "Voile",
                new Color(0.16f, 0.13f, 0.10f, 0.42f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        }

        /// <summary>Barre de defilement verticale fine or/brun a
        /// droite d'une liste (audit inventaire P1-8 : aucun indice
        /// qu'il y a du contenu sous le pli). Le parent est le fond
        /// de liste ; la barre se pose sur son bord droit.</summary>
        public static Scrollbar BarreDefilement(ScrollRect scroll,
                                                Transform parent)
        {
            var fond = Panel(parent, "BarreDefilement",
                new Color(AubeliaPalette.PanelDeep.r,
                    AubeliaPalette.PanelDeep.g,
                    AubeliaPalette.PanelDeep.b, 0.75f),
                new Vector2(1, 0), new Vector2(1, 1),
                new Vector2(-16, 4), new Vector2(-2, -4));
            var zone = Rect(fond.transform, "SlidingArea",
                Vector2.zero, Vector2.one,
                new Vector2(2, 2), new Vector2(-2, -2));
            var poignee = Panel(zone, "Handle", AubeliaPalette.Gold,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var barre = fond.gameObject.AddComponent<Scrollbar>();
            barre.direction = Scrollbar.Direction.BottomToTop;
            barre.handleRect = poignee.rectTransform;
            barre.targetGraphic = poignee;
            EtatsBouton2(barre);
            if (scroll != null)
            {
                scroll.verticalScrollbar = barre;
                scroll.verticalScrollbarVisibility =
                    ScrollRect.ScrollbarVisibility.Permanent;
            }
            return barre;
        }

        static void EtatsBouton2(Scrollbar barre)
        {
            barre.transition = Selectable.Transition.ColorTint;
            var colors = barre.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.38f, 1.30f, 1.18f, 1f);
            colors.pressedColor = new Color(1.65f, 1.42f, 1.02f, 1f);
            colors.disabledColor = new Color(0.52f, 0.48f, 0.44f, 0.60f);
            colors.fadeDuration = 0.08f;
            barre.colors = colors;
        }

        /// <summary>Etats de bouton VISIBLES (audit 2026-12-16 : survol
        /// 1,00:1, litteralement invisible). ColorTint MULTIPLIE la
        /// couleur du fond : pour eclaircir au survol il faut des
        /// facteurs &gt; 1, pas une couleur absolue plus claire.
        /// Survol +35 %, appui dore, selectionne chaud, desactive
        /// attenue mais lisible. A appliquer aussi aux boutons crees
        /// a la main (cases inventaire/competences/livre).</summary>
        public static void EtatsBouton(Button btn)
        {
            if (btn == null) return;
            if (btn.targetGraphic == null)
                btn.targetGraphic = btn.GetComponent<Image>();
            btn.transition = Selectable.Transition.ColorTint;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.38f, 1.30f, 1.18f, 1f);
            colors.pressedColor = new Color(1.65f, 1.42f, 1.02f, 1f);
            colors.selectedColor = new Color(1.32f, 1.24f, 1.06f, 1f);
            colors.disabledColor = new Color(0.52f, 0.48f, 0.44f, 0.60f);
            colors.fadeDuration = 0.08f;
            btn.colors = colors;
        }
    }

    /// Fenetre centree jamais plus large que le canvas moins
    /// 32 px (QA 2026-12-17 : Game view retrecie, fenetres fixes
    /// 1240/1500 coupees a gauche). Hauteur deja ancree haut/bas.
    public class FenetreResponsiveT2 : MonoBehaviour
    {
        public float LargeurMax = 1240f;
        RectTransform _rt;
        void OnEnable() { _rt = GetComponent<RectTransform>(); Ajuster(); }
        void Update() { Ajuster(); }
        void Ajuster()
        {
            if (_rt == null || _rt.parent == null) return;
            var parent = _rt.parent as RectTransform;
            if (parent == null) return;
            float dispo = Mathf.Max(320f, parent.rect.width - 32f);
            float demi = Mathf.Min(LargeurMax, dispo) * 0.5f;
            if (Mathf.Abs(_rt.offsetMin.x + demi) > 0.5f)
            {
                _rt.offsetMin = new Vector2(-demi, 16f);
                _rt.offsetMax = new Vector2(demi, -16f);
            }
        }
    }

    /// Fenêtre centrée contenue dans le canvas : taille souhaitée
    /// au maximum, marges de 16 px minimum sur les quatre côtés,
    /// quelle que soit l'échelle d'interface ou la Game view.
    public class FenetreContenue : MonoBehaviour
    {
        public float LargeurMax = 1240f;
        public float HauteurMax = 960f;
        public float CentreX;
        public float LargeurGroupe;
        public float BordGaucheGroupe;
        public float BordDroitGroupe;
        RectTransform _rt;

        void OnEnable() { AjusterMaintenant(); }
        void Update() { AjusterMaintenant(); }

        public void AjusterMaintenant()
        {
            if (_rt == null) _rt = GetComponent<RectTransform>();
            if (_rt == null || _rt.parent == null) return;
            var parent = _rt.parent as RectTransform;
            if (parent == null) return;
            float largeur = Mathf.Min(LargeurMax,
                Mathf.Max(320f, parent.rect.width - 32f));
            float hauteur = Mathf.Min(HauteurMax,
                Mathf.Max(280f, parent.rect.height - 32f));
            // Groupe asymetrique (creation : formulaire centre +
            // apercu a droite, bord droit 904) : decaler juste
            // assez pour rentrer le bord droit, sans sortir le
            // bord gauche. QA 1,30 : l'apercu sortait de 148 px.
            float decalage = 0f;
            if (BordDroitGroupe > BordGaucheGroupe)
            {
                float bordMax = parent.rect.width * 0.5f - 16f;
                decalage = Mathf.Min(0f, bordMax - BordDroitGroupe);
                if (BordGaucheGroupe + decalage < -bordMax)
                    decalage = -bordMax - BordGaucheGroupe;
            }
            else if (LargeurGroupe > 0f)
                decalage = -Mathf.Clamp((LargeurGroupe + 32f
                    - parent.rect.width) * 0.5f, 0f, 320f);
            float centre = CentreX + decalage;
            var min = new Vector2(centre - largeur * 0.5f,
                -hauteur * 0.5f);
            var max = new Vector2(centre + largeur * 0.5f,
                hauteur * 0.5f);
            if (Vector2.Distance(_rt.offsetMin, min) > 0.5f ||
                Vector2.Distance(_rt.offsetMax, max) > 0.5f)
            {
                _rt.offsetMin = min;
                _rt.offsetMax = max;
            }
        }
    }
}
