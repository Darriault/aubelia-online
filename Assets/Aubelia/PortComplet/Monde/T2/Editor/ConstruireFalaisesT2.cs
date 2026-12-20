// Aubelia Online — T2 Monde, Falaises de brume (2026-12-15, local seulement).
//
// Scène séparée Assets/Scenes/PortComplet/T2Falaises.unity, entrée ouest
// depuis le camp ruiné de la forêt (gate quête araignee_canopees côté forêt),
// retour forêt, araignée-mère seule dans l'arène de pierre du sommet
// nord-est gardant la clé de brume (Godot zone_histoire.gd, niveaux 14-18).
// Hauteurs lisibles caméra basse : terrasses ouest y~1, plateau centre y~5,
// sud-est y~7, sommet y~11, gorge diagonale franchie par deux ponts de bois
// larges, chemin de corniche large, clairières de combat dégagées sur
// chaque terrasse, limites naturelles (falaises, rochers, pins en bordures),
// vent de corniche physique (ZoneSurface vent, Godot : le vent pousse),
// brume plus dense + météo Vent par défaut (hooks AmbianceZoneT2).
// Visuel : images/textures/modèles EXISTANTS seulement, olive désaturée.
// Unity absent de la VM : jamais exécuté ici, verdict Play sur le PC de Dave.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aubelia.Physique;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.Monde.NatureP1.Editor;

namespace Aubelia.PortComplet.Monde.T2.Editor
{
    public static class ConstruireFalaisesT2
    {
        public const string NomRacine = "T2 — Falaises de brume (niveaux 14-18)";
        const float Largeur = 130f, Profondeur = 90f, HauteurMax = 22f;

        // Clairères (centre, rayon, hauteur cible de terrasse).
        static readonly Vector3[] Clairieres =
        {
            new Vector3(-38f, 20f, 11f), new Vector3(-36f, -24f, 11f),
            new Vector3(2f, 24f, 11f), new Vector3(-14f, -26f, 11f),
            new Vector3(44f, -24f, 11f), new Vector3(30f, 8f, 9f),
            new Vector3(44f, 26f, 12f), // arène du sommet
        };
        static readonly float[] HauteursClairieres =
            { 1.4f, 1.3f, 5.1f, 4.4f, 7.0f, 5.2f, 11.0f };

        // Axe de la gorge diagonale (ponts à z=-4 et z=22).
        public static float AxeGorge(float z) { return 22f + 0.12f * z; }

        static float DistanceSegment(float x, float z, Vector2 a, Vector2 b)
        {
            Vector2 p = new Vector2(x, z), ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        static float DistanceChemin(float x, float z)
        {
            float d = float.MaxValue;
            var segments = new[]
            {
                new Vector2(-65f, 0f), new Vector2(-38f, 2f),
                new Vector2(-14f, -2f), new Vector2(15f, -4f),
            };
            for (int i = 0; i < segments.Length - 1; i++)
                d = Mathf.Min(d, DistanceSegment(x, z, segments[i], segments[i + 1]));
            d = Mathf.Min(d, DistanceSegment(x, z, new Vector2(29f, -4f), new Vector2(44f, -14f)));
            d = Mathf.Min(d, DistanceSegment(x, z, new Vector2(44f, -14f), new Vector2(44f, -24f)));
            d = Mathf.Min(d, DistanceSegment(x, z, new Vector2(44f, -14f), new Vector2(46f, 4f)));
            d = Mathf.Min(d, DistanceSegment(x, z, new Vector2(46f, 4f), new Vector2(44f, 20f)));
            d = Mathf.Min(d, DistanceSegment(x, z, new Vector2(-38f, 2f), new Vector2(-38f, 20f)));
            d = Mathf.Min(d, DistanceSegment(x, z, new Vector2(-38f, 2f), new Vector2(-36f, -24f)));
            d = Mathf.Min(d, DistanceSegment(x, z, new Vector2(-14f, -2f), new Vector2(2f, 24f)));
            d = Mathf.Min(d, DistanceSegment(x, z, new Vector2(2f, 24f), new Vector2(17f, 22f)));
            d = Mathf.Min(d, DistanceSegment(x, z, new Vector2(31f, 22f), new Vector2(40f, 24f)));
            d = Mathf.Min(d, DistanceSegment(x, z, new Vector2(-14f, -2f), new Vector2(-14f, -26f)));
            return d;
        }

        // Relief analytique en terrasses : terrain et placements partagent
        // la même fonction (rien ne flotte, ponts posés aux hauteurs de rive).
        public static float HauteurLocale(float x, float z)
        {
            float h = 1.2f
                + Mathf.PerlinNoise(x * 0.03f + 13f, z * 0.03f + 87f) * 0.7f
                + Mathf.PerlinNoise(x * 0.11f, z * 0.11f + 31f) * 0.22f;
            // Plateau centre puis montée est : sud-est y~7, sommet y~11.
            h += 3.8f * OutilsPoseT2.Lisse(-28f, -10f, x);
            float est = OutilsPoseT2.Lisse(30f, 40f, x);
            h += est * (2.0f + 4.0f * OutilsPoseT2.Lisse(0f, 18f, z));
            // Clairères plates à leur terrasse (combat lisible).
            for (int i = 0; i < Clairieres.Length; i++)
            {
                var c = Clairieres[i];
                float d = Vector2.Distance(new Vector2(x, z), new Vector2(c.x, c.y));
                h = Mathf.Lerp(HauteursClairieres[i], h,
                    OutilsPoseT2.Lisse(c.z * 0.75f, c.z + 7f, d));
            }
            // Couloir des chemins aplani sur la terrasse locale.
            float dChemin = DistanceChemin(x, z);
            float hTerrasse = 1.2f + 3.8f * OutilsPoseT2.Lisse(-28f, -10f, x)
                + est * (2.0f + 4.0f * OutilsPoseT2.Lisse(0f, 18f, z));
            h = Mathf.Lerp(hTerrasse, h, OutilsPoseT2.Lisse(3.4f, 9f, dChemin));
            // Limites naturelles : bords relevés (entrée ouest exemptée),
            // mur nord-est derrière le sommet/source de brume.
            float bord = Mathf.Max(
                OutilsPoseT2.Lisse(54f, 64f, Mathf.Abs(x)),
                OutilsPoseT2.Lisse(36f, 44f, Mathf.Abs(z)));
            float couloirEntree = Vector2.Distance(
                new Vector2(x, z), new Vector2(-65f, 0f));
            h += bord * OutilsPoseT2.Lisse(6f, 15f, couloirEntree) * 5.5f;
            // Gorge carvée en dernier (les ponts enjambent, tablier séparé).
            float dGorge = Mathf.Abs(x - AxeGorge(z));
            h = Mathf.Lerp(h - 7.5f, h, OutilsPoseT2.Lisse(2.6f, 7.5f, dGorge));
            return Mathf.Clamp(h, -2.6f, HauteurMax - 0.3f);
        }

        static Vector3 AuSol(float x, float z, float enfoncement = 0f)
        { return new Vector3(x, HauteurLocale(x, z) - enfoncement, z); }

        [MenuItem("Aubelia/T2/2. Construire les Falaises (scène séparée T2Falaises)")]
        public static void MenuConstruire()
        {
            if (!OutilsPoseT1.GardeRebuildScene(DonneesAncragesT2.SceneFalaises)) return;
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConstruireContenu();
            System.IO.Directory.CreateDirectory(
                System.IO.Path.GetDirectoryName(DonneesAncragesT2.SceneFalaises));
            EditorSceneManager.SaveScene(scene, DonneesAncragesT2.SceneFalaises);
            AssetDatabase.SaveAssets();
            Debug.Log("[T2] Falaises sauvées : " + DonneesAncragesT2.SceneFalaises +
                      " — juger en Play caméra basse : terrasses, ponts sur la " +
                      "gorge, arène du sommet, brume, vent de corniche.");
        }

        public static GameObject ConstruireContenu()
        {
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacine);
            Transform parent = racine.transform;
            var rng = new System.Random(20261216);
            var compteurs = new Dictionary<string, int>();

            // Sols nuit2 (même lot que la forêt) : herbe olive fine,
            // terre battue gris-brun, roche existante recolorée olive.
            // Iter4 : meme herbe a plaques tonales que la foret.
            var texHerbe = PaletteT2.ChargerSol("herbe_clairiere_variee.png");
            var texTerre = PaletteT2.ChargerSol("terre_battue.png");
            var normaleChemin = PaletteT2.Charger(
                PaletteT2.TexturesRealistes + "Materiaux/chemin_terre_Normal.png");
            var texRoche = PaletteT2.TextureOlive(
                PaletteT2.TexturesRealistes + "Materiaux/roche_mousse.png",
                "roche_mousse_olive");
            var normaleRoche = PaletteT2.Charger(
                PaletteT2.TexturesRealistes + "Materiaux/roche_mousse_Normal.png");

            OutilsPoseT2.ConstruireTerrain(parent,
                "Sol Falaises — terrasses herbe olive, gorge carvée",
                Largeur, Profondeur, HauteurMax, HauteurLocale, Splat,
                new[]
                {
                    // Polish maps 2026-12-16 : tuile 14 -> 7 m (la
                    // plus grande du projet, terrasses lues en
                    // plaques unies), claire 8,5 -> 5,5 m ci-dessous.
                    PaletteT2.CoucheTerrain("T2_falaises_herbe_olive", texHerbe,
                        null, 7f, PaletteT2.TeinteHerbe, 0f),
                    PaletteT2.CoucheTerrain("T2_falaises_roche_brume", texRoche,
                        normaleRoche, 7f, PaletteT2.TeinteRocheBrume),
                    PaletteT2.CoucheTerrain("T2_falaises_terre_sombre", texTerre,
                        normaleChemin, 5f, PaletteT2.TeinteTerreSombre, 0.35f),
                    PaletteT2.CoucheTerrain("T2_falaises_herbe_claire", texHerbe,
                        null, 5.5f, PaletteT2.TeinteHerbeClaire, 0f),
                    // Halo de terre des chemins dans le splat (fondu doux).
                    PaletteT2.CoucheTerrain("T2_falaises_terre_chemins", texTerre,
                        normaleChemin, 5f, PaletteT2.TeinteCheminBord, 0.35f),
                },
                "TerrainFalaisesT2", "T2_terrain_falaises");

            // Iter4 : ruban unique a bord alpha fondu, comme la foret.
            var matChemin = PaletteT2.MateriauCheminFondu("T2_CheminTerre");
            var matPierre = PaletteT2.MateriauPbr("T2_MurPierre", "mur_pierre",
                "Materiaux/", PaletteT2.TeintePaves, false, Vector2.one);
            var matPlanches = PaletteT2.MateriauPbr("T2_PlanchesChene", "planches_chene",
                "Materiaux/", PaletteT2.TeinteBoisPont, false, Vector2.one);
            var matBoisSombre = PaletteT2.MateriauPbr("T2_BoisSombre", "planches_chene",
                "Materiaux/", new Color(0.45f, 0.38f, 0.32f), false, Vector2.one);

            PoserChemins(parent, matChemin);
            PoserPonts(parent, matPlanches, matBoisSombre, compteurs);
            PoserSommet(parent, matPierre, matPlanches, rng, compteurs);
            PoserVegetationEtRochers(parent, rng, compteurs);

            // Portail retour forêt + panneau d'entrée.
            OutilsPoseT2.PortailPiliers(parent, "Portail retour forêt",
                AuSol(-62f, 0f), 90f, matPierre, matPlanches, HauteurLocale);
            // Hors de l'axe du chemin d'entrée (avant : poteau dans
            // le bord du chemin, à 2,2 m de l'axe).
            Vector3 panneau = AuSol(-56f, 4.2f);
            OutilsPoseT1.Cylindre(parent, "Poteau panneau Falaises",
                panneau + Vector3.up * 1.1f, 0.07f, 2.2f, matBoisSombre);
            OutilsPoseT1.Boite(parent, "Planche panneau Falaises (bois)",
                panneau + new Vector3(0f, 1.95f, 0f),
                new Vector3(1.7f, 0.6f, 0.08f), matPlanches, 90f, 0f, false);

            // Vent de corniche physique (pousse vers l'ouest, modéré :
            // lisible sans éjecter, plus fort en l'air côté moteur existant).
            OutilsPoseT2.ZonePhysique(parent,
                "Zone vent de corniche (physique, pousse ouest)",
                TypeSurface.Herbe, new Vector3(44f, 9f, 12f),
                new Vector3(34f, 12f, 52f), 0f, Vector3.zero,
                new Vector3(-1.15f, 0f, 0.35f));

            var ancrages = new GameObject("Ancrages Falaises T2");
            ancrages.transform.SetParent(parent, false);
            foreach (var a in DonneesAncragesT2.Falaises)
                OutilsPoseT2.PoserAncrage(ancrages.transform, a,
                    HauteurLocale(a.Position.x, a.Position.z));

            OutilsPoseT2.SoleilEtAmbiance(parent, "falaises", false,
                new Color(0.72f, 0.82f, 0.88f), 0.0075f, MeteoZoneT2.Vent);
            PaletteT2.AdoucirOmbres(parent); // fini les blob noires
            OutilsPoseT2.CameraValidation(parent, new Vector3(-48f, 10f, -18f), 68f);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            var bilan = new List<string>();
            foreach (var kv in compteurs) bilan.Add(kv.Key + " x" + kv.Value);
            Debug.Log("[T2] Falaises construites : " +
                      string.Join(", ", bilan.ToArray()) + ", " +
                      DonneesAncragesT2.Falaises.Length + " ancrages. " +
                      "Terrasses 1/5/7/11 m, gorge + 2 ponts, arène sommet dégagée.");
            return racine;
        }

        static void Splat(float x, float z, float[] poids)
        {
            float pente = Mathf.Abs(HauteurLocale(x + 1.4f, z)
                                  - HauteurLocale(x - 1.4f, z)) / 2.8f
                        + Mathf.Abs(HauteurLocale(x, z + 1.4f)
                                  - HauteurLocale(x, z - 1.4f)) / 2.8f;
            float roche = OutilsPoseT2.Lisse(0.4f, 0.95f, pente) * 2.2f
                        + (1f - OutilsPoseT2.Lisse(2.6f, 7.5f,
                            Mathf.Abs(x - AxeGorge(z)))) * 1.6f;
            // Iter4 herbe plate : poids continus (avant seuils rares
            // 0,5-0,8 / 0,55-0,82 = terrasses uniformes). Deux champs
            // monde decorreles : terre sombre et herbe claire en
            // plaques 10-18 m, centre des clairieres inclus.
            float sombre = 0.08f + 0.62f * OutilsPoseT2.Lisse(0.32f, 0.74f,
                OutilsPoseT2.VariationTonale(x, z, 21f));
            float claire = 0.08f + 0.62f * OutilsPoseT2.Lisse(0.32f, 0.74f,
                OutilsPoseT2.VariationTonale(x, z, 90f));
            // Halo iter4, meme reglage que la foret (alphamap 512).
            float terreChemin = (1f - OutilsPoseT2.Lisse(2.6f, 7.6f,
                DistanceChemin(x, z))) * 0.85f;
            poids[0] = 1f; poids[1] = roche; poids[2] = sombre;
            poids[3] = claire; poids[4] = terreChemin;
        }

        static void PoserChemins(Transform parent, Material matChemin)
        {
            OutilsPoseT2.CheminLarge(parent, "Chemin entrée -> clairières ouest",
                new Vector2(-65f, 0f), new Vector2(-52f, 1f), new Vector2(-38f, 2f),
                5.6f, matChemin, HauteurLocale, 1f);
            OutilsPoseT2.CheminLarge(parent, "Chemin montée plateau centre",
                new Vector2(-38f, 2f), new Vector2(-26f, 0f), new Vector2(-14f, -2f),
                5.6f, matChemin, HauteurLocale, 2f);
            OutilsPoseT2.CheminLarge(parent, "Chemin corniche -> pont principal",
                new Vector2(-14f, -2f), new Vector2(0f, -4f), new Vector2(12f, -4f),
                5.4f, matChemin, HauteurLocale, 3f);
            OutilsPoseT2.CheminLarge(parent, "Chemin pont -> sud-est",
                new Vector2(32f, -4f), new Vector2(39f, -9f), new Vector2(44f, -14f),
                5.4f, matChemin, HauteurLocale, 4f);
            OutilsPoseT2.CheminLarge(parent, "Chemin sud-est -> clairière F",
                new Vector2(44f, -14f), new Vector2(44f, -19f), new Vector2(44f, -24f),
                5.0f, matChemin, HauteurLocale, 5f);
            OutilsPoseT2.CheminLarge(parent, "Montée du sommet (est)",
                new Vector2(44f, -14f), new Vector2(47f, 2f), new Vector2(44f, 20f),
                5.4f, matChemin, HauteurLocale, 6f);
            OutilsPoseT2.CheminLarge(parent, "Sentier clairière nord-ouest",
                new Vector2(-38f, 2f), new Vector2(-39f, 11f), new Vector2(-38f, 20f),
                4.8f, matChemin, HauteurLocale, 7f);
            OutilsPoseT2.CheminLarge(parent, "Sentier clairière sud-ouest",
                new Vector2(-38f, 2f), new Vector2(-37f, -11f), new Vector2(-36f, -24f),
                4.8f, matChemin, HauteurLocale, 8f);
            OutilsPoseT2.CheminLarge(parent, "Sentier nord-centre -> pont nord",
                new Vector2(-14f, -2f), new Vector2(-4f, 13f), new Vector2(14f, 22f),
                5.0f, matChemin, HauteurLocale, 9f);
            OutilsPoseT2.CheminLarge(parent, "Sentier pont nord -> sommet (ouest)",
                new Vector2(32f, 22f), new Vector2(36f, 23f), new Vector2(40f, 24f),
                5.0f, matChemin, HauteurLocale, 10f);
            OutilsPoseT2.CheminLarge(parent, "Sentier sud-centre",
                new Vector2(-14f, -2f), new Vector2(-14f, -14f), new Vector2(-14f, -26f),
                4.8f, matChemin, HauteurLocale, 11f);
        }

        static void PoserPonts(Transform parent, Material matPlanches,
                               Material matBoisSombre, Dictionary<string, int> compteurs)
        {
            // Tabliers plats aux hauteurs de rive (gorge ~7,5 m sous le tablier).
            // Tabliers allongés au-delà du carve de gorge, aux hauteurs de
            // rive simulées (ouest ~5,0, est ~5,1/5,6) : pas de marche.
            OutilsPoseT2.PontBois(parent, "Pont de corniche principal (gorge)",
                new Vector3(12f, 5.1f, -4f), new Vector3(32f, 5.2f, -4f),
                4.6f, matPlanches, matBoisSombre);
            OutilsPoseT2.PontBois(parent, "Pont nord (gorge)",
                new Vector3(14f, 5.15f, 22f), new Vector3(32f, 5.65f, 22f),
                4.4f, matPlanches, matBoisSombre);
            compteurs["ponts gorge"] = 2;
        }

        static void PoserSommet(Transform parent, Material matPierre,
                                Material matPlanches, System.Random rng,
                                Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Sommet — arène araignée-mère + stèles");
            groupe.transform.SetParent(parent, false);
            // Arène de pierre : disque pavés existants suivant le sol,
            // centre dégagé pour le boss (règle RO3/télégraphes).
            var matPaves = PaletteT2.MateriauPbr("T2_PavesPlace", "paves_place",
                "Materiaux/", PaletteT2.TeintePaves, false, Vector2.one);
            OutilsPoseT1.FonctionHauteur sol = (x, z) => HauteurLocale(x, z);
            OutilsPoseT1.Disque(groupe.transform, "Arène de pierre du sommet (pavés)",
                new Vector2(44f, 26f), 11.5f, matPaves, 3.4f, 0.05f, sol);
            // Toiles au bord de l'arène (clé de brume dedans, ancrage POI).
            var matToile = PaletteT2.MateriauTransparent("T2_ToilesAraignee",
                PaletteT2.Charger(PaletteT2.TexturesRealistes + "Materiaux/chemin_terre.png"),
                new Color(0.88f, 0.88f, 0.84f, 0.35f), 0.15f, new Vector2(3f, 3f));
            OutilsPoseT1.Anneau(groupe.transform, "Toiles araignée-mère (anneau au sol)",
                new Vector2(44f, 26f), 6.5f, 11f, matToile, 3f, 0.07f, sol,
                OutilsPoseT1.TriBrumeToiles);
            // Piliers de pierre brisés en bordure d'arène (couverture, limites).
            for (int i = 0; i < 7; i++)
            {
                float angle = i / 7f * Mathf.PI * 2f + 0.4f;
                float x = 44f + Mathf.Cos(angle) * 12.6f;
                float z = 26f + Mathf.Sin(angle) * 12.6f;
                float hauteurPilier = OutilsPoseT2.Alea(rng, 1.6f, 3.4f);
                OutilsPoseT1.Boite(groupe.transform, "Pilier brisé arène (pierre)",
                    AuSol(x, z) + Vector3.up * (hauteurPilier / 2f),
                    new Vector3(0.95f, hauteurPilier, 0.95f), matPierre,
                    OutilsPoseT2.Alea(rng, 0f, 45f));
            }
            compteurs["arène sommet"] = 1;

            // Quatre stèles élémentaires (q08) en bordure ouest du sommet :
            // pierre existante teintée douce par élément, jamais saturée.
            var teintes = new[]
            {
                new Color(0.92f, 0.62f, 0.42f), // Braise
                new Color(0.55f, 0.72f, 0.88f), // Rosée
                new Color(0.72f, 0.64f, 0.92f), // Brume
                new Color(0.82f, 0.76f, 0.64f), // Pierre
            };
            string[] noms = { "Braise", "Rosée", "Brume", "Pierre" };
            for (int i = 0; i < 4; i++)
            {
                float x = 31.5f + i * 1.9f, z = 32f - Mathf.Abs(i - 1.5f) * 0.8f;
                var matStele = PaletteT2.MateriauPbr("T2_Stele" + noms[i],
                    "mur_pierre", "Materiaux/", teintes[i], false, Vector2.one);
                OutilsPoseT1.Boite(groupe.transform, "Stèle " + noms[i] + " (pierre teintée)",
                    AuSol(x, z) + Vector3.up * 1.35f,
                    new Vector3(1.0f, 2.7f, 0.55f), matStele, -18f + i * 10f);
            }
            compteurs["stèles éléments"] = 4;

            // Source de brume nord-est : rochers + disque de brume au sol
            // (support transparent, météo/brume = hook AmbianceZoneT2).
            var matBrume = PaletteT2.MateriauTransparent("T2_BrumeSol",
                PaletteT2.Charger("Assets/Aubelia/Fontaine/Textures/mousse_eau.png"),
                new Color(0.86f, 0.90f, 0.94f, 0.34f), 0.1f, new Vector2(3f, 3f));
            OutilsPoseT1.Disque(groupe.transform, "Brume au sol (source nord-est)",
                new Vector2(57f, 33f), 8f, matBrume, 3f, 0.35f, sol,
                OutilsPoseT1.TriBrumeToiles);
            compteurs["source de brume"] = 1;
        }

        static void PoserVegetationEtRochers(Transform parent, System.Random rng,
                                             Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Pins/rochers bosquets/lisières (arbres 3D CC0 NatureP1)");
            groupe.transform.SetParent(parent, false);
            // Arbres 3D CC0 via NatureP1. Audit P1-6 : fini le semis
            // uniforme — 22 semences espacées en lisières (bord de
            // carte, anneau de clairière, lisière de chemin, bord de
            // gorge), puis bosquets de pins autour. Mêmes comptes
            // (78 arbres, 30 buissons), mêmes exclusions dures,
            // graine décorrelée de l'espèce (avant : feuillu toujours
            // variante 2 = toujours bouleau à écorce blanche).

            var exclusions = new List<Vector3>();
            // Anneau de clairière reculé (nuit2 caméra/arbres, même
            // raison qu'en forêt) : couronnes hors du bord de
            // combat, caméra basse hors feuillage.
            foreach (var c in Clairieres)
                exclusions.Add(new Vector3(c.x, c.y, c.z + 5f));
            exclusions.Add(new Vector3(-58f, 0f, 9f));    // entrée/guide
            exclusions.Add(new Vector3(57f, 33f, 9f));    // source de brume
            // Pickups POI : aucun tronc/buisson semé dessus.
            foreach (var p in new[]
            {
                new Vector3(-20f, 14f, 3.2f), new Vector3(8f, -30f, 3.2f),
                new Vector3(50f, -6f, 3.2f), new Vector3(16f, 30f, 3.2f),
            }) exclusions.Add(p);
            // Rochers fixes posés plus bas : aucune intersection.
            foreach (var r in new[]
            {
                new Vector3(14f, 12f, 2.7f), new Vector3(31f, 12f, 2.9f),
                new Vector3(13f, -18f, 2.6f), new Vector3(30f, -20f, 2.8f),
                new Vector3(-48f, 30f, 3.0f), new Vector3(-50f, -30f, 2.8f),
                new Vector3(56f, 30f, 3.1f), new Vector3(58f, 36f, 2.7f),
                new Vector3(54f, -32f, 2.9f), new Vector3(-6f, 38f, 2.7f),
                new Vector3(36f, 38f, 2.8f), new Vector3(-24f, -38f, 2.7f),
            }) exclusions.Add(r);

            var pris = new List<Vector2>();
            var especesPrises = new List<EspeceNatureP1>();
            const int semences = 22;
            int poses = 0, essais = 0;
            while (poses < 78 && essais++ < 9000)
            {
                bool semence = poses < semences;
                float x, z;
                EspeceNatureP1 espece;
                if (semence || pris.Count == 0 || essais > 7000)
                {
                    // Semence (ou repli uniforme : compte garanti).
                    x = OutilsPoseT2.Alea(rng, -63f, 63f);
                    z = OutilsPoseT2.Alea(rng, -43f, 43f);
                    espece = rng.NextDouble() < 0.67
                        ? EspeceNatureP1.Conifere : EspeceNatureP1.Chene;
                }
                else
                {
                    // Bosquet : espèce du parent le plus souvent
                    // (pinède lisible sur les corniches).
                    int parentIdx = rng.Next(pris.Count);
                    float angle = OutilsPoseT2.Alea(rng, 0f, 360f) * Mathf.Deg2Rad;
                    float rayon = OutilsPoseT2.Alea(rng, 4.5f, 9.5f);
                    x = pris[parentIdx].x + Mathf.Cos(angle) * rayon;
                    z = pris[parentIdx].y + Mathf.Sin(angle) * rayon;
                    espece = rng.NextDouble() < 0.70
                        ? especesPrises[parentIdx]
                        : (rng.NextDouble() < 0.67
                            ? EspeceNatureP1.Conifere : EspeceNatureP1.Chene);
                }
                if (x < -63f || x > 63f || z < -43f || z > 43f) continue;
                float dChemin = DistanceChemin(x, z);
                if (dChemin < 9f) continue; // corridor caméra basse
                if (Mathf.Abs(x - AxeGorge(z)) < 8.5f) continue; // gorge libre
                if (!OutilsPoseT2.HorsExclusions(x, z, exclusions)) continue;
                float espacement = semence ? (essais > 3000 ? 7f : 10f)
                                           : (essais > 6000 ? 3.8f : 4.2f);
                if (OutilsPoseT2.DistanceMin(x, z, pris) < espacement) continue;
                if (semence)
                {
                    float score = OutilsPoseT2.ScoreLisiere(x, z, Clairieres,
                        dChemin, Mathf.Abs(x - AxeGorge(z)));
                    if (rng.NextDouble() > 0.30 + 0.70 * score) continue;
                }
                pris.Add(new Vector2(x, z));
                especesPrises.Add(espece);
                NatureVolumetriqueP1.Poser(groupe.transform,
                    espece == EspeceNatureP1.Conifere
                        ? "Conifère des falaises volumétrique P1"
                        : "Feuillu des falaises volumétrique P1",
                    AuSol(x, z, 0.15f), OutilsPoseT2.Alea(rng, 6.5f, 10f),
                    espece, OutilsPoseT2.Alea(rng, 0f, 360f), 0.45f,
                    rng.Next(0, 100000));
                poses++; Compter(compteurs, "arbres bosquets/lisières");
            }
            // Buissons près des troncs, espacés entre eux et hors
            // troncs (avant : aucun espacement, superpositions).
            var prisBuissons = new List<Vector2>();
            poses = 0; essais = 0;
            while (poses < 30 && essais++ < 4000)
            {
                float x, z;
                if (pris.Count > 0 && essais <= 3000 && rng.NextDouble() < 0.75)
                {
                    int parentIdx = rng.Next(pris.Count);
                    float angle = OutilsPoseT2.Alea(rng, 0f, 360f) * Mathf.Deg2Rad;
                    float rayon = OutilsPoseT2.Alea(rng, 2.2f, 5.5f);
                    x = pris[parentIdx].x + Mathf.Cos(angle) * rayon;
                    z = pris[parentIdx].y + Mathf.Sin(angle) * rayon;
                }
                else
                {
                    x = OutilsPoseT2.Alea(rng, -60f, 60f);
                    z = OutilsPoseT2.Alea(rng, -41f, 41f);
                }
                if (x < -60f || x > 60f || z < -41f || z > 41f) continue;
                if (DistanceChemin(x, z) < 5.2f) continue;
                if (Mathf.Abs(x - AxeGorge(z)) < 6f) continue;
                if (!OutilsPoseT2.HorsExclusions(x, z, exclusions)) continue;
                if (OutilsPoseT2.DistanceMin(x, z, pris) < 1.7f) continue;
                if (OutilsPoseT2.DistanceMin(x, z, prisBuissons) < 2.3f) continue;
                prisBuissons.Add(new Vector2(x, z));
                NatureVolumetriqueP1.Poser(groupe.transform,
                    "Buisson fleuri volumétrique P1",
                    AuSol(x, z, 0.05f), OutilsPoseT2.Alea(rng, 0.9f, 1.4f),
                    EspeceNatureP1.Buisson,
                    OutilsPoseT2.Alea(rng, 0f, 360f), 0.4f,
                    rng.Next(0, 100000));
                poses++; Compter(compteurs, "buissons sous-bois");
            }
            // Fougères CC0 fern_02 en touches basses au pied des
            // bosquets (brume/corniche : moins qu'en forêt), sans
            // collider, hors chemins/clairières/gorge.
            var prisFougeres = new List<Vector2>();
            poses = 0; essais = 0;
            while (poses < 14 && essais++ < 3000 && pris.Count > 0)
            {
                int parentIdx = rng.Next(pris.Count);
                float angle = OutilsPoseT2.Alea(rng, 0f, 360f) * Mathf.Deg2Rad;
                float rayon = OutilsPoseT2.Alea(rng, 1.8f, 4.5f);
                float x = pris[parentIdx].x + Mathf.Cos(angle) * rayon;
                float z = pris[parentIdx].y + Mathf.Sin(angle) * rayon;
                if (x < -60f || x > 60f || z < -41f || z > 41f) continue;
                if (DistanceChemin(x, z) < 5.4f) continue;
                if (Mathf.Abs(x - AxeGorge(z)) < 6f) continue;
                if (!OutilsPoseT2.HorsExclusions(x, z, exclusions)) continue;
                if (OutilsPoseT2.DistanceMin(x, z, pris) < 1.4f) continue;
                if (OutilsPoseT2.DistanceMin(x, z, prisFougeres) < 2.6f) continue;
                prisFougeres.Add(new Vector2(x, z));
                NatureVolumetriqueP1.PoserFougereCC0(groupe.transform,
                    "Fougère corniche CC0 fern_02",
                    AuSol(x, z, 0.03f), OutilsPoseT2.Alea(rng, 1.2f, 1.9f),
                    OutilsPoseT2.Alea(rng, 0f, 360f));
                poses++; Compter(compteurs, "fougères CC0");
            }
            // Rochers mousse : bordures de gorge, sommet, limites.
            var matRocher = PaletteT2.MateriauImage("T2_RocherMousse",
                PaletteT2.Charger(
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_diff_2k.jpg"),
                new Color(0.74f, 0.82f, 0.72f), false);
            var positions = new[]
            {
                new Vector3(14f, 12f, 2.6f), new Vector3(31f, 12f, 3.0f),
                new Vector3(13f, -18f, 2.4f), new Vector3(30f, -20f, 2.8f),
                new Vector3(-48f, 30f, 3.2f), new Vector3(-50f, -30f, 2.8f),
                new Vector3(56f, 30f, 3.4f), new Vector3(58f, 36f, 2.6f),
                new Vector3(54f, -32f, 3.0f), new Vector3(-6f, 38f, 2.6f),
                new Vector3(36f, 38f, 2.8f), new Vector3(-24f, -38f, 2.6f),
            };
            foreach (var p in positions)
            {
                OutilsPoseT1.ModeleExistant(groupe.transform,
                    "Rocher mousse PolyHaven (limite naturelle)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                    AuSol(p.x, p.y, p.z * 0.18f), p.z,
                    OutilsPoseT2.Alea(rng, 0f, 360f), matRocher);
                Compter(compteurs, "rochers limites");
            }
        }

        static void Compter(Dictionary<string, int> c, string nom)
        { c[nom] = c.ContainsKey(nom) ? c[nom] + 1 : 1; }
    }
}
