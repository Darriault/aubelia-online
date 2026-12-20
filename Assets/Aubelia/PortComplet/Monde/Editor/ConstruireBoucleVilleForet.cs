// Builder éditeur — tranche 1 du port complet : boucle ville -> Abords -> forêt
// dans UNE scène de validation (zones côte à côte, reliées par routes et
// portails), pour juger textures/routes/échelle en caméra basse avant de
// découper en scènes séparées. Réutilise les builders Corepunk existants par
// réflexion (même contrat que ConstruireSceneCorepunk), SANS les modifier.
// Aucun design par code : sols/routes = images existantes posées sur plans,
// bâtiments/nature = builders existants. Ne touche ni CameraRig.cs ni
// ReglagesAubelia.cs (chantier caméra concurrent) : la caméra posée ici est
// un simple point de vue de validation, à remplacer par le rig officiel.
// Unity absent de la VM : jamais exécuté ici, à lancer sur le PC de Dave.
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T1.Editor;

namespace Aubelia.PortComplet.Monde.Editor
{
    public static class ConstruireBoucleVilleForet
    {
        public const string CheminScene = "Assets/Scenes/PortComplet/ValidationBoucleVilleForet.unity";
        // Centres des 3 zones sur l'axe Z (ville au nord, forêt au sud).
        static readonly (string id, Vector3 centre)[] Boucle = {
            ("ville", new Vector3(0, 0, 55)), ("abords", new Vector3(0, 0, 0)), ("foret", new Vector3(0, 0, -55)),
        };

        [MenuItem("Aubelia/Port complet/Monde/(ancien, ne pas utiliser) Construire validation boucle ville-Abords-forêt")]
        public static void Construire()
        {
            if (!OutilsPoseT1.GardeRebuildScene(CheminScene)) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var racine = new GameObject("PortComplet — Boucle ville/Abords/forêt (validation)");

            SoleilEtBrume(racine.transform);
            foreach (var (id, centre) in Boucle)
            {
                var zone = RegistreZonesAubelia.ParId(id);
                var go = new GameObject("Zone — " + zone.Nom + " [" + id + "]");
                go.transform.SetParent(racine.transform);
                go.transform.position = centre;
                SolEtRoute(go.transform, id);
                Ancrages(go.transform, zone);
                if (id == "ville") AppelerBuilder("ConstruireBatimentsCorepunk", go.transform);
                if (id == "foret") AppelerBuilder("ConstruireNatureCorepunk", go.transform);
            }
            RouteEntre(racine.transform, Boucle[0].centre, Boucle[1].centre);
            RouteEntre(racine.transform, Boucle[1].centre, Boucle[2].centre);
            CameraValidation(racine.transform);

            Directory.CreateDirectory(Path.GetDirectoryName(CheminScene));
            EditorSceneManager.SaveScene(scene, CheminScene);
            Debug.Log("[PortComplet/Monde] Scène de validation sauvée : " + CheminScene +
                      " — juger en Play caméra basse (pitch ~29), saturation contenue, routes lisibles.");
        }

        [MenuItem("Aubelia/Port complet/Monde/Valider le registre des zones")]
        public static void ValiderRegistre()
        {
            int erreurs = 0; var vus = new System.Collections.Generic.HashSet<string>();
            foreach (var z in RegistreZonesAubelia.Toutes)
            {
                if (!vus.Add(z.Id)) { Debug.LogError("Id dupliqué : " + z.Id); erreurs++; }
                foreach (var s in z.Sorties)
                    if (RegistreZonesAubelia.ParId(s.ZoneCible) == null)
                    { Debug.LogError(z.Id + " -> cible inconnue " + s.ZoneCible); erreurs++; }
            }
            Debug.Log("[PortComplet/Monde] Registre : " + RegistreZonesAubelia.Toutes.Length +
                      " zones, " + erreurs + " erreur(s) de graphe.");
        }

        // --- intégration seulement : images existantes sur plans physiques ---
        static void SolEtRoute(Transform parent, string id)
        {
            string tex = id == "ville"
                ? "Assets/Aubelia/Textures/sol_ville.png"
                : "Assets/Aubelia/NaturePeinte/Textures/sol_herbe_peinte.png";
            Plan(parent, "Sol [" + id + "] (image existante)", tex, new Vector3(0, 0, 0), new Vector3(44, 1, 44), 8f);
            Plan(parent, "Route nord-sud [" + id + "] (image existante)",
                 "Assets/Aubelia/NaturePeinte/Textures/sol_chemin_peint.png",
                 new Vector3(0, 0.02f, 0), new Vector3(5, 1, 44), 6f);
        }

        static void RouteEntre(Transform parent, Vector3 a, Vector3 b)
        {
            var milieu = (a + b) / 2f; float longueur = Vector3.Distance(a, b);
            Plan(parent, "Route de liaison (image existante)",
                 "Assets/Aubelia/NaturePeinte/Textures/sol_chemin_peint.png",
                 milieu + Vector3.up * 0.02f, new Vector3(5, 1, longueur), 6f);
        }

        static void Plan(Transform parent, string nom, string cheminTex, Vector3 pos, Vector3 taille, float tuilage)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane); // collider physique inclus
            go.name = nom; go.transform.SetParent(parent);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(taille.x / 10f, 1f, taille.z / 10f);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(cheminTex);
            if (tex == null) { Debug.LogWarning("[PortComplet/Monde] Texture introuvable : " + cheminTex); return; }
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            mat.SetTexture("_BaseMap", tex); mat.SetTexture("_MainTex", tex);
            mat.SetTextureScale("_BaseMap", new Vector2(tuilage, tuilage));
            mat.SetTextureScale("_MainTex", new Vector2(tuilage, tuilage));
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        }

        static void Ancrages(Transform parent, ZoneAubelia zone)
        {
            var dossier = new GameObject("Ancrages [" + zone.Id + "]");
            dossier.transform.SetParent(parent);
            foreach (var a in zone.Ancrages)
            {
                var go = new GameObject(a.Nom);
                go.transform.SetParent(dossier.transform);
                go.transform.localPosition = a.PositionLocale;
                go.transform.localRotation = Quaternion.Euler(0, a.YawDeg, 0);
                var m = go.AddComponent<PointAncrageMonde>();
                m.ZoneId = zone.Id; m.Nom = a.Nom; m.Type = a.Type; m.Note = a.Note;
                if (a.Type == TypeAncrage.Portail)
                {
                    var col = go.AddComponent<BoxCollider>();
                    col.isTrigger = true; col.size = new Vector3(4, 3, 1.5f); col.center = Vector3.up * 1.5f;
                    foreach (var s in zone.Sorties)
                        if (a.Nom.Contains(s.ZoneCible.Split('_')[0]) || zone.Sorties.Length == 1)
                        { m.ZoneCible = s.ZoneCible; m.SpawnCible = s.SpawnCible; m.Gate = s.Gate; break; }
                }
            }
        }

        static void AppelerBuilder(string nomClasse, Transform parent)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            foreach (var t in asm.GetTypes())
            {
                if (t.Name != nomClasse) continue;
                var m = t.GetMethod("Construire", BindingFlags.Public | BindingFlags.Static,
                                    null, new[] { typeof(Transform) }, null)
                     ?? t.GetMethod("Construire", BindingFlags.Public | BindingFlags.Static,
                                    null, Type.EmptyTypes, null);
                if (m == null) continue;
                var r = m.GetParameters().Length == 1 ? m.Invoke(null, new object[] { parent }) : m.Invoke(null, null);
                if (r is GameObject go && go.transform.parent == null) go.transform.SetParent(parent, false);
                Debug.Log("[PortComplet/Monde] Builder réutilisé : " + nomClasse);
                return;
            }
            Debug.LogWarning("[PortComplet/Monde] Builder absent (zone laissée en sols+ancrages) : " + nomClasse);
        }

        static void SoleilEtBrume(Transform parent)
        {
            var go = new GameObject("Soleil chaud (validation)");
            go.transform.SetParent(parent);
            go.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional; l.intensity = 1.15f;
            l.color = new Color(1f, 0.92f, 0.80f); // crème chaud, contraste doux
            l.shadows = LightShadows.Soft;
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.72f, 0.74f, 0.80f); // brume contenue
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.004f;
        }

        static void CameraValidation(Transform parent)
        {
            // Point de vue provisoire seulement — le rig officiel (autre chantier)
            // remplacera ceci ; caméra basse MMORPG par défaut (pitch ~29, FOV 43).
            var go = new GameObject("Caméra validation (provisoire, pas CameraRig)");
            go.transform.SetParent(parent); go.tag = "MainCamera";
            go.transform.position = new Vector3(0, 7.5f, 38f);
            go.transform.rotation = Quaternion.Euler(29f, 180f, 0f);
            var cam = go.AddComponent<Camera>(); cam.fieldOfView = 43f;
        }
    }
}
