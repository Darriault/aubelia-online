// Aubelia - validation animations personnages sculptes (2026-12-16).
// Menu : Aubelia > Personnages sculptes > Valider animations v2
// Controle le controller en place (GUID preserve), les clips UAL1/UAL2
// CC0 exacts, les parametres runtime et les prefabs Resources
// presents. Ne modifie ni scene, ni prefab, ni sauvegarde.
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Aubelia.Personnage3D.Sculpte;

public static class ValidationAnimationsSculptes
{
    const string Base = "Assets/Aubelia/Personnage3D/Sculpte";

    [MenuItem("Aubelia/Personnages sculptes/Valider animations v2")]
    public static void Valider()
    {
        var erreurs = new List<string>();
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(
            Base + "/Animations/PersonnageSculpte.controller");
        if (ctrl == null)
        {
            Debug.LogError("[Aubelia] Animations v2 : controller absent. "
                + "Lancer Reparer controller animations.");
            return;
        }

        var parametres = new Dictionary<string, AnimatorControllerParameterType>();
        foreach (var p in ctrl.parameters) parametres[p.name] = p.type;
        void Param(string nom, AnimatorControllerParameterType type)
        {
            if (!parametres.TryGetValue(nom, out var actuel))
                erreurs.Add("parametre absent : " + nom);
            else if (actuel != type)
                erreurs.Add("parametre " + nom + " type " + actuel
                            + ", attendu " + type);
        }
        Param("Vitesse", AnimatorControllerParameterType.Float);
        foreach (var nom in new[]
                 { "Attaque", "Sort", "Touche", "Esquive", "Atterrissage",
                   "Attaque2", "Attaque3", "Blocage", "Poing", "Lancer",
                   "ToucheFort", "Consommer", "Recolte", "Bucheron",
                   "Coffre" })
            Param(nom, AnimatorControllerParameterType.Trigger);
        foreach (var nom in new[]
                 { "Incantation", "Mort", "Nage", "EnLAir" })
            Param(nom, AnimatorControllerParameterType.Bool);

        var etats = new Dictionary<string, AnimatorState>();
        foreach (var s in ctrl.layers[0].stateMachine.states)
            etats[s.state.name] = s.state;
        var clipsAttendus = new Dictionary<string, string>
        {
            ["Idle"] = "Idle_Loop",
            ["Marche"] = "Walk_Loop",
            ["Course"] = "Jog_Fwd_Loop",
            ["Sprint"] = "Sprint_Loop",
            ["Attaque"] = "Sword_Attack",
            ["Incantation"] = "Spell_Simple_Idle_Loop",
            ["Sort"] = "Spell_Simple_Shoot",
            ["Touche"] = "Hit_Chest",
            ["Mort"] = "Death01",
            ["Esquive"] = "Roll",
            ["NageIdle"] = "Swim_Idle_Loop",
            ["Nage"] = "Swim_Fwd_Loop",
            ["Saut"] = "Jump_Loop",
            ["Atterrissage"] = "Jump_Land",
            // UAL2 CC0 (2026-12-16, meme rig que UAL1).
            ["Attaque2"] = "Sword_Regular_B",
            ["Attaque3"] = "Sword_Regular_C",
            ["Blocage"] = "Sword_Block",
            ["Poing"] = "Melee_Hook",
            ["Lancer"] = "OverhandThrow",
            ["ToucheFort"] = "Hit_Knockback",
            ["Consommer"] = "Consume",
            ["Recolte"] = "Farm_Harvest",
            ["Bucheron"] = "TreeChopping_Loop",
            ["Coffre"] = "Chest_Open",
        };
        foreach (var kv in clipsAttendus)
        {
            if (!etats.TryGetValue(kv.Key, out var etat))
            { erreurs.Add("etat absent : " + kv.Key); continue; }
            if (etat.motion == null)
            { erreurs.Add("etat sans clip : " + kv.Key); continue; }
            if (!etat.motion.name.EndsWith(kv.Value))
                erreurs.Add("etat " + kv.Key + " clip " + etat.motion.name
                            + ", attendu " + kv.Value);
        }

        // Boucles (gel QA 2026-12-17 15 h 35) : les etats tenus
        // doivent boucler a l'import, sinon jambes figees apres
        // un cycle en translation. Le filet runtime masque le
        // defaut en jeu, le validateur doit le nommer ici.
        foreach (var nom in new[]
                 { "Idle", "Marche", "Course", "Sprint",
                   "Incantation", "NageIdle", "Nage", "Bucheron" })
            if (etats.TryGetValue(nom, out var etatBoucle)
                && etatBoucle.motion is AnimationClip clipBoucle
                && !clipBoucle.isLooping)
                erreurs.Add("etat " + nom + " clip " + clipBoucle.name
                    + " non boucle (loopTime absent) — relancer "
                    + "Reparer controller animations (force les "
                    + "boucles *_Loop a l'import) puis menu 26");

        foreach (var t in ctrl.layers[0].stateMachine.anyStateTransitions)
            if (t.canTransitionToSelf)
                erreurs.Add("AnyState vers " + t.destinationState.name
                            + " peut se relancer lui-meme");

        // P0-3 (2026-12-16) : duree visible d'attaque alignee sur la
        // recharge 0,9 s et sortie locomotion presente. Un controller
        // repare avant ce correctif (speed 1, exitTime 0,92, pas de
        // sortie Course) doit echouer ici, pas en Play devant Dave.
        foreach (var nom in new[] { "Attaque", "Attaque2", "Attaque3" })
        {
            if (!etats.TryGetValue(nom, out var etatAttaque)
                || etatAttaque.motion == null) continue;
            float visible = etatAttaque.motion.averageDuration
                            / Mathf.Max(0.01f, etatAttaque.speed);
            if (visible < 0.55f || visible > 0.95f)
                erreurs.Add("etat " + nom + " duree visible "
                    + visible.ToString("0.00") + " s (clip "
                    + etatAttaque.motion.averageDuration.ToString("0.00")
                    + " s, speed " + etatAttaque.speed.ToString("0.00")
                    + "), vise ~0,85 s pour recharge 0,9 s — relancer "
                    + "Reparer controller animations");
            bool sortieIdle = false, sortieCourse = false;
            foreach (var t in etatAttaque.transitions)
            {
                if (t.destinationState == null) continue;
                if (t.destinationState.name == "Idle")
                {
                    sortieIdle = true;
                    if (!t.hasExitTime || t.exitTime > 0.9f)
                        erreurs.Add("etat " + nom + " sortie Idle "
                            + "exitTime " + t.exitTime.ToString("0.00")
                            + ", attendu <= 0,85");
                }
                if (t.destinationState.name == "Course")
                    sortieCourse = true;
            }
            if (!sortieIdle)
                erreurs.Add("etat " + nom + " sans sortie Idle");
            if (!sortieCourse)
                erreurs.Add("etat " + nom + " sans sortie Course "
                    + "(Vitesse > 2,9) — relancer Reparer controller "
                    + "animations");
        }

        // Correctifs video Dave 2026-12-17 : transitions directes
        // demarrage/arret, atterrissage court, sorties saut. Un
        // controller repare avant ce lot doit echouer ici.
        bool Sortie(string de, string vers)
        {
            if (!etats.TryGetValue(de, out var e)) return false;
            foreach (var t in e.transitions)
                if (t.destinationState != null
                    && t.destinationState.name == vers) return true;
            return false;
        }
        foreach (var (de, vers) in new[]
                 {
                     ("Idle", "Course"), ("Course", "Idle"),
                     ("Sprint", "Idle"), ("Saut", "Course"),
                     ("Saut", "Marche"), ("Atterrissage", "Course"),
                     ("Atterrissage", "Marche"),
                     // Sorties one-shot/incantation/mort/nage
                     // (audit nuit 2026-12-17) : sans elles, temps
                     // mort Idle jambes arretees corps en mouvement
                     // ou etat colle (nage/mort sans retour).
                     ("Esquive", "Course"), ("Esquive", "Marche"),
                     ("Touche", "Course"), ("Sort", "Course"),
                     ("Incantation", "Course"),
                     ("Incantation", "Marche"),
                     ("Mort", "Idle"), ("Nage", "Idle"),
                     ("NageIdle", "Idle"),
                 })
            if (!Sortie(de, vers))
                erreurs.Add("transition directe absente : " + de
                    + " -> " + vers + " — relancer Reparer "
                    + "controller animations");
        // Esquive/dash : Roll 1,47 s a speed 1 roulait sur place
        // apres l'impulsion physique breve (audit nuit
        // 2026-12-17) ; vise ~0,75 s visible.
        if (etats.TryGetValue("Esquive", out var etatEsquive)
            && etatEsquive.motion != null)
        {
            float visibleEsquive = etatEsquive.motion.averageDuration
                / Mathf.Max(0.01f, etatEsquive.speed);
            if (visibleEsquive > 0.95f)
                erreurs.Add("etat Esquive duree visible "
                    + visibleEsquive.ToString("0.00") + " s, vise "
                    + "~0,75 s (roll sur place apres dash) — "
                    + "relancer Reparer controller animations "
                    + "puis menu 26");
        }
        if (etats.TryGetValue("Atterrissage", out var etatLand)
            && etatLand.motion != null)
        {
            float visibleLand = etatLand.motion.averageDuration
                / Mathf.Max(0.01f, etatLand.speed);
            if (visibleLand > 0.60f)
                erreurs.Add("etat Atterrissage duree visible "
                    + visibleLand.ToString("0.00") + " s, vise "
                    + "~0,45 s (accroupi long, video Dave) — "
                    + "relancer Reparer controller animations");
        }

        int prefabs = 0;
        foreach (var guid in AssetDatabase.FindAssets(
                     "t:Prefab", new[] { "Assets/Resources/AubeliaSculpte" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) continue;
            prefabs++;
            // P0-1 : prefabs joueur/joueuse/tenues de classe exigent
            // le controller v2 complet ; les PNJ restent tolerants.
            string nomFichier = System.IO.Path.GetFileName(path);
            bool estJoueur = nomFichier.StartsWith("JoueurSculpte")
                || nomFichier.StartsWith("JoueuseSculptee")
                || nomFichier.StartsWith("Classe_joueur")
                || nomFichier.StartsWith("Classe_joueuse");
            string defaut = PresentationSculptee.ValiderPrefab(
                prefab, estJoueur);
            if (defaut != null)
                erreurs.Add(path + " : " + defaut);
        }

        if (erreurs.Count == 0)
            Debug.Log("[Aubelia] Animations v2 OK : " + etats.Count
                + " etats, " + parametres.Count + " parametres, "
                + prefabs + " prefabs Resources valides. Play : marche "
                + "4,2 m/s = Jog, Shift 6,8 = Sprint, sort = incantation "
                + "puis Spell_Simple_Shoot, dash = Roll. "
                + "Correction runtime PresentationSculptee (QA "
                + "2026-12-17 15 h 45, aucun menu requis) : bassin/"
                + "torse/pieds Attaque2/3, foulee Jog/Sprint "
                + "reduite + cadence, epee 0,84 m garde 0,11 m "
                + "tenue par la fusee.");
        else
            Debug.LogError("[Aubelia] Animations v2 : " + erreurs.Count
                + " erreur(s)\n- " + string.Join("\n- ", erreurs));
    }
}
#endif
