// Aubelia Online — eau animee runtime (2026-12-16, local ; ripples
// de contact etendus le meme jour, voir Docs/eau-ripples-20261216.md).
//
// Corrige le defaut vu par Dave : la cascade au bout de la riviere etait
// une image figee. Les materiaux URP Lit de la chute, de la riviere, de
// l'ecume et de la brume ne defilaient pas du tout (aucun offset anime,
// aucune particule au pied). Ce composant se branche tout seul a chaque
// scene chargee, donc les scenes deja construites sur le PC en profitent
// sans rebuild :
// - chute : les couches d'image defilent vers le bas a des vitesses
//   differentes (parallaxe), leger balancement lateral ;
// - pied de chute : gerbe + brume en particules physiques (gravite
//   reelle), enfants du rideau pour que la vanne les masque aussi ;
// - riviere/ruisseau : surface et normale defilent dans le sens du
//   courant (UV v = longueur), ecume de rive plus rapide ;
// - ecume/brume de bassin : derive lente, pulsation douce ;
// - contact physique : tout personnage (MoteurPhysiquePersonnage) ou
//   Rigidbody qui entre, patauge, nage ou tombe dans une ZoneSurface
//   d'eau leve eclaboussures + anneaux concentriques qui s'elargissent
//   et s'estompent + plaques d'ecume derivant avec le courant, le tout
//   proportionnel a sa vitesse reelle (sillage en nage/patauge, onde
//   douce a l'arret, tonneau qui flotte et ballotte compris).
// - fontaine : FontaineEau garde son onde 2D + gerbe + son (aucun
//   doublon de gouttes ici) ; on ajoute seulement les anneaux de
//   contact, plafonnes au rayon libre du bassin pour ne jamais
//   traverser la margelle ni le piedestal.
// - pied de cascade : anneaux + ecume derivante periodiques la ou la
//   chute frappe le bassin, en plus de la gerbe/brume existantes.
// - ruisseau des Abords T1 (pont de Noe, capture Dave 2026-12-17) :
//   auto-reparation a l'ouverture de scene. Cause mesuree dans la
//   scene PC : eau tri -30, mais chemin/berge/lit tri 0 (le builder
//   ne posait le tri que si renderQueue >= 3000 ; berge 2998, lit
//   2999, chemin 2997) donc dessines APRES l'eau, sans ZWrite, ils
//   la recouvraient entierement malgre sa hauteur au-dessus du lit.
//   Tri impose chemin -33 < berge -32 < lit -31 < eau -30, surface
//   relevee de +0,015 m (0,085 -> 0,10, dessous du tablier).
// Aucun design par code : les images existantes (cascade iter17, ecume,
// mousse/goutte de la fontaine) sont seulement animees/posees.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio
{
    public sealed class EauAnimeeAubelia : MonoBehaviour
    {
        enum Genre { Chute, Riviere, Ecume, Brume }

        sealed class SurfaceAnimee
        {
            public Renderer Rend;
            public Material Mat;
            public Genre Genre;
            public Vector2 OffsetBase;
            public Vector2 OffsetBumpBase;
            public bool ABump;
            public float Phase;
            public float Vitesse;
            public Vector3 EchelleBase;
            public Color CouleurBase;
            public bool ACouleur;
        }

        sealed class CorpsSuivi
        {
            public MoteurPhysiquePersonnage Moteur;
            public Rigidbody Rb;
            public Collider Col;          // Rigidbody : bas reel (tonneau)
            public bool DansEau;
            public float DistancePas;     // eclaboussures de pas/brasse
            public float DistanceOnde;    // anneaux de sillage
            public float DistanceEcume;   // plaques d'ecume derivantes
            public float TimerOnde;       // onde douce a l'arret/ballottement
            public Vector3 PosPrecedente;
            public float YPrecedent;
        }

        sealed class Anneau
        {
            public Transform Tr;
            public Material Mat;
            public float Age;
            public float Duree;
            public float DiametreDepart;
            public float DiametreFin;
            public float AlphaBase;
            public Vector3 Derive;        // courant qui emporte l'anneau
            public float RotationVitesse; // deg/s, casse la symetrie
        }

        sealed class PlaqueEcume
        {
            public Transform Tr;
            public Material Mat;
            public float Age;
            public float Duree;
            public float AlphaBase;
            public Vector3 Derive;
            public Vector3 EchelleDepart;
            public float RotationVitesse;
        }

        sealed class PiedChute
        {
            public Transform Rideau;
            public Vector3 Point;
            public float Timer;
            public bool EcumeSuivante;
        }

        readonly List<SurfaceAnimee> _surfaces = new List<SurfaceAnimee>();
        readonly HashSet<Renderer> _vus = new HashSet<Renderer>();
        readonly Dictionary<Transform, CorpsSuivi> _corps =
            new Dictionary<Transform, CorpsSuivi>();
        readonly List<ZoneSurface> _zonesEau = new List<ZoneSurface>();
        readonly List<Aubelia.Fontaine.FontaineEau> _fontaines =
            new List<Aubelia.Fontaine.FontaineEau>();
        readonly List<Anneau> _anneaux = new List<Anneau>();
        readonly List<PlaqueEcume> _plaques = new List<PlaqueEcume>();
        readonly List<PiedChute> _piedsChute = new List<PiedChute>();
        static Mesh _meshAnneaux;   // 3 bandes concentriques, alpha sommet
        ParticleSystem _gerbe, _brume;
        readonly HashSet<Transform> _ruisseauxReleves =
            new HashSet<Transform>();
        float _timerScan, _timerRescan;
        bool _scanInitialFait;

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Installer()
        {
            if (FindAnyObjectByType<EauAnimeeAubelia>() != null) return;
            var go = new GameObject("Aubelia — eau animee (cascade/riviere/contact)");
            DontDestroyOnLoad(go);
            go.AddComponent<EauAnimeeAubelia>();
        }

        void OnEnable()
        {
            SceneManager.sceneLoaded += SurSceneChargee;
            Rescanner();
        }

        void OnDisable() => SceneManager.sceneLoaded -= SurSceneChargee;

        void SurSceneChargee(Scene scene, LoadSceneMode mode)
        {
            // Les objets de la scene precedente sont detruits : repartir
            // propre, puis rescanner une fois les assembleurs passes.
            _surfaces.Clear(); _vus.Clear(); _zonesEau.Clear();
            _fontaines.Clear(); _piedsChute.Clear();
            foreach (var a in _anneaux) a.Tr.gameObject.SetActive(false);
            foreach (var q in _plaques) q.Tr.gameObject.SetActive(false);
            _corps.Clear(); _ruisseauxReleves.Clear();
            _scanInitialFait = false; _timerRescan = 0.35f;
            Rescanner();
        }

        // ---------------------------------------------------------- Scan
        // Ruisseau Abords : ordre de dessin + hauteur, sans menu ni
        // rebuild. Idempotent (relevement garde par transform).
        void ReparerRuisseauAbords()
        {
            foreach (var rend in FindObjectsByType<MeshRenderer>(
                         FindObjectsSortMode.None))
            {
                if (rend == null) continue;
                string nom = rend.gameObject.name ?? "";
                if (nom.StartsWith("Chemin des Abords"))
                    rend.sortingOrder = -33;
                else if (nom.StartsWith("Berge fondue ruisseau"))
                    rend.sortingOrder = -32;
                else if (nom.StartsWith("Lit terre sombre ruisseau"))
                    rend.sortingOrder = -31;
                else if (nom.StartsWith("Eau du ruisseau"))
                {
                    rend.sortingOrder = -30;
                    rend.enabled = true;
                    if (!rend.gameObject.activeSelf)
                        rend.gameObject.SetActive(true);
                    if (_ruisseauxReleves.Add(rend.transform))
                    {
                        var p = rend.transform.position;
                        p.y += 0.015f;
                        rend.transform.position = p;
                        Debug.Log("[Eau] Ruisseau des Abords repare : " +
                            "tri chemin -33/berge -32/lit -31/eau -30, " +
                            "surface relevee +0,015 m au-dessus du lit.");
                    }
                }
            }
        }

        void Rescanner()
        {
            ReparerRuisseauAbords();
            foreach (var rend in FindObjectsByType<MeshRenderer>(
                         FindObjectsSortMode.None))
            {
                if (rend == null || _vus.Contains(rend)) continue;
                var mat = rend.sharedMaterial;
                if (mat == null) continue;
                string nomMat = mat.name ?? "";
                string nomObj = rend.gameObject.name ?? "";
                Genre? genre = Classer(rend, nomMat, nomObj);
                if (genre == null) continue;
                _vus.Add(rend);
                // Clone par renderer : ne jamais muter l'asset partage
                // (GUID/materiau de scene intacts, vitesses par couche).
                var clone = new Material(mat)
                {
                    name = nomMat + " (anime runtime)"
                };
                if (nomObj.StartsWith("Eau du ruisseau"))
                {
                    // Jamais une surface fantome : file transparente
                    // apres lit/berge/chemin, alpha plein au centre
                    // (fondu de rive porte par l'image), pas de ZWrite.
                    clone.renderQueue = 3000;
                    if (clone.HasProperty("_ZWrite"))
                        clone.SetFloat("_ZWrite", 0f);
                    if (clone.HasProperty("_BaseColor"))
                    {
                        var c = clone.GetColor("_BaseColor");
                        if (c.a < 0.9f) { c.a = 0.96f;
                            clone.SetColor("_BaseColor", c); }
                    }
                }
                rend.sharedMaterial = clone;
                var s = new SurfaceAnimee
                {
                    Rend = rend,
                    Mat = clone,
                    Genre = genre.Value,
                    Phase = (rend.GetInstanceID() & 1023) * 0.00614f,
                    EchelleBase = rend.transform.localScale,
                };
                if (clone.HasProperty("_BaseMap"))
                    s.OffsetBase = clone.GetTextureOffset("_BaseMap");
                s.ABump = clone.HasProperty("_BumpMap")
                          && clone.GetTexture("_BumpMap") != null;
                if (s.ABump)
                    s.OffsetBumpBase = clone.GetTextureOffset("_BumpMap");
                s.ACouleur = clone.HasProperty("_BaseColor");
                if (s.ACouleur) s.CouleurBase = clone.GetColor("_BaseColor");
                // Parallaxe chute : arriere lente, rubans rapides.
                s.Vitesse = genre.Value == Genre.Chute
                    ? (nomMat.Contains("Arriere") ? 0.42f : 0.72f)
                    : genre.Value == Genre.Riviere ? 0.16f
                    : genre.Value == Genre.Ecume ? 0.10f : 0.03f;
                _surfaces.Add(s);
                if (genre.Value == Genre.Chute)
                    PoserParticulesPiedChute(rend);
            }

            RescannerZonesSeules();
            _scanInitialFait = true;
        }

        static Genre? Classer(Renderer rend, string nomMat,
                              string nomObj)
        {
            string m = nomMat.ToLowerInvariant();
            string o = nomObj.ToLowerInvariant();

            // Correctif Z1 v5 (Dave, 2026-12-17 : « maison tjrs
            // en glace qui bouge »). Dans les cartes T4, le
            // suffixe "_eau" désigne l'ÉLÉMENT, pas une surface
            // d'eau : T4_Mur_eau / T4_Toit_eau (maisons de glace)
            // et T4_CheminTerre_eau / T4_CheminBord_eau étaient
            // classés Riviere et leurs textures défilaient.
            // Exclusions AVANT tout classement positif.
            if (m.StartsWith("t4_mur_") ||
                m.StartsWith("t4_toit_") ||
                m.StartsWith("t4_chemin") ||
                m.StartsWith("blueprint_z1_chemin") ||
                m.Contains("mur_") || m.Contains("toit_") ||
                m.Contains("chemin") || m.Contains("terre") ||
                o.Contains("chemin") || o.Contains("berge de glace") ||
                o.Contains("couronne terre") ||
                o.Contains("fondu de place"))
                return null;

            // Même protection par ascendance : aucune pièce d'un
            // bâtiment ne défile, quel que soit son matériau.
            for (var t = rend.transform; t != null; t = t.parent)
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("maison") || n.Contains("auberge") ||
                    n.Contains("forge") || n.Contains("taverne") ||
                    n.Contains("marché") || n.Contains("marche") ||
                    n.Contains("moulin") || n.Contains("bâtiment") ||
                    n.Contains("batiment"))
                    return null;
            }

            if (m.Contains("cascade") || o.StartsWith("cascade "))
                return Genre.Chute;
            if (m.Contains("brumebassin") || o.Contains("brume bassin"))
                return Genre.Brume;
            if (m.Contains("ecume") || o.Contains("ecume"))
                return Genre.Ecume;
            // "_eau"/"eau_" seulement : "anneau" et "panneau" contiennent
            // "eau" et ne doivent jamais defiler.
            if (m.Contains("_eau") || m.Contains("eau_")
                || m.Contains("riviere") || m.Contains("ruisseau")
                || o.Contains("eau rivi") || o.Contains("eau du ruisseau"))
                return Genre.Riviere;
            return null;
        }

        // ------------------------------------------- Particules de chute
        // Gerbe + brume au pied, enfants du rideau (parent des couches) :
        // quand la vanne masque la chute, les particules partent avec.
        void PoserParticulesPiedChute(Renderer coucheChute)
        {
            var rideau = coucheChute.transform.parent;
            if (rideau == null) return;
            if (rideau.Find("Eau animee — pied de chute") != null) return;
            var racine = new GameObject("Eau animee — pied de chute");
            racine.transform.SetParent(rideau, false);
            var b = coucheChute.bounds;
            float piedY = b.min.y + 0.10f;
            float demiLargeur = Mathf.Max(1.2f, b.extents.x * 0.82f);
            var goutte = Resources.Load<Texture2D>("AubeliaFontaine/goutte");
            var mousse = Resources.Load<Texture2D>("AubeliaFontaine/mousse");

            // Gerbe : gouttes projetees vers le haut/avant, gravite reelle.
            var gerbe = NouveauSysteme(racine.transform, "Gerbe pied cascade",
                goutte, 900, 0.055f, new Color(0.88f, 0.96f, 1f, 0.9f), 2.2f);
            var em = gerbe.emission;
            em.enabled = true;
            em.rateOverTime = 260f;
            var forme = gerbe.shape;
            forme.enabled = true;
            forme.shapeType = ParticleSystemShapeType.Box;
            forme.scale = new Vector3(demiLargeur * 2f, 0.15f, 0.7f);
            var main = gerbe.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.95f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.085f);
            gerbe.transform.position =
                new Vector3(b.center.x, piedY, b.min.z + 0.25f);
            gerbe.transform.rotation = Quaternion.Euler(-38f, 0f, 0f);
            gerbe.Play();

            // Brume : nuage bas qui monte lentement et se dissipe.
            var brume = NouveauSysteme(racine.transform, "Brume pied cascade",
                mousse, 140, 0.9f, new Color(0.94f, 0.98f, 1f, 0.15f), 1f);
            var emb = brume.emission;
            emb.enabled = true;
            emb.rateOverTime = 22f;
            var formeb = brume.shape;
            formeb.enabled = true;
            formeb.shapeType = ParticleSystemShapeType.Box;
            formeb.scale = new Vector3(demiLargeur * 1.7f, 0.3f, 1.1f);
            var mainb = brume.main;
            mainb.gravityModifier = -0.05f;
            mainb.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.6f);
            mainb.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            mainb.startSize = new ParticleSystem.MinMaxCurve(0.7f, 1.5f);
            var over = brume.colorOverLifetime;
            over.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f),
                        new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f),
                        new GradientAlphaKey(0.15f, 0.25f),
                        new GradientAlphaKey(0f, 1f) });
            over.color = grad;
            brume.transform.position =
                new Vector3(b.center.x, piedY + 0.25f, b.min.z + 0.45f);
            brume.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            brume.Play();

            // La ou la chute frappe le bassin : anneaux qui s'elargissent
            // + ecume qui derive vers l'aval (sud, -z en foret T2 : les
            // couches tombent z~34-35, l'ecume de bassin est z~32,7).
            _piedsChute.Add(new PiedChute
            {
                Rideau = rideau,
                Point = new Vector3(b.center.x, piedY + 0.04f, b.min.z + 0.55f),
                Timer = 0.2f
            });
        }

        ParticleSystem NouveauSysteme(Transform parent, string nom,
            Texture2D tex, int max, float taille, Color couleur,
            float stretch)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.maxParticles = max;
            main.startSize = taille;
            main.startColor = couleur;
            main.gravityModifier = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.playOnAwake = false;
            var rend = ps.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = stretch > 1f
                ? ParticleSystemRenderMode.Stretch
                : ParticleSystemRenderMode.Billboard;
            rend.lengthScale = stretch;
            rend.velocityScale = 0.06f;
            var shader = Shader.Find(
                "Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Particles/Standard Unlit");
            var mat = new Material(shader);
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            rend.material = mat;
            rend.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            return ps;
        }

        void AssurerParticulesContact()
        {
            if (_gerbe != null) return;
            var goutte = Resources.Load<Texture2D>("AubeliaFontaine/goutte");
            var mousse = Resources.Load<Texture2D>("AubeliaFontaine/mousse");
            _gerbe = NouveauSysteme(transform, "Eclaboussures contact eau",
                goutte, 1400, 0.05f, new Color(0.88f, 0.97f, 1f, 0.95f), 2.2f);
            var em = _gerbe.emission; em.enabled = false;
            _gerbe.Play();
            _brume = NouveauSysteme(transform, "Brume contact eau",
                mousse, 200, 0.7f, new Color(0.95f, 0.99f, 1f, 0.16f), 1f);
            var emb = _brume.emission; emb.enabled = false;
            var mainb = _brume.main; mainb.gravityModifier = -0.04f;
            _brume.Play();
        }

        // ---------------------------------------------------------- Boucle
        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float t = Time.time;

            if (!_scanInitialFait || _timerRescan > 0f)
            {
                _timerRescan -= dt;
                if (_timerRescan <= 0f) Rescanner();
            }

            for (int i = _surfaces.Count - 1; i >= 0; i--)
            {
                var s = _surfaces[i];
                if (s.Rend == null) { _surfaces.RemoveAt(i); continue; }
                if (!s.Rend.gameObject.activeInHierarchy) continue;
                switch (s.Genre)
                {
                    case Genre.Chute:
                        // v croissant = image qui descend (uv v=0 au pied).
                        s.Mat.SetTextureOffset("_BaseMap", new Vector2(
                            s.OffsetBase.x
                                + Mathf.Sin(t * 0.7f + s.Phase) * 0.006f,
                            s.OffsetBase.y + t * s.Vitesse));
                        break;
                    case Genre.Riviere:
                        // v = longueur : offset decroissant = ecoulement
                        // vers l'aval (+v, du nord vers le sud en foret).
                        s.Mat.SetTextureOffset("_BaseMap", new Vector2(
                            s.OffsetBase.x
                                + Mathf.Sin(t * 0.35f + s.Phase) * 0.01f,
                            s.OffsetBase.y - t * s.Vitesse));
                        if (s.ABump)
                            s.Mat.SetTextureOffset("_BumpMap", new Vector2(
                                s.OffsetBumpBase.x + t * 0.03f,
                                s.OffsetBumpBase.y - t * s.Vitesse * 1.7f));
                        break;
                    case Genre.Ecume:
                        s.Mat.SetTextureOffset("_BaseMap", new Vector2(
                            s.OffsetBase.x + t * 0.012f,
                            s.OffsetBase.y - t * s.Vitesse));
                        break;
                    case Genre.Brume:
                        s.Mat.SetTextureOffset("_BaseMap", new Vector2(
                            s.OffsetBase.x + t * s.Vitesse,
                            s.OffsetBase.y
                                + Mathf.Sin(t * 0.4f + s.Phase) * 0.02f));
                        if (s.ACouleur)
                        {
                            var c = s.CouleurBase;
                            c.a = s.CouleurBase.a
                                * (0.82f + 0.18f
                                   * Mathf.Sin(t * 0.9f + s.Phase));
                            s.Mat.SetColor("_BaseColor", c);
                        }
                        break;
                }
            }

            _timerScan -= dt;
            if (_timerScan <= 0f)
            {
                _timerScan = 0.5f;
                ScannerCorps();
                // Zones creees en runtime (riviere T2, gel...) : relire.
                RescannerZonesSeules();
            }
            SuivreCorps(dt);
            AnimerAnneaux(dt);
            AnimerPlaques(dt);
            AnimerPiedsChute(dt);
        }

        void RescannerZonesSeules()
        {
            _zonesEau.Clear();
            foreach (var zone in FindObjectsByType<ZoneSurface>(
                         FindObjectsSortMode.None))
            {
                if (zone == null || !zone.EstEau) continue;
                // Fontaine exclue des zones pleines : FontaineEau fait
                // deja onde 2D + gerbe + son. Ses anneaux de contact
                // sont poses a part (voir FontaineA), sans gouttes.
                if (zone.GetComponentInParent<Aubelia.Fontaine.FontaineEau>()
                        != null)
                    continue;
                _zonesEau.Add(zone);
            }
            _fontaines.Clear();
            foreach (var f in FindObjectsByType<Aubelia.Fontaine.FontaineEau>(
                         FindObjectsSortMode.None))
                if (f != null) _fontaines.Add(f);
        }

        // ------------------------------------------------- Contact physique
        void ScannerCorps()
        {
            foreach (var m in MoteurPhysiquePersonnage.Actifs)
                if (m != null && !_corps.ContainsKey(m.transform))
                    _corps[m.transform] = new CorpsSuivi
                    {
                        Moteur = m,
                        PosPrecedente = m.transform.position,
                        YPrecedent = m.transform.position.y
                    };
            foreach (var rb in FindObjectsByType<Rigidbody>(
                         FindObjectsSortMode.None))
                if (rb != null && !_corps.ContainsKey(rb.transform)
                    && rb.GetComponent<MoteurPhysiquePersonnage>() == null)
                    _corps[rb.transform] = new CorpsSuivi
                    {
                        Rb = rb,
                        Col = rb.GetComponent<Collider>(),
                        PosPrecedente = rb.position,
                        YPrecedent = rb.position.y
                    };
        }

        // yTest = bas reel du corps (pieds du personnage, fond du
        // tonneau) : l'entree se declenche au premier contact, pas
        // quand le centre est deja a moitie immerge.
        ZoneSurface ZoneEauA(Vector3 pos, float yTest, out float niveau)
        {
            niveau = float.NegativeInfinity;
            ZoneSurface meilleure = null;
            foreach (var zone in _zonesEau)
            {
                if (zone == null || !zone.gameObject.activeInHierarchy)
                    continue;
                var col = zone.GetComponent<BoxCollider>();
                if (col == null) continue;
                var b = col.bounds;
                if (pos.x < b.min.x || pos.x > b.max.x
                    || pos.z < b.min.z || pos.z > b.max.z)
                    continue;
                // -1,25 sous la boite : pieds du nageur a 1,15 m sous la
                // surface (immersionNage) meme si la zone est mince.
                if (yTest > zone.niveauEau + 0.06f
                    || yTest < b.min.y - 1.25f)
                    continue;
                if (zone.niveauEau > niveau)
                {
                    niveau = zone.niveauEau;
                    meilleure = zone;
                }
            }
            return meilleure;
        }

        // Fontaine : anneaux seulement (FontaineEau fait onde + gerbe +
        // son). plafondDiametre = place libre jusqu'a la margelle, pour
        // que l'anneau meure avant de traverser la pierre.
        Aubelia.Fontaine.FontaineEau FontaineA(Vector3 pos, float yTest,
            out float niveau, out float plafondDiametre)
        {
            niveau = float.NegativeInfinity;
            plafondDiametre = 0f;
            foreach (var f in _fontaines)
            {
                if (f == null || !f.gameObject.activeInHierarchy) continue;
                Vector3 centre = f.transform.position;
                float dist = new Vector2(pos.x - centre.x,
                                         pos.z - centre.z).magnitude;
                // Hors piedestal (meme borne que FontaineEau.SuivreCorps).
                if (dist > f.rayonBassin - 0.05f || dist < 0.95f) continue;
                if (yTest > f.NiveauEauMonde + 0.06f
                    || yTest < centre.y + f.hauteurFond - 0.4f)
                    continue;
                niveau = f.NiveauEauMonde;
                plafondDiametre = 2f * Mathf.Max(0.35f,
                    f.rayonBassin - dist - 0.12f);
                return f;
            }
            return null;
        }

        void SuivreCorps(float dt)
        {
            if (_zonesEau.Count == 0 && _fontaines.Count == 0) return;
            var aRetirer = new List<Transform>();
            foreach (var kv in _corps)
            {
                var tr = kv.Key;
                var etat = kv.Value;
                if (tr == null) { aRetirer.Add(tr); continue; }
                Vector3 pos = tr.position;
                float yBas = etat.Col != null
                    ? etat.Col.bounds.min.y : pos.y;
                float vitesseY = etat.Moteur != null
                    ? etat.Moteur.Velocite.y
                    : etat.Rb != null ? etat.Rb.linearVelocity.y
                    : (pos.y - etat.YPrecedent) / Mathf.Max(dt, 0.001f);
                float vitesseH = etat.Moteur != null
                    ? etat.Moteur.VitesseHorizontale
                    : new Vector2(pos.x - etat.PosPrecedente.x,
                                  pos.z - etat.PosPrecedente.z).magnitude
                      / Mathf.Max(dt, 0.001f);
                bool nage = etat.Moteur != null
                    && (etat.Moteur.Etat == EtatPersonnage.Nage
                        || etat.Moteur.Etat == EtatPersonnage.SousLEau);

                var fontaine = FontaineA(pos, yBas, out float niveauF,
                                         out float plafond);
                ZoneSurface zone = null;
                float niveau = niveauF;
                Vector3 courant = Vector3.zero;
                if (fontaine == null)
                {
                    zone = ZoneEauA(pos, yBas, out niveau);
                    if (zone != null) courant = zone.courant;
                    plafond = float.PositiveInfinity;
                }
                bool dansEau = fontaine != null || zone != null;
                var point = new Vector3(pos.x, niveau, pos.z);

                if (dansEau && !etat.DansEau)
                {
                    // Entree / atterrissage de saut : force = impact reel.
                    float force = Mathf.Clamp01(
                        Mathf.Abs(Mathf.Min(vitesseY, 0f)) / 6.5f
                        + vitesseH / 14f + 0.16f);
                    if (fontaine != null)
                        AnneauEcume(point, force, courant, plafond);
                    else
                        EclabousserInterne(point, force, courant, plafond,
                                           avecAnneau: true);
                    etat.TimerOnde = 1.4f;
                }
                else if (!dansEau && etat.DansEau && vitesseY > 1.2f)
                {
                    // Sortie en sautant : gerbe + anneau au point de sortie.
                    var sortie = new Vector3(pos.x, etat.YPrecedent, pos.z);
                    // Fontaine ? Tester au Y d'avant la sortie (pieds
                    // encore dans le bassin) : anneau seul, pas de gouttes.
                    if (FontaineA(pos, etat.YPrecedent, out float nS,
                                  out float pS) != null)
                        AnneauEcume(new Vector3(pos.x, nS, pos.z),
                            Mathf.Clamp01(vitesseY / 9f), Vector3.zero, pS);
                    else
                        EclabousserInterne(sortie,
                            Mathf.Clamp01(vitesseY / 9f), Vector3.zero,
                            float.PositiveInfinity, avecAnneau: true);
                }
                else if (dansEau)
                {
                    if (vitesseH > 0.4f)
                    {
                        // Sillage : anneaux reguliers derriere le corps,
                        // gouttes de pas/brasse un peu moins souvent,
                        // plaque d'ecume qui part avec le courant.
                        etat.DistanceOnde += vitesseH * dt;
                        float seuilOnde = nage ? 0.6f : 0.5f;
                        if (etat.DistanceOnde > seuilOnde)
                        {
                            etat.DistanceOnde = 0f;
                            AnneauEcume(point,
                                Mathf.Clamp01(0.20f + vitesseH / 8f
                                              + (nage ? 0.10f : 0f)),
                                courant, plafond);
                        }
                        if (fontaine == null)
                        {
                            etat.DistancePas += vitesseH * dt;
                            if (etat.DistancePas > 0.65f)
                            {
                                etat.DistancePas = 0f;
                                EclabousserInterne(point,
                                    Mathf.Clamp01(nage
                                        ? 0.14f + vitesseH / 9f
                                        : 0.16f + vitesseH / 7f),
                                    courant, plafond, avecAnneau: false);
                            }
                            etat.DistanceEcume += vitesseH * dt;
                            if (etat.DistanceEcume > 1.9f)
                            {
                                etat.DistanceEcume = 0f;
                                PlaqueEcumeDerivante(point,
                                    Mathf.Clamp01(0.25f + vitesseH / 8f),
                                    courant);
                            }
                        }
                        etat.TimerOnde = 1.2f;
                    }
                    else
                    {
                        // A l'arret dans l'eau / tonneau qui ballotte :
                        // onde douce periodique, aucune goutte.
                        etat.TimerOnde -= dt;
                        bool ballotte = etat.Rb != null
                            && (Mathf.Abs(vitesseY) > 0.3f
                                || vitesseH > 0.25f);
                        if (etat.TimerOnde <= 0f)
                        {
                            etat.TimerOnde = ballotte
                                ? 0.85f : 1.6f + Random.value * 0.7f;
                            AnneauEcume(point,
                                ballotte
                                    ? Mathf.Clamp01(0.22f
                                        + Mathf.Abs(vitesseY) / 6f)
                                    : nage ? 0.20f : 0.14f,
                                courant, plafond);
                        }
                    }
                }
                etat.DansEau = dansEau;
                etat.PosPrecedente = pos;
                etat.YPrecedent = pos.y;
            }
            foreach (var tr in aRetirer) _corps.Remove(tr);
        }

        /// <summary>Gerbe + anneaux + ecume a un point d'eau (force 0..1,
        /// courant = derive horizontale des gouttes, m/s).</summary>
        public void Eclabousser(Vector3 pointSurface, float force,
                                Vector3 courant)
            => EclabousserInterne(pointSurface, force, courant,
                                  float.PositiveInfinity, avecAnneau: true);

        /// <summary>Anneaux concentriques seuls, sans gouttes (sorts,
        /// objets, pluie forte...). Plafond = diametre max en metres.</summary>
        public void Ondulation(Vector3 pointSurface, float force,
                               Vector3 courant,
                               float plafondDiametre = float.PositiveInfinity)
            => AnneauEcume(pointSurface, force, courant, plafondDiametre);

        void EclabousserInterne(Vector3 pointSurface, float force,
                                Vector3 courant, float plafondDiametre,
                                bool avecAnneau)
        {
            AssurerParticulesContact();
            force = Mathf.Clamp01(force);
            if (avecAnneau)
                AnneauEcume(pointSurface, force, courant, plafondDiametre);
            if (force > 0.35f)
                PlaqueEcumeDerivante(pointSurface, force, courant);
            var emit = new ParticleSystem.EmitParams
            {
                startColor = new Color(0.88f, 0.97f, 1f, 0.95f)
            };
            int gouttes = Mathf.RoundToInt(18 + force * 300);
            for (int i = 0; i < gouttes; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                float rayon = Random.value * (0.14f + force * 0.30f);
                float vitesse = (1.5f + force * 3.4f)
                                * Random.Range(0.45f, 1.15f);
                float inclinaison = Random.Range(0.12f, 0.62f)
                                    * (0.5f + force);
                emit.position = pointSurface + new Vector3(
                    Mathf.Cos(a) * rayon, 0.02f, Mathf.Sin(a) * rayon);
                emit.velocity = new Vector3(
                        Mathf.Cos(a) * inclinaison, 1f,
                        Mathf.Sin(a) * inclinaison).normalized * vitesse
                    + courant * 0.55f;
                emit.startSize = Random.Range(0.025f, 0.07f)
                                 * (0.7f + force * 0.7f);
                emit.startLifetime = Random.Range(0.5f, 1.0f);
                _gerbe.Emit(emit, 1);
            }
            emit.startColor = new Color(0.95f, 0.99f, 1f, 0.15f);
            emit.velocity = Vector3.up * (0.3f + force * 0.45f)
                            + courant * 0.4f;
            emit.position = pointSurface + Vector3.up * 0.07f;
            emit.startSize = 0.45f + force * 0.8f;
            emit.startLifetime = 0.7f;
            _brume.Emit(emit, Mathf.RoundToInt(2 + force * 7));
        }

        // ------------------------------------------- Anneaux (ripples)
        // 3 bandes concentriques plates (geometrie d'integration), alpha
        // de sommet en cloche par bande, image mousse existante en
        // dentelle par-dessus : l'anneau se brise comme de vraie ecume
        // au lieu d'un cercle parfait dessine. Diametre unite = 1 m.
        static Mesh MeshAnneaux()
        {
            if (_meshAnneaux != null) return _meshAnneaux;
            const int segments = 56;
            // centre, demi-largeur, alpha de crete (rayon unite 0,5)
            var bandes = new[]
            {
                new Vector3(0.190f, 0.046f, 0.95f),
                new Vector3(0.315f, 0.038f, 0.72f),
                new Vector3(0.435f, 0.030f, 0.50f)
            };
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var couleurs = new List<Color>();
            var triangles = new List<int>();
            foreach (var bande in bandes)
            {
                int baseIdx = sommets.Count;
                float[] rayons = { bande.x - bande.y, bande.x,
                                   bande.x + bande.y };
                float[] alphas = { 0f, bande.z, 0f };
                for (int r = 0; r < 3; r++)
                for (int i = 0; i <= segments; i++)
                {
                    float a = i / (float)segments * Mathf.PI * 2f;
                    var v = new Vector3(Mathf.Cos(a) * rayons[r], 0f,
                                        Mathf.Sin(a) * rayons[r]);
                    sommets.Add(v);
                    uvs.Add(new Vector2(v.x, v.z) * 0.9f
                            + new Vector2(0.5f, 0.5f));
                    couleurs.Add(new Color(1f, 1f, 1f, alphas[r]));
                }
                int rangee = segments + 1;
                for (int r = 0; r < 2; r++)
                for (int i = 0; i < segments; i++)
                {
                    int a0 = baseIdx + r * rangee + i;
                    int b0 = a0 + rangee;
                    triangles.Add(a0); triangles.Add(b0);
                    triangles.Add(a0 + 1);
                    triangles.Add(a0 + 1); triangles.Add(b0);
                    triangles.Add(b0 + 1);
                }
            }
            _meshAnneaux = new Mesh { name = "Anneaux ripple Aubelia" };
            _meshAnneaux.SetVertices(sommets);
            _meshAnneaux.SetUVs(0, uvs);
            _meshAnneaux.SetColors(couleurs);
            _meshAnneaux.SetTriangles(triangles, 0);
            _meshAnneaux.RecalculateNormals();
            _meshAnneaux.RecalculateBounds();
            return _meshAnneaux;
        }

        Material MateriauEcumePlat(int fileRendu)
        {
            var shader = Shader.Find(
                "Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Particles/Standard Unlit");
            var mat = new Material(shader);
            var tex = Resources.Load<Texture2D>("AubeliaFontaine/mousse");
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", new Color(0.97f, 0.99f, 1f, 0.5f));
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            // Apres la surface d'eau (file 3000) : jamais enterre dessous.
            mat.renderQueue = fileRendu;
            return mat;
        }

        void AnneauEcume(Vector3 p, float force, Vector3 courant,
                         float plafondDiametre)
        {
            force = Mathf.Clamp01(force);
            Anneau anneau = null;
            foreach (var a in _anneaux)
                if (!a.Tr.gameObject.activeSelf) { anneau = a; break; }
            if (anneau == null && _anneaux.Count >= 24)
            {
                // Pool plein (beaucoup d'acteurs) : recycler le plus vieux
                // plutot que perdre l'onde du joueur.
                float pire = -1f;
                foreach (var a in _anneaux)
                {
                    float avancement = a.Age / Mathf.Max(a.Duree, 0.01f);
                    if (avancement > pire) { pire = avancement; anneau = a; }
                }
            }
            if (anneau == null)
            {
                var go = new GameObject("Anneau ripple (contact eau)");
                go.transform.SetParent(transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = MeshAnneaux();
                var rend = go.AddComponent<MeshRenderer>();
                var mat = MateriauEcumePlat(3010);
                rend.material = mat;
                rend.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
                anneau = new Anneau { Tr = go.transform, Mat = mat };
                _anneaux.Add(anneau);
            }
            anneau.Age = 0f;
            anneau.Duree = 1.15f + force * 0.9f;
            anneau.DiametreDepart = 0.40f + force * 0.55f;
            anneau.DiametreFin = Mathf.Min(1.15f + force * 2.2f,
                                           plafondDiametre);
            anneau.DiametreFin = Mathf.Max(anneau.DiametreFin,
                                           anneau.DiametreDepart + 0.3f);
            anneau.AlphaBase = 0.38f + force * 0.28f;
            anneau.Derive = courant * 0.55f;
            anneau.RotationVitesse = Random.Range(-14f, 14f);
            // Dentelle differente a chaque onde (offset de l'image mousse).
            anneau.Mat.SetTextureOffset("_BaseMap",
                new Vector2(Random.value, Random.value));
            anneau.Tr.gameObject.SetActive(true);
            anneau.Tr.position = p + Vector3.up * 0.03f;
            anneau.Tr.rotation = Quaternion.Euler(0f,
                Random.value * 360f, 0f);
            float d = anneau.DiametreDepart;
            anneau.Tr.localScale = new Vector3(d, 1f, d);
        }

        void AnimerAnneaux(float dt)
        {
            foreach (var a in _anneaux)
            {
                if (!a.Tr.gameObject.activeSelf) continue;
                a.Age += dt;
                float t = a.Age / a.Duree;
                if (t >= 1f) { a.Tr.gameObject.SetActive(false); continue; }
                float ease = 1f - Mathf.Pow(1f - t, 2.2f);
                float d = Mathf.Lerp(a.DiametreDepart, a.DiametreFin, ease);
                a.Tr.localScale = new Vector3(d, 1f, d);
                a.Tr.position += a.Derive * dt;
                a.Tr.Rotate(0f, a.RotationVitesse * dt, 0f,
                            Space.World);
                var c = a.Mat.GetColor("_BaseColor");
                float attaque = Mathf.SmoothStep(0f, 1f,
                    Mathf.Clamp01(t / 0.07f));
                c.a = a.AlphaBase * attaque * Mathf.Pow(1f - t, 1.25f);
                a.Mat.SetColor("_BaseColor", c);
            }
        }

        // -------------------------------------- Ecume qui derive
        void PlaqueEcumeDerivante(Vector3 p, float force, Vector3 courant)
        {
            force = Mathf.Clamp01(force);
            PlaqueEcume plaque = null;
            foreach (var q in _plaques)
                if (!q.Tr.gameObject.activeSelf) { plaque = q; break; }
            if (plaque == null && _plaques.Count >= 20)
            {
                float pire = -1f;
                foreach (var q in _plaques)
                {
                    float avancement = q.Age / Mathf.Max(q.Duree, 0.01f);
                    if (avancement > pire) { pire = avancement; plaque = q; }
                }
            }
            if (plaque == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(go.GetComponent<Collider>());
                go.name = "Ecume derivante (contact eau)";
                go.transform.SetParent(transform, false);
                var rend = go.GetComponent<MeshRenderer>();
                var mat = MateriauEcumePlat(3005);
                rend.material = mat;
                rend.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
                plaque = new PlaqueEcume { Tr = go.transform, Mat = mat };
                _plaques.Add(plaque);
            }
            plaque.Age = 0f;
            plaque.Duree = 2.8f + force * 1.7f;
            plaque.AlphaBase = 0.20f + force * 0.14f;
            // Emportee par le courant, plus une poussee initiale douce.
            plaque.Derive = courant * 0.85f
                + new Vector3(Random.Range(-0.06f, 0.06f), 0f,
                              Random.Range(-0.06f, 0.06f));
            plaque.RotationVitesse = Random.Range(-9f, 9f);
            float taille = 0.7f + force * 1.1f;
            plaque.EchelleDepart = new Vector3(taille,
                taille * Random.Range(0.65f, 0.9f), 1f);
            plaque.Mat.SetTextureOffset("_BaseMap",
                new Vector2(Random.value, Random.value));
            plaque.Tr.gameObject.SetActive(true);
            plaque.Tr.position = p + Vector3.up * 0.025f;
            float lacet = courant.sqrMagnitude > 0.01f
                ? Mathf.Atan2(courant.x, courant.z) * Mathf.Rad2Deg
                : Random.value * 360f;
            plaque.Tr.rotation = Quaternion.AngleAxis(lacet, Vector3.up)
                * Quaternion.Euler(90f, 0f, 0f);
            plaque.Tr.localScale = plaque.EchelleDepart;
        }

        void AnimerPlaques(float dt)
        {
            foreach (var q in _plaques)
            {
                if (!q.Tr.gameObject.activeSelf) continue;
                q.Age += dt;
                float t = q.Age / q.Duree;
                if (t >= 1f) { q.Tr.gameObject.SetActive(false); continue; }
                q.Tr.position += q.Derive * dt;
                q.Tr.Rotate(0f, q.RotationVitesse * dt, 0f, Space.World);
                float grossit = 1f + 0.35f * t;   // la plaque s'etale
                q.Tr.localScale = new Vector3(
                    q.EchelleDepart.x * grossit,
                    q.EchelleDepart.y * grossit, 1f);
                var c = q.Mat.GetColor("_BaseColor");
                c.a = q.AlphaBase * Mathf.Sin(t * Mathf.PI);
                q.Mat.SetColor("_BaseColor", c);
            }
        }

        void AnimerPiedsChute(float dt)
        {
            foreach (var pied in _piedsChute)
            {
                if (pied.Rideau == null
                    || !pied.Rideau.gameObject.activeInHierarchy)
                    continue;   // vanne fermee : pas d'onde sans chute
                pied.Timer -= dt;
                if (pied.Timer > 0f) continue;
                pied.Timer = 0.65f;
                var point = pied.Point + new Vector3(
                    Random.Range(-1.6f, 1.6f), 0f,
                    Random.Range(-0.3f, 0.3f));
                AnneauEcume(point, 0.32f, new Vector3(0f, 0f, -0.4f),
                            5.5f);
                pied.EcumeSuivante = !pied.EcumeSuivante;
                if (pied.EcumeSuivante)
                    PlaqueEcumeDerivante(point, 0.4f,
                                         new Vector3(0f, 0f, -0.45f));
            }
        }
    }
}
