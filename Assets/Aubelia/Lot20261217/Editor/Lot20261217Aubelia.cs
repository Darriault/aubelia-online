// Aubelia - lot 2026-12-17 (demandes Dave du matin) :
// 1) vanne ecluse foret integree au massif (fini la porte random),
// 2) animations Store toutes activees (mapper Humanoid menu 26),
// 3) environnement vivant details/decors toutes maps,
// puis tournee Play captures + journal. Lance via flag executeur :
// Aubelia.Lot20261217.Editor.Lot20261217Aubelia.ExecuterBatch
// Sauvegarde Dave en lecture seule pendant tout le lot (posee par
// le parent via SSH avant transfert, retiree apres verification).
using System;
using System.Collections.Generic;
using System.IO;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aubelia.Lot20261217.Editor
{
    [InitializeOnLoad]
    public static class Lot20261217Aubelia
    {
        struct Point
        {
            public string Scene;
            public string Nom;
            public Vector3 Pos;
            public Vector3 Regard;
            public bool Spawn;
            public string Anim; // null, "incantation", "attaque"
        }

        static Point[] Points =
        {
            new Point { Scene = "T1VilleAbords", Nom = "01-ville-place",
                Pos = new Vector3(0.5f, 2f, -6f),
                Regard = new Vector3(0f, 2f, 10f) },
            new Point { Scene = "T1VilleAbords",
                Nom = "02-ville-incantation-store",
                Pos = new Vector3(0.5f, 2f, -6f),
                Regard = new Vector3(0f, 2f, 10f),
                Anim = "incantation" },
            new Point { Scene = "T1VilleAbords",
                Nom = "03-ville-attaque-store",
                Pos = new Vector3(0.5f, 2f, -6f),
                Regard = new Vector3(0f, 2f, 10f),
                Anim = "attaque" },
            new Point { Scene = "T1VilleAbords", Nom = "04-ville-rue-cours",
                Pos = new Vector3(-10f, 2f, -14f),
                Regard = new Vector3(-18f, 3f, 8f) },
            new Point { Scene = "T1VilleAbords", Nom = "05-abords",
                Pos = new Vector3(2f, 2f, -100f),
                Regard = new Vector3(0f, 2f, -132f) },
            new Point { Scene = "T2Foret", Nom = "06-foret-vanne-ensemble",
                Pos = new Vector3(22f, 2f, 20f),
                Regard = new Vector3(34f, 2f, 31f) },
            new Point { Scene = "T2Foret", Nom = "07-foret-vanne-plateforme",
                Pos = new Vector3(27.5f, 2f, 25.5f),
                Regard = new Vector3(36f, 2f, 30.5f) },
            new Point { Scene = "T2Foret", Nom = "08-foret-clairiere-chemin",
                Pos = new Vector3(-16f, 2f, 0f),
                Regard = new Vector3(10f, 2f, 8f) },
            new Point { Scene = "T2Falaises", Nom = "09-falaises",
                Spawn = true },
            new Point { Scene = "T2Crypte", Nom = "10-crypte",
                Spawn = true },
            new Point { Scene = "T4ValDeGivre", Nom = "11-val-de-givre",
                Spawn = true },
            new Point { Scene = "T4LacMiroir", Nom = "12-lac-miroir",
                Spawn = true },
            new Point { Scene = "TestStore_HumanoidComparaison",
                Nom = "13-animations-comparaison", Spawn = true },
        };

        static string Dossier => Path.GetFullPath(Path.Combine(
            Application.dataPath, "..", "Captures",
            "tournee-lot-20261217-" +
            SessionState.GetString("Lot20261217Stamp", "sans-date")));
        static string FlagTournee => Path.GetFullPath(Path.Combine(
            Application.dataPath, "..", "Captures",
            "tournee-lot-20261217-flag.txt"));
        static string Rapport => Path.GetFullPath(Path.Combine(
            Application.dataPath, "..", "Captures",
            "lot-20261217-rapport.txt"));

        static int _index = -1;
        static double _debutPhase;
        static int _phase;
        static readonly List<string> _journal = new List<string>();

        static Lot20261217Aubelia()
        {
            EditorApplication.update += Tick;
        }

        [MenuItem("Aubelia/Lot 20261217/Tout executer + tournee Play")]
        public static void MenuExecuter() { ExecuterBatch(); }

        public static void ExecuterBatch()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
                EditorApplication.delayCall += ExecuterBatch;
                return;
            }
            var lignes = new List<string>
            {
                "Lot 2026-12-17 demarre " +
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            };
            Etape(lignes, "animations mapper Humanoid (menu 26)",
                () => Aubelia.StorePacks.Editor
                    .MapperHumanoidCopieJoueurAubelia.ExecuterBatch());
            Etape(lignes, "validation animations v2",
                () => ValidationAnimationsSculptes.Valider());
            Etape(lignes, "vanne ecluse integree T2",
                () => Aubelia.PortComplet.Monde.T2.Editor
                    .ReparerVanneEcluseT2.ExecuterBatch());
            Etape(lignes, "environnement vivant toutes maps",
                () => lignes.Add("  bilan: " +
                    Aubelia.EnvironnementVivant.Editor
                        .ConstruireEnvironnementVivant.ExecuterBatch()));
            lignes.Add("integrations terminees " +
                DateTime.Now.ToString("HH:mm:ss") +
                ", tournee Play lancee");
            Directory.CreateDirectory(Path.GetDirectoryName(Rapport));
            File.WriteAllLines(Rapport, lignes);
            DemarrerTournee();
        }

        static void Etape(List<string> lignes, string nom, Action action)
        {
            try
            {
                action();
                lignes.Add("OK " + nom + " " +
                    DateTime.Now.ToString("HH:mm:ss"));
            }
            catch (Exception e)
            {
                lignes.Add("ECHEC " + nom + " : " + e);
                Debug.LogError("[Lot20261217] ECHEC " + nom +
                               " : " + e);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Rapport));
            File.WriteAllLines(Rapport, lignes);
        }

        // Iteration 2 (2026-12-17, apres relecture captures) :
        // vanne polish + environnement densite, tournee ciblee.
        public static void ExecuterIteration2()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
                EditorApplication.delayCall += ExecuterIteration2;
                return;
            }
            var lignes = new List<string>
            {
                "Lot 2026-12-17 iteration 2 demarre " +
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            };
            Etape(lignes, "vanne ecluse polish T2",
                () => Aubelia.PortComplet.Monde.T2.Editor
                    .ReparerVanneEcluseT2.ExecuterBatch());
            Etape(lignes, "environnement vivant densite",
                () => lignes.Add("  bilan: " +
                    Aubelia.EnvironnementVivant.Editor
                        .ConstruireEnvironnementVivant.ExecuterBatch()));
            lignes.Add("iteration 2 terminee " +
                DateTime.Now.ToString("HH:mm:ss") +
                ", tournee Play lancee");
            Directory.CreateDirectory(Path.GetDirectoryName(Rapport));
            File.WriteAllLines(Rapport, lignes);
            Points = PointsIter2();
            _mode = "iter2";
            DemarrerTournee();
        }

        static Point[] PointsIter2()
        {
            return new[]
            {
                new Point { Scene = "T2Foret",
                    Nom = "01-vanne-ensemble-canal-tunnel",
                    Pos = new Vector3(27.5f, 2f, 21f),
                    Regard = new Vector3(31f, 2f, 32f) },
                new Point { Scene = "T2Foret",
                    Nom = "02-vanne-plateforme-volant",
                    Pos = new Vector3(28.5f, 2f, 25f),
                    Regard = new Vector3(34f, 2f, 30f) },
                new Point { Scene = "T2Foret",
                    Nom = "03-foret-chemin-clairiere",
                    Pos = new Vector3(-16f, 2f, 0f),
                    Regard = new Vector3(10f, 2f, 8f) },
                new Point { Scene = "T1VilleAbords",
                    Nom = "04-ville-place",
                    Pos = new Vector3(0.5f, 2f, -6f),
                    Regard = new Vector3(0f, 2f, 10f) },
                new Point { Scene = "T1VilleAbords",
                    Nom = "05-ville-cours-rue",
                    Pos = new Vector3(-10f, 2f, -14f),
                    Regard = new Vector3(-18f, 3f, 8f) },
                new Point { Scene = "T1VilleAbords",
                    Nom = "06-abords",
                    Pos = new Vector3(2f, 2f, -100f),
                    Regard = new Vector3(0f, 2f, -132f) },
                new Point { Scene = "T4ValDeGivre",
                    Nom = "07-val-de-givre", Spawn = true },
                new Point { Scene = "T2Crypte",
                    Nom = "08-crypte", Spawn = true },
                new Point { Scene = "T4MaraisDeBrume",
                    Nom = "09-marais", Spawn = true },
                new Point { Scene = "T4LacMiroir",
                    Nom = "10-lac-miroir", Spawn = true },
            };
        }

        static string _mode = "";

        // Correctif video Dave 2026-12-17 : controller Store
        // 100 % Humanoid (UAL convertis) + grip epee, tournee zoom.
        public static void ExecuterAnimationsGrip()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.ExitPlaymode();
                EditorApplication.delayCall += ExecuterAnimationsGrip;
                return;
            }
            var lignes = new List<string>
            {
                "Animations grip 2026-12-17 demarre " +
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            };
            Etape(lignes, "mapper Humanoid 100% (menu 26)",
                () => Aubelia.StorePacks.Editor
                    .MapperHumanoidCopieJoueurAubelia.ExecuterBatch());
            Etape(lignes, "validation animations v2",
                () => ValidationAnimationsSculptes.Valider());
            Directory.CreateDirectory(Path.GetDirectoryName(Rapport));
            File.WriteAllLines(Rapport, lignes);
            Points = PointsGrip();
            _mode = "grip";
            DemarrerTournee();
        }

        static Point[] PointsGrip()
        {
            Point P(string nom, string anim) => new Point
            {
                Scene = "T1VilleAbords", Nom = nom,
                Pos = new Vector3(0.5f, 2f, -6f),
                Regard = new Vector3(0f, 2f, 10f), Anim = anim,
            };
            return new[]
            {
                P("01-idle-zoom", "idle"),
                P("02-incantation-zoom", "incantation"),
                P("03-sort-zoom", "sort"),
                P("04-attaque-zoom", "attaque"),
                P("05-attaque2-zoom", "attaque2"),
                P("06-blocage-zoom", "blocage"),
            };
        }

        static void DemarrerTournee()
        {
            SessionState.SetString("Lot20261217Stamp",
                DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(Dossier);
            _index = 0;
            _phase = 0;
            _debutPhase = EditorApplication.timeSinceStartup;
            File.WriteAllText(FlagTournee, "0\n" + _mode);
            OuvrirScene(Points[0].Scene);
            EditorApplication.EnterPlaymode();
        }

        static void OuvrirScene(string nom)
        {
            string chemin = nom.StartsWith("TestStore")
                ? "Assets/Aubelia/StorePacks/ScenesTest/" + nom +
                  ".unity"
                : "Assets/Scenes/PortComplet/" + nom + ".unity";
            EditorSceneManager.OpenScene(chemin);
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying) return;
            if (_index < 0)
            {
                if (!File.Exists(FlagTournee)) return;
                var lignesFlag = File.ReadAllText(FlagTournee)
                    .Split('\n');
                if (!int.TryParse(lignesFlag[0].Trim(),
                        out _index)) return;
                _mode = lignesFlag.Length > 1
                    ? lignesFlag[1].Trim() : "";
                if (_mode == "iter2") Points = PointsIter2();
                if (_mode == "grip") Points = PointsGrip();
                _phase = 0;
                _debutPhase = EditorApplication.timeSinceStartup;
            }
            if (_index >= Points.Length) { Terminer(); return; }
            var point = Points[_index];
            double ecoule =
                EditorApplication.timeSinceStartup - _debutPhase;

            // Foret : arrivee explicite comme un portail (continuite
            // de zone sauvee), meme patron que la tournee Store.
            if (point.Scene == "T2Foret" &&
                SceneManager.GetActiveScene().name != "T2Foret")
            {
                var j0 = UnityEngine.Object
                    .FindFirstObjectByType<JoueurT1>();
                if (j0 == null || ecoule < 4.0) return;
                var typePont = Type.GetType(
                    "Aubelia.PortComplet.IntegrationT2." +
                    "PontEvenementsT2, Assembly-CSharp");
                if (typePont != null)
                {
                    var flags = System.Reflection.BindingFlags
                        .Static | System.Reflection.BindingFlags.NonPublic;
                    typePont.GetField("_zoneEnAttente", flags)
                        .SetValue(null, "foret");
                    typePont.GetField("_positionEnAttente", flags)
                        .SetValue(null, true);
                    typePont.GetField("_posEnAttente", flags)
                        .SetValue(null, point.Pos);
                    typePont.GetField("_rotEnAttente", flags)
                        .SetValue(null, 90f);
                }
                _debutPhase = EditorApplication.timeSinceStartup;
                SceneManager.LoadScene("T2Foret");
                return;
            }

            if (_phase == 0)
            {
                var joueur = UnityEngine.Object
                    .FindFirstObjectByType<JoueurT1>();
                bool pret = point.Spawn
                    ? ecoule > 6.0
                    : joueur != null && joueur.Moteur != null &&
                      ecoule > 3.0;
                if (!pret && ecoule < 15.0) return;
                if (!point.Spawn && joueur != null &&
                    joueur.Moteur != null)
                {
                    joueur.Moteur.Teleporter(point.Pos);
                    Vector3 dir = point.Regard - point.Pos;
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 0.01f)
                    {
                        dir.Normalize();
                        joueur.transform.rotation =
                            Quaternion.LookRotation(dir, Vector3.up);
                        var rig = UnityEngine.Object
                            .FindFirstObjectByType<CameraRig>();
                        if (rig != null)
                            rig.CadrerYawInitial(
                                Mathf.Atan2(dir.x, dir.z) *
                                Mathf.Rad2Deg);
                            if (_mode == "grip")
                                rig.AppliquerCadrageInterieur();
                    }
                }
                _phase = 1;
                _debutPhase = EditorApplication.timeSinceStartup;
                return;
            }
            if (_phase == 1)
            {
                if (ecoule < 2.2) return;
                if (point.Anim != null)
                {
                    DeclencherAnim(point.Anim);
                    _phase = 2;
                    _debutPhase = EditorApplication.timeSinceStartup;
                    return;
                }
                Capturer(point);
                _phase = 3;
                _debutPhase = EditorApplication.timeSinceStartup;
                return;
            }
            if (_phase == 2)
            {
                // Laisser le geste Store monter au pic.
                if (ecoule < 0.55) return;
                Capturer(point);
                _phase = 3;
                _debutPhase = EditorApplication.timeSinceStartup;
                return;
            }
            if (ecoule < 1.5) return;
            _index++;
            File.WriteAllText(FlagTournee,
                _index + "\n" + _mode);
            if (_index >= Points.Length) { Terminer(); return; }
            _phase = 0;
            _debutPhase = EditorApplication.timeSinceStartup;
            var suivant = Points[_index];
            if (suivant.Scene != point.Scene)
                SceneManager.LoadScene(suivant.Scene);
        }

        static Animator AnimatorJoueur()
        {
            var joueur = UnityEngine.Object
                .FindFirstObjectByType<JoueurT1>();
            if (joueur == null) return null;
            Animator meilleur = null;
            foreach (var a in joueur.GetComponentsInChildren
                         <Animator>(true))
                if (a.runtimeAnimatorController != null)
                    meilleur = a;
            return meilleur;
        }

        static void DeclencherAnim(string anim)
        {
            var a = AnimatorJoueur();
            if (a == null)
            {
                _journal.Add("ANIM " + anim + " : animator absent");
                return;
            }
            a.SetBool("Incantation", anim == "incantation");
            if (anim == "sort") a.SetTrigger("Sort");
            else if (anim == "attaque") a.SetTrigger("Attaque");
            else if (anim == "attaque2") a.SetTrigger("Attaque2");
            else if (anim == "blocage") a.SetTrigger("Blocage");
            _journal.Add("ANIM declenchee " + anim);
        }

        static void Capturer(Point point)
        {
            Directory.CreateDirectory(Dossier);
            string chemin = Path.Combine(Dossier, point.Nom + ".png");
            var jj = UnityEngine.Object
                .FindFirstObjectByType<JoueurT1>();
            var a = AnimatorJoueur();
            _journal.Add(point.Nom +
                " sceneDemandee=" + point.Scene +
                " sceneReelle=" +
                SceneManager.GetActiveScene().name +
                " joueur=" + (jj != null
                    ? jj.transform.position.ToString() : "absent") +
                " controller=" + (a != null &&
                    a.runtimeAnimatorController != null
                    ? a.runtimeAnimatorController.name : "-") +
                " avatarHuman=" + (a != null && a.avatar != null
                    ? a.avatar.isHuman.ToString() : "-") +
                Metriques(a, jj) +
                " capture=" + chemin);
            ScreenCapture.CaptureScreenshot(chemin);
            Debug.Log("[Lot20261217] " + point.Nom);
        }

        static string Metriques(Animator a, JoueurT1 jj)
        {
            if (a == null || jj == null) return "";
            var hips = a.GetBoneTransform(HumanBodyBones.Hips);
            var piedL = a.GetBoneTransform(HumanBodyBones.LeftFoot);
            var piedR = a.GetBoneTransform(HumanBodyBones.RightFoot);
            Transform epee = null;
            foreach (var t in jj.GetComponentsInChildren<Transform>(true))
                if (t.name == "Epee") epee = t;
            float sol = jj.transform.position.y;
            return " hipsY=" + (hips != null
                    ? (hips.position.y - sol).ToString("0.00") : "-") +
                " piedMinY=" + (piedL != null && piedR != null
                    ? (Mathf.Min(piedL.position.y, piedR.position.y)
                        - sol).ToString("0.00") : "-") +
                " epeePos=" + (epee != null
                    ? epee.position.ToString() : "-") +
                " epeeHaut=" + (epee != null
                    ? epee.up.ToString() : "-") +
                " etat=" + a.GetCurrentAnimatorStateInfo(0)
                    .shortNameHash;
        }

        static void Terminer()
        {
            try
            {
                Directory.CreateDirectory(Dossier);
                File.WriteAllLines(Path.Combine(Dossier,
                    "journal.txt"), _journal);
                if (File.Exists(FlagTournee))
                    File.Delete(FlagTournee);
                File.AppendAllText(Rapport,
                    "\ntournee terminee " +
                    DateTime.Now.ToString("HH:mm:ss") +
                    " dossier=" + Dossier + "\n");
            }
            catch (Exception e)
            {
                Debug.LogError("[Lot20261217] journal : " +
                               e.Message);
            }
            _index = -1;
            EditorApplication.ExitPlaymode();
            EditorApplication.delayCall += () =>
            {
                // Laisser Unity ouvert sur l'accueil pour Dave.
                EditorSceneManager.OpenScene(
                    "Assets/Scenes/PortComplet/T5Accueil.unity");
            };
        }
    }
}
