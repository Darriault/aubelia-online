// Matériaux T3 — logique pure. Table complète des 18 matériaux de forge
// (3 familles minerai/cuir/cristal × paliers T1-T6, ids ForgeAubelia
// existants) avec noms d'affichage (corrige le défaut nommé « noms en id
// dans les messages forge »), sources/étages de récolte dans les Mines
// 1-50, valeurs alignées sur EtatInventaireEquipement (PrixBoutique T1,
// ValeursMateriaux T2-T6 ; revente 40 %). Récolte : nœuds à charges
// (filons de minerai, gisements de cristal, bêtes à cuir) qui se
// rechargent avec le temps — le Monde pose les nœuds, ici la logique.
// Aucun matériau inventé, aucune icône par code (matériaux sans icône
// catalogue : affichage texte + nom, limite nommée dans la doc).
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.InterfaceEquipement;

namespace Aubelia.PortComplet.Gameplay.T3Quetes
{
    public sealed class MateriauT3
    {
        public string Id, Nom, Famille, Source, Recolte;
        public int Palier;              // 1..6
        public int EtageMin, EtageMax;  // récolte principale (Mines)
        public int Valeur;              // prix de base (achat marchand)
        public int PrixVente => Math.Max(1, (int)(Valeur * 0.4));
    }

    public static class MateriauxT3
    {
        static MateriauT3 M(string id, string nom, string famille, int palier,
                            int etageMin, int etageMax, int valeur,
                            string source, string recolte) =>
            new MateriauT3
            {
                Id = id, Nom = nom, Famille = famille, Palier = palier,
                EtageMin = etageMin, EtageMax = etageMax, Valeur = valeur,
                Source = source, Recolte = recolte,
            };

        /// <summary>18 matériaux de forge, ordre famille puis palier.</summary>
        public static readonly MateriauT3[] Tous =
        {
            // Minerai (filons à la pioche).
            M("minerai_fer","Minerai de fer","minerai",1,1,10,35,
              "Mines étages 1-10, rats et slimes des galeries","Filon de fer"),
            M("minerai_acier_noir","Minerai d'acier noir","minerai",2,6,20,90,
              "Mines étages 6-20, galeries profondes et taupes d'acier","Filon d'acier noir"),
            M("minerai_argent_lunaire","Minerai d'argent lunaire","minerai",3,8,30,180,
              "Mines étages 8-30, veines qui captent la lumière des cristaux","Filon d'argent lunaire"),
            M("minerai_orichalque","Minerai d'orichalque","minerai",4,10,40,360,
              "Mines étage 10 puis 15-40, filons profonds et Gardiens","Filon d'orichalque"),
            M("minerai_adamantite","Minerai d'adamantite","minerai",5,21,50,750,
              "Mines étages 21-50, boss de l'étage 20 vaincu","Filon d'adamantite"),
            M("coeur_montagne","Cœur de montagne","minerai",6,31,50,1600,
              "Mines étages 31-50, boss des étages 30/40 vaincus","Affleurement du cœur"),
            // Cuir (bêtes des galeries et des champs).
            M("cuir","Cuir","cuir",1,1,10,25,
              "Gobelins des Abords, bêtes des Mines étages 1-10","Bêtes des galeries"),
            M("cuir_renforce","Cuir renforcé","cuir",2,11,20,70,
              "Bêtes des Mines étages 11-20, loups de la forêt","Bêtes des galeries"),
            M("cuir_loup","Cuir de loup","cuir",3,15,30,140,
              "Loups et dryades des Falaises, bêtes des Mines 15-30","Bêtes des galeries"),
            M("cuir_ombre","Cuir d'ombre","cuir",4,21,40,300,
              "Araignée-mère, Crypte de brume, Mines étages 21-40","Bêtes d'ombre"),
            M("cuir_draconique","Cuir draconique","cuir",5,31,50,650,
              "Boss et contrats profonds, Mines étages 31-50","Bêtes draconiques"),
            M("cuir_primordial","Cuir primordial","cuir",6,41,50,1400,
              "Boss majeurs et contrats du cœur, Mines étages 41-50","Bêtes primordiales"),
            // Cristal (gisements chantants).
            M("eclat_cristal","Éclat de cristal","cristal",1,8,20,60,
              "Slimes de cristal, Mines étages 8-20","Gisement de cristal"),
            M("cristal_brume","Cristal de brume","cristal",2,11,25,130,
              "Brume des Falaises et de la Crypte, Mines étages 11-25","Gisement de brume"),
            M("cristal_azur","Cristal azur","cristal",3,21,35,260,
              "Galeries chantantes, Mines étages 21-35","Gisement azur"),
            M("cristal_royal","Cristal royal","cristal",4,26,45,520,
              "Gardiens des Mines et Veilleur, Mines étages 26-45","Gisement royal"),
            M("cristal_astral","Cristal astral","cristal",5,36,50,1050,
              "Boss et contrats profonds, Mines étages 36-50","Gisement astral"),
            M("coeur_etoile","Cœur d'étoile","cristal",6,46,50,2200,
              "Seuil du 50e étage, boss majeur et contrat du cœur","Cœur d'étoile enterré"),
        };

        /// <summary>Annexes de forge/accordage existantes (palier lame,
        /// accordages) — noms d'affichage seulement.</summary>
        public static readonly Dictionary<string, string> NomsAnnexes =
            new Dictionary<string, string>
            {
                { "seve", "Sève épaisse" }, { "carapace", "Carapace de scarabée" },
                { "herbe_brume", "Herbe de brume" },
                { "potion_sante", "Potion de santé" },
                { "potion_doree", "Grande potion dorée" },
                { "elixir_sp", "Élixir de SP" },
                { "repas_auberge", "Repas d'auberge" },
                { "parchemin_retour", "Parchemin de retour" },
            };

        static readonly Dictionary<string, MateriauT3> ParId = Construire();
        static Dictionary<string, MateriauT3> Construire()
        {
            var d = new Dictionary<string, MateriauT3>();
            foreach (var m in Tous) d[m.Id] = m;
            return d;
        }

        public static MateriauT3 Def(string id) =>
            id != null && ParId.TryGetValue(id, out var m) ? m : null;
        public static bool EstMateriau(string id) => Def(id) != null;

        /// <summary>Nom d'affichage joueur (matériau, annexe, item
        /// catalogue, sinon id tel quel — jamais de nom inventé).</summary>
        public static string NomAffiche(string id)
        {
            var m = Def(id);
            if (m != null) return m.Nom;
            if (id != null && NomsAnnexes.TryGetValue(id, out var n)) return n;
            var d = CatalogueItems.Def(id);
            return d != null ? d.Nom : (id ?? "");
        }

        public static MateriauT3 ParFamillePalier(string famille, int palier)
        {
            foreach (var m in Tous)
                if (m.Famille == famille && m.Palier == palier) return m;
            return null;
        }

        /// <summary>Matériaux récoltables à un étage donné (1..50).</summary>
        public static List<MateriauT3> RecoltablesAEtage(int etage)
        {
            var liste = new List<MateriauT3>();
            foreach (var m in Tous)
                if (etage >= m.EtageMin && etage <= m.EtageMax) liste.Add(m);
            return liste;
        }
    }

    /// <summary>Nœud de récolte posé par le Monde (filon/gisement/bête) :
    /// charges limitées, recharge dans le temps, rendement 1 (+1 bonus
    /// 25 % au tirage injectable). Logique pure, aucun visuel par code :
    /// l'art du nœud appartient au lot Monde.</summary>
    public sealed class NoeudRecolteT3
    {
        public string Id;
        public string MateriauId;
        public int Etage;
        public int ChargesMax = 3;
        public int Charges = 3;
        public float RespawnSecondes = 180f;
        float _rechargeDans = -1f;

        public bool Disponible => Charges > 0;
        public float RechargeDans => Math.Max(0f, _rechargeDans);

        public NoeudRecolteT3(string id, string materiauId, int etage,
                              int chargesMax = 3, float respawnSecondes = 180f)
        {
            Id = id; MateriauId = materiauId; Etage = etage;
            ChargesMax = Math.Max(1, chargesMax);
            Charges = ChargesMax;
            RespawnSecondes = Math.Max(1f, respawnSecondes);
        }

        /// <summary>Récolte une charge vers le sac. Retourne le message
        /// joueur ; quantite obtenue via out (0 si épuisé).</summary>
        public string Recolter(EtatInventaireEquipement etat,
                               out int quantite, double tirage = -1)
        {
            quantite = 0;
            var m = MateriauxT3.Def(MateriauId);
            string nom = m != null ? m.Nom : MateriauId;
            if (etat == null) return "Récolte impossible.";
            if (!Disponible)
                return $"{(m != null ? m.Recolte : "Nœud")} épuisé — " +
                       $"il se recharge ({(int)Math.Ceiling(RechargeDans)} s).";
            double r = tirage < 0 ? new Random().NextDouble() : tirage;
            quantite = r < 0.25 ? 2 : 1;   // filon généreux 1 fois sur 4
            Charges--;
            if (Charges <= 0) _rechargeDans = RespawnSecondes;
            etat.Ajouter(MateriauId, quantite);
            return $"+{quantite} {nom} (sac : {etat.Compte(MateriauId)}). " +
                   (Charges > 0 ? $"Il reste {Charges} charge(s) au nœud."
                                : "Le nœud est épuisé, il se rechargera.");
        }

        /// <summary>Avance la recharge (appelé par le coordinateur).</summary>
        public void Tick(float dt)
        {
            if (_rechargeDans < 0f) return;
            _rechargeDans -= dt;
            if (_rechargeDans <= 0f)
            {
                _rechargeDans = -1f;
                Charges = ChargesMax;
            }
        }

        /// <summary>Restaure les charges depuis la sauvegarde v3
        /// (recharge repartie de zéro : jamais de nœud bloqué).</summary>
        public void RestaurerCharges(int charges)
        {
            Charges = Math.Max(0, Math.Min(ChargesMax, charges));
            _rechargeDans = Charges > 0 ? -1f : RespawnSecondes;
        }
    }
}
