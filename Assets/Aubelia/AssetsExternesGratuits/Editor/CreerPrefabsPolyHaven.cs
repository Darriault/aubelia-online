using System.IO;
using UnityEditor;
using UnityEngine;

// Assets gratuits Poly Haven CC0 (voir Docs/assets-gratuits-licences-20261215.md).
// Menu : Aubelia > Assets gratuits > Creer prefabs PolyHaven CC0
// Cree materiaux URP Lit + prefabs physiques. Ne touche aucune scene ni
// aucun placement de Dave : poser les prefabs reste un choix de scene.
public static class CreerPrefabsPolyHaven
{
    const string Base = "Assets/Aubelia/AssetsExternesGratuits";

    struct Prop
    {
        public string Id;        // dossier + prefixe fichiers Poly Haven
        public string NomPrefab;
        public bool Poussable;   // Rigidbody + collider convexe
        public float MasseKg;
    }

    static readonly Prop[] Props =
    {
        new Prop { Id = "wine_barrel_01",  NomPrefab = "TonneauVin_PolyHaven", Poussable = true,  MasseKg = 45f },
        new Prop { Id = "wooden_crate_01", NomPrefab = "CaisseBois_PolyHaven", Poussable = true,  MasseKg = 18f },
        new Prop { Id = "rock_07",         NomPrefab = "Rocher_PolyHaven",     Poussable = false, MasseKg = 0f },
    };

    [MenuItem("Aubelia/Assets gratuits/Creer prefabs PolyHaven CC0")]
    public static void Creer()
    {
        Directory.CreateDirectory(Base + "/Materiaux");
        Directory.CreateDirectory(Base + "/Prefabs");
        AssetDatabase.Refresh();

        foreach (var prop in Props)
        {
            var dossier = Base + "/PolyHavenCC0/" + prop.Id;
            var modele = AssetDatabase.LoadAssetAtPath<GameObject>(dossier + "/" + prop.Id + "_2k.fbx");
            if (modele == null)
            {
                Debug.LogWarning("PolyHaven : FBX manquant " + dossier + "/" + prop.Id + "_2k.fbx");
                continue;
            }

            var materiau = CreerMateriau(prop, dossier);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(modele);
            instance.name = prop.NomPrefab;

            foreach (var rendu in instance.GetComponentsInChildren<Renderer>())
                rendu.sharedMaterial = materiau;

            AjouterPhysique(instance, prop);

            var cheminPrefab = Base + "/Prefabs/" + prop.NomPrefab + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(instance, cheminPrefab);
            Object.DestroyImmediate(instance);
            Debug.Log("PolyHaven CC0 : prefab cree " + cheminPrefab);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    static Material CreerMateriau(Prop prop, string dossier)
    {
        ReglerTexture(dossier + "/" + prop.Id + "_diff_2k.jpg", false, true);
        ReglerTexture(dossier + "/" + prop.Id + "_nor_gl_2k.jpg", true, false);
        ReglerTexture(dossier + "/" + prop.Id + "_ao_2k.jpg", false, false);
        ReglerTexture(dossier + "/" + prop.Id + "_metal_smooth_2k.png", false, false);

        var chemin = Base + "/Materiaux/" + prop.NomPrefab + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, chemin);
        }

        m.SetTexture("_BaseMap", Charger(dossier + "/" + prop.Id + "_diff_2k.jpg"));
        m.SetTexture("_BumpMap", Charger(dossier + "/" + prop.Id + "_nor_gl_2k.jpg"));
        m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_BumpScale", 1f);
        m.SetTexture("_OcclusionMap", Charger(dossier + "/" + prop.Id + "_ao_2k.jpg"));
        m.SetFloat("_OcclusionStrength", 1f);
        // Carte derivee : R = metal, A = smoothness (1 - roughness Poly Haven).
        m.SetTexture("_MetallicGlossMap", Charger(dossier + "/" + prop.Id + "_metal_smooth_2k.png"));
        m.EnableKeyword("_METALLICSPECGLOSSMAP");
        m.SetFloat("_Metallic", 1f);
        m.SetFloat("_Smoothness", 1f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void AjouterPhysique(GameObject instance, Prop prop)
    {
        var filtres = instance.GetComponentsInChildren<MeshFilter>();
        foreach (var filtre in filtres)
        {
            if (filtre.sharedMesh == null) continue;
            var collider = filtre.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = filtre.sharedMesh;
            // Convexe seulement si le prop doit bouger (exigence Rigidbody).
            collider.convex = prop.Poussable;
        }

        if (prop.Poussable)
        {
            var corps = instance.AddComponent<Rigidbody>();
            corps.mass = prop.MasseKg;
            corps.linearDamping = 0.15f;
            corps.angularDamping = 0.4f;
            corps.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }
    }

    static Texture2D Charger(string chemin)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
        if (t == null) Debug.LogWarning("PolyHaven : texture manquante " + chemin);
        return t;
    }

    static void ReglerTexture(string chemin, bool normale, bool srgb)
    {
        var imp = AssetImporter.GetAtPath(chemin) as TextureImporter;
        if (imp == null) return;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.mipmapEnabled = true;
        imp.sRGBTexture = srgb;
        if (normale) imp.textureType = TextureImporterType.NormalMap;
        imp.SaveAndReimport();
    }
}
