// Aubelia Online — T5 Intégration, scène d'accueil du jeu complet
// (2026-12-15, local). Flux validé par Dave : cinématique
// d'ouverture (assets existants, bande-son réelle) → fondu enchaîné
// doux → menu « ENTRER DANS LE JEU » → sélection simpliste noir/or
// éclaircie → ville (T1VilleAbords). Branche les hooks de
// CinematiqueOuvertureT5 (lot quêtes/interface) sur la sauvegarde
// réelle : résumé d'emplacement, création cheveux seulement sur
// modèle fixe (CoordinateurT1.NouveauPersonnage), suppression
// confirmée des fichiers v1-v5 + sidecar d'intégration (jamais la
// sauvegarde Godot). L'emplacement choisi est persisté
// (PlayerPrefs) et relu par le pont T5 en ville. Préréglages
// graphiques appliqués avant la première scène ; fenêtre
// Paramètres/Crédits (P) accessible dès l'accueil.
// Unity absent de la VM : aucun Play prétendu.
using System.IO;
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Monde.T5;
using Aubelia.UI.T5;

namespace Aubelia.PortComplet.IntegrationT5
{
    public sealed class AccueilT5 : MonoBehaviour
    {
        public const string CleEmplacement =
            EmplacementsAubelia.ClePlayerPrefs;
        public const string SceneVille = "T1VilleAbords";

        CoordinateurT1 _coord;

        void Awake()
        {
            PrereglagesGraphiquesT5.AppliquerSauvegarde();
            _coord = gameObject.AddComponent<CoordinateurT1>();
            _coord.Initialiser();

            var cinematique =
                gameObject.AddComponent<CinematiqueOuvertureT5>();
            cinematique.sceneMonde = SceneVille;
            cinematique.EmplacementChoisi = Mathf.Clamp(
                PlayerPrefs.GetInt(CleEmplacement, 1), 1, 3);
            cinematique.ResumeEmplacement = Resume;
            // Aperçu 3D réel (lecture pure, jamais d'écriture).
            cinematique.PersonnageEmplacement =
                e => _coord.Sauvegarde.ChargerPersonnage(e, out _);
            cinematique.NomClasse =
                id => _coord.Catalogue.Classe(id)?.nom ?? id;
            cinematique.EmplacementOccupe =
                e => _coord.Sauvegarde.Existe(e);
            cinematique.EmplacementPretAEntrer =
                e => _coord.Sauvegarde.ChargerPersonnage(e, out _) != null;
            cinematique.SupprimerEmplacement = Supprimer;
            cinematique.CreerPersonnage = Creer;
            gameObject.AddComponent<FenetreParametresCreditsT5>();
        }

        // Lecture PURE (P0) : résumer les emplacements 1/2/3 ne doit
        // plus écraser l'emplacement choisi dans PlayerPrefs. Le
        // choix est persisté par la sélection (clic/entrée/création).
        string Resume(int emplacement) =>
            _coord.Sauvegarde.Resume(emplacement);

        string Creer(int emplacement, string nom, string apparence,
                     string cheveux)
        {
            // Modèle fixe, cheveux seulement (méthode Dave) : le
            // coordinateur T1 crée et sauve le personnage niveau 1.
            if (!EmplacementsAubelia.Valide(emplacement))
                return "Emplacement invalide (1 à 3) : rien créé.";
            bool ok = _coord.NouveauPersonnage(emplacement, nom,
                                               apparence, cheveux);
            if (!ok)
                return "Création refusée : " + Resume(emplacement)
                       + " — rien n'a été écrasé.";
            PlayerPrefs.SetInt(CleEmplacement, emplacement);
            PlayerPrefs.Save();
            // Naissance en ville (Dave, 2026-12-17) : le nouveau
            // personnage est sauvé au spawn_joueur de la place,
            // l'entrée charge T1VilleAbords (SceneVille).
            return "Personnage créé : " + nom
                   + ". Il naît sur la place de la ville, "
                   + "face à la fontaine. Entre dans le monde !";
        }

        string Supprimer(int emplacement)
        {
            // Suppression explicite, confirmée en deux temps côté
            // sélection (P0 D-01) : fichiers Unity de l'emplacement
            // seulement, .bak/.tmp et flags T2 inclus.
            if (!EmplacementsAubelia.Valide(emplacement))
                return "Emplacement invalide (1 à 3) : rien supprimé.";
            string dossier = Path.Combine(
                Application.persistentDataPath, "AubeliaUnity",
                "Sauvegardes");
            if (dossier.IndexOf("MMORPG_2D_Pixel",
                                System.StringComparison.OrdinalIgnoreCase)
                >= 0)
                return "Refus : ce chemin vise le projet Godot.";
            int supprimes = 0;
            foreach (string suffixe in new[]
                     { "", "-t2", "-t2-flags", "-t3", "-t4", "-t5",
                       "-t5-integration" })
            {
                string chemin = Path.Combine(dossier,
                    "aubelia-unity-personnage-" + emplacement
                    + suffixe + ".json");
                foreach (string f in new[] { chemin, chemin + ".bak",
                                             chemin + ".tmp" })
                    if (File.Exists(f)) { File.Delete(f); supprimes++; }
            }
            if (supprimes > 0) _coord.SignalerSuppression(emplacement);
            return supprimes > 0
                ? "Personnage de l'emplacement " + emplacement
                  + " supprimé (" + supprimes + " fichier(s))."
                : "Emplacement déjà vide : rien à supprimer.";
        }
    }
}
