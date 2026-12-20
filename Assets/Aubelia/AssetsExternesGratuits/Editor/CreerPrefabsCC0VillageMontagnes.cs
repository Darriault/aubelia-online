// Aubelia Online — CC0 village + montagnes/rochers (2026-12-16).
// Sources CC0 1.0 verifiees dans les zips officiels (voir
// Docs/cc0-village-montagnes-20261216.md) : Quaternius Medieval
// Village MegaKit / Stylized Nature MegaKit / Fantasy Props MegaKit
// (tier Standard gratuit itch.io), Kenney Nature Kit + Castle Kit
// (kenney.nl). Aucun design par code : modeles/textures d'origine,
// le code ne fait qu'importer, assigner les materiaux URP Lit avec
// les textures fournies, poser colliders/LOD et placer (optionnel).
// Recoloration seule exception : les verts lime eventuels des
// materiaux Kenney Nature sont desatures vers un gris-olive chaud
// (regle Dave : pas de lime). Aucune scene touchee par le menu 1 ;
// les menus 2/3 posent des couches ADDITIVES separees, idempotentes,
// qui n'ecrasent ni les placements Dave* ni la place (exclusions),
// et ne sauvegardent pas la scene (Ctrl+S reste a Dave).
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CreerPrefabsCC0VillageMontagnes
{
    public const string Base =
        "Assets/Aubelia/AssetsExternesGratuits/CC0VillageMontagnes";
    public const string RacineAnneau =
        "CC0 - anneau rochers varies (optionnel)";
    public const string RacineEchantillon =
        "CC0 - echantillon village/marche (optionnel, hors place)";

    struct Piece
    {
        public string Source; public string Modele; public string Categorie;
        public Piece(string s, string m, string c)
        { Source = s; Modele = m; Categorie = c; }
        public string CheminModele =>
            Base + "/" + Source + "/Modeles/" + Modele + ".fbx";
        public string NomPrefab => "CC0_" + Source + "_" + Modele;
        public string CheminPrefab => Base + "/Prefabs/" + NomPrefab + ".prefab";
    }

    static readonly Piece[] Pieces =
    {
        new Piece("QuaterniusVillageMegaKit", "Wall_Plaster_Straight", "modulaire"),
        new Piece("QuaterniusVillageMegaKit", "Wall_Plaster_Window_Wide_Flat", "modulaire"),
        new Piece("QuaterniusVillageMegaKit", "Wall_Plaster_Door_Flat", "modulaire"),
        new Piece("QuaterniusVillageMegaKit", "Wall_UnevenBrick_Straight", "modulaire"),
        new Piece("QuaterniusVillageMegaKit", "Wall_UnevenBrick_Window_Wide_Flat", "modulaire"),
        new Piece("QuaterniusVillageMegaKit", "Roof_RoundTiles_6x8", "modulaire"),
        new Piece("QuaterniusVillageMegaKit", "Roof_RoundTiles_4x6", "modulaire"),
        new Piece("QuaterniusVillageMegaKit", "Roof_Tower_RoundTiles", "modulaire"),
        new Piece("QuaterniusVillageMegaKit", "Roof_Wooden_2x1", "modulaire"),
        new Piece("QuaterniusVillageMegaKit", "Door_1_Flat", "modulaire"),
        new Piece("QuaterniusVillageMegaKit", "Window_Wide_Flat1", "modulaire"),
        new Piece("QuaterniusVillageMegaKit", "Prop_Chimney", "prop"),
        new Piece("QuaterniusVillageMegaKit", "Prop_Wagon", "prop"),
        new Piece("QuaterniusVillageMegaKit", "Prop_WoodenFence_Single", "prop"),
        new Piece("QuaterniusVillageMegaKit", "Stairs_Exterior_Straight", "modulaire"),
        new Piece("QuaterniusVillageMegaKit", "Floor_WoodDark", "modulaire"),
        new Piece("QuaterniusVillageMegaKit", "Balcony_Simple_Straight", "modulaire"),
        new Piece("QuaterniusNatureMegaKit", "Rock_Medium_1", "rocher"),
        new Piece("QuaterniusNatureMegaKit", "Rock_Medium_2", "rocher"),
        new Piece("QuaterniusNatureMegaKit", "Rock_Medium_3", "rocher"),
        new Piece("QuaterniusNatureMegaKit", "Pebble_Round_1", "petit"),
        new Piece("QuaterniusNatureMegaKit", "Pebble_Round_3", "petit"),
        new Piece("QuaterniusNatureMegaKit", "Pebble_Square_2", "petit"),
        new Piece("QuaterniusFantasyProps", "Stall_Empty", "marche"),
        new Piece("QuaterniusFantasyProps", "Stall_Cart_Empty", "marche"),
        new Piece("QuaterniusFantasyProps", "FarmCrate_Apple", "marche"),
        new Piece("QuaterniusFantasyProps", "FarmCrate_Carrot", "marche"),
        new Piece("QuaterniusFantasyProps", "FarmCrate_Empty", "marche"),
        new Piece("QuaterniusFantasyProps", "Barrel_Apples", "marche"),
        new Piece("QuaterniusFantasyProps", "Bag", "petit"),
        new Piece("QuaterniusFantasyProps", "Crate_Wooden", "marche"),
        new Piece("QuaterniusFantasyProps", "Banner_1", "marche"),
        new Piece("QuaterniusFantasyProps", "Lantern_Wall", "petit"),
        new Piece("QuaterniusFantasyProps", "Bench", "marche"),
        new Piece("QuaterniusFantasyProps", "Bookcase_2", "bibliotheque"),
        new Piece("QuaterniusFantasyProps", "BookStand", "bibliotheque"),
        new Piece("QuaterniusFantasyProps", "BookGroup_Medium_1", "bibliotheque"),
        new Piece("QuaterniusFantasyProps", "Shelf_Arch", "bibliotheque"),
        new Piece("QuaterniusFantasyProps", "Anvil", "forge"),
        new Piece("QuaterniusFantasyProps", "Workbench", "forge"),
        new Piece("QuaterniusFantasyProps", "Cauldron", "forge"),
        new Piece("QuaterniusFantasyProps", "Pot_1", "petit"),
        new Piece("KenneyNatureKit", "rock_largeA", "rocher"),
        new Piece("KenneyNatureKit", "rock_largeB", "rocher"),
        new Piece("KenneyNatureKit", "rock_largeC", "rocher"),
        new Piece("KenneyNatureKit", "rock_largeD", "rocher"),
        new Piece("KenneyNatureKit", "rock_largeE", "rocher"),
        new Piece("KenneyNatureKit", "rock_largeF", "rocher"),
        new Piece("KenneyNatureKit", "rock_tallA", "rocher"),
        new Piece("KenneyNatureKit", "rock_tallB", "rocher"),
        new Piece("KenneyNatureKit", "rock_tallD", "rocher"),
        new Piece("KenneyNatureKit", "rock_tallF", "rocher"),
        new Piece("KenneyNatureKit", "rock_tallH", "rocher"),
        new Piece("KenneyNatureKit", "rock_tallJ", "rocher"),
        new Piece("KenneyNatureKit", "cliff_large_rock", "falaise"),
        new Piece("KenneyNatureKit", "cliff_rock", "falaise"),
        new Piece("KenneyNatureKit", "cliff_cornerLarge_rock", "falaise"),
        new Piece("KenneyNatureKit", "cliff_blockSlope_rock", "falaise"),
        new Piece("KenneyNatureKit", "cliff_cave_rock", "falaise"),
        new Piece("KenneyNatureKit", "cliff_waterfall_rock", "falaise"),
        new Piece("KenneyCastleKit", "tower-square", "forteresse"),
        new Piece("KenneyCastleKit", "tower-square-roof", "forteresse"),
        new Piece("KenneyCastleKit", "tower-square-mid-windows", "forteresse"),
        new Piece("KenneyCastleKit", "wall", "forteresse"),
        new Piece("KenneyCastleKit", "wall-corner", "forteresse"),
        new Piece("KenneyCastleKit", "wall-narrow-gate", "forteresse"),
        new Piece("KenneyCastleKit", "gate", "forteresse"),
        new Piece("KenneyCastleKit", "metal-gate", "forteresse"),
        new Piece("KenneyCastleKit", "rocks-large", "rocher"),
        new Piece("KenneyCastleKit", "rocks-small", "petit"),
        new Piece("KenneyCastleKit", "flag-banner-long", "marche"),
        new Piece("QuaterniusVillageMegaKit", "Corner_Exterior_Wood", "modulaire"),    };

    // Rochers/falaises de l'anneau : variete reelle, plus de repetition
    // du seul rock_07 PolyHaven (qui reste disponible dans GrandsDecors).
    static readonly string[] RochersAnneau =
    {
        "CC0_QuaterniusNatureMegaKit_Rock_Medium_1",
        "CC0_KenneyNatureKit_rock_tallA",
        "CC0_KenneyNatureKit_rock_largeD",
        "CC0_QuaterniusNatureMegaKit_Rock_Medium_2",
        "CC0_KenneyNatureKit_cliff_large_rock",
        "CC0_KenneyNatureKit_rock_tallB",
        "CC0_KenneyNatureKit_rock_largeB",
        "CC0_QuaterniusNatureMegaKit_Rock_Medium_3",
        "CC0_KenneyNatureKit_cliff_cornerLarge_rock",
        "CC0_KenneyNatureKit_rock_tallH",
        "CC0_KenneyNatureKit_rock_largeF",
        "CC0_KenneyNatureKit_cliff_blockSlope_rock",
        "CC0_KenneyCastleKit_rocks-large",
    };

    [MenuItem("Aubelia/Assets gratuits/CC0 village+montagnes/" +
              "1. Creer prefabs (URP, colliders, LOD)")]
    public static void CreerPrefabs()
    {
        Directory.CreateDirectory(Base + "/Prefabs");
        Directory.CreateDirectory(Base + "/Materiaux");
        AssetDatabase.Refresh();
        ReglerImportTextures();
        int ok = 0, manquants = 0;
        foreach (var piece in Pieces)
        {
            var modele = AssetDatabase.LoadAssetAtPath<GameObject>(
                piece.CheminModele);
            if (modele == null)
            {
                Debug.LogWarning("[CC0] Modele manquant : " +
                                 piece.CheminModele);
                manquants++;
                continue;
            }
            var instance = (GameObject)PrefabUtility
                .InstantiatePrefab(modele);
            instance.name = piece.NomPrefab;
            AssignerMateriaux(instance, piece);
            AjouterColliders(instance, piece);
            AjouterLod(instance, piece);
            if (piece.Categorie == "rocher" ||
                piece.Categorie == "falaise" ||
                piece.Categorie == "forteresse" ||
                piece.Categorie == "modulaire")
                GameObjectUtility.SetStaticEditorFlags(instance,
                    StaticEditorFlags.BatchingStatic |
                    StaticEditorFlags.OccluderStatic |
                    StaticEditorFlags.OccludeeStatic);
            PrefabUtility.SaveAsPrefabAsset(instance,
                piece.CheminPrefab);
            UnityEngine.Object.DestroyImmediate(instance);
            ok++;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[CC0] Prefabs crees : " + ok + "/" + Pieces.Length +
                  " (manquants : " + manquants + ") dans " +
                  Base + "/Prefabs. Aucune scene modifiee.");
    }

    // --------------------------------------------------------------
    // Materiaux URP Lit depuis les textures fournies. Le nom du
    // materiau FBX d'origine (MI_Plaster, MI_WoodTrim, Trim_Cloth...)
    // choisit le jeu de textures du meme pack ; a defaut, couleur
    // d'origine conservee. ORM/roughness des packs non assignes :
    // URP Lit ne lit pas l'ORM packe sans shader dedie (documente).
    // --------------------------------------------------------------
    static void AssignerMateriaux(GameObject instance, Piece piece)
    {
        foreach (var rendu in
                 instance.GetComponentsInChildren<Renderer>(true))
        {
            var mats = rendu.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
                mats[i] = MateriauPour(piece,
                    mats[i] != null ? mats[i].name : "",
                    mats[i]);
            rendu.sharedMaterials = mats;
        }
    }

    static Material MateriauPour(Piece piece, string nomOrigine,
                                 Material origine)
    {
        string cle = piece.Source + "_" +
            Nettoyer(nomOrigine.Length > 0 ? nomOrigine : piece.Modele);
        string chemin = Base + "/Materiaux/" + cle + ".mat";
        var existant = AssetDatabase.LoadAssetAtPath<Material>(chemin);
        if (existant != null) return existant;

        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var m = new Material(shader) { name = cle };
        string baseTex = null, normalTex = null;
        ChoisirTextures(piece, nomOrigine.ToLowerInvariant(),
                        out baseTex, out normalTex);

        var texBase = ChargerTexture(piece.Source, baseTex);
        if (texBase == null && origine != null &&
            origine.mainTexture != null)
            texBase = origine.mainTexture;
        if (texBase != null)
        {
            m.SetTexture("_BaseMap", texBase);
            m.SetColor("_BaseColor", Color.white);
        }
        else if (origine != null && origine.HasProperty("_Color"))
        {
            m.SetColor("_BaseColor",
                DesaturerLime(origine.GetColor("_Color")));
        }
        var texNormale = ChargerTexture(piece.Source, normalTex);
        if (texNormale != null)
        {
            m.SetTexture("_BumpMap", texNormale);
            m.EnableKeyword("_NORMALMAP");
            m.SetFloat("_BumpScale", 1f);
        }
        bool metal = nomOrigine.ToLowerInvariant().Contains("metal");
        m.SetFloat("_Metallic", metal ? 0.55f : 0f);
        m.SetFloat("_Smoothness", metal ? 0.45f : 0.18f);
        m.enableInstancing = true;
        AssetDatabase.CreateAsset(m, chemin);
        return m;
    }

    static void ChoisirTextures(Piece piece, string nom,
                                out string baseTex,
                                out string normalTex)
    {
        baseTex = null; normalTex = null;
        switch (piece.Source)
        {
            case "QuaterniusVillageMegaKit":
                if (nom.Contains("plaster"))
                { baseTex = "T_Plaster_BaseColor.png";
                  normalTex = "T_Plaster_Normal.png"; }
                else if (nom.Contains("uneven"))
                { baseTex = "T_UnevenBrick_BaseColor.png";
                  normalTex = "T_UnevenBrick_Normal.png"; }
                else if (nom.Contains("brick"))
                { baseTex = "T_Brick_BaseColor.png";
                  normalTex = "T_Brick_Normal.png"; }
                else if (nom.Contains("tile") || nom.Contains("roof"))
                { baseTex = "T_RoundTiles_BaseColor.png";
                  normalTex = "T_RoundTiles_Normal.png"; }
                else if (nom.Contains("rock"))
                { baseTex = "T_RockTrim_BaseColor.png";
                  normalTex = "T_RockTrim_Normal.png"; }
                else if (nom.Contains("window"))
                { baseTex = "T_WindowGradient.png"; }
                else
                { baseTex = "T_WoodTrim_BaseColor.png";
                  normalTex = "T_WoodTrim_Normal.png"; }
                break;
            case "QuaterniusFantasyProps":
                string trim = nom.Contains("cloth") ? "Cloth"
                    : nom.Contains("furniture") ? "Furniture"
                    : nom.Contains("metal") ? "Metal" : "Props";
                baseTex = "T_Trim_" + trim + "_BaseColor.png";
                normalTex = "T_Trim_" + trim + "_Normal.png";
                break;
            case "QuaterniusNatureMegaKit":
                baseTex = piece.Modele.StartsWith("Pebble")
                    ? "PathRocks_Diffuse.png" : "Rocks_Diffuse.png";
                break;
            case "KenneyCastleKit":
                baseTex = "colormap.png";
                break;
            // KenneyNatureKit : couleurs de materiaux d'origine,
            // desaturees si lime (DesaturerLime).
        }
    }

    static Color DesaturerLime(Color c)
    {
        // Vert dominant sature -> gris-olive chaud, luminance gardee.
        if (c.g > c.r * 1.15f && c.g > c.b * 1.15f)
        {
            float lum = 0.35f * c.r + 0.5f * c.g + 0.15f * c.b;
            return new Color(lum * 0.92f, lum * 0.98f, lum * 0.78f,
                             c.a);
        }
        return c;
    }

    static Texture ChargerTexture(string source, string fichier)
    {
        if (string.IsNullOrEmpty(fichier)) return null;
        return AssetDatabase.LoadAssetAtPath<Texture>(
            Base + "/" + source + "/Textures/" + fichier);
    }

    static void ReglerImportTextures()
    {
        foreach (string guid in AssetDatabase.FindAssets(
                     "t:Texture2D", new[] { Base }))
        {
            string chemin = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(chemin)
                as TextureImporter;
            if (imp == null) continue;
            bool normale = chemin.Contains("_Normal");
            bool change = false;
            if (normale &&
                imp.textureType != TextureImporterType.NormalMap)
            { imp.textureType = TextureImporterType.NormalMap;
              change = true; }
            if (imp.sRGBTexture == normale)
            { imp.sRGBTexture = !normale; change = true; }
            if (!imp.mipmapEnabled)
            { imp.mipmapEnabled = true; change = true; }
            if (change) imp.SaveAndReimport();
        }
    }

    static string Nettoyer(string s)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            s = s.Replace(c, '_');
        return s.Replace(' ', '_');
    }

    // Colliders : MeshCollider statique (forme reelle du modele)
    // pour rochers/falaises/modulaire/forteresse/marche ; boite
    // englobante pour les petits props. Aucun Rigidbody ajoute :
    // pousser un etal n'est pas un choix par defaut.
    static void AjouterColliders(GameObject instance, Piece piece)
    {
        bool boite = piece.Categorie == "petit" ||
                     piece.Categorie == "bibliotheque";
        foreach (var filtre in
                 instance.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filtre.sharedMesh == null) continue;
            if (filtre.GetComponent<Collider>() != null) continue;
            if (boite)
            {
                var b = filtre.sharedMesh.bounds;
                var col = filtre.gameObject.AddComponent<BoxCollider>();
                col.center = b.center; col.size = b.size;
            }
            else
            {
                var col = filtre.gameObject
                    .AddComponent<MeshCollider>();
                col.sharedMesh = filtre.sharedMesh;
                col.convex = false;
            }
        }
    }

    // LOD simple : un seul niveau + cull tres loin (0,8 % ecran).
    // Pas de mesh simplifie par code (regle aucun design par code).
    static void AjouterLod(GameObject instance, Piece piece)
    {
        if (piece.Categorie == "petit") return;
        var rendus = instance.GetComponentsInChildren<Renderer>(true);
        if (rendus.Length == 0) return;
        var lod = instance.AddComponent<LODGroup>();
        lod.SetLODs(new[]
        {
            new LOD(0.008f, rendus)
        });
        lod.RecalculateBounds();
    }

    // --------------------------------------------------------------
    // Branchement optionnel 1 : anneau de rochers varies autour de
    // la scene courante. Additif, hors centre/place, exclusions
    // Dave* (20 m) et Fontaine/Place (16 m), sud plus bas pour la
    // camera basse. Ne remplace pas GrandsDecors : couche a part,
    // a comparer puis garder ou retirer (menu 4).
    // --------------------------------------------------------------
    [MenuItem("Aubelia/Assets gratuits/CC0 village+montagnes/" +
              "2. Poser anneau rochers varies (scene courante)")]
    public static void PoserAnneau()
    {
        if (!PrefabsPrets()) return;
        if (!PreparerRacine(RacineAnneau, out var racine)) return;
        if (!BornesScene(out var bornes)) return;
        var exclusions = CollecterExclusions();
        var rng = new System.Random(
            EditorSceneManager.GetActiveScene().name.GetHashCode());
        float rayonX = bornes.extents.x + 12f;
        float rayonZ = bornes.extents.z + 12f;
        float solY = Mathf.Clamp(bornes.min.y, -1f, 0.5f);
        int poses = 0, sautes = 0;
        const int total = 30;
        for (int i = 0; i < total; i++)
        {
            float angle = (i / (float)total) * Mathf.PI * 2f +
                          (float)rng.NextDouble() * 0.12f;
            var pos = new Vector3(
                bornes.center.x + Mathf.Cos(angle) * rayonX,
                solY,
                bornes.center.z + Mathf.Sin(angle) * rayonZ);
            if (Exclu(pos, exclusions)) { sautes++; continue; }
            string nom = RochersAnneau[i % RochersAnneau.Length];
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Base + "/Prefabs/" + nom + ".prefab");
            if (prefab == null) { sautes++; continue; }
            bool sud = pos.z < bornes.center.z;
            float hauteur = (sud ? 4.5f : 9f) +
                            (float)rng.NextDouble() * (sud ? 2.5f : 6f);
            var obj = PoserPrefab(prefab, racine.transform, pos,
                hauteur, (float)rng.NextDouble() * 360f);
            obj.name = nom + " (anneau CC0)";
            poses++;
        }
        TerminerPose(racine, "Anneau CC0 : " + poses + " rochers " +
            "varies poses, " + sautes + " sautes (exclusions Dave*/" +
            "place). Verifier en Play : ancrage au sol reel, " +
            "trouées portails, camera basse sud.");
    }

    // Branchement optionnel 2 : cour d'echantillon a l'est de la
    // scene (jamais dans la place) pour que Dave voie/choisisse les
    // pieces village/marche/bibliotheque/forge/forteresse en jeu et
    // les deplace lui-meme. Kenney Castle mis a l'echelle x4
    // (tuiles ~1 unite d'origine), Quaternius a l'echelle reelle.
    [MenuItem("Aubelia/Assets gratuits/CC0 village+montagnes/" +
              "3. Poser echantillon village/marche (hors place)")]
    public static void PoserEchantillon()
    {
        if (!PrefabsPrets()) return;
        if (!PreparerRacine(RacineEchantillon, out var racine)) return;
        if (!BornesScene(out var bornes)) return;
        var exclusions = CollecterExclusions();
        float solY = Mathf.Clamp(bornes.min.y, -1f, 0.5f);
        float departX = bornes.max.x + 10f;
        float departZ = bornes.min.z;
        int index = 0, poses = 0, sautes = 0;
        foreach (var piece in Pieces)
        {
            if (piece.Categorie == "rocher" ||
                piece.Categorie == "falaise") continue;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                piece.CheminPrefab);
            if (prefab == null) { sautes++; continue; }
            var pos = new Vector3(
                departX + (index % 6) * 8f, solY,
                departZ + (index / 6) * 8f);
            index++;
            if (Exclu(pos, exclusions)) { sautes++; continue; }
            var obj = (GameObject)PrefabUtility
                .InstantiatePrefab(prefab);
            obj.transform.SetParent(racine.transform, false);
            float echelle = piece.Source == "KenneyCastleKit"
                ? 4f : 1f;
            obj.transform.localScale = Vector3.one * echelle;
            obj.transform.position = pos -
                Vector3.up * (BornesObjet(obj).min.y - solY);
            obj.name = piece.NomPrefab + " (echantillon CC0)";
            Undo.RegisterCreatedObjectUndo(obj, "Echantillon CC0");
            poses++;
        }
        TerminerPose(racine, "Echantillon CC0 : " + poses +
            " pieces posees hors place (est de la scene), " + sautes +
            " sautees. Deplacer/supprimer librement ; comparer " +
            "zoom aux references avant tout usage en ville.");
    }

    [MenuItem("Aubelia/Assets gratuits/CC0 village+montagnes/" +
              "4. Retirer les couches optionnelles CC0")]
    public static void RetirerCouches()
    {
        int retirees = 0;
        foreach (string nom in new[] { RacineAnneau,
                                       RacineEchantillon })
        {
            var racine = GameObject.Find(nom);
            if (racine == null) continue;
            if (ContientDave(racine))
            {
                Debug.LogWarning("[CC0] " + nom + " contient un " +
                    "placement Dave* : retrait refuse, deplacer " +
                    "d'abord le placement de Dave.");
                continue;
            }
            Undo.DestroyObjectImmediate(racine);
            retirees++;
        }
        EditorSceneManager.MarkSceneDirty(
            EditorSceneManager.GetActiveScene());
        Debug.Log("[CC0] Couches optionnelles retirees : " +
                  retirees + ". Scene non sauvegardee (Ctrl+S).");
    }

    // --------------------------------------------------------------
    static bool PrefabsPrets()
    {
        if (AssetDatabase.LoadAssetAtPath<GameObject>(
                Base + "/Prefabs/" + RochersAnneau[0] +
                ".prefab") != null) return true;
        Debug.LogWarning("[CC0] Prefabs absents : lancer d'abord " +
            "le menu 1 (Creer prefabs).");
        return false;
    }

    static bool PreparerRacine(string nom, out GameObject racine)
    {
        racine = GameObject.Find(nom);
        if (racine != null)
        {
            if (ContientDave(racine))
            {
                Debug.LogWarning("[CC0] " + nom + " contient un " +
                    "placement Dave* : reconstruction refusee.");
                return false;
            }
            Undo.DestroyObjectImmediate(racine);
        }
        racine = new GameObject(nom);
        Undo.RegisterCreatedObjectUndo(racine, nom);
        return true;
    }

    static bool ContientDave(GameObject racine)
    {
        foreach (var t in racine.GetComponentsInChildren<Transform>(
                     true))
            if (t.name.StartsWith("Dave")) return true;
        return false;
    }

    static bool BornesScene(out Bounds bornes)
    {
        bornes = new Bounds();
        bool trouve = false;
        foreach (var rendu in UnityEngine.Object
                     .FindObjectsByType<Renderer>(
                         FindObjectsSortMode.None))
        {
            string racine = rendu.transform.root.name;
            if (racine == RacineAnneau ||
                racine == RacineEchantillon) continue;
            if (!trouve) { bornes = rendu.bounds; trouve = true; }
            else bornes.Encapsulate(rendu.bounds);
        }
        if (!trouve)
            Debug.LogWarning("[CC0] Aucun rendu en scene : " +
                             "ouvrir d'abord une scene de carte.");
        return trouve;
    }

    struct Exclusion { public Vector3 Pos; public float Rayon; }

    static List<Exclusion> CollecterExclusions()
    {
        var liste = new List<Exclusion>();
        foreach (var t in UnityEngine.Object
                     .FindObjectsByType<Transform>(
                         FindObjectsSortMode.None))
        {
            if (t.name.StartsWith("Dave"))
                liste.Add(new Exclusion
                    { Pos = t.position, Rayon = 20f });
            else if (t.name.IndexOf("Fontaine",
                         StringComparison.OrdinalIgnoreCase) >= 0 ||
                     t.name.IndexOf("Place",
                         StringComparison.OrdinalIgnoreCase) >= 0)
                liste.Add(new Exclusion
                    { Pos = t.position, Rayon = 16f });
        }
        return liste;
    }

    static bool Exclu(Vector3 pos, List<Exclusion> exclusions)
    {
        foreach (var e in exclusions)
        {
            var d = pos - e.Pos; d.y = 0f;
            if (d.magnitude < e.Rayon) return true;
        }
        return false;
    }

    static Bounds BornesObjet(GameObject obj)
    {
        var rendus = obj.GetComponentsInChildren<Renderer>(true);
        if (rendus.Length == 0)
            return new Bounds(obj.transform.position, Vector3.one);
        var b = rendus[0].bounds;
        for (int i = 1; i < rendus.Length; i++)
            b.Encapsulate(rendus[i].bounds);
        return b;
    }

    // Echelle UNIFORME recalee sur la hauteur visee, enfoncee de
    // 12 % dans le sol (ancrage, jamais deformation).
    static GameObject PoserPrefab(GameObject prefab, Transform parent,
                                  Vector3 pos, float hauteurVisee,
                                  float rotationY)
    {
        var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        obj.transform.SetParent(parent, false);
        obj.transform.rotation = Quaternion.Euler(0f, rotationY, 0f);
        obj.transform.position = pos;
        float hauteur = Mathf.Max(0.05f, BornesObjet(obj).size.y);
        float echelle = hauteurVisee / hauteur;
        obj.transform.localScale = Vector3.one * echelle;
        var b = BornesObjet(obj);
        obj.transform.position = new Vector3(pos.x,
            pos.y - (b.min.y - pos.y) - hauteurVisee * 0.12f, pos.z);
        Undo.RegisterCreatedObjectUndo(obj, "Anneau CC0");
        return obj;
    }

    static void TerminerPose(GameObject racine, string bilan)
    {
        EditorSceneManager.MarkSceneDirty(
            EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = racine;
        Debug.Log("[CC0] " + bilan +
                  " Scene non sauvegardee par ce menu (Ctrl+S).");
    }
}
