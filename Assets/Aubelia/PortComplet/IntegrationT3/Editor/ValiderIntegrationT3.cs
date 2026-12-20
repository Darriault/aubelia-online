// Aubelia Online — T3 Intégration, validation éditeur (2026-12-15).
// Menu Aubelia > T3 > Valider intégration T3 en scène : graphe des
// 50 étages + Crypte, tables packs/donneurs/comptoirs contre les
// 576 ancrages Monde, cibles de quête couvertes par le directeur
// combat, récolte alignée, flags boss alignés entre lots, systèmes
// de la scène ouverte, BuildSettings. Contrôle éditeur seulement,
// pas un Play Mode (Unity absent de la VM, verdict PC de Dave).
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T3Combat;
using Aubelia.PortComplet.Gameplay.T3Quetes;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.Monde.T2;
using Aubelia.PortComplet.Monde.T3;
using Aubelia.PortComplet.PhysiqueAudio.T3;

namespace Aubelia.PortComplet.IntegrationT3.Editor
{
    public static class ValiderIntegrationT3
    {
        [MenuItem("Aubelia/T3/Valider intégration T3 en scène")]
        public static void Valider()
        {
            int erreurs = 0;
            erreurs += ValiderGraphe();
            erreurs += ValiderCiblesQuetes();
            erreurs += ValiderDonneursEtMarchands();
            erreurs += ValiderFlags();
            erreurs += ValiderSceneCourante();
            erreurs += ValiderBuildSettings();
            Debug.Log("[T3/Intégration] Validation : " + erreurs
                      + " erreur(s). Contrôle éditeur seulement, "
                      + "pas un Play Mode.");
        }

        static int Erreur(string message)
        {
            Debug.LogError("[T3/Intégration] " + message);
            return 1;
        }

        static int ValiderGraphe()
        {
            int erreurs = 0, ancrages = 0;
            for (int etage = 1; etage <= 50; etage++)
            {
                var e = DonneesMinesT3.GenererEtage(etage);
                ancrages += e.Ancrages.Length;
                foreach (var a in e.Ancrages)
                {
                    if (a.Type != TypeAncrage.Portail) continue;
                    if (a.ZoneCible == "crypte")
                    {
                        if (a.SpawnCible != "spawn_gate")
                            erreurs += Erreur(a.Nom
                                + " vise Crypte/" + a.SpawnCible);
                        continue;
                    }
                    if (!DonneesMinesT3.ExisteAncrage(a.EtageCible,
                                                      a.SpawnCible))
                        erreurs += Erreur("Portail " + a.Nom
                            + " vise un spawn inconnu étage "
                            + a.EtageCible + "/" + a.SpawnCible);
                }
                if (e.Position == 10 && etage < 50)
                {
                    bool gate = false;
                    foreach (var a in e.Ancrages)
                        if (a.Gate == "boss:mines_" + etage) gate = true;
                    if (!gate)
                        erreurs += Erreur("Étage " + etage
                            + " : boss-gate de descente absent.");
                }
                if (e.Position == 7)
                {
                    bool gate = false;
                    foreach (var a in e.Ancrages)
                        if (a.Gate == "enigme:leviers_e" + etage)
                            gate = true;
                    if (!gate)
                        erreurs += Erreur("Étage " + etage
                            + " : gate énigme absent.");
                }
            }
            if (ancrages != 576)
                erreurs += Erreur("Ancrages Monde : " + ancrages
                                  + " (576 attendus).");
            return erreurs;
        }

        // Chaque cible Tuer/Collecter de la chaîne doit avoir une
        // source posée par l'intégration à la bonne tranche.
        static int ValiderCiblesQuetes()
        {
            int erreurs = 0;
            var ciblesTuer = new HashSet<string>();
            for (int etage = 1; etage <= 50; etage++)
            {
                foreach (string famille in
                         CatalogueMinesT3.FamillesPourEtage(etage))
                    ciblesTuer.Add(DirecteurCombatT3.CibleQuete(
                        famille, etage));
                if (etage % 10 == 0)
                    ciblesTuer.Add(DirecteurCombatT3.CibleBoss(etage));
            }
            var recolte = new HashSet<string>();
            for (int etage = 1; etage <= 50; etage++)
            {
                recolte.Add(PoseSystemesT3.MateriauRecolte(etage, false));
                recolte.Add(PoseSystemesT3.MateriauRecolte(etage, true));
            }
            // Butins alignés + pickups + reliques + coffres.
            foreach (string id in new[]
                     {
                         "cuir_renforce", "cuir", "herbe_brume",
                         "fragment_carte", "relique_gardien",
                         "relique_acier", "relique_argent",
                         "relique_adamantite", "relique_coeur_montagne",
                     })
                recolte.Add(id);
            foreach (var q in DefinitionsQuetesT3.Histoire)
                erreurs += ValiderObjectifs(q, ciblesTuer, recolte);
            foreach (var q in DefinitionsQuetesT3.Secondaires)
                erreurs += ValiderObjectifs(q, ciblesTuer, recolte);
            return erreurs;
        }

        static int ValiderObjectifs(QueteT3 q, HashSet<string> tuer,
                                    HashSet<string> recolte)
        {
            int erreurs = 0;
            foreach (var o in q.Objectifs)
            {
                if (o.Type == Aubelia.PortComplet.Gameplay.T1Quetes
                        .TypeObjectifT1.Tuer
                    && !tuer.Contains(o.CibleId))
                    erreurs += Erreur("Quête " + q.Id + " : cible Tuer "
                        + o.CibleId + " sans source combat intégration.");
                if (o.Type == Aubelia.PortComplet.Gameplay.T1Quetes
                        .TypeObjectifT1.Collecter
                    && !recolte.Contains(o.CibleId))
                    erreurs += Erreur("Quête " + q.Id
                        + " : cible Collecter " + o.CibleId
                        + " sans source récolte/butin intégration.");
            }
            return erreurs;
        }

        static int ValiderDonneursEtMarchands()
        {
            int erreurs = 0;
            for (int etage = 1; etage <= 50; etage++)
            {
                var donneurs = DirecteurQuetesT3.DonneursPourEtage(etage);
                foreach (var q in DefinitionsQuetesT3.Histoire)
                    if (q.EtageMin == etage
                        && !donneurs.Contains(q.DonneurId))
                        erreurs += Erreur("Donneur " + q.DonneurId
                            + " absent à l'étage " + etage
                            + " (quête " + q.Id + ").");
            }
            foreach (var marchand in EconomieT3.Marchands)
            {
                if (marchand.Etage == 0) continue; // ville, boutique T1
                if (!DirecteurQuetesT3.DonneursPourEtage(marchand.Etage)
                        .Contains("pnj_marchand_mines"))
                    erreurs += Erreur("Comptoir " + marchand.Id
                        + " sans marchand posé à l'étage "
                        + marchand.Etage + ".");
                foreach (var article in marchand.Catalogue)
                {
                    var materiau = MateriauxT3.Def(article.ItemId);
                    if (materiau != null && materiau.Palier >= 5)
                        erreurs += Erreur("Marchand " + marchand.Id
                            + " vend " + article.ItemId
                            + " (T5/T6 jamais en vente).");
                }
            }
            return erreurs;
        }

        static int ValiderFlags()
        {
            int erreurs = 0;
            foreach (var gate in EtagesMinesT3.TousBossGates)
            {
                string attendu = PontEvenementsT3.FlagBoss(gate.Etage);
                if (gate.FlagVictoire != attendu)
                    erreurs += Erreur("Flag boss étage " + gate.Etage
                        + " : Physique " + gate.FlagVictoire
                        + " != intégration " + attendu + ".");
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
                int erreurs = 0;
                foreach (var etage in DonneesMinesT3.GenererTranche(t))
                foreach (var a in etage.Ancrages)
                    if (GameObject.Find(a.Nom) == null)
                        erreurs += Erreur("Ancrage absent de la scène : "
                                          + a.Nom);
                if (Object.FindFirstObjectByType<PontEvenementsT3>()
                    == null)
                    erreurs += Erreur("PontEvenementsT3 absent "
                                      + "(relancer le builder T3).");
                if (Object.FindFirstObjectByType<DirecteurCombatT3>()
                    == null)
                    erreurs += Erreur("DirecteurCombatT3 absent.");
                if (Object.FindFirstObjectByType<DirecteurQuetesT3>()
                    == null)
                    erreurs += Erreur("DirecteurQuetesT3 absent.");
                if (Object.FindFirstObjectByType<DirecteurAudioT3>()
                    == null)
                    erreurs += Erreur("DirecteurAudioT3 absent.");
                if (Object.FindFirstObjectByType<AssembleurT3>() == null)
                    erreurs += Erreur("AssembleurT3 absent.");
                Debug.Log("[T3/Intégration] Scène " + nomScene
                          + " : systèmes et ancrages vérifiés.");
                return erreurs;
            }
            Debug.Log("[T3/Intégration] Scène courante hors tranches "
                      + "Mines : graphe/données vérifiés seulement.");
            return 0;
        }

        static int ValiderBuildSettings()
        {
            int erreurs = 0;
            // Les 9 scènes du builder T3 (ville, forêt, Falaises,
            // Crypte, 5 tranches) : présentes sur disque, inscrites
            // ET activées — LoadScene par nom échoue sur une entrée
            // désactivée ou fantôme.
            var attendues = new List<string>
            {
                ConstruireT1VilleAbords.CheminScene,
                DonneesAncragesT2.SceneForet,
                DonneesAncragesT2.SceneFalaises,
                DonneesAncragesT2.SceneCrypte,
            };
            attendues.AddRange(DonneesMinesT3.ScenesTranches);
            foreach (string chemin in attendues)
            {
                if (!File.Exists(chemin))
                {
                    erreurs += Erreur("Scène absente du disque : "
                                      + chemin
                                      + " (relancer le builder T3).");
                    continue;
                }
                bool inscrite = false, activee = false;
                foreach (var s in EditorBuildSettings.scenes)
                    if (s.path == chemin)
                    {
                        inscrite = true;
                        if (s.enabled) activee = true;
                    }
                if (!inscrite)
                    erreurs += Erreur("Scène absente des BuildSettings : "
                                      + chemin
                                      + " (relancer le builder T3).");
                else if (!activee)
                    erreurs += Erreur("Scène désactivée dans les "
                                      + "BuildSettings : " + chemin
                                      + " (LoadScene par nom échouera).");
            }
            return erreurs;
        }
    }
}
