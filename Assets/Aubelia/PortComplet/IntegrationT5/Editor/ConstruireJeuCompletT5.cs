// Aubelia Online — T5 Intégration finale, builder du jeu complet
// (2026-12-15, local, aucun transfert : verdicts T1-T4 d'abord,
// un signal explicite de Dave par tranche).
// Menu Aubelia > T5 > Construire jeu complet T1-T5 jouable :
//   1. base T4 complète d'abord (builder unique T4, idempotent :
//      ville/Abords, forêt/Falaises/Crypte, Mines 1-50, 18 cartes
//      élémentaires, systèmes T1-T4) ;
//   2. racine additive T5 posée dans les 27 scènes de jeu
//      (AssembleurT5, pont éveil/contrats/sauvegarde v5/audio,
//      fenêtres U/P) sans reconstruire aucun monde ;
//   3. scène d'accueil neuve (cinématique → menu → sélection →
//      ville) ;
//   4. BuildSettings : accueil en premier, puis les 27 scènes,
//      sans doublon.
// Intégration art (2026-12-15) : variantes nature volumétrique
// LOD régénérées avant la base (meshes/matériaux NatureP1 à jour,
// les builders T1/T2 posent ensuite les LODGroup), intérieurs
// Art P2 auberge/forge construits + socle jouable + racine T5
// (contexte Auberge/Ville), BuildSettings accueil + 29 scènes de
// jeu (27 + 2 intérieurs).
// Idempotent : racines Monde/intégration remplacées par leurs
// builders, placements de Dave hors racines intacts, aucun fichier
// T1-T4 ni des lots T5 modifié. Unity absent de la VM : jamais
// exécuté ici, aucun Play/build prétendu, verdict sur le PC de Dave.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aubelia.PortComplet.IntegrationT4.Editor;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.Monde.T2;
using Aubelia.PortComplet.Monde.T3;
using Aubelia.PortComplet.Monde.T4;
using Aubelia.PortComplet.PhysiqueAudio.T5;
using Aubelia.PortComplet.IntegrationArt;
using Aubelia.PortComplet.IntegrationArt.Editor;
using Aubelia.PortComplet.Monde.ArtP2.Editor;
using Aubelia.PortComplet.Monde.NatureP1.Editor;
using Aubelia.PortComplet.Monde.GrandsDecors.Editor;

namespace Aubelia.PortComplet.IntegrationT5.Editor
{
    public static class ConstruireJeuCompletT5
    {
        public const string CheminSceneAccueil =
            "Assets/Scenes/PortComplet/T5Accueil.unity";

        /// <summary>Rebuild ciblé nuit 2026-12-16 : accueil (image
        /// menu sans UI) + intérieurs auberge/forge (porte, tables,
        /// lumière), sans reconstruire les 27 scènes de jeu. Laisse
        /// l'auberge ouverte pour Play immédiat.</summary>
        [MenuItem("Aubelia/T5/Reconstruire accueil et intérieurs")]
        public static void ConstruireAccueilInterieurs()
        {
            var bilan = new List<string>
            {
                ConstruireAccueil(),
                ConstruireInterieur(
                    ConstruireInterieursP2.SceneForge,
                    "interieur_forge", ContexteMusiqueT5.Silence,
                    "intérieur forge"),
                ConstruireInterieur(
                    ConstruireInterieursP2.SceneAuberge,
                    "interieur_auberge", ContexteMusiqueT5.Auberge,
                    "intérieur auberge"),
                ConstruireInterieur(
                    ConstruireInterieursP2.SceneTaverne,
                    "interieur_taverne", ContexteMusiqueT5.Auberge,
                    "intérieur taverne"),
                ConstruireInterieur(
                    ConstruireInterieursP2.SceneMusee,
                    "interieur_musee", ContexteMusiqueT5.Auberge,
                    "intérieur musée"),
                ConstruireInterieur(
                    ConstruireInterieursP2.SceneMairie,
                    "interieur_mairie", ContexteMusiqueT5.Auberge,
                    "intérieur mairie"),
                ConstruireInterieur(
                    ConstruireInterieursP2.SceneMaison,
                    "interieur_maison", ContexteMusiqueT5.Auberge,
                    "intérieur maison"),
                InscrireBuildSettings(),
            };
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(
                ConstruireInterieursP2.SceneAuberge,
                OpenSceneMode.Single);
            Debug.Log("[T5/Intégration] Accueil + intérieurs "
                      + "reconstruits : "
                      + string.Join(" | ", bilan.ToArray())
                      + ". Play dans InterieurAuberge (porte sud, "
                      + "tables, lumière chaude), F9 = capture.");
        }

        [MenuItem("Aubelia/T5/Construire jeu complet T1-T5 jouable")]
        public static void Construire()
        {
            var bilan = new List<string>();

            // 0. Nature volumétrique LOD : régénérer les variantes
            // (18 meshes x 3 LOD + matériaux instancing) avant que
            // les builders ville/forêt ne les posent.
            NatureVolumetriqueP1.MenuRegenerer();
            bilan.Add("variantes nature LOD régénérées");

            // 1. Base T4 jouable 1→50 (idempotente).
            ConstruireT4Complet.Construire();
            bilan.Add("base T4 complète reconstruite");

            // 1b. Grands décors / verticalité d'exploration
            // (2026-12-16, demande Dave : montagnes/falaises autour
            // des maps, corniches bas/moyen/haut, descentes,
            // secrets) : couche additive idempotente posée APRÈS
            // les mondes (exclusions lues sur les ancrages en
            // scène), AVANT les racines T5. Ne déplace aucun
            // ancrage/placement, place et centres de combat intacts.
            bilan.Add("grands décors : " +
                      ConstruireGrandsDecors.PoserToutesScenes());

            // 2. Racine T5 additive dans chaque scène de jeu.
            foreach (var scene in ScenesJeu())
                bilan.Add(PoserDansScene(scene.chemin, scene.carteId,
                                         scene.calme, scene.nom));

            // 2b. Intérieurs Art P2 visitables : décor, socle T1
            // jouable (joueur/PNJ/portail sortie), racine T5.
            bilan.Add(ConstruireInterieur(
                ConstruireInterieursP2.SceneAuberge,
                "interieur_auberge", ContexteMusiqueT5.Auberge,
                "intérieur auberge"));
            bilan.Add(ConstruireInterieur(
                ConstruireInterieursP2.SceneForge,
                "interieur_forge", ContexteMusiqueT5.Silence,
                "intérieur forge"));
            bilan.Add(ConstruireInterieur(
                ConstruireInterieursP2.SceneTaverne,
                "interieur_taverne", ContexteMusiqueT5.Auberge,
                "intérieur taverne"));
            bilan.Add(ConstruireInterieur(
                ConstruireInterieursP2.SceneMusee,
                "interieur_musee", ContexteMusiqueT5.Auberge,
                "intérieur musée"));
            bilan.Add(ConstruireInterieur(
                ConstruireInterieursP2.SceneMairie,
                "interieur_mairie", ContexteMusiqueT5.Auberge,
                "intérieur mairie"));
            bilan.Add(ConstruireInterieur(
                ConstruireInterieursP2.SceneMaison,
                "interieur_maison", ContexteMusiqueT5.Auberge,
                "intérieur maison"));

            // 3. Scène d'accueil (cinématique → menu → sélection).
            bilan.Add(ConstruireAccueil());

            // 4. BuildSettings : accueil d'abord, 30 scènes.
            bilan.Add(InscrireBuildSettings());
            AssetDatabase.SaveAssets();
            Debug.Log("[T5/Intégration] Jeu complet T1-T5 construit : "
                      + string.Join(" | ", bilan.ToArray())
                      + ". Play depuis T5Accueil (cinématique → menu "
                      + "→ sélection → ville, caméra basse par "
                      + "défaut), éveil niveau 50 par la tournée des "
                      + "éléments (journal L), voie et panneau de "
                      + "contrats touche U, paramètres/crédits P, "
                      + "checklist Docs/port-complet-20261215/"
                      + "JEU-COMPLET-T1-T5.md (après verdicts "
                      + "T1-T4).");
        }

        struct SceneJeu
        {
            public string chemin, carteId, nom;
            public ContexteMusiqueT5 calme;
        }

        static List<SceneJeu> ScenesJeu()
        {
            var scenes = new List<SceneJeu>
            {
                new SceneJeu {
                    chemin = ConstruireT1VilleAbords.CheminScene,
                    carteId = "ville", nom = "ville/Abords",
                    calme = ContexteMusiqueT5.Ville },
                new SceneJeu {
                    chemin = DonneesAncragesT2.SceneForet,
                    carteId = "foret", nom = "forêt",
                    calme = ContexteMusiqueT5.Exploration },
                new SceneJeu {
                    chemin = DonneesAncragesT2.SceneFalaises,
                    carteId = "falaises", nom = "Falaises",
                    calme = ContexteMusiqueT5.Exploration },
                new SceneJeu {
                    chemin = DonneesAncragesT2.SceneCrypte,
                    carteId = "crypte", nom = "Crypte",
                    calme = ContexteMusiqueT5.Silence },
            };
            foreach (string chemin in DonneesMinesT3.ScenesTranches)
                scenes.Add(new SceneJeu {
                    chemin = chemin, carteId = "mines",
                    nom = "Mines " + Path.GetFileNameWithoutExtension(
                        chemin),
                    calme = ContexteMusiqueT5.Silence });
            foreach (var carte in DonneesMondeT4.Toutes)
                scenes.Add(new SceneJeu {
                    chemin = DonneesMondeT4.DossierScenes + carte.Scene
                             + ".unity",
                    carteId = carte.Id, nom = carte.Nom,
                    calme = carte.Id == "sanctuaire_sept"
                        ? ContexteMusiqueT5.Silence
                        : ContexteMusiqueT5.Exploration });
            return scenes;
        }

        static string PoserDansScene(string chemin, string carteId,
                                     ContexteMusiqueT5 calme, string nom)
        {
            if (!File.Exists(chemin))
                return nom + " : scène absente (défaut, builder T4 "
                       + "sans scène — voir console T4)";
            EditorSceneManager.OpenScene(chemin, OpenSceneMode.Single);
            string pose = PoseSystemesT5.PoserSceneJeu(carteId, calme);
            EditorSceneManager.SaveScene(
                EditorSceneManager.GetActiveScene(), chemin);
            return nom + " (" + pose + ")";
        }

        static string ConstruireInterieur(string chemin, string zoneId,
                                          ContexteMusiqueT5 calme,
                                          string nom)
        {
            // Décor Art P2 frais (scène séparée), puis socle jouable
            // et racine T5 dans la même scène, sauvée une fois.
            switch (zoneId)
            {
                case "interieur_forge":
                    ConstruireInterieursP2.ConstruireForge(); break;
                case "interieur_taverne":
                    ConstruireInterieursP2.ConstruireTaverne(); break;
                case "interieur_musee":
                    ConstruireInterieursP2.ConstruireMusee(); break;
                case "interieur_mairie":
                    ConstruireInterieursP2.ConstruireMairie(); break;
                case "interieur_maison":
                    ConstruireInterieursP2.ConstruireMaison(); break;
                default:
                    ConstruireInterieursP2.ConstruireAuberge(); break;
            }
            EditorSceneManager.OpenScene(chemin, OpenSceneMode.Single);
            string socle = PoseSystemesInterieursArt.PoserInterieur(zoneId);
            string pose = PoseSystemesT5.PoserSceneJeu(zoneId, calme);
            EditorSceneManager.SaveScene(
                EditorSceneManager.GetActiveScene(), chemin);
            return nom + " (" + socle + " ; " + pose + ")";
        }

        static string ConstruireAccueil()
        {
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string pose = PoseSystemesT5.PoserAccueil();
            // F9 capture du menu (preuve Play image sans UI,
            // nuit 2026-12-16 : aucune capture possible avant).
            new GameObject("Capture F9 accueil (menu sans UI)")
                .AddComponent<CaptureAubelia>();
            Directory.CreateDirectory(
                Path.GetDirectoryName(CheminSceneAccueil));
            EditorSceneManager.SaveScene(scene, CheminSceneAccueil);
            return "accueil (" + pose + ")";
        }

        static string InscrireBuildSettings()
        {
            var chemins = new List<string> { CheminSceneAccueil };
            foreach (var scene in ScenesJeu()) chemins.Add(scene.chemin);
            chemins.Add(PortailsInterieursArt.CheminSceneAuberge);
            chemins.Add(PortailsInterieursArt.CheminSceneForge);
            chemins.Add(PortailsInterieursArt.CheminSceneTaverne);
            chemins.Add(PortailsInterieursArt.CheminSceneMusee);
            chemins.Add(PortailsInterieursArt.CheminSceneMairie);
            chemins.Add(PortailsInterieursArt.CheminSceneMaison);
            var scenes = new List<EditorBuildSettingsScene>();
            foreach (string chemin in chemins)
                scenes.Add(new EditorBuildSettingsScene(chemin, true));
            // Conserver toute scène hors jeu complet déjà inscrite
            // (prototypes de Dave), après les scènes du jeu.
            foreach (var s in EditorBuildSettings.scenes)
                if (!chemins.Contains(s.path)) scenes.Add(s);
            EditorBuildSettings.scenes = scenes.ToArray();
            return "BuildSettings : accueil + 33 scènes de jeu en "
                   + "tête (27 + 6 intérieurs Art P2), "
                   + scenes.Count + " au total";
        }
    }
}
