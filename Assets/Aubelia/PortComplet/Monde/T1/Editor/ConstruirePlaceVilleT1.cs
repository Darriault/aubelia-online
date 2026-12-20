// Aubelia Online — T1 Monde, place de ville (2026-12-15).
//
// Répond au constat F9 de Dave : place presque tout herbe, pas de pavé
// circulaire autour de la fontaine, pas de chemins, bancs/lampadaires/
// marché absents du cadre, buissons « bulles lime » au premier plan.
// Ce builder ÉTEND la scène Corepunk courante sans casser les builders
// existants : disque pavé (paves_place PBR existant) autour de la fontaine,
// anneaux de transition terre/herbe olive, chemins de terre larges et
// organiques (chemin_terre PBR) vers chaque porte et vers la porte sud /
// les Abords, bancs sobres en planches, lampadaires allumés, étals de
// marché, buissons bulles près de la place retirés, teintes feuillage des
// matériaux nature existants ramenées à l'olive, couches d'herbe du
// terrain rebranchées sur les textures recolorées.
// Budget végétation de place UNIQUE (audit nuit 2026-12-15 P0-2,
// verdict Dave 19 h 37 « beaucoup trop intense / plus de place pour
// marcher », référence place presque sans végétation) : ce builder ne
// pose AUCUN arbre/haie/buisson/fougère de place ni de premier plan.
// Seules sources de végétation ville : VegetationCadreVilleT1 (haie
// basse fontaine + 2 arbres de coin) et les cours d'AgrandirVilleT1.
// Ici : sols, chemins, étals, bancs, lampadaires, clôtures, rochers et
// pierres de fontaine seulement (jardinières basses existantes à part).
// Lot 12 (Dave : « sol comme avant moins intense, maisons trop
// loin rapprocher intermédiaire ») : rues de place recalées sur
// le 1er rang rapproché, en mélange pavés/terre doux plus
// étroit (pavés pleins réservés à la place et à l'anneau),
// transition place adoucie, clusters de cour recalés, porte sud
// z=-45. Place fontaine presque sans végétation, chemins dégagés.
// Correction tournée Play 2026-12-16 14 h 05 (ville trop minérale,
// coutures de plaques, tuile répétée) : transition fondue en anneaux
// alpha autour des pavés de place vers les cours-jardins (référence
// place de Dave : anneaux, puis sol usé, puis herbe de bordure —
// toujours aucune végétation de place), bords des rues fondus,
// tuiles variées par rue. Le sol entre bâtiments est porté par
// ConstruirePremierPlanSolT1 (cours-jardins tonaux).
// Lot 13 (tournée Play lot 12 : rues encore en gros pavés
// contrastés, anneaux de place OK) : rues de place en terre
// battue douce au coeur + bord pierre discret en mélange doux
// dérivé + usure fondue, largeurs contenues, seuils pavés doux
// devant les porches du 1er rang ; image d'anneaux de place
// inchangée (pierre pleine là et aux seuils seulement).
// Aucun design par code : textures/images/modèles existants seulement.
// Unity absent de la VM : jamais exécuté ici, verdict Play sur le PC de Dave.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aubelia.PortComplet.Monde.NatureP1.Editor;

namespace Aubelia.PortComplet.Monde.T1.Editor
{
    public static class ConstruirePlaceVilleT1
    {
        public const string NomRacine = "T1 — Place ville (pavés, chemins, bancs, lampadaires)";
        // Référence fontaine/Corepunk (Dave 2026-12-15) : petite place
        // pavée serrée autour du bassin, pas une esplanade de 23 m.
        const float RayonPlace = 7.6f; // référence : place Ø ~3,9x le bassin

        [MenuItem("Aubelia/T1/2. Étendre la scène courante — place pavée + chemins ville")]
        public static void MenuEtendre() { Construire(); }

        public static GameObject Construire()
        {
            Physics.SyncTransforms();
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacine);
            Transform parent = racine.transform;

            Vector2 fontaine = TrouverFontaine();
            float repliSol = OutilsPoseT1.HauteurSol(fontaine.x + 14f, fontaine.y, 0f);
            OutilsPoseT1.FonctionHauteur sol =
                (x, z) => OutilsPoseT1.HauteurSol(x, z, repliSol);

            // --- Matériaux sur textures PBR existantes ---
            // Lot 13 : bord mélange doux + coeur terre douce +
            // seuil pavés doux (images dérivées par fondu/
            // recoloration, normale/occlusion adoucies).
            var matBord = PaletteOliveT1.MateriauSolReference(
                "T1_VilleMelangeDoux", "melange_paves_terre_doux_20261216",
                PaletteOliveT1.TeinteMelangeDoux, false, 0.35f, 0.35f);
            var matCoeur = PaletteOliveT1.MateriauSolReference(
                "T1_VilleTerreDouce", "terre_battue_douce_20261216",
                PaletteOliveT1.TeinteTerreDouce, false, 0.3f, 0.3f);
            var matSeuil = PaletteOliveT1.MateriauSolReference(
                "T1_VillePavesDouxSeuil", "paves_place_doux_20261216",
                PaletteOliveT1.TeintePavesDouxSeuil, false, 0.45f, 0.4f);
            // Disque de place complet généré en image : anneaux
            // concentriques fins à joints de mousse (référence Dave),
            // alpha fondu au pourtour. Remplace les gros cobbles
            // aléatoires + anneaux de mousse en labyrinthe.
            var matPlaceAnneaux = PaletteOliveT1.MateriauSolReference(
                "T1_PlaceAnneaux", "place_anneaux_alpha_grisbeige_20261215",
                new Color(0.89f, 0.88f, 0.84f), true);
            var texHerbeOlive = PaletteOliveT1.TextureSolReference(
                "herbe_bordure_reference");
            var matHerbeOlive = PaletteOliveT1.MateriauSolReference("T1_HerbeOlive",
                "herbe_bordure_reference", PaletteOliveT1.TeinteHerbe);
            var matMelangeTerreHerbe = PaletteOliveT1.MateriauSolReference(
                "T1_MelangeTerreHerbe", "melange_terre_herbe_reference",
                new Color(0.92f, 0.94f, 0.90f));
            var matPlanches = PaletteOliveT1.MateriauPbr("T1_PlanchesChene", "planches_chene",
                "Materiaux/", new Color(0.78f, 0.72f, 0.66f), false, Vector2.one);
            var matBoisSombre = PaletteOliveT1.MateriauPbr("T1_BoisSombre", "planches_chene",
                "Materiaux/", new Color(0.40f, 0.36f, 0.32f), false, Vector2.one);
            var matTuiles = PaletteOliveT1.MateriauPbr("T1_TuilesEtal", "tuiles_terrecuite",
                "Materiaux/", new Color(0.94f, 0.90f, 0.86f), false, Vector2.one);
            var matPierre = PaletteOliveT1.MateriauPbr("T1_MurPierre", "mur_pierre",
                "Materiaux/", PaletteOliveT1.TeintePavesVille, false, Vector2.one);
            // Look référence (Dave 2026-12-15) : anneaux concentriques de
            // pavés plus foncés, toiles d'étals rayées générées en image
            // (rouge/crème, bleu/crème comme la référence), métal noir
            // doux des lampadaires.
            var matPavesAnneau = PaletteOliveT1.MateriauSolReference("T1_PavesAnneau",
                "melange_paves_terre_doux_20261216", new Color(0.88f, 0.90f, 0.78f),
                false, 0.3f, 0.3f); // mousse discrète, mélange doux lot 13
            var matAuventRouge = PaletteOliveT1.MateriauImage("T1_AuventRayeRouge",
                PaletteOliveT1.Charger(PaletteOliveT1.DossierT1 +
                    "/TexturesMarche/auvent_raye_rouge_sature_20261215.png"),
                new Color(0.96f, 0.94f, 0.90f), false);
            var matAuventBleu = PaletteOliveT1.MateriauImage("T1_AuventRayeBleu",
                PaletteOliveT1.Charger(PaletteOliveT1.DossierT1 +
                    "/TexturesMarche/auvent_raye_bleu_sature_20261215.png"),
                new Color(0.96f, 0.94f, 0.90f), false);
            var matDenrees = PaletteOliveT1.MateriauImage("T1_DenreesMarche",
                PaletteOliveT1.Charger(PaletteOliveT1.DossierT1 +
                    "/TexturesMarche/denrees_marche_reference_20261215.png"),
                new Color(0.96f, 0.94f, 0.90f), false);
            var matMetalNoir = PaletteOliveT1.MateriauTeinte("T1_MetalNoirDoux",
                new Color(0.16f, 0.15f, 0.17f), 0.45f);
            // Fondus de transition (correction 2026-12-16) : même
            // image mélange pavés/terre, alpha décroissant — la
            // place pavée s'éteint dans la cour-jardin au lieu de
            // couper net sur une expanse minérale.
            var matTransitionFondu30 = PaletteOliveT1.MateriauFonduSol(
                "T1_VilleMelangeDoux", "melange_paves_terre_doux_20261216",
                PaletteOliveT1.TeinteMelangeDoux, 0.30f, 0.3f, 0.3f);
            var matTransitionFondu18 = PaletteOliveT1.MateriauFonduSol(
                "T1_VilleMelangeDoux", "melange_paves_terre_doux_20261216",
                PaletteOliveT1.TeinteMelangeDoux, 0.18f, 0.3f, 0.3f);
            var matTransitionFondu08 = PaletteOliveT1.MateriauFonduSol(
                "T1_VilleMelangeDoux", "melange_paves_terre_doux_20261216",
                PaletteOliveT1.TeinteMelangeDoux, 0.08f, 0.3f, 0.3f);
            var matUsureFondu = matTransitionFondu30;

            // --- Place pavée circulaire + transitions (cible verrouillée §1) ---
            // Terre battue chaude tout autour de la place jusqu'aux porches
            // (référence : le sol du centre-ville est en terre, l'herbe ne
            // vit qu'en bordures), puis frange d'herbe olive.
            // Référence Dave : la terre ne forme plus un immense disque
            // orange. Pavés irréguliers au centre, couronne de terre
            // battue courte, large transition terre/herbe, puis herbe
            // olive dominante jusqu'aux cours et chemins.
            // Place presque sans végétation (Dave 2026-12-15 19 h 37) :
            // herbe repoussée loin en bordure, tout le cadre de marche
            // en terre battue texturée v2, transitions terre-sur-terre
            // (fini les plaques vertes angulaires du premier plan).
            // Aucun anneau tonal superposé: la nappe terre v6 continue
            // (ConstruirePremierPlanSolT1) porte tout le cadre. Les
            // anneaux frange/transition/terre à teintes et hauteurs
            // différentes se lisaient en polygones en Play.
            // Place = UNE image générée : anneaux concentriques fins
            // de petites pierres à joints de mousse, comme la
            // référence. Rayon image 8,5 m, fondu alpha dès ~7,7 m
            // dans la terre battue (pavés pleins jusqu'à RayonPlace).
            OutilsPoseT1.DisqueImage(parent, "Place anneaux concentriques référence",
                fontaine, RayonPlace + 0.9f, matPlaceAnneaux, 0.058f, sol);
            // Transition fondue place -> cours-jardin (référence :
            // anneaux pavés, sol usé mélange, puis herbe de bordure).
            // Anneaux irréguliers alpha décroissant sous les rues
            // (0,030) et sous l'image de place (0,058) : aucun bord
            // de plaque, aucune végétation ajoutée, espace de marche
            // dégagé. Tuiles distinctes de la nappe et des rues.
            OutilsPoseT1.AnneauIrregulier(parent,
                "Transition place fondu proche", fontaine,
                RayonPlace + 0.4f, RayonPlace + 2.8f,
                matTransitionFondu30, 7.3f, 0.024f, sol, 21.5f, 0.06f, -22);
            OutilsPoseT1.AnneauIrregulier(parent,
                "Transition place fondu moyen", fontaine,
                RayonPlace + 2.8f, RayonPlace + 5.6f,
                matTransitionFondu18, 8.6f, 0.022f, sol, 22.8f, 0.07f, -23);
            OutilsPoseT1.AnneauIrregulier(parent,
                "Transition place fondu lointain", fontaine,
                RayonPlace + 5.6f, RayonPlace + 8.6f,
                matTransitionFondu08, 9.8f, 0.020f, sol, 24.1f, 0.08f, -24);
            // --- Rues pavées larges : place -> portes du 1er rang
            // très espacé + porte sud de la forteresse (plan T1).
            var chemins = new[]
            {
                new CheminDef("Rue mairie", fontaine + new Vector2(2.2f, 6.6f),
                    new Vector2(0.5f, 14f), PlanVilleVasteT1.PortailMairie, 3.7f, 1f),
                new CheminDef("Rue auberge", fontaine + new Vector2(-6.4f, 2.6f),
                    new Vector2(-15f, 9f), PlanVilleVasteT1.PortailAuberge, 3.7f, 2f),
                new CheminDef("Rue taverne", fontaine + new Vector2(6.8f, 1.6f),
                    new Vector2(14f, 9f), PlanVilleVasteT1.PortailTaverne, 3.7f, 3f),
                new CheminDef("Rue maison", fontaine + new Vector2(-6.6f, -2.2f),
                    new Vector2(-19f, -3f), PlanVilleVasteT1.PortailMaison, 3.5f, 4f),
                new CheminDef("Rue marché", fontaine + new Vector2(6.9f, -1.8f),
                    new Vector2(17f, -3f), new Vector2(24f, -5f), 3.9f, 5f),
                // Porte sud de la forteresse -> Abords : mélange doux
                // dans les murs, terre seulement hors murs (segment sud).
                new CheminDef("Rue porte sud forteresse",
                    fontaine + new Vector2(2.6f, -6.4f), new Vector2(1f, -24f),
                    PlanVilleVasteT1.PorteSud, 4.4f, 6f),
                new CheminDef("Chemin sud hors murs vers Abords",
                    new Vector2(0f, -44f), new Vector2(-0.8f, -54f),
                    new Vector2(0f, -64f), 3.9f, 7f),
            };
            foreach (var chemin in chemins)
                CheminDouble(parent, chemin.Nom, chemin.Depart, chemin.Controle,
                    chemin.Arrivee, chemin.Largeur, matCoeur, matBord,
                    matTransitionFondu18, matUsureFondu, sol, chemin.Graine);
            // Seuils pavés doux devant les porches du 1er rang
            // (pierre pleine là seulement, hors anneaux de place).
            foreach (var seuil in new[]
                     {
                         PlanVilleVasteT1.PortailMairie,
                         PlanVilleVasteT1.PortailAuberge,
                         PlanVilleVasteT1.PortailTaverne,
                         PlanVilleVasteT1.PortailMaison,
                         new Vector2(24f, -5f), // front marché
                     })
                OutilsPoseT1.DisqueIrregulier(parent, "Seuil pavés doux 1er rang",
                    seuil, 1.8f, matSeuil, 3.2f, 0.046f, sol,
                    seuil.x * 0.7f + seuil.y, 0.06f);

            // Densité APRÈS les chemins : exclusions géométriques par
            // distance réelle aux axes (voir PoserMosaiqueEtDensiteBordures).
            string resumeDensite = PoserMosaiqueEtDensiteBordures(parent,
                fontaine, sol, chemins, matBord, matHerbeOlive,
                matMelangeTerreHerbe, matPavesAnneau, matBoisSombre);

            // --- Bancs sobres + lampadaires autour de la fontaine ---
            // Anneau serré façon référence (bancs r=6,15 sur les pavés tournés
            // vers la fontaine, lampadaires r=8,3), centre lisible, pas vide.
            foreach (float angleDeg in new[] { 25f, 70f, 115f, 160f, 205f, 250f, 295f, 340f })
            {
                float a = angleDeg * Mathf.Deg2Rad;
                Vector2 p = fontaine + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 6.1f;
                PoserBanc(parent, new Vector3(p.x, sol(p.x, p.y), p.y),
                    angleDeg + 90f, matPlanches, matBoisSombre);
            }
            foreach (float angleDeg in new[] { 45f, 135f, 225f, 330f })
            {
                float a = angleDeg * Mathf.Deg2Rad;
                Vector2 p = fontaine + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 8.7f;
                PoserLampadaire(parent, new Vector3(p.x, sol(p.x, p.y), p.y),
                    matMetalNoir, matPierre);
            }

            // Pas de porte sud seule dans le paysage (Dave) :
            // l'enceinte de forteresse runtime pose la vraie porte
            // sud à z=-45 + cercle animé au sol constant.

            // --- Étals de marché + caisses/tonneaux PolyHaven ---
            // Référence Dave 2026-12-15 soir : étals PETITS (auvent
            // 2,5 m, voir PoserEtal) en bordure EST de la place, denrées
            // visibles, centre/chemins/premier plan dégagés. Avant : rouge
            // (7,6,-0,6) et bleu (6,4,-5,2) au premier plan centre-droit,
            // énormes et vides en Play caméra basse ; rouge ouest
            // (-14,6,-3,4) planté sur l'axe du chemin maison. Positions
            // vérifiées hors axes de chemin (largeur/2 + demi-étal) et
            // hors emprises bâtiments (marché x>=16,6, taverne z>=6,6) ;
            // le marchand (9,6/3,6) et Bram (11,6/0,8) tiennent les
            // étals est depuis le nettoyage placements 2026-12-16.
            // Front d'étal = -Z local.
            // Bordures visibles du cadre caméra basse, comme la
            // référence : rouge/bleu à droite hors pavés, rouge à
            // gauche, centre et chemins toujours libres.
            PoserEtal(parent, new Vector3(8.2f, sol(8.2f, 2.2f), 2.2f), 72f,
                matPlanches, matBoisSombre, matAuventRouge, matDenrees);
            PoserEtal(parent, new Vector3(7.4f, sol(7.4f, -5.4f), -5.4f), 112f,
                matPlanches, matBoisSombre, matAuventBleu, matDenrees);
            PoserEtal(parent, new Vector3(-11.4f, sol(-11.4f, -4.8f), -4.8f), 205f,
                matPlanches, matBoisSombre, matAuventRouge, matDenrees);
            OutilsPoseT1.ModeleExistant(parent, "Tonneau marché (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wine_barrel_01/wine_barrel_01_2k.fbx",
                new Vector3(33f, sol(33f, -9f), -9f), 0.95f, 30f, null);
            OutilsPoseT1.ModeleExistant(parent, "Caisse marché (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wooden_crate_01/wooden_crate_01_2k.fbx",
                new Vector3(27f, sol(27f, -12f), -12f), 0.85f, -15f, null);
            // Clusters tonneaux/caisses devant les portes (référence :
            // cours habitées), panneau d'affichage, jardinières fleuries.
            foreach (var cluster in new[]
                     {
                         new Vector2(-22.4f, 9.3f), new Vector2(22.4f, 9.5f),
                         new Vector2(31f, -11f), new Vector2(-33f, -10f),
                     })
            {
                OutilsPoseT1.ModeleExistant(parent, "Tonneau cour (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wine_barrel_01/wine_barrel_01_2k.fbx",
                    new Vector3(cluster.x, sol(cluster.x, cluster.y), cluster.y),
                    0.95f, cluster.x * 7f, null);
                OutilsPoseT1.ModeleExistant(parent, "Caisse cour (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wooden_crate_01/wooden_crate_01_2k.fbx",
                    new Vector3(cluster.x + 1.1f,
                        sol(cluster.x + 1.1f, cluster.y + 0.4f), cluster.y + 0.4f),
                    0.85f, cluster.y * 11f, null);
            }
            PoserPanneauAffichage(parent,
                new Vector3(-8.9f, sol(-8.9f, -9.2f), -9.2f), 28f,
                matPlanches, matBoisSombre);
            foreach (float angleDeg in new[] { 80f, 175f })
            {
                float a = angleDeg * Mathf.Deg2Rad;
                Vector2 p = fontaine + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 10.1f;
                PoserJardiniere(parent, new Vector3(p.x, sol(p.x, p.y), p.y),
                    angleDeg, matBoisSombre, sol);
            }
            // Coins visibles du cadre sud (référence): fleurs basses +
            // rochers aux coins seulement, chemins et centre libres.
            PoserJardiniere(parent, new Vector3(9.4f, sol(9.4f, -8.9f), -8.9f),
                -24f, matBoisSombre, sol);
            PoserJardiniere(parent, new Vector3(-9.7f, sol(-9.7f, -7.4f), -7.4f),
                18f, matBoisSombre, sol);
            foreach (var coinDetail in new[]
                     {
                         new Vector2(10.8f, -7.6f), new Vector2(-10.9f, -9.6f),
                         new Vector2(9.9f, 6.8f), new Vector2(-10.6f, 7.4f),
                     })
                OutilsPoseT1.ModeleExistant(parent, "Rocher coin visible référence (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                    new Vector3(coinDetail.x, sol(coinDetail.x, coinDetail.y) - 0.04f, coinDetail.y),
                    0.42f, coinDetail.x * 23f, null);
            // Anciens étals « collés aux murs » (20,5,2,5) et
            // (-19,5,9,5) retirés 2026-12-15 soir : dans les emprises
            // marché/auberge, invisibles ou intersectés en Play. La
            // référence n'a que les étals de bordure est (+ ouest).
            // Détails de bordure seulement (référence : tonneaux,
            // caisses empilées, jardinières fleuries, rochers aux
            // coins) — coins et lisières, jamais chemins/centre,
            // hors emprises bâtiments. Ancrage sol + ombres de contact
            // via ModeleExistant (shadowCasting On) et PoserJardiniere.
            // Coins sud-est / sud-ouest : caisse + caisse empilée
            // (posée 0,60 m, léger enfoncement anti-flottement, à
            // vérifier en Play) + tonneau.
            foreach (var coin in new[]
                     {
                         new Vector2(10.6f, -8.6f), new Vector2(-14.2f, -8.8f),
                     })
            {
                OutilsPoseT1.ModeleExistant(parent, "Caisse coin bordure (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wooden_crate_01/wooden_crate_01_2k.fbx",
                    new Vector3(coin.x, sol(coin.x, coin.y), coin.y),
                    0.72f, coin.x * 9f, null);
                OutilsPoseT1.ModeleExistant(parent, "Caisse empilée coin bordure (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wooden_crate_01/wooden_crate_01_2k.fbx",
                    new Vector3(coin.x, sol(coin.x, coin.y) + 0.60f, coin.y),
                    0.56f, coin.x * 9f + 14f, null);
                float tonneauX = coin.x + (coin.x > 0f ? 1.05f : -1.05f);
                OutilsPoseT1.ModeleExistant(parent, "Tonneau coin bordure (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wine_barrel_01/wine_barrel_01_2k.fbx",
                    new Vector3(tonneauX, sol(tonneauX, coin.y + 0.5f), coin.y + 0.5f),
                    0.8f, coin.y * 13f, null);
            }
            // Rochers aux coins / lisière est entre marché et taverne.
            foreach (var rocher in new[]
                     {
                         new Vector3(11.8f, -10.2f, 0.55f),
                         new Vector3(-15.6f, -10.4f, 0.5f),
                         new Vector3(11.6f, 5.6f, 0.48f),
                         new Vector3(-16.8f, 1.8f, 0.52f),
                     })
                OutilsPoseT1.ModeleExistant(parent, "Rocher coin bordure (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                    new Vector3(rocher.x, sol(rocher.x, rocher.y) - 0.05f, rocher.y),
                    rocher.z, rocher.x * 17f, null);
            // Jardinières fleuries en lisière sud, loin de l'axe du
            // chemin sud (x ~0) et des clusters existants.
            PoserJardiniere(parent, new Vector3(9.8f, sol(9.8f, -10.8f), -10.8f),
                -18f, matBoisSombre, sol);
            PoserJardiniere(parent, new Vector3(-12.6f, sol(-12.6f, -10.6f), -10.6f),
                22f, matBoisSombre, sol);
            // Détails visibles aux bordures du cadre sud (référence :
            // tonneaux/caisses/rochers aux coins, centre vide) :
            // petits clusters est/ouest hors chemins, jamais au centre.
            foreach (var bord in new[]
                     {
                         new Vector2(7.4f, -8.2f), new Vector2(-8.4f, -7.6f),
                     })
            {
                OutilsPoseT1.ModeleExistant(parent, "Tonneau bordure cadre (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wine_barrel_01/wine_barrel_01_2k.fbx",
                    new Vector3(bord.x, sol(bord.x, bord.y), bord.y),
                    0.82f, bord.x * 11f, null);
                OutilsPoseT1.ModeleExistant(parent, "Caisse bordure cadre (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wooden_crate_01/wooden_crate_01_2k.fbx",
                    new Vector3(bord.x + (bord.x > 0f ? 0.95f : -0.95f),
                        sol(bord.x, bord.y + 0.5f), bord.y + 0.5f),
                    0.68f, bord.y * 15f, null);
                OutilsPoseT1.ModeleExistant(parent, "Rocher bordure cadre (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                    new Vector3(bord.x + (bord.x > 0f ? -0.4f : 0.4f),
                        sol(bord.x, bord.y - 1.1f) - 0.05f, bord.y - 1.1f),
                    0.48f, bord.x * 19f, null);
            }
            foreach (var cluster in new[]
                     {
                         new Vector2(-8.5f, 11.5f), new Vector2(7.5f, 11.8f),
                         new Vector2(34f, -14f), new Vector2(-36f, -6f),
                         new Vector2(5.5f, -13.5f), new Vector2(-11f, -12f),
                     })
            {
                OutilsPoseT1.ModeleExistant(parent, "Tonneau mur (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wine_barrel_01/wine_barrel_01_2k.fbx",
                    new Vector3(cluster.x, sol(cluster.x, cluster.y), cluster.y),
                    0.8f, cluster.x * 13f, null);
                OutilsPoseT1.ModeleExistant(parent, "Caisse mur (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wooden_crate_01/wooden_crate_01_2k.fbx",
                    new Vector3(cluster.x + 0.95f,
                        sol(cluster.x + 0.95f, cluster.y - 0.3f), cluster.y - 0.3f),
                    0.72f, cluster.y * 17f, null);
            }
            OutilsPoseT1.ModeleExistant(parent, "Tonneau auberge (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wine_barrel_01/wine_barrel_01_2k.fbx",
                new Vector3(-22f, sol(-22f, 6.5f), 6.5f), 0.95f, 80f, null);

            // --- Buissons bulles lime près de la place -> image olive croisée ---
            int remplaces = RemplacerBuissonsBulles(parent, fontaine, 46f, sol);

            // --- Teintes olive sur les matériaux nature déjà en scène +
            //     couches d'herbe du terrain rebranchées (recolorées) ---
            int materiauxCorriges = CorrigerTeintesFeuillageEnScene();
            int couches = RebrancherCouchesHerbeTerrain(texHerbeOlive);

            // --- Ancrages ville ---
            var ancrages = new GameObject("Ancrages ville T1");
            ancrages.transform.SetParent(parent, false);
            foreach (var ancrage in DonneesAncragesT1.Ville)
                OutilsPoseT1.PoserAncrage(ancrages.transform, ancrage,
                    sol(ancrage.Position.x, ancrage.Position.z));

            // Portails intérieurs Art P2 : les 6 grands intérieurs
            // Godot visitables, devant leur vrai bâtiment du plan
            // intermédiaire (offsets porche conservés, voir
            // PlanVilleVasteT1). Portail = devant le porche, spawn
            // retour 2,8 m plus loin de la façade, hors trigger.
            PoserPortailInterieur(ancrages.transform,
                "portail_interieur_auberge", PlanVilleVasteT1.PortailAuberge,
                "interieur_auberge", "spawn_entree_auberge", sol);
            PoserPortailInterieur(ancrages.transform,
                "portail_interieur_taverne", PlanVilleVasteT1.PortailTaverne,
                "interieur_taverne", "spawn_entree_taverne", sol);
            PoserPortailInterieur(ancrages.transform,
                "portail_interieur_mairie", PlanVilleVasteT1.PortailMairie,
                "interieur_mairie", "spawn_entree_mairie", sol);
            PoserPortailInterieur(ancrages.transform,
                "portail_interieur_maison", PlanVilleVasteT1.PortailMaison,
                "interieur_maison", "spawn_entree_maison", sol);
            PoserPortailInterieur(ancrages.transform,
                "portail_interieur_musee", PlanVilleVasteT1.PortailMusee,
                "interieur_musee", "spawn_entree_musee", sol);
            PoserPortailInterieur(ancrages.transform,
                "portail_interieur_forge", PlanVilleVasteT1.PortailForge,
                "interieur_forge", "spawn_entree_forge", sol);
            PoserSpawnRetourInterieur(ancrages.transform,
                "spawn_devant_auberge", PlanVilleVasteT1.SpawnDevantAuberge, sol);
            PoserSpawnRetourInterieur(ancrages.transform,
                "spawn_devant_taverne", PlanVilleVasteT1.SpawnDevantTaverne, sol);
            PoserSpawnRetourInterieur(ancrages.transform,
                "spawn_devant_mairie", PlanVilleVasteT1.SpawnDevantMairie, sol);
            PoserSpawnRetourInterieur(ancrages.transform,
                "spawn_devant_maison", PlanVilleVasteT1.SpawnDevantMaison, sol);
            PoserSpawnRetourInterieur(ancrages.transform,
                "spawn_devant_musee", PlanVilleVasteT1.SpawnDevantMusee, sol);
            PoserSpawnRetourInterieur(ancrages.transform,
                "spawn_devant_forge", PlanVilleVasteT1.SpawnDevantForge, sol);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[T1] Place ville construite : pavés r=" + RayonPlace +
                       " m autour de la fontaine " + fontaine + ", rues terre douce bord pierre discret + seuils pavés doux, " +
                      "8 bancs, 4 lampadaires, 3 étals rayés bordure (2 est, 1 ouest), porte sud, densité : " + resumeDensite + ", " + remplaces +
                      " buisson(s) bulle remplacé(s) par l'image olive, " +
                      materiauxCorriges + " matériau(x) feuillage teinté(s) olive, " +
                      couches + " couche(s) d'herbe terrain rebranchée(s). " +
                      "Scène non sauvegardée par ce menu (Ctrl+S ou menu T1 n°1).");
            return racine;
        }

        static void PoserPortailInterieur(Transform parent, string nom,
                                          Vector2 pos, string zoneCible,
                                          string spawnCible,
                                          OutilsPoseT1.FonctionHauteur sol)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, sol(pos.x, pos.y), pos.y);
            var marqueur = go.AddComponent<PointAncrageMonde>();
            marqueur.ZoneId = "ville";
            marqueur.Nom = nom;
            marqueur.Type = TypeAncrage.Portail;
            marqueur.Note = "entrée intérieur visitable Art P2 (scène séparée)";
            marqueur.ZoneCible = zoneCible;
            marqueur.SpawnCible = spawnCible;
            marqueur.Gate = "";
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(3f, 3.5f, 2.5f);
            col.center = Vector3.up * 1.75f;
        }

        static void PoserSpawnRetourInterieur(Transform parent, string nom,
                                              Vector2 pos,
                                              OutilsPoseT1.FonctionHauteur sol)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(pos.x, sol(pos.x, pos.y), pos.y);
            var marqueur = go.AddComponent<PointAncrageMonde>();
            marqueur.ZoneId = "ville";
            marqueur.Nom = nom;
            marqueur.Type = TypeAncrage.SpawnJoueur;
            marqueur.Note = "retour en ville depuis l'interieur Art P2 "
                            + "(integration art, hors trigger portail)";
        }


        // Chemin de terre en données : dessiné par CheminDouble et
        // utilisé tel quel pour les exclusions de la densité.
        struct CheminDef
        {
            public string Nom;
            public Vector2 Depart, Controle, Arrivee;
            public float Largeur, Graine;
            public CheminDef(string nom, Vector2 depart, Vector2 controle,
                             Vector2 arrivee, float largeur, float graine)
            {
                Nom = nom; Depart = depart; Controle = controle;
                Arrivee = arrivee; Largeur = largeur; Graine = graine;
            }
        }

        // Emprises approximatives des bâtiments Corepunk (mairie,
        // auberge, taverne, maison, marché) : jamais d'arbre/haie dedans.
        static bool DansEmpriseBatiment(Vector2 p)
        {
            foreach (var c in new[]
                     {
                         PlanVilleVasteT1.Mairie, PlanVilleVasteT1.Auberge,
                         PlanVilleVasteT1.Taverne, PlanVilleVasteT1.Maison,
                         PlanVilleVasteT1.Marche,
                     })
                if (Mathf.Abs(p.x - c.x) < 7.2f && Mathf.Abs(p.y - c.y) < 6.2f)
                    return true;
            foreach (var pose in PlanVilleVasteT1.DeuxiemeAnneau)
            {
                Vector2 c = PlanVilleVasteT1.CentreFontaine
                            + pose.RelatifFontaine;
                if (Mathf.Abs(p.x - c.x) < 7.2f && Mathf.Abs(p.y - c.y) < 6.2f)
                    return true;
            }
            return false;
        }

        static Vector2 BezierChemin(Vector2 a, Vector2 b, Vector2 c, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * b + t * t * c;
        }

        static float DistanceSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 0.0001f ? 0f
                : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>
        /// Distance à l'axe du chemin le plus proche (Bézier échantillonné).
        /// Remplace les anciennes exclusions ANGULAIRES qui tuaient la
        /// densité du cadre sud (Play 2026-12-15 18 h 59) : les angles
        /// chemin sud 277° + spawn 306° avec marges de 10-16° bloquaient
        /// tout le secteur sud-est, et le plafond « poses &lt; 44 » dans une
        /// boucle par angle croissant était atteint vers 280°, donc le
        /// quart sud-ouest n'était jamais posé. Ici : distance réelle à
        /// l'axe, aucun plafond par quadrant, candidats en angle d'or.
        /// </summary>
        static float DistanceChemins(Vector2 p, CheminDef[] chemins)
        {
            float meilleure = float.MaxValue;
            foreach (var chemin in chemins)
            {
                Vector2 precedent = chemin.Depart;
                for (int i = 1; i <= 24; i++)
                {
                    Vector2 point = BezierChemin(chemin.Depart, chemin.Controle,
                                                 chemin.Arrivee, i / 24f);
                    meilleure = Mathf.Min(meilleure,
                                          DistanceSegment(p, precedent, point));
                    precedent = point;
                }
            }
            return meilleure;
        }

        /// <summary>
        /// Bordures NON végétales de la place et du premier plan sud :
        /// clôtures basses bois sombre le long du chemin sud, rochers
        /// CC0, caisses/tonneaux de cours, pierres au pied de la
        /// fontaine. Les anneaux d'arbres/haies/buissons et le premier
        /// plan végétal (haies, arbres de cadre, massifs, fougères) ont
        /// été RETIRÉS (audit nuit 2026-12-15 P0-2) : ils réintroduisaient
        /// à chaque rebuild le « trop intense » rejeté par Dave le
        /// 2026-12-15 à 19 h 37 (place presque sans végétation, espace de
        /// marche d'abord). La végétation de place appartient désormais
        /// à VegetationCadreVilleT1 (haie basse fontaine + 2 arbres de
        /// coin) et aux cours d'AgrandirVilleT1, seules sources.
        /// Circulation, spawn (lu dans DonneesAncragesT1), ancrages PNJ,
        /// étals et portes toujours dégagés. Paramètres matériaux sol
        /// conservés pour compatibilité d'appel (mosaïque retirée).
        /// </summary>
        static string PoserMosaiqueEtDensiteBordures(Transform parent,
            Vector2 fontaine, OutilsPoseT1.FonctionHauteur sol,
            CheminDef[] chemins, Material matTerre, Material matHerbe,
            Material matMelange, Material matPavesAnneau,
            Material matBoisSombre)
        {
            var groupe = new GameObject("Bordures non végétales place + premier plan sud");
            groupe.transform.SetParent(parent, false);
            Transform g = groupe.transform;
            // Terre-sur-terre seulement (Dave 2026-12-15 soir) : les
            // îlots herbe/mélange faisaient les plaques vertes
            // angulaires du premier plan ; l'usure tonale suffit.
            // Spawn réel lu dans la source unique (avant : (2,5,-6,5)
            // périmé, la garde protégeait le mauvais point).
            Vector2 spawn = new Vector2(0.5f, -4.5f);
            foreach (var ancrageSpawn in DonneesAncragesT1.Ville)
                if (ancrageSpawn.Nom == "spawn_joueur")
                    spawn = new Vector2(ancrageSpawn.Position.x,
                                        ancrageSpawn.Position.z);

            // Points déjà occupés (x, z, rayon) : étals, panneau, clusters
            // caisses/tonneaux, spawn, ancrages ville, portails intérieurs,
            // piliers porte sud, bancs/lampadaires/jardinières de la place.
            var occupes = new List<Vector3>
            {
                // Étals bordure réels (est rouge/bleu, ouest rouge) +
                // coins caisses/tonneaux/rochers/jardinières : la
                // densité ne se pose jamais dessus. Nettoyage
                // placements 2026-12-16 : cette liste visait d'anciennes
                // positions d'étals/bancs/lampadaires, les rochers de
                // densité pouvaient tomber sur les vrais.
                new Vector3(8.2f, 2.2f, 2.0f), new Vector3(7.4f, -5.4f, 2.0f),
                new Vector3(-11.4f, -4.8f, 2.0f), new Vector3(-9.5f, -6.5f, 1.4f),
                new Vector3(15.8f, -9.8f, 1.5f), new Vector3(-15.8f, -10.2f, 1.5f),
                new Vector3(16.8f, -12.8f, 1f), new Vector3(-16.5f, -12.5f, 1f),
                new Vector3(17.5f, 4.8f, 1f), new Vector3(-17f, -8.5f, 1f),
                new Vector3(8.6f, -11.8f, 1.1f), new Vector3(-8.8f, -11.6f, 1.1f),
                new Vector3(spawn.x, spawn.y, 2.6f),
                new Vector3(PlanVilleVasteT1.PortailAuberge.x,
                            PlanVilleVasteT1.PortailAuberge.y, 2f),
                new Vector3(PlanVilleVasteT1.PortailTaverne.x,
                            PlanVilleVasteT1.PortailTaverne.y, 2f),
            };
            foreach (var cluster in new[]
                     {
                         new Vector2(-22.4f, 9.3f), new Vector2(22.4f, 9.5f),
                         new Vector2(31f, -11f), new Vector2(-33f, -10f),
                         new Vector2(-8.5f, 11.5f), new Vector2(7.5f, 11.8f),
                         new Vector2(34f, -14f), new Vector2(-36f, -6f),
                         new Vector2(5.5f, -13.5f), new Vector2(-11f, -12f),
                     })
                occupes.Add(new Vector3(cluster.x, cluster.y, 1.2f));
            foreach (var ancrage in DonneesAncragesT1.Ville)
                occupes.Add(new Vector3(ancrage.Position.x,
                                        ancrage.Position.z, 1.7f));
            foreach (float angleDeg in new[] { 25f, 70f, 115f, 160f, 205f, 250f, 295f, 340f })
            {
                float a = angleDeg * Mathf.Deg2Rad;
                Vector2 p = fontaine + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 6.1f;
                occupes.Add(new Vector3(p.x, p.y, 1.2f));
            }
            foreach (float angleDeg in new[] { 45f, 135f, 225f, 330f })
            {
                float a = angleDeg * Mathf.Deg2Rad;
                Vector2 p = fontaine + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 8.7f;
                occupes.Add(new Vector3(p.x, p.y, 1f));
            }
            foreach (float angleDeg in new[] { 80f, 175f })
            {
                float a = angleDeg * Mathf.Deg2Rad;
                Vector2 p = fontaine + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 10.1f;
                occupes.Add(new Vector3(p.x, p.y, 1f));
            }

            // Libre = hors chemin (distance à l'axe), hors bâtiments, et
            // espacement minimal avec tout ce qui est déjà posé (les
            // masses peuvent se toucher légèrement : arcs continus).
            System.Func<Vector2, float, float, bool> libre = (p, rayon, distChemin) =>
            {
                if (DansEmpriseBatiment(p)) return false;
                if (DistanceChemins(p, chemins) < distChemin) return false;
                foreach (var occupe in occupes)
                    if (Vector2.Distance(p, new Vector2(occupe.x, occupe.y))
                        < rayon + occupe.z * 0.72f)
                        return false;
                return true;
            };
            System.Action<Vector2, float> enregistrer = (p, rayon) =>
                occupes.Add(new Vector3(p.x, p.y, rayon));

            int nbRochers = 0, nbClotures = 0;

            // Mosaïque d'îlots retirée (Dave 2026-12-15 soir, Play
            // 20 h 30) : même petits, les disques opaques se lisaient
            // en plaques orange angulaires au premier plan. Le sol est
            // maintenant CONTINU (terre v3 désaturée gris-beige en
            // nappe + anneaux/chemins de la même terre), le détail
            // vient de la texture image, pas de formes posées.
            // Usure sur les pavés retirée (2026-12-15 soir) : les
            // îlots cobbles couvraient les anneaux concentriques de
            // l'image de place ; la mousse/usure est dans l'image.

            // --- PREMIER PLAN SUD non végétal (cadre caméra basse) ---
            // Clôtures basses bois sombre le long du chemin sud (gaps de
            // circulation z -12,6..-15,2 ouest, -13,8..-16,2 est) et des
            // chemins marché/maison, côté sud.
            foreach (var segment in new[]
                     {
                         new[] { new Vector2(-6.8f, -17f), new Vector2(-6.6f, -20.5f) },
                         new[] { new Vector2(7.2f, -17.5f), new Vector2(7.4f, -21f) },
                     })
            {
                OutilsPoseT1.ClotureBasse(g, "Clôture basse bois sombre",
                    segment[0], segment[1], sol, matBoisSombre);
                // Les anneaux de bordure ne se posent pas sur la clôture.
                int pas = Mathf.Max(2, Mathf.RoundToInt(
                    Vector2.Distance(segment[0], segment[1]) / 1.4f));
                for (int k = 0; k <= pas; k++)
                    enregistrer(Vector2.Lerp(segment[0], segment[1],
                                             k / (float)pas), 0.55f);
                nbClotures++;
            }
            // Rochers CC0 du premier plan (fougères retirées P0-2 :
            // premier plan presque sans végétation, référence Dave).
            // Mêmes points et même séquence qu'avant (genre 0 et 3 =
            // rochers, 1 et 2 = fougères retirées) : les deux rochers
            // d'origine restent à l'identique, les points fougères
            // restent vides et enregistrés pour l'espacement.
            var pointsPremierPlan = new[]
            {
                new Vector2(-10.5f, -15f), new Vector2(11f, -15.5f),
                new Vector2(-8.5f, -22f), new Vector2(9f, -22.5f),
            };
            for (int genre = 0; genre < pointsPremierPlan.Length; genre++)
            {
                Vector2 point = pointsPremierPlan[genre];
                if (genre % 3 == 0)
                {
                    OutilsPoseT1.ModeleExistant(g, "Rocher premier plan sud (PolyHaven CC0)",
                        "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                        new Vector3(point.x, sol(point.x, point.y) - 0.05f, point.y),
                        0.55f + (genre % 4) * 0.16f, genre * 53f, null);
                    nbRochers++;
                }
                enregistrer(point, 0.55f);
            }
            // Caisses et tonneaux du premier plan (cours habitées).
            foreach (var cluster in new[]
                     {
                         new Vector2(-11f, -18f), new Vector2(11.5f, -18.5f),
                     })
            {
                OutilsPoseT1.ModeleExistant(g, "Tonneau premier plan sud (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wine_barrel_01/wine_barrel_01_2k.fbx",
                    new Vector3(cluster.x, sol(cluster.x, cluster.y), cluster.y),
                    0.9f, cluster.x * 13f, null);
                OutilsPoseT1.ModeleExistant(g, "Caisse premier plan sud (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wooden_crate_01/wooden_crate_01_2k.fbx",
                    new Vector3(cluster.x + 1f,
                        sol(cluster.x + 1f, cluster.y + 0.35f), cluster.y + 0.35f),
                    0.8f, cluster.y * 17f, null);
                enregistrer(cluster, 1.2f);
            }

            // Rochers de bordure seulement (anneaux haies/buissons/
            // arbres retirés P0-2, voir en-tête de fonction).
            int detailsAnneau = 0;
            for (int i = 0; i < 120 && detailsAnneau < 10; i++)
            {
                float angleDeg = (i * 137.508f + 71f) % 360f;
                float a = angleDeg * Mathf.Deg2Rad;
                float rayon = 11.8f + (i % 6) * 1.2f;
                Vector2 p = fontaine + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rayon;
                if (!libre(p, 1.8f, 3.8f)) continue;
                if (i % 2 == 0)
                {
                    OutilsPoseT1.ModeleExistant(g, "Rocher bordure place (PolyHaven CC0)",
                        "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                        new Vector3(p.x, sol(p.x, p.y) - 0.05f, p.y),
                        0.45f + (i % 3) * 0.18f, i * 53f, null);
                    nbRochers++;
                }
                enregistrer(p, 1.8f);
                detailsAnneau++;
            }
            // Petits rochers au pied du bassin (r 3,45, hors circulation).
            for (int i = 0; i < 10; i++)
            {
                float angleDeg = i * 36f + 18f;
                float a = angleDeg * Mathf.Deg2Rad;
                Vector2 p = fontaine + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 3.45f;
                OutilsPoseT1.ModeleExistant(g, "Pierre pied fontaine (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                    new Vector3(p.x, sol(p.x, p.y) - 0.03f, p.y),
                    0.3f + (i % 3) * 0.09f, i * 71f, null);
                nbRochers++;
            }

            return "sol continu sans îlots, aucune végétation de place " +
                   "(budget unique VegetationCadreVilleT1 + cours), " +
                   nbRochers + " rochers/pierres, " + nbClotures +
                   " segments de clôture basse (premier plan sud inclus)";
        }

        static void CheminDouble(Transform parent, string nom, Vector2 depart,
                                 Vector2 controle, Vector2 arrivee, float largeur,
                                 Material matCoeur, Material matBord,
                                 Material matFondu, Material matUsure,
                                 OutilsPoseT1.FonctionHauteur sol, float graine)
        {
            // Lot 13 : fondu bordures, bord pierre discret en
            // mélange doux, coeur terre battue douce, usure mélange
            // fondue au centre. Hors murs : terre douce seule.
            // Tuile propre à chaque rue (graine).
            float tuile = 6.2f + (graine % 3f) * 0.5f;
            bool horsMurs = nom.StartsWith("Chemin sud");
            OutilsPoseT1.Chemin(parent, nom + " (fondu bordures)",
                depart, controle, arrivee, largeur + 2.4f, matFondu,
                tuile + 1.7f, 0.021f, sol, graine, -23);
            if (!horsMurs)
                OutilsPoseT1.Chemin(parent, nom + " (bord pierre discret)",
                    depart, controle, arrivee, largeur, matBord,
                    tuile + 0.8f, 0.027f, sol, graine);
            OutilsPoseT1.Chemin(parent,
                nom + (horsMurs ? " (terre hors murs)"
                                : " (terre battue douce)"),
                depart, controle, arrivee,
                horsMurs ? largeur : largeur - 0.85f, matCoeur,
                tuile, 0.035f, sol, graine + 0.7f);
            if (!horsMurs)
                OutilsPoseT1.Chemin(parent, nom + " (usure fondu centre)",
                    depart, controle, arrivee,
                    Mathf.Max(1.6f, largeur - 2.2f), matUsure,
                    tuile - 1.1f, 0.041f, sol, graine + 1.3f, -21);
        }

        static Vector2 TrouverFontaine()
        {
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                if (go.name.StartsWith("Fontaine realiste", System.StringComparison.OrdinalIgnoreCase)
                    && go.transform.parent == null)
                    return new Vector2(go.transform.position.x, go.transform.position.z);
            }
            return new Vector2(DonneesAncragesT1.CentreFontaine.x,
                               DonneesAncragesT1.CentreFontaine.z);
        }

        static void PoserBanc(Transform parent, Vector3 solPos, float yawDeg,
                              Material matPlanches, Material matBoisSombre)
        {
            var banc = new GameObject("Banc sobre (planches chêne)");
            banc.transform.SetParent(parent, false);
            banc.transform.position = solPos;
            banc.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            Transform b = banc.transform;
            foreach (float z in new[] { -0.18f, 0f, 0.18f })
                OutilsPoseT1.Boite(b, "Lame assise",
                    solPos + b.TransformDirection(new Vector3(0f, 0.43f, z)),
                    new Vector3(1.55f, 0.07f, 0.13f), matPlanches, yawDeg);
            foreach (float y in new[] { 0.64f, 0.82f })
                OutilsPoseT1.Boite(b, "Lame dossier",
                    solPos + b.TransformDirection(new Vector3(0f, y, 0.28f)),
                    new Vector3(1.55f, 0.14f, 0.05f), matPlanches, yawDeg, -10f);
            foreach (float x in new[] { -0.66f, 0.66f })
                OutilsPoseT1.Boite(b, "Montant dossier",
                    solPos + b.TransformDirection(new Vector3(x, 0.62f, 0.26f)),
                    new Vector3(0.08f, 0.52f, 0.06f), matBoisSombre, yawDeg, -10f);
            foreach (float x in new[] { -0.64f, 0.64f })
                OutilsPoseT1.Boite(b, "Pied",
                    solPos + b.TransformDirection(new Vector3(x, 0.2f, 0f)),
                    new Vector3(0.1f, 0.4f, 0.42f), matBoisSombre, yawDeg);
        }

        static void PoserLampadaire(Transform parent, Vector3 solPos,
                                    Material matMetalNoir, Material matPierre)
        {
            var lamp = new GameObject("Lampadaire allumé (pierre + métal noir + lanterne chaude)");
            lamp.transform.SetParent(parent, false);
            lamp.transform.position = solPos;
            OutilsPoseT1.Boite(lamp.transform, "Base pierre",
                solPos + Vector3.up * 0.2f, new Vector3(0.42f, 0.4f, 0.42f),
                matPierre, 0f, 0f, false);
            OutilsPoseT1.Cylindre(lamp.transform, "Poteau métal noir",
                solPos + Vector3.up * 1.42f, 0.045f, 2.05f, matMetalNoir);
            OutilsPoseT1.Cylindre(lamp.transform, "Collerette",
                solPos + Vector3.up * 2.28f, 0.1f, 0.13f, matMetalNoir);
            var matLanterne = PaletteOliveT1.MateriauTeinte("T1_LanterneChaude",
                new Color(0.98f, 0.82f, 0.55f), 0.35f,
                new Color(1.6f, 1.05f, 0.55f)); // émission chaude, bloom contenu
            OutilsPoseT1.Boite(lamp.transform, "Lanterne",
                solPos + Vector3.up * 2.56f, new Vector3(0.27f, 0.36f, 0.27f),
                matLanterne, 0f, 0f, false);
            OutilsPoseT1.Boite(lamp.transform, "Cadre lanterne bas",
                solPos + Vector3.up * 2.36f, new Vector3(0.34f, 0.06f, 0.34f),
                matMetalNoir, 0f, 0f, false);
            OutilsPoseT1.Boite(lamp.transform, "Chapeau lanterne",
                solPos + Vector3.up * 2.8f, new Vector3(0.43f, 0.08f, 0.43f),
                matMetalNoir, 45f, 0f, false);
            var lumiereGo = new GameObject("Lumière lampadaire");
            lumiereGo.transform.SetParent(lamp.transform, false);
            lumiereGo.transform.position = solPos + Vector3.up * 2.56f;
            var lumiere = lumiereGo.AddComponent<Light>();
            lumiere.type = LightType.Point;
            lumiere.color = new Color(1f, 0.76f, 0.48f);
            lumiere.intensity = 4.5f;
            lumiere.range = 8f;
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
            // Échelle référence Dave 2026-12-15 soir : auvent 2,5 m de
            // large (avant 3,1 m), comptoir 2,3 m (avant 2,7 m), poteaux
            // ±1,05 m (avant ±1,25 m), hauteur auvent 2,12 m (avant
            // 2,28 m) — petit étal de bordure, pas un pavillon.
            foreach (var coin in new[]
                     {
                         new Vector3(-1.05f, 0f, -0.6f), new Vector3(1.05f, 0f, -0.6f),
                         new Vector3(-1.05f, 0f, 0.6f), new Vector3(1.05f, 0f, 0.6f),
                     })
                OutilsPoseT1.Cylindre(e, "Poteau étal",
                    solPos + e.TransformDirection(coin + Vector3.up * 0.975f),
                    0.05f, 1.95f, matBoisSombre);
            OutilsPoseT1.Boite(e, "Comptoir",
                solPos + e.TransformDirection(new Vector3(0f, 0.95f, -0.32f)),
                new Vector3(2.3f, 0.11f, 0.9f), matPlanches, yawDeg);
            OutilsPoseT1.Boite(e, "Caisse comptoir",
                solPos + e.TransformDirection(new Vector3(0f, 0.45f, -0.32f)),
                new Vector3(2.15f, 0.85f, 0.8f), matBoisSombre, yawDeg);
            OutilsPoseT1.Boite(e, "Auvent rayé (toile générée en image)",
                solPos + e.TransformDirection(new Vector3(0f, 2.12f, 0f)),
                new Vector3(2.5f, 0.08f, 1.7f), matTuiles, yawDeg, 14f, false);
            OutilsPoseT1.Boite(e, "Retombée auvent rayé",
                solPos + e.TransformDirection(new Vector3(0f, 1.94f, -0.84f)),
                new Vector3(2.5f, 0.32f, 0.05f), matTuiles, yawDeg, 0f, false);
            // Denrées générées en image (fruits, pains, légumes),
            // posées en plateau plein sur le comptoir, comme les
            // étals garnis de la référence.
            OutilsPoseT1.Boite(e, "Denrées marché (image générée)",
                solPos + e.TransformDirection(new Vector3(0f, 1.10f, -0.32f)),
                new Vector3(2.08f, 0.20f, 0.76f), matDenrees, yawDeg);
            foreach (var denree in new[]
                     {
                         new Vector3(-0.72f, 0.34f, 8f),
                         new Vector3(0.72f, 0.34f, 12f),
                     })
                OutilsPoseT1.ModeleExistant(parent, "Caisse denrées comptoir (PolyHaven CC0)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wooden_crate_01/wooden_crate_01_2k.fbx",
                    solPos + e.TransformDirection(new Vector3(denree.x, 1.18f, -0.32f)),
                    denree.y, yawDeg + denree.z, null);
            // Caisse et tonneau au sol, collés aux côtés de l'étal
            // (bordure, hors circulation devant le comptoir).
            OutilsPoseT1.ModeleExistant(parent, "Caisse denrées sol (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wooden_crate_01/wooden_crate_01_2k.fbx",
                solPos + e.TransformDirection(new Vector3(1.5f, 0f, -0.55f)),
                0.62f, yawDeg - 12f, null);
            OutilsPoseT1.ModeleExistant(parent, "Tonneau étal (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wine_barrel_01/wine_barrel_01_2k.fbx",
                solPos + e.TransformDirection(new Vector3(-1.5f, 0f, -0.45f)),
                0.62f, yawDeg + 20f, null);
        }

        static void PoserPanneauAffichage(Transform parent, Vector3 solPos,
                                          float yawDeg, Material matPlanches,
                                          Material matBoisSombre)
        {
            var panneau = new GameObject("Panneau d'affichage (planches)");
            panneau.transform.SetParent(parent, false);
            panneau.transform.position = solPos;
            panneau.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            Transform t = panneau.transform;
            foreach (float x in new[] { -0.85f, 0.85f })
                OutilsPoseT1.Cylindre(t, "Poteau panneau",
                    solPos + t.TransformDirection(new Vector3(x, 1.0f, 0f)),
                    0.07f, 2.0f, matBoisSombre);
            OutilsPoseT1.Boite(t, "Tableau",
                solPos + t.TransformDirection(new Vector3(0f, 1.45f, 0f)),
                new Vector3(2.0f, 1.25f, 0.09f), matPlanches, yawDeg);
            OutilsPoseT1.Boite(t, "Toit panneau",
                solPos + t.TransformDirection(new Vector3(0f, 2.18f, 0f)),
                new Vector3(2.3f, 0.09f, 0.55f), matBoisSombre, yawDeg, 12f, false);
        }

        static void PoserJardiniere(Transform parent, Vector3 solPos,
                                    float yawDeg, Material matBoisSombre,
                                    OutilsPoseT1.FonctionHauteur sol)
        {
            var jard = new GameObject("Jardinière fleurie (bois + buisson P1)");
            jard.transform.SetParent(parent, false);
            jard.transform.position = solPos;
            jard.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            OutilsPoseT1.Boite(jard.transform, "Bac jardinière",
                solPos + Vector3.up * 0.21f, new Vector3(1.3f, 0.42f, 0.52f),
                matBoisSombre, yawDeg);
            NatureVolumetriqueP1.Poser(parent, "Fleurs jardinière P1",
                new Vector3(solPos.x, sol(solPos.x, solPos.z) + 0.35f, solPos.z),
                0.42f, EspeceNatureP1.Buisson, yawDeg + 40f, 0.35f,
                Mathf.RoundToInt(yawDeg));
        }

        /// <summary>
        /// Les buissons/haies en blobs du builder nature près de la place sont
        /// désactivés et remplacés par l'image buisson_fleurs existante,
        /// recolorée olive, en quads croisés avec collider. Hors rayon, les
        /// blobs restent mais teintés olive (CorrigerTeintesFeuillageEnScene).
        /// </summary>
        static int RemplacerBuissonsBulles(Transform parent, Vector2 fontaine,
                                           float rayon, OutilsPoseT1.FonctionHauteur sol)
        {
            // ART P1 : remplacement volumétrique (anciennes scènes bulles).
            var groupe = new GameObject("Buissons volumétriques P1 (remplacent les bulles)");
            groupe.transform.SetParent(parent, false);

            int remplaces = 0;
            var candidats = new List<GameObject>();
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                if (go.name != "Buisson" && go.name != "Haie taillée") continue;
                Vector2 p = new Vector2(go.transform.position.x, go.transform.position.z);
                if (Vector2.Distance(p, fontaine) <= rayon) candidats.Add(go);
            }
            foreach (var go in candidats)
            {
                Vector3 pos = go.transform.position;
                
                go.SetActive(false);
                go.name += " (bulle lime désactivée par T1)";
                // Référence Dave : presque pas de végétation. Les anciens
                // buissons près de la place sont retirés, pas replantés.
                remplaces++;
            }
            return remplaces;
        }

        static int CorrigerTeintesFeuillageEnScene()
        {
            var teintes = new Dictionary<string, Color>
            {
                { "feuillage_feuillu", PaletteOliveT1.TeinteFeuillu },
                { "feuillage_buisson", PaletteOliveT1.TeinteBuisson },
                { "feuillage_conifere", PaletteOliveT1.TeinteConifere },
                { "feuillage_haie", PaletteOliveT1.TeinteHaie },
                { "fougere", PaletteOliveT1.TeinteFougere },
                { "herbe_volume", PaletteOliveT1.TeinteHerbeVolume },
            };
            var faits = new HashSet<Material>();
            foreach (var rendu in Object.FindObjectsByType<MeshRenderer>(
                         FindObjectsSortMode.None))
            {
                var mat = rendu.sharedMaterial;
                if (mat == null || faits.Contains(mat)) continue;
                Color teinte;
                if (!teintes.TryGetValue(mat.name, out teinte)) continue;
                mat.SetColor("_BaseColor", teinte);
                EditorUtility.SetDirty(mat);
                faits.Add(mat);
            }
            return faits.Count;
        }

        static int RebrancherCouchesHerbeTerrain(Texture2D texHerbeOlive)
        {
            var texHerbePeinteOlive = PaletteOliveT1.TextureSolReference(
                "herbe_bordure_reference");
            int couches = 0;
            foreach (var terrain in Object.FindObjectsByType<Terrain>(
                         FindObjectsSortMode.None))
            {
                if (terrain.terrainData == null) continue;
                // Ne pas toucher au terrain des Abords T1 (déjà olive).
                if (terrain.gameObject.name.Contains("Abords")) continue;
                var layers = terrain.terrainData.terrainLayers;
                foreach (var layer in layers)
                {
                    if (layer == null || layer.diffuseTexture == null) continue;
                    string nomTex = layer.diffuseTexture.name;
                    if (nomTex.Contains("sol_herbe_peinte"))
                    {
                        layer.diffuseTexture = texHerbePeinteOlive;
                        layer.diffuseRemapMax = new Vector4(0.94f, 0.98f, 0.90f, 1f);
                        EditorUtility.SetDirty(layer);
                        couches++;
                    }
                    else if (nomTex.Contains("herbe_prairie"))
                    {
                        layer.diffuseTexture = texHerbeOlive;
                        layer.diffuseRemapMax = new Vector4(0.94f, 0.98f, 0.90f, 1f);
                        EditorUtility.SetDirty(layer);
                        couches++;
                    }
                }
                terrain.terrainData.terrainLayers = layers;
            }
            return couches;
        }
    }
}
