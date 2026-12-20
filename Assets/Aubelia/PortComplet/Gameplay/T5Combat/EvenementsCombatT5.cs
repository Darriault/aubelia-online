using System;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T5Combat
{
    // ------------------------------------------------------------------
    // Interfaces publiques du lot ÉVEIL / ENDGAME T5 (niveau 50,
    // contrats répétables chasse/collecte/boss, scaling endgame).
    //
    // Compatibilité T1/T2/T3/T4 (contrat, ne pas casser) : morts,
    // butin et expérience passent toujours par EvenementsCombatT1
    // (MonstreTue / ButinTombe / ExperienceGagnee), phases de boss
    // et boss vaincu par EvenementsCombatT2, spécialisation par
    // EvenementsCombatT4. Ce hub-ci n'ajoute que ce que T1-T4 ne
    // connaissent pas : choix de voie d'éveil (niveau 50), état des
    // contrats endgame et scaling de palier appliqué à un monstre
    // ou un boss de contrat. Notifications seulement : s'abonner
    // OnEnable, désabonner OnDisable.
    // ------------------------------------------------------------------

    /// <summary>
    /// Voie d'éveil choisie pour la classe d'évolution ("" = pas
    /// encore choisie), ou refus motivé. Aspect : "frappe" (frappe
    /// légendaire, catalogue debloc_eveil) ou "coeur" (survie/soutien).
    /// </summary>
    public struct ChoixEveilT5
    {
        public string ClasseEvolutionId; // garde_brume, lame_cendres, ...
        public string VoieId;            // "" si aucune / refus
        public string NomVoie;
        public string Aspect;            // frappe / coeur
        public string UltimeEveilSlug;   // sort d'éveil actif, "" si aucun
        public int Niveau;
        public bool Debloque;            // niveau >= 50 + déblocage éveil
        public bool PremiereFois;        // false = changement à la forge
        public string Raison;            // refus lisible pour l'UI, sinon ""
    }

    /// <summary>
    /// État d'un contrat endgame : accepté, progression, terminé
    /// (récompenses portées ici pour l'UI/l'intégration, qui les
    /// verse dans l'inventaire/économie), abandonné ou refusé.
    /// </summary>
    public struct ContratT5
    {
        public string ContratId;
        public string NomContrat;
        public string Type;        // chasse / collecte / boss
        public string ZoneId;      // carte T4 ou "mines"
        public int Palier;         // 1 Éprouvé / 2 supérieur / 3 Éveil
        public string Etape;       // accepte / progression / termine /
                                   // abandonne / refuse
        public int Progression;    // objectif courant
        public int Objectif;       // objectif total
        public int Or;             // récompenses si terminé, sinon 0
        public int Experience;     // idem (convertie en éclats au niv. 50)
        public int EclatsEveil;    // éclats d'éveil versés si terminé
        public string Raison;      // refus lisible, sinon ""
    }

    /// <summary>
    /// Scaling endgame appliqué à une définition de monstre/boss de
    /// contrat (palier de contrat + groupe T4 composés), pour que
    /// l'UI affiche la difficulté réelle sans la recalculer.
    /// </summary>
    public struct ScalingEndgameT5
    {
        public string MonstreId;
        public string NomAffiche;
        public int Palier;          // 1 / 2 / 3
        public int TailleGroupe;    // 1 = solo (toujours possible)
        public float MultPv;        // palier x groupe, composé
        public float MultDegats;
        public float MultRecompenses;
        public int PvMaxApres;
        public int DegatsApres;
        public Vector3 Position;
    }

    /// <summary>Hub d'événements T5 (complément d'EvenementsCombatT1-T4).</summary>
    public static class EvenementsCombatT5
    {
        public static event Action<ChoixEveilT5> EveilChange;
        public static event Action<ContratT5> ContratChange;
        public static event Action<ScalingEndgameT5> ScalingApplique;

        internal static void PublierEveil(ChoixEveilT5 e)
            => EveilChange?.Invoke(e);
        internal static void PublierContrat(ContratT5 e)
            => ContratChange?.Invoke(e);
        internal static void PublierScaling(ScalingEndgameT5 e)
            => ScalingApplique?.Invoke(e);
    }
}
