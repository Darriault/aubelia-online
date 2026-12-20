// Aubelia Online — T1 Monde, Abords jouables (2026-12-15).
//
// Champ vaste contigu à la ville : centre (0,0,-105), terrain 110 x 90
// (z -60 à -150, collé au terrain nature ville), chemin de terre en S
// depuis la porte sud jusqu'à la sortie forêt, centre dégagé pour kiter
// (règle RO3), packs de monstres espacés en ancrages, limites naturelles
// (collines relevées + arbres images existantes + rochers PolyHaven +
// clôtures planches), points de repère (grand chêne, amas de rochers,
// panneau), colliders partout, ancrages spawn/PNJ/monstres/portails
// (DonneesAncragesT1). Herbe olive recolorée dès la construction.
// Aucun design par code : sols/arbres/buissons = images existantes
// recolorées olive, rochers/caisses = FBX PolyHaven CC0 du projet.
// Restent procéduraux (nommés honnêtement) : le relief du terrain et la
// splatmap (alignement), les quads croisés des arbres/buissons (pas des
// modèles sculptés), les boîtes planches des clôtures/panneau.
// Unity absent de la VM : jamais exécuté ici, verdict Play sur le PC de Dave.
//
// Correction 2026-12-16 (tournée Play soir, capture 11-abords-centre) :
// chemin orange en plaque à bords zigzag nets, ruisseau turquoise en
// dalles rectangulaires, herbe à motif répété en miroir (kaléidoscope).
// Causes mesurées : jitter/respire de bord du ruban opaque + dents qui
// dépassaient le ruban de bord fondu ; eau en boîtes sans texture (le
// défilement EauAnimeeAubelia n'avait aucune image à faire défiler) ;
// tuile miroir 2x2 au motif trèfle fort. Correctifs : rubans continus
// (OutilsPoseT1.RubanContinu) à fondu alpha dans l'image, textures
// dérivées par recoloration/fondu d'images existantes sous
// T1/TexturesOlive/*_20261216.png (herbe olive sans miroir, chemin
// beige/gris-brun, berges/lit fondus), eau = image eau_riviere_iter7
// de la rivière T2 (alpha de rive fondu) + normale ripples fontaine,
// nom « Eau du ruisseau »/matériau T1_EauRuisseau conservés pour que
// EauAnimeeAubelia classe et anime la surface (contact physique
// inchangé, aucun collider d'eau comme avant). PaletteOliveT1 non
// touchée (lot ville en parallèle) : teintes locales ci-dessous.
// Lot 13 (tournée Play lot 12 : chemin beige bon, herbe olive non
// lime mais uniforme ; ruisseau presque invisible au pont,
// pierres de berge en dalles rectangulaires sombres éparpillées) :
// cause eau mesurée — berge/lit en tri transparent -20 dessinés
// APRÈS l'eau (-30), lit opaque au centre couvrait la surface ;
// tri corrigé berge -32 < lit -31 < eau -30, image eau éclaircie
// dérivée (même dessin, alpha de rive élargi), largeur au pont
// 3,0 -> 3,5 m, hauteur +0,085 ; pierres = modèle rocher
// PolyHaven existant enfoncé/irrégulier hors chemin ; herbe
// variée dérivée (plaques mélange terre/herbe) + splat claire
// renforcée, centre dégagé inchangé.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Aubelia.PortComplet.Monde.NatureP1.Editor;

namespace Aubelia.PortComplet.Monde.T1.Editor
{
    public static class ConstruireAbordsT1
    {
        public const string NomRacine = "T1 — Abords (champs ville -> forêt)";
        const float Largeur = 110f;   // x : -55..55
        const float Profondeur = 90f; // z local : -45..45 (monde -150..-60)
        const float HauteurMax = 8f;
        static readonly Vector3 Centre = DonneesAncragesT1.CentreAbords;

        // Teintes locales Abords (2026-12-16) : les textures dérivées
        // portent déjà l'olive/beige désaturé, la teinte reste quasi
        // neutre chaude — l'ancienne TeinteHerbeAbords (vert relevé)
        // repoussait vers le lime, TeinteChemin chaude sur texture
        // orange donnait la plaque orange en Play.
        static readonly Color TeinteHerbeLocale = new Color(0.95f, 0.97f, 0.90f);
        static readonly Color TeinteCheminLocale = new Color(0.97f, 0.95f, 0.92f);
        static readonly Color TeinteTerreSombreLocale = new Color(0.62f, 0.60f, 0.56f);
        const string DossierDerivees = PaletteOliveT1.DossierT1 + "/TexturesOlive/";

        // Texture dérivée (image livrée dans le projet) : import
        // assuré localement, PaletteOliveT1 intouchée.
        static Texture2D TextureDerivee(string nomFichier)
        {
            string chemin = DossierDerivees + nomFichier;
            var importeur = AssetImporter.GetAtPath(chemin) as TextureImporter;
            if (importeur != null && (!importeur.sRGBTexture
                || !importeur.alphaIsTransparency || !importeur.mipmapEnabled
                || importeur.anisoLevel < 8
                || importeur.wrapMode != TextureWrapMode.Repeat))
            {
                importeur.sRGBTexture = true;
                importeur.alphaIsTransparency = true;
                importeur.mipmapEnabled = true;
                importeur.anisoLevel = 8;
                importeur.wrapMode = TextureWrapMode.Repeat;
                importeur.SaveAndReimport();
            }
            return PaletteOliveT1.Charger(chemin);
        }

        // Transparent doux (fondu alpha d'image), file de tri explicite :
        // chemin 2997 < berge 2998 < lit 2999 < eau 3000.
        static void RendreTransparent(Material mat, int fileTri)
        {
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend",
                (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend",
                (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = fileTri;
            EditorUtility.SetDirty(mat);
        }

        [MenuItem("Aubelia/T1/3. Construire les Abords (scène courante)")]
        public static void MenuConstruire() { Construire(); }

        // Axe du chemin en S (local) : x=0 à l'entrée nord (raccord ville).
        static float AxeChemin(float zLocal)
        {
            return 5f * Mathf.Sin((zLocal - 45f) * 0.04f);
        }

        // Relief analytique : le Terrain ET les placements lisent la même
        // fonction, donc rien ne flotte ni ne s'enterre.
        static float HauteurLocale(float x, float z)
        {
            float h = 0.55f
                + Mathf.PerlinNoise(x * 0.03f + 31f, z * 0.03f + 17f) * 1.1f
                + Mathf.PerlinNoise(x * 0.11f, z * 0.11f) * 0.28f;
            // Centre de champ dégagé et presque plat (combat/kite).
            float rCentre = Mathf.Sqrt(x * x + z * z);
            h = Mathf.Lerp(0.72f, h, Lisse(13f, 26f, rCentre));
            // Couloir du chemin aplani sur son axe.
            float dChemin = Mathf.Abs(x - AxeChemin(z));
            float hAxe = Mathf.Lerp(0.72f, 1.05f, Lisse(-10f, 45f, z));
            h = Mathf.Lerp(hAxe, h, Lisse(3.2f, 8.5f, dChemin));
            // Limites naturelles : collines relevées sur les bords
            // (sauf couloir nord d'entrée et sud de sortie).
            float bordX = Lisse(38f, 54f, Mathf.Abs(x));
            float bordSud = Lisse(-34f, -45f, z) * Lisse(7f, 16f, Mathf.Abs(x - AxeChemin(z)));
            float bordNord = Lisse(38f, 45f, z) * Lisse(7f, 16f, Mathf.Abs(x));
            h += Mathf.Max(bordX, Mathf.Max(bordSud, bordNord)) * 4.6f;
            return Mathf.Clamp(h, 0.1f, HauteurMax - 0.3f);
        }

        static float Lisse(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float HauteurMonde(float x, float z)
        {
            return HauteurLocale(x - Centre.x, z - Centre.z);
        }

        static Vector3 AuSol(float xLocal, float zLocal, float enfoncement = 0f)
        {
            return new Vector3(Centre.x + xLocal,
                HauteurLocale(xLocal, zLocal) - enfoncement, Centre.z + zLocal);
        }

        public static GameObject Construire()
        {
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacine);
            Transform parent = racine.transform;
            var rng = new System.Random(20261215);

            // --- Textures dérivées en image (2026-12-16) : recoloration
            // + fondu des images existantes, motif cassé par copies
            // tournées/décalées fondues, raccord sans miroir. Avant :
            // tuile miroir 2x2, kaléidoscope visible en Play (capture
            // 11). Herbe olive désaturée (S moy. 0,29), jamais lime.
            var texHerbeOlive = TextureDerivee(
                "herbe_abords_variee_20261216.png");
            var texHerbePeinteOlive = TextureDerivee(
                "herbe_abords_claire_variee_20261216.png");
            var texChemin = TextureDerivee(
                "chemin_abords_beige_20261216.png");
            var normaleChemin = PaletteOliveT1.Charger(
                PaletteOliveT1.DossierSolReference + "terre_battue_reference_Normal.png");

            ConstruireTerrain(parent, texHerbeOlive, texHerbePeinteOlive,
                texChemin, normaleChemin);

            // --- Chemin de terre : UN ruban continu sur l'axe en S,
            // fondu alpha dans l'image (beige/gris-brun au centre,
            // fond vers le mélange olive aux bords, érosion par la
            // luminance). Avant : 4 tronçons Bézier opaques à jitter
            // de bord = plaque orange zigzag, joints en coude.
            // Largeur totale ~7,8 m fondu compris (cœur lisible
            // ~4,5 m), respiration lente seulement, clôtures à
            // +-5,4 m et piliers portail à +-4,3 m toujours libres.
            var matChemin = PaletteOliveT1.MateriauImage("T1_CheminTerre",
                TextureDerivee("chemin_abords_beige_fondu_20261216.png"),
                TeinteCheminLocale, false);
            matChemin.SetFloat("_Smoothness", 0.05f);
            RendreTransparent(matChemin,
                (int)UnityEngine.Rendering.RenderQueue.Transparent - 3);
            var centresChemin = new List<Vector3>();
            var demisChemin = new List<float>();
            for (float z = 46f; z >= -46f; z -= 1.6f)
            {
                centresChemin.Add(new Vector3(
                    Centre.x + AxeChemin(z), 0f, Centre.z + z));
                demisChemin.Add(3.9f * (1f + 0.10f * Mathf.Sin(z * 0.11f)
                                           + 0.06f * Mathf.Sin(z * 0.23f + 1.7f)));
            }
            // Tri -33 : sous berge (-32), lit (-31) et eau (-30) du
            // ruisseau qui croise le chemin au pont, sinon le ruban
            // du chemin, dessine apres, recouvre la surface.
            OutilsPoseT1.RubanContinu(parent,
                "Chemin des Abords (ruban continu, fondu image)",
                centresChemin, demisChemin, matChemin, 7.8f, 0.04f,
                HauteurMonde, false, OutilsPoseT1.TriEauGlaceMarais - 3);

            var compteurs = new Dictionary<string, int>();
            PoserLimitesEtArbres(parent, rng, compteurs);
            PoserBuissonsEtRochers(parent, rng, compteurs);
            PoserCloturesEtReperes(parent, compteurs);
            PoserRuisseauPont(parent, compteurs);
            PoserPortails(parent);

            // --- Ancrages (spawn/PNJ/monstres/portails/POI) ---
            var ancrages = new GameObject("Ancrages Abords T1");
            ancrages.transform.SetParent(parent, false);
            foreach (var ancrage in DonneesAncragesT1.Abords)
                OutilsPoseT1.PoserAncrage(ancrages.transform, ancrage,
                    HauteurMonde(ancrage.Position.x, ancrage.Position.z));

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            var bilan = new List<string>();
            foreach (var kv in compteurs) bilan.Add(kv.Key + " x" + kv.Value);
            Debug.Log("[T1] Abords construits au centre " + Centre + " : terrain " +
                      Largeur + "x" + Profondeur + " herbe olive, chemin en S, " +
                      string.Join(", ", bilan.ToArray()) + ", " +
                      DonneesAncragesT1.Abords.Length + " ancrages. " +
                      "Centre dégagé r=13 m, packs espacés >18 m. Scène non " +
                      "sauvegardée par ce menu (Ctrl+S ou menu T1 n°1).");
            return racine;
        }

        static void ConstruireTerrain(Transform parent, Texture2D herbeOlive,
                                      Texture2D herbePeinteOlive, Texture2D chemin,
                                      Texture2D normaleChemin)
        {
            const int resH = 129, resA = 256;
            var data = new TerrainData
            {
                heightmapResolution = resH,
                alphamapResolution = resA,
                baseMapResolution = 512,
                size = new Vector3(Largeur, HauteurMax, Profondeur),
            };
            var hauteurs = new float[resH, resH];
            for (int j = 0; j < resH; j++)
                for (int i = 0; i < resH; i++)
                {
                    float x = -Largeur / 2f + Largeur * i / (resH - 1);
                    float z = -Profondeur / 2f + Profondeur * j / (resH - 1);
                    hauteurs[j, i] = HauteurLocale(x, z) / HauteurMax;
                }
            data.SetHeights(0, 0, hauteurs);

            // Tuiles NON multiples entre couches (13 / 8 / 19 m) pour
            // que les motifs ne se resynchronisent jamais ; herbe
            // dérivée sans miroir au grain fin, normale très adoucie
            // (0,18 : le relief trèfle de la normale nourrissait le
            // motif répété). Teintes locales quasi neutres.
            var normaleHerbe = PaletteOliveT1.Charger(
                PaletteOliveT1.DossierSolReference
                + "herbe_bordure_reference_Normal.png");
            data.terrainLayers = new[]
            {
                PaletteOliveT1.CoucheTerrain("T1_couche_herbe_olive", herbeOlive,
                    normaleHerbe, 11f, TeinteHerbeLocale, 0.15f),
                PaletteOliveT1.CoucheTerrain("T1_couche_chemin", chemin,
                    normaleChemin, 8f, TeinteCheminLocale, 0.3f),
                PaletteOliveT1.CoucheTerrain("T1_couche_terre_sombre", chemin,
                    normaleChemin, 8f, TeinteTerreSombreLocale, 0.3f),
                PaletteOliveT1.CoucheTerrain("T1_couche_herbe_claire_olive",
                    herbePeinteOlive, normaleHerbe, 17f,
                    new Color(1.0f, 0.99f, 0.88f), 0.12f),
            };

            var alpha = new float[resA, resA, 4];
            for (int j = 0; j < resA; j++)
                for (int i = 0; i < resA; i++)
                {
                    float x = -Largeur / 2f + Largeur * i / (resA - 1);
                    float z = -Profondeur / 2f + Profondeur * j / (resA - 1);
                    float dChemin = Mathf.Abs(x - AxeChemin(z));
                    // Splat chemin ADOUCI (2026-12-16) : fondu large
                    // 1,8->5,2 m et poids réduit — avant, poids x2,2
                    // à bord 2,4->4,2 m = la plaque orange débordait
                    // sous le ruban. Le ruban fondu porte le chemin,
                    // la splat ne fait que teinter dessous.
                    float cheminPoids = (1f - Lisse(1.8f, 5.2f, dChemin))
                        * (0.5f + 0.55f * Mathf.PerlinNoise(x * 0.22f, z * 0.22f));
                    float pente = Mathf.Abs(HauteurLocale(x + 1.2f, z)
                                            - HauteurLocale(x - 1.2f, z)) / 2.4f;
                    float sombre = Mathf.Clamp01(Lisse(0.3f, 0.65f, pente)
                        + Lisse(36f, 52f, Mathf.Abs(x)) * 0.5f);
                    // Plaques claires à deux échelles : casse la
                    // répétition de tuile à grande échelle sans
                    // toucher au centre dégagé (aucun décor ajouté).
                    // Lot 13 : variation tonale plus franche
                    // (herbe uniforme en Play lot 12), toujours
                    // olive douce, aucun décor au centre.
                    float claire = Mathf.Clamp01(
                        Lisse(0.46f, 0.78f,
                            Mathf.PerlinNoise(x * 0.045f + 90f, z * 0.045f)) * 1.25f
                        + Lisse(0.55f, 0.88f,
                            Mathf.PerlinNoise(x * 0.16f + 40f, z * 0.16f)) * 0.55f
                        + Lisse(0.58f, 0.9f,
                            Mathf.PerlinNoise(x * 0.028f + 7f,
                                              z * 0.028f + 53f)) * 0.7f);
                    float herbe = 1f;
                    float total = herbe + cheminPoids * 1.15f + sombre + claire;
                    alpha[j, i, 0] = herbe / total;
                    alpha[j, i, 1] = cheminPoids * 1.15f / total;
                    alpha[j, i, 2] = sombre / total;
                    alpha[j, i, 3] = claire / total;
                }
            data.SetAlphamaps(0, 0, alpha);

            string cheminData = PaletteOliveT1.DossierT1 + "/Terrain/TerrainAbordsT1.asset";
            AssetDatabase.DeleteAsset(cheminData);
            AssetDatabase.CreateAsset(data, cheminData);

            var go = Terrain.CreateTerrainGameObject(data);
            go.name = "Sol Abords — terrain champs herbe olive";
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(Centre.x - Largeur / 2f, 0f,
                                                Centre.z - Profondeur / 2f);
            var terrain = go.GetComponent<Terrain>();
            var shaderTerrain = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (shaderTerrain != null)
            {
                var matTerrain = new Material(shaderTerrain);
                string cheminMat = PaletteOliveT1.DossierT1 + "/Materiaux/T1_terrain_abords.mat";
                AssetDatabase.DeleteAsset(cheminMat);
                AssetDatabase.CreateAsset(matTerrain, cheminMat);
                terrain.materialTemplate = matTerrain;
            }
            terrain.shadowCastingMode = ShadowCastingMode.Off;
            terrain.drawInstanced = true;
        }

        static void Compter(Dictionary<string, int> c, string nom)
        { c[nom] = c.ContainsKey(nom) ? c[nom] + 1 : 1; }

        static float Alea(System.Random rng, float min, float max)
        { return min + (float)rng.NextDouble() * (max - min); }

        // Arbres images existantes en bordures + repères, centre et chemin libres.
        static void PoserLimitesEtArbres(Transform parent, System.Random rng,
                                         Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Arbres bordures (masses peintes volumétriques P1)");
            groupe.transform.SetParent(parent, false);
            // ART P1 : grappes peintes en volume (NatureVolumetriqueP1),
            // plus d'images croisées. Positions/hauteurs/colliders inchangés.
            var especes = new[] { EspeceNatureP1.Chene, EspeceNatureP1.Parasol,
                                  EspeceNatureP1.Peuplier };

            var pris = new List<Vector2>();
            int poses = 0, essais = 0;
            while (poses < 52 && essais++ < 3000)
            {
                float x, z;
                int bord = poses % 4;
                if (bord == 0) { x = Alea(rng, -52f, -34f); z = Alea(rng, -43f, 43f); }
                else if (bord == 1) { x = Alea(rng, 34f, 52f); z = Alea(rng, -43f, 43f); }
                else if (bord == 2) { x = Alea(rng, -52f, 52f); z = Alea(rng, -44f, -33f); }
                else { x = Alea(rng, -52f, 52f); z = Alea(rng, 34f, 44f); }
                if (Mathf.Abs(x - AxeChemin(z)) < 9f) continue;      // couloirs libres
                if (Mathf.Sqrt(x * x + z * z) < 24f) continue;       // centre dégagé
                bool tropPres = false;
                foreach (var p in pris)
                    if (Vector2.Distance(p, new Vector2(x, z)) < 5.5f) tropPres = true;
                if (tropPres) continue;
                pris.Add(new Vector2(x, z));
                int v = poses % especes.Length;
                NatureVolumetriqueP1.Poser(groupe.transform,
                    "Arbre " + especes[v] + " volumétrique P1",
                    AuSol(x, z, 0.15f), Alea(rng, 8f, 12f), especes[v],
                    Alea(rng, 0f, 360f), 0.45f, poses);
                poses++; Compter(compteurs, "arbres bordures");
            }
            // Grand chêne repère ouest + deux arbres de champ hors centre.
            NatureVolumetriqueP1.Poser(groupe.transform,
                "Grand chêne repère volumétrique P1",
                AuSol(-30f, -6f, 0.15f), 13f, EspeceNatureP1.Chene, 25f, 0.6f, 101);
            NatureVolumetriqueP1.Poser(groupe.transform, "Chêne de champ est P1",
                AuSol(27f, 18f, 0.15f), 10f, EspeceNatureP1.Chene, 70f, 0.5f, 102);
            // Nettoyage placements 2026-12-16 : reculé de (-16,-30),
            // planté sur la stèle PNJ (-16,-31 local), en bordure sud-ouest.
            NatureVolumetriqueP1.Poser(groupe.transform, "Parasol de champ sud P1",
                AuSol(-26f, -34f, 0.15f), 9f, EspeceNatureP1.Parasol, 110f, 0.5f, 103);
            Compter(compteurs, "arbres repères");
        }

        static void PoserBuissonsEtRochers(Transform parent, System.Random rng,
                                           Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Buissons volumétriques P1 + rochers PolyHaven");
            groupe.transform.SetParent(parent, false);

            // Nettoyage placements 2026-12-16 : exclusions dures packs,
            // camp, POI, PNJ et portails (avant : centre + chemin
            // seulement, un buisson pouvait tomber dans un pack ou sur
            // un PNJ). Coordonnées locales Abords (monde = local -105 z).
            var exclusions = new[]
            {
                new Vector3(17f, 28f, 9f), new Vector3(-20f, 12f, 9f),   // scarabées, slimes
                new Vector3(19f, 6f, 9f), new Vector3(24f, -22f, 9f),    // lapins, gobelins
                new Vector3(-23f, -24f, 9f),                              // loups
                new Vector3(-12f, -7f, 8f),                               // camp des maîtres
                new Vector3(26f, -15f, 7f), new Vector3(22f, -12f, 5f),  // Mines, Noé
                new Vector3(2f, -27f, 6f), new Vector3(-17f, -33f, 8f),  // pont, stèles
                new Vector3(12f, -37f, 6f), new Vector3(2f, -40f, 6f),   // lisière, Crypte
                new Vector3(7f, 34f, 5f),                                 // fermière
                new Vector3(0f, 43.5f, 6f), new Vector3(2f, -41f, 6f),   // portails
            };
            int poses = 0, essais = 0;
            while (poses < 30 && essais++ < 2000)
            {
                float x = Alea(rng, -46f, 46f), z = Alea(rng, -40f, 40f);
                if (Mathf.Abs(x - AxeChemin(z)) < 5f) continue;
                if (Mathf.Sqrt(x * x + z * z) < 15f) continue; // centre dégagé
                bool exclu = false;
                foreach (var e in exclusions)
                    if (Vector2.Distance(new Vector2(x, z),
                                         new Vector2(e.x, e.y)) < e.z)
                        exclu = true;
                if (exclu) continue;
                NatureVolumetriqueP1.Poser(groupe.transform,
                    "Buisson fleuri volumétrique P1",
                    AuSol(x, z, 0.05f), Alea(rng, 0.9f, 1.5f),
                    EspeceNatureP1.Buisson, Alea(rng, 0f, 360f), 0.4f, poses);
                poses++; Compter(compteurs, "buissons volumétriques");
            }

            // Rochers PolyHaven CC0, teinte mousse olive sur leurs cartes PBR.
            var matRocher = PaletteOliveT1.MateriauImage("T1_RocherPolyHavenMousse",
                PaletteOliveT1.Charger(
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_diff_2k.jpg"),
                new Color(0.78f, 0.84f, 0.68f), false);
            const string fbxRocher =
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx";
            // Amas repère est + rochers de bordure de chemin/champ.
            var positions = new List<Vector3>
            {
                new Vector3(30f, 20f, 3.2f), new Vector3(32.5f, 17.5f, 2.1f),
                new Vector3(28f, 16.8f, 1.5f), new Vector3(-26f, 26f, 2.4f),
                new Vector3(-33f, -18f, 2.8f), new Vector3(30f, -34f, 2.2f), // reculé du pack gobelins (nettoyage 2026-12-16)
                new Vector3(-12f, 34f, 1.4f), new Vector3(13f, -14f, 1.3f),
                new Vector3(-24f, -2f, 1.6f), new Vector3(36f, -6f, 2.6f),
            };
            foreach (var p in positions)
            {
                OutilsPoseT1.ModeleExistant(groupe.transform,
                    "Rocher PolyHaven CC0 (mousse olive)", fbxRocher,
                    AuSol(p.x, p.y, p.z * 0.18f), p.z, Alea(rng, 0f, 360f), matRocher);
                Compter(compteurs, "rochers");
            }
        }

        static void PoserCloturesEtReperes(Transform parent,
                                           Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Clôtures, panneau, caisses (planches/PolyHaven)");
            groupe.transform.SetParent(parent, false);
            var matPlanches = PaletteOliveT1.MateriauPbr("T1_PlanchesChene", "planches_chene",
                "Materiaux/", new Color(0.96f, 0.92f, 0.86f), false, Vector2.one);
            var matBoisSombre = PaletteOliveT1.MateriauPbr("T1_BoisSombre", "planches_chene",
                "Materiaux/", new Color(0.45f, 0.38f, 0.32f), false, Vector2.one);

            // Clôtures sobres le long du chemin nord (champs cultivés) :
            // elles SUIVENT l'axe en S à +-5,4 m (avant : droites x=-6/7,
            // la ouest rentrait dans le bord du chemin quand l'axe
            // tournait, tournée QA 2026-12-15). Passages de champ ouverts
            // (segment sauté) de chaque côté, jamais dans le centre.
            ClotureChemin(groupe.transform, -5.4f, 38f, 19f, 27f,
                matPlanches, matBoisSombre);
            ClotureChemin(groupe.transform, 5.4f, 37f, 20f, 31f,
                matPlanches, matBoisSombre);
            // Nettoyage placements 2026-12-16 : passages ouverts dans
            // les clôtures de champ — l'est barrait la route centre ->
            // entrée des Mines/Noé, l'ouest celle des slimes.
            Cloture(groupe.transform, new Vector2(-28f, 6f), new Vector2(-22f, 6f),
                matPlanches, matBoisSombre);
            Cloture(groupe.transform, new Vector2(-18f, 6f), new Vector2(-14f, 6f),
                matPlanches, matBoisSombre);
            Cloture(groupe.transform, new Vector2(13f, -8f), new Vector2(18f, -8f),
                matPlanches, matBoisSombre);
            Cloture(groupe.transform, new Vector2(24f, -8f), new Vector2(27f, -8f),
                matPlanches, matBoisSombre);
            Compter(compteurs, "clôtures");

            // Panneau de croisement : poteau + deux planches directionnelles
            // (aucune enseigne vierge : planches bois teintées, texte au lot UI).
            // Hors chemin : axe z=30 a x~-2,8, bord fondu jusqu'a x~2.
            Vector3 panneau = AuSol(3.6f, 30f);
            OutilsPoseT1.Cylindre(groupe.transform, "Poteau panneau",
                panneau + Vector3.up * 1.1f, 0.07f, 2.2f, matBoisSombre);
            OutilsPoseT1.Boite(groupe.transform, "Planche direction ville (nord)",
                panneau + new Vector3(0.35f, 1.95f, 0f),
                new Vector3(1.5f, 0.32f, 0.07f), matPlanches, 90f, 0f, false);
            OutilsPoseT1.Boite(groupe.transform, "Planche direction forêt (sud)",
                panneau + new Vector3(-0.35f, 1.55f, 0f),
                new Vector3(1.5f, 0.32f, 0.07f), matPlanches, 90f, 0f, false);
            Compter(compteurs, "panneau");

            OutilsPoseT1.ModeleExistant(groupe.transform, "Caisse fermière (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wooden_crate_01/wooden_crate_01_2k.fbx",
                AuSol(8.2f, 32.5f), 0.85f, 20f, null);
            OutilsPoseT1.ModeleExistant(groupe.transform, "Tonneau fermière (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wine_barrel_01/wine_barrel_01_2k.fbx",
                AuSol(9.3f, 31.6f), 0.95f, 65f, null);
            Compter(compteurs, "props fermière");
        }

        // Clôture le long du chemin en S, à écart constant de l'axe,
        // avec un passage ouvert (segment sauté autour de zPassage).
        static void ClotureChemin(Transform parent, float ecart,
                                  float zDebut, float zFin, float zPassage,
                                  Material matPlanches, Material matBoisSombre)
        {
            var points = new List<Vector2>();
            for (float z = zDebut; z >= zFin; z -= 2.2f)
                points.Add(new Vector2(AxeChemin(z) + ecart, z));
            points.Add(new Vector2(AxeChemin(zFin) + ecart, zFin));
            for (int i = 0; i < points.Count - 1; i++)
            {
                float zMilieu = (points[i].y + points[i + 1].y) * 0.5f;
                if (Mathf.Abs(zMilieu - zPassage) < 1.6f) continue; // passage
                Cloture(parent, points[i], points[i + 1],
                        matPlanches, matBoisSombre);
            }
        }

        // Clôture ancrée au sol (tournée QA 2026-12-15 : cassées/
        // flottantes) : poteaux enfoncés de 0,18 m, segments courts
        // (1,8 m), lisses en deux demi-segments qui suivent la hauteur
        // locale du terrain au lieu d'une barre droite qui flotte sur
        // les pentes ou s'enterre aux extrémités.
        static void Cloture(Transform parent, Vector2 a, Vector2 b,
                            Material matPlanches, Material matBoisSombre)
        {
            float longueur = Vector2.Distance(a, b);
            int segments = Mathf.Max(1, Mathf.RoundToInt(longueur / 1.8f));
            Vector2 dir = (b - a).normalized;
            float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            for (int i = 0; i <= segments; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)segments);
                OutilsPoseT1.Boite(parent, "Poteau clôture",
                    AuSol(p.x, p.y) + Vector3.up * 0.42f,
                    new Vector3(0.14f, 1.2f, 0.14f), matBoisSombre, yaw);
                if (i == segments) break;
                // Deux demi-lisses par segment, chacune à la hauteur du
                // terrain sous son milieu : continuité sans flottement.
                for (int demi = 0; demi < 2; demi++)
                {
                    Vector2 milieu = Vector2.Lerp(a, b,
                        (i + 0.25f + demi * 0.5f) / segments);
                    foreach (float h in new[] { 0.45f, 0.85f })
                        OutilsPoseT1.Boite(parent, "Lisse clôture (planches)",
                            AuSol(milieu.x, milieu.y) + Vector3.up * h,
                            new Vector3(0.07f, 0.16f,
                                        longueur / segments * 0.54f),
                            matPlanches, yaw);
                }
            }
        }

        // Ruisseau sous le pont de planches du chemin sud (pont posé par
        // l'intégration T1 en (2,-132) monde = local (2,-27)). Logique
        // réelle tenue : le ruisseau traverse le chemin d'ouest en est,
        // le pont l'enjambe, le tracé serpente (amplitude nulle au pont
        // pour ne pas casser tablier/collisions), la largeur varie.
        // Correction 2026-12-16 (capture 11 : dalles turquoise
        // rectangulaires) : trois rubans CONTINUS — berge fondue, lit
        // sombre fondu, eau image eau_riviere_iter7 (rivière T2, alpha
        // de rive dans l'image) plate en travers à hauteur lissée —
        // au lieu de boîtes de 1,55 m sans texture. Nom d'objet et de
        // matériau inchangés : EauAnimeeAubelia classe « ruisseau »
        // en Riviere et fait défiler image + normale dans le courant
        // (V = distance). Extrémités effilées et enfoncées sous
        // l'herbe (avant : coupées nettes en plein champ). Eau sans
        // collider comme avant : gué praticable inchangé.
        static float ZRuisseau(float x)
        {
            // Serpent doux, éteint près du pont (x~2) : axe droit sous
            // le tablier, courbe franche dès qu'on s'en éloigne.
            float loinPont = Lisse(4f, 12f, Mathf.Abs(x - 2f));
            return -27f + Mathf.Sin(x * 0.16f + 0.6f) * 1.35f * loinPont;
        }

        static float LargeurRuisseau(float x)
        {
            // Largeur variable 2,9-4,1 m, 3,5 m au pont (lot 13 :
            // eau lisible sous/à côté du tablier de 4,25 m).
            float loinPont = Lisse(3f, 10f, Mathf.Abs(x - 2f));
            return 3.5f + Mathf.Sin(x * 0.23f + 1.3f) * 0.6f * loinPont;
        }

        static void PoserRuisseauPont(Transform parent,
                                      Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Ruisseau sous le pont (courbe, berges fondues)");
            groupe.transform.SetParent(parent, false);
            // Eau : même image + réglages que la rivière T2 validée
            // (PaletteT2.MateriauEauRiviere), recopiés localement pour
            // ne toucher ni PaletteOliveT1 ni T2. Teinte quasi neutre,
            // smoothness contenue : reflet doux, pas de turquoise.
            // Image éclaircie dérivée de eau_riviere_iter7 (même
            // dessin, gamma + alpha de rive élargi) : le centre
            // quasi noir (RGB ~37/45/38) se perdait sous le pont.
            var matEau = PaletteOliveT1.MateriauImage("T1_EauRuisseau",
                TextureDerivee("eau_ruisseau_claire_20261216.png"),
                new Color(0.95f, 1.0f, 0.98f, 1f), false);
            var normaleEau = PaletteOliveT1.Charger(
                "Assets/Aubelia/Fontaine/Textures/eau_normal_ripples.png");
            if (normaleEau != null)
            {
                matEau.SetTexture("_BumpMap", normaleEau);
                matEau.EnableKeyword("_NORMALMAP");
                matEau.SetFloat("_BumpScale", 0.25f);
                matEau.SetTextureScale("_BumpMap", new Vector2(2f, 2f));
            }
            matEau.SetFloat("_Smoothness", 0.42f);
            RendreTransparent(matEau,
                (int)UnityEngine.Rendering.RenderQueue.Transparent);
            // Lit sombre mouillé + berge olive-brune : images dérivées
            // à alpha fondu en travers, mates (smoothness quasi nulle).
            var matLit = PaletteOliveT1.MateriauImage("T1_TerreBerge",
                TextureDerivee("lit_ruisseau_fondu_20261216.png"),
                TeinteCheminLocale, false);
            matLit.SetFloat("_Smoothness", 0.05f);
            RendreTransparent(matLit,
                (int)UnityEngine.Rendering.RenderQueue.Transparent - 1);
            var matBerge = PaletteOliveT1.MateriauImage("T1_BergeRuisseau",
                TextureDerivee("berge_ruisseau_fondu_20261216.png"),
                TeinteCheminLocale, false);
            matBerge.SetFloat("_Smoothness", 0.05f);
            RendreTransparent(matBerge,
                (int)UnityEngine.Rendering.RenderQueue.Transparent - 2);
            // Axe échantillonné tous les 1,2 m, prolongé jusqu'aux
            // bordures (x -27..31) avec extrémités effilées/enfoncées :
            // le ruisseau naît et meurt sous l'herbe, plus de coupe
            // nette. Hauteur d'eau = terrain lissé sur +-2,4 m (surface
            // plate en travers, pente douce en longueur, jamais de
            // marche entre dalles puisqu'il n'y a plus de dalles).
            var centresEau = new List<Vector3>();
            var centresSol = new List<Vector3>();
            var demisEau = new List<float>();
            var demisLit = new List<float>();
            var demisBerge = new List<float>();
            for (float x = -27f; x <= 31f; x += 1.2f)
            {
                float z = ZRuisseau(x);
                float bout = Lisse(-27f, -21.5f, x) * Lisse(31f, 25.5f, x);
                float demi = LargeurRuisseau(x) * 0.5f
                             * (0.22f + 0.78f * bout);
                float yLisse = 0f;
                for (float dx = -2.4f; dx <= 2.4f; dx += 1.2f)
                    yLisse += HauteurLocale(x + dx, ZRuisseau(x + dx));
                yLisse /= 5f;
                centresEau.Add(new Vector3(Centre.x + x,
                    yLisse - (1f - bout) * 0.4f, Centre.z + z));
                // Berge/lit : Y du centre = enfoncement des bouts.
                centresSol.Add(new Vector3(Centre.x + x,
                    -(1f - bout) * 0.4f, Centre.z + z));
                demisEau.Add(demi);
                demisLit.Add(demi + 0.55f * (0.3f + 0.7f * bout));
                demisBerge.Add(demi + 1.7f * (0.3f + 0.7f * bout));
            }
            // Tri transparent EXPLICITE (lot 13, cause de l'eau
            // invisible) : berge -32, lit -31, eau -30. Avant,
            // berge/lit au défaut -20 se dessinaient après l'eau
            // et le lit opaque couvrait la surface.
            OutilsPoseT1.RubanContinu(groupe.transform,
                "Berge fondue ruisseau (ruban continu)",
                centresSol, demisBerge, matBerge, 6f, 0.018f, HauteurMonde,
                false, OutilsPoseT1.TriEauGlaceMarais - 2);
            OutilsPoseT1.RubanContinu(groupe.transform,
                "Lit terre sombre ruisseau (ruban continu)",
                centresSol, demisLit, matLit, 5f, 0.03f, HauteurMonde,
                false, OutilsPoseT1.TriEauGlaceMarais - 1);
            // +0,10 m (2026-12-17, etait 0,085) : surface au-dessus
            // du lit (+0,03) et du chemin (+0,04), berges contenues
            // par le fondu alpha ; tablier du pont a +0,18, dessous
            // a +0,10 au centre : eau juste sous les planches.
            OutilsPoseT1.RubanContinu(groupe.transform,
                "Eau du ruisseau (mesh continu, fondu image)",
                centresEau, demisEau, matEau, 5.5f, 0.10f, HauteurMonde,
                true, OutilsPoseT1.TriEauGlaceMarais);

            // Rochers de berge (lot 13) : modèle PolyHaven existant
            // enfoncé, tailles/rotations irrégulières, absences,
            // hors tablier et hors chemin — avant, des boîtes en
            // mur_pierre lisaient dalles rectangulaires sombres.
            var matRocher = PaletteOliveT1.MateriauImage(
                "T1_RocherPolyHavenMousse",
                PaletteOliveT1.Charger(
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/"
                    + "rock_07/rock_07_diff_2k.jpg"),
                new Color(0.78f, 0.84f, 0.68f), false);
            var rng = new System.Random(20261215 + 27);
            foreach (float cote in new[] { -1f, 1f })
            {
                float x = -20f + (float)rng.NextDouble() * 2f;
                while (x <= 24f)
                {
                    x += 1.9f + (float)rng.NextDouble() * 3.0f;
                    if (rng.NextDouble() < 0.38f) continue; // absence
                    if (Mathf.Abs(x - 2f) < 3.6f) continue; // pont libre
                    float z = ZRuisseau(x)
                        + cote * (LargeurRuisseau(x) * 0.5f
                                  + 0.45f + (float)rng.NextDouble() * 0.9f);
                    if (Mathf.Abs(x - AxeChemin(z)) < 4.6f)
                        continue; // jamais dans le chemin
                    float taille = 0.55f + (float)rng.NextDouble() * 0.6f;
                    OutilsPoseT1.ModeleExistant(groupe.transform,
                        "Rocher de berge (PolyHaven CC0)",
                        "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/"
                        + "rock_07/rock_07_2k.fbx",
                        new Vector3(Centre.x + x,
                            HauteurLocale(x, z) - taille * 0.28f,
                            Centre.z + z),
                        taille, (float)rng.NextDouble() * 360f, matRocher);
                }
            }
            Compter(compteurs, "ruisseau courbe sous pont");
        }

        static void PoserPortails(Transform parent)
        {
            var matPierre = PaletteOliveT1.MateriauPbr("T1_MurPierre", "mur_pierre",
                "Materiaux/", PaletteOliveT1.TeintePaves, false, Vector2.one);
            var matPlanches = PaletteOliveT1.MateriauPbr("T1_PlanchesChene", "planches_chene",
                "Materiaux/", new Color(0.96f, 0.92f, 0.86f), false, Vector2.one);
            // Aucun deuxieme portail au nord des Abords : ville et
            // Abords sont contigus, la porte sud de la forteresse
            // (z monde -45) est la seule vraie porte et le chemin
            // se poursuit sans rond ni teleporteur (Dave,
            // 2026-12-17). Seule la sortie foret (sud, -41), vrai
            // changement de scene, garde son portail + cercle.
            Portail(parent, "Portail forêt (T2)", AxeChemin(-41f), -41f,
                matPierre, matPlanches);
        }

        // Portail habillé et HAUT (tournée QA 2026-12-15, capture 09 :
        // l'ancien linteau à 4,45 m passait entre la caméra basse et le
        // joueur juste au sud du portail nord, joueur invisible ; cadres
        // nus aux captures 18/20). Piliers pierre 6,4 m écartés de
        // +-4,3 m (chemin et bord fondu libres), bases et chapiteaux
        // pierre, double linteau bois, lanternes chaudes sous le linteau
        // aux piliers. La ligne caméra->joueur passe sous le linteau.
        static void Portail(Transform parent, string nom, float x, float z,
                            Material matPierre, Material matPlanches)
        {
            var groupe = new GameObject(nom + " (piliers pierre + linteau haut + lanternes)");
            groupe.transform.SetParent(parent, false);
            var matBoisSombre = PaletteOliveT1.MateriauPbr("T1_BoisSombre",
                "planches_chene", "Materiaux/", new Color(0.45f, 0.38f, 0.32f),
                false, Vector2.one);
            var matLanterne = PaletteOliveT1.MateriauTeinte("T1_LanternePortail",
                new Color(1f, 0.78f, 0.45f), 0.3f,
                new Color(1.6f, 1.0f, 0.45f));
            float y = HauteurLocale(x, z);
            foreach (float cote in new[] { -4.3f, 4.3f })
            {
                float yPilier = HauteurLocale(x + cote, z);
                // Base élargie ancrée, fût, chapiteau.
                OutilsPoseT1.Boite(groupe.transform, "Base pilier " + nom,
                    new Vector3(Centre.x + x + cote, yPilier + 0.25f, Centre.z + z),
                    new Vector3(1.5f, 0.9f, 1.5f), matPierre);
                OutilsPoseT1.Boite(groupe.transform, "Pilier " + nom,
                    new Vector3(Centre.x + x + cote, yPilier + 3.2f, Centre.z + z),
                    new Vector3(1.0f, 6.4f, 1.0f), matPierre);
                OutilsPoseT1.Boite(groupe.transform, "Chapiteau " + nom,
                    new Vector3(Centre.x + x + cote, yPilier + 6.55f, Centre.z + z),
                    new Vector3(1.45f, 0.35f, 1.45f), matPierre);
                // Lanterne suspendue côté chemin, sous le linteau.
                float xLanterne = x + cote - Mathf.Sign(cote) * 0.85f;
                OutilsPoseT1.Boite(groupe.transform, "Support lanterne " + nom,
                    new Vector3(Centre.x + xLanterne, y + 6.05f, Centre.z + z),
                    new Vector3(0.08f, 0.7f, 0.08f), matBoisSombre, 0f, 0f, false);
                OutilsPoseT1.Boite(groupe.transform, "Lanterne " + nom,
                    new Vector3(Centre.x + xLanterne, y + 5.55f, Centre.z + z),
                    new Vector3(0.34f, 0.44f, 0.34f), matLanterne, 0f, 0f, false);
            }
            // Double linteau bois ÉPAIS (itération 2, tournée 21 h 51 :
            // cadre nu) + corbeaux pierre sous les extrémités, bien
            // au-dessus de la ligne de visée caméra basse (pitch 29,
            // distance 15).
            foreach (float cote in new[] { -4.3f, 4.3f })
                OutilsPoseT1.Boite(groupe.transform, "Corbeau pierre " + nom,
                    new Vector3(Centre.x + x + cote, y + 6.35f, Centre.z + z),
                    new Vector3(1.35f, 0.45f, 1.35f), matPierre);
            OutilsPoseT1.Boite(groupe.transform, "Linteau bas épais " + nom,
                new Vector3(Centre.x + x, y + 6.95f, Centre.z + z),
                new Vector3(10.6f, 0.58f, 1.35f), matBoisSombre);
            OutilsPoseT1.Boite(groupe.transform, "Linteau haut " + nom,
                new Vector3(Centre.x + x, y + 7.55f, Centre.z + z),
                new Vector3(9.8f, 0.55f, 1.15f), matPlanches);
            // Panneau bois suspendu au centre sous le linteau (chaînes
            // courtes) : le portail se lit comme une entrée de zone,
            // pas un cadre. Texte au lot UI, planche teintée en attendant.
            foreach (float cote in new[] { -0.85f, 0.85f })
                OutilsPoseT1.Boite(groupe.transform, "Chaîne panneau " + nom,
                    new Vector3(Centre.x + x + cote, y + 6.45f, Centre.z + z),
                    new Vector3(0.06f, 0.45f, 0.06f), matBoisSombre,
                    0f, 0f, false);
            OutilsPoseT1.Boite(groupe.transform, "Panneau suspendu " + nom,
                new Vector3(Centre.x + x, y + 5.95f, Centre.z + z),
                new Vector3(2.3f, 0.58f, 0.1f), matPlanches, 0f, 0f, false);
            OutilsPoseT1.Boite(groupe.transform, "Bordure panneau " + nom,
                new Vector3(Centre.x + x, y + 6.28f, Centre.z + z),
                new Vector3(2.42f, 0.1f, 0.14f), matBoisSombre, 0f, 0f, false);
            // Végétation basse de bordure aux pieds des piliers, hors
            // chemin et hors bord fondu (piliers à +-4,3, végétation
            // à +-5,9) : buissons olive + fougères CC0, aucun collider.
            foreach (float cote in new[] { -5.9f, 5.9f })
            {
                NatureVolumetriqueP1.Poser(groupe.transform,
                    "Buisson pied de pilier " + nom,
                    AuSol(x + cote, z + 1.1f, 0.05f), 0.95f,
                    EspeceNatureP1.Buisson, cote * 23f, 0f, 41);
                NatureVolumetriqueP1.Poser(groupe.transform,
                    "Buisson pied de pilier dos " + nom,
                    AuSol(x + cote, z - 1.2f, 0.05f), 0.8f,
                    EspeceNatureP1.Buisson, cote * 37f, 0f, 42);
                NatureVolumetriqueP1.PoserFougereCC0(groupe.transform,
                    "Fougère pied de pilier " + nom,
                    AuSol(x + cote * 0.92f, z + 0.2f), 0.9f, cote * 11f);
            }
        }
    }
}
