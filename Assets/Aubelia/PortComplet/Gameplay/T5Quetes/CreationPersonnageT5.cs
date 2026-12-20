// Création / personnalisation T5 — méthode de Dave (2026-12-11) :
// modèle PNJ fixe, cheveux seulement. La tête, le visage et le corps
// ne sont JAMAIS régénérés ni modifiés : base fixe héros/héroïne
// (modèles 3D existants, ancre aubergiste), seules les couches de
// cheveux changent. Catalogue limité aux assets RÉELS présents dans
// le projet (aucun design par code, aucune coiffure inventée) :
//   héros   : Cheveux.obj + Barbe.obj (Modeles/heros/)
//   héroïne : Cheveux.obj + Tresse.obj (Modeles/heroine/)
//   couleurs: textures cheveux_brun.png / cheveux_noir.png existantes
// L'id choisi va dans EtatJoueurT1.Cheveux (déjà sauvegardé en v1,
// miroir en v5). Le lot Personnage branche AppliquerCheveux pour
// échanger uniquement le maillage/texture de cheveux sur le modèle
// fixe ; l'aperçu 3D appartient à ce lot (hook ApercuDemande).
using System;
using System.Collections.Generic;

namespace Aubelia.PortComplet.Gameplay.T5Quetes
{
    public sealed class CoiffureT5
    {
        public string Id;          // stocké dans EtatJoueurT1.Cheveux
        public string Libelle;
        public string Apparence;   // heros | heroine (modèle fixe)
        public string Maillage;    // asset réel existant
        public string Texture;     // asset réel existant
        public CoiffureT5(string id, string libelle, string apparence,
                          string maillage, string texture)
        {
            Id = id; Libelle = libelle; Apparence = apparence;
            Maillage = maillage; Texture = texture;
        }
    }

    public static class CreationPersonnageT5
    {
        public const string ApparenceHeros = "heros";
        public const string ApparenceHeroine = "heroine";

        /// <summary>Coiffures réelles seulement. « defaut » (valeur
        /// historique T1) = cheveux du modèle fixe, texture d'origine.</summary>
        public static readonly CoiffureT5[] Coiffures =
        {
            new CoiffureT5("defaut", "Cheveux du modèle (brun)",
                ApparenceHeros,
                "Personnage3D/Modeles/heros/Cheveux.obj",
                "Personnage3D/Textures/cheveux_brun.png"),
            new CoiffureT5("heros_noir", "Cheveux du modèle (noir)",
                ApparenceHeros,
                "Personnage3D/Modeles/heros/Cheveux.obj",
                "Personnage3D/Textures/cheveux_noir.png"),
            new CoiffureT5("heros_barbe_brun", "Cheveux + barbe (brun)",
                ApparenceHeros,
                "Personnage3D/Modeles/heros/Barbe.obj",
                "Personnage3D/Textures/cheveux_brun.png"),
            new CoiffureT5("heros_barbe_noir", "Cheveux + barbe (noir)",
                ApparenceHeros,
                "Personnage3D/Modeles/heros/Barbe.obj",
                "Personnage3D/Textures/cheveux_noir.png"),
            new CoiffureT5("defaut", "Cheveux du modèle (brun)",
                ApparenceHeroine,
                "Personnage3D/Modeles/heroine/Cheveux.obj",
                "Personnage3D/Textures/cheveux_brun.png"),
            new CoiffureT5("heroine_noir", "Cheveux du modèle (noir)",
                ApparenceHeroine,
                "Personnage3D/Modeles/heroine/Cheveux.obj",
                "Personnage3D/Textures/cheveux_noir.png"),
            new CoiffureT5("heroine_tresse_brun", "Cheveux + tresse (brun)",
                ApparenceHeroine,
                "Personnage3D/Modeles/heroine/Tresse.obj",
                "Personnage3D/Textures/cheveux_brun.png"),
            new CoiffureT5("heroine_tresse_noir", "Cheveux + tresse (noir)",
                ApparenceHeroine,
                "Personnage3D/Modeles/heroine/Tresse.obj",
                "Personnage3D/Textures/cheveux_noir.png"),
        };

        /// <summary>Hook lot Personnage : appliquer cette coiffure sur le
        /// modèle fixe (maillage + texture de cheveux seulement, tête/
        /// visage/corps intouchés). Émis à la création, au chargement
        /// et à chaque changement dans l'écran de création.</summary>
        public static event Action<string, CoiffureT5> AppliquerCheveux;

        /// <summary>Hook aperçu : l'écran de création demande l'aperçu
        /// 3D du modèle fixe avec cette coiffure (lot Personnage).</summary>
        public static event Action<string, CoiffureT5> ApercuDemande;

        public static List<CoiffureT5> CoiffuresPour(string apparence)
        {
            var liste = new List<CoiffureT5>();
            foreach (var c in Coiffures)
                if (c.Apparence == apparence) liste.Add(c);
            return liste;
        }

        /// <summary>Coiffure valide pour l'apparence, repli « defaut »
        /// du même modèle si l'id est inconnu ou d'un autre modèle
        /// (jamais appliqué en silence : le repli est le modèle fixe).</summary>
        public static CoiffureT5 Valider(string apparence, string cheveuxId)
        {
            foreach (var c in Coiffures)
                if (c.Apparence == apparence && c.Id == cheveuxId) return c;
            foreach (var c in Coiffures)
                if (c.Apparence == apparence && c.Id == "defaut") return c;
            return Coiffures[0];
        }

        public static bool ApparenceValide(string apparence) =>
            apparence == ApparenceHeros || apparence == ApparenceHeroine;

        /// <summary>Nom de personnage : 2-16 caractères, lettres/chiffres/
        /// espace/tiret/apostrophe. Message d'erreur ou "" si valide.</summary>
        public static string ValiderNom(string nom)
        {
            string n = (nom ?? "").Trim();
            if (n.Length < 2) return "Nom trop court (2 caractères minimum).";
            if (n.Length > 16) return "Nom trop long (16 caractères maximum).";
            foreach (char c in n)
                if (!char.IsLetterOrDigit(c) && c != ' ' && c != '-'
                    && c != '\'')
                    return "Caractère refusé dans le nom : « " + c + " ».";
            return "";
        }

        /// <summary>Émet les hooks (aperçu + application) pour un choix
        /// validé. Retourne la coiffure réellement retenue.</summary>
        public static CoiffureT5 Choisir(string apparence, string cheveuxId,
                                         bool apercuSeulement = false)
        {
            var coiffure = Valider(apparence, cheveuxId);
            ApercuDemande?.Invoke(apparence, coiffure);
            if (!apercuSeulement)
                AppliquerCheveux?.Invoke(apparence, coiffure);
            return coiffure;
        }
    }
}
