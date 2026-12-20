// Aubelia Online — Port complet T4, lot Physique/Elements/Son.
// Puzzles multi-elements des branches et du Coeur : sequences
// ordonnees ou chaque etape est une reaction physique reelle deja
// simulee par le moteur (feu brule, eau eteint, glace glisse/fond,
// terre pousse/abaisse, brume revele, vent derive). Jamais un
// interrupteur scripte sans physique : plaque de pression = vrai
// poids Rigidbody, rocher = pousse reelle, vapeur = poussee reelle.
// Regles Dave : logique avant tout, aucun chemin inutile, indice
// clair au mauvais element (rien ne casse), recompense seulement —
// aucun puzzle T4 ne bloque la progression principale (les gates
// d'accordage le font, avec retour forge toujours libre).
// Flags puzzle_* proposes : aucun n'existait, a aligner avec le lot
// sauvegarde avant transfert (meme precedent que mines_boss_* T3).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T4
{
    public enum ActionPuzzleT4
    {
        Bruler,          // accordage braise / torche sur cible inflammable
        Eteindre,        // eau sur feu/braises (eteint pour de vrai)
        Geler,           // accordage rosee : eau -> glace franchissable
        Fondre,          // feu sur glace : fonte puis regel
        PousserRocher,   // bloc/rocher Rigidbody sur plaque de pression
        RevelerBrume,    // vent/aube/ombre : brume dissipee temporaire
        Vapeur,          // eau sur lave : poussee verticale reelle
        TenirVent        // traverser un couloir de vent sans tomber
    }

    [Serializable]
    public sealed class EtapePuzzleT4
    {
        public ActionPuzzleT4 Action;
        public ElementAubelia Element;   // element attendu (diagnostic)
        public string Indice;            // affiche si mauvais element/ordre
        public string Fait;              // affiche quand l'etape tombe
    }

    [Serializable]
    public sealed class PuzzleT4
    {
        public string Id;                // flag propose puzzle_<id>_resolu
        public string Carte;
        public string Libelle;
        public EtapePuzzleT4[] Etapes;
        public string Recompense;        // pocket/coffre, jamais progression
        public float FenetreSecondes;    // 0 = pas de fenetre (patience)
    }

    public static class CataloguePuzzlesT4
    {
        static readonly PuzzleT4[] Puzzles =
        {
            P("nid_racines_feu_eau", "branche_nid_racines",
                "Nid des Racines : bruler puis eteindre", 0f,
                "Coffre du nid (pocket gate ronces)",
                E(ActionPuzzleT4.Bruler, ElementAubelia.Feu,
                    "Les ronces du nid demandent la braise.",
                    "Les ronces flambent..."),
                E(ActionPuzzleT4.Eteindre, ElementAubelia.Eau,
                    "Les braises gardent le coffre : de l'eau, vite, " +
                    "avant qu'elles ne rallument les racines.",
                    "Braises eteintes, passage libre.")),
            P("fournaise_terre_eau", "branche_fournaise_ancienne",
                "Fournaise Ancienne : boucher la lave, monter a la vapeur",
                90f, "Poche haute de la fournaise",
                E(ActionPuzzleT4.PousserRocher, ElementAubelia.Terre,
                    "Un bloc de pierre bouche la bouche de lave : " +
                    "pousse-le sur la plaque (65 kg, lentement).",
                    "Le bloc cale la lave."),
                E(ActionPuzzleT4.Vapeur, ElementAubelia.Eau,
                    "Verse l'eau sur la lave calee : la vapeur te " +
                    "portera, comme en vrai.",
                    "La vapeur monte, tiens-toi pret.")),
            P("lac_miroir_gel_vent", "branche_lac_miroir",
                "Lac Miroir : geler, glisser, tenir le vent", 0f,
                "Ile du lac (coffre)",
                E(ActionPuzzleT4.Geler, ElementAubelia.Eau,
                    "La rosee gele le chenal du lac.",
                    "Pont de glace pose — ca glisse pour de vrai."),
                E(ActionPuzzleT4.TenirVent, ElementAubelia.Vent,
                    "Le vent de crevasse derive les sauts : pars en " +
                    "accalmie, vise contre le vent.",
                    "Traversee tenue.")),
            P("voile_perdu_brume_lumiere", "branche_voile_perdu",
                "Voile Perdu : reveler puis lire la pierre", 60f,
                "Pierre runique du voile (pocket gate brume)",
                E(ActionPuzzleT4.RevelerBrume, ElementAubelia.Ombre,
                    "La brume cache la pierre : dissipe-la (ombre) " +
                    "ou attends le vent.",
                    "La pierre apparait dans la brume qui recule."),
                E(ActionPuzzleT4.PousserRocher, ElementAubelia.Terre,
                    "Le socle tourne seulement lesté : bloc sur la plaque.",
                    "Le socle s'aligne, la rune s'ouvre.")),
            P("carriere_plaques", "branche_carriere_adamantite",
                "Carriere : deux blocs, deux plaques", 0f,
                "Veine d'adamantite accessible",
                E(ActionPuzzleT4.PousserRocher, ElementAubelia.Terre,
                    "Premier bloc (65 kg) sur la plaque basse.",
                    "Plaque basse enfoncee sous le poids reel."),
                E(ActionPuzzleT4.PousserRocher, ElementAubelia.Terre,
                    "Deuxieme bloc sur la plaque haute : la grille " +
                    "tient seulement les deux lestées.",
                    "Grille levee par le poids, pas par magie.")),
            P("sanctuaire_sept", "branche_sanctuaire_sept",
                "Sanctuaire des Sept : les quatre accordages", 180f,
                "Relique du Sanctuaire (fin T4, recompense)",
                E(ActionPuzzleT4.Geler, ElementAubelia.Eau,
                    "Rosée d'abord : gele le bassin du sanctuaire.",
                    "Le bassin tient sous tes bottes."),
                E(ActionPuzzleT4.Bruler, ElementAubelia.Feu,
                    "Braise ensuite : les ronces du seuil.",
                    "Le seuil s'ouvre en cendres."),
                E(ActionPuzzleT4.PousserRocher, ElementAubelia.Terre,
                    "Pierre : le bloc du socle central.",
                    "Le socle descend dans la terre."),
                E(ActionPuzzleT4.RevelerBrume, ElementAubelia.Ombre,
                    "Brume enfin : revele ce que l'aube cachait.",
                    "Le Septieme se revele.")),
        };

        static EtapePuzzleT4 E(ActionPuzzleT4 action, ElementAubelia element,
            string indice, string fait)
            => new EtapePuzzleT4 { Action = action, Element = element,
                Indice = indice, Fait = fait };

        static PuzzleT4 P(string id, string carte, string libelle,
            float fenetre, string recompense, params EtapePuzzleT4[] etapes)
            => new PuzzleT4 { Id = id, Carte = carte, Libelle = libelle,
                FenetreSecondes = fenetre, Recompense = recompense,
                Etapes = etapes };

        public static IReadOnlyList<PuzzleT4> Tous => Puzzles;

        public static PuzzleT4 De(string id)
        {
            foreach (var p in Puzzles) if (p.Id == id) return p;
            return null;
        }

        public static string FlagDe(PuzzleT4 puzzle)
            => "puzzle_" + puzzle.Id + "_resolu";

        public static List<string> VerifierCatalogue()
        {
            var problemes = new List<string>();
            var ids = new HashSet<string>();
            foreach (var p in Puzzles)
            {
                if (!ids.Add(p.Id))
                    problemes.Add("Puzzle T4 en double : " + p.Id);
                if (CartesElementairesT4.De(p.Carte) == null)
                    problemes.Add(p.Id + " : carte inconnue " + p.Carte);
                if (p.Etapes == null || p.Etapes.Length < 2)
                    problemes.Add(p.Id + " : un puzzle multi-elements " +
                        "demande au moins 2 etapes.");
                else
                {
                    var elements = new HashSet<ElementAubelia>();
                    foreach (var e in p.Etapes) elements.Add(e.Element);
                    if (elements.Count < 2 && p.Id != "carriere_plaques")
                        problemes.Add(p.Id + " : un seul element, " +
                            "ce n'est pas un puzzle multi-elements.");
                }
            }
            return problemes;
        }
    }

    /// <summary>Sequenceur d'un puzzle pose en scene. Les reactions
    /// physiques elles-memes vivent dans EnvironnementsElementairesT4
    /// / ReactionPhysiqueObjetAubelia ; ici on ordonne, on diagnostique
    /// (mauvais element/ordre = indice, rien ne casse) et on ecrit le
    /// flag propose a la resolution. Fenetre douce : expiration =
    /// retour a l'etape 1 avec message, jamais de punition.</summary>
    public class PuzzleMultiElementsT4 : MonoBehaviour
    {
        [Tooltip("Id du catalogue CataloguePuzzlesT4.")]
        public string puzzleId = "sanctuaire_sept";
        [Tooltip("Objets de recompense actives a la resolution (scene).")]
        public GameObject[] aActiverResolu;

        public PuzzleT4 Puzzle => CataloguePuzzlesT4.De(puzzleId);
        public int EtapeCourante { get; private set; }
        public bool Resolu { get; private set; }
        public event Action<string> Message;
        public event Action<PuzzleT4> ResoluEvenement;

        float _timerFenetre;

        void Start()
        {
            var puzzle = Puzzle;
            if (puzzle != null &&
                RegistreFlagsPhysiqueAudio.Courant.Lire(
                    CataloguePuzzlesT4.FlagDe(puzzle)))
                AppliquerResolu(sansMessage: true);
        }

        void Update()
        {
            var puzzle = Puzzle;
            if (Resolu || puzzle == null || puzzle.FenetreSecondes <= 0f ||
                EtapeCourante == 0) return;
            _timerFenetre -= Time.deltaTime;
            if (_timerFenetre > 0f) return;
            EtapeCourante = 0;
            Message?.Invoke("Le sanctuaire se referme doucement... " +
                puzzle.Etapes[0].Indice);
        }

        /// <summary>Signale une reaction physique accomplie (gate,
        /// objet brule/eteint, plaque enfoncee, vapeur declenchee...).
        /// Retourne true si l'etape attendue tombe.</summary>
        public bool SignalerAction(ActionPuzzleT4 action,
            AccordageAubelia accordage = AccordageAubelia.Aucun)
        {
            var puzzle = Puzzle;
            if (puzzle == null || Resolu) return false;
            var etape = puzzle.Etapes[EtapeCourante];
            if (action != etape.Action)
            {
                Message?.Invoke(etape.Indice);
                return false;
            }
            // Diagnostic element : l'action physique prime (torche,
            // seau d'eau, bloc pousse comptent), l'accordage faux
            // donne seulement l'indice, il ne bloque pas la physique.
            var elementPorte = ElementsAccordagesAubelia.ElementDe(accordage);
            if (accordage != AccordageAubelia.Aucun &&
                elementPorte != etape.Element &&
                etape.Action != ActionPuzzleT4.PousserRocher &&
                etape.Action != ActionPuzzleT4.TenirVent)
                Message?.Invoke(etape.Indice);
            Message?.Invoke(etape.Fait);
            EtapeCourante++;
            if (EtapeCourante == 1 && puzzle.FenetreSecondes > 0f)
                _timerFenetre = puzzle.FenetreSecondes;
            if (EtapeCourante >= puzzle.Etapes.Length)
                AppliquerResolu(sansMessage: false);
            return true;
        }

        void AppliquerResolu(bool sansMessage)
        {
            Resolu = true;
            var puzzle = Puzzle;
            if (puzzle == null) return;
            RegistreFlagsPhysiqueAudio.Courant.Ecrire(
                CataloguePuzzlesT4.FlagDe(puzzle), true);
            if (aActiverResolu != null)
                foreach (var go in aActiverResolu)
                    if (go != null) go.SetActive(true);
            if (!sansMessage)
                Message?.Invoke(puzzle.Libelle + " — resolu. " +
                    puzzle.Recompense + ".");
            ResoluEvenement?.Invoke(puzzle);
        }

        public List<string> Verifier()
        {
            var problemes = new List<string>();
            if (Puzzle == null)
                problemes.Add("puzzleId inconnu : " + puzzleId);
            return problemes;
        }
    }
}
