// Livre de quêtes T2 complet — structure WoW (liste par zones/chapitres
// à gauche, détail parchemin à droite, récompenses en icônes, suivi /
// abandon) aux couleurs Aubelia noir/or, contours allégés, contraste doux
// (règle Dave : jamais noir dur sur blanc dur ; parchemin crème doux,
// texte brun chaud). Icônes = images existantes (AubeliaItems), aucun
// design par code. Remplace le journal T1 (1-10) : l'arc T1 y figure en
// résumé, les quêtes T2 en détail. Touche L.
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T2Quetes;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Aubelia.UI.T2
{
    public class LivreQuetesT2 : MonoBehaviour
    {
        CoordinateurT2 _coord;
        GameObject _root;
        RectTransform _liste;
        Text _detail, _titreDetail;
        Transform _recompenses;
        string _selectionId = "";
        Text _compteur;
        Button _boutonSuivre, _boutonAbandon, _boutonPartager;
        string _abandonArmeId = "";
        float _partageJusqua;
        string _filtre = "Toutes";
        readonly List<GameObject> _lignes = new List<GameObject>();
        readonly List<Button> _boutonsFiltres = new List<Button>();
        readonly List<string> _nomsFiltres = new List<string>();
        static readonly Color Parchemin = AubeliaPalette.Hex("E8DCC0");
        static readonly Color TexteParchemin = AubeliaPalette.Hex("4A3A2A");
        static readonly Color TexteParcheminDim = AubeliaPalette.Hex("6B5844");

        public bool EstOuvert => _root != null && _root.activeSelf;

        public void Brancher(CoordinateurT2 coord)
        {
            _coord = coord;
            if (_root == null) Construire();
            _coord.EtatChange += () => { if (EstOuvert) Rafraichir(); };
            Rafraichir();
        }
        public void Ouvrir() { _root.SetActive(true); Rafraichir(); }
        public void Fermer() { if (_root != null) _root.SetActive(false); }

        // Remplacee/desactivee par une autre tranche : jamais
        // affichee figee (audit interface 2026-12-16).
        void OnDisable() { if (_root != null) _root.SetActive(false); }
        public void Basculer() { if (EstOuvert) Fermer(); else Ouvrir(); }

        void Update()
        {
            if (_root == null) return;
            if (AccessibiliteT5.Appuyee("journal")) Basculer();
            if (EstOuvert && UiFactory.EscapeFerme()) Fermer();
        }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaLivreT2Canvas", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 42;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Hauteur responsive : ancree haut/bas avec marges,
            // jamais 960 px fixes qui depassent le canvas en
            // format large (capture Dave/QA 1623x655 : titre et
            // boutons coupes). Largeur WoW conservee.
            var win = UiFactory.FramedPanel(canvasGo.transform, "LivreQuetesT2",
                AubeliaPalette.PanelDeep, new Vector2(0.5f, 0f),
                new Vector2(0.5f, 1f), new Vector2(-620, 16),
                new Vector2(620, -16), AubeliaPalette.Gold);
            _root = win.gameObject;
            win.gameObject.AddComponent<FenetreResponsiveT2>()
                .LargeurMax = 1240f;
            // Kit peint Godot (audit A) : fond de fenetre obsidienne/or
            // en 9-slice, repli aplat si asset absent.
            UiFactory.HabillerPeint(win, "panel_background",
                new Vector4(48, 48, 48, 48)); // etait 90 : contenu sur le cadre
            UiFactory.BarreTitreFenetre(win.transform);
            var titreLivre = UiFactory.Label(win.transform, "Livre de quêtes — Aubelia",
                27, AubeliaPalette.GoldBright, new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(56, -62), new Vector2(-80, -18),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.CentrerTitreFenetre(titreLivre, 80f, 18);
            var fermer = UiFactory.Button(win.transform, "X", 18,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-92, -60),
                new Vector2(-56, -24));
            fermer.onClick.AddListener(Fermer);

            // Filtres famille.
            string[] filtres = { "Toutes", "Histoire", "Habitants",
                                 "Répétables", "Terminées" };
            for (int i = 0; i < filtres.Length; i++)
            {
                string f = filtres[i];
                var b = UiFactory.Button(win.transform, f, 15,
                    new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(36 + i * 118, -116),
                    new Vector2(148 + i * 118, -80));
                b.onClick.AddListener(() => { _filtre = f; Rafraichir(); });
                _boutonsFiltres.Add(b); _nomsFiltres.Add(f);
            }

            // Compteur WoW (suivies/terminees), absent avant.
            _compteur = UiFactory.Label(win.transform, "", 15,
                AubeliaPalette.CreamDim, new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-460, -116), new Vector2(-36, -80),
                TextAnchor.MiddleRight, FontStyle.Bold);
            var fondListe = UiFactory.FramedPanel(win.transform, "Liste",
                AubeliaPalette.Panel, new Vector2(0, 0), new Vector2(0, 1),
                new Vector2(36, 36), new Vector2(472, -126));
            var scrollGo = UiFactory.Rect(fondListe.transform, "Scroll",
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
            UiFactory.BarreDefilement(scroll, fondListe.transform);

            // Detail parchemin : texture peinte Godot portee
            // (parchemin_quetes 1024, audit A — avant aplat E8DCC0),
            // bords uses en 9-slice pour ne pas etirer le centre lu.
            var fondDetail = UiFactory.FramedPanel(win.transform, "Parchemin",
                Parchemin, new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(488, 84), new Vector2(-36, -126),
                AubeliaPalette.Border);
            UiFactory.HabillerPeint(fondDetail, "parchemin_quetes",
                new Vector4(48, 48, 48, 48), Color.white); // etait 110
            _titreDetail = UiFactory.Label(fondDetail.transform, "", 24,
                TexteParchemin, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(36, -64), new Vector2(-36, -14),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            _detail = UiFactory.Label(fondDetail.transform, "", 17,
                TexteParchemin, Vector2.zero, Vector2.one,
                new Vector2(36, 96), new Vector2(-36, -70),
                TextAnchor.UpperLeft);
            _detail.supportRichText = true;
            // Detail long : tronque proprement au lieu de deborder
            // sur recompenses/boutons (audit P1-5 ; vrai ScrollRect
            // detail = lot suivant, nomme dans le rapport).
            _detail.verticalOverflow = VerticalWrapMode.Truncate;
            _recompenses = UiFactory.Rect(fondDetail.transform, "Recompenses",
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(36, 12), new Vector2(-36, 90));

            // Partage honnete en solo : copie le resume (pas de faux
            // multijoueur). Suivi/abandon : etats reels + confirmation.
            _boutonPartager = UiFactory.Button(win.transform, "Partager",
                15, new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-590, 28), new Vector2(-440, 70));
            _boutonPartager.onClick.AddListener(PartagerSelection);
            _boutonSuivre = UiFactory.Button(win.transform, "Suivre",
                16, new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-428, 28), new Vector2(-228, 70));
            _boutonSuivre.onClick.AddListener(BasculerSuiviSelection);
            _boutonAbandon = UiFactory.Button(win.transform, "Abandonner", 16,
                new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-216, 28), new Vector2(-36, 70));
            _boutonAbandon.onClick.AddListener(AbandonnerSelection);
            _root.SetActive(false);
        }

        bool Visible(QueteT2 q)
        {
            var etat = _coord.Chaine.Etat(q);
            return _filtre switch
            {
                "Histoire" => q.Famille == FamilleQueteT2.Histoire
                              || q.Famille == FamilleQueteT2.Deblocage,
                "Habitants" => q.Famille == FamilleQueteT2.Habitants,
                "Répétables" => q.Famille == FamilleQueteT2.Repetables,
                "Terminées" => etat == EtatQueteT2.Terminee,
                _ => true,
            };
        }

        string EtatTexte(QueteT2 q, out Color couleur)
        {
            switch (_coord.Chaine.Etat(q))
            {
                case EtatQueteT2.Terminee:
                    couleur = AubeliaPalette.Done; return "terminée";
                case EtatQueteT2.EnCours:
                    couleur = AubeliaPalette.GoldBright;
                    return _coord.Chaine.PreteARendre(q)
                        ? "prête à rendre" : "en cours";
                case EtatQueteT2.Disponible:
                    couleur = AubeliaPalette.Gold; return "à prendre";
                default:
                    couleur = AubeliaPalette.CreamDim;
                    return _coord.Joueur.Niveau < q.NiveauRequis
                        ? "niveau " + q.NiveauRequis : "verrouillée";
            }
        }

        public void Rafraichir()
        {
            if (_coord == null || _root == null) return;
            for (int i = 0; i < _boutonsFiltres.Count; i++)
            {
                bool actif = _nomsFiltres[i] == _filtre;
                _boutonsFiltres[i].GetComponent<Image>().color = actif
                    ? AubeliaPalette.Hex("5A4832") : AubeliaPalette.PanelLight;
                _boutonsFiltres[i].GetComponentInChildren<Text>().color =
                    actif ? AubeliaPalette.GoldBright : AubeliaPalette.Cream;
            }
            foreach (var l in _lignes) Destroy(l);
            _lignes.Clear();
            if (string.IsNullOrEmpty(_selectionId)
                && _coord.Chaine.HistoireCourante != null)
                _selectionId = _coord.Chaine.HistoireCourante.Id;

            float y = -6f;
            string chapitre = "";
            // Résumé arc T1 (le détail 1-10 reste au journal T1).
            y = LigneChapitre("Ville et Abords — La première minute volée (1-10)", y);
            var t1 = _coord.T1.Chaine;
            y = LigneSimple(t1.Terminee
                ? "Arc terminé : classe, éléments et évolution débloqués."
                : $"En cours : {(t1.Courante != null ? t1.Courante.titre : "—")}", y);

            foreach (var q in _coord.Chaine.Toutes)
            {
                if (!Visible(q)) continue;
                if (q.Chapitre != chapitre)
                { chapitre = q.Chapitre; y = LigneChapitre(chapitre, y); }
                string etat = EtatTexte(q, out var couleur);
                bool suivie = _coord.Chaine.Suivies.Contains(q.Id);
                string texteLigne =
                    $"{(suivie ? "◆ " : "")}Niv. {q.NiveauRequis} — {q.Titre}\n" +
                    $"{q.LieuDepart} → {q.LieuFin} · {etat}";
                float hLigne = UiFactory.HauteurLigne(
                    texteLigne, 50, 20f, 56f);
                var fond = UiFactory.FramedPanel(_liste, "Quete_" + q.Id,
                    q.Id == _selectionId ? AubeliaPalette.Hex("5A4832")
                                          : AubeliaPalette.Slot,
                    new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(4, y - hLigne), new Vector2(-4, y),
                    suivie ? AubeliaPalette.Gold : AubeliaPalette.Border);
                _lignes.Add(fond.gameObject);
                UiFactory.Label(fond.transform, texteLigne,
                    15, couleur, Vector2.zero, Vector2.one,
                    new Vector2(18, 3), new Vector2(-18, -3),
                    TextAnchor.MiddleLeft);
                var btn = fond.gameObject.AddComponent<Button>();
                UiFactory.EtatsBouton(btn);
                string capture = q.Id;
                btn.onClick.AddListener(
                    () => Selectionner(capture));
                y -= hLigne + 6f;
            }
            _liste.offsetMin = new Vector2(0, y - 8);
            _liste.offsetMax = Vector2.zero;
            MajCompteurEtBoutons();
            AfficherDetail();
        }

        float LigneChapitre(string texte, float y)
        {
            float hChap = UiFactory.HauteurLigne(texte, 46, 21f, 32f);
            var fond = UiFactory.Panel(_liste, "Chapitre",
                AubeliaPalette.PanelDeep, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(4, y - hChap), new Vector2(-4, y));
            _lignes.Add(fond.gameObject);
            UiFactory.Label(fond.transform, texte, 16,
                AubeliaPalette.GoldBright, Vector2.zero, Vector2.one,
                new Vector2(18, 2), new Vector2(-18, -2),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            return y - hChap - 6f;
        }

        float LigneSimple(string texte, float y)
        {
            float hRes = UiFactory.HauteurLigne(texte, 50, 20f, 40f);
            var fond = UiFactory.Panel(_liste, "Resume",
                AubeliaPalette.Slot, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(4, y - hRes), new Vector2(-4, y));
            _lignes.Add(fond.gameObject);
            UiFactory.Label(fond.transform, texte, 15,
                AubeliaPalette.CreamDim, Vector2.zero, Vector2.one,
                new Vector2(18, 3), new Vector2(-18, -3),
                TextAnchor.MiddleLeft);
            return y - hRes - 6f;
        }

        // Compteur + etats reels des boutons (audit livre P1-4/P2-1 :
        // ni compteur ni partage, abandon en un clic sans retour,
        // suivi plein muet, boutons toujours actifs).
        void MajCompteurEtBoutons()
        {
            if (_coord == null) return;
            int total = 0, terminees = 0;
            foreach (var q in _coord.Chaine.Toutes)
            {
                total++;
                if (_coord.Chaine.Terminees.Contains(q.Id)) terminees++;
            }
            if (_compteur != null)
                _compteur.text =
                    $"{_coord.Chaine.Suivies.Count}/5 suivies · " +
                    $"{terminees}/{total} terminées";
            var sel = DefinitionsQuetesT2.ParId(_selectionId);
            bool suivie = sel != null
                          && _coord.Chaine.Suivies.Contains(sel.Id);
            bool plein = _coord.Chaine.Suivies.Count >= 5;
            if (_boutonSuivre != null)
            {
                _boutonSuivre.interactable = sel != null && (suivie || !plein);
                _boutonSuivre.GetComponentInChildren<Text>().text =
                    suivie ? "Ne plus suivre"
                    : plein ? "Suivre (5/5 max)" : "Suivre";
            }
            if (_boutonAbandon != null)
            {
                bool possible = sel != null && sel.Abandonnable
                                && _coord.Chaine.Actives.Contains(sel.Id);
                if (!possible) _abandonArmeId = "";
                _boutonAbandon.interactable = possible;
                _boutonAbandon.GetComponentInChildren<Text>().text =
                    possible && _abandonArmeId == sel.Id
                        ? "Confirmer ?" : "Abandonner";
            }
            if (_boutonPartager != null)
            {
                _boutonPartager.interactable = sel != null;
                _boutonPartager.GetComponentInChildren<Text>().text =
                    Time.unscaledTime < _partageJusqua
                        ? "Résumé copié ✓" : "Partager";
            }
        }

        // Sélectionner au livre = suivre (Dave, 2026-12-19) :
        // la quête cliquée entre au tracker (si place) et le
        // guidage la montre en priorité. Le bouton Suivre
        // reste pour retirer du suivi.
        void Selectionner(string id)
        {
            _selectionId = id;
            if (_coord != null && _coord.Chaine != null)
            {
                if (!_coord.Chaine.Suivies.Contains(id))
                    _coord.Chaine.BasculerSuivi(id);
                ReglagesAubelia.DefinirQueteSelectionneeGuidage(id);
                TrackerQuetesAubelia.Rafraichir();
            }
            Rafraichir();
        }

        void BasculerSuiviSelection()
        {
            _abandonArmeId = "";
            _coord.Chaine.BasculerSuivi(_selectionId);
            Rafraichir();
        }

        void AbandonnerSelection()
        {
            // Deux clics : armer, puis confirmer sur la meme quete.
            if (_abandonArmeId != _selectionId)
            {
                _abandonArmeId = _selectionId;
                Rafraichir();
                return;
            }
            _abandonArmeId = "";
            _coord.Chaine.Abandonner(_selectionId);
            Rafraichir();
        }

        void PartagerSelection()
        {
            GUIUtility.systemCopyBuffer =
                _titreDetail.text + "\n" + _detail.text;
            _partageJusqua = Time.unscaledTime + 2.5f;
            MajCompteurEtBoutons();
        }

        void AfficherDetail()
        {
            foreach (Transform enfant in _recompenses) Destroy(enfant.gameObject);
            var q = DefinitionsQuetesT2.ParId(_selectionId);
            if (q == null)
            { _titreDetail.text = ""; _detail.text = "Sélectionne une quête."; return; }
            string etat = EtatTexte(q, out _);
            _titreDetail.text = q.Titre;
            var lignes = new List<string>
            {
                $"<color=#6B5844>{q.Chapitre} · niveau {q.NiveauRequis} · {etat}</color>",
                "",
                $"Donneur : {q.DonneurNom} — {q.LieuDepart}",
                $"Objectifs : {q.LieuFin} — puis retour chez {q.DonneurNom}",
                "",
                "<b>Objectifs</b>",
            };
            for (int i = 0; i < q.Objectifs.Length; i++)
            {
                int fait = _coord.Chaine.ProgressionDe(q, i);
                string coche = fait >= q.Objectifs[i].Quantite ? "[x]" : "[ ]";
                lignes.Add($"  {coche} {q.Objectifs[i].Libelle} " +
                           $"({fait}/{q.Objectifs[i].Quantite})");
            }
            if (_coord.Chaine.PreteARendre(q))
                lignes.Add($"  [ ] Retourner voir {q.DonneurNom}");
            lignes.Add("");
            lignes.Add("<b>Dialogue</b>");
            foreach (var l in q.DialogueIntro) lignes.Add("  " + l);
            foreach (var l in q.DialogueFin) lignes.Add("  " + l);
            if (q.Repetables && _coord.Chaine.Repetitions.TryGetValue(q.Id, out var n))
            { lignes.Add(""); lignes.Add($"Répétée {n} fois."); }
            lignes.Add("");
            lignes.Add(_coord.Chaine.Suivies.Contains(q.Id)
                ? "Suivie dans le HUD."
                : "Non suivie (bouton ci-dessous, 5 suivis max).");
            if (!q.Abandonnable)
                lignes.Add("Quête d'histoire/déblocage : abandon impossible.");
            _detail.text = string.Join("\n", lignes);

            // Recompenses juste sous le texte (reference WoW),
            // pas epinglees au bas d'un parchemin presque vide.
            // Si le detail est long, elles restent au bas et le
            // texte tronque proprement au-dessus.
            Canvas.ForceUpdateCanvases();
            var rtRecompenses = (RectTransform)_recompenses;
            float hauteurDetail = _detail.rectTransform.rect.height;
            float basTexte = 96f + Mathf.Max(0f,
                hauteurDetail - _detail.preferredHeight);
            float hautRecompenses = Mathf.Clamp(basTexte - 14f, 90f, 900f);
            rtRecompenses.offsetMin = new Vector2(36f,
                Mathf.Max(12f, hautRecompenses - 78f));
            rtRecompenses.offsetMax = new Vector2(-36f, hautRecompenses);
            // Récompenses : exp/or en texte, items en icônes existantes.
            var titreRecompenses = UiFactory.Label(_recompenses,
                $"Récompenses : {q.Xp} exp · {q.Or} or" +
                (string.IsNullOrEmpty(q.DeblocageId) ? ""
                    : " · Déblocage : " + _coord.T1.NomDeblocage(q.DeblocageId)),
                16, TexteParchemin, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -30), new Vector2(0, 0),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.ContenirUneLigne(titreRecompenses, 12);
            float x = 0f;
            foreach (var item in q.Items)
            {
                if (x > 600f) break; // contenu dans le parchemin
                var tex = Resources.Load<Texture2D>("AubeliaItems/" + item.ItemId);
                if (tex != null)
                {
                    var img = UiFactory.Panel(_recompenses, "Icone_" + item.ItemId,
                        Color.white, new Vector2(0, 0), new Vector2(0, 0),
                        new Vector2(x, 0), new Vector2(x + 44, 44));
                    img.sprite = Sprite.Create(tex,
                        new Rect(0, 0, tex.width, tex.height),
                        new Vector2(0.5f, 0.5f));
                    img.preserveAspect = true;
                    img.raycastTarget = false;
                    UiFactory.Label(img.transform, "x" + item.Quantite, 14,
                        TexteParchemin, new Vector2(1, 0), new Vector2(1, 0),
                        new Vector2(-30, -4), new Vector2(2, 18),
                        TextAnchor.MiddleRight, FontStyle.Bold);
                    x += 54f;
                }
                else
                {
                    UiFactory.Label(_recompenses,
                        $"{item.ItemId} x{item.Quantite}", 15, TexteParcheminDim,
                        new Vector2(0, 0), new Vector2(0, 0),
                        new Vector2(x, 8), new Vector2(x + 180, 36));
                    x += 186f;
                }
            }
        }
    }
}
