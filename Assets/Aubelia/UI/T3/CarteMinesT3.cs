// Carte des Mines T3 — schéma vertical étiqueté des étages 1-50
// (tranches, boss-gates 10/20/30/40/50, paliers sûrs 5/15/25/35/45,
// étage courant/max/accessible, quête histoire courante). Remplace la
// carte T2 (M). Pas de carte peinte des Mines en Resources : schéma
// honnête étiqueté, points réels via API DefinirPoints (positions Monde),
// aucun design par code (palette obsidienne/or contraste doux existante).
//
// Minimap Mines (tranche lisibilité 2026-12-16) : la tournée T3
// montrait la minimap herbe T2 « Forêt et rivière » dans les Mines —
// AssembleurT3 désactivait le composant CarteMinimapT2 mais pas son
// canvas enfant, et la T3 n'avait aucune minimap. Ici : minimap
// souterraine propre (fond charbon chaud teinté par tranche, jamais
// d'herbe), nom de tranche + étage courant dérivé de la hauteur
// réelle du joueur (étages empilés, pas vertical -14), points utiles
// réels de l'étage courant lus sur les ancrages Monde posés en scène
// (leviers ◆, ascenseur A, palier sûr, PNJ !, boss B, portails P),
// joueur centré crème. Visible seulement en scène Mines (T3Mines*) :
// en Crypte, la minimap T2 garde la main. Les canvas T1/T2 se
// masquent désormais à la désactivation de leur composant.
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T3Quetes;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Aubelia.UI.T3
{
    public enum TypePointMinesT3 { Donneur, Objectif, Boss, Palier, Recolte }

    public sealed class PointMinesT3
    {
        public string Id, Libelle;
        public int Etage;
        public TypePointMinesT3 Type;
        // Position monde optionnelle : si posée, le point s'affiche
        // aussi sur la minimap (sinon schéma M seulement, comme avant).
        public Vector3 PositionMonde;
        public bool APosition;
    }

    public class CarteMinesT3 : MonoBehaviour
    {
        CoordinateurT3 _coord;
        GameObject _root;
        RectTransform _zone;
        Text _titre;
        readonly List<GameObject> _lignes = new List<GameObject>();
        readonly List<PointMinesT3> _points = new List<PointMinesT3>();

        // Minimap souterraine (même emprise que la minimap T2).
        GameObject _minimap;
        RectTransform _zoneMinimap;
        Image _fondMinimap;
        Text _titreMinimap, _trancheMinimap, _texteZoom;
        readonly List<GameObject> _pointsMinimap = new List<GameObject>();
        PointAncrageMonde[] _ancragesMinimap; // cache scène (115 ancrages)
        string _sceneAncrages; // invalider le cache au changement de scène
        JoueurT1 _joueur;
        float _prochainRafraichissementMinimap;
        public float RayonMondeMinimap = 55f; // m du centre au bord

        public bool EstOuverte => _root != null && _root.activeSelf;

        public void Brancher(CoordinateurT3 coord)
        {
            CarteAubeliaCommune.Enregistrer(3);
            _coord = coord;
            if (_root == null) Construire();
            _coord.EtatChange += () => { if (EstOuverte) Rafraichir(); };
            Rafraichir();
        }

        /// <summary>Points réels posés par le Monde (donneur, objectifs,
        /// boss, paliers, nœuds de récolte) par étage.</summary>
        public void DefinirPoints(IEnumerable<PointMinesT3> points)
        {
            _points.Clear();
            if (points != null) _points.AddRange(points);
            if (EstOuverte) Rafraichir();
        }

        public void Ouvrir() { _root.SetActive(true); Rafraichir(); }
        public void Fermer() { if (_root != null) _root.SetActive(false); }
        public void Basculer() { if (EstOuverte) Fermer(); else Ouvrir(); }

        // Canvas enfants séparés : enabled=false (remplacement T4)
        // masque carte + minimap, même correctif que T1/T2.
        void OnDisable()
        {
            if (_root != null) _root.SetActive(false);
            if (_minimap != null) _minimap.SetActive(false);
        }
        // Pas de réaffichage aveugle : arbitrage par scène dans
        // Update/RafraichirMinimap (T3 = Mines seulement).
        void OnEnable() { }
        void OnDestroy() => CarteAubeliaCommune.Desenregistrer(3);

        static bool EnSceneMines() =>
            SceneManager.GetActiveScene().name.StartsWith("T3Mines");

        void Update()
        {
            if (_root == null) return;
            // M seulement dans les Mines (avant : schéma des Mines
            // affiché en ville/forêt/élémentaire, bizarre).
            bool proprietaireCarte =
                CarteAubeliaCommune.EstProprietaireGrandeCarte(3);
            if (!proprietaireCarte && EstOuverte) Fermer();
            if (proprietaireCarte && AccessibiliteT5.Appuyee("carte"))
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
            var canvasGo = new GameObject("AubeliaCarteMinesT3Canvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 43;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            CarteAubeliaCommune.ConfigurerEchelleHud(scaler);

            var win = CarteAubeliaCommune.FondPanneauHud(
                canvasGo.transform, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-560, -480), new Vector2(560, 480)); // fond peint kit Godot (lot C)
            // Échelle interface 1,30 : canvas ~1477x831, la fenêtre
            // fixe 1120x960 était coupée haut/bas.
            UiFactory.ContenirFenetre(win.gameObject, 1120f, 960f);
            _root = win.gameObject;
            UiFactory.BarreTitreFenetre(win.transform);
            _titre = UiFactory.Label(win.transform, "Carte des Mines (M)",
                27, AubeliaPalette.GoldBright, new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(56, -62), new Vector2(-80, -18),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.CentrerTitreFenetre(_titre, 112f, 14);
            var fermer = UiFactory.Button(win.transform, "X", 18,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-92, -60),
                new Vector2(-56, -24));
            fermer.onClick.AddListener(Fermer);
            _zone = UiFactory.Rect(win.transform, "Etages",
                Vector2.zero, Vector2.one, new Vector2(64, 64),
                new Vector2(-64, -88));
            _root.SetActive(false);
            ConstruireMinimap();
        }

        void ConstruireMinimap()
        {
            var canvasGo = new GameObject("AubeliaMinimapMinesT3Canvas",
                typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 22; // au-dessus des minimaps T1/T2
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            CarteAubeliaCommune.ConfigurerEchelleHud(scaler);
            _minimap = canvasGo;

            var cadre = CarteAubeliaCommune.FondPanneauHud(
                canvasGo.transform, new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-284, -366), new Vector2(-24, -24));
            // Minimap ronde bezel Godot (lot C). Fond souterrain :
            // charbon chaud de la palette, teinté par tranche au
            // rafraîchissement. Aucune image d'herbe.
            _fondMinimap = CarteAubeliaCommune.CadreMinimapRond(
                cadre.transform, "FondSouterrain", out _zoneMinimap,
                out _texteZoom, out _, out _, RafraichirMinimap, bandeauBas: 132f);
            _trancheMinimap = UiFactory.Label(cadre.transform, "", 14,
                AubeliaPalette.GoldBright, new Vector2(0, 1),
                new Vector2(0.5f, 1), new Vector2(10, -26),
                new Vector2(0, -4), TextAnchor.MiddleLeft,
                FontStyle.Bold);
            _titreMinimap = UiFactory.Label(cadre.transform, "", 17,
                AubeliaPalette.Cream, new Vector2(0, 0),
                new Vector2(1, 0), new Vector2(16, 102),
                new Vector2(-16, 130), TextAnchor.MiddleCenter,
                FontStyle.Bold);
            UiFactory.ContenirUneLigne(_titreMinimap, 12);
            UiFactory.Contenir(UiFactory.Label(cadre.transform,
                CarteAubeliaCommune.LegendeMinimapMines, 14,
                AubeliaPalette.Cream, new Vector2(0, 0),
                new Vector2(1, 0), new Vector2(16, 48),
                new Vector2(-16, 100), TextAnchor.MiddleCenter), 11);
            _minimap.SetActive(EnSceneMines());
        }

        // Tranche de la scène (T3Mines11_20 -> début 11), 0 hors Mines.
        static int DebutTrancheScene()
        {
            string nom = SceneManager.GetActiveScene().name;
            if (!nom.StartsWith("T3Mines")) return 0;
            string chiffres = "";
            foreach (char c in nom.Substring(7))
            {
                if (char.IsDigit(c)) chiffres += c;
                else break;
            }
            return int.TryParse(chiffres, out int debut) ? debut : 0;
        }

        // Étage réel : hauteur du joueur dans l'empilement de la
        // tranche (pas vertical -14, DonneesMinesT3), repli sur
        // l'étage signalé au coordinateur.
        int EtageReel(Vector3 posJoueur, int debutTranche)
        {
            if (debutTranche > 0)
            {
                int position = Mathf.RoundToInt(-posJoueur.y / 14f) + 1;
                return Mathf.Clamp(debutTranche + position - 1,
                                   debutTranche, debutTranche + 9);
            }
            return Mathf.Clamp(_coord != null ? _coord.EtageCourant : 1,
                               1, 50);
        }

        static Color TeinteTranche(int debut) => debut switch
        {
            // Recoloration douce du fond par tranche (palette
            // existante, jamais de vert herbe) : bleu-gris en haut,
            // teal profond en bas, comme les palettes de tranche.
            11 => AubeliaPalette.Hex("5C554C"),
            21 => AubeliaPalette.Hex("525A60"),
            31 => AubeliaPalette.Hex("5F5045"),
            41 => AubeliaPalette.Hex("4C5A5A"),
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
                UiFactory.Label(p.transform, symbole, 17,
                    AubeliaPalette.PanelDeep, Vector2.zero, Vector2.one,
                    new Vector2(-9, -9), new Vector2(9, 9),
                    TextAnchor.MiddleCenter, FontStyle.Bold);
            UiFactory.Contenir(_titreMinimap, 12);
        }

        // Étage porté par un nom d'ancrage (…_e7, spawn_etage_1).
        static int EtageAncrage(string nom)
        {
            int i = nom.LastIndexOf("_e");
            if (i >= 0 && int.TryParse(nom.Substring(i + 2), out int e))
                return e;
            if (nom == "spawn_etage_1" || nom == "portail_crypte")
                return 1;
            if (nom == "poi_coeur_profondeurs") return 50;
            return 0;
        }

        public void RafraichirMinimap()
        {
            if (_minimap == null || _coord == null) return;
            bool enMines = EnSceneMines()
                && CarteAubeliaCommune.EstProprietaireMinimap(3);
            if (_minimap.activeSelf != enMines)
                _minimap.SetActive(enMines);
            if (!enMines) return;
            if (_joueur == null)
                _joueur = FindFirstObjectByType<JoueurT1>();
            if (_joueur == null && _coord.Joueur == null) return;
            Vector3 centre = _joueur != null
                ? _joueur.transform.position
                : new Vector3(_coord.Joueur.PosX, _coord.Joueur.PosY,
                              _coord.Joueur.PosZ);
            int debut = DebutTrancheScene();
            int etage = EtageReel(centre, debut);
            _fondMinimap.color = TeinteTranche(debut);
            _trancheMinimap.text = debut > 0
                ? debut + "-" + (debut + 9) : "";
            _titreMinimap.text = "Mines — étage " + etage + "/50"
                + (etage % 10 == 5 ? " · palier sûr"
                   : etage % 10 == 0 ? " · boss-gate" : "");

            foreach (var p in _pointsMinimap) Destroy(p);
            _pointsMinimap.Clear();
            // Points utiles réels de l'étage courant, lus sur les
            // ancrages Monde en scène (jamais de point inventé).
            // Cache par scène : sans invalidation, les ancrages de la
            // tranche précédente (détruits) bloquaient ceux de la
            // nouvelle scène -> minimap vide après transition.
            string scene = CarteAubeliaCommune.SceneActuelle;
            if (_ancragesMinimap == null || _sceneAncrages != scene)
            {
                _sceneAncrages = scene;
                _ancragesMinimap = FindObjectsByType<PointAncrageMonde>(
                    FindObjectsSortMode.None);
            }
            foreach (var a in _ancragesMinimap)
            {
                if (a == null || a.ZoneId != "mines") continue;
                if (EtageAncrage(a.Nom) != etage) continue;
                if (Mathf.Abs(a.transform.position.y - centre.y) > 7f)
                    continue;
                Color couleur; string symbole; int taille = 21;
                if (a.Nom.StartsWith("poi_levier_"))
                { couleur = AubeliaPalette.GoldBright; symbole = "◆"; taille = 24; }
                else if (a.Nom.StartsWith("portail_ascenseur"))
                { couleur = AubeliaPalette.Sp; symbole = "A"; }
                else if (a.Nom.StartsWith("poi_feu_palier"))
                { couleur = AubeliaPalette.Done; symbole = "F"; }
                else if (a.Nom.StartsWith("pnj_"))
                { couleur = AubeliaPalette.GoldBright; symbole = "!"; taille = 24; }
                else if (a.Type == TypeAncrage.Boss)
                { couleur = AubeliaPalette.Hex("B08CC9"); symbole = "B"; taille = 25; }
                else if (a.Nom.StartsWith("portail_"))
                { couleur = AubeliaPalette.CreamDim; symbole = "P"; }
                else if (a.Nom.StartsWith("poi_tablette")
                         || a.Nom.StartsWith("poi_coffre"))
                { couleur = AubeliaPalette.CreamDim; symbole = "·"; taille = 17; }
                else continue; // filons/spawns : pas de bruit sur la minimap
                PointMinimap(a.transform.position, centre, couleur,
                             symbole, taille);
            }
            // Points API avec position monde (si un lot les fournit).
            foreach (var p in _points)
                if (p.APosition && p.Etage == etage)
                    PointMinimap(p.PositionMonde, centre,
                                 CouleurPoint(p.Type), "", 14);
            if (_texteZoom != null && _texteZoom.text
                    != CarteAubeliaCommune.TexteZoomMinimap)
                _texteZoom.text =
                    CarteAubeliaCommune.TexteZoomMinimap;
            PointMinimap(centre, centre, AubeliaPalette.Cream, "", 15);
            CarteAubeliaCommune.MarqueurJoueurMinimap(
                _zoneMinimap, Vector2.zero,
                _joueur != null ? _joueur.transform : null,
                _pointsMinimap);
        }

        static Color CouleurPoint(TypePointMinesT3 type) => type switch
        {
            TypePointMinesT3.Donneur => AubeliaPalette.GoldBright,
            TypePointMinesT3.Objectif =>
                CarteAubeliaCommune.CouleurObjectif,
            TypePointMinesT3.Boss => CarteAubeliaCommune.CouleurBoss,
            TypePointMinesT3.Palier => AubeliaPalette.Sp,
            _ => AubeliaPalette.Done,
        };

        public void Rafraichir()
        {
            if (_coord == null || _root == null) return;
            foreach (var l in _lignes) Destroy(l);
            _lignes.Clear();
            var chaine = _coord.Chaine;
            var courante = chaine.HistoireCourante;
            _titre.text = $"Carte des Mines — étage {_coord.EtageCourant}/50 " +
                          $"(max atteint {_coord.EtageMaxAtteint}, " +
                          $"accessible {chaine.EtageMaxAccessible})";

            // 5 tranches en colonnes, étages en lignes (1 en haut).
            string[] tranches = { "mines_1_10", "mines_11_20", "mines_21_30",
                                  "mines_31_40", "mines_41_50" };
            float largeurCol = 0.2f;
            for (int t = 0; t < tranches.Length; t++)
            {
                int debut = t * 10 + 1, fin = t * 10 + 10;
                bool accessible = chaine.EtageAccessible(debut);
                var col = UiFactory.FramedPanel(_zone, "Tranche_" + tranches[t],
                    accessible ? AubeliaPalette.Panel : AubeliaPalette.PanelDeep,
                    new Vector2(t * largeurCol, 0), new Vector2((t + 1) * largeurCol, 1),
                    new Vector2(8, 72), new Vector2(-8, 0),
                    accessible ? AubeliaPalette.Gold : AubeliaPalette.Border);
                _lignes.Add(col.gameObject);
                var entete = UiFactory.Label(col.transform,
                    DefinitionsQuetesT3.NomZone(tranches[t]) +
                    (accessible ? "" : "\n(verrouillée)"),
                    13, accessible ? AubeliaPalette.GoldBright
                                   : AubeliaPalette.CreamDim,
                    new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(16, -58), new Vector2(-16, -10),
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                entete.gameObject.name = "EnteteTranche";
                UiFactory.Contenir(entete, 11);

                for (int etage = debut; etage <= fin; etage++)
                {
                    float yHaut = 1f - 0.09f - (etage - debut) * 0.088f;
                    bool boss = etage % 10 == 0;
                    bool palier = etage % 10 == 5;
                    bool courant = etage == _coord.EtageCourant;
                    bool atteint = etage <= _coord.EtageMaxAtteint;
                    string marque = boss ? "BOSS " : palier ? "palier sûr " : "";
                    // Resume court par cellule : les libelles bruts
                    // repetes (3-4 filons identiques, boss avec PV/
                    // degats/gate) debordaient verticalement de la
                    // cellule (QA 1335x748, 10 suspects). Dedoublonner
                    // avec compteur, couper les details longs.
                    var resumes = new List<string>();
                    var comptes = new Dictionary<string, int>();
                    foreach (var p in _points)
                    {
                        if (p.Etage != etage) continue;
                        string lib = (p.Libelle ?? "").Trim();
                        int coupe = lib.IndexOf(" ;");
                        if (coupe > 0) lib = lib.Substring(0, coupe);
                        coupe = lib.IndexOf(", PV ");
                        if (coupe > 0) lib = lib.Substring(0, coupe);
                        // Notes internes/reservees et details longs
                        // hors cellule : seuls les points utiles au
                        // joueur, en resume court (QA 1,30 etages
                        // 1 et 5 tronques verticalement).
                        if (lib.StartsWith("RÉSERVÉ")) continue;
                        lib = lib.Replace(" à ramasser, bord de salle", "")
                                 .Replace(" près des cristaux", "")
                                 .Replace("cristal_", "cristal ");
                        if (lib.StartsWith("feu de camp"))
                            lib = "feu de camp (repos)";
                        else if (lib.StartsWith("ascenseur du palier"))
                            lib = "ascenseur palier sûr";
                        else if (lib.StartsWith("levier "))
                        {
                            int par = lib.IndexOf(" (");
                            if (par > 0) lib = lib.Substring(0, par);
                        }
                        if (lib.Length == 0) continue;
                        if (comptes.TryGetValue(lib, out int n))
                            comptes[lib] = n + 1;
                        else { comptes[lib] = 1; resumes.Add(lib); }
                    }
                    string points = "";
                    foreach (string lib in resumes)
                    {
                        if (points.Length > 0) points += " · ";
                        points += comptes[lib] > 1
                            ? comptes[lib] + "× " + lib : lib;
                    }
                    var ligne = UiFactory.Panel(col.transform, "Etage_" + etage,
                        courant ? AubeliaPalette.PanelLight
                                : AubeliaPalette.Slot,
                        new Vector2(0, yHaut - 0.082f), new Vector2(1, yHaut),
                        new Vector2(10, 2), new Vector2(-10, -2));
                    UiFactory.Contenir(UiFactory.Label(ligne.transform,
                        $"{(courant ? "▶ " : "")}Étage {etage} {marque}" +
                        (points.Length > 0 ? "\n" + points : ""),
                        points.Length > 0 ? 12 : 13,
                        boss ? AubeliaPalette.Hex("B08CC9")
                            : atteint ? AubeliaPalette.Cream
                                      : AubeliaPalette.CreamDim,
                        Vector2.zero, Vector2.one,
                        new Vector2(12, 3), new Vector2(-12, -3),
                        TextAnchor.MiddleLeft,
                        boss || courant ? FontStyle.Bold : FontStyle.Normal), 10);
                }
            }
            // Pied suivi dans _lignes : avant, un nouveau label
            // s'empilait à chaque rafraîchissement (texte en gras
            // illisible à force de superpositions).
            var pied = UiFactory.Label(_zone,
                courante != null
                    ? $"Quête histoire : {courante.Titre} — {courante.DonneurNom}, " +
                      $"{courante.LieuDepart} (étages {courante.EtageMin}-{courante.EtageMax})"
                    : "Descente complète : les contrats du cœur restent ouverts.",
                15, AubeliaPalette.Cream, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(24, 36), new Vector2(-24, 64),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            _lignes.Add(pied.gameObject);
            var legende = UiFactory.Label(_zone,
                CarteAubeliaCommune.LegendeGrandeCarteMines,
                13, AubeliaPalette.CreamDim, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(24, 6), new Vector2(-24, 34),
                TextAnchor.MiddleCenter);
            _lignes.Add(legende.gameObject);
        }
    }
}
