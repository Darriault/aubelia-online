// Aubelia Online — QA téléporteurs par marche réelle (2026-12-16).
// Pose QA hors du seuil, puis intention moteur : aucun téléport
// d'approche. Ville -> Abords et retour = marche continue sans
// rond ni téléporteur (Dave, 2026-12-17) ; forêt = vrai portail.
// Abords. Outil editor-only, aucune écriture de scène/sauvegarde.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Monde;

namespace Aubelia.PortComplet.IntegrationT1.Editor
{
    public static class QaPortailsMarche
    {
        sealed class Etape
        {
            public string Slug, SceneDepart, Ancrage;
            public Vector3 DepartRelatif;
            public Vector3 CibleRelative;
            public Func<Vector3, string, bool> Reussi;
            public string Attendu;
        }

        static readonly Etape[] Etapes =
        {
            new Etape { Slug="01-ville-abords", SceneDepart="T1VilleAbords",
                Ancrage="portail_abords", DepartRelatif=new Vector3(0,0,6),
                CibleRelative=new Vector3(0,0,-25),
                Attendu="arrivée Abords z < -60 a pied, sans teleport",
                Reussi=(p,s)=>s=="T1VilleAbords" && p.z < -60f },
            new Etape { Slug="02-abords-ville", SceneDepart="T1VilleAbords",
                Ancrage="portail_ville", DepartRelatif=new Vector3(0,0,-6),
                CibleRelative=new Vector3(0,0,25),
                Attendu="arrivée ville z > -45 a pied, sans teleport",
                Reussi=(p,s)=>s=="T1VilleAbords" && p.z > -45f },
            new Etape { Slug="03-abords-foret", SceneDepart="T1VilleAbords",
                Ancrage="portail_foret", DepartRelatif=new Vector3(0,0,6),
                Attendu="scène forêt",
                Reussi=(p,s)=>s.IndexOf("Foret", StringComparison.OrdinalIgnoreCase) >= 0 },
            new Etape { Slug="04-foret-abords", SceneDepart="T2Foret",
                Ancrage="portail_abords", DepartRelatif=new Vector3(6,0,0),
                Attendu="retour T1VilleAbords pres spawn_depuis_foret (2,-143), stable 5 s",
                Reussi=(p,s)=>s=="T1VilleAbords"
                    && Vector2.Distance(new Vector2(p.x,p.z),
                                        new Vector2(2f,-143f)) < 6f },
        };

        static bool _enCours, _marche;
        static int _index;
        static double _debutPhase, _dernierJournal, _stableDepuis;
        static string _dossier;
        static JoueurT1 _joueur;
        static CameraRig _rig;
        static Transform _cible;
        static readonly List<string> _bilan = new List<string>();

        public static void Lancer()
        {
            if (_enCours) return;
            _enCours = true; _marche = false; _index = 0;
            _bilan.Clear(); _joueur = null; _rig = null; _cible = null;
            _dossier = Path.GetFullPath(Path.Combine(Application.dataPath,
                "..", "Captures", "qa-portails-marche-"
                + DateTime.Now.ToString("yyyyMMdd-HHmmss",
                    CultureInfo.InvariantCulture)));
            Directory.CreateDirectory(_dossier);
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Journal("QA portails marche réelle, dossier " + _dossier);
            _debutPhase = EditorApplication.timeSinceStartup;
        }

        static void Tick()
        {
            if (!_enCours) return;
            if (!EditorApplication.isPlaying) { Terminer("Play arrêté"); return; }
            double ecoule = EditorApplication.timeSinceStartup - _debutPhase;
            if (!Reprendre())
            {
                if (ecoule > 20) Echec("joueur/rig absent");
                return;
            }
            var e = Etapes[_index];
            string scene = SceneManager.GetActiveScene().name;
            Vector3 pos = _joueur.transform.position;

            if (!_marche)
            {
                if (scene != e.SceneDepart)
                {
                    if (ecoule > 20) Echec("scène départ " + scene
                        + " au lieu de " + e.SceneDepart);
                    return;
                }
                if (ecoule < 3.0) return; // anti-rebond + assemblage
                _cible = Ancrage(e.Ancrage);
                if (_cible == null) { Echec("ancrage absent " + e.Ancrage); return; }
                Vector3 depart = _cible.position + e.DepartRelatif;
                depart.y = _cible.position.y + 0.25f;
                _joueur.Moteur.Teleporter(depart);
                Vector3 dir = Direction();
                Orienter(dir);
                Journal(e.Slug + " départ " + Fmt(depart) + " -> "
                    + e.Ancrage + " " + Fmt(_cible.position)
                    + ", attendu " + e.Attendu);
                Capturer(e.Slug + "-depart");
                _marche = true;
                _debutPhase = EditorApplication.timeSinceStartup;
                _dernierJournal = -1;
                return;
            }

            if (e.Reussi(pos, scene))
            {
                // Etape 04 : exiger 5 s de stabilite pres du spawn,
                // sinon un rebond T1<->foret passe en faux positif.
                if (e.Slug == "04-foret-abords" && _stableDepuis <= 0)
                {
                    _stableDepuis = EditorApplication.timeSinceStartup;
                    _joueur.Moteur.DefinirIntention(Vector3.zero, false, false);
                    Journal("04 arrivee pres spawn, stabilite 5 s...");
                    return;
                }
                if (e.Slug == "04-foret-abords"
                    && EditorApplication.timeSinceStartup - _stableDepuis < 5.0)
                {
                    _joueur.Moteur.DefinirIntention(Vector3.zero, false, false);
                    return;
                }
                _joueur.Moteur.DefinirIntention(Vector3.zero, false, false);
                Journal("PROUVÉ " + e.Slug + " en " + Fmt((float)ecoule)
                    + " s, scène " + scene + ", pos " + Fmt(pos)
                    + ", vitesse " + Fmt(_joueur.Moteur.VitesseHorizontale));
                _bilan.Add(e.Slug + " OK");
                Capturer(e.Slug + "-arrivee");
                Suivante();
                return;
            }
            if (_cible == null) _cible = Ancrage(e.Ancrage);
            if (_cible != null)
            {
                Vector3 dir = Direction();
                _joueur.Moteur.DefinirIntention(dir, false, false);
                if (_joueur.Anim != null)
                {
                    _joueur.Anim.Moving = _joueur.Moteur.VitesseHorizontale > 0.35f;
                    _joueur.Anim.VitesseHorizontale = _joueur.Moteur.VitesseHorizontale;
                    _joueur.Anim.FaceTowards(dir);
                }
                Orienter(dir);
            }
            if (ecoule - _dernierJournal >= 1.0)
            {
                _dernierJournal = ecoule;
                Journal("marche " + e.Slug + " t=" + Fmt((float)ecoule)
                    + " scène " + scene + " pos " + Fmt(pos)
                    + " vitesse " + Fmt(_joueur.Moteur.VitesseHorizontale));
                if (_cible != null)
                {
                    Vector3 dirDiag = Direction();
                    foreach (var hit in Physics.RaycastAll(
                        pos + Vector3.up * 0.8f, dirDiag, 7f,
                        ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.transform == _joueur.transform
                            || hit.transform.IsChildOf(_joueur.transform))
                            continue;
                        Journal("  rayon obstacle " + hit.collider.name
                            + " parent=" + (hit.transform.parent != null
                                ? hit.transform.parent.name : "-")
                            + " dist=" + Fmt(hit.distance)
                            + " bounds=" + Fmt(hit.collider.bounds.center)
                            + " taille=" + Fmt(hit.collider.bounds.size));
                    }
                }
            }
            if (ecoule > 20) Echec("toujours " + scene + " pos " + Fmt(pos));
        }

        static Vector3 Direction()
        {
            Vector3 d = _cible.position +
                Etapes[_index].CibleRelative -
                _joueur.transform.position;
            d.y = 0f;
            return d.sqrMagnitude > 0.001f ? d.normalized : Vector3.forward;
        }

        static void Orienter(Vector3 dir)
        {
            _joueur.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
            if (_rig != null) _rig.CadrerYawInitial(
                Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
        }

        static bool Reprendre()
        {
            if (_joueur == null) _joueur = UnityEngine.Object.FindFirstObjectByType<JoueurT1>();
            if (_rig == null) _rig = UnityEngine.Object.FindFirstObjectByType<CameraRig>();
            if (_joueur == null || _joueur.Moteur == null || _rig == null) return false;
            _joueur.enabled = false;
            return true;
        }

        static Transform Ancrage(string nom)
        {
            foreach (var a in UnityEngine.Object.FindObjectsByType<PointAncrageMonde>(FindObjectsSortMode.None))
                if (a.Nom == nom) return a.transform;
            return null;
        }

        static void Capturer(string slug)
        {
            string f = Path.Combine(_dossier, slug + "-"
                + DateTime.Now.ToString("HHmmss-fff", CultureInfo.InvariantCulture) + ".png");
            QaBatchSoir.CapturerPng(f);
            Journal("capture " + Path.GetFileName(f));
        }

        static void Echec(string raison)
        {
            var e = Etapes[_index];
            if (_joueur != null && _joueur.Moteur != null)
                _joueur.Moteur.DefinirIntention(Vector3.zero, false, false);
            Journal("ÉCHEC " + e.Slug + " : " + raison);
            _bilan.Add(e.Slug + " ÉCHEC (" + raison + ")");
            Capturer(e.Slug + "-echec");
            Suivante();
        }

        static void Suivante()
        {
            _index++; _marche = false; _cible = null; _stableDepuis = 0;
            _joueur = null; _rig = null;
            _debutPhase = EditorApplication.timeSinceStartup;
            if (_index >= Etapes.Length) Terminer("terminé");
        }

        static void Terminer(string raison)
        {
            if (!_enCours) return;
            Journal("BILAN QA portails " + raison + " : "
                + string.Join(" | ", _bilan.ToArray()));
            _enCours = false;
            EditorApplication.update -= Tick;
        }

        static void Journal(string texte)
        {
            Debug.Log("[QA portails] " + texte);
            try { File.AppendAllText(Path.Combine(_dossier, "journal.txt"),
                texte + Environment.NewLine); } catch { }
        }

        static string Fmt(float v) => v.ToString("0.00", CultureInfo.InvariantCulture);
        static string Fmt(Vector3 v) => "(" + Fmt(v.x) + ", " + Fmt(v.y)
            + ", " + Fmt(v.z) + ")";
    }
}
