// Aubelia Online — T1 Monde, ville intermédiaire (Dave, 2026-12-16).
//
// « Espacement beaucoup plus vaste entre les maisons, tout est
// trop serré, espace de beaucoup et ajuste les routes en fonction
// après. Mets plus de sol roche/pierre, moins de terre en ville. »
// Deuxième anneau essentiel du plan PlanVilleVasteT1 :
// 9 bâtiments fonctionnels très espacés (centres voisins dès
// 19,5 m avec le premier rang, la plupart > 23 m). Dave :
// enlever les maisons trop proches, garder l'essentiel.
// (Historique ville vaste : anneau elliptique, 8 radiales larges,
// pierre dominante — remplacé au lot 12 ci-dessous.)
// Correction tournée Play 2026-12-16 14 h 05 (ville trop
// minérale/vide, tuile répétée, coutures, banc isolé dans la rue
// en anneau, étal vide planté sur l'anneau) : bords de rues/cours
// fondus en alpha dans les cours-jardins, tuiles et teintes pavés
// variées par rue/cour, bancs replacés en bordure extérieure
// adossés à une haie basse près des lampadaires, étals sortis de
// la chaussée et garnis de denrées, vides remplis en bordures
// (potagers clôturés, arbres, haies basses, piles de bois,
// tonneaux/caisses) sans toucher chemins/place ni placements Dave*.
// Lot 12 (Dave : « sol comme avant moins intense, ville maisons
// trop loin rapprocher intermédiaire essentiel ») : plan
// intermédiaire 14 bâtiments rapprochés (PlanVilleVasteT1),
// anneau en ruban continu par corridors (l'ellipse traversait
// écuries/bibliothèque/marché/cartographe), 5 radiales recalées
// hors bâtiments (nord-ouest/nord-est redondantes avec anneau +
// allées et impossibles sans traverser auberge/taverne, doublon
// rue porte sud retiré : la rue de place porte l'axe sud),
// rues/cours/allées plus étroites, pavés en teinte douce ville,
// bord mélange dominant : pierre seulement place/rues/cours/
// allées, base terre/herbe douce entre bâtiments.
// Lot 13 (tournée Play lot 12 : rues/anneau/cours encore en gros
// pavés très contrastés presque partout, place anneaux OK) : le
// contraste venait du dessin image, pas de la teinte. Rues,
// anneau, radiales, cours et allées en terre battue douce au
// coeur, bord pierre discret en mélange pavés/terre DOUX dérivé
// (fondu images existantes), usure mélange fondue au centre,
// largeurs contenues ; pavés doux pleins seulement aux seuils de
// porche (anneaux de place inchangés, ConstruirePlaceVilleT1).
// Plan/centres 16,1-21,8 m inchangés, aucun bâtiment rebougé.
// Matériaux de sol ville-only (T1_Ville*) : jamais les noms
// partagés T1_CheminTerre/T1_CheminBord, que les Abords (construits
// après) réécrivent — audit sols 2026-12-16. Aucun design par
// code : bâtiments, textures PBR et modèles CC0 existants.
// Lot P0 décor-contre-décor (2026-12-16, audit
// Docs/animations-ville-parallele-20261216.md P0-4) : étal ouest
// exactement sous un arbre, arbre/panneau/haies dans les potagers
// clôturés, cluster nord-ouest dans une haie, plus 4 conflits
// mesurés au même audit géométrique (panneau des Mines à 0,20 m
// d'un arbre, panneau est et cluster sud-est à 2,83 m d'un arbre,
// tonneau de l'étal nord dans le potager nord). Éléments fautifs
// déplacés en bordures hors rues/anneau/allées/porches/portails/
// place (positions avant/après et distances :
// Docs/p0-ville-etal-arbre-potagers-20261216.md). Le plan décor
// ci-dessous est la source unique builder + validateur
// ValiderDecorContreDecor (distances minimales + emprise potagers
// ±4,2 m + touches décoration simple actives) pour qu'un prochain
// recalage ne réintroduise pas ces intersections en silence.
// Unity absent de la VM : jamais exécuté ici, verdict Play PC de Dave.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aubelia.PortComplet.Monde.NatureP1.Editor;

namespace Aubelia.PortComplet.Monde.T1.Editor
{
    public static class AgrandirVilleT1
    {
        public const string NomRacine =
            "T1 — Ville agrandie (2e anneau, rues, détails)";

        // --- Plan décor de bordure (source unique builder +
        // validateur décor-contre-décor, lot P0 2026-12-16) ---
        // Étals/panneaux/clusters en positions monde, arbres/haies/
        // potagers relatifs fontaine (PlanVilleVasteT1.CentreFontaine
        // = (-4,5 ; 3)), comme les recalages lot 12 d'origine.
        static readonly Vector2[] EtalsBordure =
        {
            new Vector2(42f, 2f),    // est, vide du marché
            new Vector2(-46f, 2f),   // ouest, bordure cartographe
            new Vector2(3.5f, 40f),  // nord (P0 : 2,40 -> tonneau
                                     // ouest dans le potager nord)
        };
        static readonly Vector2[] PanneauxBordure =
        {
            new Vector2(4.5f, -35f), // sud (P0 : 7,-38 dans potager sud)
            new Vector2(-45f, -6f),  // ouest (fontaine + (-40,5,-9))
            new Vector2(39f, -19f),  // est (P0 : 40,-18 à 2,83 m arbre)
        };
        static readonly Vector2[] ArbresCourRelatif =
        {
            new Vector2(-25.5f, 39f), new Vector2(20.5f, 37f),
            new Vector2(-44.5f, -6f), // P0 ouest : (-41,5,-1) = étal
            new Vector2(46.5f, -19f),
            new Vector2(-7.5f, 45f),  // P0 nord : (-3,5,41) potager nord
            new Vector2(48.5f, 17f),
            new Vector2(-43.5f, 21f),
            new Vector2(35.5f, 42f),  // P0 mines : (34,5,37) panneau
            new Vector2(-21.5f, -39f), new Vector2(36.5f, -33f),
            new Vector2(-37.5f, -27f),
            new Vector2(-13.5f, -41f), // P0 sud : (16,5,-43) potager sud
            new Vector2(52.5f, 3f), new Vector2(-11.5f, 41f),
        };
        static readonly Vector2[] HaiesBordureRelatif =
        {
            new Vector2(-22.5f, 7f),
            new Vector2(54.5f, 11f),  // P0 est : (50,5,9) potager est
            new Vector2(0.5f, -41f), new Vector2(40.5f, -25f),
            new Vector2(-40.5f, 30f), // P0 NO : (-39,5,33) cluster NO
            new Vector2(44.5f, 35f),
            new Vector2(48.5f, -5f),
            new Vector2(-29.5f, 42f), // P0 NO : (-29,5,37) potager NO
            new Vector2(20.5f, -41f), new Vector2(-44.5f, -11f),
            new Vector2(46.5f, 23f),
        };
        static readonly Vector2[] PotagersRelatif =
        {
            new Vector2(-31.5f, 35f), // monde (-36,38) nord-ouest
            new Vector2(14.5f, -41f), // monde (10,-38) sud
            new Vector2(48.5f, 11f),  // monde (44,14) est
            new Vector2(0.5f, 39f),   // monde (-4,42) nord
            new Vector2(30.5f, -39f), // monde (26,-36) sud-est
        };
        static readonly Vector2[] ClustersBordure =
        {
            new Vector2(44f, -12f),   // vide est
            new Vector2(18f, 44f),    // bordure route des Mines
            new Vector2(-50f, 8f),    // bordure ouest
            new Vector2(35.5f, -27f), // P0 sud-est : (34,-28) arbre
            new Vector2(-44f, 38f),   // bordure nord-ouest
        };

        [MenuItem("Aubelia/T1/2b. Agrandir la ville — 2e anneau + rues + détails")]
        public static void MenuAgrandir() { Construire(); }

        public static GameObject Construire()
        {
            Physics.SyncTransforms();
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacine);
            Transform parent = racine.transform;

            Vector2 fontaine = TrouverFontaine();
            float repliSol = OutilsPoseT1.HauteurSol(
                fontaine.x + 14f, fontaine.y, 0f);
            OutilsPoseT1.FonctionHauteur sol =
                (x, z) => OutilsPoseT1.HauteurSol(x, z, repliSol);

            // Forêt dans l'emprise ville : désactivée, lisière conservée.
            int natureDegagee = DegagerNature();
            Physics.SyncTransforms();

            // --- Matériaux PBR existants (réutilisés, jamais supprimés) ---
            // Sols ville-only pierre/roche (Dave : beaucoup plus de
            // pierre, beaucoup moins de terre). Noms dédiés : les
            // Abords réécrivent T1_CheminTerre/T1_CheminBord après.
            // Teinte pavés douce ville (lot 12) : gris-beige chaud
            // rapproché du sol terre/herbe, moins dominant/contrasté.
            // TeintePaves partagée inchangée (pierre des Abords).
            // Lot 13 : coeur terre battue douce, bord mélange doux,
            // seuil pavés doux. Images dérivées par fondu/
            // recoloration des existantes (PaletteOliveT1), normale
            // et occlusion adoucies : plus de gros pavés contrastés
            // en nappe, pierre pleine aux seuils seulement.
            var matBord = PaletteOliveT1.MateriauSolReference(
                "T1_VilleMelangeDoux", "melange_paves_terre_doux_20261216",
                PaletteOliveT1.TeinteMelangeDoux, false, 0.35f, 0.35f);
            var matCoeur = PaletteOliveT1.MateriauSolReference(
                "T1_VilleTerreDouce", "terre_battue_douce_20261216",
                PaletteOliveT1.TeinteTerreDouce, false, 0.3f, 0.3f);
            var matSeuil = PaletteOliveT1.MateriauSolReference(
                "T1_VillePavesDouxSeuil", "paves_place_doux_20261216",
                PaletteOliveT1.TeintePavesDouxSeuil, false, 0.45f, 0.4f);
            var matTerrePotager = PaletteOliveT1.MateriauSolReference(
                "T1_VilleTerrePotager", "terre_battue_douce_20261216",
                PaletteOliveT1.TeinteTerreDouce, false, 0.3f, 0.3f);
            var matPlanches = PaletteOliveT1.MateriauPbr("T1_PlanchesChene",
                "planches_chene", "Materiaux/",
                new Color(0.98f, 0.94f, 0.88f), false, Vector2.one);
            var matBoisSombre = PaletteOliveT1.MateriauPbr("T1_BoisSombre",
                "planches_chene", "Materiaux/",
                new Color(0.58f, 0.52f, 0.46f), false, Vector2.one);
            var matTuiles = PaletteOliveT1.MateriauPbr("T1_TuilesEtal",
                "tuiles_terrecuite", "Materiaux/",
                new Color(1.02f, 0.98f, 0.92f), false, Vector2.one);
            // Fondus de bord + usure centrale (lot 13) : même image
            // mélange doux, alpha décroissant vers les cours-jardins.
            var matUsureFondu = PaletteOliveT1.MateriauFonduSol(
                "T1_VilleMelangeDoux", "melange_paves_terre_doux_20261216",
                PaletteOliveT1.TeinteMelangeDoux, 0.30f, 0.3f, 0.3f);
            var matBordFondu18 = PaletteOliveT1.MateriauFonduSol(
                "T1_VilleMelangeDoux", "melange_paves_terre_doux_20261216",
                PaletteOliveT1.TeinteMelangeDoux, 0.18f, 0.3f, 0.3f);
            var matBordFondu10 = PaletteOliveT1.MateriauFonduSol(
                "T1_VilleMelangeDoux", "melange_paves_terre_doux_20261216",
                PaletteOliveT1.TeinteMelangeDoux, 0.10f, 0.3f, 0.3f);
            // Denrées des étals (image générée existante, comme les
            // étals de place garnis de la référence).
            var matDenrees = PaletteOliveT1.MateriauImage("T1_DenreesMarche",
                PaletteOliveT1.Charger(PaletteOliveT1.DossierT1 +
                    "/TexturesMarche/denrees_marche_reference_20261215.png"),
                new Color(0.96f, 0.94f, 0.90f), false);

            // --- Rue en anneau par corridors (ville intermédiaire) ---
            // Ruban continu fermé sur les points de corridor du plan,
            // lissé Chaikin (sans dépassement : l'axe reste dans les
            // passages entre bâtiments). Lot 13 : coeur terre
            // demi 2,12 m, bord discret demi 2,55 m, usure fondue
            // demi 1,35 m, fondus alpha demi 4,2 / 5,4 m.
            Vector2 centreAnneau = PlanVilleVasteT1.CentreRueAnneau;
            var pointsAnneau = PointsAnneauLisses();
            PoserAnneau(parent, "Rue en anneau (fondu extérieur lointain)",
                pointsAnneau, 5.4f, matBordFondu10, 8.9f, 0.018f, sol, -24);
            PoserAnneau(parent, "Rue en anneau (fondu bordures)",
                pointsAnneau, 4.2f, matBordFondu18, 7.7f, 0.020f, sol, -23);
            // Bord pierre discret (mélange doux) + coeur terre
            // battue douce + usure mélange fondue au centre :
            // largeurs contenues, aucun pavé plein en anneau.
            PoserAnneau(parent, "Rue en anneau (bord pierre discret)",
                pointsAnneau, 2.55f, matBord, 7.4f, 0.026f, sol, 0);
            PoserAnneau(parent, "Rue en anneau (terre battue douce)",
                pointsAnneau, 2.12f, matCoeur, 6.3f, 0.034f, sol, 0);
            PoserAnneau(parent, "Rue en anneau (usure fondu centre)",
                pointsAnneau, 1.35f, matUsureFondu, 5.1f, 0.040f, sol, -21);

            // --- Rues radiales recalées (place/bordure -> quartiers) ---
            // 5 axes vérifiés hors bâtiments (rectangles porches
            // inclus, mesuré hors moteur). Nord-ouest et nord-est
            // retirées : redondantes avec anneau + allées, et tout
            // tracé traversait l'auberge / la taverne. Rue porte sud
            // portée par ConstruirePlaceVilleT1 (doublon retiré).
            Rue(parent, "Rue nord (mines)", new Vector2(16f, -4f),
                new Vector2(38f, 9f), new Vector2(24f, 37f),
                matCoeur, matBord, matBordFondu18, matUsureFondu, sol, 11f);
            Rue(parent, "Rue ouest (savoir)", new Vector2(-15f, -2f),
                new Vector2(-29f, 3f), new Vector2(-33f, 9f),
                matCoeur, matBord, matBordFondu18, matUsureFondu, sol, 14f);
            Rue(parent, "Rue est (marché)", new Vector2(7f, 0f),
                new Vector2(22f, 6f), new Vector2(37f, 2f),
                matCoeur, matBord, matBordFondu18, matUsureFondu, sol, 15f);
            Rue(parent, "Rue sud-ouest (artisans)", new Vector2(-13f, -5f),
                new Vector2(-28f, -11f), new Vector2(-29f, -23f),
                matCoeur, matBord, matBordFondu18, matUsureFondu, sol, 16f);
            Rue(parent, "Rue sud-est (écuries)", new Vector2(3.5f, -7f),
                new Vector2(14f, -14f), new Vector2(15f, -17.5f),
                matCoeur, matBord, matBordFondu18, matUsureFondu, sol, 17f);

            // --- Deuxième anneau de bâtiments (façades vers la rue/place) ---
            // Disposition essentielle = quartiers fonctionnels :
            // Savoir NW (musée/bibliothèque/cartographe), Artisans
            // SW (forge/cuir/scierie/armurerie), écuries SE et
            // boulangerie NE. Maisons génériques et doublons retirés
            // à la demande de Dave ; premier rang inchangé.
            var poses = PlanVilleVasteT1.DeuxiemeAnneau;
            int graine = 0;
            foreach (var pose in poses)
            {
                Vector2 p = fontaine + pose.RelatifFontaine;
                float y = sol(p.x, p.y) - 0.08f;
                float yaw = YawVers(p, fontaine);
                // Cour terre douce devant la maison, allée terre
                // douce vers la rue en anneau par corridors.
                // Cour bornée par l'enceinte : jamais de pierre
                // qui traverse le mur de forteresse.
                float margeMur = (1f - PlanVilleVasteT1
                    .DistanceForteresse(p.x, p.y)) * 52f;
                float rayonCour = Mathf.Clamp(margeMur - 1.2f, 5.2f, 7.6f);
                // Rayon borné par l'enceinte (voir ci-dessus).
                // Cour terre battue douce, bord mélange doux en
                // anneau, fondu vers la cour-jardin, seuil pavés
                // doux devant le porche seulement (lot 13).
                float tuileCour = 5.9f + (graine % 3) * 0.6f;
                OutilsPoseT1.DisqueIrregulier(parent,
                    "Cour terre battue douce " + pose.Nom,
                    p, rayonCour * 0.68f, matCoeur, tuileCour, 0.034f, sol,
                    30f + graine, 0.08f);
                OutilsPoseT1.AnneauIrregulier(parent,
                    "Cour bord pierre discret " + pose.Nom,
                    p, rayonCour * 0.68f, rayonCour * 0.88f, matBord,
                    tuileCour + 1.1f, 0.028f, sol, 31f + graine, 0.08f);
                OutilsPoseT1.AnneauIrregulier(parent,
                    "Cour fondu lointain " + pose.Nom,
                    p, rayonCour * 0.88f, rayonCour * 1.12f, matBordFondu18,
                    tuileCour + 1.9f, 0.021f, sol, 32f + graine, 0.08f, -23);
                float aSeuil = yaw * Mathf.Deg2Rad;
                Vector2 avantSeuil = new Vector2(-Mathf.Sin(aSeuil),
                                                 -Mathf.Cos(aSeuil));
                OutilsPoseT1.DisqueIrregulier(parent,
                    "Seuil pavés doux " + pose.Nom,
                    p + avantSeuil * 5.0f, 1.9f, matSeuil, 3.2f, 0.046f,
                    sol, 33f + graine, 0.06f);
                // Point d'arrivée sur la rue en anneau : échantillon
                // du ruban lissé maximisant la distance du segment
                // aux autres bâtiments (plafonnée), pénalité de
                // longueur : l'allée ne traverse jamais un bâtiment
                // essentiel ni le premier rang (vérifié hors moteur).
                Vector2 versRue = pointsAnneau[0];
                float meilleurScore = -1e9f;
                for (int i = 0; i < pointsAnneau.Count - 1; i += 4)
                {
                    Vector2 candidat = new Vector2(pointsAnneau[i].x,
                                                   pointsAnneau[i].z);
                    float score = 14f;
                    foreach (var autre in poses)
                    {
                        Vector2 q = fontaine + autre.RelatifFontaine;
                        if (q == p) continue;
                        score = Mathf.Min(score,
                            DistanceSegment(q, p, candidat));
                    }
                    foreach (var q in new[]
                             {
                                 PlanVilleVasteT1.Mairie,
                                 PlanVilleVasteT1.Auberge,
                                 PlanVilleVasteT1.Taverne,
                                 PlanVilleVasteT1.Maison,
                                 PlanVilleVasteT1.Marche,
                             })
                        score = Mathf.Min(score,
                            DistanceSegment(q, p, candidat));
                    score -= 0.08f * Vector2.Distance(p, candidat);
                    if (score > meilleurScore)
                    { meilleurScore = score; versRue = candidat; }
                }
                OutilsPoseT1.Chemin(parent, "Allée fondu " + pose.Nom,
                    p, (p + versRue) * 0.5f, versRue, 4.6f, matBordFondu18,
                    7.9f, 0.022f, sol, 20f + graine, -23);
                OutilsPoseT1.Chemin(parent,
                    "Allée bord pierre discret " + pose.Nom,
                    p, (p + versRue) * 0.5f, versRue, 3.2f, matBord,
                    6.1f + (graine % 3) * 0.5f, 0.030f, sol, 20f + graine);
                OutilsPoseT1.Chemin(parent,
                    "Allée terre battue douce " + pose.Nom,
                    p, (p + versRue) * 0.5f, versRue, 2.5f, matCoeur,
                    5.3f + (graine % 3) * 0.5f, 0.040f, sol, 21f + graine);
                GameObject batiment;
                var pos3 = new Vector3(p.x, y, p.y);
                switch (pose.Type)
                {
                    case 1:
                        batiment = ConstruireBatimentsCorepunk
                            .ConstruireAuberge(parent, pos3, yaw); break;
                    case 2:
                        batiment = ConstruireBatimentsCorepunk
                            .ConstruireTaverne(parent, pos3, yaw); break;
                    case 3:
                        batiment = ConstruireBatimentsCorepunk
                            .ConstruireMarche(parent, pos3, yaw); break;
                    case 4:
                        batiment = ConstruireBatimentsCorepunk
                            .ConstruireMusee(parent, pos3, yaw); break;
                    case 5:
                        batiment = ConstruireBatimentsCorepunk
                            .ConstruireForge(parent, pos3, yaw); break;
                    case 6:
                        batiment = ConstruireBatimentsCorepunk
                            .ConstruireBibliotheque(parent, pos3, yaw); break;
                    case 7:
                        batiment = ConstruireBatimentsCorepunk
                            .ConstruireCartographe(parent, pos3, yaw); break;
                    case 8:
                        batiment = ConstruireBatimentsCorepunk
                            .ConstruireBoulangerie(parent, pos3, yaw); break;
                    case 9:
                        batiment = ConstruireBatimentsCorepunk
                            .ConstruireAtelierCuir(parent, pos3, yaw); break;
                    case 10:
                        batiment = ConstruireBatimentsCorepunk
                            .ConstruireScierie(parent, pos3, yaw); break;
                    case 11:
                        batiment = ConstruireBatimentsCorepunk
                            .ConstruireArmurerie(parent, pos3, yaw); break;
                    case 12:
                        batiment = ConstruireBatimentsCorepunk
                            .ConstruireMarche(parent, pos3, yaw,
                                ConstruireBatimentsCorepunk
                                    .VarianteMarche.Ecuries); break;
                    default:
                        batiment = ConstruireBatimentsCorepunk
                            .ConstruireMaison(parent, pos3, yaw); break;
                }
                if (batiment != null) batiment.name = pose.Nom;
                PoserDetailsCour(parent, p, yaw, sol, matPlanches,
                    matBoisSombre, graine);
                graine++;
            }

            // --- Détails de rue : bancs, lampadaires, étals, panneaux ---
            // Lampadaires + bancs sobres en bordure EXTÉRIEURE de
            // l'anneau corridor, échantillonnés tous les ~28 m d'arc,
            // dos à la cour-jardin, face à la rue, petit pad mélange
            // fondu + haie basse derrière. Sautés si trop près d'un
            // bâtiment du 2e anneau ou dans la rue porte sud : il en
            // reste au nord, nord-est, est et sud-est (vérifié hors
            // moteur sur le plan intermédiaire).
            float arc = 0f, prochainArc = 0f;
            for (int i = 0; i < pointsAnneau.Count - 1; i++)
            {
                Vector2 p0 = new Vector2(pointsAnneau[i].x, pointsAnneau[i].z);
                Vector2 p1 = new Vector2(pointsAnneau[i + 1].x,
                                         pointsAnneau[i + 1].z);
                arc += Vector2.Distance(p0, p1);
                if (arc < prochainArc) continue;
                prochainArc += 28f;
                Vector2 tangent = (p1 - p0).normalized;
                Vector2 dehors = new Vector2(-tangent.y, tangent.x);
                if (Vector2.Distance(p0 + dehors * 3.6f, centreAnneau)
                    < Vector2.Distance(p0, centreAnneau))
                    dehors = -dehors;
                Vector2 p = p0 + dehors * 3.6f;
                bool tropPres = false;
                foreach (var poseBat in poses)
                    if (Vector2.Distance(p,
                            fontaine + poseBat.RelatifFontaine) < 8.5f)
                        tropPres = true;
                if (tropPres || (p.y < -30f && Mathf.Abs(p.x) < 9f))
                    continue; // rue porte sud libre
                PoserLampadaire(parent,
                    new Vector3(p.x, sol(p.x, p.y), p.y), matBoisSombre);
                Vector2 pb = p + tangent * 2.4f;
                bool bancTropPres = false;
                foreach (var poseBat in poses)
                    if (Vector2.Distance(pb,
                            fontaine + poseBat.RelatifFontaine) < 8f)
                        bancTropPres = true;
                if (bancTropPres || (pb.y < -30f && Mathf.Abs(pb.x) < 9f))
                    continue;
                // Face du banc = -Z local (dossier en +Z) vers la rue.
                float yawBanc = YawVers(pb, p0);
                OutilsPoseT1.DisqueIrregulier(parent,
                    "Pad fondu banc bordure anneau", pb, 1.8f,
                    matUsureFondu, 5.7f, 0.023f, sol, 60f + i, 0.12f, -22);
                PoserBanc(parent, new Vector3(pb.x, sol(pb.x, pb.y), pb.y),
                    yawBanc, matPlanches, matBoisSombre);
                Vector2 pHaie = pb + dehors * 1.15f;
                NatureVolumetriqueP1.Poser(parent,
                    "Haie basse derrière banc bordure",
                    new Vector3(pHaie.x, sol(pHaie.x, pHaie.y) - 0.05f,
                                pHaie.y),
                    0.62f, EspeceNatureP1.Haie,
                    yawBanc + 90f, 0f, 700 + i);
            }
            // Étals en bordure extérieure de l'anneau, face à la rue,
            // garnis de denrées. Positions monde du plan décor
            // (EtalsBordure, recalées lot 12 + P0 décor-contre-décor),
            // vérifiées hors anneau/routes, >= 11 m de tout
            // bâtiment, dans l'enceinte. Pad fondu + denrées.
            foreach (var pEtal in EtalsBordure)
            {
                OutilsPoseT1.DisqueIrregulier(parent,
                    "Pad fondu étal bordure", pEtal, 3.1f,
                    matUsureFondu, 6.4f, 0.023f, sol,
                    pEtal.x * 0.7f, 0.1f, -22);
                PoserEtal(parent, AuSol(pEtal, sol),
                    YawVers(pEtal, centreAnneau),
                    matPlanches, matBoisSombre, matTuiles, matDenrees);
            }
            // Panneaux du plan décor (PanneauxBordure) : sud hors axe
            // rue porte sud et hors potager sud (P0), ouest, est.
            PoserPanneau(parent, AuSol(PanneauxBordure[0], sol),
                0f, matPlanches, matBoisSombre);
            PoserPanneau(parent, AuSol(PanneauxBordure[1], sol),
                55f, matPlanches, matBoisSombre);
            PoserPanneau(parent, AuSol(PanneauxBordure[2], sol),
                -55f, matPlanches, matBoisSombre);

            // --- Arbres de cour et haies (volumétriques P1, olive) ---
            // Arbres de cour/bordure du plan décor (ArbresCourRelatif,
            // recalés lot 12 + P0 décor-contre-décor) sur le plan
            // intermédiaire (dans l'enceinte, hors rues/anneau,
            // jamais place/chemins de circulation, hors potagers).
            // Relatif fontaine.
            var arbres = ArbresCourRelatif;
            for (int i = 0; i < arbres.Length; i++)
            {
                Vector2 p = fontaine + arbres[i];
                EspeceNatureP1 espece = i % 2 == 0
                    ? EspeceNatureP1.Chene : EspeceNatureP1.Peuplier;
                if (i >= 12 && i % 3 == 0) espece = EspeceNatureP1.Conifere;
                NatureVolumetriqueP1.Poser(parent, "Arbre de cour volumétrique P1",
                    new Vector3(p.x, sol(p.x, p.y) - 0.1f, p.y),
                    7.5f + (i % 3), espece,
                    i * 53f, 0.42f, 200 + i);
            }
            // Haies basses de bordure du plan décor
            // (HaiesBordureRelatif, recalées lot 12 + P0 : hors
            // rues, hors potagers/clusters). Relatif fontaine.
            var haies = HaiesBordureRelatif;
            for (int i = 0; i < haies.Length; i++)
            {
                Vector2 p = fontaine + haies[i];
                NatureVolumetriqueP1.Poser(parent, "Haie de cour volumétrique P1",
                    new Vector3(p.x, sol(p.x, p.y) - 0.05f, p.y),
                    0.72f, EspeceNatureP1.Haie, i * 37f, 0f, 300 + i);
            }

            // --- Entrée des Mines au nord-est (Godot : tuile 98,2) ---
            Vector2 pMines = PlanVilleVasteT1.EntreeMinesVille;
            OutilsPoseT1.ModeleExistant(parent, "Rocher entrée des Mines ville",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
                "rock_07/rock_07_2k.fbx",
                AuSol(pMines + new Vector2(-2.6f, 0f), sol), 3.6f, 70f, null);
            OutilsPoseT1.ModeleExistant(parent, "Rocher entrée des Mines ville",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
                "rock_07/rock_07_2k.fbx",
                AuSol(pMines + new Vector2(2.6f, 0f), sol), 3.0f, 200f, null);
            OutilsPoseT1.Boite(parent, "Linteau entrée des Mines ville",
                AuSol(pMines, sol) + Vector3.up * 3.1f,
                new Vector3(6.4f, 0.5f, 0.7f), matBoisSombre, 0f);
            PoserPanneau(parent, AuSol(pMines + new Vector2(4.2f, -2f), sol),
                -30f, matPlanches, matBoisSombre);

            // --- Potagers clôturés (Godot : potagers maison1/maison2
            // + remplissage des vides est/nord/sud-est, positions
            // monde vérifiées hors rues/bâtiments, dans l'enceinte).
            // Terre à bord fondu, rangées basses, clôture basse sur
            // trois côtés avec ouverture sud (logique réelle).
            var matTerrePotagerFondu = PaletteOliveT1.MateriauFonduSol(
                "T1_VilleTerrePotager", "terre_battue_douce_20261216",
                PaletteOliveT1.TeinteTerreDouce, 0.45f, 0.3f, 0.3f);
            int indexPotager = 0;
            foreach (var centrePotager in PotagersRelatif)
            {
                Vector2 p = fontaine + centrePotager;
                OutilsPoseT1.DisqueIrregulier(parent,
                    "Potager fondu (terre battue)", p, 5.6f,
                    matTerrePotagerFondu, 5.1f, 0.021f, sol,
                    80f + indexPotager, 0.1f, -23);
                OutilsPoseT1.DisqueIrregulier(parent,
                    "Potager (terre battue)", p, 4.4f,
                    matTerrePotager, 3.4f, 0.032f, sol,
                    81f + indexPotager, 0.07f);
                for (int i = 0; i < 3; i++)
                {
                    Vector2 ph = p + new Vector2(0f, (i - 1) * 1.8f);
                    NatureVolumetriqueP1.Poser(parent,
                        "Rangée de potager volumétrique P1",
                        AuSol(ph, sol), 0.55f, EspeceNatureP1.Haie,
                        90f, 0.3f, 500 + indexPotager * 10 + i);
                }
                // Vegetation simple (Dave 2026-12-16 : ville
                // vivante/reelle) : buissons bas aux coins sud du
                // potager, ouverture centrale et allee libres.
                foreach (float sx in new[] { -3.4f, 3.4f })
                    NatureVolumetriqueP1.Poser(parent,
                        "Buisson coin potager decoration simple P1",
                        AuSol(p + new Vector2(sx, -2.8f), sol),
                        0.5f, EspeceNatureP1.Buisson,
                        40f + indexPotager * 31f + sx * 7f, 0f,
                        600 + indexPotager * 2 + (sx > 0f ? 1 : 0));
                // Clôture basse nord/est/ouest, ouverture au sud.
                OutilsPoseT1.ClotureBasse(parent, "Clôture potager nord",
                    p + new Vector2(-4.2f, 4.2f), p + new Vector2(4.2f, 4.2f),
                    sol, matBoisSombre);
                OutilsPoseT1.ClotureBasse(parent, "Clôture potager ouest",
                    p + new Vector2(-4.2f, -3.4f), p + new Vector2(-4.2f, 4.2f),
                    sol, matBoisSombre);
                OutilsPoseT1.ClotureBasse(parent, "Clôture potager est",
                    p + new Vector2(4.2f, -3.4f), p + new Vector2(4.2f, 4.2f),
                    sol, matBoisSombre);
                indexPotager++;
            }

            // --- Clusters de bordure dans les vides (référence
            // village : tonneaux, caisses, piles de bois autour des
            // cours, jamais dans les chemins). Positions monde du
            // plan décor (ClustersBordure, P0 sud-est déplacé),
            // vérifiées hors anneau/rues, près des zones tonales.
            foreach (var cluster in ClustersBordure)
                PoserClusterBordure(parent, cluster, sol, matPlanches,
                    matBoisSombre);

            // Pas de muret sud : l'enceinte de forteresse runtime
            // (CielPortailsForteresseAubelia) entoure la ville intermédiaire,
            // porte sud unique + chemin continu sans rond (Dave, 2026-12-17).

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            Debug.Log("[T1] Ville intermédiaire essentielle : 9 bâtiments " +
                      "fonctionnels de plus (total 14) rapprochés " +
                      "(voisins 16,1-21,8 m), rue en anneau par " +
                      "corridors terre douce bord pierre discret, " +
                      "5 rues radiales terre douce, cours terre douce + seuils pavés doux, " +
                      "fondues teintes/tuiles variées, bancs en " +
                      "bordure extérieure adossés aux haies, étals " +
                      "hors chaussée garnis, potagers clôturés et " +
                      "clusters de bordure dans les vides, " +
                      "vegetation simple cours/clusters/potagers " +
                      "(place et chemins degages), " +
                      natureDegagee +
                      " élément(s) de forêt désactivé(s) dans l'enceinte. " +
                      "Scène non sauvegardée par ce menu (menu T1 complet).");
            return racine;
        }

        // --- Validateur décor-contre-décor (lot P0 2026-12-16) ---
        // Le commentaire « vérifié hors rues/bâtiments » ne couvrait
        // pas décor-contre-décor : étal sous un arbre (0,00 m),
        // intrusions dans les potagers clôturés, cluster dans une
        // haie. Ce contrôle relit le plan décor (source unique
        // ci-dessus, positions monde fontaine du plan) et échoue en
        // LogError nommé si un recalage réintroduit une intersection :
        // distances minimales centre-à-centre par paire de catégories
        // (emprises réelles : étal auvent 3,7 m + tonneau/caisse à
        // ±2,1 m, cluster buisson à +2,25 m, haie ~2,6 m de long,
        // panneau planche 1,5 m, arbre tronc 0,42 m + canopée),
        // emprise clôturée des potagers (rectangle ±4,2 m + marge
        // d'emprise par catégorie ; les buissons de coin et rangées
        // du potager lui-même sont hors plan, donc non signalés),
        // centre dans l'enceinte (norme mur < 0,97) et hors place
        // fontaine (> 12 m : place presque sans végétation, Dave
        // 2026-12-15). Compte aussi en scène les touches
        // « decoration simple » actives (attendu 33 : 9 cours x2 +
        // 5 clusters + 5 potagers x2) : le nettoyage nature/
        // bâtiments désactivait en silence, le compte le rend visible.
        // Retourne le nombre d'erreurs. Appelé par le validateur T1
        // (ConstruireT1VilleAbords.ValiderAncrages, donc QaBatchSoir
        // .ValiderT1) ; menu direct ci-dessous pour un contrôle seul.
        [MenuItem("Aubelia/T1/4b. Valider décor-contre-décor ville")]
        public static void MenuValiderDecor() { ValiderDecorContreDecor(); }

        public static int ValiderDecorContreDecor()
        {
            Vector2 fontaine = PlanVilleVasteT1.CentreFontaine;
            var categories = new List<KeyValuePair<string, Vector2[]>>
            {
                new KeyValuePair<string, Vector2[]>("arbre",
                    RelatifVersMonde(ArbresCourRelatif, fontaine)),
                new KeyValuePair<string, Vector2[]>("haie",
                    RelatifVersMonde(HaiesBordureRelatif, fontaine)),
                new KeyValuePair<string, Vector2[]>("étal", EtalsBordure),
                new KeyValuePair<string, Vector2[]>("panneau",
                    PanneauxAvecMines()),
                new KeyValuePair<string, Vector2[]>("cluster",
                    ClustersBordure),
            };
            // Distances minimales centre-à-centre (m), symétriques.
            var minima = new Dictionary<string, float>
            {
                { "arbre|arbre", 5.0f }, { "arbre|haie", 4.0f },
                { "arbre|étal", 5.0f }, { "arbre|panneau", 3.5f },
                { "arbre|cluster", 4.0f }, { "haie|haie", 4.0f },
                { "haie|étal", 3.5f }, { "haie|panneau", 3.0f },
                { "haie|cluster", 4.0f }, { "étal|étal", 8.0f },
                { "étal|panneau", 4.0f }, { "étal|cluster", 5.0f },
                { "panneau|panneau", 8.0f },
                { "panneau|cluster", 4.0f },
                { "cluster|cluster", 8.0f },
            };
            // Marge d'emprise au-delà de la clôture potager ±4,2 m.
            var margePotager = new Dictionary<string, float>
            {
                { "arbre", 1.0f }, { "haie", 0.7f }, { "étal", 2.6f },
                { "panneau", 0.8f }, { "cluster", 2.6f },
            };
            int erreurs = 0;
            for (int a = 0; a < categories.Count; a++)
            for (int b = a; b < categories.Count; b++)
            {
                string cle = categories[a].Key + "|" + categories[b].Key;
                float min = minima[cle];
                var listeA = categories[a].Value;
                var listeB = categories[b].Value;
                for (int i = 0; i < listeA.Length; i++)
                for (int j = a == b ? i + 1 : 0; j < listeB.Length; j++)
                {
                    float d = Vector2.Distance(listeA[i], listeB[j]);
                    if (d >= min) continue;
                    Debug.LogError("[T1/Décor] " + categories[a].Key +
                        " " + Formater(listeA[i]) + " / " +
                        categories[b].Key + " " + Formater(listeB[j]) +
                        " : " + d.ToString("0.00") + " m (< " +
                        min.ToString("0.0") + " m).");
                    erreurs++;
                }
            }
            var potagers = RelatifVersMonde(PotagersRelatif, fontaine);
            foreach (var categorie in categories)
            {
                float limite = 4.2f + margePotager[categorie.Key];
                foreach (var p in categorie.Value)
                {
                    foreach (var potager in potagers)
                    {
                        if (Mathf.Abs(p.x - potager.x) > limite ||
                            Mathf.Abs(p.y - potager.y) > limite)
                            continue;
                        Debug.LogError("[T1/Décor] " + categorie.Key +
                            " " + Formater(p) + " dans l'emprise du " +
                            "potager " + Formater(potager) +
                            " (clôture ±4,2 m + marge " +
                            margePotager[categorie.Key].ToString("0.0") +
                            " m).");
                        erreurs++;
                    }
                    float norme = PlanVilleVasteT1
                        .DistanceForteresse(p.x, p.y);
                    if (norme >= 0.97f)
                    {
                        Debug.LogError("[T1/Décor] " + categorie.Key +
                            " " + Formater(p) + " trop près/hors mur " +
                            "(norme " + norme.ToString("0.000") +
                            " >= 0,97).");
                        erreurs++;
                    }
                    float dFontaine = Vector2.Distance(p, fontaine);
                    if (dFontaine <= 12f)
                    {
                        Debug.LogError("[T1/Décor] " + categorie.Key +
                            " " + Formater(p) + " à " +
                            dFontaine.ToString("0.0") + " m de la " +
                            "fontaine (place presque sans végétation, " +
                            "> 12 m exigé).");
                        erreurs++;
                    }
                }
            }
            // Touches décoration simple présentes et actives en scène
            // (après nettoyage nature/bâtiments du rebuild).
            int touches = 0, touchesActives = 0;
            var inactives = new List<string>();
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!go.name.Contains("decoration simple")) continue;
                touches++;
                if (go.activeInHierarchy) touchesActives++;
                else inactives.Add(go.name + " " + Formater(
                    new Vector2(go.transform.position.x,
                                go.transform.position.z)));
            }
            if (touches != 33 || touchesActives != 33)
            {
                Debug.LogError("[T1/Décor] touches décoration simple " +
                    "en scène : " + touchesActives + " active(s) / " +
                    touches + " posée(s), attendu 33/33 (rebuild T1 " +
                    "requis si 0 ; nettoyage bâtiment si inactives : " +
                    string.Join(", ", inactives.ToArray()) + ").");
                erreurs++;
            }
            Debug.Log("[T1/Décor] Validation décor-contre-décor : " +
                erreurs + " erreur(s), touches décoration simple " +
                touchesActives + "/" + touches +
                " actives (attendu 33/33). Contrôle éditeur sur le " +
                "plan, pas un Play Mode.");
            return erreurs;
        }

        static Vector2[] RelatifVersMonde(Vector2[] relatifs,
                                          Vector2 fontaine)
        {
            var monde = new Vector2[relatifs.Length];
            for (int i = 0; i < relatifs.Length; i++)
                monde[i] = fontaine + relatifs[i];
            return monde;
        }

        // Panneaux bordure + panneau de l'entrée des Mines (posé
        // dans Construire à EntreeMinesVille + (4,2,-2) : c'est lui
        // qui était à 0,20 m de l'ancien arbre des Mines).
        static Vector2[] PanneauxAvecMines()
        {
            var panneaux = new Vector2[PanneauxBordure.Length + 1];
            PanneauxBordure.CopyTo(panneaux, 0);
            panneaux[PanneauxBordure.Length] =
                PlanVilleVasteT1.EntreeMinesVille +
                new Vector2(4.2f, -2f);
            return panneaux;
        }

        static string Formater(Vector2 p)
        {
            return "(" + p.x.ToString("0.0") + " ; " +
                   p.y.ToString("0.0") + ")";
        }

        // Boucle anneau lissée Chaikin (3 itérations, fermée) :
        // aucun dépassement hors des corridors du plan, contrairement
        // à un Catmull-Rom qui coupait dans les porches aux coins.
        static System.Collections.Generic.List<Vector3> PointsAnneauLisses()
        {
            var pts = new System.Collections.Generic.List<Vector2>(
                PlanVilleVasteT1.PointsRueAnneau);
            for (int iter = 0; iter < 3; iter++)
            {
                var suivants = new System.Collections.Generic.List<Vector2>();
                for (int i = 0; i < pts.Count; i++)
                {
                    Vector2 a = pts[i], b = pts[(i + 1) % pts.Count];
                    suivants.Add(a * 0.75f + b * 0.25f);
                    suivants.Add(a * 0.25f + b * 0.75f);
                }
                pts = suivants;
            }
            var centres = new System.Collections.Generic.List<Vector3>();
            foreach (var p in pts) centres.Add(new Vector3(p.x, 0f, p.y));
            centres.Add(centres[0]); // boucle fermée
            return centres;
        }

        static void PoserAnneau(Transform parent, string nom,
                                System.Collections.Generic.List<Vector3> centres,
                                float demiLargeur, Material materiau,
                                float tuileMetres, float decalageY,
                                OutilsPoseT1.FonctionHauteur sol,
                                int triTransparent)
        {
            var demis = new System.Collections.Generic.List<float>();
            foreach (var c in centres) demis.Add(demiLargeur);
            OutilsPoseT1.RubanContinu(parent, nom, centres, demis,
                materiau, tuileMetres, decalageY, sol, false,
                triTransparent);
        }

        static Vector3 AuSol(Vector2 p, OutilsPoseT1.FonctionHauteur sol)
        {
            return new Vector3(p.x, sol(p.x, p.y), p.y);
        }

        // Façade locale vers -Z : yaw pour regarder la cible.
        static float YawVers(Vector2 pos, Vector2 cible)
        {
            Vector2 d = (cible - pos).normalized;
            return Mathf.Atan2(-d.x, -d.y) * Mathf.Rad2Deg;
        }

        static float DistanceSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 0.0001f ? 0f
                : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        static void Rue(Transform parent, string nom, Vector2 depart,
                        Vector2 controle, Vector2 arrivee,
                        Material matCoeur, Material matBord,
                        Material matFondu, Material matUsure,
                        OutilsPoseT1.FonctionHauteur sol, float graine)
        {
            // Lot 13 : fondu bordures, bord pierre discret en
            // mélange doux, coeur terre battue douce, usure mélange
            // fondue au centre. Largeurs contenues (avant pavés
            // pleins 5,2 + bord 7,0 + fondu 9,4 m).
            float tuile = 6.1f + (graine % 3f) * 0.55f;
            OutilsPoseT1.Chemin(parent, nom + " (fondu bordures)",
                depart, controle, arrivee, 8.2f, matFondu, tuile + 1.6f,
                0.020f, sol, graine, -23);
            OutilsPoseT1.Chemin(parent, nom + " (bord pierre discret)",
                depart, controle, arrivee, 6.2f, matBord, tuile + 0.8f,
                0.026f, sol, graine);
            OutilsPoseT1.Chemin(parent, nom + " (terre battue douce)",
                depart, controle, arrivee, 5.3f, matCoeur, tuile,
                0.036f, sol, graine + 0.7f);
            OutilsPoseT1.Chemin(parent, nom + " (usure fondu centre)",
                depart, controle, arrivee, 3.4f, matUsure, tuile - 1.1f,
                0.042f, sol, graine + 1.3f, -21);
        }

        static int DegagerNature()
        {
            var racineNature = GameObject.Find("Nature Corepunk 3D");
            if (racineNature == null) return 0;
            int degages = 0;
            foreach (Transform groupe in racineNature.transform)
            {
                var aDesactiver = new List<GameObject>();
                foreach (Transform enfant in groupe)
                {
                    Vector2 p = new Vector2(enfant.position.x,
                                            enfant.position.z);
                    if (PlanVilleVasteT1.DansForteresse(p.x, p.y, -0.02f) &&
                        enfant.gameObject.activeSelf)
                        aDesactiver.Add(enfant.gameObject);
                }
                foreach (var go in aDesactiver)
                {
                    go.SetActive(false);
                    go.name += " (dans la forteresse, désactivé T1)";
                    degages++;
                }
            }
            return degages;
        }

        static Vector2 TrouverFontaine()
        {
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                if (go.name.StartsWith("Fontaine realiste",
                        System.StringComparison.OrdinalIgnoreCase)
                    && go.transform.parent == null)
                    return new Vector2(go.transform.position.x,
                                       go.transform.position.z);
            }
            return new Vector2(DonneesAncragesT1.CentreFontaine.x,
                               DonneesAncragesT1.CentreFontaine.z);
        }

        // Détails de cour : tonneau/caisse PolyHaven, pile de bois,
        // clôture basse, buisson fleuri — accessoires autour des maisons
        // comme la référence village de Dave, jamais dans l'allée.
        static void PoserDetailsCour(Transform parent, Vector2 maison,
                                     float yawDeg,
                                     OutilsPoseT1.FonctionHauteur sol,
                                     Material matPlanches,
                                     Material matBoisSombre, int graine)
        {
            float a = yawDeg * Mathf.Deg2Rad;
            Vector2 avant = new Vector2(-Mathf.Sin(a), -Mathf.Cos(a));
            Vector2 cote = new Vector2(-avant.y, avant.x);
            // Grappe de tonneaux au coin de façade (modèle PolyHaven CC0).
            foreach (var decal in new[]
                     {
                         new Vector2(4.6f, 3.4f), new Vector2(5.3f, 2.7f),
                         new Vector2(4.0f, 2.55f),
                     })
            {
                Vector2 pTonneau = maison + avant * decal.x + cote * decal.y;
                OutilsPoseT1.ModeleExistant(parent,
                    "Tonneau cour (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
                    "wine_barrel_01/wine_barrel_01_2k.fbx",
                    AuSol(pTonneau, sol), 0.95f, graine * 40f + decal.x * 30f,
                    null);
            }
            // Caisses empilées de l'autre côté, toujours (cour dense).
            Vector2 pCaisse = maison + avant * 4.4f - cote * 3.2f;
            OutilsPoseT1.ModeleExistant(parent,
                "Caisse cour (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
                "wooden_crate_01/wooden_crate_01_2k.fbx",
                AuSol(pCaisse, sol), 0.85f, graine * 25f, null);
            Vector2 pCaisse2 = maison + avant * 5.25f - cote * 2.6f;
            OutilsPoseT1.ModeleExistant(parent,
                "Caisse cour (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
                "wooden_crate_01/wooden_crate_01_2k.fbx",
                AuSol(pCaisse2, sol), 0.72f, graine * 25f + 35f, null);
            // Pile de bois en pyramide contre le mur latéral (2 rangées).
            Vector2 pBois = maison + cote * 4.8f;
            for (int rang = 0; rang < 2; rang++)
                for (int i = 0; i < 4 - rang; i++)
                {
                    Vector2 p = pBois + avant * (i - (3 - rang) / 2f) * 0.4f;
                    OutilsPoseT1.Cylindre(parent, "Bûche pile de bois cour",
                        AuSol(p, sol) + Vector3.up * (0.22f + rang * 0.3f),
                        0.16f, 1.6f, matBoisSombre);
                }
            // Clôture basse de cour, deux segments laissant l'allée libre.
            foreach (float sens in new[] { -1f, 1f })
            {
                Vector2 centre = maison + avant * 6.4f + cote * sens * 3.6f;
                for (int i = 0; i < 3; i++)
                {
                    Vector2 p = centre + cote * (i - 1) * 1.5f;
                    OutilsPoseT1.Boite(parent, "Poteau clôture cour",
                        AuSol(p, sol) + Vector3.up * 0.5f,
                        new Vector3(0.12f, 1.0f, 0.12f), matBoisSombre,
                        yawDeg);
                }
                OutilsPoseT1.Boite(parent, "Lisse clôture cour",
                    AuSol(centre, sol) + Vector3.up * 0.72f,
                    new Vector3(3.2f, 0.09f, 0.06f), matPlanches, yawDeg);
            }
            {
                float sens = graine % 2 == 0 ? -1f : 1f;
                Vector2 pBuisson = maison + avant * 6.0f + cote * sens * 5.35f;
                NatureVolumetriqueP1.Poser(parent,
                    "Petit buisson de cour volumétrique P1",
                    AuSol(pBuisson, sol), 0.55f, EspeceNatureP1.Buisson,
                    graine * 61f + sens * 23f, 0f, 400 + graine);
                // Vegetation simple symetrique (Dave 2026-12-16) :
                // buisson oppose + haie basse derriere la cloture,
                // allee centrale, porche et seuil degages.
                Vector2 pBuisson2 = maison + avant * 6.0f
                                    - cote * sens * 5.35f;
                NatureVolumetriqueP1.Poser(parent,
                    "Buisson cour oppose decoration simple P1",
                    AuSol(pBuisson2, sol), 0.5f,
                    EspeceNatureP1.Buisson,
                    graine * 43f - sens * 17f, 0f, 650 + graine);
                // Derriere la cloture (avant 6,4) : a 5,55 le
                // centre etait dans le collider mur/porche des
                // grands batiments ouest (28/33 au rebuild lot 22).
                Vector2 pHaie = maison + avant * 7.05f
                                + cote * sens * 3.6f;
                NatureVolumetriqueP1.Poser(parent,
                    "Haie cour derriere cloture decoration simple P1",
                    AuSol(pHaie, sol), 0.5f, EspeceNatureP1.Haie,
                    yawDeg + 90f, 0f, 700 + graine);
            }
        }

        // Cluster de bordure : tonneaux + caisses PolyHaven CC0 et
        // pile de bois en planches empilées, buisson bas au dos.
        // Modèles/images existants, pose seulement.
        static void PoserClusterBordure(Transform parent, Vector2 centre,
                                        OutilsPoseT1.FonctionHauteur sol,
                                        Material matPlanches,
                                        Material matBoisSombre)
        {
            float yaw = centre.x * 3f + centre.y * 5f;
            OutilsPoseT1.ModeleExistant(parent,
                "Tonneau cluster bordure (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
                "wine_barrel_01/wine_barrel_01_2k.fbx",
                AuSol(centre, sol), 0.95f, yaw, null);
            OutilsPoseT1.ModeleExistant(parent,
                "Tonneau cluster bordure (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
                "wine_barrel_01/wine_barrel_01_2k.fbx",
                AuSol(centre + new Vector2(0.95f, 0.45f), sol),
                0.85f, yaw + 40f, null);
            OutilsPoseT1.ModeleExistant(parent,
                "Caisse cluster bordure (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
                "wooden_crate_01/wooden_crate_01_2k.fbx",
                AuSol(centre + new Vector2(-1.05f, 0.35f), sol),
                0.82f, yaw - 18f, null);
            OutilsPoseT1.ModeleExistant(parent,
                "Caisse empilée cluster bordure (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
                "wooden_crate_01/wooden_crate_01_2k.fbx",
                AuSol(centre + new Vector2(-1.05f, 0.35f), sol)
                    + Vector3.up * 0.62f,
                0.66f, yaw + 12f, null);
            // Pile de bois horizontale contre le cluster.
            for (int rang = 0; rang < 3; rang++)
                OutilsPoseT1.Boite(parent, "Pile de bois bordure",
                    AuSol(centre + new Vector2(0.2f, -1.15f), sol)
                        + Vector3.up * (0.16f + rang * 0.27f),
                    new Vector3(2.2f - rang * 0.35f, 0.24f, 0.55f),
                    rang % 2 == 0 ? matBoisSombre : matPlanches, yaw);
            NatureVolumetriqueP1.Poser(parent,
                "Buisson bas cluster bordure P1",
                AuSol(centre + new Vector2(1.5f, -0.7f), sol),
                0.6f, EspeceNatureP1.Buisson, yaw + 30f, 0f,
                Mathf.RoundToInt(centre.x + centre.y));
            NatureVolumetriqueP1.Poser(parent,
                "Buisson cluster bordure decoration simple P1",
                AuSol(centre + new Vector2(2.25f, -0.15f), sol),
                0.5f, EspeceNatureP1.Buisson, yaw - 24f, 0f,
                Mathf.RoundToInt(centre.x - centre.y) + 750);
        }

        static void PoserBanc(Transform parent, Vector3 solPos, float yawDeg,
                              Material matPlanches, Material matBoisSombre)
        {
            var banc = new GameObject("Banc sobre (planches chêne)");
            banc.transform.SetParent(parent, false);
            banc.transform.position = solPos;
            banc.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            Transform b = banc.transform;
            OutilsPoseT1.Boite(b, "Assise",
                solPos + b.TransformDirection(new Vector3(0f, 0.46f, 0f)),
                new Vector3(1.9f, 0.09f, 0.52f), matPlanches, yawDeg);
            OutilsPoseT1.Boite(b, "Dossier",
                solPos + b.TransformDirection(new Vector3(0f, 0.82f, 0.28f)),
                new Vector3(1.9f, 0.5f, 0.07f), matPlanches, yawDeg, -10f);
            foreach (float x in new[] { -0.8f, 0.8f })
                OutilsPoseT1.Boite(b, "Pied",
                    solPos + b.TransformDirection(new Vector3(x, 0.22f, 0f)),
                    new Vector3(0.12f, 0.44f, 0.46f), matBoisSombre, yawDeg);
        }

        static void PoserLampadaire(Transform parent, Vector3 solPos,
                                    Material matBoisSombre)
        {
            var lamp = new GameObject("Lampadaire allumé (bois + lanterne chaude)");
            lamp.transform.SetParent(parent, false);
            lamp.transform.position = solPos;
            OutilsPoseT1.Cylindre(lamp.transform, "Poteau",
                solPos + Vector3.up * 1.6f, 0.07f, 3.2f, matBoisSombre);
            var matLanterne = PaletteOliveT1.MateriauTeinte(
                "T1_LanterneChaude", new Color(0.98f, 0.82f, 0.55f), 0.35f,
                new Color(1.6f, 1.05f, 0.55f));
            OutilsPoseT1.Boite(lamp.transform, "Lanterne",
                solPos + Vector3.up * 3.35f,
                new Vector3(0.36f, 0.46f, 0.36f), matLanterne, 0f, 0f, false);
            OutilsPoseT1.Boite(lamp.transform, "Chapeau lanterne",
                solPos + Vector3.up * 3.66f,
                new Vector3(0.52f, 0.09f, 0.52f), matBoisSombre, 0f, 0f,
                false);
            var lumiereGo = new GameObject("Lumière lampadaire");
            lumiereGo.transform.SetParent(lamp.transform, false);
            lumiereGo.transform.position = solPos + Vector3.up * 3.35f;
            var lumiere = lumiereGo.AddComponent<Light>();
            lumiere.type = LightType.Point;
            lumiere.color = new Color(1f, 0.76f, 0.48f);
            lumiere.intensity = 7f;
            lumiere.range = 10f;
            lumiere.shadows = LightShadows.None;
        }

        static void PoserEtal(Transform parent, Vector3 solPos, float yawDeg,
                              Material matPlanches, Material matBoisSombre,
                              Material matTuiles, Material matDenrees)
        {
            var etal = new GameObject("Étal de marché (planches + tuiles)");
            etal.transform.SetParent(parent, false);
            etal.transform.position = solPos;
            etal.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            Transform e = etal.transform;
            foreach (var coin in new[]
                     {
                         new Vector3(-1.5f, 0f, -0.8f),
                         new Vector3(1.5f, 0f, -0.8f),
                         new Vector3(-1.5f, 0f, 0.8f),
                         new Vector3(1.5f, 0f, 0.8f),
                     })
                OutilsPoseT1.Cylindre(e, "Poteau étal",
                    solPos + e.TransformDirection(coin + Vector3.up * 1.15f),
                    0.06f, 2.3f, matBoisSombre);
            OutilsPoseT1.Boite(e, "Comptoir",
                solPos + e.TransformDirection(new Vector3(0f, 0.95f, -0.35f)),
                new Vector3(3.2f, 0.12f, 1.1f), matPlanches, yawDeg);
            OutilsPoseT1.Boite(e, "Caisse comptoir",
                solPos + e.TransformDirection(new Vector3(0f, 0.45f, -0.35f)),
                new Vector3(3.0f, 0.9f, 0.95f), matBoisSombre, yawDeg);
            OutilsPoseT1.Boite(e, "Auvent tuiles",
                solPos + e.TransformDirection(new Vector3(0f, 2.5f, 0f)),
                new Vector3(3.7f, 0.09f, 2.3f), matTuiles, yawDeg, 14f,
                false);
            // Étal garni (avant : comptoir vide, tournée Play
            // 14 h 05) : plateau de denrées image existante sur le
            // comptoir, caisses de denrées, tonneau au côté — même
            // traitement que les étals de place de la référence.
            OutilsPoseT1.Boite(e, "Denrées marché (image générée)",
                solPos + e.TransformDirection(new Vector3(0f, 1.14f, -0.35f)),
                new Vector3(2.9f, 0.22f, 0.95f), matDenrees, yawDeg);
            foreach (float x in new[] { -1.0f, 1.0f })
                OutilsPoseT1.ModeleExistant(parent,
                    "Caisse denrées comptoir (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
                    "wooden_crate_01/wooden_crate_01_2k.fbx",
                    solPos + e.TransformDirection(
                        new Vector3(x, 1.22f, -0.35f)),
                    0.42f, yawDeg + x * 10f, null);
            OutilsPoseT1.ModeleExistant(parent,
                "Tonneau étal bordure (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
                "wine_barrel_01/wine_barrel_01_2k.fbx",
                solPos + e.TransformDirection(new Vector3(-2.1f, 0f, -0.5f)),
                0.85f, yawDeg + 20f, null);
            OutilsPoseT1.ModeleExistant(parent,
                "Caisse étal bordure (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
                "wooden_crate_01/wooden_crate_01_2k.fbx",
                solPos + e.TransformDirection(new Vector3(2.1f, 0f, -0.4f)),
                0.78f, yawDeg - 14f, null);
        }

        static void PoserPanneau(Transform parent, Vector3 solPos,
                                 float yawDeg, Material matPlanches,
                                 Material matBoisSombre)
        {
            var panneau = new GameObject("Panneau indicateur (planches)");
            panneau.transform.SetParent(parent, false);
            panneau.transform.position = solPos;
            panneau.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            OutilsPoseT1.Cylindre(panneau.transform, "Poteau panneau",
                solPos + Vector3.up * 1.1f, 0.07f, 2.2f, matBoisSombre);
            OutilsPoseT1.Boite(panneau.transform, "Planche panneau",
                solPos + Vector3.up * 1.85f,
                new Vector3(1.5f, 0.34f, 0.06f), matPlanches, yawDeg);
            OutilsPoseT1.Boite(panneau.transform, "Planche panneau basse",
                solPos + Vector3.up * 1.42f,
                new Vector3(1.25f, 0.3f, 0.06f), matPlanches, yawDeg + 24f);
        }
    }
}
