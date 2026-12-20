// Aubelia Online — Blueprint lot A, décor logique (2026-12-17) :
// récoltes visibles aux ancrages pickup existants, territoires
// animaux lisibles (une espèce par pack, habitat en bordure de
// clairière, centre de combat dégagé), parvis de chemins habités
// (props en bordure, axe de marche libre), aucun effet de sort
// en décor, ré-ancrage des props flottants. Prefabs existants
// section 1 seulement, aucun gameplay inventé : là où aucun
// ancrage récolte n'existe (T1), on rend les POI existants
// lisibles sans créer de point de récolte.
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.Blueprint.Editor
{
    public static partial class BlueprintLotA
    {
        // ------------------------------------------------ récoltes
        sealed class Recolte
        {
            public string Ancrage, Nom, Genre;
            public float X, Z;
        }

        static Recolte[] RecoltesDeLaCarte()
        {
            switch (_carte.Id)
            {
                case "t1": return new[]
                {
                    // Aucun ancrage récolte T1 : POI existants
                    // rendus lisibles, aucun gameplay créé.
                    new Recolte { Ancrage = "poi_amas_rochers",
                        Nom = "Amas de rochers (pierre lisible)",
                        Genre = "minerai", X = 30f, Z = -85f },
                    new Recolte { Ancrage = "poi_grand_chene",
                        Nom = "Grand chêne (bois lisible)",
                        Genre = "bois", X = -30f, Z = -111f },
                };
                case "foret": return new[]
                {
                    new Recolte { Ancrage = "poi_cristal_lit_asseche",
                        Nom = "Cristal ancien (lit asséché)",
                        Genre = "cristal", X = 33f, Z = -24f },
                    new Recolte { Ancrage = "poi_fossile_grotte",
                        Nom = "Fossile ancien (grotte)",
                        Genre = "minerai", X = 50f, Z = 40f },
                    new Recolte { Ancrage = "poi_fragment_carte",
                        Nom = "Fragment de carte (camp ruiné)",
                        Genre = "camp", X = 52f, Z = 8f },
                };
                case "falaises": return new[]
                {
                    new Recolte { Ancrage = "poi_herbe_brume_1",
                        Nom = "Herbe de brume 1", Genre = "herbe",
                        X = -20f, Z = 14f },
                    new Recolte { Ancrage = "poi_herbe_brume_2",
                        Nom = "Herbe de brume 2", Genre = "herbe",
                        X = 8f, Z = -30f },
                    new Recolte { Ancrage = "poi_herbe_brume_3",
                        Nom = "Herbe de brume 3", Genre = "herbe",
                        X = 50f, Z = -6f },
                    new Recolte { Ancrage = "poi_cristal_azur",
                        Nom = "Cristal azur", Genre = "cristal",
                        X = 16f, Z = 30f },
                    new Recolte { Ancrage = "poi_cuir_ombre",
                        Nom = "Cuir d'ombre", Genre = "cuir",
                        X = 46f, Z = 10f },
                    new Recolte { Ancrage = "poi_fragment_carte",
                        Nom = "Fragment de carte (sommet)",
                        Genre = "camp", X = 52f, Z = 18f },
                };
                case "crypte": return new[]
                {
                    new Recolte { Ancrage = "poi_cristal_royal",
                        Nom = "Cristal royal", Genre = "cristal",
                        X = 0f, Z = -16f },
                    new Recolte { Ancrage = "poi_cristal_azur_ouest",
                        Nom = "Cristal azur ouest",
                        Genre = "cristal", X = -40f, Z = -24f },
                    new Recolte { Ancrage = "poi_cristal_azur_est",
                        Nom = "Cristal azur est", Genre = "cristal",
                        X = 40f, Z = -24f },
                    new Recolte { Ancrage = "poi_cristal_ancien",
                        Nom = "Cristal ancien (alcôve nord-est)",
                        Genre = "cristal", X = 42f, Z = 28f },
                };
                default: return new Recolte[0];
            }
        }

        static void RecoltesVisibles(Transform parent)
        {
            var groupe = Groupe(parent,
                "Récoltes visibles (ancrages pickup existants)");
            foreach (var r in RecoltesDeLaCarte())
            {
                var c = CentreSeuil(r.Ancrage, r.X, r.Z);
                var sous = Groupe(groupe,
                    "Récolte visible — " + r.Nom +
                    " (" + r.Ancrage + ")");
                switch (r.Genre)
                {
                    case "cristal":
                    {
                        var principal = Poser(sous, RocheDefile(0),
                            c.x, c.y, 1.7f, -20f);
                        if (principal != null)
                        {
                            principal.name = "Cristal visible (" +
                                r.Ancrage + ")";
                            Teinter(principal,
                                new Color(0.58f, 0.80f, 1.0f));
                        }
                        var eclat = Poser(sous, RocheDefile(1),
                            c.x - 1.2f, c.y - 0.8f, 0.95f, 110f);
                        Teinter(eclat,
                            new Color(0.66f, 0.85f, 1.0f));
                        var eclat2 = Poser(sous, RocheDefile(2),
                            c.x + 1.3f, c.y + 0.8f, 0.75f, -80f);
                        Teinter(eclat2,
                            new Color(0.62f, 0.83f, 1.0f));
                        Poser(sous, Rocks +
                            "Aubelia_Flat_Rock_4.prefab",
                            c.x + 0.1f, c.y + 1.5f, 0.45f, 30f);
                        break;
                    }
                    case "minerai":
                    {
                        var filon = Poser(sous, RocheDefile(0),
                            c.x, c.y, 1.55f, 25f);
                        if (filon != null)
                        {
                            filon.name = "Gisement visible (" +
                                r.Ancrage + ")";
                            Teinter(filon,
                                new Color(0.36f, 0.42f, 0.54f));
                        }
                        var sat = Poser(sous, RocheDefile(1),
                            c.x - 1.4f, c.y - 0.9f, 0.8f, 140f);
                        Teinter(sat, new Color(0.42f, 0.48f, 0.60f));
                        Poser(sous, Fantasy +
                            "CC0_QuaterniusFantasyProps_" +
                            "Crate_Wooden.prefab",
                            c.x - 2.6f, c.y + 1.9f, 0.9f, 15f);
                        Poser(sous, Village +
                            "Aubelia_Wooden_Bucket_URP.prefab",
                            c.x + 2.1f, c.y - 1.8f, 0.55f, 0f);
                        break;
                    }
                    case "cuir":
                    {
                        var rack = Poser(sous, Repli +
                            "Aubelia_EA03_Fence_Plank_02a_PRE.prefab",
                            c.x, c.y, 1.15f, 0f);
                        if (rack != null)
                            rack.name = "Rack cuir visible (" +
                                r.Ancrage + ")";
                        var sac = Poser(sous, Fantasy +
                            "CC0_QuaterniusFantasyProps_Bag.prefab",
                            c.x, c.y + 0.9f, 0.75f, -15f);
                        Teinter(sac, new Color(0.62f, 0.45f, 0.30f));
                        Poser(sous, Village +
                            "Aubelia_Spear_URP.prefab",
                            c.x + 1.8f, c.y + 0.6f, 2.2f, 10f);
                        Poser(sous, Village +
                            "Aubelia_Wooden_Barrel_URP.prefab",
                            c.x + 2.1f, c.y - 1.2f, 1f, 0f);
                        break;
                    }
                    case "herbe":
                    {
                        var touffe = Poser(sous, Repli +
                            "Aubelia_EA03_Nature_Bush_04a_PRE.prefab",
                            c.x, c.y, 0.95f, 40f);
                        if (touffe != null)
                        {
                            touffe.name = "Herbe de brume visible (" +
                                r.Ancrage + ")";
                            Teinter(touffe,
                                new Color(0.72f, 0.82f, 0.86f));
                        }
                        var roseau = Poser(sous, Repli +
                            "Aubelia_EA03_Nature_" +
                            "SweetFlag_01a_PRE.prefab",
                            c.x + 0.9f, c.y - 0.6f, 1.15f, 20f);
                        Teinter(roseau,
                            new Color(0.78f, 0.86f, 0.92f));
                        Poser(sous, Rocks +
                            "Aubelia_Flat_Rock_4.prefab",
                            c.x - 1f, c.y + 0.7f, 0.4f, 55f);
                        break;
                    }
                    case "bois":
                    {
                        Poser(sous, Village +
                            "Aubelia_Stump_A_URP.prefab",
                            c.x + 2.4f, c.y + 1.2f, 0.7f, 0f);
                        Poser(sous, Village +
                            "Aubelia_Stump_A_URP.prefab",
                            c.x - 2.2f, c.y - 1.6f, 0.6f, 70f);
                        Poser(sous, Fantasy +
                            "CC0_QuaterniusFantasyProps_" +
                            "Crate_Wooden.prefab",
                            c.x + 3.1f, c.y - 1.4f, 0.9f, -20f);
                        break;
                    }
                    default: // camp / fragment
                    {
                        var caisse = Poser(sous, Fantasy +
                            "CC0_QuaterniusFantasyProps_" +
                            "Crate_Wooden.prefab",
                            c.x, c.y, 0.9f, 15f);
                        if (caisse != null)
                            caisse.name = "Récolte visible (" +
                                r.Ancrage + ")";
                        Poser(sous, Fantasy +
                            "CC0_QuaterniusFantasyProps_Bag.prefab",
                            c.x + 1.1f, c.y + 0.7f, 0.7f, -25f);
                        Poser(sous, Village +
                            "Aubelia_Wooden_Barrel_URP.prefab",
                            c.x - 1.3f, c.y - 0.8f, 1f, 0f);
                        break;
                    }
                }
            }
        }

        // ------------------------------------------------ territoires
        // Une espèce par pack (composition runtime auditée dans
        // BlueprintLotAAudit) ; ici l'habitat se lit en bordure de
        // clairière (rayon 8-9 m), centre et chemins dégagés.
        sealed class Territoire
        {
            public string Ancrage, Espece, Habitat;
            public float X, Z;
        }

        static Territoire[] TerritoiresDeLaCarte()
        {
            switch (_carte.Id)
            {
                case "t1": return new[]
                {
                    new Territoire { Ancrage = "monstres_scarabees",
                        Espece = "scarabées", Habitat = "herbe",
                        X = 17f, Z = -77f },
                    new Territoire { Ancrage = "monstres_slimes",
                        Espece = "slimes de sève", Habitat = "herbe",
                        X = -20f, Z = -93f },
                    new Territoire { Ancrage = "monstres_lapins",
                        Espece = "lapins", Habitat = "herbe",
                        X = 19f, Z = -99f },
                    new Territoire { Ancrage = "monstres_gobelins",
                        Espece = "gobelins", Habitat = "camp",
                        X = 24f, Z = -127f },
                    new Territoire { Ancrage = "monstres_loups",
                        Espece = "loups", Habitat = "roche",
                        X = -23f, Z = -129f },
                };
                case "foret": return new[]
                {
                    new Territoire { Ancrage = "monstres_loups_ouest",
                        Espece = "loups", Habitat = "roche",
                        X = -38f, Z = 16f },
                    new Territoire { Ancrage = "monstres_loups_nord",
                        Espece = "loups", Habitat = "roche",
                        X = -24f, Z = 30f },
                    new Territoire {
                        Ancrage = "monstres_dryades_centre",
                        Espece = "dryades", Habitat = "sous-bois",
                        X = -8f, Z = -18f },
                    new Territoire {
                        Ancrage = "monstres_dryades_sud_ouest",
                        Espece = "dryades", Habitat = "sous-bois",
                        X = -34f, Z = -26f },
                    new Territoire {
                        Ancrage = "monstres_loutres_berge_est",
                        Espece = "loutres", Habitat = "berge",
                        X = 48f, Z = -18f },
                    new Territoire {
                        Ancrage = "monstres_loup_alpha_est",
                        Espece = "loup alpha (élite)",
                        Habitat = "roche", X = 52f, Z = 26f },
                };
                case "falaises": return new[]
                {
                    // Composition runtime mixte nommée par
                    // l'audit ; habitat posé pour l'espèce du nom.
                    new Territoire {
                        Ancrage = "monstres_loups_nord_ouest",
                        Espece = "loups", Habitat = "roche",
                        X = -38f, Z = 20f },
                    new Territoire {
                        Ancrage = "monstres_dryades_sud_ouest",
                        Espece = "dryades", Habitat = "sous-bois",
                        X = -36f, Z = -24f },
                    new Territoire {
                        Ancrage = "monstres_chauves_centre_nord",
                        Espece = "chauves-souris",
                        Habitat = "falaise", X = 2f, Z = 24f },
                    new Territoire {
                        Ancrage = "monstres_loups_sud_centre",
                        Espece = "loups", Habitat = "roche",
                        X = -14f, Z = -26f },
                    new Territoire {
                        Ancrage = "monstres_dryades_sud_est",
                        Espece = "dryades", Habitat = "sous-bois",
                        X = 44f, Z = -24f },
                    new Territoire {
                        Ancrage = "monstres_loup_alpha_est",
                        Espece = "loup élite", Habitat = "roche",
                        X = 30f, Z = 8f },
                };
                case "crypte": return new[]
                {
                    new Territoire {
                        Ancrage = "monstres_rats_sud_ouest",
                        Espece = "rats", Habitat = "camp",
                        X = -32f, Z = -16f },
                    new Territoire {
                        Ancrage = "monstres_rats_sud_est",
                        Espece = "rats", Habitat = "camp",
                        X = 32f, Z = -16f },
                    new Territoire {
                        Ancrage = "monstres_chauves_vestibule",
                        Espece = "chauves-souris",
                        Habitat = "falaise", X = 0f, Z = -14f },
                    new Territoire {
                        Ancrage = "monstres_slimes_poussiere_ouest",
                        Espece = "slimes de cendre",
                        Habitat = "cendre", X = -32f, Z = 4f },
                    new Territoire {
                        Ancrage = "monstres_slimes_poussiere_est",
                        Espece = "slimes de cendre",
                        Habitat = "cendre", X = 32f, Z = 4f },
                    new Territoire {
                        Ancrage = "monstres_slime_cristal_alcove_ouest",
                        Espece = "slimes de cristal",
                        Habitat = "cristal", X = -38f, Z = 24f },
                    new Territoire {
                        Ancrage = "monstres_slime_cristal_alcove_est",
                        Espece = "slimes de cristal",
                        Habitat = "cristal", X = 38f, Z = 24f },
                };
                default: return new Territoire[0];
            }
        }

        static void TerritoiresAnimaux(Transform parent)
        {
            var groupe = Groupe(parent,
                "Territoires animaux (une espèce par pack)");
            foreach (var t in TerritoiresDeLaCarte())
            {
                var c = CentreSeuil(t.Ancrage, t.X, t.Z);
                var sous = Groupe(groupe, "Territoire " + t.Espece +
                    " (" + t.Ancrage + ")");
                // 3 repères d'habitat en bordure (r 8,5 m),
                // jamais au centre de la clairière.
                float[] angles = { 25f, 145f, 265f };
                for (int i = 0; i < angles.Length; i++)
                {
                    float rad = angles[i] * Mathf.Deg2Rad;
                    float x = c.x + Mathf.Cos(rad) * 8.5f;
                    float z = c.y + Mathf.Sin(rad) * 8.5f;
                    float yaw = angles[i] + 90f;
                    switch (t.Habitat)
                    {
                        case "roche":
                        case "falaise":
                            Poser(sous, RocheDefile(i), x, z,
                                t.Habitat == "falaise" ? 2.6f : 1.8f,
                                yaw);
                            break;
                        case "sous-bois":
                            if (i == 0)
                                Poser(sous, Repli +
                                    "Aubelia_EA03_Nature_" +
                                    "Tree_06b_PRE.prefab",
                                    x, z, 5.5f, yaw);
                            else
                                Poser(sous, Repli +
                                    "Aubelia_EA03_Nature_" +
                                    "Bush_04a_PRE.prefab",
                                    x, z, 1.1f, yaw);
                            break;
                        case "berge":
                            Poser(sous, Repli +
                                "Aubelia_EA03_Nature_" +
                                "SweetFlag_01a_PRE.prefab",
                                x, z, 1.2f, yaw);
                            break;
                        case "camp":
                            Poser(sous, i == 1
                                ? Village +
                                  "Aubelia_Wooden_Barrel_URP.prefab"
                                : Fantasy +
                                  "CC0_QuaterniusFantasyProps_" +
                                  "Crate_Wooden.prefab",
                                x, z, 0.95f, yaw);
                            break;
                        case "cristal":
                        {
                            var eclat = Poser(sous, RocheDefile(i),
                                x, z, 1.3f, yaw);
                            Teinter(eclat,
                                new Color(0.62f, 0.80f, 0.98f));
                            break;
                        }
                        case "cendre":
                        {
                            var tas = Poser(sous, RocheDefile(i),
                                x, z, 0.9f, yaw);
                            Teinter(tas,
                                new Color(0.45f, 0.42f, 0.44f));
                            break;
                        }
                        default: // herbe
                            Poser(sous, Repli +
                                "Aubelia_EA03_Nature_" +
                                "Bush_04a_PRE.prefab",
                                x, z, 1.0f, yaw);
                            break;
                    }
                }
            }
        }

        // ------------------------------------------------ parvis
        // Chemins logiques habités : aux approches de seuils et
        // aux jonctions/POI, props en bordure latérale, axe libre.
        static void ParvisCheminsHabites(Transform parent)
        {
            var groupe = Groupe(parent,
                "Parvis chemins habités (bordures, axe libre)");
            int i = 0;
            foreach (var seuil in SeuilsDeLaCarte())
            {
                var centre = CentreSeuil(seuil.Ancrage,
                    seuil.X, seuil.Z);
                var sortie = new Vector2(seuil.SortieX,
                    seuil.SortieZ).normalized;
                var cote = new Vector2(-sortie.y, sortie.x);
                // Halte d'approche à 10 m avant le seuil,
                // décalée de 6,5 m : bannière, banc, réserves.
                var baseP = centre - sortie * 10f;
                var gauche = baseP + cote * 6.5f;
                var droite = baseP - cote * 6.5f;
                float yaw = Mathf.Atan2(sortie.x, sortie.y) *
                            Mathf.Rad2Deg;
                Poser(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Banner_1.prefab",
                    gauche.x, gauche.y, 2.6f, yaw);
                Poser(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Bench.prefab",
                    droite.x, droite.y, 0.8f, yaw + 180f);
                Poser(groupe, Village +
                    "Aubelia_Wooden_Barrel_URP.prefab",
                    gauche.x + cote.x * 1.6f,
                    gauche.y + cote.y * 1.6f, 1f, 0f);
                Poser(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                    droite.x - cote.x * 1.5f,
                    droite.y - cote.y * 1.5f, 0.9f, 20f + i * 15f);
                i++;
            }

            // Jonctions/POI habités par carte (bordure seulement).
            if (_carte.Id == "t1")
            {
                // Panneau de croisement Abords (4,-75) : halte
                // de fermière, hors axe du chemin nord-sud.
                var c = CentreSeuil("poi_panneau_croisement",
                    4f, -75f);
                Poser(groupe, Village +
                    "Aubelia_Wooden_Cart_URP.prefab",
                    c.x + 5.5f, c.y - 2f, 1.5f, 80f);
                Poser(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_" +
                    "FarmCrate_Apple.prefab",
                    c.x + 4.2f, c.y + 1.8f, 0.8f, 10f);
                Poser(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Bench.prefab",
                    c.x - 5f, c.y + 2.5f, 0.8f, 90f);
                // Place de ville : RIEN ajouté au centre
                // (place dégagée, règle Dave 2026-12-15).
            }
            else if (_carte.Id == "foret")
            {
                // Pont (33,8) : réserves en bordure d'approche.
                var pont = CentreSeuil("poi_pont", 33f, 8f);
                Poser(groupe, Village +
                    "Aubelia_Wooden_Barrel_URP.prefab",
                    pont.x - 7f, pont.y + 4.5f, 1f, 0f);
                Poser(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Bench.prefab",
                    pont.x - 7f, pont.y - 4.5f, 0.8f, 90f);
                // Camp ruiné (51,10) : halte de cartographe.
                var camp = CentreSeuil("poi_camp_ruine", 51f, 10f);
                Poser(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Banner_1.prefab",
                    camp.x + 3.5f, camp.y - 3.5f, 2.6f, -90f);
                Poser(groupe, Village +
                    "Aubelia_Wooden_Cart_URP.prefab",
                    camp.x - 4f, camp.y - 4.5f, 1.5f, 35f);
                // Vanne (29.9,28.2) : outillage en bordure.
                var vanne = CentreSeuil("poi_vanne", 29.9f, 28.2f);
                Poser(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                    vanne.x - 3.2f, vanne.y - 2.5f, 0.9f, -15f);
                Poser(groupe, Village +
                    "Aubelia_Wooden_Bucket_URP.prefab",
                    vanne.x - 2.2f, vanne.y + 2.8f, 0.55f, 0f);
            }
            else if (_carte.Id == "falaises")
            {
                // Sommet (44,30) : repère de bordure d'arène,
                // centre du boss dégagé.
                var sommet = CentreSeuil("poi_sommet", 44f, 30f);
                Poser(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Banner_1.prefab",
                    sommet.x - 9f, sommet.y + 6f, 2.6f, 135f);
                Poser(groupe, Rocks +
                    "Aubelia_Flat_Rock_4.prefab",
                    sommet.x + 9.5f, sommet.y + 5f, 0.5f, 40f);
                // Pont corniche (22,-4) : halte en bordure.
                var pont = CentreSeuil("poi_pont_corniche",
                    22f, -4f);
                Poser(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Bench.prefab",
                    pont.x - 6.5f, pont.y + 4f, 0.8f, 90f);
                Poser(groupe, Village +
                    "Aubelia_Wooden_Barrel_URP.prefab",
                    pont.x - 6.5f, pont.y - 4f, 1f, 0f);
            }
            else if (_carte.Id == "crypte")
            {
                // Braseros de seuil (0,10) : réserves latérales,
                // allée centrale et arène dégagées.
                var seuil = CentreSeuil("poi_braseros_seuil",
                    0f, 10f);
                Poser(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                    seuil.x - 6.5f, seuil.y - 1.5f, 0.9f, 15f);
                Poser(groupe, Village +
                    "Aubelia_Wooden_Barrel_URP.prefab",
                    seuil.x + 6.5f, seuil.y - 1.5f, 1f, 0f);
                // Panneau d'entrée (3,-25) : halte d'entrée.
                var entree = CentreSeuil("poi_panneau_entree",
                    3f, -25f);
                Poser(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Bench.prefab",
                    entree.x + 4.5f, entree.y, 0.8f, -90f);
            }
        }

        // ------------------------------------------------ effets sort
        // Aucun effet de sort en décor : désactive (réversible,
        // logué un par un) les ParticleSystem actifs dont le nom
        // ou l'ascendance dit sort/VFX Store, hors liste blanche
        // environnement (feu, fontaine, brume, eau, vie...).
        static readonly string[] EffetsInterdits =
        {
            "hovl", "jmo", "magic", "spell", "sort", "vfxstore",
            "vfx store", "impact", "projectile", "aura", "nova",
            "explosion", "lightning", "foudre sort",
        };
        static readonly string[] EffetsBlancs =
        {
            "fontaine", "feu", "brasero", "vapeur", "steam",
            "brume", "motes", "pollen", "poudreuse", "cascade",
            "eau", "vie ", "lanterne", "bougie", "candle",
            "cheminee", "cheminée", "fumee", "fumée", "camp",
            "cercle", "portail", "anneau",
        };

        static bool EstEffetSortDecor(Transform t)
        {
            string chemin = "";
            for (var x = t; x != null; x = x.parent)
                chemin += x.name.ToLowerInvariant() + "/";
            foreach (var blanc in EffetsBlancs)
                if (chemin.Contains(blanc)) return false;
            foreach (var interdit in EffetsInterdits)
                if (chemin.Contains(interdit)) return true;
            return false;
        }

        static int DesactiverEffetsSortDecor()
        {
            int n = 0;
            var vus = new HashSet<GameObject>();
            foreach (var ps in Object.FindObjectsByType
                         <ParticleSystem>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!ps.gameObject.activeInHierarchy) continue;
                if (SousDave(ps.transform) ||
                    SousRacineLotA(ps.transform)) continue;
                if (!EstEffetSortDecor(ps.transform)) continue;
                var racine = ps.transform.root.gameObject;
                var cible = ps.gameObject;
                // Désactiver le plus haut ancêtre qui porte
                // encore le nom d'effet, sans toucher la racine
                // de scène entière.
                for (var x = ps.transform.parent;
                     x != null && x.parent != null;
                     x = x.parent)
                    if (EstEffetSortDecor(x))
                        cible = x.gameObject;
                if (cible == racine) cible = ps.gameObject;
                if (!vus.Add(cible)) continue;
                cible.SetActive(false);
                EnregistrerInstance(cible);
                Debug.Log("[Blueprint lot A] Effet de sort en " +
                    "décor désactivé (réversible) : " + cible.name);
                n++;
            }
            return n;
        }

        // ------------------------------------------------ ancrage
        // Ré-ancre seulement les props nommés comme tels qui
        // flottent de 0,35 à 2 m (jamais Dave*, bâtiments,
        // piliers, horizon, notre couche déjà ancrée). Le reste
        // est compté par l'audit, pas déplacé en aveugle.
        static readonly string[] PropsAncrables =
        {
            "tonneau", "barrel", "caisse", "crate", "souche",
            "stump", "seau", "bucket", "banc", "bench", "sac",
            "bag", "charrette", "cart",
        };

        static bool EstPropAncrable(string nom)
        {
            string n = nom.ToLowerInvariant();
            foreach (var mot in PropsAncrables)
                if (n.Contains(mot)) return true;
            return false;
        }

        static int CorrigerAncragesProps()
        {
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!t.gameObject.activeInHierarchy) continue;
                if (SousDave(t) || SousRacineLotA(t)) continue;
                if (!EstPropAncrable(t.name)) continue;
                if (t.GetComponentInChildren<Renderer>(true) ==
                    null) continue;
                // Feuille de prop seulement : pas un groupe qui
                // contient d'autres props nommés.
                bool enfantProp = false;
                foreach (var e in t
                             .GetComponentsInChildren<Transform>(true))
                    if (e != t && EstPropAncrable(e.name))
                        enfantProp = true;
                if (enfantProp) continue;
                var b = BoundsDe(t.gameObject);
                if (b.size.y < 0.2f || b.size.y > 3f) continue;
                float sol = Sol(b.center.x, b.center.z);
                float flottement = b.min.y - sol;
                if (flottement < 0.35f || flottement > 2f)
                    continue;
                var p = t.position;
                p.y -= flottement + 0.04f;
                t.position = p;
                EnregistrerModifications(t.gameObject);
                Debug.Log("[Blueprint lot A] Prop ré-ancré : " +
                    t.name + " descendu de " +
                    flottement.ToString("0.00") + " m.");
                n++;
            }
            return n;
        }
    }
}
