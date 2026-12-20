// Spécialisation T4 — logique pure. Le drapeau "specialisation"
// (niveau 30, boss étage 30 T3) existait sans choix de branche
// (absent côté Godot aussi, PLAN T5 « à concevoir avec Dave ») : ce lot
// livre le CHOIX (données + UI FenetreSpecialisationT4, touche K),
// proposition à valider par Dave en jeu. 2 branches par évolution
// (8 évolutions du catalogue classes-sorts), noms/orientations dérivés
// des accroches existantes, AUCUN sort ni chiffre inventé : les effets
// chiffrés appartiennent au lot classes/combat. Choix réversible à la
// forge d'un village contre or (pas de piège définitif), sauvegardé v4.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T1Quetes;

namespace Aubelia.PortComplet.Gameplay.T4Quetes
{
    public sealed class BrancheSpecialisationT4
    {
        public string Id;            // garde_brume_rempart
        public string EvolutionId;   // garde_brume
        public string EvolutionNom;  // Garde-Brume
        public string Nom;           // Rempart de brume
        public string Orientation;   // défense / contrôle / dégâts / soutien
        public string Description;   // 2 lignes courtes, sans chiffres
    }

    public static class SpecialisationT4
    {
        static BrancheSpecialisationT4 B(string evolution, string evolutionNom,
            string id, string nom, string orientation, string description) =>
            new BrancheSpecialisationT4
            {
                EvolutionId = evolution, EvolutionNom = evolutionNom, Id = id,
                Nom = nom, Orientation = orientation, Description = description,
            };

        /// <summary>16 branches (2 × 8 évolutions), proposition T4.</summary>
        public static readonly BrancheSpecialisationT4[] Branches =
        {
            B("garde_brume","Garde-Brume","garde_brume_rempart","Rempart de brume",
              "défense","Le protecteur qui devient le terrain, jusqu'au bout : tenir la ligne, encaisser pour les autres."),
            B("garde_brume","Garde-Brume","garde_brume_veille","Veille des seuils",
              "contrôle","Garder les passages : brume qui ralentit, seuils qu'on ne franchit pas sans permission."),
            B("lame_cendres","Lame des Cendres","lame_cendres_duel","Duel de braise",
              "dégâts","Le duelliste qui laisse des braises derrière lui : un adversaire, une lame, pas de témoin."),
            B("lame_cendres","Lame des Cendres","lame_cendres_trainee","Traînée de cendres",
              "dégâts de zone","Des braises partout où tu passes : le sol brûle encore après ton départ."),
            B("pisteur_sylvestre","Pisteur Sylvestre","pisteur_pieges","Maître des collets",
              "contrôle","Nature, pièges, contrôle du terrain : la forêt se referme sur tes proies."),
            B("pisteur_sylvestre","Pisteur Sylvestre","pisteur_traque","Traque sans relâche",
              "dégâts","Une proie marquée ne s'échappe pas : piste, patience, flèche finale."),
            B("fauconnier_falaises","Fauconnier des Falaises","fauconnier_plongeon","Plongeon du faucon",
              "mobilité","Hauteur, faucon, mobilité verticale : frapper d'en haut, repartir avant la réponse."),
            B("fauconnier_falaises","Fauconnier des Falaises","fauconnier_oeil","Œil des falaises",
              "soutien","Voir plus loin que tout le monde : marquer les faiblesses pour tout le groupe."),
            B("geomancien_profondeurs","Géomancien des Profondeurs","geomancien_piliers","Piliers des profondeurs",
              "contrôle","Terre, pierre, grottes, contrôle de salle : la pièce obéit à ta géométrie."),
            B("geomancien_profondeurs","Géomancien des Profondeurs","geomancien_seisme","Séisme contenu",
              "dégâts de zone","La montagne répond quand tu frappes le sol. Fort, mais seulement où tu le décides."),
            B("tisseur_echos","Tisseur d'Échos","tisseur_repetition","Écho fidèle",
              "dégâts","Répétition, vortex, sorts qui reviennent : chaque incantation compte double."),
            B("tisseur_echos","Tisseur d'Échos","tisseur_vortex","Vortex d'échos",
              "contrôle","Les échos tournent et ramènent tout au centre : personne ne sort du cercle."),
            B("veilleur_aube","Veilleur d'Aube","veilleur_aube_partagee","Aube partagée",
              "soutien","Soutien lumineux : l'aube se lève pour tout le groupe, pas seulement pour toi."),
            B("veilleur_aube","Veilleur d'Aube","veilleur_croix","Croix de lumière",
              "dégâts","Anti-ombre et mort-vivant : la lumière qui soigne les tiens brûle les autres."),
            B("passeur_ombres","Passeur d'Ombres","passeur_passages","Passages d'ombre",
              "mobilité","Mobilité, malédictions, passages : entrer et sortir là où il n'y a pas de porte."),
            B("passeur_ombres","Passeur d'Ombres","passeur_malediction","Malédiction du passeur",
              "dégâts","Ceux que tu marques paient le passage, un peu plus à chaque pas."),
        };

        public static BrancheSpecialisationT4 ParId(string id)
        {
            foreach (var b in Branches) if (b.Id == id) return b;
            return null;
        }

        public static List<BrancheSpecialisationT4> PourEvolution(string evolutionId)
        {
            var liste = new List<BrancheSpecialisationT4>();
            foreach (var b in Branches)
                if (b.EvolutionId == evolutionId) liste.Add(b);
            return liste;
        }

        /// <summary>Prix de changement de branche à la forge (premier
        /// choix gratuit). Aligné sur les revenus Acte II, pas punitif.</summary>
        public const int PrixChangement = 1500;

        /// <summary>État du choix pour un joueur : raisons d'indisponibilité
        /// explicites (jamais de bouton mort sans explication).</summary>
        public static List<string> RaisonsIndisponible(EtatJoueurT1 joueur)
        {
            var raisons = new List<string>();
            if (joueur == null) { raisons.Add("aucun personnage chargé"); return raisons; }
            if (!joueur.ADeblocage("specialisation"))
                raisons.Add("spécialisation verrouillée : vaincs le Gardien " +
                            "de l'étage 30 des Mines (niveau 30)");
            if (string.IsNullOrEmpty(joueur.EvolutionId))
                raisons.Add("évolution de classe requise (niveau 10) : " +
                            "la branche prolonge ton évolution");
            else if (PourEvolution(joueur.EvolutionId).Count == 0)
                raisons.Add("aucune branche pour l'évolution " +
                            joueur.EvolutionId + " (lot classes à compléter)");
            return raisons;
        }

        public static bool PeutChoisir(EtatJoueurT1 joueur) =>
            RaisonsIndisponible(joueur).Count == 0;
    }

    /// <summary>Choix courant du personnage (sauvegardé v4).</summary>
    public sealed class EtatSpecialisationT4
    {
        public string BrancheId = "";
        public int Changements;

        public BrancheSpecialisationT4 Branche =>
            SpecialisationT4.ParId(BrancheId);

        /// <summary>Choisit/change de branche. Premier choix gratuit,
        /// changement payant à la forge (or vérifié avant, jamais
        /// d'or négatif). Retourne le message joueur.</summary>
        public string Choisir(EtatJoueurT1 joueur, string brancheId)
        {
            var branche = SpecialisationT4.ParId(brancheId);
            if (branche == null) return "Branche inconnue.";
            var raisons = SpecialisationT4.RaisonsIndisponible(joueur);
            if (raisons.Count > 0)
                return "Spécialisation indisponible : "
                       + string.Join(" ; ", raisons) + ".";
            if (branche.EvolutionId != joueur.EvolutionId)
                return branche.Nom + " prolonge " + branche.EvolutionNom
                       + ", pas ton évolution actuelle.";
            if (BrancheId == brancheId)
                return "Tu suis déjà la voie " + branche.Nom + ".";
            bool changement = BrancheId.Length > 0;
            if (changement && !joueur.Inventaire.DepenserOr(
                    SpecialisationT4.PrixChangement))
                return "Changer de branche coûte "
                       + SpecialisationT4.PrixChangement + " or (tu en as "
                       + joueur.Inventaire.Or + ").";
            BrancheId = brancheId;
            if (changement) Changements++;
            joueur.AppliquerDeblocage("specialisation_choisie");
            joueur.NotifierChange();
            return (changement ? "Voie changée : " : "Spécialisation : ")
                   + branche.Nom + " (" + branche.Orientation + ").";
        }
    }
}
