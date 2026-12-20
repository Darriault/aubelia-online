// Aubelia - branchement runtime REVERSIBLE des animations Store
// Humanoid (2026-12-16, active par defaut le 2026-12-17 sur demande
// de Dave : "Les animations tu integre tout ce que tu as").
//
// Principe : le controller valide PersonnageSculpte.controller et les
// prefabs joueur/joueuse/tenues de classe ne sont JAMAIS modifies.
// Si le flag est actif ET si les assets generes par le menu 26
// (MapperHumanoidCopieJoueurAubelia) existent dans Resources
// (controller Store + avatar Humanoid de la copie), on bascule
// l'Animator de l'instance joueur/joueuse dessus. Memes etats et
// parametres que le controller valide ; seuls les clips/speeds des
// etats remplaces changent (Incantation/Sort Kevin Iglesias,
// Attaque/Attaque2/Attaque3/Blocage/ToucheFort/Saut DoubleL,
// Touche/Mort Kevin ; Idle/Marche/Course/Sprint restent UAL
// Humanoid meme rig : adoption Store locomotion du 2026-12-17
// matin annulee 10 h 50, video Dave bras leves/croises en jeu
// alors que les clips sources mesures sont droits ;
// nage/esquive/lancer/metiers et
// tout etat dont le clip Store est absent restent UAL CC0
// Humanoid, repli etat par etat dans le menu 26).
// Flag inactif ou asset absent/invalide = comportement UAL actuel,
// inchange (repli automatique, raison journalisee une fois).
// Retour arriere = RetourUAL() avec le controller/avatar d'origine
// captures par l'appelant avant Appliquer().
//
// Defaut ON depuis le 2026-12-17, choix PlayerPrefs respecte : la
// cle n'etait exposee dans aucun menu avant ce lot, donc absente en
// pratique -> le defaut ON s'applique. Si Dave (ou un test manuel)
// avait explicitement ecrit 0, ce 0 est respecte tel quel ; la
// bascule visible vit dans Parametres (MenuParametresAubelia,
// section Personnages). PlayerPrefs seulement : la sauvegarde de
// partie n'est jamais touchee.
using System;
using UnityEngine;

namespace Aubelia.StorePacks
{
    public static class AnimationsStoreFlagAubelia
    {
        // Defaut ON (Dave, 2026-12-17). Un choix explicite deja
        // enregistre dans PlayerPrefs prime toujours sur ce defaut.
        public const bool ActiveParDefaut = true;
        const string Cle = "Aubelia.Reglages.AnimationsStoreHumanoid";

        /// <summary>Declenche quand le joueur bascule Store / UAL
        /// dans les Parametres (application immediate en jeu).</summary>
        public static event Action<bool> Change;

        public static bool Active =>
            PlayerPrefs.GetInt(Cle, ActiveParDefaut ? 1 : 0) != 0;

        /// <summary>Vrai si un choix explicite existe deja (le defaut
        /// ne s'applique alors plus).</summary>
        public static bool ChoixExplicite => PlayerPrefs.HasKey(Cle);

        public static void Definir(bool actif)
        {
            bool change = !ChoixExplicite || Active != actif;
            PlayerPrefs.SetInt(Cle, actif ? 1 : 0);
            PlayerPrefs.Save();
            if (change) Change?.Invoke(actif);
        }

        static bool _repliJournalise;

        // Retourne true seulement si la bascule a reellement eu lieu.
        // controllerOrigine/avatarOrigine : captures AVANT l'appel,
        // restaures tels quels si la bascule echoue en cours de route
        // (avatar incompatible avec la hierarchie, ex. tenue de
        // classe sur l'autre modele Peasant/Ranger du meme sexe).
        public static bool Appliquer(Animator animator, bool femme,
            RuntimeAnimatorController controllerOrigine,
            Avatar avatarOrigine)
        {
            if (animator == null || !Active) return false;
            string suffixe = femme ? "Femme" : "Homme";
            // RuntimeAnimatorController : trouve aussi bien la copie
            // complete PersonnageSculpteStore*.controller (menu 26
            // relance, speeds recalibrees) que l'ancien
            // .overrideController du 2026-12-16 (5 etats, speeds UAL
            // heritees) si le menu n'a pas encore ete relance apres
            // transfert. Le menu 26 supprime l'ancien override avant
            // de creer la copie : jamais les deux sous le meme nom.
            var controllerStore = Resources.Load<RuntimeAnimatorController>(
                "AubeliaSculpte/PersonnageSculpteStore" + suffixe);
            var avatar = Resources.Load<Avatar>(
                "AubeliaSculpte/AvatarJoueurHumanoid" + suffixe);
            // Gate anti-mixte (video Dave 2026-12-17) : un avatar
            // Humanoid avec des clips UAL Generic restants retombe
            // en zero pose (bassin au sol, bras horizontaux, corps
            // enfonce jusqu'a la taille). Le controller Store n'est
            // accepte que 100 % Humanoid ; sinon repli UAL integral.
            bool mixte = controllerStore != null &&
                System.Array.Exists(controllerStore.animationClips,
                    c => c == null || !c.isHumanMotion);
            if (controllerStore == null || avatar == null
                || !avatar.isHuman || !avatar.isValid || mixte)
            {
                if (!_repliJournalise)
                {
                    _repliJournalise = true;
                    Debug.LogWarning("[Aubelia] Animations Store : assets "
                        + "Humanoid absents/invalides (" + suffixe
                        + (mixte ? ", controller mixte Generic+Humanoid" : "")
                        + "), UAL conserve. Lancer le menu Aubelia > "
                        + "Store packs > 26 - Mapper Humanoid copie "
                        + "joueur + comparer.");
                }
                return false;
            }
            animator.avatar = avatar;
            animator.runtimeAnimatorController = controllerStore;
            animator.applyRootMotion = false; // physique = moteur
            // Filet hierarchie : l'avatar vient de la copie
            // Male_Peasant (Homme) / Female_Ranger (Femme) ; les
            // tenues de classe utilisent aussi Male_Ranger /
            // Female_Peasant, memes noms d'os Quaternius. Si un os
            // requis ne se resout pas sur cette instance, retour UAL
            // immediat plutot qu'un corps fige ou deforme.
            if (animator.GetBoneTransform(HumanBodyBones.Hips) == null
                || animator.GetBoneTransform(HumanBodyBones.Head) == null
                || animator.GetBoneTransform(HumanBodyBones.RightHand)
                    == null
                || animator.GetBoneTransform(HumanBodyBones.LeftFoot)
                    == null
                || animator.GetBoneTransform(HumanBodyBones.RightFoot)
                    == null)
            {
                Debug.LogWarning("[Aubelia] Animations Store : avatar "
                    + suffixe + " incompatible avec cette hierarchie "
                    + "(os requis introuvable), retour UAL.");
                RetourUAL(animator, controllerOrigine, avatarOrigine);
                return false;
            }
            Debug.Log("[Aubelia] Animations Store actives (" + suffixe
                      + ", " + controllerStore.name + ").");
            return true;
        }

        public static void RetourUAL(Animator animator,
            RuntimeAnimatorController controllerOrigine,
            Avatar avatarOrigine)
        {
            if (animator == null) return;
            animator.runtimeAnimatorController = controllerOrigine;
            animator.avatar = avatarOrigine;
            animator.applyRootMotion = false;
        }
    }
}
