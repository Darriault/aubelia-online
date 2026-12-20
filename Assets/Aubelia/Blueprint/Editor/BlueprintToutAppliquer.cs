// Aubelia Online — Blueprint, menu maître (2026-12-17).
//
// Demande de Dave : compiler + appliquer TOUTES les scènes tout
// de suite, un seul menu au lieu des menus par lot. Ce fichier
// ajoute donc UN seul MenuItem :
//   Aubelia/Blueprint/TOUT APPLIQUER (toutes les scènes)
// qui enchaîne, dans l'ordre, les méthodes publiques Appliquer*
// existantes des lots A (4), B (6), C (6), D (10) et du pilote
// Z1 (1) = 27 scènes, sauvegarde chaque scène juste après son
// application, journalise succès/échec par scène (console +
// Docs/blueprint-tout-appliquer-<horodatage>.log), continue sur
// erreur, et termine sur T5Accueil (aucun lot : pas de
// modification, simple réouverture pour Dave).
//
// Les 6 intérieurs et T5Accueil n'ont pas de lot Blueprint :
// ils ne sont ni appliqués ni sauvegardés ici.
//
// Batchmode (sans ouvrir l'éditeur à la main) :
//   Unity -batchmode -nographics -projectPath <projet>
//     -executeMethod
//     Aubelia.Blueprint.Editor.BlueprintToutAppliquer.ToutAppliquer
//     -logFile <log>
//   Code de sortie : 0 si les 27 scènes sont appliquées et
//   sauvegardées, 1 sinon. Ne pas ajouter -quit : la méthode
//   quitte elle-même Unity en batchmode avec ce code.
// QA lecture seule (aucune sauvegarde de scène), batchmode :
//   -executeMethod
//     Aubelia.Blueprint.Editor.BlueprintToutAppliquer.QaToutesScenes
//   Ouvre les 27 scènes + T5Accueil, compte les racines
//   Blueprint*, les objets Dave* et les erreurs (scène absente,
//   racine attendue absente ou en double, scripts manquants).
//   Journal : Docs/blueprint-qa-toutes-scenes-<horodatage>.log,
//   code de sortie 0 si aucune erreur, 1 sinon. Pas de menu QA :
//   Dave veut un seul menu maître.
//
// Comportement tenu :
// - scène courante dirty au départ : interactive = question
//   Unity habituelle (SaveCurrentModifiedScenesIfUserWantsTo,
//   annuler = tout arrêter, rien n'est perdu) ; batchmode =
//   sauvegarde directe par SaveScene (aucun dialogue possible).
// - chaque lot ouvre sa scène, MarkSceneDirty, ne sauvegarde
//   pas : ici on vérifie puis EditorSceneManager.SaveScene +
//   AssetDatabase.SaveAssets après CHAQUE scène, donc le
//   SaveCurrentModifiedScenesIfUserWantsTo du lot suivant ne
//   pose aucune question (scène précédente propre).
// - succès prouvé, pas supposé : scène active = scène visée,
//   racine Blueprint attendue présente exactement une fois, et
//   scène dirty après l'appel (les lots ne MarkSceneDirty qu'en
//   fin d'application réussie ; un refus Dave*/données, qui
//   affiche son dialogue « Compris » puis retourne sans rien
//   modifier, laisse la scène propre = détecté comme échec).
// - échec ou exception : la scène n'est PAS sauvegardée ; si
//   elle est dirty (application partielle), elle est rechargée
//   depuis le disque pour jeter l'état partiel avant de
//   continuer, sinon le lot suivant demanderait à Dave de
//   sauvegarder une scène à moitié appliquée. On continue avec
//   la scène suivante dans tous les cas.
// - aucun backup sous Assets/, aucun flag de sauvegarde touché,
//   sauvegarde de Dave jamais touchée (mêmes règles que les
//   lots, ce fichier ne fait qu'enchaîner leurs méthodes).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace Aubelia.Blueprint.Editor
{
    public static class BlueprintToutAppliquer
    {
        const string DossierScenes = "Assets/Scenes/PortComplet/";
        const string SceneFinale = DossierScenes + "T5Accueil.unity";

        sealed class Etape
        {
            public string Lot;          // A / B / C / D / Z1
            public string Scene;        // nom sans .unity
            public string Racine;       // racine Blueprint attendue
            public Action Appliquer;    // méthode publique du lot
            public string CheminScene
            {
                get { return DossierScenes + Scene + ".unity"; }
            }
        }

        // Ordre : lot A, B, C, D, puis pilote Z1 (27 scènes).
        static Etape[] Etapes()
        {
            return new[]
            {
                // Lot A — T1 + T2 x3 (BlueprintLotACartes.cs)
                new Etape { Lot = "A", Scene = "T1VilleAbords",
                    Racine = "BlueprintLotA_T1VilleAbords",
                    Appliquer = BlueprintLotA.AppliquerT1 },
                new Etape { Lot = "A", Scene = "T2Foret",
                    Racine = "BlueprintLotA_T2Foret",
                    Appliquer = BlueprintLotA.AppliquerForet },
                new Etape { Lot = "A", Scene = "T2Falaises",
                    Racine = "BlueprintLotA_T2Falaises",
                    Appliquer = BlueprintLotA.AppliquerFalaises },
                new Etape { Lot = "A", Scene = "T2Crypte",
                    Racine = "BlueprintLotA_T2Crypte",
                    Appliquer = BlueprintLotA.AppliquerCrypte },
                // Lot B — 6 T4 (BlueprintLotB.cs)
                new Etape { Lot = "B", Scene = "T4ForetProfonde",
                    Racine = "BlueprintLotB_T4ForetProfonde",
                    Appliquer =
                        BlueprintLotB.AppliquerForetProfonde },
                new Etape { Lot = "B", Scene = "T4ClairiereSeve",
                    Racine = "BlueprintLotB_T4ClairiereSeve",
                    Appliquer =
                        BlueprintLotB.AppliquerClairiereSeve },
                new Etape { Lot = "B", Scene = "T4NidRacines",
                    Racine = "BlueprintLotB_T4NidRacines",
                    Appliquer = BlueprintLotB.AppliquerNidRacines },
                new Etape { Lot = "B", Scene = "T4MaraisDeBrume",
                    Racine = "BlueprintLotB_T4MaraisDeBrume",
                    Appliquer =
                        BlueprintLotB.AppliquerMaraisDeBrume },
                new Etape { Lot = "B", Scene = "T4TourbieresVoile",
                    Racine = "BlueprintLotB_T4TourbieresVoile",
                    Appliquer =
                        BlueprintLotB.AppliquerTourbieresVoile },
                new Etape { Lot = "B", Scene = "T4VoilePerdu",
                    Racine = "BlueprintLotB_T4VoilePerdu",
                    Appliquer = BlueprintLotB.AppliquerVoilePerdu },
                // Lot C — 6 T4 (BlueprintLotC.cs)
                new Etape { Lot = "C", Scene = "T4TerresDeBraise",
                    Racine = "BlueprintLotC_T4TerresDeBraise",
                    Appliquer = BlueprintLotC.AppliquerBraise },
                new Etape { Lot = "C", Scene = "T4ChampsCendre",
                    Racine = "BlueprintLotC_T4ChampsCendre",
                    Appliquer = BlueprintLotC.AppliquerChamps },
                new Etape { Lot = "C", Scene = "T4FournaiseAncienne",
                    Racine = "BlueprintLotC_T4FournaiseAncienne",
                    Appliquer = BlueprintLotC.AppliquerFournaise },
                new Etape { Lot = "C", Scene = "T4HautesPierres",
                    Racine = "BlueprintLotC_T4HautesPierres",
                    Appliquer = BlueprintLotC.AppliquerPierres },
                new Etape { Lot = "C", Scene = "T4CarriereAdamantite",
                    Racine = "BlueprintLotC_T4CarriereAdamantite",
                    Appliquer = BlueprintLotC.AppliquerCarriere },
                new Etape { Lot = "C", Scene = "T4TombeTailleur",
                    Racine = "BlueprintLotC_T4TombeTailleur",
                    Appliquer = BlueprintLotC.AppliquerTombe },
                // Lot D — 5 T4 + 5 Mines (BlueprintLotD.cs)
                new Etape { Lot = "D", Scene = "T4LacMiroir",
                    Racine = "BlueprintLotD_T4LacMiroir",
                    Appliquer = BlueprintLotD.AppliquerLac },
                new Etape { Lot = "D", Scene = "T4CrevasseGivre",
                    Racine = "BlueprintLotD_T4CrevasseGivre",
                    Appliquer = BlueprintLotD.AppliquerCrevasse },
                new Etape { Lot = "D", Scene = "T4CoeurElementaire",
                    Racine = "BlueprintLotD_T4CoeurElementaire",
                    Appliquer = BlueprintLotD.AppliquerCoeur },
                new Etape { Lot = "D", Scene = "T4JardinsAurore",
                    Racine = "BlueprintLotD_T4JardinsAurore",
                    Appliquer = BlueprintLotD.AppliquerJardins },
                new Etape { Lot = "D", Scene = "T4SanctuaireSept",
                    Racine = "BlueprintLotD_T4SanctuaireSept",
                    Appliquer = BlueprintLotD.AppliquerSanctuaire },
                new Etape { Lot = "D", Scene = "T3Mines1_10",
                    Racine = "BlueprintLotD_T3Mines1_10",
                    Appliquer = BlueprintLotD.AppliquerMines1 },
                new Etape { Lot = "D", Scene = "T3Mines11_20",
                    Racine = "BlueprintLotD_T3Mines11_20",
                    Appliquer = BlueprintLotD.AppliquerMines11 },
                new Etape { Lot = "D", Scene = "T3Mines21_30",
                    Racine = "BlueprintLotD_T3Mines21_30",
                    Appliquer = BlueprintLotD.AppliquerMines21 },
                new Etape { Lot = "D", Scene = "T3Mines31_40",
                    Racine = "BlueprintLotD_T3Mines31_40",
                    Appliquer = BlueprintLotD.AppliquerMines31 },
                new Etape { Lot = "D", Scene = "T3Mines41_50",
                    Racine = "BlueprintLotD_T3Mines41_50",
                    Appliquer = BlueprintLotD.AppliquerMines41 },
                // Pilote Z1 (BlueprintPiloteZ1T1.cs)
                new Etape { Lot = "Z1", Scene = "T4ValDeGivre",
                    Racine = BlueprintPiloteZ1T1.NomRacine,
                    Appliquer = BlueprintPiloteZ1T1.Appliquer },
            };
        }

        // ------------------------------------------------ menu maître
        [MenuItem("Aubelia/Blueprint/TOUT APPLIQUER " +
                  "(toutes les scènes)")]
        public static void ToutAppliquer()
        {
            int code = ExecuterToutAppliquer();
            if (Application.isBatchMode)
                EditorApplication.Exit(code);
        }

        static int ExecuterToutAppliquer()
        {
            var journal = new Journal("blueprint-tout-appliquer");
            var chronoTotal = Stopwatch.StartNew();
            var etapes = Etapes();
            var resultats = new List<string>();
            int succes = 0, echecs = 0;
            try
            {
                journal.Ligne("=== TOUT APPLIQUER : " +
                    etapes.Length + " scènes (lots A/B/C/D + " +
                    "pilote Z1), sauvegarde après chaque scène, " +
                    "fin sur T5Accueil ===");
                if (EditorApplication.isPlaying)
                {
                    journal.Erreur("Play Mode actif : arrêt, " +
                        "rien n'a été appliqué. Stop le Play " +
                        "puis relance le menu.");
                    return 1;
                }
                if (EditorApplication.isCompiling)
                {
                    journal.Erreur("Compilation en cours : " +
                        "arrêt, relance quand Unity a fini de " +
                        "compiler.");
                    return 1;
                }
                if (!SauvegarderSceneCouranteSiDirty(journal))
                {
                    journal.Erreur("Scène courante non " +
                        "sauvegardée (annulation ou échec) : " +
                        "arrêt, rien n'a été appliqué.");
                    return 1;
                }

                for (int i = 0; i < etapes.Length; i++)
                {
                    var etape = etapes[i];
                    string etiquette = "[" + (i + 1) + "/" +
                        etapes.Length + "] Lot " + etape.Lot +
                        " " + etape.Scene;
                    if (!Application.isBatchMode)
                        EditorUtility.DisplayProgressBar(
                            "Blueprint — tout appliquer",
                            etiquette,
                            (float)i / etapes.Length);
                    string resultat = AppliquerUneScene(
                        etape, etiquette, journal);
                    resultats.Add(resultat);
                    if (resultat.StartsWith("OK ")) succes++;
                    else echecs++;
                }

                OuvrirSceneFinale(journal);
                AssetDatabase.SaveAssets();
                chronoTotal.Stop();
                journal.Ligne("=== RAPPORT FINAL : " + succes +
                    "/" + etapes.Length + " scène(s) appliquée(s)" +
                    " et sauvegardée(s), " + echecs + " échec(s), " +
                    "en " + chronoTotal.Elapsed.TotalSeconds
                        .ToString("0.0") + " s ===");
                foreach (var r in resultats) journal.Ligne("  " + r);
                journal.Ligne("Journal : " + journal.Chemin);
                if (!Application.isBatchMode)
                    EditorUtility.DisplayDialog(
                        "Blueprint — tout appliquer",
                        succes + "/" + etapes.Length +
                        " scène(s) appliquée(s) et " +
                        "sauvegardée(s), " + echecs +
                        " échec(s).\nDétail par scène : " +
                        "console + " + journal.Chemin +
                        "\nScène ouverte : T5Accueil.",
                        "Compris");
                return echecs == 0 ? 0 : 1;
            }
            catch (Exception ex)
            {
                journal.Erreur("Exception hors lot, arrêt du " +
                    "tout-appliquer : " + ex);
                return 1;
            }
            finally
            {
                if (!Application.isBatchMode)
                    EditorUtility.ClearProgressBar();
            }
        }

        // Une scène : appliquer, prouver, sauvegarder ; ou
        // échouer proprement (rien de sauvegardé, partiel jeté).
        static string AppliquerUneScene(
            Etape etape, string etiquette, Journal journal)
        {
            var chrono = Stopwatch.StartNew();
            try
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(
                        etape.CheminScene) == null)
                {
                    string absent = "ECHEC " + etiquette +
                        " : scène absente sur ce poste (" +
                        etape.CheminScene + "), rien modifié.";
                    journal.Erreur(absent);
                    return absent;
                }

                etape.Appliquer();

                var active = EditorSceneManager.GetActiveScene();
                if (active.path != etape.CheminScene)
                {
                    string mauvais = "ECHEC " + etiquette +
                        " : scène active après l'appel = '" +
                        active.path + "' au lieu de '" +
                        etape.CheminScene + "' (ouverture " +
                        "refusée ou annulée), rien sauvegardé.";
                    journal.Erreur(mauvais);
                    JeterPartielSiDirty(journal);
                    return mauvais;
                }
                int racines = CompterRacines(active, etape.Racine);
                if (racines != 1 || !active.isDirty)
                {
                    string refus = "ECHEC " + etiquette +
                        " : racine '" + etape.Racine + "' x" +
                        racines + ", scène dirty=" +
                        active.isDirty + " (refus du lot, " +
                        "ex. objet Dave* dans la racine ou " +
                        "données introuvables : voir dialogue/" +
                        "console du lot), rien sauvegardé.";
                    journal.Erreur(refus);
                    JeterPartielSiDirty(journal);
                    return refus;
                }
                if (!EditorSceneManager.SaveScene(active))
                {
                    string nonSauvee = "ECHEC " + etiquette +
                        " : appliquée mais SaveScene a échoué, " +
                        "scène laissée dirty pour inspection.";
                    journal.Erreur(nonSauvee);
                    return nonSauvee;
                }
                AssetDatabase.SaveAssets();
                chrono.Stop();
                string ok = "OK " + etiquette + " : racine '" +
                    etape.Racine + "' appliquée et scène " +
                    "sauvegardée en " +
                    chrono.Elapsed.TotalSeconds.ToString("0.0") +
                    " s.";
                journal.Ligne(ok);
                return ok;
            }
            catch (Exception ex)
            {
                string erreur = "ECHEC " + etiquette +
                    " : exception du lot : " + ex.Message +
                    " (détail console), rien sauvegardé, on " +
                    "continue.";
                journal.Erreur(erreur + "\n" + ex);
                JeterPartielSiDirty(journal);
                return erreur;
            }
        }

        // ------------------------------------------------ QA batchmode
        // Lecture seule : ouvre chaque scène, ne sauvegarde rien.
        public static void QaToutesScenes()
        {
            int code = ExecuterQa();
            if (Application.isBatchMode)
                EditorApplication.Exit(code);
        }

        static int ExecuterQa()
        {
            var journal = new Journal(
                "blueprint-qa-toutes-scenes");
            var etapes = Etapes();
            int erreursTotales = 0;
            try
            {
                journal.Ligne("=== QA toutes scènes : " +
                    etapes.Length + " scènes de lots + " +
                    "T5Accueil, lecture seule ===");
                if (EditorApplication.isPlaying)
                {
                    journal.Erreur("Play Mode actif : QA " +
                        "arrêtée, rien ouvert.");
                    return 1;
                }
                if (!SauvegarderSceneCouranteSiDirty(journal))
                {
                    journal.Erreur("Scène courante non " +
                        "sauvegardée : QA arrêtée pour ne " +
                        "rien perdre.");
                    return 1;
                }
                foreach (var etape in etapes)
                    erreursTotales += QaUneScene(
                        etape.CheminScene, etape.Racine, journal);
                erreursTotales += QaUneScene(
                    SceneFinale, null, journal);
                journal.Ligne("=== QA RAPPORT : " +
                    erreursTotales + " erreur(s) au total. " +
                    "Journal : " + journal.Chemin + " ===");
                return erreursTotales == 0 ? 0 : 1;
            }
            catch (Exception ex)
            {
                journal.Erreur("Exception QA : " + ex);
                return 1;
            }
        }

        // Retourne le nombre d'erreurs de la scène.
        static int QaUneScene(
            string chemin, string racineAttendue, Journal journal)
        {
            try
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(
                        chemin) == null)
                {
                    journal.Erreur("QA ECHEC " + chemin +
                        " : scène absente sur ce poste.");
                    return 1;
                }
                var scene = EditorSceneManager.OpenScene(chemin);
                var racinesBlueprint = new List<string>();
                int dave = 0, scriptsManquants = 0, objets = 0;
                foreach (var racine in scene.GetRootGameObjects())
                {
                    if (racine.name.StartsWith("Blueprint"))
                        racinesBlueprint.Add(racine.name);
                    foreach (var t in racine
                                 .GetComponentsInChildren<
                                     Transform>(true))
                    {
                        objets++;
                        if (t.name.StartsWith("Dave")) dave++;
                        scriptsManquants += GameObjectUtility
                            .GetMonoBehavioursWithMissingScriptCount(
                                t.gameObject);
                    }
                }
                int erreurs = 0;
                var notes = new List<string>();
                if (racineAttendue != null)
                {
                    int n = CompterRacines(scene, racineAttendue);
                    if (n != 1)
                    {
                        erreurs++;
                        notes.Add("racine attendue '" +
                            racineAttendue + "' x" + n +
                            " (attendu x1 : appliquer le lot)");
                    }
                }
                // Doublons de racines Blueprint (même nom x2+).
                var vues = new HashSet<string>();
                foreach (var nom in racinesBlueprint)
                    if (!vues.Add(nom))
                    {
                        erreurs++;
                        notes.Add("racine Blueprint en " +
                            "double : '" + nom + "'");
                    }
                if (scriptsManquants > 0)
                {
                    erreurs += scriptsManquants;
                    notes.Add(scriptsManquants +
                        " script(s) manquant(s)");
                }
                string ligne = "QA " + chemin + " : racines " +
                    "Blueprint* x" + racinesBlueprint.Count +
                    " [" + string.Join(", ", racinesBlueprint) +
                    "], objets Dave* x" + dave + ", objets " +
                    "total x" + objets + ", erreurs x" +
                    erreurs +
                    (notes.Count > 0
                        ? " — " + string.Join(" ; ", notes) : "");
                if (erreurs > 0) journal.Erreur(ligne);
                else journal.Ligne(ligne);
                return erreurs;
            }
            catch (Exception ex)
            {
                journal.Erreur("QA ECHEC " + chemin +
                    " : exception : " + ex);
                return 1;
            }
        }

        // ------------------------------------------------ communs
        static int CompterRacines(Scene scene, string nom)
        {
            int n = 0;
            foreach (var go in scene.GetRootGameObjects())
                if (go.name == nom) n++;
            return n;
        }

        // true = on peut continuer (scène propre ou sauvegardée).
        static bool SauvegarderSceneCouranteSiDirty(
            Journal journal)
        {
            var active = EditorSceneManager.GetActiveScene();
            if (!active.isDirty) return true;
            journal.Ligne("Scène courante dirty ('" +
                active.path + "') : sauvegarde avant de " +
                "commencer.");
            if (Application.isBatchMode)
            {
                if (string.IsNullOrEmpty(active.path))
                {
                    journal.Erreur("Scène sans chemin dirty " +
                        "en batchmode : impossible à " +
                        "sauvegarder sans dialogue.");
                    return false;
                }
                return EditorSceneManager.SaveScene(active);
            }
            return EditorSceneManager
                .SaveCurrentModifiedScenesIfUserWantsTo();
        }

        // Après un échec : si la scène active est dirty, c'est un
        // état partiel du lot — on recharge depuis le disque pour
        // le jeter (OpenScene direct ne pose aucune question).
        // Scène sans chemin : on ne jette rien, on demande.
        static void JeterPartielSiDirty(Journal journal)
        {
            try
            {
                var active = EditorSceneManager.GetActiveScene();
                if (!active.isDirty) return;
                if (string.IsNullOrEmpty(active.path) ||
                    AssetDatabase.LoadAssetAtPath<SceneAsset>(
                        active.path) == null)
                {
                    journal.Erreur("Scène active dirty sans " +
                        "fichier ('" + active.path + "') " +
                        "laissée telle quelle : le prochain " +
                        "lot demandera quoi en faire.");
                    return;
                }
                journal.Ligne("État partiel jeté : rechargement" +
                    " de '" + active.path + "' depuis le " +
                    "disque, sans sauvegarde.");
                EditorSceneManager.OpenScene(active.path);
            }
            catch (Exception ex)
            {
                journal.Erreur("Rechargement après échec " +
                    "impossible : " + ex.Message);
            }
        }

        static void OuvrirSceneFinale(Journal journal)
        {
            try
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(
                        SceneFinale) == null)
                {
                    journal.Erreur("T5Accueil absente (" +
                        SceneFinale + ") : on reste sur la " +
                        "dernière scène appliquée.");
                    return;
                }
                var active = EditorSceneManager.GetActiveScene();
                if (active.path == SceneFinale) return;
                if (active.isDirty)
                {
                    journal.Erreur("Scène active dirty ('" +
                        active.path + "') avant T5Accueil : " +
                        "pas d'ouverture forcée, rien perdu.");
                    return;
                }
                EditorSceneManager.OpenScene(SceneFinale);
                journal.Ligne("Terminé sur T5Accueil " +
                    "(ouverte, non modifiée).");
            }
            catch (Exception ex)
            {
                journal.Erreur("Ouverture T5Accueil " +
                    "impossible : " + ex.Message);
            }
        }

        // Journal console + Docs/<prefixe>-<horodatage>.log,
        // écrit ligne par ligne (trace même en cas de crash).
        sealed class Journal
        {
            public readonly string Chemin;

            public Journal(string prefixe)
            {
                string docs = Path.Combine(
                    Directory.GetParent(Application.dataPath)
                        .FullName, "Docs");
                Directory.CreateDirectory(docs);
                Chemin = Path.Combine(docs, prefixe + "-" +
                    DateTime.Now.ToString("yyyyMMdd-HHmmss") +
                    ".log");
            }

            public void Ligne(string texte)
            {
                Debug.Log("[Blueprint tout] " + texte);
                Ecrire(texte);
            }

            public void Erreur(string texte)
            {
                Debug.LogError("[Blueprint tout] " + texte);
                Ecrire(texte);
            }

            void Ecrire(string texte)
            {
                try
                {
                    File.AppendAllText(Chemin,
                        DateTime.Now.ToString("HH:mm:ss") +
                        " " + texte + Environment.NewLine);
                }
                catch (Exception ex)
                {
                    Debug.LogError("[Blueprint tout] Journal " +
                        "illisible (" + Chemin + ") : " +
                        ex.Message);
                }
            }
        }
    }
}
