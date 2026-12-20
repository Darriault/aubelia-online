// Économie T3 — logique pure. Marchands (ville + comptoirs des paliers
// sûrs 15/25/45), achat/vente en or, stocks limités de matériaux.
// Règles : revente 40 % de la valeur (EtatInventaireEquipement, +15 %/+
// pour l'équipement amélioré), invendables d'histoire respectés, les
// matériaux T5/T6 ne s'achètent JAMAIS (récolte/boss/contrats seulement,
// sinon la forge +10 se trivialise), stock de matériaux limité et
// sauvegardé (v3), consommables en stock illimité. Sources d'or : quêtes
// histoire (22 000 or sur la descente), contrats répétables, vente des
// surplus de récolte. Puits : forge +10 (coût attendu par kit, voir
// ForgeT3), accordages, consommables. Aucun prix inventé hors tables
// existantes (PrixBoutique / ValeursMateriaux / MateriauxT3.Valeur).
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.InterfaceEquipement;

namespace Aubelia.PortComplet.Gameplay.T3Quetes
{
    public sealed class ArticleMarchandT3
    {
        public string ItemId;
        public int Prix;          // prix d'achat joueur
        public int StockMax;      // -1 = illimité (consommables)
    }

    public sealed class MarchandT3
    {
        public string Id, Nom, Lieu;
        public int Etage;                     // 0 = ville
        public ArticleMarchandT3[] Catalogue;
    }

    public sealed class EconomieT3
    {
        readonly EtatInventaireEquipement _etat;
        /// <summary>Stock restant par "marchandId:itemId" (articles limités).</summary>
        public readonly Dictionary<string, int> Stocks =
            new Dictionary<string, int>();
        public long OrGagneVentes, OrDepenseAchats;

        public EconomieT3(EtatInventaireEquipement etat) { _etat = etat; }

        static ArticleMarchandT3 A(string id, int prix, int stock = -1) =>
            new ArticleMarchandT3 { ItemId = id, Prix = prix, StockMax = stock };
        static ArticleMarchandT3 Mat(string id, int stock) =>
            A(id, MateriauxT3.Def(id).Valeur, stock);

        /// <summary>4 marchands : ville (boutique Godot existante) +
        /// comptoirs des paliers sûrs. Matériaux vendus : paliers T1-T4
        /// seulement, en stock limité, jamais T5/T6.</summary>
        public static readonly MarchandT3[] Marchands =
        {
            new MarchandT3
            {
                Id = "marchand_ville", Nom = "Le marchand d'Aubelia",
                Lieu = "Marché de la ville", Etage = 0,
                Catalogue = CatalogueVille(),
            },
            new MarchandT3
            {
                Id = "comptoir_palier15", Nom = "Comptoir du 15e étage",
                Lieu = "Palier sûr (étage 15)", Etage = 15,
                Catalogue = new[]
                {
                    A("potion_sante", 55), A("elixir_sp", 45),
                    A("repas_auberge", 35), A("parchemin_retour", 120),
                    Mat("minerai_fer", 5), Mat("cuir", 5),
                    Mat("eclat_cristal", 3),
                },
            },
            new MarchandT3
            {
                Id = "comptoir_palier25", Nom = "Comptoir du 25e étage",
                Lieu = "Palier sûr (étage 25)", Etage = 25,
                Catalogue = new[]
                {
                    A("potion_sante", 55), A("potion_doree", 160),
                    A("elixir_sp", 45), A("parchemin_retour", 120),
                    Mat("minerai_acier_noir", 3), Mat("cuir_renforce", 3),
                    Mat("cristal_brume", 3), Mat("minerai_argent_lunaire", 2),
                },
            },
            new MarchandT3
            {
                Id = "comptoir_palier45", Nom = "Comptoir du 45e étage",
                Lieu = "Palier sûr (étage 45)", Etage = 45,
                Catalogue = new[]
                {
                    A("potion_doree", 160), A("potion_sante", 55),
                    A("elixir_sp", 45), A("parchemin_retour", 120),
                    Mat("minerai_orichalque", 2), Mat("cuir_ombre", 2),
                    Mat("cristal_royal", 2),
                },
            },
        };

        static ArticleMarchandT3[] CatalogueVille()
        {
            // Boutique Godot existante (PrixBoutique), telle quelle.
            var liste = new List<ArticleMarchandT3>();
            foreach (var kv in EtatInventaireEquipement.PrixBoutique)
                liste.Add(A(kv.Key, kv.Value));
            return liste.ToArray();
        }

        public static MarchandT3 MarchandParId(string id)
        {
            foreach (var m in Marchands) if (m.Id == id) return m;
            return null;
        }

        public int StockRestant(MarchandT3 marchand, ArticleMarchandT3 article)
        {
            if (article.StockMax < 0) return -1;
            string cle = marchand.Id + ":" + article.ItemId;
            return Stocks.TryGetValue(cle, out var n) ? n : article.StockMax;
        }

        /// <summary>Achat unitaire chez un marchand. Messages joueur en
        /// noms d'affichage (jamais d'id brut).</summary>
        public string Acheter(string marchandId, string itemId)
        {
            var marchand = MarchandParId(marchandId);
            if (marchand == null) return "Marchand introuvable.";
            ArticleMarchandT3 article = null;
            foreach (var a in marchand.Catalogue)
                if (a.ItemId == itemId) article = a;
            string nom = MateriauxT3.NomAffiche(itemId);
            if (article == null)
            {
                var m = MateriauxT3.Def(itemId);
                if (m != null && m.Palier >= 5)
                    return $"{nom} ne s'achète pas : récolte, boss et " +
                           "contrats profonds seulement.";
                return $"{marchand.Nom} ne vend pas {nom}.";
            }
            if (article.StockMax >= 0 && StockRestant(marchand, article) <= 0)
                return $"{nom} : stock épuisé au {marchand.Nom} " +
                       "(récolte ou contrats pour en retrouver).";
            if (!_etat.DepenserOr(article.Prix))
                return $"Pas assez d'or : {nom} coûte {article.Prix} " +
                       $"(tu en as {_etat.Or}). Vends tes surplus ou " +
                       "prends un contrat au panneau.";
            if (article.StockMax >= 0)
                Stocks[marchand.Id + ":" + itemId] =
                    StockRestant(marchand, article) - 1;
            _etat.Ajouter(itemId, 1);
            OrDepenseAchats += article.Prix;
            return $"+1 {nom} (-{article.Prix} or). Il te reste {_etat.Or} or.";
        }

        /// <summary>Vente unitaire (revente 40 %, invendables respectés).
        /// Le prix vient d'EtatInventaireEquipement.PrixRevente ; pour les
        /// matériaux T1 absents de ValeursMateriaux, PrixBoutique fait foi.</summary>
        public string Vendre(string itemId)
        {
            int prix = _etat.PrixRevente(itemId);
            string nom = MateriauxT3.NomAffiche(itemId);
            if (prix <= 0)
                return $"{nom} ne se vend pas — le musée ou l'histoire " +
                       "en ont besoin.";
            if (!_etat.Retirer(itemId, 1)) return $"Tu n'as pas de {nom}.";
            _etat.AjouterOr(prix);
            OrGagneVentes += prix;
            return $"{nom} vendu : +{prix} or (total {_etat.Or}).";
        }

        /// <summary>Vend tout le surplus d'un matériau au-delà d'une
        /// réserve gardée pour la forge. Retourne (quantité, or gagné).</summary>
        public (int quantite, long or) VendreSurplus(string itemId,
                                                     int reserveGardee)
        {
            int prix = _etat.PrixRevente(itemId);
            if (prix <= 0) return (0, 0);
            int surplus = Math.Max(0, _etat.Compte(itemId)
                                      - Math.Max(0, reserveGardee));
            if (surplus <= 0) return (0, 0);
            _etat.Retirer(itemId, surplus);
            long gain = (long)prix * surplus;
            _etat.AjouterOr(gain);
            OrGagneVentes += gain;
            return (surplus, gain);
        }

        /// <summary>Lignes d'inventaire vendables (id, quantité, prix
        /// unitaire) pour la fenêtre marchand, triées par valeur.</summary>
        public List<(string id, int quantite, int prixUnitaire)> Vendables()
        {
            var liste = new List<(string, int, int)>();
            foreach (var kv in _etat.Sac)
            {
                int prix = _etat.PrixRevente(kv.Key);
                if (prix > 0 && kv.Value > 0) liste.Add((kv.Key, kv.Value, prix));
            }
            liste.Sort((a, b) => (b.Item3 * b.Item2).CompareTo(a.Item3 * a.Item2));
            return liste;
        }
    }
}
