using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Aubelia.PortComplet.Monde.T1; // plan ville intermédiaire (Dave 2026-12-16)

// ============================================================================
// Aubelia — bâtiments Corepunk 3D (volumes réels, aucun quad façade)
//
// Menus : Aubelia > Corepunk 3D > Bâtiments > ...
// Contrat orchestrateur (ConstruireSceneCorepunk) :
//   public static GameObject Construire(Transform parent)
//   -> pose les 5 bâtiments sous parent, sol à y = 0, origine = centre de
//      la place, centre dégagé (aucun bâtiment dans un rayon de ~9 m).
//   Ne crée NI scène, NI caméra, NI soleil, NI Volume, NI sol : seulement
//   les bâtiments (auberge, taverne, mairie, maison, marché).
// API publique par bâtiment (parent peut être null) :
//   ConstruireAuberge / ConstruireTaverne / ConstruireMairie /
//   ConstruireMaison / ConstruireMarche (Transform, Vector3, float yawDeg)
//   + variantes enseignes dédiées des intérieurs visitables (2026-12-16) :
//   ConstruireForge (silhouette taverne, enseigne forge) et
//   ConstruireMusee (silhouette maison, enseigne musée), mêmes emprises
//   que les silhouettes renommées qu'elles remplacent (portails/cours
//   inchangés). ConstruireMaison(..., enseigneMaison: true) pose
//   l'enseigne maison — seulement la maison visitable du 1er rang,
//   pas toutes les maisons de quartier/village.
//   Enseignes restantes du 2e anneau (2026-12-16) : bibliothèque,
//   cartographe, boulangerie, atelier du cuir, scierie et armurerie
//   réutilisent la silhouette maison avec leur image dédiée ; le marché
//   couvert accepte une variante d'enseigne (marché vrai / écuries /
//   forge) pour ne plus accrocher une enclume au marché ni une enseigne
//   de marché aux forges élémentaires T4.
//   Convention locale : façade et porte vers -Z, faîte du toit le long de X,
//   origine au centre du bâtiment, au sol (y = 0).
//
// Références Dave (Corepunk) + dernière ville Godot : vrais volumes 3D,
// murs épais (0,38 m) segmentés autour de vraies ouvertures, toits en dalles
// épaisses à pentes avec débords, sous-toit bois, rives et faîtière,
// porches à poteaux, cheminées en pierre, lucarnes, fenêtres en retrait
// avec cadre/appui/petits-bois, portes en retrait, fondations en pierre,
// étage en encorbellement (colombage), colliders sur murs/toits/porches.
//
// AUCUN design de texture par code : seules les images PBR existantes de
// Assets/Aubelia/TexturesRealistes/Materiaux sont utilisées (pierre,
// colombage, tuiles terre cuite, ardoise bleue, planches de chêne, pavés,
// roche mousse + cartes Normal/Occlusion/MetalSmooth). Le code assemble de
// la géométrie (boîtes/prismes/cylindres à UV en échelle métrique pour ne
// pas étirer les images) et branche les matériaux URP Lit. Seuls réglages
// non-image : teinte multiplicatrice et émissif chaud des vitres éclairées.
//
// Au premier lancement du menu, le builder crée ses assets générés sous
// Assets/Aubelia/Corepunk3D/Batiments/{Materiaux,Meshes} (matériaux .mat et
// meshes .asset déterministes, réutilisés ensuite). Rien d'autre n'est touché.
// ============================================================================
public static class ConstruireBatimentsCorepunk
{
    const string DossierTextures = "Assets/Aubelia/TexturesRealistes/Materiaux/";
    const string DossierGenere = "Assets/Aubelia/Corepunk3D/Batiments";
    const string NomRacine = "Batiments Corepunk 3D (volumes)";
    const float EpMur = 0.38f;        // épaisseur réelle des murs
    const float HauteurFondation = 0.55f; // soubassement pierre lisible
    const int VersionMesh = 2; // v2 : panneaux image, débords épais, cours denses        // incrémenter si une géométrie change

    // Échelle UV par matériau (répétitions par mètre) : taille réelle visée
    // d'une tuile d'image, pour garder pierres/tuiles/planches à leur échelle.
    const float UvPierre = 0.42f;     // tuile ~2,4 m
    const float UvColombage = 0.31f;  // tuile ~3,2 m (poteaux ~0,8 m)
    const float UvTuiles = 0.45f;     // rangées ~0,37 m
    const float UvArdoise = 0.50f;
    const float UvPlanches = 0.55f;   // lames ~0,18 m
    const float UvPaves = 0.50f;      // pavés ~0,18 m
    const float UvRoche = 0.35f;

    sealed class Mats
    {
        public Material Pierre, Colombage, Tuiles, Ardoise, Planches, Paves,
                        Roche, VitreFroide, VitreChaude,
                        EnseigneAuberge, EnseigneTaverne, EnseigneMairie,
                        EnseigneMarche, EnseigneForge, EnseigneMusee,
                        EnseigneMaison, EnseigneBibliotheque,
                        EnseigneCartographe, EnseigneBoulangerie,
                        EnseigneAtelierCuir, EnseigneScierie,
                        EnseigneArmurerie, EnseigneEcuries;
    }

    // Même silhouette couverte, trois usages réels dans le monde :
    // marché de ville, écuries du quartier des Portes et forges
    // élémentaires T4. L'enseigne suit l'usage, jamais l'inverse.
    public enum VarianteMarche { Marche, Ecuries, Forge }

    sealed class Spec
    {
        public string Nom;
        public float Longueur, Profondeur, HauteurRdc, HauteurEtage, HauteurToit;
        public Material MurRdc, MurEtage, Toit;
        public float UvMurRdc, UvMurEtage, UvToit;
        public float PorteX, PorteLargeur = 1.35f;
        public float[] FenetresDevantRdc = new float[0];
        public float[] FenetresDevantEtage = new float[0];
        public int FenetresCotes = 2, FenetresArriere = 2;
        public float FenetreLargeur = 1.0f, FenetreHauteur = 1.3f, FenetreBas = 0.95f;
        public bool Porche, Portique, Volets, Enseigne, Tonneaux, VitresChaudes;
        public Material EnseigneImage;
        // Position manuelle du poteau d'enseigne (repère bâtiment, façade
        // -Z) quand la formule par défaut tomberait dans les props de
        // cour / le porche décalé (maison, musée). Sinon : à côté du
        // porche, comme auberge/taverne/mairie/forge.
        public bool EnseignePositionManuelle;
        public float EnseigneX, EnseigneZ;
        public float PorcheLongueur, PorcheProfondeur = 2.2f, PorcheX;
        public bool Cheminee;
        public float ChemineeX;
        public float[] Lucarnes = new float[0];
        public bool Tour;             // mairie : tour d'horloge sur le toit
    }

    struct Ouverture
    {
        public float Centre, Largeur, Bas, Haut;
        public Ouverture(float centre, float largeur, float bas, float haut)
        { Centre = centre; Largeur = largeur; Bas = bas; Haut = haut; }
    }

    static Mats mats;
    static readonly Dictionary<string, Mesh> CacheMesh = new Dictionary<string, Mesh>();
    static int texturesManquantes;

    // ========================================================================
    // Menus
    // ========================================================================
    [MenuItem("Aubelia/Corepunk 3D/Bâtiments/Construire les 5 bâtiments (scène actuelle)")]
    public static void MenuTout()
    {
        var racine = Construire(null);
        Selection.activeGameObject = racine;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Aubelia : 5 bâtiments Corepunk 3D construits dans la scène " +
                  "actuelle (volumes réels, colliders). Sauvegarde la scène (Ctrl+S).");
    }

    [MenuItem("Aubelia/Corepunk 3D/Bâtiments/Reconstruire l'auberge")]
    public static void MenuAuberge() { ReconstruireUn("Auberge (Corepunk 3D)"); }
    [MenuItem("Aubelia/Corepunk 3D/Bâtiments/Reconstruire la taverne")]
    public static void MenuTaverne() { ReconstruireUn("Taverne (Corepunk 3D)"); }
    [MenuItem("Aubelia/Corepunk 3D/Bâtiments/Reconstruire la mairie")]
    public static void MenuMairie() { ReconstruireUn("Mairie (Corepunk 3D)"); }
    [MenuItem("Aubelia/Corepunk 3D/Bâtiments/Reconstruire la maison")]
    public static void MenuMaison() { ReconstruireUn("Maison colombages (Corepunk 3D)"); }
    [MenuItem("Aubelia/Corepunk 3D/Bâtiments/Reconstruire le marché")]
    public static void MenuMarche() { ReconstruireUn("Marché couvert (Corepunk 3D)"); }

    static void ReconstruireUn(string nom)
    {
        var racine = GameObject.Find(NomRacine);
        if (racine == null) { MenuTout(); return; }
        var ancien = racine.transform.Find(nom);
        Vector3 pos = ancien != null ? ancien.position : Vector3.zero;
        float yaw = ancien != null ? ancien.eulerAngles.y : 0f;
        if (ancien != null) Undo.DestroyObjectImmediate(ancien.gameObject);
        GameObject go;
        switch (nom)
        {
            case "Auberge (Corepunk 3D)": go = ConstruireAuberge(racine.transform, pos, yaw); break;
            case "Taverne (Corepunk 3D)": go = ConstruireTaverne(racine.transform, pos, yaw); break;
            case "Mairie (Corepunk 3D)": go = ConstruireMairie(racine.transform, pos, yaw); break;
            // Maison du 1er rang = maison visitable : enseigne dédiée.
            case "Maison colombages (Corepunk 3D)": go = ConstruireMaison(racine.transform, pos, yaw, enseigneMaison: true); break;
            default: go = ConstruireMarche(racine.transform, pos, yaw); break;
        }
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
    }

    // ========================================================================
    // Contrat orchestrateur + disposition autour de la place
    // Centre dégagé : mairie au nord, auberge/taverne en diagonale, maison à
    // l'ouest, marché à l'est, façades tournées vers la place (sud).
    // ========================================================================
    public static GameObject Construire(Transform parent)
    {
        AssurerMateriaux();
        Transform ancien = parent != null ? parent.Find(NomRacine) : null;
        if (ancien == null && parent == null)
        {
            var trouve = GameObject.Find(NomRacine);
            if (trouve != null) ancien = trouve.transform;
        }
        if (ancien != null) Undo.DestroyObjectImmediate(ancien.gameObject);

        var racine = new GameObject(NomRacine);
        if (parent != null) racine.transform.SetParent(parent, false);
        Undo.RegisterCreatedObjectUndo(racine, "Construire bâtiments Corepunk 3D");

        // Ville intermédiaire (Dave 2026-12-16, lot 12) : premier rang rapproché
        // autour de la place, positions du plan unique T1.
        ConstruireMairie(racine.transform, Vers3(PlanVilleVasteT1.Mairie), 0f);
        ConstruireAuberge(racine.transform, Vers3(PlanVilleVasteT1.Auberge),
                          PlanVilleVasteT1.YawAuberge);
        ConstruireTaverne(racine.transform, Vers3(PlanVilleVasteT1.Taverne),
                          PlanVilleVasteT1.YawTaverne);
        ConstruireMaison(racine.transform, Vers3(PlanVilleVasteT1.Maison),
                         PlanVilleVasteT1.YawMaison, enseigneMaison: true);
        ConstruireMarche(racine.transform, Vers3(PlanVilleVasteT1.Marche),
                         PlanVilleVasteT1.YawMarche);

        int rendus = racine.GetComponentsInChildren<MeshRenderer>().Length;
        int colliders = racine.GetComponentsInChildren<Collider>().Length;
        Debug.Log("Aubelia bâtiments Corepunk 3D : 5 volumes construits (" +
                  rendus + " pièces, " + colliders + " colliders, " +
                  texturesManquantes + " texture(s) manquante(s)). " +
                  "Centre de place dégagé, façades vers -Z local.");
        return racine;
    }

    static Vector3 Vers3(Vector2 p) { return new Vector3(p.x, 0f, p.y); }

    // ========================================================================
    // Les 5 bâtiments (silhouettes distinctes, même palette Aubelia)
    // ========================================================================
    public static GameObject ConstruireAuberge(Transform parent, Vector3 pos, float yawDeg)
    {
        AssurerMateriaux();
        return Batiment(parent, pos, yawDeg, new Spec
        {
            Nom = "Auberge (Corepunk 3D)",
            Longueur = 11f, Profondeur = 8.5f, HauteurRdc = 3.1f,
            HauteurEtage = 2.9f, HauteurToit = 3.4f,
            MurRdc = mats.Pierre, UvMurRdc = UvPierre,
            MurEtage = mats.Colombage, UvMurEtage = UvColombage,
            Toit = mats.Tuiles, UvToit = UvTuiles,
            PorteLargeur = 1.45f,
            FenetresDevantRdc = new[] { -3.9f, -2.2f, 2.2f, 3.9f },
            FenetresDevantEtage = new[] { -4.2f, -2.1f, 0f, 2.1f, 4.2f },
            Porche = true, PorcheLongueur = 7.6f, PorcheProfondeur = 2.2f,
            Cheminee = true, ChemineeX = 3.8f,
            Lucarnes = new[] { -2.6f, 2.6f },
            Enseigne = true, EnseigneImage = mats.EnseigneAuberge,
            Tonneaux = true, VitresChaudes = true, Volets = true,
        });
    }

    public static GameObject ConstruireTaverne(Transform parent, Vector3 pos, float yawDeg)
    {
        AssurerMateriaux();
        return Batiment(parent, pos, yawDeg, new Spec
        {
            Nom = "Taverne (Corepunk 3D)",
            Longueur = 10f, Profondeur = 8f, HauteurRdc = 3.0f,
            HauteurEtage = 2.8f, HauteurToit = 3.2f,
            MurRdc = mats.Pierre, UvMurRdc = UvPierre,
            MurEtage = mats.Colombage, UvMurEtage = UvColombage,
            Toit = mats.Ardoise, UvToit = UvArdoise,
            PorteLargeur = 1.45f,
            FenetresDevantRdc = new[] { -3.6f, -1.9f, 1.9f, 3.6f },
            FenetresDevantEtage = new[] { -3.8f, -1.9f, 0f, 1.9f, 3.8f },
            Porche = true, PorcheLongueur = 8.2f, PorcheProfondeur = 2.4f,
            Cheminee = true, ChemineeX = -3.4f,
            Lucarnes = new[] { -2.4f, 2.4f },
            Enseigne = true, EnseigneImage = mats.EnseigneTaverne,
            Tonneaux = true, VitresChaudes = true, Volets = true,
        });
    }

    public static GameObject ConstruireMairie(Transform parent, Vector3 pos, float yawDeg)
    {
        AssurerMateriaux();
        return Batiment(parent, pos, yawDeg, new Spec
        {
            Nom = "Mairie (Corepunk 3D)",
            Longueur = 12.5f, Profondeur = 9f, HauteurRdc = 3.6f,
            HauteurEtage = 3.2f, HauteurToit = 3.8f,
            MurRdc = mats.Pierre, UvMurRdc = UvPierre,
            MurEtage = mats.Colombage, UvMurEtage = UvColombage,
            Toit = mats.Ardoise, UvToit = UvArdoise,
            PorteLargeur = 2.0f,
            FenetreLargeur = 1.1f, FenetreHauteur = 1.7f, FenetreBas = 0.85f,
            FenetresDevantRdc = new[] { -4.6f, -2.7f, 2.7f, 4.6f },
            FenetresDevantEtage = new[] { -4.8f, -2.9f, 0f, 2.9f, 4.8f },
            FenetresCotes = 3, FenetresArriere = 3,
            Porche = true, Portique = true,
            PorcheLongueur = 6.4f, PorcheProfondeur = 2.6f,
            Cheminee = true, ChemineeX = 4.6f,
            Lucarnes = new[] { -3.6f, 3.6f },
            Tour = true, VitresChaudes = true, Tonneaux = true,
            Enseigne = true, EnseigneImage = mats.EnseigneMairie,
        });
    }

    // enseigneMaison : seulement la maison visitable (intérieur Art P2),
    // pas les maisons de quartier/village qui réutilisent cette silhouette.
    public static GameObject ConstruireMaison(Transform parent, Vector3 pos,
                                              float yawDeg,
                                              bool enseigneMaison = false)
    {
        AssurerMateriaux();
        return Batiment(parent, pos, yawDeg, SpecMaison(
            "Maison colombages (Corepunk 3D)",
            enseigneMaison ? mats.EnseigneMaison : null));
    }

    // Musée (quartier du Savoir) : même silhouette/emprise que la maison
    // renommée qu'il remplace, enseigne musée dédiée à la façade.
    public static GameObject ConstruireMusee(Transform parent, Vector3 pos,
                                             float yawDeg)
    {
        AssurerMateriaux();
        return Batiment(parent, pos, yawDeg, SpecMaison(
            "Musée (Corepunk 3D)", mats.EnseigneMusee));
    }

    // Bâtiments nommés du 2e anneau : même silhouette/emprise maison,
    // enseigne peinte dédiée à chaque métier (2026-12-16). Les noms
    // internes restent courts ; AgrandirVilleT1 pose le nom de quartier.
    public static GameObject ConstruireBibliotheque(Transform parent,
        Vector3 pos, float yawDeg)
    {
        AssurerMateriaux();
        return Batiment(parent, pos, yawDeg, SpecMaison(
            "Bibliothèque (Corepunk 3D)", mats.EnseigneBibliotheque));
    }

    public static GameObject ConstruireCartographe(Transform parent,
        Vector3 pos, float yawDeg)
    {
        AssurerMateriaux();
        return Batiment(parent, pos, yawDeg, SpecMaison(
            "Cartographe (Corepunk 3D)", mats.EnseigneCartographe));
    }

    public static GameObject ConstruireBoulangerie(Transform parent,
        Vector3 pos, float yawDeg)
    {
        AssurerMateriaux();
        return Batiment(parent, pos, yawDeg, SpecMaison(
            "Boulangerie (Corepunk 3D)", mats.EnseigneBoulangerie));
    }

    public static GameObject ConstruireAtelierCuir(Transform parent,
        Vector3 pos, float yawDeg)
    {
        AssurerMateriaux();
        return Batiment(parent, pos, yawDeg, SpecMaison(
            "Atelier du cuir (Corepunk 3D)", mats.EnseigneAtelierCuir));
    }

    public static GameObject ConstruireScierie(Transform parent,
        Vector3 pos, float yawDeg)
    {
        AssurerMateriaux();
        return Batiment(parent, pos, yawDeg, SpecMaison(
            "Scierie (Corepunk 3D)", mats.EnseigneScierie));
    }

    public static GameObject ConstruireArmurerie(Transform parent,
        Vector3 pos, float yawDeg)
    {
        AssurerMateriaux();
        return Batiment(parent, pos, yawDeg, SpecMaison(
            "Armurerie (Corepunk 3D)", mats.EnseigneArmurerie));
    }

    static Spec SpecMaison(string nom, Material enseigneImage)
    {
        return new Spec
        {
            Nom = nom,
            Longueur = 7.5f, Profondeur = 6.5f, HauteurRdc = 2.9f,
            HauteurEtage = 2.5f, HauteurToit = 2.9f,
            MurRdc = mats.Colombage, UvMurRdc = UvColombage,
            MurEtage = mats.Colombage, UvMurEtage = UvColombage,
            Toit = mats.Tuiles, UvToit = UvTuiles,
            PorteX = -1.5f, PorteLargeur = 1.2f,
            FenetresDevantRdc = new[] { -3.0f, 1.2f, 2.8f },
            FenetresDevantEtage = new[] { -2.6f, -0.9f, 0.9f, 2.6f },
            Porche = true, PorcheLongueur = 3.8f, PorcheProfondeur = 1.8f,
            PorcheX = -1.5f,
            Cheminee = true, ChemineeX = 2.4f,
            Lucarnes = new[] { 1.4f },
            Volets = true, VitresChaudes = true, Tonneaux = true,
            Enseigne = enseigneImage != null, EnseigneImage = enseigneImage,
            // Poteau à droite du porche décalé (porche x -3,4..0,4, front
            // z -5,05), panneau suspendu vers -X (centre x 1,5, bas
            // y 1,91) : porte/marches (x -2,55..-0,45) et allée libres,
            // hors tonneaux/caisses de cour (x >= 2,55 ou z >= -5,3) et
            // hors auvent (front z -5,48).
            EnseignePositionManuelle = true,
            EnseigneX = 2.3f, EnseigneZ = -5.9f,
        };
    }

    // Forge (quartier des Artisans) : même silhouette/emprise que la
    // taverne renommée qu'elle remplace. Enseigne avancée devant le
    // porche (position manuelle) : à la place taverne par défaut,
    // le panneau restait caché derrière le toit du porche et les
    // maisons voisines depuis la rue (tournée 2026-12-16, aucun
    // angle lisible), porte et chemin toujours libres.
    public static GameObject ConstruireForge(Transform parent, Vector3 pos,
                                             float yawDeg)
    {
        AssurerMateriaux();
        return Batiment(parent, pos, yawDeg, new Spec
        {
            Nom = "Forge (Corepunk 3D)",
            Longueur = 10f, Profondeur = 8f, HauteurRdc = 3.0f,
            HauteurEtage = 2.8f, HauteurToit = 3.2f,
            MurRdc = mats.Pierre, UvMurRdc = UvPierre,
            MurEtage = mats.Colombage, UvMurEtage = UvColombage,
            Toit = mats.Ardoise, UvToit = UvArdoise,
            PorteLargeur = 1.45f,
            FenetresDevantRdc = new[] { -3.6f, -1.9f, 1.9f, 3.6f },
            FenetresDevantEtage = new[] { -3.8f, -1.9f, 0f, 1.9f, 3.8f },
            Porche = true, PorcheLongueur = 8.2f, PorcheProfondeur = 2.4f,
            Cheminee = true, ChemineeX = -3.4f,
            Lucarnes = new[] { -2.4f, 2.4f },
            Enseigne = true, EnseigneImage = mats.EnseigneForge,
            EnseignePositionManuelle = true,
            EnseigneX = 2.8f, EnseigneZ = -7.6f,
            Tonneaux = true, VitresChaudes = true, Volets = true,
        });
    }

    // ========================================================================
    // Bâtiment générique à étage en encorbellement
    // ========================================================================
    static GameObject Batiment(Transform parent, Vector3 pos, float yawDeg, Spec s)
    {
        var racine = Nouveau(parent, s.Nom, pos, new Vector3(0f, yawDeg, 0f));
        Transform r = racine.transform;
        float sol = HauteurFondation;
        float l = s.Longueur, p = s.Profondeur;
        float lEt = l + 0.36f, pEt = p + 0.36f;          // encorbellement
        float yEtage = sol + s.HauteurRdc;
        float yEau = yEtage + s.HauteurEtage;             // haut des murs / sablière
        Material vitre = s.VitresChaudes ? mats.VitreChaude : mats.VitreFroide;

        // Fondation en pierre + plancher intérieur en planches
        Boite(r, "Fondation pierre", new Vector3(l + 0.55f, HauteurFondation, p + 0.55f),
              new Vector3(0f, HauteurFondation / 2f, 0f), mats.Pierre, UvPierre,
              collider: true);
        Boite(r, "Plinthe pierre", new Vector3(l + 0.8f, 0.16f, p + 0.8f),
              new Vector3(0f, HauteurFondation - 0.06f, 0f), mats.Pierre,
              UvPierre, collider: true);
        Boite(r, "Plancher intérieur", new Vector3(l - 0.25f, 0.09f, p - 0.25f),
              new Vector3(0f, sol - 0.01f, 0f), mats.Planches, UvPlanches,
              collider: true);

        // --- Rez-de-chaussée : 4 murs épais segmentés autour des ouvertures ---
        var ouvDevant = new List<Ouverture>
            { new Ouverture(s.PorteX, s.PorteLargeur, 0f, 2.4f) };
        foreach (float x in s.FenetresDevantRdc)
            ouvDevant.Add(new Ouverture(x, s.FenetreLargeur, s.FenetreBas,
                                        s.FenetreBas + s.FenetreHauteur));
        Transform murDevant = Mur(r, "Mur devant RDC", l, s.HauteurRdc,
            new Vector3(0f, sol, -p / 2f + EpMur / 2f), 0f,
            s.MurRdc, s.UvMurRdc, ouvDevant);
        Porte(murDevant, s.PorteX, s.PorteLargeur, 2.4f, s.PorteLargeur > 1.7f);
        foreach (float x in s.FenetresDevantRdc)
            Fenetre(murDevant, x, s.FenetreBas, s.FenetreLargeur, s.FenetreHauteur,
                    vitre, s.Volets);

        MurAvecFenetres(r, "Mur arrière RDC", l, s.HauteurRdc,
            new Vector3(0f, sol, p / 2f - EpMur / 2f), 180f,
            s.MurRdc, s.UvMurRdc, s.FenetresArriere, s, vitre);
        MurAvecFenetres(r, "Mur gauche RDC", p, s.HauteurRdc,
            new Vector3(-l / 2f + EpMur / 2f, sol, 0f), 90f,
            s.MurRdc, s.UvMurRdc, s.FenetresCotes, s, vitre);
        MurAvecFenetres(r, "Mur droit RDC", p, s.HauteurRdc,
            new Vector3(l / 2f - EpMur / 2f, sol, 0f), -90f,
            s.MurRdc, s.UvMurRdc, s.FenetresCotes, s, vitre);

        // Poteaux d'angle + bandeau de plancher (encorbellement lisible)
        PoteauxAngle(r, l, p, sol, s.HauteurRdc);
        Bandeau(r, lEt, pEt, yEtage - 0.14f);
        ConsolesEncorbellement(r, l, p, yEtage);

        // --- Étage colombage en encorbellement ---
        var ouvEtage = new List<Ouverture>();
        foreach (float x in s.FenetresDevantEtage)
            ouvEtage.Add(new Ouverture(x, 0.95f, 0.85f, 2.05f));
        Transform murEtage = Mur(r, "Mur devant étage", lEt, s.HauteurEtage,
            new Vector3(0f, yEtage, -pEt / 2f + EpMur / 2f), 0f,
            s.MurEtage, s.UvMurEtage, ouvEtage);
        foreach (float x in s.FenetresDevantEtage)
            Fenetre(murEtage, x, 0.85f, 0.95f, 1.2f, vitre, s.Volets);
        MurAvecFenetres(r, "Mur arrière étage", lEt, s.HauteurEtage,
            new Vector3(0f, yEtage, pEt / 2f - EpMur / 2f), 180f,
            s.MurEtage, s.UvMurEtage, s.FenetresArriere, s, vitre, etage: true);
        MurAvecFenetres(r, "Mur gauche étage", pEt, s.HauteurEtage,
            new Vector3(-lEt / 2f + EpMur / 2f, yEtage, 0f), 90f,
            s.MurEtage, s.UvMurEtage, s.FenetresCotes, s, vitre, etage: true);
        MurAvecFenetres(r, "Mur droit étage", pEt, s.HauteurEtage,
            new Vector3(lEt / 2f - EpMur / 2f, yEtage, 0f), -90f,
            s.MurEtage, s.UvMurEtage, s.FenetresCotes, s, vitre, etage: true);
        PoteauxAngle(r, lEt, pEt, yEtage, s.HauteurEtage);
        Bandeau(r, lEt, pEt, yEau - 0.13f);   // sablière sous le toit

        // --- Toit, lucarnes, cheminée, tour ---
        Toit(r, lEt, pEt, yEau, s.HauteurToit, s.Toit, s.UvToit,
             s.MurEtage, s.UvMurEtage, vitre);
        foreach (float x in s.Lucarnes)
            Lucarne(r, x, pEt, yEau, s.HauteurToit, s.MurEtage, s.UvMurEtage,
                    s.Toit, s.UvToit, vitre);
        if (s.Cheminee) Cheminee(r, s.ChemineeX, yEau, s.HauteurToit);
        if (s.Tour) TourMairie(r, yEau, s.HauteurToit);

        // --- Porche / portique, enseigne, tonneaux ---
        if (s.Porche)
            Porche(r, s, p, sol);
        else
            Marches(r, s.PorteX, -p / 2f, sol, s.PorteLargeur + 0.7f);
        if (s.Enseigne)
            Enseigne(r,
                     s.EnseignePositionManuelle
                         ? s.EnseigneX
                         : s.PorcheLongueur / 2f + 1.15f,
                     s.EnseignePositionManuelle
                         ? s.EnseigneZ
                         : -p / 2f - s.PorcheProfondeur + 0.35f,
                     s.EnseigneImage, "Enseigne peinte — " + s.Nom);
        if (s.Tonneaux) CourProps(r, l, p);
        return racine;
    }

    static void MurAvecFenetres(Transform parent, string nom, float longueur,
        float hauteur, Vector3 centreBase, float yawDeg, Material mat, float uv,
        int nombre, Spec s, Material vitre, bool etage = false)
    {
        float bas = etage ? 0.85f : s.FenetreBas;
        float fh = etage ? 1.2f : s.FenetreHauteur;
        float fl = etage ? 0.95f : s.FenetreLargeur;
        var ouv = new List<Ouverture>();
        foreach (float x in Repartir(nombre, longueur))
            ouv.Add(new Ouverture(x, fl, bas, bas + fh));
        Transform mur = Mur(parent, nom, longueur, hauteur, centreBase, yawDeg,
                            mat, uv, ouv);
        foreach (var o in ouv)
            Fenetre(mur, o.Centre, bas, fl, fh, vitre, s.Volets);
    }

    static float[] Repartir(int nombre, float longueur)
    {
        if (nombre <= 0) return new float[0];
        var xs = new float[nombre];
        float marge = Mathf.Min(1.5f, longueur * 0.22f);
        for (int i = 0; i < nombre; i++)
            xs[i] = nombre == 1 ? 0f
                : Mathf.Lerp(-longueur / 2f + marge, longueur / 2f - marge,
                             i / (float)(nombre - 1));
        return xs;
    }

    // ========================================================================
    // Marché couvert : front ouvert, comptoirs, étagères, toit épais
    // ========================================================================
    public static GameObject ConstruireMarche(Transform parent, Vector3 pos,
        float yawDeg, VarianteMarche variante = VarianteMarche.Marche)
    {
        AssurerMateriaux();
        string nomBatiment =
            variante == VarianteMarche.Ecuries ? "Écuries (Corepunk 3D)" :
            variante == VarianteMarche.Forge ? "Forge couverte (Corepunk 3D)" :
            "Marché couvert (Corepunk 3D)";
        var racine = Nouveau(parent, nomBatiment, pos,
                             new Vector3(0f, yawDeg, 0f));
        Transform r = racine.transform;
        float l = 9f, p = 6.5f, sol = 0.3f, hauteurMur = 3.4f, hauteurToit = 2.6f;
        float yEau = sol + hauteurMur;

        Boite(r, "Dalle pavés", new Vector3(l + 1.1f, sol, p + 1.7f),
              new Vector3(0f, sol / 2f, -0.35f), mats.Paves, UvPaves, collider: true);
        Marches(r, 0f, -p / 2f - 1.2f, sol, 2.6f);

        // Mur arrière planches : fenêtre + porte de service fermée
        var ouvArriere = new List<Ouverture>
        {
            new Ouverture(-2.6f, 1.0f, 1.15f, 2.45f),
            new Ouverture(2.8f, 1.15f, 0f, 2.3f),
        };
        Transform murArriere = Mur(r, "Mur arrière", l, hauteurMur,
            new Vector3(0f, sol, p / 2f - EpMur / 2f), 180f,
            mats.Planches, UvPlanches, ouvArriere);
        Fenetre(murArriere, -2.6f, 1.15f, 1.0f, 1.3f, mats.VitreChaude, false);
        Porte(murArriere, 2.8f, 1.15f, 2.3f, false);

        // Murs de côté : pierre en bas, planches en haut, une fenêtre chacun
        foreach (float cote in new[] { -1f, 1f })
        {
            float x = cote * (l / 2f - EpMur / 2f);
            float yaw = cote < 0f ? 90f : -90f;
            Mur(r, cote < 0f ? "Mur gauche bas" : "Mur droit bas", p, 1.9f,
                new Vector3(x, sol, 0f), yaw, mats.Pierre, UvPierre,
                new List<Ouverture>());
            var ouv = new List<Ouverture> { new Ouverture(0f, 0.95f, 0.25f, 1.35f) };
            Transform haut = Mur(r, cote < 0f ? "Mur gauche haut" : "Mur droit haut",
                p, hauteurMur - 1.9f, new Vector3(x, sol + 1.9f, 0f), yaw,
                mats.Planches, UvPlanches, ouv);
            Fenetre(haut, 0f, 0.25f, 0.95f, 1.1f, mats.VitreChaude, false);
        }
        PoteauxAngle(r, l, p, sol, hauteurMur);

        // Front ouvert : poteaux + poutre d'auvent
        float zFront = -p / 2f + 0.28f;
        foreach (float x in new[] { -4.25f, -1.45f, 1.45f, 4.25f })
        {
            Boite(r, "Poteau front", new Vector3(0.26f, hauteurMur, 0.26f),
                  new Vector3(x, sol + hauteurMur / 2f, zFront),
                  mats.Planches, UvPlanches, collider: true, tournerUV: true);
            Boite(r, "Contrefiche", new Vector3(0.14f, 0.85f, 0.14f),
                  new Vector3(x, sol + hauteurMur - 0.42f, zFront + 0.3f),
                  mats.Planches, UvPlanches,
                  rot: new Vector3(45f, 0f, 0f), tournerUV: true);
        }
        Boite(r, "Poutre d'auvent", new Vector3(l + 0.3f, 0.3f, 0.3f),
              new Vector3(0f, yEau - 0.15f, zFront), mats.Planches, UvPlanches,
              collider: true);

        // Comptoirs de pierre à plateau de planches, passage central libre
        foreach (float cote in new[] { -1f, 1f })
        {
            float x = cote * 2.75f;
            Boite(r, "Comptoir pierre", new Vector3(3.3f, 1.02f, 0.95f),
                  new Vector3(x, sol + 0.51f, -p / 2f + 1.05f),
                  mats.Pierre, UvPierre, collider: true);
            Boite(r, "Plateau comptoir", new Vector3(3.55f, 0.1f, 1.2f),
                  new Vector3(x, sol + 1.07f, -p / 2f + 1.05f),
                  mats.Planches, UvPlanches, collider: true);
            Boite(r, "Comptoir retour", new Vector3(0.95f, 1.02f, 2.2f),
                  new Vector3(cote * (l / 2f - 0.85f), sol + 0.51f, -p / 2f + 2.2f),
                  mats.Pierre, UvPierre, collider: true);
            Boite(r, "Plateau retour", new Vector3(1.2f, 0.1f, 2.45f),
                  new Vector3(cote * (l / 2f - 0.85f), sol + 1.07f, -p / 2f + 2.2f),
                  mats.Planches, UvPlanches, collider: true);
        }

        // Étagères intérieures au mur arrière + caisses/tonneaux
        for (int i = 0; i < 3; i++)
        {
            float y = sol + 1.15f + i * 0.72f;
            Boite(r, "Étagère", new Vector3(5.6f, 0.08f, 0.55f),
                  new Vector3(-0.6f, y, p / 2f - EpMur - 0.3f),
                  mats.Planches, UvPlanches);
            foreach (float x in new[] { -3.1f, -0.6f, 1.9f })
                Boite(r, "Console étagère", new Vector3(0.1f, 0.5f, 0.1f),
                      new Vector3(x, y - 0.28f, p / 2f - EpMur - 0.48f),
                      mats.Planches, UvPlanches,
                      rot: new Vector3(-40f, 0f, 0f), tournerUV: true);
        }
        Caisse(r, new Vector3(-3.6f, sol, -0.6f), 12f);
        Caisse(r, new Vector3(-3.55f, sol + 0.72f, -0.55f), -8f);
        Caisse(r, new Vector3(3.7f, sol, 0.4f), -15f);
        Tonneau(r, new Vector3(3.65f, sol, -1.5f));
        Tonneau(r, new Vector3(-4.9f, 0f, -p / 2f - 0.55f));

        Toit(r, l, p, yEau, hauteurToit, mats.Tuiles, UvTuiles,
             mats.Planches, UvPlanches, mats.VitreChaude, fenetresPignon: false);
        Material enseigneVariante =
            variante == VarianteMarche.Ecuries ? mats.EnseigneEcuries :
            variante == VarianteMarche.Forge ? mats.EnseigneForge :
            mats.EnseigneMarche;
        Enseigne(r, l / 2f + 1.15f, -p / 2f - 0.5f, enseigneVariante,
                 "Enseigne peinte — " + nomBatiment);
        Lanterne(r, new Vector3(-1.45f, yEau - 0.75f, zFront - 0.15f));
        Lanterne(r, new Vector3(1.45f, yEau - 0.75f, zFront - 0.15f));
        return racine;
    }

    // ========================================================================
    // Murs épais segmentés : vraies ouvertures, jamais de façade peinte
    // Repère local du mur : longueur le long de X, base à y = 0, extérieur
    // vers -Z. centreBase = centre du mur au niveau de sa base.
    // ========================================================================
    static Transform Mur(Transform parent, string nom, float longueur, float hauteur,
        Vector3 centreBase, float yawDeg, Material mat, float uv,
        List<Ouverture> ouvertures)
    {
        var groupe = Nouveau(parent, nom, centreBase, new Vector3(0f, yawDeg, 0f));
        Transform g = groupe.transform;
        ouvertures.Sort((a, b) => a.Centre.CompareTo(b.Centre));
        float curseur = -longueur / 2f;
        foreach (var o in ouvertures)
        {
            float gauche = o.Centre - o.Largeur / 2f;
            float droite = o.Centre + o.Largeur / 2f;
            SegmentMur(g, curseur, gauche, 0f, hauteur, mat, uv);
            SegmentMur(g, gauche, droite, 0f, o.Bas, mat, uv);          // allège
            SegmentMur(g, gauche, droite, o.Haut, hauteur, mat, uv);    // linteau
            curseur = droite;
        }
        SegmentMur(g, curseur, longueur / 2f, 0f, hauteur, mat, uv);
        return g;
    }

    static void SegmentMur(Transform g, float x0, float x1, float y0, float y1,
                           Material mat, float uv)
    {
        float largeur = x1 - x0, hauteur = y1 - y0;
        if (largeur < 0.02f || hauteur < 0.02f) return;
        Boite(g, "Segment mur", new Vector3(largeur, hauteur, EpMur),
              new Vector3((x0 + x1) / 2f, (y0 + y1) / 2f, 0f), mat, uv,
              collider: true);
    }

    // Fenêtre en retrait dans l'épaisseur du mur : cadre saillant, vitre
    // reculée, petits-bois en géométrie, appui en pierre, linteau bois.
    static void Fenetre(Transform mur, float centreX, float bas, float largeur,
                        float hauteur, Material vitre, bool volets,
                        float epaisseur = EpMur)
    {
        float zFace = -epaisseur / 2f;                 // face extérieure
        float yCentre = bas + hauteur / 2f;
        // Fond sombre derrière la vitre (ferme aussi les fenêtres appliquées
        // sur un volume plein : pignon, lucarne, tour)
        Boite(mur, "Fond fenêtre", new Vector3(largeur + 0.08f, hauteur + 0.08f, 0.1f),
              new Vector3(centreX, yCentre, zFace + 0.3f), vitre, UvArdoise);
        // Vitre reculée de ~24 cm dans le mur : image dorée (vitre_chaude.png,
        // losanges de plomb + rideaux peints) en panneau UV 0-1, jamais bleue.
        Boite(mur, "Vitre", new Vector3(largeur - 0.06f, hauteur - 0.06f, 0.06f),
              new Vector3(centreX, yCentre, zFace + 0.26f), vitre, UvArdoise);
        PanneauImage(mur, "Vitre chaude image", largeur - 0.04f, hauteur - 0.04f,
                     new Vector3(centreX, yCentre, zFace + 0.22f), vitre, false);
        // Cadre dormant (4 pièces de bois)
        float cadre = 0.13f, profCadre = 0.3f, zCadre = zFace + 0.05f;
        Boite(mur, "Cadre fenêtre haut", new Vector3(largeur + cadre, cadre, profCadre),
              new Vector3(centreX, bas + hauteur + cadre / 2f - 0.02f, zCadre),
              mats.Planches, UvPlanches);
        Boite(mur, "Cadre fenêtre bas", new Vector3(largeur + cadre, cadre, profCadre),
              new Vector3(centreX, bas - cadre / 2f + 0.02f, zCadre),
              mats.Planches, UvPlanches);
        foreach (float cote in new[] { -1f, 1f })
            Boite(mur, "Cadre fenêtre côté",
                  new Vector3(cadre, hauteur, profCadre),
                  new Vector3(centreX + cote * (largeur / 2f + cadre / 2f - 0.02f),
                              yCentre, zCadre),
                  mats.Planches, UvPlanches, tournerUV: true);
        // Petits-bois : croisillon en géométrie devant la vitre
        Boite(mur, "Petit-bois vertical", new Vector3(0.055f, hauteur - 0.04f, 0.05f),
              new Vector3(centreX, yCentre, zFace + 0.17f),
              mats.Planches, UvPlanches, tournerUV: true);
        Boite(mur, "Petit-bois horizontal", new Vector3(largeur - 0.04f, 0.055f, 0.05f),
              new Vector3(centreX, yCentre, zFace + 0.17f),
              mats.Planches, UvPlanches);
        // Appui pierre saillant + linteau bois
        Boite(mur, "Appui fenêtre", new Vector3(largeur + 0.34f, 0.1f, 0.42f),
              new Vector3(centreX, bas - 0.1f, zFace - 0.06f),
              mats.Pierre, UvPierre, collider: true);
        Boite(mur, "Linteau fenêtre", new Vector3(largeur + 0.42f, 0.16f, 0.3f),
              new Vector3(centreX, bas + hauteur + 0.16f, zFace - 0.02f),
              mats.Planches, UvPlanches);
        // Jardinière bois + masse feuillue (texture roche mousse) sous l'appui
        if (hauteur > 1.0f)
        {
            Boite(mur, "Jardinière", new Vector3(largeur + 0.1f, 0.2f, 0.3f),
                  new Vector3(centreX, bas - 0.26f, zFace - 0.1f),
                  mats.Planches, UvPlanches, collider: true);
            Boite(mur, "Feuillage jardinière",
                  new Vector3(largeur + 0.16f, 0.24f, 0.36f),
                  new Vector3(centreX, bas - 0.08f, zFace - 0.1f),
                  mats.Roche, UvRoche);
        }
        if (volets)
            foreach (float cote in new[] { -1f, 1f })
            {
                float vw = largeur * 0.52f;
                Boite(mur, "Volet", new Vector3(vw, hauteur + 0.04f, 0.055f),
                      new Vector3(centreX + cote * (largeur / 2f + vw / 2f + 0.14f),
                                  yCentre, zFace - 0.09f),
                      mats.Planches, UvPlanches,
                      rot: new Vector3(0f, -cote * 14f, 0f),
                      collider: true, tournerUV: true);
            }
    }

    // Porte en retrait : vantail(s) planches verticales, cadre, pentures,
    // poignée. bas = 0 (seuil au niveau du plancher du mur).
    static void Porte(Transform mur, float centreX, float largeur, float hauteur,
                      bool doubleVantail)
    {
        float zFace = -EpMur / 2f;
        if (doubleVantail)
        {
            foreach (float cote in new[] { -1f, 1f })
                Boite(mur, "Vantail porte",
                      new Vector3(largeur / 2f - 0.03f, hauteur - 0.04f, 0.13f),
                      new Vector3(centreX + cote * largeur / 4f, hauteur / 2f, 0.02f),
                      mats.Planches, UvPlanches, collider: true, tournerUV: true);
            Boite(mur, "Battement porte", new Vector3(0.09f, hauteur, 0.06f),
                  new Vector3(centreX, hauteur / 2f, zFace + 0.06f),
                  mats.Planches, UvPlanches, tournerUV: true);
        }
        else
        {
            Boite(mur, "Vantail porte",
                  new Vector3(largeur - 0.05f, hauteur - 0.04f, 0.13f),
                  new Vector3(centreX, hauteur / 2f, 0.02f),
                  mats.Planches, UvPlanches, collider: true, tournerUV: true);
        }
        // Traverses horizontales du vantail (géométrie, pas une texture)
        foreach (float y in new[] { 0.45f, hauteur - 0.45f })
            Boite(mur, "Traverse porte", new Vector3(largeur - 0.16f, 0.17f, 0.05f),
                  new Vector3(centreX, y, zFace + 0.09f),
                  mats.Planches, UvPlanches);
        // Cadre : montants + linteau saillants
        foreach (float cote in new[] { -1f, 1f })
            Boite(mur, "Montant porte", new Vector3(0.17f, hauteur + 0.1f, 0.26f),
                  new Vector3(centreX + cote * (largeur / 2f + 0.07f),
                              hauteur / 2f, zFace + 0.02f),
                  mats.Planches, UvPlanches, collider: true, tournerUV: true);
        Boite(mur, "Linteau porte", new Vector3(largeur + 0.55f, 0.22f, 0.3f),
              new Vector3(centreX, hauteur + 0.16f, zFace),
              mats.Planches, UvPlanches);
        Boite(mur, "Seuil pierre", new Vector3(largeur + 0.3f, 0.09f, 0.5f),
              new Vector3(centreX, 0.02f, zFace - 0.08f),
              mats.Paves, UvPaves, collider: true);
        // Pentures ardoise + poignée(s)
        foreach (float y in new[] { 0.5f, hauteur - 0.5f })
            foreach (float cote in new[] { -1f, 1f })
                Boite(mur, "Penture", new Vector3(0.34f, 0.07f, 0.035f),
                      new Vector3(centreX + cote * (largeur / 2f - 0.2f), y,
                                  zFace + 0.07f),
                      mats.Ardoise, UvArdoise);
        float[] poignees = doubleVantail ? new[] { -0.22f, 0.22f }
                                         : new[] { largeur / 2f - 0.28f };
        foreach (float dx in poignees)
        {
            Boite(mur, "Plaque poignée", new Vector3(0.09f, 0.3f, 0.04f),
                  new Vector3(centreX + dx, 1.05f, zFace + 0.06f),
                  mats.Ardoise, UvArdoise);
            Cylindre(mur, "Poignée", 0.045f, 0.16f,
                     new Vector3(centreX + dx, 1.05f, zFace - 0.03f),
                     mats.Ardoise, UvArdoise, rot: new Vector3(90f, 0f, 0f));
        }
    }

    static void PoteauxAngle(Transform r, float l, float p, float yBase, float hauteur)
    {
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Boite(r, "Poteau d'angle", new Vector3(0.37f, hauteur, 0.37f),
                      new Vector3(sx * (l / 2f - 0.08f), yBase + hauteur / 2f,
                                  sz * (p / 2f - 0.08f)),
                      mats.Planches, UvPlanches, collider: true, tournerUV: true);
    }

    // Bandeau bois saillant tout autour (plancher en encorbellement/sablière)
    static void Bandeau(Transform r, float l, float p, float y)
    {
        Boite(r, "Bandeau devant", new Vector3(l + 0.3f, 0.36f, 0.34f),
              new Vector3(0f, y, -p / 2f + 0.02f), mats.Planches, UvPlanches);
        Boite(r, "Bandeau arrière", new Vector3(l + 0.3f, 0.36f, 0.34f),
              new Vector3(0f, y, p / 2f - 0.02f), mats.Planches, UvPlanches);
        Boite(r, "Bandeau gauche", new Vector3(0.34f, 0.36f, p + 0.3f),
              new Vector3(-l / 2f + 0.02f, y, 0f), mats.Planches, UvPlanches);
        Boite(r, "Bandeau droit", new Vector3(0.34f, 0.36f, p + 0.3f),
              new Vector3(l / 2f - 0.02f, y, 0f), mats.Planches, UvPlanches);
    }

    // ========================================================================
    // Toit à deux pentes : dalles épaisses, débords, sous-toit bois, rives,
    // faîtière, pignons triangulaires épais, corbeaux sous les débords.
    // yEau = haut des murs ; longueur/profondeur = emprise des murs du haut.
    // ========================================================================
    static void Toit(Transform r, float longueur, float profondeur, float yEau,
                     float hauteurToit, Material matToit, float uvToit,
                     Material matPignon, float uvPignon, Material vitre,
                     bool fenetresPignon = true)
    {
        float debordX = 0.92f, debordZ = 1.08f, epDalle = 0.36f;
        float demiPente = profondeur / 2f + debordZ;
        float angle = Mathf.Atan2(hauteurToit, demiPente);
        float angleDeg = angle * Mathf.Rad2Deg;
        float longueurPente = Mathf.Sqrt(demiPente * demiPente +
                                         hauteurToit * hauteurToit) + 0.25f;
        float largeurDalle = longueur + debordX * 2f;
        float yCentre = yEau + hauteurToit / 2f;
        // Plancher de combles : ferme l'attique sous les débords et sert de
        // plafond à l'étage (aucun trou visible sous l'avant-toit)
        Boite(r, "Plancher de combles",
              new Vector3(longueur - 0.1f, 0.12f, profondeur - 0.1f),
              new Vector3(0f, yEau - 0.08f, 0f), mats.Planches, UvPlanches,
              collider: true);

        foreach (float cote in new[] { -1f, 1f })   // -1 devant (-Z), +1 arrière
        {
            float rotX = cote < 0f ? -angleDeg : angleDeg;
            // Normale sortante du pan
            var normale = new Vector3(0f, Mathf.Cos(angle),
                                      cote * Mathf.Sin(angle));
            var centre = new Vector3(0f, yCentre, cote * demiPente / 2f) +
                         normale * (epDalle / 2f - 0.04f);
            Boite(r, cote < 0f ? "Pan de toit devant" : "Pan de toit arrière",
                  new Vector3(largeurDalle, epDalle, longueurPente), centre,
                  matToit, uvToit, rot: new Vector3(rotX, 0f, 0f), collider: true);
            // Sous-toit en planches, visible sous le débord
            Boite(r, "Sous-toit planches",
                  new Vector3(largeurDalle - 0.12f, 0.06f, longueurPente - 0.15f),
                  centre - normale * (epDalle / 2f + 0.035f),
                  mats.Planches, UvPlanches, rot: new Vector3(rotX, 0f, 0f));
            // Rives (planches de rive) aux deux extrémités du pan
            foreach (float sx in new[] { -1f, 1f })
                Boite(r, "Planche de rive",
                      new Vector3(0.13f, 0.38f, longueurPente),
                      new Vector3(sx * (largeurDalle / 2f - 0.05f),
                                  centre.y - 0.05f, centre.z),
                      mats.Planches, UvPlanches, rot: new Vector3(rotX, 0f, 0f));
            // Fascia horizontal au bord du débord
            Boite(r, "Fascia débord",
                  new Vector3(largeurDalle, 0.42f, 0.14f),
                  new Vector3(0f, yEau - 0.04f, cote * (demiPente - 0.02f)),
                  mats.Planches, UvPlanches);
            // Corbeaux bois sous le débord, alignés sur la façade
            int nb = Mathf.Max(3, Mathf.RoundToInt(longueur / 1.7f));
            for (int i = 0; i <= nb; i++)
            {
                float x = Mathf.Lerp(-longueur / 2f + 0.5f, longueur / 2f - 0.5f,
                                     i / (float)nb);
                Boite(r, "Corbeau", new Vector3(0.19f, 0.26f, 1.15f),
                      new Vector3(x, yEau - 0.22f,
                                  cote * (profondeur / 2f + 0.28f)),
                      mats.Planches, UvPlanches);
            }
        }

        // Faîtière : cylindre dans le matériau du toit + embouts
        Cylindre(r, "Faîtière", 0.22f, largeurDalle + 0.1f,
                 new Vector3(0f, yEau + hauteurToit + 0.1f, 0f),
                 matToit, uvToit, rot: new Vector3(0f, 0f, 90f), collider: true);
        foreach (float sx in new[] { -1f, 1f })
            Cylindre(r, "Embout faîtière", 0.21f, 0.22f,
                     new Vector3(sx * (largeurDalle / 2f + 0.08f),
                                 yEau + hauteurToit + 0.1f, 0f),
                     mats.Planches, UvPlanches, rot: new Vector3(0f, 0f, 90f));

        // Pignons triangulaires épais + petite fenêtre de comble
        foreach (float sx in new[] { -1f, 1f })
        {
            float x = sx * (longueur / 2f - EpMur / 2f);
            Pignon(r, "Pignon", EpMur, profondeur - 0.05f, hauteurToit - 0.06f,
                   new Vector3(x, yEau, 0f), matPignon, uvPignon, collider: true);
            if (fenetresPignon)
            {
                var groupe = Nouveau(r, "Fenêtre de pignon",
                    new Vector3(sx * (longueur / 2f + 0.17f), yEau + 0.55f, 0f),
                    new Vector3(0f, sx < 0f ? 90f : -90f, 0f));
                Fenetre(groupe.transform, 0f, 0f, 0.68f, 0.88f, vitre, false,
                        epaisseur: 0.14f);
            }
        }
    }

    // Lucarne volumétrique : joues, fenêtre frontale, mini-toit à deux pentes
    // qui rentre dans le pan principal.
    static void Lucarne(Transform r, float x, float profondeur, float yEau,
                        float hauteurToit, Material matMur, float uvMur,
                        Material matToit, float uvToit, Material vitre)
    {
        float zFace = -(profondeur / 2f + 0.42f);
        float yBase = yEau - 0.35f, yHaut = yEau + Mathf.Min(1.75f, hauteurToit * 0.55f);
        var g = Nouveau(r, "Lucarne", new Vector3(x, 0f, 0f), Vector3.zero).transform;
        Boite(g, "Corps lucarne", new Vector3(1.3f, yHaut - yBase, 1.9f),
              new Vector3(0f, (yBase + yHaut) / 2f, zFace + 0.95f),
              matMur, uvMur, collider: true);
        var groupeFenetre = Nouveau(g, "Fenêtre lucarne",
            new Vector3(0f, yEau + 0.28f, zFace - 0.16f), Vector3.zero);
        Fenetre(groupeFenetre.transform, 0f, 0f, 0.78f, 1.05f, vitre, false,
                epaisseur: 0.14f);
        // Mini-toit : deux dalles + pignon frontal + faîtière le long de Z
        float angleDeg = 40f;
        foreach (float cote in new[] { -1f, 1f })
            Boite(g, "Pan lucarne", new Vector3(1.02f, 0.15f, 2.35f),
                  new Vector3(cote * 0.4f, yHaut + 0.34f, zFace + 1.02f),
                  matToit, uvToit, rot: new Vector3(0f, 0f, cote * angleDeg),
                  collider: true);
        var pignon = Pignon(g, "Pignon lucarne", 0.16f, 1.34f, 0.62f,
                            new Vector3(0f, yHaut, zFace + 0.1f),
                            matMur, uvMur, collider: false);
        pignon.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
        Cylindre(g, "Faîtière lucarne", 0.1f, 2.4f,
                 new Vector3(0f, yHaut + 0.68f, zFace + 1.02f),
                 matToit, uvToit, rot: new Vector3(90f, 0f, 0f));
        foreach (float cote in new[] { -1f, 1f })
            Boite(g, "Joue lucarne", new Vector3(0.12f, 0.5f, 2.1f),
                  new Vector3(cote * 0.68f, yHaut + 0.12f, zFace + 1.0f),
                  mats.Planches, UvPlanches);
    }

    // Cheminée pierre traversant le faîte : fût, couronnement, conduit
    static void Cheminee(Transform r, float x, float yEau, float hauteurToit)
    {
        float yBas = yEau - 0.6f;
        float yHaut = yEau + hauteurToit + 1.05f;
        Boite(r, "Fût cheminée", new Vector3(0.98f, yHaut - yBas, 0.98f),
              new Vector3(x, (yBas + yHaut) / 2f, 0f),
              mats.Pierre, UvPierre, collider: true);
        Boite(r, "Solin cheminée", new Vector3(1.3f, 0.32f, 1.3f),
              new Vector3(x, yEau + hauteurToit - 0.28f, 0f),
              mats.Ardoise, UvArdoise);
        Boite(r, "Couronnement cheminée", new Vector3(1.28f, 0.2f, 1.28f),
              new Vector3(x, yHaut + 0.1f, 0f), mats.Paves, UvPaves,
              collider: true);
        Cylindre(r, "Conduit cheminée", 0.31f, 0.42f,
                 new Vector3(x, yHaut + 0.4f, 0f), mats.Ardoise, UvArdoise,
                 collider: true);
        Cylindre(r, "Bouche conduit", 0.24f, 0.06f,
                 new Vector3(x, yHaut + 0.62f, 0f), mats.VitreFroide, UvArdoise);
    }

    // Tour de la mairie sur le faîte : fût pierre, blason peint en image,
    // beffroi ouvert à colonnes, flèche pyramidale ardoise, épi.
    static void TourMairie(Transform r, float yEau, float hauteurToit)
    {
        float yBase = yEau + hauteurToit - 1.15f;
        var g = Nouveau(r, "Tour mairie", new Vector3(0f, 0f, 0f),
                        Vector3.zero).transform;
        Boite(g, "Fût tour", new Vector3(2.7f, 2.5f, 2.7f),
              new Vector3(0f, yBase + 1.25f, 0f), mats.Pierre, UvPierre,
              collider: true);
        Boite(g, "Corniche tour", new Vector3(3.15f, 0.26f, 3.15f),
              new Vector3(0f, yBase + 2.62f, 0f), mats.Paves, UvPaves,
              collider: true);
        // Blason peint frontal (image enseigne mairie) + fenêtre du fût
        Boite(g, "Panneau blason", new Vector3(1.5f, 1.5f, 0.12f),
              new Vector3(0f, yBase + 1.55f, -1.38f), mats.Planches, UvPlanches);
        PanneauImage(g, "Blason mairie image", 1.46f, 1.46f,
                     new Vector3(0f, yBase + 1.55f, -1.46f),
                     mats.EnseigneMairie, false);
        var groupeFenetre = Nouveau(g, "Fenêtre tour",
            new Vector3(0f, yBase + 0.25f, -1.52f), Vector3.zero);
        Fenetre(groupeFenetre.transform, 0f, 0f, 0.62f, 0.85f,
                mats.VitreChaude, false, epaisseur: 0.14f);
        // Beffroi : colonnes d'angle, noyau sombre en retrait, entablement
        float yBeffroi = yBase + 2.75f;
        Boite(g, "Noyau beffroi", new Vector3(1.7f, 1.55f, 1.7f),
              new Vector3(0f, yBeffroi + 0.78f, 0f), mats.Ardoise, UvArdoise,
              collider: true);
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Cylindre(g, "Colonne beffroi", 0.17f, 1.6f,
                         new Vector3(sx * 1.18f, yBeffroi + 0.8f, sz * 1.18f),
                         mats.Pierre, UvPierre, collider: true);
        Boite(g, "Entablement beffroi", new Vector3(3.0f, 0.28f, 3.0f),
              new Vector3(0f, yBeffroi + 1.72f, 0f), mats.Pierre, UvPierre,
              collider: true);
        Pyramide(g, "Flèche tour", 3.35f, 3.35f, 2.35f,
                 new Vector3(0f, yBeffroi + 1.86f, 0f),
                 mats.Ardoise, UvArdoise, collider: true);
        Cylindre(g, "Épi tour", 0.07f, 0.85f,
                 new Vector3(0f, yBeffroi + 4.55f, 0f),
                 mats.Ardoise, UvArdoise);
        Cylindre(g, "Boule épi", 0.16f, 0.32f,
                 new Vector3(0f, yBeffroi + 4.35f, 0f),
                 mats.Ardoise, UvArdoise);
    }

    // ========================================================================
    // Porche (auberge/taverne/maison) ou portique à colonnes (mairie)
    // ========================================================================
    static void Porche(Transform r, Spec s, float profondeur, float sol)
    {
        float zMur = -profondeur / 2f;
        float zFront = zMur - s.PorcheProfondeur;
        float x0 = s.PorcheX - s.PorcheLongueur / 2f;
        float x1 = s.PorcheX + s.PorcheLongueur / 2f;
        float hauteurPoteau = s.Portique ? 3.05f : 2.45f;
        float yHautPoteau = sol + hauteurPoteau;

        // Terrasse planches sur fondation pierre
        Boite(r, "Fondation porche",
              new Vector3(s.PorcheLongueur + 0.35f, sol - 0.06f,
                          s.PorcheProfondeur + 0.3f),
              new Vector3(s.PorcheX, (sol - 0.06f) / 2f,
                          zMur - s.PorcheProfondeur / 2f),
              mats.Pierre, UvPierre, collider: true);
        Boite(r, "Terrasse porche",
              new Vector3(s.PorcheLongueur + 0.45f, 0.12f,
                          s.PorcheProfondeur + 0.4f),
              new Vector3(s.PorcheX, sol - 0.02f,
                          zMur - s.PorcheProfondeur / 2f),
              mats.Planches, UvPlanches, collider: true);
        Marches(r, s.PorteX, zFront - 0.18f, sol, s.PorteLargeur + 0.9f);

        // Poteaux (bois) ou colonnes (pierre, mairie) + contrefiches
        var xsPoteaux = new List<float> { x0 + 0.28f, x1 - 0.28f };
        // Poteaux intermédiaires seulement sur les longs porches (auberge/
        // taverne) : au portique de la mairie ils bloqueraient la double porte
        if (s.PorcheLongueur > 7f)
        {
            xsPoteaux.Add(s.PorcheX - s.PorcheLongueur / 6f);
            xsPoteaux.Add(s.PorcheX + s.PorcheLongueur / 6f);
        }
        foreach (float x in xsPoteaux)
        {
            if (s.Portique)
            {
                Cylindre(r, "Colonne portique", 0.24f, hauteurPoteau,
                         new Vector3(x, sol + hauteurPoteau / 2f, zFront + 0.3f),
                         mats.Pierre, UvPierre, collider: true);
                Boite(r, "Base colonne", new Vector3(0.62f, 0.22f, 0.62f),
                      new Vector3(x, sol + 0.11f, zFront + 0.3f),
                      mats.Paves, UvPaves, collider: true);
                Boite(r, "Chapiteau colonne", new Vector3(0.62f, 0.2f, 0.62f),
                      new Vector3(x, yHautPoteau - 0.02f, zFront + 0.3f),
                      mats.Paves, UvPaves);
            }
            else
            {
                Boite(r, "Dé pierre poteau", new Vector3(0.52f, 0.34f, 0.52f),
                      new Vector3(x, sol + 0.1f, zFront + 0.28f),
                      mats.Pierre, UvPierre, collider: true);
                Boite(r, "Poteau porche", new Vector3(0.31f, hauteurPoteau, 0.31f),
                      new Vector3(x, sol + hauteurPoteau / 2f, zFront + 0.28f),
                      mats.Planches, UvPlanches, collider: true, tournerUV: true);
                Boite(r, "Contrefiche porche", new Vector3(0.15f, 0.95f, 0.15f),
                      new Vector3(x, yHautPoteau - 0.42f, zFront + 0.62f),
                      mats.Planches, UvPlanches,
                      rot: new Vector3(45f, 0f, 0f), tournerUV: true);
                foreach (float sx in new[] { -1f, 1f })
                    Boite(r, "Contrefiche latérale", new Vector3(0.13f, 0.85f, 0.13f),
                          new Vector3(x + sx * 0.34f, yHautPoteau - 0.4f,
                                      zFront + 0.28f),
                          mats.Planches, UvPlanches,
                          rot: new Vector3(0f, 0f, sx * 45f), tournerUV: true);
            }
        }
        Boite(r, "Poutre porche",
              new Vector3(s.PorcheLongueur + 0.25f, 0.28f, 0.28f),
              new Vector3(s.PorcheX, yHautPoteau + 0.12f, zFront + 0.28f),
              mats.Planches, UvPlanches, collider: true);

        if (s.Portique)
        {
            // Fronton triangulaire + deux pans, faîte le long de Z
            float yBaseFronton = yHautPoteau + 0.26f;
            var fronton = Pignon(r, "Fronton portique", 0.24f,
                                 s.PorcheLongueur + 0.5f, 1.05f,
                                 new Vector3(s.PorcheX, yBaseFronton, zFront + 0.28f),
                                 mats.Colombage, UvColombage, collider: true);
            fronton.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            float demi = s.PorcheLongueur / 2f + 0.45f;
            float pente = Mathf.Sqrt(demi * demi + 1.05f * 1.05f);
            float angleDeg = Mathf.Atan2(1.05f, demi) * Mathf.Rad2Deg;
            foreach (float cote in new[] { -1f, 1f })
                Boite(r, "Pan portique",
                      new Vector3(pente, 0.18f, s.PorcheProfondeur + 0.95f),
                      new Vector3(s.PorcheX + cote * demi / 2f,
                                  yBaseFronton + 0.58f,
                                  zMur - s.PorcheProfondeur / 2f + 0.12f),
                      s.Toit, s.UvToit, rot: new Vector3(0f, 0f, cote * angleDeg),
                      collider: true);
            Cylindre(r, "Faîtière portique", 0.13f, s.PorcheProfondeur + 1.0f,
                     new Vector3(s.PorcheX, yBaseFronton + 1.16f,
                                 zMur - s.PorcheProfondeur / 2f + 0.12f),
                     s.Toit, s.UvToit, rot: new Vector3(90f, 0f, 0f));
        }
        else
        {
            // Auvent à un pan, dalle épaisse + sous-toit + fascia
            float chute = 0.52f;
            float course = s.PorcheProfondeur + 0.75f;
            float angle = Mathf.Atan2(chute, course);
            float longueurPente = Mathf.Sqrt(course * course + chute * chute);
            var centre = new Vector3(s.PorcheX,
                                     yHautPoteau + 0.26f + chute / 2f,
                                     zMur - course / 2f + 0.32f);
            Boite(r, "Auvent porche",
                  new Vector3(s.PorcheLongueur + 0.95f, 0.28f, longueurPente),
                  centre, s.Toit, s.UvToit,
                  rot: new Vector3(-angle * Mathf.Rad2Deg, 0f, 0f),
                  collider: true);
            Boite(r, "Sous-auvent planches",
                  new Vector3(s.PorcheLongueur + 0.7f, 0.055f, longueurPente - 0.12f),
                  centre + new Vector3(0f, -0.13f, 0.02f),
                  mats.Planches, UvPlanches,
                  rot: new Vector3(-angle * Mathf.Rad2Deg, 0f, 0f));
            Boite(r, "Fascia auvent",
                  new Vector3(s.PorcheLongueur + 0.95f, 0.36f, 0.13f),
                  new Vector3(s.PorcheX, yHautPoteau + 0.2f, zFront - 0.42f),
                  mats.Planches, UvPlanches);
        }

        // Garde-corps latéraux + segments frontaux (passage central libre)
        if (s.PorcheLongueur > 4.6f)
        {
            foreach (float cote in new[] { -1f, 1f })
            {
                float x = s.PorcheX + cote * (s.PorcheLongueur / 2f - 0.12f);
                GardeCorps(r, new Vector3(x, sol, zFront + 0.3f),
                           new Vector3(x, sol, zMur + 0.15f));
                float xPassage = s.PorteX + cote * (s.PorteLargeur / 2f + 0.75f);
                GardeCorps(r, new Vector3(xPassage, sol, zFront + 0.28f),
                           new Vector3(x, sol, zFront + 0.28f));
            }
        }
        Lanterne(r, new Vector3(s.PorteX - s.PorteLargeur / 2f - 0.55f,
                                sol + 2.15f, zMur - 0.32f));
        Lanterne(r, new Vector3(s.PorteX + s.PorteLargeur / 2f + 0.55f,
                                sol + 2.15f, zMur - 0.32f));
    }

    static void GardeCorps(Transform r, Vector3 a, Vector3 b)
    {
        Vector3 milieu = (a + b) / 2f;
        float longueur = Vector3.Distance(a, b);
        if (longueur < 0.35f) return;
        float yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;
        var g = Nouveau(r, "Garde-corps", milieu, new Vector3(0f, yaw, 0f)).transform;
        Boite(g, "Main courante", new Vector3(0.09f, 0.09f, longueur),
              new Vector3(0f, 0.92f, 0f), mats.Planches, UvPlanches,
              collider: true);
        Boite(g, "Lisse basse", new Vector3(0.07f, 0.07f, longueur),
              new Vector3(0f, 0.18f, 0f), mats.Planches, UvPlanches);
        int nb = Mathf.Max(2, Mathf.RoundToInt(longueur / 0.42f));
        for (int i = 0; i <= nb; i++)
        {
            float z = Mathf.Lerp(-longueur / 2f + 0.08f, longueur / 2f - 0.08f,
                                 i / (float)nb);
            Boite(g, "Balustre", new Vector3(0.065f, 0.86f, 0.065f),
                  new Vector3(0f, 0.48f, z), mats.Planches, UvPlanches,
                  tournerUV: true);
        }
    }

    // Marches en pavés descendant vers -Z depuis le seuil (zSeuil, hauteur sol)
    static void Marches(Transform r, float centreX, float zSeuil, float sol,
                        float largeur)
    {
        Boite(r, "Marche haute", new Vector3(largeur, sol * 0.66f, 0.42f),
              new Vector3(centreX, sol * 0.33f, zSeuil - 0.2f),
              mats.Paves, UvPaves, collider: true);
        Boite(r, "Marche basse", new Vector3(largeur + 0.25f, sol * 0.34f, 0.42f),
              new Vector3(centreX, sol * 0.17f, zSeuil - 0.6f),
              mats.Paves, UvPaves, collider: true);
    }

    // Enseigne suspendue : poteau, potence, panneau peint (image générée
    // enseigne_*.png, icône lisible des deux côtés, jamais vierge).
    static void Enseigne(Transform r, float x, float z, Material image,
                         string nom = "Enseigne peinte")
    {
        var g = Nouveau(r, nom,
                        new Vector3(x, 0f, z), Vector3.zero).transform;
        Cylindre(g, "Poteau enseigne", 0.11f, 3.5f, new Vector3(0f, 1.75f, 0f),
                 mats.Planches, UvPlanches, collider: true);
        Boite(g, "Base enseigne", new Vector3(0.55f, 0.3f, 0.55f),
              new Vector3(0f, 0.15f, 0f), mats.Pierre, UvPierre, collider: true);
        Boite(g, "Potence enseigne", new Vector3(1.5f, 0.13f, 0.13f),
              new Vector3(-0.62f, 3.32f, 0f), mats.Planches, UvPlanches);
        Boite(g, "Contrefiche enseigne", new Vector3(0.09f, 1.05f, 0.09f),
              new Vector3(-0.55f, 2.95f, 0f), mats.Planches, UvPlanches,
              rot: new Vector3(0f, 0f, -48f), tournerUV: true);
        foreach (float dx in new[] { -1.18f, -0.42f })
            Cylindre(g, "Chaîne enseigne", 0.022f, 0.34f,
                     new Vector3(dx, 3.1f, 0f), mats.Ardoise, UvArdoise);
        Boite(g, "Panneau enseigne", new Vector3(1.08f, 1.02f, 0.07f),
              new Vector3(-0.8f, 2.42f, 0f), mats.Planches, UvPlanches,
              collider: true);
        if (image != null)
        {
            PanneauImage(g, "Enseigne image devant", 1.04f, 0.98f,
                         new Vector3(-0.8f, 2.42f, -0.045f), image, false);
            PanneauImage(g, "Enseigne image arrière", 1.04f, 0.98f,
                         new Vector3(-0.8f, 2.42f, 0.045f), image, true);
        }
        foreach (float dy in new[] { -0.55f, 0.55f })
            Boite(g, "Cadre enseigne", new Vector3(1.2f, 0.1f, 0.11f),
                  new Vector3(-0.8f, 2.42f + dy, 0f), mats.Planches, UvPlanches);
        foreach (float dx in new[] { -1.38f, -0.22f })
            Boite(g, "Cadre enseigne côté", new Vector3(0.1f, 1.16f, 0.11f),
                  new Vector3(dx, 2.42f, 0f), mats.Planches, UvPlanches,
                  tournerUV: true);
        Cylindre(g, "Boule poteau", 0.15f, 0.3f, new Vector3(0f, 3.62f, 0f),
                 mats.Planches, UvPlanches);
    }

    // Consoles sous l'encorbellement : rangées avant/arrière, bois sombre.
    static void ConsolesEncorbellement(Transform r, float l, float p, float yEtage)
    {
        int nb = Mathf.Max(3, Mathf.RoundToInt(l / 1.6f));
        for (int i = 0; i <= nb; i++)
        {
            float x = Mathf.Lerp(-l / 2f + 0.55f, l / 2f - 0.55f, i / (float)nb);
            foreach (float sz in new[] { -1f, 1f })
                Boite(r, "Console encorbellement", new Vector3(0.17f, 0.62f, 0.17f),
                      new Vector3(x, yEtage - 0.42f, sz * (p / 2f + 0.02f)),
                      mats.Planches, UvPlanches,
                      rot: new Vector3(sz * 38f, 0f, 0f), tournerUV: true);
        }
    }

    // Cour dense façon référence : grappes tonneaux/caisses aux coins de
    // façade (passage porte/porche libre), pile de bois contre le mur latéral.
    static void CourProps(Transform r, float l, float p)
    {
        float zf = -p / 2f;
        Tonneau(r, new Vector3(-l / 2f + 0.75f, 0f, zf - 0.85f));
        Tonneau(r, new Vector3(-l / 2f + 1.5f, 0f, zf - 0.62f));
        Tonneau(r, new Vector3(-l / 2f + 1.12f, 0f, zf - 1.5f));
        Caisse(r, new Vector3(-l / 2f + 2.35f, 0f, zf - 0.8f), 14f);
        Caisse(r, new Vector3(-l / 2f + 2.3f, 0.72f, zf - 0.78f), -9f);
        Caisse(r, new Vector3(l / 2f - 0.8f, 0f, zf - 0.8f), 18f);
        Caisse(r, new Vector3(l / 2f - 1.62f, 0f, zf - 0.7f), -6f);
        Tonneau(r, new Vector3(l / 2f - 0.72f, 0f, zf - 1.62f));
        PileBois(r, new Vector3(l / 2f + 0.55f, 0f, 0.6f), 90f);
        PileBois(r, new Vector3(-l / 2f - 0.55f, 0f, -0.4f), 90f);
    }

    // Pile de rondins empilés (pyramide) contre un mur.
    static void PileBois(Transform r, Vector3 pos, float yawDeg)
    {
        var g = Nouveau(r, "Pile de bois", pos, new Vector3(0f, yawDeg, 0f)).transform;
        int[] rangees = { 4, 3, 2 };
        for (int rang = 0; rang < rangees.Length; rang++)
            for (int i = 0; i < rangees[rang]; i++)
            {
                float x = (i - (rangees[rang] - 1) / 2f) * 0.34f;
                Cylindre(g, "Rondin", 0.16f, 1.7f,
                         new Vector3(x, 0.17f + rang * 0.29f, 0f),
                         mats.Planches, UvPlanches,
                         rot: new Vector3(90f, 0f, 0f), collider: rang == 0);
            }
        foreach (float sx in new[] { -1f, 1f })
            Boite(g, "Piquet pile de bois", new Vector3(0.09f, 1.05f, 0.09f),
                  new Vector3(sx * 0.78f, 0.52f, 0.8f), mats.Planches,
                  UvPlanches, tournerUV: true);
    }

    // Panneau image UV 0-1 (vitre chaude, enseigne) : quad face -Z, ou
    // retourné face +Z si verso. Le design est l'image, le code assemble.
    static void PanneauImage(Transform parent, string nom, float largeur,
                             float hauteur, Vector3 pos, Material mat, bool verso)
    {
        Piece(parent, nom, MeshPanneau(largeur, hauteur), mat, pos,
              verso ? new Vector3(0f, 180f, 0f) : Vector3.zero);
    }

    static Mesh MeshPanneau(float largeur, float hauteur)
    {
        string nom = "panneau_" + Cle(largeur) + "_" + Cle(hauteur);
        return ObtenirMesh(nom, cle =>
        {
            float x = largeur / 2f, y = hauteur / 2f;
            var f = new FabriqueMesh();
            f.Sommets.Add(new Vector3(-x, -y, 0f));
            f.Sommets.Add(new Vector3(-x, y, 0f));
            f.Sommets.Add(new Vector3(x, y, 0f));
            f.Sommets.Add(new Vector3(x, -y, 0f));
            f.Uvs.Add(new Vector2(0f, 0f));
            f.Uvs.Add(new Vector2(0f, 1f));
            f.Uvs.Add(new Vector2(1f, 1f));
            f.Uvs.Add(new Vector2(1f, 0f));
            f.Triangles.AddRange(new[] { 0, 1, 2, 0, 2, 3 });
            return f.Terminer(cle);
        });
    }

    static void Tonneau(Transform r, Vector3 pos)
    {
        var g = Nouveau(r, "Tonneau", pos, Vector3.zero).transform;
        Cylindre(g, "Corps tonneau", 0.36f, 0.92f, new Vector3(0f, 0.46f, 0f),
                 mats.Planches, UvPlanches, collider: true);
        Cylindre(g, "Ventre tonneau", 0.4f, 0.34f, new Vector3(0f, 0.46f, 0f),
                 mats.Planches, UvPlanches);
        foreach (float y in new[] { 0.16f, 0.76f })
            Cylindre(g, "Cercle tonneau", 0.385f, 0.07f, new Vector3(0f, y, 0f),
                     mats.Ardoise, UvArdoise);
        Cylindre(g, "Dessus tonneau", 0.34f, 0.05f, new Vector3(0f, 0.94f, 0f),
                 mats.Planches, UvPlanches);
    }

    static void Caisse(Transform r, Vector3 pos, float yawDeg)
    {
        var g = Nouveau(r, "Caisse", pos, new Vector3(0f, yawDeg, 0f)).transform;
        Boite(g, "Corps caisse", new Vector3(0.72f, 0.72f, 0.72f),
              new Vector3(0f, 0.36f, 0f), mats.Planches, UvPlanches,
              collider: true);
        foreach (float y in new[] { 0.08f, 0.64f })
        {
            Boite(g, "Batten caisse", new Vector3(0.78f, 0.1f, 0.06f),
                  new Vector3(0f, y, -0.37f), mats.Planches, UvPlanches);
            Boite(g, "Batten caisse", new Vector3(0.78f, 0.1f, 0.06f),
                  new Vector3(0f, y, 0.37f), mats.Planches, UvPlanches);
            Boite(g, "Batten caisse", new Vector3(0.06f, 0.1f, 0.78f),
                  new Vector3(-0.37f, y, 0f), mats.Planches, UvPlanches);
            Boite(g, "Batten caisse", new Vector3(0.06f, 0.1f, 0.78f),
                  new Vector3(0.37f, y, 0f), mats.Planches, UvPlanches);
        }
    }

    // Lanterne géométrique à vitre chaude émissive (pas de PointLight ici :
    // l'éclairage réel relève du volet lumière de la scène).
    static void Lanterne(Transform r, Vector3 pos)
    {
        var g = Nouveau(r, "Lanterne", pos, Vector3.zero).transform;
        Boite(g, "Support lanterne", new Vector3(0.07f, 0.07f, 0.42f),
              new Vector3(0f, 0.32f, 0.16f), mats.Ardoise, UvArdoise);
        Cylindre(g, "Chaîne lanterne", 0.02f, 0.22f, new Vector3(0f, 0.2f, 0f),
                 mats.Ardoise, UvArdoise);
        Pyramide(g, "Chapeau lanterne", 0.42f, 0.42f, 0.2f,
                 new Vector3(0f, 0.1f, 0f), mats.Ardoise, UvArdoise,
                 collider: false);
        Boite(g, "Vitre lanterne", new Vector3(0.24f, 0.34f, 0.24f),
              new Vector3(0f, -0.1f, 0f), mats.VitreChaude, UvArdoise);
        Boite(g, "Base lanterne", new Vector3(0.32f, 0.06f, 0.32f),
              new Vector3(0f, -0.3f, 0f), mats.Ardoise, UvArdoise);
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Boite(g, "Montant lanterne", new Vector3(0.045f, 0.38f, 0.045f),
                      new Vector3(sx * 0.14f, -0.1f, sz * 0.14f),
                      mats.Ardoise, UvArdoise, tournerUV: true);
    }

    // ========================================================================
    // Pièces élémentaires (géométrie assemblée, UV en échelle métrique)
    // ========================================================================
    static GameObject Nouveau(Transform parent, string nom, Vector3 pos, Vector3 rotEuler)
    {
        var go = new GameObject(nom);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(rotEuler);
        return go;
    }

    static GameObject Piece(Transform parent, string nom, Mesh mesh, Material mat,
                            Vector3 pos, Vector3 rotEuler)
    {
        var go = Nouveau(parent, nom, pos, rotEuler);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var rendu = go.AddComponent<MeshRenderer>();
        rendu.sharedMaterial = mat;
        rendu.shadowCastingMode = ShadowCastingMode.On;
        rendu.receiveShadows = true;
        // PERF/LOD : fusion statique des pieces de batiment (murs/toits/
        // porches fixes, ~9 materiaux partages) ; pieces editables dans
        // l'editeur, fusion recalculee au build. Aucun visuel change.
        // Inline (module PerfLod absent du projet PC de Dave, CS0234
        // constate en QA directe 2026-12-15) : batching statique seul.
        GameObjectUtility.SetStaticEditorFlags(go,
            GameObjectUtility.GetStaticEditorFlags(go) |
            StaticEditorFlags.BatchingStatic);
        return go;
    }

    static GameObject Boite(Transform parent, string nom, Vector3 taille, Vector3 pos,
        Material mat, float uvParMetre, Vector3 rot = default, bool collider = false,
        bool tournerUV = false)
    {
        var go = Piece(parent, nom, MeshBoite(taille, uvParMetre, tournerUV), mat,
                       pos, rot);
        if (collider) go.AddComponent<BoxCollider>().size = taille;
        return go;
    }

    static GameObject Cylindre(Transform parent, string nom, float rayon, float hauteur,
        Vector3 pos, Material mat, float uvParMetre, Vector3 rot = default,
        bool collider = false)
    {
        var go = Piece(parent, nom, MeshCylindre(rayon, hauteur, uvParMetre), mat,
                       pos, rot);
        if (collider)
        {
            var cap = go.AddComponent<CapsuleCollider>();
            cap.radius = rayon;
            cap.height = Mathf.Max(hauteur, rayon * 2f);
            cap.direction = 1;    // axe Y local
        }
        return go;
    }

    // Prisme triangulaire : épaisseur le long de X, base le long de Z,
    // sommet centré en haut. Origine au centre de la base.
    static GameObject Pignon(Transform parent, string nom, float epaisseur,
        float baseLargeur, float hauteur, Vector3 pos, Material mat,
        float uvParMetre, bool collider)
    {
        var go = Piece(parent, nom,
                       MeshPignon(epaisseur, baseLargeur, hauteur, uvParMetre),
                       mat, pos, Vector3.zero);
        if (collider)
        {
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(epaisseur, hauteur, baseLargeur);
            bc.center = new Vector3(0f, hauteur / 2f, 0f);
        }
        return go;
    }

    static GameObject Pyramide(Transform parent, string nom, float baseX, float baseZ,
        float hauteur, Vector3 pos, Material mat, float uvParMetre, bool collider)
    {
        var go = Piece(parent, nom, MeshPyramide(baseX, baseZ, hauteur, uvParMetre),
                       mat, pos, Vector3.zero);
        if (collider)
        {
            var bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(baseX, hauteur, baseZ);
            bc.center = new Vector3(0f, hauteur / 2f, 0f);
        }
        return go;
    }

    // --- Accumulateur de mesh : faces plates, UV proportionnelles aux mètres
    sealed class FabriqueMesh
    {
        public readonly List<Vector3> Sommets = new List<Vector3>();
        public readonly List<Vector2> Uvs = new List<Vector2>();
        public readonly List<int> Triangles = new List<int>();

        // Quad a-b-c-d (ordre antihoraire vu de l'extérieur). UV : u le long
        // de a->b, v le long de a->d, en mètres * uvParMetre.
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float uvParMetre,
                         bool tournerUV = false)
        {
            int i = Sommets.Count;
            float u = Vector3.Distance(a, b) * uvParMetre;
            float v = Vector3.Distance(a, d) * uvParMetre;
            Sommets.Add(a); Sommets.Add(b); Sommets.Add(c); Sommets.Add(d);
            if (tournerUV)
            {
                Uvs.Add(new Vector2(0f, 0f)); Uvs.Add(new Vector2(0f, u));
                Uvs.Add(new Vector2(v, u)); Uvs.Add(new Vector2(v, 0f));
            }
            else
            {
                Uvs.Add(new Vector2(0f, 0f)); Uvs.Add(new Vector2(u, 0f));
                Uvs.Add(new Vector2(u, v)); Uvs.Add(new Vector2(0f, v));
            }
            Triangles.Add(i); Triangles.Add(i + 1); Triangles.Add(i + 2);
            Triangles.Add(i); Triangles.Add(i + 2); Triangles.Add(i + 3);
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c,
                             Vector2 uvA, Vector2 uvB, Vector2 uvC)
        {
            int i = Sommets.Count;
            Sommets.Add(a); Sommets.Add(b); Sommets.Add(c);
            Uvs.Add(uvA); Uvs.Add(uvB); Uvs.Add(uvC);
            Triangles.Add(i); Triangles.Add(i + 1); Triangles.Add(i + 2);
        }

        public Mesh Terminer(string nom)
        {
            var mesh = new Mesh { name = nom };
            mesh.SetVertices(Sommets);
            mesh.SetUVs(0, Uvs);
            mesh.SetTriangles(Triangles, 0);
            mesh.RecalculateNormals();    // sommets dédoublés -> faces plates
            mesh.RecalculateTangents();   // requis pour les normal maps URP
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    static string Cle(float v)
    {
        return v.ToString("F3", CultureInfo.InvariantCulture)
                .Replace("-", "m").Replace(".", "_");
    }

    // Mesh déterministe sauvegardé en asset (survit à la sauvegarde de scène,
    // contrairement à un mesh créé en mémoire dans l'éditeur).
    static Mesh ObtenirMesh(string nom, Func<string, Mesh> fabrique)
    {
        string cle = "v" + VersionMesh + "_" + nom;
        Mesh mesh;
        if (CacheMesh.TryGetValue(cle, out mesh) && mesh != null) return mesh;
        AssurerDossier(DossierGenere + "/Meshes");
        string chemin = DossierGenere + "/Meshes/" + cle + ".asset";
        mesh = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
        if (mesh == null)
        {
            mesh = fabrique(cle);
            AssetDatabase.CreateAsset(mesh, chemin);
        }
        CacheMesh[cle] = mesh;
        return mesh;
    }

    static Mesh MeshBoite(Vector3 t, float uv, bool tournerUV)
    {
        string nom = "boite_" + Cle(t.x) + "_" + Cle(t.y) + "_" + Cle(t.z) +
                     "_" + Cle(uv) + (tournerUV ? "_tourne" : "");
        return ObtenirMesh(nom, cle =>
        {
            float x = t.x / 2f, y = t.y / 2f, z = t.z / 2f;
            var f = new FabriqueMesh();
            // Devant (-Z), arrière (+Z), gauche (-X), droite (+X), haut, bas
            f.Quad(new Vector3(-x, -y, -z), new Vector3(-x, y, -z),
                   new Vector3(x, y, -z), new Vector3(x, -y, -z), uv, tournerUV);
            f.Quad(new Vector3(-x, -y, z), new Vector3(x, -y, z),
                   new Vector3(x, y, z), new Vector3(-x, y, z), uv, tournerUV);
            f.Quad(new Vector3(-x, -y, -z), new Vector3(-x, -y, z),
                   new Vector3(-x, y, z), new Vector3(-x, y, -z), uv, tournerUV);
            f.Quad(new Vector3(x, -y, z), new Vector3(x, -y, -z),
                   new Vector3(x, y, -z), new Vector3(x, y, z), uv, tournerUV);
            f.Quad(new Vector3(-x, y, z), new Vector3(x, y, z),
                   new Vector3(x, y, -z), new Vector3(-x, y, -z), uv, tournerUV);
            f.Quad(new Vector3(-x, -y, -z), new Vector3(x, -y, -z),
                   new Vector3(x, -y, z), new Vector3(-x, -y, z), uv, tournerUV);
            return f.Terminer(cle);
        });
    }

    static Mesh MeshCylindre(float rayon, float hauteur, float uv)
    {
        string nom = "cylindre_" + Cle(rayon) + "_" + Cle(hauteur) + "_" + Cle(uv);
        return ObtenirMesh(nom, cle =>
        {
            const int segments = 16;
            float h = hauteur / 2f;
            var f = new FabriqueMesh();
            for (int i = 0; i < segments; i++)
            {
                float a0 = i / (float)segments * Mathf.PI * 2f;
                float a1 = (i + 1) / (float)segments * Mathf.PI * 2f;
                var bas0 = new Vector3(Mathf.Cos(a0) * rayon, -h, Mathf.Sin(a0) * rayon);
                var bas1 = new Vector3(Mathf.Cos(a1) * rayon, -h, Mathf.Sin(a1) * rayon);
                var haut0 = new Vector3(bas0.x, h, bas0.z);
                var haut1 = new Vector3(bas1.x, h, bas1.z);
                // u le long de la hauteur, v autour : planches = douelles
                f.Quad(bas0, haut0, haut1, bas1, uv);
                var centreHaut = new Vector3(0f, h, 0f);
                var centreBas = new Vector3(0f, -h, 0f);
                f.Triangle(centreHaut, haut1, haut0,
                           new Vector2(0.5f, 0.5f),
                           new Vector2(0.5f + haut1.x * uv, 0.5f + haut1.z * uv),
                           new Vector2(0.5f + haut0.x * uv, 0.5f + haut0.z * uv));
                f.Triangle(centreBas, bas0, bas1,
                           new Vector2(0.5f, 0.5f),
                           new Vector2(0.5f + bas0.x * uv, 0.5f + bas0.z * uv),
                           new Vector2(0.5f + bas1.x * uv, 0.5f + bas1.z * uv));
            }
            return f.Terminer(cle);
        });
    }

    static Mesh MeshPignon(float epaisseur, float baseLargeur, float hauteur, float uv)
    {
        string nom = "pignon_" + Cle(epaisseur) + "_" + Cle(baseLargeur) + "_" +
                     Cle(hauteur) + "_" + Cle(uv);
        return ObtenirMesh(nom, cle =>
        {
            float x = epaisseur / 2f, z = baseLargeur / 2f;
            var f = new FabriqueMesh();
            Vector2 UvTriangle(Vector3 p) =>
                new Vector2((p.z + z) * uv, p.y * uv);
            var aD = new Vector3(x, 0f, z); var bD = new Vector3(x, 0f, -z);
            var sD = new Vector3(x, hauteur, 0f);
            f.Triangle(aD, bD, sD, UvTriangle(aD), UvTriangle(bD), UvTriangle(sD));
            var aG = new Vector3(-x, 0f, -z); var bG = new Vector3(-x, 0f, z);
            var sG = new Vector3(-x, hauteur, 0f);
            f.Triangle(aG, bG, sG, UvTriangle(aG), UvTriangle(bG), UvTriangle(sG));
            // Pans avant (-Z) et arrière (+Z), puis dessous
            f.Quad(new Vector3(x, 0f, -z), new Vector3(-x, 0f, -z),
                   new Vector3(-x, hauteur, 0f), new Vector3(x, hauteur, 0f), uv);
            f.Quad(new Vector3(-x, 0f, z), new Vector3(x, 0f, z),
                   new Vector3(x, hauteur, 0f), new Vector3(-x, hauteur, 0f), uv);
            f.Quad(new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z),
                   new Vector3(x, 0f, z), new Vector3(-x, 0f, z), uv);
            return f.Terminer(cle);
        });
    }

    static Mesh MeshPyramide(float baseX, float baseZ, float hauteur, float uv)
    {
        string nom = "pyramide_" + Cle(baseX) + "_" + Cle(baseZ) + "_" +
                     Cle(hauteur) + "_" + Cle(uv);
        return ObtenirMesh(nom, cle =>
        {
            float x = baseX / 2f, z = baseZ / 2f;
            var sommet = new Vector3(0f, hauteur, 0f);
            var f = new FabriqueMesh();
            void Face(Vector3 a, Vector3 b)
            {
                f.Triangle(a, b, sommet,
                           new Vector2(0f, 0f),
                           new Vector2(Vector3.Distance(a, b) * uv, 0f),
                           new Vector2(Vector3.Distance(a, b) * uv / 2f,
                                       hauteur * uv));
            }
            Face(new Vector3(x, 0f, -z), new Vector3(-x, 0f, -z));   // devant
            Face(new Vector3(-x, 0f, z), new Vector3(x, 0f, z));     // arrière
            Face(new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z));   // gauche
            Face(new Vector3(x, 0f, z), new Vector3(x, 0f, -z));     // droite
            f.Quad(new Vector3(-x, 0f, -z), new Vector3(x, 0f, -z),
                   new Vector3(x, 0f, z), new Vector3(-x, 0f, z), uv);
            return f.Terminer(cle);
        });
    }

    // ========================================================================
    // Matériaux URP Lit depuis les images PBR existantes seulement
    // ========================================================================
    static void AssurerMateriaux()
    {
        if (mats != null) return;
        texturesManquantes = 0;
        AssurerDossier(DossierGenere + "/Materiaux");
        AssurerDossier(DossierGenere + "/Meshes");
        ReglerImportsTextures();
        ReglerImportsImages();
        mats = new Mats
        {
            Pierre = MateriauPbr("Batiment_Pierre", "mur_pierre"),
            Colombage = MateriauPbr("Batiment_Colombage", "colombage_platre"),
            Tuiles = MateriauPbr("Batiment_Tuiles", "tuiles_terrecuite"),
            Ardoise = MateriauPbr("Batiment_Ardoise", "ardoise_bleue"),
            Planches = MateriauPbr("Batiment_Planches", "planches_chene"),
            Paves = MateriauPbr("Batiment_Paves", "paves_place"),
            Roche = MateriauPbr("Batiment_RocheMousse", "roche_mousse"),
            // Plus aucune vitre bleue : chaude dorée partout (image peinte),
            // froide = même image assombrie brun-gris, sans émissif.
            VitreFroide = MateriauVitre("Batiment_VitreFroide",
                                        new Color(0.34f, 0.3f, 0.27f),
                                        Color.black),
            VitreChaude = MateriauVitre("Batiment_VitreChaude",
                                        new Color(0.92f, 0.84f, 0.74f),
                                        new Color(1.3f, 0.92f, 0.52f)),
            EnseigneAuberge = MateriauImage("Batiment_EnseigneAuberge",
                                            "enseigne_auberge.png"),
            EnseigneTaverne = MateriauImage("Batiment_EnseigneTaverne",
                                            "enseigne_taverne.png"),
            EnseigneMairie = MateriauImage("Batiment_EnseigneMairie",
                                           "enseigne_mairie.png"),
            EnseigneMarche = MateriauImage("Batiment_EnseigneMarche",
                                           "enseigne_marche.png"),
            EnseigneForge = MateriauImage("Batiment_EnseigneForge",
                                          "enseigne_forge.png"),
            EnseigneMusee = MateriauImage("Batiment_EnseigneMusee",
                                          "enseigne_musee.png"),
            EnseigneMaison = MateriauImage("Batiment_EnseigneMaison",
                                           "enseigne_maison.png"),
            EnseigneBibliotheque = MateriauImage(
                "Batiment_EnseigneBibliotheque",
                "enseigne_bibliotheque.png"),
            EnseigneCartographe = MateriauImage(
                "Batiment_EnseigneCartographe",
                "enseigne_cartographe.png"),
            EnseigneBoulangerie = MateriauImage(
                "Batiment_EnseigneBoulangerie",
                "enseigne_boulangerie.png"),
            EnseigneAtelierCuir = MateriauImage(
                "Batiment_EnseigneAtelierCuir",
                "enseigne_atelier_cuir.png"),
            EnseigneScierie = MateriauImage("Batiment_EnseigneScierie",
                                            "enseigne_scierie.png"),
            EnseigneArmurerie = MateriauImage(
                "Batiment_EnseigneArmurerie",
                "enseigne_armurerie.png"),
            EnseigneEcuries = MateriauImage("Batiment_EnseigneEcuries",
                                            "enseigne_ecuries.png"),
        };
        if (texturesManquantes > 0)
            Debug.LogWarning("Aubelia bâtiments Corepunk 3D : " +
                             texturesManquantes + " texture(s) PBR manquante(s) dans " +
                             DossierTextures + " (voir avertissements ci-dessus).");
    }

    static Texture2D Tex(string nomFichier)
    {
        var t = AssetDatabase.LoadAssetAtPath<Texture2D>(DossierTextures + nomFichier);
        if (t == null)
        {
            texturesManquantes++;
            Debug.LogWarning("Aubelia bâtiments : texture manquante " +
                             DossierTextures + nomFichier);
        }
        return t;
    }

    // Wrap Repeat (UV métriques > 1), normales en type NormalMap, cartes de
    // données en linéaire. Ne réimporte que si un réglage diffère.
    static void ReglerImportsTextures()
    {
        string[] bases = { "mur_pierre", "colombage_platre", "tuiles_terrecuite",
                           "ardoise_bleue", "planches_chene", "paves_place",
                           "roche_mousse" };
        string[] suffixes = { "", "_Normal", "_Occlusion", "_MetalSmooth" };
        foreach (string b in bases)
            foreach (string sfx in suffixes)
            {
                string chemin = DossierTextures + b + sfx + ".png";
                var imp = AssetImporter.GetAtPath(chemin) as TextureImporter;
                if (imp == null) continue;
                bool donnees = sfx.Length > 0;
                var type = sfx == "_Normal" ? TextureImporterType.NormalMap
                                            : TextureImporterType.Default;
                if (imp.textureType != type || imp.sRGBTexture == donnees ||
                    imp.wrapMode != TextureWrapMode.Repeat ||
                    !imp.mipmapEnabled || imp.anisoLevel < 8)
                {
                    imp.textureType = type;
                    imp.sRGBTexture = !donnees;
                    imp.wrapMode = TextureWrapMode.Repeat;
                    imp.mipmapEnabled = true;
                    imp.anisoLevel = 8;
                    imp.SaveAndReimport();
                }
            }
    }

    // Images panneau (vitre/enseignes) : Clamp, pas de répétition.
    static void ReglerImportsImages()
    {
        foreach (string f in new[] { "vitre_chaude.png", "enseigne_auberge.png",
                                     "enseigne_taverne.png", "enseigne_mairie.png",
                                     "enseigne_marche.png", "enseigne_forge.png",
                                     "enseigne_musee.png", "enseigne_maison.png",
                                     "enseigne_bibliotheque.png",
                                     "enseigne_cartographe.png",
                                     "enseigne_boulangerie.png",
                                     "enseigne_atelier_cuir.png",
                                     "enseigne_scierie.png",
                                     "enseigne_armurerie.png",
                                     "enseigne_ecuries.png" })
        {
            var imp = AssetImporter.GetAtPath(DossierTextures + f) as TextureImporter;
            if (imp == null) continue;
            if (imp.wrapMode != TextureWrapMode.Clamp || !imp.sRGBTexture ||
                !imp.mipmapEnabled || imp.anisoLevel < 8)
            {
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.sRGBTexture = true;
                imp.mipmapEnabled = true;
                imp.anisoLevel = 8;
                imp.SaveAndReimport();
            }
        }
    }

    static Material ObtenirMateriau(string nom)
    {
        string chemin = DossierGenere + "/Materiaux/" + nom + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (m == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                Debug.LogError("Aubelia bâtiments : shader URP Lit introuvable, " +
                               "vérifie que le pipeline URP est installé/actif.");
                shader = Shader.Find("Standard");
            }
            m = new Material(shader) { name = nom, enableInstancing = true }; // PERF 2026-12-16
            AssetDatabase.CreateAsset(m, chemin);
        }
        return m;
    }

    static Material MateriauPbr(string nom, string baseTexture)
    {
        var m = ObtenirMateriau(nom);
        m.SetColor("_BaseColor", Color.white);
        m.SetTexture("_BaseMap", Tex(baseTexture + ".png"));
        var normale = Tex(baseTexture + "_Normal.png");
        if (normale != null)
        {
            m.SetTexture("_BumpMap", normale);
            m.SetFloat("_BumpScale", 1.2f);
            m.EnableKeyword("_NORMALMAP");
        }
        var metalSmooth = Tex(baseTexture + "_MetalSmooth.png");
        if (metalSmooth != null)
        {
            // R = métallique, A = douceur ; les scalaires multiplient la carte
            m.SetTexture("_MetallicGlossMap", metalSmooth);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_Metallic", 1f);
            m.SetFloat("_Smoothness", 0.78f); // mat, pas plastique
        }
        var occlusion = Tex(baseTexture + "_Occlusion.png");
        if (occlusion != null)
        {
            m.SetTexture("_OcclusionMap", occlusion);
            m.EnableKeyword("_OCCLUSIONMAP");
            m.SetFloat("_OcclusionStrength", 1f);
        }
        m.SetFloat("_Cull", 2f);   // volumes fermés : faces arrière masquées
        EditorUtility.SetDirty(m);
        return m;
    }

    // Vitre : image peinte vitre_chaude.png (losanges de plomb, rideaux,
    // lueur dorée) en base + émissif. Aucune texture dessinée par code.
    static Material MateriauVitre(string nom, Color teinte, Color emissif)
    {
        var m = ObtenirMateriau(nom);
        var image = Tex("vitre_chaude.png");
        m.SetTexture("_BaseMap", image);
        m.SetTexture("_EmissionMap", image);
        m.SetColor("_BaseColor", teinte);
        m.SetFloat("_Metallic", 0.1f);
        m.SetFloat("_Smoothness", 0.92f);
        m.DisableKeyword("_METALLICSPECGLOSSMAP");
        m.DisableKeyword("_NORMALMAP");
        m.DisableKeyword("_OCCLUSIONMAP");
        if (emissif.maxColorComponent > 0.01f)
        {
            m.SetColor("_EmissionColor", emissif);
            m.EnableKeyword("_EMISSION");
        }
        else
        {
            m.SetColor("_EmissionColor", Color.black);
            m.DisableKeyword("_EMISSION");
        }
        m.SetFloat("_Cull", 2f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Panneau peint (enseigne) : image seule, mat, face avant seulement
    // (le verso est un second panneau retourné).
    static Material MateriauImage(string nom, string fichier)
    {
        var m = ObtenirMateriau(nom);
        m.SetTexture("_BaseMap", Tex(fichier));
        m.SetColor("_BaseColor", Color.white);
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Smoothness", 0.32f);
        m.DisableKeyword("_METALLICSPECGLOSSMAP");
        m.DisableKeyword("_NORMALMAP");
        m.DisableKeyword("_OCCLUSIONMAP");
        m.DisableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", Color.black);
        m.SetFloat("_Cull", 2f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static void AssurerDossier(string chemin)
    {
        if (AssetDatabase.IsValidFolder(chemin)) return;
        string parent = Path.GetDirectoryName(chemin).Replace('\\', '/');
        string nom = Path.GetFileName(chemin);
        if (!AssetDatabase.IsValidFolder(parent)) AssurerDossier(parent);
        AssetDatabase.CreateFolder(parent, nom);
    }
}
