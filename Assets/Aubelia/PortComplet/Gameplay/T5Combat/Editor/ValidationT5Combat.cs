using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T5Combat.Editor
{
    /// <summary>
    /// Validation éditeur du lot ÉVEIL / ENDGAME T5 : éveil niveau
    /// 50 (8 classes d'évolution, 2 voies chacune Frappe/Cœur,
    /// ultimes éveillés héritant du placement Dave de l'ultime du
    /// catalogue), contrats répétables chasse/collecte/boss
    /// (cibles et zones réelles, paliers de scaling, rotation du
    /// panneau), audit d'équilibrage 20-50 (table recalculée).
    /// À exécuter sur le PC de Dave (Unity absent de la VM, aucun
    /// Play prétendu).
    /// </summary>
    public static class ValidationT5Combat
    {
        [MenuItem("Aubelia/Port complet/Valider éveil et endgame T5")]
        public static void Valider()
        {
            var erreurs = new List<string>();
            var infos = new List<string>();
            CatalogueGameplay cat;
            try { cat = CatalogueGameplay.Charger(); }
            catch (System.Exception e)
            {
                EditorUtility.DisplayDialog("Validation T5 éveil",
                    "Catalogue illisible : " + e.Message, "OK");
                return;
            }

            string[] evolutions =
            {
                "garde_brume", "lame_cendres", "pisteur_sylvestre",
                "fauconnier_falaises", "geomancien_profondeurs",
                "tisseur_echos", "veilleur_aube", "passeur_ombres",
            };
            if (CatalogueEveilT5.Voies.Length != 16)
                erreurs.Add("Voies d'éveil : "
                    + CatalogueEveilT5.Voies.Length + " (attendu 16)");
            if (CatalogueEveilT5.Ultimes.Length != 8)
                erreurs.Add("Ultimes éveillés : "
                    + CatalogueEveilT5.Ultimes.Length + " (attendu 8)");
            foreach (string evolution in evolutions)
            {
                var voies = CatalogueEveilT5.PourClasse(evolution);
                if (voies.Length != 2)
                    erreurs.Add(evolution + " : " + voies.Length
                        + " voies (attendu 2)");
                var aspects = new HashSet<string>();
                foreach (var v in voies) aspects.Add(v.Aspect);
                if (!aspects.Contains("frappe")
                    || !aspects.Contains("coeur"))
                    erreurs.Add(evolution
                        + " : aspects Frappe/Cœur incomplets");
                var sort = CatalogueEveilT5.CreerSortEveil(cat,
                    evolution);
                var def = CatalogueEveilT5.UltimePour(evolution);
                var baseUlt = def != null
                    ? cat.Sort(def.UltimeBaseSlug) : null;
                if (sort == null || baseUlt == null)
                {
                    erreurs.Add(evolution
                        + " : ultime éveillé non constructible");
                    continue;
                }
                if (baseUlt.type != "ultime"
                    || baseUlt.classe != evolution)
                    erreurs.Add(evolution + " : ultime de base "
                        + baseUlt.slug + " incohérent");
                if (sort.placement != baseUlt.placement
                    || sort.element != baseUlt.element
                    || sort.stripPixel != baseUlt.stripPixel)
                    erreurs.Add(evolution
                        + " : placement/strip d'éveil différent de "
                        + "l'ultime (règle Dave)");
                if (sort.placement == "target"
                    && !sort.impactCentreTorse)
                    erreurs.Add(evolution
                        + " : ultime éveillé target sans impact torse");
                if (sort.placement == "zone"
                    && !(sort.stripBack && sort.stripFront))
                    erreurs.Add(evolution
                        + " : ultime éveillé zone sans back/front");
                if (sort.niveauRequis
                    != CatalogueEveilT5.NiveauEveil)
                    erreurs.Add(evolution
                        + " : ultime éveillé niveau requis != 50");
            }
            infos.Add("Éveil niveau "
                + CatalogueEveilT5.NiveauEveil
                + " : 16 voies, 8 ultimes éveillés vérifiés");

            // Choix de voie : refus avant 50, accepté à 50 complet.
            var gestion = new GestionEveilT5();
            gestion.DefinirClasseEvolution("garde_brume");
            if (gestion.Choisir("garde_brume_eveil_frappe", 49, true,
                    true, false, 0, out _, out _))
                erreurs.Add("Éveil accepté avant le niveau 50");
            if (!gestion.Choisir("garde_brume_eveil_frappe", 50, true,
                    true, false, 0, out int cout, out string raison)
                || cout != 0)
                erreurs.Add("Premier choix d'éveil refusé : " + raison);
            if (gestion.Choisir("garde_brume_eveil_coeur", 50, true,
                    true, false, 99999, out _, out _))
                erreurs.Add("Changement de voie accepté hors forge");

            // Contrats : 4 chasse + 4 collecte + 4 boss, paliers.
            var parType = new Dictionary<string, int>();
            foreach (var c in CatalogueContratsT5.Contrats)
            {
                parType[c.Type] = parType.TryGetValue(c.Type,
                    out int n) ? n + 1 : 1;
                if (c.Objectif <= 0 || c.OrBase <= 0
                    || c.ExperienceBase <= 0)
                    erreurs.Add(c.Id + " : objectif/récompenses invalides");
                if (c.Type == "boss" && c.NiveauRequis != 50)
                    erreurs.Add(c.Id + " : boss hors niveau 50");
            }
            foreach (string type in new[] { "chasse", "collecte", "boss" })
                if (!parType.TryGetValue(type, out int n) || n != 4)
                    erreurs.Add("Contrats " + type + " : " + n
                        + " (attendu 4)");
            if (CatalogueContratsT5.Paliers.Length != 3
                || !CatalogueContratsT5.Palier(3).ExigeEveil)
                erreurs.Add("Paliers de contrat incohérents");
            var offres = CatalogueContratsT5.OffresDuJour(0);
            if (offres.Length != 3)
                erreurs.Add("Offres du jour : " + offres.Length);
            infos.Add("Contrats endgame : "
                + CatalogueContratsT5.Contrats.Length
                + " contrats, 3 paliers, rotation vérifiée");

            // Audit 20-50 : table monotone, correction 1,0 -> 1,9.
            var table = EquilibrageT5.Table();
            if (table.Length != 7 || table[0].Niveau != 20
                || table[6].Niveau != 50)
                erreurs.Add("Table d'audit 20-50 incomplète");
            if (Mathf.Abs(EquilibrageT5.MultCorrectionProposee(20)
                    - 1f) > 0.001f
                || Mathf.Abs(EquilibrageT5.MultCorrectionProposee(50)
                    - 1.9f) > 0.001f)
                erreurs.Add("Correction proposée != 1,0 -> 1,9");
            infos.Add("Audit 20-50 : temps de kill normal "
                + table[0].TempsKillRotation.ToString("0.0") + " s (20) -> "
                + table[6].TempsKillRotation.ToString("0.0")
                + " s (50), corrigé "
                + table[6].TempsKillCorrige.ToString("0.0") + " s");

            string bilan = erreurs.Count == 0
                ? "OK — aucune erreur.\n" + string.Join("\n", infos)
                : erreurs.Count + " erreur(s) :\n"
                    + string.Join("\n", erreurs)
                    + "\n" + string.Join("\n", infos);
            Debug.Log("[Validation T5 éveil/endgame] " + bilan);
            EditorUtility.DisplayDialog("Validation T5 éveil/endgame",
                bilan, "OK");
        }
    }
}
