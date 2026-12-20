// Arbitrage + vocabulaire commun des cartes/minimaps T1-T5
// (tranche cartes 2026-12-16, retour Dave : « carte bizarre /
// inexistante par endroits »).
//
// Cause corrigée ici : chaque assembleur désactivait définitivement
// la carte de la tranche précédente, quelle que soit la scène. Avec
// T1-T5 posés ensemble, il ne restait que la carte endgame T5 — qui
// n'a aucune minimap — donc aucune minimap nulle part, et la touche M
// affichait le schéma élémentaire/endgame en ville, dans les
// intérieurs et dans les Mines. Les plans d'intérieur T1, la minimap
// forêt/falaises/crypte T2, la minimap Mines T3 et la minimap
// élémentaire T4 étaient toutes mortes dès la tranche suivante posée.
//
// Règle désormais : la scène décide, pas la progression. Chaque carte
// s'enregistre à son branchement ; une seule minimap et une seule
// grande carte (M) sont propriétaires à la fois, selon le contexte de
// la scène active, avec repli sur la tranche présente la plus proche
// si la propriétaire n'est pas posée (jamais d'écran sans carte quand
// au moins une carte est posée) :
//   minimap : intérieur/ville -> T1 (plans peints), forêt/falaises/
//             crypte -> T2, Mines -> T3, élémentaire -> T4 (T5 n'a
//             pas de minimap, elle ne doit jamais l'écraser).
//   touche M : ville/intérieur/forêt/falaises/crypte -> T2 (schéma
//             ville->crypte), Mines -> T3, élémentaire -> T4 (carte
//             de la zone courante + monde, QA Play 2026-12-17 : M
//             ouvrait le tableau éveil/contrats T5 au lieu d'une
//             carte ; T5 reste accessible par le bouton « Éveil /
//             contrats » de la carte T4, jamais par M).
// Aucun design par code : ce fichier ne contient que de l'arbitrage,
// des libellés, des teintes de recoloration de la palette existante
// (contraste doux obsidienne/or) et la classification des points
// réels déjà fournis par le Monde. Les fonds restent les images
// existantes (plans d'intérieur peints, sol_herbe) ou les aplats
// charbon chaud déjà utilisés par T3/T4.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Aubelia.UI
{
    public enum ContexteCarteAubelia
    {
        Ville, Interieur, ForetFalaisesCrypte, Mines, Elementaire, Inconnu
    }

    /// <summary>Genre d'un point réel, déduit de son id d'ancrage
    /// Monde (poi_forge…, portail_…, boss_…) : un même symbole partout,
    /// expliqué par la légende de chaque carte.</summary>
    public enum GenrePointCarte
    {
        Pnj, Portail, Boss, Forge, Auberge, Gate, Lieu,
        Levier, Ascenseur, PalierSur
    }

    public static class CarteAubeliaCommune
    {
        /// <summary>Échelle commune des éléments HUD : à 1280×720,
        /// le kit avait été composé à 1920×1080 et perdait un tiers
        /// de sa taille (textes et icônes trop petits). Cette référence
        /// maintient les ancrages tout en donnant une lecture confortable
        /// sur la résolution de capture la plus courante.</summary>
        public static void ConfigurerEchelleHud(CanvasScaler scaler)
        {
            if (scaler == null) return;
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
        }

        // ---- Registre des cartes présentes dans la scène ----
        static readonly HashSet<int> _presentes = new HashSet<int>();
        static string _sceneRegistre;

        public static string SceneActuelle =>
            SceneManager.GetActiveScene().name ?? "";

        static void VerifierScene()
        {
            string scene = SceneActuelle;
            if (scene == _sceneRegistre) return;
            _sceneRegistre = scene;
            _presentes.Clear();
        }

        public static void Enregistrer(int tranche)
        {
            VerifierScene();
            _presentes.Add(tranche);
        }

        public static void Desenregistrer(int tranche)
        {
            // Ne jamais vider le registre de la nouvelle scène depuis
            // le OnDestroy d'un objet de l'ancienne.
            if (SceneActuelle == _sceneRegistre)
                _presentes.Remove(tranche);
        }

        public static bool Presente(int tranche)
        {
            VerifierScene();
            return _presentes.Contains(tranche);
        }

        // ---- Contexte de la scène active ----
        public static ContexteCarteAubelia ContexteScene(string scene = null)
        {
            scene ??= SceneActuelle;
            if (scene.StartsWith("Interieur"))
                return ContexteCarteAubelia.Interieur;
            if (scene.StartsWith("T3Mines"))
                return ContexteCarteAubelia.Mines;
            // Scènes de jeu : T1VilleAbords, T2Foret/Falaises/Crypte,
            // T4<Carte>. Le 3e caractère majuscule distingue une scène
            // d'un asset (T2_…, T4_…).
            if (scene.Length > 2 && char.IsUpper(scene[2]))
            {
                if (scene.StartsWith("T1"))
                    return ContexteCarteAubelia.Ville;
                if (scene.StartsWith("T2"))
                    return ContexteCarteAubelia.ForetFalaisesCrypte;
                if (scene.StartsWith("T4") || scene.StartsWith("T5"))
                    return ContexteCarteAubelia.Elementaire;
            }
            return ContexteCarteAubelia.Inconnu;
        }

        static int PremierePresente(params int[] tranches)
        {
            foreach (int t in tranches)
                if (Presente(t)) return t;
            return 0;
        }

        /// <summary>Tranche propriétaire de la minimap (0 = aucune
        /// carte posée). T5 n'a pas de minimap : jamais propriétaire.</summary>
        public static int ProprietaireMinimap() =>
            ContexteScene() switch
            {
                ContexteCarteAubelia.Interieur => PremierePresente(1, 2),
                ContexteCarteAubelia.Ville => PremierePresente(1, 2),
                ContexteCarteAubelia.ForetFalaisesCrypte =>
                    PremierePresente(2, 1),
                ContexteCarteAubelia.Mines => PremierePresente(3, 2, 1),
                ContexteCarteAubelia.Elementaire =>
                    PremierePresente(4, 2, 1),
                _ => PremierePresente(2, 1, 4, 3),
            };

        /// <summary>Tranche propriétaire de la grande carte (touche M),
        /// 0 = aucune grande carte posée pour ce contexte (T1 seule en
        /// ville : limite nommée, la minimap + plans restent).</summary>
        public static int ProprietaireGrandeCarte() =>
            ContexteScene() switch
            {
                ContexteCarteAubelia.Mines => PremierePresente(3, 2),
                ContexteCarteAubelia.Elementaire =>
                    PremierePresente(4, 2, 5),
                ContexteCarteAubelia.Inconnu =>
                    PremierePresente(2, 3, 4, 5),
                _ => PremierePresente(2),
            };

        // Minimap masquée dans Interface (Dave 2026-12-19) :
        // aucun propriétaire, donc T1/T2/T3/T4 masquent toutes
        // leur minimap (avant, CarteMinimapT2 et les autres
        // réaffichaient la leur par-dessus le réglage). La
        // grande carte (M) n'est pas touchée.
        public static bool EstProprietaireMinimap(int tranche) =>
            ReglagesAubelia.MinimapVisible
            && ProprietaireMinimap() == tranche;

        public static bool EstProprietaireGrandeCarte(int tranche) =>
            ProprietaireGrandeCarte() == tranche;

        // ---- Libellés de zones (jamais d'id technique à l'écran) ----
        public static string NomZonePropre(string zoneId)
        {
            if (string.IsNullOrEmpty(zoneId)) return "Aubelia";
            string z = zoneId.StartsWith("zone_")
                ? zoneId.Substring(5) : zoneId;
            string nom = z switch
            {
                "ville" => "Ville d'Aubelia",
                "fontaine" => "Ville d'Aubelia — fontaine",
                "marche" => "Ville d'Aubelia — marché",
                "auberge" => "Ville d'Aubelia — auberge",
                "forge" => "Ville d'Aubelia — forge",
                "abords" or "abords_sud" => "Abords de la ville",
                "camp_maitres" => "Abords — camp des maîtres",
                "entree_mines" => "Abords — entrée des Mines",
                "pont_riviere" => "Abords — pont de la rivière",
                "steles_falaises" => "Abords — stèles des falaises",
                "lisiere_foret" => "Abords — lisière de la forêt",
                "foret" => "Forêt et rivière",
                "falaises" => "Falaises de brume",
                "crypte" or "entree_crypte" => "Crypte de brume",
                "mines" => "Mines",
                "mines_1_10" => "Mines — étages 1 à 10",
                "mines_11_20" => "Mines — étages 11 à 20",
                "mines_21_30" => "Mines — étages 21 à 30",
                "mines_31_40" => "Mines — étages 31 à 40",
                "mines_41_50" => "Mines — étages 41 à 50",
                "interieur_auberge" => "Auberge",
                "interieur_forge" => "Forge",
                "interieur_taverne" => "Taverne",
                "interieur_musee" => "Musée",
                "interieur_mairie" => "Mairie",
                "interieur_maison" => "Maison",
                "elem_hiver" => "Val de Givre",
                "elem_foret_profonde" => "Forêt profonde",
                "elem_braise" => "Terres de braise",
                "elem_brume" => "Marais de brume",
                "elem_pierre" => "Hautes-Pierres",
                "elem_coeur" => "Cœur élémentaire",
                _ => null,
            };
            if (nom != null) return nom;
            // Branche élémentaire ou id inconnu : lisible, jamais brut.
            if (z.StartsWith("branche_"))
                return Prettifier(z.Substring(8)) + " (branche)";
            if (z.StartsWith("elem_"))
                return Prettifier(z.Substring(5));
            if (z.StartsWith("interieur_"))
                return Prettifier(z.Substring(10));
            return Prettifier(z);
        }

        static string Prettifier(string id)
        {
            string texte = id.Replace('_', ' ').Trim();
            if (texte.Length == 0) return "Aubelia";
            return char.ToUpper(texte[0]) + texte.Substring(1);
        }

        // ---- Fond de minimap par biome ----
        /// <summary>Fond minimap : image herbe existante seulement là
        /// où le sol est de l'herbe (abords, forêt, falaises), teintée
        /// par biome ; ailleurs aplat charbon chaud teinté (même
        /// patron que les minimaps Mines/élémentaire T3/T4), jamais
        /// d'herbe verte en ville pavée ni dans la Crypte, jamais de
        /// blanc dur si la texture est absente.</summary>
        public struct FondBiome
        {
            public Color Fond;          // aplat (et repli sans image)
            public bool UtiliserHerbe;  // poser sol_herbe par-dessus
            public Color TeinteHerbe;   // recoloration de l'image
        }

        public static FondBiome FondPourZone(string zoneId)
        {
            string z = string.IsNullOrEmpty(zoneId) ? ""
                : zoneId.StartsWith("zone_") ? zoneId.Substring(5)
                : zoneId;
            switch (z)
            {
                case "abords": case "abords_sud": case "camp_maitres":
                case "entree_mines": case "pont_riviere":
                case "steles_falaises": case "lisiere_foret":
                    return new FondBiome
                    {
                        Fond = AubeliaPalette.Hex("5C6242"),
                        UtiliserHerbe = true,
                        TeinteHerbe = AubeliaPalette.Hex("D9D2B0"),
                    };
                case "foret":
                    return new FondBiome
                    {
                        Fond = AubeliaPalette.Hex("46523A"),
                        UtiliserHerbe = true,
                        TeinteHerbe = AubeliaPalette.Hex("A9BC92"),
                    };
                case "falaises":
                    return new FondBiome
                    {
                        Fond = AubeliaPalette.Hex("6E6248"),
                        UtiliserHerbe = true,
                        TeinteHerbe = AubeliaPalette.Hex("C2B28C"),
                    };
                case "crypte": case "entree_crypte":
                    return new FondBiome
                    {
                        Fond = AubeliaPalette.Hex("5E5670"),
                        UtiliserHerbe = false,
                        TeinteHerbe = Color.white,
                    };
                case "ville": case "fontaine": case "marche":
                case "auberge": case "forge":
                    // Ville intermédiaire (lot 12) : base terre/herbe
                    // olive douce entre bâtiments, pierre seulement
                    // place/rues/cours — fond herbe teintée terreuse
                    // douce, plus l'aplat pavé minéral.
                    return new FondBiome
                    {
                        Fond = AubeliaPalette.Hex("6B6248"),
                        UtiliserHerbe = true,
                        TeinteHerbe = AubeliaPalette.Hex("CFC39E"),
                    };
                default:
                    return new FondBiome
                    {
                        Fond = AubeliaPalette.Hex("655A4C"),
                        UtiliserHerbe = false,
                        TeinteHerbe = Color.white,
                    };
            }
        }

        // ---- Points : classification, symbole, couleur ----
        public static GenrePointCarte ClasserPoint(string id)
        {
            if (string.IsNullOrEmpty(id)) return GenrePointCarte.Pnj;
            if (id.StartsWith("poi_levier_")) return GenrePointCarte.Levier;
            if (id.StartsWith("portail_ascenseur"))
                return GenrePointCarte.Ascenseur;
            if (id.StartsWith("poi_feu_palier"))
                return GenrePointCarte.PalierSur;
            if (id.StartsWith("poi_forge") || id.StartsWith("porte_forge"))
                return GenrePointCarte.Forge;
            if (id.StartsWith("poi_auberge")
                || id.StartsWith("porte_auberge"))
                return GenrePointCarte.Auberge;
            if (id.StartsWith("poi_gate") || id.StartsWith("gate_"))
                return GenrePointCarte.Gate;
            if (id.StartsWith("portail_") || id.StartsWith("poi_entree_"))
                return GenrePointCarte.Portail;
            if (id.StartsWith("boss_")) return GenrePointCarte.Boss;
            if (id.StartsWith("poi_") || id.StartsWith("porte_"))
                return GenrePointCarte.Lieu;
            return GenrePointCarte.Pnj;
        }

        public static string SymboleGenre(GenrePointCarte genre) =>
            genre switch
            {
                GenrePointCarte.Portail => "P",
                GenrePointCarte.Boss => "B",
                GenrePointCarte.Forge => "F",
                GenrePointCarte.Auberge => "A",
                GenrePointCarte.Gate => "◆",
                GenrePointCarte.Levier => "◆",
                GenrePointCarte.Ascenseur => "A",
                GenrePointCarte.PalierSur => "F",
                GenrePointCarte.Lieu => "·",
                _ => "",
            };

        public static Color CouleurGenre(GenrePointCarte genre) =>
            genre switch
            {
                GenrePointCarte.Boss => AubeliaPalette.Hex("B08CC9"),
                GenrePointCarte.Forge => AubeliaPalette.Hex("D9A05B"),
                GenrePointCarte.Auberge => AubeliaPalette.Done,
                GenrePointCarte.PalierSur => AubeliaPalette.Done,
                GenrePointCarte.Gate => AubeliaPalette.GoldBright,
                GenrePointCarte.Levier => AubeliaPalette.GoldBright,
                GenrePointCarte.Ascenseur => AubeliaPalette.Sp,
                GenrePointCarte.Portail => AubeliaPalette.CreamDim,
                GenrePointCarte.Lieu => AubeliaPalette.CreamDim,
                _ => AubeliaPalette.Gold, // PNJ : point doré
            };

        // Objectif de quête : rouge adouci relevé (audit HUD P2-3,
        // l'ancien Hp B8544E tombait à 2,7:1 sur le panneau).
        public static readonly Color CouleurObjectif =
            AubeliaPalette.Hex("C96A5E");
        public static readonly Color CouleurBoss =
            AubeliaPalette.Hex("B08CC9");

        // Cadre de carte : or adouci translucide, jamais le contour
        // or opaque dur (règle contraste doux, audit HUD P2-1).
        public static Color BordCarte =>
            new Color(AubeliaPalette.Gold.r, AubeliaPalette.Gold.g,
                      AubeliaPalette.Gold.b, 0.55f);


        // ---- Kit UI peint Godot porté (lot C / audit A 2026-12-17) ----
        // Assets image validés côté Godot (assets/ui/), copiés dans
        // UI/Resources/AubeliaHud/ : bezel minimap, anneau portrait,
        // item_slot/panel_background/title_bar Flyff obsidienne/or
        // (redimensionnés seulement), icônes attaque/esquive/parade/
        // sac/journal/réglages/compétences/or, crête boss, masque
        // circulaire dérivé du bezel. Le code ne fait que poser ces
        // images (9-slice quand une bordure est fournie), jamais de
        // design par primitives. Repli si un asset manque : image
        // transparente, jamais un carré blanc dur.
        static readonly Dictionary<string, Sprite> _spritesHud = new();

        public static Sprite SpriteHud(string nom, float bordure = 0f)
        {
            string cle = nom + "#" + bordure;
            if (_spritesHud.TryGetValue(cle, out var sp)) return sp;
            var tex = Resources.Load<Texture2D>("AubeliaHud/" + nom);
            sp = tex == null ? null : Sprite.Create(tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect,
                new Vector4(bordure, bordure, bordure, bordure));
            _spritesHud[cle] = sp;
            return sp;
        }

        /// <summary>Pose une image du kit peint. bordure &gt; 0 =
        /// 9-slice (les coins dorés ne s'étirent pas).</summary>
        public static Image ImageHud(Transform parent, string nom,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax,
            float bordure = 0f, bool preserverAspect = false)
        {
            var img = UiFactory.Panel(parent, "Hud_" + nom, Color.white,
                aMin, aMax, oMin, oMax);
            img.sprite = SpriteHud(nom, bordure);
            if (img.sprite == null) img.color = new Color(0, 0, 0, 0);
            else if (bordure > 0f) img.type = Image.Type.Sliced;
            img.preserveAspect = preserverAspect;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Fond de panneau peint (panel_background Flyff),
        /// teinte chaude douce pour rester dans le charbon Aubelia
        /// plutôt que le bleu nuit brut du kit.</summary>
        public static Image FondPanneauHud(Transform parent,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var img = ImageHud(parent, "panel_background",
                aMin, aMax, oMin, oMax, bordure: 22f);
            if (img.sprite != null)
                img.color = new Color(1f, 0.96f, 0.90f, 0.94f);
            // Profondeur (Dave 2026-12-17) : ombre portée douce.
            var ombre = img.GetComponent<Shadow>();
            if (ombre == null) ombre = img.gameObject.AddComponent<Shadow>();
            ombre.effectColor = new Color(0.10f, 0.07f, 0.05f, 0.42f);
            ombre.effectDistance = new Vector2(3.5f, -6f);
            ombre.useGraphicAlpha = true;
            return img;
        }

        // ---- Zoom minimap 3 niveaux (parité Godot minimap.gd) ----
        // Godot : touche N ou clic, persisté. Unity : N = compétences
        // (rebindable), molette = zoom caméra, clic gauche plein
        // cadre = attaque de base brute : le zoom passe donc par un
        // petit bouton dédié sur la minimap, même état partagé par
        // les 4 minimaps (une seule préférence, pas 4 zooms qui
        // divergent selon la zone). 0 = zone, 1 = environs (défaut
        // Godot), 2 = proche.
        const string CleZoomMinimap = "Aubelia.MinimapZoom";
        public static int NiveauZoomMinimap =>
            Mathf.Clamp(PlayerPrefs.GetInt(CleZoomMinimap, 1), 0, 2);
        public static float FacteurZoomMinimap =>
            NiveauZoomMinimap switch { 0 => 1f, 2 => 0.32f, _ => 0.55f };
        public static string TexteZoomMinimap =>
            NiveauZoomMinimap switch
            { 0 => "Zoom \u25cf\u25cb\u25cb", 2 => "Zoom \u25cb\u25cb\u25cf",
              _ => "Zoom \u25cb\u25cf\u25cb" };
        public static void BasculerZoomMinimap()
        {
            PlayerPrefs.SetInt(CleZoomMinimap,
                (NiveauZoomMinimap + 1) % 3);
            PlayerPrefs.Save();
        }

        /// <summary>Petit bouton zoom bas-droite du cadre minimap.
        /// Retourne son libellé (à rafraîchir par la minimap).</summary>
        public static Text BoutonZoomMinimap(Transform cadre,
                                             Action apres,
                                             float decalageY = 0f)
        {
            var btn = UiFactory.Button(cadre, TexteZoomMinimap, 15,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(-62, 10f),
                new Vector2(62, 42f),
                new Color(AubeliaPalette.PanelLight.r,
                          AubeliaPalette.PanelLight.g,
                          AubeliaPalette.PanelLight.b, 0.88f));
            var texte = btn.GetComponentInChildren<Text>();
            btn.onClick.AddListener(() =>
            {
                BasculerZoomMinimap();
                if (texte != null) texte.text = TexteZoomMinimap;
                apres?.Invoke();
            });
            return texte;
        }

        /// <summary>Cap caméra en degrés, nord = +Z (même convention
        /// que les minimaps : nord en haut), est = +X. Boussole
        /// horizontale haut-centre façon GW2/ESO (HudCombatT1).</summary>
        public static float CapCameraDegres()
        {
            var cam = Camera.main;
            if (cam == null) return 0f;
            var avant = cam.transform.forward;
            avant.y = 0f;
            if (avant.sqrMagnitude < 0.001f) return 0f;
            return Mathf.Atan2(avant.x, avant.z) * Mathf.Rad2Deg;
        }


        /// <summary>Cadre minimap rond façon Godot : fond masqué en
        /// cercle (masque dérivé du bezel), bezel doré peint
        /// minimap_bezel par-dessus (médaillon N inclus, plus
        /// d'étiquette « N » en texte), bouton zoom 3 niveaux.
        /// Le cercle est calculé depuis le cadre réel et reste circulaire
        /// sur les quatre tranches (T1 avait un ovale 212×194, T2-T4
        /// un ovale 212×178). La bande basse conserve le nom de zone,
        /// le zoom et une légende courte.</summary>
        public static Image CadreMinimapRond(Transform cadre,
            string nomFond, out RectTransform zonePoints,
            out Text texteZoom, out Mask masque, out GameObject bezel,
            Action apresZoom, float bandeauBas = 104f)
        {
            var cadreRect = cadre as RectTransform;
            Vector2 taille = cadreRect != null ? cadreRect.rect.size
                : new Vector2(228f, 294f);
            // Un RectTransform peut encore mesurer zero pendant Awake
            // avant le premier calcul de layout du Canvas.
            if (taille.x < 1f || taille.y < 1f)
                taille = new Vector2(228f, 294f);
            float diametre = Mathf.Clamp(
                Mathf.Min(taille.x - 44f,
                    taille.y - bandeauBas - 24f),
                144f, 260f);
            float margeX = (taille.x - diametre) * 0.5f;
            // Le bord inférieur reste à 104 unités : zone de titre et
            // légende gardent leur place sous le cercle.
            float bas = bandeauBas;
            float haut = taille.y - bas - diametre;
            var masqueImg = ImageHud(cadre, "masque_cercle",
                Vector2.zero, Vector2.one,
                new Vector2(margeX, bas),
                new Vector2(-margeX, -haut));
            masque = masqueImg.gameObject.AddComponent<Mask>();
            masque.showMaskGraphic = false;
            var fond = UiFactory.Panel(masqueImg.transform, nomFond,
                AubeliaPalette.Slot, Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero);
            fond.raycastTarget = false;
            zonePoints = masqueImg.rectTransform;
            float margeBezelX = Mathf.Max(14f, margeX - 6f);
            bezel = ImageHud(cadre, "minimap_bezel",
                Vector2.zero, Vector2.one,
                new Vector2(margeBezelX, bas - 6f),
                new Vector2(-margeBezelX, 6f - haut),
                preserverAspect: true).gameObject;
            texteZoom = BoutonZoomMinimap(cadre, apresZoom,
                                           104f - bandeauBas);
            return fond;
        }

        /// <summary>Marqueur joueur orienté (Godot : flèche de
        /// visée) : rose des vents icon_skills peinte, tournée
        /// selon le cap réel du personnage, nord en haut.</summary>
        public static void MarqueurJoueurMinimap(RectTransform zone,
            Vector2 v, Transform joueur, List<GameObject> points)
        {
            var ancre = new Vector2(0.5f + v.x * 0.5f,
                                    0.5f + v.y * 0.5f);
            // Fond or plein sous la rose : le marqueur se perdait
            // sur le fond sombre (QA 2026-12-17, un point pâle).
            var fond = UiFactory.Panel(zone, "JoueurFond",
                AubeliaPalette.GoldBright, ancre, ancre,
                new Vector2(-11, -11), new Vector2(11, 11));
            fond.raycastTarget = false;
            points.Add(fond.gameObject);
            var img = ImageHud(zone, "icon_skills", ancre, ancre,
                new Vector2(-18, -18), new Vector2(18, 18),
                preserverAspect: true);
            if (joueur != null)
            {
                var avant = joueur.forward;
                float cap = Mathf.Atan2(avant.x, avant.z)
                            * Mathf.Rad2Deg;
                img.rectTransform.localEulerAngles =
                    new Vector3(0, 0, -cap);
            }
            points.Add(img.gameObject);
        }

        // ---- Légendes (mêmes symboles partout, sens par carte) ----
        // 3 lignes courtes : l'ancienne ligne 2 (41 car.) wrappait
        // dans le cadre 228 et debordait sous la minimap
        // (Dave 2026-12-17).
        public const string LegendeMinimap =
            "! donneur · ? objectif\n" +
            "B boss · P portail · F forge\n" +
            "◆ gate · A auberge";
        public const string LegendeInterieur =
            "point doré = PNJ présent\n" +
            "point brun au sud = sortie";
        public const string LegendeMinimapMines =
            "◆ levier · A ascenseur\n" +
            "F palier sûr · ! PNJ\n" +
            "B boss · P portail";
        public const string LegendeGrandeCarte =
            "Légende : ! donneur · ? objectif · B boss · P portail · " +
            "◆ gate · F forge · A auberge · point doré = PNJ · " +
            "point crème = toi · nord en haut";
        public const string LegendeGrandeCarteMines =
            "Légende : ▶ étage courant · BOSS = boss-gate (10/20/30/" +
            "40/50) · palier sûr = ascenseur + repos (5/15/25/35/45)";
        public const string LegendeGrandeCarteEndgame =
            "Légende : ▶ zone courante / en cours · ◆ éveil fait · " +
            "contrat = répétable de la zone";
    }
}
