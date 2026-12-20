using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Aubelia.PortComplet.PhysiqueAudio;

namespace Aubelia.PortComplet.Gameplay.T2Combat.Editor
{
    /// <summary>
    /// Validation éditeur du lot CLASSES/SORTS/COMBAT T2 : classes et
    /// sorts T2 présents au catalogue avec placements du modèle Dave
    /// (target = impact torse + effet d'arme, zone = strip back/front,
    /// dash = traînée derrière), accordages niveau 8, bestiaire
    /// forêt/Falaises/Crypte et boss cohérents, PNJ T2 à ids uniques,
    /// strips/sprites de repli chargeables. À exécuter sur le PC de
    /// Dave (Unity absent de la VM, aucun Play prétendu ici).
    /// </summary>
    public static class ValidationT2Combat
    {
        [MenuItem("Aubelia/Port complet/Valider classes et combat T2")]
        public static void Valider()
        {
            var erreurs = new List<string>();
            var infos = new List<string>();
            CatalogueGameplay cat;
            try { cat = CatalogueGameplay.Charger(); }
            catch (System.Exception e)
            {
                EditorUtility.DisplayDialog("Validation T2 combat",
                    "Catalogue illisible : " + e.Message, "OK");
                return;
            }

            // Classes T2 : Chasseur base (niv. 5), évolutions (niv. 10).
            var classesAttendues = new Dictionary<string, string>
            {
                { "chasseur", "chasseur" }, { "garde_brume", "ecuyer" },
                { "lame_cendres", "ecuyer" }, { "pisteur_sylvestre", "chasseur" },
                { "fauconnier_falaises", "chasseur" },
            };
            int sortsVerifies = 0;
            foreach (var kv in classesAttendues)
            {
                var classe = cat.Classe(kv.Key);
                if (classe == null)
                {
                    erreurs.Add("Classe T2 absente du catalogue : " + kv.Key);
                    continue;
                }
                if (classe.baseId != kv.Value)
                    erreurs.Add("Classe " + kv.Key + " base " + classe.baseId
                                + " (attendu " + kv.Value + ")");
                foreach (var s in cat.SortsDeClasse(kv.Key))
                {
                    sortsVerifies++;
                    if (s.EstPassif) continue;
                    if (string.IsNullOrEmpty(s.stripPixel))
                        erreurs.Add("Sort " + s.slug + " sans strip pixel Godot");
                    if (s.placement == "target" && !s.impactCentreTorse)
                        erreurs.Add("Sort " + s.slug
                            + " target sans impact torse (règle Dave)");
                    if (s.placement == "target" && !s.effetArmeSurLanceur)
                        erreurs.Add("Sort " + s.slug
                            + " target sans effet d'arme lanceur (règle Dave)");
                    if (s.placement == "zone" && !(s.stripBack && s.stripFront))
                        erreurs.Add("Sort " + s.slug
                            + " zone sans couches back/front (bottes visibles)");
                    if (s.placement == "dash" && !s.effetArmeSurLanceur)
                        erreurs.Add("Sort " + s.slug
                            + " dash sans effet d'arme (traînée derrière "
                            + "posée par le présentateur)");
                }
            }
            infos.Add("Classes T2 : " + classesAttendues.Count
                      + ", sorts vérifiés : " + sortsVerifies);

            // Déblocages : classe 5, accordage 8, évolution 10.
            foreach (var d in cat.ClassesSorts.deblocages)
            {
                if (d.id == "classe" && d.niveau != 5)
                    erreurs.Add("Déblocage classe niveau " + d.niveau + " (attendu 5)");
                if (d.id == "accordage" && d.niveau != 8)
                    erreurs.Add("Déblocage accordage niveau " + d.niveau + " (attendu 8)");
                if (d.id == "evolution" && d.niveau != 10)
                    erreurs.Add("Déblocage évolution niveau " + d.niveau + " (attendu 10)");
            }
            if (ElementsAccordagesAubelia.NiveauDeblocageAccordage != 8)
                erreurs.Add("NiveauDeblocageAccordage != 8");
            foreach (var accordage in new[]
                     {
                         AccordageAubelia.Braise, AccordageAubelia.Rosee,
                         AccordageAubelia.Brume, AccordageAubelia.Pierre,
                     })
            {
                string element = ElementsAccordagesAubelia.IdGodot(
                    ElementsAccordagesAubelia.ElementDe(accordage));
                if (element == "neutre")
                    erreurs.Add("Accordage " + accordage + " sans élément");
            }
            infos.Add("Accordages : braise/feu, rosée/eau, brume/ombre, pierre/terre");

            // Bestiaire T2 + boss de zone.
            int boss = 0;
            foreach (var def in CatalogueMonstresT2.Tous)
            {
                if (def.PvMax <= 0 || def.Experience <= 0 || def.Degats <= 0)
                    erreurs.Add("Monstre " + def.IdEffectif + " : stats invalides");
                if (string.IsNullOrEmpty(def.Element) || def.Element == "neutre")
                    erreurs.Add("Monstre " + def.IdEffectif + " sans élément");
                if (def.Faiblesses.Length == 0)
                    erreurs.Add("Monstre " + def.IdEffectif + " sans faiblesse");
                if (Resources.Load<Sprite>("AubeliaPerso/"
                        + def.DossierSpriteEffectif + "/idle_face") == null)
                    erreurs.Add("Sprite art-adulte introuvable : "
                                + def.DossierSpriteEffectif);
                if (def.Boss) boss++;
            }
            if (boss != 3)
                erreurs.Add("Boss de zone : " + boss + " (attendu 3 : araignée "
                            + "des canopées, Araignée-mère, Veilleur)");
            infos.Add("Bestiaire T2 : " + CatalogueMonstresT2.Tous.Length
                      + " définitions, " + boss + " boss");

            // PNJ T2 : ids uniques, ancrages nommés.
            var ids = new HashSet<string>();
            foreach (var def in RegistrePnjT2.Tous)
            {
                if (!ids.Add(def.Id)) erreurs.Add("PNJ T2 id en double : " + def.Id);
                if (string.IsNullOrEmpty(def.AncrageMonde))
                    erreurs.Add("PNJ T2 " + def.Id + " sans ancrage Monde");
            }
            infos.Add("PNJ T2 : " + RegistrePnjT2.Tous.Length + " ancres");

            // Strips/sprites du présentateur T2.
            foreach (var strip in new[]
                     {
                         "frappe_franche", "enduction_de_braise", "petit_soin",
                         "pluie_de_fleches_des_champs",
                     })
                if (Resources.Load<Sprite>("AubeliaPerso/fx/" + strip + "_1") == null)
                    erreurs.Add("Strip FX introuvable : " + strip);
            foreach (var sprite in new[] { "braise", "telegraph_ring", "zone_disc" })
                if (Resources.Load<Sprite>("AubeliaPerso/fx/" + sprite) == null)
                    erreurs.Add("Sprite FX introuvable : " + sprite);

            string resume = (erreurs.Count == 0
                    ? "T2 classes/combat : aucune erreur.\n"
                    : "T2 classes/combat : " + erreurs.Count + " erreur(s).\n")
                + string.Join("\n", infos)
                + (erreurs.Count > 0 ? "\n\n" + string.Join("\n", erreurs) : "");
            Debug.Log(resume);
            EditorUtility.DisplayDialog("Validation T2 combat", resume, "OK");
        }
    }
}
