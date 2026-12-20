// Aubelia Online — Port complet T1, lot Physique/Elements/Son.
// Portes de batiment ouvrables (auberge, forge, mairie, maisons) : vraie
// charniere physique (HingeJoint + Rigidbody), pas une animation qui traverse
// le personnage. On la pousse en marchant dedans (PousseurObjetsT1), ou on
// l'ouvre d'une impulsion par l'interaction (touche E = lot interface/quetes,
// qui appelle Interagir). Ressort de rappel doux, butees, verrou possible,
// son reel ui_porte (Kenney CC0) proportionnel a la vitesse angulaire.
// Aucun design par code : le battant (modele/image) est pose par la scene,
// ce composant ne regle que la mecanique. Pivot du modele = bord charniere,
// ou assigner `charniere` sur le gond.
using System;
using UnityEngine;
using Aubelia.Audio;

namespace Aubelia.PortComplet.PhysiqueAudio.T1
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class PorteBatimentT1 : MonoBehaviour
    {
        [Header("Identification (ville T1)")]
        public string idPorte = "porte_auberge";   // ex. porte_forge, porte_mairie
        public string libelle = "Porte de l'auberge";
        [Tooltip("Gond. Vide = pivot du battant (bord charniere attendu).")]
        public Transform charniere;

        [Header("Charniere physique")]
        public float masseKg = 28f;                // battant bois plein
        [Tooltip("Ouverture max vers l'interieur/exterieur (degres, signes).")]
        public float angleMin = -105f;
        public float angleMax = 105f;
        [Tooltip("Ressort de rappel vers ferme (0 = reste ou on la laisse).")]
        public float ressortRappel = 6f;
        public float amortissementRessort = 1.2f;
        [Tooltip("Verrouillee : ne bouge pas (quete, nuit, interieur ferme).")]
        public bool verrouillee;
        [Tooltip("Fermeture automatique apres ce delai sans contact (s, 0 = jamais).")]
        public float delaiFermetureAuto = 0f;

        [Header("Interaction")]
        [Tooltip("Impulsion d'ouverture par la touche E (N.m.s au battant).")]
        public float impulsionInteraction = 16f;
        public string inviteOuverte = "Fermer";
        public string inviteFermee = "Ouvrir";

        public bool EstOuverte => Mathf.Abs(AngleActuel) > 35f;
        public float AngleActuel { get; private set; }
        public string Invite => verrouillee ? "Verrouillee"
            : (EstOuverte ? inviteOuverte : inviteFermee) + " — " + libelle;

        public event Action<PorteBatimentT1> Ouverte;
        public event Action<PorteBatimentT1> Fermee;
        public event Action<PorteBatimentT1> VerrouRefuse;

        Rigidbody _rb;
        HingeJoint _charniereJoint;
        Quaternion _rotationFermee;
        bool _etaitOuverte;
        float _cooldownSon, _timerSansContact;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = masseKg;
            _rb.linearDamping = 0.1f;
            _rb.angularDamping = 0.35f;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _rotationFermee = transform.rotation;

            // Pas de ?? : un composant absent est un faux-null Unity
            // (reference non nulle), ?? ne declenchait jamais l'ajout et
            // chaque acces levait MissingComponentException (audit
            // console 2026-12-15). Le == de Unity, lui, le detecte.
            _charniereJoint = GetComponent<HingeJoint>();
            if (_charniereJoint == null)
                _charniereJoint = gameObject.AddComponent<HingeJoint>();
            // connectedBody reste null par defaut (gond fixe au batiment) :
            // l'assigner explicitement leve MissingComponentException
            // dans Unity 6 (audit console 2026-12-15, 232 occurrences).
            _charniereJoint.axis = Vector3.up;
            _charniereJoint.anchor = charniere != null
                ? transform.InverseTransformPoint(charniere.position)
                : Vector3.zero;
            _charniereJoint.useLimits = true;
            _charniereJoint.limits = new JointLimits
            {
                min = angleMin, max = angleMax,
                bounciness = 0.05f, contactDistance = 2f,
            };
            _charniereJoint.useSpring = ressortRappel > 0f;
            _charniereJoint.spring = new JointSpring
            {
                spring = ressortRappel,
                damper = amortissementRessort,
                targetPosition = 0f,
            };
            AppliquerVerrou();
        }

        void AppliquerVerrou()
        {
            // Verrou = corps cinematique : collision pleine, aucun mouvement.
            _rb.isKinematic = verrouillee;
            if (!verrouillee) _rb.WakeUp();
        }

        public void DefinirVerrou(bool verrou)
        {
            verrouillee = verrou;
            AppliquerVerrou();
        }

        /// <summary>
        /// Touche E : impulsion reelle dans le sens demande (signe = cote).
        /// directionMonde = regard du personnage : la porte s'ouvre en
        /// s'eloignant de lui, comme en vrai. Retourne false si verrouillee.
        /// </summary>
        public bool Interagir(Vector3 directionMonde)
        {
            if (verrouillee)
            {
                VerrouRefuse?.Invoke(this);
                AubeliaAudio.Ui("ui_erreur", 0.5f);
                return false;
            }
            Vector3 gond = charniere != null ? charniere.position : transform.position;
            Vector3 bras = transform.position - gond;
            bras.y = 0f;
            if (bras.sqrMagnitude < 0.001f) bras = transform.right;
            // Couple autour de Y : signe selon le cote d'ou on pousse.
            float signe = Mathf.Sign(Vector3.Cross(bras, directionMonde).y);
            if (EstOuverte) signe = -Mathf.Sign(AngleActuel); // refermer
            _rb.WakeUp();
            _rb.AddTorque(Vector3.up * signe * impulsionInteraction,
                ForceMode.Impulse);
            _timerSansContact = 0f;
            JouerSonPorte(0.55f);
            return true;
        }

        void FixedUpdate()
        {
            // Angle signe autour de Y depuis la position fermee.
            Quaternion ecart = transform.rotation * Quaternion.Inverse(_rotationFermee);
            ecart.ToAngleAxis(out float angle, out Vector3 axe);
            if (angle > 180f) angle -= 360f;
            AngleActuel = angle * Mathf.Sign(Vector3.Dot(axe, Vector3.up) >= 0f ? 1f : -1f);

            bool ouverte = EstOuverte;
            if (ouverte && !_etaitOuverte) Ouverte?.Invoke(this);
            if (!ouverte && _etaitOuverte && Mathf.Abs(AngleActuel) < 8f)
            {
                Fermee?.Invoke(this);
                JouerSonPorte(0.7f); // claquement doux de fermeture
            }
            _etaitOuverte = ouverte;

            _cooldownSon -= Time.fixedDeltaTime;
            float vitesseAngulaire = _rb.angularVelocity.magnitude;
            if (vitesseAngulaire > 0.9f && _cooldownSon <= 0f)
            {
                _cooldownSon = 0.8f;
                JouerSonPorte(Mathf.Clamp01(0.3f + vitesseAngulaire / 4f));
            }

            if (delaiFermetureAuto > 0f && ouverte && !verrouillee)
            {
                _timerSansContact += Time.fixedDeltaTime;
                if (_timerSansContact > delaiFermetureAuto)
                {
                    _timerSansContact = 0f;
                    _rb.AddTorque(Vector3.up * -Mathf.Sign(AngleActuel) *
                                  impulsionInteraction * 0.7f, ForceMode.Impulse);
                }
            }
            else _timerSansContact = 0f;
        }

        void OnCollisionEnter(Collision collision)
        {
            _timerSansContact = 0f;
            if (collision.impulse.magnitude > 6f && _cooldownSon <= 0f)
            {
                _cooldownSon = 0.8f;
                JouerSonPorte(0.6f);
            }
        }

        void JouerSonPorte(float volume)
        {
            // Clip reel Kenney CC0 (carte monde/porte-batiment), spatialise
            // au battant. Aucun grincement dedie dans les 62 clips : nomme.
            AubeliaAudio.PlayAt("ui_porte", transform.position,
                Mathf.Clamp01(volume));
        }
    }
}
