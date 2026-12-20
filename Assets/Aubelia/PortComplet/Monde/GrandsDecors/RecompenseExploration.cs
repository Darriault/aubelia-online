// Aubelia Online — Récompense d'exploration verticale (2026-12-16).
// Posée par le builder Grands décors sur la caisse CC0 existante au
// sommet d'une corniche (touche E) ou dans l'alcôve basse secrète
// (découverte automatique à l'approche). Une seule fois par
// personnage : le drapeau « exploration_<id> » vit dans
// EtatJoueurT1.Deblocages, déjà sérialisé par SauvegardeT1 — aucun
// format de sauvegarde touché, aucune sauvegarde écrasée.
// Récompense optionnelle seulement (or, exp, consommable/matériau
// du catalogue existant) : jamais de progression ni de gate.
// Son réel existant (ui_pieces), aucun son généré par code.
// Libellé crème doux sur charbon chaud, fondu avec la distance
// (contraste doux, règle Dave 2026-12-15).
using UnityEngine;
using UnityEngine.InputSystem;
using Aubelia.Audio;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;

namespace Aubelia.PortComplet.Monde.GrandsDecors
{
    public sealed class RecompenseExploration : MonoBehaviour
    {
        [Tooltip("Id unique, ex. corniche_abords / alcove_foret.")]
        public string id = "";
        public string libelle = "Coffre du point de vue";
        public int or, xp;
        public string itemId = "";
        public int itemQte = 1;
        [Tooltip("Vrai : découverte automatique (alcôve basse). " +
                 "Faux : touche E (coffre du sommet).")]
        public bool automatique;
        public float portee = 2.8f;

        JoueurT1 _joueur;
        CoordinateurT1 _coordinateur;
        bool _resolu;      // déjà pris (ou drapeau de sauvegarde lu)
        TextMesh _texte;
        GameObject _holder;

        string Drapeau => "exploration_" + id;

        void Awake()
        {
            _holder = new GameObject("LibelleExploration");
            _holder.transform.SetParent(transform, false);
            _holder.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            _holder.AddComponent<BillboardYaw>();
            var go = new GameObject("TexteExploration");
            go.transform.SetParent(_holder.transform, false);
            _texte = go.AddComponent<TextMesh>();
            _texte.text = automatique ? libelle : libelle + "  [E]";
            _texte.fontSize = 44;
            _texte.characterSize = 0.035f;
            _texte.anchor = TextAnchor.MiddleCenter;
            _texte.alignment = TextAlignment.Center;
            _texte.fontStyle = FontStyle.Bold;
            _texte.color = new Color(1f, 0.96f, 0.88f, 0f);
            go.GetComponent<MeshRenderer>().sortingOrder = 12;
        }

        void Update()
        {
            if (_resolu) return;
            if (_joueur == null) _joueur = FindFirstObjectByType<JoueurT1>();
            if (_coordinateur == null)
                _coordinateur = FindFirstObjectByType<CoordinateurT1>();
            if (_joueur == null || _coordinateur == null) return;

            // Déjà pris dans une session précédente : on se tait.
            if (_coordinateur.Joueur.ADeblocage(Drapeau))
            {
                _resolu = true;
                if (_holder != null) _holder.SetActive(false);
                return;
            }

            float dist = Vector3.Distance(transform.position,
                                          _joueur.transform.position);
            float alpha = Mathf.Clamp01((11f - dist) / 5f);
            if (_texte != null)
            {
                var c = _texte.color; c.a = alpha; _texte.color = c;
                bool visible = alpha > 0.02f;
                if (_holder.activeSelf != visible)
                    _holder.SetActive(visible);
            }
            if (dist > portee) return;
            if (automatique || EntreesAubelia.Appuyee(Key.E))
                Donner();
        }

        void Donner()
        {
            var joueur = _coordinateur.Joueur;
            if (!joueur.AppliquerDeblocage(Drapeau)) { _resolu = true; return; }
            if (or > 0) joueur.Inventaire.AjouterOr(or);
            if (!string.IsNullOrEmpty(itemId) && itemQte > 0)
                joueur.Inventaire.Ajouter(itemId, itemQte);
            if (xp > 0) joueur.GagnerExperience(xp);
            AubeliaAudio.Ui("ui_pieces", 0.8f); // son réel existant
            Debug.Log("[Exploration] " + libelle + " : +" + or + " or, +" +
                      xp + " exp" + (string.IsNullOrEmpty(itemId) ? ""
                      : ", " + itemQte + " x " + itemId) +
                      " (une fois, drapeau " + Drapeau + ").");
            _resolu = true;
            if (_texte != null)
            {
                _texte.text = libelle + " — découvert !";
                var c = _texte.color; c.a = 1f; _texte.color = c;
            }
            if (_holder != null) _holder.SetActive(true);
        }
    }
}
