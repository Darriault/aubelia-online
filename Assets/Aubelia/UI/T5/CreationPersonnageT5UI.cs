// Écran de création T5 — simpliste, noir/or Aubelia éclairci,
// contraste doux (sélection validée par Dave). Méthode Dave : modèle
// fixe héros/héroïne, CHEVEUX SEULEMENT (coiffures réelles du
// catalogue CreationPersonnageT5, aucun design par code, tête/visage/
// corps jamais touchés). L'aperçu 3D du modèle fixe est un hook lot
// Personnage (CreationPersonnageT5.ApercuDemande) : cet écran ne
// dessine aucun personnage. Création branchée par délégué sur
// CoordinateurT1.NouveauPersonnage (emplacement, nom, apparence,
// cheveux) ; sans délégué, message explicite, rien de silencieux.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Aubelia.UI.T5
{
    public class CreationPersonnageT5UI : MonoBehaviour
    {
        /// <summary>(emplacement, nom, apparence, cheveuxId) -> message.
        /// Branchement : CoordinateurT1.NouveauPersonnage.</summary>
        public Func<int, string, string, string, string> CreerPersonnage;
        public Action RetourDemande;
        public int Emplacement = 1;

        GameObject _root;
        InputField _nom;
        Text _message, _coiffureTexte, _apparenceTexte;
        Text _emplacementTexte, _compteurNom;
        Button _btnHeros, _btnHeroine;
        ApercuPersonnageSelectionAubelia _apercu;
        string _apparence = CreationPersonnageT5.ApparenceHeros;
        int _indexCoiffure;

        public bool EstOuvert => _root != null && _root.activeSelf;
        List<CoiffureT5> Coiffures =>
            CreationPersonnageT5.CoiffuresPour(_apparence);
        CoiffureT5 CoiffureCourante =>
            Coiffures[Mathf.Clamp(_indexCoiffure, 0, Coiffures.Count - 1)];

        public void Brancher(int emplacement = 1)
        {
            Emplacement = Mathf.Clamp(emplacement, 1, 3);
            if (_root == null) Construire();
            Rafraichir();
        }
        public void Ouvrir()
        {
            if (_root == null) Construire();
            _root.SetActive(true);
            // Canvas construit apres le reglage d'echelle : le
            // scaler repartait a 1920x1080 et l'apercu sortait a
            // droite le temps d'une frame (QA 1,30). Echelle +
            // containment appliques avant le premier rendu.
            AccessibiliteT5.AppliquerEchelleInterface();
            Canvas.ForceUpdateCanvases();
            foreach (var garde in _root
                         .GetComponentsInChildren<FenetreContenue>(true))
                garde.AjusterMaintenant();
            Rafraichir();
        }
        public void Fermer()
        {
            if (_apercu != null) _apercu.Masquer();
            if (_root != null) _root.SetActive(false);
        }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaCreationT5Canvas",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 55;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var pal = AccessibiliteT5.Palette;
            // Voile renforce + panneau/cadre peints Godot (lot B) :
            // l'ancien voile 0,42 laissait les textes de la
            // selection lisibles hors cadre derriere la creation
            // (capture Dave 2026-12-17 : « ...asse, niveau 1. »).
            UiFactory.Panel(canvasGo.transform, "VoileCreation",
                new Color(0.14f, 0.11f, 0.09f, 0.80f),
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var win = UiFactory.FramedPanel(canvasGo.transform,
                "CreationPersonnageT5", pal.FondProfond,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-460, -380), new Vector2(460, 380), pal.Or);
            UiFactory.ContenirFenetre(win.gameObject, 920f, 760f);
            var gardeWin = win.gameObject
                .GetComponent<FenetreContenue>();
            gardeWin.BordGaucheGroupe = -460f;
            gardeWin.BordDroitGroupe = 904f;
            gardeWin.AjusterMaintenant();
            HabillageMenuAubelia.Panneau(win);
            _root = canvasGo;
            HabillageMenuAubelia.BarreTitre(win.transform,
                "BarreTitreCreation", new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(150, -72), new Vector2(-150, -16));
            _emplacementTexte = UiFactory.Label(win.transform, "", 15,
                AubeliaPalette.CreamDim, new Vector2(1, 1),
                new Vector2(1, 1), new Vector2(-220, -52),
                new Vector2(-52, -22), TextAnchor.MiddleRight);
            UiFactory.CentrerTitreFenetre(UiFactory.Label(
                win.transform, "Créer un personnage",
                30, AubeliaPalette.GoldBright, new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(220, -68), new Vector2(-220, -20),
                TextAnchor.MiddleCenter, FontStyle.Bold), 220f, 18);
            UiFactory.Label(win.transform,
                "Modèle fixe Aubelia — seuls les cheveux changent.",
                16, AubeliaPalette.CreamDim, new Vector2(0, 1),
                new Vector2(1, 1), new Vector2(24, -100), new Vector2(-24, -68),
                TextAnchor.MiddleCenter);

            // Nom.
            UiFactory.Label(win.transform, "Nom", 17, AubeliaPalette.Cream,
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(60, -156), new Vector2(180, -124),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            var champFond = UiFactory.FramedPanel(win.transform, "ChampNom",
                AubeliaPalette.Slot, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(190, -162), new Vector2(-60, -118));
            _nom = champFond.gameObject.AddComponent<InputField>();
            var texteNom = UiFactory.Label(champFond.transform, "", 20,
                AubeliaPalette.Cream, Vector2.zero, Vector2.one,
                new Vector2(12, 2), new Vector2(-12, -2),
                TextAnchor.MiddleLeft);
            var placeholder = UiFactory.Label(champFond.transform,
                "Nom du héros…", 20, AubeliaPalette.CreamDim,
                Vector2.zero, Vector2.one,
                new Vector2(12, 2), new Vector2(-12, -2),
                TextAnchor.MiddleLeft);
            _nom.textComponent = texteNom;
            _nom.placeholder = placeholder;
            _nom.characterLimit = 16;
            _compteurNom = UiFactory.Label(win.transform, "0/16", 13,
                AubeliaPalette.CreamDim, new Vector2(1, 1),
                new Vector2(1, 1), new Vector2(-120, -190),
                new Vector2(-60, -166), TextAnchor.MiddleRight);
            _nom.onValueChanged.AddListener(v =>
            {
                _compteurNom.text = v.Length + "/16";
                MajApercuCreation();
            });
            _nom.onSubmit.AddListener(_ => Creer());

            // Apparence (modèle fixe héros / héroïne).
            UiFactory.Label(win.transform, "Modèle", 17, AubeliaPalette.Cream,
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(60, -226), new Vector2(180, -194),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            _btnHeros = UiFactory.Button(win.transform, "Héros", 17,
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(190, -232), new Vector2(420, -188));
            _btnHeros.onClick.AddListener(() =>
            {
                _apparence = CreationPersonnageT5.ApparenceHeros;
                _indexCoiffure = 0; Rafraichir();
            });
            _btnHeroine = UiFactory.Button(win.transform, "Héroïne", 17,
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(440, -232), new Vector2(670, -188));
            _btnHeroine.onClick.AddListener(() =>
            {
                _apparence = CreationPersonnageT5.ApparenceHeroine;
                _indexCoiffure = 0; Rafraichir();
            });
            _apparenceTexte = UiFactory.Label(win.transform, "", 15,
                AubeliaPalette.CreamDim, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(190, -262), new Vector2(-60, -236),
                TextAnchor.MiddleLeft);

            // Coiffure (cheveux seulement).
            UiFactory.Label(win.transform, "Cheveux", 17, AubeliaPalette.Cream,
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(60, -322), new Vector2(180, -290),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            var precedent = UiFactory.Button(win.transform, "◀", 20,
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(190, -328), new Vector2(260, -284));
            precedent.onClick.AddListener(() =>
            {
                _indexCoiffure = (_indexCoiffure + Coiffures.Count - 1)
                                 % Coiffures.Count;
                Rafraichir();
            });
            _coiffureTexte = UiFactory.Label(win.transform, "", 18,
                AubeliaPalette.Cream, new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(272, -328), new Vector2(-140, -284),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            var suivant = UiFactory.Button(win.transform, "▶", 20,
                new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-130, -328), new Vector2(-60, -284));
            suivant.onClick.AddListener(() =>
            {
                _indexCoiffure = (_indexCoiffure + 1) % Coiffures.Count;
                Rafraichir();
            });

            _message = UiFactory.Label(win.transform, "", 16,
                AubeliaPalette.Cream, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(60, 118), new Vector2(-60, 170),
                TextAnchor.MiddleCenter);

            var creer = UiFactory.Button(win.transform, "CRÉER", 20,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(-320, 36), new Vector2(-20, 96),
                AubeliaPalette.PanelLight);
            creer.onClick.AddListener(Creer);
            var retour = UiFactory.Button(win.transform, "RETOUR", 20,
                new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(20, 36), new Vector2(320, 96));
            retour.onClick.AddListener(() =>
            {
                Fermer();
                RetourDemande?.Invoke();
            });
            HabillageMenuAubelia.BoutonsSous(win.transform);
            HabillageMenuAubelia.Onglet(
                _btnHeros.GetComponent<Image>());
            HabillageMenuAubelia.Onglet(
                _btnHeroine.GetComponent<Image>());
            HabillageMenuAubelia.Bouton(creer.GetComponent<Image>(),
                HabillageMenuAubelia.TeintePrimaire);
            creer.GetComponentInChildren<Text>().fontStyle =
                FontStyle.Bold;
            HabillageMenuAubelia.Cadre(win.transform, "CadreCreation");
            // Aperçu 3D réel du modèle choisi (Dave 2026-12-17) :
            // héros/héroïne + coiffure se voient avant de créer,
            // même rig que la sélection, aucun personnage dessiné.
            var panneauApercu = UiFactory.FramedPanel(canvasGo.transform,
                "ApercuCreation", pal.FondProfond,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(484, -380), new Vector2(904, 380), pal.Or);
            UiFactory.ContenirFenetre(panneauApercu.gameObject,
                420f, 760f);
            var gardeApercu = panneauApercu.gameObject
                .GetComponent<FenetreContenue>();
            gardeApercu.CentreX = 694f;
            gardeApercu.BordGaucheGroupe = -460f;
            gardeApercu.BordDroitGroupe = 904f;
            gardeApercu.AjusterMaintenant();
            HabillageMenuAubelia.Panneau(panneauApercu);
            _apercu = gameObject
                .AddComponent<ApercuPersonnageSelectionAubelia>();
            _apercu.Construire(panneauApercu.transform,
                Vector2.zero, Vector2.one,
                new Vector2(16, 16), new Vector2(-16, -16), 188f);
            _root.SetActive(false);
        }

        void MajApercuCreation()
        {
            if (_apercu == null || !EstOuvert) return;
            string nom = _nom != null && _nom.text.Trim().Length > 0
                ? _nom.text.Trim() : "Nouveau personnage";
            _apercu.Afficher(nom,
                (_apparence == CreationPersonnageT5.ApparenceHeroine
                    ? "Héroïne" : "Héros")
                + " · " + CoiffureCourante.Libelle + " · niveau 1",
                _apparence, "sans_classe", "", CoiffureCourante.Id);
        }

        void Creer()
        {
            string erreur = CreationPersonnageT5.ValiderNom(_nom.text);
            if (erreur.Length > 0) { _message.text = erreur; return; }
            var coiffure = CreationPersonnageT5.Choisir(
                _apparence, CoiffureCourante.Id);
            if (CreerPersonnage == null)
            {
                _message.text = "Création non branchée (coordinateur " +
                                "absent) : aucun personnage créé.";
                return;
            }
            _message.text = CreerPersonnage(Emplacement, _nom.text.Trim(),
                                            _apparence, coiffure.Id);
        }

        void Update()
        {
            // Échap = retour (sauf saisie : Échap défocus d'abord,
            // UiFactory.EscapeFerme le gère), jamais de création.
            if (EstOuvert && UiFactory.EscapeFerme())
            {
                Fermer();
                RetourDemande?.Invoke();
            }
        }

        public void Rafraichir()
        {
            if (_root == null) return;
            if (_emplacementTexte != null)
                _emplacementTexte.text = "Emplacement " + Emplacement;
            // Modèle choisi visible (avant : aucun retour d'état).
            bool heros = _apparence
                == CreationPersonnageT5.ApparenceHeros;
            if (_btnHeros != null)
            {
                _btnHeros.GetComponent<Image>().color = heros
                    ? HabillageMenuAubelia.TeinteChoisie
                    : HabillageMenuAubelia.TeinteAttenuee;
                _btnHeros.GetComponentInChildren<Text>().text =
                    (heros ? "●  " : "○  ") + "Héros";
            }
            if (_btnHeroine != null)
            {
                _btnHeroine.GetComponent<Image>().color = heros
                    ? HabillageMenuAubelia.TeinteAttenuee
                    : HabillageMenuAubelia.TeinteChoisie;
                _btnHeroine.GetComponentInChildren<Text>().text =
                    (heros ? "○  " : "●  ") + "Héroïne";
            }
            _apparenceTexte.text = _apparence
                == CreationPersonnageT5.ApparenceHeros
                ? "Modèle héros fixe (ancre aubergiste), visage intouché."
                : "Modèle héroïne fixe, visage intouché.";
            _coiffureTexte.text =
                $"{CoiffureCourante.Libelle}  " +
                $"({_indexCoiffure + 1}/{Coiffures.Count})";
            // Aperçu hook : modèle fixe + cette coiffure seulement.
            CreationPersonnageT5.Choisir(_apparence, CoiffureCourante.Id,
                                         apercuSeulement: true);
            MajApercuCreation();
        }
    }
}
