// Aubelia - Personnages sculptes v2 correctifs (2026-12-16)
// Base sculptee CC0 Quaternius (Universal Base + Modular Outfits Fantasy +
// Universal Animation Library) + epee/chope CC0 KayKit. Recoloration
// textures Aubelia seulement. Aucun design par code : ce script assemble,
// decoupe les pieces sculptees existantes (corps sous tenue masque,
// moustache taillee dans la barbe, jupe/tablier tailles dans le peplum
// Female_Peasant), materiau URP, cheveux sur os tete, arme en main,
// controller Idle/Marche/Attaque, scene de comparaison.
// Menu : Aubelia > Personnages sculptes > Construire prototype + scene
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static partial class PersonnagesSculptesBuilder
{
    const string Base = "Assets/Aubelia/Personnage3D/Sculpte";

    static Material Mat(string name, string tex, string normal, Color tint,
        bool doubleFace = false, float smoothness = 0.32f)
    {
        string dir = Base + "/Materiaux";
        Directory.CreateDirectory(dir);
        string path = dir + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader) { name = name };
            AssetDatabase.CreateAsset(mat, path);
        }
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(Base + "/Textures/" + tex + ".png");
        if (t != null) mat.mainTexture = t;
        else Debug.LogWarning("[Aubelia] texture introuvable pour "
            + name + " : Textures/" + tex + ".png (ancienne texture "
            + "gardee, tenue a verifier)");
        if (!string.IsNullOrEmpty(normal))
        {
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>(Base + "/Textures/" + normal + ".png");
            if (n != null) { mat.SetTexture("_BumpMap", n); mat.EnableKeyword("_NORMALMAP"); }
        }
        mat.color = tint;
        mat.SetFloat("_Smoothness", smoothness);
        if (doubleFace) mat.SetFloat("_Cull", 0f); // cloth: jupe/tablier visibles des deux cotes
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static Dictionary<string, Transform> OsMap(GameObject root)
    {
        var map = new Dictionary<string, Transform>();
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (!map.ContainsKey(t.name)) map[t.name] = t;
        return map;
    }

    // Signe de l'avant du personnage dans l'espace local des meshes importes
    // (FBX Unity: avant = -Z ou +Z selon l'export). Deduit des os pied/orteil.
    static float SigneAvant(GameObject perso)
    {
        var os = OsMap(perso);
        if (os.TryGetValue("ball_l", out var ball) && os.TryGetValue("foot_l", out var foot))
        {
            float dz = perso.transform.InverseTransformPoint(ball.position).z
                     - perso.transform.InverseTransformPoint(foot.position).z;
            if (Mathf.Abs(dz) > 0.01f) return Mathf.Sign(dz);
        }
        return -1f; // defaut FBX Unity Quaternius observe en scene (rotation 180 face camera)
    }

    static void RebrancherOs(GameObject perso, GameObject inst)
    {
        var os = OsMap(perso);
        foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var bones = smr.bones;
            for (int i = 0; i < bones.Length; i++)
                if (bones[i] != null && os.TryGetValue(bones[i].name, out var b)) bones[i] = b;
            smr.bones = bones;
            if (smr.rootBone != null && os.TryGetValue(smr.rootBone.name, out var rb)) smr.rootBone = rb;
        }
    }

    static void MasquerSquelette(GameObject inst)
    {
        foreach (var t in inst.GetComponentsInChildren<Transform>(true))
            if (t != inst.transform && t.GetComponent<Renderer>() == null &&
                t.GetComponentInChildren<Renderer>() == null)
                t.gameObject.SetActive(false);
    }

    // Copie filtree d'un mesh skinne: ne garde que les triangles acceptes
    // (decoupe d'une piece sculptee existante, aucun design par code).
    // garderTriangle(centroide, osDominant) ; transformer = echelle/offset optionnel.
    static Mesh FiltrerMesh(SkinnedMeshRenderer smr, string nomAsset,
        Func<Vector3, string, bool> garderTriangle,
        Func<Vector3, Vector3> transformer = null)
    {
        var src = smr.sharedMesh;
        var verts = src.vertices;
        var weights = src.boneWeights;
        var bones = smr.bones;
        string OsDominant(int v)
        {
            var w = weights[v];
            int idx = w.boneIndex0; float best = w.weight0;
            if (w.weight1 > best) { best = w.weight1; idx = w.boneIndex1; }
            if (w.weight2 > best) { best = w.weight2; idx = w.boneIndex2; }
            if (w.weight3 > best) { idx = w.boneIndex3; }
            return (idx >= 0 && idx < bones.Length && bones[idx] != null) ? bones[idx].name : "";
        }
        var mesh = new Mesh { name = src.name + "_decoupe" };
        if (transformer != null)
        {
            var tv = new Vector3[verts.Length];
            for (int i = 0; i < verts.Length; i++) tv[i] = transformer(verts[i]);
            mesh.vertices = tv;
        }
        else mesh.vertices = verts;
        mesh.normals = src.normals;
        mesh.uv = src.uv;
        if (src.uv2 != null && src.uv2.Length == verts.Length) mesh.uv2 = src.uv2;
        mesh.boneWeights = weights;
        mesh.bindposes = src.bindposes;
        mesh.subMeshCount = src.subMeshCount;
        int gardes = 0, total = 0;
        var vertsFinal = mesh.vertices;
        bool premier = true;
        var boundsGardes = new Bounds();
        for (int s = 0; s < src.subMeshCount; s++)
        {
            var tris = src.GetTriangles(s);
            var keep = new List<int>();
            for (int i = 0; i + 2 < tris.Length; i += 3)
            {
                total++;
                var c = (verts[tris[i]] + verts[tris[i + 1]] + verts[tris[i + 2]]) / 3f;
                if (garderTriangle(c, OsDominant(tris[i])))
                {
                    keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]);
                    gardes++;
                    for (int k = 0; k < 3; k++)
                    {
                        var v = vertsFinal[tris[i + k]];
                        if (premier) { boundsGardes = new Bounds(v, Vector3.zero); premier = false; }
                        else boundsGardes.Encapsulate(v);
                    }
                }
            }
            mesh.SetTriangles(keep, s);
        }
        if (transformer != null) mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        // Bounds des triangles GARDES seulement : RecalculateBounds
        // inclurait tous les sommets d'origine (transformes), ce qui
        // gonflait la hauteur mesuree en ville et rapetissait
        // aubergiste/heroine (prouve en Play 2026-12-16).
        if (!premier)
        {
            boundsGardes.Expand(0.05f);
            mesh.bounds = boundsGardes;
        }
        else mesh.RecalculateBounds();
        // Sauver en asset: un mesh runtime non enregistre serait perdu au reload du prefab.
        string dir = Base + "/MeshesDecoupes";
        Directory.CreateDirectory(dir);
        string path = dir + "/" + nomAsset + ".asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        Debug.Log($"[Aubelia] decoupe {src.name} -> {path}: {gardes}/{total} triangles, bounds {mesh.bounds}");
        return mesh;
    }

    static void AppliquerMateriaux(GameObject root, Material tenue, Material peau, Material cheveux,
        bool garderCapuche = false, bool garderEpauliere = false)
    {
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
        {
            string rn = r.gameObject.name.ToLowerInvariant();
            // Concept Aubelia: heroine sans capuche ni epauliere argentee.
            // Voyageur/classes a capuche et maitres a epauliere les gardent
            // (definition par prefab, volet PNJ 2026-12-16).
            if ((rn.Contains("hood") && !garderCapuche)
                || (rn.Contains("pauldron") && !garderEpauliere))
            { r.enabled = false; continue; }
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string n = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                if (n.Contains("hair") || n.Contains("eyebrow") || n.Contains("beard")) mats[i] = cheveux;
                else if (n.Contains("skin")) mats[i] = peau;
                else mats[i] = tenue;
            }
            r.sharedMaterials = mats;
        }
    }

    // Cheveux/barbe/sourcils rigges sur l'os tete: rebrancher les bones par nom.
    static void AjouterCheveux(GameObject perso, string fbx, Material cheveux)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Base + "/Modeles/" + fbx + ".fbx");
        if (src == null) { Debug.LogWarning("[Aubelia] cheveux introuvables " + fbx); return; }
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
        inst.name = fbx;
        inst.transform.SetParent(perso.transform, false);
        RebrancherOs(perso, inst);
        foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            smr.sharedMaterial = cheveux;
        MasquerSquelette(inst);
    }

    // Moustache aubergiste: partie haute/devant de la barbe sculptee seulement
    // (seuils relatifs aux bounds du mesh, verifies en rendu local 2026-12-16).
    static void AjouterMoustache(GameObject perso, Material cheveux)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Base + "/Modeles/Hair_Beard.fbx");
        if (src == null) { Debug.LogWarning("[Aubelia] Hair_Beard introuvable"); return; }
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
        inst.name = "Moustache";
        inst.transform.SetParent(perso.transform, false);
        RebrancherOs(perso, inst);
        foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            // Axes mesh FBX importes (prouve en Play 2026-12-16, tablier
            // remonte au torse avant correctif) : z = hauteur, avant = -y
            // (convention Blender), x = lateral. Seuils = QA glTF locale
            // (y_up >= 1,625, avant) transposes.
            Debug.Log("[Aubelia] barbe bounds " + smr.sharedMesh.bounds);
            smr.sharedMesh = FiltrerMesh(smr, perso.name + "_Moustache",
                (c, os) => c.z >= 1.625f && c.y <= -0.02f);
            smr.sharedMaterial = cheveux;
        }
        MasquerSquelette(inst);
    }

    // Les tenues n'ont pas de tete: tete/mains du modele de base seulement.
    // Le reste du corps superhero est decoupe pour ne plus percer la tenue.
    static void AjouterTete(GameObject perso, string fbx, Material peau, Material yeux,
        Material cheveux, bool garderAvantBras)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Base + "/Modeles/" + fbx + ".fbx");
        if (src == null) { Debug.LogWarning("[Aubelia] tete introuvable " + fbx); return; }
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
        inst.name = "Tete";
        inst.transform.SetParent(perso.transform, false);
        RebrancherOs(perso, inst);
        bool GarderOs(string os)
        {
            if (os == "Head" || os == "neck_01" || os == "hand_l" || os == "hand_r") return true;
            if (garderAvantBras && (os == "lowerarm_l" || os == "lowerarm_r")) return true;
            return os.Contains("index") || os.Contains("middle") || os.Contains("ring")
                || os.Contains("pinky") || os.Contains("thumb");
        }
        foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            string matName = smr.sharedMaterial != null
                ? smr.sharedMaterial.name.ToLowerInvariant() : "";
            if (matName.Contains("eye"))
            {
                smr.sharedMaterial = yeux;
            }
            else if (matName.Contains("hair") || matName.Contains("eyebrow"))
            {
                smr.sharedMaterial = cheveux; // sourcils du modele de base
            }
            else
            {
                smr.sharedMesh = FiltrerMesh(smr, perso.name + "_Corps", (c, os) => GarderOs(os));
                smr.sharedMaterial = peau;
            }
        }
        MasquerSquelette(inst);
    }

    // Jupe heroine / tablier aubergiste: peplum sculpte Female_Peasant decoupe
    // (bas du Body) et mis a l'echelle depuis la taille. avantSeulement=true
    // pour le tablier (panneau devant), false pour la jupe (tour complet).
    static void AjouterPeplum(GameObject perso, string nom, Material materiau,
        bool avantSeulement, float facteurY, float echelleXZ)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Base + "/Modeles/Female_Peasant.fbx");
        if (src == null) { Debug.LogWarning("[Aubelia] Female_Peasant introuvable"); return; }
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
        inst.name = nom;
        inst.transform.SetParent(perso.transform, false);
        RebrancherOs(perso, inst);
        foreach (var smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (!smr.gameObject.name.Contains("Body")) { smr.enabled = false; continue; }
            // Axes mesh FBX : z = hauteur, avant = -y (voir moustache).
            // Seuils QA glTF : peplum sous la taille 1,10 m, pivot 1,10,
            // allonge vers le bas (z decroissant), elargi x/y.
            Debug.Log("[Aubelia] peplum source bounds " + smr.sharedMesh.bounds);
            const float pivotZ = 1.10f;
            smr.sharedMesh = FiltrerMesh(smr, perso.name + "_" + nom,
                (c, os) => c.z <= 1.105f && (!avantSeulement || c.y <= 0.015f),
                v => new Vector3(v.x * echelleXZ,
                                 v.y * echelleXZ - 0.012f,
                                 pivotZ - (pivotZ - v.z) * facteurY));
            smr.sharedMaterial = materiau;
            var lb = smr.sharedMesh.bounds;
            // Leger elargissement anti-culling seulement : x3 gonflait
            // la hauteur mesuree par l'integration (personnage minuscule).
            smr.localBounds = new Bounds(lb.center, lb.size * 1.3f);
        }
        MasquerSquelette(inst);
    }

    // Arme/objet en main droite (epee heros/heroine, chope aubergiste).
    // Convention: lame +Y du modele vers -Y de l'os main (vers le haut quand
    // le bras pend), plat de lame vers +X de l'os. A confirmer en Play.
    static void AjouterEnMain(GameObject perso, string fbx, string nom, Material materiau,
        float hauteurCible, Vector3 offset, Quaternion rotation)
    {
        var os = OsMap(perso);
        if (!os.TryGetValue("hand_r", out var main))
        { Debug.LogWarning("[Aubelia] os hand_r introuvable"); return; }
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Base + "/Modeles/" + fbx + ".fbx");
        if (src == null) { Debug.LogWarning("[Aubelia] arme introuvable " + fbx); return; }
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
        inst.name = nom;
        inst.transform.SetParent(main, false);
        inst.transform.localPosition = offset;
        inst.transform.localRotation = rotation;
        inst.transform.localScale = Vector3.one;
        float longueur = 0f;
        foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            var taille = mf.sharedMesh.bounds.size;
            var echelleMonde = mf.transform.lossyScale;
            longueur = Mathf.Max(longueur,
                taille.x * Mathf.Abs(echelleMonde.x),
                taille.y * Mathf.Abs(echelleMonde.y),
                taille.z * Mathf.Abs(echelleMonde.z));
        }
        float echelle = longueur > 0.0001f ? hauteurCible / longueur : 1f;
        inst.transform.localScale = Vector3.one * echelle;
        Debug.Log($"[Aubelia] {nom} en main: longueur importee {longueur:0.###}, echelle {echelle:0.###}");
        foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
        {
            var mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = materiau;
            r.sharedMaterials = mats;
        }
        // Jamais de collision d'arme/chope parasite sur le corps.
        foreach (var c in inst.GetComponentsInChildren<Collider>(true))
            c.enabled = false;
    }

    // CAUSE DU GEL (QA Play 2026-12-17 15 h 35) : aucun code ne
    // posait loopTime sur les clips *_Loop et la meta FBX par
    // defaut le laisse coupe. L'Animator joue un cycle puis
    // clampe la derniere frame (normalizedTime continue : Course
    // 1,30 -> 3,30 pose identique, pieds figes 0,83 s en
    // translation). Forcer loopTime/loopPose sur chaque take
    // *_Loop des FBX UAL sources (le repli Generic boucle donc
    // aussi ; la copie Humanoid du menu 26 fait de meme).
    static void ForcerBouclesUAL()
    {
        foreach (string fichier in new[]
                 { "UAL1_Standard.fbx", "UAL2_Standard.fbx" })
        {
            string chemin = Base + "/Animations/" + fichier;
            var importer = AssetImporter.GetAtPath(chemin)
                as ModelImporter;
            if (importer == null)
            {
                Debug.LogWarning("[Aubelia] importeur introuvable "
                    + chemin + " (boucles *_Loop non forcees)");
                continue;
            }
            var prises = importer.clipAnimations;
            if (prises == null || prises.Length == 0)
                prises = importer.defaultClipAnimations;
            int boucles = 0;
            bool change = false;
            foreach (var prise in prises)
            {
                string nom = prise.name ?? "";
                int barre = nom.LastIndexOf('|');
                if (barre >= 0) nom = nom.Substring(barre + 1);
                if (!nom.EndsWith("_Loop",
                        StringComparison.Ordinal)) continue;
                if (!prise.loopTime || !prise.loopPose)
                    change = true;
                prise.loopTime = true;
                prise.loopPose = true;
                boucles++;
            }
            if (change)
            {
                importer.clipAnimations = prises;
                importer.SaveAndReimport();
            }
            Debug.Log("[Aubelia] " + fichier + " : loopTime "
                + (change ? "force" : "deja pose") + " sur "
                + boucles + " clips *_Loop");
        }
    }

    // Nom exact seulement: "Idle_Loop" en Contains matchait Crouch_Idle_Loop
    // (personnage accroupi en capture). Les clips UAL sont prefixes "Armature|".
    static AnimationClip ClipUAL(string nomExact)
    {
        // UAL1 puis UAL2 (gratuit itch.io, CC0, meme rig/noms
        // d'os verifies 2026-12-16 : aucun retarget). UAL2
        // gratuit = 43 clips (combo epee, blocage, crochet,
        // knockback, lancer, recolte, bucheron, coffre,
        // consommer...), sans arc/baton/dague/incantation.
        foreach (string fichier in new[]
                 { "UAL1_Standard.fbx", "UAL2_Standard.fbx" })
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(
                         Base + "/Animations/" + fichier))
                // __preview__* = clip d'apercu FBX, jamais le vrai
                // clip (observe en rebuild 2026-12-16).
                if (o is AnimationClip c
                    && !c.name.Contains("__preview__")
                    && (c.name == nomExact
                        || c.name.EndsWith("|" + nomExact)))
                {
                    Debug.Log($"[Aubelia] clip {c.name} "
                        + $"({c.length:0.00}s, {fichier})");
                    return c;
                }
        Debug.LogWarning("[Aubelia] clip UAL introuvable " + nomExact);
        return null;
    }

    // Controller reutilise en place (GUID preserve : les prefabs
    // PNJ/classes deja generes le referencent, le supprimer les
    // casserait). Reparation idempotente 2026-12-16 : les etats,
    // parametres ET transitions existants sont recalés, pas
    // seulement ajoutes s'ils manquent. Avant, l'asset local ne
    // contenait que Idle/Marche/Attaque et l'AnyState Attaque
    // gardait canTransitionToSelf=1 (redemarrages), pendant que
    // Walk_Loop etait accelere en course. Clips UAL1 CC0 deja en
    // projet, aucun design par code : Idle, Walk, Jog, Sprint,
    // Sword_Attack, Spell_Simple_Idle/Shoot, Hit_Chest, Death01,
    // Roll, Swim_Idle/Fwd, Jump_Loop/Land. Vitesse = m/s reels.
    static AnimatorController Controller()
    {
        ForcerBouclesUAL();
        Directory.CreateDirectory(Base + "/Animations");
        string path = Base + "/Animations/PersonnageSculpte.controller";
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path)
            ?? AnimatorController.CreateAnimatorControllerAtPath(path);

        void Param(string nom, AnimatorControllerParameterType type)
        {
            foreach (var p in ctrl.parameters)
                if (p.name == nom)
                {
                    if (p.type != type)
                        Debug.LogError("[Aubelia] parametre Animator " + nom
                            + " mauvais type " + p.type + ", attendu " + type);
                    return;
                }
            ctrl.AddParameter(nom, type);
        }
        Param("Vitesse", AnimatorControllerParameterType.Float);
        Param("Attaque", AnimatorControllerParameterType.Trigger);
        Param("Sort", AnimatorControllerParameterType.Trigger);
        Param("Touche", AnimatorControllerParameterType.Trigger);
        Param("Esquive", AnimatorControllerParameterType.Trigger);
        Param("Atterrissage", AnimatorControllerParameterType.Trigger);
        Param("Incantation", AnimatorControllerParameterType.Bool);
        Param("Mort", AnimatorControllerParameterType.Bool);
        Param("Nage", AnimatorControllerParameterType.Bool);
        Param("EnLAir", AnimatorControllerParameterType.Bool);
        // UAL2 CC0 (2026-12-16) : combo, blocage, poing, lancer,
        // knockback, gestes de metier/objet. Optionnels cote
        // runtime (ancien controller = comportement inchange).
        foreach (string nom in new[]
                 { "Attaque2", "Attaque3", "Blocage", "Poing",
                   "Lancer", "ToucheFort", "Consommer", "Recolte",
                   "Bucheron", "Coffre" })
            Param(nom, AnimatorControllerParameterType.Trigger);

        var sm = ctrl.layers[0].stateMachine;
        AnimatorState Etat(string nom, string clip)
        {
            var motion = ClipUAL(clip);
            foreach (var s in sm.states)
                if (s.state.name == nom)
                {
                    // Recaler aussi un ancien clip faux/fige, pas
                    // seulement remplir un motion vide.
                    if (motion != null) s.state.motion = motion;
                    s.state.speed = 1f;
                    s.state.writeDefaultValues = true;
                    return s.state;
                }
            var etat = sm.AddState(nom);
            etat.motion = motion;
            etat.speed = 1f;
            etat.writeDefaultValues = true;
            return etat;
        }
        var idle = Etat("Idle", "Idle_Loop");
        var walk = Etat("Marche", "Walk_Loop");
        var course = Etat("Course", "Jog_Fwd_Loop");
        var sprint = Etat("Sprint", "Sprint_Loop");
        var atk = Etat("Attaque", "Sword_Attack");
        var incantation = Etat("Incantation", "Spell_Simple_Idle_Loop");
        var sort = Etat("Sort", "Spell_Simple_Shoot");
        var touche = Etat("Touche", "Hit_Chest");
        var mort = Etat("Mort", "Death01");
        var esquive = Etat("Esquive", "Roll");
        var nageIdle = Etat("NageIdle", "Swim_Idle_Loop");
        var nage = Etat("Nage", "Swim_Fwd_Loop");
        var saut = Etat("Saut", "Jump_Loop");
        var atterrissage = Etat("Atterrissage", "Jump_Land");
        // UAL2 : Attaque garde Sword_Attack (valide), le combo
        // enchaine sur Regular_B puis Regular_C. B/C sont des
        // segments de combo qui demarrent accroupis (bassin FBX
        // 0,48-0,57 m, QA Play 2026-12-17 15 h 17 : personnage
        // plie en deux, pied -0,26) : aucun clip epee UAL
        // autonome n'est droit (inventaire mesure), le geste est
        // garde et PresentationSculptee corrige bassin/torse/
        // pieds en LateUpdate (IK, aucun menu requis). Ne pas
        // remplacer par Punch/TreeChopping sans verdict Dave.
        var atk2 = Etat("Attaque2", "Sword_Regular_B");
        var atk3 = Etat("Attaque3", "Sword_Regular_C");
        var blocage = Etat("Blocage", "Sword_Block");
        var poing = Etat("Poing", "Melee_Hook");
        var lancer = Etat("Lancer", "OverhandThrow");
        var toucheFort = Etat("ToucheFort", "Hit_Knockback");
        var consommer = Etat("Consommer", "Consume");
        var recolte = Etat("Recolte", "Farm_Harvest");
        var bucheron = Etat("Bucheron", "TreeChopping_Loop");
        var coffre = Etat("Coffre", "Chest_Open");
        sm.defaultState = idle;

        AnimatorStateTransition TrouverTransition(AnimatorState de,
            AnimatorState vers, string parametre)
        {
            var transitions = de == null
                ? sm.anyStateTransitions : de.transitions;
            foreach (var t in transitions)
            {
                if (t.destinationState != vers) continue;
                if (parametre == null)
                {
                    if (t.conditions.Length == 0) return t;
                    continue;
                }
                foreach (var c in t.conditions)
                    if (c.parameter == parametre) return t;
            }
            return null;
        }
        void Transition(AnimatorState de, AnimatorState vers,
                        AnimatorConditionMode mode, float seuil,
                        string parametre, float duree = 0.15f,
                        bool exitTime = false,
                        AnimatorConditionMode mode2 = AnimatorConditionMode.If,
                        float seuil2 = 0f, string parametre2 = null,
                        float exitTimeValeur = 0.92f)
        {
            var t = TrouverTransition(de, vers, parametre);
            if (t == null)
                t = de == null
                    ? sm.AddAnyStateTransition(vers)
                    : de.AddTransition(vers);
            // Reparer les anciennes transitions en place : un
            // AnyState ne doit jamais se relancer lui-meme tant
            // qu'un bool/trigger tient.
            if (de == null) t.canTransitionToSelf = false;
            t.hasExitTime = exitTime;
            t.exitTime = exitTime ? exitTimeValeur : 0f;
            t.duration = duree;
            t.hasFixedDuration = true;
            t.interruptionSource = TransitionInterruptionSource.None;
            t.orderedInterruption = true;
            if (parametre == null)
            {
                t.conditions = new AnimatorCondition[0];
                return;
            }
            var conditions = new List<AnimatorCondition>
            {
                new AnimatorCondition
                {
                    mode = mode, parameter = parametre, threshold = seuil
                }
            };
            if (!string.IsNullOrEmpty(parametre2))
                conditions.Add(new AnimatorCondition
                {
                    mode = mode2, parameter = parametre2, threshold = seuil2
                });
            t.conditions = conditions.ToArray();
        }

        // Ordre d'evaluation des sorties d'un etat = ordre du
        // tableau transitions. Les transitions reparees en place
        // gardent leur ancien rang : sans reordonnancement,
        // Idle->Marche (ajoutee en premier) gagnait toujours sur
        // Idle->Course au demarrage (double fondu Marche puis Jog,
        // pieds qui glissent, video Dave 2026-12-17), et une
        // sortie Marche > 0,35 masquerait la sortie Course.
        void ReordonnerTransitions(AnimatorState etat,
                                   params AnimatorState[] priorite)
        {
            var ordonnees = new List<AnimatorStateTransition>();
            foreach (var destination in priorite)
                foreach (var t in etat.transitions)
                    if (t.destinationState == destination
                        && !ordonnees.Contains(t))
                        ordonnees.Add(t);
            foreach (var t in etat.transitions)
                if (!ordonnees.Contains(t)) ordonnees.Add(t);
            etat.transitions = ordonnees.ToArray();
        }

        // Locomotion par bandes physiques avec hysteresis. Le
        // moteur marche a 4,2 m/s et court a 6,8 m/s : Jog au
        // deplacement normal, Sprint seulement en course Shift,
        // Walk pour PNJ lents/approches. Cadence proche de 1
        // cote PresentationSculptee, pieds beaucoup moins glissants.
        // Correctif video Dave 2026-12-17 (demarrage/arret) : le
        // moteur accelere a ~42 m/s2 sur herbe (0 -> 4,2 m/s en
        // ~0,1 s). Sans transitions directes, le demarrage passait
        // Idle->Marche->Course (deux fondus, 0,3 s de pas lents
        // pendant que le corps avance deja a pleine vitesse) et
        // l'arret Course->Marche->Idle (jambes qui marchent encore
        // ~0,35 s corps arrete = glissement). Directes partout,
        // fondus courts, priorites reordonnees ci-dessous.
        Transition(idle, walk, AnimatorConditionMode.Greater, 0.35f, "Vitesse", 0.10f);
        Transition(walk, idle, AnimatorConditionMode.Less, 0.18f, "Vitesse", 0.10f);
        Transition(walk, course, AnimatorConditionMode.Greater, 2.9f, "Vitesse", 0.15f);
        Transition(walk, sprint, AnimatorConditionMode.Greater, 5.6f, "Vitesse", 0.12f);
        Transition(course, walk, AnimatorConditionMode.Less, 2.55f, "Vitesse", 0.15f);
        Transition(course, idle, AnimatorConditionMode.Less, 0.18f, "Vitesse", 0.12f);
        Transition(course, sprint, AnimatorConditionMode.Greater, 5.6f, "Vitesse", 0.14f);
        Transition(sprint, course, AnimatorConditionMode.Less, 5.15f, "Vitesse", 0.15f);
        Transition(sprint, walk, AnimatorConditionMode.Less, 2.55f, "Vitesse", 0.12f);
        Transition(sprint, idle, AnimatorConditionMode.Less, 0.18f, "Vitesse", 0.12f);
        Transition(idle, course, AnimatorConditionMode.Greater, 2.9f, "Vitesse", 0.10f);
        Transition(idle, sprint, AnimatorConditionMode.Greater, 5.6f, "Vitesse", 0.10f);
        ReordonnerTransitions(idle, sprint, course, walk);
        ReordonnerTransitions(walk, sprint, course, idle);
        ReordonnerTransitions(course, idle, sprint, walk);
        ReordonnerTransitions(sprint, idle, walk, course);

        // Priorites AnyState (reordonnees ci-dessous) : mort,
        // touche, esquive, sort, attaque, incantation, eau, air.
        Transition(null, mort, AnimatorConditionMode.If, 0, "Mort", 0.08f);
        Transition(mort, idle, AnimatorConditionMode.IfNot, 0, "Mort", 0.15f);
        Transition(null, touche, AnimatorConditionMode.If, 0, "Touche", 0.05f);
        Transition(touche, idle, AnimatorConditionMode.If, 0, null, 0.12f, exitTime: true);
        Transition(null, esquive, AnimatorConditionMode.If, 0, "Esquive", 0.06f);
        Transition(esquive, idle, AnimatorConditionMode.If, 0, null, 0.12f, exitTime: true);
        // Roll = 1,47 s (rapport mapper 2026-12-17) pour un dash
        // physique bref (impulsion 7,5-8 m/s, exces de vitesse
        // absorbe en ~0,1 s par la friction) : a speed 1 le corps
        // roulait ~0,9-1,35 s sur place/en course. Meme calage
        // que l'attaque : ~0,75 s visible, sorties Course/Marche
        // a 60 % ci-dessous = reprise foulée ~0,45 s.
        var clipRoll = esquive.motion as AnimationClip;
        esquive.speed = clipRoll != null && clipRoll.length > 0.05f
            ? Mathf.Clamp(clipRoll.length / 0.75f, 0.75f, 2.4f)
            : 1f;
        Debug.Log("[Aubelia] etat Esquive speed "
            + esquive.speed.ToString("0.00") + " (clip "
            + (clipRoll != null ? clipRoll.length.ToString("0.00") : "?")
            + " s, vise ~0,75 s visible, dash physique bref).");
        Transition(null, sort, AnimatorConditionMode.If, 0, "Sort", 0.07f);
        Transition(sort, idle, AnimatorConditionMode.If, 0, null, 0.14f, exitTime: true);
        // Sorties one-shot vers Course si le corps repart deja
        // (Vitesse bande Jog) : evite le temps mort Idle jambes
        // arretees pendant que le personnage avance (P0-3).
        foreach (var etat in new[] { touche, esquive, sort })
        {
            Transition(etat, course, AnimatorConditionMode.Greater, 2.9f,
                "Vitesse", 0.12f, exitTime: true, exitTimeValeur: 0.6f);
            // Repartie lente (0,35-2,9 m/s) : Marche direct, pas
            // un temps mort Idle jambes arretees corps en mouvement.
            Transition(etat, walk, AnimatorConditionMode.Greater, 0.35f,
                "Vitesse", 0.12f, exitTime: true, exitTimeValeur: 0.6f);
            ReordonnerTransitions(etat, course, walk, idle);
        }
        Transition(null, atk, AnimatorConditionMode.If, 0, "Attaque", 0.06f);
        // P0-3 (2026-12-16) : duree visible d'attaque alignee sur la
        // recharge gameplay 0,9 s (JoueurT1). Sword_Attack = 1,53 s
        // (mesure Play + FBX) contre 0,48 s d'etat sprite : a speed 1
        // et exitTime 0,92 le geste tenait ~1,41 s, coup fantome ou
        // combo tronque. Vitesse d'etat calculee sur la longueur
        // reelle du clip vise ~0,85 s visible (Regular_B 0,53 s et
        // Regular_C 2,0 s mesures dans les FBX UAL2), exitTime 0,85
        // + fondu 0,12 = sortie ~0,84 s, avant la recharge 0,9 s.
        // La frappe gameplay sprite reste a 0,16 s ; le geste
        // sculpte accelere rapproche le contact visuel de ce moment
        // (a confirmer en zoom Play, voir rapport P0).
        void CalerDureeAttaque(AnimatorState etat)
        {
            var clip = etat.motion as AnimationClip;
            etat.speed = clip != null && clip.length > 0.05f
                ? Mathf.Clamp(clip.length / 0.85f, 0.75f, 2.4f)
                : 1.8f;
            Debug.Log("[Aubelia] etat " + etat.name + " speed "
                + etat.speed.ToString("0.00") + " (clip "
                + (clip != null ? clip.length.ToString("0.00") : "?")
                + " s, vise ~0,85 s visible, recharge 0,9 s).");
        }
        CalerDureeAttaque(atk);
        CalerDureeAttaque(atk2);
        CalerDureeAttaque(atk3);
        Transition(atk, idle, AnimatorConditionMode.If, 0, null, 0.12f,
            exitTime: true, exitTimeValeur: 0.85f);
        // Sortie locomotion : repartir en course ne doit pas glisser
        // en pose d'attaque jusqu'a l'exitTime complet. Des ~55 % du
        // geste, Vitesse > 2,9 (bande Jog) sort vers Course ; sinon
        // la sortie Idle ci-dessus puis Idle->Course prennent le relais.
        Transition(atk, course, AnimatorConditionMode.Greater, 2.9f,
            "Vitesse", 0.12f, exitTime: true, exitTimeValeur: 0.55f);
        Transition(atk, walk, AnimatorConditionMode.Greater, 0.35f,
            "Vitesse", 0.12f, exitTime: true, exitTimeValeur: 0.55f);
        ReordonnerTransitions(atk, course, walk, idle);
        Transition(null, incantation, AnimatorConditionMode.If, 0, "Incantation", 0.12f);
        Transition(incantation, idle, AnimatorConditionMode.IfNot, 0, "Incantation", 0.12f);
        // Fin d'incantation en repartant : direct Marche/Course,
        // pas un temps mort Idle jambes arretees (meme defaut que
        // les sorties one-shot, 2026-12-17).
        Transition(incantation, course, AnimatorConditionMode.IfNot, 0,
            "Incantation", 0.12f, mode2: AnimatorConditionMode.Greater,
            seuil2: 2.9f, parametre2: "Vitesse");
        Transition(incantation, walk, AnimatorConditionMode.IfNot, 0,
            "Incantation", 0.12f, mode2: AnimatorConditionMode.Greater,
            seuil2: 0.35f, parametre2: "Vitesse");
        ReordonnerTransitions(incantation, course, walk, idle);

        // UAL2 : gestes ponctuels, retour Idle en fin de clip.
        // Attaque2/3 : meme alignement recharge 0,9 s que Attaque
        // (speed calee ci-dessus, exitTime 0,85, sortie Course).
        foreach (var (etat, parametre) in new[]
                 {
                     (atk2, "Attaque2"), (atk3, "Attaque3"),
                     (blocage, "Blocage"), (poing, "Poing"),
                     (lancer, "Lancer"), (toucheFort, "ToucheFort"),
                     (consommer, "Consommer"), (recolte, "Recolte"),
                     (bucheron, "Bucheron"), (coffre, "Coffre"),
                 })
        {
            Transition(null, etat, AnimatorConditionMode.If, 0,
                parametre, 0.06f);
            bool attaque = parametre == "Attaque2"
                           || parametre == "Attaque3";
            Transition(etat, idle, AnimatorConditionMode.If, 0, null,
                0.12f, exitTime: true,
                exitTimeValeur: attaque ? 0.85f : 0.92f);
            if (attaque)
            {
                Transition(etat, course, AnimatorConditionMode.Greater,
                    2.9f, "Vitesse", 0.12f, exitTime: true,
                    exitTimeValeur: 0.55f);
                Transition(etat, walk, AnimatorConditionMode.Greater,
                    0.35f, "Vitesse", 0.12f, exitTime: true,
                    exitTimeValeur: 0.55f);
                ReordonnerTransitions(etat, course, walk, idle);
            }
        }

        // Eau : idle de nage a l'arret, vraie nage en mouvement.
        // Double condition AnyState pour ne pas rebondir entre
        // Nage et NageIdle tant que le bool Nage tient.
        Transition(null, nageIdle, AnimatorConditionMode.If, 0, "Nage", 0.18f,
            mode2: AnimatorConditionMode.Less, seuil2: 0.45f,
            parametre2: "Vitesse");
        Transition(null, nage, AnimatorConditionMode.If, 0, "Nage", 0.18f,
            mode2: AnimatorConditionMode.Greater, seuil2: 0.45f,
            parametre2: "Vitesse");
        Transition(nageIdle, idle, AnimatorConditionMode.IfNot, 0, "Nage", 0.16f);
        Transition(nage, idle, AnimatorConditionMode.IfNot, 0, "Nage", 0.16f);

        // Air physique + atterrissage bref, jamais de root motion.
        // Correctif video Dave 2026-12-17 : Jump_Loop (2,50 s,
        // pose bras horizontaux/jambes split quasi figee, mesuree
        // dans le FBX) ne joue que ~0,62 s d'air reel (saut
        // 1,35 m, gravite -24) ; fondu d'entree allonge a 0,16 s
        // pour que les bras montent progressivement au lieu de
        // claquer en T. Jump_Land (1,27 s, bassin 0,93 -> 0,43 m)
        // a speed 1 + exitTime 0,92 tenait l'accroupi ~1,17 s :
        // speed calee sur ~0,45 s visible, sorties directes
        // Course/Marche des 35/45 % du geste, Idle a 80 %.
        var clipLand = atterrissage.motion as AnimationClip;
        atterrissage.speed = clipLand != null && clipLand.length > 0.05f
            ? Mathf.Clamp(clipLand.length / 0.45f, 1f, 3.2f) : 2.8f;
        Debug.Log("[Aubelia] etat Atterrissage speed "
            + atterrissage.speed.ToString("0.00") + " (clip "
            + (clipLand != null ? clipLand.length.ToString("0.00") : "?")
            + " s, vise ~0,45 s visible).");
        Transition(null, saut, AnimatorConditionMode.If, 0, "EnLAir", 0.16f);
        Transition(saut, idle, AnimatorConditionMode.IfNot, 0, "EnLAir", 0.08f);
        // Retombe sans trigger Atterrissage (micro-chute filtree
        // cote PresentationSculptee, ou clip saut Store complet) :
        // repartir directement dans la bonne bande, jamais un
        // temps mort Idle en pleine course.
        Transition(saut, course, AnimatorConditionMode.IfNot, 0, "EnLAir",
            0.10f, mode2: AnimatorConditionMode.Greater, seuil2: 2.9f,
            parametre2: "Vitesse");
        Transition(saut, walk, AnimatorConditionMode.IfNot, 0, "EnLAir",
            0.10f, mode2: AnimatorConditionMode.Greater, seuil2: 0.35f,
            parametre2: "Vitesse");
        ReordonnerTransitions(saut, course, walk, idle);
        Transition(null, atterrissage, AnimatorConditionMode.If, 0,
            "Atterrissage", 0.05f);
        Transition(atterrissage, idle, AnimatorConditionMode.If, 0, null,
            0.10f, exitTime: true, exitTimeValeur: 0.80f);
        Transition(atterrissage, course, AnimatorConditionMode.Greater,
            2.9f, "Vitesse", 0.10f, exitTime: true, exitTimeValeur: 0.35f);
        Transition(atterrissage, walk, AnimatorConditionMode.Greater,
            0.35f, "Vitesse", 0.10f, exitTime: true, exitTimeValeur: 0.45f);
        ReordonnerTransitions(atterrissage, course, walk, idle);

        // Unity evalue AnyState dans l'ordre du tableau : remettre
        // les priorites, meme si Attaque existait avant les autres.
        var priorite = new[]
        {
            mort, toucheFort, touche, esquive, sort, atk, atk2,
            atk3, poing, lancer, blocage, incantation,
            consommer, recolte, bucheron, coffre,
            nage, nageIdle, atterrissage, saut
        };
        var ordonnees = new List<AnimatorStateTransition>();
        foreach (var etat in priorite)
            foreach (var t in sm.anyStateTransitions)
                if (t.destinationState == etat && !ordonnees.Contains(t))
                    ordonnees.Add(t);
        foreach (var t in sm.anyStateTransitions)
            if (!ordonnees.Contains(t)) ordonnees.Add(t);
        sm.anyStateTransitions = ordonnees.ToArray();

        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        Debug.Log("[Aubelia] Controller sculpte v2 + UAL2 : "
            + "locomotion Walk/Jog/Sprint, combo Attaque/2/3, "
            + "blocage, poing, lancer, incantation/sort, touche/"
            + "knockback, mort, esquive, nage, saut, metiers.");
        return ctrl;
    }
    static GameObject Construire(string nom, string fbx, Material tenue, Material peau,
        Material yeux, Material cheveux, string[] cheveuxFbx, Vector3 echelle,
        AnimatorController ctrl, string teteFbx, bool garderAvantBras,
        Action<GameObject> extras = null,
        bool garderCapuche = false, bool garderEpauliere = false)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>(Base + "/Modeles/" + fbx + ".fbx");
        if (src == null) { Debug.LogError("[Aubelia] modele introuvable " + fbx); return null; }
        var root = (GameObject)PrefabUtility.InstantiatePrefab(src);
        root.name = nom;
        root.transform.localScale = echelle;
        AppliquerMateriaux(root, tenue, peau, cheveux,
                           garderCapuche, garderEpauliere);
        AjouterTete(root, teteFbx, peau, yeux, cheveux, garderAvantBras);
        foreach (var c in cheveuxFbx) AjouterCheveux(root, c, cheveux);
        if (extras != null) extras(root);
        var anim = root.GetComponent<Animator>();
        if (anim == null) anim = root.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        Directory.CreateDirectory(Base + "/Prefabs");
        string path = Base + "/Prefabs/" + nom + ".prefab";
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Debug.Log("[Aubelia] prefab sculpte " + path);
        return root;
    }

    [MenuItem("Aubelia/Personnages sculptes/Reparer controller animations")]
    public static void ReparerControllerAnimations()
    {
        Controller();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    [MenuItem("Aubelia/Personnages sculptes/Construire prototype + scene")]
    public static void BuildAll()
    {
        // Peau: texture peinte du modele gardee (avant: texture annulee = peau blanche grillee).
        var peau = Mat("PeauHomme", "T_Peau_Homme", null, new Color(1f, 0.97f, 0.93f), smoothness: 0.25f);
        var peauFemme = Mat("PeauFemme", "T_Peau_Femme", null, new Color(1f, 0.97f, 0.94f), smoothness: 0.25f);
        var yeux = Mat("Yeux", "T_Eye_Brown", null, Color.white, smoothness: 0.5f);
        // Cheveux: texture quasi blanche teintee; teintes foncees = brun/noir du concept
        // (avant: teinte claire = casquette blonde).
        var cheveuxBrun = Mat("CheveuxBrun", "T_Hair_1_BaseColor", null, new Color(0.36f, 0.24f, 0.16f), smoothness: 0.45f);
        var cheveuxBrunClair = Mat("CheveuxBrunClair", "T_Hair_2_BaseColor", null, new Color(0.44f, 0.29f, 0.19f), smoothness: 0.45f);
        var cheveuxNoir = Mat("CheveuxNoir", "T_Hair_1_BaseColor", null, new Color(0.15f, 0.13f, 0.12f), smoothness: 0.45f);
        var tenueHeros = Mat("TenueHeros", "T_Peasant_BaseColor", "T_Peasant_Normal", Color.white);
        var tenueAubergiste = Mat("TenueAubergiste", "T_Peasant_Aubergiste", "T_Peasant_Normal", Color.white);
        var tenueHeroine = Mat("TenueHeroine", "T_Ranger_BaseColor", "T_Ranger_Normal", Color.white);
        // Jupe/tablier: peplum peint brun cuir dans l'atlas peasant (recoloration UV).
        var jupe = Mat("JupeHeroine", "T_Peasant_BaseColor", "T_Peasant_Normal",
            new Color(0.95f, 0.92f, 0.88f), doubleFace: true);
        var tablier = Mat("TablierAubergiste", "T_Peasant_Aubergiste", "T_Peasant_Normal",
            new Color(0.95f, 0.92f, 0.88f), doubleFace: true);
        var epee = Mat("Epee", "T_Epee_KayKit", null, Color.white, smoothness: 0.55f);
        var chope = Mat("Chope", "T_Chope_KayKit", null, Color.white, smoothness: 0.4f);
        var ctrl = Controller();

        var rotEpee = Quaternion.LookRotation(Vector3.right, Vector3.forward); // fusee sur +Z main, pointe cote pouce
        var rotChope = Quaternion.LookRotation(new Vector3(0, 0, 1), new Vector3(0, -1, 0));

        var scene = UnityEditor.SceneManagement.EditorSceneManager.NewScene(
            UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        var sol = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        sol.name = "Socle"; sol.transform.localScale = new Vector3(7, 0.1f, 7);
        sol.transform.position = new Vector3(0, -0.1f, 0);

        var heros = Construire("JoueurSculpte", "Male_Peasant", tenueHeros, peau, yeux, cheveuxBrun,
            new[] { "Hair_SimpleParted", "Hair_Beard", "Eyebrows_Regular" }, Vector3.one, ctrl,
            "Superhero_Male_FullBody", garderAvantBras: true,
            extras: root => AjouterEnMain(root, "sword_1handed", "Epee", epee, 0.84f,
                new Vector3(-0.010f, 0.050f, -0.010f), rotEpee));
        var heroine = Construire("JoueuseSculptee", "Female_Ranger", tenueHeroine, peauFemme, yeux,
            cheveuxBrunClair, new[] { "Hair_Long", "Eyebrows_Female" }, Vector3.one, ctrl,
            "Superhero_Female_FullBody", garderAvantBras: false,
            extras: root =>
            {
                AjouterPeplum(root, "Jupe", jupe, avantSeulement: false, facteurY: 3.6f, echelleXZ: 1.16f);
                AjouterEnMain(root, "sword_1handed", "Epee", epee, 0.84f,
                    new Vector3(-0.008f, 0.042f, -0.010f), rotEpee);
            });
        var aubergiste = Construire("AubergisteSculpte", "Male_Peasant", tenueAubergiste, peau, yeux,
            cheveuxNoir, new[] { "Hair_SimpleParted", "Eyebrows_Regular" },
            new Vector3(1.14f, 0.94f, 1.1f), ctrl, "Superhero_Male_FullBody",
            garderAvantBras: true,
            extras: root =>
            {
                AjouterMoustache(root, cheveuxNoir);
                AjouterPeplum(root, "Tablier", tablier, avantSeulement: true, facteurY: 5.6f, echelleXZ: 1.28f);
                AjouterEnMain(root, "mug_full", "Chope", chope, 0.18f,
                    new Vector3(-0.03f, 0.08f, 0), rotChope);
            });

        // Placements scene inchanges (validation Dave): memes positions/rotations.
        foreach (var (go, x) in new[] { (heros, -1.7f), (heroine, 0f), (aubergiste, 1.7f) })
            if (go != null) { go.transform.position = new Vector3(x, 0, 0); go.transform.rotation = Quaternion.Euler(0, 180, 0); }

        new GameObject("CaptureSculptes").AddComponent<CaptureSculptes>();
        var cam = new GameObject("Camera").AddComponent<Camera>();
        cam.transform.position = new Vector3(0, 1.7f, 4.6f);
        cam.transform.LookAt(new Vector3(0, 0.95f, 0));
        cam.fieldOfView = 38f;
        cam.gameObject.AddComponent<AudioListener>();
        var light = new GameObject("Soleil").AddComponent<Light>();
        light.type = LightType.Directional; light.intensity = 1.7f;
        light.color = new Color(1f, 0.93f, 0.82f);
        light.transform.rotation = Quaternion.Euler(48, -32, 0);
        Directory.CreateDirectory("Assets/Scenes");
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene,
            "Assets/Scenes/PersonnagesSculptes.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("[Aubelia] Prototype sculpte v2 pret: corps decoupe, Walk_Loop, " +
                  "moustache/tablier aubergiste, jupe heroine, epee/chope en main.");
    }
}
#endif
