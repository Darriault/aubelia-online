using System;
using UnityEngine;

namespace Aubelia.Physique
{
    /// <summary>
    /// Reactions elementaires du personnage, pilotees par le moteur physique :
    /// - FEU : degats pendant qu'on est dedans + brulure qui persiste 3 s
    ///   apres en etre sorti (flammes sur le personnage). L'eau eteint tout.
    /// - LAVE : gros degats + rebond reflexe hors de la lave.
    /// - GLACE : froid qui s'installe (ralentissement leger), degel pres du feu.
    /// - EAU : mouille (eteint le feu, protege un moment), eclaboussures.
    /// - BOUE / course / atterrissage : eclaboussures et poussiere aux pieds.
    /// Les degats sortent par l'evenement Degats : le controleur decide
    /// (PV du joueur, PV du monstre...) — marche pour tous les personnages.
    /// </summary>
    [RequireComponent(typeof(MoteurPhysiquePersonnage))]
    public class EffetsElementaires : MonoBehaviour
    {
        public event Action<int, string> Degats;   // montant, source ("feu", "lave", "noyade")

        public bool Brule => _brulureRestante > 0f;
        public bool Mouille => _mouilleRestante > 0f;
        public float Froid { get; private set; }   // 0..1, engourdissement sur la glace

        MoteurPhysiquePersonnage _moteur;
        float _brulureRestante, _mouilleRestante, _tickDegats, _tickNoyade, _rebondLaveCd;
        ParticleSystem _flammes, _eclaboussures, _poussiere, _givre;
        Material _matEclaboussures; // PERF 2026-12-16 : pas de GetComponent+.material/frame
        float _distanceDepuisEclaboussure;
        Vector3 _dernierePosition;

        void Awake()
        {
            _moteur = GetComponent<MoteurPhysiquePersonnage>();
            _flammes = CreerEmetteur("FlammesBrulure", new Color(1f, 0.45f, 0.12f, 0.9f),
                                     0.16f, 1.6f, 0.45f, Vector3.up * 0.7f);
            _eclaboussures = CreerEmetteur("Eclaboussures", new Color(0.65f, 0.85f, 0.95f, 0.85f),
                                           0.09f, -6f, 0.5f, Vector3.up * 0.15f);
            _poussiere = CreerEmetteur("Poussiere", new Color(0.85f, 0.78f, 0.62f, 0.45f),
                                       0.15f, 0.4f, 0.7f, Vector3.up * 0.08f);
            _givre = CreerEmetteur("GivreGlace", new Color(0.85f, 0.95f, 1f, 0.8f),
                                   0.07f, -2f, 0.4f, Vector3.up * 0.1f);
            _dernierePosition = transform.position;
            _moteur.Atterrissage += () =>
            {
                if (_moteur.DerniereVitesseImpact > 4f)
                    Emettre(_poussiere, 10 + (int)_moteur.DerniereVitesseImpact, 1.6f);
            };
            _moteur.EntreeEau += () => { Eteindre(); Emettre(_eclaboussures, 16, 2.2f); };
            _moteur.SortieEau += () => Emettre(_eclaboussures, 10, 1.6f);
        }

        public void Eteindre() => _brulureRestante = 0f;

        void Update()
        {
            float dt = Time.deltaTime;
            var surface = _moteur.Surface;
            bool dansFeu = surface == TypeSurface.Feu && _moteur.AuSol;
            bool dansLave = surface == TypeSurface.Lave && _moteur.AuSol;

            if (_moteur.DansEau) { _mouilleRestante = 4f; Eteindre(); }
            else _mouilleRestante = Mathf.Max(0f, _mouilleRestante - dt);

            // --- Feu / lave : degats par ticks de 0,5 s ---
            _rebondLaveCd -= dt;
            if (dansFeu || dansLave)
            {
                _brulureRestante = 3f; // persiste apres la sortie
                _tickDegats += dt;
                if (_tickDegats >= 0.5f)
                {
                    _tickDegats = 0f;
                    float dps = Surfaces.De(surface).degatsParSeconde;
                    Degats?.Invoke(Mathf.Max(1, Mathf.RoundToInt(dps * 0.5f)),
                                   dansLave ? "lave" : "feu");
                }
                if (dansLave && _rebondLaveCd <= 0f)
                {
                    // Reflexe : on bondit hors de la lave, en arriere.
                    _rebondLaveCd = 0.9f;
                    Vector3 recul = -new Vector3(_moteur.Velocite.x, 0f, _moteur.Velocite.z);
                    recul = recul.sqrMagnitude > 0.1f ? recul.normalized : -transform.forward;
                    _moteur.AppliquerImpulsion(recul * 3.2f + Vector3.up * 6.2f);
                }
            }
            else if (Brule && !Mouille)
            {
                _brulureRestante -= dt;
                _tickDegats += dt;
                if (_tickDegats >= 0.5f)
                { _tickDegats = 0f; Degats?.Invoke(2, "brulure"); } // 4 PV/s residuels
            }
            else _tickDegats = 0f;

            // --- Froid de la glace / degel ---
            if (surface == TypeSurface.Glace && _moteur.AuSol)
                Froid = Mathf.Min(1f, Froid + dt / 6f);
            else
                Froid = Mathf.Max(0f, Froid - dt / (dansFeu || Brule ? 1.2f : 4f));
            // Engourdi : la marche/course perd jusqu'a 18 % (jamais la
            // nage). Facteur posé sur le moteur, jamais d'écrasement des
            // vitesses de base : l'ancien code capturait les vitesses en
            // Awake puis les réécrivait chaque frame, ce qui annulait
            // les vitesses des définitions posées par Initialiser
            // (monstres T1/T2 tous à 4,2/6,8 m/s). Corrigé 2026-12-16.
            _moteur.FacteurVitesseFroid = 1f - 0.18f * Froid;

            // --- Noyade : oxygene vide sous l'eau ---
            if (_moteur.Etat == EtatPersonnage.SousLEau && _moteur.Oxygene <= 0f)
            {
                _tickNoyade += dt;
                if (_tickNoyade >= 1f) { _tickNoyade = 0f; Degats?.Invoke(5, "noyade"); }
            }
            else _tickNoyade = 0f;

            // --- Particules de deplacement ---
            float dist = Vector3.Distance(transform.position, _dernierePosition);
            _dernierePosition = transform.position;
            _distanceDepuisEclaboussure += dist;
            float pas = _moteur.Court ? 1.5f : 1.05f;
            if (_distanceDepuisEclaboussure >= pas && _moteur.VitesseHorizontale > 0.6f)
            {
                _distanceDepuisEclaboussure = 0f;
                if (_moteur.DansEau) Emettre(_eclaboussures, 7, 1.4f);
                else if (surface == TypeSurface.Boue)
                { MatEclaboussures().color =
                      new Color(0.62f, 0.48f, 0.32f, 1f); Emettre(_eclaboussures, 6, 1.1f); }
                else if (surface == TypeSurface.Glace && _moteur.Glisse) Emettre(_givre, 8, 1.8f);
                else if (_moteur.AuSol && _moteur.Court) Emettre(_poussiere, 4, 0.9f);
            }
            if (_moteur.DansEau)
                MatEclaboussures().color =
                    Color.white; // teinte portee par startColor, pas doublee

            // Flammes tant que ca brule (jamais sous l'eau).
            var emission = _flammes.emission;
            emission.enabled = Brule && !_moteur.DansEau;
            if (emission.enabled) emission.rateOverTime = dansFeu || dansLave ? 46f : 26f;
        }

        Material MatEclaboussures()
        {
            if (_matEclaboussures == null)
                _matEclaboussures = _eclaboussures
                    .GetComponent<ParticleSystemRenderer>().material;
            return _matEclaboussures;
        }

        // ------------------------------------------------------------------
        ParticleSystem CreerEmetteur(string nom, Color couleur, float taille,
                                     float gravite, float dureeVie, Vector3 offset)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = offset;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = dureeVie; main.startSize = taille;
            main.startSpeed = 0f; main.gravityModifier = gravite / 9.81f;
            main.startColor = couleur; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 220;
            var emission = ps.emission; emission.rateOverTime = 0f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 0.28f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                         ?? Shader.Find("Sprites/Default");
            // Texture douce + surface TRANSPARENTE obligatoire (nuit2
            // iteration2, blocs beiges foret01/crypte07 malgre
            // particule_douce) : URP Particles/Unlit nait opaque
            // (_Surface 0), l'alpha de la texture et du fondu etait
            // ignoree -> carres pleins. Meme recette prouvee que
            // FontaineEau.NouveauSysteme. Base blanche : la teinte vient
            // de startColor, sinon couleur x couleur assombrit/double
            // l'alpha.
            var mat = new Material(shader) { color = Color.white };
            var doux = Resources.Load<Sprite>("AubeliaPerso/fx/particule_douce");
            if (doux) mat.SetTexture("_BaseMap", doux.texture);
            mat.SetFloat("_Surface", 1f);   // transparent
            mat.SetFloat("_Blend", 0f);     // alpha blend
            mat.SetInt("_SrcBlend",
                (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend",
                (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue =
                (int)UnityEngine.Rendering.RenderQueue.Transparent;
            renderer.material = mat;
            var fondu = ps.colorOverLifetime; fondu.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f),
                        new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f),
                        new GradientAlphaKey(1f, 0.18f),
                        new GradientAlphaKey(0f, 1f) });
            fondu.color = grad;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        static void Emettre(ParticleSystem ps, int nombre, float vitesse)
        {
            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < nombre; i++)
            {
                Vector2 r = UnityEngine.Random.insideUnitCircle;
                p.velocity = new Vector3(r.x, UnityEngine.Random.Range(0.7f, 1.5f), r.y) * vitesse;
                ps.Emit(p, 1);
            }
        }
    }
}
