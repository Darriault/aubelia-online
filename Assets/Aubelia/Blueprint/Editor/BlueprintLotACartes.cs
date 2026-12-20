// Aubelia Online — Blueprint lot A (2026-12-17) : refaire T1
// Ville/Abords, T2 Forêt, T2 Falaises et T2 Crypte aux mêmes
// consignes que le pilote Z1 Val de Givre validé par Dave
// (Docs/blueprint-pilote-20261217/verification-complete-v11).
//
// Règles tenues, identiques au pilote :
// - scènes séparées existantes, couche additive idempotente sous
//   une racine unique par carte (BlueprintLotA_<carte>), réappliquer
//   remplace la racine, retirer la supprime (limites honnêtes
//   loguées : les réglages hors racine persistent, comme en Z1) ;
// - prefabs/matériaux existants section 1 du blueprint seulement,
//   aucun design par primitives de code, aucun effet de sort en
//   décor, échelle uniforme, ancrage au sol par les bounds ;
// - aucun flag de sauvegarde renommé ni touché (element_env_*,
//   exploration_*, gates des ancrages intacts) : on ne lit que les
//   ancrages PointAncrageMonde posés par les builders, on ne
//   déplace ni ne renomme aucun ancrage ;
// - placements Dave* préservés par ascendance (SousDave) partout,
//   refus si un Dave* vit dans notre racine ;
// - défilés rocheux chemin continu sans rond aux vrais changements
//   de scène (ville <-> Abords contigus : aucun défilé, aucun rond,
//   chemin continu, comme validé) ;
// - pop-in : LOD/cull/terrain/caméras repris du pilote v11,
//   modifications d'instances prefab enregistrées (overrides).
//
// LIMITE NOMMÉE (hors fichiers du lot) : le rond animé + arche
// runtime de CielPortailsForteresseAubelia ne sont supprimés que
// pour T4ValDeGivre et ville/Abords. Tant que ce runtime n'est pas
// généralisé aux cartes du lot A, un rond peut réapparaître en Play
// dans les défilés T1-forêt/T2. L'audit du lot le signale ; le
// correctif exact est dans Docs/blueprint-autres-maps-20261217/
// lotA.md. Même limite pour la composition des packs Falaises
// (DirecteurCombatT2 mélange loup/dryade au même ancrage) :
// l'audit la nomme pack par pack, la correction vit hors lot.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aubelia.PortComplet.Monde;

namespace Aubelia.Blueprint.Editor
{
    public static partial class BlueprintLotA
    {
        // Dossiers prefabs section 1 (mêmes que le pilote Z1).
        const string Rocks =
            "Assets/Aubelia/StorePacks/PrefabsAubelia/rocks/";
        const string Village =
            "Assets/Aubelia/StorePacks/PrefabsAubelia/village/";
        const string Repli =
            "Assets/Aubelia/StorePacks/PrefabsAubelia/village-repli/";
        const string Fantasy =
            "Assets/Aubelia/AssetsExternesGratuits/" +
            "CC0VillageMontagnes/Prefabs/";

        sealed class Carte
        {
            public string Id;          // t1 / foret / falaises / crypte
            public string Nom;         // libellé lisible
            public string CheminScene;
            public string NomRacine;
            public bool Interieur;     // crypte : défilés réduits
        }

        static readonly Carte[] Cartes =
        {
            new Carte { Id = "t1", Nom = "T1 Ville/Abords",
                CheminScene =
                    "Assets/Scenes/PortComplet/T1VilleAbords.unity",
                NomRacine = "BlueprintLotA_T1VilleAbords" },
            new Carte { Id = "foret", Nom = "T2 Forêt",
                CheminScene =
                    "Assets/Scenes/PortComplet/T2Foret.unity",
                NomRacine = "BlueprintLotA_T2Foret" },
            new Carte { Id = "falaises", Nom = "T2 Falaises",
                CheminScene =
                    "Assets/Scenes/PortComplet/T2Falaises.unity",
                NomRacine = "BlueprintLotA_T2Falaises" },
            new Carte { Id = "crypte", Nom = "T2 Crypte",
                CheminScene =
                    "Assets/Scenes/PortComplet/T2Crypte.unity",
                NomRacine = "BlueprintLotA_T2Crypte",
                Interieur = true },
        };

        static Carte _carte;
        static int _poses, _manquants;
        static readonly List<string> _absents = new List<string>();
        static readonly Dictionary<string, Material> _teintes =
            new Dictionary<string, Material>();

        // ------------------------------------------------ menus
        [MenuItem("Aubelia/Blueprint/Lot A — T1 Ville/Abords (appliquer)")]
        public static void AppliquerT1() { Appliquer(Cartes[0]); }

        [MenuItem("Aubelia/Blueprint/Lot A — T2 Forêt (appliquer)")]
        public static void AppliquerForet() { Appliquer(Cartes[1]); }

        [MenuItem("Aubelia/Blueprint/Lot A — T2 Falaises (appliquer)")]
        public static void AppliquerFalaises() { Appliquer(Cartes[2]); }

        [MenuItem("Aubelia/Blueprint/Lot A — T2 Crypte (appliquer)")]
        public static void AppliquerCrypte() { Appliquer(Cartes[3]); }

        [MenuItem("Aubelia/Blueprint/Lot A — retirer la couche (scène active)")]
        public static void Retirer()
        {
            var carte = CarteDeLaSceneActive();
            if (carte == null)
            {
                EditorUtility.DisplayDialog("Blueprint lot A",
                    "La scène active n'est aucune des 4 cartes du " +
                    "lot A (T1VilleAbords, T2Foret, T2Falaises, " +
                    "T2Crypte) : rien n'a été retiré.", "Compris");
                return;
            }
            _carte = carte;
            var racines = RacinesLotA(carte);
            if (racines.Count == 0)
            {
                Debug.Log("[Blueprint lot A] " + carte.Nom +
                    " : aucune couche à retirer.");
                return;
            }
            if (ContientDave(racines)) return;
            foreach (var r in racines) Object.DestroyImmediate(r);
            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            Debug.Log("[Blueprint lot A] " + carte.Nom + " : " +
                racines.Count + " racine(s) retirée(s). PAS " +
                "entièrement réversible (comme le pilote Z1) : " +
                "persistent hors racine les anciens portails " +
                "piliers/linteau désactivés, les effets de sort " +
                "désactivés, les ancrages de props replacés, les " +
                "ombres coupées, les seuils LOD abaissés, les " +
                "distances terrain et les caméras far 450 m sans " +
                "occlusion. Réactiver/régler à la main dans la " +
                "hiérarchie si besoin ; sauvegarde Dave jamais " +
                "touchée, aucun flag renommé.");
        }

        static Carte CarteDeLaSceneActive()
        {
            string chemin = EditorSceneManager.GetActiveScene().path;
            foreach (var c in Cartes)
                if (c.CheminScene == chemin) return c;
            return null;
        }

        static bool OuvrirScene(Carte carte)
        {
            if (EditorSceneManager.GetActiveScene().path ==
                carte.CheminScene) return true;
            if (!EditorSceneManager
                    .SaveCurrentModifiedScenesIfUserWantsTo())
                return false;
            EditorSceneManager.OpenScene(carte.CheminScene);
            return EditorSceneManager.GetActiveScene().path ==
                   carte.CheminScene;
        }

        static List<GameObject> RacinesLotA(Carte carte)
        {
            var liste = new List<GameObject>();
            foreach (var go in EditorSceneManager.GetActiveScene()
                         .GetRootGameObjects())
                if (go.name == carte.NomRacine) liste.Add(go);
            return liste;
        }

        static bool ContientDave(List<GameObject> racines)
        {
            foreach (var racine in racines)
                foreach (var t in racine
                             .GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("Dave"))
                    {
                        EditorUtility.DisplayDialog(
                            "Blueprint lot A",
                            "La racine lot A contient un objet " +
                            "Dave* (" + t.name + ") : rien n'a " +
                            "été modifié.", "Compris");
                        return true;
                    }
            return false;
        }

        // ------------------------------------------------ appliquer
        static void Appliquer(Carte carte)
        {
            if (!OuvrirScene(carte)) return;
            _carte = carte;
            var anciennes = RacinesLotA(carte);
            if (ContientDave(anciennes)) return;
            foreach (var ancienne in anciennes)
                Object.DestroyImmediate(ancienne);
            if (anciennes.Count > 1)
                Debug.Log("[Blueprint lot A] " + carte.Nom + " : " +
                    anciennes.Count + " racines trouvées " +
                    "(doublons inclus), remplacées par une seule.");

            _poses = 0; _manquants = 0; _absents.Clear();
            var racine = new GameObject(carte.NomRacine);

            int anciensPortails = DesactiverAnciensPortails();
            DefilesEtParvis(racine.transform);
            RecoltesVisibles(racine.transform);
            TerritoiresAnimaux(racine.transform);
            ParvisCheminsHabites(racine.transform);
            int effetsOff = DesactiverEffetsSortDecor();
            int ancrages = CorrigerAncragesProps();
            string perf = PerfEtPopIn();

            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            Debug.Log("[Blueprint lot A] " + carte.Nom +
                " appliqué : " + _poses + " prefab(s) existant(s) " +
                "posé(s), " + anciensPortails + " ancien(s) " +
                "portail(s) piliers/linteau désactivé(s) au profit " +
                "des défilés rocheux, " + effetsOff + " effet(s) " +
                "de sort en décor désactivé(s), " + ancrages +
                " prop(s) flottant(s) ré-ancré(s), " + _manquants +
                " prefab(s) absent(s)" +
                (_absents.Count > 0
                    ? " (" + string.Join(", ", _absents) + ")" : "") +
                ". " + perf + " Sauvegarde la scène (Ctrl+S), " +
                "puis Aubelia > Blueprint > Lot A — audit complet " +
                "(scène active). RAPPEL nommé : le rond runtime " +
                "CielPortails ne connaît encore que Z1 et " +
                "ville/Abords ; voir lotA.md pour le correctif " +
                "runtime hors lot.");
        }

        // ------------------------------------------------ ancrages
        // Position monde d'un ancrage builder par nom ("" si absent :
        // on retombe alors sur les coordonnées DonneesAncrages*).
        static bool PositionAncrage(string nom, out Vector3 position)
        {
            foreach (var a in Object.FindObjectsByType
                         <PointAncrageMonde>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (a.Nom == nom)
                {
                    position = a.transform.position;
                    return true;
                }
            position = Vector3.zero;
            return false;
        }

        static Vector2 CentreSeuil(string ancrage, float x, float z)
        {
            Vector3 p;
            if (PositionAncrage(ancrage, out p))
                return new Vector2(p.x, p.z);
            Debug.LogWarning("[Blueprint lot A] Ancrage " + ancrage +
                " introuvable en scène : coordonnées de repli (" +
                x + ", " + z + ") utilisées.");
            return new Vector2(x, z);
        }

        // Dave* préservé par ascendance, comme le pilote v11.
        static bool SousDave(Transform t)
        {
            for (var x = t; x != null; x = x.parent)
                if (x.name.StartsWith("Dave")) return true;
            return false;
        }

        static bool SousRacineLotA(Transform t)
        {
            for (var x = t; x != null; x = x.parent)
                if (_carte != null && x.name == _carte.NomRacine)
                    return true;
            return false;
        }

        // Modification scriptée d'une instance prefab existante =
        // override enregistré, sinon revert silencieux à la
        // réouverture (leçon pop-in v11).
        static void EnregistrerInstance(Object o)
        {
            if (o == null) return;
            if (PrefabUtility.IsPartOfPrefabInstance(o))
                PrefabUtility
                    .RecordPrefabInstancePropertyModifications(o);
            EditorUtility.SetDirty(o);
        }

        static void EnregistrerModifications(GameObject go)
        {
            if (go == null) return;
            EnregistrerInstance(go);
            foreach (var c in go
                         .GetComponentsInChildren<Component>(true))
                if (c != null) EnregistrerInstance(c);
        }

        static Transform Groupe(Transform parent, string nom)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        // ------------------------------------------------ sol / pose
        // Sol réel : terrain contenant (x,z) d'abord, sinon raycast
        // descendant sur les colliders de la scène (apron au-delà du
        // terrain, dalle Crypte y=0, ponts), triggers et notre
        // propre couche ignorés. Repli 0 logué par l'appelant via
        // l'audit ancrage si l'objet flotte.
        static float Sol(float x, float z)
        {
            foreach (var terrain in Object.FindObjectsByType<Terrain>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                var origine = terrain.transform.position;
                var taille = terrain.terrainData != null
                    ? terrain.terrainData.size : Vector3.zero;
                if (x >= origine.x && x <= origine.x + taille.x &&
                    z >= origine.z && z <= origine.z + taille.z)
                    return terrain.SampleHeight(
                               new Vector3(x, 0f, z)) + origine.y;
            }
            var hits = Physics.RaycastAll(
                new Vector3(x, 80f, z), Vector3.down, 160f,
                ~0, QueryTriggerInteraction.Ignore);
            float meilleur = float.NegativeInfinity;
            foreach (var hit in hits)
            {
                if (SousRacineLotA(hit.transform)) continue;
                if (hit.point.y > 40f) continue; // toit/linteau
                if (hit.point.y > meilleur) meilleur = hit.point.y;
            }
            return float.IsNegativeInfinity(meilleur) ? 0f : meilleur;
        }

        // Pose un prefab existant (premier chemin chargeable de la
        // liste : repli honnête si une variante numérotée manque),
        // échelle UNIFORME vers la hauteur cible, empreinte bornée,
        // ancré au point de sol le plus bas sous l'empreinte.
        static GameObject Poser(Transform parent, string[] chemins,
            float x, float z, float hauteurCible, float yaw)
        {
            GameObject prefab = null;
            string chemin = null;
            foreach (var c in chemins)
            {
                // Dalles modulaires interdites (leçon v4 Z1).
                if (c.Contains("_Block_") || c.Contains("_Square_") ||
                    c.Contains("_Tile_")) continue;
                prefab = AssetDatabase.LoadAssetAtPath<GameObject>(c);
                if (prefab != null) { chemin = c; break; }
            }
            if (prefab == null)
            {
                _manquants++;
                string cle = string.Join(" | ", chemins);
                if (!_absents.Contains(cle)) _absents.Add(cle);
                return null;
            }
            var go = (GameObject)PrefabUtility
                .InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, Sol(x, z), z);
            // Préserver la rotation bakée du prefab (FBX X-90),
            // le yaw tourne autour de cette pose (leçon v3 Z1).
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f)
                * prefab.transform.rotation;
            if (hauteurCible > 0f)
            {
                var bounds = BoundsDe(go);
                if (bounds.size.y > 0.01f)
                {
                    float s = Mathf.Clamp(
                        hauteurCible / bounds.size.y, 0.02f, 8f);
                    go.transform.localScale *= s;
                }
                var bf = BoundsDe(go);
                float empreinte = Mathf.Max(bf.size.x, bf.size.z);
                float plafond = Mathf.Clamp(
                    hauteurCible * 4f, 2.4f, 6.5f);
                if (empreinte > plafond)
                    go.transform.localScale *= plafond / empreinte;
            }
            var b = BoundsDe(go);
            float solBas = Sol(x, z);
            foreach (float cx in new[] { b.min.x, b.max.x })
                foreach (float cz in new[] { b.min.z, b.max.z })
                    solBas = Mathf.Min(solBas, Sol(cx, cz));
            float enfonce = Mathf.Clamp(
                0.06f + b.size.y * 0.04f, 0.06f, 0.35f);
            var p = go.transform.position;
            p.y += solBas - b.min.y - enfonce;
            go.transform.position = p;

            // Décor jamais dynamique, lumières sans ombres,
            // petits props sans cast shadow (budget RTX 3050).
            foreach (var rb in go
                         .GetComponentsInChildren<Rigidbody>(true))
                Object.DestroyImmediate(rb);
            foreach (var r in go
                         .GetComponentsInChildren<Renderer>(true))
                if (b.size.y < 4f)
                    r.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var l in go.GetComponentsInChildren<Light>(true))
                l.shadows = LightShadows.None;
            bool petitProp = b.size.y < 2.5f;
            var flags = StaticEditorFlags.BatchingStatic |
                StaticEditorFlags.OccludeeStatic |
                (petitProp ? 0 : StaticEditorFlags.OccluderStatic);
            foreach (var t in go
                         .GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(
                    t.gameObject,
                    GameObjectUtility.GetStaticEditorFlags(
                        t.gameObject) | flags);
            EnregistrerModifications(go);
            _poses++;
            return go;
        }

        static GameObject Poser(Transform parent, string chemin,
            float x, float z, float hauteurCible, float yaw)
        {
            return Poser(parent, new[] { chemin }, x, z,
                hauteurCible, yaw);
        }

        // Bounds mesh seulement, LOD0 seulement (leçon v3 Z1 :
        // particules et LOD secondaires faussent l'ancrage).
        static Bounds BoundsDe(GameObject go)
        {
            var lod0 = new HashSet<Renderer>();
            foreach (var groupe in go
                         .GetComponentsInChildren<LODGroup>(true))
            {
                var lods = groupe.GetLODs();
                if (lods.Length > 0)
                    foreach (var r in lods[0].renderers)
                        if (r != null) lod0.Add(r);
            }
            bool init = false;
            var bounds = new Bounds(go.transform.position,
                Vector3.zero);
            foreach (var r in go
                         .GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer) &&
                    !(r is SkinnedMeshRenderer)) continue;
                if (lod0.Count > 0 && !lod0.Contains(r) &&
                    r.GetComponentInParent<LODGroup>() != null)
                    continue;
                if (!init) { bounds = r.bounds; init = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (!init)
                return new Bounds(go.transform.position, Vector3.one);
            return bounds;
        }

        // Teinte par clones de matériaux partagés par (matériau,
        // teinte), aucun matériau d'origine modifié (leçon v6 Z1).
        static void Teinter(GameObject go, Color teinte)
        {
            if (go == null) return;
            foreach (var r in go
                         .GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string cle = mats[i].GetInstanceID() + ":" +
                        teinte.r.ToString("0.00") + "," +
                        teinte.g.ToString("0.00") + "," +
                        teinte.b.ToString("0.00");
                    Material clone;
                    if (!_teintes.TryGetValue(cle, out clone) ||
                        clone == null)
                    {
                        clone = new Material(mats[i]);
                        clone.name = mats[i].name +
                            " (teinte lot A)";
                        if (clone.HasProperty("_BaseColor"))
                            clone.SetColor("_BaseColor", teinte);
                        if (clone.HasProperty("_Color"))
                            clone.SetColor("_Color", teinte);
                        clone.enableInstancing = true;
                        _teintes[cle] = clone;
                    }
                    mats[i] = clone;
                }
                r.sharedMaterials = mats;
                r.SetPropertyBlock(null);
                EnregistrerInstance(r);
            }
        }

        // ------------------------------------------------ perf/pop-in
        // Repris du pilote v11 : LOD cull final 0,15 % écran +
        // crossfade enregistrés, terrain détails/arbres 240 m,
        // caméras far 450 m sans occlusion non bakée ni cull par
        // layer, skinned toujours à jour, directionnelle Soft,
        // lumières locales sans ombres, cast off horizon/petits.
        // Asset URP lu et nommé, jamais muté (préréglage runtime).
        static string PerfEtPopIn()
        {
            int points = 0;
            foreach (var l in Object.FindObjectsByType<Light>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(l.transform)) continue;
                if (l.type == LightType.Directional)
                {
                    if (l.shadows == LightShadows.Hard)
                    {
                        l.shadows = LightShadows.Soft;
                        EnregistrerInstance(l);
                    }
                }
                else if (l.shadows != LightShadows.None)
                {
                    l.shadows = LightShadows.None;
                    EnregistrerInstance(l);
                    points++;
                }
            }
            foreach (var r in Object.FindObjectsByType<Renderer>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(r.transform)) continue;
                bool horizon = false;
                for (var x = r.transform; x != null; x = x.parent)
                    if (x.name.Contains("Mountain_L") ||
                        x.name.StartsWith("Store montagnes") ||
                        x.name.StartsWith("Grands décors") ||
                        x.name.StartsWith("Horizon"))
                        horizon = true;
                if ((horizon || r.bounds.size.y < 2.2f) &&
                    r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    EnregistrerInstance(r);
                }
            }

            int lodGroupes = 0, lodSeuils = 0, lodDave = 0;
            var lodRestants = new List<string>();
            foreach (var groupe in Object.FindObjectsByType<LODGroup>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(groupe.transform))
                { lodDave++; continue; }
                var lods = groupe.GetLODs();
                if (lods.Length == 0) continue;
                for (int i = 0; i < lods.Length; i++)
                {
                    float cible = i == lods.Length - 1
                        ? 0.0015f
                        : i == 0 ? 0.10f : 0.035f;
                    if (lods[i].screenRelativeTransitionHeight >
                        cible)
                    {
                        lods[i].screenRelativeTransitionHeight =
                            cible;
                        lodSeuils++;
                    }
                    lods[i].fadeTransitionWidth = 0.25f;
                }
                groupe.SetLODs(lods);
                groupe.fadeMode = LODFadeMode.CrossFade;
                groupe.animateCrossFading = true;
                groupe.RecalculateBounds();
                EnregistrerInstance(groupe);
                var relus = groupe.GetLODs();
                if (relus.Length > 0 &&
                    relus[relus.Length - 1]
                        .screenRelativeTransitionHeight > 0.004f)
                    lodRestants.Add(groupe.name + " (racine " +
                        groupe.transform.root.name + ")");
                lodGroupes++;
            }
            if (lodRestants.Count > 0)
                Debug.LogWarning("[Blueprint lot A] LOD encore " +
                    "culled au-dessus de 0,4 % après retune : " +
                    string.Join(", ", lodRestants));

            int skinned = 0;
            foreach (var r in Object.FindObjectsByType
                         <SkinnedMeshRenderer>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(r.transform)) continue;
                if (!r.updateWhenOffscreen)
                {
                    r.updateWhenOffscreen = true;
                    EnregistrerInstance(r);
                    skinned++;
                }
            }

            int terrains = 0;
            foreach (var terrain in Object.FindObjectsByType<Terrain>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(terrain.transform)) continue;
                terrain.detailObjectDistance = 240f;
                terrain.detailObjectDensity = 1f;
                terrain.treeDistance = 600f;
                terrain.treeBillboardDistance = 240f;
                terrain.treeMaximumFullLODCount = Mathf.Max(
                    terrain.treeMaximumFullLODCount, 512);
                terrain.heightmapPixelError = Mathf.Min(
                    terrain.heightmapPixelError, 3f);
                terrain.basemapDistance = 240f;
                EditorUtility.SetDirty(terrain);
                terrains++;
            }

            int cameras = 0;
            foreach (var cam in Object.FindObjectsByType<Camera>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(cam.transform)) continue;
                cam.farClipPlane = Mathf.Max(cam.farClipPlane, 450f);
                cam.useOcclusionCulling = false;
                cam.layerCullSpherical = false;
                cam.layerCullDistances = new float[32];
                EnregistrerInstance(cam);
                cameras++;
            }

            string urpLu = "asset URP courant introuvable";
            if (GraphicsSettings.currentRenderPipeline
                    is UniversalRenderPipelineAsset urp)
                urpLu = "asset URP « " + urp.name + " » lu sans " +
                    "mutation : ombres " + urp.shadowDistance +
                    " m, cascades " + urp.shadowCascadeCount +
                    ", shadowmap " +
                    urp.mainLightShadowmapResolution + ", MSAA " +
                    urp.msaaSampleCount + ", renderScale " +
                    urp.renderScale + " (cible Moyen runtime : " +
                    "70 m / 2 / 2048 / 2 / 1)";
            return "Perf/pop-in : " + points + " lumière(s) " +
                "locale(s) sans ombres, " + lodGroupes +
                " LODGroup retunés/enregistrés (" + lodSeuils +
                " seuil(s) abaissés, cull final 0,15 %, " +
                lodRestants.Count + " restant(s) >0,4 %, " +
                lodDave + " Dave* intact(s)), " + terrains +
                " terrain(s) détails/arbres 240 m, " + cameras +
                " caméra(s) far 450 m sans occlusion ni cull par " +
                "layer, " + skinned + " skinned toujours actifs. " +
                urpLu + ".";
        }
    }
}
