// Aubelia Online — Lot nuit cartes/décors/environnement/
// collisions/éclairage (2026-12-17 soir, préparation locale).
//
// But : cohérence blueprint/Z1 sur TOUTES les cartes, en couche
// additive idempotente appliquée APRÈS les lots A-D + pilote Z1
// (menu TOUT APPLIQUER), scène par scène. Ne pose AUCUN décor,
// aucun design par primitives, aucun effet de sort en décor,
// aucun flag de sauvegarde touché/renommé, placements Dave*
// préservés par ascendance (jamais modifiés, seulement comptés
// à l'audit). Ne sauvegarde pas la scène : audit, puis Ctrl+S
// par Dave (même patron que les lots).
//
// Constats d'audit statique qui motivent ce fichier (VM, sans
// Unity — aucun Play/compilation validés ici) :
// 1. Seul le pilote Z1 réglait brume/ambient/teinte soleil par
//    biome. Les autres cartes gardaient les valeurs du builder
//    d'origine, et le runtime ciel ramenait la brume vers un
//    bleu unique — y compris Braise/Fournaise/Cendre (chaud) et
//    Marais/Tourbières (vert-gris). Corrigé ici côté éditeur
//    (leviers qui survivent au runtime : AmbianceZoneT2.
//    brumeJour/densiteBrumeBase/teinteSoleil + ambient Trilight,
//    que AmbianceZoneT2.Appliquer n'écrase pas) et côté runtime
//    dans CielPortailsForteresseAubelia (brume par biome).
// 2. shadowStrength 0,62 validé T1/T2/T4/Z1 n'était garanti par
//    aucun lot A-D : une scène rebuildée pouvait revenir au
//    défaut Unity 1,0 (ombres tas noirs, défaut déjà vu).
// 3. Pop-in : les lots posent far 450/LOD 0,15 %, mais rien ne
//    re-vérifie une scène après un rebuild partiel. Réappliqué
//    ici de façon déterministe (mêmes valeurs que les lots).
// 4. Collisions : triggers portail réarmés au runtime pour T4
//    seulement ; T1/T2/T3 dépendaient de l'état laissé par les
//    builders. Réarmés ici à l'éditeur (volume invisible dans
//    l'axe du défilé, destination/spawn/gate JAMAIS touchés) et
//    au runtime pour TransitionZoneT2 existante.
// 5. Maisons sans aucun collider dans la hiérarchie : comptées
//    à l'audit, BoxCollider ajouté seulement si le nom dit
//    maison/bâtiment, hauteur > 2 m, aucun collider enfant et
//    hors Dave* — dimensionné sur les bounds monde ramenés en
//    local (yaw seulement ; si rotation X/Z forte, on s'abstient
//    et on logue, pas de collider tordu en aveugle).
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T2;

namespace Aubelia.Blueprint.Editor
{
    public static class BlueprintNuitCartes20261217
    {
        const string Menu = "Aubelia/Blueprint/Nuit 17 déc — ";

        sealed class Biome
        {
            public string Nom;
            public Color BrumeJour;
            public float Densite;      // base AmbianceZoneT2
            public Color TeinteSoleil; // multiplicateur clés jour/nuit
            public Color AmbientCiel, AmbientEquateur, AmbientSol;
            public float Reflexion;
        }

        // Valeurs douces, contraste doux (règle Dave) : jamais de
        // noir dur, brume qui adoucit l'horizon sans voiler la
        // place ni les chemins en caméra basse. Densités calées
        // sur Z1 validé (base 0,0047, météo Vent x0,75).
        static Biome BiomePour(string scene)
        {
            string s = (scene ?? "").ToLowerInvariant();
            if (Contient(s, "braise", "fournaise", "cendre"))
                return new Biome { Nom = "braise chaud",
                    BrumeJour = new Color(0.82f, 0.70f, 0.60f),
                    Densite = 0.0038f,
                    TeinteSoleil = new Color(1.06f, 0.94f, 0.82f),
                    AmbientCiel = new Color(0.72f, 0.60f, 0.50f),
                    AmbientEquateur = new Color(0.58f, 0.48f, 0.40f),
                    AmbientSol = new Color(0.40f, 0.32f, 0.26f),
                    Reflexion = 0.55f };
            if (Contient(s, "marais", "tourbiere", "voile"))
                return new Biome { Nom = "marais vert-gris",
                    BrumeJour = new Color(0.62f, 0.72f, 0.66f),
                    Densite = 0.0060f, // brume plus présente, lisible
                    TeinteSoleil = new Color(0.94f, 1.02f, 0.94f),
                    AmbientCiel = new Color(0.52f, 0.64f, 0.56f),
                    AmbientEquateur = new Color(0.44f, 0.54f, 0.46f),
                    AmbientSol = new Color(0.30f, 0.38f, 0.32f),
                    Reflexion = 0.7f }; // eau du marais, pas turquoise
            if (Contient(s, "givre", "lac", "crevasse"))
                return new Biome { Nom = "givre froid (Z1)",
                    BrumeJour = new Color(0.72f, 0.80f, 0.90f),
                    Densite = 0.0047f,
                    TeinteSoleil = new Color(0.88f, 0.95f, 1.08f),
                    AmbientCiel = new Color(0.55f, 0.65f, 0.82f),
                    AmbientEquateur = new Color(0.45f, 0.52f, 0.66f),
                    AmbientSol = new Color(0.30f, 0.34f, 0.44f),
                    Reflexion = 0.6f };
            if (Contient(s, "coeur", "sanctuaire", "jardins"))
                return new Biome { Nom = "aurore violet doux",
                    BrumeJour = new Color(0.78f, 0.74f, 0.86f),
                    Densite = 0.0036f,
                    TeinteSoleil = new Color(1.02f, 0.94f, 1.06f),
                    AmbientCiel = new Color(0.64f, 0.58f, 0.78f),
                    AmbientEquateur = new Color(0.52f, 0.48f, 0.62f),
                    AmbientSol = new Color(0.36f, 0.34f, 0.44f),
                    Reflexion = 0.65f };
            if (Contient(s, "foret", "clairiere", "nid", "racines"))
                return new Biome { Nom = "forêt verte douce",
                    BrumeJour = new Color(0.70f, 0.80f, 0.72f),
                    Densite = 0.0042f,
                    TeinteSoleil = new Color(0.98f, 1.04f, 0.90f),
                    AmbientCiel = new Color(0.56f, 0.68f, 0.56f),
                    AmbientEquateur = new Color(0.47f, 0.56f, 0.44f),
                    AmbientSol = new Color(0.32f, 0.40f, 0.30f),
                    Reflexion = 0.6f };
            if (Contient(s, "pierres", "carriere", "tombe",
                         "falaises"))
                return new Biome { Nom = "pierre grise chaude",
                    BrumeJour = new Color(0.76f, 0.76f, 0.74f),
                    Densite = 0.0034f,
                    TeinteSoleil = new Color(1.03f, 0.99f, 0.90f),
                    AmbientCiel = new Color(0.62f, 0.64f, 0.66f),
                    AmbientEquateur = new Color(0.54f, 0.53f, 0.50f),
                    AmbientSol = new Color(0.40f, 0.38f, 0.34f),
                    Reflexion = 0.55f };
            // Ville/Abords et défaut extérieur : midi doré validé.
            return new Biome { Nom = "ville doré doux",
                BrumeJour = new Color(0.76f, 0.82f, 0.88f),
                Densite = 0.0032f,
                TeinteSoleil = Color.white,
                AmbientCiel = new Color(0.62f, 0.68f, 0.80f),
                AmbientEquateur = new Color(0.56f, 0.54f, 0.48f),
                AmbientSol = new Color(0.42f, 0.38f, 0.32f),
                Reflexion = 0.6f };
        }

        static bool SouterrainOuAccueil(string scene)
        {
            string s = (scene ?? "").ToLowerInvariant();
            return Contient(s, "interieur", "mines", "crypte",
                            "accueil");
        }

        static bool Contient(string s, params string[] fragments)
        {
            foreach (var f in fragments)
                if (s.IndexOf(f, System.StringComparison.Ordinal) >= 0)
                    return true;
            return false;
        }

        static bool SousDave(Transform t)
        {
            for (var c = t; c != null; c = c.parent)
                if (c.name.StartsWith("Dave",
                        System.StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        static void Enregistrer(Object o)
        {
            if (o == null) return;
            EditorUtility.SetDirty(o);
            if (PrefabUtility.IsPartOfPrefabInstance(o))
                PrefabUtility.RecordPrefabInstancePropertyModifications(o);
        }

        // -------------------------------------------------- Appliquer
        [MenuItem(Menu + "cartes/décors (appliquer, scène active)")]
        public static void Appliquer()
        {
            var scene = SceneManager.GetActiveScene();
            string nom = scene.name ?? "";
            var biome = BiomePour(nom);
            bool souterrain = SouterrainOuAccueil(nom);
            int soleilRegle = 0, lumieresLocales = 0, cameras = 0,
                lodRegles = 0, lodRestants = 0, triggers = 0,
                maisonsCol = 0, maisonsAbstenues = 0;
            var notes = new List<string>();

            // Éclairage : 1 directionnelle Soft, ombre douce 0,62 ;
            // locales sans ombres (RTX 3050, patron Z1/lots).
            bool directionnelleVue = false;
            foreach (var l in Object.FindObjectsByType<Light>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(l.transform)) continue;
                if (l.type == LightType.Directional)
                {
                    if (!directionnelleVue && l.gameObject.activeInHierarchy)
                    {
                        directionnelleVue = true;
                        if (l.shadows == LightShadows.Hard)
                            l.shadows = LightShadows.Soft;
                        l.shadowStrength = 0.62f;
                        soleilRegle++;
                    }
                    else if (l.shadows != LightShadows.None)
                    {
                        l.shadows = LightShadows.None;
                        notes.Add("directionnelle surnuméraire " +
                                  "sans ombres : " + l.name);
                    }
                    Enregistrer(l);
                }
                else if (l.shadows != LightShadows.None)
                {
                    l.shadows = LightShadows.None;
                    lumieresLocales++;
                    Enregistrer(l);
                }
            }

            // Ciel/brume/ambient par biome (extérieur seulement :
            // intérieurs/Mines/Crypte/accueil intacts, comme le
            // runtime ciel). Skybox jamais touchée ici.
            if (!souterrain)
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode =
                    FogMode.ExponentialSquared;
                RenderSettings.fogColor = biome.BrumeJour;
                RenderSettings.fogDensity = biome.Densite;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = biome.AmbientCiel;
                RenderSettings.ambientEquatorColor =
                    biome.AmbientEquateur;
                RenderSettings.ambientGroundColor = biome.AmbientSol;
                RenderSettings.ambientIntensity = 1f;
                RenderSettings.reflectionIntensity = biome.Reflexion;

                // Leviers runtime (survivent à AmbianceZoneT2).
                foreach (var amb in Object.FindObjectsByType<
                             AmbianceZoneT2>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
                {
                    if (SousDave(amb.transform) || amb.interieurFixe)
                        continue;
                    amb.brumeJour = biome.BrumeJour;
                    amb.densiteBrumeBase = biome.Densite;
                    amb.teinteSoleil = biome.TeinteSoleil;
                    Enregistrer(amb);
                }
            }

            // Pop-in : far 450, pas d'occlusion non bakée, jamais
            // les caméras d'aperçu UI (targetTexture).
            foreach (var cam in Object.FindObjectsByType<Camera>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(cam.transform) ||
                    cam.targetTexture != null) continue;
                cam.farClipPlane = Mathf.Max(cam.farClipPlane, 450f);
                cam.useOcclusionCulling = false;
                cameras++;
                Enregistrer(cam);
            }

            // Pop-in : LOD cull final 0,15 % + crossfade (lots/Z1).
            foreach (var lod in Object.FindObjectsByType<LODGroup>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(lod.transform)) continue;
                var lods = lod.GetLODs();
                if (lods == null || lods.Length == 0) continue;
                bool change = false;
                for (int i = 0; i < lods.Length; i++)
                {
                    if (i == lods.Length - 1 &&
                        lods[i].screenRelativeTransitionHeight > 0.0015f)
                    {
                        lods[i].screenRelativeTransitionHeight =
                            0.0015f;
                        change = true;
                    }
                    if (lods[i].fadeTransitionWidth < 0.25f)
                    {
                        lods[i].fadeTransitionWidth = 0.25f;
                        change = true;
                    }
                }
                if (change)
                {
                    lod.fadeMode = LODFadeMode.CrossFade;
                    lod.SetLODs(lods);
                    lodRegles++;
                    Enregistrer(lod);
                }
                var relu = lod.GetLODs();
                if (relu.Length > 0 &&
                    relu[relu.Length - 1]
                        .screenRelativeTransitionHeight > 0.004f)
                    lodRestants++;
            }

            // Collisions portails : trigger invisible réarmé dans
            // l'axe du défilé, destination/gate jamais touchés.
            // Ville<->Abords contigus : aucun téléporteur ajouté.
            foreach (var a in Object.FindObjectsByType<
                         PointAncrageMonde>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (a.Type != TypeAncrage.Portail ||
                    SousDave(a.transform)) continue;
                string n = a.Nom ?? "";
                if (nom.IndexOf("VilleAbords",
                        System.StringComparison.OrdinalIgnoreCase) >= 0
                    && (n == "portail_abords" || n == "portail_ville"))
                    continue;
                if (n.IndexOf("interieur",
                        System.StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;
                a.gameObject.SetActive(true);
                a.enabled = true;
                var col = a.GetComponent<BoxCollider>();
                if (col == null)
                    col = a.gameObject.AddComponent<BoxCollider>();
                col.enabled = true;
                col.isTrigger = true;
                if (col.size.sqrMagnitude < 1f)
                {
                    col.size = new Vector3(7.5f, 4f, 7f);
                    col.center = Vector3.up * 2f;
                }
                triggers++;
                Enregistrer(a);
                Enregistrer(col);
            }

            // Collisions maisons sans aucun collider (conservateur).
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(r.transform) ||
                    !r.gameObject.activeInHierarchy) continue;
                string n = r.gameObject.name.ToLowerInvariant();
                if (!Contient(n, "maison", "batiment", "house"))
                    continue;
                if (Contient(n, "toit", "roof", "fenetre", "porte",
                             "window", "door")) continue;
                if (r.GetComponentsInChildren<Collider>(true).Length
                    > 0) continue;
                if (r.bounds.size.y < 2f) continue;
                float tilt = Vector3.Angle(r.transform.up,
                                           Vector3.up);
                if (tilt > 12f && tilt < 80f)
                {
                    maisonsAbstenues++;
                    notes.Add("maison penchée sans collider, " +
                              "abstention : " + r.gameObject.name +
                              " (" + tilt.ToString("0") + "°)");
                    continue;
                }
                var col = r.gameObject.AddComponent<BoxCollider>();
                // Bounds monde -> local (échelle non uniforme
                // compensée axe par axe, yaw porté par le parent).
                var echelle = r.transform.lossyScale;
                var taille = r.bounds.size;
                col.size = new Vector3(
                    taille.x / Mathf.Max(0.01f, Mathf.Abs(echelle.x)),
                    taille.y / Mathf.Max(0.01f, Mathf.Abs(echelle.y)),
                    taille.z / Mathf.Max(0.01f, Mathf.Abs(echelle.z)));
                col.center = r.transform.InverseTransformPoint(
                    r.bounds.center);
                maisonsCol++;
                Enregistrer(col);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[NuitCartes] " + nom + " biome " + biome.Nom +
                (souterrain ? " (souterrain/accueil : brume/ambient" +
                              " intacts)" : "") +
                " — soleil doux " + soleilRegle +
                ", locales sans ombres " + lumieresLocales +
                ", caméras far450 " + cameras +
                ", LOD réglés " + lodRegles +
                " (restants >0,4 % : " + lodRestants + ")" +
                ", triggers portail réarmés " + triggers +
                ", maisons collider ajouté " + maisonsCol +
                ", abstentions " + maisonsAbstenues +
                ". Aucun décor posé, Dave* intact, flags intacts. " +
                "Audit puis Ctrl+S." +
                (notes.Count > 0
                    ? "\n" + string.Join("\n", notes.ToArray())
                    : ""));
        }

        // -------------------------------------------------- Audit
        [MenuItem(Menu + "audit cartes/décors (scène active)")]
        public static void Audit()
        {
            var scene = SceneManager.GetActiveScene();
            string nom = scene.name ?? "";
            var terrain = Object.FindFirstObjectByType<Terrain>();
            int renderers = 0, volants = 0, penches = 0,
                maisonsSansCol = 0, portails = 0, portailsMorts = 0,
                recoltes = 0, effets = 0, rubansTerre = 0,
                lodTropTot = 0, camPopin = 0, dirActives = 0,
                dirSoft = 0, localesOmbres = 0, daveObjets = 0,
                vegPlace = 0;
            var exemples = new List<string>();
            bool neige = Contient(nom.ToLowerInvariant(),
                                  "givre", "lac", "crevasse");

            Transform fontaine = null;
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (t.name.ToLowerInvariant().Contains("fontaine"))
                { fontaine = t; break; }

            foreach (var r in Object.FindObjectsByType<Renderer>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                renderers++;
                if (SousDave(r.transform)) { daveObjets++; continue; }
                string n = r.gameObject.name.ToLowerInvariant();

                // Volants à vérifier (faux positifs nommés :
                // toits, canopées, horizon, étiquettes, motes).
                if (terrain != null && terrain.terrainData != null
                    && !Contient(n, "toit", "roof", "couronne",
                                 "creneau", "lanterne", "etiquette",
                                 "motes", "anneau", "ciel",
                                 "mountain", "horizon", "canopy",
                                 "feuillage", "nuage", "oiseau"))
                {
                    var p = r.bounds.center;
                    float sol = terrain.SampleHeight(p) +
                        terrain.transform.position.y;
                    float ecart = r.bounds.min.y - sol;
                    if (ecart > 0.35f && r.bounds.size.y < 12f)
                    {
                        volants++;
                        if (exemples.Count < 15)
                            exemples.Add("VOLANT? " + r.gameObject.name
                                + " +" + ecart.ToString("0.00") +
                                " m à " + p.x.ToString("0") + "," +
                                p.z.ToString("0"));
                    }
                }

                // Penchés (baked X-90 exempté : angle ~90).
                if (Contient(n, "maison", "arbre", "tree", "rocher",
                             "rock", "porte", "tour", "tower"))
                {
                    float tilt = Vector3.Angle(r.transform.up,
                                               Vector3.up);
                    if (tilt > 12f && tilt < 80f)
                    {
                        penches++;
                        if (exemples.Count < 15)
                            exemples.Add("PENCHÉ " + r.gameObject.name
                                + " " + tilt.ToString("0") + "°");
                    }
                }

                if (Contient(n, "maison", "batiment", "house")
                    && !Contient(n, "toit", "roof", "fenetre",
                                 "porte", "window", "door")
                    && r.bounds.size.y >= 2f
                    && r.GetComponentsInChildren<Collider>(true)
                        .Length == 0)
                    maisonsSansCol++;

                if (Contient(n, "recolte", "minerai", "cristal",
                             "pickup", "filon"))
                    recoltes++;
                if (neige && Contient(n, "chemin_terre",
                                      "berge de glace",
                                      "terre sombre"))
                    rubansTerre++;

                // Place dégagée T1 : végétation près fontaine.
                if (fontaine != null
                    && Contient(n, "buisson", "bush", "herbe",
                                "grass", "haie", "hedge", "arbre",
                                "tree")
                    && Vector3.Distance(
                           new Vector3(r.bounds.center.x, 0f,
                                       r.bounds.center.z),
                           new Vector3(fontaine.position.x, 0f,
                                       fontaine.position.z)) < 14f)
                    vegPlace++;
            }

            foreach (var a in Object.FindObjectsByType<
                         PointAncrageMonde>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (a.Type != TypeAncrage.Portail) continue;
                string n = a.Nom ?? "";
                if (n.IndexOf("interieur",
                        System.StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;
                portails++;
                var col = a.GetComponent<BoxCollider>();
                if (!a.gameObject.activeInHierarchy || col == null
                    || !col.enabled || !col.isTrigger)
                {
                    portailsMorts++;
                    if (exemples.Count < 15)
                        exemples.Add("PORTAIL SANS TRIGGER " + n);
                }
            }

            foreach (var ps in Object.FindObjectsByType<
                         ParticleSystem>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!ps.gameObject.activeInHierarchy ||
                    SousDave(ps.transform)) continue;
                string n = ps.gameObject.name.ToLowerInvariant();
                if (Contient(n, "fontaine", "feu", "brasero",
                             "vapeur", "steam", "motes", "brume",
                             "poudreuse", "pluie", "neige",
                             "pollen", "luciole", "eau"))
                    continue;
                effets++;
                if (exemples.Count < 15)
                    exemples.Add("EFFET NON CLASSÉ " +
                                 ps.gameObject.name);
            }

            foreach (var lod in Object.FindObjectsByType<LODGroup>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                var lods = lod.GetLODs();
                if (lods.Length > 0 && lods[lods.Length - 1]
                        .screenRelativeTransitionHeight > 0.004f)
                    lodTropTot++;
            }
            foreach (var cam in Object.FindObjectsByType<Camera>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (cam.targetTexture == null
                    && (cam.useOcclusionCulling
                        || cam.farClipPlane < 450f))
                    camPopin++;
            foreach (var l in Object.FindObjectsByType<Light>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!l.gameObject.activeInHierarchy) continue;
                if (l.type == LightType.Directional)
                {
                    dirActives++;
                    if (l.shadows == LightShadows.Soft) dirSoft++;
                }
                else if (l.shadows != LightShadows.None)
                    localesOmbres++;
            }

            Debug.Log("[NuitCartes AUDIT] " + nom +
                " — renderers actifs " + renderers +
                " (Dave* " + daveObjets + " intacts)" +
                ", volants à vérifier " + volants +
                ", penchés " + penches +
                ", maisons sans collider " + maisonsSansCol +
                ", portails " + portails +
                " (sans trigger " + portailsMorts + ")" +
                ", récoltes visibles nommées " + recoltes +
                ", effets non classés " + effets +
                ", rubans terre en neige " + rubansTerre +
                ", LOD cull >0,4 % " + lodTropTot +
                ", caméras pop-in " + camPopin +
                ", directionnelles " + dirActives +
                " (Soft " + dirSoft + ")" +
                ", locales avec ombres " + localesOmbres +
                ", végétation place <14 m fontaine " + vegPlace +
                ", brume " + RenderSettings.fogColor +
                " densité " + RenderSettings.fogDensity
                    .ToString("0.0000") +
                ", ambient " + RenderSettings.ambientMode +
                ". Attendus : penchés 0, maisons sans collider 0," +
                " portails sans trigger 0, effets 0, rubans 0," +
                " LOD 0, caméras 0, directionnelle 1 Soft," +
                " locales ombres 0, place 0 (hors bordures)." +
                (exemples.Count > 0
                    ? "\n" + string.Join("\n", exemples.ToArray())
                    : ""));
        }
    }
}
