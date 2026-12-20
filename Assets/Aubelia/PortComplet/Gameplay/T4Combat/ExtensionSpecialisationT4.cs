using UnityEngine;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Gameplay.T3Combat;

namespace Aubelia.PortComplet.Gameplay.T4Combat
{
    /// <summary>
    /// Composant spécialisation niveau 30, posé sur le GameObject du
    /// joueur T1 existant. Ne prend pas la barre 1-5 (T2/T3 la
    /// gardent selon la lignée) : lit niveau, classe d'évolution et
    /// accordage depuis ExtensionJoueurT2 ou T3 si présentes, sinon
    /// depuis ses champs (scène de test). Le choix de branche passe
    /// par ChoisirBranche (premier choix gratuit, changement à la
    /// forge), les chiffres par Gestion (hooks dégâts/soin/recharge/
    /// rayon lus par l'intégration). Déblocage "specialisation" :
    /// quête boss 30 des Mines (T3) ; l'intégration pose
    /// DeblocageSpecialisation depuis la sauvegarde/quêtes.
    /// </summary>
    public sealed class ExtensionSpecialisationT4 : MonoBehaviour
    {
        [Header("Progression (repli si aucune extension T2/T3)")]
        public int Niveau = 30;
        public string ClasseEvolutionId = ""; // niveau 10
        public string AccordageId = "";       // braise/rosee/brume/pierre
        public bool DeblocageSpecialisation;  // boss 30 des Mines (T3)

        public GestionSpecialisationT4 Gestion { get; } =
            new GestionSpecialisationT4();
        public string BrancheId => Gestion.BrancheId;

        void Awake() => Synchroniser();

        /// <summary>Relit la progression T2/T3 si une extension est là.</summary>
        public void Synchroniser()
        {
            var t3 = GetComponent<ExtensionJoueurT3>();
            var t2 = GetComponent<ExtensionJoueurT2>();
            if (t3 != null && t3.enabled)
            {
                Niveau = t3.Niveau;
                ClasseEvolutionId = t3.ClasseEvolutionId;
                AccordageId = t3.AccordageId;
            }
            else if (t2 != null && t2.enabled)
            {
                Niveau = t2.Niveau;
                ClasseEvolutionId = t2.ClasseEvolutionId;
                AccordageId = t2.AccordageId;
            }
            Gestion.DefinirClasseEvolution(ClasseEvolutionId);
        }

        public bool PeutChoisir =>
            Gestion.Debloque(Niveau, DeblocageSpecialisation);

        /// <summary>Branches offertes à la classe d'évolution actuelle.</summary>
        public EffetBrancheT4[] BranchesOffertes() =>
            CatalogueEffetsSpecialisationT4.PourClasse(ClasseEvolutionId);

        /// <summary>
        /// Choix/changement de branche. orDisponible/orDepense : la
        /// bourse appartient à l'intégration (économie T3), ce lot ne
        /// fait que valider et annoncer le coût.
        /// </summary>
        public bool ChoisirBranche(string brancheId, bool aLaForge,
            int orDisponible, out int orDepense, out string raison)
        {
            Synchroniser();
            return Gestion.Choisir(brancheId, Niveau,
                DeblocageSpecialisation, aLaForge, orDisponible,
                out orDepense, out raison);
        }

        /// <summary>Réinjection sauvegarde.</summary>
        public void Restaurer(string classeEvolutionId, string brancheId,
            bool deblocageSpecialisation)
        {
            ClasseEvolutionId = classeEvolutionId ?? "";
            DeblocageSpecialisation = deblocageSpecialisation;
            Gestion.Restaurer(ClasseEvolutionId, brancheId);
        }
    }
}
