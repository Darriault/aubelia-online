// Carte du monde T4 — schéma étiqueté du monde élémentaire 6 + 12
// (chaîne hiver→foret→braise→brume→pierre→coeur en colonnes, branches
// farm/boss/puzzle/donjon sous leur carte parente, villages/camps,
// gates par accordage, niveaux, carte courante/débloquée/verrouillée,
// quête histoire courante). Remplace la carte des Mines T3 (M). Pas de
// carte peinte du monde en Resources : schéma honnête étiqueté, points
// réels via API DefinirPoints (positions Monde), aucun design par code
// (palette obsidienne/or contraste doux existante).
//
// Minimap élémentaire (tranche PNJ/minimap 2026-12-16) : la tournée
// T4 montrait les 18 cartes sans aucune minimap — AssembleurT4
// désactive CarteMinesT3 (minimap Mines incluse) et la T4 n'en avait
// pas. Même patron que la minimap Mines T3 : même emprise haut-droit,
// fond charbon chaud teinté par l'élément de la carte (jamais de vert
// générique : eau bleu-gris froid, feu brun-rouge, ombre violet-gris,
// terre ocre-brun, nature brun-vert sombre, lumière doré-brun), titre
// = nom de la carte, village/camp en haut, points utiles réels lus sur
// les ancrages Monde en scène (PNJ !, portails P, boss B, gate ◆,
// forge F, auberge A, plaza ·), joueur centré crème. Visible
// seulement en scène carte T4 (T4*) : ailleurs les minimaps
// T1/T2/T3 gardent la main.
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T4Quetes;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T4;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.UI.T5;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Aubelia.UI.T4
{
    public enum TypePointMondeT4 { Donneur, Objectif, Boss, Village, Recolte, Gate }

    public sealed class PointMondeT4
    {
        public string Id, Libelle, ZoneId;
        public TypePointMondeT4 Type;
    }

    public class CarteMondeT4 : MonoBehaviour
    {
        CoordinateurT4 _coord;
        GameObject _root;
        RectTransform _zone;
        Text _titre;
        readonly List<GameObject> _lignes = new List<GameObject>();
        readonly List<PointMondeT4> _points = new List<PointMondeT4>();

        // Minimap élémentaire (même emprise que les minimaps T2/T3).
        GameObject _minimap;
        RectTransform _zoneMinimap;
        Image _fondMinimap;
        Text _titreMinimap, _villageMinimap, _texteZoom;
        readonly List<GameObject> _pointsMinimap = new List<GameObject>();
        PointAncrageMonde[] _ancragesMinimap; // cache scène
        string _sceneAncrages; // invalider le cache au changement de scène
        JoueurT1 _joueur;
        CarteEndgameT5 _endgame;
        float _prochainRafraichissementMinimap;
        public float RayonMondeMinimap = 60f; // m du centre au bord

        public bool EstOuverte => _root != null && _root.activeSelf;

        public void Brancher(CoordinateurT4 coord)
        {
            CarteAubeliaCommune.Enregistrer(4);
            _coord = coord;
            if (_root == null) Construire();
            _coord.EtatChange += () => { if (EstOuverte) Rafraichir(); };
            Rafraichir();
        }

        /// <summary>Points réels posés par le Monde (donneur, objectifs,
        /// boss, villages, nœuds de récolte, gates) par zone.</summary>
        public void DefinirPoints(IEnumerable<PointMondeT4> points)
        {
            _points.Clear();
            if (points != null) _points.AddRange(points);
            if (EstOuverte) Rafraichir();
        }

        public void Ouvrir() { _root.SetActive(true); Rafraichir(); }
        public void Fermer() { if (_root != null) _root.SetActive(false); }
        public void Basculer() { if (EstOuverte) Fermer(); else Ouvrir(); }

        // Canvas enfants séparés : enabled=false masque carte +
        // minimap, même correctif que T1/T2/T3.
        void OnDisable()
        {
            if (_root != null) _root.SetActive(false);
            if (_minimap != null) _minimap.SetActive(false);
        }
        // Pas de réaffichage aveugle : arbitrage par scène
        // (minimap T4 en élémentaire même si T5 est posée ; M =
        // carte zone/monde T4, QA 2026-12-17, éveil/contrats T5
        // par le bouton dédié de cette fenêtre).
        void OnEnable() { }
        void OnDestroy() => CarteAubeliaCommune.Desenregistrer(4);

        // Carte T4 de la scène active (18 scènes T4*), null ailleurs.
        static ZoneElementaireMondeT4 CarteScene()
        {
            string scene = SceneManager.GetActiveScene().name;
            foreach (var carte in DonneesMondeT4.Toutes)
                if (carte.Scene == scene) return carte;
            return null;
        }

        void Update()
        {
            if (_root == null) return;
            bool proprietaireCarte =
                CarteAubeliaCommune.EstProprietaireGrandeCarte(4);
            if (!proprietaireCarte && EstOuverte) Fermer();
            if (_endgame == null)
                _endgame = FindFirstObjectByType<CarteEndgameT5>();
            bool endgameOuvert = _endgame != null && _endgame.EstOuverte;
            if (proprietaireCarte && !endgameOuvert
                && AccessibiliteT5.Appuyee("carte"))
                Basculer();
            if (EstOuverte && UiFactory.EscapeFerme()) Fermer();
            if (_minimap != null
                && Time.unscaledTime >= _prochainRafraichissementMinimap)
            {
                _prochainRafraichissementMinimap =
                    Time.unscaledTime + 0.2f;
                RafraichirMinimap();
            }
        }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaCarteMondeT4Canvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 43;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            CarteAubeliaCommune.ConfigurerEchelleHud(scaler);

            // Hauteur 840 (QA interface 2026-12-17 : 960 coupait
            // titre et legende en Game view reduite 1622x667,
            // echelle ~0,72 -> 693 px > 667 ; 840 -> 607 px).
            var win = CarteAubeliaCommune.FondPanneauHud(
                canvasGo.transform, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-760, -420), new Vector2(760, 420)); // fond peint kit Godot (lot C)
            // Échelle interface 1,30 : canvas ~1477x831, la fenêtre
            // fixe 1520x840 sortait de l'écran des deux côtés.
            UiFactory.ContenirFenetre(win.gameObject, 1520f, 840f);
            _root = win.gameObject;
            UiFactory.BarreTitreFenetre(win.transform);
            _titre = UiFactory.Label(win.transform, "Carte du monde (M)",
                30, AubeliaPalette.GoldBright, new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(56, -62), new Vector2(-80, -18),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.CentrerTitreFenetre(_titre, 80f, 16);
            var fermer = UiFactory.Button(win.transform, "X", 18,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-92, -60),
                new Vector2(-56, -24));
            fermer.onClick.AddListener(Fermer);
            // Éveil/contrats T5 : page secondaire explicite, M reste
            // la carte (QA Play 2026-12-17).
            var btnEndgame = UiFactory.Button(win.transform,
                "Éveil / contrats ›", 17,
                new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-284, -52), new Vector2(-76, -10));
            btnEndgame.onClick.AddListener(() =>
            {
                if (_endgame == null)
                    _endgame = FindFirstObjectByType<CarteEndgameT5>();
                if (_endgame != null) { Fermer(); _endgame.Ouvrir(); }
            });
            _zone = UiFactory.Rect(win.transform, "Cartes",
                Vector2.zero, Vector2.one, new Vector2(16, 70),
                new Vector2(-16, -68));
            _root.SetActive(false);
            ConstruireMinimap();
        }

        void ConstruireMinimap()
        {
            var canvasGo = new GameObject("AubeliaMinimapT4Canvas",
                typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 22; // au-dessus des minimaps T1/T2/T3
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            CarteAubeliaCommune.ConfigurerEchelleHud(scaler);
            _minimap = canvasGo;

            var cadre = CarteAubeliaCommune.FondPanneauHud(
                canvasGo.transform, new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-284, -366), new Vector2(-24, -24));
            // Minimap ronde bezel Godot (lot C). Fond élémentaire :
            // charbon chaud de la palette, teinté par l'élément de
            // la carte au rafraîchissement. Aucune image d'herbe.
            _fondMinimap = CarteAubeliaCommune.CadreMinimapRond(
                cadre.transform, "FondElementaire", out _zoneMinimap,
                out _texteZoom, out _, out _, RafraichirMinimap, bandeauBas: 132f);
            _villageMinimap = UiFactory.Label(cadre.transform, "", 14,
                AubeliaPalette.GoldBright, new Vector2(0, 1),
                new Vector2(0.62f, 1), new Vector2(10, -26),
                new Vector2(0, -4), TextAnchor.MiddleLeft,
                FontStyle.Bold);
            _villageMinimap.verticalOverflow =
                VerticalWrapMode.Truncate;
            _titreMinimap = UiFactory.Label(cadre.transform, "", 17,
                AubeliaPalette.Cream, new Vector2(0, 0),
                new Vector2(1, 0), new Vector2(16, 102),
                new Vector2(-16, 130), TextAnchor.MiddleCenter,
                FontStyle.Bold);
            UiFactory.ContenirUneLigne(_titreMinimap, 12);
            UiFactory.Contenir(UiFactory.Label(cadre.transform,
                CarteAubeliaCommune.LegendeMinimap, 14,
                AubeliaPalette.Cream, new Vector2(0, 0),
                new Vector2(1, 0), new Vector2(16, 48),
                new Vector2(-16, 100), TextAnchor.MiddleCenter), 11);
            _minimap.SetActive(CarteScene() != null);
        }

        // Teinte de fond par élément (recoloration douce du charbon
        // chaud, cohérente avec le sol de la carte, jamais de vert
        // générique ni de blanc dur).
        static Color TeinteElement(string element) => element switch
        {
            "eau" => AubeliaPalette.Hex("5A6B74"),     // bleu-gris froid
            "nature" => AubeliaPalette.Hex("55624A"),  // brun-vert sombre
            "feu" => AubeliaPalette.Hex("6B4A3A"),     // brun-rouge braise
            "ombre" => AubeliaPalette.Hex("5A5266"),   // violet-gris brume
            "terre" => AubeliaPalette.Hex("66583F"),   // ocre-brun pierre
            "lumiere" => AubeliaPalette.Hex("6B5E40"), // doré-brun sanctuaire
            _ => AubeliaPalette.Hex("5C554B"),
        };

        void PointMinimap(Vector3 monde, Vector3 centre, Color couleur,
                          string symbole, int taille)
        {
            float rayon = Mathf.Max(1f, RayonMondeMinimap
                * CarteAubeliaCommune.FacteurZoomMinimap);
            float x = Mathf.Clamp((monde.x - centre.x) / rayon,
                                  -0.96f, 0.96f);
            float y = Mathf.Clamp((monde.z - centre.z) / rayon,
                                  -0.96f, 0.96f);
            var p = UiFactory.Panel(_zoneMinimap, "PointMinimap", couleur,
                new Vector2(0.5f + x * 0.5f, 0.5f + y * 0.5f),
                new Vector2(0.5f + x * 0.5f, 0.5f + y * 0.5f),
                new Vector2(-taille / 2f, -taille / 2f),
                new Vector2(taille / 2f, taille / 2f));
            p.raycastTarget = false;
            _pointsMinimap.Add(p.gameObject);
            if (!string.IsNullOrEmpty(symbole))
                UiFactory.Label(p.transform, symbole, 20,
                    AubeliaPalette.PanelDeep, Vector2.zero, Vector2.one,
                    new Vector2(-12, -12), new Vector2(12, 12),
                    TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Contenir(_titreMinimap, 12);
        }

        public void RafraichirMinimap()
        {
            if (_minimap == null) return;
            var carte = CarteScene();
            bool enCarteT4 = carte != null
                && CarteAubeliaCommune.EstProprietaireMinimap(4);
            if (_minimap.activeSelf != enCarteT4)
                _minimap.SetActive(enCarteT4);
            if (!enCarteT4) return;
            if (_joueur == null)
                _joueur = FindFirstObjectByType<JoueurT1>();
            if (_joueur == null) return;
            Vector3 centre = _joueur.transform.position;
            _fondMinimap.color = TeinteElement(carte.Element);
            _villageMinimap.text = "";
            _titreMinimap.text = carte.Nom + " — " + carte.Village;

            foreach (var p in _pointsMinimap) Destroy(p);
            _pointsMinimap.Clear();
            // Points utiles réels de la carte, lus sur les ancrages
            // Monde en scène (jamais de point inventé) : donneurs et
            // habitants !, portails P, boss B, gate ◆, forge F,
            // auberge A, place ·. Spawns/packs/récolte : pas de bruit.
            // Cache par scène : sans invalidation, minimap vide
            // après transition vers une autre carte élémentaire.
            string scene = CarteAubeliaCommune.SceneActuelle;
            if (_ancragesMinimap == null || _sceneAncrages != scene)
            {
                _sceneAncrages = scene;
                _ancragesMinimap = FindObjectsByType<PointAncrageMonde>(
                    FindObjectsSortMode.None);
            }
            // Classification partagée scène/données. QA 2026-12-17 :
            // minimap presque vide (un point) — si la scène n'expose
            // aucun ancrage de la zone (builders successifs), repli
            // sur les ancrages de données de la carte, mêmes
            // positions réelles que le builder pose.
            int poses = 0;
            void Poser(string nom, TypeAncrage type, Vector3 pos)
            {
                // Points grossis (QA interface 2026-12-17 : 13-25
                // unites ref = 9-18 px a ~0,72 d'echelle, illisibles).
                Color couleur; string symbole; int taille = 27;
                if (type == TypeAncrage.Pnj)
                { couleur = AubeliaPalette.GoldBright; symbole = "!"; taille = 31; }
                else if (type == TypeAncrage.Boss)
                { couleur = AubeliaPalette.Hex("C9A6E0"); symbole = "B"; taille = 32; }
                else if (type == TypeAncrage.Portail)
                { couleur = AubeliaPalette.Cream; symbole = "P"; }
                else if (type == TypeAncrage.Monstre)
                { couleur = CarteAubeliaCommune.CouleurObjectif; symbole = ""; taille = 19; }
                else if (nom.StartsWith("poi_gate_"))
                { couleur = AubeliaPalette.GoldBright; symbole = "◆"; taille = 31; }
                else if (nom == "poi_forge_accordage")
                { couleur = AubeliaPalette.Hex("E8B878"); symbole = "F"; }
                else if (nom == "poi_auberge")
                { couleur = AubeliaPalette.Done; symbole = "A"; }
                else if (nom == "poi_plaza" || nom == "poi_fontaine")
                { couleur = AubeliaPalette.Cream; symbole = "·"; taille = 22; }
                else if (nom.StartsWith("poi_recolte"))
                { couleur = AubeliaPalette.Done; symbole = ""; taille = 19; }
                else return;
                PointMinimap(pos, centre, couleur, symbole, taille);
                poses++;
            }
            foreach (var a in _ancragesMinimap)
            {
                if (a == null || a.ZoneId != carte.ZoneId) continue;
                Poser(a.Nom, a.Type, a.transform.position);
            }
            if (poses == 0 && carte.Ancrages != null)
                foreach (var a in carte.Ancrages)
                    Poser(a.Nom, a.Type, a.Position);
            if (_texteZoom != null && _texteZoom.text
                    != CarteAubeliaCommune.TexteZoomMinimap)
                _texteZoom.text =
                    CarteAubeliaCommune.TexteZoomMinimap;
            PointMinimap(centre, centre, AubeliaPalette.Cream, "", 20);
            CarteAubeliaCommune.MarqueurJoueurMinimap(
                _zoneMinimap, Vector2.zero,
                _joueur != null ? _joueur.transform : null,
                _pointsMinimap);
        }

        string PointsZone(string zoneId)
        {
            string texte = "";
            foreach (var p in _points)
                if (p.ZoneId == zoneId)
                    texte += (texte.Length > 0 ? " · " : "") + p.Libelle;
            return texte;
        }

        // Nom lisible d'un ancrage pour la grande carte de zone.
        static string NomPointCarte(string nom)
        {
            if (nom == "poi_auberge") return "Auberge";
            if (nom == "poi_forge_accordage") return "Forge d'accordage";
            if (nom == "poi_plaza") return "Place";
            if (nom == "poi_fontaine") return "Fontaine";
            if (nom.StartsWith("poi_gate_")) return "Gate";
            if (nom.StartsWith("portail_"))
                return "Portail " + nom.Substring(8).Replace('_', ' ');
            if (nom.StartsWith("pnj_"))
                return nom.Substring(4).Replace('_', ' ');
            if (nom.StartsWith("boss_")) return "Boss";
            return nom.Replace('_', ' ');
        }

        public void Rafraichir()
        {
            if (_coord == null || _root == null) return;
            foreach (var l in _lignes) Destroy(l);
            _lignes.Clear();
            var chaine = _coord.Chaine;
            var courante = chaine.HistoireCourante;
            var carte = DonneesMondeT4.ParId(_coord.ZoneCourante)
                        ?? CarteScene();
            _titre.text = "Carte — " +
                (carte != null ? carte.Nom + " (" + carte.Village + ")"
                               : DefinitionsQuetesT4.NomZone(_coord.ZoneCourante)) +
                $"  ·  monde élémentaire {chaine.CartesDebloquees().Count}/6";

            // ---- Gauche : carte de la zone courante (QA 2026-12-17 :
            // M doit montrer où l'on est, points réels étiquetés,
            // nord en haut, pas un tableau de contrats). ----
            var panneauZone = UiFactory.FramedPanel(_zone, "ZoneCourante",
                carte != null ? TeinteElement(carte.Element)
                              : AubeliaPalette.PanelDeep,
                new Vector2(0, 0), new Vector2(0.60f, 1),
                new Vector2(0, 66), new Vector2(-8, 0),
                CarteAubeliaCommune.BordCarte);
            _lignes.Add(panneauZone.gameObject);
            if (carte != null)
            {
                UiFactory.Label(panneauZone.transform,
                    carte.Nom + " — " + carte.Village +
                    "   ·   nord ↑", 22, AubeliaPalette.Cream,
                    new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(16, -44), new Vector2(-16, -8),
                    TextAnchor.MiddleLeft, FontStyle.Bold);
                float largeur = Mathf.Max(40f, carte.Largeur);
                // Échelle uniforme (même m/px en X et Z) : le panneau
                // fait ~885x636 dans la fenêtre 1520x840.
                float ratio = 885f / 636f;
                Vector2 VersZone(float x, float z) => new Vector2(
                    0.5f + x / largeur * 0.92f,
                    0.46f + z / largeur * 0.92f * ratio);
                // Place du village (donnée PlazaCentre/Taille).
                if (carte.PlazaTaille.x > 0f)
                {
                    var a = VersZone(carte.PlazaCentre.x
                                     - carte.PlazaTaille.x / 2f,
                                     carte.PlazaCentre.y
                                     - carte.PlazaTaille.y / 2f);
                    var b = VersZone(carte.PlazaCentre.x
                                     + carte.PlazaTaille.x / 2f,
                                     carte.PlazaCentre.y
                                     + carte.PlazaTaille.y / 2f);
                    var place = UiFactory.Panel(panneauZone.transform,
                        "Place", new Color(0.85f, 0.78f, 0.62f, 0.35f),
                        a, b, Vector2.zero, Vector2.zero);
                    place.raycastTarget = false;
                }
                void PointZone(string nom, TypeAncrage type, Vector3 pos)
                {
                    // Points grossis + contour brun doux ci-dessous
                    // (QA interface 2026-12-17 : 15-28 unites ref =
                    // 11-20 px a ~0,72 d'echelle, points perdus sur
                    // le fond ; 22-38 = 16-27 px, lisibles aussi en
                    // 1920x1080 sans ecraser le cluster village).
                    Color couleur; string symbole; int taille = 33;
                    if (type == TypeAncrage.Pnj)
                    { couleur = AubeliaPalette.GoldBright; symbole = "!"; taille = 37; }
                    else if (type == TypeAncrage.Boss)
                    { couleur = AubeliaPalette.Hex("C9A6E0"); symbole = "B"; taille = 38; }
                    else if (type == TypeAncrage.Portail)
                    { couleur = AubeliaPalette.Cream; symbole = "P"; }
                    else if (type == TypeAncrage.Monstre)
                    { couleur = CarteAubeliaCommune.CouleurObjectif; symbole = ""; taille = 22; }
                    else if (nom.StartsWith("poi_gate_"))
                    { couleur = AubeliaPalette.GoldBright; symbole = "◆"; taille = 37; }
                    else if (nom == "poi_forge_accordage")
                    { couleur = AubeliaPalette.Hex("E8B878"); symbole = "F"; }
                    else if (nom == "poi_auberge")
                    { couleur = AubeliaPalette.Done; symbole = "A"; }
                    else if (nom == "poi_plaza" || nom == "poi_fontaine")
                    { couleur = AubeliaPalette.Cream; symbole = "·"; taille = 26; }
                    else if (nom.StartsWith("poi_recolte"))
                    { couleur = AubeliaPalette.Done; symbole = ""; taille = 22; }
                    else return;
                    var v = VersZone(pos.x, pos.z);
                    var pt = UiFactory.Panel(panneauZone.transform,
                        "PointZone", couleur, v, v,
                        new Vector2(-taille / 2f, -taille / 2f),
                        new Vector2(taille / 2f, taille / 2f));
                    pt.raycastTarget = false;
                    // Contour brun translucide fin : le point se
                    // detache du fond clair (place) comme du fond
                    // sombre, contraste doux, jamais noir epais.
                    var contour = pt.gameObject.AddComponent<Outline>();
                    contour.effectColor =
                        new Color(0.23f, 0.18f, 0.13f, 0.75f);
                    contour.effectDistance = new Vector2(1.6f, -1.6f);
                    if (symbole.Length > 0)
                        UiFactory.Label(pt.transform, symbole, 24,
                            AubeliaPalette.PanelDeep,
                            Vector2.zero, Vector2.one,
                            new Vector2(-16, -16), new Vector2(16, 16),
                            TextAnchor.MiddleCenter, FontStyle.Bold);
                    // Étiquette des lieux nommés seulement : PNJ (!),
                    // packs, récolte, place/fontaine sans texte, sinon
                    // le cluster village se recouvre (mesuré sur
                    // Givreval : auberge/forge/PNJ à ~25 m).
                    if (type != TypeAncrage.Monstre
                        && type != TypeAncrage.Pnj
                        && !nom.StartsWith("poi_recolte")
                        && nom != "poi_plaza" && nom != "poi_fontaine")
                        UiFactory.Label(panneauZone.transform,
                            NomPointCarte(nom), 18, AubeliaPalette.Cream,
                            v, v, new Vector2(22, -13),
                            new Vector2(220, 13),
                            TextAnchor.MiddleLeft, FontStyle.Bold);
                }
                int poses = 0;
                string scene = CarteAubeliaCommune.SceneActuelle;
                if (_ancragesMinimap == null || _sceneAncrages != scene)
                {
                    _sceneAncrages = scene;
                    _ancragesMinimap = FindObjectsByType<PointAncrageMonde>(
                        FindObjectsSortMode.None);
                }
                foreach (var a in _ancragesMinimap)
                {
                    if (a == null || a.ZoneId != carte.ZoneId) continue;
                    int avant = panneauZone.transform.childCount;
                    PointZone(a.Nom, a.Type, a.transform.position);
                    if (panneauZone.transform.childCount > avant) poses++;
                }
                if (poses == 0 && carte.Ancrages != null)
                    foreach (var a in carte.Ancrages)
                        PointZone(a.Nom, a.Type, a.Position);
                // Joueur, par-dessus tout.
                if (_joueur == null)
                    _joueur = FindFirstObjectByType<JoueurT1>();
                if (_joueur != null)
                {
                    var v = VersZone(_joueur.transform.position.x,
                                     _joueur.transform.position.z);
                    var moi = UiFactory.Panel(panneauZone.transform,
                        "Joueur", AubeliaPalette.Cream, v, v,
                        new Vector2(-14, -14), new Vector2(14, 14));
                    moi.raycastTarget = false;
                    var contourMoi =
                        moi.gameObject.AddComponent<Outline>();
                    contourMoi.effectColor =
                        new Color(0.23f, 0.18f, 0.13f, 0.75f);
                    contourMoi.effectDistance = new Vector2(1.6f, -1.6f);
                    UiFactory.Label(panneauZone.transform, "Toi", 19,
                        AubeliaPalette.GoldBright, v, v,
                        new Vector2(20, -13), new Vector2(90, 13),
                        TextAnchor.MiddleLeft, FontStyle.Bold);
                }
            }

            // ---- Droite : monde élémentaire, 6 zones + branches,
            // état lisible en un coup d'œil. ----
            var panneauMonde = UiFactory.FramedPanel(_zone, "Monde",
                AubeliaPalette.Panel,
                new Vector2(0.60f, 0), new Vector2(1, 1),
                new Vector2(8, 66), new Vector2(0, 0),
                CarteAubeliaCommune.BordCarte);
            _lignes.Add(panneauMonde.gameObject);
            var principales = DefinitionsQuetesT4.Principales;
            for (int i = 0; i < principales.Length; i++)
            {
                var z = principales[i];
                bool debloquee = chaine.CarteDebloquee(z.Id);
                bool couranteZone = carte != null
                    && (carte.ZoneId == z.Id || carte.Parent == z.Id);
                float yHaut = 1f - i / (float)principales.Length;
                float yBas = 1f - (i + 1) / (float)principales.Length;
                var ligne = UiFactory.Panel(panneauMonde.transform,
                    "Zone_" + z.Id,
                    couranteZone ? AubeliaPalette.PanelLight
                                 : AubeliaPalette.Slot,
                    new Vector2(0, yBas), new Vector2(1, yHaut),
                    new Vector2(8, 4), new Vector2(-8, -4));
                ligne.raycastTarget = false;
                string etat = couranteZone ? "▶ tu es ici"
                    : debloquee ? "débloquée"
                    : "verrouillée (gate " + z.Gate + ")";
                string branches = "";
                foreach (var b in DefinitionsQuetesT4.Branches)
                    if (b.ParentId == z.Id)
                        branches += (branches.Length > 0 ? "   ·   " : "")
                            + b.Nom + " (" + b.Cible + ")";
                UiFactory.Label(ligne.transform,
                    $"{z.Nom} — {z.Village}   ·   {etat}\n" +
                    $"niv. {z.NiveauMin}-{z.NiveauMax} · {z.Element}" +
                    (z.Gate.Length > 0
                        ? $" · gate {z.Gate} ({z.AccordageGate}" +
                          (chaine.GatesOuvertes.Contains(z.Id)
                              ? ", ouverte)" : ")")
                        : "") +
                    "\n" + branches,
                    17, debloquee || couranteZone
                        ? AubeliaPalette.Cream : AubeliaPalette.CreamDim,
                    Vector2.zero, Vector2.one,
                    new Vector2(14, 6), new Vector2(-10, -6),
                    TextAnchor.MiddleLeft,
                    couranteZone ? FontStyle.Bold : FontStyle.Normal);
            }

            var pied = UiFactory.Label(_zone,
                courante != null
                    ? $"Quête histoire : {courante.Titre} — {courante.DonneurNom}, " +
                      $"{courante.LieuDepart} ({DefinitionsQuetesT4.NomZone(courante.ZoneId)})"
                    : "Acte II terminé : contrats des branches et Sanctuaire des Sept restent ouverts.",
                17, AubeliaPalette.Cream, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(8, 34), new Vector2(-8, 62),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            _lignes.Add(pied.gameObject);
            var legende = UiFactory.Label(_zone,
                CarteAubeliaCommune.LegendeGrandeCarte,
                15, AubeliaPalette.CreamDim, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(8, 4), new Vector2(-8, 32),
                TextAnchor.MiddleCenter);
            _lignes.Add(legende.gameObject);
        }
    }
}
