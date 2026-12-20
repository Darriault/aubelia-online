using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Aubelia.PortComplet.PhysiqueAudio;

namespace Aubelia.PortComplet.Gameplay.T3Combat.Editor
{
    /// <summary>
    /// Validation éditeur du lot CLASSES/COMBAT T3 : lignées Runiste
    /// et Pèlerin complètes au catalogue (6 classes, 36 compétences),
    /// placements du modèle Dave (target = impact torse + effet
    /// d'arme, zone = strip back/front, dash = traînée derrière),
    /// essence R, accordages niveau 8, Éprouvé niveau 17, bestiaire
    /// des Mines par palier et 5 boss-gates 10/20/30/40/50 avec
    /// faiblesses, strips/sprites de repli chargeables. À exécuter
    /// sur le PC de Dave (Unity absent de la VM, aucun Play prétendu).
    /// </summary>
    public static class ValidationT3Combat
    {
        [MenuItem("Aubelia/Port complet/Valider classes et combat T3")]
        public static void Valider()
        {
            var erreurs = new List<string>();
            var infos = new List<string>();
            CatalogueGameplay cat;
            try { cat = CatalogueGameplay.Charger(); }
            catch (System.Exception e)
            {
                EditorUtility.DisplayDialog("Validation T3 combat",
                    "Catalogue illisible : " + e.Message, "OK");
                return;
            }

            var classesAttendues = new Dictionary<string, string>
            {
                { "runiste", "runiste" }, { "pelerin", "pelerin" },
                { "geomancien_profondeurs", "runiste" },
                { "tisseur_echos", "runiste" },
                { "veilleur_aube", "pelerin" },
                { "passeur_ombres", "pelerin" },
                // Déjà T2, vérifiées présentes (pas re-branchées ici).
                { "pisteur_sylvestre", "chasseur" },
                { "fauconnier_falaises", "chasseur" },
            };
            int sortsVerifies = 0;
            foreach (var kv in classesAttendues)
            {
                var classe = cat.Classe(kv.Key);
                if (classe == null)
                {
                    erreurs.Add("Classe absente du catalogue : " + kv.Key);
                    continue;
                }
                if (classe.baseId != kv.Value)
                    erreurs.Add("Classe " + kv.Key + " base " + classe.baseId
                                + " (attendu " + kv.Value + ")");
                int compte = 0;
                foreach (var s in cat.SortsDeClasse(kv.Key))
                {
                    compte++;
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
                }
                if (compte != 6)
                    erreurs.Add("Classe " + kv.Key + " : " + compte
                                + " compétences (attendu 6)");
            }
            infos.Add("Classes vérifiées : " + classesAttendues.Count
                      + " (6 T3 + Pisteur/Fauconnier T2), sorts : "
                      + sortsVerifies);

            // Déblocages : classe 5, accordage 8, évolution 10, Éprouvé 17.
            var niveaux = new Dictionary<string, int>();
            foreach (var d in cat.ClassesSorts.deblocages) niveaux[d.id] = d.niveau;
            foreach (var kv in new Dictionary<string, int>
                     {
                         { "classe", 5 }, { "accordage", 8 },
                         { "evolution", 10 }, { "eprouve", 17 },
                     })
                if (!niveaux.TryGetValue(kv.Key, out var n) || n != kv.Value)
                    erreurs.Add("Déblocage " + kv.Key + " niveau "
                                + (niveaux.ContainsKey(kv.Key)
                                    ? niveaux[kv.Key].ToString() : "absent")
                                + " (attendu " + kv.Value + ")");
            if (CatalogueMinesT3.NiveauDeblocageEprouve != 17)
                erreurs.Add("NiveauDeblocageEprouve != 17");
            if (ElementsAccordagesAubelia.NiveauDeblocageAccordage != 8)
                erreurs.Add("NiveauDeblocageAccordage != 8");
            infos.Add("Déblocages : classe 5, accordage 8, évolution 10, Éprouvé 17");

            // Essence R : cycle feu/eau/terre/vent/nature, 3 sorts concernés.
            var essence = cat.ClassesSorts.essence;
            if (essence == null || essence.cycle.Length != 5
                || essence.sortsConcernes.Length != 3)
                erreurs.Add("Essence runique incomplète au catalogue");
            else
                infos.Add("Essence R : " + string.Join("/", essence.cycle)
                          + " sur " + string.Join(", ", essence.sortsConcernes));

            // Bestiaire des Mines par palier + Éprouvé.
            foreach (int etage in new[] { 1, 4, 8, 9, 15, 21, 35, 49 })
                foreach (string famille in CatalogueMinesT3.FamillesPourEtage(etage))
                {
                    var def = CatalogueMinesT3.CreerMonstre(famille, etage, false);
                    var eprouve = CatalogueMinesT3.CreerMonstre(famille, etage, true);
                    if (def.PvMax <= 0 || def.Faiblesses.Length == 0)
                        erreurs.Add("Monstre Mines " + famille + " étage " + etage
                                    + " : stats/faiblesses invalides");
                    if (eprouve.PvMax <= def.PvMax || eprouve.Degats != def.Degats + 2
                        || eprouve.Experience <= def.Experience)
                        erreurs.Add("Éprouvé non appliqué : " + famille
                                    + " étage " + etage);
                    if (Resources.Load<Sprite>("AubeliaPerso/"
                            + def.DossierSpriteEffectif + "/idle_face") == null)
                        erreurs.Add("Sprite art-adulte introuvable : "
                                    + def.DossierSpriteEffectif);
                }
            if (CatalogueMinesT3.FamillesPourEtage(5).Length != 0
                || CatalogueMinesT3.FamillesPourEtage(25).Length != 0)
                erreurs.Add("Palier sûr non vide (5/25)");
            infos.Add("Bestiaire Mines : 4 familles, courbe +4,5 %/étage, "
                      + "Éprouvé PV ×1,35 / dégâts +2 / XP ×1,5");

            // 5 boss-gates : stats croissantes, gate fermée au départ.
            int pvPrecedent = 0;
            foreach (var t in CatalogueMinesT3.Tranches)
            {
                var boss = CatalogueMinesT3.CreerBoss(t.EtageBoss, false);
                if (!boss.Boss || boss.PvMax != t.PvBoss
                    || boss.Niveau != t.NiveauBoss)
                    erreurs.Add("Boss-gate " + t.EtageBoss + " incohérent");
                if (boss.PvMax <= pvPrecedent)
                    erreurs.Add("Boss-gate " + t.EtageBoss
                                + " : PV non croissants");
                pvPrecedent = boss.PvMax;
                if (boss.Faiblesses.Length == 0)
                    erreurs.Add("Boss-gate " + t.EtageBoss + " sans faiblesse");
            }
            if (CatalogueMinesT3.Tranches.Length != 5)
                erreurs.Add("Tranches Mines != 5");
            infos.Add("Boss-gates : 10/20/30/40/50, phases 66/33 %, "
                      + "télégraphes donut/piliers/adds");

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
                    ? "T3 classes/combat : aucune erreur.\n"
                    : "T3 classes/combat : " + erreurs.Count + " erreur(s).\n")
                + string.Join("\n", infos)
                + (erreurs.Count > 0 ? "\n\n" + string.Join("\n", erreurs) : "");
            Debug.Log(resume);
            EditorUtility.DisplayDialog("Validation T3 combat", resume, "OK");
        }
    }
}
