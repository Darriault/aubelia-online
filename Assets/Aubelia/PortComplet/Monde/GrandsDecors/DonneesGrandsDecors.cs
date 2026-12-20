// Aubelia Online — Grands décors et verticalité d'exploration
// (2026-12-16, préparé LOCALEMENT : aucun transfert, aucun PC).
//
// Demande de Dave : « super beaux gros décors autour des maps :
// rochers, exploration, hauteur, falaises, descentes, montagnes,
// tout possible », puis référence Farever MMORPG citée pour la
// hauteur bas/haut, la verticalité, l'exploration et les décors.
// Exemple visuel ajouté par Dave (2026-12-16) : pics gris élancés
// en plusieurs plans, falaises étagées, corniches et terrasses
// herbeuses vertes, arbres d'accent et ciel bleu lumineux à gros
// nuages. Principes seulement : aucune copie de carte/asset.
// Inspiration de PRINCIPES seulement, aucune copie (ni carte, ni
// nom, ni asset, ni disposition) : chaque carte extérieure gagne
// trois niveaux lisibles en caméra basse —
//   bas   : le sol de jeu existant, centres de combat et chemins
//           intacts (règle RO3), place de ville presque sans
//           végétation préservée (aucun décor nouveau dans la place) ;
//   moyen : une corniche explorable en marches de rochers, entrée
//           marquée par deux piliers de pierre, lisible de loin ;
//   haut  : un point de vue avec coffre de récompense, puis une
//           descente en paliers de l'autre côté (boucle, jamais de
//           cul-de-sac ni de chute forcée), et une alcôve basse
//           secrète à la sortie de la descente (bas récompensé aussi).
// Autour de chaque carte extérieure : un anneau de montagnes /
// falaises volumétriques HORS zone jouable (modèle rocher CC0
// existant du projet, teinté par biome), plus haut au nord, plus
// bas au sud pour ne pas boucher la caméra basse au premier plan,
// avec trouées devant les portails. Intérieurs (Crypte, Mines) :
// pas d'anneau invisible, des parois/amas rocheux en bordures et
// une corniche basse au palier sûr, jamais dans une arène.
//
// Aucun design par code : le seul modèle posé est le rocher
// PolyHaven CC0 déjà intégré (rock_07) et la caisse CC0 existante,
// en échelle UNIFORME (rien de déformé), rotations et teintes
// seulement ; les marches obtiennent leur hauteur en enfonçant le
// modèle dans le sol, jamais en l'écrasant. Le code ne fait que
// placer, aligner, ancrer et poser les colliders (contrat Dave).
//
// Physique réelle existante respectée (MoteurPhysiquePersonnage :
// slopeLimit 45°, stepOffset 0,38 m, saut ~1,33 m, dégâts de chute
// dès ~3 m) : marches de 0,35 m max, descentes en paliers, aucune
// chute obligatoire de plus de 2,45 m, aucun mur à « escalader »
// par sauts répétés. Récompenses optionnelles seulement : jamais
// de progression, de quête ni de gate derrière une corniche.
// Aucune donnée ici ne déplace un ancrage, un placement de Dave ou
// une sauvegarde : couche additive dans sa propre racine.
using System.Collections.Generic;
using UnityEngine;
using Aubelia.PortComplet.Monde.T1; // plan ville intermédiaire
using Aubelia.PortComplet.Monde.T4;

namespace Aubelia.PortComplet.Monde.GrandsDecors
{
    /// <summary>Teinte de roche par biome (recoloration seulement).</summary>
    public enum ThemeDecor
    {
        Olive, Brume, Crypte, Mines,
        Givre, ForetProfonde, Braise, Marais, Pierre, Coeur
    }

    /// <summary>Une carte (ou sous-carte d'une scène) à habiller.</summary>
    public sealed class CarteGrandsDecors
    {
        public string Scene;       // chemin Assets/Scenes/PortComplet/...
        public string CarteId;     // ville, abords, foret, elem_hiver...
        public string Tranche;     // T1..T4 (T5 = intégration)
        public string Nom;
        public float CentreX, CentreZ;
        public float DemiLargeur, DemiProfondeur; // zone jouable (m)
        public bool Interieur;     // Crypte/Mines : pas d'anneau
        public bool Anneau;        // montagnes de bordure hors zone
        public bool Corniche;      // niveau moyen/haut explorable
        public bool SauterNord;    // raccord de carte au nord (Abords)
        public bool SauterSud;     // raccord de carte au sud (ville)
        public float HauteurSommet;   // corniche au-dessus du sol (m)
        public float HauteurAnneau;   // pic nord de l'anneau (m)
        public ThemeDecor Theme;
        public int Niveau;            // niveau cible (récompense)
        public int RecompenseOr, RecompenseXp;
        public string ItemId; public int ItemQte;
        public int Graine;
        public string NoteVerticalite;
    }

    public static class DonneesGrandsDecors
    {
        // ---- Règles de verticalité (physique joueur existante) ----
        public const float PasMax = 0.35f;          // < stepOffset 0,38
        public const float ChuteForceeMax = 2.45f;  // dégâts dès ~3 m
        public const float DistanceMinMonstre = 17f; // clairières RO3
        public const float DistanceMinAncrage = 11f; // spawn/portail/PNJ
        public const float DistanceMinChemin = 9f;   // chemins/place
        public const float ReculAnneau = 12f;         // hors zone jouable
        public const int RochersMaxParScene = 230;   // budget perf RTX 3050
        public const string NomRacine =
            "Grands décors — verticalité exploration (additif)";

        public const string FbxRocher =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
            "rock_07/rock_07_2k.fbx";
        public const string TextureRocher =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
            "rock_07/rock_07_diff_2k.jpg";
        public const string FbxCaisse =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
            "wooden_crate_01/wooden_crate_01_2k.fbx";
        // Ciel panorama généré en image pour Aubelia (bleu lumineux,
        // gros cumulus, raccord horizontal préparé localement).
        public const string TextureCiel =
            "Assets/Aubelia/PortComplet/Monde/GrandsDecors/Textures/" +
            "ciel_aubelia_panorama.png";
        // Herbe olive fine déjà validée en forêt : terrasses et
        // corniches herbeuses des falaises (image existante).
        public const string TextureHerbeCorniche =
            "Assets/Aubelia/PortComplet/Monde/T2/TexturesSolNuit2/" +
            "herbe_iter15_base.png";

        /// <summary>Teinte douce par biome, jamais saturée lime.</summary>
        public static Color Teinte(ThemeDecor theme)
        {
            switch (theme)
            {
                case ThemeDecor.Brume: return new Color(0.70f, 0.78f, 0.84f);
                case ThemeDecor.Crypte: return new Color(0.62f, 0.62f, 0.72f);
                case ThemeDecor.Mines: return new Color(0.66f, 0.60f, 0.54f);
                case ThemeDecor.Givre: return new Color(0.86f, 0.92f, 1.00f);
                case ThemeDecor.ForetProfonde: return new Color(0.68f, 0.78f, 0.72f);
                case ThemeDecor.Braise: return new Color(0.88f, 0.62f, 0.50f);
                case ThemeDecor.Marais: return new Color(0.58f, 0.68f, 0.62f);
                case ThemeDecor.Pierre: return new Color(0.82f, 0.80f, 0.74f);
                case ThemeDecor.Coeur: return new Color(0.88f, 0.84f, 0.76f);
                default: return new Color(0.78f, 0.84f, 0.82f); // Olive, roche grise
            }
        }

        /// <summary>Herbe des terrasses : verte lisible, jamais lime,
        /// teinte seulement sur l'image d'herbe existante.</summary>
        public static Color TeinteHerbe(ThemeDecor theme)
        {
            switch (theme)
            {
                case ThemeDecor.Givre: return new Color(0.78f, 0.88f, 0.82f);
                case ThemeDecor.Braise: return new Color(0.72f, 0.78f, 0.55f);
                case ThemeDecor.Marais: return new Color(0.55f, 0.72f, 0.58f);
                case ThemeDecor.Pierre: return new Color(0.72f, 0.82f, 0.58f);
                case ThemeDecor.Coeur: return new Color(0.82f, 0.88f, 0.62f);
                case ThemeDecor.Brume: return new Color(0.62f, 0.80f, 0.66f);
                default: return new Color(0.70f, 0.88f, 0.62f);
            }
        }

        /// <summary>Teinte du ciel panorama par biome extérieur.
        /// Le bleu lumineux de l'exemple reste la base ; seuls les
        /// biomes extrêmes sont réchauffés/refroidis légèrement.</summary>
        public static Color TeinteCiel(ThemeDecor theme)
        {
            switch (theme)
            {
                case ThemeDecor.Braise: return new Color(1.00f, 0.88f, 0.78f);
                case ThemeDecor.Marais: return new Color(0.82f, 0.92f, 0.88f);
                case ThemeDecor.Brume: return new Color(0.84f, 0.90f, 1.00f);
                case ThemeDecor.Givre: return new Color(0.90f, 0.96f, 1.00f);
                case ThemeDecor.Coeur: return new Color(1.00f, 0.96f, 0.86f);
                default: return Color.white;
            }
        }

        static CarteGrandsDecors C(string scene, string id, string tranche,
            string nom, float cx, float cz, float demiL, float demiP,
            ThemeDecor theme, int niveau, float sommet, float anneau,
            string note, bool interieur = false, bool corniche = true,
            bool sauterNord = false, bool sauterSud = false)
        {
            return new CarteGrandsDecors
            {
                Scene = scene, CarteId = id, Tranche = tranche, Nom = nom,
                CentreX = cx, CentreZ = cz,
                DemiLargeur = demiL, DemiProfondeur = demiP,
                Interieur = interieur, Anneau = !interieur,
                Corniche = corniche, SauterNord = sauterNord,
                SauterSud = sauterSud, HauteurSommet = sommet,
                HauteurAnneau = anneau, Theme = theme, Niveau = niveau,
                RecompenseOr = 25 + niveau * 4,
                RecompenseXp = 20 + niveau * 3,
                ItemId = niveau >= 30 ? "elixir_sp" : "potion_sante",
                ItemQte = niveau >= 20 ? 2 : 1,
                Graine = 20261216 + niveau * 131 + id.Length * 17,
                NoteVerticalite = note,
            };
        }

        /// <summary>Catalogue complet T1-T4 (27 scènes, 28 cartes :
        /// la scène T1 contient ville + Abords). T5 n'ajoute pas de
        /// carte : son builder appelle cette couche sur les 27.</summary>
        public static List<CarteGrandsDecors> Catalogue()
        {
            var l = new List<CarteGrandsDecors>();
            const string t1 = "Assets/Scenes/PortComplet/T1VilleAbords.unity";

            // T1 — ville : anneau de montagnes en arrière-plan
            // seulement. Aucune corniche, aucun rocher dans les rues
            // ni la place (place presque sans végétation, espace de
            // marche d'abord) ; le sud reste ouvert vers les Abords.
            // Ville intermédiaire + forteresse (Dave, 2026-12-16,
            // lot 12) : anneau montagneux lu du plan, hors enceinte
            // elliptique 56x52 m (recul 12 m = x -70..66, z nord 71,
            // dans le terrain 196x162 m inchangé), sud ouvert vers
            // les Abords.
            l.Add(C(t1, "ville", "T1", "Ville d'Aubelia",
                PlanVilleVasteT1.CentreForteresse.x,
                PlanVilleVasteT1.CentreForteresse.y,
                PlanVilleVasteT1.RayonForteresseX,
                PlanVilleVasteT1.RayonForteresseZ,
                ThemeDecor.Olive, 1, 0f, 24f,
                "arrière-plan montagneux hors forteresse nord/est/ouest, place/rues/cours intactes",
                corniche: false, sauterSud: true));
            // T1 — Abords : première corniche du jeu, basse et douce
            // (niv. 1-6), sommet 2,45 m sans chute forcée.
            l.Add(C(t1, "abords", "T1", "Abords de la ville", 0f, -105f,
                55f, 45f, ThemeDecor.Olive, 3, 2.45f, 21f,
                "corniche d'initiation, descente en paliers, alcôve basse",
                sauterNord: true));

            // T2 — forêt / Falaises / Crypte.
            l.Add(C("Assets/Scenes/PortComplet/T2Foret.unity", "foret", "T2",
                "Forêt et rivière", 0f, 0f, 65f, 45f,
                ThemeDecor.ForetProfonde, 12, 2.8f, 26f,
                "corniche au-dessus des clairières, rivière et ponts exclus"));
            l.Add(C("Assets/Scenes/PortComplet/T2Falaises.unity", "falaises",
                "T2", "Falaises de brume", 0f, 0f, 65f, 45f,
                ThemeDecor.Brume, 16, 3.15f, 32f,
                "terrasses existantes + corniche haute, gorge et ponts exclus"));
            l.Add(C("Assets/Scenes/PortComplet/T2Crypte.unity", "crypte", "T2",
                "Crypte de brume", 0f, 0f, 48f, 32f,
                ThemeDecor.Crypte, 18, 1.75f, 0f,
                "amas rocheux en coins + alcôve basse secrète (aucun " +
                "emplacement de corniche ne respecte les distances aux " +
                "packs, vérifié hors moteur — jamais forcé dans l'arène)",
                interieur: true, corniche: false));

            // T3 — Mines : 5 scènes-tranches, parois et corniche au
            // palier sûr de chaque tranche (jamais arène boss-gate).
            // Noms exacts des tranches DonneesMinesT3.
            string[] nomsMines = { "Galeries d'entrée", "Galeries d'adamantite",
                "Coeur de montagne", "Veines d'obsidienne",
                "Profondeurs royales" };
            for (int i = 0; i < 5; i++)
            {
                int debut = i * 10 + 1, fin = debut + 9;
                l.Add(C("Assets/Scenes/PortComplet/T3Mines" + debut + "_" +
                        fin + ".unity",
                    "mines_" + debut + "_" + fin, "T3",
                    "Mines " + debut + "-" + fin + " (" + nomsMines[i] + ")",
                    0f, 0f, 60f, 60f, ThemeDecor.Mines, 10 + i * 10,
                    1.75f, 0f,
                    "parois rocheuses en bordures de salles, corniche au palier sûr x5",
                    interieur: true));
            }

            // T4 — 18 cartes élémentaires : bornes et niveaux lus des
            // données T4 existantes (aucune copie de chiffres).
            foreach (var carte in DonneesMondeT4.Toutes)
            {
                ThemeDecor theme;
                switch (carte.Element)
                {
                    case "eau": theme = ThemeDecor.Givre; break;
                    case "nature": theme = ThemeDecor.ForetProfonde; break;
                    case "feu": theme = ThemeDecor.Braise; break;
                    case "ombre": theme = ThemeDecor.Marais; break;
                    case "terre": theme = ThemeDecor.Pierre; break;
                    case "lumiere": theme = ThemeDecor.Coeur; break;
                    default: theme = ThemeDecor.Olive; break;
                }
                float sommet = carte.Niveau >= 36 ? 3.85f
                    : carte.Niveau >= 28 ? 3.5f : 3.15f;
                var c = C(DonneesMondeT4.DossierScenes + carte.Scene +
                          ".unity",
                    carte.ZoneId, "T4", carte.Nom,
                    0f, 0f, carte.Largeur / 2f, carte.Profondeur / 2f,
                    theme, carte.Niveau, sommet,
                    carte.Branche ? 24f : 30f,
                    "anneau élémentaire + corniche, place et chemins exclus");
                if (carte.Element == "ombre") c.ItemId = "herbe_brume";
                if (carte.Element == "terre") c.ItemId = "eclat_cristal";
                l.Add(c);
            }
            return l;
        }

        /// <summary>Cartes d'une scène (T1 en a deux).</summary>
        public static List<CarteGrandsDecors> PourScene(string cheminScene)
        {
            var l = new List<CarteGrandsDecors>();
            foreach (var c in Catalogue())
                if (c.Scene == cheminScene) l.Add(c);
            return l;
        }

        /// <summary>Scènes distinctes du catalogue, ordre T1→T4.</summary>
        public static List<string> Scenes()
        {
            var l = new List<string>();
            foreach (var c in Catalogue())
                if (!l.Contains(c.Scene)) l.Add(c.Scene);
            return l;
        }
    }
}
