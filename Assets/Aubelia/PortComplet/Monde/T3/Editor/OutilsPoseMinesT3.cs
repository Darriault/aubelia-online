// Aubelia Online — T3 Monde : assemblage d'un étage des Mines (2026-12-15).
//
// Réutilise les supports de pose T1/T2 sans les modifier (disques/anneaux/
// rubans au sol, boîtes/cylindres texturés, images croisées, modèles
// PolyHaven CC0, braseros T2) et pose, depuis les données DonneesMinesT3 :
// salles rondes dallées + couloirs larges ardoise/terre, murs de bordure
// mur_pierre cassés par des masses rocheuses irrégulières, piliers
// d'étaiement bois (Godot PILLAR_TILES), rails + wagonnet supports, filons
// et cristaux émissifs doux par palier, champignons image, tonneaux/caisses,
// échelles haut/bas, porte boss, leviers + rocher-gate, cage d'ascenseur,
// braseros (lumières chaudes sans ombres, budget perf), ancrages
// (PointAncrageMonde + TransitionEtageT3 sur les portails).
// Le code ne dessine rien : tout le visuel vient des textures/modèles/
// images existants. Supports Art P2 (2026-12-15) : rails/wagonnet/échelle/cage/levier/
// coffre en images du lot + modèles existants (SupportsMinesP2).
// Itération 2 sols/parois (2026-12-16, Play réel t3-nuit2) : la
// terre/roche souterraine domine chaque salle, les dalles ne sont
// plus que chemins étroits entre salles, anneau d'arène boss et zone
// réduite du palier sûr, en grandes dalles (tuile 13,5-15 m, pavé
// ~0,9 m) fondues par des plaques de terre sur leurs bords. Parois :
// registre pierre abaissé, registre roche rehaussé, contreforts
// rocheux nord/est/ouest et voûte de bordure profonde au nord,
// courte au sud (caméra) — aucun plafond plein : caméra MMORPG basse
// (pitch 29°, zoom jusqu'à 34 m), étages empilés à -14 m, centres de
// combat libres.
using System.Collections.Generic;
using UnityEngine;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.Monde.T2.Editor;
using Aubelia.PortComplet.Monde.ArtP2.Editor;

namespace Aubelia.PortComplet.Monde.T3.Editor
{
    public static class OutilsPoseMinesT3
    {
        const string RocherFbx =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx";
        const string TonneauFbx =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wine_barrel_01/wine_barrel_01_2k.fbx";
        const string CaisseFbx =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wooden_crate_01/wooden_crate_01_2k.fbx";
        // Paroi de bordure itération 2 : pierre taillée jusqu'à
        // 4,6 m, roche brute de 4,6 à 10,8 m (le registre qui se lit
        // en arrière-plan), voûte inclinée en bordure, lèvre
        // intérieure ~12,4 m au nord — sous l'étage du dessus (-14 m),
        // au-dessus de la caméra basse par défaut (~7,3 m).
        const float HauteurMurBas = 4.6f;
        const float HauteurMurHaut = 10.8f;

        static float Alea(System.Random rng, float min, float max)
        { return min + (float)rng.NextDouble() * (max - min); }

        /// <summary>Construit un étage complet sous parent (racine d'étage
        /// créée ici, décalée en y selon sa position dans la tranche).</summary>
        public static GameObject ConstruireEtage(
            Transform parent, EtageGenere e,
            PaletteMinesT3.MateriauxTranche mat,
            Dictionary<string, int> compteurs)
        {
            var racine = new GameObject(
                "Étage " + e.Etage + " — " + e.Nom + " (" + e.Identite + ")");
            racine.transform.SetParent(parent, false);
            // Racine à y=0 PENDANT la pose : les helpers OutilsPoseT1
            // posent les enfants en position monde ; décaler la
            // racine avant écrasait l'offset (10 étages superposés
            // à y=0, prouvé en scène 2026-12-16). L'offset vertical
            // s'applique après, les enfants suivent.
            racine.transform.position = Vector3.zero;
            Transform p = racine.transform;
            var rng = new System.Random(20261215 + e.Etage * 977);
            OutilsPoseT1.FonctionHauteur sol = (x, z) => 0f;

            PoserSols(p, e, mat, sol, rng, compteurs);
            PoserMursEtRochers(p, e, mat, rng, compteurs);
            PoserEtaiementEtRails(p, e, mat, compteurs);
            PoserBraseros(p, e, mat, compteurs);
            PoserPropsAncrages(p, e, mat, rng, compteurs);
            PoserAncrages(p, e, compteurs);
            racine.transform.position = new Vector3(
                0f, (e.Position - 1) * DonneesMinesT3.PasVertical, 0f);
            return racine;
        }

        static void Compter(Dictionary<string, int> compteurs, string cle, int n = 1)
        {
            int actuel;
            compteurs.TryGetValue(cle, out actuel);
            compteurs[cle] = actuel + n;
        }

        static void PoserSols(Transform p, EtageGenere e,
                              PaletteMinesT3.MateriauxTranche mat,
                              OutilsPoseT1.FonctionHauteur sol,
                              System.Random rng,
                              Dictionary<string, int> compteurs)
        {
            // Fond de terre sombre (dessus y=0) : les salles/couloirs se
            // lisent dessus, jamais un rectangle nu.
            OutilsPoseT1.Boite(p, "Sol étage " + e.Etage + " — terre de mine",
                new Vector3(0f, -0.18f, 0f),
                new Vector3(e.DemiLargeur * 2f + 8f, 0.36f,
                            e.DemiProfondeur * 2f + 8f), mat.Terre);
            // Itération 2 (Play t3-nuit2 : dalles cobble sur presque
            // tout palier/arène, terre en plaques) — inversion des
            // rôles, couches Y étagées : terre de salle dominante
            // (0,02) -> couloir terre (0,03) -> roche affleurante en
            // bordure (0,035) -> dalles réduites (0,05) -> plaques de
            // terre de fondu sur les bords de dalles (0,065). Motifs
            // grands : terre tuile 10,5 m, dalles 13,5-15 m (pavé
            // ~0,9 m), roche 9 m — la répétition ne se lit plus.
            for (int i = 0; i < e.Salles.Length; i++)
            {
                var s = e.Salles[i];
                float graine = e.Etage * 3.7f + i * 1.31f;
                // Terre battue/rocheuse sur TOUTE la salle, débordante :
                // c'est le sol de combat, centre dégagé et lisible pour
                // les télégraphes.
                OutilsPoseT1.DisqueIrregulier(p,
                    "Transition terre de salle étage " + e.Etage
                    + " n" + (i + 1) + " (terre dominante)",
                    new Vector2(s.X, s.Z), s.R * 1.18f, mat.TerreSol,
                    10.5f, 0.02f, sol, graine, 0.10f);
                // Roche affleurante plate en couronne de salle (jamais
                // au centre) : la salle se lit creusée dans la roche,
                // fondu terre -> roche -> paroi.
                for (int k = 0; k < 4; k++)
                {
                    float angle = Alea(rng, 0f, 6.28f);
                    float dist = s.R * Alea(rng, 0.66f, 0.98f);
                    OutilsPoseT1.DisqueIrregulier(p,
                        "Roche affleurante de salle étage " + e.Etage
                        + " n" + (i + 1),
                        new Vector2(s.X + Mathf.Cos(angle) * dist,
                                    s.Z + Mathf.Sin(angle) * dist),
                        s.R * Alea(rng, 0.20f, 0.32f), mat.RocheSol,
                        9f, 0.035f, sol, graine + k * 2.17f, 0.24f);
                }
            }
            // Dalles seulement où l'homme a aménagé : zone réduite du
            // palier sûr (salle centrale, ~18 % de sa surface) et
            // anneau d'arène boss (centre en terre). Partout ailleurs,
            // seuls les chemins étroits ci-dessous sont dallés.
            if (e.Position == 5)
            {
                var palier = e.Salles[1];
                float zoneR = palier.R * 0.42f;
                OutilsPoseT1.DisqueIrregulier(p,
                    "Zone dallée du palier sûr étage " + e.Etage,
                    new Vector2(palier.X, palier.Z), zoneR, mat.Dalles,
                    15f, 0.05f, sol, e.Etage * 1.13f, 0.08f);
                PlaquesFonduDalles(p, e, mat, sol, rng,
                    new Vector2(palier.X, palier.Z), zoneR, 5);
                Compter(compteurs, "zones dallées palier");
            }
            if (e.Position == 10)
            {
                var arene = e.Salles[1];
                // Centre d'arène en terre franche (télégraphes rouges
                // lisibles dessus, capture boss t3-nuit2).
                OutilsPoseT1.DisqueIrregulier(p,
                    "Centre terre d'arène boss étage " + e.Etage,
                    new Vector2(arene.X, arene.Z), arene.R * 0.70f,
                    mat.TerreSol, 11f, 0.045f, sol, e.Etage * 0.71f, 0.07f);
                OutilsPoseT1.AnneauIrregulier(p,
                    "Anneau dallé d'arène boss étage " + e.Etage,
                    new Vector2(arene.X, arene.Z), arene.R * 0.66f,
                    arene.R * 0.88f, mat.Dalles, 15f, 0.05f, sol,
                    e.Etage * 1.13f, 0.05f);
                PlaquesFonduDalles(p, e, mat, sol, rng,
                    new Vector2(arene.X, arene.Z), arene.R * 0.88f, 6);
                PlaquesFonduDalles(p, e, mat, sol, rng,
                    new Vector2(arene.X, arene.Z), arene.R * 0.66f, 4);
                Compter(compteurs, "anneaux dallés arène");
            }
            foreach (var c in e.Couloirs)
            {
                var a = e.Salles[c.A];
                var b = e.Salles[c.B];
                var depart = new Vector2(a.X, a.Z);
                var arrivee = new Vector2(b.X, b.Z);
                var controle = (depart + arrivee) * 0.5f
                    + new Vector2(-(arrivee.y - depart.y),
                                  arrivee.x - depart.x).normalized
                      * Mathf.Min(4f, Vector2.Distance(depart, arrivee) * 0.12f);
                // Couloir large en terre battue débordante, chemin
                // dallé étroit au centre (~2,4 m, grandes dalles) :
                // la direction se lit, la terre reste dominante.
                OutilsPoseT1.Chemin(p,
                    "Couloir terre étage " + e.Etage + " (" + c.Largeur + " m)",
                    depart, controle, arrivee, c.Largeur + 3.5f,
                    mat.TerreSol, 9.5f, 0.03f, sol,
                    e.Etage * 1.7f + c.A);
                float largeurDalles = Mathf.Max(2.0f, c.Largeur * 0.30f);
                OutilsPoseT1.Chemin(p,
                    "Chemin dallé de couloir étage " + e.Etage,
                    depart, controle, arrivee, largeurDalles,
                    mat.Dalles, 13.5f, 0.05f, sol,
                    e.Etage * 2.3f + c.B);
                // Plaques de terre sur les bords du chemin dallé, au
                // tiers et aux deux tiers : bord fondu, pas de ruban
                // net découpé dans la terre.
                var dir = (arrivee - depart).normalized;
                var cote = new Vector2(-dir.y, dir.x);
                foreach (float tt in new[] { 0.34f, 0.67f })
                {
                    float u = 1f - tt;
                    var point = u * u * depart + 2f * u * tt * controle
                                + tt * tt * arrivee;
                    float sens = rng.NextDouble() < 0.5 ? -1f : 1f;
                    var centrePlaque = point
                        + cote * sens * (largeurDalles * 0.5f + 0.7f);
                    OutilsPoseT1.DisqueIrregulier(p,
                        "Plaque terre de fondu chemin étage " + e.Etage,
                        centrePlaque, Alea(rng, 1.7f, 2.6f), mat.TerreSol,
                        8f, 0.065f, sol, e.Etage + tt * 7f + c.A, 0.26f);
                }
            }
            if (e.MassifCentral)
            {
                // Massif de roche au centre de l'anneau de veines : le
                // combat tourne autour, centres de salles dégagés.
                for (int i = 0; i < 5; i++)
                {
                    float angle = i * 1.256f + e.Etage;
                    OutilsPoseT1.ModeleExistant(p,
                        "Massif central de veines (rocher PolyHaven)",
                        RocherFbx,
                        new Vector3(Mathf.Cos(angle) * 5.5f, 0f,
                                    Mathf.Sin(angle) * 5.5f),
                        9f, angle * Mathf.Rad2Deg, mat.RocheMousse);
                }
                Compter(compteurs, "massifs centraux", 5);
            }
            Compter(compteurs, "salles terre dominante", e.Salles.Length);
            Compter(compteurs, "couloirs", e.Couloirs.Length);
            Compter(compteurs, "transitions terre", e.Salles.Length);
        }

        /// <summary>Plaques de terre battue posées à cheval sur le bord
        /// d'une zone/anneau dallé : le fondu dalles -> terre se fait
        /// par recouvrement organique, jamais par un bord net.</summary>
        static void PlaquesFonduDalles(Transform p, EtageGenere e,
                                       PaletteMinesT3.MateriauxTranche mat,
                                       OutilsPoseT1.FonctionHauteur sol,
                                       System.Random rng, Vector2 centre,
                                       float rayonBord, int nombre)
        {
            for (int k = 0; k < nombre; k++)
            {
                float angle = k * 6.283f / nombre + Alea(rng, -0.3f, 0.3f);
                var pos = centre + new Vector2(Mathf.Cos(angle),
                                               Mathf.Sin(angle)) * rayonBord;
                OutilsPoseT1.DisqueIrregulier(p,
                    "Plaque terre de fondu dalles étage " + e.Etage,
                    pos, Alea(rng, 1.9f, 3.0f), mat.TerreSol,
                    8f, 0.065f, sol, e.Etage * 0.37f + k * 1.93f, 0.26f);
            }
        }

        static void PoserMursEtRochers(Transform p, EtageGenere e,
                                       PaletteMinesT3.MateriauxTranche mat,
                                       System.Random rng,
                                       Dictionary<string, int> compteurs)
        {
            float l = e.DemiLargeur + 2.5f, pr = e.DemiProfondeur + 2.5f;
            // Parois de bordure hautes en deux registres (pierre
            // taillée 0-4,6 m, roche brute 4,6-10,8 m en léger
            // retrait) + voûte de bordure inclinée : l'ambiance
            // souterraine se lit en bordure/hauteur dans le cadre de
            // la caméra basse (Play t3-nuit2 : parois hors cadre),
            // centres libres, aucun plafond plein. Voûte profonde au
            // nord (arrière-plan), courte au sud (côté caméra).
            float hautBas = HauteurMurBas;
            float hautHaut = HauteurMurHaut - HauteurMurBas;
            float yBas = hautBas / 2f;
            float yHaut = HauteurMurBas + hautHaut / 2f;
            // Nord / sud (murs longs en X).
            foreach (float s in new[] { -1f, 1f })
            {
                string cote = s > 0f ? "nord" : "sud";
                OutilsPoseT2.Mur(p, "Mur " + cote + " étage " + e.Etage,
                    new Vector3(0f, yBas, s * pr),
                    new Vector3(l * 2f + 2f, hautBas, 1.6f), 0f,
                    mat.PierreMur);
                OutilsPoseT2.Mur(p,
                    "Paroi haute roche " + cote + " étage " + e.Etage,
                    new Vector3(0f, yHaut, s * (pr + 0.3f)),
                    new Vector3(l * 2f + 2f, hautHaut, 1.6f), 0f,
                    mat.ParoiRoche);
                // Voûte de bordure : dalle roche inclinée, lèvre
                // intérieure haute vers le centre (nord ~12,4 m,
                // profondeur 6 m lue en arrière-plan ; sud 3,4 m pour
                // ne pas occlure la caméra basse). Rotation posée
                // explicitement (signe miroir), collider gardé.
                float profVoute = s > 0f ? 6.0f : 3.4f;
                var voute = OutilsPoseT1.Boite(p,
                    "Voûte de bordure " + cote + " étage " + e.Etage,
                    new Vector3(0f, 11.0f, s * (pr - 1.6f)),
                    new Vector3(l * 2f + 2f, 0.5f, profVoute),
                    mat.VouteRoche);
                voute.transform.rotation =
                    Quaternion.Euler(s * 28f, 0f, 0f);
            }
            // Ouest / est (murs longs en Z).
            foreach (float s in new[] { -1f, 1f })
            {
                string cote = s > 0f ? "est" : "ouest";
                OutilsPoseT2.Mur(p, "Mur " + cote + " étage " + e.Etage,
                    new Vector3(s * l, yBas, 0f),
                    new Vector3(1.6f, hautBas, pr * 2f + 2f), 0f,
                    mat.PierreMur);
                OutilsPoseT2.Mur(p,
                    "Paroi haute roche " + cote + " étage " + e.Etage,
                    new Vector3(s * (l + 0.3f), yHaut, 0f),
                    new Vector3(1.6f, hautHaut, pr * 2f + 2f), 0f,
                    mat.ParoiRoche);
                var voute = OutilsPoseT1.Boite(p,
                    "Voûte de bordure " + cote + " étage " + e.Etage,
                    new Vector3(s * (l - 1.6f), 11.0f, 0f),
                    new Vector3(4.8f, 0.5f, pr * 2f + 2f), mat.VouteRoche);
                voute.transform.rotation =
                    Quaternion.Euler(0f, 0f, -s * 28f);
            }
            Compter(compteurs, "parois hautes roche", 4);
            Compter(compteurs, "voûtes de bordure", 4);
            // Contreforts rocheux massifs contre les parois nord/est/
            // ouest (arrière-plan de la caméra basse) : la hauteur
            // souterraine entre dans le cadre même quand la paroi de
            // bordure est à 35-50 m. Rien de haut au sud (caméra) ni
            // dans les centres de combat (bordure seulement, les
            // salles extrêmes restent à >= ~2 m du pied).
            int contreforts = 0;
            for (float x = -l + 7f; x < l - 4f; x += Alea(rng, 11f, 15f))
            {
                OutilsPoseT1.ModeleExistant(p,
                    "Contrefort rocheux nord (PolyHaven)", RocherFbx,
                    new Vector3(x + Alea(rng, -1.5f, 1.5f), 0f, pr - 1.8f),
                    Alea(rng, 7.5f, 9.5f), Alea(rng, 0f, 360f),
                    mat.RocheMousse);
                contreforts++;
            }
            foreach (float sx in new[] { -1f, 1f })
                for (float z = 2f; z < pr - 5f; z += Alea(rng, 11f, 15f))
                {
                    OutilsPoseT1.ModeleExistant(p,
                        "Contrefort rocheux " + (sx > 0f ? "est" : "ouest")
                        + " (PolyHaven)", RocherFbx,
                        new Vector3(sx * (l - 1.8f), 0f,
                                    z + Alea(rng, -1.5f, 1.5f)),
                        Alea(rng, 6.5f, 8.5f), Alea(rng, 0f, 360f),
                        mat.RocheMousse);
                    contreforts++;
                }
            Compter(compteurs, "contreforts rocheux", contreforts);
            // Masses rocheuses irrégulières contre les parois, plus
            // hautes qu'avant : le rectangle de bordure ne se lit
            // jamais comme une boîte nue, pied de paroi cassé.
            int rochers = 0;
            for (float x = -l + 4f; x < l - 2f; x += Alea(rng, 6f, 9.5f))
                foreach (float z in new[] { -pr + 1.9f, pr - 1.9f })
                {
                    OutilsPoseT1.ModeleExistant(p, "Rochers de bordure (PolyHaven)",
                        RocherFbx, new Vector3(x + Alea(rng, -1f, 1f), 0f, z),
                        z > 0f ? Alea(rng, 5f, 7.5f) : Alea(rng, 3.8f, 6f),
                        Alea(rng, 0f, 360f), mat.RocheMousse);
                    rochers++;
                }
            for (float z = -pr + 6f; z < pr - 4f; z += Alea(rng, 6f, 9.5f))
                foreach (float x in new[] { -l + 1.9f, l - 1.9f })
                {
                    OutilsPoseT1.ModeleExistant(p, "Rochers de bordure (PolyHaven)",
                        RocherFbx, new Vector3(x, 0f, z + Alea(rng, -1f, 1f)),
                        Alea(rng, 3.8f, 6.5f), Alea(rng, 0f, 360f), mat.RocheMousse);
                    rochers++;
                }
            Compter(compteurs, "rochers bordure", rochers);
        }

        static void PoserEtaiementEtRails(Transform p, EtageGenere e,
                                          PaletteMinesT3.MateriauxTranche mat,
                                          Dictionary<string, int> compteurs)
        {
            // Piliers d'étaiement bois aux entrées de couloirs (soutiennent
            // les galeries, Godot) : poteaux + linteau planches, passage
            // central toujours libre (largeur du couloir).
            int etais = 0;
            foreach (var c in e.Couloirs)
            {
                var a = e.Salles[c.A];
                var b = e.Salles[c.B];
                var milieu = new Vector2((a.X + b.X) / 2f, (a.Z + b.Z) / 2f);
                var dir = (new Vector2(b.X, b.Z) - new Vector2(a.X, a.Z)).normalized;
                var cote = new Vector2(-dir.y, dir.x);
                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                foreach (float s in new[] { -1f, 1f })
                {
                    var pos = milieu + cote * (s * (c.Largeur / 2f + 0.4f));
                    OutilsPoseT1.Boite(p, "Poteau d'étaiement (bois)",
                        new Vector3(pos.x, 2.3f, pos.y),
                        new Vector3(0.42f, 4.6f, 0.42f), mat.BoisSombre, yaw);
                }
                OutilsPoseT1.Boite(p, "Linteau d'étaiement (planches)",
                    new Vector3(milieu.x, 4.75f, milieu.y),
                    new Vector3(c.Largeur + 1.6f, 0.4f, 0.5f), mat.Bois, yaw);
                etais++;
            }
            Compter(compteurs, "étaiements", etais);

            // Voie Art P2 le long du premier couloir : ballast image,
            // rails en profil, traverses, butoir, wagonnet ouvert chargé
            // de minerai sur roues image (défaut P2 supports-mines corrigé).
            if (e.Couloirs.Length > 0 && e.Position != 5 && e.Position != 10)
            {
                var c = e.Couloirs[0];
                var a = new Vector2(e.Salles[c.A].X, e.Salles[c.A].Z);
                var b = new Vector2(e.Salles[c.B].X, e.Salles[c.B].Z);
                var dir = (b - a).normalized;
                var cote = new Vector2(-dir.y, dir.x);
                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                float longueur = Vector2.Distance(a, b) * 0.8f;
                var centre = (a + b) * 0.5f + cote * (c.Largeur * 0.28f);
                SupportsMinesP2.PoserRailsWagonnet(p, centre, dir, cote, yaw,
                    longueur, mat.BoisSombre, mat.Metal,
                    mat.Filons[e.PalierMinerai - 1]);
                Compter(compteurs, "rails+wagonnet Art P2");
            }
        }

        static void PoserBraseros(Transform p, EtageGenere e,
                                  PaletteMinesT3.MateriauxTranche mat,
                                  Dictionary<string, int> compteurs)
        {
            // Lumières chaudes budgetées : seuil d'arène boss (4), palier
            // sûr (3), sinon spawn + descente (2). Sans ombres (perf).
            var positions = new List<Vector3>();
            foreach (var a in e.Ancrages)
            {
                if (a.Nom.StartsWith("spawn_haut") || a.Nom == "spawn_etage_1"
                    || a.Nom.StartsWith("portail_bas"))
                    positions.Add(a.Position + new Vector3(2.6f, 0f, 0f));
            }
            if (e.Position == 10)
            {
                var arene = e.Salles[1];
                foreach (float s in new[] { -1f, 1f })
                    positions.Add(new Vector3(arene.X + s * arene.R * 0.7f, 0f,
                                              arene.Z - arene.R * 0.55f));
            }
            foreach (var pos in positions)
                OutilsPoseT2.Brasero(p, "Brasero de mine (lumière chaude)",
                    pos, mat.Pierre, mat.Braises, 13f);
            Compter(compteurs, "braseros (PointLights)", positions.Count);
        }

        static void PoserPropsAncrages(Transform p, EtageGenere e,
                                       PaletteMinesT3.MateriauxTranche mat,
                                       System.Random rng,
                                       Dictionary<string, int> compteurs)
        {
            var texChampignons = PaletteMinesT3.Charger(
                "Assets/Aubelia/NaturePeinte/Textures/souche_champignons.png");
            EnigmeLeviersT3 enigme = null;
            foreach (var a in e.Ancrages)
            {
                Vector3 pos = a.Position;
                if (a.Nom.StartsWith("poi_filon_"))
                {
                    OutilsPoseT1.ModeleExistant(p,
                        "Filon " + DonneesMinesT3.Minerais[e.PalierMinerai - 1]
                        + " (rocher teinté émissif doux)", RocherFbx, pos,
                        Alea(rng, 1.8f, 2.6f), Alea(rng, 0f, 360f),
                        mat.Filons[e.PalierMinerai - 1]);
                    Compter(compteurs, "filons");
                }
                else if (a.Nom.StartsWith("poi_")
                         && a.Nom.Contains(DonneesMinesT3.Cristaux[e.PalierCristal - 1]))
                {
                    OutilsPoseT1.ModeleExistant(p,
                        "Cristal " + DonneesMinesT3.Cristaux[e.PalierCristal - 1]
                        + " (rocher teinté émissif doux)", RocherFbx, pos,
                        Alea(rng, 2.2f, 3.2f), Alea(rng, 0f, 360f),
                        mat.Cristaux[e.PalierCristal - 1]);
                    Compter(compteurs, "cristaux");
                }
                else if (a.Nom.StartsWith("poi_levier_"))
                {
                    // Levier Art P2 : mécanisme image + manche réel.
                    SupportsMinesP2.PoserLevier(p, pos, mat.Pierre,
                        mat.BoisSombre, mat.Braises);
                    Compter(compteurs, "leviers Art P2");
                }
                else if (a.Nom.StartsWith("poi_tablette"))
                {
                    OutilsPoseT1.Boite(p, "Tablette de l'énigme (pierre gravée)",
                        pos + Vector3.up * 1.0f,
                        new Vector3(1.9f, 2.0f, 0.35f), mat.Ardoise, 0f, -8f);
                    Compter(compteurs, "tablettes");
                }
                else if (a.Nom.StartsWith("poi_coffre"))
                {
                    SupportsMinesP2.PoserCoffre(p, pos, Alea(rng, 0f, 360f),
                        mat.Bois, mat.BoisSombre, mat.Metal);
                    Compter(compteurs, "coffres Art P2");
                }
                else if (a.Nom.StartsWith("poi_feu"))
                {
                    OutilsPoseT2.Brasero(p, "Feu du palier sûr", pos,
                        mat.Pierre, mat.Braises, 15f);
                    OutilsPoseT1.ModeleExistant(p, "Tonneau du palier (PolyHaven)",
                        TonneauFbx, pos + new Vector3(-3.4f, 0f, -2f), 1.1f,
                        Alea(rng, 0f, 360f), null);
                    OutilsPoseT1.ModeleExistant(p, "Caisse du palier (PolyHaven)",
                        CaisseFbx, pos + new Vector3(3.4f, 0f, -2f), 1.2f,
                        Alea(rng, 0f, 360f), null);
                    Compter(compteurs, "feux de palier");
                }
                else if (a.Nom.StartsWith("portail_ascenseur"))
                {
                    PoserAscenseur(p, e, mat, pos);
                    Compter(compteurs, "ascenseurs");
                }
                else if (a.Nom.StartsWith("portail_"))
                {
                    PoserEchelleEtPorte(p, e, mat, a);
                    Compter(compteurs, "échelles/portes");
                }
            }

            // Énigme : rocher-gate sur le couloir vers la descente + logique.
            if (e.Position == 7)
            {
                var centre = e.Salles[4];
                var descente = e.Salles[5];
                var milieu = new Vector3((centre.X + descente.X) / 2f, 0f,
                                         (centre.Z + descente.Z) / 2f);
                var rocher = OutilsPoseT1.ModeleExistant(p,
                    "Rocher-gate de l'énigme (glisse à la résolution)",
                    RocherFbx, milieu, 5.5f, 40f, mat.RocheMousse);
                var go = new GameObject("Énigme des leviers étage " + e.Etage);
                go.transform.SetParent(p, false);
                enigme = go.AddComponent<EnigmeLeviersT3>();
                enigme.etage = e.Etage;
                enigme.rocherGate = rocher != null ? rocher.transform : null;
                Compter(compteurs, "énigmes leviers");
            }

            // Champignons image en bordures de salles de cristaux/galeries.
            if (e.Position >= 6)
                for (int i = 0; i < e.Salles.Length; i += 2)
                {
                    var s = e.Salles[i];
                    float angle = Alea(rng, 0f, 6.28f);
                    OutilsPoseT1.ImageCroisee(p,
                        "Champignons de galerie (image existante)",
                        new Vector3(s.X + Mathf.Cos(angle) * s.R * 0.8f, 0f,
                                    s.Z + Mathf.Sin(angle) * s.R * 0.8f),
                        Alea(rng, 0.9f, 1.5f), mat.Champignons,
                        texChampignons, Alea(rng, 0f, 180f), 0f);
                    Compter(compteurs, "champignons");
                }
        }

        static void PoserEchelleEtPorte(Transform p, EtageGenere e,
                                        PaletteMinesT3.MateriauxTranche mat,
                                        AncrageT3 a)
        {
            // Piliers pierre + linteau (langage portails T1/T2) ; échelle
            // support bois pour les descentes/remontées, porte pleine pour
            // la Crypte et la descente boss-gate.
            OutilsPoseT2.PortailPiliers(p, a.Nom, a.Position, a.YawDeg,
                mat.Pierre, mat.Bois);
            bool portePleine = a.Nom == "portail_crypte"
                               || a.Gate.StartsWith("boss:");
            var groupe = new GameObject(
                (portePleine ? "Porte de pierre " : "Échelle de mine (support) ")
                + a.Nom);
            groupe.transform.SetParent(p, false);
            groupe.transform.position = a.Position;
            groupe.transform.rotation = Quaternion.Euler(0f, a.YawDeg, 0f);
            if (portePleine)
            {
                var battant = OutilsPoseT1.Boite(groupe.transform,
                    "Battant de porte (pierre, gate " + a.Gate + ")",
                    Vector3.zero, new Vector3(5.6f, 4.4f, 0.5f), mat.Ardoise,
                    statique: false); // battant : jamais fusionne
                battant.transform.localPosition = new Vector3(0f, 2.2f, 0.4f);
            }
            else
            {
                // Échelle Art P2 : image + montants/barreaux en relief,
                // plateforme, garde-corps, poulie/corde de descente.
                SupportsMinesP2.PoserEchelle(groupe.transform, mat.Bois,
                    mat.BoisSombre, mat.Metal);
                // Trou de descente sombre doux au pied de l'échelle.
                var trou = OutilsPoseT1.Cylindre(groupe.transform,
                    "Ouverture de descente (sombre doux)", Vector3.zero,
                    1.7f, 0.08f, mat.Terre, false);
                trou.transform.localPosition = new Vector3(0f, 0.06f, -1.5f);
            }
        }

        static void PoserAscenseur(Transform p, EtageGenere e,
                                   PaletteMinesT3.MateriauxTranche mat,
                                   Vector3 pos)
        {
            // Cage Art P2 : faces image sur 4 côtés + cadre, poulie,
            // contrepoids. Hook AscenseurMinesT3 pour les destinations.
            var groupe = new GameObject("Ascenseur des Mines étage " + e.Etage
                                        + " (cage Art P2)");
            groupe.transform.SetParent(p, false);
            groupe.transform.position = pos;
            SupportsMinesP2.PoserCage(groupe.transform, mat.Bois,
                mat.BoisSombre, mat.Metal, mat.RocheMousse);
            var hook = groupe.AddComponent<AscenseurMinesT3>();
            hook.etageSource = e.Etage;
        }

        static string MessageRefus(AncrageT3 a)
        {
            if (a.Gate.StartsWith("boss:"))
            {
                var tranche = DonneesMinesT3.Tranches[
                    DonneesMinesT3.TrancheIndexPourEtage(a.Etage)];
                return tranche.Boss + " garde la descente. La tranche "
                       + (tranche.Debut + 10) + "-" + (tranche.Fin + 10)
                       + " reste verrouillée tant qu'il vit.";
            }
            if (a.Gate.StartsWith("enigme:"))
                return "Un rocher bloque le passage. La tablette dit : " +
                       "Pioche, Cristal, Flamme.";
            if (a.Gate == "palier:mines")
                return "L'ascenseur ne dessert que la surface et les " +
                       "paliers sûrs déjà atteints.";
            return "";
        }

        static void PoserAncrages(Transform p, EtageGenere e,
                                  Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Ancrages étage " + e.Etage);
            groupe.transform.SetParent(p, false);
            foreach (var a in e.Ancrages)
            {
                var go = new GameObject(a.Nom);
                go.transform.SetParent(groupe.transform, false);
                go.transform.position = a.Position;
                go.transform.rotation = Quaternion.Euler(0f, a.YawDeg, 0f);
                var marqueur = go.AddComponent<PointAncrageMonde>();
                marqueur.ZoneId = "mines";
                marqueur.Nom = a.Nom;
                marqueur.Type = a.Type;
                marqueur.Note = a.Note;
                if (a.Type == TypeAncrage.Portail)
                {
                    var col = go.AddComponent<BoxCollider>();
                    col.isTrigger = true;
                    col.size = new Vector3(6f, 3.5f, 2.5f);
                    col.center = Vector3.up * 1.75f;
                    marqueur.ZoneCible = a.ZoneCible;
                    marqueur.SpawnCible = a.SpawnCible;
                    marqueur.Gate = a.Gate;
                    var transition = go.AddComponent<TransitionEtageT3>();
                    transition.etageSource = a.Etage;
                    transition.etageCible = a.EtageCible;
                    transition.zoneCible = a.ZoneCible;
                    transition.spawnCible = a.SpawnCible;
                    transition.gate = a.Gate;
                    transition.messageRefus = MessageRefus(a);
                    // chargerSceneAutomatiquement reste faux (intégration T3).
                }
                Compter(compteurs, "ancrages");
            }
        }

        /// <summary>Lumière douce de scène + ambiance souterraine de tranche
        /// + caméra de validation basse (pas le rig officiel).</summary>
        public static void LumiereEtCamera(Transform parent, int trancheIndex)
        {
            var go = new GameObject("Lumière douce des Mines (souterrain lisible)");
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(52f, -30f, 0f);
            var lumiere = go.AddComponent<Light>();
            lumiere.type = LightType.Directional;
            // Contenue et chaude : sous terre, la lumière principale
            // vient des braseros, pas d'un ciel ouvert (2026-12-16).
            lumiere.intensity = 0.26f;
            lumiere.color = new Color(0.98f, 0.85f, 0.68f);
            lumiere.shadows = LightShadows.None;

            var ambianceGo = new GameObject("Ambiance Mines T3 (identité par étage)");
            ambianceGo.transform.SetParent(parent, false);
            var ambiance = ambianceGo.AddComponent<AmbianceMinesT3>();
            ambiance.trancheIndex = trancheIndex;
            ambiance.etageCourant = DonneesMinesT3.Tranches[trancheIndex].Debut;
            ambiance.lumiereDouce = lumiere;
            ambiance.AppliquerEtage(ambiance.etageCourant);

            // Caméra basse sur le premier étage de la tranche, face au spawn.
            var premier = DonneesMinesT3.GenererEtage(
                DonneesMinesT3.Tranches[trancheIndex].Debut);
            var salle = premier.Salles[0];
            OutilsPoseT2.CameraValidation(parent,
                new Vector3(salle.X, 10f, salle.Z - salle.R - 14f), 0f);
        }
    }
}
