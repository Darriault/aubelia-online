// Définitions T5 (endgame, niveau 50) — lot Quêtes/Interface/
// Cinématique T5, 2026-12-15. Suite directe de T4 : le boss final
// (gardien_du_coeur) accorde le drapeau « eveil » et le niveau 50 ;
// T5 donne son contenu à l'éveil (tournée des 6 cartes élémentaires,
// un éveil par élément, finale au Sanctuaire des Sept) puis les
// contrats d'endgame répétables (6 villages + 12 branches, palier
// Standard puis Éprouvé une fois l'éveil complet).
// Aucun monstre, PNJ, zone ni matériau inventé : tout vient des
// définitions T4 (DefinitionsQuetesT4) et des matériaux hauts paliers
// existants. Règles Dave : dialogues 2 lignes / 1 ligne (<=110 car.),
// donneur sur place, retour au donneur pour la remise (Dave,
// 2026-12-19), objectifs
// ordonnés, direct au combat/récolte. XP = 0 partout : niveau 50 est
// le plafond de la trame, l'endgame paie en or et matériaux T5/T6
// (jamais en vente chez les marchands, règle T4) — aucun grind de
// niveaux au-delà du plan.
using System;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T4Quetes;

namespace Aubelia.PortComplet.Gameplay.T5Quetes
{
    public enum FamilleQueteT5 { Eveil, Contrats }

    /// <summary>Palier d'un contrat d'endgame, choisi au départ :
    /// Éprouvé = quantités doublées, or x2,2, matériaux doublés.
    /// Verrouillé tant que l'éveil complet n'est pas terminé.</summary>
    public enum PalierContratT5 { Standard, Eprouve }

    public sealed class QueteT5
    {
        public string Id, Titre, Chapitre, ZoneId; // zone T4 (carte/branche)
        public FamilleQueteT5 Famille;
        public int NiveauRequis = 50;
        public string PrerequisId = "";   // quête T5, ou gardien_du_coeur (T4)
        public string DonneurId, DonneurNom, LieuDepart, LieuFin;
        public string[] DialogueIntro, DialogueFin; // 2 lignes / 1 ligne
        public ObjectifT4[] Objectifs;    // type T1, ordonnés
        public int Or;                    // XP toujours 0 (plafond 50)
        public RecompenseItemT4[] Items = Array.Empty<RecompenseItemT4>();
        public string DeblocageId = "";   // eveil_<element>, eveil_complet
        public bool Repetables => Famille == FamilleQueteT5.Contrats;
        public bool Abandonnable => Repetables;
    }

    public static class DefinitionsEndgameT5
    {
        static ObjectifT4 Tuer(string c, string l, int n = 1) =>
            new ObjectifT4(TypeObjectifT1.Tuer, c, l, n);
        static ObjectifT4 Collecter(string c, string l, int n = 1) =>
            new ObjectifT4(TypeObjectifT1.Collecter, c, l, n);
        static ObjectifT4 Parler(string c, string l, int n = 1) =>
            new ObjectifT4(TypeObjectifT1.Parler, c, l, n);
        static ObjectifT4 Atteindre(string c, string l) =>
            new ObjectifT4(TypeObjectifT1.Atteindre, c, l);

        /// <summary>Quête T4 qui ouvre l'endgame (boss final, niveau 50,
        /// drapeau « eveil » déjà accordé par T4).</summary>
        public const string QueteOuverture = "gardien_du_coeur";
        public const string DeblocageEveilComplet = "eveil_complet";

        /// <summary>Éveil : 7 quêtes niveau 50 en chaîne, une par carte
        /// élémentaire dans l'ordre T4 (hiver→forêt→braise→brume→
        /// pierre→cœur), finale au Sanctuaire des Sept. Chaque éveil
        /// élémentaire accorde eveil_&lt;élément&gt; (hook combat : le lot
        /// classes lit les drapeaux, aucun chiffre inventé ici).</summary>
        public static readonly QueteT5[] Eveil =
        {
            new QueteT5 {
                Id="eveil_eau_q", Titre="Éveil de l'eau",
                Chapitre="Éveil — Val de Givre", ZoneId="elem_hiver",
                Famille=FamilleQueteT5.Eveil, PrerequisId=QueteOuverture,
                DonneurId="pnj_mira_givreval", DonneurNom="Mira de Givreval",
                LieuDepart="Givreval", LieuFin="Rivière de fonte",
                DialogueIntro=new[]{"Le Cœur bat pour toi, mais chaque élément veut son mot.", "L'eau d'abord : loups des neiges, puis la rivière de fonte."},
                DialogueFin=new[]{"L'eau te reconnaît. L'éveil commence pour vrai."},
                Objectifs=new[]{ Tuer("loup_neiges","Affronter les loups des neiges éveillés",8), Collecter("cristal_royal","Ramasser du cristal royal",3), Atteindre("lac_miroir","Méditer au Lac Miroir") },
                Or=2600, DeblocageId="eveil_eau",
                Items=new[]{ new RecompenseItemT4("cuir_draconique",2) } },
            new QueteT5 {
                Id="eveil_nature_q", Titre="Éveil de la nature",
                Chapitre="Éveil — Forêt profonde", ZoneId="elem_foret_profonde",
                Famille=FamilleQueteT5.Eveil, PrerequisId="eveil_eau_q",
                DonneurId="pnj_pelerin_sans_carte", DonneurNom="Pèlerin sans carte",
                LieuDepart="Racinebasse", LieuFin="Clairière de Sève",
                DialogueIntro=new[]{"La forêt a senti le Cœur apaisé. Elle veut te voir de près.", "Dryades profondes, sève ancienne, puis la clairière."},
                DialogueFin=new[]{"Les racines s'écartent devant toi, maintenant."},
                Objectifs=new[]{ Tuer("dryade_profonde","Affronter les dryades profondes",8), Collecter("seve","Ramasser de la sève épaisse",4), Atteindre("clairiere_seve","Méditer à la Clairière de Sève") },
                Or=2900, DeblocageId="eveil_nature",
                Items=new[]{ new RecompenseItemT4("cristal_astral",2) } },
            new QueteT5 {
                Id="eveil_feu_q", Titre="Éveil du feu",
                Chapitre="Éveil — Terres de braise", ZoneId="elem_braise",
                Famille=FamilleQueteT5.Eveil, PrerequisId="eveil_nature_q",
                DonneurId="pnj_fournaise", DonneurNom="Fournaise",
                LieuDepart="Cendrefour", LieuFin="Champs de Cendre",
                DialogueIntro=new[]{"Le feu respecte ceux qui reviennent. T'es revenu.", "Gobelins des fournaises, adamantite, champs de cendre."},
                DialogueFin=new[]{"La braise te suit sans te brûler. Éveil du feu."},
                Objectifs=new[]{ Tuer("gobelin_fournaises","Repousser les gobelins des fournaises",9), Collecter("minerai_adamantite","Ramasser du minerai d'adamantite",4), Atteindre("champs_cendre","Méditer aux Champs de Cendre") },
                Or=3200, DeblocageId="eveil_feu",
                Items=new[]{ new RecompenseItemT4("minerai_adamantite",3) } },
            new QueteT5 {
                Id="eveil_ombre_q", Titre="Éveil de l'ombre",
                Chapitre="Éveil — Marais de brume", ZoneId="elem_brume",
                Famille=FamilleQueteT5.Eveil, PrerequisId="eveil_feu_q",
                DonneurId="pnj_archiviste_voile", DonneurNom="Archiviste du Voile",
                LieuDepart="Voilebas", LieuFin="Tourbières du Voile",
                DialogueIntro=new[]{"L'ombre n'est pas l'ennemie. Elle garde ce que la lumière oublie.", "Araignées de brume, cuir draconique, tourbières."},
                DialogueFin=new[]{"La brume te laisse passer sans murmurer ton nom."},
                Objectifs=new[]{ Tuer("araignee_brume","Écarter les araignées de brume",9), Collecter("cuir_draconique","Ramasser du cuir draconique",3), Atteindre("tourbieres_voile","Méditer aux Tourbières du Voile") },
                Or=3500, DeblocageId="eveil_ombre",
                Items=new[]{ new RecompenseItemT4("cristal_astral",3) } },
            new QueteT5 {
                Id="eveil_terre_q", Titre="Éveil de la terre",
                Chapitre="Éveil — Hautes-Pierres", ZoneId="elem_pierre",
                Famille=FamilleQueteT5.Eveil, PrerequisId="eveil_ombre_q",
                DonneurId="pnj_maitre_tailleur", DonneurNom="Maître Tailleur",
                LieuDepart="Taillebasse", LieuFin="Carrière d'Adamantite",
                DialogueIntro=new[]{"La pierre juge lentement, mais elle juge juste.", "Scarabées de granit, cœur de montagne, la carrière."},
                DialogueFin=new[]{"Le sol te porte comme un des siens. Éveil de la terre."},
                Objectifs=new[]{ Tuer("scarabee_granit","Briser les scarabées de granit",9), Collecter("coeur_montagne","Ramasser un éclat du cœur de montagne",2), Atteindre("carriere_adamantite","Méditer à la Carrière d'Adamantite") },
                Or=3800, DeblocageId="eveil_terre",
                Items=new[]{ new RecompenseItemT4("coeur_montagne",2) } },
            new QueteT5 {
                Id="eveil_lumiere_q", Titre="Éveil de la lumière",
                Chapitre="Éveil — Cœur élémentaire", ZoneId="elem_coeur",
                Famille=FamilleQueteT5.Eveil, PrerequisId="eveil_terre_q",
                DonneurId="pnj_gardienne_seuil", DonneurNom="Gardienne du Seuil",
                LieuDepart="Seuil du Cœur", LieuFin="Jardins d'Aurore",
                DialogueIntro=new[]{"Cinq éléments t'ont reconnu. Reste celui qui les relie.", "Dryades primordiales, cuir primordial, jardins d'aurore."},
                DialogueFin=new[]{"La lumière du Cœur bat au même rythme que toi."},
                Objectifs=new[]{ Tuer("dryade_primordiale","Affronter les dryades primordiales",9), Collecter("cuir_primordial","Ramasser du cuir primordial",3), Atteindre("jardins_aurore","Méditer aux Jardins d'Aurore") },
                Or=4200, DeblocageId="eveil_lumiere",
                Items=new[]{ new RecompenseItemT4("coeur_etoile",2) } },
            new QueteT5 {
                Id="eveil_complet_q", Titre="L'éveil complet",
                Chapitre="Éveil — Sanctuaire des Sept", ZoneId="sanctuaire_sept",
                Famille=FamilleQueteT5.Eveil, PrerequisId="eveil_lumiere_q",
                DonneurId="pnj_veilleur_sanctuaire", DonneurNom="Veilleur du Sanctuaire",
                LieuDepart="Camp du Sanctuaire", LieuFin="Sanctuaire des Sept",
                DialogueIntro=new[]{"Six éléments, un seul héros. Le Septième Gardien veut le voir.", "Braseros, le gardien, puis le cœur d'étoile. Éprouvé après."},
                DialogueFin=new[]{"Éveil complet, héros d'Aubelia. Les contrats Éprouvé t'attendent."},
                Objectifs=new[]{ Parler("brasero_sanctuaire","Allumer les braseros du sanctuaire",2), Tuer("septieme_gardien","Vaincre le Septième Gardien éveillé"), Collecter("coeur_etoile","Prendre le cœur d'étoile du sanctuaire",1) },
                Or=6000, DeblocageId=DeblocageEveilComplet,
                Items=new[]{ new RecompenseItemT4("coeur_etoile",2), new RecompenseItemT4("cuir_primordial",3) } },
        };

        /// <summary>Contrats d'endgame répétables niveau 50 : 6 villages
        /// (chasse + récolte sur la carte) + 12 branches (farm/boss/
        /// puzzle/donjon, cibles T4). Standard dès le boss final ;
        /// Éprouvé (quantités x2, or x2,2, matériaux x2) après l'éveil
        /// complet. Donneurs = PNJ T4, remise chez le donneur.</summary>
        public static readonly QueteT5[] Contrats =
        {
            // ---- Villages (6) ----
            new QueteT5 {
                Id="endgame_givreval", Titre="Contrat d'éveil : Givreval",
                Chapitre="Endgame — villages", ZoneId="elem_hiver",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_mira_givreval", DonneurNom="Mira de Givreval",
                LieuDepart="Givreval", LieuFin="Givreval",
                DialogueIntro=new[]{"Les packs reviennent plus forts depuis l'éveil. Tant mieux pour toi.", "Loups des neiges et cristal royal. Répétable, Éprouvé possible."},
                DialogueFin=new[]{"Givreval respire. Reviens quand les loups reviennent."},
                Objectifs=new[]{ Tuer("loup_neiges","Chasser les loups des neiges",10), Collecter("cristal_royal","Ramasser du cristal royal",4) },
                Or=2200, Items=new[]{ new RecompenseItemT4("cuir_draconique",1) } },
            new QueteT5 {
                Id="endgame_racinebasse", Titre="Contrat d'éveil : Racinebasse",
                Chapitre="Endgame — villages", ZoneId="elem_foret_profonde",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_pelerin_sans_carte", DonneurNom="Pèlerin sans carte",
                LieuDepart="Racinebasse", LieuFin="Racinebasse",
                DialogueIntro=new[]{"La forêt profonde déborde de sève et de dryades éveillées.", "Dryades écartées, sève ramassée. Répétable."},
                DialogueFin=new[]{"Racinebasse écoute, et elle approuve."},
                Objectifs=new[]{ Tuer("dryade_profonde","Affronter les dryades profondes",10), Collecter("seve","Ramasser de la sève épaisse",5) },
                Or=2400, Items=new[]{ new RecompenseItemT4("cristal_astral",1) } },
            new QueteT5 {
                Id="endgame_cendrefour", Titre="Contrat d'éveil : Cendrefour",
                Chapitre="Endgame — villages", ZoneId="elem_braise",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_poussiere", DonneurNom="Poussière",
                LieuDepart="Cendrefour", LieuFin="Cendrefour",
                DialogueIntro=new[]{"Les gobelins des fournaises ont doublé leurs patrouilles.", "Repousse-les, rapporte l'adamantite. Répétable."},
                DialogueFin=new[]{"Cendrefour tient bon, grâce à toi."},
                Objectifs=new[]{ Tuer("gobelin_fournaises","Repousser les gobelins des fournaises",11), Collecter("minerai_adamantite","Ramasser du minerai d'adamantite",5) },
                Or=2700, Items=new[]{ new RecompenseItemT4("minerai_adamantite",2) } },
            new QueteT5 {
                Id="endgame_voilebas", Titre="Contrat d'éveil : Voilebas",
                Chapitre="Endgame — villages", ZoneId="elem_brume",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_passeur_voilebas", DonneurNom="Passeur de Voilebas",
                LieuDepart="Voilebas", LieuFin="Voilebas",
                DialogueIntro=new[]{"La brume monte plus haut chaque nuit. Les araignées aussi.", "Araignées de brume, cuir draconique. Répétable."},
                DialogueFin=new[]{"Lampes allumées, brume repoussée. Beau travail."},
                Objectifs=new[]{ Tuer("araignee_brume","Écarter les araignées de brume",11), Collecter("cuir_draconique","Ramasser du cuir draconique",4) },
                Or=3000, Items=new[]{ new RecompenseItemT4("cristal_astral",2) } },
            new QueteT5 {
                Id="endgame_taillebasse", Titre="Contrat d'éveil : Taillebasse",
                Chapitre="Endgame — villages", ZoneId="elem_pierre",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_granitine", DonneurNom="Granitine",
                LieuDepart="Taillebasse", LieuFin="Taillebasse",
                DialogueIntro=new[]{"Les scarabées de granit creusent sous les fondations.", "Brise-les, rapporte un cœur de montagne. Répétable."},
                DialogueFin=new[]{"Fondations sauvées. Taillebasse te doit une tournée."},
                Objectifs=new[]{ Tuer("scarabee_granit","Briser les scarabées de granit",11), Collecter("coeur_montagne","Ramasser un éclat du cœur de montagne",2) },
                Or=3300, Items=new[]{ new RecompenseItemT4("coeur_montagne",1) } },
            new QueteT5 {
                Id="endgame_seuil_coeur", Titre="Contrat d'éveil : Seuil du Cœur",
                Chapitre="Endgame — villages", ZoneId="elem_coeur",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_gardienne_seuil", DonneurNom="Gardienne du Seuil",
                LieuDepart="Seuil du Cœur", LieuFin="Seuil du Cœur",
                DialogueIntro=new[]{"Le Cœur apaisé attire les dryades primordiales comme un phare.", "Écarte-les, cuir primordial à la clé. Répétable."},
                DialogueFin=new[]{"Le Seuil est calme. Le Cœur bat doucement."},
                Objectifs=new[]{ Tuer("dryade_primordiale","Affronter les dryades primordiales",11), Collecter("cuir_primordial","Ramasser du cuir primordial",4) },
                Or=3800, Items=new[]{ new RecompenseItemT4("coeur_etoile",1) } },
            // ---- Branches (12) ----
            new QueteT5 {
                Id="endgame_lac_miroir", Titre="Contrat d'éveil : Lac Miroir",
                Chapitre="Endgame — branches", ZoneId="lac_miroir",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_patineur_perdu", DonneurNom="Patineur perdu",
                LieuDepart="Camp du Lac Miroir", LieuFin="Camp du Lac Miroir",
                DialogueIntro=new[]{"La glace du lac chante, les loutres dansent dessus.", "Loutres et cristal royal, en quantité. Répétable."},
                DialogueFin=new[]{"Glace tenue, lac éclairci. Reviens patiner."},
                Objectifs=new[]{ Tuer("loutre_lac_miroir","Chasser les loutres du lac miroir",12), Collecter("cristal_royal","Ramasser du cristal royal",5) },
                Or=2600, Items=new[]{ new RecompenseItemT4("cuir_draconique",2) } },
            new QueteT5 {
                Id="endgame_crevasse", Titre="Contrat d'éveil : Crevasse de Givre",
                Chapitre="Endgame — branches", ZoneId="crevasse_givre",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_sculpteur_glace", DonneurNom="Sculpteur de glace",
                LieuDepart="Abri de la Crevasse", LieuFin="Abri de la Crevasse",
                DialogueIntro=new[]{"Le Mammouth de la Crevasse est revenu, plus gros.", "Géants de glace d'abord, mammouth ensuite. Répétable."},
                DialogueFin=new[]{"La crevasse respire doucement, encore une fois."},
                Objectifs=new[]{ Tuer("geant_glace","Briser les géants de glace",4), Tuer("mammouth_crevasse","Vaincre le Mammouth de la Crevasse") },
                Or=3600, Items=new[]{ new RecompenseItemT4("cuir_draconique",3) } },
            new QueteT5 {
                Id="endgame_clairiere_seve", Titre="Contrat d'éveil : Clairière de Sève",
                Chapitre="Endgame — branches", ZoneId="clairiere_seve",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_recolteuse_ambre", DonneurNom="Récolteuse Ambre",
                LieuDepart="Camp de la Sève", LieuFin="Camp de la Sève",
                DialogueIntro=new[]{"La sève coule à flots, les dryades veillent double.", "Sève épaisse et dryades écartées. Répétable."},
                DialogueFin=new[]{"Belle récolte. La clairière te reconnaît."},
                Objectifs=new[]{ Tuer("dryade_seve","Affronter les dryades de sève",11), Collecter("seve","Ramasser de la sève épaisse",6) },
                Or=2800, Items=new[]{ new RecompenseItemT4("cristal_astral",2) } },
            new QueteT5 {
                Id="endgame_nid_racines", Titre="Contrat d'éveil : Nid des Racines",
                Chapitre="Endgame — branches", ZoneId="nid_racines",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_tisseuse_racines", DonneurNom="Tisseuse de racines",
                LieuDepart="Camp du Nid", LieuFin="Camp du Nid",
                DialogueIntro=new[]{"Les ronces ont repoussé sur le nid, plus épaisses.", "Brûle le mur, œufs de cristal, araignées. Répétable."},
                DialogueFin=new[]{"Nid ouvert, œufs intacts. La forêt pardonne."},
                Objectifs=new[]{ Parler("gate_ronces_nid","Brûler les ronces du nid (accordage de braise)"), Collecter("cristal_astral","Ramasser du cristal astral",4), Tuer("araignee_nid","Écarter les araignées du nid",10) },
                Or=3400, Items=new[]{ new RecompenseItemT4("cuir_draconique",2) } },
            new QueteT5 {
                Id="endgame_champs_cendre", Titre="Contrat d'éveil : Champs de Cendre",
                Chapitre="Endgame — branches", ZoneId="champs_cendre",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_moissonneuse_cendre", DonneurNom="Moissonneuse de cendre",
                LieuDepart="Camp des Champs", LieuFin="Camp des Champs",
                DialogueIntro=new[]{"La moisson d'adamantite est mûre, les gobelins aussi.", "Adamantite à pleins sacs. Répétable."},
                DialogueFin=new[]{"Moisson rentrée. Les champs fument, contents."},
                Objectifs=new[]{ Tuer("gobelin_moissonneur","Repousser les gobelins moissonneurs",12), Collecter("minerai_adamantite","Ramasser du minerai d'adamantite",6) },
                Or=3100, Items=new[]{ new RecompenseItemT4("minerai_adamantite",3) } },
            new QueteT5 {
                Id="endgame_fournaise", Titre="Contrat d'éveil : Fournaise Ancienne",
                Chapitre="Endgame — branches", ZoneId="fournaise_ancienne",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_maitre_fondeur", DonneurNom="Maître Fondeur",
                LieuDepart="Abri de la Fournaise", LieuFin="Abri de la Fournaise",
                DialogueIntro=new[]{"Le Cœur de Fournaise s'est rallumé tout seul, cette nuit.", "Géants de scories, puis le cœur. Répétable."},
                DialogueFin=new[]{"Fournaise apaisée. Les anciens peuvent dormir."},
                Objectifs=new[]{ Tuer("geant_scories","Briser les géants de scories",4), Tuer("coeur_fournaise","Vaincre le Cœur de Fournaise"), Collecter("coeur_montagne","Ramasser un éclat du cœur de montagne",1) },
                Or=4200, Items=new[]{ new RecompenseItemT4("coeur_montagne",2) } },
            new QueteT5 {
                Id="endgame_tourbieres", Titre="Contrat d'éveil : Tourbières du Voile",
                Chapitre="Endgame — branches", ZoneId="tourbieres_voile",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_coupeuse_tourbe", DonneurNom="Coupeuse de tourbe",
                LieuDepart="Camp des Tourbières", LieuFin="Camp des Tourbières",
                DialogueIntro=new[]{"Cuir draconique plein les tourbières, rats plein les chemins.", "Rats écartés, cuir ramassé. Répétable."},
                DialogueFin=new[]{"Tourbe coupée, pieds secs. Beau travail."},
                Objectifs=new[]{ Tuer("rat_tourbieres","Chasser les rats des tourbières",12), Collecter("cuir_draconique","Ramasser du cuir draconique",5) },
                Or=3300, Items=new[]{ new RecompenseItemT4("cristal_astral",2) } },
            new QueteT5 {
                Id="endgame_voile_perdu", Titre="Contrat d'éveil : Voile Perdu",
                Chapitre="Endgame — branches", ZoneId="voile_perdu",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_cartographe_voile", DonneurNom="Cartographe du voile",
                LieuDepart="Camp du Voile Perdu", LieuFin="Camp du Voile Perdu",
                DialogueIntro=new[]{"Le mur de brume s'est refermé sur le sanctuaire voilé.", "Dissipe, cartographie, cœur d'étoile. Répétable."},
                DialogueFin=new[]{"Sanctuaire cartographié. La brume déteste les cartes."},
                Objectifs=new[]{ Parler("gate_brume_voile","Dissiper la brume du sanctuaire (accordage de brume)"), Tuer("araignee_spectrale","Écarter les araignées spectrales",10), Collecter("coeur_etoile","Ramasser un cœur d'étoile",1) },
                Or=4400, Items=new[]{ new RecompenseItemT4("cuir_primordial",2) } },
            new QueteT5 {
                Id="endgame_carriere", Titre="Contrat d'éveil : Carrière d'Adamantite",
                Chapitre="Endgame — branches", ZoneId="carriere_adamantite",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_chef_carrier", DonneurNom="Chef carrier",
                LieuDepart="Camp de la Carrière", LieuFin="Camp de la Carrière",
                DialogueIntro=new[]{"L'adamantite affleure partout, les carriers-gobelins aussi.", "Pleins sacs, gobelins écartés. Répétable."},
                DialogueFin=new[]{"Carrière tenue. L'adamantite paie les braves."},
                Objectifs=new[]{ Tuer("gobelin_carrier","Repousser les gobelins carriers",12), Collecter("minerai_adamantite","Ramasser du minerai d'adamantite",7) },
                Or=3700, Items=new[]{ new RecompenseItemT4("minerai_adamantite",3) } },
            new QueteT5 {
                Id="endgame_tombe", Titre="Contrat d'éveil : Tombe du Tailleur",
                Chapitre="Endgame — branches", ZoneId="tombe_tailleur",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_gardienne_tombe", DonneurNom="Gardienne de la tombe",
                LieuDepart="Camp de la Tombe", LieuFin="Camp de la Tombe",
                DialogueIntro=new[]{"Le Gardien de la Tombe remue encore, au fond du donjon.", "Géants funéraires, puis le gardien. Répétable."},
                DialogueFin=new[]{"Tombe apaisée. Le Tailleur peut reposer."},
                Objectifs=new[]{ Tuer("geant_funeraire","Briser les géants funéraires",4), Tuer("gardien_tombe","Vaincre le Gardien de la Tombe"), Collecter("coeur_montagne","Ramasser un éclat du cœur de montagne",1) },
                Or=4800, Items=new[]{ new RecompenseItemT4("coeur_montagne",2) } },
            new QueteT5 {
                Id="endgame_jardins_aurore", Titre="Contrat d'éveil : Jardins d'Aurore",
                Chapitre="Endgame — branches", ZoneId="jardins_aurore",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_jardiniere_aurore", DonneurNom="Jardinière d'aurore",
                LieuDepart="Camp des Jardins", LieuFin="Camp des Jardins",
                DialogueIntro=new[]{"Le farm du Cœur déborde : cuir primordial partout.", "Dryades d'aurore écartées, récolte au sommet. Répétable."},
                DialogueFin=new[]{"Jardins en fleurs. L'aurore te doit une tournée."},
                Objectifs=new[]{ Tuer("dryade_aurore","Affronter les dryades d'aurore",11), Collecter("cuir_primordial","Ramasser du cuir primordial",5) },
                Or=4500, Items=new[]{ new RecompenseItemT4("coeur_etoile",1) } },
            new QueteT5 {
                Id="endgame_sanctuaire_sept", Titre="Contrat d'éveil : Sanctuaire des Sept",
                Chapitre="Endgame — branches", ZoneId="sanctuaire_sept",
                Famille=FamilleQueteT5.Contrats, PrerequisId=QueteOuverture,
                DonneurId="pnj_veilleur_sanctuaire", DonneurNom="Veilleur du Sanctuaire",
                LieuDepart="Camp du Sanctuaire", LieuFin="Camp du Sanctuaire",
                DialogueIntro=new[]{"Le Septième Gardien se relève à chaque aurore, maintenant.", "Braseros, gardien, cœur d'étoile. Le contrat final. Répétable."},
                DialogueFin=new[]{"Septième gardien apaisé. Aubelia respire, grâce à toi."},
                Objectifs=new[]{ Parler("brasero_sanctuaire","Allumer les braseros du sanctuaire",2), Tuer("septieme_gardien","Vaincre le Septième Gardien"), Collecter("coeur_etoile","Ramasser un cœur d'étoile",1) },
                Or=5600, Items=new[]{ new RecompenseItemT4("coeur_etoile",2), new RecompenseItemT4("cuir_primordial",2) } },
        };

        public static QueteT5 ParId(string id)
        {
            foreach (var q in Eveil) if (q.Id == id) return q;
            foreach (var q in Contrats) if (q.Id == id) return q;
            return null;
        }

        /// <summary>Quantité effective d'un objectif selon le palier
        /// (Éprouvé : doublée, sauf boss unique et braseros).</summary>
        public static int QuantiteEffective(ObjectifT4 o, PalierContratT5 palier)
        {
            if (palier != PalierContratT5.Eprouve || o.Quantite <= 1)
                return o.Quantite;
            return o.Quantite * 2;
        }

        /// <summary>Or effectif d'un contrat selon le palier (x2,2).</summary>
        public static int OrEffectif(QueteT5 q, PalierContratT5 palier) =>
            palier == PalierContratT5.Eprouve
                ? (int)Math.Round(q.Or * 2.2) : q.Or;

        /// <summary>Matériaux effectifs (Éprouvé : doublés).</summary>
        public static int QuantiteItem(RecompenseItemT4 item,
                                       PalierContratT5 palier) =>
            palier == PalierContratT5.Eprouve ? item.Quantite * 2
                                              : item.Quantite;
    }
}
