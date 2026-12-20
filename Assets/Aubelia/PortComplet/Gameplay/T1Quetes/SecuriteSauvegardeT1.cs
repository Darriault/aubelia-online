// Sécurité sauvegarde P0 (2026-12-16) — logique PURE, sans UnityEngine :
// testable hors moteur (Tools/tests-securite-sauvegarde/). Trois verrous :
//   1. VerrouSauvegardePersonnage : on ne sauve QUE le personnage
//      effectivement chargé (ou nouvellement créé) sur SON emplacement.
//      État par défaut (« Voyageur »), emplacement vide, chargement
//      refusé/illisible ou identité divergente = sauvegarde et autosave
//      bloquées, fichier d'origine intact.
//   2. VerrouExtensionSauvegarde : un sidecar T2-T5 existant ne peut
//      être réécrit que s'il a été chargé pour ce personnage ; absent,
//      sa première pose (migration douce) reste permise.
//   3. ConfirmationSuppressionPersonnage : suppression en deux temps,
//      même emplacement, délai court, désarmable à tout changement.
using System;

namespace Aubelia.PortComplet.Gameplay.T1Quetes
{
    public static class EmplacementsAubelia
    {
        public const int Min = 1;
        public const int Max = 3;
        /// <summary>Clé PlayerPrefs de l'emplacement choisi à la
        /// sélection. Source unique : AccueilT5, AssembleurT1,
        /// CinematiqueOuvertureT5 et PontEvenementsT5 la lisent ici
        /// (ou via AccueilT5.CleEmplacement, qui pointe ici).</summary>
        public const string ClePlayerPrefs = "Aubelia.EmplacementChoisi";

        public static bool Valide(int emplacement) =>
            emplacement >= Min && emplacement <= Max;

        public static int Borner(int emplacement) =>
            Math.Max(Min, Math.Min(Max, emplacement));
    }

    public enum EtatPersonnageCharge
    {
        /// <summary>Aucun personnage chargé (démarrage, emplacement
        /// vide, après suppression) : sauvegarde interdite.</summary>
        Aucun,
        /// <summary>Chargé depuis son fichier : sauvegarde permise.</summary>
        Charge,
        /// <summary>Nouvellement créé explicitement : sauvegarde
        /// permise sur son emplacement, sous son nom.</summary>
        Nouveau,
        /// <summary>Chargement refusé (illisible, version future,
        /// incohérence) : sauvegarde interdite jusqu'à un chargement
        /// ou une création réussis.</summary>
        Refuse,
    }

    public sealed class VerrouSauvegardePersonnage
    {
        public EtatPersonnageCharge Etat { get; private set; } =
            EtatPersonnageCharge.Aucun;
        /// <summary>Emplacement du personnage chargé/créé, ou dernier
        /// emplacement tenté si refusé/vide. -1 = aucun.</summary>
        public int Emplacement { get; private set; } = -1;
        public string Nom { get; private set; } = "";
        public string RaisonRefus { get; private set; } = "";
        /// <summary>Dernière raison de blocage d'une sauvegarde
        /// (pour le toast F5/autosave, jamais silencieux).</summary>
        public string DerniereRaisonBlocage { get; private set; } = "";

        public bool SauvegardeAutorisee =>
            Etat == EtatPersonnageCharge.Charge
            || Etat == EtatPersonnageCharge.Nouveau;

        public void MarquerCharge(int emplacement, string nom)
        {
            Etat = EtatPersonnageCharge.Charge;
            Emplacement = emplacement;
            Nom = nom ?? "";
            RaisonRefus = "";
            DerniereRaisonBlocage = "";
        }

        public void MarquerNouveau(int emplacement, string nom)
        {
            Etat = EtatPersonnageCharge.Nouveau;
            Emplacement = emplacement;
            Nom = nom ?? "";
            RaisonRefus = "";
            DerniereRaisonBlocage = "";
        }

        /// <summary>Chargement refusé : verrouille TOUTE sauvegarde,
        /// même si un autre personnage était chargé avant (l'état en
        /// mémoire ne correspond plus à l'emplacement visé).</summary>
        public void MarquerRefus(int emplacement, string raison)
        {
            Etat = EtatPersonnageCharge.Refuse;
            Emplacement = emplacement;
            Nom = "";
            RaisonRefus = string.IsNullOrEmpty(raison)
                ? "Chargement refusé." : raison;
        }

        /// <summary>Emplacement vide constaté : aucun personnage à
        /// sauver, et surtout aucun « Voyageur » créé en silence.</summary>
        public void MarquerAucun(int emplacement, string raison)
        {
            Etat = EtatPersonnageCharge.Aucun;
            Emplacement = emplacement;
            Nom = "";
            RaisonRefus = string.IsNullOrEmpty(raison)
                ? "Aucun personnage chargé." : raison;
        }

        /// <summary>Après suppression confirmée de l'emplacement :
        /// l'état en mémoire ne doit plus jamais y réécrire.</summary>
        public void SignalerSuppression(int emplacement)
        {
            if (Emplacement == emplacement || !SauvegardeAutorisee)
                MarquerAucun(emplacement,
                    "Personnage supprimé : rien à sauvegarder.");
        }

        public bool PeutSauver(int emplacement, string nom,
                               bool nouveauPersonnage, out string raison)
        {
            raison = "";
            if (!EmplacementsAubelia.Valide(emplacement))
                raison = "Sauvegarde bloquée : emplacement "
                         + emplacement + " invalide (1 à 3).";
            else if (Etat == EtatPersonnageCharge.Aucun)
                raison = "Sauvegarde bloquée : aucun personnage chargé "
                         + "(emplacement " + Emplacement + " vide). "
                         + "Crée ou choisis un personnage à la sélection.";
            else if (Etat == EtatPersonnageCharge.Refuse)
                raison = "Sauvegarde bloquée : " + RaisonRefus
                         + " Fichier d'origine intact, rien n'a été écrasé.";
            else if (emplacement != Emplacement)
                raison = "Sauvegarde bloquée : personnage chargé sur "
                         + "l'emplacement " + Emplacement
                         + ", sauvegarde visée sur l'emplacement "
                         + emplacement + ".";
            else if (!string.Equals(nom ?? "", Nom,
                                    StringComparison.Ordinal))
                raison = "Sauvegarde bloquée : identité incohérente (« "
                         + (nom ?? "") + " » en mémoire, « " + Nom
                         + " » chargé sur l'emplacement " + Emplacement
                         + "). Rien n'a été écrasé.";
            else if (nouveauPersonnage
                     && Etat != EtatPersonnageCharge.Nouveau)
                raison = "Sauvegarde bloquée : création non déclarée "
                         + "pour l'emplacement " + emplacement + ".";
            if (raison.Length > 0)
            {
                DerniereRaisonBlocage = raison;
                return false;
            }
            DerniereRaisonBlocage = "";
            return true;
        }
    }

    public enum EtatExtensionChargee { NonChargee, Chargee, Refusee }

    /// <summary>Verrou d'un sidecar d'extension (T2-T5) : l'état par
    /// défaut d'une chaîne jamais chargée ne doit pas écraser le
    /// sidecar réel du personnage.</summary>
    public sealed class VerrouExtensionSauvegarde
    {
        readonly string _libelle;
        public EtatExtensionChargee Etat { get; private set; } =
            EtatExtensionChargee.NonChargee;
        public int Emplacement { get; private set; } = -1;
        public string Nom { get; private set; } = "";
        public string RaisonRefus { get; private set; } = "";

        public VerrouExtensionSauvegarde(string libelle) =>
            _libelle = string.IsNullOrEmpty(libelle) ? "extension" : libelle;

        public void MarquerChargee(int emplacement, string nom)
        {
            Etat = EtatExtensionChargee.Chargee;
            Emplacement = emplacement;
            Nom = nom ?? "";
            RaisonRefus = "";
        }

        public void MarquerRefusee(int emplacement, string raison)
        {
            Etat = EtatExtensionChargee.Refusee;
            Emplacement = emplacement;
            Nom = "";
            RaisonRefus = string.IsNullOrEmpty(raison)
                ? "Extension refusée." : raison;
        }

        /// <param name="extensionExiste">Un sidecar (ou son .bak)
        /// existe déjà sur cet emplacement.</param>
        public bool PeutSauver(int emplacement, string nom,
                               bool extensionExiste, out string raison)
        {
            raison = "";
            if (!EmplacementsAubelia.Valide(emplacement))
                raison = "Sauvegarde " + _libelle
                         + " bloquée : emplacement invalide.";
            else if (Etat == EtatExtensionChargee.Refusee)
                raison = "Sauvegarde " + _libelle + " bloquée : "
                         + RaisonRefus + " Sidecar d'origine intact.";
            else if (Etat == EtatExtensionChargee.Chargee
                     && (emplacement != Emplacement
                         || !string.Equals(nom ?? "", Nom,
                                           StringComparison.Ordinal)))
                raison = "Sauvegarde " + _libelle
                         + " bloquée : extension chargée pour « " + Nom
                         + " » (emplacement " + Emplacement
                         + "), état actuel « " + (nom ?? "")
                         + " » (emplacement " + emplacement + ").";
            else if (Etat == EtatExtensionChargee.NonChargee
                     && extensionExiste)
                raison = "Sauvegarde " + _libelle
                         + " bloquée : sidecar existant pas encore "
                         + "chargé, l'état par défaut ne l'écrasera pas.";
            // NonChargee + aucun sidecar = première pose / migration
            // douce depuis la version précédente : permise.
            return raison.Length == 0;
        }
    }

    /// <summary>Suppression en deux temps : armer sur un emplacement,
    /// confirmer sur le MÊME emplacement dans le délai. Tout
    /// changement d'emplacement/écran désarme (Desarmer).</summary>
    public sealed class ConfirmationSuppressionPersonnage
    {
        public const float DelaiSecondes = 15f;
        public bool Armee { get; private set; }
        public int EmplacementArme { get; private set; } = -1;
        float _expireA;

        public void Armer(int emplacement, float maintenantSecondes)
        {
            Armee = EmplacementsAubelia.Valide(emplacement);
            EmplacementArme = Armee ? emplacement : -1;
            _expireA = maintenantSecondes + DelaiSecondes;
        }

        public void Desarmer()
        {
            Armee = false;
            EmplacementArme = -1;
        }

        /// <summary>Vrai seulement si armée pour cet emplacement et
        /// dans le délai. Consomme l'armement dans tous les cas où
        /// l'emplacement correspond (jamais deux suppressions pour
        /// un seul armement).</summary>
        public bool Confirmer(int emplacement, float maintenantSecondes)
        {
            if (!Armee) return false;
            if (maintenantSecondes > _expireA) { Desarmer(); return false; }
            if (emplacement != EmplacementArme) { Desarmer(); return false; }
            Desarmer();
            return true;
        }

        /// <summary>À appeler chaque frame sur l'écran de sélection :
        /// vrai si l'armement vient d'expirer (rafraîchir le bouton).</summary>
        public bool ExpirerSiDelaiDepasse(float maintenantSecondes)
        {
            if (!Armee || maintenantSecondes <= _expireA) return false;
            Desarmer();
            return true;
        }
    }
}
