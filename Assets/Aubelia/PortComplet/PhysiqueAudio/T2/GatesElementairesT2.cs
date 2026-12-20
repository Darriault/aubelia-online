// Aubelia Online — Port complet T2, lot Physique/Elements/Son.
// Gates elementaires niveau 8 des zones T2 (foret) : ronces de feu
// (braise), rocher de terre (pierre), passage de brume (brume), glace
// d'eau sur la riviere (rosee). La mecanique existe deja
// (PorteElementaireAubelia : 6 etapes x 0,34 s, mauvais element = indice
// sans rien casser, flag exact Godot, colliders coupes a la fin) ; ce
// fichier catalogue les 7 portes T2 (4 prototypes foret + 3 poches
// avancees), decrit le branchement physique de chacune et verifie les
// etapes visuelles posees par la scene.
// Art EXISTANT a reutiliser (aucun design par code, rien regenere ici) :
// - frames Godot assets/elements-env/{glace,rocher,ronces,brume}_1..6.png
//   (24 images, sequence de reference 6 etapes) ;
// - planches peintes mmorpg-art/elements-environnement-20261215/
//   (riviere gelee, rocher terre, ronces feu, brume passage) ;
// - GIF de validation mmorpg-captures/aubelia-elements-env-*-1055.gif.
// En 3D, chaque etape = image/modele de scene au niveau des references
// (RO3/Corepunk), pose par le lot Monde ; ce lot ne dessine rien.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.PhysiqueAudio.T1;

namespace Aubelia.PortComplet.PhysiqueAudio.T2
{
    [Serializable]
    public sealed class GateT2
    {
        public string Flag;                    // cle Godot exacte, jamais renommee
        public TypePorteElementaire Type;
        public int NiveauRecommande;           // poche avancee ou 8 (deblocage)
        public string Libelle;
        public string BranchementPhysique;     // quoi activer/desactiver
        public string ArtExistant;             // frames/planche a porter en scene
        public string SonOuverture;            // reel / repli / silencieux nomme
    }

    public static class GatesElementairesT2
    {
        public const int NiveauDeblocage = ElementsAccordagesAubelia.NiveauDeblocageAccordage;
        public const int PalierLameMinimum = ElementsAccordagesAubelia.PalierLameMinimumAccordage;
        public const int Etapes = ElementsAccordagesAubelia.NombreFramesOuverture;
        public const float DureeParEtape = ElementsAccordagesAubelia.DureeFrameOuverture;

        static readonly GateT2[] Gates =
        {
            new GateT2 { Flag = "element_env_glace", Type = TypePorteElementaire.Glace,
                NiveauRecommande = 8,
                Libelle = "Pont de glace sur la riviere de foret (sortie Val de Givre)",
                BranchementPhysique = "aActiver : pontGlace (SurfaceAuSol Glace, " +
                    "glisse reelle) via RiviereForetT2.Geler() ; aDesactiver : " +
                    "zone d'eau du segment gele. Traversee glissante, pas un sol normal.",
                ArtExistant = "glace_1..6.png + planche riviere-gelee",
                SonOuverture = "physique/gel SILENCIEUX (aucun craquement reel " +
                    "dans les 62 clips) + pas glace repli gravier sur le pont" },
            new GateT2 { Flag = "element_env_ronces", Type = TypePorteElementaire.Ronces,
                NiveauRecommande = 8,
                Libelle = "Ronces de feu de la foret",
                BranchementPhysique = "Pendant l'ouverture : BraisesCrypteT2 " +
                    "temporaire sur les ronces (6 PV/s si on fonce dedans) ; " +
                    "apres : colliders coupes, cendres = surface Terre, passage libre.",
                ArtExistant = "ronces_1..6.png + planche ronces-feu",
                SonOuverture = "emetteur reel amb_feu pendant les 6 etapes " +
                    "(DirecteurAudioT2.PorteOuverture), pas un one-shot invente" },
            new GateT2 { Flag = "element_env_rocher", Type = TypePorteElementaire.Rocher,
                NiveauRecommande = 8,
                Libelle = "Rocher de terre qui bouche le sentier",
                BranchementPhysique = "aActiver : marche de pierre (surface " +
                    "Pierre, montee reelle) ; le rocher abaisse reste un collider " +
                    "franchissable, jamais un trou dans le sol.",
                ArtExistant = "rocher_1..6.png + planche rocher-terre",
                SonOuverture = "impact lourd reel cbt_impact_lourd a la pose " +
                    "finale (repli nomme, pas un son de terre dedie)" },
            new GateT2 { Flag = "element_env_brume", Type = TypePorteElementaire.Brume,
                NiveauRecommande = 8,
                Libelle = "Passage de brume vers la pierre runique",
                BranchementPhysique = "aDesactiver : ZoneBrumeT2.Dissiper() " +
                    "(camouflage/regen termines) ; aActiver : pierre runique " +
                    "(collider statique + interaction quete).",
                ArtExistant = "brume_1..6.png + planche brume-passage",
                SonOuverture = "nappe repli amb_vent bas qui retombe " +
                    "(DirecteurAudioT2), dissipation dediee manquante nommee" },
            new GateT2 { Flag = "foret_gate_ronces", Type = TypePorteElementaire.Ronces,
                NiveauRecommande = 18,
                Libelle = "Clairiere des braises (poche niv. 18)",
                BranchementPhysique = "Comme element_env_ronces + zone de " +
                    "braises permanente dans la clairiere (BraisesCrypteT2).",
                ArtExistant = "ronces_1..6.png (meme sequence, art de scene adapte)",
                SonOuverture = "amb_feu reel (emetteur clairiere + ouverture)" },
            new GateT2 { Flag = "foret_gate_rocher", Type = TypePorteElementaire.Rocher,
                NiveauRecommande = 20,
                Libelle = "Hautes roches (poche niv. 20, vers les falaises)",
                BranchementPhysique = "Marche de pierre + couloir de vent " +
                    "FalaisesT2 derriere : le vent se decouvre apres la gate.",
                ArtExistant = "rocher_1..6.png",
                SonOuverture = "impact lourd reel + vent falaises en nappe" },
            new GateT2 { Flag = "foret_gate_brume", Type = TypePorteElementaire.Brume,
                NiveauRecommande = 22,
                Libelle = "Marais de brume (poche niv. 22)",
                BranchementPhysique = "ZoneBrumeT2 dense (0,8) + boue de " +
                    "berge (x0,45) : lent et cache, monstres perdent le joueur.",
                ArtExistant = "brume_1..6.png",
                SonOuverture = "amb_vent repli + grillons nuit reels" },
        };

        public static IReadOnlyList<GateT2> Toutes => Gates;

        public static GateT2 De(string flag)
        {
            foreach (var g in Gates) if (g.Flag == flag) return g;
            return null;
        }

        /// <summary>
        /// Branche une porte de scene sur le catalogue T2 : type, flag exact
        /// et libelle imposes ; les etapes/colliders restent poses par la
        /// scene. Retourne les problemes (vide = pret a jouer).
        /// </summary>
        public static List<string> ConfigurerPorte(PorteElementaireAubelia porte,
            string flag)
        {
            var problemes = new List<string>();
            var gate = De(flag);
            if (porte == null) { problemes.Add("porte null"); return problemes; }
            if (gate == null)
            {
                problemes.Add("Flag hors catalogue T2 : " + flag +
                    " (verifier le catalogue 14 portes avant d'inventer).");
                return problemes;
            }
            porte.type = gate.Type;
            porte.flag = gate.Flag;
            porte.libelle = gate.Libelle;
            problemes.AddRange(VerifierEtapes(porte, gate));
            return problemes;
        }

        /// <summary>
        /// Les 6 etapes visuelles doivent exister en scene (art reel) :
        /// etape 1 fermee, 6 ouverte, rythme 0,34 s comme Godot.
        /// </summary>
        public static List<string> VerifierEtapes(PorteElementaireAubelia porte,
            GateT2 gate)
        {
            var problemes = new List<string>();
            if (porte.etapesVisuelles == null ||
                porte.etapesVisuelles.Length != Etapes)
                problemes.Add(gate.Flag + " : " +
                    (porte.etapesVisuelles == null ? 0 : porte.etapesVisuelles.Length) +
                    " etape(s) visuelle(s) au lieu de " + Etapes +
                    " (art existant : " + gate.ArtExistant + ").");
            else
                for (int i = 0; i < Etapes; i++)
                    if (porte.etapesVisuelles[i] == null)
                        problemes.Add(gate.Flag + " : etape " + (i + 1) + " vide.");
            if (porte.collidersObstacle == null || porte.collidersObstacle.Length == 0)
                problemes.Add(gate.Flag + " : aucun collider d'obstacle " +
                    "(la gate serait traversable fermee, illogique).");
            return problemes;
        }

        /// <summary>
        /// Diagnostic niveau 8 complet avant interaction : accordage pret
        /// (quete + palier, PreparationElementsT1) ET bon element pour
        /// cette gate. Mauvais element = indice Godot, rien ne casse.
        /// </summary>
        public static bool PeutOuvrir(GateT2 gate, int niveauJoueur, int palierLame,
            AccordageAubelia accordage, out string raison)
        {
            if (gate == null) { raison = "Gate inconnue."; return false; }
            if (!PreparationElementsT1.AccordagePret(niveauJoueur, palierLame,
                    accordage, out raison))
                return false;
            var definition = ElementsAccordagesAubelia.DefinitionDe(gate.Type);
            if (ElementsAccordagesAubelia.ElementDe(accordage) !=
                definition.ElementRequis)
            {
                raison = definition.Indice;
                return false;
            }
            raison = definition.Invite;
            return true;
        }

        /// <summary>Coherence catalogue T2 vs catalogue 14 portes Godot.</summary>
        public static List<string> VerifierCatalogue()
        {
            var problemes = new List<string>();
            var flags = new HashSet<string>();
            foreach (var gate in Gates)
            {
                if (!flags.Add(gate.Flag))
                    problemes.Add("Flag T2 en double : " + gate.Flag);
                bool trouve = false;
                foreach (var entree in ElementsAccordagesAubelia.CataloguePortes)
                    if (entree.Flag == gate.Flag)
                    {
                        trouve = true;
                        if (entree.Type != gate.Type)
                            problemes.Add(gate.Flag + " : type T2 " + gate.Type +
                                " != catalogue " + entree.Type);
                    }
                if (!trouve)
                    problemes.Add(gate.Flag + " absent du catalogue 14 portes Godot.");
            }
            return problemes;
        }
    }
}
