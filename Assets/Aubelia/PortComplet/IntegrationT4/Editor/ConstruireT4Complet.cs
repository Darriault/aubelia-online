// Aubelia Online — T4 Intégration, builder unique (2026-12-15, local).
// Menu Aubelia > T4 > Construire T4 complet jouable :
//   1. T3 complet d'abord (builder unique T3, idempotent : ville,
//      forêt, Falaises, Crypte, Mines 1-50 jouables 11->35) —
//      l'Acte II part du portail élémentaire de la forêt, il doit
//      exister avec ses systèmes ;
//   2. les 18 cartes du monde élémentaire (6 principales + 12
//      branches, 384 ancrages) : scène neuve par carte, builder
//      Monde T4, pose des systèmes d'intégration (PoseSystemesT4 :
//      AssembleurT1-T4, bootstraps extensions, directeurs, pont,
//      physique, audio), sauvegarde T4<Nom>.unity ;
//   3. forêt rouverte, racine T4 additive (portail élémentaire
//      Acte II : boss Mines 50 + spécialisation + niveau 35 +
//      accordage de rosée) ;
//   4. ville rouverte, racine T4 additive légère (continuité) ;
//   5. les 27 scènes (9 base T3 + 18 T4) inscrites aux
//      BuildSettings, sans doublon.
// Idempotent : racines Monde et intégration remplacées, placements
// de Dave hors de ces racines intacts, aucun fichier T1/T2/T3/T4
// modifié. Aucun transfert PC dans ce lot : T1 attend le verdict
// Play de Dave, T2/T3/T4 ne se transféreront qu'après, à son
// signal. Unity absent de la VM : jamais exécuté ici, verdict Play
// sur le PC de Dave.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aubelia.PortComplet.IntegrationT3.Editor;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.Monde.T2;
using Aubelia.PortComplet.Monde.T3;
using Aubelia.PortComplet.Monde.T4;
using Aubelia.PortComplet.Monde.T4.Editor;

namespace Aubelia.PortComplet.IntegrationT4.Editor
{
    public static class ConstruireT4Complet
    {
        [MenuItem("Aubelia/T4/Construire T4 complet jouable")]
        public static void Construire()
        {
            var bilan = new List<string>();

            // 1. Base T3 jouable (ville -> Mines 50), idempotente.
            ConstruireT3Complet.Construire();
            bilan.Add("base T3 complète reconstruite");

            // 2. Les 18 cartes élémentaires, systèmes T1-T4 posés.
            foreach (var carte in DonneesMondeT4.Toutes)
                bilan.Add(ConstruireCarte(carte));

            // 3. Forêt additive : ouverture du portail élémentaire.
            bilan.Add(PoserAdditif(DonneesAncragesT2.SceneForet,
                                   () => PoseSystemesT4.PoserForet(),
                                   "forêt"));
            // 4. Ville additive : continuité de sauvegarde Acte II.
            bilan.Add(PoserAdditif(ConstruireT1VilleAbords.CheminScene,
                                   () => PoseSystemesT4.PoserVille(),
                                   "ville"));

            bilan.Add(InscrireBuildSettings());
            AssetDatabase.SaveAssets();
            Debug.Log("[T4/Intégration] T4 complet jouable construit : "
                      + string.Join(" | ", bilan.ToArray())
                      + ". Play depuis T1VilleAbords (caméra basse), "
                      + "Acte II par le portail élémentaire de la "
                      + "forêt (boss Mines 50 + spécialisation + "
                      + "niveau 35 + accordage de rosée), checklist "
                      + "Docs/port-complet-20261215/t4-integration.md "
                      + "(après verdicts T1/T2/T3).");
        }

        static string ConstruireCarte(ZoneElementaireMondeT4 carte)
        {
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConstruireMondeT4.ConstruireContenu(carte);
            Physics.SyncTransforms();
            string pose = PoseSystemesT4.PoserCarte(carte);
            string chemin = DonneesMondeT4.DossierScenes + carte.Scene
                            + ".unity";
            Directory.CreateDirectory(Path.GetDirectoryName(chemin));
            EditorSceneManager.SaveScene(scene, chemin);
            return carte.Nom + " (" + carte.Scene + ") sauvée ("
                   + pose + ")";
        }

        static string PoserAdditif(string cheminScene,
                                   System.Func<string> poser,
                                   string nom)
        {
            if (!File.Exists(cheminScene))
                return nom + " : scène absente (défaut, builder T3 "
                       + "sans scène — voir console T3)";
            EditorSceneManager.OpenScene(cheminScene, OpenSceneMode.Single);
            string pose = poser();
            EditorSceneManager.SaveScene(
                EditorSceneManager.GetActiveScene(), cheminScene);
            return nom + " additive (" + pose + ")";
        }

        static string InscrireBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(
                EditorBuildSettings.scenes);
            int ajoutees = 0;
            var chemins = new List<string>
            {
                ConstruireT1VilleAbords.CheminScene,
                DonneesAncragesT2.SceneForet,
                DonneesAncragesT2.SceneFalaises,
                DonneesAncragesT2.SceneCrypte,
            };
            chemins.AddRange(DonneesMinesT3.ScenesTranches);
            foreach (var carte in DonneesMondeT4.Toutes)
                chemins.Add(DonneesMondeT4.DossierScenes + carte.Scene
                            + ".unity");
            foreach (string chemin in chemins)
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
            return "BuildSettings : " + ajoutees + " scène(s) ajoutée(s), "
                   + scenes.Count + " au total (27 attendues : 9 base "
                   + "T3 + 18 cartes T4)";
        }
    }
}
