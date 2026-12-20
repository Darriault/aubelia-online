using UnityEngine;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Gameplay.T3Combat;
using Aubelia.PortComplet.Gameplay.T4Combat;

namespace Aubelia.PortComplet.Gameplay.T5Combat
{
    /// <summary>
    /// Composant éveil/endgame T5, posé sur le GameObject du
    /// joueur T1 existant. Ne prend pas la barre 1-5 (T2/T3 la
    /// gardent, l'ultime éveillé remplace l'ultime dans
    /// l'emplacement "ult" via SortUltimeActif) : lit niveau et
    /// classe d'évolution depuis ExtensionJoueurT2/T3, la branche
    /// de spécialisation depuis ExtensionSpecialisationT4, sinon
    /// depuis ses champs (scène de test). Branche les contrats
    /// endgame sur les événements T1 (MonstreTue / ButinTombe) :
    /// aucun fichier T1-T4 modifié. Déblocage "eveil" : quête
    /// debloc_eveil (cœur d'étoile + cœur de montagne) ;
    /// l'intégration pose DeblocageEveil depuis la sauvegarde.
    /// Aucun design ni son par code : l'ultime éveillé réutilise
    /// icône/strip de l'ultime existant, sons réels via le
    /// présentateur existant à l'intégration.
    /// </summary>
    public sealed class ExtensionEveilT5 : MonoBehaviour
    {
        [Header("Progression (repli si aucune extension T2/T3/T4)")]
        public int Niveau = 50;
        public string ClasseEvolutionId = ""; // niveau 10
        public string BrancheSpecialisationId = ""; // niveau 30 (T4)
        public bool DeblocageEveil; // quête debloc_eveil

        public GestionEveilT5 Eveil { get; } = new GestionEveilT5();
        public GestionContratsT5 Contrats { get; } =
            new GestionContratsT5();
        public string VoieId => Eveil.VoieId;
        public bool EveilChoisi => !string.IsNullOrEmpty(VoieId);

        CatalogueGameplay _catalogue;

        void Awake()
        {
            Synchroniser();
            try { _catalogue = CatalogueGameplay.Charger(); }
            catch (System.Exception) { _catalogue = null; }
        }

        void OnEnable()
        {
            EvenementsCombatT1.MonstreTue += SurMonstreTue;
            EvenementsCombatT1.ButinTombe += SurButinTombe;
        }

        void OnDisable()
        {
            EvenementsCombatT1.MonstreTue -= SurMonstreTue;
            EvenementsCombatT1.ButinTombe -= SurButinTombe;
        }

        void SurMonstreTue(MortMonstreT1 e) =>
            Contrats.SignalerMort(e.MonstreId, e.ZoneId);

        void SurButinTombe(ButinT1 e) => Contrats.SignalerButin(e.Items);

        /// <summary>Relit la progression T2/T3/T4 si présentes.</summary>
        public void Synchroniser()
        {
            var t3 = GetComponent<ExtensionJoueurT3>();
            var t2 = GetComponent<ExtensionJoueurT2>();
            if (t3 != null && t3.enabled)
            {
                Niveau = t3.Niveau;
                ClasseEvolutionId = t3.ClasseEvolutionId;
            }
            else if (t2 != null && t2.enabled)
            {
                Niveau = t2.Niveau;
                ClasseEvolutionId = t2.ClasseEvolutionId;
            }
            var spec = GetComponent<ExtensionSpecialisationT4>();
            if (spec != null && spec.enabled
                && !string.IsNullOrEmpty(spec.BrancheId))
                BrancheSpecialisationId = spec.BrancheId;
            Eveil.DefinirClasseEvolution(ClasseEvolutionId);
        }

        public bool PeutChoisir => Eveil.Debloque(Niveau,
            DeblocageEveil,
            !string.IsNullOrEmpty(BrancheSpecialisationId));

        /// <summary>Voies offertes à la classe d'évolution actuelle.</summary>
        public VoieEveilT5[] VoiesOffertes() =>
            CatalogueEveilT5.PourClasse(ClasseEvolutionId);

        /// <summary>
        /// Choix/changement de voie. orDisponible/orDepense : la
        /// bourse appartient à l'intégration (économie), ce lot ne
        /// fait que valider et annoncer le coût.
        /// </summary>
        public bool ChoisirVoie(string voieId, bool aLaForge,
            int orDisponible, out int orDepense, out string raison)
        {
            Synchroniser();
            return Eveil.Choisir(voieId, Niveau, DeblocageEveil,
                !string.IsNullOrEmpty(BrancheSpecialisationId),
                aLaForge, orDisponible, out orDepense, out raison);
        }

        /// <summary>
        /// Sort à poser dans l'emplacement "ult" de la barre 1-5 :
        /// l'ultime éveillé si une voie est choisie, sinon l'ultime
        /// du catalogue de la classe. Null si catalogue absent.
        /// </summary>
        public SortDef SortUltimeActif()
        {
            if (_catalogue == null) return null;
            if (EveilChoisi)
                return CatalogueEveilT5.CreerSortEveil(_catalogue,
                    ClasseEvolutionId);
            var def = CatalogueEveilT5.UltimePour(ClasseEvolutionId);
            return def != null ? _catalogue.Sort(def.UltimeBaseSlug)
                : null;
        }

        /// <summary>Accepte un contrat endgame au panneau.</summary>
        public bool AccepterContrat(string contratId, int palier,
            int jour, out string raison)
        {
            Synchroniser();
            return Contrats.Accepter(contratId, palier, Niveau,
                EveilChoisi, jour, out raison);
        }

        /// <summary>Réinjection sauvegarde.</summary>
        public void Restaurer(string classeEvolutionId, string voieId,
            string brancheSpecialisationId, bool deblocageEveil)
        {
            ClasseEvolutionId = classeEvolutionId ?? "";
            BrancheSpecialisationId = brancheSpecialisationId ?? "";
            DeblocageEveil = deblocageEveil;
            Eveil.Restaurer(ClasseEvolutionId, voieId);
        }
    }
}
