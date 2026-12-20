using System.Collections.Generic;
using UnityEngine;
using Aubelia.Physique;

namespace Aubelia.Fontaine
{
    /// <summary>
    /// Fontaine vivante de la place : l'eau bouge pour de vrai et reagit au personnage.
    ///
    /// - ONDULATIONS SIMULEES : equation d'onde 2D (grille 96x96, pas fixe 60 Hz)
    ///   sur le bassin. Les jets y tombent en continu, les pieds qui pataugent y
    ///   creusent un sillage, et un saut dans le bassin envoie une vraie vague qui
    ///   se propage, rebondit sur la margelle et s'amortit. La hauteur est passee
    ///   au shader Aubelia/EauFontaine (deplacement vertical + pente pour la lumiere).
    /// - ECLABOUSSURES : particules physiques (gravite, trainee, etirement selon la
    ///   vitesse) proportionnelles a la vitesse d'impact reelle du personnage :
    ///   petit plouf en marchant, grosse gerbe en sautant de la margelle.
    /// - JETS : jet central + 4 arcs depuis la vasque haute + 8 jets des bornes,
    ///   gouttelettes qui retombent dans le bassin et y creent les ondulations.
    /// - PHYSIQUE : zone d'eau peu profonde (ZoneSurface) branchee sur le moteur
    ///   physique existant : on patauge (lent, 0,44 m), on peut sauter sur la
    ///   margelle (0,85 m) puis dans l'eau, ressortir en sautant.
    /// - SON SPATIAL : boucle de fontaine 3D (rolloff logarithmique) + eclaboussures
    ///   et pas dans l'eau en one-shots 3D places au point d'impact, volume et
    ///   hauteur selon la force. On entend la fontaine approcher avant de la voir.
    ///
    /// API : Eclabousser(position, force 0..1), Ondulation(position, rayon, amplitude).
    /// Tout personnage avec MoteurPhysiquePersonnage (joueur, PNJ, monstre) interagit
    /// automatiquement ; les Rigidbody aussi.
    /// </summary>
    public class FontaineEau : MonoBehaviour
    {
        [Header("Bassin (m, local)")]
        public float rayonBassin = 2.92f;
        public float niveauEau = 0.62f;        // Y local de la surface
        public float hauteurFond = 0.18f;
        public float hauteurVasque = 3.16f;    // eau de la vasque haute
        public float rayonVasque = 0.96f;

        [Header("Jets")]
        [Range(0f, 2f)] public float debit = 1f;
        // 0,72 m (avant 1,15) : le sommet du jet (~4,66 m) reste dans le
        // cadre au spawn en camera basse, fontaine entiere (cible verrouillee).
        public float hauteurJetCentral = 0.72f;

        [Header("Audio spatial")]
        public AudioClip boucleFontaine;
        public AudioClip[] eclaboussures;
        public AudioClip[] pasDansEau;
        [Range(0f, 1f)] public float volumeBoucle = 0.75f;
        public float porteeSon = 30f;

        [Header("Rendu (assignes par le constructeur)")]
        public Material materiauEauBassin;
        public Material materiauEauVasque;

        // --- Simulation d'ondes ---
        const int G = 96;                      // grille 96x96 sur 2*rayonSim
        float _rayonSim;
        float[] _h, _hPrev, _hNext;
        Texture2D _texOndulations;
        float _accuSim;
        const float PasSim = 1f / 60f;

        ParticleSystem _jets, _gerbe, _brume;
        readonly List<AudioSource> _voix = new List<AudioSource>();
        int _voixSuivante;
        readonly Dictionary<Transform, EtatCorps> _corps = new Dictionary<Transform, EtatCorps>();
        float _timerScan, _timerJetsOnde;

        class EtatCorps
        {
            public MoteurPhysiquePersonnage moteur;
            public Rigidbody rb;
            public float yPrecedent;
            public bool dansEau;
            public float distancePas;          // pour les pas patauges
            public Vector3 posPrecedente;
        }

        Vector3 Centre => transform.position;
        public float NiveauEauMonde => transform.position.y + niveauEau;

        void Awake()
        {
            // Racine à l'échelle référence (0,62) : toutes les dimensions
            // locales passent en mètres monde pour jets/ondes/zone.
            float e = Mathf.Max(0.01f, transform.lossyScale.x);
            rayonBassin *= e; niveauEau *= e; hauteurFond *= e;
            hauteurVasque *= e; rayonVasque *= e; hauteurJetCentral *= e;
            _rayonSim = rayonBassin + 0.18f;
            _h = new float[G * G]; _hPrev = new float[G * G]; _hNext = new float[G * G];
            _texOndulations = new Texture2D(G, G, TextureFormat.RFloat, false)
            { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            if (materiauEauBassin != null)
            {
                materiauEauBassin.SetTexture("_Ondulations", _texOndulations);
                materiauEauBassin.SetVector("_CentreMonde",
                    new Vector4(Centre.x, Centre.z, _rayonSim, 0f));
                materiauEauBassin.SetFloat("_RayonBassin", rayonBassin);
            }
            if (materiauEauVasque != null)
            {
                materiauEauVasque.SetVector("_CentreMonde",
                    new Vector4(Centre.x, Centre.z, _rayonSim, 0f));
                materiauEauVasque.SetFloat("_RayonBassin", rayonVasque);
            }
            ConstruireParticules();
            ConstruireAudio();
            // Zone physique : patauge branchee sur le moteur existant.
            var zone = ZoneSurface.Creer("ZoneEauFontaine", TypeSurface.EauPeuProfonde,
                Centre + Vector3.up * ((niveauEau + hauteurFond) * 0.5f),
                new Vector3(rayonBassin * 1.72f, niveauEau - hauteurFond + 0.3f, rayonBassin * 1.72f),
                niveauEau: NiveauEauMonde);
            zone.transform.SetParent(transform, true);
        }

        // ============================================================ API
        /// <summary>Grosse eclaboussure + vague, force 0..1 (1 = saut de la margelle).</summary>
        public void Eclabousser(Vector3 positionMonde, float force)
        {
            force = Mathf.Clamp01(force);
            var p = new Vector3(positionMonde.x, NiveauEauMonde, positionMonde.z);
            Ondulation(p, 0.55f + force * 0.5f, -(0.7f + force * 1.8f)); // creux puis rebond
            AnneauEcume(p, force);
            int gouttes = Mathf.RoundToInt(50 + force * 420);
            var emit = new ParticleSystem.EmitParams
                { startColor = new Color(0.88f, 0.97f, 1f, 0.95f) };
            for (int i = 0; i < gouttes; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                float rayon = Random.value * (0.16f + force * 0.30f);
                float vitesseSortie = (1.6f + force * 3.6f) * Random.Range(0.45f, 1.15f);
                float inclinaison = Random.Range(0.12f, 0.62f) * (0.5f + force); // couronne
                emit.position = p + new Vector3(Mathf.Cos(a) * rayon, 0.02f, Mathf.Sin(a) * rayon);
                emit.velocity = new Vector3(Mathf.Cos(a) * inclinaison, 1f, Mathf.Sin(a) * inclinaison)
                                .normalized * vitesseSortie;
                emit.startSize = Random.Range(0.025f, 0.075f) * (0.7f + force * 0.7f);
                emit.startLifetime = Random.Range(0.55f, 1.05f);
                _gerbe.Emit(emit, 1);
            }
            // Brume fine au point d'impact
            emit.startColor = new Color(0.95f, 0.99f, 1f, 0.16f);
            emit.velocity = Vector3.up * (0.35f + force * 0.5f);
            emit.position = p + Vector3.up * 0.08f;
            emit.startSize = 0.5f + force * 0.9f;
            emit.startLifetime = 0.7f;
            _brume.Emit(emit, Mathf.RoundToInt(3 + force * 9));
            JouerOneShot(eclaboussures, p, 0.25f + force * 0.75f,
                Random.Range(0.92f, 1.05f) - force * 0.12f);
        }

        /// <summary>Impulsion d'onde a un point (amplitude signee, rayon en m).</summary>
        public void Ondulation(Vector3 positionMonde, float rayon, float amplitude)
        {
            float pas = 2f * _rayonSim / G;
            int cx = Mathf.RoundToInt(((positionMonde.x - Centre.x) / _rayonSim * 0.5f + 0.5f) * G);
            int cz = Mathf.RoundToInt(((positionMonde.z - Centre.z) / _rayonSim * 0.5f + 0.5f) * G);
            int r = Mathf.Max(1, Mathf.RoundToInt(rayon / pas));
            for (int z = cz - r; z <= cz + r; z++)
            for (int x = cx - r; x <= cx + r; x++)
            {
                if (x < 1 || z < 1 || x >= G - 1 || z >= G - 1) continue;
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz)) / r;
                if (d > 1f) continue;
                _h[z * G + x] += amplitude * (Mathf.Cos(d * Mathf.PI) * 0.5f + 0.5f);
            }
        }

        // ============================================================ Boucle
        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            _accuSim += Mathf.Min(dt, 0.1f);
            while (_accuSim >= PasSim) { PasOndes(); _accuSim -= PasSim; }
            EnvoyerTextureOndes();
            ImpactsDesJets(dt);
            AnimerAnneaux(dt);
            _timerScan -= dt;
            if (_timerScan <= 0f) { _timerScan = 0.5f; ScannerCorps(); }
            SuivreCorps(dt);
        }

        void PasOndes()
        {
            // Equation d'onde discrete : h' = (moyenne voisins)*2 - h_precedent, amorti.
            // Bord circulaire = margelle : reflexion (la vague rebondit, comme en vrai).
            float pas = 2f * _rayonSim / G;
            for (int z = 1; z < G - 1; z++)
            for (int x = 1; x < G - 1; x++)
            {
                int i = z * G + x;
                float wx = (x / (float)G - 0.5f) * 2f * _rayonSim;
                float wz = (z / (float)G - 0.5f) * 2f * _rayonSim;
                if (wx * wx + wz * wz > rayonBassin * rayonBassin) { _hNext[i] = 0f; continue; }
                float moy = (_h[i - 1] + _h[i + 1] + _h[i - G] + _h[i + G]) * 0.25f;
                _hNext[i] = (moy * 2f - _hPrev[i]) * 0.996f;   // amortissement doux
            }
            var tmp = _hPrev; _hPrev = _h; _h = _hNext; _hNext = tmp;
        }

        void EnvoyerTextureOndes()
        {
            var data = _texOndulations.GetRawTextureData<float>();
            for (int i = 0; i < G * G; i++) data[i] = _h[i];
            _texOndulations.Apply(false);
        }

        void ImpactsDesJets(float dt)
        {
            // Les arcs de la vasque et les bornes tombent dans le bassin : micro-ondes.
            _timerJetsOnde -= dt;
            if (_timerJetsOnde > 0f || debit <= 0f) return;
            _timerJetsOnde = 0.09f;
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                var p = Centre + new Vector3(Mathf.Cos(a) * 2.05f, niveauEau, Mathf.Sin(a) * 2.05f);
                Ondulation(p + Random.insideUnitSphere * 0.12f, 0.22f, -0.10f * debit);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.PI / 8f + i * Mathf.PI * 0.25f;
                var p = Centre + new Vector3(Mathf.Cos(a) * 2.62f, niveauEau, Mathf.Sin(a) * 2.62f);
                Ondulation(p + Random.insideUnitSphere * 0.08f, 0.16f, -0.06f * debit);
            }
        }

        // ============================================================ Personnages
        void ScannerCorps()
        {
            foreach (var m in FindObjectsByType<MoteurPhysiquePersonnage>(FindObjectsSortMode.None))
                if (!_corps.ContainsKey(m.transform))
                    _corps[m.transform] = new EtatCorps { moteur = m, yPrecedent = m.transform.position.y,
                        posPrecedente = m.transform.position };
            foreach (var rb in FindObjectsByType<Rigidbody>(FindObjectsSortMode.None))
                if (!_corps.ContainsKey(rb.transform) && rb.GetComponent<MoteurPhysiquePersonnage>() == null)
                    _corps[rb.transform] = new EtatCorps { rb = rb, yPrecedent = rb.position.y,
                        posPrecedente = rb.position };
        }

        void SuivreCorps(float dt)
        {
            var aRetirer = new List<Transform>();
            foreach (var kv in _corps)
            {
                var tr = kv.Key; var etat = kv.Value;
                if (tr == null) { aRetirer.Add(tr); continue; }
                Vector3 pos = tr.position;
                Vector3 local = pos - Centre;
                float distCentre = new Vector2(local.x, local.z).magnitude;
                bool dansBassin = distCentre < rayonBassin - 0.05f && distCentre > 1.02f; // hors piedestal
                float piedsY = pos.y;
                bool toucheEau = dansBassin && piedsY < NiveauEauMonde + 0.04f
                                 && piedsY > transform.position.y + hauteurFond - 0.25f;
                float vitesseY = etat.moteur != null ? etat.moteur.Velocite.y
                                 : etat.rb != null ? etat.rb.linearVelocity.y
                                 : (piedsY - etat.yPrecedent) / Mathf.Max(dt, 0.001f);
                float vitesseH = etat.moteur != null ? etat.moteur.VitesseHorizontale
                                 : new Vector2(pos.x - etat.posPrecedente.x,
                                               pos.z - etat.posPrecedente.z).magnitude / Mathf.Max(dt, 0.001f);

                if (toucheEau && !etat.dansEau)
                {
                    // Entree dans l'eau : force = vitesse d'impact reelle.
                    float force = Mathf.Clamp01(Mathf.Abs(Mathf.Min(vitesseY, 0f)) / 6.5f
                                                + vitesseH / 14f + 0.12f);
                    Eclabousser(pos, force);
                }
                else if (!toucheEau && etat.dansEau && vitesseY > 1.2f)
                {
                    Eclabousser(pos, Mathf.Clamp01(vitesseY / 9f)); // sortie en sautant
                }
                else if (toucheEau)
                {
                    // Patauge : sillage continu + pas sonores tous les ~0,65 m.
                    if (vitesseH > 0.35f)
                    {
                        Ondulation(pos, 0.34f,
                            -Mathf.Min(0.16f, vitesseH * 0.035f) * dt * 24f); // independant du framerate
                        etat.distancePas += vitesseH * dt;
                        if (etat.distancePas > 0.65f)
                        {
                            etat.distancePas = 0f;
                            var p = new Vector3(pos.x, NiveauEauMonde, pos.z);
                            Ondulation(p, 0.42f, -0.20f);
                            PetitPlouf(p, Mathf.Clamp01(vitesseH / 5f));
                            JouerOneShot(pasDansEau, p, 0.35f + vitesseH * 0.08f,
                                Random.Range(0.94f, 1.06f));
                        }
                    }
                }
                etat.dansEau = toucheEau;
                etat.yPrecedent = piedsY;
                etat.posPrecedente = pos;
            }
            foreach (var t in aRetirer) _corps.Remove(t);
        }

        // Anneaux d'ecume plats qui s'etendent a la surface apres un
        // impact (saut dedans, sortie, gros plouf) : la reaction de
        // l'eau se lit au sol, pas seulement en gouttelettes. Image
        // mousse_eau existante sur quad plat, code = pose/animation.
        readonly List<Transform> _anneaux = new List<Transform>();
        readonly List<float> _anneauxAge = new List<float>();
        readonly List<float> _anneauxForce = new List<float>();

        void AnneauEcume(Vector3 p, float force)
        {
            if (force < 0.18f) return;
            Transform anneau = null;
            for (int i = 0; i < _anneaux.Count; i++)
                if (!_anneaux[i].gameObject.activeSelf) { anneau = _anneaux[i]; _anneauxAge[i] = 0f; _anneauxForce[i] = force; break; }
            if (anneau == null)
            {
                if (_anneaux.Count >= 6) return;
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(go.GetComponent<Collider>());
                go.name = "Anneau ecume (impact)";
                go.transform.SetParent(transform, false);
                var rend = go.GetComponent<MeshRenderer>();
                var mat = new Material(Shader.Find(
                    "Universal Render Pipeline/Particles/Unlit"));
                var tex = Resources.Load<Texture2D>("AubeliaFontaine/mousse");
                if (tex != null) mat.SetTexture("_BaseMap", tex);
                mat.SetColor("_BaseColor", new Color(0.97f, 0.99f, 1f, 0.55f));
                mat.SetFloat("_Surface", 1f);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                rend.material = mat;
                rend.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
                anneau = go.transform;
                _anneaux.Add(anneau); _anneauxAge.Add(0f);
                _anneauxForce.Add(force);
            }
            anneau.gameObject.SetActive(true);
            anneau.position = p + Vector3.up * 0.03f;
            anneau.rotation = Quaternion.Euler(90f, 0f, 0f);
            anneau.localScale = Vector3.one * 0.5f;
        }

        void AnimerAnneaux(float dt)
        {
            for (int i = 0; i < _anneaux.Count; i++)
            {
                if (!_anneaux[i].gameObject.activeSelf) continue;
                _anneauxAge[i] += dt;
                float t = _anneauxAge[i] / 1.15f;
                if (t >= 1f) { _anneaux[i].gameObject.SetActive(false); continue; }
                float rayon = Mathf.Lerp(0.5f, 1.6f + _anneauxForce[i] * 1.7f,
                                         1f - (1f - t) * (1f - t));
                _anneaux[i].localScale = new Vector3(rayon, rayon, 1f);
                var mat = _anneaux[i].GetComponent<MeshRenderer>().material;
                var c = mat.GetColor("_BaseColor");
                c.a = 0.55f * (1f - t);
                mat.SetColor("_BaseColor", c);
            }
        }

        void PetitPlouf(Vector3 p, float force)
        {
            var emit = new ParticleSystem.EmitParams
                { startColor = new Color(0.88f, 0.97f, 1f, 0.95f) };
            int n = Mathf.RoundToInt(10 + force * 36);
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                emit.position = p + new Vector3(Mathf.Cos(a) * 0.14f, 0.02f, Mathf.Sin(a) * 0.14f);
                emit.velocity = new Vector3(Mathf.Cos(a) * Random.Range(0.2f, 0.8f),
                    Random.Range(0.9f, 1.9f) * (0.6f + force), Mathf.Sin(a) * Random.Range(0.2f, 0.8f));
                emit.startSize = Random.Range(0.02f, 0.05f);
                emit.startLifetime = Random.Range(0.4f, 0.7f);
                _gerbe.Emit(emit, 1);
            }
        }

        // ============================================================ Particules
        void ConstruireParticules()
        {
            var goutte = Resources.Load<Texture2D>("AubeliaFontaine/goutte");
            _jets = NouveauSysteme("JetsFontaine", goutte, 2600, 0.045f,
                new Color(0.86f, 0.96f, 1f, 0.92f), stretch: 2.6f);
            _gerbe = NouveauSysteme("Eclaboussures", goutte, 1600, 0.05f,
                new Color(0.88f, 0.97f, 1f, 0.95f), stretch: 2.2f);
            var mousse = Resources.Load<Texture2D>("AubeliaFontaine/mousse");
            _brume = NouveauSysteme("BrumeImpact", mousse, 220, 0.7f,
                new Color(0.95f, 0.99f, 1f, 0.16f), stretch: 1f);
            var main = _brume.main; main.gravityModifier = -0.04f;   // la brume flotte
            var over = _brume.colorOverLifetime; over.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0.16f, 0f), new GradientAlphaKey(0f, 1f) });
            over.color = grad;
            if (debit > 0f) StartCoroutine(BoucleJets());
        }

        ParticleSystem NouveauSysteme(string nom, Texture2D tex, int max, float taille,
                                      Color couleur, float stretch)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.maxParticles = max;
            main.startSize = taille;
            main.startColor = couleur;
            main.gravityModifier = 1f;                 // vraie gravite -9,81
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            var emission = ps.emission; emission.enabled = false;  // emission manuelle
            var shape = ps.shape; shape.enabled = false;
            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = stretch > 1f ? ParticleSystemRenderMode.Stretch
                                           : ParticleSystemRenderMode.Billboard;
            rend.lengthScale = stretch;
            rend.velocityScale = 0.06f;
            var mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetFloat("_Surface", 1f);              // transparent
            mat.SetFloat("_Blend", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            rend.material = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        System.Collections.IEnumerator BoucleJets()
        {
            // Emission continue calculee : trajectoires balistiques reelles
            // (vitesse initiale choisie pour retomber exactement dans le bassin).
            var emit = new ParticleSystem.EmitParams
                { startColor = new Color(0.82f, 0.94f, 1f, 0.85f) };
            float accuCentral = 0f, accuArcs = 0f, accuBornes = 0f;
            while (true)
            {
                float dt = Time.deltaTime;
                // Jet central : monte de la vasque, retombe dedans
                accuCentral += dt * 320f * debit;
                while (accuCentral >= 1f)
                {
                    accuCentral -= 1f;
                    float a = Random.value * Mathf.PI * 2f;
                    float v = Mathf.Sqrt(2f * 9.81f * hauteurJetCentral) * Random.Range(0.9f, 1.05f);
                    emit.position = Centre + new Vector3(Mathf.Cos(a) * 0.05f,
                        hauteurVasque + hauteurJetCentral * 0.6f, Mathf.Sin(a) * 0.05f);
                    emit.velocity = new Vector3(Mathf.Cos(a) * Random.Range(0.05f, 0.30f), v,
                        Mathf.Sin(a) * Random.Range(0.05f, 0.30f));
                    emit.startSize = Random.Range(0.04f, 0.075f);
                    emit.startLifetime = 0.95f;
                    _jets.Emit(emit, 1);
                }
                // 4 arcs vasque -> bassin (portee 2,05 m, chute 2,54 m)
                accuArcs += dt * 4f * 140f * debit;
                while (accuArcs >= 1f)
                {
                    accuArcs -= 1f;
                    int i = Random.Range(0, 4);
                    float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f + Random.Range(-0.03f, 0.03f);
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    emit.position = Centre + dir * (rayonVasque - 0.04f)
                                    + Vector3.up * (hauteurVasque + 0.06f);
                    // v horizontale pour porter de 0,92 a 2,05 m pendant la chute
                    float chute = hauteurVasque + 0.06f - niveauEau;
                    float temps = Mathf.Sqrt(2f * chute / 9.81f);
                    emit.velocity = dir * ((rayonBassin * 0.70f - rayonVasque) / temps)
                                    + Vector3.up * Random.Range(-0.05f, 0.25f);
                    emit.startSize = Random.Range(0.036f, 0.068f);
                    emit.startLifetime = temps + 0.05f;
                    _jets.Emit(emit, 1);
                }
                // 8 jets des bornes bronze : petit jet vertical qui retombe pres du bord
                accuBornes += dt * 8f * 52f * debit;
                while (accuBornes >= 1f)
                {
                    accuBornes -= 1f;
                    int i = Random.Range(0, 8);
                    float a = Mathf.PI / 8f + i * Mathf.PI * 0.25f;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    emit.position = Centre + dir * (rayonBassin * 0.95f) + Vector3.up * (hauteurVasque * 0.45f); // bouche de la borne
                    emit.velocity = -dir * Random.Range(0.10f, 0.22f)
                                    + Vector3.up * Random.Range(1.15f, 1.45f);
                    emit.startSize = Random.Range(0.03f, 0.052f);
                    emit.startLifetime = 0.85f;
                    _jets.Emit(emit, 1);
                }
                yield return null;
            }
        }

        // ============================================================ Audio
        // Clips synthetises interdits (regle Dave : sons reels
        // seulement). Une scene construite avant le remplacement
        // peut encore les serialiser : ils ne jouent jamais, la
        // boucle/one-shots restent silencieux et le disent.
        // FontaineT1 rebranche les clips reels avant cet Awake
        // dans les scenes integrees.
        static bool ClipSynthetiseInterdit(AudioClip clip)
            => clip != null && (clip.name == "fontaine_boucle"
                || clip.name.StartsWith("eclaboussure_")
                || clip.name.StartsWith("patauge_"));

        void ConstruireAudio()
        {
            if (ClipSynthetiseInterdit(boucleFontaine))
            {
                Debug.LogWarning("[Fontaine] Boucle synthetisee interdite " +
                    "encore serialisee (" + boucleFontaine.name +
                    ") : silence assume, rebrancher amb_fontaine reel.");
                boucleFontaine = null;
            }
            var boucle = gameObject.AddComponent<AudioSource>();
            boucle.clip = boucleFontaine;
            boucle.loop = true; boucle.playOnAwake = false;
            boucle.spatialBlend = 1f;                              // 100 % 3D
            boucle.rolloffMode = AudioRolloffMode.Logarithmic;
            boucle.minDistance = 3.2f; boucle.maxDistance = porteeSon;
            boucle.volume = volumeBoucle; boucle.dopplerLevel = 0f;
            boucle.spread = 70f;
            if (boucleFontaine != null) boucle.Play();
            for (int i = 0; i < 6; i++)
            {
                var go = new GameObject("VoixEclaboussure" + i);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false; src.spatialBlend = 1f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.minDistance = 1.6f; src.maxDistance = porteeSon * 0.8f;
                src.dopplerLevel = 0f; src.spread = 40f;
                _voix.Add(src);
            }
        }

        void JouerOneShot(AudioClip[] clips, Vector3 position, float volume, float pitch)
        {
            if (clips == null || clips.Length == 0 || _voix.Count == 0) return;
            var clip = clips[Random.Range(0, clips.Length)];
            if (clip == null || ClipSynthetiseInterdit(clip)) return;
            var src = _voix[_voixSuivante]; _voixSuivante = (_voixSuivante + 1) % _voix.Count;
            src.transform.position = position;
            src.clip = clip;
            src.volume = Mathf.Clamp01(volume);
            src.pitch = pitch;
            src.Play();
        }
    }
}
