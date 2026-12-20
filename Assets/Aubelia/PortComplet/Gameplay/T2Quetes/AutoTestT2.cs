// Auto-test T2 (éditeur, PC de Dave) : chaîne histoire 11->20 simulée
// sur la logique pure, habitants/répétables/abandon, compétences/points,
// sauvegarde sidecar v2 + migration v1. Aucun Play Mode prétendu ici.
using System;
using System.Collections.Generic;
using System.IO;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T2Quetes
{
    public static class AutoTestT2
    {
        public static string Executer()
        {
            var lignes = new List<string>();
            int echecs = 0;
            void Verifie(bool cond, string nom)
            {
                lignes.Add((cond ? "OK   " : "ÉCHEC") + " " + nom);
                if (!cond) echecs++;
            }

            // Joueur fin T1 : niveau 11, 2580 XP, classe/élément/évolution.
            var j = new EtatJoueurT1
            {
                Nom = "AutoTest", ClasseId = "ecuyer",
                EvolutionId = "garde_brume", ElementChoisi = "brume",
                Niveau = 11, Experience = 2580,
            };
            j.AppliquerDeblocage("classe");
            j.AppliquerDeblocage("accordage");
            j.AppliquerDeblocage("evolution");
            j.KitDepart();

            var chaine = new ChaineQuetesT2(() => j.Niveau, () => true, q =>
            {
                j.Inventaire.AjouterOr(q.Or);
                if (!string.IsNullOrEmpty(q.DeblocageId))
                    j.AppliquerDeblocage(q.DeblocageId);
                j.GagnerExperience(q.Xp);
            });

            // Histoire complète, objectifs signalés comme le Monde/Combat.
            foreach (var q in DefinitionsQuetesT2.Histoire)
            {
                Verifie(chaine.Disponible(q),
                        $"{q.Id} disponible au niveau {j.Niveau}");
                Verifie(chaine.ParlerPnj(q.DonneurId), $"{q.Id} démarrée");
                long orAvant = j.Inventaire.Or;
                foreach (var o in q.Objectifs)
                {
                    // eprouve finit en parlant au donneur
                    // (conservateur) : l'interaction réelle passe
                    // par ParlerPnj, remise dans la même interaction.
                    if (q.Id == "eprouve"
                        && o.CibleId == q.DonneurId) continue;
                    chaine.Signaler(o.Type, o.CibleId, o.Quantite,
                                    o.Type == TypeObjectifT1.Atteindre
                                        ? o.CibleId : q.ZoneId);
                }
                if (q.Id == "eprouve")
                {
                    Verifie(!chaine.PreteARendre(q)
                             && chaine.ParlerPnj(q.DonneurId)
                             && chaine.Terminees.Contains(q.Id),
                        "eprouve remise en parlant au donneur");
                }
                else
                {
                    // Retour au donneur : prête, suivante pas
                    // débloquée, rien d'octroyé avant la remise.
                    Verifie(chaine.PreteARendre(q)
                             && !chaine.Terminees.Contains(q.Id)
                             && j.Inventaire.Or == orAvant,
                        $"{q.Id} prête, pas terminée ni payée");
                    Verifie(chaine.ParlerPnj(q.DonneurId),
                        $"{q.Id} remise chez le donneur");
                }
                Verifie(chaine.Terminees.Contains(q.Id), $"{q.Id} terminée");
                if (q.Id == "debloc_eprouve")
                    Verifie(j.Niveau == 20 && j.ADeblocage("eprouve"),
                            $"niveau 20 + Éprouvé (niv. {j.Niveau})");
            }
            Verifie(j.Experience == 10630, $"XP totale {j.Experience} = 10630");

            // Habitant + répétable + abandon (hors histoire).
            var rep = DefinitionsQuetesT2.ParId("rep_chasse_loups");
            Verifie(chaine.Demarrer(rep), "répétable démarrée");
            chaine.Signaler(TypeObjectifT1.Tuer, "loup", 8, "foret");
            Verifie(chaine.PreteARendre(rep)
                     && !chaine.Repetitions.ContainsKey(rep.Id),
                    "répétable prête, pas comptée avant remise");
            // Rechargement en état prête : toujours prête.
            var chaineRep = new ChaineQuetesT2(() => j.Niveau,
                                              () => true, _ => { });
            chaineRep.Restaurer(chaine.Capturer());
            Verifie(chaineRep.PreteARendre(
                        DefinitionsQuetesT2.ParId(rep.Id)),
                    "répétable prête rechargée prête");
            Verifie(chaine.ParlerPnj(rep.DonneurId),
                    "répétable remise chez le donneur");
            Verifie(chaine.Repetitions.TryGetValue(rep.Id, out var n) && n == 1,
                    "répétable comptée 1 fois");
            // Abandon d'une quête prête : aucune récompense.
            Verifie(chaine.Demarrer(rep), "répétable redémarrée (abandon prête)");
            chaine.Signaler(TypeObjectifT1.Tuer, "loup", 8, "foret");
            Verifie(chaine.PreteARendre(rep) && chaine.Abandonner(rep.Id)
                     && chaine.Repetitions[rep.Id] == 1,
                    "abandon prête sans récompense");
            Verifie(chaine.Demarrer(rep) && chaine.Abandonner(rep.Id),
                    "répétable redémarrée puis abandonnée");
            Verifie(!chaine.Abandonner("foret_loups"),
                    "histoire non abandonnable");
            // Zone filtrée : un loup des Abords ne compte pas en Forêt.
            chaine.Demarrer(rep);
            chaine.Signaler(TypeObjectifT1.Tuer, "loup", 3, "abords");
            Verifie(chaine.ProgressionDe(rep, 0) == 0, "zone filtrée (Abords)");

            // Compétences : points au niveau 20 évolué = 19+2 = 21.
            var catalogue = CatalogueGameplay.Charger();
            var comp = new CompetencesT2(catalogue);
            Verifie(CompetencesT2.PointsGagnes(j) == 21, "21 points au niv. 20");
            Verifie(comp.Apprendre(j, "mur_de_brume", out _),
                    "mur_de_brume appris");
            Verifie(!comp.Apprendre(j, "ancre_de_garde", out string raison)
                    && raison.Length > 0, "prérequis refusé : " + raison);
            Verifie(!comp.Respec(j, out _), "respec refusé au niveau 20");

            // Sauvegarde sidecar v2 + migration v1 (dossier temporaire).
            string dossier = Path.Combine(Path.GetTempPath(),
                                          "aubelia-t2-autotest");
            Directory.CreateDirectory(dossier);
            var saveT1 = new SauvegardeT1(dossier);
            var donnees = SauvegardeT1.DepuisEtat(j, null);
            Verifie(saveT1.SauverPersonnage(1, donnees, true, out _),
                    "fichier v1 écrit");
            var saveT2 = new SauvegardeT2(dossier);
            var migree = saveT2.ChargerExtension(1, out _, out bool depuisV1);
            Verifie(migree != null && depuisV1 && migree.nom == "AutoTest",
                    "migration v1 -> v2");
            var ext = SauvegardeT2.DepuisEtat(j, chaine, comp,
                                              new[] { "foret", "falaises" });
            Verifie(saveT2.SauverExtension(1, ext, out _), "sidecar v2 écrit");
            var relu = saveT2.ChargerExtension(1, out _, out bool migree2);
            Verifie(relu != null && !migree2
                    && relu.quetesT2.terminees.Length >= 12,
                    "sidecar v2 relu, quêtes conservées");
            Verifie(saveT1.ChargerPersonnage(1, out _) != null,
                    "fichier v1 toujours lisible par T1");

            lignes.Add(echecs == 0 ? "AUTO-TEST T2 : TOUT OK"
                                    : $"AUTO-TEST T2 : {echecs} ÉCHEC(S)");
            return string.Join("\n", lignes);
        }
    }
}
