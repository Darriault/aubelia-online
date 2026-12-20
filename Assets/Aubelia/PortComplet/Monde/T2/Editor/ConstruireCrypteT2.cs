// Aubelia Online — T2 Monde, Crypte de brume (2026-12-15, local seulement).
//
// Scène séparée Assets/Scenes/PortComplet/T2Crypte.unity, intérieur donjon
// lisible caméra basse (Godot zone_histoire.gd, niveaux 16-20) : entrée sud
// depuis la grotte de la forêt (clé de brume), vestibule, deux ailes
// latérales, couloir central large, salle du cœur au nord — arène r=13 m
// vide de tout autre pack, Veilleur de brume au fond, anneau de brume au
// sol, piliers brisés en couverture, braseros de seuil, alcôves nord-ouest/
// nord-est (slimes de cristal), sarcophages et champignons/cristaux contre
// les murs pour casser le rectangle (composition Godot vague 5), porte
// scellée des Mines au nord-est (T3). Passages larges (7-9 m), jamais
// coincé. Pas de plafond (caméra basse) : murs 5 m, ambiance sombre douce
// fixe, contraste doux jamais noir dur.
// Visuel : textures EXISTANTES seulement (mur_pierre, paves_place,
// ardoise_bleue, planches_chene teintées froides douces ; rochers PolyHaven
// teintés cristal ; souches champignons image). Sarcophage/cristal sculptés
// = art à produire (défaut nommé en doc), supports texturés en attendant.
// Unity absent de la VM : jamais exécuté ici, verdict Play sur le PC de Dave.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aubelia.PortComplet.Monde.T1.Editor;

namespace Aubelia.PortComplet.Monde.T2.Editor
{
    public static class ConstruireCrypteT2
    {
        public const string NomRacine = "T2 — Crypte de brume (niveaux 16-20, intérieur)";
        const float HauteurMur = 5f;

        [MenuItem("Aubelia/T2/3. Construire la Crypte (scène séparée T2Crypte)")]
        public static void MenuConstruire()
        {
            if (!OutilsPoseT1.GardeRebuildScene(DonneesAncragesT2.SceneCrypte)) return;
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConstruireContenu();
            System.IO.Directory.CreateDirectory(
                System.IO.Path.GetDirectoryName(DonneesAncragesT2.SceneCrypte));
            EditorSceneManager.SaveScene(scene, DonneesAncragesT2.SceneCrypte);
            AssetDatabase.SaveAssets();
            Debug.Log("[T2] Crypte sauvée : " + DonneesAncragesT2.SceneCrypte +
                      " — juger en Play caméra basse : vestibule/ailes/couloir/" +
                      "salle du cœur lisibles, arène dégagée, lumière douce.");
        }

        public static GameObject ConstruireContenu()
        {
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacine);
            Transform parent = racine.transform;
            var rng = new System.Random(20261217);
            var compteurs = new Dictionary<string, int>();

            var matPierre = PaletteT2.MateriauPbr("T2_PierreCrypte", "mur_pierre",
                "Materiaux/", PaletteT2.TeintePierreCrypte, false, Vector2.one);
            var matDalles = PaletteT2.MateriauPbr("T2_DallesCrypte", "paves_place",
                "Materiaux/", PaletteT2.TeintePierreCrypte, false,
                new Vector2(6f, 6f));
            var matArdoise = PaletteT2.MateriauPbr("T2_ArdoiseCrypte", "ardoise_bleue",
                "Materiaux/", PaletteT2.TeinteArdoise, false, new Vector2(3f, 3f));
            var matPlanches = PaletteT2.MateriauPbr("T2_PlanchesChene", "planches_chene",
                "Materiaux/", PaletteT2.TeinteBoisPont, false, Vector2.one);
            var matBoisSombre = PaletteT2.MateriauPbr("T2_BoisSombre", "planches_chene",
                "Materiaux/", new Color(0.45f, 0.38f, 0.32f), false, Vector2.one);
            var matBraises = PaletteT2.MateriauTeinte("T2_Braises",
                new Color(0.45f, 0.22f, 0.12f), 0.2f,
                new Color(1.6f, 0.62f, 0.22f));

            PoserSol(parent, matDalles, matArdoise, compteurs);
            PoserMurs(parent, matPierre, compteurs);
            PoserPiliers(parent, matPierre, rng, compteurs);
            PoserSarcophagesEtBordures(parent, matPierre, matArdoise, rng, compteurs);
            PoserBraseros(parent, matPierre, matBraises, compteurs);
            PoserPorteMines(parent, matPierre, matArdoise, matBoisSombre, compteurs);

            // Panneau d'entrée (libellé Godot au lot interface), hors
            // de l'allée centrale ardoise (x ±3,5 ; avant : poteau à
            // x=3 dans la marche, planche en surplomb de l'allée).
            OutilsPoseT1.Cylindre(parent, "Poteau panneau Crypte",
                new Vector3(4.8f, 1.1f, -25f), 0.07f, 2.2f, matBoisSombre);
            OutilsPoseT1.Boite(parent, "Planche panneau Crypte (bois)",
                new Vector3(4.8f, 1.95f, -25f),
                new Vector3(1.8f, 0.65f, 0.08f), matPlanches, 0f, 0f, false);

            var ancrages = new GameObject("Ancrages Crypte T2");
            ancrages.transform.SetParent(parent, false);
            foreach (var a in DonneesAncragesT2.Crypte)
                OutilsPoseT2.PoserAncrage(ancrages.transform, a, 0f);

            OutilsPoseT2.SoleilEtAmbiance(parent, "crypte", true,
                new Color(0.16f, 0.15f, 0.22f), 0.011f, MeteoZoneT2.Brume);
            OutilsPoseT2.CameraValidation(parent, new Vector3(0f, 11f, -40f), 0f);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            var bilan = new List<string>();
            foreach (var kv in compteurs) bilan.Add(kv.Key + " x" + kv.Value);
            Debug.Log("[T2] Crypte construite : " +
                      string.Join(", ", bilan.ToArray()) + ", " +
                      DonneesAncragesT2.Crypte.Length + " ancrages. " +
                      "Arène salle du cœur dégagée, passages 7-9 m.");
            return racine;
        }

        static void PoserSol(Transform parent, Material matDalles,
                             Material matArdoise, Dictionary<string, int> compteurs)
        {
            // Dalle principale (dessus y=0) + allée centrale ardoise +
            // disque d'arène : lecture immédiate du parcours sud -> cœur.
            OutilsPoseT1.Boite(parent, "Sol Crypte — dalles pierre froide",
                new Vector3(0f, -0.16f, 0f), new Vector3(97.5f, 0.32f, 65.5f),
                matDalles);
            OutilsPoseT1.Boite(parent, "Allée centrale ardoise (entrée -> cœur)",
                new Vector3(0f, 0.025f, -12f), new Vector3(7f, 0.05f, 40f),
                matArdoise);
            OutilsPoseT1.FonctionHauteur sol = (x, z) => 0.03f;
            OutilsPoseT1.Disque(parent, "Arène salle du cœur (ardoise)",
                new Vector2(0f, 20f), 13f, matArdoise, 3.4f, 0f, sol);
            // Anneau de brume au sol de l'arène (télégraphe du Veilleur,
            // support transparent, effet final au lot sorts).
            var matBrume = PaletteT2.MateriauTransparent("T2_BrumeSol",
                PaletteT2.Charger("Assets/Aubelia/Fontaine/Textures/mousse_eau.png"),
                new Color(0.80f, 0.82f, 0.95f, 0.36f), 0.1f, new Vector2(3f, 3f));
            OutilsPoseT1.Anneau(parent, "Anneau de brume (arène Veilleur)",
                new Vector2(0f, 20f), 8f, 12.6f, matBrume, 3f, 0.06f, sol,
                OutilsPoseT1.TriBrumeToiles);
            // Disques d'ailes (repères de sol, pas des rectangles nus).
            OutilsPoseT1.Disque(parent, "Sol aile ouest (ardoise)",
                new Vector2(-30f, -6f), 10f, matArdoise, 3.4f, 0f, sol);
            OutilsPoseT1.Disque(parent, "Sol aile est (ardoise)",
                new Vector2(30f, -6f), 10f, matArdoise, 3.4f, 0f, sol);
            compteurs["sols"] = 5;
        }

        // Mur horizontal (axe X) entre x1..x2 à z fixe ; mur vertical idem.
        static void MurX(Transform parent, string nom, float x1, float x2,
                         float z, Material mat)
        {
            OutilsPoseT2.Mur(parent, nom,
                new Vector3((x1 + x2) / 2f, HauteurMur / 2f, z),
                new Vector3(Mathf.Abs(x2 - x1), HauteurMur, 1.2f), 0f, mat);
        }

        static void MurZ(Transform parent, string nom, float x,
                         float z1, float z2, Material mat)
        {
            OutilsPoseT2.Mur(parent, nom,
                new Vector3(x, HauteurMur / 2f, (z1 + z2) / 2f),
                new Vector3(1.2f, HauteurMur, Mathf.Abs(z2 - z1)), 0f, mat);
        }

        static void PoserMurs(Transform parent, Material matPierre,
                              Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Murs Crypte (pierre froide, passages larges)");
            groupe.transform.SetParent(parent, false);
            Transform g = groupe.transform;

            // Périmètre : sud avec ouverture d'entrée 7 m, nord plein.
            MurX(g, "Mur sud ouest", -48f, -3.5f, -32f, matPierre);
            MurX(g, "Mur sud est", 3.5f, 48f, -32f, matPierre);
            MurX(g, "Mur nord (fond salle du cœur)", -48f, 48f, 32f, matPierre);
            MurZ(g, "Mur ouest", -48f, -32f, 32f, matPierre);
            MurZ(g, "Mur est", 48f, -32f, 32f, matPierre);
            // Linteau d'entrée (porte de pierre de la grotte, côté crypte).
            OutilsPoseT2.Mur(g, "Linteau entrée sud",
                new Vector3(0f, 4.4f, -32f), new Vector3(8.4f, 1.2f, 1.4f),
                0f, matPierre);

            // Cloison vestibule z=-20 : ouvertures 7 m vers les deux ailes.
            MurX(g, "Cloison vestibule ouest", -48f, -17.5f, -20f, matPierre);
            MurX(g, "Cloison vestibule centre", -10.5f, 10.5f, -20f, matPierre);
            MurX(g, "Cloison vestibule est", 17.5f, 48f, -20f, matPierre);
            // Cloisons longitudinales ailes/couloir x=±12, ouverture 7 m.
            MurZ(g, "Cloison aile ouest sud", -12f, -20f, -5.5f, matPierre);
            MurZ(g, "Cloison aile ouest nord", -12f, 1.5f, 8f, matPierre);
            MurZ(g, "Cloison aile est sud", 12f, -20f, -5.5f, matPierre);
            MurZ(g, "Cloison aile est nord", 12f, 1.5f, 8f, matPierre);
            // Cloison salle du cœur z=8 : entrée centrale 9 m (braseros de
            // seuil) + passages 7 m vers les alcôves.
            MurX(g, "Cloison cœur ouest", -48f, -35.5f, 8f, matPierre);
            MurX(g, "Cloison cœur centre-ouest", -28.5f, -4.5f, 8f, matPierre);
            MurX(g, "Cloison cœur centre-est", 4.5f, 28.5f, 8f, matPierre);
            MurX(g, "Cloison cœur est", 35.5f, 48f, 8f, matPierre);
            // Alcôves nord-ouest/nord-est : retours partiels, ouverture large.
            MurZ(g, "Retour alcôve ouest sud", -28f, 8f, 16.5f, matPierre);
            MurZ(g, "Retour alcôve ouest nord", -28f, 23.5f, 32f, matPierre);
            MurZ(g, "Retour alcôve est sud", 28f, 8f, 16.5f, matPierre);
            MurZ(g, "Retour alcôve est nord", 28f, 23.5f, 32f, matPierre);
            compteurs["murs/cloisons"] = 19;
        }

        static void PoserPiliers(Transform parent, Material matPierre,
                                 System.Random rng, Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Piliers brisés (couverture arène/couloir)");
            groupe.transform.SetParent(parent, false);
            // Anneau de piliers autour de l'arène (hauteurs inégales,
            // couverture contre le Veilleur, centre dégagé).
            for (int i = 0; i < 8; i++)
            {
                float angle = i / 8f * Mathf.PI * 2f + 0.39f;
                float x = Mathf.Cos(angle) * 12.8f;
                float z = 20f + Mathf.Sin(angle) * 12.8f;
                if (z < 9.5f) continue; // seuil sud libre (braseros/entrée)
                float h = OutilsPoseT2.Alea(rng, 2.2f, 4.6f);
                Pilier(groupe.transform, x, z, h, matPierre, rng);
                Compter(compteurs, "piliers arène");
            }
            // Piliers du couloir et des ailes (lecture des volumes).
            // Ailes : ±22,-14 et non ±30,-14 — avant, le pilier était
            // à 2,8 m du centre du pack de rats (±32,-16), dans le
            // spawn. Ici il cadre l'entrée d'aile, centre dégagé.
            foreach (var p in new[]
            {
                new Vector2(-9f, -14f), new Vector2(9f, -14f),
                new Vector2(-9f, 2f), new Vector2(9f, 2f),
                new Vector2(-22f, -14f), new Vector2(22f, -14f),
                new Vector2(-38f, 14f), new Vector2(38f, 14f),
            })
            {
                Pilier(groupe.transform, p.x, p.y,
                    OutilsPoseT2.Alea(rng, 3.2f, 4.8f), matPierre, rng);
                Compter(compteurs, "piliers ailes/couloir");
            }
        }

        static void Pilier(Transform parent, float x, float z, float hauteur,
                           Material matPierre, System.Random rng)
        {
            float yaw = OutilsPoseT2.Alea(rng, 0f, 45f);
            OutilsPoseT1.Boite(parent, "Base pilier (pierre)",
                new Vector3(x, 0.3f, z), new Vector3(1.5f, 0.6f, 1.5f),
                matPierre, yaw);
            OutilsPoseT1.Cylindre(parent, "Fût pilier brisé (pierre)",
                new Vector3(x, 0.6f + hauteur / 2f, z), 0.52f, hauteur,
                matPierre);
            if (hauteur > 3.6f)
                OutilsPoseT1.Boite(parent, "Chapiteau pilier (pierre)",
                    new Vector3(x, 0.85f + hauteur, z),
                    new Vector3(1.4f, 0.5f, 1.4f), matPierre, yaw);
        }

        static void PoserSarcophagesEtBordures(Transform parent, Material matPierre,
                                               Material matArdoise, System.Random rng,
                                               Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Sarcophages/cristaux/champignons (bordures)");
            groupe.transform.SetParent(parent, false);
            // Sarcophages contre les murs ouest/est (supports pierre+ardoise,
            // modèle sculpté = art à produire, défaut nommé).
            foreach (float cote in new[] { -1f, 1f })
            foreach (float z in new[] { -16f, -6f, 3f })
            {
                float x = cote * 45.6f;
                OutilsPoseT1.Boite(groupe.transform, "Sarcophage (pierre, support)",
                    new Vector3(x, 0.55f, z), new Vector3(1.5f, 1.1f, 2.7f),
                    matPierre, cote * 3f);
                OutilsPoseT1.Boite(groupe.transform, "Couvercle sarcophage (ardoise)",
                    new Vector3(x, 1.22f, z), new Vector3(1.65f, 0.24f, 2.85f),
                    matArdoise, cote * 3f);
                Compter(compteurs, "sarcophages");
            }
            // Cristaux de brume : rochers PolyHaven teintés violet doux,
            // alcôves et coins (jamais dans l'arène ni les passages).
            var matCristal = PaletteT2.MateriauImage("T2_CristalBrume",
                PaletteT2.Charger(
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_diff_2k.jpg"),
                PaletteT2.TeinteCristal, false);
            // Est : cristaux reculés contre les murs — avant, (43,28)
            // et (40,29) bouchaient l'approche de la porte des Mines
            // (40,31) et le POI cristal ancien (42,28).
            var cristaux = new[]
            {
                new Vector3(-43f, 28f, 2.2f), new Vector3(-40f, 29f, 1.4f),
                new Vector3(45f, 24f, 2.4f), new Vector3(44f, 29.5f, 1.5f),
                new Vector3(-44f, -27f, 1.8f), new Vector3(44f, -27f, 1.8f),
                new Vector3(-20f, 28f, 1.6f), new Vector3(20f, 28f, 1.6f),
            };
            foreach (var p in cristaux)
            {
                OutilsPoseT1.ModeleExistant(groupe.transform,
                    "Cristal de brume (rocher PolyHaven teinté)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                    new Vector3(p.x, -p.z * 0.15f, p.y), p.z,
                    OutilsPoseT2.Alea(rng, 0f, 360f), matCristal);
                Compter(compteurs, "cristaux bordures");
            }
            // Souches champignons image contre les murs (bordures Godot).
            var texSouche = PaletteT2.TextureOlive(
                "Assets/Aubelia/NaturePeinte/Textures/souche_champignons.png",
                "souche_champignons_olive");
            var matSouche = PaletteT2.MateriauImage("T2_SoucheChampignonsOlive",
                texSouche, new Color(0.92f, 0.90f, 0.98f), true);
            foreach (var p in new[]
            {
                new Vector2(-45f, -24f), new Vector2(45f, -24f),
                new Vector2(-45f, 12f), new Vector2(45f, 12f),
                new Vector2(-18f, -29f), new Vector2(18f, -29f),
                new Vector2(-44f, 20f), new Vector2(44f, 20f),
            })
            {
                OutilsPoseT1.ImageCroisee(groupe.transform,
                    "Champignons de crypte (image existante)",
                    new Vector3(p.x, 0f, p.y), OutilsPoseT2.Alea(rng, 0.9f, 1.3f),
                    matSouche, texSouche, OutilsPoseT2.Alea(rng, 0f, 180f), 0.4f);
                Compter(compteurs, "champignons bordures");
            }
            // Tonneaux/caisses d'expédition près de l'entrée (PolyHaven).
            OutilsPoseT1.ModeleExistant(groupe.transform, "Tonneau entrée (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wine_barrel_01/wine_barrel_01_2k.fbx",
                new Vector3(-6.5f, 0f, -28.5f), 0.95f, 20f, null);
            OutilsPoseT1.ModeleExistant(groupe.transform, "Caisse entrée (PolyHaven CC0)",
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wooden_crate_01/wooden_crate_01_2k.fbx",
                new Vector3(6.8f, 0f, -28.2f), 0.85f, 55f, null);
            Compter(compteurs, "props entrée");
        }

        static void PoserBraseros(Transform parent, Material matPierre,
                                  Material matBraises, Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Braseros (lumières chaudes, sans ombres)");
            groupe.transform.SetParent(parent, false);
            // Braseros de seuil de l'arène (Godot) + repères de
            // parcours en bordure, jamais au centre de combat : avant,
            // ailes au centre exact du disque d'aile (±30,-6) et
            // alcôves à 4 m du pack de slimes (±38,24). Reculés contre
            // les murs, lumière (portée 12) inchangée.
            var positions = new[]
            {
                new Vector2(-7f, 10f), new Vector2(7f, 10f),   // seuil arène
                new Vector2(-5f, -24f), new Vector2(5f, -24f), // vestibule
                new Vector2(-38f, -6f), new Vector2(38f, -6f), // ailes, bordure
                new Vector2(-33f, 29f), new Vector2(33f, 29f), // alcôves, mur nord
            };
            foreach (var p in positions)
            {
                OutilsPoseT2.Brasero(groupe.transform, "Brasero crypte",
                    new Vector3(p.x, 0f, p.y), matPierre, matBraises, 12f);
                Compter(compteurs, "braseros (PointLight)");
            }
        }

        static void PoserPorteMines(Transform parent, Material matPierre,
                                    Material matArdoise, Material matBoisSombre,
                                    Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Porte scellée des Mines (T3)");
            groupe.transform.SetParent(parent, false);
            // Cadre pierre + battant ardoise fermé dans le mur nord-est :
            // trigger d'ancrage portail_mines devant, ouverture en T3.
            OutilsPoseT2.Mur(groupe.transform, "Cadre porte Mines gauche",
                new Vector3(37.6f, 2.5f, 31.2f), new Vector3(0.9f, 5f, 1.0f),
                0f, matPierre);
            OutilsPoseT2.Mur(groupe.transform, "Cadre porte Mines droite",
                new Vector3(42.4f, 2.5f, 31.2f), new Vector3(0.9f, 5f, 1.0f),
                0f, matPierre);
            OutilsPoseT2.Mur(groupe.transform, "Linteau porte Mines",
                new Vector3(40f, 4.6f, 31.2f), new Vector3(5.7f, 0.9f, 1.0f),
                0f, matPierre);
            OutilsPoseT2.Mur(groupe.transform, "Battant porte Mines scellé (ardoise)",
                new Vector3(40f, 2.05f, 31.3f), new Vector3(4.0f, 4.1f, 0.35f),
                0f, matArdoise);
            OutilsPoseT1.Boite(groupe.transform, "Barre de scellement (bois sombre)",
                new Vector3(40f, 2.2f, 30.9f), new Vector3(4.4f, 0.35f, 0.25f),
                matBoisSombre);
            compteurs["porte Mines scellée"] = 1;
        }

        static void Compter(Dictionary<string, int> c, string nom)
        { c[nom] = c.ContainsKey(nom) ? c[nom] + 1 : 1; }
    }
}
