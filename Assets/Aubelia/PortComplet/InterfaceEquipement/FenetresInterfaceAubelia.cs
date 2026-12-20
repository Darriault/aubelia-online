// Fenêtres UI du port complet — builder réutilisant les visuels existants
// (AubeliaPalette obsidienne/or contraste doux + UiFactory + icônes/lueurs
// réelles en Resources). Aucun design par code : fonds/cases = palette
// validée, icônes et lueurs = images Godot copiées telles quelles.
// Ne touche pas InventoryFlyffWindow/QuestHud/MenuParametresAubelia :
// l'adaptateur ci-dessous nourrit l'inventaire Flyff existant.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Aubelia.UI;

namespace Aubelia.PortComplet.InterfaceEquipement
{
    /// <summary>Caractéristiques Godot : for/dex/end/int, base 5, points par niveau.</summary>
    public sealed class Caracteristiques
    {
        public const int Base = 5;
        public static readonly string[] Ids = { "for", "dex", "end", "int" };
        public static readonly Dictionary<string, string> Noms = new()
        { {"for","Force"},{"dex","Dextérité"},{"end","Endurance"},{"int","Intelligence"} };
        public readonly Dictionary<string, int> Valeurs = new()
        { {"for",Base},{"dex",Base},{"end",Base},{"int",Base} };
        public int PointsGagnes(int niveau) => Math.Max(0, (niveau - 1) * 2);
        public int PointsDepenses()
        { int n = 0; foreach (var id in Ids) n += Math.Max(0, Valeurs[id] - Base); return n; }
        public int PointsLibres(int niveau) =>
            Math.Max(0, PointsGagnes(niveau) - PointsDepenses());
        public bool Ajuster(string id, int delta, int niveau)
        {
            if (!Valeurs.ContainsKey(id ?? "")) return false;
            if (delta > 0 && PointsLibres(niveau) < delta) return false;
            if (Valeurs[id] + delta < Base) return false;
            Valeurs[id] += delta; return true;
        }
        public void Reinitialiser() { foreach (var id in Ids) Valeurs[id] = Base; }
    }

    /// <summary>
    /// Nourrit l'InventoryFlyffWindow existante depuis l'état porté.
    /// LIMITE connue : la fenêtre existante n'a que 8 cases d'équipement
    /// (Arme/Casque/Armure/Gants + Bouclier/Collier/Anneau/Bottes) alors que
    /// Godot a 11 slots — masque, cape et ceinture n'y ont pas de case.
    /// L'état reste complet (11 slots) ; la fenêtre 11 slots est une tranche
    /// suivante (voir doc), on ne modifie pas le fichier existant ici.
    /// Rareté : Godot 0..3, palette Unity décalée +1 → on passe Rarete+1.
    /// </summary>
    public static class AdaptateurInventaireFlyff
    {
        static readonly Dictionary<string, string> SlotVersFenetre = new()
        { {"arme","Arme"},{"coiffe","Casque"},{"armure","Armure"},{"gants","Gants"},
          {"bouclier","Bouclier"},{"collier","Collier"},{"anneau","Anneau"},
          {"bottes","Bottes"} };

        public static Sprite Icone(string itemId)
        {
            var tex = Resources.Load<Texture2D>("AubeliaItems/" + itemId);
            return tex == null ? null
                : Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                                new Vector2(0.5f, 0.5f));
        }
        public static Sprite Lueur(ForgeAubelia forge, string itemId)
        {
            var tex = Resources.Load<Texture2D>(forge.LueurResources(itemId));
            return tex == null ? null
                : Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height),
                                new Vector2(0.5f, 0.5f));
        }

        public static void Alimenter(InventoryFlyffWindow fenetre,
            EtatInventaireEquipement etat, ForgeAubelia forge)
        {
            var items = new List<ItemStack>();
            foreach (var kv in etat.Sac)
            {
                var d = CatalogueItems.Def(kv.Key);
                string cat = d == null ? "Divers"
                    : d.Slot == "consommable" ? "Consommable"
                    : d.Slot == "arme" ? "Arme" : "Armure";
                var pile = new ItemStack(kv.Key,
                    d != null ? CatalogueItems.NomAffiche(kv.Key, etat.Plus(kv.Key)) : kv.Key,
                    cat, kv.Value, d != null ? d.Rarete : 0,
                    d != null ? $"{CatalogueItems.NomsRaretes[d.Rarete]} · Niv. {d.Niveau}\n" +
                                CatalogueItems.TexteStats(kv.Key, etat.Plus(kv.Key)) : "")
                { icon = Icone(kv.Key) };
                items.Add(pile);
            }
            var equip = new List<EquipSlot>();
            foreach (var kv in SlotVersFenetre)
            {
                ItemStack pile = null;
                if (etat.Equipe.TryGetValue(kv.Key, out var id))
                {
                    var d = CatalogueItems.Def(id);
                    pile = new ItemStack(id, CatalogueItems.NomAffiche(id, etat.Plus(id)),
                        kv.Key == "arme" ? "Arme" : "Armure", 1, d.Rarete,
                        CatalogueItems.TexteStats(id, etat.Plus(id))) { icon = Icone(id) };
                }
                equip.Add(new EquipSlot(kv.Value, pile));
            }
            fenetre.SetData(items, equip, etat.Or);
        }
    }
}
