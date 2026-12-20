using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aubelia.Fontaine;
using Aubelia.Physique;
using Aubelia.Personnage;

// Menus Aubelia > Fontaine :
//  - Installer dans la scene actuelle (remplace le sprite plat par le modele 3D)
//  - Scene de test : place + joueur physique, sauter dans le bassin (Espace)
public static class ConstruireFontaine
{
    const string Base = "Assets/Aubelia/Fontaine";
    // Emplacement de la fontaine dans la ville (meme que ConstruireVille)
    static readonly Vector3 PositionVille = new Vector3(2.6f, 0f, -2.8f);

    static T Charger<T>(string chemin) where T : Object
    {
        var a = AssetDatabase.LoadAssetAtPath<T>(chemin);
        if (a == null) Debug.LogWarning("Fontaine : asset manquant " + chemin);
        return a;
    }

    static void ReglerTexture(string chemin, bool normale = false)
    {
        var imp = AssetImporter.GetAtPath(chemin) as TextureImporter;
        if (imp == null) return;
        imp.wrapMode = TextureWrapMode.Repeat;
        imp.mipmapEnabled = true;
        if (normale) imp.textureType = TextureImporterType.NormalMap;
        imp.SaveAndReimport();
    }

    static Material MateriauPierre()
    {
        Directory.CreateDirectory(Base + "/Materiaux");
        var chemin = Base + "/Materiaux/PierreFontaine.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, chemin);
        }
        ReglerTexture(Base + "/Textures/pierre_fontaine.png");
        ReglerTexture(Base + "/Textures/pierre_fontaine_normal.png", true);
        m.SetTexture("_BaseMap", Charger<Texture2D>(Base + "/Textures/pierre_fontaine.png"));
        m.SetTexture("_BumpMap", Charger<Texture2D>(Base + "/Textures/pierre_fontaine_normal.png"));
        m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_BumpScale", 0.9f);
        m.SetFloat("_Smoothness", 0.32f);   // pierre mouillee pres de l'eau : legers reflets
        m.SetColor("_BaseColor", new Color(1.04f, 1.0f, 0.94f));
        return m;
    }

    static Material MateriauBronze()
    {
        var chemin = Base + "/Materiaux/BronzeFontaine.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null)
        {
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(m, chemin);
        }
        m.SetColor("_BaseColor", new Color(0.42f, 0.30f, 0.16f));
        m.SetFloat("_Metallic", 0.85f);
        m.SetFloat("_Smoothness", 0.55f);
        return m;
    }

    static Material MateriauEau(string nom, float rayon)
    {
        var chemin = Base + "/Materiaux/" + nom + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null)
        {
            m = new Material(Shader.Find("Aubelia/EauFontaine"));
            AssetDatabase.CreateAsset(m, chemin);
        }
        // Correctif 2026-12-15 soir (eau bleu plat en Play) : images
        // generees eau_normal_ripples (ripples convertis en normale,
        // l'ancienne eau_normal etait quasi plate) et mousse_eau
        // (dentelle d'ecume). Valeurs posees explicitement a chaque
        // build sur le materiau EXISTANT (jamais DeleteAsset+recreer :
        // references de scene -> magenta).
        ReglerTexture(Base + "/Textures/eau_normal_ripples.png", true);
        ReglerTexture(Base + "/Textures/mousse_eau.png");
        m.SetTexture("_NormalMap",
            Charger<Texture2D>(Base + "/Textures/eau_normal_ripples.png"));
        m.SetTexture("_MousseMap",
            Charger<Texture2D>(Base + "/Textures/mousse_eau.png"));
        m.SetColor("_CouleurProfonde", new Color(0.05f, 0.32f, 0.40f));
        m.SetColor("_CouleurClaire", new Color(0.22f, 0.58f, 0.72f));
        m.SetColor("_CouleurCiel", new Color(0.66f, 0.80f, 0.92f));
        m.SetFloat("_Vitesse", 0.7f);
        m.SetFloat("_EchelleNormale", 2.6f);
        m.SetFloat("_ForceNormale", 1.6f);
        m.SetFloat("_AmplitudeOndulation", 0.07f);
        m.SetFloat("_Transparence", 0.92f);
        m.SetFloat("_FonduProfondeur", 0.7f);
        m.SetFloat("_Speculaire", 1.8f);
        m.SetFloat("_EcumeImpacts", rayon > 1.5f ? 0.85f : 0.35f);
        m.SetFloat("_RayonBassin", rayon);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material MateriauCaustiques()
    {
        var chemin = Base + "/Materiaux/Caustiques.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null)
        {
            m = new Material(Shader.Find("Aubelia/Caustiques"));
            AssetDatabase.CreateAsset(m, chemin);
        }
        ReglerTexture(Base + "/Textures/caustiques.png");
        m.SetTexture("_CaustiquesMap", Charger<Texture2D>(Base + "/Textures/caustiques.png"));
        return m;
    }

    static GameObject Morceau(Transform parent, string nom, string mesh, Material mat,
                              bool ombre = true)
    {
        var go = new GameObject(nom);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = Charger<Mesh>(Base + "/Modeles/" + mesh);
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = ombre ? ShadowCastingMode.On : ShadowCastingMode.Off;
        r.receiveShadows = true;
        return go;
    }

    /// <summary>Construit la fontaine complete a la position donnee. Retourne la racine.</summary>
    public static GameObject Construire(Vector3 position)
    {
        var racine = new GameObject("Fontaine realiste (3D + eau reactive)");
        racine.transform.position = position;
        // Échelle référence place Dave : bassin Ø ~3,9 m, pas 6,3 m.
        racine.transform.localScale = Vector3.one * 0.62f;

        Morceau(racine.transform, "Pierre (bassin octogonal, colonne, vasque)",
                "fontaine_pierre.obj", MateriauPierre());
        Morceau(racine.transform, "Bornes bronze", "fontaine_bronze.obj", MateriauBronze());
        var eauBassin = Morceau(racine.transform, "Eau bassin (ondulations simulees)",
                "eau_bassin.obj", MateriauEau("EauBassin", 2.92f), ombre: false);
        var eauVasque = Morceau(racine.transform, "Eau vasque haute", "eau_vasque.obj",
                MateriauEau("EauVasque", 0.96f), ombre: false);
        // Caustiques sur le fond (meme disque, descendu au fond +2 cm)
        var caust = Morceau(racine.transform, "Caustiques fond", "eau_bassin.obj",
                            MateriauCaustiques(), ombre: false);
        caust.transform.localPosition = new Vector3(0f, 0.20f - 0.62f, 0f);
        caust.GetComponent<MeshRenderer>().receiveShadows = false;

        // --- Collisions reelles : margelle franchissable au saut, fond, piedestal ---
        var collisions = new GameObject("Collisions");
        collisions.transform.SetParent(racine.transform, false);
        for (int i = 0; i < 8; i++)
        {
            float a = Mathf.PI / 8f + i * Mathf.PI * 0.25f + Mathf.PI * 0.125f;
            var seg = new GameObject("Margelle " + i);
            seg.transform.SetParent(collisions.transform, false);
            seg.transform.localPosition = new Vector3(Mathf.Cos(a) * 3.16f, 0.425f, Mathf.Sin(a) * 3.16f);
            seg.transform.localRotation = Quaternion.Euler(0f, -a * Mathf.Rad2Deg + 90f, 0f);
            var box = seg.AddComponent<BoxCollider>();
            box.size = new Vector3(2.72f, 0.85f, 0.62f);
            seg.AddComponent<SurfaceAuSol>().type = TypeSurface.Pierre;
        }
        var fond = new GameObject("Fond bassin");
        fond.transform.SetParent(collisions.transform, false);
        fond.transform.localPosition = new Vector3(0f, 0.20f - 0.62f, 0f);
        var mc = fond.AddComponent<MeshCollider>();
        mc.sharedMesh = Charger<Mesh>(Base + "/Modeles/eau_bassin.obj");
        fond.AddComponent<SurfaceAuSol>().type = TypeSurface.Pierre;

        var piedestal = new GameObject("Piedestal + colonne");
        piedestal.transform.SetParent(collisions.transform, false);
        var cap = piedestal.AddComponent<CapsuleCollider>();
        cap.radius = 0.98f; cap.height = 1.15f; cap.center = new Vector3(0f, 0.58f, 0f);
        var colonne = new GameObject("Colonne");
        colonne.transform.SetParent(collisions.transform, false);
        var cap2 = colonne.AddComponent<CapsuleCollider>();
        cap2.radius = 0.50f; cap2.height = 2.3f; cap2.center = new Vector3(0f, 1.95f, 0f);
        var vasque = new GameObject("Vasque");
        vasque.transform.SetParent(collisions.transform, false);
        vasque.AddComponent<SphereCollider>().radius = 1.08f;
        vasque.transform.localPosition = new Vector3(0f, 3.02f, 0f);

        // --- Composant eau + audio spatial ---
        var eau = racine.AddComponent<FontaineEau>();
        eau.materiauEauBassin = eauBassin.GetComponent<MeshRenderer>().sharedMaterial;
        eau.materiauEauVasque = eauVasque.GetComponent<MeshRenderer>().sharedMaterial;
        // Le fondu de profondeur de l'eau exige la depth texture URP.
        if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            urp.supportsCameraDepthTexture = true;
        // Sons REELS seulement (regle Dave) : les 6 WAV synthetises
        // de Fontaine/Audio ne sont plus assignes par le builder.
        // Boucle = amb_fontaine (Freesound CC0 mhtaylor67),
        // eclaboussures/pas = pas_eau_1..4 (CC0 Adielees9), voir
        // Audio/CREDITS-AUDIO.md. Retrait des WAV du projet :
        // tranche nettoyage apres verification des scenes PC
        // (references serialisees), jamais en silence ici.
        const string Banque = "Assets/Aubelia/Audio/Resources/AubeliaAudio/";
        eau.boucleFontaine = Charger<AudioClip>(Banque + "amb_fontaine.ogg");
        eau.eclaboussures = new[]
        {
            Charger<AudioClip>(Banque + "pas_eau_1.ogg"),
            Charger<AudioClip>(Banque + "pas_eau_2.ogg"),
            Charger<AudioClip>(Banque + "pas_eau_3.ogg"),
            Charger<AudioClip>(Banque + "pas_eau_4.ogg"),
        };
        eau.pasDansEau = eau.eclaboussures;
        EditorUtility.SetDirty(racine);
        return racine;
    }

    [MenuItem("Aubelia/Fontaine/Installer la fontaine realiste (scene actuelle)")]
    public static void Installer()
    {
        var ancien = GameObject.Find("Fontaine");
        if (ancien != null) Object.DestroyImmediate(ancien);   // sprite plat remplace
        var deja = GameObject.Find("Fontaine realiste (3D + eau reactive)");
        if (deja != null) Object.DestroyImmediate(deja);
        var f = Construire(PositionVille);
        Selection.activeGameObject = f;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Aubelia : fontaine realiste installee a " + PositionVille +
                  " (eau simulee, eclaboussures, son spatial). Sauvegarde la scene (Ctrl+S).");
    }

    [MenuItem("Aubelia/Fontaine/Scene de test (sauter dans le bassin)")]
    public static void SceneTest()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.92f);
        RenderSettings.ambientEquatorColor = new Color(0.85f, 0.78f, 0.62f);
        RenderSettings.ambientGroundColor = new Color(0.45f, 0.40f, 0.30f);
        RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.78f, 0.84f, 0.92f);
        RenderSettings.fogStartDistance = 70f; RenderSettings.fogEndDistance = 180f;

        var soleil = new GameObject("Soleil");
        var l = soleil.AddComponent<Light>();
        l.type = LightType.Directional; l.color = new Color(1f, 0.90f, 0.76f);
        l.intensity = 2.6f; l.shadows = LightShadows.Soft; l.shadowStrength = 0.75f;
        soleil.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

        var sol = GameObject.CreatePrimitive(PrimitiveType.Plane);
        sol.name = "Place (paves)";
        sol.transform.localScale = new Vector3(4f, 1f, 4f);
        var matSol = new Material(MateriauPierre());
        matSol.SetTextureScale("_BaseMap", new Vector2(16f, 16f));
        matSol.SetTextureScale("_BumpMap", new Vector2(16f, 16f));
        sol.GetComponent<MeshRenderer>().sharedMaterial = matSol;
        sol.AddComponent<SurfaceAuSol>().type = TypeSurface.Pierre;

        Construire(Vector3.zero);

        // Joueur physique (moteur existant) : WASD, Shift course, Espace saut
        var joueur = new GameObject("Joueur (physique)");
        joueur.transform.position = new Vector3(0f, 0.05f, -6.5f);
        joueur.AddComponent<CharacterController>();
        joueur.AddComponent<MoteurPhysiquePersonnage>();
        joueur.AddComponent<DirectionalSpriteAnimator>();
        joueur.AddComponent<JoueurFontaineInput>();

        var camGo = new GameObject("Camera Aubelia");
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 20f;                       // regle Dave : FOV 20 / 43 deg
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.66f, 0.79f, 0.94f);
        camGo.tag = "MainCamera";
        camGo.AddComponent<AudioListener>();
        var rig = camGo.AddComponent<CameraAubelia>();
        rig.cible = joueur.transform; rig.distance = 17f;
        camGo.AddComponent<CaptureAubelia>();

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, "Assets/Scenes/FontaineTest.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("Aubelia : scene FontaineTest prete. Play : WASD + Espace pour sauter " +
                  "sur la margelle puis DANS le bassin. F9 = capture.");
    }
}
