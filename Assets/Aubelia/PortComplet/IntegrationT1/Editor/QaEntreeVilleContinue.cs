// Aubelia Online — QA entrée ville continue (Dave, 2026-12-17).
// Marche réelle aller-retour porte sud <-> Abords, sans téléport
// d'approche après la pose QA initiale : échantillons de position,
// détection de tout saut, captures aux seuils, absence de rond
// ville-Abords et du deuxième portail. Editor-only, aucune
// écriture de scène ; sauvegarde protégée en lecture seule par le
// protocole PC pendant la tournée.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.IntegrationArt;

namespace Aubelia.PortComplet.IntegrationT1.Editor
{
    [InitializeOnLoad]
    public static class QaEntreeVilleContinue
    {
        static string Flag => Path.GetFullPath(Path.Combine(
            Application.dataPath, "..", "Captures",
            "qa-entree-ville-continue-flag.txt"));

        static bool _enCours, _pose, _retour, _termine;
        static bool _redirectionFaite;
        static double _debut, _dernierEchantillon, _dernierJournal;
        static string _dossier;
        static JoueurT1 _joueur;
        static CameraRig _rig;
        static Vector3 _precedente;
        static float _plusGrandPas, _distanceMarchee;
        static float _yMin, _yMax;
        static int _echantillons, _sauts;
        static readonly List<string> _journal = new List<string>();
        static readonly HashSet<string> _captures =
            new HashSet<string>();
        static string _zoneAller, _zoneRetour;

        static QaEntreeVilleContinue()
        {
            EditorApplication.update += Tick;
        }

        [MenuItem("Aubelia/T1/QA entrée ville continue (marche Play)")]
        public static void MenuLancer()
        {
            if (!EditorApplication.isPlaying)
            {
                DemarrerBatch();
                return;
            }
            Lancer();
        }

        /// <summary>Batch/GUI sans dialogue : ouvre T1VilleAbords,
        /// entre en Play, marche aller-retour, journal + captures
        /// dans Captures/qa-entree-ville-continue-&lt;horodatage&gt;,
        /// puis sort du Play et rouvre T5Accueil pour Dave.</summary>
        public static void DemarrerBatch()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Flag));
            File.WriteAllText(Flag, "1");
            EditorSceneManager.OpenScene(
                "Assets/Scenes/PortComplet/T1VilleAbords.unity",
                OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        static void Lancer()
        {
            if (_enCours) return;
            _enCours = true;
            _pose = false;
            _retour = false;
            _termine = false;
            _redirectionFaite = false;
            _joueur = null;
            _rig = null;
            _plusGrandPas = 0f;
            _yMin = float.MaxValue;
            _yMax = float.MinValue;
            _distanceMarchee = 0f;
            _echantillons = 0;
            _sauts = 0;
            _zoneAller = "";
            _zoneRetour = "";
            _journal.Clear();
            _captures.Clear();
            _dossier = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "Captures",
                "qa-entree-ville-continue-" +
                DateTime.Now.ToString("yyyyMMdd-HHmmss",
                    CultureInfo.InvariantCulture)));
            Directory.CreateDirectory(_dossier);
            _debut = EditorApplication.timeSinceStartup;
            _dernierEchantillon = 0;
            _dernierJournal = 0;
            Journal("QA entrée ville continue, dossier " + _dossier);
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying)
            {
                if (_termine)
                {
                    _termine = false;
            _redirectionFaite = false;
                    try
                    {
                        EditorSceneManager.OpenScene(
                            "Assets/Scenes/PortComplet/T5Accueil.unity",
                            OpenSceneMode.Single);
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning("[QA entrée ville] " +
                            "réouverture T5Accueil impossible: " +
                            e.Message);
                    }
                }
                return;
            }
            if (!_enCours)
            {
                if (!File.Exists(Flag)) return;
                try { File.Delete(Flag); } catch { }
                Lancer();
            }
            double maintenant = EditorApplication.timeSinceStartup;
            double ecoule = maintenant - _debut;
            if (!Reprendre())
            {
                if (ecoule > 25) Terminer(false,
                    "joueur/rig absent");
                return;
            }
            if (SceneManager.GetActiveScene().name != "T1VilleAbords")
            {
                // La sauvegarde de Dave peut rediriger Play en
                // foret : on charge T1 une fois, la pose QA suit.
                if (!_redirectionFaite && ecoule > 4)
                {
                    _redirectionFaite = true;
                    Journal("redirection Play " +
                        SceneManager.GetActiveScene().name +
                        " -> T1VilleAbords");
                    _joueur = null;
                    _rig = null;
                    PortailsInterieursArt.DemanderChargement(
                        "ville", "spawn_devant_taverne");
                    _debut = maintenant;
                    return;
                }
                if (ecoule > 25) Terminer(false,
                    "scène inattendue " +
                    SceneManager.GetActiveScene().name);
                return;
            }
            if (!_pose)
            {
                if (ecoule < 3.0) return; // assemblage + runtime
                VerifierAbsenceRond();
                Vector3 depart = new Vector3(0f, 0f, -36f);
                depart.y = HauteurSol(depart.x, depart.z) + 0.25f;
                _joueur.Moteur.Teleporter(depart); // pose QA seulement
                _precedente = depart;
                _pose = true;
                _debut = maintenant;
                _dernierEchantillon = maintenant;
                Orienter(Vector3.back);
                Journal("départ marche réelle " + Fmt(depart) +
                        " vers Abords, aucun téléport ensuite");
                Capturer("01-interieur-porte-sud");
                return;
            }

            Vector3 pos = _joueur.transform.position;
            if (maintenant - _dernierEchantillon >= 0.2)
            {
                float pas = Vector3.Distance(pos, _precedente);
                float dt = (float)(maintenant -
                                   _dernierEchantillon);
                _plusGrandPas = Mathf.Max(_plusGrandPas, pas);
                _distanceMarchee += pas;
                _echantillons++;
                // Marche/course réelle : ~1,4 m par 0,2 s au plus.
                // Un téléport porte->Abords ferait ~20 m d'un coup.
                if (pas > Mathf.Max(1.6f, dt * 9f))
                {
                    _sauts++;
                    Journal("SAUT DÉTECTÉ pas=" + Fmt(pas) +
                            " m de " + Fmt(_precedente) +
                            " à " + Fmt(pos));
                }
                _precedente = pos;
                _dernierEchantillon = maintenant;
                _yMin = Mathf.Min(_yMin, pos.y);
                _yMax = Mathf.Max(_yMax, pos.y);
            }
            if (maintenant - _dernierJournal >= 1.0)
            {
                _dernierJournal = maintenant;
                Journal("marche " + (_retour ? "retour" : "aller") +
                        " t=" + Fmt((float)ecoule) +
                        " pos=" + Fmt(pos) + " vitesse=" +
                        Fmt(_joueur.Moteur.VitesseHorizontale) +
                        " zone=" + ZoneActuelle());
            }

            CapturesSeuils(pos);
            Vector3 cible = Cible(pos);
            Vector3 dir = cible - pos;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.04f)
            {
                dir.Normalize();
                _joueur.Moteur.DefinirIntention(dir, false, false);
                if (_joueur.Anim != null)
                {
                    _joueur.Anim.Moving =
                        _joueur.Moteur.VitesseHorizontale > 0.35f;
                    _joueur.Anim.VitesseHorizontale =
                        _joueur.Moteur.VitesseHorizontale;
                    _joueur.Anim.FaceTowards(dir);
                }
                Orienter(dir);
            }

            if (!_retour && pos.z <= -76f)
            {
                _zoneAller = ZoneActuelle();
                Journal("arrivée Abords à pied pos=" + Fmt(pos) +
                        " zone=" + _zoneAller);
                Capturer("07-abords-arrivee");
                Orienter(Vector3.forward);
                Capturer("07b-abords-regard-nord-sans-portail");
                _retour = true;
                _debut = maintenant;
                return;
            }
            if (_retour && pos.z >= -37f)
            {
                _zoneRetour = ZoneActuelle();
                Journal("retour ville à pied pos=" + Fmt(pos) +
                        " zone=" + _zoneRetour);
                Capturer("10-retour-ville");
                bool ok = _sauts == 0 && _echantillons > 40 &&
                          _yMax < 2.2f && _yMin > 0.4f;
                Terminer(ok, ok
                    ? "aller-retour continu sans saut"
                    : "sauts=" + _sauts + " échantillons=" +
                      _echantillons);
                return;
            }
            if (ecoule > 45)
                Terminer(false, "timeout pos=" + Fmt(pos) +
                         " retour=" + _retour);
        }

        static Vector3 Cible(Vector3 pos)
        {
            if (!_retour)
            {
                float z = pos.z > -48f ? -52f
                    : pos.z > -62f ? -68f : -78f;
                return new Vector3(AxeX(z), pos.y, z);
            }
            float zr = pos.z < -62f ? -56f
                : pos.z < -48f ? -42f : -35f;
            return new Vector3(AxeX(zr), pos.y, zr);
        }

        static float AxeX(float z)
        {
            return z >= -60f ? 0f
                : 5f * Mathf.Sin((z + 60f) * 0.04f);
        }

        static void CapturesSeuils(Vector3 pos)
        {
            if (!_retour)
            {
                if (pos.z <= -42f) CapturerUne("02-approche-porte");
                if (pos.z <= -46f) CapturerUne("03-sortie-porte");
                if (pos.z <= -53f) CapturerUne("04-chemin-hors-murs");
                if (pos.z <= -60f) CapturerUne("05-couture-terrains");
                if (pos.z <= -68f) CapturerUne("06-abords-chemin");
            }
            else
            {
                if (pos.z >= -60f) CapturerUne("08-retour-couture");
                if (pos.z >= -46f) CapturerUne("09-retour-porte");
            }
        }

        static void CapturerUne(string slug)
        {
            if (_captures.Add(slug)) Capturer(slug);
        }

        static void VerifierAbsenceRond()
        {
            int cercles = 0, etiquettes = 0, deuxiemePortail = 0;
            foreach (var t in UnityEngine.Object
                         .FindObjectsByType<Transform>(
                             FindObjectsSortMode.None))
            {
                string n = t.name ?? "";
                if (n.Contains("Cercle changement de zone") &&
                    (n.Contains("portail_abords") ||
                     n.Contains("portail_ville")))
                    cercles++;
                if (n == "Etiquette destination Abords" ||
                    n == "Etiquette destination Ville d'Aubelia")
                    etiquettes++;
                if (n.StartsWith("Portail retour ville",
                        StringComparison.OrdinalIgnoreCase) &&
                    t.gameObject.activeInHierarchy)
                    deuxiemePortail++;
            }
            Journal("contrôle rond ville-Abords: cercles=" + cercles +
                    " étiquettes=" + etiquettes +
                    " deuxième portail actif=" + deuxiemePortail);
            if (cercles > 0 || etiquettes > 0 ||
                deuxiemePortail > 0)
                _sauts++; // échec QA, nommé au journal
        }

        static string ZoneActuelle()
        {
            var pont = UnityEngine.Object
                .FindFirstObjectByType<PontEvenementsT1>();
            return pont != null ? pont.ZoneActuelleId : "?";
        }

        static float HauteurSol(float x, float z)
        {
            float meilleur = float.NaN;
            foreach (var hit in Physics.RaycastAll(
                         new Vector3(x, 40f, z), Vector3.down, 90f,
                         ~0, QueryTriggerInteraction.Ignore))
            {
                string n = hit.collider.gameObject.name
                    .ToLowerInvariant();
                bool sol = hit.collider is TerrainCollider ||
                           n.Contains("sol") ||
                           n.Contains("terrain") ||
                           n.Contains("prairie");
                if (sol && (float.IsNaN(meilleur) ||
                            hit.point.y > meilleur))
                    meilleur = hit.point.y;
            }
            return float.IsNaN(meilleur) ? 1f : meilleur;
        }

        static bool Reprendre()
        {
            if (_joueur == null)
                _joueur = UnityEngine.Object
                    .FindFirstObjectByType<JoueurT1>();
            if (_rig == null)
                _rig = UnityEngine.Object
                    .FindFirstObjectByType<CameraRig>();
            if (_joueur == null || _joueur.Moteur == null ||
                _rig == null)
                return false;
            _joueur.enabled = false;
            return true;
        }

        static void Orienter(Vector3 dir)
        {
            if (dir.sqrMagnitude < 0.001f) return;
            _joueur.transform.rotation =
                Quaternion.LookRotation(dir, Vector3.up);
            _rig.CadrerYawInitial(
                Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
        }

        static void Capturer(string slug)
        {
            string fichier = Path.Combine(_dossier, slug + "-" +
                DateTime.Now.ToString("HHmmss-fff",
                    CultureInfo.InvariantCulture) + ".png");
            QaBatchSoir.CapturerPng(fichier);
            Journal("capture " + Path.GetFileName(fichier));
        }

        static void Terminer(bool ok, string raison)
        {
            if (_joueur != null && _joueur.Moteur != null)
                _joueur.Moteur.DefinirIntention(
                    Vector3.zero, false, false);
            Journal((ok ? "PROUVÉ " : "ÉCHEC ") + raison +
                    " | échantillons=" + _echantillons +
                    " plusGrandPas=" + Fmt(_plusGrandPas) + " m" +
                    " distance=" + Fmt(_distanceMarchee) + " m" +
                    " sauts=" + _sauts +
                " yMin=" + Fmt(_yMin) + " yMax=" + Fmt(_yMax) +
                    " yMin=" + Fmt(_yMin) + " yMax=" + Fmt(_yMax) +
                    " zoneAller=" + _zoneAller +
                    " zoneRetour=" + _zoneRetour);
            Directory.CreateDirectory(_dossier);
            File.WriteAllLines(Path.Combine(_dossier,
                "journal.txt"), _journal.ToArray());
            File.WriteAllText(Path.Combine(
                Path.GetDirectoryName(_dossier),
                "qa-entree-ville-continue-resultat.txt"),
                (ok ? "OK " : "ECHEC ") + raison + "\n" +
                "dossier=" + _dossier + "\n" +
                "echantillons=" + _echantillons +
                " plusGrandPas=" + Fmt(_plusGrandPas) +
                " sauts=" + _sauts +
                " yMin=" + Fmt(_yMin) + " yMax=" + Fmt(_yMax) +
                " zoneAller=" + _zoneAller +
                " zoneRetour=" + _zoneRetour + "\n");
            _enCours = false;
            _termine = true;
            EditorApplication.ExitPlaymode();
        }

        static void Journal(string ligne)
        {
            string texte = DateTime.Now.ToString("HH:mm:ss") +
                           " " + ligne;
            _journal.Add(texte);
            Debug.Log("[QA entrée ville] " + texte);
            if (!string.IsNullOrEmpty(_dossier))
            {
                Directory.CreateDirectory(_dossier);
                File.WriteAllLines(Path.Combine(_dossier,
                    "journal.txt"), _journal.ToArray());
            }
        }

        static string Fmt(Vector3 v)
        {
            return "(" + Fmt(v.x) + "," + Fmt(v.y) + "," +
                   Fmt(v.z) + ")";
        }

        static string Fmt(float v)
        {
            return v.ToString("0.00",
                CultureInfo.InvariantCulture);
        }
    }
}
