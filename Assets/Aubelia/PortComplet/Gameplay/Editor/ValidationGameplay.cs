using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.Editor
{
    /// <summary>
    /// Validation éditeur des catalogues classes/sorts/quêtes portés de Godot.
    /// Comptes attendus (vérifiés sur les sources le 2026-12-15) :
    /// 13 classes (1 novice + 4 bases + 8 évolutions), 75 compétences dont
    /// 62 actifs/ultimes et 13 passifs, 75 icônes (72 classes + 3 novice —
    /// écart signalé vs « 72 icônes » annoncé), 58 quêtes Godot (écart vs
    /// « 45 » annoncé), 10 quêtes de trame Unity, 9 déblocages.
    /// </summary>
    public static class ValidationGameplay
    {
        const string DossierIcones = "Assets/Aubelia/PortComplet/Gameplay/IconesSorts";

        [MenuItem("Aubelia/Port complet/Valider classes, sorts et quêtes")]
        public static void Valider()
        {
            var erreurs = new List<string>();
            var infos = new List<string>();
            CatalogueGameplay cat;
            try { cat = CatalogueGameplay.Charger(); }
            catch (System.Exception e)
            {
                EditorUtility.DisplayDialog("Validation gameplay",
                    "Catalogues illisibles : " + e.Message, "OK");
                return;
            }

            var cs = cat.ClassesSorts;
            Verifier(cs.classes.Length == 13, "classes = " + cs.classes.Length + " (attendu 13)", erreurs);
            int actifs = 0, passifs = 0, iconesOk = 0, stripsOk = 0, impactTorse = 0;
            var slugs = new HashSet<string>();
            foreach (var s in cs.sorts)
            {
                if (!slugs.Add(s.slug)) erreurs.Add("slug en double : " + s.slug);
                if (s.EstPassif) passifs++; else actifs++;
                if (cat.Classe(s.classe) == null) erreurs.Add("classe inconnue pour " + s.slug);
                foreach (var pre in s.prerequis)
                    if (cat.Sort(pre.slug) == null) erreurs.Add("prérequis introuvable : " + s.slug + " -> " + pre.slug);

                string cheminIcone = DossierIcones + "/" + s.slug + ".png";
                if (File.Exists(cheminIcone))
                {
                    iconesOk++;
                    if (Md5(cheminIcone) != s.iconeMd5)
                        erreurs.Add("icône différente de la source Godot (MD5) : " + s.slug);
                }
                else erreurs.Add("icône Unity manquante : " + cheminIcone);

                if (!s.EstPassif)
                {
                    if (string.IsNullOrEmpty(s.stripPixel)) erreurs.Add("strip VFX pixel manquant : " + s.slug);
                    else stripsOk++;
                    if (s.placement == "inconnu" || string.IsNullOrEmpty(s.placement))
                        erreurs.Add("placement inconnu : " + s.slug);
                    if (s.ZoneAuSol && !s.stripBack)
                        infos.Add("zone au sol sans couche back/front : " + s.slug);
                    if (s.impactCentreTorse) impactTorse++;
                }
            }
            Verifier(cs.sorts.Length == 75, "compétences = " + cs.sorts.Length + " (attendu 75)", erreurs);
            Verifier(actifs == 62, "actifs+ultimes = " + actifs + " (attendu 62)", erreurs);
            Verifier(passifs == 13, "passifs = " + passifs + " (attendu 13)", erreurs);
            infos.Add("icônes vérifiées MD5 : " + iconesOk + "/75 ; strips pixel référencés : " +
                      stripsOk + "/62 ; impacts centrés torse : " + impactTorse);

            int[] niveauxAttendus = { 2, 3, 5, 6, 8, 10, 17, 30, 50 };
            Verifier(cs.deblocages.Length == niveauxAttendus.Length,
                "déblocages = " + cs.deblocages.Length, erreurs);
            for (int i = 0; i < Mathf.Min(cs.deblocages.Length, niveauxAttendus.Length); i++)
                Verifier(cs.deblocages[i].niveau == niveauxAttendus[i],
                    "déblocage " + cs.deblocages[i].id + " niveau " + cs.deblocages[i].niveau +
                    " (attendu " + niveauxAttendus[i] + ")", erreurs);

            var quetes = cat.Quetes.quetesGodot;
            Verifier(quetes.Length == 58, "quêtes Godot = " + quetes.Length + " (attendu 58)", erreurs);
            var idsQuetes = new HashSet<string>();
            foreach (var q in quetes) idsQuetes.Add(q.id);
            foreach (var q in quetes)
            {
                if (!string.IsNullOrEmpty(q.requires) && !idsQuetes.Contains(q.requires))
                    erreurs.Add("requires introuvable : " + q.id + " -> " + q.requires);
                if (q.giver != q.turn_in)
                    infos.Add("aller-retour Godot à resserrer : " + q.id +
                              " (" + q.giver + " -> " + q.turn_in + ")");
            }
            foreach (var d in cs.deblocages)
                if (!idsQuetes.Contains(d.queteGodot))
                    erreurs.Add("quête de déblocage introuvable : " + d.id + " -> " + d.queteGodot);
            Verifier(cat.Quetes.trameUnityExistante.quetes.Length == 10,
                "trame Unity = " + cat.Quetes.trameUnityExistante.quetes.Length + " (attendu 10)", erreurs);
            Verifier(cs.barreSorts.emplacements.Length == 5, "barre de sorts != 5 emplacements", erreurs);
            Verifier(cs.essence.cycle.Length == 5, "cycle d'essence != 5 éléments", erreurs);

            var sb = new StringBuilder();
            sb.AppendLine("Classes " + cs.classes.Length + " · compétences " + cs.sorts.Length +
                          " (" + actifs + " actifs/ultimes, " + passifs + " passifs) · quêtes Godot " +
                          quetes.Length + " · trame Unity " + cat.Quetes.trameUnityExistante.quetes.Length +
                          " · déblocages " + cs.deblocages.Length);
            foreach (var i in infos) sb.AppendLine("· " + i);
            if (erreurs.Count == 0) sb.AppendLine("Aucune erreur.");
            else foreach (var e in erreurs) sb.AppendLine("ERREUR : " + e);

            if (erreurs.Count == 0) Debug.Log("[Aubelia] Validation gameplay OK\n" + sb);
            else Debug.LogError("[Aubelia] Validation gameplay : " + erreurs.Count + " erreur(s)\n" + sb);
            EditorUtility.DisplayDialog("Validation classes, sorts et quêtes", sb.ToString(), "OK");
        }

        static void Verifier(bool ok, string message, List<string> erreurs)
        {
            if (!ok) erreurs.Add(message);
        }

        static string Md5(string chemin)
        {
            using (var md5 = MD5.Create())
            using (var flux = File.OpenRead(chemin))
            {
                var hash = md5.ComputeHash(flux);
                var sb = new StringBuilder();
                foreach (var b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }
    }
}
