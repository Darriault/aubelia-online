// Auto-test T1 hors Play (logique pure + sauvegarde dossier temporaire) :
// simule la chaîne complète 1-10 par les mêmes signaux que le gameplay,
// vérifie déblocages 2/3/5/6/8/10, exp/niveaux, forge +10 échec doux,
// inventaire 11 slots, sauvegarde atomique/backup/refus d'écrasement.
// Lancer via menu Aubelia > T1 > Auto-test (éditeur, PC de Dave).
using System;
using System.Collections.Generic;
using System.IO;
using Aubelia.PortComplet.InterfaceEquipement;
using Aubelia.Quetes;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T1Quetes
{
    public static class AutoTestT1
    {
        sealed class RecompensesTest : IRecompensesT1
        {
            public readonly EtatJoueurT1 Joueur = new EtatJoueurT1();
            public void Octroyer(QuestData q)
            {
                Joueur.Inventaire.AjouterOr(q.or);
                if (!string.IsNullOrEmpty(q.recompenseObjet) &&
                    !CatalogueItems.Existe(q.recompenseObjet))
                    Joueur.ObjetsQuete.Add(q.recompenseObjet);
                Joueur.AppliquerDeblocage(RegistreT1.IdDeblocage(q.Deblocage));
                Joueur.GagnerExperience(q.xp);
            }
        }

        public static string Executer()
        {
            var erreurs = new List<string>();
            void Verifier(bool condition, string nom)
            { if (!condition) erreurs.Add(nom); }

            // --- Chaîne 1-10 complète, signaux gameplay simulés ---
            var recompenses = new RecompensesTest();
            var joueur = recompenses.Joueur;
            joueur.KitDepart();
            var chaine = new ChaineQuetesT1(QuestCatalog.Load().quetes,
                                            recompenses, () => joueur.Niveau);
            Verifier(chaine.Quetes.Count == 10, "10 quêtes T1");
            var deblocagesAttendus = new Dictionary<int, string>
            { {2,"caracteristiques"},{3,"forge"},{5,"classe"},
              {6,"ameliorations"},{8,"accordage"},{10,"evolution"} };
            int garde = 0;
            while (!chaine.Terminee && garde++ < 40)
            {
                var q = chaine.Courante;
                Verifier(joueur.Niveau >= q.niveau,
                    $"niveau suffisant pour {q.id} (zéro grind)");
                var donneurs = RegistreT1.Donneurs(q.id);
                Verifier(donneurs.Length > 0, "donneur stable " + q.id);
                Verifier(chaine.ParlerAuDonneur(donneurs[0].PnjId),
                    "démarrage chez donneur " + q.id);
                long orAvantRemise = joueur.Inventaire.Or;
                foreach (var o in chaine.Objectifs(q))
                {
                    if (o.Type == TypeObjectifT1.Choisir)
                    {
                        string valeur = o.CibleId switch
                        {
                            "classe" => "ecuyer",
                            "element" => "braise",
                            _ => "garde_brume",
                        };
                        chaine.Choisir(o.CibleId, valeur);
                    }
                    else chaine.Signaler(o.Type, o.CibleId, o.Quantite);
                }
                // Retour au donneur : prête, pas terminée, rien
                // d'octroyé avant la remise.
                Verifier(chaine.PreteARendre
                         && !chaine.Terminees.Contains(q.id),
                    "prête à rendre, pas terminée " + q.id);
                Verifier(joueur.Inventaire.Or == orAvantRemise,
                    "or pas octroyé avant remise " + q.id);
                if (deblocagesAttendus.TryGetValue(q.niveau, out string debAvant))
                    Verifier(!joueur.ADeblocage(debAvant),
                        "déblocage pas avant remise " + debAvant);
                Verifier(chaine.ParlerAuDonneur(donneurs[0].PnjId),
                    "remise chez le donneur " + q.id);
                Verifier(chaine.Terminees.Contains(q.id), "terminée " + q.id);
                Verifier(joueur.Inventaire.Or == orAvantRemise + q.or,
                    "or octroyé une fois à la remise " + q.id);
                if (deblocagesAttendus.TryGetValue(q.niveau, out string deb))
                    Verifier(joueur.ADeblocage(deb), "déblocage " + deb);
            }
            Verifier(chaine.Terminee, "chaîne terminée");
            Verifier(joueur.Niveau == 11, "niveau 11 après q10 (exp trame)");
            Verifier(joueur.Inventaire.Or == 30 + 20 + 25 + 40 + 50 + 80 + 100
                     + 120 + 150 + 200 + 300, "or total des récompenses");
            Verifier(joueur.ObjetsQuete.Contains("carnet_noe"), "objet histoire");
            Verifier(joueur.Forge.ForgeDebloquee &&
                     joueur.Forge.AmeliorationsDebloquees &&
                     joueur.Forge.AccordageDebloque, "drapeaux forge");

            // --- Prête rechargée : ni terminée en douce, ni double ---
            {
                var rec2 = new RecompensesTest();
                rec2.Joueur.KitDepart();
                var chaine2 = new ChaineQuetesT1(
                    QuestCatalog.Load().quetes, rec2,
                    () => rec2.Joueur.Niveau);
                var q1 = chaine2.Courante;
                var d1 = RegistreT1.Donneurs(q1.id)[0];
                chaine2.ParlerAuDonneur(d1.PnjId);
                foreach (var o in chaine2.Objectifs(q1))
                    chaine2.Signaler(o.Type, o.CibleId, o.Quantite);
                var instantane = chaine2.Capturer();
                var rec3 = new RecompensesTest();
                rec3.Joueur.KitDepart();
                var chaine3 = new ChaineQuetesT1(
                    QuestCatalog.Load().quetes, rec3,
                    () => rec3.Joueur.Niveau);
                chaine3.Restaurer(instantane);
                Verifier(chaine3.PreteARendre
                         && !chaine3.Terminees.Contains(q1.id),
                    "sauvegarde prête rechargée prête");
                long or3 = rec3.Joueur.Inventaire.Or;
                Verifier(chaine3.ParlerAuDonneur(d1.PnjId)
                         && rec3.Joueur.Inventaire.Or == or3 + q1.or,
                    "remise après rechargement, or une fois");
                // Re-parler : q02 démarre chez la boulangère, pas
                // chez l'aubergiste — aucune double récompense q01.
                Verifier(!chaine3.ParlerAuDonneur(d1.PnjId)
                         && rec3.Joueur.Inventaire.Or == or3 + q1.or,
                    "pas de double récompense q01");
            }

            // --- Inventaire / forge ---
            Verifier(CatalogueItems.Slots.Length == 11, "11 slots");
            Verifier(joueur.Inventaire.Equipe.Count == 8, "kit départ équipé");
            joueur.Inventaire.Ajouter("minerai_fer", 10);
            string avant = joueur.Inventaire.Plus("epee_fer").ToString();
            string r1 = joueur.Forge.TenterAmelioration("epee_fer", 0.0);
            Verifier(joueur.Inventaire.Plus("epee_fer") == 1,
                "forge +1 (tirage forcé) : " + r1 + " avant " + avant);
            // Échec doux : tirage perdant au palier chance < 100
            joueur.Inventaire.Ameliorations["epee_fer"] = 9;
            joueur.Inventaire.Ajouter("minerai_fer", 20);
            joueur.Inventaire.AjouterOr(5000);
            string r2 = joueur.Forge.TenterAmelioration("epee_fer", 0.99);
            Verifier(joueur.Inventaire.Plus("epee_fer") == 9 &&
                     r2.Contains("intacte"), "échec doux +9 intact : " + r2);

            // --- Sauvegarde atomique / backup / refus ---
            string dossier = Path.Combine(Path.GetTempPath(),
                "aubelia-t1-autotest-" + Guid.NewGuid().ToString("N"));
            try
            {
                var sauvegarde = new SauvegardeT1(dossier);
                var donnees = SauvegardeT1.DepuisEtat(joueur, chaine);
                Verifier(sauvegarde.SauverPersonnage(1, donnees, true, out _),
                    "sauvegarde initiale");
                donnees.or += 7;
                Verifier(sauvegarde.SauverPersonnage(1, donnees, false, out _),
                    "sauvegarde 2 (backup créé)");
                Verifier(File.Exists(sauvegarde.CheminPersonnage(1) + ".bak"),
                    "fichier .bak présent");
                var relu = sauvegarde.ChargerPersonnage(1, out _);
                Verifier(relu != null && relu.or == donnees.or &&
                         relu.quetes.terminees.Length == 10, "relecture fidèle");
                // Corrompre le principal -> backup restauré
                File.WriteAllText(sauvegarde.CheminPersonnage(1), "{corrompu");
                var restaure = sauvegarde.ChargerPersonnage(1, out string msgBak);
                Verifier(restaure != null && msgBak.Contains("backup"),
                    "restauration backup : " + msgBak);
                // Refus d'écraser un autre personnage sans confirmation
                var autre = SauvegardeT1.DepuisEtat(joueur, chaine);
                autre.nom = "AutrePersonnage";
                Verifier(!sauvegarde.SauverPersonnage(1, autre, true, out _),
                    "refus écrasement autre personnage");
                // Réglages séparés
                Verifier(sauvegarde.SauverReglages(
                    new DonneesReglagesT1 { presetCamera = 1 }, out _),
                    "réglages séparés");
                Verifier(sauvegarde.ChargerReglages().presetCamera == 1,
                    "relecture réglages");
            }
            finally
            {
                if (Directory.Exists(dossier)) Directory.Delete(dossier, true);
            }

            return erreurs.Count == 0
                ? "Auto-test T1 : OK (chaîne 1-10, déblocages, forge, sauvegarde)"
                : "Auto-test T1 : ÉCHECS\n- " + string.Join("\n- ", erreurs);
        }
    }
}
