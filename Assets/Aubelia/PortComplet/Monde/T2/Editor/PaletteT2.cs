// Aubelia Online — T2 Monde : palette olive désaturée + matériaux sur
// images/modèles EXISTANTS (2026-12-15).
//
// Même correctif que T1 (capture F9 de Dave : herbe saturation ~0,79 contre
// cible verrouillée 0,43-0,55 ; une teinte de matériau ne désature pas) :
// recoloration olive de l'image existante, dessin inchangé — le code a le
// droit de découper/aligner/ancrer/recolorer/intégrer, jamais de dessiner.
// Copie adaptée de PaletteOliveT1 pour écrire UNIQUEMENT sous le lot
// exclusif T2 (TexturesOlive/, Materiaux/, Terrain/) sans toucher aux
// assets générés par T1. Matériaux : jeux PBR existants TexturesRealistes
// (base + normale + MetalSmooth + occlusion) posés tels quels.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Aubelia.PortComplet.Monde.T2.Editor
{
    public static class PaletteT2
    {
        public const string DossierT2 = "Assets/Aubelia/PortComplet/Monde/T2";
        public const string TexturesRealistes = "Assets/Aubelia/TexturesRealistes/";
        // Textures sol nuit2 (2026-12-15, tournée T2) : images générées
        // puis traitées en image seulement (tuilage par fondu de bords,
        // étalonnage olive/gris-brun, alpha cascade depuis la luminance).
        // Remplacent herbe_prairie (trèfle à grosses feuilles, saturation
        // mesurée 0,81), sol_herbe_peinte (lime) et chemin_terre (sable
        // pâle) pour les SOLS T2 ; les autres lots gardent leurs textures.
        public const string TexturesSol = DossierT2 + "/TexturesSolNuit2/";

        // Verts olive terreux. Nuit2 : la texture herbe_olive_fine est déjà
        // étalonnée olive désaturée (saturation mesurée 0,34), les teintes
        // de couche ne font plus que moduler clair/sous-bois.
        // Iter5 : assombrie (herbe claire/plate en Play iter4, foret 02/05).
        // Iter6 : image desaturee/rechauffee (trop saturee verte en Play
        // iter5, sat 0,48 mesuree) + teinte moins verte (G ne domine plus).
        public static readonly Color TeinteHerbe = new Color(0.94f, 0.95f, 0.90f); // iter7 quasi neutre, desaturation dans image
        public static readonly Color TeinteHerbeClaire = new Color(1.00f, 1.00f, 0.92f);
        // Relevee nuit2 iter4 : le poids sous-bois du splat est devenu
        // continu (plaques tonales partout, clairieres comprises) au lieu
        // de seuils rares ; teinte moins sombre pour rester calme.
        public static readonly Color TeinteSousBois = new Color(0.84f, 0.86f, 0.80f); // iter7 image sous-bois dediee
        public static readonly Color TeinteFeuillu = new Color(0.52f, 0.60f, 0.44f);
        public static readonly Color TeinteBuisson = new Color(0.46f, 0.56f, 0.42f);
        // Sols durs / pierre : chauds en forêt, froids doux en crypte/falaises,
        // jamais noir dur (contraste doux Dave).
        public static readonly Color TeintePaves = new Color(1.02f, 0.99f, 0.93f);
        // Terre battue gris-brun (texture déjà étalonnée, pas de sable pâle).
        public static readonly Color TeinteChemin = new Color(1.04f, 0.99f, 0.90f);
        // Nuit2 iter4 : ne sert plus qu'au halo splat sous le ruban
        // (le ruban de bord opaque a disparu, voir MateriauCheminFondu).
        // Tres proche du chemin : transition terre -> herbe sans contour.
        public static readonly Color TeinteCheminBord = new Color(0.78f, 0.76f, 0.72f); // iter10 halo aligne chemin gris-brun B-cible
        public static readonly Color TeinteTerreSombre = new Color(0.64f, 0.60f, 0.54f);
        // Berge mouillée : terre battue assombrie, jamais sable clair.
        // Assombrie iter4 (0,52/0,50/0,45 avant) : la berge ne se
        // lisait pas, l'eau semblait posée directement sur l'herbe
        // (foret 05/06/07 iter3).
        public static readonly Color TeinteBerge = new Color(0.44f, 0.42f, 0.37f);
        public static readonly Color TeinteRocheBrume = new Color(0.72f, 0.78f, 0.78f);
        public static readonly Color TeintePierreCrypte = new Color(0.62f, 0.62f, 0.72f);
        public static readonly Color TeinteArdoise = new Color(0.70f, 0.74f, 0.86f);
        public static readonly Color TeinteBoisPont = new Color(0.92f, 0.86f, 0.78f);
        public static readonly Color TeinteCristal = new Color(0.72f, 0.62f, 0.95f);

        // Paramètres de recoloration olive (identiques T1, validés par
        // simulation : herbe_prairie S 0,794 -> 0,418).
        const float FacteurSaturationVerts = 0.52f;
        const float TeinteOliveCible = 0.23f;
        const float ForceTeinteOlive = 0.45f;
        const float FacteurValeurVerts = 0.94f;
        const float ValeurMaxVerts = 0.62f;

        /// <summary>Variante olive d'une image existante, écrite en PNG sous
        /// T2/TexturesOlive/ (déterministe, régénérée à chaque construction).</summary>
        public static Texture2D TextureOlive(string cheminSource, string nomSortie)
        {
            string dossier = DossierT2 + "/TexturesOlive";
            Directory.CreateDirectory(dossier);
            string cheminSortie = dossier + "/" + nomSortie + ".png";

            if (!File.Exists(cheminSource))
            {
                Debug.LogWarning("[T2] Texture source introuvable : " + cheminSource);
                return AssetDatabase.LoadAssetAtPath<Texture2D>(cheminSortie);
            }
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!source.LoadImage(File.ReadAllBytes(cheminSource)))
            {
                Debug.LogWarning("[T2] Image illisible : " + cheminSource);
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

        public static Texture2D Charger(string chemin)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
            if (t == null) Debug.LogWarning("[T2] Texture manquante : " + chemin);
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

        /// <summary>Texture sol nuit2 avec import propre (répétition,
        /// mipmaps, aniso) : sans ça Unity peut importer en clamp et les
        /// chemins/terrain montreraient des bords étirés.</summary>
        public static Texture2D ChargerSol(string nom)
        {
            string chemin = TexturesSol + nom;
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(chemin) == null)
                AssetDatabase.ImportAsset(chemin,
                    ImportAssetOptions.ForceUpdate);
            var importeur = AssetImporter.GetAtPath(chemin) as TextureImporter;
            if (importeur != null
                && (importeur.wrapMode != TextureWrapMode.Repeat
                    || !importeur.mipmapEnabled || importeur.anisoLevel < 8
                    || !importeur.sRGBTexture))
            {
                importeur.wrapMode = TextureWrapMode.Repeat;
                importeur.mipmapEnabled = true;
                importeur.anisoLevel = 8;
                importeur.sRGBTexture = true;
                importeur.alphaIsTransparency = true;
                importeur.SaveAndReimport();
            }
            return Charger(chemin);
        }

        /// <summary>Matériau sol opaque sur texture nuit2 (+ normale
        /// existante chemin_terre en relief doux pour la terre battue).</summary>
        public static Material MateriauSol(string nomMateriau, string nomTexture,
                                           Color teinte, Vector2 tuilage,
                                           bool normaleTerre)
        {
            var m = NouveauMateriau(nomMateriau);
            m.SetTexture("_BaseMap", ChargerSol(nomTexture));
            m.SetColor("_BaseColor", teinte);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.06f);
            if (normaleTerre)
            {
                string cheminNormale =
                    TexturesRealistes + "Materiaux/chemin_terre_Normal.png";
                AssurerImportDonnees(cheminNormale);
                var normale = Charger(cheminNormale);
                if (normale != null)
                {
                    m.SetTexture("_BumpMap", normale);
                    m.EnableKeyword("_NORMALMAP");
                    m.SetFloat("_BumpScale", 0.45f);
                    m.SetTextureScale("_BumpMap", tuilage);
                }
            }
            m.SetTextureScale("_BaseMap", tuilage);
            return SauverMateriau(m, nomMateriau);
        }

        /// <summary>Chemin a bord fondu nuit2 iter4 : texture image
        /// terre_battue_fondu (terre battue, bords melanges a l'image
        /// melange terre/herbe de reference, alpha qui ondule selon cette
        /// image). Remplace le double ruban opaque T1 dont le jitter
        /// haute frequence dessinait le zigzag graphique (tournee iter3,
        /// foret 01/02/07/08/12) : plus aucun bord dur, le fondu fait
        /// ~1 m de chaque cote et le halo splat prend le relais dessous.
        /// UV du ruban T2 : u = travers du chemin, v = longueur / 7 m.</summary>
        public static Material MateriauCheminFondu(string nomMateriau)
        {
            var m = NouveauMateriau(nomMateriau);
            m.SetTexture("_BaseMap", ChargerSol("terre_battue_fondu.png"));
            m.SetColor("_BaseColor", TeinteChemin);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.06f);
            string cheminNormale =
                TexturesRealistes + "Materiaux/chemin_terre_Normal.png";
            AssurerImportDonnees(cheminNormale);
            var normale = Charger(cheminNormale);
            if (normale != null)
            {
                m.SetTexture("_BumpMap", normale);
                m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_BumpScale", 0.35f);
                // Normale tuilee en longueur comme la diffuse (v / 7 m).
                m.SetTextureScale("_BumpMap", new Vector2(1f, 1f));
            }
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            return SauverMateriau(m, nomMateriau);
        }

        /// <summary>Chute de cascade : image générée à bords alpha
        /// organiques (rivulets qui se séparent, écume au pied), jamais le
        /// rectangle translucide de mousse_eau de la tournée T2 point 09.</summary>
        // decalageU/echelleU : bandes latérales de la chute (même image,
        // rivulets recadrés en UV, pose seulement).
        public static Material MateriauCascade(string nomMateriau, float alpha,
                                               float decalageU = 0f,
                                               float echelleU = 1f,
                                               string nomTexture = "cascade_chute.png",
                                               Color? teinte = null,
                                               float cutoffExplicite = -1f,
                                               float decalageV = 0f)
        {
            var m = NouveauMateriau(nomMateriau);
            m.SetTexture("_BaseMap", ChargerSol(nomTexture));
            m.SetTextureScale("_BaseMap", new Vector2(echelleU, 1f));
            // Iter12 : decalageV desynchronise les cretes des rubans
            // (hauts de filets alignes/coupes en Play iter11).
            m.SetTextureOffset("_BaseMap", new Vector2(decalageU, decalageV));
            // Iter6 : teinte bleu-gris sombre (feuille bleue pleine en
            // Play iter5 : image elargie + teinte claire cyan).
            m.SetColor("_BaseColor", teinte ?? new Color(0.70f, 0.79f, 0.83f, 1f));
            m.SetFloat("_Metallic", 0f);
            // Iter5 (foret 09) : CUTOUT, plus transparent. En blend, le
            // specular/reflet URP Lit n'est pas multiplie par l'alpha :
            // les pixels alpha 0 de la feuille dessinaient un grand
            // rectangle pale autour de la chute. En alpha-test ils sont
            // rejetes, il ne reste que les rivulets de l'image (elargie
            // iter5). `alpha` devient la severite du seuil : feuille
            // principale 0,92 -> seuil bas, bandes 0,42 -> seuil haut.
            m.SetFloat("_Smoothness", 0.05f);
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_AlphaClip", 1f);
            // Iter10 : cutoff explicite (le parametre alpha inverse
            // masquait la couverture reelle iter8/9).
            m.SetFloat("_Cutoff", cutoffExplicite >= 0f
                ? cutoffExplicite : Mathf.Lerp(0.55f, 0.10f, alpha));
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_ZWrite", 1f);
            m.SetFloat("_Cull", 0f);
            m.renderQueue = 2450;
            return SauverMateriau(m, nomMateriau);
        }

        /// <summary>Écume de bassin : motif mousse existant découpé en
        /// fondu radial (bord doux, plus de disque dur sur l'eau).</summary>
        public static Material MateriauEcume(string nomMateriau,
            string nomTexture = "ecume_bassin.png", float cutoff = 0.16f,
            Color? teinte = null)
        {
            var m = NouveauMateriau(nomMateriau);
            m.SetTexture("_BaseMap", ChargerSol(nomTexture));
            // Iter5 (foret 09) : cutout comme la cascade. En blend le
            // quad d'ecume se lisait en trapeze pale (specular sur les
            // pixels alpha faible + RGB pale). Image resserree iter5
            // (motif mousse, bords vers eau profonde) + seuil : il ne
            // reste que la dentelle d'ecume, aucun bord de quad.
            m.SetColor("_BaseColor", teinte ?? new Color(0.90f, 0.96f, 0.94f, 1f));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.05f);
            m.SetFloat("_Surface", 0f);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", cutoff);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_ZWrite", 1f);
            m.SetFloat("_Cull", 0f);
            m.renderQueue = 2450;
            return SauverMateriau(m, nomMateriau);
        }

        /// <summary>Ombres blob noires (tournée T2) : force d'ombre du
        /// soleil adoucie, le sol reste lisible sous les canopées.
        /// AmbianceZoneT2 ne touche pas shadowStrength au runtime, le
        /// réglage posé à la construction survit au cycle jour/nuit.</summary>
        public static void AdoucirOmbres(Transform parent)
        {
            foreach (var lumiere in parent.GetComponentsInChildren<Light>())
                if (lumiere.type == LightType.Directional)
                    lumiere.shadowStrength = 0.62f;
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

        /// <summary>Teinte unie (métal vanne, braises, ouverture grotte) — pas un dessin.</summary>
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

        /// <summary>Matériau transparent (eau de rivière sur normale existante
        /// eau_normal de la fontaine, anneau de brume au sol) : support de
        /// pose, le visuel vient de la texture existante + teinte douce.
        /// Bottes visibles sous l'eau peu profonde (jamais coupées net).</summary>
        public static Material MateriauTransparent(string nomMateriau, Texture2D texture,
                                                   Color teinte, float douceur,
                                                   Vector2 tuilage)
        {
            var m = NouveauMateriau(nomMateriau);
            if (texture != null) m.SetTexture("_BaseMap", texture);
            m.SetColor("_BaseColor", teinte);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", douceur);
            m.SetFloat("_Surface", 1f); // URP transparent
            m.SetFloat("_Blend", 0f);   // alpha blend
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            m.SetTextureScale("_BaseMap", tuilage);
            return SauverMateriau(m, nomMateriau);
        }


        /// <summary>Eau de rivière iter4 : eau_riviere_fondu (même image
        /// eau_riviere traitée en image : centre profond assombri,
        /// écume mousse_eau sur les rives, alpha fondu aux bords U) +
        /// eau_normal_ripples en normale douce. Avant iter3 : texture
        /// opaque + smoothness 0,95 = reflet ciel qui lavait tout le
        /// détail, ruban turquoise plat à bord dur sur l'herbe
        /// (foret 05/06/07). UV du mesh : U = travers (0..1 une fois),
        /// V = distance/6 m, donc échelle texture (1,1).</summary>
        public static Material MateriauEauRiviere(string nomMateriau)
        {
            var m = NouveauMateriau(nomMateriau);
            m.SetTexture("_BaseMap", ChargerSol("eau_riviere_iter7.png"));
            var normale = Charger(
                "Assets/Aubelia/Fontaine/Textures/eau_normal_ripples.png");
            if (normale != null)
            {
                m.SetTexture("_BumpMap", normale);
                m.EnableKeyword("_NORMALMAP");
                m.SetFloat("_BumpScale", 0.25f);
            }
            // Iter5 : teinte vert profond + reflet casse (ruban turquoise
            // droit en Play iter4 : le reflet ciel lavait le motif).
            // Iter6 : trop sombre en Play iter5 (bande quasi noire) :
            // image re-eclaircie + teinte quasi neutre, reflet doux
            // releve pour casser la bande sans la laver en cyan.
            m.SetColor("_BaseColor", new Color(0.88f, 0.95f, 0.91f, 1f));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.42f);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            m.SetTextureScale("_BaseMap", Vector2.one);
            m.SetTextureScale("_BumpMap", new Vector2(2f, 2f));
            return SauverMateriau(m, nomMateriau);
        }


        // Iter7 jupe de berge : blend MAT (smoothness quasi nulle, lecon
        // iter5 specular alpha0), image berge mouillee alpha fondu haut.
        public static Material MateriauBergeJupe(string nomMateriau)
        {
            var m = NouveauMateriau(nomMateriau);
            m.SetTexture("_BaseMap", ChargerSol("berge_mouillee_iter7.png"));
            m.SetColor("_BaseColor", new Color(0.96f, 0.95f, 0.90f, 1f));
            m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", 0.05f);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 2990;
            return SauverMateriau(m, nomMateriau);
        }
        // Iter7 ecume de rive : dentelle douce blend, pas de cutout.
        public static Material MateriauEcumeRive(string nomMateriau)
        {
            var m = NouveauMateriau(nomMateriau);
            m.SetTexture("_BaseMap", ChargerSol("ecume_rive_iter7.png"));
            m.SetColor("_BaseColor", new Color(0.94f, 0.98f, 0.96f, 1f));
            m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", 0.05f);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3010;
            return SauverMateriau(m, nomMateriau);
        }
        // Iter7 brume bassin cascade : blend, alpha capte dans image.
        public static Material MateriauBrumeBassin(string nomMateriau)
        {
            var m = NouveauMateriau(nomMateriau);
            m.SetTexture("_BaseMap", ChargerSol("brume_bassin.png"));
            m.SetColor("_BaseColor", new Color(0.95f, 0.98f, 0.99f, 1f));
            m.SetFloat("_Metallic", 0f); m.SetFloat("_Smoothness", 0f);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.renderQueue = 3020;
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
            string dossier = DossierT2 + "/Materiaux";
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
            string dossier = DossierT2 + "/Terrain";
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
