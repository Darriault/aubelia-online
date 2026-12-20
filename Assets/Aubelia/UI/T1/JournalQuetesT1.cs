// Journal de quêtes T1 — structure livre WoW (liste à gauche, détail à
// droite) aux couleurs Aubelia obsidienne/or contraste doux (règle Dave).
// Chaîne histoire 1-10 : suivi oui, abandon non (chaîne en avant, aucun
// chemin inutile — abandonner casserait les déblocages). Récompenses et
// déblocage affichés avant de faire la quête. Touche L.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.Quetes;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Aubelia.UI.T1
{
    public class JournalQuetesT1 : MonoBehaviour
    {
        CoordinateurT1 _coord;
        GameObject _root;
        RectTransform _liste;
        Text _detail, _titre;
        Button _boutonPartager;
        float _partageJusqua;
        string _selectionId = "";
        readonly List<GameObject> _lignes = new();
        public bool EstOuvert => _root != null && _root.activeSelf;

        public void Brancher(CoordinateurT1 coord)
        {
            _coord = coord;
            if (_root == null) Construire();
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
            var canvasGo = new GameObject("AubeliaJournalT1Canvas", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var win = UiFactory.FramedPanel(canvasGo.transform, "JournalQuetes",
                AubeliaPalette.PanelDeep, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-560, -470),
                new Vector2(560, 470), AubeliaPalette.Gold);
            UiFactory.ContenirFenetre(win.gameObject, 1120f, 940f);
            _root = win.gameObject;
            UiFactory.BarreTitreFenetre(win.transform);
            _titre = UiFactory.Label(win.transform, "Journal de quêtes — La première minute volée",
                26, AubeliaPalette.GoldBright, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(56, -62), new Vector2(-80, -18),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.CentrerTitreFenetre(_titre, 80f, 16);
            var fermer = UiFactory.Button(win.transform, "X", 18,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-92, -60),
                new Vector2(-56, -24));
            fermer.onClick.AddListener(Fermer);

            var fondListe = UiFactory.FramedPanel(win.transform, "Liste",
                AubeliaPalette.Panel, new Vector2(0, 0), new Vector2(0, 1),
                new Vector2(16, 16), new Vector2(400, -68));
            var scrollGo = UiFactory.Rect(fondListe.transform, "Scroll",
                Vector2.zero, Vector2.one, new Vector2(6, 6), new Vector2(-6, -6));
            var scroll = scrollGo.gameObject.AddComponent<ScrollRect>();
            var viewport = UiFactory.Rect(scrollGo, "Viewport",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            viewport.gameObject.AddComponent<RectMask2D>();
            _liste = UiFactory.Rect(viewport, "Lignes",
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -400), Vector2.zero);
            scroll.viewport = viewport; scroll.content = _liste;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            UiFactory.BarreDefilement(scroll, fondListe.transform);

            var fondDetail = UiFactory.FramedPanel(win.transform, "Detail",
                AubeliaPalette.Panel, new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(416, 16), new Vector2(-16, -68));
            _detail = UiFactory.Label(fondDetail.transform, "", 18,
                AubeliaPalette.Cream, Vector2.zero, Vector2.one,
                new Vector2(22, 18), new Vector2(-22, -18), TextAnchor.UpperLeft);
            _detail.supportRichText = true;
            _detail.verticalOverflow = VerticalWrapMode.Truncate;
            _boutonPartager = UiFactory.Button(win.transform, "Partager",
                15, new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-500, 24), new Vector2(-272, 66));
            _boutonPartager.onClick.AddListener(() =>
            {
                GUIUtility.systemCopyBuffer = _detail.text;
                _partageJusqua = Time.unscaledTime + 2.5f;
                Rafraichir();
            });
            var suivre = UiFactory.Button(win.transform, "Suivre dans le HUD", 16,
                new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-260, 24), new Vector2(-32, 66));
            suivre.onClick.AddListener(SuivreSelection);
            _root.SetActive(false);
        }

        string EtatTexte(QuestData q, out Color couleur)
        {
            var chaine = _coord.Chaine;
            if (chaine.Terminees.Contains(q.id))
            { couleur = AubeliaPalette.Done; return "terminée"; }
            if (chaine.Courante != null && chaine.Courante.id == q.id)
            {
                if (chaine.Active)
                {
                    couleur = AubeliaPalette.GoldBright;
                    return chaine.PreteARendre ? "prête à rendre"
                                                : "en cours";
                }
                if (chaine.EnAttenteNiveau)
                { couleur = AubeliaPalette.CreamDim; return "niveau " + q.niveau; }
                couleur = AubeliaPalette.Gold; return "à prendre";
            }
            couleur = AubeliaPalette.CreamDim;
            return "verrouillée";
        }

        public void Rafraichir()
        {
            if (_coord == null || _root == null) return;
            foreach (var l in _lignes) Destroy(l);
            _lignes.Clear();
            var chaine = _coord.Chaine;
            if (string.IsNullOrEmpty(_selectionId) && chaine.Courante != null)
                _selectionId = chaine.Courante.id;
            int i = 0;
            float yCur = -8f;
            foreach (var q in chaine.Quetes)
            {
                string etat = EtatTexte(q, out var couleur);
                string texteLigne =
                    $"Niv. {q.niveau} — {q.titre}\n{q.lieuDepart} → {q.lieuFin} · {etat}";
                float hLigne = UiFactory.HauteurLigne(
                    texteLigne, 44, 21f, 58f);
                float y = yCur;
                var fond = UiFactory.FramedPanel(_liste, "Quete_" + q.id,
                    q.id == _selectionId ? AubeliaPalette.PanelLight
                                          : AubeliaPalette.Slot,
                    new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(4, y - hLigne), new Vector2(-4, y),
                    q.id == chaine.QueteSuivieId ? AubeliaPalette.Gold
                                                 : AubeliaPalette.Border);
                _lignes.Add(fond.gameObject);
                UiFactory.Label(fond.transform, texteLigne,
                    16, couleur, Vector2.zero, Vector2.one,
                    new Vector2(18, 4), new Vector2(-18, -4), TextAnchor.MiddleLeft);
                var btn = fond.gameObject.AddComponent<Button>();
                UiFactory.EtatsBouton(btn);
                string capture = q.id;
                btn.onClick.AddListener(() => Selectionner(capture));
                yCur -= hLigne + 6f;
                i++;
            }
            _liste.offsetMin = new Vector2(0, yCur - 8f);
            _liste.offsetMax = Vector2.zero;
            if (_titre != null)
                _titre.text = "Journal de quêtes — " +
                    $"{chaine.Terminees.Count}/{i} terminées";
            if (_boutonPartager != null)
                _boutonPartager.GetComponentInChildren<Text>().text =
                    Time.unscaledTime < _partageJusqua
                        ? "Résumé copié ✓" : "Partager";
            AfficherDetail();
        }

        void AfficherDetail()
        {
            QuestData q = null;
            foreach (var x in _coord.Chaine.Quetes) if (x.id == _selectionId) q = x;
            if (q == null) { _detail.text = "Sélectionne une quête."; return; }
            var chaine = _coord.Chaine;
            string etat = EtatTexte(q, out _);
            var lignes = new List<string>
            {
                $"<color=#E3C078><b>{q.titre}</b></color>  (niveau {q.niveau} · {etat})",
                $"<color=#CBBFA6>{q.chapitre}</color>",
                "",
                $"Donneur : {q.donneur} — {q.lieuDepart} → {q.lieuFin}",
                "",
                "<b>Objectifs</b> (puis retour au donneur pour la remise)",
            };
            var objs = chaine.Objectifs(q);
            bool courante = chaine.Courante != null && chaine.Courante.id == q.id;
            for (int i = 0; i < objs.Count; i++)
            {
                int fait = chaine.Terminees.Contains(q.id) ? objs[i].Quantite
                    : courante && chaine.Active ? chaine.ProgressionDe(i) : 0;
                string coche = fait >= objs[i].Quantite ? "[x]" : "[ ]";
                lignes.Add($"  {coche} {objs[i].Libelle} ({fait}/{objs[i].Quantite})");
            }
            if (courante && chaine.PreteARendre)
                lignes.Add($"  [ ] Retourner voir {q.donneur}");
            lignes.Add("");
            lignes.Add("<b>Récompenses</b> (à la remise chez le donneur)");
            lignes.Add($"  {q.xp} exp · {q.or} or" +
                (string.IsNullOrEmpty(q.recompenseObjet)
                    ? "" : $" · objet : {q.recompenseObjet}"));
            string deblocage = RegistreT1.IdDeblocage(q.Deblocage);
            if (!string.IsNullOrEmpty(deblocage))
                lignes.Add($"  Déblocage : {_coord.NomDeblocage(deblocage)}");
            lignes.Add("");
            lignes.Add("<b>Dialogue</b>");
            foreach (var l in q.dialogueIntro ?? Array.Empty<string>())
                lignes.Add("  " + l);
            foreach (var l in q.dialogueFin ?? Array.Empty<string>())
                lignes.Add("  " + l);
            lignes.Add("");
            lignes.Add($"<color=#CBBFA6>{q.accroche}</color>");
            lignes.Add("");
            lignes.Add(chaine.QueteSuivieId == q.id
                ? "Suivie dans le HUD (J pour replier le suivi)."
                : "Bouton « Suivre dans le HUD » ci-dessous. Suivi actuel = " +
                  (string.IsNullOrEmpty(chaine.QueteSuivieId)
                      ? "aucun" : chaine.QueteSuivieId));
            _detail.text = string.Join("\n", lignes);
        }

        /// <summary>Sélectionner au livre = suivre (Dave,
        /// 2026-12-19) : tracker + guidage boussole/flèche
        /// montrent la quête cliquée en priorité.</summary>
        void Selectionner(string id)
        {
            _selectionId = id;
            if (_coord != null)
            {
                _coord.Chaine.QueteSuivieId = id;
                ReglagesAubelia.DefinirQueteSelectionneeGuidage(id);
                TrackerQuetesAubelia.Rafraichir();
            }
            Rafraichir();
        }

        /// <summary>Suivre la quête sélectionnée dans le tracker HUD.</summary>
        public void SuivreSelection()
        {
            if (_coord == null || string.IsNullOrEmpty(_selectionId)) return;
            Selectionner(_selectionId);
        }
    }
}
