// Minimap T1 simple : points (joueur, donneur de quête, PNJ fournis par le
// Monde) sur fond image EXISTANTE (AubeliaPerso/sol_herbe, texture peinte
// du projet). Limite nommée extérieure : ce n'est pas une carte peinte
// ville/Abords — la vraie carte peinte + bezel Godot restent au lot Monde
// (voir doc T1). Nord en haut, échelle et centre configurables par zone,
// points hors cadre clampés au bord.
//
// Intérieurs (tranche noms/minimap 2026-12-16, défaut tournée intérieurs :
// fond herbe générique dedans) : quand ZoneId est interieur_*, fond =
// plan peint du vrai intérieur (atlas image généré sur les dispositions
// ConstruireInterieursP2, découpé en Resources/AubeliaCartesInterieur/
// plan_<zone>.png, aucun design par code), nord en haut, murs sur les
// bords du plan, porte sud centrée. Points : joueur (crème cerclé or),
// PNJ présents dans la pièce (or, positions réelles PnjT1.Tous), porte
// de sortie sud (brun-or). Les PointsExternes ville/POI sont ignorés
// dedans (leurs positions extérieures tomberaient au hasard dans la
// pièce). Étiquette propre (« Auberge », pas « interieur auberge »).
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using UnityEngine;
using UnityEngine.UI;

namespace Aubelia.UI.T1
{
    public sealed class PointMinimap
    {
        public string Id, Libelle;
        public Vector3 PositionMonde;
        public Color Couleur;
        public PointMinimap(string id, string libelle, Vector3 pos, Color couleur)
        { Id = id; Libelle = libelle; PositionMonde = pos; Couleur = couleur; }
    }

    public class MinimapT1 : MonoBehaviour
    {
        CoordinateurT1 _coord;
        GameObject _root;
        RectTransform _zonePoints;
        Text _zoneTexte, _legendeTexte, _texteZoom;
        Image _fond;
        Mask _masque;
        GameObject _bezel;
        JoueurT1 _joueurCache;
        float _prochainRafraichissement;
        Sprite _spriteHerbe;
        string _zoneAffichee;
        Dictionary<string, Sprite> _spritesPlans = new();

        // Dimensions réelles des 6 intérieurs Art P2
        // (ConstruireInterieursP2.PoserSocle, mètres, centre 0,0,
        // porte sud centrée) : le plan peint remplit le cadre, la
        // position monde se normalise par ces bornes.
        sealed class PlanInterieur
        {
            public float Largeur, Profondeur;
            public string Libelle, Ressource;
        }
        static readonly Dictionary<string, PlanInterieur> Plans =
            new Dictionary<string, PlanInterieur>
        {
            { "interieur_auberge", new PlanInterieur { Largeur = 18f, Profondeur = 12f, Libelle = "Auberge", Ressource = "plan_auberge" } },
            { "interieur_forge",   new PlanInterieur { Largeur = 16f, Profondeur = 12f, Libelle = "Forge",   Ressource = "plan_forge" } },
            { "interieur_taverne", new PlanInterieur { Largeur = 24f, Profondeur = 14f, Libelle = "Taverne", Ressource = "plan_taverne" } },
            { "interieur_musee",   new PlanInterieur { Largeur = 20f, Profondeur = 12f, Libelle = "Musée",   Ressource = "plan_musee" } },
            { "interieur_mairie",  new PlanInterieur { Largeur = 18f, Profondeur = 12f, Libelle = "Mairie",  Ressource = "plan_mairie" } },
            { "interieur_maison",  new PlanInterieur { Largeur = 14f, Profondeur = 10f, Libelle = "Maison",  Ressource = "plan_maison" } },
        };
        List<GameObject> _points = new();
        public Vector3 CentreMonde = Vector3.zero;
        public float RayonMonde = 62f; // mètres affichés du centre au bord (ville intermédiaire, Pont recalé)
        public List<PointMinimap> PointsExternes = new();

        public void Brancher(CoordinateurT1 coord)
        {
            CarteAubeliaCommune.Enregistrer(1);
            _coord = coord;
            if (_root == null) Construire();
            Rafraichir();
        }
        public void DefinirPoints(IEnumerable<PointMinimap> points)
        {
            // Rechargement de scripts pendant Play : les listes non
            // sérialisées peuvent revenir nulles.
            PointsExternes ??= new List<PointMinimap>();
            PointsExternes.Clear();
            if (points != null) PointsExternes.AddRange(points);
            Rafraichir();
        }

        // Le canvas est un enfant séparé : enabled=false (remplacement
        // T2/T3) doit aussi le masquer, sinon la minimap herbe reste
        // affichée par-dessus les zones suivantes (défaut Mines
        // 2026-12-16 : « Forêt et rivière » verte dans les Mines).
        void OnDisable() { if (_root != null) _root.SetActive(false); }
        // Pas de réaffichage aveugle : l'arbitrage par scène décide
        // (T1 = ville/intérieurs, T2/T3/T4 ailleurs).
        void OnEnable() { }
        void OnDestroy() => CarteAubeliaCommune.Desenregistrer(1);

        void Update()
        {
            // Unity peut recharger les scripts pendant Play (compilation,
            // refresh des assets) sans reconstruire le monde. Le registre
            // statique est alors vide, alors que Brancher ne sera pas rappelé.
            // Réinscrire cette carte avant l'arbitrage évite de masquer
            // définitivement la minimap jusqu'au prochain lancement.
            CarteAubeliaCommune.Enregistrer(1);
            if (_root == null) return;
            bool proprietaire =
                CarteAubeliaCommune.EstProprietaireMinimap(1);
            if (_root.activeSelf != proprietaire)
                _root.SetActive(proprietaire);
            if (!proprietaire) return;
            // 10 Hz : les points étaient recréés à chaque frame.
            if (Time.unscaledTime < _prochainRafraichissement) return;
            _prochainRafraichissement = Time.unscaledTime + 0.1f;
            Rafraichir();
        }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaMinimapT1Canvas", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            CarteAubeliaCommune.ConfigurerEchelleHud(scaler);
            _root = canvasGo;

            var cadre = CarteAubeliaCommune.FondPanneauHud(
                canvasGo.transform, new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-284, -366), new Vector2(-24, -24));
            // Minimap ronde bezel Godot (lot C) ; fond jamais blanc
            // dur : aplat biome, image par-dessus seulement là où le
            // sol est de l'herbe / plan intérieur. En intérieur le
            // masque rond et le bezel se retirent : le plan peint
            // rectangulaire garde ses murs et sa porte sud.
            _fond = CarteAubeliaCommune.CadreMinimapRond(
                cadre.transform, "Fond", out _zonePoints,
                out _texteZoom, out _masque, out _bezel, Rafraichir,
                bandeauBas: 132f);
            _spriteHerbe = SpriteRessource("AubeliaPerso/sol_herbe");
            _fond.sprite = _spriteHerbe;
            _fond.preserveAspect = false;
            _zoneTexte = UiFactory.Label(cadre.transform, "", 17,
                AubeliaPalette.Cream, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(16, 102), new Vector2(-16, 130),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.ContenirUneLigne(_zoneTexte, 12);
            _legendeTexte = UiFactory.Label(cadre.transform,
                CarteAubeliaCommune.LegendeMinimap, 14,
                AubeliaPalette.Cream, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(16, 48), new Vector2(-16, 100),
                TextAnchor.MiddleCenter);
            UiFactory.Contenir(_legendeTexte, 11);
        }

        static Sprite SpriteRessource(string chemin)
        {
            var tex = Resources.Load<Texture2D>(chemin);
            return tex == null ? null : Sprite.Create(tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f));
        }

        // Fond selon la zone, seulement au changement (Rafraichir
        // tourne chaque frame : pas de Sprite.Create par frame).
        void PoserFond(string zone, PlanInterieur plan)
        {
            if (_fond == null) return;
            if (zone == _zoneAffichee) return;
            _zoneAffichee = zone;
            _fond.preserveAspect = plan != null;
            if (plan == null)
            {
                // Fond par biome : herbe teintée aux Abords seulement,
                // aplat pavé/terre en ville (jamais de carré vert
                // générique sur la place, jamais de blanc).
                var biome = CarteAubeliaCommune.FondPourZone(zone);
                _fond.color = biome.Fond;
                _fond.sprite = biome.UtiliserHerbe ? _spriteHerbe : null;
                if (_fond.sprite != null) _fond.color = biome.TeinteHerbe;
                return;
            }
            _fond.color = Color.white; // teinte neutre du plan peint
            _spritesPlans ??= new Dictionary<string, Sprite>();
            if (!_spritesPlans.TryGetValue(plan.Ressource, out var sprite))
            {
                sprite = SpriteRessource(
                    "AubeliaCartesInterieur/" + plan.Ressource);
                _spritesPlans[plan.Ressource] = sprite;
            }
            // Plan absent = repli herbe nommé, jamais cadre vide.
            _fond.sprite = sprite != null ? sprite : _spriteHerbe;
        }

        Vector2 VersCarte(Vector3 monde)
        {
            float rayon = Mathf.Max(1f, RayonMonde
                * CarteAubeliaCommune.FacteurZoomMinimap);
            float x = (monde.x - CentreMonde.x) / rayon;
            float y = (monde.z - CentreMonde.z) / rayon;
            return new Vector2(Mathf.Clamp(x, -0.96f, 0.96f),
                               Mathf.Clamp(y, -0.96f, 0.96f));
        }

        // Position monde -> plan intérieur (-1..1, nord en haut,
        // murs du plan sur les bords du cadre).
        static Vector2 VersPlan(Vector3 monde, PlanInterieur plan)
            => new Vector2(
                Mathf.Clamp(2f * monde.x / plan.Largeur, -0.96f, 0.96f),
                Mathf.Clamp(2f * monde.z / plan.Profondeur, -0.96f, 0.96f));

        void Point(Vector3 monde, Color couleur, string symbole, int taille)
            => PointCarte(VersCarte(monde), couleur, symbole, taille);

        void PointCarte(Vector2 v, Color couleur, string symbole, int taille)
        {
            if (_zonePoints == null) return;
            var p = UiFactory.Panel(_zonePoints, "Point", couleur,
                new Vector2(0.5f + v.x * 0.5f, 0.5f + v.y * 0.5f),
                new Vector2(0.5f + v.x * 0.5f, 0.5f + v.y * 0.5f),
                new Vector2(-taille / 2f, -taille / 2f),
                new Vector2(taille / 2f, taille / 2f));
            p.raycastTarget = false;
            _points ??= new List<GameObject>();
            _points.Add(p.gameObject);
            if (!string.IsNullOrEmpty(symbole))
                UiFactory.Label(p.transform, symbole, 17,
                    AubeliaPalette.PanelDeep,
                    Vector2.zero, Vector2.one, new Vector2(-8, -8), new Vector2(8, 8),
                    TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        // Id de point (id combat « aubergiste ») -> donneur de la
        // quête courante (id quête « pnj_aubergiste », RegistreT1).
        static bool EstDonneurCourant(string pointId, string queteId)
        {
            foreach (var d in RegistreT1.Donneurs(queteId))
                if (d.PnjId == pointId || d.PnjId == "pnj_" + pointId
                    || (pointId == "bram_camp"
                        && d.PnjId == "pnj_bram_forgeron"))
                    return true;
            return false;
        }

        public void Rafraichir()
        {
            if (_coord == null || _root == null) return;
            if (_texteZoom != null && _texteZoom.text
                    != CarteAubeliaCommune.TexteZoomMinimap)
                _texteZoom.text =
                    CarteAubeliaCommune.TexteZoomMinimap;
            if (_joueurCache == null)
                _joueurCache = FindFirstObjectByType<JoueurT1>();
            _points ??= new List<GameObject>();
            PointsExternes ??= new List<PointMinimap>();
            foreach (var p in _points) if (p != null) Destroy(p);
            _points.Clear();
            var j = _coord.Joueur;
            if (j == null || _zoneTexte == null || _legendeTexte == null
                || _fond == null || _zonePoints == null) return;
            // Étiquette selon la POSITION quand le ZoneId n'a pas suivi
            // (tournée QA 2026-12-15 : « auberge » affichée aux Abords,
            // le déclencheur de zone n'ayant pas été traversé après
            // téléportation). Ville z > -60, Abords -60..-150 ; au-delà,
            // le ZoneId du gameplay (forêt, camp, pont) fait foi.
            string zone = j.ZoneId;
            Plans.TryGetValue(zone ?? "", out var plan);
            if (_masque != null) _masque.enabled = plan == null;
            if (_bezel != null) _bezel.SetActive(plan == null);
            if (plan != null)
            {
                // Intérieur : plan peint + points réels de la pièce.
                PoserFond(zone, plan);
                _zoneTexte.text = plan.Libelle;
                _legendeTexte.text =
                    CarteAubeliaCommune.LegendeInterieur;
                // Porte de sortie sud centrée (brun-or).
                PointCarte(VersPlan(
                    new Vector3(0f, 0f, -plan.Profondeur / 2f + 0.5f),
                    plan),
                    new Color(0.62f, 0.45f, 0.24f), "", 12);
                // PNJ présents dans la pièce (or, positions réelles ;
                // hors bornes = PNJ d'une autre zone, ignoré).
                foreach (var pnj in PnjT1.Tous)
                {
                    var pos = pnj.transform.position;
                    if (Mathf.Abs(pos.x) > plan.Largeur / 2f + 0.5f
                        || Mathf.Abs(pos.z) > plan.Profondeur / 2f + 0.5f)
                        continue;
                    PointCarte(VersPlan(pos, plan),
                        AubeliaPalette.GoldBright, "", 11);
                }
                // Joueur : crème cerclé or, par-dessus.
                var vj = VersPlan(new Vector3(j.PosX, j.PosY, j.PosZ), plan);
                PointCarte(vj, AubeliaPalette.Gold, "", 16);
                PointCarte(vj, AubeliaPalette.Cream, "", 11);
                CarteAubeliaCommune.MarqueurJoueurMinimap(
                    _zonePoints, vj,
                    _joueurCache != null ? _joueurCache.transform : null,
                    _points);
                return;
            }
            if (j.PosZ <= -60f && j.PosZ > -150f &&
                (zone == "zone_auberge" || zone == "ville" || zone == "zone_ville"))
                zone = "abords";
            else if (j.PosZ > -60f && zone == "abords")
                zone = "ville";
            PoserFond(zone, null);
            _zoneTexte.text = CarteAubeliaCommune.NomZonePropre(zone);
            _legendeTexte.text = CarteAubeliaCommune.LegendeMinimap;
            // Points réels classés par id : PNJ dorés, donneur courant
            // « ! », portails P, lieux · (avant : carrés identiques).
            var q = _coord.Chaine?.Courante;
            foreach (var pt in PointsExternes)
            {
                if (pt == null) continue;
                bool donneur = q != null && EstDonneurCourant(pt.Id, q.id);
                var genre = CarteAubeliaCommune.ClasserPoint(pt.Id);
                Vector2 positionCarte = VersCarte(pt.PositionMonde);
                bool essentiel = donneur || genre == GenrePointCarte.Pnj
                    || genre == GenrePointCarte.Portail
                    || genre == GenrePointCarte.Boss
                    || genre == GenrePointCarte.Forge
                    || genre == GenrePointCarte.Auberge
                    || genre == GenrePointCarte.Gate;
                // Les POI ordinaires hors du cercle n'étaient pas coupés :
                // ils s'empilaient tous sur le bord de la carte. Garde les
                // repères de quête et services; les autres apparaissent
                // seulement quand ils entrent réellement dans la zone.
                if (!essentiel && positionCarte.sqrMagnitude > 0.88f * 0.88f)
                    continue;
                PointCarte(positionCarte,
                    donneur ? AubeliaPalette.GoldBright
                            : CarteAubeliaCommune.CouleurGenre(genre),
                    donneur ? "!"
                            : CarteAubeliaCommune.SymboleGenre(genre),
                    donneur ? 27 : genre == GenrePointCarte.Pnj ? 18 : 22);
            }
            var posJoueur = new Vector3(j.PosX, j.PosY, j.PosZ);
            Point(posJoueur, AubeliaPalette.Cream, "", 15);
            CarteAubeliaCommune.MarqueurJoueurMinimap(
                _zonePoints, VersCarte(posJoueur),
                _joueurCache != null ? _joueurCache.transform : null,
                _points);
        }
    }
}
