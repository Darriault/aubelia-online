// Aubelia Online — T2 Intégration (2026-12-15, local seulement).
// Interactable touche E posé par le builder sur un support EXISTANT
// (vanne de la forêt, porte de pierre de la grotte, stèles des
// Falaises, portail élémentaire) : aucun design nouveau, seulement un
// libellé crème doux au-dessus du support (contraste doux) et l'appel
// au pont d'intégration, qui tient la logique (quête, gate, flag,
// sauvegarde). Même patron que PointInteractionT1.
using UnityEngine;
using UnityEngine.InputSystem;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Monde.T2;
using Aubelia.UI;

namespace Aubelia.PortComplet.IntegrationT2
{
    public enum ModeInteractionT2
    {
        Vanne,           // tourner la vanne (secret_chute)
        PorteCrypte,     // ouvrir avec la clé de brume (porte_crypte)
        SteleAccordage,  // changer d'accordage à la stèle (Falaises)
        GateElementaire, // porte élémentaire niveau 8 (flag catalogue T2)
    }

    public sealed class PointInteractionT2 : MonoBehaviour
    {
        public ModeInteractionT2 mode = ModeInteractionT2.Vanne;
        [Tooltip("SteleAccordage : braise/rosee/brume/pierre. " +
                 "GateElementaire : flag Godot, ex. element_env_glace.")]
        public string parametre = "";
        public string libelle = "Interagir";
        public float portee = 3.2f;

        JoueurT1 _joueur;
        GameObject _holder;
        TextMesh _libelleMesh;
        VanneRiviereT2 _vanne;
        float _timerLibelle;

        void Awake()
        {
            var holder = new GameObject("LibelleInteractionT2");
            _holder = holder;
            holder.transform.SetParent(transform, false);
            holder.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            holder.AddComponent<BillboardYaw>();
            var tm = holder.AddComponent<TextMesh>();
            _libelleMesh = tm;
            // Contenu : 2 lignes max bornees (2026-12-17).
            tm.text = UiFactory.PromptContenu(libelle + "  [E]",
                30, out _, out _);
            tm.lineSpacing = 0.95f;
            tm.fontSize = 44;
            tm.characterSize = 0.04f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = new Color(1f, 0.96f, 0.88f); // crème doux
        }

        // Vanne : le libellé dit l'état réel, pour qu'un lit sec
        // (sauvegarde détournée) se lise comme un choix réversible,
        // pas comme une rivière disparue.
        void RafraichirLibelleVanne()
        {
            if (mode != ModeInteractionT2.Vanne || _libelleMesh == null)
                return;
            if (_vanne == null)
                _vanne = FindFirstObjectByType<VanneRiviereT2>();
            if (_vanne == null) return;
            _libelleMesh.text = UiFactory.PromptContenu(
                _vanne.Detournee
                    ? "Rivière détournée — refaire couler  [E]"
                    : "Détourner la rivière  [E]",
                30, out _, out _);
        }

        void Update()
        {
            _timerLibelle -= Time.deltaTime;
            if (_timerLibelle <= 0f)
            { _timerLibelle = 0.5f; RafraichirLibelleVanne(); }
            if (_joueur == null)
                _joueur = FindFirstObjectByType<JoueurT1>();
            if (_joueur == null) return;
            float dist = Vector3.Distance(transform.position,
                                          _joueur.transform.position);
            // Fenetre ouverte : prompt masque net (jamais coupe
            // par l'inventaire), E inactive (2026-12-17).
            bool fenetre = UiFactory.FenetreSystemeOuverteCachee();
            if (_holder != null &&
                _holder.activeSelf == fenetre)
                _holder.SetActive(!fenetre);
            if (fenetre || dist > portee ||
                !EntreesAubelia.Appuyee(Key.E)) return;
            var pont = PontEvenementsT2.Instance;
            if (pont == null) return;
            switch (mode)
            {
                case ModeInteractionT2.Vanne:
                    pont.InteragirVanne(); break;
                case ModeInteractionT2.PorteCrypte:
                    pont.InteragirPorteCrypte(); break;
                case ModeInteractionT2.SteleAccordage:
                    pont.ChangerAccordageStele(parametre); break;
                case ModeInteractionT2.GateElementaire:
                    pont.InteragirGateElementaire(parametre); break;
            }
        }
    }
}
