// Aubelia Online — Port complet T3, lot Physique/Son (Mines).
// Wagonnet sur rails : Rigidbody reel contraint a la voie posee en
// scene (points de passage des rails, art Monde). La gravite fait le
// travail : en pente le wagonnet accelere tout seul (4 deg = 0,53 m/s2
// net apres resistance au roulement, ~4,6 m/s apres 20 m), a plat il
// faut pousser, le frein serre decelere a 1,2 m/s2 (10,4 m depuis
// 5 m/s : anticiper, comme en vrai). Deraillement seulement si vitesse
// excessive en courbe serree ou choc lateral fort : jamais aleatoire.
// Hors rails, aucun deplacement scripte : le wagonnet reste un corps
// physique ordinaire. Son de roulement = silencieux nomme (aucun
// roulement metal reel dans les 62) ; impacts = reels via reaction.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T3
{
    [RequireComponent(typeof(Rigidbody))]
    public class WagonnetRailsT3 : MonoBehaviour
    {
        [Header("Voie posee en scene (points centraux des rails, en ordre)")]
        public Transform[] pointsVoie;
        [Tooltip("Boucle fermee (circuit) ou aller simple avec butoirs.")]
        public bool voieEnBoucle;
        [Tooltip("Vitesse max avant deraillement en courbe serree (m/s).")]
        public float vitesseDeraillementCourbe = 7f;
        [Tooltip("Angle de courbe considere serre (degres entre segments).")]
        public float angleCourbeSerree = 35f;

        [Header("Frein et resistance (physique reelle)")]
        [Tooltip("Deceleration du frein serre (m/s2).")]
        public float decelerationFrein = 1.2f;
        [Tooltip("Resistance au roulement acier/acier (m/s2 equivalente).")]
        public float resistanceRoulement = 0.15f;
        public bool freinSerre = true;

        Rigidbody _rb;
        int _segment;
        float _vitesseVoie;          // m/s le long de la voie, signee
        public float VitesseVoie => _vitesseVoie;
        public bool SurRails { get; private set; } = true;
        public bool EnMouvement => Mathf.Abs(_vitesseVoie) > 0.05f;
        public event Action<WagonnetRailsT3, float> Deraile;   // vitesse au deraillement
        public event Action<WagonnetRailsT3> ButoirAtteint;
        /// <summary>(wagonnet, vitesse m/s) choc a signaler au lot combat.</summary>
        public event Action<WagonnetRailsT3, float> ChocFort;

        void Awake() => _rb = GetComponent<Rigidbody>();

        void FixedUpdate()
        {
            if (!SurRails || pointsVoie == null || pointsVoie.Length < 2) return;
            float dt = Time.fixedDeltaTime;
            Vector3 a = pointsVoie[_segment].position;
            Vector3 b = pointsVoie[SegmentSuivant(_segment)].position;
            Vector3 axe = b - a;
            float longueur = axe.magnitude;
            if (longueur < 0.01f) { AvancerSegment(); return; }
            Vector3 direction = axe / longueur;

            // Gravite le long de la pente + resistance + frein : les
            // trois seules forces, toutes reelles et chiffrees.
            float accel = Vector3.Dot(Physics.gravity, direction);
            if (Mathf.Abs(_vitesseVoie) > 0.01f)
                accel -= Mathf.Sign(_vitesseVoie) * resistanceRoulement;
            if (freinSerre && Mathf.Abs(_vitesseVoie) > 0.01f)
                accel -= Mathf.Sign(_vitesseVoie) * decelerationFrein;
            _vitesseVoie += accel * dt;
            if (freinSerre && Mathf.Abs(_vitesseVoie) < 0.08f &&
                Mathf.Abs(Vector3.Dot(Physics.gravity, direction)) <
                    decelerationFrein + resistanceRoulement)
                _vitesseVoie = 0f; // frein tient en pente douce, logique

            // Position projetee sur le segment, orientation de la voie.
            float avance = Vector3.Dot(_rb.position - a, direction)
                           + _vitesseVoie * dt;
            if (avance >= longueur)
            {
                if (!voieEnBoucle && _segment >= pointsVoie.Length - 2)
                { Butoir(b, direction); return; }
                AvancerSegment();
                if (VerifierDeraillement(direction)) return;
                a = pointsVoie[_segment].position;
                b = pointsVoie[SegmentSuivant(_segment)].position;
                direction = (b - a).normalized;
                avance -= longueur;
            }
            else if (avance < 0f)
            {
                if (!voieEnBoucle && _segment == 0)
                { Butoir(a, -direction); return; }
                _segment = SegmentPrecedent(_segment);
                a = pointsVoie[_segment].position;
                b = pointsVoie[SegmentSuivant(_segment)].position;
                direction = (b - a).normalized;
                avance += (b - a).magnitude;
            }
            Vector3 cible = a + direction * avance;
            _rb.MovePosition(cible);
            if (direction.sqrMagnitude > 0.001f)
                _rb.MoveRotation(Quaternion.LookRotation(
                    new Vector3(direction.x, 0f, direction.z).normalized,
                    Vector3.up));
            _rb.linearVelocity = direction * _vitesseVoie;
        }

        int SegmentSuivant(int i)
            => voieEnBoucle ? (i + 1) % pointsVoie.Length
                            : Mathf.Min(i + 1, pointsVoie.Length - 1);
        int SegmentPrecedent(int i)
            => voieEnBoucle ? (i - 1 + pointsVoie.Length) % pointsVoie.Length
                            : Mathf.Max(i - 1, 0);
        void AvancerSegment() => _segment = SegmentSuivant(_segment);

        bool VerifierDeraillement(Vector3 directionAvant)
        {
            Vector3 a = pointsVoie[_segment].position;
            Vector3 b = pointsVoie[SegmentSuivant(_segment)].position;
            float angle = Vector3.Angle(directionAvant, (b - a).normalized);
            if (angle >= angleCourbeSerree &&
                Mathf.Abs(_vitesseVoie) > vitesseDeraillementCourbe)
            {
                SurRails = false;
                _rb.linearVelocity = directionAvant * _vitesseVoie;
                Deraile?.Invoke(this, Mathf.Abs(_vitesseVoie));
                return true;
            }
            return false;
        }

        void Butoir(Vector3 position, Vector3 direction)
        {
            float choc = Mathf.Abs(_vitesseVoie);
            _rb.MovePosition(position);
            _vitesseVoie = 0f;
            _rb.linearVelocity = Vector3.zero;
            ButoirAtteint?.Invoke(this);
            if (choc > 2.5f) ChocFort?.Invoke(this, choc);
        }

        /// <summary>Poussee du joueur/levier le long de la voie (N) :
        /// accel = force / masse reelle (450 kg charge = lent, logique).</summary>
        public void Pousser(float forceNewtons, int sens)
        {
            if (!SurRails) return;
            freinSerre = false;
            _vitesseVoie += forceNewtons / Mathf.Max(1f, _rb.mass)
                            * Mathf.Sign(sens) * 0.5f; // impulsion ~0,5 s
        }

        public void SerrerFrein(bool serre) => freinSerre = serre;

        /// <summary>Remise sur rails par la scene (apres deraillement,
        /// jamais automatique : quelqu'un doit le relever).</summary>
        public void RemettreSurRails(int segment)
        {
            if (pointsVoie == null || pointsVoie.Length < 2) return;
            _segment = Mathf.Clamp(segment, 0, pointsVoie.Length - 2);
            _vitesseVoie = 0f;
            freinSerre = true;
            SurRails = true;
            _rb.position = pointsVoie[_segment].position;
            _rb.linearVelocity = Vector3.zero;
        }

        public List<string> Verifier()
        {
            var problemes = new List<string>();
            if (pointsVoie == null || pointsVoie.Length < 2)
                problemes.Add(name + " : voie sans points (rails de scene requis).");
            else
                for (int i = 0; i < pointsVoie.Length - 1; i++)
                {
                    if (pointsVoie[i] == null || pointsVoie[i + 1] == null)
                    { problemes.Add(name + " : point de voie null."); continue; }
                    float pente = Vector3.Angle(Vector3.up,
                        pointsVoie[i + 1].position - pointsVoie[i].position);
                    if (pente < 78f)
                        problemes.Add(name + " segment " + i + " : pente > 12 deg, " +
                            "wagonnet incontrolable (frein 1,2 m/s2 depasse).");
                }
            if (_rb != null && (_rb.mass < 100f || _rb.mass > 600f))
                problemes.Add(name + " : masse " + _rb.mass + " kg hors presets " +
                    "wagonnet 180/450 kg.");
            if (decelerationFrein <= resistanceRoulement)
                problemes.Add(name + " : frein plus faible que le roulement, illogique.");
            return problemes;
        }
    }
}
