// Fenêtre Forge + Boutique du port complet (un fichier par MonoBehaviour,
// exigence Unity). Visuels existants seulement : palette Aubelia contraste
// doux, icônes/lueurs images Godot en Resources. Aucun design par code.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Aubelia.UI;

namespace Aubelia.PortComplet.InterfaceEquipement
{
    /// <summary>
    /// Fenêtre Forge + Boutique (structure Godot show_shop / dialogues forge) :
    /// liste défilante de lignes icône+texte+bouton, message de résultat en bas,
    /// or affiché. Contraste doux crème sur charbon chaud, or adouci.
    /// Brancher : Brancher(etat, forge), OuvrirForge()/OuvrirBoutique().
    /// </summary>
    public class FenetreForgeBoutique : MonoBehaviour
    {
        EtatInventaireEquipement _etat;
        ForgeAubelia _forge;
        GameObject _root;
        RectTransform _liste;
        Text _titre, _message, _or;
        readonly List<GameObject> _lignes = new();
        string _mode = "forge";

        public bool EstOuverte => _root != null && _root.activeSelf;
        public void Brancher(EtatInventaireEquipement etat, ForgeAubelia forge)
        { _etat = etat; _forge = forge; if (EstOuverte) Rafraichir(); }
        public void OuvrirForge() { _mode = "forge"; Ouvrir(); }
        public void OuvrirBoutique() { _mode = "boutique"; Ouvrir(); }
        void Ouvrir() { if (_root == null) Construire(); _root.SetActive(true); Rafraichir(); }
        public void Fermer() { if (_root != null) _root.SetActive(false); }

        // Remplacee/desactivee par une autre tranche : jamais
        // affichee figee (audit interface 2026-12-16).
        void OnDisable() { if (_root != null) _root.SetActive(false); }

        void Update()
        {
            if (EstOuverte && UiFactory.EscapeFerme()) Fermer();
        }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaForgeCanvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 45;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var win = UiFactory.FramedPanel(canvasGo.transform, "ForgeBoutique",
                AubeliaPalette.PanelDeep, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-430, -470), new Vector2(430, 470), AubeliaPalette.Gold);
            UiFactory.ContenirFenetre(win.gameObject, 860f, 940f);
            _root = win.gameObject;
            UiFactory.BarreTitreFenetre(win.transform);
            _titre = UiFactory.Label(win.transform, "Forge", 26, AubeliaPalette.GoldBright,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(64, -62), new Vector2(-64, -18),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.CentrerTitreFenetre(_titre, 112f, 14);
            var fermer = UiFactory.Button(win.transform, "X", 18,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-92, -60), new Vector2(-56, -24));
            fermer.onClick.AddListener(Fermer);
            _or = UiFactory.Label(win.transform, "", 18, AubeliaPalette.GoldBright,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(32, -92), new Vector2(-32, -66),
                TextAnchor.MiddleCenter, FontStyle.Bold);

            var fond = UiFactory.FramedPanel(win.transform, "Liste", AubeliaPalette.Panel,
                new Vector2(0, 0), new Vector2(1, 1), new Vector2(24, 96), new Vector2(-24, -96));
            var scrollGo = UiFactory.Rect(fond.transform, "Scroll",
                Vector2.zero, Vector2.one, new Vector2(12, 10), new Vector2(-12, -10));
            var scroll = scrollGo.gameObject.AddComponent<ScrollRect>();
            var viewport = UiFactory.Rect(scrollGo, "Viewport",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            viewport.gameObject.AddComponent<RectMask2D>();
            _liste = UiFactory.Rect(viewport, "Lignes",
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -400), Vector2.zero);
            scroll.viewport = viewport; scroll.content = _liste;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;

            _message = UiFactory.Label(win.transform, "", 16, AubeliaPalette.Cream,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(32, 14), new Vector2(-32, 88),
                TextAnchor.UpperLeft);
            _root.SetActive(false);
        }

        void Ligne(string itemId, string texte, string bouton,
                   Func<string> action, bool actif = true)
        {
            int i = _lignes.Count;
            float y = -8 - i * 62;
            var fond = UiFactory.FramedPanel(_liste, "Ligne_" + i, AubeliaPalette.Slot,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(8, y - 56), new Vector2(-8, y));
            _lignes.Add(fond.gameObject);
            var icone = AdaptateurInventaireFlyff.Icone(itemId);
            if (icone != null)
            {
                var img = UiFactory.Panel(fond.transform, "Icone", Color.white,
                    new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                    new Vector2(12, -22), new Vector2(56, 22));
                img.sprite = icone; img.preserveAspect = true;
                // Lueur dessinée par-dessus l'icône, dosée par le + (forge).
                int plus = _etat != null ? _etat.Plus(itemId) : 0;
                if (_mode == "forge" && plus > 0 && _forge != null)
                {
                    var lueur = AdaptateurInventaireFlyff.Lueur(_forge, itemId);
                    if (lueur != null)
                    {
                        float e = ForgeAubelia.EchelleLueur(plus);
                        var li = UiFactory.Panel(fond.transform, "Lueur",
                            new Color(1f, 1f, 1f, ForgeAubelia.AlphaLueur(plus) * 3f),
                            new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                            new Vector2(30 - 30 * e, -30 * e), new Vector2(30 + 30 * e, 30 * e));
                        li.sprite = lueur; li.preserveAspect = true;
                        li.raycastTarget = false;
                    }
                }
            }
            UiFactory.Label(fond.transform, texte, 16, AubeliaPalette.Cream,
                new Vector2(0, 0), new Vector2(1, 1), new Vector2(68, 6), new Vector2(-158, -6),
                TextAnchor.MiddleLeft);
            var b = UiFactory.Button(fond.transform, bouton, 16,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f),
                new Vector2(-146, -22), new Vector2(-12, 22));
            b.interactable = actif;
            b.onClick.AddListener(() => { _message.text = action(); Rafraichir(false); });
        }

        void Rafraichir(bool effacerMessage = true)
        {
            if (_etat == null || _liste == null) return;
            foreach (var l in _lignes) Destroy(l);
            _lignes.Clear();
            if (effacerMessage) _message.text = "";
            _or.text = $"Or : {_etat.Or:N0}";
            if (_mode == "boutique")
            {
                _titre.text = "Boutique du marchand";
                foreach (var kv in EtatInventaireEquipement.PrixBoutique)
                {
                    var d = CatalogueItems.Def(kv.Key);
                    string nom = d != null ? d.Nom : NomJoueurAubelia.Nom(kv.Key);
                    string id = kv.Key;
                    Ligne(id, $"{nom} — {kv.Value} or" +
                        (d != null ? $"  [{CatalogueItems.NomsRaretes[d.Rarete]} · Niv. {d.Niveau}] " +
                                     CatalogueItems.TexteStats(id, 0) : ""),
                        "Acheter", () => _etat.Acheter(id));
                }
                foreach (var kv in new List<KeyValuePair<string,int>>(_etat.Sac))
                {
                    int prix = _etat.PrixRevente(kv.Key);
                    if (prix <= 0) continue;
                    var d = CatalogueItems.Def(kv.Key);
                    string id = kv.Key;
                    Ligne(id, $"Vendre {(d != null ? d.Nom : NomJoueurAubelia.Nom(id))} x{kv.Value} — {prix} or pièce",
                        "Vendre", () => _etat.Vendre(id));
                }
            }
            else
            {
                _titre.text = "Forge — +10, accordages, fabrications";
                // Pièces portées ou au sac, améliorables.
                var ids = new List<string>();
                foreach (var kv in _etat.Equipe) if (!ids.Contains(kv.Value)) ids.Add(kv.Value);
                foreach (var kv in _etat.Sac)
                    if (CatalogueItems.EstEquipement(kv.Key) && !ids.Contains(kv.Key)) ids.Add(kv.Key);
                foreach (var id in ids)
                {
                    var cout = _forge.CoutProchainPlus(id);
                    string texte = cout == null
                        ? $"{CatalogueItems.NomAffiche(id, _etat.Plus(id))} — maximum +10"
                        : $"{CatalogueItems.NomAffiche(id, _etat.Plus(id))} → +{cout.Cible} " +
                          $"({cout.Chance} %) : {cout.Nombre} " +
                          $"{NomJoueurAubelia.Nom(cout.Materiau)} + {cout.Or} or";
                    string capture = id;
                    Ligne(id, texte, cout == null ? "+10 atteint" : "Améliorer",
                          () => _forge.TenterAmelioration(capture),
                          actif: cout != null);
                }
                foreach (var kv in ForgeAubelia.Accordages)
                {
                    var a = kv.Value;
                    bool actuel = _forge.AccordageActuel == a.Id;
                    Ligne("pierre_brume",
                        $"{a.Nom} [{a.Element}] — {a.Nombre} " +
                        $"{NomJoueurAubelia.Nom(a.Materiau)} + {a.Or} or" +
                        (actuel ? "  (actuel)" : ""),
                        actuel ? "Actif" : "Accorder",
                        () => _forge.TenterAccordage(a.Id),
                        actif: !actuel);
                }
                foreach (var kv in ForgeAubelia.Fabrications)
                {
                    var d = CatalogueItems.Def(kv.Key);
                    string id = kv.Key;
                    Ligne(id, $"Fabriquer {d.Nom} — {kv.Value.nombre} " +
                              $"{NomJoueurAubelia.Nom(kv.Value.item)} + {kv.Value.or} or",
                        "Fabriquer", () => _forge.TenterFabrication(id));
                }
                Ligne("epee_fer",
                    $"Palier de lame {_forge.PalierLame}/{ForgeAubelia.PalierLameMax}",
                    "Forger", () => _forge.TenterPalierLame());
            }
            _liste.offsetMin = new Vector2(0, -(8 + _lignes.Count * 62));
            _liste.offsetMax = Vector2.zero;
        }
    }
}
