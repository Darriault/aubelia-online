// Auto-test T3 (éditeur, PC de Dave) : descente complète 20->35 simulée
// sur la logique pure, boss-gates, contrats/abandon, récolte, marchands
// (achat/vente/stock/T5-T6 jamais en vente), forge +10 (table, échec
// doux, accordages), kits, sauvegarde sidecar v3 + migration v2.
// Aucun Play Mode prétendu ici.
using System;
using System.Collections.Generic;
using System.IO;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.InterfaceEquipement;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T3Quetes
{
    public static class AutoTestT3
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

            // Joueur fin T2 : niveau 20, 10630 XP (épilogue inclus).
            var j = new EtatJoueurT1
            {
                Nom = "AutoTest", ClasseId = "ecuyer",
                EvolutionId = "garde_brume", ElementChoisi = "brume",
                Niveau = 20, Experience = 10630,
            };
            foreach (var d in new[] { "forge", "ameliorations", "accordage",
                                      "classe", "evolution", "eprouve" })
                j.AppliquerDeblocage(d);
            j.KitDepart();
            j.Inventaire.Or = 5000;

            var chaine = new ChaineQuetesT3(() => j.Niveau, () => true, q =>
            {
                j.Inventaire.AjouterOr(q.Or);
                foreach (var item in q.Items)
                    j.Inventaire.Ajouter(item.ItemId, item.Quantite);
                if (!string.IsNullOrEmpty(q.DeblocageId))
                    j.AppliquerDeblocage(q.DeblocageId);
                j.GagnerExperience(q.Xp);
            });

            Verifie(chaine.EtageMaxAccessible == 10 && !chaine.EtageAccessible(11),
                    "étages 11+ verrouillés avant le boss-gate 10");
            foreach (var q in DefinitionsQuetesT3.Histoire)
            {
                Verifie(chaine.Disponible(q),
                        $"{q.Id} disponible au niveau {j.Niveau}");
                Verifie(chaine.ParlerPnj(q.DonneurId), $"{q.Id} démarrée");
                long orAvantQuete = j.Inventaire.Or;
                foreach (var o in q.Objectifs)
                    chaine.Signaler(o.Type, o.CibleId, o.Quantite,
                                    o.Type == TypeObjectifT1.Atteindre
                                        ? o.CibleId : q.ZoneId);
                // Retour au donneur : prête, tranche pas encore
                // ouverte, rien d'octroyé avant la remise.
                Verifie(chaine.PreteARendre(q)
                         && !chaine.Terminees.Contains(q.Id)
                         && j.Inventaire.Or == orAvantQuete,
                    $"{q.Id} prête, pas terminée ni payée");
                if (q.BossGate > 0 && q.BossGate < 50)
                    Verifie(!chaine.EtageAccessible(q.BossGate + 10),
                        $"boss-gate {q.BossGate} pas ouvert avant remise");
                Verifie(chaine.ParlerPnj(q.DonneurId),
                    $"{q.Id} remise chez le donneur");
                Verifie(chaine.Terminees.Contains(q.Id), $"{q.Id} terminée");
                if (q.BossGate > 0 && q.BossGate < 50)
                    Verifie(chaine.EtageAccessible(q.BossGate + 10),
                            $"boss-gate {q.BossGate} ouvre la tranche suivante");
                if (q.Id == "gardien_argent")
                    Verifie(j.Niveau == 30 && j.ADeblocage("specialisation"),
                            $"niveau 30 + spécialisation (niv. {j.Niveau})");
            }
            Verifie(j.Niveau == 35 && j.Experience == 33780,
                    $"niveau 35 exact, XP {j.Experience} = 33780");
            Verifie(chaine.BossGatesVaincus().Count == 5,
                    "5 boss-gates vaincus (10/20/30/40/50)");

            // Contrat répétable + abandon + zone filtrée.
            var contrat = DefinitionsQuetesT3.ParId("contrat_coeur");
            Verifie(chaine.Demarrer(contrat), "contrat_coeur démarré");
            chaine.Signaler(TypeObjectifT1.Collecter, "coeur_montagne", 2,
                            "mines_1_10"); // mauvaise tranche : ignoré
            Verifie(chaine.ProgressionDe(contrat, 0) == 0,
                    "signal hors tranche ignoré");
            Verifie(chaine.Abandonner("contrat_coeur"), "contrat abandonné");
            Verifie(!chaine.Abandonner("profondeurs"),
                    "histoire non abandonnable");

            // Récolte : charges, bonus, épuisement, recharge.
            var noeud = new NoeudRecolteT3("filon_test", "minerai_fer", 4);
            int avant = j.Inventaire.Compte("minerai_fer");
            noeud.Recolter(j.Inventaire, out int qte, 0.1); // bonus +1
            Verifie(qte == 2 && j.Inventaire.Compte("minerai_fer") == avant + 2,
                    "récolte bonus x2 (tirage 0,1)");
            noeud.Recolter(j.Inventaire, out _, 0.9);
            noeud.Recolter(j.Inventaire, out _, 0.9);
            noeud.Recolter(j.Inventaire, out int qteVide, 0.9);
            Verifie(qteVide == 0, "nœud épuisé après 3 charges");
            noeud.Tick(181f);
            Verifie(noeud.Disponible && noeud.Charges == 3,
                    "nœud rechargé après respawn");

            // Marchands : achat, stock limité, T5 jamais en vente, vente.
            var eco = new EconomieT3(j.Inventaire);
            long orAvant = j.Inventaire.Or;
            eco.Acheter("comptoir_palier15", "potion_sante");
            Verifie(j.Inventaire.Or == orAvant - 55, "achat potion 55 or");
            for (int i = 0; i < 5; i++)
                eco.Acheter("comptoir_palier15", "minerai_fer");
            int ferApresStock = j.Inventaire.Compte("minerai_fer");
            string msgStock = eco.Acheter("comptoir_palier15", "minerai_fer");
            Verifie(j.Inventaire.Compte("minerai_fer") == ferApresStock
                    && msgStock.Contains("stock épuisé"),
                    "stock limité de matériaux épuisé");
            string msgT5 = eco.Acheter("comptoir_palier45", "minerai_adamantite");
            Verifie(msgT5.Contains("ne s'achète pas"),
                    "matériau T5 jamais en vente");
            long orAvantVente = j.Inventaire.Or;
            eco.Vendre("minerai_fer");
            Verifie(j.Inventaire.Or == orAvantVente + 14,
                    "revente minerai de fer 14 or (40 % de 35)");

            // Forge +10 : table cohérente, échec doux, accordage visible.
            var table = ForgeT3.TableComplete("epee_braise");
            Verifie(table.Count == 10 && table[0].Chance == 100
                    && table[9].Chance == 35
                    && table[9].AlphaLueur > table[0].AlphaLueur,
                    "table +1..+10 epee_braise (chances/lueur)");
            var coutReel = j.Forge.CoutProchainPlus("epee_fer");
            var ligneReelle = ForgeT3.TableComplete("epee_fer")
                [j.Inventaire.Plus("epee_fer")];
            Verifie(coutReel.Or == ligneReelle.Or
                    && coutReel.Nombre == ligneReelle.Nombre
                    && coutReel.Materiau == ligneReelle.MateriauId,
                    "table T3 = CoutProchainPlus ForgeAubelia");
            j.Inventaire.Ajouter("minerai_fer", 50);
            j.Inventaire.AjouterOr(100000);
            ForgeT3.TenterAmelioration(j.Forge, j.Inventaire, "epee_fer", 0.0);
            ForgeT3.TenterAmelioration(j.Forge, j.Inventaire, "epee_fer", 0.0);
            int plusAvantEchec = j.Inventaire.Plus("epee_fer");
            string msgEchec = "";
            for (int i = 0; i < 20 && j.Inventaire.Plus("epee_fer") == plusAvantEchec; i++)
                msgEchec = ForgeT3.TenterAmelioration(
                    j.Forge, j.Inventaire, "epee_fer", 0.999);
            Verifie(j.Inventaire.Plus("epee_fer") == plusAvantEchec
                    && msgEchec.Contains("intacte"),
                    "échec doux : pièce intacte, sans recul");
            j.Inventaire.Ajouter("seve", 3);
            j.Forge.PalierLame = 2;
            ForgeT3.TenterAccordage(j.Forge, "braise");
            var accordages = ForgeT3.AccordagesVisibles(j.Forge);
            Verifie(accordages.Count == 4
                    && accordages.Exists(a => a.Id == "braise" && a.Actif
                        && a.LueurResources == "AubeliaForge/lueur_braise"),
                    "accordage braise actif et visible (lueur réelle)");

            // Kits : 6 kits × 11 pièces, résumé cohérent.
            var kits = ForgeT3.TousKits(j.Inventaire, j.Forge);
            Verifie(kits.Count == 6
                    && kits.TrueForAll(k => k.PiecesTotal == 11),
                    "6 kits × 11 pièces");

            // Sauvegarde v3 + migration v2 (dossier temporaire).
            string dossier = Path.Combine(Path.GetTempPath(),
                                          "aubelia-t3-autotest");
            Directory.CreateDirectory(dossier);
            foreach (var f in Directory.GetFiles(dossier)) File.Delete(f);
            var sauvegarde = new SauvegardeT3(dossier);
            var donnees = new DonneesExtensionT3
            {
                nom = "AutoTest", etageMaxAtteint = 37,
                quetesT3 = chaine.Capturer(),
            };
            Verifie(sauvegarde.SauverExtension(1, donnees, out _),
                    "sauvegarde v3 écrite");
            var relu = sauvegarde.ChargerExtension(1, out _, out bool migree);
            Verifie(relu != null && !migree && relu.etageMaxAtteint == 37
                    && relu.quetesT3.terminees.Length
                       == chaine.Terminees.Count,
                    "sauvegarde v3 relue (étage/quêtes)");
            // Migration : sidecar v3 absent, extension v2 présente.
            File.Delete(sauvegarde.CheminExtension(1));
            var sauvegardeT2 = new Aubelia.PortComplet.Gameplay.T2Quetes
                .SauvegardeT2(dossier);
            sauvegardeT2.SauverExtension(1,
                new Aubelia.PortComplet.Gameplay.T2Quetes.DonneesExtensionT2
                { nom = "AutoTest", zoneId = "crypte" }, out _);
            var migre = sauvegarde.ChargerExtension(1, out string msgMig,
                                                    out bool migreeV2);
            Verifie(migre != null && migreeV2 && migre.nom == "AutoTest"
                    && migre.etageMaxAtteint == 0,
                    "migration v2 -> v3 (" + msgMig + ")");

            lignes.Add(echecs == 0
                ? $"Auto-test T3 : {lignes.Count} contrôles, 0 échec."
                : $"Auto-test T3 : {echecs} ÉCHEC(S) sur {lignes.Count}.");
            return string.Join("\n", lignes);
        }
    }
}
