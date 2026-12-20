// Habillage des MENUS Aubelia (lot B, 2026-12-17) — aucun design
// par primitives/code : ce fichier ne fait que poser, en 9-slice,
// l'art d'interface EXISTANT du Godot (assets/ui/flyff : button,
// panel_background, window_frame, title_bar — la gamme Flyff
// obsidienne/or validée par Dave), recopié dans
// Resources/MenuAccueil/ et recoloré par intégration seulement :
// le noir bleuté d'origine est relevé en charbon chaud brun
// (3A302A, palette Aubelia) pour le contraste doux et la
// sélection « simpliste éclaircie » validée ; l'or est gardé.
// Le code = layout/intégration, jamais le dessin.
//
// Correctif QA Play 2026-12-17 (cadre doré géant, contenu
// minuscule/chevauché, boutons ovales étirés, panneau d'aide
// invisible) : la cause était ppu=1 — Unity affiche une bordure
// 9-slice de B px sur B/ppu*100 px canvas, donc ppu=1 gonflait
// chaque bordure x100, le centre des sprites disparaissait et
// seuls les coins écrasés restaient. Les originaux géants
// (bouton 1290x512, cadre 1454x1319…) sont INTACTS ; on pose
// des dérivés *-slice découpés/redimensionnés par intégration
// (centre plat retiré, coins/liserets/ornements peints gardés)
// dimensionnés pour les rects réels des menus, à ppu=100 :
// 1 px de bordure = 1 px canvas (référence 1920x1080). Le
// bouton pilule d'origine donne des bouts en feuille à hauteur
// de bouton : bouton-slice reprend les coins arrondis peints
// du panneau, même gamme obsidienne/or.
// Périmètre : accueil, sélection/création, paramètres,
// accessibilité. HUD/minimap/dialogues non touchés (UiFactory
// partagé inchangé).
using UnityEngine;
using UnityEngine.UI;

namespace Aubelia.UI.T5
{
    public static class HabillageMenuAubelia
    {
        // Teintes sur l'art (multiplication) : jamais de fond plat
        // codé, l'état se lit par la lumière chaude sur l'image.
        public static readonly Color TeinteNormale =
            new Color(1.04f, 1.00f, 0.94f, 1f);
        public static readonly Color TeintePrimaire =
            new Color(1.28f, 1.12f, 0.78f, 1f); // or chaud, action 1
        public static readonly Color TeinteChoisie =
            new Color(1.22f, 1.08f, 0.80f, 1f);
        public static readonly Color TeinteDanger =
            new Color(1.25f, 0.82f, 0.74f, 1f);
        public static readonly Color TeinteAttenuee =
            new Color(0.84f, 0.79f, 0.74f, 0.95f);

        static Sprite _bouton, _panneau, _cadre, _barreTitre, _onglet;
        static bool _charge;

        static Sprite Charger(string nomSlice, string nomOrigine,
                              Vector4 bordure)
        {
            var tex = Resources.Load<Texture2D>(
                          "MenuAccueil/" + nomSlice)
                      ?? Resources.Load<Texture2D>(
                          "MenuAccueil/" + nomOrigine);
            if (tex == null)
            {
                Debug.LogWarning("[Menus] Art d'interface absent : " +
                                 nomSlice + " (repli fond palette).");
                return null;
            }
            // ppu = 100 (défaut CanvasScaler) : bordure affichée =
            // bordure px / ppu * 100 = bordure en px canvas.
            // JAMAIS ppu=1 : bordures x100, centre du sprite
            // supprimé, cadre géant (QA Play 2026-12-17).
            return Sprite.Create(tex,
                new Rect(0, 0, tex.width, tex.height),
                Vector2.one * 0.5f, 100f, 0,
                SpriteMeshType.FullRect, bordure);
        }

        static void Assurer()
        {
            if (_charge) return;
            _charge = true;
            // Bordures (gauche, bas, droite, haut) en px canvas,
            // mesurées sur les dérivés *-slice et vérifiées en
            // simulation 9-slice aux tailles réelles des menus
            // (bouton 210x40…612x138, fenêtre 660x800…1040x960,
            // panneau accueil 880x280, barre 1920x132) : chaque
            // rect dépasse la somme de ses bordures, le centre
            // plat s'étire, coins/ornements gardent leur taille.
            // bouton-slice 320x128 (coins peints du panneau),
            // panneau-slice 640x440 (liseret inset ~18),
            // cadre-slice 768x696 (ornements de coins, centre
            // transparent, liseret intérieur inset ~58 : avec la
            // marge 64 de Cadre(), il tombe ~6 px dans la
            // fenêtre, ornements dehors), barre-titre-slice
            // 768x144 (ornements d'extrémité).
            _bouton = Charger("bouton-profondeur-slice", "bouton-slice",
                              new Vector4(64, 32, 64, 32));
            _panneau = Charger("panneau-profondeur-slice", "panneau-slice",
                               new Vector4(40, 40, 40, 40));
            _cadre = Charger("cadre-slice", "cadre-fenetre-aubelia",
                             new Vector4(128, 116, 128, 116));
            _barreTitre = Charger("barre-titre-slice",
                                  "barre-titre-aubelia",
                                  new Vector4(76, 22, 76, 22));
            // Onglet trapèze d'origine illisible à 40 px de haut
            // (deux arcs dorés, flancs perdus en simulation) :
            // même art bouton peint, l'état se lit à la teinte.
            _onglet = _bouton;
        }

        // Petit bouton carré/court (X 36x36, +/- 80x40, flèches
        // 70x44) : l'art 9-slice s'y écrase en œil ovale. On
        // garde alors l'aplat palette + liseret fin d'UiFactory,
        // net et lisible. Taille connue seulement si les ancres
        // sont confondues sur l'axe (cas de ces boutons).
        static bool TropPetitPourArt(Image img)
        {
            var rt = img.rectTransform;
            bool largeurConnue = rt.anchorMin.x == rt.anchorMax.x;
            bool hauteurConnue = rt.anchorMin.y == rt.anchorMax.y;
            return (largeurConnue && rt.sizeDelta.x < 100f)
                || (hauteurConnue && rt.sizeDelta.y < 36f);
        }

        /// <summary>Pose l'art bouton pilule sur une Image de
        /// bouton de menu. Sans art (fichier absent), garde le
        /// fond palette existant : jamais d'écran cassé.</summary>
        public static void Bouton(Image img, Color? teinte = null)
        {
            if (img == null || TropPetitPourArt(img)) return;
            Assurer();
            if (_bouton != null)
            {
                img.sprite = _bouton;
                img.type = Image.Type.Sliced;
                img.color = teinte ?? TeinteNormale;
                var contour = img.GetComponent<Outline>();
                if (contour != null) Object.Destroy(contour);
                OmbrePortee(img, 5f, 0.40f);
            }
        }

        /// <summary>Panneau obsidienne/or (fond de fenêtre, liste
        /// de personnages, barre d'actions).</summary>
        public static void Panneau(Image img, Color? teinte = null)
        {
            if (img == null) return;
            Assurer();
            if (_panneau != null)
            {
                img.sprite = _panneau;
                img.type = Image.Type.Sliced;
                img.color = teinte ?? TeinteNormale;
                var contour = img.GetComponent<Outline>();
                if (contour != null) Object.Destroy(contour);
                OmbrePortee(img, 5f, 0.40f);
            }
        }

        /// <summary>Cadre ornemental à centre transparent, posé en
        /// surimpression du panneau (jamais cliquable).</summary>
        public static Image Cadre(Transform parent, string nom,
                                  float marge = 64f)
        {
            Assurer();
            if (_cadre == null) return null;
            // Cadre débordant : son liseret intérieur tombe sur le
            // bord du panneau, les ornements vivent dehors —
            // jamais de double cadre qui traverse le contenu
            // (maquette lot B).
            var rt = UiFactory.Rect(parent, nom, Vector2.zero,
                                    Vector2.one,
                                    new Vector2(-marge, -marge),
                                    new Vector2(marge, marge));
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = _cadre;
            img.type = Image.Type.Sliced;
            img.color = TeinteNormale;
            img.raycastTarget = false;
            // Sous le contenu : les ornements ne mangent plus le
            // début des libellés (QA polish 2026-12-17).
            if (parent.childCount > 1) rt.SetSiblingIndex(1);
            return img;
        }

        /// <summary>Barre de titre ornementale derrière un titre
        /// de fenêtre de menu.</summary>
        public static Image BarreTitre(Transform parent, string nom,
                                       Vector2 aMin, Vector2 aMax,
                                       Vector2 oMin, Vector2 oMax)
        {
            Assurer();
            if (_barreTitre == null) return null;
            // Barre pleine largeur : pointes ornamentales (76 px)
            // jamais sur le cadre peint ni sous le X (Dave
            // 2026-12-19) : marge laterale minimale 112.
            if (aMin.x == 0f && aMax.x == 1f)
            {
                oMin.x = Mathf.Max(oMin.x, 112f);
                oMax.x = Mathf.Min(oMax.x, -112f);
            }
            var rt = UiFactory.Rect(parent, nom, aMin, aMax, oMin, oMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = _barreTitre;
            img.type = Image.Type.Sliced;
            img.color = TeinteNormale;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Onglet Flyff (choix exclusifs des menus :
        /// contraste, caméra, modèle) — même art, teinte d'état.</summary>
        public static void Onglet(Image img, Color? teinte = null)
        {
            if (img == null || TropPetitPourArt(img)) return;
            Assurer();
            if (_onglet != null)
            {
                img.sprite = _onglet;
                img.type = Image.Type.Sliced;
                img.color = teinte ?? TeinteNormale;
                var contour = img.GetComponent<Outline>();
                if (contour != null) Object.Destroy(contour);
                OmbrePortee(img, 5f, 0.40f);
            }
        }

        /// <summary>Profondeur intérieure d'un grand panneau :
        /// double liseret (même art en retrait) + grain du
        /// parchemin peint existant à très faible alpha. Posé
        /// sous le contenu (sibling 0), jamais cliquable.</summary>
        public static void Profondeur(Transform panneau,
                                      float retrait = 12f)
        {
            if (panneau == null) return;
            Assurer();
            if (_panneau != null)
            {
                var rt = UiFactory.Rect(panneau, "CadreInterieur",
                    Vector2.zero, Vector2.one,
                    new Vector2(retrait, retrait),
                    new Vector2(-retrait, -retrait));
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = _panneau;
                img.type = Image.Type.Sliced;
                img.color = new Color(0.82f, 0.77f, 0.72f, 0.38f);
                img.raycastTarget = false;
                rt.SetSiblingIndex(0);
            }
            var grain = ImagePeinte(panneau, "GrainParchemin",
                "parchemin-profondeur", Vector2.zero, Vector2.one,
                new Vector2(retrait + 6f, retrait + 6f),
                new Vector2(-retrait - 6f, -retrait - 6f),
                new Color(0.66f, 0.52f, 0.38f, 0.13f));
            if (grain != null)
            {
                grain.preserveAspect = false;
                grain.transform.SetSiblingIndex(
                    Mathf.Min(1, panneau.childCount - 1));
            }
        }

        /// <summary>Ombre portée douce (profondeur demandée par
        /// Dave 2026-12-17, jamais noir dur) sous panneau/bouton
        /// peint. Les slices profondeur sont dérivés des assets
        /// peints existants fondus avec le fond village de nuit :
        /// matière dans le fond, bordures or inchangées.</summary>
        public static void OmbrePortee(Image img, float distance,
                                       float alpha)
        {
            if (img == null) return;
            var ombre = img.GetComponent<Shadow>();
            if (ombre == null)
                ombre = img.gameObject.AddComponent<Shadow>();
            ombre.effectColor = new Color(0.10f, 0.07f, 0.05f, alpha);
            ombre.effectDistance =
                new Vector2(distance * 0.6f, -distance);
            ombre.useGraphicAlpha = true;
        }

        /// <summary>Image peinte existante telle quelle (fond du
        /// menu Échap Godot, icônes menu_* 160x160) posée en
        /// layout seulement. Retourne null si absente.</summary>
        public static Image ImagePeinte(Transform parent, string nom,
                                        string ressource,
                                        Vector2 aMin, Vector2 aMax,
                                        Vector2 oMin, Vector2 oMax,
                                        Color? teinte = null)
        {
            var tex = Resources.Load<Texture2D>(
                "MenuAccueil/" + ressource);
            if (tex == null) return null;
            var rt = UiFactory.Rect(parent, nom, aMin, aMax, oMin, oMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Sprite.Create(tex,
                new Rect(0, 0, tex.width, tex.height),
                Vector2.one * 0.5f);
            img.preserveAspect = true;
            img.color = teinte ?? Color.white;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Applique l'art bouton à tous les boutons de
        /// menu sous une racine (paramètres/accessibilité bâtis
        /// par UiFactory). Les teintes d'état posées ensuite par
        /// les fenêtres (choisi/danger) restent prioritaires :
        /// appeler avant Rafraichir, ou les Rafraichir reposent
        /// leurs teintes en Teinte* ci-dessus.</summary>
        public static void BoutonsSous(Transform racine)
        {
            if (racine == null) return;
            foreach (var bouton in
                     racine.GetComponentsInChildren<Button>(true))
                Bouton(bouton.GetComponent<Image>());
        }
    }
}
