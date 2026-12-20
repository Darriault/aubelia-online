// Aubelia Online — Port complet T3, lot Physique/Son (Mines 1-50).
// Catalogue des etages : 5 tranches de 10, boss-gate aux etages
// 10/20/30/40/50 (registre zones : mines, spawn_etage_1,
// mines_etage_suivant "boss:tous_les_10_etages"), materiaux par palier
// repris EXACTEMENT de ForgeAubelia (ids + sources), element physique
// dominant par tranche (brume/glace/lave souterraines). Aucune
// generation de decor ici : l'assemblage des galeries = lot Monde/Art,
// images/modeles poses en scene (aucun design par code, regle Dave).
// Flags boss : noms proposes a aligner avec le lot sauvegarde avant
// transfert (aucun flag mines_* n'existe encore dans le projet).
using System;
using System.Collections.Generic;

namespace Aubelia.PortComplet.PhysiqueAudio.T3
{
    public enum ElementMinesT3 { Roche, BrumeSouterraine, GlaceProfonde, Lave, CoeurMixte }

    [Serializable]
    public sealed class TranchePhysiqueMinesT3
    {
        public int EtageMin, EtageMax;
        public string Libelle;
        public ElementMinesT3 Element;
        public int NiveauConseilleMin, NiveauConseilleMax;
        public string[] MateriauxMinerai;   // ids ForgeAubelia, jamais renommes
        public string[] MateriauxCristal;
        public string NotePhysique;
    }

    [Serializable]
    public sealed class BossGateT3
    {
        public int Etage;                    // 10/20/30/40/50
        public string FlagVictoire;          // propose, a aligner sauvegarde
        public string Libelle;
        public bool Final;                   // etage 50 : pas de descente apres
    }

    public static class EtagesMinesT3
    {
        public const int EtageMin = 1, EtageMax = 50;

        static readonly TranchePhysiqueMinesT3[] Tranches =
        {
            new TranchePhysiqueMinesT3 { EtageMin = 1, EtageMax = 10,
                Libelle = "Galeries de roche et rails",
                Element = ElementMinesT3.Roche,
                NiveauConseilleMin = 10, NiveauConseilleMax = 20,
                MateriauxMinerai = new[] { "minerai_fer", "minerai_acier_noir",
                    "minerai_argent_lunaire", "minerai_orichalque" },
                MateriauxCristal = new[] { "eclat_cristal", "cristal_azur",
                    "cristal_royal" },
                NotePhysique = "Wagonnets sur rails, eboulis, ascenseurs, " +
                    "filons fer etage 4, cristaux etages 8-9 (sources forge)." },
            new TranchePhysiqueMinesT3 { EtageMin = 11, EtageMax = 20,
                Libelle = "Galeries de brume souterraine",
                Element = ElementMinesT3.BrumeSouterraine,
                NiveauConseilleMin = 20, NiveauConseilleMax = 26,
                MateriauxMinerai = new[] { "minerai_orichalque" },
                MateriauxCristal = new[] { "cristal_brume", "cristal_royal" },
                NotePhysique = "ZoneBrumeT2 reutilisee sous terre : " +
                    "visibilite monstres reduite, regen 1,5 PV/s par hook." },
            new TranchePhysiqueMinesT3 { EtageMin = 21, EtageMax = 30,
                Libelle = "Glace profonde",
                Element = ElementMinesT3.GlaceProfonde,
                NiveauConseilleMin = 26, NiveauConseilleMax = 32,
                MateriauxMinerai = new[] { "minerai_adamantite" },
                MateriauxCristal = new[] { "cristal_azur", "cristal_astral" },
                NotePhysique = "Sols Glace reels (glisse ~6,6 m depuis la " +
                    "course, froid), wagonnets a freinage long sur rails geles." },
            new TranchePhysiqueMinesT3 { EtageMin = 31, EtageMax = 40,
                Libelle = "Rivieres de lave",
                Element = ElementMinesT3.Lave,
                NiveauConseilleMin = 32, NiveauConseilleMax = 38,
                MateriauxMinerai = new[] { "minerai_adamantite", "coeur_montagne" },
                MateriauxCristal = new[] { "cristal_astral" },
                NotePhysique = "Nappes Lave reelles 18 PV/s + brulure, " +
                    "croute refroidie franchissable, vapeur si eau versee." },
            new TranchePhysiqueMinesT3 { EtageMin = 41, EtageMax = 50,
                Libelle = "Coeur de la montagne",
                Element = ElementMinesT3.CoeurMixte,
                NiveauConseilleMin = 38, NiveauConseilleMax = 45,
                MateriauxMinerai = new[] { "coeur_montagne" },
                MateriauxCristal = new[] { "coeur_etoile" },
                NotePhysique = "Lave + cristaux + brume combines, boss " +
                    "final etage 50. Sources forge : boss 30/40 vaincus." },
        };

        static readonly BossGateT3[] Gates =
        {
            Gate(10, "Gardien des Mines (filons profonds, source forge)"),
            Gate(20, "Boss de l'etage 20 (adamantite 21-30 apres victoire)"),
            Gate(30, "Boss de l'etage 30"),
            Gate(40, "Boss de l'etage 40"),
            Gate(50, "Boss final du coeur de la montagne"),
        };

        static BossGateT3 Gate(int etage, string libelle) => new BossGateT3
        {
            Etage = etage, Libelle = libelle, Final = etage >= EtageMax,
            FlagVictoire = "mines_boss_" + etage + "_vaincu",
        };

        public static IReadOnlyList<TranchePhysiqueMinesT3> ToutesTranches => Tranches;
        public static IReadOnlyList<BossGateT3> TousBossGates => Gates;

        public static bool EtageValide(int etage)
            => etage >= EtageMin && etage <= EtageMax;
        public static bool EstEtageBoss(int etage)
            => EtageValide(etage) && etage % 10 == 0;

        public static TranchePhysiqueMinesT3 TrancheDe(int etage)
        {
            foreach (var t in Tranches)
                if (etage >= t.EtageMin && etage <= t.EtageMax) return t;
            return null;
        }

        public static BossGateT3 BossGateDe(int etage)
        {
            foreach (var g in Gates) if (g.Etage == etage) return g;
            return null;
        }

        /// <summary>Descente etage -> etage+1 : libre sauf franchissement
        /// d'un boss-gate (10->11 etc.) sans le flag de victoire, et
        /// jamais au-dela de 50. Le refus nomme le boss a vaincre :
        /// aucun chemin inutile, la porte dit pourquoi (logique Dave).</summary>
        public static bool PeutDescendre(int etageActuel,
            Func<string, bool> flagVrai, out string raison)
        {
            raison = "";
            if (!EtageValide(etageActuel))
            { raison = "Etage hors 1-50 : " + etageActuel; return false; }
            if (etageActuel >= EtageMax)
            { raison = "Etage 50 : fond des Mines, pas de descente."; return false; }
            var gate = BossGateDe(etageActuel);
            if (gate != null && (flagVrai == null || !flagVrai(gate.FlagVictoire)))
            {
                raison = "Boss-gate etage " + gate.Etage + " : vaincre " +
                         gate.Libelle + " avant de descendre.";
                return false;
            }
            return true;
        }

        public static List<string> VerifierCatalogue()
        {
            var problemes = new List<string>();
            int attendu = EtageMin;
            foreach (var t in Tranches)
            {
                if (t.EtageMin != attendu)
                    problemes.Add("Tranche " + t.Libelle + " commence a " +
                        t.EtageMin + ", attendu " + attendu + " (trou/chevauchement).");
                if (t.EtageMax - t.EtageMin != 9)
                    problemes.Add("Tranche " + t.Libelle + " != 10 etages.");
                attendu = t.EtageMax + 1;
            }
            if (attendu != EtageMax + 1)
                problemes.Add("Tranches couvrent jusqu'a " + (attendu - 1) + ", pas 50.");
            foreach (var g in Gates)
            {
                if (!EstEtageBoss(g.Etage))
                    problemes.Add("Boss-gate hors multiple de 10 : " + g.Etage);
                if (string.IsNullOrEmpty(g.FlagVictoire))
                    problemes.Add("Boss-gate " + g.Etage + " sans flag.");
            }
            if (Gates.Length != 5) problemes.Add("Boss-gates != 5.");
            return problemes;
        }
    }
}
