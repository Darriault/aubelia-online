// Aubelia Online — Port complet T1, lot Physique/Elements/Son.
// Poussee des objets par un personnage : un CharacterController traverse les
// Rigidbody sans les pousser (limite Unity connue), donc sans ce composant
// les tonneaux/caisses de la ville seraient des murs. Ici : force reelle
// appliquee au point de contact (un tonneau roule, une porte pivote sur sa
// charniere, une caisse lourde avance lentement), jamais vers le bas (on ne
// pousse pas le sol qu'on foule), endurance consommee sur les charges lourdes.
// A poser sur le joueur ET sur tout PNJ/monstre qui doit pousser (meme
// physique pour chaque personnage, regle Dave).
using System;
using UnityEngine;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T1
{
    [RequireComponent(typeof(CharacterController))]
    public class PousseurObjetsT1 : MonoBehaviour
    {
        [Header("Poussee (force reelle au point de contact)")]
        [Tooltip("Masse max poussable (kg). Au-dela : mur (rocher, charrette chargee).")]
        public float masseMaxPoussable = 90f;
        [Tooltip("Acceleration brute de poussee (m/s2) : doit vaincre la friction " +
                 "statique bois/pave (mu~0,65, soit ~6,4 m/s2) sinon rien ne bouge ; " +
                 "la vitesse cible ci-dessous borne le resultat.")]
        public float accelerationPoussee = 9f;
        [Tooltip("Vitesse horizontale max imposee a l'objet pousse (m/s).")]
        public float vitesseMaxObjet = 2.2f;
        [Tooltip("Hauteur de poussee relative (0 = pieds, 1 = epaules) : " +
                 "pousser haut fait basculer, pousser bas fait glisser/rouler.")]
        [Range(0f, 1f)] public float hauteurPoussee = 0.55f;

        [Header("Endurance (charges lourdes)")]
        public bool consommerEndurance = true;
        [Tooltip("Au-dela de cette masse, pousser coute de l'endurance.")]
        public float masseLourdeKg = 30f;
        public float coutEnduranceParSeconde = 7f;

        /// <summary>(objet, masse) : premiere poussee d'un contact (tutoriel, son, IA).</summary>
        public event Action<Rigidbody, float> PousseeCommencee;

        MoteurPhysiquePersonnage _moteur;
        Endurance _endurance;
        Rigidbody _dernierPousse;
        float _timerContact, _timerEndurance;

        void Awake()
        {
            _moteur = GetComponent<MoteurPhysiquePersonnage>();
            _endurance = GetComponent<Endurance>();
        }

        void Update()
        {
            _timerContact -= Time.deltaTime;
            if (_timerContact <= 0f) _dernierPousse = null;
        }

        // Appele par Unity quand le CharacterController touche un collider.
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var rb = hit.rigidbody;
            if (rb == null || rb.isKinematic) return;
            if (rb.mass > masseMaxPoussable) return;
            // On ne pousse pas ce sur quoi on marche (contact par le dessous).
            if (hit.moveDirection.y < -0.3f) return;
            if (_moteur != null && !_moteur.AuSol && _moteur.VitesseHorizontale < 0.5f)
                return; // en l'air sans elan : pas de poussee magique

            Vector3 direction = hit.moveDirection;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) return;
            direction.Normalize();

            // Deja aussi vite que nous dans cette direction : rien a ajouter.
            float vitesseObjet = Vector3.Dot(rb.linearVelocity, direction);
            float vitesseNous = _moteur != null
                ? Vector3.Dot(_moteur.Velocite, direction) : vitesseMaxObjet;
            float cible = Mathf.Min(vitesseMaxObjet, Mathf.Max(0.6f, vitesseNous));
            if (vitesseObjet >= cible) return;

            float force = rb.mass * accelerationPoussee *
                          Mathf.Clamp01((cible - vitesseObjet) / cible + 0.35f);
            // Point d'application a hauteur de mains : le couple est reel
            // (tonneau qui roule, porte qui pivote, caisse qui peut basculer).
            Vector3 point = hit.point;
            point.y = Mathf.Max(point.y,
                transform.position.y + 1.35f * hauteurPoussee);
            rb.WakeUp();
            rb.AddForceAtPosition(direction * force, point, ForceMode.Force);

            if (_dernierPousse != rb)
            {
                _dernierPousse = rb;
                PousseeCommencee?.Invoke(rb, rb.mass);
            }
            _timerContact = 0.25f;

            if (consommerEndurance && _endurance != null && rb.mass > masseLourdeKg)
            {
                _timerEndurance -= Time.deltaTime;
                if (_timerEndurance <= 0f)
                {
                    _timerEndurance = 0.25f;
                    _endurance.Consommer(coutEnduranceParSeconde, 0.25f);
                }
            }
        }
    }
}
