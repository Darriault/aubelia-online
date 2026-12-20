// OBSOLETE 2026-12-19 soir : boussole enlevee completement
// (Dave), flèche quête active seulement. Voir
// QaFlecheQuete20261219. Ne pas relancer tel quel.
// QA guidage quêtes (Dave, 2026-12-19) : boussole ESO avec
// repères !/◆, option désactiver boussole (Paramètres P) +
// flèche de suivi WoW, quête boulangère q02 nommée (caisse de
// pains / tonneau de farine / caisse de vaisselle), noms PNJ
// discrets sans gros cadre, signes ! doré / ? gris / ? doré,
// sélection au livre = suivi prioritaire.
// Trigger QaGuidageQuetes.trigger à la racine, contenu "go".
// Play T1VilleAbords, manipulations mémoire seulement,
// sauvegarde protégée en lecture seule par le script externe,
// PlayerPrefs (boussole/sélection/échelle) restaurés à la fin.
using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.PortComplet.IntegrationT1;
using Aubelia.PortComplet.IntegrationT5;
using Aubelia.UI;
using Aubelia.UI.T1;

namespace Aubelia.Blueprint.Editor
{
    [InitializeOnLoad]
    public static class QaGuidageQuetes20261219
    {
        const string CleEchelle =
            "Aubelia.Accessibilite.EchelleInterface";
        const string CleBoussole = "Aubelia.Reglages.BoussoleActive";
        const string CleSelection =
            "Aubelia.Guidage.QueteSelectionnee";

        static bool Actif {
            get => SessionState.GetBool("QaGuidageActif", false);
            set => SessionState.SetBool("QaGuidageActif", value);
        }
        static int Phase {
            get => SessionState.GetInt("QaGuidagePhase", 0);
            set => SessionState.SetInt("QaGuidagePhase", value);
        }
        static string Dossier {
            get => SessionState.GetString("QaGuidageDossier", "");
            set => SessionState.SetString("QaGuidageDossier", value);
        }
        static double Prochain {
            get => SessionState.GetFloat("QaGuidageProchain", 0f);
            set => SessionState.SetFloat("QaGuidageProchain",
                (float)value);
        }
        static double Debut {
            get => SessionState.GetFloat("QaGuidageDebut", 0f);
            set => SessionState.SetFloat("QaGuidageDebut",
                (float)value);
        }
        static string CaptureAttente {
            get {
                string v = SessionState.GetString(
                    "QaGuidageCapture", "");
                return string.IsNullOrEmpty(v) ? null : v;
            }
            set => SessionState.SetString("QaGuidageCapture",
                value ?? "");
        }
        static double CaptureDeadline {
            get => SessionState.GetFloat("QaGuidageDeadline", 0f);
            set => SessionState.SetFloat("QaGuidageDeadline",
                (float)value);
        }
        static float EchelleAvant {
            get => SessionState.GetFloat("QaGuidageEchelleAvant", 1f);
            set => SessionState.SetFloat("QaGuidageEchelleAvant",
                value);
        }
        static bool BoussoleAvant {
            get => SessionState.GetBool("QaGuidageBoussoleAvant", true);
            set => SessionState.SetBool("QaGuidageBoussoleAvant",
                value);
        }
        static string SelectionAvant {
            get => SessionState.GetString("QaGuidageSelectionAvant",
                                          "");
            set => SessionState.SetString("QaGuidageSelectionAvant",
                                          value);
        }
        static int GvIndexAvant {
            get => SessionState.GetInt("QaGuidageGvIndex", -1);
            set => SessionState.SetInt("QaGuidageGvIndex", value);
        }
        static bool GvMaxAvant {
            get => SessionState.GetBool("QaGuidageGvMax", false);
            set => SessionState.SetBool("QaGuidageGvMax", value);
        }
        static bool RetourAccueil {
            get => SessionState.GetBool("QaGuidageRetour", false);
            set => SessionState.SetBool("QaGuidageRetour", value);
        }
        static int GvCustomIndex {
            get => SessionState.GetInt("QaGuidageGvCustom", -1);
            set => SessionState.SetInt("QaGuidageGvCustom", value);
        }

        static double _prochaineVerification;
        static string Racine =>
            Directory.GetParent(Application.dataPath).FullName;

        static QaGuidageQuetes20261219()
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
                "QaGuidageQuetes.trigger");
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
                Debug.LogError("[QaGuidage] Scene dirty, refus.");
                return;
            }
            Lancer();
        }

        static void Lancer()
        {
            if (Actif) return;
            Dossier = Path.Combine(Racine, "Captures",
                "qa-guidage-quetes-" + DateTime.Now.ToString(
                    "yyyyMMdd-HHmmss",
                    CultureInfo.InvariantCulture));
            Directory.CreateDirectory(Dossier);
            EchelleAvant = PlayerPrefs.GetFloat(CleEchelle, 1f);
            BoussoleAvant = PlayerPrefs.GetInt(CleBoussole, 1) != 0;
            SelectionAvant = PlayerPrefs.GetString(CleSelection, "");
            GvCustomIndex = -1;
            Phase = 0;
            Actif = true;
            Log("Debut QA guidage dossier=" + Dossier);
            PreparerGameView(1920, 1080, true);
            PlayerPrefs.SetFloat(CleEchelle, 1f);
            PlayerPrefs.Save();
            EditorSceneManager.OpenScene(
                "Assets/Scenes/PortComplet/T1VilleAbords.unity",
                OpenSceneMode.Single);
            EditorApplication.isPlaying = true;
            Debut = EditorApplication.timeSinceStartup;
            Attendre(7);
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
            Debug.Log("[QaGuidage] " + s);
        }

        static void Attendre(double secondes) =>
            Prochain = EditorApplication.timeSinceStartup + secondes;

        // Injecte en mémoire une quête guidée vers la boulangère
        // (donneur) + les objets q02, sans toucher la sauvegarde.
        static bool InjecterGuidage()
        {
            var hud = UnityEngine.Object
                .FindFirstObjectByType<QuestHud>();
            if (hud == null) return false;
            var q = new TrackedQuest(
                "Midi, et tout est à l'envers",
                "Acte I — Marché")
            {
                guidanceQuestId = "q02_objets_deplaces",
                guidanceTargetId = "objet_deplace",
                guidanceLabel =
                    "Caisse de pains, tonneau de farine, " +
                    "caisse de vaisselle (E)",
                guidanceIsGiver = false,
                guidancePriority = 0,
            };
            q.objectives.Add(new QuestObjective(
                "Caisse de pains, tonneau de farine, " +
                "caisse de vaisselle (E)", 0, 3));
            var donneur = new TrackedQuest(
                "Parler à la boulangère", "Acte I — Fontaine")
            {
                guidanceQuestId = "q02_objets_deplaces",
                guidanceTargetId = "pnj_boulangere",
                guidanceLabel = "La boulangère",
                guidanceIsGiver = true,
                guidancePriority = 1,
            };
            donneur.objectives.Add(new QuestObjective(
                "Parler à La boulangère (Fontaine)", 0, 1));
            hud.SetQuests(new[] { q, donneur });
            return true;
        }

        static PnjT1 Boulangere() =>
            PnjT1.ParId("pnj_boulangere")
            ?? PnjT1.ParId("boulangere");

        static void ActiverObjetsQ02()
        {
            int n = 0;
            foreach (var point in UnityEngine.Object
                         .FindObjectsByType<PointInteractionT1>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
            {
                if (point.queteId != "q02_objets_deplaces") continue;
                var pos = point.transform.position;
                string nom =
                    Vector2.Distance(new Vector2(pos.x, pos.z),
                                     new Vector2(37f, -4f)) < 4f
                        ? "Caisse de pains"
                    : Vector2.Distance(new Vector2(pos.x, pos.z),
                                       new Vector2(40f, -12f)) < 4f
                        ? "Tonneau de farine"
                        : "Caisse de vaisselle du marché";
                point.DefinirLibelle(nom);
                point.gameObject.SetActive(true);
                n++;
                Log("objet q02 " + nom + " a " + pos);
            }
            Log("objets q02 actifs=" + n);
        }

        static void DeplacerJoueur(Vector3 cible, string quoi)
        {
            var joueur = UnityEngine.Object
                .FindFirstObjectByType<JoueurT1>();
            if (joueur == null)
            {
                Log("joueur absent pour " + quoi);
                return;
            }
            var rb = joueur.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.position = cible;
                rb.linearVelocity = Vector3.zero;
            }
            joueur.transform.position = cible;
            Log("joueur deplace " + quoi + " -> " + cible);
        }

        static bool CliquerContient(string texte)
        {
            foreach (var b in UnityEngine.Object
                         .FindObjectsByType<Button>(
                             FindObjectsSortMode.None))
            {
                if (!b.gameObject.activeInHierarchy) continue;
                var t = b.GetComponentInChildren<Text>();
                if (t != null && t.text.Contains(texte))
                {
                    b.onClick.Invoke();
                    Log("clic bouton '" + t.text + "'");
                    return true;
                }
            }
            Log("bouton introuvable: " + texte);
            return false;
        }

        static bool CliquerExact(string texte)
        {
            foreach (var b in UnityEngine.Object
                         .FindObjectsByType<Button>(
                             FindObjectsSortMode.None))
            {
                if (!b.gameObject.activeInHierarchy) continue;
                var t = b.GetComponentInChildren<Text>();
                if (t != null && t.text.Trim() == texte)
                {
                    b.onClick.Invoke();
                    Log("clic exact '" + texte + "'");
                    return true;
                }
            }
            Log("bouton exact introuvable: " + texte);
            return false;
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
                case 0: // boussole ON, repères + pilule
                    // Sauvegarde de Dave dans un intérieur : sortir
                    // en ville d'abord (mémoire, sauvegarde RO).
                    if (Boulangere() == null
                        && UnityEngine.SceneManagement.SceneManager
                               .GetActiveScene().name
                           .StartsWith("Interieur"))
                    {
                        Log("QA interieur -> sortie ville");
                        Aubelia.PortComplet.IntegrationArt
                            .PortailsInterieursArt
                            .DemanderChargement(
                                "ville", "spawn_devant_mairie");
                        Attendre(9);
                        break;
                    }
                    if (!InjecterGuidage())
                    {
                        if (ecoule > 150)
                        {
                            Log("ECHEC QuestHud absent");
                            Phase = 99; Attendre(0.5);
                        }
                        else Attendre(1);
                        break;
                    }
                    ActiverObjetsQ02();
                    var b0 = Boulangere();
                    Log("boulangere=" + (b0 != null
                        ? b0.transform.position.ToString()
                        : "ABSENTE"));
                    Phase = 1; Attendre(1.5);
                    break;
                case 1:
                    InjecterGuidage();
                    Capture("01-boussole-reperes");
                    Phase = 2; Attendre(1.2);
                    break;
                case 2: // paramètres P, section Guidage
                    var fenetre = UnityEngine.Object
                        .FindFirstObjectByType<
                            FenetreParametresCreditsT5>();
                    if (fenetre == null)
                    {
                        var go = new GameObject("QaParametres");
                        fenetre = go.AddComponent<
                            FenetreParametresCreditsT5>();
                    }
                    fenetre.Ouvrir();
                    Phase = 3; Attendre(1.2);
                    break;
                case 3:
                    Capture("02-parametres-guidage");
                    CliquerContient("Boussole (repères");
                    Phase = 4; Attendre(1.2);
                    break;
                case 4:
                    Capture("03-parametres-boussole-off");
                    var fenetre4 = UnityEngine.Object
                        .FindFirstObjectByType<
                            FenetreParametresCreditsT5>();
                    if (fenetre4 != null) fenetre4.Fermer();
                    Phase = 5; Attendre(1.2);
                    break;
                case 5: // flèche de suivi, boussole masquée
                    InjecterGuidage();
                    Phase = 6; Attendre(1.2);
                    break;
                case 6:
                    InjecterGuidage();
                    Capture("04-fleche-suivi");
                    Phase = 7; Attendre(1.0);
                    break;
                case 7: // livre de quêtes : sélectionner q02
                    var journal = UnityEngine.Object
                        .FindFirstObjectByType<JournalQuetesT1>();
                    if (journal == null)
                    {
                        Log("journal T1 absent");
                        Phase = 9; Attendre(0.5);
                        break;
                    }
                    journal.Ouvrir();
                    Phase = 8; Attendre(1.2);
                    break;
                case 8:
                    var ligne = GameObject.Find(
                        "Quete_q02_objets_deplaces");
                    var btn = ligne != null
                        ? ligne.GetComponent<Button>() : null;
                    if (btn != null)
                    {
                        btn.onClick.Invoke();
                        Log("selection q02 au livre cliquee");
                    }
                    else Log("ligne q02 introuvable au livre");
                    Phase = 9; Attendre(1.2);
                    break;
                case 9:
                    Capture("05-livre-selection-q02");
                    var journal2 = UnityEngine.Object
                        .FindFirstObjectByType<JournalQuetesT1>();
                    if (journal2 != null) journal2.Fermer();
                    Phase = 10; Attendre(1.0);
                    break;
                case 10: // objets q02 au marché, ◆ + libellés
                    ActiverObjetsQ02();
                    InjecterGuidage();
                    DeplacerJoueur(new Vector3(31f, 2f, -8f),
                                   "marche q02");
                    Phase = 11; Attendre(2.0);
                    break;
                case 11:
                    ActiverObjetsQ02();
                    InjecterGuidage();
                    Capture("06-objets-boulangere-marche");
                    Phase = 12; Attendre(1.0);
                    break;
                case 12: // nom PNJ discret + ! doré
                    var b = Boulangere();
                    if (b != null)
                    {
                        b.DefinirMarqueur(
                            EtatMarqueurQuete.DisponibleHistoire);
                        DeplacerJoueur(
                            b.transform.position
                            + new Vector3(0f, 1f, -5f),
                            "pres boulangere");
                    }
                    InjecterGuidage();
                    Phase = 13; Attendre(2.0);
                    break;
                case 13:
                    var b13 = Boulangere();
                    if (b13 != null) b13.DefinirMarqueur(
                        EtatMarqueurQuete.DisponibleHistoire);
                    InjecterGuidage();
                    Capture("07-pnj-nom-sans-cadre-exclamation-dore");
                    Phase = 14; Attendre(1.0);
                    break;
                case 14: // ? gris en cours
                    var b14 = Boulangere();
                    if (b14 != null) b14.DefinirMarqueur(
                        EtatMarqueurQuete.EnCours);
                    Phase = 15; Attendre(1.2);
                    break;
                case 15:
                    Capture("08-pnj-interrogation-gris");
                    Phase = 16; Attendre(0.8);
                    break;
                case 16: // ? doré prête
                    var b16 = Boulangere();
                    if (b16 != null) b16.DefinirMarqueur(
                        EtatMarqueurQuete.PretARendre);
                    Phase = 17; Attendre(1.2);
                    break;
                case 17:
                    Capture("09-pnj-interrogation-dore");
                    Phase = 18; Attendre(0.8);
                    break;
                case 18: // barre bas-gauche -> Paramètres complet
                    var barre = GameObject.Find("MenuBas_Paramètres");
                    var btnBarre = barre != null
                        ? barre.GetComponent<Button>() : null;
                    if (btnBarre != null)
                    {
                        btnBarre.onClick.Invoke();
                        Log("clic barre bas-gauche Parametres");
                    }
                    else Log("barre bas-gauche introuvable");
                    Phase = 19; Attendre(1.4);
                    break;
                case 19:
                    Capture("10-menu-complet-une-page");
                    CliquerExact("Personnage");
                    Phase = 20; Attendre(1.4);
                    break;
                case 20:
                    Capture("11-fenetre-personnage-inventaire");
                    Phase = 21; Attendre(0.8);
                    break;
                case 21: // fermer inventaire, rouvrir menu, Échap
                    OuvertureFenetresAubelia.Inventaire();
                    OuvertureFenetresAubelia.Parametres();
                    Phase = 22; Attendre(1.2);
                    break;
                case 22:
                    var fen22 = UnityEngine.Object
                        .FindFirstObjectByType<
                            FenetreParametresCreditsT5>();
                    Log("menu complet ouvert avant Echap="
                        + (fen22 != null && fen22.EstOuverte));
                    if (fen22 != null) fen22.Fermer();
                    Log("menu complet ferme (Echap simule)="
                        + (fen22 != null && !fen22.EstOuverte));
                    InjecterGuidage();
                    Phase = 23; Attendre(1.0);
                    break;
                case 23:
                    InjecterGuidage();
                    Capture("12-hud-barre-bas-gauche");
                    Phase = 24; Attendre(0.8);
                    break;
                case 24: // fenêtre réduite + échelle 1,30, boussole
                    PreparerGameView(1335, 748, false);
                    PlayerPrefs.SetFloat(CleEchelle, 1.3f);
                    PlayerPrefs.Save();
                    AccessibiliteT5.AppliquerEchelleInterface();
                    InjecterGuidage();
                    Phase = 25; Attendre(1.8);
                    break;
                case 25:
                    InjecterGuidage();
                    Capture("13-boussole-1335x748-echelle130");
                    Phase = 99; Attendre(1.0);
                    break;
                case 99:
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
            PlayerPrefs.SetFloat(CleEchelle, EchelleAvant);
            ReglagesAubelia.DefinirQueteSelectionneeGuidage(
                SelectionAvant);
            PlayerPrefs.Save();
            Log("prefs restaurees echelle=" + EchelleAvant
                + " boussole=" + BoussoleAvant
                + " selection='" + SelectionAvant + "'");
            RestaurerGameView();
            RetourAccueil = true;
            Log("BILAN QA guidage termine");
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
                }
            }
            catch (Exception e)
            {
                Log("GameView restauration echec " + e.Message);
            }
        }
    }
}
