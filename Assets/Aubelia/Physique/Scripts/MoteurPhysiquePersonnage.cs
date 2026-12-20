using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.Physique
{
    public enum EtatPersonnage { AuSol, EnLAir, Patauge, Nage, SousLEau }

    /// <summary>
    /// Vraie physique de personnage (joueur, PNJ, monstres) :
    /// velocite integree a chaque frame sur un CharacterController (capsule),
    /// jamais de teleportation par transform.position +=.
    ///
    /// - Gravite, saut (hauteur reglee, coyote time, buffer, saut variable),
    ///   chute plus lourde que la montee, degats de chute, atterrissage.
    /// - Marche / course (endurance) avec acceleration et friction par surface :
    ///   glace = on glisse et on garde son elan, boue/sable = lent et enfonce,
    ///   pierre/herbe = reponse franche. L'elan se conserve en l'air.
    /// - Pentes : montee jusqu'a 45 deg, glissade si plus raide ; marches (step).
    /// - Eau : patauger si peu profond, nager si profond (flottabilite, trainee,
    ///   courant, monter/descendre, sortie d'eau en sautant pres du bord),
    ///   oxygene sous l'eau.
    /// - Vent : poussee horizontale, plus forte en l'air (saut + vent = derive).
    /// - Impulsions externes (recul de sort, explosion, rebond lave...).
    ///
    /// Le controleur (joueur ou IA) ne fait que donner une intention :
    /// DefinirIntention(direction, courir, sautPresse, monter, descendre).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class MoteurPhysiquePersonnage : MonoBehaviour
    {
        [Header("Deplacements")]
        public float vitesseMarche = 4.2f;
        public float vitesseCourse = 6.8f;
        public float vitesseNage = 2.7f;
        public float vitesseNageRapide = 3.9f;
        public float accelerationAir = 9f;      // controle aerien (faible = elan conserve)

        [Header("Saut / gravite")]
        public float gravite = -24f;            // plus lourd que -9,81 : saut vif, pas flottant
        public float hauteurSaut = 1.35f;       // metres, de quoi franchir une cloture
        public float multiplicateurChute = 1.35f;
        public float coyoteTime = 0.12f;        // grace apres avoir quitte un bord
        public float bufferSaut = 0.12f;        // saut demande juste avant l'atterrissage
        public float coutSautEndurance = 8f;
        public float seuilDegatsChute = 14f;    // vitesse d'impact (m/s) avant degats

        [Header("Endurance")]
        public float coutCourseParSeconde = 16f;   // ~6 s de course pleine
        public float coutNageRapideParSeconde = 12f;

        [Header("Eau")]
        public float profondeurNage = 0.95f;    // au-dela : on nage, en deca : on patauge
        public float immersionNage = 1.15f;     // pieds sous la surface en nage (torse emerge)
        public float oxygeneMax = 100f;
        public float oxygeneParSeconde = 9f;    // ~11 s sous l'eau

        // --- Etat lu par l'animation / le HUD / les effets ---
        public Vector3 Velocite { get; private set; }
        public float VitesseHorizontale => new Vector3(Velocite.x, 0f, Velocite.z).magnitude;
        public EtatPersonnage Etat { get; private set; } = EtatPersonnage.AuSol;
        public bool AuSol => Etat == EtatPersonnage.AuSol || Etat == EtatPersonnage.Patauge;
        public bool DansEau => Etat == EtatPersonnage.Nage || Etat == EtatPersonnage.SousLEau
                               || Etat == EtatPersonnage.Patauge;
        public TypeSurface Surface { get; private set; } = TypeSurface.Herbe;
        public ProprietesSurface Proprietes => Surfaces.De(Surface);
        public bool Court { get; private set; }
        public bool Glisse => AuSol && Proprietes.glissant && VitesseHorizontale > 1.2f;
        public float HauteurAuDessusSol { get; private set; }
        public float ProfondeurEau { get; private set; }   // 0 hors de l'eau
        public float NiveauEau { get; private set; }
        public float Oxygene { get; private set; }
        public Vector3 VentActuel { get; private set; }
        public Endurance Endurance { get; private set; }

        /// <summary>Facteur de vitesse terrestre posé par
        /// EffetsElementaires (froid de la glace, 1 = aucun). Le moteur
        /// l'applique dans PasTerrestre ; les vitesses de base
        /// (vitesseMarche/Course, posées par les définitions) ne sont
        /// jamais réécrites par les effets.</summary>
        public float FacteurVitesseFroid = 1f;

        // PERF 2026-12-16 : registre des moteurs actifs, pour que les
        // zones/scans (4 Hz) cessent FindObjectsByType (balayage scène
        // + tableau alloué à chaque scan). OnEnable/OnDisable suit
        // l'activation, comme FindObjectsByType sans les inactifs.
        static readonly List<MoteurPhysiquePersonnage> _actifs =
            new List<MoteurPhysiquePersonnage>();
        public static IReadOnlyList<MoteurPhysiquePersonnage> Actifs =>
            _actifs;

        void OnEnable()
        {
            if (!_actifs.Contains(this)) _actifs.Add(this);
        }

        void OnDisable() => _actifs.Remove(this);

        public event Action Atterrissage;              // (voir DerniereVitesseImpact)
        public event Action Saut;
        public event Action EntreeEau;
        public event Action SortieEau;
        public event Action<int> DegatsChute;
        public float DerniereVitesseImpact { get; private set; }

        CharacterController _cc;
        Vector3 _intention; bool _veutCourir, _monter, _descendre;
        float _tempsDepuisSol = 99f, _tempsDepuisDemandeSaut = 99f;
        bool _sautEnCours, _etaitDansEau;
        Vector3 _impulsion;                            // forces externes accumulees
        readonly Collider[] _zones = new Collider[16];
        // PERF 2026-12-16 : sol détecté une fois par frame dans
        // DetecterMilieu, réutilisé par la pente (PasTerrestre) et la
        // hauteur libre (Update) au lieu de 2 raycasts de plus par
        // acteur et par frame. Cache du composant SurfaceAuSol par
        // collider (le type reste lu en direct : glace dynamique OK).
        bool _solTrouve;
        Vector3 _solNormal;
        Vector3 _solDepuisPosition;
        float _solPointY;
        Collider _colliderSolCache;
        SurfaceAuSol _surfaceCache;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _cc.height = 1.8f; _cc.radius = 0.35f;
            _cc.center = new Vector3(0f, 0.9f, 0f);
            _cc.skinWidth = 0.08f; _cc.stepOffset = 0.38f; _cc.slopeLimit = 45f;
            _cc.minMoveDistance = 0f;
            Endurance = GetComponent<Endurance>() ?? gameObject.AddComponent<Endurance>();
            Oxygene = oxygeneMax;
        }

        /// <summary>Intention du controleur. direction monde, Y ignore, magnitude <= 1.</summary>
        public void DefinirIntention(Vector3 direction, bool courir, bool sautPresse,
                                     bool monter = false, bool descendre = false, bool sautRelache = false)
        {
            direction.y = 0f;
            _intention = direction.sqrMagnitude > 1f ? direction.normalized : direction;
            _veutCourir = courir; _monter = monter; _descendre = descendre;
            if (sautPresse) _tempsDepuisDemandeSaut = 0f;
            // Saut variable : relacher tot = saut plus bas.
            if (sautRelache && _sautEnCours && Velocite.y > 2.5f)
                Velocite = new Vector3(Velocite.x, Velocite.y * 0.45f, Velocite.z);
        }

        /// <summary>Recul, explosion, sort de vent, rebond... (m/s ajoutes a la velocite).</summary>
        public void AppliquerImpulsion(Vector3 impulsion) => _impulsion += impulsion;

        /// <summary>Adapte la capsule a la taille du personnage (gobelin 1,35 m...).</summary>
        public void ConfigurerHauteur(float hauteur)
        {
            _cc.height = hauteur;
            _cc.center = new Vector3(0f, hauteur * 0.5f, 0f);
        }

        public void Teleporter(Vector3 position)
        {
            _cc.enabled = false; transform.position = position; _cc.enabled = true;
            Velocite = Vector3.zero; _impulsion = Vector3.zero;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _tempsDepuisSol += dt; _tempsDepuisDemandeSaut += dt;

            DetecterMilieu(out ZoneSurface zoneEau, out Vector3 vent);
            VentActuel = vent;

            bool nage = ProfondeurEau >= profondeurNage;
            if (nage) PasNage(dt, zoneEau, vent);
            else PasTerrestre(dt, vent);

            // Impulsions externes (recul...) : appliquees une fois, l'elan reste.
            if (_impulsion.sqrMagnitude > 0.0001f) { Velocite += _impulsion; _impulsion = Vector3.zero; }

            float vyAvant = Velocite.y;
            CollisionFlags flags = _cc.Move(Velocite * dt);
            bool toucheSol = (flags & CollisionFlags.Below) != 0 || _cc.isGrounded;
            if ((flags & CollisionFlags.Above) != 0 && Velocite.y > 0f)
                Velocite = new Vector3(Velocite.x, 0f, Velocite.z); // plafond

            if (!nage)
            {
                if (toucheSol)
                {
                    if (_tempsDepuisSol > 0.08f && vyAvant < -3f)
                    {
                        DerniereVitesseImpact = -vyAvant;
                        Atterrissage?.Invoke();
                        if (-vyAvant > seuilDegatsChute)
                            DegatsChute?.Invoke(Mathf.RoundToInt((-vyAvant - seuilDegatsChute) * 2.2f));
                    }
                    _tempsDepuisSol = 0f; _sautEnCours = false;
                    if (Velocite.y < 0f) Velocite = new Vector3(Velocite.x, -2f, Velocite.z); // colle aux pentes
                }
                Etat = ProfondeurEau > 0.12f ? EtatPersonnage.Patauge
                     : toucheSol ? EtatPersonnage.AuSol : EtatPersonnage.EnLAir;
            }

            bool dansEau = ProfondeurEau > 0.12f;
            if (dansEau && !_etaitDansEau) EntreeEau?.Invoke();
            if (!dansEau && _etaitDansEau) SortieEau?.Invoke();
            _etaitDansEau = dansEau;

            // Hauteur libre sous les pieds (ombre de contact, chute...)
            // PERF : réutilise le sol de DetecterMilieu seulement si la
            // position n'a pas bougé depuis la détection (résultat
            // strictement identique) ; sinon raycast long comme avant.
            HauteurAuDessusSol = 0f;
            if (_solTrouve && transform.position == _solDepuisPosition
                && _solPointY <= transform.position.y + 0.3f)
                HauteurAuDessusSol = Mathf.Max(
                    0f, transform.position.y - _solPointY);
            else if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down,
                                out RaycastHit hit, 30f, ~0, QueryTriggerInteraction.Ignore))
                HauteurAuDessusSol = Mathf.Max(0f, transform.position.y - hit.point.y);
        }

        // ------------------------------------------------------------------
        void PasTerrestre(float dt, Vector3 vent)
        {
            var props = Proprietes;
            bool auSol = _tempsDepuisSol <= coyoteTime;
            float vitesseMax = (_veutCourir && Endurance.PeutCourir ? vitesseCourse : vitesseMarche)
                               * props.vitesseMaxMult * FacteurVitesseFroid;
            // Course = intention + effort au sol, pas un seuil de
            // vitesse : en boue/sable/neige, la course plafonne sous
            // vitesseMarche*1,05, donc l'ancien test ne consommait
            // jamais d'endurance sur ces surfaces (course gratuite).
            Court = _veutCourir && Endurance.PeutCourir
                    && _intention.sqrMagnitude > 0.01f && auSol;
            if (Court && !Endurance.Consommer(coutCourseParSeconde, dt)) Court = false;

            Vector3 horiz = new Vector3(Velocite.x, 0f, Velocite.z);
            Vector3 voulue = _intention * vitesseMax;
            if (auSol)
            {
                // Friction de la surface : glace = freinage/virages tres lents,
                // boue = on s'enlise. C'est LA difference de ressenti.
                horiz = Vector3.MoveTowards(horiz, voulue, props.acceleration * dt);
                // Pente trop raide : on glisse vers le bas. PERF : sol
                // déjà détecté ce frame (même verticale, même position) ;
                // l'ancien raycast (+0,3 m, portée 0,8 m) touchait le
                // même point quand il est entre -0,5 m et +0,3 m.
                Vector3 normaleSol = Vector3.zero;
                bool solPente = false;
                if (_solTrouve
                    && _solPointY <= transform.position.y + 0.3f
                    && _solPointY >= transform.position.y - 0.5f)
                {
                    normaleSol = _solNormal;
                    solPente = true;
                }
                else if (_solTrouve
                         && _solPointY > transform.position.y + 0.3f
                         && Physics.Raycast(
                             transform.position + Vector3.up * 0.3f,
                             Vector3.down, out RaycastHit hitPente, 0.8f,
                             ~0, QueryTriggerInteraction.Ignore))
                {
                    // Surface mince entre +0,3 et +0,35 m : l'ancien
                    // raycast voyait le sol dessous, on le refait.
                    normaleSol = hitPente.normal;
                    solPente = true;
                }
                if (solPente)
                {
                    float angle = Vector3.Angle(normaleSol, Vector3.up);
                    if (angle > _cc.slopeLimit)
                    {
                        Vector3 descente = Vector3.ProjectOnPlane(Vector3.down, normaleSol).normalized;
                        horiz += descente * (14f * dt);
                    }
                }
            }
            else
            {
                // En l'air : petit controle, mais l'elan (glace, vent, recul) se garde.
                Vector3 delta = voulue - horiz;
                if (delta.magnitude > 0f)
                    horiz += Vector3.ClampMagnitude(delta, accelerationAir * dt);
            }
            // V11 vapeur : la composante VERTICALE du vent
            // (colonnes T1/Z1, eau-sur-lave T3/T4, vent.y = +5)
            // était écrasée ici — horizontale seulement, donc
            // sauter dans la vapeur ne poussait jamais vers le
            // haut. En l'air : accélération verticale plafonnée
            // (montée max ~4,5 m/s, on redescend hors colonne).
            // Au sol : aucune lévitation, il faut sauter dedans.
            Vector3 ventH = new Vector3(vent.x, 0f, vent.z);
            horiz += ventH * (auSol ? 0.55f : 1.6f) * dt;
            float vy = Velocite.y;
            if (!auSol && vent.y != 0f)
                vy = Mathf.Clamp(vy + vent.y * 1.6f * dt,
                                 -28f, 4.5f);
            Velocite = new Vector3(horiz.x, vy, horiz.z);

            // Saut (buffer + coyote + endurance ; boue = extraction difficile)
            if (_tempsDepuisDemandeSaut <= bufferSaut && auSol && !_sautEnCours)
            {
                if (!Endurance.Epuise && Endurance.Depenser(Mathf.Min(coutSautEndurance, Endurance.Valeur)))
                {
                    float h = hauteurSaut * (Surface == TypeSurface.Boue ? 0.55f : 1f);
                    Velocite = new Vector3(Velocite.x, Mathf.Sqrt(2f * -gravite * h), Velocite.z);
                    _sautEnCours = true; _tempsDepuisDemandeSaut = 99f; _tempsDepuisSol = 99f;
                    Saut?.Invoke();
                }
                else _tempsDepuisDemandeSaut = 99f;
            }

            float g = gravite * (Velocite.y < 0f ? multiplicateurChute : 1f);
            Velocite = new Vector3(Velocite.x, Mathf.Max(Velocite.y + g * dt, -28f), Velocite.z);
            Oxygene = Mathf.Min(oxygeneMax, Oxygene + oxygeneParSeconde * 3f * dt);
        }

        // ------------------------------------------------------------------
        void PasNage(float dt, ZoneSurface zoneEau, Vector3 vent)
        {
            Court = false;
            bool rapide = _veutCourir && Endurance.PeutCourir && _intention.sqrMagnitude > 0.01f;
            if (rapide && !Endurance.Consommer(coutNageRapideParSeconde, dt)) rapide = false;
            float vitesseMax = rapide ? vitesseNageRapide : vitesseNage;
            if (Endurance.Epuise) vitesseMax *= 0.7f;

            Vector3 horiz = new Vector3(Velocite.x, 0f, Velocite.z);
            Vector3 voulue = _intention * vitesseMax
                             + (zoneEau != null ? zoneEau.courant : Vector3.zero);
            // Trainee de l'eau : on avance en douceur, on s'arrete en douceur.
            horiz = Vector3.MoveTowards(horiz, voulue, 7f * dt);
            horiz += vent * 0.15f * dt;

            // Flottabilite : ressort amorti vers l'immersion de nage.
            float piedsCibles = NiveauEau - immersionNage - (Endurance.Epuise ? 0.18f : 0f);
            float vy = Velocite.y;
            vy += ((piedsCibles - transform.position.y) * 16f - vy * 4.5f) * dt;
            if (_monter) vy = Mathf.MoveTowards(vy, 2.3f, 10f * dt);       // remonter / tete hors de l'eau
            if (_descendre) vy = Mathf.MoveTowards(vy, -2.3f, 10f * dt);   // plonger
            vy = Mathf.Clamp(vy, -3.2f, 3.2f);
            Velocite = new Vector3(horiz.x, vy, horiz.z);

            // Sortie d'eau : saut pres du bord = bond sur la berge.
            if (_tempsDepuisDemandeSaut <= bufferSaut)
            {
                _tempsDepuisDemandeSaut = 99f;
                Vector3 dir = _intention.sqrMagnitude > 0.01f ? _intention.normalized : transform.forward;
                Velocite = new Vector3(dir.x * 3.4f, 5.6f, dir.z * 3.4f);
                _sautEnCours = true; Saut?.Invoke();
            }

            bool teteSousEau = transform.position.y + 1.65f < NiveauEau;
            Etat = teteSousEau ? EtatPersonnage.SousLEau : EtatPersonnage.Nage;
            Oxygene = teteSousEau
                ? Mathf.Max(0f, Oxygene - oxygeneParSeconde * dt)
                : Mathf.Min(oxygeneMax, Oxygene + oxygeneParSeconde * 3f * dt);
        }

        // ------------------------------------------------------------------
        /// <summary>Surface sous les pieds + zones (eau, feu, vent) qui nous contiennent.</summary>
        void DetecterMilieu(out ZoneSurface zoneEau, out Vector3 vent)
        {
            zoneEau = null; vent = Vector3.zero;
            ProfondeurEau = 0f; NiveauEau = float.NegativeInfinity;

            // Sol solide sous les pieds.
            Surface = TypeSurface.Herbe;
            _solTrouve = false;
            _solDepuisPosition = transform.position;
            if (Physics.Raycast(transform.position + Vector3.up * 0.35f, Vector3.down,
                                out RaycastHit hit, 1.1f, ~0, QueryTriggerInteraction.Ignore))
            {
                _solTrouve = true;
                _solNormal = hit.normal;
                _solPointY = hit.point.y;
                // PERF : composant caché par collider (type lu en
                // direct). Null non caché : une étiquette posée plus
                // tard sur ce sol sera vue dès le frame suivant.
                if (hit.collider != _colliderSolCache
                    || _surfaceCache == null)
                {
                    _colliderSolCache = hit.collider;
                    _surfaceCache =
                        hit.collider.GetComponentInParent<SurfaceAuSol>();
                }
                if (_surfaceCache != null) Surface = _surfaceCache.type;
            }

            // Zones volumes (eau / feu / vent) autour du personnage.
            int n = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up * 0.45f, 0.5f,
                                                  _zones, ~0, QueryTriggerInteraction.Collide);
            ZoneSurface meilleure = null;
            for (int i = 0; i < n; i++)
            {
                var z = _zones[i].GetComponent<ZoneSurface>();
                if (z == null) continue;
                if (z.EstVent) vent += z.vent;
                if (z.EstEau && transform.position.y < z.niveauEau + 0.05f)
                {
                    float prof = z.niveauEau - transform.position.y;
                    if (prof > ProfondeurEau)
                    { ProfondeurEau = prof; NiveauEau = z.niveauEau; zoneEau = z; }
                }
                if (meilleure == null || z.priorite > meilleure.priorite) meilleure = z;
            }
            // La zone la plus prioritaire impose sa surface (feu, eau...),
            // sauf le vent pur qui ne change pas le sol.
            if (meilleure != null && !meilleure.EstVent)
                Surface = ProfondeurEau >= profondeurNage ? TypeSurface.EauProfonde
                        : ProfondeurEau > 0.12f && meilleure.EstEau ? TypeSurface.EauPeuProfonde
                        : meilleure.type;
            else if (ProfondeurEau > 0.12f)
                Surface = ProfondeurEau >= profondeurNage ? TypeSurface.EauProfonde
                                                           : TypeSurface.EauPeuProfonde;
        }
    }
}
