// QA marche reelle remplissage v2 (2026-12-18) : le personnage
// marche vraiment (CharacterController.Move, collisions reelles)
// sur les trajets des captures defectueuses, camera basse par
// defaut, captures aux points exacts. Aucune scene sauvegardee,
// sauvegarde protegee en lecture seule cote protocole.
// Declencheur : QaMarcheRemplissage.trigger a la racine.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;

namespace Aubelia.Blueprint.Editor
{
    [InitializeOnLoad]
    public static class QaMarcheRemplissage20261218
    {
        static string Racine =>
            Directory.GetParent(Application.dataPath).FullName;
        static string Dossier => Path.Combine(Racine, "Captures",
            "remplissage-visible-20261218", "marche-v2");

        static string LireS(string c, string d = "") =>
            SessionState.GetString("QaMarche" + c, d);
        static void EcrireS(string c, string v) =>
            SessionState.SetString("QaMarche" + c, v);
        static int LireI(string c, int d = 0) =>
            SessionState.GetInt("QaMarche" + c, d);
        static void EcrireI(string c, int v) =>
            SessionState.SetInt("QaMarche" + c, v);
        static bool LireB(string c) =>
            SessionState.GetBool("QaMarche" + c, false);
        static void EcrireB(string c, bool v) =>
            SessionState.SetBool("QaMarche" + c, v);

        static double _prochain;
        static double _debutPhase;
        static JoueurT1 _joueur;
        static CharacterController _cc;
        static CameraRig _rig;
        static int _etape;
        static Vector3 _posPrecedente;
        static double _dernierProgres;
        static float _distanceParcourue;
        static double _dernierTick;
        static double _contournementJusqua;
        static float _sensContournement = 1f;

        sealed class Trajet
        {
            public string Scene;
            public Vector3[] Points;
            public float YawCapture;
            public string NomCapture;
        }

        static readonly Trajet[] Trajets =
        {
            new Trajet { Scene = "T2Foret", YawCapture = 90f,
                NomCapture = "marche-foret-centre",
                Points = new[] {
                    new Vector3(-20f, 2f, -6f),
                    new Vector3(-10f, 2f, -8f),
                    new Vector3(0.5f, 2f, -4.5f),
                    new Vector3(6f, 2f, -10f),
                    new Vector3(16f, 2f, -9f),
                    new Vector3(30f, 2f, 7f) } },
            new Trajet { Scene = "T3Mines1_10", YawCapture = 0f,
                NomCapture = "marche-mines-centre",
                Points = new[] {
                    new Vector3(15.2f, 1f, -34.1f),
                    new Vector3(6f, 1f, -26f),
                    new Vector3(4f, 1f, -20f),
                    new Vector3(0f, 1f, -10f),
                    new Vector3(0.5f, 1f, -4.5f),
                    new Vector3(-2f, 1f, 12f),
                    new Vector3(-4.7f, 1f, 34f) } },
            new Trajet { Scene = "T4ValDeGivre", YawCapture = 90f,
                NomCapture = "marche-givre-place",
                Points = new[] {
                    new Vector3(-66f, 3f, -12f),
                    new Vector3(-58f, 3f, 4f),
                    new Vector3(-50f, 3f, 16f),
                    new Vector3(-43f, 3f, 20f) } },
        };

        static QaMarcheRemplissage20261218()
        {
            EditorApplication.update -= TickTrigger;
            EditorApplication.update += TickTrigger;
            if (LireB("Actif"))
            {
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
        }

        static void TickTrigger()
        {
            double t = EditorApplication.timeSinceStartup;
            if (t < _prochain) return;
            _prochain = t + 2.0;
            if (LireB("Actif") || EditorApplication.isPlaying ||
                EditorApplication.isCompiling) return;
            string trigger = Path.Combine(Racine,
                "QaMarcheRemplissage.trigger");
            if (!File.Exists(trigger)) return;
            try { File.Delete(trigger); } catch { }
            if (SceneManager.GetActiveScene().isDirty)
            {
                Debug.LogError("[QaMarche] Scene dirty, refus.");
                return;
            }
            Directory.CreateDirectory(Dossier);
            EcrireI("Index", 0);
            EcrireB("Actif", true);
            EcrireS("Phase", "ouvrir");
            Log("=== QA marche reelle debut");
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static void Log(string s)
        {
            Directory.CreateDirectory(Dossier);
            try
            {
                File.AppendAllText(Path.Combine(Dossier, "journal.txt"),
                    DateTime.Now.ToString("HH:mm:ss ") + s + "\n");
            }
            catch { }
            Debug.Log("[QaMarche] " + s);
        }

        static string CheminScene(string nom)
        {
            foreach (var s in EditorBuildSettings.scenes)
                if (s.enabled &&
                    Path.GetFileNameWithoutExtension(s.path) == nom)
                    return s.path;
            return null;
        }

        static void Tick()
        {
            if (!LireB("Actif")) return;
            string phase = LireS("Phase");
            int index = LireI("Index");
            if (index >= Trajets.Length)
            {
                Terminer();
                return;
            }
            var trajet = Trajets[index];
            if (phase == "ouvrir")
            {
                string chemin = CheminScene(trajet.Scene);
                if (chemin == null) { EcrireI("Index", index + 1); return; }
                EditorSceneManager.OpenScene(chemin, OpenSceneMode.Single);
                EcrireS("Phase", "play");
                _debutPhase = EditorApplication.timeSinceStartup;
                EditorApplication.isPlaying = true;
                return;
            }
            if (phase == "play")
            {
                if (!EditorApplication.isPlaying) return;
                if (EditorApplication.timeSinceStartup - _debutPhase < 2.5)
                    return;
                _joueur = UnityEngine.Object
                    .FindFirstObjectByType<JoueurT1>();
                _rig = UnityEngine.Object
                    .FindFirstObjectByType<CameraRig>();
                if (_joueur == null)
                {
                    Log(trajet.Scene + " JOUEUR INTROUVABLE");
                    EcrireS("Phase", "sortir");
                    _debutPhase = EditorApplication.timeSinceStartup;
                    return;
                }
                _cc = _joueur.GetComponent<CharacterController>();
                _joueur.enabled = false;
                // Depart du trajet (teleportation de depart seulement,
                // ensuite marche reelle point par point).
                if (_cc != null) _cc.enabled = false;
                _joueur.transform.position = trajet.Points[0];
                if (_cc != null) _cc.enabled = true;
                if (_rig != null) _rig.CadrerYawInitial(trajet.YawCapture);
                _etape = 1;
                _dernierTick = 0;
                Screen.SetResolution(1920, 1080, false);
                PreparerGameView();
                _distanceParcourue = 0f;
                _posPrecedente = _joueur.transform.position;
                _dernierProgres = EditorApplication.timeSinceStartup;
                Log(trajet.Scene + " depart " +
                    _joueur.transform.position.ToString("0.0") +
                    " cc=" + (_cc != null));
                EcrireS("Phase", "marcher");
                _debutPhase = EditorApplication.timeSinceStartup;
                return;
            }
            if (phase == "marcher")
            {
                if (!EditorApplication.isPlaying || _joueur == null) return;
                double t = EditorApplication.timeSinceStartup;
                if (t - _debutPhase > 90)
                {
                    Log(trajet.Scene + " TIMEOUT marche etape=" + _etape);
                    Capturer(trajet);
                    EcrireS("Phase", "attendre-capture");
                    _debutPhase = t;
                    return;
                }
                Vector3 cible = trajet.Points[_etape];
                Vector3 pos = _joueur.transform.position;
                Vector3 delta = cible - pos;
                delta.y = 0f;
                if (delta.magnitude < 0.8f)
                {
                    Log(trajet.Scene + " point " + _etape + " atteint pos=" +
                        pos.ToString("0.0") + " distance=" +
                        _distanceParcourue.ToString("0.0") + "m");
                    if ((trajet.Scene == "T2Foret" && _etape == 2) ||
                        (trajet.Scene == "T3Mines1_10" && _etape == 4) ||
                        (trajet.Scene == "T4ValDeGivre" && _etape == 2))
                        Capturer(trajet);
                    _etape++;
                    if (_etape >= trajet.Points.Length)
                    {
                        EcrireS("Phase", "attendre-capture");
                        _debutPhase = t;
                    }
                    return;
                }
                Vector3 dir = delta.normalized;
                if (t < _contournementJusqua)
                {
                    Vector3 lateral = new Vector3(-dir.z, 0f, dir.x) *
                        _sensContournement;
                    dir = (dir * 0.35f + lateral).normalized;
                }
                _joueur.transform.rotation = Quaternion.LookRotation(dir);
                double maintenant = EditorApplication.timeSinceStartup;
                float dt = _dernierTick > 0
                    ? Mathf.Clamp((float)(maintenant - _dernierTick),
                        0f, 0.05f) : 0.016f;
                _dernierTick = maintenant;
                Vector3 mouvement = dir * 4.2f * dt +
                    Vector3.down * 2.5f * dt;
                if (_cc != null && _cc.enabled) _cc.Move(mouvement);
                else _joueur.transform.position += mouvement;
                float pas = Vector3.Distance(pos,
                    _joueur.transform.position);
                _distanceParcourue += pas;
                if (pas > 0.005f) _dernierProgres = t;
                else if (t - _dernierProgres > 1.2 &&
                    t >= _contournementJusqua)
                {
                    // Contournement comme un joueur : pas de cote
                    // 1,4 s, sens alterne si ca ne degage pas.
                    _contournementJusqua = t + 1.4;
                    _sensContournement = -_sensContournement;
                    _dernierProgres = t;
                    Log(trajet.Scene + " contournement sens=" +
                        _sensContournement + " pos=" +
                        _joueur.transform.position.ToString("0.0"));
                }
                else if (t - _dernierProgres > 6)
                {
                    Log(trajet.Scene + " BLOQUE etape=" + _etape +
                        " pos=" + _joueur.transform.position.ToString("0.0") +
                        " cible=" + cible.ToString("0.0"));
                    Capturer(trajet);
                    EcrireS("Phase", "attendre-capture");
                    _debutPhase = t;
                }
                return;
            }
            if (phase == "attendre-capture")
            {
                if (EditorApplication.timeSinceStartup - _debutPhase < 1.5)
                    return;
                EcrireS("Phase", "sortir");
                _debutPhase = EditorApplication.timeSinceStartup;
                EditorApplication.isPlaying = false;
                return;
            }
            if (phase == "sortir")
            {
                if (EditorApplication.isPlaying) return;
                if (EditorApplication.timeSinceStartup - _debutPhase < 1.5)
                    return;
                Log(trajet.Scene + " termine distance=" +
                    _distanceParcourue.ToString("0.0") + "m");
                EcrireI("Index", index + 1);
                EcrireS("Phase", "ouvrir");
            }
        }

        static void PreparerGameView()
        {
            try
            {
                var asm = typeof(EditorWindow).Assembly;
                var sizesType = asm.GetType("UnityEditor.GameViewSizes");
                var singleton = typeof(ScriptableSingleton<>)
                    .MakeGenericType(sizesType);
                object sizes = singleton.GetProperty("instance",
                    BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Static).GetValue(null);
                object groupe = sizesType.GetMethod("GetGroup")
                    .Invoke(sizes, new object[]
                        { GameViewSizeGroupType.Standalone });
                string[] textes = (string[])groupe.GetType()
                    .GetMethod("GetDisplayTexts").Invoke(groupe, null);
                int index = -1;
                for (int i = 0; i < textes.Length; i++)
                    if (textes[i].Contains("1920x1080")) { index = i; break; }
                var gvType = asm.GetType("UnityEditor.GameView");
                var fenetre = EditorWindow.GetWindow(gvType);
                var prop = gvType.GetProperty("selectedSizeIndex",
                    BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Instance);
                if (index >= 0) prop.SetValue(fenetre, index);
                fenetre.maximized = true;
                fenetre.Focus();
                Log("GameView 1920x1080 index=" + index);
            }
            catch (Exception e) { Log("GameView erreur " + e.Message); }
        }

        static void Capturer(Trajet trajet)
        {
            string fichier = Path.Combine(Dossier,
                trajet.NomCapture + "-" +
                DateTime.Now.ToString("HHmmssfff") + ".png");
            ScreenCapture.CaptureScreenshot(fichier);
            Log(trajet.Scene + " capture " + fichier + " pos=" +
                (_joueur != null
                    ? _joueur.transform.position.ToString("0.0") : "?") +
                " camera=" + (Camera.main != null
                    ? Camera.main.transform.position.ToString("0.0") : "?"));
        }

        static void Terminer()
        {
            EcrireB("Actif", false);
            EditorApplication.update -= Tick;
            EditorSceneManager.OpenScene(
                "Assets/Scenes/PortComplet/T5Accueil.unity",
                OpenSceneMode.Single);
            Log("=== QA marche reelle TERMINEE, retour T5Accueil hors Play");
        }
    }
}
