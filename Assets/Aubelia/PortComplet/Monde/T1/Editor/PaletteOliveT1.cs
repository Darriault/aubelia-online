// Aubelia Online — T1 Monde, correctif herbe/feuillage « lime » (2026-12-15).
//
// Constat mesuré (capture F9 de Dave + textures sources) : l'herbe est à
// saturation HSV ~0,79 (sol_herbe_peinte 0,780 ; herbe_prairie 0,794) contre
// la cible verrouillée 0,43-0,55. Une teinte de matériau (multiplication)
// ne peut pas désaturer : elle assombrit seulement. Le code a le droit de
// RECOLORER (règle Dave : découper/aligner/ancrer/recolorer/intégrer) :
// on produit donc une variante olive de l'image existante, même dessin,
// saturation des verts x0,52, teinte tirée vers l'olive (H 0,23), valeur
// contenue. Simulation hors moteur des mêmes paramètres : herbe_prairie
// S 0,794 -> 0,418, V 0,397 -> 0,365 ; sol_herbe_peinte S 0,780 -> 0,418.
// Maisons/fontaine ne sont pas touchées (aucune recoloration globale).
//
// Matériaux : PBR existants du projet (TexturesRealistes : base + normale +
// MetalSmooth + occlusion), posés tels quels. Aucun design par code.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Aubelia.PortComplet.Monde.T1.Editor
{
    public static class PaletteOliveT1
    {
        public const string DossierT1 = "Assets/Aubelia/PortComplet/Monde/T1";
        public const string TexturesRealistes = "Assets/Aubelia/TexturesRealistes/";
        public const string DossierSolReference = DossierT1 + "/TexturesSolReference/";

        // Verts olive terreux (teintes de matériau, produit avec la texture).
        // Tournée QA 2026-12-15 : herbe Abords lime saturée bruyante type
        // trèfle. La claire dépassait 1,0 (boost saturation/luminosité) :
        // ramenée sous 1, olive doux façon référence place de Dave (herbe
        // olive à terre visible, contraste doux, jamais lime).
        public static readonly Color TeinteHerbe = new Color(0.88f, 0.94f, 0.82f);
        public static readonly Color TeinteHerbeClaire = new Color(0.92f, 0.97f, 0.84f);
        // Abords seulement (itération 2, tournée 21 h 51 : herbe encore
        // bruyante) : teintes propres aux champs, plus douces et moins
        // jaunes, pour ne pas toucher l'herbe de bordure ville qui
        // partage TeinteHerbe (place intouchée).
        public static readonly Color TeinteHerbeAbords = new Color(0.84f, 0.90f, 0.80f);
        public static readonly Color TeinteHerbeClaireAbords = new Color(0.86f, 0.92f, 0.80f);
        public static readonly Color TeinteFeuillu = new Color(0.44f, 0.54f, 0.38f);
        public static readonly Color TeinteBuisson = new Color(0.40f, 0.50f, 0.36f);
        public static readonly Color TeinteConifere = new Color(0.30f, 0.42f, 0.34f);
        public static readonly Color TeinteHaie = new Color(0.36f, 0.48f, 0.36f);
        public static readonly Color TeinteFougere = new Color(0.44f, 0.55f, 0.42f);
        public static readonly Color TeinteHerbeVolume = new Color(0.50f, 0.60f, 0.44f);
        // Sols durs, look référence place fontaine (Dave 2026-12-15) : pavés
        // gris-beige chauds, chemins terre brune chaude (texture source
        // beige pâle V 0,75 -> teinte ramenée vers la terre 0,31-0,46 de
        // la référence), jamais de noir dur.
        public static readonly Color TeintePaves = new Color(0.90f, 0.92f, 0.90f);
        // Tournée QA 2026-12-15 : chemins bruns plats en amibe (texture
        // V~0,44 x teinte 0,58 = V~0,26, détail écrasé). Teinte relevée
        // chaude façon terre battue de la référence place (V~0,37 après
        // produit, grain de nouveau lisible, contraste doux). Vaut aussi
        // pour les chemins ville qui partagent la teinte (ombres ville
        // très sombres relevées à la même tournée).
        public static readonly Color TeinteChemin = new Color(0.86f, 0.79f, 0.69f);
        public static readonly Color TeinteCheminBord = new Color(0.78f, 0.76f, 0.66f);
        public static readonly Color TeinteTerreSombre = new Color(0.66f, 0.62f, 0.56f);
        // Correction ville minérale (tournée Play 2026-12-16 14 h 05 :
        // pavés partout, tuile répétée, coutures de plaques, vide entre
        // bâtiments). Zones tonales de cour-jardin entre les bâtiments,
        // référence place de Dave : herbe olive à terre visible en
        // bordures, terre battue chaude autour des cours, pierre
        // dominante sur place/rues/cours seulement. Recoloration
        // seulement, images existantes.
        // Lot 12 (Dave : « sol comme avant moins intense ») :
        // teintes jardin adoucies et rapprochées de la terre
        // battue, variantes pavés resserrées autour de la teinte
        // douce ville. Recoloration seulement, images existantes.
        public static readonly Color TeinteHerbeJardin = new Color(0.84f, 0.88f, 0.76f);
        public static readonly Color TeinteHerbeJardinClaire = new Color(0.88f, 0.92f, 0.80f);
        public static readonly Color TeinteMelangeJardin = new Color(0.90f, 0.90f, 0.82f);
        public static readonly Color TeinteTerreCour = new Color(0.88f, 0.81f, 0.72f);
        // Pavés ville seulement, gris-beige chaud moins dominant/
        // contrasté que TeintePaves (conservée pour la pierre des
        // Abords, non touchés au lot 12).
        public static readonly Color TeintePavesVille = new Color(0.87f, 0.86f, 0.81f);
        // Variantes tonales des pavés par quartier/cour : casser la
        // tuile unique alignée partout sans changer le dessin image.
        public static readonly Color TeintePavesChaude = new Color(0.90f, 0.86f, 0.80f);
        public static readonly Color TeintePavesFroide = new Color(0.85f, 0.87f, 0.85f);
        // Lot 13 (tournée Play lot 12 relue : rues/anneau/cours en
        // gros pavés très contrastés presque partout malgré la
        // teinte douce — le dessin image paves/melange porte le
        // contraste, mesuré écart-type luminance 0,17/0,14 contre
        // 0,03 pour la terre). Images dérivées par fondu/recoloration
        // des existantes : melange_paves_terre_doux (mélange 40 % +
        // terre 60 %, contraste compressé, écart-type 0,05),
        // terre_battue_douce (chemin beige Abords validé en Play),
        // paves_place_doux (contraste 0,58, seuils/porches seulement).
        // Pierre pleine : anneaux de place + seuils seulement.
        public static readonly Color TeinteMelangeDoux = new Color(0.94f, 0.93f, 0.88f);
        public static readonly Color TeinteTerreDouce = new Color(0.93f, 0.89f, 0.82f);
        public static readonly Color TeintePavesDouxSeuil = new Color(0.95f, 0.94f, 0.90f);

        // Paramètres de recoloration olive (validés par simulation, voir en-tête).
        const float FacteurSaturationVerts = 0.52f;
        const float TeinteOliveCible = 0.23f;      // H HSV, vert olive
        const float ForceTeinteOlive = 0.45f;
        const float FacteurValeurVerts = 0.94f;
        const float ValeurMaxVerts = 0.62f;

        /// <summary>
        /// Variante olive d'une image existante, écrite en PNG sous
        /// T1/TexturesOlive/ (régénérée à chaque construction, déterministe).
        /// Lit les octets du fichier source : aucun réglage d'importeur requis.
        /// </summary>
        public static Texture2D TextureOlive(string cheminSource, string nomSortie)
        {
            string dossier = DossierT1 + "/TexturesOlive";
            Directory.CreateDirectory(dossier);
            string cheminSortie = dossier + "/" + nomSortie + ".png";

            if (!File.Exists(cheminSource))
            {
                Debug.LogWarning("[T1] Texture source introuvable : " + cheminSource);
                return AssetDatabase.LoadAssetAtPath<Texture2D>(cheminSortie);
            }
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!source.LoadImage(File.ReadAllBytes(cheminSource)))
            {
                Debug.LogWarning("[T1] Image illisible : " + cheminSource);
                Object.DestroyImmediate(source);
                return null;
            }
            Color[] pixels = source.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color c = pixels[i];
                float h, s, v;
                Color.RGBToHSV(c, out h, out s, out v);
                if (h > 0.13f && h < 0.48f && s > 0.08f)
                {
                    float ecart = ((TeinteOliveCible - h + 0.5f) % 1f) - 0.5f;
                    h = (h + ecart * ForceTeinteOlive + 1f) % 1f;
                    s *= FacteurSaturationVerts;
                    v = Mathf.Min(v * FacteurValeurVerts, ValeurMaxVerts);
                }
                else
                {
                    s *= 0.85f; // fleurs/pierre : adoucis, pas dénaturés
                }
                Color recolore = Color.HSVToRGB(h, s, v);
                recolore.a = c.a;
                pixels[i] = recolore;
            }
            source.SetPixels(pixels);
            source.Apply();
            File.WriteAllBytes(cheminSortie, source.EncodeToPNG());
            Object.DestroyImmediate(source);
            AssetDatabase.ImportAsset(cheminSortie, ImportAssetOptions.ForceUpdate);
            var importeur = AssetImporter.GetAtPath(cheminSortie) as TextureImporter;
            if (importeur != null)
            {
                importeur.sRGBTexture = true;
                importeur.alphaIsTransparency = true;
                importeur.mipmapEnabled = true;
                importeur.anisoLevel = 8;
                importeur.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(cheminSortie);
        }

        /// <summary>
        /// Variante olive douce + tuile MIROIR 2x2 d'une image existante
        /// (tournée QA 2026-12-15, herbe Abords lime/bruyante) : même
        /// dessin recoloré (saturation des verts x facteur, teinte olive),
        /// quadrants miroitès donc raccords invisibles et répétition de
        /// tuile cassée. Recoloration/intégration seulement, aucun dessin
        /// par code. Écrite sous T1/TexturesOlive/, déterministe.
        /// </summary>
        public static Texture2D TextureMiroirOlive(string cheminSource,
            string nomSortie, float facteurSaturationVerts)
        {
            string dossier = DossierT1 + "/TexturesOlive";
            Directory.CreateDirectory(dossier);
            string cheminSortie = dossier + "/" + nomSortie + ".png";
            if (!File.Exists(cheminSource))
            {
                Debug.LogWarning("[T1] Texture source introuvable : " + cheminSource);
                return AssetDatabase.LoadAssetAtPath<Texture2D>(cheminSortie);
            }
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!source.LoadImage(File.ReadAllBytes(cheminSource)))
            {
                Debug.LogWarning("[T1] Image illisible : " + cheminSource);
                Object.DestroyImmediate(source);
                return null;
            }
            int w = source.width, h = source.height;
            Color[] pixels = source.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color c = pixels[i];
                float hh, ss, vv;
                Color.RGBToHSV(c, out hh, out ss, out vv);
                if (hh > 0.13f && hh < 0.48f && ss > 0.08f)
                {
                    float ecart = ((TeinteOliveCible - hh + 0.5f) % 1f) - 0.5f;
                    hh = (hh + ecart * ForceTeinteOlive + 1f) % 1f;
                    ss *= facteurSaturationVerts;
                    vv = Mathf.Min(vv * FacteurValeurVerts, ValeurMaxVerts);
                }
                else ss *= 0.85f;
                Color recolore = Color.HSVToRGB(hh, ss, vv);
                recolore.a = c.a;
                pixels[i] = recolore;
            }
            var miroir = new Texture2D(w * 2, h * 2, TextureFormat.RGBA32, false);
            var sortie = new Color[w * 2 * h * 2];
            for (int y = 0; y < h * 2; y++)
            {
                int sy = y < h ? y : h * 2 - 1 - y;
                for (int x = 0; x < w * 2; x++)
                {
                    int sx = x < w ? x : w * 2 - 1 - x;
                    sortie[y * w * 2 + x] = pixels[sy * w + sx];
                }
            }
            miroir.SetPixels(sortie);
            miroir.Apply();
            File.WriteAllBytes(cheminSortie, miroir.EncodeToPNG());
            Object.DestroyImmediate(source);
            Object.DestroyImmediate(miroir);
            AssetDatabase.ImportAsset(cheminSortie, ImportAssetOptions.ForceUpdate);
            var importeur = AssetImporter.GetAtPath(cheminSortie) as TextureImporter;
            if (importeur != null)
            {
                importeur.sRGBTexture = true;
                importeur.alphaIsTransparency = true;
                importeur.mipmapEnabled = true;
                importeur.anisoLevel = 8;
                importeur.wrapMode = TextureWrapMode.Repeat;
                importeur.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(cheminSortie);
        }

        /// <summary>
        /// Bord fondu de chemin (tournée QA 2026-12-15, amibe brune sans
        /// bord) : image existante terre/herbe dont l'alpha s'éteint vers
        /// les bords gauche/droit. Posée en ruban avec tuile = largeur du
        /// ruban, l'alpha suit donc la largeur et fond le chemin dans
        /// l'herbe. Intégration seulement.
        /// </summary>
        public static Texture2D TextureBordFondu(string cheminSource, string nomSortie)
        {
            string dossier = DossierT1 + "/TexturesOlive";
            Directory.CreateDirectory(dossier);
            string cheminSortie = dossier + "/" + nomSortie + ".png";
            if (!File.Exists(cheminSource))
            {
                Debug.LogWarning("[T1] Texture source introuvable : " + cheminSource);
                return AssetDatabase.LoadAssetAtPath<Texture2D>(cheminSortie);
            }
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!source.LoadImage(File.ReadAllBytes(cheminSource)))
            {
                Debug.LogWarning("[T1] Image illisible : " + cheminSource);
                Object.DestroyImmediate(source);
                return null;
            }
            int w = source.width, h = source.height;
            Color[] pixels = source.GetPixels();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)(w - 1);
                    float bord = Mathf.Min(u, 1f - u);
                    float t = Mathf.Clamp01(bord / 0.30f);
                    float alpha = t * t * (3f - 2f * t);
                    Color c = pixels[y * w + x];
                    c.a = alpha;
                    pixels[y * w + x] = c;
                }
            source.SetPixels(pixels);
            source.Apply();
            File.WriteAllBytes(cheminSortie, source.EncodeToPNG());
            Object.DestroyImmediate(source);
            AssetDatabase.ImportAsset(cheminSortie, ImportAssetOptions.ForceUpdate);
            var importeur = AssetImporter.GetAtPath(cheminSortie) as TextureImporter;
            if (importeur != null)
            {
                importeur.sRGBTexture = true;
                importeur.alphaIsTransparency = true;
                importeur.mipmapEnabled = true;
                importeur.anisoLevel = 8;
                importeur.wrapMode = TextureWrapMode.Repeat;
                importeur.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(cheminSortie);
        }

        /// <summary>
        /// Eau de ruisseau sous le pont des Abords (logique réelle : un
        /// pont enjambe de l'eau). Itération 2 (tournée 21 h 51 : ruban
        /// bleu droit plat, reflet soleil en tache blanche) : turquoise
        /// sombre translucide sur lit de terre foncé (profondeur par
        /// transparence), smoothness contenue pour un reflet doux
        /// étalé plutôt qu'un point blanc dur. Aucune texture dessinée.
        /// </summary>
        public static Material MateriauEauRuisseau(string nomMateriau)
        {
            var m = NouveauMateriau(nomMateriau);
            m.SetColor("_BaseColor", new Color(0.10f, 0.34f, 0.36f, 0.78f));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.65f);
            m.SetFloat("_Cull", 0f);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return SauverMateriau(m, nomMateriau);
        }

        public static Texture2D Charger(string chemin)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
            if (t == null) Debug.LogWarning("[T1] Texture manquante : " + chemin);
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


        public static Texture2D TextureSolReference(string nomTexture)
        {
            string chemin = DossierSolReference + nomTexture + ".png";
            var importeur = AssetImporter.GetAtPath(chemin) as TextureImporter;
            if (importeur != null && (!importeur.sRGBTexture
                || !importeur.alphaIsTransparency || !importeur.mipmapEnabled
                || importeur.anisoLevel < 8))
            {
                importeur.sRGBTexture = true;
                importeur.alphaIsTransparency = true;
                importeur.mipmapEnabled = true;
                importeur.anisoLevel = 8;
                importeur.SaveAndReimport();
            }
            return Charger(chemin);
        }

        /// <summary>
        /// Sol de référence Dave (2026-12-15, capture place refusée) :
        /// images générées/composées pavés irréguliers, terre battue
        /// brun-gris détaillée et herbe olive à terre visible, avec
        /// normales/occlusion assorties. Remplace les anciennes tuiles
        /// trop régulières/orange/lime dans toute la ville T1.
        /// </summary>
        public static Material MateriauSolReference(string nomMateriau,
            string nomTexture, Color teinte, bool transparent = false,
            float forceNormale = 0.65f, float forceOcclusion = 0.62f)
        {
            string base_ = DossierSolReference + nomTexture;
            foreach (string suffixe in new[] { "_Normal", "_MetalSmooth", "_Occlusion" })
                AssurerImportDonnees(base_ + suffixe + ".png");
            var m = NouveauMateriau(nomMateriau);
            m.SetTexture("_BaseMap", TextureSolReference(nomTexture));
            m.SetColor("_BaseColor", teinte);
            var normale = Charger(base_ + "_Normal.png");
            if (normale != null)
            {
                m.SetTexture("_BumpMap", normale);
                m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_BumpScale", forceNormale);
            }
            var metalSmooth = Charger(base_ + "_MetalSmooth.png");
            if (metalSmooth != null)
            {
                m.SetTexture("_MetallicGlossMap", metalSmooth);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            var occlusion = Charger(base_ + "_Occlusion.png");
            if (occlusion != null)
            {
                m.SetTexture("_OcclusionMap", occlusion);
                m.EnableKeyword("_OCCLUSIONMAP");
                m.SetFloat("_OcclusionStrength", forceOcclusion);
            }
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.08f);
            m.SetFloat("_Cull", 0f);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.SetFloat("_AlphaClip", 0f);
                m.DisableKeyword("_ALPHATEST_ON");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            return SauverMateriau(m, nomMateriau);
        }

        /// <summary>
        /// Variante fondue (alpha partiel) d'un sol image existant :
        /// anneaux/zones tonales qui s'éteignent dans le sol dessous
        /// au lieu des coutures de plaques opaques vues en Play
        /// 2026-12-16. Même image, même normales/occlusion, teinte et
        /// alpha seulement (intégration/recoloration, aucun dessin).
        /// Nom d'asset distinct par alpha : jamais réécrire le
        /// matériau opaque partagé du même sol.
        /// </summary>
        public static Material MateriauFonduSol(string nomBase,
            string nomTexture, Color teinte, float alpha,
            float forceNormale = 0.65f, float forceOcclusion = 0.62f)
        {
            Color teinteAlpha = teinte;
            teinteAlpha.a = Mathf.Clamp01(alpha);
            return MateriauSolReference(
                nomBase + "_fondu" + Mathf.RoundToInt(alpha * 100f),
                nomTexture, teinteAlpha, true,
                forceNormale, forceOcclusion);
        }

        public static Material MateriauPlaqueAlpha(string nomMateriau,
            string nomTexture, Color teinte)
        {
            var m = NouveauMateriau(nomMateriau);
            m.SetTexture("_BaseMap", TextureSolReference(nomTexture));
            m.SetColor("_BaseColor", teinte);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.04f);
            m.SetFloat("_Cull", 0f);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_AlphaClip", 0f);
            if (m.HasProperty("_ReceiveShadows"))
                m.SetFloat("_ReceiveShadows", 0f);
            m.DisableKeyword("_ALPHATEST_ON");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            return SauverMateriau(m, nomMateriau);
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

        /// <summary>Matériau image alpha-clip sur une texture (recolorée ou non).</summary>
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

        /// <summary>Teinte unie (bois sombre, métal, lanterne) — pas un dessin.</summary>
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

        static Material NouveauMateriau(string nom)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit")
                         ?? Shader.Find("Standard");
            // PERF/LOD : instancing sur materiaux partages (boites/
            // cylindres repetes ville/foret) ; la fusion statique
            // prend le relais sur le decor fixe, SRP Batcher URP
            // sinon. Aucun changement visuel.
            return new Material(shader) { name = nom,
                                          enableInstancing = true };
        }

        static Material SauverMateriau(Material m, string nom)
        {
            string dossier = DossierT1 + "/Materiaux";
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

        /// <summary>Couche de terrain sur texture existante/recolorée.</summary>
        public static TerrainLayer CoucheTerrain(string nom, Texture2D diffuse,
                                                 Texture2D normale, float tuile, Color teinte,
                                                 float echelleNormale = 0.55f)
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
                normalScale = echelleNormale,
            };
            string dossier = DossierT1 + "/Terrain";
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
