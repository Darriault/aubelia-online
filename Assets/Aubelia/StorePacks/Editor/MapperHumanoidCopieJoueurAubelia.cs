// Aubelia - mapping Avatar Humanoid sur COPIE du joueur sculpte +
// comparaison clips Store vs UAL (2026-12-16 ; mapping etendu et
// activation par defaut le 2026-12-17, Dave : "Les animations tu
// integre tout ce que tu as").
// Vit dans Assets/Aubelia/StorePacks/Editor/ (avec
// ComparaisonAnimationsStoreRuntime.cs et
// AnimationsStoreFlagAubelia.cs dans StorePacks/Runtime/).
//
// Menu : Aubelia > Store packs > 26 - Mapper Humanoid copie joueur + comparer
// Batchmode (aucun dialogue) :
//   -executeMethod Aubelia.StorePacks.Editor.MapperHumanoidCopieJoueurAubelia.ExecuterBatch
//
// Cause de la T-pose en test Store (Play 2026-12-16) : les modeles
// Quaternius Aubelia sont importes en Generic (animationType 2,
// avatarSetup 0) et les prefabs joueur/joueuse ont m_Avatar vide,
// alors que les clips Kevin Iglesias / DoubleL sont Humanoid
// (animationType 3). Sans Avatar Humanoid sur le personnage, un clip
// Humanoid ne retargete pas : T-pose.
//
// Regles Dave appliquees par construction :
// - JAMAIS l'original : copie des FBX Male_Peasant/Female_Ranger et
//   copie des prefabs Resources JoueurSculpte/JoueuseSculptee dans
//   StorePacks/HumanoidTest. Controller valide et prefabs valides
//   intacts (verifie dans le rapport).
// - Mapping os explicite par noms (rig Quaternius), rapport des os
//   mappes/manquants ; adoption (copie complete du controller valide
//   + avatar dans Resources, flag runtime ON par defaut depuis le
//   2026-12-17, choix PlayerPrefs explicite respecte) seulement si
//   mapping requis complet, avatar valide, bras en T-pose, arme en
//   main et clips coeur (incantation/sort/combo) presents Humanoid.
//   Sinon rapport clair du blocage et UAL reste la base.
// - Copie complete plutot qu'OverrideController : un override ne
//   peut pas changer la speed d'etat, or les speeds UAL heritees
//   (Attaque 1,80 / Attaque2 0,75 / Attaque3 2,35, calees sur les
//   clips UAL) donnaient Attaque2 DoubleL visible 3,47 s pour une
//   recharge de 0,9 s. La copie recalibre les speeds des etats
//   remplaces (rapport etat par etat) ; transitions/parametres/
//   etats non remplaces sont ceux du controller valide, inchanges.
// - Clips DoubleL : dossier "FBX Unity" seulement, variantes InPlace,
//   jamais les doublons "FBX Unreal". Root motion coupe partout
//   (physique = moteur), incantation en vraie duree de clip.
// - Aucune scene de Dave touchee, aucune sauvegarde lue/ecrite.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aubelia.StorePacks.Editor
{
    public static class MapperHumanoidCopieJoueurAubelia
    {
        const string RacineTest = CatalogueStoreAubelia.Racine + "/HumanoidTest";
        const string DossierModeles = RacineTest + "/Modeles";
        const string DossierPrefabs = RacineTest + "/Prefabs";
        const string DossierAnimations = RacineTest + "/Animations";
        const string CheminControllerComparaison =
            RacineTest + "/ComparaisonAnimationsStore.controller";
        const string CheminScene = CatalogueStoreAubelia.ScenesTest +
            "/TestStore_HumanoidComparaison.unity";
        const string ControllerValide =
            "Assets/Aubelia/Personnage3D/Sculpte/Animations/" +
            "PersonnageSculpte.controller";

        // Mapping Humanoid -> os Quaternius (noms exacts du rig UAL /
        // Universal Base, verifies dans Male_Peasant.fbx et
        // Female_Ranger.fbx : root, pelvis, spine_01..03, neck_01,
        // Head, clavicle/upperarm/lowerarm/hand _l/_r, doigts
        // thumb/index/middle/ring/pinky _01..03, thigh/calf/foot/ball).
        static readonly (string Humain, string Os)[] Mapping =
        {
            ("Hips", "pelvis"),
            ("LeftUpperLeg", "thigh_l"), ("RightUpperLeg", "thigh_r"),
            ("LeftLowerLeg", "calf_l"), ("RightLowerLeg", "calf_r"),
            ("LeftFoot", "foot_l"), ("RightFoot", "foot_r"),
            ("LeftToes", "ball_l"), ("RightToes", "ball_r"),
            ("Spine", "spine_01"), ("Chest", "spine_02"),
            ("UpperChest", "spine_03"),
            ("Neck", "neck_01"), ("Head", "Head"),
            ("LeftShoulder", "clavicle_l"), ("RightShoulder", "clavicle_r"),
            ("LeftUpperArm", "upperarm_l"), ("RightUpperArm", "upperarm_r"),
            ("LeftLowerArm", "lowerarm_l"), ("RightLowerArm", "lowerarm_r"),
            ("LeftHand", "hand_l"), ("RightHand", "hand_r"),
            ("Left Thumb Proximal", "thumb_01_l"),
            ("Left Thumb Intermediate", "thumb_02_l"),
            ("Left Thumb Distal", "thumb_03_l"),
            ("Left Index Proximal", "index_01_l"),
            ("Left Index Intermediate", "index_02_l"),
            ("Left Index Distal", "index_03_l"),
            ("Left Middle Proximal", "middle_01_l"),
            ("Left Middle Intermediate", "middle_02_l"),
            ("Left Middle Distal", "middle_03_l"),
            ("Left Ring Proximal", "ring_01_l"),
            ("Left Ring Intermediate", "ring_02_l"),
            ("Left Ring Distal", "ring_03_l"),
            ("Left Little Proximal", "pinky_01_l"),
            ("Left Little Intermediate", "pinky_02_l"),
            ("Left Little Distal", "pinky_03_l"),
            ("Right Thumb Proximal", "thumb_01_r"),
            ("Right Thumb Intermediate", "thumb_02_r"),
            ("Right Thumb Distal", "thumb_03_r"),
            ("Right Index Proximal", "index_01_r"),
            ("Right Index Intermediate", "index_02_r"),
            ("Right Index Distal", "index_03_r"),
            ("Right Middle Proximal", "middle_01_r"),
            ("Right Middle Intermediate", "middle_02_r"),
            ("Right Middle Distal", "middle_03_r"),
            ("Right Ring Proximal", "ring_01_r"),
            ("Right Ring Intermediate", "ring_02_r"),
            ("Right Ring Distal", "ring_03_r"),
            ("Right Little Proximal", "pinky_01_r"),
            ("Right Little Intermediate", "pinky_02_r"),
            ("Right Little Distal", "pinky_03_r"),
            // Absents du rig Quaternius (optionnels Humanoid, ne
            // bloquent pas) : Jaw, LeftEye, RightEye.
        };

        // Clips de comparaison : etat -> FBX exact (inventaire PC
        // 2026-12-16). Kevin Male/Female, DoubleL FBX Unity InPlace.
        static readonly (string Etat, string Fbx)[] ClipsComparaison =
        {
            ("Kevin_CastingEnter",
             "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Spellcasting/HumanM@CastingEnter01.fbx"),
            ("Kevin_CastingIdle",
             "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Spellcasting/HumanM@CastingIdle01.fbx"),
            ("Kevin_MagicDirectR_Cast",
             "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Spellcasting/MagicAttacks/Directional/HumanM@MagicAttackDirect1H01_R - Cast.fbx"),
            ("Kevin_CastingExit",
             "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Spellcasting/HumanM@CastingExit01.fbx"),
            ("Kevin_CombatIdle1H",
             "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/1H/HumanM@CombatIdle1H01.fbx"),
            ("KevinF_CastingIdle",
             "Assets/Kevin Iglesias/Human Animations/Animations/Female/Combat/Spellcasting/HumanF@CastingIdle01.fbx"),
            ("KevinF_MagicDirectR_Cast",
             "Assets/Kevin Iglesias/Human Animations/Animations/Female/Combat/Spellcasting/MagicAttacks/Directional/HumanF@MagicAttackDirect1H01_R - Cast.fbx"),
            ("DoubleL_Combo1",
             "Assets/DoubleL/FBX Unity/One Hand Up/Attack_A/InPlace/1Hand_Up_Attack_A_1_InPlace.fbx"),
            ("DoubleL_Combo2",
             "Assets/DoubleL/FBX Unity/One Hand Up/Attack_A/InPlace/1Hand_Up_Attack_A_2_InPlace.fbx"),
            ("DoubleL_Combo3",
             "Assets/DoubleL/FBX Unity/One Hand Up/Attack_A/InPlace/1Hand_Up_Attack_A_3_InPlace.fbx"),
            ("DoubleL_Dialogue1",
             "Assets/DoubleL/FBX Unity/NPC/Dialogue/Dialogue_1.fbx"),
            ("DoubleL_Dialogue3",
             "Assets/DoubleL/FBX Unity/NPC/Dialogue/Dialogue_3.fbx"),
            ("DoubleL_BowIdle",
             "Assets/DoubleL/FBX Unity/Bow/Movement/Idle/Idle/Bow_Idle_B.fbx"),
            ("DoubleL_BowAttackA",
             "Assets/DoubleL/FBX Unity/Bow/Attack A/Bow_Attack_A_1_All.fbx"),
            ("DoubleL_BowAttackB",
             "Assets/DoubleL/FBX Unity/Bow/Attack B/Bow_Attack_B_1_All.fbx"),
            // --- Extension 2026-12-17 (inventaire SSH lecture seule
            // du 2026-12-17, noms FBX exacts ; FBX Unreal exclus) ---
            // Etats adoptes : Blocage/Touche/ToucheFort/Mort.
            ("Kevin_CombatDamage",
             "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/HumanM@CombatDamage01.fbx"),
            ("KevinF_CombatDamage",
             "Assets/Kevin Iglesias/Human Animations/Animations/Female/Combat/HumanF@CombatDamage01.fbx"),
            ("Kevin_Death",
             "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/HumanM@Death01.fbx"),
            ("KevinF_Death",
             "Assets/Kevin Iglesias/Human Animations/Animations/Female/Combat/HumanF@Death01.fbx"),
            ("DoubleL_BlockHit",
             "Assets/DoubleL/FBX Unity/One Hand Up/Sheild/Hit/InPlace/1Hand_Up_Shield_Block_Hit_1_InPlace.fbx"),
            ("DoubleL_HitB4",
             "Assets/DoubleL/FBX Unity/Hit/InPlace/Hit_B_4_InPlace.fbx"),
            ("DoubleL_HitB5",
             "Assets/DoubleL/FBX Unity/Hit/InPlace/Hit_B_5_InPlace.fbx"),
            // Idle/locomotion/saut adoptes le 2026-12-17 apres la
            // video de Dave (idle jambes ecartees, Jog exagere a
            // 4,2 m/s, saut bras en T) : Kevin_Idle01/F,
            // DoubleL_WalkF/RunF/SprintF/JumpB remplacent les etats
            // joueur dans CreerControllersStore, repli UAL Humanoid
            // etat par etat si absent. Dialogue PNJ : comparaison
            // seulement. Cadences pieds a prouver en QA Play.
            ("Kevin_Idle01",
             "Assets/Kevin Iglesias/Human Animations/Animations/Male/Idles/HumanM@Idle01.fbx"),
            ("KevinF_Idle01",
             "Assets/Kevin Iglesias/Human Animations/Animations/Female/Idles/HumanF@Idle01.fbx"),
            ("Kevin_RunForward",
             "Assets/Kevin Iglesias/Human Animations/Animations/Male/Movement/Run/HumanM@Run01_Forward.fbx"),
            ("Kevin_Attack1HR",
             "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/1H/HumanM@Attack1H01_R.fbx"),
            ("Kevin_CastingDamage",
             "Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Spellcasting/HumanM@CastingDamage01.fbx"),
            ("DoubleL_BlockIdle",
             "Assets/DoubleL/FBX Unity/One Hand Up/Sheild/Idle/1Hand_Up_Shield_Block_Idle_1.fbx"),
            ("DoubleL_StandIdle",
             "Assets/DoubleL/FBX Unity/One Hand Up/Movement/Idle/Idle/1Hand_Up_Stand_Idle_A_2.fbx"),
            ("DoubleL_WalkF",
             "Assets/DoubleL/FBX Unity/One Hand Up/Movement/Walk/Base/InPlace/1Hand_Up_Walk_A_F_InPlace.fbx"),
            ("DoubleL_RunF",
             "Assets/DoubleL/FBX Unity/One Hand Up/Movement/Run/Base/InPlace/1Hand_Up_Run_A_F_InPlace.fbx"),
            ("DoubleL_SprintF",
             "Assets/DoubleL/FBX Unity/One Hand Up/Movement/Sprint/Base/InPlace/1Hand_Up_Sprint_A_F_InPlace.fbx"),
            ("DoubleL_JumpB",
             "Assets/DoubleL/FBX Unity/One Hand Up/Jump/InPlace/1Hand_Up_Jump_B_InPlace.fbx"),
            ("DoubleL_Dialogue2",
             "Assets/DoubleL/FBX Unity/NPC/Dialogue/Dialogue_2.fbx"),
            ("DoubleL_Dialogue4",
             "Assets/DoubleL/FBX Unity/NPC/Dialogue/Dialogue_4.fbx"),
            ("DoubleL_Dialogue5",
             "Assets/DoubleL/FBX Unity/NPC/Dialogue/Dialogue_5.fbx"),
        };

        // Clips coeur : sans eux (absents ou non Humanoid), aucune
        // adoption - un avatar Humanoid sans les clips qui le
        // justifient n'apporterait que le risque du mixte
        // Generic+Humanoid. Les clips etendus (Blocage/Touche/
        // ToucheFort/Mort) sont optionnels etat par etat : absent =
        // clip UAL conserve dans la copie, note au rapport.
        static readonly string[] ClipsCoeur =
        {
            "Kevin_CastingIdle", "Kevin_MagicDirectR_Cast",
            "KevinF_CastingIdle", "KevinF_MagicDirectR_Cast",
        };

        sealed class ResultatPerso
        {
            public string Nom;          // JoueurSculpte / JoueuseSculptee
            public string Suffixe;      // Homme / Femme
            public string CheminPrefabCopie;
            public Avatar Avatar;
            public bool MappingComplet;
            public bool BrasTPose;
            public bool ArmeEnMain;
            public List<string> Manquants = new List<string>();
        }

        [MenuItem("Aubelia/Store packs/26 - Mapper Humanoid copie joueur + comparer")]
        public static void Menu() { Executer(); }

        // Entree batchmode : aucun dialogue, rapport dans
        // StorePacks/Rapports, code de sortie via exception si blocage
        // dur (pack absent) pour que l'automation le voie.
        public static void ExecuterBatch()
        {
            CatalogueStoreAubelia.SansDialogue = true;
            Executer();
        }

        public static void Executer()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Mapping Humanoid copie joueur + comparaison Store vs UAL");
            sb.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") +
                          " - Unity " + Application.unityVersion);
            sb.AppendLine("Originaux jamais modifies ; copies dans `" +
                          RacineTest + "`.");
            sb.AppendLine();
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("[HumanoidTest] Sortir du Play avant le menu 26.");
                return;
            }
            try
            {
                CatalogueStoreAubelia.AssurerDossiers();
                Directory.CreateDirectory(DossierModeles);
                Directory.CreateDirectory(DossierPrefabs);
                Directory.CreateDirectory(DossierAnimations);
                AssetDatabase.Refresh();

                var clips = ChargerClips(sb);
                var homme = MapperPersonnage(sb, "JoueurSculpte", "Homme",
                    "Assets/Aubelia/Personnage3D/Sculpte/Modeles/Male_Peasant.fbx");
                var femme = MapperPersonnage(sb, "JoueuseSculptee", "Femme",
                    "Assets/Aubelia/Personnage3D/Sculpte/Modeles/Female_Ranger.fbx");

                var controller = CreerControllerComparaison(sb, clips);
                foreach (var perso in new[] { homme, femme })
                    if (perso != null)
                        BrancherCopie(sb, perso, controller);
                CreerSceneComparaison(sb, homme, femme, controller);

                var clipsUalHumanoid = ChargerClipsUalHumanoid(sb,
                    homme != null ? homme.Avatar : null);
                bool ualHumanoidOk = EtatsUalHumanoid.All(e =>
                    clipsUalHumanoid.TryGetValue(e.Clip, out var c)
                    && c != null && c.isHumanMotion);
                if (!ualHumanoidOk)
                    sb.AppendLine("- **Clips UAL Humanoid manquants** : " +
                        string.Join(", ", EtatsUalHumanoid
                            .Where(e => !clipsUalHumanoid.TryGetValue(
                                e.Clip, out var c) || c == null
                                || !c.isHumanMotion)
                            .Select(e => e.Etat + "/" + e.Clip)) +
                        " - adoption refusee, jamais de mixte " +
                        "Generic+Humanoid (zero pose, video Dave).");
                bool coeurOk = ClipsCoeur.All(k =>
                    clips.TryGetValue(k, out var c)
                    && c != null && c.isHumanMotion);
                if (!coeurOk)
                    sb.AppendLine("- **Clips coeur absents/non Humanoid** : "
                        + string.Join(", ", ClipsCoeur.Where(k =>
                            !clips.TryGetValue(k, out var c)
                            || c == null || !c.isHumanMotion)));
                bool adoption = homme != null && femme != null
                    && homme.MappingComplet && femme.MappingComplet
                    && homme.BrasTPose && femme.BrasTPose
                    && homme.ArmeEnMain && femme.ArmeEnMain
                    && coeurOk && ualHumanoidOk;
                sb.AppendLine();
                if (adoption)
                {
                    CreerControllersStore(sb, homme, femme, clips,
                        clipsUalHumanoid);
                    sb.AppendLine("## Adoption active (flag ON par defaut, 2026-12-17)");
                    sb.AppendLine("- Copies completes du controller valide " +
                        "(clips/speeds Store sur les etats remplaces) + " +
                        "avatars dans `Assets/Resources/AubeliaSculpte/` ; " +
                        "bascule joueur/joueuse/tenues de classe via " +
                        "AnimationsStoreFlagAubelia (PlayerPrefs, defaut ON, " +
                        "choix explicite respecte, bascule Parametres > " +
                        "Personnages). Controller valide intact, repli UAL " +
                        "automatique si assets absents/invalides.");
                }
                else
                {
                    sb.AppendLine("## Adoption REFUSEE - UAL reste la base");
                    sb.AppendLine("- Voir blocages ci-dessus (os manquants, " +
                        "bras hors T-pose, arme, ou clip coeur absent/non " +
                        "Humanoid). Aucun controller Store cree ; le " +
                        "branchement runtime retombe sur UAL.");
                }
                VerifierOriginaux(sb);
            }
            catch (Exception e)
            {
                sb.AppendLine("## ERREUR");
                sb.AppendLine(e.ToString());
                Debug.LogError("[HumanoidTest] " + e);
            }
            var rapport = CatalogueStoreAubelia.EcrireRapport(
                "humanoid-mapping", sb.ToString());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[HumanoidTest] Termine. Rapport : " + rapport);
        }

        // ---------- Clips ----------
        // Etats restants du controller valide : clips UAL convertis
        // Humanoid (copies FBX, originaux Generic intacts). Sans eux,
        // le controller Store etait mixte Generic+Humanoid : sous
        // avatar Humanoid, Idle/Marche/etc. retombaient en zero pose
        // (bassin au sol, bras horizontaux, personnage enfonce
        // jusqu'a la taille - video Dave 2026-12-17). Le controller
        // Store doit etre 100 % Humanoid, gate runtime a l'appui.
        static readonly (string Etat, string Clip)[] EtatsUalHumanoid =
        {
            ("Idle", "Idle_Loop"), ("Marche", "Walk_Loop"),
            ("Course", "Jog_Fwd_Loop"), ("Sprint", "Sprint_Loop"),
            ("Esquive", "Roll"), ("NageIdle", "Swim_Idle_Loop"),
            ("Nage", "Swim_Fwd_Loop"), ("Saut", "Jump_Loop"),
            ("Atterrissage", "Jump_Land"), ("Poing", "Melee_Hook"),
            ("Lancer", "OverhandThrow"),
            ("Consommer", "Consume"), ("Recolte", "Farm_Harvest"),
            ("Bucheron", "TreeChopping_Loop"),
            ("Coffre", "Chest_Open"),
            // Attaque/2/3 : retour UAL meme rig 2026-12-17 (Dave :
            // jambes d'attaque "dans tous les sens"). Le combo
            // DoubleL passait par le meme retarget inter-rig qui
            // relevait les bras en locomotion et vrillait le corps/
            // les pieds (video 11 h 19, 8,5-9,1 s). Sword_Attack/
            // Regular_B/C UAL convertis Humanoid = zero retarget,
            // jambes du clip d'origine, speed builder conservee
            // (longueur/0,85). DoubleL Combo reste en turntable.
            // B/C demarrent accroupis (segments de combo, QA Play
            // 2026-12-17 15 h 17) : correction bassin/torse/pieds
            // + foulee Jog/Sprint reduite dans PresentationSculptee
            // (runtime, UAL et Store), aucun menu 26 requis pour
            // ce lot ; relancer le menu 26 seulement si le
            // controller valide change par ailleurs.
            ("Attaque", "Sword_Attack"),
            ("Attaque2", "Sword_Regular_B"),
            ("Attaque3", "Sword_Regular_C"),
        };

        static Dictionary<string, AnimationClip> ChargerClipsUalHumanoid(
            StringBuilder sb, Avatar avatarSource)
        {
            var clips = new Dictionary<string, AnimationClip>();
            sb.AppendLine("## Clips UAL convertis Humanoid (copies)");
            if (avatarSource == null || !avatarSource.isValid)
            {
                sb.AppendLine("- Avatar source absent/invalide : " +
                    "conversion UAL impossible.");
                return clips;
            }
            foreach (string fichier in new[]
                     { "UAL1_Standard.fbx", "UAL2_Standard.fbx" })
            {
                string source = "Assets/Aubelia/Personnage3D/Sculpte/" +
                    "Animations/" + fichier;
                string copie = DossierAnimations + "/" +
                    Path.GetFileNameWithoutExtension(fichier) +
                    "_Humanoid.fbx";
                SupprimerSiGenere(copie);
                if (!AssetDatabase.CopyAsset(source, copie))
                {
                    sb.AppendLine("- **BLOCAGE** copie refusee : `" +
                        copie + "`");
                    continue;
                }
                AssetDatabase.Refresh();
                var importer = (ModelImporter)
                    AssetImporter.GetAtPath(copie);
                importer.animationType =
                    ModelImporterAnimationType.Human;
                importer.avatarSetup =
                    ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = avatarSource;
                // CAUSE DU GEL (QA Play 2026-12-17 15 h 35) : les
                // clips *_Loop n'avaient loopTime nulle part (ni
                // builder, ni ici, meta FBX par defaut = boucle
                // coupee). L'Animator joue UN cycle puis clampe la
                // derniere frame pendant que normalizedTime
                // continue (Course norm 1,30 -> 3,30 pose split
                // identique, gelPiedsMax 0,83 s ; Sprint idem).
                // Le nom *_Loop ne boucle rien tout seul : forcer
                // loopTime/loopPose sur chaque take *_Loop de la
                // copie Humanoid, avant reimport.
                var prises = importer.clipAnimations;
                if (prises == null || prises.Length == 0)
                    prises = importer.defaultClipAnimations;
                int boucles = 0;
                foreach (var prise in prises)
                {
                    string nomPrise = prise.name ?? "";
                    int barrePrise = nomPrise.LastIndexOf('|');
                    if (barrePrise >= 0)
                        nomPrise = nomPrise.Substring(barrePrise + 1);
                    if (!nomPrise.EndsWith("_Loop",
                            StringComparison.Ordinal)) continue;
                    prise.loopTime = true;
                    prise.loopPose = true;
                    boucles++;
                }
                importer.clipAnimations = prises;
                importer.SaveAndReimport();
                sb.AppendLine("- `" + copie + "` : loopTime force " +
                    "sur " + boucles + " clips *_Loop (gel 15 h 35).");
                int n = 0;
                foreach (var clip in AssetDatabase
                             .LoadAllAssetsAtPath(copie)
                             .OfType<AnimationClip>())
                {
                    if (clip.name.Contains("__preview__")) continue;
                    string nom = clip.name;
                    int barre = nom.LastIndexOf('|');
                    if (barre >= 0) nom = nom.Substring(barre + 1);
                    if (!clips.ContainsKey(nom))
                    { clips[nom] = clip; n++; }
                }
                sb.AppendLine("- `" + copie + "` : " + n +
                    " clips Humanoid charges.");
            }
            foreach (var (etat, nom) in EtatsUalHumanoid)
                sb.AppendLine("- " + etat + " -> " + nom + " : " +
                    (clips.TryGetValue(nom, out var c) && c != null
                        ? c.length.ToString("0.00") + " s, Humanoid=" +
                          c.isHumanMotion + ", boucle=" + c.isLooping
                        : "**ABSENT**"));
            sb.AppendLine();
            return clips;
        }

        static Dictionary<string, AnimationClip> ChargerClips(StringBuilder sb)
        {
            sb.AppendLine("## Clips Store charges (FBX Unity seulement)");
            sb.AppendLine("| Etat comparaison | Clip reel | Duree (s) | Boucle | Humanoid | Root curves |");
            sb.AppendLine("|---|---|---|---|---|---|");
            var clips = new Dictionary<string, AnimationClip>();
            foreach (var (etat, fbx) in ClipsComparaison)
            {
                if (fbx.IndexOf("FBX Unreal", StringComparison.OrdinalIgnoreCase) >= 0)
                    throw new InvalidOperationException(
                        "Doublon Unreal interdit : " + fbx);
                var clip = AssetDatabase.LoadAllAssetsAtPath(fbx)
                    .OfType<AnimationClip>()
                    .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
                clips[etat] = clip;
                sb.AppendLine(clip == null
                    ? "| " + etat + " | **ABSENT** `" + fbx + "` | - | - | - | - |"
                    : "| " + etat + " | " + clip.name + " | " +
                      clip.length.ToString("0.00") + " | " +
                      (clip.isLooping ? "oui" : "non") + " | " +
                      (clip.isHumanMotion ? "oui" : "**NON**") + " | " +
                      (clip.hasRootCurves ? "oui (coupe, InPlace prefere)" : "non") + " |");
            }
            sb.AppendLine();
            return clips;
        }

        // ---------- Mapping sur copie du modele ----------
        static ResultatPerso MapperPersonnage(StringBuilder sb, string nom,
            string suffixe, string fbxSource)
        {
            sb.AppendLine("## " + nom + " (" + suffixe + ")");
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(fbxSource);
            if (source == null)
            {
                sb.AppendLine("- **BLOCAGE** modele source absent : `" + fbxSource + "`");
                return null;
            }
            string copieFbx = DossierModeles + "/" +
                Path.GetFileNameWithoutExtension(fbxSource) + "_HumanoidTest.fbx";
            SupprimerSiGenere(copieFbx);
            if (!AssetDatabase.CopyAsset(fbxSource, copieFbx))
            {
                sb.AppendLine("- **BLOCAGE** copie FBX refusee : `" + copieFbx + "`");
                return null;
            }
            AssetDatabase.Refresh();

            var resultat = new ResultatPerso { Nom = nom, Suffixe = suffixe };
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(copieFbx));
            try
            {
                var os = new Dictionary<string, Transform>();
                foreach (var t in instance.GetComponentsInChildren<Transform>(true))
                    if (!os.ContainsKey(t.name)) os[t.name] = t;

                // Os requis Humanoid selon Unity lui-meme.
                var requis = new HashSet<string>();
                for (int i = 0; i < HumanTrait.RequiredBoneCount; i++)
                    requis.Add(HumanTrait.BoneName[i]);
                foreach (var (humain, osNom) in Mapping)
                {
                    bool present = os.ContainsKey(osNom);
                    if (!present && requis.Contains(humain))
                        resultat.Manquants.Add(humain + " -> " + osNom);
                    sb.AppendLine("- " + humain + " -> `" + osNom + "` : " +
                        (present ? "ok" : requis.Contains(humain)
                            ? "**MANQUANT (requis)**" : "absent (optionnel)"));
                }
                foreach (var humain in requis)
                    if (!Mapping.Any(m => m.Humain == humain))
                        resultat.Manquants.Add(humain + " -> (aucun mapping propose)");
                resultat.MappingComplet = resultat.Manquants.Count == 0;
                sb.AppendLine("- Optionnels absents du rig : Jaw, LeftEye, " +
                              "RightEye (ne bloquent pas Humanoid).");

                // T-pose : bras quasi horizontaux dans la pose d'import.
                float angleL = AngleBras(os, "upperarm_l", "lowerarm_l");
                float angleR = AngleBras(os, "upperarm_r", "lowerarm_r");
                resultat.BrasTPose = angleL <= 30f && angleR <= 30f;
                sb.AppendLine("- Angle bras/horizontale : gauche " +
                    angleL.ToString("0") + " deg, droite " +
                    angleR.ToString("0") + " deg -> " +
                    (resultat.BrasTPose
                        ? "T-pose plausible, l'importeur Humanoid l'impose."
                        : "**hors T-pose** : avatar de reference fausse, " +
                          "adoption refusee tant que la pose d'import " +
                          "n'est pas corrigee dans le modele copie."));

                var description = new HumanDescription
                {
                    human = Mapping
                        .Where(m => os.ContainsKey(m.Os))
                        .Select(m => new HumanBone
                        {
                            boneName = m.Os,
                            humanName = m.Humain,
                            limit = new HumanLimit { useDefaultValues = true },
                        }).ToArray(),
                    skeleton = instance
                        .GetComponentsInChildren<Transform>(true)
                        .Select(t => new SkeletonBone
                        {
                            name = t.name,
                            // SkeletonBone.parentName est interne
                            // a Unity (CS0122, Safe Mode Dave
                            // 2026-12-17) : l'API publique ne
                            // l'expose pas. L'importeur reconstruit
                            // la hierarchie depuis le modele
                            // (parents corrects dans l'avatar
                            // genere, verifie le 2026-12-17).
                            position = t.localPosition,
                            rotation = t.localRotation,
                            scale = t.localScale,
                        }).ToArray(),
                    upperArmTwist = 0.5f,
                    lowerArmTwist = 0.5f,
                    upperLegTwist = 0.5f,
                    lowerLegTwist = 0.5f,
                    armStretch = 0.05f,
                    legStretch = 0.05f,
                    feetSpacing = 0f,
                    hasTranslationDoF = false,
                };
                var importer = (ModelImporter)AssetImporter.GetAtPath(copieFbx);
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup =
                    ModelImporterAvatarSetup.CreateFromThisModel;
                importer.humanDescription = description;
                importer.SaveAndReimport();
            }
            finally { UnityEngine.Object.DestroyImmediate(instance); }

            resultat.Avatar = AssetDatabase.LoadAllAssetsAtPath(copieFbx)
                .OfType<Avatar>()
                .FirstOrDefault(a => a.isHuman);
            bool valide = resultat.Avatar != null && resultat.Avatar.isValid;
            sb.AppendLine("- Avatar genere sur la copie : " +
                (resultat.Avatar == null ? "**aucun**"
                    : resultat.Avatar.name + ", isHuman=" +
                      resultat.Avatar.isHuman + ", isValid=" + valide));
            if (!valide) resultat.MappingComplet = false;
            sb.AppendLine("- Mapping requis complet : " +
                          resultat.MappingComplet +
                          (resultat.Manquants.Count > 0
                              ? " ; manquants : " +
                                string.Join(", ", resultat.Manquants) : ""));
            sb.AppendLine();
            return resultat;
        }

        static float AngleBras(Dictionary<string, Transform> os,
            string haut, string bas)
        {
            if (!os.TryGetValue(haut, out var a) ||
                !os.TryGetValue(bas, out var b)) return 90f;
            var d = b.position - a.position;
            if (d.sqrMagnitude < 0.0001f) return 90f;
            return Mathf.Asin(Mathf.Clamp01(Mathf.Abs(d.normalized.y)))
                   * Mathf.Rad2Deg;
        }

        // ---------- Copie prefab + branchement test ----------
        static void BrancherCopie(StringBuilder sb, ResultatPerso perso,
            AnimatorController controllerComparaison)
        {
            string source = "Assets/Resources/AubeliaSculpte/" +
                            perso.Nom + ".prefab";
            string copie = DossierPrefabs + "/" + perso.Nom +
                           "_HumanoidTest.prefab";
            perso.CheminPrefabCopie = copie;
            SupprimerSiGenere(copie);
            if (!AssetDatabase.CopyAsset(source, copie))
            {
                sb.AppendLine("- **BLOCAGE** copie prefab refusee : `" + source + "`");
                perso.MappingComplet = false;
                return;
            }
            var contenu = PrefabUtility.LoadPrefabContents(copie);
            try
            {
                var animator = contenu.GetComponentInChildren<Animator>(true);
                if (animator == null)
                {
                    sb.AppendLine("- **BLOCAGE** aucun Animator dans la copie " + perso.Nom);
                    perso.MappingComplet = false;
                    return;
                }
                animator.avatar = perso.Avatar;
                animator.runtimeAnimatorController = controllerComparaison;
                animator.applyRootMotion = false;
                // Arme en main : l'epee du builder vit sous hand_r.
                var epee = contenu.GetComponentsInChildren<Transform>(true)
                    .FirstOrDefault(t => t.name == "Epee");
                perso.ArmeEnMain = epee != null && epee.parent != null &&
                                   epee.parent.name == "hand_r";
                sb.AppendLine("- Copie `" + copie + "` : avatar Humanoid " +
                    "branche, controller de comparaison, root motion coupe, " +
                    "Epee sous hand_r = " + perso.ArmeEnMain + ".");
                // Os requis resolus par l'avatar sur cette hierarchie ?
                if (perso.Avatar != null && perso.Avatar.isValid)
                {
                    var absents = new List<string>();
                    for (int i = 0; i < HumanTrait.RequiredBoneCount; i++)
                        if (animator.GetBoneTransform((HumanBodyBones)i) == null)
                            absents.Add(HumanTrait.BoneName[i]);
                    sb.AppendLine("- GetBoneTransform requis absents : " +
                        (absents.Count == 0 ? "aucun"
                            : string.Join(", ", absents)));
                    if (absents.Count > 0) perso.MappingComplet = false;
                }
                PrefabUtility.SaveAsPrefabAsset(contenu, copie);
            }
            finally { PrefabUtility.UnloadPrefabContents(contenu); }
        }

        // ---------- Controller de comparaison ----------
        static AnimatorController CreerControllerComparaison(
            StringBuilder sb, Dictionary<string, AnimationClip> clips)
        {
            SupprimerSiGenere(CheminControllerComparaison);
            var controller = AnimatorController
                .CreateAnimatorControllerAtPath(CheminControllerComparaison);
            var machine = controller.layers[0].stateMachine;
            AnimatorState premier = null;
            foreach (var paire in clips)
            {
                string etat = paire.Key; var clip = paire.Value;
                if (clip == null) continue;
                var s = machine.AddState(etat);
                s.motion = clip;
                s.speed = 1f; // vraie duree, jamais accelere en test
                if (premier == null) premier = s;
            }
            // Clips UAL generiques dans le meme controller : prouve en
            // Play si le mixte Generic+Humanoid tient sur la copie.
            var ctrlValide = AssetDatabase.LoadAssetAtPath<AnimatorController>(
                ControllerValide);
            if (ctrlValide != null)
                foreach (var etatValide in
                         ctrlValide.layers[0].stateMachine.states)
                {
                    string nom = etatValide.state.name;
                    if (nom != "Incantation" && nom != "Sort" &&
                        nom != "Attaque") continue;
                    if (etatValide.state.motion == null) continue;
                    var s = machine.AddState("UAL_" + nom);
                    s.motion = etatValide.state.motion;
                }
            machine.defaultState = premier;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            sb.AppendLine("Controller de comparaison : `" +
                          CheminControllerComparaison + "` (" +
                          machine.states.Length + " etats, aucun lien au " +
                          "controller valide).");
            return controller;
        }

        // ---------- Scene turntable ----------
        static void CreerSceneComparaison(StringBuilder sb,
            ResultatPerso homme, ResultatPerso femme,
            AnimatorController controllerComparaison)
        {
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var plateau = new GameObject("PlateauComparaison");
            var sol = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            sol.name = "Socle";
            sol.transform.SetParent(plateau.transform, false);
            sol.transform.localScale = new Vector3(13f, 0.1f, 5f);
            sol.transform.position = new Vector3(0f, -0.1f, 0f);

            var animateurs = new List<Animator>();
            void Colonne(string etiquette, string cheminPrefab, float x,
                Avatar avatar, RuntimeAnimatorController ctrl)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(cheminPrefab);
                if (prefab == null)
                {
                    sb.AppendLine("- Colonne absente (" + etiquette + ") : `" +
                                  cheminPrefab + "`");
                    animateurs.Add(null);
                    return;
                }
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.name = etiquette;
                inst.transform.SetParent(plateau.transform, false);
                inst.transform.position = new Vector3(x, 0f, 0f);
                inst.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                var animator = inst.GetComponentInChildren<Animator>(true);
                if (animator == null) animator = inst.AddComponent<Animator>();
                if (avatar != null) animator.avatar = avatar;
                if (ctrl != null) animator.runtimeAnimatorController = ctrl;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animateurs.Add(animator);
                var texte = new GameObject("Etiquette " + etiquette);
                texte.transform.SetParent(plateau.transform, false);
                texte.transform.position = new Vector3(x, 2.25f, 0f);
                texte.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                var tm = texte.AddComponent<TextMesh>();
                tm.text = etiquette;
                tm.fontSize = 48;
                tm.characterSize = 0.045f;
                tm.anchor = TextAnchor.MiddleCenter;
                tm.color = new Color(0.98f, 0.93f, 0.82f);
            }

            var ctrlValide = AssetDatabase.LoadAssetAtPath<AnimatorController>(
                ControllerValide);
            Colonne("UAL actuel", "Assets/Resources/AubeliaSculpte/JoueurSculpte.prefab",
                -4.4f, null, ctrlValide);
            Colonne("Joueur copie Humanoid",
                homme?.CheminPrefabCopie ?? "", -2.2f,
                homme?.Avatar, controllerComparaison);
            Colonne("Mannequin Kevin",
                "Assets/Kevin Iglesias/Human Animations/Models/HumanM_Model.fbx",
                0f, AvatarDuModele(
                    "Assets/Kevin Iglesias/Human Animations/Models/HumanM_Model.fbx"),
                controllerComparaison);
            Colonne("Joueuse copie Humanoid",
                femme?.CheminPrefabCopie ?? "", 2.2f,
                femme?.Avatar, controllerComparaison);
            Colonne("Mannequin DoubleL", "Assets/DoubleL/Model/Armature (1).prefab",
                4.4f, AvatarDuModele("Assets/DoubleL/Model/T-Pose.fbx"),
                controllerComparaison);

            // Phases : un etat par colonne (UAL / copie H / Kevin /
            // copie F / DoubleL). Durees = vraie duree du clip vise.
            var phases = new (string Nom, string[] Etats, float Duree)[]
            {
                ("Incantation (Kevin vs UAL Spell_Simple_Idle_Loop)",
                 new[] { "Incantation", "Kevin_CastingIdle", "Kevin_CastingIdle", "KevinF_CastingIdle", "DoubleL_BowIdle" }, 5f),
                ("Lancer de sort main droite (arme en main a verifier)",
                 new[] { "Sort", "Kevin_MagicDirectR_Cast", "Kevin_MagicDirectR_Cast", "KevinF_MagicDirectR_Cast", "DoubleL_BowIdle" }, 4f),
                ("Combo coup 1 (DoubleL InPlace vs Sword_Attack)",
                 new[] { "Attaque", "DoubleL_Combo1", "Kevin_CombatIdle1H", "DoubleL_Combo1", "DoubleL_Combo1" }, 3.5f),
                ("Combo coup 2 (vs Sword_Regular_B)",
                 new[] { "Attaque2", "DoubleL_Combo2", "Kevin_CombatIdle1H", "DoubleL_Combo2", "DoubleL_Combo2" }, 3.5f),
                ("Combo coup 3 (vs Sword_Regular_C)",
                 new[] { "Attaque3", "DoubleL_Combo3", "Kevin_CombatIdle1H", "DoubleL_Combo3", "DoubleL_Combo3" }, 3.5f),
                ("Dialogue PNJ (DoubleL, candidat PNJ seulement)",
                 new[] { "Idle", "DoubleL_Dialogue1", "Kevin_CombatIdle1H", "DoubleL_Dialogue3", "DoubleL_Dialogue1" }, 6f),
                ("Arc (aucune arme arc branchee : geste seulement)",
                 new[] { "Idle", "DoubleL_BowAttackA", "Kevin_CombatIdle1H", "DoubleL_BowAttackB", "DoubleL_BowAttackA" }, 4f),
                ("Mixte : clip UAL generique sur copie Humanoid",
                 new[] { "Course", "UAL_Incantation", "Kevin_CastingIdle", "UAL_Sort", "DoubleL_BowIdle" }, 5f),
                // --- Extension 2026-12-17 : etats adoptes ---
                ("Blocage (DoubleL Block Hit InPlace vs Sword_Block)",
                 new[] { "Blocage", "DoubleL_BlockHit", "DoubleL_BlockIdle", "DoubleL_BlockHit", "DoubleL_BlockHit" }, 4f),
                ("Touche (Kevin CombatDamage vs Hit_Chest)",
                 new[] { "Touche", "Kevin_CombatDamage", "Kevin_CombatDamage", "KevinF_CombatDamage", "DoubleL_HitB4" }, 4f),
                ("ToucheFort (DoubleL Hit_B_5 InPlace vs Hit_Knockback)",
                 new[] { "ToucheFort", "DoubleL_HitB5", "Kevin_CastingDamage", "DoubleL_HitB5", "DoubleL_HitB5" }, 4f),
                ("Mort (Kevin Death01 vs UAL Death01)",
                 new[] { "Mort", "Kevin_Death", "Kevin_Death", "KevinF_Death", "DoubleL_HitB5" }, 6f),
                // --- Idle/locomotion/saut adoptes 2026-12-17, a juger en zoom ---
                ("Idle adopte 2026-12-17 (Kevin Idle01/F vs Idle_Loop jambes ecartees)",
                 new[] { "Idle", "Kevin_CombatIdle1H", "Kevin_Idle01", "KevinF_Idle01", "DoubleL_StandIdle" }, 5f),
                ("Marche adoptee 2026-12-17 (DoubleL Walk InPlace vs Walk_Loop, pieds/glisse)",
                 new[] { "Marche", "DoubleL_WalkF", "Kevin_RunForward", "DoubleL_WalkF", "DoubleL_WalkF" }, 5f),
                ("Course/Sprint adoptes 2026-12-17 (DoubleL Run/Sprint InPlace vs Jog/Sprint)",
                 new[] { "Course", "DoubleL_RunF", "Kevin_RunForward", "DoubleL_SprintF", "DoubleL_RunF" }, 5f),
                ("Saut adopte 2026-12-17 (DoubleL Jump_B InPlace vs Jump_Loop bras en T)",
                 new[] { "Saut", "DoubleL_JumpB", "Kevin_CombatIdle1H", "DoubleL_JumpB", "DoubleL_JumpB" }, 4f),
                ("Dialogue PNJ varie (DoubleL 2/4/5, candidat PNJ seulement)",
                 new[] { "Idle", "DoubleL_Dialogue2", "Kevin_Idle01", "DoubleL_Dialogue4", "DoubleL_Dialogue5" }, 6f),
            };
            var runtime = plateau.AddComponent<ComparaisonAnimationsStoreRuntime>();
            runtime.animateurs = animateurs.ToArray();
            runtime.nomsPhases = phases.Select(p => p.Nom).ToArray();
            runtime.etatsParPhase = phases.SelectMany(p => p.Etats).ToArray();
            runtime.dureesPhases = phases.Select(p => p.Duree).ToArray();

            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.transform.position = new Vector3(0f, 1.7f, 7.2f);
            cam.transform.LookAt(new Vector3(0f, 0.95f, 0f));
            cam.fieldOfView = 40f;
            cam.gameObject.AddComponent<AudioListener>();
            var soleil = new GameObject("Soleil").AddComponent<Light>();
            soleil.type = LightType.Directional;
            soleil.intensity = 1.7f;
            soleil.color = new Color(1f, 0.93f, 0.82f);
            soleil.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            Directory.CreateDirectory(CatalogueStoreAubelia.ScenesTest);
            EditorSceneManager.SaveScene(scene, CheminScene);
            sb.AppendLine("Scene turntable : `" + CheminScene + "` (5 colonnes, " +
                          phases.Length + " phases, Espace/T en Play).");
        }

        static Avatar AvatarDuModele(string fbx) =>
            AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Avatar>()
                .FirstOrDefault(a => a.isHuman && a.isValid);

        // ---------- Adoption : copies completes du controller valide ----------
        // Copie complete (pas OverrideController) pour pouvoir
        // recalibrer la speed des etats remplaces : les speeds UAL
        // heritees donnaient Attaque2 DoubleL visible 3,47 s
        // (2,60 s a speed 0,75) pour une recharge de 0,9 s.
        // Regles de speed, documentees au rapport etat par etat :
        // - Attaque/2/3 : speed = longueur / 0,85 (meme formule que
        //   PersonnagesSculptesBuilder.CalerDureeAttaque, vise
        //   ~0,85 s visible, exitTime 0,85, recharge 0,9 s).
        // - Blocage/Touche/ToucheFort : vraie duree, accelere
        //   seulement si le clip depasse le plafond visible de
        //   l'etat (0,9 / 0,6 / 0,9 s), jamais ralenti.
        // - Incantation/Sort/Mort : speed 1, vraie duree de clip
        //   (regle Dave incantation ; mort figee en fin de clip).
        // Idle/Marche/Course/Sprint : adoption Store du
        // 2026-12-17 matin (Kevin_Idle01/F, DoubleL 1Hand Up
        // Walk/Run/Sprint) ANNULEE le meme jour 10 h 50, video
        // Dave modele croche (bras leves/croises en jeu alors
        // que les FBX sources mesures ont les bras baisses/
        // poitrine : retarget inter-rig qui releve les bras).
        // Retour UAL Humanoid meme rig pour ces 4 etats (bras
        // droits ; idle jambes ecartees et Jog exagere restent
        // les defauts connus, cadences/transitions corrigees).
        // Saut garde DoubleL Jump_B InPlace (saut complet,
        // reception incluse). Absent/non Humanoid = clip UAL
        // Humanoid conserve etat par etat, jamais de mixte.
        // Etats restants (Esquive/Nage/NageIdle/
        // Atterrissage/Poing/Lancer/Consommer/Recolte/Bucheron/
        // Coffre) : UAL CC0, aucun equivalent Store prouve.
        static void CreerControllersStore(StringBuilder sb,
            ResultatPerso homme, ResultatPerso femme,
            Dictionary<string, AnimationClip> clips,
            Dictionary<string, AnimationClip> clipsUalHumanoid)
        {
            // Etat -> (clip Homme, clip Femme, plafond visible s ;
            // 0 = speed 1 vraie duree ; -1 = formule attaque /0,85)
            var remplacements = new[]
            {
                // 2026-12-17 10 h 50, video Dave apres adoption
                // locomotion Store : "le modele est encore tout
                // croche" - bras leves au visage/tete en course,
                // avant-bras croises au cou en idle. Mesures FBX
                // sources (parseur local, clips rapatries du PC) :
                // Kevin_Idle01 mains au bassin (+7 cm, bras
                // baisses), DoubleL Run main d'arme a hauteur
                // poitrine (+30 cm, famille "One Hand Up" par
                // construction), main libre qui pompe bas. En jeu
                // les deux mains montent au visage : le retarget
                // inter-rig (avatar Quaternius genere ici) releve
                // les bras, les clips eux-memes ne sont pas
                // croches. Decision : Idle/Marche/Course/Sprint
                // reviennent aux clips UAL convertis Humanoid
                // (meme rig Quaternius, zero retarget, bras
                // prouves droits video 10 h 19) via la boucle
                // EtatsUalHumanoid ci-dessous ; transitions et
                // cadences corrigees le matin sont conservees.
                // Saut garde DoubleL_JumpB (pose source mesuree :
                // main d'arme levee devant, reception incluse,
                // air reel ~0,62 s ; Jump_Loop UAL bras
                // horizontaux/jambes split etait le defaut
                // 10 h 19). Plafond 1,0 s visible, sortie par
                // EnLAir faux. Kevin_Idle01/DoubleL Walk/Run/
                // Sprint restent charges en comparaison
                // (turntable) seulement, plus adoptes.
                ("Saut", "DoubleL_JumpB", "DoubleL_JumpB", 1.0f),
                ("Incantation", "Kevin_CastingIdle", "KevinF_CastingIdle", 0f),
                ("Sort", "Kevin_MagicDirectR_Cast", "KevinF_MagicDirectR_Cast", -1f),
                ("Blocage", "DoubleL_BlockHit", "DoubleL_BlockHit", 0.9f),
                ("Touche", "Kevin_CombatDamage", "KevinF_CombatDamage", 0.6f),
                ("ToucheFort", "DoubleL_HitB5", "DoubleL_HitB5", 0.9f),
                ("Mort", "Kevin_Death", "KevinF_Death", 0f),
            };
            void Copie(ResultatPerso perso, bool femmePerso)
            {
                string cheminCtrl = "Assets/Resources/AubeliaSculpte/" +
                    "PersonnageSculpteStore" + perso.Suffixe + ".controller";
                string cheminAncienOverride =
                    "Assets/Resources/AubeliaSculpte/" +
                    "PersonnageSculpteStore" + perso.Suffixe +
                    ".overrideController";
                // Jamais les deux sous le meme nom Resources : le
                // runtime charge par nom, l'ancien override (5 etats,
                // speeds heritees) doit disparaitre avant la copie.
                SupprimerSiGenere(cheminAncienOverride);
                SupprimerSiGenere(cheminCtrl);
                if (!AssetDatabase.CopyAsset(ControllerValide, cheminCtrl))
                {
                    sb.AppendLine("- **BLOCAGE** copie controller refusee : `"
                                  + cheminCtrl + "` (UAL reste la base)");
                    return;
                }
                AssetDatabase.Refresh();
                var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(
                    cheminCtrl);
                if (ctrl == null)
                {
                    sb.AppendLine("- **BLOCAGE** copie controller illisible : `"
                                  + cheminCtrl + "` (UAL reste la base)");
                    return;
                }
                ctrl.name = "PersonnageSculpteStore" + perso.Suffixe;
                var etats = new Dictionary<string, AnimatorState>();
                foreach (var s in ctrl.layers[0].stateMachine.states)
                    etats[s.state.name] = s.state;
                sb.AppendLine("### " + perso.Suffixe + " - `" + cheminCtrl
                    + "` (" + etats.Count + " etats, "
                    + ctrl.parameters.Length + " parametres)");
                var etatsRemplaces = new HashSet<string>();
                foreach (var (etat, clipH, clipF, plafond)
                         in remplacements)
                {
                    string cle = femmePerso ? clipF : clipH;
                    if (!etats.TryGetValue(etat, out var etatCtrl))
                    {
                        sb.AppendLine("- " + etat + " : **etat absent de la "
                            + "copie**, rien remplace (controller valide "
                            + "a verifier).");
                        continue;
                    }
                    clips.TryGetValue(cle, out var nouveau);
                    string ancienNom = etatCtrl.motion != null
                        ? etatCtrl.motion.name : "(aucun)";
                    float speedAvant = etatCtrl.speed;
                    if (nouveau == null || !nouveau.isHumanMotion)
                    {
                        sb.AppendLine("- " + etat + " : clip Store `" + cle
                            + "` absent/non Humanoid, clip UAL conserve ("
                            + ancienNom + ", speed "
                            + speedAvant.ToString("0.00") + ").");
                        continue;
                    }
                    float speed = plafond < 0f
                        ? nouveau.length / 0.85f
                        : plafond > 0f
                            ? Mathf.Max(1f, nouveau.length / plafond)
                            : 1f;
                    etatsRemplaces.Add(etat);
                    etatCtrl.motion = nouveau;
                    etatCtrl.speed = speed;
                    etatCtrl.writeDefaultValues = false;
                    sb.AppendLine("- " + etat + " : " + ancienNom + " -> "
                        + nouveau.name + " (" + nouveau.length.ToString("0.00")
                        + " s, boucle " + (nouveau.isLooping ? "oui" : "non")
                        + "), speed " + speedAvant.ToString("0.00") + " -> "
                        + speed.ToString("0.00") + ", visible "
                        + (nouveau.length / speed).ToString("0.00") + " s"
                        + (plafond < 0f
                            ? " (formule attaque /0,85, recharge 0,9 s)"
                            : plafond > 0f
                                ? " (plafond " + plafond.ToString("0.0")
                                  + " s, jamais ralenti)"
                                : " (vraie duree)") + ".");
                }
                // 100 % Humanoid : les etats non Store recoivent le
                // meme clip UAL converti, speed/transition inchangees.
                // Depuis 2026-12-17 10 h 50, Idle/Marche/Course/
                // Sprint sont ici (retour UAL, bras droits) ; seul
                // Saut remplace ci-dessus est saute (sinon l'UAL
                // ecraserait l'adoption) ; clip Store absent =
                // UAL Humanoid comme repli, jamais le Generic.
                foreach (var (etat, nomClip) in EtatsUalHumanoid)
                {
                    if (etatsRemplaces.Contains(etat))
                    {
                        sb.AppendLine("- " + etat + " : clip Store "
                            + "conserve (saut DoubleL, 2026-12-17), UAL "
                            + nomClip + " en repli seulement.");
                        continue;
                    }
                    if (!etats.TryGetValue(etat, out var etatUal) ||
                        !clipsUalHumanoid.TryGetValue(nomClip,
                            out var clipUal) || clipUal == null ||
                        !clipUal.isHumanMotion)
                    {
                        sb.AppendLine("- " + etat + " : **UAL Humanoid " +
                            "absent**, controller mixte refuse au " +
                            "runtime.");
                        continue;
                    }
                    etatUal.motion = clipUal;
                    etatUal.writeDefaultValues = false;
                    sb.AppendLine("- " + etat + " : UAL " + nomClip +
                        " Humanoid (" + clipUal.length.ToString("0.00") +
                        " s), speed conservee " +
                        etatUal.speed.ToString("0.00") + ".");
                }
                EditorUtility.SetDirty(ctrl);
                string cheminAvatar = "Assets/Resources/AubeliaSculpte/" +
                    "AvatarJoueurHumanoid" + perso.Suffixe + ".asset";
                SupprimerSiGenere(cheminAvatar);
                AssetDatabase.CreateAsset(
                    UnityEngine.Object.Instantiate(perso.Avatar), cheminAvatar);
                sb.AppendLine("- `" + cheminCtrl + "` + `" + cheminAvatar + "`");
            }
            Copie(homme, false);
            Copie(femme, true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        static void VerifierOriginaux(StringBuilder sb)
        {
            sb.AppendLine();
            sb.AppendLine("## Originaux intacts (verification)");
            foreach (var nom in new[] { "JoueurSculpte", "JoueuseSculptee" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/Resources/AubeliaSculpte/" + nom + ".prefab");
                var animator = prefab != null
                    ? prefab.GetComponentInChildren<Animator>(true) : null;
                sb.AppendLine("- " + nom + " : avatar=" +
                    (animator != null && animator.avatar != null
                        ? animator.avatar.name : "(vide, comme avant)") +
                    ", controller=" +
                    (animator != null && animator.runtimeAnimatorController != null
                        ? animator.runtimeAnimatorController.name : "(absent)") +
                    ", rootMotion=" +
                    (animator != null && animator.applyRootMotion));
            }
            sb.AppendLine("- Validation a relancer apres Play : Aubelia > " +
                          "Personnages sculptes > Valider animations v2 (24 etats).");
        }

        // Ne supprime que nos assets generes, jamais un original.
        static void SupprimerSiGenere(string chemin)
        {
            if (string.IsNullOrEmpty(chemin)) return;
            bool genere = chemin.StartsWith(RacineTest + "/") ||
                chemin.StartsWith("Assets/Resources/AubeliaSculpte/" +
                                  "PersonnageSculpteStore") ||
                chemin.StartsWith("Assets/Resources/AubeliaSculpte/" +
                                  "AvatarJoueurHumanoid");
            if (!genere)
                throw new InvalidOperationException(
                    "Suppression refusee hors zone generee : " + chemin);
            if (File.Exists(chemin)) AssetDatabase.DeleteAsset(chemin);
        }
    }
}
