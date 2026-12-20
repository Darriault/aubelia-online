// Aubelia Online — T3 Monde : palette des Mines sur images EXISTANTES
// (2026-12-15, local seulement ; itération 2 sols 2026-12-16 après Play réel
// (planches t3-nuit2) : la terre/roche souterraine domine, les dalles
// ne sont plus que chemins étroits, anneau d'arène et zone réduite du
// palier ; pavés agrandis (paves_place ~16 pavés/tuile : tuile 6 m =
// pavé 0,37 m en tapis répété, tuile 13,5-15 m = dalle ~0,9 m).
//
// Aucun design par code : jeux PBR existants de TexturesRealistes
// (mur_pierre, paves_place, ardoise_bleue, roche_mousse, planches_chene,
// chemin_terre) posés tels quels, teintés par tranche pour l'identité de
// profondeur — galeries chaudes -> adamantite gris-bleu -> coeur de
// montagne braise douce -> obsidienne violet sombre mais lisible ->
// profondeurs royales sarcelle et or doux. Contraste doux partout : aucune
// teinte proche du noir dur, même dans l'obsidienne (règle Dave).
// Filons et cristaux : rocher PolyHaven existant teinté + émission douce
// par palier (fer chaud, acier noir, argent lunaire pâle, orichalque doré,
// adamantite bleu acier, coeur de montagne orange ; cristaux éclat/brume/
// azur/royal/astral/coeur d'étoile). Écrit uniquement sous le lot T3.
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Aubelia.PortComplet.Monde.T3.Editor
{
    public static class PaletteMinesT3
    {
        public const string DossierT3 = "Assets/Aubelia/PortComplet/Monde/T3";
        public const string TexturesRealistes = "Assets/Aubelia/TexturesRealistes/";

        // Teintes par tranche (index 0..4) : pierre des murs, dalles du sol.
        public static readonly Color[] TeintesPierre =
        {
            new Color(0.78f, 0.70f, 0.60f), // entrée chaude
            new Color(0.66f, 0.70f, 0.78f), // adamantite gris-bleu
            new Color(0.80f, 0.64f, 0.52f), // coeur de montagne braise
            new Color(0.52f, 0.48f, 0.62f), // obsidienne violet lisible
            new Color(0.50f, 0.64f, 0.62f), // profondeurs sarcelle
        };
        // Dalles paves_place (pavés clairs + mousse) désaturées : gris
        // chaud en haut, bleu-gris adamantite, brun braise, violet-gris
        // obsidienne, sarcelle-gris au fond. Jamais de bleu franc.
        public static readonly Color[] TeintesDalles =
        {
            new Color(0.74f, 0.69f, 0.62f),
            new Color(0.65f, 0.69f, 0.75f),
            new Color(0.76f, 0.65f, 0.56f),
            new Color(0.58f, 0.56f, 0.66f),
            new Color(0.60f, 0.69f, 0.66f),
        };
        // Terre battue des couloirs/transitions (chemin_terre sableux
        // teinté vers le gris de la tranche) : le fondu dalles -> terre
        // se fait par cette couche organique débordante, plus par une
        // plaque d'ardoise bleue aux bords nets.
        // Terre dominante des salles (itération 2) : brun-gris franc,
        // la sarcelle/obsidienne reste une nuance, jamais un voile vert
        // ou violet sur tout le sol (planche 41-50).
        public static readonly Color[] TeintesTerreSol =
        {
            new Color(0.60f, 0.52f, 0.43f),
            new Color(0.52f, 0.54f, 0.60f),
            new Color(0.64f, 0.50f, 0.40f),
            new Color(0.47f, 0.44f, 0.53f),
            new Color(0.47f, 0.55f, 0.52f),
        };
        // Roche des parois hautes/voûte/rochers (roche_mousse) : teinte
        // brun-gris qui éteint la mousse verte, identité par tranche.
        public static readonly Color[] TeintesRoche =
        {
            new Color(0.74f, 0.65f, 0.54f),
            new Color(0.62f, 0.66f, 0.74f),
            new Color(0.78f, 0.62f, 0.50f),
            new Color(0.56f, 0.53f, 0.66f),
            new Color(0.55f, 0.68f, 0.64f),
        };
        // Ardoise (texture déjà gris sombre) : gris chaud neutre, le
        // bleu saturé des captures venait de l'ancienne teinte.
        public static readonly Color TeinteArdoise = new Color(0.72f, 0.70f, 0.68f);
        public static readonly Color TeinteBois = new Color(0.90f, 0.82f, 0.70f);
        public static readonly Color TeinteBoisSombre = new Color(0.52f, 0.44f, 0.36f);
        // Fond d'étage plus sombre doux : salles/couloirs se lisent
        // dessus sans bord dur ni noir.
        public static readonly Color TeinteTerre = new Color(0.48f, 0.42f, 0.35f);

        // Émission douce des filons par palier 1..6 (fer -> coeur montagne).
        public static readonly Color[] EmissionsMinerai =
        {
            new Color(0.55f, 0.42f, 0.30f), new Color(0.30f, 0.32f, 0.40f),
            new Color(0.75f, 0.80f, 0.95f), new Color(1.15f, 0.80f, 0.35f),
            new Color(0.45f, 0.65f, 1.05f), new Color(1.45f, 0.62f, 0.25f),
        };
        // Émission douce des cristaux par palier 1..6.
        public static readonly Color[] EmissionsCristal =
        {
            new Color(0.70f, 0.75f, 0.85f), new Color(0.62f, 0.55f, 0.95f),
            new Color(0.35f, 0.65f, 1.15f), new Color(0.85f, 0.55f, 1.25f),
            new Color(0.95f, 0.85f, 1.30f), new Color(1.35f, 1.10f, 0.70f),
        };

        public static Texture2D Charger(string chemin)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
            if (t == null) Debug.LogWarning("[T3] Texture manquante : " + chemin);
            return t;
        }

        static void AssurerImportDonnees(string chemin)
        {
            var importeur = AssetImporter.GetAtPath(chemin) as TextureImporter;
            if (importeur == null) return;
            bool normale = chemin.Contains("_Normal");
            bool donnees = normale || chemin.Contains("_Roughness")
                        || chemin.Contains("_Occlusion")
                        || chemin.Contains("_MetalSmooth");
            var type = normale ? TextureImporterType.NormalMap
                               : TextureImporterType.Default;
            if (importeur.textureType != type || importeur.sRGBTexture == donnees)
            {
                importeur.textureType = type;
                importeur.sRGBTexture = !donnees;
                importeur.mipmapEnabled = true;
                importeur.anisoLevel = 8;
                importeur.SaveAndReimport();
            }
        }

        /// <summary>Matériau URP Lit sur un jeu PBR existant de
        /// TexturesRealistes (même méthode que PaletteT2, dossier T3).</summary>
        public static Material MateriauPbr(string nomMateriau, string nomTexture,
                                           Color teinte, Vector2 tuilage,
                                           Color emission = default(Color))
        {
            string base_ = TexturesRealistes + "Materiaux/" + nomTexture;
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
            foreach (string prop in new[]
                     { "_BaseMap", "_BumpMap", "_MetallicGlossMap", "_OcclusionMap" })
                m.SetTextureScale(prop, tuilage);
            if (emission.maxColorComponent > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
            }
            m.SetFloat("_Cull", 0f);
            return SauverMateriau(m, nomMateriau);
        }

        /// <summary>Teinte unie (braises, métal des rails/leviers) — pas un dessin.</summary>
        public static Material MateriauTeinte(string nomMateriau, Color couleur,
                                              float douceur,
                                              Color emission = default(Color))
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

        /// <summary>Matériau image alpha-clip (champignons des galeries).</summary>
        public static Material MateriauImage(string nomMateriau, Texture2D texture,
                                             Color teinte)
        {
            var m = NouveauMateriau(nomMateriau);
            m.SetTexture("_BaseMap", texture);
            m.SetColor("_BaseColor", teinte);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.12f);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.42f);
            m.EnableKeyword("_ALPHATEST_ON");
            m.SetFloat("_Cull", 0f);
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
            string dossier = DossierT3 + "/Materiaux";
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

        /// <summary>Jeu de matériaux d'une tranche, créé une fois par builder.</summary>
        public sealed class MateriauxTranche
        {
            public Material Pierre, PierreMur, ParoiRoche, VouteRoche,
                            Dalles, Ardoise, TerreSol, RocheSol, RocheMousse, Bois,
                            BoisSombre, Terre, Braises, Metal, Champignons;
            public Material[] Filons;   // par palier 1..6
            public Material[] Cristaux; // par palier 1..6
        }

        public static MateriauxTranche CreerMateriaux(int trancheIndex)
        {
            string p = "T3_" + (trancheIndex + 1) + "_";
            var m = new MateriauxTranche
            {
                Pierre = MateriauPbr(p + "Pierre", "mur_pierre",
                    TeintesPierre[trancheIndex], Vector2.one),
                // Paroi basse de bordure (boîte longue, UV 0..1 par
                // face) : tuilage adapté à la longueur, sinon un seul
                // motif étiré sur ~70 m de mur.
                // mur_pierre ~6 blocs/tuile : 7x1,5 sur ~84x4,6 m =
                // blocs ~2,0x0,45 m, plus le petit appareil répété.
                PierreMur = MateriauPbr(p + "PierreMur", "mur_pierre",
                    TeintesPierre[trancheIndex], new Vector2(7f, 1.5f)),
                // Paroi haute + voûte de bordure en roche : la lecture
                // souterraine vient des bordures hautes, jamais d'un
                // plafond plein (caméra basse/zoom, étages à -14 m).
                // roche_mousse = une masse unique : tuilage bas (6x)
                // pour de grandes masses, pas un motif répété 14x.
                ParoiRoche = MateriauPbr(p + "ParoiRoche", "roche_mousse",
                    TeintesRoche[trancheIndex], new Vector2(6f, 1.1f)),
                // Voûte plus sombre que la paroi : silhouette lisible
                // en arrière-plan, sans noir dur.
                VouteRoche = MateriauPbr(p + "VouteRoche", "roche_mousse",
                    new Color(TeintesRoche[trancheIndex].r * 0.70f,
                              TeintesRoche[trancheIndex].g * 0.70f,
                              TeintesRoche[trancheIndex].b * 0.72f),
                    new Vector2(6f, 0.9f)),
                // Sols en UV monde (x/tuileMetres côté pose) : tuilage
                // matériel à 1, la taille du motif se règle à la pose
                // (dalles 13,5-15 m, terre 9,5-11 m, roche 9 m).
                Dalles = MateriauPbr(p + "Dalles", "paves_place",
                    TeintesDalles[trancheIndex], Vector2.one),
                Ardoise = MateriauPbr(p + "Ardoise", "ardoise_bleue",
                    TeinteArdoise, new Vector2(2f, 2f)),
                TerreSol = MateriauPbr(p + "TerreSol", "chemin_terre",
                    TeintesTerreSol[trancheIndex], Vector2.one),
                // Roche affleurante au sol (plaques plates en bordure
                // de salle) : roche_mousse assombrie, mousse éteinte.
                RocheSol = MateriauPbr(p + "RocheSol", "roche_mousse",
                    new Color(TeintesRoche[trancheIndex].r * 0.76f,
                              TeintesRoche[trancheIndex].g * 0.74f,
                              TeintesRoche[trancheIndex].b * 0.74f),
                    Vector2.one),
                RocheMousse = MateriauPbr(p + "RocheMousse", "roche_mousse",
                    TeintesRoche[trancheIndex], Vector2.one),
                Bois = MateriauPbr(p + "Bois", "planches_chene",
                    TeinteBois, Vector2.one),
                BoisSombre = MateriauPbr(p + "BoisSombre", "planches_chene",
                    TeinteBoisSombre, Vector2.one),
                Terre = MateriauPbr(p + "Terre", "chemin_terre",
                    TeinteTerre, new Vector2(6f, 6f)),
                Braises = MateriauTeinte(p + "Braises",
                    new Color(0.45f, 0.22f, 0.12f), 0.2f,
                    new Color(1.6f, 0.62f, 0.22f)),
                Metal = MateriauTeinte(p + "Metal",
                    new Color(0.42f, 0.42f, 0.46f), 0.55f),
                Champignons = MateriauImage(p + "Champignons",
                    Charger("Assets/Aubelia/NaturePeinte/Textures/" +
                            "souche_champignons.png"),
                    new Color(0.85f, 0.88f, 0.80f)),
                Filons = new Material[6],
                Cristaux = new Material[6],
            };
            for (int palier = 1; palier <= 6; palier++)
            {
                m.Filons[palier - 1] = MateriauPbr(
                    p + "Filon" + palier + "_" + DonneesMinesT3.Minerais[palier - 1],
                    "roche_mousse", TeintesPierre[trancheIndex], Vector2.one,
                    EmissionsMinerai[palier - 1] * 0.55f);
                m.Cristaux[palier - 1] = MateriauPbr(
                    p + "Cristal" + palier + "_" + DonneesMinesT3.Cristaux[palier - 1],
                    "ardoise_bleue", TeinteArdoise, Vector2.one,
                    EmissionsCristal[palier - 1] * 0.7f);
            }
            return m;
        }
    }
}
