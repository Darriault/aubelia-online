// Fenêtre compétences T2 — arbre par paliers de niveau requis, badges
// (niveau/max, passif/actif/ultime, coût), description + prérequis +
// placement, points gagnés/dépensés/restants, apprendre + respec gratuit
// avant 20. Icônes = images existantes copiées MD5 (AubeliaSortsT2, 75),
// couleurs Aubelia obsidienne/or contraste doux. Touche N.
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay;
using Aubelia.PortComplet.Gameplay.T2Quetes;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Gameplay.T3Combat;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Aubelia.UI.T2
{
    public class FenetreCompetencesT2 : MonoBehaviour
    {
        CoordinateurT2 _coord;
        GameObject _root;
        RectTransform _arbre;
        Text _detail, _points, _message;
        string _onglet = "";       // classe affichée (base/évolution/novice)
        string _selection = "";
        readonly List<GameObject> _cases = new List<GameObject>();
        readonly List<Button> _boutonsOnglets = new List<Button>();
        Button _boutonApprendre;
        Button _boutonRespec;
        static readonly string[] Onglets =
            { "base", "evolution", "sans_classe" };

        public bool EstOuvert => _root != null && _root.activeSelf;

        public void Brancher(CoordinateurT2 coord)
        {
            _coord = coord;
            if (_root == null) Construire();
            _coord.EtatChange += () =>
            {
                SynchroniserCombat();
                if (EstOuvert) Rafraichir();
            };
            SynchroniserCombat();
            Rafraichir();
        }

        void SynchroniserCombat()
        {
            var joueur = _coord != null ? _coord.Joueur : null;
            if (joueur == null) return;
            var niveaux = joueur.NiveauxSorts;
            var t2 = FindFirstObjectByType<ExtensionJoueurT2>();
            if (t2 != null) t2.SynchroniserCompetences(niveaux);
            var t3 = FindFirstObjectByType<ExtensionJoueurT3>();
            if (t3 != null) t3.SynchroniserCompetences(niveaux);
        }
        public void Ouvrir() { _root.SetActive(true); SynchroniserCombat(); Rafraichir(); }
        public void Fermer() { if (_root != null) _root.SetActive(false); }

        // Remplacee/desactivee par une autre tranche : jamais
        // affichee figee (audit interface 2026-12-16).
        void OnDisable() { if (_root != null) _root.SetActive(false); }
        public void Basculer() { if (EstOuvert) Fermer(); else Ouvrir(); }

        void Update()
        {
            if (_root == null) return;
            if (AccessibiliteT5.Appuyee("competences")) Basculer();
            if (EstOuvert && UiFactory.EscapeFerme()) Fermer();
        }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaCompetencesT2Canvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 43;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Hauteur responsive (meme correctif que le livre de
            // quetes) : jamais de fenetre 960 px coupee en format
            // large. Kit peint Godot/Flyff sur la fenetre.
            var win = UiFactory.FramedPanel(canvasGo.transform, "CompetencesT2",
                AubeliaPalette.PanelDeep, new Vector2(0.5f, 0f),
                new Vector2(0.5f, 1f), new Vector2(-620, 16),
                new Vector2(620, -16), AubeliaPalette.Gold);
            _root = win.gameObject;
            win.gameObject.AddComponent<FenetreResponsiveT2>()
                .LargeurMax = 1240f;
            UiFactory.HabillerPeint(win, "panel_background",
                new Vector4(48, 48, 48, 48));
            UiFactory.BarreTitreFenetre(win.transform);
            var titreCompetences = UiFactory.Label(win.transform, "Compétences — arbre de lignée (N)",
                26, AubeliaPalette.GoldBright, new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(56, -62), new Vector2(-80, -18),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.CentrerTitreFenetre(titreCompetences, 80f, 18);
            var fermer = UiFactory.Button(win.transform, "X", 18,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-92, -60),
                new Vector2(-56, -24));
            fermer.onClick.AddListener(Fermer);
            _points = UiFactory.Label(win.transform, "", 17,
                AubeliaPalette.Cream, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(64, -106), new Vector2(-64, -74),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.Contenir(_points, 12);

            // Onglets lignée : base / évolution / novice (aperçu).
            string[] libelles = { "Classe de base", "Évolution", "Novice" };
            for (int i = 0; i < Onglets.Length; i++)
            {
                string capture = Onglets[i];
                var b = UiFactory.Button(win.transform, libelles[i], 15,
                    new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(64 + i * 172, -154),
                    new Vector2(224 + i * 172, -116));
                // Changement d'onglet : selection reinitialisee, sinon
                // le detail/bouton visent un sort de l'autre lignee.
                b.onClick.AddListener(() =>
                { _onglet = capture; _selection = ""; Rafraichir(); });
                _boutonsOnglets.Add(b);
            }

            var fondArbre = UiFactory.FramedPanel(win.transform, "Arbre",
                AubeliaPalette.Panel, new Vector2(0, 0), new Vector2(0, 1),
                new Vector2(64, 70), new Vector2(760, -166));
            _arbre = fondArbre.rectTransform;

            var fondDetail = UiFactory.FramedPanel(win.transform, "Detail",
                AubeliaPalette.Panel, new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(776, 70), new Vector2(-64, -166));
            _detail = UiFactory.Label(fondDetail.transform, "", 17,
                AubeliaPalette.Cream, Vector2.zero, Vector2.one,
                new Vector2(20, 16), new Vector2(-20, -16),
                TextAnchor.UpperLeft);
            _detail.supportRichText = true;
            UiFactory.Contenir(_detail, 13);
            _detail.verticalOverflow = VerticalWrapMode.Truncate;

            var apprendre = UiFactory.Button(win.transform, "Apprendre / améliorer",
                16, new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(64, 16), new Vector2(328, 58));
            _boutonApprendre = apprendre;
            apprendre.onClick.AddListener(ApprendreSelection);
            var respec = UiFactory.Button(win.transform,
                "Respec (gratuit avant 20)", 16,
                new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(340, 16), new Vector2(608, 58));
            _boutonRespec = respec;
            respec.onClick.AddListener(() =>
            {
                _coord.Competences.Respec(_coord.Joueur, out string msg);
                SynchroniserCombat();
                _message.text = msg; Rafraichir();
            });
            _message = UiFactory.Label(win.transform, "", 15,
                AubeliaPalette.GoldBright, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(624, 16), new Vector2(-64, 58),
                TextAnchor.MiddleLeft);
            UiFactory.Contenir(_message, 11);
            _root.SetActive(false);
        }

        string ClasseOnglet()
        {
            var j = _coord.Joueur;
            return _onglet switch
            {
                "base" => j.ClasseId,
                "evolution" => string.IsNullOrEmpty(j.EvolutionId)
                    ? j.ClasseId : j.EvolutionId,
                "sans_classe" => "sans_classe",
                _ => string.IsNullOrEmpty(j.EvolutionId)
                    ? j.ClasseId : j.EvolutionId,
            };
        }

        public void Rafraichir()
        {
            if (_coord == null || _root == null) return;
            foreach (var c in _cases) Destroy(c);
            _cases.Clear();
            var j = _coord.Joueur;
            var comp = _coord.Competences;
            _points.text =
                $"Niveau {j.Niveau} · Points : {comp.PointsRestants(j)} restants " +
                $"({CompetencesT2.PointsGagnes(j)} gagnés, {comp.PointsDepenses} dépensés)" +
                (j.Niveau < 20 ? " · respec gratuit" : " · respec payant à définir");
            if (_boutonRespec != null)
                _boutonRespec.GetComponentInChildren<Text>().text =
                    j.Niveau < 20 ? "Respec (gratuit avant 20)" : "Respec";

            for (int i = 0; i < _boutonsOnglets.Count && i < Onglets.Length; i++)
            {
                bool actif = Onglets[i] == _onglet
                    || (_onglet == "" && Onglets[i] == "evolution");
                _boutonsOnglets[i].GetComponent<Image>().color = actif
                    ? AubeliaPalette.Hex("5A4832") : AubeliaPalette.PanelLight;
                _boutonsOnglets[i].GetComponentInChildren<Text>().color =
                    actif ? AubeliaPalette.GoldBright : AubeliaPalette.Cream;
            }
            // Onglets nommes par la VRAIE classe (reference Flyff :
            // portraits d'etapes ; a defaut d'asset portrait, le nom
            // reel — "Garde-Brume" plutot que "Evolution").
            string[] classesOnglets =
            {
                j.ClasseId,
                string.IsNullOrEmpty(j.EvolutionId) ? j.ClasseId : j.EvolutionId,
                "sans_classe",
            };
            string[] replis = { "Classe de base", "Évolution", "Novice" };
            for (int i = 0; i < _boutonsOnglets.Count && i < 3; i++)
            {
                string nom = _coord.T1.Catalogue.Classe(classesOnglets[i])?.nom;
                // Pas trois onglets identiques avant le choix de
                // classe : repli etape (Novice / Classe de base /
                // Evolution) quand la classe reelle se repete.
                bool doublon = i > 0 && classesOnglets[i] == classesOnglets[0];
                _boutonsOnglets[i].GetComponentInChildren<Text>().text =
                    doublon || string.IsNullOrEmpty(nom) ? replis[i] : nom;
            }
            string classeId = ClasseOnglet();
            var sorts = new List<SortDef>(_coord.T1.Catalogue.SortsDeClasse(classeId));
            sorts.Sort((a, b) => a.niveauRequis != b.niveauRequis
                ? a.niveauRequis.CompareTo(b.niveauRequis)
                : a.index.CompareTo(b.index));
            // Selection toujours dans la lignee affichee (avant :
            // detail novice fige sur l'arbre Garde-Brume en QA).
            if (sorts.Count > 0 && !sorts.Exists(s => s.slug == _selection))
                _selection = sorts[0].slug;

            // Arbre : colonnes = paliers de niveau requis, cases icône+badges.
            var paliers = new List<int>();
            foreach (var s in sorts)
                if (!paliers.Contains(s.niveauRequis)) paliers.Add(s.niveauRequis);
            // Centres des cases d'abord, pour dessiner les liens de
            // prerequis SOUS les cases (reference Flyff : arbre a
            // fleches ; avant, les prerequis n'existaient qu'en texte
            // dans le detail). Filets d'interface, aucun art par code.
            var centres = new Dictionary<string, Vector2>();
            {
                var compte = new Dictionary<int, int>();
                foreach (var s in sorts)
                {
                    int col = paliers.IndexOf(s.niveauRequis);
                    int ligne = compte.TryGetValue(s.niveauRequis, out var n)
                        ? n : 0;
                    compte[s.niveauRequis] = ligne + 1;
                    float cx = 18 + col * 148f + 66f;
                    float cy = -18 - ligne * 148f - 26f - 59f;
                    centres[s.slug] = new Vector2(cx, cy);
                }
            }
            foreach (var s in sorts)
            {
                if (s.prerequis == null) continue;
                foreach (var pre in s.prerequis)
                {
                    if (!centres.TryGetValue(pre.slug, out var de)
                        || !centres.TryGetValue(s.slug, out var vers))
                        continue;
                    bool rempli = comp.NiveauDe(pre.slug) >= pre.niveau;
                    bool appris = comp.NiveauDe(s.slug) > 0;
                    Color couleur = appris && rempli
                        ? AubeliaPalette.Done
                        : rempli ? AubeliaPalette.Gold
                                 : new Color(AubeliaPalette.Border.r,
                                             AubeliaPalette.Border.g,
                                             AubeliaPalette.Border.b, 0.85f);
                    float x1 = de.x + 66f, x2 = vers.x - 66f;
                    float midX = (x1 + x2) / 2f;
                    SegmentLien(x1, de.y, midX, de.y, couleur);
                    SegmentLien(midX, de.y, midX, vers.y, couleur);
                    SegmentLien(midX, vers.y, x2, vers.y, couleur);
                    var fleche = UiFactory.Label(_arbre, "▸", 16, couleur,
                        new Vector2(0, 1), new Vector2(0, 1),
                        new Vector2(x2 - 14, vers.y - 11),
                        new Vector2(x2 + 2, vers.y + 11),
                        TextAnchor.MiddleCenter, FontStyle.Bold);
                    fleche.raycastTarget = false;
                    _cases.Add(fleche.gameObject);
                }
            }
            var parPalier = new Dictionary<int, int>();
            foreach (var s in sorts)
            {
                int col = paliers.IndexOf(s.niveauRequis);
                int ligne = parPalier.TryGetValue(s.niveauRequis, out var n) ? n : 0;
                parPalier[s.niveauRequis] = ligne + 1;
                float x = 18 + col * 148f;
                float y = -18 - ligne * 148f;
                if (ligne == 0)
                {
                    var titre = UiFactory.Label(_arbre, "Niv. " + s.niveauRequis,
                        14, AubeliaPalette.CreamDim, new Vector2(0, 1),
                        new Vector2(0, 1), new Vector2(x, y - 4),
                        new Vector2(x + 132, y + 20), TextAnchor.MiddleCenter,
                        FontStyle.Bold);
                    _cases.Add(titre.gameObject);
                }
                y -= 26f;
                int niveau = comp.NiveauDe(s.slug);
                bool appris = niveau > 0;
                bool max = niveau >= s.niveauMax;
                bool selectionne = s.slug == _selection;
                var fond = UiFactory.FramedPanel(_arbre, "Sort_" + s.slug,
                    selectionne ? AubeliaPalette.Hex("5A4832")
                                : AubeliaPalette.Slot,
                    new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(x, y - 118), new Vector2(x + 132, y),
                    selectionne ? AubeliaPalette.GoldBright
                        : max ? AubeliaPalette.Done
                        : appris ? AubeliaPalette.Gold : AubeliaPalette.Border);
                _cases.Add(fond.gameObject);
                var tex = Resources.Load<Texture2D>("AubeliaSortsT2/" + s.slug);
                if (tex != null)
                {
                    var img = UiFactory.Panel(fond.transform, "Icone",
                        appris ? Color.white : new Color(0.55f, 0.52f, 0.5f, 1f),
                        new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                        new Vector2(-26, -64), new Vector2(26, -12));
                    img.sprite = Sprite.Create(tex,
                        new Rect(0, 0, tex.width, tex.height),
                        new Vector2(0.5f, 0.5f));
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                }
                var nomSort = UiFactory.Label(fond.transform,
                    $"{s.nom}\n{(s.EstPassif ? "Passif" : s.type == "ultime" ? "Ultime" : "Actif")}" +
                    $" · {niveau}/{s.niveauMax}",
                    13, appris ? AubeliaPalette.Cream : AubeliaPalette.CreamDim,
                    new Vector2(0, 0), new Vector2(1, 0),
                    new Vector2(14, 8), new Vector2(-14, 50),
                    TextAnchor.MiddleCenter);
                nomSort.gameObject.name = "NomSort";
                UiFactory.Contenir(nomSort, 9);
                // Badge cout en points (reference Flyff), coin bas-droit.
                UiFactory.Label(fond.transform, s.coutPoints + " pt", 13,
                    comp.PointsRestants(j) >= s.coutPoints && !max
                        ? AubeliaPalette.GoldBright : AubeliaPalette.CreamDim,
                    new Vector2(1, 0), new Vector2(1, 0),
                    new Vector2(-64, 8), new Vector2(-14, 26),
                    TextAnchor.MiddleRight, FontStyle.Bold);
                var btn = fond.gameObject.AddComponent<Button>();
                UiFactory.EtatsBouton(btn);
                string capture = s.slug;
                btn.onClick.AddListener(
                    () => { _selection = capture; Rafraichir(); });
            }
            AfficherDetail();
        }

        void SegmentLien(float x1, float y1, float x2, float y2,
                         Color couleur)
        {
            float minX = Mathf.Min(x1, x2), maxX = Mathf.Max(x1, x2);
            float minY = Mathf.Min(y1, y2), maxY = Mathf.Max(y1, y2);
            if (maxX - minX < 3f) { minX -= 1.5f; maxX += 1.5f; }
            if (maxY - minY < 3f) { minY -= 1.5f; maxY += 1.5f; }
            var seg = UiFactory.Panel(_arbre, "LienPrerequis", couleur,
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(minX, minY), new Vector2(maxX, maxY));
            seg.raycastTarget = false;
            _cases.Add(seg.gameObject);
        }

        void AfficherDetail()
        {
            var s = _coord.T1.Catalogue.Sort(_selection);
            if (s == null) { _detail.text = "Sélectionne une compétence."; return; }
            var j = _coord.Joueur;
            var comp = _coord.Competences;
            int niveau = comp.NiveauDe(s.slug);
            bool peut = comp.PeutApprendre(j, s.slug, out string raison);
            var lignes = new List<string>
            {
                $"<color=#E3C078><b>{s.nom}</b></color>",
                $"<color=#CBBFA6>{(s.EstPassif ? "Passif" : s.type == "ultime" ? "Ultime" : "Actif")}" +
                $" · niveau {niveau}/{s.niveauMax} · requis niveau {s.niveauRequis}" +
                $" · coût {s.coutPoints} pt/niveau" +
                (string.IsNullOrEmpty(s.element)
                    ? "" : $" · élément {s.element}") + "</color>",
                "",
                s.description,
                "",
            };
            if (!string.IsNullOrEmpty(s.parNiveau))
            {
                lignes.Add("<b>Par niveau :</b> " + s.parNiveau);
                lignes.Add("");
            }
            if (!s.EstPassif)
            {
                lignes.Add($"Mana {s.coutSP} · recharge {s.recharge:0.#} s" +
                           (s.incantation > 0 ? $" · incantation {s.incantation:0.#} s" : ""));
                lignes.Add("Placement : " + s.placement +
                           (s.impactCentreTorse ? " (impact centré torse)" : "") +
                           (s.ZoneAuSol ? " (ellipse au sol, bottes visibles)" : ""));
                lignes.Add("");
            }
            if (s.prerequis != null && s.prerequis.Length > 0)
            {
                lignes.Add("<b>Prérequis</b>");
                foreach (var pre in s.prerequis)
                {
                    var ps = _coord.T1.Catalogue.Sort(pre.slug);
                    int pn = comp.NiveauDe(pre.slug);
                    lignes.Add($"  {(pn >= pre.niveau ? "[x]" : "[ ]")} " +
                               $"{(ps != null ? ps.nom : pre.slug)} niveau {pre.niveau} ({pn})");
                }
                lignes.Add("");
            }
            lignes.Add(peut
                ? "<color=#9DBE7A>Prêt à apprendre.</color>"
                : $"<color=#CBBFA6>{raison}</color>");
            _detail.text = string.Join("\n", lignes);
            if (_boutonApprendre != null)
                _boutonApprendre.interactable = peut;
        }

        void ApprendreSelection()
        {
            if (string.IsNullOrEmpty(_selection)) return;
            _coord.Competences.Apprendre(_coord.Joueur, _selection,
                                         out string msg);
            SynchroniserCombat();
            _message.text = msg;
            Rafraichir();
        }
    }
}
