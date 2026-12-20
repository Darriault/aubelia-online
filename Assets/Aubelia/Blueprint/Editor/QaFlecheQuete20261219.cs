// QA Play flèche de guidage sans boussole (Dave, 2026-12-19
// soir) : « enlève tout simplement la boussole et qu'on fait
// juste affiché une flèche quand on a une quête active ».
//
// Vérifie en Play T1VilleAbords, manipulations mémoire
// seulement (quêtes injectées dans QuestHud, sauvegarde
// protégée en lecture seule par le protocole externe) :
// 1. aucun élément boussole dans le HUD (bandeau title_bar,
//    rose icon_skills directe, pilule GuidageQuete, repère ▼,
//    cardinaux) ;
// 2. aucune quête -> pas de flèche ;
// 3. quête seulement disponible chez le donneur (!) -> pas
//    de flèche ;
// 4. quête active (objectif q02) -> flèche ◆ + libellé +
//    distance, contenue dans son cadre ;
// 5. quête prête à rendre -> flèche ? retour au donneur ;
// 6. menu ESC -> Interface : aucune option boussole, flèche
//    masquée pendant le menu, titre centré, aucun texte qui
//    dépasse ;
// 7. fenêtre réduite 1335×748 échelle 1,30 : flèche active
//    contenue.
// Trigger QaFlecheQuete.trigger à la racine, contenu "go"
// (lance) ou "retour" (rouvre l'accueil hors Play).
// PlayerPrefs échelle/sélection restaurés, GameView restaurée,
// Unity laissé hors Play sur T5Accueil, aucun trigger résiduel.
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
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.PortComplet.IntegrationT1;
using Aubelia.PortComplet.IntegrationT5;
using Aubelia.UI;

namespace Aubelia.Blueprint.Editor
{
    [InitializeOnLoad]
    public static class QaFlecheQuete20261219
    {
        const string CleEchelle =
            "Aubelia.Accessibilite.EchelleInterface";
        const string CleSelection =
            "Aubelia.Guidage.QueteSelectionnee";
        const string Trigger = "QaFlecheQuete.trigger";
        const double TimeoutGlobal = 300.0;
        const double TimeoutExterieur = 150.0;

        static bool Actif {
            get => SessionState.GetBool("QaFlecheActif", false);
            set => SessionState.SetBool("QaFlecheActif", value);
        }
        static int Phase {
            get => SessionState.GetInt("QaFlechePhase", 0);
            set => SessionState.SetInt("QaFlechePhase", value);
        }
        static string Dossier {
            get => SessionState.GetString("QaFlecheDossier", "");
            set => SessionState.SetString("QaFlecheDossier", value);
        }
        static double Prochain {
            get => SessionState.GetFloat("QaFlecheProchain", 0f);
            set => SessionState.SetFloat("QaFlecheProchain",
                (float)value);
        }
        static double Debut {
            get => SessionState.GetFloat("QaFlecheDebut", 0f);
            set => SessionState.SetFloat("QaFlecheDebut",
                (float)value);
        }
        static string CaptureAttente {
            get {
                string v = SessionState.GetString(
                    "QaFlecheCapture", "");
                return string.IsNullOrEmpty(v) ? null : v;
            }
            set => SessionState.SetString("QaFlecheCapture",
                value ?? "");
        }
        static double CaptureDeadline {
            get => SessionState.GetFloat("QaFlecheDeadline", 0f);
            set => SessionState.SetFloat("QaFlecheDeadline",
                (float)value);
        }
        static float EchelleAvant {
            get => SessionState.GetFloat("QaFlecheEchelleAvant", 1f);
            set => SessionState.SetFloat("QaFlecheEchelleAvant",
                value);
        }
        static string SelectionAvant {
            get => SessionState.GetString("QaFlecheSelectionAvant",
                                          "");
            set => SessionState.SetString("QaFlecheSelectionAvant",
                                          value);
        }
        static int GvIndexAvant {
            get => SessionState.GetInt("QaFlecheGvIndex", -1);
            set => SessionState.SetInt("QaFlecheGvIndex", value);
        }
        static bool GvMaxAvant {
            get => SessionState.GetBool("QaFlecheGvMax", false);
            set => SessionState.SetBool("QaFlecheGvMax", value);
        }
        static int GvCustomIndex {
            get => SessionState.GetInt("QaFlecheGvCustom", -1);
            set => SessionState.SetInt("QaFlecheGvCustom", value);
        }
        static bool RetourAccueil {
            get => SessionState.GetBool("QaFlecheRetour", false);
            set => SessionState.SetBool("QaFlecheRetour", value);
        }

        static double _prochaineVerification;
        static string Racine =>
            Directory.GetParent(Application.dataPath).FullName;

        static QaFlecheQuete20261219()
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
            string trigger = Path.Combine(Racine, Trigger);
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
            if (contenu != "go")
            {
                Debug.LogError("[QaFleche] Trigger contenu '"
                    + contenu + "' ignore (attendu go/retour).");
                return;
            }
            if (SceneManager.GetActiveScene().isDirty)
            {
                Debug.LogError("[QaFleche] Scene dirty, refus.");
                return;
            }
            Lancer();
        }

        static void Lancer()
        {
            if (Actif) return;
            Dossier = Path.Combine(Racine, "Captures",
                "qa-fleche-quete-" +
                DateTime.Now.ToString("yyyyMMdd-HHmmss",
                    CultureInfo.InvariantCulture));
            Directory.CreateDirectory(Dossier);
            EchelleAvant = PlayerPrefs.GetFloat(CleEchelle, 1f);
            SelectionAvant = PlayerPrefs.GetString(CleSelection, "");
            GvCustomIndex = -1;
            Phase = 0;
            Actif = true;
            Log("Debut QA fleche quete sans boussole dossier="
                + Dossier);
            Log("INFO prefs avant echelle=" + EchelleAvant
                + " selection='" + SelectionAvant + "'");
            PreparerGameView(1920, 1080, true);
            PlayerPrefs.SetFloat(CleEchelle, 1f);
            PlayerPrefs.Save();
            ReglagesAubelia.DefinirQueteSelectionneeGuidage(
                "q02_objets_deplaces");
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
            Debug.Log("[QaFleche] " + s);
        }

        static void Pass(string s) => Log("PASS " + s);
        static void Fail(string s) => Log("FAIL " + s);
        static void Warn(string s) => Log("WARN " + s);

        static void Attendre(double secondes) =>
            Prochain = EditorApplication.timeSinceStartup + secondes;

        // ---------- injections mémoire ----------

        static PnjT1 Boulangere() =>
            PnjT1.ParId("pnj_boulangere")
            ?? PnjT1.ParId("boulangere");

        static QuestHud Hud() =>
            UnityEngine.Object.FindFirstObjectByType<QuestHud>();

        static bool InjecterAucune()
        {
            var hud = Hud();
            if (hud == null) return false;
            hud.SetQuests(new TrackedQuest[0]);
            return true;
        }

        // Quête seulement disponible chez le donneur (! doré),
        // pas encore acceptée : aucune flèche attendue.
        static bool InjecterDisponible()
        {
            var hud = Hud();
            if (hud == null) return false;
            var q = new TrackedQuest(
                "Midi, et tout est à l'envers",
                "Acte I — Fontaine")
            {
                guidanceQuestId = "q02_objets_deplaces",
                guidanceTargetId = "pnj_boulangere",
                guidanceLabel = "La boulangère",
                guidanceIsGiver = true,
                guidanceReady = false,
                guidancePriority = 0,
            };
            q.objectives.Add(new QuestObjective(
                "Parler à La boulangère (Fontaine)", 0, 1));
            hud.SetQuests(new[] { q });
            var b = Boulangere();
            if (b != null)
                b.DefinirMarqueur(
                    EtatMarqueurQuete.DisponibleHistoire);
            return true;
        }

        // Quête active : objectif q02 en cours, flèche ◆.
        static bool InjecterActive()
        {
            var hud = Hud();
            if (hud == null) return false;
            ActiverObjetsQ02();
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
                guidanceReady = false,
                guidancePriority = 0,
            };
            q.objectives.Add(new QuestObjective(
                "Caisse de pains, tonneau de farine, " +
                "caisse de vaisselle (E)", 0, 3));
            hud.SetQuests(new[] { q });
            var b = Boulangere();
            if (b != null)
                b.DefinirMarqueur(EtatMarqueurQuete.EnCours);
            return true;
        }

        // Quête prête à rendre : flèche ? vers le donneur.
        static bool InjecterPrete()
        {
            var hud = Hud();
            if (hud == null) return false;
            var q = new TrackedQuest(
                "Midi, et tout est à l'envers",
                "Acte I — Fontaine")
            {
                guidanceQuestId = "q02_objets_deplaces",
                guidanceTargetId = "pnj_boulangere",
                guidanceLabel = "Retourner voir La boulangère",
                guidanceIsGiver = true,
                guidanceReady = true,
                guidancePriority = 0,
            };
            q.objectives.Add(new QuestObjective(
                "Caisse de pains, tonneau de farine, " +
                "caisse de vaisselle (E)", 3, 3));
            q.objectives.Add(new QuestObjective(
                "Retourner voir La boulangère (Fontaine)", 0, 1));
            hud.SetQuests(new[] { q });
            var b = Boulangere();
            if (b != null)
                b.DefinirMarqueur(EtatMarqueurQuete.PretARendre);
            return true;
        }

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
            }
            Log("INFO objets q02 actifs=" + n);
        }

        static void DeplacerJoueur(Vector3 cible, string quoi)
        {
            var joueur = UnityEngine.Object
                .FindFirstObjectByType<JoueurT1>();
            if (joueur == null)
            {
                Warn("joueur absent pour " + quoi);
                return;
            }
            var rb = joueur.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.position = cible;
                rb.linearVelocity = Vector3.zero;
            }
            joueur.transform.position = cible;
            Log("INFO joueur deplace " + quoi + " -> " + cible);
        }

        // ---------- audits ----------

        static GameObject Fleche() =>
            GameObject.Find("FlecheSuiviQuete");

        static string TexteFleche()
        {
            var f = Fleche();
            if (f == null) return "";
            foreach (var t in f.GetComponentsInChildren<Text>(true))
                if (t.text.Contains("·")) return t.text.Trim();
            return "";
        }

        static void AuditFleche(bool visibleAttendue, string cas,
                                string symboleAttendu = null)
        {
            var f = Fleche();
            if (f == null)
            {
                // GameObject.Find ne voit pas les inactifs :
                // absent = masquee (ou jamais construite, le
                // cas visible le dira).
                if (!visibleAttendue)
                    Pass("fleche masquee " + cas);
                else
                    Fail("fleche absente/inactive alors que "
                         + "visible attendue " + cas);
                return;
            }
            bool visible = f.activeInHierarchy;
            string texte = TexteFleche();
            Log("INFO fleche " + cas + " visible=" + visible
                + " texte='" + texte + "'");
            if (visible != visibleAttendue)
            {
                Fail("fleche visible=" + visible + " attendu="
                     + visibleAttendue + " " + cas);
                return;
            }
            Pass("fleche " + (visible ? "visible" : "masquee")
                 + " " + cas);
            if (!visible) return;
            if (symboleAttendu != null
                && !texte.StartsWith(symboleAttendu))
                Fail("fleche symbole attendu '" + symboleAttendu
                     + "' texte='" + texte + "' " + cas);
            else if (symboleAttendu != null)
                Pass("fleche symbole '" + symboleAttendu + "' "
                     + cas);
            if (!texte.Contains(" m"))
                Fail("fleche distance absente texte='" + texte
                     + "' " + cas);
            // Contenu dans le cadre : texte best-fit borne,
            // cadre dans l'ecran, haut-centre.
            var rt = f.GetComponent<RectTransform>();
            var coins = new Vector3[4];
            rt.GetWorldCorners(coins);
            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var c in coins)
            {
                minX = Mathf.Min(minX, c.x);
                maxX = Mathf.Max(maxX, c.x);
                minY = Mathf.Min(minY, c.y);
                maxY = Mathf.Max(maxY, c.y);
            }
            float centreX = (minX + maxX) * 0.5f;
            Log("INFO fleche boite=[" + minX.ToString("0") + ","
                + minY.ToString("0") + "]-[" + maxX.ToString("0")
                + "," + maxY.ToString("0") + "] ecran="
                + Screen.width + "x" + Screen.height);
            if (minX < -2f || minY < -2f
                || maxX > Screen.width + 2f
                || maxY > Screen.height + 2f)
                Fail("fleche hors ecran " + cas);
            else Pass("fleche dans l'ecran " + cas);
            if (Mathf.Abs(centreX - Screen.width * 0.5f) > 40f)
                Fail("fleche pas haut-centre centreX="
                     + centreX.ToString("0") + " " + cas);
            else Pass("fleche haut-centre " + cas);
            foreach (var t in f.GetComponentsInChildren<Text>(true))
            {
                if (string.IsNullOrWhiteSpace(t.text)) continue;
                var trt = t.rectTransform;
                bool depasse = t.horizontalOverflow
                        == HorizontalWrapMode.Overflow
                    ? t.preferredWidth > trt.rect.width + 2f
                    : t.preferredHeight > trt.rect.height + 2f;
                if (depasse && !t.resizeTextForBestFit)
                    Fail("texte fleche depasse '" + t.text.Trim()
                         + "' " + cas);
            }
        }

        // Aucun element boussole dans le canvas HUD combat :
        // enfants directs Hud_title_bar (bandeau), Hud_icon_skills
        // (rose ; l'icone Carte bas-gauche est plus profonde),
        // pilule GuidageQuete, repere ▼, cardinaux N/NE/E/...
        static void AuditSansBoussole(string contexte)
        {
            var canvas = GameObject.Find("AubeliaHudT1Canvas");
            if (canvas == null)
            {
                Fail("canvas HUD combat introuvable " + contexte);
                return;
            }
            int trouves = 0;
            foreach (Transform enfant in canvas.transform)
            {
                if (enfant.name == "Hud_title_bar"
                    || enfant.name == "Hud_icon_skills"
                    || enfant.name == "GuidageQuete")
                {
                    trouves++;
                    Fail("element boussole present: " + enfant.name
                         + " " + contexte);
                }
            }
            string[] cardinaux =
                { "N", "NE", "E", "SE", "S", "SO", "O", "NO", "▼" };
            foreach (var t in canvas
                         .GetComponentsInChildren<Text>(true))
            {
                string texte = t.text.Trim();
                foreach (string c in cardinaux)
                    if (texte == c)
                    {
                        trouves++;
                        Fail("texte boussole present: '" + texte
                             + "' objet=" + t.gameObject.name
                             + " " + contexte);
                    }
                if (texte.Contains("Boussole")
                    || texte.Contains("boussole"))
                {
                    trouves++;
                    Fail("mention boussole HUD: '" + texte + "' "
                         + contexte);
                }
            }
            if (trouves == 0)
                Pass("aucune boussole dans le HUD " + contexte);
        }

        static List<Button> BoutonsVisibles()
        {
            var liste = new List<Button>();
            foreach (var b in UnityEngine.Object
                         .FindObjectsByType<Button>(
                             FindObjectsSortMode.None))
                if (b.gameObject.activeInHierarchy)
                    liste.Add(b);
            return liste;
        }

        static string TexteBouton(Button b)
        {
            var t = b.GetComponentInChildren<Text>(true);
            return t != null ? t.text.Trim() : "";
        }

        static Button TrouverExact(string texte)
        {
            Button meilleur = null;
            float largeur = -1f;
            foreach (var b in BoutonsVisibles())
            {
                if (TexteBouton(b) != texte) continue;
                var rt = b.GetComponent<RectTransform>();
                float w = rt != null ? rt.rect.width : 0f;
                if (w > largeur) { largeur = w; meilleur = b; }
            }
            return meilleur;
        }

        static bool CliquerExact(string texte)
        {
            var b = TrouverExact(texte);
            if (b == null)
            {
                Fail("bouton introuvable: '" + texte + "'");
                return false;
            }
            if (texte.Contains("Quitter")
                || texte.Contains("Sélection"))
            {
                Fail("clic refuse (interdit QA): '" + texte + "'");
                return false;
            }
            b.onClick.Invoke();
            Log("clic '" + texte + "'");
            return true;
        }

        // Page Interface : aucune option boussole, titre centre,
        // aucun texte qui depasse son cadre.
        static void AuditPageInterface()
        {
            int mentions = 0;
            foreach (var t in UnityEngine.Object
                         .FindObjectsByType<Text>(
                             FindObjectsSortMode.None))
            {
                if (!t.gameObject.activeInHierarchy) continue;
                var canvas = t.GetComponentInParent<Canvas>();
                if (canvas == null || canvas.renderMode
                    == RenderMode.WorldSpace) continue;
                if (t.text.Contains("Boussole")
                    || t.text.Contains("boussole"))
                {
                    mentions++;
                    Fail("option boussole encore visible: '"
                         + t.text.Trim() + "'");
                }
            }
            if (mentions == 0)
                Pass("aucune option boussole page Interface");
            try
            {
                Canvas.ForceUpdateCanvases();
                int suspects = 0;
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
                    if (t.gameObject.name == "TitreFenetre"
                        && rt.parent is RectTransform parentRt)
                    {
                        var ct = new Vector3[4];
                        var cp = new Vector3[4];
                        rt.GetWorldCorners(ct);
                        parentRt.GetWorldCorners(cp);
                        float ecart = (ct[0].x + ct[2].x) * 0.5f
                                      - (cp[0].x + cp[2].x) * 0.5f;
                        if (t.alignment != TextAnchor.MiddleCenter
                            || Mathf.Abs(ecart) > 3f)
                        {
                            suspects++;
                            Fail("titre non centre page Interface '"
                                 + t.text.Trim() + "' ecart="
                                 + ecart.ToString("0"));
                        }
                        else Pass("titre centre page Interface '"
                                  + t.text.Trim() + "'");
                    }
                    bool depasse = t.horizontalOverflow
                            == HorizontalWrapMode.Overflow
                        ? t.preferredWidth > w + 2f
                        : t.preferredHeight > h + 2f;
                    if (depasse && !t.resizeTextForBestFit)
                    {
                        suspects++;
                        if (suspects <= 20)
                            Fail("texte depasse page Interface '"
                                 + t.text.Trim().Replace("\n", " / ")
                                 + "'");
                    }
                }
                if (suspects == 0)
                    Pass("aucun depassement texte page Interface");
            }
            catch (Exception e)
            {
                Warn("audit page Interface echec: " + e.Message);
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
                        Log("INFO capture ok " + CaptureAttente
                            + " octets=" + info.Length);
                        CaptureAttente = null;
                        return true;
                    }
                }
            }
            catch { }
            if (EditorApplication.timeSinceStartup
                > CaptureDeadline)
            {
                Fail("capture absente/incomplete present="
                     + File.Exists(chemin) + " " + CaptureAttente);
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
            double ecoule =
                EditorApplication.timeSinceStartup - Debut;
            if (ecoule > TimeoutGlobal && Phase != 99)
            {
                Fail("timeout global " + TimeoutGlobal
                     + " s phase=" + Phase);
                Phase = 99; Attendre(0.5);
                return;
            }
            try { Etape(ecoule); }
            catch (Exception e)
            {
                Fail("exception phase=" + Phase + " " + e);
                Phase = 99; Attendre(0.5);
            }
        }

        static void Etape(double ecoule)
        {
            switch (Phase)
            {
                case 0: // exterieur ville (sortie si interieur)
                {
                    string scene = SceneManager
                        .GetActiveScene().name;
                    var b = Boulangere();
                    bool interieur = scene.StartsWith("Interieur");
                    if (interieur)
                    {
                        if (ecoule > TimeoutExterieur)
                        {
                            Fail("exterieur non atteint apres "
                                 + TimeoutExterieur + " s scene="
                                 + scene);
                            Phase = 99; Attendre(0.5);
                            break;
                        }
                        bool ok = Aubelia.PortComplet
                            .IntegrationArt
                            .PortailsInterieursArt
                            .DemanderChargement(
                                "ville", "spawn_devant_mairie");
                        Log("INFO sauvegarde interieur (" + scene
                            + ") -> sortie ville memoire ok=" + ok);
                        Attendre(ok ? 9 : 3);
                        break;
                    }
                    if (b == null)
                    {
                        if (ecoule > TimeoutExterieur)
                        {
                            Fail("boulangere absente scene=" + scene
                                 + " apres " + TimeoutExterieur
                                 + " s");
                            Phase = 99; Attendre(0.5);
                        }
                        else Attendre(1);
                        break;
                    }
                    Pass("exterieur ville scene=" + scene
                         + " boulangere a " + b.transform.position);
                    DeplacerJoueur(
                        b.transform.position
                        + new Vector3(0f, 1f, -8f),
                        "place pres boulangere");
                    InjecterAucune();
                    Phase = 1; Attendre(2.5);
                    break;
                }
                case 1: // aucune quete : pas de fleche, pas de boussole
                    InjecterAucune();
                    Phase = 2; Attendre(1.2);
                    break;
                case 2:
                    AuditSansBoussole("aucune quete");
                    AuditFleche(false, "aucune quete");
                    Capture("01-sans-boussole-aucune-quete");
                    Phase = 3; Attendre(1.0);
                    break;
                case 3: // disponible seulement (!) : pas de fleche
                    InjecterDisponible();
                    Phase = 4; Attendre(1.5);
                    break;
                case 4:
                    InjecterDisponible();
                    Phase = 5; Attendre(0.8);
                    break;
                case 5:
                    AuditSansBoussole("quete disponible");
                    AuditFleche(false,
                        "quete disponible seulement (! donneur)");
                    Capture("02-sans-fleche-quete-disponible");
                    Phase = 6; Attendre(1.0);
                    break;
                case 6: // active objectif : fleche ◆
                    InjecterActive();
                    Phase = 7; Attendre(1.5);
                    break;
                case 7:
                    InjecterActive();
                    Phase = 8; Attendre(0.8);
                    break;
                case 8:
                    AuditSansBoussole("quete active");
                    AuditFleche(true, "quete active objectif", "◆");
                    Capture("03-fleche-quete-active");
                    Phase = 9; Attendre(1.0);
                    break;
                case 9: // prete a rendre : fleche ?
                    InjecterPrete();
                    Phase = 10; Attendre(1.5);
                    break;
                case 10:
                    InjecterPrete();
                    Phase = 11; Attendre(0.8);
                    break;
                case 11:
                    AuditFleche(true, "quete prete a rendre", "?");
                    Capture("04-fleche-retour-donneur");
                    Phase = 12; Attendre(1.0);
                    break;
                case 12: // menu ESC -> Interface, fleche masquee
                    InjecterActive();
                    if (!OuvertureFenetresAubelia.Parametres())
                        Fail("menu parametres impossible a ouvrir");
                    Phase = 13; Attendre(1.2);
                    break;
                case 13:
                    AuditFleche(false, "menu ESC ouvert");
                    Capture("05-menu-esc-sans-boussole");
                    Phase = 131; Attendre(1.0);
                    break;
                case 131:
                    if (!CliquerExact("Interface"))
                        Warn("page Interface non ouverte");
                    Phase = 14; Attendre(1.4);
                    break;
                case 14:
                    AuditPageInterface();
                    AuditFleche(false, "page Interface ouverte");
                    Capture("06-page-interface-sans-boussole");
                    Phase = 15; Attendre(0.8);
                    break;
                case 15:
                {
                    var retour = TrouverExact("Retour")
                                 ?? TrouverExact("Retour au menu");
                    if (retour != null)
                    {
                        retour.onClick.Invoke();
                        Pass("retour page Interface -> menu");
                    }
                    else Warn("bouton Retour page Interface absent");
                    Phase = 16; Attendre(1.2);
                    break;
                }
                case 16:
                {
                    var retourJeu = TrouverExact("Retour au jeu");
                    if (retourJeu != null)
                    {
                        retourJeu.onClick.Invoke();
                        Pass("clic Retour au jeu");
                    }
                    else
                    {
                        var complet = UnityEngine.Object
                            .FindFirstObjectByType<
                                FenetreParametresCreditsT5>();
                        if (complet != null) complet.Fermer();
                        Warn("Retour au jeu absent, menu ferme QA");
                    }
                    Phase = 17; Attendre(1.2);
                    break;
                }
                case 17: // fenetre reduite 1,30, fleche active
                    PreparerGameView(1335, 748, false);
                    PlayerPrefs.SetFloat(CleEchelle, 1.3f);
                    PlayerPrefs.Save();
                    AccessibiliteT5.AppliquerEchelleInterface();
                    InjecterActive();
                    Phase = 18; Attendre(1.8);
                    break;
                case 18:
                    InjecterActive();
                    Phase = 19; Attendre(0.8);
                    break;
                case 19:
                    AuditSansBoussole("1335x748 echelle 1.30");
                    AuditFleche(true,
                        "quete active 1335x748 echelle 1.30", "◆");
                    Capture("07-fleche-active-1335x748-echelle130");
                    Phase = 99; Attendre(1.0);
                    break;
                case 99:
                    Terminer();
                    break;
                default:
                    Fail("phase inconnue " + Phase);
                    Phase = 99; Attendre(0.5);
                    break;
            }
        }

        static void Terminer()
        {
            EditorApplication.update -= Tick;
            Actif = false;
            int pass = 0, fail = 0, warn = 0, captures = 0;
            try
            {
                string journal = Path.Combine(Dossier,
                                              "journal.txt");
                if (File.Exists(journal))
                    foreach (string ligne in
                             File.ReadAllLines(journal))
                    {
                        if (ligne.Contains(" PASS ")) pass++;
                        else if (ligne.Contains(" FAIL ")) fail++;
                        else if (ligne.Contains(" WARN ")) warn++;
                    }
                captures = Directory.GetFiles(Dossier, "*.png")
                    .Length;
            }
            catch { }
            Log("BILAN QA fleche quete sans boussole PASS=" + pass
                + " FAIL=" + fail + " WARN=" + warn
                + " captures=" + captures
                + " dossier=" + Dossier);
            if (EditorApplication.isPlaying)
                EditorApplication.isPlaying = false;
            PlayerPrefs.SetFloat(CleEchelle, EchelleAvant);
            ReglagesAubelia.DefinirQueteSelectionneeGuidage(
                SelectionAvant);
            PlayerPrefs.Save();
            Log("INFO prefs restaurees echelle=" + EchelleAvant
                + " selection='" + SelectionAvant + "'");
            RestaurerGameView();
            RetourAccueil = true;
            Log("BILAN QA termine, Unity hors Play, retour "
                + "accueil demande, aucun trigger residuel");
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
                Log("INFO GameView " + textes[index]);
            }
            catch (Exception e)
            {
                Warn("GameView echec " + e.Message);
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
                Warn("GameView restauration echec " + e.Message);
            }
        }
    }
}
