// Aubelia Online — T2 Monde (forêt / Falaises de brume / Crypte de brume),
// 2026-12-15. Préparé LOCALEMENT seulement : aucun transfert PC, T1 intact.
//
// Source unique des ancrages T2. Géographie reprise de Godot (source de
// vérité) : forest.gd (entrée ouest, rivière à l'est, pont, cascade nord-est,
// vanne qui détourne la rivière, grotte derrière la chute, camp ruiné à
// l'est, raccourci sud-ouest vers la ville, araignée des canopées élite) et
// zone_histoire.gd (Falaises : entrée ouest, araignée-mère au sommet
// nord-est gardant la clé de brume ; Crypte : entrée sud, salle du cœur au
// nord, Veilleur de brume, packs aux coins, arène vide de tout autre pack).
// Niveaux Godot : forêt 8-20, Falaises 14-18, Crypte 16-20 (le plan T2 vise
// la progression ~10-20 ; les définitions de monstres appartiennent au lot
// combat, ici on ne pose que des ancrages).
//
// Chaque zone T2 est une scène SÉPARÉE, origine au centre, mètres :
//   foret    130 x 90 (x -65..65, z -45..45), entrée ouest
//   falaises 130 x 90, entrée ouest, sommet nord-est
//   crypte    96 x 64 intérieur (x -48..48, z -32..32), entrée sud
// La hauteur Y des ancrages extérieurs est recalculée par le builder sur le
// relief analytique de la zone (rien ne flotte) ; ici Y = 0.
// Clairères de combat dégagées (règle RO3 : centre libre, décor en bordures),
// packs espacés d'au moins 18 m entre centres (exception nommée : le slime
// de cristal solitaire au seuil de l'arène de la Crypte, comme Godot).
// Aucun design ici : des données.
using UnityEngine;

namespace Aubelia.PortComplet.Monde.T2
{
    public struct AncrageT2
    {
        public string Nom;
        public string ZoneId;
        public TypeAncrage Type;
        public Vector3 Position;
        public float YawDeg;
        public string Note;
        // Portail seulement ("" sinon) : cible du graphe de transitions.
        public string ZoneCible;
        public string SpawnCible;
        public string Gate; // "", "quete:araignee_canopees", "objet:cle_brume",
                            // "accordage:glace", "tranche:T3"

        public AncrageT2(string nom, string zone, TypeAncrage type,
                         float x, float z, string note, float yaw = 0f,
                         string zoneCible = "", string spawnCible = "",
                         string gate = "")
        {
            Nom = nom; ZoneId = zone; Type = type;
            Position = new Vector3(x, 0f, z); YawDeg = yaw; Note = note;
            ZoneCible = zoneCible; SpawnCible = spawnCible; Gate = gate;
        }
    }

    public static class DonneesAncragesT2
    {
        // Scènes séparées construites par les menus Aubelia > T2.
        public const string SceneForet = "Assets/Scenes/PortComplet/T2Foret.unity";
        public const string SceneFalaises = "Assets/Scenes/PortComplet/T2Falaises.unity";
        public const string SceneCrypte = "Assets/Scenes/PortComplet/T2Crypte.unity";
        // Scène T1 existante (ville + Abords contigus) : cible des retours.
        public const string SceneT1 = "Assets/Scenes/PortComplet/T1VilleAbords.unity";

        /// <summary>Nom de scène Unity pour une zone du graphe ("" = tranche
        /// future T3/T4, transition en attente, jamais un chargement cassé).</summary>
        public static string ScenePourZone(string zoneId)
        {
            switch (zoneId)
            {
                case "ville":
                case "abords": return "T1VilleAbords";
                case "foret": return "T2Foret";
                case "falaises": return "T2Falaises";
                case "crypte": return "T2Crypte";
                default: return ""; // mines (T3), elem_* (T4)
            }
        }

        // ------------------------------------------------------------------
        // FORÊT ET RIVIÈRE (Godot forest.gd, niveaux 8-20)
        // Rivière : axe x(z) = 33 + 3,5*sin(z*0,045), lit carvé dans le
        // terrain, eau y=0,32, pont z=8, gué z=-14, cascade nord-est z>=33.
        // ------------------------------------------------------------------
        public static readonly AncrageT2[] Foret =
        {
            new AncrageT2("spawn_depuis_abords", "foret", TypeAncrage.SpawnJoueur, -58f, 0f,
                "entrée ouest depuis le portail forêt des Abords T1 (2,-146)", 90f),
            new AncrageT2("portail_abords", "foret", TypeAncrage.Portail, -62f, 0f,
                "retour Abords (piliers pierre)", 270f,
                "abords", "spawn_depuis_foret"),
            new AncrageT2("spawn_depuis_falaises", "foret", TypeAncrage.SpawnJoueur, 58f, 12f,
                "retour des Falaises, près du camp ruiné (Godot forest_falaises)", 270f),
            new AncrageT2("portail_falaises", "foret", TypeAncrage.Portail, 62f, 12f,
                "montée vers les Falaises, toiles de l'araignée des canopées (Godot : " +
                "requires_quest araignee_canopees)", 90f,
                "falaises", "spawn_gate", "quete:araignee_canopees"),
            new AncrageT2("spawn_depuis_crypte", "foret", TypeAncrage.SpawnJoueur, 44f, 34f,
                "sortie de la grotte derrière la cascade (Godot forest_crypte)", 180f),
            new AncrageT2("portail_crypte", "foret", TypeAncrage.Portail, 47f, 36f,
                "porte de pierre dans la grotte, clé de brume requise (Godot : " +
                "requires_item cle_brume) ; rocher de la grotte déplacé par la vanne", 0f,
                "crypte", "spawn_gate", "objet:cle_brume"),
            new AncrageT2("spawn_depuis_ville_raccourci", "foret", TypeAncrage.SpawnJoueur, -48f, -34f,
                "arrivée par le raccourci secret sud-ouest (Godot town_gate)", 45f),
            new AncrageT2("portail_ville_raccourci", "foret", TypeAncrage.Portail, -54f, -38f,
                "raccourci secret vers la ville (croquis 4 Godot)", 225f,
                "ville", "spawn_joueur"),
            new AncrageT2("portail_elementaire", "foret", TypeAncrage.Portail, 60f, -34f,
                "route du Val de Givre au sud-est, glace d'accordage requise (T4, " +
                "Godot element_env_glace) : ancrage + trigger seulement", 90f,
                "elem_hiver", "spawn_ouest", "accordage:glace"),

            new AncrageT2("pnj_cartographe", "foret", TypeAncrage.Pnj, 50f, 14f,
                "camp ruiné : le cartographe du message Godot des toiles (quête " +
                "araignee_canopees), près du feu de camp", 200f),
            // (40,28) avant : pile au bord est de l'eau (axe riviere
            // z=28 : x~36,3, demi-largeur 3,7), tete seule au-dessus du
            // bassin d'ecume (foret 09 nuit2). Sur le sentier cascade
            // (axe x~44), berge seche, face a la chute.
            // Nettoyage placements 2026-12-16 : reculé de (42,5/27) —
            // sur l'axe du sentier cascade et à 9,5 m du loup alpha —
            // au pied du sentier, hors chemin et hors clairière alpha.
            new AncrageT2("pnj_conservateur", "foret", TypeAncrage.Pnj, 46f, 18f,
                "pied du sentier de la cascade : le conservateur du message " +
                "Godot de la clé de brume (parle des falaises)", 160f),

            new AncrageT2("monstres_loups_ouest", "foret", TypeAncrage.Monstre, -38f, 16f,
                "loups des berges niv. 9, clairière ouest dégagée r=12 m"),
            new AncrageT2("monstres_loups_nord", "foret", TypeAncrage.Monstre, -24f, 30f,
                "loups des berges niv. 9, sous-bois nord"),
            new AncrageT2("boss_araignee_canopees", "foret", TypeAncrage.Boss, 0f, 28f,
                "araignée des canopées élite niv. 15 (quête araignee_canopees, " +
                "gate des Falaises), clairière nord-centre r=11 m, toiles au sol"),
            new AncrageT2("monstres_dryades_centre", "foret", TypeAncrage.Monstre, -8f, -18f,
                "dryades mineures corrompues niv. 12, clairière centre-sud r=12 m"),
            new AncrageT2("monstres_dryades_sud_ouest", "foret", TypeAncrage.Monstre, -34f, -26f,
                "dryades mineures corrompues niv. 12, clairière sud-ouest"),
            new AncrageT2("monstres_loutres_berge_est", "foret", TypeAncrage.Monstre, 48f, -18f,
                "loutres de vase géantes niv. 14, berge est, clairière r=11 m"),
            new AncrageT2("monstres_loup_alpha_est", "foret", TypeAncrage.Monstre, 52f, 26f,
                "loup alpha élite niv. 12 (Godot stats élite), clairière nord-est"),

            // 2026-12-17 : ecluse integree sur le canal z=30, plateforme
            // rive ouest (volant) au bout du sentier ; fini (24,26).
            new AncrageT2("poi_vanne", "foret", TypeAncrage.PointInteret, 29.9f, 28.2f,
                "plateforme pierre rive ouest de l'écluse intégrée (z=30, " +
                "pelle dans l'eau, canal de dérivation vers tunnel NW) : " +
                "détourne la rivière (flag riviere_detournee, VanneRiviereT2)"),
            new AncrageT2("poi_panneau_vanne", "foret", TypeAncrage.PointInteret, 28.9f, 23.0f,
                "panneau de bois de la vanne, latéral sud-est du sentier " +
                "(iter2 : hors axe plateforme/vue, texte Godot repris " +
                "par le lot quêtes)"),
            new AncrageT2("poi_cascade", "foret", TypeAncrage.PointInteret, 33f, 34f,
                "cascade nord-est + bassin (PoiTrigger Godot foret_chute)"),
            new AncrageT2("poi_grotte", "foret", TypeAncrage.PointInteret, 47f, 38f,
                "grotte derrière la cascade, rocher-contrepoids déplacé par la vanne"),
            new AncrageT2("poi_fossile_grotte", "foret", TypeAncrage.PointInteret, 50f, 40f,
                "fossile ancien dans la grotte (découverte musée Godot), " +
                "inaccessible tant que le rocher bouche l'entrée"),
            new AncrageT2("poi_cristal_lit_asseche", "foret", TypeAncrage.PointInteret, 33f, -24f,
                "cristal ancien révélé dans le lit asséché après détournement " +
                "(Godot CRYSTAL_TILE), caché sous l'eau avant"),
            new AncrageT2("poi_pont", "foret", TypeAncrage.PointInteret, 33f, 8f,
                "pont de bois sur la rivière, axe du chemin principal (q07 Noé " +
                "sur le pont, côté forêt)"),
            new AncrageT2("poi_gue", "foret", TypeAncrage.PointInteret, 33f, -14f,
                "gué de pierres plates, eau peu profonde praticable à pied"),
            new AncrageT2("poi_camp_ruine", "foret", TypeAncrage.PointInteret, 51f, 10f,
                "camp ruiné rive est (PoiTrigger Godot foret_camp)"),
            new AncrageT2("poi_feu_camp", "foret", TypeAncrage.PointInteret, 49f, 11f,
                "feu de camp : lumière chaude + émetteur amb_feu réel (hook audio)"),
            new AncrageT2("poi_fragment_carte", "foret", TypeAncrage.PointInteret, 52f, 8f,
                "fragment de carte à rapporter (pickup Godot du camp ruiné)"),
            new AncrageT2("poi_riviere", "foret", TypeAncrage.PointInteret, 33f, 0f,
                "rivière physique : nage, courant vers le sud, ZoneSurface eau"),
        };

        // ------------------------------------------------------------------
        // FALAISES DE BRUME (Godot zone_histoire.gd, niveaux 14-18)
        // Terrasses : ouest y~1, plateau centre y~5, sud-est y~7, sommet
        // nord-est y~11 ; gorge diagonale franchie par deux ponts de bois ;
        // vent de corniche (ZoneSurface vent) et brume plus dense.
        // ------------------------------------------------------------------
        public static readonly AncrageT2[] Falaises =
        {
            new AncrageT2("spawn_gate", "falaises", TypeAncrage.SpawnJoueur, -58f, 0f,
                "entrée ouest depuis le camp ruiné de la forêt (Godot falaises_gate)", 90f),
            new AncrageT2("portail_foret", "falaises", TypeAncrage.Portail, -62f, 0f,
                "redescente vers la forêt (Godot : Tu redescends vers la forêt)", 270f,
                "foret", "spawn_depuis_falaises"),
            new AncrageT2("pnj_guide_falaises", "falaises", TypeAncrage.Pnj, -52f, 4f,
                "emplacement réservé près de l'entrée : aucun PNJ Godot aux " +
                "Falaises, à confirmer par le lot quêtes avant de poser un corps", 90f),

            new AncrageT2("monstres_loups_nord_ouest", "falaises", TypeAncrage.Monstre, -38f, 20f,
                "loups des falaises niv. 15 + chauve-souris de brume, clairière A nord-ouest"),
            new AncrageT2("monstres_dryades_sud_ouest", "falaises", TypeAncrage.Monstre, -36f, -24f,
                "dryade ancienne corrompue niv. 16 + loup, clairière B sud-ouest"),
            new AncrageT2("monstres_chauves_centre_nord", "falaises", TypeAncrage.Monstre, 2f, 24f,
                "chauves-souris de brume niv. 16 + dryades, clairière C nord-centre"),
            new AncrageT2("monstres_loups_sud_centre", "falaises", TypeAncrage.Monstre, -14f, -26f,
                "loups des falaises niv. 15 + dryade, clairière D sud-centre"),
            new AncrageT2("monstres_dryades_sud_est", "falaises", TypeAncrage.Monstre, 44f, -24f,
                "dryade ancienne + loup, clairière F sud-est après le pont"),
            new AncrageT2("monstres_loup_alpha_est", "falaises", TypeAncrage.Monstre, 30f, 8f,
                "loup élite niv. 17 (Godot stats élite), bord du chemin est, " +
                "avant la montée du sommet"),
            new AncrageT2("boss_araignee_mere", "falaises", TypeAncrage.Boss, 44f, 26f,
                "araignée-mère des falaises niv. 18, seule dans l'arène de " +
                "pierre du sommet nord-est ; garde la clé de brume (quête " +
                "araignee_mere / cle_brume)"),

            new AncrageT2("poi_sommet", "falaises", TypeAncrage.PointInteret, 44f, 30f,
                "sommet des Falaises (PoiTrigger Godot falaises_sommet), " +
                "vue sur la brume, arène r=12 m dégagée"),
            new AncrageT2("poi_cle_brume", "falaises", TypeAncrage.PointInteret, 47f, 23f,
                "clé de brume dans les toiles de l'araignée-mère (drop garanti " +
                "Godot, jamais deux clés au sol)"),
            new AncrageT2("poi_steles_elements", "falaises", TypeAncrage.PointInteret, 34f, 32f,
                "quatre stèles Braise/Rosée/Brume/Pierre au pied du sommet " +
                "(q08 éléments, accordage) — posées en bordure d'arène"),
            new AncrageT2("poi_pont_corniche", "falaises", TypeAncrage.PointInteret, 22f, -4f,
                "pont de bois principal sur la gorge, axe du chemin de corniche"),
            new AncrageT2("poi_pont_nord", "falaises", TypeAncrage.PointInteret, 24f, 22f,
                "second pont, route nord vers le sommet"),
            new AncrageT2("poi_source_brume", "falaises", TypeAncrage.PointInteret, 58f, 34f,
                "source de la brume au nord-est (Godot : la brume naît ici), " +
                "rochers + fog local, limite naturelle"),
            new AncrageT2("poi_herbe_brume_1", "falaises", TypeAncrage.PointInteret, -20f, 14f,
                "herbe de brume à cueillir (pickup Godot)"),
            new AncrageT2("poi_herbe_brume_2", "falaises", TypeAncrage.PointInteret, 8f, -30f,
                "herbe de brume à cueillir (pickup Godot)"),
            new AncrageT2("poi_herbe_brume_3", "falaises", TypeAncrage.PointInteret, 50f, -6f,
                "herbe de brume à cueillir (pickup Godot)"),
            new AncrageT2("poi_cristal_azur", "falaises", TypeAncrage.PointInteret, 16f, 30f,
                "cristal azur (pickup Godot)"),
            new AncrageT2("poi_fragment_carte", "falaises", TypeAncrage.PointInteret, 52f, 18f,
                "fragment de carte (pickup Godot, bord est du sommet)"),
            new AncrageT2("poi_cuir_ombre", "falaises", TypeAncrage.PointInteret, 46f, 10f,
                "cuir d'ombre (pickup Godot, montée du sommet)"),
        };

        // ------------------------------------------------------------------
        // CRYPTE DE BRUME (Godot zone_histoire.gd, niveaux 16-20, intérieur)
        // Vestibule sud, deux ailes latérales, couloir central large, salle
        // du cœur au nord (arène r=13 m vide de tout autre pack), alcôves
        // nord-ouest/nord-est, piliers brisés = couverture, braseros de seuil.
        // Pas de plafond (caméra basse) : murs 5 m, ambiance sombre douce.
        // ------------------------------------------------------------------
        public static readonly AncrageT2[] Crypte =
        {
            new AncrageT2("spawn_gate", "crypte", TypeAncrage.SpawnJoueur, 0f, -27f,
                "entrée sud depuis la grotte de la forêt (Godot crypte_gate)", 0f),
            new AncrageT2("portail_foret", "crypte", TypeAncrage.Portail, 0f, -30f,
                "remontée derrière la chute d'eau (message Godot)", 180f,
                "foret", "spawn_depuis_crypte"),
            new AncrageT2("portail_mines", "crypte", TypeAncrage.Portail, 40f, 28f,
                "porte scellée vers les Mines (registre crypte_vers_mines) : " +
                "ancrage + trigger seulement, ouverture en tranche T3", 0f,
                "mines", "spawn_etage_1", "tranche:T3"),

            new AncrageT2("monstres_rats_sud_ouest", "crypte", TypeAncrage.Monstre, -32f, -16f,
                "rats de la crypte niv. 16, aile ouest sud"),
            new AncrageT2("monstres_rats_sud_est", "crypte", TypeAncrage.Monstre, 32f, -16f,
                "rats de la crypte niv. 16, aile est sud"),
            new AncrageT2("monstres_chauves_vestibule", "crypte", TypeAncrage.Monstre, 0f, -14f,
                "chauves-souris de brume niv. 16, vestibule central dégagé"),
            new AncrageT2("monstres_slimes_poussiere_ouest", "crypte", TypeAncrage.Monstre, -32f, 4f,
                "slimes de cendre niv. 16 + chauve-souris, aile ouest nord"),
            new AncrageT2("monstres_slimes_poussiere_est", "crypte", TypeAncrage.Monstre, 32f, 4f,
                "slimes de cendre niv. 16 + chauve-souris, aile est nord"),
            new AncrageT2("monstres_slime_cristal_alcove_ouest", "crypte", TypeAncrage.Monstre, -38f, 24f,
                "slimes de cristal de brume niv. 17, alcôve nord-ouest, hors arène"),
            new AncrageT2("monstres_slime_cristal_alcove_est", "crypte", TypeAncrage.Monstre, 38f, 24f,
                "slime de cristal élite niv. 18 + slime de cristal, alcôve nord-est"),
            new AncrageT2("monstres_slime_cristal_seuil", "crypte", TypeAncrage.Monstre, 0f, 12f,
                "slime de cristal solitaire au seuil sud de l'arène (Godot) : " +
                "exception d'espacement nommée, l'arène elle-même reste vide"),
            new AncrageT2("boss_veilleur_brume", "crypte", TypeAncrage.Boss, 0f, 24f,
                "Veilleur de brume niv. 19, boss final de l'arc, salle du cœur " +
                "au nord, anneau de brume au sol, piliers brisés en couverture"),

            new AncrageT2("poi_coeur_brume", "crypte", TypeAncrage.PointInteret, 0f, 20f,
                "cœur de brume, centre de la salle du cœur (PoiTrigger Godot crypte_coeur)"),
            new AncrageT2("poi_braseros_seuil", "crypte", TypeAncrage.PointInteret, 0f, 10f,
                "braseros de seuil marquant l'entrée sud de l'arène (Godot), " +
                "lumière chaude + amb_feu réel"),
            new AncrageT2("poi_panneau_entree", "crypte", TypeAncrage.PointInteret, 3f, -25f,
                "panneau d'entrée : Crypte de brume, salle du cœur au nord " +
                "(libellé Godot, texte au lot interface)"),
            new AncrageT2("poi_sarcophages_ouest", "crypte", TypeAncrage.PointInteret, -44f, -6f,
                "sarcophages contre le mur ouest (bordure qui casse le rectangle)"),
            new AncrageT2("poi_sarcophages_est", "crypte", TypeAncrage.PointInteret, 44f, -6f,
                "sarcophages contre le mur est"),
            new AncrageT2("poi_cristal_royal", "crypte", TypeAncrage.PointInteret, 0f, -16f,
                "cristal royal (pickup Godot, couloir central sud)"),
            new AncrageT2("poi_cristal_azur_ouest", "crypte", TypeAncrage.PointInteret, -40f, -24f,
                "cristal azur (pickup Godot, coin sud-ouest)"),
            new AncrageT2("poi_cristal_azur_est", "crypte", TypeAncrage.PointInteret, 40f, -24f,
                "cristal azur (pickup Godot, coin sud-est)"),
            new AncrageT2("poi_cristal_ancien", "crypte", TypeAncrage.PointInteret, 42f, 28f,
                "cristal ancien (pickup Godot, alcôve nord-est près du slime élite)"),
        };

        public static AncrageT2[] PourZone(string zoneId)
        {
            switch (zoneId)
            {
                case "foret": return Foret;
                case "falaises": return Falaises;
                case "crypte": return Crypte;
                default: return new AncrageT2[0];
            }
        }

        public static bool Existe(string zoneId, string nom)
        {
            foreach (var a in PourZone(zoneId))
                if (a.Nom == nom) return true;
            return false;
        }
    }
}
