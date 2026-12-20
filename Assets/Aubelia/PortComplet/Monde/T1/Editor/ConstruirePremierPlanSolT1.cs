// Aubelia Online — T1 Monde, sol de base de la ville intermédiaire.
//
// Dave, 2026-12-16 : « plus de sol roche/pierre, moins de terre en
// ville », ville forteresse vaste, 14 bâtiments essentiels espacés.
// Tournée Play 2026-12-16 14 h 05 (planche soir) : la première
// version posait UNE nappe elliptique en mélange pavés/terre sous
// toute l'enceinte = pavés partout, tuile répétée alignée, coutures
// de plaques, vide minéral entre les bâtiments. Correction locale
// du 2026-12-16, comparaison référence place de Dave
// (image-0e9780d7 : anneaux pavés au centre, puis terre/herbe olive
// en bordures, cours habitées autour des maisons) :
//
// - la pierre reste dominante là où on circule : place, rues en
//   anneau/radiales, cours et allées (ConstruirePlaceVilleT1 +
//   AgrandirVilleT1, posés par-dessus, hauteurs 0,026-0,058) ;
// - ENTRE les bâtiments, le sol de base redevient cour-jardin :
//   mélange terre/herbe image existant (terre visible, touffes
//   olive, jamais terre unie partout ni pelouse lime) ;
// - grandes zones tonales image fondues en anneaux alpha
//   décroissants (herbe olive dans les vides/bordures, terre battue
//   autour des quartiers) : aucun bord de plaque opaque, tuiles de
//   tailles différentes par zone pour casser la répétition ;
// - place fontaine presque sans végétation : aucune zone herbe au
//   centre, les zones commencent hors du cadre de marche.
// Lot 12 (Dave : « sol comme avant moins intense ») : zones
// tonales recalées sur le plan intermédiaire, rayons réduits,
// alphas presque divisés par deux (herbe 0,92 -> 0,52 au centre),
// cours intérieures en terre battue douce plutôt qu'en herbe :
// base terre/herbe olive douce entre bâtiments, pierre seulement
// place/rues/cours/allées, aucune grande zone jardin intense,
// aucune nappe minérale.
//
// Lot 13 : base terre/herbe douce confirmée (tournée lot 12),
// alphas des zones encore abaissés (herbe 0,52 -> 0,44, terre
// 0,58 -> 0,50) pour laisser les rues terre douce/bord discret
// porter la circulation sans contraste de plaques.
// Matériaux ville-only T1_Ville* / T1_Jardin* : jamais les noms
// partagés que les Abords réécrivent. Aucun design par code : images
// existantes, pose/alignement/recoloration seulement. Placements
// Dave* intacts (ce builder ne touche aucun objet existant).
// Unity absent de la VM : jamais exécuté ici, aucun Play prétendu,
// verdict sur le PC de Dave.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aubelia.PortComplet.Monde.T1.Editor
{
    public static class ConstruirePremierPlanSolT1
    {
        public const string NomRacine =
            "T1 — Sol ville vaste (cours-jardins + zones tonales)";

        static readonly Vector2 Spawn = new Vector2(0.5f, -4.5f);

        [MenuItem("Aubelia/T1/2b. Sol ville vaste (cours-jardins tonaux)")]
        public static void MenuConstruire() { Construire(); }

        public static GameObject Construire()
        {
            Physics.SyncTransforms();
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacine);
            Transform parent = racine.transform;
            float repli = OutilsPoseT1.HauteurSol(Spawn.x, Spawn.y, 0f);
            OutilsPoseT1.FonctionHauteur sol =
                (x, z) => OutilsPoseT1.HauteurSol(x, z, repli);

            // --- Nappe de base cour-jardin sous l'enceinte ---
            // Mélange terre/herbe (image référence) au lieu du mélange
            // pavés : entre les bâtiments on lit un sol de cour-jardin
            // vivant, les rues/cours pavées posées par-dessus portent
            // la pierre dominante demandée par Dave. Tuile 10,9 m
            // (avant 6,8 alignée sur toutes les couches) : répétition
            // moins lisible, zones tonales par-dessus à d'autres tuiles.
            // Bord elliptique irrégulier avant le mur, hauteur 0,014
            // sous tous les sols de circulation (0,026+).
            var matBase = PaletteOliveT1.MateriauSolReference(
                "T1_VilleCourJardin", "melange_terre_herbe_reference",
                PaletteOliveT1.TeinteMelangeJardin);
            OutilsPoseT1.DisqueElliptiqueIrregulier(parent,
                "Sol cour-jardin ville intermédiaire (mélange terre/herbe douce)",
                PlanVilleVasteT1.CentreForteresse,
                new Vector2(PlanVilleVasteT1.RayonForteresseX - 3.5f,
                            PlanVilleVasteT1.RayonForteresseZ - 3.5f),
                matBase, 10.9f, 0.014f, sol, 7.3f, 0.018f);

            // --- Grandes zones tonales fondues (vides + bordures) ---
            // Herbe olive dans les grands vides entre bâtiments et le
            // long des bordures, terre battue autour des quartiers
            // artisans/savoir/marché. Centres vérifiés sur le plan
            // (PlanVilleVasteT1) : dans l'enceinte, hors place
            // fontaine ; les rues opaques posées par-dessus coupent
            // proprement les zones qu'elles traversent.
            var herbeA = new[]
            {
                PaletteOliveT1.MateriauFonduSol("T1_JardinHerbe",
                    "herbe_bordure_reference",
                    PaletteOliveT1.TeinteHerbeJardin, 0.44f),
                PaletteOliveT1.MateriauFonduSol("T1_JardinHerbe",
                    "herbe_bordure_reference",
                    PaletteOliveT1.TeinteHerbeJardin, 0.30f),
                PaletteOliveT1.MateriauFonduSol("T1_JardinHerbe",
                    "herbe_bordure_reference",
                    PaletteOliveT1.TeinteHerbeJardin, 0.20f),
                PaletteOliveT1.MateriauFonduSol("T1_JardinHerbe",
                    "herbe_bordure_reference",
                    PaletteOliveT1.TeinteHerbeJardin, 0.09f),
            };
            var herbeClaire = new[]
            {
                PaletteOliveT1.MateriauFonduSol("T1_JardinHerbeClaire",
                    "herbe_bordure_reference",
                    PaletteOliveT1.TeinteHerbeJardinClaire, 0.38f),
                PaletteOliveT1.MateriauFonduSol("T1_JardinHerbeClaire",
                    "herbe_bordure_reference",
                    PaletteOliveT1.TeinteHerbeJardinClaire, 0.30f),
                PaletteOliveT1.MateriauFonduSol("T1_JardinHerbeClaire",
                    "herbe_bordure_reference",
                    PaletteOliveT1.TeinteHerbeJardinClaire, 0.16f),
                PaletteOliveT1.MateriauFonduSol("T1_JardinHerbeClaire",
                    "herbe_bordure_reference",
                    PaletteOliveT1.TeinteHerbeJardinClaire, 0.07f),
            };
            var terreCour = new[]
            {
                PaletteOliveT1.MateriauFonduSol("T1_JardinTerreCour",
                    "terre_battue_v7_grisbrun_reference_20261215",
                    PaletteOliveT1.TeinteTerreCour, 0.50f),
                PaletteOliveT1.MateriauFonduSol("T1_JardinTerreCour",
                    "terre_battue_v7_grisbrun_reference_20261215",
                    PaletteOliveT1.TeinteTerreCour, 0.34f),
                PaletteOliveT1.MateriauFonduSol("T1_JardinTerreCour",
                    "terre_battue_v7_grisbrun_reference_20261215",
                    PaletteOliveT1.TeinteTerreCour, 0.22f),
                PaletteOliveT1.MateriauFonduSol("T1_JardinTerreCour",
                    "terre_battue_v7_grisbrun_reference_20261215",
                    PaletteOliveT1.TeinteTerreCour, 0.10f),
            };

            int zones = 0;
            // Vides extérieurs (entre 2e anneau et mur) : herbe olive
            // douce, rayons réduits lot 12.
            zones += ZoneTonale(parent, "Jardin herbe nord-est",
                new Vector2(30f, 42f), 8f, herbeA, 11.3f, sol, zones);
            zones += ZoneTonale(parent, "Jardin herbe est",
                new Vector2(46f, 0f), 8f, herbeClaire, 9.7f, sol, zones);
            zones += ZoneTonale(parent, "Jardin herbe sud-est",
                new Vector2(36f, -28f), 7f, herbeA, 12.1f, sol, zones);
            zones += ZoneTonale(parent, "Jardin herbe nord",
                new Vector2(0f, 44f), 8f, herbeClaire, 10.3f, sol, zones);
            zones += ZoneTonale(parent, "Jardin herbe nord-ouest",
                new Vector2(-38f, 38f), 7f, herbeA, 9.1f, sol, zones);
            zones += ZoneTonale(parent, "Jardin herbe ouest",
                new Vector2(-50f, 6f), 7f, herbeClaire, 11.7f, sol, zones);
            zones += ZoneTonale(parent, "Jardin herbe sud-ouest",
                new Vector2(-40f, -24f), 7f, herbeA, 10.7f, sol, zones);
            zones += ZoneTonale(parent, "Jardin herbe sud",
                new Vector2(14f, -40f), 7f, herbeClaire, 9.9f, sol, zones);
            // Cours intérieures (entre place et 1er rang) : terre
            // battue douce au lot 12 (avant herbe claire), jamais
            // sur la place ni les rues, centre de marche dégagé.
            zones += ZoneTonale(parent, "Cour terre intérieure nord-ouest",
                new Vector2(-18f, 24f), 6.5f, terreCour, 8.9f, sol, zones);
            zones += ZoneTonale(parent, "Cour terre intérieure nord-est",
                new Vector2(18f, 24f), 6.5f, terreCour, 10.1f, sol, zones);
            zones += ZoneTonale(parent, "Cour terre intérieure sud-ouest",
                new Vector2(-24f, -14f), 6.5f, terreCour, 9.3f, sol, zones);
            zones += ZoneTonale(parent, "Cour terre intérieure sud-est",
                new Vector2(22f, -14f), 6.5f, terreCour, 11.1f, sol, zones);
            // Terre battue de cour autour des quartiers de travail :
            // sol usé logique (forge/scierie, marché/écuries,
            // boulangerie/mines), pas de la terre partout.
            zones += ZoneTonale(parent, "Terre de cour artisans",
                new Vector2(-30f, -24f), 8f, terreCour, 8.3f, sol, zones);
            zones += ZoneTonale(parent, "Terre de cour savoir",
                new Vector2(-36f, 26f), 7f, terreCour, 9.5f, sol, zones);
            zones += ZoneTonale(parent, "Terre de cour marché-écuries",
                new Vector2(30f, -16f), 7f, terreCour, 7.9f, sol, zones);
            zones += ZoneTonale(parent, "Terre de cour boulangerie-mines",
                new Vector2(34f, 40f), 6.5f, terreCour, 8.7f, sol, zones);
            // Apron de la porte sud : terre usée fondue vers les
            // Abords, axe de rue pavé par-dessus, bordures en herbe.
            zones += ZoneTonale(parent, "Terre usée porte sud",
                new Vector2(0f, -39f), 6.5f, terreCour, 8.1f, sol, zones);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            Debug.Log("[T1] Sol ville intermédiaire : base cour-jardin " +
                      "mélange terre/herbe douce (tuile 10,9 m), " + zones +
                      " zones tonales fondues réduites herbe olive / " +
                      "terre de cour dans les vides et bordures, pierre " +
                      "seulement place/rues/cours/allées par-dessus, " +
                      "aucune végétation de place. Non exécuté en VM, " +
                      "verdict Play PC de Dave.");
            return racine;
        }

        // Zone tonale fondue : disque central presque plein puis
        // anneaux irréguliers à alpha décroissant jusqu'à 1,18x le
        // rayon. Le bord s'éteint dans la nappe dessous au lieu de la
        // couture de plaque opaque vue en Play. Tuile propre à la
        // zone (jamais alignée sur la nappe ni les rues), tri
        // transparent distinct par zone (chevauchements stables),
        // hauteurs 0,016-0,023 sous les sols de circulation.
        static int ZoneTonale(Transform parent, string nom, Vector2 centre,
                              float rayon, Material[] fondus,
                              float tuileMetres,
                              OutilsPoseT1.FonctionHauteur sol, int index)
        {
            int tri = -29 + (index % 7); // -29..-23, avant place (-20)
            float y = 0.016f + (index % 7) * 0.001f;
            float graine = 40f + index * 3.7f;
            OutilsPoseT1.DisqueIrregulier(parent, nom + " (centre fondu)",
                centre, rayon * 0.62f, fondus[0], tuileMetres, y, sol,
                graine, 0.09f, tri);
            float[] bornes = { 0.62f, 0.82f, 1.0f, 1.18f };
            for (int i = 0; i < 3; i++)
                OutilsPoseT1.AnneauIrregulier(parent,
                    nom + " (fondu " + (i + 1) + ")",
                    centre, rayon * bornes[i], rayon * bornes[i + 1],
                    fondus[i + 1], tuileMetres, y, sol,
                    graine + i * 1.3f, 0.09f, tri);
            return 1;
        }
    }
}
