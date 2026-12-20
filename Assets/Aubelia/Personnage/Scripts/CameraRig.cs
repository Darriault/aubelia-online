using UnityEngine;
using UnityEngine.InputSystem;

namespace Aubelia.Personnage
{
    /// <summary>
    /// Caméra orbitale MMORPG centrée sur un pivot unique au niveau du torse.
    ///
    /// Correctif du 2026-12-15 : l'ancienne version lissait seulement la
    /// position, mais appliquait la rotation instantanément. Pendant un
    /// glisser, la caméra tournait donc autour d'une ancienne position et le
    /// joueur dérivait dans l'écran (« étrange quand ça tourne »). Ici, le
    /// pivot, le yaw, le pitch, la distance et le FOV sont lissés séparément,
    /// puis la position est recalculée depuis le pivot lissé. La caméra vise
    /// ainsi toujours exactement le joueur, même pendant la rotation.
    ///
    /// Presets de caméra :
    ///   F1 = Corepunk isométrique (pitch 50°, distance 20,4 m, FOV 35°)
    ///   F2 = MMORPG basse        (pitch 29°, distance 15 m, FOV 45°)
    ///   F3 = intermédiaire       (pitch 38°, distance 16,5 m, FOV 39°)
    ///   V  = preset suivant
    ///
    /// Décision de Dave (2026-12-15) : la basse est la caméra par défaut,
    /// et le joueur peut choisir sa vue dans les paramètres (Échap en jeu,
    /// Options à l'accueil). Le choix est sauvegardé (ReglagesAubelia) et
    /// réappliqué à chaque démarrage ; F1/F2/F3/V mettent aussi le réglage
    /// à jour. Tant que le joueur n'a rien choisi, on démarre en basse.
    ///
    /// Contrôles : glisser bouton droit/milieu = tourner + incliner,
    /// Q/E = rotation clavier, molette = zoom, Échap = paramètres.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        /// <summary>Rig de la scène active (EntreesAubelia,
        /// TransparenceObstaclesTopDown). Caméra MMORPG normale
        /// basse seulement (Dave, 2026-12-19) : EstTopDown suit
        /// ReglagesAubelia, donc faux tant que la basse est la
        /// seule caméra.</summary>
        public static CameraRig Actif { get; private set; }
        public bool EstTopDown => ReglagesAubelia.EstTopDown;

        public Transform target;
        public float distance = 15f;
        public float pitchDeg = 29f;
        public float yawDeg = 0f;
        public float distanceMin = 7f;
        public float distanceMax = 34f;

        [Tooltip("0 = Corepunk iso, 1 = MMORPG basse (défaut), 2 = intermédiaire. " +
                 "Utilisé seulement si le joueur n'a pas encore choisi sa caméra " +
                 "dans les paramètres ; son choix sauvegardé prime toujours.")]
        public int presetInitial = 1;
        public bool afficherAide = true;
        public bool eviterObstacles = true;
        [Tooltip("Intérieur visitable : distance/pitch bornés pour une " +
                 "pièce (la basse extérieure 15 m finissait collée au " +
                 "sprite, capture auberge 2026-12-16).")]
        public bool cadrageInterieur;
        [Tooltip("Donjon (Crypte/Mines) : cadrage intermédiaire borné. " +
                 "La basse extérieure 15 m/pitch 29° mettait la caméra " +
                 "derrière les cloisons de 5 m de la Crypte (murs de " +
                 "premier plan, tournée T2 2026-12-15) ; 11 m/pitch 40° " +
                 "reste dans la salle et voit par-dessus, arène lisible.")]
        public bool cadrageDonjon;

        [Header("Collision caméra douce")]
        // Correctif tournée QA 2026-12-15 (02/04/09/10 : caméra dans un
        // bâtiment, des toits plein cadre, dans un tronc). Causes prouvées
        // dans l'ancien code : rayon 0,14 m plus petit que le coin du
        // near-plane (le mur traversait le cadre avant le contact),
        // tolérance +0,28 m AJOUTÉE à la distance libre (la caméra finissait
        // 0,22 m DANS l'obstacle), buffer de 24 touches non triées (en ville
        // dense le bâtiment pouvait être écarté du buffer), départ du cast
        // à 0,55 m (un mur plus proche était manqué, sphère née dedans),
        // plancher 2,4 m forcé même si le mur était à 1 m, et lissage de
        // rentrée 0,16 s / max 10 m/s : après une téléportation (tournée,
        // portail) il fallait >1 s pour sortir du mur. Les valeurs
        // sérialisées des anciennes scènes sont donc bornées en code
        // (rayon >= 0,30, marge >= 0,10), pas besoin de reconstruire.
        //
        // Correctif tournée « après » 2026-12-15 21 h 53 (02 joueur géant
        // plein cadre, 04 toits plein cadre, 10 feuillage à gauche, 12
        // caméra dans une pente de bois/toit) : la rentrée sur UN seul axe
        // réglait « dans le mur » mais créait « collé au joueur » dès qu'un
        // obstacle étroit (tronc de la place au 02) croisait le rayon
        // central juste derrière le joueur, et le rayon de 0,30 m ne
        // protégeait que le centre du cadre : au 04/12 le rayon central
        // passait entre les toits pendant que le frustum (FOV 45°) était
        // plein de tuiles/pente à ras de la caméra, et au 10 la canopée
        // n'a aucun collider (capsule tronc seulement, NatureP1) donc un
        // cast étroit la manquait latéralement. Réponse, dans l'ordre :
        // 1) dégager latéralement (±11°/±22° de yaw temporaire) ou lever
        //    le pitch temporairement (+10°/+20°) AVANT de rentrer vers le
        //    joueur — le preset basse de Dave (pitch 29°, 15 m) reste la
        //    cible, l'écart est un offset lissé qui se résorbe lentement ;
        // 2) un cast large (1,15 m) filtré toits/bâtiments hauts et
        //    troncs (proxy canopée) pénalise les candidats dont le cadre
        //    serait plein, sans tirer la distance à lui tout seul
        //    (collision pas trop forte, plainte Dave 14 h 45) ;
        // 3) plancher lisible ~4,75 m visé par le choix du candidat,
        //    jamais forcé à travers un obstacle collé : si tout est
        //    bloqué, la caméra reste proche et le sprite du joueur fond
        //    (alpha + near-clip dynamique) au lieu du géant pixel.
        [Tooltip("Rayon de la sphère de collision centrale. Borné >= 0,30 " +
                 "en code : plus petit, le near-plane traverse les murs. " +
                 "Les buissons et poteaux sont filtrés par taille.")]
        [Range(0.3f, 0.4f)] public float rayonCollisionCamera = 0.32f;
        [Tooltip("Rayon du cast large toits/feuillage : ne tire jamais la " +
                 "distance à lui seul, il pénalise les directions dont le " +
                 "cadre serait plein de toit ou de canopée près de la caméra.")]
        [Range(0.9f, 1.4f)] public float rayonLargeCollisionCamera = 1.15f;
        [Tooltip("Distance gardée devant l'obstacle (bornée >= 0,10).")]
        [Range(0.1f, 0.3f)] public float margeCollisionCamera = 0.12f;
        [Tooltip("Hystérésis de ressortie seulement : n'est plus ajoutée " +
                 "dans l'obstacle (ancien bug), elle évite le pompage " +
                 "quand on longe un mur.")]
        [Range(0f, 0.6f)] public float toleranceCollisionCamera = 0.28f;
        [Tooltip("Plancher lisible visé (~4,5-5 m, borné en code) : le " +
                 "dégagement latéral/pitch cherche une direction qui le " +
                 "respecte. Jamais forcé à travers un obstacle collé : " +
                 "dans ce cas le sprite du joueur fond à la place.")]
        [Range(3.5f, 5.5f)] public float distanceMinCollisionCamera = 4.75f;

        static readonly string[] NomsPresets =
        {
            "F1 · Corepunk isométrique",
            "F2 · MMORPG basse",
            "F3 · Intermédiaire"
        };
        static readonly float[] PitchPresets = { 50f, 29f, 38f };
        // Basse 13,5 m/FOV 43 -> 15 m/FOV 45 (2026-12-15 soir) : au
        // spawn, le jet de la fontaine sortait du cadre et le joueur
        // faisait ~14,5 % de la hauteur (cible 8-12 %). Pitch 29 deg
        // inchange (decision Dave), cadrage seulement.
        static readonly float[] DistancePresets = { 20.4f, 15f, 16.5f };
        static readonly float[] FovPresets = { 35f, 45f, 39f };

        Camera _camera;
        int _preset = 1;
        bool _initialise;
        Vector3 _pivot;
        Vector3 _vitessePivot;
        float _yaw;
        float _yawCible;
        float _vitesseYaw;
        float _pitch;
        float _pitchCible;
        float _distance;
        float _distanceCible;
        float _fov;
        float _fovCible;
        float _distanceCollision;
        float _vitesseCollision;
        // Dégagement temporaire (offset sur le yaw/pitch du joueur,
        // jamais sur son preset) : cible choisie par score, valeur
        // lissée appliquée. Résorption lente = sortie douce.
        float _yawDegagement;
        float _pitchDegagement;
        float _cibleYawDegagement;
        float _ciblePitchDegagement;
        float _libreCibleDegagement;

        // Diagnostics lecture seule pour la tournee QA (nuit2
        // iteration3, foret 11) : le journal ne montrait que la
        // distance reelle, impossible de prouver quel degagement
        // avait gagne ni si la distance etait encore en recuperation.
        // Aucun effet gameplay, aucun preset touche.
        public float DegagementYawDeg => _yawDegagement;
        public float DegagementPitchDeg => _pitchDegagement;
        public float DistanceCollision => _distanceCollision;
        // Relèvement doux au-dessus du relief (tournée T2 2026-12-15
        // 22 h 23, forêt 02/11 : caméra dans la pente/au sol). Le
        // SphereCast né dans le TerrainCollider le manque, et
        // l'OverlapSphere final ne voit pas le heightfield : sans ce
        // garde-fou, aucun cast ne sort la caméra de la colline.
        float _liftRelief;
        bool _snapLiftRelief;
        // Après téléportation/init : snap offset + distance sur la
        // direction dégagée choisie, sinon la tournée QA photographie
        // la transition (joueur géant du point 02).
        bool _recalerCollision;
        // Fondu du sprite joueur quand la caméra est forcée très près.
        Transform _racineFondu;
        SpriteRenderer[] _spritesJoueur;
        float[] _alphaSpritesJoueur;
        float _alphaJoueur = 1f;
        float _aideJusqua;
        GUIStyle _styleAide;
        Texture2D _fondAide;
        // 64 touches : en ville dense, 24 non triées pouvaient écarter le
        // vrai bâtiment du buffer (SphereCastNonAlloc ne trie pas).
        readonly RaycastHit[] _touches = new RaycastHit[64];
        readonly Collider[] _chevauchements = new Collider[32];
        // Proxy toits/batiments sans collider (Givre 2026-12-18 :
        // camera dans le toit de l'auberge, poutre plein cadre, les
        // casts ne voient que des colliders). Bornes de renderers
        // larges et hauts mises en cache une fois par scene ; une
        // position camera candidate dedans/pres est penalisee et le
        // controle final recule jusqu'a sortir.
        readonly System.Collections.Generic.List<Bounds> _bornesToits =
            new System.Collections.Generic.List<Bounds>();
        bool _bornesToitsPretes;

        void Awake()
        {
            _camera = GetComponent<Camera>();
            // Near-plane court : dos à un mur, la caméra rapprochée ne doit
            // pas voir à travers la géométrie proche.
            if (_camera != null && _camera.nearClipPlane > 0.15f)
                _camera.nearClipPlane = 0.15f;

            // Z1 (Dave, 2026-12-17 13 h 21) : « beaucoup d'items
            // apparaissent vraiment quand on est a cote, je veux
            // que tout s'affiche dans la carte ». La scene n'a
            // aucune donnee d'occlusion bakee (fileID 0) : garder
            // useOcclusionCulling actif ne sert a rien et peut
            // seulement surprendre. Far plane au-dela de la carte
            // complete + horizon, aucun cull par layer.
            string sceneAffichage = UnityEngine.SceneManagement
                .SceneManager.GetActiveScene().name;
            if (_camera != null && sceneAffichage == "T4ValDeGivre")
            {
                _camera.farClipPlane = Mathf.Max(
                    _camera.farClipPlane, 450f);
                _camera.useOcclusionCulling = false;
                _camera.layerCullSpherical = false;
                _camera.layerCullDistances = new float[32];
            }

            // Caméra basse par défaut ; si le joueur a choisi une autre vue
            // dans les paramètres, son choix sauvegardé prime. Appliqué dès
            // Play, sans reconstruction de scène (les anciennes valeurs
            // sérialisées pitch 50 / FOV 35 de la scène Corepunk sont donc
            // remplacées par le réglage en vigueur).
            // Caméra MMORPG normale seulement (Dave, 2026-12-19).
            _preset = ReglagesAubelia.CameraBasse;
            AppliquerPreset(_preset, instantane: true, enregistrer: false);

            // Donjon sans reconstruction de scène (polish maps
            // 2026-12-16) : les scènes Crypte/Mines déjà construites
            // sur le PC n'ont pas le champ sérialisé ; le nom de scène
            // suffit, comme le mur sud intérieur en layer Ignore
            // Raycast. Le preset extérieur de Dave n'est pas modifié.
            string nomScene = UnityEngine.SceneManagement.SceneManager
                .GetActiveScene().name;
            if (!cadrageInterieur
                && (cadrageDonjon || nomScene == "T2Crypte"
                    || nomScene.StartsWith("T3Mines")))
                AppliquerCadrageDonjon();

            // Fenêtre Paramètres (Échap) disponible sans reconstruire la scène.
            Aubelia.UI.MenuParametresAubelia.AssurerPresent();
        }

        void OnEnable()
        {
            Actif = this;
            _initialise = false;
            _bornesToitsPretes = false;
            _bornesToits.Clear();
            ReglagesAubelia.CameraChangee += SurCameraChangee;
        }

        void OnDisable()
        {
            if (Actif == this) Actif = null;
            ReglagesAubelia.CameraChangee -= SurCameraChangee;
            // Jamais laisser le joueur fondu ni le near-clip relevé si le
            // rig est désactivé en pleine collision.
            RestaurerFonduJoueur();
            _liftRelief = 0f;
            if (_camera != null && _camera.nearClipPlane > 0.15f)
                _camera.nearClipPlane = 0.15f;
        }

        /// <summary>
        /// Cadrage d'apparition : oriente la caméra dès le premier frame
        /// (spawn ville : yaw -18° vers la fontaine, entière dans le
        /// cadre). N'écrase pas un choix de preset, seulement le yaw.
        /// </summary>
        public void CadrerYawInitial(float yaw)
        {
            _yaw = _yawCible = yawDeg = yaw;
            _vitesseYaw = 0f;
            _initialise = false;
        }

        /// <summary>
        /// Cadrage intérieur (auberge/forge) : 6,0 m / pitch 36° au
        /// lieu de 15 m / 29°, plancher de collision abaissé. Le choix
        /// de preset extérieur de Dave n'est pas modifié ; en intérieur
        /// les presets sont simplement bornés à la pièce.
        /// </summary>
        public void AppliquerCadrageInterieur()
        {
            cadrageInterieur = true;
            distanceMin = 3.2f;
            distanceMax = 9.5f;
            distanceMinCollisionCamera = 3.4f;
            _distanceCible = 6.0f;
            _pitchCible = 36f;
            _fovCible = 45f;
            _distance = _distanceCible;
            _pitch = _pitchCible;
            _distanceCollision = _distanceCible;
            _vitesseCollision = 0f;
            _initialise = false;
        }

        /// <summary>
        /// Cadrage donjon (Crypte 96×64, Mines) : 11,0 m / pitch 40°
        /// au lieu de 15 m / 29°. Recul horizontal 13,1 -> 8,4 m :
        /// la caméra reste dans la salle au lieu de passer derrière
        /// la cloison de 5 m au sud du joueur, et sa hauteur
        /// (~7,1 m au-dessus du pivot) voit par-dessus les murs de
        /// premier plan. Zoom borné 6-14,5 m, plancher de collision
        /// 4,2 m : l'arène du Veilleur (r 13 m) reste lisible sans
        /// revenir au cadre extérieur. Presets bornés dans
        /// AppliquerPreset, choix extérieur de Dave intact.
        /// </summary>
        public void AppliquerCadrageDonjon()
        {
            cadrageDonjon = true;
            distanceMin = 6f;
            distanceMax = 14.5f;
            distanceMinCollisionCamera = 4.2f;
            _distanceCible = 11f;
            _pitchCible = 40f;
            _fovCible = 45f;
            _distance = _distanceCible;
            _pitch = _pitchCible;
            _distanceCollision = _distanceCible;
            _vitesseCollision = 0f;
            _initialise = false;
        }

        // Choix fait dans les paramètres : transition douce vers la nouvelle vue.
        void SurCameraChangee(int preset)
        {
            if (preset != _preset)
                AppliquerPreset(preset, enregistrer: false);
        }

        void Update()
        {
            var kb = Keyboard.current;
            var ms = Mouse.current;

            if (kb != null)
            {
                // F1/F3 retirés : seule la caméra MMORPG
                // normale (F2) existe (Dave, 2026-12-19).
                if (kb.f2Key.wasPressedThisFrame)
                    AppliquerPreset(ReglagesAubelia.CameraBasse);
                // V n'est plus un cycle camera (audit D-10 : V ouvre
                // les Villages en cartes T4, les deux basculaient
                // ensemble). F1/F2/F3 + Parametres suffisent.

                // Rotation clavier plus lente et lissée en LateUpdate.
                if (kb.qKey.isPressed) _yawCible -= 72f * Time.deltaTime;
                if (kb.eKey.isPressed) _yawCible += 72f * Time.deltaTime;
            }

            if (ms != null)
            {
                float molette = ms.scroll.ReadValue().y;
                if (Mathf.Abs(molette) > 0.01f)
                {
                    float pas = Mathf.Max(1.1f, _distanceCible * 0.13f);
                    _distanceCible = Mathf.Clamp(
                        _distanceCible - Mathf.Sign(molette) * pas,
                        distanceMin, distanceMax);
                }

                if (ms.rightButton.isPressed || ms.middleButton.isPressed)
                {
                    Vector2 delta = ms.delta.ReadValue();
                    // Évite les sauts quand Unity rend une frame lente ou que
                    // la souris produit un pic de delta.
                    delta.x = Mathf.Clamp(delta.x, -55f, 55f);
                    delta.y = Mathf.Clamp(delta.y, -55f, 55f);
                    _yawCible += delta.x * 0.22f;
                    // Souris vers le haut = caméra plus basse / horizon plus
                    // visible, comme un MMORPG classique. Souris vers le bas
                    // = caméra plus haute / vue plus tactique.
                    // En donjon/intérieur, le pitch plancher évite de
                    // redescendre derrière la cloison/mur sud en
                    // inclinant à la souris (même borne que presets).
                    float pitchMin = cadrageInterieur ? 32f
                                   : cadrageDonjon ? 34f : 20f;
                    _pitchCible = Mathf.Clamp(_pitchCible - delta.y * 0.16f,
                                              pitchMin, 55f);
                }
            }

            _yawCible = Mathf.Repeat(_yawCible + 180f, 360f) - 180f;
        }

        void LateUpdate()
        {
            if (!target) return;

            Vector3 pivotCible = target.position;
            if (!_initialise)
            {
                _pivot = pivotCible;
                _vitessePivot = Vector3.zero;
                _yaw = _yawCible;
                _pitch = _pitchCible;
                _distance = _distanceCible;
                _distanceCollision = _distanceCible;
                _vitesseCollision = 0f;
                _yawDegagement = _pitchDegagement = 0f;
                _cibleYawDegagement = _ciblePitchDegagement = 0f;
                _recalerCollision = true;
                _liftRelief = 0f;
                _snapLiftRelief = true;
                _fov = _fovCible;
                _initialise = true;
            }

            float dt = Mathf.Max(Time.deltaTime, 0.0001f);

            // Téléportation (portail, tournée QA, respawn) : le pivot lissé
            // traverserait la ville et la distance de collision mettrait
            // >1 s à sortir du mur d'arrivée (captures 02/10). Au-delà de
            // 6 m d'écart, on recale tout d'un coup, collision comprise.
            if (Vector3.Distance(_pivot, pivotCible) > 6f)
            {
                _pivot = pivotCible;
                _vitessePivot = Vector3.zero;
                _distanceCollision = _distance;
                _vitesseCollision = 0f;
                _yawDegagement = _pitchDegagement = 0f;
                _cibleYawDegagement = _ciblePitchDegagement = 0f;
                _recalerCollision = true;
                _liftRelief = 0f;
                _snapLiftRelief = true;
            }

            // Suivi du joueur : assez ferme pour garder le personnage centré,
            // sans transmettre chaque petit pas au cadre.
            _pivot = Vector3.SmoothDamp(_pivot, pivotCible, ref _vitessePivot,
                                        0.10f, Mathf.Infinity, dt);

            // Angles et distance lissés. SmoothDampAngle gère le passage
            // 179° -> -179° sans faire un tour complet dans l'autre sens.
            _yaw = Mathf.SmoothDampAngle(_yaw, _yawCible, ref _vitesseYaw,
                                         0.075f, Mathf.Infinity, dt);
            _pitch = Amortir(_pitch, _pitchCible, 11f, dt);
            _distance = Amortir(_distance, _distanceCible, 8f, dt);
            _fov = Amortir(_fov, _fovCible, 7f, dt);

            // Collision : dégage latéralement / lève le pitch en offset
            // temporaire avant de rentrer vers le joueur. La rotation
            // rendue vise toujours exactement le pivot (joueur centré),
            // le preset de Dave (_pitch/_yaw/_distance) n'est pas touché.
            float distanceUtilisee = ResoudreCollision(
                dt, out Vector3 directionCamera, out Quaternion rotation);

            // Point essentiel : position et orientation viennent du même pivot
            // et du même angle lissé. Aucune dérive latérale pendant l'orbite.
            Vector3 positionCamera =
                _pivot + directionCamera * distanceUtilisee;
            // Jamais dans le relief : si le terrain à l'aplomb dépasse
            // la caméra (pente derrière le joueur, forêt 02/11), on la
            // relève en douceur au-dessus de la surface au lieu de
            // raccourcir sec ou de traverser la colline. Rotation
            // inchangée (le joueur glisse à peine dans le cadre),
            // résorption lente quand la pente s'éloigne. Snap après
            // téléportation/init pour ne pas photographier la montée.
            float cibleLift = 0f;
            if (eviterObstacles)
            {
                float hTerrain = HauteurTerrain(positionCamera);
                if (!float.IsNegativeInfinity(hTerrain))
                    cibleLift = Mathf.Clamp(
                        hTerrain + 0.65f - positionCamera.y, 0f, 3.5f);
            }
            if (_snapLiftRelief)
            {
                _liftRelief = cibleLift;
                _snapLiftRelief = false;
            }
            else
            {
                _liftRelief = Amortir(_liftRelief, cibleLift,
                    cibleLift > _liftRelief ? 7f : 2.2f, dt);
                if (cibleLift == 0f && _liftRelief < 0.01f)
                    _liftRelief = 0f;
            }
            positionCamera.y += _liftRelief;
            transform.position = positionCamera;
            transform.rotation = rotation;
            AppliquerFonduJoueur(distanceUtilisee, dt);

            // Champs publics gardés à jour pour l'inspecteur / les builders.
            yawDeg = _yaw;
            pitchDeg = _pitch;
            distance = _distance;
            if (_camera != null) _camera.fieldOfView = _fov;
        }

        public void AppliquerPreset(int preset, bool instantane = false,
                                    bool enregistrer = true)
        {
            _preset = Mathf.Clamp(preset, 0, NomsPresets.Length - 1);
            _pitchCible = PitchPresets[_preset];
            _distanceCible = Mathf.Clamp(DistancePresets[_preset],
                                         distanceMin, distanceMax);
            if (cadrageInterieur)
            {
                _pitchCible = Mathf.Clamp(_pitchCible, 32f, 44f);
                _distanceCible = Mathf.Clamp(_distanceCible, 4.5f, 9.5f);
            }
            else if (cadrageDonjon)
            {
                // F1/F2/F3 en donjon : bornés à la salle, jamais le
                // recul extérieur qui repasse derrière les cloisons.
                _pitchCible = Mathf.Clamp(_pitchCible, 34f, 48f);
                _distanceCible = Mathf.Clamp(_distanceCible, 7f, 14.5f);
            }
            _fovCible = FovPresets[_preset];
            _aideJusqua = Time.unscaledTime + 4f;

            // F1/F2/F3/V = choix du joueur : sauvegardé comme dans les
            // paramètres. enregistrer:false quand le changement vient déjà
            // des paramètres ou du démarrage (évite la boucle d'événement).
            if (enregistrer)
                ReglagesAubelia.DefinirPresetCamera(_preset);

            if (instantane)
            {
                _pitch = _pitchCible;
                _distance = _distanceCible;
                _distanceCollision = _distanceCible;
                _vitesseCollision = 0f;
                _fov = _fovCible;
                _yaw = _yawCible = yawDeg;
                _initialise = false;
                if (_camera != null) _camera.fieldOfView = _fov;
            }

            Debug.Log("Caméra Aubelia : " + NomsPresets[_preset] +
                      " (pitch " + _pitchCible.ToString("0") +
                      "°, distance " + _distanceCible.ToString("0.0") +
                      " m, FOV " + _fovCible.ToString("0") +
                      "°). Choix sauvegardé ; Échap = paramètres.");
        }

        // Un collider compte-t-il comme obstacle caméra ? Partagé entre le
        // SphereCast et le contrôle final de chevauchement, pour que les
        // deux appliquent exactement les mêmes filtres.
        bool EstObstacleCamera(Collider col)
        {
            if (col == null || col.isTrigger) return false;
            // Personnages (joueur, monstres, PNJ motorisés) : des sprites,
            // pas des murs. Un monstre/PNJ juste derrière le joueur ne
            // doit pas effondrer la caméra sur le joueur (géant du 02).
            if (col is CharacterController) return false;
            Transform t = col.transform;
            // Ne jamais se cogner sur le joueur, sa cible caméra ou ses
            // enfants (sprite, ombre de contact, etc.).
            if (target != null &&
                (t == target || t.IsChildOf(target) || target.IsChildOf(t)))
                return false;
            Bounds bornes = col.bounds;
            // Les petits décors bas (buissons, haies, souches, rondins,
            // clôtures basses) ne cachent pas le personnage depuis une
            // caméra basse : ils ne tirent pas la caméra vers l'avant
            // (plainte Dave 14 h 45, collision trop forte).
            if (bornes.size.y < 1.15f && bornes.max.y < _pivot.y + 0.20f)
                return false;
            // Élément mince isolé (poteau de panneau, lampadaire, piquet),
            // même haut : passer à côté est préférable à un gros zoom sec
            // (collision trop forte). Un tronc d'arbre (capsule ~0,7 m de
            // large, haute) n'est PAS filtré : capture 10, la caméra
            // finissait dedans — c'est le dégagement qui le contourne.
            if (Mathf.Max(bornes.size.x, bornes.size.z) < 0.32f)
                return false;
            return true;
        }

        // Obstacle « cadre plein » pour le cast large : toit/bâtiment haut
        // et large (04/12 : le rayon central passait entre les toits, le
        // frustum était plein) ou tronc d'arbre, proxy de la canopée qui
        // n'a pas de collider (10 : feuillage plein cadre à gauche).
        // Le terrain/les grandes plaques de sol sont exclus : ils sont
        // partout, les pénaliser rendrait la collision trop forte.
        bool EstObstacleLarge(Collider col)
        {
            if (!EstObstacleCamera(col)) return false;
            Bounds bornes = col.bounds;
            if (bornes.size.x > 28f || bornes.size.z > 28f) return false;
            bool tronc = col is CapsuleCollider &&
                         Mathf.Max(bornes.size.x, bornes.size.z) <= 1.5f &&
                         bornes.size.y >= 2.6f;
            bool hautEtLarge =
                Mathf.Max(bornes.size.x, bornes.size.z) > 3f &&
                bornes.max.y > _pivot.y + 2.5f;
            return tronc || hautEtLarge;
        }

        // Élargi tournée T2 2026-12-15 (forêt 02/03/11, Crypte murs
        // 5 m au premier plan) : ±22°/+20° ne suffisait pas dans
        // l'anneau d'arbres d'une clairière ni pour passer au-dessus
        // d'une cloison de crypte. Le coût par degré du score garde
        // le plus petit écart qui dégage ; les grands offsets ne
        // gagnent que si le cadre est vraiment bouché.
        static readonly float[] YawsDegagement =
            { 0f, -12f, 12f, -24f, 24f, -36f, 36f };
        static readonly float[] PitchsDegagement = { 0f, 12f, 24f };

        // Direction caméra pour un offset de dégagement donné. Le pitch
        // effectif est borné : lever le pitch ne dépasse jamais une vue
        // tactique raisonnable. Le preset du joueur n'est pas modifié,
        // l'offset se résorbe dès que la voie est libre.
        Vector3 DirectionDegagee(float yawOffset, float pitchOffset,
                                 out Quaternion rotation)
        {
            float pitchEff = Mathf.Clamp(_pitch + pitchOffset, 20f, 58f);
            rotation = Quaternion.Euler(pitchEff, _yaw + yawOffset, 0f);
            return rotation * Vector3.back;
        }

        // Distance libre le long d'une direction. Cast central étroit
        // (départ à 0,2 m : à 0,55 m un mur collé au dos du joueur
        // naissait dans la sphère et était manqué) ou cast large filtré
        // toits/feuillage (départ à 1 m : ce qui compte est le cadre
        // près de la caméra, pas le dos du joueur).
        float DistanceLibre(Vector3 direction, float voulue, float rayon,
                            float marge, bool largeSeulement)
        {
            float depart = largeSeulement ? 1.0f : 0.2f;
            float libre = voulue;
            int nombre = Physics.SphereCastNonAlloc(
                _pivot + direction * depart, rayon, direction,
                _touches, Mathf.Max(0f, voulue - depart),
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < nombre; i++)
            {
                bool obstacle = largeSeulement
                    ? EstObstacleLarge(_touches[i].collider)
                    : EstObstacleCamera(_touches[i].collider);
                if (!obstacle) continue;
                float candidate = depart + _touches[i].distance - marge;
                if (candidate < libre) libre = candidate;
            }
            return Mathf.Clamp(libre, 0.6f, voulue);
        }

        // Pénalité « cadre plein » : un toit ou une canopée qui croise le
        // cast large près de l'extrémité caméra (5 derniers mètres)
        // remplit le bord du cadre même si le centre est libre
        // (04 toits, 10 feuillage, 12 pente de bois). Plus loin vers le
        // joueur, c'est du décor de fond normal : aucune pénalité,
        // pour ne pas rendre la collision trop forte en ville/forêt.
        static float PenaliteCadrePlein(float libre, float libreLarge)
        {
            if (libreLarge >= libre - 0.2f) return 0f;
            // Fenetre 6,5 -> 8,5 m (nuit2 iteration2, Crypte 01) : le mur
            // sud (5 m) est a ~9 m du joueur, le cast central passe
            // par-dessus (libre 15 m) pendant que le cast large le touche
            // a ~7 m : a 6,5 m de fenetre il etait classe "decor de fond"
            // et aucun degagement ne levait le pitch, mur plein bas de
            // cadre. 8,5 m le fait penaliser, le candidat pitch +24
            // (camera au-dessus du mur) gagne. Plafond inchange.
            if (libreLarge < libre - 8.5f) return 0f;
            return Mathf.Min(libre - libreLarge, 4f) * 0.55f;
        }


        void AssurerBornesToits()
        {
            if (_bornesToitsPretes || cadrageInterieur) return;
            _bornesToitsPretes = true;
            Vector3 posJoueur = target != null ? target.position
                : transform.position;
            foreach (var r in FindObjectsByType<Renderer>(
                         FindObjectsInactive.Exclude,
                         FindObjectsSortMode.None))
            {
                if (!r.enabled) continue;
                Bounds b = r.bounds;
                if (b.size.x < 4.5f || b.size.z < 3.5f ||
                    b.size.y < 1.2f) continue;
                if (b.size.x > 40f || b.size.z > 40f) continue;
                string n = r.name.ToLowerInvariant();
                bool toit = n.Contains("toit") || n.Contains("roof") ||
                    n.Contains("maison") || n.Contains("house") ||
                    n.Contains("auberge") || n.Contains("forge") ||
                    n.Contains("building") || n.Contains("batiment") ||
                    n.Contains("moulin");
                bool dalleHaute = b.min.y > posJoueur.y + 1.6f;
                if (!toit && !dalleHaute) continue;
                if (n.Contains("terrain") || n.Contains("ground") ||
                    n.Contains("place") || n.Contains("pave") ||
                    n.Contains("chemin") || n.Contains("path") ||
                    n.Contains("eau") || n.Contains("water") ||
                    n.Contains("tree") || n.Contains("arbre") ||
                    n.Contains("bush") || n.Contains("buisson") ||
                    n.Contains("rock") || n.Contains("rocher") ||
                    n.Contains("mountain") || n.Contains("cliff"))
                    continue;
                // Interieur legitime : le joueur est dans le volume.
                Bounds elargie = b;
                elargie.Expand(1f);
                if (elargie.Contains(posJoueur)) continue;
                _bornesToits.Add(b);
                if (_bornesToits.Count >= 300) break;
            }
        }

        float PenaliteToit(Vector3 posCamera)
        {
            if (cadrageInterieur) return 0f;
            AssurerBornesToits();
            float penalite = 0f;
            foreach (var b in _bornesToits)
            {
                Bounds elargie = b;
                elargie.Expand(0.45f);
                if (elargie.Contains(posCamera)) return 12f;
                float d = Mathf.Sqrt(b.SqrDistance(posCamera));
                if (d < 1.2f)
                    penalite = Mathf.Max(penalite, (1.2f - d) * 2f);
            }
            return penalite;
        }

        bool DansToit(Vector3 pos)
        {
            if (cadrageInterieur) return false;
            AssurerBornesToits();
            foreach (var b in _bornesToits)
            {
                Bounds elargie = b;
                elargie.Expand(0.3f);
                if (elargie.Contains(pos)) return true;
            }
            return false;
        }

        // Pénalité canopée (forêt 03 : feuillage noir plein cadre).
        // La canopée n'a aucun collider, seulement la capsule tronc
        // (NatureP1 : hauteur 0,7 x hauteur d'arbre, rayon 0,45 m) :
        // un arbre latéral à 3 m de l'axe caméra échappe au cast
        // large (1,15 m) pendant que sa couronne (rayon ~3-4 m)
        // avale la caméra. Proxy : ellipsoïde de couronne déduit de
        // la capsule (hauteur d'arbre = taille capsule / 0,7,
        // couronne centrée à 0,74 H, rayon 0,36 H borné). Pénalise
        // la position caméra candidate, jamais la distance : le
        // dégagement latéral/pitch déplace la caméra hors couronne
        // avant tout raccourcissement (collision douce, Dave).
        float PenaliteCanopee(Vector3 posCamera)
        {
            float penalite = 0f;
            int n = Physics.OverlapSphereNonAlloc(posCamera, 5f,
                _chevauchements, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var col = _chevauchements[i];
                if (!(col is CapsuleCollider)) continue;
                Bounds b = col.bounds;
                // Tronc d'arbre seulement (même filtre que
                // EstObstacleLarge) : pas les buissons bas.
                if (b.size.y < 2.6f ||
                    Mathf.Max(b.size.x, b.size.z) > 1.5f) continue;
                float hauteurArbre = Mathf.Clamp(b.size.y / 0.7f, 4f, 14f);
                float rayonCouronne = Mathf.Clamp(
                    hauteurArbre * 0.36f, 2.2f, 4.4f);
                float dxz = Vector2.Distance(
                    new Vector2(posCamera.x, posCamera.z),
                    new Vector2(b.center.x, b.center.z));
                float dy = (posCamera.y - (b.min.y + hauteurArbre * 0.74f))
                           / (hauteurArbre * 0.30f);
                float norme = Mathf.Sqrt(
                    (dxz / rayonCouronne) * (dxz / rayonCouronne)
                    + dy * dy);
                if (norme < 1.25f)
                    penalite += (1.25f - norme) * 3.2f;
            }
            return Mathf.Min(penalite, 5f);
        }

        // Hauteur du terrain à l'aplomb d'un point (rayon descendant,
        // TerrainCollider seulement : toits/troncs ignorés, sinon la
        // caméra « monterait » sur chaque arbre). -infini hors
        // terrain (Crypte, intérieurs : aucun lift).
        float HauteurTerrain(Vector3 pos)
        {
            int n = Physics.RaycastNonAlloc(
                pos + Vector3.up * 30f, Vector3.down, _touches, 60f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            float meilleur = float.NegativeInfinity;
            for (int i = 0; i < n; i++)
                if (_touches[i].collider is TerrainCollider &&
                    _touches[i].point.y > meilleur)
                    meilleur = _touches[i].point.y;
            return meilleur;
        }

        // Pénalité relief d'une position caméra candidate : sous la
        // surface ou à ras de pente = cadre plein de terre (02/11).
        // Forte et croissante avec l'enfoncement, pour que le
        // candidat pitch levé / latéral gagne avant le lift final.
        float PenaliteRelief(Vector3 posCamera)
        {
            float h = HauteurTerrain(posCamera);
            if (float.IsNegativeInfinity(h)) return 0f;
            float degagement = posCamera.y - h;
            if (degagement >= 1.2f) return 0f;
            return Mathf.Min((1.2f - degagement) * 2.5f, 8f);
        }

        // Score d'un candidat : franchir le plancher lisible (~4,75 m)
        // vaut très cher, au-delà le gain s'écrase (ne pas lever le
        // pitch de 20° juste pour passer de 11 à 15 m), et chaque degré
        // d'offset coûte — le plus petit écart qui dégage gagne.
        static float ScoreDegagement(float libre, float penalite,
                                     float yawOffset, float pitchOffset,
                                     float plancher)
        {
            float d = Mathf.Min(libre, 11f);
            float valeur = d <= plancher
                ? d * 2.2f
                : plancher * 2.2f + (d - plancher) * 0.55f;
            return valeur - penalite
                   - Mathf.Abs(yawOffset) * 0.085f
                   - pitchOffset * 0.065f;
        }

        // Cherche la direction dégagée : latéral ±11°/±22°, pitch levé
        // +10°/+20°, combinaisons comprises. Hystérésis de côté : on ne
        // flippe pas d'un côté à l'autre pour un gain faible, sinon la
        // caméra oscille en longeant un bâtiment ou une lisière.
        void ChoisirDegagement(float voulue, float rayon, float rayonLarge,
                               float marge, float plancher,
                               float libreBase, float penaliteBase)
        {
            float meilleurScore = ScoreDegagement(
                libreBase, penaliteBase, 0f, 0f, plancher);
            float meilleurYaw = 0f, meilleurPitch = 0f;
            float meilleurLibre = libreBase;
            float scoreMemeCote = meilleurScore;
            float yawMemeCote = 0f, pitchMemeCote = 0f;
            float libreMemeCote = libreBase;
            float signeActuel = Mathf.Sign(_cibleYawDegagement);

            foreach (float pitchOffset in PitchsDegagement)
            {
                float pitchEffOffset =
                    Mathf.Clamp(_pitch + pitchOffset, 20f, 58f) - _pitch;
                foreach (float yawOffset in YawsDegagement)
                {
                    if (yawOffset == 0f && pitchEffOffset < 0.5f) continue;
                    Vector3 dir = DirectionDegagee(
                        yawOffset, pitchOffset, out _);
                    float libre = DistanceLibre(
                        dir, voulue, rayon, marge, false);
                    // Position où la caméra finirait sur ce candidat :
                    // c'est elle qu'on juge (couronne/relief), pas le
                    // rayon seul — un arbre latéral ou une pente
                    // derrière ne croisent pas forcément l'axe.
                    Vector3 posCandidate = _pivot + dir * libre;
                    float penalite = PenaliteCadrePlein(libre, DistanceLibre(
                        dir, voulue, rayonLarge, marge, true))
                        + PenaliteCanopee(posCandidate)
                        + PenaliteRelief(posCandidate)
                        + PenaliteToit(posCandidate);
                    float score = ScoreDegagement(
                        libre, penalite, yawOffset, pitchEffOffset, plancher);
                    bool memeCote = _cibleYawDegagement == 0f ||
                                    yawOffset == 0f ||
                                    Mathf.Sign(yawOffset) == signeActuel;
                    if (score > meilleurScore)
                    {
                        meilleurScore = score;
                        meilleurYaw = yawOffset;
                        meilleurPitch = pitchOffset;
                        meilleurLibre = libre;
                    }
                    if (memeCote && score > scoreMemeCote)
                    {
                        scoreMemeCote = score;
                        yawMemeCote = yawOffset;
                        pitchMemeCote = pitchOffset;
                        libreMemeCote = libre;
                    }
                }
            }

            bool flipDeCote = _cibleYawDegagement != 0f &&
                              meilleurYaw != 0f &&
                              Mathf.Sign(meilleurYaw) != signeActuel;
            if (flipDeCote && meilleurScore < scoreMemeCote + 1.0f)
            {
                _cibleYawDegagement = yawMemeCote;
                _ciblePitchDegagement = pitchMemeCote;
                _libreCibleDegagement = libreMemeCote;
            }
            else
            {
                _cibleYawDegagement = meilleurYaw;
                _ciblePitchDegagement = meilleurPitch;
                _libreCibleDegagement = meilleurLibre;
            }
        }

        // Résolution complète : direction dégagée + distance lissée.
        // Priorité : dégager (latéral/pitch) > plancher lisible >
        // rentrée vers le joueur (dernier recours, sprite fondu).
        float ResoudreCollision(float dt, out Vector3 direction,
                                out Quaternion rotation)
        {
            float voulue = _distance;
            if (!eviterObstacles)
            {
                _distanceCollision = voulue;
                _vitesseCollision = 0f;
                _yawDegagement = _pitchDegagement = 0f;
                _cibleYawDegagement = _ciblePitchDegagement = 0f;
                _recalerCollision = false;
                _liftRelief = 0f;
                direction = DirectionDegagee(0f, 0f, out rotation);
                return voulue;
            }

            // Bornes en code : les scènes déjà construites ont les
            // anciennes valeurs sérialisées (rayon 0,14, plancher 2,4 m)
            // qui donnaient murs traversés puis joueur géant. Aucune
            // reconstruction de scène requise.
            float rayon = Mathf.Clamp(rayonCollisionCamera, 0.30f, 0.40f);
            float rayonLarge = Mathf.Clamp(
                rayonLargeCollisionCamera, 1.0f, 1.4f);
            float marge = Mathf.Clamp(margeCollisionCamera, 0.10f, 0.30f);
            float plancher = Mathf.Min(
                Mathf.Clamp(distanceMinCollisionCamera, 3.2f, 5.0f), voulue);

            Vector3 dirBase = DirectionDegagee(0f, 0f, out _);
            float libreBase = DistanceLibre(
                dirBase, voulue, rayon, marge, false);
            Vector3 posBase = _pivot + dirBase * libreBase;
            float penaliteBase = PenaliteCadrePlein(libreBase, DistanceLibre(
                dirBase, voulue, rayonLarge, marge, true))
                + PenaliteCanopee(posBase)
                + PenaliteRelief(posBase)
                + PenaliteToit(posBase);

            // Dégagement seulement si la voie de base est vraiment
            // gênée : en terrain ouvert, un seul cast large en plus et
            // aucun offset — la caméra de Dave ne bouge pas.
            bool degagementRequis = libreBase < Mathf.Min(voulue, 9.5f) ||
                                    penaliteBase >= 0.35f;
            if (!degagementRequis)
            {
                _cibleYawDegagement = 0f;
                _ciblePitchDegagement = 0f;
                _libreCibleDegagement = libreBase;
            }
            else
            {
                ChoisirDegagement(voulue, rayon, rayonLarge, marge,
                                  plancher, libreBase, penaliteBase);
            }

            // Lissage de l'offset : engagement franc (dégager avant de
            // toucher), résorption lente (sortie douce, pas de retour
            // sec au preset quand on quitte un mur).
            if (_recalerCollision)
            {
                _yawDegagement = _cibleYawDegagement;
                _pitchDegagement = _ciblePitchDegagement;
            }
            else
            {
                bool engage =
                    Mathf.Abs(_cibleYawDegagement) >
                        Mathf.Abs(_yawDegagement) + 0.5f ||
                    _ciblePitchDegagement > _pitchDegagement + 0.5f;
                float vitesse = engage ? 6.5f : 1.9f;
                _yawDegagement = Amortir(
                    _yawDegagement, _cibleYawDegagement, vitesse, dt);
                _pitchDegagement = Amortir(
                    _pitchDegagement, _ciblePitchDegagement, vitesse, dt);
                if (_cibleYawDegagement == 0f &&
                    Mathf.Abs(_yawDegagement) < 0.05f)
                    _yawDegagement = 0f;
                if (_ciblePitchDegagement == 0f &&
                    Mathf.Abs(_pitchDegagement) < 0.05f)
                    _pitchDegagement = 0f;
            }

            direction = DirectionDegagee(
                _yawDegagement, _pitchDegagement, out rotation);
            float libre = DistanceLibre(direction, voulue, rayon, marge, false);
            if (libre >= voulue - 0.001f) libre = voulue;

            // Téléportation/init : poser directement sur la direction
            // dégagée choisie. Sans ce snap, la capture QA (0,9 s de
            // stabilisation) photographiait la transition effondrée.
            if (_recalerCollision)
            {
                // Snap, puis on laisse le contrôle final ci-dessous
                // vérifier quand même le chevauchement (écart nul).
                _distanceCollision = libre;
                _vitesseCollision = 0f;
                _recalerCollision = false;
            }

            float ecart = libre - _distanceCollision;
            if (ecart < -0.02f)
            {
                // Rentrée rapide si gros écart (rotation dans un mur :
                // jamais de frame dedans), adoucie quand un dégagement
                // vers une direction au-dessus du plancher est en cours :
                // l'offset va dégager, inutile d'écraser la caméra sur
                // le joueur entre-temps (géant transitoire du 02).
                bool degagementEnCours = _libreCibleDegagement >= plancher &&
                                         libre < plancher;
                float temps = degagementEnCours ? 0.14f
                            : ecart < -1.2f ? 0.05f : 0.09f;
                float vitesseMax = degagementEnCours ? 10f
                                 : ecart < -1.2f ? 32f : 16f;
                _distanceCollision = Mathf.SmoothDamp(
                    _distanceCollision, libre, ref _vitesseCollision,
                    temps, vitesseMax, dt);
                // Garantie finale : jamais visiblement dans l'obstacle.
                float depassement = degagementEnCours ? 0.6f : 0.35f;
                if (_distanceCollision > libre + depassement)
                {
                    _distanceCollision = libre + depassement;
                    _vitesseCollision = Mathf.Min(_vitesseCollision, 0f);
                }
            }
            else if (ecart > 0.05f +
                     Mathf.Max(0f, toleranceCollisionCamera) * 0.5f)
            {
                // Sortie lente, sans pompage en longeant un décor ; un
                // peu moins lente sous le plancher lisible, où rester
                // collé au joueur est pire qu'une sortie franche.
                bool sousPlancher = _distanceCollision < plancher;
                _distanceCollision = Mathf.SmoothDamp(
                    _distanceCollision, libre, ref _vitesseCollision,
                    sousPlancher ? 0.28f : 0.5f,
                    sousPlancher ? 5f : 3f, dt);
            }
            else
            {
                _vitesseCollision = Amortir(_vitesseCollision, 0f, 8f, dt);
            }

            float distanceUtilisee = Mathf.Clamp(
                _distanceCollision, 0.6f, voulue);

            // Contrôle final « jamais dans un mur » : le SphereCast peut
            // manquer un collider né autour du départ (mur au dos, toit
            // au-dessus). Si la position finale chevauche un vrai
            // obstacle, on recule le long du rayon jusqu'à sortir.
            for (int pas = 0; pas < 16 && distanceUtilisee > 0.7f; pas++)
            {
                Vector3 pos = _pivot + direction * distanceUtilisee;
                int n = Physics.OverlapSphereNonAlloc(pos, rayon * 0.8f,
                    _chevauchements, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore);
                bool bloque = DansToit(pos);
                for (int i = 0; i < n; i++)
                    if (EstObstacleCamera(_chevauchements[i]))
                    { bloque = true; break; }
                if (!bloque) break;
                distanceUtilisee -= 0.4f;
                _distanceCollision = distanceUtilisee;
                _vitesseCollision = Mathf.Min(_vitesseCollision, 0f);
            }
            return Mathf.Max(0.6f, distanceUtilisee);
        }

        // Sprite du joueur fondu quand la caméra est forcée très près
        // (obstacle collé, aucun dégagement possible) : un personnage
        // translucide lisible vaut mieux que le géant pixel plein cadre
        // du point 02. Near-clip relevé en douceur dans le même cas :
        // ce qui est entre la caméra et le joueur (bord de toit collé)
        // se découpe au lieu de boucher le cadre ; le sprite, à
        // distanceUtilisee du pivot, reste devant le near-plane.
        void AppliquerFonduJoueur(float distanceUtilisee, float dt)
        {
            // Fondu plus tot (nuit2 iteration2, foret 11) : a 3,4 m le
            // sprite faisait deja ~60 % du cadre opaque. Debut a 5 m
            // (sous le plancher lisible 4,75 m seulement en collision
            // forcee, jamais au zoom normal >= 7 m), plein fondu a 2 m.
            float alphaCible = Mathf.SmoothStep(0.18f, 1f,
                Mathf.InverseLerp(2.0f, cadrageInterieur ? 3.6f : 5.0f,
                                  distanceUtilisee));
            _alphaJoueur = Amortir(_alphaJoueur, alphaCible,
                                   alphaCible < _alphaJoueur ? 14f : 7f, dt);

            if (_camera != null)
            {
                float nearCible = distanceUtilisee >= 3.5f ? 0.15f
                    : Mathf.Lerp(0.55f, 0.15f,
                        Mathf.InverseLerp(1.0f, 3.5f, distanceUtilisee));
                nearCible = Mathf.Min(nearCible, distanceUtilisee * 0.6f);
                _camera.nearClipPlane = Amortir(
                    _camera.nearClipPlane, nearCible, 10f, dt);
            }

            if (_alphaJoueur > 0.995f && _spritesJoueur == null) return;
            AssurerSpritesJoueur();
            if (_spritesJoueur == null) return;
            for (int i = 0; i < _spritesJoueur.Length; i++)
            {
                if (_spritesJoueur[i] == null) continue;
                // RGB préservé (flash de dégâts de l'animateur), seul
                // l'alpha est piloté par la proximité caméra.
                Color c = _spritesJoueur[i].color;
                c.a = _alphaSpritesJoueur[i] * _alphaJoueur;
                _spritesJoueur[i].color = c;
            }
        }

        void AssurerSpritesJoueur()
        {
            if (target == null) return;
            // Racine joueur : remonter jusqu'à l'animateur sprite (la
            // cible caméra est un enfant « torse », le sprite et
            // l'équipement sont des frères sous la racine).
            Transform racine = target;
            for (Transform t = target; t != null; t = t.parent)
            {
                if (t.GetComponent<DirectionalSpriteAnimator>() != null)
                {
                    racine = t;
                    break;
                }
            }
            if (racine == _racineFondu && _spritesJoueur != null &&
                _spritesJoueur.Length > 0)
                return;
            _racineFondu = racine;
            _spritesJoueur = racine.GetComponentsInChildren<SpriteRenderer>(true);
            _alphaSpritesJoueur = new float[_spritesJoueur.Length];
            for (int i = 0; i < _spritesJoueur.Length; i++)
                _alphaSpritesJoueur[i] = _spritesJoueur[i].color.a;
        }

        void RestaurerFonduJoueur()
        {
            if (_spritesJoueur != null && _alphaSpritesJoueur != null)
            {
                for (int i = 0; i < _spritesJoueur.Length; i++)
                {
                    if (_spritesJoueur[i] == null) continue;
                    Color c = _spritesJoueur[i].color;
                    c.a = _alphaSpritesJoueur[i];
                    _spritesJoueur[i].color = c;
                }
            }
            _alphaJoueur = 1f;
        }

        static float Amortir(float actuel, float cible, float vitesse, float dt)
        {
            float k = 1f - Mathf.Exp(-vitesse * dt);
            return Mathf.Lerp(actuel, cible, k);
        }

        void OnGUI()
        {
            if (!afficherAide || Time.unscaledTime > _aideJusqua) return;

            if (_styleAide == null)
            {
                // Charbon chaud translucide (contraste doux), jamais
                // la bande noire dure vue en QA interface 2026-12-17.
                _fondAide = new Texture2D(1, 1);
                _fondAide.SetPixel(0, 0, new Color(0.23f, 0.19f, 0.15f, 0.62f));
                _fondAide.Apply();
                _styleAide = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    wordWrap = true,
                    padding = new RectOffset(16, 16, 8, 8),
                    normal = new GUIStyleState
                    {
                        textColor = new Color(0.94f, 0.89f, 0.80f),
                        background = _fondAide
                    }
                };
            }

            // Polish Dave 2026-12-17 : bandeau court, une ligne,
            // il ne couvre plus le haut de l'écran sous la boussole.
            string texte = "Caméra " + NomsPresets[_preset] +
                           "  ·  clic droit tourner" +
                           "  ·  molette zoom";
            // Meme echelle que les canvas HUD (1920x1080, match
            // 0,5) : en Game view reduite le bandeau suit l'UI au
            // lieu de rester en pixels fixes. Pose haut-centre,
            // sous la boussole (bas a 72 unites ref) : il ne peut
            // plus chevaucher la barre d'action (haut a 134), le
            // toast quetes (146-198) ni le dialogue PNJ en bas
            // (QA interface 2026-12-17, ancien rect bas fixe
            // Screen.height-196 sur 980 px de large).
            float echelle = Mathf.Clamp(Mathf.Sqrt(
                (Screen.width / 1920f) * (Screen.height / 1080f)),
                0.6f, 1.15f);
            _styleAide.fontSize =
                Mathf.Max(12, Mathf.RoundToInt(14f * echelle));
            float largeur = Mathf.Min(Screen.width - 32f, 660f * echelle);
            float hauteur = _styleAide.CalcHeight(
                new GUIContent(texte), largeur);
            var rect = new Rect((Screen.width - largeur) * 0.5f,
                                84f * echelle, largeur, hauteur);
            GUI.Label(rect, texte, _styleAide);
        }
    }
}
