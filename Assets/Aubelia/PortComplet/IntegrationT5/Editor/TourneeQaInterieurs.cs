// Aubelia Online — QA intérieurs (2026-12-16, nuit menu/auberge).
// Menu Aubelia > T5 > QA tournée intérieurs captures : EN PLAY dans
// InterieurAuberge ou InterieurForge, points de vue automatiques
// (entrée, salle, comptoir/atelier, cheminée/foyer, chambre/réserve,
// porte de l'intérieur), captures PNG horodatées dans
// Captures/tournee-interieurs-AAAAMMJJ-HHMMSS/ + journal. Même
// méthode que TourneeQaT1 : téléportation moteur propre, yaw caméra
// par l'API CameraRig, entrées joueur coupées, restauration finale.
// Menu Aubelia > T5 > QA porte intérieur sortie : EN PLAY, le joueur
// est posé devant la porte sud et marche plein sud par le moteur
// physique réel (intention sud, JoueurT1 coupé) : il doit pousser le
// battant sur charnière, franchir le seuil, déclencher le portail
// dehors et arriver en ville. Journal console à chaque seconde.
// Menu Aubelia > T5 > QA entrée intérieurs depuis ville (6) :
// EN PLAY dans T1VilleAbords, pour chaque intérieur (taverne,
// musée, mairie, maison, forge, auberge) : pose QA au
// spawn_devant_* (hors trigger, comme le retour prouvé), capture
// départ, MARCHE RÉELLE dirigée vers le portail (moteur physique,
// aucune téléportation d'approche), capture arrivée dedans +
// contrôle audio (AudioListener unique, émetteurs intérieurs en
// boucle), marche sud de sortie par la porte, capture retour
// ville, intérieur suivant. Journal + bilan succès/échec par
// intérieur dans Captures/qa-entree-interieurs-*/journal.txt.
// Outil QA editor-only : aucun design, aucune écriture de scène.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.IntegrationArt;
using Aubelia.PortComplet.Monde;

namespace Aubelia.PortComplet.IntegrationT5.Editor
{
    public static class TourneeQaInterieurs
    {
        sealed class Point
        {
            public string Slug;
            public Vector3 Pos;
            public float Yaw;
        }

        static Point P(string slug, float x, float z, float yaw)
            => new Point { Slug = slug, Pos = new Vector3(x, 0.25f, z), Yaw = yaw };

        static readonly Point[] PointsAuberge =
        {
            P("01-entree-salle", 0f, -2.4f, 0f),
            P("02-salle-tables", -1.2f, 0.6f, -35f),
            P("03-comptoir-aubergiste", -4.6f, 1.2f, -90f),
            P("04-cheminee", -3.2f, 2.6f, 0f),
            P("05-chambre-lits", 5.4f, -0.6f, 55f),
            P("06-porte-interieur", 0f, -3.4f, 180f),
        };

        static readonly Point[] PointsTaverne =
        {
            P("01-entree-salle", 0f, -3.4f, 0f),
            P("02-grande-salle-tables", -3.4f, -0.6f, -40f),
            P("03-bar-tavernier", -0.4f, 1.5f, -38f),
            P("04-cuisine", 5.2f, 0.9f, 32f),
            P("05-salon-cheminee", 7.2f, -4.6f, 25f),
            P("06-porte-interieur", 0f, -4.6f, 180f),
        };

        static readonly Point[] PointsMusee =
        {
            P("01-entree-vitrines", 0f, -2.4f, 0f),
            P("02-vitrines-conservateur", 2.2f, 0.6f, 35f),
            P("03-archives-ouest", -5.4f, 0.6f, -90f),
            P("04-tapis-lune-bancs", 0f, -3.6f, 0f),
            P("05-porte-interieur", 0f, -3.4f, 180f),
        };

        static readonly Point[] PointsMairie =
        {
            P("01-entree-bureau", 0f, -2.4f, 0f),
            P("02-bureau-clerc", -0.6f, 1.4f, -30f),
            P("03-cheminee-archives", 2.6f, 0.6f, 45f),
            P("04-table-tapis-bleu", -3.6f, -2.2f, 40f),
            P("05-porte-interieur", 0f, -3.4f, 180f),
        };

        static readonly Point[] PointsMaison =
        {
            P("01-entree-cheminee", 0f, -1.8f, 0f),
            P("02-table-habitante", -1.6f, -3.2f, 45f),
            P("03-lit-ouest", -2.6f, 0.2f, -70f),
            P("04-cuisine-est", 2.8f, 0.2f, 70f),
            P("05-porte-interieur", 0f, -2.8f, 180f),
        };

        static readonly Point[] PointsForge =
        {
            P("01-entree-atelier", 0f, -2.4f, 0f),
            P("02-enclume-forgeron", -1.4f, -0.4f, -55f),
            P("03-foyer", -3.4f, 2.4f, -20f),
            P("04-reserve", 4.8f, -2.6f, -30f),
            P("05-porte-interieur", 0f, -3.4f, 180f),
        };

        static bool _enCours;
        static bool _porteEnCours;
        static Point[] _points;
        static int _index;
        static double _debutPhase;
        static double _debutPorte;
        static double _dernierJournalPorte;
        static string _dossier;
        static string _fichier;
        static long _tailleVue;
        static bool _phaseCapture;
        static JoueurT1 _joueur;
        static CameraRig _rig;
        static Vector3 _posOrigine;
        static Quaternion _rotOrigine;
        static float _yawOrigine;
        static bool _joueurEtaitActif;

        static string Fmt(float v)
            => v.ToString("0.00", CultureInfo.InvariantCulture);

        static bool Preparer()
        {
            if (_enCours || _porteEnCours || _entreeEnCours) return false;
            if (!EditorApplication.isPlaying || EditorApplication.isPaused)
            {
                Debug.LogWarning("[QA intérieurs] Play seulement, " +
                    "non en pause, dans un intérieur Art P2.");
                return false;
            }
            _joueur = UnityEngine.Object.FindFirstObjectByType<JoueurT1>();
            _rig = UnityEngine.Object.FindFirstObjectByType<CameraRig>();
            if (_joueur == null || _joueur.Moteur == null || _rig == null)
            {
                Debug.LogError("[QA intérieurs] JoueurT1/CameraRig " +
                    "introuvable en Play : annulé.");
                return false;
            }
            _posOrigine = _joueur.transform.position;
            _rotOrigine = _joueur.transform.rotation;
            _yawOrigine = _rig.yawDeg;
            _joueurEtaitActif = _joueur.enabled;
            _joueur.enabled = false;
            return true;
        }

        [MenuItem("Aubelia/T5/QA tournée intérieurs captures")]
        static void LancerTournee()
        {
            if (!Preparer()) return;
            string scene = SceneManager.GetActiveScene().name;
            _points = scene.Contains("Forge") ? PointsForge
                : scene.Contains("Taverne") ? PointsTaverne
                : scene.Contains("Musee") ? PointsMusee
                : scene.Contains("Mairie") ? PointsMairie
                : scene.Contains("Maison") ? PointsMaison
                : PointsAuberge;
            _dossier = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "Captures",
                "tournee-interieurs-" + DateTime.Now.ToString(
                    "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)));
            Directory.CreateDirectory(_dossier);
            Journal("Tournée intérieurs " + scene + " — " +
                    _points.Length + " points, dossier " + _dossier);
            _enCours = true;
            _index = -1;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += SurPlay;
            PointSuivant();
        }

        [MenuItem("Aubelia/T5/QA porte intérieur sortie")]
        static void LancerPorte()
        {
            if (!Preparer()) return;
            // Devant la porte sud, face à elle : marche plein sud par
            // le moteur réel, battant poussé physiquement. Départ
            // selon la profondeur (taverne 14 m, maison 10 m, autres
            // 12 m) : 1,6 m devant le battant.
            string scenePorte = SceneManager.GetActiveScene().name;
            float zDepart = scenePorte.Contains("Taverne") ? -5.4f
                : scenePorte.Contains("Maison") ? -3.4f : -4.4f;
            _joueur.Moteur.Teleporter(new Vector3(0f, 0.25f, zDepart));
            _joueur.transform.rotation =
                Quaternion.LookRotation(Vector3.back, Vector3.up);
            if (_joueur.Anim != null) _joueur.Anim.FaceTowards(Vector3.back);
            _rig.CadrerYawInitial(180f);
            _porteEnCours = true;
            _debutPorte = EditorApplication.timeSinceStartup;
            _dernierJournalPorte = 0;
            EditorApplication.update += TickPorte;
            EditorApplication.playModeStateChanged += SurPlay;
            Debug.Log("[QA porte] Départ devant la porte sud, marche " +
                      "plein sud (moteur physique réel)…");
        }

        static void SurPlay(PlayModeStateChange etat)
        {
            if (etat != PlayModeStateChange.ExitingPlayMode) return;
            if (_enCours) Terminer("annulée : Play arrêté", false);
            if (_porteEnCours) TerminerPorte("Play arrêté", false);
            if (_entreeEnCours)
                TerminerEntree("annulée : Play arrêté", false);
            if (_attenteVilleEntree)
            {
                _attenteVilleEntree = false;
                EditorApplication.update -= TickAttenteVilleEntree;
                EditorApplication.playModeStateChanged -= SurPlay;
            }
        }

        static void PointSuivant()
        {
            _index++;
            if (_index >= _points.Length)
            {
                Terminer("terminée", true);
                return;
            }
            var point = _points[_index];
            _joueur.Moteur.Teleporter(point.Pos);
            var dir = Quaternion.Euler(0f, point.Yaw, 0f) * Vector3.forward;
            _joueur.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
            if (_joueur.Anim != null)
            {
                _joueur.Anim.Moving = false;
                _joueur.Anim.VitesseHorizontale = 0f;
                _joueur.Anim.FaceTowards(dir);
            }
            _rig.CadrerYawInitial(point.Yaw);
            _phaseCapture = false;
            _debutPhase = EditorApplication.timeSinceStartup;
            Debug.Log("[QA intérieurs] " + (_index + 1) + "/" +
                      _points.Length + " " + point.Slug);
        }

        static void Tick()
        {
            if (!_enCours) return;
            if (!EditorApplication.isPlaying || _joueur == null || _rig == null)
            {
                Terminer("annulée : objets détruits", false);
                return;
            }
            double ecoule = EditorApplication.timeSinceStartup - _debutPhase;
            if (!_phaseCapture)
            {
                bool stable = _joueur.Moteur.AuSol &&
                    _joueur.Moteur.VitesseHorizontale < 0.35f &&
                    Mathf.Abs(Mathf.DeltaAngle(_rig.yawDeg,
                        _points[_index].Yaw)) < 1.5f;
                if ((ecoule >= 0.9 && stable) || ecoule >= 4.0)
                {
                    _fichier = Path.Combine(_dossier,
                        _points[_index].Slug + "-" + DateTime.Now.ToString(
                            "HHmmss-fff", CultureInfo.InvariantCulture) + ".png");
                    _tailleVue = -1;
                    Aubelia.PortComplet.IntegrationT1.Editor.QaBatchSoir.CapturerPng(_fichier);
                    _phaseCapture = true;
                    _debutPhase = EditorApplication.timeSinceStartup;
                }
                return;
            }
            long taille = -1;
            try
            {
                var info = new FileInfo(_fichier);
                if (info.Exists) taille = info.Length;
            }
            catch (IOException) { }
            if ((taille > 0 && taille == _tailleVue && ecoule > 0.3) ||
                ecoule >= 6.0)
            {
                Vector3 reelle = _joueur.transform.position;
                Journal((_index + 1).ToString("00") + " " +
                    _points[_index].Slug + " | réelle (" + Fmt(reelle.x) +
                    ", " + Fmt(reelle.y) + ", " + Fmt(reelle.z) +
                    ") | yaw " + Fmt(_rig.yawDeg) + "° pitch " +
                    Fmt(_rig.pitchDeg) + "° distance " +
                    Fmt(_rig.distance) + " m | " +
                    Path.GetFileName(_fichier));
                PointSuivant();
                return;
            }
            if (taille > 0) _tailleVue = taille;
        }

        static void TickPorte()
        {
            if (!_porteEnCours) return;
            double ecoule = EditorApplication.timeSinceStartup - _debutPorte;
            string scene = SceneManager.GetActiveScene().name;
            if (!scene.Contains("Interieur"))
            {
                // Le joueur de l'intérieur est détruit au changement
                // de scène : journaliser la scène d'arrivée (le
                // spawn exact est dans le log portail).
                Debug.Log("[QA porte] SORTIE PROUVÉE : scène " + scene +
                    " après " + Fmt((float)ecoule) + " s.");
                TerminerPorte("sortie prouvée vers " + scene, false);
                return;
            }
            if (!EditorApplication.isPlaying || _joueur == null)
            {
                TerminerPorte("objets détruits (scène changée ?)", false);
                return;
            }
            // Intention sud chaque tick : le moteur intègre, le battant
            // sur charnière doit s'ouvrir sous la poussée du corps.
            _joueur.Moteur.DefinirIntention(Vector3.back, false, false);
            if (_joueur.Anim != null)
            {
                _joueur.Anim.Moving =
                    _joueur.Moteur.VitesseHorizontale > 0.35f;
                _joueur.Anim.VitesseHorizontale =
                    _joueur.Moteur.VitesseHorizontale;
                _joueur.Anim.FaceTowards(Vector3.back);
            }
            if (ecoule - _dernierJournalPorte >= 1.0)
            {
                _dernierJournalPorte = ecoule;
                Vector3 p = _joueur.transform.position;
                Debug.Log("[QA porte] t=" + Fmt((float)ecoule) +
                    " s pos (" + Fmt(p.x) + ", " + Fmt(p.y) + ", " +
                    Fmt(p.z) + ") vitesse " +
                    Fmt(_joueur.Moteur.VitesseHorizontale) + " m/s");
            }
            if (ecoule >= 12.0)
            {
                Vector3 p = _joueur.transform.position;
                Debug.LogError("[QA porte] ÉCHEC : toujours en " + scene +
                    " après 12 s, pos (" + Fmt(p.x) + ", " + Fmt(p.y) +
                    ", " + Fmt(p.z) + ") — porte/portail à corriger.");
                TerminerPorte("échec 12 s", true);
            }
        }

        // -------------------------------- QA entrée ville -> 6 intérieurs
        sealed class EntreeQa
        {
            public string Slug, Portail, SpawnDevant, Scene, Zone;
        }

        static readonly EntreeQa[] EntreesQa =
        {
            new EntreeQa { Slug = "taverne",
                Portail = "portail_interieur_taverne",
                SpawnDevant = "spawn_devant_taverne",
                Scene = PortailsInterieursArt.SceneTaverne,
                Zone = "interieur_taverne" },
            new EntreeQa { Slug = "musee",
                Portail = "portail_interieur_musee",
                SpawnDevant = "spawn_devant_musee",
                Scene = PortailsInterieursArt.SceneMusee,
                Zone = "interieur_musee" },
            new EntreeQa { Slug = "mairie",
                Portail = "portail_interieur_mairie",
                SpawnDevant = "spawn_devant_mairie",
                Scene = PortailsInterieursArt.SceneMairie,
                Zone = "interieur_mairie" },
            new EntreeQa { Slug = "maison",
                Portail = "portail_interieur_maison",
                SpawnDevant = "spawn_devant_maison",
                Scene = PortailsInterieursArt.SceneMaison,
                Zone = "interieur_maison" },
            new EntreeQa { Slug = "forge",
                Portail = "portail_interieur_forge",
                SpawnDevant = "spawn_devant_forge",
                Scene = PortailsInterieursArt.SceneForge,
                Zone = "interieur_forge" },
            new EntreeQa { Slug = "auberge",
                Portail = "portail_interieur_auberge",
                SpawnDevant = "spawn_devant_auberge",
                Scene = PortailsInterieursArt.SceneAuberge,
                Zone = "interieur_auberge" },
        };

        enum PhaseEntree
        {
            DepartVille, MarcheEntree, ArriveeInterieur,
            MarcheSortie, RetourVille,
        }

        static bool _entreeEnCours;
        static PhaseEntree _phaseEntree;
        static int _indexEntree;
        static double _debutPhaseEntree;
        static double _dernierJournalEntree;
        static string _dossierEntree;
        static Transform _portailEntree;
        static bool _entreeOk, _sortieOk;
        static readonly List<string> _bilanEntree = new List<string>();
        static bool _captureEntreeEnAttente;
        static string _fichierCaptureEntree;
        static long _tailleCaptureEntree;
        static double _debutCaptureEntree;
        static Action _apresCaptureEntree;
        static bool _attenteVilleEntree;
        static double _debutAttenteVilleEntree;

        [MenuItem("Aubelia/T5/QA entrée intérieurs depuis ville (6, marche réelle)")]
        static void LancerEntree()
        {
            if (_enCours || _porteEnCours || _entreeEnCours
                || _attenteVilleEntree) return;
            if (!EditorApplication.isPlaying
                || EditorApplication.isPaused)
            {
                Debug.LogWarning("[QA entrée] Play seulement, "
                    + "non en pause.");
                return;
            }
            if (!SceneManager.GetActiveScene().name.Contains("Ville"))
            {
                // Sauvegarde en forêt/falaises/crypte : ouvrir la
                // ville en Play redirige vers la zone sauvée avant
                // même la QA (prouvé 2026-12-16). Arriver en ville
                // par le portail explicite (prime sur la zone
                // sauvée), puis enchaîner la séquence tout seul.
                Debug.Log("[QA entrée] Scène "
                    + SceneManager.GetActiveScene().name
                    + " : arrivée explicite en ville d'abord, "
                    + "séquence enchaînée automatiquement.");
                if (!PortailsInterieursArt.DemanderChargement(
                        "ville", "spawn_devant_taverne"))
                    return;
                _attenteVilleEntree = true;
                _debutAttenteVilleEntree =
                    EditorApplication.timeSinceStartup;
                EditorApplication.update += TickAttenteVilleEntree;
                EditorApplication.playModeStateChanged += SurPlay;
                return;
            }
            DemarrerEntree();
        }

        static void TickAttenteVilleEntree()
        {
            double ecoule = EditorApplication.timeSinceStartup
                            - _debutAttenteVilleEntree;
            bool enVille = SceneManager.GetActiveScene().name
                               .Contains("Ville")
                && UnityEngine.Object.FindFirstObjectByType<JoueurT1>()
                   != null
                && UnityEngine.Object.FindFirstObjectByType<CameraRig>()
                   != null;
            if (!enVille && ecoule < 30.0
                && EditorApplication.isPlaying) return;
            EditorApplication.update -= TickAttenteVilleEntree;
            EditorApplication.playModeStateChanged -= SurPlay;
            _attenteVilleEntree = false;
            if (!enVille)
            {
                Debug.LogError("[QA entrée] ÉCHEC : ville/joueur "
                    + "introuvable après 30 s (scène "
                    + SceneManager.GetActiveScene().name + ").");
                return;
            }
            DemarrerEntree();
        }

        static void DemarrerEntree()
        {
            if (!Preparer()) return;
            _dossierEntree = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "Captures",
                "qa-entree-interieurs-" + DateTime.Now.ToString(
                    "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)));
            Directory.CreateDirectory(_dossierEntree);
            _bilanEntree.Clear();
            _indexEntree = 0;
            _entreeEnCours = true;
            EditorApplication.update += TickEntree;
            EditorApplication.playModeStateChanged += SurPlay;
            JournalEntree("QA entrée ville -> 6 intérieurs, marche "
                + "réelle spawn_devant_* -> portail, dossier "
                + _dossierEntree);
            StagingVilleEntree();
        }

        static EntreeQa EntreeCourante => EntreesQa[_indexEntree];

        static Transform AncrageQa(string nom)
        {
            foreach (var a in UnityEngine.Object
                         .FindObjectsByType<PointAncrageMonde>(
                             FindObjectsSortMode.None))
                if (a.Nom == nom) return a.transform;
            return null;
        }

        // Reprend joueur/rig après un changement de scène (les
        // anciens sont détruits), entrées joueur coupées.
        static bool ReprendreJoueurEntree()
        {
            if (_joueur == null)
                _joueur = UnityEngine.Object
                    .FindFirstObjectByType<JoueurT1>();
            if (_rig == null)
                _rig = UnityEngine.Object
                    .FindFirstObjectByType<CameraRig>();
            if (_joueur == null || _joueur.Moteur == null
                || _rig == null)
                return false;
            _joueur.enabled = false;
            return true;
        }

        static void StagingVilleEntree()
        {
            var e = EntreeCourante;
            _entreeOk = false;
            _sortieOk = false;
            if (!ReprendreJoueurEntree())
            {
                JournalEntree("ÉCHEC " + e.Slug
                    + " : joueur/rig introuvable en ville.");
                _bilanEntree.Add(e.Slug + " ÉCHEC (joueur absent)");
                EntreeSuivante();
                return;
            }
            _portailEntree = AncrageQa(e.Portail);
            Transform devant = AncrageQa(e.SpawnDevant);
            if (_portailEntree == null || devant == null)
            {
                JournalEntree("ÉCHEC " + e.Slug + " : ancrage "
                    + (_portailEntree == null ? e.Portail
                                              : e.SpawnDevant)
                    + " absent en ville (rebuild ville/jeu complet).");
                _bilanEntree.Add(e.Slug + " ÉCHEC (ancrage absent)");
                EntreeSuivante();
                return;
            }
            // Pose QA au spawn de retour (hors trigger) ; seule
            // l'approche du portail est marchée, comme un joueur.
            _joueur.Moteur.Teleporter(
                devant.position + Vector3.up * 0.1f);
            Vector3 dir = _portailEntree.position - devant.position;
            dir.y = 0f;
            dir.Normalize();
            _joueur.transform.rotation =
                Quaternion.LookRotation(dir, Vector3.up);
            if (_joueur.Anim != null) _joueur.Anim.FaceTowards(dir);
            _rig.CadrerYawInitial(
                Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
            _phaseEntree = PhaseEntree.DepartVille;
            _debutPhaseEntree = EditorApplication.timeSinceStartup;
            JournalEntree((_indexEntree + 1) + "/6 " + e.Slug
                + " : départ " + e.SpawnDevant + " -> " + e.Portail
                + " (distance " + Fmt(Vector3.Distance(
                    devant.position, _portailEntree.position))
                + " m), scène attendue " + e.Scene + ".");
        }

        static void CapturerEntree(string slug, Action apres)
        {
            _fichierCaptureEntree = Path.Combine(_dossierEntree,
                (_indexEntree + 1).ToString("00") + "-"
                + EntreeCourante.Slug + "-" + slug + "-"
                + DateTime.Now.ToString("HHmmss-fff",
                    CultureInfo.InvariantCulture) + ".png");
            _tailleCaptureEntree = -1;
            _debutCaptureEntree = EditorApplication.timeSinceStartup;
            _apresCaptureEntree = apres;
            _captureEntreeEnAttente = true;
            Aubelia.PortComplet.IntegrationT1.Editor.QaBatchSoir.CapturerPng(_fichierCaptureEntree);
        }

        // true = capture en cours, la phase attend.
        static bool TickCaptureEntree()
        {
            if (!_captureEntreeEnAttente) return false;
            double ecoule = EditorApplication.timeSinceStartup
                            - _debutCaptureEntree;
            long taille = -1;
            try
            {
                var info = new FileInfo(_fichierCaptureEntree);
                if (info.Exists) taille = info.Length;
            }
            catch (IOException) { }
            if ((taille > 0 && taille == _tailleCaptureEntree
                    && ecoule > 0.3)
                || ecoule >= 6.0)
            {
                _captureEntreeEnAttente = false;
                JournalEntree("capture "
                    + Path.GetFileName(_fichierCaptureEntree)
                    + (taille > 0 ? "" : " (fichier absent, défaut)"));
                var apres = _apresCaptureEntree;
                _apresCaptureEntree = null;
                if (apres != null) apres();
                return true;
            }
            if (taille > 0) _tailleCaptureEntree = taille;
            return true;
        }

        static void MarcherEntree(Vector3 dir)
        {
            _joueur.Moteur.DefinirIntention(dir, false, false);
            if (_joueur.Anim != null)
            {
                _joueur.Anim.Moving =
                    _joueur.Moteur.VitesseHorizontale > 0.35f;
                _joueur.Anim.VitesseHorizontale =
                    _joueur.Moteur.VitesseHorizontale;
                _joueur.Anim.FaceTowards(dir);
            }
        }

        static void JournalPosEntree(string quoi, double ecoule)
        {
            if (ecoule - _dernierJournalEntree < 1.0) return;
            _dernierJournalEntree = ecoule;
            Vector3 p = _joueur.transform.position;
            JournalEntree(quoi + " " + EntreeCourante.Slug + " t="
                + Fmt((float)ecoule) + " s pos (" + Fmt(p.x) + ", "
                + Fmt(p.y) + ", " + Fmt(p.z) + ") vitesse "
                + Fmt(_joueur.Moteur.VitesseHorizontale) + " m/s");
        }

        static void ControleAudioEntree()
        {
            int listeners = 0;
            foreach (var l in UnityEngine.Object
                         .FindObjectsByType<AudioListener>(
                             FindObjectsSortMode.None))
                if (l.enabled) listeners++;
            var emetteurs = new List<string>();
            foreach (var s in UnityEngine.Object
                         .FindObjectsByType<AudioSource>(
                             FindObjectsSortMode.None))
                if (s.name.StartsWith("EmetteurInterieur_"))
                    emetteurs.Add((s.clip != null ? s.clip.name : "?")
                        + (s.isPlaying ? " (joue)" : " (muet)"));
            JournalEntree("audio " + EntreeCourante.Slug
                + " : AudioListener actifs=" + listeners
                + (listeners == 1 ? " OK" : " DÉFAUT (unique attendu)")
                + ", émetteurs intérieurs="
                + (emetteurs.Count > 0
                    ? string.Join(", ", emetteurs.ToArray())
                    : "aucun (musée : calme musique seule attendu)"));
        }

        static void TickEntree()
        {
            if (!_entreeEnCours) return;
            if (!EditorApplication.isPlaying)
            {
                TerminerEntree("Play arrêté", false);
                return;
            }
            if (TickCaptureEntree()) return;
            var e = EntreeCourante;
            string scene = SceneManager.GetActiveScene().name;
            double ecoule = EditorApplication.timeSinceStartup
                            - _debutPhaseEntree;
            switch (_phaseEntree)
            {
                case PhaseEntree.DepartVille:
                    if (!ReprendreJoueurEntree()) return;
                    if (ecoule >= 1.2
                        && (_joueur.Moteur.AuSol || ecoule >= 3.0))
                        CapturerEntree("01-depart-ville", () =>
                        {
                            _phaseEntree = PhaseEntree.MarcheEntree;
                            _debutPhaseEntree =
                                EditorApplication.timeSinceStartup;
                            _dernierJournalEntree = -1;
                            JournalEntree("marche entrée " + e.Slug
                                + " : intention vers le portail…");
                        });
                    return;

                case PhaseEntree.MarcheEntree:
                    if (scene == e.Scene)
                    {
                        _entreeOk = true;
                        _joueur = null;
                        _rig = null;
                        JournalEntree("ENTRÉE PROUVÉE " + e.Slug
                            + " : ville -> " + scene + " en "
                            + Fmt((float)ecoule) + " s de marche.");
                        _phaseEntree = PhaseEntree.ArriveeInterieur;
                        _debutPhaseEntree =
                            EditorApplication.timeSinceStartup;
                        return;
                    }
                    if (!ReprendreJoueurEntree()
                        || _portailEntree == null)
                        return;
                    Vector3 vers = _portailEntree.position
                                   - _joueur.transform.position;
                    vers.y = 0f;
                    if (vers.sqrMagnitude > 0.01f)
                        MarcherEntree(vers.normalized);
                    JournalPosEntree("marche entrée", ecoule);
                    if (ecoule >= 15.0)
                    {
                        _joueur.Moteur.DefinirIntention(
                            Vector3.zero, false, false);
                        JournalEntree("ÉCHEC ENTRÉE " + e.Slug
                            + " : toujours en " + scene + " après "
                            + "15 s (obstacle/trigger/portail).");
                        _bilanEntree.Add(e.Slug
                            + " ÉCHEC entrée (15 s, " + scene + ")");
                        CapturerEntree("01-echec-entree",
                                       EntreeSuivante);
                    }
                    return;

                case PhaseEntree.ArriveeInterieur:
                    if (!ReprendreJoueurEntree())
                    {
                        if (ecoule >= 10.0)
                        {
                            JournalEntree("ÉCHEC " + e.Slug
                                + " : joueur/rig absent dedans "
                                + "après 10 s.");
                            _bilanEntree.Add(e.Slug
                                + " entrée OK, ÉCHEC joueur dedans");
                            TerminerEntree("joueur absent dedans",
                                           false);
                        }
                        return;
                    }
                    if (ecoule >= 1.5
                        && (_joueur.Moteur.AuSol || ecoule >= 4.0))
                    {
                        ControleAudioEntree();
                        CapturerEntree("02-arrivee-interieur", () =>
                        {
                            _phaseEntree = PhaseEntree.MarcheSortie;
                            _debutPhaseEntree =
                                EditorApplication.timeSinceStartup;
                            _dernierJournalEntree = -1;
                            _joueur.transform.rotation =
                                Quaternion.LookRotation(
                                    Vector3.back, Vector3.up);
                            _rig.CadrerYawInitial(180f);
                            JournalEntree("marche sortie " + e.Slug
                                + " : plein sud par la porte…");
                        });
                    }
                    return;

                case PhaseEntree.MarcheSortie:
                    if (!scene.Contains("Interieur"))
                    {
                        _sortieOk = true;
                        _joueur = null;
                        _rig = null;
                        JournalEntree("SORTIE PROUVÉE " + e.Slug
                            + " : -> " + scene + " en "
                            + Fmt((float)ecoule) + " s.");
                        _phaseEntree = PhaseEntree.RetourVille;
                        _debutPhaseEntree =
                            EditorApplication.timeSinceStartup;
                        return;
                    }
                    if (!ReprendreJoueurEntree()) return;
                    MarcherEntree(Vector3.back);
                    JournalPosEntree("marche sortie", ecoule);
                    if (ecoule >= 12.0)
                    {
                        _joueur.Moteur.DefinirIntention(
                            Vector3.zero, false, false);
                        JournalEntree("ÉCHEC SORTIE " + e.Slug
                            + " : toujours dedans après 12 s ; "
                            + "récupération QA par portail ville "
                            + "(échec déjà journalisé, séquence "
                            + "continuée).");
                        CapturerEntree("02-echec-sortie", () =>
                        {
                            PortailsInterieursArt
                                .DemanderChargement(
                                    "ville", e.SpawnDevant);
                            _joueur = null;
                            _rig = null;
                            _phaseEntree = PhaseEntree.RetourVille;
                            _debutPhaseEntree =
                                EditorApplication.timeSinceStartup;
                        });
                    }
                    return;

                case PhaseEntree.RetourVille:
                    if (scene.Contains("Interieur"))
                    {
                        if (ecoule >= 10.0)
                        {
                            _bilanEntree.Add(e.Slug
                                + " entrée " + (_entreeOk
                                    ? "OK" : "ÉCHEC")
                                + ", ÉCHEC retour ville");
                            TerminerEntree("retour ville impossible "
                                + e.Slug, false);
                        }
                        return;
                    }
                    if (!ReprendreJoueurEntree()) return;
                    if (ecoule >= 1.2
                        && (_joueur.Moteur.AuSol || ecoule >= 3.0))
                        CapturerEntree("03-retour-ville", () =>
                        {
                            _bilanEntree.Add(e.Slug + " entrée "
                                + (_entreeOk ? "OK" : "ÉCHEC")
                                + ", sortie "
                                + (_sortieOk ? "OK" : "ÉCHEC"));
                            EntreeSuivante();
                        });
                    return;
            }
        }

        static void EntreeSuivante()
        {
            _indexEntree++;
            if (_indexEntree >= EntreesQa.Length)
            {
                TerminerEntree("terminée", true);
                return;
            }
            StagingVilleEntree();
        }

        static void JournalEntree(string ligne)
        {
            try
            {
                File.AppendAllText(
                    Path.Combine(_dossierEntree, "journal.txt"),
                    ligne + "\n");
            }
            catch (IOException) { }
            Debug.Log("[QA entrée] " + ligne);
        }

        static void TerminerEntree(string raison, bool restaurer)
        {
            _entreeEnCours = false;
            _captureEntreeEnAttente = false;
            EditorApplication.update -= TickEntree;
            EditorApplication.playModeStateChanged -= SurPlay;
            if (_joueur != null && _joueur.Moteur != null)
            {
                _joueur.Moteur.DefinirIntention(
                    Vector3.zero, false, false);
                if (restaurer
                    && SceneManager.GetActiveScene().name
                           .Contains("Ville"))
                {
                    _joueur.Moteur.Teleporter(
                        _posOrigine + Vector3.up * 0.1f);
                    _joueur.transform.rotation = _rotOrigine;
                    if (_rig != null)
                        _rig.CadrerYawInitial(_yawOrigine);
                }
                _joueur.enabled = _joueurEtaitActif;
            }
            int ok = 0;
            foreach (string b in _bilanEntree)
                if (b.Contains("entrée OK, sortie OK")) ok++;
            JournalEntree("BILAN QA entrée " + raison + " : " + ok
                + "/6 entrée+sortie prouvées | "
                + string.Join(" ; ", _bilanEntree.ToArray())
                + " | dossier " + _dossierEntree);
        }

        static void Journal(string ligne)
        {
            try
            {
                File.AppendAllText(Path.Combine(_dossier, "journal.txt"),
                    ligne + "\n");
            }
            catch (IOException) { }
            Debug.Log("[QA intérieurs] " + ligne);
        }

        static void Restaurer()
        {
            if (_joueur != null && _joueur.Moteur != null)
            {
                _joueur.Moteur.Teleporter(_posOrigine + Vector3.up * 0.1f);
                _joueur.transform.rotation = _rotOrigine;
                _joueur.enabled = _joueurEtaitActif;
            }
            if (_rig != null) _rig.CadrerYawInitial(_yawOrigine);
        }

        static void Terminer(string raison, bool restaurer)
        {
            _enCours = false;
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= SurPlay;
            if (restaurer) Restaurer();
            Journal("Tournée " + raison + ".");
        }

        static void TerminerPorte(string raison, bool restaurer)
        {
            _porteEnCours = false;
            EditorApplication.update -= TickPorte;
            EditorApplication.playModeStateChanged -= SurPlay;
            if (_joueur != null && _joueur.Moteur != null)
                _joueur.Moteur.DefinirIntention(Vector3.zero, false, false);
            if (restaurer) Restaurer();
            else if (_joueur != null) _joueur.enabled = _joueurEtaitActif;
            Debug.Log("[QA porte] Terminé : " + raison + ".");
        }
    }
}
