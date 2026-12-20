// Aubelia Online — Port complet T5 FINAL, lot Physique/Elements/Son.
// Physique/son des donjons et de l'endgame : 4 donjons multi-elements
// (definitions gameplay T4 lues, non modifiees), boss-gates des
// mines 10..50, sanctuaire du Coeur, contrats repetables, eveil 50.
// Chaque lieu declare : objets physiques (presets T5), pieges,
// surfaces/elements reels, contexte musical T5, emetteurs reels,
// silencieux nommes (audit T5). Aucun art cree, aucun son nouveau.
using System.Collections.Generic;

namespace Aubelia.PortComplet.PhysiqueAudio.T5
{
    [System.Serializable]
    public sealed class LieuEndgameT5
    {
        public string Id;
        public string Nom;
        public string ElementPrincipal;
        public ContexteMusiqueT5 Calme;
        public TypeObjetT5[] Objets;
        public TypePiegeT5[] Pieges;
        public string[] Emetteurs;      // evenements carte reels
        public string[] Silencieux;     // ids audit T5
        public string Note;
    }

    public static class DonjonsPhysiqueT5
    {
        public static IReadOnlyList<LieuEndgameT5> Lieux { get; } =
            new List<LieuEndgameT5>
        {
            L("donjon_tombe_tailleur", "Tombe du Tailleur", "terre",
                ContexteMusiqueT5.Silence,
                new[] { TypeObjetT5.DalleTombe, TypeObjetT5.BlocSanctuaire,
                        TypeObjetT5.UrneCendre, TypeObjetT5.TorcheMurale },
                new[] { TypePiegeT5.PlaquePoids, TypePiegeT5.RocherChute,
                        TypePiegeT5.Dards },
                new[] { "emetteur/feu" },
                new[] { "donjon/ambiance", "donjon/pieges-mecanismes",
                        "elementaire/pierre-runique-cristal" },
                "Silence de galerie assume, torches amb_feu reelles, " +
                "boss = Clash Defiant immediat."),
            L("donjon_carriere", "Carriere d'Adamantite", "terre",
                ContexteMusiqueT5.Silence,
                new[] { TypeObjetT5.BlocAdamantite, TypeObjetT5.EclatCristal,
                        TypeObjetT5.CaisseRavitaillement,
                        TypeObjetT5.ChainePontLevis },
                new[] { TypePiegeT5.RocherChute, TypePiegeT5.Herse },
                new[] { "emetteur/forge" },
                new[] { "mines/pioche-metal", "mines/wagonnet-rails",
                        "donjon/ambiance" },
                "Adamantite T5 jamais en vente ; pioche = impact roche " +
                "reel en repli, wagonnet silencieux nomme."),
            L("donjon_fournaise", "Fournaise Ancienne", "feu",
                ContexteMusiqueT5.Silence,
                new[] { TypeObjetT5.TonneauHuile, TypeObjetT5.BarilPoudreNoire,
                        TypeObjetT5.BraseroDonjon, TypeObjetT5.UrneCendre },
                new[] { TypePiegeT5.PlaquePoids, TypePiegeT5.Herse },
                new[] { "emetteur/feu", "emetteur/forge" },
                new[] { "elementaire/lave-bulles",
                        "elementaire/vapeur-eau-lave", "physique/brulure" },
                "Huile/poudre inflammables reelles, lave 18 PV/s moteur, " +
                "vapeur = eau reelle + silence du sifflement."),
            L("donjon_champs_cendre", "Champs de Cendre", "feu",
                ContexteMusiqueT5.Exploration,
                new[] { TypeObjetT5.UrneCendre, TypeObjetT5.SacButin,
                        TypeObjetT5.CoffreContrat, TypeObjetT5.BraseroDonjon },
                new[] { TypePiegeT5.Dards, TypePiegeT5.PlaquePoids },
                new[] { "emetteur/feu", "nappe/vent" },
                new[] { "elementaire/ronces-crepitement", "pas/glace-neige-boue-sable" },
                "Exterieur : exploration reelle, vent reel, cendre chaude " +
                "6 PV/s (surface T4)."),
            L("mines_boss_gates", "Mines, boss-gates 10-50", "terre",
                ContexteMusiqueT5.Silence,
                new[] { TypeObjetT5.GrilleHerse, TypeObjetT5.RocherChute,
                        TypeObjetT5.TorcheMurale, TypeObjetT5.CoffreContrat },
                new[] { TypePiegeT5.Herse, TypePiegeT5.RocherChute },
                new[] { "emetteur/feu" },
                new[] { "mines/nappe-caverne", "mines/ascenseur-chaine",
                        "combat/cris-boss" },
                "Gate tous les 10 etages : silence galerie, boss Clash " +
                "Defiant, sortie lente apres mort."),
            L("sanctuaire_coeur", "Sanctuaire du Coeur / eveil 50", "lumiere",
                ContexteMusiqueT5.Silence,
                new[] { TypeObjetT5.BlocSanctuaire, TypeObjetT5.AutelEveil,
                        TypeObjetT5.EclatCristal, TypeObjetT5.BraseroDonjon },
                new[] { TypePiegeT5.PlaquePoids },
                new[] { "emetteur/feu", "emetteur/riviere" },
                new[] { "musique/endgame-dediee",
                        "progression/niveau-evolution-eveil",
                        "elementaire/pierre-runique-cristal" },
                "Silence musical assume au puzzle/eveil (T4) ; " +
                "confirmation reelle en repli nomme."),
            L("contrats_endgame", "Contrats repetables / chasse-collecte",
                "mixte", ContexteMusiqueT5.EndgameCalme,
                new[] { TypeObjetT5.StelaContrats, TypeObjetT5.CoffreContrat,
                        TypeObjetT5.SacButin, TypeObjetT5.CaisseRavitaillement },
                new TypePiegeT5[0],
                new[] { "emetteur/marche", "emetteur/forge", "emetteur/feu" },
                new[] { "progression/quete-contrat", "musique/endgame-dediee" },
                "Calme = exploration reelle, combat de contrat = Clash " +
                "Defiant apres delai, termine = confirmation + pieces."),
        };

        static LieuEndgameT5 L(string id, string nom, string element,
            ContexteMusiqueT5 calme, TypeObjetT5[] objets,
            TypePiegeT5[] pieges, string[] emetteurs, string[] silencieux,
            string note)
            => new LieuEndgameT5
            {
                Id = id, Nom = nom, ElementPrincipal = element, Calme = calme,
                Objets = objets, Pieges = pieges, Emetteurs = emetteurs,
                Silencieux = silencieux, Note = note
            };

        public static LieuEndgameT5 De(string id)
        {
            foreach (var l in Lieux) if (l.Id == id) return l;
            return null;
        }

        /// <summary>Coherence : emetteurs reels, silencieux audites.</summary>
        public static List<string> VerifierCatalogue()
        {
            var problemes = new List<string>();
            var ids = new HashSet<string>();
            foreach (var l in Lieux)
            {
                if (!ids.Add(l.Id))
                    problemes.Add("Lieu T5 en double : " + l.Id);
                foreach (var emetteur in l.Emetteurs)
                {
                    var ev = CarteEvenementsAudioAubelia.Trouver(emetteur);
                    if (ev == null || ev.Clips.Length == 0)
                        problemes.Add(l.Id + " : emetteur sans clip reel " +
                                      emetteur);
                }
                foreach (var silencieux in l.Silencieux)
                    if (AuditEvenementsSilencieuxT5.De(silencieux) == null)
                        problemes.Add(l.Id + " : silencieux hors audit " +
                                      silencieux);
                if (l.Objets.Length == 0)
                    problemes.Add(l.Id + " : aucun objet physique declare.");
            }
            return problemes;
        }
    }
}
