// Aubelia Online — Blueprint pilote Z1 Val de Givre, amélioration v2
// volet DENSITÉ / HORIZON / MAISONS / DÉCOR VIVANT (2026-12-17).
// Fichier compagnon de BlueprintPiloteZ1T1.cs : même classe en
// `partial`, aucun autre fichier touché. ATTENTION : la déclaration
// du fichier principal doit devenir
// `public static partial class BlueprintPiloteZ1T1` pour compiler.
// Réponse au retour de Dave sur la capture v1 (neige plate jaune,
// maisons aux toits bleus au loin, pins verts saturés, horizon pâle
// lime, vide) : horizon froid en deux rangées, grappes de rochers
// neigeux en bordures, cours vivantes autour de l'auberge / forge /
// fontaine, micro-scènes supplémentaires le long de la route.
// Règles blueprint respectées : prefabs existants (section 1)
// seulement, aucun design par primitives, échelle uniforme via
// Poser, ancrage par bounds, place 48x32 centrée (-50,20) dégagée
// au centre, chemins dégagés (Exclu = place + ancrages 11 m +
// chemins 6 m), clairières des packs monstres gardées dégagées
// (PresPack ci-dessous), horizon Mountain_L_LOD sans colliders,
// sud bas pour la caméra basse, cast shadows off sous 4 m,
// BatchingStatic + instancing posés par Poser, flags intacts.
using UnityEngine;
using UnityEngine.Rendering;

namespace Aubelia.Blueprint.Editor
{
    public static partial class BlueprintPiloteZ1T1
    {
        const string Hovl =
            "Assets/Hovl Studio/Magic effects pack/Prefabs/";
        const string Candles =
            "Assets/UnityTechnologies/ParticlePack/EffectExamples/" +
            "Misc Effects/Prefabs/Candles.prefab";

        // ---------------------------------------------------------
        // 1. Horizon v2 : deux rangées de pics nord/est/ouest
        //    recolorées froid (le lime pâle de la v1 disparaît),
        //    sud bas et loin, arche Stonehenge en repère près du
        //    gate est, tour de guet en bordure nord-ouest de la
        //    place. Les pics v1 restent : la rangée A s'intercale
        //    entre eux, la rangée B, plus loin et plus pâle
        //    (perspective atmosphérique), ferme le fond.
        // ---------------------------------------------------------
        static void HorizonV2(Transform parent)
        {
            var groupe = Groupe(parent, "Horizon v2 (2 rangées, froid)");
            var froid = new Color(0.62f, 0.70f, 0.85f);
            var froidLointain = new Color(0.70f, 0.77f, 0.90f);
            // x, z, hauteur cible, indice Mountain_L (01..20).
            // Poser(horizon:true) borne la largeur à 190 m et
            // enfonce de 2 m : la hauteur réelle suit la tuile,
            // jamais d'écrasement.
            var rangeeA = new[]
            {
                new Vector4(-115f, 115f, 56f, 7f),
                new Vector4(-25f, 142f, 64f, 9f),
                new Vector4(75f, 126f, 58f, 11f),
                new Vector4(150f, 82f, 52f, 13f),
                new Vector4(-168f, 58f, 50f, 15f),
                new Vector4(178f, 16f, 48f, 17f),
            };
            var rangeeB = new[]
            {
                new Vector4(-162f, 168f, 78f, 8f),
                new Vector4(-58f, 196f, 88f, 10f),
                new Vector4(46f, 202f, 82f, 12f),
                new Vector4(142f, 168f, 74f, 14f),
                new Vector4(208f, 88f, 66f, 16f),
                new Vector4(-212f, 72f, 68f, 18f),
                new Vector4(218f, -12f, 52f, 19f),
            };
            // Sud : bas et loin, la caméra basse garde son ciel.
            var sud = new[]
            {
                new Vector4(-92f, -152f, 26f, 20f),
                new Vector4(112f, -146f, 24f, 3f),
            };
            PoserPics(groupe, rangeeA, froid);
            PoserPics(groupe, rangeeB, froidLointain);
            PoserPics(groupe, sud, froid);

            // Repère secondaire près du gate est (64,32) : arche
            // Stonehenge enneigée à ~20 m au nord du chemin,
            // hors axe, hors demi-transition T1 (x 50-74, z 25-40).
            // V11 : Stonehenge/tour/Flat vivent dans le groupe
            // Horizon — leurs colliders (4 mesurés) sont
            // désactivés à l'application (réversible, logué),
            // comme les Mountain_L. Horizon = silhouette, pas
            // obstacle invisible.
            DesactiverCollidersHorizon(PoserPetit(groupe,
                Rocks + "Aubelia_Stonehenge_Snow_Rock_1.prefab",
                54f, 50f, 6.5f, 200f));
            DesactiverCollidersHorizon(PoserPetit(groupe,
                Rocks + "Aubelia_Stonehenge_Snow_Rock_4.prefab",
                60.5f, 52f, 4.5f, 155f));

            // Tour de guet en bordure nord-ouest de la place
            // (-70,38) : repère vertical de Givreval, teinte claire
            // pour ne pas reprendre les toits bleus saturés.
            var tour = Poser(groupe, Fantasy +
                "CC0_KenneyCastleKit_tower-square-roof.prefab",
                -70f, 38f, 16f, 0f, false);
            if (tour != null) Teinter(tour, new Color(0.88f, 0.89f, 0.92f));
            DesactiverCollidersHorizon(tour);
            DesactiverCollidersHorizon(PoserPetit(groupe,
                Rocks + "Aubelia_Flat_Snow_Rock_5.prefab",
                -73f, 41f, 1.2f, 35f));
        }

        static void DesactiverCollidersHorizon(GameObject go)
        {
            if (go == null) return;
            int n = 0;
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
                if (c.enabled) { c.enabled = false; n++; }
            if (n > 0)
            {
                EnregistrerModifications(go);
                Debug.Log("[Blueprint Z1 v11] Horizon non-Mountain " +
                    go.name + " : " + n + " collider(s) désactivé(s) " +
                    "(silhouette d'horizon, réversible).");
            }
        }

        static void PoserPics(Transform groupe, Vector4[] pics, Color teinte)
        {
            foreach (var p in pics)
            {
                var go = Poser(groupe,
                    Rocks + "Aubelia_Mountain_L_" +
                    ((int)p.w).ToString("00") + "_LOD.prefab",
                    p.x, p.y, p.z,
                    Mathf.Atan2(-p.x, -p.y) * Mathf.Rad2Deg, true);
                if (go == null) continue;
                foreach (var c in go.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.Off;
                Teinter(go, teinte);
            }
        }

        // ---------------------------------------------------------
        // 2. Densité v2 : grappes de rochers neigeux en bordures
        //    (un gros + satellites, jamais un semis uniforme),
        //    arbres dénudés et buissons secs supplémentaires,
        //    SweetFlag gelés aux portails, VFX neige bornés.
        //    Chaque membre de grappe repasse Exclu (place,
        //    ancrages 11 m, chemins 6 m > les 5 m demandés) et
        //    PresPack (clairières monstres / portails / spawn).
        // ---------------------------------------------------------
        static void DensiteV2(Transform parent)
        {
            var groupe = Groupe(parent, "Densité v2 bordures (grappes)");
            var rng = new System.Random(2717);
            // Centres de grappes : bandes nord/sud, flancs
            // ouest/est, bordures de chemin décalées.
            float[,] centres =
            {
                { -66f, 44f }, { -44f, 45f }, { -20f, 43f },
                { 2f, 44f }, { 24f, 43f }, { 46f, 45f }, { 68f, 43f },
                { -64f, -42f }, { -40f, -43f }, { -16f, -42f },
                { 2f, -44f }, { 28f, -43f }, { 58f, -42f }, { 74f, -40f },
                { -78f, -18f }, { -78f, 0f }, { 76f, 8f }, { 74f, -16f },
                { -36f, -34f }, { -16f, -34f }, { 4f, -6f },
                { 18f, 14f }, { 20f, -14f }, { 52f, -6f },
            };
            // V4 : Sharp/Flat seulement. Block/Square/Tile =
            // dalles modulaires blanches volantes (Dave 12 h 27).
            string[] familles = { "Sharp", "Flat" };
            for (int i = 0; i < centres.GetLength(0); i++)
            {
                int membres = 3 + (i % 2);   // grappes de 3-4
                for (int j = 0; j < membres; j++)
                {
                    float angle = j * 2.4f + (float)rng.NextDouble();
                    float rayon = j == 0 ? 0f
                        : 1.6f + (float)rng.NextDouble() * 1.4f;
                    float x = centres[i, 0] + Mathf.Cos(angle) * rayon;
                    float z = centres[i, 1] + Mathf.Sin(angle) * rayon;
                    if (Exclu(x, z) || PresPack(x, z)) continue;
                    string famille = familles[(i + j) % familles.Length];
                    // Numérotation : Sharp 1-11, Flat 1-12
                    // (comptes réels des prefabs sur le PC).
                    int n = 1 + rng.Next(famille == "Sharp" ? 11 : 12);
                    float hauteur = j == 0
                        ? 2.4f + (float)rng.NextDouble() * 1.1f
                        : 0.7f + (float)rng.NextDouble() * 1.3f;
                    PoserPetit(groupe, Rocks + "Aubelia_" + famille +
                        "_Snow_Rock_" + n + ".prefab", x, z, hauteur,
                        (float)rng.NextDouble() * 360f);
                }
            }

            // 10 arbres dénudés supplémentaires en bordures,
            // teinte froide légère (contre les verts saturés).
            float[,] arbres =
            {
                { -74f, 42f }, { -34f, 44f }, { -8f, 42f },
                { 14f, 45f }, { 38f, 42f }, { 72f, 44f },
                { -70f, -40f }, { -16f, -44f }, { 22f, -44f },
                { 66f, -38f },
            };
            for (int i = 0; i < arbres.GetLength(0); i++)
            {
                var arbre = Poser(groupe, Repli +
                    "Aubelia_EA03_Nature_Tree_06b_PRE.prefab",
                    arbres[i, 0], arbres[i, 1],
                    5.5f + (i % 3) * 0.9f, i * 47f, false);
                if (arbre != null)
                    Teinter(arbre, new Color(0.82f, 0.85f, 0.92f));
            }

            // 10 buissons secs, teinte chaude désaturée.
            float[,] buissons =
            {
                { -60f, 42f }, { -14f, 40f }, { 6f, 41f },
                { 30f, 44f }, { 56f, 40f }, { -52f, -40f },
                { -6f, -40f }, { 36f, -40f }, { 70f, -30f },
                { -76f, -6f },
            };
            for (int i = 0; i < buissons.GetLength(0); i++)
            {
                var buisson = PoserPetit(groupe, Repli +
                    "Aubelia_EA03_Nature_Bush_04a_PRE.prefab",
                    buissons[i, 0], buissons[i, 1],
                    0.9f + (i % 3) * 0.2f, i * 53f);
                if (buisson != null)
                    Teinter(buisson, new Color(0.85f, 0.78f, 0.66f));
            }

            // SweetFlag gelés : touffes aux portails sud, au gate
            // est (côté vapeur T1) et près du spawn ouest.
            float[,] roseaux =
            {
                { -33f, -38f }, { -31.8f, -39f },
                { 40f, -44f }, { 41.2f, -45f },
                { 74f, 23f }, { 75.2f, 24f }, { 74f, 41f },
                { -78f, -19f },
            };
            for (int i = 0; i < roseaux.GetLength(0); i++)
            {
                var touffe = PoserPetit(groupe, Repli +
                    "Aubelia_EA03_Nature_SweetFlag_01a_PRE.prefab",
                    roseaux[i, 0], roseaux[i, 1],
                    1.1f + (i % 2) * 0.3f, i * 61f);
                if (touffe != null)
                    Teinter(touffe, new Color(0.78f, 0.86f, 0.92f));
            }

            // V6 tour complet : Snow AOE retiré. C'est un effet
            // de sort au sol, pas une neige météo ; aucun effet de
            // sort en décor de monde (règle Dave). Neige tombante
            // dédiée = manquante au blueprint, nommée, pas simulée
            // par un AoE.

            // V5 : Freeze circle au gate est retiré. Le vrai
            // changement de zone a déjà son cercle animé runtime ;
            // un second cercle de sort au sol lisait comme un
            // effet étrange permanent (capture Dave 12 h 33).

            // Micro-repère rocher au sud-ouest, visible depuis
            // le chemin du spawn. V5 : Crystal effect blue retiré
            // (halo bleu de sort, pas un décor de monde).
            PoserPetit(groupe, Rocks + "Aubelia_Flat_Snow_Rock_8.prefab",
                -44f, -36f, 1f, 20f);
        }

        // ---------------------------------------------------------
        // 3. Maisons v2 : cours vivantes en bordure de place.
        //    Auberge (-62,26) cour ouest/sud, forge (-36,24) cour
        //    est/sud, fontaine (-50,12) anneau de bancs/bannières.
        //    Centre de la place (x -56..-44, z 16..30) laissé
        //    entièrement dégagé ; Exclu n'est donc pas appliqué
        //    ici, les positions sont choisies à la main en bordure.
        // ---------------------------------------------------------
        static void MaisonsV2(Transform parent)
        {
            var groupe = Groupe(parent, "Maisons v2 cours vivantes");

            // --- Auberge : clôture ouest, réserves, enseigne.
            PoserPetit(groupe, Repli + "Aubelia_EA03_Fence_Plank_02a_PRE.prefab",
                -71f, 20f, 1.1f, 90f);
            PoserPetit(groupe, Repli + "Aubelia_EA03_Fence_Plank_02b_PRE.prefab",
                -71f, 23.2f, 1.1f, 90f);
            PoserPetit(groupe, Repli + "Aubelia_EA03_Fence_Plank_02c_PRE.prefab",
                -71f, 26.4f, 1.1f, 90f);
            PoserPetit(groupe, Repli + "Aubelia_EA03_Fence_Plank_02d_PRE.prefab",
                -71f, 29.6f, 1.1f, 90f);
            PoserPetit(groupe, Village + "Aubelia_Wooden_Barrel_URP.prefab",
                -68f, 19f, 1f, 0f);
            PoserPetit(groupe, Village + "Aubelia_Wooden_Barrel_URP.prefab",
                -66.8f, 18.2f, 1f, 40f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                -69.5f, 17.5f, 0.9f, 15f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Bag.prefab",
                -65.5f, 19.5f, 0.7f, -20f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_FarmCrate_Apple.prefab",
                -64f, 18f, 0.8f, 10f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Barrel_Apples.prefab",
                -62.5f, 17.2f, 0.9f, 0f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Bench.prefab",
                -58f, 19.5f, 0.8f, 180f);
            // Bannière reculée : à 2,56 m de Mira, elle mangeait
            // son poste d'interaction.
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Banner_1.prefab",
                -60f, 22f, 2.6f, 180f);
            // V6 : Lantern_Wall retirée — modèle mural posé au sol
            // = illogique, aucun mur d'appui prouvé à cet endroit.

            // --- Forge : clôture est, enclume et armes dehors.
            PoserPetit(groupe, Repli + "Aubelia_EA03_Fence_Plank_02a_PRE.prefab",
                -29f, 20f, 1.1f, 90f);
            PoserPetit(groupe, Repli + "Aubelia_EA03_Fence_Plank_02b_PRE.prefab",
                -29f, 23.2f, 1.1f, 90f);
            PoserPetit(groupe, Repli + "Aubelia_EA03_Fence_Plank_02c_PRE.prefab",
                -29f, 26.4f, 1.1f, 90f);
            PoserPetit(groupe, Village + "Aubelia_Anvil_URP.prefab",
                -31.5f, 21.5f, 0.9f, 30f);
            PoserPetit(groupe, Village + "Aubelia_Weapon_Stand_URP.prefab",
                -30.5f, 25.5f, 1.6f, -90f);
            PoserPetit(groupe, Village + "Aubelia_Shield_URP.prefab",
                -32.5f, 19f, 1.1f, 160f);
            PoserPetit(groupe, Village + "Aubelia_Spear_URP.prefab",
                -30f, 18.5f, 2.2f, 20f);
            PoserPetit(groupe, Village + "Aubelia_Wooden_Barrel_URP.prefab",
                -33f, 27.5f, 1f, 0f);
            PoserPetit(groupe, Repli +
                "Aubelia_EA03_Prop_Container_Crate_01a_PRE.prefab",
                -31f, 28.5f, 0.9f, -15f);
            PoserPetit(groupe, Village + "Aubelia_Stump_A_URP.prefab",
                -34f, 18f, 0.7f, 0f);

            // --- Fontaine : bancs face à l'eau, bannières en
            //     bordure sud de la place, marché de pommes.
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Bench.prefab",
                -42f, 12f, 0.8f, -90f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Bench.prefab",
                -58f, 12f, 0.8f, 90f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Banner_1.prefab",
                -57f, 17f, 2.6f, 180f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Banner_1.prefab",
                -43f, 17f, 2.6f, 180f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Barrel_Apples.prefab",
                -42.5f, 5.5f, 0.9f, 0f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_FarmCrate_Apple.prefab",
                -56f, 7f, 0.8f, -10f);
            PoserPetit(groupe, Village + "Aubelia_Wooden_Bucket_URP.prefab",
                -43.5f, 9.5f, 0.55f, 0f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Cauldron.prefab",
                -52f, 5.5f, 0.9f, 0f);
            // Clôture basse au sud, passage central x=-50 libre.
            PoserPetit(groupe, Repli + "Aubelia_EA03_Fence_Plank_02d_PRE.prefab",
                -54f, 5.5f, 1.1f, 0f);
            PoserPetit(groupe, Repli + "Aubelia_EA03_Fence_Plank_02a_PRE.prefab",
                -43f, 4f, 1.1f, 0f);

            // --- Rochers de neige aux bases des maisons et de la
            //     fontaine : la neige s'accumule aux murs.
            float[,] bases =
            {
                { -69f, 32.5f }, { -55f, 32.5f }, { -64f, 33f },
                { -42f, 29f }, { -40f, 16.5f }, { -33f, 30.5f },
                { -58f, 33f }, { -38f, 31f },
            };
            for (int i = 0; i < bases.GetLength(0); i++)
                PoserPetit(groupe, Rocks + "Aubelia_" +
                    (i % 2 == 0 ? "Flat" : "Sharp") +
                    "_Snow_Rock_" + (2 + i) + ".prefab",
                    bases[i, 0], bases[i, 1], 0.6f + (i % 3) * 0.2f,
                    i * 43f);
        }

        // ---------------------------------------------------------
        // 4. Micro-scènes v2 : 4 scènes supplémentaires le long du
        //    chemin principal, hors axe (8-14 m), espacées
        //    d'environ 45 m d'arc de route, 5-7 props chacune.
        //    Elles complètent les 3 scènes v1 (convoi spawn,
        //    fumoir Givreval, camp mineur sud).
        // ---------------------------------------------------------
        static void MicroScenesV2(Transform parent)
        {
            var groupe = Groupe(parent, "Micro-scènes v2 (règle 45 m)");

            // Camp de voyageurs au sud du chemin (-38,-37),
            // bougies et chaudron : halte avant Givreval.
            var bougies = PoserPetit(groupe, Candles,
                -38f, -37f, 0f, 0f);
            if (bougies != null) BornerVfx(bougies, 60);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Cauldron.prefab",
                -36.8f, -36.2f, 0.9f, 0f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Bench.prefab",
                -39.5f, -35.8f, 0.8f, 140f);
            PoserPetit(groupe, Village + "Aubelia_Stump_A_URP.prefab",
                -37f, -38.5f, 0.7f, 0f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Bag.prefab",
                -39.8f, -37.8f, 0.7f, 25f);
            PoserPetit(groupe, Village + "Aubelia_Wooden_Barrel_URP.prefab",
                -36f, -38f, 1f, 0f);

            // Autel Stonehenge miniature à l'est du coude du
            // chemin (-6,-10) : pierres dressées et bougies.
            PoserPetit(groupe, Rocks + "Aubelia_Stonehenge_Snow_Rock_3.prefab",
                -15.5f, -19f, 2.4f, 30f);
            PoserPetit(groupe, Rocks + "Aubelia_Stonehenge_Snow_Rock_5.prefab",
                -12.5f, -19.5f, 1.9f, -40f);
            PoserPetit(groupe, Rocks + "Aubelia_Flat_Snow_Rock_6.prefab",
                -14f, -20.5f, 0.7f, 10f);
            // V5 : Crystal effect blue de l'autel retiré (halo
            // bleu étrange près des bougies, capture Dave).
            var bougiesAutel = PoserPetit(groupe, Candles,
                -13f, -16.8f, 0f, 0f);
            if (bougiesAutel != null) BornerVfx(bougiesAutel, 60);

            // Convoi marchand au nord de la route de l'est
            // (12,38) : charrette, tonneaux, coffre, lance de garde.
            PoserPetit(groupe, Village + "Aubelia_Wooden_Cart_URP.prefab",
                12f, 38f, 1.5f, 75f);
            PoserPetit(groupe, Village + "Aubelia_Wooden_Barrel_URP.prefab",
                14.5f, 36.5f, 1f, 0f);
            PoserPetit(groupe, Village + "Aubelia_Wooden_Barrel_URP.prefab",
                15.3f, 37.8f, 1f, 55f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                10f, 35.8f, 0.9f, 20f);
            PoserPetit(groupe, Repli +
                "Aubelia_EA03_Prop_Container_Chest_02a_PRE.prefab",
                13.8f, 40f, 0.9f, -30f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Bag.prefab",
                9.2f, 39.5f, 0.7f, -15f);
            PoserPetit(groupe, Village + "Aubelia_Spear_URP.prefab",
                16f, 39.5f, 2.2f, 10f);

            // Halte de mineur au sud du gate (72,18) : poêle,
            // coffre et réserves avant les Cols de Vapeur.
            PoserPetit(groupe, Repli +
                "Aubelia_EA03_Prop_Container_Crate_01a_PRE.prefab",
                72f, 18f, 0.9f, 10f);
            PoserPetit(groupe, Village + "Aubelia_Wooden_Bucket_URP.prefab",
                73.5f, 17f, 0.55f, 0f);
            PoserPetit(groupe, Village + "Aubelia_Stump_A_URP.prefab",
                71f, 16.2f, 0.7f, 0f);
            PoserPetit(groupe, Repli +
                "Aubelia_EA03_Prop_House_Stove_01b_PRE.prefab",
                74f, 19.5f, 1.1f, -30f);
            PoserPetit(groupe, Repli +
                "Aubelia_EA03_Prop_Container_Chest_02a_PRE.prefab",
                70.5f, 19.8f, 0.9f, 35f);
            PoserPetit(groupe, Repli +
                "Aubelia_EA03_Prop_Container_Barrel_01d_PRE.prefab",
                73f, 20.8f, 1f, 0f);
        }

        // ---------------------------------------------------------
        // 5. Récoltes visibles v7 (Dave 2026-12-17 13 h 10 :
        //    « Ca prendrais un minerais pour tout les points de
        //    même »). Cause : PoseSystemesT4 ne pose qu'un
        //    interactable invisible aux ancrages poi_recolte_*.
        //    Aucun prefab minerai/cristal/cuir dédié n'existe sur
        //    le PC hors effets de sort Hovl (interdits en décor) :
        //    gisements composés de rochers existants recolorés +
        //    props logiques, centrés sur l'ancrage exact, IDs et
        //    flags de récolte intacts, portée E 3,6 m dégagée.
        // ---------------------------------------------------------
        static void RecoltesVisuelles(Transform parent)
        {
            var groupe = Groupe(parent,
                "Récoltes visibles (minerai/cuir/cristal)");

            // Minerai (-16,0) : filon sombre bleu-gris qui se
            // détache de la neige, satellites, base plate, caisse
            // et seau de mineur en bordure du parvis tassé.
            var minerai = PoserPetit(groupe,
                Rocks + "Aubelia_Sharp_Rock_6.prefab",
                -16f, 0f, 1.55f, 25f);
            if (minerai != null)
            {
                minerai.name = "Gisement minerai visible " +
                    "(poi_recolte_minerai_1)";
                Teinter(minerai, new Color(0.36f, 0.42f, 0.54f));
            }
            var sat1 = PoserPetit(groupe,
                Rocks + "Aubelia_Sharp_Rock_3.prefab",
                -17.4f, -0.9f, 0.8f, 140f);
            if (sat1 != null)
                Teinter(sat1, new Color(0.42f, 0.48f, 0.60f));
            var sat2 = PoserPetit(groupe,
                Rocks + "Aubelia_Sharp_Rock_9.prefab",
                -14.7f, 0.8f, 0.65f, -60f);
            if (sat2 != null)
                Teinter(sat2, new Color(0.40f, 0.46f, 0.58f));
            PoserPetit(groupe, Rocks + "Aubelia_Flat_Rock_4.prefab",
                -16.2f, 1.6f, 0.45f, 70f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                -18.6f, 1.9f, 0.9f, 15f);
            PoserPetit(groupe, Village +
                "Aubelia_Wooden_Bucket_URP.prefab",
                -13.9f, -1.8f, 0.55f, 0f);
            PoserPetit(groupe, Village + "Aubelia_Stump_A_URP.prefab",
                -18.2f, -1.6f, 0.7f, 0f);

            // Cuir (28,-12) : rack de séchage de chasseur —
            // clôture-étendoir centrée sur l'ancrage, sac teinté
            // cuir tanné, lance, souche, tonneau, buisson sec.
            var rack = PoserPetit(groupe, Repli +
                "Aubelia_EA03_Fence_Plank_02a_PRE.prefab",
                28f, -12f, 1.15f, 0f);
            if (rack != null)
                rack.name = "Rack cuir visible (poi_recolte_cuir_2)";
            PoserPetit(groupe, Repli +
                "Aubelia_EA03_Fence_Plank_02c_PRE.prefab",
                28f, -12.9f, 1.15f, 0f);
            var sac = PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Bag.prefab",
                28f, -11.1f, 0.75f, -15f);
            if (sac != null)
                Teinter(sac, new Color(0.62f, 0.45f, 0.30f));
            PoserPetit(groupe, Village + "Aubelia_Spear_URP.prefab",
                29.8f, -11.4f, 2.2f, 10f);
            PoserPetit(groupe, Village + "Aubelia_Stump_A_URP.prefab",
                26.4f, -10.8f, 0.7f, 0f);
            PoserPetit(groupe, Village +
                "Aubelia_Wooden_Barrel_URP.prefab",
                30.1f, -13.2f, 1f, 0f);
            var buisson = PoserPetit(groupe, Repli +
                "Aubelia_EA03_Nature_Bush_04a_PRE.prefab",
                25.9f, -13.4f, 0.95f, 40f);
            if (buisson != null)
                Teinter(buisson, new Color(0.85f, 0.78f, 0.66f));

            // Cristal (48,-20) : éclats de glace bleutés dressés
            // (rochers neigeux recolorés, aucun effet de sort),
            // base plate, roseaux gelés, caisse de récolte.
            var cristal = PoserPetit(groupe,
                Rocks + "Aubelia_Sharp_Snow_Rock_7.prefab",
                48f, -20f, 1.7f, -20f);
            if (cristal != null)
            {
                cristal.name = "Cristal visible " +
                    "(poi_recolte_cristal_3)";
                Teinter(cristal, new Color(0.58f, 0.80f, 1.0f));
            }
            var eclat1 = PoserPetit(groupe,
                Rocks + "Aubelia_Sharp_Snow_Rock_2.prefab",
                46.8f, -20.8f, 0.95f, 110f);
            if (eclat1 != null)
                Teinter(eclat1, new Color(0.66f, 0.85f, 1.0f));
            var eclat2 = PoserPetit(groupe,
                Rocks + "Aubelia_Sharp_Snow_Rock_10.prefab",
                49.3f, -19.2f, 0.75f, -80f);
            if (eclat2 != null)
                Teinter(eclat2, new Color(0.62f, 0.83f, 1.0f));
            PoserPetit(groupe,
                Rocks + "Aubelia_Flat_Snow_Rock_9.prefab",
                48.1f, -18.5f, 0.5f, 30f);
            var roseau = PoserPetit(groupe, Repli +
                "Aubelia_EA03_Nature_SweetFlag_01a_PRE.prefab",
                45.9f, -18.9f, 1.15f, 20f);
            if (roseau != null)
                Teinter(roseau, new Color(0.78f, 0.86f, 0.92f));
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                50.3f, -21.3f, 0.9f, -20f);
            PoserPetit(groupe, Village +
                "Aubelia_Wooden_Bucket_URP.prefab",
                46.2f, -21.9f, 0.55f, 0f);
        }

        // ---------------------------------------------------------
        // 6. Parvis de portails v7 (Dave 13 h 10 : « pas juste
        //    faire des places un peu dans le vide de même »).
        //    Chaque seuil reçoit un décor logique en bordure —
        //    bannière, banc, réserves, clôtures, rochers,
        //    roseaux — centre de marche et cercle de zone
        //    toujours dégagés, chemin tassé continu jusqu'à
        //    l'arche (alphamap v7).
        // ---------------------------------------------------------
        static void ParvisPortails(Transform parent)
        {
            var groupe = Groupe(parent,
                "Parvis portails (places logiques)");

            // Lac Miroir (-24,-36), approche par le nord :
            // halte de pêcheur, banc face au lac, réserves.
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Banner_1.prefab",
                -29.5f, -31.5f, 2.6f, 180f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Bench.prefab",
                -18.8f, -31.8f, 0.8f, 180f);
            PoserPetit(groupe, Repli +
                "Aubelia_EA03_Fence_Plank_02b_PRE.prefab",
                -30f, -34.5f, 1.1f, 90f);
            PoserPetit(groupe, Repli +
                "Aubelia_EA03_Fence_Plank_02d_PRE.prefab",
                -18f, -34.5f, 1.1f, 90f);
            PoserPetit(groupe, Village +
                "Aubelia_Wooden_Barrel_URP.prefab",
                -29.2f, -29.8f, 1f, 0f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                -28.2f, -28.9f, 0.9f, 20f);
            PoserPetit(groupe, Village +
                "Aubelia_Wooden_Bucket_URP.prefab",
                -19.3f, -30.2f, 0.55f, 0f);
            var roseauLac = PoserPetit(groupe, Repli +
                "Aubelia_EA03_Nature_SweetFlag_01a_PRE.prefab",
                -30.5f, -37.5f, 1.2f, 0f);
            if (roseauLac != null)
                Teinter(roseauLac, new Color(0.78f, 0.86f, 0.92f));
            PoserPetit(groupe,
                Rocks + "Aubelia_Flat_Snow_Rock_3.prefab",
                -17.8f, -37.8f, 0.9f, 45f);

            // Crevasse de Givre (48,-36), approche par le nord :
            // camp de mineur, poêle, lance, réserves.
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Banner_1.prefab",
                53.5f, -31.5f, 2.6f, 180f);
            PoserPetit(groupe, Repli +
                "Aubelia_EA03_Prop_House_Stove_01b_PRE.prefab",
                42.8f, -31.8f, 1.1f, -30f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                52.6f, -30f, 0.9f, -15f);
            PoserPetit(groupe, Village +
                "Aubelia_Wooden_Barrel_URP.prefab",
                53.8f, -29.2f, 1f, 0f);
            PoserPetit(groupe, Village + "Aubelia_Spear_URP.prefab",
                43.6f, -30f, 2.2f, 15f);
            PoserPetit(groupe, Village + "Aubelia_Stump_A_URP.prefab",
                42.2f, -33.5f, 0.7f, 0f);
            PoserPetit(groupe, Repli +
                "Aubelia_EA03_Fence_Plank_02a_PRE.prefab",
                42f, -34.5f, 1.1f, 90f);
            PoserPetit(groupe, Repli +
                "Aubelia_EA03_Fence_Plank_02c_PRE.prefab",
                54f, -34.5f, 1.1f, 90f);
            PoserPetit(groupe,
                Rocks + "Aubelia_Sharp_Snow_Rock_4.prefab",
                54.2f, -37.8f, 1.1f, -35f);

            // Retour forêt (-80,-32), approche par l'est :
            // convoi en bordure, axe z=-32 dégagé.
            PoserPetit(groupe, Village +
                "Aubelia_Wooden_Cart_URP.prefab",
                -74.5f, -26.8f, 1.5f, 80f);
            PoserPetit(groupe, Village +
                "Aubelia_Wooden_Barrel_URP.prefab",
                -72.6f, -26f, 1f, 0f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Banner_1.prefab",
                -74.5f, -37.5f, 2.6f, 90f);
            PoserPetit(groupe, Repli +
                "Aubelia_EA03_Fence_Plank_02b_PRE.prefab",
                -75f, -38.5f, 1.1f, 0f);
            PoserPetit(groupe,
                Rocks + "Aubelia_Flat_Snow_Rock_6.prefab",
                -73f, -36.8f, 0.9f, 60f);

            // Suivant Forêt profonde (80,32), approche par
            // l'ouest : halte de garde, axe z=32 dégagé.
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Banner_1.prefab",
                74.5f, 37.8f, 2.6f, -90f);
            PoserPetit(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                74.8f, 26.4f, 0.9f, 10f);
            PoserPetit(groupe, Village +
                "Aubelia_Wooden_Barrel_URP.prefab",
                73.6f, 25.6f, 1f, 0f);
            PoserPetit(groupe, Village + "Aubelia_Spear_URP.prefab",
                75.8f, 27.2f, 2.2f, -10f);
            PoserPetit(groupe, Repli +
                "Aubelia_EA03_Fence_Plank_02d_PRE.prefab",
                75f, 38.8f, 1.1f, 90f);
            PoserPetit(groupe,
                Rocks + "Aubelia_Sharp_Snow_Rock_8.prefab",
                73.2f, 36.6f, 1f, 25f);

            // Gate glace (64,32) : pierres de seuil en bordure,
            // corridor vapeur T1 et centre dégagés.
            PoserPetit(groupe,
                Rocks + "Aubelia_Flat_Snow_Rock_11.prefab",
                60.5f, 27.3f, 0.8f, 15f);
            PoserPetit(groupe,
                Rocks + "Aubelia_Flat_Snow_Rock_12.prefab",
                60.5f, 36.7f, 0.8f, -45f);

            // Jonctions de chemin : repères bas en bordure pour
            // que les changements de direction se lisent.
            PoserPetit(groupe,
                Rocks + "Aubelia_Flat_Snow_Rock_7.prefab",
                -12.6f, 19.4f, 0.85f, 30f);
            PoserPetit(groupe,
                Rocks + "Aubelia_Sharp_Snow_Rock_5.prefab",
                -31.4f, -16.8f, 1f, -25f);
            PoserPetit(groupe,
                Rocks + "Aubelia_Flat_Snow_Rock_10.prefab",
                35.4f, 26.8f, 0.85f, 55f);
            PoserPetit(groupe,
                Rocks + "Aubelia_Sharp_Snow_Rock_9.prefab",
                16.8f, -20.9f, 0.95f, 80f);
        }

        // ---------------------------------------------------------
        // 7. Passages rocheux v8 (Dave 13 h 21 : « je veux que
        //    les changements de carte avec le rond a terre soit
        //    différent, exemple a mettre dans la roche et faire
        //    comme si c'est le chemin qui continue »).
        //    Chaque seuil devient un defile : masses rocheuses
        //    existantes (Sharp/Flat/Stonehenge/cliff du blueprint
        //    section 1) des deux cotes, plus hautes vers la
        //    sortie, chemin de neige tassée prolonge au-dela
        //    (alphamap v8), centre de marche 8 m toujours libre.
        //    Le runtime ne pose plus ni rond ni arche en Z1.
        // ---------------------------------------------------------
        static int DesactiverAnciensPortailsZ1()
        {
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!t.gameObject.activeSelf) continue;
                if (SousDave(t)) continue;
                if (!t.name.StartsWith("Portail portail_") ||
                    !t.name.Contains("(piliers pierre + linteau)"))
                    continue;
                t.gameObject.SetActive(false);
                EnregistrerInstance(t.gameObject);
                n++;
            }
            return n;
        }

        static void PassagesRocheuxPortails(Transform parent)
        {
            var groupe = Groupe(parent,
                "Passages rocheux portails (chemin continue)");
            // Centre, direction de sortie, nom lisible.
            var seuils = new[]
            {
                new Vector4(-24f, -36f, 0f, -1f),
                new Vector4(48f, -36f, 0f, -1f),
                new Vector4(-80f, -32f, -1f, 0f),
                new Vector4(80f, 32f, 1f, 0f),
            };
            string[] noms =
            {
                "Lac Miroir", "Crevasse de Givre",
                "Retour forêt", "Forêt profonde",
            };
            // V9 (Dave 13 h 34, capture Lac Miroir : « supposé
            // être quoi? ») : les parois v8 lisaient comme des
            // blocs bleus plats. Cause prouvée par les dimensions
            // du catalogue : Flat_Snow_Rock = dalle de 0,1 m
            // d'épaisseur, Stonehenge = panneau vertical mince,
            // cliff Kenney = bloc à face plate, le tout teinté
            // bleu uniforme. Interdits dans les défilés.
            // Falaises naturelles = grappes de pics volumétriques
            // Sharp_Snow_Rock 5/6/8/11 (profondeur ~3 m pour
            // ~3,2 m de large) chevauchés à angles variés, sans
            // teinte : la texture neige/roche d'origine parle.
            string[] roches =
            {
                Rocks + "Aubelia_Sharp_Snow_Rock_5.prefab",
                Rocks + "Aubelia_Sharp_Snow_Rock_6.prefab",
                Rocks + "Aubelia_Sharp_Snow_Rock_8.prefab",
                Rocks + "Aubelia_Sharp_Snow_Rock_11.prefab",
            };
            // Épaules secondaires, plus basses, tournées de
            // 50-90° par rapport au pic principal : la paroi
            // devient une masse irrégulière, pas un mur.
            string[] epaules =
            {
                Rocks + "Aubelia_Sharp_Snow_Rock_11.prefab",
                Rocks + "Aubelia_Sharp_Snow_Rock_5.prefab",
                Rocks + "Aubelia_Sharp_Snow_Rock_6.prefab",
                Rocks + "Aubelia_Sharp_Snow_Rock_8.prefab",
            };

            for (int s = 0; s < seuils.Length; s++)
            {
                var centre = new Vector2(seuils[s].x, seuils[s].y);
                var sortie = new Vector2(seuils[s].z, seuils[s].w);
                var cote = new Vector2(-sortie.y, sortie.x);
                var defile = Groupe(groupe,
                    "Défilé rocheux — " + noms[s]);
                float yaw = Mathf.Atan2(sortie.x, sortie.y) *
                            Mathf.Rad2Deg;
                int compteur = 0;

                // Parois internes : 4 stations de l'approche a
                // la sortie, hauteur croissante. Lateral 7,2 m
                // avec empreinte bornee 6,5 m = bord rocheux a
                // environ 4 m de l'axe, chemin libre.
                float[] stations = { -8f, -2.7f, 2.7f, 8f };
                for (int i = 0; i < stations.Length; i++)
                    foreach (float signe in new[] { -1f, 1f })
                    {
                        var p = centre + sortie * stations[i] +
                                cote * (signe * 7.2f);
                        float hauteur = 4.4f + i * 0.65f +
                            (signe > 0f ? 0.35f : 0f);
                        PoserRocheDefile(defile,
                            roches[(compteur + s) % roches.Length],
                            p, hauteur,
                            yaw + signe * (12f + i * 7f),
                            noms[s]);
                        compteur++;
                        // Épaule chevauchée : reculée vers
                        // l'extérieur et décalée le long du
                        // passage, plus basse, angle franc.
                        var pe = centre +
                            sortie * (stations[i] + 1.6f) +
                            cote * (signe * 8.6f);
                        PoserRocheDefile(defile,
                            epaules[(compteur + s) % epaules.Length],
                            pe, hauteur * 0.68f,
                            yaw + signe * (58f + i * 11f),
                            noms[s]);
                        compteur++;
                        // Congère de neige au pied de la paroi :
                        // Flat_Snow_Rock à plat au sol (sa vraie
                        // nature, 0,35 m), bordure du chemin,
                        // jamais une paroi verticale.
                        var pc = centre +
                            sortie * (stations[i] - 0.8f) +
                            cote * (signe * 5.1f);
                        var congere = Poser(defile,
                            Rocks + "Aubelia_Flat_Snow_Rock_" +
                            (3 + (compteur % 8)) + ".prefab",
                            pc.x, pc.y, 0.35f,
                            yaw + signe * 30f, false);
                        if (congere != null)
                        {
                            congere.name = "Congère défilé " +
                                noms[s] + " — " + congere.name;
                            OmbresOff(congere);
                        }
                    }

                // Masse externe : deuxieme rang qui ferme les
                // trous entre parois et donne l'impression que
                // le passage est taille dans le massif.
                float[] stationsOuter = { -5.5f, 5.5f };
                for (int i = 0; i < stationsOuter.Length; i++)
                    foreach (float signe in new[] { -1f, 1f })
                    {
                        var p = centre + sortie * stationsOuter[i] +
                                cote * (signe * 10.4f);
                        PoserRocheDefile(defile,
                            roches[(compteur + s + 2) % roches.Length],
                            p, 6.4f + i * 1.1f,
                            yaw - signe * 18f, noms[s]);
                        compteur++;
                    }

                // Epaules de sortie : hautes, rapprochees, mais
                // centre ouvert. On voit le chemin entrer dans
                // la roche au lieu de finir sur un disque.
                foreach (float signe in new[] { -1f, 1f })
                {
                    var p = centre + sortie * 11.5f +
                            cote * (signe * 6.1f);
                    PoserRocheDefile(defile,
                        roches[(compteur + s + 1) % roches.Length],
                        p, 8f, yaw + signe * 24f, noms[s]);
                    compteur++;
                }
            }
        }

        static void PoserRocheDefile(Transform parent, string chemin,
            Vector2 position, float hauteur, float yaw, string seuil)
        {
            var go = Poser(parent, chemin, position.x, position.y,
                hauteur, yaw, false);
            if (go == null) return;
            go.name = "Roche défilé " + seuil + " — " + go.name;
            // V9 : aucune teinte. La teinte bleue v8
            // (0,78/0,84/0,94) écrasait la texture neige/roche
            // en aplat bleu — moitié du défaut « blocs bleus
            // plats » de la capture Lac Miroir.
            // Collision reelle sur les parois : on marche dans le
            // defile, pas a travers les masses qui le bordent.
            // V11 : un MeshCollider prefab existant est conservé
            // tel quel ; un collider enfant trigger minuscule ne
            // compte pas comme collision (avant, il supprimait
            // l'ajout et la paroi devenait traversable). Le
            // BoxCollider ajouté est dimensionné en espace LOCAL
            // du rocher tourné (yaw) : ses axes suivent la pose,
            // pas les axes monde des bounds.
            bool collisionReelle = false;
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
            {
                if (!c.enabled || c.isTrigger) continue;
                var bc = c.bounds;
                if (bc.size.y > 0.5f &&
                    Mathf.Max(bc.size.x, bc.size.z) > 0.5f)
                    collisionReelle = true;
            }
            if (!collisionReelle)
            {
                var b = BoundsDe(go);
                var col = go.GetComponent<BoxCollider>();
                if (col == null)
                    col = go.AddComponent<BoxCollider>();
                col.enabled = true;
                col.isTrigger = false;
                col.center = go.transform.InverseTransformPoint(
                    b.center);
                // Taille locale = bounds monde projetés sur les
                // axes locaux (right/forward du yaw), divisés par
                // l'échelle : boîte alignée sur le rocher tourné,
                // pas sur la carte.
                var droite = go.transform.right;
                var avant = go.transform.forward;
                float lx = Mathf.Abs(droite.x) * b.size.x +
                           Mathf.Abs(droite.z) * b.size.z;
                float lz = Mathf.Abs(avant.x) * b.size.x +
                           Mathf.Abs(avant.z) * b.size.z;
                var echelle = go.transform.lossyScale;
                col.size = new Vector3(
                    lx / Mathf.Max(0.01f, Mathf.Abs(echelle.x)),
                    b.size.y / Mathf.Max(0.01f, Mathf.Abs(echelle.y)),
                    lz / Mathf.Max(0.01f, Mathf.Abs(echelle.z)));
                EnregistrerModifications(go);
            }
        }

        // ---------------------------------------------------------
        // Helpers locaux v2.
        // ---------------------------------------------------------

        // Poser + cast shadows off pour tout prop sous 4 m
        // (Poser ne le fait que sous 2,2 m). hauteurCible 0 =
        // échelle native (VFX) : ombres off aussi.
        static GameObject PoserPetit(Transform parent, string chemin,
            float x, float z, float hauteurCible, float yaw)
        {
            var go = Poser(parent, chemin, x, z, hauteurCible, yaw, false);
            if (go != null && hauteurCible < 4f) OmbresOff(go);
            return go;
        }

        static void OmbresOff(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                if (r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    EnregistrerInstance(r);
                }
        }

        // Recoloration froide/sèche par clones de matériaux
        // partagés par teinte (V6) : les MaterialPropertyBlock
        // cassaient static batching ET instancing sur chaque
        // objet teinté. Aucun matériau d'origine modifié ; les
        // clones vivent dans la scène, un par (matériau, teinte).
        static readonly System.Collections.Generic.Dictionary<string, Material>
            _teintes = new System.Collections.Generic.Dictionary<string, Material>();
        static void Teinter(GameObject go, Color teinte)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string cle = mats[i].GetInstanceID() + ":" +
                        teinte.r.ToString("0.00") + "," +
                        teinte.g.ToString("0.00") + "," +
                        teinte.b.ToString("0.00");
                    Material clone;
                    if (!_teintes.TryGetValue(cle, out clone) ||
                        clone == null)
                    {
                        clone = new Material(mats[i]);
                        clone.name = mats[i].name + " (teinte Z1)";
                        if (clone.HasProperty("_BaseColor"))
                            clone.SetColor("_BaseColor", teinte);
                        if (clone.HasProperty("_Color"))
                            clone.SetColor("_Color", teinte);
                        clone.enableInstancing = true;
                        _teintes[cle] = clone;
                    }
                    mats[i] = clone;
                }
                r.sharedMaterials = mats;
                r.SetPropertyBlock(null);
                EnregistrerInstance(r);
            }
        }

        // Clairières à garder dégagées en plus d'Exclu : packs
        // monstres et élite (rayon 10 m), portails, spawn et
        // gate (rayon 7-8 m). Coordonnées de la zone Z1.
        static bool PresPack(float x, float z)
        {
            float[,] packs =
            {
                { -12f, 28f }, { 38f, 38f }, { -12f, -24f },
                { 36f, -28f }, { 12f, -36f }, { 52f, 16f },
            };
            for (int i = 0; i < packs.GetLength(0); i++)
                if (Vector2.Distance(new Vector2(x, z),
                        new Vector2(packs[i, 0], packs[i, 1])) < 10f)
                    return true;
            float[,] seuils =
            {
                { -80f, -32f }, { 80f, 32f }, { -24f, -36f },
                { 48f, -36f }, { 64f, 32f },
            };
            for (int i = 0; i < seuils.GetLength(0); i++)
                if (Vector2.Distance(new Vector2(x, z),
                        new Vector2(seuils[i, 0], seuils[i, 1])) < 7f)
                    return true;
            return Vector2.Distance(new Vector2(x, z),
                new Vector2(-72f, -28f)) < 8f;
        }
    }
}
