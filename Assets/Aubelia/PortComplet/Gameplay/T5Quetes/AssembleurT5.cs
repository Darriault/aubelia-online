// Assembleur T5 : un composant à poser EN PLUS des AssembleurT1-T4
// (inchangés). Crée coordinateur T5 (éveil + contrats endgame) +
// journal endgame (touche journal, remplace le journal Acte II T4) +
// carte endgame (touche carte, remplace la carte T4) + fenêtre
// accessibilité (touche accessibilité, défaut O). Touche sauvegarde
// rebindable (défaut F5) : sauvegarde T1+T2+T3+T4+T5.
// La cinématique d'ouverture (CinematiqueOuvertureT5, UI/T5) se pose
// dans la scène d'accueil à la place de FluxAccueilAubelia, pas ici.
using Aubelia.PortComplet.Gameplay.T4Quetes;
using Aubelia.UI.T4;
using Aubelia.UI.T5;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.UI;
using Aubelia.Quetes;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T5Quetes
{
    public class AssembleurT5 : MonoBehaviour
    {
        [Tooltip("Parler au donneur d'éveil courant avec la touche " +
                 "interagir, sans proximité (intégration en attendant " +
                 "les PNJ Monde).")]
        public bool InteractionDonneurDistance;

        public CoordinateurT5 Coordinateur { get; private set; }
        public JournalEndgameT5 Journal { get; private set; }
        public CarteEndgameT5 Carte { get; private set; }
        public FenetreAccessibiliteT5 Accessibilite { get; private set; }

        bool _branche, _erreurSignalee;

        void Start()
        {
            // Accessibilite PARTOUT, des la ville (audit D-08 : elle
            // n'existait qu'en cartes elementaires, la ou le joueur
            // arrive niveau ~35 ; touche O muette en ville). Elle ne
            // depend ni du coordinateur T4 ni de l'endgame.
            Accessibilite =
                gameObject.AddComponent<FenetreAccessibiliteT5>();
            Accessibilite.Brancher();
            EssayerBrancher();
        }

        // L'ordre des Start Unity n'est pas garanti : si AssembleurT4
        // n'a pas encore créé son coordinateur, on réessaie chaque frame.
        void EssayerBrancher()
        {
            if (_branche) return;
            var t4 = FindFirstObjectByType<CoordinateurT4>();
            if (t4 == null || t4.Chaine == null)
            {
                if (!_erreurSignalee)
                {
                    _erreurSignalee = true;
                    Debug.LogWarning("AssembleurT5 : en attente du " +
                                     "CoordinateurT4 (AssembleurT1-T4).");
                }
                return;
            }
            _branche = true;
            Coordinateur = gameObject.AddComponent<CoordinateurT5>();
            Coordinateur.Initialiser(t4);
            Journal = gameObject.AddComponent<JournalEndgameT5>();
            Journal.Brancher(Coordinateur);
            Carte = gameObject.AddComponent<CarteEndgameT5>();
            Carte.Brancher(Coordinateur);
            // (Accessibilite deja creee dans Start, partout.)
            // Remplacements T5 (mêmes touches) sans toucher les
            // fichiers T4 : journal/carte Acte II désactivés.
            var journalT4 = FindFirstObjectByType<JournalActe2T4>();
            if (journalT4 != null) journalT4.enabled = false;
            // Carte/minimap : NE PAS désactiver CarteMondeT4. La carte
            // endgame T5 n'a pas de minimap : la désactiver laissait
            // tout le jeu sans minimap. Arbitrage par scène
            // (CarteAubeliaCommune) : minimap T4 en élémentaire,
            // grande carte M = T4 là (zone/monde, QA 2026-12-17),
            // éveil/contrats T5 par bouton de la carte, T2/T3 ailleurs.
            // Dialogues/messages VISIBLES (audit 2026-12-16 P0 :
            // avant, Debug.Log seulement des la foret, le joueur ne
            // voyait ni dialogue donneur ni recompense). Meme bandeau
            // + toast que T1, tracker alimente par toutes les tranches.
            var assembleurT1 = FindFirstObjectByType<AssembleurT1>();
            Coordinateur.Message += m =>
            {
                Debug.Log("[T5] " + m);
                if (assembleurT1 != null) assembleurT1.AfficherToast(m);
            };
            Coordinateur.Dialogue += lignes =>
            {
                Debug.Log("[T5 dialogue] " + string.Join(" / ", lignes));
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
            var q = Coordinateur.Chaine.EveilCourant;
            if (q != null) Coordinateur.ParlerPnj(q.DonneurId);
        }
    }
}
