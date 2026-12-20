// État inventaire / équipement / économie — logique PURE (aucun UnityEngine),
// testable hors Play. Port fidèle de Godot game_data.gd (2026-12-15) :
// sac par item_id, 11 slots équipés, niveau requis, échange avec l'ancien,
// revente 40 % (+15 %/+), boutique marchand, consommables.
// DÉFAUT CONNU hérité de Godot, conservé tel quel et documenté : le + de
// forge est suivi par item_id (toutes les copies partagent le même +),
// pas par exemplaire. Voir Docs/port-complet-20261215/interface-equipement-forge.md.
using System;
using System.Collections.Generic;

namespace Aubelia.PortComplet.InterfaceEquipement
{
    public sealed class EtatInventaireEquipement
    {
        public int Niveau = 1;
        public long Or;
        public readonly Dictionary<string, int> Sac = new();
        /// <summary>slot -> item_id (11 slots max, voir CatalogueItems.Slots).</summary>
        public readonly Dictionary<string, string> Equipe = new();
        /// <summary>item_id -> +0..+10 (par item_id, comme Godot).</summary>
        public readonly Dictionary<string, int> Ameliorations = new();
        public event Action Change;

        public int Compte(string id) => Sac.TryGetValue(id ?? "", out var n) ? n : 0;
        public int Plus(string id) =>
            Math.Max(0, Math.Min(10, Ameliorations.TryGetValue(id ?? "", out var p) ? p : 0));
        public bool Porte(string id) => Equipe.ContainsValue(id);

        public void Ajouter(string id, int n = 1)
        { if (n <= 0 || string.IsNullOrEmpty(id)) return;
          Sac[id] = Compte(id) + n; Change?.Invoke(); }

        public bool Retirer(string id, int n = 1)
        { if (n <= 0 || Compte(id) < n) return false;
          Sac[id] -= n; if (Sac[id] <= 0) Sac.Remove(id);
          Change?.Invoke(); return true; }

        public void AjouterOr(long n) { Or = Math.Max(0, Or + n); Change?.Invoke(); }
        public bool DepenserOr(long n)
        { if (n <= 0) return true; if (Or < n) return false;
          Or -= n; Change?.Invoke(); return true; }

        /// <summary>Équipe depuis le sac (port equip_item). Retourne le message joueur.</summary>
        public string Equiper(string id)
        {
            var d = CatalogueItems.Def(id);
            if (d == null || !d.EstEquipement) return "Cet objet ne s'équipe pas.";
            if (Compte(id) <= 0) return "Tu n'en as pas dans le sac.";
            if (Niveau < d.Niveau)
                return $"{d.Nom} requiert le niveau {d.Niveau} (tu es niveau {Niveau}).";
            Equipe.TryGetValue(d.Slot, out var ancien);
            Retirer(id, 1);
            Equipe[d.Slot] = id;
            if (!string.IsNullOrEmpty(ancien)) Ajouter(ancien, 1);
            Change?.Invoke();
            return $"{CatalogueItems.NomAffiche(id, Plus(id))} équipé ({CatalogueItems.TexteStats(id, Plus(id))}).";
        }

        public string RetirerSlot(string slot)
        {
            if (!Equipe.TryGetValue(slot ?? "", out var ancien) || string.IsNullOrEmpty(ancien))
                return "Emplacement vide.";
            Equipe.Remove(slot);
            Ajouter(ancien, 1);
            Change?.Invoke();
            return $"{CatalogueItems.NomAffiche(ancien, Plus(ancien))} retiré, remis dans le sac.";
        }

        /// <summary>Somme d'une stat sur les 11 pièces portées, + inclus (equipment_stat).</summary>
        public int StatEquipement(string cle)
        {
            int total = 0;
            foreach (var kv in Equipe)
            {
                var stats = CatalogueItems.StatsAvecPlus(kv.Value, Plus(kv.Value));
                if (stats.TryGetValue(cle, out var v)) total += v;
            }
            return total;
        }

        /// <summary>Pièces portées d'un kit (cohérence visuelle façon Albion).</summary>
        public int PiecesDuKit(string kit)
        { int n = 0; foreach (var kv in Equipe)
            { var d = CatalogueItems.Def(kv.Value); if (d != null && d.Kit == kit) n++; }
          return n; }

        // ---- Économie (port SHOP_PRICES / sell_price / buy_item / sell_item) ----
        public static readonly Dictionary<string, int> PrixBoutique = new()
        {
            {"potion_sante",55},{"repas_auberge",35},{"elixir_sp",45},
            {"potion_doree",160},{"parchemin_retour",120},
            {"chapeau_voyageur",60},{"masque_bois",70},{"epee_fer",90},
            {"arc_bois",90},{"cape_voyageur",65},{"anneau_fer",100},
            {"bottes_cuir",60},{"bouclier_bois",80},{"gants_cuir",55},
            {"armure_cuir",120},{"ceinture_cuir",90},{"casquette_cuir",110},
            {"armure_chasseur",420},{"bottes_pisteur",280},
            {"seve",15},{"carapace",20},{"cuir",25},{"minerai_fer",35},
            {"eclat_cristal",60},{"herbe_brume",20},
        };
        public static readonly Dictionary<string, int> ValeursMateriaux = new()
        {
            {"minerai_acier_noir",90},{"minerai_argent_lunaire",180},
            {"minerai_orichalque",360},{"minerai_adamantite",750},
            {"coeur_montagne",1600},{"cuir_renforce",70},{"cuir_loup",140},
            {"cuir_ombre",300},{"cuir_draconique",650},{"cuir_primordial",1400},
            {"cristal_brume",130},{"cristal_azur",260},{"cristal_royal",520},
            {"cristal_astral",1050},{"coeur_etoile",2200},
        };
        static readonly HashSet<string> Invendables = new()
        { "curiosite","fossile","fossile_slime","aile_scarabee","fragment_carte",
          "fossile_mines","cristal_ancien","relique_gardien","noyau_ancien",
          "coeur_brume","cle_brume","outil","pierre_brume" };

        /// <summary>0 = invendable. Revente 40 %, pièce améliorée +15 % par +.</summary>
        public int PrixRevente(string id)
        {
            if (id == null || Invendables.Contains(id)) return 0;
            // Le bonus +15 %/+ vaut aussi pour les pièces vendues en
            // boutique (chapeau, épée…) : sans lui, une pièce +10 de
            // boutique se revendait au prix d'une pièce +0.
            if (PrixBoutique.TryGetValue(id, out var p))
                return Math.Max(1, (int)(p * 0.4 * (1.0 + Plus(id) * 0.15)));
            if (ValeursMateriaux.TryGetValue(id, out var v)) return Math.Max(1, (int)(v * 0.4));
            var d = CatalogueItems.Def(id);
            if (d != null)
                return Math.Max(1, (int)(d.Prix * 0.4 * (1.0 + Plus(id) * 0.15)));
            return 0;
        }

        public string Acheter(string id)
        {
            if (!PrixBoutique.TryGetValue(id ?? "", out var prix))
                return "Le marchand ne vend pas ça.";
            if (!DepenserOr(prix))
                return $"Pas assez d'or : il te faut {prix} pièces (tu en as {Or}).";
            Ajouter(id, 1);
            var d = CatalogueItems.Def(id);
            return $"+1 {(d != null ? d.Nom : id)} (-{prix} or). Il te reste {Or} or.";
        }

        public string Vendre(string id)
        {
            int prix = PrixRevente(id);
            var d = CatalogueItems.Def(id);
            string nom = d != null ? d.Nom : id;
            if (prix <= 0)
                return $"{nom} ne se vend pas — le musée ou l'histoire en ont besoin.";
            if (!Retirer(id, 1)) return "Tu n'en as pas.";
            AjouterOr(prix);
            return $"{nom} vendu : +{prix} or (total {Or}).";
        }

        // Consommables Godot (CONSUMABLES) : heal/sp, parchemin = retour ville.
        public sealed class Consommable
        { public int Soin, Sp; public string Libelle, EffetSpecial; }
        public static readonly Dictionary<string, Consommable> Consommables = new()
        {
            {"potion_sante", new Consommable{Soin=60,Sp=0,Libelle="Rend 60 PV ou 35 % des PV max"}},
            {"repas_auberge", new Consommable{Soin=35,Sp=25,Libelle="Rend 35 PV et 25 SP"}},
            {"elixir_sp", new Consommable{Soin=0,Sp=50,Libelle="Rend 50 SP"}},
            {"herbe_brume", new Consommable{Soin=20,Sp=10,Libelle="Rend 20 PV et 10 SP"}},
            {"potion_doree", new Consommable{Soin=140,Sp=40,Libelle="Rend 140 PV et 40 SP"}},
            {"parchemin_retour", new Consommable{Soin=0,Sp=0,Libelle="Retourne en ville d'Aubelia",EffetSpecial="retour_ville"}},
        };
    }

    /// <summary>
    /// Pile Échap Godot (_on_escape_pressed) en logique pure : confirmation >
    /// panneau > dialogue > menu Échap > ouverture du menu (pause). Les
    /// fenêtres Unity s'enregistrent ici au lieu de gérer Échap chacune.
    /// </summary>
    public sealed class PileEchap
    {
        readonly List<string> _ouverts = new(); // ordre d'ouverture
        public bool MenuEscOuvert;
        public void Ouvrir(string panneau)
        { if (!_ouverts.Contains(panneau)) _ouverts.Add(panneau); }
        public void Fermer(string panneau) => _ouverts.Remove(panneau);
        public bool EstOuvert(string panneau) => _ouverts.Contains(panneau);
        public bool AucunPanneau => _ouverts.Count == 0;
        /// <summary>Retourne l'action Échap : "fermer:<panneau>", "fermer_menu",
        /// "ouvrir_menu". La confirmation, si ouverte, passe toujours en premier.</summary>
        public string SurEchap()
        {
            if (_ouverts.Contains("confirmation"))
            { _ouverts.Remove("confirmation"); return "fermer:confirmation"; }
            if (_ouverts.Count > 0)
            { var p = _ouverts[_ouverts.Count - 1]; _ouverts.RemoveAt(_ouverts.Count - 1);
              return "fermer:" + p; }
            if (MenuEscOuvert) { MenuEscOuvert = false; return "fermer_menu"; }
            MenuEscOuvert = true; return "ouvrir_menu";
        }
    }
}
