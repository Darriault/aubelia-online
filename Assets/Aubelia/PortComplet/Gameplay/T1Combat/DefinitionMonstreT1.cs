using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T1Combat
{
    public enum ComportementMonstreT1
    {
        Bondissant,   // slime Godot "leap" : avance par bonds, frappe au contact
        Brouteur,     // lapin Godot "graze" : paisible, fuit, aucun dégât
        Harceleur,    // gobelin Godot "harass" : approche, frappe, recule, revient
    }

    /// <summary>
    /// Définition d'un monstre des Abords. Chiffres repris de Godot
    /// (scripts/abords.gd MONSTER_DEFS, vérifiés 2026-12-15) ; vitesses
    /// converties px/s -> m/s (tuile Godot ~32 px = 1 m, arrondi jouable).
    /// L'art vient des sprites directionnels existants (repli assumé T1,
    /// voir Docs/port-complet-20261215/t1-combat-personnages.md).
    /// </summary>
    [Serializable]
    public sealed class DefinitionMonstreT1
    {
        public string Id;                 // famille Godot, clé des quêtes kill
        public string NomAffiche;
        public int Niveau;
        public int PvMax;
        public int Degats;                // par coup, avant variance ±25 %
        public int Experience;
        public ComportementMonstreT1 Comportement;
        public float VitesseMarche;       // m/s patrouille
        public float VitessePoursuite;    // m/s
        public float RayonAggro;          // m ; 0 = jamais agressif (lapin)
        public float RayonLaisse;         // m depuis le poste avant retour+soin
        public float PorteeAttaque;       // m
        public float DelaiAttaque;        // s entre deux coups
        public float Hauteur;             // m, corps réel (torse/nom/barre)
        public float HauteurCorpsPx;      // hauteur du corps dans le canvas sprite
        public string DossierSprite;      // Resources/AubeliaPerso/<dossier>
        public string Element = "neutre";
        public int OrMin, OrMax;
        public LigneButinT1[] ButinGaranti = Array.Empty<LigneButinT1>();
        // (itemId, chance 0..1) — ids alignés quêtes Godot, voir hub.
        public (string itemId, float chance)[] ButinChance = Array.Empty<(string, float)>();

        /// <summary>Tirage de butin complet (or + items), prêt à publier.</summary>
        public ButinT1 TirerButin(Vector3 position)
        {
            var items = new List<LigneButinT1>(ButinGaranti);
            foreach (var (itemId, chance) in ButinChance)
                if (UnityEngine.Random.value < chance)
                    items.Add(new LigneButinT1(itemId, 1));
            return new ButinT1
            {
                MonstreId = Id,
                Position = position,
                Or = OrMax > OrMin ? UnityEngine.Random.Range(OrMin, OrMax + 1) : OrMin,
                Items = items.ToArray(),
            };
        }
    }

    /// <summary>Catalogue T1 Abords : slime, lapin, gobelin (stats Godot).</summary>
    public static class CatalogueMonstresT1
    {
        public static readonly DefinitionMonstreT1 Slime = new DefinitionMonstreT1
        {
            Id = "slime", NomAffiche = "Slime de sève", Niveau = 2,
            PvMax = 70, Degats = 4, Experience = 10,          // Godot abords.gd
            Comportement = ComportementMonstreT1.Bondissant,
            VitesseMarche = 1.1f, VitessePoursuite = 2.6f,    // bonds : pointe, pas moyenne
            RayonAggro = 4.8f, RayonLaisse = 16f,
            PorteeAttaque = 1.35f, DelaiAttaque = 2.1f,
            Hauteur = 0.85f, HauteurCorpsPx = 68f, DossierSprite = "slime",
            Element = "nature", OrMin = 2, OrMax = 5,
            ButinChance = new[] { ("curiosite", 0.45f) },
        };

        public static readonly DefinitionMonstreT1 Lapin = new DefinitionMonstreT1
        {
            Id = "lapin", NomAffiche = "Lapin des prés", Niveau = 1,
            PvMax = 24, Degats = 0, Experience = 5,           // Godot : paisible
            Comportement = ComportementMonstreT1.Brouteur,
            VitesseMarche = 1.2f, VitessePoursuite = 3.4f,    // fuite rapide
            RayonAggro = 0f, RayonLaisse = 14f,
            PorteeAttaque = 0f, DelaiAttaque = 0f,
            Hauteur = 0.62f, HauteurCorpsPx = 84f, DossierSprite = "lapin_des_pres", // art P0 suite
            Element = "neutre", OrMin = 0, OrMax = 2,
        };

        public static readonly DefinitionMonstreT1 Gobelin = new DefinitionMonstreT1
        {
            Id = "gobelin", NomAffiche = "Gobelin ramasseur", Niveau = 6,
            PvMax = 140, Degats = 7, Experience = 23,         // Godot abords.gd
            Comportement = ComportementMonstreT1.Harceleur,
            VitesseMarche = 1.7f, VitessePoursuite = 3.3f,
            // Aggro 8,5 -> 6,5 m et cadence 1,6 -> 1,9 s
            // (Dave, 2026-12-20) : le pack ambiant niveau 6 ne
            // doit plus fondre de loin sur la quête niveau 4.
            RayonAggro = 6.5f, RayonLaisse = 20f,
            PorteeAttaque = 1.55f, DelaiAttaque = 1.9f,
            Hauteur = 1.35f, HauteurCorpsPx = 93f, DossierSprite = "gobelin",
            Element = "neutre", OrMin = 6, OrMax = 12,
            ButinChance = new[] { ("outil", 0.40f) },
        };

        public static readonly DefinitionMonstreT1[] Tous = { Slime, Lapin, Gobelin };

        public static DefinitionMonstreT1 ParId(string id)
        {
            foreach (var d in Tous) if (d.Id == id) return d;
            return null;
        }
    }
}
