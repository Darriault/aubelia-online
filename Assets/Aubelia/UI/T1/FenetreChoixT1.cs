// Fenêtre de choix structurant T1 : classe (q05, 4 maîtres), élément/
// accordage (q08, Braise/Rosée/Brume/Pierre), évolution (q10, 2 voies de
// la classe). Options et descriptions depuis le catalogue existant —
// aucun texte/design inventé par code au-delà de la mise en page palette.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.InterfaceEquipement;
using UnityEngine;
using UnityEngine.UI;

namespace Aubelia.UI.T1
{
    public class FenetreChoixT1 : MonoBehaviour
    {
        CoordinateurT1 _coord;
        GameObject _root;
        Text _titre;
        RectTransform _options;
        readonly List<GameObject> _boutons = new();
        string _cible = "";
        public bool EstOuvert => _root != null && _root.activeSelf;
        public event Action<string> Message;

        public void Brancher(CoordinateurT1 coord)
        {
            _coord = coord;
            if (_root == null) Construire();
        }

        /// <summary>Ouvre si un choix est en attente dans la chaîne.</summary>
        public bool OuvrirSiRequis()
        {
            if (_coord == null) return false;
            string cible = _coord.ChoixEnAttente();
            if (string.IsNullOrEmpty(cible)) return false;
            Ouvrir(cible);
            return true;
        }

        public void Ouvrir(string cible)
        {
            _cible = cible;
            if (_root == null) Construire();
            _root.SetActive(true);
            Rafraichir();
        }
        public void Fermer() { if (_root != null) _root.SetActive(false); }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaChoixT1Canvas", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50; // au-dessus des fenêtres
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var win = UiFactory.FramedPanel(canvasGo.transform, "Choix",
                AubeliaPalette.PanelDeep, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-480, -360),
                new Vector2(480, 360), AubeliaPalette.Gold);
            UiFactory.ContenirFenetre(win.gameObject, 960f, 720f);
            _root = win.gameObject;
            UiFactory.BarreTitreFenetre(win.transform);
            _titre = UiFactory.Label(win.transform, "", 28,
                AubeliaPalette.GoldBright, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(64, -62), new Vector2(-64, -18),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.CentrerTitreFenetre(_titre, 64f, 16);
            _options = UiFactory.Rect(win.transform, "Options",
                Vector2.zero, Vector2.one, new Vector2(36, 32), new Vector2(-36, -84));
            _root.SetActive(false);
        }

        void Rafraichir()
        {
            foreach (var b in _boutons) Destroy(b);
            _boutons.Clear();
            var options = new List<(string id, string nom, string desc)>();
            switch (_cible)
            {
                case "classe":
                    _titre.text = "Choisis ta classe";
                    foreach (var id in RegistreT1.ClassesBase)
                    {
                        var c = _coord.Catalogue.Classe(id);
                        string epreuve = "";
                        foreach (var e in _coord.Catalogue.ClassesSorts.epreuvesClasse)
                            if (e.classe == id)
                                epreuve = $" Épreuve : {e.objectif} (x{e.compte}).";
                        options.Add((id, c != null ? c.nom : id,
                                     (c != null ? c.accroche : "") + epreuve));
                    }
                    break;
                case "element":
                    _titre.text = "Choisis ton premier accordage";
                    foreach (var id in RegistreT1.Accordages)
                    {
                        var a = ForgeAubelia.Accordages[id];
                        options.Add((id, a.Nom + " [" + a.Element + "]", a.Description));
                    }
                    break;
                case "evolution":
                    _titre.text = "Choisis ton évolution";
                    foreach (var id in RegistreT1.Evolutions(_coord.Joueur.ClasseId))
                    {
                        var c = _coord.Catalogue.Classe(id);
                        options.Add((id, c != null ? c.nom : id,
                                     c != null ? c.accroche : ""));
                    }
                    break;
                default:
                    _titre.text = "Choix";
                    break;
            }
            float hauteur = options.Count > 0 ? 600f / options.Count : 100f;
            for (int i = 0; i < options.Count; i++)
            {
                var (id, nom, desc) = options[i];
                float yHaut = -i * hauteur;
                var btn = UiFactory.Button(_options, "", 18,
                    new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(0, yHaut - hauteur + 10), new Vector2(0, yHaut));
                _boutons.Add(btn.gameObject);
                UiFactory.Label(btn.transform, nom, 22, AubeliaPalette.GoldBright,
                    new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, -42),
                    new Vector2(-18, -6), TextAnchor.MiddleLeft, FontStyle.Bold);
                UiFactory.Label(btn.transform, desc, 16, AubeliaPalette.Cream,
                    Vector2.zero, Vector2.one, new Vector2(18, 8),
                    new Vector2(-18, -44), TextAnchor.UpperLeft);
                string capture = id;
                btn.onClick.AddListener(() =>
                {
                    if (_coord.AppliquerChoix(_cible, capture))
                    {
                        Message?.Invoke("Choix : " + nom);
                        Fermer();
                    }
                    else Message?.Invoke("Choix refusé (quête ou valeur invalide).");
                });
            }
        }
    }
}
