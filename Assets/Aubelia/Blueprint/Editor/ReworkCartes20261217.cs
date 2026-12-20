// Rework polish cartes (2026-12-17 soir) : couche additive
// idempotente Rework20261217, une carte à la fois via fichier
// ReworkCartes.trigger (ligne 1 = nom de scène). Backup daté de
// la scène fait côté PowerShell AVANT le trigger. Aucun design
// par primitives : seuls des prefabs existants du projet sont
// posés (rochers, arbres, buissons, tonneaux, caisses,
// clôtures, lanternes, souches, champignons, cristaux selon
// biome), en bordures et près du décor existant, jamais dans
// les chemins, la place, les portails, les spawns ou les
// portes. Éclairage : 1 directionnelle Soft 0,62, locales sans
// ombres. Terrain : distances d'affichage longues (anti
// pop-in). Audit chiffré journalisé, scène sauvegardée,
// retour T5Accueil. Placements Dave* jamais touchés.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Aubelia.Blueprint.Editor
{
    [InitializeOnLoad]
    public static class ReworkCartes20261217
    {
        static double _prochain;
        static string Racine =>
            Directory.GetParent(Application.dataPath).FullName;

        static ReworkCartes20261217()
        {
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            double t = EditorApplication.timeSinceStartup;
            if (t < _prochain) return;
            _prochain = t + 2.0;
            if (EditorApplication.isPlaying ||
                EditorApplication.isCompiling) return;
            string trigger = Path.Combine(Racine,
                "ReworkCartes.trigger");
            if (!File.Exists(trigger)) return;
            string[] lignes = File.ReadAllLines(trigger);
            try { File.Delete(trigger); } catch { }
            if (lignes.Length == 0) return;
            string nom = lignes[0].Trim();
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (!s.enabled) continue;
                if (Path.GetFileNameWithoutExtension(s.path) != nom)
                    continue;
                EditorSceneManager.OpenScene(s.path,
                    OpenSceneMode.Single);
                Appliquer(nom);
                EditorSceneManager.SaveOpenScenes();
                EditorSceneManager.OpenScene(
                    "Assets/Scenes/PortComplet/T5Accueil.unity",
                    OpenSceneMode.Single);
                return;
            }
            Debug.LogError("[Rework] Scène introuvable : " + nom);
        }

        static void Log(string dossier, string s)
        {
            try
            {
                File.AppendAllText(Path.Combine(dossier,
                    "journal.txt"),
                    DateTime.Now.ToString("HH:mm:ss ") + s + "\n");
            }
            catch { }
            Debug.Log("[Rework] " + s);
        }

        static bool SousDave(Transform t)
        {
            for (var c = t; c != null; c = c.parent)
                if (c.name.StartsWith("Dave",
                        StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        static string[] MotifsPour(string scene)
        {
            string s = scene.ToLowerInvariant();
            if (s.Contains("interieur"))
                return new[] { "barrel", "crate", "lantern",
                    "bucket", "stool", "chair", "table",
                    "bookshelf", "pot" };
            if (s.Contains("mines") || s.Contains("crypte") ||
                s.Contains("tombe") || s.Contains("carriere"))
                return new[] { "rock", "crystal", "barrel",
                    "crate", "lantern", "mushroom", "stalagmite",
                    "ore", "gem" };
            if (s.Contains("givre") || s.Contains("lac") ||
                s.Contains("crevasse"))
                return new[] { "pine", "rock", "stump",
                    "snow", "crystal", "bush" };
            if (s.Contains("braise") || s.Contains("cendre") ||
                s.Contains("fournaise"))
                return new[] { "rock", "dead", "stump",
                    "crystal", "barrel", "crate" };
            if (s.Contains("marais") || s.Contains("tourbiere") ||
                s.Contains("voile"))
                return new[] { "dead", "mushroom", "bush",
                    "rock", "stump", "reed" };
            if (s.Contains("ville"))
                return new[] { "barrel", "crate", "fence",
                    "lantern", "stump", "bush", "cart",
                    "bucket" };
            return new[] { "tree", "bush", "rock", "stump",
                "mushroom", "fern", "flower" };
        }

        static List<GameObject> PrefabsPour(string scene)
        {
            var motifs = MotifsPour(scene);
            var trouves = new List<GameObject>();
            var vus = new HashSet<string>();
            foreach (string guid in AssetDatabase.FindAssets(
                         "t:Prefab"))
            {
                string chemin = AssetDatabase.GUIDToAssetPath(guid);
                string nom = Path.GetFileNameWithoutExtension(
                    chemin).ToLowerInvariant();
                bool ok = false;
                foreach (string m in motifs)
                    if (nom.Contains(m)) { ok = true; break; }
                if (!ok) continue;
                // Exclure acteurs, VFX, UI, démos, personnages.
                if (nom.Contains("joueur") ||
                    nom.Contains("player") ||
                    nom.Contains("pnj") ||
                    nom.Contains("monstre") ||
                    nom.Contains("boss") ||
                    nom.Contains("vfx") ||
                    nom.Contains("effect") ||
                    nom.Contains("demo") ||
                    nom.Contains("canvas") ||
                    nom.Contains("sculpte") ||
                    nom.Contains("classe_") ||
                    nom.Contains("aura") ||
                    nom.Contains("projectile"))
                    continue;
                var prefab = AssetDatabase.LoadAssetAtPath
                    <GameObject>(chemin);
                if (prefab == null) continue;
                if (prefab.GetComponentInChildren<Renderer>() ==
                    null) continue;
                if (prefab.GetComponentInChildren<Animator>() !=
                    null) continue;
                if (!vus.Add(nom)) continue;
                trouves.Add(prefab);
                if (trouves.Count >= 40) break;
            }
            return trouves;
        }

        static Bounds Bornes(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return new Bounds(go.transform.position,
                    Vector3.zero);
            Bounds b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        static float SolY(Vector3 p, Terrain terrain)
        {
            if (terrain != null)
                return terrain.SampleHeight(p) +
                       terrain.transform.position.y;
            if (Physics.Raycast(p + Vector3.up * 30f,
                    Vector3.down, out var hit, 60f,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore))
                return hit.point.y;
            return p.y;
        }

        static void Appliquer(string nom)
        {
            string dossier = Path.Combine(Racine, "Captures",
                "rework-cartes-20261217");
            Directory.CreateDirectory(dossier);
            var scene = SceneManager.GetActiveScene();
            Log(dossier, "=== " + nom + " début rework");

            // Retirer ancienne couche (idempotent).
            foreach (var racine in scene.GetRootGameObjects())
                if (racine.name == "Rework20261217")
                    UnityEngine.Object.DestroyImmediate(racine);

            // Éclairage : 1 directionnelle Soft 0,62.
            int dirVues = 0, dirEteintes = 0, locales = 0;
            foreach (var l in UnityEngine.Object
                         .FindObjectsByType<Light>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
            {
                if (SousDave(l.transform)) continue;
                if (l.type == LightType.Directional)
                {
                    if (l.gameObject.activeInHierarchy)
                    {
                        dirVues++;
                        if (dirVues == 1)
                        {
                            l.shadows = LightShadows.Soft;
                            l.shadowStrength = 0.62f;
                        }
                        else
                        {
                            l.enabled = false;
                            dirEteintes++;
                            Log(dossier, "Directionnelle en trop" +
                                " éteinte : " + l.name);
                        }
                    }
                }
                else if (l.shadows != LightShadows.None)
                {
                    l.shadows = LightShadows.None;
                    locales++;
                }
            }

            // Terrain : anti pop-in.
            Terrain terrain = UnityEngine.Object
                .FindFirstObjectByType<Terrain>();
            if (terrain != null)
            {
                terrain.detailObjectDistance = 240f;
                terrain.treeDistance = 450f;
                terrain.basemapDistance = 450f;
                terrain.heightmapPixelError = 5f;
                terrain.drawInstanced = true;
                EditorUtility.SetDirty(terrain);
            }

            // Points à éviter : chemins, portails, spawns, portes,
            // fontaine, place.
            var eviter = new List<Vector3>();
            var ancres = new List<Vector3>();
            Bounds monde = new Bounds(Vector3.zero, Vector3.zero);
            bool mondeInit = false;
            foreach (var racine in scene.GetRootGameObjects())
            {
                foreach (var t in racine
                             .GetComponentsInChildren<Transform>(
                                 true))
                {
                    string n = t.name.ToLowerInvariant();
                    if (n.Contains("chemin") || n.Contains("path") ||
                        n.Contains("route") ||
                        n.Contains("portail") ||
                        n.Contains("teleport") ||
                        n.Contains("spawn") ||
                        n.Contains("porte") ||
                        n.Contains("fontaine") ||
                        n.Contains("defile"))
                        eviter.Add(t.position);
                }
                foreach (var r in racine
                             .GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.enabled) continue;
                    if (!mondeInit)
                    { monde = r.bounds; mondeInit = true; }
                    else monde.Encapsulate(r.bounds);
                    string n = r.name.ToLowerInvariant();
                    if (n.Contains("arbre") || n.Contains("tree") ||
                        n.Contains("rocher") || n.Contains("rock") ||
                        n.Contains("buisson") ||
                        n.Contains("bush") ||
                        n.Contains("maison") ||
                        n.Contains("batiment") ||
                        n.Contains("house"))
                        ancres.Add(r.bounds.center);
                }
            }
            Vector3 centre = mondeInit ? monde.center
                : Vector3.zero;
            bool interieur = nom.Contains("Interieur");
            float rayonCentre = nom.Contains("Ville") ? 16f
                : interieur ? 2f : 10f;

            var prefabs = PrefabsPour(nom);
            Log(dossier, nom + " prefabs candidats=" +
                prefabs.Count + " ancres=" + ancres.Count +
                " eviter=" + eviter.Count + " monde=" +
                monde.size.ToString("0"));
            foreach (var p in prefabs)
                Log(dossier, "  prefab " + p.name);

            int cible = nom.Contains("Interieur") ? 12
                : nom.Contains("Mines") ? 30 : 60;
            var racineRework = new GameObject("Rework20261217");
            SceneManager.MoveGameObjectToScene(racineRework, scene);
            var rng = new System.Random(
                nom.GetHashCode() & 0x7fffffff);
            int poses = 0, essais = 0;
            var positions = new List<Vector3>();
            while (poses < cible && essais < cible * 30 &&
                   prefabs.Count > 0)
            {
                essais++;
                Vector3 basePos;
                if (ancres.Count > 0 && rng.NextDouble() < 0.8)
                {
                    basePos = ancres[rng.Next(ancres.Count)];
                    float angle = (float)(rng.NextDouble() *
                        Math.PI * 2);
                    float dist = interieur
                        ? 1.5f + (float)rng.NextDouble() * 1.5f
                        : 3f + (float)rng.NextDouble() * 5f;
                    basePos += new Vector3(
                        Mathf.Cos(angle) * dist, 0,
                        Mathf.Sin(angle) * dist);
                }
                else
                {
                    float angle = (float)(rng.NextDouble() *
                        Math.PI * 2);
                    float rayon = Mathf.Max(monde.size.x,
                        monde.size.z) * 0.38f *
                        (0.7f + (float)rng.NextDouble() * 0.3f);
                    basePos = centre + new Vector3(
                        Mathf.Cos(angle) * rayon, 0,
                        Mathf.Sin(angle) * rayon);
                }
                if (Vector3.Distance(
                        new Vector3(basePos.x, 0, basePos.z),
                        new Vector3(centre.x, 0, centre.z)) <
                    rayonCentre) continue;
                bool tropPres = false;
                foreach (var e in eviter)
                    if (Vector3.Distance(basePos, e) <
                        (interieur ? 2.5f : 6f))
                    { tropPres = true; break; }
                if (tropPres) continue;
                foreach (var p in positions)
                    if (Vector3.Distance(basePos, p) <
                        (interieur ? 1.2f : 3f))
                    { tropPres = true; break; }
                if (tropPres) continue;
                if (Physics.CheckSphere(
                        basePos + Vector3.up * 0.6f,
                        interieur ? 0.45f : 0.9f,
                        Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore))
                    continue;
                var prefab = prefabs[rng.Next(prefabs.Count)];
                var instance = (GameObject)PrefabUtility
                    .InstantiatePrefab(prefab, scene);
                if (instance == null) continue;
                instance.transform.SetParent(
                    racineRework.transform, false);
                float echelle = 0.85f +
                    (float)rng.NextDouble() * 0.4f;
                instance.transform.localScale =
                    prefab.transform.localScale * echelle;
                instance.transform.rotation = Quaternion.Euler(
                    0, (float)rng.NextDouble() * 360f, 0);
                Bounds b = Bornes(instance);
                float sol = SolY(basePos, terrain);
                instance.transform.position = new Vector3(
                    basePos.x,
                    sol - (b.min.y -
                           instance.transform.position.y) - 0.05f,
                    basePos.z);
                // Collider gros éléments, ombre gros seulement,
                // batching statique.
                Bounds b2 = Bornes(instance);
                if (b2.size.y > 1.5f &&
                    instance.GetComponentInChildren<Collider>() ==
                    null)
                {
                    var col = instance.AddComponent<BoxCollider>();
                    col.center = instance.transform
                        .InverseTransformPoint(b2.center);
                    col.size = b2.size;
                }
                foreach (var r in instance
                             .GetComponentsInChildren<Renderer>())
                {
                    r.shadowCastingMode = b2.size.y > 1.5f
                        ? ShadowCastingMode.On
                        : ShadowCastingMode.Off;
                    GameObjectUtility.SetStaticEditorFlags(
                        r.gameObject,
                        StaticEditorFlags.BatchingStatic);
                }
                positions.Add(basePos);
                poses++;
            }
            Log(dossier, nom + " poses=" + poses + "/" + cible +
                " essais=" + essais + " directionnelles=" +
                dirVues + " éteintes=" + dirEteintes +
                " localesSansOmbre=" + locales +
                " terrain=" + (terrain != null));

            // Audit rapide.
            int renderers = 0, penches = 0, portails = 0,
                portailsTrigger = 0;
            foreach (var racine in scene.GetRootGameObjects())
            {
                foreach (var r in racine
                             .GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.enabled) continue;
                    renderers++;
                    float x = Mathf.Abs(
                        r.transform.eulerAngles.x);
                    float z = Mathf.Abs(
                        r.transform.eulerAngles.z);
                    if ((x > 25f && x < 335f) ||
                        (z > 25f && z < 335f)) penches++;
                }
                foreach (var t in racine
                             .GetComponentsInChildren<Transform>(true))
                {
                    string n = t.name.ToLowerInvariant();
                    if (n.Contains("portail") ||
                        n.Contains("teleport"))
                    {
                        portails++;
                        var col = t.GetComponent<Collider>();
                        if (col != null && col.isTrigger)
                            portailsTrigger++;
                    }
                }
            }
            Log(dossier, nom + " audit renderers=" + renderers +
                " penches=" + penches + " portails=" + portails +
                " avecTrigger=" + portailsTrigger);
            Log(dossier, "=== " + nom + " rework terminé");
        }
    }
}
