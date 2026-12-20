// Aubelia Online — Port complet, lot Physique/Elements/Son.
// Carte des evenements audio REELS par zone / action / surface, registre
// des 78 clips existants avec licence et credit, et correspondance des
// 38 sons Godot (sound_manager.gd, 100 % proceduraux la-bas) vers des
// enregistrements reels Unity — ou "manquant a enregistrer" quand aucun
// clip reel honnete n'existe. Regle Dave : aucun son genere par code,
// aucun repli qui ment (un son d'epee n'est pas un son de sort de glace).
// Source licences : Assets/Aubelia/Audio/CREDITS-AUDIO.md (verifie 15 dec.).
using System;
using System.Collections.Generic;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio
{
    public enum LicenceAudioAubelia { CC0, CCBY40 }

    public enum EtatEvenementAudioAubelia
    {
        ReelExistant,        // clip reel dedie, pret a jouer
        RepliReel,           // clip reel voisin, honnete mais pas dedie
        ManquantAEnregistrer // aucun clip reel : silence assume, jamais synthetise
    }

    public enum ZoneAudioAubelia
    {
        Ville, Auberge, Marche, Forge, Fontaine, Interieur,
        Abords, Foret, Riviere, Falaises, Crypte, Mines,
        Hiver, ForetProfonde, Braise, Brume, Pierre, Coeur,
        BrancheElementaire, Combat, Cinematique, Interface
    }

    public enum ActionAudioAubelia
    {
        Musique, AmbianceBoucle, Emetteur3D, Pas, Nage, Glisse,
        Saut, Atterrissage, EntreeEau, SortieEau, Brulure, Gel,
        PorteElementaire, BalayageArme, ImpactCible, DegatsRecus, Mort,
        ForgeCoup, PorteBatiment, Ramassage, Or, Quete, Niveau,
        InterfaceClic, SortElementaire, AmbianceMines
    }

    [Serializable]
    public sealed class ClipReelAubelia
    {
        public string Nom;              // nom Resources/AubeliaAudio sans extension
        public LicenceAudioAubelia Licence;
        public string Auteur;
        public string Source;           // page source / pack
        public bool CreditObligatoire;  // CC BY 4.0 : true (musiques)
    }

    [Serializable]
    public sealed class EvenementAudioAubelia
    {
        public string Id;               // ex. "pas/glace", "zone/fontaine"
        public ZoneAudioAubelia Zone;
        public ActionAudioAubelia Action;
        public string Surface;          // "" ou id TypeSurface / "bois"
        public string[] Clips;          // variantes reelles (tirage aleatoire)
        public bool Boucle;
        public bool Spatial3D;          // true = mono 3D au point du monde
        public float Volume;            // volume de reference 0..1
        public EtatEvenementAudioAubelia Etat;
        public string Note;
    }

    [Serializable]
    public sealed class CorrespondanceSonGodotAubelia
    {
        public string NomGodot;         // sound_manager.gd SOUND_NAMES / ambiances
        public EtatEvenementAudioAubelia Etat;
        public string[] ClipsUnity;     // vide si manquant
        public string Note;
    }

    public static class CarteEvenementsAudioAubelia
    {
        // Clips synthetises interdits de lecture (voir remplacement planifie) :
        // fontaine 6 WAV + anciens placeholders retires. Jamais dans la carte.
        public static readonly string[] ClipsSynthetisesInterdits =
        {
            "fontaine_boucle", "eclaboussure_1", "eclaboussure_2", "eclaboussure_3",
            "patauge_1", "patauge_2"
        };

        static string[] Variantes(string prefixe, int nombre)
        {
            var noms = new string[nombre];
            for (int i = 0; i < nombre; i++) noms[i] = prefixe + "_" + (i + 1);
            return noms;
        }

        // ------------------------------------------------------------ Registre
        // 78 clips reels : 4 musiques CC BY + 44 Freesound CC0 (9 ambiances,
        // 16 pas, 3 combat, 16 sorts/arc/caverne Art P1 15 dec.) + 30 Kenney
        // CC0 (8 pas bois/pierre, 10 combat, 12 interface). Compte verifie
        // par Verifier() et l'audit disque.
        public static IReadOnlyList<ClipReelAubelia> RegistreClips { get; } = ConstruireRegistre();

        static List<ClipReelAubelia> ConstruireRegistre()
        {
            var r = new List<ClipReelAubelia>();
            void Ajout(string nom, LicenceAudioAubelia licence, string auteur, string source)
                => r.Add(new ClipReelAubelia
                {
                    Nom = nom, Licence = licence, Auteur = auteur, Source = source,
                    CreditObligatoire = licence == LicenceAudioAubelia.CCBY40
                });
            void Famille(string prefixe, int nombre, string auteur, string source)
            {
                foreach (var nom in Variantes(prefixe, nombre))
                    Ajout(nom, LicenceAudioAubelia.CC0, auteur, source);
            }

            // Musique — Kevin MacLeod, CC BY 4.0, credit obligatoire par piste.
            Ajout("mus_ville_village-consort", LicenceAudioAubelia.CCBY40,
                "Kevin MacLeod", "incompetech.com — Village Consort (ISRC USUAN1700007)");
            Ajout("mus_exploration_pippin", LicenceAudioAubelia.CCBY40,
                "Kevin MacLeod", "incompetech.com — Pippin the Hunchback (ISRC USUAN1400005)");
            Ajout("mus_auberge_teller-of-the-tales", LicenceAudioAubelia.CCBY40,
                "Kevin MacLeod", "incompetech.com — Teller of the Tales (ISRC USUAN1400020)");
            Ajout("mus_combat_clash-defiant", LicenceAudioAubelia.CCBY40,
                "Kevin MacLeod", "incompetech.com — Clash Defiant (ISRC USUAN1600003)");

            // Ambiances — Freesound CC0, enregistrements de terrain reels.
            Ajout("amb_fontaine", LicenceAudioAubelia.CC0, "mhtaylor67",
                "freesound.org/people/mhtaylor67/sounds/236980 — Constant Fountain");
            Ajout("amb_riviere", LicenceAudioAubelia.CC0, "Pfannkuchn",
                "freesound.org/people/Pfannkuchn/sounds/459407 — Small River 1");
            Ajout("amb_forge", LicenceAudioAubelia.CC0, "bruno.auzet",
                "freesound.org/people/bruno.auzet/sounds/640197 — blacksmith (Schoeps ORTF)");
            Ajout("amb_marche", LicenceAudioAubelia.CC0, "Sadiquecat",
                "freesound.org/people/Sadiquecat/sounds/704777 — Esperaza market binaural");
            Ajout("amb_feu", LicenceAudioAubelia.CC0, "lurpsis",
                "freesound.org/people/lurpsis/sounds/444127 — Lit Fireplace");
            Ajout("amb_vent", LicenceAudioAubelia.CC0, "MrAuralization",
                "freesound.org/people/MrAuralization/sounds/243617 — Windy forest");
            Ajout("amb_oiseaux", LicenceAudioAubelia.CC0, "BurghRecords",
                "freesound.org/people/BurghRecords/sounds/463903 — Birds In Spring");
            Ajout("amb_grillons", LicenceAudioAubelia.CC0, "PhilllChabbb",
                "freesound.org/people/PhilllChabbb/sounds/245834 — Crickets Night 2");
            Ajout("amb_pluie", LicenceAudioAubelia.CC0, "seth-m",
                "freesound.org/people/seth-m/sounds/270349 — light rain ambience");

            // Pas — Freesound CC0 (decoupes en 4 variantes chacun).
            Famille("pas_herbe", 4, "SilentStrikeZ", "freesound.org/people/SilentStrikeZ/sounds/389625");
            Famille("pas_gravier", 4, "Caitlin_100", "freesound.org/people/Caitlin_100/sounds/365498");
            Famille("pas_terre", 4, "aglinder", "freesound.org/people/aglinder/sounds/264469");
            Famille("pas_eau", 4, "Adielees9", "freesound.org/people/Adielees9/sounds/369580");

            // Combat — Freesound CC0.
            Ajout("cbt_epee_1", LicenceAudioAubelia.CC0, "qubodup",
                "freesound.org/people/qubodup/sounds/60004 — Fast Sword Swing");
            Ajout("cbt_epee_2", LicenceAudioAubelia.CC0, "bolkmar",
                "freesound.org/people/bolkmar/sounds/451127 — Swoosh");
            Ajout("cbt_enclume", LicenceAudioAubelia.CC0, "ldezem",
                "freesound.org/people/ldezem/sounds/386115 — Anvil, forging hot steel");

            // Kenney CC0 — packs officiels kenney.nl (License.txt de chaque pack).
            Famille("pas_bois", 4, "Kenney", "kenney.nl/assets/impact-sounds");
            Famille("pas_pierre", 4, "Kenney", "kenney.nl/assets/impact-sounds");
            Famille("cbt_impact", 3, "Kenney", "kenney.nl/assets/impact-sounds");
            Famille("cbt_impact_lourd", 2, "Kenney", "kenney.nl/assets/impact-sounds");
            Famille("cbt_impact_mou", 2, "Kenney", "kenney.nl/assets/impact-sounds");
            Famille("cbt_lame", 2, "Kenney", "kenney.nl/assets/rpg-audio");
            Ajout("cbt_mort", LicenceAudioAubelia.CC0, "Kenney", "kenney.nl/assets/impact-sounds");
            foreach (var nom in new[]
                     {
                         "ui_clic", "ui_selection", "ui_confirmation", "ui_erreur",
                         "ui_ouvrir", "ui_fermer", "ui_retour"
                     })
                Ajout(nom, LicenceAudioAubelia.CC0, "Kenney", "kenney.nl/assets/interface-sounds");
            foreach (var nom in new[] { "ui_pieces", "ui_page", "ui_livre", "ui_porte", "ui_cuir" })
                Ajout(nom, LicenceAudioAubelia.CC0, "Kenney", "kenney.nl/assets/rpg-audio");

            // Sorts / arc / caverne — Freesound CC0, enregistrements reels
            // (Art P1, 15 dec. 2026 ; aperçus HQ decoupes, aucun synthetise).
            Ajout("cbt_arc_1", LicenceAudioAubelia.CC0, "checholio",
                "freesound.org/people/checholio/sounds/443832 — 42 Disparar Flecha.wav");
            Ajout("cbt_arc_2", LicenceAudioAubelia.CC0, "checholio",
                "freesound.org/people/checholio/sounds/443819 — 40 Soltar Flecha.wav");
            Ajout("sort_feu", LicenceAudioAubelia.CC0, "samararaine",
                "freesound.org/people/samararaine/sounds/186374 — Bonfire Being Lit");
            Ajout("sort_glace", LicenceAudioAubelia.CC0, "j_p_higgins",
                "freesound.org/people/j_p_higgins/sounds/262635 — Ice Crack 1");
            Ajout("sort_foudre", LicenceAudioAubelia.CC0, "kingsrow",
                "freesound.org/people/kingsrow/sounds/361772 — Thunder Crack");
            Ajout("sort_terre", LicenceAudioAubelia.CC0, "uagadugu",
                "freesound.org/people/uagadugu/sounds/222521 — Cracking Earthquake (soil, stone)");
            Ajout("sort_eau", LicenceAudioAubelia.CC0, "AugustSandberg",
                "freesound.org/people/AugustSandberg/sounds/677723 — Water hitting gravel");
            Ajout("sort_vent", LicenceAudioAubelia.CC0, "NIKOKnecht",
                "freesound.org/people/NIKOKnecht/sounds/569109 — A gust of wind");
            Ajout("sort_nature", LicenceAudioAubelia.CC0, "Garuda1982",
                "freesound.org/people/Garuda1982/sounds/575645 — large leaves rustle in the wind");
            Ajout("sort_soin", LicenceAudioAubelia.CC0, "SamuelGremaud",
                "freesound.org/people/SamuelGremaud/sounds/459402 — CHIMES (KOSHI) - 1");
            Ajout("sort_lumiere", LicenceAudioAubelia.CC0, "SamuelGremaud",
                "freesound.org/people/SamuelGremaud/sounds/459402 — CHIMES (KOSHI) - 1 (autre decoupe)");
            Ajout("sort_bouclier", LicenceAudioAubelia.CC0, "marchelonia",
                "freesound.org/people/marchelonia/sounds/588277 — Sword hitting a shield");
            Ajout("sort_rune", LicenceAudioAubelia.CC0, "qubodup",
                "freesound.org/people/qubodup/sounds/743246 — Move Stone Rune 4");
            Ajout("sort_ultime", LicenceAudioAubelia.CC0, "Yin_Yang_Jake007",
                "freesound.org/people/Yin_Yang_Jake007/sounds/415200 — Deep Gong Tolling");
            Ajout("sort_echo", LicenceAudioAubelia.CC0, "mentos987",
                "freesound.org/people/mentos987/sounds/818888 — cave dripping water (goutte)");
            Ajout("amb_caverne", LicenceAudioAubelia.CC0, "mentos987",
                "freesound.org/people/mentos987/sounds/818888 — cave dripping water (boucle)");
            return r;
        }

        /// <summary>Credit CC BY a afficher dans les credits du jeu, par piste.</summary>
        public static string CreditMusique(string nomClip)
        {
            string titre;
            switch (nomClip)
            {
                case "mus_ville_village-consort": titre = "Village Consort"; break;
                case "mus_exploration_pippin": titre = "Pippin the Hunchback"; break;
                case "mus_auberge_teller-of-the-tales": titre = "Teller of the Tales"; break;
                case "mus_combat_clash-defiant": titre = "Clash Defiant"; break;
                default: return "";
            }
            return "Music: \"" + titre + "\" by Kevin MacLeod (incompetech.com)\n" +
                   "Licensed under Creative Commons: By Attribution 4.0 License\n" +
                   "http://creativecommons.org/licenses/by/4.0/";
        }

        // ------------------------------------------------------------ Evenements
        public static IReadOnlyList<EvenementAudioAubelia> Evenements { get; } = ConstruireEvenements();

        static List<EvenementAudioAubelia> ConstruireEvenements()
        {
            var e = new List<EvenementAudioAubelia>();
            void Ev(string id, ZoneAudioAubelia zone, ActionAudioAubelia action,
                string surface, string[] clips, bool boucle, bool spatial, float volume,
                EtatEvenementAudioAubelia etat, string note)
                => e.Add(new EvenementAudioAubelia
                {
                    Id = id, Zone = zone, Action = action, Surface = surface,
                    Clips = clips, Boucle = boucle, Spatial3D = spatial,
                    Volume = volume, Etat = etat, Note = note
                });
            var reel = EtatEvenementAudioAubelia.ReelExistant;
            var repli = EtatEvenementAudioAubelia.RepliReel;
            var manquant = EtatEvenementAudioAubelia.ManquantAEnregistrer;
            string[] aucun = Array.Empty<string>();

            // Musique par zone (fondu croise AubeliaAudio.SetMusic existant).
            Ev("musique/ville", ZoneAudioAubelia.Ville, ActionAudioAubelia.Musique, "",
                new[] { "mus_ville_village-consort" }, true, false, 0.32f, reel, "CC BY, credit obligatoire.");
            Ev("musique/exploration", ZoneAudioAubelia.Abords, ActionAudioAubelia.Musique, "",
                new[] { "mus_exploration_pippin" }, true, false, 0.32f, reel,
                "Abords/foret/falaises/zones elementaires en attendant des pistes par biome.");
            Ev("musique/auberge", ZoneAudioAubelia.Auberge, ActionAudioAubelia.Musique, "",
                new[] { "mus_auberge_teller-of-the-tales" }, true, false, 0.32f, reel, "Interieurs calmes.");
            Ev("musique/combat", ZoneAudioAubelia.Combat, ActionAudioAubelia.Musique, "",
                new[] { "mus_combat_clash-defiant" }, true, false, 0.36f, reel, "Boss/elites, pas chaque slime.");

            // Emetteurs 3D du monde (mono, rolloff logarithmique, occlusion).
            Ev("emetteur/fontaine", ZoneAudioAubelia.Fontaine, ActionAudioAubelia.Emetteur3D, "",
                new[] { "amb_fontaine" }, true, true, 0.75f, reel,
                "Remplace fontaine_boucle.wav synthetise (voir RemplacementAudioSynthetise).");
            Ev("emetteur/riviere", ZoneAudioAubelia.Riviere, ActionAudioAubelia.Emetteur3D, "",
                new[] { "amb_riviere" }, true, true, 0.8f, reel, "Points le long du cours d'eau.");
            Ev("emetteur/forge", ZoneAudioAubelia.Forge, ActionAudioAubelia.Emetteur3D, "",
                new[] { "amb_forge" }, true, true, 1f, reel, "Vrai forgeron enregistre en France.");
            Ev("emetteur/marche", ZoneAudioAubelia.Marche, ActionAudioAubelia.Emetteur3D, "",
                new[] { "amb_marche" }, true, true, 0.55f, reel, "Foule de marche reelle.");
            Ev("emetteur/feu", ZoneAudioAubelia.Ville, ActionAudioAubelia.Emetteur3D, "",
                new[] { "amb_feu" }, true, true, 0.6f, reel,
                "Atre/brasero/zone de braise ; jamais en one-shot de brulure (boucle longue).");

            // Nappes de zone (stereo 2D, fondu selon position/heure/meteo).
            Ev("nappe/vent", ZoneAudioAubelia.Foret, ActionAudioAubelia.AmbianceBoucle, "",
                new[] { "amb_vent" }, true, false, 0.35f, reel, "Plus fort foret/falaises/hiver.");
            Ev("nappe/oiseaux-jour", ZoneAudioAubelia.Abords, ActionAudioAubelia.AmbianceBoucle, "",
                new[] { "amb_oiseaux" }, true, false, 0.4f, reel, "Jour seulement (SpatialAmbience).");
            Ev("nappe/grillons-nuit", ZoneAudioAubelia.Abords, ActionAudioAubelia.AmbianceBoucle, "",
                new[] { "amb_grillons" }, true, false, 0.3f, reel, "Nuit seulement.");
            Ev("nappe/pluie", ZoneAudioAubelia.Abords, ActionAudioAubelia.AmbianceBoucle, "",
                new[] { "amb_pluie" }, true, false, 0.45f, reel, "Meteo (SetRain).");
            Ev("nappe/mines", ZoneAudioAubelia.Mines, ActionAudioAubelia.AmbianceMines, "",
                new[] { "amb_caverne" }, true, false, 0.5f, reel,
                "Gouttes de caverne reelles en boucle sans couture (Art P1) ; " +
                "remplace ambient_mines procedural de Godot.");
            Ev("nappe/crypte-brume", ZoneAudioAubelia.Crypte, ActionAudioAubelia.AmbianceBoucle, "",
                new[] { "amb_caverne" }, true, false, 0.4f, reel,
                "Gouttes/echo de caverne reels (Art P1) ; la brume elle-meme " +
                "reste sans nappe dediee (vent grave en emetteur si pose).");

            // Pas par surface physique reelle (TypeSurface du moteur).
            Ev("pas/herbe", ZoneAudioAubelia.Abords, ActionAudioAubelia.Pas, "Herbe",
                Variantes("pas_herbe", 4), false, true, 0.45f, reel, "");
            Ev("pas/pierre", ZoneAudioAubelia.Ville, ActionAudioAubelia.Pas, "Pierre",
                Variantes("pas_pierre", 4), false, true, 0.45f, reel, "");
            Ev("pas/bois", ZoneAudioAubelia.Interieur, ActionAudioAubelia.Pas, "bois",
                Variantes("pas_bois", 4), false, true, 0.45f, reel,
                "TypeSurface n'a pas Bois : marqueur MarqueurPasBoisAubelia en attendant.");
            Ev("pas/terre", ZoneAudioAubelia.Abords, ActionAudioAubelia.Pas, "Terre",
                Variantes("pas_terre", 4), false, true, 0.45f, reel, "");
            Ev("pas/boue-sable-neige", ZoneAudioAubelia.Foret, ActionAudioAubelia.Pas, "Boue",
                Variantes("pas_terre", 4), false, true, 0.5f, repli,
                "Pas de pas boue/sable/neige dedies : terre en repli, a enregistrer.");
            Ev("pas/glace", ZoneAudioAubelia.Hiver, ActionAudioAubelia.Glisse, "Glace",
                Variantes("pas_gravier", 4), false, true, 0.4f, repli,
                "Gravier en repli (crissement) ; pas de glace dedie a enregistrer.");
            Ev("pas/eau-peu-profonde", ZoneAudioAubelia.Riviere, ActionAudioAubelia.Pas,
                "EauPeuProfonde", Variantes("pas_eau", 4), false, true, 0.5f, reel,
                "Patauge fontaine/riviere : remplace patauge_1/2 synthetises.");
            Ev("nage/brasse", ZoneAudioAubelia.Riviere, ActionAudioAubelia.Nage, "EauProfonde",
                Variantes("pas_eau", 4), false, true, 0.4f, repli,
                "Pas dans l'eau ralentis ; vraie brasse a enregistrer.");
            Ev("pas/feu-lave", ZoneAudioAubelia.Braise, ActionAudioAubelia.Pas, "Feu",
                Variantes("pas_gravier", 4), false, true, 0.45f, repli,
                "Cendre/gravier en repli ; le feu lui-meme = emetteur amb_feu.");

            // Actions physiques du personnage / des objets.
            Ev("physique/saut", ZoneAudioAubelia.Abords, ActionAudioAubelia.Saut, "",
                aucun, false, true, 0f, manquant,
                "Aucun clip d'effort/saut reel : silence (jamais un clic UI deguise).");
            Ev("physique/atterrissage", ZoneAudioAubelia.Abords, ActionAudioAubelia.Atterrissage, "",
                Variantes("pas_terre", 4), false, true, 0.6f, repli,
                "Pas de la surface reelle, volume selon vitesse d'impact.");
            Ev("physique/entree-eau", ZoneAudioAubelia.Fontaine, ActionAudioAubelia.EntreeEau, "",
                Variantes("pas_eau", 4), false, true, 0.8f, repli,
                "Remplace eclaboussure_1..3 synthetises ; grosse gerbe dediee a enregistrer.");
            Ev("physique/sortie-eau", ZoneAudioAubelia.Fontaine, ActionAudioAubelia.SortieEau, "",
                Variantes("pas_eau", 4), false, true, 0.6f, repli, "");
            Ev("physique/brulure", ZoneAudioAubelia.Braise, ActionAudioAubelia.Brulure, "",
                aucun, false, true, 0f, manquant,
                "Pas de sifflement de brulure reel ; degats visibles + emetteur feu suffisent.");
            Ev("physique/gel", ZoneAudioAubelia.Hiver, ActionAudioAubelia.Gel, "",
                aucun, false, true, 0f, manquant, "Craquement de glace a enregistrer.");
            Ev("physique/objet-impact", ZoneAudioAubelia.Ville, ActionAudioAubelia.ImpactCible, "",
                Variantes("cbt_impact_mou", 2), false, true, 0.55f, repli,
                "Chute d'objet/caisse ; volume selon impulsion reelle.");
            Ev("physique/objet-eau", ZoneAudioAubelia.Riviere, ActionAudioAubelia.EntreeEau, "",
                Variantes("pas_eau", 4), false, true, 0.7f, repli, "Objet qui tombe a l'eau.");

            // Portes elementaires : Godot jouait spell_cast procedural.
            Ev("porte/ouverture", ZoneAudioAubelia.Foret, ActionAudioAubelia.PorteElementaire, "",
                new[] { "cbt_enclume" }, false, true, 0.5f, repli,
                "Repli faible assume : aucun son elementaire reel. Priorite d'enregistrement : " +
                "glace qui prend, rocher qui descend, ronces qui flambent, brume qui se dissipe.");
            Ev("porte/refus", ZoneAudioAubelia.Foret, ActionAudioAubelia.PorteElementaire, "",
                new[] { "ui_erreur" }, false, false, 0.5f, repli, "Mauvais element : indice + refus doux.");

            // Combat (regle Dave : balayage sur le lanceur, impact sur la cible).
            Ev("combat/balayage", ZoneAudioAubelia.Combat, ActionAudioAubelia.BalayageArme, "",
                new[] { "cbt_epee_1", "cbt_epee_2", "cbt_lame_1", "cbt_lame_2" },
                false, true, 0.65f, reel, "Sur le lanceur.");
            Ev("combat/impact", ZoneAudioAubelia.Combat, ActionAudioAubelia.ImpactCible, "",
                Variantes("cbt_impact", 3), false, true, 0.7f, reel, "Centre sur la cible.");
            Ev("combat/impact-critique", ZoneAudioAubelia.Combat, ActionAudioAubelia.ImpactCible, "",
                Variantes("cbt_impact_lourd", 2), false, true, 0.9f, reel, "");
            Ev("combat/degats-recus", ZoneAudioAubelia.Combat, ActionAudioAubelia.DegatsRecus, "",
                Variantes("cbt_impact_mou", 2), false, true, 0.6f, reel, "");
            Ev("combat/mort-monstre", ZoneAudioAubelia.Combat, ActionAudioAubelia.Mort, "",
                new[] { "cbt_mort" }, false, true, 0.7f, reel, "");
            // Sorts reels par element (Art P1) : chaque son est le vrai
            // enregistrement de sa matiere. Ombre = silence assume nomme
            // (aucun enregistrement honnete ne sonne l'ombre).
            Ev("combat/arc", ZoneAudioAubelia.Combat, ActionAudioAubelia.BalayageArme, "",
                new[] { "cbt_arc_1", "cbt_arc_2" }, false, true, 0.7f, reel,
                "Arc reel decoche, sur le lanceur ; impact reel sur la cible.");
            Ev("sort/feu", ZoneAudioAubelia.Combat, ActionAudioAubelia.SortElementaire, "",
                new[] { "sort_feu" }, false, true, 0.75f, reel, "Feu de camp reel qu'on allume.");
            Ev("sort/glace", ZoneAudioAubelia.Combat, ActionAudioAubelia.SortElementaire, "",
                new[] { "sort_glace" }, false, true, 0.7f, reel, "Glace reelle qui craque.");
            Ev("sort/foudre", ZoneAudioAubelia.Combat, ActionAudioAubelia.SortElementaire, "",
                new[] { "sort_foudre" }, false, true, 0.8f, reel, "Tonnerre reel, craquement proche.");
            Ev("sort/terre", ZoneAudioAubelia.Combat, ActionAudioAubelia.SortElementaire, "",
                new[] { "sort_terre" }, false, true, 0.75f, reel, "Sol/pierre reels qui craquent.");
            Ev("sort/eau", ZoneAudioAubelia.Combat, ActionAudioAubelia.SortElementaire, "",
                new[] { "sort_eau" }, false, true, 0.65f, reel, "Eau reelle sur gravier.");
            Ev("sort/vent", ZoneAudioAubelia.Combat, ActionAudioAubelia.SortElementaire, "",
                new[] { "sort_vent" }, false, true, 0.7f, reel, "Rafale de vent reelle.");
            Ev("sort/nature", ZoneAudioAubelia.Combat, ActionAudioAubelia.SortElementaire, "",
                new[] { "sort_nature" }, false, true, 0.6f, reel, "Feuilles reelles dans le vent.");
            Ev("sort/soin", ZoneAudioAubelia.Combat, ActionAudioAubelia.SortElementaire, "",
                new[] { "sort_soin" }, false, true, 0.65f, reel, "Carillons Koshi reels.");
            Ev("sort/lumiere", ZoneAudioAubelia.Combat, ActionAudioAubelia.SortElementaire, "",
                new[] { "sort_lumiere" }, false, true, 0.65f, reel, "Carillons Koshi reels, autre decoupe.");
            Ev("sort/bouclier", ZoneAudioAubelia.Combat, ActionAudioAubelia.SortElementaire, "",
                new[] { "sort_bouclier" }, false, true, 0.7f, reel, "Epee reelle sur bouclier reel.");
            Ev("sort/rune", ZoneAudioAubelia.Combat, ActionAudioAubelia.SortElementaire, "",
                new[] { "sort_rune" }, false, true, 0.65f, reel, "Pierre de rune reelle deplacee.");
            Ev("sort/ultime", ZoneAudioAubelia.Combat, ActionAudioAubelia.SortElementaire, "",
                new[] { "sort_ultime" }, false, true, 0.8f, reel, "Gong reel profond.");
            Ev("sort/echo", ZoneAudioAubelia.Combat, ActionAudioAubelia.SortElementaire, "",
                new[] { "sort_echo" }, false, true, 0.6f, reel, "Goutte de caverne reelle en echo.");
            Ev("sort/elementaire", ZoneAudioAubelia.Combat, ActionAudioAubelia.SortElementaire, "",
                new[] { "sort_feu", "sort_glace", "sort_foudre", "sort_terre",
                        "sort_eau", "sort_vent", "sort_nature" },
                false, true, 0.7f, repli,
                "Parapluie de repli seulement : preferer sort/<element> dedie. " +
                "Ombre silencieuse nommee, jamais un son deguise.");

            // Monde / interface.
            Ev("monde/forge-coup", ZoneAudioAubelia.Forge, ActionAudioAubelia.ForgeCoup, "",
                new[] { "cbt_enclume" }, false, true, 0.8f, reel, "Accordage, amelioration +10.");
            Ev("monde/porte-batiment", ZoneAudioAubelia.Ville, ActionAudioAubelia.PorteBatiment, "",
                new[] { "ui_porte" }, false, true, 0.7f, reel, "");
            Ev("monde/ramassage", ZoneAudioAubelia.Abords, ActionAudioAubelia.Ramassage, "",
                new[] { "ui_cuir" }, false, true, 0.6f, repli, "Cuir/sac en repli de ramassage.");
            Ev("monde/or", ZoneAudioAubelia.Ville, ActionAudioAubelia.Or, "",
                new[] { "ui_pieces" }, false, false, 0.7f, reel, "");
            Ev("monde/quete", ZoneAudioAubelia.Ville, ActionAudioAubelia.Quete, "",
                new[] { "ui_confirmation" }, false, false, 0.7f, repli,
                "Acceptation/validation ; fanfare de quete reelle a licencier.");
            Ev("monde/niveau", ZoneAudioAubelia.Abords, ActionAudioAubelia.Niveau, "",
                new[] { "ui_confirmation" }, false, false, 0.8f, repli,
                "Level up/evolution Godot proceduraux : repli assume, a remplacer.");
            Ev("ui/clic", ZoneAudioAubelia.Interface, ActionAudioAubelia.InterfaceClic, "",
                new[] { "ui_clic", "ui_selection" }, false, false, 0.8f, reel, "");
            Ev("ui/fenetre", ZoneAudioAubelia.Interface, ActionAudioAubelia.InterfaceClic, "",
                new[] { "ui_ouvrir", "ui_fermer", "ui_retour" }, false, false, 0.8f, reel, "");
            Ev("ui/livre", ZoneAudioAubelia.Interface, ActionAudioAubelia.InterfaceClic, "",
                new[] { "ui_livre", "ui_page" }, false, false, 0.8f, reel, "Livre de quetes.");
            Ev("cinematique/bande-son", ZoneAudioAubelia.Cinematique, ActionAudioAubelia.Musique, "",
                new[] { "mus_combat_clash-defiant", "mus_exploration_pippin", "amb_vent",
                        "amb_oiseaux", "amb_riviere", "amb_feu", "cbt_epee_1", "cbt_impact_1" },
                false, false, 0.8f, repli,
                "Audio AAC genere du mp4 coupe ; bande-son 100 % clips reels " +
                "(BandeSonCinematiqueReelleAubelia).");
            return e;
        }

        /// <summary>Evenement de pas pour une surface physique reelle.</summary>
        public static EvenementAudioAubelia EvenementPas(TypeSurface surface, bool solBois)
        {
            if (solBois) return Trouver("pas/bois");
            switch (surface)
            {
                case TypeSurface.Pierre: return Trouver("pas/pierre");
                case TypeSurface.Terre: return Trouver("pas/terre");
                case TypeSurface.Boue:
                case TypeSurface.Sable:
                case TypeSurface.Neige: return Trouver("pas/boue-sable-neige");
                case TypeSurface.Glace: return Trouver("pas/glace");
                case TypeSurface.EauPeuProfonde: return Trouver("pas/eau-peu-profonde");
                case TypeSurface.EauProfonde: return Trouver("nage/brasse");
                case TypeSurface.Feu:
                case TypeSurface.Lave: return Trouver("pas/feu-lave");
                default: return Trouver("pas/herbe");
            }
        }

        public static EvenementAudioAubelia Trouver(string id)
        {
            foreach (var ev in Evenements)
                if (ev.Id == id) return ev;
            return null;
        }

        // ------------------------------------------------- Correspondance Godot
        // 38 noms SOUND_NAMES + 2 ambiances de sound_manager.gd. Godot charge
        // d'abord assets/audio/<nom>.wav (29 fichiers, eux-memes generes par
        // le chantier de nuit) puis synthetise en code : rien de tout ca ne
        // passe la regle "sons reels seulement" cote Unity.
        public static IReadOnlyList<CorrespondanceSonGodotAubelia> CorrespondancesGodot { get; }
            = ConstruireCorrespondances();

        static List<CorrespondanceSonGodotAubelia> ConstruireCorrespondances()
        {
            var c = new List<CorrespondanceSonGodotAubelia>();
            void Cor(string nom, EtatEvenementAudioAubelia etat, string[] clips, string note)
                => c.Add(new CorrespondanceSonGodotAubelia
                { NomGodot = nom, Etat = etat, ClipsUnity = clips, Note = note });
            var reel = EtatEvenementAudioAubelia.ReelExistant;
            var repli = EtatEvenementAudioAubelia.RepliReel;
            var manquant = EtatEvenementAudioAubelia.ManquantAEnregistrer;
            string[] aucun = Array.Empty<string>();

            Cor("swing", reel, new[] { "cbt_epee_1", "cbt_epee_2" }, "Balayage sur le lanceur.");
            Cor("hurt", reel, Variantes("cbt_impact_mou", 2), "");
            Cor("monster_hit", reel, Variantes("cbt_impact", 3), "Impact centre sur le monstre.");
            Cor("monster_die", reel, new[] { "cbt_mort" }, "");
            Cor("guardian_die", repli, new[] { "cbt_impact_lourd_1", "cbt_mort" }, "Boss : lourd + mort.");
            Cor("pickup", repli, new[] { "ui_cuir" }, "");
            Cor("gold", reel, new[] { "ui_pieces" }, "");
            Cor("quest_accept", repli, new[] { "ui_confirmation" }, "");
            Cor("quest_complete", repli, new[] { "ui_confirmation" }, "Fanfare reelle a licencier.");
            Cor("level_up", repli, new[] { "ui_confirmation" }, "");
            Cor("evolution", repli, new[] { "ui_confirmation" }, "");
            Cor("player_death", repli, new[] { "cbt_impact_mou_1", "cbt_mort" }, "");
            Cor("door", reel, new[] { "ui_porte" }, "");
            Cor("forge", reel, new[] { "cbt_enclume", "amb_forge" }, "Coup + emetteur forge.");
            Cor("museum", repli, new[] { "ui_livre", "ui_page" }, "Conservateur/livre.");
            Cor("lever", repli, new[] { "ui_clic" }, "Levier mecanique reel a enregistrer.");
            Cor("fire", reel, new[] { "amb_feu" }, "Boucle emetteur, pas one-shot.");
            Cor("spell_cast", repli, new[] { "sort_rune" },
                "Pierre de rune reelle ; incantation vocale absente nommee.");
            Cor("spell_ult", reel, new[] { "sort_ultime" }, "Gong reel.");
            Cor("spell_heal", reel, new[] { "sort_soin" }, "Carillons reels.");
            Cor("spell_shield", reel, new[] { "sort_bouclier" }, "Bouclier reel.");
            Cor("spell_fire", reel, new[] { "sort_feu" }, "Feu reel.");
            Cor("spell_lightning", reel, new[] { "sort_foudre" }, "Tonnerre reel.");
            Cor("spell_ice", reel, new[] { "sort_glace" }, "Glace reelle.");
            Cor("spell_light", reel, new[] { "sort_lumiere" }, "Carillons reels.");
            Cor("spell_shadow", manquant, aucun,
                "Ombre : aucun enregistrement reel honnete, silence assume.");
            Cor("spell_earth", reel, new[] { "sort_terre" }, "Terre/pierre reelles.");
            Cor("atk_novice", repli, new[] { "cbt_lame_1" }, "Bois du novice : repli lame.");
            Cor("atk_sword", reel, new[] { "cbt_epee_1", "cbt_epee_2" }, "");
            Cor("atk_heavy", repli, new[] { "cbt_impact_lourd_1" }, "");
            Cor("atk_fast", repli, new[] { "cbt_lame_2" }, "");
            Cor("atk_bow", reel, new[] { "cbt_arc_1" }, "Arc reel decoche.");
            Cor("atk_bow_fast", reel, new[] { "cbt_arc_2" }, "Arc reel, variante.");
            Cor("atk_rune", reel, new[] { "sort_rune" }, "Pierre de rune reelle.");
            Cor("atk_earth", reel, new[] { "sort_terre" }, "Terre/pierre reelles.");
            Cor("atk_echo", reel, new[] { "sort_echo" }, "Goutte de caverne en echo.");
            Cor("atk_light", reel, new[] { "sort_lumiere" }, "Carillons reels.");
            Cor("atk_shadow", manquant, aucun,
                "Ombre : silence assume, aucun son deguise.");
            Cor("ambient_surface", reel, new[] { "amb_vent", "amb_oiseaux", "amb_grillons" },
                "Nappes jour/nuit reelles (mieux que le vent procedural Godot).");
            Cor("ambient_mines", reel, new[] { "amb_caverne" },
                "Gouttes de caverne reelles en boucle.");
            return c;
        }

        /// <summary>
        /// Verification licences/credits/coherence. clipExiste = test disque ou
        /// Resources (injecte pour rester testable hors moteur). Retourne la
        /// liste des problemes ; vide = carte saine.
        /// </summary>
        public static List<string> Verifier(Func<string, bool> clipExiste)
        {
            var problemes = new List<string>();
            var noms = new HashSet<string>();
            foreach (var clip in RegistreClips)
            {
                if (!noms.Add(clip.Nom))
                    problemes.Add("Clip en double au registre : " + clip.Nom);
                if (string.IsNullOrEmpty(clip.Auteur) || string.IsNullOrEmpty(clip.Source))
                    problemes.Add("Licence/source manquante : " + clip.Nom);
                if (clip.Licence == LicenceAudioAubelia.CCBY40 &&
                    string.IsNullOrEmpty(CreditMusique(clip.Nom)))
                    problemes.Add("Credit CC BY manquant : " + clip.Nom);
                if (clipExiste != null && !clipExiste(clip.Nom))
                    problemes.Add("Clip introuvable (Resources/AubeliaAudio) : " + clip.Nom);
                foreach (var interdit in ClipsSynthetisesInterdits)
                    if (clip.Nom == interdit)
                        problemes.Add("Clip synthetise interdit au registre : " + clip.Nom);
            }
            foreach (var ev in Evenements)
            {
                if (ev.Etat != EtatEvenementAudioAubelia.ManquantAEnregistrer &&
                    (ev.Clips == null || ev.Clips.Length == 0))
                    problemes.Add("Evenement sans clip mais marque reel : " + ev.Id);
                if (ev.Clips == null) continue;
                foreach (var nom in ev.Clips)
                    if (!noms.Contains(nom))
                        problemes.Add("Evenement " + ev.Id + " reference un clip hors registre : " + nom);
            }
            foreach (var cor in CorrespondancesGodot)
                if (cor.ClipsUnity != null)
                    foreach (var nom in cor.ClipsUnity)
                        if (!noms.Contains(nom))
                            problemes.Add("Correspondance Godot " + cor.NomGodot +
                                          " reference un clip hors registre : " + nom);
            return problemes;
        }
    }
}
