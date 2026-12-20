using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T1Combat;

namespace Aubelia.PortComplet.Gameplay.T2Combat
{
    // Comportements repris de Godot (forest.gd / zone_histoire.gd,
    // monster.gd) : chaque famille garde son identité de combat.
    public enum ComportementMonstreT2
    {
        Encercle,    // loup "encircle" : tourne autour, bond télégraphié
        Crache,      // dryade "spit" : projectile à distance, garde ses distances
        Charge,      // loutre "charge" / veilleur : ligne télégraphiée puis charge
        Toile,       // araignée "web" : toile au sol télégraphiée (root)
        Plongeon,    // chauve-souris "dive" : piqué télégraphié
        Grignote,    // rat "nibble" : morsures rapides au contact
        Errance,     // slime de cendre "wander" : lent, contact
        Eclat,       // slime de cristal "burst" : explosion télégraphiée de près
    }

    /// <summary>
    /// Définition d'un monstre T2 (forêt / Falaises / Crypte). Stats
    /// reprises telles quelles de Godot : forest.gd MONSTER_DEFS,
    /// zone_histoire.gd MONSTER_DEFS + variantes élites des SPAWNS,
    /// éléments de monster.gd FAMILY_ELEMENTS. Vitesses/aggro converties
    /// 16 px = 1 m (tuile de zone_histoire.gd) ; marche = 45 % poursuite.
    /// Faiblesses = table fortContre du catalogue classes-sorts.json
    /// (fort +50 %, faible 50 %, même élément 60 % : CatalogueGameplay).
    /// Art : ArtGodot = texture art-adulte validée, importée en sprite
    /// directionnel complet (art P0 suite, importer_art_p0_suite.py) ;
    /// DossierSpriteEffectif/HauteurCorpsPxEffectif en dérivent.
    /// DossierSpriteRepli = repli si l'art importé est absent.
    /// </summary>
    [Serializable]
    public sealed class DefinitionMonstreT2
    {
        public string Id;              // famille Godot (clé quêtes kill)
        public string IdQuete;         // identité distincte si besoin (araignee_mere), sinon = Id
        public string NomAffiche;
        public string ZoneId;          // foret / falaises / crypte
        public int Niveau;
        public int PvMax;
        public int Degats;             // par coup, avant variance ±25 %
        public int Experience;
        public ComportementMonstreT2 Comportement;
        public string Element = "neutre";
        public string[] Faiblesses = Array.Empty<string>(); // éléments à +50 %
        public float VitesseMarche;    // m/s patrouille
        public float VitessePoursuite; // m/s
        public float RayonAggro;       // m
        public float RayonLaisse;      // m depuis le poste (boss : arène)
        public float PorteeAttaque;    // m (contact ou spéciale selon comportement)
        public float DelaiAttaque;     // s entre deux attaques spéciales
        public float Hauteur;          // m, corps réel (torse/nom/barre)
        public float HauteurCorpsPx;   // corps dans le canvas du sprite de repli
        public string DossierSpriteRepli;
        public string ArtGodot;        // chemin art-adulte Godot (référence à porter)
        public bool Elite;
        public bool Boss;              // barre/phases/télégraphes boss
        public float DelaiReapparition = 13f; // Godot : 13±3 s, élite 45±8 s
        public int OrMin, OrMax;       // valeurs d'attente échelle niveau (doc)
        public LigneButinT1[] ButinGaranti = Array.Empty<LigneButinT1>();
        public (string itemId, float chance)[] ButinChance =
            Array.Empty<(string, float)>();

        public string IdEffectif => string.IsNullOrEmpty(IdQuete) ? Id : IdQuete;

        // Art P0 suite : dossier importé dérivé du chemin ArtGodot
        // (assets/art-adulte/monstres/loup-berges-face.png -> loup_berges).
        public string DossierSpriteEffectif
        {
            get
            {
                if (string.IsNullOrEmpty(ArtGodot)) return DossierSpriteRepli;
                string nom = ArtGodot.Substring(ArtGodot.LastIndexOf('/') + 1);
                if (nom.EndsWith("-face.png"))
                    nom = nom.Substring(0, nom.Length - "-face.png".Length);
                return nom.Replace('-', '_');
            }
        }

        // Hauteur du corps (px, bbox face mesurée à l'import, pieds y=252).
        public float HauteurCorpsPxEffectif => DossierSpriteEffectif switch
        {
            "araignee_canopees" => 88f, "araignee_mere" => 88f,
            "veilleur_brume" => 188f, "chauve_souris" => 78f,
            "dryade_corrompue" => 122f, "gardien_profondeurs" => 188f,
            "geant_broyeur" => 200f, "gobelin_ramasseur" => 93f,
            "lapin_des_pres" => 84f, "loup_berges" => 88f,
            "loutre_vase" => 74f, "rat_galeries" => 67f,
            "scarabee_champs" => 76f, "slime_cristal" => 82f,
            "slime_poussiere" => 72f, "slime_seve" => 68f,
            _ => HauteurCorpsPx,
        };

        /// <summary>Tirage de butin complet, même format que T1 (ButinT1).</summary>
        public ButinT1 TirerButin(Vector3 position)
        {
            var items = new List<LigneButinT1>(ButinGaranti);
            foreach (var (itemId, chance) in ButinChance)
                if (UnityEngine.Random.value < chance)
                    items.Add(new LigneButinT1(itemId, 1));
            return new ButinT1
            {
                MonstreId = IdEffectif,
                Position = position,
                Or = OrMax > OrMin
                    ? UnityEngine.Random.Range(OrMin, OrMax + 1) : OrMin,
                Items = items.ToArray(),
            };
        }
    }

    /// <summary>Bestiaire T2 complet : forêt (9-15), Falaises (15-18), Crypte (16-19).</summary>
    public static class CatalogueMonstresT2
    {
        // Faiblesses par élément défensif (fortContre du catalogue) :
        // nature <- feu, vent ; eau <- vent, nature ; ombre <- lumiere ;
        // terre <- eau, nature ; vent <- terre.
        // (Audit 2026-12-16 : « feu » retiré contre ombre — le
        // multiplicateur réel du catalogue vaut x1,0, l'affichage
        // promettait un +50 % inexistant ; aligné sur T4.)
        static readonly string[] FaibleNature = { "feu", "vent" };
        static readonly string[] FaibleEau = { "vent", "nature" };
        static readonly string[] FaibleOmbre = { "lumiere" };
        static readonly string[] FaibleTerre = { "eau", "nature" };
        static readonly string[] FaibleVent = { "terre" };

        // ---------------- Forêt (forest.gd, niveaux 8-15) ----------------
        public static readonly DefinitionMonstreT2 LoupForet = new DefinitionMonstreT2
        {
            Id = "loup", NomAffiche = "Loup des berges", ZoneId = "foret",
            Niveau = 9, PvMax = 185, Degats = 8, Experience = 35,
            Comportement = ComportementMonstreT2.Encercle,
            Element = "nature", Faiblesses = FaibleNature,
            VitesseMarche = 1.55f, VitessePoursuite = 3.44f, RayonAggro = 5.6f,
            RayonLaisse = 18f, PorteeAttaque = 4.2f, DelaiAttaque = 3.2f,
            Hauteur = 0.95f, HauteurCorpsPx = 84f, DossierSpriteRepli = "lapin_des_pres",
            ArtGodot = "assets/art-adulte/monstres/loup-berges-face.png",
            OrMin = 8, OrMax = 16,
            ButinChance = new[] { ("fragment_carte", 0.08f) }, // découverte Godot
        };

        public static readonly DefinitionMonstreT2 LoupForetElite = new DefinitionMonstreT2
        {
            Id = "loup", NomAffiche = "Loup des berges alpha", ZoneId = "foret",
            Niveau = 12, PvMax = 430, Degats = 10, Experience = 110, Elite = true,
            Comportement = ComportementMonstreT2.Encercle,
            Element = "nature", Faiblesses = FaibleNature,
            VitesseMarche = 1.55f, VitessePoursuite = 3.44f, RayonAggro = 5.6f,
            RayonLaisse = 18f, PorteeAttaque = 4.2f, DelaiAttaque = 2.8f,
            Hauteur = 1.15f, HauteurCorpsPx = 84f, DossierSpriteRepli = "lapin_des_pres",
            ArtGodot = "assets/art-adulte/monstres/loup-berges-face.png",
            DelaiReapparition = 45f, OrMin = 25, OrMax = 45,
            ButinChance = new[] { ("fragment_carte", 0.25f) },
        };

        public static readonly DefinitionMonstreT2 DryadeForet = new DefinitionMonstreT2
        {
            Id = "dryade", NomAffiche = "Dryade mineure corrompue", ZoneId = "foret",
            Niveau = 12, PvMax = 190, Degats = 9, Experience = 48,
            Comportement = ComportementMonstreT2.Crache,
            Element = "nature", Faiblesses = FaibleNature,
            VitesseMarche = 1.13f, VitessePoursuite = 2.5f, RayonAggro = 6.25f,
            RayonLaisse = 18f, PorteeAttaque = 9f, DelaiAttaque = 2.6f,
            Hauteur = 1.9f, HauteurCorpsPx = 93f, DossierSpriteRepli = "gobelin",
            ArtGodot = "assets/art-adulte/monstres/dryade-corrompue-face.png",
            OrMin = 10, OrMax = 20,
            ButinChance = new[] { ("seve", 0.40f), ("herbe_brume", 0.35f),
                                  ("curiosite", 0.08f) },
        };

        public static readonly DefinitionMonstreT2 LoutreForet = new DefinitionMonstreT2
        {
            Id = "loutre", NomAffiche = "Loutre de vase géante", ZoneId = "foret",
            Niveau = 14, PvMax = 230, Degats = 10, Experience = 60,
            Comportement = ComportementMonstreT2.Charge,
            Element = "eau", Faiblesses = FaibleEau,
            VitesseMarche = 1.3f, VitessePoursuite = 2.88f, RayonAggro = 5.6f,
            RayonLaisse = 18f, PorteeAttaque = 7.5f, DelaiAttaque = 4f,
            Hauteur = 1.0f, HauteurCorpsPx = 84f, DossierSpriteRepli = "lapin_des_pres",
            ArtGodot = "assets/art-adulte/monstres/loutre-vase-face.png",
            OrMin = 12, OrMax = 24,
            ButinChance = new[] { ("fossile", 0.08f) },
        };

        /// <summary>Boss de la forêt : bloque les Falaises (quête araignee_canopees).</summary>
        public static readonly DefinitionMonstreT2 AraigneeForet = new DefinitionMonstreT2
        {
            Id = "araignee", NomAffiche = "Araignée des canopées", ZoneId = "foret",
            Niveau = 15, PvMax = 520, Degats = 11, Experience = 135,
            Elite = true, Boss = true,
            Comportement = ComportementMonstreT2.Toile,
            Element = "ombre", Faiblesses = FaibleOmbre,
            VitesseMarche = 1.46f, VitessePoursuite = 3.25f, RayonAggro = 6.9f,
            RayonLaisse = 22f, PorteeAttaque = 8f, DelaiAttaque = 5f,
            Hauteur = 1.7f, HauteurCorpsPx = 93f, DossierSpriteRepli = "gobelin",
            ArtGodot = "assets/art-adulte/monstres/araignee-canopees-face.png",
            DelaiReapparition = 60f, OrMin = 60, OrMax = 100,
            // Butin garanti Godot : 2 cuirs + 1 fragment de carte.
            ButinGaranti = new[]
            {
                new LigneButinT1("cuir", 2), new LigneButinT1("fragment_carte", 1),
            },
        };

        // ---------------- Falaises (zone_histoire.gd, 14-18) ----------------
        public static readonly DefinitionMonstreT2 LoupFalaises = new DefinitionMonstreT2
        {
            Id = "loup", NomAffiche = "Loup des falaises", ZoneId = "falaises",
            Niveau = 15, PvMax = 240, Degats = 11, Experience = 39,
            Comportement = ComportementMonstreT2.Encercle,
            Element = "nature", Faiblesses = FaibleNature,
            VitesseMarche = 1.63f, VitessePoursuite = 3.63f, RayonAggro = 5.9f,
            RayonLaisse = 18f, PorteeAttaque = 4.2f, DelaiAttaque = 3f,
            Hauteur = 0.95f, HauteurCorpsPx = 84f, DossierSpriteRepli = "lapin_des_pres",
            ArtGodot = "assets/art-adulte/monstres/loup-berges-face.png",
            OrMin = 14, OrMax = 26,
        };

        public static readonly DefinitionMonstreT2 LoupFalaisesElite = new DefinitionMonstreT2
        {
            Id = "loup", NomAffiche = "Loup des falaises alpha", ZoneId = "falaises",
            Niveau = 17, PvMax = 560, Degats = 13, Experience = 140, Elite = true,
            Comportement = ComportementMonstreT2.Encercle,
            Element = "nature", Faiblesses = FaibleNature,
            VitesseMarche = 1.63f, VitessePoursuite = 3.63f, RayonAggro = 5.9f,
            RayonLaisse = 18f, PorteeAttaque = 4.2f, DelaiAttaque = 2.6f,
            Hauteur = 1.15f, HauteurCorpsPx = 84f, DossierSpriteRepli = "lapin_des_pres",
            ArtGodot = "assets/art-adulte/monstres/loup-berges-face.png",
            DelaiReapparition = 45f, OrMin = 35, OrMax = 60,
        };

        public static readonly DefinitionMonstreT2 DryadeFalaises = new DefinitionMonstreT2
        {
            Id = "dryade", NomAffiche = "Dryade ancienne corrompue", ZoneId = "falaises",
            Niveau = 16, PvMax = 235, Degats = 12, Experience = 55,
            Comportement = ComportementMonstreT2.Crache,
            Element = "nature", Faiblesses = FaibleNature,
            VitesseMarche = 1.18f, VitessePoursuite = 2.63f, RayonAggro = 6.6f,
            RayonLaisse = 18f, PorteeAttaque = 9f, DelaiAttaque = 2.4f,
            Hauteur = 2.0f, HauteurCorpsPx = 93f, DossierSpriteRepli = "gobelin",
            ArtGodot = "assets/art-adulte/monstres/dryade-corrompue-face.png",
            OrMin = 15, OrMax = 28,
            ButinChance = new[] { ("seve", 0.45f), ("herbe_brume", 0.40f) },
        };

        public static readonly DefinitionMonstreT2 ChauveSouris = new DefinitionMonstreT2
        {
            Id = "chauve_souris", NomAffiche = "Chauve-souris de brume",
            ZoneId = "falaises",
            Niveau = 16, PvMax = 150, Degats = 10, Experience = 39,
            Comportement = ComportementMonstreT2.Plongeon,
            Element = "vent", Faiblesses = FaibleVent,
            VitesseMarche = 2.14f, VitessePoursuite = 4.75f, RayonAggro = 5.9f,
            RayonLaisse = 20f, PorteeAttaque = 6.5f, DelaiAttaque = 3.4f,
            Hauteur = 0.7f, HauteurCorpsPx = 84f, DossierSpriteRepli = "lapin_des_pres",
            ArtGodot = "assets/art-adulte/monstres/chauve-souris-face.png",
            OrMin = 12, OrMax = 22,
        };

        /// <summary>Boss des Falaises : garde la clé de brume (adds à 66/33 %).</summary>
        public static readonly DefinitionMonstreT2 AraigneeMere = new DefinitionMonstreT2
        {
            Id = "araignee", IdQuete = "araignee_mere",
            NomAffiche = "Araignée-mère des falaises", ZoneId = "falaises",
            Niveau = 18, PvMax = 1800, Degats = 11, Experience = 240,
            Elite = true, Boss = true,
            Comportement = ComportementMonstreT2.Toile,
            Element = "ombre", Faiblesses = FaibleOmbre,
            VitesseMarche = 1.29f, VitessePoursuite = 2.88f, RayonAggro = 7.5f,
            RayonLaisse = 26f, PorteeAttaque = 8.5f, DelaiAttaque = 4.5f,
            Hauteur = 2.2f, HauteurCorpsPx = 93f, DossierSpriteRepli = "gobelin",
            ArtGodot = "assets/art-adulte/monstres/araignee-mere-face.png",
            DelaiReapparition = 120f, OrMin = 120, OrMax = 180,
            ButinGaranti = new[] { new LigneButinT1("cle_brume", 1) },
        };

        /// <summary>Petite araignée invoquée par l'Araignée-mère (adds bornés).</summary>
        public static readonly DefinitionMonstreT2 PetiteAraignee = new DefinitionMonstreT2
        {
            Id = "araignee", NomAffiche = "Petite araignée de brume",
            ZoneId = "falaises",
            Niveau = 16, PvMax = 120, Degats = 8, Experience = 20,
            Comportement = ComportementMonstreT2.Grignote,
            Element = "ombre", Faiblesses = FaibleOmbre,
            VitesseMarche = 1.6f, VitessePoursuite = 3.4f, RayonAggro = 12f,
            RayonLaisse = 26f, PorteeAttaque = 1.5f, DelaiAttaque = 1.6f,
            Hauteur = 0.8f, HauteurCorpsPx = 93f, DossierSpriteRepli = "gobelin",
            ArtGodot = "assets/art-adulte/monstres/araignee-canopees-face.png",
            DelaiReapparition = 0f, OrMin = 0, OrMax = 6, // add : pas de réapparition
        };

        // ---------------- Crypte (zone_histoire.gd, 16-20) ----------------
        public static readonly DefinitionMonstreT2 RatCrypte = new DefinitionMonstreT2
        {
            Id = "rat", NomAffiche = "Rat de la crypte", ZoneId = "crypte",
            Niveau = 16, PvMax = 190, Degats = 11, Experience = 39,
            Comportement = ComportementMonstreT2.Grignote,
            Element = "ombre", Faiblesses = FaibleOmbre,
            VitesseMarche = 1.63f, VitessePoursuite = 3.63f, RayonAggro = 5f,
            RayonLaisse = 16f, PorteeAttaque = 1.4f, DelaiAttaque = 1.3f,
            Hauteur = 0.55f, HauteurCorpsPx = 84f, DossierSpriteRepli = "lapin_des_pres",
            ArtGodot = "assets/art-adulte/monstres/rat-galeries-face.png",
            OrMin = 12, OrMax = 24,
        };

        public static readonly DefinitionMonstreT2 SlimeCendre = new DefinitionMonstreT2
        {
            Id = "slime_poussiere", NomAffiche = "Slime de cendre", ZoneId = "crypte",
            Niveau = 16, PvMax = 220, Degats = 11, Experience = 44,
            Comportement = ComportementMonstreT2.Errance,
            Element = "terre", Faiblesses = FaibleTerre,
            VitesseMarche = 0.9f, VitessePoursuite = 2.0f, RayonAggro = 4.4f,
            RayonLaisse = 16f, PorteeAttaque = 1.5f, DelaiAttaque = 2f,
            Hauteur = 0.85f, HauteurCorpsPx = 68f, DossierSpriteRepli = "slime",
            ArtGodot = "assets/art-adulte/monstres/slime-poussiere-face.png",
            OrMin = 14, OrMax = 26,
            ButinChance = new[] { ("curiosite", 0.30f) },
        };

        public static readonly DefinitionMonstreT2 SlimeCristal = new DefinitionMonstreT2
        {
            Id = "slime_cristal", NomAffiche = "Slime de cristal de brume",
            ZoneId = "crypte",
            Niveau = 17, PvMax = 250, Degats = 13, Experience = 55,
            Comportement = ComportementMonstreT2.Eclat,
            Element = "terre", Faiblesses = FaibleTerre,
            VitesseMarche = 0.84f, VitessePoursuite = 1.88f, RayonAggro = 4.4f,
            RayonLaisse = 16f, PorteeAttaque = 2.6f, DelaiAttaque = 4.5f,
            Hauteur = 0.95f, HauteurCorpsPx = 68f, DossierSpriteRepli = "slime",
            ArtGodot = "assets/art-adulte/monstres/slime-cristal-face.png",
            OrMin = 18, OrMax = 34,
            ButinChance = new[] { ("cristal_azur", 0.35f) },
        };

        public static readonly DefinitionMonstreT2 SlimeCristalElite = new DefinitionMonstreT2
        {
            Id = "slime_cristal", NomAffiche = "Slime de cristal ancien",
            ZoneId = "crypte",
            Niveau = 18, PvMax = 620, Degats = 14, Experience = 165, Elite = true,
            Comportement = ComportementMonstreT2.Eclat,
            Element = "terre", Faiblesses = FaibleTerre,
            VitesseMarche = 0.84f, VitessePoursuite = 1.88f, RayonAggro = 4.4f,
            RayonLaisse = 16f, PorteeAttaque = 2.8f, DelaiAttaque = 4f,
            Hauteur = 1.2f, HauteurCorpsPx = 68f, DossierSpriteRepli = "slime",
            ArtGodot = "assets/art-adulte/monstres/slime-cristal-face.png",
            DelaiReapparition = 45f, OrMin = 45, OrMax = 75,
            ButinGaranti = new[] { new LigneButinT1("cristal_ancien", 1) },
            ButinChance = new[] { ("cristal_azur", 0.60f) },
        };

        public static readonly DefinitionMonstreT2 ChauveSourisCrypte = new DefinitionMonstreT2
        {
            Id = "chauve_souris", NomAffiche = "Chauve-souris de brume",
            ZoneId = "crypte",
            Niveau = 16, PvMax = 150, Degats = 10, Experience = 39,
            Comportement = ComportementMonstreT2.Plongeon,
            Element = "vent", Faiblesses = FaibleVent,
            VitesseMarche = 2.14f, VitessePoursuite = 4.75f, RayonAggro = 5.9f,
            RayonLaisse = 18f, PorteeAttaque = 6.5f, DelaiAttaque = 3.4f,
            Hauteur = 0.7f, HauteurCorpsPx = 84f, DossierSpriteRepli = "lapin_des_pres",
            ArtGodot = "assets/art-adulte/monstres/chauve-souris-face.png",
            OrMin = 12, OrMax = 22,
        };

        /// <summary>Boss final de l'arc T2 : anneau de brume (donut, centre sûr).</summary>
        public static readonly DefinitionMonstreT2 Veilleur = new DefinitionMonstreT2
        {
            Id = "veilleur", NomAffiche = "Veilleur de brume", ZoneId = "crypte",
            Niveau = 19, PvMax = 4200, Degats = 12, Experience = 650,
            Elite = true, Boss = true,
            Comportement = ComportementMonstreT2.Charge,
            Element = "ombre", Faiblesses = FaibleOmbre,
            VitesseMarche = 1.24f, VitessePoursuite = 2.75f, RayonAggro = 8.4f,
            RayonLaisse = 28f, PorteeAttaque = 9f, DelaiAttaque = 5f,
            Hauteur = 2.6f, HauteurCorpsPx = 93f, DossierSpriteRepli = "gobelin",
            ArtGodot = "assets/art-adulte/monstres/veilleur-brume-face.png", // variante brume du gardien (recolor)
            DelaiReapparition = 180f, OrMin = 200, OrMax = 300,
            ButinGaranti = new[] { new LigneButinT1("cristal_royal", 1) },
        };

        public static readonly DefinitionMonstreT2[] Tous =
        {
            LoupForet, LoupForetElite, DryadeForet, LoutreForet, AraigneeForet,
            LoupFalaises, LoupFalaisesElite, DryadeFalaises, ChauveSouris,
            AraigneeMere, PetiteAraignee,
            RatCrypte, SlimeCendre, SlimeCristal, SlimeCristalElite,
            ChauveSourisCrypte, Veilleur,
        };

        public static DefinitionMonstreT2 ParId(string idEffectif, string zoneId = null)
        {
            foreach (var d in Tous)
                if (d.IdEffectif == idEffectif
                    && (zoneId == null || d.ZoneId == zoneId)) return d;
            return null;
        }

        public static IEnumerable<DefinitionMonstreT2> ParZone(string zoneId)
        {
            foreach (var d in Tous)
                if (d.ZoneId == zoneId) yield return d;
        }
    }
}
