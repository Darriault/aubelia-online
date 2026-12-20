// QA points de teleportation Flyff — 2026-12-19.
// Audit : chaque scene PortComplet en Play, chaque ancrage
// Portail, cercle/label/trigger, capture d'approche top-down.
// Marche : chaque point a pied (intention moteur), arrivee
// scene+spawn, stabilite, gate fermee = message puis transport
// prouve gate levee en memoire QA seulement. Aucune ecriture
// de scene ni de sauvegarde (lecture seule cote PC).
// Declenchement : QaPortailsFlyff.trigger a la racine, contenu
// "audit", "marche", "marche:<dossier>" ou
// "cible:<scene>:<ancrage>".
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.IntegrationArt;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T2;
using Aubelia.PortComplet.Monde.T3;
using Aubelia.PortComplet.Monde.T4;
using Aubelia.PortComplet.Gameplay.T3Combat;
using Aubelia.PortComplet.PhysiqueAudio;
using Aubelia.PortComplet.Gameplay.T4Quetes;
using Aubelia.PortComplet.Gameplay.T1Quetes;

namespace Aubelia.Blueprint.Editor
{
    [InitializeOnLoad]
    public static class QaPortailsFlyff20261219
    {
        static readonly string[] Scenes =
        {
            "T1VilleAbords", "T2Foret", "T2Falaises", "T2Crypte",
            "T3Mines1_10", "T3Mines11_20", "T3Mines21_30",
            "T3Mines31_40", "T3Mines41_50",
            "T4ValDeGivre", "T4ForetProfonde", "T4TerresDeBraise",
            "T4MaraisDeBrume", "T4HautesPierres",
            "T4CoeurElementaire", "T4LacMiroir",
            "T4CrevasseGivre", "T4ClairiereSeve", "T4NidRacines",
            "T4ChampsCendre", "T4FournaiseAncienne",
            "T4TourbieresVoile", "T4VoilePerdu",
            "T4CarriereAdamantite", "T4TombeTailleur",
            "T4JardinsAurore", "T4SanctuaireSept",
            "InterieurAuberge", "InterieurForge",
            "InterieurTaverne", "InterieurMusee",
            "InterieurMairie", "InterieurMaison", "T5Accueil",
        };

        sealed class Test
        {
            public string Scene, Nom, Zone, Cible, Spawn, Gate;
            public Vector3 Pos;
        }

        static bool Actif {
            get => SessionState.GetBool("QaTpFlyffActif", false);
            set => SessionState.SetBool("QaTpFlyffActif", value);
        }
        static string Mode {
            get => SessionState.GetString("QaTpFlyffMode", "");
            set => SessionState.SetString("QaTpFlyffMode", value);
        }
        static string Dossier {
            get => SessionState.GetString("QaTpFlyffDossier", "");
            set => SessionState.SetString("QaTpFlyffDossier", value);
        }
        static int Index {
            get => SessionState.GetInt("QaTpFlyffIndex", 0);
            set => SessionState.SetInt("QaTpFlyffIndex", value);
        }
        static int Phase {
            get => SessionState.GetInt("QaTpFlyffPhase", 0);
            set => SessionState.SetInt("QaTpFlyffPhase", value);
        }
        static double Prochain {
            get => SessionState.GetFloat("QaTpFlyffProchain", 0f);
            set => SessionState.SetFloat("QaTpFlyffProchain",
                (float)value);
        }
        static double DebutPhase {
            get => SessionState.GetFloat("QaTpFlyffDebut", 0f);
            set => SessionState.SetFloat("QaTpFlyffDebut",
                (float)value);
        }
        static string CaptureAttente {
            get {
                string v = SessionState.GetString(
                    "QaTpFlyffCapture", "");
                return string.IsNullOrEmpty(v) ? null : v;
            }
            set => SessionState.SetString("QaTpFlyffCapture",
                value ?? "");
        }
        static double CaptureDeadline {
            get => SessionState.GetFloat("QaTpFlyffDeadline", 0f);
            set => SessionState.SetFloat("QaTpFlyffDeadline",
                (float)value);
        }
        static string SceneRetour {
            get => SessionState.GetString("QaTpFlyffRetour", "");
            set => SessionState.SetString("QaTpFlyffRetour", value);
        }
        static int SousIndex {
            get => SessionState.GetInt("QaTpFlyffSous", 0);
            set => SessionState.SetInt("QaTpFlyffSous", value);
        }
        static string EtatTest {
            get => SessionState.GetString("QaTpFlyffEtat", "");
            set => SessionState.SetString("QaTpFlyffEtat", value);
        }
        static int GameViewIndexAvant {
            get => SessionState.GetInt("QaTpFlyffGvIndex", -1);
            set => SessionState.SetInt("QaTpFlyffGvIndex", value);
        }
        static int AuditUnique {
            get => SessionState.GetInt("QaTpFlyffAuditUnique", -1);
            set => SessionState.SetInt("QaTpFlyffAuditUnique", value);
        }
        static bool GameViewMaxAvant {
            get => SessionState.GetBool("QaTpFlyffGvMax", false);
            set => SessionState.SetBool("QaTpFlyffGvMax", value);
        }

        static double _prochaineVerification;
        static JoueurT1 _joueur;
        static CameraRig _rig;
        static List<Test> _tests;
        static List<PointAncrageMonde> _ancragesScene;
        static Vector3 _depart, _cibleMarche, _posAvant;
        static string _sceneAvant = "";
        static bool _gateLeveeQa;

        static string Racine =>
            Directory.GetParent(Application.dataPath).FullName;

        static QaPortailsFlyff20261219()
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
                string stop = Path.Combine(Racine,
                    "QaPortailsFlyff.stop");
                if (File.Exists(stop))
                {
                    try { File.Delete(stop); } catch { }
                    Terminer("arrete par fichier stop");
                    return;
                }
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
                return;
            }
            if (EditorApplication.isPlaying
                || EditorApplication.isCompiling) return;
            if (EditorApplication.timeSinceStartup
                < _prochaineVerification) return;
            _prochaineVerification =
                EditorApplication.timeSinceStartup + 1.0;
            string trigger = Path.Combine(Racine,
                "QaPortailsFlyff.trigger");
            if (!File.Exists(trigger)) return;
            string contenu = "";
            try { contenu = File.ReadAllText(trigger).Trim(); }
            catch { }
            try { File.Delete(trigger); } catch { }
            if (SceneManager.GetActiveScene().isDirty)
                Debug.LogWarning("[QaTpFlyff] Scene dirty " +
                    "apres QA precedente : ouverture de la " +
                    "scene source sans sauvegarder (fichier " +
                    "scene sur disque intact).");
            Lancer(contenu);
        }

        [MenuItem("Aubelia/QA/Portails Flyff audit")]
        public static void LancerAudit() => Lancer("audit");

        static void Lancer(string contenu)
        {
            if (Actif) return;
            string mode = string.IsNullOrEmpty(contenu)
                ? "audit" : contenu;
            Mode = mode;
            Index = 0; Phase = 0; SousIndex = 0; EtatTest = "";
            AuditUnique = -1;
            if (mode.StartsWith("audit:"))
            {
                string sceneUnique = mode.Substring("audit:".Length);
                AuditUnique = Array.IndexOf(Scenes, sceneUnique);
                if (AuditUnique < 0)
                {
                    Debug.LogError("[QaTpFlyff] Scene audit " +
                        "inconnue " + sceneUnique);
                    return;
                }
                Index = AuditUnique;
                Mode = "audit";
            }
            _tests = null; _ancragesScene = null;
            if (mode.StartsWith("marche:"))
            {
                string nom = mode.Substring("marche:".Length);
                Dossier = Path.Combine(Racine, "Captures", nom);
                Mode = "marche";
            }
            else if (mode == "marche")
            {
                Dossier = DernierDossierAudit();
                if (string.IsNullOrEmpty(Dossier))
                {
                    Debug.LogError("[QaTpFlyff] Aucun audit trouve, " +
                        "lancer audit d'abord.");
                    return;
                }
            }
            else
            {
                Dossier = Path.Combine(Racine, "Captures",
                    "qa-portails-flyff-" + DateTime.Now.ToString(
                        "yyyyMMdd-HHmmss",
                        CultureInfo.InvariantCulture));
            }
            Directory.CreateDirectory(Dossier);
            SceneRetour = SceneManager.GetActiveScene().path;
            Actif = true;
            Log("Debut QA portails Flyff mode=" + Mode +
                " dossier=" + Dossier);
            PreparerGameView();
            Prochain = EditorApplication.timeSinceStartup + 0.5;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static string DernierDossierAudit()
        {
            string racine = Path.Combine(Racine, "Captures");
            if (!Directory.Exists(racine)) return "";
            string meilleur = "";
            DateTime quand = DateTime.MinValue;
            foreach (string d in Directory.GetDirectories(
                         racine, "qa-portails-flyff-*"))
            {
                if (!File.Exists(Path.Combine(d, "audit.tsv")))
                    continue;
                DateTime t = Directory.GetLastWriteTime(d);
                if (t > quand) { quand = t; meilleur = d; }
            }
            return meilleur;
        }

        static void Log(string s)
        {
            string ligne = DateTime.Now.ToString("HH:mm:ss ")
                + s + "\n";
            try
            {
                if (!string.IsNullOrEmpty(Dossier))
                    File.AppendAllText(
                        Path.Combine(Dossier, "journal.txt"), ligne);
            }
            catch { }
            Debug.Log("[QaTpFlyff] " + s);
        }

        static void Attendre(double secondes) =>
            Prochain = EditorApplication.timeSinceStartup + secondes;

        static void PreparerGameView()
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
                string[] textes = (string[])groupe.GetType()
                    .GetMethod("GetDisplayTexts")
                    .Invoke(groupe, null);
                int index = -1;
                for (int i = 0; i < textes.Length; i++)
                    if (textes[i].Contains("1920x1080")
                        || textes[i].Contains("1920 x 1080"))
                    { index = i; break; }
                var gvType = asm.GetType("UnityEditor.GameView");
                var fenetre = EditorWindow.GetWindow(gvType);
                var prop = gvType.GetProperty("selectedSizeIndex",
                    BindingFlags.Public | BindingFlags.NonPublic |
                    BindingFlags.Instance);
                GameViewIndexAvant = (int)prop.GetValue(fenetre);
                GameViewMaxAvant = fenetre.maximized;
                if (index >= 0)
                {
                    prop.SetValue(fenetre, index);
                    Log("GameView 1920x1080 index=" + index +
                        " (" + textes[index] + ")");
                }
                else Log("GameView aucune taille 1920x1080");
                fenetre.maximized = true;
                fenetre.Focus();
                fenetre.Repaint();
            }
            catch (Exception e)
            {
                Log("GameView preparation echec : " + e.Message);
            }
        }

        static void RestaurerGameView()
        {
            try
            {
                var asm = typeof(EditorWindow).Assembly;
                var gvType = asm.GetType("UnityEditor.GameView");
                var fenetre = EditorWindow.GetWindow(gvType);
                fenetre.maximized = GameViewMaxAvant;
                if (GameViewIndexAvant >= 0)
                {
                    var prop = gvType.GetProperty(
                        "selectedSizeIndex",
                        BindingFlags.Public |
                        BindingFlags.NonPublic |
                        BindingFlags.Instance);
                    prop.SetValue(fenetre, GameViewIndexAvant);
                }
                fenetre.Repaint();
            }
            catch (Exception e)
            {
                Log("GameView restauration echec : " + e.Message);
            }
        }

        static string F(float v) =>
            v.ToString("0.00", CultureInfo.InvariantCulture);
        static string F(Vector3 v) =>
            "(" + F(v.x) + "," + F(v.y) + "," + F(v.z) + ")";
        static string Slug(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s ?? "")
                sb.Append(char.IsLetterOrDigit(c) ? c : '-');
            return sb.ToString().Trim('-');
        }

        static void Tick()
        {
            if (!Actif) return;
            Application.runInBackground = true;
            if (EditorApplication.isPlaying
                && EditorApplication.isPaused)
                EditorApplication.isPaused = false;
            if (CaptureAttente != null
                && !EssayerCaptureEnAttente()) return;
            if (EditorApplication.timeSinceStartup < Prochain)
                return;
            if (Mode == "audit") TickAudit();
            else if (Mode == "marche") TickMarche();
            else if (Mode.StartsWith("cible:")) TickCible();
            else Terminer("mode inconnu " + Mode);
        }

        // ------------------------------------------------ Audit
        static void TickAudit()
        {
            if (Index >= Scenes.Length)
            {
                Terminer("audit termine");
                return;
            }
            string scene = Scenes[Index];
            switch (Phase)
            {
                case 0:
                    Log("AUDIT ouverture " + scene);
                    EditorSceneManager.OpenScene(
                        "Assets/Scenes/PortComplet/" + scene
                        + ".unity", OpenSceneMode.Single);
                    EditorApplication.isPlaying = true;
                    Phase = 1;
                    DebutPhase = EditorApplication.timeSinceStartup;
                    Attendre(6.0);
                    break;
                case 1:
                    if (!EditorApplication.isPlaying)
                    {
                        Log("AUDIT ECHEC " + scene +
                            " Play arrete");
                        Phase = 3; Attendre(0.5);
                        break;
                    }
                    if (!CerclesPrets(scene)
                        && EditorApplication.timeSinceStartup
                               - DebutPhase < 150)
                    {
                        Attendre(1.0);
                        break;
                    }
                    AuditerScene(scene);
                    SousIndex = 0;
                    Phase = 2;
                    Attendre(0.3);
                    break;
                case 2:
                    // Captures d'approche une par une.
                    if (_ancragesScene == null
                        || SousIndex >= _ancragesScene.Count
                        || !ReprendreJoueur())
                    {
                        Phase = 3; Attendre(0.5);
                        break;
                    }
                    var a = _ancragesScene[SousIndex];
                    if (a != null && EstVraiTeleport(scene, a))
                    {
                        PlacerApproche(a);
                        Capture(scene + "-" + Slug(a.Nom) +
                                "-approche");
                    }
                    SousIndex++;
                    Attendre(1.15);
                    break;
                case 3:
                    if (EditorApplication.isPlaying)
                        EditorApplication.isPlaying = false;
                    _joueur = null; _rig = null;
                    _ancragesScene = null;
                    if (AuditUnique >= 0)
                    {
                        Terminer("audit scene unique termine");
                        break;
                    }
                    Index++; Phase = 0;
                    Attendre(2.0);
                    break;
            }
        }

        static bool EstContinuVilleAbords(string scene,
                                          PointAncrageMonde a) =>
            scene == "T1VilleAbords"
            && (a.Nom == "portail_abords"
                || a.Nom == "portail_ville");

        static bool EstVraiTeleport(string scene,
                                    PointAncrageMonde a) =>
            !EstContinuVilleAbords(scene, a);

        // Le scanner runtime pose les cercles en temps de jeu
        // (0,35 s apres chargement), mais l'ouverture edit->Play
        // de la QA prend >10 s murales : attendre la presence
        // reelle des groupes, pas un delai fixe.
        static bool CerclesPrets(string scene)
        {
            int vrais = 0;
            foreach (var a in UnityEngine.Object
                         .FindObjectsByType<PointAncrageMonde>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
                if (a.Type == TypeAncrage.Portail
                    && EstVraiTeleport(scene, a))
                    vrais++;
            if (vrais == 0) return true;
            int groupes = 0;
            foreach (var go in UnityEngine.Object
                         .FindObjectsByType<GameObject>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
                if (go.name.StartsWith(
                        "Point de teleportation Flyff — "))
                    groupes++;
            return groupes >= vrais;
        }

        static void AuditerScene(string scene)
        {
            var ancrages = new List<PointAncrageMonde>(
                UnityEngine.Object.FindObjectsByType<
                    PointAncrageMonde>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None));
            ancrages.RemoveAll(a => a.Type != TypeAncrage.Portail);
            ancrages.Sort((x, y) =>
            {
                int c = string.Compare(x.Nom, y.Nom,
                    StringComparison.Ordinal);
                if (c != 0) return c;
                c = x.transform.position.x.CompareTo(
                    y.transform.position.x);
                return c != 0 ? c
                    : x.transform.position.z.CompareTo(
                        y.transform.position.z);
            });
            _ancragesScene = ancrages;

            var groupes = new Dictionary<string, GameObject>();
            foreach (var go in UnityEngine.Object
                         .FindObjectsByType<GameObject>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
            {
                const string prefixe =
                    "Point de teleportation Flyff — ";
                if (go.name.StartsWith(prefixe))
                {
                    string nom = go.name.Substring(prefixe.Length);
                    if (!groupes.ContainsKey(nom))
                        groupes[nom] = go;
                }
            }

            var spawns = new List<PointAncrageMonde>(
                UnityEngine.Object.FindObjectsByType<
                    PointAncrageMonde>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None));
            spawns.RemoveAll(a =>
                a.Type != TypeAncrage.SpawnJoueur);

            string chemin = Path.Combine(Dossier, "audit.tsv");
            if (!File.Exists(chemin))
                File.WriteAllText(chemin,
                    "scene\tnom\tzone\tcible\tspawn\tgate\t" +
                    "x\ty\tz\tyaw\tactif\tcercle\tanneaux\t" +
                    "etiquette\ttrigger\ttriggerActif\t" +
                    "triggerTaille\ttransition\tspawnProche\t" +
                    "defauts\n");
            int vrais = 0, defautsScene = 0;
            foreach (var a in ancrages)
            {
                bool vrai = EstVraiTeleport(scene, a);
                if (vrai) vrais++;
                GameObject groupe = null;
                groupes.TryGetValue(a.Nom ?? "", out groupe);
                int anneaux = 0;
                string etiquette = "";
                if (groupe != null)
                {
                    foreach (var r in groupe
                                 .GetComponentsInChildren<
                                     SpriteRenderer>(true))
                        if (r.sprite != null
                            && r.sprite.name.Contains("zone_disc"))
                            anneaux++;
                    foreach (var t in groupe
                                 .GetComponentsInChildren<TextMesh>(
                                     true))
                        if (!string.IsNullOrEmpty(t.text))
                            etiquette = t.text;
                }
                var col = a.GetComponent<BoxCollider>();
                string transition = TransitionNom(a);
                string gate = GateDe(a);
                float spawnProche = -1f;
                string spawnNom = "";
                Vector3 spawnPos = Vector3.zero;
                foreach (var sp in spawns)
                {
                    // Mines : etages empiles en Y, un spawn d'un
                    // autre etage au meme XZ n'est pas dans le
                    // trigger de celui-ci.
                    if (Mathf.Abs(sp.transform.position.y
                                  - a.transform.position.y) > 3f)
                        continue;
                    float d = Vector2.Distance(
                        new Vector2(a.transform.position.x,
                                    a.transform.position.z),
                        new Vector2(sp.transform.position.x,
                                    sp.transform.position.z));
                    if (spawnProche < 0 || d < spawnProche)
                    {
                        spawnProche = d;
                        spawnNom = sp.Nom;
                        spawnPos = sp.transform.position;
                    }
                }
                var defauts = new List<string>();
                if (vrai && groupe == null)
                    defauts.Add("cercle-absent");
                if (vrai && anneaux < 3)
                    defauts.Add("anneaux-" + anneaux);
                if (vrai && string.IsNullOrEmpty(etiquette))
                    defauts.Add("etiquette-absente");
                if (vrai && col == null)
                    defauts.Add("trigger-absent");
                bool ascenseur = (a.Nom ?? "").StartsWith(
                    "portail_ascenseur_");
                if (vrai && col != null && !col.isTrigger)
                    defauts.Add("collider-pas-trigger");
                if (vrai && col != null && !col.enabled
                    && !ascenseur)
                    defauts.Add("trigger-desactive");
                if (vrai && string.IsNullOrEmpty(transition))
                    defauts.Add("transition-absente");
                if (vrai && string.IsNullOrEmpty(a.ZoneCible))
                    defauts.Add("cible-vide");
                if (vrai && string.IsNullOrEmpty(a.SpawnCible))
                    defauts.Add("spawn-cible-vide");
                if (!a.gameObject.activeInHierarchy)
                    defauts.Add("ancrage-inactif");
                if (groupe != null)
                {
                    float ecart = Vector2.Distance(
                        new Vector2(groupe.transform.position.x,
                                    groupe.transform.position.z),
                        new Vector2(a.transform.position.x,
                                    a.transform.position.z));
                    if (ecart > 0.25f)
                        defauts.Add("cercle-decale-" + F(ecart));
                    if (Mathf.Abs(groupe.transform.position.y
                                  - a.transform.position.y) > 1.5f)
                        defauts.Add("cercle-hauteur-" +
                            F(groupe.transform.position.y
                              - a.transform.position.y));
                }
                // Distance reelle spawn -> bord du volume,
                // centre/taille asymetriques compris (seuils
                // de maisons avances, trigger recule).
                float margeSpawn = -1f;
                if (col != null && spawnProche >= 0)
                {
                    Vector3 proche = col.ClosestPoint(
                        new Vector3(spawnPos.x,
                                    col.bounds.center.y,
                                    spawnPos.z));
                    margeSpawn = Vector2.Distance(
                        new Vector2(spawnPos.x, spawnPos.z),
                        new Vector2(proche.x, proche.z));
                    if (col.bounds.Contains(new Vector3(
                            spawnPos.x, col.bounds.center.y,
                            spawnPos.z)))
                        margeSpawn = 0f;
                }
                if (vrai && margeSpawn >= 0 && margeSpawn < 0.35f
                    && !ascenseur)
                    defauts.Add("spawn-dans-trigger-" +
                                spawnNom + "-marge" +
                                F(margeSpawn));
                defautsScene += defauts.Count;
                string ligne = string.Join("\t", new[]
                {
                    scene, a.Nom ?? "", a.ZoneId ?? "",
                    a.ZoneCible ?? "", a.SpawnCible ?? "",
                    gate,
                    F(a.transform.position.x),
                    F(a.transform.position.y),
                    F(a.transform.position.z),
                    F(a.transform.eulerAngles.y),
                    a.gameObject.activeInHierarchy.ToString(),
                    (groupe != null).ToString(),
                    anneaux.ToString(),
                    etiquette,
                    (col != null).ToString(),
                    (col != null && col.enabled).ToString(),
                    col != null ? F(col.size) : "",
                    transition,
                    spawnNom + ":" + F(spawnProche),
                    string.Join(",", defauts.ToArray()),
                }) + "\n";
                File.AppendAllText(chemin, ligne);
                Log("AUDIT " + scene + "/" + a.Nom + " -> " +
                    a.ZoneCible + "/" + a.SpawnCible +
                    " gate=" + (gate == "" ? "aucune" : gate) +
                    " pos=" + F(a.transform.position) +
                    " cercle=" + (groupe != null) +
                    " anneaux=" + anneaux +
                    " etiquette='" + etiquette + "'" +
                    " trigger=" + (col != null
                        ? F(col.size) + " actif=" + col.enabled
                        : "absent") +
                    " transition=" + transition +
                    (defauts.Count > 0
                        ? " DEFAUTS=" + string.Join(",",
                              defauts.ToArray())
                        : ""));
            }
            Log("AUDIT BILAN " + scene + " portails=" +
                ancrages.Count + " vrais=" + vrais +
                " defauts=" + defautsScene +
                " camera=" + CameraInfo());
        }

        static string TransitionNom(PointAncrageMonde a)
        {
            if (a.GetComponent<TransitionZoneT4>() != null)
                return "T4";
            if (a.GetComponent<TransitionZoneT2>() != null)
                return "T2";
            if (a.GetComponent<TransitionEtageT3>() != null)
                return "T3";
            if (a.GetComponent<PortailInterieurArt>() != null)
                return "Interieur";
            return "";
        }

        static string GateDe(PointAncrageMonde a)
        {
            var t4 = a.GetComponent<TransitionZoneT4>();
            if (t4 != null) return t4.gate ?? "";
            var t2 = a.GetComponent<TransitionZoneT2>();
            if (t2 != null) return t2.gate ?? "";
            var t3 = a.GetComponent<TransitionEtageT3>();
            if (t3 != null) return t3.gate ?? "";
            return a.Gate ?? "";
        }

        static string CameraInfo()
        {
            var cam = Camera.main;
            if (cam == null) return "absente";
            return "pitch=" + F(cam.transform.eulerAngles.x) +
                   " fov=" + F(cam.fieldOfView);
        }

        // ------------------------------------------------ Joueur
        static bool ReprendreJoueur()
        {
            if (_joueur == null)
                _joueur = UnityEngine.Object
                    .FindFirstObjectByType<JoueurT1>();
            if (_rig == null)
                _rig = UnityEngine.Object
                    .FindFirstObjectByType<CameraRig>();
            if (_joueur == null || _joueur.Moteur == null)
                return false;
            _joueur.enabled = false;
            return true;
        }

        static float HauteurApproche(Vector3 p, float repli)
        {
            var hits = Physics.RaycastAll(
                new Vector3(p.x, p.y + 8f, p.z), Vector3.down, 20f,
                ~0, QueryTriggerInteraction.Ignore);
            float meilleur = float.NaN, scoreMax = float.MaxValue;
            foreach (var hit in hits)
            {
                if (hit.point.y > p.y + 2f
                    || hit.point.y < p.y - 4f) continue;
                if (_joueur != null
                    && (hit.transform == _joueur.transform
                        || hit.transform.IsChildOf(
                               _joueur.transform)))
                    continue;
                float score = Mathf.Abs(hit.point.y - p.y);
                if (score < scoreMax)
                {
                    scoreMax = score;
                    meilleur = hit.point.y;
                }
            }
            return float.IsNaN(meilleur) ? repli : meilleur;
        }

        // Approche du cote jouable : essayer l'axe de l'ancrage
        // puis les cotes vers le centre, ligne degagee exigee.
        static Vector3 PlacerApproche(PointAncrageMonde a)
        {
            Vector3 centre = a.transform.position;
            var directions = new List<Vector3>();
            // Cote jouable d'abord : partir du centre de la
            // carte vers le seuil. L'ancien ordre plaçait la
            // camera hors terrain (captures blanches/brunes
            // Braise, Marais, Abords, 2026-12-19).
            Vector3 versCentre = -centre; versCentre.y = 0f;
            if (versCentre.sqrMagnitude > 1f)
                directions.Add(versCentre.normalized);
            Vector3 fwd = a.transform.forward; fwd.y = 0f;
            if (fwd.sqrMagnitude > 0.01f)
            {
                directions.Add(-fwd.normalized);
                directions.Add(fwd.normalized);
            }
            directions.Add(centre.z >= 0f
                ? Vector3.back : Vector3.forward);
            directions.Add(centre.x >= 0f
                ? Vector3.left : Vector3.right);
            directions.Add(Vector3.back);
            directions.Add(Vector3.forward);
            directions.Add(Vector3.left);
            directions.Add(Vector3.right);
            float distMax = SceneManager.GetActiveScene()
                .name.StartsWith("Interieur") ? 3.5f : 5f;
            Vector3 choisi = centre + Vector3.back * distMax;
            bool trouve = false;
            var autresPortails = new List<PointAncrageMonde>(
                UnityEngine.Object.FindObjectsByType<
                    PointAncrageMonde>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None));
            autresPortails.RemoveAll(x =>
                x.Type != TypeAncrage.Portail || x == a
                || Mathf.Abs(x.transform.position.y
                             - centre.y) > 3f);
            foreach (float distApproche in
                     new[] { distMax, 3.5f })
            {
             if (trouve) break;
             foreach (var dir in directions)
             {
                Vector3 candidat = centre + dir * distApproche;
                // Ne jamais traverser le cercle d'un autre
                // portail pendant l'approche (forge -> maison,
                // marche 2026-12-19).
                bool croiseAutre = false;
                foreach (var autre in autresPortails)
                {
                    Vector3 p = autre.transform.position;
                    Vector3 ab = centre - candidat; ab.y = 0f;
                    Vector3 ap = p - candidat; ap.y = 0f;
                    float t = ab.sqrMagnitude < 0.01f ? 0f
                        : Mathf.Clamp01(Vector3.Dot(ap, ab)
                                        / ab.sqrMagnitude);
                    Vector3 proche = candidat + ab * t;
                    if (Vector2.Distance(
                            new Vector2(p.x, p.z),
                            new Vector2(proche.x, proche.z))
                        < 3.4f)
                    { croiseAutre = true; break; }
                }
                if (croiseAutre) continue;
                candidat.y = HauteurApproche(candidat, centre.y)
                             + 0.25f;
                bool bloque = false;
                foreach (float hauteurRayon in
                         new[] { 0.4f, 0.9f, 1.5f })
                foreach (var hit in Physics.RaycastAll(
                             candidat + Vector3.up * hauteurRayon,
                             (centre - candidat).normalized,
                             distApproche - 0.6f,
                             ~0, QueryTriggerInteraction.Ignore))
                {
                    if (_joueur != null
                        && (hit.transform == _joueur.transform
                            || hit.transform.IsChildOf(
                                   _joueur.transform)))
                        continue;
                    if (hit.transform == a.transform) continue;
                    string n = hit.collider.gameObject.name
                        .ToLowerInvariant();
                    if (n.Contains("terrain") || n.Contains("sol")
                        || n.Contains("plancher")
                        || n.Contains("chemin")
                        || n.Contains("pave"))
                        continue;
                    bloque = true;
                    break;
                }
                bool interieur = SceneManager.GetActiveScene()
                    .name.StartsWith("Interieur");
                if (!bloque || interieur)
                { choisi = candidat; trouve = true; break; }
             }
            }
            _depart = choisi;
            _joueur.Moteur.Teleporter(choisi);
            Vector3 vers = centre - choisi; vers.y = 0f;
            if (vers.sqrMagnitude > 0.01f)
            {
                vers.Normalize();
                _joueur.transform.rotation =
                    Quaternion.LookRotation(vers, Vector3.up);
                if (_rig != null)
                    _rig.CadrerYawInitial(
                        Mathf.Atan2(vers.x, vers.z)
                        * Mathf.Rad2Deg);
            }
            _cibleMarche = centre + vers * 1.5f;
            return choisi;
        }

        static void Capture(string nom)
        {
            string fichier = Slug(nom) + "-" + DateTime.Now
                .ToString("HHmmss-fff",
                          CultureInfo.InvariantCulture) + ".png";
            string chemin = Path.Combine(Dossier, fichier);
            ScreenCapture.CaptureScreenshot(chemin);
            CaptureAttente = fichier;
            CaptureDeadline =
                EditorApplication.timeSinceStartup + 2.5;
            Log("capture " + fichier);
        }

        static bool EssayerCaptureEnAttente()
        {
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
                Log("CAPTURE " + CaptureAttente + " present=" +
                    File.Exists(chemin));
                CaptureAttente = null;
                return true;
            }
            return false;
        }

        // ------------------------------------------------ Marche
        static List<Test> ChargerTests()
        {
            if (_tests != null) return _tests;
            _tests = new List<Test>();
            bool aContinu = false;
            string chemin = Path.Combine(Dossier, "audit.tsv");
            if (!File.Exists(chemin)) return _tests;
            foreach (string ligne in File.ReadAllLines(chemin))
            {
                string[] c = ligne.Split('\t');
                if (c.Length < 10 || c[0] == "scene") continue;
                var t = new Test
                {
                    Scene = c[0], Nom = c[1], Zone = c[2],
                    Cible = c[3], Spawn = c[4], Gate = c[5],
                    Pos = new Vector3(
                        float.Parse(c[6],
                            CultureInfo.InvariantCulture),
                        float.Parse(c[7],
                            CultureInfo.InvariantCulture),
                        float.Parse(c[8],
                            CultureInfo.InvariantCulture)),
                };
                // Ville-Abords continu : tests dedies en tete.
                if (t.Scene == "T1VilleAbords"
                    && (t.Nom == "portail_abords"
                        || t.Nom == "portail_ville"))
                { aContinu = true; continue; }
                _tests.Add(t);
            }
            // Continu ville <-> Abords d'abord (marche sans
            // teleport, aucun rond attendu). Seulement si
            // l'audit fourni le contient (retests partiels).
            if (!aContinu) return _tests;
            _tests.Insert(0, new Test {
                Scene = "T1VilleAbords", Nom = "portail_ville",
                Zone = "abords", Cible = "ville-continu",
                Spawn = "", Gate = "continu" });
            _tests.Insert(0, new Test {
                Scene = "T1VilleAbords", Nom = "portail_abords",
                Zone = "ville", Cible = "abords-continu",
                Spawn = "", Gate = "continu" });
            return _tests;
        }

        static string SceneAttendue(Test t)
        {
            if (t.Gate == "continu") return "T1VilleAbords";
            switch (t.Cible)
            {
                case "ville": case "abords":
                    return "T1VilleAbords";
                case "foret": return "T2Foret";
                case "falaises": return "T2Falaises";
                case "crypte": return "T2Crypte";
                case "interieur_auberge":
                    return "InterieurAuberge";
                case "interieur_forge": return "InterieurForge";
                case "interieur_taverne":
                    return "InterieurTaverne";
                case "interieur_musee": return "InterieurMusee";
                case "interieur_mairie":
                    return "InterieurMairie";
                case "interieur_maison":
                    return "InterieurMaison";
                case "mines":
                    return DonneesMinesT3.NomScenePourEtage(
                        EtageDepuisSpawn(t.Spawn));
                default:
                    return DonneesMondeT4.ScenePourZone(t.Cible);
            }
        }

        static int EtageDepuisSpawn(string spawn)
        {
            // spawn_haut_e12 / spawn_bas_e12 / spawn_etage_1
            if (string.IsNullOrEmpty(spawn)) return 1;
            var sb = new StringBuilder();
            for (int i = spawn.Length - 1; i >= 0; i--)
            {
                if (!char.IsDigit(spawn[i])) break;
                sb.Insert(0, spawn[i]);
            }
            int n;
            return int.TryParse(sb.ToString(), out n) && n >= 1
                ? n : 1;
        }

        static void TickCible()
        {
            // cible:<scene>:<ancrage> — un seul test, dossier neuf.
            string[] p = Mode.Split(':');
            if (p.Length < 3) { Terminer("cible invalide"); return; }
            _tests = new List<Test> { new Test {
                Scene = p[1], Nom = p[2], Zone = "", Cible = "",
                Spawn = "", Gate = "" } };
            Mode = "marche";
            TickMarche();
        }

        static PointAncrageMonde TrouverAncrage(Test t)
        {
            PointAncrageMonde meilleur = null;
            float distMin = float.MaxValue;
            foreach (var a in UnityEngine.Object
                         .FindObjectsByType<PointAncrageMonde>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
            {
                if (a.Type != TypeAncrage.Portail
                    || a.Nom != t.Nom) continue;
                float d = t.Pos == Vector3.zero ? 0f
                    : Vector3.Distance(a.transform.position, t.Pos);
                if (d < distMin) { distMin = d; meilleur = a; }
            }
            return meilleur;
        }

        static void Resultat(Test t, string verdict, string detail)
        {
            string chemin = Path.Combine(Dossier, "marche.tsv");
            if (!File.Exists(chemin))
                File.WriteAllText(chemin,
                    "scene\tnom\tcible\tspawn\tgate\tverdict\t" +
                    "detail\n");
            File.AppendAllText(chemin, string.Join("\t", new[]
            {
                t.Scene, t.Nom, t.Cible, t.Spawn, t.Gate,
                verdict, detail.Replace("\t", " "),
            }) + "\n");
            Log("MARCHE " + verdict + " " + t.Scene + "/" +
                t.Nom + " -> " + t.Cible + "/" + t.Spawn +
                " " + detail);
        }

        static string TexteToastVisible()
        {
            foreach (var c in UnityEngine.Object
                         .FindObjectsByType<Component>(
                             FindObjectsInactive.Exclude,
                             FindObjectsSortMode.None))
            {
                string type = c.GetType().Name;
                if (type != "Text"
                    && !type.Contains("TextMeshPro")) continue;
                var prop = c.GetType().GetProperty("text");
                if (prop == null) continue;
                string texte = prop.GetValue(c) as string;
                if (string.IsNullOrEmpty(texte)) continue;
                string bas = texte.ToLowerInvariant();
                if (bas.Contains("scell") || bas.Contains("ferm")
                    || bas.Contains("verrouill")
                    || bas.Contains("accordage")
                    || bas.Contains("boss")
                    || bas.Contains("levier")
                    || bas.Contains("clé")
                    || bas.Contains("cle ")
                    || bas.Contains("quête")
                    || bas.Contains("quete"))
                    return texte.Replace("\n", " ");
            }
            return "";
        }

        static void LeverFlagsT4Qa()
        {
            string[] flags =
            {
                "element_env_hiver_glace",
                "element_env_foret_profonde_ronces",
                "element_env_braise_brume",
                "element_env_brume_rocher",
                "element_env_pierre_glace",
                "element_env_nid_racines_ronces",
                "element_env_voile_perdu_brume",
                "mines_boss_50_vaincu",
            };
            var registre = RegistreFlagsPhysiqueAudio.Courant;
            if (registre != null)
            {
                var silencieux = registre.GetType().GetMethod(
                    "DefinirSilencieux");
                foreach (string flag in flags)
                    if (silencieux != null)
                        silencieux.Invoke(registre,
                            new object[] { flag, true });
                    else registre.Ecrire(flag, true);
            }
            // QA seulement, memoire de session : simuler la
            // progression legitime T3 terminee + Acte II ouvert,
            // sinon les retours de branche sont refuses parce que
            // la carte parente n'est pas encore debloquee dans la
            // sauvegarde de Dave. Aucune ecriture directe ici.
            // Acte II (portail elementaire foret) : simuler
            // niveau 35 + specialisation + accordage rosee en
            // memoire QA seulement.
            var assembleur1 = UnityEngine.Object
                .FindFirstObjectByType<AssembleurT1>();
            if (assembleur1 != null
                && assembleur1.Coordinateur != null
                && assembleur1.Coordinateur.Joueur != null)
            {
                var etat = assembleur1.Coordinateur.Joueur;
                if (etat.Niveau < 35) etat.Niveau = 35;
                etat.Deblocages.Add("specialisation");
                etat.Deblocages.Add("accordage");
                etat.ElementChoisi = "rosee";
                if (etat.Forge != null)
                    etat.Forge.AccordageActuel = "rosee";
            }
            var coord4 = UnityEngine.Object
                .FindFirstObjectByType<CoordinateurT4>();
            if (coord4 != null && coord4.Chaine != null)
            {
                if (coord4.T3 != null && coord4.T3.Chaine != null)
                    coord4.T3.Chaine.Terminees.Add(
                        "gardien_coeur_montagne");
                foreach (var z in DefinitionsQuetesT4.Principales)
                    coord4.Chaine.GatesOuvertes.Add(z.Id);
                foreach (var z in DefinitionsQuetesT4.Branches)
                    coord4.Chaine.GatesOuvertes.Add(z.Id);
                foreach (var q in DefinitionsQuetesT4.Histoire)
                    coord4.Chaine.Terminees.Add(q.Id);
            }
        }

        static void LeverGateQa(PointAncrageMonde a)
        {
            var t4 = a.GetComponent<TransitionZoneT4>();
            if (t4 != null) t4.gate = "";
            var t2 = a.GetComponent<TransitionZoneT2>();
            if (t2 != null) t2.gate = "";
            var t3 = a.GetComponent<TransitionEtageT3>();
            if (t3 != null) t3.gate = "";
            a.Gate = "";
            GatesMinesT3.Restaurer(new[] { 10, 20, 30, 40, 50 });
            LeverFlagsT4Qa();
            // QA seulement : simuler la barriere physique
            // ouverte (porte crypte / porte elementaire) apres
            // le message gate fermee. Sans ca, le joueur reste
            // bloque a ~3 m du centre et ne peut pas prouver
            // le transport gate levee.
            foreach (var porte in UnityEngine.Object
                         .FindObjectsByType<PorteElementaireAubelia>(
                             FindObjectsSortMode.None))
                if (Vector3.Distance(porte.transform.position,
                                     a.transform.position) < 12f)
                    foreach (var col in porte
                                 .GetComponentsInChildren<Collider>(
                                     true))
                        if (!col.isTrigger) col.enabled = false;
            foreach (var col in UnityEngine.Object
                         .FindObjectsByType<Collider>(
                             FindObjectsSortMode.None))
            {
                if (col.isTrigger) continue;
                string n = col.gameObject.name
                    .ToLowerInvariant();
                if ((n.Contains("porte") || n.Contains("gate")
                     || n.Contains("barriere")
                     || n.Contains("obstacle"))
                    && Vector3.Distance(col.bounds.center,
                                        a.transform.position)
                       < 7f
                    && Mathf.Abs(col.bounds.center.y
                                 - a.transform.position.y) < 4f)
                    col.enabled = false;
            }
            _gateLeveeQa = true;
        }

        static bool ArriveeAtteinte(Test t, Vector3 pos,
                                    string scene)
        {
            if (t.Gate == "continu")
                return t.Nom == "portail_abords"
                    ? scene == "T1VilleAbords" && pos.z < -60f
                    : scene == "T1VilleAbords" && pos.z > -45f;
            string attendue = SceneAttendue(t);
            if (!string.IsNullOrEmpty(attendue)
                && attendue != t.Scene)
                return scene == attendue;
            // Mines meme tranche : saut vers le spawn cible.
            if (scene != t.Scene) return true;
            foreach (var a in UnityEngine.Object
                         .FindObjectsByType<PointAncrageMonde>(
                             FindObjectsSortMode.None))
                if (a.Nom == t.Spawn
                    && Vector3.Distance(pos,
                           a.transform.position) < 6f
                    && Vector3.Distance(pos, _depart) > 8f)
                    return true;
            return false;
        }

        static void TickMarche()
        {
            var tests = ChargerTests();
            if (Index >= tests.Count)
            {
                Terminer("marche terminee " + tests.Count +
                         " tests");
                return;
            }
            var t = tests[Index];
            double ecoule = EditorApplication.timeSinceStartup
                            - DebutPhase;
            switch (Phase)
            {
                case 0:
                    EtatTest = "";
                    _gateLeveeQa = false;
                    DebutPhase = EditorApplication.timeSinceStartup;
                    if (EditorApplication.isPlaying
                        && SceneManager.GetActiveScene().name
                           == t.Scene)
                    {
                        // Arrival scene is next source scene
                        // (Mines especially): keep Play loaded.
                        Log("MARCHE reuse " + t.Scene + "/" +
                            t.Nom);
                        Phase = 1;
                        Attendre(1.0);
                        break;
                    }
                    Log("MARCHE ouverture " + t.Scene + "/" +
                        t.Nom);
                    if (EditorApplication.isPlaying)
                        EditorApplication.isPlaying = false;
                    EditorSceneManager.OpenScene(
                        "Assets/Scenes/PortComplet/" + t.Scene
                        + ".unity", OpenSceneMode.Single);
                    EditorApplication.isPlaying = true;
                    Phase = 1;
                    Attendre(5.0);
                    break;
                case 1:
                {
                    if (!ReprendreJoueur())
                    {
                        if (ecoule > 45)
                        {
                            Resultat(t, "ECHEC",
                                "joueur absent");
                            Phase = 9; Attendre(0.5);
                        }
                        else Attendre(0.5);
                        break;
                    }
                    var a = TrouverAncrage(t);
                    if (a == null)
                    {
                        Resultat(t, "ECHEC", "ancrage absent");
                        Phase = 9; Attendre(0.5);
                        break;
                    }
                    if (t.Gate != "continu"
                        && !CerclesPrets(t.Scene)
                        && ecoule < 150)
                    {
                        Attendre(1.0);
                        break;
                    }
                    if (string.IsNullOrEmpty(t.Cible))
                    {
                        t.Cible = a.ZoneCible;
                        t.Spawn = a.SpawnCible;
                        t.Gate = GateDe(a);
                    }
                    // Seuil avance runtime (ascenseurs) :
                    // mesurer depuis l'ancrage reel, pas
                    // l'audit d'origine.
                    if (t.Gate != "continu")
                        t.Pos = a.transform.position;
                    if (string.IsNullOrEmpty(t.Gate)
                        && t.Scene.StartsWith("T3Mines"))
                        GatesMinesT3.Restaurer(
                            new[] { 10, 20, 30, 40 });
                    if (string.IsNullOrEmpty(t.Gate)
                        && t.Scene.StartsWith("T4"))
                        LeverFlagsT4Qa();
                    PlacerApproche(a);
                    if (t.Gate == "continu")
                    {
                        // One real crossing each way through
                        // south gate, no teleport expected.
                        bool versAbords = t.Nom == "portail_abords";
                        _depart = new Vector3(0f, 1.4f,
                            versAbords ? -38f : -68f);
                        _depart.y = HauteurApproche(
                            _depart, 1.2f) + 0.25f;
                        _cibleMarche = new Vector3(0f,
                            _depart.y, versAbords ? -68f : -38f);
                        _joueur.Moteur.Teleporter(_depart);
                        Vector3 vers = _cibleMarche - _depart;
                        vers.y = 0f; vers.Normalize();
                        _joueur.transform.rotation =
                            Quaternion.LookRotation(vers);
                        if (_rig != null)
                            _rig.CadrerYawInitial(
                                Mathf.Atan2(vers.x, vers.z)
                                * Mathf.Rad2Deg);
                    }
                    _sceneAvant = SceneManager
                        .GetActiveScene().name;
                    _posAvant = _joueur.transform.position;
                    Capture(t.Scene + "-" + t.Nom + "-depart");
                    Log("MARCHE depart " + t.Scene + "/" + t.Nom +
                        " approche=" + F(_depart) +
                        " ancrage=" + F(a.transform.position) +
                        " gate=" + (t.Gate == ""
                            ? "aucune" : t.Gate) +
                        " camera=" + CameraInfo());
                    Phase = 2;
                    DebutPhase = EditorApplication.timeSinceStartup;
                    Attendre(0.6);
                    break;
                }
                case 2:
                {
                    if (!ReprendreJoueur())
                    {
                        if (ecoule > 30)
                        {
                            Resultat(t, "ECHEC",
                                "joueur absent pendant marche");
                            Phase = 9; Attendre(0.5);
                        }
                        else Attendre(0.5);
                        break;
                    }
                    Vector3 pos = _joueur.transform.position;
                    string scene = SceneManager
                        .GetActiveScene().name;
                    bool ascenseur = t.Nom.StartsWith(
                        "portail_ascenseur_");
                    if (ArriveeAtteinte(t, pos, scene)
                        && !ascenseur)
                    {
                        _joueur.Moteur.DefinirIntention(
                            Vector3.zero, false, false);
                        Phase = 3;
                        DebutPhase =
                            EditorApplication.timeSinceStartup;
                        Attendre(3.0);
                        break;
                    }
                    // Marche vers le centre puis au-dela.
                    Vector3 dir = _cibleMarche - pos;
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 0.04f)
                    {
                        dir.Normalize();
                        _joueur.Moteur.DefinirIntention(
                            dir, false, false);
                        if (_joueur.Anim != null)
                        {
                            _joueur.Anim.Moving =
                                _joueur.Moteur.VitesseHorizontale
                                > 0.35f;
                            _joueur.Anim.VitesseHorizontale =
                                _joueur.Moteur.VitesseHorizontale;
                            _joueur.Anim.FaceTowards(dir);
                        }
                        if (_rig != null)
                            _rig.CadrerYawInitial(
                                Mathf.Atan2(dir.x, dir.z)
                                * Mathf.Rad2Deg);
                    }
                    float distCentre = Vector2.Distance(
                        new Vector2(pos.x, pos.z),
                        new Vector2(t.Pos.x, t.Pos.z));
                    bool auCentre = distCentre < 1.6f;
                    // Cage ascenseur : le joueur legitime reste
                    // devant la grille, a ~2 m de l'ancrage.
                    if (ascenseur && distCentre < 2.7f
                        && ecoule > 4)
                    {
                        // Ascenseur : aucun transport en marchant,
                        // voyage par E (DemanderVoyage surface).
                        Capture(t.Scene + "-" + t.Nom +
                                "-ascenseur-prompt");
                        AscenseurMinesT3 hook = null;
                        float hookDist = float.MaxValue;
                        foreach (var h in UnityEngine.Object
                                     .FindObjectsByType<
                                         AscenseurMinesT3>(
                                         FindObjectsSortMode.None))
                        {
                            float d = Vector3.Distance(
                                h.transform.position, pos);
                            if (d < hookDist)
                            { hookDist = d; hook = h; }
                        }
                        bool demande = hook != null
                            && hook.DemanderVoyage(0);
                        Log("MARCHE ascenseur " + t.Nom +
                            " marche sans transport, " +
                            "DemanderVoyage(0)=" + demande);
                        EtatTest = "ascenseur-e";
                        Phase = 3;
                        DebutPhase =
                            EditorApplication.timeSinceStartup;
                        Attendre(4.0);
                        break;
                    }
                    if (!string.IsNullOrEmpty(t.Gate)
                        && t.Gate != "continu" && !ascenseur
                        && !_gateLeveeQa
                        && ((auCentre && ecoule > 5)
                            || (distCentre < 4.4f
                                && ecoule > 8)))
                    {
                        string toast = TexteToastVisible();
                        Capture(t.Scene + "-" + t.Nom +
                                "-gate-fermee");
                        Log("MARCHE gate fermee " + t.Scene +
                            "/" + t.Nom + " gate=" + t.Gate +
                            " toast='" + toast + "'");
                        EtatTest = string.IsNullOrEmpty(toast)
                            ? "gate-sans-message-visible"
                            : "gate-message-visible";
                        var a = TrouverAncrage(t);
                        if (a != null) LeverGateQa(a);
                        Phase = 4;
                        DebutPhase =
                            EditorApplication.timeSinceStartup;
                        Attendre(0.3);
                        break;
                    }
                    // Barriere physique sans gate declaree
                    // (bas_e49 bloque a 2 m du centre) : apres
                    // preuve du blocage, lever en memoire QA
                    // et refaire le passage a pied.
                    if (!_gateLeveeQa && !ascenseur
                        && t.Gate != "continu"
                        && distCentre < 3.2f && ecoule > 9)
                    {
                        Capture(t.Scene + "-" + t.Nom +
                                "-barriere");
                        Log("MARCHE barriere " + t.Scene + "/"
                            + t.Nom + " distCentre=" + F(distCentre));
                        EtatTest = "barriere-levee-qa";
                        var a2 = TrouverAncrage(t);
                        if (a2 != null) LeverGateQa(a2);
                        Phase = 4;
                        DebutPhase =
                            EditorApplication.timeSinceStartup;
                        Attendre(0.3);
                        break;
                    }
                    if (ecoule > (t.Gate == "continu" ? 25 : 16))
                    {
                        Capture(t.Scene + "-" + t.Nom + "-echec");
                        Resultat(t, "ECHEC",
                            "timeout scene=" + scene +
                            " pos=" + F(pos) +
                            " attendue=" + SceneAttendue(t));
                        Phase = 9; Attendre(0.5);
                    }
                    else Attendre(0.12);
                    _posAvant = pos;
                    break;
                }
                case 4:
                {
                    // Retour QA a l'approche, gate levee en
                    // memoire; second passage marche reel.
                    // Si le trigger a deja transporte pendant
                    // l'attente, ne surtout pas re-teleporter
                    // le joueur d'arrivee aux coordonnees
                    // d'approche de la scene source (chute
                    // Falaises / Crypte 2026-12-19).
                    if (SceneManager.GetActiveScene().name
                        != t.Scene)
                    {
                        Phase = 3;
                        DebutPhase =
                            EditorApplication.timeSinceStartup;
                        Attendre(3.0);
                        break;
                    }
                    if (!ReprendreJoueur()) { Attendre(0.5); break; }
                    _joueur.Moteur.DefinirIntention(
                        Vector3.zero, false, false);
                    _joueur.Moteur.Teleporter(_depart);
                    Vector3 vers = _cibleMarche - _depart;
                    vers.y = 0f; vers.Normalize();
                    _joueur.transform.rotation =
                        Quaternion.LookRotation(vers);
                    Phase = 5;
                    DebutPhase =
                        EditorApplication.timeSinceStartup;
                    Attendre(2.6);
                    break;
                }
                case 5:
                    Phase = 2;
                    DebutPhase = EditorApplication.timeSinceStartup;
                    Attendre(0.2);
                    break;
                case 3:
                {
                    // Arrivee + stabilite (pas de rebond).
                    if (!ReprendreJoueur())
                    {
                        if (ecoule > 15)
                        {
                            Resultat(t, "ECHEC",
                                "joueur absent a l'arrivee");
                            Phase = 9; Attendre(0.5);
                        }
                        else Attendre(0.5);
                        break;
                    }
                    _joueur.Moteur.DefinirIntention(
                        Vector3.zero, false, false);
                    Vector3 pos = _joueur.transform.position;
                    string scene = SceneManager
                        .GetActiveScene().name;
                    string attendue = EtatTest == "ascenseur-e"
                        ? "T2Crypte" : SceneAttendue(t);
                    bool ok = t.Gate == "continu"
                        ? ArriveeAtteinte(t, pos, scene)
                        : scene == attendue
                          || (attendue == t.Scene
                              && ArriveeAtteinte(t, pos, scene));
                    string spawnInfo = "";
                    float distSpawnMin = float.MaxValue;
                    foreach (var a in UnityEngine.Object
                                 .FindObjectsByType<
                                     PointAncrageMonde>(
                                     FindObjectsSortMode.None))
                        if (a.Nom == t.Spawn)
                        {
                            float dSpawn = Vector3.Distance(
                                pos, a.transform.position);
                            if (dSpawn < distSpawnMin)
                                distSpawnMin = dSpawn;
                            spawnInfo = "distSpawn=" + F(dSpawn);
                        }
                    // Scene arrivee mais placement spawn pas
                    // encore applique (Falaises 2026-12-19 :
                    // joueur en chute a 193 m du spawn apres
                    // 3 s) : attendre la stabilisation, puis
                    // echouer si toujours loin du spawn.
                    if (ok && scene == attendue
                        && t.Gate != "continu"
                        && EtatTest != "ascenseur-e"
                        && distSpawnMin != float.MaxValue
                        && distSpawnMin > 6f && ecoule < 14)
                    { Attendre(0.5); break; }
                    if (ok && distSpawnMin != float.MaxValue
                        && distSpawnMin > 6f
                        && EtatTest != "ascenseur-e"
                        && t.Gate != "continu")
                        ok = false;
                    Capture(t.Scene + "-" + t.Nom + "-arrivee");
                    Resultat(t, ok ? "OK" : "ECHEC",
                        "scene=" + scene + " attendue=" +
                        attendue + " pos=" + F(pos) + " " +
                        spawnInfo + " etat=" + EtatTest +
                        (_gateLeveeQa
                            ? " transport-gate-levee-qa" : ""));
                    Phase = 9; Attendre(0.6);
                    break;
                }
                case 9:
                {
                    // Ordre deterministe = ordre audit.tsv.
                    // Le chainage par scene d'arrivee creait
                    // doublons et oublis apres rechargement de
                    // domaine (marche 2026-12-19 : 138 uniques
                    // sur 167 lignes).
                    Index++; Phase = 0;
                    _joueur = null; _rig = null;
                    Attendre(0.5);
                    break;
                }
            }
        }

        static void Terminer(string raison)
        {
            EditorApplication.update -= Tick;
            Actif = false;
            if (EditorApplication.isPlaying)
                EditorApplication.isPlaying = false;
            Log("BILAN QA portails Flyff " + raison);
            RestaurerGameView();
            EditorApplication.delayCall += () =>
            {
                string retour = SceneRetour;
                if (!string.IsNullOrEmpty(retour)
                    && File.Exists(Path.Combine(Racine, retour)))
                    EditorSceneManager.OpenScene(retour,
                        OpenSceneMode.Single);
                else
                    EditorSceneManager.OpenScene(
                        "Assets/Scenes/PortComplet/T5Accueil.unity",
                        OpenSceneMode.Single);
            };
        }
    }
}
