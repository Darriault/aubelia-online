// Aubelia Online — T2 Monde, forêt et rivière (2026-12-15, local seulement).
//
// Scène séparée Assets/Scenes/PortComplet/T2Foret.unity, entrée ouest depuis
// le portail forêt des Abords T1, retours Abords/ville (raccourci sud-ouest),
// sorties Falaises (gate quête araignee_canopees), Crypte (gate clé de
// brume, grotte derrière la cascade), élémentaire sud-est (gate glace, T4).
// Géographie Godot forest.gd : rivière à l'est détournable par la vanne
// (lit asséché praticable, cristal révélé, rocher de grotte déplacé),
// pont de bois sur le chemin principal, gué de pierres au sud, cascade
// nord-est, camp ruiné rive est, clairières de combat dégagées (centre
// libre, décor en bordures, règle RO3), chemins larges organiques.
// Visuel : images/textures/modèles EXISTANTS seulement (arbres/buissons
// 3D CC0 Quaternius via NatureP1, feuilles olive, fougères CC0 fern_02,
// sols nuit2 images générées étalonnées (herbe olive fine, terre battue,
// cascade alpha organique), rochers/tonneaux/caisses PolyHaven CC0).
// Semis en bosquets de lisière
// (audit tournée nuit P1-6) : semences espacées en bordures, arbres
// groupés autour, sous-bois près des troncs ; clairières/chemins/rivière
// exclus en dur, comptes inchangés (95 arbres, 42 buissons/souches).
// Physique : terrain + colliders partout, ZoneSurface eau profonde +
// courant, gué eau peu profonde, vanne runtime VanneRiviereT2.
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
    public static class ConstruireForetT2
    {
        public const string NomRacine = "T2 — Forêt et rivière (niveaux 8-20)";
        const float Largeur = 130f, Profondeur = 90f, HauteurMax = 16f;
        public const float NiveauEau = 0.32f;

        // Axe du chemin principal (ouest -> pont -> camp -> Falaises).
        static readonly Vector2[] CheminPrincipal =
        {
            new Vector2(-65f, 0f), new Vector2(-38f, 6f), new Vector2(-12f, 2f),
            new Vector2(12f, 6f), new Vector2(24f, 8f), new Vector2(42f, 8f),
            new Vector2(52f, 10f), new Vector2(65f, 12f),
        };
        // Clairères de combat dégagées (centre, rayon) : aucun décor dedans.
        static readonly Vector3[] Clairieres =
        {
            new Vector3(-38f, 16f, 12f), new Vector3(-24f, 30f, 9f),
            new Vector3(0f, 28f, 11f), new Vector3(-8f, -18f, 12f),
            new Vector3(-34f, -26f, 10f), new Vector3(48f, -18f, 11f),
            new Vector3(52f, 26f, 9f),
        };

        public static float AxeRiviere(float z)
        { return 33f + 3.5f * Mathf.Sin(z * 0.045f); }

        static float DistanceChemin(float x, float z)
        {
            float d = float.MaxValue;
            for (int i = 0; i < CheminPrincipal.Length - 1; i++)
                d = Mathf.Min(d, DistanceSegment(x, z,
                    CheminPrincipal[i], CheminPrincipal[i + 1]));
            // Branches : vanne/cascade (rive ouest puis est), raccourci SW,
            // gué, sortie élémentaire SE.
            // Sentier vanne 2026-12-17 : jusqu'a la plateforme ouest de
            // l'ecluse integree (29,6/28,4), plus l'ancienne porte (24,26).
            d = Mathf.Min(d, DistanceSegment(x, z, new Vector2(12f, 6f), new Vector2(20f, 17f)));
            d = Mathf.Min(d, DistanceSegment(x, z, new Vector2(20f, 17f), new Vector2(28.6f, 27.6f)));
            d = Mathf.Min(d, DistanceSegment(x, z, new Vector2(42f, 8f), new Vector2(44f, 34f)));
            d = Mathf.Min(d, DistanceSegment(x, z, new Vector2(-12f, 2f), new Vector2(-54f, -38f)));
            d = Mathf.Min(d, DistanceSegment(x, z, new Vector2(12f, -10f), new Vector2(48f, -16f)));
            d = Mathf.Min(d, DistanceSegment(x, z, new Vector2(48f, -16f), new Vector2(60f, -34f)));
            return d;
        }

        static float DistanceSegment(float x, float z, Vector2 a, Vector2 b)
        {
            Vector2 p = new Vector2(x, z), ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        // Relief analytique : terrain et placements lisent la même fonction.
        public static float HauteurLocale(float x, float z)
        {
            float h = 1.0f
                + Mathf.PerlinNoise(x * 0.03f + 71f, z * 0.03f + 43f) * 1.15f
                + Mathf.PerlinNoise(x * 0.11f + 9f, z * 0.11f) * 0.3f;
            // Clairères presque plates (combat/kite lisible caméra basse).
            foreach (var c in Clairieres)
            {
                float d = Vector2.Distance(new Vector2(x, z), new Vector2(c.x, c.y));
                h = Mathf.Lerp(1.05f, h, OutilsPoseT2.Lisse(c.z * 0.75f, c.z + 7f, d));
            }
            // Couloir des chemins aplani.
            float dChemin = DistanceChemin(x, z);
            h = Mathf.Lerp(1.0f, h, OutilsPoseT2.Lisse(3.4f, 9f, dChemin));
            // Massif de la cascade au nord-est (mur derrière la chute/grotte).
            float massif = OutilsPoseT2.Lisse(35f, 44f, z)
                         * OutilsPoseT2.Lisse(14f, 24f, x);
            h += massif * 7.5f;
            // Limites naturelles : collines relevées sur les bords, couloirs
            // d'entrée/sorties et sortie de rivière au sud exemptés.
            float bord = Mathf.Max(
                OutilsPoseT2.Lisse(54f, 64f, Mathf.Abs(x)),
                OutilsPoseT2.Lisse(36f, 44f, Mathf.Abs(z)));
            float couloir = Mathf.Min(
                Vector2.Distance(new Vector2(x, z), new Vector2(-65f, 0f)),
                Mathf.Min(
                Vector2.Distance(new Vector2(x, z), new Vector2(65f, 12f)),
                Mathf.Min(
                Vector2.Distance(new Vector2(x, z), new Vector2(-54f, -38f)),
                Mathf.Min(
                Vector2.Distance(new Vector2(x, z), new Vector2(60f, -34f)),
                Mathf.Abs(x - AxeRiviere(z))))));
            h += bord * OutilsPoseT2.Lisse(6f, 15f, couloir) * 4.8f;
            // Lit de rivière carvé (gué relevé au sud, bassin cascade nord).
            float dRiviere = Mathf.Abs(x - AxeRiviere(z));
            float gue = Mathf.Exp(-Mathf.Pow((z + 14f) / 4.5f, 2f));
            float lit = Mathf.Lerp(-0.95f, 0.02f, gue);
            if (z > 28f) lit = Mathf.Lerp(lit, 0.1f, OutilsPoseT2.Lisse(28f, 34f, z));
            h = Mathf.Lerp(lit, h, OutilsPoseT2.Lisse(3.1f, 7.6f, dRiviere));
            return Mathf.Clamp(h, -1.1f, HauteurMax - 0.3f);
        }

        static Vector3 AuSol(float x, float z, float enfoncement = 0f)
        { return new Vector3(x, HauteurLocale(x, z) - enfoncement, z); }

        [MenuItem("Aubelia/T2/1. Construire la forêt (scène séparée T2Foret)")]
        public static void MenuConstruire()
        {
            if (!OutilsPoseT1.GardeRebuildScene(DonneesAncragesT2.SceneForet)) return;
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConstruireContenu();
            System.IO.Directory.CreateDirectory(
                System.IO.Path.GetDirectoryName(DonneesAncragesT2.SceneForet));
            EditorSceneManager.SaveScene(scene, DonneesAncragesT2.SceneForet);
            AssetDatabase.SaveAssets();
            Debug.Log("[T2] Forêt sauvée : " + DonneesAncragesT2.SceneForet +
                      " — juger en Play caméra basse : chemins larges, clairières " +
                      "dégagées, rivière/pont/gué, cascade, olive désaturée.");
        }

        /// <summary>Construit dans la scène courante, racine remplacée
        /// (idempotent, scène non sauvegardée par cette méthode).</summary>
        public static GameObject ConstruireContenu()
        {
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacine);
            Transform parent = racine.transform;
            var rng = new System.Random(20261215);
            var compteurs = new Dictionary<string, int>();

            // --- Sols nuit2 : images générées étalonnées (herbe olive
            // fine, terre battue gris-brun), roche existante recolorée
            // olive. Fini trèfle saturé / herbe peinte lime / sable pâle.
            // Iter4 : herbe a plaques tonales (image composee depuis
            // herbe_olive_fine + melange terre/herbe reference), tuile
            // 14 m ; le sous-bois meme image a 8,5 m casse la repetition.
            // Iter5 : herbe assombrie/plaques amplifiees en image
            // (claire/plate en Play iter4). Falaises garde l'iter4.
            var texHerbe = PaletteT2.ChargerSol("herbe_iter15_base.png");
            var texSousBois = PaletteT2.ChargerSol("herbe_iter15_sousbois.png");
            var texTerre = PaletteT2.ChargerSol("terre_battue.png");
            var normaleChemin = PaletteT2.Charger(
                PaletteT2.TexturesRealistes + "Materiaux/chemin_terre_Normal.png");
            var texRoche = PaletteT2.TextureOlive(
                PaletteT2.TexturesRealistes + "Materiaux/roche_mousse.png",
                "roche_mousse_olive");
            var normaleRoche = PaletteT2.Charger(
                PaletteT2.TexturesRealistes + "Materiaux/roche_mousse_Normal.png");

            OutilsPoseT2.ConstruireTerrain(parent,
                "Sol forêt — terrain herbe olive, lit de rivière carvé",
                Largeur, Profondeur, HauteurMax, HauteurLocale, Splat,
                new[]
                {
                    // Herbe sans normale (avant : normale cailloux du
                    // chemin sur l'herbe = grain bruyant en gros plan).
                    // Polish maps 2026-12-16 : tuiles resserrées
                    // (6,4/3,8 -> 4,8/3,0 m). L'image herbe est fine
                    // en zoom mais lue plate/unie en Play iter18 :
                    // à 6,4 m le détail se perd dans le mip, le sol
                    // devient une plaque. Même image, pose seulement.
                    PaletteT2.CoucheTerrain("T2_foret_herbe_olive", texHerbe,
                        null, 4.8f, PaletteT2.TeinteHerbe, 0f),
                    PaletteT2.CoucheTerrain("T2_foret_sous_bois", texSousBois,
                        null, 3.0f, PaletteT2.TeinteSousBois, 0f),
                    PaletteT2.CoucheTerrain("T2_foret_berge_boue", texTerre,
                        normaleChemin, 5f, PaletteT2.TeinteBerge, 0.35f),
                    PaletteT2.CoucheTerrain("T2_foret_roche_mousse", texRoche,
                        normaleRoche, 7f, PaletteT2.TeinteRocheBrume),
                    // Terre des chemins dans le splat : halo qui fond le
                    // bord dur du ruban dans l'herbe (transition douce).
                    PaletteT2.CoucheTerrain("T2_foret_terre_chemins", texTerre,
                        normaleChemin, 5f, PaletteT2.TeinteCheminBord, 0.35f),
                },
                "TerrainForetT2", "T2_terrain_foret");

            // Iter4 : un seul ruban a bord alpha fondu (fini le double
            // ruban opaque + jitter = zigzag). Le halo splat dessous
            // garde TeinteCheminBord.
            var matChemin = PaletteT2.MateriauCheminFondu("T2_CheminTerre");
            var matPierre = PaletteT2.MateriauPbr("T2_MurPierre", "mur_pierre",
                "Materiaux/", PaletteT2.TeintePaves, false, Vector2.one);
            var matPlanches = PaletteT2.MateriauPbr("T2_PlanchesChene", "planches_chene",
                "Materiaux/", PaletteT2.TeinteBoisPont, false, Vector2.one);
            var matBoisSombre = PaletteT2.MateriauPbr("T2_BoisSombre", "planches_chene",
                "Materiaux/", new Color(0.45f, 0.38f, 0.32f), false, Vector2.one);

            PoserChemins(parent, matChemin);
            var eau = PoserRiviere(parent, rng, compteurs);
            PoserPontEtGue(parent, matPlanches, matBoisSombre, matPierre, rng, compteurs);
            var cascade = PoserCascadeEtGrotte(parent, matPierre, matBoisSombre, rng, compteurs);
            PoserCampRuine(parent, matPierre, matPlanches, matBoisSombre, rng, compteurs);
            PoserVegetation(parent, rng, compteurs);
            PoserPortails(parent, matPierre, matPlanches);
            PoserHorizonFalaises(parent, matChemin, matPierre,
                rng, compteurs);
            PoserHorizonNord(parent, rng, compteurs);
            PoserVanne(parent, matPierre, matPlanches, matBoisSombre,
                eau, cascade, compteurs);

            // Physique de l'eau : profonde + courant sud, gué peu profond.
            var zoneEau = OutilsPoseT2.ZonePhysique(parent,
                "Zone rivière — eau profonde + courant (physique)",
                TypeSurface.EauProfonde, new Vector3(33f, 0.4f, -4f),
                new Vector3(13f, 3f, 82f), NiveauEau, new Vector3(0f, 0f, -1.1f));
            OutilsPoseT2.ZonePhysique(parent,
                "Zone gué — eau peu profonde praticable (physique)",
                TypeSurface.EauPeuProfonde, new Vector3(AxeRiviere(-14f), 0.3f, -14f),
                new Vector3(12f, 2.4f, 8f), NiveauEau);
            var vanne = parent.GetComponentInChildren<VanneRiviereT2>();
            if (vanne != null) vanne.zoneEau = zoneEau;

            // Ancrages spawn/PNJ/monstres/boss/portails/POI quêtes.
            var ancrages = new GameObject("Ancrages forêt T2");
            ancrages.transform.SetParent(parent, false);
            foreach (var a in DonneesAncragesT2.Foret)
                OutilsPoseT2.PoserAncrage(ancrages.transform, a,
                    HauteurLocale(a.Position.x, a.Position.z));

            OutilsPoseT2.SoleilEtAmbiance(parent, "foret", false,
                new Color(0.72f, 0.78f, 0.78f), 0.0045f, MeteoZoneT2.Clair);
            PaletteT2.AdoucirOmbres(parent); // fini les blob noires
            OutilsPoseT2.CameraValidation(parent, new Vector3(-46f, 9f, -16f), 72f);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            var bilan = new List<string>();
            foreach (var kv in compteurs) bilan.Add(kv.Key + " x" + kv.Value);
            Debug.Log("[T2] Forêt construite : " + string.Join(", ", bilan.ToArray()) +
                      ", " + DonneesAncragesT2.Foret.Length + " ancrages. " +
                      "Clairières dégagées, packs espacés, vanne détournable.");
            return racine;
        }

        static void Splat(float x, float z, float[] poids)
        {
            float dRiviere = Mathf.Abs(x - AxeRiviere(z));
            // Berge iter4 : bande mouillée plus large/forte, lisible
            // entre l'eau (demi-largeur ~4,6 m, alpha fondu) et
            // l'herbe. Avant : eau posée directement sur l'herbe.
            float berge = 1f - OutilsPoseT2.Lisse(4.0f, 9.2f, dRiviere);
            float pente = Mathf.Abs(HauteurLocale(x + 1.4f, z)
                                  - HauteurLocale(x - 1.4f, z)) / 2.8f
                        + Mathf.Abs(HauteurLocale(x, z + 1.4f)
                                  - HauteurLocale(x, z - 1.4f)) / 2.8f;
            float roche = OutilsPoseT2.Lisse(0.55f, 1.1f, pente)
                        + OutilsPoseT2.Lisse(36f, 43f, z) * OutilsPoseT2.Lisse(14f, 24f, x);
            // Iter7 herbe variation : bruit multi-octave a deformation
            // de domaine (courbes organiques, fini plaques 15-35 m),
            // poids sous-bois resserre, lisiere sombre hors halo chemin,
            // halo deux pentes a bord ondule. Aucun decor au centre.
            float wx = (Mathf.PerlinNoise(x * 0.016f + 131.7f, z * 0.016f + 57.3f) - 0.5f) * 12f;
            float wz = (Mathf.PerlinNoise(x * 0.016f + 74.1f, z * 0.016f + 189.9f) - 0.5f) * 12f;
            float xw = x + wx, zw = z + wz;
            // Iter12 : grandes plaques uniformes en Play iter11 =
            // octave 0,045 dominante + contraste sous-bois large.
            // Poids deplaces vers les octaves fines (features
            // ~4-9 m), contraste resserre ; images herbe iter12
            // a grandes masses tonales aplanies en image.
            // Iter15 : zones tonales larges encore visibles points
            // 02/03 iter14 = octave 0,045 (features ~22 m) + contraste
            // sous-bois. Octave basse quasi retiree, poids sur les
            // octaves fines (features 2-6 m), contraste resserre ;
            // images herbe iter15 a masses tonales aplanies (-32 %).
            float n = (0.08f * Mathf.PerlinNoise(xw * 0.045f + 55f, zw * 0.045f + 93.5f)
                     + 0.30f * Mathf.PerlinNoise(xw * 0.130f + 126.5f, zw * 0.130f + 55f)
                     + 0.36f * Mathf.PerlinNoise(xw * 0.260f + 210.4f, zw * 0.260f + 147.2f)
                     + 0.26f * Mathf.PerlinNoise(xw * 0.520f + 33.8f, zw * 0.520f + 260.1f));
            // Polish maps 2026-12-16 : amplitude sous-bois élargie
            // (0,34-0,51 -> 0,28-0,54, octaves fines 2-6 m seulement)
            // pour casser l'uniformité des clairières sans revenir
            // aux grandes plaques tonales des iter11-14.
            float sousBois = 0.28f + 0.26f * OutilsPoseT2.Lisse(0.40f, 0.60f, n);
            float dChemin = DistanceChemin(x, z);
            float lisiere = OutilsPoseT2.Lisse(3.9f, 5.0f, dChemin)
                          * (1f - OutilsPoseT2.Lisse(6.4f, 8.2f, dChemin));
            sousBois = Mathf.Min(0.62f, sousBois + 0.08f * lisiere);
            float dEff = dChemin
                + (Mathf.PerlinNoise(x * 0.14f + 311.3f, z * 0.14f + 197.6f) - 0.5f) * 1.7f
                + (Mathf.PerlinNoise(x * 0.33f + 88.2f, z * 0.33f + 402.7f) - 0.5f) * 0.7f;
            float terreChemin;
            // Iter16 : halo resserre (point 02 iter15 : grande zone
            // brune uniforme sous le chemin, halo jusqu'a 8 m).
            if (dEff <= 2.7f) terreChemin = 0.95f;
            else if (dEff <= 3.9f) terreChemin = Mathf.Lerp(0.95f, 0.26f,
                                               OutilsPoseT2.Lisse(2.7f, 3.9f, dEff));
            else terreChemin = 0.26f * (1f - OutilsPoseT2.Lisse(3.9f, 5.6f, dEff));
            poids[0] = 1f;                 // herbe olive fine
            poids[1] = sousBois;           // sous-bois plus sombre
            poids[2] = berge * 3.1f;       // berges terre mouillée (lit lisible)
            poids[3] = roche * 1.8f;       // roche mousse (massif, pentes)
            poids[4] = terreChemin;        // fondu chemins -> herbe
        }

        static void PoserChemins(Transform parent, Material matChemin)
        {
            // Principal ouest -> pont (rive ouest), puis camp -> Falaises.
            OutilsPoseT2.CheminLarge(parent, "Chemin entrée ouest -> clairière",
                new Vector2(-65f, 0f), new Vector2(-50f, 4f), new Vector2(-38f, 6f),
                5.6f, matChemin, HauteurLocale, 1f);
            OutilsPoseT2.CheminLarge(parent, "Chemin clairière -> centre",
                new Vector2(-38f, 6f), new Vector2(-25f, 5f), new Vector2(-12f, 2f),
                5.6f, matChemin, HauteurLocale, 2f);
            OutilsPoseT2.CheminLarge(parent, "Chemin centre -> pont",
                new Vector2(-12f, 2f), new Vector2(2f, 5f), new Vector2(24f, 8f),
                5.6f, matChemin, HauteurLocale, 3f);
            OutilsPoseT2.CheminLarge(parent, "Chemin pont -> camp ruiné",
                new Vector2(42f, 8f), new Vector2(47f, 9f), new Vector2(52f, 10f),
                5.2f, matChemin, HauteurLocale, 4f);
            OutilsPoseT2.CheminLarge(parent, "Chemin camp -> Falaises",
                new Vector2(52f, 10f), new Vector2(58f, 11f), new Vector2(65f, 12f),
                5.2f, matChemin, HauteurLocale, 5f);
            // Branches larges (jamais de couloir coincé).
            // 2026-12-17 : le sentier aboutit a la plateforme pierre rive
            // ouest de l'ecluse (volant), au pied du pilier ouest.
            OutilsPoseT2.CheminLarge(parent, "Sentier vanne (rive ouest)",
                new Vector2(12f, 6f), new Vector2(20f, 17f), new Vector2(28.6f, 27.6f),
                4.6f, matChemin, HauteurLocale, 6f);
            OutilsPoseT2.CheminLarge(parent, "Sentier cascade/grotte (rive est)",
                new Vector2(42f, 8f), new Vector2(44f, 21f), new Vector2(44f, 34f),
                4.6f, matChemin, HauteurLocale, 7f);
            OutilsPoseT2.CheminLarge(parent, "Raccourci secret vers la ville",
                new Vector2(-12f, 2f), new Vector2(-34f, -20f), new Vector2(-54f, -38f),
                4.4f, matChemin, HauteurLocale, 8f);
            OutilsPoseT2.CheminLarge(parent, "Sentier du gué (rive ouest)",
                new Vector2(12f, -10f), new Vector2(20f, -13f),
                new Vector2(AxeRiviere(-14f) - 4f, -14f),
                4.6f, matChemin, HauteurLocale, 9f);
            OutilsPoseT2.CheminLarge(parent, "Sentier gué -> berge est -> élémentaire",
                new Vector2(AxeRiviere(-14f) + 4f, -14f), new Vector2(48f, -16f),
                new Vector2(60f, -34f),
                4.6f, matChemin, HauteurLocale, 10f);
        }

        // Eau iter4 : mesh CONTINU suivant AxeRiviere (échantillon
        // 1,35 m), largeur quasi constante à respiration lente.
        // Avant : 5 rubans Chemin droits (cordes de 18 m décalées de
        // l'axe carvé) avec respire ±36 % + jitter de bord = dents de
        // scie turquoise posées sur l'herbe (foret 05/06/07 iter3).
        // Le fondu de rive est dans l'alpha de l'image
        // eau_riviere_fondu (U = travers), la berge mouillée du splat
        // fait la transition. Aucun collider (comme avant) : physique
        // ZoneSurface + vanne inchangées, groupe baissé par la vanne.
        static Transform PoserRiviere(Transform parent, System.Random rng,
                                      Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Rivière (eau, niveau vanne)");
            groupe.transform.SetParent(parent, false);
            var matEau = PaletteT2.MateriauEauRiviere("T2_EauRiviere");
            float[] colonnes = { -1f, -0.88f, -0.72f, -0.5f, -0.28f, 0f, 0.28f, 0.5f, 0.72f, 0.88f, 1f };
            var rangeesEau = new List<float[]>(); // z, centreX, centreZ, coteX, coteZ, demiO, demiE, distance
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            float distance = 0f;
            Vector2 precedent = Vector2.zero;
            int rangee = 0;
            for (float z = 37.5f; z >= -46f; z -= 0.9f, rangee++)
            {
                float axe = AxeRiviere(z);
                // Tangente de l'axe (dérivée du sinus), côté perpendiculaire.
                float pente = 3.5f * 0.045f * Mathf.Cos(z * 0.045f);
                Vector2 cote = new Vector2(1f, -pente).normalized;
                // Iter5 (ruban droit iter4) : centre visuel qui serpente
                // lentement et berges asymetriques (periodes 90-130 m,
                // jamais de dent). AxeRiviere, lit carve, zones
                // physiques et vanne INTACTS : seul le mesh d'eau bouge,
                // ses bords alpha restent dans la pente du lit.
                // Iter6 : periodes 90-130 m iter5 invisibles a l'ecran
                // (bande droite sombre en Play 05/06/07). Periodes
                // 60/30 m + berges asymetriques +-19 % : le meandre se
                // lit dans le cadre. Simulation : bord max 5,89 m de
                // l'axe (iter5 : 6,41 m), toujours dans le lit carve,
                // alpha de rive fondu sur berge mouillee. Physique,
                // AxeRiviere, vanne intacts.
                // Iter7 courbes : periode 44 m, zeros exacts gue/pont,
                // asymetrie anti-phase des demi-largeurs (bords serpentent
                // plus que centre), bord max simule 5,84 m dans lit carve.
                float theta = (z + 14f) * 0.1428f;
                float decal = (1.10f * Mathf.Sin(theta) + 0.36f * Mathf.Sin(2f * theta))
                            * (1f - 0.70f * OutilsPoseT2.Lisse(24f, 33f, z));
                float sgn = (float)System.Math.Tanh(decal / 0.75f);
                float baseDemi = 3.86f * (1f + 0.07f * Mathf.Sin(theta - 1.1f))
                               + 0.50f * OutilsPoseT2.Lisse(28f, 36f, z);
                float demiOuest = baseDemi * (1f - 0.17f * sgn);
                float demiEst = baseDemi * (1f + 0.17f * sgn);
                Vector2 centre = new Vector2(axe, z) + cote * decal;
                if (rangee > 0) distance += Vector2.Distance(centre, precedent);
                precedent = centre;
                rangeesEau.Add(new[] { z, centre.x, centre.y, cote.x, cote.y, demiOuest, demiEst, distance });
                foreach (float f in colonnes)
                {
                    Vector2 q = centre + cote * (f * (f < 0f ? demiOuest : demiEst));
                    sommets.Add(new Vector3(q.x, NiveauEau, q.y));
                    uvs.Add(new Vector2(f * 0.5f + 0.5f, distance / 5.5f));
                }
                if (rangee > 0)
                {
                    int a = (rangee - 1) * colonnes.Length;
                    int b = rangee * colonnes.Length;
                    for (int c = 0; c < colonnes.Length - 1; c++)
                        triangles.AddRange(new[]
                            { a + c, a + c + 1, b + c, a + c + 1, b + c + 1, b + c });
                }
            }
            MeshPose(groupe.transform, "Eau rivière (mesh continu, fondu image)",
                sommets, uvs, triangles, matEau,
                OutilsPoseT1.TriEauGlaceMarais, Vector3.up);
            Compter(compteurs, "rivière");
            // Iter10 : jupes de berge RETIREES. Diagnostic mesure :
            // jupe monde = terrain analytique -0,02 m, elle grazait le
            // mesh heightmap et leur courbe d'intersection dessinait
            // la ligne sombre fine parallele a la riviere (points
            // 05/07 iter8-9, identique malgre raccourcissement).
            // Le splat berge mouillee + lit carve donnent deja la
            // bande de rive et le volume, sans ligne d'intersection.
            // Iter7 ecume de rive : rubans courbes hors gue/pont/bassin.
            var matEcumeRive = PaletteT2.MateriauEcumeRive("T2_EcumeRiveIter7");
            foreach (float signe in new[] { -1f, 1f })
            foreach (var troncon in new[] { new Vector2(-46f, -19.5f), new Vector2(-8.5f, 3f), new Vector2(13f, 30f) })
            {
                var sv = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>(); int rr = 0;
                foreach (var rg in rangeesEau)
                {
                    if (rg[0] < troncon.x || rg[0] > troncon.y) continue;
                    float demi = signe < 0f ? rg[5] : rg[6];
                    float phase = signe < 0f ? 0f : 2.7f;
                    float centreEcume = signe * (0.74f + 0.07f * Mathf.Sin(rg[0] * 0.62f + phase)) * demi;
                    float largeur = 0.55f * (0.8f + 0.35f * Mathf.Sin(rg[0] * 0.45f + phase * 1.7f));
                    float effile = Mathf.Min(1f, Mathf.Min(rg[0] - troncon.x, troncon.y - rg[0]) / 1.2f);
                    largeur *= 0.15f + 0.85f * effile;
                    foreach (float u in new[] { 0f, 0.5f, 1f })
                    {
                        float lat = centreEcume + (u - 0.5f) * largeur;
                        sv.Add(new Vector3(rg[1] + rg[3] * lat, NiveauEau + 0.025f, rg[2] + rg[4] * lat));
                        uv.Add(new Vector2(u, rg[7] / 7.5f));
                    }
                    if (rr > 0) { int aa = (rr - 1) * 3, bb = rr * 3;
                        for (int c = 0; c < 2; c++) tr.AddRange(new[] { aa + c, aa + c + 1, bb + c, aa + c + 1, bb + c + 1, bb + c }); }
                    rr++;
                }
                if (rr > 1) { MeshPose(groupe.transform, "Ecume rive courbe (image iter7)", sv, uv, tr, matEcumeRive, OutilsPoseT1.TriBrumeToiles, Vector3.up); Compter(compteurs, "ecume rive"); }
            }

            // Rochers de berge épars (modèle PolyHaven existant) : ils
            // cassent la ligne de rive. Hors gué (z -19..-9), hors
            // pont (z 3..13), hors sentier cascade/conservateur
            // (rive est z > 13, couloir rivière/sentier trop étroit
            // au nord : un rocher y toucherait le bord du sentier) :
            // gué et chemins restent libres.
            var matRocher = PaletteT2.MateriauImage("T2_RocherMousse",
                PaletteT2.Charger(
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_diff_2k.jpg"),
                new Color(0.78f, 0.84f, 0.68f), false);
            foreach (var bord in new[]
            {
                new Vector2(-1f, 26f), new Vector2(-1f, 21f),
                new Vector2(-1f, 17f), new Vector2(-1f, -40f),
                new Vector2(1f, -34f),
                new Vector2(-1f, -2f), new Vector2(-1f, -24f),
                new Vector2(-1f, -33f),
                new Vector2(1f, 2f), new Vector2(1f, -6f),
                new Vector2(1f, -28f), new Vector2(1f, -38f),
            })
            {
                float x = AxeRiviere(bord.y) + bord.x * 5.5f;
                OutilsPoseT1.ModeleExistant(parent, "Rocher de berge (PolyHaven)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                    AuSol(x, bord.y, 0.35f),
                    OutilsPoseT2.Alea(rng, 0.9f, 1.5f),
                    OutilsPoseT2.Alea(rng, 0f, 360f), matRocher);
                Compter(compteurs, "rochers de berge");
            }
            // Cristal ancien du lit asséché (révélé par la vanne).
            var matCristal = PaletteT2.MateriauImage("T2_CristalBrume",
                PaletteT2.Charger(
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_diff_2k.jpg"),
                PaletteT2.TeinteCristal, false);
            var cristal = OutilsPoseT1.ModeleExistant(parent,
                "Cristal ancien du lit asséché (rocher PolyHaven teinté cristal)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                AuSol(AxeRiviere(-24f), -24f, 0.3f), 1.6f, 40f, matCristal);
            if (cristal != null) cristal.SetActive(false); // sous l'eau au départ
            Compter(compteurs, "cristal lit (caché)");
            return groupe.transform;
        }

        // Support de pose mesh (intégration seulement, aucun dessin) :
        // sommets/UV fournis par l'appelant, normales fixes ou
        // recalculées si normaleFixe == zero. Pas de collider, pas de
        // fusion statique (la vanne déplace ces groupes).
        static GameObject MeshPose(Transform parent, string nom,
            List<Vector3> sommets, List<Vector2> uvs, List<int> triangles,
            Material materiau, int triTransparent, Vector3 normaleFixe)
        {
            var mesh = new Mesh { name = nom };
            mesh.SetVertices(sommets);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            if (normaleFixe.sqrMagnitude > 0.5f)
            {
                var normales = new Vector3[sommets.Count];
                for (int i = 0; i < normales.Length; i++)
                    normales[i] = normaleFixe;
                mesh.SetNormals(normales);
            }
            else mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rendu = go.AddComponent<MeshRenderer>();
            rendu.sharedMaterial = materiau;
            rendu.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            rendu.receiveShadows = true;
            rendu.sortingOrder = triTransparent;
            return go;
        }

        static void PoserPontEtGue(Transform parent, Material matPlanches,
                                   Material matBoisSombre, Material matPierre,
                                   System.Random rng, Dictionary<string, int> compteurs)
        {
            float axePont = AxeRiviere(8f);
            OutilsPoseT2.PontBois(parent, "Pont de bois sur la rivière",
                new Vector3(axePont - 8.5f, 1.3f, 8f),
                new Vector3(axePont + 8.5f, 1.3f, 8f),
                4.6f, matPlanches, matBoisSombre);
            Compter(compteurs, "pont");

            // Gué : pierres plates PolyHaven en travers du lit relevé.
            var matRocher = PaletteT2.MateriauImage("T2_RocherMousse",
                PaletteT2.Charger(
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_diff_2k.jpg"),
                new Color(0.78f, 0.84f, 0.68f), false);
            float axeGue = AxeRiviere(-14f);
            for (int i = 0; i < 6; i++)
            {
                float x = axeGue - 4.5f + i * 1.8f;
                float z = -14f + (i % 2 == 0 ? 0.7f : -0.7f);
                OutilsPoseT1.ModeleExistant(parent, "Pierre plate du gué (PolyHaven)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                    new Vector3(x, 0.02f, z), OutilsPoseT2.Alea(rng, 1.5f, 2.1f),
                    OutilsPoseT2.Alea(rng, 0f, 360f), matRocher);
                Compter(compteurs, "pierres du gué");
            }
            // Rochers de berge (bordures, jamais dans les clairières).
            var positions = new[]
            {
                new Vector3(24f, 16f, 2.4f), new Vector3(43f, 18f, 2.8f),
                new Vector3(25f, -4f, 1.8f), new Vector3(42f, -26f, 2.6f),
                new Vector3(-46f, -12f, 2.2f), new Vector3(-18f, 38f, 2.6f),
                new Vector3(8f, -34f, 2.0f), new Vector3(-52f, 26f, 3.0f),
            };
            foreach (var p in positions)
            {
                OutilsPoseT1.ModeleExistant(parent, "Rocher mousse PolyHaven",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                    AuSol(p.x, p.y, p.z * 0.18f), p.z,
                    OutilsPoseT2.Alea(rng, 0f, 360f), matRocher);
                Compter(compteurs, "rochers");
            }
            // Toiles de l'araignée des canopées : anneau plat au sol de la
            // clairière (support télégraphe, texture chemin teintée pâle).
            var matToile = PaletteT2.MateriauTransparent("T2_ToilesAraignee",
                PaletteT2.Charger(PaletteT2.TexturesRealistes + "Materiaux/chemin_terre.png"),
                new Color(0.88f, 0.88f, 0.84f, 0.35f), 0.15f, new Vector2(3f, 3f));
            OutilsPoseT1.FonctionHauteur sol = (x, z) => HauteurLocale(x, z);
            OutilsPoseT1.Anneau(parent, "Toiles araignée des canopées (anneau au sol)",
                new Vector2(0f, 28f), 3.2f, 8.5f, matToile, 3f, 0.04f, sol,
                OutilsPoseT1.TriBrumeToiles);
            Compter(compteurs, "toiles boss");
        }

        // Retourne (rideau cascade, rocher grotte) pour la vanne.
        static GameObject[] PoserCascadeEtGrotte(Transform parent, Material matPierre,
                                                 Material matBoisSombre,
                                                 System.Random rng,
                                                 Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Cascade + grotte (nord-est)");
            groupe.transform.SetParent(parent, false);
            float axe = AxeRiviere(34f);

            // Chute iter4 : UNE feuille courbée (bombée vers le bassin,
            // haut reculé dans la lèvre rocheuse, bas avancé) + deux
            // bandes latérales angulées recadrées dans la même image.
            // Avant : 2 quads plats parallèles décalés = double bord
            // vertical droit, rideau blanc détaché, haut dans le vide
            // (foret 09 iter3). Image étalonnée/érodée en image
            // (cascade_chute.png iter4). Tout est enfant de `rideau` :
            // la vanne masque chute + bandes + écume d'un coup.
            var rideau = new GameObject("Cascade — chute iter17 (courants unifies, fondu lateral)");
            rideau.transform.SetParent(groupe.transform, false);
            // Iter10 : erosion alpha forte en image + geometrie
            // rivulets. Cause iter9 mesuree : alpha arriere plein
            // (64,7 % @cutoff 0,30, union 3 feuilles 100 % centre) =
            // feuille bleu clair. Maintenant : 1 feuille arriere
            // erodee (35,5 % @0,35, rocher visible en fentes) + 6
            // rubans etroits decales profondeur/hauteur/yaw (les
            // feuilles milieu/avant pleines rebouchaient les trous).
            // Tout enfant de rideau : vanne masque l'ensemble.
            // Iter12 : nouvelle image generee (filets larges
            // fusionnes, crete mousseuse irreguliere, alpha depuis
            // luminance : les stries sombres laissent voir le
            // rocher). Avant iter11 : filets fins = glaçons/
            // ficelles, hauts alignes, bande laterale gauche
            // sombre detachee qui gouttait sur le rocher.
            // Iter15 : defauts zoom iter14 = (1) bandes verticales
            // dans les DEUX images (arriere rayee facon glacons),
            // (2) crete blanche plate en haut de chaque ruban +
            // hauts etages 4,90-5,45 = dalles, (3) pied droit
            // coupe derriere le rocher base est. Nouvelles images
            // generees iter15 : ecume tourbillonnante diagonale,
            // aucune bande verticale, aucune crete, bords dissous.
            // Pose : 4 rubans larges recadres en UV differents
            // (plus de repetition), hauts alignes sous la levre
            // rocheuse (une seule levre, comme une vraie chute),
            // pieds avances dans le bassin et plonges sous le
            // niveau d'eau, ecume devant.
            // Polish maps 2026-12-16 : teintes assombries/desaturees
            // (~-0,08, bleu reduit) — defaut restant iter18 "encore un
            // peu feuille bleue claire au haut". Geometrie/alpha
            // iter17-18 intacts (prouves en zoom), recoloration seule.
            var matArriere = PaletteT2.MateriauCascade(
                "T2_CascadeArriereIter17", 0.44f, 0.05f, 0.92f,
                "cascade_arriere_iter17.png",
                new Color(0.73f, 0.81f, 0.85f, 1f), 0.30f);
            var matsRubans = new[]
            {
                PaletteT2.MateriauCascade("T2_CascadeRubanIter17_A", 0.33f,
                    0.02f, 0.58f, "cascade_ruban_iter17.png",
                    new Color(0.78f, 0.85f, 0.88f, 1f), 0.34f, 0f),
                PaletteT2.MateriauCascade("T2_CascadeRubanIter17_B", 0.33f,
                    0.42f, 0.58f, "cascade_ruban_iter17.png",
                    new Color(0.75f, 0.83f, 0.86f, 1f), 0.34f, -0.04f),
                PaletteT2.MateriauCascade("T2_CascadeRubanIter17_C", 0.33f,
                    0.20f, -0.58f, "cascade_ruban_iter17.png",
                    new Color(0.80f, 0.86f, 0.89f, 1f), 0.34f, -0.08f),
                PaletteT2.MateriauCascade("T2_CascadeRubanIter17_D", 0.33f,
                    0.60f, -0.58f, "cascade_ruban_iter17.png",
                    new Color(0.76f, 0.83f, 0.87f, 1f), 0.34f, -0.02f),
            };
            // demiPied, demiLevre, xOff, yPied, yLevre, zPied, zLevre,
            // bulge, yawDeg, indexMateriau (-1 = arriere)
            var couches = new[]
            {
                new float[] { 3.85f, 3.15f, 0f, -0.05f, 5.80f, 35.15f, 36.95f, 0.65f, 0f, -1f },
                new float[] { 1.18f, 1.02f, -2.55f, 0.02f, 5.62f, 34.05f, 35.55f, 0.90f, -4f, 0f },
                new float[] { 1.25f, 1.08f, -0.88f, -0.02f, 5.70f, 33.90f, 35.45f, 1.02f, 3f, 1f },
                new float[] { 1.20f, 1.04f, 0.85f, 0.04f, 5.66f, 33.95f, 35.50f, 0.95f, -3f, 2f },
                new float[] { 1.15f, 1.00f, 2.55f, 0.00f, 5.60f, 33.80f, 35.40f, 0.88f, 4f, 3f },
            };
            float[] colonnesC = { -1f, -0.75f, -0.5f, -0.25f, 0f, 0.25f, 0.5f, 0.75f, 1f };
            for (int couche = 0; couche < couches.Length; couche++)
            {
                var cp = couches[couche];
                var sommets = new List<Vector3>(); var uvs = new List<Vector2>(); var triangles = new List<int>();
                const int rangees = 9;
                float yawRad = cp[8] * Mathf.Deg2Rad;
                for (int r = 0; r < rangees; r++)
                {
                    float t = r / (float)(rangees - 1);
                    // Iter18 : haut de chute ondule par colonne (plus de bord droit).
                    float y = Mathf.Lerp(cp[3], cp[4], t);
                    float zBase = Mathf.Lerp(cp[5], cp[6], t);
                    float demi = Mathf.Lerp(cp[0], cp[1], t);
                    foreach (float f in colonnesC)
                    {
                        float z = zBase - (1f - f * f) * cp[7] * Mathf.Sin(t * Mathf.PI)
                                  + f * demi * Mathf.Sin(yawRad);
                        float yCol = y + Mathf.Sin(f * 2.7f + couche * 1.9f)
                            * 0.20f * t * t;
                        sommets.Add(new Vector3(
                            axe + cp[2] + f * demi * Mathf.Cos(yawRad), yCol, z));
                        uvs.Add(new Vector2(f * 0.5f + 0.5f, t));
                    }
                    if (r > 0) { int aa = (r - 1) * colonnesC.Length, bb = r * colonnesC.Length;
                        for (int c = 0; c < colonnesC.Length - 1; c++)
                            triangles.AddRange(new[] { aa + c, bb + c, aa + c + 1, aa + c + 1, bb + c, bb + c + 1 }); }
                }
                int idxMat = Mathf.RoundToInt(cp[9]);
                MeshPose(rideau.transform,
                    couche == 0 ? "Cascade arriere iter17"
                                : "Cascade ruban iter17 " + couche,
                    sommets, uvs, triangles,
                    idxMat < 0 ? matArriere : matsRubans[idxMat],
                    OutilsPoseT1.TriPanneauCascade + couche, Vector3.zero);
            }
            // Iter12 : bandes laterales RETIREES. En Play iter11 la
            // bande gauche (x axe-4,35, teinte sombre, detachee de la
            // chute) gouttait seule sur le rocher ; le volume vient
            // de l'arriere elargie + 6 rubans, sans element detache.
            // Ecume dentelle 2 couches + brume pied.
            for (int i = 0; i < 2; i++)
            {
                var ecume = GameObject.CreatePrimitive(PrimitiveType.Quad);
                ecume.name = "Ecume dentelle cascade iter7";
                Object.DestroyImmediate(ecume.GetComponent<Collider>());
                ecume.transform.SetParent(rideau.transform, false);
                ecume.transform.position = i == 0
                    ? new Vector3(axe, NiveauEau + 0.04f, 32.7f)
                    : new Vector3(axe + 0.4f, NiveauEau + 0.07f, 33.55f);
                ecume.transform.rotation = Quaternion.Euler(-90f, i == 0 ? 0f : 180f, 0f);
                ecume.transform.localScale = i == 0 ? new Vector3(6.8f, 4.2f, 1f) : new Vector3(4.2f, 2.6f, 1f);
                var re = ecume.GetComponent<MeshRenderer>();
                re.sharedMaterial = PaletteT2.MateriauEcume(
                    "T2_EcumeDentelleIter7_" + i, "ecume_dentelle.png",
                    i == 0 ? 0.30f : 0.40f, new Color(0.92f, 0.96f, 0.95f, 1f)); // iter14 ecume reequilibree
                re.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                re.sortingOrder = OutilsPoseT1.TriBrumeToiles + i;
            }
            var matBrume = PaletteT2.MateriauBrumeBassin("T2_BrumeBassinIter7");
            foreach (float yaw in new[] { 0f, 55f })
            {
                var brume = GameObject.CreatePrimitive(PrimitiveType.Quad);
                brume.name = "Brume bassin cascade iter7";
                Object.DestroyImmediate(brume.GetComponent<Collider>());
                brume.transform.SetParent(rideau.transform, false);
                brume.transform.position = new Vector3(axe, 1.05f, 34.35f);
                brume.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                brume.transform.localScale = new Vector3(5.6f, 1.9f, 1f);
                var rbr = brume.GetComponent<MeshRenderer>();
                rbr.sharedMaterial = matBrume;
                rbr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rbr.sortingOrder = OutilsPoseT1.TriBrumeToiles + 2;
            }
            // Rochers-cadre PolyHaven iter4 : fond rocheux derrière la
            // chute (plus de haut de chute sur ciel/herbe), base et
            // lèvre grossies, coins bas occlus. Sentier cascade (x~44)
            // et conservateur (42,5/27) restent dégagés.
            var matRocherCascade = PaletteT2.MateriauImage("T2_RocherMousse",
                PaletteT2.Charger(
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_diff_2k.jpg"),
                new Color(0.74f, 0.80f, 0.66f), false);
            foreach (var cadre in new[]
            {
                // x, z, taille, relèvement Y (lèvre/fond posés sur le massif)
                new Vector4(axe, 37.9f, 6.2f, 1.4f),        // fond derrière chute
                new Vector4(axe - 4.3f, 34.2f, 4.0f, 0f),   // base ouest
                new Vector4(axe + 4.7f, 33.1f, 2.8f, 0f),   // base est iter15 degagee du pied droit (sentier x44 libre)
                new Vector4(axe - 3.6f, 36.6f, 3.4f, 2.9f), // lèvre ouest
                new Vector4(axe + 3.7f, 36.7f, 3.7f, 3.1f), // lèvre est
                new Vector4(axe - 4.8f, 32.9f, 1.8f, 0f),   // coin bas ouest
                new Vector4(axe + 4.9f, 33.1f, 1.6f, 0f),   // coin bas est
            })
            {
                OutilsPoseT1.ModeleExistant(groupe.transform,
                    "Rocher-cadre cascade (PolyHaven)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                    AuSol(cadre.x, cadre.y, cadre.z * 0.22f)
                        + Vector3.up * cadre.w,
                    cadre.z, OutilsPoseT2.Alea(rng, 0f, 360f), matRocherCascade);
                Compter(compteurs, "rochers-cadre cascade");
            }
            Compter(compteurs, "cascade");

            // Paroi de grotte : cadre pierre + ouverture sombre douce
            // (jamais noir dur), rocher-contrepoids devant (vanne).
            OutilsPoseT2.Mur(groupe.transform, "Paroi grotte gauche (mur_pierre)",
                AuSol(43.2f, 37f) + Vector3.up * 2.6f,
                new Vector3(2.2f, 5.2f, 2.4f), 0f, matPierre);
            OutilsPoseT2.Mur(groupe.transform, "Paroi grotte droite (mur_pierre)",
                AuSol(50.8f, 37f) + Vector3.up * 2.6f,
                new Vector3(2.2f, 5.2f, 2.4f), 0f, matPierre);
            OutilsPoseT2.Mur(groupe.transform, "Linteau grotte (mur_pierre)",
                AuSol(47f, 37f) + Vector3.up * 5.4f,
                new Vector3(9.6f, 1.4f, 2.4f), 0f, matPierre);
            var matOuverture = PaletteT2.MateriauTeinte("T2_OuvertureGrotte",
                new Color(0.17f, 0.16f, 0.21f), 0.05f);
            var ouverture = OutilsPoseT2.Mur(groupe.transform,
                "Ouverture grotte (sombre doux, portail crypte derrière)",
                AuSol(47f, 37.6f) + Vector3.up * 2.3f,
                new Vector3(5.4f, 4.6f, 0.4f), 0f, matOuverture);
            Object.DestroyImmediate(ouverture.GetComponent<Collider>());
            var matRocher = PaletteT2.MateriauImage("T2_RocherMousse",
                PaletteT2.Charger(
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_diff_2k.jpg"),
                new Color(0.78f, 0.84f, 0.68f), false);
            var rocher = OutilsPoseT1.ModeleExistant(groupe.transform,
                "Rocher-contrepoids de la grotte (déplacé par la vanne)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                AuSol(47f, 35.6f, 0.4f), 4.6f, 25f, matRocher);
            Compter(compteurs, "grotte");
            return new[] { rideau, rocher };
        }

        static void PoserCampRuine(Transform parent, Material matPierre,
                                   Material matPlanches, Material matBoisSombre,
                                   System.Random rng, Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Camp ruiné (rive est)");
            groupe.transform.SetParent(parent, false);
            // Murs ruinés partiels (hauteurs inégales, ouvertures larges).
            OutilsPoseT2.Mur(groupe.transform, "Mur ruiné camp nord",
                AuSol(51f, 15.5f) + Vector3.up * 1.1f,
                new Vector3(9f, 2.2f, 0.7f), 8f, matPierre);
            // Mur est en DEUX segments avec ouverture sur le chemin
            // (nuit2 iteration3, foret 11 catastrophique). Avant : un
            // seul mur de 8 m a (55,5/11) scellait la sortie est du
            // camp — le chemin camp -> Falaises (52,10)->(65,12) le
            // traversait en plein centre (axe a z~10,5 a x=55,5), le
            // spawn_depuis_falaises (58,12) etait coupe du camp, et le
            // joueur a (56,5/11) regard est avait le mur a 1 m dans le
            // dos, sommet a y~2,70 au-dessus du pivot camera torse
            // (y~2,27) : 19 des 21 candidats de degagement CameraRig
            // contactaient le mur a ~0,55 m (libre plancher 0,60 m),
            // le gagnant (-24 deg yaw / +24 deg pitch, direction exacte
            // du journal 22 h 51) ne passait qu'a 1,4 cm du sommet —
            // le moindre enfoncement du pivot (atterrissage apres
            // teleportation) faisait basculer le contact, la distance
            // s'effondrait puis recuperait lentement : cadre plein
            // beige/roc, joueur geant fondu. Ouverture de 4,8 m centree
            // sur l'axe du chemin (t=-0,4 le long du mur), segments
            // ruines de part et d'autre, meme hauteur/matiere/rotation :
            // la marche et la camera basse traversent, la ruine reste
            // lisible en bordure. Aucun design par code : pose seulement.
            OutilsPoseT2.Mur(groupe.transform,
                "Mur ruiné camp est (segment sud, ouverture chemin)",
                AuSol(55.03f, 7.63f) + Vector3.up * 0.8f,
                new Vector3(0.7f, 1.6f, 1.2f), 8f, matPierre);
            OutilsPoseT2.Mur(groupe.transform,
                "Mur ruiné camp est (segment nord, ouverture chemin)",
                AuSol(55.92f, 13.97f) + Vector3.up * 0.8f,
                new Vector3(0.7f, 1.6f, 2.0f), 8f, matPierre);
            OutilsPoseT2.Mur(groupe.transform, "Mur ruiné camp sud (bas)",
                AuSol(50f, 6.5f) + Vector3.up * 0.45f,
                new Vector3(7f, 0.9f, 0.7f), -5f, matPierre);
            // Feu de camp : pierres + braises + lumière chaude (brasero T2).
            var matBraises = PaletteT2.MateriauTeinte("T2_Braises",
                new Color(0.45f, 0.22f, 0.12f), 0.2f,
                // Emission 1,6 -> 1,05 : coupe blanche cramee (foret 11).
                new Color(1.05f, 0.45f, 0.16f));
            OutilsPoseT2.Brasero(groupe.transform, "Feu de camp (lumière chaude)",
                AuSol(49f, 11f), matPierre, matBraises, 13f);
            // Tonneaux/caisses PolyHaven groupés (un groupe = une histoire).
            OutilsPoseT1.ModeleExistant(groupe.transform, "Tonneau camp (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wine_barrel_01/wine_barrel_01_2k.fbx",
                AuSol(53.5f, 13.5f), 0.95f, 30f, null);
            OutilsPoseT1.ModeleExistant(groupe.transform, "Caisse camp (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wooden_crate_01/wooden_crate_01_2k.fbx",
                AuSol(54.4f, 12.4f), 0.85f, 70f, null);
            OutilsPoseT1.ModeleExistant(groupe.transform, "Caisse camp 2 (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wooden_crate_01/wooden_crate_01_2k.fbx",
                AuSol(47f, 14.5f), 0.8f, 15f, null);
            Compter(compteurs, "camp ruiné");
        }

        static void PoserVegetation(Transform parent, System.Random rng,
                                    Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Végétation bosquets/lisières (arbres 3D CC0 NatureP1)");
            groupe.transform.SetParent(parent, false);
            // Arbres 3D CC0 via NatureP1 (repli masse peinte si modèle
            // absent). Audit P1-6 : fini le semis uniforme espacé comme
            // un verger — 26 semences espacées en lisières (bord de
            // carte, anneau de clairière, lisière de chemin/berge),
            // puis bosquets autour d'elles (canopées qui se touchent,
            // glades ouvertes entre bosquets pour marcher/kiter).
            // Mêmes comptes, mêmes exclusions dures, graine décorrelée
            // de l'espèce (avant : chêne toujours variante 0, jamais de
            // bouleau ; parasol torsadé 1 arbre sur 5, accent devenu
            // banal — maintenant semences seulement, ~6).
            var especes = new[] { EspeceNatureP1.Chene, EspeceNatureP1.Conifere,
                                  EspeceNatureP1.Peuplier };

            // Exclusions : clairières, chemins (échantillons), rivière, camp,
            // cascade/grotte/vanne, portails.
            var exclusions = new List<Vector3>();
            // Anneau de clairière reculé (nuit2 caméra/arbres) : à
            // +2,5 m, la couronne (rayon ~3-4 m, arbres 8-12,5 m)
            // pendait au-dessus du bord de combat et la caméra basse
            // (orbite horizontale ~13 m à 15 m/pitch 29°) finissait
            // dans le feuillage (tournée 02/03). +5,5 m : bord de
            // couronne à ~2 m hors clairière, centre combat dégagé,
            // forêt toujours lisible en lisière.
            foreach (var c in Clairieres)
                exclusions.Add(new Vector3(c.x, c.y, c.z + 5.5f));
            for (float z = -44f; z <= 40f; z += 6f)
                exclusions.Add(new Vector3(AxeRiviere(z), z, 9.5f));
            exclusions.Add(new Vector3(51f, 11f, 10f));   // camp
            // Ecluse integree 2026-12-17 : structure sur le canal (z=30)
            // + canal de derivation/tunnel nord-ouest, aucun arbre dedans.
            exclusions.Add(new Vector3(33f, 30f, 10f));   // ecluse/plateforme
            exclusions.Add(new Vector3(27.5f, 35f, 7f));  // canal + tunnel
            exclusions.Add(new Vector3(47f, 36f, 9f));    // grotte
            exclusions.Add(new Vector3(-58f, 0f, 9f));    // entrée
            exclusions.Add(new Vector3(60f, -34f, 8f));   // élémentaire
            // Rochers fixes de PoserPontEtGue : aucun tronc/buisson
            // semé dedans (intersection décor/décor, audit T2).
            foreach (var r in new[]
            {
                new Vector3(24f, 16f, 2.6f), new Vector3(43f, 18f, 2.8f),
                new Vector3(25f, -4f, 2.3f), new Vector3(42f, -26f, 2.7f),
                new Vector3(-46f, -12f, 2.5f), new Vector3(-18f, 38f, 2.7f),
                new Vector3(8f, -34f, 2.4f), new Vector3(-52f, 26f, 2.9f),
            }) exclusions.Add(r);

            var pris = new List<Vector2>();
            var especesPrises = new List<EspeceNatureP1>();
            const int semences = 26;
            int poses = 0, essais = 0;
            while (poses < 95 && essais++ < 9000)
            {
                bool semence = poses < semences;
                float x, z;
                EspeceNatureP1 espece;
                if (semence || pris.Count == 0 || essais > 7000)
                {
                    // Semence (ou repli uniforme si les bosquets
                    // saturent : le compte de 95 reste garanti).
                    x = OutilsPoseT2.Alea(rng, -63f, 63f);
                    z = OutilsPoseT2.Alea(rng, -43f, 43f);
                    espece = semence && poses % 4 == 3
                        ? EspeceNatureP1.Parasol
                        : especes[rng.Next(especes.Length)];
                }
                else
                {
                    // Bosquet : autour d'un arbre déjà posé, espèce du
                    // parent le plus souvent (chênaie / pinède lisible),
                    // parasol jamais hérité (accent, pas un peuplement).
                    int parentIdx = rng.Next(pris.Count);
                    float angle = OutilsPoseT2.Alea(rng, 0f, 360f) * Mathf.Deg2Rad;
                    float rayon = OutilsPoseT2.Alea(rng, 4.5f, 9.5f);
                    x = pris[parentIdx].x + Mathf.Cos(angle) * rayon;
                    z = pris[parentIdx].y + Mathf.Sin(angle) * rayon;
                    var parentEspece = especesPrises[parentIdx];
                    espece = parentEspece != EspeceNatureP1.Parasol
                             && rng.NextDouble() < 0.65
                        ? parentEspece
                        : especes[rng.Next(especes.Length)];
                }
                if (x < -63f || x > 63f || z < -43f || z > 43f) continue;
                float dChemin = DistanceChemin(x, z);
                // Corridor caméra : 7,5 m laissait les couronnes
                // surplomber le chemin (largeur 5,6 m) et boucher la
                // caméra basse qui suit le joueur le long du sentier.
                if (dChemin < 9.5f) continue;
                if (!OutilsPoseT2.HorsExclusions(x, z, exclusions)) continue;
                // Semences espacées (bosquets distincts), troncs de
                // bosquet à 3,6 m min : canopées jointives, passage
                // libre entre colliders de tronc (r 0,45).
                float espacement = semence ? (essais > 3000 ? 7f : 10f)
                                           : (essais > 6000 ? 3.6f : 4.2f);
                if (OutilsPoseT2.DistanceMin(x, z, pris) < espacement) continue;
                if (semence)
                {
                    float score = OutilsPoseT2.ScoreLisiere(x, z, Clairieres,
                        dChemin, Mathf.Abs(x - AxeRiviere(z)));
                    if (rng.NextDouble() > 0.30 + 0.70 * score) continue;
                }
                pris.Add(new Vector2(x, z));
                especesPrises.Add(espece);
                NatureVolumetriqueP1.Poser(groupe.transform,
                    "Arbre " + espece + " volumétrique P1",
                    AuSol(x, z, 0.15f),
                    espece == EspeceNatureP1.Parasol
                        ? OutilsPoseT2.Alea(rng, 6.5f, 9f)
                        : OutilsPoseT2.Alea(rng, 7.5f, 11f),
                    espece, OutilsPoseT2.Alea(rng, 0f, 360f), 0.45f,
                    rng.Next(0, 100000));
                poses++; Compter(compteurs, "arbres bosquets/lisières");
            }

            // Buissons fleuris + souches champignons hors clairières/chemins.
            var texSouche = PaletteT2.TextureOlive(
                "Assets/Aubelia/NaturePeinte/Textures/souche_champignons.png",
                "souche_champignons_olive");
            var matSouche = PaletteT2.MateriauImage("T2_SoucheChampignonsOlive",
                texSouche, new Color(0.94f, 0.97f, 0.90f), true);
            // Sous-bois près des troncs (pas des boules isolées en
            // pleine glade), espacé entre buissons et hors troncs :
            // avant, aucun espacement = buissons superposés/dans les
            // troncs. Mêmes exclusions : rien au centre des clairières,
            // rien dans les chemins.
            var prisBuissons = new List<Vector2>();
            poses = 0; essais = 0;
            while (poses < 42 && essais++ < 4000)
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
                if (DistanceChemin(x, z) < 5.4f) continue;
                if (!OutilsPoseT2.HorsExclusions(x, z, exclusions)) continue;
                if (OutilsPoseT2.DistanceMin(x, z, pris) < 1.7f) continue;
                if (OutilsPoseT2.DistanceMin(x, z, prisBuissons) < 2.3f) continue;
                prisBuissons.Add(new Vector2(x, z));
                bool souche = poses % 4 == 3;
                if (souche)
                    OutilsPoseT1.ImageCroisee(groupe.transform,
                        "Souche champignons olive (image existante)",
                        AuSol(x, z, 0.05f), OutilsPoseT2.Alea(rng, 0.8f, 1.2f),
                        matSouche, texSouche,
                        OutilsPoseT2.Alea(rng, 0f, 180f), 0.4f);
                else
                    NatureVolumetriqueP1.Poser(groupe.transform,
                        "Buisson fleuri volumétrique P1",
                        AuSol(x, z, 0.05f), OutilsPoseT2.Alea(rng, 0.9f, 1.5f),
                        EspeceNatureP1.Buisson,
                        OutilsPoseT2.Alea(rng, 0f, 360f), 0.4f,
                        rng.Next(0, 100000));
                poses++; Compter(compteurs, "buissons/souches sous-bois");
            }

            // Fougères CC0 fern_02 (modèle existant, déjà semé ville/
            // Abords) : nappes basses sans collider au pied des
            // bosquets, jamais au centre de combat ni dans un chemin
            // (5 m de l'axe = empattement + marge). La forêt lit forêt
            // au sol, l'espace de marche reste libre.
            var prisFougeres = new List<Vector2>();
            poses = 0; essais = 0;
            while (poses < 22 && essais++ < 3000 && pris.Count > 0)
            {
                int parentIdx = rng.Next(pris.Count);
                float angle = OutilsPoseT2.Alea(rng, 0f, 360f) * Mathf.Deg2Rad;
                float rayon = OutilsPoseT2.Alea(rng, 1.8f, 4.5f);
                float x = pris[parentIdx].x + Mathf.Cos(angle) * rayon;
                float z = pris[parentIdx].y + Mathf.Sin(angle) * rayon;
                if (x < -60f || x > 60f || z < -41f || z > 41f) continue;
                if (DistanceChemin(x, z) < 5.6f) continue;
                if (!OutilsPoseT2.HorsExclusions(x, z, exclusions)) continue;
                if (OutilsPoseT2.DistanceMin(x, z, pris) < 1.4f) continue;
                if (OutilsPoseT2.DistanceMin(x, z, prisFougeres) < 2.6f) continue;
                prisFougeres.Add(new Vector2(x, z));
                NatureVolumetriqueP1.PoserFougereCC0(groupe.transform,
                    "Fougère sous-bois CC0 fern_02",
                    AuSol(x, z, 0.03f), OutilsPoseT2.Alea(rng, 1.5f, 2.4f),
                    OutilsPoseT2.Alea(rng, 0f, 360f));
                poses++; Compter(compteurs, "fougères sous-bois CC0");
            }
        }

        static void PoserPortails(Transform parent, Material matPierre, Material matPlanches)
        {
            // Iter6 (foret 01) : linteauComplet=false, la poutre
            // traversante remplissait le premier plan camera a l'entree.
            OutilsPoseT2.PortailPiliers(parent, "Portail retour Abords",
                AuSol(-62f, 0f), 90f, matPierre, matPlanches, HauteurLocale,
                false);
            OutilsPoseT2.PortailPiliers(parent, "Portail Falaises (toiles araignée)",
                AuSol(62f, 12f), 90f, matPierre, matPlanches, HauteurLocale);
            OutilsPoseT2.PortailPiliers(parent, "Portail raccourci ville",
                AuSol(-54f, -38f), 45f, matPierre, matPlanches, HauteurLocale);
            OutilsPoseT2.PortailPiliers(parent, "Portail élémentaire (glace, T4)",
                AuSol(60f, -34f), 90f, matPierre, matPlanches, HauteurLocale);
            // Portail crypte : pas de piliers, c'est la porte de pierre de la
            // grotte (cadre posé avec la cascade) + trigger d'ancrage.
        }

        // Hauteur au-delà du bord est (x > 65, hors terrain) : vallée qui
        // monte doucement dans l'axe du chemin (montée des Falaises) et
        // versants qui se relèvent de part et d'autre — un défilé, pas un
        // mur. Raccordée à HauteurLocale avant le bord pour ne pas créer
        // de marche au raccord terrain/apron.
        static float HauteurHorizon(float x, float z)
        {
            float axe = 12f + Mathf.Max(0f, x - 65f) * 0.09f;
            float montee = OutilsPoseT2.Lisse(66f, 102f, x) * 2.2f;
            float versants = OutilsPoseT2.Lisse(66f, 92f, x)
                * OutilsPoseT2.Lisse(8f, 26f, Mathf.Abs(z - axe)) * 4.5f;
            float horizon = 1.0f + montee + versants;
            return Mathf.Lerp(HauteurLocale(x, z), horizon,
                OutilsPoseT2.Lisse(63f, 70f, x));
        }

        // Apron de sol en grille fine (pas 2 m) suivant la fonction de
        // hauteur, bord elliptique ondule. Iter5 (foret 11) : l'ancien
        // DisqueIrregulier (anneaux a 0/7,6/14,9/21 m) interpolait la
        // hauteur sur de grands triangles qui traversaient le ruban du
        // chemin d'horizon : le chemin apparaissait en rectangles
        // segmentes, enterre par troncons. La grille suit le relief a
        // 2 m pres, le ruban pose a +0,10 m ne peut plus etre avale.
        // Pose seulement : herbe image existante, UV monde / 11 m.
        static void ApronGrille(Transform parent, string nom, Vector2 centre,
                                Vector2 rayons, Material materiau,
                                OutilsPoseT2.FonctionHauteurLocale hauteur,
                                float decalageY, float graine)
        {
            const float pas = 2f;
            int nx = Mathf.CeilToInt(rayons.x * 2f / pas) + 1;
            int nz = Mathf.CeilToInt(rayons.y * 2f / pas) + 1;
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            var index = new int[nx, nz];
            for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                float x = centre.x - rayons.x + i * pas;
                float z = centre.y - rayons.y + j * pas;
                float ex = (x - centre.x) / rayons.x;
                float ez = (z - centre.y) / rayons.y;
                float r = Mathf.Sqrt(ex * ex + ez * ez);
                float angle = Mathf.Atan2(ez, ex);
                float bord = 1f + 0.05f * Mathf.Sin(angle * 3f + graine)
                           + 0.03f * Mathf.Sin(angle * 7f + graine * 1.7f);
                if (r > bord) { index[i, j] = -1; continue; }
                index[i, j] = sommets.Count;
                sommets.Add(new Vector3(x, hauteur(x, z) + decalageY, z));
                uvs.Add(new Vector2(x / 11f, z / 11f));
            }
            for (int j = 0; j < nz - 1; j++)
            for (int i = 0; i < nx - 1; i++)
            {
                int a = index[i, j], b = index[i + 1, j];
                int c = index[i, j + 1], d = index[i + 1, j + 1];
                if (a < 0 || b < 0 || c < 0 || d < 0) continue;
                triangles.AddRange(new[] { a, c, b, b, c, d });
            }
            MeshPose(parent, nom, sommets, uvs, triangles, materiau,
                0, Vector3.zero);
        }

        // Fond nord derriere cascade/grotte (foret 09 iter4 : grand
        // polygone gris a gauche de la chute). Le terrain finit a
        // z = 45 et le couloir de riviere exempte la colline de bord :
        // une encoche ouvre sur le vide. Apron herbe qui prolonge le
        // massif en montant vers le nord + coniferes/rochers de bordure
        // (centre et sentier cascade libres, zone non jouable).
        static float HauteurNord(float x, float z)
        {
            float base_ = HauteurLocale(x, Mathf.Min(z, 43f));
            float montee = OutilsPoseT2.Lisse(43f, 62f, z) * 3.4f;
            float massif = OutilsPoseT2.Lisse(14f, 26f, x)
                         * OutilsPoseT2.Lisse(40f, 52f, z) * 2.2f;
            return base_ + montee + massif;
        }

        static void PoserHorizonNord(Transform parent, System.Random rng,
                                     Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Horizon nord (derriere cascade/grotte)");
            groupe.transform.SetParent(parent, false);
            var matHerbe = PaletteT2.MateriauSol("T2_HerbeHorizon",
                "herbe_iter15_base.png", PaletteT2.TeinteHerbe,
                Vector2.one, false);
            ApronGrille(groupe.transform,
                "Sol au-dela du bord nord (herbe foret)",
                new Vector2(30f, 54f), new Vector2(36f, 15f), matHerbe,
                HauteurNord, 0.03f, 7f);
            var matRocher = PaletteT2.MateriauImage("T2_RocherMousse",
                PaletteT2.Charger(
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_diff_2k.jpg"),
                new Color(0.78f, 0.84f, 0.68f), false);
            foreach (var r in new[]
            {
                new Vector3(12f, 49f, 6.5f), new Vector3(60f, 51f, 7.5f),
                new Vector3(38f, 58f, 8f),
            })
            {
                OutilsPoseT1.ModeleExistant(groupe.transform,
                    "Masse rocher horizon nord (PolyHaven)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                    new Vector3(r.x, HauteurNord(r.x, r.y) - r.z * 0.18f, r.y),
                    r.z, OutilsPoseT2.Alea(rng, 0f, 360f), matRocher);
                Compter(compteurs, "rochers horizon nord");
            }
            foreach (var t in new[]
            {
                new Vector3(18f, 52f, 10f), new Vector3(26f, 57f, 11f),
                new Vector3(50f, 55f, 10f), new Vector3(57f, 49f, 9f),
            })
            {
                NatureVolumetriqueP1.Poser(groupe.transform,
                    "Conifere horizon nord P1",
                    new Vector3(t.x, HauteurNord(t.x, t.y) - 0.15f, t.y),
                    t.z, EspeceNatureP1.Conifere,
                    OutilsPoseT2.Alea(rng, 0f, 360f), 0.45f,
                    rng.Next(0, 100000));
                Compter(compteurs, "coniferes horizon nord");
            }
        }

        // Au-delà du portail Falaises (forêt 11, nuit2 itération 3) :
        // avant, le terrain finissait à x = 65, 3 m derrière le portail,
        // et le cadre ouvrait sur un vide gris (ciel/brume sans sol).
        // Maintenant le chemin continue et monte entre des masses de
        // rocher PolyHaven existantes et quelques conifères épars en
        // bordure (jamais de végétation dense, passage et espace de
        // marche libres, référence place/Corepunk : décor en bordures,
        // centre dégagé). Ailes de mur ruiné depuis les piliers : le
        // portail se lit comme l'entrée du défilé et on ne contourne
        // pas le trigger par les côtés. Pose seulement, modèles/textures
        // existants ; aucun collider de sol au-delà (zone non jouable,
        // le trigger du portail téléporte avant le bord).
        static void PoserHorizonFalaises(Transform parent, Material matChemin,
                                         Material matPierre,
                                         System.Random rng,
                                         Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject(
                "Horizon Falaises (au-delà du portail, défilé)");
            groupe.transform.SetParent(parent, false);

            // Apron de sol herbe olive existante, centre reculé pour que
            // le bord ouest du disque reste derrière le portail.
            // Iter4 : meme herbe variee que les clairieres (avant :
            // plaque plate derriere le portail, foret 11).
            var matHerbe = PaletteT2.MateriauSol("T2_HerbeHorizon",
                "herbe_iter15_base.png", PaletteT2.TeinteHerbe,
                Vector2.one, false);
            // Iter5 : grille fine au lieu du disque a grands anneaux
            // (chemin horizon en rectangles segmentes, foret 11).
            ApronGrille(groupe.transform,
                "Sol au-dela du portail (herbe foret, grille fine)",
                new Vector2(88f, 12f), new Vector2(28f, 30f), matHerbe,
                HauteurHorizon, 0.0f, 11f);

            // Chemin qui continue la montée : meme ruban a bord fondu
            // iter4 que le reste de la foret (avant double ruban opaque
            // a dents, visible en plein cadre au point 11).
            // Iter5 : courbe en S douce + ruban releve a +0,10 m sur
            // l'apron grille (plus aucun troncon enterre/segmenté).
            OutilsPoseT2.CheminLarge(groupe.transform,
                "Chemin montée Falaises",
                new Vector2(63f, 11.9f), new Vector2(77f, 16.5f),
                new Vector2(97f, 14.5f), 4.8f, matChemin,
                (x, z) => HauteurHorizon(x, z), 12f, 0.10f);

            // Ailes de mur ruiné mur_pierre depuis les piliers (62, 7,7 /
            // 16,3), évasées vers l'est, deux segments décroissants.
            // Ouverture libre ~9,8 m entre les extrémités ouest.
            foreach (float s in new[] { -1f, 1f })
            {
                OutilsPoseT2.Mur(groupe.transform,
                    "Aile mur ruiné portail Falaises (mur_pierre)",
                    new Vector3(65.2f, HauteurHorizon(65.2f, 12f + s * 5.8f)
                        + 0.85f, 12f + s * 5.8f),
                    new Vector3(6.5f, 1.7f, 0.7f), -s * 16f, matPierre);
                OutilsPoseT2.Mur(groupe.transform,
                    "Aile mur ruiné portail Falaises 2 (mur_pierre)",
                    new Vector3(69.5f, HauteurHorizon(69.5f, 12f + s * 7.6f)
                        + 0.6f, 12f + s * 7.6f),
                    new Vector3(5f, 1.2f, 0.7f), -s * 20f, matPierre);
            }
            Compter(compteurs, "ailes mur portail Falaises");

            // Masses de rocher de falaise PolyHaven existantes en
            // bordure du défilé, de plus en plus grosses vers le fond :
            // la ligne d'horizon est cassée par du volume, plus de vide.
            var matRocher = PaletteT2.MateriauImage("T2_RocherMousse",
                PaletteT2.Charger(
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_diff_2k.jpg"),
                new Color(0.78f, 0.84f, 0.68f), false);
            foreach (var r in new[]
            {
                new Vector3(70f, 1.5f, 7f), new Vector3(71f, 23f, 8f),
                new Vector3(78f, -2f, 9f), new Vector3(80f, 27.5f, 10f),
                new Vector3(88f, -0.5f, 11f), new Vector3(90f, 30.5f, 12f),
                new Vector3(97f, 4.5f, 10f), new Vector3(98f, 27f, 11f),
            })
            {
                OutilsPoseT1.ModeleExistant(groupe.transform,
                    "Masse rocher falaise horizon (PolyHaven)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                    new Vector3(r.x,
                        HauteurHorizon(r.x, r.y) - r.z * 0.18f, r.y),
                    r.z, OutilsPoseT2.Alea(rng, 0f, 360f), matRocher);
                Compter(compteurs, "rochers horizon Falaises");
            }

            // Conifères épars sur les versants (6, bordures seulement) :
            // silhouette de forêt de montagne sans remplir le passage.
            foreach (var t in new[]
            {
                new Vector3(74f, 30f, 10f), new Vector3(76f, -6.5f, 9f),
                new Vector3(84f, 34f, 11f), new Vector3(86f, -10f, 10f),
                new Vector3(94f, 34.5f, 12f), new Vector3(95f, -6f, 11f),
            })
            {
                NatureVolumetriqueP1.Poser(groupe.transform,
                    "Conifère versant horizon Falaises P1",
                    new Vector3(t.x, HauteurHorizon(t.x, t.y) - 0.15f, t.y),
                    t.z, EspeceNatureP1.Conifere,
                    OutilsPoseT2.Alea(rng, 0f, 360f), 0.45f,
                    rng.Next(0, 100000));
                Compter(compteurs, "conifères horizon Falaises");
            }
        }

        // Positions ecluse integree (2026-12-17, verdict Dave : fini la
        // porte random dans l'herbe a (24,26), ~12 m de la riviere).
        // L'ecluse enjambe le canal de sortie du bassin a z=30
        // (axe x=36,42, lit y~-0,68, eau 0,32) : piliers pierre plantes
        // dans le lit/berges a x=32,9 et 39,9, pelle bois DANS l'eau
        // entre eux, poutre-linteau, ailes/culees rocheuses vers les
        // berges, plateforme pierre rive ouest au bout du sentier avec
        // le volant, et canal de derivation borde de pierres depuis la
        // rive ouest (amont, z>30) vers une bouche de tunnel sombre
        // dans le rocher au nord-ouest (26,6/37,6, pied du massif) :
        // l'eau detournee part visiblement dans la montagne.
        public static readonly Vector2 PositionPlateformeVanne =
            new Vector2(29.9f, 28.2f);   // poi_vanne / interactable E
        // Iter2 (captures Play 06/07) : panneau DEPLACE lateralement
        // au sud-est du sentier (3,1 m de l'axe), petit : a (27,8/26,9)
        // il bouchait plateforme, volant et pelle depuis l'arrivee sud.
        public static readonly Vector2 PositionPanneauVanne =
            new Vector2(28.9f, 23.0f);   // poi_panneau_vanne
        public const float ZEcluse = 30f;

        /// <summary>Pose l'ecluse integree sous `parent`, groupe
        /// remplaçable « Vanne de la vieille écluse » (panneau inclus).
        /// Public pour ReparerVanneEcluseT2 (meme refonte sur la scene
        /// PC existante, sans rebuild). `cascade` = { rideau, rocher }
        /// ou nulls : les refs manquantes restent null, l'appelant
        /// rebranche. Aucun design par code : boites/poutres texturees
        /// existantes (mur_pierre, planches_chene) + rochers PolyHaven
        /// rock_07 existants, pose/alignment seulement.</summary>
        public static VanneRiviereT2 PoserVanne(Transform parent,
                               Material matPierre, Material matPlanches,
                               Material matBoisSombre, Transform eau,
                               GameObject[] cascade,
                               Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Vanne de la vieille écluse");
            groupe.transform.SetParent(parent, false);
            Transform g = groupe.transform;
            float axe = AxeRiviere(ZEcluse);           // 36,42 a z=30
            const string fbxRocher =
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
                "rock_07/rock_07_2k.fbx";
            var matRocher = PaletteT2.MateriauImage("T2_RocherMousse",
                PaletteT2.Charger(
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
                    "rock_07/rock_07_diff_2k.jpg"),
                new Color(0.76f, 0.82f, 0.67f), false);
            var matOuverture = PaletteT2.MateriauTeinte(
                "T2_OuvertureTunnelVanne", new Color(0.16f, 0.15f, 0.20f),
                0.05f);
            // Iter2 : terre mouillee franchement sombre, lisible de la
            // plateforme sur l'herbe olive (avant 0,30 = ton sur ton).
            var matLitCanal = PaletteT2.MateriauTeinte(
                "T2_LitCanalDerivation", new Color(0.19f, 0.18f, 0.15f),
                0.08f);
            var matEauCanal = PaletteT2.MateriauEauRiviere("T2_EauRiviere");

            // --- Piliers pierre dans le lit (berges internes) : base
            // enterree sous le lit (y~-0,68), sommet y~2,7 au-dessus de
            // l'eau (0,32), jamais flottants.
            float[] xPiliers = { axe - 3.5f, axe + 3.5f };  // 32,9 / 39,9
            foreach (float x in xPiliers)
            {
                float sol = HauteurLocale(x, ZEcluse);
                OutilsPoseT1.Boite(g, "Pilier écluse (pierre, dans le lit)",
                    new Vector3(x, sol + 1.55f, ZEcluse),
                    new Vector3(1.1f, 3.6f, 1.3f), matPierre);
                // Chapeau pierre qui coiffe le pilier sous la poutre.
                OutilsPoseT1.Boite(g, "Chapeau pilier écluse (pierre)",
                    new Vector3(x, sol + 3.42f, ZEcluse),
                    new Vector3(1.45f, 0.28f, 1.6f), matPierre);
            }
            float ySommet = HauteurLocale(xPiliers[0], ZEcluse) + 3.56f;

            // --- Pelle de vanne VERTICALE entre les piliers (faces
            // internes 33,45..39,35). Iter2 : la planche unique 6x1,9
            // se lisait comme une rampe inclinee en camera jeu (bas
            // cache par la berge seche, aucune verticale). Desormais
            // 10 planches VERTICALES jointives (joints verticaux
            // lisibles), bas enterre dans le lit (y=-0,65), haut a
            // y=1,75, largement au-dessus de l'eau (0,32) et de la
            // berge aval, 3 traverses horizontales cote aval (sud),
            // guides montants du lit jusqu'a la poutre : la verticale
            // se lit sans ambiguite, aucune inclinaison.
            const float yBasPelle = -0.65f, yHautPelle = 1.75f;
            for (int i = 0; i < 10; i++)
            {
                float x = axe - 2.7f + i * 0.6f;
                OutilsPoseT1.Boite(g,
                    "Planche verticale pelle de vanne (dans l'eau)",
                    new Vector3(x, (yBasPelle + yHautPelle) * 0.5f,
                                ZEcluse),
                    new Vector3(0.56f, yHautPelle - yBasPelle, 0.22f),
                    i % 2 == 0 ? matPlanches : matBoisSombre);
            }
            foreach (float y in new[] { 0.05f, 0.85f, 1.55f })
                OutilsPoseT1.Boite(g,
                    "Traverse horizontale pelle de vanne (bois sombre)",
                    new Vector3(axe, y, ZEcluse - 0.22f),
                    new Vector3(6.1f, 0.26f, 0.18f), matBoisSombre);
            // Guides verticaux contre chaque pilier, du lit a la
            // poutre (cadre vertical de la pelle, jamais une rampe).
            float yBasPoutre = ySommet + 0.03f;
            foreach (float x in new[] { axe - 3.05f, axe + 3.05f })
                OutilsPoseT1.Boite(g, "Guide pelle écluse (bois sombre)",
                    new Vector3(x, (yBasPoutre - 0.7f) * 0.5f,
                                ZEcluse - 0.28f),
                    new Vector3(0.34f, yBasPoutre + 0.7f, 0.34f),
                    matBoisSombre);

            // --- Poutre-linteau bois enjambant le canal, posee sur les
            // chapeaux. Iter2 : amincie (0,95 -> 0,60 de profondeur,
            // 8,6 -> 8,2) : elle se lisait comme un toit/rampe en
            // camera basse. Tiges de levage pelle -> poutre, longueur
            // deduite (avant : flottantes, sans contact aux deux bouts).
            OutilsPoseT1.Boite(g, "Poutre-linteau écluse (planches)",
                new Vector3(axe, ySommet + 0.24f, ZEcluse),
                new Vector3(8.2f, 0.42f, 0.60f), matPlanches);
            float yTigeBas = yHautPelle - 0.1f;
            foreach (float x in new[] { axe - 1.9f, axe + 1.9f })
                OutilsPoseT1.Cylindre(g, "Tige de levage pelle (bois)",
                    new Vector3(x, (yTigeBas + yBasPoutre) * 0.5f,
                                ZEcluse - 0.1f), 0.08f,
                    yBasPoutre - yTigeBas + 0.2f, matBoisSombre);

            // --- Ailes pierre (culees) : des piliers vers les berges,
            // amont (canal de derivation) et aval, fusionnees a la pente
            // par des rochers existants plantes aux pieds.
            // Iter2 : bout d'aile NW recule au sud de la prise du
            // canal (30,7/32,3 barrait le chenal et masquait sa
            // bouche depuis la plateforme).
            MurEntre(g, "Aile écluse nord-ouest (pierre)",
                new Vector2(xPiliers[0], ZEcluse + 0.4f),
                new Vector2(30.9f, 31.5f), 2.1f, matPierre);
            MurEntre(g, "Aile écluse sud-ouest (pierre)",
                new Vector2(xPiliers[0], ZEcluse - 0.4f),
                new Vector2(30.9f, 27.9f), 2.1f, matPierre);
            MurEntre(g, "Aile écluse nord-est (pierre)",
                new Vector2(xPiliers[1], ZEcluse + 0.4f),
                new Vector2(41.7f, 32.3f), 2.1f, matPierre);
            MurEntre(g, "Aile écluse sud-est (pierre)",
                new Vector2(xPiliers[1], ZEcluse - 0.4f),
                new Vector2(41.7f, 27.9f), 2.1f, matPierre);
            foreach (var r in new[]
            {
                // x, z, taille : culees rocheuses pieds d'ailes/berges.
                // Iter2 : rocher amont NW deplace sur la berge nord de
                // la prise du canal (32,3/33,4) : a (31,2/32,7) il
                // masquait la bouche du canal depuis la plateforme.
                new Vector3(32.3f, 33.4f, 2.2f),
                new Vector3(31.0f, 27.3f, 2.2f),
                new Vector3(41.6f, 32.9f, 2.8f),
                new Vector3(41.9f, 27.1f, 2.4f),
                new Vector3(33.4f, 32.2f, 1.7f),  // rocher canal amont
                new Vector3(39.6f, 27.8f, 1.6f),  // rocher aval est
                // Iter2 fusion ouest -> massif : chaine de rochers a
                // l'ouest du canal/plateforme (jamais dans le sentier,
                // la plateforme ni le corridor de vue canal/tunnel) :
                // l'ouvrage se lit adosse a la montagne, pas pose dans
                // l'herbe. Sentier cascade est (x=44) intact.
                new Vector3(26.9f, 30.9f, 2.4f),
                new Vector3(25.4f, 33.6f, 3.2f),
                new Vector3(24.6f, 36.2f, 3.4f),
            })
            {
                OutilsPoseT1.ModeleExistant(g,
                    "Culée rocheuse écluse (PolyHaven)", fbxRocher,
                    AuSol(r.x, r.y, r.z * 0.20f), r.z,
                    (r.x * 37f + r.y * 61f) % 360f, matRocher);
                Compter(compteurs, "culées rocheuses écluse");
            }
            // Ecume au pied aval de la pelle (image existante, a plat,
            // sans collider). Iter2 : quad reduit 5,6x2,6 -> 4,4x1,2,
            // centre z=29,15, x=axe (36,42) : emprise x 34,2..38,6
            // (|dx| <= 2,2 de l'axe), z 28,55..29,75, entierement dans
            // le lit carve au pied aval. Avant, les bords est/ouest
            // debordaient sur l'herbe des berges = patches bleus sur
            // l'herbe a droite de la pelle (capture 07, lit sec).
            var ecume = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ecume.name = "Écume pied de pelle écluse";
            Object.DestroyImmediate(ecume.GetComponent<Collider>());
            ecume.transform.SetParent(g, false);
            ecume.transform.position = new Vector3(axe, NiveauEau + 0.03f,
                                                   ZEcluse - 0.85f);
            ecume.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
            ecume.transform.localScale = new Vector3(4.4f, 1.2f, 1f);
            var renduEcume = ecume.GetComponent<MeshRenderer>();
            renduEcume.sharedMaterial = PaletteT2.MateriauEcume(
                "T2_EcumePelleEcluse", "ecume_dentelle.png", 0.24f,
                new Color(0.92f, 0.96f, 0.95f, 1f));
            renduEcume.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            renduEcume.sortingOrder = OutilsPoseT1.TriBrumeToiles;

            // --- Plateforme pierre rive ouest (bout du sentier, aval de
            // l'aile sud-ouest, hors canal) + volant sur socle pierre.
            // Dalle basse enterree : on y monte a pied, bottes libres.
            Vector3 dalle = AuSol(29.6f, 28.4f);
            OutilsPoseT1.Boite(g, "Plateforme pierre du volant (rive ouest)",
                dalle + Vector3.up * 0.02f, new Vector3(3.6f, 0.4f, 3.2f),
                matPierre);
            float yDalle = dalle.y + 0.22f;
            // Iter2 : socle avance au bord sud-est de la plateforme
            // (30,55/28,55, avant 30,4/29,35 au fond nord, cache par
            // le panneau et l'aile) : volant face au joueur qui arrive
            // du sentier sud, poi_vanne (29,9/28,2) reste a son ouest,
            // ancrage/interactable inchanges.
            Vector3 socle = new Vector3(30.55f, yDalle, 28.55f);
            OutilsPoseT1.Boite(g, "Socle pierre du volant",
                socle + Vector3.up * 0.5f, new Vector3(0.85f, 1.0f, 0.85f),
                matPierre);
            // Volant diametre 1,4 m AVEC jante : iter2, l'ancien
            // volant n'avait que 6 rayons fins sans anneau, invisible
            // en camera jeu (captures 06/07). Jante = 12 segments de
            // cylindre bois epais, 3 diametres-rayons, moyeu, 6
            // poignees sud. Tourne a la manoeuvre (VanneRiviereT2,
            // rotation autour de Z local : plan XY conserve).
            const float rayonVolant = 0.7f;   // diametre 1,4 m
            float yMoyeu = yDalle + 1.35f;
            var volant = new GameObject("Volant de vanne (tourne)");
            volant.transform.SetParent(g, false);
            volant.transform.position =
                new Vector3(socle.x, yMoyeu, socle.z - 0.62f);
            for (int i = 0; i < 12; i++)
            {
                float aMid = (i + 0.5f) * 30f * Mathf.Deg2Rad;
                var segment = OutilsPoseT1.Cylindre(volant.transform,
                    "Jante volant (segment bois)", Vector3.zero, 0.085f,
                    0.42f, matPlanches, false, statique: false);
                segment.transform.localPosition = new Vector3(
                    Mathf.Cos(aMid) * rayonVolant * 0.966f,
                    Mathf.Sin(aMid) * rayonVolant * 0.966f, 0f);
                segment.transform.localRotation =
                    Quaternion.Euler(0f, 0f, aMid * Mathf.Rad2Deg);
            }
            for (int i = 0; i < 3; i++)
            {
                var rayon = OutilsPoseT1.Cylindre(volant.transform,
                    "Rayon volant", Vector3.zero, 0.07f,
                    rayonVolant * 2f, matBoisSombre, false,
                    statique: false);
                rayon.transform.localPosition = Vector3.zero;
                rayon.transform.localRotation =
                    Quaternion.Euler(0f, 0f, i * 60f + 90f);
            }
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f * Mathf.Deg2Rad;
                var poignee = OutilsPoseT1.Cylindre(volant.transform,
                    "Poignée volant", Vector3.zero, 0.085f, 0.44f,
                    matPlanches, false, statique: false);
                poignee.transform.localPosition = new Vector3(
                    Mathf.Cos(angle) * rayonVolant,
                    Mathf.Sin(angle) * rayonVolant, -0.20f);
                poignee.transform.localRotation =
                    Quaternion.Euler(90f, 0f, 0f);
            }
            var moyeu = OutilsPoseT1.Cylindre(volant.transform,
                "Moyeu volant (bois sombre)", Vector3.zero, 0.17f, 0.36f,
                matBoisSombre, false, statique: false);
            moyeu.transform.localPosition = Vector3.zero;
            moyeu.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // Axe volant -> socle (le volant ne flotte pas).
            var axeVolant = OutilsPoseT1.Cylindre(g, "Axe du volant (bois)",
                new Vector3(socle.x, yMoyeu, socle.z - 0.28f), 0.10f,
                0.75f, matBoisSombre, false);
            axeVolant.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            // Mecanisme volant -> pelle (iter2, materiaux existants) :
            // arbre de transmission horizontal du socle au guide ouest
            // de la pelle (33,37/29,72), par-dessus l'aile sud-ouest,
            // palier pierre a mi-course, boitier + chaine/tige
            // verticale le long du guide jusqu'a la traverse haute.
            // Sans collider : au-dessus de l'aile, hors axe de marche.
            Vector3 arbreA = new Vector3(socle.x + 0.2f, yMoyeu, socle.z);
            Vector3 arbreB = new Vector3(axe - 3.05f, yMoyeu,
                                         ZEcluse - 0.28f);
            var arbre = OutilsPoseT1.Cylindre(g,
                "Arbre de transmission volant -> pelle (bois)",
                (arbreA + arbreB) * 0.5f, 0.09f,
                Vector3.Distance(arbreA, arbreB), matBoisSombre, false);
            arbre.transform.rotation = Quaternion.FromToRotation(
                Vector3.up, (arbreB - arbreA).normalized);
            Vector3 palier = AuSol(31.95f, 29.15f);
            OutilsPoseT1.Boite(g, "Palier pierre arbre de transmission",
                new Vector3(palier.x, (palier.y + yMoyeu) * 0.5f,
                            palier.z),
                new Vector3(0.45f, yMoyeu - palier.y + 0.15f, 0.45f),
                matPierre);
            OutilsPoseT1.Boite(g, "Boîtier mécanisme guide pelle (bois)",
                arbreB + new Vector3(0f, 0f, -0.1f),
                new Vector3(0.5f, 0.5f, 0.5f), matBoisSombre);
            OutilsPoseT1.Cylindre(g,
                "Chaîne/tige mécanisme le long du guide pelle",
                new Vector3(arbreB.x, (yMoyeu + 1.55f) * 0.5f,
                            ZEcluse - 0.52f), 0.055f,
                Mathf.Max(0.2f, yMoyeu - 1.55f), matBoisSombre, false);

            // --- Canal de derivation : fosse borde de pierres depuis la
            // rive ouest amont vers la bouche de tunnel nord-ouest.
            // Lit sombre mouille pose sur le relief (enterre de 0,08),
            // filet d'eau existant dessus, pierres de bordure alternees.
            var canal = new[]
            {
                new Vector2(31.4f, 31.9f), new Vector2(29.6f, 33.1f),
                new Vector2(28.0f, 34.6f), new Vector2(27.1f, 36.0f),
                new Vector2(26.7f, 37.1f),
            };
            for (int i = 0; i < canal.Length - 1; i++)
            {
                SegmentCanal(g, canal[i], canal[i + 1], matLitCanal,
                             matEauCanal);
                // Pierres de bordure des deux cotes du chenal.
                Vector2 a = canal[i], b = canal[i + 1];
                Vector2 dir = (b - a).normalized;
                Vector2 cote = new Vector2(-dir.y, dir.x);
                // Iter2 : bordures plus grosses et serrees (chenal
                // elargi a 3,0 m), berge sud-ouest (sgn +1, cote
                // plateforme/joueur) plus basse pour ne pas masquer
                // le lit ni les flaques, berge nord-est plus massive.
                int nb = Mathf.Max(2, Mathf.RoundToInt(
                    Vector2.Distance(a, b) / 0.95f));
                for (int j = 0; j <= nb; j++)
                {
                    Vector2 p = Vector2.Lerp(a, b, j / (float)nb);
                    foreach (float sgn in new[] { -1f, 1f })
                    {
                        if ((j + (sgn > 0f ? 0 : 1)) % 3 == 0 && j > 0)
                            continue; // respire, pas un mur de pierres
                        Vector2 q = p + cote * (1.72f * sgn);
                        float taille = (1.05f
                            + ((j * 29 + i * 13) % 5) * 0.13f)
                            * (sgn > 0f ? 0.78f : 1.18f);
                        OutilsPoseT1.ModeleExistant(g,
                            "Pierre de bordure canal (PolyHaven)", fbxRocher,
                            AuSol(q.x, q.y, taille * 0.22f), taille,
                            (q.x * 53f + q.y * 31f) % 360f, matRocher);
                        Compter(compteurs, "pierres bordure canal");
                    }
                }
            }

            // --- Bouche de tunnel dans le rocher (pied du massif) :
            // jambages + linteau pierre, ouverture sombre douce en
            // retrait, gros rochers existants qui fusionnent au versant.
            // Orientee face au canal (sud-est), jamais une porte libre.
            var bouche = new Vector2(26.6f, 37.6f);
            float yBouche = HauteurLocale(bouche.x, bouche.y);
            const float yawTunnel = 18f; // face au chenal qui arrive du SE
            // Iter2 : bouche agrandie (ouverture 2,1x2,5 -> 2,6x3,0,
            // jambages ecartes a +-1,65, linteau pierre claire elargi
            // 4,4 m) : lisible depuis la plateforme comme la porte ou
            // l'eau detournee entre dans la montagne, pas un trou
            // perdu dans le rocher.
            foreach (float cote in new[] { -1.65f, 1.65f })
            {
                Vector3 p = new Vector3(bouche.x, yBouche + 1.45f, bouche.y)
                    + Quaternion.Euler(0f, yawTunnel, 0f)
                    * new Vector3(cote, 0f, 0f);
                OutilsPoseT1.Boite(g, "Jambage tunnel dérivation (pierre)",
                    p, new Vector3(0.95f, 3.3f, 1.3f), matPierre,
                    yawTunnel);
            }
            OutilsPoseT1.Boite(g,
                "Linteau clair tunnel dérivation (pierre)",
                new Vector3(bouche.x, yBouche + 3.32f, bouche.y),
                new Vector3(4.4f, 0.65f, 1.4f), matPierre, yawTunnel);
            Vector3 fond = new Vector3(bouche.x, yBouche + 1.45f, bouche.y)
                + Quaternion.Euler(0f, yawTunnel, 0f) * new Vector3(0f, 0f, 0.85f);
            var ouverture = OutilsPoseT1.Boite(g,
                "Bouche de tunnel dérivation (sombre, eau vers la montagne)",
                fond, new Vector3(2.6f, 3.0f, 0.35f), matOuverture,
                yawTunnel);
            Object.DestroyImmediate(ouverture.GetComponent<Collider>());
            // 3 rochers d'encadrement seulement, repousses derriere/
            // lateralement : l'ancien 4e (25,1/36,9) masquait la
            // bouche depuis la plateforme, retire.
            foreach (var r in new[]
            {
                new Vector3(24.6f, 39.0f, 3.8f),
                new Vector3(28.7f, 39.1f, 3.5f),
                new Vector3(26.6f, 40.6f, 4.8f),
            })
            {
                OutilsPoseT1.ModeleExistant(g,
                    "Rocher bouche de tunnel (PolyHaven)", fbxRocher,
                    AuSol(r.x, r.y, r.z * 0.24f), r.z,
                    (r.x * 41f + r.y * 17f) % 360f, matRocher);
                Compter(compteurs, "rochers tunnel dérivation");
            }

            // --- Panneau lateral sud-est du sentier (PositionPanneau
            // Vanne 28,9/23,0), petit, face a l'arrivant du sud-ouest.
            // Iter2 : a l'ancien emplacement il bouchait plateforme,
            // volant et pelle (capture 07) ; ici il ne bouche ni la
            // vue ni l'approche, on le lit en passant a sa gauche.
            Vector3 panneau = AuSol(PositionPanneauVanne.x,
                                    PositionPanneauVanne.y);
            OutilsPoseT1.Cylindre(g, "Poteau panneau vanne",
                panneau + Vector3.up * 0.85f, 0.06f, 1.7f, matBoisSombre);
            OutilsPoseT1.Boite(g, "Planche panneau vanne (bois)",
                panneau + new Vector3(0f, 1.45f, 0f),
                new Vector3(1.15f, 0.5f, 0.08f), matPlanches, -140f, 0f,
                false);

            var vanne = groupe.AddComponent<VanneRiviereT2>();
            vanne.eauRiviere = eau;
            vanne.rideauCascade = cascade != null && cascade.Length > 0
                ? cascade[0] : null;
            vanne.rocherGrotte = cascade != null && cascade.Length > 1
                && cascade[1] != null ? cascade[1].transform : null;
            vanne.volantVanne = volant.transform;
            vanne.niveauNormal = NiveauEau;
            // Cristal du lit : retrouve par nom, inactifs inclus
            // (GameObject.Find ne voit pas les objets inactifs).
            foreach (var t in parent.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Cristal ancien du lit"))
                    vanne.cristalLit = t.gameObject;
            Compter(compteurs, "vanne détournable (écluse intégrée)");
            return vanne;
        }

        // Mur pierre entre deux points au sol (aile d'ecluse) : centre au
        // relief moyen, base enterree, yaw deduit du segment.
        static void MurEntre(Transform parent, string nom, Vector2 a,
                             Vector2 b, float hauteur, Material materiau)
        {
            Vector2 milieu = (a + b) * 0.5f;
            float y = Mathf.Min(HauteurLocale(a.x, a.y),
                                HauteurLocale(b.x, b.y));
            float yaw = -Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            OutilsPoseT1.Boite(parent, nom,
                new Vector3(milieu.x, y + hauteur * 0.5f - 0.45f, milieu.y),
                new Vector3(Vector2.Distance(a, b) + 0.7f, hauteur, 0.85f),
                materiau, yaw);
        }

        // Segment de chenal en 3 terrasses suivant le relief.
        // Iter2 : l'ancien lit plat unique (moyenne des deux bouts,
        // 2,3 m de large, ton sur ton) etait enterre par le versant
        // cote amont et invisible depuis la plateforme. Chaque
        // terrasse lit le relief en son centre, lit elargi a 3,0 m
        // de terre mouillee sombre depassant de 0,06 m, et porte une
        // flaque residuelle (eau existante) DANS le lit : meme vanne
        // detournee et lit de riviere sec, le canal raconte la
        // derivation. Flaques jamais sur l'herbe (largeur 1,45 m
        // centree dans le lit de 3,0 m).
        static void SegmentCanal(Transform parent, Vector2 a, Vector2 b,
                                 Material matLit, Material matEau)
        {
            float yaw = -Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
            float longueur = Vector2.Distance(a, b);
            const int terrasses = 3;
            for (int i = 0; i < terrasses; i++)
            {
                Vector2 milieu = Vector2.Lerp(a, b,
                    (i + 0.5f) / terrasses);
                float y = HauteurLocale(milieu.x, milieu.y);
                float pas = longueur / terrasses + 0.35f;
                OutilsPoseT1.Boite(parent,
                    "Lit canal de dérivation (terre mouillée, terrasse)",
                    new Vector3(milieu.x, y - 0.19f, milieu.y),
                    new Vector3(pas, 0.5f, 3.0f), matLit, yaw, 0f,
                    false, false);
                OutilsPoseT1.Boite(parent,
                    "Flaque résiduelle canal de dérivation",
                    new Vector3(milieu.x, y + 0.085f, milieu.y),
                    new Vector3(pas * 0.72f, 0.05f, 1.45f), matEau,
                    yaw, 0f, false, false);
            }
        }

        static void Compter(Dictionary<string, int> c, string nom)
        { if (c != null) c[nom] = c.ContainsKey(nom) ? c[nom] + 1 : 1; }
    }
}
