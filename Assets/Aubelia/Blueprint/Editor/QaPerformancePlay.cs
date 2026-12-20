// QA performance Play (2026-12-17) : mesure ProfilerRecorder +
// FrameTimingManager en Game view 1920x1080, préréglage Moyen
// forcé, sur toutes les scènes cochées de BuildSettings
// (27 cartes + 6 intérieurs + accueil), rotation caméra 360°
// par phase. Phase A = Moyen fidèle (VSync, plafond 60) ;
// phase B = même rendu, plafond retiré seulement, pour mesurer
// la marge réelle. Aucune scène sauvegardée, aucun portail
// traversé, sauvegarde protégée côté protocole (lecture seule).
// Déclencheur : fichier QaPerformancePlay.trigger à la racine du
// projet, ligne 1 = étiquette du run (ex. baseline), ligne 2
// optionnelle = liste de scènes séparées par des virgules.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Unity.Profiling;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Monde.T5;

namespace Aubelia.Blueprint.Editor
{
    [InitializeOnLoad]
    public static class QaPerformancePlay
    {
        static string LireS(string cle, string defaut = "") =>
            SessionState.GetString("QaPerf" + cle, defaut);
        static void EcrireS(string cle, string valeur) =>
            SessionState.SetString("QaPerf" + cle, valeur);
        static int LireI(string cle, int defaut = 0) =>
            SessionState.GetInt("QaPerf" + cle, defaut);
        static void EcrireI(string cle, int valeur) =>
            SessionState.SetInt("QaPerf" + cle, valeur);
        static bool LireB(string cle) =>
            SessionState.GetBool("QaPerf" + cle, false);
        static void EcrireB(string cle, bool valeur) =>
            SessionState.SetBool("QaPerf" + cle, valeur);
        static float LireF(string cle, float defaut = 0f) =>
            SessionState.GetFloat("QaPerf" + cle, defaut);
        static void EcrireF(string cle, float valeur) =>
            SessionState.SetFloat("QaPerf" + cle, valeur);

        static string Racine =>
            Directory.GetParent(Application.dataPath).FullName;
        static string Dossier => LireS("Dossier");
        static string Phase { get => LireS("Phase"); set => EcrireS("Phase", value); }

        static readonly string[] Compteurs =
        {
            "Draw Calls Count", "SetPass Calls Count",
            "Triangles Count", "Vertices Count",
            "Shadow Casters Count", "Visible Skinned Meshes Count",
            "Standard Draw Calls Count", "Standard Instances Count",
            "SRP Batcher Draw Calls Count",
            "SRP Batcher Instances Count",
            "Standard Instanced Draw Calls Count",
            "Standard Instanced Instances Count",
            "BRG Draw Calls Count", "Batches Count",
        };

        // État d'échantillonnage (statiques : vivent le temps d'une
        // phase Play, le domain reload n'arrive qu'à l'entrée/sortie).
        static readonly List<ProfilerRecorder> _recorders =
            new List<ProfilerRecorder>();
        static readonly List<string> _recorderNoms =
            new List<string>();
        static readonly List<float> _dtMs = new List<float>();
        static readonly List<float> _cpuMs = new List<float>();
        static readonly List<float> _gpuMs = new List<float>();
        static readonly List<float> _mainMs = new List<float>();
        static readonly List<float> _renderMs = new List<float>();
        static readonly List<string> _brut = new List<string>();
        static readonly FrameTiming[] _timings = new FrameTiming[1];
        static int _dernierFrame = -1;
        static CameraRig _rig;
        static float _yaw0;
        static double _phaseDebut;
        static double _phaseDuree;

        static double _prochainTrigger;

        static QaPerformancePlay()
        {
            EditorApplication.update -= TickTrigger;
            EditorApplication.update += TickTrigger;
            if (LireB("Actif"))
            {
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
        }

        // Poll du déclencheur : un trigger déposé après le domain
        // reload doit partir sans recompilation forcée.
        static void TickTrigger()
        {
            double t = EditorApplication.timeSinceStartup;
            if (t < _prochainTrigger) return;
            _prochainTrigger = t + 2.0;
            if (LireB("Actif") || EditorApplication.isPlaying ||
                EditorApplication.isCompiling) return;
            string trigger = Path.Combine(Racine,
                "QaPerformancePlay.trigger");
            if (!File.Exists(trigger)) return;
            string[] lignes = File.ReadAllLines(trigger);
            try { File.Delete(trigger); } catch { }
            string etiquette = lignes.Length > 0 &&
                !string.IsNullOrWhiteSpace(lignes[0])
                ? lignes[0].Trim() : "run";
            string filtre = lignes.Length > 1
                ? lignes[1].Trim() : "";
            Lancer(etiquette, filtre);
        }

        [MenuItem("Aubelia/QA/Performance Play 1080p Moyen (toutes cartes)")]
        public static void LancerMenu() => Lancer("menu", "");

        public static void Lancer(string etiquette, string filtre)
        {
            if (LireB("Actif")) return;
            var scene = SceneManager.GetActiveScene();
            if (scene.isDirty)
            {
                Debug.LogError("[QaPerf] Scène active dirty (" +
                    scene.name + ") : refus, rien touché.");
                return;
            }
            var chemins = new List<string>();
            foreach (var s in EditorBuildSettings.scenes)
                if (s.enabled) chemins.Add(s.path);
            if (!string.IsNullOrEmpty(filtre))
            {
                var voulues = new HashSet<string>(
                    filtre.Split(','));
                chemins.RemoveAll(p => !voulues.Contains(
                    Path.GetFileNameWithoutExtension(p)));
            }
            else
            {
                // Ville d'abord (échauffement + point chaud), puis
                // l'ordre BuildSettings, ville répétée à la fin
                // pour détecter la dérive thermique.
                string ville = chemins.Find(p =>
                    p.EndsWith("T1VilleAbords.unity"));
                if (ville != null)
                {
                    chemins.Remove(ville);
                    chemins.Insert(0, ville);
                    chemins.Add(ville + "#bis");
                }
            }
            string dossier = Path.Combine(Racine, "Captures",
                "perf-1080p-moyen-" + etiquette + "-" +
                DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(dossier);
            EcrireS("Dossier", dossier);
            EcrireS("Etiquette", etiquette);
            EcrireS("Scenes", string.Join("\n", chemins));
            EcrireI("Index", 0);
            EcrireS("SceneRetour", scene.path);
            PhotographierReglages();
            EcrireB("Actif", true);
            Phase = "ouvrir";
            Log("Début QA performance étiquette=" + etiquette +
                " scènes=" + chemins.Count + " dossier=" + dossier);
            Log("Unity " + Application.unityVersion + " GPU=" +
                SystemInfo.graphicsDeviceName + " CPU=" +
                SystemInfo.processorType + " RAM=" +
                SystemInfo.systemMemorySize + " Mo");
            PreparerGameView();
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static string[] Scenes() =>
            LireS("Scenes").Split(new[] { '\n' },
                StringSplitOptions.RemoveEmptyEntries);

        static string NomScene(string chemin) =>
            Path.GetFileNameWithoutExtension(
                chemin.Replace("#bis", "")) +
            (chemin.EndsWith("#bis") ? "#bis" : "");

        static void Log(string s)
        {
            string ligne = DateTime.Now.ToString("HH:mm:ss ") + s;
            try
            {
                if (!string.IsNullOrEmpty(Dossier))
                    File.AppendAllText(Path.Combine(Dossier,
                        "journal.txt"), ligne + "\n");
            }
            catch { }
            Debug.Log("[QaPerf] " + s);
        }

        // ---------- réglages : photo avant / restauration après
        static UniversalRenderPipelineAsset Urp() =>
            GraphicsSettings.currentRenderPipeline
                as UniversalRenderPipelineAsset
            ?? QualitySettings.renderPipeline
                as UniversalRenderPipelineAsset;

        static void PhotographierReglages()
        {
            var urp = Urp();
            EcrireF("UrpShadowDistance", urp != null ? urp.shadowDistance : -1f);
            EcrireI("UrpCascades", urp != null ? urp.shadowCascadeCount : -1);
            EcrireI("UrpShadowmap", urp != null
                ? urp.mainLightShadowmapResolution : -1);
            EcrireI("UrpMsaa", urp != null ? urp.msaaSampleCount : -1);
            EcrireF("UrpRenderScale", urp != null ? urp.renderScale : -1f);
            EcrireB("UrpSrpBatcher", urp != null && urp.useSRPBatcher);
            const string cle = "Aubelia.Reglages.GraphiquesPreset";
            EcrireB("PresetExiste", PlayerPrefs.HasKey(cle));
            EcrireI("PresetAvant", PlayerPrefs.GetInt(cle, 1));
            EcrireF("LodBiasAvant", QualitySettings.lodBias);
            EcrireI("VsyncAvant", QualitySettings.vSyncCount);
            EcrireI("TargetFpsAvant", Application.targetFrameRate);
            EcrireI("MipmapAvant", QualitySettings.globalTextureMipmapLimit);
        }

        static void RestaurerReglages()
        {
            var urp = Urp();
            if (urp != null && LireF("UrpShadowDistance", -1f) >= 0f)
            {
                urp.shadowDistance = LireF("UrpShadowDistance");
                urp.shadowCascadeCount = LireI("UrpCascades");
                urp.mainLightShadowmapResolution = LireI("UrpShadowmap");
                urp.msaaSampleCount = LireI("UrpMsaa");
                urp.renderScale = LireF("UrpRenderScale");
            }
            const string cle = "Aubelia.Reglages.GraphiquesPreset";
            if (LireB("PresetExiste"))
                PlayerPrefs.SetInt(cle, LireI("PresetAvant"));
            else PlayerPrefs.DeleteKey(cle);
            PlayerPrefs.Save();
            QualitySettings.lodBias = LireF("LodBiasAvant", 1f);
            QualitySettings.vSyncCount = LireI("VsyncAvant", 1);
            Application.targetFrameRate = LireI("TargetFpsAvant", 60);
            QualitySettings.globalTextureMipmapLimit =
                LireI("MipmapAvant", 0);
            Log("Réglages restaurés (URP, PlayerPrefs preset, " +
                "LOD bias, VSync, plafond).");
        }

        // ---------- Game view 1920x1080 (réflexion interne)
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
                    .GetMethod("GetDisplayTexts")
                    .Invoke(groupe, null);
                int index = -1;
                for (int i = 0; i < textes.Length; i++)
                    if (textes[i].Contains("1920x1080") ||
                        textes[i].Contains("1920 x 1080"))
                    { index = i; break; }
                Log("GameView tailles Standalone : " +
                    string.Join(" | ", textes));
                var gvType = asm.GetType("UnityEditor.GameView");
                var fenetre = EditorWindow.GetWindow(gvType);
                var prop = gvType.GetProperty("selectedSizeIndex",
                    BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Instance);
                EcrireI("GameViewIndexAvant", (int)prop.GetValue(fenetre));
                EcrireB("GameViewMaxAvant", fenetre.maximized);
                if (index >= 0)
                {
                    prop.SetValue(fenetre, index);
                    Log("GameView taille sélectionnée index=" + index +
                        " (" + textes[index] + ")");
                }
                else Log("GameView : aucune taille 1920x1080 " +
                    "trouvée, résolution vérifiée en Play.");
                fenetre.maximized = true;
                fenetre.Focus();
                fenetre.Repaint();
            }
            catch (Exception e)
            {
                Log("GameView réflexion échec : " + e.Message);
            }
        }

        static void RestaurerGameView()
        {
            try
            {
                var asm = typeof(EditorWindow).Assembly;
                var gvType = asm.GetType("UnityEditor.GameView");
                var fenetre = EditorWindow.GetWindow(gvType);
                fenetre.maximized = LireB("GameViewMaxAvant");
                var prop = gvType.GetProperty("selectedSizeIndex",
                    BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Instance);
                prop.SetValue(fenetre, LireI("GameViewIndexAvant"));
                fenetre.Repaint();
            }
            catch (Exception e)
            {
                Log("GameView restauration échec : " + e.Message);
            }
        }

        // ---------- machine à états
        static void Tick()
        {
            Application.runInBackground = true;
            if (EditorApplication.isPlaying && EditorApplication.isPaused)
                EditorApplication.isPaused = false;
            if (!LireB("Actif")) return;
            string stop = Path.Combine(Racine,
                "QaPerformancePlay.stop");
            if (File.Exists(stop))
            {
                try { File.Delete(stop); } catch { }
                Log("Arrêt demandé par fichier stop.");
                if (EditorApplication.isPlaying)
                    EditorApplication.ExitPlaymode();
                Terminer();
                return;
            }
            double t = EditorApplication.timeSinceStartup;
            try { TickInterne(t); }
            catch (Exception e)
            {
                Log("EXCEPTION " + Phase + " : " + e);
                Phase = "sortir";
                EcrireF("Deadline", (float)(t + 30));
                if (EditorApplication.isPlaying)
                    EditorApplication.ExitPlaymode();
            }
        }

        static void TickInterne(double t)
        {
            string[] scenes = Scenes();
            int index = LireI("Index");
            switch (Phase)
            {
                case "ouvrir":
                {
                    if (EditorApplication.isPlaying ||
                        EditorApplication.isCompiling) return;
                    if (index >= scenes.Length)
                    {
                        Terminer();
                        return;
                    }
                    string chemin = scenes[index].Replace("#bis", "");
                    EditorSceneManager.OpenScene(chemin,
                        OpenSceneMode.Single);
                    Log("[" + (index + 1) + "/" + scenes.Length +
                        "] " + NomScene(scenes[index]) + " -> Play");
                    Phase = "attente";
                    EcrireF("Deadline", (float)(t + 7.0));
                    Application.runInBackground = true;
                    EditorApplication.isPaused = false;
                    EditorApplication.EnterPlaymode();
                    break;
                }
                case "attente":
                {
                    if (!EditorApplication.isPlaying)
                    {
                        if (t > LireF("Deadline") + 60)
                        {
                            Log("ECHEC Play jamais entré");
                            EcrireEchec(scenes[index],
                                "Play jamais entré");
                            EcrireI("Index", index + 1);
                            Phase = "ouvrir";
                        }
                        return;
                    }
                    if (t < LireF("Deadline")) return;
                    string demandee = NomScene(scenes[index])
                        .Replace("#bis", "");
                    string reelle = SceneManager.GetActiveScene().name;
                    if (reelle != demandee)
                    {
                        Log("ECHEC scène réelle=" + reelle +
                            " demandée=" + demandee +
                            " (continuité sauvegarde ?)");
                        EcrireEchec(scenes[index],
                            "scène réelle " + reelle);
                        Phase = "sortir";
                        EcrireF("Deadline", (float)(t + 30));
                        EditorApplication.ExitPlaymode();
                        return;
                    }
                    PreparerScene(scenes[index]);
                    Phase = "warmup";
                    _phaseDebut = t;
                    _phaseDuree = 4.0;
                    break;
                }
                case "warmup":
                {
                    TournerCamera(t);
                    if (t - _phaseDebut < _phaseDuree) return;
                    DemarrerEchantillonnage("A");
                    Phase = "phaseA";
                    _phaseDebut = t;
                    _phaseDuree = 8.0;
                    break;
                }
                case "phaseA":
                {
                    TournerCamera(t);
                    Echantillonner();
                    if (t - _phaseDebut < _phaseDuree) return;
                    FinirEchantillonnage(scenes[index], "A");
                    // Phase B : plafond retiré seulement.
                    QualitySettings.vSyncCount = 0;
                    Application.targetFrameRate = -1;
                    DemarrerEchantillonnage("B");
                    Phase = "phaseB";
                    _phaseDebut = t;
                    _phaseDuree = 8.0;
                    break;
                }
                case "phaseB":
                {
                    TournerCamera(t);
                    Echantillonner();
                    if (t - _phaseDebut < _phaseDuree) return;
                    FinirEchantillonnage(scenes[index], "B");
                    QualitySettings.vSyncCount = 1;
                    Application.targetFrameRate = 60;
                    string fichier = Path.Combine(Dossier,
                        NomScene(scenes[index]) + "-" +
                        DateTime.Now.ToString("HHmmss") + ".png");
                    ScreenCapture.CaptureScreenshot(fichier);
                    EcrireS("Capture", fichier);
                    Phase = "capture";
                    EcrireF("Deadline", (float)(t + 2.5));
                    break;
                }
                case "capture":
                {
                    if (t < LireF("Deadline")) return;
                    Log("Capture " + Path.GetFileName(LireS("Capture")) +
                        " existe=" + File.Exists(LireS("Capture")));
                    Phase = "sortir";
                    EcrireF("Deadline", (float)(t + 30));
                    if (EditorApplication.isPlaying)
                        EditorApplication.ExitPlaymode();
                    break;
                }
                case "sortir":
                {
                    if (EditorApplication.isPlaying)
                    {
                        if (t > LireF("Deadline"))
                            Log("Sortie Play lente…");
                        return;
                    }
                    EcrireI("Index", index + 1);
                    Phase = "ouvrir";
                    break;
                }
            }
        }

        static void Terminer()
        {
            string retour = LireS("SceneRetour");
            if (!string.IsNullOrEmpty(retour) &&
                File.Exists(Path.Combine(Racine, retour)))
                EditorSceneManager.OpenScene(retour,
                    OpenSceneMode.Single);
            else
                EditorSceneManager.OpenScene(
                    "Assets/Scenes/PortComplet/T5Accueil.unity",
                    OpenSceneMode.Single);
            RestaurerReglages();
            RestaurerGameView();
            EcrireB("Actif", false);
            EditorApplication.update -= Tick;
            Log("QA PERFORMANCE TERMINEE dossier=" + Dossier +
                " scèneFinale=" +
                SceneManager.GetActiveScene().name);
        }

        static void PreparerScene(string chemin)
        {
            PrereglagesGraphiquesT5.Appliquer(
                PrereglagesGraphiquesT5.Moyen);
            var cam = Camera.main;
            var urp = Urp();
            Log("Préparation " + NomScene(chemin) +
                " Screen=" + Screen.width + "x" + Screen.height +
                " caméra=" + (cam != null
                    ? cam.pixelWidth + "x" + cam.pixelHeight +
                      " far=" + cam.farClipPlane.ToString("0") +
                      " occlusion=" + cam.useOcclusionCulling
                    : "aucune") +
                " URP=" + (urp != null
                    ? urp.name + " ombres " + urp.shadowDistance +
                      "m cascades " + urp.shadowCascadeCount +
                      " shadowmap " +
                      urp.mainLightShadowmapResolution +
                      " MSAA " + urp.msaaSampleCount +
                      " renderScale " + urp.renderScale +
                      " SRPBatcher " + urp.useSRPBatcher
                    : "aucun") +
                " LODbias=" + QualitySettings.lodBias +
                " VSync=" + QualitySettings.vSyncCount +
                " plafond=" + Application.targetFrameRate);
            if (Screen.width != 1920 || Screen.height != 1080)
            {
                Log("ATTENTION résolution != 1920x1080, tentative " +
                    "Screen.SetResolution (à vérifier au journal).");
                Screen.SetResolution(1920, 1080, false);
            }
            var joueur = UnityEngine.Object
                .FindFirstObjectByType<JoueurT1>();
            if (joueur != null) joueur.enabled = false;
            _rig = UnityEngine.Object
                .FindFirstObjectByType<CameraRig>();
            _yaw0 = _rig != null ? _rig.yawDeg : 0f;
            Log("Joueur=" + (joueur != null
                    ? joueur.transform.position.ToString("0.0")
                    : "aucun") +
                " rig=" + (_rig != null
                    ? "yaw " + _yaw0.ToString("0") + " pitch " +
                      _rig.pitchDeg.ToString("0") + " dist " +
                      _rig.distance.ToString("0.0")
                    : "aucun"));
            AnalyserRenderers(chemin);
        }

        static void TournerCamera(double t)
        {
            if (_rig == null) return;
            float p = Mathf.Clamp01(
                (float)((t - _phaseDebut) / _phaseDuree));
            _rig.CadrerYawInitial(_yaw0 + 360f * p);
        }

        // ---------- échantillonnage
        static void DemarrerEchantillonnage(string phase)
        {
            ArreterRecorders();
            _dtMs.Clear(); _cpuMs.Clear(); _gpuMs.Clear();
            _mainMs.Clear(); _renderMs.Clear(); _brut.Clear();
            _dernierFrame = -1;
            foreach (string nom in Compteurs)
            {
                var rec = ProfilerRecorder.StartNew(
                    ProfilerCategory.Render, nom, 4096);
                _recorders.Add(rec);
                _recorderNoms.Add(nom);
                if (!rec.Valid)
                    Log("Compteur invalide phase " + phase +
                        " : " + nom);
            }
        }

        static void ArreterRecorders()
        {
            foreach (var rec in _recorders) rec.Dispose();
            _recorders.Clear();
            _recorderNoms.Clear();
        }

        static void Echantillonner()
        {
            if (Time.frameCount == _dernierFrame) return;
            _dernierFrame = Time.frameCount;
            float dt = Time.unscaledDeltaTime * 1000f;
            _dtMs.Add(dt);
            FrameTimingManager.CaptureFrameTimings();
            uint n = FrameTimingManager.GetLatestTimings(
                1, _timings);
            float cpu = 0f, gpu = 0f, main = 0f, render = 0f;
            if (n > 0)
            {
                cpu = (float)_timings[0].cpuFrameTime;
                gpu = (float)_timings[0].gpuFrameTime;
                main = (float)_timings[0].cpuMainThreadFrameTime;
                render = (float)_timings[0].cpuRenderThreadFrameTime;
                if (cpu > 0f) _cpuMs.Add(cpu);
                if (gpu > 0f) _gpuMs.Add(gpu);
                if (main > 0f) _mainMs.Add(main);
                if (render > 0f) _renderMs.Add(render);
            }
            var sb = new StringBuilder();
            sb.Append(Time.frameCount).Append(';')
              .Append(Fmt(dt)).Append(';')
              .Append(Fmt(cpu)).Append(';')
              .Append(Fmt(gpu)).Append(';')
              .Append(Fmt(main)).Append(';')
              .Append(Fmt(render)).Append(';')
              .Append(_rig != null
                  ? Fmt(_rig.yawDeg) : "").Append(';')
              .Append(UnityStats.drawCalls).Append(';')
              .Append(UnityStats.batches).Append(';')
              .Append(UnityStats.setPassCalls).Append(';')
              .Append(UnityStats.triangles);
            _brut.Add(sb.ToString());
        }

        static string Fmt(float v) =>
            v.ToString("0.00", CultureInfo.InvariantCulture);

        static float Percentile(List<float> valeurs, float p)
        {
            if (valeurs.Count == 0) return 0f;
            var copie = new List<float>(valeurs);
            copie.Sort();
            int i = Mathf.Clamp(
                Mathf.CeilToInt(p * copie.Count) - 1,
                0, copie.Count - 1);
            return copie[i];
        }

        static float Moyenne(List<float> valeurs)
        {
            if (valeurs.Count == 0) return 0f;
            double s = 0;
            foreach (float v in valeurs) s += v;
            return (float)(s / valeurs.Count);
        }

        static float Max(List<float> valeurs)
        {
            float m = 0f;
            foreach (float v in valeurs) if (v > m) m = v;
            return m;
        }

        static void FinirEchantillonnage(string chemin, string phase)
        {
            // Compteurs ProfilerRecorder : échantillons par frame.
            var compteurs = new Dictionary<string, List<float>>();
            var samples = new List<ProfilerRecorderSample>();
            for (int i = 0; i < _recorders.Count; i++)
            {
                var liste = new List<float>();
                if (_recorders[i].Valid)
                {
                    samples.Clear();
                    _recorders[i].CopyTo(samples);
                    foreach (var s in samples)
                        if (s.Value > 0) liste.Add(s.Value);
                }
                compteurs[_recorderNoms[i]] = liste;
            }
            ArreterRecorders();

            float dtMed = Percentile(_dtMs, 0.5f);
            float dtP95 = Percentile(_dtMs, 0.95f);
            float dtP99 = Percentile(_dtMs, 0.99f);
            int sur167 = 0, sur20 = 0, sur33 = 0;
            foreach (float v in _dtMs)
            {
                if (v > 16.7f) sur167++;
                if (v > 20f) sur20++;
                if (v > 33.3f) sur33++;
            }
            float pct = _dtMs.Count > 0 ? 100f / _dtMs.Count : 0f;

            var ligne = new StringBuilder();
            ligne.Append(NomScene(chemin)).Append(';')
                .Append(phase).Append(';')
                .Append(_dtMs.Count).Append(';')
                .Append(Fmt(dtMed > 0 ? 1000f / dtMed : 0))
                .Append(';')
                .Append(Fmt(dtP99 > 0 ? 1000f / dtP99 : 0))
                .Append(';')
                .Append(Fmt(dtMed)).Append(';')
                .Append(Fmt(dtP95)).Append(';')
                .Append(Fmt(Max(_dtMs))).Append(';')
                .Append(Fmt(sur167 * pct)).Append(';')
                .Append(Fmt(sur20 * pct)).Append(';')
                .Append(Fmt(sur33 * pct)).Append(';')
                .Append(Fmt(Percentile(_cpuMs, 0.5f))).Append(';')
                .Append(Fmt(Percentile(_cpuMs, 0.95f))).Append(';')
                .Append(Fmt(Percentile(_mainMs, 0.95f))).Append(';')
                .Append(Fmt(Percentile(_renderMs, 0.95f)))
                .Append(';')
                .Append(Fmt(Percentile(_gpuMs, 0.5f))).Append(';')
                .Append(Fmt(Percentile(_gpuMs, 0.95f))).Append(';')
                .Append(_gpuMs.Count);
            foreach (string nom in Compteurs)
            {
                var liste = compteurs[nom];
                ligne.Append(';')
                    .Append(Fmt(Percentile(liste, 0.5f)))
                    .Append(';')
                    .Append(Fmt(Percentile(liste, 0.95f)))
                    .Append(';')
                    .Append(Fmt(Max(liste)));
            }
            string resume = Path.Combine(Dossier, "resume.csv");
            if (!File.Exists(resume))
            {
                var entete = new StringBuilder(
                    "scene;phase;frames;fps_median;fps_1pct_low;" +
                    "dt_med_ms;dt_p95_ms;dt_max_ms;pct_sur_16_7;" +
                    "pct_sur_20;pct_sur_33;cpu_med_ms;cpu_p95_ms;" +
                    "main_p95_ms;render_p95_ms;gpu_med_ms;" +
                    "gpu_p95_ms;gpu_echantillons");
                foreach (string nom in Compteurs)
                    entete.Append(';').Append(nom).Append("_med;")
                        .Append(nom).Append("_p95;")
                        .Append(nom).Append("_max");
                File.WriteAllText(resume, entete + "\n");
            }
            File.AppendAllText(resume, ligne + "\n");
            File.AppendAllText(Path.Combine(Dossier, "brut.csv"),
                "# " + NomScene(chemin) + " phase " + phase +
                " frame;dt_ms;cpu_ms;gpu_ms;main_ms;render_ms;" +
                "yaw;unitystats_draws;unitystats_batches;" +
                "unitystats_setpass;unitystats_tris\n" +
                string.Join("\n", _brut) + "\n");
            Log("Résultat " + NomScene(chemin) + " phase " + phase +
                " frames=" + _dtMs.Count +
                " fpsMed=" + Fmt(dtMed > 0 ? 1000f / dtMed : 0) +
                " 1%low=" + Fmt(dtP99 > 0 ? 1000f / dtP99 : 0) +
                " dtP95=" + Fmt(dtP95) + "ms" +
                " gpuP95=" + Fmt(Percentile(_gpuMs, 0.95f)) +
                "ms drawsMed=" + Fmt(Percentile(
                    compteurs["Draw Calls Count"], 0.5f)) +
                " drawsP95=" + Fmt(Percentile(
                    compteurs["Draw Calls Count"], 0.95f)) +
                " standardMed=" + Fmt(Percentile(
                    compteurs["Standard Draw Calls Count"], 0.5f)) +
                " srpMed=" + Fmt(Percentile(
                    compteurs["SRP Batcher Draw Calls Count"], 0.5f)) +
                " instMed=" + Fmt(Percentile(
                    compteurs["Standard Instanced Draw Calls Count"],
                    0.5f)) +
                " shadowMed=" + Fmt(Percentile(
                    compteurs["Shadow Casters Count"], 0.5f)) +
                " trisP95=" + Fmt(Percentile(
                    compteurs["Triangles Count"], 0.95f)));
        }

        static void EcrireEchec(string chemin, string raison)
        {
            File.AppendAllText(Path.Combine(Dossier, "echecs.txt"),
                NomScene(chemin) + " : " + raison + "\n");
        }

        // ---------- analyse renderers visibles (frustum caméra)
        static void AnalyserRenderers(string chemin)
        {
            var cam = Camera.main;
            if (cam == null) return;
            var plans = GeometryUtility.CalculateFrustumPlanes(cam);
            var renderers = UnityEngine.Object
                .FindObjectsByType<Renderer>(
                    FindObjectsSortMode.None);
            int total = 0, actifs = 0, visibles = 0, ombres = 0,
                transparents = 0, skinned = 0, sprites = 0,
                particules = 0, terrains = 0, batchingStatic = 0;
            var parMateriau = new Dictionary<string, int>();
            var parShader = new Dictionary<string, int>();
            foreach (var r in renderers)
            {
                total++;
                if (!r.enabled || !r.gameObject.activeInHierarchy)
                    continue;
                actifs++;
                if (!GeometryUtility.TestPlanesAABB(plans, r.bounds))
                    continue;
                visibles++;
                if (r.shadowCastingMode !=
                    ShadowCastingMode.Off) ombres++;
                if (r is SkinnedMeshRenderer) skinned++;
                else if (r is SpriteRenderer) sprites++;
                else if (r is ParticleSystemRenderer) particules++;
                else if (r.GetComponent<Terrain>() != null) terrains++;
                if (GameObjectUtility.GetStaticEditorFlags(
                        r.gameObject).HasFlag(
                        StaticEditorFlags.BatchingStatic))
                    batchingStatic++;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    string cle = m.name + " [" +
                        (m.shader != null ? m.shader.name : "?") +
                        "] inst=" + m.enableInstancing;
                    parMateriau[cle] = parMateriau.TryGetValue(
                        cle, out int n) ? n + 1 : 1;
                    string sh = m.shader != null
                        ? m.shader.name : "?";
                    parShader[sh] = parShader.TryGetValue(
                        sh, out int n2) ? n2 + 1 : 1;
                    if (m.renderQueue >= 2500) transparents++;
                }
            }
            int lumieres = 0, lumieresOmbres = 0;
            foreach (var l in UnityEngine.Object
                         .FindObjectsByType<Light>(
                             FindObjectsSortMode.None))
            {
                if (!l.enabled || !l.gameObject.activeInHierarchy)
                    continue;
                lumieres++;
                if (l.shadows != LightShadows.None) lumieresOmbres++;
            }
            var sb = new StringBuilder();
            sb.AppendLine("=== " + NomScene(chemin) +
                " renderers total=" + total + " actifs=" + actifs +
                " visiblesFrustum=" + visibles +
                " lanceursOmbreVisibles=" + ombres +
                " slotsTransparentsVisibles=" + transparents +
                " skinned=" + skinned + " sprites=" + sprites +
                " particules=" + particules + " terrains=" +
                terrains + " batchingStaticVisibles=" +
                batchingStatic + " lumieres=" + lumieres +
                " lumieresOmbres=" + lumieresOmbres);
            sb.AppendLine("Top matériaux visibles :");
            foreach (var kv in Trier(parMateriau, 15))
                sb.AppendLine("  " + kv.Value + " x " + kv.Key);
            sb.AppendLine("Top shaders visibles :");
            foreach (var kv in Trier(parShader, 10))
                sb.AppendLine("  " + kv.Value + " x " + kv.Key);
            File.AppendAllText(Path.Combine(Dossier,
                "analyse-renderers.txt"), sb.ToString());
            Log("Analyse " + NomScene(chemin) +
                " visibles=" + visibles + "/" + actifs +
                " ombres=" + ombres + " transparents=" +
                transparents + " skinned=" + skinned +
                " sprites=" + sprites + " particules=" +
                particules + " lumières=" + lumieres);
        }

        static List<KeyValuePair<string, int>> Trier(
            Dictionary<string, int> dico, int max)
        {
            var liste = new List<KeyValuePair<string, int>>(dico);
            liste.Sort((a, b) => b.Value.CompareTo(a.Value));
            if (liste.Count > max)
                liste.RemoveRange(max, liste.Count - max);
            return liste;
        }
    }
}
