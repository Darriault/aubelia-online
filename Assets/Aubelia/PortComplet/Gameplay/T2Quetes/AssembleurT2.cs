// Assembleur T2 : un composant à poser EN PLUS de l'AssembleurT1 (T1
// inchangé, verdict en attente). Crée coordinateur T2 + livre de quêtes
// complet (L, remplace le journal T1) + minimap/carte zones (M, remplace
// la minimap T1) + fenêtre compétences (N). F5 sauvegarde T1+T2.
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.UI;
using Aubelia.UI.T1;
using Aubelia.UI.T2;
using Aubelia.Quetes;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aubelia.PortComplet.Gameplay.T2Quetes
{
    public class AssembleurT2 : MonoBehaviour
    {
        [Tooltip("Parler au donneur T2 courant avec E, sans proximité " +
                 "(intégration en attendant les PNJ Monde).")]
        public bool InteractionDonneurDistance;

        public CoordinateurT2 Coordinateur { get; private set; }
        public LivreQuetesT2 Livre { get; private set; }
        public CarteMinimapT2 Carte { get; private set; }
        public FenetreCompetencesT2 Competences { get; private set; }

        void Start()
        {
            var t1 = FindFirstObjectByType<CoordinateurT1>();
            if (t1 == null)
            {
                Debug.LogError("AssembleurT2 : CoordinateurT1 introuvable " +
                               "(poser AssembleurT1 d'abord). T2 non branchée.");
                return;
            }
            // Réutiliser un CoordinateurT2 déjà créé (AssembleurT1
            // le crée nu pour la forge Diablo en scène T1 seul, et
            // la réparation portails ville peut poser cet
            // assembleur après coup) : jamais deux chaînes T2.
            Coordinateur = FindFirstObjectByType<CoordinateurT2>()
                ?? gameObject.AddComponent<CoordinateurT2>();
            if (Coordinateur.Chaine == null)
                Coordinateur.Initialiser(t1);
            Livre = gameObject.AddComponent<LivreQuetesT2>();
            Livre.Brancher(Coordinateur);
            Carte = gameObject.AddComponent<CarteMinimapT2>();
            Carte.Brancher(Coordinateur);
            Competences = gameObject.AddComponent<FenetreCompetencesT2>();
            Competences.Brancher(Coordinateur);
            // Remplacements T2 (mêmes touches/emplacements) : on désactive
            // les composants T1 correspondants, sans toucher leurs fichiers.
            var journalT1 = FindFirstObjectByType<JournalQuetesT1>();
            if (journalT1 != null) journalT1.enabled = false;
            // Carte/minimap : NE PAS désactiver MinimapT1. L'arbitrage
            // par scène (CarteAubeliaCommune) donne la minimap à T1 en
            // ville/intérieurs (plans peints) et à T2 en forêt/
            // falaises/crypte ; la désactiver tuait les plans
            // d'intérieur dès T2 posée (défaut cartes 2026-12-16).
            // Dialogues/messages VISIBLES (audit 2026-12-16 P0 :
            // avant, Debug.Log seulement des la foret, le joueur ne
            // voyait ni dialogue donneur ni recompense). Meme bandeau
            // + toast que T1, tracker alimente par toutes les tranches.
            var assembleurT1 = FindFirstObjectByType<AssembleurT1>();
            Coordinateur.Message += m =>
            {
                Debug.Log("[T2] " + m);
                if (assembleurT1 != null) assembleurT1.AfficherToast(m);
            };
            Coordinateur.Dialogue += lignes =>
            {
                Debug.Log("[T2 dialogue] " + string.Join(" / ", lignes));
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
            if (Coordinateur == null) return;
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
