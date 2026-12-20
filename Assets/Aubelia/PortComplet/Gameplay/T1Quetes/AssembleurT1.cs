// Assembleur T1 : UN composant à poser dans la scène ville/Abords, il crée
// et branche coordinateur + HUD combat + minimap + tracker (QuestHud
// existant) + dialogue court (QuestDialogueUi existant) + inventaire Flyff
// 11 slots + journal + choix + forge Diablo (FenetreForgeMarchandsT3,
// branchée dès que possible partout où F est accessible : ville, forêt,
// intérieurs T1 seul ; en Mines/Crypte/T4 c'est AssembleurT3 qui la crée,
// jamais de doublon. FenetreForgeBoutique ne reste que le repli des
// premières frames, désactivée dès la forge Diablo branchée).
// Touches : 1-5 sorts (demande au lot Combat), R essence, E parler au
// donneur courant, F forge, I/B inventaire, L journal, J suivi, F5 sauver.
// E/F sont les points d'intégration en attendant les PNJ du lot Monde :
// Monde appellera Coordinateur.ParlerPnj(id) par proximité, mêmes effets.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T2Quetes;
using Aubelia.PortComplet.Gameplay.T3Quetes;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.PortComplet.InterfaceEquipement;
using Aubelia.Quetes;
using Aubelia.UI;
using Aubelia.UI.T1;
using Aubelia.UI.T3;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Aubelia.PortComplet.Gameplay.T1Quetes
{
    public class AssembleurT1 : MonoBehaviour
    {
        [Tooltip("Charge l'emplacement CHOISI à la sélection " +
                 "(PlayerPrefs). Vide/illisible : message + sauvegarde " +
                 "verrouillée, jamais de personnage créé en silence.")]
        public bool DemarrageAuto = true;
        [Tooltip("Obsolète (P0 2026-12-16) : plus aucune création " +
                 "silencieuse au démarrage. Champ gardé pour les " +
                 "scènes/builders existants, ignoré.")]
        public string NomNouveauPersonnage = "Voyageur";
        [Tooltip("Vrai = E parle au donneur courant de n'importe où " +
                 "(scène sans PNJ). Intégration T1 : faux, E = PNJ à " +
                 "proximité seulement (PontEvenementsT1).")]
        public bool InteractionDonneurDistance; // défaut faux : E = proximité

        public CoordinateurT1 Coordinateur { get; private set; }
        public HudCombatT1 Hud { get; private set; }
        public MinimapT1 Minimap { get; private set; }
        public InventaireFlyffT1 Inventaire { get; private set; }
        public JournalQuetesT1 Journal { get; private set; }
        public FenetreChoixT1 Choix { get; private set; }
        public FenetreForgeBoutique Forge { get; private set; }
        /// <summary>Forge Diablo branchée par cet assembleur (null
        /// en Mines/Crypte/T4 : celle d'AssembleurT3 fait foi).</summary>
        public FenetreForgeMarchandsT3 ForgeDiablo { get; private set; }
        CoordinateurT3 _coordForgeDiablo;
        bool _forgeDiabloBranchee;
        public QuestHud Tracker { get; private set; }
        public QuestDialogueUi Dialogue { get; private set; }

        /// <summary>Obsolete : les touches 1-5 appartiennent au
        /// combattant (JoueurT1 / extension T2-T3 PrendreBarre), seule
        /// source de la barre affichee=lancee (audit 2026-12-16).
        /// Conserve pour compatibilite, plus jamais emis ici.</summary>
        public event Action<int, string> DemandeSort; // touche, slug

        Text _toast;
        GameObject _toastFond;
        float _toastJusqua;

        void Awake()
        {
            Coordinateur = gameObject.AddComponent<CoordinateurT1>();
            Coordinateur.Initialiser();
            Hud = gameObject.AddComponent<HudCombatT1>();
            Minimap = gameObject.AddComponent<MinimapT1>();
            Inventaire = gameObject.AddComponent<InventaireFlyffT1>();
            Journal = gameObject.AddComponent<JournalQuetesT1>();
            Choix = gameObject.AddComponent<FenetreChoixT1>();
            Forge = gameObject.AddComponent<FenetreForgeBoutique>();
            Tracker = gameObject.AddComponent<QuestHud>();
            Dialogue = gameObject.AddComponent<QuestDialogueUi>();

            Hud.Brancher(Coordinateur);
            Minimap.Brancher(Coordinateur);
            Inventaire.Brancher(Coordinateur);
            Journal.Brancher(Coordinateur);
            Choix.Brancher(Coordinateur);
            Forge.Brancher(Coordinateur.Joueur.Inventaire, Coordinateur.Joueur.Forge);

            Coordinateur.Dialogue += lignes => Dialogue.Show(lignes);
            Coordinateur.Message += Toast;
            Inventaire.Message += Toast;
            Choix.Message += Toast;
            Coordinateur.ChoixRequis += () => Choix.OuvrirSiRequis();
            Coordinateur.EtatChange += RafraichirTout;
            Coordinateur.Chaine.QueteDisponible += q =>
                Toast($"Nouvelle quête chez {q.donneur} ({q.lieuDepart}) : {q.titre}");

            ConstruireToast();
            if (DemarrageAuto)
            {
                // Bon emplacement dès l'assembleur (P0) : celui choisi
                // à la sélection, pas toujours le 1. Le pont T5 n'est
                // plus qu'un filet de sécurité.
                int choisi = EmplacementsAubelia.Borner(PlayerPrefs.GetInt(
                    EmplacementsAubelia.ClePlayerPrefs, 1));
                if (Coordinateur.Sauvegarde.Existe(choisi))
                {
                    if (!Coordinateur.Charger(choisi))
                        Toast("Sauvegarde de l'emplacement " + choisi
                              + " illisible : rien n'a été écrasé, "
                              + "sauvegarde verrouillée. Retourne à "
                              + "la sélection.");
                }
                else
                {
                    Coordinateur.SignalerEmplacementVide(choisi);
                    Toast("Emplacement " + choisi + " vide : crée un "
                          + "personnage à l'écran de sélection. "
                          + "Aucun personnage créé en silence.");
                }
                RebrancherForge();
            }
            RafraichirTout();
        }

        // L'état joueur est remplacé au nouveau/chargement : rebrancher la forge.
        void RebrancherForge() =>
            Forge.Brancher(Coordinateur.Joueur.Inventaire, Coordinateur.Joueur.Forge);

        void Update()
        {
            if (!_forgeDiabloBranchee) EssayerBrancherForgeDiablo();
            if (_toastFond != null && _toastFond.activeSelf &&
                Time.unscaledTime > _toastJusqua)
                _toastFond.SetActive(false);
            // Touches 1-5 : PAS ici. Le combattant actif les ecoute
            // deja (JoueurT1, ou extension T2/T3 PrendreBarre) et le
            // HUD affiche sa barre + sa recharge reelle. L'ancienne
            // double ecoute affichait un sort et en lancait un autre,
            // avec des toasts "en recharge" faux (audit 2026-12-16).
            if (UiFactory.KeyPressed(Key.R) && !EssenceGereeParExtension())
                Toast("Essence : " + Coordinateur.CyclerEssence());
            if (InteractionDonneurDistance
                && AccessibiliteT5.Appuyee("interagir"))
                ParlerDonneurCourant();
            // Forge/sauvegarde rebindables (passe totale : avant F/F5
            // codes dur ici, le rebind ne changeait rien en ville).
            if (AccessibiliteT5.Appuyee("forge")) OuvrirForge();
            if (AccessibiliteT5.Appuyee("sauvegarde"))
            {
                bool ok = Coordinateur.Sauver();
                // Forge Diablo branchée ici : F5 pose aussi les
                // sidecars v2+v3 (stocks marchands, stats forge),
                // comme la cascade F5 des scènes Mines/T4. Un
                // refus de verrou s'annonce via le toast T3.
                if (_coordForgeDiablo != null)
                    _coordForgeDiablo.Sauver();
                Toast(ok ? "Partie sauvegardée."
                      : Coordinateur.RaisonVerrouSauvegarde.Length > 0
                          ? Coordinateur.RaisonVerrouSauvegarde
                          : "Échec de sauvegarde.");
            }
        }

        /// <summary>Intégration Monde : proximité PNJ -> même appel.</summary>
        public void ParlerDonneurCourant()
        {
            var q = Coordinateur.Chaine.Courante;
            if (q == null) { Toast("Chaîne T1 terminée — la suite arrive en T2."); return; }
            var donneurs = RegistreT1.Donneurs(q.id);
            if (donneurs.Length > 0) Coordinateur.ParlerPnj(donneurs[0].PnjId);
            RafraichirTout();
        }

        // Le Runiste T3 cycle son essence lui-meme (R) : ne pas
        // cycler une deuxieme copie qui divergerait de l'affichage.
        bool EssenceGereeParExtension()
        {
            var ext3 = FindFirstObjectByType<
                Aubelia.PortComplet.Gameplay.T3Combat.ExtensionJoueurT3>();
            return ext3 != null && ext3.enabled && ext3.PrendreBarre
                   && ext3.ClasseBaseId == "runiste";
        }

        public void OuvrirForge()
        {
            // Forge T3 presente : elle possede F (bascule propre),
            // la forge T1 ne s'ouvre plus en alternance (audit P0).
            if (FindFirstObjectByType<Aubelia.UI.T3.FenetreForgeMarchandsT3>()
                != null)
                return;
            if (Forge.EstOuverte) { Forge.Fermer(); return; }
            if (!Coordinateur.Joueur.ADeblocage("forge"))
            {
                Toast("Forge verrouillée — quête de Bram, niveau 3.");
                return;
            }
            RebrancherForge();
            Forge.OuvrirForge();
        }

        /// <summary>Forge Diablo partout où F est accessible
        /// (2026-12-17 : absente en ville T1, F ouvrait l'ancienne
        /// FenetreForgeBoutique). On ne crée QUE les coordinateurs
        /// manquants + la fenêtre : pas d'AssembleurT3 complet,
        /// qui désactiverait le livre T2 et prendrait journal (L)
        /// et carte (M) en ville. En Mines/Crypte/T4, AssembleurT3
        /// est posé : on le laisse créer la sienne (aucun doublon),
        /// on cesse juste de réessayer quand elle existe. La
        /// fenêtre possède F (bascule + verrou Bram niveau 3) ;
        /// OuvrirForge ci-dessus ne fait que s'effacer devant elle.</summary>
        void EssayerBrancherForgeDiablo()
        {
            if (FindFirstObjectByType<FenetreForgeMarchandsT3>()
                != null)
            { _forgeDiabloBranchee = true; return; }
            if (FindFirstObjectByType<AssembleurT3>() != null)
                return; // il branche la sienne, réessayer plus tard

            var coord2 = FindFirstObjectByType<CoordinateurT2>();
            bool coord2Cree = coord2 == null;
            if (coord2Cree)
            {
                // Intérieur T1 seul : coordinateur T2 nu (aucune
                // UI T2 posée, journal/carte T1 intacts).
                coord2 = gameObject.AddComponent<CoordinateurT2>();
                coord2.Initialiser(Coordinateur);
            }
            if (coord2.Chaine == null) return;

            var coord3 = FindFirstObjectByType<CoordinateurT3>();
            bool coord3Cree = coord3 == null;
            if (coord3Cree)
            {
                coord3 = gameObject.AddComponent<CoordinateurT3>();
                coord3.Initialiser(coord2);
            }
            if (coord3.Chaine == null) return;

            ChargerExtensionsForge(coord2, coord2Cree,
                                   coord3, coord3Cree);
            _coordForgeDiablo = coord3;
            ForgeDiablo = gameObject
                .AddComponent<FenetreForgeMarchandsT3>();
            ForgeDiablo.Brancher(coord3);
            ForgeDiablo.MessageVerrou += Toast;
            // Messages/dialogues VISIBLES comme en Mines
            // (AssembleurT3) : achats, forge, refus de verrou.
            coord3.Message += Toast;
            coord3.Dialogue += lignes => Dialogue.Show(lignes);
            coord3.EtatChange += TrackerQuetesAubelia.Rafraichir;
            // L'ancienne forge ne doit plus jamais s'ouvrir.
            if (Forge != null) { Forge.Fermer(); Forge.enabled = false; }
            _forgeDiabloBranchee = true;
            Debug.Log("[Forge] Forge Diablo branchée par " +
                      "AssembleurT1 (scène sans AssembleurT3" +
                      (coord2Cree ? ", CoordinateurT2 créé" : "") +
                      ").");
        }

        /// <summary>Charge les sidecars des coordinateurs créés
        /// ici, comme PontEvenementsT3 en Mines : sans ça, le
        /// verrou fail-closed refuserait l'autosave forge (sidecar
        /// existant pas chargé) et stocks/stats repartiraient à
        /// zéro en ville. Un coordinateur déjà présent (Assembleur
        /// T2 + son pont) garde son chargement, on n'y touche pas.
        /// Refus = verrou marqué + warning, fichier intact.</summary>
        void ChargerExtensionsForge(CoordinateurT2 coord2,
                                    bool coord2Cree,
                                    CoordinateurT3 coord3,
                                    bool coord3Cree)
        {
            int emplacement = Coordinateur.Emplacement;
            if (!Coordinateur.Sauvegarde.Existe(emplacement))
                return; // pas de partie : rien à charger ni verrouiller
            if (coord2Cree)
            {
                var d2 = coord2.Sauvegarde.ChargerExtension(
                    emplacement, out string msg2, out _);
                if (d2 != null)
                {
                    coord2.MarquerExtensionChargee(
                        emplacement, Coordinateur.Joueur.Nom);
                    SauvegardeT2.VersEtat(d2, Coordinateur.Joueur,
                        coord2.Chaine, coord2.Competences,
                        coord2.ZonesVisitees);
                }
                else
                {
                    coord2.MarquerExtensionRefusee(emplacement, msg2);
                    Debug.LogWarning("[Forge] Extension v2 refusée : "
                                     + msg2);
                }
            }
            if (coord3Cree)
            {
                var d3 = coord3.Sauvegarde.ChargerExtension(
                    emplacement, out string msg3, out _);
                if (d3 != null)
                {
                    coord3.MarquerExtensionChargee(
                        emplacement, Coordinateur.Joueur.Nom);
                    SauvegardeT3.VersEtat(d3, Coordinateur.Joueur,
                                          coord3.Chaine, coord3);
                }
                else
                {
                    coord3.MarquerExtensionRefusee(emplacement, msg3);
                    Debug.LogWarning("[Forge] Extension v3 refusée : "
                                     + msg3);
                }
            }
        }

        /// <summary>Toast partage : les tranches T2-T5 affichent leurs
        /// messages ici plutot qu'en Debug.Log invisible (audit P0).</summary>
        public void AfficherToast(string message) => Toast(message);

        /// <summary>Dialogue partage T2-T5 (meme bandeau que T1).</summary>
        public void AfficherDialogue(string[] lignes)
        {
            if (Dialogue != null && lignes != null) Dialogue.Show(lignes);
        }

        void RafraichirTout()
        {
            Hud.Rafraichir();
            Minimap.Rafraichir();
            if (Inventaire.EstOuvert) Inventaire.Rafraichir();
            if (Journal.EstOuvert) Journal.Rafraichir();
            AlimenterTracker();
        }

        void AlimenterTracker()
        {
            var chaine = Coordinateur.Chaine;
            var q = chaine.Courante;
            if (q == null)
            {
                Tracker.SetQuests(new[]
                {
                    new TrackedQuest("La première minute volée",
                        "Chaîne 1-10 terminée — T2 : forêt, falaises, crypte")
                });
                return;
            }
            var suivie = new TrackedQuest(q.titre, $"{q.chapitre} — {q.lieuFin}");
            if (chaine.EnAttenteNiveau)
                suivie.objectives.Add(new QuestObjective(
                    $"Atteindre le niveau {q.niveau}",
                    Coordinateur.Joueur.Niveau, q.niveau));
            else if (!chaine.Active)
                suivie.objectives.Add(new QuestObjective(
                    $"Parler à {q.donneur} ({q.lieuDepart})", 0, 1));
            else
            {
                var objs = chaine.Objectifs(q);
                for (int i = 0; i < objs.Count; i++)
                    suivie.objectives.Add(new QuestObjective(
                        objs[i].Libelle, chaine.ProgressionDe(i), objs[i].Quantite));
            }
            Tracker.SetQuests(new[] { suivie });
        }

        void ConstruireToast()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaToastT1Canvas", typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var fond = UiFactory.FramedPanel(canvasGo.transform, "Toast",
                new Color(AubeliaPalette.Panel.r, AubeliaPalette.Panel.g,
                          AubeliaPalette.Panel.b, 0.94f),
                new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(-420, 168), new Vector2(420, 220), AubeliaPalette.Gold);
            _toastFond = fond.gameObject;
            _toast = UiFactory.Label(fond.transform, "", 18, AubeliaPalette.Cream,
                Vector2.zero, Vector2.one, new Vector2(18, 4), new Vector2(-18, -4),
                TextAnchor.MiddleCenter);
            _toastFond.SetActive(false);
        }

        void Toast(string message)
        {
            if (_toast == null || string.IsNullOrEmpty(message)) return;
            _toast.text = message;
            _toastFond.SetActive(true);
            _toastJusqua = Time.unscaledTime + 3.4f;
        }
    }
}
