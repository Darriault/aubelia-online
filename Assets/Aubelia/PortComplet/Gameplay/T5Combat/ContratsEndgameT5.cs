using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Gameplay.T4Combat;

namespace Aubelia.PortComplet.Gameplay.T5Combat
{
    /// <summary>
    /// Palier de difficulté d'un contrat endgame (choisi au panneau
    /// de contrats, proposition à valider par Dave). Le palier 1
    /// reprend exactement l'Éprouvé existant (niveau 17, Godot
    /// dungeon_scale : PV x1,35, dégâts +2, XP/or x1,5) ; les
    /// paliers 2 et 3 prolongent la même logique, simples et
    /// prévisibles. Le palier 3 exige l'éveil choisi (niveau 50).
    /// Le scaling de groupe T4 (PV +60 %/membre, dégâts +10 %,
    /// XP +10 %) se compose par-dessus, dans cet ordre.
    /// </summary>
    [Serializable]
    public sealed class PalierContratEndgameT5
    {
        public int Palier;            // 1 / 2 / 3
        public string Nom;
        public float MultPv;
        public int BonusDegats;       // +dégâts par coup, comme Éprouvé
        public float MultRecompenses; // or / XP / éclats
        public bool ExigeEveil;
    }

    /// <summary>
    /// Contrat répétable endgame : chasse (packs), collecte
    /// (matériaux paliers 5-6) ou boss (réapparition contractuelle
    /// d'un boss déjà vaincu, sans reposer son flag). Cibles = ids
    /// quête réels T3/T4, zones = cartes T4 ou "mines".
    /// </summary>
    [Serializable]
    public sealed class ContratDefT5
    {
        public string Id;
        public string Nom;
        public string Type;        // chasse / collecte / boss
        public string ZoneId;      // carte T4 / mines
        public string CibleId;     // id quête monstre ou item matériau
        public string CibleNom;
        public int Objectif;       // kills / items / 1 boss
        public int NiveauRequis;   // 45 chasse/collecte, 50 boss
        public int OrBase;
        public int ExperienceBase;
        public int EclatsBase;     // éclats d'éveil (avant palier)
        public string MateriauId;  // récompense matériau, "" si aucune
        public int MateriauQuantite;
    }

    /// <summary>Catalogue des contrats + paliers + scaling.</summary>
    public static class CatalogueContratsT5
    {
        public const int ContratsActifsMax = 3;
        // Au niveau 50 l'XP ne sert plus à monter : convertie en
        // éclats d'éveil, monnaie endgame (changement de voie à
        // venir, forge). 100 XP = 1 éclat, simple et lisible.
        public const int XpParEclatEveil = 100;
        public const string ItemEclatEveil = "eclat_eveil";

        public static readonly PalierContratEndgameT5[] Paliers =
        {
            new PalierContratEndgameT5 { Palier = 1, Nom = "Éprouvé",
                MultPv = 1.35f, BonusDegats = 2,
                MultRecompenses = 1.5f, ExigeEveil = false },
            new PalierContratEndgameT5 { Palier = 2, Nom = "Éprouvé supérieur",
                MultPv = 1.80f, BonusDegats = 4,
                MultRecompenses = 2.0f, ExigeEveil = false },
            new PalierContratEndgameT5 { Palier = 3, Nom = "Éveil",
                MultPv = 2.40f, BonusDegats = 6,
                MultRecompenses = 3.0f, ExigeEveil = true },
        };

        public static PalierContratEndgameT5 Palier(int palier)
        {
            foreach (var p in Paliers)
                if (p.Palier == palier) return p;
            return null;
        }

        static ContratDefT5 C(string id, string nom, string type,
            string zone, string cible, string cibleNom, int objectif,
            int niveau, int or, int xp, int eclats,
            string materiau, int quantite) => new ContratDefT5
        {
            Id = id, Nom = nom, Type = type, ZoneId = zone,
            CibleId = cible, CibleNom = cibleNom, Objectif = objectif,
            NiveauRequis = niveau, OrBase = or, ExperienceBase = xp,
            EclatsBase = eclats, MateriauId = materiau,
            MateriauQuantite = quantite,
        };

        // Récompenses de base calibrées sur l'existant : contrat
        // Godot niveau 17-18 = 450-700 XP / 160-260 or, quête
        // debloc_eveil = 3000 XP / 1500 or, boss élémentaire =
        // 400-800 or. Endgame 45-50 : chasse/collecte ~1000-1500 XP,
        // boss ~2500-3000 XP, avant multiplicateur de palier.
        public static readonly ContratDefT5[] Contrats =
        {
            // ---- Chasse (packs des cartes hautes + Mines profondes)
            C("contrat_t5_chasse_coeur", "Chasse : les gardiens du Cœur",
                "chasse", "coeur", "slime_coeur", "Slime du Cœur",
                12, 45, 500, 1200, 2, "cristal_astral", 2),
            C("contrat_t5_chasse_aurore", "Chasse : dryades d'aurore",
                "chasse", "jardins_aurore", "dryade_aurore",
                "Dryade d'aurore", 10, 45, 500, 1200, 2,
                "cuir_draconique", 2),
            C("contrat_t5_chasse_sept", "Chasse : le Sanctuaire des Sept",
                "chasse", "sanctuaire_sept", "geant_sept",
                "Géant des Sept", 4, 48, 700, 1600, 3,
                "minerai_adamantite", 2),
            C("contrat_t5_chasse_mines", "Chasse : slimes de cristal profonds",
                "chasse", "mines", "slime_cristal", "Slime de cristal",
                15, 45, 450, 1100, 2, "cristal_astral", 2),
            // ---- Collecte (matériaux paliers 5-6, jamais en boutique)
            C("contrat_t5_collecte_montagne",
                "Collecte : cœurs de montagne",
                "collecte", "mines", "coeur_montagne",
                "Cœur de montagne", 2, 45, 600, 1300, 3, "", 0),
            C("contrat_t5_collecte_etoile", "Collecte : cœurs d'étoile",
                "collecte", "coeur", "coeur_etoile", "Cœur d'étoile",
                2, 48, 700, 1500, 4, "", 0),
            C("contrat_t5_collecte_cuir",
                "Collecte : cuir primordial",
                "collecte", "jardins_aurore", "cuir_primordial",
                "Cuir primordial", 3, 45, 550, 1200, 2, "", 0),
            C("contrat_t5_collecte_adamantite",
                "Collecte : adamantite des profondeurs",
                "collecte", "carriere_adamantite",
                "minerai_adamantite", "Minerai d'adamantite",
                4, 45, 500, 1100, 2, "", 0),
            // ---- Boss (niveau 50, réapparition contractuelle)
            C("contrat_t5_boss_coeur",
                "Contrat : le Gardien du Cœur élémentaire",
                "boss", "coeur", "gardien_coeur_elementaire",
                "Gardien du Cœur élémentaire",
                1, 50, 1200, 3000, 6, "coeur_etoile", 1),
            C("contrat_t5_boss_sept", "Contrat : le Septième Gardien",
                "boss", "sanctuaire_sept", "septieme_gardien",
                "Septième Gardien",
                1, 50, 1100, 2800, 5, "coeur_montagne", 1),
            C("contrat_t5_boss_tombe", "Contrat : le Gardien de la Tombe",
                "boss", "tombe_tailleur", "gardien_tombe",
                "Gardien de la Tombe",
                1, 50, 1000, 2600, 5, "cuir_primordial", 1),
            C("contrat_t5_boss_mines",
                "Contrat : le Roi des profondeurs",
                "boss", "mines", "gardien_50",
                "Roi des profondeurs (étage 50)",
                1, 50, 1200, 3000, 6, "coeur_montagne", 1),
        };

        public static ContratDefT5 ParId(string id)
        {
            foreach (var c in Contrats)
                if (c.Id == id) return c;
            return null;
        }

        /// <summary>
        /// Offres du panneau pour un jour donné (numéro de jour
        /// fourni par l'intégration, rotation déterministe) :
        /// 1 chasse + 1 collecte + 1 boss, jamais deux fois la même
        /// offre deux jours de suite. Tous les contrats restent
        /// acceptables hors rotation ; l'offre du jour paie plein,
        /// les répétitions du même jour sont dégressives (voir
        /// GestionContratsT5).
        /// </summary>
        public static ContratDefT5[] OffresDuJour(int jour)
        {
            var offres = new List<ContratDefT5>();
            foreach (string type in new[] { "chasse", "collecte", "boss" })
            {
                var duType = new List<ContratDefT5>();
                foreach (var c in Contrats)
                    if (c.Type == type) duType.Add(c);
                int i = ((jour % duType.Count) + duType.Count)
                    % duType.Count;
                offres.Add(duType[i]);
            }
            return offres.ToArray();
        }

        /// <summary>
        /// Applique le scaling endgame à une définition de monstre
        /// ou de boss de contrat : palier d'abord (PV x, dégâts +,
        /// XP/or x), puis scaling de groupe T4. Solo toujours
        /// possible. Le butin matériau reste tiré par membre par
        /// l'intégration, comme en donjon T4.
        /// </summary>
        public static ScalingEndgameT5 AppliquerScalingEndgame(
            DefinitionMonstreT2 def, int palier, int tailleGroupe,
            Vector3 position)
        {
            var p = Palier(palier) ?? Paliers[0];
            int groupe = Mathf.Clamp(tailleGroupe, 1,
                CatalogueDonjonsT4.TailleGroupeMax);
            def.PvMax = Mathf.RoundToInt(def.PvMax * p.MultPv);
            def.Degats += p.BonusDegats;
            def.Experience = Mathf.RoundToInt(
                def.Experience * p.MultRecompenses);
            def.OrMin = Mathf.RoundToInt(def.OrMin * p.MultRecompenses);
            def.OrMax = Mathf.RoundToInt(def.OrMax * p.MultRecompenses);
            CatalogueDonjonsT4.AppliquerScalingGroupe(def, groupe);
            var resume = new ScalingEndgameT5
            {
                MonstreId = def.IdEffectif, NomAffiche = def.NomAffiche,
                Palier = p.Palier, TailleGroupe = groupe,
                MultPv = p.MultPv
                    * CatalogueDonjonsT4.MultPv(groupe),
                MultDegats = groupe <= 1 ? 1f
                    : CatalogueDonjonsT4.MultDegats(groupe),
                MultRecompenses = p.MultRecompenses,
                PvMaxApres = def.PvMax, DegatsApres = def.Degats,
                Position = position,
            };
            EvenementsCombatT5.PublierScaling(resume);
            return resume;
        }
    }

    /// <summary>
    /// État des contrats endgame d'un joueur : acceptation (max 3,
    /// 1 seul boss à la fois), progression depuis les événements
    /// T1 (MonstreTue / ButinTombe, branchés par
    /// ExtensionEveilT5), abandon, récompenses. Répétable sans
    /// limite, mais dégressif le même jour pour le même contrat
    /// (100 % / 50 % / 25 % or-XP-éclats, matériau inchangé) :
    /// le farm reste possible, la rotation du panneau paie mieux.
    /// Persistance hors lot : l'intégration lit les compteurs et
    /// réinjecte via Restaurer.
    /// </summary>
    public sealed class GestionContratsT5
    {
        sealed class Actif
        {
            public ContratDefT5 Def;
            public int Palier;
            public int Progression;
            public int Jour;
        }

        readonly Dictionary<string, Actif> _actifs =
            new Dictionary<string, Actif>();
        // Complétions par contrat et par jour (dégressivité).
        readonly Dictionary<string, int> _completionsJour =
            new Dictionary<string, int>();

        public int NombreActifs => _actifs.Count;
        public bool EstActif(string contratId) =>
            contratId != null && _actifs.ContainsKey(contratId);
        public int ProgressionDe(string contratId) =>
            EstActif(contratId) ? _actifs[contratId].Progression : 0;

        static string CleJour(string contratId, int jour) =>
            contratId + "@" + jour;

        public int Completions(string contratId, int jour) =>
            _completionsJour.TryGetValue(CleJour(contratId, jour),
                out int n) ? n : 0;

        /// <summary>Facteur dégressif du jour : 1, puis 0,5, puis 0,25.</summary>
        public static float FacteurRepetition(int completionsDeja) =>
            completionsDeja <= 0 ? 1f
            : completionsDeja == 1 ? 0.5f : 0.25f;

        public bool Accepter(string contratId, int palier, int niveau,
            bool eveilChoisi, int jour, out string raison)
        {
            raison = "";
            var def = CatalogueContratsT5.ParId(contratId);
            var p = CatalogueContratsT5.Palier(palier);
            if (def == null || p == null)
            {
                raison = "Contrat ou palier inconnu.";
                Publier(def, palier, "refuse", 0, raison);
                return false;
            }
            if (EstActif(contratId))
            {
                raison = "Contrat déjà actif.";
                Publier(def, palier, "refuse",
                    ProgressionDe(contratId), raison);
                return false;
            }
            if (_actifs.Count >= CatalogueContratsT5.ContratsActifsMax)
            {
                raison = "Trois contrats actifs au maximum : "
                    + "termine ou abandonne d'abord.";
                Publier(def, palier, "refuse", 0, raison);
                return false;
            }
            if (def.Type == "boss")
                foreach (var a in _actifs.Values)
                    if (a.Def.Type == "boss")
                    {
                        raison = "Un seul contrat de boss à la fois.";
                        Publier(def, palier, "refuse", 0, raison);
                        return false;
                    }
            if (niveau < def.NiveauRequis)
            {
                raison = "Contrat de niveau " + def.NiveauRequis + ".";
                Publier(def, palier, "refuse", 0, raison);
                return false;
            }
            if (p.ExigeEveil && !eveilChoisi)
            {
                raison = "Palier Éveil : choisis d'abord ta voie "
                    + "d'éveil (niveau 50).";
                Publier(def, palier, "refuse", 0, raison);
                return false;
            }
            _actifs[contratId] = new Actif
            {
                Def = def, Palier = palier, Progression = 0, Jour = jour,
            };
            Publier(def, palier, "accepte", 0, "");
            return true;
        }

        public bool Abandonner(string contratId)
        {
            if (!EstActif(contratId)) return false;
            var a = _actifs[contratId];
            _actifs.Remove(contratId);
            Publier(a.Def, a.Palier, "abandonne", a.Progression, "");
            return true;
        }

        /// <summary>
        /// Mort d'un monstre (EvenementsCombatT1.MonstreTue) :
        /// compte pour les contrats chasse/boss de la même zone
        /// et de la même cible. Retourne les contrats terminés
        /// par ce kill (récompenses dans l'événement ContratChange).
        /// </summary>
        public string[] SignalerMort(string monstreId, string zoneId)
        {
            var termines = new List<string>();
            foreach (var a in new List<Actif>(_actifs.Values))
            {
                if (a.Def.Type == "collecte") continue;
                if (a.Def.CibleId != monstreId) continue;
                if (a.Def.ZoneId != zoneId) continue;
                a.Progression++;
                if (a.Progression >= a.Def.Objectif)
                {
                    Terminer(a);
                    termines.Add(a.Def.Id);
                }
                else Publier(a.Def, a.Palier, "progression",
                    a.Progression, "");
            }
            return termines.ToArray();
        }

        /// <summary>
        /// Butin tombé (EvenementsCombatT1.ButinTombe) : compte
        /// les items cibles des contrats collecte actifs. La
        /// consommation des items à la remise appartient à
        /// l'intégration (inventaire), comme les collectes T1-T4.
        /// </summary>
        public string[] SignalerButin(LigneButinT1[] items)
        {
            var termines = new List<string>();
            if (items == null) return termines.ToArray();
            foreach (var a in new List<Actif>(_actifs.Values))
            {
                if (a.Def.Type != "collecte") continue;
                foreach (var ligne in items)
                    if (ligne.ItemId == a.Def.CibleId)
                        a.Progression += ligne.Quantite;
                if (a.Progression >= a.Def.Objectif)
                {
                    Terminer(a);
                    termines.Add(a.Def.Id);
                }
                else if (a.Progression > 0)
                    Publier(a.Def, a.Palier, "progression",
                        a.Progression, "");
            }
            return termines.ToArray();
        }

        void Terminer(Actif a)
        {
            _actifs.Remove(a.Def.Id);
            string cle = CleJour(a.Def.Id, a.Jour);
            int deja = Completions(a.Def.Id, a.Jour);
            _completionsJour[cle] = deja + 1;
            var p = CatalogueContratsT5.Palier(a.Palier);
            float facteur = p.MultRecompenses
                * FacteurRepetition(deja);
            int or = Mathf.RoundToInt(a.Def.OrBase * facteur);
            int xp = Mathf.RoundToInt(a.Def.ExperienceBase * facteur);
            // Éclats : base du contrat + conversion de l'XP endgame.
            int eclats = Mathf.RoundToInt(a.Def.EclatsBase * facteur)
                + xp / CatalogueContratsT5.XpParEclatEveil;
            EvenementsCombatT5.PublierContrat(new ContratT5
            {
                ContratId = a.Def.Id, NomContrat = a.Def.Nom,
                Type = a.Def.Type, ZoneId = a.Def.ZoneId,
                Palier = a.Palier, Etape = "termine",
                Progression = a.Def.Objectif,
                Objectif = a.Def.Objectif,
                Or = or, Experience = xp, EclatsEveil = eclats,
                Raison = "",
            });
        }

        void Publier(ContratDefT5 def, int palier, string etape,
            int progression, string raison)
        {
            if (def == null) return;
            EvenementsCombatT5.PublierContrat(new ContratT5
            {
                ContratId = def.Id, NomContrat = def.Nom,
                Type = def.Type, ZoneId = def.ZoneId,
                Palier = palier, Etape = etape,
                Progression = progression, Objectif = def.Objectif,
                Or = 0, Experience = 0, EclatsEveil = 0,
                Raison = raison ?? "",
            });
        }

        /// <summary>Réinjection sauvegarde des compteurs du jour.</summary>
        public void RestaurerCompletions(
            IEnumerable<KeyValuePair<string, int>> compteurs)
        {
            _completionsJour.Clear();
            if (compteurs == null) return;
            foreach (var kv in compteurs)
                if (!string.IsNullOrEmpty(kv.Key))
                    _completionsJour[kv.Key] = kv.Value;
        }

        public IReadOnlyDictionary<string, int> CompteursJour =>
            _completionsJour;
    }
}
