// Auto-test T4 (éditeur, PC de Dave) : Acte II complet 35->50 simulé
// sur la logique pure, cartes débloquées par gates, contrats des
// branches/abandon/zone filtrée, récolte hauts paliers, marchands de
// village (achat/vente/stock/T5-T6 jamais en vente), prix de repos,
// spécialisation (choix gratuit, changement payant, refus explicites),
// sauvegarde sidecar v4 + migration v3. Aucun Play Mode prétendu ici.
using System.Collections.Generic;
using System.IO;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T3Quetes;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T4Quetes
{
    public static class AutoTestT4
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

            // Joueur fin T3 : niveau 35 exact, 33780 XP, spécialisation.
            var j = new EtatJoueurT1
            {
                Nom = "AutoTest", ClasseId = "ecuyer",
                EvolutionId = "garde_brume", ElementChoisi = "brume",
                Niveau = 35, Experience = 33780,
            };
            foreach (var d in new[] { "forge", "ameliorations", "accordage",
                                      "classe", "evolution", "eprouve",
                                      "specialisation", "mines_50" })
                j.AppliquerDeblocage(d);
            j.KitDepart();
            j.Inventaire.Or = 8000;

            var chaine = new ChaineQuetesT4(() => j.Niveau, () => true, q =>
            {
                j.Inventaire.AjouterOr(q.Or);
                foreach (var item in q.Items)
                    j.Inventaire.Ajouter(item.ItemId, item.Quantite);
                if (!string.IsNullOrEmpty(q.DeblocageId))
                    j.AppliquerDeblocage(q.DeblocageId);
                j.GagnerExperience(q.Xp);
            });

            Verifie(chaine.CartesDebloquees().Count == 1
                    && chaine.CarteDebloquee("elem_hiver")
                    && !chaine.CarteDebloquee("elem_foret_profonde")
                    && chaine.CarteDebloquee("lac_miroir"),
                    "Val de Givre + branches ouverts, forêt verrouillée");
            foreach (var q in DefinitionsQuetesT4.Histoire)
            {
                Verifie(chaine.Disponible(q),
                        $"{q.Id} disponible au niveau {j.Niveau}");
                Verifie(chaine.ParlerPnj(q.DonneurId), $"{q.Id} démarrée");
                long orAvantQuete = j.Inventaire.Or;
                foreach (var o in q.Objectifs)
                {
                    // Gate : accordage posé comme le ferait le
                    // coordinateur avant de signaler l'interactable.
                    string zoneGate = DefinitionsQuetesT4.ZoneDeGate(o.CibleId);
                    if (zoneGate.Length > 0)
                        chaine.GatesOuvertes.Add(zoneGate);
                    chaine.Signaler(o.Type, o.CibleId, o.Quantite,
                                    o.Type == TypeObjectifT1.Atteindre
                                        ? o.CibleId : q.ZoneId);
                }
                // Retour au donneur : prête, carte pas encore
                // ouverte, rien d'octroyé avant la remise.
                Verifie(chaine.PreteARendre(q)
                         && !chaine.Terminees.Contains(q.Id)
                         && j.Inventaire.Or == orAvantQuete,
                    $"{q.Id} prête, pas terminée ni payée");
                if (q.DeblocageId.StartsWith("carte_"))
                    Verifie(!chaine.CarteDebloquee(
                                q.DeblocageId.Substring(6)),
                        $"{q.Id} carte pas ouverte avant remise");
                Verifie(chaine.ParlerPnj(q.DonneurId),
                    $"{q.Id} remise chez le donneur");
                Verifie(chaine.Terminees.Contains(q.Id), $"{q.Id} terminée");
                if (q.DeblocageId.StartsWith("carte_"))
                    Verifie(chaine.CarteDebloquee(q.DeblocageId.Substring(6)),
                            $"{q.Id} ouvre la carte suivante");
            }
            Verifie(j.Niveau == 50 && j.Experience == 70830,
                    $"niveau 50 exact, XP {j.Experience} = 70830");
            Verifie(j.ADeblocage("eveil"), "éveil accordé (boss final)");
            Verifie(chaine.CartesDebloquees().Count == 6
                    && chaine.GatesOuvertes.Count == 5,
                    "6 cartes ouvertes, 5 gates d'histoire traversées");

            // Contrat de branche répétable + abandon + zone filtrée.
            var contrat = DefinitionsQuetesT4.ParId("contrat_sanctuaire_sept");
            Verifie(chaine.Demarrer(contrat), "contrat_sanctuaire_sept démarré");
            chaine.Signaler(TypeObjectifT1.Collecter, "coeur_etoile", 1,
                            "elem_hiver"); // mauvaise zone : ignoré
            Verifie(chaine.ProgressionDe(contrat, 2) == 0,
                    "signal hors zone ignoré");
            Verifie(chaine.Abandonner("contrat_sanctuaire_sept"),
                    "contrat abandonné");
            Verifie(!chaine.Abandonner("route_du_givre"),
                    "histoire non abandonnable");

            // Récolte hauts paliers : charges, bonus, épuisement, recharge.
            var noeud = new NoeudRecolteT4("gisement_test", "coeur_etoile",
                                           "elem_coeur");
            int avant = j.Inventaire.Compte("coeur_etoile");
            noeud.Recolter(j.Inventaire, out int qte, 0.1); // bonus +1
            Verifie(qte == 2 && j.Inventaire.Compte("coeur_etoile") == avant + 2,
                    "récolte bonus x2 (tirage 0,1)");
            noeud.Recolter(j.Inventaire, out _, 0.9);
            noeud.Recolter(j.Inventaire, out _, 0.9);
            noeud.Recolter(j.Inventaire, out int qteVide, 0.9);
            Verifie(qteVide == 0, "nœud épuisé après 3 charges");
            noeud.Tick(241f);
            Verifie(noeud.Disponible && noeud.Charges == 3,
                    "nœud rechargé après respawn");
            Verifie(MateriauxT4.RecoltablesZone("elem_coeur")
                        .TrueForAll(m => m.Palier == 6),
                    "Cœur : matériaux T6 seulement");

            // Marchands de village : achat, stock T4, T5 jamais, vente.
            var eco = new EconomieT4(j.Inventaire);
            long orAvant = j.Inventaire.Or;
            eco.Acheter("pnj_seve_louise", "potion_doree");
            Verifie(j.Inventaire.Or == orAvant - 160,
                    "achat grande potion dorée 160 or");
            eco.Acheter("pnj_seve_louise", "cristal_royal");
            eco.Acheter("pnj_seve_louise", "cristal_royal");
            int cristalApresStock = j.Inventaire.Compte("cristal_royal");
            string msgStock = eco.Acheter("pnj_seve_louise", "cristal_royal");
            Verifie(j.Inventaire.Compte("cristal_royal") == cristalApresStock
                    && msgStock.Contains("stock épuisé"),
                    "stock limité T4 épuisé (2 cristaux royaux)");
            string msgT5 = eco.Acheter("pnj_seve_louise", "minerai_adamantite");
            Verifie(msgT5.Contains("ne s'achète pas"),
                    "matériau T5 jamais en vente");
            string msgCamp = eco.Acheter("pnj_patineur_perdu", "potion_sante");
            Verifie(msgCamp.Contains("Pas de marchand"),
                    "camp de branche sans marchand");
            Verifie(EconomieT4.PrixRepos("elem_hiver") == 120
                    && EconomieT4.PrixRepos("elem_coeur") == 380
                    && EconomieT4.PrixRepos("lac_miroir") == 0,
                    "prix de repos 120 (Givreval) → 380 (Seuil), camp 0");

            // Spécialisation : choix gratuit, changement payant, refus.
            var spe = new EtatSpecialisationT4();
            long orAvantSpe = j.Inventaire.Or;
            string msgChoix = spe.Choisir(j, "garde_brume_rempart");
            Verifie(spe.BrancheId == "garde_brume_rempart"
                    && j.Inventaire.Or == orAvantSpe
                    && msgChoix.Contains("Rempart de brume"),
                    "premier choix gratuit (Rempart de brume)");
            string msgAutreEvo = spe.Choisir(j, "lame_cendres_duel");
            Verifie(msgAutreEvo.Contains("pas ton évolution")
                    && spe.BrancheId == "garde_brume_rempart",
                    "branche d'une autre évolution refusée");
            string msgChangement = spe.Choisir(j, "garde_brume_veille");
            Verifie(spe.BrancheId == "garde_brume_veille"
                    && j.Inventaire.Or == orAvantSpe
                       - SpecialisationT4.PrixChangement
                    && spe.Changements == 1,
                    "changement de branche payant (1500 or)");
            var jSansSpe = new EtatJoueurT1 { Niveau = 20 };
            Verifie(SpecialisationT4.RaisonsIndisponible(jSansSpe).Count == 2,
                    "refus explicites sans spécialisation ni évolution");

            // Sauvegarde v4 + migration v3 (dossier temporaire).
            string dossier = Path.Combine(Path.GetTempPath(),
                                          "aubelia-t4-autotest");
            Directory.CreateDirectory(dossier);
            foreach (var f in Directory.GetFiles(dossier)) File.Delete(f);
            var sauvegarde = new SauvegardeT4(dossier);
            var donnees = new DonneesExtensionT4
            {
                nom = "AutoTest", zoneId = "elem_coeur",
                quetesT4 = chaine.Capturer(),
                brancheSpecialisation = spe.BrancheId,
                changementsSpecialisation = spe.Changements,
            };
            Verifie(sauvegarde.SauverExtension(1, donnees, out _),
                    "sauvegarde v4 écrite");
            var relu = sauvegarde.ChargerExtension(1, out _, out bool migree);
            Verifie(relu != null && !migree
                    && relu.brancheSpecialisation == "garde_brume_veille"
                    && relu.quetesT4.terminees.Length
                       == chaine.Terminees.Count
                    && relu.quetesT4.gatesOuvertes.Length == 5,
                    "sauvegarde v4 relue (branche/quêtes/gates)");
            // Migration : sidecar v4 absent, extension v3 présente.
            File.Delete(sauvegarde.CheminExtension(1));
            var sauvegardeT3 = new SauvegardeT3(dossier);
            sauvegardeT3.SauverExtension(1,
                new DonneesExtensionT3
                { nom = "AutoTest", zoneId = "mines_41_50",
                  etageMaxAtteint = 50 }, out _);
            var migre = sauvegarde.ChargerExtension(1, out string msgMig,
                                                    out bool migreeV3);
            Verifie(migre != null && migreeV3 && migre.nom == "AutoTest"
                    && migre.quetesT4.terminees.Length == 0
                    && migre.brancheSpecialisation == "",
                    "migration v3 -> v4 (" + msgMig + ")");

            lignes.Add(echecs == 0
                ? $"Auto-test T4 : {lignes.Count} contrôles, 0 échec."
                : $"Auto-test T4 : {echecs} ÉCHEC(S) sur {lignes.Count}.");
            return string.Join("\n", lignes);
        }
    }
}
