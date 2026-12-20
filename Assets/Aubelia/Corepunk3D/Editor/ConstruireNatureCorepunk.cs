// ConstruireNatureCorepunk.cs — volet NATURE seulement (arbres / rochers / sol).
// Références Dave (Corepunk, 2026-12-15) : sentier de terre sinueux entre
// conifères hauts aux branches retombantes, fougères et herbes denses, gros
// rochers lisses qui bordent le chemin, brume bleutée au loin, un accent
// automnal orangé ; côté ville : haies taillées et lumière chaude.
// Palette Aubelia conservée (obsidienne/charbon chaud dans les ombres,
// crème/or doux dans les lumières, jamais de noir ni de blanc durs).
//
// Aucun billboard, aucun blob pour les arbres : conifères, feuillus,
// buissons et haies = masses peintes volumétriques NatureP1
// (NatureVolumetriqueP1.Poser, images existantes découpées/ancrées),
// fougères = CC0 fern_02. Restent procéduraux, défauts nommés :
// touffes d'herbe en lames arquées, rondin et souche (Atelier). Rochers = FBX PolyHaven CC0
// rock_07 déjà dans le projet, variantes d'échelle/rotation/teinte mousse.
// Sol = Terrain Unity à relief doux, chemin aplani et peint en splatmap,
// couches PBR sur les tuiles existantes NaturePeinte (herbe + chemin),
// normales générées. Vent léger = composant existant VentNature sur le
// feuillage (pivot au tiers du tronc, amplitude faible).
//
// Menu : Aubelia > Corepunk 3D > Construire la nature (arbres rochers sol)
// Construit sous une racine unique « Nature Corepunk 3D » dans la scène
// courante (remplace la précédente) : ne crée ni scène, ni caméra, ni
// lumière, ni bâtiment — les autres volets gardent la main là-dessus.
// Les assets générés (matériaux, meshes, textures, terrain) vivent sous
// Assets/Aubelia/Corepunk3D/ et sont régénérés à chaque construction.
// Déterministe (graine fixe) : même forêt à chaque lancement.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Aubelia.PortComplet.Monde.NatureP1.Editor;
using Aubelia.PortComplet.Monde.T1; // plan ville intermédiaire / forteresse

namespace Aubelia.Corepunk3D.Editor
{
    public static class ConstruireNatureCorepunk
    {
        const string Racine = "Assets/Aubelia/Corepunk3D";
        const string NomRacineScene = "Nature Corepunk 3D";
        // Ville intermédiaire (Dave 2026-12-16, lot 12) : terrain
        // rectangulaire 196 x 162 m inchangé, enceinte réduite
        // 56x52 lue du plan (lisière forestière plus large, aucun
        // semis dans l'enceinte), bord sud collé aux Abords z=-60.
        static readonly Vector2 TerrainMin = PlanVilleVasteT1.TerrainMin;
        static readonly Vector2 TerrainMax = PlanVilleVasteT1.TerrainMax;
        static float LargeurTerrain => TerrainMax.x - TerrainMin.x;
        static float ProfondeurTerrain => TerrainMax.y - TerrainMin.y;
        const float HauteurMax = 7f;        // échelle Y du TerrainData
        const float LargeurChemin = 4.4f;

        // Sentier en S, il frôle la clairière centrale (centre dégagé, règle
        // Aubelia : grand espace lisible, décor en bordures).
        // Sentier extérieur seulement : il contourne l'enceinte à
        // distance (lisière) et croise la rue sud au sud de la
        // porte (z=-45, croisement vers z=-54) ; l'intérieur
        // forteresse est porté par les builders T1 (base terre/
        // herbe douce + rues), aucun semis nature dedans.
        static readonly Vector2[] CourbeChemin =
        {
            new Vector2(-96f, -52f), new Vector2(-70f, -58f),
            new Vector2(-38f, -57f), new Vector2(-12f, -56f),
            new Vector2(0f, -54f),   new Vector2(24f, -57f),
            new Vector2(58f, -52f),  new Vector2(84f, -30f),
            new Vector2(88f, 18f),   new Vector2(72f, 66f),
            new Vector2(30f, 94f),   new Vector2(-30f, 96f),
            new Vector2(-82f, 72f),  new Vector2(-96f, 20f),
        };
        static readonly Vector2 Clairiere = PlanVilleVasteT1.CentreFontaine;
        const float RayonClairiere = 15f;
        const float HauteurPlateauVille = 1.15f;

        static System.Random rng;
        static readonly Dictionary<string, Material> materiaux = new Dictionary<string, Material>();
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

        [MenuItem("Aubelia/Corepunk 3D/Construire la nature (arbres rochers sol)")]
        public static void MenuConstruire() { Construire(); }

        /// <summary>Construit (ou reconstruit) la nature dans la scène courante.</summary>
        public static GameObject Construire()
        {
            rng = new System.Random(20261215);
            materiaux.Clear(); meshes.Clear();
            foreach (var d in new[] { "", "/Materiaux", "/Meshes", "/Textures", "/Terrain" })
                Directory.CreateDirectory(Racine + d);
            AssetDatabase.Refresh();

            var ancien = GameObject.Find(NomRacineScene);
            if (ancien != null) Object.DestroyImmediate(ancien);
            var racine = new GameObject(NomRacineScene);

            GenererTexturesEtMateriaux();
            ConstruireTerrain(racine.transform);
            GenererVariantesVegetales();

            var compteurs = new Dictionary<string, int>();
            SemerForet(racine.transform, compteurs);
            PoserRochers(racine.transform, compteurs);
            SemerSousBois(racine.transform, compteurs);
            PoserHaiesEtBoisMort(racine.transform, compteurs);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            var bilan = new List<string>();
            foreach (var kv in compteurs) bilan.Add(kv.Key + " x" + kv.Value);
            Debug.Log("Nature Corepunk 3D construite : " + string.Join(", ", bilan.ToArray())
                      + ". Scène non sauvegardée (à l'orchestrateur de décider).");
            return racine;
        }

        static void Compter(Dictionary<string, int> c, string nom)
        { c[nom] = c.ContainsKey(nom) ? c[nom] + 1 : 1; }

        // ------------------------------------------------------------------
        // Bruit déterministe (value noise + fbm) : relief, écorce, déplacements.
        // ------------------------------------------------------------------
        static float Hash(int x, int y)
        {
            int h = x * 374761393 + y * 668265263;
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }
        static float Bruit(float x, float y)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float xf = x - xi, yf = y - yi;
            float u = xf * xf * (3f - 2f * xf), v = yf * yf * (3f - 2f * yf);
            return Mathf.Lerp(
                Mathf.Lerp(Hash(xi, yi), Hash(xi + 1, yi), u),
                Mathf.Lerp(Hash(xi, yi + 1), Hash(xi + 1, yi + 1), u), v);
        }
        static float Fbm(float x, float y, int octaves)
        {
            float somme = 0f, amp = 0.5f, freq = 1f;
            for (int i = 0; i < octaves; i++)
            { somme += amp * Bruit(x * freq, y * freq); freq *= 2.03f; amp *= 0.5f; }
            return somme; // ~0..1
        }
        static float Alea(float min, float max) { return min + (float)rng.NextDouble() * (max - min); }
        static float Lisse(float a, float b, float x)
        { float t = Mathf.Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }

        // ------------------------------------------------------------------
        // Relief analytique : le Terrain ET les placements lisent la même
        // fonction, donc rien ne flotte ni ne s'enterre.
        // ------------------------------------------------------------------
        static float HauteurBase(float x, float z)
        {
            float h = Fbm(x * 0.018f + 40f, z * 0.018f + 40f, 4) * 2.6f
                    + Fbm(x * 0.07f, z * 0.07f, 3) * 0.55f;
            // Bords relevés hors enceinte seulement (montagnes de
            // bordure), jamais dans les rues de la ville.
            float dFort = PlanVilleVasteT1.DistanceForteresse(x, z);
            h += Lisse(1.02f, 1.30f, dFort) * 3.4f;
            return h;
        }

        static float DistanceChemin(float x, float z, out Vector2 plusProche)
        {
            var p = new Vector2(x, z);
            float meilleure = float.MaxValue; plusProche = CourbeChemin[0];
            for (int i = 0; i < CourbeChemin.Length - 1; i++)
            {
                Vector2 a = CourbeChemin[i], b = CourbeChemin[i + 1];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                Vector2 q = a + ab * t;
                float d = Vector2.Distance(p, q);
                if (d < meilleure) { meilleure = d; plusProche = q; }
            }
            return meilleure;
        }

        static float HauteurSol(float x, float z)
        {
            float h = HauteurBase(x, z);
            // Plateau de ville : tout l'intérieur de la forteresse
            // est plat (maisons très espacées plantées au sol, rues
            // pavées sans pente), fondu vers le relief extérieur
            // seulement hors du mur.
            float dFort = PlanVilleVasteT1.DistanceForteresse(x, z);
            h = Mathf.Lerp(HauteurPlateauVille, h,
                Lisse(0.94f, 1.16f, dFort));
            // Couloir porte sud -> Abords : descente douce du
            // plateau vers le terrain des Abords (z=-60).
            if (Mathf.Abs(x) < 8f && z < -44f)
                h = Mathf.Lerp(h, HauteurBase(x, z),
                    Lisse(-54f, -60f, z) * (1f - Lisse(4f, 8f, Mathf.Abs(x))));
            // Sentier extérieur : épouse la hauteur de son axe.
            Vector2 axe;
            float dChemin = DistanceChemin(x, z, out axe);
            float hAxe = HauteurBase(axe.x, axe.y);
            h = Mathf.Lerp(hAxe, h, Lisse(LargeurChemin * 0.55f, LargeurChemin * 0.55f + 4.5f, dChemin));
            // Le plateau reprend la main dans l'enceinte (le sentier
            // extérieur ne doit pas creuser les rues pavées).
            h = Mathf.Lerp(HauteurPlateauVille, h,
                Lisse(0.94f, 1.16f, dFort));
            return Mathf.Clamp(h, 0.05f, HauteurMax - 0.2f);
        }

        static Vector3 AuSol(float x, float z, float enfoncement = 0f)
        { return new Vector3(x, HauteurSol(x, z) - enfoncement, z); }

        // ------------------------------------------------------------------
        // Terrain : relief doux + splatmap (herbe / chemin / terre sombre /
        // herbe claire en plaques), tuiles PBR existantes de NaturePeinte.
        // ------------------------------------------------------------------
        static void ConstruireTerrain(Transform parent)
        {
            const int resH = 257, resA = 512;
            var data = new TerrainData
            {
                heightmapResolution = resH,
                alphamapResolution = resA,
                baseMapResolution = 512,
                size = new Vector3(LargeurTerrain, HauteurMax, ProfondeurTerrain),
            };

            var hauteurs = new float[resH, resH];
            for (int j = 0; j < resH; j++)
                for (int i = 0; i < resH; i++)
                {
                    float x = TerrainMin.x + LargeurTerrain * i / (resH - 1);
                    float z = TerrainMin.y + ProfondeurTerrain * j / (resH - 1);
                    hauteurs[j, i] = HauteurSol(x, z) / HauteurMax;
                }
            data.SetHeights(0, 0, hauteurs);

            var normaleSol = (Texture2D)AssetDatabase.LoadAssetAtPath<Texture2D>(
                Racine + "/Textures/normale_sol.asset");
            data.terrainLayers = new[]
            {
                Couche("couche_herbe", "Assets/Aubelia/PortComplet/Monde/T1/TexturesSolReference/herbe_bordure_reference.png",
                       normaleSol, 6.8f, new Color(0.94f, 0.98f, 0.90f)),
                Couche("couche_chemin", "Assets/Aubelia/PortComplet/Monde/T1/TexturesSolReference/terre_battue_reference.png",
                       normaleSol, 5.6f, new Color(0.86f, 0.84f, 0.82f)),
                // Transition terre/herbe des sous-bois et bordures.
                Couche("couche_terre_sombre", "Assets/Aubelia/PortComplet/Monde/T1/TexturesSolReference/melange_terre_herbe_reference.png",
                       normaleSol, 6.4f, new Color(0.72f, 0.74f, 0.70f)),
                // Herbe olive à terre visible, jamais plaque lime.
                Couche("couche_herbe_claire", "Assets/Aubelia/PortComplet/Monde/T1/TexturesSolReference/herbe_bordure_reference.png",
                       normaleSol, 8.6f, new Color(1.02f, 1.04f, 0.94f))
            };

            var alpha = new float[resA, resA, 4];
            for (int j = 0; j < resA; j++)
                for (int i = 0; i < resA; i++)
                {
                    float x = TerrainMin.x + LargeurTerrain * i / (resA - 1);
                    float z = TerrainMin.y + ProfondeurTerrain * j / (resA - 1);
                    Vector2 axe;
                    float dChemin = DistanceChemin(x, z, out axe);
                    float chemin = 1f - Lisse(LargeurChemin * 0.34f, LargeurChemin * 0.86f, dChemin);
                    // Bord du chemin irrégulier : le bruit mange la limite.
                    chemin *= 0.72f + 0.52f * Fbm(x * 0.22f, z * 0.22f, 3);
                    float pente = Pente(x, z);
                    float sombre = Mathf.Clamp01(Lisse(0.32f, 0.62f, pente)
                        + Lisse(1.02f, 1.30f,
                            PlanVilleVasteT1.DistanceForteresse(x, z)) * 0.55f);
                    float claire = Lisse(0.48f, 0.86f, Fbm(x * 0.035f + 90f, z * 0.035f, 3)) * 0.55f;
                    float herbe = 1f;
                    float total = herbe + chemin * 2.2f + sombre + claire;
                    alpha[j, i, 0] = herbe / total;
                    alpha[j, i, 1] = chemin * 2.2f / total;
                    alpha[j, i, 2] = sombre / total;
                    alpha[j, i, 3] = claire / total;
                }
            data.SetAlphamaps(0, 0, alpha);

            string cheminData = Racine + "/Terrain/TerrainNatureCorepunk.asset";
            AssetDatabase.DeleteAsset(cheminData);
            AssetDatabase.CreateAsset(data, cheminData);

            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Sol — terrain relief doux + chemin";
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(TerrainMin.x, 0f, TerrainMin.y);
            var terrain = go.GetComponent<Terrain>();
            var shaderTerrain = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (shaderTerrain != null)
            {
                var matTerrain = new Material(shaderTerrain);
                string cheminMat = Racine + "/Materiaux/terrain_nature.mat";
                AssetDatabase.DeleteAsset(cheminMat);
                AssetDatabase.CreateAsset(matTerrain, cheminMat);
                terrain.materialTemplate = matTerrain;
            }
            terrain.shadowCastingMode = ShadowCastingMode.Off;
            // Pas d'herbe Terrain (billboards) : le sous-bois est en volumes.
            terrain.drawInstanced = true;
        }

        static float Pente(float x, float z)
        {
            float e = 1.2f;
            float dx = HauteurSol(x + e, z) - HauteurSol(x - e, z);
            float dz = HauteurSol(x, z + e) - HauteurSol(x, z - e);
            return Mathf.Sqrt(dx * dx + dz * dz) / (2f * e);
        }

        static TerrainLayer Couche(string nom, string diffuse, Texture2D normale,
                                   float tuile, Color teinte)
        {
            var couche = new TerrainLayer
            {
                diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(diffuse),
                normalMapTexture = normale,
                tileSize = new Vector2(tuile, tuile),
                diffuseRemapMin = Vector4.zero,
                diffuseRemapMax = new Vector4(teinte.r, teinte.g, teinte.b, 1f),
                metallic = 0f,
                smoothness = 0.05f,
                normalScale = 0.55f,
            };
            if (couche.diffuseTexture == null)
                Debug.LogWarning("Nature Corepunk : tuile de sol manquante " + diffuse);
            string chemin = Racine + "/Terrain/" + nom + ".terrainlayer";
            AssetDatabase.DeleteAsset(chemin);
            AssetDatabase.CreateAsset(couche, chemin);
            return couche;
        }

        // ------------------------------------------------------------------
        // Textures générées (écorce, grappes de feuilles, lame d'herbe,
        // normale de sol) + matériaux URP Lit. Aucun asset d'arbre 3D
        // n'existe dans le projet : le feuillage en volume porte ces
        // textures, teintées par famille dans la palette Aubelia.
        // ------------------------------------------------------------------
        static void GenererTexturesEtMateriaux()
        {
            var ecorce = TextureEcorce();
            var feuilles = TextureFeuilles();
            var lame = TextureLame();
            SauverTexture(TextureNormaleDepuisBruit(256, 2.2f, 0.8f), "normale_sol");
            var normaleEcorce = SauverTexture(TextureNormaleDepuisBruit(256, 1.2f, 1.4f), "normale_ecorce");

            materiaux["ecorce"] = Materiau("ecorce", ecorce, normaleEcorce,
                new Color(0.56f, 0.45f, 0.36f), 0.08f, false); // écorce sombre vieillie
            materiaux["ecorce_sombre"] = Materiau("ecorce_sombre", ecorce, normaleEcorce,
                new Color(0.34f, 0.27f, 0.22f), 0.05f, false);
            // Verts profonds Corepunk, ombres jamais noires (charbon/obsidienne).
            materiaux["conifere"] = Materiau("feuillage_conifere", feuilles, null,
                new Color(0.30f, 0.40f, 0.31f), 0.12f, true); // conifère profond
            materiaux["feuillu"] = Materiau("feuillage_feuillu", feuilles, null,
                new Color(0.44f, 0.52f, 0.37f), 0.14f, true); // feuillu olive contenu
            materiaux["automne"] = Materiau("feuillage_automne", feuilles, null,
                new Color(0.88f, 0.52f, 0.30f), 0.12f, true); // accent orangé réf. 1
            materiaux["buisson"] = Materiau("feuillage_buisson", feuilles, null,
                new Color(0.39f, 0.48f, 0.35f), 0.12f, true); // buisson olive
            materiaux["haie"] = Materiau("feuillage_haie", feuilles, null,
                new Color(0.36f, 0.46f, 0.34f), 0.10f, true); // haie olive
            materiaux["fougere"] = Materiau("fougere", lame, null,
                new Color(0.44f, 0.55f, 0.42f), 0.10f, false); // T1 olive
            materiaux["herbe"] = Materiau("herbe_volume", lame, null,
                new Color(0.50f, 0.60f, 0.44f), 0.08f, false); // T1 olive (était lime 0.54,0.67,0.40)
            materiaux["rocher"] = MateriauRocher(false);
            materiaux["rocher_mousse"] = MateriauRocher(true);
        }

        static Texture2D SauverTexture(Texture2D tex, string nom)
        {
            tex.name = nom;
            tex.wrapMode = TextureWrapMode.Repeat;
            string chemin = Racine + "/Textures/" + nom + ".asset";
            AssetDatabase.DeleteAsset(chemin);
            AssetDatabase.CreateAsset(tex, chemin);
            return tex;
        }

        static Texture2D TextureEcorce()
        {
            const int w = 256, h = 512;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // Stries verticales : bruit très étiré en Y + fissures.
                    float strie = Fbm(x * 0.14f, y * 0.012f, 4);
                    float fissure = Mathf.Pow(Mathf.Abs(Mathf.Sin(
                        x * 0.55f + Fbm(x * 0.05f, y * 0.02f, 3) * 9f)), 3f);
                    float v = 0.35f + strie * 0.75f - (1f - fissure) * 0.28f;
                    px[y * w + x] = new Color(v, v * 0.88f, v * 0.76f, 1f);
                }
            tex.SetPixels(px); tex.Apply();
            return SauverTexture(tex, "ecorce");
        }

        // Grappes de feuilles : centaines de petites ellipses orientées,
        // trous alpha entre les grappes -> silhouette feuillue en alpha-clip.
        static Texture2D TextureFeuilles()
        {
            const int s = 512;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true);
            var px = new Color[s * s]; // transparent
            var local = new System.Random(777);
            for (int n = 0; n < 1500; n++)
            {
                float cx = (float)local.NextDouble() * s;
                float cy = (float)local.NextDouble() * s;
                float longueur = 14f + (float)local.NextDouble() * 22f;
                float largeur = longueur * (0.32f + (float)local.NextDouble() * 0.2f);
                float angle = (float)local.NextDouble() * Mathf.PI * 2f;
                float ca = Mathf.Cos(angle), sa = Mathf.Sin(angle);
                float lumiere = 0.45f + (float)local.NextDouble() * 0.65f;
                var teinte = new Color(lumiere * 0.78f, lumiere * 0.92f, lumiere * 0.62f, 1f); // T1 olive
                int rayon = Mathf.CeilToInt(longueur);
                for (int y = -rayon; y <= rayon; y++)
                    for (int x = -rayon; x <= rayon; x++)
                    {
                        float u = (x * ca + y * sa) / longueur;
                        float v = (-x * sa + y * ca) / largeur;
                        float d = u * u + v * v;
                        if (d > 1f) continue;
                        int pxX = ((Mathf.RoundToInt(cx) + x) % s + s) % s;
                        int pxY = ((Mathf.RoundToInt(cy) + y) % s + s) % s;
                        float nervure = 1f - Mathf.Abs(v) * 0.35f; // centre plus clair
                        var c = teinte * nervure; c.a = 1f;
                        px[pxY * s + pxX] = c;
                    }
            }
            tex.SetPixels(px); tex.Apply();
            tex.mipMapBias = -0.6f; // limite l'érosion alpha-clip au loin
            return SauverTexture(tex, "grappes_feuilles");
        }

        // Lame : dégradé sombre à la base -> pointe claire, nervure centrale.
        static Texture2D TextureLame()
        {
            const int w = 64, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = y / (float)(h - 1);
                    float centre = 1f - Mathf.Abs(x / (float)(w - 1) - 0.5f) * 1.4f;
                    float lum = (0.35f + v * 0.75f) * Mathf.Clamp01(centre);
                    px[y * w + x] = new Color(lum * 0.76f, lum * 0.90f, lum * 0.60f, 1f); // T1 olive
                }
            tex.SetPixels(px); tex.Apply();
            return SauverTexture(tex, "lame_herbe");
        }

        static Texture2D TextureNormaleDepuisBruit(int s, float frequence, float force)
        {
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, true, true);
            var px = new Color[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float e = 1.5f;
                    float dx = Fbm((x + e) * frequence / s * 8f, y * frequence / s * 8f, 4)
                             - Fbm((x - e) * frequence / s * 8f, y * frequence / s * 8f, 4);
                    float dy = Fbm(x * frequence / s * 8f, (y + e) * frequence / s * 8f, 4)
                             - Fbm(x * frequence / s * 8f, (y - e) * frequence / s * 8f, 4);
                    var n = new Vector3(-dx * force * 6f, -dy * force * 6f, 1f).normalized;
                    px[y * s + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            tex.SetPixels(px); tex.Apply();
            return tex;
        }

        static Material Materiau(string nom, Texture2D baseMap, Texture2D normale,
                                 Color teinte, float douceur, bool alphaClip)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nom, enableInstancing = true }; // PERF 2026-12-16
            m.SetTexture("_BaseMap", baseMap);
            m.SetColor("_BaseColor", teinte);
            if (normale != null)
            { m.SetTexture("_BumpMap", normale); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 0.8f); }
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", douceur);
            m.SetFloat("_Cull", 0f); // volumes feuillus/lames lisibles des deux côtés
            if (alphaClip)
            {
                m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.42f);
                m.EnableKeyword("_ALPHATEST_ON");
            }
            m.enableInstancing = true;
            string chemin = Racine + "/Materiaux/" + nom + ".mat";
            AssetDatabase.DeleteAsset(chemin);
            AssetDatabase.CreateAsset(m, chemin);
            return m;
        }

        // Rocher PolyHaven CC0 rock_07 : mêmes cartes PBR que
        // CreerPrefabsPolyHaven (diff / nor_gl / ao / metal_smooth).
        static Material MateriauRocher(bool mousse)
        {
            const string dossier = "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07";
            string nom = mousse ? "rocher_polyhaven_mousse" : "rocher_polyhaven";
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = nom, enableInstancing = true }; // PERF 2026-12-16
            m.SetTexture("_BaseMap", ChargerTex(dossier + "/rock_07_diff_2k.jpg"));
            m.SetColor("_BaseColor", mousse
                ? new Color(0.60f, 0.72f, 0.56f)   // voile de mousse vert Aubelia
                : new Color(1.02f, 0.99f, 0.94f)); // pierre chaude, pas grise froide
            var normale = ChargerTex(dossier + "/rock_07_nor_gl_2k.jpg");
            if (normale != null)
            {
                var imp = AssetImporter.GetAtPath(dossier + "/rock_07_nor_gl_2k.jpg") as TextureImporter;
                if (imp != null && imp.textureType != TextureImporterType.NormalMap)
                { imp.textureType = TextureImporterType.NormalMap; imp.SaveAndReimport(); }
                m.SetTexture("_BumpMap", normale); m.EnableKeyword("_NORMALMAP");
            }
            m.SetTexture("_OcclusionMap", ChargerTex(dossier + "/rock_07_ao_2k.jpg"));
            m.SetTexture("_MetallicGlossMap", ChargerTex(dossier + "/rock_07_metal_smooth_2k.png"));
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_Metallic", 1f); m.SetFloat("_Smoothness", 1f);
            m.enableInstancing = true;
            string chemin = Racine + "/Materiaux/" + nom + ".mat";
            AssetDatabase.DeleteAsset(chemin);
            AssetDatabase.CreateAsset(m, chemin);
            return m;
        }

        static Texture2D ChargerTex(string chemin)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
            if (t == null) Debug.LogWarning("Nature Corepunk : texture manquante " + chemin);
            return t;
        }

        // ------------------------------------------------------------------
        // Construction de meshes en volume (tubes, blobs, lames).
        // ------------------------------------------------------------------
        sealed class Atelier
        {
            public readonly List<Vector3> sommets = new List<Vector3>();
            public readonly List<Vector3> normales = new List<Vector3>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public readonly List<int> triangles = new List<int>();

            public Mesh VersMesh(string nom)
            {
                var mesh = new Mesh { name = nom };
                mesh.indexFormat = sommets.Count > 65000
                    ? UnityEngine.Rendering.IndexFormat.UInt32
                    : UnityEngine.Rendering.IndexFormat.UInt16;
                mesh.SetVertices(sommets);
                mesh.SetNormals(normales);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                string chemin = Racine + "/Meshes/" + nom + ".asset";
                AssetDatabase.DeleteAsset(chemin);
                AssetDatabase.CreateAsset(mesh, chemin);
                return mesh;
            }

            // Tube effilé le long d'une courbe (tronc, branche, racine, rondin).
            public void Tube(List<Vector3> points, float rayonBase, float rayonTip,
                             int radial, float graine, float uvV)
            {
                int anneaux = points.Count;
                int debut = sommets.Count;
                var refHaut = Vector3.up;
                for (int i = 0; i < anneaux; i++)
                {
                    Vector3 tangente = i == 0 ? points[1] - points[0]
                        : i == anneaux - 1 ? points[i] - points[i - 1]
                        : points[i + 1] - points[i - 1];
                    tangente.Normalize();
                    if (Mathf.Abs(Vector3.Dot(tangente, refHaut)) > 0.92f) refHaut = Vector3.right;
                    Vector3 n = Vector3.Cross(refHaut, tangente).normalized;
                    Vector3 b = Vector3.Cross(tangente, n);
                    float t = i / (float)(anneaux - 1);
                    float rayon = Mathf.Lerp(rayonBase, rayonTip, Mathf.Pow(t, 0.8f));
                    // Évasement des racines au pied.
                    if (i == 0) rayon *= 1.7f; else if (i == 1) rayon *= 1.25f;
                    for (int k = 0; k <= radial; k++)
                    {
                        float a = k / (float)radial * Mathf.PI * 2f;
                        Vector3 dir = n * Mathf.Cos(a) + b * Mathf.Sin(a);
                        float rugosite = 0.88f + 0.24f * Fbm(
                            Mathf.Cos(a) * 2f + graine, t * 6f + Mathf.Sin(a) * 2f, 3);
                        sommets.Add(points[i] + dir * rayon * rugosite);
                        normales.Add(dir);
                        uvs.Add(new Vector2(k / (float)radial * 2f, t * uvV));
                    }
                }
                for (int i = 0; i < anneaux - 1; i++)
                    for (int k = 0; k < radial; k++)
                    {
                        int a = debut + i * (radial + 1) + k;
                        int b2 = a + radial + 1;
                        triangles.AddRange(new[] { a, a + 1, b2, a + 1, b2 + 1, b2 });
                    }
            }

            // Blob feuillu : icosphère subdivisée, déplacée par bruit,
            // aplatie selon l'échelle — jamais une sphère lisse de démo.
            public void Blob(Vector3 centre, Vector3 echelle, float graine, float rugosite = 0.30f)
            {
                var dirs = Icosphere();
                int debut = sommets.Count;
                foreach (var d in dirs.sommets)
                {
                    float deplacement = 1f + (Fbm(d.x * 2.2f + graine, d.y * 2.2f + d.z * 1.7f, 3) - 0.5f)
                                         * 2f * rugosite;
                    sommets.Add(centre + Vector3.Scale(d * deplacement, echelle));
                    normales.Add(d);
                    uvs.Add(new Vector2(Mathf.Atan2(d.z, d.x) / (Mathf.PI * 2f) + 0.5f,
                                        Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) / Mathf.PI + 0.5f) * 2f);
                }
                foreach (int idx in dirs.triangles) triangles.Add(debut + idx);
            }

            // Lame arquée (herbe, fougère) : ruban effilé qui retombe.
            public void Lame(Vector3 basePos, float yaw, float longueur, float largeur,
                             float hauteur, float chute)
            {
                const int segments = 4;
                int debut = sommets.Count;
                Vector3 avant = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
                Vector3 cote = new Vector3(avant.z, 0f, -avant.x);
                for (int i = 0; i <= segments; i++)
                {
                    float t = i / (float)segments;
                    Vector3 centre = basePos + avant * (longueur * t)
                                   + Vector3.up * (hauteur * Mathf.Sin(t * Mathf.PI * 0.62f)
                                                   - chute * t * t);
                    float demiLargeur = largeur * 0.5f * (1f - t * 0.92f);
                    sommets.Add(centre - cote * demiLargeur);
                    sommets.Add(centre + cote * demiLargeur);
                    normales.Add(Vector3.up);
                    normales.Add(Vector3.up);
                    uvs.Add(new Vector2(0f, t));
                    uvs.Add(new Vector2(1f, t));
                }
                for (int i = 0; i < segments; i++)
                {
                    int a = debut + i * 2;
                    triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
                }
            }
        }

        static Atelier icosphereCache;
        static Atelier Icosphere()
        {
            if (icosphereCache != null) return icosphereCache;
            float t = (1f + Mathf.Sqrt(5f)) / 2f;
            var v = new List<Vector3>();
            foreach (var s in new[]
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            }) v.Add(s.normalized);
            var faces = new List<int>(new[]
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            });
            for (int subdivision = 0; subdivision < 2; subdivision++)
            {
                var milieux = new Dictionary<long, int>();
                var nouvelles = new List<int>();
                for (int i = 0; i < faces.Count; i += 3)
                {
                    int a = faces[i], b = faces[i + 1], c = faces[i + 2];
                    int ab = Milieu(v, milieux, a, b);
                    int bc = Milieu(v, milieux, b, c);
                    int ca = Milieu(v, milieux, c, a);
                    nouvelles.AddRange(new[]
                    { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                faces = nouvelles;
            }
            icosphereCache = new Atelier();
            icosphereCache.sommets.AddRange(v);
            icosphereCache.triangles.AddRange(faces);
            return icosphereCache;
        }
        static int Milieu(List<Vector3> v, Dictionary<long, int> cache, int a, int b)
        {
            long cle = ((long)Mathf.Min(a, b) << 32) | (uint)Mathf.Max(a, b);
            int idx;
            if (cache.TryGetValue(cle, out idx)) return idx;
            idx = v.Count;
            v.Add(((v[a] + v[b]) * 0.5f).normalized);
            cache[cle] = idx;
            return idx;
        }

        // ART P1 : arbres/buissons/haies/fougères = masses peintes
        // volumétriques + CC0 (NatureVolumetriqueP1), plus aucun blob.
        // Ici ne restent que touffes d'herbe, rondin et souche.
        static void GenererVariantesVegetales()
        {
            for (int i = 0; i < 3; i++)
            {
                var touffe = new Atelier();
                int lames = 13 + i * 4;
                for (int l = 0; l < lames; l++)
                {
                    float a = Alea(0f, Mathf.PI * 2f);
                    var basePos = new Vector3(Mathf.Cos(a) * Alea(0f, 0.16f), 0f,
                                              Mathf.Sin(a) * Alea(0f, 0.16f));
                    touffe.Lame(basePos, a + Alea(-0.5f, 0.5f), Alea(0.14f, 0.3f),
                                Alea(0.035f, 0.055f), Alea(0.34f, 0.55f), Alea(0.02f, 0.1f));
                }
                meshes["herbe" + i] = touffe.VersMesh("touffe_herbe_" + i);
            }

            var rondin = new Atelier();
            rondin.Tube(new List<Vector3>
            {
                new Vector3(-1.6f, 0.30f, 0f), new Vector3(-0.5f, 0.34f, 0.12f),
                new Vector3(0.6f, 0.30f, -0.08f), new Vector3(1.6f, 0.26f, 0.05f),
            }, 0.34f, 0.26f, 9, 12f, 3f);
            meshes["rondin"] = rondin.VersMesh("rondin_tombe");

            var soucheBois = new Atelier();
            soucheBois.Tube(new List<Vector3>
            { new Vector3(0f, -0.1f, 0f), new Vector3(0.03f, 0.35f, 0f), new Vector3(0f, 0.62f, 0.02f) },
                0.42f, 0.36f, 10, 33f, 1f);
            meshes["souche"] = soucheBois.VersMesh("souche");
        }

        // ------------------------------------------------------------------
        // Semis : forêt dense en bordures (brume réf. 1), feuillus près du
        // chemin, clairière et sentier dégagés, espacements respectés.
        // ------------------------------------------------------------------
        static bool EmplacementLibre(float x, float z, float margeChemin, float margeClairiere,
                                     List<Vector2> pris, float espacement)
        {
            if (x < TerrainMin.x + 3f || x > TerrainMax.x - 3f ||
                z < TerrainMin.y + 3f || z > TerrainMax.y - 3f) return false;
            // Aucun semis nature dans la forteresse : rues, cours et
            // place pavées dégagées (végétation de cour = AgrandirVilleT1).
            if (PlanVilleVasteT1.DansForteresse(x, z, -0.03f)) return false;
            Vector2 axe;
            if (DistanceChemin(x, z, out axe) < LargeurChemin * 0.5f + margeChemin) return false;
            if (Vector2.Distance(new Vector2(x, z), Clairiere) < RayonClairiere + margeClairiere)
                return false;
            if (pris != null)
                foreach (var p in pris)
                    if (Vector2.Distance(p, new Vector2(x, z)) < espacement) return false;
            return true;
        }

        static void SemerForet(Transform parent, Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Forêt — conifères et feuillus");
            groupe.transform.SetParent(parent, false);
            var pris = new List<Vector2>();

            // Anneau de conifères hauts vers les bords (fond de brume).
            int essais = 0, poses = 0;
            while (poses < 62 && essais++ < 2600)
            {
                float a = Alea(0f, Mathf.PI * 2f);
                float echelle = Alea(1.08f, 1.28f);
                float x = PlanVilleVasteT1.CentreForteresse.x +
                    Mathf.Cos(a) * PlanVilleVasteT1.RayonForteresseX * echelle;
                float z = PlanVilleVasteT1.CentreForteresse.y +
                    Mathf.Sin(a) * PlanVilleVasteT1.RayonForteresseZ * echelle;
                if (!EmplacementLibre(x, z, 2.6f, 2f, pris, 4.6f)) continue;
                pris.Add(new Vector2(x, z));
                NatureVolumetriqueP1.Poser(groupe.transform, "Conifère volumétrique P1",
                    AuSol(x, z, 0.12f), Alea(9.5f, 15f), EspeceNatureP1.Conifere,
                    Alea(0f, 360f), 0.36f, poses);
                poses++; Compter(compteurs, "conifères");
            }
            // Conifères épars plus près du chemin, comme la réf. 1.
            essais = 0; poses = 0;
            while (poses < 16 && essais++ < 1400)
            {
                float x = Alea(TerrainMin.x + 6f, TerrainMax.x - 6f), z = Alea(TerrainMin.y + 6f, TerrainMax.y - 6f);
                if (!EmplacementLibre(x, z, 3.4f, 3f, pris, 5.2f)) continue;
                pris.Add(new Vector2(x, z));
                NatureVolumetriqueP1.Poser(groupe.transform, "Conifère sentier volumétrique P1",
                    AuSol(x, z, 0.12f), Alea(8f, 12f), EspeceNatureP1.Conifere,
                    Alea(0f, 360f), 0.36f, poses + 40);
                poses++; Compter(compteurs, "conifères");
            }
            // Feuillus en lisière de clairière et de chemin + accents automne.
            essais = 0; poses = 0;
            while (poses < 30 && essais++ < 2200)
            {
                float x, z;
                if (poses % 2 == 0)
                {
                    float a = Alea(0f, Mathf.PI * 2f);
                    float echelle = Alea(1.05f, 1.22f);
                    x = PlanVilleVasteT1.CentreForteresse.x +
                        Mathf.Cos(a) * PlanVilleVasteT1.RayonForteresseX * echelle;
                    z = PlanVilleVasteT1.CentreForteresse.y +
                        Mathf.Sin(a) * PlanVilleVasteT1.RayonForteresseZ * echelle;
                }
                else { x = Alea(TerrainMin.x + 8f, TerrainMax.x - 8f); z = Alea(TerrainMin.y + 8f, TerrainMax.y - 8f); }
                if (!EmplacementLibre(x, z, 3.2f, 1.5f, pris, 5.6f)) continue;
                pris.Add(new Vector2(x, z));
                bool automne = poses % 7 == 3; // ~4 accents orangés, pas une forêt d'automne
                NatureVolumetriqueP1.Poser(groupe.transform,
                    automne ? "Feuillu automne volumétrique P1" : "Feuillu volumétrique P1",
                    AuSol(x, z, 0.12f), Alea(6.5f, 9.5f),
                    poses % 3 == 2 ? EspeceNatureP1.Peuplier : EspeceNatureP1.Chene,
                    Alea(0f, 360f), 0.42f, poses + 80, automne);
                poses++; Compter(compteurs, automne ? "feuillus automne" : "feuillus");
            }
        }

        // ------------------------------------------------------------------
        // Rochers PolyHaven : gros blocs lisses qui cadrent le chemin
        // (réf. 1), amas, cailloux de bordure. Variantes par échelle non
        // uniforme / rotation / mousse — un seul FBX dans le projet.
        // ------------------------------------------------------------------
        static void PoserRochers(Transform parent, Dictionary<string, int> compteurs)
        {
            const string cheminFbx =
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx";
            var modele = AssetDatabase.LoadAssetAtPath<GameObject>(cheminFbx);
            if (modele == null)
            {
                Debug.LogWarning("Nature Corepunk : FBX rocher manquant " + cheminFbx);
                return;
            }
            var groupe = new GameObject("Rochers PolyHaven");
            groupe.transform.SetParent(parent, false);

            // Taille native du modèle, pour viser des tailles en mètres.
            var temoin = (GameObject)PrefabUtility.InstantiatePrefab(modele);
            var bornes = new Bounds(temoin.transform.position, Vector3.zero);
            foreach (var rendu in temoin.GetComponentsInChildren<Renderer>())
                bornes.Encapsulate(rendu.bounds);
            float tailleNative = Mathf.Max(bornes.size.x, bornes.size.z);
            Object.DestroyImmediate(temoin);
            if (tailleNative < 0.01f) tailleNative = 1f;

            var pris = new List<Vector2>();
            // Gros blocs le long du chemin, décalés hors de la voie.
            for (int i = 0; i < 18; i++)
            {
                float t = i / 17f;
                Vector2 point = PointSurChemin(t);
                Vector2 tangente = (PointSurChemin(Mathf.Min(1f, t + 0.02f)) - point).normalized;
                Vector2 normale = new Vector2(-tangente.y, tangente.x);
                float cote = (i % 2 == 0 ? 1f : -1f) * Alea(3.6f, 6.2f);
                float x = point.x + normale.x * cote + Alea(-1.2f, 1.2f);
                float z = point.y + normale.y * cote + Alea(-1.2f, 1.2f);
                if (Vector2.Distance(new Vector2(x, z), Clairiere) < RayonClairiere + 1f) continue;
                float taille = Alea(1.8f, 3.6f);
                PoserRocher(groupe.transform, modele, tailleNative, x, z, taille, true);
                pris.Add(new Vector2(x, z));
                Compter(compteurs, "gros rochers");
            }
            // Amas épars en forêt + affleurements sur les bords relevés.
            int essais = 0, poses = 0;
            while (poses < 22 && essais++ < 1200)
            {
                float x = Alea(TerrainMin.x + 5f, TerrainMax.x - 5f), z = Alea(TerrainMin.y + 5f, TerrainMax.y - 5f);
                if (!EmplacementLibre(x, z, 1.6f, 1f, pris, 4.2f)) continue;
                pris.Add(new Vector2(x, z));
                PoserRocher(groupe.transform, modele, tailleNative, x, z, Alea(0.9f, 2.6f), true);
                poses++; Compter(compteurs, "rochers");
            }
            // Cailloux de bordure du sentier (sans collider : on marche dessus).
            for (int i = 0; i < 64; i++)
            {
                float t = Alea(0f, 1f);
                Vector2 point = PointSurChemin(t);
                Vector2 tangente = (PointSurChemin(Mathf.Min(1f, t + 0.02f)) - point).normalized;
                Vector2 normale = new Vector2(-tangente.y, tangente.x);
                float cote = (rng.NextDouble() < 0.5 ? -1f : 1f) * Alea(2.1f, 2.9f);
                float x = point.x + normale.x * cote;
                float z = point.y + normale.y * cote;
                PoserRocher(groupe.transform, modele, tailleNative, x, z, Alea(0.22f, 0.55f), false);
                Compter(compteurs, "cailloux");
            }
        }

        static Vector2 PointSurChemin(float t)
        {
            float total = 0f;
            var longueurs = new float[CourbeChemin.Length - 1];
            for (int i = 0; i < longueurs.Length; i++)
            { longueurs[i] = Vector2.Distance(CourbeChemin[i], CourbeChemin[i + 1]); total += longueurs[i]; }
            float cible = t * total;
            for (int i = 0; i < longueurs.Length; i++)
            {
                if (cible <= longueurs[i])
                    return Vector2.Lerp(CourbeChemin[i], CourbeChemin[i + 1], cible / longueurs[i]);
                cible -= longueurs[i];
            }
            return CourbeChemin[CourbeChemin.Length - 1];
        }

        static void PoserRocher(Transform parent, GameObject modele, float tailleNative,
                                float x, float z, float taille, bool collider)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(modele);
            go.name = taille > 1.6f ? "Gros rocher" : "Rocher";
            go.transform.SetParent(parent, false);
            float s = taille / tailleNative;
            // Échelle non uniforme : variantes lisibles du même FBX.
            go.transform.localScale = new Vector3(s * Alea(0.8f, 1.25f),
                                                  s * Alea(0.62f, 1f),
                                                  s * Alea(0.8f, 1.25f));
            go.transform.rotation = Quaternion.Euler(Alea(-7f, 7f), Alea(0f, 360f), Alea(-7f, 7f));
            // Enfoncé d'environ un quart : planté dans le sol, jamais posé dessus.
            go.transform.position = AuSol(x, z, taille * 0.16f);
            var mat = materiaux[rng.NextDouble() < 0.45 ? "rocher_mousse" : "rocher"];
            foreach (var rendu in go.GetComponentsInChildren<Renderer>())
            {
                rendu.sharedMaterial = mat;
                // PERF/LOD : cailloux < 0,6 m sans ombre portee (shadow
                // pass alpha/PBR pour une ombre quasi invisible) ;
                // gros rochers : ombre gardee, instancing deja actif.
                rendu.shadowCastingMode = taille >= 0.6f
                    ? ShadowCastingMode.On : ShadowCastingMode.Off;
                rendu.receiveShadows = true;
            }
            if (collider)
                foreach (var filtre in go.GetComponentsInChildren<MeshFilter>())
                    if (filtre.sharedMesh != null)
                    {
                        var col = filtre.gameObject.AddComponent<MeshCollider>();
                        col.sharedMesh = filtre.sharedMesh; // non convexe : statique
                    }
        }

        // ------------------------------------------------------------------
        // Sous-bois en volumes : buissons, fougères (denses près du chemin
        // comme la réf. 1), touffes d'herbe partout sauf sur la voie.
        // ------------------------------------------------------------------
        static void SemerSousBois(Transform parent, Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Sous-bois — buissons fougères herbes");
            groupe.transform.SetParent(parent, false);

            int essais = 0, poses = 0;
            while (poses < 64 && essais++ < 1800)
            {
                float x = Alea(TerrainMin.x + 4f, TerrainMax.x - 4f), z = Alea(TerrainMin.y + 4f, TerrainMax.y - 4f);
                if (!EmplacementLibre(x, z, 1.1f, -1.5f, null, 0f)) continue;
                // ART P1 : masse peinte volumétrique, plus de bulle.
                // Nom distinct : T1 ne le remplace plus (ancien nom "Buisson").
                NatureVolumetriqueP1.Poser(groupe.transform,
                    "Buisson volumétrique P1", AuSol(x, z, 0.05f),
                    Alea(0.8f, 1.4f), EspeceNatureP1.Buisson,
                    Alea(0f, 360f), 0.55f, poses);
                poses++; Compter(compteurs, "buissons");
            }

            // Fougères en nappes : grappes autour de points semés près du chemin.
            for (int nappe = 0; nappe < 26; nappe++)
            {
                float t = Alea(0f, 1f);
                Vector2 point = PointSurChemin(t);
                float a = Alea(0f, Mathf.PI * 2f);
                float cx = point.x + Mathf.Cos(a) * Alea(3.4f, 8f);
                float cz = point.y + Mathf.Sin(a) * Alea(3.4f, 8f);
                int nombre = 3 + rng.Next(4);
                for (int i = 0; i < nombre; i++)
                {
                    float x = cx + Alea(-1.6f, 1.6f), z = cz + Alea(-1.6f, 1.6f);
                    if (!EmplacementLibre(x, z, 0.7f, -2f, null, 0f)) continue;
                    NatureVolumetriqueP1.PoserFougereCC0(groupe.transform,
                        "Fougère CC0 PolyHaven", AuSol(x, z, 0.05f),
                        Alea(1.2f, 2.2f), Alea(0f, 360f));
                    Compter(compteurs, "fougères");
                }
            }

            // Herbe : dense hors chemin, quelques touffes en bordure de voie.
            essais = 0; poses = 0;
            while (poses < 420 && essais++ < 5200)
            {
                float x = Alea(TerrainMin.x + 3f, TerrainMax.x - 3f), z = Alea(TerrainMin.y + 3f, TerrainMax.y - 3f);
                Vector2 axe;
                float dChemin = DistanceChemin(x, z, out axe);
                if (dChemin < LargeurChemin * 0.5f - 0.35f) continue;
                float densite = Fbm(x * 0.05f + 7f, z * 0.05f, 3);
                if (rng.NextDouble() > densite * 1.5f) continue; // plaques, pas un tapis
                PoserVolume(groupe.transform, meshes["herbe" + (poses % 3)],
                    materiaux["herbe"], "Touffe d'herbe", x, z, Alea(0.8f, 1.6f), false);
                poses++; Compter(compteurs, "touffes d'herbe");
            }
        }

        static GameObject PoserVolume(Transform parent, Mesh mesh, Material mat, string nom,
                                      float x, float z, float echelle, bool ombre)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            go.transform.position = AuSol(x, z, 0.05f);
            go.transform.rotation = Quaternion.Euler(0f, Alea(0f, 360f), 0f);
            go.transform.localScale = new Vector3(echelle * Alea(0.85f, 1.15f),
                                                  echelle * Alea(0.85f, 1.1f),
                                                  echelle * Alea(0.85f, 1.15f));
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rendu = go.AddComponent<MeshRenderer>();
            rendu.sharedMaterial = mat;
            rendu.shadowCastingMode = ombre ? ShadowCastingMode.On : ShadowCastingMode.Off;
            rendu.receiveShadows = true;
            return go;
        }

        // Haies en bordure de clairière (réf. ville) + bois mort en forêt.
        static void PoserHaiesEtBoisMort(Transform parent, Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Haies et bois mort");
            groupe.transform.SetParent(parent, false);

            // Haies de place = VegetationCadreVilleT1 seulement
            // (place presque sans végétation, Dave) : aucun arc ici.
            foreach (var arc in new Vector2[0])
            {
                int segments = 7;
                for (int i = 0; i < segments; i++)
                {
                    float a = Mathf.Lerp(arc.x, arc.y, i / (float)(segments - 1));
                    float x = Clairiere.x + Mathf.Cos(a) * (RayonClairiere - 0.5f);
                    float z = Clairiere.y + Mathf.Sin(a) * (RayonClairiere - 0.5f);
                    Vector2 axe;
                    if (DistanceChemin(x, z, out axe) < LargeurChemin) continue;
                    var go = NatureVolumetriqueP1.Poser(groupe.transform,
                        "Haie volumétrique P1", AuSol(x, z, 0.05f), 1.15f,
                        EspeceNatureP1.Haie, -a * Mathf.Rad2Deg + 90f, 0f, segments);
                    var col = go.AddComponent<BoxCollider>();
                    // Unites locales (echelle 1,15 appliquee) : ~4,2 x 1,1 x 1,1 m.
                    col.size = new Vector3(3.65f, 0.96f, 0.96f);
                    col.center = Vector3.up * 0.48f;
                    Compter(compteurs, "haies");
                }
            }

            int essais = 0, poses = 0;
            while (poses < 5 && essais++ < 500)
            {
                float x = Alea(TerrainMin.x + 8f, TerrainMax.x - 8f), z = Alea(TerrainMin.y + 8f, TerrainMax.y - 8f);
                if (!EmplacementLibre(x, z, 2.2f, 2f, null, 0f)) continue;
                var go = PoserVolume(groupe.transform, meshes["rondin"], materiaux["ecorce_sombre"],
                                     "Rondin tombé", x, z, Alea(0.9f, 1.4f), true);
                var col = go.AddComponent<CapsuleCollider>();
                col.direction = 0; col.radius = 0.32f; col.height = 3.2f;
                col.center = Vector3.up * 0.3f;
                poses++; Compter(compteurs, "rondins");
            }
            essais = 0; poses = 0;
            while (poses < 6 && essais++ < 500)
            {
                float x = Alea(TerrainMin.x + 8f, TerrainMax.x - 8f), z = Alea(TerrainMin.y + 8f, TerrainMax.y - 8f);
                if (!EmplacementLibre(x, z, 1.8f, 1f, null, 0f)) continue;
                var go = PoserVolume(groupe.transform, meshes["souche"], materiaux["ecorce_sombre"],
                                     "Souche", x, z, Alea(0.8f, 1.3f), true);
                var capsule = go.AddComponent<CapsuleCollider>();
                capsule.radius = 0.4f; capsule.height = 0.7f; capsule.center = Vector3.up * 0.32f;
                poses++; Compter(compteurs, "souches");
            }
        }
    }
}
