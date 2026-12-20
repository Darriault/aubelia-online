// Aubelia Online — Port complet, lot Physique/Elements/Son.
// Vraie physique des OBJETS (caisses, tonneaux, rochers, butin, props) :
// le moteur personnage existait, les objets n'avaient presque rien
// (audit 15 dec. P1). Ici : flottabilite reelle (poussee d'Archimede),
// courant de riviere, vent, trainee dans l'eau, feu qui allume ce qui est
// inflammable, eau qui eteint, glace qui fait glisser (materiau physique
// assigne par la scene), impacts sonores reels selon l'impulsion.
// Aucun design par code : aucun mesh/materiau visuel cree ici ; les
// materiaux physiques (friction) sont assignes dans l'inspecteur.
using System;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio
{
    // Pas de RequireComponent(Collider) : Collider est abstrait, Unity
    // refuse l'ajout si le collider est sur un enfant (tonneau Corepunk,
    // NullReference Dave 2026-12-15). Le Rigidbody racine + colliders
    // enfants = compound collider, valide en physique Unity.
    [RequireComponent(typeof(Rigidbody))]
    public class ReactionPhysiqueObjetAubelia : MonoBehaviour
    {
        [Header("Flottabilite (Archimede : F = rho * g * V immerge)")]
        [Tooltip("Volume deplace en m3. 0 = estime depuis le collider (forme x0,6).")]
        public float volumeDeplace;
        public float hauteurObjet = 0.6f;
        [Range(0f, 1f)] public float traineeEau = 0.85f;

        [Header("Vent / courant")]
        [Tooltip("Surface exposee au vent (m2) : caisse legere 0,4, rocher 0,05.")]
        public float priseAuVent = 0.25f;

        [Header("Feu / eau")]
        public bool inflammable;
        public float pointsDeVie = 30f;
        [Tooltip("Secondes dans le feu avant de prendre feu pour de vrai.")]
        public float delaiIgnition = 1.2f;
        public float degatsBrulureParSeconde = 4f;

        [Header("Glace (materiaux physiques assignes par la scene)")]
        public PhysicsMaterial materiauNormal;
        public PhysicsMaterial materiauGlace;

        [Header("Sons reels d'impact (carte audio)")]
        public float impulsionMinSon = 1.2f;
        public float cooldownSon = 0.18f;

        public bool DansEau { get; private set; }
        public bool EnFeu { get; private set; }
        public bool Mouille => _mouilleRestant > 0f;
        public float FractionImmergee { get; private set; }
        public float PointsDeVieRestants { get; private set; }

        /// <summary>Degats subis (montant, source feu/lave/brulure/chute).</summary>
        public event Action<float, string> Degats;
        /// <summary>Detruit par le feu : la scene pose les cendres (art reel).</summary>
        public event Action<ReactionPhysiqueObjetAubelia> Detruit;
        public event Action<bool> ChangementFeu;

        Rigidbody _rb;
        Collider _collider;
        ZoneSurface _zoneEau, _zoneFeu;
        Vector3 _vent;
        float _niveauEau = float.NegativeInfinity;
        float _timerScan, _expositionFeu, _mouilleRestant, _tickDegats, _cooldownSon;
        bool _etaitDansEau, _detruit;
        readonly Collider[] _zones = new Collider[12];

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _collider = GetComponentInChildren<Collider>();
            PointsDeVieRestants = pointsDeVie;
            if (volumeDeplace <= 0f && _collider != null)
            {
                var taille = _collider.bounds.size;
                volumeDeplace = Mathf.Max(0.001f, taille.x * taille.y * taille.z * 0.6f);
            }
            if (materiauNormal == null && _collider != null)
                materiauNormal = _collider.sharedMaterial;
        }

        void FixedUpdate()
        {
            if (_detruit) return;
            float dt = Time.fixedDeltaTime;
            _timerScan -= dt;
            if (_timerScan <= 0f) { _timerScan = 0.2f; ScannerMilieu(); }
            _cooldownSon -= dt;
            _mouilleRestant = Mathf.Max(0f, _mouilleRestant - dt);

            // --- Eau : poussee, trainee, courant ---
            DansEau = _zoneEau != null && transform.position.y < _niveauEau + hauteurObjet * 0.5f;
            if (DansEau)
            {
                float profondeurCentre = _niveauEau - transform.position.y;
                FractionImmergee = Mathf.Clamp01(
                    (profondeurCentre + hauteurObjet * 0.5f) / Mathf.Max(0.05f, hauteurObjet));
                float poussee = 1000f * 9.81f * volumeDeplace * FractionImmergee;
                _rb.AddForce(Vector3.up * poussee, ForceMode.Force);
                // Trainee : la vitesse rejoint celle du courant, pas un mur.
                Vector3 cible = _zoneEau.courant;
                Vector3 ecart = cible - _rb.linearVelocity;
                _rb.AddForce(ecart * (_rb.mass * traineeEau * FractionImmergee * 4f),
                    ForceMode.Force);
                _mouilleRestant = 5f;
                if (EnFeu) Eteindre();
                _expositionFeu = 0f;
            }
            else
            {
                FractionImmergee = 0f;
            }
            if (DansEau && !_etaitDansEau) SurEntreeEau();
            _etaitDansEau = DansEau;

            // --- Vent : pousse selon la prise, jamais les rochers lourds ---
            if (_vent.sqrMagnitude > 0.01f && !DansEau)
                _rb.AddForce(_vent * (priseAuVent * 6f), ForceMode.Force);

            // --- Feu / lave : ignition, brulure, destruction ---
            bool dansFeu = _zoneFeu != null && !DansEau;
            if (dansFeu)
            {
                float dps = Surfaces.De(_zoneFeu.type).degatsParSeconde;
                _tickDegats += dt;
                if (_tickDegats >= 0.5f)
                {
                    _tickDegats = 0f;
                    SubirDegats(dps * 0.5f, _zoneFeu.type == TypeSurface.Lave ? "lave" : "feu");
                }
                if (inflammable && !Mouille)
                {
                    _expositionFeu += dt;
                    if (_expositionFeu >= delaiIgnition && !EnFeu) Allumer();
                }
            }
            else if (EnFeu)
            {
                _tickDegats += dt;
                if (_tickDegats >= 0.5f)
                {
                    _tickDegats = 0f;
                    SubirDegats(degatsBrulureParSeconde * 0.5f, "brulure");
                }
            }
            else
            {
                _expositionFeu = Mathf.Max(0f, _expositionFeu - dt);
                _tickDegats = 0f;
            }
        }

        void ScannerMilieu()
        {
            _zoneEau = null; _zoneFeu = null; _vent = Vector3.zero;
            _niveauEau = float.NegativeInfinity;
            int n = Physics.OverlapSphereNonAlloc(transform.position,
                Mathf.Max(0.3f, hauteurObjet * 0.6f), _zones, ~0,
                QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var z = _zones[i].GetComponent<ZoneSurface>();
                if (z == null) continue;
                if (z.EstVent) _vent += z.vent;
                if (z.EstEau && z.niveauEau > _niveauEau)
                { _zoneEau = z; _niveauEau = z.niveauEau; }
                if (z.type == TypeSurface.Feu || z.type == TypeSurface.Lave)
                    _zoneFeu = z;
            }

            // Glace sous l'objet : friction quasi nulle, ca glisse pour vrai.
            if (materiauGlace != null && _collider != null &&
                Physics.Raycast(transform.position + Vector3.up * 0.2f, Vector3.down,
                    out RaycastHit hit, hauteurObjet, ~0, QueryTriggerInteraction.Ignore))
            {
                var sol = hit.collider.GetComponentInParent<SurfaceAuSol>();
                var voulu = sol != null && sol.type == TypeSurface.Glace
                    ? materiauGlace : materiauNormal;
                if (_collider.sharedMaterial != voulu)
                    _collider.sharedMaterial = voulu;
            }
        }

        public void Allumer()
        {
            if (!inflammable || Mouille || DansEau || EnFeu) return;
            EnFeu = true;
            ChangementFeu?.Invoke(true);
        }

        public void Eteindre()
        {
            if (!EnFeu) return;
            EnFeu = false;
            _expositionFeu = 0f;
            ChangementFeu?.Invoke(false);
        }

        public void SubirDegats(float montant, string source)
        {
            if (_detruit || montant <= 0f) return;
            PointsDeVieRestants -= montant;
            Degats?.Invoke(montant, source);
            if (PointsDeVieRestants <= 0f)
            {
                _detruit = true;
                Eteindre();
                Detruit?.Invoke(this);
            }
        }

        void SurEntreeEau()
        {
            float vitesse = Mathf.Abs(_rb.linearVelocity.y);
            if (vitesse < 1f) return;
            var ev = CarteEvenementsAudioAubelia.Trouver("physique/objet-eau");
            if (ev == null || ev.Clips.Length == 0) return;
            AubeliaAudio.PlayAt(ev.Clips[UnityEngine.Random.Range(0, ev.Clips.Length)],
                transform.position, Mathf.Clamp01(0.3f + vitesse / 9f));
        }

        void OnCollisionEnter(Collision collision)
        {
            float impulsion = collision.impulse.magnitude;
            // Degats de chute d'objet lourd (caisse qui tombe de la charrette).
            if (impulsion > _rb.mass * 9f)
                SubirDegats((impulsion / Mathf.Max(0.1f, _rb.mass) - 9f) * 1.5f, "chute");
            if (impulsion < impulsionMinSon || _cooldownSon > 0f) return;
            _cooldownSon = cooldownSon;
            var ev = CarteEvenementsAudioAubelia.Trouver("physique/objet-impact");
            if (ev == null || ev.Clips.Length == 0) return;
            AubeliaAudio.PlayAt(ev.Clips[UnityEngine.Random.Range(0, ev.Clips.Length)],
                collision.contacts.Length > 0 ? collision.contacts[0].point : transform.position,
                Mathf.Clamp01(0.25f + impulsion / 14f));
        }
    }
}
