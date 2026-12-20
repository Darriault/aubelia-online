// QA interface Play (2026-12-17) : accueil, sélection, paramètres,
// accessibilité, HUD/boussole/minimap, carte, dialogue. Déclenchée
// par menu ou par le fichier QaInterfacePlay.trigger à la racine du
// projet (consommé au lancement), captures PNG noms uniques dans
// Captures/qa-interface-<horodatage>/ + journal.txt. Ne sauvegarde
// ni scène ni personnage ; la sauvegarde est protégée côté protocole.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Aubelia.Quetes;
using Aubelia.UI;
using Aubelia.UI.T1;
using Aubelia.UI.T2;
using Aubelia.UI.T3;
using Aubelia.UI.T4;
using Aubelia.UI.T5;
using Aubelia.PortComplet.Gameplay.T4Quetes;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.PortComplet.InterfaceEquipement;
using System.Reflection;
using Aubelia.PortComplet.Gameplay.T1Quetes;

namespace Aubelia.Blueprint.Editor
{
    [InitializeOnLoad]
    public static class QaInterfacePlay
    {
        static readonly List<string> _journal = new List<string>();
        // État persisté SessionState : l'entrée en Play recharge le
        // domaine et efface les statiques (QA figée à l'accueil le
        // 2026-12-17 15 h 59 sans cette persistance).
        static string _dossier {
            get => SessionState.GetString("QaInterfaceDossier", "");
            set => SessionState.SetString("QaInterfaceDossier", value);
        }
        static int _etape {
            get => SessionState.GetInt("QaInterfaceEtape", 0);
            set => SessionState.SetInt("QaInterfaceEtape", value);
        }
        static double _prochain {
            get => SessionState.GetFloat("QaInterfaceProchain", 0f);
            set => SessionState.SetFloat("QaInterfaceProchain",
                (float)value);
        }
        static bool _actif {
            get => SessionState.GetBool("QaInterfaceActif", false);
            set => SessionState.SetBool("QaInterfaceActif", value);
        }
        static string _sceneRetour {
            get => SessionState.GetString("QaInterfaceRetour", "");
            set => SessionState.SetString("QaInterfaceRetour", value);
        }

        static string _mode {
            get => SessionState.GetString("QaInterfaceMode", "");
            set => SessionState.SetString("QaInterfaceMode", value);
        }
        static int _largeur {
            get => SessionState.GetInt("QaInterfaceLargeur", 1920);
            set => SessionState.SetInt("QaInterfaceLargeur", value);
        }
        static int _hauteur {
            get => SessionState.GetInt("QaInterfaceHauteur", 1080);
            set => SessionState.SetInt("QaInterfaceHauteur", value);
        }
        static float _echelle {
            get => SessionState.GetFloat("QaInterfaceEchelle", 1f);
            set => SessionState.SetFloat("QaInterfaceEchelle", value);
        }
        static bool _echelleAvantExiste {
            get => SessionState.GetBool("QaInterfaceEchelleAvantExiste", false);
            set => SessionState.SetBool("QaInterfaceEchelleAvantExiste", value);
        }
        static float _echelleAvant {
            get => SessionState.GetFloat("QaInterfaceEchelleAvant", 1f);
            set => SessionState.SetFloat("QaInterfaceEchelleAvant", value);
        }
        static int _gameViewIndexAvant {
            get => SessionState.GetInt("QaInterfaceGameViewIndexAvant", -1);
            set => SessionState.SetInt("QaInterfaceGameViewIndexAvant", value);
        }
        static bool _gameViewMaxAvant {
            get => SessionState.GetBool("QaInterfaceGameViewMaxAvant", false);
            set => SessionState.SetBool("QaInterfaceGameViewMaxAvant", value);
        }
        static int _gameViewCustomIndex {
            get => SessionState.GetInt("QaInterfaceGameViewCustom", -1);
            set => SessionState.SetInt("QaInterfaceGameViewCustom", value);
        }

        static double _prochaineVerificationTrigger;
        static QaInterfacePlay()
        {
            // Le trigger peut être déposé pendant que Unity est déjà
            // ouvert hors Play : sans rechargement de domaine, le
            // delayCall initial ne repassera jamais. Surveillance
            // légère dans l'éditeur seulement.
            EditorApplication.update -= VerifierTrigger;
            EditorApplication.update += VerifierTrigger;
            EditorApplication.delayCall += () =>
            {
                string trigger = Path.Combine(
                    Directory.GetParent(Application.dataPath).FullName,
                    "QaInterfacePlay.trigger");
                string ouvrir = Path.Combine(
                    Directory.GetParent(Application.dataPath).FullName,
                    "OuvrirAccueil.trigger");
                if (File.Exists(ouvrir) &&
                    !EditorApplication.isPlaying)
                {
                    try { File.Delete(ouvrir); } catch { }
                    EditorSceneManager.OpenScene(
                        "Assets/Scenes/PortComplet/T5Accueil.unity",
                        OpenSceneMode.Single);
                    return;
                }
                if (_actif)
                {
                    EditorApplication.update -= Tick;
                    EditorApplication.update += Tick;
                    return;
                }
                if (!File.Exists(trigger)) return;
                string mode = "";
                try { mode = File.ReadAllText(trigger).Trim(); } catch { }
                try { File.Delete(trigger); } catch { }
                Lancer(mode);
            };
        }

        static void VerifierTrigger()
        {
            if (_actif || EditorApplication.isPlaying) return;
            if (EditorApplication.timeSinceStartup
                < _prochaineVerificationTrigger) return;
            _prochaineVerificationTrigger =
                EditorApplication.timeSinceStartup + 1.0;
            string racine = Directory.GetParent(
                Application.dataPath).FullName;
            string ouvrir = Path.Combine(racine,
                "OuvrirAccueil.trigger");
            if (File.Exists(ouvrir))
            {
                try { File.Delete(ouvrir); } catch { }
                EditorSceneManager.OpenScene(
                    "Assets/Scenes/PortComplet/T5Accueil.unity",
                    OpenSceneMode.Single);
                return;
            }
            string trigger = Path.Combine(racine,
                "QaInterfacePlay.trigger");
            if (!File.Exists(trigger)) return;
            string mode = "";
            try { mode = File.ReadAllText(trigger).Trim(); } catch { }
            try { File.Delete(trigger); } catch { }
            Lancer(mode);
        }

        [MenuItem("Aubelia/QA/Interface Play captures")]
        public static void Lancer() => Lancer("");

        // Mode trigger : "1335x748@1.30" (fenêtre réduite +
        // échelle interface), vide = 1920x1080@1.00. L'échelle
        // d'origine de Dave est restaurée dans Terminer().
        public static void Lancer(string mode)
        {
            if (_actif) return;
            _actif = true;
            _etape = 0;
            _journal.Clear();
            _mode = string.IsNullOrWhiteSpace(mode)
                ? "1920x1080@1.00" : mode.Trim();
            _largeur = 1920; _hauteur = 1080; _echelle = 1f;
            try
            {
                var morceaux = _mode.Split('@');
                var taille = morceaux[0].Split('x');
                _largeur = int.Parse(taille[0]);
                _hauteur = int.Parse(taille[1]);
                if (morceaux.Length > 1)
                    _echelle = float.Parse(morceaux[1],
                        System.Globalization.CultureInfo.InvariantCulture);
            }
            catch { Log("MODE QA illisible : " + _mode); }
            const string cleEchelle =
                "Aubelia.Accessibilite.EchelleInterface";
            _echelleAvantExiste = PlayerPrefs.HasKey(cleEchelle);
            _echelleAvant = PlayerPrefs.GetFloat(cleEchelle, 1f);
            PlayerPrefs.SetFloat(cleEchelle, _echelle);
            PlayerPrefs.Save();
            string racine = Directory.GetParent(
                Application.dataPath).FullName;
            _dossier = Path.Combine(racine, "Captures",
                "qa-interface-" +
                DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            Directory.CreateDirectory(_dossier);
            _sceneRetour = SceneManager.GetActiveScene().path;
            Log("Début QA interface mode=" + _mode +
                " scène retour=" + _sceneRetour);
            PreparerGameView();
            EditorSceneManager.OpenScene(
                "Assets/Scenes/PortComplet/T5Accueil.unity",
                OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
            _prochain = EditorApplication.timeSinceStartup + 3.0;
            EditorApplication.update += Tick;
        }

        static void Log(string s)
        {
            _journal.Add(DateTime.Now.ToString("HH:mm:ss ") + s);
            try {
                if (!string.IsNullOrEmpty(_dossier))
                    File.AppendAllText(Path.Combine(_dossier,
                        "journal.txt"),
                        DateTime.Now.ToString("HH:mm:ss ") + s + "\n");
            } catch { }
            Debug.Log("[QaInterface] " + s);
        }

        // Capture persistante : CaptureScreenshotAsTexture renvoie
        // souvent null depuis EditorApplication.update et l'async
        // CaptureScreenshot perd des fichiers (constaté 19 h 19,
        // 19 h 21, 19 h 54 : journal complet, captures absentes).
        // On réessaie à chaque Tick jusqu'à texture valide (max
        // 4 s), étapes suivantes bloquées en attendant.
        static string _captureEnAttente;
        static double _captureDeadline;


        // ---------- Game view taille exacte (réflexion interne,
        // même patron que QaPerformancePlay) ----------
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
                var getTextes = groupe.GetType()
                    .GetMethod("GetDisplayTexts");
                string[] textes = (string[])getTextes.Invoke(groupe, null);
                string cible1 = _largeur + "x" + _hauteur;
                string cible2 = _largeur + " x " + _hauteur;
                int index = -1;
                for (int i = 0; i < textes.Length; i++)
                    if (textes[i].Contains(cible1)
                        || textes[i].Contains(cible2))
                    { index = i; break; }
                _gameViewCustomIndex = -1;
                if (index < 0)
                {
                    // Taille personnalisée temporaire, retirée dans
                    // Terminer() après restauration de l'index.
                    var sizeType = asm.GetType("UnityEditor.GameViewSize");
                    var typeEnum = asm.GetType(
                        "UnityEditor.GameViewSizeType");
                    object fixe = Enum.Parse(typeEnum, "FixedResolution");
                    object taille = Activator.CreateInstance(sizeType,
                        BindingFlags.Public | BindingFlags.NonPublic |
                        BindingFlags.Instance, null,
                        new object[] { fixe, _largeur, _hauteur,
                            "QA Aubelia " + cible1 }, null);
                    groupe.GetType().GetMethod("AddCustomSize")
                        .Invoke(groupe, new[] { taille });
                    textes = (string[])getTextes.Invoke(groupe, null);
                    index = textes.Length - 1;
                    _gameViewCustomIndex = index;
                    Log("GameView taille personnalisée ajoutée " +
                        cible1 + " index=" + index);
                }
                var gvType = asm.GetType("UnityEditor.GameView");
                var fenetre = EditorWindow.GetWindow(gvType);
                var prop = gvType.GetProperty("selectedSizeIndex",
                    BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Instance);
                _gameViewIndexAvant = (int)prop.GetValue(fenetre);
                _gameViewMaxAvant = fenetre.maximized;
                prop.SetValue(fenetre, index);
                fenetre.maximized = true;
                fenetre.Focus();
                fenetre.Repaint();
                Log("GameView sélectionnée " + textes[index] +
                    " (avant index=" + _gameViewIndexAvant + ")");
            }
            catch (Exception e)
            {
                Log("ECHEC GameView " + _largeur + "x" + _hauteur +
                    " : " + e.GetType().Name + " " + e.Message);
            }
        }

        static void RestaurerGameView()
        {
            try
            {
                var asm = typeof(EditorWindow).Assembly;
                var gvType = asm.GetType("UnityEditor.GameView");
                var fenetre = EditorWindow.GetWindow(gvType);
                var prop = gvType.GetProperty("selectedSizeIndex",
                    BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Instance);
                if (_gameViewIndexAvant >= 0)
                    prop.SetValue(fenetre, _gameViewIndexAvant);
                fenetre.maximized = _gameViewMaxAvant;
                fenetre.Repaint();
                if (_gameViewCustomIndex >= 0)
                {
                    var sizesType = asm.GetType(
                        "UnityEditor.GameViewSizes");
                    var singleton = typeof(ScriptableSingleton<>)
                        .MakeGenericType(sizesType);
                    object sizes = singleton.GetProperty("instance",
                        BindingFlags.Public | BindingFlags.NonPublic |
                        BindingFlags.Static).GetValue(null);
                    object groupe = sizesType.GetMethod("GetGroup")
                        .Invoke(sizes, new object[]
                            { GameViewSizeGroupType.Standalone });
                    groupe.GetType().GetMethod("RemoveCustomSize")
                        .Invoke(groupe,
                            new object[] { _gameViewCustomIndex });
                    Log("GameView taille personnalisée retirée");
                    _gameViewCustomIndex = -1;
                }
            }
            catch (Exception e)
            {
                Log("GameView restauration échec : " + e.Message);
            }
        }

        // Échelle cible réimposée avant chaque étape : la
        // restauration depuis la sauvegarde du personnage peut
        // l'écraser, et les canvas créés après coup doivent être
        // re-scalés (AccessibiliteT5.AppliquerEchelleInterface).
        static void ImposerEchelle()
        {
            const string cle = "Aubelia.Accessibilite.EchelleInterface";
            if (Mathf.Abs(PlayerPrefs.GetFloat(cle, 1f) - _echelle)
                > 0.001f)
            {
                PlayerPrefs.SetFloat(cle, _echelle);
                PlayerPrefs.Save();
            }
            AccessibiliteT5.AppliquerEchelleInterface();
        }

        // Audit automatique : texte qui dépasse son rect (wrap
        // coupé ou une-ligne trop large) + rects d'interface
        // hors écran. Les descendants de ScrollRect sont exclus
        // du hors-écran (contenu défilant légitime), pas du
        // texte-vs-rect. Suspects journalisés, verdict visuel
        // sur captures zoomées ensuite.
        static void AuditTextes(string nomCapture)
        {
            try
            {
                Canvas.ForceUpdateCanvases();
                int suspects = 0;
                var details = new List<string>();
                foreach (var t in UnityEngine.Object
                             .FindObjectsByType<Text>(
                                 FindObjectsSortMode.None))
                {
                    if (!t.gameObject.activeInHierarchy
                        || string.IsNullOrWhiteSpace(t.text)
                        || t.color.a < 0.05f) continue;
                    var canvas = t.GetComponentInParent<Canvas>();
                    if (canvas == null || canvas.renderMode
                        == RenderMode.WorldSpace) continue;
                    var rt = t.rectTransform;
                    float w = rt.rect.width, h = rt.rect.height;
                    if (w <= 1f || h <= 1f) continue;
                    bool uneLigne = t.horizontalOverflow
                        == HorizontalWrapMode.Overflow;
                    bool depasse = uneLigne
                        ? t.preferredWidth > w + 2f
                        : t.preferredHeight > h + 2f;
                    // Titres de fenetre : centres geometriquement
                    // dans leur fenetre (Dave 2026-12-19).
                    if (t.gameObject.name == "TitreFenetre"
                        && rt.parent is RectTransform parentRt)
                    {
                        var coinsT = new Vector3[4];
                        var coinsP = new Vector3[4];
                        rt.GetWorldCorners(coinsT);
                        parentRt.GetWorldCorners(coinsP);
                        float centreT = (coinsT[0].x + coinsT[2].x) * 0.5f;
                        float centreP = (coinsP[0].x + coinsP[2].x) * 0.5f;
                        if (t.alignment != TextAnchor.MiddleCenter
                            || Mathf.Abs(centreT - centreP) > 3f)
                        {
                            suspects++;
                            if (details.Count < 60)
                                details.Add("TITRE NON CENTRE " +
                                    Chemin(t.transform) + " \u00ab " +
                                    Tronquer(t.text, 40) +
                                    " \u00bb ecart=" +
                                    (centreT - centreP).ToString("0") +
                                    " align=" + t.alignment);
                        }
                    }
                    if (depasse && !t.resizeTextForBestFit)
                    {
                        suspects++;
                        if (details.Count < 60)
                            details.Add("TEXTE " + Chemin(t.transform) +
                                " « " + Tronquer(t.text, 48) + " » rect=" +
                                w.ToString("0") + "x" + h.ToString("0") +
                                " pref=" +
                                t.preferredWidth.ToString("0") + "x" +
                                t.preferredHeight.ToString("0"));
                    }
                }
                foreach (var rt in UnityEngine.Object
                             .FindObjectsByType<RectTransform>(
                                 FindObjectsSortMode.None))
                {
                    if (!rt.gameObject.activeInHierarchy) continue;
                    var canvas = rt.GetComponentInParent<Canvas>();
                    if (canvas == null || canvas.renderMode
                        == RenderMode.WorldSpace) continue;
                    if (rt.GetComponentInParent<ScrollRect>() != null
                        && rt.GetComponent<ScrollRect>() == null)
                        continue;
                    var coins = new Vector3[4];
                    rt.GetWorldCorners(coins);
                    float minX = float.MaxValue, minY = float.MaxValue;
                    float maxX = float.MinValue, maxY = float.MinValue;
                    foreach (var c in coins)
                    {
                        minX = Mathf.Min(minX, c.x);
                        maxX = Mathf.Max(maxX, c.x);
                        minY = Mathf.Min(minY, c.y);
                        maxY = Mathf.Max(maxY, c.y);
                    }
                    // Overlay : coins monde = pixels écran.
                    if (minX < -2f || minY < -2f
                        || maxX > Screen.width + 2f
                        || maxY > Screen.height + 2f)
                    {
                        // Voiles plein écran et fonds décoratifs
                        // volontairement plus grands : exclus si
                        // aucun texte dedans.
                        if (rt.GetComponentInChildren<Text>(true) == null)
                            continue;
                        suspects++;
                        if (details.Count < 60)
                            details.Add("HORS-ECRAN " +
                                Chemin(rt) + " [" +
                                minX.ToString("0") + "," +
                                minY.ToString("0") + "]-[" +
                                maxX.ToString("0") + "," +
                                maxY.ToString("0") + "] ecran=" +
                                Screen.width + "x" + Screen.height);
                    }
                }
                Log("AUDIT " + nomCapture + " ecran=" + Screen.width +
                    "x" + Screen.height + " echelle=" +
                    AccessibiliteT5.EchelleInterface.ToString("0.00") +
                    " suspects=" + suspects);
                foreach (var d in details) Log("  " + d);
            }
            catch (Exception e)
            {
                Log("AUDIT ECHEC " + nomCapture + " : " + e.Message);
            }
        }


        // Audit marges (Dave 2026-12-19) : tenir dans le rect ne
        // suffit pas. Les glyphes réels (best-fit inclus) doivent
        // rester loin des bordures des titres, boutons/onglets,
        // en-têtes et icônes. Mesures converties en unités canvas.
        static Rect BoiteEcran(RectTransform rt)
        {
            var coins = new Vector3[4];
            rt.GetWorldCorners(coins);
            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            foreach (var c in coins)
            {
                minX = Mathf.Min(minX, c.x); maxX = Mathf.Max(maxX, c.x);
                minY = Mathf.Min(minY, c.y); maxY = Mathf.Max(maxY, c.y);
            }
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        static bool BoiteGlyphes(Text t, out Rect boite)
        {
            boite = default;
            var gen = t.cachedTextGenerator;
            if (gen == null || gen.vertexCount == 0) return false;
            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            bool vu = false;
            foreach (var v in gen.verts)
            {
                if (v.color.a < 0.05f) continue;
                Vector3 monde = t.rectTransform.TransformPoint(v.position);
                minX = Mathf.Min(minX, monde.x);
                maxX = Mathf.Max(maxX, monde.x);
                minY = Mathf.Min(minY, monde.y);
                maxY = Mathf.Max(maxY, monde.y);
                vu = true;
            }
            if (!vu || maxX <= minX || maxY <= minY) return false;
            boite = Rect.MinMaxRect(minX, minY, maxX, maxY);
            return true;
        }

        static void AuditMarges(string nomCapture)
        {
            try
            {
                Canvas.ForceUpdateCanvases();
                int marges = 0;
                var details = new List<string>();
                var zooms = new List<string>();
                foreach (var t in UnityEngine.Object
                             .FindObjectsByType<Text>(
                                 FindObjectsSortMode.None))
                {
                    if (!t.gameObject.activeInHierarchy
                        || string.IsNullOrWhiteSpace(t.text)
                        || t.color.a < 0.05f) continue;
                    var canvas = t.GetComponentInParent<Canvas>();
                    if (canvas == null || canvas.renderMode
                        == RenderMode.WorldSpace) continue;
                    var parentRt = t.transform.parent as RectTransform;
                    if (parentRt == null) continue;
                    bool titre = t.gameObject.name == "TitreFenetre";
                    bool entete = t.gameObject.name == "EnteteTranche"
                        || t.gameObject.name == "NomSort";
                    bool bouton = parentRt.GetComponent<Button>() != null;
                    if (!titre && !entete && !bouton) continue;
                    if (!BoiteGlyphes(t, out Rect glyphes)) continue;
                    Rect cadre = BoiteEcran(parentRt);
                    float echelle = Mathf.Max(0.01f, canvas.scaleFactor);
                    float gauche = (glyphes.xMin - cadre.xMin) / echelle;
                    float droite = (cadre.xMax - glyphes.xMax) / echelle;
                    float bas = (glyphes.yMin - cadre.yMin) / echelle;
                    float haut = (cadre.yMax - glyphes.yMax) / echelle;
                    float seuilX = titre ? 52f : entete ? 12f
                        : (t.text.Trim().Length <= 1 ? 8f : 12f);
                    float seuilY = titre ? 16f : 4f;
                    if (gauche < seuilX || droite < seuilX
                        || bas < seuilY || haut < seuilY)
                    {
                        marges++;
                        if (details.Count < 80)
                            details.Add("MARGE-TEXTE " + Chemin(t.transform)
                                + " « " + Tronquer(t.text, 48) + " » g="
                                + gauche.ToString("0") + " d="
                                + droite.ToString("0") + " b="
                                + bas.ToString("0") + " h="
                                + haut.ToString("0") + " seuilX="
                                + seuilX.ToString("0") + " seuilY="
                                + seuilY.ToString("0") + " police="
                                + t.cachedTextGenerator
                                    .fontSizeUsedForBestFit);
                    }
                    if (titre)
                    {
                        Rect zone = Rect.MinMaxRect(
                            Mathf.Max(0, cadre.xMin),
                            Mathf.Max(0, cadre.yMax - 92f * echelle),
                            Mathf.Min(Screen.width, cadre.xMax),
                            Mathf.Min(Screen.height, cadre.yMax));
                        zooms.Add("ZOOM " + nomCapture + " titre x="
                            + zone.x.ToString("0") + " y="
                            + zone.y.ToString("0") + " w="
                            + zone.width.ToString("0") + " h="
                            + zone.height.ToString("0"));
                    }
                }
                foreach (var img in UnityEngine.Object
                             .FindObjectsByType<Image>(
                                 FindObjectsSortMode.None))
                {
                    if (!img.gameObject.activeInHierarchy
                        || img.sprite == null || img.color.a < 0.05f)
                        continue;
                    string nom = img.gameObject.name;
                    if (!nom.StartsWith("Icone") && !nom.StartsWith("Icon")
                        && nom != "FondIcone") continue;
                    var canvas = img.GetComponentInParent<Canvas>();
                    if (canvas == null || canvas.renderMode
                        == RenderMode.WorldSpace) continue;
                    var parentRt = img.transform.parent as RectTransform;
                    if (parentRt == null) continue;
                    Rect cadre = BoiteEcran(parentRt);
                    Rect icone = BoiteEcran(img.rectTransform);
                    // Icône posée directement dans une grande fenêtre :
                    // son cadre pertinent n'est pas la fenêtre entière.
                    if (cadre.width > 260f * canvas.scaleFactor
                        || cadre.height > 260f * canvas.scaleFactor)
                        continue;
                    float echelle = Mathf.Max(0.01f, canvas.scaleFactor);
                    float gauche = (icone.xMin - cadre.xMin) / echelle;
                    float droite = (cadre.xMax - icone.xMax) / echelle;
                    float bas = (icone.yMin - cadre.yMin) / echelle;
                    float haut = (cadre.yMax - icone.yMax) / echelle;
                    if (gauche < 6f || droite < 6f || bas < 6f || haut < 6f)
                    {
                        marges++;
                        if (details.Count < 80)
                            details.Add("MARGE-ICONE " + Chemin(img.transform)
                                + " g=" + gauche.ToString("0") + " d="
                                + droite.ToString("0") + " b="
                                + bas.ToString("0") + " h="
                                + haut.ToString("0") + " seuil=6");
                    }
                }
                Log("AUDIT-MARGES " + nomCapture + " marges=" + marges);
                foreach (var d in details) Log("  " + d);
                foreach (var z in zooms) Log(z);
            }
            catch (Exception e)
            {
                Log("AUDIT-MARGES ECHEC " + nomCapture + " : " + e.Message);
            }
        }

        static string Chemin(Transform t)
        {
            string chemin = t.name;
            for (var p = t.parent; p != null; p = p.parent)
                chemin = p.name + "/" + chemin;
            return chemin;
        }

        static string Tronquer(string s, int max)
        {
            s = (s ?? "").Replace("\n", " / ");
            return s.Length <= max ? s : s.Substring(0, max) + "…";
        }

        static void Capture(string nom)
        {
            ImposerEchelle();
            AuditTextes(nom);
            AuditMarges(nom);
            string chemin = Path.Combine(_dossier, nom + ".png");
            ScreenCapture.CaptureScreenshot(chemin); // secours async
            _captureEnAttente = nom;
            _captureDeadline =
                EditorApplication.timeSinceStartup + 4.0;
            Log("Capture " + nom);
        }

        static bool EssayerCaptureEnAttente()
        {
            if (_captureEnAttente == null) return true;
            string chemin = Path.Combine(_dossier,
                _captureEnAttente + ".png");
            try
            {
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                if (tex != null)
                {
                    File.WriteAllBytes(chemin, tex.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(tex);
                    _captureEnAttente = null;
                    return true;
                }
            }
            catch (Exception e)
            {
                Log("CAPTURE SYNC ECHEC " + _captureEnAttente +
                    " : " + e.Message);
                _captureEnAttente = null;
                return true;
            }
            if (EditorApplication.timeSinceStartup > _captureDeadline)
            {
                Log("CAPTURE ABANDON " + _captureEnAttente +
                    " (texture null 4 s, secours async seul)");
                _captureEnAttente = null;
                return true;
            }
            return false;
        }

        static bool Cliquer(string texte)
        {
            foreach (var b in UnityEngine.Object
                         .FindObjectsByType<Button>(
                             FindObjectsSortMode.None))
            {
                if (!b.gameObject.activeInHierarchy ||
                    !b.interactable) continue;
                var t = b.GetComponentInChildren<Text>(true);
                if (t != null && t.text.Trim() == texte)
                {
                    b.onClick.Invoke();
                    Log("Clic bouton « " + texte + " »");
                    return true;
                }
            }
            Log("BOUTON INTROUVABLE « " + texte + " »");
            return false;
        }

        static bool CliquerContient(string morceau)
        {
            foreach (var b in UnityEngine.Object
                         .FindObjectsByType<Button>(
                             FindObjectsSortMode.None))
            {
                if (!b.gameObject.activeInHierarchy ||
                    !b.interactable) continue;
                var t = b.GetComponentInChildren<Text>(true);
                if (t != null && t.text.Contains(morceau))
                {
                    b.onClick.Invoke();
                    Log("Clic bouton contenant « " + morceau + " »");
                    return true;
                }
            }
            Log("BOUTON INTROUVABLE contenant « " + morceau + " »");
            return false;
        }

        static bool CliquerDans(string nomParent, string texte)
        {
            foreach (var b in UnityEngine.Object
                         .FindObjectsByType<Button>(
                             FindObjectsSortMode.None))
            {
                if (!b.gameObject.activeInHierarchy ||
                    !b.interactable) continue;
                bool dans = false;
                for (var t = b.transform; t != null; t = t.parent)
                    if (t.name.Contains(nomParent)) { dans = true; break; }
                if (!dans) continue;
                var txt = b.GetComponentInChildren<Text>(true);
                if (txt != null && txt.text.Trim() == texte)
                {
                    b.onClick.Invoke();
                    Log("Clic « " + texte + " » dans " + nomParent);
                    return true;
                }
            }
            Log("BOUTON INTROUVABLE « " + texte + " » dans " +
                nomParent);
            return false;
        }

        static void Attendre(double secondes)
        {
            _prochain = EditorApplication.timeSinceStartup + secondes;
        }

        static void Tick()
        {
            if (!_actif) return;
            if (!EssayerCaptureEnAttente()) return;
            if (EditorApplication.timeSinceStartup < _prochain) return;
            try { ImposerEchelle(); Etape(); }
            catch (Exception e)
            {
                Log("EXCEPTION " + e);
                Terminer();
            }
        }

        static readonly int[] OrdreEtapes =
        {
            0, 1, 2, 3, 89, 90, 91, 92, 40, 41, 42, 43, 44, 45, 46, 47, 48,
            4, 5, 6, 7, 8, 9, 10, 11, 12, 49, 13, 50, 51, 59, 60, 52, 53, 54, 55, 56, 57, 61, 62, 63, 64, 65, 66, 58, 14, 15, 16, 17, 18, 70, 71, 74, 75, 72, 73,
            100, 101, 102, 103, 104, 105, 106, 107, 108, 109, 110, 111, 112,
            120, 121, 122, 123, 124, 125, 126, 127,
            130, 131, 132, 133, 134, 135, 136, 137, 138, 139, 140, 141, 142, 143, 144, 145, 146, 147, 148, 149, 150, 151, 152, 153, 99
        };

        static void Etape()
        {
            int index = _etape++;
            if (index >= OrdreEtapes.Length) { Terminer(); return; }
            switch (OrdreEtapes[index])
            {
                case 0:
                    Cliquer("Passer la cinématique");
                    Attendre(2.0); break;
                case 1:
                    Capture("01-accueil"); Attendre(1.2); break;
                case 2:
                    Cliquer("ENTRER DANS LE JEU");
                    Attendre(2.0); break;
                case 3:
                    Capture("02-selection-personnage");
                    Attendre(1.2); break;
                case 40:
                    CliquerContient("Emplacement 2");
                    Attendre(1.6); break;
                case 41:
                    Capture("02b-selection-emplacement-2");
                    Attendre(1.2); break;
                case 42:
                    CliquerContient("Emplacement 3");
                    Attendre(1.6); break;
                case 43:
                    Capture("02c-selection-emplacement-3");
                    Attendre(1.2); break;
                case 44:
                    // Création seulement si un emplacement libre
                    // est choisi (jamais de création réelle ici).
                    if (!Cliquer("CRÉER UN PERSONNAGE"))
                        Log("Création non ouverte (aucun libre)");
                    Attendre(1.8); break;
                case 45:
                    Capture("02d-creation-personnage");
                    Attendre(1.2); break;
                case 46:
                    CliquerContient("Héroïne");
                    Attendre(1.6); break;
                case 47:
                    Capture("02e-creation-heroine");
                    Attendre(1.2); break;
                case 48:
                    CliquerDans("CreationPersonnage", "RETOUR");
                    Attendre(1.2); break;
                case 4:
                    Cliquer("RETOUR"); Attendre(1.8); break;
                case 5:
                    Cliquer("Options"); Attendre(1.5); break;
                case 6:
                    Capture("03-parametres"); Attendre(1.2); break;
                case 7:
                    Cliquer("Fermer"); Attendre(1.0); break;
                case 8:
                    Cliquer("Accessibilité"); Attendre(1.5); break;
                case 9:
                    Capture("04-accessibilite"); Attendre(1.2); break;
                case 10:
                    if (!Cliquer("Fermer")) Cliquer("X");
                    Attendre(0.8); break;
                case 11:
                    Log("Sortie Play accueil, ouverture ville");
                    EditorApplication.isPlaying = false;
                    Attendre(2.0); break;
                case 12:
                    EditorSceneManager.OpenScene(
                        "Assets/Scenes/PortComplet/" +
                        "T1VilleAbords.unity", OpenSceneMode.Single);
                    EditorApplication.isPlaying = true;
                    Attendre(8.0); break;
                case 49:
                    // Pire cas HUD en mémoire QA seulement :
                    // nom/classe longs, tracker 5 quêtes longues.
                    var asmHud = UnityEngine.Object
                        .FindFirstObjectByType<AssembleurT1>();
                    if (asmHud != null && asmHud.Coordinateur != null)
                    {
                        var jHud = asmHud.Coordinateur.Joueur;
                        jHud.Nom = "AsdasdasdLongNom";
                        jHud.ClasseId = "ecuyer";
                        jHud.EvolutionId = "garde_brume";
                        jHud.Niveau = 20;
                    }
                    var questHud = UnityEngine.Object
                        .FindFirstObjectByType<QuestHud>();
                    if (questHud != null)
                    {
                        var suivies = new List<TrackedQuest>();
                        for (int i = 1; i <= 5; i++)
                        {
                            var q = new TrackedQuest(
                                "Une quête au titre très long " + i,
                                "Acte I — Le jour désaccordé — Fontaine");
                            q.distanceMeters = 123f;
                            q.objectives.Add(new QuestObjective(
                                "Parler à L'aubergiste de la grande auberge",
                                0, 1));
                            suivies.Add(q);
                        }
                        questHud.SetQuests(suivies);
                        questHud.NotifyProgress(
                            "Une quête au titre très long 1",
                            "Parler à L'aubergiste de la grande auberge", 0);
                    }
                    Log("HUD pire cas QA en mémoire");
                    Attendre(1.5); break;
                case 13:
                    Log("Scène jeu=" +
                        SceneManager.GetActiveScene().name);
                    Capture("05-hud-boussole-minimap-barre");
                    Attendre(1.2); break;
                case 50:
                    // QA seulement, memoire vive (sauvegarde lecture
                    // seule cote protocole) : kit + materiaux pour
                    // prouver personnage equipe et forge avec piece.
                    var asm = UnityEngine.Object
                        .FindFirstObjectByType<AssembleurT1>();
                    if (asm != null && asm.Coordinateur != null)
                    {
                        var j = asm.Coordinateur.Joueur;
                        j.KitDepart();
                        j.Inventaire.Ajouter("minerai_fer", 20);
                        // Materiaux/consommables varies : prouver les
                        // icones peintes dans les cases (plus de noms
                        // en texte) et le cout forge avec icone cuir.
                        j.Inventaire.Ajouter("cuir", 3);
                        j.Inventaire.Ajouter("seve", 2);
                        j.Inventaire.Ajouter("herbe_brume", 2);
                        j.Inventaire.Ajouter("cristal_brume", 1);
                        j.Inventaire.AjouterOr(500);
                        j.Forge.ForgeDebloquee = true;
                        j.Forge.AmeliorationsDebloquees = true;
                        j.Forge.AccordageDebloque = true;
                        Log("QA kit depart + materiaux en memoire");
                    }
                    var inv = UnityEngine.Object
                        .FindFirstObjectByType<InventaireFlyffT1>();
                    if (inv != null) { inv.Ouvrir(); Log("Inventaire ouvert"); }
                    else Log("INVENTAIRE INTROUVABLE");
                    Attendre(2.5); break;
                case 51:
                    Capture("05b-inventaire-flyff-personnage");
                    Attendre(1.2); break;
                case 59:
                    // Selectionner la piece portee (armure) : detail
                    // du bas + bouton Retirer contenus (defaut Dave
                    // 2026-12-17 19 h 05).
                    bool clique = false;
                    foreach (var b in UnityEngine.Object
                                 .FindObjectsByType<Button>(
                                     FindObjectsSortMode.None))
                        if (b.gameObject.activeInHierarchy
                            && b.name == "Equip_armure")
                        { b.onClick.Invoke(); clique = true; break; }
                    Log(clique ? "Piece portee selectionnee (armure)"
                               : "CASE EQUIPEMENT INTROUVABLE");
                    Attendre(1.5); break;
                case 60:
                    Capture("05b2-inventaire-detail-retirer");
                    Attendre(1.2); break;
                case 52:
                    var inv2 = UnityEngine.Object
                        .FindFirstObjectByType<InventaireFlyffT1>();
                    if (inv2 != null) inv2.Fermer();
                    var forge = UnityEngine.Object
                        .FindFirstObjectByType<FenetreForgeMarchandsT3>();
                    if (forge != null) { forge.Ouvrir("Forge"); Log("Forge ouverte"); }
                    else Log("FORGE INTROUVABLE");
                    Attendre(2.0); break;
                case 53:
                    Capture("05c-forge-diablo-slot-vide");
                    Attendre(1.0); break;
                case 54:
                    var piece = UnityEngine.Object
                        .FindFirstObjectByType<PieceGlissableForge>();
                    if (piece != null && piece.SurSelection != null)
                    { piece.SurSelection(piece.ItemId); Log("Piece forge selectionnee " + piece.ItemId); }
                    else Log("PIECE FORGE INTROUVABLE");
                    Attendre(1.8); break;
                case 55:
                    Capture("05d-forge-diablo-amelioration");
                    Attendre(1.0); break;
                case 56:
                    Cliquer("Accordage");
                    Attendre(1.5); break;
                case 57:
                    Capture("05e-forge-diablo-accordage");
                    Attendre(1.2); break;
                case 61:
                    Cliquer("Marchands"); Attendre(1.5); break;
                case 62:
                    Capture("05f-forge-marchands");
                    Attendre(1.2); break;
                case 63:
                    Cliquer("Matériaux"); Attendre(1.5); break;
                case 64:
                    Capture("05g-forge-materiaux");
                    Attendre(1.2); break;
                case 65:
                    Cliquer("Kits"); Attendre(1.5); break;
                case 66:
                    Capture("05h-forge-kits");
                    Attendre(1.2); break;
                case 58:
                    var forge2 = UnityEngine.Object
                        .FindFirstObjectByType<FenetreForgeMarchandsT3>();
                    if (forge2 != null) forge2.Fermer();
                    Attendre(1.0); break;
                case 14:
                    var clavier = InputSystem.AddDevice<Keyboard>();
                    InputSystem.QueueStateEvent(clavier,
                        new KeyboardState(Key.M));
                    Log("Touche M virtuelle (grande carte)");
                    Attendre(1.5); break;
                case 15:
                    Capture("06-carte"); Attendre(1.2); break;
                case 16:
                    var clavier2 = InputSystem.AddDevice<Keyboard>();
                    InputSystem.QueueStateEvent(clavier2,
                        new KeyboardState(Key.M));
                    Log("Touche M virtuelle (fermer carte)");
                    Attendre(1.2); break;
                case 17:
                    var ui = UnityEngine.Object
                        .FindFirstObjectByType<QuestDialogueUi>();
                    if (ui == null)
                    {
                        var go = new GameObject("QaDialogue");
                        ui = go.AddComponent<QuestDialogueUi>();
                    }
                    ui.Show(new[]
                    {
                        "L'aubergiste : Bienvenue à Aubelia, " +
                        "voyageur. La route des Abords est sûre " +
                        "jusqu'à la forêt.",
                        "+25 pièces d'or — Récompense de quête"
                    }, "L'aubergiste");
                    Attendre(1.5); break;
                case 18:
                    Capture("07-dialogue-pnj"); Attendre(1.2); break;
                case 70:
                    // Livre de quetes + parametres complets :
                    // debordements cadres Dave 2026-12-17.
                    var livre = UnityEngine.Object
                        .FindFirstObjectByType<LivreQuetesT2>();
                    if (livre != null) { livre.Ouvrir(); Log("Livre quetes ouvert"); }
                    else Log("LIVRE INTROUVABLE");
                    Attendre(1.8); break;
                case 71:
                    Capture("08-livre-quetes"); Attendre(1.2); break;
                case 74:
                    var livreFerme = UnityEngine.Object
                        .FindFirstObjectByType<LivreQuetesT2>();
                    if (livreFerme != null) livreFerme.Fermer();
                    // Memoire QA seulement : arbre complet
                    // Garde-Brume (le novice n'a que 3 sorts).
                    var asmComp = UnityEngine.Object
                        .FindFirstObjectByType<AssembleurT1>();
                    if (asmComp != null && asmComp.Coordinateur != null)
                    {
                        var joueurQa = asmComp.Coordinateur.Joueur;
                        joueurQa.ClasseId = "ecuyer";
                        joueurQa.EvolutionId = "garde_brume";
                        joueurQa.Niveau = 20;
                    }
                    var competences = UnityEngine.Object
                        .FindFirstObjectByType<FenetreCompetencesT2>();
                    if (competences != null)
                    { competences.Ouvrir(); Log("Competences ouvertes"); }
                    else Log("COMPETENCES INTROUVABLES");
                    Attendre(1.8); break;
                case 75:
                    Capture("08b-competences-sorts");
                    Attendre(1.2); break;
                case 72:
                    var competences2 = UnityEngine.Object
                        .FindFirstObjectByType<FenetreCompetencesT2>();
                    if (competences2 != null) competences2.Fermer();
                    var par = UnityEngine.Object.FindFirstObjectByType<
                        Aubelia.PortComplet.IntegrationT5
                            .FenetreParametresCreditsT5>();
                    if (par != null) { par.Ouvrir(); Log("Parametres complets ouverts"); }
                    else Log("PARAMETRES T5 INTROUVABLES");
                    Attendre(1.8); break;
                case 73:
                    Capture("09-parametres-complets");
                    Attendre(1.2); break;
                case 80:
                    var parFerme = UnityEngine.Object.FindFirstObjectByType<
                        Aubelia.PortComplet.IntegrationT5
                            .FenetreParametresCreditsT5>();
                    if (parFerme != null) parFerme.Fermer();
                    var villages = UnityEngine.Object
                        .FindFirstObjectByType<FenetreVillagesT4>();
                    if (villages == null)
                    {
                        var goV = new GameObject("QaVillagesT4");
                        villages = goV.AddComponent<FenetreVillagesT4>();
                        typeof(FenetreVillagesT4).GetMethod("Construire",
                            System.Reflection.BindingFlags.NonPublic |
                            System.Reflection.BindingFlags.Instance)
                            ?.Invoke(villages, null);
                        Log("Villages construits QA (hors scene T4)");
                    }
                    villages.Ouvrir(); Log("Villages ouverts");
                    Attendre(1.8); break;
                case 81:
                    Capture("10-villages"); Attendre(1.2); break;
                case 82:
                    var villagesFerme = UnityEngine.Object
                        .FindFirstObjectByType<FenetreVillagesT4>();
                    if (villagesFerme != null) villagesFerme.Fermer();
                    var speci = UnityEngine.Object
                        .FindFirstObjectByType<FenetreSpecialisationT4>();
                    if (speci == null)
                    {
                        var goS = new GameObject("QaSpecialisationT4");
                        speci = goS.AddComponent<FenetreSpecialisationT4>();
                        typeof(FenetreSpecialisationT4).GetMethod("Construire",
                            System.Reflection.BindingFlags.NonPublic |
                            System.Reflection.BindingFlags.Instance)
                            ?.Invoke(speci, null);
                        Log("Specialisation construite QA (hors scene T4)");
                    }
                    speci.Ouvrir(); Log("Specialisation ouverte");
                    Attendre(1.8); break;
                case 83:
                    Capture("11-specialisation"); Attendre(1.2); break;
                case 84:
                    var speciFerme = UnityEngine.Object
                        .FindFirstObjectByType<FenetreSpecialisationT4>();
                    if (speciFerme != null) speciFerme.Fermer();
                    var eveil = UnityEngine.Object.FindFirstObjectByType<
                        Aubelia.PortComplet.IntegrationT5
                            .FenetreEveilContratsT5>();
                    if (eveil != null) { eveil.Ouvrir(); Log("Eveil ouvert"); }
                    else Log("EVEIL INTROUVABLE");
                    Attendre(1.8); break;
                case 85:
                    Capture("12-eveil-contrats"); Attendre(1.2); break;

                case 89:
                    CliquerContient("Emplacement 1");
                    Attendre(1.6); break;
                case 90:
                    // Modale suppression : ouvrir + annuler
                    // seulement, jamais confirmer.
                    Cliquer("SUPPRIMER");
                    Attendre(1.2); break;
                case 91:
                    Capture("02f-confirmation-suppression");
                    Attendre(1.2); break;
                case 92:
                    Cliquer("Annuler");
                    Attendre(1.2); break;
                case 100:
                    var parFerme2 = UnityEngine.Object.FindFirstObjectByType<
                        Aubelia.PortComplet.IntegrationT5
                            .FenetreParametresCreditsT5>();
                    if (parFerme2 != null) parFerme2.Fermer();
                    var asmChoix = UnityEngine.Object
                        .FindFirstObjectByType<AssembleurT1>();
                    if (asmChoix != null && asmChoix.Choix != null)
                    {
                        asmChoix.Choix.Ouvrir("classe");
                        Log("Choix classe ouvert");
                    }
                    else Log("CHOIX INTROUVABLE");
                    Attendre(1.8); break;
                case 101:
                    Capture("13-choix-classe"); Attendre(1.2); break;
                case 102:
                    var asmChoix2 = UnityEngine.Object
                        .FindFirstObjectByType<AssembleurT1>();
                    if (asmChoix2 != null && asmChoix2.Choix != null)
                        asmChoix2.Choix.Ouvrir("element");
                    Attendre(1.5); break;
                case 103:
                    Capture("13b-choix-element"); Attendre(1.2); break;
                case 104:
                    var asmChoix3 = UnityEngine.Object
                        .FindFirstObjectByType<AssembleurT1>();
                    if (asmChoix3 != null && asmChoix3.Choix != null)
                    {
                        asmChoix3.Coordinateur.Joueur.ClasseId = "ecuyer";
                        asmChoix3.Choix.Ouvrir("evolution");
                    }
                    Attendre(1.5); break;
                case 105:
                    Capture("13c-choix-evolution"); Attendre(1.2); break;
                case 106:
                    var asmJournal = UnityEngine.Object
                        .FindFirstObjectByType<AssembleurT1>();
                    if (asmJournal != null)
                    {
                        if (asmJournal.Choix != null)
                            asmJournal.Choix.Fermer();
                        if (asmJournal.Journal != null)
                        {
                            asmJournal.Journal.Ouvrir();
                            Log("Journal T1 ouvert");
                        }
                        else Log("JOURNAL T1 INTROUVABLE");
                    }
                    Attendre(1.8); break;
                case 107:
                    Capture("14-journal-t1"); Attendre(1.2); break;
                case 108:
                    var asmForgeB = UnityEngine.Object
                        .FindFirstObjectByType<AssembleurT1>();
                    if (asmForgeB != null)
                    {
                        if (asmForgeB.Journal != null)
                            asmForgeB.Journal.Fermer();
                        if (asmForgeB.Forge != null)
                        {
                            asmForgeB.Forge.OuvrirForge();
                            Log("Forge-boutique mode forge ouverte");
                        }
                        else Log("FORGE-BOUTIQUE INTROUVABLE");
                    }
                    Attendre(1.8); break;
                case 109:
                    Capture("15-forge-boutique-forge");
                    Attendre(1.2); break;
                case 110:
                    var asmForgeB2 = UnityEngine.Object
                        .FindFirstObjectByType<AssembleurT1>();
                    if (asmForgeB2 != null && asmForgeB2.Forge != null)
                        asmForgeB2.Forge.OuvrirBoutique();
                    Attendre(1.5); break;
                case 111:
                    Capture("15b-forge-boutique-boutique");
                    Attendre(1.2); break;
                case 112:
                    var asmForgeB3 = UnityEngine.Object
                        .FindFirstObjectByType<AssembleurT1>();
                    if (asmForgeB3 != null && asmForgeB3.Forge != null)
                        asmForgeB3.Forge.Fermer();
                    Attendre(1.0); break;
                case 120:
                    Log("Sortie Play ville, ouverture Mines T3");
                    EditorApplication.isPlaying = false;
                    Attendre(2.0); break;
                case 121:
                    EditorSceneManager.OpenScene(
                        "Assets/Scenes/PortComplet/" +
                        "T3Mines1_10.unity", OpenSceneMode.Single);
                    EditorApplication.isPlaying = true;
                    Attendre(8.0); break;
                case 122:
                    Log("Scène Mines=" +
                        SceneManager.GetActiveScene().name +
                        " journal=" + (UnityEngine.Object
                            .FindFirstObjectByType<JournalMinesT3>()
                            != null) +
                        " carte=" + (UnityEngine.Object
                            .FindFirstObjectByType<CarteMinesT3>()
                            != null));
                    Capture("16-mines-hud-minimap");
                    Attendre(1.2); break;
                case 123:
                    var journalMines = UnityEngine.Object
                        .FindFirstObjectByType<JournalMinesT3>();
                    if (journalMines != null)
                    { journalMines.Ouvrir(); Log("Journal Mines ouvert"); }
                    else Log("JOURNAL MINES INTROUVABLE");
                    Attendre(1.8); break;
                case 124:
                    Capture("16b-journal-mines"); Attendre(1.2); break;
                case 125:
                    var journalMines2 = UnityEngine.Object
                        .FindFirstObjectByType<JournalMinesT3>();
                    if (journalMines2 != null) journalMines2.Fermer();
                    var carteMines = UnityEngine.Object
                        .FindFirstObjectByType<CarteMinesT3>();
                    if (carteMines != null)
                    { carteMines.Ouvrir(); Log("Carte Mines ouverte"); }
                    else Log("CARTE MINES INTROUVABLE");
                    Attendre(1.8); break;
                case 126:
                    Capture("16c-carte-mines"); Attendre(1.2); break;
                case 127:
                    var carteMines2 = UnityEngine.Object
                        .FindFirstObjectByType<CarteMinesT3>();
                    if (carteMines2 != null) carteMines2.Fermer();
                    Attendre(1.0); break;
                case 130:
                    Log("Sortie Play Mines, ouverture T4 réelle");
                    EditorApplication.isPlaying = false;
                    Attendre(2.0); break;
                case 131:
                    EditorSceneManager.OpenScene(
                        "Assets/Scenes/PortComplet/" +
                        "T4ValDeGivre.unity", OpenSceneMode.Single);
                    EditorApplication.isPlaying = true;
                    Attendre(8.0); break;
                case 132:
                    // Scène élémentaire RÉELLE : assembleur T4
                    // branché, contenu villages/spécialisation
                    // complet (jamais la coque hors scène).
                    var asmT4 = UnityEngine.Object
                        .FindFirstObjectByType<AssembleurT4>();
                    Log("Scène T4=" +
                        SceneManager.GetActiveScene().name +
                        " assembleur=" + (asmT4 != null) +
                        " coordinateur=" + (asmT4 != null
                            && asmT4.Coordinateur != null) +
                        " villages=" + (asmT4 != null
                            && asmT4.Villages != null) +
                        " speci=" + (asmT4 != null
                            && asmT4.Specialisation != null));
                    if (asmT4 != null && asmT4.Coordinateur != null
                        && asmT4.Coordinateur.Joueur != null)
                    {
                        var jT4 = asmT4.Coordinateur.Joueur;
                        jT4.Nom = "AsdasdasdLongNom";
                        jT4.ClasseId = "ecuyer";
                        jT4.EvolutionId = "garde_brume";
                        jT4.Niveau = 40;
                    }
                    if (asmT4 != null && asmT4.Villages != null)
                    {
                        asmT4.Villages.Ouvrir("Services");
                        Log("Villages Services ouverts (T4 réelle)");
                    }
                    else Log("ECHEC villages T4 réelle");
                    Attendre(2.0); break;
                case 133:
                    Capture("17-villages-services-t4");
                    Attendre(1.2); break;
                case 134:
                    Cliquer("Marchands"); Attendre(1.5); break;
                case 135:
                    Capture("17b-villages-marchands-t4");
                    Attendre(1.2); break;
                case 136:
                    Cliquer("Matériaux"); Attendre(1.5); break;
                case 137:
                    Capture("17c-villages-materiaux-t4");
                    Attendre(1.2); break;
                case 138:
                    DefilerBas<FenetreVillagesT4>();
                    Attendre(1.2); break;
                case 139:
                    Capture("17d-villages-bas-liste-t4");
                    Attendre(1.2); break;
                case 140:
                    var asmT4b = UnityEngine.Object
                        .FindFirstObjectByType<AssembleurT4>();
                    if (asmT4b != null)
                    {
                        if (asmT4b.Villages != null)
                            asmT4b.Villages.Fermer();
                        if (asmT4b.Specialisation != null)
                        {
                            asmT4b.Specialisation.Ouvrir();
                            Log("Spécialisation ouverte (T4 réelle)");
                        }
                        else Log("ECHEC spécialisation T4 réelle");
                    }
                    Attendre(2.0); break;
                case 141:
                    Capture("18-specialisation-t4");
                    Attendre(1.2); break;
                case 142:
                    DefilerBas<FenetreSpecialisationT4>();
                    Attendre(1.2); break;
                case 143:
                    Capture("18b-specialisation-bas-t4");
                    Attendre(1.2); break;
                case 144:
                    var asmT4c = UnityEngine.Object
                        .FindFirstObjectByType<AssembleurT4>();
                    if (asmT4c != null)
                    {
                        if (asmT4c.Specialisation != null)
                            asmT4c.Specialisation.Fermer();
                        if (asmT4c.Journal != null)
                        {
                            asmT4c.Journal.Ouvrir();
                            Log("Journal Acte II ouvert");
                        }
                        else Log("JOURNAL ACTE2 INTROUVABLE");
                    }
                    Attendre(1.8); break;
                case 145:
                    Capture("19-journal-acte2-t4");
                    Attendre(1.2); break;
                case 146:
                    var asmT4d = UnityEngine.Object
                        .FindFirstObjectByType<AssembleurT4>();
                    if (asmT4d != null)
                    {
                        if (asmT4d.Journal != null)
                            asmT4d.Journal.Fermer();
                        if (asmT4d.Carte != null)
                        {
                            asmT4d.Carte.Ouvrir();
                            Log("Carte du monde T4 ouverte");
                        }
                        else Log("CARTE MONDE INTROUVABLE");
                    }
                    Attendre(1.8); break;
                case 147:
                    Capture("19b-carte-monde-t4");
                    Attendre(1.2); break;
                case 148:
                    var asmT4e = UnityEngine.Object
                        .FindFirstObjectByType<AssembleurT4>();
                    if (asmT4e != null && asmT4e.Carte != null)
                        asmT4e.Carte.Fermer();
                    var journalEnd = UnityEngine.Object
                        .FindFirstObjectByType<JournalEndgameT5>();
                    if (journalEnd != null)
                    { journalEnd.Ouvrir(); Log("Journal endgame ouvert"); }
                    else Log("JOURNAL ENDGAME INTROUVABLE");
                    Attendre(1.8); break;
                case 149:
                    Capture("20-journal-endgame-t5");
                    Attendre(1.2); break;
                case 150:
                    var journalEnd2 = UnityEngine.Object
                        .FindFirstObjectByType<JournalEndgameT5>();
                    if (journalEnd2 != null) journalEnd2.Fermer();
                    var carteEnd = UnityEngine.Object
                        .FindFirstObjectByType<CarteEndgameT5>();
                    if (carteEnd != null)
                    { carteEnd.Ouvrir(); Log("Carte endgame ouverte"); }
                    else Log("CARTE ENDGAME INTROUVABLE");
                    Attendre(1.8); break;
                case 151:
                    Capture("20b-carte-endgame-t5");
                    Attendre(1.2); break;
                case 152:
                    var carteEnd2 = UnityEngine.Object
                        .FindFirstObjectByType<CarteEndgameT5>();
                    if (carteEnd2 != null) carteEnd2.Fermer();
                    var eveilT4 = UnityEngine.Object.FindFirstObjectByType<
                        Aubelia.PortComplet.IntegrationT5
                            .FenetreEveilContratsT5>();
                    if (eveilT4 != null)
                    { eveilT4.Ouvrir(); Log("Éveil ouvert (T4 réelle)"); }
                    else Log("EVEIL INTROUVABLE T4");
                    Attendre(1.8); break;
                case 153:
                    Capture("20c-eveil-contrats-t4");
                    Attendre(1.2); break;
                case 99:
                    // Laisser les captures async s'écrire avant de
                    // sortir du Play (pertes constatées 19 h 19).
                    Log("Attente écriture captures");
                    Attendre(3.0); break;
                default:
                    Terminer(); break;
            }
        }

        static void DefilerBas<T>() where T : Component
        {
            var fenetre = UnityEngine.Object
                .FindFirstObjectByType<T>();
            if (fenetre == null) { Log("DEFILER introuvable"); return; }
            foreach (var scroll in fenetre
                         .GetComponentsInChildren<ScrollRect>(true))
                if (scroll.gameObject.activeInHierarchy)
                    scroll.verticalNormalizedPosition = 0f;
            Log("Liste défilée en bas : " + typeof(T).Name);
        }

        static void Terminer()
        {
            EditorApplication.update -= Tick;
            _actif = false;
            if (EditorApplication.isPlaying)
                EditorApplication.isPlaying = false;
            // Restaurer échelle d'origine de Dave + Game view.
            const string cleEchelle =
                "Aubelia.Accessibilite.EchelleInterface";
            if (_echelleAvantExiste)
                PlayerPrefs.SetFloat(cleEchelle, _echelleAvant);
            else
                PlayerPrefs.DeleteKey(cleEchelle);
            PlayerPrefs.Save();
            RestaurerGameView();
            Log("Fin QA interface mode=" + _mode +
                " échelle restaurée=" +
                (_echelleAvantExiste
                    ? _echelleAvant.ToString("0.00") : "absente"));
            try
            {
                File.AppendAllText(
                    Path.Combine(_dossier, "journal.txt"),
                    "BILAN QA interface terminée\n");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[QaInterface] journal: " + e.Message);
            }
            EditorApplication.delayCall += () =>
            {
                if (!string.IsNullOrEmpty(_sceneRetour) &&
                    File.Exists(Path.Combine(
                        Directory.GetParent(Application.dataPath).FullName,
                        _sceneRetour)))
                    EditorSceneManager.OpenScene(_sceneRetour,
                        OpenSceneMode.Single);
                else
                    EditorSceneManager.OpenScene(
                        "Assets/Scenes/PortComplet/T5Accueil.unity",
                        OpenSceneMode.Single);
            };
        }
    }
}
