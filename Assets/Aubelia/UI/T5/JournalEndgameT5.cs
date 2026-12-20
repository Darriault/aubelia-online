// Journal endgame T5 (livre de quêtes) — structure WoW (liste par
// chapitres à gauche, détail parchemin à droite, récompenses en
// icônes, suivi/abandon) aux couleurs Aubelia noir/or, contraste doux
// (palette accessibilité : Doux validé par défaut). Remplace le
// journal Acte II T4 : résumé Acte I+II, éveil (7) et contrats
// d'endgame (18, Standard/Éprouvé) en détail. Touche journal
// rebindable (défaut L). Icônes = images existantes (AubeliaItems),
// repli texte matériaux, aucun design par code.
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T4Quetes;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Aubelia.UI.T5
{
    public class JournalEndgameT5 : MonoBehaviour
    {
        CoordinateurT5 _coord;
        GameObject _root;
        RectTransform _liste;
        Text _detail, _titreDetail, _message;
        Transform _recompenses;
        string _selectionId = "";
        Text _compteur;
        Button _boutonSuivre, _boutonAbandon, _boutonPartager;
        string _abandonArmeId = "";
        float _partageJusqua;
        Button _boutonDemarrer, _boutonPalStd, _boutonPalEpr;
        string _filtre = "Toutes";
        PalierContratT5 _palierChoisi = PalierContratT5.Standard;
        readonly List<GameObject> _lignes = new List<GameObject>();
        readonly List<Button> _boutonsFiltres = new List<Button>();
        readonly List<string> _nomsFiltres = new List<string>();
        static readonly Color Parchemin = AubeliaPalette.Hex("E8DCC0");
        static readonly Color TexteParchemin = AubeliaPalette.Hex("4A3A2A");
        static readonly Color TexteParcheminDim = AubeliaPalette.Hex("6B5844");

        public bool EstOuvert => _root != null && _root.activeSelf;

        bool _branche;
        public void Brancher(CoordinateurT5 coord)
        {
            _coord = coord;
            if (_root == null) Construire();
            if (!_branche) // pas d'abonnements empiles (D-15)
            {
                _branche = true;
                _coord.EtatChange += () => { if (EstOuvert) Rafraichir(); };
                AccessibiliteT5.ReglagesChanges += () =>
                { if (EstOuvert) Rafraichir(); };
            }
            Rafraichir();
        }
        public void Ouvrir()
        {
            if (_root == null) Construire();
            _root.SetActive(true); Rafraichir();
        }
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
            var canvasGo = new GameObject("AubeliaJournalT5Canvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 44;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var pal = AccessibiliteT5.Palette;
            var win = UiFactory.FramedPanel(canvasGo.transform,
                "JournalEndgameT5", pal.FondProfond,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-620, -480), new Vector2(620, 480), pal.Or);
            UiFactory.ContenirFenetre(win.gameObject, 1240f, 960f);
            _root = win.gameObject;
            UiFactory.BarreTitreFenetre(win.transform);
            UiFactory.CentrerTitreFenetre(UiFactory.Label(win.transform,
                "Journal — Éveil et contrats d'endgame (niveau 50)",
                27, AubeliaPalette.GoldBright, new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(56, -62), new Vector2(-80, -18),
                TextAnchor.MiddleLeft, FontStyle.Bold), 80f, 16);
            var fermer = UiFactory.Button(win.transform, "X", 18,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-92, -60),
                new Vector2(-56, -24));
            fermer.onClick.AddListener(Fermer);

            string[] filtres = { "Toutes", "Éveil", "Contrats", "Terminées" };
            for (int i = 0; i < filtres.Length; i++)
            {
                string f = filtres[i];
                var b = UiFactory.Button(win.transform, f, 15,
                    new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(36 + i * 118, -102),
                    new Vector2(148 + i * 118, -66));
                b.onClick.AddListener(() => { _filtre = f; Rafraichir(); });
                _boutonsFiltres.Add(b); _nomsFiltres.Add(f);
            }
            // Palier des contrats : Standard / Éprouvé (éveil complet).
            _boutonPalStd = UiFactory.Button(win.transform, "Standard", 15,
                new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-288, -102), new Vector2(-166, -66));
            _boutonPalStd.onClick.AddListener(() =>
            { _palierChoisi = PalierContratT5.Standard; Rafraichir(); });
            _boutonPalEpr = UiFactory.Button(win.transform, "Éprouvé", 15,
                new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-158, -102), new Vector2(-36, -66));
            _boutonPalEpr.onClick.AddListener(() =>
            { _palierChoisi = PalierContratT5.Eprouve; Rafraichir(); });

            // Compteur WoW (suivies/terminees), absent avant.
            _compteur = UiFactory.Label(win.transform, "", 15,
                AubeliaPalette.CreamDim, new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(636, -102), new Vector2(940, -66),
                TextAnchor.MiddleRight, FontStyle.Bold);
            var fondListe = UiFactory.FramedPanel(win.transform, "Liste",
                pal.Fond, new Vector2(0, 0), new Vector2(0, 1),
                new Vector2(36, 36), new Vector2(472, -112));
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

            var fondDetail = UiFactory.FramedPanel(win.transform, "Parchemin",
                Parchemin, new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(488, 124), new Vector2(-36, -112),
                AubeliaPalette.Border);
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

            _message = UiFactory.Label(win.transform, "", 15,
                AubeliaPalette.CreamDim, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(488, 80), new Vector2(-270, 116),
                TextAnchor.MiddleLeft);
            _boutonDemarrer = UiFactory.Button(win.transform, "Prendre le contrat",
                16, new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-694, 28), new Vector2(-474, 70));
            _boutonDemarrer.onClick.AddListener(() =>
            {
                _message.text = _coord.DemarrerContrat(_selectionId,
                                                       _palierChoisi);
                Rafraichir();
            });
            _boutonSuivre = UiFactory.Button(win.transform, "Suivre",
                16, new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-462, 28), new Vector2(-254, 70));
            _boutonSuivre.onClick.AddListener(BasculerSuiviSelection);
            _boutonAbandon = UiFactory.Button(win.transform, "Abandonner", 16,
                new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-242, 28), new Vector2(-36, 70));
            _boutonAbandon.onClick.AddListener(AbandonnerSelection);
            // Partage (copie du resume) sur la rangee message.
            _boutonPartager = UiFactory.Button(win.transform, "Partager",
                15, new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-242, 76), new Vector2(-36, 118));
            _boutonPartager.onClick.AddListener(PartagerSelection);
            _root.SetActive(false);
        }

        bool Visible(QueteT5 q)
        {
            var etat = _coord.Chaine.Etat(q);
            return _filtre switch
            {
                "Éveil" => q.Famille == FamilleQueteT5.Eveil,
                "Contrats" => q.Famille == FamilleQueteT5.Contrats,
                "Terminées" => etat == EtatQueteT5.Terminee,
                _ => true,
            };
        }

        string EtatTexte(QueteT5 q, out Color couleur)
        {
            switch (_coord.Chaine.Etat(q))
            {
                case EtatQueteT5.Terminee:
                    couleur = AubeliaPalette.Done; return "terminée";
                case EtatQueteT5.EnCours:
                    couleur = AubeliaPalette.GoldBright;
                    if (_coord.Chaine.PreteARendre(q))
                        return "prête à rendre";
                    return _coord.Chaine.PalierDe(q.Id)
                        == PalierContratT5.Eprouve ? "en cours (Éprouvé)"
                                                   : "en cours";
                case EtatQueteT5.Disponible:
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
                && _coord.Chaine.EveilCourant != null)
                _selectionId = _coord.Chaine.EveilCourant.Id;

            float y = -6f;
            string chapitre = "";
            y = LigneChapitre("Actes I et II — résumé (1-50)", y);
            var manquants = _coord.DeblocagesManquants();
            y = LigneSimple(manquants.Count == 0
                ? $"Endgame ouvert · éveil {_coord.Chaine.EveilsTermines}/7 · " +
                  $"contrats terminés {_coord.ContratsTermines} " +
                  $"(Éprouvé {_coord.ContratsEprouveTermines}) · " +
                  $"palier choisi : {_palierChoisi}"
                : "Endgame verrouillé, il manque : "
                  + string.Join(", ", manquants), y);

            foreach (var q in _coord.Chaine.Toutes)
            {
                if (!Visible(q)) continue;
                if (q.Chapitre != chapitre)
                { chapitre = q.Chapitre; y = LigneChapitre(chapitre, y); }
                string etat = EtatTexte(q, out var couleur);
                bool suivie = _coord.Chaine.Suivies.Contains(q.Id);
                string texteLigne =
                    $"{(suivie ? "◆ " : "")}{q.Titre}\n" +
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
            // Hauteur selon le wrap (meme patron que les journaux
            // T2/T3/T4) : le resume des deblocages manquants
            // depassait la ligne fixe de 52 (QA 1920x1080).
            float hRes = UiFactory.HauteurLigne(texte, 46, 20f, 46f);
            var fond = UiFactory.Panel(_liste, "Resume",
                AubeliaPalette.Slot, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(4, y - hRes), new Vector2(-4, y));
            _lignes.Add(fond.gameObject);
            UiFactory.Contenir(UiFactory.Label(fond.transform, texte, 15,
                AubeliaPalette.CreamDim, Vector2.zero, Vector2.one,
                new Vector2(18, 3), new Vector2(-18, -3),
                TextAnchor.MiddleLeft), 12);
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
            var sel = DefinitionsEndgameT5.ParId(_selectionId);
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
            if (_boutonDemarrer != null)
                _boutonDemarrer.interactable = sel != null;
            foreach (var (bouton, palier) in new[]
                     { (_boutonPalStd, PalierContratT5.Standard),
                       (_boutonPalEpr, PalierContratT5.Eprouve) })
            {
                if (bouton == null) continue;
                bool actif = _palierChoisi == palier;
                bouton.GetComponent<Image>().color = actif
                    ? AubeliaPalette.Hex("5A4832") : AubeliaPalette.PanelLight;
                bouton.GetComponentInChildren<Text>().color = actif
                    ? AubeliaPalette.GoldBright : AubeliaPalette.Cream;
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
            var q = DefinitionsEndgameT5.ParId(_selectionId);
            if (q == null)
            { _titreDetail.text = ""; _detail.text = "Sélectionne une quête."; return; }
            string etat = EtatTexte(q, out _);
            _titreDetail.text = q.Titre;
            var lignes = new List<string>
            {
                $"<color=#6B5844>{q.Chapitre} · niveau {q.NiveauRequis} · {DefinitionsQuetesT4.NomZone(q.ZoneId)} · {etat}</color>",
                "",
                $"Donneur : {q.DonneurNom} — {q.LieuDepart}",
                $"Objectifs : {q.LieuFin} — puis retour chez {q.DonneurNom}",
                "",
                "<b>Objectifs</b>",
            };
            for (int i = 0; i < q.Objectifs.Length; i++)
            {
                int fait = _coord.Chaine.ProgressionDe(q, i);
                int cible = _coord.Chaine.Actives.Contains(q.Id)
                    ? _coord.Chaine.QuantiteCible(q, i)
                    : DefinitionsEndgameT5.QuantiteEffective(
                        q.Objectifs[i], _palierChoisi);
                string coche = fait >= cible ? "[x]" : "[ ]";
                lignes.Add($"  {coche} {q.Objectifs[i].Libelle} " +
                           $"({fait}/{cible})");
            }
            if (_coord.Chaine.PreteARendre(q))
                lignes.Add($"  [ ] Retourner voir {q.DonneurNom}");
            lignes.Add("");
            lignes.Add("<b>Dialogue</b>");
            foreach (var l in q.DialogueIntro) lignes.Add("  " + l);
            foreach (var l in q.DialogueFin) lignes.Add("  " + l);
            if (q.Repetables)
            {
                _coord.Chaine.Repetitions.TryGetValue(q.Id, out var n);
                _coord.Chaine.RepetitionsEprouve.TryGetValue(q.Id, out var e);
                lignes.Add("");
                lignes.Add($"Répétée {n} fois (Éprouvé {e}). " +
                           "Éprouvé : quantités doublées, or x2,2.");
                if (!_coord.Chaine.EveilComplet)
                    lignes.Add("Palier Éprouvé verrouillé : éveil complet requis.");
            }
            lignes.Add("");
            lignes.Add(_coord.Chaine.Suivies.Contains(q.Id)
                ? "Suivie dans le HUD."
                : "Non suivie (bouton ci-dessous, 5 suivis max).");
            if (!q.Abandonnable)
                lignes.Add("Quête d'éveil : abandon impossible.");
            _detail.text = string.Join("\n", lignes);

            int or = DefinitionsEndgameT5.OrEffectif(q, _palierChoisi);
            UiFactory.Label(_recompenses,
                $"Récompenses : {or} or" +
                (string.IsNullOrEmpty(q.DeblocageId) ? ""
                    : " · Déblocage : " + _coord.NomDeblocageT5(q.DeblocageId)),
                16, TexteParchemin, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -30), new Vector2(0, 0),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            float x = 0f;
            foreach (var item in q.Items)
            {
                if (x > 600f) break; // contenu dans le parchemin
                int qte = DefinitionsEndgameT5.QuantiteItem(item,
                                                            _palierChoisi);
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
                    UiFactory.Label(img.transform, "x" + qte, 14,
                        TexteParchemin, new Vector2(1, 0), new Vector2(1, 0),
                        new Vector2(-30, -4), new Vector2(2, 18),
                        TextAnchor.MiddleRight, FontStyle.Bold);
                    x += 54f;
                }
                else
                {
                    UiFactory.Label(_recompenses,
                        $"{MateriauxT4.NomAffiche(item.ItemId)} x{qte}",
                        15, TexteParcheminDim,
                        new Vector2(0, 0), new Vector2(0, 0),
                        new Vector2(x, 8), new Vector2(x + 200, 36));
                    x += 206f;
                }
            }
        }
    }
}
