using System;
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T1Combat;

namespace Aubelia.PortComplet.Gameplay.T2Combat
{
    /// <summary>
    /// PNJ/ancres de la tranche T2 (forêt / Falaises / Crypte, classes,
    /// évolution). Réutilise DefinitionPnjT1 + PnjT1 (nom, bulle,
    /// marqueur, interaction E -> EvenementsCombatT1) : aucun nouveau
    /// système PNJ. Ids alignés sur les donneurs Godot (quetes.json :
    /// cartographe pour araignee_canopees/brume_monte/chasse_falaises/
    /// cle_brume, conservateur déjà T1 pour evolution_brume/
    /// porte_crypte/veilleur_brume, herboriste déjà T1 pour
    /// dryades_corrompues). Positions de repli = propositions
    /// documentées, le lot Monde T2 pose les PointAncrageMonde réels
    /// (le bootstrap préfère toujours l'ancre en scène).
    /// Art P0 : corps sprite directionnel pour chaque donneur (sprites
    /// Godot validés + maître de la brume généré sur référence ancre),
    /// jamais un sprite d'un autre personnage.
    /// </summary>
    public static class RegistrePnjT2
    {
        public static readonly DefinitionPnjT1[] Tous =
        {
            new DefinitionPnjT1
            {
                Id = "maitre_chasseur", NomAffiche = "Maître-chasseur",
                Role = "Camp des maîtres, épreuve Chasseur (q05) et évolution Pisteur/Fauconnier",
                AncrageMonde = "pnj_maitre_chasseur", ZoneId = "abords",
                PositionRepli = new Vector3(-9f, 0f, -110f), // camp des maîtres T1
                DossierSprite = "maitre_chasseur", Hauteur = 1.74f, // art P0
                QuetesDonnees = new[] { "q05_quatre_maitres", "evolution_brume" },
            },
            new DefinitionPnjT1
            {
                Id = "maitre_evolution_ecuyer", NomAffiche = "Maître de la brume",
                Role = "Évolution Écuyer : Garde-Brume ou Lame des Cendres (niveau 10)",
                AncrageMonde = "pnj_maitre_evolution", ZoneId = "ville",
                PositionRepli = new Vector3(-4f, 0f, 12f), // place des maîtres
                DossierSprite = "maitre_brume", Hauteur = 1.76f, // art P0 (planche générée)
                QuetesDonnees = new[] { "evolution_brume" },
            },
            new DefinitionPnjT1
            {
                Id = "cartographe", NomAffiche = "Le cartographe",
                Role = "Forêt/Falaises : araignée des canopées, clé de brume",
                AncrageMonde = "pnj_cartographe_foret", ZoneId = "foret",
                PositionRepli = new Vector3(6f, 0f, -176f), // proposition Monde T2
                DossierSprite = "cartographe", // art P0
                QuetesDonnees = new[]
                {
                    "araignee_canopees", "brume_monte", "chasse_falaises",
                    "cle_brume", "contrat_araignee", "contrat_crypte",
                },
            },
            new DefinitionPnjT1
            {
                Id = "cartographe_falaises", NomAffiche = "Le cartographe",
                Role = "Camp des Falaises : brume, chasse, sommet",
                AncrageMonde = "pnj_cartographe_falaises", ZoneId = "falaises",
                PositionRepli = new Vector3(112f, 0f, -176f), // proposition Monde T2
                DossierSprite = "cartographe", // art P0 (même personnage, autre poste)
                QuetesDonnees = new[]
                {
                    "brume_monte", "chasse_falaises", "cle_brume",
                },
            },
            new DefinitionPnjT1
            {
                Id = "herboriste_foret", NomAffiche = "L'herboriste",
                Role = "Sous-bois : dryades corrompues, herbes de brume",
                AncrageMonde = "pnj_herboriste_foret", ZoneId = "foret",
                PositionRepli = new Vector3(-14f, 0f, -188f), // proposition Monde T2
                DossierSprite = "herboriste", Hauteur = 1.70f, // art P0 (même personnage)
                QuetesDonnees = new[] { "dryades_corrompues", "rep_herbes" },
            },
        };

        public static DefinitionPnjT1 ParId(string id)
        {
            foreach (var d in Tous) if (d.Id == id) return d;
            return null;
        }
    }
}
