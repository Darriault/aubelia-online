// Aubelia - Personnages 3D realistes (prototype)
// Design: model sheets dans Personnage3D/Concept (ancre aubergiste adulte,
// references Ragnarok/Drakantos). Ce script ne fait que l'integration Unity :
// hierarchie d'os, materiaux URP depuis les textures echantillonnees sur l'art,
// prefabs + Animator (Idle / Marche / Attaque) + scene turntable de validation.
// Menu : Aubelia > Personnages 3D > Construire prefabs et animations
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class Personnage3DBuilder
{
    const string Base = "Assets/Aubelia/Personnage3D";

    // Os : nom -> (parent, position locale) — miroir de squelette.json
    static Dictionary<string, (string, Vector3)> Bones(float s, float w) => new()
    {
        ["Hips"] = (null, new Vector3(0, 0.93f * s, 0)),
        ["Spine"] = ("Hips", new Vector3(0, 0.10f * s, 0)),
        ["Chest"] = ("Spine", new Vector3(0, 0.24f * s, 0)),
        ["Neck"] = ("Chest", new Vector3(0, 0.20f * s, 0)),
        ["Head"] = ("Neck", new Vector3(0, 0.09f * s, 0)),
        ["Shoulder_L"] = ("Chest", new Vector3(0.205f * w * s, 0.155f * s, 0)),
        ["Elbow_L"] = ("Shoulder_L", new Vector3(0.035f * s, -0.27f * s, 0)),
        ["Hand_L"] = ("Elbow_L", new Vector3(0.02f * s, -0.25f * s, 0)),
        ["Shoulder_R"] = ("Chest", new Vector3(-0.205f * w * s, 0.155f * s, 0)),
        ["Elbow_R"] = ("Shoulder_R", new Vector3(-0.035f * s, -0.27f * s, 0)),
        ["Hand_R"] = ("Elbow_R", new Vector3(-0.02f * s, -0.25f * s, 0)),
        ["Hip_L"] = ("Hips", new Vector3(0.095f * w * s, -0.03f * s, 0)),
        ["Knee_L"] = ("Hip_L", new Vector3(0, -0.44f * s, 0)),
        ["Foot_L"] = ("Knee_L", new Vector3(0, -0.42f * s, 0)),
        ["Hip_R"] = ("Hips", new Vector3(-0.095f * w * s, -0.03f * s, 0)),
        ["Knee_R"] = ("Hip_R", new Vector3(0, -0.44f * s, 0)),
        ["Foot_R"] = ("Knee_R", new Vector3(0, -0.42f * s, 0)),
    };

    // Partie -> os porteur (texture lue dans squelette.json via le nom de materiau OBJ)
    static readonly Dictionary<string, string> PartBone = new()
    {
        ["Torse"] = "Hips", ["Poitrine"] = "Hips", ["Jupe"] = "Hips", ["Tablier"] = "Hips",
        ["Ventre"] = "Hips", ["Ceinture"] = "Hips", ["Cou"] = "Neck", ["Tete"] = "Head",
        ["Cheveux"] = "Head", ["Barbe"] = "Head", ["Moustache"] = "Head", ["Tresse"] = "Head",
        ["Bras_L"] = "Shoulder_L", ["AvantBras_L"] = "Elbow_L", ["Main_L"] = "Hand_L",
        ["Bras_R"] = "Shoulder_R", ["AvantBras_R"] = "Elbow_R", ["Main_R"] = "Hand_R",
        ["Cuisse_L"] = "Hip_L", ["Jambe_L"] = "Knee_L", ["Pied_L"] = "Foot_L",
        ["Cuisse_R"] = "Hip_R", ["Jambe_R"] = "Knee_R", ["Pied_R"] = "Foot_R",
        ["Epee"] = "Hand_R",
    };

    static Material MatFor(string texName)
    {
        string dir = $"{Base}/Materiaux";
        Directory.CreateDirectory(dir);
        string path = $"{dir}/{texName}.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        mat = new Material(shader) { name = texName };
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Base}/Textures/{texName}.png");
        if (tex != null) { mat.mainTexture = tex; mat.SetFloat("_Smoothness", 0.35f); }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    [MenuItem("Aubelia/Personnages 3D/Construire prefabs et animations")]
    public static void BuildAll()
    {
        Directory.CreateDirectory($"{Base}/Prefabs");
        Directory.CreateDirectory($"{Base}/Animations");
        var clips = new[] { IdleClip(), WalkClip(), AttackClip() };
        foreach (var c in clips)
        {
            string p = $"{Base}/Animations/{c.name}.anim";
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(p) == null)
                AssetDatabase.CreateAsset(c, p);
        }
        var controller = BuildController(clips);
        BuildCharacter("heros", 1.00f, 1.00f, controller);
        BuildCharacter("heroine", 0.933f, 0.88f, controller);
        BuildCharacter("aubergiste", 0.944f, 1.14f, controller);
        AssetDatabase.SaveAssets();
        Debug.Log("[Aubelia] Personnages 3D construits : prefabs + Idle/Marche/Attaque.");
    }

    static void BuildCharacter(string kind, float s, float w, AnimatorController controller)
    {
        var root = new GameObject($"Personnage3D_{kind}");
        var boneObjs = new Dictionary<string, Transform>();
        foreach (var kv in Bones(s, w))
        {
            var go = new GameObject(kv.Key);
            go.transform.localPosition = kv.Value.Item2;
            if (kv.Value.Item1 == null) go.transform.SetParent(root.transform, false);
            else go.transform.SetParent(boneObjs[kv.Value.Item1], false);
            boneObjs[kv.Key] = go.transform;
        }
        // pose de base A-pose douce
        boneObjs["Shoulder_L"].localRotation = Quaternion.Euler(0, 0, 9);
        boneObjs["Shoulder_R"].localRotation = Quaternion.Euler(0, 0, -9);

        string dir = $"{Base}/Modeles/{kind}";
        foreach (string objPath in Directory.GetFiles(dir, "*.obj"))
        {
            string part = Path.GetFileNameWithoutExtension(objPath);
            if (!PartBone.TryGetValue(part, out string bone)) continue;
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(objPath.Replace('\\', '/'));
            if (src == null) { Debug.LogWarning($"[Aubelia] OBJ introuvable : {objPath}"); continue; }
            var mf = src.GetComponentInChildren<MeshFilter>();
            if (mf == null) continue;
            var go = new GameObject(part);
            go.transform.SetParent(boneObjs[bone], false);
            go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
            var mr = go.AddComponent<MeshRenderer>();
            // materiaux : un par sous-mesh, nom = texture (usemtl dans l'OBJ)
            var mats = new Material[mf.sharedMesh.subMeshCount];
            var srcMr = src.GetComponentInChildren<MeshRenderer>();
            for (int i = 0; i < mats.Length; i++)
            {
                string texName = (srcMr != null && i < srcMr.sharedMaterials.Length && srcMr.sharedMaterials[i] != null)
                    ? srcMr.sharedMaterials[i].name : "cuir_brun";
                mats[i] = MatFor(texName);
            }
            mr.sharedMaterials = mats;
        }
        var anim = root.AddComponent<Animator>();
        anim.runtimeAnimatorController = controller;
        anim.applyRootMotion = false;
        PrefabUtility.SaveAsPrefabAsset(root, $"{Base}/Prefabs/Personnage3D_{kind}.prefab");
        Object.DestroyImmediate(root);
    }

    static AnimatorController BuildController(AnimationClip[] clips)
    {
        string path = $"{Base}/Animations/Personnage3D.controller";
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (existing != null) return existing;
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
        ctrl.AddParameter("Vitesse", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Attaque", AnimatorControllerParameterType.Trigger);
        var sm = ctrl.layers[0].stateMachine;
        var idle = sm.AddState("Idle"); idle.motion = clips[0];
        var walk = sm.AddState("Marche"); walk.motion = clips[1];
        var atk = sm.AddState("Attaque"); atk.motion = clips[2];
        sm.defaultState = idle;
        var t1 = idle.AddTransition(walk); t1.hasExitTime = false;
        t1.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Vitesse");
        var t2 = walk.AddTransition(idle); t2.hasExitTime = false;
        t2.AddCondition(AnimatorConditionMode.Less, 0.1f, "Vitesse");
        var t3 = sm.AddAnyStateTransition(atk); t3.hasExitTime = false;
        t3.AddCondition(AnimatorConditionMode.If, 0, "Attaque");
        var t4 = atk.AddTransition(idle); t4.hasExitTime = true; t4.exitTime = 0.95f;
        return ctrl;
    }

    // ---- clips : rotations d'os (degres Euler), chemins relatifs a la racine ----
    static string PathOf(string bone)
    {
        var parent = new Dictionary<string, string>
        {
            ["Hips"] = "", ["Spine"] = "Hips", ["Chest"] = "Hips/Spine",
            ["Neck"] = "Hips/Spine/Chest", ["Head"] = "Hips/Spine/Chest/Neck",
            ["Shoulder_L"] = "Hips/Spine/Chest", ["Elbow_L"] = "Hips/Spine/Chest/Shoulder_L",
            ["Hand_L"] = "Hips/Spine/Chest/Shoulder_L/Elbow_L",
            ["Shoulder_R"] = "Hips/Spine/Chest", ["Elbow_R"] = "Hips/Spine/Chest/Shoulder_R",
            ["Hand_R"] = "Hips/Spine/Chest/Shoulder_R/Elbow_R",
            ["Hip_L"] = "Hips", ["Knee_L"] = "Hips/Hip_L", ["Foot_L"] = "Hips/Hip_L/Knee_L",
            ["Hip_R"] = "Hips", ["Knee_R"] = "Hips/Hip_R", ["Foot_R"] = "Hips/Hip_R/Knee_R",
        };
        string p = parent[bone];
        return p == "" ? bone : p + "/" + bone;
    }

    static AnimationClip MakeClip(string name, bool loop,
        Dictionary<string, (float t, Vector3 euler)[]> keys,
        (float t, float y)[] hipsY = null, float hipsBaseY = 0.93f)
    {
        var clip = new AnimationClip { name = name, frameRate = 30 };
        foreach (var kv in keys)
        {
            var curves = new[] { new AnimationCurve(), new AnimationCurve(),
                                 new AnimationCurve(), new AnimationCurve() };
            Quaternion prev = Quaternion.identity; bool first = true;
            foreach (var (t, e) in kv.Value)
            {
                var q = Quaternion.Euler(e);
                if (!first && Quaternion.Dot(prev, q) < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w);
                first = false; prev = q;
                curves[0].AddKey(t, q.x); curves[1].AddKey(t, q.y);
                curves[2].AddKey(t, q.z); curves[3].AddKey(t, q.w);
            }
            string[] props = { "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w" };
            for (int i = 0; i < 4; i++)
                clip.SetCurve(PathOf(kv.Key), typeof(Transform), props[i], curves[i]);
        }
        if (hipsY != null)
        {
            var c = new AnimationCurve();
            foreach (var (t, y) in hipsY) c.AddKey(t, hipsBaseY + y);
            clip.SetCurve("Hips", typeof(Transform), "m_LocalPosition.y", c);
        }
        if (loop)
        {
            var so = new SerializedObject(clip);
            so.FindProperty("m_AnimationClipSettings.m_LoopTime").boolValue = true;
            so.ApplyModifiedProperties();
        }
        return clip;
    }

    static Vector3 V(float x, float y, float z) => new(x, y, z);

    static AnimationClip IdleClip() => MakeClip("Idle", true, new()
    {
        ["Chest"] = new[] { (0f, V(0, 0, 0)), (1f, V(2, 0, 0)), (2f, V(0, 0, 0)) },
        ["Shoulder_L"] = new[] { (0f, V(0, 0, 9)), (1f, V(2, 0, 10)), (2f, V(0, 0, 9)) },
        ["Shoulder_R"] = new[] { (0f, V(0, 0, -9)), (1f, V(2, 0, -10)), (2f, V(0, 0, -9)) },
        ["Head"] = new[] { (0f, V(0, 0, 0)), (1f, V(0, 4, 0)), (2f, V(0, 0, 0)) },
    });

    static AnimationClip WalkClip() => MakeClip("Marche", true, new()
    {
        // contact / passage / contact oppose / passage : jambes alternent vraiment
        ["Hip_L"] = new[] { (0f, V(-30, 0, 0)), (0.2f, V(4, 0, 0)), (0.4f, V(26, 0, 0)), (0.6f, V(-4, 0, 0)), (0.8f, V(-30, 0, 0)) },
        ["Hip_R"] = new[] { (0f, V(26, 0, 0)), (0.2f, V(-4, 0, 0)), (0.4f, V(-30, 0, 0)), (0.6f, V(4, 0, 0)), (0.8f, V(26, 0, 0)) },
        ["Knee_L"] = new[] { (0f, V(12, 0, 0)), (0.2f, V(42, 0, 0)), (0.4f, V(38, 0, 0)), (0.6f, V(8, 0, 0)), (0.8f, V(12, 0, 0)) },
        ["Knee_R"] = new[] { (0f, V(38, 0, 0)), (0.2f, V(8, 0, 0)), (0.4f, V(12, 0, 0)), (0.6f, V(42, 0, 0)), (0.8f, V(38, 0, 0)) },
        ["Shoulder_L"] = new[] { (0f, V(24, 0, 9)), (0.4f, V(-26, 0, 9)), (0.8f, V(24, 0, 9)) },
        ["Shoulder_R"] = new[] { (0f, V(-26, 0, -9)), (0.4f, V(24, 0, -9)), (0.8f, V(-26, 0, -9)) },
        ["Elbow_L"] = new[] { (0f, V(-18, 0, 0)), (0.4f, V(-26, 0, 0)), (0.8f, V(-18, 0, 0)) },
        ["Elbow_R"] = new[] { (0f, V(-26, 0, 0)), (0.4f, V(-18, 0, 0)), (0.8f, V(-26, 0, 0)) },
        ["Hips"] = new[] { (0f, V(0, 6, 0)), (0.4f, V(0, -6, 0)), (0.8f, V(0, 6, 0)) },
        ["Chest"] = new[] { (0f, V(2, -5, 0)), (0.4f, V(2, 5, 0)), (0.8f, V(2, -5, 0)) },
    }, hipsY: new[] { (0f, 0f), (0.2f, -0.035f), (0.4f, 0f), (0.6f, -0.035f), (0.8f, 0f) });

    static AnimationClip AttackClip() => MakeClip("Attaque", false, new()
    {
        // anticipation (arme levee, torse tourne) -> frappe -> recuperation
        ["Shoulder_R"] = new[] { (0f, V(0, 0, -9)), (0.18f, V(-118, 0, -37)), (0.32f, V(-64, 0, 25)), (0.6f, V(0, 0, -9)) },
        ["Elbow_R"] = new[] { (0f, V(-8, 0, 0)), (0.18f, V(-50, 0, 0)), (0.32f, V(-14, 0, 0)), (0.6f, V(-8, 0, 0)) },
        ["Chest"] = new[] { (0f, V(0, 0, 0)), (0.18f, V(0, 26, 0)), (0.32f, V(6, -34, 0)), (0.6f, V(0, 0, 0)) },
        ["Shoulder_L"] = new[] { (0f, V(0, 0, 9)), (0.18f, V(28, 0, 23)), (0.32f, V(46, 0, 29)), (0.6f, V(0, 0, 9)) },
        ["Hip_L"] = new[] { (0f, V(0, 0, 0)), (0.18f, V(-16, 0, 0)), (0.32f, V(-26, 0, 0)), (0.6f, V(0, 0, 0)) },
        ["Knee_L"] = new[] { (0f, V(0, 0, 0)), (0.32f, V(24, 0, 0)), (0.6f, V(0, 0, 0)) },
        ["Hip_R"] = new[] { (0f, V(0, 0, 0)), (0.32f, V(18, 0, 0)), (0.6f, V(0, 0, 0)) },
    }, hipsY: new[] { (0f, 0f), (0.32f, -0.04f), (0.6f, 0f) });

    [MenuItem("Aubelia/Personnages 3D/Scene turntable de validation")]
    public static void TurntableScene()
    {
        var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
            UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        var ground = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ground.name = "Socle"; ground.transform.localScale = new Vector3(6, 0.1f, 6);
        ground.transform.position = new Vector3(0, -0.1f, 0);
        string[] kinds = { "heros", "heroine", "aubergiste" };
        for (int i = 0; i < kinds.Length; i++)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                $"{Base}/Prefabs/Personnage3D_{kinds[i]}.prefab");
            if (prefab == null) { Debug.LogWarning("Construire les prefabs d'abord."); return; }
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.transform.position = new Vector3((i - 1) * 1.6f, 0, 0);
        }
        var cam = new GameObject("Camera").AddComponent<Camera>();
        cam.transform.position = new Vector3(0, 2.6f, 5.2f);
        cam.transform.LookAt(new Vector3(0, 0.9f, 0));
        cam.fieldOfView = 20f; // FOV valide Aubelia, ne pas rouvrir
        var light = new GameObject("Soleil").AddComponent<Light>();
        light.type = LightType.Directional; light.intensity = 1.6f;
        light.color = new Color(1f, 0.93f, 0.82f);
        light.transform.rotation = Quaternion.Euler(48, -32, 0);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,
            "Assets/Scenes/TurntablePersonnages3D.unity");
    }
}
#endif
