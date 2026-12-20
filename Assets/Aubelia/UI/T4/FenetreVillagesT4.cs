// Fenêtre Villages + Services + Marchands + Matériaux T4 (touche V).
// Onglets : Services (6 villages auberge/forge/marchand/panneau +
// 12 camps forge/panneau, repos payant, forge déléguée à la fenêtre
// T3 touche F), Marchands (6 marchands de village, consommables +
// matériaux T4 stock limité, T5/T6 jamais en vente, vente 40 %),
// Matériaux (sources hauts paliers T4-T6 par carte/branche, sac).
// Palette obsidienne/or contraste doux, aucun design par code.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T3Quetes;
using Aubelia.PortComplet.Gameplay.T4Quetes;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Aubelia.UI.T4
{
    public class FenetreVillagesT4 : MonoBehaviour
    {
        CoordinateurT4 _coord;
        GameObject _root;
        RectTransform _liste;
        Text _titre, _message, _or;
        readonly List<GameObject> _lignes = new List<GameObject>();
        string _onglet = "Services";
        string _marchandId = "";

        /// <summary>Ouvre la fenêtre forge T3 (F) — branché par
        /// l'assembleur, la forge +10/lueur reste celle de T3.</summary>
        public Action OuvrirForge;

        public bool EstOuverte => _root != null && _root.activeSelf;

        public void Brancher(CoordinateurT4 coord)
        {
            _coord = coord;
            if (_root == null) Construire();
            _coord.EtatChange += () => { if (EstOuverte) Rafraichir(); };
            Rafraichir();
        }

        public void Ouvrir(string onglet = "Services")
        { _onglet = onglet; _root.SetActive(true); Rafraichir(); }
        public void Fermer() { if (_root != null) _root.SetActive(false); }

        // Remplacee/desactivee par une autre tranche : jamais
        // affichee figee (audit interface 2026-12-16).
        void OnDisable() { if (_root != null) _root.SetActive(false); }
        public void Basculer()
        { if (EstOuverte) Fermer(); else Ouvrir(); }

        void Update()
        {
            if (_root == null) return;
            if (AccessibiliteT5.Appuyee("villages")) Basculer();
            if (EstOuverte && UiFactory.EscapeFerme()) Fermer();
        }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaVillagesT4Canvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 47;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var win = UiFactory.FramedPanel(canvasGo.transform, "VillagesT4",
                AubeliaPalette.PanelDeep, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-620, -480),
                new Vector2(620, 480), AubeliaPalette.Gold);
            UiFactory.ContenirFenetre(win.gameObject, 1240f, 960f);
            _root = win.gameObject;
            UiFactory.BarreTitreFenetre(win.transform);
            _titre = UiFactory.Label(win.transform, "Villages élémentaires",
                27, AubeliaPalette.GoldBright, new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(56, -62), new Vector2(-320, -18),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.CentrerTitreFenetre(_titre, 180f, 16);
            _or = UiFactory.Label(win.transform, "", 19,
                AubeliaPalette.GoldBright, new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-300, -62), new Vector2(-124, -18),
                TextAnchor.MiddleRight, FontStyle.Bold);
            var fermer = UiFactory.Button(win.transform, "X", 18,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-92, -60),
                new Vector2(-56, -24));
            fermer.onClick.AddListener(Fermer);

            string[] onglets = { "Services", "Marchands", "Matériaux" };
            for (int i = 0; i < onglets.Length; i++)
            {
                string o = onglets[i];
                var b = UiFactory.Button(win.transform, o, 16,
                    new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(64 + i * 174, -118),
                    new Vector2(226 + i * 174, -78));
                b.onClick.AddListener(() => { _onglet = o; Rafraichir(); });
            }

            var fond = UiFactory.FramedPanel(win.transform, "Liste",
                AubeliaPalette.Panel, Vector2.zero, Vector2.one,
                new Vector2(64, 64), new Vector2(-64, -128));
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
                new Vector2(64, 14), new Vector2(-64, 56),
                TextAnchor.MiddleLeft);
            _root.SetActive(false);
        }

        float LigneTitre(string texte, float y)
        {
            var fond = UiFactory.Panel(_liste, "Titre", AubeliaPalette.PanelDeep,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(4, y - 34), new Vector2(-4, y));
            _lignes.Add(fond.gameObject);
            UiFactory.Label(fond.transform, texte, 17,
                AubeliaPalette.GoldBright, Vector2.zero, Vector2.one,
                new Vector2(12, 2), new Vector2(-8, -2),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            return y - 40f;
        }

        float Ligne(string texte, float y, string bouton, Action action,
                    float hauteur = 52f)
        {
            var fond = UiFactory.FramedPanel(_liste, "Ligne",
                AubeliaPalette.Slot, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(4, y - hauteur), new Vector2(-4, y),
                AubeliaPalette.Border);
            _lignes.Add(fond.gameObject);
            UiFactory.Label(fond.transform, texte, 15, AubeliaPalette.Cream,
                Vector2.zero, Vector2.one,
                new Vector2(12, 3), new Vector2(bouton != null ? -196 : -8, -3),
                TextAnchor.MiddleLeft);
            if (bouton != null)
            {
                var b = UiFactory.Button(fond.transform, bouton, 15,
                    new Vector2(1, 0), new Vector2(1, 1),
                    new Vector2(-188, 6), new Vector2(-8, -6));
                b.onClick.AddListener(() =>
                { action?.Invoke(); Rafraichir(); });
            }
            return y - hauteur - 6f;
        }

        public void Rafraichir()
        {
            if (_coord == null || _root == null) return;
            foreach (var l in _lignes) Destroy(l);
            _lignes.Clear();
            _or.text = _coord.Joueur.Inventaire.Or + " or";
            _titre.text = "Villages élémentaires — " + _onglet;
            float y = -6f;
            if (_onglet == "Services") y = OngletServices(y);
            else if (_onglet == "Marchands") y = OngletMarchands(y);
            else y = OngletMateriaux(y);
            _liste.offsetMin = new Vector2(0, y - 8);
            _liste.offsetMax = Vector2.zero;
        }

        float OngletServices(float y)
        {
            y = LigneTitre("Villages — auberge · forge · marchand · panneau de contrats", y);
            foreach (var v in DefinitionsQuetesT4.Villages)
            {
                var zone = DefinitionsQuetesT4.ZoneParId(v.ZoneId);
                bool ouverte = _coord.Chaine.CarteDebloquee(v.ZoneId);
                string captureZone = v.ZoneId;
                string captureMarchand = v.MarchandId;
                y = Ligne(
                    $"{v.Nom} ({zone.Nom}, niv. {zone.NiveauMin}-{zone.NiveauMax})" +
                    (ouverte ? "" : " — carte verrouillée") + "\n" +
                    $"Auberge : {v.AubergisteNom} (repos {EconomieT4.PrixRepos(v.ZoneId)} or) · " +
                    $"Forge : {v.ForgeronNom} · Marchand : {v.MarchandNom}",
                    y, "Se reposer",
                    () => _message.text = _coord.Reposer(captureZone), 64f);
                y = Ligne($"  Forge de {v.Nom} : amélioration +10, lueur, " +
                          "accordage (clé des gates)", y, "Ouvrir la forge (F)",
                    () => { Fermer(); OuvrirForge?.Invoke(); }, 44f);
                y = Ligne($"  Marchand de {v.Nom} : consommables, matériaux " +
                          "T4 en stock limité", y, "Voir le marchand",
                    () => { _marchandId = captureMarchand;
                            _onglet = "Marchands"; }, 44f);
            }
            y = LigneTitre("Camps des branches — forge d'accordage · panneau (ni auberge ni marchand)", y);
            foreach (var c in DefinitionsQuetesT4.Camps)
            {
                var zone = DefinitionsQuetesT4.ZoneParId(c.ZoneId);
                y = Ligne($"{c.Nom} ({zone.Nom}, {zone.Cible}, " +
                          $"niv. {zone.NiveauMin}-{zone.NiveauMax}) — " +
                          $"forge : {c.ForgeronNom}", y, "Ouvrir la forge (F)",
                    () => { Fermer(); OuvrirForge?.Invoke(); }, 44f);
            }
            return y;
        }

        float OngletMarchands(float y)
        {
            if (EconomieT4.MarchandParId(_marchandId) == null)
                _marchandId = EconomieT4.Marchands[0].Id;
            y = LigneTitre("Marchands de village (T5/T6 jamais en vente)", y);
            foreach (var m in EconomieT4.Marchands)
            {
                string capture = m.Id;
                y = Ligne($"{(m.Id == _marchandId ? "◆ " : "")}{m.Nom} — {m.Lieu}",
                    y, "Choisir", () => _marchandId = capture, 44f);
            }
            var marchand = EconomieT4.MarchandParId(_marchandId);
            y = LigneTitre($"Catalogue de {marchand.Nom} ({marchand.Lieu})", y);
            foreach (var a in marchand.Catalogue)
            {
                string captureItem = a.ItemId;
                int stock = _coord.Economie.StockRestant(marchand, a);
                y = Ligne($"{MateriauxT4.NomAffiche(a.ItemId)} — {a.Prix} or" +
                          (stock < 0 ? " · stock illimité"
                                     : $" · stock restant : {stock}"),
                    y, "Acheter",
                    () => _message.text = _coord.Acheter(marchand.Id, captureItem),
                    44f);
            }
            y = LigneTitre("Vendre tes surplus (revente 40 %)", y);
            bool aucun = true;
            foreach (var kv in _coord.Joueur.Inventaire.Sac)
            {
                int prix = _coord.Joueur.Inventaire.PrixRevente(kv.Key);
                if (prix <= 0 || kv.Value <= 0) continue;
                aucun = false;
                string captureItem = kv.Key;
                y = Ligne($"{MateriauxT4.NomAffiche(kv.Key)} x{kv.Value} — " +
                          $"{prix} or l'unité", y, "Vendre 1",
                    () => _message.text = _coord.Vendre(captureItem), 44f);
            }
            if (aucun)
                y = Ligne("Rien à vendre pour le moment.", y, null, null, 44f);
            y = Ligne($"Or gagné (ventes) : {_coord.Economie.OrGagneVentes} · " +
                      $"dépensé (achats) : {_coord.Economie.OrDepenseAchats} · " +
                      $"repos : {_coord.Economie.OrDepenseRepos}",
                      y, null, null, 44f);
            return y;
        }

        float OngletMateriaux(float y)
        {
            y = LigneTitre("Matériaux hauts paliers T4-T6 — sources Acte II (T5/T6 : récolte/boss/contrats)", y);
            string zoneActuelle = "";
            foreach (var s in MateriauxT4.Sources)
            {
                if (s.ZoneId != zoneActuelle)
                {
                    zoneActuelle = s.ZoneId;
                    y = LigneTitre(DefinitionsQuetesT4.NomZone(s.ZoneId), y);
                }
                var m = MateriauxT3.Def(s.MateriauId);
                int sac = _coord.Joueur.Inventaire.Compte(s.MateriauId);
                y = Ligne($"{m.Nom} (T{m.Palier}, {m.Famille}) — sac : {sac}\n" +
                          $"{s.Source} · récolte : {s.Recolte} · " +
                          $"valeur {m.Valeur} or, revente {m.PrixVente}",
                    y, null, null, 58f);
            }
            return y;
        }
    }
}
