using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T4Combat
{
    /// <summary>
    /// Effet chiffré d'une branche de spécialisation (niveau 30).
    /// Les 16 branches (ids, noms, orientations) sont celles du lot
    /// quêtes T4 (T4Quetes/SpecialisationT4.cs, choix + UI + sauvegarde,
    /// proposition à valider par Dave) : ce lot combat fournit les
    /// chiffres et mutations que ce lot laissait explicitement au
    /// lot classes/combat. Choix simple et logique :
    ///  - 2 branches par classe d'évolution (8 classes, 16 branches),
    ///    deux façons de jouer la même classe, jamais une nouvelle
    ///    classe : aucun sort nouveau, aucune icône ni strip nouveau
    ///    (règle Dave : aucun design par code) ;
    ///  - chaque branche = 1 passif chiffré (multiplicateurs simples),
    ///    1 mutation d'un sort actif existant, 1 mutation de l'ultime
    ///    existant, 1 affinité d'élément qui récompense l'accordage
    ///    assorti (+10 % quand l'élément du coup = affinité) ;
    ///  - le placement Dave du sort muté ne change pas (target =
    ///    effet d'arme sur le lanceur + impact centré torse, zone =
    ///    ellipse plate au sol back/front bottes visibles, self =
    ///    centré sans cacher le visage, dash = traînée derrière) :
    ///    la mutation change les chiffres et un effet secondaire,
    ///    jamais l'endroit où l'effet se porte ;
    ///  - choix réversible à la forge d'un village contre de l'or
    ///    (comme l'accordage : jamais enfermé), coût à valider.
    /// Les multiplicateurs sont lus par l'intégration via
    /// GestionSpecialisationT4 (hooks Degats/Soin/Recharge/Rayon) :
    /// les extensions T2/T3 ne sont pas modifiées par ce lot.
    /// </summary>
    [Serializable]
    public sealed class EffetBrancheT4
    {
        public string Id;
        public string Nom;
        public string ClasseEvolutionId;
        public string Role;          // degats / degats_zone / survie / soutien / controle
        public string Accroche;      // une phrase, choix lisible en un coup d'œil
        public string PassifNom;
        public string PassifDescription;
        public string SortMuteSlug;  // sort actif existant de la classe
        public string SortMuteNom;
        public string MutationSort;  // ce qui change, placement inchangé
        public string UltimeSlug;    // ultime existant de la classe
        public string MutationUltime;
        public string ElementAffinite; // accordage assorti récompensé
        // Multiplicateurs du passif (1 = neutre). Simples et lisibles :
        // pas d'empilement caché, le joueur peut prévoir ses chiffres.
        public float MultDegats = 1f;        // tous les dégâts de sorts
        public float MultDegatsZone = 1f;    // en plus, sorts placement zone
        public float MultDegatsCible = 1f;   // en plus, sorts placement target
        public float MultSoin = 1f;          // soins et boucliers donnés
        public float ReductionRecus;         // 0,10 = -10 % dégâts reçus
        public float MultRecharge = 1f;      // recharges des sorts (0,85 = -15 %)
        public float MultRechargeUltime = 1f;
        public float MultRayonZone = 1f;     // rayon des zones au sol
    }

    /// <summary>Catalogue des 16 branches (2 par classe d'évolution).</summary>
    public static class CatalogueEffetsSpecialisationT4
    {
        public const int NiveauSpecialisation = 30;
        public const int CoutChangementForgeOr = 1500; // aligné T4Quetes PrixChangement
        public const float BonusAffiniteAccordage = 1.10f;

        public static readonly EffetBrancheT4[] Branches =
        {
            // ---- Garde-Brume (Écuyer) : tenir la ligne ou trancher l'aube
            new EffetBrancheT4
            {
                Id = "garde_brume_rempart", Nom = "Rempart de brume",
                ClasseEvolutionId = "garde_brume", Role = "survie",
                Accroche = "Le mur tient, et ceux derrière lui aussi.",
                PassifNom = "Brume épaisse",
                PassifDescription = "Boucliers et soins +25 %, dégâts reçus -10 %.",
                SortMuteSlug = "mur_de_brume", SortMuteNom = "Mur de brume",
                MutationSort = "La brume au sol régénère aussi les alliés dedans (ellipse back/front, bottes visibles).",
                UltimeSlug = "forteresse_blanche",
                MutationUltime = "La forteresse rend un bouclier aux alliés proches à la fin.",
                ElementAffinite = "ombre",
                MultSoin = 1.25f, ReductionRecus = 0.10f,
            },
            new EffetBrancheT4
            {
                Id = "garde_brume_veille", Nom = "Veille des seuils",
                ClasseEvolutionId = "garde_brume", Role = "controle",
                Accroche = "Garder les passages : on ne franchit pas sans permission.",
                PassifNom = "Seuils gardés",
                PassifDescription = "Zones au sol +15 % de rayon, recharges -10 %.",
                SortMuteSlug = "mur_de_brume", SortMuteNom = "Mur de brume",
                MutationSort = "La brume au sol ralentit beaucoup plus les ennemis dedans (ellipse back/front, bottes visibles).",
                UltimeSlug = "forteresse_blanche",
                MutationUltime = "La forteresse ralentit les ennemis autour pendant toute sa durée.",
                ElementAffinite = "ombre",
                MultRayonZone = 1.15f, MultRecharge = 0.90f,
            },
            // ---- Lame des Cendres (Écuyer) : brûler fort ou bouger vite
            new EffetBrancheT4
            {
                Id = "lame_cendres_duel", Nom = "Duel de braise",
                ClasseEvolutionId = "lame_cendres", Role = "degats",
                Accroche = "Un adversaire, une lame, pas de témoin.",
                PassifNom = "Feu entretenu",
                PassifDescription = "Dégâts des sorts sur cible +20 %.",
                SortMuteSlug = "laceration_vive", SortMuteNom = "Lacération vive",
                MutationSort = "La lacération laisse une brûlure sur le monstre touché (flamme sur la cible, pas sur la lame).",
                UltimeSlug = "danse_des_braises",
                MutationUltime = "La danse se concentre sur la cible la plus proche, frappes au torse.",
                ElementAffinite = "feu",
                MultDegatsCible = 1.20f,
            },
            new EffetBrancheT4
            {
                Id = "lame_cendres_trainee", Nom = "Traînée de cendres",
                ClasseEvolutionId = "lame_cendres", Role = "degats_zone",
                Accroche = "Le sol brûle encore après ton départ.",
                PassifNom = "Braises semées",
                PassifDescription = "Zones au sol +20 % de dégâts.",
                SortMuteSlug = "pas_de_cendre", SortMuteNom = "Pas de cendre",
                MutationSort = "Le pas laisse une traînée de braises au sol derrière le lanceur (jamais sous les pieds).",
                UltimeSlug = "danse_des_braises",
                MutationUltime = "La danse laisse une traînée de braises au sol derrière le lanceur.",
                ElementAffinite = "feu",
                MultDegatsZone = 1.20f,
            },
            // ---- Pisteur Sylvestre (Chasseur) : fermer la forêt ou la nourrir
            new EffetBrancheT4
            {
                Id = "pisteur_pieges", Nom = "Maître des collets",
                ClasseEvolutionId = "pisteur_sylvestre", Role = "controle",
                Accroche = "La forêt se referme sur ceux qui y entrent.",
                PassifNom = "Sous-bois dense",
                PassifDescription = "Zones au sol +20 % de dégâts, +10 % de rayon.",
                SortMuteSlug = "collet_de_seve", SortMuteNom = "Collet de sève",
                MutationSort = "Le collet enracine 1 s de plus (ellipse plate au sol).",
                UltimeSlug = "foret_qui_se_referme",
                MutationUltime = "La forêt qui se referme ralentit aussi après sa fin, 3 s.",
                ElementAffinite = "nature",
                MultDegatsZone = 1.20f, MultRayonZone = 1.10f,
            },
            new EffetBrancheT4
            {
                Id = "pisteur_traque", Nom = "Traque sans relâche",
                ClasseEvolutionId = "pisteur_sylvestre", Role = "degats",
                Accroche = "Une proie marquée ne s'échappe pas.",
                PassifNom = "Piste fraîche",
                PassifDescription = "Dégâts de sorts +15 %.",
                SortMuteSlug = "spores_endormantes", SortMuteNom = "Spores endormantes",
                MutationSort = "La proie endormie par les spores prend +dégâts au réveil (ellipse plate au sol).",
                UltimeSlug = "foret_qui_se_referme",
                MutationUltime = "La forêt qui se referme marque les proies dedans : +dégâts reçus.",
                ElementAffinite = "nature",
                MultDegats = 1.15f,
            },
            // ---- Fauconnier des Falaises (Chasseur) : serre ou vent
            new EffetBrancheT4
            {
                Id = "fauconnier_plongeon", Nom = "Plongeon du faucon",
                ClasseEvolutionId = "fauconnier_falaises", Role = "controle",
                Accroche = "Frapper d'en haut, repartir avant la réponse.",
                PassifNom = "Courant portant",
                PassifDescription = "Recharges -15 %, ultime -15 %.",
                SortMuteSlug = "plongeon_du_faucon", SortMuteNom = "Plongeon du faucon",
                MutationSort = "Le plongeon rend un peu de SP à l'impact (impact centré torse).",
                UltimeSlug = "chute_du_ciel",
                MutationUltime = "La chute du ciel recharge plus vite si elle tue.",
                ElementAffinite = "vent",
                MultRecharge = 0.85f, MultRechargeUltime = 0.85f,
            },
            new EffetBrancheT4
            {
                Id = "fauconnier_oeil", Nom = "Œil des falaises",
                ClasseEvolutionId = "fauconnier_falaises", Role = "soutien",
                Accroche = "Marquer les faiblesses pour tout le groupe.",
                PassifNom = "Vue d'ensemble",
                PassifDescription = "Soins et boucliers +20 %.",
                SortMuteSlug = "oeil_du_rapace", SortMuteNom = "Œil du rapace",
                MutationSort = "L'œil marque la proie : +dégâts reçus pour tout le groupe (centré, visage dégagé).",
                UltimeSlug = "chute_du_ciel",
                MutationUltime = "La chute vise d'abord la proie marquée, dégâts concentrés au torse.",
                ElementAffinite = "lumiere",
                MultSoin = 1.20f,
            },
            // ---- Géomancien des Profondeurs (Runiste) : montagne ou faille
            new EffetBrancheT4
            {
                Id = "geomancien_piliers", Nom = "Piliers des profondeurs",
                ClasseEvolutionId = "geomancien_profondeurs", Role = "controle",
                Accroche = "La pièce obéit à ta géométrie.",
                PassifNom = "Pierre profonde",
                PassifDescription = "Zones +10 % de rayon, recharges -10 %.",
                SortMuteSlug = "piliers_de_pierre", SortMuteNom = "Piliers de pierre",
                MutationSort = "Les piliers enracinent brièvement les ennemis touchés (ellipse plate au sol).",
                UltimeSlug = "eveil_de_la_montagne",
                MutationUltime = "La montagne éveillée dresse des piliers supplémentaires autour du centre.",
                ElementAffinite = "terre",
                MultRayonZone = 1.10f, MultRecharge = 0.90f,
            },
            new EffetBrancheT4
            {
                Id = "geomancien_seisme", Nom = "Séisme contenu",
                ClasseEvolutionId = "geomancien_profondeurs", Role = "degats",
                Accroche = "La terre s'ouvre là où tu regardes.",
                PassifNom = "Pierre qui casse",
                PassifDescription = "Zones au sol +20 % de dégâts.",
                SortMuteSlug = "faille_lente", SortMuteNom = "Faille lente",
                MutationSort = "La faille fissure l'armure : +dégâts reçus dans la zone (ellipse horizontale, jamais tournée).",
                UltimeSlug = "eveil_de_la_montagne",
                MutationUltime = "L'aspiration de la montagne attire de plus loin.",
                ElementAffinite = "terre",
                MultDegatsZone = 1.20f,
            },
            // ---- Tisseur d'Échos (Runiste) : écho profond ou silence
            new EffetBrancheT4
            {
                Id = "tisseur_repetition", Nom = "Écho fidèle",
                ClasseEvolutionId = "tisseur_echos", Role = "degats",
                Accroche = "Chaque sort revient, un peu plus fort.",
                PassifNom = "Résonance",
                PassifDescription = "Dégâts de sorts +12 %, ultime -15 % de recharge.",
                SortMuteSlug = "tonnerre_en_retour", SortMuteNom = "Tonnerre en retour",
                MutationSort = "Le tonnerre rebondit sur un ennemi de plus (impact torse à chaque cible).",
                UltimeSlug = "choeur_des_echos",
                MutationUltime = "Le chœur rejoue aussi le dernier ultime, à moitié d'effet.",
                ElementAffinite = "eau",
                MultDegats = 1.12f, MultRechargeUltime = 0.85f,
            },
            new EffetBrancheT4
            {
                Id = "tisseur_vortex", Nom = "Vortex d'échos",
                ClasseEvolutionId = "tisseur_echos", Role = "controle",
                Accroche = "Personne ne sort du cercle.",
                PassifNom = "Voile tissé",
                PassifDescription = "Zones +15 % de rayon, recharges -10 %.",
                SortMuteSlug = "vortex_de_rosee", SortMuteNom = "Vortex de rosée",
                MutationSort = "Le vortex aspire de plus loin vers son centre (ellipse plate au sol).",
                UltimeSlug = "choeur_des_echos",
                MutationUltime = "Le chœur commence par un silence bref sur toute la zone.",
                ElementAffinite = "eau",
                MultRayonZone = 1.15f, MultRecharge = 0.90f,
            },
            // ---- Veilleur d'Aube (Pèlerin) : garder l'aube ou la trancher
            new EffetBrancheT4
            {
                Id = "veilleur_aube_partagee", Nom = "Aube partagée",
                ClasseEvolutionId = "veilleur_aube", Role = "soutien",
                Accroche = "Personne ne tombe avant le lever du jour.",
                PassifNom = "Première garde",
                PassifDescription = "Soins et boucliers +30 %.",
                SortMuteSlug = "egide_solaire", SortMuteNom = "Égide solaire",
                MutationSort = "L'égide couvre aussi l'allié le plus proche (centrée, visage dégagé).",
                UltimeSlug = "lever_du_jour",
                MutationUltime = "Le lever du jour soigne aussi les alliés dans la zone.",
                ElementAffinite = "lumiere",
                MultSoin = 1.30f,
            },
            new EffetBrancheT4
            {
                Id = "veilleur_croix", Nom = "Croix de lumière",
                ClasseEvolutionId = "veilleur_aube", Role = "degats",
                Accroche = "La lumière coupe aussi bien qu'elle soigne.",
                PassifNom = "Rayon dur",
                PassifDescription = "Dégâts de sorts +15 %.",
                SortMuteSlug = "croix_de_lumiere", SortMuteNom = "Croix de lumière",
                MutationSort = "La croix frappe pleine aussi hors ombre, à 70 % au lieu de 35 % (ellipse au sol).",
                UltimeSlug = "lever_du_jour",
                MutationUltime = "Le lever du jour aveugle 1 s de plus.",
                ElementAffinite = "lumiere",
                MultDegats = 1.15f,
            },
            // ---- Passeur d'Ombres (Pèlerin) : marque ou entre-deux
            new EffetBrancheT4
            {
                Id = "passeur_malediction", Nom = "Malédiction du passeur",
                ClasseEvolutionId = "passeur_ombres", Role = "degats",
                Accroche = "La marque décide qui traverse, et qui non.",
                PassifNom = "Signe du passeur",
                PassifDescription = "Dégâts des sorts sur cible +20 %.",
                SortMuteSlug = "marque_du_passeur", SortMuteNom = "Marque du passeur",
                MutationSort = "La marque se propage à l'ennemi le plus proche à la mort de la cible (impact torse).",
                UltimeSlug = "traversee_des_ombres",
                MutationUltime = "La traversée frappe la cible marquée une fois de plus.",
                ElementAffinite = "ombre",
                MultDegatsCible = 1.20f,
            },
            new EffetBrancheT4
            {
                Id = "passeur_passages", Nom = "Passages d'ombre",
                ClasseEvolutionId = "passeur_ombres", Role = "survie",
                Accroche = "Ni ici, ni là : entre les deux, à l'abri.",
                PassifNom = "Voile épais",
                PassifDescription = "Dégâts reçus -10 %, recharges -12 %.",
                SortMuteSlug = "pas_d_ombre", SortMuteNom = "Pas d'ombre",
                MutationSort = "Le pas d'ombre rend un bouclier bref à l'arrivée, derrière la cible.",
                UltimeSlug = "traversee_des_ombres",
                MutationUltime = "La traversée rend un bouclier à la fin de la chaîne.",
                ElementAffinite = "ombre",
                ReductionRecus = 0.10f, MultRecharge = 0.88f,
            },
        };

        public static EffetBrancheT4 ParId(string id)
        {
            foreach (var b in Branches)
                if (b.Id == id) return b;
            return null;
        }

        /// <summary>Les 2 branches offertes à une classe d'évolution.</summary>
        public static EffetBrancheT4[] PourClasse(string classeEvolutionId)
        {
            var liste = new List<EffetBrancheT4>();
            foreach (var b in Branches)
                if (b.ClasseEvolutionId == classeEvolutionId) liste.Add(b);
            return liste.ToArray();
        }
    }

    /// <summary>
    /// État et règles du choix de spécialisation d'un joueur.
    /// Déblocage : niveau 30 + déblocage "specialisation" (quête boss
    /// 30 des Mines, T3) + classe d'évolution choisie (niveau 10).
    /// Premier choix gratuit ; changement à la forge contre
    /// CoutChangementForgeOr (jamais enfermé, comme l'accordage).
    /// Persistance sauvegarde hors lot : l'intégration lit BrancheId
    /// et réinjecte via Restaurer, comme GatesMinesT3.
    /// </summary>
    public sealed class GestionSpecialisationT4
    {
        public string ClasseEvolutionId { get; private set; } = "";
        public EffetBrancheT4 Branche { get; private set; }
        public string BrancheId => Branche != null ? Branche.Id : "";

        public bool Debloque(int niveau, bool deblocageSpecialisation) =>
            niveau >= CatalogueEffetsSpecialisationT4.NiveauSpecialisation
            && deblocageSpecialisation
            && !string.IsNullOrEmpty(ClasseEvolutionId);

        public void DefinirClasseEvolution(string classeEvolutionId)
        {
            ClasseEvolutionId = classeEvolutionId ?? "";
            // Changer d'évolution invalide une branche d'une autre classe.
            if (Branche != null
                && Branche.ClasseEvolutionId != ClasseEvolutionId)
                Branche = null;
        }

        /// <summary>
        /// Choisit (ou change à la forge) la branche. Refus motivés,
        /// rien ne casse : niveau, déblocage, mauvaise classe, or.
        /// </summary>
        public bool Choisir(string brancheId, int niveau,
            bool deblocageSpecialisation, bool aLaForge, int orDisponible,
            out int orDepense, out string raison)
        {
            orDepense = 0;
            raison = "";
            var branche = CatalogueEffetsSpecialisationT4.ParId(brancheId);
            if (branche == null)
            {
                raison = "Branche inconnue.";
                PublierRefus(niveau, raison);
                return false;
            }
            if (string.IsNullOrEmpty(ClasseEvolutionId))
            {
                raison = "Choisis d'abord ton évolution (niveau 10).";
                PublierRefus(niveau, raison);
                return false;
            }
            if (branche.ClasseEvolutionId != ClasseEvolutionId)
            {
                raison = "Cette branche n'est pas celle de ta classe.";
                PublierRefus(niveau, raison);
                return false;
            }
            if (niveau < CatalogueEffetsSpecialisationT4.NiveauSpecialisation)
            {
                raison = "Spécialisation au niveau "
                    + CatalogueEffetsSpecialisationT4.NiveauSpecialisation + ".";
                PublierRefus(niveau, raison);
                return false;
            }
            if (!deblocageSpecialisation)
            {
                raison = "Vaincs d'abord le boss du 30e étage des Mines.";
                PublierRefus(niveau, raison);
                return false;
            }
            bool premiere = Branche == null;
            if (!premiere && Branche.Id == branche.Id)
            {
                raison = "C'est déjà ta branche.";
                return false;
            }
            if (!premiere)
            {
                if (!aLaForge)
                {
                    raison = "Changer de branche se fait à la forge d'un village.";
                    PublierRefus(niveau, raison);
                    return false;
                }
                if (orDisponible
                    < CatalogueEffetsSpecialisationT4.CoutChangementForgeOr)
                {
                    raison = "Il faut "
                        + CatalogueEffetsSpecialisationT4.CoutChangementForgeOr
                        + " or pour changer de branche.";
                    PublierRefus(niveau, raison);
                    return false;
                }
                orDepense = CatalogueEffetsSpecialisationT4.CoutChangementForgeOr;
            }
            Branche = branche;
            EvenementsCombatT4.PublierSpecialisation(new ChoixSpecialisationT4
            {
                ClasseEvolutionId = ClasseEvolutionId,
                BrancheId = branche.Id, NomBranche = branche.Nom,
                Niveau = niveau, Debloque = true,
                PremiereFois = premiere, Raison = "",
            });
            return true;
        }

        void PublierRefus(int niveau, string raison)
        {
            EvenementsCombatT4.PublierSpecialisation(new ChoixSpecialisationT4
            {
                ClasseEvolutionId = ClasseEvolutionId,
                BrancheId = BrancheId,
                NomBranche = Branche != null ? Branche.Nom : "",
                Niveau = niveau, Debloque = false,
                PremiereFois = false, Raison = raison,
            });
        }

        /// <summary>Réinjection sauvegarde (branche déjà choisie).</summary>
        public void Restaurer(string classeEvolutionId, string brancheId)
        {
            DefinirClasseEvolution(classeEvolutionId);
            var branche = CatalogueEffetsSpecialisationT4.ParId(brancheId);
            Branche = branche != null
                && branche.ClasseEvolutionId == ClasseEvolutionId
                ? branche : null;
        }

        // --- Hooks chiffres pour l'intégration (T2/T3 inchangés) ---

        /// <summary>
        /// Multiplicateur de dégâts d'un sort : passif de branche
        /// (général + zone/cible selon le placement Dave du catalogue)
        /// et affinité d'accordage (+10 % si l'élément du coup est
        /// l'affinité de la branche : l'accordage assorti paie).
        /// </summary>
        public float MultiplicateurDegats(string placement,
            string elementCoup)
        {
            if (Branche == null) return 1f;
            float mult = Branche.MultDegats;
            if (placement == "zone") mult *= Branche.MultDegatsZone;
            else if (placement == "target") mult *= Branche.MultDegatsCible;
            if (!string.IsNullOrEmpty(elementCoup)
                && elementCoup == Branche.ElementAffinite)
                mult *= CatalogueEffetsSpecialisationT4.BonusAffiniteAccordage;
            return mult;
        }

        public int AppliquerDegats(int degatsBase, string placement,
            string elementCoup) =>
            Mathf.Max(1, Mathf.RoundToInt(degatsBase
                * MultiplicateurDegats(placement, elementCoup)));

        public int AppliquerSoin(int soinBase) =>
            Branche == null ? soinBase
            : Mathf.Max(1, Mathf.RoundToInt(soinBase * Branche.MultSoin));

        public int AppliquerDegatsRecus(int degatsBase) =>
            Branche == null ? degatsBase
            : Mathf.Max(1, Mathf.RoundToInt(degatsBase
                * (1f - Branche.ReductionRecus)));

        public float MultiplicateurRecharge(bool ultime) =>
            Branche == null ? 1f
            : ultime ? Branche.MultRechargeUltime : Branche.MultRecharge;

        public float MultiplicateurRayonZone() =>
            Branche == null ? 1f : Branche.MultRayonZone;
    }
}
