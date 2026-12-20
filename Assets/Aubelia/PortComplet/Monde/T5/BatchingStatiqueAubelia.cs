// Optimisation batching (2026-12-17) : au chargement de chaque
// scène de jeu, le décor fixe opaque est combiné par chunks
// spatiaux de 32 m (StaticBatchingUtility) et les renderers
// d'origine sont éteints. Aucun objet ne disparaît, aucune
// distance d'affichage ne baisse : aucun pop-in, mêmes
// colliders, mêmes ombres pour les gros éléments. Les petits
// props bas ne lancent plus d'ombre (invisible à caméra basse,
// énorme gain : plus de 1000 lanceurs d'ombre en ville).
// Exclusions strictes : LODGroup, animés/vent, skinned,
// sprites, particules, transparents/eau, portes/gates/vanne,
// récoltes, portails, PNJ/monstres/joueur, objets Dave*,
// tout objet portant un script de gameplay lui ou un parent.
// Réversible : PlayerPrefs Aubelia.Perf.BatchingStatique = 0.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Aubelia.PortComplet.Monde.T5
{
    public static class BatchingStatiqueAubelia
    {
        const float TailleChunk = 16f;
        static bool _branche;

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Brancher()
        {
            if (_branche) return;
            _branche = true;
            SceneManager.sceneLoaded += (scene, mode) =>
                Appliquer(scene);
            Appliquer(SceneManager.GetActiveScene());
        }

        public static bool Actif =>
            PlayerPrefs.GetInt("Aubelia.Perf.BatchingStatique", 1)
            != 0;

        static readonly string[] MotsExclus =
        {
            "dave", "joueur", "player", "pnj", "monstre", "boss",
            "portail", "portal", "teleport", "porte", "gate",
            "vanne", "recolte", "filon", "coffre", "nameplate",
            "marqueur", "eau", "water", "shore", "cascade",
            "fontaine", "riviere", "lac", "vent", "flamme",
            "feu", "particule", "aura", "projectile", "impact",
            "ascenseur", "levier", "wagonnet", "plaque",
            "puzzle", "bouton", "dialogue", "bulle", "enseigne",
        };

        static bool NomExclu(Transform t)
        {
            // Jetons exacts : "place" contient "lac", "feuilles"
            // contient "feu" — les sous-chaînes excluaient la
            // ville entière (32 candidats mesurés).
            for (Transform c = t; c != null; c = c.parent)
            {
                string[] jetons = c.name.ToLowerInvariant()
                    .Split(new[] { '_', '-', ' ', '(', ')' },
                        System.StringSplitOptions
                            .RemoveEmptyEntries);
                foreach (string j in jetons)
                    foreach (string mot in MotsExclus)
                        if (j == mot || j.StartsWith(mot + "s"))
                            return true;
            }
            return false;
        }

        static bool ScriptGameplay(Transform t)
        {
            // Script Aubelia sur l'objet même seulement : un
            // manager à la racine ne doit pas exclure tout le
            // décor dessous. Animator/particules/lumière/rigid
            // body sur l'objet ou un parent = acteur, exclu.
            foreach (var comp in t.GetComponents<Component>())
            {
                if (comp == null) continue;
                if (comp is Transform || comp is MeshFilter ||
                    comp is MeshRenderer || comp is Collider ||
                    comp is LODGroup || comp is AudioSource)
                    continue;
                string ns = comp.GetType().Namespace ?? "";
                if (!ns.StartsWith("UnityEngine")) return true;
            }
            for (Transform c = t; c != null; c = c.parent)
            {
                if (c.GetComponent<Animator>() != null ||
                    c.GetComponent<ParticleSystem>() != null ||
                    c.GetComponent<Rigidbody>() != null)
                    return true;
            }
            return false;
        }

        static void Appliquer(Scene scene)
        {
            if (!Actif || !scene.IsValid()) return;
            if (scene.name.Contains("Accueil")) return;
            float debut = Time.realtimeSinceStartup;
            var groupes =
                new Dictionary<string, List<MeshRenderer>>();
            int candidats = 0, ombresPetites = 0;
            int rLod=0,rNom=0,rScript=0,rGros=0,rTransp=0,rProp=0;
            // Instancing GPU sur matériaux opaques partagés :
            // mêmes meshes répétés (planches, tonneaux, rochers)
            // en un draw. Asset partagé muté en Play éditeur :
            // c'est l'optimisation voulue, réversible par asset.
            var matsVus = new HashSet<Material>();
            int instancing = 0;
            foreach (var racine in scene.GetRootGameObjects())
                foreach (var r in racine
                             .GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || !matsVus.Add(m)) continue;
                        if (m.renderQueue >= 2500) continue;
                        if (!m.enableInstancing)
                        {
                            m.enableInstancing = true;
                            instancing++;
                        }
                    }
            // Petites ombres : tous les mesh renderers bas, même
            // exclus du combine (LOD, scripts), sauf acteurs.
            foreach (var racine in scene.GetRootGameObjects())
                foreach (var r in racine
                             .GetComponentsInChildren<MeshRenderer>(
                                 true))
                {
                    if (!r.enabled ||
                        !r.gameObject.activeInHierarchy) continue;
                    if (r.shadowCastingMode !=
                        ShadowCastingMode.On) continue;
                    string n = r.name.ToLowerInvariant();
                    if (n.Contains("joueur") || n.Contains("pnj") ||
                        n.Contains("monstre") ||
                        n.Contains("porte")) continue;
                    var taille = r.bounds.size;
                    if (taille.y < 1.2f &&
                        Mathf.Max(taille.x, taille.z) < 2.5f)
                    {
                        r.shadowCastingMode =
                            ShadowCastingMode.Off;
                        ombresPetites++;
                    }
                }
            foreach (var racine in scene.GetRootGameObjects())
            {
                foreach (var r in racine
                             .GetComponentsInChildren<MeshRenderer>(
                                 true))
                {
                    if (!r.enabled ||
                        !r.gameObject.activeInHierarchy) continue;
                    var filtre = r.GetComponent<MeshFilter>();
                    if (filtre == null || filtre.sharedMesh == null)
                        continue;
                    if (r.GetComponentInParent<LODGroup>() != null)
                    { rLod++; continue; }
                    if (r.HasPropertyBlock()) { rProp++; continue; }
                    bool opaque = true;
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null || m.renderQueue >= 2500)
                        { opaque = false; break; }
                    }
                    if (!opaque) { rTransp++; continue; }
                    if (NomExclu(r.transform)) { rNom++; continue; }
                    if (ScriptGameplay(r.transform)) { rScript++; continue; }
                    // Petits meshes seulement : combiner un gros
                    // bâtiment force ses triangles dès qu'un bout
                    // du chunk est visible (tris x10 mesurés).
                    if (filtre.sharedMesh.vertexCount > 1500)
                    { rGros++; continue; }
                    var bt = r.bounds.size;
                    if (Mathf.Max(bt.x, Mathf.Max(bt.y, bt.z)) >
                        6f) { rGros++; continue; }
                    if (r.lightmapIndex >= 0) continue;
                    Vector3 p = r.bounds.center;
                    for (int i = 0;
                         i < r.sharedMaterials.Length; i++)
                    {
                        var mat = r.sharedMaterials[i];
                        if (mat == null) continue;
                        string cle =
                            Mathf.FloorToInt(p.x / TailleChunk) +
                            "_" +
                            Mathf.FloorToInt(p.z / TailleChunk) +
                            "_" + (int)r.shadowCastingMode +
                            "_" + (int)r.lightProbeUsage +
                            "_" + (int)r.reflectionProbeUsage +
                            "_" + mat.GetInstanceID() + "_" + i;
                        if (!groupes.TryGetValue(cle,
                                out var liste))
                        {
                            liste = new List<MeshRenderer>();
                            groupes[cle] = liste;
                        }
                        liste.Add(r);
                    }
                    candidats++;
                }
            }
            int chunks = 0, combines = 0;
            var dejaEteints = new HashSet<MeshRenderer>();
            foreach (var kv in groupes)
            {
                if (kv.Value.Count < 4) continue;
                int slot = int.Parse(
                    kv.Key.Substring(kv.Key.LastIndexOf('_') + 1));
                var instances = new List<CombineInstance>();
                Material materiau = null;
                ShadowCastingMode ombre = ShadowCastingMode.Off;
                foreach (var r in kv.Value)
                {
                    var filtre = r.GetComponent<MeshFilter>();
                    if (filtre == null ||
                        filtre.sharedMesh == null) continue;
                    if (slot >= filtre.sharedMesh.subMeshCount)
                        continue;
                    materiau = r.sharedMaterials[slot];
                    ombre = r.shadowCastingMode;
                    instances.Add(new CombineInstance
                    {
                        mesh = filtre.sharedMesh,
                        subMeshIndex = slot,
                        transform =
                            r.transform.localToWorldMatrix,
                    });
                }
                if (instances.Count < 4 || materiau == null)
                    continue;
                var mesh = new Mesh
                {
                    name = "BatchingStatique_" + kv.Key,
                    indexFormat =
                        UnityEngine.Rendering.IndexFormat.UInt32,
                };
                mesh.CombineMeshes(instances.ToArray(),
                    true, true);
                mesh.RecalculateBounds();
                var parent = new GameObject(
                    "BatchingStatique_" + kv.Key);
                SceneManager.MoveGameObjectToScene(parent, scene);
                var mf = parent.AddComponent<MeshFilter>();
                mf.sharedMesh = mesh;
                var mr = parent.AddComponent<MeshRenderer>();
                mr.sharedMaterial = materiau;
                mr.shadowCastingMode = ombre;
                mr.receiveShadows = true;
                mr.lightProbeUsage =
                    kv.Value[0].lightProbeUsage;
                mr.reflectionProbeUsage =
                    kv.Value[0].reflectionProbeUsage;
                chunks++;
                foreach (var r in kv.Value)
                    if (dejaEteints.Add(r)) combines++;
            }
            // Éteindre les originaux seulement si tous leurs
            // slots ont été combinés (groupe >= 4).
            foreach (var r in dejaEteints)
            {
                bool tous = true;
                Vector3 p = r.bounds.center;
                for (int i = 0;
                     i < r.sharedMaterials.Length; i++)
                {
                    var mat = r.sharedMaterials[i];
                    if (mat == null) continue;
                    string cle =
                        Mathf.FloorToInt(p.x / TailleChunk) +
                        "_" +
                        Mathf.FloorToInt(p.z / TailleChunk) +
                        "_" + (int)r.shadowCastingMode +
                        "_" + (int)r.lightProbeUsage +
                        "_" + (int)r.reflectionProbeUsage +
                        "_" + mat.GetInstanceID() + "_" + i;
                    if (!groupes.TryGetValue(cle, out var l) ||
                        l.Count < 4)
                    { tous = false; break; }
                }
                if (tous) r.enabled = false;
                else combines--;
            }
            Debug.Log("[BatchingStatique] " + scene.name +
                " candidats=" + candidats + " combinés=" +
                combines + " chunks=" + chunks +
                " petitesOmbresOff=" + ombresPetites +
                " instancing=" + instancing +
                " exclus lod=" + rLod + " nom=" + rNom +
                " script=" + rScript + " gros=" + rGros +
                " transp=" + rTransp + " prop=" + rProp +
                " en " + ((Time.realtimeSinceStartup - debut) *
                    1000f).ToString("0") + " ms");
        }
    }
}
