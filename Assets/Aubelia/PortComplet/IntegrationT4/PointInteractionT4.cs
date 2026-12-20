// Aubelia Online — T4 Intégration (2026-12-15, local seulement).
// Interactable touche E posé par le builder sur un support EXISTANT
// du monde élémentaire (gate d'accordage dessinée, forge/auberge/
// panneau de village, nœud de récolte, brasero du Cœur/sanctuaire,
// puzzle multi-éléments, entrée de donjon, coffre de puzzle) :
// aucun design nouveau, seulement un libellé crème doux au-dessus
// du support (contraste doux, jamais noir dur sur blanc dur) et
// l'appel au pont d'intégration, qui tient la logique (quête
// ordonnée, gate vérifiée, flag persistant, sauvegarde v4).
// Même patron que PointInteractionT1/T2/T3.
//
// Lisibilité (tranche PNJ/minimap 2026-12-16, défaut tournée T4 :
// libellés minuscules sur les plazas) : même traitement que
// PointInteractionT3 — libellé construit en Start (les poses runtime
// règlent libelle/mode APRÈS AddComponent : en Awake il vaudrait
// « Interagir » partout), fond charbon chaud translucide + texte
// crème/or plus grand (56/0,05), échelle compensée selon la
// distance, fondu au-delà de la portée de lecture, repère ◆ doré
// pulsant doux sur gate/donjon (sprite existant fx/particule_douce
// teinté — recoloration/placement seulement).
using UnityEngine;
using UnityEngine.InputSystem;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.UI;

namespace Aubelia.PortComplet.IntegrationT4
{
    public enum ModeInteractionT4
    {
        Gate,       // parametre = zone quête (elem_hiver, nid_racines…)
        Forge,      // parametre = forge_<village> (objectif Parler)
        Auberge,    // repos payant du village (coord4.Reposer)
        Marchand,   // ouvre la fenêtre villages, onglet Marchands
        Panneau,    // panneau de contrats (fenêtre villages Services)
        Recolte,    // parametre = id du nœud de récolte
        Brasero,    // parametre = brasero_coeur / brasero_sanctuaire
        Puzzle,     // parametre = id du puzzle multi-éléments
        Donjon,     // parametre = id du donjon (session groupe/solo)
        Coffre,     // parametre = id du puzzle (récompense, une fois)
    }

    public sealed class PointInteractionT4 : MonoBehaviour
    {
        public ModeInteractionT4 mode = ModeInteractionT4.Gate;
        [Tooltip("Selon le mode : zone, forge, nœud, brasero, puzzle, donjon.")]
        public string parametre = "";
        public string libelle = "Interagir";
        public float portee = 3.6f;
        [Tooltip("Faux = libellé masqué (récolte nombreuse : prompt discret).")]
        public bool afficherLibelle = true;

        JoueurT1 _joueur;
        string _libelleAffiche = "";
        GameObject _holder;      // libellé billboard (fond + texte)
        TextMesh _texte;
        MeshRenderer _fondRendu;
        Material _matFond; // PERF 2026-12-16 : ref cachée
        GameObject _marqueur;    // ◆ repère de loin (gate/donjon)
        SpriteRenderer _marqueurRendu;
        float _phase;

        static readonly Color Creme = new Color(1f, 0.96f, 0.88f);
        static readonly Color OrDoux = new Color(1f, 0.82f, 0.42f);

        bool EstRepereLoin => mode == ModeInteractionT4.Gate
            || mode == ModeInteractionT4.Donjon;

        // Start, pas Awake : PoseSystemesT4/DirecteurQuetesT4 posent
        // mode/libelle après AddComponent (Awake déjà passé avec les
        // valeurs par défaut — même piège que PointInteractionT3).
        void Start()
        {
            if (!afficherLibelle) return;
            ConstruireLibelle();
            if (EstRepereLoin) ConstruireMarqueur();
        }

        void ConstruireLibelle()
        {
            _holder = new GameObject("LibelleInteractionT4");
            _holder.transform.SetParent(transform, false);
            _holder.transform.localPosition = new Vector3(0f, 1.7f, 0f);
            _holder.AddComponent<BillboardYaw>();

            _libelleAffiche = libelle;
            // Contenu (2026-12-17) : « Récolter (famille) —
            // carte [E] » tient en lignes bornees, fond sur la
            // plus longue ligne (avant : clamp 4,2 u, le texte
            // sortait du fond).
            string texte = UiFactory.PromptContenu(
                libelle + "  [E]", 30, out int lignes,
                out int plusLongue);
            // Fond charbon chaud translucide (même patron que la bulle
            // PNJ et les libellés T3) : le crème reste lisible sur
            // pavés clairs et sur terre sombre, sans noir dur.
            var fond = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(fond.GetComponent<Collider>());
            fond.name = "FondLibelleT4";
            fond.transform.SetParent(_holder.transform, false);
            fond.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            // Largeur estimée du texte à characterSize 0,05/fontSize 56
            // (~0,155 u par caractère gras, patron T3) + marges.
            float largeur = Mathf.Max(1.0f,
                plusLongue * 0.125f + 0.3f);
            fond.transform.localScale = new Vector3(
                largeur, 0.38f * lignes, 1f);
            var mat = new Material(Shader.Find("Sprites/Default"))
            { color = new Color(0.16f, 0.12f, 0.09f, 0.78f) };
            _fondRendu = fond.GetComponent<MeshRenderer>();
            _matFond = mat;
            _fondRendu.material = mat;
            _fondRendu.sortingOrder = 11;

            var go = new GameObject("TexteLibelleT4");
            go.transform.SetParent(_holder.transform, false);
            _texte = go.AddComponent<TextMesh>();
            _texte.text = texte;
            _texte.fontSize = 56;          // net en zoom Play
            _texte.characterSize = 0.042f; // lisible sans écraser la plaza
            _texte.anchor = TextAnchor.MiddleCenter;
            _texte.alignment = TextAlignment.Center;
            _texte.lineSpacing = 0.95f;
            _texte.fontStyle = FontStyle.Bold;
            _texte.color = EstRepereLoin ? OrDoux : Creme;
            go.GetComponent<MeshRenderer>().sortingOrder = 12;
        }

        void ConstruireMarqueur()
        {
            // Repère de loin : sprite doux EXISTANT teinté or au-dessus
            // du libellé, pulsation lente (gate d'accordage et entrée
            // de donjon seulement : les points de passage de la carte).
            _marqueur = new GameObject("RepereLoinT4");
            _marqueur.transform.SetParent(transform, false);
            _marqueur.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            _marqueur.AddComponent<BillboardYaw>();
            var go = new GameObject("SpriteRepereT4");
            go.transform.SetParent(_marqueur.transform, false);
            _marqueurRendu = go.AddComponent<SpriteRenderer>();
            _marqueurRendu.sprite =
                Resources.Load<Sprite>("AubeliaPerso/fx/particule_douce");
            _marqueurRendu.color = new Color(1f, 0.82f, 0.42f, 0.85f);
            _marqueurRendu.sortingOrder = 11;
            go.transform.localScale = Vector3.one * 0.55f;

            var symbole = new GameObject("SymboleRepereT4");
            symbole.transform.SetParent(_marqueur.transform, false);
            var tm = symbole.AddComponent<TextMesh>();
            tm.text = "◆";
            tm.fontSize = 64;
            tm.characterSize = 0.045f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = OrDoux;
            symbole.GetComponent<MeshRenderer>().sortingOrder = 12;
        }

        // V11 : prompt gate renommé quand la gate est ouverte
        // (avant, « Gate de glace (accordage rosée) [E] » restait
        // affiché après l'ouverture).
        void RafraichirLibelleGate()
        {
            if (mode != ModeInteractionT4.Gate || _texte == null)
                return;
            var pont = PontEvenementsT4.Instance;
            string voulu = pont != null && pont.GateOuverteCourante
                ? "Passage ouvert" : libelle;
            if (voulu == _libelleAffiche) return;
            _libelleAffiche = voulu;
            string texte = UiFactory.PromptContenu(
                voulu + "  [E]", 30, out int lignes,
                out int plusLongue);
            _texte.text = texte;
            if (_fondRendu != null)
            {
                float largeur = Mathf.Max(1.0f,
                    plusLongue * 0.125f + 0.3f);
                _fondRendu.transform.localScale = new Vector3(
                    largeur, 0.38f * lignes, 1f);
            }
        }

        void Update()
        {
            RafraichirLibelleGate();
            if (_joueur == null)
                _joueur = FindFirstObjectByType<JoueurT1>();
            if (_joueur == null) return;
            float dist = Vector3.Distance(transform.position,
                                          _joueur.transform.position);
            MettreAJourLisibilite(dist);
            if (UiFactory.FenetreSystemeOuverteCachee() ||
                dist > portee || !EntreesAubelia.Appuyee(Key.E))
                return;
            var pont = PontEvenementsT4.Instance;
            if (pont == null || !pont.Initialise) return;
            pont.Interagir(this);
        }

        void MettreAJourLisibilite(float dist)
        {
            if (_holder == null) return;
            // Lecture : plein jusqu'à 14 m, fondu 14→22 m (gate/donjon :
            // libellé jusqu'à 24 m, repère ◆ jusqu'à 36 m pour les
            // repérer depuis la plaza sans remplir le centre).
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
                // Tournée volet C : dist/7,5 donnait un libellé de
                // ~9,7 m de large à 14 m. Compensation douce bornée.
                float echelle = Mathf.Clamp(dist / 11f, 0.8f, 1.35f);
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
                    dist < 36f &&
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
                    float alpha = Mathf.Clamp01((36f - dist) / 8f);
                    var c = _marqueurRendu.color;
                    c.a = 0.85f * alpha; _marqueurRendu.color = c;
                }
            }
        }
    }
}
