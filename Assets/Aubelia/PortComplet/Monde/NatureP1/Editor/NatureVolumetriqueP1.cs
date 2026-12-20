// Aubelia Online — ART P1 Nature volumetrique (2026-12-15, local).
// Remplace le feuillage "images croisees / bulles lime" (defaut P1
// JEU-COMPLET-T1-T5) par des MASSES PEINTES EN VOLUME : grappes decoupees
// dans les images realistes existantes du projet (arbre_chene/parasol/
// peuplier, buisson_fleurs), recoloration olive mesuree (saturation verts
// atlas 0,452, bande cible Corepunk 0,43-0,55), disposees en anneaux/etages
// 3D autour du tronc image (layouts_nature_p1.json). Le code ne dessine
// rien : il decoupe (generer_atlas.py), ancre et integre. Aucune sphere,
// aucun quad croise unique : silhouette pleine a 0/45/90 degres.
// Perf (chantier PERF/LOD 2026-12-15, Docs/perf-lod.md) : LODGroup par
// pose (LOD0 art intact, LOD1 grappes /2 elargies, LOD2 grappes /3
// fusionnees 2 sous-meshes, ombre coupee au LOD2 seulement), materiaux
// enableInstancing (meme mesh variante + meme materiau = batches
// instancies), atlas unique. Avant : 4 draw calls/arbre sans LOD
// (~550 nature en foret T2, budget 400). Sous-bois CC0 (fern_02, shrub_04,
// CC0 verifiee, MD5 API) en accent.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aubelia.PortComplet.Monde.NatureP1.Editor
{
    public enum EspeceNatureP1 { Chene, Parasol, Peuplier, Conifere, Buisson, Haie }

    public static class NatureVolumetriqueP1
    {
        const string Racine = "Assets/Aubelia/PortComplet/Monde/NatureP1";
        const string CheminAtlas = Racine + "/Textures/atlas_nature_p1.png";
        const string CheminLayouts = Racine + "/Textures/layouts_nature_p1.json";

        // UV atlas (generer_atlas.py, atlas 2048x2560) : u0,v0,u1,v1,ratio.
        static readonly Dictionary<string, float[]> Tuiles =
            new Dictionary<string, float[]>
        {
            { "chene_grappe_1", new[] { 0.054688f, 0.854297f, 0.195312f, 0.945703f, 1.2308f } },
            { "chene_grappe_2", new[] { 0.299805f, 0.851953f, 0.449707f, 0.948438f, 1.2429f } },
            { "chene_grappe_3", new[] { 0.556152f, 0.857031f, 0.693359f, 0.943359f, 1.2715f } },
            { "chene_grappe_4", new[] { 0.804688f, 0.857031f, 0.944824f, 0.943359f, 1.2986f } },
            { "chene_grappe_5", new[] { 0.054688f, 0.653125f, 0.195312f, 0.747266f, 1.1950f } },
            { "chene_tronc", new[] { 0.317383f, 0.632812f, 0.432617f, 0.767188f, 0.6860f } },
            { "parasol_grappe_1", new[] { 0.559082f, 0.662891f, 0.690430f, 0.737109f, 1.4158f } },
            { "parasol_grappe_2", new[] { 0.806641f, 0.662891f, 0.943359f, 0.737109f, 1.4737f } },
            { "parasol_grappe_3", new[] { 0.051270f, 0.464063f, 0.198242f, 0.536328f, 1.6270f } },
            { "parasol_tronc", new[] { 0.340332f, 0.448438f, 0.409180f, 0.551562f, 0.5341f } },
            { "peuplier_grappe_1", new[] { 0.582520f, 0.462891f, 0.667480f, 0.537500f, 0.9110f } },
            { "peuplier_grappe_2", new[] { 0.832520f, 0.460156f, 0.917480f, 0.539844f, 0.8529f } },
            { "peuplier_grappe_3", new[] { 0.082520f, 0.260547f, 0.167480f, 0.339844f, 0.8571f } },
            { "peuplier_tronc", new[] { 0.347656f, 0.247656f, 0.402344f, 0.352734f, 0.4164f } },
            { "buisson_grappe_1", new[] { 0.569824f, 0.265625f, 0.680176f, 0.334766f, 1.2768f } },
            { "buisson_grappe_2", new[] { 0.818848f, 0.265625f, 0.931152f, 0.334766f, 1.2994f } },
            { "buisson_grappe_3", new[] { 0.059082f, 0.061719f, 0.190430f, 0.138281f, 1.3724f } },
        };

        [System.Serializable] class Grappe
        {
            public string tile; public float x, y, z, w, yaw, pitch;
            public int shade;
        }
        [System.Serializable] class EspeceLayout
        {
            public string nom, troncTuile; public float troncHauteur;
            public Grappe[] grappes;
        }
        [System.Serializable] class FichierLayouts { public EspeceLayout[] especes; }

        static Dictionary<string, EspeceLayout> layouts;
        static Material[] materiaux;          // 0 ombre, 1 milieu, 2 lumiere, 3 tronc
        static Material[] materiauxAutomne;
        static Material[] materiauxBuisson;   // haie/buisson : olive profond
        static Material[] materiauxLod2;      // fusion : feuillage moyen + tronc
        static Material[] materiauxAutomneLod2;
        static Material[] materiauxBuissonLod2;
        static readonly Dictionary<string, Mesh> meshesVariantes =
            new Dictionary<string, Mesh>();

        static string NomEspece(EspeceNatureP1 e)
        {
            switch (e)
            {
                case EspeceNatureP1.Chene: return "chene";
                case EspeceNatureP1.Parasol: return "parasol";
                case EspeceNatureP1.Peuplier: return "peuplier";
                case EspeceNatureP1.Conifere: return "conifere";
                case EspeceNatureP1.Buisson: return "buisson";
                default: return "haie";
            }
        }

        static void AssurerRessources()
        {
            if (layouts != null) return;
            layouts = new Dictionary<string, EspeceLayout>();
            if (File.Exists(CheminLayouts))
            {
                var f = JsonUtility.FromJson<FichierLayouts>(
                    File.ReadAllText(CheminLayouts));
                if (f != null && f.especes != null)
                    foreach (var e in f.especes) layouts[e.nom] = e;
            }
            if (layouts.Count == 0)
                ErreurUnique("layouts",
                    "[NatureP1] Layouts introuvables : " + CheminLayouts);

            var importeur = AssetImporter.GetAtPath(CheminAtlas) as TextureImporter;
            if (importeur != null && (!importeur.alphaIsTransparency
                || importeur.anisoLevel < 8))
            {
                importeur.alphaIsTransparency = true;
                importeur.mipmapEnabled = true;
                importeur.anisoLevel = 8;
                importeur.textureCompression = TextureImporterCompression.CompressedHQ;
                importeur.SaveAndReimport();
            }
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(CheminAtlas);
            atlasPeint = atlas;
            if (atlas == null)
                ErreurUnique("atlas",
                    "[NatureP1] Atlas introuvable : " + CheminAtlas);

            Directory.CreateDirectory(Racine + "/Materiaux");
            Directory.CreateDirectory(Racine + "/Meshes");
            materiaux = new[]
            {
                Materiau(atlas, "NatureP1_Ombre",   new Color(0.62f, 0.70f, 0.58f)),
                Materiau(atlas, "NatureP1_Milieu",  new Color(0.86f, 0.92f, 0.80f)),
                Materiau(atlas, "NatureP1_Lumiere", new Color(0.96f, 1.00f, 0.88f)),
                Materiau(atlas, "NatureP1_Tronc",   new Color(0.96f, 0.94f, 0.90f)),
            };
            // Buisson/haie (tuiles buisson_fleurs) : avec la teinte
            // arbre, les masses lisaient crème/jaune pâle en Play
            // (19 h 25, « cauliflower »), pas haie olive de la
            // référence. Recoloration seulement, même art peint :
            // olive profond, fleurs en accent muted.
            materiauxBuisson = new[]
            {
                Materiau(atlas, "NatureP1_BuissonOmbre",   new Color(0.36f, 0.47f, 0.32f)),
                Materiau(atlas, "NatureP1_BuissonMilieu",  new Color(0.53f, 0.67f, 0.43f)),
                Materiau(atlas, "NatureP1_BuissonLumiere", new Color(0.60f, 0.74f, 0.48f)),
                materiaux[3],
            };
            materiauxAutomne = new[]
            {
                Materiau(atlas, "NatureP1_AutomneOmbre",   new Color(0.85f, 0.52f, 0.34f)),
                Materiau(atlas, "NatureP1_AutomneMilieu",  new Color(1.15f, 0.68f, 0.38f)),
                Materiau(atlas, "NatureP1_AutomneLumiere", new Color(1.25f, 0.82f, 0.46f)),
                materiaux[3],
            };
            // LOD2 (>~90 m arbre) : teinte feuillage moyenne ponderee des
            // 3 nuances, silhouette/atlas inchanges, 2 sous-meshes au lieu de 4.
            materiauxLod2 = new[]
            {
                Materiau(atlas, "NatureP1_Lod2Feuillage", new Color(0.84f, 0.90f, 0.78f)),
                materiaux[3],
            };
            materiauxAutomneLod2 = new[]
            {
                Materiau(atlas, "NatureP1_AutomneLod2", new Color(1.10f, 0.70f, 0.40f)),
                materiaux[3],
            };
            materiauxBuissonLod2 = new[]
            {
                Materiau(atlas, "NatureP1_BuissonLod2", new Color(0.52f, 0.65f, 0.43f)),
                materiaux[3],
            };
        }

        static Material Materiau(Texture2D atlas, string nom, Color teinte)
        {
            string chemin = Racine + "/Materiaux/" + nom + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, chemin);
            }
            m.SetTexture("_BaseMap", atlas);
            m.SetColor("_BaseColor", teinte);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.08f);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.38f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f); // double face : grappes vues de dos
            // Instancing GPU : poses partageant variante+materiau sont
            // dessinees en batches instancies (si SRP Batcher URP actif,
            // il prend le relais : dans les deux cas cout CPU reduit,
            // aucun changement visuel). Voir Docs/perf-lod.md.
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Mesh combine d'une variante (hauteur normalisee 1).
        /// niveau 0 = art P1 intact ; 1 = 1 grappe/2 elargie x1,15,
        /// tronc 2 plans, 4 sous-meshes (teintes gardees) ; 2 = 1 grappe/3
        /// elargie x1,30, tronc 1 plan, fusion 2 sous-meshes. La cime
        /// (grappe la plus haute) est toujours gardee : silhouette tenue.
        /// Les layouts sont ordonnes en anneaux/etages, le pas regulier
        /// garde donc chaque etage/anneau (verifie sur layouts JSON).</summary>
        static Mesh MeshVariante(EspeceNatureP1 espece, int variante,
                                 int niveau = 0)
        {
            AssurerRessources();
            string cle = NomEspece(espece) + "_" + variante
                         + (niveau == 0 ? "" : "_lod" + niveau);
            Mesh mesh;
            if (meshesVariantes.TryGetValue(cle, out mesh) && mesh != null)
                return mesh;
            EspeceLayout layout;
            if (!layouts.TryGetValue(NomEspece(espece), out layout)) return null;

            var rng = new System.Random(20261215 + variante * 7919
                                        + (int)espece * 104729);
            var sommets = new List<Vector3>();
            var normales = new List<Vector3>();
            var uvs = new List<Vector2>();
            int nbSousMeshes = niveau >= 2 ? 2 : 4;
            var triangles = new List<int>[nbSousMeshes];
            for (int i = 0; i < nbSousMeshes; i++)
                triangles[i] = new List<int>();
            int sousTronc = niveau >= 2 ? 1 : 3;

            // Tronc image en plans croises (racines/branches peintes) :
            // 3 plans LOD0, 2 LOD1, 1 LOD2 (de loin, 1 plan suffit).
            int plansTronc = niveau == 0 ? 3 : niveau == 1 ? 2 : 1;
            if (!string.IsNullOrEmpty(layout.troncTuile))
                for (int k = 0; k < plansTronc; k++)
                    AjouterQuad(sommets, normales, uvs, triangles[sousTronc],
                        layout.troncTuile,
                        new Vector3(0f, layout.troncHauteur * 0.5f, 0f),
                        layout.troncHauteur,
                        k * (180f / plansTronc) + variante * 17f, 0f);

            int pas = niveau == 0 ? 1 : niveau == 1 ? 2 : 3;
            float elargissement = niveau == 0 ? 1f
                                  : niveau == 1 ? 1.15f : 1.30f;
            int indexCime = 0;
            for (int i = 1; i < layout.grappes.Length; i++)
                if (layout.grappes[i].y > layout.grappes[indexCime].y)
                    indexCime = i;
            for (int gi = 0; gi < layout.grappes.Length; gi++)
            {
                if (gi % pas != 0 && gi != indexCime) continue;
                var g = layout.grappes[gi];
                float jx = (float)(rng.NextDouble() - 0.5) * 0.05f;
                float jy = (float)(rng.NextDouble() - 0.5) * 0.04f;
                float jz = (float)(rng.NextDouble() - 0.5) * 0.05f;
                float echelle = 0.92f + (float)rng.NextDouble() * 0.16f;
                float yaw = g.yaw + variante * 23f
                            + (float)(rng.NextDouble() - 0.5) * 24f;
                int sous = niveau >= 2 ? 0 : Mathf.Clamp(g.shade, 0, 2);
                AjouterQuad(sommets, normales, uvs,
                    triangles[sous], g.tile,
                    new Vector3(g.x + jx, g.y + jy, g.z + jz),
                    g.w * echelle * elargissement, yaw, g.pitch);
            }

            mesh = new Mesh { name = "naturep1_" + cle };
            mesh.SetVertices(sommets);
            mesh.SetNormals(normales);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = nbSousMeshes;
            for (int i = 0; i < nbSousMeshes; i++)
                mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateBounds();

            string chemin = Racine + "/Meshes/naturep1_" + cle + ".asset";
            var meshExistant = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
            if (meshExistant != null)
            {
                EditorUtility.CopySerialized(mesh, meshExistant);
                EditorUtility.SetDirty(meshExistant);
                UnityEngine.Object.DestroyImmediate(mesh);
                mesh = meshExistant;
            }
            else AssetDatabase.CreateAsset(mesh, chemin);
            meshesVariantes[cle] = mesh;
            return mesh;
        }

        static void AjouterQuad(List<Vector3> sommets, List<Vector3> normales,
                                List<Vector2> uvs, List<int> triangles,
                                string tuile, Vector3 centre, float largeur,
                                float yawDeg, float pitchDeg)
        {
            float[] t;
            if (!Tuiles.TryGetValue(tuile, out t))
            {
                Debug.LogWarning("[NatureP1] Tuile inconnue : " + tuile);
                return;
            }
            float hauteur = largeur / t[4];
            var rot = Quaternion.Euler(pitchDeg, yawDeg, 0f);
            Vector3 droite = rot * Vector3.right * (largeur * 0.5f);
            Vector3 haut = rot * Vector3.up * (hauteur * 0.5f);
            int debut = sommets.Count;
            sommets.Add(centre - droite - haut);
            sommets.Add(centre + droite - haut);
            sommets.Add(centre + droite + haut);
            sommets.Add(centre - droite + haut);
            // Normale tiree vers le haut : lumiere douce de canopee,
            // jamais de grappe noire de profil (contraste doux Aubelia).
            Vector3 n = Vector3.Normalize(
                Vector3.Lerp(rot * Vector3.forward, Vector3.up, 0.65f));
            for (int i = 0; i < 4; i++) normales.Add(n);
            uvs.Add(new Vector2(t[0], t[1]));
            uvs.Add(new Vector2(t[2], t[1]));
            uvs.Add(new Vector2(t[2], t[3]));
            uvs.Add(new Vector2(t[0], t[3]));
            triangles.AddRange(new[]
                { debut, debut + 2, debut + 1, debut, debut + 3, debut + 2 });
        }

        /// <summary>
        // ---- Vrais modeles 3D CC0 Quaternius (2026-12-15) ----
        // Verdict Play Dave : les masses peintes lisaient etranges /
        // pas assez 3D Ragnarok-Corepunk. Poser pose donc les modeles
        // CC0 de ModelesCC0/ (voir CREDITS.md + manifeste.json :
        // licence CC0, dims/tris/pivots mesures) pour TOUTES les
        // cartes qui passent par ce builder partage. Mapping :
        // Chene -> CommonTree_1 (variante graine%3==2 : Birch_1),
        // Peuplier -> CommonTree_3, Parasol -> TwistedTree_1
        // (hauteur cible ~9 m = echelle ~0,54, le ~0,5 du manifeste),
        // Conifere -> Pine_1, Buisson/Haie -> Bush_Common (haie =
        // 3 buissons alignes sur la longueur 3,6 x hauteur, aucun
        // etirement). Feuilles : textures olive derivees
        // (generer_feuilles_olive.py, les natives lime/rouge saturees
        // ne se desaturent pas par teinte materiau), rouge seulement
        // en accent automne explicite (automne=true). Iteration 2
        // (tournee QA 21 h 51) : feuilles olive profond desature
        // (textures regenerees, teintes materiau < 0,92 qui ne
        // reliment pas, smoothness feuilles 0,04), buissons meme
        // famille plus profonde + echelle non uniforme, troncs
        // brun-gris (ecorce normale native orange S 0,52 -> teinte
        // 0,60/0,67/0,73 ; torsadee deja grise -> teinte neutre).
        // Garde-fou P0-4
        // (audit tournee nuit) : modele/texture absent -> LogError
        // unique + repli masse peinte ; si la masse est aussi
        // absente -> retour null, jamais de collider invisible seul
        // (recidive Play 19 h 18 interdite).
        const string RacineCC0 = Racine + "/ModelesCC0";
        static readonly HashSet<string> erreursSignalees =
            new HashSet<string>();
        static readonly Dictionary<string, Material> materiauxCC0 =
            new Dictionary<string, Material>();
        static readonly Dictionary<string, Vector2> mesuresCC0 =
            new Dictionary<string, Vector2>(); // hauteur native, minY
        static Texture2D atlasPeint;

        static void ErreurUnique(string cle, string message)
        {
            if (erreursSignalees.Add(cle)) Debug.LogError(message);
        }

        sealed class ModeleArbreCC0
        {
            public string Chemin;
            public float HauteurManifeste, MinYManifeste;
            public Material Ecorce, Feuilles;
        }

        // Import texture plafonne proprement par le builder (pas de
        // .meta ecrit a la main) : ecorce/normale 1024 max (natives
        // 2048), feuilles 1024, alpha preserve en mips pour le
        // cutout lointain. Ne reimporte que si un reglage differe.
        static Texture2D ChargerTextureCC0(string chemin, int maxTaille,
                                           bool normale, bool alpha)
        {
            var importeur = AssetImporter.GetAtPath(chemin)
                as TextureImporter;
            if (importeur == null)
            {
                ErreurUnique("tex:" + chemin,
                    "[NatureP1] Texture CC0 introuvable : " + chemin);
                return null;
            }
            var typeVoulu = normale ? TextureImporterType.NormalMap
                                    : TextureImporterType.Default;
            if (importeur.maxTextureSize > maxTaille
                || importeur.textureType != typeVoulu
                || importeur.alphaIsTransparency != alpha
                || !importeur.mipmapEnabled
                || importeur.anisoLevel < 8
                || importeur.sRGBTexture == normale
                || (alpha && !importeur.mipMapsPreserveCoverage))
            {
                importeur.maxTextureSize = maxTaille;
                importeur.textureType = typeVoulu;
                importeur.alphaIsTransparency = alpha;
                importeur.mipmapEnabled = true;
                importeur.anisoLevel = 8;
                importeur.sRGBTexture = !normale;
                importeur.mipMapsPreserveCoverage = alpha;
                if (alpha) importeur.alphaTestReferenceValue = 0.22f;
                importeur.textureCompression =
                    TextureImporterCompression.CompressedHQ;
                importeur.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
        }

        static Material MateriauCC0(string nom, string cheminBase,
                                    string cheminNormale, Color teinte,
                                    bool alphaClip)
        {
            Material m;
            if (materiauxCC0.TryGetValue(nom, out m) && m != null)
                return m;
            var baseTex = ChargerTextureCC0(cheminBase, 1024, false,
                                            alphaClip);
            if (baseTex == null) return null;
            Texture2D normaleTex = null;
            if (!string.IsNullOrEmpty(cheminNormale))
            {
                normaleTex = ChargerTextureCC0(cheminNormale, 1024,
                                               true, false);
                if (normaleTex == null) return null;
            }
            Directory.CreateDirectory(Racine + "/Materiaux");
            string chemin = Racine + "/Materiaux/" + nom + ".mat";
            m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m == null)
            {
                m = new Material(Shader.Find(
                    "Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, chemin);
            }
            m.SetTexture("_BaseMap", baseTex);
            m.SetColor("_BaseColor", teinte);
            m.SetTexture("_BumpMap", normaleTex);
            m.SetFloat("_BumpScale", normaleTex != null ? 0.7f : 0f);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", alphaClip ? 0.04f : 0.06f);
            // Feuilles : alpha-cutout double face (alphaCutoff 0,2
            // du pack, 0,22 ici) ; ecorce : opaque, face avant.
            m.SetFloat("_AlphaClip", alphaClip ? 1f : 0f);
            m.SetFloat("_Cutoff", 0.22f);
            if (alphaClip) m.EnableKeyword("_ALPHATEST_ON");
            else m.DisableKeyword("_ALPHATEST_ON");
            if (normaleTex != null) m.EnableKeyword("_NORMALMAP");
            else m.DisableKeyword("_NORMALMAP");
            m.SetFloat("_Cull", alphaClip ? 0f : 2f);
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            materiauxCC0[nom] = m;
            return m;
        }

        static ModeleArbreCC0 ResoudreModeleCC0(EspeceNatureP1 espece,
                                                int variante,
                                                bool automne)
        {
            string mega = RacineCC0 + "/Quaternius-MegaKit";
            string texMega = mega + "/Textures";
            string texOlive = RacineCC0 + "/TexturesAubelia";
            var modele = new ModeleArbreCC0();
            Material feuillesAutomne = null;
            if (automne)
            {
                feuillesAutomne = MateriauCC0(
                    "NatureCC0_FeuillesAutomne",
                    texOlive + "/Leaves_AutomneAubelia.png", null,
                    new Color(0.92f, 0.90f, 0.88f), true);
                if (feuillesAutomne == null) return null;
            }
            switch (espece)
            {
                case EspeceNatureP1.Chene when variante == 2:
                    modele.Chemin = RacineCC0
                        + "/Quaternius-TexturedTrees/Birch_1.fbx";
                    modele.HauteurManifeste = 9.48f;
                    modele.MinYManifeste = 0f;
                    modele.Ecorce = MateriauCC0(
                        "NatureCC0_EcorceBouleau",
                        RacineCC0 + "/Quaternius-TexturedTrees"
                            + "/Textures/Birch_Bark.png", null,
                        new Color(0.88f, 0.88f, 0.85f), false);
                    modele.Feuilles = MateriauCC0(
                        "NatureCC0_FeuillesBouleau",
                        RacineCC0 + "/Quaternius-TexturedTrees"
                            + "/Textures/Birch_Leaves_Green.png", null,
                        new Color(0.76f, 0.84f, 0.70f), true);
                    break;
                case EspeceNatureP1.Chene:
                case EspeceNatureP1.Peuplier:
                    bool peuplier = espece == EspeceNatureP1.Peuplier;
                    modele.Chemin = mega + (peuplier
                        ? "/CommonTree_3.fbx" : "/CommonTree_1.fbx");
                    modele.HauteurManifeste = peuplier ? 9.43f : 7.26f;
                    modele.MinYManifeste = -0.24f;
                    modele.Ecorce = MateriauCC0(
                        "NatureCC0_EcorceNormale",
                        texMega + "/Bark_NormalTree.png",
                        texMega + "/Bark_NormalTree_Normal.png",
                        new Color(0.60f, 0.67f, 0.73f), false);
                    modele.Feuilles = MateriauCC0(
                        "NatureCC0_FeuillesOlive",
                        texOlive + "/Leaves_NormalTree_OliveAubelia.png",
                        null, new Color(0.86f, 0.90f, 0.80f), true);
                    break;
                case EspeceNatureP1.Parasol:
                    modele.Chemin = mega + "/TwistedTree_1.fbx";
                    modele.HauteurManifeste = 16.73f;
                    modele.MinYManifeste = -0.20f;
                    modele.Ecorce = MateriauCC0(
                        "NatureCC0_EcorceTorsadee",
                        texMega + "/Bark_TwistedTree.png",
                        texMega + "/Bark_TwistedTree_Normal.png",
                        new Color(0.82f, 0.82f, 0.82f), false);
                    modele.Feuilles = MateriauCC0(
                        "NatureCC0_FeuillesParasolOlive",
                        texOlive
                            + "/Leaves_TwistedTree_OliveAubelia.png",
                        null, new Color(0.86f, 0.90f, 0.80f), true);
                    break;
                case EspeceNatureP1.Conifere:
                    modele.Chemin = mega + "/Pine_1.fbx";
                    modele.HauteurManifeste = 7.32f;
                    modele.MinYManifeste = -0.24f;
                    modele.Ecorce = MateriauCC0(
                        "NatureCC0_EcorceNormale",
                        texMega + "/Bark_NormalTree.png",
                        texMega + "/Bark_NormalTree_Normal.png",
                        new Color(0.60f, 0.67f, 0.73f), false);
                    modele.Feuilles = MateriauCC0(
                        "NatureCC0_FeuillesPinOlive",
                        texOlive + "/Leaf_Pine_OliveAubelia.png",
                        null, new Color(0.86f, 0.90f, 0.80f), true);
                    break;
                default: // Buisson / Haie : Bush_Common, feuilles
                         // rebranchees olive (native rouge Twisted).
                         // Iteration 2 (tournee 21 h 51) : materiau
                         // propre, meme famille olive que les arbres
                         // mais un cran plus profond (les boules lime
                         // au soleil lisaient jouet) ; echelle non
                         // uniforme deterministe a la pose (Poser).
                    modele.Chemin = mega + "/Bush_Common.fbx";
                    modele.HauteurManifeste = 1.58f;
                    modele.MinYManifeste = -0.23f;
                    modele.Ecorce = null; // aucun sous-mesh ecorce
                    modele.Feuilles = MateriauCC0(
                        "NatureCC0_FeuillesBuissonOlive",
                        texOlive + "/Leaves_NormalTree_OliveAubelia.png",
                        null, new Color(0.74f, 0.82f, 0.68f), true);
                    break;
            }
            if (automne) modele.Feuilles = feuillesAutomne;
            if (modele.Feuilles == null
                || (espece != EspeceNatureP1.Buisson
                    && espece != EspeceNatureP1.Haie
                    && modele.Ecorce == null))
                return null;
            if (AssetDatabase.LoadAssetAtPath<GameObject>(
                    modele.Chemin) == null)
            {
                ErreurUnique("fbx:" + modele.Chemin,
                    "[NatureP1] Modele CC0 introuvable : "
                    + modele.Chemin + " (repli masse peinte).");
                return null;
            }
            return modele;
        }

        // Mesure reelle a l'import Unity (hauteur + minY monde d'une
        // instance a l'origine, transform du FBX respecte) : le
        // manifeste donne l'attendu, la mesure protege d'un facteur
        // d'echelle d'import different. Repli manifeste si bornes
        // illisibles.
        static Vector2 MesurerModeleCC0(ModeleArbreCC0 modele,
                                        GameObject prefab)
        {
            Vector2 mesure;
            if (mesuresCC0.TryGetValue(modele.Chemin, out mesure))
                return mesure;
            mesure = new Vector2(modele.HauteurManifeste,
                                 modele.MinYManifeste);
            var temoin = (GameObject)PrefabUtility.InstantiatePrefab(
                prefab);
            if (temoin != null)
            {
                temoin.transform.position = Vector3.zero;
                var bornes = new Bounds(Vector3.zero, Vector3.zero);
                bool premier = true;
                foreach (var r in temoin
                             .GetComponentsInChildren<Renderer>())
                {
                    if (premier) { bornes = r.bounds; premier = false; }
                    else bornes.Encapsulate(r.bounds);
                }
                if (!premier && bornes.size.y > 0.05f)
                    mesure = new Vector2(bornes.size.y, bornes.min.y);
                UnityEngine.Object.DestroyImmediate(temoin);
            }
            mesuresCC0[modele.Chemin] = mesure;
            return mesure;
        }

        /// <summary>
        /// Pose un arbre/buisson/haie, pied au sol, hauteur en metres
        /// (haie : longueur ~3,6 x hauteur). Modele 3D CC0 par
        /// defaut (voir mapping ci-dessus), repli masse peinte si le
        /// modele/texture manque, null si les deux manquent (jamais
        /// de collider invisible). Structure inchangee pour les
        /// builders appelants : racine (position/yaw/echelle =
        /// hauteur/collider) > pivot vent > LOD0 (ombres On) /
        /// LOD1 (meme modele, ombres Off) pilotes par LODGroup.
        /// Echelle enfant = 1/hauteur native mesuree, donc hauteur
        /// monde = parametre hauteur ; base compensee de
        /// -minY/hauteurNative (min_y -0,24 m x echelle, pivot base
        /// du tronc au sol, canopee decalee du parasol conservee).
        /// Seuils LOD = anciennes fractions (arbre : LOD1 vers 33 m
        /// a 9 m, cull vers 380 m ; buisson 1,1 m : LOD1 vers 17 m,
        /// cull ~115 m). Tris LOD0/LOD1 identiques (pas de mesh
        /// decime dans l'echantillon) : le gain LOD1 est la passe
        /// d'ombre coupee, pas les tris.
        /// </summary>
        public static GameObject Poser(Transform parent, string nom,
                                       Vector3 positionSol, float hauteur,
                                       EspeceNatureP1 espece, float yawDeg,
                                       float rayonCollider, int graine,
                                       bool automne = false)
        {
            AssurerRessources();
            int variante = Mathf.Abs(graine) % 3;
            var modele = ResoudreModeleCC0(espece, variante, automne);
            if (modele == null)
                return PoserMassePeinte(parent, nom, positionSol,
                                        hauteur, espece, yawDeg,
                                        rayonCollider, graine, automne);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                modele.Chemin);
            Vector2 mesure = MesurerModeleCC0(modele, prefab);
            float k = 1f / mesure.x;         // enfant, unites locales
            float compensationY = -mesure.y * k;

            var racine = new GameObject(nom);
            racine.transform.SetParent(parent, false);
            racine.transform.position = positionSol;
            racine.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            racine.transform.localScale = Vector3.one * hauteur;

            var pivot = new GameObject("Vent (pivot au sol)");
            pivot.transform.SetParent(racine.transform, false);
            bool arbre = espece != EspeceNatureP1.Buisson
                         && espece != EspeceNatureP1.Haie;
            var vent = pivot.AddComponent<VentNature>();
            vent.amplitude = arbre ? 0.35f : 0.2f;
            vent.vitesse = 0.7f + (Mathf.Abs(graine) % 5) * 0.08f;

            var rendus = new Renderer[2][];
            for (int niveau = 0; niveau < 2; niveau++)
            {
                var go = new GameObject("LOD" + niveau);
                go.transform.SetParent(pivot.transform, false);
                var liste = new List<Renderer>();
                // Haie : 3 buissons alignes (longueur 3,6 locale),
                // yaw deterministe par segment, aucun etirement.
                int segments = espece == EspeceNatureP1.Haie ? 3 : 1;
                for (int s = 0; s < segments; s++)
                {
                    var instance = (GameObject)PrefabUtility
                        .InstantiatePrefab(prefab);
                    instance.name = "Modele CC0 " + System.IO.Path
                        .GetFileNameWithoutExtension(modele.Chemin);
                    instance.transform.SetParent(go.transform, false);
                    float decalageX = segments == 1 ? 0f
                        : (s - 1) * 1.2f;
                    instance.transform.localPosition = new Vector3(
                        decalageX, compensationY, 0f);
                    if (segments > 1)
                    {
                        float yawSegment = ((graine + s * 47) % 360)
                                           * 1f;
                        instance.transform.localRotation =
                            Quaternion.Euler(0f, yawSegment, 0f)
                            * instance.transform.localRotation;
                    }
                    instance.transform.localScale =
                        instance.transform.localScale * k;
                    if (!arbre)
                    {
                        // Buisson/haie : echelle non uniforme
                        // deterministe (graine+segment) — masse
                        // aplatie/etiree differemment a chaque pose,
                        // plus de boule parfaite repetee. Pose
                        // seulement, modele intact ; base au sol
                        // conservee (echelle depuis le pivot base),
                        // collider racine inchange.
                        var rngB = new System.Random(
                            20261215 + graine * 31 + s * 101);
                        float sx = 0.94f + (float)rngB.NextDouble() * 0.30f;
                        float sy = 0.76f + (float)rngB.NextDouble() * 0.24f;
                        float sz = 0.94f + (float)rngB.NextDouble() * 0.30f;
                        instance.transform.localScale = Vector3.Scale(
                            instance.transform.localScale,
                            new Vector3(sx, sy, sz));
                        float inclinaison =
                            ((float)rngB.NextDouble() - 0.5f) * 7f;
                        instance.transform.localRotation =
                            Quaternion.Euler(0f, 0f, inclinaison)
                            * instance.transform.localRotation;
                    }
                    foreach (var r in instance
                                 .GetComponentsInChildren<Renderer>())
                    {
                        var mats = r.sharedMaterials;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            string nomMat = mats[i] != null
                                ? mats[i].name.ToLowerInvariant() : "";
                            bool ecorce = nomMat.Contains("bark")
                                          || nomMat.Contains("trunk");
                            mats[i] = ecorce && modele.Ecorce != null
                                ? modele.Ecorce : modele.Feuilles;
                        }
                        r.sharedMaterials = mats;
                        r.shadowCastingMode = niveau == 0
                            ? ShadowCastingMode.On
                            : ShadowCastingMode.Off;
                        r.receiveShadows = true;
                        liste.Add(r);
                    }
                }
                rendus[niveau] = liste.ToArray();
            }

            float[] seuils = arbre
                ? new[] { 0.35f, 0.02f }
                : espece == EspeceNatureP1.Haie
                    ? new[] { 0.10f, 0.015f }
                    : new[] { 0.08f, 0.012f };
            var lods = new LOD[2];
            for (int i = 0; i < 2; i++)
                lods[i] = new LOD(seuils[i], rendus[i]);
            var groupe = racine.AddComponent<LODGroup>();
            groupe.SetLODs(lods);
            groupe.fadeMode = LODFadeMode.None;
            groupe.animateCrossFading = false;
            groupe.localReferencePoint = new Vector3(0f, 0.5f, 0f);
            groupe.size = espece == EspeceNatureP1.Haie ? 3.6f : 1.0f;
            groupe.RecalculateBounds();

            if (rayonCollider > 0f)
            {
                // Capsule tronc seulement (rayon appelant, jamais la
                // canopee) ; buissons-barrieres des gates : meme
                // regle rayonCollider qu'avant, aucun changement de
                // gameplay pour les appelants.
                var col = racine.AddComponent<CapsuleCollider>();
                col.radius = rayonCollider / hauteur;
                col.height = 0.7f;
                col.center = Vector3.up * 0.35f;
            }
            return racine;
        }

        // Repli masse peinte P1 (ancien Poser, inchange sauf garde-
        // fou P0-4) : seulement si le modele CC0 ou une de ses
        // textures manque. Mesh/atlas absent -> null sans racine ni
        // collider.
        static GameObject PoserMassePeinte(Transform parent, string nom,
                                       Vector3 positionSol, float hauteur,
                                       EspeceNatureP1 espece, float yawDeg,
                                       float rayonCollider, int graine,
                                       bool automne)
        {
            AssurerRessources();
            int variante = Mathf.Abs(graine) % 3;
            if (atlasPeint == null
                || MeshVariante(espece, variante, 0) == null)
            {
                ErreurUnique("masse:" + NomEspece(espece),
                    "[NatureP1] Modele CC0 et masse peinte absents pour "
                    + NomEspece(espece)
                    + " : pose sautee, aucun collider invisible.");
                return null;
            }
            var racine = new GameObject(nom);
            racine.transform.SetParent(parent, false);
            racine.transform.position = positionSol;
            racine.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            racine.transform.localScale = Vector3.one * hauteur;

            var pivot = new GameObject("Vent (pivot au sol)");
            pivot.transform.SetParent(racine.transform, false);
            bool arbre = espece != EspeceNatureP1.Buisson
                         && espece != EspeceNatureP1.Haie;
            var vent = pivot.AddComponent<VentNature>();
            vent.amplitude = arbre ? 0.35f : 0.2f;
            vent.vitesse = 0.7f + (Mathf.Abs(graine) % 5) * 0.08f;

            int nbNiveaux = espece == EspeceNatureP1.Haie ? 2 : 3;
            var rendus = new Renderer[nbNiveaux][];
            for (int niveau = 0; niveau < nbNiveaux; niveau++)
            {
                var go = new GameObject("LOD" + niveau);
                go.transform.SetParent(pivot.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh =
                    MeshVariante(espece, variante, niveau);
                var rendu = go.AddComponent<MeshRenderer>();
                bool buisson = espece == EspeceNatureP1.Buisson
                               || espece == EspeceNatureP1.Haie;
                rendu.sharedMaterials = niveau >= 2
                    ? (automne ? materiauxAutomneLod2
                       : buisson ? materiauxBuissonLod2 : materiauxLod2)
                    : (automne ? materiauxAutomne
                       : buisson ? materiauxBuisson : materiaux);
                rendu.shadowCastingMode = niveau >= 2
                    ? ShadowCastingMode.Off : ShadowCastingMode.On;
                rendu.receiveShadows = true;
                rendus[niveau] = new Renderer[] { rendu };
            }

            float[] seuils = arbre
                ? new[] { 0.35f, 0.12f, 0.02f }
                : espece == EspeceNatureP1.Haie
                    ? new[] { 0.10f, 0.015f }
                    : new[] { 0.08f, 0.03f, 0.012f };
            var lods = new LOD[nbNiveaux];
            for (int i = 0; i < nbNiveaux; i++)
                lods[i] = new LOD(seuils[i], rendus[i]);
            var groupe = racine.AddComponent<LODGroup>();
            groupe.SetLODs(lods);
            groupe.fadeMode = LODFadeMode.None;
            groupe.animateCrossFading = false;
            groupe.localReferencePoint = new Vector3(0f, 0.5f, 0f);
            groupe.size = espece == EspeceNatureP1.Haie ? 3.6f : 1.0f;
            groupe.RecalculateBounds();

            if (rayonCollider > 0f)
            {
                var col = racine.AddComponent<CapsuleCollider>();
                col.radius = rayonCollider / hauteur;
                col.height = 0.7f;
                col.center = Vector3.up * 0.35f;
            }
            return racine;
        }

        /// <summary>Modele CC0 PolyHaven (fougere/arbuste) pose a taille cible.</summary>
        public static GameObject PoserModeleCC0(Transform parent, string nom,
                                                string asset, Vector3 positionSol,
                                                float tailleCible, float yawDeg,
                                                bool collider, bool ombre = true)
        {
            AssurerRessources();
            string dossier = Racine + "/PolyHavenCC0/" + asset + "/";
            var modele = AssetDatabase.LoadAssetAtPath<GameObject>(
                dossier + asset + "_2k.fbx");
            if (modele == null)
            {
                Debug.LogWarning("[NatureP1] FBX CC0 manquant : " + asset);
                return null;
            }
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(
                dossier + asset + "_diff_alpha_2k.png");
            var mat = Materiau(tex, "NatureP1_CC0_" + asset,
                               new Color(0.78f, 0.86f, 0.72f)); // olive doux desature

            var go = (GameObject)PrefabUtility.InstantiatePrefab(modele);
            go.name = nom;
            go.transform.SetParent(parent, false);
            Vector3 positionAvant = go.transform.position;
            var bornes = new Bounds(positionAvant, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                bornes.Encapsulate(r.bounds);
            float native = Mathf.Max(bornes.size.x, bornes.size.z);
            if (native < 0.01f) native = 1f;
            float echelle = tailleCible / native;
            go.transform.localScale = Vector3.one * echelle;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            // Pied au sol + centre sur le point demandé (audit T2
            // 2026-12-15) : fern_02/shrub_04 sont des nappes de 4
            // plantes dont le pivot est un coin, base à y=0 (mesuré
            // dans le FBX). L'ancien calcul (+ extents.y x échelle)
            // faisait flotter la nappe d'une demi-hauteur et la
            // décalait d'un demi-empattement vers le nord-est, donc
            // possiblement dans un chemin/clairière exclu. On compense
            // le décalage centre/pivot mesuré, tourné du yaw, et on
            // pose bornes.min.y exactement sur positionSol.y.
            Vector3 decalageCentre = bornes.center - positionAvant;
            Vector3 decalageTourne = Quaternion.Euler(0f, yawDeg, 0f)
                * new Vector3(decalageCentre.x, 0f, decalageCentre.z);
            go.transform.position = new Vector3(
                positionSol.x - decalageTourne.x * echelle,
                positionSol.y - (bornes.min.y - positionAvant.y) * echelle,
                positionSol.z - decalageTourne.z * echelle);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r is MeshRenderer mr) mr.sharedMaterial = mat;
                r.shadowCastingMode = ombre
                    ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = true;
            }
            if (collider)
            {
                // Centre local (bornes mesurées en monde avant pose) :
                // l'échelle du transform s'applique au collider.
                var col = go.AddComponent<BoxCollider>();
                col.center = bornes.center - positionAvant;
                col.size = bornes.size;
            }
            return go;
        }

        public static GameObject PoserFougereCC0(Transform parent, string nom,
                                                 Vector3 positionSol,
                                                 float taille, float yawDeg)
        {
            // Fougere sous-bois : ombre portee alpha-clip coupee (cout
            // shadow pass pour une ombre quasi invisible sous canopee),
            // ombres recues gardees.
            return PoserModeleCC0(parent, nom, "fern_02", positionSol,
                                  taille, yawDeg, false, ombre: false);
        }

        [MenuItem("Aubelia/Nature P1/Regenerer variantes (meshes + materiaux)")]
        public static void MenuRegenerer()
        {
            layouts = null;
            meshesVariantes.Clear();
            materiauxCC0.Clear();
            mesuresCC0.Clear();
            erreursSignalees.Clear();
            // Valide modeles/textures CC0 + plafonds d'import avant
            // tout rebuild (garde-fou P0-4, audit tournee nuit).
            foreach (EspeceNatureP1 e in System.Enum.GetValues(
                         typeof(EspeceNatureP1)))
                for (int v = 0; v < 3; v++)
                    ResoudreModeleCC0(e, v, false);
            ResoudreModeleCC0(EspeceNatureP1.Chene, 0, true);
            foreach (EspeceNatureP1 e in System.Enum.GetValues(
                         typeof(EspeceNatureP1)))
                for (int v = 0; v < 3; v++)
                    for (int n = 0; n < 3; n++) MeshVariante(e, v, n);
            AssetDatabase.SaveAssets();
            Debug.Log("[NatureP1] Modeles CC0 valides (CommonTree_1/3, "
                      + "TwistedTree_1, Pine_1, Bush_Common, Birch_1 ; "
                      + "feuilles olive, ecorce 1024) + 18 variantes "
                      + "masse peinte x 3 LOD regenerees (repli P0-4).");
        }
    }
}
