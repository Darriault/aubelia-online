// Carte endgame T5 — schéma étiqueté du monde élémentaire 6 + 12
// (mêmes zones T4) avec l'état endgame par zone : éveil élémentaire
// fait/à faire, contrat d'éveil disponible/en cours/répété, palier
// Éprouvé ouvert ou non, zone courante. Page secondaire ouverte par
// le bouton « Éveil / contrats » de la carte T4 — M reste la carte
// de zone/monde (QA Play 2026-12-17 : M ouvrait ce tableau).
// (limite nommée, lot Monde) : schéma honnête étiqueté, points réels
// via API DefinirPoints, aucun design par code.
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T4Quetes;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Aubelia.UI.T5
{
    public enum TypePointMondeT5
    { Donneur, Objectif, Boss, Village, Contrat, Eveil }

    public sealed class PointMondeT5
    {
        public string Id, Libelle, ZoneId;
        public TypePointMondeT5 Type;
    }

    public class CarteEndgameT5 : MonoBehaviour
    {
        CoordinateurT5 _coord;
        GameObject _root;
        RectTransform _zone;
        Text _titre;
        readonly List<GameObject> _lignes = new List<GameObject>();
        readonly List<PointMondeT5> _points = new List<PointMondeT5>();

        public bool EstOuverte => _root != null && _root.activeSelf;

        bool _branche;
        public void Brancher(CoordinateurT5 coord)
        {
            CarteAubeliaCommune.Enregistrer(5);
            _coord = coord;
            if (_root == null) Construire();
            if (!_branche) // pas d'abonnements empiles (D-15)
            {
                _branche = true;
                _coord.EtatChange += () => { if (EstOuverte) Rafraichir(); };
            }
            Rafraichir();
        }

        /// <summary>Points réels posés par le Monde (donneurs de
        /// contrats, boss, lieux d'éveil) par zone.</summary>
        public void DefinirPoints(IEnumerable<PointMondeT5> points)
        {
            _points.Clear();
            if (points != null) _points.AddRange(points);
            if (EstOuverte) Rafraichir();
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
        public void Basculer() { if (EstOuverte) Fermer(); else Ouvrir(); }

        void OnEnable() { }
        void OnDestroy() => CarteAubeliaCommune.Desenregistrer(5);

        void Update()
        {
            if (_root == null) return;
            // Ouverte seulement par le bouton de la carte T4 (ou en
            // repli si aucune carte T4/T2 n'est posée : arbitrage).
            // M/Échap la ferment, sans rouvrir la carte dessous.
            bool proprietaire =
                CarteAubeliaCommune.EstProprietaireGrandeCarte(5);
            if (proprietaire && !EstOuverte
                && AccessibiliteT5.Appuyee("carte"))
                Ouvrir();
            else if (EstOuverte
                && (AccessibiliteT5.Appuyee("carte")
                    || UiFactory.EscapeFerme()))
                Fermer();
        }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaCarteT5Canvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 45;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var pal = AccessibiliteT5.Palette;
            var win = UiFactory.FramedPanel(canvasGo.transform,
                "CarteEndgameT5", pal.FondProfond,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-760, -480), new Vector2(760, 480), pal.Or);
            UiFactory.ContenirFenetre(win.gameObject, 1520f, 960f);
            _root = win.gameObject;
            UiFactory.BarreTitreFenetre(win.transform);
            _titre = UiFactory.Label(win.transform, "Éveil et contrats — endgame",
                26, AubeliaPalette.GoldBright, new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(56, -62), new Vector2(-80, -18),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.CentrerTitreFenetre(_titre, 112f, 14);
            var fermer = UiFactory.Button(win.transform, "X", 18,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-92, -60),
                new Vector2(-56, -24));
            fermer.onClick.AddListener(Fermer);
            _zone = UiFactory.Rect(win.transform, "Cartes",
                Vector2.zero, Vector2.one, new Vector2(16, 70),
                new Vector2(-16, -68));
            _root.SetActive(false);
        }

        string PointsZone(string zoneId)
        {
            string texte = "";
            foreach (var p in _points)
                if (p.ZoneId == zoneId)
                    texte += (texte.Length > 0 ? " · " : "") + p.Libelle;
            return texte;
        }

        /// <summary>État endgame d'une zone : éveil + contrat.</summary>
        string EtatZone(string zoneId)
        {
            var chaine = _coord.Chaine;
            string texte = "";
            foreach (var q in DefinitionsEndgameT5.Eveil)
                if (q.ZoneId == zoneId)
                    texte += chaine.Terminees.Contains(q.Id)
                        ? "Éveil fait ◆\n"
                        : chaine.Actives.Contains(q.Id)
                            ? "Éveil en cours ▶\n" : "Éveil à faire\n";
            foreach (var q in DefinitionsEndgameT5.Contrats)
                if (q.ZoneId == zoneId)
                {
                    chaine.Repetitions.TryGetValue(q.Id, out var n);
                    texte += chaine.Actives.Contains(q.Id)
                        ? "Contrat en cours ▶"
                        : chaine.Disponible(q)
                            ? "Contrat disponible"
                            : "Contrat verrouillé";
                    if (n > 0) texte += $" (x{n})";
                    texte += "\n";
                }
            return texte.TrimEnd('\n');
        }

        public void Rafraichir()
        {
            if (_coord == null || _root == null) return;
            foreach (var l in _lignes) Destroy(l);
            _lignes.Clear();
            var chaine = _coord.Chaine;
            var eveil = chaine.EveilCourant;
            _titre.text = "Carte du monde — éveil et contrats d'endgame " +
                          $"(éveil {chaine.EveilsTermines}/7, " +
                          (chaine.EveilComplet ? "Éprouvé ouvert"
                                               : "Éprouvé verrouillé") +
                          $", zone : {DefinitionsQuetesT4.NomZone(_coord.T4.ZoneCourante)})";

            var principales = DefinitionsQuetesT4.Principales;
            float largeurCol = 1f / principales.Length;
            for (int i = 0; i < principales.Length; i++)
            {
                var z = principales[i];
                bool couranteZone = _coord.T4.ZoneCourante == z.Id;
                var col = UiFactory.FramedPanel(_zone, "Carte_" + z.Id,
                    AubeliaPalette.Panel,
                    new Vector2(i * largeurCol, 0),
                    new Vector2((i + 1) * largeurCol, 1),
                    new Vector2(4, 68), new Vector2(-4, 0),
                    couranteZone ? AubeliaPalette.GoldBright
                                 : AubeliaPalette.Gold);
                _lignes.Add(col.gameObject);
                UiFactory.Label(col.transform,
                    $"{(couranteZone ? "▶ " : "")}{z.Nom}\n{z.Village}\n" +
                    $"niv. 50 · {z.Element}\n{EtatZone(z.Id)}",
                    18, AubeliaPalette.GoldBright,
                    new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(8, -150), new Vector2(-8, -6),
                    TextAnchor.UpperCenter, FontStyle.Bold);

                string points = PointsZone(z.Id);
                if (points.Length > 0)
                    UiFactory.Label(col.transform, points, 13,
                        AubeliaPalette.Cream, new Vector2(0, 1),
                        new Vector2(1, 1), new Vector2(8, -196),
                        new Vector2(-8, -152), TextAnchor.UpperCenter);

                float yHaut = 0.70f;
                foreach (var b in DefinitionsQuetesT4.Branches)
                {
                    if (b.ParentId != z.Id) continue;
                    bool bCourante = _coord.T4.ZoneCourante == b.Id;
                    var ligne = UiFactory.Panel(col.transform,
                        "Branche_" + b.Id,
                        bCourante ? AubeliaPalette.PanelLight
                                  : AubeliaPalette.Slot,
                        new Vector2(0, yHaut - 0.30f), new Vector2(1, yHaut),
                        new Vector2(6, 2), new Vector2(-6, -2));
                    string bBoss = b.BossNom.Length > 0
                        ? "\nBOSS : " + b.BossNom : "";
                    string bPoints = PointsZone(b.Id);
                    UiFactory.Label(ligne.transform,
                        $"{(bCourante ? "▶ " : "")}{b.Nom}\n{b.Village}\n" +
                        $"{b.Cible} · {EtatZone(b.Id)}" + bBoss +
                        (bPoints.Length > 0 ? "\n" + bPoints : ""),
                        15, AubeliaPalette.Cream,
                        Vector2.zero, Vector2.one,
                        new Vector2(8, 2), new Vector2(-4, -2),
                        TextAnchor.UpperLeft,
                        bCourante ? FontStyle.Bold : FontStyle.Normal);
                    yHaut -= 0.31f;
                }
            }
            var pied = UiFactory.Label(_zone,
                eveil != null
                    ? $"Éveil courant : {eveil.Titre} — {eveil.DonneurNom}, " +
                      $"{eveil.LieuDepart} ({DefinitionsQuetesT4.NomZone(eveil.ZoneId)})"
                    : "Éveil complet : contrats Éprouvé ouverts partout, " +
                      "Sanctuaire des Sept en contrat final.",
                17, AubeliaPalette.Cream, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(24, 36), new Vector2(-24, 64),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            _lignes.Add(pied.gameObject);
            var legende = UiFactory.Label(_zone,
                CarteAubeliaCommune.LegendeGrandeCarteEndgame,
                15, AubeliaPalette.CreamDim, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(24, 6), new Vector2(-24, 34),
                TextAnchor.MiddleCenter);
            _lignes.Add(legende.gameObject);
        }
    }
}
