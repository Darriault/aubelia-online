using System;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T3Combat
{
    // ------------------------------------------------------------------
    // Interfaces publiques du lot CLASSES/COMBAT T3 (Mines 1-50).
    //
    // Compatibilité T1/T2 (contrat, ne pas casser) : morts, butin et
    // expérience des monstres et boss des Mines passent par
    // EvenementsCombatT1 (MonstreTue / ButinTombe / ExperienceGagnee via
    // JoueurT1.GagnerExperience, source "monstre:<famille>"), exactement
    // comme T1/T2 ; classe/évolution/accordage/zones/faiblesse des
    // lignées Runiste et Pèlerin sont aussi republiés sur
    // EvenementsCombatT2 (mêmes structs) pour que le HUD et le pont
    // d'intégration T2 les lisent sans changement. Ce hub-ci n'ajoute
    // que ce que T1/T2 ne connaissent pas : essence runique (R), runes
    // en réserve, échos, difficulté Éprouvé (niveau 17), étage des
    // Mines, boss-gates 10/20/30/40/50 et ressources T3.
    // Notifications seulement : s'abonner OnEnable, désabonner OnDisable.
    // ------------------------------------------------------------------

    /// <summary>Essence runique choisie (touche R) : feu/eau/terre/vent/nature.</summary>
    public struct EssenceT3
    {
        public string ElementId;
    }

    /// <summary>Runes en réserve du Runiste (0-3) ; à 3, le prochain sort est renforcé.</summary>
    public struct RunesT3
    {
        public int Charges;
        public bool RenforcePret;
    }

    /// <summary>Difficulté de donjon : Normale ou Éprouvé (déblocage niveau 17).</summary>
    public struct DifficulteT3
    {
        public bool Eprouve;
        public int NiveauJoueur;
        public bool Debloque; // niveau >= 17 (quete debloc_eprouve)
    }

    /// <summary>Boss-gate des Mines : verrouillée, ouverte, ou boss vaincu.</summary>
    public struct GateMinesT3
    {
        public int EtageBoss;        // 10 / 20 / 30 / 40 / 50
        public string NomBoss;
        public bool Ouverte;         // tranche suivante accessible
        public int EtageMaxDebloque; // 10 au départ, +10 par boss (max 50)
        public bool PremiereVictoire;
    }

    /// <summary>Étage des Mines posé par le bootstrap (packs + boss).</summary>
    public struct EtageMinesT3
    {
        public int Etage;
        public bool PalierSur;   // 5/15/25/35/45 : aucun monstre
        public bool EtageBoss;   // 10/20/30/40/50
        public bool Eprouve;
        public int NombreMonstres;
    }

    /// <summary>Ressources du joueur vues par T3 (PV T1, SP du pool T3).</summary>
    public struct RessourcesT3
    {
        public int Pv, PvMax, Sp, SpMax, Niveau;
        public string ClasseBaseId, ClasseEvolutionId, AccordageId, EssenceId;
        public int Runes;
        public bool Eprouve;
    }

    /// <summary>Hub d'événements T3 (complément d'EvenementsCombatT1/T2).</summary>
    public static class EvenementsCombatT3
    {
        public static event Action<EssenceT3> EssenceChangee;
        public static event Action<RunesT3> RunesChangees;
        public static event Action<DifficulteT3> DifficulteChangee;
        public static event Action<GateMinesT3> GateChangee;
        public static event Action<EtageMinesT3> EtagePose;
        public static event Action<RessourcesT3> RessourcesChangees;
        public static event Action<string> SortRelance; // écho / double inscription (slug)

        internal static void PublierEssence(EssenceT3 e) => EssenceChangee?.Invoke(e);
        internal static void PublierRunes(RunesT3 e) => RunesChangees?.Invoke(e);
        internal static void PublierDifficulte(DifficulteT3 e) => DifficulteChangee?.Invoke(e);
        internal static void PublierGate(GateMinesT3 e) => GateChangee?.Invoke(e);
        internal static void PublierEtage(EtageMinesT3 e) => EtagePose?.Invoke(e);
        internal static void PublierRessources(RessourcesT3 e) => RessourcesChangees?.Invoke(e);
        internal static void PublierSortRelance(string slug) => SortRelance?.Invoke(slug);
    }
}
