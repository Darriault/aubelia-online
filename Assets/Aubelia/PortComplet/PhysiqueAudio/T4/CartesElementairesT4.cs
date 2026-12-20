// Aubelia Online — Port complet T4, lot Physique/Elements/Son.
// Monde elementaire : 6 cartes principales + 12 branches (niveaux
// ~20-47, tranche T4 du plan : specialisation niveau 30 cote
// gameplay). Donnees exactes du registre Monde / Godot
// (zones_elementaires.gd) : ids, villages, niveaux, elements, gates
// de sortie. Ce catalogue ne dessine rien : il dit a la physique, au
// son et aux budgets quelle carte est chargee et quel environnement
// dominant doit y vivre. Aucun design par code.
using System.Collections.Generic;

namespace Aubelia.PortComplet.PhysiqueAudio.T4
{
    /// <summary>Environnement physique dominant d'une carte T4.</summary>
    public enum EnvironnementT4
    {
        Glace,      // Val de Givre + branches : glisse, froid, lac gele
        Ronces,     // Foret profonde : ronces inflammables, seve, boue
        Lave,       // Terres de braise : lave, cendre chaude, vapeur
        Brume,      // Marais de brume : cache, revele, tourbieres
        Terre,      // Hautes-Pierres : rochers, eboulis, vent de cime
        Lumiere     // Coeur elementaire : aube qui dissipe, sanctuaire
    }

    [System.Serializable]
    public sealed class CarteT4
    {
        public string Id;            // id registre Monde (elem_* / branche_*)
        public string Nom;
        public string Village;       // village ou camp (objets physiques)
        public int NiveauMin;
        public int NiveauMax;
        public ElementAubelia Element;
        public EnvironnementT4 Environnement;
        public bool EstBranche;
        public string CarteParente;  // "" pour les 6 principales
        public string GateSortieFlag; // "" = pas de gate de progression
        public string NotePhysique;
    }

    public static class CartesElementairesT4
    {
        static readonly CarteT4[] Cartes =
        {
            // ---- 6 principales, chaine hiver -> coeur (gates Godot) ----
            C("elem_hiver", "Val de Givre", "Givreval", 20, 24,
                ElementAubelia.Eau, EnvironnementT4.Glace, false, "",
                "element_env_hiver_glace",
                "Lac gele glissant, neige qui enfonce, froid moteur ; " +
                "le feu fond la glace, l'eau de fonte eteint les braises."),
            C("elem_foret_profonde", "Foret profonde", "Racinebasse", 24, 28,
                ElementAubelia.Nature, EnvironnementT4.Ronces, false, "",
                "element_env_foret_profonde_ronces",
                "Murs de ronces inflammables (braise), boue de seve, " +
                "troncs flottants ; l'eau eteint, la pluie protege."),
            C("elem_braise", "Terres de braise", "Cendrefour", 28, 32,
                ElementAubelia.Feu, EnvironnementT4.Lave, false, "",
                "element_env_braise_brume",
                "Rivieres de lave 18 PV/s, croutes refroidies, cendre " +
                "chaude 6 PV/s ; eau sur lave = vapeur qui pousse."),
            C("elem_brume", "Marais de brume", "Voilebas", 32, 36,
                ElementAubelia.Ombre, EnvironnementT4.Brume, false, "",
                "element_env_brume_rocher",
                "Brume dense qui cache aux monstres et regenere, " +
                "tourbieres boueuses ; vent/lumiere revelent par moments."),
            C("elem_pierre", "Hautes-Pierres", "Taillebasse", 36, 40,
                ElementAubelia.Terre, EnvironnementT4.Terre, false, "",
                "element_env_pierre_glace",
                "Rochers poussables/eboulis, gravier qui freine, vent " +
                "de cime en couloirs ; la terre abaisse le rocher-gate."),
            C("elem_coeur", "Coeur elementaire", "Seuil du Coeur", 40, 44,
                ElementAubelia.Lumiere, EnvironnementT4.Lumiere, false, "",
                "",
                "Aube qui dissipe la brume residuelle, dalles stables, " +
                "puzzle multi-elements du Sanctuaire des Sept."),
            // ---- 12 branches (2 par principale, camps) ----
            C("branche_lac_miroir", "Lac Miroir", "Camp du Lac Miroir", 22, 25,
                ElementAubelia.Eau, EnvironnementT4.Glace, true, "elem_hiver", "",
                "Grande glace de lac : glisse ~6,6 m, objets friction 0,02."),
            C("branche_crevasse_givre", "Crevasse de Givre", "Abri de la Crevasse",
                24, 27, ElementAubelia.Eau, EnvironnementT4.Glace, true,
                "elem_hiver", "",
                "Crevasse : chute reelle, pont de glace fondable, vent froid."),
            C("branche_clairiere_seve", "Clairiere de Seve", "Camp de la Seve",
                26, 29, ElementAubelia.Nature, EnvironnementT4.Ronces, true,
                "elem_foret_profonde", "",
                "Seve collante (boue lente), ronces basses inflammables."),
            C("branche_nid_racines", "Nid des Racines", "Camp du Nid", 28, 31,
                ElementAubelia.Nature, EnvironnementT4.Ronces, true,
                "elem_foret_profonde", "element_env_nid_racines_ronces",
                "Gate ronces pocket recompense + puzzle feu puis eau."),
            C("branche_champs_cendre", "Champs de Cendre", "Camp des Champs",
                30, 33, ElementAubelia.Feu, EnvironnementT4.Lave, true,
                "elem_braise", "",
                "Cendre chaude et poches de lave, sacs de sable villageois."),
            C("branche_fournaise_ancienne", "Fournaise Ancienne",
                "Abri de la Fournaise", 32, 35, ElementAubelia.Feu,
                EnvironnementT4.Lave, true, "elem_braise", "",
                "Puzzle terre+eau : rocher bouche la lave, vapeur monte."),
            C("branche_tourbieres_voile", "Tourbieres du Voile",
                "Camp des Tourbieres", 34, 37, ElementAubelia.Ombre,
                EnvironnementT4.Brume, true, "elem_brume", "",
                "Tourbe boueuse x0,45, brume moyenne, passerelles bois."),
            C("branche_voile_perdu", "Voile Perdu", "Camp du Voile Perdu",
                36, 39, ElementAubelia.Ombre, EnvironnementT4.Brume, true,
                "elem_brume", "element_env_voile_perdu_brume",
                "Gate brume pocket + revelation par vent/lumiere."),
            C("branche_carriere_adamantite", "Carriere d'Adamantite",
                "Camp de la Carriere", 38, 41, ElementAubelia.Terre,
                EnvironnementT4.Terre, true, "elem_pierre", "",
                "Blocs poussables sur plaques, eboulis, gravier."),
            C("branche_tombe_tailleur", "Tombe du Tailleur",
                "Camp de la Tombe", 40, 43, ElementAubelia.Terre,
                EnvironnementT4.Terre, true, "elem_pierre", "",
                "Dalles, rocher-gate secondaire, vent de cime."),
            C("branche_jardins_aurore", "Jardins d'Aurore",
                "Camp des Jardins", 42, 45, ElementAubelia.Lumiere,
                EnvironnementT4.Lumiere, true, "elem_coeur", "",
                "Brume d'aube qui se leve, herbe stable, eau claire."),
            C("branche_sanctuaire_sept", "Sanctuaire des Sept",
                "Camp du Sanctuaire", 44, 47, ElementAubelia.Lumiere,
                EnvironnementT4.Lumiere, true, "elem_coeur", "",
                "Puzzle multi-elements final (recompense, jamais bloquant)."),
        };

        static CarteT4 C(string id, string nom, string village, int nivMin,
            int nivMax, ElementAubelia element, EnvironnementT4 env,
            bool branche, string parente, string gateFlag, string note)
            => new CarteT4
            {
                Id = id, Nom = nom, Village = village, NiveauMin = nivMin,
                NiveauMax = nivMax, Element = element, Environnement = env,
                EstBranche = branche, CarteParente = parente,
                GateSortieFlag = gateFlag, NotePhysique = note,
            };

        public static IReadOnlyList<CarteT4> Toutes => Cartes;

        public static CarteT4 De(string id)
        {
            foreach (var c in Cartes) if (c.Id == id) return c;
            return null;
        }

        public static List<CarteT4> BranchesDe(string idPrincipale)
        {
            var liste = new List<CarteT4>();
            foreach (var c in Cartes)
                if (c.EstBranche && c.CarteParente == idPrincipale)
                    liste.Add(c);
            return liste;
        }

        /// <summary>Coherence du catalogue : 6+12, chaine, gates, niveaux.</summary>
        public static List<string> VerifierCatalogue()
        {
            var problemes = new List<string>();
            int principales = 0, branches = 0;
            var ids = new HashSet<string>();
            foreach (var c in Cartes)
            {
                if (!ids.Add(c.Id))
                    problemes.Add("Carte T4 en double : " + c.Id);
                if (c.EstBranche) branches++; else principales++;
                if (c.NiveauMax < c.NiveauMin)
                    problemes.Add(c.Id + " : niveaux inverses.");
                if (c.EstBranche && De(c.CarteParente) == null)
                    problemes.Add(c.Id + " : parente inconnue " + c.CarteParente);
                if (!string.IsNullOrEmpty(c.GateSortieFlag))
                {
                    bool connue = false;
                    foreach (var p in ElementsAccordagesAubelia.CataloguePortes)
                        if (p.Flag == c.GateSortieFlag) connue = true;
                    if (!connue)
                        problemes.Add(c.Id + " : gate " + c.GateSortieFlag +
                            " absente du catalogue 14 portes Godot.");
                }
            }
            if (principales != 6)
                problemes.Add("Principales T4 = " + principales + " au lieu de 6.");
            if (branches != 12)
                problemes.Add("Branches T4 = " + branches + " au lieu de 12.");
            foreach (var c in Cartes)
                if (!c.EstBranche && BranchesDe(c.Id).Count != 2)
                    problemes.Add(c.Id + " : " + BranchesDe(c.Id).Count +
                        " branches au lieu de 2.");
            // Chaine de progression : 5 gates, la derniere carte n'en a pas.
            int gatesProgression = 0;
            foreach (var c in Cartes)
                if (!c.EstBranche && !string.IsNullOrEmpty(c.GateSortieFlag))
                    gatesProgression++;
            if (gatesProgression != 5)
                problemes.Add("Gates de progression = " + gatesProgression +
                    " au lieu de 5 (hiver->...->coeur).");
            return problemes;
        }
    }
}
