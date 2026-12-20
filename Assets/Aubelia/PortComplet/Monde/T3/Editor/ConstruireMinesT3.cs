// Aubelia Online — T3 Monde : builders des Mines par tranche (2026-12-15,
// préparé LOCALEMENT : aucun transfert PC, T1 en attente de verdict, T2
// intégré localement).
//
// Menu Aubelia > T3 :
//   1..5. (Monde seul, écrase systèmes) chaque tranche en scène
//         séparée (T3Mines1_10 ... T3Mines41_50, 10 étages empilés).
//         ATTENTION : relancer après le builder T3 complet écrase
//         la scène intégrée et perd joueur/quêtes/physique posés —
//         pour jouer, c'est « Construire T3 complet jouable ».
//   6. (Monde seul, écrase systèmes) les 5 tranches, l'une après
//      l'autre.
//   7. Valider ancrages + transitions T3 : graphe complet 1-50 + Crypte,
//      espacement des packs >= 18 m, boss-gates x10, énigmes x7, paliers
//      sûrs sans pack, paliers de minerai croissants, présence des
//      ancrages dans la scène-tranche ouverte.
// Chaque builder crée une scène neuve, racine unique idempotente, sauvegarde
// sa scène séparée. Aucune scène .unity livrée depuis la VM (comme T1/T2) :
// elles naissent au premier lancement du menu sur le PC de Dave. Unity
// absent de la VM : jamais exécuté ici, aucun Play Mode prétendu.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aubelia.PortComplet.Monde.T1.Editor;

namespace Aubelia.PortComplet.Monde.T3.Editor
{
    public static class ConstruireMinesT3
    {
        public static string NomRacine(int trancheIndex)
        {
            var t = DonneesMinesT3.Tranches[trancheIndex];
            return "T3 — Mines étages " + t.Debut + "-" + t.Fin + " (" + t.Nom
                   + ", boss : " + t.Boss + ")";
        }

        [MenuItem("Aubelia/T3/1. (Monde seul, écrase systèmes) Mines 1-10")]
        public static void MenuTranche1() { ConstruireTranche(0); }
        [MenuItem("Aubelia/T3/2. (Monde seul, écrase systèmes) Mines 11-20")]
        public static void MenuTranche2() { ConstruireTranche(1); }
        [MenuItem("Aubelia/T3/3. (Monde seul, écrase systèmes) Mines 21-30")]
        public static void MenuTranche3() { ConstruireTranche(2); }
        [MenuItem("Aubelia/T3/4. (Monde seul, écrase systèmes) Mines 31-40")]
        public static void MenuTranche4() { ConstruireTranche(3); }
        [MenuItem("Aubelia/T3/5. (Monde seul, écrase systèmes) Mines 41-50")]
        public static void MenuTranche5() { ConstruireTranche(4); }

        [MenuItem("Aubelia/T3/6. (Monde seul, écrase systèmes) 5 tranches Mines")]
        public static void ConstruireTout()
        {
            for (int t = 0; t < 5; t++) ConstruireTranche(t);
            Debug.Log("[T3] 5 tranches des Mines construites en scènes " +
                      "séparées. Transitions en hooks " +
                      "(chargerSceneAutomatiquement faux) jusqu'à " +
                      "l'intégration T3.");
        }

        public static void ConstruireTranche(int trancheIndex)
        {
            if (!OutilsPoseT1.GardeRebuildScene(
                    DonneesMinesT3.ScenesTranches[trancheIndex])) return;
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConstruireContenu(trancheIndex);
            string chemin = DonneesMinesT3.ScenesTranches[trancheIndex];
            System.IO.Directory.CreateDirectory(
                System.IO.Path.GetDirectoryName(chemin));
            if (!EditorSceneManager.SaveScene(scene, chemin))
                Debug.LogError("[T3] SaveScene a échoué : " + chemin);
            AssetDatabase.SaveAssets();
            Debug.Log("[T3] Tranche sauvée : " + chemin +
                      " — juger en Play caméra basse : étages variés, " +
                      "couloirs larges, centres dégagés, éclairage " +
                      "souterrain lisible sans noir dur.");
        }

        public static GameObject ConstruireContenu(int trancheIndex)
        {
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacine(trancheIndex));
            Transform parent = racine.transform;
            var materiaux = PaletteMinesT3.CreerMateriaux(trancheIndex);
            var compteurs = new Dictionary<string, int>();
            int ancrages = 0;
            foreach (var etage in DonneesMinesT3.GenererTranche(trancheIndex))
            {
                OutilsPoseMinesT3.ConstruireEtage(parent, etage, materiaux,
                                                  compteurs);
                ancrages += etage.Ancrages.Length;
            }
            OutilsPoseMinesT3.LumiereEtCamera(parent, trancheIndex);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
            var bilan = new List<string>();
            foreach (var kv in compteurs) bilan.Add(kv.Key + " x" + kv.Value);
            Debug.Log("[T3] " + NomRacine(trancheIndex) + " construite : " +
                      string.Join(", ", bilan.ToArray()) + ", " + ancrages +
                      " ancrages sur 10 étages.");
            return racine;
        }

        // ---------------------------------------------------------------
        [MenuItem("Aubelia/T3/7. Valider ancrages + transitions T3 (Mines 1-50)")]
        public static void Valider()
        {
            int erreurs = 0;
            erreurs += ValiderGrapheEtGates();
            erreurs += ValiderEspacementEtPaliers();
            erreurs += ValiderSceneCourante();
            Debug.Log("[T3] Validation Mines 1-50 : " + erreurs +
                      " erreur(s). Contrôle éditeur seulement, pas un Play Mode.");
        }

        static int ValiderGrapheEtGates()
        {
            int erreurs = 0;
            for (int etage = 1; etage <= 50; etage++)
            {
                var e = DonneesMinesT3.GenererEtage(etage);
                foreach (var a in e.Ancrages)
                {
                    if (a.Type != TypeAncrage.Portail) continue;
                    if (a.ZoneCible == "crypte")
                    {
                        if (a.SpawnCible != "spawn_gate")
                        {
                            Debug.LogError("[T3] " + a.Nom + " vise Crypte/" +
                                           a.SpawnCible + " inconnu (spawn_gate T2).");
                            erreurs++;
                        }
                        continue;
                    }
                    if (!DonneesMinesT3.ExisteAncrage(a.EtageCible, a.SpawnCible))
                    {
                        Debug.LogError("[T3] Portail " + a.Nom + " vise un " +
                                       "spawn inconnu : étage " + a.EtageCible +
                                       "/" + a.SpawnCible);
                        erreurs++;
                    }
                }
                // Boss-gate obligatoire aux étages x10 (sauf fond 50).
                if (e.Position == 10 && etage < 50)
                {
                    bool gateOk = false;
                    foreach (var a in e.Ancrages)
                        if (a.Nom == "portail_bas_e" + etage
                            && a.Gate == "boss:mines_" + etage) gateOk = true;
                    if (!gateOk)
                    {
                        Debug.LogError("[T3] Étage " + etage +
                                       " : boss-gate de descente absent.");
                        erreurs++;
                    }
                }
                if (e.Position == 10)
                {
                    int boss = 0, packs = 0;
                    foreach (var a in e.Ancrages)
                    {
                        if (a.Type == TypeAncrage.Boss) boss++;
                        if (a.Type == TypeAncrage.Monstre) packs++;
                    }
                    if (boss != 1 || packs != 0)
                    {
                        Debug.LogError("[T3] Étage boss " + etage + " : " + boss +
                                       " boss, " + packs + " pack(s) (arène " +
                                       "doit être vide de tout autre pack).");
                        erreurs++;
                    }
                }
                if (e.Position == 5)
                {
                    foreach (var a in e.Ancrages)
                        if (a.Type == TypeAncrage.Monstre)
                        {
                            Debug.LogError("[T3] Palier sûr " + etage +
                                           " : pack interdit (" + a.Nom + ").");
                            erreurs++;
                        }
                }
            }
            return erreurs;
        }

        static int ValiderEspacementEtPaliers()
        {
            int erreurs = 0;
            int palierPrecedent = 0;
            for (int etage = 1; etage <= 50; etage++)
            {
                var e = DonneesMinesT3.GenererEtage(etage);
                var packs = new List<AncrageT3>();
                foreach (var a in e.Ancrages)
                    if (a.Type == TypeAncrage.Monstre) packs.Add(a);
                for (int i = 0; i < packs.Count; i++)
                for (int j = i + 1; j < packs.Count; j++)
                {
                    float d = Vector3.Distance(packs[i].Position,
                                               packs[j].Position);
                    if (d < 18f)
                    {
                        Debug.LogError("[T3] Étage " + etage + " : packs " +
                                       packs[i].Nom + "/" + packs[j].Nom +
                                       " à " + d.ToString("0.0") + " m (< 18).");
                        erreurs++;
                    }
                }
                // Minerai jamais en recul dans une tranche (profondeur =
                // meilleur palier, règle Godot).
                if (e.Position == 1) palierPrecedent = 0;
                if (e.PalierMinerai < palierPrecedent)
                {
                    Debug.LogError("[T3] Étage " + etage + " : palier minerai " +
                                   e.PalierMinerai + " en recul.");
                    erreurs++;
                }
                palierPrecedent = e.PalierMinerai;
            }
            return erreurs;
        }

        static int ValiderSceneCourante()
        {
            string nomScene = EditorSceneManager.GetActiveScene().name;
            for (int t = 0; t < 5; t++)
            {
                if (nomScene != DonneesMinesT3.NomScenePourEtage(
                        DonneesMinesT3.Tranches[t].Debut)) continue;
                int erreurs = 0, trouves = 0, attendus = 0;
                foreach (var etage in DonneesMinesT3.GenererTranche(t))
                foreach (var a in etage.Ancrages)
                {
                    attendus++;
                    if (GameObject.Find(a.Nom) != null) trouves++;
                    else
                    {
                        Debug.LogError("[T3] Ancrage absent de la scène : " +
                                       a.Nom + " (étage " + etage.Etage + ").");
                        erreurs++;
                    }
                }
                Debug.Log("[T3] Scène " + nomScene + " : " + trouves + "/" +
                          attendus + " ancrages présents.");
                // Itération 2 sols/parois (2026-12-16, Play t3-nuit2) :
                // terre dominante partout, dalles seulement palier
                // réduit + anneau d'arène + chemins, contreforts
                // rocheux en arrière-plan. Une ancienne scène (disques
                // « Salle dallée » pleine surface) doit échouer ici.
                int transitions = 0, paroisHautes = 0, voutes = 0;
                int contreforts = 0, anneauxArene = 0, zonesPalier = 0;
                int sallesDallees = 0, cheminsDalles = 0;
                foreach (var tr in UnityEngine.Object
                             .FindObjectsByType<Transform>(
                                 FindObjectsSortMode.None))
                {
                    if (tr.name.StartsWith("Transition terre de salle"))
                        transitions++;
                    else if (tr.name.StartsWith("Paroi haute roche"))
                        paroisHautes++;
                    else if (tr.name.StartsWith("Voûte de bordure"))
                        voutes++;
                    else if (tr.name.StartsWith("Contrefort rocheux"))
                        contreforts++;
                    else if (tr.name.StartsWith("Anneau dallé d'arène"))
                        anneauxArene++;
                    else if (tr.name.StartsWith("Zone dallée du palier"))
                        zonesPalier++;
                    else if (tr.name.StartsWith("Chemin dallé de couloir"))
                        cheminsDalles++;
                    else if (tr.name.StartsWith("Salle dallée"))
                        sallesDallees++;
                }
                Debug.Log("[T3] Sols/parois it.2 " + nomScene + " : " +
                          transitions + " salles terre dominante, " +
                          cheminsDalles + " chemins dallés, " +
                          zonesPalier + " zone palier, " + anneauxArene +
                          " anneau arène, " + paroisHautes +
                          " parois hautes, " + voutes + " voûtes, " +
                          contreforts + " contreforts, " + sallesDallees +
                          " ancienne(s) salle(s) dallée(s) (attendus : " +
                          ">= 40 parois/voûtes, >= 60 contreforts, " +
                          "1 palier, 1 arène, 0 salle dallée).");
                if (transitions == 0 || paroisHautes < 40 || voutes < 40
                    || contreforts < 60 || anneauxArene < 1
                    || zonesPalier < 1 || sallesDallees > 0)
                {
                    Debug.LogError("[T3] Sols/parois it.2 incomplets " +
                                   "dans " + nomScene + " : relancer " +
                                   "« Construire T3 complet jouable » " +
                                   "(rebuild).");
                    erreurs++;
                }
                return erreurs;
            }
            Debug.Log("[T3] Scène courante hors tranches Mines : présence " +
                      "des ancrages non vérifiée (graphe/données OK ci-dessus).");
            return 0;
        }
    }
}
