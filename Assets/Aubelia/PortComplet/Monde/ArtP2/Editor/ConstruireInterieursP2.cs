// Aubelia Online — Art P2 : intérieurs visitables auberge/forge,
// + taverne/musée/mairie/maison (nuit 2026-12-16, mandat continu :
// les 6 grands intérieurs Godot en vrai 3D, textures images générées
// sur la référence auberge validée, atlas découpés par
// Outils/decouper_interieurs_nuit.py).
//
// Corrige le défaut P2 « interieurs-scenes » (intérieurs visitables
// absents en scène, battants de porte absents, ancres seulement).
// Deux scènes séparées multi-pièces, designs en IMAGES du lot (atlas
// auberge/forge générés sur cible Corepunk + intérieurs Godot : mur,
// sol, tapis, comptoir, cheminée, lit / mur, sol, foyer, établi,
// enclume, râtelier) posées sur des supports volumétriques, modèles
// PolyHaven CC0 existants (tonneau, caisse), PBR planches/pierre
// existants. Aucun design par code : le code assemble/anchre seulement.
//
// Auberge 18x12 m : salle commune (cheminée nord, comptoir ouest,
// tables/bancs, tapis rouge/or) + chambre (2 lits, cloison avec porte).
// Forge 16x12 m : atelier (foyer nord, enclume, établi, râtelier) +
// réserve (tonneaux/caisses/charbon, cloison avec porte).
// Entrée sud : battant physique PorteBatimentT1 (charnière réelle,
// son ui_porte réel), spawn d'entrée, portail de sortie vers la ville,
// ancrages PNJ (aubergiste/forgeron) et points d'intérêt (repos, forge).
// Lumières chaudes sans ombres (perf), ambiance intérieure fixe, contraste
// doux. Scènes inscrites aux BuildSettings par le builder.
// Unity absent de la VM : jamais exécuté ici, verdict Play sur le PC de
// Dave (caméra basse, traversée porte -> intérieur, GIF).
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.PhysiqueAudio.T1;

namespace Aubelia.PortComplet.Monde.ArtP2.Editor
{
    public static class ConstruireInterieursP2
    {
        public const string SceneAuberge =
            "Assets/Scenes/PortComplet/InterieurAuberge.unity";
        public const string SceneForge =
            "Assets/Scenes/PortComplet/InterieurForge.unity";
        public const string SceneTaverne =
            "Assets/Scenes/PortComplet/InterieurTaverne.unity";
        public const string SceneMusee =
            "Assets/Scenes/PortComplet/InterieurMusee.unity";
        public const string SceneMairie =
            "Assets/Scenes/PortComplet/InterieurMairie.unity";
        public const string SceneMaison =
            "Assets/Scenes/PortComplet/InterieurMaison.unity";
        const string TonneauFbx =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wine_barrel_01/wine_barrel_01_2k.fbx";
        const string CaisseFbx =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wooden_crate_01/wooden_crate_01_2k.fbx";
        const string RocherFbx =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx";
        const float HauteurMur = 4.2f;

        [MenuItem("Aubelia/Art P2/1. Construire intérieur auberge (scène séparée)")]
        public static void MenuAuberge() { ConstruireAuberge(); }

        [MenuItem("Aubelia/Art P2/2. Construire intérieur forge (scène séparée)")]
        public static void MenuForge() { ConstruireForge(); }

        [MenuItem("Aubelia/Art P2/3. Construire les 2 intérieurs (auberge + forge)")]
        public static void MenuDeux()
        {
            ConstruireAuberge();
            ConstruireForge();
        }

        [MenuItem("Aubelia/Art P2/4. Construire intérieur taverne (scène séparée)")]
        public static void MenuTaverne() { ConstruireTaverne(); }

        [MenuItem("Aubelia/Art P2/5. Construire intérieur musée (scène séparée)")]
        public static void MenuMusee() { ConstruireMusee(); }

        [MenuItem("Aubelia/Art P2/6. Construire intérieur mairie (scène séparée)")]
        public static void MenuMairie() { ConstruireMairie(); }

        [MenuItem("Aubelia/Art P2/7. Construire intérieur maison (scène séparée)")]
        public static void MenuMaison() { ConstruireMaison(); }

        [MenuItem("Aubelia/Art P2/8. Construire les 6 intérieurs (Godot complet)")]
        public static void MenuSix()
        {
            ConstruireAuberge();
            ConstruireForge();
            ConstruireTaverne();
            ConstruireMusee();
            ConstruireMairie();
            ConstruireMaison();
        }

        static GameObject ConstruireScene(string chemin,
                                          System.Func<GameObject> contenu,
                                          string nom)
        {
            if (!OutilsPoseT1.GardeRebuildScene(chemin)) return null;
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var racine = contenu();
            Sauver(scene, chemin);
            Debug.Log("[ArtP2] Intérieur " + nom + " sauvé : " + chemin
                      + " — juger en Play caméra basse, tournée QA.");
            return racine;
        }

        public static GameObject ConstruireTaverne()
            => ConstruireScene(SceneTaverne, ConstruireContenuTaverne,
                               "taverne");

        public static GameObject ConstruireMusee()
            => ConstruireScene(SceneMusee, ConstruireContenuMusee, "musée");

        public static GameObject ConstruireMairie()
            => ConstruireScene(SceneMairie, ConstruireContenuMairie,
                               "mairie");

        public static GameObject ConstruireMaison()
            => ConstruireScene(SceneMaison, ConstruireContenuMaison,
                               "maison");

        public static GameObject ConstruireAuberge()
        {
            if (!OutilsPoseT1.GardeRebuildScene(SceneAuberge)) return null;
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var racine = ConstruireContenuAuberge();
            Sauver(scene, SceneAuberge);
            Debug.Log("[ArtP2] Intérieur auberge sauvé : " + SceneAuberge
                      + " — juger en Play caméra basse : entrée porte "
                      + "physique, salle commune, chambre, aubergiste.");
            return racine;
        }

        public static GameObject ConstruireForge()
        {
            if (!OutilsPoseT1.GardeRebuildScene(SceneForge)) return null;
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var racine = ConstruireContenuForge();
            Sauver(scene, SceneForge);
            Debug.Log("[ArtP2] Intérieur forge sauvé : " + SceneForge
                      + " — juger en Play caméra basse : foyer, enclume, "
                      + "établi, réserve, forgeron.");
            return racine;
        }

        static void Sauver(UnityEngine.SceneManagement.Scene scene, string chemin)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(chemin));
            EditorSceneManager.SaveScene(scene, chemin);
            // Inscription BuildSettings (LoadScene par nom à l'intégration),
            // sans retirer aucune scène existante.
            var scenes = new List<EditorBuildSettingsScene>(
                EditorBuildSettings.scenes);
            bool presente = false;
            foreach (var s in scenes) if (s.path == chemin) presente = true;
            if (!presente)
            {
                scenes.Add(new EditorBuildSettingsScene(chemin, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
            AssetDatabase.SaveAssets();
        }

        // ---------------------------------------------------------------
        // Socle commun : pièce rectangulaire, murs image, porte sud
        // physique, poutres, ambiance, caméra de validation basse.
        sealed class Socle
        {
            public Transform Racine;
            public Material Mur, Sol, Planches, BoisSombre, Pierre, Braises;
            public float DemiL, DemiP;
        }

        static Socle PoserSocle(string nom, string zoneId, float largeur,
                                float profondeur, string fichierMur,
                                string fichierSol, Vector2 tuilageSol)
        {
            var racine = OutilsPoseT1.RacineFraiche(null, nom);
            Transform p = racine.transform;
            var s = new Socle
            {
                Racine = p,
                DemiL = largeur / 2f,
                DemiP = profondeur / 2f,
                Mur = PaletteArtP2.Materiau("P2_" + zoneId + "_Mur",
                    fichierMur, new Vector2(3f, 1f)),
                Sol = PaletteArtP2.Materiau("P2_" + zoneId + "_Sol",
                    fichierSol, tuilageSol),
                Planches = PaletteOliveT1.MateriauPbr("P2_PlanchesChene",
                    "planches_chene", "Materiaux/",
                    new Color(0.94f, 0.88f, 0.80f), false, Vector2.one),
                BoisSombre = PaletteOliveT1.MateriauPbr("P2_BoisSombre",
                    "planches_chene", "Materiaux/",
                    new Color(0.48f, 0.40f, 0.34f), false, Vector2.one),
                Pierre = PaletteOliveT1.MateriauPbr("P2_MurPierre",
                    "mur_pierre", "Materiaux/",
                    new Color(0.94f, 0.90f, 0.84f), false, Vector2.one),
                // Charbon de réserve : noir-gris mat, braise à peine
                // chaude — l'ancien rouge émissif lisait comme des
                // rochers rouges flottants (capture forge 2026-12-16).
                Braises = PaletteOliveT1.MateriauTeinte("P2_Braises",
                    new Color(0.16f, 0.14f, 0.13f), 0.2f,
                    new Color(0.35f, 0.12f, 0.04f)),
            };

            // Sol image (dessus y=0) + soubassement pierre.
            OutilsPoseT1.Boite(p, "Sol intérieur (image Art P2)",
                new Vector3(0f, -0.16f, 0f),
                new Vector3(largeur, 0.32f, profondeur), s.Sol);
            // Murs : nord/est/ouest pleins, sud avec ouverture de porte
            // centrée (1,7 m) + linteau. Épaisseur 0,45 m, colliders réels.
            Mur(p, "Mur nord (image)", new Vector3(0f, HauteurMur / 2f, s.DemiP),
                new Vector3(largeur + 0.9f, HauteurMur, 0.45f), s.Mur);
            Mur(p, "Mur ouest (image)", new Vector3(-s.DemiL, HauteurMur / 2f, 0f),
                new Vector3(0.45f, HauteurMur, profondeur), s.Mur);
            Mur(p, "Mur est (image)", new Vector3(s.DemiL, HauteurMur / 2f, 0f),
                new Vector3(0.45f, HauteurMur, profondeur), s.Mur);
            // Mur sud en coupe basse (lecture MMORPG intérieure,
            // capture Play 2026-12-16 : mur plein + linteau = premier
            // plan qui bouche la salle et le joueur à l'entrée).
            // Muret image 1,15 m + chapeau bois, porte pleine hauteur
            // au centre : on voit la salle, la porte reste physique.
            float segmentSud = (largeur - 1.7f) / 2f;
            foreach (float cote in new[] { -1f, 1f })
            {
                // Ignore Raycast : la collision caméra ne doit pas
                // rentrer dans la pièce à cause du mur sud/porte
                // (dalle grise devant le joueur, capture 2026-12-16) ;
                // les colliders physiques restent actifs.
                Mur(p, "Mur sud coupe basse (image)",
                    new Vector3(cote * (0.85f + segmentSud / 2f),
                                0.575f, -s.DemiP),
                    new Vector3(segmentSud, 1.15f, 0.45f), s.Mur)
                    .layer = 2;
                OutilsPoseT1.Boite(p, "Chapeau mur sud (bois sombre)",
                    new Vector3(cote * (0.85f + segmentSud / 2f),
                                1.21f, -s.DemiP),
                    new Vector3(segmentSud, 0.12f, 0.58f), s.BoisSombre,
                    0f, 0f, false).layer = 2;
            }
            // Poutres de plafond (pas de plafond plein : caméra basse et
            // lecture MMORPG, le toit extérieur reste sur le bâtiment ville).
            // Poutres est-ouest : bandes horizontales en cadre, jamais
            // le pilier central nord-sud de la capture du 2026-12-16.
            // Polish maps 2026-12-16 : poutres plus fines, plus
            // espacées et en planches claires — en bois sombre tous
            // les 2,7 m elles traversaient le haut du cadre en
            // bandes noires (planche taverne 2026-12-16).
            for (float z = -s.DemiP + 2f; z < s.DemiP; z += 3.4f)
                OutilsPoseT1.Boite(p, "Poutre de plafond (planches)",
                    new Vector3(0f, HauteurMur - 0.13f, z),
                    new Vector3(largeur, 0.26f, 0.28f), s.Planches);
            // Plinthes pierre au pied des murs (ancrage visuel au sol).
            foreach (float cote in new[] { -1f, 1f })
            {
                OutilsPoseT1.Boite(p, "Plinthe pierre",
                    new Vector3(cote * (s.DemiL - 0.16f), 0.22f, 0f),
                    new Vector3(0.14f, 0.44f, profondeur), s.Pierre,
                    0f, 0f, false);
                // Nord seulement : la plinthe sud pleine largeur
                // lisait comme une dalle grise devant le joueur
                // à l'entrée (capture Play 2026-12-16).
                if (cote > 0f)
                    OutilsPoseT1.Boite(p, "Plinthe pierre",
                        new Vector3(0f, 0.22f, cote * (s.DemiP - 0.16f)),
                        new Vector3(largeur, 0.44f, 0.14f), s.Pierre,
                        0f, 0f, false);
            }

            PoserPortePhysique(p, s, zoneId);
            AmbianceInterieure(p, zoneId);
            // Caméra de validation basse près de l'entrée, face au nord.
            var camGo = new GameObject("Caméra validation intérieur Art P2 "
                                       + "(provisoire, pas CameraRig)");
            camGo.transform.SetParent(p, false);
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 3.4f, -s.DemiP + 2.2f);
            camGo.transform.rotation = Quaternion.Euler(16f, 0f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 43f;
            cam.farClipPlane = 120f;
            camGo.AddComponent<AudioListener>();
            return s;
        }

        static GameObject Mur(Transform p, string nom, Vector3 centre,
                              Vector3 taille, Material materiau)
            => OutilsPoseT1.Boite(p, nom, centre, taille, materiau);

        static void PoserPortePhysique(Transform p, Socle s, string zoneId)
        {
            // Battant planches sur charnière réelle (PorteBatimentT1) :
            // pivot au gond, on le pousse en marchant dedans ou touche E.
            var battant = OutilsPoseT1.Boite(p,
                "Battant de porte intérieur (planches, charnière physique)",
                new Vector3(-0.82f, 1.35f, -s.DemiP),
                new Vector3(1.64f, 2.7f, 0.14f), s.BoisSombre);
            // Recentrer la géométrie sur le gond : enfant décalé, parent pivot.
            battant.layer = 2; // Ignore Raycast (collision caméra)
            var pivot = new GameObject("Porte " + zoneId + " (pivot gond)");
            pivot.layer = 2;
            pivot.transform.SetParent(p, false);
            pivot.transform.position = new Vector3(-0.82f, 0f, -s.DemiP);
            battant.transform.SetParent(pivot.transform, false);
            battant.transform.localPosition = new Vector3(0.82f, 1.35f, 0f);
            // PorteBatimentT1 exige Rigidbody + Collider sur le même
            // objet : sans eux AddComponent retourne null (plantage
            // builder T5 2026-12-16). Collider = volume du battant.
            var corps = pivot.AddComponent<Rigidbody>();
            corps.mass = 28f;
            var volume = pivot.AddComponent<BoxCollider>();
            volume.center = new Vector3(0.82f, 1.35f, 0f);
            volume.size = new Vector3(1.64f, 2.7f, 0.14f);
            var porte = pivot.AddComponent<PorteBatimentT1>();
            porte.idPorte = "porte_" + zoneId;
            porte.libelle = zoneId switch
            {
                "interieur_auberge" => "Porte de l'auberge",
                "interieur_forge" => "Porte de la forge",
                "interieur_taverne" => "Porte de la taverne",
                "interieur_musee" => "Porte du musée",
                "interieur_mairie" => "Porte de la mairie",
                "interieur_maison" => "Porte de la maison",
                _ => "Porte",
            };
            porte.charniere = pivot.transform;
            // Seuil pierre dehors : on traverse vraiment la porte avant
            // le portail de sortie, sans tomber dans le vide.
            // Seuil planches bas : la dalle pierre lisait comme un
            // bloc gris flottant devant le joueur (capture Play
            // 2026-12-16, caméra sud au-dessus du seuil).
            OutilsPoseT1.Boite(p, "Seuil de porte (planches)",
                new Vector3(0f, -0.06f, -s.DemiP - 0.45f),
                new Vector3(2.0f, 0.12f, 0.95f), s.Planches).layer = 2;
            // Ferrures + poignées : enfants du PIVOT (non scalé),
            // bandes fines sombres sur chaque face du battant.
            // Enfants du battant scalé (1,64 x 2,7 x 0,14), elles
            // devenaient une dalle de pierre géante devant le
            // joueur à l'entrée (capture Play 2026-12-16).
            foreach (float y in new[] { 0.55f, 2.15f })
            foreach (float cote in new[] { -1f, 1f })
            {
                var ferrure = OutilsPoseT1.Boite(pivot.transform,
                    "Ferrure de porte (fer sombre)", Vector3.zero,
                    new Vector3(0.9f, 0.09f, 0.03f), s.BoisSombre,
                    0f, 0f, false, false);
                ferrure.layer = 2;
                ferrure.transform.localPosition =
                    new Vector3(0.45f, y, cote * 0.09f);
            }
            foreach (float cote in new[] { -1f, 1f })
            {
                var poignee = OutilsPoseT1.Boite(pivot.transform,
                    "Poignée de porte (fer sombre)", Vector3.zero,
                    new Vector3(0.07f, 0.24f, 0.07f), s.BoisSombre,
                    0f, 0f, false, false);
                poignee.layer = 2;
                poignee.transform.localPosition =
                    new Vector3(1.45f, 1.23f, cote * 0.13f);
            }
        }

        static void AmbianceInterieure(Transform p, string zoneId)
        {
            RenderSettings.fog = false;
            RenderSettings.ambientLight = new Color(0.34f, 0.29f, 0.24f);
            var go = new GameObject("Lumière douce intérieure " + zoneId);
            go.transform.SetParent(p, false);
            go.transform.rotation = Quaternion.Euler(55f, -25f, 0f);
            var lumiere = go.AddComponent<Light>();
            lumiere.type = LightType.Directional;
            lumiere.intensity = 0.22f;
            lumiere.color = new Color(1f, 0.88f, 0.72f);
            lumiere.shadows = LightShadows.Soft;
            lumiere.shadowStrength = 0.55f;
        }

        static void Ancrage(Transform p, string zoneId, string nom,
                            TypeAncrage type, Vector3 position, float yawDeg,
                            string note, string zoneCible = "",
                            string spawnCible = "")
        {
            var go = new GameObject(nom);
            go.transform.SetParent(p, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            var marqueur = go.AddComponent<PointAncrageMonde>();
            marqueur.ZoneId = zoneId;
            marqueur.Nom = nom;
            marqueur.Type = type;
            marqueur.Note = note;
            marqueur.ZoneCible = zoneCible;
            marqueur.SpawnCible = spawnCible;
            if (type == TypeAncrage.Portail)
            {
                var col = go.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(2.4f, 3.2f, 1.6f);
                col.center = Vector3.up * 1.6f;
            }
        }

        static void TableBancs(Transform p, Socle s, Vector3 pos, float yawDeg)
        {
            var groupe = new GameObject("Table d'auberge (planches) + bancs sobres");
            groupe.transform.SetParent(p, false);
            groupe.transform.position = pos;
            groupe.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            Transform g = groupe.transform;
            var plateau = OutilsPoseT1.Boite(g, "Plateau de table (planches)",
                Vector3.zero, new Vector3(2.6f, 0.14f, 1.25f), s.Planches);
            plateau.transform.localPosition = Vector3.up * 0.82f;
            foreach (float sx in new[] { -1.1f, 1.1f })
            foreach (float sz in new[] { -0.45f, 0.45f })
            {
                var pied = OutilsPoseT1.Boite(g, "Pied de table (bois sombre)",
                    Vector3.zero, new Vector3(0.16f, 0.82f, 0.16f), s.BoisSombre);
                pied.transform.localPosition = new Vector3(sx, 0.41f, sz);
            }
            // Traverse basse entre les pieds : la table se lit posée
            // au sol, pas flottante (capture auberge 2026-12-16).
            var traverse = OutilsPoseT1.Boite(g,
                "Traverse basse de table (bois sombre)", Vector3.zero,
                new Vector3(2.2f, 0.14f, 0.14f), s.BoisSombre);
            traverse.transform.localPosition = new Vector3(0f, 0.18f, 0f);
            foreach (float sz in new[] { -1.05f, 1.05f })
            {
                var banc = OutilsPoseT1.Boite(g, "Banc sobre (bois simple)",
                    Vector3.zero, new Vector3(2.3f, 0.12f, 0.42f), s.Planches);
                banc.transform.localPosition = new Vector3(0f, 0.48f, sz);
                foreach (float sx in new[] { -0.95f, 0.95f })
                {
                    var pied = OutilsPoseT1.Boite(g, "Pied de banc (bois sombre)",
                        Vector3.zero, new Vector3(0.14f, 0.48f, 0.36f),
                        s.BoisSombre);
                    pied.transform.localPosition = new Vector3(sx, 0.24f, sz);
                    var patin = OutilsPoseT1.Boite(g,
                        "Patin de banc (bois sombre)", Vector3.zero,
                        new Vector3(0.3f, 0.07f, 0.52f), s.BoisSombre,
                        0f, 0f, false);
                    patin.transform.localPosition =
                        new Vector3(sx, 0.035f, sz);
                }
            }
        }

        // Hauteur des cloisons taverne en coupe basse (polish maps
        // 2026-12-16, défaut nommé intérieurs nuit : depuis la
        // grande salle la caméra 6 m/pitch 36° ne voyait que la
        // cloison pleine de 4,2 m, bar/cuisine invisibles). Même
        // logique que le mur sud coupe basse validé : cloison
        // image 2,55 m + chapeau bois, la caméra (~3,5 m au-dessus
        // du pivot) voit par-dessus dans le bar/la cuisine, les
        // pièces restent lisibles et les colliders inchangés en
        // plan. Ouvertures sans linteau massif : poteaux planches
        // aux jambages seulement. Exception : cloison qui porte
        // un panneau cheminée (salon nord) = pleine hauteur.
        const float HauteurCloisonCoupe = 2.55f;

        // Cloison horizontale (est-ouest) à z, segments [x1,x2],
        // ouvertures = vides entre segments (>= 2 m, jamais coincé).
        static void CloisonHorizontale(Transform p, Socle s, float z,
                                       string nom, bool pleineHauteur,
                                       params (float x1, float x2)[] segments)
        {
            float h = pleineHauteur ? HauteurMur : HauteurCloisonCoupe;
            foreach (var (x1, x2) in segments)
            {
                Mur(p, nom, new Vector3((x1 + x2) / 2f, h / 2f, z),
                    new Vector3(x2 - x1, h, 0.4f), s.Mur);
                if (!pleineHauteur)
                    OutilsPoseT1.Boite(p, "Chapeau de cloison (bois sombre)",
                        new Vector3((x1 + x2) / 2f, h + 0.06f, z),
                        new Vector3(x2 - x1, 0.12f, 0.54f), s.BoisSombre,
                        0f, 0f, false).layer = 2;
            }
            for (int i = 0; i + 1 < segments.Length; i++)
            {
                float o1 = segments[i].x2, o2 = segments[i + 1].x1;
                if (o2 - o1 < 0.5f || o2 - o1 > 4f) continue;
                if (pleineHauteur)
                    Mur(p, nom + " (linteau)",
                        new Vector3((o1 + o2) / 2f, 3.2f, z),
                        new Vector3(o2 - o1 + 0.3f, 2.0f, 0.45f), s.Planches);
                else
                    foreach (float xj in new[] { o1 + 0.11f, o2 - 0.11f })
                        OutilsPoseT1.Boite(p, "Poteau de cloison (planches)",
                            new Vector3(xj, h / 2f, z),
                            new Vector3(0.22f, h, 0.5f), s.Planches);
                OutilsPoseT1.Boite(p, "Seuil de cloison (planches)",
                    new Vector3((o1 + o2) / 2f, 0.03f, z),
                    new Vector3(o2 - o1, 0.06f, 0.7f), s.Planches,
                    0f, 0f, false).layer = 2;
            }
        }

        // Cloison verticale partielle (nord-sud) entre z1 et z2 à x,
        // ouverture optionnelle centrée zPorte (largeur 2 m), coupe
        // basse comme CloisonHorizontale.
        static void CloisonPartielle(Transform p, Socle s, float x,
                                     float z1, float z2, string nom,
                                     float zPorte = float.NaN)
        {
            float h = HauteurCloisonCoupe;
            void Segment(float a, float b)
            {
                if (b - a < 0.05f) return;
                Mur(p, nom, new Vector3(x, h / 2f, (a + b) / 2f),
                    new Vector3(0.4f, h, b - a), s.Mur);
                OutilsPoseT1.Boite(p, "Chapeau de cloison (bois sombre)",
                    new Vector3(x, h + 0.06f, (a + b) / 2f),
                    new Vector3(0.54f, 0.12f, b - a), s.BoisSombre,
                    0f, 0f, false).layer = 2;
            }
            if (float.IsNaN(zPorte))
            {
                Segment(z1, z2);
                return;
            }
            Segment(z1, zPorte - 1f);
            Segment(zPorte + 1f, z2);
            foreach (float zj in new[] { zPorte - 0.89f, zPorte + 0.89f })
                OutilsPoseT1.Boite(p, "Poteau de cloison (planches)",
                    new Vector3(x, h / 2f, zj),
                    new Vector3(0.5f, h, 0.22f), s.Planches);
        }

        static void Tapis(Transform p, string nom, Material materiau,
                          Vector3 pos, float largeur, float profondeur)
        {
            var tapis = GameObject.CreatePrimitive(PrimitiveType.Quad);
            tapis.name = nom;
            Object.DestroyImmediate(tapis.GetComponent<Collider>());
            tapis.transform.SetParent(p, false);
            tapis.transform.position = pos + Vector3.up * 0.03f;
            tapis.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            tapis.transform.localScale =
                new Vector3(largeur, profondeur, 1f);
            var rendu = tapis.GetComponent<MeshRenderer>();
            rendu.sharedMaterial = materiau;
            rendu.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            rendu.receiveShadows = true;
        }

        static void BancSobre(Transform p, Socle s, Vector3 pos, float yawDeg)
        {
            var groupe = new GameObject("Banc sobre (bois simple)");
            groupe.transform.SetParent(p, false);
            groupe.transform.position = pos;
            groupe.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            Transform g = groupe.transform;
            var assise = OutilsPoseT1.Boite(g, "Assise de banc (planches)",
                Vector3.zero, new Vector3(2.3f, 0.12f, 0.42f), s.Planches);
            assise.transform.localPosition = Vector3.up * 0.48f;
            foreach (float sx in new[] { -0.95f, 0.95f })
            {
                var pied = OutilsPoseT1.Boite(g, "Pied de banc (bois sombre)",
                    Vector3.zero, new Vector3(0.14f, 0.48f, 0.36f),
                    s.BoisSombre);
                pied.transform.localPosition = new Vector3(sx, 0.24f, 0f);
                var patin = OutilsPoseT1.Boite(g, "Patin de banc (bois sombre)",
                    Vector3.zero, new Vector3(0.3f, 0.07f, 0.52f),
                    s.BoisSombre, 0f, 0f, false);
                patin.transform.localPosition = new Vector3(sx, 0.035f, 0f);
            }
        }

        // Comptoir volumétrique devant un panneau image (bar, bureau,
        // cuisine) : corps planches + dessus bois sombre, dessus 1,0 m.
        static void Comptoir(Transform p, Socle s, string nom, Vector3 pos,
                             float longueur, float yawDeg)
        {
            var groupe = new GameObject(nom);
            groupe.transform.SetParent(p, false);
            groupe.transform.position = pos;
            groupe.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            Transform g = groupe.transform;
            var corps = OutilsPoseT1.Boite(g, "Corps de comptoir (planches)",
                Vector3.zero, new Vector3(longueur, 0.94f, 1.0f), s.Planches);
            corps.transform.localPosition = Vector3.up * 0.47f;
            var dessus = OutilsPoseT1.Boite(g, "Dessus de comptoir (bois sombre)",
                Vector3.zero, new Vector3(longueur + 0.3f, 0.12f, 1.25f),
                s.BoisSombre);
            dessus.transform.localPosition = Vector3.up * 1.0f;
        }

        static void Cloison(Transform p, Socle s, float x, float zPorte,
                            string nom)
        {
            // Cloison nord-sud avec ouverture de porte (1,6 m) à zPorte.
            float sud = -s.DemiP, nord = s.DemiP;
            float debut = sud, fin1 = zPorte - 0.8f;
            float debut2 = zPorte + 0.8f, fin = nord;
            if (fin1 > debut)
                Mur(p, nom, new Vector3(x, HauteurMur / 2f, (debut + fin1) / 2f),
                    new Vector3(0.4f, HauteurMur, fin1 - debut), s.Mur);
            if (fin > debut2)
                Mur(p, nom, new Vector3(x, HauteurMur / 2f, (debut2 + fin) / 2f),
                    new Vector3(0.4f, HauteurMur, fin - debut2), s.Mur);
            Mur(p, nom + " (linteau)", new Vector3(x, 3.2f, zPorte),
                new Vector3(0.45f, 2.0f, 1.9f), s.Planches);
        }

        // ---------------------------------------------------------------
        public static GameObject ConstruireContenuAuberge()
        {
            var s = PoserSocle("Art P2 — Intérieur auberge (salle commune "
                               + "+ chambre, designs images)",
                               "interieur_auberge", 18f, 12f,
                               "auberge_mur", "auberge_sol",
                               new Vector2(4f, 3f));
            Transform p = s.Racine;

            // Cheminée nord (image) + âtre pierre + lumière de feu réelle.
            var matCheminee = PaletteArtP2.Materiau("P2_AubergeCheminee",
                "auberge_cheminee", Vector2.one,
                new Color(0.28f, 0.15f, 0.07f));
            PaletteArtP2.Panneau(p, "Cheminée d'auberge (image Art P2)",
                new Vector3(-3.2f, 1.85f, s.DemiP - 0.28f), 180f, 4.4f, 3.7f,
                matCheminee, true);
            OutilsPoseT1.Boite(p, "Âtre de cheminée (pierre)",
                new Vector3(-3.2f, 0.14f, s.DemiP - 0.95f),
                new Vector3(4.2f, 0.28f, 1.15f), s.Pierre);
            PaletteArtP2.LumiereChaude(p, "Lumière de cheminée (feu chaud)",
                new Vector3(-3.2f, 1.3f, s.DemiP - 1.7f),
                new Color(1f, 0.62f, 0.34f), 3.2f, 10f);

            // Comptoir ouest : panneau image comptoir/étagères + comptoir
            // volumétrique devant (on s'y appuie, l'aubergiste derrière).
            var matComptoir = PaletteArtP2.Materiau("P2_AubergeComptoir",
                "auberge_comptoir", Vector2.one);
            PaletteArtP2.Panneau(p, "Comptoir et étagères (image Art P2)",
                new Vector3(-s.DemiL + 0.28f, 1.95f, 1.2f), 90f, 5.6f, 3.9f,
                matComptoir, true);
            OutilsPoseT1.Boite(p, "Comptoir d'auberge (planches)",
                new Vector3(-s.DemiL + 1.55f, 0.47f, 1.2f),
                new Vector3(1.05f, 0.94f, 5.2f), s.Planches);
            OutilsPoseT1.Boite(p, "Dessus de comptoir (bois sombre)",
                new Vector3(-s.DemiL + 1.55f, 1.0f, 1.2f),
                new Vector3(1.3f, 0.12f, 5.5f), s.BoisSombre);

            // Tapis rouge/or (image) au centre de la salle + tables/bancs.
            var matTapis = PaletteArtP2.Materiau("P2_AubergeTapis",
                "auberge_tapis", Vector2.one);
            var tapis = GameObject.CreatePrimitive(PrimitiveType.Quad);
            tapis.name = "Tapis d'auberge rouge et or (image Art P2)";
            Object.DestroyImmediate(tapis.GetComponent<Collider>());
            tapis.transform.SetParent(p, false);
            tapis.transform.position = new Vector3(-2.6f, 0.03f, -0.4f);
            tapis.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            tapis.transform.localScale = new Vector3(6.4f, 4.6f, 1f);
            tapis.GetComponent<MeshRenderer>().sharedMaterial = matTapis;
            TableBancs(p, s, new Vector3(-2.6f, 0f, -0.4f), 0f);
            TableBancs(p, s, new Vector3(-5.6f, 0f, -3.4f), 12f);
            TableBancs(p, s, new Vector3(0.6f, 0f, 2.9f), -8f);
            PaletteArtP2.LumiereChaude(p, "Lanterne de salle (chaude)",
                new Vector3(-2.6f, 3.1f, -0.4f),
                new Color(1f, 0.74f, 0.46f), 2.4f, 10f);
            OutilsPoseT1.ModeleExistant(p, "Tonneau d'auberge (PolyHaven CC0)",
                TonneauFbx, new Vector3(-7.9f, 0f, -4.6f), 1.0f, 40f, null);
            OutilsPoseT1.ModeleExistant(p, "Tonneau d'auberge (PolyHaven CC0)",
                TonneauFbx, new Vector3(-6.8f, 0f, -4.9f), 0.92f, 130f, null);
            OutilsPoseT1.ModeleExistant(p, "Caisse d'auberge (PolyHaven CC0)",
                CaisseFbx, new Vector3(2.2f, -0.32f, -4.9f), 0.9f, -20f, null);

            // Chambre est : cloison + porte, 2 lits image + couvertures.
            Cloison(p, s, 3.6f, -1.6f, "Cloison de chambre (image mur)");
            var matLit = PaletteArtP2.Materiau("P2_AubergeLit",
                "auberge_lit", Vector2.one);
            foreach (float z in new[] { 3.4f, 0.2f })
            {
                PaletteArtP2.Panneau(p, "Lit d'auberge (image Art P2)",
                    new Vector3(s.DemiL - 0.28f, 1.25f, z), -90f, 2.5f, 2.5f,
                    matLit, true);
                OutilsPoseT1.Boite(p, "Cadre de lit (bois sombre)",
                    new Vector3(s.DemiL - 1.65f, 0.34f, z),
                    new Vector3(2.5f, 0.68f, 1.7f), s.BoisSombre);
                OutilsPoseT1.Boite(p, "Matelas et couverture rouge (tapis)",
                    new Vector3(s.DemiL - 1.65f, 0.78f, z),
                    new Vector3(2.4f, 0.22f, 1.6f), matTapis);
            }
            PaletteArtP2.LumiereChaude(p, "Lanterne de chambre (douce)",
                new Vector3(6.4f, 2.9f, 1.8f),
                new Color(1f, 0.76f, 0.5f), 1.4f, 8f);
            OutilsPoseT1.ModeleExistant(p, "Caisse de chambre (PolyHaven CC0)",
                CaisseFbx, new Vector3(4.6f, 0f, 4.9f), 0.85f, 25f, null);

            Ancrage(p, "interieur_auberge", "spawn_entree_auberge",
                TypeAncrage.SpawnJoueur, new Vector3(0f, 0f, -s.DemiP + 3.6f),
                0f, "entrée sud, face à la salle commune");
            Ancrage(p, "interieur_auberge", "pnj_aubergiste",
                TypeAncrage.Pnj, new Vector3(-s.DemiL + 0.95f, 0f, 1.2f), 90f,
                "derrière le comptoir, ancre de style personnages");
            Ancrage(p, "interieur_auberge", "poi_cheminee",
                TypeAncrage.PointInteret, new Vector3(-3.2f, 0f, s.DemiP - 2.2f),
                0f, "repos au coin du feu (hook soin/repos)");
            Ancrage(p, "interieur_auberge", "poi_lits",
                TypeAncrage.PointInteret, new Vector3(6.2f, 0f, 1.8f), 90f,
                "chambre, repos (hook)");
            Ancrage(p, "interieur_auberge", "portail_sortie_ville",
                TypeAncrage.Portail, new Vector3(0f, 0f, -s.DemiP - 0.9f), 180f,
                "sortie vers la place de ville", "ville",
                "spawn_devant_auberge");
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            return p.gameObject;
        }

        // ---------------------------------------------------------------
        public static GameObject ConstruireContenuForge()
        {
            var s = PoserSocle("Art P2 — Intérieur forge (atelier "
                               + "+ réserve, designs images)",
                               "interieur_forge", 16f, 12f,
                               "forge_mur", "forge_sol",
                               new Vector2(4f, 3f));
            Transform p = s.Racine;

            // Foyer nord (image braises) + âtre + lumière de forge.
            var matFoyer = PaletteArtP2.Materiau("P2_ForgeFoyer",
                "forge_foyer", Vector2.one, new Color(0.34f, 0.16f, 0.07f));
            PaletteArtP2.Panneau(p, "Foyer de forge (image Art P2)",
                new Vector3(-2.4f, 1.95f, s.DemiP - 0.28f), 180f, 4.6f, 3.9f,
                matFoyer, true);
            OutilsPoseT1.Boite(p, "Âtre de forge (pierre)",
                new Vector3(-2.4f, 0.16f, s.DemiP - 1.0f),
                new Vector3(4.4f, 0.32f, 1.2f), s.Pierre);
            PaletteArtP2.LumiereChaude(p, "Lumière de foyer (braises)",
                new Vector3(-2.4f, 1.4f, s.DemiP - 1.9f),
                new Color(1f, 0.55f, 0.28f), 3.8f, 11f);

            // Enclume (image) sur souche réelle, centre atelier dégagé
            // autour (on tourne autour, jamais coincé).
            var matEnclume = PaletteArtP2.Materiau("P2_ForgeEnclume",
                "forge_enclume", Vector2.one);
            OutilsPoseT1.Cylindre(p, "Souche d'enclume (bois)",
                new Vector3(-2.2f, 0.4f, 0.6f), 0.62f, 0.8f, s.BoisSombre);
            PaletteArtP2.Panneau(p, "Enclume et trempe (image Art P2)",
                new Vector3(-2.2f, 1.55f, 0.6f), 180f, 2.3f, 2.3f,
                matEnclume, true);
            OutilsPoseT1.Boite(p, "Dessus d'enclume (pierre sombre, appui)",
                new Vector3(-2.2f, 0.92f, 0.6f),
                new Vector3(1.25f, 0.24f, 0.62f), s.Pierre);

            // Établi ouest (image outils) + établi volumétrique devant.
            var matEtabli = PaletteArtP2.Materiau("P2_ForgeEtabli",
                "forge_etabli", Vector2.one);
            PaletteArtP2.Panneau(p, "Établi et outils (image Art P2)",
                new Vector3(-s.DemiL + 0.28f, 1.8f, -0.6f), 90f, 5.2f, 3.6f,
                matEtabli, true);
            OutilsPoseT1.Boite(p, "Établi de forge (planches)",
                new Vector3(-s.DemiL + 1.35f, 0.5f, -0.6f),
                new Vector3(1.15f, 1.0f, 4.6f), s.Planches);
            OutilsPoseT1.Boite(p, "Dessus d'établi (bois sombre)",
                new Vector3(-s.DemiL + 1.35f, 1.06f, -0.6f),
                new Vector3(1.4f, 0.12f, 4.9f), s.BoisSombre);

            // Râtelier d'armes est de l'atelier (image) + brasero.
            var matRatelier = PaletteArtP2.Materiau("P2_ForgeRatelier",
                "forge_ratelier", Vector2.one);
            PaletteArtP2.Panneau(p, "Râtelier d'armes (image Art P2)",
                new Vector3(3.05f, 1.9f, 2.6f), -90f, 3.4f, 3.4f,
                matRatelier, true);
            PaletteArtP2.LumiereChaude(p, "Lanterne d'atelier (chaude)",
                new Vector3(-1.2f, 3.1f, -1.4f),
                new Color(1f, 0.72f, 0.44f), 2.2f, 10f);
            OutilsPoseT1.ModeleExistant(p, "Tonneau de trempe (PolyHaven CC0)",
                TonneauFbx, new Vector3(-0.4f, 0f, 2.4f), 0.95f, 70f, null);
            OutilsPoseT1.ModeleExistant(p, "Caisse de lingots (PolyHaven CC0)",
                CaisseFbx, new Vector3(-5.9f, 0f, -4.7f), 0.9f, 15f, null);

            // Réserve est : cloison + porte, tonneaux/caisses/charbon.
            Cloison(p, s, 3.4f, -2.0f, "Cloison de réserve (image mur)");
            OutilsPoseT1.ModeleExistant(p, "Tonneau de réserve (PolyHaven CC0)",
                TonneauFbx, new Vector3(6.9f, 0f, 4.4f), 1.0f, 20f, null);
            OutilsPoseT1.ModeleExistant(p, "Tonneau de réserve (PolyHaven CC0)",
                TonneauFbx, new Vector3(5.7f, 0f, 4.8f), 0.92f, 110f, null);
            OutilsPoseT1.ModeleExistant(p, "Caisse de réserve (PolyHaven CC0)",
                CaisseFbx, new Vector3(6.7f, 0f, -4.6f), 0.95f, -30f, null);
            OutilsPoseT1.ModeleExistant(p, "Caisse de réserve (PolyHaven CC0)",
                CaisseFbx, new Vector3(5.4f, 0f, -4.9f), 0.85f, 45f, null);
            for (int i = 0; i < 3; i++)
                OutilsPoseT1.ModeleExistant(p,
                    "Tas de charbon (rocher existant teinté braises)",
                    RocherFbx, new Vector3(6.2f - i * 0.9f, 0f, 0.6f + i * 0.5f),
                    1.15f - i * 0.18f, i * 83f, s.Braises);
            PaletteArtP2.LumiereChaude(p, "Lanterne de réserve (douce)",
                new Vector3(5.8f, 2.9f, 0f),
                new Color(1f, 0.74f, 0.48f), 1.2f, 8f);

            Ancrage(p, "interieur_forge", "spawn_entree_forge",
                TypeAncrage.SpawnJoueur, new Vector3(0f, 0f, -s.DemiP + 3.6f),
                0f, "entrée sud, face à l'atelier");
            Ancrage(p, "interieur_forge", "pnj_forgeron",
                TypeAncrage.Pnj, new Vector3(-3.6f, 0f, 0.7f), 90f,
                "près de l'enclume, forge +10 et accordages (touche F)");
            Ancrage(p, "interieur_forge", "poi_forge",
                TypeAncrage.PointInteret, new Vector3(-2.2f, 0f, -0.7f), 0f,
                "enclume/foyer, fenêtre forge (hook F)");
            Ancrage(p, "interieur_forge", "poi_reserve",
                TypeAncrage.PointInteret, new Vector3(5.8f, 0f, 0f), 90f,
                "réserve charbon/lingots");
            Ancrage(p, "interieur_forge", "portail_sortie_ville",
                TypeAncrage.Portail, new Vector3(0f, 0f, -s.DemiP - 0.9f), 180f,
                "sortie vers la place de ville", "ville",
                "spawn_devant_forge");
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            return p.gameObject;
        }

        // ---------------------------------------------------------------
        // Taverne « La Chope Dorée » 24x14 m, multi-pièces comme Godot
        // (576x320) : bar nord-ouest, cuisine nord-est, grande salle
        // sud/centre, salon cheminée sud-est. Ouvertures >= 2 m,
        // couloir porte -> bar libre, tables hors circulation.
        public static GameObject ConstruireContenuTaverne()
        {
            var s = PoserSocle("Art P2 — Intérieur taverne (bar, cuisine, "
                               + "grande salle, salon — designs images)",
                               "interieur_taverne", 24f, 14f,
                               "taverne_mur", "taverne_sol",
                               new Vector2(5f, 3f));
            Transform p = s.Racine;
            float zCloison = 2.8f; // bar/cuisine au nord de cette ligne

            // Cloisons : nord (ouvertures bar centrée + cuisine est),
            // bar|cuisine verticale, salon sud-est (nord + ouest).
            // Coupe basse bar/cuisine + salon ouest (caméra voit
            // par-dessus) ; salon nord pleine hauteur : il porte
            // le panneau cheminée du salon.
            CloisonHorizontale(p, s, zCloison, "Cloison bar/cuisine (image mur)",
                false, (-12f, -1.4f), (1.4f, 7f), (10f, 12f));
            CloisonPartielle(p, s, 1.4f, zCloison, s.DemiP,
                             "Cloison bar/cuisine verticale (image mur)");
            CloisonHorizontale(p, s, -0.5f, "Cloison salon nord (image mur)",
                true, (5.5f, 12f));
            CloisonPartielle(p, s, 5.5f, -s.DemiP, -0.5f,
                             "Cloison salon ouest (image mur)", -3.2f);

            // Bar nord-ouest : panneau étagères/chopes au mur nord,
            // comptoir volumétrique devant, tavernier derrière.
            var matBar = PaletteArtP2.Materiau("P2_TaverneBar",
                "taverne_bar", Vector2.one);
            PaletteArtP2.Panneau(p, "Bar et étagères de chopes (image)",
                new Vector3(-5.6f, 1.95f, s.DemiP - 0.28f), 180f, 9.5f, 3.9f,
                matBar, true);
            Comptoir(p, s, "Comptoir de taverne (planches)",
                     new Vector3(-5.6f, 0f, 4.6f), 8.6f, 0f);
            PaletteArtP2.LumiereChaude(p, "Lanterne du bar (chaude)",
                new Vector3(-5.6f, 3.1f, 4.6f),
                new Color(1f, 0.72f, 0.44f), 2.6f, 11f);
            OutilsPoseT1.ModeleExistant(p, "Tonneau du bar (PolyHaven CC0)",
                TonneauFbx, new Vector3(-11f, 0f, 5.9f), 1.0f, 30f, null);
            OutilsPoseT1.ModeleExistant(p, "Tonneau du bar (PolyHaven CC0)",
                TonneauFbx, new Vector3(-9.9f, 0f, 6.1f), 0.92f, 120f, null);
            OutilsPoseT1.ModeleExistant(p, "Caisse du bar (PolyHaven CC0)",
                CaisseFbx, new Vector3(-0.6f, 0f, 6.1f), 0.9f, -15f, null);

            // Cuisine nord-est : foyer de cuisson image au mur est,
            // table de travail, réserve tonneaux/caisses au nord.
            var matCuisine = PaletteArtP2.Materiau("P2_TaverneCuisine",
                "taverne_cuisine", Vector2.one,
                new Color(0.30f, 0.15f, 0.06f));
            PaletteArtP2.Panneau(p, "Foyer de cuisine (image)",
                new Vector3(s.DemiL - 0.28f, 1.85f, 4.9f), -90f, 4.2f, 3.7f,
                matCuisine, true);
            OutilsPoseT1.Boite(p, "Âtre de cuisine (pierre)",
                new Vector3(s.DemiL - 0.95f, 0.14f, 4.9f),
                new Vector3(1.15f, 0.28f, 4.0f), s.Pierre);
            PaletteArtP2.LumiereChaude(p, "Lumière du foyer cuisine",
                new Vector3(s.DemiL - 1.9f, 1.3f, 4.9f),
                new Color(1f, 0.60f, 0.32f), 2.8f, 10f);
            TableBancs(p, s, new Vector3(5.6f, 0f, 5.2f), 90f);
            OutilsPoseT1.ModeleExistant(p, "Tonneau cuisine (PolyHaven CC0)",
                TonneauFbx, new Vector3(3.2f, 0f, 6.1f), 0.95f, 60f, null);
            OutilsPoseT1.ModeleExistant(p, "Caisse cuisine (PolyHaven CC0)",
                CaisseFbx, new Vector3(8.6f, 0f, 6.1f), 0.9f, 20f, null);
            OutilsPoseT1.ModeleExistant(p, "Caisse cuisine (PolyHaven CC0)",
                CaisseFbx, new Vector3(3.4f, 0f, 3.8f), 0.85f, -35f, null);

            // Grande salle : tapis vert/or, 4 tables variées hors
            // couloir central (x -1,6..1,6 libre porte -> bar).
            var matTapis = PaletteArtP2.Materiau("P2_TaverneTapis",
                "taverne_tapis", Vector2.one);
            Tapis(p, "Tapis de taverne vert et or (image)", matTapis,
                  new Vector3(-6.4f, 0f, -1.6f), 7.5f, 5.2f);
            TableBancs(p, s, new Vector3(-6.4f, 0f, -1.6f), 0f);
            TableBancs(p, s, new Vector3(-9.6f, 0f, 1.2f), 14f);
            TableBancs(p, s, new Vector3(-4.2f, 0f, -4.9f), -10f);
            TableBancs(p, s, new Vector3(3.4f, 0f, 0.9f), 8f);
            PaletteArtP2.LumiereChaude(p, "Lanterne de grande salle",
                new Vector3(-4.5f, 3.2f, -1.6f),
                new Color(1f, 0.74f, 0.46f), 2.4f, 12f);
            OutilsPoseT1.ModeleExistant(p, "Tonneau salle (PolyHaven CC0)",
                TonneauFbx, new Vector3(-11f, 0f, -6f), 0.95f, 45f, null);
            OutilsPoseT1.ModeleExistant(p, "Caisse salle (PolyHaven CC0)",
                CaisseFbx, new Vector3(-9.9f, 0f, -6.2f), 0.85f, 10f, null);

            // Salon sud-est : bibliothèque/bouclier image au mur est,
            // cheminée image sur la cloison nord du salon, table.
            var matSalon = PaletteArtP2.Materiau("P2_TaverneSalon",
                "taverne_salon", Vector2.one);
            PaletteArtP2.Panneau(p, "Bibliothèque du salon (image)",
                new Vector3(s.DemiL - 0.28f, 1.95f, -3.6f), -90f, 5.4f, 3.9f,
                matSalon, true);
            var matCheminee = PaletteArtP2.Materiau("P2_TaverneCheminee",
                "auberge_cheminee", Vector2.one,
                new Color(0.28f, 0.15f, 0.07f));
            PaletteArtP2.Panneau(p, "Cheminée du salon (image)",
                new Vector3(8.8f, 1.85f, -0.78f), 180f, 4.0f, 3.7f,
                matCheminee, true);
            OutilsPoseT1.Boite(p, "Âtre du salon (pierre)",
                new Vector3(8.8f, 0.14f, -1.45f),
                new Vector3(3.8f, 0.28f, 1.1f), s.Pierre);
            PaletteArtP2.LumiereChaude(p, "Lumière de cheminée du salon",
                new Vector3(8.8f, 1.3f, -2.2f),
                new Color(1f, 0.62f, 0.34f), 2.8f, 10f);
            Tapis(p, "Tapis du salon (image)", matTapis,
                  new Vector3(8.6f, 0f, -4.4f), 5.6f, 4.2f);
            TableBancs(p, s, new Vector3(8.6f, 0f, -4.4f), 0f);

            Ancrage(p, "interieur_taverne", "spawn_entree_taverne",
                TypeAncrage.SpawnJoueur, new Vector3(0f, 0f, -s.DemiP + 3.6f),
                0f, "entrée sud, couloir libre vers le bar");
            Ancrage(p, "interieur_taverne", "pnj_tavernier",
                TypeAncrage.Pnj, new Vector3(-5.6f, 0f, 5.55f), 180f,
                "derrière le comptoir du bar");
            Ancrage(p, "interieur_taverne", "pnj_marchand",
                TypeAncrage.Pnj, new Vector3(-3.2f, 0f, 3.5f), 0f,
                "devant le comptoir (Godot : marchand à la taverne)");
            Ancrage(p, "interieur_taverne", "pnj_voyageur",
                TypeAncrage.Pnj, new Vector3(-8.9f, 0f, -3.1f), 35f,
                "près de sa table, groupe ouest (Godot)");
            Ancrage(p, "interieur_taverne", "poi_bar",
                TypeAncrage.PointInteret, new Vector3(-5.6f, 0f, 3.6f), 0f,
                "comptoir du bar, rumeurs du tavernier");
            Ancrage(p, "interieur_taverne", "poi_cuisine",
                TypeAncrage.PointInteret, new Vector3(8.5f, 0f, 4.9f), 90f,
                "cuisine/réserve nord-est");
            Ancrage(p, "interieur_taverne", "poi_salon",
                TypeAncrage.PointInteret, new Vector3(8.6f, 0f, -3.2f), 0f,
                "salon cheminée sud-est");
            Ancrage(p, "interieur_taverne", "portail_sortie_ville",
                TypeAncrage.Portail, new Vector3(0f, 0f, -s.DemiP - 0.9f), 180f,
                "sortie vers la place de ville", "ville",
                "spawn_devant_taverne");
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            return p.gameObject;
        }

        // ---------------------------------------------------------------
        // Musée 20x12 m, pièce unique comme Godot (448x256) : 4 vitrines
        // au mur nord, tableaux entre, archives latérales, tapis lune
        // central libre, bancs, lumière froide de vitrine + chaudes.
        public static GameObject ConstruireContenuMusee()
        {
            var s = PoserSocle("Art P2 — Intérieur musée (vitrines, "
                               + "archives, tapis lune — designs images)",
                               "interieur_musee", 20f, 12f,
                               "musee_mur", "musee_sol",
                               new Vector2(4f, 3f));
            Transform p = s.Racine;

            var matVitrine = PaletteArtP2.Materiau("P2_MuseeVitrine",
                "musee_vitrine", Vector2.one);
            foreach (float x in new[] { -7.5f, -2.5f, 2.5f, 7.5f })
            {
                PaletteArtP2.Panneau(p, "Vitrine du musée (image)",
                    new Vector3(x, 1.9f, s.DemiP - 0.28f), 180f, 3.6f, 3.8f,
                    matVitrine, true);
                OutilsPoseT1.Boite(p, "Socle de vitrine (bois sombre)",
                    new Vector3(x, 0.35f, s.DemiP - 0.85f),
                    new Vector3(3.4f, 0.7f, 0.9f), s.BoisSombre);
            }
            var matTableau = PaletteArtP2.Materiau("P2_MuseeTableau",
                "musee_tableau", Vector2.one);
            foreach (float x in new[] { -5f, 5f })
                PaletteArtP2.Panneau(p, "Tableau du musée (image)",
                    new Vector3(x, 2.6f, s.DemiP - 0.30f), 180f, 1.7f, 1.7f,
                    matTableau, false);
            var matArchives = PaletteArtP2.Materiau("P2_MuseeArchives",
                "musee_archives", Vector2.one);
            PaletteArtP2.Panneau(p, "Archives du musée ouest (image)",
                new Vector3(-s.DemiL + 0.28f, 1.95f, 0.6f), 90f, 6.4f, 3.9f,
                matArchives, true);
            PaletteArtP2.Panneau(p, "Archives du musée est (image)",
                new Vector3(s.DemiL - 0.28f, 1.95f, 0.6f), -90f, 6.4f, 3.9f,
                matArchives, true);
            OutilsPoseT1.Boite(p, "Comptoir d'archives ouest (planches)",
                new Vector3(-s.DemiL + 1.1f, 0.47f, 0.6f),
                new Vector3(1.0f, 0.94f, 5.6f), s.Planches);
            OutilsPoseT1.Boite(p, "Comptoir d'archives est (planches)",
                new Vector3(s.DemiL - 1.1f, 0.47f, 0.6f),
                new Vector3(1.0f, 0.94f, 5.6f), s.Planches);

            var matTapis = PaletteArtP2.Materiau("P2_MuseeTapis",
                "musee_tapis", Vector2.one, default(Color), true);
            Tapis(p, "Tapis lune du musée (image détourée)", matTapis,
                  new Vector3(0f, 0f, -0.4f), 6.2f, 6.2f);
            BancSobre(p, s, new Vector3(-4.4f, 0f, -2.6f), 0f);
            BancSobre(p, s, new Vector3(4.4f, 0f, -2.6f), 0f);
            PaletteArtP2.LumiereChaude(p, "Lumière froide des vitrines",
                new Vector3(0f, 3.2f, 3.4f),
                new Color(0.82f, 0.88f, 1f), 1.9f, 12f);
            PaletteArtP2.LumiereChaude(p, "Lanterne musée ouest",
                new Vector3(-6.5f, 3.0f, -1.5f),
                new Color(1f, 0.74f, 0.46f), 1.5f, 10f);
            PaletteArtP2.LumiereChaude(p, "Lanterne musée est",
                new Vector3(6.5f, 3.0f, -1.5f),
                new Color(1f, 0.74f, 0.46f), 1.5f, 10f);
            OutilsPoseT1.ModeleExistant(p, "Caisse du musée (PolyHaven CC0)",
                CaisseFbx, new Vector3(-8.9f, 0f, -4.9f), 0.85f, 20f, null);
            OutilsPoseT1.ModeleExistant(p, "Caisse du musée (PolyHaven CC0)",
                CaisseFbx, new Vector3(8.9f, 0f, -4.9f), 0.85f, -25f, null);

            Ancrage(p, "interieur_musee", "spawn_entree_musee",
                TypeAncrage.SpawnJoueur, new Vector3(0f, 0f, -s.DemiP + 3.6f),
                0f, "entrée sud, face aux vitrines");
            Ancrage(p, "interieur_musee", "pnj_conservateur",
                TypeAncrage.Pnj, new Vector3(5.2f, 0f, 2.6f), -30f,
                "près des vitrines nord-est");
            Ancrage(p, "interieur_musee", "poi_vitrines",
                TypeAncrage.PointInteret, new Vector3(0f, 0f, 3.6f), 0f,
                "vitrines des découvertes");
            Ancrage(p, "interieur_musee", "portail_sortie_ville",
                TypeAncrage.Portail, new Vector3(0f, 0f, -s.DemiP - 0.9f), 180f,
                "sortie vers le quartier du Savoir", "ville",
                "spawn_devant_musee");
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            return p.gameObject;
        }

        // ---------------------------------------------------------------
        // Mairie 18x12 m, pièce unique comme Godot (368x224) : bureau
        // du maire nord, archives latérales, cheminée, longue table
        // sur tapis bleu médaillon, clerc des archives.
        public static GameObject ConstruireContenuMairie()
        {
            var s = PoserSocle("Art P2 — Intérieur mairie (bureau, "
                               + "archives, cheminée — designs images)",
                               "interieur_mairie", 18f, 12f,
                               "mairie_mur", "mairie_sol",
                               new Vector2(4f, 3f));
            Transform p = s.Racine;

            var matBureau = PaletteArtP2.Materiau("P2_MairieBureau",
                "mairie_bureau", Vector2.one);
            PaletteArtP2.Panneau(p, "Bureau du maire et bannière (image)",
                new Vector3(-2.6f, 1.95f, s.DemiP - 0.28f), 180f, 6.2f, 3.9f,
                matBureau, true);
            Comptoir(p, s, "Bureau du maire (planches)",
                     new Vector3(-2.6f, 0f, s.DemiP - 1.7f), 5.4f, 0f);
            var matCheminee = PaletteArtP2.Materiau("P2_MairieCheminee",
                "mairie_cheminee", Vector2.one,
                new Color(0.28f, 0.15f, 0.07f));
            PaletteArtP2.Panneau(p, "Cheminée de la mairie (image)",
                new Vector3(4.6f, 1.85f, s.DemiP - 0.28f), 180f, 4.2f, 3.7f,
                matCheminee, true);
            OutilsPoseT1.Boite(p, "Âtre de la mairie (pierre)",
                new Vector3(4.6f, 0.14f, s.DemiP - 0.95f),
                new Vector3(4.0f, 0.28f, 1.15f), s.Pierre);
            PaletteArtP2.LumiereChaude(p, "Lumière de cheminée mairie",
                new Vector3(4.6f, 1.3f, s.DemiP - 1.9f),
                new Color(1f, 0.62f, 0.34f), 2.8f, 10f);
            var matArchives = PaletteArtP2.Materiau("P2_MairieArchives",
                "mairie_archives", Vector2.one);
            PaletteArtP2.Panneau(p, "Archives de la mairie ouest (image)",
                new Vector3(-s.DemiL + 0.28f, 1.95f, 0.4f), 90f, 6.0f, 3.9f,
                matArchives, true);
            PaletteArtP2.Panneau(p, "Archives de la mairie est (image)",
                new Vector3(s.DemiL - 0.28f, 1.95f, 0.4f), -90f, 6.0f, 3.9f,
                matArchives, true);
            var matTapis = PaletteArtP2.Materiau("P2_MairieTapis",
                "mairie_tapis", Vector2.one);
            Tapis(p, "Tapis bleu médaillon (image)", matTapis,
                  new Vector3(0f, 0f, -0.6f), 6.8f, 5.4f);
            TableBancs(p, s, new Vector3(0f, 0f, -0.6f), 0f);
            PaletteArtP2.LumiereChaude(p, "Lanterne de la mairie",
                new Vector3(0f, 3.2f, -0.6f),
                new Color(1f, 0.74f, 0.46f), 2.2f, 11f);
            OutilsPoseT1.ModeleExistant(p, "Caisse des archives (PolyHaven CC0)",
                CaisseFbx, new Vector3(-7.9f, 0f, -4.9f), 0.9f, 15f, null);
            OutilsPoseT1.ModeleExistant(p, "Tonneau mairie (PolyHaven CC0)",
                TonneauFbx, new Vector3(7.9f, 0f, -4.9f), 0.9f, 70f, null);

            Ancrage(p, "interieur_mairie", "spawn_entree_mairie",
                TypeAncrage.SpawnJoueur, new Vector3(0f, 0f, -s.DemiP + 3.6f),
                0f, "entrée sud, face au bureau du maire");
            Ancrage(p, "interieur_mairie", "pnj_clerc",
                TypeAncrage.Pnj, new Vector3(1.6f, 0f, 3.9f), -25f,
                "clerc des archives, près du bureau");
            Ancrage(p, "interieur_mairie", "poi_cheminee",
                TypeAncrage.PointInteret, new Vector3(4.6f, 0f, 3.9f), 0f,
                "cheminée de la mairie (émetteur feu)");
            Ancrage(p, "interieur_mairie", "poi_bureau",
                TypeAncrage.PointInteret, new Vector3(-2.6f, 0f, 2.9f), 0f,
                "bureau du maire, registres et sceau");
            Ancrage(p, "interieur_mairie", "portail_sortie_ville",
                TypeAncrage.Portail, new Vector3(0f, 0f, -s.DemiP - 0.9f), 180f,
                "sortie vers la place de ville", "ville",
                "spawn_devant_mairie");
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            return p.gameObject;
        }

        // ---------------------------------------------------------------
        // Maison 14x10 m, pièce unique comme Godot (320x192) : cheminée
        // nord, lit ouest, cuisine est, table sur tapis carreaux,
        // habitante près de la table, lumière chaude contenue.
        public static GameObject ConstruireContenuMaison()
        {
            var s = PoserSocle("Art P2 — Intérieur maison (cheminée, lit, "
                               + "cuisine, table — designs images)",
                               "interieur_maison", 14f, 10f,
                               "maison_mur", "maison_sol",
                               new Vector2(3f, 2f));
            Transform p = s.Racine;

            var matCheminee = PaletteArtP2.Materiau("P2_MaisonCheminee",
                "maison_cheminee", Vector2.one,
                new Color(0.28f, 0.15f, 0.07f));
            PaletteArtP2.Panneau(p, "Cheminée de la maison (image)",
                new Vector3(0.6f, 1.85f, s.DemiP - 0.28f), 180f, 4.2f, 3.7f,
                matCheminee, true);
            OutilsPoseT1.Boite(p, "Âtre de la maison (pierre)",
                new Vector3(0.6f, 0.14f, s.DemiP - 0.95f),
                new Vector3(4.0f, 0.28f, 1.15f), s.Pierre);
            PaletteArtP2.LumiereChaude(p, "Lumière de cheminée maison",
                new Vector3(0.6f, 1.3f, s.DemiP - 1.9f),
                new Color(1f, 0.62f, 0.34f), 2.6f, 9f);
            var matLit = PaletteArtP2.Materiau("P2_MaisonLit",
                "maison_lit", Vector2.one);
            PaletteArtP2.Panneau(p, "Lit de la maison (image)",
                new Vector3(-s.DemiL + 0.28f, 1.35f, 1.6f), 90f, 3.2f, 2.7f,
                matLit, true);
            OutilsPoseT1.Boite(p, "Cadre de lit (bois sombre)",
                new Vector3(-s.DemiL + 1.7f, 0.34f, 1.6f),
                new Vector3(2.6f, 0.68f, 1.8f), s.BoisSombre);
            OutilsPoseT1.Boite(p, "Matelas et courtepointe bleue (tapis maison)",
                new Vector3(-s.DemiL + 1.7f, 0.78f, 1.6f),
                new Vector3(2.5f, 0.22f, 1.7f),
                PaletteArtP2.Materiau("P2_MaisonTapis",
                    "maison_tapis", Vector2.one));
            var matCuisine = PaletteArtP2.Materiau("P2_MaisonCuisine",
                "maison_cuisine", Vector2.one);
            PaletteArtP2.Panneau(p, "Cuisine de la maison (image)",
                new Vector3(s.DemiL - 0.28f, 1.9f, 1.4f), -90f, 4.6f, 3.8f,
                matCuisine, true);
            Comptoir(p, s, "Comptoir de cuisine (planches)",
                     new Vector3(s.DemiL - 1.15f, 0f, 1.4f), 4.2f, 90f);
            var matTapis = PaletteArtP2.Materiau("P2_MaisonTapis",
                "maison_tapis", Vector2.one);
            Tapis(p, "Tapis carreaux de la maison (image)", matTapis,
                  new Vector3(1.8f, 0f, -1.8f), 5.4f, 4.0f);
            TableBancs(p, s, new Vector3(1.8f, 0f, -1.8f), 0f);
            PaletteArtP2.LumiereChaude(p, "Lanterne de la maison",
                new Vector3(0.5f, 3.0f, -0.6f),
                new Color(1f, 0.74f, 0.46f), 2.0f, 10f);
            OutilsPoseT1.ModeleExistant(p, "Tonneau maison (PolyHaven CC0)",
                TonneauFbx, new Vector3(-6f, 0f, -3.9f), 0.9f, 40f, null);
            OutilsPoseT1.ModeleExistant(p, "Caisse maison (PolyHaven CC0)",
                CaisseFbx, new Vector3(6f, 0f, -3.9f), 0.85f, -20f, null);

            Ancrage(p, "interieur_maison", "spawn_entree_maison",
                TypeAncrage.SpawnJoueur, new Vector3(0f, 0f, -s.DemiP + 3.2f),
                0f, "entrée sud, face à la cheminée");
            Ancrage(p, "interieur_maison", "pnj_habitante",
                TypeAncrage.Pnj, new Vector3(-0.9f, 0f, -1.9f), 70f,
                "près de la table, accueil de la maison");
            Ancrage(p, "interieur_maison", "poi_cheminee",
                TypeAncrage.PointInteret, new Vector3(0.6f, 0f, 2.6f), 0f,
                "coin du feu");
            Ancrage(p, "interieur_maison", "portail_sortie_ville",
                TypeAncrage.Portail, new Vector3(0f, 0f, -s.DemiP - 0.9f), 180f,
                "sortie vers la rue ouest", "ville",
                "spawn_devant_maison");
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            return p.gameObject;
        }
    }
}
