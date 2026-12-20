// Aubelia Online — entrée de ville continue (Dave, 2026-12-17).
//
// Ville et Abords sont contigus dans T1VilleAbords : l'entrée ne
// doit plus se lire comme deux endroits coupés par un rond au sol
// et un téléporteur. Cette couche additive idempotente pose :
// - un seul ruban de chemin en image existante, de l'intérieur de
//   la porte sud (z=-33) jusqu'aux Abords (z=-80), suivant l'axe
//   réel du chemin des Abords après la couture de terrains z=-60 ;
// - un seuil pavé doux sous la porte qui s'éteint dans la terre
//   des deux côtés, et des fondus latéraux terre/herbe à la
//   couture, sans plaque ni bord net ;
// - le deuxième portail nord des Abords désactivé (réversible) :
//   la porte de forteresse est la seule vraie porte ;
// - accueil vivant en bordures seulement : bannières, charrette,
//   tonneaux/caisses, pile de bois, clôtures basses discontinues,
//   haies/buissons/fougères/arbres/rochers existants, pollen.
//   Axe de marche toujours libre, garde replacé dans l'ouverture.
// Aucun design par code : textures et modèles existants seulement,
// le code pose/aligne/ancre. Placements Dave* préservés par
// RacineFraiche ; aucun objet Dave* n'est désactivé ni déplacé.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Aubelia.EnvironnementVivant.Editor;
using Aubelia.PortComplet.IntegrationT1.Editor;
using Aubelia.PortComplet.Monde.NatureP1.Editor;

namespace Aubelia.PortComplet.Monde.T1.Editor
{
    public static class ConstruireEntreeVilleContinueT1
    {
        public const string NomRacine =
            "T1 — Entrée ville continue (porte sud -> Abords)";
        const string CheminScene =
            "Assets/Scenes/PortComplet/T1VilleAbords.unity";

        [MenuItem("Aubelia/T1/Entrée ville continue (porte sud, sans rond)")]
        public static void MenuConstruire()
        {
            Debug.Log("[Entrée ville] " + Construire());
            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
        }

        /// <summary>Batch sans dialogue : ouvre T1VilleAbords,
        /// pose la couche, sauvegarde scène + assets, rapport texte
        /// dans Captures/entree-ville-continue-rapport.txt.</summary>
        public static void ExecuterBatch()
        {
            EditorSceneManager.OpenScene(CheminScene,
                OpenSceneMode.Single);
            string bilan = Construire();
            EditorSceneManager.SaveScene(
                EditorSceneManager.GetActiveScene(), CheminScene);
            AssetDatabase.SaveAssets();
            string dossier = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "Captures"));
            Directory.CreateDirectory(dossier);
            File.WriteAllText(Path.Combine(dossier,
                "entree-ville-continue-rapport.txt"),
                "Entrée ville continue " +
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") +
                "\n" + bilan + "\n");
            Debug.Log("[Entrée ville] " + bilan);
        }

        /// <summary>Build puis QA marche reelle dans la meme
        /// ouverture Unity (flag executeur, Dave 2026-12-17).</summary>
        public static void ExecuterBatchAvecQa()
        {
            ExecuterBatch();
            QaEntreeVilleContinue.DemarrerBatch();
        }

        public static string Construire()
        {
            Physics.SyncTransforms();
            // Audit 2026-12-17 : le teleporter masquait une butte
            // reelle hors murs (sol jusqu'a y~5,3 entre porte et
            // couture z=-60). On aplatit le couloir dans les
            // TerrainData, fondu lateral, collines gardees.
            int terrainsAplanis = AplatirCouloirEntree();
            int anciensChemins = DesactiverAncienCheminButte();
            Physics.SyncTransforms();
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacine);
            Transform parent = racine.transform;
            float repli = OutilsPoseT1.HauteurSol(0f, -45f, 1f);
            OutilsPoseT1.FonctionHauteur sol =
                (x, z) => OutilsPoseT1.HauteurSol(x, z, repli);
            var comptes = new Dictionary<string, int>();
            var manquants = new List<string>();
            Compter(comptes, "terrains couloir aplanis",
                terrainsAplanis);
            Compter(comptes, "ancien chemin butte desactive",
                anciensChemins);
            Compter(comptes, "feuillu axe deplace",
                DegagerFeuilluAxe(sol));
            Compter(comptes, "bordures reancrees apres aplanissement",
                ReancrerBorduresCouloir(sol));

            // --- Sols : un chemin, un seuil, des fondus latéraux ---
            var matChemin = MateriauCheminContinu(0.84f);
            var matCheminFondu62 = MateriauCheminContinu(0.62f);
            var matCheminFondu30 = MateriauCheminContinu(0.30f);
            var matSeuil = PaletteOliveT1.MateriauFonduSol(
                "T1_EntreeSeuilPaves", "paves_place_doux_20261216",
                PaletteOliveT1.TeintePavesDouxSeuil, 0.16f,
                0.35f, 0.3f);
            var matMelange = PaletteOliveT1.MateriauFonduSol(
                "T1_EntreeMelangeTerreHerbe",
                "melange_terre_herbe_reference",
                new Color(0.94f, 0.95f, 0.90f), 0.30f,
                0.25f, 0.25f);
            var matHerbe = PaletteOliveT1.MateriauFonduSol(
                "T1_EntreeHerbeBordure", "herbe_bordure_reference",
                PaletteOliveT1.TeinteHerbe, 0.24f, 0.25f, 0.25f);

            // Sous-couche large terre/herbe : elle traverse la
            // couture ville/Abords (z=-60) et éteint la différence
            // de terrain sous le chemin et ses bordures.
            Ruban(parent, "Transition sol entrée ville-Abords (fondu)",
                -35f, -79f, 5.5f, matMelange, 0.050f, -22, sol);
            // Chemin principal unique, même image fondue que les
            // Abords : continuité visuelle de la rue au champ.
            // Extrémités en alpha décroissant : aucun bord droit
            // nouveau dans la rue ni dans le chemin des Abords.
            Ruban(parent, "Chemin continu fondu départ ville",
                -31.5f, -34.7f, 0f, matCheminFondu30,
                0.073f, -18, sol);
            Ruban(parent, "Chemin continu fondu rue sud",
                -34.5f, -37.2f, 0f, matCheminFondu62,
                0.074f, -18, sol);
            Ruban(parent, "Chemin continu porte sud vers Abords",
                -37f, -76.2f, 0f, matChemin, 0.075f, -18, sol);
            Ruban(parent, "Chemin continu fondu arrivée Abords",
                -76f, -78.7f, 0f, matCheminFondu62,
                0.074f, -18, sol);
            Ruban(parent, "Chemin continu fondu fin Abords",
                -78.5f, -81f, 0f, matCheminFondu30,
                0.073f, -18, sol);
            // Seuil pavé doux sous la porte seulement, fondu alpha :
            // la pierre de la forteresse se prolonge puis disparaît
            // dans la terre, sans rond ni plaque.
            Ruban(parent, "Seuil pavé doux porte sud (fondu)",
                -38.5f, -52f, 0.55f, matSeuil, 0.088f, -17, sol);
            // Fondus latéraux à la couture des terrains : herbe
            // olive qui revient progressivement hors chemin.
            foreach (float cote in new[] { -1f, 1f })
                RubanDecale(parent,
                    "Fondu herbe couture ville-Abords " +
                    (cote < 0f ? "ouest" : "est"),
                    -50f, -72f, cote * 8.5f, 4.5f, matHerbe,
                    0.058f, -20, sol);
            Compter(comptes, "rubans sol continu", 9);

            // --- Une seule vraie porte ---
            int portailsRetires = DesactiverDeuxiemePortail();
            Compter(comptes, "deuxieme portail desactive",
                portailsRetires);
            bool gardeReplace = ReplacerGarde(sol);
            Compter(comptes, "garde replace visible",
                gardeReplace ? 1 : 0);

            // --- Accueil vivant, bordures seulement ---
            // Bannieres retirees apres relecture Play :
            // modele lu comme rectangle plat sur les tours.
            // Vie de porte : charrette de passage à l'est, réserve
            // à l'ouest, bois et sacs plus loin sur les bordures.
            PoserModele(parent, "charrette", 8.6f, -55.5f, -24f,
                sol, comptes, manquants);
            PoserModele(parent, "tonneau_bois", -7.3f, -50.2f, 20f,
                sol, comptes, manquants);
            PoserModele(parent, "caisse_bois", -8.2f, -51.1f, -14f,
                sol, comptes, manquants);
            PoserModele(parent, "caisse_pommes", -7.0f, -51.6f, 32f,
                sol, comptes, manquants);
            PoserModele(parent, "pile_bois", 8.6f, -58.5f, 12f,
                sol, comptes, manquants);
            PoserModele(parent, "sac", -7.6f, -61.5f, -20f,
                sol, comptes, manquants);
            PoserModele(parent, "tonneau_pommes", 7.4f, -65.5f, 26f,
                sol, comptes, manquants);

            // Clotures posees retirees apres relecture Play :
            // segments lus couches/casses; les clotures
            // existantes des Abords guident deja le chemin.

            // Nature de bordure : haies basses dedans, buissons et
            // fougères dehors, arbres repères loin de l'axe.
            NatureVolumetriqueP1.Poser(parent,
                "Haie basse entrée ville ouest",
                AuSol(-9.2f, -41.5f, sol), 0.85f,
                EspeceNatureP1.Haie, 90f, 0f, 1701);
            NatureVolumetriqueP1.Poser(parent,
                "Haie basse entrée ville est",
                AuSol(9.2f, -41.5f, sol), 0.85f,
                EspeceNatureP1.Haie, 90f, 0f, 1702);
            foreach (var pose in new[]
                     {
                         new Vector3(-6.3f, -48.8f, 1.05f),
                         new Vector3(6.5f, -56.8f, 1.15f),
                         new Vector3(-7.0f, -64.8f, 1.0f),
                         new Vector3(5.9f, -71.5f, 1.1f),
                     })
                NatureVolumetriqueP1.Poser(parent,
                    "Buisson olive bordure entrée",
                    AuSol(pose.x, pose.y, sol, 0.04f), pose.z,
                    EspeceNatureP1.Buisson, pose.x * 17f, 0f,
                    1710 + Mathf.RoundToInt(-pose.y));
            foreach (var pose in new[]
                     {
                         new Vector2(5.7f, -50.8f),
                         new Vector2(-5.9f, -55.8f),
                         new Vector2(6.1f, -61.8f),
                         new Vector2(-7.4f, -71.8f),
                     })
                NatureVolumetriqueP1.PoserFougereCC0(parent,
                    "Fougère bordure entrée",
                    AuSol(pose.x, pose.y, sol), 0.9f, pose.x * 23f);
            NatureVolumetriqueP1.Poser(parent,
                "Chêne repère entrée ouest",
                AuSol(-12.5f, -56f, sol, 0.12f), 8.5f,
                EspeceNatureP1.Chene, 35f, 0.5f, 1721);
            NatureVolumetriqueP1.Poser(parent,
                "Peuplier repère entrée est",
                AuSol(13.5f, -66f, sol, 0.12f), 9f,
                EspeceNatureP1.Peuplier, -25f, 0.5f, 1722);
            Compter(comptes, "nature bordure entree", 10);

            PoserModele(parent, "rocher_moyen", -5.8f, -46.8f, 24f,
                sol, comptes, manquants);
            PoserModele(parent, "galet", 5.6f, -59.8f, -18f,
                sol, comptes, manquants);
            PoserModele(parent, "rocher_moyen", 6.8f, -69.8f, 41f,
                sol, comptes, manquants);
            PoserModele(parent, "pollen", 0f, -56f, 0f,
                sol, comptes, manquants, 1.25f);

            AssetDatabase.SaveAssets();
            var bilan = new List<string>();
            foreach (var kv in comptes)
                bilan.Add(kv.Key + " x" + kv.Value);
            if (manquants.Count > 0)
                bilan.Add("modeles absents sautes: " +
                          string.Join(", ", manquants.ToArray()));
            return "chemin continu z=-31.5..-81, aucun rond ville-Abords, " +
                   string.Join(" | ", bilan.ToArray()) + ".";
        }

        // Axe réel : rue sud x=0 dans la ville, puis axe en S des
        // Abords (ConstruireAbordsT1.AxeChemin, centre z=-105).
        static float AxeX(float z)
        {
            return z >= -60f ? 0f
                : 5f * Mathf.Sin((z + 60f) * 0.04f);
        }

        static float DemiLargeur(float z)
        {
            if (z >= -45f)
                return Mathf.Lerp(1.9f, 2.3f,
                    Mathf.InverseLerp(-33f, -45f, z));
            if (z >= -60f)
                return Mathf.Lerp(2.3f, 3.0f,
                    Mathf.InverseLerp(-45f, -60f, z));
            return Mathf.Lerp(3.0f, 3.2f,
                Mathf.InverseLerp(-60f, -80f, z));
        }

        static void Ruban(Transform parent, string nom,
            float zDepart, float zArrivee, float demiSupplementaire,
            Material materiau, float decalageY, int tri,
            OutilsPoseT1.FonctionHauteur sol)
        {
            RubanDecale(parent, nom, zDepart, zArrivee, 0f,
                -1f, materiau, decalageY, tri, sol,
                demiSupplementaire);
        }

        static void RubanDecale(Transform parent, string nom,
            float zDepart, float zArrivee, float decalageX,
            float demiFixe, Material materiau, float decalageY,
            int tri, OutilsPoseT1.FonctionHauteur sol,
            float demiSupplementaire = 0f)
        {
            var centres = new List<Vector3>();
            var demis = new List<float>();
            int pas = Mathf.Max(8,
                Mathf.RoundToInt(Mathf.Abs(zArrivee - zDepart) / 1.4f));
            for (int i = 0; i <= pas; i++)
            {
                float z = Mathf.Lerp(zDepart, zArrivee,
                    i / (float)pas);
                centres.Add(new Vector3(AxeX(z) + decalageX, 0f, z));
                demis.Add(demiFixe > 0f ? demiFixe
                    : DemiLargeur(z) + demiSupplementaire);
            }
            OutilsPoseT1.RubanContinu(parent, nom, centres, demis,
                materiau, 7.8f, decalageY, sol, false, tri);
        }

        static Material MateriauCheminContinu(float alpha)
        {
            var texture = PaletteOliveT1.Charger(
                PaletteOliveT1.DossierT1 +
                "/TexturesOlive/chemin_abords_beige_fondu_20261216.png");
            var mat = PaletteOliveT1.MateriauImage(
                "T1_EntreeVilleCheminContinu" +
                Mathf.RoundToInt(alpha * 100f), texture,
                new Color(0.78f, 0.73f, 0.67f, alpha), false);
            mat.SetFloat("_Smoothness", 0.05f);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend",
                (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend",
                (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent - 2;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static float AxeChemin(float z)
        {
            return z >= -60f ? 0f
                : 5f * Mathf.Sin((z + 60f) * 0.04f);
        }

        // Aplanissement cible du couloir porte sud -> Abords :
        // plateau ville y=1,15 vers Abords y=1,05, pleine
        // largeur pres du chemin, fondu lateral jusqu'a 10 m
        // pour garder les collines de bordure. Edition locale
        // des TerrainData seulement, aucun rebuild nature.
        static float Lisse(float bord0, float bord1, float x)
        {
            float t = Mathf.Clamp01((x - bord0) /
                                    (bord1 - bord0));
            return t * t * (3f - 2f * t);
        }

        static int AplatirCouloirEntree()
        {
            int terrains = 0;
            foreach (var terrain in UnityEngine.Object
                         .FindObjectsByType<Terrain>(
                             FindObjectsSortMode.None))
            {
                var data = terrain.terrainData;
                if (data == null) continue;
                Vector3 pos = terrain.transform.position;
                Vector3 taille = data.size;
                if (pos.x > 12f || pos.x + taille.x < -12f ||
                    pos.z > -40f || pos.z + taille.z < -66f)
                    continue;
                int res = data.heightmapResolution;
                int x0 = Mathf.Clamp(Mathf.FloorToInt(
                    (-12f - pos.x) / taille.x * (res - 1)),
                    0, res - 1);
                int x1 = Mathf.Clamp(Mathf.CeilToInt(
                    (12f - pos.x) / taille.x * (res - 1)),
                    0, res - 1);
                int y0 = Mathf.Clamp(Mathf.FloorToInt(
                    (-66f - pos.z) / taille.z * (res - 1)),
                    0, res - 1);
                int y1 = Mathf.Clamp(Mathf.CeilToInt(
                    (-40f - pos.z) / taille.z * (res - 1)),
                    0, res - 1);
                int w = x1 - x0 + 1, h = y1 - y0 + 1;
                if (w <= 0 || h <= 0) continue;
                float[,] hauteurs = data.GetHeights(x0, y0, w, h);
                bool modifie = false;
                for (int iy = 0; iy < h; iy++)
                for (int ix = 0; ix < w; ix++)
                {
                    float x = pos.x + (x0 + ix) /
                              (float)(res - 1) * taille.x;
                    float z = pos.z + (y0 + iy) /
                              (float)(res - 1) * taille.z;
                    float lateral = 1f - Lisse(
                        4.5f, 16f, Mathf.Abs(x - AxeChemin(z)));
                    float longitudinal;
                    if (z > -43f) longitudinal = 0f;
                    else if (z > -47f)
                        longitudinal = Lisse(
                            -43f, -47f, z);
                    else if (z >= -60f) longitudinal = 1f;
                    else if (z > -65f)
                        longitudinal = 1f - Lisse(
                            -60f, -65f, z);
                    else longitudinal = 0f;
                    float poids = lateral * longitudinal;
                    if (poids <= 0.001f) continue;
                    float cible = z >= -45f ? 1.15f
                        : z <= -62f ? 1.05f
                        : Mathf.Lerp(1.15f, 1.05f,
                            (-45f - z) / 17f);
                    float actuel = pos.y +
                        hauteurs[iy, ix] * taille.y;
                    float nouveau = Mathf.Lerp(actuel, cible,
                        poids);
                    hauteurs[iy, ix] =
                        (nouveau - pos.y) / taille.y;
                    modifie = true;
                }
                if (!modifie) continue;
                data.SetHeights(x0, y0, hauteurs);
                terrain.Flush();
                var colTerrain =
                    terrain.GetComponent<TerrainCollider>();
                if (colTerrain != null)
                {
                    colTerrain.terrainData = null;
                    colTerrain.terrainData = data;
                }
                EditorUtility.SetDirty(data);
                Debug.Log("[Entree ville] terrain " +
                    terrain.name + " pos=" + pos +
                    " taille=" + taille + " res=" + res +
                    " hauteur axe z=-50 apres=" +
                    (pos.y + data.GetHeight(
                        Mathf.Clamp(Mathf.RoundToInt(
                            (0f - pos.x) / taille.x *
                            (res - 1)), 0, res - 1),
                        Mathf.Clamp(Mathf.RoundToInt(
                            (-50f - pos.z) / taille.z *
                            (res - 1)), 0, res - 1)))
                        .ToString("0.00"));
                terrains++;
            }
            return terrains;
        }

        // L'ancien ruban suivait la butte (y jusqu'a 5,3) :
        // apres aplanissement il flotterait. Desactivation
        // reversible, le nouveau chemin continu le remplace.
        static int DesactiverAncienCheminButte()
        {
            int n = 0;
            foreach (var t in UnityEngine.Object
                         .FindObjectsByType<Transform>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
            {
                if (t == null || !t.gameObject.activeSelf)
                    continue;
                if (!t.name.StartsWith(
                        "Chemin sud hors murs",
                        StringComparison.OrdinalIgnoreCase))
                    continue;
                if (SousDave(t)) continue;
                t.gameObject.SetActive(false);
                EditorUtility.SetDirty(t.gameObject);
                n++;
            }
            return n;
        }

        // Feuillu volumetrique dans l'axe juste hors porte
        // (2,48 ; -48,85, audit 2026-12-17) : deplace en
        // bordure ouest, pied reancre au sol aplanis.
        static int DegagerFeuilluAxe(
            OutilsPoseT1.FonctionHauteur sol)
        {
            int n = 0;
            foreach (var t in UnityEngine.Object
                         .FindObjectsByType<Transform>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
            {
                if (t == null)
                    continue;
                Vector3 p = t.position;
                Vector3 pl = t.localPosition;
                bool dansAxe = (p.x >= -1f && p.x <= 6f &&
                                p.z >= -52f && p.z <= -46f) ||
                               (pl.x >= -1f && pl.x <= 6f &&
                                pl.z >= -52f && pl.z <= -46f);
                if (!dansAxe) continue;
                string nom = t.name.ToLowerInvariant();
                if (!nom.Contains("feuillu") &&
                    !nom.Contains("arbre") &&
                    !nom.Contains("commontree") &&
                    !nom.Contains("twistedtree") &&
                    !nom.Contains("birch") &&
                    !nom.Contains("pine"))
                    continue;
                if (SousDave(t)) continue;
                float zCible = p.z >= -52f && p.z <= -46f
                    ? p.z : pl.z;
                t.position = new Vector3(-9.5f,
                    sol(-9.5f, zCible), zCible);
                EditorUtility.SetDirty(t.gameObject);
                n++;
            }
            return n;
        }

        // Rochers/feuillus de bordure poses sur la butte :
        // pied repose sur le sol aplanis, positions gardees.
        static int ReancrerBorduresCouloir(
            OutilsPoseT1.FonctionHauteur sol)
        {
            int n = 0;
            foreach (var t in UnityEngine.Object
                         .FindObjectsByType<Transform>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
            {
                if (t == null || !t.gameObject.activeInHierarchy)
                    continue;
                Vector3 p = t.position;
                float ax = Mathf.Abs(p.x);
                if (ax < 6f || ax > 16f ||
                    p.z < -64f || p.z > -46f)
                    continue;
                string nom = t.name.ToLowerInvariant();
                if (!nom.Contains("feuillu") &&
                    !nom.Contains("rocher") &&
                    !nom.Contains("arbre"))
                    continue;
                if (SousDave(t)) continue;
                float y = sol(p.x, p.z);
                if (Mathf.Abs(y - p.y) < 0.2f) continue;
                t.position = new Vector3(p.x, y, p.z);
                EditorUtility.SetDirty(t.gameObject);
                n++;
            }
            return n;
        }

        static int DesactiverDeuxiemePortail()
        {
            int compte = 0;
            foreach (var t in UnityEngine.Object
                         .FindObjectsByType<Transform>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
            {
                if (t == null || !t.gameObject.activeSelf) continue;
                if (!t.name.StartsWith("Portail retour ville",
                        StringComparison.OrdinalIgnoreCase))
                    continue;
                if (SousDave(t)) continue;
                t.gameObject.SetActive(false);
                compte++;
            }
            return compte;
        }

        static bool ReplacerGarde(
            OutilsPoseT1.FonctionHauteur sol)
        {
            foreach (var ancrage in UnityEngine.Object
                         .FindObjectsByType<PointAncrageMonde>(
                             FindObjectsSortMode.None))
            {
                if (ancrage.Nom != "pnj_garde_porte_sud") continue;
                if (SousDave(ancrage.transform)) return false;
                Vector2 p = PlanVilleVasteT1.PnjGardePorteSud;
                ancrage.transform.position =
                    new Vector3(p.x, sol(p.x, p.y), p.y);
                ancrage.transform.rotation =
                    Quaternion.Euler(0f, 180f, 0f);
                return true;
            }
            return false;
        }

        static bool SousDave(Transform t)
        {
            for (var a = t; a != null; a = a.parent)
                if (a.name.StartsWith("Dave",
                        StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        static Vector3 AuSol(float x, float z,
            OutilsPoseT1.FonctionHauteur sol, float enfoncement = 0f)
        {
            return new Vector3(x, sol(x, z) - enfoncement, z);
        }

        // Pose d'un modèle réel du catalogue environnement vivant,
        // échelle normalisée hauteur/emprise, pied au sol. Même
        // logique prouvée que ConstruireEnvironnementVivant.Poser.
        static void PoserModele(Transform parent, string id,
            float x, float z, float yawDeg,
            OutilsPoseT1.FonctionHauteur sol,
            Dictionary<string, int> comptes,
            List<string> manquants, float hauteurPose = 0f)
        {
            var modele = DonneesEnvironnementVivant.ParId(id);
            if (modele == null)
            {
                if (!manquants.Contains(id)) manquants.Add(id);
                return;
            }
            string chemin = null;
            foreach (string candidat in modele.Chemins)
                if (AssetDatabase.LoadAssetAtPath<GameObject>(
                        candidat) != null)
                { chemin = candidat; break; }
            if (chemin == null)
            {
                if (!manquants.Contains(id)) manquants.Add(id);
                return;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                chemin);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(
                prefab);
            go.name = "Entrée ville " + id;
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            float solY = sol(x, z);
            if (modele.Categorie == CategorieVie.Particules)
            {
                go.transform.position =
                    new Vector3(x, solY + hauteurPose, z);
                Nettoyer(modele, go);
                Compter(comptes, id, 1);
                return;
            }
            Bounds bornes;
            if (!MesurerBornes(go, out bornes))
            {
                UnityEngine.Object.DestroyImmediate(go);
                if (!manquants.Contains(id)) manquants.Add(id);
                return;
            }
            float emprise = Mathf.Max(bornes.size.x, bornes.size.z);
            float echelleHauteur = modele.HauteurCible /
                Mathf.Max(bornes.size.y, 0.01f);
            float echelleEmprise = modele.TailleMax /
                Mathf.Max(emprise, 0.01f);
            float echelle = modele.Categorie == CategorieVie.Nature
                || modele.Categorie == CategorieVie.Rocher
                ? Mathf.Min(echelleEmprise, echelleHauteur * 1.5f)
                : Mathf.Min(echelleHauteur, echelleEmprise * 1.4f);
            echelle = Mathf.Clamp(echelle, 0.0005f, 200f);
            go.transform.localScale = Vector3.one * echelle;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 decalage = Quaternion.Euler(0f, yawDeg, 0f) *
                new Vector3(bornes.center.x, 0f, bornes.center.z);
            go.transform.position = new Vector3(
                x - decalage.x * echelle,
                solY + hauteurPose - bornes.min.y * echelle
                    - modele.Enfoncement,
                z - decalage.z * echelle);
            Nettoyer(modele, go);
            if (modele.Collider)
            {
                var col = go.AddComponent<BoxCollider>();
                col.center = bornes.center;
                col.size = bornes.size;
            }
            Compter(comptes, id, 1);
        }

        static void Nettoyer(ModeleVie modele, GameObject go)
        {
            foreach (var col in go.GetComponentsInChildren<Collider>(
                         true))
                UnityEngine.Object.DestroyImmediate(col);
            foreach (var lum in go.GetComponentsInChildren<Light>(
                         true))
                UnityEngine.Object.DestroyImmediate(lum);
            foreach (var r in go.GetComponentsInChildren<Renderer>(
                         true))
            {
                r.shadowCastingMode = modele.OmbrePortee
                    ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = true;
                var flags = GameObjectUtility.GetStaticEditorFlags(
                    r.gameObject);
                GameObjectUtility.SetStaticEditorFlags(r.gameObject,
                    flags | StaticEditorFlags.BatchingStatic);
            }
        }

        static bool MesurerBornes(GameObject go, out Bounds bornes)
        {
            bornes = new Bounds(Vector3.zero, Vector3.zero);
            bool premier = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>(
                         true))
            {
                if (r is ParticleSystemRenderer) continue;
                var b = r.bounds;
                if (b.size.sqrMagnitude < 0.000001f) continue;
                if (premier) { bornes = b; premier = false; }
                else bornes.Encapsulate(b);
            }
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(
                         true))
            {
                if (mf.sharedMesh == null) continue;
                var b = mf.sharedMesh.bounds;
                var m = mf.transform.localToWorldMatrix;
                for (int i = 0; i < 8; i++)
                {
                    var coin = new Vector3(
                        (i & 1) == 0 ? b.min.x : b.max.x,
                        (i & 2) == 0 ? b.min.y : b.max.y,
                        (i & 4) == 0 ? b.min.z : b.max.z);
                    Vector3 monde = m.MultiplyPoint3x4(coin);
                    if (premier)
                    {
                        bornes = new Bounds(monde, Vector3.zero);
                        premier = false;
                    }
                    else bornes.Encapsulate(monde);
                }
            }
            return !premier;
        }

        static void Compter(Dictionary<string, int> comptes,
            string cle, int n)
        {
            if (n <= 0) return;
            int actuel;
            comptes.TryGetValue(cle, out actuel);
            comptes[cle] = actuel + n;
        }
    }
}
