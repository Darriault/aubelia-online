// Contrats d'intégration T1 (ville -> Abords, niveaux 1-10) — lot
// Quêtes+Interface+Sauvegarde, 2026-12-15.
// But : les lots Monde / Combat / Personnage se branchent ICI, sans que ce
// lot dépende de leurs types (et sans qu'ils dépendent des nôtres au-delà de
// ce fichier). Aucun design par code : ce fichier ne contient que des
// identifiants stables, des événements et des interfaces.
using System;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T1Quetes
{
    /// <summary>Type d'objectif T1. Mapping depuis la trame existante
    /// (QuestObjectiveType) : Combat->Tuer, Objet->Collecter,
    /// Personnage->Parler, Choix->Choisir. Atteindre est l'adaptation T1
    /// (entrée dans une zone, ex. les Abords sud en q04).</summary>
    public enum TypeObjectifT1 { Tuer, Collecter, Parler, Atteindre, Choisir }

    /// <summary>Un objectif effectif affiché au HUD/journal.</summary>
    public sealed class ObjectifT1
    {
        public TypeObjectifT1 Type;
        public string CibleId;   // id stable rapporté par le gameplay
        public string Libelle;   // libellé HUD court (données trame)
        public int Quantite = 1;
        public ObjectifT1(TypeObjectifT1 type, string cibleId, string libelle, int quantite)
        { Type = type; CibleId = cibleId; Libelle = libelle; Quantite = Math.Max(1, quantite); }
    }

    /// <summary>Donneur de quête : identifiant stable pour le lot Monde
    /// (PNJ ou interactable à placer), nom d'affichage, zone où il se tient.
    /// Le donneur de la quête suivante se tient là où la précédente
    /// finit (lieuDepart == lieuFin précédent) ; la remise se fait
    /// chez le donneur de la quête elle-même (Dave, 2026-12-19).</summary>
    public sealed class DonneurT1
    {
        public string PnjId;     // ex. "pnj_aubergiste"
        public string Nom;       // ex. "L'aubergiste"
        public string ZoneId;    // ex. "zone_auberge"
        public DonneurT1(string pnjId, string nom, string zoneId)
        { PnjId = pnjId; Nom = nom; ZoneId = zoneId; }
    }

    /// <summary>Registre stable T1 : donneurs, zones, choix. Le lot Monde
    /// place ses PNJ/portes avec CES identifiants ; le lot Combat rapporte
    /// ses monstres/objets avec les cibleId de la trame (quetes.json).</summary>
    public static class RegistreT1
    {
        /// <summary>Zone stable par lieu de la trame (lieuDepart/lieuFin).</summary>
        public static string ZoneId(string lieu) => lieu switch
        {
            "Auberge" => "zone_auberge",
            "Fontaine" => "zone_fontaine",
            "Marché" => "zone_marche",
            "Forge" => "zone_forge",
            "Abords sud" => "zone_abords_sud",
            "Camp des maîtres" => "zone_camp_maitres",
            "Entrée des Mines" => "zone_entree_mines",
            "Pont de la rivière" => "zone_pont_riviere",
            "Stèles des falaises" => "zone_steles_falaises",
            "Lisière de la forêt" => "zone_lisiere_foret",
            "Entrée de la Crypte" => "zone_entree_crypte",
            _ => "zone_" + (lieu ?? "inconnue").ToLowerInvariant().Replace(' ', '_'),
        };

        /// <summary>Donneurs par quête de la trame 1-10. q05 : parler à
        /// n'importe lequel des quatre maîtres démarre la quête (le choix de
        /// classe se fait ensuite dans la fenêtre de choix).</summary>
        public static DonneurT1[] Donneurs(string queteId) => queteId switch
        {
            "q01_ombre_partie" => new[] { new DonneurT1("pnj_aubergiste", "L'aubergiste", "zone_auberge") },
            "q02_objets_deplaces" => new[] { new DonneurT1("pnj_boulangere", "La boulangère", "zone_fontaine") },
            "q03_forgeron_gele" => new[] { new DonneurT1("pnj_bram_forgeron", "Bram, le forgeron", "zone_marche") },
            "q04_pas_sans_pieds" => new[] { new DonneurT1("pnj_bram_forgeron", "Bram, le forgeron", "zone_forge") },
            "q05_quatre_maitres" => new[]
            {
                new DonneurT1("pnj_maitre_ecuyer", "Maître Écuyer", "zone_abords_sud"),
                new DonneurT1("pnj_maitre_chasseur", "Maître Chasseur", "zone_abords_sud"),
                new DonneurT1("pnj_maitre_runiste", "Maître Runiste", "zone_abords_sud"),
                new DonneurT1("pnj_maitre_pelerin", "Maître Pèlerin", "zone_abords_sud"),
            },
            // Bram est au camp (enclume de campagne) : dialogue q06 explicite,
            // « tu n'auras pas à revenir en ville » — remise au camp.
            "q06_fer_qui_chante" => new[] { new DonneurT1("pnj_bram_forgeron", "Bram, le forgeron", "zone_camp_maitres") },
            "q07_riviere_remonte" => new[] { new DonneurT1("pnj_noe", "Noé, l'apprenti", "zone_entree_mines") },
            "q08_quatre_elements" => new[] { new DonneurT1("interactable_stele_brume", "La stèle de Brume", "zone_pont_riviere") },
            "q09_receveur_encaisse" => new[] { new DonneurT1("pnj_collecteur", "Le collecteur", "zone_steles_falaises") },
            "q10_minute_volee" => new[] { new DonneurT1("interactable_ombre_joueur", "Ton ombre", "zone_lisiere_foret") },
            _ => Array.Empty<DonneurT1>(),
        };

        public static bool EstDonneur(string queteId, string pnjId)
        {
            foreach (var d in Donneurs(queteId)) if (d.PnjId == pnjId) return true;
            return false;
        }

        /// <summary>Objectif supplémentaire T1 (adaptation, pas de donnée
        /// dupliquée) : q04 demande d'atteindre les Abords sud — les gobelins
        /// y sont, donc zéro chemin en plus, mais la transition ville->Abords
        /// est prouvée par la quête. Le lot Monde signale ZoneAtteinte.</summary>
        public static ObjectifT1 ObjectifSupplementaire(string queteId) =>
            queteId == "q04_pas_sans_pieds"
                ? new ObjectifT1(TypeObjectifT1.Atteindre, "zone_abords_sud",
                                 "Atteindre les Abords sud", 1)
                : null;

        // ---- Choix structurants (ids du catalogue classes-sorts) ----
        public static readonly string[] ClassesBase =
            { "ecuyer", "chasseur", "runiste", "pelerin" };
        public static readonly string[] Accordages =
            { "braise", "rosee", "brume", "pierre" };
        public static string[] Evolutions(string classeBase) => classeBase switch
        {
            "ecuyer" => new[] { "garde_brume", "lame_cendres" },
            "chasseur" => new[] { "pisteur_sylvestre", "fauconnier_falaises" },
            "runiste" => new[] { "geomancien_profondeurs", "tisseur_echos" },
            "pelerin" => new[] { "veilleur_aube", "passeur_ombres" },
            _ => Array.Empty<string>(),
        };

        /// <summary>Déblocage trame (QuestUnlock) -> id catalogue déblocages.</summary>
        public static string IdDeblocage(Aubelia.Quetes.QuestUnlock u) => u switch
        {
            Aubelia.Quetes.QuestUnlock.Caracteristiques => "caracteristiques",
            Aubelia.Quetes.QuestUnlock.Forge => "forge",
            Aubelia.Quetes.QuestUnlock.Classe => "classe",
            Aubelia.Quetes.QuestUnlock.ForgePlus10 => "ameliorations",
            Aubelia.Quetes.QuestUnlock.Elements => "accordage",
            Aubelia.Quetes.QuestUnlock.Evolution => "evolution",
            Aubelia.Quetes.QuestUnlock.Eprouve => "eprouve",
            Aubelia.Quetes.QuestUnlock.Specialisation => "specialisation",
            Aubelia.Quetes.QuestUnlock.Eveil => "eveil",
            _ => "",
        };
    }

    /// <summary>Octroi des récompenses d'une quête terminée (exp, or, objet,
    /// déblocage). Implémenté par CoordinateurT1 ; la chaîne ne connaît que
    /// cette interface.</summary>
    public interface IRecompensesT1
    {
        void Octroyer(Aubelia.Quetes.QuestData quete);
    }

    /// <summary>Position du joueur fournie par le lot Monde/Personnage.
    /// Sans implémentation, la sauvegarde garde la dernière zone/position
    /// connues du coordinateur (défaut nommé dans la doc).</summary>
    public interface IPositionJoueurT1
    {
        string ZoneId { get; }
        Vector3 Position { get; }
        float RotationY { get; }
        void Teleporter(string zoneId, Vector3 position, float rotationY);
    }

    /// <summary>
    /// Bus d'événements gameplay -> quêtes/interface. POINTS D'INTÉGRATION
    /// (une ligne par système, aucun type du lot Combat/Monde requis) :
    ///   monstre mort        : EvenementsT1.SignalerMonstreMort("slime_ombre", zoneId)
    ///   butin ramassé       : EvenementsT1.SignalerLoot("cuir", 1, zoneId)
    ///                         (item du catalogue -> sac ; cible d'objectif
    ///                          Collecter -> progression ; les deux si les deux)
    ///   objet de quête      : EvenementsT1.SignalerObjetQuete("carnet_noe")
    ///   PNJ rejoint/parlé   : EvenementsT1.SignalerPnj("noe_pont")
    ///   entrée de zone      : EvenementsT1.SignalerZone("zone_abords_sud")
    ///   exp de combat       : EvenementsT1.SignalerExperience(12, "slime_ombre")
    /// Le coordinateur T1 s'abonne ; sans coordinateur en scène, les appels
    /// sont sans effet (pas d'erreur).
    /// </summary>
    public static class EvenementsT1
    {
        public static event Action<string, string> MonstreMort;      // monstreId, zoneId
        public static event Action<string, int, string> LootRamasse; // itemId, qte, zoneId
        public static event Action<string> ObjetQueteRamasse;        // cibleId
        public static event Action<string> PnjRejoint;               // cibleId ou pnjId
        public static event Action<string> ZoneAtteinte;             // zoneId
        public static event Action<int, string> ExperienceGagnee;    // montant, source

        public static void SignalerMonstreMort(string monstreId, string zoneId = "")
            => MonstreMort?.Invoke(monstreId, zoneId ?? "");
        public static void SignalerLoot(string itemId, int quantite = 1, string zoneId = "")
            => LootRamasse?.Invoke(itemId, Math.Max(1, quantite), zoneId ?? "");
        public static void SignalerObjetQuete(string cibleId)
            => ObjetQueteRamasse?.Invoke(cibleId);
        public static void SignalerPnj(string cibleId) => PnjRejoint?.Invoke(cibleId);
        public static void SignalerZone(string zoneId) => ZoneAtteinte?.Invoke(zoneId);
        public static void SignalerExperience(int montant, string source = "")
        { if (montant > 0) ExperienceGagnee?.Invoke(montant, source ?? ""); }
    }
}
