// Guidage des quêtes (Dave, 2026-12-19 soir) : « finalement
// je pense j'aimerais qu'on enlève tout simplement la boussole
// et qu'on fait juste affiché une flèche quand on a une quête
// active pour guider le joueur ».
//
// - Plus de boussole du tout : ni bandeau, ni cardinaux, ni
//   rose des vents, ni repères, ni option dans les menus.
// - Une seule flèche de suivi haut-centre, affichée seulement
//   quand une quête suivie est ACTIVE : objectif en cours
//   (◆ libellé + distance) ou prête à rendre (? retour au
//   donneur). Une quête seulement disponible chez un donneur
//   (!) n'affiche pas de flèche : le ! reste sur la tête du
//   PNJ et dans le tracker, sans guidage à l'écran.
// Les cibles viennent du tracker (TrackerQuetesAubelia :
// premier objectif non terminé, donneur si prête à remettre)
// et sont résolues dans la scène courante seulement : PNJ,
// objets de quête T1, ancrages monde, monstres vivants,
// points d'interaction T2-T4, filons de récolte. Aucun point
// inventé si la cible est dans une autre scène (flèche
// masquée). Fenêtre système ouverte : flèche masquée.
using System.Collections.Generic;
using System.Reflection;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.IntegrationT1;
using Aubelia.PortComplet.Monde;
using UnityEngine;
using UnityEngine.UI;

namespace Aubelia.UI.T1
{
    public partial class HudCombatT1
    {
        const int GuidageMax = 5;
        GameObject _flecheRoot;
        Text _flecheGuidage, _flecheTexte;
        QuestHud _questHud;
        float _prochainScanGuidage;
        readonly List<CandidatGuidage> _candidats =
            new List<CandidatGuidage>();

        struct CandidatGuidage
        {
            public string Cle;       // id normalisé
            public Transform Cible;
            public string Libelle;   // nom réel en scène si connu
        }

        struct CibleGuidage
        {
            public Vector3 Position;
            public string Libelle;
            public bool Prete;
            public float Distance;
            public float RelatifDegres;
            public int Priorite;
        }

        void ConstruireGuidage(Transform canvas)
        {
            // Flèche de suivi haut-centre, quête active
            // seulement : cadre contenu, flèche ▲ orientée +
            // libellé/distance, aucun texte qui dépasse.
            var flechePanel = UiFactory.FramedPanel(canvas,
                "FlecheSuiviQuete",
                new Color(AubeliaPalette.PanelDeep.r,
                          AubeliaPalette.PanelDeep.g,
                          AubeliaPalette.PanelDeep.b, 0.92f),
                new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(-250, -84), new Vector2(250, -28),
                AubeliaPalette.Border);
            flechePanel.raycastTarget = false;
            _flecheRoot = flechePanel.gameObject;
            _flecheGuidage = UiFactory.Label(flechePanel.transform,
                "▲", 34, AubeliaPalette.GoldBright,
                new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(14, -24), new Vector2(62, 24),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            _flecheGuidage.horizontalOverflow =
                HorizontalWrapMode.Overflow;
            _flecheGuidage.verticalOverflow =
                VerticalWrapMode.Truncate;
            _flecheGuidage.raycastTarget = false;
            _flecheTexte = Contenir(UiFactory.Label(
                flechePanel.transform, "", 19, AubeliaPalette.Cream,
                new Vector2(0, 0), new Vector2(1, 1),
                new Vector2(70, 4), new Vector2(-18, -4),
                TextAnchor.MiddleLeft, FontStyle.Bold), 12, 19, true);
            _flecheRoot.SetActive(false);
            ConstruireBarreMenu(canvas);
        }

        // Barre de menu bas-gauche façon WoW (Dave, 2026-12-19) :
        // boutons visibles, icônes argent (recoloration des
        // icônes peintes existantes), libellé sous chaque icône.
        void ConstruireBarreMenu(Transform canvas)
        {
            var entrees = new (string icone, string libelle,
                               System.Action action)[]
            {
                ("portrait_ring", "Personnage",
                    () => OuvertureFenetresAubelia.Personnage()),
                ("icon_journal_argent", "Quêtes",
                    () => OuvertureFenetresAubelia.Quetes()),
                ("icon_bag_argent", "Inventaire",
                    () => OuvertureFenetresAubelia.Inventaire()),
                ("icon_skills_argent", "Carte",
                    () => OuvertureFenetresAubelia.Carte()),
                ("icon_settings_argent", "Paramètres",
                    () => OuvertureFenetresAubelia.Parametres()),
            };
            var argent = new Color(0.78f, 0.81f, 0.86f, 0.9f);
            for (int i = 0; i < entrees.Length; i++)
            {
                float x = 18f + i * 76f;
                var fond = UiFactory.FramedPanel(canvas,
                    "MenuBas_" + entrees[i].libelle,
                    new Color(AubeliaPalette.PanelDeep.r,
                              AubeliaPalette.PanelDeep.g,
                              AubeliaPalette.PanelDeep.b, 0.92f),
                    new Vector2(0, 0), new Vector2(0, 0),
                    new Vector2(x, 18), new Vector2(x + 68, 94),
                    argent);
                var icone = CarteAubeliaCommune.ImageHud(
                    fond.transform, entrees[i].icone,
                    new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                    new Vector2(-19, -48), new Vector2(19, -10),
                    preserverAspect: true);
                icone.raycastTarget = false;
                var libelle = Contenir(UiFactory.Label(
                    fond.transform, entrees[i].libelle, 13,
                    new Color(0.90f, 0.92f, 0.96f),
                    new Vector2(0, 0), new Vector2(1, 0),
                    new Vector2(3, 4), new Vector2(-3, 26),
                    TextAnchor.MiddleCenter, FontStyle.Bold),
                    9, 13, true);
                libelle.raycastTarget = false;
                var bouton = fond.gameObject.AddComponent<Button>();
                bouton.targetGraphic = fond;
                bouton.transition = Selectable.Transition.ColorTint;
                UiFactory.EtatsBouton(bouton);
                var action = entrees[i].action;
                bouton.onClick.AddListener(() => action());
            }
        }

        void RafraichirGuidage()
        {
            if (_flecheRoot == null) return;
            // Fenêtre système ouverte (menu ESC, inventaire...) :
            // flèche masquée, sinon elle passe sur le titre du
            // menu vertical (capture QA 2026-12-19).
            if (UiFactory.FenetreSystemeOuverteCachee())
            {
                if (_flecheRoot.activeSelf)
                    _flecheRoot.SetActive(false);
                return;
            }
            var cibles = ResoudreCiblesGuidage();
            bool visible = cibles.Count > 0;
            if (_flecheRoot.activeSelf != visible)
                _flecheRoot.SetActive(visible);
            if (!visible) return;
            var cible = cibles[0];
            // ▲ pointe en haut à 0° ; cible à droite
            // (relatif +90°) => rotation Z -90°.
            _flecheGuidage.rectTransform.localRotation =
                Quaternion.Euler(0f, 0f, -cible.RelatifDegres);
            _flecheTexte.text = TexteCible(cible);
        }

        static string TexteCible(CibleGuidage cible)
        {
            string symbole = cible.Prete ? "?" : "◆";
            return symbole + "  " + cible.Libelle + "  ·  " +
                   Mathf.RoundToInt(cible.Distance) + " m";
        }

        List<CibleGuidage> ResoudreCiblesGuidage()
        {
            var resultat = new List<CibleGuidage>();
            if (_questHud == null)
                _questHud = FindFirstObjectByType<QuestHud>();
            if (_questHud == null) return resultat;
            ResoudreCombattant();
            Vector3 joueurPos = _joueur != null
                ? _joueur.transform.position
                : _coord != null
                    ? new Vector3(_coord.Joueur.PosX, 0f,
                                  _coord.Joueur.PosZ)
                    : Vector3.zero;
            float cap = CarteAubeliaCommune.CapCameraDegres();
            if (Time.unscaledTime >= _prochainScanGuidage)
            {
                _prochainScanGuidage = Time.unscaledTime + 0.75f;
                ScannerCandidatsGuidage();
                AppliquerVisibiliteMinimap();
            }
            foreach (var suivie in _questHud.QuetesSuivies)
            {
                if (string.IsNullOrEmpty(suivie.guidanceTargetId))
                    continue;
                // Quête active seulement (Dave) : un donneur
                // pas encore accepté (!, pas prête) ne guide
                // pas. Objectif en cours et prête à rendre
                // (?) sont actifs, eux.
                if (suivie.guidanceIsGiver
                    && !suivie.guidanceReady)
                    continue;
                string cle = NormaliserId(suivie.guidanceTargetId);
                CandidatGuidage meilleur = default;
                float meilleure = float.MaxValue;
                foreach (var candidat in _candidats)
                {
                    if (candidat.Cible == null ||
                        !candidat.Cible.gameObject.activeInHierarchy)
                        continue;
                    if (!Correspond(candidat.Cle, cle)) continue;
                    float d = Vector2.Distance(
                        new Vector2(joueurPos.x, joueurPos.z),
                        new Vector2(candidat.Cible.position.x,
                                    candidat.Cible.position.z));
                    if (d < meilleure)
                    {
                        meilleure = d;
                        meilleur = candidat;
                    }
                }
                if (meilleur.Cible == null) continue;
                Vector3 delta = meilleur.Cible.position - joueurPos;
                float capCible = Mathf.Atan2(delta.x, delta.z) *
                                 Mathf.Rad2Deg;
                resultat.Add(new CibleGuidage
                {
                    Position = meilleur.Cible.position,
                    // Prête à rendre : « Retourner voir X »
                    // (libellé tracker) plutôt que le seul nom.
                    Libelle = suivie.guidanceReady
                        && !string.IsNullOrEmpty(suivie.guidanceLabel)
                        ? suivie.guidanceLabel
                        : !string.IsNullOrEmpty(meilleur.Libelle)
                            ? meilleur.Libelle
                            : !string.IsNullOrEmpty(
                                  suivie.guidanceLabel)
                                ? suivie.guidanceLabel
                                : suivie.title,
                    Prete = suivie.guidanceReady,
                    Distance = meilleure,
                    RelatifDegres = Mathf.DeltaAngle(cap, capCible),
                    Priorite = suivie.guidancePriority,
                });
                if (resultat.Count >= GuidageMax) break;
            }
            // Quête sélectionnée au livre d'abord, puis la plus
            // proche : la flèche montre celle choisie.
            resultat.Sort((a, b) => a.Priorite != b.Priorite
                ? a.Priorite.CompareTo(b.Priorite)
                : a.Distance.CompareTo(b.Distance));
            return resultat;
        }

        // Minimap affichée/masquée (paramètres Interface) :
        // seul le cadre minimap (1er enfant du canvas) bascule,
        // la grande carte M reste ouvrable.
        static void AppliquerVisibiliteMinimap()
        {
            bool visible = ReglagesAubelia.MinimapVisible;
            foreach (string nom in new[]
                     {
                         "AubeliaMinimapT1Canvas",
                         "AubeliaCarteT2Canvas",
                         "AubeliaMinimapMinesT3Canvas",
                         "AubeliaMinimapT4Canvas",
                     })
            {
                var go = GameObject.Find(nom);
                if (go == null || go.transform.childCount == 0)
                    continue;
                var cadre = go.transform.GetChild(0).gameObject;
                if (cadre.activeSelf != visible)
                    cadre.SetActive(visible);
            }
        }

        void ScannerCandidatsGuidage()
        {
            _candidats.Clear();
            foreach (var pnj in PnjT1.Tous)
                if (pnj != null)
                    Ajouter(pnj.Id, pnj.transform, pnj.NomAffiche);
            foreach (var point in FindObjectsByType<PointInteractionT1>(
                         FindObjectsSortMode.None))
                if (point != null && !point.Ramasse)
                    Ajouter(point.cibleId, point.transform,
                            point.libelle);
            foreach (var ancrage in
                     FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (ancrage != null)
                {
                    Ajouter(ancrage.Nom, ancrage.transform, null);
                    Ajouter(ancrage.ZoneId, ancrage.transform, null);
                }
            foreach (var monstre in MonstreT1.Actifs)
                if (monstre != null && monstre.Vivant &&
                    monstre.Definition != null)
                    Ajouter(monstre.Definition.Id,
                            monstre.transform,
                            monstre.Definition.NomAffiche);
            foreach (var monstre in FindObjectsByType<MonstreT2>(
                         FindObjectsSortMode.None))
                if (monstre != null && monstre.Vivant &&
                    monstre.Definition != null)
                {
                    Ajouter(monstre.Definition.Id,
                            monstre.transform,
                            monstre.Definition.NomAffiche);
                    Ajouter(monstre.Definition.IdEffectif,
                            monstre.transform,
                            monstre.Definition.NomAffiche);
                }
            // Points d'interaction T2-T4 + filons : champs publics
            // lus par réflexion bornée aux types connus, pour ne
            // pas coupler le HUD à chaque tranche.
            foreach (var mb in FindObjectsByType<MonoBehaviour>(
                         FindObjectsSortMode.None))
            {
                if (mb == null) continue;
                string type = mb.GetType().Name;
                if (type == "PointInteractionT2" ||
                    type == "PointInteractionT3" ||
                    type == "PointInteractionT4")
                {
                    string parametre = LireChamp(mb, "parametre");
                    if (!string.IsNullOrEmpty(parametre))
                        Ajouter(parametre, mb.transform,
                                LireChamp(mb, "libelle"));
                }
                else if (type == "RecolteFilonT3")
                {
                    var prop = mb.GetType().GetProperty("Materiau",
                        BindingFlags.Public | BindingFlags.Instance);
                    string materiau = prop != null
                        ? prop.GetValue(mb) as string : null;
                    if (!string.IsNullOrEmpty(materiau))
                        Ajouter(materiau, mb.transform, null);
                }
            }
        }

        static string LireChamp(MonoBehaviour mb, string nom)
        {
            var champ = mb.GetType().GetField(nom,
                BindingFlags.Public | BindingFlags.Instance);
            return champ != null ? champ.GetValue(mb) as string : null;
        }

        void Ajouter(string id, Transform cible, string libelle)
        {
            if (string.IsNullOrEmpty(id) || cible == null) return;
            _candidats.Add(new CandidatGuidage
            {
                Cle = NormaliserId(id),
                Cible = cible,
                Libelle = libelle,
            });
        }

        static string NormaliserId(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            string s = id.Trim().ToLowerInvariant()
                         .Replace(' ', '_').Replace('-', '_');
            foreach (string prefixe in new[]
                     { "pnj_", "interactable_", "monstre_", "poi_" })
                if (s.StartsWith(prefixe))
                    s = s.Substring(prefixe.Length);
            return s;
        }

        static bool Correspond(string candidat, string cible)
        {
            if (candidat.Length == 0 || cible.Length == 0) return false;
            if (candidat == cible) return true;
            // Variantes réelles des registres : donneur
            // "boulangere" vs PNJ "pnj_boulangere" (normalisé),
            // ancrage "Fontaine" vs cible "poi_fontaine".
            return candidat.EndsWith("_" + cible) ||
                   cible.EndsWith("_" + candidat);
        }
    }
}
