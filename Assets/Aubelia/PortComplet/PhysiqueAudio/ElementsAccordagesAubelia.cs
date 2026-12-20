// Aubelia Online — Port complet Godot -> Unity, lot Physique/Elements/Son.
// Elements, accordages de forge et catalogue des portes elementaires.
// Source de verite Godot : scripts/element_env.gd (DEFS), scripts/game_data.gd
// (FORGE_VARIANTS, UNLOCKS.accordage niveau 8, FORGE_VARIANT_MIN_TIER 2),
// scripts/forest.gd (_spawn_element_env + FOREST_ADVANCED),
// scripts/zones_elementaires.gd (ZONES.gate, gate_flag).
// Aucun design par code : ce fichier ne dessine rien, il decrit les regles.
using System;
using System.Collections.Generic;

namespace Aubelia.PortComplet.PhysiqueAudio
{
    /// <summary>Elements du monde Aubelia (ids Godot : feu/eau/ombre/terre/...).</summary>
    public enum ElementAubelia
    {
        Neutre, Feu, Eau, Ombre, Terre, Nature, Vent, Lumiere
    }

    /// <summary>
    /// Accordages de forge (GameData.FORGE_VARIANTS). L'accordage est la cle
    /// des obstacles du monde : braise->feu, rosee->eau, brume->ombre,
    /// pierre->terre. Debloque par quete au niveau 8, lame palier 2 minimum,
    /// changeable a la forge (80-100 or + materiaux) : jamais enferme.
    /// </summary>
    public enum AccordageAubelia
    {
        Aucun, Braise, Rosee, Brume, Pierre
    }

    /// <summary>Les 4 obstacles elementaires de Godot (element_env.gd DEFS).</summary>
    public enum TypePorteElementaire
    {
        Glace,   // geler la riviere  (eau / rosee)
        Rocher,  // abaisser le rocher (terre / pierre)
        Ronces,  // bruler les ronces  (feu / braise)
        Brume    // dissiper la brume  (ombre / brume)
    }

    public enum EtatPorteElementaire { Fermee, EnOuverture, Ouverte }

    /// <summary>Resultat d'une tentative d'interaction (diagnostic complet).</summary>
    public enum ResultatPorteAubelia
    {
        OuvertureLancee,      // bon element : animation 6 frames en cours
        ContributionAcceptee, // gate multi-elements : il manque encore des porteurs
        DejaOuverte,
        EnCoursDOuverture,
        MauvaisElement,       // indice affiche, rien ne casse (regle Godot)
        SansAccordage,        // aucun accordage porte : indice affiche
        AccordageNonDebloque, // quete niveau 8 / palier de lame pas encore la
        ContributionDoublon   // ce porteur a deja contribue a cette gate
    }

    /// <summary>Definition d'un type de porte : textes Godot repris mot pour mot.</summary>
    [Serializable]
    public sealed class DefinitionPorteAubelia
    {
        public TypePorteElementaire Type;
        public string IdGodot;          // "glace" / "rocher" / "ronces" / "brume"
        public ElementAubelia ElementRequis;
        public AccordageAubelia AccordageRequis;
        public string Invite;           // prompt Godot
        public string Indice;           // hint Godot (mauvais element)
        public string MessageOuverture; // done Godot
        public string DossierFramesGodot; // art 6 frames existant a porter en 3D
    }

    /// <summary>Une porte concrete du monde Godot, avec son flag de sauvegarde.</summary>
    [Serializable]
    public sealed class EntreeCataloguePorteAubelia
    {
        public string Flag;             // cle GameData.flags Godot, a conserver telle quelle
        public TypePorteElementaire Type;
        public string Zone;             // foret / hiver / foret_profonde / ...
        public string Libelle;          // ce que la porte debloque
        public bool BloqueProgression;  // true = passage oblige (sortie exige le flag)

        public EntreeCataloguePorteAubelia(string flag, TypePorteElementaire type,
            string zone, string libelle, bool bloqueProgression)
        {
            Flag = flag; Type = type; Zone = zone;
            Libelle = libelle; BloqueProgression = bloqueProgression;
        }
    }

    public static class ElementsAccordagesAubelia
    {
        // Conditions d'obtention de l'accordage (game_data.gd) : le lot
        // forge/quetes les applique, la porte ne fait que les diagnostiquer.
        public const int NiveauDeblocageAccordage = 8;
        public const int PalierLameMinimumAccordage = 2;
        public const int NombreFramesOuverture = 6;      // element_env.gd : 6 frames
        public const float DureeFrameOuverture = 0.34f;  // element_env.gd : 0,34 s/frame

        public static ElementAubelia ElementDe(AccordageAubelia accordage)
        {
            switch (accordage)
            {
                case AccordageAubelia.Braise: return ElementAubelia.Feu;
                case AccordageAubelia.Rosee: return ElementAubelia.Eau;
                case AccordageAubelia.Brume: return ElementAubelia.Ombre;
                case AccordageAubelia.Pierre: return ElementAubelia.Terre;
                default: return ElementAubelia.Neutre;
            }
        }

        public static string IdGodot(ElementAubelia element)
        {
            switch (element)
            {
                case ElementAubelia.Feu: return "feu";
                case ElementAubelia.Eau: return "eau";
                case ElementAubelia.Ombre: return "ombre";
                case ElementAubelia.Terre: return "terre";
                case ElementAubelia.Nature: return "nature";
                case ElementAubelia.Vent: return "vent";
                case ElementAubelia.Lumiere: return "lumiere";
                default: return "neutre";
            }
        }

        public static string IdGodot(AccordageAubelia accordage)
        {
            switch (accordage)
            {
                case AccordageAubelia.Braise: return "braise";
                case AccordageAubelia.Rosee: return "rosee";
                case AccordageAubelia.Brume: return "brume";
                case AccordageAubelia.Pierre: return "pierre";
                default: return "";
            }
        }

        public static AccordageAubelia AccordageDepuisIdGodot(string id)
        {
            switch (id)
            {
                case "braise": return AccordageAubelia.Braise;
                case "rosee": return AccordageAubelia.Rosee;
                case "brume": return AccordageAubelia.Brume;
                case "pierre": return AccordageAubelia.Pierre;
                default: return AccordageAubelia.Aucun;
            }
        }

        static readonly DefinitionPorteAubelia[] Definitions =
        {
            new DefinitionPorteAubelia
            {
                Type = TypePorteElementaire.Glace, IdGodot = "glace",
                ElementRequis = ElementAubelia.Eau, AccordageRequis = AccordageAubelia.Rosee,
                Invite = "Geler la rivière (accordage de rosée)",
                Indice = "L'eau court trop vite pour traverser... Une lame accordée à la rosée pourrait la geler.",
                MessageOuverture = "La rivière gèle sous ta lame ! Le pont de glace tient — traverse.",
                DossierFramesGodot = "assets/elements-env/glace_1..6.png"
            },
            new DefinitionPorteAubelia
            {
                Type = TypePorteElementaire.Rocher, IdGodot = "rocher",
                ElementRequis = ElementAubelia.Terre, AccordageRequis = AccordageAubelia.Pierre,
                Invite = "Abaisser le rocher (accordage de pierre)",
                Indice = "Un rocher énorme bouche le passage. Une lame accordée à la pierre pourrait le faire descendre dans la terre.",
                MessageOuverture = "Le rocher s'enfonce lentement dans la terre... Le passage est libre.",
                DossierFramesGodot = "assets/elements-env/rocher_1..6.png"
            },
            new DefinitionPorteAubelia
            {
                Type = TypePorteElementaire.Ronces, IdGodot = "ronces",
                ElementRequis = ElementAubelia.Feu, AccordageRequis = AccordageAubelia.Braise,
                Invite = "Brûler les ronces (accordage de braise)",
                Indice = "Des ronces épaisses comme un mur. Une lame accordée à la braise y mettrait le feu.",
                MessageOuverture = "Les ronces flambent et s'effondrent en cendres. Passage ouvert.",
                DossierFramesGodot = "assets/elements-env/ronces_1..6.png"
            },
            new DefinitionPorteAubelia
            {
                Type = TypePorteElementaire.Brume, IdGodot = "brume",
                ElementRequis = ElementAubelia.Ombre, AccordageRequis = AccordageAubelia.Brume,
                Invite = "Dissiper la brume (accordage de brume)",
                Indice = "Une brume violette cache quelque chose... Une lame accordée à la brume pourrait la dissiper.",
                MessageOuverture = "La brume se dissipe en tourbillons : une pierre runique ancienne !",
                DossierFramesGodot = "assets/elements-env/brume_1..6.png"
            },
        };

        public static DefinitionPorteAubelia DefinitionDe(TypePorteElementaire type)
        {
            foreach (var d in Definitions)
                if (d.Type == type) return d;
            return Definitions[0];
        }

        /// <summary>
        /// Catalogue complet des portes elementaires Godot (14) :
        /// foret 4 prototypes + 3 poches avancees (forest.gd), monde
        /// elementaire 5 gates de progression + 2 gates de branche
        /// (zones_elementaires.gd). Les flags sont les cles de sauvegarde
        /// Godot exactes : le port ne doit jamais les renommer, sinon une
        /// sauvegarde importee rouvrirait/fermerait les mauvaises portes.
        /// </summary>
        public static IReadOnlyList<EntreeCataloguePorteAubelia> CataloguePortes { get; } =
            new List<EntreeCataloguePorteAubelia>
        {
            // Foret : prototypes (forest.gd _spawn_element_env, flags par defaut)
            new EntreeCataloguePorteAubelia("element_env_rocher", TypePorteElementaire.Rocher,
                "foret", "Prototype foret (tuile 8,15)", false),
            new EntreeCataloguePorteAubelia("element_env_ronces", TypePorteElementaire.Ronces,
                "foret", "Prototype foret (tuile 8,25)", false),
            new EntreeCataloguePorteAubelia("element_env_brume", TypePorteElementaire.Brume,
                "foret", "Prototype foret (tuile 16,17) — pierre runique", false),
            new EntreeCataloguePorteAubelia("element_env_glace", TypePorteElementaire.Glace,
                "foret", "Pont de glace sur la riviere ; sortie vers le Val de Givre exige ce flag", true),
            // Foret : poches avancees (FOREST_ADVANCED, hors chemin principal)
            new EntreeCataloguePorteAubelia("foret_gate_ronces", TypePorteElementaire.Ronces,
                "foret", "Clairiere des braises (niv. 18) — cuir de loup/ombre", false),
            new EntreeCataloguePorteAubelia("foret_gate_rocher", TypePorteElementaire.Rocher,
                "foret", "Hautes roches (niv. 20) — cuir d'ombre, cristal azur", false),
            new EntreeCataloguePorteAubelia("foret_gate_brume", TypePorteElementaire.Brume,
                "foret", "Marais de brume (niv. 22) — cuir draconique, cristal royal", false),
            // Monde elementaire : chaine principale hiver->...->coeur
            new EntreeCataloguePorteAubelia("element_env_hiver_glace", TypePorteElementaire.Glace,
                "hiver", "Val de Givre (20) -> Foret profonde", true),
            new EntreeCataloguePorteAubelia("element_env_foret_profonde_ronces", TypePorteElementaire.Ronces,
                "foret_profonde", "Foret profonde (24) -> Terres de braise", true),
            new EntreeCataloguePorteAubelia("element_env_braise_brume", TypePorteElementaire.Brume,
                "braise", "Terres de braise (28) -> Marais de brume", true),
            new EntreeCataloguePorteAubelia("element_env_brume_rocher", TypePorteElementaire.Rocher,
                "brume", "Marais de brume (32) -> Hautes-Pierres", true),
            new EntreeCataloguePorteAubelia("element_env_pierre_glace", TypePorteElementaire.Glace,
                "pierre", "Hautes-Pierres (36) -> Coeur elementaire", true),
            // Branches elementaires : gates-puzzle (pocket recompense)
            new EntreeCataloguePorteAubelia("element_env_nid_racines_ronces", TypePorteElementaire.Ronces,
                "nid_racines", "Nid des Racines (28) — pocket recompense", false),
            new EntreeCataloguePorteAubelia("element_env_voile_perdu_brume", TypePorteElementaire.Brume,
                "voile_perdu", "Voile Perdu (36) — pocket recompense", false),
        };

        /// <summary>Flag par defaut d'une porte sans flag explicite (element_env.gd _flag).</summary>
        public static string FlagParDefaut(TypePorteElementaire type)
            => "element_env_" + DefinitionDe(type).IdGodot;
    }
}
