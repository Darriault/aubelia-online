// Aubelia Online — QA P0 animations + décor ville (2026-12-16).
// Play seulement, editor-only : attaque de base enchaînée à la
// recharge, incantation séquencée (geste avant résolution), puis
// captures étal ouest / potagers / cluster nord-ouest. Aucune
// écriture de scène ; sauvegarde protégée en lecture seule par le
// protocole PC pendant la QA batchmode.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.Personnage;
using Aubelia.Personnage3D.Sculpte;
using Aubelia.PortComplet.Gameplay;
using Aubelia.PortComplet.Gameplay.T1Combat;

namespace Aubelia.PortComplet.IntegrationT1.Editor
{
    public static class QaP0AnimationsVille
    {
        sealed class Vue
        {
            public string Slug;
            public Vector3 Pos;
            public Vector3 Regard;
        }

        static readonly Vue[] Vues =
        {
            new Vue { Slug = "ville-etal-ouest-arbre",
                Pos = new Vector3(-38f, 0f, 2f),
                Regard = new Vector3(-46f, 0f, 2f) },
            new Vue { Slug = "ville-potager-sud",
                Pos = new Vector3(10f, 0f, -28f),
                Regard = new Vector3(10f, 0f, -38f) },
            new Vue { Slug = "ville-potager-nord",
                Pos = new Vector3(-4f, 0f, 32f),
                Regard = new Vector3(-4f, 0f, 42f) },
            new Vue { Slug = "ville-potager-est",
                Pos = new Vector3(34f, 0f, 14f),
                Regard = new Vector3(44f, 0f, 14f) },
            new Vue { Slug = "ville-potager-nord-ouest",
                Pos = new Vector3(-29f, 0f, 31f),
                Regard = new Vector3(-36f, 0f, 38f) },
            new Vue { Slug = "ville-cluster-nord-ouest",
                Pos = new Vector3(-37f, 0f, 34f),
                Regard = new Vector3(-44f, 0f, 38f) },
        };

        static bool _enCours;
        static int _etape;
        static double _debutEtape;
        static double _debutGlobal;
        static string _dossier;
        static JoueurT1 _joueur;
        static CameraRig _rig;
        static PresentationSculptee _pres;
        static Vector3 _posOrigine;
        static Quaternion _rotOrigine;
        static float _yawOrigine;
        static int _niveauOrigine;
        static string _classeOrigine;
        static string _evolutionOrigine;
        static bool _progressionChangee;
        static int _toucheSort;
        static string _slugSort;
        static float _incantationSort;
        static int _compteurSortAvant;
        static float _tSort;
        static bool _incantationVue;
        static bool _resolutionTropTot;
        static bool _resolutionVue;
        static float _tAttaque1;
        static bool _attaque1Vue;
        static bool _attaque2Vue;
        static bool _fantomeVu;
        static bool _vuePosee;
        static string _dernierEtat = "";
        static readonly List<string> _echecs = new List<string>();
        static readonly HashSet<string> _capturesFaites =
            new HashSet<string>();

        public static void Lancer()
        {
            if (_enCours) return;
            _enCours = true;
            _etape = 0;
            _echecs.Clear();
            _capturesFaites.Clear();
            _joueur = null; _rig = null; _pres = null;
            _progressionChangee = false;
            _incantationVue = false;
            _resolutionTropTot = false;
            _resolutionVue = false;
            _attaque1Vue = false;
            _attaque2Vue = false;
            _fantomeVu = false;
            _vuePosee = false;
            _dernierEtat = "";
            _dossier = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "Captures",
                "qa-p0-animations-ville-"
                + DateTime.Now.ToString("yyyyMMdd-HHmmss",
                    CultureInfo.InvariantCulture)));
            Directory.CreateDirectory(_dossier);
            _debutGlobal = EditorApplication.timeSinceStartup;
            _debutEtape = _debutGlobal;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
            Journal("QA P0 animations ville, dossier " + _dossier);
        }

        static void Tick()
        {
            if (!_enCours) return;
            if (!EditorApplication.isPlaying)
            {
                Terminer("Play arrêté", false);
                return;
            }
            if (EditorApplication.timeSinceStartup - _debutGlobal > 180)
            {
                Echec("timeout global 180 s étape " + _etape);
                Terminer("timeout", true);
                return;
            }
            if (!Reprendre()) return;
            double t = EditorApplication.timeSinceStartup - _debutEtape;
            EchantillonnerEtat();

            switch (_etape)
            {
                case 0: // installation Abords centre, face caméra
                    if (t < 2.0) return;
                    _posOrigine = _joueur.transform.position;
                    _rotOrigine = _joueur.transform.rotation;
                    _yawOrigine = _rig.yawDeg;
                    _niveauOrigine = _joueur.Niveau;
                    _classeOrigine = _joueur.ClasseId;
                    _evolutionOrigine = _joueur.EvolutionIdSculptee;
                    Poser(new Vector3(0f, 0f, -100f),
                          new Vector3(0f, 0f, -110f));
                    Journal("joueur niveau " + _joueur.Niveau
                        + " classe " + _joueur.ClasseId
                        + " sculpteActif=" + (_pres != null
                            && _pres.SculpteActif)
                        + " animator=" + (_pres != null
                            && _pres.AnimatorSculpte != null)
                        + " parametres=" + Parametres());
                    if (_pres == null || !_pres.SculpteActif
                        || _pres.AnimatorSculpte == null)
                        Echec("personnage sculpté/Animator absent "
                            + "(controller v2 non réparé ?)");
                    Suivante();
                    break;

                case 1: // idle puis attaque 1
                    if (t < 2.2) return;
                    Capturer("anim-00-idle");
                    _tAttaque1 = Time.time;
                    _joueur.AttaqueBase();
                    Journal("attaque 1 lancée t=" + Fmt(_tAttaque1)
                        + " etat=" + EtatCourant());
                    Suivante();
                    break;

                case 2: // attaque 1, captures, enchaînement à 0,95 s
                    if (EtatEst("Attaque")) _attaque1Vue = true;
                    CaptureA("anim-01-attaque-018", t, 0.18);
                    CaptureA("anim-02-attaque-045", t, 0.45);
                    CaptureA("anim-03-attaque-080", t, 0.80);
                    if (t < 0.95) return;
                    _joueur.AttaqueBase();
                    Journal("attaque 2 demandée à +0,95 s etat="
                        + EtatCourant());
                    Suivante();
                    break;

                case 3: // attaque 2 puis fenêtre anti-fantôme
                    if (EtatEst("Attaque") || EtatEst("Attaque2")
                        || EtatEst("Attaque3")) _attaque2Vue = true;
                    CaptureA("anim-04-attaque2-020", t, 0.20);
                    CaptureA("anim-05-attaque2-070", t, 0.70);
                    if (t > 1.6 && (EtatEst("Attaque")
                        || EtatEst("Attaque2") || EtatEst("Attaque3")))
                        _fantomeVu = true;
                    if (t < 2.6) return;
                    Journal("attaque1Vue=" + _attaque1Vue
                        + " attaque2Vue=" + _attaque2Vue
                        + " fantomeApres1_6s=" + _fantomeVu
                        + " etatFinal=" + EtatCourant());
                    if (!_attaque1Vue) Echec("état Attaque jamais vu");
                    if (!_attaque2Vue)
                        Echec("second geste d'attaque jamais vu");
                    if (_fantomeVu)
                        Echec("geste d'attaque fantôme après enchaînement");
                    Suivante();
                    break;

                case 4: // choix d'un sort à vraie incantation
                    if (t < 0.8) return;
                    ChoisirSort();
                    if (_toucheSort <= 0)
                    {
                        Echec("aucun sort à incantation dans la barre");
                        Suivante();
                        break;
                    }
                    _compteurSortAvant = _joueur.Anim.CompteurSort;
                    _tSort = Time.time;
                    bool ok = _joueur.LancerSortBarre(_toucheSort);
                    Journal("sort " + _slugSort + " touche "
                        + _toucheSort + " incantation "
                        + Fmt(_incantationSort) + " s lancé=" + ok
                        + " compteurAvant=" + _compteurSortAvant
                        + " enIncantation=" + _joueur.EnIncantation
                        + " etat=" + EtatCourant());
                    if (!ok) Echec("LancerSortBarre a refusé " + _slugSort);
                    Suivante();
                    break;

                case 5: // incantation : geste avant résolution
                    float ecouleSort = Time.time - _tSort;
                    if (EtatEst("Incantation")
                        || _joueur.Anim.EnIncantationPresentation)
                        _incantationVue = true;
                    if (ecouleSort < _incantationSort * 0.8f
                        && _joueur.Anim.CompteurSort
                           > _compteurSortAvant)
                        _resolutionTropTot = true;
                    if (_joueur.Anim.CompteurSort > _compteurSortAvant
                        || EtatEst("Sort"))
                        _resolutionVue = true;
                    CaptureA("anim-06-incantation-milieu", t,
                             Mathf.Max(0.12f, _incantationSort * 0.5f));
                    if (t < _incantationSort + 0.9f) return;
                    Capturer("anim-07-resolution-sort");
                    Journal("incantationVue=" + _incantationVue
                        + " resolutionTropTot=" + _resolutionTropTot
                        + " resolutionVue=" + _resolutionVue
                        + " compteurApres=" + _joueur.Anim.CompteurSort
                        + " etatFinal=" + EtatCourant());
                    if (!_incantationVue)
                        Echec("état/présentation Incantation jamais vu");
                    if (_resolutionTropTot)
                        Echec("résolution/geste de sort avant la fin "
                            + "de l'incantation");
                    if (!_resolutionVue)
                        Echec("résolution du sort jamais vue");
                    if (_progressionChangee)
                    {
                        _joueur.DefinirProgression(_niveauOrigine,
                            _classeOrigine, _evolutionOrigine);
                        _progressionChangee = false;
                        Journal("progression restaurée niveau "
                            + _niveauOrigine + " classe " + _classeOrigine);
                    }
                    Suivante();
                    break;

                default: // vues décor ville
                    int vue = _etape - 6;
                    if (vue >= Vues.Length)
                    {
                        Terminer("terminé", true);
                        return;
                    }
                    if (!_vuePosee)
                    {
                        _vuePosee = true;
                        Poser(Vues[vue].Pos, Vues[vue].Regard);
                        Journal("vue " + Vues[vue].Slug + " pos "
                            + Fmt(_joueur.transform.position)
                            + " regard " + Fmt(Vues[vue].Regard));
                        return;
                    }
                    if (t < 1.4) return;
                    Capturer(Vues[vue].Slug);
                    Suivante();
                    break;
            }
        }

        static bool Reprendre()
        {
            if (_joueur == null)
                _joueur = UnityEngine.Object
                    .FindFirstObjectByType<JoueurT1>();
            if (_rig == null)
                _rig = UnityEngine.Object
                    .FindFirstObjectByType<CameraRig>();
            if (_joueur == null || _joueur.Moteur == null
                || _rig == null) return false;
            if (_pres == null)
                _pres = _joueur.GetComponent<PresentationSculptee>();
            // Joueur activé : son Update fait avancer LanceurSorts.
            _joueur.Moteur.DefinirIntention(Vector3.zero, false, false);
            return true;
        }

        static void Poser(Vector3 pos, Vector3 regard)
        {
            float sol = HauteurSol(pos);
            pos.y = sol + 0.05f;
            _joueur.Moteur.Teleporter(pos);
            Vector3 dir = regard - pos;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            dir.Normalize();
            _joueur.transform.rotation =
                Quaternion.LookRotation(dir, Vector3.up);
            if (_joueur.Anim != null)
            {
                _joueur.Anim.Moving = false;
                _joueur.Anim.VitesseHorizontale = 0f;
                _joueur.Anim.VitesseVerticale = 0f;
                _joueur.Anim.FaceTowards(dir);
            }
            _rig.CadrerYawInitial(
                Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg);
        }

        static float HauteurSol(Vector3 pos)
        {
            float meilleur = float.NegativeInfinity;
            foreach (var hit in Physics.RaycastAll(
                         pos + Vector3.up * 40f, Vector3.down, 100f,
                         Physics.DefaultRaycastLayers,
                         QueryTriggerInteraction.Ignore))
            {
                if (hit.transform == _joueur.transform
                    || hit.transform.IsChildOf(_joueur.transform))
                    continue;
                if (hit.point.y > meilleur && hit.point.y < 3f)
                    meilleur = hit.point.y;
            }
            return float.IsNegativeInfinity(meilleur) ? 0f : meilleur;
        }

        static void ChoisirSort()
        {
            _toucheSort = 0;
            _slugSort = null;
            _incantationSort = 0f;
            var catalogue = CatalogueGameplay.Charger();
            for (int touche = 1; touche <= 5; touche++)
            {
                string slug = _joueur.SortBarre(touche);
                if (string.IsNullOrEmpty(slug)) continue;
                var sort = catalogue.Sort(slug);
                Journal("barre " + touche + " " + slug
                    + " incantation="
                    + (sort == null ? "?" : Fmt(sort.incantation)));
                if (sort != null && sort.incantation > 0.2f
                    && _joueur.RechargeRestante(slug) <= 0f)
                {
                    _toucheSort = touche;
                    _slugSort = slug;
                    _incantationSort = sort.incantation;
                    return;
                }
            }
            // Repli QA : petit_soin sans classe, 0,5 s, self.
            // Progression restaurée après le test, sauvegarde en
            // lecture seule pendant la QA batchmode.
            _joueur.DefinirProgression(1, "sans_classe", "");
            _progressionChangee = true;
            string slugRepli = _joueur.SortBarre(1);
            var sortRepli = catalogue.Sort(slugRepli);
            if (sortRepli != null && sortRepli.incantation > 0.2f)
            {
                _toucheSort = 1;
                _slugSort = slugRepli;
                _incantationSort = sortRepli.incantation;
            }
        }

        static string Parametres()
        {
            if (_pres == null || _pres.AnimatorSculpte == null)
                return "absent";
            var noms = new List<string>();
            foreach (var p in _pres.AnimatorSculpte.parameters)
                noms.Add(p.name + ":" + p.type);
            return string.Join(",", noms.ToArray());
        }

        static bool EtatEst(string nom)
        {
            if (_pres == null || _pres.AnimatorSculpte == null)
                return false;
            var a = _pres.AnimatorSculpte;
            if (a.GetCurrentAnimatorStateInfo(0).IsName(nom))
                return true;
            return a.IsInTransition(0)
                && a.GetNextAnimatorStateInfo(0).IsName(nom);
        }

        static string EtatCourant()
        {
            if (_pres == null || _pres.AnimatorSculpte == null)
                return "absent";
            var a = _pres.AnimatorSculpte;
            var info = a.GetCurrentAnimatorStateInfo(0);
            string[] noms =
            {
                "Idle", "Marche", "Course", "Sprint", "Attaque",
                "Attaque2", "Attaque3", "Incantation", "Sort",
                "Touche", "Esquive", "Atterrissage", "Saut",
                "NageIdle", "Nage", "Mort"
            };
            foreach (string nom in noms)
                if (info.IsName(nom))
                    return nom + " norm=" + Fmt(info.normalizedTime)
                        + (a.IsInTransition(0) ? " transition" : "");
            return "hash=" + info.shortNameHash
                + " norm=" + Fmt(info.normalizedTime);
        }

        static void EchantillonnerEtat()
        {
            if (_etape < 1 || _etape > 5) return;
            string etat = EtatCourant();
            string cle = etat.Split(' ')[0];
            if (cle == _dernierEtat) return;
            _dernierEtat = cle;
            Journal("etat t=" + Fmt(Time.time) + " etape " + _etape
                + " " + etat + " enIncantation="
                + (_joueur != null && _joueur.EnIncantation)
                + " compteurSort="
                + (_joueur == null ? -1 : _joueur.Anim.CompteurSort));
        }

        static void CaptureA(string slug, double t, double quand)
        {
            if (t >= quand) Capturer(slug);
        }

        static void Capturer(string slug)
        {
            if (!_capturesFaites.Add(slug)) return;
            string f = Path.Combine(_dossier, slug + "-"
                + DateTime.Now.ToString("HHmmss-fff",
                    CultureInfo.InvariantCulture) + ".png");
            QaBatchSoir.CapturerPng(f);
            Journal("capture " + Path.GetFileName(f)
                + " etat=" + EtatCourant()
                + " pos=" + Fmt(_joueur.transform.position));
        }

        static void Suivante()
        {
            _vuePosee = false;
            _etape++;
            _debutEtape = EditorApplication.timeSinceStartup;
        }

        static void Echec(string raison)
        {
            _echecs.Add(raison);
            Journal("ÉCHEC " + raison);
        }

        static void Terminer(string raison, bool restaurer)
        {
            if (!_enCours) return;
            if (restaurer && _joueur != null && _rig != null
                && EditorApplication.isPlaying)
            {
                if (_progressionChangee)
                    _joueur.DefinirProgression(_niveauOrigine,
                        _classeOrigine, _evolutionOrigine);
                _joueur.Moteur.DefinirIntention(
                    Vector3.zero, false, false);
                _joueur.Moteur.Teleporter(_posOrigine);
                _joueur.transform.rotation = _rotOrigine;
                _rig.CadrerYawInitial(_yawOrigine);
            }
            Journal("BILAN QA p0 animations ville " + raison + " : "
                + (_echecs.Count == 0
                    ? "OK"
                    : "ÉCHECS " + string.Join(" | ", _echecs.ToArray()))
                + " captures=" + _capturesFaites.Count
                + " scène=" + SceneManager.GetActiveScene().name);
            _enCours = false;
            EditorApplication.update -= Tick;
        }

        static void Journal(string texte)
        {
            Debug.Log("[QA P0 animations ville] " + texte);
            try
            {
                File.AppendAllText(Path.Combine(_dossier, "journal.txt"),
                    texte + Environment.NewLine);
            }
            catch { }
        }

        static string Fmt(float v) =>
            v.ToString("0.00", CultureInfo.InvariantCulture);
        static string Fmt(Vector3 v) => "(" + Fmt(v.x) + ", "
            + Fmt(v.y) + ", " + Fmt(v.z) + ")";
    }
}
