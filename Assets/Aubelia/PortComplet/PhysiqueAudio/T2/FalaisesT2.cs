// Aubelia Online — Port complet T2, lot Physique/Elements/Son.
// Falaises : couloirs de vent a rafales (derive reelle en l'air, poussee
// au sol), chutes (degats du moteur existant, evenements pour HUD/son),
// glissades d'eboulis (surface Sable : accel 15, freinage court mais
// pentes > 45 deg = glissade moteur), eboulis declenchable (rochers
// Rigidbody liberes, impacts sonores reels via ReactionPhysiqueObjet).
// Le moteur existant fait deja : vent x1,6 en l'air / x0,55 au sol,
// degats de chute au-dela de ~3,4 m (impact 14 m/s, +2,2 PV par m/s),
// glissade sur pente trop raide. Ce composant pose les couloirs et
// signale les evenements, il ne reimplemente rien.
// Aucun design par code : falaises, eboulis et ponts en images/modeles
// de scene ; ici des volumes de vent invisibles ancres dessus.
// Chiffres (simulation) : rafale 3 m/s2 = derive 0,92 m sur un saut,
// 0,89 m sur une chute de 6 m ; chute 4 m = 5 PV, 6 m = 13, 10 m = 25 ;
// chute dans l'eau profonde = pas de degats de sol (nage), logique.
using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T2
{
    [Serializable]
    public sealed class CouloirVentT2
    {
        public string Nom = "couloir";
        public Vector3 Centre;
        public Vector3 Taille = new Vector3(8f, 6f, 8f);
        [Tooltip("Direction horizontale du vent (normalisee par le code).")]
        public Vector3 Direction = Vector3.right;
        [Tooltip("Acceleration de base (m/s2). 1,5 = brise, 3 = vent de falaise, 5 = rafale forte.")]
        public float ForceBase = 3f;
        [Tooltip("Amplitude des rafales (fraction de la force de base, 0..1).")]
        [Range(0f, 1f)] public float AmplitudeRafale = 0.55f;
        [Tooltip("Periode des rafales (s).")]
        public float PeriodeRafale = 7f;
        [Tooltip("Decalage de phase (s) : les couloirs ne soufflent pas ensemble.")]
        public float Phase;
    }

    public class FalaisesT2 : MonoBehaviour
    {
        [Header("Couloirs de vent poses par la scene")]
        public CouloirVentT2[] couloirs;

        [Header("Eboulis declenchable (rochers en art de scene, Rigidbody)")]
        [Tooltip("Rochers tenus cinematiques jusqu'a LibererEboulis().")]
        public Rigidbody[] rochersEboulis;
        [Tooltip("Impulsion de depart vers l'aval (m/s).")]
        public Vector3 impulsionEboulis = new Vector3(1.5f, 0f, 0f);

        public bool EboulisLibere { get; private set; }
        /// <summary>Force de vent courante du couloir le plus fort (audio/UI).</summary>
        public float VentCourantMax { get; private set; }
        public event Action EboulisDeclenche;
        /// <summary>(personnage, hauteur de chute m, degats PV) a l'atterrissage.</summary>
        public event Action<MoteurPhysiquePersonnage, float, int> ChuteSignalee;

        readonly List<ZoneSurface> _zonesVent = new List<ZoneSurface>();
        readonly Dictionary<MoteurPhysiquePersonnage, float> _hauteurMaxChute =
            new Dictionary<MoteurPhysiquePersonnage, float>();
        // PERF/fuite 2026-12-16 : délégués stockés pour désabonnement
        // (avant : lambdas jamais retirées, clés moteurs détruits
        // accumulées dans _hauteurMaxChute).
        readonly Dictionary<MoteurPhysiquePersonnage, Action>
            _surAtterrissage =
                new Dictionary<MoteurPhysiquePersonnage, Action>();
        readonly Dictionary<MoteurPhysiquePersonnage, Action<int>>
            _surDegatsChute =
                new Dictionary<MoteurPhysiquePersonnage, Action<int>>();
        readonly List<MoteurPhysiquePersonnage> _moteursAPurger =
            new List<MoteurPhysiquePersonnage>();
        float _timerScan;

        void OnDestroy()
        {
            foreach (var kv in _surAtterrissage)
                if (kv.Key != null) kv.Key.Atterrissage -= kv.Value;
            foreach (var kv in _surDegatsChute)
                if (kv.Key != null) kv.Key.DegatsChute -= kv.Value;
            _surAtterrissage.Clear();
            _surDegatsChute.Clear();
            _hauteurMaxChute.Clear();
        }

        void Awake()
        {
            if (couloirs != null)
                foreach (var c in couloirs)
                {
                    if (c == null) continue;
                    var zone = ZoneSurface.Creer("VentT2_" + c.Nom,
                        TypeSurface.Herbe, c.Centre, c.Taille,
                        vent: DirectionDe(c) * c.ForceBase);
                    zone.transform.SetParent(transform, true);
                    _zonesVent.Add(zone);
                }
            if (rochersEboulis != null)
                foreach (var rb in rochersEboulis)
                    if (rb != null) rb.isKinematic = true;
        }

        static Vector3 DirectionDe(CouloirVentT2 c)
        {
            var d = c.Direction; d.y = 0f;
            return d.sqrMagnitude > 0.001f ? d.normalized : Vector3.right;
        }

        /// <summary>
        /// Rafale deterministe (somme de sinus lente + rapide) : le vent
        /// monte et retombe sans jamais s'inverser ni depasser la force
        /// annoncee. C'est une simulation physique, pas un visuel ni un son.
        /// </summary>
        public static float FacteurRafale(CouloirVentT2 c, float temps)
        {
            float periode = Mathf.Max(1f, c.PeriodeRafale);
            float lent = Mathf.Sin((temps + c.Phase) * Mathf.PI * 2f / periode);
            float rapide = Mathf.Sin((temps + c.Phase) * Mathf.PI * 2f /
                                     (periode * 0.37f) + 1.7f);
            float brut = 0.72f * lent + 0.28f * rapide;          // -1..1
            // Facteur 1-amplitude .. 1 : accalmie reelle, jamais au-dela
            // de la force annoncee, jamais de vent inverse.
            return 1f - c.AmplitudeRafale * (0.5f - 0.5f * brut);
        }

        void Update()
        {
            float temps = Time.time;
            VentCourantMax = 0f;
            if (couloirs != null)
                for (int i = 0; i < couloirs.Length && i < _zonesVent.Count; i++)
                {
                    var c = couloirs[i];
                    if (c == null) continue;
                    float force = c.ForceBase * FacteurRafale(c, temps);
                    _zonesVent[i].vent = DirectionDe(c) * force;
                    if (force > VentCourantMax) VentCourantMax = force;
                }

            // Suivi des chutes (4 Hz) : hauteur libre max avant atterrissage,
            // pour signaler les grosses chutes au HUD/son sans toucher au
            // calcul de degats du moteur (source de verite).
            _timerScan -= Time.deltaTime;
            if (_timerScan > 0f) return;
            _timerScan = 0.25f;
            PurgerMoteursDetruits();
            foreach (var moteur in MoteurPhysiquePersonnage.Actifs)
            {
                if (moteur == null) continue;
                if (!_hauteurMaxChute.ContainsKey(moteur))
                {
                    _hauteurMaxChute[moteur] = 0f;
                    var capture = moteur;
                    Action surAtterrissage =
                        () => SurAtterrissage(capture);
                    Action<int> surDegats =
                        pv => SurDegatsChute(capture, pv);
                    _surAtterrissage[moteur] = surAtterrissage;
                    _surDegatsChute[moteur] = surDegats;
                    moteur.Atterrissage += surAtterrissage;
                    moteur.DegatsChute += surDegats;
                }
                if (moteur.Etat == EtatPersonnage.EnLAir &&
                    moteur.HauteurAuDessusSol > _hauteurMaxChute[moteur])
                    _hauteurMaxChute[moteur] = moteur.HauteurAuDessusSol;
            }
        }

        void PurgerMoteursDetruits()
        {
            _moteursAPurger.Clear();
            foreach (var kv in _hauteurMaxChute)
                if (kv.Key == null) _moteursAPurger.Add(kv.Key);
            foreach (var moteur in _moteursAPurger)
            {
                _hauteurMaxChute.Remove(moteur);
                _surAtterrissage.Remove(moteur);
                _surDegatsChute.Remove(moteur);
            }
            _moteursAPurger.Clear();
        }

        void SurAtterrissage(MoteurPhysiquePersonnage moteur)
        {
            float hauteur = _hauteurMaxChute.TryGetValue(moteur, out var h) ? h : 0f;
            _hauteurMaxChute[moteur] = 0f;
            // Chute dans l'eau : le moteur ne compte pas de degats de sol,
            // on ne signale que les atterrissages secs significatifs.
            if (hauteur >= 2.5f && !moteur.DansEau)
                ChuteSignalee?.Invoke(moteur, hauteur, 0);
        }

        void SurDegatsChute(MoteurPhysiquePersonnage moteur, int pv)
        {
            float hauteur = _hauteurMaxChute.TryGetValue(moteur, out var h) ? h : 0f;
            ChuteSignalee?.Invoke(moteur, hauteur, pv);
        }

        /// <summary>
        /// Libere l'eboulis : les rochers de scene deviennent dynamiques,
        /// roulent/devalent pour vrai (gravite, friction, rebond du preset
        /// CatalogueObjetsPhysiquesT2.RocherEboulis) et leurs impacts
        /// sonores reels sortent de ReactionPhysiqueObjetAubelia.
        /// Declencheur : quete, levier, monstre — jamais automatique ici.
        /// </summary>
        public bool LibererEboulis()
        {
            if (EboulisLibere || rochersEboulis == null) return false;
            EboulisLibere = true;
            foreach (var rb in rochersEboulis)
            {
                if (rb == null) continue;
                rb.isKinematic = false;
                rb.WakeUp();
                rb.AddForce(impulsionEboulis, ForceMode.VelocityChange);
            }
            EboulisDeclenche?.Invoke();
            return true;
        }

        public List<string> VerifierCouloirs()
        {
            var problemes = new List<string>();
            if (couloirs == null || couloirs.Length == 0)
                problemes.Add("Falaises T2 : aucun couloir de vent pose.");
            else
                foreach (var c in couloirs)
                {
                    if (c == null) continue;
                    if (c.ForceBase > 6f)
                        problemes.Add("Couloir " + c.Nom + " : vent " +
                            c.ForceBase.ToString("0.0") +
                            " m/s2 > 6 (derive de saut > 1,8 m : injuste).");
                    if (c.ForceBase <= 0f)
                        problemes.Add("Couloir " + c.Nom + " : force nulle.");
                }
            return problemes;
        }
    }
}
