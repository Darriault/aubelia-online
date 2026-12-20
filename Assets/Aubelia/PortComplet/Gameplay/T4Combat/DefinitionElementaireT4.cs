using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.PhysiqueAudio;

namespace Aubelia.PortComplet.Gameplay.T4Combat
{
    /// <summary>Un monstre d'une carte : famille Godot + nom affiché local.</summary>
    [Serializable]
    public sealed class MonstreCarteT4
    {
        public string Famille;
        public string NomAffiche;
        public string IdQuete; // cible Tuer du lot quêtes T4
        public MonstreCarteT4(string famille, string nom, string idQuete)
        {
            Famille = famille;
            NomAffiche = nom;
            IdQuete = idQuete;
        }
    }

    /// <summary>
    /// Une carte du monde élémentaire (zones_elementaires.gd ZONES) :
    /// 6 principales enchaînées hiver -> foret_profonde -> braise ->
    /// brume -> pierre -> coeur, 12 branches rattachées par paires.
    /// Gate = obstacle element_env qui verrouille la suivante, clé =
    /// accordage de forge (glace/rosee, ronces/braise, brume/brume,
    /// rocher/pierre ; voir ElementsAccordagesAubelia).
    /// </summary>
    [Serializable]
    public sealed class CarteElementaireDefT4
    {
        public string Id;            // hiver, lac_miroir, ...
        public string Nom;
        public string Village;
        public int Niveau;
        public int Palier;           // matériaux 3-6 (UPGRADE_MATERIALS)
        public string Element;       // élément de tous les monstres de la carte
        public string Gate;          // glace/ronces/brume/rocher ou ""
        public string Parent;        // "" principale, sinon carte parente
        public string Cible;         // branche : farm/boss/puzzle/donjon
        public string BossNom;       // "" si pas de boss de branche
        public MonstreCarteT4[] Monstres; // 4 familles cyclées dans les packs

        public bool EstBranche => !string.IsNullOrEmpty(Parent);
        public string FlagGate => string.IsNullOrEmpty(Gate) ? ""
            : "element_env_" + Id + "_" + Gate;
        public string FlagBoss => Id == "coeur"
            ? "coeur_elementaire_vaincu"
            : string.IsNullOrEmpty(BossNom) ? "" : "boss_" + Id + "_vaincu";
    }

    /// <summary>
    /// Bestiaire et boss du monde élémentaire, repris de Godot :
    /// zones_elementaires.gd (ZONES, FAMILIES, _stats_for, _spawn_boss,
    /// _drop_tier_loot), game_data.gd UPGRADE_MATERIALS, element_env
    /// gates. Courbe _stats_for : PV 240 + (niv-15)*30, dégâts
    /// 11 + (niv-15)*0,5, XP 39 + (niv-15)*11 ; élite PV x2,2,
    /// dégâts +2, XP x2,6. Élément du monstre = élément de la carte
    /// (monster.element = cfg element, écrase FAMILY_ELEMENTS) ;
    /// faiblesses = fortContre du catalogue lu à l'envers (fort
    /// +50 %, faible 50 %, même élément 60 %). Butin : matériau de
    /// famille au palier de la carte (35 %, +12 % autre famille),
    /// élite garanti palier+1 (+60 % palier), boss les 3 familles
    /// palier 6 + palier de la carte ; or seulement sur les boss
    /// (400, Gardien du Cœur 800), comme Godot. Réapparition 13 s,
    /// élite 45 s, géant 120 s (jitter Godot non porté, couture).
    /// Les définitions produites sont des DefinitionMonstreT2 : le
    /// moteur MonstreT2 (IA, télégraphes, phases 66/33 %, événements
    /// T1/T2) est réutilisé tel quel, aucun fichier T2 modifié.
    /// Art : sprite de repli existant, art-adulte Godot à porter
    /// (chemins ArtGodot) — jamais présenté comme l'art final.
    /// </summary>
    public static class CatalogueElementaireT4
    {
        static MonstreCarteT4 M(string famille, string nom,
            string idQuete) => new MonstreCarteT4(famille, nom, idQuete);

        public static readonly CarteElementaireDefT4[] Cartes =
        {
            // ---- 6 cartes principales (chaîne, gates d'accordage) ----
            new CarteElementaireDefT4
            {
                Id = "hiver", Nom = "Val de Givre", Village = "Givreval",
                Niveau = 20, Palier = 3, Element = "eau", Gate = "glace",
                Monstres = new[]
                {
                    M("loup", "Loup des neiges", "loup_neiges"),
                    M("loutre", "Loutre des glaces", "loutre_glaces"),
                    M("slime_cristal", "Slime de givre", "slime_givre"),
                    M("chauve_souris", "Chauve-souris boréale", "chauve_souris_boreale"),
                },
            },
            new CarteElementaireDefT4
            {
                Id = "foret_profonde", Nom = "Forêt profonde",
                Village = "Racinebasse", Niveau = 24, Palier = 3,
                Element = "nature", Gate = "ronces",
                Monstres = new[]
                {
                    M("dryade", "Dryade profonde", "dryade_profonde"),
                    M("araignee", "Araignée des racines", "araignee_racines"),
                    M("loup", "Loup sylvestre", "loup_sylvestre"),
                    M("slime", "Slime de sève ancienne", "slime_seve_ancienne"),
                },
            },
            new CarteElementaireDefT4
            {
                Id = "braise", Nom = "Terres de braise",
                Village = "Cendrefour", Niveau = 28, Palier = 4,
                Element = "feu", Gate = "brume",
                Monstres = new[]
                {
                    M("slime_poussiere", "Slime de braise", "slime_braise"),
                    M("scarabee", "Scarabée de cendre", "scarabee_cendre"),
                    M("gobelin", "Gobelin des fournaises", "gobelin_fournaises"),
                    M("chauve_souris", "Chauve-souris de suie", "chauve_souris_suie"),
                },
            },
            new CarteElementaireDefT4
            {
                Id = "brume", Nom = "Marais de brume", Village = "Voilebas",
                Niveau = 32, Palier = 4, Element = "ombre", Gate = "rocher",
                Monstres = new[]
                {
                    M("araignee", "Araignée de brume", "araignee_brume"),
                    M("chauve_souris", "Chauve-souris spectrale", "chauve_souris_spectrale"),
                    M("rat", "Rat des marais", "rat_marais"),
                    M("dryade", "Dryade voilée", "dryade_voilee"),
                },
            },
            new CarteElementaireDefT4
            {
                Id = "pierre", Nom = "Hautes-Pierres",
                Village = "Taillebasse", Niveau = 36, Palier = 5,
                Element = "terre", Gate = "glace",
                Monstres = new[]
                {
                    M("scarabee", "Scarabée de granit", "scarabee_granit"),
                    M("rat", "Rat des éboulis", "rat_eboulis"),
                    M("gobelin", "Gobelin tailleur de pierre", "gobelin_tailleur"),
                    M("slime_poussiere", "Slime de gravier", "slime_gravier"),
                },
            },
            new CarteElementaireDefT4
            {
                Id = "coeur", Nom = "Cœur élémentaire",
                Village = "Seuil du Cœur", Niveau = 40, Palier = 6,
                Element = "lumiere", Gate = "",
                BossNom = "Gardien du Cœur élémentaire",
                Monstres = new[]
                {
                    M("slime_cristal", "Slime du Cœur", "slime_coeur"),
                    M("dryade", "Dryade primordiale", "dryade_primordiale"),
                    M("araignee", "Araignée du Cœur", "araignee_coeur"),
                    M("chauve_souris", "Chauve-souris d'aurore", "chauve_souris_aurore"),
                },
            },
            // ---- 12 branches (farm / boss / puzzle / donjon) ----
            new CarteElementaireDefT4
            {
                Id = "lac_miroir", Nom = "Lac Miroir",
                Village = "Camp du Lac Miroir", Niveau = 22, Palier = 3,
                Element = "eau", Parent = "hiver", Cible = "farm",
                Monstres = new[]
                {
                    M("loutre", "Loutre du lac miroir", "loutre_lac_miroir"),
                    M("slime_cristal", "Slime de banquise", "slime_banquise"),
                    M("loup", "Loup du lac", "loup_lac"),
                    M("chauve_souris", "Chauve-souris des glaces", "chauve_souris_glaces"),
                },
            },
            new CarteElementaireDefT4
            {
                Id = "crevasse_givre", Nom = "Crevasse de Givre",
                Village = "Abri de la Crevasse", Niveau = 24, Palier = 4,
                Element = "eau", Parent = "hiver", Cible = "boss",
                BossNom = "Mammouth de la Crevasse",
                Monstres = new[]
                {
                    M("loup", "Loup de crevasse", "loup_crevasse"),
                    M("slime_cristal", "Slime de crevasse", "slime_crevasse"),
                    M("loutre", "Loutre des profondeurs", "loutre_profondeurs"),
                    M("geant", "Géant de glace", "geant_glace"),
                },
            },
            new CarteElementaireDefT4
            {
                Id = "clairiere_seve", Nom = "Clairière de Sève",
                Village = "Camp de la Sève", Niveau = 26, Palier = 3,
                Element = "nature", Parent = "foret_profonde",
                Cible = "farm",
                Monstres = new[]
                {
                    M("dryade", "Dryade de sève", "dryade_seve"),
                    M("slime", "Slime de sève dorée", "slime_seve_doree"),
                    M("araignee", "Araignée des clairières", "araignee_clairieres"),
                    M("loup", "Loup de clairière", "loup_clairiere"),
                },
            },
            new CarteElementaireDefT4
            {
                Id = "nid_racines", Nom = "Nid des Racines",
                Village = "Camp du Nid", Niveau = 28, Palier = 4,
                Element = "nature", Gate = "ronces",
                Parent = "foret_profonde", Cible = "puzzle",
                Monstres = new[]
                {
                    M("araignee", "Araignée du nid", "araignee_nid"),
                    M("dryade", "Dryade des racines", "dryade_racines"),
                    M("slime", "Slime de mousse", "slime_mousse"),
                    M("loup", "Loup des racines", "loup_racines"),
                },
            },
            new CarteElementaireDefT4
            {
                Id = "champs_cendre", Nom = "Champs de Cendre",
                Village = "Camp des Champs", Niveau = 30, Palier = 4,
                Element = "feu", Parent = "braise", Cible = "farm",
                Monstres = new[]
                {
                    M("slime_poussiere", "Slime des champs de cendre", "slime_champs_cendre"),
                    M("scarabee", "Scarabée des champs", "scarabee_champs"),
                    M("gobelin", "Gobelin moissonneur", "gobelin_moissonneur"),
                    M("chauve_souris", "Chauve-souris des champs", "chauve_souris_champs"),
                },
            },
            new CarteElementaireDefT4
            {
                Id = "fournaise_ancienne", Nom = "Fournaise Ancienne",
                Village = "Abri de la Fournaise", Niveau = 32, Palier = 5,
                Element = "feu", Parent = "braise", Cible = "boss",
                BossNom = "Cœur de Fournaise",
                Monstres = new[]
                {
                    M("gobelin", "Gobelin fondeur", "gobelin_fondeur"),
                    M("scarabee", "Scarabée de magma", "scarabee_magma"),
                    M("slime_poussiere", "Slime de magma", "slime_magma"),
                    M("geant", "Géant de scories", "geant_scories"),
                },
            },
            new CarteElementaireDefT4
            {
                Id = "tourbieres_voile", Nom = "Tourbières du Voile",
                Village = "Camp des Tourbières", Niveau = 34, Palier = 4,
                Element = "ombre", Parent = "brume", Cible = "farm",
                Monstres = new[]
                {
                    M("rat", "Rat des tourbières", "rat_tourbieres"),
                    M("araignee", "Araignée des tourbières", "araignee_tourbieres"),
                    M("dryade", "Dryade des tourbières", "dryade_tourbieres"),
                    M("chauve_souris", "Chauve-souris des tourbières", "chauve_souris_tourbieres"),
                },
            },
            new CarteElementaireDefT4
            {
                Id = "voile_perdu", Nom = "Voile Perdu",
                Village = "Camp du Voile Perdu", Niveau = 36, Palier = 5,
                Element = "ombre", Gate = "brume", Parent = "brume",
                Cible = "puzzle",
                Monstres = new[]
                {
                    M("chauve_souris", "Chauve-souris du voile perdu", "chauve_souris_voile_perdu"),
                    M("araignee", "Araignée spectrale", "araignee_spectrale"),
                    M("rat", "Rat spectral", "rat_spectral"),
                    M("dryade", "Dryade perdue", "dryade_perdue"),
                },
            },
            new CarteElementaireDefT4
            {
                Id = "carriere_adamantite", Nom = "Carrière d'Adamantite",
                Village = "Camp de la Carrière", Niveau = 38, Palier = 5,
                Element = "terre", Parent = "pierre", Cible = "farm",
                Monstres = new[]
                {
                    M("scarabee", "Scarabée de carrière", "scarabee_carriere"),
                    M("rat", "Rat de carrière", "rat_carriere"),
                    M("gobelin", "Gobelin carrier", "gobelin_carrier"),
                    M("slime_poussiere", "Slime de poussière de carrière", "slime_poussiere_carriere"),
                },
            },
            new CarteElementaireDefT4
            {
                Id = "tombe_tailleur", Nom = "Tombe du Tailleur",
                Village = "Camp de la Tombe", Niveau = 40, Palier = 6,
                Element = "terre", Parent = "pierre", Cible = "donjon",
                BossNom = "Gardien de la Tombe",
                Monstres = new[]
                {
                    M("scarabee", "Scarabée funéraire", "scarabee_funeraire"),
                    M("gobelin", "Gobelin pillard de tombe", "gobelin_pillard_tombe"),
                    M("rat", "Rat des cryptes de pierre", "rat_cryptes_pierre"),
                    M("geant", "Géant funéraire", "geant_funeraire"),
                },
            },
            new CarteElementaireDefT4
            {
                Id = "jardins_aurore", Nom = "Jardins d'Aurore",
                Village = "Camp des Jardins", Niveau = 42, Palier = 6,
                Element = "lumiere", Parent = "coeur", Cible = "farm",
                Monstres = new[]
                {
                    M("dryade", "Dryade d'aurore", "dryade_aurore"),
                    M("slime_cristal", "Slime d'aurore", "slime_aurore"),
                    M("araignee", "Araignée d'aurore", "araignee_aurore"),
                    M("chauve_souris", "Chauve-souris d'aurore vive", "chauve_souris_aurore_vive"),
                },
            },
            new CarteElementaireDefT4
            {
                Id = "sanctuaire_sept", Nom = "Sanctuaire des Sept",
                Village = "Camp du Sanctuaire", Niveau = 44, Palier = 6,
                Element = "lumiere", Parent = "coeur", Cible = "donjon",
                BossNom = "Septième Gardien",
                Monstres = new[]
                {
                    M("slime_cristal", "Slime des Sept", "slime_sept"),
                    M("dryade", "Dryade des Sept", "dryade_sept"),
                    M("araignee", "Araignée des Sept", "araignee_sept"),
                    M("geant", "Géant des Sept", "geant_sept"),
                },
            },
        };

        public static CarteElementaireDefT4 Carte(string id)
        {
            foreach (var c in Cartes)
                if (c.Id == id) return c;
            return null;
        }

        // UPGRADE_MATERIALS (game_data.gd), paliers 1-6, 3 familles.
        public static readonly string[] Minerais =
        {
            "minerai_fer", "minerai_acier_noir", "minerai_argent_lunaire",
            "minerai_orichalque", "minerai_adamantite", "coeur_montagne",
        };
        public static readonly string[] Cuirs =
        {
            "cuir", "cuir_renforce", "cuir_loup", "cuir_ombre",
            "cuir_draconique", "cuir_primordial",
        };
        public static readonly string[] Cristaux =
        {
            "eclat_cristal", "cristal_brume", "cristal_azur",
            "cristal_royal", "cristal_astral", "coeur_etoile",
        };

        public static string Materiau(string familleMateriau, int palier)
        {
            int t = Mathf.Clamp(palier, 1, 6) - 1;
            switch (familleMateriau)
            {
                case "cuir": return Cuirs[t];
                case "cristal": return Cristaux[t];
                default: return Minerais[t];
            }
        }

        struct BaseFamilleT4
        {
            public ComportementMonstreT2 Comportement;
            public float VitessePx;
            public string Materiau; // cuir / minerai / cristal (FAMILIES)
            public float Hauteur;
            public string Repli;
            public string ArtGodot;
        }

        // zones_elementaires.gd FAMILIES (behavior/speed/material) +
        // art_adulte.gd MONSTER_ART. "harass" (gobelin) = encercle et
        // frappe, le plus proche des comportements T2 existants.
        static readonly Dictionary<string, BaseFamilleT4> Familles =
            new Dictionary<string, BaseFamilleT4>
        {
            { "loup", new BaseFamilleT4 {
                Comportement = ComportementMonstreT2.Encercle,
                VitessePx = 58f, Materiau = "cuir", Hauteur = 0.95f,
                Repli = "lapin_des_pres",
                ArtGodot = "assets/art-adulte/monstres/loup-berges-face.png" } },
            { "loutre", new BaseFamilleT4 {
                Comportement = ComportementMonstreT2.Charge,
                VitessePx = 46f, Materiau = "cuir", Hauteur = 0.8f,
                Repli = "lapin_des_pres",
                ArtGodot = "assets/art-adulte/monstres/loutre-vase-face.png" } },
            { "dryade", new BaseFamilleT4 {
                Comportement = ComportementMonstreT2.Crache,
                VitessePx = 42f, Materiau = "cuir", Hauteur = 1.9f,
                Repli = "gobelin",
                ArtGodot = "assets/art-adulte/monstres/dryade-corrompue-face.png" } },
            { "araignee", new BaseFamilleT4 {
                Comportement = ComportementMonstreT2.Toile,
                VitessePx = 50f, Materiau = "cuir", Hauteur = 1.0f,
                Repli = "gobelin",
                ArtGodot = "assets/art-adulte/monstres/araignee-canopees-face.png" } },
            { "gobelin", new BaseFamilleT4 {
                Comportement = ComportementMonstreT2.Encercle,
                VitessePx = 54f, Materiau = "cuir", Hauteur = 1.55f,
                Repli = "gobelin",
                ArtGodot = "assets/art-adulte/monstres/gobelin-ramasseur-face.png" } },
            { "rat", new BaseFamilleT4 {
                Comportement = ComportementMonstreT2.Grignote,
                VitessePx = 58f, Materiau = "minerai", Hauteur = 0.55f,
                Repli = "lapin_des_pres",
                ArtGodot = "assets/art-adulte/monstres/rat-galeries-face.png" } },
            { "scarabee", new BaseFamilleT4 {
                Comportement = ComportementMonstreT2.Charge,
                VitessePx = 40f, Materiau = "minerai", Hauteur = 0.7f,
                Repli = "lapin_des_pres",
                ArtGodot = "assets/art-adulte/monstres/scarabee-champs-face.png" } },
            { "slime", new BaseFamilleT4 {
                Comportement = ComportementMonstreT2.Errance,
                VitessePx = 30f, Materiau = "cristal", Hauteur = 0.85f,
                Repli = "slime",
                ArtGodot = "assets/art-adulte/monstres/slime-seve-face.png" } },
            { "slime_poussiere", new BaseFamilleT4 {
                Comportement = ComportementMonstreT2.Errance,
                VitessePx = 32f, Materiau = "minerai", Hauteur = 0.85f,
                Repli = "slime",
                ArtGodot = "assets/art-adulte/monstres/slime-poussiere-face.png" } },
            { "slime_cristal", new BaseFamilleT4 {
                Comportement = ComportementMonstreT2.Eclat,
                VitessePx = 30f, Materiau = "cristal", Hauteur = 0.95f,
                Repli = "slime",
                ArtGodot = "assets/art-adulte/monstres/slime-cristal-face.png" } },
            { "chauve_souris", new BaseFamilleT4 {
                Comportement = ComportementMonstreT2.Plongeon,
                VitessePx = 76f, Materiau = "cristal", Hauteur = 0.7f,
                Repli = "lapin_des_pres",
                ArtGodot = "assets/art-adulte/monstres/chauve-souris-face.png" } },
            { "geant", new BaseFamilleT4 {
                Comportement = ComportementMonstreT2.Charge,
                VitessePx = 38f, Materiau = "minerai", Hauteur = 2.6f,
                Repli = "gobelin",
                ArtGodot = "assets/art-adulte/monstres/geant-broyeur-face.png" } },
            { "gardien", new BaseFamilleT4 {
                Comportement = ComportementMonstreT2.Charge,
                VitessePx = 44f, Materiau = "cristal", Hauteur = 2.8f,
                Repli = "gobelin",
                ArtGodot = "assets/art-adulte/monstres/gardien-profondeurs-face.png" } },
        };

        public static IReadOnlyCollection<string> FamillesConnues =>
            Familles.Keys;

        /// <summary>Faiblesses d'un élément défensif (fortContre à l'envers).</summary>
        public static string[] FaiblessesPour(string element)
        {
            switch (element)
            {
                case "nature": return new[] { "feu", "vent" };
                case "eau": return new[] { "vent", "nature" };
                case "ombre": return new[] { "lumiere" }; // fortContre Godot (T2/T3 affichaient feu+lumiere)
                case "terre": return new[] { "eau", "nature" };
                case "vent": return new[] { "terre" };
                case "feu": return new[] { "eau", "terre" };
                case "lumiere": return new[] { "ombre" };
                default: return Array.Empty<string>();
            }
        }

        /// <summary>
        /// Accordage conseillé contre une carte : celui dont l'élément
        /// est une faiblesse de la carte (braise/feu, rosee/eau,
        /// brume/ombre, pierre/terre). "" quand la faiblesse n'a pas
        /// d'accordage (nature/vent/lumiere : sorts et essence).
        /// </summary>
        public static string AccordageConseille(CarteElementaireDefT4 carte)
        {
            foreach (string faiblesse in FaiblessesPour(carte.Element))
            {
                switch (faiblesse)
                {
                    case "feu": return "braise";
                    case "eau": return "rosee";
                    case "ombre": return "brume";
                    case "terre": return "pierre";
                }
            }
            return "";
        }

        /// <summary>Accordage qui ouvre la gate de la carte ("" si aucune).</summary>
        public static string AccordageGate(CarteElementaireDefT4 carte)
        {
            switch (carte.Gate)
            {
                case "glace": return "rosee";
                case "ronces": return "braise";
                case "brume": return "brume";
                case "rocher": return "pierre";
                default: return "";
            }
        }

        // round() GDScript : moitié vers le haut, pas l'arrondi bancaire.
        static int ArrondirGodot(float v) => Mathf.FloorToInt(v + 0.5f);

        /// <summary>Courbe _stats_for Godot (niveau, élite).</summary>
        public static void StatsPour(int niveau, bool elite,
            out int pv, out int degats, out int experience)
        {
            pv = ArrondirGodot(240f + (niveau - 15) * 30f);
            degats = ArrondirGodot(11f + (niveau - 15) * 0.5f);
            experience = ArrondirGodot(39f + (niveau - 15) * 11f);
            if (elite)
            {
                pv = ArrondirGodot(pv * 2.2f);
                degats += 2;
                experience = ArrondirGodot(experience * 2.6f);
            }
        }

        static float PorteePour(ComportementMonstreT2 c)
        {
            switch (c)
            {
                case ComportementMonstreT2.Crache: return 9f;
                case ComportementMonstreT2.Plongeon: return 6f;
                case ComportementMonstreT2.Charge: return 8f;
                case ComportementMonstreT2.Toile: return 6f;
                case ComportementMonstreT2.Eclat: return 2.6f;
                default: return 1.6f;
            }
        }

        static DefinitionMonstreT2 Base(CarteElementaireDefT4 carte,
            string famille, string nomAffiche, int niveau, bool elite,
            bool boss)
        {
            if (!Familles.TryGetValue(famille, out var b))
                throw new ArgumentException(
                    "Famille élémentaire inconnue : " + famille);
            StatsPour(niveau, elite, out int pv, out int degats,
                out int experience);
            if (elite && !boss &&
                !nomAffiche.Contains("élite"))
                nomAffiche += " (élite)";
            return new DefinitionMonstreT2
            {
                Id = famille, NomAffiche = nomAffiche, ZoneId = carte.Id,
                Niveau = niveau, PvMax = pv, Degats = degats,
                Experience = experience, Comportement = b.Comportement,
                // Godot : l'élément de la carte écrase celui de la famille.
                Element = carte.Element,
                Faiblesses = FaiblessesPour(carte.Element),
                VitesseMarche = b.VitessePx / 16f * 0.45f,
                VitessePoursuite = b.VitessePx / 16f,
                RayonAggro = (boss ? 110f : 95f) / 16f,
                RayonLaisse = boss ? 26f : 20f,
                PorteeAttaque = PorteePour(b.Comportement),
                DelaiAttaque = boss ? 4.5f : 3f,
                // V11 : élite lisible partout (donjon, pack,
                // gate) — silhouette +25 % et libellé, posés ici
                // une seule fois. Boss inchangé.
                Hauteur = boss ? Mathf.Max(b.Hauteur, 2.6f)
                    : elite ? b.Hauteur * 1.25f : b.Hauteur,
                HauteurCorpsPx = 84f,
                DossierSpriteRepli = b.Repli, ArtGodot = b.ArtGodot,
                Elite = elite, Boss = boss,
                // _on_monster_died : 13 s, élite 45 s, géant 120 s.
                DelaiReapparition = boss ? 0f
                    : famille == "geant" ? 120f : elite ? 45f : 13f,
                OrMin = 0, OrMax = 0, // or Godot : boss seulement
            };
        }

        static (string, float)[] ButinMonstre(CarteElementaireDefT4 carte,
            string famille, bool elite)
        {
            string materiau = Familles[famille].Materiau;
            var butin = new List<(string, float)>();
            if (elite)
            {
                // _drop_tier_loot : palier+1 garanti (plafonné 6 par
                // Materiau), +60 % palier de la carte.
                butin.Add((Materiau(materiau, carte.Palier + 1), 1f));
                butin.Add((Materiau(materiau, carte.Palier), 0.6f));
            }
            else
            {
                butin.Add((Materiau(materiau, carte.Palier), 0.35f));
                // 12 % : une des deux autres familles, même palier.
                string autre = materiau == "minerai" ? "cuir" : "minerai";
                butin.Add((Materiau(autre, carte.Palier), 0.12f));
            }
            return butin.ToArray();
        }

        /// <summary>
        /// Monstre d'un pack de la carte (index cyclé dans les 4
        /// familles, comme _spawn_monsters). Donjon Godot : un pack
        /// sur deux en élites (cible donjon) — l'appelant décide.
        /// </summary>
        public static DefinitionMonstreT2 CreerMonstre(
            CarteElementaireDefT4 carte, int index, bool elite,
            bool eprouve, int niveauOverride = 0)
        {
            var m = carte.Monstres[
                ((index % carte.Monstres.Length) + carte.Monstres.Length)
                % carte.Monstres.Length];
            // niveauOverride : le lot quêtes T4 reséquence les cartes
            // en 35-50 (PLAN T4) là où Godot les ouvrait en 20-44 ;
            // la courbe _stats_for suit le niveau demandé.
            var def = Base(carte, m.Famille, m.NomAffiche,
                niveauOverride > 0 ? niveauOverride : carte.Niveau,
                elite, false);
            def.IdQuete = m.IdQuete;
            def.ButinChance = ButinMonstre(carte, m.Famille, elite);
            if (eprouve) AppliquerEprouve(def);
            return def;
        }

        /// <summary>
        /// Élite gardienne de la gate (ou de l'arène au Cœur) :
        /// niveau carte +2, première famille, géant à pierre/coeur.
        /// </summary>
        public static DefinitionMonstreT2 CreerEliteGate(
            CarteElementaireDefT4 carte, bool eprouve,
            int niveauOverride = 0)
        {
            string famille = carte.Monstres[0].Famille;
            string nom = carte.Monstres[0].NomAffiche;
            if (carte.Id == "pierre")
            {
                famille = "geant";
                nom = "Géant de pierre";
            }
            else if (carte.Id == "coeur")
            {
                famille = "geant";
                nom = "Géant primordial";
            }
            var def = Base(carte, famille, nom,
                (niveauOverride > 0 ? niveauOverride : carte.Niveau) + 2,
                true, false);
            // Hauteur +25 % et « (élite) » : posés dans Base()
            // (v11, doublon retiré ici — avant, les élites de
            // donjon/pack n'avaient ni l'un ni l'autre).
            def.IdQuete = IdQueteEliteGate(carte);
            def.ButinChance = ButinMonstre(carte, famille, true);
            if (eprouve) AppliquerEprouve(def);
            return def;
        }

        /// <summary>Id quête T4 du gardien de gate de la carte.</summary>
        public static string IdQueteEliteGate(CarteElementaireDefT4 carte)
        {
            switch (carte.Id)
            {
                case "hiver": return "gardien_glace";
                case "foret_profonde": return "mere_racines";
                case "braise": return "veilleur_suie";
                case "brume": return "dormeur_col";
                case "pierre": return "geant_granit";
                case "coeur": return "geant_primordial";
                default: return "elite_" + carte.Id;
            }
        }

        /// <summary>Id quête T4 du boss de la carte.</summary>
        public static string IdQueteBoss(CarteElementaireDefT4 carte)
        {
            switch (carte.Id)
            {
                case "coeur": return "gardien_coeur_elementaire";
                case "crevasse_givre": return "mammouth_crevasse";
                case "fournaise_ancienne": return "coeur_fournaise";
                case "tombe_tailleur": return "gardien_tombe";
                case "sanctuaire_sept": return "septieme_gardien";
                default: return "boss_" + carte.Id;
            }
        }

        /// <summary>
        /// Boss de la carte (_spawn_boss) : niveau carte +6,
        /// PV = base x14, dégâts +8, XP x12, or 400. Cœur : Gardien
        /// du Cœur élémentaire niveau 46, 16000 PV, 34 dégâts,
        /// 2500 XP, 800 or (stats Godot exactes). Butin garanti :
        /// les 3 familles de matériaux palier 6 + palier de la carte.
        /// Pas de réapparition : flag boss_<carte>_vaincu /
        /// coeur_elementaire_vaincu, l'appelant ne repose pas un boss
        /// déjà vaincu (BossElementairesT4).
        /// </summary>
        public static DefinitionMonstreT2 CreerBoss(
            CarteElementaireDefT4 carte, bool eprouve)
        {
            if (string.IsNullOrEmpty(carte.BossNom))
                throw new ArgumentException(
                    "Pas de boss sur la carte " + carte.Id);
            var def = Base(carte, "gardien", carte.BossNom,
                carte.Niveau + 6, true, true);
            int niveau = carte.Niveau + 6;
            def.PvMax = (int)(240f + (niveau - 15) * 30f) * 14;
            def.Degats = ArrondirGodot(11f + (niveau - 15) * 0.5f) + 8;
            def.Experience = ArrondirGodot(39f + (niveau - 15) * 11f) * 12;
            def.OrMin = def.OrMax = 400;
            def.IdQuete = IdQueteBoss(carte);
            if (carte.Id == "coeur")
            {
                def.Niveau = 46;
                def.PvMax = 16000;
                def.Degats = 34;
                def.Experience = 2500;
                def.OrMin = def.OrMax = 800;
            }
            var garanti = new List<LigneButinT1>();
            foreach (string famille in new[] { "minerai", "cuir", "cristal" })
            {
                garanti.Add(new LigneButinT1(Materiau(famille, 6), 1));
                garanti.Add(new LigneButinT1(
                    Materiau(famille, carte.Palier), 1));
            }
            def.ButinGaranti = garanti.ToArray();
            if (eprouve) AppliquerEprouve(def);
            return def;
        }

        /// <summary>
        /// Éprouvé (dungeon_scale Godot, déblocage niveau 17) :
        /// PV x1,35, dégâts +2, XP/or x1,5. Sans le matériau bonus
        /// des Mines (palier d'étage), qui n'a pas de sens ici.
        /// </summary>
        public static void AppliquerEprouve(DefinitionMonstreT2 def)
        {
            def.PvMax = Mathf.RoundToInt(def.PvMax * 1.35f);
            def.Degats += 2;
            def.Experience = Mathf.RoundToInt(def.Experience * 1.5f);
            def.OrMin = Mathf.RoundToInt(def.OrMin * 1.5f);
            def.OrMax = Mathf.RoundToInt(def.OrMax * 1.5f);
        }
    }

    /// <summary>
    /// Flags des boss élémentaires vaincus (boss_<carte>_vaincu,
    /// coeur_elementaire_vaincu Godot) : un boss vaincu ne réapparaît
    /// pas. Persistance sauvegarde hors lot : l'intégration lit
    /// FlagsVaincus et réinjecte via Restaurer, comme GatesMinesT3.
    /// </summary>
    public static class BossElementairesT4
    {
        static readonly HashSet<string> _vaincus = new HashSet<string>();

        public static bool EstVaincu(CarteElementaireDefT4 carte) =>
            !string.IsNullOrEmpty(carte.FlagBoss)
            && _vaincus.Contains(carte.FlagBoss);

        public static IReadOnlyCollection<string> FlagsVaincus => _vaincus;

        /// <summary>Victoire sur un boss ; true si première victoire.</summary>
        public static bool MarquerVaincu(CarteElementaireDefT4 carte,
            Vector3 position)
        {
            if (string.IsNullOrEmpty(carte.FlagBoss)) return false;
            bool premiere = _vaincus.Add(carte.FlagBoss);
            EvenementsCombatT4.PublierBossElementaire(
                new BossElementaireVaincuT4
                {
                    MonstreId = CatalogueElementaireT4.IdQueteBoss(carte),
                    NomAffiche = carte.BossNom, CarteId = carte.Id,
                    FlagGodot = carte.FlagBoss,
                    PremiereVictoire = premiere, Position = position,
                });
            return premiere;
        }

        public static void Restaurer(IEnumerable<string> flags)
        {
            _vaincus.Clear();
            if (flags == null) return;
            foreach (string f in flags)
                if (!string.IsNullOrEmpty(f)) _vaincus.Add(f);
        }
    }
}
