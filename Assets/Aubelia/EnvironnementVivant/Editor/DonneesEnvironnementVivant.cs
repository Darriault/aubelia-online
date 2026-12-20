// Aubelia Online — Environnement vivant, détails, décors
// (2026-12-17, préparé LOCALEMENT, aucun accès PC en écriture).
//
// Demande de Dave : « fait une passe sur tout ce qui est
// environnement, détail, décors, je veux des map vivante, qui
// non pas l'air vide et sans contenu ».
//
// Catalogue de modèles RÉELS seulement, vérifiés le 2026-12-17 :
// - localement dans ~/workspace/aubelia-unity-prototype (CC0
//   Quaternius/Kenney/PolyHaven, NatureP1) ;
// - en lecture seule SSH sur le PC de Dave pour les packs Store
//   importés (Medieval Village Vol.1 URP, Slavic World Free,
//   ParticlePack Unity) et les prefabs CC0 URP générés sur le PC
//   (72 prefabs dans CC0VillageMontagnes/Prefabs).
// Aucun modèle inventé. Un modèle absent au moment du batch est
// sauté et nommé dans le rapport, jamais d'erreur bloquante,
// jamais de repli « rose » (FBX brut sans matériau URP vérifié
// n'est pas posé : seuls les prefabs URP / FBX PolyHaven déjà
// utilisés par les builders existants sont acceptés).
//
// Itération 2 (2026-12-17, après Play réel densité trop
// faible : ville 0/186, forêt 26/265) : échelle normalisée
// par HAUTEUR cible (plus de tonneaux géants), bâtiments =
// vraies grandes AABB seulement, grappes de cour côté cour
// avec essais x8, nature en lisière/bordure/alignement chemin
// 3,5-7 m, biome sec strict (givre/braise : rochers/souches
// seulement, budget nature transféré aux rochers, tris max
// inchangés), props de cour interdits à <6 m d'un spawn.
//
// Itération 3 (2026-12-17, Play it.2 : ville 77 OK mais
// forêt 26/265, marais 3, lac 2, crevasse 0, fournaise 2,
// falaises 31 — rejets « dans/contre un bâtiment » x6504 à
// x12191 : les AABB « bâtiments » incluaient terrain/anneau
// montagnes/grands décors couvrant toute la carte) : AABB
// géantes exclues (>28 m d'emprise ou >16 m de haut, noms
// terrain/sol/ground/montagne/mountain/anneau/horizon/ciel),
// exclusion bâtiment seulement dans l'emprise XZ élargie
// 0,3 m avec base au sol, grappes de cour seulement sur
// bâtiments plausibles (4-25 m, 2,5-12 m), rayons ancrages
// réduits pour la nature basse (monstres 7, boss 9, portails
// 4,5, spawns 4, POI 3 ; place ville 15 gardée, poi_plaza
// T4 9), distance chemin nature basse 1,6 m, alignement
// chemin 2,2-5 m, modèles légers préférés en fin de passe
// si les tris bloquent, ville plafonnée à 110 posés.
//
// Itération 4 (2026-12-17, Play it.3 : la plupart des maps
// montent fort — ValGivre/Braise 223, Crevasse/Fournaise 122,
// ForetProfonde 102, Abords 89 — mais T2Foret reste à 26
// posés exactement, Falaises 57, Ville 55, Marais 43, Lac 41,
// branches 38-55 ; rejets forêt « dans l'eau » x10089
// dominant) : cause racine trouvée dans les noms de terrains
// des builders — « Sol forêt — terrain herbe olive, lit de
// rivière carvé », « Sol Marais de brume », « Sol Lac Miroir »
// contiennent rivière/marais/lac, et l'ancien SolValide
// relisait le hit du terrain lui-même comme une surface
// d'eau (les 26 posés forêt = la seule recette rives, qui
// contournait l'eau). Eau désormais jugée au niveau réel
// (builder) : terrain/sol jamais « eau », triggers de zone
// physique lus par ZoneSurface.niveauEau, rejet seulement si
// solY < niveauEau + 0,15. Relâche nature basse ciblée sur
// les seules cartes sous cible (forêt, falaises, ville,
// thème marais, branches) : chemin 1,6 -> 1,2 m, ancrages
// spawns/portails 4/4,5 -> 3 m, rayon décor effectif
// plafonné à 2,5 m. Cibles : forêt >=100, falaises >=75,
// ville >=70 (plafond 110 gardé), marais >=70, branches
// >=55. Budgets tris inchangés, place ville toujours
// dégagée, centres de combat lisibles.
//
// Absences constatées à l'inventaire (nommées, pas contournées
// par du design par code) : aucun modèle d'oiseau, papillon,
// poisson, grenouille, champignon ni puits dans le projet ni
// dans les packs importés. Vie animale = particules existantes
// (lucioles FireFlies, pollen DustMotes) ; le reste attend un
// modèle réel si Dave en veut un jour.
using System.Collections.Generic;
using Aubelia.PortComplet.Monde.GrandsDecors;

namespace Aubelia.EnvironnementVivant.Editor
{
    public enum CategorieVie
    {
        PropCour,      // tonneaux, caisses, sacs, pots, bois...
        PropGros,      // charrette, étal (collider, ombre)
        Cloture,       // segments de clôture basse
        Lanterne,      // lanterne murale + lumière douce plafonnée
        Nature,        // buissons, fougères, herbes, roseaux
        Rocher,        // rochers moyens, galets, souches
        Particules,    // feu, lucioles, pollen, brume, bougies
    }

    /// <summary>Profil de carte : décide budgets et recettes.</summary>
    public enum ProfilVie
    {
        Ville, Abords, Foret, Falaises, Crypte, MinesEntree, Mines,
        ElementairePrincipale, ElementaireBranche,
    }

    public sealed class ModeleVie
    {
        public string Id;
        public CategorieVie Categorie;
        // Chemins candidats dans l'ordre : le premier qui existe
        // dans le projet (PC) est posé. Tous vérifiés réels.
        public string[] Chemins;
        public float TailleMin, TailleMax; // emprise XZ cible (m)
        public float HauteurCible; // hauteur cible (m), échelle
        // normalisée dessus pour props/clôtures/lanternes :
        // un modèle natif étroit et haut ne devient plus géant.
        public bool Collider;              // gros props seulement
        public bool OmbrePortee;
        public float Enfoncement;          // m sous le sol (contact)
        // Milieux autorisés : "ville", "village" (T4), "nature",
        // "interieur", "rive", "sec" (braise/givre : pas de vert).
        public string[] Milieux;
        public int Poids = 1;
    }

    public sealed class BudgetVie
    {
        public int PropsCour, PropsGros, Clotures, Lanternes;
        public int Nature, Rochers, FeuxCamp, Particules;
        public int LumieresMax;
        public int TrisMaxEstimes;
        public int TotalMax => PropsCour + PropsGros + Clotures
            + Lanternes + Nature + Rochers + FeuxCamp * 9 + Particules;
    }

    public static class DonneesEnvironnementVivant
    {
        public const string NomRacine =
            "Environnement vivant — détails et décors (additif)";

        // Exclusions dures (m), centres toujours dégagés (RO3).
        public const float DistMonstre = 12f;   // clairières combat
        public const float DistBoss = 15f;
        public const float DistPortail = 8f;    // portails/cercles
        public const float DistSpawn = 7f;
        public const float DistPnj = 2.5f; // réduit it.2 (était 4)
        public const float DistPoi = 6f;
        public const float DistFontainePlace = 15f; // place ville (T4 : 9)
        public const float DistChemin = 2.8f;   // bord de chemin
        // libre (props/gros rochers ; nature basse : 1,6 m it.3,
        // refus SUR chemin inchangé par raycast sol)
        public const float DistCheminCour = 1.2f; // props de cour
        // contre façade : plus près du chemin permis, mais refus
        // dur sur chemin/place/portail/porte inchangé (raycast).
        public const float DistSpawnPropCour = 6f; // premier plan
        // caméra : aucun prop de cour/gros/clôture près d'un spawn
        // joueur (tonneaux énormes Val de Givre, Play 2026-12-17).
        public const float AlignCheminMin = 2.2f; // alignement
        public const float AlignCheminMax = 5f;   // nature le long
        // des chemins : vivant sans boucher la circulation.
        public const float DistEntrePoses = 1.5f;
        // It.3 : rayons ancrages RÉDUITS pour la nature basse /
        // petits rochers seulement (buisson, fougère, herbe,
        // galet, souche — voir EstNatureBasse). Props de cour,
        // gros props et clôtures gardent les rayons ci-dessus ;
        // centre de combat toujours dégagé visuellement (nature
        // basse en bordure de clairière seulement, jamais un
        // prop ni un gros rocher au centre). Place/fontaine :
        // 15 m gardés en ville, poi_plaza T4 réduit à 9 m
        // (builder, selon la scène).
        public const float DistMonstreNatureBasse = 7f;
        public const float DistBossNatureBasse = 9f;
        public const float DistPortailNatureBasse = 4.5f;
        public const float DistSpawnNatureBasse = 4f;
        public const float DistPoiNatureBasse = 3f;
        public const float DistPlazaT4 = 9f;
        public const float DistCheminNatureBasse = 1.6f;
        // It.4 : relâche nature basse CIBLÉE, seulement les
        // cartes sous cible au Play it.3 (forêt 26, falaises
        // 57, ville 55, marais 43, lac 41, branches 38-55) —
        // voir RelacheNatureBasse dans le builder. Les maps
        // qui montent (ValGivre/Braise 223, Abords 89...) ne
        // changent pas. Refus SUR chemin/place/portail et
        // exclusions monstres/boss/place inchangés partout.
        public const float DistCheminNatureBasseRelache = 1.2f;
        public const float DistSpawnNatureBasseRelache = 3f;
        public const float DistPortailNatureBasseRelache = 3f;
        // Rayon d'exclusion décor existant effectif (déjà
        // Rayon x0,5 en validation) plafonné pour la nature
        // basse relâchée : un gros arbre/rocher voisin ne
        // bloque plus tout le sous-bois autour de lui.
        public const float RayonDecorNatureBasseMax = 2.5f;
        // Ville : 77 posés Play it.2, 55 Play it.3, cible
        // it.4 >=70, plafond dur 110 gardé, place jamais
        // remplie (exclusion fontaine/place 15 m inchangée).
        public const int PlafondVille = 110;

        const string Cc0 = "Assets/Aubelia/AssetsExternesGratuits/"
            + "CC0VillageMontagnes/Prefabs/CC0_";
        const string Medieval = "Assets/MyDreamGameStudio/"
            + "Medieval Village Pack Vol.1/Prefabs/URP/";
        const string Slavic = "Assets/EmaceArt/Slavic World Free/"
            + "Prefabs/";
        const string Particules = "Assets/UnityTechnologies/"
            + "ParticlePack/EffectExamples/";

        static ModeleVie M(string id, CategorieVie cat, float tMin,
            float tMax, bool collider, bool ombre, float enfonc,
            string[] milieux, params string[] chemins)
        {
            return new ModeleVie
            {
                Id = id, Categorie = cat, TailleMin = tMin,
                TailleMax = tMax, Collider = collider,
                OmbrePortee = ombre, Enfoncement = enfonc,
                Milieux = milieux, Chemins = chemins,
                HauteurCible = HauteurParId(id, cat),
            };
        }

        /// <summary>Hauteur cible réelle par modèle (m) : tonneau
        /// ~0,9, caisse ~0,65, clôture ~1,0, étal ~2,4... L'échelle
        /// uniforme est normalisée dessus (builder), plafonnée par
        /// l'emprise pour les modèles larges et bas (table, pile
        /// de bois) : ni géant ni miniature, quelle que soit
        /// l'unité native du prefab.</summary>
        static float HauteurParId(string id, CategorieVie cat)
        {
            switch (id)
            {
                case "tonneau_pommes":
                case "tonneau_bois": return 0.9f;
                case "caisse_bois":
                case "caisse_pommes":
                case "caisse_carottes":
                case "caisse_vide": return 0.65f;
                case "sac": return 0.55f;
                case "pot": return 0.5f;
                case "pile_bois": return 0.8f;
                case "seau": return 0.4f;
                case "baquet": return 0.55f;
                case "table_bois": return 0.85f;
                case "chaudron": return 0.7f;
                case "enclume": return 0.65f;
                case "banniere": return 2.2f;
                case "etal_marche": return 2.4f;
                case "etal_charrette": return 2.2f;
                case "charrette": return 1.4f;
                case "cloture_bois": return 1.0f;
                case "lanterne_murale": return 0.45f;
                case "buisson_olive":
                case "buisson_slavic": return 1.0f;
                case "arbuste_polyhaven": return 1.4f;
                case "fougere": return 0.7f;
                case "herbe_haute": return 0.6f;
                case "roseaux": return 1.1f;
                case "rocher_moyen": return 0.8f;
                case "rocher_polyhaven": return 0.9f;
                case "galet": return 0.35f;
                case "souche": return 0.55f;
                default:
                    return cat == CategorieVie.Particules
                        ? 1f : 0.8f;
            }
        }

        /// <summary>Modèle de végétation verte : interdit en biome
        /// sec (givre/braise), où seuls rochers/souches/galets
        /// sont posés (pas de buisson vert lime sur neige).</summary>
        public static bool VegetationVerte(string id)
        {
            return id == "buisson_olive" || id == "buisson_slavic"
                || id == "arbuste_polyhaven" || id == "fougere"
                || id == "herbe_haute" || id == "roseaux";
        }

        /// <summary>Nature basse / petit rocher (it.3) : seuls
        /// ces modèles bénéficient des rayons ancrages réduits
        /// et de la distance chemin 1,6 m. Arbuste, roseaux et
        /// rochers moyens gardent les rayons pleins.</summary>
        public static bool EstNatureBasse(string id)
        {
            return id == "buisson_olive" || id == "buisson_slavic"
                || id == "fougere" || id == "herbe_haute"
                || id == "galet" || id == "souche";
        }

        /// <summary>Modèle léger en tris (it.3) : préféré en
        /// fin de passe si le budget tris bloque avant les
        /// comptes visés. En biome sec, seul le galet reste
        /// (herbe/fougère vertes interdites, filtre builder).</summary>
        public static bool EstModeleLeger(string id)
        {
            return id == "galet" || id == "herbe_haute"
                || id == "fougere";
        }

        static readonly string[] Cour =
            { "ville", "village", "nature", "interieur" };
        static readonly string[] CourExt =
            { "ville", "village", "nature" };
        static readonly string[] Nat = { "nature", "village", "ville" };
        static readonly string[] NatInt =
            { "nature", "village", "ville", "interieur" };
        static readonly string[] NatExt = { "nature", "village" };

        public static readonly ModeleVie[] Modeles =
        {
            // ---- Props de cour / marché ----
            M("tonneau_pommes", CategorieVie.PropCour, .62f, .78f,
                true, true, .02f, CourExt,
                Cc0 + "QuaterniusFantasyProps_Barrel_Apples.prefab"),
            M("tonneau_bois", CategorieVie.PropCour, .6f, .8f,
                true, true, .02f, Cour,
                Medieval + "Wooden_Barrel_URP.prefab",
                Slavic + "Prop/Container/"
                    + "EA03_Prop_Container_Barrel_01d_PRE.prefab",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/"
                    + "wine_barrel_01/wine_barrel_01_2k.fbx"),
            M("caisse_bois", CategorieVie.PropCour, .55f, .85f,
                true, true, .02f, Cour,
                Cc0 + "QuaterniusFantasyProps_Crate_Wooden.prefab",
                Slavic + "Prop/Container/"
                    + "EA03_Prop_Container_Crate_01a_PRE.prefab",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/"
                    + "wooden_crate_01/wooden_crate_01_2k.fbx"),
            M("caisse_pommes", CategorieVie.PropCour, .55f, .75f,
                false, true, .02f, CourExt,
                Cc0 + "QuaterniusFantasyProps_FarmCrate_Apple.prefab"),
            M("caisse_carottes", CategorieVie.PropCour, .55f, .75f,
                false, true, .02f, CourExt,
                Cc0 + "QuaterniusFantasyProps_FarmCrate_Carrot.prefab"),
            M("caisse_vide", CategorieVie.PropCour, .55f, .75f,
                false, true, .02f, Cour,
                Cc0 + "QuaterniusFantasyProps_FarmCrate_Empty.prefab"),
            M("sac", CategorieVie.PropCour, .45f, .65f,
                false, true, .03f, Cour,
                Cc0 + "QuaterniusFantasyProps_Bag.prefab"),
            M("pot", CategorieVie.PropCour, .4f, .6f,
                false, true, .02f, Cour,
                Cc0 + "QuaterniusFantasyProps_Pot_1.prefab",
                Medieval + "Pot_1_URP.prefab"),
            M("pile_bois", CategorieVie.PropCour, .9f, 1.3f,
                true, true, .03f, Cour,
                Slavic + "Items/House/"
                    + "EA03_Items_House_Firewood_01a_PRE.prefab"),
            M("seau", CategorieVie.PropCour, .35f, .5f,
                false, true, .02f, Cour,
                Medieval + "Wooden_Bucket_URP.prefab"),
            M("baquet", CategorieVie.PropCour, .7f, .95f,
                true, true, .02f, CourExt,
                Medieval + "Wooden_Tub_URP.prefab"),
            M("table_bois", CategorieVie.PropCour, 1.1f, 1.5f,
                true, true, .02f, CourExt,
                Medieval + "Wooden_Table_URP.prefab"),
            M("chaudron", CategorieVie.PropCour, .6f, .85f,
                true, true, .02f, Cour,
                Cc0 + "QuaterniusFantasyProps_Cauldron.prefab"),
            M("enclume", CategorieVie.PropCour, .55f, .75f,
                true, true, .02f, new[] { "ville", "village" },
                Cc0 + "QuaterniusFantasyProps_Anvil.prefab",
                Medieval + "Anvil_URP.prefab"),
            M("banniere", CategorieVie.PropCour, .8f, 1.1f,
                false, true, .02f, CourExt,
                Cc0 + "QuaterniusFantasyProps_Banner_1.prefab"),

            // ---- Gros props ----
            M("etal_marche", CategorieVie.PropGros, 2.0f, 2.6f,
                true, true, .03f, new[] { "ville", "village" },
                Cc0 + "QuaterniusFantasyProps_Stall_Empty.prefab"),
            M("etal_charrette", CategorieVie.PropGros, 1.8f, 2.4f,
                true, true, .03f, CourExt,
                Cc0 + "QuaterniusFantasyProps_Stall_Cart_Empty.prefab"),
            M("charrette", CategorieVie.PropGros, 1.9f, 2.6f,
                true, true, .04f, CourExt,
                Cc0 + "QuaterniusVillageMegaKit_Prop_Wagon.prefab",
                Medieval + "Wooden_Cart_URP.prefab"),

            // ---- Clôtures basses ----
            M("cloture_bois", CategorieVie.Cloture, 1.8f, 2.4f,
                false, true, .04f, CourExt,
                Cc0 + "QuaterniusVillageMegaKit_"
                    + "Prop_WoodenFence_Single.prefab",
                Slavic + "Fence/Plank2/"
                    + "EA03_Fence_Plank_02a_PRE.prefab"),

            // ---- Lanterne murale (facade de cour) ----
            M("lanterne_murale", CategorieVie.Lanterne, .35f, .5f,
                false, false, 0f, Cour,
                Cc0 + "QuaterniusFantasyProps_Lantern_Wall.prefab"),

            // ---- Nature de bordure / lisière ----
            // buisson + fougère + arbuste : posés via NatureP1
            // (modèles CC0 olive déjà validés, LOD + vent), chemins
            // ci-dessous = source réelle, pose spéciale builder.
            M("buisson_olive", CategorieVie.Nature, .9f, 1.5f,
                false, true, .03f, Nat,
                "Assets/Aubelia/PortComplet/Monde/NatureP1/ModelesCC0/"
                    + "Quaternius-MegaKit/Bush_Common.fbx"),
            M("arbuste_polyhaven", CategorieVie.Nature, 1.6f, 2.4f,
                false, false, .03f, NatExt,
                "Assets/Aubelia/PortComplet/Monde/NatureP1/"
                    + "PolyHavenCC0/shrub_04/shrub_04_2k.fbx"),
            M("fougere", CategorieVie.Nature, 1.2f, 1.9f,
                false, false, .02f, NatExt,
                "Assets/Aubelia/PortComplet/Monde/NatureP1/"
                    + "PolyHavenCC0/fern_02/fern_02_2k.fbx"),
            M("herbe_haute", CategorieVie.Nature, .7f, 1.1f,
                false, false, .02f, Nat,
                Slavic + "Nature/Grass/"
                    + "EA03_Plant_Grass_01c_PRE.prefab",
                Slavic + "Nature/Grass/"
                    + "EA03_Plant_Grass_01d_PRE.prefab",
                Slavic + "Nature/Grass/"
                    + "EA03_Plant_Grass_01e_PRE.prefab"),
            M("roseaux", CategorieVie.Nature, .8f, 1.3f,
                false, false, .04f, new[] { "rive", "nature" },
                Slavic + "Nature/Plant/"
                    + "EA03_Nature_SweetFlag_01a_PRE.prefab"),
            M("buisson_slavic", CategorieVie.Nature, .9f, 1.4f,
                false, true, .03f, NatExt,
                Slavic + "Nature/Bushes/"
                    + "EA03_Nature_Bush_01a_PRE.prefab"),

            // ---- Rochers / souches ----
            M("rocher_moyen", CategorieVie.Rocher, .7f, 1.5f,
                true, true, .1f, NatInt,
                Cc0 + "QuaterniusNatureMegaKit_Rock_Medium_1.prefab",
                Cc0 + "QuaterniusNatureMegaKit_Rock_Medium_2.prefab",
                Cc0 + "QuaterniusNatureMegaKit_Rock_Medium_3.prefab"),
            M("galet", CategorieVie.Rocher, .35f, .7f,
                false, true, .05f, NatInt,
                Cc0 + "QuaterniusNatureMegaKit_Pebble_Round_1.prefab",
                Cc0 + "QuaterniusNatureMegaKit_Pebble_Round_3.prefab",
                Cc0 + "QuaterniusNatureMegaKit_Pebble_Square_2.prefab"),
            M("rocher_polyhaven", CategorieVie.Rocher, .8f, 1.6f,
                true, true, .12f, NatInt,
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/"
                    + "rock_07/rock_07_2k.fbx"),
            M("souche", CategorieVie.Rocher, .55f, .9f,
                true, true, .03f, NatExt,
                Medieval + "Stump_A_URP.prefab",
                Slavic + "Prop/Carpentry/"
                    + "EA03_Prop_Tool_Stump_02a_PRE.prefab"),

            // ---- Particules existantes (ParticlePack PC) ----
            M("feu_camp", CategorieVie.Particules, .7f, 1f,
                false, false, 0f, NatExt,
                Particules + "Fire & Explosion Effects/Prefabs/"
                    + "TinyFlames.prefab",
                Particules + "Fire & Explosion Effects/Prefabs/"
                    + "MediumFlames.prefab"),
            M("fumee_camp", CategorieVie.Particules, .6f, .9f,
                false, false, 0f, NatExt,
                Particules + "Smoke & Steam Effects/Prefabs/"
                    + "SmokeEffect.prefab"),
            M("lucioles", CategorieVie.Particules, 1f, 1f,
                false, false, 0f, NatExt,
                Particules + "Misc Effects/Prefabs/FireFlies.prefab"),
            M("pollen", CategorieVie.Particules, 1f, 1f,
                false, false, 0f, Nat,
                Particules + "Misc Effects/Prefabs/"
                    + "DustMotesEffect.prefab"),
            M("brume_sol", CategorieVie.Particules, 1f, 1f,
                false, false, 0f, NatExt,
                Particules + "Smoke & Steam Effects/Prefabs/"
                    + "GroundFog.prefab"),
            M("bougies", CategorieVie.Particules, .5f, .8f,
                false, false, 0f, new[] { "interieur" },
                Particules + "Misc Effects/Prefabs/Candles.prefab"),
        };

        public static ModeleVie ParId(string id)
        {
            foreach (var m in Modeles) if (m.Id == id) return m;
            return null;
        }

        /// <summary>Profil d'une carte du catalogue Grands décors
        /// (même liste de scènes/bornes, aucune copie de chiffres).
        /// T5Accueil et les 6 intérieurs visitables sont hors
        /// catalogue : non touchés (intérieurs déjà meublés, risque
        /// portes/flottement sans gain — choix nommé au rapport).</summary>
        public static ProfilVie Profil(CarteGrandsDecors carte)
        {
            switch (carte.CarteId)
            {
                case "ville": return ProfilVie.Ville;
                case "abords": return ProfilVie.Abords;
                case "foret": return ProfilVie.Foret;
                case "falaises": return ProfilVie.Falaises;
                case "crypte": return ProfilVie.Crypte;
                case "mines_1_10": return ProfilVie.MinesEntree;
            }
            if (carte.CarteId.StartsWith("mines_"))
                return ProfilVie.Mines;
            var t4 = Aubelia.PortComplet.Monde.T4.DonneesMondeT4
                .ParId(carte.CarteId);
            return t4 != null && t4.Branche
                ? ProfilVie.ElementaireBranche
                : ProfilVie.ElementairePrincipale;
        }

        /// <summary>Budgets par carte (RTX 3050, caméra basse).
        /// La ville reste sobre : cours garnies, place presque sans
        /// végétation (règle Dave), aucune nature dans la place.
        /// Tris = plafond estimé, mesuré réel au rapport.</summary>
        public static BudgetVie Budget(ProfilVie profil)
        {
            switch (profil)
            {
                case ProfilVie.Ville: return new BudgetVie {
                    PropsCour = 95, PropsGros = 7, Clotures = 26,
                    Lanternes = 8, Nature = 34, Rochers = 14,
                    FeuxCamp = 0, Particules = 2, LumieresMax = 6,
                    TrisMaxEstimes = 150000 };
                case ProfilVie.Abords: return new BudgetVie {
                    PropsCour = 34, PropsGros = 3, Clotures = 18,
                    Lanternes = 2, Nature = 125, Rochers = 34,
                    FeuxCamp = 1, Particules = 3, LumieresMax = 3,
                    TrisMaxEstimes = 160000 };
                case ProfilVie.Foret: return new BudgetVie {
                    PropsCour = 26, PropsGros = 2, Clotures = 10,
                    Lanternes = 2, Nature = 165, Rochers = 38,
                    FeuxCamp = 2, Particules = 4, LumieresMax = 4,
                    TrisMaxEstimes = 180000 };
                case ProfilVie.Falaises: return new BudgetVie {
                    PropsCour = 20, PropsGros = 2, Clotures = 12,
                    Lanternes = 2, Nature = 105, Rochers = 48,
                    FeuxCamp = 1, Particules = 3, LumieresMax = 3,
                    TrisMaxEstimes = 160000 };
                case ProfilVie.Crypte: return new BudgetVie {
                    PropsCour = 58, PropsGros = 0, Clotures = 0,
                    Lanternes = 0, Nature = 0, Rochers = 26,
                    FeuxCamp = 0, Particules = 4, LumieresMax = 5,
                    TrisMaxEstimes = 90000 };
                case ProfilVie.MinesEntree: return new BudgetVie {
                    PropsCour = 78, PropsGros = 3, Clotures = 8,
                    Lanternes = 0, Nature = 0, Rochers = 30,
                    FeuxCamp = 0, Particules = 3, LumieresMax = 5,
                    TrisMaxEstimes = 100000 };
                case ProfilVie.Mines: return new BudgetVie {
                    PropsCour = 44, PropsGros = 1, Clotures = 4,
                    Lanternes = 0, Nature = 0, Rochers = 20,
                    FeuxCamp = 0, Particules = 2, LumieresMax = 4,
                    TrisMaxEstimes = 80000 };
                case ProfilVie.ElementairePrincipale:
                    return new BudgetVie {
                    PropsCour = 56, PropsGros = 4, Clotures = 18,
                    Lanternes = 4, Nature = 135, Rochers = 36,
                    FeuxCamp = 1, Particules = 3, LumieresMax = 4,
                    TrisMaxEstimes = 170000 };
                default: return new BudgetVie { // branche
                    PropsCour = 20, PropsGros = 1, Clotures = 6,
                    Lanternes = 1, Nature = 82, Rochers = 26,
                    FeuxCamp = 1, Particules = 2, LumieresMax = 2,
                    TrisMaxEstimes = 120000 };
            }
        }

        /// <summary>Milieux actifs selon profil + thème biome.
        /// Braise/Givre : AUCUNE végétation verte (builder via
        /// ThemeSec + VegetationVerte, rives incluses) ; le
        /// budget nature est transféré aux rochers/souches par
        /// le builder, plafond tris inchangé.</summary>
        public static HashSet<string> Milieux(ProfilVie profil)
        {
            switch (profil)
            {
                case ProfilVie.Ville:
                    return new HashSet<string> { "ville" };
                case ProfilVie.Crypte:
                case ProfilVie.MinesEntree:
                case ProfilVie.Mines:
                    return new HashSet<string> { "interieur" };
                case ProfilVie.ElementairePrincipale:
                    return new HashSet<string>
                        { "village", "nature", "rive" };
                default:
                    return new HashSet<string> { "nature", "rive" };
            }
        }

        public static bool ThemeSec(ThemeDecor theme)
        {
            return theme == ThemeDecor.Braise
                || theme == ThemeDecor.Givre;
        }
    }
}
