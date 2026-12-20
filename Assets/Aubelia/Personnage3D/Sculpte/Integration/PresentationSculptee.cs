// Aubelia - Integration personnages sculptes, volet B (2026-12-16).
// Bascule progressive et sure joueur + PNJ ville sculptes, repli sprite
// automatique. Dave a valide la direction sculptee (prototype Play
// 2026-12-16) : ce composant branche les prefabs sculptes sur les
// systemes existants (JoueurT1 / PnjT1, donc T1-T5) SANS toucher au
// gameplay, aux quetes ni a la sauvegarde (aucune lecture/ecriture de
// SauvegardeT1..T5 ici, seul le reglage PlayerPrefs de ReglagesAubelia).
//
// Principe : le DirectionalSpriteAnimator reste la source de verite
// (vitesse reelle du moteur physique, Moving, Attacking, nage, air,
// enfoncement, ombre de contact). Si le prefab sculpte est present ET
// valide (Animator + controller + parametres Vitesse/Attaque + clips
// Idle / Marche-ou-Jog / Attaque + au moins un SkinnedMeshRenderer),
// on instancie le modele sous "RacineSculptee", on masque le sprite
// (enfant "Sprite" seulement : l'ombre de contact, le nom/bulle/marqueur
// du PNJ et les ancres de combat restent en place, memes tris), et on
// pilote Vitesse/Attaque depuis l'etat sprite. Sinon : repli sprite
// integral, raison journalisee une fois (RaisonRepli, pour la QA).
//
// Prefabs attendus sous Resources/AubeliaSculpte/ (copies preparees par
// le menu editeur IntegrationSculptesBuilder, les originaux sculptes
// de Sculpte/Prefabs/ ne sont jamais modifies par ce lot) :
//   joueur       -> JoueurSculpte      (dossier sprite "joueur")
//   joueuse      -> JoueuseSculptee    (dossier sprite "joueur_fille")
//   aubergiste   -> AubergisteSculpte
//   autre PNJ id -> Pnj_<id>           (progressif : deposer le prefab
//                                       suffit, aucun code a changer)
// PNJ tous sculptes (2026-12-16) : cascade Pnj_<id> -> alias d'instance
// connue (meme personnage a un autre poste, ids pnj_* des Mines) ->
// PnjArchetype_<dossier sprite> (donneurs/habitants dynamiques T3/T4)
// -> sprite. La stele de Brume est un objet : jamais de corps.
// Tenue de classe joueur (volet runtime classes 2026-12-16) :
//   Classe_<sexe>_<classe>             (sexe = joueur / joueuse,
//   classe = evolution si choisie, sinon classe de base, sinon
//   sans_classe ; 13 classes x 2 sexes = 26 prefabs progressifs)
// Repli en cascade, jamais de corps invisible : tenue de classe
// absente/invalide -> base sculptee JoueurSculpte/JoueuseSculptee
// -> sprite directionnel. La classe/evolution est POSEE ici par
// JoueurT1 (DefinirClasseSculptee, miroir de EtatJoueurT1 via les
// ponts d'integration) : ce composant ne lit ni la sauvegarde ni
// l'etat quetes, aucune dependance circulaire.
// Arme optionnelle joueur : Resources/AubeliaSculpte/ArmeJoueur,
// attachee a l'os hand_r si present ; absente = attaque a mains nues
// (defaut deja nomme du prototype), jamais un blocage.
using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.StorePacks;

namespace Aubelia.Personnage3D.Sculpte
{
    public enum OrientationSculptee
    {
        // Joueur : la racine tourne deja (JoueurT1), l'enfant suit.
        SuivreRacine,
        // PNJ : la racine ne tourne pas, on oriente depuis le Facing
        // du sprite directionnel (le PNJ regarde le joueur proche).
        SuivreFacingSprite,
    }

    [DisallowMultipleComponent]
    public sealed class PresentationSculptee : MonoBehaviour
    {
        [Header("Personnage")]
        [Tooltip("joueur / joueuse / aubergiste / id PNJ du registre " +
                 "(prefab progressif Pnj_<id>).")]
        public string IdPersonnage = "joueur";
        [Tooltip("Hauteur monde cible du corps (m) : echelle uniforme " +
                 "calculee sur les bounds du prefab, proportions gardees.")]
        public float HauteurCible = 1.8f;
        public OrientationSculptee Orientation = OrientationSculptee.SuivreRacine;
        [Tooltip("PNJ : dossier sprite du registre (ex. habitante, " +
                 "maitre_chasseur). Repli sculpte PnjArchetype_<dossier> " +
                 "si aucun prefab nomme Pnj_<id> n'existe.")]
        public string DossierSprite = "";
        [Tooltip("PNJ : ancrage monde (ex. pnj_decor_..._pnj_forgeron), " +
                 "pour deduire l'archetype des habitants de decor T4.")]
        public string AncrageMonde = "";
        [Tooltip("Joueur seulement : classe de base posee par JoueurT1 " +
                 "(sans_classe/ecuyer/chasseur/runiste/pelerin). " +
                 "Tenue Classe_<sexe>_<classe>, repli base sculptee.")]
        public string ClasseSculptee = "sans_classe";
        [Tooltip("Joueur seulement : evolution posee par JoueurT1 " +
                 "(garde_brume, lame_cendres, ...), vide avant le " +
                 "choix niveau 10. Prime sur la classe de base.")]
        public string EvolutionSculptee = "";

        [Header("Bascule")]
        [Tooltip("Faux = repli sprite force pour ce personnage, meme si " +
                 "le prefab existe. Le reglage global (Parametres) prime aussi.")]
        public bool ActiverSculpte = true;
        [Tooltip("Les modeles Quaternius importes regardent -Z : 180 deg " +
                 "pour aligner sur le forward de la racine. A verifier " +
                 "en Play (tournee QA) si un futur prefab regarde +Z.")]
        public float DecalageYawDegres = 180f;
        [Tooltip("Ancien reglage conserve pour compatibilite des " +
                 "scenes/prefabs. Le parametre Vitesse recoit maintenant " +
                 "la vitesse reelle en m/s (seuils Marche/Course/Sprint " +
                 "du controller), plus une valeur normalisee.")]
        public float VitesseReference = 4.2f;

        [Header("Arme (joueur, optionnelle)")]
        [Tooltip("Chemin Resources du prefab d'arme, vide = auto " +
                 "(AubeliaSculpte/ArmeJoueur pour le joueur, rien pour les PNJ).")]
        public string ArmeResources = "";
        [Tooltip("Rebrancher AncreArme (depart des projectiles/effets " +
                 "d'arme) sur l'os de main quand le sculpte est actif, " +
                 "restauree au repli. L'impact reste centre torse cible.")]
        public bool AncrerArmeCombatSurMain = true;

        /// <summary>Vrai si le modele sculpte est affiche (sinon sprite).</summary>
        public bool SculpteActif { get; private set; }
        /// <summary>Pourquoi le repli sprite est en vigueur ("" si sculpte).</summary>
        public string RaisonRepli { get; private set; } = "pas encore evalue";
        /// <summary>Chemin Resources du prefab affiche ("" si sprite).</summary>
        public string CheminPrefabActuel { get; private set; } = "";
        /// <summary>Vrai si la tenue Classe_&lt;sexe&gt;_&lt;classe&gt;
        /// est affichee (faux = base sculptee ou sprite).</summary>
        public bool TenueClasseActive { get; private set; }
        /// <summary>Pourquoi la tenue de classe n'est pas affichee
        /// alors qu'un sculpte de base l'est ("" sinon, pour la QA).</summary>
        public string RaisonRepliTenueClasse { get; private set; } = "";
        public Animator AnimatorSculpte { get; private set; }
        /// <summary>Vrai si le controller/avatar Store Humanoid est
        /// branche sur cette instance (joueur/joueuse, flag ON et
        /// assets presents) ; faux = UAL, comportement historique.</summary>
        public bool AnimationsStoreActives => _animationsStoreActives;
        public Transform RacineSculptee { get; private set; }
        public Transform OsMainArme { get; private set; }

        DirectionalSpriteAnimator _anim;
        GameObject _sprite;
        SpriteRenderer _spriteRendu;
        GameObject _instance;
        Renderer[] _rendus;
        Color[] _couleursOrigine;
        MaterialPropertyBlock _mpb;
        Color _dernierTeint = Color.white;
        bool _autorise = true;          // faux si Racine3D manuelle (JoueurT1)
        bool _spriteGereParExterne;     // sprite pilote par JoueurT1, pas ici
        bool _attaquait;
        bool _etaitEnLAir;
        // Air reel mesure (2026-12-17) : duree + chute max, pour
        // ne poser EnLAir/Atterrissage que sur un vrai saut/chute,
        // pas sur chaque marche descendue.
        float _dureeAir;
        float _chuteMax;
        float _vitesseLissee;
        int _sortVu, _toucheVu, _esquiveVue;
        // Controller etendu (builder 2026-12-16) : chaque parametre
        // est optionnel, un ancien controller garde Idle/Marche/Attaque.
        bool _aParamNage, _aParamEnLAir, _aParamIncantation;
        bool _aParamSort, _aParamTouche, _aParamMort, _aParamEsquive;
        bool _aParamAtterrissage;
        // UAL2 CC0 (2026-12-16), memes regles optionnelles.
        bool _aParamAttaque2, _aParamAttaque3, _aParamBlocage;
        bool _aParamPoing, _aParamLancer, _aParamToucheFort;
        bool _aParamConsommer, _aParamRecolte, _aParamBucheron;
        bool _aParamCoffre;
        int _comboEtape;
        float _comboDernierTemps = -10f;
        int _etatDestinationVu;
        bool _mortVue;
        readonly HashSet<string> _paramsAnimator = new HashSet<string>();
        string _dossierSpriteVu;
        string _cheminInstance = "";
        float _vitesseManuelle = -1f;   // >= 0 : patrouille PNJ future
        Transform _ancreArme;
        Transform _ancreArmeParentOrigine;
        Vector3 _ancreArmePosOrigine;
        bool _ancreArmeDeplacee;
        // Animations Store Humanoid (2026-12-17, defaut ON) : joueur/
        // joueuse seulement, tenues de classe comprises (meme chemin
        // d'instance, memes noms d'os Quaternius Peasant/Ranger).
        // Origine capturee a l'instanciation pour retour UAL exact ;
        // PNJ et sprites jamais touches.
        RuntimeAnimatorController _controllerOrigine;
        Avatar _avatarOrigine;
        bool _animationsStoreActives;
        // Corrections de pose runtime (video Dave 2026-12-17 11 h 19,
        // riviere) : les clips UAL Humanoid gardes pour la locomotion
        // ont l'idle jambes tres ecartees/pieds en canard et le Jog/
        // Sprint penche en avant ~35-45 degres, tete basse. Plutot
        // que re-regenerer un controller (menu 26) ou re-adopter des
        // clips Store dont le retarget releve les bras (video 10 h 50),
        // on corrige la pose APRES l'Animator, en LateUpdate, par
        // rotations monde autour des axes du personnage (aucun axe
        // local d'os a deviner) : poitrine redressee en course,
        // cuisses/pieds resserres en idle. Facteurs lisses : aucun
        // claquement aux transitions. Os trouves par nom (rig
        // Quaternius), donc valable UAL Generic comme Store Humanoid.
        Transform _osPoitrine, _osCuisseL, _osCuisseR;
        Transform _osBrasL, _osBrasR;
        Transform _osPiedL, _osPiedR;
        // Correction bassin/jambes (Play QA 2026-12-17 15 h 17) :
        // Sword_Regular_B/C sont des segments de combo qui
        // demarrent deja accroupis (bassin source FBX 0,48-0,57 m,
        // tete 0,85-0,92 m, mesures parseur local), pas des coups
        // autonomes : entres depuis le Jog, Dave voit le personnage
        // plie en deux, jambes croisees/enterrees (bassin jeu
        // 0,55-0,70, pied a -0,26). Aucun clip epee UAL autonome
        // n'est droit (inventaire UAL1/UAL2 mesure : seuls les
        // coups de poing et TreeChopping sont droits, gestes non
        // epee), donc on garde le geste d'epee et on corrige la
        // pose apres l'Animator : bassin releve vers 0,82 m, torse
        // redresse sur son inclinaison mesuree, pieds replantes
        // par IK deux os (rotations seulement, aucune deformation,
        // aucun clip invente). Meme IK en locomotion pour reduire
        // la foulee split du Jog/Sprint (separation pieds source
        // 1,23/1,12 m) : cible de pied sagittale reduite et
        // cadence augmentee d'autant, vitesse de pied au sol
        // conservee (pas de glissement ajoute).
        Transform _osPelvis, _osSpine01, _osMolletL, _osMolletR;
        Transform _osSpine03, _osTete;
        float _corrIdle;        // 0..1, resserrement idle lisse
        float _corrPencheDeg;   // degres de contre-penché lisses
        float _corrAttaque;     // 0..1, poids correction Attaque2/3
        float _facteurFoulee = 1f; // 1 = foulee clip, <1 = reduite
        static readonly int HashEtatIdle = Animator.StringToHash("Idle");
        static readonly int HashEtatSaut = Animator.StringToHash("Saut");
        static readonly int HashEtatCourse =
            Animator.StringToHash("Course");
        static readonly int HashEtatSprint =
            Animator.StringToHash("Sprint");
        static readonly int HashEtatAttaque2 =
            Animator.StringToHash("Attaque2");
        static readonly int HashEtatAttaque3 =
            Animator.StringToHash("Attaque3");
        // Teinte acier de l'epee : la texture KayKit claire + soleil
        // donnait une lame blanche brulee, illisible (video 11 h 19).
        // QA 15 h 17 : lame encore tres bleue, teinte neutralisee
        // (gris chaud qui casse le bleu de la texture sans le
        // reblanchir).
        static readonly Color TeinteEpee =
            new Color(0.72f, 0.70f, 0.68f, 1f);

        // Cache de session, nulls inclus : un PNJ sans prefab (progressif)
        // ne relance pas un Resources.Load a chaque spawn.
        static readonly Dictionary<string, GameObject> _cachePrefabs =
            new Dictionary<string, GameObject>();
        static readonly HashSet<string> _replisJournalises =
            new HashSet<string>();
        static readonly HashSet<string> _erreursJoueurJournalisees =
            new HashSet<string>();

        // P0-1 (2026-12-16) : parametres du controller v2 exiges sur
        // le JOUEUR. Avant, chaque parametre etait optionnel : avec
        // l'ancien controller (Idle/Marche/Attaque), sort, incantation,
        // touche, esquive, nage, mort etaient silencieusement ignores
        // et Dave voyait « rien n'a change » sans aucun log d'erreur.
        // Maintenant : erreur visible (une fois) + repli sprite
        // integral, jamais un corps sculpte a moitie anime en silence.
        // Les PNJ restent tolerants (bascule progressive).
        static readonly (string nom, AnimatorControllerParameterType type)[]
            ParametresV2Joueur =
        {
            ("Vitesse", AnimatorControllerParameterType.Float),
            ("Attaque", AnimatorControllerParameterType.Trigger),
            ("Sort", AnimatorControllerParameterType.Trigger),
            ("Touche", AnimatorControllerParameterType.Trigger),
            ("Esquive", AnimatorControllerParameterType.Trigger),
            ("Atterrissage", AnimatorControllerParameterType.Trigger),
            ("Incantation", AnimatorControllerParameterType.Bool),
            ("Mort", AnimatorControllerParameterType.Bool),
            ("Nage", AnimatorControllerParameterType.Bool),
            ("EnLAir", AnimatorControllerParameterType.Bool),
        };
        // UAL2 (combo/metiers) : absent = avertissement visible,
        // le sculpte reste actif (le coeur v2 suffit a jouer).
        static readonly string[] ParametresUal2 =
        {
            "Attaque2", "Attaque3", "Blocage", "Poing", "Lancer",
            "ToucheFort", "Consommer", "Recolte", "Bucheron", "Coffre",
        };
        // P0-3 : triggers one-shot a purger (coups fantomes). Les
        // noms d'etats du controller = noms de parametres.
        static readonly string[] TriggersOneShot =
        {
            "Attaque", "Attaque2", "Attaque3", "Sort", "Touche",
            "ToucheFort", "Esquive", "Atterrissage", "Blocage",
            "Poing", "Lancer", "Consommer", "Recolte", "Bucheron",
            "Coffre",
        };
        static Dictionary<int, string> _hashEtatVersTrigger;
        static HashSet<int> _hashEtatsLocomotion;
        static void InitialiserHashEtats()
        {
            if (_hashEtatVersTrigger != null) return;
            _hashEtatVersTrigger = new Dictionary<int, string>();
            foreach (var nom in TriggersOneShot)
                _hashEtatVersTrigger[Animator.StringToHash(nom)] = nom;
            _hashEtatsLocomotion = new HashSet<int>();
            foreach (var nom in new[]
                     { "Idle", "Marche", "Course", "Sprint",
                       "NageIdle", "Nage", "Incantation", "Saut" })
                _hashEtatsLocomotion.Add(Animator.StringToHash(nom));
        }

        static readonly string[] OsMainCandidats =
            { "hand_r", "Hand_R", "RightHand", "mixamorig:RightHand" };

        /// <summary>Chemin Resources du prefab pour un id (mapping progressif).</summary>
        public static string CheminPrefab(string id)
        {
            switch (id)
            {
                case "joueur": return "AubeliaSculpte/JoueurSculpte";
                case "joueuse":
                case "joueur_fille": return "AubeliaSculpte/JoueuseSculptee";
                case "aubergiste": return "AubeliaSculpte/AubergisteSculpte";
                default:
                    return string.IsNullOrEmpty(id)
                        ? null : "AubeliaSculpte/Pnj_" + id;
            }
        }

        // Meme personnage a un autre poste / ids d'instance des
        // directeurs de quetes : prefab nomme a reutiliser.
        static readonly Dictionary<string, string> AliasPnj =
            new Dictionary<string, string>
        {
            ["cartographe_falaises"] = "Pnj_cartographe",
            ["cartographe_sommet"] = "Pnj_cartographe",
            ["herboriste_foret"] = "Pnj_herboriste",
            ["bram_camp"] = "Pnj_bram_forgeron",
            ["noe_pont"] = "Pnj_noe_apprenti",
            ["conservateur_coeur"] = "Pnj_conservateur",
            ["clerc"] = "Pnj_clerc_archives",
            ["pnj_bram_forgeron"] = "Pnj_bram_forgeron",
            ["pnj_conservateur"] = "Pnj_conservateur",
            ["pnj_cartographe"] = "Pnj_cartographe",
            ["pnj_bibliothecaire"] = "Pnj_bibliothecaire",
            ["pnj_charpentier"] = "Pnj_charpentier",
            ["pnj_collecteur"] = "Pnj_collecteur",
            ["pnj_contremaitre_mines"] = "Pnj_contremaitre_mines",
            ["pnj_eclaireuse_mines"] = "Pnj_eclaireuse_mines",
            ["pnj_marchand_mines"] = "Pnj_marchand_mines",
            ["pnj_forgeron_mines"] = "Pnj_forgeron_mines",
            ["pnj_mineur_blesse"] = "Pnj_mineur_blesse",
            ["pnj_jardiniere_aurore"] = "Pnj_jardiniere_aurore",
            ["pnj_garde_porte_sud"] = "Pnj_maitre_ecuyer",
            ["pnj_fermiere"] = "PnjArchetype_habitante",
            // Z1 : Mira est une aubergiste, pas le corps masculin
            // de l'aubergiste ancre ; Tomas garde l'archétype
            // forgeron avant le personnage nommé Bram.
            ["pnj_mira_givreval"] = "PnjArchetype_habitante",
            ["pnj_tomas_givre"] = "PnjArchetype_forgeron",
        };

        /// <summary>Candidats prefab PNJ en cascade (chemins Resources) :
        /// prefab nomme, alias d'instance, archetype du dossier sprite,
        /// archetype deduit de l'ancrage de decor T4
        /// (pnj_decor_&lt;carte&gt;_pnj_&lt;archetype&gt;). Vide pour la
        /// stele de Brume (objet, pas un personnage). Publique :
        /// validateur editeur et QA appliquent la meme cascade.</summary>
        public static List<string> CheminsCandidatsPnj(
            string id, string dossierSprite, string ancrageMonde)
        {
            var chemins = new List<string>();
            if (string.IsNullOrEmpty(id) || id == "stele_brume")
                return chemins;
            void Ajouter(string nom)
            {
                string chemin = "AubeliaSculpte/" + nom;
                if (!chemins.Contains(chemin)) chemins.Add(chemin);
            }
            // Ombre du joueur : le dossier sprite porte le sexe
            // (ombre_joueur / ombre_joueuse), il prime sur l'id.
            if (id == "ombre_joueur"
                && (dossierSprite == "ombre_joueur"
                    || dossierSprite == "ombre_joueuse"))
            {
                Ajouter("PnjArchetype_" + dossierSprite);
                return chemins;
            }
            if (id == "aubergiste") { Ajouter("AubergisteSculpte"); return chemins; }
            // Mira : jamais le corps masculin de l'aubergiste en
            // repli. Archétype féminin existant, sinon sprite.
            if (id == "pnj_mira_givreval")
            {
                Ajouter("Pnj_" + id);
                Ajouter("PnjArchetype_habitante");
                return chemins;
            }
            Ajouter("Pnj_" + id);
            if (AliasPnj.TryGetValue(id, out var alias)) Ajouter(alias);
            if (!string.IsNullOrEmpty(dossierSprite))
            {
                // Dossiers dont le personnage nomme fait foi.
                if (dossierSprite == "aubergiste") Ajouter("AubergisteSculpte");
                else if (dossierSprite == "forgeron") Ajouter("Pnj_bram_forgeron");
                else if (dossierSprite == "noe") Ajouter("Pnj_noe_apprenti");
                else if (dossierSprite == "maitre_brume")
                    Ajouter("Pnj_maitre_evolution_ecuyer");
                Ajouter("PnjArchetype_" + dossierSprite);
            }
            if (!string.IsNullOrEmpty(ancrageMonde))
            {
                int i = ancrageMonde.LastIndexOf("_pnj_",
                                                 StringComparison.Ordinal);
                if (i >= 0 && i + 5 < ancrageMonde.Length)
                    Ajouter("PnjArchetype_"
                            + ancrageMonde.Substring(i + 5));
            }
            return chemins;
        }

        /// <summary>Les 13 tenues joueur : sans classe + 4 classes de
        /// base (q05) + 8 evolutions (q10, RegistreT1.Evolutions).
        /// Source unique runtime + validateur editeur (26 prefabs).</summary>
        public static readonly string[] ClassesSculptees =
        {
            "sans_classe",
            "ecuyer", "chasseur", "runiste", "pelerin",
            "garde_brume", "lame_cendres",
            "pisteur_sylvestre", "fauconnier_falaises",
            "geomancien_profondeurs", "tisseur_echos",
            "veilleur_aube", "passeur_ombres",
        };

        public static bool EstClasseSculptee(string classeId) =>
            !string.IsNullOrEmpty(classeId)
            && Array.IndexOf(ClassesSculptees, classeId) >= 0;

        /// <summary>Chemin Resources de la tenue de classe
        /// (sexe = "joueur" / "joueuse").</summary>
        public static string CheminPrefabClasse(string sexe, string classeId)
            => "AubeliaSculpte/Classe_" + sexe + "_" + classeId;

        /// <summary>Tenue visee : evolution si connue, sinon classe de
        /// base si connue, sinon sans_classe (id inconnu/vide d'une
        /// sauvegarde future = tenue de depart, jamais un trou).</summary>
        public string ClasseEffectiveSculptee =>
            EstClasseSculptee(EvolutionSculptee) ? EvolutionSculptee
            : EstClasseSculptee(ClasseSculptee) ? ClasseSculptee
            : "sans_classe";

        /// <summary>Pose classe/evolution du joueur (miroir
        /// EtatJoueurT1.ClasseId/EvolutionId, pousse par JoueurT1
        /// depuis les ponts d'integration) et rebascule la tenue
        /// immediatement si elle change. Presentation seulement :
        /// aucun effet gameplay/sauvegarde.</summary>
        public void DefinirClasseSculptee(string classeId, string evolutionId)
        {
            string classe = string.IsNullOrEmpty(classeId)
                ? "sans_classe" : classeId;
            string evolution = evolutionId ?? "";
            if (classe == ClasseSculptee && evolution == EvolutionSculptee)
                return;
            ClasseSculptee = classe;
            EvolutionSculptee = evolution;
            if (isActiveAndEnabled
                && (IdPersonnage == "joueur" || IdPersonnage == "joueuse"))
                Evaluer();
        }

        /// <summary>Pose par JoueurT1/PnjT1 juste apres AddComponent
        /// (Awake a deja tourne : l'activation se fait en Start).</summary>
        public void Configurer(string id, float hauteur,
                               OrientationSculptee orientation,
                               string dossierSprite = "",
                               string ancrageMonde = "")
        {
            IdPersonnage = id;
            if (hauteur > 0.3f) HauteurCible = hauteur;
            Orientation = orientation;
            DossierSprite = dossierSprite ?? "";
            AncrageMonde = ancrageMonde ?? "";
        }

        void Awake()
        {
            _anim = GetComponent<DirectionalSpriteAnimator>();
            var sprite = transform.Find("Sprite");
            if (sprite != null)
            {
                _sprite = sprite.gameObject;
                _spriteRendu = sprite.GetComponent<SpriteRenderer>();
            }
            _ancreArme = transform.Find("AncreArme");
            if (_ancreArme == null)
                foreach (var t in GetComponentsInChildren<Transform>(true))
                    if (t.name == "AncreArme") { _ancreArme = t; break; }
            if (_ancreArme != null)
            {
                _ancreArmeParentOrigine = _ancreArme.parent;
                _ancreArmePosOrigine = _ancreArme.localPosition;
            }
        }

        void Start() => Evaluer();

        void OnEnable()
        {
            ReglagesAubelia.PersonnagesSculptesChange += SurReglageChange;
            AnimationsStoreFlagAubelia.Change += SurAnimationsStoreChange;
        }
        void OnDisable()
        {
            ReglagesAubelia.PersonnagesSculptesChange -= SurReglageChange;
            AnimationsStoreFlagAubelia.Change -= SurAnimationsStoreChange;
        }

        void SurReglageChange(bool actif) => Evaluer();

        // Bascule Parametres Store/UAL : application immediate sur
        // l'instance joueur/joueuse deja affichee, sans reinstancier
        // le corps (tenue, echelle, arme, ancre inchanges).
        void SurAnimationsStoreChange(bool actif) =>
            SynchroniserAnimationsStore();

        /// <summary>JoueurT1 : une Racine3D assignee a la main prime sur
        /// le sculpte automatique (jamais deux corps affiches).</summary>
        public void DefinirAutorise(bool autorise, bool spriteGereParExterne)
        {
            _autorise = autorise;
            _spriteGereParExterne = spriteGereParExterne;
            if (isActiveAndEnabled) Evaluer();
        }

        /// <summary>Vitesse imposee (patrouille PNJ) ; -1 = suivre le sprite.</summary>
        public void DefinirVitesseManuelle(float metresParSeconde) =>
            _vitesseManuelle = metresParSeconde;

        /// <summary>Declenche le clip d'attaque (evenement externe) ;
        /// en jeu, le front montant de Anim.Attacking suffit deja
        /// (attaque de base + sorts via PresentateurVfx).</summary>
        public void JouerAttaque()
        {
            if (!SculpteActif || AnimatorSculpte == null) return;
            if (_anim != null && _anim.Mort) return;
            // Combo UAL2 : attaques enchainees (< 1,4 s) =
            // Sword_Attack -> Regular_B -> Regular_C -> boucle.
            // Sans les parametres UAL2, coup unique inchange.
            float maintenant = Time.time;
            int etape = maintenant - _comboDernierTemps < 1.4f
                ? (_comboEtape + 1) % 3 : 0;
            string parametre =
                etape == 1 && _aParamAttaque2 ? "Attaque2"
                : etape == 2 && _aParamAttaque3 ? "Attaque3"
                : "Attaque";
            // P0-3 : un trigger pose pendant que son etat est deja
            // actif (ou en cours d'entree) reste en file dans Unity
            // (canTransitionToSelf=false) et rejoue a la sortie :
            // coup fantome sans input. Ne pas le poser du tout.
            if (EtatDestinationHash()
                == Animator.StringToHash(parametre)) return;
            _comboEtape = etape;
            _comboDernierTemps = maintenant;
            AnimatorSculpte.SetTrigger(parametre);
        }

        void Declencher(string parametre, bool present)
        {
            if (!present || !SculpteActif || AnimatorSculpte == null)
                return;
            // Mort : aucun geste one-shot en file pour la reapparition.
            if (_anim != null && _anim.Mort) return;
            // Meme garde anti-fantome que JouerAttaque : Touche
            // pendant Touche, Esquive pendant Esquive, etc. ne se
            // mettent plus en file.
            if (EtatDestinationHash()
                == Animator.StringToHash(parametre)) return;
            AnimatorSculpte.SetTrigger(parametre);
        }

        // Etat courant, ou etat d'arrivee si un fondu est en cours :
        // c'est lui qui « consommera » les triggers en file.
        int EtatDestinationHash()
        {
            if (AnimatorSculpte == null) return 0;
            return AnimatorSculpte.IsInTransition(0)
                ? AnimatorSculpte.GetNextAnimatorStateInfo(0).shortNameHash
                : AnimatorSculpte.GetCurrentAnimatorStateInfo(0)
                    .shortNameHash;
        }

        /// <summary>Purge tous les triggers one-shot en file (mort,
        /// reapparition) : aucun geste sans input a la sortie d'etat.
        /// Appelee par JoueurT1 a la mort et ici au front montant
        /// Mort / a l'entree de chaque etat one-shot.</summary>
        public void PurgerTriggersOneShot()
        {
            _comboEtape = 0;
            _comboDernierTemps = -10f;
            if (AnimatorSculpte == null) return;
            foreach (var nom in TriggersOneShot)
                if (_paramsAnimator.Contains(
                        nom + ":" + AnimatorControllerParameterType.Trigger))
                    AnimatorSculpte.ResetTrigger(nom);
        }

        public void JouerBlocage() => Declencher("Blocage", _aParamBlocage);
        public void JouerPoing() => Declencher("Poing", _aParamPoing);
        public void JouerLancer() => Declencher("Lancer", _aParamLancer);
        public void JouerToucheFort() =>
            Declencher("ToucheFort", _aParamToucheFort);
        public void JouerConsommer() =>
            Declencher("Consommer", _aParamConsommer);
        public void JouerRecolte() => Declencher("Recolte", _aParamRecolte);
        public void JouerBucheron() =>
            Declencher("Bucheron", _aParamBucheron);
        public void JouerCoffre() => Declencher("Coffre", _aParamCoffre);
        public void JouerSort() => Declencher("Sort", _aParamSort);
        public void JouerTouche() => Declencher("Touche", _aParamTouche);
        public void JouerEsquive() => Declencher("Esquive", _aParamEsquive);

        /// <summary>(Re)evalue la bascule : reglage global, autorisation,
        /// prefab/clips presents. Repli sprite propre dans tous les cas
        /// defavorables, sans exception ni corps invisible.</summary>
        public void Evaluer()
        {
            if (!ActiverSculpte)
            { Replier("desactive sur ce personnage (ActiverSculpte faux)"); return; }
            if (!_autorise)
            { Replier("Racine3D manuelle prioritaire (JoueurT1)"); return; }
            if (!ReglagesAubelia.PersonnagesSculptes)
            { Replier("desactive dans les Parametres"); return; }
            if (_anim == null)
            { Replier("DirectionalSpriteAnimator absent (pas de source d'etat)"); return; }

            string idEffectif = IdEffectif();
            bool estJoueur = idEffectif == "joueur"
                             || idEffectif == "joueuse";
            // Candidats en cascade : joueur = tenue de classe puis
            // base sculptee ; PNJ = son prefab progressif. Chaque
            // candidat absent/invalide tombe sur le suivant, le
            // dernier repli etant le sprite (Replier ci-dessous).
            var candidats = new List<(string chemin, bool tenueClasse)>();
            if (estJoueur)
            {
                candidats.Add((CheminPrefabClasse(idEffectif,
                                                  ClasseEffectiveSculptee),
                               true));
                candidats.Add((CheminPrefab(idEffectif), false));
            }
            else
            {
                // PNJ : nomme -> alias -> archetype dossier/ancrage.
                // Dossier sprite vivant prioritaire (ombre du joueur,
                // PNJ reassignes), sinon celui pose par PnjT1.
                string dossier = _anim != null
                    && !string.IsNullOrEmpty(_anim.folder)
                    ? _anim.folder : DossierSprite;
                foreach (var chemin in CheminsCandidatsPnj(
                             idEffectif, dossier, AncrageMonde))
                    candidats.Add((chemin, false));
                if (candidats.Count == 0)
                {
                    Replier("aucun corps sculpte pour cet id (objet)");
                    return;
                }
            }

            string raisons = "";
            foreach (var (chemin, tenueClasse) in candidats)
            {
                var prefab = ChargerPrefab(chemin);
                string defaut = null;
                if (prefab == null)
                    defaut = "prefab absent : Resources/" + chemin;
                else
                {
                    string d = ValiderPrefab(prefab, estJoueur);
                    if (d != null)
                        defaut = "prefab invalide (" + chemin + ") : " + d;
                    // P0-1 : echec v2 joueur = erreur visible, jamais
                    // un repli silencieux. Le repli sprite suit.
                    if (estJoueur && d != null
                        && d.Contains("controller v2"))
                        JournaliserErreurJoueur(
                            "controller v2 absent/incomplet sur le joueur ("
                            + chemin + ") : " + d
                            + " — repli sprite, lancer le menu Aubelia > "
                            + "Personnages sculptes > Reparer controller "
                            + "animations puis Valider animations v2.");
                }
                if (defaut != null)
                {
                    raisons = raisons.Length == 0
                        ? defaut : raisons + " ; " + defaut;
                    continue;
                }
                RaisonRepliTenueClasse = tenueClasse ? "" : raisons;
                if (raisons.Length > 0)
                    JournaliserRepli(idEffectif + " tenue "
                        + ClasseEffectiveSculptee
                        + " en repli base sculptee : " + raisons);
                if (_instance != null && _cheminInstance == chemin)
                {
                    CheminPrefabActuel = chemin;
                    TenueClasseActive = tenueClasse;
                    ActiverInstance(); // deja instancie : reafficher
                    return;
                }
                DetruireInstance();
                Instancier(prefab, chemin, tenueClasse);
                return;
            }
            Replier(raisons);
        }

        // Le joueur peut changer de modele (gars/fille) : le dossier
        // sprite fait foi, suivi en LateUpdate sans toucher JoueurT1.
        string IdEffectif()
        {
            if ((IdPersonnage == "joueur" || IdPersonnage == "joueuse")
                && _anim != null && !string.IsNullOrEmpty(_anim.folder))
                return _anim.folder == "joueur_fille" ? "joueuse" : "joueur";
            return IdPersonnage;
        }

        static GameObject ChargerPrefab(string chemin)
        {
            if (string.IsNullOrEmpty(chemin)) return null;
            if (_cachePrefabs.TryGetValue(chemin, out var enCache))
                return enCache;
            var prefab = Resources.Load<GameObject>(chemin);
            _cachePrefabs[chemin] = prefab;
            return prefab;
        }

        /// <summary>Controle prefab/clip avant bascule : tout manque =
        /// repli sprite, jamais un corps fige ou invisible en jeu.
        /// Publique : le validateur editeur applique exactement le
        /// meme controle que le runtime.</summary>
        /// <param name="exigerControllerV2">Joueur : exiger les
        /// parametres v2 (Sort/Incantation/Mort/...), sinon le prefab
        /// est invalide et le repli sprite prend le relais avec une
        /// erreur visible. PNJ : tolerant (bascule progressive).</param>
        public static string ValiderPrefab(GameObject prefab,
            bool exigerControllerV2 = false)
        {
            var animator = prefab.GetComponentInChildren<Animator>(true);
            if (animator == null) return "Animator absent";
            var controller = animator.runtimeAnimatorController;
            if (controller == null) return "Animator sans controller";
            bool paramVitesse = false, paramAttaque = false;
            // RuntimeAnimatorController n'expose pas parameters :
            // c'est l'Animator qui les expose (correctif compile
            // 2026-12-16, prouve en editeur reel).
            foreach (var p in animator.parameters)
            {
                if (p.name == "Vitesse"
                    && p.type == AnimatorControllerParameterType.Float)
                    paramVitesse = true;
                if (p.name == "Attaque"
                    && p.type == AnimatorControllerParameterType.Trigger)
                    paramAttaque = true;
            }
            // Sur un prefab asset (non instancie), animator.parameters
            // peut etre vide : non verifiable, on se rabat sur les
            // clips ci-dessous plutot que replier a tort.
            bool parametresLisibles = animator.parameters.Length > 0;
            if (parametresLisibles && !paramVitesse)
                return "parametre Float Vitesse absent";
            if (parametresLisibles && !paramAttaque)
                return "parametre Trigger Attaque absent";
            if (exigerControllerV2 && parametresLisibles)
            {
                var presents = new HashSet<string>();
                foreach (var p in animator.parameters)
                    presents.Add(p.name + ":" + p.type);
                var manquants = new List<string>();
                foreach (var (nom, type) in ParametresV2Joueur)
                    if (!presents.Contains(nom + ":" + type))
                        manquants.Add(nom);
                if (manquants.Count > 0)
                    return "controller v2 absent/incomplet, parametres "
                           + "manquants : "
                           + string.Join(", ", manquants);
            }
            bool idle = false, marche = false, attaque = false;
            foreach (var clip in controller.animationClips)
            {
                // __preview__ = apercu FBX, jamais un vrai clip ;
                // Crouch/Sitting/Driving contiennent "Idle"/"Walk"
                // mais accroupiraient/assoiraient le personnage
                // (defaut prouve 2026-12-16 : Crouch_Idle_Loop).
                if (clip == null || clip.name.Contains("__preview__"))
                    continue;
                string n = clip.name;
                bool posture = n.Contains("Crouch")
                    || n.Contains("Sitting") || n.Contains("Driving");
                if (!posture && n.Contains("Idle")) idle = true;
                if (!posture && (n.Contains("Jog") || n.Contains("Walk")))
                    marche = true;
                if (n.Contains("Attack")) attaque = true;
            }
            if (!idle) return "clip Idle absent du controller";
            if (!marche) return "clip Marche/Jog absent du controller";
            if (!attaque) return "clip Attaque absent du controller";
            foreach (var smr in prefab.GetComponentsInChildren
                         <SkinnedMeshRenderer>(true))
                if (smr.sharedMesh != null) return null;
            return "aucun SkinnedMeshRenderer avec mesh";
        }

        void Instancier(GameObject prefab, string chemin, bool tenueClasse)
        {
            _cheminInstance = chemin;
            CheminPrefabActuel = chemin;
            TenueClasseActive = tenueClasse;
            var racine = new GameObject("RacineSculptee");
            racine.transform.SetParent(transform, false);
            RacineSculptee = racine.transform;
            _instance = Instantiate(prefab, racine.transform, false);
            _instance.name = prefab.name;
            _instance.transform.localPosition = Vector3.zero;
            _instance.transform.localRotation =
                Quaternion.Euler(0f, DecalageYawDegres, 0f);

            AnimatorSculpte = _instance.GetComponentInChildren<Animator>(true);
            if (AnimatorSculpte != null)
            {
                AnimatorSculpte.applyRootMotion = false; // physique = moteur
                // Capture origine AVANT toute bascule, puis Store si
                // joueur/joueuse + flag ON + assets valides (repli
                // UAL automatique sinon). Avant la lecture des
                // parametres ci-dessous : c'est le controller
                // reellement branche qui est valide (v2/UAL2).
                _controllerOrigine =
                    AnimatorSculpte.runtimeAnimatorController;
                _avatarOrigine = AnimatorSculpte.avatar;
                _animationsStoreActives = false;
                SynchroniserAnimationsStore();
                AnimatorSculpte.updateMode = AnimatorUpdateMode.Normal;
                // Joueur toujours anime : CullUpdateTransforms peut
                // geler visuellement un corps dont les bounds skinned
                // sortent du frustum en camera basse. PNJ : culling
                // economique, transforms toujours a jour.
                string idAnim = IdEffectif();
                AnimatorSculpte.cullingMode =
                    idAnim == "joueur" || idAnim == "joueuse"
                        ? AnimatorCullingMode.AlwaysAnimate
                        : AnimatorCullingMode.CullUpdateTransforms;
                // Parametres etendus seulement si le controller les
                // expose (ancien controller = comportement inchange,
                // jamais d'erreur SetBool/SetTrigger sur un absent).
                _paramsAnimator.Clear();
                foreach (var p in AnimatorSculpte.parameters)
                    _paramsAnimator.Add(p.name + ":" + p.type);
                bool Param(string nom, AnimatorControllerParameterType type)
                    => _paramsAnimator.Contains(nom + ":" + type);
                _aParamNage = Param("Nage", AnimatorControllerParameterType.Bool);
                _aParamEnLAir = Param("EnLAir", AnimatorControllerParameterType.Bool);
                _aParamIncantation = Param("Incantation", AnimatorControllerParameterType.Bool);
                _aParamSort = Param("Sort", AnimatorControllerParameterType.Trigger);
                _aParamTouche = Param("Touche", AnimatorControllerParameterType.Trigger);
                _aParamMort = Param("Mort", AnimatorControllerParameterType.Bool);
                _aParamEsquive = Param("Esquive", AnimatorControllerParameterType.Trigger);
                _aParamAtterrissage = Param("Atterrissage", AnimatorControllerParameterType.Trigger);
                _aParamAttaque2 = Param("Attaque2", AnimatorControllerParameterType.Trigger);
                _aParamAttaque3 = Param("Attaque3", AnimatorControllerParameterType.Trigger);
                _aParamBlocage = Param("Blocage", AnimatorControllerParameterType.Trigger);
                _aParamPoing = Param("Poing", AnimatorControllerParameterType.Trigger);
                _aParamLancer = Param("Lancer", AnimatorControllerParameterType.Trigger);
                _aParamToucheFort = Param("ToucheFort", AnimatorControllerParameterType.Trigger);
                _aParamConsommer = Param("Consommer", AnimatorControllerParameterType.Trigger);
                _aParamRecolte = Param("Recolte", AnimatorControllerParameterType.Trigger);
                _aParamBucheron = Param("Bucheron", AnimatorControllerParameterType.Trigger);
                _aParamCoffre = Param("Coffre", AnimatorControllerParameterType.Trigger);
                _vitesseLissee = 0f;
                _etaitEnLAir = false;
                _dureeAir = 0f;
                _chuteMax = 0f;
                _etatDestinationVu = 0;
                _mortVue = false;
                // P0-1, filet instance : sur un prefab asset,
                // animator.parameters peut etre vide et ValiderPrefab
                // ne peut pas trancher. Sur l'instance, ils sont
                // lisibles : controller v2 incomplet sur le joueur =
                // erreur visible + repli sprite integral, jamais un
                // corps a moitie anime en silence.
                string idJoueur = IdEffectif();
                if (idJoueur == "joueur" || idJoueur == "joueuse")
                {
                    var manquants = new List<string>();
                    foreach (var (nom, type) in ParametresV2Joueur)
                        if (!_paramsAnimator.Contains(nom + ":" + type))
                            manquants.Add(nom);
                    if (manquants.Count > 0)
                    {
                        string raison = "controller v2 absent/incomplet "
                            + "sur le joueur (" + chemin
                            + "), parametres manquants : "
                            + string.Join(", ", manquants)
                            + " — repli sprite, lancer le menu Aubelia > "
                            + "Personnages sculptes > Reparer controller "
                            + "animations puis Valider animations v2.";
                        JournaliserErreurJoueur(raison);
                        DetruireInstance();
                        Replier(raison);
                        return;
                    }
                    var manquantsUal2 = new List<string>();
                    foreach (var nom in ParametresUal2)
                        if (!_paramsAnimator.Contains(nom + ":"
                                + AnimatorControllerParameterType.Trigger))
                            manquantsUal2.Add(nom);
                    if (manquantsUal2.Count > 0
                        && _erreursJoueurJournalisees.Add(
                            "ual2:" + chemin))
                        Debug.LogWarning("[Aubelia] Parametres UAL2 "
                            + "absents sur le joueur (" + chemin + ") : "
                            + string.Join(", ", manquantsUal2)
                            + " — combo/metiers inactifs, coeur v2 OK. "
                            + "Menu Reparer controller animations.");
                }
                if (_anim != null)
                {
                    _sortVu = _anim.CompteurSort;
                    _toucheVu = _anim.CompteurTouche;
                    _esquiveVue = _anim.CompteurEsquive;
                }
            }

            // Echelle uniforme sur la hauteur reelle du CORPS : la
            // silhouette elargie de l'aubergiste (prefab 1,14/0,94/1,1)
            // est conservee, seule la taille globale est recalee.
            // L'objet en main (epee levee, chope) est exclu des
            // bounds : lame comprise, le corps rapetissait sous sa
            // hauteur cible. Bottes au sol : le bas des bounds du
            // corps est ramene a y=0 (jamais flottant ni enterre,
            // quel que soit l'origine du prefab).
            Bounds bounds = BoundsCorps(_instance);
            float hauteur = bounds.size.y;
            if (hauteur > 0.05f && HauteurCible > 0.3f)
            {
                float k = Mathf.Clamp(HauteurCible / hauteur, 0.4f, 2.5f);
                racine.transform.localScale = Vector3.one * k;
                // Offset en unites locales de l'instance (enfant de
                // la racine echelle k) : k * localY compense
                // exactement k * minY du corps.
                float minYRelatif = bounds.min.y - transform.position.y;
                var pos = _instance.transform.localPosition;
                pos.y = -minYRelatif;
                _instance.transform.localPosition = pos;
            }

            _rendus = _instance.GetComponentsInChildren<Renderer>(true);
            _couleursOrigine = new Color[_rendus.Length];
            for (int i = 0; i < _rendus.Length; i++)
            {
                // Ombre reelle du corps 3D + ombre de contact existante
                // (sorting 9, sous les bottes) : ancrage au sol lisible,
                // jamais un tas noir. Tri : mesh opaque (depth test)
                // contre disques de sol transparents et nom (10-12),
                // l'occlusion reelle decide, comme pour le sprite.
                _rendus[i].shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.On;
                _rendus[i].receiveShadows = true;
                var mat = _rendus[i].sharedMaterial;
                string nomRendu = _rendus[i].gameObject.name;
                bool estEpee = nomRendu == "Epee" || nomRendu == "Arme"
                    || nomRendu.StartsWith("sword");
                _couleursOrigine[i] = estEpee ? TeinteEpee
                    : mat != null && mat.HasProperty("_BaseColor")
                    ? mat.GetColor("_BaseColor") : Color.white;
            }
            _mpb = new MaterialPropertyBlock();
            _dernierTeint = Color.white;

            OsMainArme = TrouverOsMain(_instance.transform);
            _osPoitrine = TrouverOs(_instance.transform, "spine_02");
            _osPelvis = TrouverOs(_instance.transform, "pelvis");
            _osSpine01 = TrouverOs(_instance.transform, "spine_01");
            _osSpine03 = TrouverOs(_instance.transform, "spine_03");
            _osTete = TrouverOs(_instance.transform, "Head");
            _osCuisseL = TrouverOs(_instance.transform, "thigh_l");
            _osCuisseR = TrouverOs(_instance.transform, "thigh_r");
            _osMolletL = TrouverOs(_instance.transform, "calf_l");
            _osMolletR = TrouverOs(_instance.transform, "calf_r");
            _osPiedL = TrouverOs(_instance.transform, "foot_l");
            _osPiedR = TrouverOs(_instance.transform, "foot_r");
            _osBrasL = TrouverOs(_instance.transform, "upperarm_l");
            _osBrasR = TrouverOs(_instance.transform, "upperarm_r");
            _corrIdle = 0f;
            _corrPencheDeg = 0f;
            _corrAttaque = 0f;
            _facteurFoulee = 1f;
            CorrigerGripEpee();
            AttacherArme();
            AncrerArmeCombat();
            ActiverInstance();
            RaisonRepli = "";
            Debug.Log("[Aubelia] Personnage sculpte actif : " + IdEffectif()
                      + " (" + prefab.name + ", Resources/" + chemin
                      + (tenueClasse
                          ? ", tenue " + ClasseEffectiveSculptee : "")
                      + ", hauteur cible "
                      + HauteurCible.ToString("0.00") + " m).");
        }

        // Bounds du corps seul : les renderers de l'objet en main
        // (Epee/Chope/Arme, poses par le builder sous hand_r) et les
        // renderers desactives (capuche/epauliere masquees) sont
        // exclus, sinon hauteur et sol sont fausses.
        static Bounds BoundsCorps(GameObject go)
        {
            bool premier = true;
            var bounds = new Bounds();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue;
                string n = r.gameObject.name;
                if (n == "Epee" || n == "Chope" || n == "Arme"
                    || n.StartsWith("sword") || n.StartsWith("mug"))
                    continue;
                if (premier) { bounds = r.bounds; premier = false; }
                else bounds.Encapsulate(r.bounds);
            }
            return premier ? new Bounds(go.transform.position,
                                        Vector3.zero) : bounds;
        }

        static Transform TrouverOsMain(Transform racine)
        {
            foreach (var t in racine.GetComponentsInChildren<Transform>(true))
                foreach (var nom in OsMainCandidats)
                    if (t.name == nom) return t;
            return null;
        }

        static Transform TrouverOs(Transform racine, string nom)
        {
            foreach (var t in racine.GetComponentsInChildren<Transform>(true))
                if (t.name == nom) return t;
            return null;
        }

        // Taille reelle de l'epee (video Dave 2026-12-17 11 h 19 :
        // lame blanche enorme, plus large que la cuisse). Mesures du
        // FBX sword_1handed (parseur local) : longueur Y 1,775,
        // garde X 0,503, epaisseur Z 0,131, lame large de 0,314.
        // Normalisee uniformement a 1,07 m par le builder, elle
        // gardait une lame de ~18 cm de large et une garde de
        // ~30 cm pour un personnage de 1,8 m. Ici, a chaque
        // instanciation, echelle NON uniforme calculee sur les
        // bounds du mesh et l'echelle monde du parent : longueur
        // totale 0,90 m, garde 0,15 m (lame ~9,4 cm, lisible en
        // MMORPG sans etre une planche), epaisseur 0,034 m.
        // QA 15 h 35 (zooms 03/05/12) : encore une planche.
        // Geometrie FBX mesuree localement : y -0,366..1,409,
        // garde x +-0,252 (y 0..0,4), lame x +-0,157 (largeur
        // 0,314). Cibles ramenees a longueur totale 0,84 m,
        // garde 0,11 m => lame ~6,9 cm, epaisseur 0,028 m :
        // epee une main lisible, plus courte donc moins de
        // traversee epaule/tete en course/saut.
        // QA 15 h 17 : lame encore tres large/longue en jeu parce
        // que CorrigerGripEpee matchait AUSSI le noeud enfant
        // sword_1handed du prefab : double rotation (plat tourne
        // de 90 degres) et second dimensionnement sur l'echelle
        // deja reduite du parent, longueur reelle ~1,31 m au lieu
        // de 0,95. CorrigerGripEpee ne traite plus que le noeud
        // d'arme le plus haut, une seule fois.
        // Auto-applique : aucun menu ni rebuild de prefab requis,
        // joueur/joueuse/tenues/PNJ armes, UAL comme Store.
        static void DimensionnerEpee(Transform epee)
        {
            MeshFilter mf = null;
            float volume = -1f;
            foreach (var candidat in epee
                         .GetComponentsInChildren<MeshFilter>(true))
            {
                if (candidat.sharedMesh == null) continue;
                var t = candidat.sharedMesh.bounds.size;
                float v = t.x * t.y * t.z;
                if (v > volume) { volume = v; mf = candidat; }
            }
            if (mf == null) return;
            var taille = mf.sharedMesh.bounds.size;
            // Longueur = axe Y du modele KayKit ; autre convention =
            // on ne touche a rien plutot que deformer a l'aveugle.
            if (taille.y < 0.1f || taille.x < 0.01f
                || taille.z < 0.005f) return;
            float echelleParent = 1f;
            if (epee.parent != null)
            {
                var ls = epee.parent.lossyScale;
                echelleParent = (Mathf.Abs(ls.x) + Mathf.Abs(ls.y)
                                 + Mathf.Abs(ls.z)) / 3f;
            }
            echelleParent = Mathf.Clamp(echelleParent, 0.2f, 3f);
            epee.localScale = new Vector3(
                0.11f / (taille.x * echelleParent),
                0.84f / (taille.y * echelleParent),
                0.028f / (taille.z * echelleParent));
            // Teinte acier immediate (le flash de degats la conserve
            // via _couleursOrigine) : fini la lame blanche brulee.
            var bloc = new MaterialPropertyBlock();
            foreach (var r in epee.GetComponentsInChildren<Renderer>(true))
            {
                r.GetPropertyBlock(bloc);
                bloc.SetColor("_BaseColor", TeinteEpee);
                r.SetPropertyBlock(bloc);
            }
        }

        // Grip anatomique (video Dave 2026-12-17) : la fusee doit
        // traverser la main sur l'axe index->auriculaire (+Z main,
        // pointe cote pouce), pas sur l'axe poignet->doigts. Pivot
        // du modele KayKit au centre de la fusee. Applique a toutes
        // les instances (joueur, joueuse, tenues, PNJ armes), UAL
        // comme Humanoid : meme os hand_r, meme anatomie.
        static bool EstNomArme(string nom) =>
            nom == "Epee" || nom == "Arme"
            || nom.StartsWith("sword");

        void CorrigerGripEpee()
        {
            if (_instance == null || OsMainArme == null) return;
            CorrigerGripEpeeInstance(_instance,
                                     IdEffectif() == "joueuse");
        }

        /// <summary>Préparation d'une instance hors gameplay
        /// (aperçu sélection/création) : même grip/échelle d'épée
        /// que le jeu, aucun collider ni physique parasite.</summary>
        public static void PreparerApercu(GameObject instance,
                                          bool femme)
        {
            if (instance == null) return;
            CorrigerGripEpeeInstance(instance, femme);
            // Meme idle droit qu'en jeu (audit nuit 2026-12-17) :
            // l'apercu inventaire/selection jouait Idle_Loop brut,
            // jambes en grand A/pieds canard/bras ecartes, pendant
            // que le jeu corrige la pose en LateUpdate. Le
            // composant reapplique les memes angles apres
            // l'Animator, aucun clip touche.
            if (instance.GetComponent<CorrectionIdleApercu>() == null)
                instance.AddComponent<CorrectionIdleApercu>();
            foreach (var c in instance
                         .GetComponentsInChildren<Collider>(true))
                c.enabled = false;
            foreach (var rb in instance
                         .GetComponentsInChildren<Rigidbody>(true))
                rb.isKinematic = true;
            foreach (var rendu in instance
                         .GetComponentsInChildren<Renderer>(true))
            {
                string n = rendu.gameObject.name;
                if (EstNomArme(n))
                {
                    var bloc = new MaterialPropertyBlock();
                    rendu.GetPropertyBlock(bloc);
                    bloc.SetColor("_BaseColor", TeinteEpee);
                    rendu.SetPropertyBlock(bloc);
                }
            }
        }

        static void CorrigerGripEpeeInstance(GameObject instance,
                                             bool femme)
        {
            if (instance == null) return;
            foreach (var t in instance
                         .GetComponentsInChildren<Transform>(true))
            {
                if (!EstNomArme(t.name)) continue;
                // Noeud enfant du prefab d'arme (mesh sword_1handed
                // sous Epee) : deja corrige via son parent, ne pas
                // re-rotater/re-dimensionner (bug QA 15 h 17,
                // longueur 1,31 m et plat tourne).
                bool imbriquee = false;
                for (var a = t.parent; a != null
                     && a != instance.transform; a = a.parent)
                    if (EstNomArme(a.name)) { imbriquee = true; break; }
                if (imbriquee) continue;
                DimensionnerEpee(t);
                // +Z main = axe de la lame, pointe cote pouce. Pivot
                // du modele a la garde (y=0, fusee/pommeau y
                // -0,37..0 mesure FBX). QA 15 h 35 zooms 03/05/12 :
                // avec +0,17 x echelle Y le poing tenait le bout
                // pommeau, ~20 cm de fusee nue entre poing et
                // garde, lame en travers du torse/tete. L'origine
                // hand_r est au poignet, le centre du poing est
                // decale cote pommeau le long de l'axe : pivot
                // presque au poignet (+0,02 x echelle Y) met la
                // fusee dans le poing, garde juste cote pouce,
                // pommeau court cote auriculaire.
                t.localPosition = new Vector3(
                    femme ? -0.008f : -0.010f,
                    femme ? 0.042f : 0.050f,
                    0.02f * t.localScale.y);
                t.localRotation = Quaternion.LookRotation(
                    Vector3.right, Vector3.forward);
            }
        }

        void AttacherArme()
        {
            string chemin = ArmeResources;
            if (string.IsNullOrEmpty(chemin))
            {
                string id = IdEffectif();
                if (id != "joueur" && id != "joueuse") return; // PNJ ville : pas d'arme
                chemin = "AubeliaSculpte/ArmeJoueur";
            }
            var prefabArme = ChargerPrefab(chemin);
            if (prefabArme == null) return; // defaut nomme, pas un blocage
            // Tenue de classe/base avec arme deja en main (Epee du
            // builder) : ne jamais doubler l'arme si un ArmeJoueur
            // separe est depose plus tard.
            foreach (var t in _instance
                         .GetComponentsInChildren<Transform>(true))
                if (t.name == "Epee" || t.name == "Arme"
                    || t.name.StartsWith("sword"))
                    return;
            if (OsMainArme == null)
            {
                JournaliserRepli("arme presente mais os de main introuvable ("
                                 + string.Join("/", OsMainCandidats) + ")");
                return;
            }
            var arme = Instantiate(prefabArme, OsMainArme, false);
            arme.name = prefabArme.name;
            // Meme ancrage que CorrigerGripEpee : dimensionner
            // d'abord, puis centrer la fusee dans le poing.
            DimensionnerEpee(arme.transform);
            arme.transform.localPosition = new Vector3(
                IdEffectif() == "joueuse" ? -0.008f : -0.010f,
                IdEffectif() == "joueuse" ? 0.042f : 0.050f,
                0.02f * arme.transform.localScale.y);
            arme.transform.localRotation = Quaternion.LookRotation(
                Vector3.right, Vector3.forward);
            foreach (var r in arme.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.On;
            foreach (var c in arme.GetComponentsInChildren<Collider>(true))
                c.enabled = false; // jamais de collision d'arme parasite
        }

        void AncrerArmeCombat()
        {
            if (!AncrerArmeCombatSurMain || _ancreArme == null
                || OsMainArme == null || _ancreArmeDeplacee) return;
            _ancreArme.SetParent(OsMainArme, false);
            // Depart d'effet a la garde (meme point que le pivot
            // de l'epee corrigee), plus sous le poing.
            _ancreArme.localPosition = IdEffectif() == "joueuse"
                ? new Vector3(-0.008f, 0.042f, 0.080f)
                : new Vector3(-0.010f, 0.050f, 0.085f);
            _ancreArme.localRotation = Quaternion.LookRotation(
                Vector3.right, Vector3.forward);
            _ancreArmeDeplacee = true;
        }

        void RestaurerAncreArme()
        {
            if (!_ancreArmeDeplacee || _ancreArme == null) return;
            _ancreArme.SetParent(_ancreArmeParentOrigine, false);
            _ancreArme.localPosition = _ancreArmePosOrigine;
            _ancreArme.localRotation = Quaternion.identity;
            _ancreArmeDeplacee = false;
        }

        // Aligne l'instance sur le flag Store/UAL courant. Joueur/
        // joueuse seulement ; PNJ (dialogue/idle Store = plan, pas
        // de signal dialogue ni de sexe fiable ici) et repli sprite
        // jamais touches. Aucune sauvegarde lue/ecrite.
        void SynchroniserAnimationsStore()
        {
            if (AnimatorSculpte == null) return;
            string id = IdEffectif();
            if (id != "joueur" && id != "joueuse") return;
            if (AnimationsStoreFlagAubelia.Active)
            {
                if (!_animationsStoreActives)
                    _animationsStoreActives =
                        AnimationsStoreFlagAubelia.Appliquer(
                            AnimatorSculpte, id == "joueuse",
                            _controllerOrigine, _avatarOrigine);
            }
            else if (_animationsStoreActives)
            {
                AnimationsStoreFlagAubelia.RetourUAL(AnimatorSculpte,
                    _controllerOrigine, _avatarOrigine);
                _animationsStoreActives = false;
                PurgerTriggersOneShot();
            }
        }

        void ActiverInstance()
        {
            // Re-affichage d'une instance deja construite (meme
            // prefab) : le flag a pu changer entre-temps.
            SynchroniserAnimationsStore();
            if (RacineSculptee != null) RacineSculptee.gameObject.SetActive(true);
            SculpteActif = true;
            RaisonRepli = "";
            // Sprite masque, tout le reste intact : ombre de contact,
            // nom/bulle/marqueur PNJ, ancres, anneau de cible.
            if (_sprite != null && !_spriteGereParExterne)
                _sprite.SetActive(false);
        }

        void Replier(string raison)
        {
            SculpteActif = false;
            RaisonRepli = raison;
            CheminPrefabActuel = "";
            TenueClasseActive = false;
            RaisonRepliTenueClasse = raison;
            if (RacineSculptee != null) RacineSculptee.gameObject.SetActive(false);
            RestaurerAncreArme();
            if (_sprite != null && !_spriteGereParExterne)
                _sprite.SetActive(true); // repli sprite integral
            JournaliserRepli(IdPersonnage + " : " + raison);
        }

        static void JournaliserRepli(string message)
        {
            if (_replisJournalises.Add(message))
                Debug.Log("[Aubelia] Repli sprite " + message
                          + " (bascule progressive, aucun blocage).");
        }

        // Erreur joueur v2 : visible en rouge, une fois par message
        // (pas de spam a chaque re-evaluation de bascule).
        static void JournaliserErreurJoueur(string message)
        {
            if (_erreursJoueurJournalisees.Add(message))
                Debug.LogError("[Aubelia] " + message);
        }

        void DetruireInstance()
        {
            RestaurerAncreArme();
            if (RacineSculptee != null) Destroy(RacineSculptee.gameObject);
            RacineSculptee = null;
            _instance = null;
            _cheminInstance = "";
            CheminPrefabActuel = "";
            TenueClasseActive = false;
            AnimatorSculpte = null;
            _controllerOrigine = null;
            _avatarOrigine = null;
            _animationsStoreActives = false;
            OsMainArme = null;
            _osPoitrine = _osCuisseL = _osCuisseR = null;
            _osPelvis = _osSpine01 = null;
            _osSpine03 = _osTete = null;
            _osMolletL = _osMolletR = null;
            _osPiedL = _osPiedR = null;
            _osBrasL = _osBrasR = null;
            _corrIdle = 0f;
            _corrPencheDeg = 0f;
            _corrAttaque = 0f;
            _facteurFoulee = 1f;
            _rendus = null;
            SculpteActif = false;
        }

        void OnDestroy() => RestaurerAncreArme();

        // IK deux os (cuisse/mollet) vers une cible de pied monde,
        // rotations seulement : longueurs de segments mesurees sur
        // la pose du clip, cible ramenee a la portee reelle de la
        // jambe (jamais d'etirement), genou pousse vers l'avant du
        // personnage (pole), orientation du pied du clip restauree
        // (semelle a plat). Simulation hors ligne sur les FBX UAL
        // (2026-12-17) : Regular_B tete 0,85 -> 1,29 m min, pieds
        // au sol, separation 0,94 -> 0,82 ; Jog separation
        // 1,23 -> 0,99, aucun clamp de portee en locomotion.
        static void CorrigerJambeIK(Transform cuisse, Transform mollet,
            Transform pied, Vector3 cible, Vector3 avant,
            float echellePerso)
        {
            Vector3 hanche = cuisse.position;
            Vector3 genou = mollet.position;
            Vector3 piedPos = pied.position;
            Quaternion piedRot = pied.rotation;
            float l1 = Vector3.Distance(hanche, genou);
            float l2 = Vector3.Distance(genou, piedPos);
            if (l1 < 0.01f || l2 < 0.01f) return;
            Vector3 d = cible - hanche;
            float dist = d.magnitude;
            if (dist < 0.001f) return;
            float distClamp = Mathf.Clamp(dist,
                Mathf.Abs(l1 - l2) * 1.02f + 0.001f,
                (l1 + l2) * 0.999f);
            cible = hanche + d / dist * distClamp;
            d = cible - hanche;
            dist = d.magnitude;
            Vector3 dir = d / dist;
            float a = (l1 * l1 - l2 * l2 + dist * dist)
                      / (2f * dist);
            float h = Mathf.Sqrt(Mathf.Max(0f, l1 * l1 - a * a));
            Vector3 pole = genou + avant * (0.30f * echellePerso);
            Vector3 perp = pole - hanche
                - dir * Vector3.Dot(pole - hanche, dir);
            if (perp.sqrMagnitude < 0.000001f)
                perp = avant - dir * Vector3.Dot(avant, dir);
            if (perp.sqrMagnitude < 0.000001f) return;
            perp.Normalize();
            Vector3 genouCible = hanche + dir * a + perp * h;
            cuisse.rotation = Quaternion.FromToRotation(
                genou - hanche, genouCible - hanche) * cuisse.rotation;
            Vector3 molletDir = pied.position - mollet.position;
            if (molletDir.sqrMagnitude > 0.000001f)
                mollet.rotation = Quaternion.FromToRotation(
                    molletDir, cible - mollet.position)
                    * mollet.rotation;
            pied.rotation = piedRot;
        }

        void LateUpdate()
        {
            // Changement de modele joueur (gars/fille) : reevaluer.
            if (_anim != null && _anim.folder != _dossierSpriteVu)
            {
                bool premier = _dossierSpriteVu == null;
                _dossierSpriteVu = _anim.folder;
                if (!premier && (IdPersonnage == "joueur"
                                 || IdPersonnage == "joueuse"))
                    Evaluer();
            }
            if (!SculpteActif || AnimatorSculpte == null || _anim == null)
                return;

            // --- Vitesse reelle en m/s -> Idle/Marche/Course/Sprint ---
            // Avant : Vitesse normalisee (1 a 4,2 m/s) + Walk_Loop
            // accelere jusqu'a 1,6x en course = pas frenetiques et
            // pieds qui glissent (retour Dave 2026-12-16). Maintenant
            // le controller choisit Walk/Jog/Sprint selon les seuils
            // physiques et la cadence reste proche de 1 par bande.
            float vitesse = _vitesseManuelle >= 0f
                ? _vitesseManuelle : _anim.VitesseHorizontale;
            // NE PAS forcer 0 quand Moving est faux (2026-12-17) :
            // JoueurT1 pose Moving = vitesse > 0,35 && !Attacking,
            // donc pendant chaque attaque (0,48 s sprite) Vitesse
            // tombait a 0 alors que le corps glissait encore, la
            // sortie Attaque->Marche/Course (exitTime 0,55, soit
            // ~0,47 s reel) ratait sa condition, et le personnage
            // repartait via Idle jambes arretees corps en mouvement
            // = "la marche arrete quand on marche". La vitesse
            // reelle du moteur suffit : a l'arret elle vaut ~0.
            // Lissage court : depart/arret lisibles sans le retard
            // cumule SetFloat(0,12 s) + transition(0,15 s) d'avant.
            // Arret plus franc que le depart (2026-12-17) : le
            // moteur freine en ~0,1 s, un Vitesse qui traine garde
            // les jambes en Jog corps arrete (glissement video).
            float reponse = vitesse > _vitesseLissee ? 16f : 24f;
            _vitesseLissee = Mathf.Lerp(_vitesseLissee, vitesse,
                1f - Mathf.Exp(-reponse * Time.deltaTime));
            if (vitesse < 0.05f && _vitesseLissee < 0.12f)
                _vitesseLissee = 0f;
            AnimatorSculpte.SetFloat("Vitesse", _vitesseLissee);
            // P0-3 : purge a l'entree de chaque etat one-shot (le
            // trigger qui a cause l'entree est consomme ; tout
            // doublon pose pendant le fondu est jete, pas rejoue a
            // la sortie) et au front montant Mort (tout en file).
            InitialiserHashEtats();
            int etatDestination = EtatDestinationHash();
            if (etatDestination != _etatDestinationVu)
            {
                _etatDestinationVu = etatDestination;
                if (_hashEtatVersTrigger.TryGetValue(
                        etatDestination, out var triggerEntre))
                    AnimatorSculpte.ResetTrigger(triggerEntre);
            }
            if (_anim.Mort && !_mortVue) PurgerTriggersOneShot();
            _mortVue = _anim.Mort;
            // Foulee reduite (QA 15 h 17, split Jog/Sprint) :
            // facteur cible par bande, lisse, utilise a la fois
            // par la cadence ci-dessous (denominateur x facteur :
            // pas plus courts mais plus frequents, pied d'appui a
            // la meme vitesse au sol) et par l'IK de pied dans le
            // bloc corrections de pose. Jog 0,78 : separation
            // pieds 1,16 -> ~0,90 m en jeu, cadence a 4,2 m/s
            // 1,12 -> 1,44 (pas ~144 -> ~185/min, course normale).
            // Sprint 0,85 : separation 0,86 -> ~0,73 m, cadence a
            // 6,8 m/s 1,11 -> 1,31 (pas ~199 -> ~235/min, sprint
            // franc sans frenesie). Marche/idle/attaque : 1.
            float fouleeCible =
                etatDestination == HashEtatCourse ? 0.78f
                : etatDestination == HashEtatSprint ? 0.85f
                : 1f;
            _facteurFoulee = Mathf.Lerp(_facteurFoulee, fouleeCible,
                1f - Mathf.Exp(-8f * Time.deltaTime));
            float cadence;
            // Cadence 1 hors locomotion : Animator.speed est global,
            // il ne doit ni ralentir un Touche en marche lente ni
            // accelerer la fin du geste d'attaque/sort/esquive.
            var infoCourant = AnimatorSculpte
                .GetCurrentAnimatorStateInfo(0);
            int etatCourant = infoCourant.shortNameHash;
            if (_anim.EnLAir && etatCourant == HashEtatSaut)
                // Saut DoubleL Jump_B : clip visible ~1,0 s pour un
                // air reel de ~0,62 s = pose figee jambes repliees
                // pendant toute la chute (video 11 h 19, 1,25-2,0 s
                // et 7,5-7,9 s, meme pose). A 1,45x le geste tient
                // dans le temps d'air et la reception arrive avec
                // les pieds, pas apres.
                cadence = 1.45f;
            else if (_anim.Attacking || _anim.EnIncantationPresentation || _anim.Mort
                || _vitesseLissee < 0.35f || _anim.Nage || _anim.EnLAir
                || !_hashEtatsLocomotion.Contains(etatCourant))
                cadence = 1f;
            else if (_vitesseLissee < 2.9f)
                // Denominateur = vitesse naturelle du clip (foulee
                // mesuree dans les FBX UAL, 2026-12-17) : Walk_Loop
                // 1,33 s, balancement cuisse ~58 deg, foulee cycle
                // ~1,8 m -> ~1,35 m/s. Avant /1,7 : pieds ~25 %
                // trop lents au sol, glissement avant.
                // Locomotion = UAL Humanoid dans les deux modes
                // depuis 2026-12-17 10 h 50 (video Dave : clips
                // Store locomotion bras leves/croises en jeu,
                // retour meme rig) : denominateurs UAL partout,
                // plus de denominateur Store.
                cadence = Mathf.Clamp(_vitesseLissee / 1.35f,
                    0.65f, 1.45f);
            else if (_vitesseLissee < 5.6f)
                // Jog_Fwd_Loop 0,93 s, cuisse ~117 deg, rebond
                // bassin 0,24 m : naturel ~3,6 m/s, donc cadence
                // 1,17 a 4,2 m/s. Avant /4,1 (cadence 1,02) : pied
                // d'appui ~15 % trop lent, glissement arriere.
                // Denominateur x _facteurFoulee (0,78 en Course) :
                // foulee IK raccourcie, cadence relevee d'autant,
                // 1,44 a 4,2 m/s. Plafond releve a 1,60 sinon le
                // clamp reintroduisait le glissement.
                cadence = Mathf.Clamp(
                    _vitesseLissee / (3.75f * _facteurFoulee),
                    0.80f, 1.60f);
            else
                // Sprint_Loop 0,67 s : naturel ~5,9 m/s, cadence
                // 1,15 a 6,8 m/s. Foulee IK 0,85 : 1,31 a 6,8 m/s.
                cadence = Mathf.Clamp(
                    _vitesseLissee / (6.1f * _facteurFoulee),
                    0.85f, 1.55f);
            AnimatorSculpte.speed = cadence;

            // --- Filet anti-gel boucle (QA 15 h 35) ---
            // Cause racine : loopTime absent des clips *_Loop
            // (meta FBX par defaut), corrigee a l'import dans
            // PersonnagesSculptesBuilder.ForcerBouclesUAL et
            // MapperHumanoidCopieJoueurAubelia (menu 26). Mais le
            // controller deja genere sur le PC reference les
            // clips tels quels : sans reimport, Course/Sprint/
            // Idle jouent un cycle puis clampent la derniere
            // frame (norm 1,30 -> 3,30, pieds exactement figes,
            // captures 03/04 et 06/07 meme pose en translation).
            // Filet runtime : etat de boucle (locomotion/idle/
            // nage/incantation, jamais Saut ni one-shot) dont le
            // clip n'est pas isLooping et norm >= 1 : relancer
            // le meme etat a la fraction courante, le cycle
            // continue sans saut de pose. Inactif des que les
            // clips bouclent a l'import (isLooping vrai).
            if (infoCourant.normalizedTime >= 1f
                && etatCourant != HashEtatSaut
                && _hashEtatsLocomotion.Contains(etatCourant)
                && !AnimatorSculpte.IsInTransition(0))
            {
                var clipsCourants = AnimatorSculpte
                    .GetCurrentAnimatorClipInfo(0);
                bool boucle = clipsCourants.Length > 0
                    && clipsCourants[0].clip != null
                    && clipsCourants[0].clip.isLooping;
                if (!boucle)
                    AnimatorSculpte.Play(etatCourant, 0,
                        infoCourant.normalizedTime
                        - Mathf.Floor(infoCourant.normalizedTime));
            }

            // --- Evenements de presentation (compteurs sprite) ---
            if (_anim.Attacking && !_attaquait) JouerAttaque();
            _attaquait = _anim.Attacking;
            if (_anim.CompteurSort != _sortVu)
            { _sortVu = _anim.CompteurSort; JouerSort(); }
            if (_anim.CompteurTouche != _toucheVu)
            { _toucheVu = _anim.CompteurTouche; JouerTouche(); }
            if (_anim.CompteurEsquive != _esquiveVue)
            { _esquiveVue = _anim.CompteurEsquive; JouerEsquive(); }
            if (_aParamIncantation)
                AnimatorSculpte.SetBool("Incantation",
                                        _anim.EnIncantationPresentation && !_anim.Mort);
            if (_aParamMort)
                AnimatorSculpte.SetBool("Mort", _anim.Mort);

            // --- Orientation ---
            if (Orientation == OrientationSculptee.SuivreFacingSprite
                && RacineSculptee != null)
            {
                Vector3 avant = _anim.Facing switch
                {
                    Facing.Dos => Vector3.forward,
                    Facing.ProfilEst => Vector3.right,
                    Facing.ProfilOuest => Vector3.left,
                    _ => Vector3.back, // Face : regarde vers -Z (camera)
                };
                // L'instance porte deja le decalage yaw du modele :
                // la racine porte seulement l'orientation monde.
                var cible = Quaternion.LookRotation(avant);
                RacineSculptee.localRotation = Quaternion.Slerp(
                    RacineSculptee.localRotation, cible,
                    1f - Mathf.Exp(-10f * Time.deltaTime));
            }

            // --- Corrections de pose (video 11 h 19 + QA 15 h 17) ---
            // Apres l'Animator (LateUpdate) : la pose du clip est
            // deja ecrite, on la redresse en rotations monde. Le
            // clip suivant reecrit tout, aucun cumul.
            {
                bool locomotion = _hashEtatsLocomotion
                    .Contains(etatDestination);
                float idleCible = etatDestination == HashEtatIdle
                    && _vitesseLissee < 0.35f && !_anim.Attacking
                    && !_anim.EnLAir && !_anim.Nage && !_anim.Mort
                    ? 1f : 0f;
                _corrIdle = Mathf.Lerp(_corrIdle, idleCible,
                    1f - Mathf.Exp(-8f * Time.deltaTime));
                // Poids correction combo : destination Attaque2/3
                // seulement (coup 1 Sword_Attack garde sa fente,
                // bassin 0,75-0,78 mesure, lisible). Rampe 14/s
                // alignee sur le fondu d'entree 0,06 s ; a la sortie
                // vers Course, le deficit de bassin mesure diminue
                // en meme temps que le poids, aucun rebond.
                float attaqueCible =
                    (etatDestination == HashEtatAttaque2
                     || etatDestination == HashEtatAttaque3)
                    && !_anim.EnLAir && !_anim.Nage && !_anim.Mort
                    ? 1f : 0f;
                _corrAttaque = Mathf.Lerp(_corrAttaque, attaqueCible,
                    1f - Mathf.Exp(-18f * Time.deltaTime));
                Vector3 avant = RacineSculptee != null
                    ? RacineSculptee.forward : transform.forward;
                avant.y = 0f;
                if (avant.sqrMagnitude < 0.001f) avant = transform.forward;
                avant.Normalize();
                Vector3 droite = Vector3.Cross(Vector3.up, avant);
                // Contre-penché torse, reparti spine_01 40 % /
                // spine_02 60 % (avant : poitrine seule, pliure
                // visible et redressement insuffisant, QA 15 h 17
                // torse encore penche malgre correction). Jog a
                // 4,2 m/s : ~22 degres ; Sprint 6,8 : 30 degres
                // (inclinaison source mesuree FBX Jog ~20, Sprint
                // ~36, retarget Humanoid plus penche en jeu).
                // Saut : leger redressement. Attaque2/3 : mesure
                // directe de l'inclinaison bassin->poitrine, on
                // ramene vers 12 degres de fente, plafond 30.
                float pencheCible = 0f;
                if (etatDestination == HashEtatSaut && _anim.EnLAir)
                    pencheCible = 7f;
                else if (locomotion && _vitesseLissee >= 0.35f
                         && !_anim.Nage && !_anim.Mort
                         && !_anim.Attacking
                         && !_anim.EnIncantationPresentation)
                    pencheCible = _vitesseLissee < 2.9f ? 3f
                        : _vitesseLissee < 5.6f
                            ? Mathf.Lerp(20f, 24f,
                                (_vitesseLissee - 2.9f) / 2.7f)
                            : 30f;
                // QA 15 h 35 : combo2 encore plie tete basse
                // (plafond 30 degres insuffisant, spine_03/tete
                // non corriges) et combo3 penche EN ARRIERE
                // jambes pendantes (pitch negatif jamais
                // corrige). Correction signee mesuree sur
                // bassin->poitrine : cible 8 degres de fente,
                // plafond -18 (arriere) .. +38 (avant).
                float pitchTete = 0f;
                bool pitchTeteMesure = false;
                if (_corrAttaque > 0.01f && _osPelvis != null
                    && _osPoitrine != null)
                {
                    Vector3 dirTorse = _osPoitrine.position
                                       - _osPelvis.position;
                    float pitch = Mathf.Atan2(
                        Vector3.Dot(dirTorse, avant),
                        Vector3.Dot(dirTorse, Vector3.up))
                        * Mathf.Rad2Deg;
                    float corrAttaque = Mathf.Clamp(
                        pitch - 8f, -18f, 38f);
                    pencheCible = Mathf.Lerp(pencheCible,
                        corrAttaque, _corrAttaque);
                    if (_osTete != null)
                    {
                        Vector3 dirTete = _osTete.position
                                          - _osPoitrine.position;
                        pitchTete = Mathf.Atan2(
                            Vector3.Dot(dirTete, avant),
                            Vector3.Dot(dirTete, Vector3.up))
                            * Mathf.Rad2Deg;
                        pitchTeteMesure = true;
                    }
                }
                _corrPencheDeg = Mathf.Lerp(_corrPencheDeg,
                    pencheCible,
                    1f - Mathf.Exp(
                        -(_corrAttaque > 0.01f ? 16f : 6f)
                        * Time.deltaTime));
                if (RacineSculptee != null)
                {
                    if (Mathf.Abs(_corrPencheDeg) > 0.05f)
                    {
                        // Reparti spine_01/02/03 (QA 15 h 35 :
                        // spine_03 oublie gardait la flexion du
                        // haut du dos, tete basse combo2).
                        float part01 = _osSpine01 != null ? 0.30f : 0f;
                        float part03 = _osSpine03 != null ? 0.35f : 0f;
                        float part02 = 1f - part01 - part03;
                        if (_osSpine01 != null)
                            _osSpine01.rotation = Quaternion.AngleAxis(
                                -part01 * _corrPencheDeg, droite)
                                * _osSpine01.rotation;
                        if (_osPoitrine != null)
                            _osPoitrine.rotation = Quaternion.AngleAxis(
                                -part02 * _corrPencheDeg, droite)
                                * _osPoitrine.rotation;
                        if (_osSpine03 != null)
                            _osSpine03.rotation = Quaternion.AngleAxis(
                                -part03 * _corrPencheDeg, droite)
                                * _osSpine03.rotation;
                    }
                    // Tete relevee en combo : flexion cou/tete
                    // restante apres redressement du torse
                    // (pitch mesure poitrine->tete, cible ~5
                    // degres, plafond -15..25, poids combo).
                    if (pitchTeteMesure && _osTete != null)
                    {
                        float corrTete = Mathf.Clamp(
                            pitchTete - 5f - _corrPencheDeg,
                            -15f, 25f) * _corrAttaque;
                        if (Mathf.Abs(corrTete) > 0.05f)
                            _osTete.rotation = Quaternion.AngleAxis(
                                -corrTete, droite)
                                * _osTete.rotation;
                    }
                    if (_corrIdle > 0.01f)
                    {
                        // Cuisses resserrees de 8 degres chacune :
                        // les bottes se rapprochent d'environ
                        // 2 x 12 cm, idle droit au lieu du grand A.
                        if (_osCuisseL != null)
                            _osCuisseL.rotation = Quaternion.AngleAxis(
                                8f * _corrIdle, avant)
                                * _osCuisseL.rotation;
                        if (_osCuisseR != null)
                            _osCuisseR.rotation = Quaternion.AngleAxis(
                                -8f * _corrIdle, avant)
                                * _osCuisseR.rotation;
                        // Bras baisses le long du corps (7 degres
                        // d'adduction, meme convention de signe que
                        // les cuisses) : l'idle UAL tient les bras
                        // raides ecartes, Dave exige bras baisses.
                        // Idle seulement, fondu _corrIdle, aucun
                        // effet sur attaque/incantation/course.
                        if (_osBrasL != null)
                            _osBrasL.rotation = Quaternion.AngleAxis(
                                7f * _corrIdle, avant)
                                * _osBrasL.rotation;
                        if (_osBrasR != null)
                            _osBrasR.rotation = Quaternion.AngleAxis(
                                -7f * _corrIdle, avant)
                                * _osBrasR.rotation;
                        // Pieds moins en canard (7 degres vers l'avant).
                        if (_osPiedL != null)
                            _osPiedL.rotation = Quaternion.AngleAxis(
                                7f * _corrIdle, Vector3.up)
                                * _osPiedL.rotation;
                        if (_osPiedR != null)
                            _osPiedR.rotation = Quaternion.AngleAxis(
                                -7f * _corrIdle, Vector3.up)
                                * _osPiedR.rotation;
                    }
                    // --- Bassin + pieds Attaque2/3, foulee IK ---
                    // Echelle personnage : cibles en metres pour
                    // 1,8 m, proportionnelles a HauteurCible.
                    float echellePerso = Mathf.Clamp(
                        HauteurCible / 1.8f, 0.5f, 1.5f);
                    float origineY = transform.position.y
                        + RacineSculptee.localPosition.y;
                    bool jambesOk = _osPelvis != null
                        && _osCuisseL != null && _osCuisseR != null
                        && _osMolletL != null && _osMolletR != null
                        && _osPiedL != null && _osPiedR != null;
                    if (jambesOk && _corrAttaque > 0.01f)
                    {
                        // Cibles de pied AVANT levee du bassin :
                        // pied replante au sol (jamais sous
                        // l'origine, QA pied -0,26), ecart horizontal
                        // au bassin plafonne a 0,52 m (jambes
                        // croisees/ecartees ramenees), fondu par le
                        // poids de correction.
                        Vector3 CibleAttaque(Transform pied)
                        {
                            Vector3 cible = pied.position;
                            // QA 15 h 35 combo3 : pieds decolles/
                            // levitation (bassin 0,80, pied min
                            // 0,00 mais jambe levee gardee telle
                            // quelle). Les deux pieds replantes :
                            // hauteur cible bornee 0,09..0,15 m,
                            // plus de jambe pendante en l'air.
                            cible.y = Mathf.Clamp(cible.y,
                                origineY + 0.09f * echellePerso,
                                origineY + 0.15f * echellePerso);
                            Vector3 ecart = cible - _osPelvis.position;
                            ecart.y = 0f;
                            // 0,42 m (avant 0,52) : a bassin
                            // releve, 0,52 depassait la portee
                            // reelle de la jambe, l'IK clampait
                            // la cible et le pied restait en
                            // l'air malgre la cible au sol.
                            float maxEcart = 0.42f * echellePerso;
                            if (ecart.magnitude > maxEcart)
                            {
                                ecart = ecart.normalized * maxEcart;
                                cible.x = _osPelvis.position.x + ecart.x;
                                cible.z = _osPelvis.position.z + ecart.z;
                            }
                            return Vector3.Lerp(pied.position, cible,
                                                _corrAttaque);
                        }
                        Vector3 cibleL = CibleAttaque(_osPiedL);
                        Vector3 cibleR = CibleAttaque(_osPiedR);
                        // Bassin releve vers 0,84 m (fente d'attaque
                        // normale ; idle 0,91, Jog 0,86 mesures QA ;
                        // seuil Dave >= 0,74 preserve), plafond
                        // +0,34 m, jamais abaisse.
                        float levee = Mathf.Clamp(
                            origineY + 0.84f * echellePerso
                            - _osPelvis.position.y,
                            0f, 0.34f * echellePerso) * _corrAttaque;
                        if (levee > 0.001f)
                            _osPelvis.position += Vector3.up * levee;
                        CorrigerJambeIK(_osCuisseL, _osMolletL,
                            _osPiedL, cibleL, avant, echellePerso);
                        CorrigerJambeIK(_osCuisseR, _osMolletR,
                            _osPiedR, cibleR, avant, echellePerso);
                    }
                    else if (jambesOk && _facteurFoulee < 0.995f
                             && locomotion && !_anim.Attacking
                             && !_anim.EnLAir && !_anim.Nage
                             && !_anim.Mort
                             && !_anim.EnIncantationPresentation)
                    {
                        // Foulee split reduite : composante
                        // sagittale du pied par rapport au bassin
                        // x facteur, hauteur et ecart lateral du
                        // clip conserves, pied jamais sous le sol.
                        // Cadence relevee du meme facteur (plus
                        // haut) : pas de glissement ajoute.
                        Vector3 CibleFoulee(Transform pied)
                        {
                            Vector3 ecart = pied.position
                                            - _osPelvis.position;
                            Vector3 cible = _osPelvis.position
                                + droite * Vector3.Dot(ecart, droite)
                                + avant * (Vector3.Dot(ecart, avant)
                                           * _facteurFoulee)
                                + Vector3.up
                                  * Vector3.Dot(ecart, Vector3.up);
                            cible.y = Mathf.Max(cible.y,
                                origineY + 0.09f * echellePerso);
                            return cible;
                        }
                        CorrigerJambeIK(_osCuisseL, _osMolletL,
                            _osPiedL, CibleFoulee(_osPiedL),
                            avant, echellePerso);
                        CorrigerJambeIK(_osCuisseR, _osMolletR,
                            _osPiedR, CibleFoulee(_osPiedR),
                            avant, echellePerso);
                    }
                }
            }

            // --- Nage / saut / enfoncement : meme logique reelle
            // que le sprite. Controller etendu (builder) : vrais
            // clips UAL Swim_Fwd_Loop / Jump_Loop pilotes par les
            // bools Nage/EnLAir. Ancien controller : le corps suit
            // l'eau/le sol (sink), l'idle/marche continue.
            if (_aParamNage)
                AnimatorSculpte.SetBool("Nage", _anim.Nage);
            // Air mesure (2026-12-17) : un vrai saut monte a
            // +8 m/s et dure ~0,62 s ; descendre une marche donne
            // quelques centiemes a faible chute. EnLAir n'est pose
            // qu'apres 0,07 s d'air ou en montee franche, sinon la
            // pose bras ecartes claquait sur chaque micro-decollage.
            bool enAirReel = _anim.EnLAir && !_anim.Nage;
            if (enAirReel)
            {
                _dureeAir += Time.deltaTime;
                _chuteMax = Mathf.Min(_chuteMax,
                                      _anim.VitesseVerticale);
            }
            if (_aParamEnLAir)
                AnimatorSculpte.SetBool("EnLAir", enAirReel
                    && (_dureeAir > 0.07f
                        || _anim.VitesseVerticale > 1.5f));
            // Atterrissage seulement apres une vraie chute
            // (duree > 0,22 s et impact < -2,2 m/s), pas a chaque
            // micro-decollage sur une marche/rampe. Clip saut Store
            // complet (DoubleL Jump_B) : il contient deja sa
            // reception, l'accroupi UAL ne s'ajoute que sur grosse
            // chute (< -11 m/s ; un saut normal retombe deja a
            // ~-9,3 m/s avec gravite -24 x1,35 en chute), sinon
            // double reception.
            // Atterrissage seulement depuis un etat de base : pose
            // pendant Esquive/Touche/Sort/Attaque, le trigger
            // interromprait le geste en cours ou rejouerait en
            // fantome a la sortie (P0-3).
            if (_etaitEnLAir && !enAirReel
                && _dureeAir > 0.22f
                && _chuteMax < (_animationsStoreActives ? -11f : -2.2f)
                && _anim.VitesseVerticale <= 0.5f
                && _hashEtatsLocomotion.Contains(etatDestination))
                Declencher("Atterrissage", _aParamAtterrissage);
            if (!enAirReel) { _dureeAir = 0f; _chuteMax = 0f; }
            _etaitEnLAir = enAirReel;
            if (RacineSculptee != null)
            {
                float sink = _anim.Nage ? -0.52f : -_anim.Enfoncement;
                var pos = RacineSculptee.localPosition;
                pos.y = Mathf.Lerp(pos.y, sink,
                                   1f - Mathf.Exp(-8f * Time.deltaTime));
                RacineSculptee.localPosition = pos;
            }

            // --- Flash de degats : le sprite masque recoit le teint
            // (PlayerController/JoueurT1), on le reporte sur les materiaux.
            if (_spriteRendu != null && _rendus != null
                && _spriteRendu.color != _dernierTeint)
            {
                _dernierTeint = _spriteRendu.color;
                for (int i = 0; i < _rendus.Length; i++)
                {
                    if (_rendus[i] == null) continue;
                    _rendus[i].GetPropertyBlock(_mpb);
                    _mpb.SetColor("_BaseColor",
                                  _couleursOrigine[i] * _dernierTeint);
                    _rendus[i].SetPropertyBlock(_mpb);
                }
            }
        }
    }

    /// <summary>Idle droit des aperçus inventaire/sélection :
    /// mêmes angles que la correction idle du jeu (cuisses 8°,
    /// bras 7°, pieds 7°), appliqués après l'Animator. L'instance
    /// d'aperçu regarde la caméra à yaw ~0 (modèle -Z), donc
    /// l'avant du personnage = -transform.forward, là où le jeu
    /// utilise RacineSculptee.forward (instance yaw 180°).</summary>
    [DisallowMultipleComponent]
    public sealed class CorrectionIdleApercu : MonoBehaviour
    {
        Transform _cuisseL, _cuisseR, _brasL, _brasR, _piedL, _piedR;

        void Awake()
        {
            Transform Trouver(string nom)
            {
                foreach (var t in GetComponentsInChildren<Transform>(true))
                    if (t.name == nom) return t;
                return null;
            }
            _cuisseL = Trouver("thigh_l");
            _cuisseR = Trouver("thigh_r");
            _brasL = Trouver("upperarm_l");
            _brasR = Trouver("upperarm_r");
            _piedL = Trouver("foot_l");
            _piedR = Trouver("foot_r");
        }

        void LateUpdate()
        {
            Vector3 avant = -transform.forward;
            avant.y = 0f;
            if (avant.sqrMagnitude < 0.001f) return;
            avant.Normalize();
            if (_cuisseL != null)
                _cuisseL.rotation = Quaternion.AngleAxis(8f, avant)
                    * _cuisseL.rotation;
            if (_cuisseR != null)
                _cuisseR.rotation = Quaternion.AngleAxis(-8f, avant)
                    * _cuisseR.rotation;
            if (_brasL != null)
                _brasL.rotation = Quaternion.AngleAxis(7f, avant)
                    * _brasL.rotation;
            if (_brasR != null)
                _brasR.rotation = Quaternion.AngleAxis(-7f, avant)
                    * _brasR.rotation;
            if (_piedL != null)
                _piedL.rotation = Quaternion.AngleAxis(7f, Vector3.up)
                    * _piedL.rotation;
            if (_piedR != null)
                _piedR.rotation = Quaternion.AngleAxis(-7f, Vector3.up)
                    * _piedR.rotation;
        }
    }
}
