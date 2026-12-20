// Aubelia Online — T3 Intégration, builder unique (2026-12-15, local).
// Menu Aubelia > T3 > Construire T3 complet jouable :
//   1. T2 complet d'abord (builder unique T2, idempotent : ville,
//      forêt, Falaises, Crypte jouables 11->20) — la descente T3
//      part de la porte des Mines de la Crypte, elle doit exister
//      avec ses systèmes ;
//   2. 5 tranches des Mines : scène neuve par tranche, builder
//      Monde T3 (10 étages empilés, 576 ancrages au total), pose
//      des systèmes d'intégration (PoseSystemesT3), sauvegarde
//      T3Mines1_10 … T3Mines41_50 ;
//   3. Crypte rouverte, racine T3 additive (gate tranche:T3) ;
//   4. ville rouverte, racine T3 additive légère (continuité) ;
//   5. les 9 scènes inscrites aux BuildSettings.
// Idempotent, MAIS destructif pour les scènes régénérées :
// forêt/Falaises/Crypte (base T2) et les 5 tranches Mines repartent
// d'une scène vide (NewScene) — tout placement manuel de Dave dans
// ces scènes, même hors racines builder, est effacé. Seule la
// ville est rouverte en additif (racines T2/T3 remplacées, le
// reste intact). Copie datée des .unity avant tout rebuild sur le
// PC (audit-tournee-nuit P0-3). Aucun fichier T1/T2 modifié.
// Aucun transfert PC dans ce lot : T1 attend le verdict Play de
// Dave, T2/T3 ne se transféreront qu'après, à son signal. Unity
// absent de la VM : jamais exécuté ici, verdict Play sur le PC.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aubelia.PortComplet.IntegrationT2.Editor;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.Monde.T2;
using Aubelia.PortComplet.Monde.T3;
using Aubelia.PortComplet.Monde.T3.Editor;

namespace Aubelia.PortComplet.IntegrationT3.Editor
{
    public static class ConstruireT3Complet
    {
        [MenuItem("Aubelia/T3/Construire T3 complet jouable")]
        public static void Construire()
        {
            var bilan = new List<string>();

            // 1. Base T2 jouable (ville -> Crypte), idempotente.
            ConstruireT2Complet.Construire();
            bilan.Add("base T2 complète reconstruite");

            // 2. Les 5 tranches des Mines, systèmes T1+T2+T3 posés.
            for (int t = 0; t < 5; t++)
                bilan.Add(ConstruireTranche(t));

            // 3. Crypte additive : ouverture du gate tranche:T3.
            bilan.Add(PoserAdditif(DonneesAncragesT2.SceneCrypte,
                                   () => PoseSystemesT3.PoserCrypte(),
                                   "Crypte"));
            // 4. Ville additive : continuité de sauvegarde Mines.
            bilan.Add(PoserAdditif(ConstruireT1VilleAbords.CheminScene,
                                   () => PoseSystemesT3.PoserVille(),
                                   "ville"));

            bilan.Add(InscrireBuildSettings());
            AssetDatabase.SaveAssets();
            Debug.Log("[T3/Intégration] T3 complet jouable construit : "
                      + string.Join(" | ", bilan.ToArray())
                      + ". Play depuis T1VilleAbords (caméra basse), "
                      + "descente Crypte -> Mines étage 1, checklist "
                      + "Docs/port-complet-20261215/t3-integration.md "
                      + "(après verdicts T1/T2).");
        }

        static string ConstruireTranche(int trancheIndex)
        {
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConstruireMinesT3.ConstruireContenu(trancheIndex);
            Physics.SyncTransforms();
            string pose = PoseSystemesT3.PoserTranche(trancheIndex);
            string chemin = DonneesMinesT3.ScenesTranches[trancheIndex];
            Directory.CreateDirectory(Path.GetDirectoryName(chemin));
            bool sauvee = EditorSceneManager.SaveScene(scene, chemin);
            var tranche = DonneesMinesT3.Tranches[trancheIndex];
            if (!sauvee)
            {
                Debug.LogError("[T3/Intégration] SaveScene a échoué : "
                               + chemin);
                return "Mines " + tranche.Debut + "-" + tranche.Fin
                       + " NON sauvée (défaut, voir console)";
            }
            return "Mines " + tranche.Debut + "-" + tranche.Fin
                   + " sauvée (" + pose + ")";
        }

        static string PoserAdditif(string cheminScene,
                                   System.Func<string> poser,
                                   string nom)
        {
            if (!File.Exists(cheminScene))
                return nom + " : scène absente (défaut, builder T2 " +
                       "sans scène — voir console T2)";
            EditorSceneManager.OpenScene(cheminScene, OpenSceneMode.Single);
            string pose = poser();
            bool sauvee = EditorSceneManager.SaveScene(
                EditorSceneManager.GetActiveScene(), cheminScene);
            if (!sauvee)
            {
                Debug.LogError("[T3/Intégration] SaveScene a échoué : "
                               + cheminScene);
                return nom + " additive NON sauvée (défaut, "
                       + "voir console)";
            }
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
            foreach (string chemin in chemins)
            {
                // Jamais inscrire une scène absente du disque : une
                // entrée fantôme casse le build et masque l'échec du
                // builder qui devait la produire.
                if (!File.Exists(chemin))
                {
                    Debug.LogWarning("[T3/Intégration] BuildSettings : "
                                     + "scène absente non inscrite : "
                                     + chemin);
                    continue;
                }
                bool presente = false;
                foreach (var s in scenes)
                    if (s.path == chemin)
                    {
                        presente = true;
                        // LoadScene par nom exige une entrée activée.
                        s.enabled = true;
                    }
                if (!presente)
                {
                    scenes.Add(new EditorBuildSettingsScene(chemin, true));
                    ajoutees++;
                }
            }
            EditorBuildSettings.scenes = scenes.ToArray();
            return "BuildSettings : " + ajoutees + " scène(s) ajoutée(s), "
                   + scenes.Count + " au total";
        }
    }
}
