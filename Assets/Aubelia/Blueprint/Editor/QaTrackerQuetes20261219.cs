// QA tracker quetes droite centre anti-depassement — 2026-12-19.
// Trigger QaTrackerQuetes.trigger a la racine, contenu "go".
// Play T1, quetes longues injectees en memoire seulement,
// captures 1920x1080@1.00, 1920x1080@1.30, 1335x748@1.30,
// audit alignement/marges. Sauvegarde non touchee.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.UI;

namespace Aubelia.Blueprint.Editor
{
    [InitializeOnLoad]
    public static class QaTrackerQuetes20261219
    {
        const string CleEchelle =
            "Aubelia.Accessibilite.EchelleInterface";

        static bool Actif {
            get => SessionState.GetBool("QaTrackerActif", false);
            set => SessionState.SetBool("QaTrackerActif", value);
        }
        static int Phase {
            get => SessionState.GetInt("QaTrackerPhase", 0);
            set => SessionState.SetInt("QaTrackerPhase", value);
        }
        static string Dossier {
            get => SessionState.GetString("QaTrackerDossier", "");
            set => SessionState.SetString("QaTrackerDossier", value);
        }
        static double Prochain {
            get => SessionState.GetFloat("QaTrackerProchain", 0f);
            set => SessionState.SetFloat("QaTrackerProchain",
                (float)value);
        }
        static double Debut {
            get => SessionState.GetFloat("QaTrackerDebut", 0f);
            set => SessionState.SetFloat("QaTrackerDebut",
                (float)value);
        }
        static string CaptureAttente {
            get {
                string v = SessionState.GetString(
                    "QaTrackerCapture", "");
                return string.IsNullOrEmpty(v) ? null : v;
            }
            set => SessionState.SetString("QaTrackerCapture",
                value ?? "");
        }
        static double CaptureDeadline {
            get => SessionState.GetFloat("QaTrackerDeadline", 0f);
            set => SessionState.SetFloat("QaTrackerDeadline",
                (float)value);
        }
        static float EchelleAvant {
            get => SessionState.GetFloat("QaTrackerEchelleAvant", 1f);
            set => SessionState.SetFloat("QaTrackerEchelleAvant", value);
        }
        static bool EchelleAvantExiste {
            get => SessionState.GetBool("QaTrackerEchelleExiste", false);
            set => SessionState.SetBool("QaTrackerEchelleExiste", value);
        }
        static int GvIndexAvant {
            get => SessionState.GetInt("QaTrackerGvIndex", -1);
            set => SessionState.SetInt("QaTrackerGvIndex", value);
        }
        static bool GvMaxAvant {
            get => SessionState.GetBool("QaTrackerGvMax", false);
            set => SessionState.SetBool("QaTrackerGvMax", value);
        }
        static bool RetourAccueil {
            get => SessionState.GetBool("QaTrackerRetour", false);
            set => SessionState.SetBool("QaTrackerRetour", value);
        }
        static int GvCustomIndex {
            get => SessionState.GetInt("QaTrackerGvCustom", -1);
            set => SessionState.SetInt("QaTrackerGvCustom", value);
        }

        static double _prochaineVerification;
        static string Racine =>
            Directory.GetParent(Application.dataPath).FullName;

        static QaTrackerQuetes20261219()
        {
            EditorApplication.update -= VerifierTrigger;
            EditorApplication.update += VerifierTrigger;
            EditorApplication.delayCall += () =>
            {
                if (Actif)
                {
                    EditorApplication.update -= Tick;
                    EditorApplication.update += Tick;
                }
            };
        }

        static void VerifierTrigger()
        {
            if (Actif)
            {
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
                return;
            }
            if (EditorApplication.isPlaying
                || EditorApplication.isCompiling) return;
            if (RetourAccueil)
            {
                RetourAccueil = false;
                EditorSceneManager.OpenScene(
                    "Assets/Scenes/PortComplet/T5Accueil.unity",
                    OpenSceneMode.Single);
                return;
            }
            if (EditorApplication.timeSinceStartup
                < _prochaineVerification) return;
            _prochaineVerification =
                EditorApplication.timeSinceStartup + 1.0;
            string trigger = Path.Combine(Racine,
                "QaTrackerQuetes.trigger");
            if (!File.Exists(trigger)) return;
            string contenu = "";
            try { contenu = File.ReadAllText(trigger).Trim(); }
            catch { }
            try { File.Delete(trigger); } catch { }
            if (contenu == "retour")
            {
                RetourAccueil = true;
                return;
            }
            if (SceneManager.GetActiveScene().isDirty)
            {
                Debug.LogError("[QaTracker] Scene dirty, refus.");
                return;
            }
            Lancer();
        }

        static void Lancer()
        {
            if (Actif) return;
            Dossier = Path.Combine(Racine, "Captures",
                "qa-tracker-quetes-" + DateTime.Now.ToString(
                    "yyyyMMdd-HHmmss",
                    CultureInfo.InvariantCulture));
            Directory.CreateDirectory(Dossier);
            EchelleAvantExiste = PlayerPrefs.HasKey(CleEchelle);
            EchelleAvant = PlayerPrefs.GetFloat(CleEchelle, 1f);
            GvCustomIndex = -1;
            Phase = 0;
            Actif = true;
            Log("Debut QA tracker dossier=" + Dossier +
                " echelleAvant=" + EchelleAvant.ToString(
                    "0.00", CultureInfo.InvariantCulture));
            PreparerGameView(1920, 1080, true);
            ImposerEchelle(1f);
            EditorSceneManager.OpenScene(
                "Assets/Scenes/PortComplet/T1VilleAbords.unity",
                OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
            Debut = EditorApplication.timeSinceStartup;
            Attendre(6);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static void Log(string s)
        {
            try
            {
                if (!string.IsNullOrEmpty(Dossier))
                    File.AppendAllText(
                        Path.Combine(Dossier, "journal.txt"),
                        DateTime.Now.ToString("HH:mm:ss ") + s + "\n");
            }
            catch { }
            Debug.Log("[QaTracker] " + s);
        }

        static void Attendre(double secondes) =>
            Prochain = EditorApplication.timeSinceStartup + secondes;

        static void ImposerEchelle(float echelle)
        {
            PlayerPrefs.SetFloat(CleEchelle, echelle);
            PlayerPrefs.Save();
            if (EditorApplication.isPlaying)
                AccessibiliteT5.AppliquerEchelleInterface();
            Log("echelle interface imposee " + echelle.ToString(
                "0.00", CultureInfo.InvariantCulture));
        }

        static void PreparerGameView(int largeur, int hauteur,
                                     bool memoriserAvant)
        {
            try
            {
                var asm = typeof(EditorWindow).Assembly;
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
                var getTextes = groupe.GetType()
                    .GetMethod("GetDisplayTexts");
                string[] textes =
                    (string[])getTextes.Invoke(groupe, null);
                string cible = largeur + "x" + hauteur;
                int index = -1;
                for (int i = 0; i < textes.Length; i++)
                    if (textes[i].Contains(cible)
                        || textes[i].Contains(
                               largeur + " x " + hauteur))
                    { index = i; break; }
                if (index < 0)
                {
                    var sizeType = asm.GetType(
                        "UnityEditor.GameViewSize");
                    var typeEnum = asm.GetType(
                        "UnityEditor.GameViewSizeType");
                    object fixe = Enum.Parse(typeEnum,
                        "FixedResolution");
                    object taille = Activator.CreateInstance(
                        sizeType,
                        BindingFlags.Public |
                        BindingFlags.NonPublic |
                        BindingFlags.Instance, null,
                        new object[] { fixe, largeur, hauteur,
                            "QA Aubelia " + cible }, null);
                    groupe.GetType().GetMethod("AddCustomSize")
                        .Invoke(groupe, new[] { taille });
                    textes = (string[])getTextes.Invoke(groupe, null);
                    index = textes.Length - 1;
                    GvCustomIndex = index;
                    Log("GameView custom ajoutee " + cible);
                }
                var gvType = asm.GetType("UnityEditor.GameView");
                var fenetre = EditorWindow.GetWindow(gvType);
                var prop = gvType.GetProperty("selectedSizeIndex",
                    BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Instance);
                if (memoriserAvant)
                {
                    GvIndexAvant = (int)prop.GetValue(fenetre);
                    GvMaxAvant = fenetre.maximized;
                }
                prop.SetValue(fenetre, index);
                fenetre.maximized = true;
                fenetre.Focus();
                fenetre.Repaint();
                Log("GameView " + textes[index]);
            }
            catch (Exception e)
            {
                Log("GameView echec " + e.Message);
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
                if (GvIndexAvant >= 0)
                    prop.SetValue(fenetre, GvIndexAvant);
                fenetre.maximized = GvMaxAvant;
                fenetre.Repaint();
                if (GvCustomIndex >= 0)
                {
                    var sizesType = asm.GetType(
                        "UnityEditor.GameViewSizes");
                    var singleton = typeof(ScriptableSingleton<>)
                        .MakeGenericType(sizesType);
                    object sizes = singleton.GetProperty("instance",
                        BindingFlags.Public |
                        BindingFlags.NonPublic |
                        BindingFlags.Static).GetValue(null);
                    object groupe = sizesType.GetMethod("GetGroup")
                        .Invoke(sizes, new object[]
                            { GameViewSizeGroupType.Standalone });
                    groupe.GetType().GetMethod("RemoveCustomSize")
                        .Invoke(groupe,
                            new object[] { GvCustomIndex });
                    GvCustomIndex = -1;
                    Log("GameView custom retiree");
                }
            }
            catch (Exception e)
            {
                Log("GameView restauration echec " + e.Message);
            }
        }

        static QuestHud InjecterQuetes()
        {
            var hud = UnityEngine.Object
                .FindFirstObjectByType<QuestHud>();
            if (hud == null) return null;
            var q1 = new TrackedQuest(
                "Le très long titre de la quête des braises " +
                "oubliées sous la montagne",
                "Chapitre des profondeurs — Mines de brume, " +
                "palier sûr de l'étage quarante-cinq")
            { distanceMeters = 1234f };
            q1.objectives.Add(new QuestObjective(
                "Retrouver les trois fragments de la clé " +
                "ancienne dans les galeries inondées", 2, 3));
            q1.objectives.Add(new QuestObjective(
                "Parler à la gardienne du palier avant de " +
                "descendre plus profondément", 0, 1));
            var q2 = new TrackedQuest(
                "Une seconde quête au titre volontairement " +
                "beaucoup trop long pour une ligne",
                "Forêt profonde — Clairière de Sève");
            q2.objectives.Add(new QuestObjective(
                "Récolter des éclats de sève lumineuse près " +
                "des racines anciennes", 7, 12));
            q2.objectives.Add(new QuestObjective(
                "Protéger le bosquet pendant la nuit", 1, 1));
            var q3 = new TrackedQuest(
                "Troisième suivi", "Val de Givre — Lac Miroir");
            q3.objectives.Add(new QuestObjective(
                "Geler la surface du lac avec l'accordage " +
                "de rosée de la forge", 0, 1));
            hud.SetQuests(new[] { q1, q2, q3 });
            return hud;
        }

        static void AuditerLargeurs(string etape, QuestHud hud)
        {
            // Panneau tracker = parent de l'en-tete ; cadre
            // minimap = premier enfant du canvas minimap T1/T2.
            RectTransform panneau = null;
            foreach (var t in hud.GetComponentsInChildren<Text>(true))
                if (t.text.Contains("QUÊTES"))
                    panneau = t.rectTransform.parent as RectTransform;
            RectTransform minimap = null;
            foreach (string nom in new[] {
                "AubeliaMinimapT1Canvas", "AubeliaCarteT2Canvas" })
            {
                var go = GameObject.Find(nom);
                if (go != null && go.transform.childCount > 0)
                {
                    minimap = go.transform.GetChild(0)
                        as RectTransform;
                    if (minimap != null
                        && minimap.gameObject.activeInHierarchy)
                        break;
                }
            }
            string F(RectTransform r)
            {
                if (r == null) return "absent";
                var c = new Vector3[4];
                r.GetWorldCorners(c);
                return "largeur=" + (c[2].x - c[0].x).ToString(
                        "0.0", CultureInfo.InvariantCulture)
                    + " ecranX=" + c[0].x.ToString(
                        "0.0", CultureInfo.InvariantCulture)
                    + ".." + c[2].x.ToString(
                        "0.0", CultureInfo.InvariantCulture)
                    + " rect=" + r.rect.width.ToString(
                        "0.0", CultureInfo.InvariantCulture);
            }
            float delta = panneau != null && minimap != null
                ? Mathf.Abs(panneau.rect.width - minimap.rect.width)
                : -1f;
            Log("AUDIT-LARGEURS " + etape
                + " tracker[" + F(panneau) + "]"
                + " minimap[" + F(minimap) + "]"
                + " deltaRect=" + delta.ToString(
                    "0.00", CultureInfo.InvariantCulture)
                + (delta >= 0f && delta < 0.6f
                    ? " MEME-LARGEUR-OK" : " MEME-LARGEUR-ECHEC"));
        }

        static void Auditer(string etape)
        {
            var hud = UnityEngine.Object
                .FindFirstObjectByType<QuestHud>();
            if (hud == null)
            {
                Log("AUDIT " + etape + " QuestHud absent");
                return;
            }
            AuditerLargeurs(etape, hud);
            foreach (var t in hud.GetComponentsInChildren<Text>(true))
            {
                if (string.IsNullOrEmpty(t.text)) continue;
                if (!t.text.Contains("QUÊTES")
                    && !t.text.Contains("braises")
                    && !t.text.Contains("Troisième")) continue;
                var rt = t.rectTransform;
                var coins = new Vector3[4];
                rt.GetWorldCorners(coins);
                Log("AUDIT " + etape +
                    " align=" + t.alignment +
                    " font=" + t.fontSize +
                    " bestFit=" + t.resizeTextForBestFit +
                    "/" + t.resizeTextMinSize + "-" +
                    t.resizeTextMaxSize +
                    " rect=" + rt.rect.width.ToString(
                        "0", CultureInfo.InvariantCulture) + "x" +
                    rt.rect.height.ToString(
                        "0", CultureInfo.InvariantCulture) +
                    " prefH=" + t.preferredHeight.ToString(
                        "0", CultureInfo.InvariantCulture) +
                    " ecranX=" + coins[0].x.ToString(
                        "0", CultureInfo.InvariantCulture) + ".." +
                    coins[2].x.ToString(
                        "0", CultureInfo.InvariantCulture) +
                    " ecranY=" + coins[0].y.ToString(
                        "0", CultureInfo.InvariantCulture) + ".." +
                    coins[2].y.ToString(
                        "0", CultureInfo.InvariantCulture) +
                    " screen=" + Screen.width + "x" +
                    Screen.height +
                    " texte='" + t.text.Replace("\n", " | ")
                        .Substring(0, Math.Min(90, t.text.Length))
                    + "'");
            }
        }

        static void Capture(string nom)
        {
            string fichier = nom + "-" + DateTime.Now.ToString(
                "HHmmss-fff", CultureInfo.InvariantCulture) + ".png";
            ScreenCapture.CaptureScreenshot(
                Path.Combine(Dossier, fichier));
            CaptureAttente = fichier;
            CaptureDeadline =
                EditorApplication.timeSinceStartup + 3.0;
            Log("capture " + fichier);
        }

        static bool CaptureTerminee()
        {
            if (CaptureAttente == null) return true;
            string chemin = Path.Combine(Dossier, CaptureAttente);
            try
            {
                if (File.Exists(chemin))
                {
                    var info = new FileInfo(chemin);
                    if (info.Length > 1000
                        && (DateTime.Now - info.LastWriteTime)
                               .TotalSeconds > 0.2)
                    {
                        CaptureAttente = null;
                        return true;
                    }
                }
            }
            catch { }
            if (EditorApplication.timeSinceStartup
                > CaptureDeadline)
            {
                Log("CAPTURE present=" + File.Exists(chemin) +
                    " " + CaptureAttente);
                CaptureAttente = null;
                return true;
            }
            return false;
        }

        static void Tick()
        {
            if (!Actif) return;
            Application.runInBackground = true;
            if (EditorApplication.isPlaying
                && EditorApplication.isPaused)
                EditorApplication.isPaused = false;
            if (!CaptureTerminee()) return;
            if (EditorApplication.timeSinceStartup < Prochain)
                return;
            double ecoule = EditorApplication.timeSinceStartup - Debut;
            switch (Phase)
            {
                case 0:
                    if (InjecterQuetes() == null)
                    {
                        if (ecoule > 35)
                        {
                            Log("ECHEC QuestHud absent");
                            Phase = 9; Attendre(0.5);
                        }
                        else Attendre(1);
                        break;
                    }
                    Auditer("1920x1080@1.00");
                    Capture("tracker-1920x1080-echelle100");
                    Phase = 1; Attendre(1.2);
                    break;
                case 1:
                    ImposerEchelle(1.3f);
                    InjecterQuetes();
                    Phase = 2; Attendre(1.5);
                    break;
                case 2:
                    InjecterQuetes();
                    Auditer("1920x1080@1.30");
                    Capture("tracker-1920x1080-echelle130");
                    Phase = 3; Attendre(1.2);
                    break;
                case 3:
                    PreparerGameView(1335, 748, false);
                    ImposerEchelle(1.3f);
                    InjecterQuetes();
                    Phase = 4; Attendre(1.8);
                    break;
                case 4:
                    InjecterQuetes();
                    Auditer("1335x748@1.30");
                    Capture("tracker-1335x748-echelle130");
                    Phase = 9; Attendre(1.2);
                    break;
                case 9:
                    Terminer();
                    break;
            }
        }

        static void Terminer()
        {
            EditorApplication.update -= Tick;
            Actif = false;
            if (EditorApplication.isPlaying)
                EditorApplication.isPlaying = false;
            if (EchelleAvantExiste)
                PlayerPrefs.SetFloat(CleEchelle, EchelleAvant);
            else
                PlayerPrefs.DeleteKey(CleEchelle);
            PlayerPrefs.Save();
            Log("echelle restauree " + EchelleAvant.ToString(
                "0.00", CultureInfo.InvariantCulture));
            RestaurerGameView();
            RetourAccueil = true;
            Log("BILAN QA tracker quetes termine");
        }
    }
}
