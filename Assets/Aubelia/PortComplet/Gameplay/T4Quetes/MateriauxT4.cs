// Matériaux hauts paliers T4 — logique pure. Aucun matériau inventé :
// les 18 matériaux de forge existants (MateriauxT3, ids ForgeAubelia),
// avec leurs sources Acte II par carte/branche (paliers T4-T6 : la
// matière des +7 à +10 et des accordages). Règle héritée T3 : T5/T6 ne
// s'achètent JAMAIS (récolte/boss/contrats), T4 en stock limité chez
// les marchands de village. Récolte : nœuds à charges posés par le
// Monde (filons/gisements/bêtes), signalés aux quêtes par zone.
// L'art des nœuds appartient au lot Monde ; aucun design par code.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T3Quetes;
using Aubelia.PortComplet.InterfaceEquipement;

namespace Aubelia.PortComplet.Gameplay.T4Quetes
{
    /// <summary>Source Acte II d'un matériau haut palier dans une zone.</summary>
    public sealed class SourceMateriauT4
    {
        public string ZoneId, MateriauId, Source, Recolte;
        public int Palier => MateriauxT3.Def(MateriauId)?.Palier ?? 0;
    }

    public static class MateriauxT4
    {
        static SourceMateriauT4 S(string zone, string materiau,
            string source, string recolte) => new SourceMateriauT4
            { ZoneId = zone, MateriauId = materiau, Source = source, Recolte = recolte };

        /// <summary>Sources T4-T6 par carte/branche (3 familles quand la
        /// carte les porte, sinon la famille dominante du biome).</summary>
        public static readonly SourceMateriauT4[] Sources =
        {
            // Val de Givre + branches (T4, crevasse T5).
            S("elem_hiver","minerai_orichalque","Filons sous la glace, loups des neiges","Filon sous glace"),
            S("elem_hiver","cuir_ombre","Loups des neiges et loutres des glaces","Bêtes du givre"),
            S("elem_hiver","cristal_royal","Slimes de givre, glace qui chante","Gisement de givre"),
            S("lac_miroir","cristal_royal","Slimes de banquise du lac","Gisement de banquise"),
            S("lac_miroir","cuir_ombre","Loups du lac","Bêtes du lac"),
            S("crevasse_givre","minerai_adamantite","Filons de la crevasse, géants de glace","Filon de crevasse"),
            S("crevasse_givre","cuir_draconique","Mammouth de la Crevasse et sa meute","Bêtes de crevasse"),
            // Forêt profonde + branches (T4, nid T5).
            S("elem_foret_profonde","minerai_orichalque","Racines qui soulèvent le minerai","Filon de racines"),
            S("elem_foret_profonde","cuir_ombre","Loups sylvestres, dryades profondes","Bêtes des racines"),
            S("elem_foret_profonde","cristal_royal","Slimes de sève ancienne","Gisement de sève"),
            S("clairiere_seve","cuir_ombre","Loups de clairière","Bêtes de clairière"),
            S("clairiere_seve","cristal_royal","Slimes de sève dorée","Gisement de sève dorée"),
            S("nid_racines","cristal_astral","Cœur du nid, derrière les ronces","Gisement du nid"),
            S("nid_racines","cuir_draconique","Araignées et dryades du nid","Bêtes du nid"),
            // Terres de braise + branches (T5, fournaise T6).
            S("elem_braise","minerai_adamantite","Champs de scories, gobelins des fournaises","Filon de scories"),
            S("elem_braise","cuir_draconique","Scarabées de cendre, chauves-souris de suie","Bêtes de cendre"),
            S("elem_braise","cristal_astral","Slimes de braise refroidis","Gisement de braise"),
            S("champs_cendre","minerai_adamantite","Champs moissonnés au minerai","Filon des champs"),
            S("fournaise_ancienne","coeur_montagne","Cœur de Fournaise, forge des anciens","Affleurement de fournaise"),
            S("fournaise_ancienne","cristal_astral","Slimes de magma","Gisement de magma"),
            // Marais de brume + branches (T5, voile T6).
            S("elem_brume","minerai_adamantite","Filons noyés du marais","Filon noyé"),
            S("elem_brume","cuir_draconique","Dryades voilées, araignées de brume","Bêtes de brume"),
            S("elem_brume","cristal_astral","Brume qui cristallise la nuit","Gisement de brume épaisse"),
            S("tourbieres_voile","cuir_draconique","Bêtes des tourbières","Bêtes de tourbe"),
            S("voile_perdu","coeur_etoile","Sanctuaire scellé du Voile Perdu","Cœur d'étoile voilé"),
            S("voile_perdu","cuir_primordial","Dryades perdues du sanctuaire","Bêtes perdues"),
            // Hautes-Pierres + branches (T6, carrière T5).
            S("elem_pierre","coeur_montagne","Carrière est, géants de granit","Affleurement du cœur"),
            S("elem_pierre","cuir_primordial","Bêtes des Hautes-Pierres","Bêtes de granit"),
            S("elem_pierre","coeur_etoile","Seuil de givre, étoiles enterrées","Cœur d'étoile de pierre"),
            S("carriere_adamantite","minerai_adamantite","La carrière elle-même, partout","Filon de carrière"),
            S("tombe_tailleur","coeur_montagne","Tombe du Tailleur, gardien au fond","Affleurement funéraire"),
            S("tombe_tailleur","cuir_primordial","Géants funéraires","Bêtes funéraires"),
            // Cœur + branches (T6).
            S("elem_coeur","coeur_montagne","Ce que le Cœur laisse tomber","Affleurement du Cœur"),
            S("elem_coeur","cuir_primordial","Dryades primordiales","Bêtes primordiales"),
            S("elem_coeur","coeur_etoile","Jardins du Cœur, arène du Gardien","Cœur d'étoile du Cœur"),
            S("jardins_aurore","cuir_primordial","Dryades d'aurore","Bêtes d'aurore"),
            S("jardins_aurore","coeur_etoile","Rosée du Cœur qui cristallise","Cœur d'étoile d'aurore"),
            S("sanctuaire_sept","coeur_etoile","Sanctuaire des Sept, donjon final","Cœur d'étoile du sanctuaire"),
            S("sanctuaire_sept","cuir_primordial","Gardiens du sanctuaire","Bêtes du sanctuaire"),
        };

        public static List<SourceMateriauT4> SourcesZone(string zoneId)
        {
            string z = DefinitionsQuetesT4.NormaliserZone(zoneId);
            var liste = new List<SourceMateriauT4>();
            foreach (var s in Sources) if (s.ZoneId == z) liste.Add(s);
            return liste;
        }

        /// <summary>Matériaux hauts paliers (T4+) récoltables dans une
        /// zone, dédupliqués, ordre palier croissant.</summary>
        public static List<MateriauT3> RecoltablesZone(string zoneId)
        {
            var vus = new HashSet<string>();
            var liste = new List<MateriauT3>();
            foreach (var s in SourcesZone(zoneId))
            {
                var m = MateriauxT3.Def(s.MateriauId);
                if (m != null && vus.Add(m.Id)) liste.Add(m);
            }
            liste.Sort((a, b) => a.Palier.CompareTo(b.Palier));
            return liste;
        }

        /// <summary>Nom d'affichage joueur (réutilise la table T3).</summary>
        public static string NomAffiche(string id) => MateriauxT3.NomAffiche(id);
    }

    /// <summary>Nœud de récolte Acte II posé par le Monde : charges
    /// limitées, recharge dans le temps, rendement 1 (+1 bonus 25 % au
    /// tirage injectable). Même logique que NoeudRecolteT3, zone au lieu
    /// d'étage. Aucun visuel par code : l'art appartient au lot Monde.</summary>
    public sealed class NoeudRecolteT4
    {
        public string Id;
        public string MateriauId;
        public string ZoneId;
        public int ChargesMax = 3;
        public int Charges = 3;
        public float RespawnSecondes = 240f;
        float _rechargeDans;

        public bool Disponible => Charges > 0;
        public float RechargeDans => Math.Max(0f, _rechargeDans);

        public NoeudRecolteT4(string id, string materiauId, string zoneId,
                              int chargesMax = 3)
        {
            Id = id; MateriauId = materiauId;
            ZoneId = DefinitionsQuetesT4.NormaliserZone(zoneId);
            ChargesMax = Math.Max(1, chargesMax);
            Charges = ChargesMax;
        }

        public string Recolter(EtatInventaireEquipement etat,
                               out int quantite, double tirage = -1)
        {
            quantite = 0;
            string nom = MateriauxT4.NomAffiche(MateriauId);
            if (!Disponible)
                return nom + " : nœud épuisé, recharge dans "
                       + (int)Math.Ceiling(RechargeDans) + " s.";
            Charges--;
            quantite = 1 + ((tirage < 0 ? new Random().NextDouble() : tirage)
                            < 0.25 ? 1 : 0);
            etat.Ajouter(MateriauId, quantite);
            if (Charges == 0) _rechargeDans = RespawnSecondes;
            return "+" + quantite + " " + nom + " (charges restantes : "
                   + Charges + "/" + ChargesMax + ").";
        }

        public void Tick(float dt)
        {
            if (Charges > 0 || _rechargeDans <= 0f) return;
            _rechargeDans -= dt;
            if (_rechargeDans <= 0f) Charges = ChargesMax;
        }

        public void RestaurerCharges(int charges)
        {
            Charges = Math.Max(0, Math.Min(ChargesMax, charges));
            _rechargeDans = Charges == 0 ? RespawnSecondes : 0f;
        }
    }
}
