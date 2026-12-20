// Aubelia Online — T5 Intégration, fenêtre Éveil + panneau de
// contrats combat (touche U, non rebindable : la liste rebindable
// appartient au lot quêtes/accessibilité — couture nommée).
// Affiche les 2 voies d'éveil de la classe d'évolution (proposition
// Dave, chiffres lisibles), l'ultime éveillé (placement Dave
// inchangé, art existant en repli nommé), et les offres du jour du
// panneau de contrats combat (chasse/collecte/boss, paliers
// 1 Éprouvé / 2 supérieur / 3 Éveil). Le journal endgame (L) garde
// les 18 contrats Standard/Éprouvé du lot quêtes : les deux
// systèmes sont complémentaires, jamais confondus à l'écran.
// Contraste doux obsidienne/or (palette accessibilité), aucun
// design par code. Unity absent de la VM : aucun Play prétendu.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Aubelia.PortComplet.Gameplay.T5Combat;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.UI;

namespace Aubelia.PortComplet.IntegrationT5
{
    public sealed class FenetreEveilContratsT5 : MonoBehaviour
    {
        GameObject _root;
        RectTransform _contenu;
        Text _titre, _message;
        int _palierChoisi = 1;
        readonly List<GameObject> _lignes = new List<GameObject>();

        public bool EstOuverte => _root != null && _root.activeSelf;
        PontEvenementsT5 Pont => PontEvenementsT5.Instance;

        void Start() => Construire();

        void Update()
        {
            if (_root == null) return;
            if (AccessibiliteT5.Appuyee("eveil")) Basculer();
            if (EstOuverte && UiFactory.EscapeFerme()) Fermer();
        }

        public void Ouvrir()
        {
            if (_root == null) Construire();
            _root.SetActive(true);
            Rafraichir();
        }

        public void Fermer()
        {
            if (_root != null) _root.SetActive(false);
        }

        // Remplacee/desactivee par une autre tranche : jamais
        // affichee figee (audit interface 2026-12-16).
        void OnDisable() { if (_root != null) _root.SetActive(false); }

        public void Basculer()
        {
            if (EstOuverte) Fermer(); else Ouvrir();
        }

        void Construire()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaEveilT5Canvas",
                typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 45;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var pal = AccessibiliteT5.Palette;
            UiFactory.Voile(canvasGo.transform);
            var win = UiFactory.FramedPanel(canvasGo.transform,
                "FenetreEveilT5", pal.Fond,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-620, -480), new Vector2(620, 480), pal.Or);
            UiFactory.ContenirFenetre(win.gameObject, 1240f, 960f);
            UiFactory.BarreTitreFenetre(win.transform);
            _titre = UiFactory.Label(win.transform,
                "Éveil — niveau 50", 27, pal.Or,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(56, -62), new Vector2(-70, -18),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            UiFactory.CentrerTitreFenetre(_titre, 80f, 16);
            var fermer = UiFactory.Button(win.transform, "X", 18,
                new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(-92, -60), new Vector2(-56, -24));
            fermer.onClick.AddListener(Fermer);
            _message = UiFactory.Label(win.transform, "", 16, pal.Texte,
                new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(24, 12), new Vector2(-24, 52),
                TextAnchor.MiddleLeft);
            _contenu = UiFactory.Rect(win.transform, "Contenu",
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(24, 60), new Vector2(-24, -68));
            _root = canvasGo;
            _root.SetActive(false);
            if (Pont != null)
            {
                Pont.Message += m =>
                { if (EstOuverte) _message.text = m; };
                Pont.EtatChange += () =>
                { if (EstOuverte) Rafraichir(); };
            }
        }

        void Ligne(string texte, int taille, Color couleur, float y,
                   float hauteur = 30f, FontStyle style = FontStyle.Normal)
        {
            var t = UiFactory.Label(_contenu, texte, taille, couleur,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, y - hauteur), new Vector2(0, y),
                TextAnchor.UpperLeft, style);
            _lignes.Add(t.gameObject);
        }

        void BoutonLigne(string texte, float y, float xMin, float xMax,
                         UnityEngine.Events.UnityAction action)
        {
            var b = UiFactory.Button(_contenu, texte, 16,
                new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(xMin, y - 40), new Vector2(xMax, y));
            b.onClick.AddListener(action);
            _lignes.Add(b.gameObject);
        }

        void Rafraichir()
        {
            foreach (var go in _lignes) Destroy(go);
            _lignes.Clear();
            var pal = AccessibiliteT5.Palette;
            var pont = Pont;
            if (pont == null || !pont.Initialise)
            {
                Ligne("Éveil en cours de branchement…", 18, pal.Texte, 0);
                return;
            }
            pont.AlignerDrapeauxEveil();
            var j = pont.Coord1.Joueur;
            var eveil = pont.Eveil;
            float y = 0f;

            // ---- État de l'éveil (quête + combat alignés) ----
            int etapes = pont.Coord5 != null
                ? pont.Coord5.Chaine.EveilsTermines : 0;
            Ligne("Tournée des éléments : " + etapes + "/7"
                  + (j.ADeblocage("eveil_complet")
                      ? " — éveil complet, voie ouverte."
                      : j.ADeblocage("eveil")
                          ? " — poursuis la tournée (journal L)."
                          : " — vaincs le Gardien du Cœur d'abord."),
                  18, pal.Texte, y); y -= 36;

            var voies = eveil.VoiesOffertes();
            if (voies.Length == 0)
            {
                Ligne("Aucune voie pour ta classe d'évolution actuelle "
                      + "(évolution niveau 10 requise).", 16,
                      pal.TexteSecondaire, y); y -= 32;
            }
            foreach (var voie in voies)
            {
                bool choisie = eveil.VoieId == voie.Id;
                Ligne((choisie ? "★ " : "") + voie.Nom + " — "
                      + voie.Accroche, 19,
                      choisie ? pal.Or : pal.Texte, y, 30,
                      FontStyle.Bold); y -= 32;
                Ligne(voie.PassifNom + " : " + voie.PassifDescription
                      + "  Ultime éveillé : " + voie.MutationUltime,
                      15, pal.TexteSecondaire, y, 44); y -= 48;
                if (!choisie)
                {
                    string id = voie.Id;
                    bool premier = !eveil.EveilChoisi;
                    BoutonLigne(premier
                            ? "Choisir cette voie (gratuit)"
                            : "Changer à la forge ("
                              + CatalogueEveilT5.CoutChangementForgeOr
                              + " or)", y, 0, 420, () =>
                        {
                            // Changement : forge d'un village — la
                            // fenêtre ne sait pas la proximité, le
                            // pont valide l'or et le refus est nommé.
                            string raison = pont.ChoisirVoie(
                                id, aLaForge: !premier);
                            _message.text = raison.Length > 0
                                ? raison
                                : "Voie choisie : " + voie.Nom + ".";
                            Rafraichir();
                        });
                    y -= 48;
                }
            }
            if (eveil.EveilChoisi)
            {
                var ult = eveil.SortUltimeActif();
                Ligne("Ultime éveillé actif (emplacement ult) : "
                      + (ult != null ? ult.nom : "catalogue absent")
                      + " — art de l'ultime existant en repli, "
                      + "placement inchangé.", 15, pal.TexteSecondaire, y, 40);
                y -= 44;
            }

            // ---- Panneau de contrats combat (offres du jour) ----
            y -= 8;
            Ligne("Panneau de contrats — offres du jour "
                  + "(journal L : contrats des villages)",
                  20, pal.Or, y, 32, FontStyle.Bold); y -= 38;
            for (int p = 1; p <= 3; p++)
            {
                var palier = CatalogueContratsT5.Palier(p);
                int pp = p;
                BoutonLigne((p == _palierChoisi ? "★ " : "")
                            + p + " " + palier.Nom, y,
                            (p - 1) * 300, (p - 1) * 300 + 280, () =>
                            { _palierChoisi = pp; Rafraichir(); });
            }
            y -= 48;
            int jour = PontEvenementsT5.JourCourant;
            foreach (var offre in CatalogueContratsT5.OffresDuJour(jour))
            {
                bool actif = eveil.Contrats.EstActif(offre.Id);
                int prog = eveil.Contrats.ProgressionDe(offre.Id);
                int deja = eveil.Contrats.Completions(offre.Id, jour);
                Ligne(offre.Nom + " — " + offre.CibleNom + " ×"
                      + offre.Objectif + " (" + offre.ZoneId + ")"
                      + (actif ? "  [" + prog + "/" + offre.Objectif + "]"
                               : "")
                      + (deja > 0 ? "  fait " + deja + "× aujourd'hui"
                                  : ""),
                      16, pal.Texte, y, 30); y -= 34;
                string id = offre.Id;
                if (actif)
                    BoutonLigne("Abandonner", y, 0, 220, () =>
                    {
                        eveil.Contrats.Abandonner(id);
                        Rafraichir();
                    });
                else
                    BoutonLigne("Accepter (palier " + _palierChoisi + ")",
                        y, 0, 320, () =>
                        {
                            bool ok = eveil.AccepterContrat(
                                id, _palierChoisi, jour,
                                out string raison);
                            _message.text = ok
                                ? "Contrat accepté : " + offre.Nom
                                : raison;
                            Rafraichir();
                        });
                y -= 48;
            }
            Ligne("Contrats actifs : " + eveil.Contrats.NombreActifs
                  + "/" + CatalogueContratsT5.ContratsActifsMax
                  + " — récompenses dégressives le même jour "
                  + "(100 % / 50 % / 25 %).", 14, pal.TexteSecondaire, y, 30);
        }
    }
}
