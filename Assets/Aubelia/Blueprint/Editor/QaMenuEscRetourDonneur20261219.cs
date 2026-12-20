// QA Play menu ESC WoW vertical + retour donneur ? dore +
// camera basse MMORPG normale (Dave, 2026-12-19 soir).
//
// Perimetre : fichier QA editor SEULEMENT. Ne modifie ni le
// menu, ni les quetes, ni la camera. Decouverte par texte des
// boutons (le menu vertical peut etre livre par un autre lot) :
// chaque entree attendue absente est journalisee FAIL precise,
// les captures montrent l'etat reel (ancien menu une page
// compris). Jamais de clic Quitter / Selection de personnage.
//
// Trigger QaMenuEscRetourDonneur.trigger a la racine du projet,
// contenu "go" (lance) ou "retour" (rouvre l'accueil hors Play).
// Play T1VilleAbords, sortie ville si sauvegarde en interieur,
// manipulations memoire seulement (quete prete injectee dans
// QuestHud + marqueur PNJ), sauvegarde protegee en lecture
// seule par le protocole externe (MD5 avant/apres cote PC),
// PlayerPrefs (echelle/boussole/selection) restaures a la fin,
// Unity laisse hors Play sur T5Accueil, aucun trigger residuel
// (consomme au lancement). Robuste Unity non focalise :
// Application.runInBackground + depassement pause + timeout
// global 300 s (patron QaGuidageQuetes20261219 /
// QaPerformancePlay). Captures noms uniques horodates.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.PortComplet.IntegrationT5;
using Aubelia.UI;

namespace Aubelia.Blueprint.Editor
{
    [InitializeOnLoad]
    public static class QaMenuEscRetourDonneur20261219
    {
        const string CleEchelle =
            "Aubelia.Accessibilite.EchelleInterface";
        const string CleBoussole = "Aubelia.Reglages.BoussoleActive";
        const string CleSelection =
            "Aubelia.Guidage.QueteSelectionnee";
        const string Trigger = "QaMenuEscRetourDonneur.trigger";
        const double TimeoutGlobal = 300.0;
        const double TimeoutExterieur = 150.0;

        static bool Actif {
            get => SessionState.GetBool("QaMenuEscActif", false);
            set => SessionState.SetBool("QaMenuEscActif", value);
        }
        static int Phase {
            get => SessionState.GetInt("QaMenuEscPhase", 0);
            set => SessionState.SetInt("QaMenuEscPhase", value);
        }
        static string Dossier {
            get => SessionState.GetString("QaMenuEscDossier", "");
            set => SessionState.SetString("QaMenuEscDossier", value);
        }
        static double Prochain {
            get => SessionState.GetFloat("QaMenuEscProchain", 0f);
            set => SessionState.SetFloat("QaMenuEscProchain",
                (float)value);
        }
        static double Debut {
            get => SessionState.GetFloat("QaMenuEscDebut", 0f);
            set => SessionState.SetFloat("QaMenuEscDebut",
                (float)value);
        }
        static string CaptureAttente {
            get {
                string v = SessionState.GetString(
                    "QaMenuEscCapture", "");
                return string.IsNullOrEmpty(v) ? null : v;
            }
            set => SessionState.SetString("QaMenuEscCapture",
                value ?? "");
        }
        static double CaptureDeadline {
            get => SessionState.GetFloat("QaMenuEscDeadline", 0f);
            set => SessionState.SetFloat("QaMenuEscDeadline",
                (float)value);
        }
        static float EchelleAvant {
            get => SessionState.GetFloat("QaMenuEscEchelleAvant", 1f);
            set => SessionState.SetFloat("QaMenuEscEchelleAvant",
                value);
        }
        static bool BoussoleAvant {
            get => SessionState.GetBool("QaMenuEscBoussoleAvant", true);
            set => SessionState.SetBool("QaMenuEscBoussoleAvant",
                value);
        }
        static string SelectionAvant {
            get => SessionState.GetString("QaMenuEscSelectionAvant",
                                          "");
            set => SessionState.SetString("QaMenuEscSelectionAvant",
                                          value);
        }
        static int GvIndexAvant {
            get => SessionState.GetInt("QaMenuEscGvIndex", -1);
            set => SessionState.SetInt("QaMenuEscGvIndex", value);
        }
        static bool GvMaxAvant {
            get => SessionState.GetBool("QaMenuEscGvMax", false);
            set => SessionState.SetBool("QaMenuEscGvMax", value);
        }
        static int GvCustomIndex {
            get => SessionState.GetInt("QaMenuEscGvCustom", -1);
            set => SessionState.SetInt("QaMenuEscGvCustom", value);
        }
        static bool RetourAccueil {
            get => SessionState.GetBool("QaMenuEscRetour", false);
            set => SessionState.SetBool("QaMenuEscRetour", value);
        }
        static bool SortieDemandee {
            get => SessionState.GetBool("QaMenuEscSortie", false);
            set => SessionState.SetBool("QaMenuEscSortie", value);
        }

        static double _prochaineVerification;
        static string Racine =>
            Directory.GetParent(Application.dataPath).FullName;

        static QaMenuEscRetourDonneur20261219()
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
                Debug.LogError("[QaMenuEsc] Trigger contenu '"
                    + contenu + "' ignore (attendu go/retour).");
                return;
            }
            if (SceneManager.GetActiveScene().isDirty)
            {
                Debug.LogError("[QaMenuEsc] Scene dirty, refus.");
                return;
            }
            Lancer();
        }

        static void Lancer()
        {
            if (Actif) return;
            Dossier = Path.Combine(Racine, "Captures",
                "qa-menu-esc-retour-donneur-" +
                DateTime.Now.ToString("yyyyMMdd-HHmmss",
                    CultureInfo.InvariantCulture));
            Directory.CreateDirectory(Dossier);
            EchelleAvant = PlayerPrefs.GetFloat(CleEchelle, 1f);
            BoussoleAvant = PlayerPrefs.GetInt(CleBoussole, 1) != 0;
            SelectionAvant = PlayerPrefs.GetString(CleSelection, "");
            GvCustomIndex = -1;
            SortieDemandee = false;
            Phase = 0;
            Actif = true;
            Log("Debut QA menu ESC vertical + retour donneur "
                + "dossier=" + Dossier);
            Log("INFO prefs avant echelle=" + EchelleAvant
                + " boussole=" + BoussoleAvant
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
            Debug.Log("[QaMenuEsc] " + s);
        }

        static void Pass(string s) => Log("PASS " + s);
        static void Fail(string s) => Log("FAIL " + s);
        static void Warn(string s) => Log("WARN " + s);

        static void Attendre(double secondes) =>
            Prochain = EditorApplication.timeSinceStartup + secondes;

        // ---------- decouverte boutons / textes ----------

        static string TexteBouton(Button b)
        {
            var t = b.GetComponentInChildren<Text>(true);
            return t != null ? t.text.Trim() : "";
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

        // Doublons de libelle (menu ESC vs barre bas-gauche
        // Personnage/Quetes/Inventaire/Carte) : preferer le
        // bouton le plus large, l'entree pleine largeur du
        // menu vertical (audit 2026-12-19 : le premier trouve
        // etait l'icone bas-gauche, faux FAIL alignement).
        static Button PlusLarge(List<Button> candidats)
        {
            Button meilleur = null;
            float largeur = -1f;
            foreach (var b in candidats)
            {
                var rt = b.GetComponent<RectTransform>();
                float w = rt != null ? BoiteEcran(rt).width : 0f;
                if (w > largeur) { largeur = w; meilleur = b; }
            }
            return meilleur;
        }

        static Button TrouverExact(string texte)
        {
            var candidats = new List<Button>();
            foreach (var b in BoutonsVisibles())
                if (TexteBouton(b) == texte) candidats.Add(b);
            return PlusLarge(candidats);
        }

        static Button TrouverContient(string morceau,
                                      string exclure = null)
        {
            var candidats = new List<Button>();
            foreach (var b in BoutonsVisibles())
            {
                string t = TexteBouton(b);
                if (!t.Contains(morceau)) continue;
                if (exclure != null && t.Contains(exclure)) continue;
                candidats.Add(b);
            }
            return PlusLarge(candidats);
        }

        // Garde-fou dur : la QA ne clique JAMAIS Quitter ni
        // Selection de personnage (sortie de Play / changement
        // de scene), seulement leur presence est auditee.
        static bool ClicInterdit(string texte) =>
            texte.Contains("Quitter")
            || texte.Contains("Sélection de personnage")
            || texte.Contains("Selection de personnage");

        static bool Cliquer(Button b, string quoi)
        {
            if (b == null)
            {
                Fail("bouton introuvable: " + quoi);
                return false;
            }
            string t = TexteBouton(b);
            if (ClicInterdit(t))
            {
                Fail("clic refuse (interdit QA): '" + t + "'");
                return false;
            }
            if (!b.interactable)
            {
                Fail("bouton non interactable: '" + t + "'");
                return false;
            }
            b.onClick.Invoke();
            Log("clic '" + t + "' (" + quoi + ")");
            return true;
        }

        static bool CliquerExact(string texte) =>
            Cliquer(TrouverExact(texte), "exact '" + texte + "'");

        static void InventaireBoutons(string contexte)
        {
            var textes = new List<string>();
            foreach (var b in BoutonsVisibles())
            {
                string t = TexteBouton(b);
                if (t.Length > 0) textes.Add(t);
            }
            textes.Sort();
            Log("INFO boutons visibles " + contexte + " ("
                + textes.Count + "): "
                + string.Join(" | ", textes));
        }

        static Rect BoiteEcran(RectTransform rt)
        {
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
            return Rect.MinMaxRect(minX, minY, maxX, maxY);
        }

        // Menu vertical WoW : entrees attendues presentes,
        // centres X alignes, Y distincts decroissants dans
        // l'ordre WoW, aucun chevauchement, dans l'ecran.
        static void AuditMenuVertical()
        {
            string[] attendues =
            {
                "Options", "Interface", "Touches",
                "Personnage", "Quêtes", "Inventaire",
                "Sélection de personnage", "Quitter",
                "Retour au jeu",
            };
            var boites = new List<KeyValuePair<string, Rect>>();
            foreach (string nom in attendues)
            {
                var b = TrouverExact(nom)
                        ?? (nom == "Touches"
                            ? TrouverContient("Touches")
                            : nom == "Quêtes"
                                ? TrouverContient("Quête")
                                : nom == "Quitter"
                                    ? TrouverContient("Quitter")
                                    : null);
                if (b == null)
                {
                    Fail("menu ESC entree absente: '" + nom + "'");
                    continue;
                }
                Pass("menu ESC entree presente: '" + nom
                     + "' interactable=" + b.interactable);
                var rt = b.GetComponent<RectTransform>();
                if (rt != null)
                    boites.Add(new KeyValuePair<string, Rect>(
                        nom, BoiteEcran(rt)));
            }
            if (boites.Count < 3)
            {
                Fail("menu ESC vertical non prouvable: seulement "
                     + boites.Count + " entrees localisees");
                return;
            }
            float centreRef = boites[0].Value.center.x;
            bool aligne = true, ordre = true, ecran = true;
            for (int i = 0; i < boites.Count; i++)
            {
                var r = boites[i].Value;
                if (Mathf.Abs(r.center.x - centreRef) > 24f)
                    aligne = false;
                if (r.xMin < -2f || r.yMin < -2f
                    || r.xMax > Screen.width + 2f
                    || r.yMax > Screen.height + 2f)
                    ecran = false;
                if (i > 0 && r.center.y
                    >= boites[i - 1].Value.center.y - 4f)
                    ordre = false;
                Log("INFO entree '" + boites[i].Key + "' boite=["
                    + r.xMin.ToString("0") + "," + r.yMin.ToString("0")
                    + "]-[" + r.xMax.ToString("0") + ","
                    + r.yMax.ToString("0") + "] centreY="
                    + r.center.y.ToString("0"));
            }
            if (aligne) Pass("menu ESC centres X alignes (vertical)");
            else Fail("menu ESC centres X non alignes (pas vertical?)");
            if (ordre) Pass("menu ESC ordre vertical decroissant");
            else Fail("menu ESC ordre vertical non respecte");
            if (ecran) Pass("menu ESC entrees dans l'ecran");
            else Fail("menu ESC entree hors ecran");
            bool chevauche = false;
            for (int i = 0; i < boites.Count; i++)
                for (int j = i + 1; j < boites.Count; j++)
                    if (boites[i].Value.Overlaps(boites[j].Value))
                    {
                        chevauche = true;
                        Fail("menu ESC chevauchement '" + boites[i].Key
                             + "' / '" + boites[j].Key + "'");
                    }
            if (!chevauche)
                Pass("menu ESC aucun chevauchement entre entrees");
        }

        // Audit compact (patron QaInterfacePlay) : texte qui
        // depasse son rect, rects hors ecran, titres centres.
        static void AuditTextes(string contexte)
        {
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
                            Fail("titre non centre " + contexte
                                 + " '" + t.text.Trim()
                                 + "' ecart=" + ecart.ToString("0")
                                 + " align=" + t.alignment);
                        }
                        else Pass("titre centre " + contexte
                                  + " '" + t.text.Trim() + "'");
                    }
                    bool uneLigne = t.horizontalOverflow
                        == HorizontalWrapMode.Overflow;
                    bool depasse = uneLigne
                        ? t.preferredWidth > w + 2f
                        : t.preferredHeight > h + 2f;
                    if (depasse && !t.resizeTextForBestFit)
                    {
                        suspects++;
                        if (suspects <= 30)
                            Fail("texte depasse " + contexte + " '"
                                 + t.text.Trim().Replace("\n", " / ")
                                 + "' rect=" + w.ToString("0") + "x"
                                 + h.ToString("0") + " pref="
                                 + t.preferredWidth.ToString("0")
                                 + "x"
                                 + t.preferredHeight.ToString("0"));
                    }
                }
                Log("INFO audit textes " + contexte + " ecran="
                    + Screen.width + "x" + Screen.height
                    + " echelle="
                    + AccessibiliteT5.EchelleInterface
                        .ToString("0.00", CultureInfo.InvariantCulture)
                    + " suspects=" + suspects);
                if (suspects == 0)
                    Pass("aucun depassement texte " + contexte);
            }
            catch (Exception e)
            {
                Warn("audit textes echec " + contexte + ": "
                     + e.Message);
            }
        }

        // Aucun autre choix camera dans les menus (Dave) :
        // ni Top-Down/Iso/Intermediaire, ni F1/F3.
        static void AuditChoixCamera(string contexte)
        {
            string[] interdits =
            {
                "Top-Down", "Top Down", "Isométrique",
                "Isometrique", "Intermédiaire", "Intermediaire",
                "F1", "F3",
            };
            int trouves = 0;
            foreach (var t in UnityEngine.Object
                         .FindObjectsByType<Text>(
                             FindObjectsSortMode.None))
            {
                if (!t.gameObject.activeInHierarchy) continue;
                var canvas = t.GetComponentInParent<Canvas>();
                if (canvas == null || canvas.renderMode
                    == RenderMode.WorldSpace) continue;
                foreach (string mot in interdits)
                    if (t.text.Contains(mot))
                    {
                        trouves++;
                        Fail("choix camera interdit visible "
                             + contexte + ": '" + t.text.Trim()
                             + "' contient '" + mot + "'");
                    }
            }
            if (trouves == 0)
                Pass("aucun choix camera autre que MMORPG normale "
                     + contexte);
            var normale = TrouverContient("MMORPG normale");
            if (normale != null)
                Pass("camera 'MMORPG normale' affichee " + contexte);
            else
                Warn("libelle 'MMORPG normale' absent " + contexte
                     + " (page sans section camera possible)");
        }

        // ---------- camera basse ----------

        static void AuditCamera()
        {
            Log("INFO scene=" + SceneManager.GetActiveScene().name
                + " CameraParDefaut=" + ReglagesAubelia.CameraParDefaut
                + " PresetCamera=" + ReglagesAubelia.PresetCamera
                + " CameraBasse=" + ReglagesAubelia.CameraBasse
                + " EstTopDown=" + ReglagesAubelia.EstTopDown);
            if (ReglagesAubelia.CameraParDefaut
                    == ReglagesAubelia.CameraBasse
                && ReglagesAubelia.PresetCamera
                    == ReglagesAubelia.CameraBasse
                && !ReglagesAubelia.EstTopDown)
                Pass("preset camera = basse MMORPG normale seulement");
            else
                Fail("preset camera pas basse seulement");
            var rig = UnityEngine.Object
                .FindFirstObjectByType<CameraRig>();
            if (rig == null)
            {
                Fail("CameraRig introuvable en exterieur");
                return;
            }
            var cam = Camera.main;
            float pitchEff = cam != null
                ? cam.transform.eulerAngles.x : -1f;
            if (pitchEff > 180f) pitchEff -= 360f;
            Log("INFO CameraRig pitchDeg="
                + rig.pitchDeg.ToString("0.0",
                    CultureInfo.InvariantCulture)
                + " distance=" + rig.distance.ToString("0.0",
                    CultureInfo.InvariantCulture)
                + " degagementPitch="
                + rig.DegagementPitchDeg.ToString("0.0",
                    CultureInfo.InvariantCulture)
                + " cadrageInterieur=" + rig.cadrageInterieur
                + " cadrageDonjon=" + rig.cadrageDonjon
                + " camera pitchEffectif="
                + pitchEff.ToString("0.0",
                    CultureInfo.InvariantCulture)
                + " fov=" + (cam != null
                    ? cam.fieldOfView.ToString("0",
                        CultureInfo.InvariantCulture) : "absente")
                + " pos=" + (cam != null
                    ? cam.transform.position.ToString() : "absente"));
            // Basse = pitch preset ~29 deg ; top-down ~50-51.
            if (rig.pitchDeg >= 20f && rig.pitchDeg <= 38f)
                Pass("pitch preset bas (" + rig.pitchDeg.ToString("0")
                     + " deg, pas top-down ~51)");
            else
                Fail("pitch preset pas bas: "
                     + rig.pitchDeg.ToString("0.0",
                         CultureInfo.InvariantCulture));
            if (pitchEff > 42f)
                Warn("pitch effectif eleve au moment capture ("
                     + pitchEff.ToString("0")
                     + " deg, degagement obstacle possible) : "
                     + "juger sur capture place degagee");
            else if (pitchEff >= 0f)
                Pass("pitch effectif bas en exterieur ("
                     + pitchEff.ToString("0") + " deg)");
        }

        // ---------- retour donneur memoire ----------

        static PnjT1 Donneur(out string id, out string nom)
        {
            var b = PnjT1.ParId("pnj_boulangere")
                    ?? PnjT1.ParId("boulangere");
            if (b != null)
            {
                id = "pnj_boulangere"; nom = "La boulangère";
                return b;
            }
            var a = PnjT1.ParId("pnj_aubergiste")
                    ?? PnjT1.ParId("aubergiste");
            id = "pnj_aubergiste"; nom = "L'aubergiste";
            return a;
        }

        // Quete prete injectee en MEMOIRE seulement : objectifs
        // remplis + objectif retour donneur + guidage donneur.
        // Ne prouve pas la remise reelle (dialogue/recompense),
        // prouve signe ? dore + tracker retour + guidage.
        static bool InjecterRetourDonneur()
        {
            var hud = UnityEngine.Object
                .FindFirstObjectByType<QuestHud>();
            if (hud == null) return false;
            var donneur = Donneur(out string id, out string nom);
            var q = new TrackedQuest(
                "Midi, et tout est à l'envers",
                "Acte I — Fontaine")
            {
                guidanceQuestId = "q02_objets_deplaces",
                guidanceTargetId = id,
                guidanceLabel = nom,
                guidanceIsGiver = true,
                guidancePriority = 0,
            };
            q.objectives.Add(new QuestObjective(
                "Caisse de pains, tonneau de farine, "
                + "caisse de vaisselle (E)", 3, 3));
            q.objectives.Add(new QuestObjective(
                "Retourner voir " + nom + " (Fontaine)", 0, 1));
            hud.SetQuests(new[] { q });
            if (donneur != null)
                donneur.DefinirMarqueur(
                    EtatMarqueurQuete.PretARendre);
            return true;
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

        static void ToucheEchapVirtuelle(bool appuyee)
        {
            try
            {
                var clavier = InputSystem.AddDevice<Keyboard>();
                InputSystem.QueueStateEvent(clavier, appuyee
                    ? new KeyboardState(Key.Escape)
                    : new KeyboardState());
                Log("INFO touche Echap virtuelle "
                    + (appuyee ? "appuyee" : "relachee"));
            }
            catch (Exception e)
            {
                Warn("Echap virtuel echec: " + e.Message);
            }
        }

        static bool MenuSembleOuvert()
        {
            if (TrouverExact("Retour au jeu") != null) return true;
            if (TrouverExact("Options") != null
                && TrouverExact("Interface") != null) return true;
            var complet = UnityEngine.Object
                .FindFirstObjectByType<FenetreParametresCreditsT5>();
            if (complet != null && complet.EstOuverte) return true;
            var menu = UnityEngine.Object
                .FindFirstObjectByType<MenuParametresAubelia>();
            return menu != null && menu.EstOuvert;
        }

        static void OuvrirMenuEsc(string contexte)
        {
            ToucheEchapVirtuelle(true);
            Log("INFO ouverture menu ESC demandee " + contexte
                + " (Echap virtuel, repli phase suivante)");
        }

        static void RepliOuvrirMenuEsc()
        {
            ToucheEchapVirtuelle(false);
            if (MenuSembleOuvert())
            {
                Pass("menu ESC ouvert par Echap virtuel");
                return;
            }
            Warn("Echap virtuel sans effet visible, repli "
                 + "OuvertureFenetresAubelia.Parametres()");
            if (OuvertureFenetresAubelia.Parametres())
                Log("INFO menu ouvert par repli Parametres()");
            else
                Fail("menu ESC impossible a ouvrir (Echap + repli)");
        }

        // Retour page -> menu : bouton Retour (jamais Retour
        // au jeu), sinon reouverture menu journalisee.
        static void RetourMenu(string page)
        {
            var b = TrouverExact("Retour")
                    ?? TrouverExact("Retour au menu")
                    ?? TrouverContient("Retour", "Retour au jeu");
            if (b != null && TexteBouton(b).Contains("Retourner"))
                b = null;
            if (Cliquer(b, "retour page " + page))
            {
                Pass("retour page " + page + " -> menu");
                return;
            }
            Warn("aucun bouton Retour page " + page
                 + ", reouverture menu ESC pour continuer");
            if (!MenuSembleOuvert())
                OuvertureFenetresAubelia.Parametres();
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
                    var donneur0 = Donneur(out _, out _);
                    bool interieur = scene.StartsWith("Interieur");
                    if (interieur && ecoule > TimeoutExterieur)
                    {
                        Fail("exterieur non atteint apres "
                             + TimeoutExterieur + " s scene="
                             + scene + " donneur=absent"
                             + " : menu capture quand meme, "
                             + "camera/place/? non prouvables");
                        Phase = 3; Attendre(0.5);
                        break;
                    }
                    if (interieur)
                    {
                        // Reessayer : DemanderChargement refuse
                        // en silence pendant 1,5 s apres le
                        // chargement qui nous a mis dans
                        // l'interieur (anti-rebond portail,
                        // prouve 2026-12-19 : une seule demande
                        // refusee, jamais reessayee, timeout).
                        bool ok = Aubelia.PortComplet
                            .IntegrationArt
                            .PortailsInterieursArt
                            .DemanderChargement(
                                "ville", "spawn_devant_mairie");
                        Log("INFO sauvegarde interieur (" + scene
                            + ") -> sortie ville memoire ok=" + ok);
                        SortieDemandee = ok;
                        Attendre(ok ? 9 : 3);
                        break;
                    }
                    if (interieur || donneur0 == null)
                    {
                        if (ecoule > TimeoutExterieur)
                        {
                            Fail("exterieur non atteint apres "
                                 + TimeoutExterieur + " s scene="
                                 + scene + " donneur="
                                 + (donneur0 != null
                                     ? "present" : "absent")
                                 + " : menu capture quand meme, "
                                 + "camera/place/? non prouvables");
                            Phase = 3; Attendre(0.5);
                        }
                        else Attendre(1);
                        break;
                    }
                    Pass("exterieur ville scene=" + scene
                         + " donneur present a "
                         + donneur0.transform.position);
                    // Place degagee pres du donneur (fontaine) :
                    // personnage + place en camera basse.
                    DeplacerJoueur(
                        donneur0.transform.position
                        + new Vector3(0f, 1f, -8f),
                        "place pres donneur");
                    InjecterRetourDonneur();
                    Phase = 1; Attendre(2.5);
                    break;
                }
                case 1:
                    InjecterRetourDonneur();
                    AuditCamera();
                    Capture("01-exterieur-camera-basse-place");
                    Phase = 2; Attendre(1.2);
                    break;
                case 2: // barre bas-gauche WoW
                {
                    string[] entrees =
                    {
                        "MenuBas_Personnage", "MenuBas_Quêtes",
                        "MenuBas_Inventaire", "MenuBas_Carte",
                        "MenuBas_Paramètres",
                    };
                    int presentes = 0;
                    foreach (string nom in entrees)
                    {
                        var go = GameObject.Find(nom);
                        bool ok = go != null
                                  && go.activeInHierarchy;
                        if (ok) presentes++;
                        Log((ok ? "PASS" : "FAIL")
                            + " barre bas-gauche " + nom
                            + (ok ? " presente" : " absente"));
                    }
                    Log("INFO barre bas-gauche " + presentes + "/"
                        + entrees.Length);
                    InjecterRetourDonneur();
                    Capture("02-hud-barre-bas-gauche");
                    Phase = 3; Attendre(1.0);
                    break;
                }
                case 3:
                    OuvrirMenuEsc("principal");
                    Phase = 4; Attendre(1.2);
                    break;
                case 4:
                    RepliOuvrirMenuEsc();
                    Phase = 5; Attendre(1.2);
                    break;
                case 5:
                    InventaireBoutons("menu ESC");
                    AuditMenuVertical();
                    AuditTextes("menu ESC");
                    AuditChoixCamera("menu ESC");
                    Capture("03-menu-esc-vertical");
                    Phase = 6; Attendre(1.0);
                    break;
                case 6: // page Options (graphiques+accessibilite)
                    if (!CliquerExact("Options"))
                        Warn("page Options non ouverte (voir FAIL)");
                    Phase = 7; Attendre(1.4);
                    break;
                case 7:
                    InventaireBoutons("page Options");
                    AuditTextes("page Options");
                    AuditChoixCamera("page Options");
                    Capture("04-page-options");
                    Phase = 8; Attendre(0.8);
                    break;
                case 8:
                    RetourMenu("Options");
                    Phase = 9; Attendre(1.2);
                    break;
                case 9:
                    Capture("05-retour-menu-apres-options");
                    Phase = 10; Attendre(0.8);
                    break;
                case 10: // page Interface
                    if (!MenuSembleOuvert())
                        OuvertureFenetresAubelia.Parametres();
                    if (!CliquerExact("Interface"))
                        Warn("page Interface non ouverte");
                    Phase = 11; Attendre(1.4);
                    break;
                case 11:
                    InventaireBoutons("page Interface");
                    AuditTextes("page Interface");
                    Capture("06-page-interface");
                    Phase = 12; Attendre(0.8);
                    break;
                case 12:
                    RetourMenu("Interface");
                    Phase = 13; Attendre(1.2);
                    break;
                case 13:
                    Capture("07-retour-menu-apres-interface");
                    Phase = 14; Attendre(0.8);
                    break;
                case 14: // page Touches / raccourcis
                {
                    if (!MenuSembleOuvert())
                        OuvertureFenetresAubelia.Parametres();
                    var b = TrouverExact("Touches")
                            ?? TrouverContient("Touches")
                            ?? TrouverContient("Raccourcis");
                    if (!Cliquer(b, "page Touches"))
                        Warn("page Touches non ouverte");
                    Phase = 15; Attendre(1.4);
                    break;
                }
                case 15:
                    InventaireBoutons("page Touches");
                    AuditTextes("page Touches");
                    Capture("08-page-touches");
                    Phase = 16; Attendre(0.8);
                    break;
                case 16:
                    RetourMenu("Touches");
                    Phase = 17; Attendre(1.2);
                    break;
                case 17:
                    Capture("09-retour-menu-apres-touches");
                    Phase = 18; Attendre(0.8);
                    break;
                case 18: // fenetres : sous-menu ou entrees directes
                {
                    if (!MenuSembleOuvert())
                        OuvertureFenetresAubelia.Parametres();
                    var b = TrouverExact("Fenêtres")
                            ?? TrouverExact("Fenetres");
                    if (b != null)
                    {
                        Cliquer(b, "sous-menu Fenetres");
                        Log("INFO fenetres en sous-menu");
                    }
                    else
                        Log("INFO pas de sous-menu Fenetres : "
                            + "entrees directes attendues au menu "
                            + "(Personnage/Quetes/Inventaire/"
                            + "Selection/Quitter, audit phase 5)");
                    Phase = 19; Attendre(1.2);
                    break;
                }
                case 19:
                    InventaireBoutons("fenetres");
                    AuditTextes("fenetres");
                    Capture("10-fenetres-menu-esc");
                    Phase = 20; Attendre(0.8);
                    break;
                case 20: // Retour au jeu (ferme, sans quitter)
                {
                    var b = TrouverExact("Retour au jeu");
                    if (b != null)
                    {
                        b.onClick.Invoke();
                        Pass("clic Retour au jeu");
                    }
                    else
                    {
                        Fail("bouton Retour au jeu absent, "
                             + "fermeture par Echap/Fermer");
                        ToucheEchapVirtuelle(true);
                    }
                    Phase = 21; Attendre(1.2);
                    break;
                }
                case 21:
                {
                    ToucheEchapVirtuelle(false);
                    if (MenuSembleOuvert())
                    {
                        var complet = UnityEngine.Object
                            .FindFirstObjectByType<
                                FenetreParametresCreditsT5>();
                        if (complet != null) complet.Fermer();
                        var menu = UnityEngine.Object
                            .FindFirstObjectByType<
                                MenuParametresAubelia>();
                        if (menu != null) menu.Fermer();
                        Warn("menu encore ouvert apres Retour au "
                             + "jeu, ferme par QA");
                    }
                    else Pass("menu ferme, retour au jeu effectif");
                    InjecterRetourDonneur();
                    Capture("11-retour-au-jeu-hud");
                    Phase = 22; Attendre(1.0);
                    break;
                }
                case 22: // signes ! / ? gris / ? dore retour donneur
                {
                    var donneur = Donneur(out string id,
                                          out string nom);
                    if (donneur == null)
                    {
                        Fail("donneur boulangere/aubergiste absent "
                             + "scene=" + SceneManager
                                 .GetActiveScene().name
                             + " : ? dore non photographiable, "
                             + "capture etat existant");
                        foreach (var p in PnjT1.Tous)
                            Log("INFO PNJ present id=" + p.Id
                                + " nom=" + p.NomAffiche);
                        InjecterRetourDonneur();
                        Capture("12-signes-existants-sans-donneur");
                        Phase = 28; Attendre(1.0);
                        break;
                    }
                    Pass("donneur retour " + nom + " id=" + id
                         + " pos=" + donneur.transform.position);
                    DeplacerJoueur(
                        donneur.transform.position
                        + new Vector3(0f, 1f, -5f),
                        "pres donneur signes");
                    donneur.DefinirMarqueur(
                        EtatMarqueurQuete.DisponibleHistoire);
                    Phase = 23; Attendre(2.0);
                    break;
                }
                case 23:
                {
                    var d = Donneur(out _, out _);
                    if (d != null) d.DefinirMarqueur(
                        EtatMarqueurQuete.DisponibleHistoire);
                    Capture("12-donneur-exclamation-dore");
                    Phase = 24; Attendre(0.8);
                    break;
                }
                case 24:
                {
                    var d = Donneur(out _, out _);
                    if (d != null) d.DefinirMarqueur(
                        EtatMarqueurQuete.EnCours);
                    Phase = 25; Attendre(1.2);
                    break;
                }
                case 25:
                    Capture("13-donneur-interrogation-gris");
                    Phase = 26; Attendre(0.8);
                    break;
                case 26: // ? dore prete + tracker retour donneur
                    if (InjecterRetourDonneur())
                        Pass("quete prete injectee memoire "
                             + "(objectifs 3/3 + retour donneur, "
                             + "guidage donneur, ? dore)");
                    else
                        Fail("QuestHud absent, injection retour "
                             + "donneur impossible");
                    Phase = 27; Attendre(1.5);
                    break;
                case 27:
                    InjecterRetourDonneur();
                    Capture("14-retour-donneur-interrogation-dore"
                            + "-tracker");
                    Phase = 28; Attendre(1.0);
                    break;
                case 28: // fenetre reduite + echelle 1,30, menu ESC
                    PreparerGameView(1335, 748, false);
                    PlayerPrefs.SetFloat(CleEchelle, 1.3f);
                    PlayerPrefs.Save();
                    AccessibiliteT5.AppliquerEchelleInterface();
                    if (!MenuSembleOuvert())
                        OuvertureFenetresAubelia.Parametres();
                    Phase = 29; Attendre(1.8);
                    break;
                case 29:
                    AuditMenuVertical();
                    AuditTextes("menu ESC 1335x748 echelle 1.30");
                    Capture("15-menu-esc-1335x748-echelle130");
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
            // Bilan compte depuis le journal (PASS/FAIL/WARN).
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
            Log("BILAN QA menu ESC retour donneur PASS=" + pass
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
                + " boussole=" + BoussoleAvant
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
