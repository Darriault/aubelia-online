// Aubelia Online — Port complet T4, lot Physique/Elements/Son.
// Gates d'accordage du monde elementaire : 5 gates de progression
// (chaine hiver -> foret profonde -> braise -> brume -> pierre ->
// coeur) + 2 gates de branche pocket (nid_racines, voile_perdu).
// Flags Godot exacts du catalogue 14 portes, jamais renommes.
// Mecanique existante inchangee (PorteElementaireAubelia) : 6 etapes
// x 0,34 s, mauvais element = indice sans rien casser, niveau 8 +
// lame palier >= 2 diagnostiques, colliders coupes a la fin,
// naissance ouverte si flag vrai. Jamais enferme : l'accordage se
// change a la forge du village (braise/rosee/brume/pierre), le
// retour vers la carte precedente reste toujours libre.
using System.Collections.Generic;
using UnityEngine;
using Aubelia.PortComplet.PhysiqueAudio.T1;

namespace Aubelia.PortComplet.PhysiqueAudio.T4
{
    [System.Serializable]
    public sealed class GateT4
    {
        public string Flag;
        public TypePorteElementaire Type;
        public string Carte;        // carte ou la gate est posee
        public string Vers;         // carte/pocket derriere
        public bool BloqueProgression;
        public string Libelle;
        public string BranchementPhysique;
        public string ArtExistant;
    }

    public static class GatesAccordageT4
    {
        public const int NiveauDeblocage =
            ElementsAccordagesAubelia.NiveauDeblocageAccordage;
        public const int PalierLameMinimum =
            ElementsAccordagesAubelia.PalierLameMinimumAccordage;
        public const int Etapes = ElementsAccordagesAubelia.NombreFramesOuverture;
        public const float DureeParEtape =
            ElementsAccordagesAubelia.DureeFrameOuverture;

        static readonly GateT4[] Gates =
        {
            new GateT4 { Flag = "element_env_hiver_glace",
                Type = TypePorteElementaire.Glace, Carte = "elem_hiver",
                Vers = "elem_foret_profonde", BloqueProgression = true,
                Libelle = "Val de Givre (20) -> Foret profonde",
                BranchementPhysique = "Riviere de fonte gelee : zone d'eau " +
                    "coupee + pont de glace pose (glisse reelle ~6,6 m, " +
                    "froid moteur) ; objets friction 0,02 sur le pont.",
                ArtExistant = "assets/elements-env/glace_1..6.png" },
            new GateT4 { Flag = "element_env_foret_profonde_ronces",
                Type = TypePorteElementaire.Ronces,
                Carte = "elem_foret_profonde", Vers = "elem_braise",
                BloqueProgression = true,
                Libelle = "Foret profonde (24) -> Terres de braise",
                BranchementPhysique = "Mur de ronces brule : nappe Feu " +
                    "temporaire pendant l'ouverture (6 PV/s, eteinte par " +
                    "l'eau), puis passage libre en cendres.",
                ArtExistant = "assets/elements-env/ronces_1..6.png" },
            new GateT4 { Flag = "element_env_braise_brume",
                Type = TypePorteElementaire.Brume, Carte = "elem_braise",
                Vers = "elem_brume", BloqueProgression = true,
                Libelle = "Terres de braise (28) -> Marais de brume",
                BranchementPhysique = "Voile de brume/cendre dissipe : " +
                    "ZoneBrumeT2 coupee, pierre runique revelee, la lave " +
                    "derriere reste lave (on ne triche pas le sol).",
                ArtExistant = "assets/elements-env/brume_1..6.png" },
            new GateT4 { Flag = "element_env_brume_rocher",
                Type = TypePorteElementaire.Rocher, Carte = "elem_brume",
                Vers = "elem_pierre", BloqueProgression = true,
                Libelle = "Marais de brume (32) -> Hautes-Pierres",
                BranchementPhysique = "Rocher abaisse dans la tourbe : " +
                    "marche de pierre franchissable posee, boue autour " +
                    "(x0,45) inchangee.",
                ArtExistant = "assets/elements-env/rocher_1..6.png" },
            new GateT4 { Flag = "element_env_pierre_glace",
                Type = TypePorteElementaire.Glace, Carte = "elem_pierre",
                Vers = "elem_coeur", BloqueProgression = true,
                Libelle = "Hautes-Pierres (36) -> Coeur elementaire",
                BranchementPhysique = "Cascade de cime gelee en escalier " +
                    "de glace : glisse reelle, vent de cime derriere la " +
                    "gate (derive de saut a anticiper).",
                ArtExistant = "assets/elements-env/glace_1..6.png" },
            new GateT4 { Flag = "element_env_nid_racines_ronces",
                Type = TypePorteElementaire.Ronces,
                Carte = "branche_nid_racines", Vers = "pocket recompense",
                BloqueProgression = false,
                Libelle = "Nid des Racines (28) — pocket recompense",
                BranchementPhysique = "Ronces brulees puis braises a " +
                    "eteindre a l'eau (puzzle feu->eau) avant le coffre.",
                ArtExistant = "assets/elements-env/ronces_1..6.png" },
            new GateT4 { Flag = "element_env_voile_perdu_brume",
                Type = TypePorteElementaire.Brume,
                Carte = "branche_voile_perdu", Vers = "pocket recompense",
                BloqueProgression = false,
                Libelle = "Voile Perdu (36) — pocket recompense",
                BranchementPhysique = "Brume dissipee definitivement " +
                    "(gate) ; les poches voisines restent revelables " +
                    "temporairement par vent/aube.",
                ArtExistant = "assets/elements-env/brume_1..6.png" },
        };

        public static IReadOnlyList<GateT4> Toutes => Gates;

        public static GateT4 De(string flag)
        {
            foreach (var g in Gates) if (g.Flag == flag) return g;
            return null;
        }

        public static GateT4 GateDeCarte(string carteId)
        {
            foreach (var g in Gates) if (g.Carte == carteId) return g;
            return null;
        }

        /// <summary>Impose type/flag/libelle du catalogue sur une porte
        /// posee en scene et verifie etapes + colliders (art de scene).</summary>
        public static List<string> ConfigurerPorte(
            PorteElementaireAubelia porte, string flag)
        {
            var problemes = new List<string>();
            var gate = De(flag);
            if (porte == null) { problemes.Add("porte null"); return problemes; }
            if (gate == null)
            {
                problemes.Add("Gate T4 inconnue : " + flag);
                return problemes;
            }
            porte.type = gate.Type;
            porte.flag = gate.Flag;
            porte.libelle = gate.Libelle;
            if (porte.etapesVisuelles == null ||
                porte.etapesVisuelles.Length < Etapes)
                problemes.Add(gate.Flag + " : " + Etapes +
                    " etapes visuelles requises (art existant : " +
                    gate.ArtExistant + ").");
            else
                for (int i = 0; i < Etapes; i++)
                    if (porte.etapesVisuelles[i] == null)
                        problemes.Add(gate.Flag + " : etape " + (i + 1) + " vide.");
            if (porte.collidersObstacle == null ||
                porte.collidersObstacle.Length == 0)
                problemes.Add(gate.Flag + " : aucun collider d'obstacle " +
                    "(gate traversable fermee, illogique).");
            return problemes;
        }

        /// <summary>Diagnostic complet avant interaction : accordage pret
        /// (niveau 8, palier 2) ET bon element pour cette gate. Mauvais
        /// element = indice Godot, rien ne casse, retour forge libre.</summary>
        public static bool PeutOuvrir(GateT4 gate, int niveauJoueur,
            int palierLame, AccordageAubelia accordage, out string raison)
        {
            if (gate == null) { raison = "Gate inconnue."; return false; }
            if (!PreparationElementsT1.AccordagePret(niveauJoueur, palierLame,
                    accordage, out raison))
                return false;
            var definition = ElementsAccordagesAubelia.DefinitionDe(gate.Type);
            if (ElementsAccordagesAubelia.ElementDe(accordage) !=
                definition.ElementRequis)
            {
                raison = definition.Indice + " (Forge du village : " +
                    "accordage " +
                    ElementsAccordagesAubelia.IdGodot(
                        definition.AccordageRequis) + ".)";
                return false;
            }
            raison = definition.Invite;
            return true;
        }

        /// <summary>La sortie vers la carte suivante exige le flag de la
        /// gate ; le retour n'exige jamais rien (jamais enferme).</summary>
        public static bool PeutSortir(string carteId,
            System.Func<string, bool> flagVrai, out string raison)
        {
            var carte = CartesElementairesT4.De(carteId);
            if (carte == null) { raison = "Carte inconnue : " + carteId; return false; }
            if (string.IsNullOrEmpty(carte.GateSortieFlag))
            { raison = "Sortie libre."; return true; }
            if (flagVrai != null && flagVrai(carte.GateSortieFlag))
            { raison = "Gate ouverte."; return true; }
            var gate = De(carte.GateSortieFlag);
            raison = gate != null
                ? "Gate fermee : " + gate.Libelle + ". " +
                  ElementsAccordagesAubelia.DefinitionDe(gate.Type).Indice
                : "Gate fermee : " + carte.GateSortieFlag;
            return false;
        }

        public static List<string> VerifierCatalogue()
        {
            var problemes = new List<string>();
            var flags = new HashSet<string>();
            int progression = 0;
            foreach (var gate in Gates)
            {
                if (!flags.Add(gate.Flag))
                    problemes.Add("Flag T4 en double : " + gate.Flag);
                if (gate.BloqueProgression) progression++;
                bool trouvee = false;
                foreach (var entree in ElementsAccordagesAubelia.CataloguePortes)
                    if (entree.Flag == gate.Flag)
                    {
                        trouvee = true;
                        if (entree.Type != gate.Type)
                            problemes.Add(gate.Flag + " : type T4 " + gate.Type +
                                " != catalogue Godot " + entree.Type);
                        if (entree.BloqueProgression != gate.BloqueProgression)
                            problemes.Add(gate.Flag +
                                " : BloqueProgression != catalogue Godot.");
                    }
                if (!trouvee)
                    problemes.Add(gate.Flag +
                        " absent du catalogue 14 portes Godot.");
                if (CartesElementairesT4.De(gate.Carte) == null)
                    problemes.Add(gate.Flag + " : carte inconnue " + gate.Carte);
            }
            if (Gates.Length != 7)
                problemes.Add("Gates T4 = " + Gates.Length + " au lieu de 7.");
            if (progression != 5)
                problemes.Add("Gates progression T4 = " + progression +
                    " au lieu de 5.");
            // Chaque carte principale sauf le coeur a sa gate de sortie.
            foreach (var carte in CartesElementairesT4.Toutes)
                if (!carte.EstBranche && carte.Id != "elem_coeur" &&
                    GateDeCarte(carte.Id) == null)
                    problemes.Add(carte.Id + " : pas de gate de sortie T4.");
            return problemes;
        }
    }
}
