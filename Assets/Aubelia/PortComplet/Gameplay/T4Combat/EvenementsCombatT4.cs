using System;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T4Combat
{
    // ------------------------------------------------------------------
    // Interfaces publiques du lot COMBAT/SPÉCIALISATION T4 (monde
    // élémentaire 6 cartes + 12 branches, spécialisation niveau 30,
    // donjons multi-éléments).
    //
    // Compatibilité T1/T2/T3 (contrat, ne pas casser) : morts, butin et
    // expérience des monstres et boss élémentaires passent par
    // EvenementsCombatT1 (MonstreTue / ButinTombe / ExperienceGagnee via
    // JoueurT1.GagnerExperience, source "monstre:<id>"), phases 66/33 %
    // et boss vaincu par EvenementsCombatT2 (PhaseBossChangee /
    // BossVaincu), faiblesse exploitée par EvenementsCombatT2
    // (FaiblesseExploitee), exactement comme T2/T3 : le moteur
    // MonstreT2 est réutilisé tel quel, aucun fichier T1/T2/T3 modifié.
    // Ce hub-ci n'ajoute que ce que T1/T2/T3 ne connaissent pas :
    // choix de spécialisation (niveau 30), carte élémentaire posée,
    // gate d'accordage, rotation d'élément du Gardien du Cœur,
    // session de donjon multi-éléments et hooks de groupe.
    // Notifications seulement : s'abonner OnEnable, désabonner OnDisable.
    // ------------------------------------------------------------------

    /// <summary>
    /// Spécialisation niveau 30 : branche choisie pour la classe
    /// d'évolution ("" = pas encore choisie), ou refus motivé.
    /// </summary>
    public struct ChoixSpecialisationT4
    {
        public string ClasseEvolutionId; // garde_brume, lame_cendres, ...
        public string BrancheId;         // "" si aucune / refus
        public string NomBranche;
        public int Niveau;
        public bool Debloque;            // niveau >= 30 + déblocage spécialisation
        public bool PremiereFois;        // false = changement à la forge
        public string Raison;            // refus lisible pour l'UI, sinon ""
    }

    /// <summary>Carte élémentaire posée par le bootstrap (6 + 12 branches).</summary>
    public struct CarteElementaireT4
    {
        public string CarteId;       // hiver, foret_profonde, ..., lac_miroir, ...
        public string NomCarte;
        public string Village;
        public string ElementId;     // eau, nature, feu, ombre, terre, lumiere
        public int Niveau;
        public int PalierMateriaux;  // 3-6 (UPGRADE_MATERIALS Godot)
        public bool Branche;         // false = carte principale, true = branche
        public string Cible;         // "" / farm / boss / puzzle / donjon
        public int NombreMonstres;
        public bool BossPose;
        public bool Eprouve;
    }

    /// <summary>
    /// Gate élémentaire d'accordage (element_env Godot) : obstacle qui
    /// verrouille la carte suivante, clé = accordage de forge.
    /// </summary>
    public struct GateElementaireT4
    {
        public string CarteId;
        public string GateId;        // glace / ronces / brume / rocher
        public string AccordageRequis; // rosee / braise / brume / pierre
        public string ElementRequis;   // eau / feu / ombre / terre
        public string FlagGodot;     // element_env_<carte>_<gate>, clé sauvegarde
        public bool Ouverte;
    }

    /// <summary>
    /// Rotation d'élément d'un boss du Cœur (Gardien du Cœur
    /// élémentaire) : la faiblesse change avec la phase, annoncée au
    /// joueur pour qu'il change d'accordage/sort en connaissance.
    /// </summary>
    public struct ElementBossT4
    {
        public string MonstreId;     // gardien_coeur_elementaire
        public string NomAffiche;
        public string CarteId;       // coeur
        public int Phase;            // 1, 2 ou 3 (seuils 66/33 % T2)
        public string ElementId;     // lumiere -> feu -> ombre
        public string[] Faiblesses;  // éléments à +50 % dans cette phase
        public Vector3 Position;
    }

    /// <summary>Boss élémentaire vaincu (flag Godot posé pour toujours).</summary>
    public struct BossElementaireVaincuT4
    {
        public string MonstreId;
        public string NomAffiche;
        public string CarteId;
        public string FlagGodot;     // coeur_elementaire_vaincu / boss_<carte>_vaincu
        public bool PremiereVictoire;
        public Vector3 Position;
    }

    /// <summary>Membre de groupe vu par les donjons T4 (hook intégration).</summary>
    public struct MembreGroupeT4
    {
        public string Id;                // "joueur" en solo
        public int Niveau;
        public string ClasseEvolutionId; // "" avant le niveau 10
        public string AccordageId;       // braise / rosee / brume / pierre / ""
        public string SpecialisationId;  // branche niveau 30, "" si aucune
        public string Role;              // degats / survie / soutien / controle
    }

    /// <summary>
    /// Session de donjon multi-éléments : ouverture, aile terminée,
    /// boss vaincu, fermeture. Le scaling de groupe est porté ici
    /// pour que l'UI et l'intégration l'affichent sans le recalculer.
    /// </summary>
    public struct DonjonT4
    {
        public string DonjonId;
        public string NomDonjon;
        public string ElementPrincipal; // terre / feu
        public int Niveau;
        public int TailleGroupe;        // 1 = solo (toujours possible)
        public float MultPvMonstres;    // scaling groupe appliqué
        public float MultDegatsMonstres;
        public float MultExperience;    // XP par membre, bonus de groupe inclus
        public string Etape;            // ouvert / aile / boss / termine / ferme
        public string AileId;           // aile concernée, "" sinon
        public string ElementAile;
    }

    /// <summary>Hub d'événements T4 (complément d'EvenementsCombatT1/T2/T3).</summary>
    public static class EvenementsCombatT4
    {
        public static event Action<ChoixSpecialisationT4> SpecialisationChangee;
        public static event Action<CarteElementaireT4> CartePosee;
        public static event Action<GateElementaireT4> GateChangee;
        public static event Action<ElementBossT4> ElementBossChange;
        public static event Action<BossElementaireVaincuT4> BossElementaireVaincu;
        public static event Action<DonjonT4> DonjonChange;

        internal static void PublierSpecialisation(ChoixSpecialisationT4 e)
            => SpecialisationChangee?.Invoke(e);
        internal static void PublierCarte(CarteElementaireT4 e)
            => CartePosee?.Invoke(e);
        internal static void PublierGate(GateElementaireT4 e)
            => GateChangee?.Invoke(e);
        internal static void PublierElementBoss(ElementBossT4 e)
            => ElementBossChange?.Invoke(e);
        internal static void PublierBossElementaire(BossElementaireVaincuT4 e)
            => BossElementaireVaincu?.Invoke(e);
        internal static void PublierDonjon(DonjonT4 e)
            => DonjonChange?.Invoke(e);
    }
}
