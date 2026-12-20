using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aubelia.Personnage;
using Aubelia.UI; // palette unique AubeliaPalette (fusion 2026-12-15)

// ============================================================================
// Aubelia — scène Corepunk 3D : ORCHESTRATEUR (lumière / ombres / caméra /
// personnages seulement). Aucun design par code : le code place, éclaire et
// intègre les images et modèles existants d'Aubelia.
//
// Menus : Aubelia > Corepunk 3D > ...
// Batch : Unity -batchmode -quit -executeMethod ConstruireSceneCorepunk.Construire
//
// Références de Dave (Corepunk) lues pour ce volet :
//  - place pavée, fontaine/point focal décalé du centre, bâtiments et haies
//    qui cadrent les bords, centre dégagé pour circuler/combattre ;
//  - personnage petit dans un grand espace lisible (~7-9 % de la hauteur
//    d'écran sur les captures, cible ici 9 %, fourchette demandée 8-10 %) ;
//  - soleil chaud, ombres douces portées (jamais de tas noir), brume
//    bleutée qui mange les bords, vignettage léger, couleurs saturées mais
//    contraste doux Aubelia (crème/charbon chaud, jamais noir/blanc durs).
//
// ----------------------------------------------------------------------------
// CONTRAT D'INTÉGRATION — builders bâtiments / nature (autres volets)
// L'orchestrateur ne référence AUCUN builder en dur : il les découvre par
// réflexion, pour que chaque volet puisse livrer indépendamment.
//
// Noms publics attendus (classe statique, n'importe quel namespace) :
//   Bâtiments : ConstruireBatimentsCorepunk  (repli : BatimentsCorepunkBuilder,
//               ConstruireVilleCorepunk, VilleCorepunkBuilder)
//   Nature    : ConstruireNatureCorepunk     (repli : NatureCorepunkBuilder,
//               ConstruireVegetationCorepunk, VegetationCorepunkBuilder)
// Méthode publique statique attendue, par ordre de préférence :
//   Construire(Transform parent)  |  Batir(Transform)  |  Build(Transform)
//   Construire()                  |  Batir()           |  Build()
// Retour : void ou GameObject (reparenté sous la racine du volet si besoin).
// Repli générique : toute classe statique dont le nom contient Batiment/Ville
// (resp. Nature/Vegetation/Arbre/Foret) ET Corepunk, avec une des méthodes
// ci-dessus. Chaque catégorie est appelée AU PLUS UNE fois (premier succès).
//
// Ce que les builders doivent respecter :
//   - NE PAS créer de nouvelle scène, de caméra, de soleil ni de Volume :
//     l'orchestrateur s'en charge (les doublons caméra/soleil sont désactivés
//     et signalés dans la console) ;
//   - origine (0,0,0) = centre de la place, centre dégagé (rayon ~9 m) :
//     la fontaine existante va à PositionFontaine (-4.5,0,3), le joueur
//     apparaît à PositionSpawnJoueur (0.5,0,-4.5). Le sol peut être en relief
//     (terrain nature ~1,15 m dans la clairière) : l'orchestrateur ancre
//     fontaine et personnages au sol par raycast après les builders, à
//     condition que le sol ait un collider (TerrainCollider/BoxCollider) ;
//   - si un builder pose déjà un objet dont le nom contient « Fontaine »,
//     l'orchestrateur ne rajoute pas la fontaine existante (anti-doublon).
// Si un builder est absent, la scène se construit quand même (lumière,
// caméra, personnages, fontaine, sol de secours en image existante) et la
// console nomme précisément le builder manquant.
// ----------------------------------------------------------------------------
public static class ConstruireSceneCorepunk
{
    // --- Réglages publics (intégration / tests Dave) ---
    public const string CheminScene = "Assets/Scenes/Corepunk3D.unity";
    public const float FovDefaut = 35f;          // preset F1 Corepunk iso
    public const float PitchDeg = 50f;           // preset F1 Corepunk iso
    public const float FractionEcranCible = 0.09f; // personnage = 9 % de l'écran
    // Preset de démarrage demandé par Dave le 2026-12-15 : caméra plus basse,
    // style MMORPG classique. F1/F3 restent disponibles en Play pour comparer.
    public const float FovMmorpgBasse = 45f; // cadrage spawn 2026-12-15 (fontaine entière)
    public const float PitchMmorpgBasse = 29f;
    public const float DistanceMmorpgBasse = 15f; // idem, pitch 29° inchangé
    public const float HauteurJoueur = 1.8f;     // adulte, ancre aubergiste
    public static readonly Vector3 PositionFontaine = new Vector3(-4.5f, 0f, 3f);
    // Bord sud-est de la place face à la fontaine (avant 2.5,-6.5 :
    // jet coupé en haut du cadre au spawn, Play 2026-12-15 19 h 10).
    public static readonly Vector3 PositionSpawnJoueur = new Vector3(0.5f, 0f, -4.5f);

    const string DossierUrp = "Assets/Aubelia/Corepunk3D/URP";
    const string DossierMateriaux = "Assets/Aubelia/Corepunk3D/Materiaux";
    const string Perso = "Assets/Aubelia/Personnage/Resources/AubeliaPerso/";

    // Brume de fin de journée : bleu-violet crépusculaire ASSOMBRI. L'ancien
    // (0.66, 0.70, 0.80) peignait un fond gris clair qui lavait la scène et
    // relevait la valeur moyenne ; la référence a un arrière-plan sombre
    // contre lequel les fenêtres/lampes chaudes ressortent.
    static readonly Color CouleurBrume = new Color(0.43f, 0.45f, 0.54f);
    static readonly Color CouleurOmbreContact = new Color(0.16f, 0.12f, 0.09f, 0.32f);

    /// <summary>
    /// Distance caméra pour qu'un personnage vertical de <paramref name="hauteur"/>
    /// occupe <paramref name="fraction"/> de la hauteur d'écran.
    /// Le sprite reste debout à la verticale : sa hauteur projetée perpendiculaire
    /// à l'axe de visée vaut hauteur*cos(pitch). FOV 35 / pitch 50 / 9 % -> ~20,4 m.
    /// </summary>
    public static float DistanceCameraPourFraction(float fov, float pitchDeg,
                                                   float fraction, float hauteur = HauteurJoueur)
    {
        float projetee = hauteur * Mathf.Cos(pitchDeg * Mathf.Deg2Rad);
        return projetee / (2f * fraction * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad));
    }

    // ========================================================================
    // Menus
    // ========================================================================
    [MenuItem("Aubelia/Corepunk 3D/Construire la scène complète (bâtiments + nature + lumière)")]
    public static void Construire() { ConstruireScene(avecBuilders: true); }

    [MenuItem("Aubelia/Corepunk 3D/Construire sans bâtiments/nature (lumière, caméra, personnages)")]
    public static void ConstruireSansBuilders() { ConstruireScene(avecBuilders: false); }

    [MenuItem("Aubelia/Corepunk 3D/Tester caméra FOV 32 (pitch 50, personnage 9 %)")]
    public static void TesterFov32() { AppliquerFov(32f); }

    [MenuItem("Aubelia/Corepunk 3D/Tester caméra FOV 35 (pitch 50, personnage 9 %)")]
    public static void TesterFov35() { AppliquerFov(35f); }

    [MenuItem("Aubelia/Corepunk 3D/Tester caméra FOV 38 (pitch 50, personnage 9 %)")]
    public static void TesterFov38() { AppliquerFov(38f); }

    [MenuItem("Aubelia/Corepunk 3D/Tester caméra MMORPG basse (F2, pitch 29)")]
    public static void TesterCameraBasse()
    { AppliquerPresetCamera(1, PitchMmorpgBasse, DistanceMmorpgBasse, FovMmorpgBasse); }

    [MenuItem("Aubelia/Corepunk 3D/Tester caméra intermédiaire (F3, pitch 38)")]
    public static void TesterCameraIntermediaire()
    { AppliquerPresetCamera(2, 38f, 16.5f, 39f); }

    // ========================================================================
    // Construction
    // ========================================================================
    static void ConstruireScene(bool avecBuilders)
    {
        // Garde placements Dave* (passe totale 2026-12-16) : NewScene +
        // SaveScene écraserait les placements manuels Dave* de la scène
        // cible. Même règle que OutilsPoseT1.GardeRebuildScene, en
        // autonome ici pour ne pas coupler Corepunk à PortComplet.
        if (File.Exists(CheminScene) &&
            File.ReadAllText(CheminScene).IndexOf("m_Name: Dave",
                StringComparison.OrdinalIgnoreCase) >= 0)
        {
            string export = "Assets/Aubelia/PortComplet/Monde/" +
                "PlacementsDave/Corepunk3D-placements-dave.prefab";
            bool exportAJour = File.Exists(export) &&
                File.GetLastWriteTimeUtc(export) >=
                File.GetLastWriteTimeUtc(CheminScene);
            if (!exportAJour)
            {
                Debug.LogError("[Garde Dave*] REBUILD REFUSÉ : " +
                    CheminScene + " contient des placement(s) Dave*. " +
                    "Ouvrir la scène, menu Aubelia > Placements Dave > " +
                    "Exporter, relancer, puis réimporter.");
                return;
            }
        }
        if (!Application.isBatchMode)
        {
            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty && !EditorUtility.DisplayDialog(
                    "Scène Corepunk 3D",
                    "La scène actuelle a des changements non sauvegardés.\n" +
                    "Construire la scène Corepunk va la remplacer (nouvelle scène).",
                    "Continuer", "Annuler"))
                return;
        }

        _avertiSolSansCollider = false;
        AssurerUrp();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        EnvironnementEtLumiere(out var soleil, out var remplissage);

        var racineBatiments = Racine("Corepunk3D — Bâtiments (builder externe)");
        var racineNature = Racine("Corepunk3D — Nature (builder externe)");
        var racinePersos = Racine("Corepunk3D — Personnages (sprites Aubelia existants)");

        bool batimentsOk = false, natureOk = false;
        if (avecBuilders)
        {
            batimentsOk = AppelerBuilder("bâtiments",
                new[] { "ConstruireBatimentsCorepunk", "BatimentsCorepunkBuilder",
                        "ConstruireVilleCorepunk", "VilleCorepunkBuilder" },
                new[] { "Batiment", "Ville", "Maison", "Architecture" },
                racineBatiments.transform);
            natureOk = AppelerBuilder("nature",
                new[] { "ConstruireNatureCorepunk", "NatureCorepunkBuilder",
                        "ConstruireVegetationCorepunk", "VegetationCorepunkBuilder" },
                new[] { "Nature", "Vegetation", "Arbre", "Foret" },
                racineNature.transform);
            DesactiverDoublons(soleil, remplissage);
        }
        else
        {
            Debug.Log("Corepunk3D : construction SANS builders bâtiments/nature " +
                      "(test lumière/caméra/personnages seulement).");
        }

        if (!batimentsOk && !natureOk) SolDeSecours();

        Physics.SyncTransforms(); // raycasts d'ancrage au sol à jour
        PoserFontaine();
        var joueur = PoserPersonnages(racinePersos.transform);
        PoserCameraEtPost(joueur);

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, CheminScene);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log("Aubelia Corepunk3D : scène construite -> " + CheminScene +
                  " | caméra de démarrage MMORPG basse : FOV " + FovMmorpgBasse +
                  "°, pitch " + PitchMmorpgBasse + "°, distance " +
                  DistanceMmorpgBasse.ToString("0.0") + " m" +
                  " | bâtiments : " + (batimentsOk ? "builder appelé" : "ABSENT (voir avertissement)") +
                  " | nature : " + (natureOk ? "builder appelé" : "ABSENT (voir avertissement)") +
                  " | Play = WASD/flèches, molette = zoom, glisser bouton droit = tourner/incliner, " +
                  "Q/E = rotation, F1 iso / F2 basse / F3 intermédiaire / V = comparer, F9 = capture.");
    }

    static GameObject Racine(string nom)
    {
        var go = new GameObject(nom);
        go.transform.position = Vector3.zero;
        return go;
    }

    // --- URP : réutilise l'asset ville existant s'il est là, sinon crée le sien.
    static void AssurerUrp()
    {
        var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
            "Assets/Aubelia/URP/AubeliaURP.asset");
        if (urp == null)
        {
            Directory.CreateDirectory(DossierUrp);
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(
                DossierUrp + "/CorepunkRenderer.asset");
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, DossierUrp + "/CorepunkRenderer.asset");
            }
            urp = UniversalRenderPipelineAsset.Create(renderer);
            urp.shadowDistance = 90f;
            urp.shadowCascadeCount = 4;
            // Cascades resserrées près de la caméra : ombres longues nettes et
            // douces sur la place (le sujet), pas étalées sur 90 m uniformes.
            urp.cascade4Split = new Vector3(0.07f, 0.20f, 0.45f);
            urp.mainLightShadowmapResolution = 4096;
            ActiverOmbresDouces(urp); // supportsSoftShadows est en lecture seule (URP 17)
            urp.supportsHDR = true;
            urp.msaaSampleCount = 4;
            urp.colorGradingMode = ColorGradingMode.HighDynamicRange;
            urp.supportsCameraDepthTexture = true; // fondu de profondeur de l'eau (fontaine)
            AssetDatabase.CreateAsset(urp, DossierUrp + "/CorepunkURP.asset");
            Debug.Log("Corepunk3D : asset URP créé (" + DossierUrp + "/CorepunkURP.asset).");
        }
        else
        {
            // Asset partagé avec la ville : on ne relève que les planchers utiles
            // à la scène Corepunk (ombres lointaines/douces, profondeur pour l'eau).
            if (urp.shadowDistance < 90f) urp.shadowDistance = 90f;
            if (urp.shadowCascadeCount < 4) urp.shadowCascadeCount = 4;
            urp.cascade4Split = new Vector3(0.07f, 0.20f, 0.45f);
            if (urp.mainLightShadowmapResolution < 4096)
                urp.mainLightShadowmapResolution = 4096;
            ActiverOmbresDouces(urp); // supportsSoftShadows est en lecture seule (URP 17)
            urp.supportsCameraDepthTexture = true;
            EditorUtility.SetDirty(urp);
            Debug.Log("Corepunk3D : asset URP existant réutilisé (Assets/Aubelia/URP/AubeliaURP.asset).");
        }
        GraphicsSettings.defaultRenderPipeline = urp;
        QualitySettings.renderPipeline = urp;
    }


    // Unity 6000 / URP 17 : UniversalRenderPipelineAsset.supportsSoftShadows
    // n'a pas de setter public (CS0200). On écrit le champ sérialisé de
    // l'asset, exactement comme le fait l'Inspector (Shadows > Soft Shadows).
    static void ActiverOmbresDouces(UniversalRenderPipelineAsset urp)
    {
        var so = new SerializedObject(urp);
        var actif = so.FindProperty("m_SoftShadowsSupported");
        if (actif != null) actif.boolValue = true;
        var qualite = so.FindProperty("m_SoftShadowQuality");
        // High : pénombre large des ombres longues de fin de journée
        // (Medium laissait des bords durs « toy » sur la place).
        if (qualite != null && qualite.enumValueIndex < (int)SoftShadowQuality.High)
            qualite.enumValueIndex = (int)SoftShadowQuality.High;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(urp);
    }

    // --- Soleil chaud bas + ambiante contenue + brume crépusculaire.
    // Diagnostic planche 2026-12-15 18 h 52 (mesuré HSV sur les vignettes) :
    // Play valeur moy. 0,616 / saturation 0,429 contre référence Dave
    // 0,341 / 0,500. Le défaut n'est PAS un excès de saturation (déjà sous
    // la référence) : c'est la valeur presque double et le ratio
    // ambiante/soleil trop plat (ambiante ~0,5 + remplissage 0,32 contre
    // soleil 1,48) qui donnent le rendu « bright/toy » sans modelé.
    // Correctif : ambiante et remplissage coupés ~de moitié, soleil un peu
    // renforcé, plus chaud et plus bas (ombres longues diagonales),
    // exposition baissée en post — le contraste vient du ratio de lumière,
    // pas d'un contraste post dur. Cible bande verrouillée : valeur
    // 0,30-0,50, saturation 0,43-0,55 sur la place.
    static void EnvironnementEtLumiere(out Light soleil, out Light remplissage)
    {
        RenderSettings.ambientMode = AmbientMode.Trilight;
        // Ciel crépusculaire froid et bas : les faces à l'ombre tirent vers
        // le bleu-violet de la référence au lieu d'être lavées crème.
        RenderSettings.ambientSkyColor = new Color(0.42f, 0.48f, 0.58f) * 0.62f;
        RenderSettings.ambientEquatorColor = AubeliaPalette.Creme * 0.20f;
        // Charbon chaud bas : ombres profondes mais lisibles, jamais noires.
        // Relevé (0,15 -> 0,21) : l'ombre portée du premier plan droit
        // était quasi noire en Play 19 h 10 (contraste doux, jamais tas noir).
        RenderSettings.ambientGroundColor = new Color(0.21f, 0.18f, 0.14f);
        RenderSettings.skybox = null;
        // Reflets d'environnement contenus : pas de voile clair sur les toits.
        RenderSettings.reflectionIntensity = 0.45f;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = CouleurBrume;
        // Caméra basse à ~13,5 m : la place (13-25 m) reste nette, les
        // maisons du fond et les bords entrent dans la brume dès ~32 m,
        // fondus à 88 m — profondeur en couches comme la référence
        // (avant : 45-110 m, aucun effet visible sur la scène).
        RenderSettings.fogStartDistance = 32f;
        RenderSettings.fogEndDistance = 88f;

        var goSoleil = new GameObject("Soleil chaud (Corepunk)");
        soleil = goSoleil.AddComponent<Light>();
        soleil.type = LightType.Directional;
        soleil.color = new Color(1f, 0.85f, 0.66f); // doré fin de journée, contenu
        soleil.intensity = 1.95f;   // renforcé RELATIVEMENT à l'ambiante coupée
        soleil.shadows = LightShadows.Soft;
        soleil.shadowStrength = 0.62f; // ombres longues lisibles mais douces (avant 0,80 : premier plan noir)
        soleil.shadowBias = 0.02f;
        soleil.shadowNormalBias = 0.35f; // soleil bas : anti-acné sans décoller les contacts
        // Pitch 42 -> 34° : ombres ~40 % plus longues (1,48 x hauteur),
        // diagonales en caméra basse, sans que les maisons noient la place.
        goSoleil.transform.rotation = Quaternion.Euler(34f, -42f, 0f);
        RenderSettings.sun = soleil;

        // Remplissage ciel sans ombre, divisé par deux : juste assez pour
        // que le côté ombre reste bleu-violet lisible, sans aplatir le modelé.
        var goFill = new GameObject("Remplissage ciel bleuté (sans ombre)");
        remplissage = goFill.AddComponent<Light>();
        remplissage.type = LightType.Directional;
        remplissage.color = new Color(0.50f, 0.58f, 0.85f);
        remplissage.intensity = 0.20f; // débouche les ombres du premier plan
        remplissage.shadows = LightShadows.None;
        goFill.transform.rotation = Quaternion.Euler(35f, 140f, 0f);
    }

    // ========================================================================
    // Builders externes par réflexion (voir contrat en en-tête)
    // ========================================================================
    static bool AppelerBuilder(string categorie, string[] nomsExacts,
                               string[] motsClesRepli, Transform parent)
    {
        var types = TousLesTypes();
        Type choisi = null;
        foreach (var nom in nomsExacts)
        {
            choisi = types.Find(t => t.Name == nom && EstBuilderAppelable(t));
            if (choisi != null) break;
        }
        if (choisi == null)
        {
            choisi = types.Find(t =>
                t.Name.IndexOf("Corepunk", StringComparison.OrdinalIgnoreCase) >= 0 &&
                t != typeof(ConstruireSceneCorepunk) &&
                Array.Exists(motsClesRepli,
                    m => t.Name.IndexOf(m, StringComparison.OrdinalIgnoreCase) >= 0) &&
                EstBuilderAppelable(t));
            if (choisi != null)
                Debug.Log("Corepunk3D : builder " + categorie + " trouvé par repli : " +
                          choisi.FullName + " (nom hors contrat, à aligner sur " +
                          nomsExacts[0] + ").");
        }
        if (choisi == null)
        {
            Debug.LogWarning("Corepunk3D : builder " + categorie + " INTROUVABLE. " +
                "Attendu : classe statique " + nomsExacts[0] +
                " avec méthode publique statique Construire(Transform) ou Construire(). " +
                "La scène est construite sans ce volet.");
            return false;
        }

        var methode = TrouverMethode(choisi);
        int avant = UnityEngine.Object.FindObjectsByType<GameObject>(
            FindObjectsSortMode.None).Length;
        try
        {
            object retour = methode.GetParameters().Length == 1
                ? methode.Invoke(null, new object[] { parent })
                : methode.Invoke(null, null);
            if (retour is GameObject go && go.transform.parent == null)
                go.transform.SetParent(parent, true);
            int apres = UnityEngine.Object.FindObjectsByType<GameObject>(
                FindObjectsSortMode.None).Length;
            Debug.Log("Corepunk3D : builder " + categorie + " appelé : " +
                      choisi.FullName + "." + methode.Name +
                      " (+" + (apres - avant) + " objets).");
            return true;
        }
        catch (Exception e)
        {
            var cause = (e as TargetInvocationException)?.InnerException ?? e;
            Debug.LogError("Corepunk3D : builder " + categorie + " " + choisi.FullName +
                           "." + methode.Name + " a échoué : " + cause +
                           " — scène construite sans la suite de ce volet " +
                           "(objets déjà posés conservés, pas de second appel).");
            return false;
        }
    }

    static List<Type> TousLesTypes()
    {
        var liste = new List<Type>();
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            try { liste.AddRange(asm.GetTypes()); }
            catch (ReflectionTypeLoadException e)
            {
                foreach (var t in e.Types) if (t != null) liste.Add(t);
            }
            catch { /* assembly illisible : on continue sans elle */ }
        }
        return liste;
    }

    static bool EstBuilderAppelable(Type t)
    {
        return t.IsClass && t.IsAbstract && t.IsSealed // classe statique
               && !t.IsGenericTypeDefinition
               && TrouverMethode(t) != null;
    }

    static MethodInfo TrouverMethode(Type t)
    {
        string[] noms = { "Construire", "Batir", "Build", "Installer", "Creer" };
        // Préférence : signature (Transform parent), puis sans paramètre.
        foreach (var nom in noms)
        {
            var m = t.GetMethod(nom, BindingFlags.Public | BindingFlags.Static,
                                null, new[] { typeof(Transform) }, null);
            if (m != null && RetourAcceptable(m)) return m;
        }
        foreach (var nom in noms)
        {
            var m = t.GetMethod(nom, BindingFlags.Public | BindingFlags.Static,
                                null, Type.EmptyTypes, null);
            if (m != null && RetourAcceptable(m)) return m;
        }
        return null;
    }

    static bool RetourAcceptable(MethodInfo m)
    {
        return m.ReturnType == typeof(void) || m.ReturnType == typeof(GameObject);
    }

    // Un builder qui aurait quand même posé sa caméra/son soleil : on garde
    // ceux de l'orchestrateur, on désactive les doublons en les nommant.
    static void DesactiverDoublons(Light soleil, Light remplissage)
    {
        foreach (var cam in UnityEngine.Object.FindObjectsByType<Camera>(
                     FindObjectsSortMode.None))
        {
            if (cam.CompareTag("MainCamera"))
            {
                Debug.LogWarning("Corepunk3D : caméra doublon d'un builder désactivée : " +
                                 cam.gameObject.name + " (la caméra Corepunk fait foi).");
                cam.tag = "Untagged";
                cam.enabled = false;
            }
        }
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(
                     FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional && l != soleil && l != remplissage)
            {
                Debug.LogWarning("Corepunk3D : soleil doublon d'un builder désactivé : " +
                                 l.gameObject.name + " (un seul soleil chaud Corepunk).");
                l.enabled = false;
            }
        }
    }

    // ========================================================================
    // Sol de secours (builders absents) : image existante, jamais un placeholder
    // dessiné par code. Remplacé dès qu'un builder pose son vrai sol.
    // ========================================================================
    static void SolDeSecours()
    {
        var sol = GameObject.CreatePrimitive(PrimitiveType.Plane);
        sol.name = "Sol de secours (image sol_ville existante — builders absents)";
        // Collider conservé : l'ancrage au sol par raycast s'appuie dessus.
        sol.transform.localScale = new Vector3(9f, 1f, 9f); // 90 x 90 m
        var r = sol.GetComponent<MeshRenderer>();
        r.sharedMaterial = MateriauImage("SolSecoursCorepunk",
            "Assets/Aubelia/Textures/sol_ville.png", alphaClip: false);
        r.receiveShadows = true;
        r.shadowCastingMode = ShadowCastingMode.Off;
        Debug.LogWarning("Corepunk3D : aucun builder n'a posé de sol — sol de secours " +
                         "en image existante (sol_ville.png) pour tester lumière/caméra. " +
                         "À remplacer par le sol des builders bâtiments/nature.");
    }

    static Material MateriauImage(string nom, string cheminTex, bool alphaClip)
    {
        Directory.CreateDirectory(DossierMateriaux);
        string chemin = DossierMateriaux + "/" + nom + ".mat";
        AssetDatabase.DeleteAsset(chemin);
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(cheminTex);
        if (tex == null) Debug.LogWarning("Corepunk3D : texture manquante " + cheminTex);
        m.SetTexture("_BaseMap", tex);
        m.SetFloat("_Smoothness", 0.05f);
        m.SetFloat("_Cull", 0f);
        if (alphaClip)
        {
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.35f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Surface", 0f);
        }
        AssetDatabase.CreateAsset(m, chemin);
        return m;
    }

    // Hauteur du sol à (x,z) : plus haut impact orienté vers le haut sous 5 m
    // (terrain en relief, dalle de place…), en ignorant toits/canopées hauts.
    // Sans collider de sol, repli y = 0 avec avertissement unique.
    static bool _avertiSolSansCollider;
    static float HauteurSolA(float x, float z)
    {
        var hits = Physics.RaycastAll(new Vector3(x, 30f, z), Vector3.down, 60f);
        float meilleur = float.NegativeInfinity;
        foreach (var h in hits)
            if (h.normal.y > 0.6f && h.point.y < 5f && h.point.y > meilleur)
                meilleur = h.point.y;
        if (meilleur == float.NegativeInfinity)
        {
            if (!_avertiSolSansCollider)
            {
                _avertiSolSansCollider = true;
                Debug.LogWarning("Corepunk3D : aucun collider de sol sous les " +
                    "personnages/fontaine — ancrage à y=0. Si le sol visuel est en " +
                    "relief, ils seront enterrés/flottants : le builder sol doit " +
                    "poser un collider (TerrainCollider/BoxCollider).");
            }
            return 0f;
        }
        return meilleur;
    }

    // ========================================================================
    // Fontaine existante (réaliste 3D + eau réactive) par réflexion, repli image
    // ========================================================================
    static void PoserFontaine()
    {
        foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(
                     FindObjectsSortMode.None))
        {
            if (go.name.IndexOf("Fontaine", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Debug.Log("Corepunk3D : fontaine déjà posée par un builder (" + go.name +
                          "), fontaine existante non rajoutée.");
                return;
            }
        }
        var position = new Vector3(PositionFontaine.x,
            HauteurSolA(PositionFontaine.x, PositionFontaine.z), PositionFontaine.z);
        var type = TousLesTypes().Find(t => t.Name == "ConstruireFontaine");
        var methode = type?.GetMethod("Construire",
            BindingFlags.Public | BindingFlags.Static,
            null, new[] { typeof(Vector3) }, null);
        if (methode != null)
        {
            try
            {
                var f = methode.Invoke(null, new object[] { position }) as GameObject;
                if (f != null)
                {
                    Debug.Log("Corepunk3D : fontaine existante posée à " + position +
                              " (ConstruireFontaine.Construire, eau réactive + collisions).");
                    return;
                }
            }
            catch (Exception e)
            {
                var cause = (e as TargetInvocationException)?.InnerException ?? e;
                Debug.LogWarning("Corepunk3D : ConstruireFontaine.Construire a échoué (" +
                                 cause.Message + "), repli sur l'image fontaine existante.");
            }
        }
        // Repli : image fontaine existante, quad vertical planté au sol.
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "Fontaine (image existante — repli, modèle 3D indisponible)";
        UnityEngine.Object.DestroyImmediate(quad.GetComponent<Collider>());
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(
            "Assets/Aubelia/Textures/fontaine.png");
        float ratio = tex ? (float)tex.width / tex.height : 1f;
        quad.transform.position = position + Vector3.up * 2.5f;
        quad.transform.localScale = new Vector3(5f * ratio, 5f, 1f);
        var r = quad.GetComponent<MeshRenderer>();
        r.sharedMaterial = MateriauImage("FontaineRepliCorepunk",
            "Assets/Aubelia/Textures/fontaine.png", alphaClip: true);
        r.shadowCastingMode = ShadowCastingMode.On;
        r.receiveShadows = true;
        quad.AddComponent<BillboardVertical>();
    }

    // ========================================================================
    // Personnages : sprites Aubelia existants, pieds ancrés à y = 0.
    //
    // DÉFAUT AMONT CONNU (hors de ce volet, fichier interdit ici) :
    // DirectionalSpriteAnimator exige Init(dossier, hauteur) au runtime —
    // son drapeau _ready n'est pas sérialisé, donc un personnage animé posé
    // en éditeur resterait invisible en Play, et PlayerController verrouillerait
    // l'attaque (PlayAttack jamais terminé). En attendant le correctif amont
    // (Init dans Awake à partir des champs sérialisés folder/heightUnits),
    // les personnages sont posés en SpriteRenderer statiques ancrés +
    // BillboardVertical (yaw seulement, jamais penchés/déformés) et le joueur
    // bouge avec JoueurAubelia (WASD), comme la place de la fontaine actuelle.
    // Pas d'animation de marche ni de physique/collision dans cette scène
    // tant que ce correctif n'est pas fait — voir rapport d'intégration.
    // ========================================================================
    static GameObject PoserPersonnages(Transform parent)
    {
        // Joueur de dos (caméra au sud, regard vers le nord de la place).
        var joueur = PoserSprite(parent, "Joueur (sprite Aubelia existant)",
            Perso + "joueur/idle_dos.png", PositionSpawnJoueur,
            hauteur: HauteurJoueur, corpsPx: 127f);
        joueur.AddComponent<JoueurAubelia>().vitesse = 5f;

        // Aubergiste = ancre de style, même échelle adulte, près de la fontaine.
        var aubergiste = PoserSprite(parent, "Aubergiste (ancre de style)",
            Perso + "aubergiste/idle_face.png", new Vector3(-8.5f, 0f, 6.5f),
            hauteur: 1.75f, corpsPx: 130f);
        Etiquette(aubergiste.transform, "Aubergiste", 1.75f);

        // Slime/gobelin de démo RETIRÉS de la ville (2026-12-15 soir) :
        // ils trônaient dans le cadre du spawn sans logique (les vrais
        // packs vivent dans les Abords via BootstrapT1Combat, quêtes
        // q03/q04). La place reste aux PNJ et au marché, comme la cible.
        return joueur;
    }

    // Racine aux pieds (y=0) + sprite enfant décalé pour que le bas réel du
    // corps touche le sol : canvas 256 px, PPU 128, pivot bas, corps de
    // corpsPx pixels dont les pieds sont à 4 px du bas du canvas (mesuré
    // sur les idle existants joueur/aubergiste/slime/gobelin).
    static GameObject PoserSprite(Transform parent, string nom, string cheminSprite,
                                  Vector3 pos, float hauteur, float corpsPx)
    {
        var racine = new GameObject(nom);
        racine.transform.SetParent(parent, false);
        // Pieds ancrés au sol réel (terrain en relief possible), pas à y=0.
        racine.transform.position =
            new Vector3(pos.x, HauteurSolA(pos.x, pos.z), pos.z);
        racine.AddComponent<BillboardVertical>(); // debout, yaw caméra seulement

        float echelle = hauteur * 128f / corpsPx;
        var enfant = new GameObject("Sprite");
        enfant.transform.SetParent(racine.transform, false);
        enfant.transform.localScale = Vector3.one * echelle;
        enfant.transform.localPosition = new Vector3(0f, -(4f / 128f) * echelle, 0f);
        var sr = enfant.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(cheminSprite);
        if (sr.sprite == null)
            Debug.LogWarning("Corepunk3D : sprite manquant " + cheminSprite +
                             " (" + nom + " invisible tant qu'il n'est pas importé en Sprite).");
        // Même ordre que DirectionalSpriteAnimator : après les sols
        // transparents (-20), sinon le disque de place se redessine
        // par-dessus les personnages derrière son centre.
        sr.sortingOrder = 10;
        sr.shadowCastingMode = ShadowCastingMode.Off; // sinon ombre rectangulaire du quad
        sr.receiveShadows = false;

        OmbreDeContact(racine.transform, hauteur);
        return racine;
    }

    static void OmbreDeContact(Transform parent, float hauteur)
    {
        var sh = GameObject.CreatePrimitive(PrimitiveType.Quad);
        sh.name = "Ombre de contact";
        UnityEngine.Object.DestroyImmediate(sh.GetComponent<Collider>());
        sh.transform.SetParent(parent, false);
        sh.transform.localPosition = new Vector3(0f, 0.02f, 0f);
        sh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        float l = 0.5f * hauteur;
        sh.transform.localScale = new Vector3(l, l * 0.38f, 1f);
        var renduOmbre = sh.GetComponent<MeshRenderer>();
        renduOmbre.sharedMaterial = MateriauOmbreContact();
        renduOmbre.sortingOrder = 9; // après sols transparents, sous sprite (10)
        renduOmbre.shadowCastingMode = ShadowCastingMode.Off;
        renduOmbre.receiveShadows = false;
    }

    static Material _matOmbre;
    static Material MateriauOmbreContact()
    {
        if (_matOmbre != null) return _matOmbre;
        Directory.CreateDirectory(DossierMateriaux);
        string chemin = DossierMateriaux + "/OmbreContactCorepunk.mat";
        _matOmbre = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (_matOmbre == null)
        {
            _matOmbre = new Material(Shader.Find("Sprites/Default"));
            _matOmbre.color = CouleurOmbreContact;
            AssetDatabase.CreateAsset(_matOmbre, chemin);
        }
        return _matOmbre;
    }

    // Nom au-dessus de la tête, crème doux (contraste doux, jamais blanc dur).
    static void Etiquette(Transform parent, string texte, float hauteur)
    {
        var go = new GameObject("Nom");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, hauteur + 0.32f, 0f);
        var tm = go.AddComponent<TextMesh>();
        tm.text = texte;
        tm.fontSize = 48;
        tm.characterSize = 0.035f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.fontStyle = FontStyle.Bold;
        tm.color = new Color(1f, 0.96f, 0.88f);
        go.AddComponent<BillboardYaw>();
    }

    // ========================================================================
    // Caméra isométrique Corepunk + post-traitement URP
    // ========================================================================
    static void PoserCameraEtPost(GameObject joueur)
    {
        // Cible au torse (pas aux pieds) : le personnage n'est pas collé au
        // centre bas de l'écran, la place se lit devant lui comme en référence.
        var cible = new GameObject("Cible caméra (torse)");
        cible.transform.SetParent(joueur.transform, false);
        cible.transform.localPosition = new Vector3(0f, 1f, 0f);

        var camGo = new GameObject("Caméra MMORPG basse (F1/F2/F3 pour comparer)");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = FovMmorpgBasse;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 180f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = CouleurBrume; // les bords fondent dans la brume
        camGo.AddComponent<AudioListener>();
        camGo.AddComponent<CaptureAubelia>(); // F9 = capture PNG horodatée

        // Démarrage en vue MMORPG basse (pitch 29) demandée par Dave :
        // c'est la caméra par défaut. Le joueur peut choisir iso / basse /
        // intermédiaire dans les paramètres (Échap), choix sauvegardé qui
        // prime sur presetInitial. F1/F2/F3/V changent aussi de vue en jeu.
        var rig = camGo.AddComponent<CameraRig>();
        rig.target = cible.transform;
        rig.presetInitial = 1;
        // Fenêtre Paramètres (Échap) sur son propre objet racine : elle se
        // rend persistante entre les scènes, jamais accrochée à la caméra.
        // (CameraRig la crée aussi au besoin si la scène date d'avant.)
        var parametresGo = new GameObject("MenuParametresAubelia");
        parametresGo.AddComponent<Aubelia.UI.MenuParametresAubelia>();
        rig.pitchDeg = PitchMmorpgBasse;
        rig.distance = DistanceMmorpgBasse;
        rig.yawDeg = -18f; // cadrage spawn : fontaine entière, centre-gauche
        PlacerCamera(camGo.transform, cible.transform.position,
                     PitchMmorpgBasse, rig.distance);

        var camData = camGo.AddComponent<UniversalAdditionalCameraData>();
        camData.renderPostProcessing = true;
        camData.renderShadows = true;
        camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

        // Volume global : bloom réservé aux sorts/lumières vives, vignettage
        // bleuté des références, étalonnage chaud doux, ACES. Pas de flou de
        // profondeur : Corepunk reste net, le personnage doit rester lisible.
        var volGo = new GameObject("Post-traitement Corepunk (Volume global)");
        var vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 1f;
        Directory.CreateDirectory(DossierUrp);
        string cheminProfil = DossierUrp + "/VolumeCorepunk.asset";
        AssetDatabase.DeleteAsset(cheminProfil); // profil régénéré proprement
        var profil = ScriptableObject.CreateInstance<VolumeProfile>();
        var bloom = profil.Add<Bloom>();
        // Seuil abaissé pour capter fenêtres/lampes émissives (le halo chaud
        // de la référence) ; intensité contenue, teinte ambrée — le sol,
        // sous le seuil après la baisse d'exposition, ne doit pas baver.
        bloom.intensity.Override(0.34f);
        bloom.threshold.Override(0.95f);
        bloom.scatter.Override(0.65f);
        bloom.tint.Override(new Color(1f, 0.82f, 0.58f));
        var vig = profil.Add<Vignette>();
        vig.intensity.Override(0.22f);
        vig.smoothness.Override(0.60f);
        vig.color.Override(new Color(0.09f, 0.07f, 0.11f)); // obsidienne chaude
        var col = profil.Add<ColorAdjustments>();
        // Valeur Play mesurée 0,616 -> bande 0,30-0,50 : -0,50 EV au total.
        // Saturation REMONTÉE (-16 -> -7) : mesurée 0,429, déjà sous la
        // référence (0,500) ; c'est l'assombrissement qui la ramène dans
        // la bande 0,43-0,55, pas une désaturation de plus.
        col.postExposure.Override(-0.24f); // référence: terre sombre, fenêtres chaudes
        col.contrast.Override(10f); // doux, sous ACES ; le modelé vient des lumières
        col.saturation.Override(6f);
        col.colorFilter.Override(new Color(1f, 0.97f, 0.90f)); // filtre chaud doré référence
        var tone = profil.Add<Tonemapping>();
        tone.mode.Override(TonemappingMode.ACES);
        AssetDatabase.CreateAsset(profil, cheminProfil);
        vol.profile = profil;
    }

    static void PlacerCamera(Transform cam, Vector3 cible, float pitchDeg, float distance)
    {
        var rot = Quaternion.Euler(pitchDeg, 0f, 0f);
        cam.position = cible + rot * new Vector3(0f, 0f, -distance);
        cam.rotation = rot;
    }

    // Menus de test FOV : appliquent FOV + distance recalculée (personnage
    // toujours ~9 %) à la caméra de la scène ouverte, sans reconstruire.
    static void AppliquerFov(float fov)
    {
        var cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("Corepunk3D : aucune MainCamera dans la scène ouverte — " +
                             "construis d'abord la scène Corepunk.");
            return;
        }
        cam.fieldOfView = fov;
        float dist = DistanceCameraPourFraction(fov, PitchDeg, FractionEcranCible);
        var rig = cam.GetComponent<CameraRig>();
        if (rig != null)
        {
            rig.presetInitial = 0;
            rig.pitchDeg = PitchDeg;
            rig.distance = dist;
            if (rig.target != null)
                PlacerCamera(cam.transform, rig.target.position, PitchDeg, dist);
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Corepunk3D : caméra FOV " + fov + "°, pitch " + PitchDeg +
                  "°, distance " + dist.ToString("0.0") +
                  " m (personnage ~9 % de l'écran). F9 en Play pour capturer et comparer.");
    }

    // Presets basse/intermédiaire appliqués à la scène ouverte, sans rebuild.
    // En Play, F1/F2/F3/V font la même comparaison avec transition douce.
    static void AppliquerPresetCamera(int preset, float pitch, float distance, float fov)
    {
        var cam = Camera.main;
        if (cam == null)
        {
            Debug.LogWarning("Corepunk3D : aucune MainCamera dans la scène ouverte — " +
                             "construis d'abord la scène Corepunk.");
            return;
        }
        cam.fieldOfView = fov;
        var rig = cam.GetComponent<CameraRig>();
        if (rig != null)
        {
            rig.presetInitial = preset;
            rig.pitchDeg = pitch;
            rig.distance = distance;
            if (rig.target != null)
                PlacerCamera(cam.transform, rig.target.position, pitch, distance);
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Corepunk3D : preset caméra " + preset + ", pitch " + pitch +
                  "°, distance " + distance.ToString("0.0") + " m, FOV " + fov +
                  "°. Play puis F1/F2/F3/V pour comparer, F9 pour capturer.");
    }
}
