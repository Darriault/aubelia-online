using System;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T2Combat
{
    // ------------------------------------------------------------------
    // Interfaces publiques du lot CLASSES/SORTS/COMBAT T2.
    //
    // Compatibilité T1 (contrat, ne pas casser) : les morts de monstres,
    // le butin et l'expérience des monstres T2 passent par
    // EvenementsCombatT1 (MonstreTue / ButinTombe / ExperienceGagnee via
    // JoueurT1.GagnerExperience, source "monstre:<famille>"), exactement
    // comme les monstres des Abords. Le pont d'intégration et le lot
    // Quêtes n'ont donc rien à changer pour compter un kill T2.
    // Ce hub-ci n'ajoute que ce que T1 ne connaît pas : classe/évolution,
    // accordage élémentaire, phases de boss, zones de sorts au sol et
    // ressources T2 (SP des sorts T2, voir ExtensionJoueurT2).
    // Notifications seulement : s'abonner OnEnable, désabonner OnDisable.
    // ------------------------------------------------------------------

    /// <summary>Choix de classe de base (niveau 5, q05) ou d'évolution (niveau 10).</summary>
    public struct ClasseT2
    {
        public string ClasseBaseId;       // ecuyer / chasseur
        public string ClasseEvolutionId;  // "" avant le niveau 10, sinon garde_brume /
                                          // lame_cendres / pisteur_sylvestre / fauconnier_falaises
        public int Niveau;
    }

    /// <summary>Accordage élémentaire porté (niveau 8) : braise/rosee/brume/pierre.</summary>
    public struct AccordageT2
    {
        public string AccordageId;  // "" = aucun
        public string ElementId;    // feu / eau / ombre / terre / neutre
        public bool Debloque;       // niveau >= 8 (quete debloc_accordage)
    }

    /// <summary>Changement de phase d'un boss de zone (66 % / 33 % PV).</summary>
    public struct PhaseBossT2
    {
        public string MonstreId;    // araignee_mere / veilleur / araignee (foret)
        public string NomAffiche;
        public string ZoneId;       // foret / falaises / crypte
        public int Phase;           // 1, 2 ou 3
        public float FractionPv;    // PV restants au moment du changement
        public Vector3 Position;
    }

    /// <summary>Boss de zone vaincu (en plus du MonstreTue T1).</summary>
    public struct BossVaincuT2
    {
        public string MonstreId;
        public string NomAffiche;
        public string ZoneId;
        public Vector3 Position;
    }

    /// <summary>Zone de sort posée au sol (ellipse) : début et fin.</summary>
    public struct ZoneSortEvenementT2
    {
        public string Slug;         // sort du catalogue
        public Vector3 CentreSol;
        public float Rayon;
        public float Duree;
    }

    /// <summary>
    /// Ressources du joueur vues par T2 : PV de JoueurT1 (source unique T1),
    /// SP du pool T2 (JoueurT1 n'expose pas de dépense SP : couture
    /// d'intégration nommée dans la doc du lot).
    /// </summary>
    public struct RessourcesT2
    {
        public int Pv, PvMax, Sp, SpMax, Niveau;
        public string ClasseBaseId, ClasseEvolutionId, AccordageId;
    }

    /// <summary>Hub d'événements T2 (complément d'EvenementsCombatT1).</summary>
    public static class EvenementsCombatT2
    {
        public static event Action<ClasseT2> ClasseChangee;
        public static event Action<AccordageT2> AccordageChange;
        public static event Action<PhaseBossT2> PhaseBossChangee;
        public static event Action<BossVaincuT2> BossVaincu;
        public static event Action<ZoneSortEvenementT2> ZoneSortPosee;
        public static event Action<ZoneSortEvenementT2> ZoneSortTerminee;
        public static event Action<RessourcesT2> RessourcesChangees;
        public static event Action<string> SortAppris;        // slug du catalogue
        public static event Action<string> FaiblesseExploitee; // famille du monstre

        internal static void PublierClasse(ClasseT2 e) => ClasseChangee?.Invoke(e);
        internal static void PublierAccordage(AccordageT2 e) => AccordageChange?.Invoke(e);
        internal static void PublierPhaseBoss(PhaseBossT2 e) => PhaseBossChangee?.Invoke(e);
        internal static void PublierBossVaincu(BossVaincuT2 e) => BossVaincu?.Invoke(e);
        internal static void PublierZonePosee(ZoneSortEvenementT2 e) => ZoneSortPosee?.Invoke(e);
        internal static void PublierZoneTerminee(ZoneSortEvenementT2 e) => ZoneSortTerminee?.Invoke(e);
        internal static void PublierRessources(RessourcesT2 e) => RessourcesChangees?.Invoke(e);
        internal static void PublierSortAppris(string slug) => SortAppris?.Invoke(slug);
        internal static void PublierFaiblesse(string famille) => FaiblesseExploitee?.Invoke(famille);
    }
}
