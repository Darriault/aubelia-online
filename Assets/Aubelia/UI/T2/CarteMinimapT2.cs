// Minimap + carte des zones T2. Points RÉELS via API : le lot Monde
// fournit les positions monde (PNJ, donneurs, objectifs, portails, boss)
// par DefinirPoints ; sans points fournis, seuls le joueur et les
// ancrages du registre des zones s'affichent (jamais de point inventé).
// Grande carte style GW2 (Dave 2026-12-17) : terrain PEINT
// (Resources/AubeliaCartes/carte-monde-peinte, genere en image,
// aucun design par code) dans une fenetre WoW obsidienne/or —
// PAS plein ecran (correction Dave). Icones de lieux + etiquettes
// contenues, zoom molette/boutons, deplacement par glisser,
// legende dans le cadre. Nord en haut. Touche M = carte.
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Quetes;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Aubelia.UI.T2
{
    public enum TypePointCarte { Joueur, Donneur, Objectif, Pnj, Portail, Boss }

    /// <summary>Point réel fourni par le Monde (position monde, zone
    /// registre : foret/falaises/crypte/ville/abords).</summary>
    public sealed class PointCarteT2
    {
        public string Id, Libelle, ZoneId;
        public Vector3 PositionMonde;
        public TypePointCarte Type;
        public PointCarteT2(string id, string libelle, string zoneId,
                            Vector3 position, TypePointCarte type)
        {
            Id = id; Libelle = libelle; ZoneId = zoneId;
            PositionMonde = position; Type = type;
        }
    }

    public class CarteMinimapT2 : MonoBehaviour
    {
        CoordinateurT2 _coord;
        GameObject _minimap, _carte, _cadreMinimap;
        RectTransform _zonePoints, _zoneCarte;
        RectTransform _contenuCarte; // terrain peint + icones (zoom/pan)
        Transform _winCarte;
        float _zoomCarte = 1f;
        Vector2 _panCarte;
        bool _glisseCarte;
        Vector2 _glissePrecedent;
        Text _zoneTexte, _texteZoom;
        Image _fond;
        JoueurT1 _joueurCache;
        Sprite _spriteHerbe;
        string _zoneFondAffichee, _cleCarte;
        float _prochainRafraichissement;
        readonly List<GameObject> _points = new List<GameObject>();
        readonly List<GameObject> _noeuds = new List<GameObject>();
        public readonly List<PointCarteT2> Points = new List<PointCarteT2>();
        public float RayonMonde = 60f; // mètres du centre au bord minimap
        public bool CarteOuverte => _carte != null && _carte.activeSelf;

        public void Brancher(CoordinateurT2 coord)
        {
            CarteAubeliaCommune.Enregistrer(2);
            _coord = coord;
            if (_minimap == null) Construire();
            Rafraichir();
        }

        /// <summary>API Monde : remplace les points réels affichés.</summary>
        public void DefinirPoints(IEnumerable<PointCarteT2> points)
        {
            Points.Clear(); Points.AddRange(points);
            _cleCarte = null; // grande carte à reconstruire
            Rafraichir();
        }

        public void AjouterPoint(PointCarteT2 point)
        { Points.Add(point); Rafraichir(); }

        // Le canvas est un enfant séparé : enabled=false (remplacement
        // T3 Mines) doit aussi le masquer, sinon la minimap herbe
        // « Forêt et rivière » reste affichée dans les Mines
        // (défaut tournée T3 2026-12-16).
        // Masquer minimap ET grande carte (avant : la grande carte
        // restait affichée et figée après désactivation).
        void OnDisable()
        {
            if (_minimap != null) _minimap.SetActive(false);
            if (_carte != null) _carte.SetActive(false);
        }
        // Pas de réaffichage aveugle : arbitrage par scène
        // (CarteAubeliaCommune) — T2 = forêt/falaises/crypte en
        // minimap, grande carte ville->crypte en M.
        void OnEnable() { }
        void OnDestroy() => CarteAubeliaCommune.Desenregistrer(2);

        void Update()
        {
            if (_minimap == null) return;
            bool proprietaireMinimap =
                CarteAubeliaCommune.EstProprietaireMinimap(2);
            bool proprietaireCarte =
                CarteAubeliaCommune.EstProprietaireGrandeCarte(2);
            // Minimap et grande carte partagent le même canvas :
            // en ville (minimap T1, grande carte T2), masquer le
            // canvas masquerait aussi la carte M. On masque donc le
            // cadre minimap seul, canvas actif si l'un des deux
            // appartient à T2.
            bool canvasActif = proprietaireMinimap || proprietaireCarte;
            if (_minimap.activeSelf != canvasActif)
                _minimap.SetActive(canvasActif);
            if (_cadreMinimap != null
                && _cadreMinimap.activeSelf != proprietaireMinimap)
                _cadreMinimap.SetActive(proprietaireMinimap);
            if (!proprietaireCarte && CarteOuverte)
                _carte.SetActive(false);
            if (proprietaireCarte && AccessibiliteT5.Appuyee("carte"))
                BasculerCarte();
            if (CarteOuverte && UiFactory.EscapeFerme())
                _carte.SetActive(false);
            if (CarteOuverte) VueCarteInput();
            if (!proprietaireMinimap && !CarteOuverte) return;
            // 10 Hz : points recréés à chaque frame avant.
            if (Time.unscaledTime < _prochainRafraichissement) return;
            _prochainRafraichissement = Time.unscaledTime + 0.1f;
            Rafraichir();
        }

        public void BasculerCarte()
        { _carte.SetActive(!CarteOuverte); Rafraichir(); }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaCarteT2Canvas", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 21;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            CarteAubeliaCommune.ConfigurerEchelleHud(scaler);
            _minimap = canvasGo;

            var cadre = CarteAubeliaCommune.FondPanneauHud(
                canvasGo.transform, new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-284, -366), new Vector2(-24, -24));
            _cadreMinimap = cadre.gameObject;
            // Minimap ronde bezel Godot (lot C) ; fond jamais blanc
            // dur : aplat biome, herbe teintée seulement
            // forêt/falaises/abords (avant : herbe verte partout,
            // y compris Crypte et ville pavée).
            _fond = CarteAubeliaCommune.CadreMinimapRond(
                cadre.transform, "Fond", out _zonePoints,
                out _texteZoom, out _, out _, Rafraichir, bandeauBas: 132f);
            var tex = Resources.Load<Texture2D>("AubeliaPerso/sol_herbe");
            if (tex != null)
                _spriteHerbe = Sprite.Create(tex,
                    new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f));
            _fond.preserveAspect = false;
            _zoneTexte = UiFactory.Label(cadre.transform, "", 17,
                AubeliaPalette.Cream, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(16, 102), new Vector2(-16, 130),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.ContenirUneLigne(_zoneTexte, 12);
            UiFactory.Contenir(UiFactory.Label(cadre.transform,
                CarteAubeliaCommune.LegendeMinimap, 14,
                AubeliaPalette.Cream, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(16, 48), new Vector2(-16, 100),
                TextAnchor.MiddleCenter), 11);

            // Grande carte GW2 dans fenetre WoW obsidienne/or
            // (Dave 2026-12-17, pas plein ecran) : terrain peint
            // masque dans le cadre, titre/legende dans la fenetre.
            // Fenetre WoW, hauteur responsive : marges haut/bas
            // au lieu de 920 px fixes coupes en format large.
            var win = CarteAubeliaCommune.FondPanneauHud(
                canvasGo.transform, new Vector2(0.5f, 0f),
                new Vector2(0.5f, 1f), new Vector2(-750, 16), new Vector2(750, -16)); // fond peint kit Godot (lot C)
            _carte = win.gameObject;
            win.gameObject.AddComponent<FenetreResponsiveT2>()
                .LargeurMax = 1500f;
            _winCarte = win.transform;
            UiFactory.BarreTitreFenetre(win.transform);
            var titreCarte = UiFactory.Label(win.transform,
                "Carte — Ville · Abords · Forêt · Falaises · Crypte (M)",
                25, AubeliaPalette.GoldBright, new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(56, -62), new Vector2(-80, -18),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.CentrerTitreFenetre(titreCarte, 80f, 17);
            var fermer = UiFactory.Button(win.transform, "X", 18,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-92, -60),
                new Vector2(-56, -24));
            fermer.onClick.AddListener(() => _carte.SetActive(false));
            // Viewport terrain : masque rectangulaire dans le
            // cadre (titre haut, legende bas), rien ne deborde.
            _zoneCarte = UiFactory.Rect(win.transform, "TerrainCarte",
                Vector2.zero, Vector2.one, new Vector2(36, 104),
                new Vector2(-36, -82));
            _zoneCarte.gameObject.AddComponent<RectMask2D>();
            var fondTerrain = UiFactory.Panel(_zoneCarte, "TerrainPeint",
                Color.white, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            fondTerrain.raycastTarget = false;
            var texTerrain = Resources.Load<Texture2D>(
                "AubeliaCartes/carte-monde-peinte");
            if (texTerrain != null)
                fondTerrain.sprite = Sprite.Create(texTerrain,
                    new Rect(0, 0, texTerrain.width, texTerrain.height),
                    new Vector2(0.5f, 0.5f));
            else fondTerrain.color = AubeliaPalette.Slot;
            fondTerrain.preserveAspect = false;
            _contenuCarte = fondTerrain.rectTransform;
            // Boutons zoom +/- dans le cadre, bas-droite du terrain.
            var zoomPlus = UiFactory.Button(win.transform, "+", 22,
                new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-104, 116), new Vector2(-48, 164));
            zoomPlus.onClick.AddListener(() => ZoomerCarte(1.25f));
            var zoomMoins = UiFactory.Button(win.transform, "−", 22,
                new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-168, 116), new Vector2(-112, 164));
            zoomMoins.onClick.AddListener(() => ZoomerCarte(0.8f));
            _carte.SetActive(false);
        }

        static Color Couleur(TypePointCarte type) => type switch
        {
            TypePointCarte.Donneur => AubeliaPalette.GoldBright,
            TypePointCarte.Objectif =>
                CarteAubeliaCommune.CouleurObjectif,
            TypePointCarte.Boss => CarteAubeliaCommune.CouleurBoss,
            TypePointCarte.Portail => AubeliaPalette.CreamDim,
            _ => AubeliaPalette.Gold, // PNJ : point doré
        };
        static string Symbole(TypePointCarte type) => type switch
        {
            TypePointCarte.Donneur => "!",
            TypePointCarte.Objectif => "?",
            TypePointCarte.Boss => "B",
            TypePointCarte.Portail => "P",
            _ => "",
        };

        Vector2 VersMinimap(Vector3 monde, Vector3 centre)
        {
            float rayon = Mathf.Max(1f, RayonMonde
                * CarteAubeliaCommune.FacteurZoomMinimap);
            float x = (monde.x - centre.x) / rayon;
            float y = (monde.z - centre.z) / rayon;
            return new Vector2(Mathf.Clamp(x, -0.96f, 0.96f),
                               Mathf.Clamp(y, -0.96f, 0.96f));
        }

        void PointMinimap(Vector3 monde, Vector3 centre, Color couleur,
                          string symbole, int taille)
        {
            var v = VersMinimap(monde, centre);
            var p = UiFactory.Panel(_zonePoints, "Point", couleur,
                new Vector2(0.5f + v.x * 0.5f, 0.5f + v.y * 0.5f),
                new Vector2(0.5f + v.x * 0.5f, 0.5f + v.y * 0.5f),
                new Vector2(-taille / 2f, -taille / 2f),
                new Vector2(taille / 2f, taille / 2f));
            p.raycastTarget = false;
            _points.Add(p.gameObject);
            if (!string.IsNullOrEmpty(symbole))
                UiFactory.Label(p.transform, symbole, 17,
                    AubeliaPalette.PanelDeep, Vector2.zero, Vector2.one,
                    new Vector2(-8, -8), new Vector2(8, 8),
                    TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        public void Rafraichir()
        {
            if (_coord == null || _minimap == null) return;
            foreach (var p in _points) Destroy(p);
            _points.Clear();
            var j = _coord.Joueur;
            string zoneJoueur = DefinitionsQuetesT2.NormaliserZone(j.ZoneId);
            _zoneTexte.text = CarteAubeliaCommune.NomZonePropre(zoneJoueur);
            if (zoneJoueur != _zoneFondAffichee && _fond != null)
            {
                _zoneFondAffichee = zoneJoueur;
                var biome = CarteAubeliaCommune.FondPourZone(zoneJoueur);
                _fond.color = biome.Fond;
                _fond.sprite = biome.UtiliserHerbe ? _spriteHerbe : null;
                if (_fond.sprite != null) _fond.color = biome.TeinteHerbe;
            }
            var centre = new Vector3(j.PosX, j.PosY, j.PosZ);
            string donneurCourant = _coord.Chaine.HistoireCourante?.DonneurId;
            foreach (var pt in Points)
            {
                if (DefinitionsQuetesT2.NormaliserZone(pt.ZoneId) != zoneJoueur)
                    continue;
                var type = pt.Id == donneurCourant
                    ? TypePointCarte.Donneur : pt.Type;
                // Les POI réels arrivaient tous en « ? » rouge
                // (PointInteret -> Objectif) : classer par id
                // (forge F, auberge A, gate ◆, portail P, lieu ·).
                var genre = CarteAubeliaCommune.ClasserPoint(pt.Id);
                bool poi = type == TypePointCarte.Objectif
                    && genre != GenrePointCarte.Pnj;
                PointMinimap(pt.PositionMonde, centre,
                    poi ? CarteAubeliaCommune.CouleurGenre(genre)
                        : Couleur(type),
                    poi ? CarteAubeliaCommune.SymboleGenre(genre)
                        : Symbole(type),
                    type == TypePointCarte.Donneur ? 25
                        : type == TypePointCarte.Pnj ? 15 : 21);
            }
            if (_texteZoom != null && _texteZoom.text
                    != CarteAubeliaCommune.TexteZoomMinimap)
                _texteZoom.text =
                    CarteAubeliaCommune.TexteZoomMinimap;
            if (_joueurCache == null)
                _joueurCache = FindFirstObjectByType<JoueurT1>();
            PointMinimap(centre, centre, AubeliaPalette.Cream, "", 15);
            CarteAubeliaCommune.MarqueurJoueurMinimap(
                _zonePoints, Vector2.zero,
                _joueurCache != null ? _joueurCache.transform : null,
                _points);
            if (CarteOuverte) RafraichirCarte(zoneJoueur);
        }

        // Positions schéma des zones (lisibilité, pas une carte peinte).
        static Vector2 PositionNoeud(string zoneId) => zoneId switch
        {
            // Positions sur le terrain peint (village bas-gauche,
            // champs bas-centre, foret/riviere centre, falaises
            // haut, crypte droite).
            "ville" => new Vector2(0.14f, 0.30f),
            "abords" => new Vector2(0.44f, 0.20f),
            "foret" => new Vector2(0.40f, 0.60f),
            "falaises" => new Vector2(0.68f, 0.86f),
            "crypte" => new Vector2(0.86f, 0.54f),
            _ => new Vector2(0.5f, 0.5f),
        };

        // Zoom molette/boutons (1x..3x) + deplacement par glisser,
        // bornes : le terrain couvre toujours le viewport, aucun
        // vide ni debordement hors cadre (Dave 2026-12-17).
        void ZoomerCarte(float facteur)
        {
            _zoomCarte = Mathf.Clamp(_zoomCarte * facteur, 1f, 3f);
            AppliquerVueCarte();
        }

        void VueCarteInput()
        {
            var souris = Mouse.current;
            if (souris == null) return;
            float molette = souris.scroll.ReadValue().y;
            if (Mathf.Abs(molette) > 0.01f)
                ZoomerCarte(molette > 0 ? 1.12f : 0.89f);
            Vector2 pos = souris.position.ReadValue();
            if (souris.leftButton.wasPressedThisFrame)
            { _glisseCarte = true; _glissePrecedent = pos; }
            if (souris.leftButton.wasReleasedThisFrame)
                _glisseCarte = false;
            if (_glisseCarte && souris.leftButton.isPressed)
            {
                // Delta ecran -> canvas (reference 1920x1080).
                float echelle = 1920f / Mathf.Max(1, Screen.width);
                _panCarte += (pos - _glissePrecedent) * echelle;
                _glissePrecedent = pos;
                AppliquerVueCarte();
            }
        }

        void AppliquerVueCarte()
        {
            if (_contenuCarte == null || _zoneCarte == null) return;
            Vector2 vue = _zoneCarte.rect.size;
            if (vue.x < 10f) vue = new Vector2(1428f, 752f);
            Vector2 taille = vue * _zoomCarte;
            Vector2 maxPan = (taille - vue) * 0.5f;
            _panCarte = new Vector2(
                Mathf.Clamp(_panCarte.x, -maxPan.x, maxPan.x),
                Mathf.Clamp(_panCarte.y, -maxPan.y, maxPan.y));
            _contenuCarte.anchorMin = _contenuCarte.anchorMax =
                new Vector2(0.5f, 0.5f);
            _contenuCarte.sizeDelta = taille;
            _contenuCarte.anchoredPosition = _panCarte;
            // Icones/etiquettes en px fixes dans le contenu :
            // taille ecran constante au zoom (GW2), positions
            // suivent le terrain par leurs ancres fractionnaires.
        }

        void RafraichirCarte(string zoneJoueur)
        {
            string cle = zoneJoueur + "|" + Points.Count + "|"
                + _coord.ZonesVisitees.Count;
            if (cle == _cleCarte && _noeuds.Count > 0)
            { AppliquerVueCarte(); return; }
            _cleCarte = cle;
            foreach (var n in _noeuds) Destroy(n);
            _noeuds.Clear();
            foreach (var zoneId in new[] { "ville", "abords", "foret",
                                           "falaises", "crypte" })
            {
                var zone = RegistreZonesAubelia.ParId(zoneId);
                if (zone == null) continue;
                var pos = PositionNoeud(zoneId);
                bool actuelle = zoneId == zoneJoueur;
                bool visitee = _coord.ZonesVisitees.Contains(zoneId);
                int pointsZone = 0;
                foreach (var pt in Points)
                    if (DefinitionsQuetesT2.NormaliserZone(pt.ZoneId) == zoneId)
                        pointsZone++;
                string gates = "";
                foreach (var sortie in zone.Sorties)
                {
                    if (string.IsNullOrEmpty(sortie.Gate)) continue;
                    // Gate lisible, jamais l'id technique.
                    string gate = sortie.Gate.Contains(":")
                        ? sortie.Gate.Substring(
                              sortie.Gate.IndexOf(':') + 1)
                            .Replace('_', ' ')
                        : sortie.Gate;
                    gates += "\n◆ vers "
                        + CarteAubeliaCommune.NomZonePropre(
                              sortie.ZoneCible)
                        + " (" + gate + ")";
                }
                // Icone de lieu GW2 : medaillon peint + etiquette
                // contenue sous l'icone, sur le terrain.
                var icone = UiFactory.Panel(_contenuCarte,
                    "Icone_" + zoneId, Color.white, pos, pos,
                    new Vector2(-22, -4), new Vector2(22, 40));
                icone.raycastTarget = false;
                if (!UiFactory.HabillerPeint(icone, "portrait_ring",
                        Vector4.zero,
                        actuelle ? AubeliaPalette.GoldBright
                                 : Color.white))
                    icone.color = actuelle
                        ? AubeliaPalette.GoldBright : AubeliaPalette.Gold;
                _noeuds.Add(icone.gameObject);
                var etiquette = UiFactory.FramedPanel(_contenuCarte,
                    "Etiquette_" + zoneId,
                    new Color(AubeliaPalette.PanelDeep.r,
                        AubeliaPalette.PanelDeep.g,
                        AubeliaPalette.PanelDeep.b, 0.72f),
                    pos, pos, new Vector2(-92, -62),
                    new Vector2(92, -10),
                    actuelle ? AubeliaPalette.GoldBright
                             : AubeliaPalette.Border);
                etiquette.raycastTarget = false;
                _noeuds.Add(etiquette.gameObject);
                var texte = UiFactory.Label(etiquette.transform,
                    $"{(actuelle ? "◆ " : "")}{zone.Nom}\n" +
                    $"Niv. {zone.NiveauMin}-{zone.NiveauMax}" +
                    (visitee ? " · visitée" : "") +
                    $" · {pointsZone} points" + gates,
                    13, visitee || actuelle ? AubeliaPalette.Cream
                                            : AubeliaPalette.CreamDim,
                    Vector2.zero, Vector2.one, new Vector2(10, 4),
                    new Vector2(-10, -4), TextAnchor.MiddleCenter,
                    FontStyle.Bold);
                UiFactory.Contenir(texte, 10);
                if (actuelle)
                {
                    var toi = UiFactory.Label(_contenuCarte, "▼ Toi",
                        17, AubeliaPalette.GoldBright, pos, pos,
                        new Vector2(-50, 48), new Vector2(50, 78),
                        TextAnchor.MiddleCenter, FontStyle.Bold);
                    toi.raycastTarget = false;
                    _noeuds.Add(toi.gameObject);
                }
            }
            // Legende + route DANS la fenetre, sous le terrain.
            var route = UiFactory.Label(_winCarte,
                "Ville → Abords → Forêt → Falaises (gate araignée) · " +
                "Forêt → Crypte (clé de brume) · raccourci Forêt → Ville" +
                " · molette : zoom · glisser : déplacer",
                15, AubeliaPalette.Cream, new Vector2(0, 0),
                new Vector2(1, 0), new Vector2(36, 58),
                new Vector2(-36, 94), TextAnchor.MiddleCenter,
                FontStyle.Bold);
            UiFactory.Contenir(route, 12);
            _noeuds.Add(route.gameObject);
            var legende = UiFactory.Label(_winCarte,
                CarteAubeliaCommune.LegendeGrandeCarte,
                14, AubeliaPalette.CreamDim, new Vector2(0, 0),
                new Vector2(1, 0), new Vector2(36, 18),
                new Vector2(-36, 54), TextAnchor.MiddleCenter);
            UiFactory.Contenir(legende, 11);
            _noeuds.Add(legende.gameObject);
            AppliquerVueCarte();
        }
    }
}
