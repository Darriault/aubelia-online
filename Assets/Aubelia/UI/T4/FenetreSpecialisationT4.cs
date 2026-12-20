// Fenêtre Spécialisation T4 (touche K) — choix de branche parmi les
// 2 voies de ton évolution (16 branches, proposition à valider par
// Dave : aucun sort ni chiffre inventé, effets chiffrés = lot combat).
// Premier choix gratuit dès le drapeau spécialisation (niveau 30),
// changement payant à la forge. Raisons d'indisponibilité explicites,
// jamais de bouton mort. Palette obsidienne/or contraste doux.
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T4Quetes;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Aubelia.UI.T4
{
    public class FenetreSpecialisationT4 : MonoBehaviour
    {
        CoordinateurT4 _coord;
        GameObject _root;
        RectTransform _liste;
        Text _titre, _message;
        readonly List<GameObject> _lignes = new List<GameObject>();

        public bool EstOuverte => _root != null && _root.activeSelf;

        public void Brancher(CoordinateurT4 coord)
        {
            _coord = coord;
            if (_root == null) Construire();
            _coord.EtatChange += () => { if (EstOuverte) Rafraichir(); };
            Rafraichir();
        }

        public void Ouvrir() { _root.SetActive(true); Rafraichir(); }
        public void Fermer() { if (_root != null) _root.SetActive(false); }

        // Remplacee/desactivee par une autre tranche : jamais
        // affichee figee (audit interface 2026-12-16).
        void OnDisable() { if (_root != null) _root.SetActive(false); }
        public void Basculer()
        { if (EstOuverte) Fermer(); else Ouvrir(); }

        void Update()
        {
            if (_root == null) return;
            if (AccessibiliteT5.Appuyee("specialisation")) Basculer();
            if (EstOuverte && UiFactory.EscapeFerme()) Fermer();
        }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaSpecialisationT4Canvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 48;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var win = UiFactory.FramedPanel(canvasGo.transform,
                "SpecialisationT4", AubeliaPalette.PanelDeep,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-560, -480), new Vector2(560, 480),
                AubeliaPalette.Gold);
            UiFactory.ContenirFenetre(win.gameObject, 1120f, 960f);
            _root = win.gameObject;
            UiFactory.BarreTitreFenetre(win.transform);
            _titre = UiFactory.Label(win.transform, "Spécialisation (K)",
                27, AubeliaPalette.GoldBright, new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(56, -62), new Vector2(-64, -18),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.CentrerTitreFenetre(_titre, 64f, 16);
            var fermer = UiFactory.Button(win.transform, "X", 18,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-92, -60),
                new Vector2(-56, -24));
            fermer.onClick.AddListener(Fermer);

            var fond = UiFactory.FramedPanel(win.transform, "Liste",
                AubeliaPalette.Panel, Vector2.zero, Vector2.one,
                new Vector2(16, 64), new Vector2(-16, -68));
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

            _message = UiFactory.Label(win.transform, "", 16,
                AubeliaPalette.Cream, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(22, 14), new Vector2(-22, 56),
                TextAnchor.MiddleLeft);
            _root.SetActive(false);
        }

        float Ligne(string texte, float y, Color couleur, string bouton,
                    System.Action action, float hauteur = 72f)
        {
            var fond = UiFactory.FramedPanel(_liste, "Ligne",
                AubeliaPalette.Slot, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(4, y - hauteur), new Vector2(-4, y),
                AubeliaPalette.Border);
            _lignes.Add(fond.gameObject);
            UiFactory.Label(fond.transform, texte, 16, couleur,
                Vector2.zero, Vector2.one,
                new Vector2(14, 4), new Vector2(bouton != null ? -216 : -10, -4),
                TextAnchor.MiddleLeft);
            if (bouton != null)
            {
                var b = UiFactory.Button(fond.transform, bouton, 15,
                    new Vector2(1, 0), new Vector2(1, 1),
                    new Vector2(-208, 10), new Vector2(-10, -10));
                b.onClick.AddListener(() =>
                { action?.Invoke(); Rafraichir(); });
            }
            return y - hauteur - 8f;
        }

        public void Rafraichir()
        {
            if (_coord == null || _root == null) return;
            foreach (var l in _lignes) Destroy(l);
            _lignes.Clear();
            var joueur = _coord.Joueur;
            var actuelle = _coord.Specialisation.Branche;
            _titre.text = "Spécialisation — "
                + (actuelle != null ? actuelle.Nom : "à choisir")
                + $" (niveau {joueur.Niveau})";
            float y = -6f;

            var raisons = SpecialisationT4.RaisonsIndisponible(joueur);
            if (raisons.Count > 0)
            {
                y = Ligne("Indisponible pour le moment :\n· "
                          + string.Join("\n· ", raisons),
                          y, AubeliaPalette.CreamDim, null, null, 84f);
            }
            else
            {
                y = Ligne(actuelle == null
                        ? "Premier choix gratuit. Il prolonge ton évolution, " +
                          "sans fermer l'autre voie pour toujours : " +
                          "changement à la forge contre "
                          + SpecialisationT4.PrixChangement + " or."
                        : "Voie actuelle : " + actuelle.Nom + " ("
                          + actuelle.Orientation + "). Changer coûte "
                          + SpecialisationT4.PrixChangement
                          + " or à la forge. Or actuel : "
                          + joueur.Inventaire.Or + ".",
                    y, AubeliaPalette.Cream, null, null, 72f);
            }

            // Branches de l'évolution du joueur d'abord (choisissables),
            // puis les autres évolutions en lecture (aperçu, verrouillées).
            var branches = new List<BrancheSpecialisationT4>(
                SpecialisationT4.Branches);
            branches.Sort((a, b) =>
                (b.EvolutionId == joueur.EvolutionId ? 1 : 0)
                .CompareTo(a.EvolutionId == joueur.EvolutionId ? 1 : 0));
            string evolutionAffichee = "";
            foreach (var branche in branches)
            {
                if (branche.EvolutionId != evolutionAffichee)
                {
                    evolutionAffichee = branche.EvolutionId;
                    y = Ligne(branche.EvolutionNom
                              + (branche.EvolutionId == joueur.EvolutionId
                                  ? " — ton évolution" : ""),
                        y, AubeliaPalette.GoldBright, null, null, 40f);
                }
                bool mienne = branche.EvolutionId == joueur.EvolutionId
                              && raisons.Count == 0;
                bool choisie = actuelle != null && actuelle.Id == branche.Id;
                string capture = branche.Id;
                y = Ligne($"{(choisie ? "◆ " : "")}{branche.Nom} — " +
                          $"{branche.Orientation}\n{branche.Description}",
                    y, choisie ? AubeliaPalette.Done
                        : mienne ? AubeliaPalette.Cream
                        : AubeliaPalette.CreamDim,
                    choisie ? "Voie actuelle"
                        : mienne ? (actuelle == null ? "Choisir cette voie"
                                                     : "Changer pour cette voie")
                        : null,
                    choisie ? null
                        : () => _message.text =
                              _coord.ChoisirSpecialisation(capture),
                    84f);
            }
            y = Ligne("Proposition T4 à valider en jeu : orientations " +
                      "seulement, effets chiffrés et sorts de branche = " +
                      "lot classes/combat (aucun chiffre inventé ici).",
                y, AubeliaPalette.CreamDim, null, null, 60f);
            _liste.offsetMin = new Vector2(0, y - 8);
            _liste.offsetMax = Vector2.zero;
        }
    }
}
