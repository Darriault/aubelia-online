// Aubelia - Builder editeur monstres sculptes (2026-12-16).
// Menu Aubelia > Monstres sculptes > Construire prefabs (FBX locaux) :
// pour chaque entree ci-dessous dont le FBX existe dans
// Assets/Aubelia/Monstres3D/Modeles/, cree un AnimatorController
// (Vitesse Float, Attaque/Mort Triggers, etats Idle/Marche/Attaque/Mort
// depuis les clips du FBX) et un prefab
// Assets/Resources/AubeliaMonstres/Monstre_<famille>.prefab pret pour
// PresentationMonstreSculpte. Ne touche aucune scene ni placement.
// Menu Valider : applique ValiderPrefab a chaque prefab present et
// journalise les familles encore en repli sprite (progressif).
// Ajouter une famille = deposer son FBX CC0/art Aubelia dans Modeles/
// + une ligne dans Entrees + manifeste-monstres3d.json a jour.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Aubelia.Monstres3D.Editor
{
    public static class MonstresSculptesBuilder
    {
        const string Base = "Assets/Aubelia/Monstres3D";
        const string Sortie = "Assets/Resources/AubeliaMonstres";

        // famille, fichier FBX (sans extension), clips idle/marche/attaque/mort
        // (suffixes exacts apres "Armature|", verifies dans les FBX CC0).
        static readonly (string famille, string fbx, string idle,
            string marche, string attaque, string mort)[] Entrees =
        {
            ("slime", "Slime", "Slime_Idle", "Slime_Walk",
             "Slime_Attack", "Slime_Death"),
            ("slime_seve", "Slime", "Slime_Idle", "Slime_Walk",
             "Slime_Attack", "Slime_Death"),
            ("slime_poussiere", "Slime", "Slime_Idle", "Slime_Walk",
             "Slime_Attack", "Slime_Death"),
            ("slime_cristal", "Slime", "Slime_Idle", "Slime_Walk",
             "Slime_Attack", "Slime_Death"),
            ("chauve_souris", "Bat", "Bat_Flying", "Bat_Flying",
             "Bat_Attack", "Bat_Death"),
            ("veilleur_brume", "Skeleton", "Skeleton_Idle",
             "Skeleton_Running", "Skeleton_Attack", "Skeleton_Death"),
            // Proxy echelle boss seulement, jamais art final (manifeste).
            ("gardien_profondeurs", "Dragon", "Dragon_Flying",
             "Dragon_Flying", "Dragon_Attack", "Dragon_Death"),
            // Ultimate Monsters CC0 (2026-12-16, GLB Poly Pizza
            // officiel converti FBX Blender, Drive en quota ; clips
            // verifies dans les FBX : Idle/Walk/Run/Punch/Death...).
            // Attaque = Punch (ValiderPrefab l'accepte).
            ("gobelin", "Orc", "Idle", "Walk", "Punch", "Death"),
            ("gobelin_ramasseur", "Orc", "Idle", "Walk", "Punch",
             "Death"),
            ("lapin_des_pres", "Bunny", "Idle", "Walk", "Punch",
             "Death"),
            ("geant_broyeur", "Yeti", "Idle", "Walk", "Punch",
             "Death"),
            // Reserves sans famille sprite actuelle (prefab de test
            // seulement, non branchees au spawn, manifeste).
            ("demon", "Demon", "Idle", "Walk", "Punch", "Death"),
            ("grenouille", "Frog", "Idle", "Walk", "Punch", "Death"),
            ("poisson", "Fish", "Idle", "Walk", "Punch", "Death"),
            ("mushnub", "Mushnub", "Idle", "Walk", "Bite_Front",
             "Death"),
            ("mushnub_evolue", "Mushnub_Evolved", "Idle", "Walk",
             "Bite_Front", "Death"),
            ("blob_vert", "GreenBlob", "Idle", "Walk", "Bite_Front",
             "Death"),
            // Ultimate Animated Animals CC0 (loup) + Easy Enemy CC0
            // (araignee/rat), meme provenance/conversion.
            ("loup_berges", "Wolf", "Idle", "Walk", "Attack",
             "Death"),
            ("araignee_canopees", "Spider", "Spider_Idle",
             "Spider_Walk", "Spider_Attack", "Spider_Death"),
            ("araignee_mere", "Spider", "Spider_Idle", "Spider_Walk",
             "Spider_Attack", "Spider_Death"),
            ("rat_galeries", "Rat", "Rat_Idle", "Rat_Walk",
             "Rat_Attack", "Rat_Death"),
            ("rat", "Rat", "Rat_Idle", "Rat_Walk", "Rat_Attack",
             "Rat_Death"),
        };

        // Meme cause racine que le gel joueur (QA 2026-12-17
        // 15 h 35) : loopTime absent des clips FBX par defaut =
        // Idle/Marche jouent un cycle puis clampent la derniere
        // frame, monstre fige en translation. Forcer loopTime/
        // loopPose sur les seuls clips idle/marche de l'entree
        // (attaque/mort restent one-shot, clamp final voulu).
        static void ForcerBoucles(string fbx, string idle,
                                  string marche)
        {
            string path = Base + "/Modeles/" + fbx + ".fbx";
            var importer = AssetImporter.GetAtPath(path)
                as ModelImporter;
            if (importer == null) return;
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
                if (nom != idle && nom != marche) continue;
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
            Debug.Log("[Aubelia] " + fbx + " : loopTime "
                + (change ? "force" : "deja pose") + " sur "
                + boucles + " clip(s) idle/marche");
        }

        static AnimationClip Clip(string fbx, string nomExact)
        {
            string path = Base + "/Modeles/" + fbx + ".fbx";
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is AnimationClip c
                    && !c.name.Contains("__preview__")
                    && (c.name == nomExact
                        || c.name.EndsWith("|" + nomExact)))
                    return c;
            Debug.LogWarning("[Aubelia] clip introuvable " + nomExact
                             + " dans " + path);
            return null;
        }

        static AnimatorController Controller(
            (string famille, string fbx, string idle, string marche,
             string attaque, string mort) e)
        {
            Directory.CreateDirectory(Base + "/Animations");
            string path = Base + "/Animations/Monstre_" + e.famille
                          + ".controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path)
                != null)
                AssetDatabase.DeleteAsset(path);
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            ctrl.AddParameter("Vitesse", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Attaque", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Mort", AnimatorControllerParameterType.Trigger);
            var sm = ctrl.layers[0].stateMachine;
            var idle = sm.AddState("Idle");
            idle.motion = Clip(e.fbx, e.idle);
            var marche = sm.AddState("Marche");
            marche.motion = Clip(e.fbx, e.marche);
            var attaque = sm.AddState("Attaque");
            attaque.motion = Clip(e.fbx, e.attaque);
            var mort = sm.AddState("Mort");
            mort.motion = Clip(e.fbx, e.mort);
            sm.defaultState = idle;
            var t1 = idle.AddTransition(marche);
            t1.hasExitTime = false; t1.duration = 0.15f;
            t1.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Vitesse");
            var t2 = marche.AddTransition(idle);
            t2.hasExitTime = false; t2.duration = 0.15f;
            t2.AddCondition(AnimatorConditionMode.Less, 0.1f, "Vitesse");
            var t3 = sm.AddAnyStateTransition(attaque);
            t3.hasExitTime = false; t3.duration = 0.08f;
            t3.canTransitionToSelf = false;
            t3.AddCondition(AnimatorConditionMode.If, 0, "Attaque");
            // Mort prime sur tout sauf elle-meme (canTransitionToSelf faux).
            var t4 = sm.AddAnyStateTransition(mort);
            t4.hasExitTime = false; t4.duration = 0.1f;
            t4.canTransitionToSelf = false;
            t4.AddCondition(AnimatorConditionMode.If, 0, "Mort");
            // AnyState evalue dans l'ordre du tableau : Mort avant
            // Attaque, sinon un trigger Attaque en file le meme
            // frame que la mort jouait un coup de cadavre d'abord.
            var anyState = new List<AnimatorStateTransition>(
                sm.anyStateTransitions);
            anyState.Remove(t4);
            anyState.Insert(0, t4);
            sm.anyStateTransitions = anyState.ToArray();
            // Sortie attaque : si le corps bouge encore (recul
            // gobelin, bond slime, poursuite), reprendre Marche
            // des 80 % du geste au lieu d'Idle jambes arretees
            // en translation (meme defaut que le joueur).
            var t6 = attaque.AddTransition(marche);
            t6.hasExitTime = true; t6.exitTime = 0.80f;
            t6.duration = 0.12f;
            t6.AddCondition(AnimatorConditionMode.Greater, 0.1f,
                            "Vitesse");
            var t5 = attaque.AddTransition(idle);
            t5.hasExitTime = true; t5.exitTime = 0.95f; t5.duration = 0.15f;
            return ctrl;
        }

        // Variantes slime : meme modele sculpte, recoloration
        // materiau seulement (palette relue sur les sprites
        // idle_face : seve vert, poussiere gris-beige, cristal
        // bleu-brume). Le slime de base garde son materiau FBX.
        // A juger en Play cote a cote avec les sprites.
        static readonly System.Collections.Generic.Dictionary<
            string, Color> TeintesVariantes =
            new System.Collections.Generic.Dictionary<string, Color>
        {
            ["slime_seve"] = new Color(0.45f, 0.75f, 0.30f),
            ["slime_poussiere"] = new Color(0.62f, 0.58f, 0.48f),
            ["slime_cristal"] = new Color(0.45f, 0.80f, 0.92f),
        };

        static void RecolorerVariante(GameObject root, string famille)
        {
            if (!TeintesVariantes.TryGetValue(famille, out var teinte))
                return;
            Directory.CreateDirectory(Base + "/Materiaux");
            string path = Base + "/Materiaux/Monstre_" + famille + ".mat";
            Material mat = null;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (mat == null)
                {
                    // Clone du materiau FBX d'origine (shader/texture
                    // gardes), seule la couleur de base change.
                    var source = r.sharedMaterial;
                    mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (mat == null)
                    {
                        mat = source != null
                            ? new Material(source)
                            : new Material(Shader.Find(
                                "Universal Render Pipeline/Lit")
                                ?? Shader.Find("Standard"));
                        mat.name = "Monstre_" + famille;
                        AssetDatabase.CreateAsset(mat, path);
                    }
                    if (mat.HasProperty("_BaseColor"))
                        mat.SetColor("_BaseColor", teinte);
                    mat.color = teinte;
                    if (famille == "slime_cristal"
                        && mat.HasProperty("_Smoothness"))
                        mat.SetFloat("_Smoothness", 0.6f);
                    EditorUtility.SetDirty(mat);
                }
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
            }
        }

        [MenuItem("Aubelia/Monstres sculptes/Construire prefabs (FBX locaux)")]
        public static void Construire()
        {
            Directory.CreateDirectory(Sortie);
            int faits = 0;
            foreach (var e in Entrees)
            {
                string fbxPath = Base + "/Modeles/" + e.fbx + ".fbx";
                ForcerBoucles(e.fbx, e.idle, e.marche);
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (src == null)
                {
                    Debug.LogWarning("[Aubelia] FBX absent, famille en "
                        + "repli sprite : " + e.famille + " (" + fbxPath + ")");
                    continue;
                }
                var root = (GameObject)PrefabUtility.InstantiatePrefab(src);
                root.name = "Monstre_" + e.famille;
                // Faux-null Unity : ?? ne declenche pas AddComponent
                // quand GetComponent retourne un composant manquant.
                var anim = root.GetComponentInChildren<Animator>(true);
                if (anim == null) anim = root.AddComponent<Animator>();
                anim.runtimeAnimatorController = Controller(e);
                anim.applyRootMotion = false;
                // Materiaux FBX d'origine gardes, sauf variantes
                // slime recolorees (meme modele, palette sprite).
                RecolorerVariante(root, e.famille);
                // Jamais de collision parasite du modele importe.
                foreach (var c in root
                             .GetComponentsInChildren<Collider>(true))
                    c.enabled = false;
                string path = Sortie + "/Monstre_" + e.famille + ".prefab";
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
                Object.DestroyImmediate(root);
                string defaut = PresentationMonstreSculpte
                    .ValiderPrefab(prefab);
                Debug.Log("[Aubelia] prefab monstre " + path
                    + (defaut == null ? " : valide"
                                      : " : INVALIDE, " + defaut));
                if (defaut == null) faits++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Aubelia] Monstres sculptes : " + faits + "/"
                      + Entrees.Length + " prefabs valides, reste en "
                      + "repli sprite (progressif, aucun blocage).");
        }

        [MenuItem("Aubelia/Monstres sculptes/Valider prefabs presents")]
        public static void Valider()
        {
            var familles = new List<string>();
            foreach (var e in Entrees) familles.Add(e.famille);
            foreach (string famille in familles)
            {
                string chemin = PresentationMonstreSculpte
                    .CheminPrefab(famille);
                var prefab = Resources.Load<GameObject>(chemin);
                string defaut = prefab == null ? null
                    : PresentationMonstreSculpte.ValiderPrefab(prefab);
                // Boucles idle/marche : un clip non boucle gele le
                // monstre apres un cycle (cause joueur 2026-12-17),
                // le validateur doit echouer ici, pas en Play.
                if (prefab != null && defaut == null)
                {
                    var anim = prefab
                        .GetComponentInChildren<Animator>(true);
                    var ctrl = anim != null
                        ? anim.runtimeAnimatorController
                            as AnimatorController : null;
                    if (ctrl != null)
                        foreach (var s in ctrl.layers[0]
                                     .stateMachine.states)
                            if ((s.state.name == "Idle"
                                 || s.state.name == "Marche")
                                && s.state.motion is AnimationClip clip
                                && !clip.isLooping)
                                defaut = "etat " + s.state.name
                                    + " clip " + clip.name
                                    + " non boucle (loopTime absent)"
                                    + " — relancer Construire prefabs";
                }
                Debug.Log("[Aubelia] " + famille + " : "
                    + (prefab == null
                        ? "repli sprite (prefab absent Resources/"
                          + chemin + ")"
                        : defaut ?? "sculpte valide"));
            }
        }
    }
}
