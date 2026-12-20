// Aubelia Online — T3 Intégration (2026-12-15, local seulement).
// Interactable touche E posé par le builder/directeur sur un support
// EXISTANT des Mines (levier, brasero, filon, ascenseur, comptoir,
// wagonnet, coffre, feu de palier…) : aucun design nouveau, seulement
// un libellé crème doux au-dessus du support (contraste doux, jamais
// noir dur sur blanc dur) et l'appel au pont d'intégration, qui tient
// la logique (quête ordonnée, gate, flag persistant, sauvegarde v3).
// Même patron que PointInteractionT1/T2.
//
// Lisibilité (tranche minimap/lisibilité/PNJ 2026-12-16, défauts
// tournée T3 : labels minuscules, leviers peu lisibles de loin) :
// libellé construit en Start (les poses runtime règlent libelle/mode
// APRÈS AddComponent : en Awake il vaudrait « Interagir »), fond
// charbon chaud translucide + texte crème/or plus grand, échelle
// compensée selon la distance (lisible en zoom Play sans remplir
// l'écran de près), fondu au-delà de la portée de lecture, marqueur
// ◆ doré pulsant doux sur les leviers (et repères ascenseur/feu de
// palier) avec le sprite existant fx/particule_douce teinté —
// recoloration/placement seulement, aucun asset dessiné par code.
using UnityEngine;
using UnityEngine.InputSystem;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.UI;

namespace Aubelia.PortComplet.IntegrationT3
{
    public enum ModeInteractionT3
    {
        Levier,        // parametre = pioche/cristal/flamme, etage = x7
        Tablette,      // lire l'ordre Pioche/Cristal/Flamme
        Brasero,       // brasero_gardien (objectif ordonné avant boss)
        Fourneau,      // fourneau_eteint (forges éteintes, étage 19)
        PorteCinquante,// porte_cinquante (seuil du 50e, étage 49)
        Recolte,       // parametre = id du nœud de récolte (filon/cristal)
        Ascenseur,     // voyage palier sûr / surface (pont décide)
        Comptoir,      // parametre = id marchand T3 (ouvre forge/marchands)
        Forge,         // forgeron de palier (ouvre fenêtre forge T3)
        FeuPalier,     // repos au palier sûr : soin complet, sauvegarde
        Coffre,        // coffre d'alcôve x3/x8 (butin une fois, flag)
        Ramasser,      // parametre = itemId (herbe_brume, fragment_carte)
        Wagonnet,      // pousser / serrer le frein du wagonnet proche
        Eboulis,       // libérer l'éboulis d'étaiement (physique réelle)
        Echelle,       // parametre = nom ancrage portail (transition E)
    }

    public sealed class PointInteractionT3 : MonoBehaviour
    {
        public ModeInteractionT3 mode = ModeInteractionT3.Levier;
        [Tooltip("Selon le mode : levier, nœud, marchand, item, ancrage.")]
        public string parametre = "";
        public int etage;
        public string libelle = "Interagir";
        public float portee = 3.4f;
        [Tooltip("Faux = libellé masqué (filons nombreux : prompt discret).")]
        public bool afficherLibelle = true;

        JoueurT1 _joueur;
        bool _consomme;
        public bool Consomme => _consomme;

        GameObject _holder;      // libellé billboard (fond + texte)
        TextMesh _texte;
        MeshRenderer _fondRendu;
        Material _matFond; // PERF 2026-12-16 : ref cachée
        GameObject _marqueur;    // ◆ repère de loin (levier/ascenseur/feu)
        SpriteRenderer _marqueurRendu;
        float _phase;

        static readonly Color Creme = new Color(1f, 0.96f, 0.88f);
        static readonly Color OrDoux = new Color(1f, 0.82f, 0.42f);

        bool EstRepereLoin => mode == ModeInteractionT3.Levier
            || mode == ModeInteractionT3.Ascenseur
            || mode == ModeInteractionT3.FeuPalier
            || mode == ModeInteractionT3.Tablette;

        // Start, pas Awake : DirecteurQuetesT3 pose mode/libelle après
        // AddComponent (Awake déjà passé avec les valeurs par défaut).
        void Start()
        {
            if (!afficherLibelle) return;
            ConstruireLibelle();
            if (EstRepereLoin) ConstruireMarqueur();
        }

        void ConstruireLibelle()
        {
            _holder = new GameObject("LibelleInteractionT3");
            _holder.transform.SetParent(transform, false);
            _holder.transform.localPosition = new Vector3(0f, 1.85f, 0f);
            _holder.AddComponent<BillboardYaw>();

            // Contenu (2026-12-17) : lignes bornees, fond sur la
            // plus longue ligne (avant : clamp 5,2 u, debordement
            // possible sur libelles longs).
            string texte = UiFactory.PromptContenu(
                libelle + "  [E]", 26, out int lignes,
                out int plusLongue);
            // Fond charbon chaud translucide (même patron que la bulle
            // PNJ T1) : le crème reste lisible sur dalles claires et
            // sur terre sombre, sans noir dur ni blanc dur.
            var fond = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(fond.GetComponent<Collider>());
            fond.name = "FondLibelleT3";
            fond.transform.SetParent(_holder.transform, false);
            fond.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            // Largeur estimée du texte à characterSize 0,05/fontSize 56
            // (~0,16 u par caractère gras) + marges ; hauteur 0,42 u.
            float largeur = Mathf.Max(1.1f,
                plusLongue * 0.155f + 0.35f);
            fond.transform.localScale = new Vector3(
                largeur, 0.42f * lignes, 1f);
            var mat = new Material(Shader.Find("Sprites/Default"))
            { color = new Color(0.16f, 0.12f, 0.09f, 0.78f) };
            _fondRendu = fond.GetComponent<MeshRenderer>();
            _matFond = mat;
            _fondRendu.material = mat;
            _fondRendu.sortingOrder = 11;

            var go = new GameObject("TexteLibelleT3");
            go.transform.SetParent(_holder.transform, false);
            _texte = go.AddComponent<TextMesh>();
            _texte.text = texte;
            _texte.fontSize = 56;          // net en zoom Play
            _texte.characterSize = 0.05f;  // ~+60 % vs 44/0,04 d'avant
            _texte.anchor = TextAnchor.MiddleCenter;
            _texte.alignment = TextAlignment.Center;
            _texte.lineSpacing = 0.95f;
            _texte.fontStyle = FontStyle.Bold;
            _texte.color = mode == ModeInteractionT3.Levier
                ? OrDoux : Creme;
            go.GetComponent<MeshRenderer>().sortingOrder = 12;
        }

        void ConstruireMarqueur()
        {
            // Repère de loin : sprite doux EXISTANT teinté or (levier)
            // ou crème, au-dessus du libellé, pulsation lente. Aucun
            // remplissage du centre : 3 leviers par étage x7 seulement.
            _marqueur = new GameObject("RepereLoinT3");
            _marqueur.transform.SetParent(transform, false);
            _marqueur.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            _marqueur.AddComponent<BillboardYaw>();
            var go = new GameObject("SpriteRepereT3");
            go.transform.SetParent(_marqueur.transform, false);
            _marqueurRendu = go.AddComponent<SpriteRenderer>();
            _marqueurRendu.sprite =
                Resources.Load<Sprite>("AubeliaPerso/fx/particule_douce");
            _marqueurRendu.color = mode == ModeInteractionT3.Levier
                ? new Color(1f, 0.82f, 0.42f, 0.85f)
                : new Color(1f, 0.96f, 0.88f, 0.7f);
            _marqueurRendu.sortingOrder = 11;
            go.transform.localScale = Vector3.one * 0.55f;

            var symbole = new GameObject("SymboleRepereT3");
            symbole.transform.SetParent(_marqueur.transform, false);
            var tm = symbole.AddComponent<TextMesh>();
            tm.text = "◆";
            tm.fontSize = 64;
            tm.characterSize = 0.045f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = mode == ModeInteractionT3.Levier ? OrDoux : Creme;
            symbole.GetComponent<MeshRenderer>().sortingOrder = 12;
        }

        void Update()
        {
            if (_consomme && mode == ModeInteractionT3.Ramasser) return;
            if (_joueur == null)
                _joueur = FindFirstObjectByType<JoueurT1>();
            if (_joueur == null) return;
            float dist = Vector3.Distance(transform.position,
                                          _joueur.transform.position);
            MettreAJourLisibilite(dist);
            if (UiFactory.FenetreSystemeOuverteCachee() ||
                dist > portee || !EntreesAubelia.Appuyee(Key.E))
                return;
            var pont = PontEvenementsT3.Instance;
            if (pont == null || !pont.Initialise) return;
            if (pont.Interagir(this) && mode == ModeInteractionT3.Ramasser)
            {
                _consomme = true;
                gameObject.SetActive(false);
            }
        }

        void MettreAJourLisibilite(float dist)
        {
            if (_holder == null) return;
            // Lecture : plein jusqu'à 14 m, fondu 14→22 m (leviers :
            // repère visible jusqu'à 34 m pour les repérer de loin
            // sans remplir le centre de la salle).
            float porteeLecture = EstRepereLoin ? 24f : 18f;
            // Fenetre ouverte : prompt masque net, jamais coupe
            // par l'inventaire (capture Dave 2026-12-17 19 h 05).
            bool visible = dist < porteeLecture &&
                !UiFactory.FenetreSystemeOuverteCachee();
            if (_holder.activeSelf != visible) _holder.SetActive(visible);
            if (visible)
            {
                // Échelle compensée : taille apparente ~constante de
                // 6 à 18 m, bornée pour ne pas écraser de près.
                float echelle = Mathf.Clamp(dist / 7.5f, 0.85f, 2.1f);
                _holder.transform.localScale = Vector3.one * echelle;
                float alpha = Mathf.Clamp01(
                    (porteeLecture - dist) / 6f);
                var c = _texte.color; c.a = alpha; _texte.color = c;
                var f = _matFond.color;
                f.a = 0.78f * alpha; _matFond.color = f;
            }
            if (_marqueur != null)
            {
                bool repereVisible = dist >= portee - 0.5f &&
                    dist < 34f &&
                    !UiFactory.FenetreSystemeOuverteCachee();
                if (_marqueur.activeSelf != repereVisible)
                    _marqueur.SetActive(repereVisible);
                if (repereVisible)
                {
                    _phase += Time.deltaTime;
                    float pulse = 1f + Mathf.Sin(_phase * 2.4f) * 0.14f;
                    float echelle = Mathf.Clamp(dist / 9f, 0.9f, 2.6f)
                                    * pulse;
                    _marqueur.transform.localScale =
                        Vector3.one * echelle;
                    float alpha = Mathf.Clamp01((34f - dist) / 8f);
                    var c = _marqueurRendu.color;
                    c.a = 0.85f * alpha; _marqueurRendu.color = c;
                }
            }
        }
    }
}
