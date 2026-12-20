// Économie T4 — logique pure. Services des 6 villages élémentaires :
// marchand (consommables illimités + matériaux T4 en stock limité
// sauvegardé v4, T5/T6 JAMAIS en vente — récolte/boss/contrats, règle
// T3), auberge (repos payant qui restaure tout), forge et panneau
// délégués (forge T3, contrats T4). Camps de branche : aucun marchand
// ni auberge (sortie courte, retour au village parent). Aucun prix
// inventé hors tables existantes (MateriauxT3.Valeur, consommables
// T3) sauf le repos, aligné sur les revenus Acte II.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T3Quetes;
using Aubelia.PortComplet.InterfaceEquipement;

namespace Aubelia.PortComplet.Gameplay.T4Quetes
{
    public sealed class ArticleMarchandT4
    {
        public string ItemId;
        public int Prix;
        public int StockMax;      // -1 = illimité (consommables)
    }

    public sealed class MarchandT4
    {
        public string Id, Nom, Lieu, ZoneId;
        public ArticleMarchandT4[] Catalogue;
    }

    public sealed class EconomieT4
    {
        readonly EtatInventaireEquipement _etat;
        /// <summary>Stock restant par "marchandId:itemId" (limités).</summary>
        public readonly Dictionary<string, int> Stocks =
            new Dictionary<string, int>();
        public long OrGagneVentes, OrDepenseAchats, OrDepenseRepos;
        public int ReposPris;

        public EconomieT4(EtatInventaireEquipement etat) { _etat = etat; }

        static ArticleMarchandT4 A(string id, int prix, int stock = -1) =>
            new ArticleMarchandT4 { ItemId = id, Prix = prix, StockMax = stock };
        static ArticleMarchandT4 Mat(string id, int stock) =>
            A(id, MateriauxT3.Def(id).Valeur, stock);

        // Consommables aux prix T3 (comptoirs des paliers), matériaux
        // T4 seulement en stock limité : orichalque / cuir d'ombre /
        // cristal royal. Jamais d'adamantite ni de cœur en boutique.
        static ArticleMarchandT4[] CatalogueVillage() => new[]
        {
            A("potion_sante", 55), A("potion_doree", 160),
            A("elixir_sp", 45), A("repas_auberge", 35),
            A("parchemin_retour", 120),
            Mat("minerai_orichalque", 2), Mat("cuir_ombre", 2),
            Mat("cristal_royal", 2),
        };

        /// <summary>6 marchands de village (PNJ nommés Godot).</summary>
        public static readonly MarchandT4[] Marchands = ConstruireMarchands();

        static MarchandT4[] ConstruireMarchands()
        {
            var liste = new List<MarchandT4>();
            foreach (var v in DefinitionsQuetesT4.Villages)
                liste.Add(new MarchandT4
                {
                    Id = v.MarchandId, Nom = v.MarchandNom,
                    Lieu = v.Nom, ZoneId = v.ZoneId,
                    Catalogue = CatalogueVillage(),
                });
            return liste.ToArray();
        }

        public static MarchandT4 MarchandParId(string id)
        {
            foreach (var m in Marchands) if (m.Id == id) return m;
            return null;
        }

        public static MarchandT4 MarchandDeZone(string zoneId)
        {
            string z = DefinitionsQuetesT4.NormaliserZone(zoneId);
            foreach (var m in Marchands) if (m.ZoneId == z) return m;
            return null;
        }

        /// <summary>Prix du repos à l'auberge selon la carte (35-50) :
        /// puits d'or doux, jamais bloquant (repos refusé si pas d'or,
        /// le joueur peut toujours régénérer dehors).</summary>
        public static int PrixRepos(string zoneId)
        {
            var z = DefinitionsQuetesT4.ZoneParId(
                DefinitionsQuetesT4.NormaliserZone(zoneId));
            if (z == null || !z.Principale) return 0;
            return 120 + (z.NiveauMin - 35) * 20; // 120 (Givreval) → 380 (Seuil)
        }

        public int StockRestant(MarchandT4 marchand, ArticleMarchandT4 article)
        {
            if (article.StockMax < 0) return -1;
            string cle = marchand.Id + ":" + article.ItemId;
            return Stocks.TryGetValue(cle, out var n) ? n : article.StockMax;
        }

        /// <summary>Achat unitaire chez un marchand de village. Messages
        /// joueur en noms d'affichage (jamais d'id brut).</summary>
        public string Acheter(string marchandId, string itemId)
        {
            var marchand = MarchandParId(marchandId);
            if (marchand == null)
                return "Pas de marchand ici : les camps de branche n'ont " +
                       "que forge et panneau, retour au village parent.";
            ArticleMarchandT4 article = null;
            foreach (var a in marchand.Catalogue)
                if (a.ItemId == itemId) article = a;
            string nom = MateriauxT4.NomAffiche(itemId);
            if (article == null)
            {
                var m = MateriauxT3.Def(itemId);
                if (m != null && m.Palier >= 5)
                    return nom + " ne s'achète pas : récolte, boss et " +
                           "contrats des branches seulement.";
                return marchand.Nom + " ne vend pas " + nom + ".";
            }
            if (article.StockMax >= 0 && StockRestant(marchand, article) <= 0)
                return nom + " : stock épuisé chez " + marchand.Nom +
                       " (récolte ou contrats pour en retrouver).";
            if (!_etat.DepenserOr(article.Prix))
                return "Pas assez d'or : " + nom + " coûte " + article.Prix +
                       " (tu en as " + _etat.Or + "). Vends tes surplus " +
                       "ou prends un contrat au panneau.";
            if (article.StockMax >= 0)
                Stocks[marchand.Id + ":" + itemId] =
                    StockRestant(marchand, article) - 1;
            _etat.Ajouter(itemId, 1);
            OrDepenseAchats += article.Prix;
            return "+1 " + nom + " (-" + article.Prix + " or). Il te reste "
                   + _etat.Or + " or.";
        }

        /// <summary>Vente unitaire (revente 40 %, invendables respectés,
        /// même règle que T3 via EtatInventaireEquipement).</summary>
        public string Vendre(string itemId)
        {
            int prix = _etat.PrixRevente(itemId);
            string nom = MateriauxT4.NomAffiche(itemId);
            if (prix <= 0)
                return nom + " ne se vend pas — le musée ou l'histoire " +
                       "en ont besoin.";
            if (!_etat.Retirer(itemId, 1)) return "Tu n'as pas de " + nom + ".";
            _etat.AjouterOr(prix);
            OrGagneVentes += prix;
            return nom + " vendu : +" + prix + " or (total " + _etat.Or + ").";
        }

        /// <summary>Vend le surplus d'un matériau au-delà d'une réserve
        /// gardée pour la forge. Retourne (quantité, or gagné).</summary>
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
    }
}
