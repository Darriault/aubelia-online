// Aubelia - Port complet Unity, lot Personnages 3D (2026-12-15).
// Builder ADDITIF: ne reecrit pas Personnage3DBuilder (Idle/Marche/Attaque
// et prefabs heros/heroine/aubergiste restent les siens). Ici:
//  1) clips osseux supplementaires Course/Saut/Nage/Incantation/Touche/Mort
//     + parametres/etats ajoutes au controller existant s'il est present;
//  2) variantes prioritaires maitre-ecuyer / gobelin / slime-seve et
//     corrections textures aubergiste + homme-1 (defauts nommes a l'audit:
//     ventre prune visible, tablier absent, cheveux noirs, tunique foncee);
//  3) prefabs de pieces kits Braise + Voyageur (11 slots) et composant
//     SocketsEquipement pret a poser sur un personnage.
// Les OBJ viennent de PortComplet/Outils/generer_personnages_port_complet.py
// (derives des images Godot). Aucun Play Mode n'a ete valide sur la VM
// (Unity absent): verification sur le PC de Dave.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Aubelia.Personnage3D.PortComplet.Editor
{
    public static class PortCompletPersonnagesBuilder
    {
        const string Base = "Assets/Aubelia/Personnage3D";
        const string PC = Base + "/PortComplet";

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

        static readonly Dictionary<string, string> PartBone = new()
        {
            ["Torse"]="Hips",["Poitrine"]="Hips",["Jupe"]="Hips",["Tablier"]="Hips",
            ["Ventre"]="Hips",["Ceinture"]="Hips",["Cou"]="Neck",["Tete"]="Head",
            ["Cheveux"]="Head",["Barbe"]="Head",["Moustache"]="Head",["Tresse"]="Head",
            ["Oreilles"]="Head",
            ["Bras_L"]="Shoulder_L",["AvantBras_L"]="Elbow_L",["Main_L"]="Hand_L",
            ["Bras_R"]="Shoulder_R",["AvantBras_R"]="Elbow_R",["Main_R"]="Hand_R",
            ["Cuisse_L"]="Hip_L",["Jambe_L"]="Knee_L",["Pied_L"]="Foot_L",
            ["Cuisse_R"]="Hip_R",["Jambe_R"]="Knee_R",["Pied_R"]="Foot_R",
            ["Epee"]="Hand_R",["Corps"]="Hips",
        };

        static Material MatFor(string texName, string texDir)
        {
            string dir = $"{PC}/Materiaux";
            Directory.CreateDirectory(dir);
            string path = $"{dir}/{texName}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader) { name = texName };
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{texDir}/{texName}.png");
            if (tex != null) { mat.mainTexture = tex; mat.SetFloat("_Smoothness", 0.35f); }
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        [MenuItem("Aubelia/Personnages 3D/Port complet - tout construire")]
        public static void BuildAll()
        {
            Directory.CreateDirectory($"{PC}/Prefabs");
            Directory.CreateDirectory($"{PC}/Animations");
            var clips = new[] { CourseClip(), SautClip(), NageClip(),
                                IncantationClip(), ToucheClip(), MortClip() };
            foreach (var c in clips)
            {
                string p = $"{PC}/Animations/{c.name}.anim";
                if (AssetDatabase.LoadAssetAtPath<AnimationClip>(p) == null)
                    AssetDatabase.CreateAsset(c, p);
            }
            EtendreController(clips);

            // Variantes prioritaires (designs Godot)
            BuildVariante("maitre-ecuyer", $"{Base}/Modeles/heros", 1.00f, 1.06f,
                overrides: new() { ["Torse"]="acier_maitre_ecuyer", ["Bras_L"]="acier_maitre_ecuyer",
                    ["Bras_R"]="acier_maitre_ecuyer", ["AvantBras_L"]="acier_maitre_ecuyer",
                    ["AvantBras_R"]="acier_maitre_ecuyer", ["Ceinture"]="acier_maitre_ecuyer" },
                dossierObj: $"{PC}/Modeles/Variantes/maitre-ecuyer");
            BuildVariante("gobelin", $"{Base}/Modeles/heros", 0.55f, 0.95f,
                overrides: null, dossierObj: $"{PC}/Modeles/Variantes/gobelin", sansEpee: true);
            BuildSlime();
            // Corrections textures nommees a l'audit (sprites Godot font foi)
            BuildVariante("aubergiste-corrige", $"{Base}/Modeles/aubergiste", 0.944f, 1.14f,
                overrides: new() { ["Tablier"]="tablier_creme", ["Ventre"]="tablier_creme",
                    ["Torse"]="chemise_tan_aubergiste", ["Bras_L"]="chemise_tan_aubergiste",
                    ["Bras_R"]="chemise_tan_aubergiste", ["Cheveux"]="cheveux_brun_aubergiste",
                    ["Moustache"]="cheveux_brun_aubergiste" }, dossierObj: null);
            BuildVariante("homme-1-corrige", $"{Base}/Modeles/heros", 1.00f, 1.00f,
                overrides: new() { ["Torse"]="tunique_beige_homme1", ["Bras_L"]="tunique_beige_homme1",
                    ["Bras_R"]="tunique_beige_homme1" }, dossierObj: null);

            BuildKitPrefabs("braise");
            BuildKitPrefabs("voyageur");
            AssetDatabase.SaveAssets();
            Debug.Log("[Aubelia] Port complet personnages: clips, variantes, kits Braise/Voyageur construits.");
        }

        static GameObject BuildVariante(string nom, string dossierBase, float s, float w,
            Dictionary<string, string> overrides, string dossierObj, bool sansEpee = false)
        {
            var root = new GameObject($"Personnage3D_{nom}");
            var boneObjs = new Dictionary<string, Transform>();
            foreach (var kv in Bones(s, w))
            {
                var go = new GameObject(kv.Key);
                go.transform.localPosition = kv.Value.Item2;
                go.transform.SetParent(kv.Value.Item1 == null ? root.transform : boneObjs[kv.Value.Item1], false);
                boneObjs[kv.Key] = go.transform;
            }
            boneObjs["Shoulder_L"].localRotation = Quaternion.Euler(0, 0, 9);
            boneObjs["Shoulder_R"].localRotation = Quaternion.Euler(0, 0, -9);

            // pieces de base, remplacees par les OBJ de variante quand ils existent
            var fichiers = new Dictionary<string, string>();
            foreach (string p in Directory.GetFiles(dossierBase, "*.obj"))
                fichiers[Path.GetFileNameWithoutExtension(p)] = p.Replace('\\', '/');
            if (dossierObj != null && Directory.Exists(dossierObj))
                foreach (string p in Directory.GetFiles(dossierObj, "*.obj"))
                    fichiers[Path.GetFileNameWithoutExtension(p)] = p.Replace('\\', '/');

            foreach (var kv in fichiers)
            {
                if (sansEpee && kv.Key == "Epee") continue;
                if (!PartBone.TryGetValue(kv.Key, out string bone)) continue;
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(kv.Value);
                var mf = src != null ? src.GetComponentInChildren<MeshFilter>() : null;
                if (mf == null) { Debug.LogWarning($"[Aubelia] OBJ introuvable: {kv.Value}"); continue; }
                var go = new GameObject(kv.Key);
                go.transform.SetParent(boneObjs[bone], false);
                go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var mr = go.AddComponent<MeshRenderer>();
                if (overrides != null && overrides.TryGetValue(kv.Key, out string tex))
                {
                    var m = MatFor(tex, $"{PC}/Textures");
                    var mats = new Material[mf.sharedMesh.subMeshCount];
                    for (int i = 0; i < mats.Length; i++) mats[i] = m;
                    mr.sharedMaterials = mats;
                }
                else
                {
                    var srcMr = src.GetComponentInChildren<MeshRenderer>();
                    var mats = new Material[mf.sharedMesh.subMeshCount];
                    for (int i = 0; i < mats.Length; i++)
                    {
                        string texName = (srcMr != null && i < srcMr.sharedMaterials.Length
                                          && srcMr.sharedMaterials[i] != null)
                            ? srcMr.sharedMaterials[i].name : "cuir_brun";
                        // textures de variante d'abord, sinon textures Personnage3D
                        mats[i] = File.Exists($"{PC}/Textures/{texName}.png")
                            ? MatFor(texName, $"{PC}/Textures")
                            : MatFor(texName, $"{Base}/Textures");
                    }
                    mr.sharedMaterials = mats;
                }
            }
            var anim = root.AddComponent<Animator>();
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(
                $"{Base}/Animations/Personnage3D.controller");
            if (ctrl != null) anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            root.AddComponent<SocketsEquipement>();
            PrefabUtility.SaveAsPrefabAsset(root, $"{PC}/Prefabs/Personnage3D_{nom}.prefab");
            Object.DestroyImmediate(root);
            return null;
        }

        static void BuildSlime()
        {
            var root = new GameObject("Monstre3D_slime-seve");
            var hips = new GameObject("Hips"); hips.transform.SetParent(root.transform, false);
            foreach (string nomPiece in new[] { "Corps", "Pousse" })
            {
            string obj = $"{PC}/Modeles/Variantes/slime-seve/{nomPiece}.obj";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(obj);
            var mf = src != null ? src.GetComponentInChildren<MeshFilter>() : null;
            if (mf != null)
            {
                var go = new GameObject(nomPiece);
                go.transform.SetParent(hips.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var mr = go.AddComponent<MeshRenderer>();
                var mat = MatFor("slime_seve", $"{PC}/Textures");
                mat.SetFloat("_Smoothness", 0.75f); // gelatineux
                mr.sharedMaterial = mat;
            }
            }
            PrefabUtility.SaveAsPrefabAsset(root, $"{PC}/Prefabs/Monstre3D_slime-seve.prefab");
            Object.DestroyImmediate(root);
        }

        // Pieces de kit -> prefabs individuels; l'assemblage en KitEquipement
        // (slot/os/decalage) suit Donnees/kits-braise-voyageur.json.
        static void BuildKitPrefabs(string kit)
        {
            string dir = $"{PC}/Modeles/Kits/{kit}";
            Directory.CreateDirectory($"{PC}/Prefabs/Kits/{kit}");
            if (!Directory.Exists(dir)) { Debug.LogWarning($"[Aubelia] Kit absent: {dir}"); return; }
            foreach (string p in Directory.GetFiles(dir, "*.obj"))
            {
                string nom = Path.GetFileNameWithoutExtension(p);
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(p.Replace('\\', '/'));
                var mf = src != null ? src.GetComponentInChildren<MeshFilter>() : null;
                if (mf == null) continue;
                var go = new GameObject(nom);
                go.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var mr = go.AddComponent<MeshRenderer>();
                var srcMr = src.GetComponentInChildren<MeshRenderer>();
                var mats = new Material[mf.sharedMesh.subMeshCount];
                for (int i = 0; i < mats.Length; i++)
                {
                    string texName = (srcMr != null && i < srcMr.sharedMaterials.Length
                                      && srcMr.sharedMaterials[i] != null)
                        ? srcMr.sharedMaterials[i].name : $"{kit}-armure-face";
                    mats[i] = MatFor(texName, $"{PC}/Textures");
                }
                mr.sharedMaterials = mats;
                PrefabUtility.SaveAsPrefabAsset(go, $"{PC}/Prefabs/Kits/{kit}/{nom}.prefab");
                Object.DestroyImmediate(go);
            }
        }

        static void EtendreController(AnimationClip[] clips)
        {
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(
                $"{Base}/Animations/Personnage3D.controller");
            if (ctrl == null)
            {
                Debug.LogWarning("[Aubelia] Controller Personnage3D absent: lancer d'abord " +
                    "Aubelia > Personnages 3D > Construire prefabs et animations, puis relancer le port complet.");
                return;
            }
            foreach (var (nom, type) in new[] {
                ("Course", AnimatorControllerParameterType.Bool),
                ("Saut", AnimatorControllerParameterType.Trigger),
                ("Nage", AnimatorControllerParameterType.Bool),
                ("Incantation", AnimatorControllerParameterType.Trigger),
                ("Touche", AnimatorControllerParameterType.Trigger),
                ("Mort", AnimatorControllerParameterType.Trigger) })
            {
                bool existe = false;
                foreach (var p in ctrl.parameters) if (p.name == nom) existe = true;
                if (!existe) ctrl.AddParameter(nom, type);
            }
            var sm = ctrl.layers[0].stateMachine;
            AnimatorState idle = null;
            foreach (var st in sm.states) if (st.state.name == "Idle") idle = st.state;
            foreach (var clip in clips)
            {
                bool existe = false;
                foreach (var st in sm.states) if (st.state.name == clip.name) existe = true;
                if (existe) continue;
                var state = sm.AddState(clip.name);
                state.motion = clip;
                bool boucle = clip.name is "Course" or "Nage";
                if (clip.name is "Course" or "Nage")
                {
                    if (idle != null)
                    {
                        var t = idle.AddTransition(state);
                        t.hasExitTime = false;
                        t.AddCondition(AnimatorConditionMode.If, 0, clip.name);
                    }
                    var retour = state.AddTransition(idle);
                    retour.hasExitTime = false;
                    retour.AddCondition(AnimatorConditionMode.IfNot, 0, clip.name);
                }
                else
                {
                    var t = sm.AddAnyStateTransition(state);
                    t.hasExitTime = false;
                    t.AddCondition(AnimatorConditionMode.If, 0, clip.name);
                    if (clip.name != "Mort" && idle != null)
                    {
                        var retour = state.AddTransition(idle);
                        retour.hasExitTime = true; retour.exitTime = 0.95f;
                    }
                }
                _ = boucle;
            }
            EditorUtility.SetDirty(ctrl);
        }

        // ---- clips osseux (meme convention que Personnage3DBuilder) ----
        static string PathOf(string bone)
        {
            var parent = new Dictionary<string, string>
            {
                ["Hips"]="",["Spine"]="Hips",["Chest"]="Hips/Spine",
                ["Neck"]="Hips/Spine/Chest",["Head"]="Hips/Spine/Chest/Neck",
                ["Shoulder_L"]="Hips/Spine/Chest",["Elbow_L"]="Hips/Spine/Chest/Shoulder_L",
                ["Hand_L"]="Hips/Spine/Chest/Shoulder_L/Elbow_L",
                ["Shoulder_R"]="Hips/Spine/Chest",["Elbow_R"]="Hips/Spine/Chest/Shoulder_R",
                ["Hand_R"]="Hips/Spine/Chest/Shoulder_R/Elbow_R",
                ["Hip_L"]="Hips",["Knee_L"]="Hips/Hip_L",["Foot_L"]="Hips/Hip_L/Knee_L",
                ["Hip_R"]="Hips",["Knee_R"]="Hips/Hip_R",["Foot_R"]="Hips/Hip_R/Knee_R",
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
                string[] props = { "m_LocalRotation.x","m_LocalRotation.y","m_LocalRotation.z","m_LocalRotation.w" };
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

        static AnimationClip CourseClip() => MakeClip("Course", true, new()
        {
            ["Hip_L"] = new[] { (0f,V(-52,0,0)),(0.15f,V(10,0,0)),(0.3f,V(42,0,0)),(0.45f,V(-8,0,0)),(0.6f,V(-52,0,0)) },
            ["Hip_R"] = new[] { (0f,V(42,0,0)),(0.15f,V(-8,0,0)),(0.3f,V(-52,0,0)),(0.45f,V(10,0,0)),(0.6f,V(42,0,0)) },
            ["Knee_L"] = new[] { (0f,V(20,0,0)),(0.15f,V(95,0,0)),(0.3f,V(55,0,0)),(0.45f,V(15,0,0)),(0.6f,V(20,0,0)) },
            ["Knee_R"] = new[] { (0f,V(55,0,0)),(0.15f,V(15,0,0)),(0.3f,V(20,0,0)),(0.45f,V(95,0,0)),(0.6f,V(55,0,0)) },
            ["Shoulder_L"] = new[] { (0f,V(48,0,12)),(0.3f,V(-52,0,12)),(0.6f,V(48,0,12)) },
            ["Shoulder_R"] = new[] { (0f,V(-52,0,-12)),(0.3f,V(48,0,-12)),(0.6f,V(-52,0,-12)) },
            ["Elbow_L"] = new[] { (0f,V(-70,0,0)),(0.3f,V(-95,0,0)),(0.6f,V(-70,0,0)) },
            ["Elbow_R"] = new[] { (0f,V(-95,0,0)),(0.3f,V(-70,0,0)),(0.6f,V(-95,0,0)) },
            ["Chest"] = new[] { (0f,V(14,-8,0)),(0.3f,V(14,8,0)),(0.6f,V(14,-8,0)) },
            ["Hips"] = new[] { (0f,V(6,9,0)),(0.3f,V(6,-9,0)),(0.6f,V(6,9,0)) },
        }, hipsY: new[] { (0f,0.02f),(0.15f,-0.05f),(0.3f,0.02f),(0.45f,-0.05f),(0.6f,0.02f) });

        static AnimationClip SautClip() => MakeClip("Saut", false, new()
        {
            // flexion -> extension (depart arme/corps vers le haut) -> retombee -> reception
            ["Hip_L"] = new[] { (0f,V(0,0,0)),(0.18f,V(-38,0,0)),(0.34f,V(14,0,0)),(0.62f,V(-24,0,0)),(0.8f,V(-30,0,0)),(1f,V(0,0,0)) },
            ["Hip_R"] = new[] { (0f,V(0,0,0)),(0.18f,V(-38,0,0)),(0.34f,V(20,0,0)),(0.62f,V(-10,0,0)),(0.8f,V(-30,0,0)),(1f,V(0,0,0)) },
            ["Knee_L"] = new[] { (0f,V(0,0,0)),(0.18f,V(52,0,0)),(0.34f,V(6,0,0)),(0.62f,V(38,0,0)),(0.8f,V(46,0,0)),(1f,V(0,0,0)) },
            ["Knee_R"] = new[] { (0f,V(0,0,0)),(0.18f,V(52,0,0)),(0.34f,V(10,0,0)),(0.62f,V(22,0,0)),(0.8f,V(46,0,0)),(1f,V(0,0,0)) },
            ["Shoulder_L"] = new[] { (0f,V(0,0,9)),(0.18f,V(34,0,16)),(0.34f,V(-128,0,24)),(0.62f,V(-70,0,30)),(0.8f,V(20,0,18)),(1f,V(0,0,9)) },
            ["Shoulder_R"] = new[] { (0f,V(0,0,-9)),(0.18f,V(34,0,-16)),(0.34f,V(-128,0,-24)),(0.62f,V(-70,0,-30)),(0.8f,V(20,0,-18)),(1f,V(0,0,-9)) },
            ["Chest"] = new[] { (0f,V(0,0,0)),(0.18f,V(16,0,0)),(0.34f,V(-8,0,0)),(0.8f,V(14,0,0)),(1f,V(0,0,0)) },
        }, hipsY: new[] { (0f,0f),(0.18f,-0.16f),(0.34f,0.06f),(0.8f,-0.13f),(1f,0f) });

        static AnimationClip NageClip() => MakeClip("Nage", true, new()
        {
            // crawl: bras alternes, battement de jambes, corps incline (Hips)
            ["Hips"] = new[] { (0f,V(72,0,0)),(0.5f,V(72,0,0)),(1f,V(72,0,0)) },
            ["Shoulder_L"] = new[] { (0f,V(-170,0,10)),(0.25f,V(-80,0,26)),(0.5f,V(40,0,14)),(0.75f,V(-70,0,8)),(1f,V(-170,0,10)) },
            ["Shoulder_R"] = new[] { (0f,V(40,0,-14)),(0.25f,V(-70,0,-8)),(0.5f,V(-170,0,-10)),(0.75f,V(-80,0,-26)),(1f,V(40,0,-14)) },
            ["Elbow_L"] = new[] { (0f,V(-12,0,0)),(0.25f,V(-48,0,0)),(0.5f,V(-20,0,0)),(1f,V(-12,0,0)) },
            ["Elbow_R"] = new[] { (0f,V(-20,0,0)),(0.5f,V(-12,0,0)),(0.75f,V(-48,0,0)),(1f,V(-20,0,0)) },
            ["Hip_L"] = new[] { (0f,V(-16,0,0)),(0.25f,V(14,0,0)),(0.5f,V(-16,0,0)),(0.75f,V(14,0,0)),(1f,V(-16,0,0)) },
            ["Hip_R"] = new[] { (0f,V(14,0,0)),(0.25f,V(-16,0,0)),(0.5f,V(14,0,0)),(0.75f,V(-16,0,0)),(1f,V(14,0,0)) },
            ["Knee_L"] = new[] { (0f,V(10,0,0)),(0.25f,V(26,0,0)),(0.5f,V(10,0,0)),(1f,V(10,0,0)) },
            ["Knee_R"] = new[] { (0f,V(26,0,0)),(0.25f,V(10,0,0)),(0.5f,V(26,0,0)),(1f,V(26,0,0)) },
            ["Head"] = new[] { (0f,V(-38,0,0)),(1f,V(-38,0,0)) },
        }, hipsY: new[] { (0f,0f),(0.5f,0.03f),(1f,0f) });

        static AnimationClip IncantationClip() => MakeClip("Incantation", false, new()
        {
            // arme levee, main libre ouverte vers la cible (depart depuis l'arme, regle Torebia)
            ["Shoulder_R"] = new[] { (0f,V(0,0,-9)),(0.35f,V(-96,0,-28)),(0.8f,V(-104,0,-24)),(1.1f,V(-58,0,8)),(1.4f,V(0,0,-9)) },
            ["Elbow_R"] = new[] { (0f,V(-8,0,0)),(0.35f,V(-38,0,0)),(0.8f,V(-30,0,0)),(1.1f,V(-6,0,0)),(1.4f,V(-8,0,0)) },
            ["Shoulder_L"] = new[] { (0f,V(0,0,9)),(0.35f,V(-64,0,20)),(0.8f,V(-70,0,22)),(1.1f,V(-84,0,10)),(1.4f,V(0,0,9)) },
            ["Elbow_L"] = new[] { (0f,V(-8,0,0)),(0.35f,V(-16,0,0)),(1.1f,V(-4,0,0)),(1.4f,V(-8,0,0)) },
            ["Chest"] = new[] { (0f,V(0,0,0)),(0.35f,V(-4,18,0)),(0.8f,V(-4,14,0)),(1.1f,V(6,-16,0)),(1.4f,V(0,0,0)) },
            ["Head"] = new[] { (0f,V(0,0,0)),(0.35f,V(-8,-10,0)),(1.1f,V(4,6,0)),(1.4f,V(0,0,0)) },
            ["Hip_L"] = new[] { (0f,V(0,0,0)),(0.35f,V(-14,0,0)),(1.4f,V(0,0,0)) },
            ["Knee_L"] = new[] { (0f,V(0,0,0)),(0.35f,V(18,0,0)),(1.4f,V(0,0,0)) },
        }, hipsY: new[] { (0f,0f),(0.35f,-0.03f),(1.4f,0f) });

        static AnimationClip ToucheClip() => MakeClip("Touche", false, new()
        {
            ["Chest"] = new[] { (0f,V(0,0,0)),(0.08f,V(-16,10,4)),(0.3f,V(4,0,0)),(0.45f,V(0,0,0)) },
            ["Head"] = new[] { (0f,V(0,0,0)),(0.08f,V(-18,-8,0)),(0.3f,V(4,0,0)),(0.45f,V(0,0,0)) },
            ["Shoulder_L"] = new[] { (0f,V(0,0,9)),(0.08f,V(38,0,26)),(0.45f,V(0,0,9)) },
            ["Shoulder_R"] = new[] { (0f,V(0,0,-9)),(0.08f,V(30,0,-30)),(0.45f,V(0,0,-9)) },
            ["Hip_L"] = new[] { (0f,V(0,0,0)),(0.08f,V(12,0,0)),(0.45f,V(0,0,0)) },
            ["Knee_L"] = new[] { (0f,V(0,0,0)),(0.08f,V(20,0,0)),(0.45f,V(0,0,0)) },
        }, hipsY: new[] { (0f,0f),(0.08f,-0.04f),(0.45f,0f) });

        static AnimationClip MortClip() => MakeClip("Mort", false, new()
        {
            // chute arriere, bras ouverts, reste au sol (pas de retour Idle)
            ["Hips"] = new[] { (0f,V(0,0,0)),(0.35f,V(-38,0,0)),(0.8f,V(-86,0,0)),(1.2f,V(-90,0,0)) },
            ["Chest"] = new[] { (0f,V(0,0,0)),(0.8f,V(-10,0,0)),(1.2f,V(-6,0,0)) },
            ["Head"] = new[] { (0f,V(0,0,0)),(0.8f,V(22,14,0)),(1.2f,V(18,18,0)) },
            ["Shoulder_L"] = new[] { (0f,V(0,0,9)),(0.5f,V(-40,0,52)),(1.2f,V(-16,0,64)) },
            ["Shoulder_R"] = new[] { (0f,V(0,0,-9)),(0.5f,V(-40,0,-52)),(1.2f,V(-16,0,-64)) },
            ["Elbow_L"] = new[] { (0f,V(-8,0,0)),(1.2f,V(-24,0,0)) },
            ["Elbow_R"] = new[] { (0f,V(-8,0,0)),(1.2f,V(-24,0,0)) },
            ["Hip_L"] = new[] { (0f,V(0,0,0)),(0.8f,V(-8,0,4)),(1.2f,V(-6,0,6)) },
            ["Hip_R"] = new[] { (0f,V(0,0,0)),(0.8f,V(6,0,-4)),(1.2f,V(4,0,-6)) },
            ["Knee_L"] = new[] { (0f,V(0,0,0)),(0.8f,V(16,0,0)),(1.2f,V(12,0,0)) },
        }, hipsY: new[] { (0f,0f),(0.35f,-0.22f),(0.8f,-0.78f),(1.2f,-0.82f) });
    }
}
#endif
