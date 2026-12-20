using System;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T1Combat
{
    // ------------------------------------------------------------------
    // Interfaces publiques du lot PERSONNAGES + COMBAT T1.
    // Les lots Quêtes / Inventaire / HUD s'abonnent ici, sans dépendre des
    // classes concrètes JoueurT1/MonstreT1. Aucun de ces événements ne
    // modifie l'état du jeu : ce sont des notifications (le lot abonné
    // décide quoi en faire : objectif kill, ajout d'item, or, suivi...).
    //
    // Contrat d'ids (stables, alignés Godot) :
    //  - monstres : "slime", "lapin", "gobelin" (family_name Godot, quêtes
    //    kill par famille exacte : premiers_slimes, bois_gobelins...).
    //  - items de butin : "curiosite" (collect slimes_cachent), "outil"
    //    (collect bois_gobelins) ; l'or voyage séparément (champ Or).
    //  - PNJ : voir RegistrePnjT1 (aubergiste, bram_forgeron, ...).
    // ------------------------------------------------------------------

    /// <summary>Une ligne de butin tombée d'un monstre (item du catalogue inventaire).</summary>
    public struct LigneButinT1
    {
        public string ItemId;     // id stable catalogue items, ex. "curiosite"
        public int Quantite;
        public LigneButinT1(string itemId, int quantite) { ItemId = itemId; Quantite = quantite; }
    }

    /// <summary>Mort d'un monstre : le lot Quêtes compte les objectifs kill ici.</summary>
    public struct MortMonstreT1
    {
        public string MonstreId;      // famille Godot : slime / lapin / gobelin
        public string NomAffiche;
        public int Niveau;
        public string ZoneId;         // "abords" en T1
        public Vector3 Position;      // lieu de la mort (butin au sol, effets)
        public string TueurId;        // "joueur" en T1
    }

    /// <summary>Expérience gagnée par le joueur (source nommée pour le HUD/journal).</summary>
    public struct ExperienceT1
    {
        public int Montant;
        public string Source;         // ex. "monstre:slime", "quete:premiers_slimes"
        public int NiveauApres;
        public int ExperienceApres;   // progression dans le niveau courant
        public int ExperienceNiveauSuivant;
    }

    /// <summary>Butin complet d'un monstre : or + items, en un seul événement.</summary>
    public struct ButinT1
    {
        public string MonstreId;
        public Vector3 Position;
        public int Or;
        public LigneButinT1[] Items;  // peut être vide, jamais null
    }

    /// <summary>Changement de PV/SP du joueur (HUD), valeurs après changement.</summary>
    public struct RessourcesJoueurT1
    {
        public int Pv, PvMax, Sp, SpMax, Niveau;
    }

    /// <summary>
    /// Hub d'événements combat T1. S'abonner dans OnEnable, se désabonner
    /// dans OnDisable (événements statiques : une fuite garde l'abonné vivant).
    /// </summary>
    public static class EvenementsCombatT1
    {
        public static event Action<MortMonstreT1> MonstreTue;
        public static event Action<ExperienceT1> ExperienceGagnee;
        public static event Action<ButinT1> ButinTombe;
        public static event Action<RessourcesJoueurT1> RessourcesJoueurChangees;
        public static event Action<int> NiveauJoueurAtteint;   // nouveau niveau
        public static event Action JoueurMort;
        public static event Action<PnjT1> InteractionPnjDemandee;

        internal static void PublierMonstreTue(MortMonstreT1 e) => MonstreTue?.Invoke(e);
        internal static void PublierExperience(ExperienceT1 e) => ExperienceGagnee?.Invoke(e);
        internal static void PublierButin(ButinT1 e) => ButinTombe?.Invoke(e);
        internal static void PublierRessources(RessourcesJoueurT1 e) => RessourcesJoueurChangees?.Invoke(e);
        internal static void PublierNiveau(int niveau) => NiveauJoueurAtteint?.Invoke(niveau);
        internal static void PublierJoueurMort() => JoueurMort?.Invoke();
        internal static void PublierInteractionPnj(PnjT1 pnj) => InteractionPnjDemandee?.Invoke(pnj);
    }
}
