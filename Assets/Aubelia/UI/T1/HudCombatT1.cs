// HUD combat T1 — parité Godot hud.gd (lot C / audit A 2026-12-17) :
// cadre héros haut-gauche compact (portrait + anneau peint
// portrait_ring, badge niveau, vie/mana/endurance/XP étiquetées),
// buffs/debuffs SOUS le cadre (Godot), cadre de cible à DROITE du
// cadre héros (Godot/RO3, avant : dessous), flèche de guidage
// haut-centre seulement quand une quête est active (Dave,
// 2026-12-19 soir : boussole enlevée complètement), barre d'action
// bas-centre attaque de base (icon_attack Godot, clic gauche) |
// sorts 1-5 | essence R, cases item_slot peintes, badge touche
// bas-droite et coût SP haut-gauche (Godot), recharge en dixièmes
// sous 3 s, teinte bleue si mana insuffisant. Kit peint porté dans
// Resources/AubeliaHud (voir CarteAubeliaCommune.SpriteHud) —
// aucun design par primitives, le code pose images/textes.
// Esquive/parade Godot (Maj/Q) : pas d'équivalent gameplay Unity
// (Maj = course), aucun emplacement factice affiché.
// Tracker quêtes = QuestHud ; minimap = MinimapT1/T2/T3/T4.
//
// SOURCE UNIQUE DE LA BARRE (audit interface 2026-12-16, P0) : la
// barre AFFICHEE est celle qui est LANCEE. Le proprietaire actif est
// l'extension T2/T3 quand elle a PrendreBarre, sinon JoueurT1 ; le
// HUD lit SortBarre/RechargeRestante chez lui, jamais la copie du
// coordinateur (qui ne sert plus que de repli sans combattant).
// L'AssembleurT1 n'ecoute plus 1-5 (double lancement/toasts faux).
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Gameplay.T3Combat;
using UnityEngine;
using UnityEngine.UI;

namespace Aubelia.UI.T1
{
    public partial class HudCombatT1 : MonoBehaviour
    {
        CoordinateurT1 _coord;
        JoueurT1 _joueur;
        ExtensionJoueurT2 _ext2;
        ExtensionJoueurT3 _ext3;
        GameObject _root;
        Text _nom, _essence, _badgeNiveau;
        Image _portrait;
        string _portraitApparence = "";
        Image _vie, _mana, _endurance, _exp;
        Text _vieTexte, _manaTexte, _enduranceTexte, _expTexte;
        readonly Image[] _cellulesSorts = new Image[5];
        readonly Image[] _icones = new Image[5];
        readonly Image[] _recharges = new Image[5];
        readonly Text[] _nomsSorts = new Text[5];
        readonly Text[] _coutsSorts = new Text[5];
        readonly Text[] _rechargeTextes = new Text[5];
        readonly Dictionary<string, Sprite> _sprites = new();

        // Cadre de cible (Tab) + buffs/debuffs : icones existantes
        // seulement (AubeliaSortsT1/T2), aucun art par code.
        GameObject _cibleRoot;
        Text _cibleNom, _cibleSous, _cibleTexte;
        Image _cibleVie, _ciblePortrait;
        string _cibleDossier = "";
        const int BuffMax = 8;
        readonly GameObject[] _buffCases = new GameObject[BuffMax];
        readonly Image[] _buffIcones = new Image[BuffMax];
        readonly Text[] _buffTextes = new Text[BuffMax];

        public void Brancher(CoordinateurT1 coord)
        {
            _coord = coord;
            if (_root == null) Construire();
            Rafraichir();
        }

        /// <summary>Compatibilite : le voile vient maintenant de la
        /// recharge REELLE du proprietaire de la barre (Rafraichir),
        /// plus d'un signal separe qui pouvait diverger.</summary>
        public void SortLance(string slug) { Rafraichir(); }

        void Update() { if (_root != null && _root.activeSelf) Rafraichir(); }

        // Le combattant qui lance vraiment les sorts 1-5 en ce moment.
        void ResoudreCombattant()
        {
            if (_joueur == null)
                _joueur = FindFirstObjectByType<JoueurT1>();
            if (_ext2 == null)
                _ext2 = FindFirstObjectByType<ExtensionJoueurT2>();
            if (_ext3 == null)
                _ext3 = FindFirstObjectByType<ExtensionJoueurT3>();
        }

        string SlugBarre(int touche)
        {
            ResoudreCombattant();
            if (_ext3 != null && _ext3.enabled && _ext3.PrendreBarre)
                return _ext3.SortBarre(touche);
            if (_ext2 != null && _ext2.enabled && _ext2.PrendreBarre)
                return _ext2.SortBarre(touche);
            if (_joueur != null) return _joueur.SortBarre(touche);
            return _coord != null ? _coord.Barre.SortAssigne(touche) : null;
        }

        float RechargeRestante(string slug)
        {
            if (string.IsNullOrEmpty(slug)) return 0f;
            ResoudreCombattant();
            if (_ext3 != null && _ext3.enabled && _ext3.PrendreBarre)
                return _ext3.RechargeRestante(slug);
            if (_ext2 != null && _ext2.enabled && _ext2.PrendreBarre)
                return _ext2.RechargeRestante(slug);
            return _joueur != null ? _joueur.RechargeRestante(slug) : 0f;
        }

        // Badge touche bas-droite de case (Godot : fond sombre
        // arrondi, jamais sur l'icône).
        static void BadgeTouche(Transform cellule, string touche)
        {
            var pill = UiFactory.FramedPanel(cellule, "Touche",
                new Color(AubeliaPalette.PanelDeep.r,
                          AubeliaPalette.PanelDeep.g,
                          AubeliaPalette.PanelDeep.b, 0.92f),
                new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-42, 6), new Vector2(-6, 30),
                CarteAubeliaCommune.BordCarte);
            pill.raycastTarget = false;
            var t = UiFactory.Label(pill.transform, touche, 14,
                AubeliaPalette.GoldBright, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            Contenir(t, 11, 14, true);
        }

        // Texte HUD contenu dans son cadre (capture Dave
        // 2026-12-17 19 h 05 : labels serres, noms de sorts qui
        // debordaient sous la barre). UiFactory.Label laisse
        // verticalOverflow=Overflow : tout label HUD passe ici —
        // wrap, troncature verticale, taille auto BORNEE entre
        // min et max, interligne resserre. Jamais de texte hors
        // cadre, jamais de police minuscule illisible.
        static Text Contenir(Text t, int min, int max,
                             bool uneLigne = false)
        {
            // uneLigne : pas de wrap, la taille auto retrecit le
            // texte dans le cadre (QA Play 2026-12-17 : les
            // chiffres de cible wrappaient « (100 %) » sous la
            // barre et « Lumière » sortait de sa case malgre le
            // best-fit en mode Wrap).
            t.horizontalOverflow = uneLigne
                ? HorizontalWrapMode.Overflow
                : HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = min;
            t.resizeTextMaxSize = max;
            t.lineSpacing = 0.92f;
            return t;
        }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaHudT1Canvas", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20; // sous tracker (30) et fenêtres (40+)
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            CarteAubeliaCommune.ConfigurerEchelleHud(scaler);
            _root = canvasGo;

            // Guidage quêtes : flèche haut-centre seulement
            // quand une quête est active (Dave, 2026-12-19
            // soir : plus de boussole du tout).
            ConstruireGuidage(canvasGo.transform);

            // ---- Cadre personnage haut-gauche (compact, Godot) ----
            var cadre = CarteAubeliaCommune.FondPanneauHud(
                canvasGo.transform, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(24, -208), new Vector2(444, -24));
            _portrait = UiFactory.Panel(cadre.transform, "Portrait",
                new Color(0, 0, 0, 0), new Vector2(0, 1),
                new Vector2(0, 1), new Vector2(18, -146),
                new Vector2(138, -18));
            _portrait.preserveAspect = true;
            _portrait.raycastTarget = false;
            CarteAubeliaCommune.ImageHud(cadre.transform,
                "portrait_ring", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(12, -152), new Vector2(144, -12),
                preserverAspect: true);
            var badge = UiFactory.FramedPanel(cadre.transform, "Badge",
                AubeliaPalette.Panel, new Vector2(0, 1),
                new Vector2(0, 1), new Vector2(106, -56),
                new Vector2(148, -14), AubeliaPalette.Gold);
            badge.raycastTarget = false;
            _badgeNiveau = Contenir(UiFactory.Label(badge.transform,
                "1", 20, AubeliaPalette.GoldBright, Vector2.zero,
                Vector2.one, Vector2.zero, Vector2.zero,
                TextAnchor.MiddleCenter, FontStyle.Bold), 14, 20, true);
            _nom = Contenir(UiFactory.Label(cadre.transform, "", 22,
                AubeliaPalette.GoldBright,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(158, -56), new Vector2(-16, -14),
                TextAnchor.MiddleLeft, FontStyle.Bold), 10, 22, true);
            // Jauges respirees : endurance/XP etaient plus basses
            // (16/12 px) que leur texte (15 px) — labels serres et
            // chiffres qui debordaient haut/bas du cadre.
            _vie = Barre(cadre.transform, 60, 26, "VIE",
                AubeliaPalette.Hp, out _vieTexte,
                tailleEtiquette: 15, tailleTexte: 17);
            _mana = Barre(cadre.transform, 92, 23, "MANA",
                AubeliaPalette.Sp, out _manaTexte,
                tailleEtiquette: 14, tailleTexte: 16);
            _endurance = Barre(cadre.transform, 121, 20, "END.",
                AubeliaPalette.Hex("C2A15C"), out _enduranceTexte,
                tailleEtiquette: 13, tailleTexte: 15);
            _exp = Barre(cadre.transform, 147, 18, "XP",
                AubeliaPalette.Xp, out _expTexte,
                tailleEtiquette: 12, tailleTexte: 13);

            // Rangee buffs/debuffs SOUS le cadre (Godot), cases
            // item_slot peintes, secondes restantes en coin.
            for (int i = 0; i < BuffMax; i++)
            {
                float x = 24 + i * 48;
                var cellule = CarteAubeliaCommune.ImageHud(
                    canvasGo.transform, "item_slot",
                    new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(x, -258), new Vector2(x + 42, -216),
                    bordure: 26f);
                _buffCases[i] = cellule.gameObject;
                _buffIcones[i] = UiFactory.Panel(cellule.transform,
                    "Icone", Color.white, Vector2.zero, Vector2.one,
                    new Vector2(7, 7), new Vector2(-7, -7));
                _buffIcones[i].preserveAspect = true;
                _buffIcones[i].raycastTarget = false;
                _buffTextes[i] = Contenir(UiFactory.Label(
                    cellule.transform, "", 14, AubeliaPalette.Cream,
                    new Vector2(0, 0), new Vector2(1, 0),
                    new Vector2(0, 0), new Vector2(-3, 18),
                    TextAnchor.MiddleRight, FontStyle.Bold), 10, 14);
                _buffCases[i].SetActive(false);
            }

            // ---- Cadre de cible a DROITE du cadre heros (Godot) ----
            var cible = CarteAubeliaCommune.FondPanneauHud(
                canvasGo.transform, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(456, -238), new Vector2(780, -118));
            _cibleRoot = cible.gameObject;
            _ciblePortrait = UiFactory.Panel(cible.transform,
                "PortraitCible", new Color(0, 0, 0, 0),
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(16, -112), new Vector2(112, -16));
            _ciblePortrait.preserveAspect = true;
            _ciblePortrait.raycastTarget = false;
            CarteAubeliaCommune.ImageHud(cible.transform,
                "portrait_ring", new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(12, -116), new Vector2(116, -12),
                preserverAspect: true);
            _cibleNom = Contenir(UiFactory.Label(cible.transform,
                "", 22, AubeliaPalette.Cream, new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(116, -44),
                new Vector2(-22, -12),
                TextAnchor.MiddleLeft, FontStyle.Bold), 15, 22, true);
            _cibleSous = Contenir(UiFactory.Label(cible.transform,
                "", 17, AubeliaPalette.CreamDim, new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(116, -68),
                new Vector2(-22, -46), TextAnchor.MiddleLeft), 14, 17, true);
            _cibleVie = Barre(cible.transform, 82, 26, "VIE",
                AubeliaPalette.Hp, out _cibleTexte, margeGauche: 128,
                tailleEtiquette: 14, tailleTexte: 16);
            _cibleRoot.SetActive(false);

            // ---- Barre d'action bas-centre : attaque | 1-5 | R ----
            var barre = CarteAubeliaCommune.FondPanneauHud(
                canvasGo.transform, new Vector2(0.5f, 0),
                new Vector2(0.5f, 0), new Vector2(-330, 24),
                new Vector2(330, 182));
            // Attaque de base (icon_attack Godot, clic gauche reel).
            var attaque = CarteAubeliaCommune.ImageHud(barre.transform,
                "item_slot", new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(-306, 68), new Vector2(-232, 142),
                bordure: 26f);
            CarteAubeliaCommune.ImageHud(attaque.transform,
                "icon_attack", Vector2.zero, Vector2.one,
                new Vector2(7, 7), new Vector2(-7, -7),
                preserverAspect: true);
            BadgeTouche(attaque.transform, "Clic");
            Contenir(UiFactory.Label(barre.transform, "Attaque", 15,
                AubeliaPalette.CreamDim, new Vector2(0.5f, 0),
                new Vector2(0.5f, 0), new Vector2(-308, 14),
                new Vector2(-230, 56), TextAnchor.MiddleCenter),
                12, 15, true);
            var sep = UiFactory.Panel(barre.transform, "Separateur",
                CarteAubeliaCommune.BordCarte,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(-221, 74), new Vector2(-218, 134));
            sep.raycastTarget = false;
            for (int i = 0; i < 5; i++)
            {
                float x = -206 + i * 82; // groupe centré, marges 24/24 (Dave)
                var cellule = CarteAubeliaCommune.ImageHud(
                    barre.transform, "item_slot",
                    new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                    new Vector2(x, 68), new Vector2(x + 74, 142),
                    bordure: 26f);
                _cellulesSorts[i] = cellule;
                _icones[i] = UiFactory.Panel(cellule.transform,
                    "Icone", Color.white,
                    Vector2.zero, Vector2.one,
                    new Vector2(7, 7), new Vector2(-7, -7));
                _icones[i].preserveAspect = true;
                _icones[i].raycastTarget = false;
                _recharges[i] = UiFactory.Panel(cellule.transform,
                    "Recharge", new Color(0.16f, 0.12f, 0.09f, 0.62f),
                    new Vector2(0, 0), new Vector2(1, 0),
                    Vector2.zero, Vector2.zero);
                _recharges[i].raycastTarget = false;
                BadgeTouche(cellule.transform, (i + 1).ToString());
                _rechargeTextes[i] = Contenir(UiFactory.Label(
                    cellule.transform, "", 22, AubeliaPalette.Cream,
                    Vector2.zero, Vector2.one,
                    Vector2.zero, Vector2.zero,
                    TextAnchor.MiddleCenter, FontStyle.Bold), 16, 22, true);
                // Cout SP coin haut-gauche (Godot).
                _coutsSorts[i] = Contenir(UiFactory.Label(
                    cellule.transform, "", 15,
                    AubeliaPalette.Hex("A9C2E0"),
                    new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(8, -28), new Vector2(44, -6),
                    TextAnchor.MiddleLeft, FontStyle.Bold), 12, 15, true);
                // Nom : 2 lignes MAX dans la barre. Zone 84x38
                // (toast QuestHud a 162 : haut de barre a 158)
                // (avant 84x30 : 2 lignes a 14 px = ~34 px, la 2e
                // ligne debordait sous le panneau peint — capture
                // Dave 19 h 05). Taille auto bornee 10-14 : le nom
                // le plus long du catalogue (27 car.) tient en
                // 2 lignes sans sortir ni ecraser le voisin
                // (pas de 86 px, zone de 84 px centree sur la case).
                _nomsSorts[i] = Contenir(UiFactory.Label(
                    barre.transform, "", 15, AubeliaPalette.CreamDim,
                    new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                    new Vector2(x - 1, 14), new Vector2(x + 75, 56),
                    TextAnchor.UpperCenter), 11, 15);
            }
            // Essence R a droite de la barre.
            var ess = CarteAubeliaCommune.ImageHud(barre.transform,
                "item_slot", new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(232, 68), new Vector2(306, 142),
                bordure: 26f);
            BadgeTouche(ess.transform, "R");
            _essence = Contenir(UiFactory.Label(ess.transform,
                "feu", 18, AubeliaPalette.GoldBright, Vector2.zero,
                Vector2.one, new Vector2(6, 18), new Vector2(-6, -6),
                TextAnchor.MiddleCenter, FontStyle.Bold), 13, 20, true);
            Contenir(UiFactory.Label(barre.transform, "Essence", 15,
                AubeliaPalette.CreamDim, new Vector2(0.5f, 0),
                new Vector2(0.5f, 0), new Vector2(230, 14),
                new Vector2(308, 56), TextAnchor.MiddleCenter),
                12, 15, true);
        }

        Image Barre(Transform parent, float yHaut, float hauteur,
                    string etiquette, Color couleur, out Text texte,
                    float margeGauche = 158,
                    int tailleEtiquette = 13, int tailleTexte = 15)
        {
            var fond = UiFactory.FramedPanel(parent, "Barre" + etiquette,
                AubeliaPalette.SlotEmpty,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(margeGauche, -yHaut - hauteur),
                new Vector2(-22, -yHaut));
            var remplissage = UiFactory.Panel(fond.transform,
                "Remplissage", couleur,
                Vector2.zero, Vector2.one,
                new Vector2(2, 2), new Vector2(-2, -2));
            remplissage.raycastTarget = false;
            // Etiquette a gauche + chiffres a droite sur bandeau
            // charbon translucide : lisibles quel que soit le
            // remplissage (avant : creme sur remplissage, 2,0-3,8:1).
            var bandeau = UiFactory.Panel(fond.transform, "Bandeau",
                new Color(AubeliaPalette.PanelDeep.r,
                          AubeliaPalette.PanelDeep.g,
                          AubeliaPalette.PanelDeep.b, 0.24f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            bandeau.raycastTarget = false;
            Contenir(UiFactory.Label(fond.transform, etiquette,
                tailleEtiquette, AubeliaPalette.CreamDim,
                new Vector2(0, 0), new Vector2(0, 1),
                new Vector2(8, 0), new Vector2(58, 0),
                TextAnchor.MiddleLeft, FontStyle.Bold),
                tailleEtiquette - 2, tailleEtiquette, true);
            texte = Contenir(UiFactory.Label(fond.transform, "",
                tailleTexte, AubeliaPalette.Cream,
                Vector2.zero, Vector2.one, new Vector2(58, 0),
                new Vector2(-8, 0),
                TextAnchor.MiddleRight, FontStyle.Bold),
                tailleTexte - 4, tailleTexte, true);
            return remplissage;
        }

        static void Poser(Image barre, float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            var rt = barre.rectTransform;
            rt.anchorMax = new Vector2(fraction, 1f);
            rt.offsetMin = new Vector2(2, 2);
            rt.offsetMax = new Vector2(-2, -2);
        }

        Sprite IconeSort(string slug)
        {
            if (string.IsNullOrEmpty(slug)) return null;
            if (_sprites.TryGetValue(slug, out var sp)) return sp;
            // Icones reelles : T1 (38) puis T2 (75, toutes les classes).
            var tex = Resources.Load<Texture2D>("AubeliaSortsT1/" + slug)
                   ?? Resources.Load<Texture2D>("AubeliaSortsT2/" + slug);
            sp = tex == null ? null : Sprite.Create(tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f));
            _sprites[slug] = sp;
            return sp;
        }

        // Recadrage portrait façon Godot (_refresh_hero_portrait :
        // visage + épaules dans l'anneau, pas le plein corps
        // minuscule). Canvas sprite Unity 256, corps en bas
        // (y image 125-252) : héros = carré haut du corps, cible =
        // carré bas (monstres plus bas dans le canvas).
        static Sprite SpritePortrait(Texture2D tex, bool heros)
        {
            float e = tex.width / 256f;
            var rect = heros
                ? new Rect(73 * e, 31 * e, 110 * e, 110 * e)
                : new Rect(68 * e, 4 * e, 120 * e, 120 * e);
            return Sprite.Create(tex, rect, new Vector2(0.5f, 0.5f));
        }

        static string NomSortContenu(string nom)
        {
            if (string.IsNullOrEmpty(nom) || nom.Length <= 11
                || nom.Contains("\n")) return nom ?? "";
            int milieu = nom.Length / 2;
            int espace = nom.LastIndexOf(' ', milieu);
            if (espace < 3) espace = nom.IndexOf(' ', milieu);
            return espace > 0
                ? nom.Substring(0, espace) + "\n"
                    + nom.Substring(espace + 1)
                : nom;
        }

        public void Rafraichir()
        {
            if (_coord == null || _root == null) return;
            RafraichirGuidage();
            var j = _coord.Joueur;
            if (j == null || _coord.Catalogue == null) return;
            string classe = _coord.Catalogue.Classe(
                string.IsNullOrEmpty(j.EvolutionId) ? j.ClasseId : j.EvolutionId)?.nom
                ?? j.ClasseId;
            _nom.text = $"{j.Nom} — {classe}";
            // Best-fit Legacy en Overflow ne rétrécit pas toujours
            // (QA 2026-12-19 : nom long + Garde-Brume sortait du
            // cadre). Taille déterministe selon la longueur.
            _nom.resizeTextForBestFit = false;
            _nom.fontSize = _nom.text.Length <= 16 ? 22
                : _nom.text.Length <= 21 ? 19
                : _nom.text.Length <= 27 ? 15 : 13;
            _badgeNiveau.text = j.Niveau.ToString();
            if (_portraitApparence != j.Apparence)
            {
                _portraitApparence = j.Apparence;
                string dossier = j.Apparence == "heroine"
                    ? "joueur_fille" : "joueur";
                var tex = Resources.Load<Texture2D>(
                    "AubeliaPerso/" + dossier + "/idle_face");
                if (tex != null)
                {
                    _portrait.sprite = SpritePortrait(tex, true);
                    _portrait.color = Color.white;
                }
            }
            float fractionVie = j.VieMax > 0 ? j.Vie / j.VieMax : 0f;
            Poser(_vie, fractionVie);
            // Alerte vie basse douce (lisibilite camera basse) :
            // pulsation du remplissage sous 30 %, jamais de flash.
            _vie.color = fractionVie < 0.3f
                ? Color.Lerp(AubeliaPalette.Hp,
                      AubeliaPalette.Hex("E08A7E"),
                      0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f))
                : AubeliaPalette.Hp;
            _vieTexte.text = $"{Mathf.CeilToInt(j.Vie)} / {j.VieMax}";
            Poser(_mana, j.ManaMax > 0 ? j.Mana / j.ManaMax : 0f);
            _manaTexte.text = $"{Mathf.FloorToInt(j.Mana)} / {j.ManaMax}";
            Poser(_endurance, j.EnduranceMax > 0 ? j.Endurance / j.EnduranceMax : 0f);
            _enduranceTexte.text =
                $"{Mathf.FloorToInt(j.Endurance)} / {j.EnduranceMax}";
            Poser(_exp, j.FractionExp);
            _expTexte.text = $"{j.XpDansNiveau} / {j.XpProchainNiveau}";
            ResoudreCombattant();
            string essence = _ext3 != null && _ext3.enabled && _ext3.PrendreBarre
                ? _ext3.EssenceId : j.Essence;
            _essence.text = string.IsNullOrEmpty(essence) ? "—"
                : char.ToUpperInvariant(essence[0]) + essence.Substring(1);

            // Barre affichee = barre lancee (proprietaire actif).
            for (int i = 0; i < 5; i++)
            {
                string slug = SlugBarre(i + 1);
                SortDef def = null;
                if (!string.IsNullOrEmpty(slug))
                {
                    if (_ext3 != null && _ext3.enabled && _ext3.PrendreBarre)
                        def = _ext3.DefinitionSortBarre(slug);
                    if (def == null && _ext2 != null && _ext2.enabled && _ext2.PrendreBarre)
                        def = _ext2.DefinitionSortBarre(slug);
                    if (def == null) def = _coord.Catalogue.Sort(slug);
                }
                string slugIcone = def != null ? def.IdentifiantEffet : slug;
                var icone = IconeSort(slugIcone);
                _icones[i].sprite = icone;
                bool sansMana = def != null && j.Mana < def.coutSP;
                _icones[i].color = icone != null
                    ? (sansMana ? new Color(0.55f, 0.68f, 1f, 0.9f)
                                : Color.white)
                    : new Color(0f, 0f, 0f, 0f);
                // Case vide attenuee (Godot : emplacement verrouille).
                _cellulesSorts[i].color = def != null
                    ? Color.white : new Color(1f, 1f, 1f, 0.45f);
                _nomsSorts[i].text = def != null
                    ? NomSortContenu(def.nom) : "";
                _nomsSorts[i].color = def != null
                    ? AubeliaPalette.CreamDim
                    : new Color(AubeliaPalette.CreamDim.r,
                                AubeliaPalette.CreamDim.g,
                                AubeliaPalette.CreamDim.b, 0.5f);
                _coutsSorts[i].text = def != null && def.coutSP > 0
                    ? def.coutSP.ToString() : "";
                _coutsSorts[i].color = sansMana
                    ? AubeliaPalette.Hex("E8A49C")
                    : AubeliaPalette.Hex("A9C2E0");
                float reste = RechargeRestante(slug);
                float fraction = def != null && def.recharge > 0f
                    ? Mathf.Clamp01(reste / def.recharge) : 0f;
                var rt = _recharges[i].rectTransform;
                rt.anchorMax = new Vector2(1f, fraction);
                rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
                // Dernieres secondes en dixiemes (Godot) : on sent
                // le sort revenir, pas un compteur fige.
                _rechargeTextes[i].text = reste > 0.05f
                    ? (reste < 3f ? reste.ToString("0.0")
                                  : Mathf.CeilToInt(reste).ToString())
                    : "";
            }

            RafraichirCibleEtBuffs();
        }

        void RafraichirCibleEtBuffs()
        {
            ResoudreCombattant();
            var cible = _joueur != null ? _joueur.Cible : null;
            bool montrer = cible != null && cible.Vivant
                           && cible.Definition != null;
            if (_cibleRoot.activeSelf != montrer)
                _cibleRoot.SetActive(montrer);
            if (montrer)
            {
                var def = cible.Definition;
                _cibleNom.text = def.NomAffiche +
                    "  —  Niv. " + def.Niveau;
                float distance = _joueur != null
                    ? Vector3.Distance(_joueur.transform.position,
                                       cible.transform.position)
                    : 0f;
                string element = string.IsNullOrEmpty(def.Element)
                    ? "" : char.ToUpperInvariant(def.Element[0]) +
                           def.Element.Substring(1) + " · ";
                _cibleSous.text = element +
                    distance.ToString("0") + " m";
                if (_cibleDossier != def.DossierSprite)
                {
                    _cibleDossier = def.DossierSprite;
                    var tex = string.IsNullOrEmpty(def.DossierSprite)
                        ? null : Resources.Load<Texture2D>(
                            "AubeliaPerso/" + def.DossierSprite +
                            "/idle_face");
                    _ciblePortrait.sprite = tex == null ? null
                        : SpritePortrait(tex, false);
                    _ciblePortrait.color = tex == null
                        ? new Color(0, 0, 0, 0) : Color.white;
                }
                float fraction = def.PvMax > 0
                    ? (float)cible.Pv / def.PvMax : 0f;
                Poser(_cibleVie, fraction);
                _cibleTexte.text = cible.Pv + " / " + def.PvMax +
                    "  (" + Mathf.RoundToInt(fraction * 100f) + " %)";
            }

            // Buffs self (Garde/Serment) + statuts T2 du joueur.
            int n = 0;
            if (_joueur != null && _joueur.GardeRestante > 0f)
                n = PoserBuff(n, "garde_levee", _joueur.GardeRestante, false);
            if (_joueur != null && _joueur.SermentRestant > 0f)
                n = PoserBuff(n, "serment_du_premier_pas",
                              _joueur.SermentRestant, false);
            if (_ext2 != null)
                foreach (var (statut, reste) in _ext2.Statuts.Actifs())
                    n = PoserBuff(n, IconeStatut(statut), reste, true);
            for (int i = n; i < BuffMax; i++)
                if (_buffCases[i].activeSelf) _buffCases[i].SetActive(false);
        }

        int PoserBuff(int index, string slugIcone, float reste, bool debuff)
        {
            if (index >= BuffMax) return index;
            if (!_buffCases[index].activeSelf)
                _buffCases[index].SetActive(true);
            var icone = IconeSort(slugIcone);
            _buffIcones[index].sprite = icone;
            _buffIcones[index].color = icone != null
                ? (debuff ? new Color(1f, 0.72f, 0.68f) : Color.white)
                : new Color(0f, 0f, 0f, 0f);
            _buffTextes[index].text = Mathf.CeilToInt(reste).ToString();
            _buffTextes[index].color = debuff
                ? AubeliaPalette.Hex("E8A49C") : AubeliaPalette.Cream;
            return index + 1;
        }

        // Icone existante la plus proche par statut (aucun art nouveau).
        static string IconeStatut(StatutT2 statut) => statut switch
        {
            StatutT2.Ralentissement => "mur_de_brume",
            StatutT2.Enracinement => "piege_de_ronce",
            StatutT2.Sommeil => "cercle_de_repos",
            StatutT2.Aveuglement => "mur_de_brume",
            StatutT2.Marque => "marque_de_proie",
            StatutT2.Brulure => "danse_des_braises",
            _ => "garde_levee",
        };
    }
}
