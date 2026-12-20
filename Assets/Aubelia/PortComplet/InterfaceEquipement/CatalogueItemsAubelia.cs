// Catalogue items Aubelia — port data-driven depuis Godot (2026-12-15).
// Sources : mmorpg-3d-godot/scripts/item_catalog.gd (defs/stats/prix) et
// equipement_images.gd (kit + piece dessinee). Genere par script, ne pas
// editer a la main : regenerer depuis Godot. Miroir JSON : catalogue-items.json.
// 66 equipements = 11 slots x 6 kits + 2 consommables du catalogue.
// Icones reelles copiees : Resources/AubeliaItems/<id>.png (images Godot,
// cadre or) ; lueurs forge : Resources/AubeliaForge/lueur_<couleur>.png.
// Aucun design par code : le code ne fait que referencer les images.
using System.Collections.Generic;

namespace Aubelia.PortComplet.InterfaceEquipement
{
    public sealed class ItemDef
    {
        public readonly string Id, Nom, Slot, Kit, PieceDessinee;
        public readonly int Rarete, Niveau, Prix;
        public readonly Dictionary<string, int> Stats;
        public ItemDef(string id, string nom, string slot, int rarete, int niveau,
            int prix, string kit, string piece, Dictionary<string, int> stats)
        { Id=id; Nom=nom; Slot=slot; Rarete=rarete; Niveau=niveau; Prix=prix;
          Kit=kit; PieceDessinee=piece; Stats=stats; }
        public bool EstEquipement => CatalogueItems.EstSlotEquipement(Slot);
        /// <summary>Chemin Resources de l'icone reelle (sans extension).</summary>
        public string IconeResources => "AubeliaItems/" + Id;
    }

    public sealed class KitDef
    {
        public readonly string Id, Nom, Matiere, Accent;
        public KitDef(string id, string nom, string matiere, string accent)
        { Id=id; Nom=nom; Matiere=matiere; Accent=accent; }
    }

    public static class CatalogueItems
    {
        // Ordre Godot ItemCatalog.SLOTS (11 slots).
        public static readonly string[] Slots = { "coiffe","masque","arme","cape",
            "collier","anneau","bottes","bouclier","gants","armure","ceinture" };
        public static readonly Dictionary<string,string> NomsSlots = new()
        { {"coiffe","Coiffe"},{"masque","Masque"},{"arme","Arme"},{"cape","Cape"},
          {"collier","Collier"},{"anneau","Anneau"},{"bottes","Bottes"},
          {"bouclier","Bouclier"},{"gants","Gants"},{"armure","Armure"},
          {"ceinture","Ceinture"},{"consommable","Consommable"} };
        // Raretes Godot 0..3 (Commun/Rare/Epique/Legendaire). NOTE : la palette
        // Unity existante (AubeliaPalette.Rarity) decale de +1 (1=peu commun..
        // 4=legendaire) : passer Rarete+1 a cette palette, voir doc.
        public static readonly string[] NomsRaretes =
            { "Commun", "Rare", "Épique", "Légendaire" };
        public static readonly Dictionary<string,string> LibellesStats = new()
        { {"atk","Attaque"},{"def","Défense"},{"hp","PV max"},{"sp","SP max"},
          {"crit","Critique %"},{"speed","Vitesse"},{"for","Force"},
          {"dex","Dextérité"},{"end","Endurance"},{"int","Intelligence"} };

        // Kits complets coherents facon Albion (regle Dave 2026-12-15) :
        // une matiere/deux tons/un accent par kit, simpliste mais beau.
        public static readonly KitDef[] Kits =
        {
            new KitDef("voyageur","Voyageur","cuir tan, chemise crème","laiton"),
            new KitDef("soldat","Soldat","plaque acier, tunique bleu nuit","rouge bordeaux"),
            new KitDef("chasseur","Chasseur","cuir brun, tissu vert mousse","crème"),
            new KitDef("brume","Brume","tissu bleu ardoise","argent pâle"),
            new KitDef("aube","Aube","tissu ivoire","or antique"),
            new KitDef("braise","Braise","plaque charbon","bordeaux et cuivre terne"),
        };

        public static readonly ItemDef[] Tous =
        {
            new ItemDef("chapeau_voyageur","Chapeau de voyageur","coiffe",0,1,60,"voyageur","voyageur-coiffe", new Dictionary<string,int>{{"def",1}, {"end",1}}),
            new ItemDef("casquette_cuir","Capuche de chasseur","coiffe",0,3,110,"chasseur","chasseur-coiffe", new Dictionary<string,int>{{"def",2}, {"dex",1}}),
            new ItemDef("capuche_brume","Capuche de brume","coiffe",1,6,260,"brume","brume-coiffe", new Dictionary<string,int>{{"def",3}, {"int",2}}),
            new ItemDef("chapeau_runique","Casque de braise","coiffe",2,10,620,"braise","braise-coiffe", new Dictionary<string,int>{{"def",4}, {"int",4}}),
            new ItemDef("casque_fer","Casque de fer","coiffe",1,8,480,"soldat","soldat-coiffe", new Dictionary<string,int>{{"def",5}, {"end",2}}),
            new ItemDef("couronne_cristal","Voile d'aube","coiffe",3,16,1800,"aube","aube-coiffe", new Dictionary<string,int>{{"def",6}, {"int",6}, {"sp",20}}),
            new ItemDef("masque_bois","Masque de voyageur","masque",0,1,70,"voyageur","voyageur-masque", new Dictionary<string,int>{{"crit",1}}),
            new ItemDef("masque_cuir","Masque de cuir","masque",0,4,150,"chasseur","chasseur-masque", new Dictionary<string,int>{{"crit",2}, {"dex",1}}),
            new ItemDef("masque_brume","Masque de brume","masque",1,7,320,"brume","brume-masque", new Dictionary<string,int>{{"crit",3}, {"int",1}}),
            new ItemDef("masque_lune","Masque de braise","masque",2,12,780,"braise","braise-masque", new Dictionary<string,int>{{"crit",5}, {"dex",2}}),
            new ItemDef("masque_fer","Masque de soldat","masque",2,11,720,"soldat","soldat-masque", new Dictionary<string,int>{{"def",3}, {"crit",4}}),
            new ItemDef("masque_aube","Masque doré de l'aube","masque",3,17,1950,"aube","aube-masque", new Dictionary<string,int>{{"def",4}, {"crit",7}, {"int",3}}),
            new ItemDef("epee_fer","Épée de fer","arme",0,1,90,"soldat","soldat-arme", new Dictionary<string,int>{{"atk",4}}),
            new ItemDef("arc_bois","Arc de bois","arme",0,1,90,"chasseur","chasseur-arme", new Dictionary<string,int>{{"atk",4}, {"dex",1}}),
            new ItemDef("baton_runique","Bâton runique","arme",1,5,340,"brume","brume-arme", new Dictionary<string,int>{{"atk",7}, {"int",3}}),
            new ItemDef("dague_ombre","Épée courte de voyageur","arme",1,6,380,"voyageur","voyageur-arme", new Dictionary<string,int>{{"atk",7}, {"crit",4}}),
            new ItemDef("epee_braise","Épée de braise","arme",2,12,950,"braise","braise-arme", new Dictionary<string,int>{{"atk",12}, {"for",2}}),
            new ItemDef("baton_cristal","Bâton de cristal","arme",3,16,2100,"aube","aube-arme", new Dictionary<string,int>{{"atk",15}, {"int",5}, {"sp",25}}),
            new ItemDef("cape_voyageur","Cape de voyageur","cape",0,1,65,"voyageur","voyageur-cape", new Dictionary<string,int>{{"def",1}, {"speed",3}}),
            new ItemDef("cape_feuilles","Cape de feuilles","cape",1,6,300,"chasseur","chasseur-cape", new Dictionary<string,int>{{"def",2}, {"speed",6}, {"end",1}}),
            new ItemDef("cape_brume","Cape de brume","cape",1,8,420,"brume","brume-cape", new Dictionary<string,int>{{"def",3}, {"speed",7}}),
            new ItemDef("cape_velours","Cape de velours","cape",2,11,700,"braise","braise-cape", new Dictionary<string,int>{{"def",4}, {"int",2}, {"speed",5}}),
            new ItemDef("cape_etoilee","Cape écarlate","cape",2,13,980,"soldat","soldat-cape", new Dictionary<string,int>{{"def",5}, {"int",4}, {"sp",15}}),
            new ItemDef("cape_doree","Cape dorée","cape",3,17,2000,"aube","aube-cape", new Dictionary<string,int>{{"def",7}, {"speed",10}, {"end",3}}),
            new ItemDef("collier_perle","Collier d'aube","collier",1,5,360,"aube","aube-collier", new Dictionary<string,int>{{"sp",20}, {"int",2}}),
            new ItemDef("collier_brume","Collier de pierre de brume","collier",2,12,920,"brume","brume-collier", new Dictionary<string,int>{{"sp",35}, {"int",4}, {"def",2}}),
            new ItemDef("anneau_fer","Anneau de fer","anneau",0,2,100,"soldat","soldat-anneau", new Dictionary<string,int>{{"def",1}, {"for",1}}),
            new ItemDef("anneau_cristal","Anneau de cristal","anneau",1,8,450,"brume","brume-anneau", new Dictionary<string,int>{{"int",3}, {"sp",12}}),
            new ItemDef("anneau_braise","Anneau de braise","anneau",2,12,850,"braise","braise-anneau", new Dictionary<string,int>{{"atk",3}, {"crit",3}}),
            new ItemDef("anneau_dore","Anneau doré","anneau",2,14,1150,"aube","aube-anneau", new Dictionary<string,int>{{"for",2}, {"dex",2}, {"end",2}, {"int",2}}),
            new ItemDef("bottes_cuir","Bottes de cuir","bottes",0,1,60,"voyageur","voyageur-bottes", new Dictionary<string,int>{{"def",1}, {"speed",4}}),
            new ItemDef("bottes_pisteur","Bottes de pisteur","bottes",1,5,280,"chasseur","chasseur-bottes", new Dictionary<string,int>{{"def",2}, {"speed",8}, {"dex",1}}),
            new ItemDef("bottes_fer","Bottes de fer","bottes",1,8,440,"soldat","soldat-bottes", new Dictionary<string,int>{{"def",4}, {"speed",2}, {"end",1}}),
            new ItemDef("bottes_brume","Bottes de brume","bottes",2,11,760,"brume","brume-bottes", new Dictionary<string,int>{{"def",3}, {"speed",11}}),
            new ItemDef("bottes_vent","Bottes de braise","bottes",2,13,1020,"braise","braise-bottes", new Dictionary<string,int>{{"def",3}, {"speed",15}, {"dex",2}}),
            new ItemDef("bottes_dorees","Bottes dorées","bottes",3,17,1900,"aube","aube-bottes", new Dictionary<string,int>{{"def",6}, {"speed",12}, {"end",3}}),
            new ItemDef("bouclier_bois","Bouclier de bois","bouclier",0,1,80,"voyageur","voyageur-bouclier", new Dictionary<string,int>{{"def",3}}),
            new ItemDef("bouclier_fer","Bouclier de fer","bouclier",1,8,520,"soldat","soldat-bouclier", new Dictionary<string,int>{{"def",7}, {"end",2}}),
            new ItemDef("gants_cuir","Gants de cuir","gants",0,1,55,"voyageur","voyageur-gants", new Dictionary<string,int>{{"atk",1}, {"dex",1}}),
            new ItemDef("gants_maille","Gants de soldat","gants",1,7,340,"soldat","soldat-gants", new Dictionary<string,int>{{"def",3}, {"atk",2}}),
            new ItemDef("gants_cristal","Gants d'aube","gants",2,13,900,"aube","aube-gants", new Dictionary<string,int>{{"atk",3}, {"int",3}, {"crit",2}}),
            new ItemDef("gants_braise","Gants de braise","gants",2,12,880,"braise","braise-gants", new Dictionary<string,int>{{"atk",4}, {"crit",3}}),
            new ItemDef("armure_cuir","Armure de cuir","armure",0,1,120,"voyageur","voyageur-armure", new Dictionary<string,int>{{"def",4}, {"hp",10}}),
            new ItemDef("armure_maille","Armure de braise","armure",1,7,560,"braise","braise-armure", new Dictionary<string,int>{{"def",8}, {"hp",25}}),
            new ItemDef("robe_runique","Robe de brume","armure",2,11,980,"brume","brume-armure", new Dictionary<string,int>{{"def",7}, {"int",5}, {"sp",30}}),
            new ItemDef("armure_plaques","Armure de plaques","armure",2,13,1250,"soldat","soldat-armure", new Dictionary<string,int>{{"def",13}, {"hp",45}, {"end",3}}),
            new ItemDef("ceinture_cuir","Ceinture de cuir","ceinture",0,2,90,"voyageur","voyageur-ceinture", new Dictionary<string,int>{{"hp",15}, {"end",1}}),
            new ItemDef("ceinture_cristal","Ceinture d'aube","ceinture",2,13,900,"aube","aube-ceinture", new Dictionary<string,int>{{"hp",30}, {"sp",20}, {"int",2}}),
            new ItemDef("armure_chasseur","Armure de chasseur","armure",1,5,420,"chasseur","chasseur-armure", new Dictionary<string,int>{{"def",6}, {"dex",2}, {"hp",15}}),
            new ItemDef("robe_aube","Robe d'aube","armure",3,16,1900,"aube","aube-armure", new Dictionary<string,int>{{"def",9}, {"int",6}, {"sp",35}}),
            new ItemDef("bouclier_braise","Bouclier de braise","bouclier",2,12,900,"braise","braise-bouclier", new Dictionary<string,int>{{"def",10}, {"end",2}}),
            new ItemDef("carquois_chasseur","Carquois de chasseur","bouclier",1,6,480,"chasseur","chasseur-bouclier", new Dictionary<string,int>{{"dex",3}, {"crit",2}}),
            new ItemDef("grimoire_brume","Grimoire de brume","bouclier",1,7,520,"brume","brume-bouclier", new Dictionary<string,int>{{"int",3}, {"sp",15}}),
            new ItemDef("grimoire_aube","Grimoire d'aube","bouclier",3,16,1750,"aube","aube-bouclier", new Dictionary<string,int>{{"int",5}, {"sp",25}}),
            new ItemDef("gants_chasseur","Gants de chasseur","gants",1,5,300,"chasseur","chasseur-gants", new Dictionary<string,int>{{"dex",2}, {"crit",1}}),
            new ItemDef("gants_brume","Gants de brume","gants",1,8,460,"brume","brume-gants", new Dictionary<string,int>{{"int",2}, {"sp",10}}),
            new ItemDef("ceinture_brume","Ceinture de brume","ceinture",1,8,500,"brume","brume-ceinture", new Dictionary<string,int>{{"sp",15}, {"int",1}}),
            new ItemDef("collier_soldat","Collier écarlate","collier",1,8,560,"soldat","soldat-collier", new Dictionary<string,int>{{"for",2}, {"end",1}}),
            new ItemDef("collier_braise","Collier de braise","collier",2,12,920,"braise","braise-collier", new Dictionary<string,int>{{"for",3}, {"crit",2}}),
            new ItemDef("collier_voyageur","Collier de voyageur","collier",0,3,220,"voyageur","voyageur-collier", new Dictionary<string,int>{{"end",1}, {"speed",2}}),
            new ItemDef("collier_chasseur","Collier de chasseur","collier",1,6,420,"chasseur","chasseur-collier", new Dictionary<string,int>{{"dex",2}, {"crit",1}}),
            new ItemDef("anneau_voyageur","Anneau de voyageur","anneau",0,3,200,"voyageur","voyageur-anneau", new Dictionary<string,int>{{"dex",1}, {"end",1}}),
            new ItemDef("anneau_chasseur","Anneau de chasseur","anneau",1,6,440,"chasseur","chasseur-anneau", new Dictionary<string,int>{{"dex",2}, {"crit",1}}),
            new ItemDef("ceinture_soldat","Ceinture de soldat","ceinture",1,8,520,"soldat","soldat-ceinture", new Dictionary<string,int>{{"hp",25}, {"end",2}}),
            new ItemDef("ceinture_braise","Ceinture de braise","ceinture",2,12,880,"braise","braise-ceinture", new Dictionary<string,int>{{"hp",35}, {"for",2}}),
            new ItemDef("ceinture_chasseur","Ceinture de chasseur","ceinture",1,5,380,"chasseur","chasseur-ceinture", new Dictionary<string,int>{{"hp",20}, {"dex",1}}),
            new ItemDef("potion_doree","Grande potion dorée","consommable",1,1,160,"","", new Dictionary<string,int>{}),
            new ItemDef("parchemin_retour","Parchemin de retour","consommable",1,1,120,"","", new Dictionary<string,int>{}),
        };

        static readonly Dictionary<string, ItemDef> ParId = ConstruireIndex();
        static Dictionary<string, ItemDef> ConstruireIndex()
        { var d = new Dictionary<string, ItemDef>();
          foreach (var i in Tous) d[i.Id] = i; return d; }

        public static bool Existe(string id) => id != null && ParId.ContainsKey(id);
        public static ItemDef Def(string id) =>
            id != null && ParId.TryGetValue(id, out var d) ? d : null;
        public static bool EstSlotEquipement(string slot)
        { foreach (var s in Slots) if (s == slot) return true; return false; }
        public static bool EstEquipement(string id) { var d = Def(id); return d != null && d.EstEquipement; }

        public static List<ItemDef> DuKit(string kit)
        { var l = new List<ItemDef>();
          foreach (var i in Tous) if (i.Kit == kit) l.Add(i); return l; }

        /// <summary>Bonus de stats du +N (port exact ItemCatalog.upgrade_bonus).</summary>
        public static Dictionary<string,int> BonusPlus(string id, int plus)
        {
            var bonus = new Dictionary<string,int>();
            var d = Def(id);
            if (d == null || plus <= 0 || !d.EstEquipement) return bonus;
            if (plus > 10) plus = 10;
            void Ajout(string k, int n) { if (n > 0) bonus[k] = (bonus.TryGetValue(k, out var v) ? v : 0) + n; }
            switch (d.Slot)
            {
                case "arme": Ajout("atk", plus); break;
                case "armure": case "bouclier": Ajout("def", (plus + 1) / 2); break;
                case "masque": Ajout("crit", plus / 3); Ajout("def", plus / 3); break;
                case "collier": case "anneau": Ajout("sp", plus * 2); break;
                default: Ajout("def", plus / 3); break;
            }
            foreach (var kv in d.Stats)
            {
                switch (kv.Key)
                {
                    case "hp": Ajout("hp", plus * 4); break;
                    case "sp": Ajout("sp", plus * 3); break;
                    case "crit": if (d.Slot != "masque") Ajout("crit", plus / 3); break;
                    case "speed": Ajout("speed", plus / 2); break;
                    case "for": case "dex": case "end": case "int":
                        Ajout(kv.Key, plus / 3); break;
                }
            }
            return bonus;
        }

        public static Dictionary<string,int> StatsAvecPlus(string id, int plus)
        {
            var total = new Dictionary<string,int>();
            var d = Def(id); if (d == null) return total;
            foreach (var kv in d.Stats) total[kv.Key] = kv.Value;
            foreach (var kv in BonusPlus(id, plus))
                total[kv.Key] = (total.TryGetValue(kv.Key, out var v) ? v : 0) + kv.Value;
            return total;
        }

        /// <summary>Texte stats facon Godot stats_text_plus ("+4 Attaque · ... (dont +3)").</summary>
        public static string TexteStats(string id, int plus)
        {
            var total = StatsAvecPlus(id, plus);
            if (total.Count == 0) return "";
            var parts = new List<string>();
            foreach (var kv in total)
                parts.Add("+" + kv.Value + " " +
                    (LibellesStats.TryGetValue(kv.Key, out var l) ? l : kv.Key));
            var texte = string.Join(" · ", parts);
            if (plus > 0) texte += " (dont +" + plus + ")";
            return texte;
        }

        /// <summary>Nom affiche avec le + (Godot item_display_name : "Épée de fer +3").</summary>
        public static string NomAffiche(string id, int plus)
        { var d = Def(id); if (d == null) return id ?? "";
          return plus > 0 ? d.Nom + " +" + plus : d.Nom; }
    }
}
