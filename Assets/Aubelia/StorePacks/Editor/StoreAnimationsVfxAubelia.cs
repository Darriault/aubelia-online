// Aubelia - menus Animations Store + VFX Store (2026-12-16).
// Base validee : UAL1/UAL2 CC0 deja branches. Un clip Store n'est adopte
// que s'il gagne en zoom contre UAL, apres mapping Avatar Humanoid prouve
// sur personnage test. VFX : copies sanitisees vers
// Resources/AubeliaVfxStore (adaptateur VfxStoreAubelia existant),
// placement Torebia/RO3 inchange (impact torse, depart arme, bottes
// visibles, visage degage). Aucun original modifie, aucune scene de Dave.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Aubelia.StorePacks.Editor
{
    public static class MenusAnimationsVfx
    {
        static readonly string[] PacksAnim = { "anim-sort", "anim-melee", "anim-rpg" };
        static readonly string[] PacksVfx =
            { "vfx-hovl", "vfx-cartoon", "vfx-particle", "vfx-cercle" };

        [MenuItem("Aubelia/Store packs/Animations/1 - Audit clips vs UAL CC0 (rapport)")]
        public static void AuditClips()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Animations Store - audit clips vs base UAL CC0");
            sb.AppendLine("Regle : adopter seulement si le clip gagne en zoom contre UAL");
            sb.AppendLine("(incantation, arc/baton/dague, recolte). Avatar Humanoid requis.");
            sb.AppendLine();
            var total = 0;
            foreach (var id in PacksAnim)
            {
                var pack = CatalogueStoreAubelia.ParId(id);
                var clips = CatalogueStoreAubelia.CheminsDuPack(pack, " t:AnimationClip");
                total += clips.Count;
                sb.AppendLine("## " + pack.Nom);
                if (clips.Count == 0)
                { sb.AppendLine("- **NON IMPORTE** (etat attendu avant le PC)"); sb.AppendLine(); continue; }
                sb.AppendLine("| Clip | Duree (s) | Boucle | Humanoid | Root motion |");
                sb.AppendLine("|---|---|---|---|---|");
                foreach (var chemin in clips)
                foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(chemin)
                             .OfType<AnimationClip>())
                {
                    sb.AppendLine("| " + clip.name + " | " +
                        clip.length.ToString("0.00") + " | " +
                        (clip.isLooping ? "oui" : "non") + " | " +
                        (clip.isHumanMotion ? "oui" : "**NON - inutilisable sur rig Humanoid**") +
                        " | " + (clip.hasRootCurves ? "oui (a neutraliser si glisse)" : "non") + " |");
                }
                sb.AppendLine();
            }
            var avatars = AssetDatabase.FindAssets("t:Avatar")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => !p.StartsWith(CatalogueStoreAubelia.Racine)).ToList();
            sb.AppendLine("## Avatars Humanoid presents dans le projet : " + avatars.Count);
            foreach (var a in avatars.Take(30)) sb.AppendLine("- `" + a + "`");
            if (avatars.Count == 0)
                sb.AppendLine("- **Aucun Avatar** : mapper le rig Quaternius en Humanoid " +
                              "(Model Importer > Rig > Humanoid) sur une COPIE test d'abord.");
            var rapport = CatalogueStoreAubelia.EcrireRapport("animations-audit", sb.ToString());
            EditorUtility.DisplayDialog("Audit animations",
                total == 0
                    ? "Aucun pack animation importe (attendu avant le PC). Rapport : " + rapport
                    : total + " clips audites. Rapport : " + rapport, "OK");
        }

        [MenuItem("Aubelia/Store packs/Animations/2 - Controller test + scene turntable")]
        public static void ControllerTest()
        {
            var clips = new List<AnimationClip>();
            foreach (var id in PacksAnim)
            {
                var pack = CatalogueStoreAubelia.ParId(id);
                foreach (var chemin in CatalogueStoreAubelia.CheminsDuPack(pack, " t:AnimationClip"))
                    foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(chemin)
                                 .OfType<AnimationClip>())
                        if (clip.isHumanMotion) clips.Add(clip);
            }
            if (clips.Count == 0)
            {
                EditorUtility.DisplayDialog("Animations Store absentes",
                    "Aucun clip Humanoid Store trouve. Importer un pack animation " +
                    "(selectif, backup d'abord) puis relancer. UAL CC0 reste la base. " +
                    "Rien n'a ete modifie.", "OK");
                return;
            }
            if (!CatalogueStoreAubelia.Confirmer("Controller test animations",
                clips.Count + " clips Humanoid. Creer un controller de TEST " +
                "(un etat par clip, aucun branchement au joueur) + scene turntable " +
                "avec le prefab joueur sculpte ? Le controller UAL valide n'est pas touche."))
                return;
            CatalogueStoreAubelia.AssurerDossiers();
            var cheminController = CatalogueStoreAubelia.Racine +
                                   "/AnimationsTestStore.controller";
            if (File.Exists(cheminController)) AssetDatabase.DeleteAsset(cheminController);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(cheminController);
            var machine = controller.layers[0].stateMachine;
            AnimatorState premier = null;
            foreach (var clip in clips.Take(60))
            {
                var etat = machine.AddState(clip.name);
                etat.motion = clip;
                if (premier == null) premier = etat;
            }
            machine.defaultState = premier;
            var scene = MenusStoreAubelia.NouvelleSceneTest("TestStore_Animations");
            if (!scene.IsValid()) return;
            var joueur = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Resources/AubeliaSculpte/JoueurSculpte.prefab");
            if (joueur != null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(joueur);
                instance.name = "Joueur sculpte (test animations Store)";
                var animator = instance.GetComponentInChildren<Animator>(true);
                if (animator == null) animator = instance.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false; // pas de glisse imposee en test
                if (animator.avatar == null || !animator.avatar.isHuman)
                {
                    // Avatar Humanoid d'un pack Store pour le TEST seulement :
                    // sans avatar le joueur reste en T-pose (Play 2026-12-16).
                    var avatar = AssetDatabase.FindAssets("t:Avatar")
                        .Select(g => AssetDatabase.LoadAssetAtPath<Avatar>(
                            AssetDatabase.GUIDToAssetPath(g)))
                        .FirstOrDefault(a => a != null && a.isHuman && a.isValid);
                    if (avatar != null)
                    {
                        animator.avatar = avatar;
                        Debug.Log("[StorePacks] Avatar Humanoid de test assigne : " +
                                  avatar.name);
                    }
                    else
                        Debug.LogWarning("[StorePacks] Aucun avatar Humanoid " +
                            "valide trouve : clips Store en T-pose.");
                }
                Selection.activeGameObject = instance;
            }
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[StorePacks] Controller test cree : " + cheminController +
                      " (" + Math.Min(clips.Count, 60) + " etats). " +
                      "Comparer chaque clip en zoom contre UAL avant adoption.");
        }

        // ---------- VFX ----------
        // Classification par mots-cles du nom de prefab -> nom attendu par
        // VfxStoreAubelia : Famille_element (premier trouve gagne cote jeu).
        static readonly (string[] Mots, string Famille, string Element)[] ReglesVfx =
        {
            (new[] { "fire", "flame", "ember", "braise" }, "Impact", "feu"),
            (new[] { "water", "splash", "ice", "frost", "glace" }, "Impact", "eau"),
            (new[] { "earth", "rock", "stone", "terre" }, "Impact", "terre"),
            (new[] { "wind", "air", "vent", "tornado" }, "Impact", "vent"),
            (new[] { "nature", "leaf", "poison", "nature" }, "Impact", "nature"),
            (new[] { "dark", "shadow", "ombre", "void" }, "Impact", "ombre"),
            (new[] { "holy", "light", "lumiere", "heal", "soin" }, "Aura", "lumiere"),
            (new[] { "shield", "buff", "aura", "garde" }, "Aura", "defaut"),
            (new[] { "projectile", "bolt", "missile", "arrow" }, "Projectile", "defaut"),
            (new[] { "circle", "cercle", "rune", "zone" }, "Zone", "defaut"),
            (new[] { "explosion", "hit", "impact", "burst" }, "Impact", "defaut"),
        };

        [MenuItem("Aubelia/Store packs/VFX/1 - Audit prefabs particules (rapport)")]
        public static void AuditVfx()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# VFX Store - audit prefabs particules");
            sb.AppendLine("Destination apres choix : Resources/AubeliaVfxStore/Famille_element.prefab");
            sb.AppendLine("(adaptateur VfxStoreAubelia ; absent = strips valides, aucun trou).");
            sb.AppendLine();
            var total = 0;
            foreach (var id in PacksVfx)
            {
                var pack = CatalogueStoreAubelia.ParId(id);
                var prefabs = CatalogueStoreAubelia.CheminsDuPack(pack, " t:Prefab")
                    .Where(c => !CatalogueStoreAubelia.EstSceneDemo(c)).ToList();
                sb.AppendLine("## " + pack.Nom + " : " + prefabs.Count + " prefabs");
                foreach (var chemin in prefabs)
                {
                    var go = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                    if (go == null) continue;
                    var ps = go.GetComponentsInChildren<ParticleSystem>(true);
                    if (ps.Length == 0) continue;
                    total++;
                    var maxParticules = ps.Sum(p => p.main.maxParticles);
                    sb.AppendLine("- `" + go.name + "` : " + ps.Length +
                        " systemes, maxParticles total " + maxParticules +
                        (maxParticules > 1500 ? " **(lourd RTX 3050, a reduire)**" : "") +
                        " -> " + NomCible(go.name));
                }
                sb.AppendLine();
            }
            if (total == 0)
                sb.AppendLine("**Aucun VFX Store importe** (etat attendu avant le PC).");
            var rapport = CatalogueStoreAubelia.EcrireRapport("vfx-audit", sb.ToString());
            EditorUtility.DisplayDialog("Audit VFX",
                total == 0 ? "Aucun VFX Store importe (attendu). Rapport : " + rapport
                           : total + " prefabs particules. Rapport : " + rapport, "OK");
        }

        internal static string NomCible(string nomPrefab)
        {
            var bas = nomPrefab.ToLowerInvariant();
            foreach (var regle in ReglesVfx)
                if (regle.Mots.Any(m => bas.Contains(m)))
                    return regle.Famille + "_" + regle.Element;
            return "Impact_defaut";
        }

        [MenuItem("Aubelia/Store packs/VFX/2 - Copier les choisis vers AubeliaVfxStore (sanitises)")]
        public static void CopierVfx()
        {
            var candidats = new List<string>();
            foreach (var id in PacksVfx)
            {
                var pack = CatalogueStoreAubelia.ParId(id);
                candidats.AddRange(CatalogueStoreAubelia.CheminsDuPack(pack, " t:Prefab")
                    .Where(c => !CatalogueStoreAubelia.EstSceneDemo(c)));
            }
            candidats = candidats.Distinct().ToList();
            if (candidats.Count == 0)
            {
                EditorUtility.DisplayDialog("VFX Store absents",
                    "Aucun prefab VFX Store trouve. Importer un pack VFX en selectif " +
                    "(backup d'abord), auditer (menu 1), puis relancer. Rien modifie.", "OK");
                return;
            }
            if (!CatalogueStoreAubelia.Confirmer("Copie VFX vers AubeliaVfxStore",
                "Copier au plus UN prefab par nom cible (Impact_feu, Aura_defaut...) " +
                "vers Resources/AubeliaVfxStore, sanitise : colliders desactives, " +
                "lumieres bornees, maxParticles plafonne. Les noms deja presents " +
                "(base CC0 Kenney/Cethiel) ne sont JAMAIS ecrases. Originaux intacts."))
                return;
            Directory.CreateDirectory("Assets/Resources/AubeliaVfxStore");
            var faits = new HashSet<string>();
            var sb = new StringBuilder();
            sb.AppendLine("# VFX Store - copies vers Resources/AubeliaVfxStore");
            foreach (var chemin in candidats)
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                if (source == null) continue;
                if (source.GetComponentsInChildren<ParticleSystem>(true).Length == 0)
                    continue;
                var cible = NomCible(source.name);
                if (faits.Contains(cible)) continue;
                var destination = "Assets/Resources/AubeliaVfxStore/" + cible + ".prefab";
                if (File.Exists(destination))
                {
                    sb.AppendLine("- `" + cible + "` deja present (base CC0), inchange. " +
                                  "Candidat Store ignore : " + chemin);
                    faits.Add(cible);
                    continue;
                }
                if (!AssetDatabase.CopyAsset(chemin, destination))
                {
                    sb.AppendLine("- ECHEC copie " + chemin + " -> " + destination);
                    continue;
                }
                Sanitiser(destination);
                faits.Add(cible);
                sb.AppendLine("- `" + cible + "` <- " + chemin);
            }
            sb.AppendLine();
            sb.AppendLine("Validation Play obligatoire : impact centre torse monstre,");
            sb.AppendLine("projectile parti de l'arme, aura basse visage degage, zone ellipse");
            sb.AppendLine("plate bottes visibles. Un effet qui cache le personnage est refuse.");
            var rapport = CatalogueStoreAubelia.EcrireRapport("vfx-copies", sb.ToString());
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Copie VFX terminee",
                faits.Count + " noms cibles traites. Rapport : " + rapport, "OK");
        }

        internal static void Sanitiser(string cheminPrefab)
        {
            var contenu = PrefabUtility.LoadPrefabContents(cheminPrefab);
            try
            {
                foreach (var col in contenu.GetComponentsInChildren<Collider>(true))
                    col.enabled = false; // jamais bloquer joueur/monstres
                foreach (var lumiere in contenu.GetComponentsInChildren<Light>(true))
                {
                    lumiere.intensity = Math.Min(lumiere.intensity, 2.5f);
                    lumiere.range = Math.Min(lumiere.range, 6f);
                    lumiere.shadows = LightShadows.None;
                }
                foreach (var ps in contenu.GetComponentsInChildren<ParticleSystem>(true))
                {
                    var main = ps.main;
                    main.maxParticles = Math.Min(main.maxParticles, 600);
                    main.loop = false;
                    main.stopAction = ParticleSystemStopAction.Destroy;
                }
                PrefabUtility.SaveAsPrefabAsset(contenu, cheminPrefab);
            }
            finally { PrefabUtility.UnloadPrefabContents(contenu); }
        }
    }
}
