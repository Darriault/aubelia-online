// Aubelia Online — T2 Intégration, builder unique (2026-12-15, local).
// Menu Aubelia > T2 > Construire T2 complet jouable :
//   1. forêt / Falaises / Crypte : scène neuve, builder Monde T2
//      (ConstruireContenu), pose des systèmes d'intégration
//      (PoseSystemesT2), sauvegarde T2Foret/T2Falaises/T2Crypte ;
//   2. ville/Abords : scène T1 existante rouverte (ou construite par
//      le builder T1 si absente), racine T2 additive posée
//      (AssembleurT2 + pont ville + transition Abords -> forêt),
//      rien du T1 remplacé ;
//   3. les 4 scènes ajoutées aux BuildSettings (LoadScene par nom
//      des transitions), scènes existantes conservées.
// Idempotent : racines Monde et intégration remplacées à chaque
// lancement, placements de Dave dans l'éditeur hors de ces racines
// intacts. Aucun transfert PC dans ce lot : T1 attend le verdict de
// Dave, T2 ne se transférera qu'après, à son signal. Unity absent de
// la VM : jamais exécuté ici, verdict Play sur le PC de Dave.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aubelia.PortComplet.IntegrationT1.Editor;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.Monde.T2;
using Aubelia.PortComplet.Monde.T2.Editor;

namespace Aubelia.PortComplet.IntegrationT2.Editor
{
    public static class ConstruireT2Complet
    {
        [MenuItem("Aubelia/T2/Construire T2 complet jouable")]
        public static void Construire()
        {
            var bilan = new List<string>();
            bilan.Add(ConstruireZone("foret", DonneesAncragesT2.SceneForet,
                                     () => ConstruireForetT2.ConstruireContenu()));
            bilan.Add(ConstruireZone("falaises",
                                     DonneesAncragesT2.SceneFalaises,
                                     () => ConstruireFalaisesT2.ConstruireContenu()));
            bilan.Add(ConstruireZone("crypte", DonneesAncragesT2.SceneCrypte,
                                     () => ConstruireCrypteT2.ConstruireContenu()));
            bilan.Add(ConstruireVille());
            bilan.Add(InscrireBuildSettings());
            AssetDatabase.SaveAssets();
            Debug.Log("[T2/Intégration] T2 complet jouable construit : " +
                      string.Join(" | ", bilan.ToArray()) +
                      ". Play depuis T1VilleAbords (caméra basse), " +
                      "checklist Docs/port-complet-20261215/" +
                      "t2-integration.md (après verdict T1).");
        }

        static string ConstruireZone(string zone, string cheminScene,
                                     System.Func<GameObject> construireMonde)
        {
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            construireMonde();
            Physics.SyncTransforms();
            string pose = PoseSystemesT2.PoserZone(zone);
            Directory.CreateDirectory(Path.GetDirectoryName(cheminScene));
            EditorSceneManager.SaveScene(scene, cheminScene);
            return zone + " sauvée (" + pose + ")";
        }

        static string ConstruireVille()
        {
            string chemin = ConstruireT1VilleAbords.CheminScene;
            if (File.Exists(chemin))
                EditorSceneManager.OpenScene(chemin, OpenSceneMode.Single);
            else
            {
                // Scène T1 absente : le builder T1 la construit et la
                // sauvegarde, elle reste ouverte pour la pose additive.
                ConstruireSceneT1Complete.Construire();
                if (!File.Exists(chemin))
                    return "ville : builder T1 sans scène (défaut, " +
                           "voir console T1)";
            }
            string pose = PoseSystemesT2.PoserVille();
            EditorSceneManager.SaveScene(
                EditorSceneManager.GetActiveScene(), chemin);
            return "ville/Abords additive (" + pose + ")";
        }

        static string InscrireBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(
                EditorBuildSettings.scenes);
            int ajoutees = 0;
            foreach (string chemin in new[]
                     {
                         ConstruireT1VilleAbords.CheminScene,
                         DonneesAncragesT2.SceneForet,
                         DonneesAncragesT2.SceneFalaises,
                         DonneesAncragesT2.SceneCrypte,
                     })
            {
                bool presente = false;
                foreach (var s in scenes)
                    if (s.path == chemin) presente = true;
                if (!presente)
                {
                    scenes.Add(new EditorBuildSettingsScene(chemin, true));
                    ajoutees++;
                }
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            return "BuildSettings : " + ajoutees + " scène(s) ajoutée(s), " +
                   scenes.Count + " au total";
        }
    }
}
