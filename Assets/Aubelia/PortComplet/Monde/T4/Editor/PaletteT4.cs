// Aubelia Online — T4 Monde élémentaire : matériaux sur images
// EXISTANTES seulement, écrits UNIQUEMENT sous le lot T4
// (Materiaux/, Terrain/) pour ne pas toucher aux lots T1/T2/T3.
// Sols des 6 principales : patch découpé du sol Godot dédié
// (TexturesDediees/sol_<zone>_patch.png). Sols des 12 branches :
// images peintes dédiées Art P1 (TexturesDediees/SolsBranches/,
// atlas générés en images puis découpés + fondu de raccord
// tuilable, Outils/decouper_art_p1.py). Maisons élémentaires :
// textures mur/toit dédiées par élément (MaisonsElementaires/)
// posées sur les volumes Corepunk existants.
// Même patron que PaletteT2 (jeux PBR TexturesRealistes tels quels).
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Aubelia.PortComplet.Monde.T4.Editor
{
    public static class PaletteT4
    {
        public const string DossierT4 = "Assets/Aubelia/PortComplet/Monde/T4";
        public const string TexturesRealistes = "Assets/Aubelia/TexturesRealistes/";

        // Teintes douces par élément (jamais noir/blanc dur, saturation
        // contenue ~0,43-0,55, contraste doux Dave). Passe sols/lumière
        // nuit 2026-12-16 : chemin/pavés alignés sur les teintes T1
        // validées (PaletteOliveT1) — l'ancien chemin quasi blanc
        // (1,0/0,98/0,94 sur chemin_terre lum. 0,63) lisait en ruban
        // lavande/blanc dur sur le sol sombre du Cœur et cramait les
        // plazas braise/Cœur sous le brasero au crépuscule.
        public static readonly Color TeinteChemin = new Color(0.82f, 0.75f, 0.64f);
        public static readonly Color TeinteCheminBord = new Color(0.66f, 0.62f, 0.54f);
        public static readonly Color TeintePaves = new Color(0.88f, 0.87f, 0.82f);
        public static readonly Color TeintePierre = new Color(0.90f, 0.88f, 0.84f);
        public static readonly Color TeinteBois = new Color(0.92f, 0.86f, 0.78f);
        public static readonly Color TeinteBoisSombre = new Color(0.45f, 0.38f, 0.32f);
        public static readonly Color TeinteRoche = new Color(0.76f, 0.78f, 0.76f);
        public static readonly Color TeinteCristal = new Color(0.40f, 0.38f, 0.50f);
        public static readonly Color TeinteBraises = new Color(0.35f, 0.16f, 0.10f);

        /// <summary>Exposition du sol dominant par élément (remap de la
        /// couche terrain, recoloration seulement). Neige recolorée en
        /// image à lum. ~0,70 puis encore adoucie ici : jamais de blanc
        /// dur surexposé (Val de Givre / Lac Miroir, planche 0237).
        /// Cœur : violet désaturé en image (sat 0,58 -> 0,33), teinte
        /// froide douce ici, pas de violet saturé.</summary>
        public static Color TeinteSolElement(string element)
        {
            switch (element)
            {
                case "eau": return new Color(0.86f, 0.90f, 0.94f);
                case "nature": return new Color(0.79f, 0.82f, 0.73f);
                case "feu": return new Color(1.0f, 0.97f, 0.93f);
                case "ombre": return new Color(0.94f, 0.96f, 0.95f);
                case "terre": return new Color(0.92f, 0.90f, 0.86f);
                default: return new Color(0.82f, 0.80f, 0.88f); // lumière
            }
        }

        /// <summary>Couche secondaire du terrain : teinte rapprochée du
        /// sol dominant pour fondre les plaques (bords nets/zigzag de la
        /// planche 0237), jamais un aplat contrasté.</summary>
        public static Color TeinteSecondaireElement(string element)
        {
            switch (element)
            {
                case "eau": return new Color(0.72f, 0.78f, 0.86f);   // ardoise adoucie
                case "nature": return new Color(0.74f, 0.79f, 0.64f); // herbe olive
                case "ombre": return new Color(0.82f, 0.88f, 0.78f);
                case "feu": return new Color(0.80f, 0.76f, 0.72f);
                case "terre": return new Color(0.84f, 0.82f, 0.78f);
                default: return new Color(0.78f, 0.75f, 0.86f);       // lumière
            }
        }

        /// <summary>Chemin/couronne teintés par élément (tournée
        /// 2026-12-16 volet C : le beige clair unique lisait en ruban
        /// lavande au Cœur, plaque brune sur neige/herbe lime).
        /// Recoloration seulement, matériau UNIQUE par élément :
        /// l'asset partagé T4_CheminTerre était écrasé par chaque
        /// carte du rebuild, la dernière teinte gagnait partout.</summary>
        public static Color TeinteCheminElement(string element)
        {
            switch (element)
            {
                case "eau": return new Color(0.64f, 0.62f, 0.56f);
                case "nature": return new Color(0.62f, 0.57f, 0.45f);
                case "feu": return new Color(0.57f, 0.47f, 0.39f);
                case "ombre": return new Color(0.54f, 0.52f, 0.48f);
                case "terre": return new Color(0.64f, 0.57f, 0.46f);
                default: return new Color(0.60f, 0.56f, 0.50f); // lumière
            }
        }

        public static Color TeinteCheminBordElement(string element)
        {
            Color c = TeinteCheminElement(element);
            return new Color(c.r * 0.82f, c.g * 0.82f, c.b * 0.84f);
        }

        /// <summary>Brume de zone adoucie : la couleur Godot brute
        /// (violet 0,7/0,6/0,9 du Cœur) teintait tout le cadre en
        /// lavande saturé. Désaturation vers un gris chaud doux,
        /// l'identité de l'élément reste lisible sans crier.</summary>
        public static Color BrumeDouce(Color brumeGodot)
        {
            float gris = brumeGodot.r * 0.35f + brumeGodot.g * 0.45f
                       + brumeGodot.b * 0.20f;
            var neutre = new Color(gris * 1.02f, gris, gris * 0.96f);
            return Color.Lerp(neutre, brumeGodot, 0.45f);
        }

        public static Texture2D Charger(string chemin)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
            if (t == null) Debug.LogWarning("[T4] Texture manquante : " + chemin);
            return t;
        }

        static void AssurerImportDonnees(string chemin)
        {
            var importeur = AssetImporter.GetAtPath(chemin) as TextureImporter;
            if (importeur == null) return;
            bool normale = chemin.Contains("_Normal");
            bool donnees = normale || chemin.Contains("_Roughness")
                        || chemin.Contains("_Occlusion") || chemin.Contains("_MetalSmooth");
            var type = normale ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (importeur.textureType != type || importeur.sRGBTexture == donnees)
            {
                importeur.textureType = type;
                importeur.sRGBTexture = !donnees;
                importeur.mipmapEnabled = true;
                importeur.anisoLevel = 8;
                importeur.SaveAndReimport();
            }
        }

        /// <summary>Import sprite pour les frames de gate dessinées.</summary>
        public static Sprite ChargerSprite(string chemin)
        {
            var importeur = AssetImporter.GetAtPath(chemin) as TextureImporter;
            if (importeur != null && importeur.textureType != TextureImporterType.Sprite)
            {
                importeur.textureType = TextureImporterType.Sprite;
                importeur.spriteImportMode = SpriteImportMode.Single;
                importeur.alphaIsTransparency = true;
                importeur.mipmapEnabled = true;
                importeur.SaveAndReimport();
            }
            var s = AssetDatabase.LoadAssetAtPath<Sprite>(chemin);
            if (s == null) Debug.LogWarning("[T4] Sprite manquant : " + chemin);
            return s;
        }

        /// <summary>Matériau URP Lit sur un jeu PBR existant de TexturesRealistes.</summary>
        public static Material MateriauPbr(string nomMateriau, string nomTexture,
                                           string sousDossier, Color teinte,
                                           bool alphaClip, Vector2 tuilage)
        {
            string base_ = TexturesRealistes + sousDossier + nomTexture;
            foreach (string suffixe in new[] { "_Normal", "_MetalSmooth", "_Occlusion" })
                AssurerImportDonnees(base_ + suffixe + ".png");

            var m = NouveauMateriau(nomMateriau);
            m.SetTexture("_BaseMap", Charger(base_ + ".png"));
            m.SetColor("_BaseColor", teinte);
            var normale = Charger(base_ + "_Normal.png");
            if (normale != null)
            {
                m.SetTexture("_BumpMap", normale);
                m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_BumpScale", 0.85f);
            }
            var metalSmooth = Charger(base_ + "_MetalSmooth.png");
            if (metalSmooth != null)
            {
                m.SetTexture("_MetallicGlossMap", metalSmooth);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetFloat("_Metallic", 1f);
                m.SetFloat("_Smoothness", 1f);
            }
            var occlusion = Charger(base_ + "_Occlusion.png");
            if (occlusion != null)
            {
                m.SetTexture("_OcclusionMap", occlusion);
                m.EnableKeyword("_OCCLUSIONMAP");
                m.SetFloat("_OcclusionStrength", 0.75f);
            }
            foreach (string prop in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" })
                m.SetTextureScale(prop, tuilage);
            if (alphaClip)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.42f);
                m.EnableKeyword("_ALPHATEST_ON");
            }
            m.SetFloat("_Cull", 0f);
            return SauverMateriau(m, nomMateriau);
        }

        /// <summary>Matériau image alpha-clip sur une texture existante.</summary>
        public static Material MateriauImage(string nomMateriau, Texture2D texture,
                                             Color teinte, bool alphaClip)
        {
            var m = NouveauMateriau(nomMateriau);
            m.SetTexture("_BaseMap", texture);
            m.SetColor("_BaseColor", teinte);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.12f);
            if (alphaClip)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.42f);
                m.EnableKeyword("_ALPHATEST_ON");
            }
            m.SetFloat("_Cull", 0f);
            return SauverMateriau(m, nomMateriau);
        }

        /// <summary>Teinte unie (braises émissives, eau/glace/lave supports).</summary>
        public static Material MateriauTeinte(string nomMateriau, Color couleur,
                                              float douceur, Color emission = default(Color))
        {
            var m = NouveauMateriau(nomMateriau);
            m.SetColor("_BaseColor", couleur);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", douceur);
            if (emission.maxColorComponent > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
            }
            return SauverMateriau(m, nomMateriau);
        }

        /// <summary>Support transparent (brume au sol, eau peu profonde :
        /// bottes visibles, jamais coupées net).</summary>
        public static Material MateriauTransparent(string nomMateriau, Texture2D texture,
                                                   Color teinte, float douceur,
                                                   Vector2 tuilage)
        {
            var m = NouveauMateriau(nomMateriau);
            if (texture != null) m.SetTexture("_BaseMap", texture);
            m.SetColor("_BaseColor", teinte);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", douceur);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            m.SetTextureScale("_BaseMap", tuilage);
            return SauverMateriau(m, nomMateriau);
        }

        static Material NouveauMateriau(string nom)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit")
                         ?? Shader.Find("Standard");
            return new Material(shader) { name = nom,
                         enableInstancing = true }; // PERF 2026-12-16 : aligné T1/T2/ArtP2
        }

        static Material SauverMateriau(Material m, string nom)
        {
            string dossier = DossierT4 + "/Materiaux";
            Directory.CreateDirectory(dossier);
            string chemin = dossier + "/" + nom + ".mat";
            // Reutiliser l'asset existant (meme GUID) : DeleteAsset
            // detruisait le materiau deja reference en scene -> magenta
            // (chemins/anneaux T1, capture Dave 2026-12-15 17 h 41).
            var existant = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (existant != null)
            {
                EditorUtility.CopySerialized(m, existant);
                EditorUtility.SetDirty(existant);
                UnityEngine.Object.DestroyImmediate(m);
                return existant;
            }
            AssetDatabase.CreateAsset(m, chemin);
            return m;
        }


        /// <summary>Chemin texture maison élémentaire (mur/toit/design).</summary>
        public static string CheminMaison(string element, string piece)
        {
            return DossierT4 + "/TexturesDediees/MaisonsElementaires/" +
                   piece + "_" + element + (piece == "maison" ? "_design" : "") +
                   ".png";
        }

        /// <summary>Matériau image tuilable (mur/toit élémentaire) :
        /// import Repeat + aniso, échelle UV métrique des volumes
        /// Corepunk conservée (tuile mur ~2,4-3,2 m, toit ~2,2 m).</summary>
        public static Material MateriauImageTuilable(string nomMateriau,
                                                     string cheminTexture)
        {
            var importeur = AssetImporter.GetAtPath(cheminTexture) as TextureImporter;
            if (importeur != null &&
                (importeur.wrapMode != TextureWrapMode.Repeat ||
                 importeur.anisoLevel < 8 || !importeur.mipmapEnabled))
            {
                importeur.wrapMode = TextureWrapMode.Repeat;
                importeur.anisoLevel = 8;
                importeur.mipmapEnabled = true;
                importeur.SaveAndReimport();
            }
            var m = NouveauMateriau(nomMateriau);
            m.SetTexture("_BaseMap", Charger(cheminTexture));
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.14f);
            m.SetFloat("_Cull", 0f);
            return SauverMateriau(m, nomMateriau);
        }

        /// <summary>Retexture un volume Corepunk en maison élémentaire :
        /// matériaux Pierre/Colombage -> mur dédié, Tuiles/Ardoise ->
        /// toit dédié (même kit par élément) ; planches, vitres
        /// chaudes, pavés et roche gardés. Géométrie inchangée.
        /// Retourne le nombre de pièces retexturées.</summary>
        public static int AppliquerMaisonElementaire(GameObject batiment,
                                                     Material matMur,
                                                     Material matToit)
        {
            int pieces = 0;
            foreach (var rendu in batiment.GetComponentsInChildren<MeshRenderer>())
            {
                var mats = rendu.sharedMaterials;
                bool change = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string nom = mats[i].name;
                    if (nom.Contains("Tuiles") || nom.Contains("Ardoise"))
                    { mats[i] = matToit; change = true; }
                    else if (nom.Contains("Pierre") || nom.Contains("Colombage"))
                    { mats[i] = matMur; change = true; }
                }
                if (change) { rendu.sharedMaterials = mats; pieces++; }
            }
            return pieces;
        }

        /// <summary>Couche de terrain sur texture existante (patch dédié ou PBR).</summary>
        public static TerrainLayer CoucheTerrain(string nom, Texture2D diffuse,
                                                 Texture2D normale, float tuile, Color teinte)
        {
            var couche = new TerrainLayer
            {
                diffuseTexture = diffuse,
                normalMapTexture = normale,
                tileSize = new Vector2(tuile, tuile),
                diffuseRemapMin = Vector4.zero,
                diffuseRemapMax = new Vector4(teinte.r, teinte.g, teinte.b, 1f),
                metallic = 0f,
                smoothness = 0.05f,
                normalScale = 0.55f,
            };
            string dossier = DossierT4 + "/Terrain";
            Directory.CreateDirectory(dossier);
            string chemin = dossier + "/" + nom + ".terrainlayer";
            var coucheExistante =
                AssetDatabase.LoadAssetAtPath<TerrainLayer>(chemin);
            if (coucheExistante != null)
            {
                EditorUtility.CopySerialized(couche, coucheExistante);
                EditorUtility.SetDirty(coucheExistante);
                UnityEngine.Object.DestroyImmediate(couche);
                return coucheExistante;
            }
            AssetDatabase.CreateAsset(couche, chemin);
            return couche;
        }
    }
}
