// Aubelia Online — Port complet T3, lot Physique/Son (Mines).
// Ascenseur de mine : plateforme cinematique reelle (MovePosition,
// profil accel/vitesse max/decel : 12 m a 2 m/s et 0,8 m/s2 = 8,5 s),
// grilles verrouillees pendant le trajet, arret de securite si un corps
// bloque la trajectoire (raycast), vitesse de plateforme exposee pour
// porter le personnage sans le coller (le moteur joueur ajoute cette
// vitesse, hook integration). Aucun teleport : on monte pour de vrai,
// on peut sauter dedans, les objets poses dessus suivent par friction.
// Son chaine/poulie = silencieux nomme ; grille = repli ui_porte reel.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T3
{
    [RequireComponent(typeof(Rigidbody))]
    public class AscenseurPhysiqueMinesT3 : MonoBehaviour
    {
        [Header("Course posee en scene (positions monde de la plateforme)")]
        public Transform pointBas;
        public Transform pointHaut;
        [Tooltip("Etages desservis (libelles HUD, ex. 9 et 10).")]
        public int etageBas = 9, etageHaut = 10;

        [Header("Profil de mouvement (physique reelle)")]
        public float vitesseMax = 2f;          // m/s, monte chargee
        public float acceleration = 0.8f;      // m/s2, demarrage doux
        public float distanceSecurite = 0.6f;  // raycast anti-ecrasement

        [Header("Grilles (colliders de scene, verrouillees en trajet)")]
        public Collider[] grilles;

        Rigidbody _rb;
        float _progression;                    // 0 bas, 1 haut
        float _vitesse;                        // m/s signee le long de la course
        int _cible = -1;                       // -1 arret, 0 bas, 1 haut
        public bool EnMouvement => _cible >= 0;
        public bool EnHaut => _progression > 0.99f;
        public bool EnBas => _progression < 0.01f;
        public float Progression => _progression;
        /// <summary>Vitesse monde de la plateforme (porter le personnage).</summary>
        public Vector3 VitessePlateforme { get; private set; }
        public event Action<AscenseurPhysiqueMinesT3, int> Arrive;   // etage atteint
        public event Action<AscenseurPhysiqueMinesT3> ArretSecurite;
        public event Action<AscenseurPhysiqueMinesT3> Depart;

        Vector3 Bas => pointBas != null ? pointBas.position : transform.position;
        Vector3 Haut => pointHaut != null ? pointHaut.position
                                          : transform.position + Vector3.up * 6f;
        float Course => Vector3.Distance(Bas, Haut);

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.isKinematic = true;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _progression = 0f;
            _rb.position = Bas;
            VerrouillerGrilles(false);
        }

        /// <summary>Appel depuis un levier/bouton (haut ou bas).</summary>
        public bool AllerA(bool haut)
        {
            if (EnMouvement) return false;
            if (haut && EnHaut) return false;
            if (!haut && EnBas) return false;
            _cible = haut ? 1 : 0;
            VerrouillerGrilles(true);
            Depart?.Invoke(this);
            return true;
        }

        public bool Basculer() => AllerA(!EnHaut);

        void FixedUpdate()
        {
            VitessePlateforme = Vector3.zero;
            if (!EnMouvement || Course < 0.1f) return;
            float dt = Time.fixedDeltaTime;
            float sens = _cible == 1 ? 1f : -1f;
            float restant = (_cible == 1 ? 1f - _progression : _progression)
                            * Course;
            // Deceleration anticipee : v = sqrt(2*a*d), jamais de choc
            // a l'arrivee, jamais d'overshoot scripte.
            float vitessePermise = Mathf.Min(vitesseMax,
                Mathf.Sqrt(2f * acceleration * Mathf.Max(0f, restant)) + 0.05f);
            _vitesse = Mathf.MoveTowards(_vitesse, sens * vitessePermise,
                                         acceleration * dt);

            Vector3 direction = (Haut - Bas).normalized * sens;
            if (ObstacleDevant(direction))
            {
                _vitesse = 0f;
                _cible = -1;
                VerrouillerGrilles(false);
                ArretSecurite?.Invoke(this);
                return;
            }
            float pas = _vitesse * dt / Course;
            _progression = Mathf.Clamp01(_progression + pas);
            Vector3 avant = _rb.position;
            _rb.MovePosition(Vector3.Lerp(Bas, Haut, _progression));
            VitessePlateforme = (_rb.position - avant) / dt;

            if (restant <= 0.02f || (_cible == 1 && EnHaut) ||
                (_cible == 0 && EnBas))
            {
                int etage = _cible == 1 ? etageHaut : etageBas;
                _progression = _cible;
                _rb.MovePosition(_cible == 1 ? Haut : Bas);
                _vitesse = 0f;
                _cible = -1;
                VerrouillerGrilles(false);
                Arrive?.Invoke(this, etage);
            }
        }

        bool ObstacleDevant(Vector3 direction)
        {
            // Corps dynamique/personnage dans la trajectoire immediate :
            // on s'arrete, on n'ecrase jamais (logique reelle).
            var hits = Physics.RaycastAll(_rb.position + direction * 0.2f,
                direction, distanceSecurite);
            foreach (var hit in hits)
            {
                if (hit.collider.isTrigger) continue;
                if (hit.rigidbody == _rb) continue;
                if (hit.transform.IsChildOf(transform)) continue;
                if (hit.rigidbody != null && !hit.rigidbody.isKinematic)
                    return true;
                if (hit.collider.GetComponentInParent<
                        Aubelia.Physique.MoteurPhysiquePersonnage>() != null)
                    return true;
            }
            return false;
        }

        void VerrouillerGrilles(bool verrouillees)
        {
            if (grilles == null) return;
            foreach (var g in grilles)
                if (g != null) g.enabled = verrouillees;
        }

        public List<string> Verifier()
        {
            var problemes = new List<string>();
            if (pointBas == null || pointHaut == null)
                problemes.Add(name + " : points bas/haut non poses en scene.");
            else if (Course < 2f)
                problemes.Add(name + " : course " + Course.ToString("0.0") +
                    " m, trop courte pour un ascenseur de mine.");
            if (vitesseMax > 3.5f)
                problemes.Add(name + " : vitesse " + vitesseMax +
                    " m/s dangereuse pour une plateforme ouverte.");
            if (acceleration <= 0f || acceleration > 2f)
                problemes.Add(name + " : acceleration hors 0-2 m/s2.");
            if (etageHaut <= etageBas)
                problemes.Add(name + " : etages bas/haut incoherents.");
            return problemes;
        }
    }
}
