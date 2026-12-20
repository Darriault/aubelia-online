// Cinématique d'ouverture finale T5 — branchement des assets
// EXISTANTS seulement, aucun design/son par code :
//   vidéo   : StreamingAssets/aubelia-cinematique-ouverture.mp4
//             (1280x720, 35,9 s mesurées au fichier ; la cible
//             « 40 s » du plan reste à confirmer par Dave)
//   images  : Resources/MenuAccueil/menu-accueil + selection-personnage
//             (sélection simpliste noir/or éclaircie validée par Dave)
//   audio   : BandeSonCinematiqueReelleAubelia (lot PhysiqueAudio)
//             montée en clips RÉELS existants ; la piste AAC générée
//             du mp4 est coupée par elle. Si un clip manque, silence
//             assumé + avertissement (défaut nommé), jamais de son
//             synthétisé de remplacement. Clics UI réels (ui_clic,
//             ui_confirmation) via AubeliaAudio.
// Flux : cinématique (fondu d'entrée doux, bouton Passer + Échap/
// Espace) -> fondu enchaîné -> menu « ENTRER DANS LE JEU » -> fondu
// -> sélection simpliste (entrer / créer via CreationPersonnageT5UI /
// supprimer par hook confirmé / retour). Aucun écran noir dur entre
// les écrans ; réduction des flashs = fondus raccourcis.
// Lot B menus (2026-12-17) : habillage = kit peint Flyff Godot
// porté en 9-slice (HabillageMenuAubelia, recoloré charbon chaud
// éclairci), layout fidèle Godot character_select.gd (cartes,
// clavier flèches/Entrée/Suppr/Échap, double-clic, confirmation
// modale de suppression focus Annuler) et principes WoW/GW2
// (liste de personnages à droite, action primaire unique en bas,
// secondaire atténué). Le panneau de droite COUVRE les noms
// factices gravés dans l'image de sélection (D-05) en attendant
// sa régénération sans personnages factices.
// Remplace FluxAccueilAubelia quand posé dans la scène d'accueil
// (ne pas poser les deux). Unity absent de la VM : aucun Play prétendu.
using System;
using System.Collections;
using System.IO;
using Aubelia.Audio;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.PortComplet.PhysiqueAudio;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Aubelia.UI.T5
{
    public class CinematiqueOuvertureT5 : MonoBehaviour
    {
        [Tooltip("Scène monde chargée depuis la sélection.")]
        public string sceneMonde = "CombatPrototype";
        [Tooltip("Durée des fondus enchaînés entre écrans (secondes).")]
        public float dureeFondu = 0.8f;

        /// <summary>Résumé d'un emplacement 1..3 (hook sauvegarde,
        /// lecture pure : aucun effet de bord).</summary>
        public Func<int, string> ResumeEmplacement;
        /// <summary>Un fichier existe sur l'emplacement (hook).</summary>
        public Func<int, bool> EmplacementOccupe;
        /// <summary>Personnage lisible, entrée permise (hook).</summary>
        public Func<int, bool> EmplacementPretAEntrer;
        /// <summary>Suppression d'un emplacement (hook) — appelée
        /// seulement après confirmation en deux temps ici.</summary>
        public Func<int, string> SupprimerEmplacement;
        /// <summary>Personnage complet d'un emplacement, lecture
        /// pure (aperçu 3D réel : modèle/tenue/sexe/classe).</summary>
        public Func<int, DonneesPersonnageT1> PersonnageEmplacement;
        /// <summary>Nom propre d'une classe du catalogue.</summary>
        public Func<string, string> NomClasse;
        /// <summary>Création branchée sur CoordinateurT1.</summary>
        public Func<int, string, string, string, string> CreerPersonnage;
        public int EmplacementChoisi = 1;

        VideoPlayer _video;
        GameObject _ecranVideo, _ecranAccueil, _ecranSelection;
        GameObject _confirmationModale;
        Text _messageSelection, _texteConfirmation;
        Button _btnEntrer, _btnCreer, _btnSupprimer, _btnAnnulerSuppr;
        int _dernierClicEmplacement = -1;
        float _dernierClicA = -10f;

        /// <summary>Écran de sélection visible : Échap y vaut
        /// retour (jamais ouverture des Paramètres par-dessus).</summary>
        public bool SelectionVisible =>
            _ecranSelection != null && _ecranSelection.activeSelf;
        readonly Text[] _textesEmplacements = new Text[4];
        readonly Image[] _fondsEmplacements = new Image[4];
        readonly ConfirmationSuppressionPersonnage _confirmation =
            new ConfirmationSuppressionPersonnage();
        CreationPersonnageT5UI _creation;
        ApercuPersonnageSelectionAubelia _apercu;
        bool _enTransition, _cinematiqueFinie;

        float Fondu => AccessibiliteT5.ReduireFlashs
            ? Mathf.Min(0.25f, dureeFondu) : dureeFondu;

        void Start()
        {
            // Bande-son réelle : ajoutée si absente (clips existants).
            if (GetComponent<BandeSonCinematiqueReelleAubelia>() == null)
                gameObject.AddComponent<BandeSonCinematiqueReelleAubelia>();

            UiFactory.EnsureEventSystem();
            var canvas = new GameObject("CanvasOuvertureT5",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(transform, false);
            canvas.GetComponent<Canvas>().renderMode =
                RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f; // comme toutes les fenetres

            ConstruireCinematique(canvas.transform);
            ConstruireAccueil(canvas.transform);
            ConstruireSelection(canvas.transform);
            _ecranAccueil.SetActive(false);
            _ecranSelection.SetActive(false);

            _creation = gameObject.AddComponent<CreationPersonnageT5UI>();
            _creation.CreerPersonnage = CreerDepuisSelection;
            _creation.RetourDemande = () => _ecranSelection.SetActive(true);
            _creation.Brancher(EmplacementChoisi);
            AccessibiliteT5.AppliquerEchelleInterface();

            LancerCinematique();
        }

        void ConstruireCinematique(Transform parent)
        {
            _ecranVideo = Ecran(parent, "Cinematique");
            var rt = new RenderTexture(1280, 720, 0);
            var img = _ecranVideo.AddComponent<RawImage>();
            img.texture = rt;
            PleinEcran(img.rectTransform);
            _video = _ecranVideo.AddComponent<VideoPlayer>();
            _video.source = VideoSource.Url;
            _video.url = Path.Combine(Application.streamingAssetsPath,
                                      "aubelia-cinematique-ouverture.mp4");
            _video.targetTexture = rt;
            _video.playOnAwake = false;
            // Piste AAC générée du mp4 : jamais entendue (bande-son
            // réelle par-dessus, coupée aussi par BandeSon…).
            _video.SetDirectAudioMute(0, true);
            _video.loopPointReached += _ => TerminerCinematique();
            _video.errorReceived += (_, message) =>
            {
                Debug.LogWarning("[T5] Cinématique illisible (" + message +
                                 ") : repli menu + musique réelle.");
                TerminerCinematique();
            };
            Bouton(_ecranVideo.transform, "Passer la cinématique",
                   new Vector2(0.86f, 0.06f), TerminerCinematique);
            // Crédit musique obligatoire (CC BY 4.0, CREDITS-AUDIO.md).
            var credit = UiFactory.Label(_ecranVideo.transform,
                "Musique : Kevin MacLeod (incompetech.com), CC BY 4.0",
                14, AubeliaPalette.CreamDim,
                new Vector2(0, 0), new Vector2(0.6f, 0),
                new Vector2(18, 12), new Vector2(0, 40),
                TextAnchor.MiddleLeft);
            credit.raycastTarget = false;
        }

        // Marges contenu >= 52 dans les panneaux peints (bordure 40) :
        // l'ancien 24-44 posait textes/boutons sur le cadre
        // (debordements Dave 2026-12-17).
        void ConstruireAccueil(Transform parent)
        {
            _ecranAccueil = EcranImage(parent, "MenuAccueil",
                                       "MenuAccueil/menu-accueil");
            // Panneau peint bas-centre (principe WoW/Albion : une
            // action primaire, le secondaire en rangée atténuée),
            // posé sur les pavés, fontaine et titre dégagés.
            var panneau = UiFactory.FramedPanel(_ecranAccueil.transform,
                "PanneauAccueil", AubeliaPalette.PanelDeep,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(-440, 26), new Vector2(440, 306));
            HabillageMenuAubelia.Panneau(panneau);
            HabillageMenuAubelia.Profondeur(panneau.transform);
            var entrer = BoutonDans(panneau.transform,
                "ENTRER DANS LE JEU", 30,
                new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(-300, -122), new Vector2(300, -34),
                MontrerSelection,
                HabillageMenuAubelia.TeintePrimaire);
            entrer.GetComponentInChildren<Text>().fontStyle =
                FontStyle.Bold;
            BoutonDans(panneau.transform, "Options", 20,
                new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(52, 72), new Vector2(308, 136),
                () => MenuParametresAubelia.Ouvrir());
            BoutonDans(panneau.transform, "Accessibilité", 20,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(-128, 72), new Vector2(128, 136),
                () =>
                {
                    var f = GetComponent<FenetreAccessibiliteT5>()
                            ?? gameObject.AddComponent<
                                FenetreAccessibiliteT5>();
                    f.Brancher();
                    f.Ouvrir();
                });
            BoutonDans(panneau.transform, "Quitter", 20,
                new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-308, 72), new Vector2(-52, 136),
                Application.Quit,
                HabillageMenuAubelia.TeinteAttenuee);
            UiFactory.Label(panneau.transform,
                "Entrée : entrer dans le jeu · Échap : paramètres",
                16, AubeliaPalette.Cream,
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(52, 30), new Vector2(-52, 64),
                TextAnchor.MiddleCenter);
        }

        void ConstruireSelection(Transform parent)
        {
            // Polish Dave 2026-12-17 : le chevalier gravé statique
            // est retiré. Fond village peint (même que l'accueil,
            // voile nuit atténué pour la profondeur), VRAI
            // personnage du joueur en 3D à gauche (modèle sculpté,
            // tenue de classe/évolution, sexe, cheveux), liste
            // peinte à droite (WoW/GW2), barre d'actions en bas.
            _ecranSelection = EcranImage(parent, "SelectionPersonnage",
                                         "MenuAccueil/menu-accueil");
            var voileSel = HabillageMenuAubelia.ImagePeinte(
                _ecranSelection.transform,
                "VoileProfondeurSelection", "fond-menu-esc",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0.72f, 0.66f, 0.62f, 0.34f));
            if (voileSel != null) voileSel.preserveAspect = false;
            _apercu = gameObject
                .AddComponent<ApercuPersonnageSelectionAubelia>();
            _apercu.Construire(_ecranSelection.transform,
                new Vector2(0.028f, 0.145f), new Vector2(0.592f, 0.868f),
                Vector2.zero, Vector2.zero);
            var liste = UiFactory.FramedPanel(_ecranSelection.transform,
                "ListePersonnages", AubeliaPalette.PanelDeep,
                new Vector2(0.612f, 0.145f), new Vector2(0.972f, 0.868f),
                Vector2.zero, Vector2.zero);
            HabillageMenuAubelia.Panneau(liste);
            HabillageMenuAubelia.Profondeur(liste.transform);
            HabillageMenuAubelia.BarreTitre(liste.transform,
                "BarreTitrePersonnages",
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(36, -92), new Vector2(-36, -22));
            UiFactory.CentrerTitreFenetre(UiFactory.Label(liste.transform, "Personnages", 30,
                AubeliaPalette.GoldBright,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(36, -92), new Vector2(-36, -22),
                TextAnchor.MiddleCenter, FontStyle.Bold), 36f, 20);
            // Vrais emplacements 1/2/3 : cartes empilées, résumé
            // réel, choisi en or chaud (fidèle cartes Godot).
            for (int i = 1; i <= 3; i++)
            {
                int emplacement = i;
                float haut = -108f - (i - 1) * 126f;
                var bouton = BoutonDans(liste.transform,
                    "Emplacement " + i, 20,
                    new Vector2(0, 1), new Vector2(1, 1),
                    new Vector2(52, haut - 112f), new Vector2(-52, haut),
                    () => CliquerEmplacement(emplacement));
                var texte = bouton.GetComponentInChildren<Text>();
                texte.alignment = TextAnchor.MiddleLeft;
                texte.rectTransform.offsetMin = new Vector2(128, 8);
                HabillageMenuAubelia.ImagePeinte(bouton.transform,
                    "IconeEmplacement", "icone-personnage",
                    new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                    new Vector2(36, -42), new Vector2(120, 42),
                    new Color(1f, 0.96f, 0.90f, 0.95f));
                texte.rectTransform.offsetMax = new Vector2(-28, -8);
                UiFactory.Contenir(texte, 15);
                _fondsEmplacements[i] = bouton.GetComponent<Image>();
                _textesEmplacements[i] = texte;
            }
            _messageSelection = UiFactory.Contenir(
                UiFactory.Label(liste.transform, "",
                16, AubeliaPalette.Cream,
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(44, 54), new Vector2(-44, 96),
                TextAnchor.MiddleCenter), 12);
            UiFactory.Contenir(UiFactory.Label(liste.transform,
                "Flèches · Entrée · Suppr · Échap : retour",
                15, AubeliaPalette.Cream,
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(40, 16), new Vector2(-40, 48),
                TextAnchor.MiddleCenter), 11);
            // Barre d'actions basse : primaire à droite, danger
            // séparé du primaire (jamais voisin de l'entrée).
            var barre = UiFactory.FramedPanel(_ecranSelection.transform,
                "BarreActionsSelection", AubeliaPalette.PanelDeep,
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(0, 0), new Vector2(0, 132));
            HabillageMenuAubelia.Panneau(barre);
            HabillageMenuAubelia.Profondeur(barre.transform, 8f);
            BoutonDans(barre.transform, "RETOUR", 20,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(52, -34), new Vector2(272, 34),
                MontrerAccueil,
                HabillageMenuAubelia.TeinteAttenuee);
            _btnSupprimer = BoutonDans(barre.transform, "SUPPRIMER", 20,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(292, -34), new Vector2(512, 34),
                Supprimer, HabillageMenuAubelia.TeinteDanger);
            _btnCreer = BoutonDans(barre.transform,
                "CRÉER UN PERSONNAGE", 20,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f),
                new Vector2(-812, -34), new Vector2(-512, 34),
                OuvrirCreation);
            _btnEntrer = BoutonDans(barre.transform,
                "ENTRER DANS LE MONDE", 24,
                new Vector2(1, 0.5f), new Vector2(1, 0.5f),
                new Vector2(-492, -40), new Vector2(-52, 40),
                EntrerMonde, HabillageMenuAubelia.TeintePrimaire);
            _btnEntrer.GetComponentInChildren<Text>().fontStyle =
                FontStyle.Bold;
            ConstruireConfirmationSuppression(_ecranSelection.transform);
        }

        // Confirmation RÉELLE de suppression (fidèle Godot
        // _build_confirm) : modale peinte, personnage nommé,
        // focus Annuler par défaut (Entrée ne supprime jamais
        // par accident), Échap annule, délai d'armement gardé.
        void ConstruireConfirmationSuppression(Transform parent)
        {
            var voile = UiFactory.Voile(parent);
            _confirmationModale = voile.gameObject;
            var panneau = UiFactory.FramedPanel(voile.transform,
                "ConfirmationSuppression", AubeliaPalette.PanelDeep,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-350, -200), new Vector2(350, 200));
            HabillageMenuAubelia.Panneau(panneau,
                HabillageMenuAubelia.TeinteDanger);
            HabillageMenuAubelia.Cadre(panneau.transform,
                                       "CadreConfirmation");
            UiFactory.Label(panneau.transform,
                "Supprimer ce personnage ?", 26,
                AubeliaPalette.Hex("E08A7E"),
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(36, -84), new Vector2(-36, -28),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            _texteConfirmation = UiFactory.Label(panneau.transform, "",
                18, AubeliaPalette.Cream,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(48, -208), new Vector2(-48, -96),
                TextAnchor.MiddleCenter);
            _btnAnnulerSuppr = BoutonDans(panneau.transform, "Annuler",
                20, new Vector2(0, 0), new Vector2(0, 0),
                new Vector2(48, 40), new Vector2(308, 108),
                AnnulerSuppression,
                HabillageMenuAubelia.TeintePrimaire);
            BoutonDans(panneau.transform, "Supprimer définitivement",
                19, new Vector2(1, 0), new Vector2(1, 0),
                new Vector2(-392, 40), new Vector2(-48, 108),
                ConfirmerSuppression,
                HabillageMenuAubelia.TeinteDanger);
            _confirmationModale.SetActive(false);
        }

        void LancerCinematique()
        {
            string chemin = Path.Combine(Application.streamingAssetsPath,
                "aubelia-cinematique-ouverture.mp4");
            if (!File.Exists(chemin))
            {
                // Défaut nommé : vidéo absente -> menu direct, musique
                // ville réelle, aucun écran noir.
                Debug.LogWarning("[T5] Vidéo d'ouverture absente : " +
                                 chemin + " (repli menu).");
                _ecranVideo.SetActive(false);
                _ecranAccueil.SetActive(true);
                _cinematiqueFinie = true;
                AubeliaAudio.SetMusic(MusicState.Ville, 2.5f);
                return;
            }
            // Fondu d'entrée doux depuis le menu (jamais noir dur).
            var cg = Groupe(_ecranVideo);
            cg.alpha = 0f;
            _video.Play();
            StartCoroutine(FonduAlpha(cg, 0f, 1f, Fondu));
        }

        void Update()
        {
            // Expiration de l'armement suppression : la modale se
            // referme, rien n'est supprimé.
            if (_confirmation.ExpirerSiDelaiDepasse(Time.unscaledTime)
                && SelectionVisible)
            {
                if (_confirmationModale != null)
                    _confirmationModale.SetActive(false);
                RafraichirSelection("Suppression annulée (délai " +
                    "dépassé) : aucun personnage supprimé.");
            }
            if (_cinematiqueFinie && !_enTransition)
                ClavierMenus();
            if (_cinematiqueFinie || _enTransition) return;
            if (UiFactory.KeyPressed(Key.Escape)
                || UiFactory.KeyPressed(Key.Space)
                || AccessibiliteT5.Appuyee("interagir"))
                TerminerCinematique();
        }

        // Clavier des menus (fidèle Godot character_select.gd) :
        // accueil Entrée ; sélection flèches/Entrée/Suppr/Échap.
        // Jamais pendant une fenêtre système/paramètres/création
        // ou une saisie de nom.
        void ClavierMenus()
        {
            if (UiFactory.SaisieTexteEnCours() ||
                UiFactory.FenetreSystemeOuverte()) return;
            var parametres =
                FindAnyObjectByType<MenuParametresAubelia>();
            if (parametres != null && parametres.EstOuvert) return;
            if (_confirmationModale != null &&
                _confirmationModale.activeSelf)
            {
                if (UiFactory.KeyPressed(Key.Escape))
                {
                    UiFactory.ConsommerEscape();
                    AnnulerSuppression();
                }
                return; // Entrée = bouton focus (Annuler)
            }
            if (_ecranAccueil != null && _ecranAccueil.activeSelf)
            {
                if (UiFactory.KeyPressed(Key.Enter) ||
                    UiFactory.KeyPressed(Key.NumpadEnter))
                    MontrerSelection();
                return;
            }
            if (!SelectionVisible) return;
            if (UiFactory.KeyPressed(Key.Escape))
            {
                UiFactory.ConsommerEscape();
                MontrerAccueil();
            }
            else if (UiFactory.KeyPressed(Key.UpArrow) ||
                     UiFactory.KeyPressed(Key.LeftArrow))
                ChoisirEmplacement(EmplacementChoisi <= 1
                    ? 3 : EmplacementChoisi - 1);
            else if (UiFactory.KeyPressed(Key.DownArrow) ||
                     UiFactory.KeyPressed(Key.RightArrow))
                ChoisirEmplacement(EmplacementChoisi >= 3
                    ? 1 : EmplacementChoisi + 1);
            else if (UiFactory.KeyPressed(Key.Delete))
                Supprimer();
            else if (UiFactory.KeyPressed(Key.Enter) ||
                     UiFactory.KeyPressed(Key.NumpadEnter))
                ActionPrincipale();
        }

        // Entrée / double-clic (Godot _primary_action) : jouer si
        // prêt, créer si libre, message si illisible.
        void ActionPrincipale()
        {
            if (Occupe(EmplacementChoisi)) EntrerMonde();
            else OuvrirCreation();
        }

        void CliquerEmplacement(int emplacement)
        {
            bool doubleClic = emplacement == _dernierClicEmplacement
                && Time.unscaledTime - _dernierClicA < 0.45f;
            _dernierClicEmplacement = emplacement;
            _dernierClicA = Time.unscaledTime;
            ChoisirEmplacement(emplacement);
            if (doubleClic) ActionPrincipale();
        }

        void OuvrirCreation()
        {
            DesarmerSuppression();
            _creation.CreerPersonnage = CreerDepuisSelection;
            _creation.Brancher(EmplacementChoisi);
            _creation.Ouvrir();
        }

        void TerminerCinematique()
        {
            if (_cinematiqueFinie || _enTransition) return;
            _cinematiqueFinie = true;
            AubeliaAudio.Ui("ui_confirmation");
            StartCoroutine(FonduVers(_ecranVideo, _ecranAccueil, () =>
            {
                if (_video.isPlaying) _video.Stop();
            }));
        }

        void MontrerAccueil()
        {
            if (_enTransition) return;
            DesarmerSuppression();
            if (_apercu != null) _apercu.Masquer();
            AubeliaAudio.Ui("ui_retour");
            StartCoroutine(FonduVers(_ecranSelection, _ecranAccueil, null));
        }

        void MontrerSelection()
        {
            if (_enTransition) return;
            DesarmerSuppression();
            AubeliaAudio.Ui("ui_clic");
            RafraichirSelection();
            StartCoroutine(FonduVers(_ecranAccueil, _ecranSelection, null));
        }

        void ChoisirEmplacement(int emplacement)
        {
            if (!EmplacementsAubelia.Valide(emplacement)) return;
            DesarmerSuppression();
            EmplacementChoisi = emplacement;
            PlayerPrefs.SetInt(EmplacementsAubelia.ClePlayerPrefs,
                               emplacement);
            PlayerPrefs.Save();
            AubeliaAudio.Ui("ui_clic");
            RafraichirSelection();
        }

        void DesarmerSuppression()
        {
            _confirmation.Desarmer();
            if (_confirmationModale != null)
                _confirmationModale.SetActive(false);
        }

        void AnnulerSuppression()
        {
            DesarmerSuppression();
            AubeliaAudio.Ui("ui_retour");
            RafraichirSelection("Suppression annulée : " +
                                "aucun personnage supprimé.");
        }

        /// <param name="messagePrioritaire">Résultat d'action à ne pas
        /// écraser par le résumé (défaut D-01).</param>
        void RafraichirSelection(string messagePrioritaire = null)
        {
            for (int i = 1; i <= 3; i++)
            {
                if (_textesEmplacements[i] == null) continue;
                string resume = ResumeEmplacement != null
                    ? ResumeEmplacement(i) : "non branché";
                bool libre = resume == "Emplacement vide";
                bool choisi = i == EmplacementChoisi;
                _textesEmplacements[i].text =
                    (choisi ? "●  " : "○  ") + "Emplacement " + i +
                    (libre
                        ? "\n+  Emplacement libre — créer un personnage"
                        : "\n" + ResumePropre(i, resume));
                _fondsEmplacements[i].color = choisi
                    ? HabillageMenuAubelia.TeinteChoisie
                    : libre ? HabillageMenuAubelia.TeinteAttenuee
                            : HabillageMenuAubelia.TeinteNormale;
                _textesEmplacements[i].color = choisi
                    ? AubeliaPalette.GoldBright : AubeliaPalette.Cream;
            }
            // États Godot _refresh_buttons : jouer/créer/supprimer
            // activés selon la case, jamais d'action silencieuse.
            bool occupe = Occupe(EmplacementChoisi);
            bool pret = EmplacementPretAEntrer != null
                ? EmplacementPretAEntrer(EmplacementChoisi) : occupe;
            if (_btnEntrer != null) _btnEntrer.interactable = pret;
            if (_btnCreer != null) _btnCreer.interactable = !occupe;
            if (_btnSupprimer != null)
                _btnSupprimer.interactable = occupe;
            _messageSelection.text = messagePrioritaire
                ?? (ResumeEmplacement != null
                    ? pret
                        ? "Prêt : " +
                          ResumePropre(EmplacementChoisi,
                              ResumeEmplacement(EmplacementChoisi)) +
                          " — Entrée : entrer."
                        : occupe
                            ? "Emplacement " + EmplacementChoisi +
                              " illisible : entrée refusée, fichier " +
                              "intact. Choisis-en un autre ou supprime."
                            : "Emplacement libre : crée ton " +
                              "personnage, naissance place de la ville."
                    : "");
            MajApercu();
        }

        // Résumé en libellés propres (jamais d'IDs bruts
        // sans_classe/elem_hiver/foret dans les cartes).
        string ResumePropre(int emplacement, string repli)
        {
            var d = PersonnageEmplacement != null
                ? PersonnageEmplacement(emplacement) : null;
            if (d == null) return repli;
            string classeId = string.IsNullOrEmpty(d.evolutionId)
                ? d.classeId : d.evolutionId;
            string classe = NomClasse != null
                ? NomClasse(classeId) : classeId;
            return d.nom + " — niveau " + d.niveau + " — " + classe
                   + " — " + CarteAubeliaCommune.NomZonePropre(d.zoneId);
        }

        // Le personnage affiché suit l'emplacement choisi :
        // modèle/tenue/sexe/classe réels, vide = aucun factice.
        void MajApercu()
        {
            if (_apercu == null) return;
            var d = PersonnageEmplacement != null
                ? PersonnageEmplacement(EmplacementChoisi) : null;
            if (d != null)
            {
                string classeId = string.IsNullOrEmpty(d.evolutionId)
                    ? d.classeId : d.evolutionId;
                string classe = NomClasse != null
                    ? NomClasse(classeId) : classeId;
                _apercu.Afficher(d.nom,
                    classe + " · niveau " + d.niveau + " · "
                    + CarteAubeliaCommune.NomZonePropre(d.zoneId),
                    d.apparence, d.classeId, d.evolutionId, d.cheveux);
            }
            else if (Occupe(EmplacementChoisi))
                _apercu.AfficherVide("Sauvegarde illisible",
                    "Fichier intact — choisis un autre emplacement");
            else
                _apercu.AfficherVide("Emplacement libre",
                    "Crée ton personnage pour le voir ici");
        }

        bool Occupe(int emplacement) =>
            EmplacementOccupe != null
                ? EmplacementOccupe(emplacement)
                : ResumeEmplacement != null
                  && ResumeEmplacement(emplacement) != "Emplacement vide";

        string CreerDepuisSelection(int emplacement, string nom,
                                    string apparence, string cheveux)
        {
            if (CreerPersonnage == null)
                return "Création non branchée : aucun personnage créé.";
            bool occupeAvant = Occupe(emplacement);
            string resultat = CreerPersonnage(emplacement, nom,
                                              apparence, cheveux);
            if (!occupeAvant && Occupe(emplacement))
            {
                // Succès prouvé par le fichier : fermer la création,
                // sélectionner le nouvel emplacement, rafraîchir.
                EmplacementChoisi = emplacement;
                PlayerPrefs.SetInt(EmplacementsAubelia.ClePlayerPrefs,
                                   emplacement);
                PlayerPrefs.Save();
                if (_creation != null) _creation.Fermer();
                RafraichirSelection(resultat);
            }
            return resultat;
        }

        void EntrerMonde()
        {
            DesarmerSuppression();
            // Garde d'entrée (P0) : jamais le monde sur un emplacement
            // vide/illisible (c'était la porte du « Voyageur »).
            bool pret = EmplacementPretAEntrer != null
                ? EmplacementPretAEntrer(EmplacementChoisi)
                : Occupe(EmplacementChoisi);
            if (!pret)
            {
                string resume = ResumeEmplacement != null
                    ? ResumeEmplacement(EmplacementChoisi) : "";
                RafraichirSelection(
                    resume.StartsWith("Sauvegarde illisible")
                        ? "Emplacement " + EmplacementChoisi
                          + " illisible : entrée refusée, fichier intact. "
                          + "Choisis un autre emplacement ou supprime "
                          + "(confirmation en deux temps)."
                        : "Emplacement vide : crée d'abord un personnage "
                          + "(CRÉER UN PERSONNAGE).");
                return;
            }
            PlayerPrefs.SetInt(EmplacementsAubelia.ClePlayerPrefs,
                               EmplacementChoisi);
            PlayerPrefs.Save();
            AubeliaAudio.Ui("ui_confirmation");
            SceneManager.LoadScene(sceneMonde);
        }

        void Supprimer()
        {
            // Temps 1 : armer + modale nommant le personnage.
            // Rien n'est effacé ici (fidèle Godot ask_delete).
            if (SupprimerEmplacement == null)
            {
                RafraichirSelection("Suppression non branchée : " +
                                    "aucun personnage supprimé.");
                return;
            }
            if (!Occupe(EmplacementChoisi))
            {
                RafraichirSelection("Emplacement " + EmplacementChoisi +
                    " déjà vide : rien à supprimer.");
                return;
            }
            _confirmation.Armer(EmplacementChoisi, Time.unscaledTime);
            string resume = ResumeEmplacement != null
                ? ResumeEmplacement(EmplacementChoisi)
                : "emplacement " + EmplacementChoisi;
            _texteConfirmation.text =
                "« " + resume + " » et toute sa progression seront " +
                "effacés pour toujours. Les autres emplacements ne " +
                "sont pas touchés.\n\nConfirme dans les " +
                (int)ConfirmationSuppressionPersonnage.DelaiSecondes +
                " secondes, ou annule.";
            _confirmationModale.SetActive(true);
            _confirmationModale.transform.SetAsLastSibling();
            // Focus Annuler : Entrée ne supprime jamais par accident.
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null && _btnAnnulerSuppr != null)
                es.SetSelectedGameObject(_btnAnnulerSuppr.gameObject);
        }

        void ConfirmerSuppression()
        {
            // Temps 2 : seulement si armée pour cet emplacement et
            // dans le délai (ConfirmationSuppressionPersonnage).
            if (!_confirmation.Confirmer(EmplacementChoisi,
                                         Time.unscaledTime))
            {
                DesarmerSuppression();
                RafraichirSelection("Suppression annulée : " +
                                    "aucun personnage supprimé.");
                return;
            }
            _confirmationModale.SetActive(false);
            string resultat = SupprimerEmplacement(EmplacementChoisi);
            RafraichirSelection(resultat);
        }

        // Fondu enchaîné doux : sortant s'efface pendant que l'entrant
        // apparaît par-dessus, aucun flash, aucun noir dur.
        IEnumerator FonduVers(GameObject sortant, GameObject entrant,
                              Action apres)
        {
            _enTransition = true;
            var cgSortant = Groupe(sortant);
            var cgEntrant = Groupe(entrant);
            entrant.SetActive(true);
            entrant.transform.SetAsLastSibling();
            cgEntrant.alpha = 0f;
            cgEntrant.interactable = false;
            cgEntrant.blocksRaycasts = false;
            cgSortant.interactable = false;
            cgSortant.blocksRaycasts = false;
            float duree = Fondu;
            for (float t = 0f; t < duree; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / duree);
                cgEntrant.alpha = k;
                cgSortant.alpha = 1f - k;
                yield return null;
            }
            cgEntrant.alpha = 1f;
            cgEntrant.interactable = true;
            cgEntrant.blocksRaycasts = true;
            cgSortant.alpha = 1f;
            cgSortant.interactable = true;
            cgSortant.blocksRaycasts = true;
            sortant.SetActive(false);
            apres?.Invoke();
            _enTransition = false;
        }

        IEnumerator FonduAlpha(CanvasGroup cg, float de, float vers,
                               float duree)
        {
            for (float t = 0f; t < duree; t += Time.unscaledDeltaTime)
            {
                cg.alpha = Mathf.Lerp(de, vers,
                    Mathf.SmoothStep(0f, 1f, t / duree));
                yield return null;
            }
            cg.alpha = vers;
        }

        CanvasGroup Groupe(GameObject go)
        {
            var cg = go.GetComponent<CanvasGroup>();
            return cg != null ? cg : go.AddComponent<CanvasGroup>();
        }

        GameObject Ecran(Transform parent, string nom)
        {
            var go = new GameObject(nom, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            PleinEcran(go.GetComponent<RectTransform>());
            return go;
        }

        GameObject EcranImage(Transform parent, string nom, string ressource)
        {
            var go = Ecran(parent, nom);
            var img = go.AddComponent<Image>();
            var tex = Resources.Load<Texture2D>(ressource);
            if (tex != null)
                img.sprite = Sprite.Create(tex,
                    new Rect(0, 0, tex.width, tex.height),
                    Vector2.one * 0.5f);
            else
                Debug.LogWarning("[T5] Image d'écran absente : " + ressource);
            img.preserveAspect = false;
            return go;
        }

        Button Bouton(Transform parent, string texte, Vector2 ancre,
                    UnityEngine.Events.UnityAction action, bool grand = false,
                    Vector2? taille = null, int tailleTexte = 0)
        {
            var go = new GameObject(texte, typeof(RectTransform),
                                    typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = ancre;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = taille
                ?? (grand ? new Vector2(460, 84) : new Vector2(300, 64));
            HabillageMenuAubelia.Bouton(go.GetComponent<Image>(),
                grand ? HabillageMenuAubelia.TeintePrimaire
                      : HabillageMenuAubelia.TeinteNormale);
            var label = new GameObject("Texte", typeof(RectTransform),
                                       typeof(Text));
            label.transform.SetParent(go.transform, false);
            PleinEcran(label.GetComponent<RectTransform>());
            var t = label.GetComponent<Text>();
            t.text = texte;
            t.alignment = TextAnchor.MiddleCenter;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = tailleTexte > 0 ? tailleTexte : (grand ? 30 : 24);
            t.color = AubeliaPalette.Cream;
            var bouton = go.GetComponent<Button>();
            bouton.targetGraphic = go.GetComponent<Image>();
            UiFactory.EtatsBouton(bouton);
            bouton.onClick.AddListener(action);
            return bouton;
        }

        // Bouton de menu ancré par offsets dans un panneau peint.
        Button BoutonDans(Transform parent, string texte, int taille,
                          Vector2 aMin, Vector2 aMax,
                          Vector2 oMin, Vector2 oMax,
                          UnityEngine.Events.UnityAction action,
                          Color? teinte = null)
        {
            var bouton = UiFactory.Button(parent, texte, taille,
                                          aMin, aMax, oMin, oMax);
            HabillageMenuAubelia.Bouton(bouton.GetComponent<Image>(),
                                        teinte);
            bouton.onClick.AddListener(action);
            return bouton;
        }

        void PleinEcran(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
