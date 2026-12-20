using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Combat;

namespace Aubelia.PortComplet.Gameplay.T3Combat
{
    /// <summary>Une tranche de 10 étages des Mines (game_data.gd MINES_TRANCHES).</summary>
    [Serializable]
    public sealed class TrancheMinesT3
    {
        public int Debut, Fin, EtageBoss, PalierSur, Ascenseur;
        public string NomBoss;
        public int NiveauBoss, PvBoss, DegatsBoss, ExperienceBoss, OrBoss;
        public int PalierMinerai, PalierCristal; // 1-6, UPGRADE_MATERIALS
    }

    /// <summary>
    /// Bestiaire et boss des Mines étages 1-50, repris de Godot :
    /// mines.gd MONSTER_DEFS (rat 6/105, slime de poussière 7/125,
    /// chauve-souris 8/80, slime de cristal 10/175), courbe de
    /// profondeur +4,5 % PV/dégâts/XP par étage et niveau
    /// +(étage-10)/2 au-delà de 10, familles par profondeur (étages
    /// 8-9 et 21+ : cristal), game_data.gd MINES_TRANCHES (5 boss-gates
    /// 10/20/30/40/50), paliers de minerai/cristal par étage et
    /// difficulté Éprouvé (PV ×1,35, dégâts +2, XP ×1,5, or ×1,5).
    /// Éléments monster.gd FAMILY_ELEMENTS : rat ombre, poussière
    /// terre, chauve-souris vent, cristal terre, gardien terre ;
    /// faiblesses = fortContre du catalogue (fort +50 %).
    /// Les définitions produites sont des DefinitionMonstreT2 : le
    /// moteur MonstreT2 (IA, télégraphes, phases 66/33 %, événements
    /// T1/T2) est réutilisé tel quel, aucun fichier T2 modifié.
    /// Art : sprite de repli existant, art-adulte Godot à porter
    /// (chemins ArtGodot) — jamais présenté comme l'art final.
    /// </summary>
    public static class CatalogueMinesT3
    {
        public const int EtageMax = 50;
        public const int NiveauDeblocageEprouve = 17;

        public static readonly TrancheMinesT3[] Tranches =
        {
            new TrancheMinesT3 { Debut = 1, Fin = 10, EtageBoss = 10,
                PalierSur = 5, Ascenseur = 9, NomBoss = "Gardien des profondeurs",
                NiveauBoss = 15, PvBoss = 3400, DegatsBoss = 11,
                ExperienceBoss = 450, OrBoss = 60,
                PalierMinerai = 4, PalierCristal = 4 },
            new TrancheMinesT3 { Debut = 11, Fin = 20, EtageBoss = 20,
                PalierSur = 15, Ascenseur = 19, NomBoss = "Seigneur d'adamantite",
                NiveauBoss = 25, PvBoss = 6500, DegatsBoss = 17,
                ExperienceBoss = 1100, OrBoss = 180,
                PalierMinerai = 5, PalierCristal = 5 },
            new TrancheMinesT3 { Debut = 21, Fin = 30, EtageBoss = 30,
                PalierSur = 25, Ascenseur = 29, NomBoss = "Titan du cœur de montagne",
                NiveauBoss = 35, PvBoss = 10500, DegatsBoss = 24,
                ExperienceBoss = 2200, OrBoss = 380,
                PalierMinerai = 6, PalierCristal = 5 },
            new TrancheMinesT3 { Debut = 31, Fin = 40, EtageBoss = 40,
                PalierSur = 35, Ascenseur = 39, NomBoss = "Veilleur d'obsidienne",
                NiveauBoss = 44, PvBoss = 15500, DegatsBoss = 32,
                ExperienceBoss = 3800, OrBoss = 700,
                PalierMinerai = 6, PalierCristal = 6 },
            new TrancheMinesT3 { Debut = 41, Fin = 50, EtageBoss = 50,
                PalierSur = 45, Ascenseur = 49, NomBoss = "Roi des profondeurs",
                NiveauBoss = 52, PvBoss = 22000, DegatsBoss = 42,
                ExperienceBoss = 6500, OrBoss = 1400,
                PalierMinerai = 6, PalierCristal = 6 },
        };

        // UPGRADE_MATERIALS (game_data.gd), paliers 1-6.
        public static readonly string[] Minerais =
        {
            "minerai_fer", "minerai_acier_noir", "minerai_argent_lunaire",
            "minerai_orichalque", "minerai_adamantite", "coeur_montagne",
        };
        public static readonly string[] Cristaux =
        {
            "eclat_cristal", "cristal_brume", "cristal_azur",
            "cristal_royal", "cristal_astral", "coeur_etoile",
        };

        public static TrancheMinesT3 TranchePour(int etage)
        {
            etage = Mathf.Clamp(etage, 1, EtageMax);
            foreach (var t in Tranches)
                if (etage >= t.Debut && etage <= t.Fin) return t;
            return Tranches[Tranches.Length - 1];
        }

        public static bool EstEtageBoss(int etage) =>
            etage > 0 && etage % 10 == 0 && etage <= EtageMax;

        public static bool EstPalierSur(int etage) => etage % 10 == 5;

        // mines_ore_tier_for_floor / mines_crystal_tier_for_floor (Godot).
        public static int PalierMineraiPour(int etage)
        {
            if (etage <= 5) return 1;
            if (etage <= 7) return 2;
            if (etage <= 9) return 3;
            if (etage <= 15) return 4;
            if (etage <= 30) return 5;
            return 6;
        }

        public static int PalierCristalPour(int etage)
        {
            if (etage <= 8) return 1;
            if (etage <= 9) return 2;
            if (etage <= 15) return 3;
            if (etage <= 20) return 4;
            if (etage <= 35) return 5;
            return 6;
        }

        struct BaseFamille
        {
            public string Nom, Element, ArtGodot, Repli;
            public int Niveau, Pv, Degats, Experience;
            public float VitessePx, AggroPx, Hauteur;
            public ComportementMonstreT2 Comportement;
        }

        // mines.gd MONSTER_DEFS + monster.gd FAMILY_ELEMENTS.
        static readonly Dictionary<string, BaseFamille> Familles =
            new Dictionary<string, BaseFamille>
        {
            { "rat", new BaseFamille { Nom = "Rat des galeries", Niveau = 6,
                Pv = 105, Degats = 6, Experience = 19, VitessePx = 55f,
                AggroPx = 70f, Element = "ombre", Hauteur = 0.65f,
                Comportement = ComportementMonstreT2.Grignote, Repli = "lapin_des_pres",
                ArtGodot = "assets/art-adulte/monstres/rat-galeries-face.png" } },
            { "slime_poussiere", new BaseFamille { Nom = "Slime de poussière",
                Niveau = 7, Pv = 125, Degats = 7, Experience = 23,
                VitessePx = 30f, AggroPx = 60f, Element = "terre",
                Hauteur = 0.8f, Comportement = ComportementMonstreT2.Errance,
                Repli = "slime",
                ArtGodot = "assets/art-adulte/monstres/slime-poussiere-face.png" } },
            { "chauve_souris", new BaseFamille { Nom = "Chauve-souris",
                Niveau = 8, Pv = 80, Degats = 6, Experience = 23,
                VitessePx = 72f, AggroPx = 90f, Element = "vent",
                Hauteur = 0.7f, Comportement = ComportementMonstreT2.Plongeon,
                Repli = "lapin_des_pres",
                ArtGodot = "assets/art-adulte/monstres/chauve-souris-face.png" } },
            { "slime_cristal", new BaseFamille { Nom = "Slime de cristal",
                Niveau = 10, Pv = 175, Degats = 9, Experience = 35,
                VitessePx = 28f, AggroPx = 60f, Element = "terre",
                Hauteur = 0.9f, Comportement = ComportementMonstreT2.Eclat,
                Repli = "slime",
                ArtGodot = "assets/art-adulte/monstres/slime-cristal-face.png" } },
        };

        public static IReadOnlyCollection<string> FamillesConnues => Familles.Keys;

        static string[] FaiblessesPour(string element)
        {
            // fortContre du catalogue, lu à l'envers (défense -> attaquants forts).
            switch (element)
            {
                case "nature": return new[] { "feu", "vent" };
                case "eau": return new[] { "vent", "nature" };
                case "ombre": return new[] { "lumiere" }; // catalogue : feu x1,0 (audit 2026-12-16)
                case "terre": return new[] { "eau", "nature" };
                case "vent": return new[] { "terre" };
                case "feu": return new[] { "eau", "terre" };
                case "lumiere": return new[] { "ombre" };
                default: return Array.Empty<string>();
            }
        }

        /// <summary>
        /// Familles d'un étage (mines.gd _spawn_monsters) : 3 packs
        /// lâches, cristal aux étages 8-9 et dès 21, palier sûr vide,
        /// étage boss = boss seul (adds seulement en phases).
        /// </summary>
        public static string[] FamillesPourEtage(int etage)
        {
            if (EstPalierSur(etage) || EstEtageBoss(etage))
                return Array.Empty<string>();
            int u = etage % 10;
            if (u == 8 || u == 9 || etage >= 21)
                // Rat inclus en profondeur : sans lui, taupe_argent /
                // taupe_adamantite (cibles quêtes) ne spawnaient jamais
                // (validation intégration 2026-12-16, 2 erreurs).
                return new[] { "rat", "slime_cristal", "chauve_souris",
                               "slime_poussiere" };
            return new[] { "rat", "slime_poussiere", "chauve_souris" };
        }

        /// <summary>Définition d'un monstre des Mines à un étage donné.</summary>
        public static DefinitionMonstreT2 CreerMonstre(string famille, int etage,
            bool eprouve)
        {
            etage = Mathf.Clamp(etage, 1, EtageMax);
            if (!Familles.TryGetValue(famille, out var b))
                throw new ArgumentException("Famille Mines inconnue : " + famille);
            // Courbe Godot : +4,5 % par étage, niveau +(étage-10)/2 après 10.
            float mult = 1f + 0.045f * (etage - 1);
            int niveau = b.Niveau + (etage > 10 ? (etage - 10) / 2 : 0);
            var def = new DefinitionMonstreT2
            {
                Id = famille, NomAffiche = b.Nom, ZoneId = "mines",
                Niveau = niveau,
                PvMax = Mathf.RoundToInt(b.Pv * mult),
                Degats = Mathf.RoundToInt(b.Degats * mult),
                Experience = Mathf.RoundToInt(b.Experience * mult),
                Comportement = b.Comportement, Element = b.Element,
                Faiblesses = FaiblessesPour(b.Element),
                VitesseMarche = b.VitessePx / 16f * 0.45f,
                VitessePoursuite = b.VitessePx / 16f,
                RayonAggro = b.AggroPx / 16f, RayonLaisse = 18f,
                PorteeAttaque = PorteePour(b.Comportement),
                DelaiAttaque = 3f, Hauteur = b.Hauteur, HauteurCorpsPx = 84f,
                DossierSpriteRepli = b.Repli, ArtGodot = b.ArtGodot,
                DelaiReapparition = 14f, // mines.gd : 14 ± 3 s
                OrMin = 4 + niveau, OrMax = 8 + niveau * 2,
                ButinChance = ButinPour(famille, etage),
            };
            if (eprouve) AppliquerEprouve(def, etage);
            return def;
        }

        static float PorteePour(ComportementMonstreT2 c)
        {
            switch (c)
            {
                case ComportementMonstreT2.Plongeon: return 6f;
                case ComportementMonstreT2.Eclat: return 2.6f;
                default: return 1.6f;
            }
        }

        static (string, float)[] ButinPour(string famille, int etage)
        {
            // Matériaux par palier : le minerai/cristal de l'étage peut
            // tomber sur les monstres, les filons restent la source sûre.
            string minerai = Minerais[PalierMineraiPour(etage) - 1];
            string cristal = Cristaux[PalierCristalPour(etage) - 1];
            switch (famille)
            {
                case "slime_cristal":
                    return new[] { (cristal, 0.35f), ("eclat_cristal", 0.30f) };
                case "slime_poussiere":
                    return new[] { (minerai, 0.18f) };
                case "rat":
                    return new[] { ("cuir", 0.25f), (minerai, 0.08f) };
                default:
                    return new[] { (cristal, 0.06f) };
            }
        }

        /// <summary>
        /// Boss-gate d'une tranche (stats exactes MINES_TRANCHES) :
        /// charge télégraphiée (behavior "charge" Godot), phases
        /// 66/33 % du moteur MonstreT2 + spéciales BossMinesT3.
        /// Butin garanti : minerai et cristal du palier de la tranche.
        /// </summary>
        public static DefinitionMonstreT2 CreerBoss(int etageBoss, bool eprouve)
        {
            var t = TranchePour(etageBoss);
            var def = new DefinitionMonstreT2
            {
                Id = "gardien", IdQuete = "gardien_" + t.EtageBoss,
                NomAffiche = t.NomBoss, ZoneId = "mines",
                Niveau = t.NiveauBoss, PvMax = t.PvBoss, Degats = t.DegatsBoss,
                Experience = t.ExperienceBoss, Elite = true, Boss = true,
                Comportement = ComportementMonstreT2.Charge,
                Element = "terre", Faiblesses = FaiblessesPour("terre"),
                VitesseMarche = 42f / 16f * 0.45f, VitessePoursuite = 42f / 16f,
                RayonAggro = 200f / 16f, RayonLaisse = 26f,
                PorteeAttaque = 9f, DelaiAttaque = 4.5f,
                Hauteur = 2.6f, HauteurCorpsPx = 120f,
                DossierSpriteRepli = "gobelin",
                ArtGodot = "assets/art-adulte/monstres/gardien-profondeurs-face.png",
                DelaiReapparition = 0f, // gate : pas de réapparition en session
                OrMin = t.OrBoss, OrMax = t.OrBoss,
                ButinGaranti = new[]
                {
                    new LigneButinT1(Minerais[t.PalierMinerai - 1], 2),
                    new LigneButinT1(Cristaux[t.PalierCristal - 1], 1),
                },
            };
            if (eprouve) AppliquerEprouve(def, etageBoss);
            return def;
        }

        /// <summary>Éprouvé (dungeon_scale Godot) : PV ×1,35, dégâts +2, XP/or ×1,5.</summary>
        public static void AppliquerEprouve(DefinitionMonstreT2 def, int etage)
        {
            def.PvMax = Mathf.RoundToInt(def.PvMax * 1.35f);
            def.Degats += 2;
            def.Experience = Mathf.RoundToInt(def.Experience * 1.5f);
            def.OrMin = Mathf.RoundToInt(def.OrMin * 1.5f);
            def.OrMax = Mathf.RoundToInt(def.OrMax * 1.5f);
            // Matériaux bonus : un tirage de plus au palier de l'étage.
            var butin = new List<(string, float)>(def.ButinChance)
            {
                (Minerais[PalierMineraiPour(etage) - 1], 0.25f),
            };
            def.ButinChance = butin.ToArray();
        }
    }

    /// <summary>
    /// État des boss-gates (mines_bosses_defeated / mines_deepest_unlocked
    /// Godot) : 10 étages ouverts au départ, +10 par boss vaincu, jamais
    /// refermée. Persistance sauvegarde hors lot : l'intégration lit
    /// EtagesBossOuverts et réinjecte via Restaurer.
    /// </summary>
    public static class GatesMinesT3
    {
        static readonly HashSet<int> _ouvertes = new HashSet<int>();

        public static int EtageMaxDebloque
        {
            get
            {
                int max = 10;
                foreach (int e in _ouvertes)
                    max = Mathf.Max(max, Mathf.Min(CatalogueMinesT3.EtageMax, e + 10));
                return max;
            }
        }

        public static bool PeutEntrer(int etage) =>
            etage >= 1 && etage <= EtageMaxDebloque;

        public static bool GateOuverte(int etageBoss) => _ouvertes.Contains(etageBoss);

        public static IReadOnlyCollection<int> EtagesBossOuverts => _ouvertes;

        /// <summary>Victoire sur un boss-gate ; true si première victoire.</summary>
        public static bool OuvrirGate(int etageBoss)
        {
            if (!CatalogueMinesT3.EstEtageBoss(etageBoss)) return false;
            bool premiere = _ouvertes.Add(etageBoss);
            var t = CatalogueMinesT3.TranchePour(etageBoss);
            EvenementsCombatT3.PublierGate(new GateMinesT3
            {
                EtageBoss = etageBoss, NomBoss = t.NomBoss, Ouverte = true,
                EtageMaxDebloque = EtageMaxDebloque, PremiereVictoire = premiere,
            });
            return premiere;
        }

        public static void Restaurer(IEnumerable<int> etagesBossOuverts)
        {
            _ouvertes.Clear();
            if (etagesBossOuverts == null) return;
            foreach (int e in etagesBossOuverts)
                if (CatalogueMinesT3.EstEtageBoss(e)) _ouvertes.Add(e);
        }
    }
}
