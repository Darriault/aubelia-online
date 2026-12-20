using System;
using UnityEngine;
using Aubelia.PortComplet.Monde.T1; // plan ville intermédiaire

namespace Aubelia.PortComplet.Gameplay.T1Combat
{
    /// <summary>Définition d'un PNJ donneur/anchor de la boucle T1.</summary>
    [Serializable]
    public sealed class DefinitionPnjT1
    {
        public string Id;              // stable, clé quêtes/dialogues
        public string NomAffiche;
        public string Role;
        public string AncrageMonde;    // nom PointAncrageMonde (lot Monde)
        public string ZoneId;
        public Vector3 PositionRepli;  // si l'ancrage n'est pas encore en scène
        public string DossierSprite;   // "" = art à produire (défaut nommé)
        public float Hauteur = 1.8f;
        // Marge transparente sous les bottes du sprite (m, négatif
        // = descendre le sprite jusqu'au sol). 0 par défaut.
        public float DecalagePiedsSprite;
        public string[] QuetesDonnees = Array.Empty<string>();
    }

    /// <summary>
    /// PNJ de la boucle ville -> Abords (niveaux 1-10). Ids et quêtes
    /// alignés sur la trame Unity « La première minute volée » (q01-q10)
    /// et les donneurs Godot (conservateur/forgeron/marchand/herboriste).
    /// Positions de repli = ancrages RegistreZonesAubelia (ville) quand
    /// ils existent ; les autres sont des propositions documentées à
    /// confirmer par le lot Monde (le bootstrap préfère toujours le
    /// PointAncrageMonde en scène, jamais la position en dur).
    /// </summary>
    public static class RegistrePnjT1
    {
        public static readonly DefinitionPnjT1[] Tous =
        {
            new DefinitionPnjT1
            {
                Id = "aubergiste", NomAffiche = "L'aubergiste", Role = "Auberge, départ de la boucle",
                AncrageMonde = "pnj_aubergiste", ZoneId = "ville",
                PositionRepli = new Vector3(PlanVilleVasteT1.PnjAubergiste.x, 0f,
                    PlanVilleVasteT1.PnjAubergiste.y), // ville intermédiaire
                DossierSprite = "aubergiste",                // ancre de style, sprite existant
                QuetesDonnees = new[] { "q01_ombre_partie" },
            },
            new DefinitionPnjT1
            {
                Id = "boulangere", NomAffiche = "La boulangère", Role = "Marché",
                AncrageMonde = "pnj_boulangere", ZoneId = "ville",
                PositionRepli = new Vector3(5.2f, 0f, -8.2f), // intégration T1 : fontaine q02
                DossierSprite = "boulangere", Hauteur = 1.68f, // art P0 (sprite Godot validé)
                QuetesDonnees = new[] { "q02_objets_deplaces" },
            },
            new DefinitionPnjT1
            {
                Id = "bram_forgeron", NomAffiche = "Bram, le forgeron", Role = "Forge",
                AncrageMonde = "pnj_forgeron", ZoneId = "ville",
                PositionRepli = new Vector3(11.6f, 0f, 0.8f),   // ancrage Monde T1 pnj_forgeron
                DossierSprite = "forgeron", Hauteur = 1.85f, // art P0
                QuetesDonnees = new[] { "q03_forgeron_gele", "q04_pas_sans_pieds", "q06_fer_qui_chante", "premiers_slimes" },
            },
            new DefinitionPnjT1
            {
                Id = "marchand", NomAffiche = "Le marchand", Role = "Marché, boutique",
                AncrageMonde = "pnj_marchand", ZoneId = "ville",
                PositionRepli = new Vector3(9.6f, 0f, 3.6f), // ancrage Monde T1 pnj_marchand
                DossierSprite = "marchand", // art P0
                QuetesDonnees = new[] { "bois_gobelins" },
            },
            new DefinitionPnjT1
            {
                Id = "conservateur", NomAffiche = "Le conservateur", Role = "Place des maîtres, choix de voie",
                AncrageMonde = "pnj_maire", ZoneId = "ville",
                PositionRepli = new Vector3(PlanVilleVasteT1.PnjMaire.x, 0f,
                    PlanVilleVasteT1.PnjMaire.y), // ville intermédiaire
                DossierSprite = "conservateur", Hauteur = 1.74f, // art P0
                QuetesDonnees = new[] { "arrivee", "choix_voie", "evolution_brume" },
            },
            new DefinitionPnjT1
            {
                Id = "maitre_ecuyer", NomAffiche = "Maître-écuyer", Role = "Camp des maîtres, épreuve Écuyer",
                AncrageMonde = "pnj_maitre_ecuyer", ZoneId = "abords",
                PositionRepli = new Vector3(-15f, 0f, -110f), // intégration T1 : camp des maîtres q05
                DossierSprite = "maitre_ecuyer", Hauteur = 1.86f, // art P0
                QuetesDonnees = new[] { "q05_quatre_maitres" },
            },
            new DefinitionPnjT1
            {
                Id = "noe_apprenti", NomAffiche = "Noé, l'apprenti", Role = "Entrée des Mines / pont",
                AncrageMonde = "pnj_noe", ZoneId = "abords",
                PositionRepli = new Vector3(22f, 0f, -117f), // intégration T1 : entrée des Mines q07
                DossierSprite = "noe", Hauteur = 1.72f, // art P0 (planche générée, réf. aubergiste)
                QuetesDonnees = new[] { "q07_riviere_remonte" },
            },
            new DefinitionPnjT1
            {
                Id = "herboriste", NomAffiche = "L'herboriste", Role = "Herbes, guetteur des bois",
                AncrageMonde = "pnj_herboriste", ZoneId = "ville",
                PositionRepli = new Vector3(-7.6f, 0f, -5.2f),  // intégration T1 : bord ouest place
                DossierSprite = "herboriste", Hauteur = 1.70f, // art P0
                QuetesDonnees = new[] { "guetteur_bois" },
            },
        };

        public static DefinitionPnjT1 ParId(string id)
        {
            foreach (var d in Tous) if (d.Id == id) return d;
            return null;
        }
    }
}
