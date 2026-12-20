// Aubelia Online — T2 Intégration, outil QA (2026-12-15).
// Menu Aubelia > T1 > QA tournée forêt falaises crypte captures : EN PLAY
// SEULEMENT, séquence automatique de points de vue ville + Abords
// (place sud/nord/est/ouest, rues auberge/forge/sud, porte sud des
// deux côtés, entrée/croisement/centre des Abords, packs, camp des
// maîtres, camp gobelins, pont, lisière, sortie forêt). À chaque
// point : téléportation propre du JoueurT1 via
// MoteurPhysiquePersonnage.Teleporter (CharacterController désactivé/
// réactivé par le moteur, vélocité remise à zéro — jamais de
// transform.position direct), orientation caméra via l'API publique
// CameraRig.CadrerYawInitial (snap pivot/yaw au frame suivant, preset
// pitch/distance/FOV du joueur inchangés), attente de stabilisation
// (au sol, vitesse faible, yaw caméra atteint, délai minimal), puis
// capture PNG au nom unique horodaté dans
// Captures/tournee-t2-qa-AAAAMMJJ-HHMMSS/ (à la racine du projet, même
// convention que CaptureAubelia/UiAudioDemoBootstrap) + journal.txt
// (position cible/réelle, yaw demandé/réel, pitch, distance, fichier).
// À la fin (ou annulation) : joueur et caméra restaurés à leur état
// d'origine. Si Play s'arrête pendant la tournée, elle est annulée
// proprement (journal partiel conservé, rien à restaurer : la scène
// Play est détruite par Unity).
//
// Positions : ancrages PointAncrageMonde EN SCÈNE d'abord (les
// placements de Dave font foi), repli sur les données
// repli coordonnées T2 si l'ancrage est absent.
// Points packs décalés de ~10-12 m du centre du pack : hors rayon
// d'aggro maximal T1 (gobelin 8,5 m, pack en anneau de 2,2 m) pour
// ne pas déclencher de combat pendant la tournée.
// Outil QA editor-only : aucun design, aucun asset, aucune écriture
// dans la scène. Unity absent de la VM : jamais exécuté ici, verdict
// Play sur le PC de Dave.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.Physique;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T2;
using UnityEngine.SceneManagement;

namespace Aubelia.PortComplet.IntegrationT2.Editor
{
    public static class TourneeQaT2
    {
        // Un point de vue : où poser le joueur, vers quoi regarder.
        // Ancrage + décalage (repli = position monde si ancrage absent) ;
        // le regard vise un second ancrage (ou une position monde), le
        // yaw caméra en est déduit — cadrage garanti même si Dave a
        // déplacé l'ancrage dans l'éditeur.
        sealed class PointDeVue
        {
            public string Slug;
            public string Ancrage;        // null = RepliPos directement
            public Vector3 Decalage;
            public Vector3 RepliPos;
            public string AncrageRegard;  // null = RegardPos directement
            public Vector3 DecalageRegard;
            public Vector3 RegardPos;
            public string Note;
        }

        static PointDeVue P(string slug, string ancrage, Vector3 decalage,
                            Vector3 repli, string ancrageRegard,
                            Vector3 decalageRegard, Vector3 regard,
                            string note)
            => new PointDeVue
            {
                Slug = slug, Ancrage = ancrage, Decalage = decalage,
                RepliPos = repli, AncrageRegard = ancrageRegard,
                DecalageRegard = decalageRegard, RegardPos = regard,
                Note = note,
            };

        static Vector3 V(float x, float z) => new Vector3(x, 0f, z);

        // Ordre de tournée = progression ville -> porte sud -> Abords
        // nord -> sud (aucun aller-retour, comme la trame de quêtes).
        static PointDeVue[] Points => PointsPourScene();

        static PointDeVue Q(string slug, float x, float y, float z,
                            float rx, float rz, string note)
            => P(slug, null, V(0f, 0f), new Vector3(x, y, z),
                 null, V(0f, 0f), V(rx, rz), note);

        static PointDeVue[] PointsPourScene()
        {
            string scene = SceneManager.GetActiveScene().name;
            if (scene.Contains("Falaises")) return new[]
            {
                Q("01-falaises-entree", -52,1,0, -38,0, "entrée ouest, terrasse basse"),
                Q("02-falaises-loups-nw", -44,2,13, -38,20, "clairière nord-ouest hors aggro"),
                Q("03-falaises-dryades-sw", -42,2,-17, -36,-24, "clairière sud-ouest"),
                Q("04-falaises-centre-nord", -5,5,17, 2,24, "plateau centre-nord"),
                Q("05-falaises-pont-corniche-ouest", 12,5,-4, 22,-4, "gorge et pont principal"),
                Q("06-falaises-pont-corniche-est", 32,7,-4, 22,-4, "retour pont, gorge"),
                Q("07-falaises-pont-nord", 14,7,22, 24,22, "second pont route sommet"),
                Q("08-falaises-steles", 34,11,23, 34,32, "stèles élémentaires"),
                Q("09-falaises-sommet-sud", 44,11,12, 44,26, "arène sommet depuis sud, hors boss"),
                Q("10-falaises-sommet-est", 54,11,26, 44,26, "arène et source brume"),
                Q("11-falaises-sommet-nord", 44,14,35, 44,26, "arène regard sud"),
                Q("12-falaises-sud-est", 34,7,-31, 44,-24, "terrasse sud-est"),
            };
            if (scene.Contains("Crypte")) return new[]
            {
                Q("01-crypte-entree", 0,0,-23, 0,-12, "vestibule sud"),
                Q("02-crypte-aile-ouest", -18,0,-16, -32,-16, "aile ouest rats"),
                Q("03-crypte-aile-est", 18,0,-16, 32,-16, "aile est rats"),
                Q("04-crypte-couloir", 0,0,-4, 0,10, "couloir central vers seuil"),
                Q("05-crypte-ouest-nord", -20,0,4, -32,4, "aile ouest nord"),
                Q("06-crypte-est-nord", 20,0,4, 32,4, "aile est nord"),
                Q("07-crypte-seuil", 0,0,2, 0,20, "braseros seuil et salle du coeur"),
                Q("08-crypte-arene-sud", 0,0,5, 0,24, "arène dégagée Veilleur"),
                Q("09-crypte-arene-ouest", -16,0,14, 0,24, "arène regard est"),
                Q("10-crypte-arene-est", 16,0,14, 0,24, "arène regard ouest"),
                Q("11-crypte-alcove-ouest", -26,0,24, -38,24, "alcôve nord-ouest"),
                Q("12-crypte-porte-mines", 28,0,20, 40,28, "porte Mines scellée"),
            };
            return new[]
            {
                Q("01-foret-entree", -52,0,1, -38,4, "entrée ouest chemin principal"),
                Q("02-foret-loups-ouest", -38,0,7, -38,17, "clairière loups ouest hors aggro"),
                Q("03-foret-dryades-centre", -8,0,-27, -8,-17, "clairière centre-sud"),
                Q("04-foret-boss-sud", 0,0,17, 0,28, "clairière araignée canopées"),
                Q("05-foret-pont-ouest", 22,0,8, 33,8, "pont rivière depuis ouest"),
                Q("06-foret-pont-est", 44,0,8, 33,8, "pont et camp depuis est"),
                Q("07-foret-gue", 22,0,-14, 33,-14, "gué pierres plates"),
                Q("08-foret-vanne", 23,0,21, 33,30, "écluse intégrée canal z=30, plateforme/volant rive ouest, canal+tunnel NW"),
                Q("09-foret-cascade", 25,0,26, 36,35, "cascade nord-est"),
                Q("10-foret-camp", 42,0,2, 51,10, "camp ruiné rive est"),
                // Nuit2 iteration2 : avant (50,11) = dans le camp, a 1 m
                // du feu/brasero (49,11), PNJ marchand/cartographe/
                // bibliothecaire autour, lumiere plein cadre et camera
                // forcee au plancher. Point honnete sur le chemin de la
                // montee, a l'est du camp, regard portail (62,12) :
                // meme vue, hors brasero/PNJ, aucun degagement truque.
                Q("11-foret-portail-falaises", 56.5f,0,11, 65,12, "montée Falaises depuis le chemin, est du camp"),
                Q("12-foret-raccourci", -40,0,-28, -54,-38, "raccourci sud-ouest"),
            };
        }

        const float DelaiMinStabilisation = 0.9f;  // s réelles min/point
        const float DelaiMaxStabilisation = 4f;    // capture quand même après
        const float DelaiMaxCapture = 6f;          // écriture PNG par Unity
        const float HauteurPose = 0.25f;           // au-dessus du sol détecté

        enum Phase { Stabilisation, Capture }

        static bool _enCours;
        static Phase _phase;
        static int _index;
        static double _debutPhase;      // EditorApplication.timeSinceStartup
        static string _dossier;         // Captures/tournee-t2-qa-... absolu
        static string _fichierEnCours;  // PNG attendu (phase Capture)
        static long _tailleVue;         // stabilité d'écriture du PNG
        static JoueurT1 _joueur;
        static CameraRig _rig;
        static Vector3 _posOrigine;
        static Quaternion _rotOrigine;
        static float _yawOrigine;
        static bool _joueurEtaitActif;
        static Vector3 _ciblePoint;     // position demandée du point courant
        static float _yawPoint;         // yaw demandé du point courant
        static readonly List<string> _avertissements = new List<string>();

        [MenuItem("Aubelia/T2/QA tournée zone courante captures")]
        static void Lancer()
        {
            if (_enCours) return;
            if (!EditorApplication.isPlaying)
            {
                Debug.LogWarning("[T2/QA tournée] Play seulement : lance " +
                    "la scène T2 en Play, puis relance ce menu.");
                return;
            }
            if (EditorApplication.isPaused)
            {
                Debug.LogWarning("[T2/QA tournée] Play est en pause : " +
                    "reprends la lecture avant la tournée.");
                return;
            }
            _joueur = UnityEngine.Object.FindFirstObjectByType<JoueurT1>();
            _rig = UnityEngine.Object.FindFirstObjectByType<CameraRig>();
            if (_joueur == null || _joueur.Moteur == null)
            {
                Debug.LogError("[T2/QA tournée] JoueurT1 introuvable en " +
                    "Play (scène T2 complète ? le bootstrap pose le " +
                    "joueur au Start) : tournée annulée.");
                return;
            }
            if (_rig == null)
            {
                Debug.LogError("[T2/QA tournée] CameraRig introuvable " +
                    "en Play : tournée annulée.");
                return;
            }

            string horodatage = DateTime.Now.ToString(
                "yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            // Racine du projet = parent de Assets (convention Captures/).
            _dossier = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "Captures",
                "tournee-t2-qa-" + horodatage));
            Directory.CreateDirectory(_dossier);

            _posOrigine = _joueur.transform.position;
            _rotOrigine = _joueur.transform.rotation;
            _yawOrigine = _rig.yawDeg;
            _joueurEtaitActif = _joueur.enabled;
            // Entrées joueur coupées pendant la tournée (pas de
            // déplacement/attaque parasite) ; le moteur physique et
            // l'animateur sprite restent actifs (gravité, pose idle).
            _joueur.enabled = false;

            Journaliser("Tournée QA T2 zone courante — " +
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss",
                    CultureInfo.InvariantCulture) +
                " — " + Points.Length + " points, dossier " + _dossier);
            Journaliser("Origine joueur " + Fmt(_posOrigine) +
                ", yaw caméra " + Fmt(_yawOrigine) + "°, pitch " +
                Fmt(_rig.pitchDeg) + "°, distance " + Fmt(_rig.distance) +
                " m (preset du joueur conservé).");

            _enCours = true;
            _index = -1;
            EditorApplication.update += Tick;
            EditorApplication.playModeStateChanged += SurChangementPlay;
            Debug.Log("[T2/QA tournée] Départ : " + Points.Length +
                " points de vue, captures dans " + _dossier);
            PointSuivant();
        }

        [MenuItem("Aubelia/T2/QA tournée zone courante captures", true)]
        static bool ValiderLancer()
            => EditorApplication.isPlaying && !_enCours;

        [MenuItem("Aubelia/T2/QA tournée — annuler")]
        static void AnnulerMenu()
        {
            if (_enCours) Terminer("annulée par le menu", restaurer: true);
        }

        [MenuItem("Aubelia/T2/QA tournée — annuler", true)]
        static bool ValiderAnnuler() => _enCours;

        static void SurChangementPlay(PlayModeStateChange etat)
        {
            // Play s'arrête : la scène Play va être détruite, rien à
            // restaurer ; on coupe la machine à états et on garde le
            // journal partiel.
            if (etat == PlayModeStateChange.ExitingPlayMode && _enCours)
                Terminer("annulée : Play arrêté", restaurer: false);
        }

        static void Tick()
        {
            if (!_enCours) return;
            if (!EditorApplication.isPlaying || _joueur == null ||
                _rig == null)
            {
                Terminer("annulée : Play arrêté ou objets détruits",
                    restaurer: false);
                return;
            }
            double ecoule = EditorApplication.timeSinceStartup - _debutPhase;
            if (_phase == Phase.Stabilisation) TickStabilisation(ecoule);
            else TickCapture(ecoule);
        }

        static void PointSuivant()
        {
            _index++;
            if (_index >= Points.Length)
            {
                Terminer("terminée", restaurer: true);
                return;
            }
            var point = Points[_index];
            _avertissements.Clear();

            Vector3 pos = PositionAncrage(point.Ancrage, point.RepliPos)
                          + point.Decalage;
            Vector3 regard = PositionAncrage(point.AncrageRegard,
                                 point.RegardPos) + point.DecalageRegard;
            pos.y = HauteurSol(pos);
            _ciblePoint = pos;

            Vector3 dir = regard - pos; dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f)
            {
                _avertissements.Add("regard confondu avec la position, " +
                    "yaw conservé");
                _yawPoint = _rig.yawDeg;
                dir = Quaternion.Euler(0f, _yawPoint, 0f) * Vector3.forward;
            }
            else
            {
                dir.Normalize();
                // Convention CameraRig : yaw 0 = caméra au sud du joueur,
                // regard vers le nord (+Z) ; yaw = atan2(dx, dz).
                _yawPoint = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            }

            // Téléportation propre : le moteur désactive/réactive le
            // CharacterController et remet vélocité/impulsions à zéro.
            _joueur.Moteur.Teleporter(pos + Vector3.up * HauteurPose);
            _joueur.transform.rotation =
                Quaternion.LookRotation(dir, Vector3.up);
            if (_joueur.Anim != null)
            {
                _joueur.Anim.Moving = false;
                _joueur.Anim.VitesseHorizontale = 0f;
                _joueur.Anim.VitesseVerticale = 0f;
                _joueur.Anim.EnLAir = false;
                _joueur.Anim.FaceTowards(dir);
            }
            // API publique : snap yaw + pivot au prochain LateUpdate,
            // preset pitch/distance/FOV inchangés.
            _rig.CadrerYawInitial(_yawPoint);

            _phase = Phase.Stabilisation;
            _debutPhase = EditorApplication.timeSinceStartup;
            Debug.Log("[T2/QA tournée] " + (_index + 1) + "/" +
                Points.Length + " " + point.Slug + " -> " + Fmt(pos) +
                ", yaw " + Fmt(_yawPoint) + "°");
        }

        static void TickStabilisation(double ecoule)
        {
            bool delaiMin = ecoule >= DelaiMinStabilisation;
            bool auSol = _joueur.Moteur.AuSol;
            bool immobile = _joueur.Moteur.VitesseHorizontale < 0.35f;
            bool yawAtteint = Mathf.Abs(Mathf.DeltaAngle(
                _rig.yawDeg, _yawPoint)) < 1.5f;
            if (delaiMin && auSol && immobile && yawAtteint)
            {
                Capturer();
                return;
            }
            if (ecoule < DelaiMaxStabilisation) return;
            // Ne jamais bloquer la tournée : capture quand même, défaut
            // nommé au journal (pente, eau, collision caméra...).
            if (!auSol) _avertissements.Add("pas au sol après " +
                Fmt(DelaiMaxStabilisation) + " s (état " +
                _joueur.Moteur.Etat + ")");
            if (!immobile) _avertissements.Add("vitesse horizontale " +
                Fmt(_joueur.Moteur.VitesseHorizontale) + " m/s");
            if (!yawAtteint) _avertissements.Add("yaw caméra " +
                Fmt(_rig.yawDeg) + "° au lieu de " + Fmt(_yawPoint) + "°");
            Capturer();
        }

        static void Capturer()
        {
            var point = Points[_index];
            string nom = point.Slug + "-" + DateTime.Now.ToString(
                "HHmmss-fff", CultureInfo.InvariantCulture) + ".png";
            _fichierEnCours = Path.Combine(_dossier, nom);
            _tailleVue = -1;
            // Écriture asynchrone en fin de frame par Unity ; on attend
            // le fichier complet avant le point suivant.
            ScreenCapture.CaptureScreenshot(_fichierEnCours);
            _phase = Phase.Capture;
            _debutPhase = EditorApplication.timeSinceStartup;
        }

        static void TickCapture(double ecoule)
        {
            long taille = -1;
            try
            {
                var info = new FileInfo(_fichierEnCours);
                if (info.Exists) taille = info.Length;
            }
            catch (IOException) { /* fichier en cours d'écriture */ }

            // Complet = taille > 0 et stable entre deux ticks espacés.
            if (taille > 0 && taille == _tailleVue && ecoule > 0.3)
            {
                JournaliserPoint(Path.GetFileName(_fichierEnCours));
                PointSuivant();
                return;
            }
            if (taille > 0) _tailleVue = taille;
            if (ecoule < DelaiMaxCapture) return;
            _avertissements.Add("PNG non confirmé après " +
                Fmt(DelaiMaxCapture) + " s : " + _fichierEnCours);
            JournaliserPoint(Path.GetFileName(_fichierEnCours) +
                " (non confirmé)");
            PointSuivant();
        }

        static void JournaliserPoint(string fichier)
        {
            var point = Points[_index];
            Vector3 reelle = _joueur.transform.position;
            float ecart = Vector2.Distance(
                new Vector2(reelle.x, reelle.z),
                new Vector2(_ciblePoint.x, _ciblePoint.z));
            if (ecart > 1.5f)
                _avertissements.Add("position réelle écartée de " +
                    Fmt(ecart) + " m de la cible (collision/pente ?)");
            string ligne = (_index + 1).ToString("00",
                    CultureInfo.InvariantCulture) + " " + point.Slug +
                " | cible " + Fmt(_ciblePoint) +
                " | réelle " + Fmt(reelle) +
                " | yaw demandé " + Fmt(_yawPoint) + "° réel " +
                Fmt(_rig.yawDeg) + "°" +
                " | pitch " + Fmt(_rig.pitchDeg) + "° distance " +
                Fmt(_rig.distance) + " m" +
                // Distance camera REELLE (collision comprise), pas le
                // preset : sans elle le journal de nuit2 annoncait
                // 15 m sur la capture foret11 effondree au plancher.
                " | caméra réelle " + Fmt(Vector3.Distance(
                    _rig.transform.position, reelle)) + " m à " +
                Fmt(_rig.transform.position) +
                // Degagement reellement applique (nuit2 iteration3) :
                // foret 11, le gagnant -24/+24 ne passait qu'a 1,4 cm
                // du mur est du camp ; sans ces offsets au journal, un
                // effondrement reste inexplique. Attendu 0/0 en terrain
                // degage, distance collision = preset.
                " | dégagement yaw " + Fmt(_rig.DegagementYawDeg) +
                "° pitch +" + Fmt(_rig.DegagementPitchDeg) +
                "° distance collision " + Fmt(_rig.DistanceCollision) +
                " m" +
                " | " + fichier +
                " | " + point.Note +
                (_avertissements.Count > 0
                    ? " | AVERTISSEMENTS : " +
                      string.Join(" ; ", _avertissements)
                    : "");
            Journaliser(ligne);
            Debug.Log("[T2/QA tournée] Capture " + ligne);
        }

        static void Terminer(string raison, bool restaurer)
        {
            if (!_enCours) return;
            _enCours = false;
            EditorApplication.update -= Tick;
            EditorApplication.playModeStateChanged -= SurChangementPlay;

            if (restaurer && _joueur != null && _rig != null &&
                EditorApplication.isPlaying)
            {
                _joueur.Moteur.Teleporter(_posOrigine);
                _joueur.transform.rotation = _rotOrigine;
                _rig.CadrerYawInitial(_yawOrigine);
                _joueur.enabled = _joueurEtaitActif;
            }
            Journaliser("Tournée " + raison + " après " +
                Math.Max(0, _index) + " point(s) commencé(s). Dossier : " +
                _dossier);
            Debug.Log("[T2/QA tournée] " + raison + ". Captures + " +
                "journal.txt dans " + _dossier +
                (restaurer ? " ; joueur et caméra restaurés." : "."));
            _joueur = null;
            _rig = null;
        }

        // Ancrage en scène d'abord (placements de Dave), sinon données
        // T1 (Monde puis Intégration), sinon repli du point.
        static Vector3 PositionAncrage(string nom, Vector3 repli)
        {
            if (string.IsNullOrEmpty(nom)) return repli;
            foreach (var a in UnityEngine.Object
                         .FindObjectsByType<PointAncrageMonde>(
                             FindObjectsSortMode.None))
                if (a.Nom == nom) return a.transform.position;
            return repli;
        }

        // Sol sous le point : raycast descendant en ignorant les
        // colliders du joueur et les triggers (portails, zones).
        static float HauteurSol(Vector3 pos)
        {
            var hits = Physics.RaycastAll(pos + Vector3.up * 8f,
                Vector3.down, 40f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            float meilleur = float.NegativeInfinity;
            foreach (var hit in hits)
            {
                Transform t = hit.collider.transform;
                if (_joueur != null &&
                    (t == _joueur.transform ||
                     t.IsChildOf(_joueur.transform)))
                    continue;
                // Le sol le plus haut sous le point de pose (toit/prop
                // haut écarté : on reste sous pos.y + 2 m).
                if (hit.point.y <= pos.y + 3f && hit.point.y > meilleur)
                    meilleur = hit.point.y;
            }
            return float.IsNegativeInfinity(meilleur) ? pos.y : meilleur;
        }

        static void Journaliser(string ligne)
        {
            try
            {
                File.AppendAllText(Path.Combine(_dossier, "journal.txt"),
                    ligne + Environment.NewLine);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[T2/QA tournée] Journal illisible : " +
                    e.Message);
            }
        }

        static string Fmt(Vector3 v)
            => "(" + Fmt(v.x) + ", " + Fmt(v.y) + ", " + Fmt(v.z) + ")";

        static string Fmt(float f)
            => f.ToString("0.00", CultureInfo.InvariantCulture);
    }
}
