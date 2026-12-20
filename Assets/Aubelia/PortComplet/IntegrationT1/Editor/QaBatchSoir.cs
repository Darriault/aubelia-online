// Aubelia Online — QA batchmode (2026-12-16 soir).
// Lance une tournée QA existante en Play depuis la ligne de commande :
//   Unity -batchmode -projectPath <proj> -executeMethod
//     Aubelia.PortComplet.IntegrationT1.Editor.QaBatchSoir.Ville
// (sans -quit : cet outil quitte Unity lui-même à la fin du journal.)
// Outil editor-only : aucun design, aucune écriture de scène/sauvegarde.
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aubelia.PortComplet.IntegrationT1.Editor
{
    [InitializeOnLoad]
    public static class QaBatchSoir
    {
        static string _mode;
        static double _debut;
        static bool _lance;
        static DateTime _avant;

        static string FichierFlag => Path.GetFullPath(Path.Combine(
            Application.dataPath, "..", "Captures", "qa-batch-soir.txt"));

        static QaBatchSoir()
        {
            EditorApplication.update += Tick;
        }

        /// <summary>Capture PNG : ScreenCapture en GUI ; en batchmode
        /// (ScreenCapture n'écrit rien, prouvé 2026-12-16 soir),
        /// rendu caméra principale vers RenderTexture 1920x1080.
        /// Le HUD overlay n'apparaît pas en batchmode (défaut nommé).</summary>
        public static void CapturerPng(string chemin)
        {
            if (!Application.isBatchMode)
            {
                ScreenCapture.CaptureScreenshot(chemin);
                return;
            }
            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogError("[QA batch soir] Camera.main absente, "
                    + "capture impossible : " + chemin);
                return;
            }
            var rt = new RenderTexture(1920, 1080, 24);
            var ancien = cam.targetTexture;
            var actif = RenderTexture.active;
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1920, 1080,
                    TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                tex.Apply();
                File.WriteAllBytes(chemin, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
            }
            finally
            {
                cam.targetTexture = ancien;
                RenderTexture.active = actif;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
            }
        }

        public static void Ville() => Demarrer("ville");
        public static void EntreeInterieurs() => Demarrer("entree");
        public static void Portails() => Demarrer("portails");
        public static void P0AnimationsVille() => Demarrer("p0");

        public static void ValiderT1()
        {
            EditorSceneManager.OpenScene(
                "Assets/Scenes/PortComplet/T1VilleAbords.unity");
            Debug.Log("[QA batch soir] Valider ancrages T1");
            Aubelia.PortComplet.Monde.T1.Editor
                .ConstruireT1VilleAbords.ValiderAncrages();
            Debug.Log("[QA batch soir] Valider intégration T1");
            ConstruireSceneT1Complete.Valider();
            Debug.Log("[QA batch soir] Valider registre des zones");
            Aubelia.PortComplet.Monde.Editor
                .ConstruireBoucleVilleForet.ValiderRegistre();
            Debug.Log("[QA batch soir] validateurs T1 terminés");
        }

        public static void ValiderT5()
        {
            Debug.Log("[QA batch soir] Valider intégration T5");
            Aubelia.PortComplet.IntegrationT5.Editor
                .ValiderIntegrationT5.Valider();
            Debug.Log("[QA batch soir] validateur T5 terminé");
        }

        static void Demarrer(string mode)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FichierFlag));
            File.WriteAllText(FichierFlag, mode);
            _mode = mode;
            _avant = DateTime.Now.AddSeconds(-5);
            _debut = EditorApplication.timeSinceStartup;
            _lance = false;
            Debug.Log("[QA batch soir] mode=" + mode
                + " ouverture T1VilleAbords puis Play");
            EditorSceneManager.OpenScene(
                "Assets/Scenes/PortComplet/T1VilleAbords.unity");
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            if (_mode == null)
            {
                // Après rechargement de domaine (entrée en Play) :
                // reprendre depuis le fichier flag.
                try
                {
                    if (!File.Exists(FichierFlag)) return;
                    _mode = File.ReadAllText(FichierFlag).Trim();
                    _avant = File.GetLastWriteTime(FichierFlag)
                        .AddSeconds(-5);
                    _debut = EditorApplication.timeSinceStartup;
                    _lance = SessionState.GetBool(
                        "QaBatchSoirLance", false);
                }
                catch { return; }
            }
            double ecoule = EditorApplication.timeSinceStartup - _debut;
            if (ecoule > 900)
            {
                Debug.LogError("[QA batch soir] TIMEOUT 900 s mode="
                    + _mode);
                Finir(2);
                return;
            }
            if (!EditorApplication.isPlaying) return;
            if (!_lance)
            {
                if (ecoule < 8) return; // laisser la scène s'assembler
                string type = _mode == "ville"
                    ? "Aubelia.PortComplet.IntegrationT1.Editor.TourneeQaT1"
                    : _mode == "portails"
                    ? "Aubelia.PortComplet.IntegrationT1.Editor.QaPortailsMarche"
                    : _mode == "p0"
                    ? "Aubelia.PortComplet.IntegrationT1.Editor.QaP0AnimationsVille"
                    : "Aubelia.PortComplet.IntegrationT5.Editor.TourneeQaInterieurs";
                string methode = _mode == "entree" ? "LancerEntree" : "Lancer";
                var t = Type.GetType(type + ", Assembly-CSharp-Editor");
                if (t == null)
                {
                    foreach (var asm in AppDomain.CurrentDomain
                                 .GetAssemblies())
                    {
                        t = asm.GetType(type);
                        if (t != null) break;
                    }
                }
                if (t == null)
                {
                    Debug.LogError("[QA batch soir] type introuvable "
                        + type);
                    Finir(3);
                    return;
                }
                var m = t.GetMethod(methode,
                    BindingFlags.Static | BindingFlags.NonPublic
                    | BindingFlags.Public);
                if (m == null)
                {
                    Debug.LogError("[QA batch soir] méthode introuvable "
                        + methode);
                    Finir(3);
                    return;
                }
                Debug.Log("[QA batch soir] invocation " + type + "."
                    + methode + " scène="
                    + SceneManager.GetActiveScene().name);
                m.Invoke(null, null);
                _lance = true;
                SessionState.SetBool("QaBatchSoirLance", true);
                return;
            }
            // Fin détectée par le journal de la tournée.
            string motif = _mode == "ville" ? "tournee-qa-*"
                : _mode == "portails" ? "qa-portails-marche-*"
                : _mode == "p0" ? "qa-p0-animations-ville-*"
                : "qa-entree-interieurs-*";
            string marqueur = _mode == "ville" ? "Tournée terminée"
                : _mode == "portails" ? "BILAN QA portails"
                : _mode == "p0" ? "BILAN QA p0 animations ville"
                : "BILAN QA entrée";
            string racine = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "Captures"));
            try
            {
                foreach (string dossier in Directory.GetDirectories(
                             racine, motif))
                {
                    if (Directory.GetLastWriteTime(dossier) < _avant)
                        continue;
                    string journal = Path.Combine(dossier, "journal.txt");
                    if (!File.Exists(journal)) continue;
                    string texte = File.ReadAllText(journal);
                    if (texte.Contains(marqueur))
                    {
                        Debug.Log("[QA batch soir] FIN journal=" + journal);
                        Finir(0);
                        return;
                    }
                }
            }
            catch (IOException) { }
        }

        static void Finir(int code)
        {
            try { File.Delete(FichierFlag); } catch { }
            SessionState.SetBool("QaBatchSoirLance", false);
            _mode = null;
            if (EditorApplication.isPlaying)
                EditorApplication.ExitPlaymode();
            EditorApplication.Exit(code);
        }
    }
}
