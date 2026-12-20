// Auto-test hors Play (logique pure) : appeler Executer() depuis un menu
// Editor, un test NUnit ou la console — aucun Play Mode requis.
// Retourne un rapport ligne par ligne, "ÉCHEC" si un contrôle casse.
using System.Collections.Generic;
using System.Text;

namespace Aubelia.PortComplet.InterfaceEquipement
{
    public static class AutoTestInterfaceEquipement
    {
        public static string Executer()
        {
            var sb = new StringBuilder();
            int ok = 0, ko = 0;
            void Verifie(bool cond, string nom)
            { if (cond) { ok++; sb.AppendLine("OK   " + nom); }
              else { ko++; sb.AppendLine("ÉCHEC " + nom); } }

            // Catalogue : 66 équipements = 11 slots x 6 kits, +2 consommables.
            int equip = 0;
            foreach (var i in CatalogueItems.Tous) if (i.EstEquipement) equip++;
            Verifie(CatalogueItems.Tous.Length == 68, "catalogue 68 définitions");
            Verifie(equip == 66, "66 équipements");
            Verifie(CatalogueItems.Slots.Length == 11, "11 slots");
            foreach (var kit in CatalogueItems.Kits)
                Verifie(CatalogueItems.DuKit(kit.Id).Count == 11,
                    "kit complet 11 pièces : " + kit.Nom);
            var slotsParKit = new HashSet<string>();
            foreach (var i in CatalogueItems.DuKit("braise")) slotsParKit.Add(i.Slot);
            Verifie(slotsParKit.Count == 11, "kit Braise couvre les 11 slots sans doublon");

            // Bonus +10 (port upgrade_bonus) : arme atk+10, armure def+5...
            Verifie(CatalogueItems.BonusPlus("epee_braise", 10)["atk"] == 10,
                "arme +10 : +10 attaque");
            Verifie(CatalogueItems.StatsAvecPlus("armure_plaques", 10)["def"] == 13 + 5,
                "armure plaques +10 : défense 18");
            Verifie(CatalogueItems.BonusPlus("epee_fer", 0).Count == 0, "+0 sans bonus");

            // Inventaire / équipement / économie.
            var etat = new EtatInventaireEquipement { Niveau = 20, Or = 5000 };
            etat.Ajouter("epee_braise"); etat.Ajouter("epee_fer");
            Verifie(etat.Equiper("epee_braise").Contains("équipé"), "équiper épée de braise");
            Verifie(etat.Equiper("epee_fer").Contains("équipé"), "échanger d'arme");
            Verifie(etat.Compte("epee_braise") == 1, "ancienne arme revenue au sac");
            Verifie(etat.RetirerSlot("arme").Contains("retiré"), "retirer le slot arme");
            etat.Niveau = 1;
            etat.Ajouter("baton_cristal");
            Verifie(etat.Equiper("baton_cristal").Contains("requiert le niveau 16"),
                "niveau requis bloquant");
            etat.Niveau = 20;
            Verifie(etat.PrixRevente("epee_fer") == 36, "revente boutique 40 % (90→36)");
            Verifie(etat.PrixRevente("coeur_brume") == 0, "découverte invendable");
            long avant = etat.Or;
            Verifie(etat.Acheter("potion_sante").Contains("+1"), "achat potion 55 or");
            Verifie(etat.Or == avant - 55, "or débité à l'achat");

            // Forge : coûts, échec doux, +10, accordages, fabrications.
            var forge = new ForgeAubelia(etat)
            { ForgeDebloquee = true, AmeliorationsDebloquees = true, AccordageDebloque = true };
            var cout = forge.CoutProchainPlus("epee_braise"); // niv.12 épique, minerai T3
            Verifie(cout != null && cout.Cible == 1 && cout.Chance == 100 &&
                    cout.Materiau == "minerai_argent_lunaire" && cout.Nombre == 3,
                "coût +1 épée de braise (minerai T3 x3, 100 %)");
            etat.Ajouter("minerai_argent_lunaire", 50);
            Verifie(forge.TenterAmelioration("epee_braise", 0.99).Contains("+1"),
                "+1 garanti (100 %)");
            // Échec doux forcé au +3 (95 %) : tirage 0,99 → raté, + inchangé.
            forge.TenterAmelioration("epee_braise", 0.0);
            long orAvant = etat.Or;
            string echec = forge.TenterAmelioration("epee_braise", 0.99);
            Verifie(echec.Contains("intacte") && etat.Plus("epee_braise") == 2 &&
                    etat.Or < orAvant, "échec doux : pas de recul, coût consommé");
            for (int i = 0; i < 12; i++) forge.TenterAmelioration("epee_braise", 0.0);
            Verifie(etat.Plus("epee_braise") == 10, "plafond +10");
            Verifie(forge.CoutProchainPlus("epee_braise") == null, "plus de coût à +10");
            Verifie(ForgeAubelia.AlphaLueur(10) > ForgeAubelia.AlphaLueur(1) &&
                    ForgeAubelia.EchelleLueur(10) > ForgeAubelia.EchelleLueur(1) &&
                    ForgeAubelia.AlphaLueur(0) == 0f, "lueur grandit à chaque +1");
            Verifie(forge.CouleurLueur("epee_braise") == "neutre", "lueur arme sans accordage");
            forge.PalierLame = 2;
            etat.Ajouter("seve", 3);
            Verifie(forge.TenterAccordage("braise").Contains("Accordage de braise"),
                "accordage Braise posé");
            Verifie(forge.CouleurLueur("epee_braise") == "braise",
                "lueur arme = couleur d'accordage");
            Verifie(forge.CouleurLueur("armure_plaques") == "neutre" &&
                    forge.CouleurLueur("bottes_fer") == "argente", "lueurs armure/autres pièces");
            etat.Ajouter("minerai_fer", 10);
            Verifie(forge.TenterFabrication("casque_fer").Contains("Casque de fer"),
                "fabrication casque de fer");
            Verifie(ForgeAubelia.Fabrications.Count == 16, "16 fabrications");
            Verifie(ForgeAubelia.Accordages.Count == 4, "4 accordages");

            // Caractéristiques + pile Échap.
            var carac = new Caracteristiques();
            Verifie(carac.PointsLibres(6) == 10, "points caractéristiques niv.6 = 10");
            Verifie(carac.Ajuster("for", 3, 6) && carac.Valeurs["for"] == 8,
                "allocation Force +3");
            var pile = new PileEchap();
            pile.Ouvrir("inventaire"); pile.Ouvrir("confirmation");
            Verifie(pile.SurEchap() == "fermer:confirmation", "Échap ferme la confirmation d'abord");
            Verifie(pile.SurEchap() == "fermer:inventaire", "Échap ferme le panneau");
            Verifie(pile.SurEchap() == "ouvrir_menu", "Échap ouvre le menu");
            Verifie(pile.SurEchap() == "fermer_menu", "Échap ferme le menu");

            sb.AppendLine($"TOTAL : {ok} OK, {ko} échec(s)");
            return sb.ToString();
        }
    }
}
