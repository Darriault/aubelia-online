// Assembleur T4 : un composant à poser EN PLUS des AssembleurT1/T2/T3
// (inchangés). Crée coordinateur T4 + journal Acte II (L, remplace le
// journal des Mines T3) + carte du monde 6+12 (M, remplace la carte
// des Mines T3) + fenêtre villages/services/marchands/matériaux (V) +
// fenêtre spécialisation (K). La fenêtre forge/marchands T3 (F) reste
// active telle quelle (forge +10, lueur, kits) : V y renvoie.
// F5 sauvegarde T1+T2+T3+T4 (les F5 précédents sauvent aussi leurs
// couches : idempotent, mêmes fichiers).
using Aubelia.PortComplet.Gameplay.T3Quetes;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.UI;
using Aubelia.UI.T3;
using Aubelia.UI.T4;
using Aubelia.Quetes;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aubelia.PortComplet.Gameplay.T4Quetes
{
    public class AssembleurT4 : MonoBehaviour
    {
        [Tooltip("Parler au donneur T4 courant avec E, sans proximité " +
                 "(intégration en attendant les PNJ Monde).")]
        public bool InteractionDonneurDistance;

        public CoordinateurT4 Coordinateur { get; private set; }
        public JournalActe2T4 Journal { get; private set; }
        public CarteMondeT4 Carte { get; private set; }
        public FenetreVillagesT4 Villages { get; private set; }
        public FenetreSpecialisationT4 Specialisation { get; private set; }

        bool _branche, _erreurSignalee;

        void Start() => EssayerBrancher();

        // L'ordre des Start Unity n'est pas garanti : si AssembleurT3
        // n'a pas encore créé son coordinateur, on réessaie chaque frame.
        void EssayerBrancher()
        {
            if (_branche) return;
            var t3 = FindFirstObjectByType<CoordinateurT3>();
            if (t3 == null || t3.Chaine == null)
            {
                if (!_erreurSignalee)
                {
                    _erreurSignalee = true;
                    Debug.LogWarning("AssembleurT4 : en attente du " +
                                     "CoordinateurT3 (AssembleurT1 + T2 + T3).");
                }
                return;
            }
            _branche = true;
            Coordinateur = gameObject.AddComponent<CoordinateurT4>();
            Coordinateur.Initialiser(t3);
            Journal = gameObject.AddComponent<JournalActe2T4>();
            Journal.Brancher(Coordinateur);
            Carte = gameObject.AddComponent<CarteMondeT4>();
            Carte.Brancher(Coordinateur);
            Villages = gameObject.AddComponent<FenetreVillagesT4>();
            Villages.Brancher(Coordinateur);
            Specialisation =
                gameObject.AddComponent<FenetreSpecialisationT4>();
            Specialisation.Brancher(Coordinateur);
            // Remplacements T4 (mêmes touches) sans toucher les fichiers
            // T3 : journal/carte des Mines désactivés. Forge T3 (F)
            // conservée, V y renvoie via OuvrirForge.
            var journalT3 = FindFirstObjectByType<JournalMinesT3>();
            if (journalT3 != null) journalT3.enabled = false;
            // Carte/minimap : NE PAS désactiver CarteMinesT3.
            // Arbitrage par scène (CarteAubeliaCommune) : T3 garde
            // les Mines, T4 prend les cartes élémentaires. La
            // désactiver laissait les Mines sans minimap.
            var forgeT3 = FindFirstObjectByType<FenetreForgeMarchandsT3>();
            if (forgeT3 != null)
                Villages.OuvrirForge = () => forgeT3.Ouvrir();
            // Dialogues/messages VISIBLES (audit 2026-12-16 P0 :
            // avant, Debug.Log seulement des la foret, le joueur ne
            // voyait ni dialogue donneur ni recompense). Meme bandeau
            // + toast que T1, tracker alimente par toutes les tranches.
            var assembleurT1 = FindFirstObjectByType<AssembleurT1>();
            Coordinateur.Message += m =>
            {
                Debug.Log("[T4] " + m);
                if (assembleurT1 != null) assembleurT1.AfficherToast(m);
            };
            Coordinateur.Dialogue += lignes =>
            {
                Debug.Log("[T4 dialogue] " + string.Join(" / ", lignes));
                if (assembleurT1 != null)
                    assembleurT1.AfficherDialogue(lignes);
                else
                    // Repli autonome (audit A) : sans assembleur T1
                    // en scene, le dialogue ne retombe plus en
                    // Debug.Log invisible — bandeau local reutilise.
                    (GetComponent<QuestDialogueUi>()
                     ?? gameObject.AddComponent<QuestDialogueUi>())
                        .Show(lignes);
            };
            Coordinateur.EtatChange += TrackerQuetesAubelia.Rafraichir;
            TrackerQuetesAubelia.Rafraichir();
        }

        void Update()
        {
            if (Coordinateur == null) { EssayerBrancher(); return; }
            if (AccessibiliteT5.Appuyee("sauvegarde")) Coordinateur.Sauver();
            if (InteractionDonneurDistance
                && AccessibiliteT5.Appuyee("interagir"))
                ParlerDonneurCourant();
        }

        public void ParlerDonneurCourant()
        {
            var q = Coordinateur.Chaine.HistoireCourante;
            if (q != null) Coordinateur.ParlerPnj(q.DonneurId);
        }
    }
}
