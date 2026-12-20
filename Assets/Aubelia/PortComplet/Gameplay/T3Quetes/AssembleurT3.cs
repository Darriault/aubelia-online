// Assembleur T3 : un composant à poser EN PLUS des AssembleurT1/T2
// (inchangés). Crée coordinateur T3 + journal des Mines (L, remplace le
// livre T2) + carte des Mines (M, remplace la carte T2) + fenêtre
// forge/marchands/matériaux/kits (F, remplace la fenêtre forge T1).
// F5 sauvegarde T1+T2+T3 (les F5 T1/T2 sauvent aussi leurs couches :
// idempotent, mêmes fichiers).
using Aubelia.PortComplet.Gameplay.T2Quetes;
using Aubelia.PortComplet.InterfaceEquipement;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.UI;
using Aubelia.UI.T2;
using Aubelia.UI.T3;
using Aubelia.Quetes;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aubelia.PortComplet.Gameplay.T3Quetes
{
    public class AssembleurT3 : MonoBehaviour
    {
        [Tooltip("Parler au donneur T3 courant avec E, sans proximité " +
                 "(intégration en attendant les PNJ Monde).")]
        public bool InteractionDonneurDistance;

        public CoordinateurT3 Coordinateur { get; private set; }
        public JournalMinesT3 Journal { get; private set; }
        public CarteMinesT3 Carte { get; private set; }
        public FenetreForgeMarchandsT3 ForgeMarchands { get; private set; }
        FenetreForgeBoutique _forgeT1;

        bool _branche, _erreurSignalee;

        void Start() => EssayerBrancher();

        // L'ordre des Start Unity n'est pas garanti : si AssembleurT2
        // n'a pas encore créé son coordinateur, on réessaie chaque frame.
        void EssayerBrancher()
        {
            if (_branche) return;
            var t2 = FindFirstObjectByType<CoordinateurT2>();
            if (t2 == null || t2.Chaine == null)
            {
                if (!_erreurSignalee)
                {
                    _erreurSignalee = true;
                    Debug.LogWarning("AssembleurT3 : en attente du " +
                                     "CoordinateurT2 (AssembleurT1 + T2).");
                }
                return;
            }
            _branche = true;
            // Réutiliser coordinateur/forge déjà créés (AssembleurT1
            // branche la forge Diablo hors Mines ; si cet
            // assembleur était inactif à son scan, pas de doublon
            // de chaîne T3 ni de fenêtre F).
            bool coordCree = FindFirstObjectByType<CoordinateurT3>()
                             == null;
            Coordinateur = FindFirstObjectByType<CoordinateurT3>()
                ?? gameObject.AddComponent<CoordinateurT3>();
            if (Coordinateur.Chaine == null)
                Coordinateur.Initialiser(t2);
            Journal = gameObject.AddComponent<JournalMinesT3>();
            Journal.Brancher(Coordinateur);
            Carte = gameObject.AddComponent<CarteMinesT3>();
            Carte.Brancher(Coordinateur);
            bool forgeCree = FindFirstObjectByType<
                                 FenetreForgeMarchandsT3>() == null;
            ForgeMarchands = FindFirstObjectByType<
                                 FenetreForgeMarchandsT3>()
                ?? gameObject.AddComponent<FenetreForgeMarchandsT3>();
            ForgeMarchands.Brancher(Coordinateur);
            if (forgeCree)
                ForgeMarchands.MessageVerrou += m =>
                {
                    var t1 = FindFirstObjectByType<AssembleurT1>();
                    if (t1 != null) t1.AfficherToast(m);
                };
            // Remplacements T3 (mêmes touches) sans toucher les fichiers
            // T1/T2 : livre/carte T2 désactivés, fenêtre forge T1 fermée
            // dès que la T3 est ouverte (la touche F de T1 l'ouvre encore).
            var livreT2 = FindFirstObjectByType<LivreQuetesT2>();
            if (livreT2 != null) livreT2.enabled = false;
            // Carte/minimap : NE PAS désactiver CarteMinimapT2.
            // Arbitrage par scène (CarteAubeliaCommune) : T2 garde
            // ville/forêt/falaises/crypte, T3 prend les Mines. La
            // désactiver laissait ces zones sans minimap.
            _forgeT1 = FindFirstObjectByType<FenetreForgeBoutique>();
            // T3 remplace T1 : la forge T1 ne doit plus jamais
            // s'ouvrir (F alternait entre les deux, jamais fermee).
            if (_forgeT1 != null) { _forgeT1.Fermer(); _forgeT1.enabled = false; }
            // Dialogues/messages VISIBLES (audit 2026-12-16 P0 :
            // avant, Debug.Log seulement des la foret, le joueur ne
            // voyait ni dialogue donneur ni recompense). Meme bandeau
            // + toast que T1, tracker alimente par toutes les tranches.
            var assembleurT1 = FindFirstObjectByType<AssembleurT1>();
            // Coordinateur réutilisé : AssembleurT1 a déjà branché
            // toast/dialogue/tracker, ne pas doubler les toasts.
            if (coordCree)
            {
                Coordinateur.Message += m =>
                {
                    Debug.Log("[T3] " + m);
                    if (assembleurT1 != null)
                        assembleurT1.AfficherToast(m);
                };
                Coordinateur.Dialogue += lignes =>
                {
                    Debug.Log("[T3 dialogue] "
                              + string.Join(" / ", lignes));
                    if (assembleurT1 != null)
                        assembleurT1.AfficherDialogue(lignes);
                    else
                        // Repli autonome (audit A) : sans assembleur
                        // T1 en scene, le dialogue ne retombe plus
                        // en Debug.Log invisible — bandeau local.
                        (GetComponent<QuestDialogueUi>()
                         ?? gameObject.AddComponent<QuestDialogueUi>())
                            .Show(lignes);
                };
                Coordinateur.EtatChange +=
                    TrackerQuetesAubelia.Rafraichir;
            }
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
