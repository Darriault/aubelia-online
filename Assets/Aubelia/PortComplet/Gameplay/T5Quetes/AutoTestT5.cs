// Auto-test T5 (éditeur, PC de Dave) : éveil complet niveau 50
// simulé sur la logique pure, contrats Standard/Éprouvé (verrou,
// quantités/or doublés, abandon, zone filtrée), création cheveux
// modèle fixe, accessibilité (contraste, taille dégâts, rebinding
// conflit), sauvegarde sidecar v5 + migration v4. Aucun Play Mode
// prétendu ici.
using System.Collections.Generic;
using System.IO;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aubelia.PortComplet.Gameplay.T5Quetes
{
    public static class AutoTestT5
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

            // Joueur fin T4 : niveau 50, boss final + éveil accordés.
            var j = new EtatJoueurT1
            {
                Nom = "AutoTest", ClasseId = "ecuyer",
                EvolutionId = "garde_brume", ElementChoisi = "brume",
                Niveau = 50, Experience = 70830,
                Apparence = "heroine", Cheveux = "heroine_tresse_noir",
            };
            j.AppliquerDeblocage("eveil");
            j.KitDepart();
            j.Inventaire.Or = 10000;
            long orRecompenses = 0;

            var chaine = new ChaineQuetesT5(() => j.Niveau, () => true,
                (q, palier) =>
                {
                    int or = DefinitionsEndgameT5.OrEffectif(q, palier);
                    j.Inventaire.AjouterOr(or);
                    orRecompenses += or;
                    foreach (var item in q.Items)
                        j.Inventaire.Ajouter(item.ItemId,
                            DefinitionsEndgameT5.QuantiteItem(item, palier));
                    if (!string.IsNullOrEmpty(q.DeblocageId))
                        j.AppliquerDeblocage(q.DeblocageId);
                });

            // Éprouvé verrouillé avant l'éveil complet.
            var contrat = DefinitionsEndgameT5.ParId("endgame_sanctuaire_sept");
            Verifie(!chaine.Demarrer(contrat, PalierContratT5.Eprouve),
                    "Éprouvé refusé avant éveil complet");
            Verifie(chaine.Demarrer(contrat, PalierContratT5.Standard),
                    "contrat Standard démarré avant éveil");
            Verifie(chaine.Abandonner(contrat.Id), "contrat abandonnable");
            Verifie(!chaine.Abandonner("eveil_eau_q"),
                    "éveil non abandonnable");

            // Éveil complet : 7 quêtes, retour au donneur à chaque fois.
            foreach (var q in DefinitionsEndgameT5.Eveil)
            {
                Verifie(chaine.Disponible(q), $"{q.Id} disponible niveau 50");
                Verifie(chaine.ParlerPnj(q.DonneurId), $"{q.Id} démarrée");
                long orAvant = orRecompenses;
                foreach (var o in q.Objectifs)
                    chaine.Signaler(o.Type, o.CibleId, o.Quantite,
                                    o.Type == TypeObjectifT1.Atteindre
                                        ? o.CibleId : q.ZoneId);
                // Retour au donneur : prête, drapeau pas accordé,
                // rien d'octroyé avant la remise.
                Verifie(chaine.PreteARendre(q)
                         && !chaine.Terminees.Contains(q.Id)
                         && orRecompenses == orAvant
                         && !j.ADeblocage(q.DeblocageId),
                    $"{q.Id} prête, pas terminée ni payée");
                Verifie(chaine.ParlerPnj(q.DonneurId),
                    $"{q.Id} remise chez le donneur");
                Verifie(chaine.Terminees.Contains(q.Id), $"{q.Id} terminée");
                Verifie(j.ADeblocage(q.DeblocageId),
                        $"drapeau {q.DeblocageId} accordé");
            }
            Verifie(chaine.EveilComplet && chaine.EveilsTermines == 7,
                    "éveil complet 7/7");
            Verifie(j.Niveau == 50, "niveau reste 50 (XP endgame = 0)");

            // Contrat Éprouvé : quantités doublées, or x2,2, zone filtrée.
            Verifie(chaine.Demarrer(contrat, PalierContratT5.Eprouve),
                    "contrat Éprouvé démarré après éveil");
            chaine.Signaler(TypeObjectifT1.Collecter, "coeur_etoile", 1,
                            "elem_hiver"); // mauvaise zone : ignoré
            Verifie(chaine.ProgressionDe(contrat, 2) == 0,
                    "signal hors zone ignoré");
            foreach (var o in contrat.Objectifs)
                chaine.Signaler(o.Type, o.CibleId,
                    DefinitionsEndgameT5.QuantiteEffective(
                        o, PalierContratT5.Eprouve), contrat.ZoneId);
            Verifie(chaine.PreteARendre(contrat)
                     && !chaine.Repetitions.ContainsKey(contrat.Id),
                    "contrat Éprouvé prêt, pas compté avant remise");
            Verifie(chaine.ParlerPnj(contrat.DonneurId),
                    "contrat Éprouvé remis chez le donneur");
            Verifie(chaine.Repetitions[contrat.Id] == 1
                    && chaine.RepetitionsEprouve[contrat.Id] == 1,
                    "répétition Éprouvé comptée");
            Verifie(orRecompenses > 30000,
                    $"or endgame cumulé {orRecompenses}");

            // Création : modèle fixe, cheveux seulement.
            Verifie(CreationPersonnageT5.Valider("heroine",
                        "heroine_tresse_noir").Maillage.Contains("Tresse"),
                    "coiffure héroïne tresse noire valide");
            Verifie(CreationPersonnageT5.Valider("heros",
                        "heroine_tresse_noir").Id == "defaut",
                    "coiffure d'un autre modèle -> repli defaut du modèle");
            Verifie(CreationPersonnageT5.ValiderNom("A").Length > 0
                    && CreationPersonnageT5.ValiderNom("Dave-2").Length == 0,
                    "validation du nom");

            // Accessibilité : contraste doux par défaut, dégâts, touches.
            Verifie(AccessibiliteT5.TailleDegats(28, true)
                    > AccessibiliteT5.TailleDegats(28, false),
                    "critique plus gros que normal");
            string conflit = AccessibiliteT5.DefinirTouche(
                "journal", AccessibiliteT5.Touche("carte"));
            Verifie(conflit.Contains("déjà assignée"),
                    "conflit de touche refusé : " + conflit);
            string okTouche = AccessibiliteT5.DefinirTouche(
                "journal", Key.J);
            Verifie(AccessibiliteT5.Touche("journal") == Key.J, okTouche);
            AccessibiliteT5.ReinitialiserTouches();
            Verifie(AccessibiliteT5.Touche("journal") == Key.L,
                    "touche journal réinitialisée (L)");

            // Sauvegarde v5 : aller-retour + migration v4 absente.
            string dossier = Path.Combine(Path.GetTempPath(),
                                          "aubelia-autotest-t5");
            Directory.CreateDirectory(dossier);
            var sauvegarde = new SauvegardeT5(dossier);
            var donnees = new DonneesExtensionT5
            {
                nom = j.Nom, apparence = j.Apparence, cheveux = j.Cheveux,
                quetesT5 = chaine.Capturer(),
                accessibilite = AccessibiliteT5.Capturer(),
                contratsTermines = 1, contratsEprouveTermines = 1,
            };
            Verifie(sauvegarde.SauverExtension(1, donnees, out string msgSave),
                    "sauvegarde v5 : " + msgSave);
            var relue = sauvegarde.ChargerExtension(1, out string msgLoad,
                                                    out bool migree);
            Verifie(relue != null && !migree && relue.version == 5
                    && relue.cheveux == "heroine_tresse_noir",
                    "relecture v5 : " + msgLoad);
            var chaine2 = new ChaineQuetesT5(() => 50, () => true,
                                             (_, __) => { });
            chaine2.Restaurer(relue.quetesT5);
            Verifie(chaine2.EveilComplet
                    && chaine2.RepetitionsEprouve[contrat.Id] == 1,
                    "instantané v5 restauré (éveil + Éprouvé)");
            // Migration : sidecar v5 absent, v4 absent mais v1 présent
            // via T4 -> refus propre ou migration, jamais de crash.
            var migreeDonnees = sauvegarde.ChargerExtension(
                3, out string msgMig, out bool migreeV4);
            Verifie(migreeDonnees == null || migreeV4,
                    "emplacement 3 sans sauvegarde : " + msgMig);
            try { Directory.Delete(dossier, true); } catch { }

            lignes.Add(echecs == 0
                ? "AUTO-TEST T5 : TOUT PASSE"
                : $"AUTO-TEST T5 : {echecs} ÉCHEC(S)");
            return string.Join("\n", lignes);
        }
    }
}
