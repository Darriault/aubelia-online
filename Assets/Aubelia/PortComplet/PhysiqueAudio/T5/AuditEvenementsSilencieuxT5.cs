// Aubelia Online — Port complet T5 FINAL, lot Physique/Elements/Son.
// Audit de TOUS les evenements silencieux, toutes zones (ville/Abords
// T1, foret/falaises/crypte T2, mines T3, elementaire 6+12 T4,
// donjons/endgame T5), sur la banque de 78 clips reels (62 T5 +
// 16 sorts/arc/caverne Art P1 du 15 dec. 2026).
// Regle Dave : sons reels seulement, aucun synthetise, aucun repli
// qui ment (un son d'epee n'est pas un sort de glace, un clic UI
// n'est pas un saut). Trois dispositions honnetes, rien d'autre :
// - RepliReelBranche : un evenement reel voisin existe deja dans
//   CarteEvenementsAudioAubelia et DirecteurAudioT5 le joue vraiment
//   (ex. impact centre cible pendant qu'un sort reste silencieux).
// - SilenceAssume : aucun clip reel honnete ; on se tait, nomme ici,
//   priorite d'enregistrement/licence CC0/CC BY donnee.
// - DedieReel : l'evenement a deja son clip reel (rappel de couverture).
// Cet audit ne cree aucun clip et ne touche pas la carte T0-T4.
using System.Collections.Generic;

namespace Aubelia.PortComplet.PhysiqueAudio.T5
{
    public enum DispositionAudioT5
    {
        DedieReel,        // clip reel dedie deja branche
        RepliReelBranche, // repli reel honnete, joue par DirecteurAudioT5
        SilenceAssume     // aucun clip honnete : silence nomme, a enregistrer
    }

    public enum PrioriteEnregistrementT5 { P0, P1, P2, Aucune }

    [System.Serializable]
    public sealed class EntreeAuditAudioT5
    {
        public string Id;                 // ex. "sort/elementaire"
        public string Zone;               // zone(s) concernees, texte libre
        public DispositionAudioT5 Disposition;
        public string EvenementRepli;     // id carte joue, "" si silence/dedie
        public float VolumeRepli;         // multiplicateur du repli 0..1
        public PrioriteEnregistrementT5 Priorite;
        public string Note;               // pourquoi, et quoi enregistrer
    }

    public static class AuditEvenementsSilencieuxT5
    {
        static EntreeAuditAudioT5 E(string id, string zone,
            DispositionAudioT5 disposition, string repli, float volume,
            PrioriteEnregistrementT5 priorite, string note)
            => new EntreeAuditAudioT5
            {
                Id = id, Zone = zone, Disposition = disposition,
                EvenementRepli = repli, VolumeRepli = volume,
                Priorite = priorite, Note = note
            };

        static readonly DispositionAudioT5 Repli = DispositionAudioT5.RepliReelBranche;
        static readonly DispositionAudioT5 Silence = DispositionAudioT5.SilenceAssume;
        static readonly DispositionAudioT5 Dedie = DispositionAudioT5.DedieReel;
        static readonly PrioriteEnregistrementT5 Aucune =
            PrioriteEnregistrementT5.Aucune;
        static readonly PrioriteEnregistrementT5 P0 = PrioriteEnregistrementT5.P0;
        static readonly PrioriteEnregistrementT5 P1 = PrioriteEnregistrementT5.P1;
        static readonly PrioriteEnregistrementT5 P2 = PrioriteEnregistrementT5.P2;

        // Audit final deduplique : les listes SilencieuxT1..T4 se
        // recouvrent (gel, lave, cris de boss, musiques de biome
        // reviennent a chaque tranche) ; ici chaque trou n'apparait
        // qu'une fois, avec sa disposition T5 et son repli branche.
        public static IReadOnlyList<EntreeAuditAudioT5> Entrees { get; } =
            new List<EntreeAuditAudioT5>
        {
            // ---- Combat / sorts : P0 ferme par Art P1 (15 dec. 2026).
            E("sort/elementaire", "toutes zones, 13 classes", Dedie, "", 0f, Aucune,
                "Banque de sorts reelle CC0 branchee par element " +
                "(sort/feu, glace, foudre, terre, eau, vent, nature, soin, " +
                "lumiere, bouclier, rune, ultime, echo) : vrais " +
                "enregistrements de chaque matiere, aucun synthetise. " +
                "Balayage lanceur + impact centre cible reels en plus."),
            E("sort/ombre", "passeur d'ombres, sorts d'ombre", Silence, "", 0f, P1,
                "Aucun enregistrement reel honnete ne sonne l'ombre : " +
                "silence assume, impact reel centre cible a cote. Ne " +
                "jamais deguiser un vent ou un clic en ombre."),
            E("combat/arc", "chasseur/fauconnier, toutes zones", Dedie, "", 0f, Aucune,
                "Arc reel decoche (2 variantes CC0) sur le lanceur, " +
                "impact reel sur la cible."),
            E("combat/cris-boss", "boss T1-T5, donjons, endgame", Repli,
                "combat/impact-critique", 0.8f, P1,
                "Aucun cri de monstre reel : impact lourd + mort reels " +
                "branches, le cri lui-meme reste silencieux."),
            E("combat/degats-recus-joueur", "toutes zones", Repli,
                "combat/degats-recus", 1f, P2,
                "Impact mou reel dedie ; voix de douleur a enregistrer si voulu."),

            // ---- Physique personnage.
            E("physique/saut", "toutes zones", Silence, "", 0f, P1,
                "Aucun effort/saut reel ; jamais un clic UI deguise. " +
                "L'atterrissage, lui, sonne (pas de la surface reelle)."),
            E("physique/atterrissage", "toutes zones", Repli,
                "physique/atterrissage", 1f, P2,
                "Pas reel de la surface, volume selon vitesse d'impact."),
            E("physique/brulure", "braise/lave/ronces T2-T5", Silence, "", 0f, P1,
                "Pas de sifflement de brulure reel ; emetteur amb_feu reel " +
                "et degats visibles portent l'information."),
            E("physique/gel-glaces", "hiver/mines/donjons glace", Repli,
                "sort/glace", 0.6f, P2,
                "Craquement de glace reel branche (Art P1) ; gel qui " +
                "prend en continu reste a enregistrer."),
            E("physique/entree-eau-gerbe", "fontaine/riviere/lacs", Repli,
                "physique/entree-eau", 1f, P2,
                "Pas d'eau reels en repli des eclaboussures synthetisees " +
                "interdites ; grosse gerbe dediee a enregistrer."),
            E("physique/nage-brasse", "riviere/lacs/fontaine", Repli,
                "nage/brasse", 1f, P2,
                "Pas d'eau ralentis reels ; vraie brasse a enregistrer."),
            E("pas/glace-neige-boue-sable", "hiver/foret/marais", Repli,
                "pas/boue-sable-neige", 1f, P1,
                "Replis terre/gravier reels nommes ; pas dedies a enregistrer."),

            // ---- Zones T1/T2.
            E("crypte/nappe-gouttes-echo", "crypte T2", Dedie, "", 0f, Aucune,
                "Gouttes/echo de caverne reels en boucle (amb_caverne, " +
                "Art P1) via nappe/crypte-brume."),
            E("crypte/toile-dechiree", "crypte T2", Silence, "", 0f, P2,
                "Aucun dechirement reel ; le cuir UI mentirait, silence."),
            E("crypte/grille", "crypte/mines/donjons", Repli,
                "monde/porte-batiment", 0.8f, P2,
                "Porte reelle en repli nomme ; grincement de grille a enregistrer."),
            E("foret/abeilles-ruche", "foret T2", Silence, "", 0f, P2,
                "Aucun bourdonnement reel dans les 62 clips."),
            E("foret/branche-craque", "foret T2/T4", Silence, "", 0f, P2,
                "Pas de craquement de bois dedie ; un pas bois mentirait."),
            E("falaises/tonnerre", "falaises T2, meteo", Repli,
                "sort/foudre", 0.7f, P2,
                "Tonnerre reel branche (Art P1) + pluie reelle " +
                "(nappe/pluie) ; roulement lointain dedie a enregistrer."),
            E("falaises/chute-vent", "falaises/cimes", Silence, "", 0f, P2,
                "Nappe vent reelle presente ; one-shot de chute absent."),

            // ---- Mines T3.
            E("mines/nappe-caverne", "mines 1-50 T3", Dedie, "", 0f, Aucune,
                "Gouttes de caverne reelles en boucle sans couture " +
                "(amb_caverne, Art P1) via nappe/mines ; volume bas, " +
                "la galerie reste lisible."),
            E("mines/pioche-metal", "mines, filons", Repli,
                "combat/impact-critique", 0.45f, P1,
                "Impact roche reel en repli nomme ; tintement pioche absent."),
            E("mines/wagonnet-rails", "mines T3", Silence, "", 0f, P1,
                "Aucun roulement metal reel ; les chocs du wagonnet sonnent " +
                "en impact d'objet reel, le roulement se tait."),
            E("mines/ascenseur-chaine", "mines T3", Silence, "", 0f, P2,
                "Aucune chaine/poulie reelle ; arrivee = impact d'objet reel."),
            E("mines/eboulis-gresillement", "mines/falaises/terre T4", Repli,
                "combat/impact-critique", 0.7f, P2,
                "Impacts lourds reels a la chute ; gravier qui tombe absent."),
            E("mines/pas-metal-rails", "mines T3", Repli,
                "pas/pierre", 0.9f, P2,
                "Pas pierre reel en repli nomme sur les rails."),

            // ---- Elementaire T4.
            E("elementaire/lave-bulles", "braise/mines/fournaise", Repli,
                "emetteur/feu", 1f, P1,
                "amb_feu reel en emetteur 3D branche ; bulles de lave absentes."),
            E("elementaire/brume-nappe", "marais de brume/crypte", Repli,
                "nappe/crypte-brume", 1f, P1,
                "Vent tres bas reel en repli nomme ; aucune brume reelle."),
            E("elementaire/ronces-crepitement", "foret profonde", Repli,
                "emetteur/feu", 1f, P2,
                "amb_feu reel seulement ; crepitement de ronces absent."),
            E("elementaire/vapeur-eau-lave", "braise/puzzles T4-T5", Repli,
                "physique/objet-eau", 0.9f, P1,
                "L'eau versee sonne reel ; le sifflement de vapeur se tait."),
            E("elementaire/vent-cime", "cimes/falaises", Repli,
                "nappe/vent", 1f, P2,
                "Nappe vent reelle dont le volume suit les rafales " +
                "physiques ; sifflement de crete absent."),
            E("elementaire/pierre-runique-cristal", "brume/mines/donjons", Silence,
                "", 0f, P2, "Aucun son de cristal reel dans les 62 clips."),
            E("elementaire/plaque-mecanisme", "puzzles/donjons", Repli,
                "combat/impact-critique", 0.35f, P2,
                "Impact roche reel bas en repli nomme ; mecanisme absent."),
            E("elementaire/seau-tonneau", "villages T4", Repli,
                "physique/objet-eau", 1f, P2,
                "Eclaboussure reelle branchee ; tintement metal absent."),
            E("porte/ouverture-elementaire", "14 gates accordage", Repli,
                "porte/ouverture", 1f, P1,
                "Enclume reelle faible assumee ; glace/rocher/ronces/brume " +
                "qui s'ouvrent = priorite d'enregistrement."),

            // ---- Musique : 4 pistes reelles seulement, transitions T5.
            E("musique/biomes", "crypte/mines/6 cartes/branches/donjons", Repli,
                "musique/exploration", 1f, P1,
                "Aucune piste par biome reelle : exploration/ville/auberge " +
                "reelles, silence assume crypte/mines/sanctuaire, combat " +
                "Clash Defiant. Pistes biome a licencier CC BY."),
            E("musique/boss-dediee", "boss toutes zones", Repli,
                "musique/combat", 1f, P1,
                "Clash Defiant reel pour tout boss ; piste boss dediee absente."),
            E("musique/endgame-dediee", "contrats/eveil/sanctuaire", Repli,
                "musique/exploration", 1f, P1,
                "Endgame calme = exploration reelle, endgame combat = " +
                "Clash Defiant ; aucune piste endgame reelle licenciee."),
            E("musique/cinematique-finale", "ouverture finale", Repli,
                "cinematique/bande-son", 1f, P2,
                "Bande-son 100 % clips reels existante ; AAC genere coupe."),

            // ---- Progression / endgame T5.
            E("progression/niveau-evolution-eveil", "niveau/evolution 10/eveil 50",
                Repli, "monde/niveau", 1f, P1,
                "Confirmation reelle en repli nomme ; fanfare reelle a licencier."),
            E("progression/quete-contrat", "quetes/contrats repetables", Repli,
                "monde/quete", 1f, P2,
                "Confirmation + livre/page + pieces reels branches par " +
                "DirecteurAudioT5 ; fanfare de contrat absente."),
            E("progression/forge-plus10", "forge/accordages", Repli,
                "monde/forge-coup", 1f, P2,
                "Enclume reelle dediee ; tintement d'accordage absent."),
            E("donjon/pieges-mecanismes", "4 donjons + sanctuaire", Repli,
                "combat/impact-critique", 0.5f, P1,
                "Plaques/eboulis/flechettes physiques sonnent en impacts " +
                "reels ; mecanismes/chaines/dards dedies absents."),
            E("donjon/ambiance", "donjons endgame", Repli,
                "nappe/mines", 0.8f, P2,
                "Nappe caverne reelle branchee (Art P1) + emetteurs " +
                "feu/eau/forge reels selon l'aile."),
        };

        public static EntreeAuditAudioT5 De(string id)
        {
            foreach (var e in Entrees) if (e.Id == id) return e;
            return null;
        }

        public static int Compter(DispositionAudioT5 disposition)
        {
            int n = 0;
            foreach (var e in Entrees) if (e.Disposition == disposition) n++;
            return n;
        }

        /// <summary>Silencieux finaux dedupliques, tries P0 d'abord.</summary>
        public static List<string> SilencieuxFinaux()
        {
            var liste = new List<string>();
            foreach (var priorite in new[] { P0, P1, P2 })
                foreach (var e in Entrees)
                    if (e.Disposition == Silence && e.Priorite == priorite)
                        liste.Add("[" + priorite + "] " + e.Id + " (" +
                                  e.Zone + ") — " + e.Note);
            return liste;
        }

        /// <summary>Replis reels branches par DirecteurAudioT5.</summary>
        public static List<string> ReplisBranches()
        {
            var liste = new List<string>();
            foreach (var e in Entrees)
                if (e.Disposition == Repli)
                    liste.Add(e.Id + " -> " + e.EvenementRepli +
                              " x" + e.VolumeRepli.ToString("0.00"));
            return liste;
        }

        /// <summary>
        /// Coherence de l'audit : tout repli pointe un evenement reel
        /// de la carte avec clips, tout silence n'a aucun clip deguise,
        /// aucun id en double, priorites presentes. Vide = audit sain.
        /// </summary>
        public static List<string> Verifier()
        {
            var problemes = new List<string>();
            var ids = new HashSet<string>();
            foreach (var e in Entrees)
            {
                if (!ids.Add(e.Id))
                    problemes.Add("Audit T5 : id en double " + e.Id);
                if (e.Disposition == Repli)
                {
                    var ev = CarteEvenementsAudioAubelia.Trouver(e.EvenementRepli);
                    if (ev == null)
                        problemes.Add(e.Id + " : repli inconnu " + e.EvenementRepli);
                    else if (ev.Clips == null || ev.Clips.Length == 0 ||
                             ev.Etat == EtatEvenementAudioAubelia.ManquantAEnregistrer)
                        problemes.Add(e.Id + " : repli sans clip reel " +
                                      e.EvenementRepli);
                    if (e.VolumeRepli <= 0f || e.VolumeRepli > 1f)
                        problemes.Add(e.Id + " : volume repli hors 0..1.");
                }
                if (e.Disposition == Silence &&
                    !string.IsNullOrEmpty(e.EvenementRepli))
                    problemes.Add(e.Id + " : silence avec repli deguise " +
                                  e.EvenementRepli);
                if (e.Disposition != DispositionAudioT5.DedieReel &&
                    e.Priorite == PrioriteEnregistrementT5.Aucune)
                    problemes.Add(e.Id + " : priorite d'enregistrement absente.");
            }
            if (Compter(Silence) == 0)
                problemes.Add("Audit T5 : aucun silencieux, audit incomplet.");
            return problemes;
        }
    }
}
