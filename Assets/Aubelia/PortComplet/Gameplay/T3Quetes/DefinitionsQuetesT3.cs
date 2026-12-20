// Définitions T3 (Mines étages 1-50, niveaux 20-35) — lot Quêtes+Économie+
// Forge T3, 2026-12-15. Ids Godot repris quand ils existent (profondeurs,
// palier_cinq, leviers_profondeurs, cristaux_profonds, gardien_profondeurs,
// rep_minerai, rep_cristaux, contrat_gardien, contrat_profondeurs) et
// RESEQUENCÉS après l'épilogue T2 (niveau 20, 10630 XP épilogue inclus) :
// les Mines Godot s'ouvraient plus tôt, ici c'est la tranche 20->35 du
// PLAN (boss-gate tous les 10 étages jusqu'à 50). Règles Dave : dialogues
// 2 lignes / 1 ligne (<=110 car.), donneur suivant là où la précédente
// finit, retour au donneur pour la remise (Dave, 2026-12-19),
// objectifs ordonnés (braseros
// avant boss, leviers pioche->cristal->flamme). XP histoire zéro grind sur
// la courbe EtatJoueurT1 : 10630 (niv. 20) -> 33780 (niv. 35 exact) en
// 20 quêtes, sans contrat ni combat obligatoires. Spécialisation (niv. 30)
// accordée par le boss de l'étage 30 ; le choix de branche reste T4/T5.
using System;
using Aubelia.PortComplet.Gameplay.T1Quetes;

namespace Aubelia.PortComplet.Gameplay.T3Quetes
{
    public enum FamilleQueteT3 { Histoire, Habitants, Contrats, Deblocage }

    public sealed class ObjectifT3
    {
        public TypeObjectifT1 Type;
        public string CibleId;
        public string Libelle;
        public int Quantite = 1;
        public ObjectifT3(TypeObjectifT1 type, string cible, string libelle, int qte = 1)
        { Type = type; CibleId = cible; Libelle = libelle; Quantite = Math.Max(1, qte); }
    }

    public sealed class RecompenseItemT3
    {
        public string ItemId; public int Quantite;
        public RecompenseItemT3(string id, int qte) { ItemId = id; Quantite = qte; }
    }

    public sealed class QueteT3
    {
        public string Id, Titre, Chapitre, ZoneId; // tranche mines_1_10…
        public FamilleQueteT3 Famille;
        public int NiveauRequis;
        public string PrerequisId = "";
        public int EtageMin, EtageMax;             // étages couverts (1..50)
        public int BossGate;                       // 10/20/30/40/50 ou 0
        public string DonneurId, DonneurNom, LieuDepart, LieuFin;
        public string[] DialogueIntro, DialogueFin; // 2 lignes / 1 ligne
        public ObjectifT3[] Objectifs;
        public int Xp, Or;
        public RecompenseItemT3[] Items = Array.Empty<RecompenseItemT3>();
        public string DeblocageId = "";             // specialisation, mines_50
        public bool Repetables => Famille == FamilleQueteT3.Contrats;
        public bool Abandonnable => Famille != FamilleQueteT3.Histoire
                                    && Famille != FamilleQueteT3.Deblocage;
    }

    public static class DefinitionsQuetesT3
    {
        static ObjectifT3 Tuer(string c, string l, int n = 1) =>
            new ObjectifT3(TypeObjectifT1.Tuer, c, l, n);
        static ObjectifT3 Collecter(string c, string l, int n = 1) =>
            new ObjectifT3(TypeObjectifT1.Collecter, c, l, n);
        static ObjectifT3 Parler(string c, string l, int n = 1) =>
            new ObjectifT3(TypeObjectifT1.Parler, c, l, n);
        static ObjectifT3 Atteindre(string c, string l, int n = 1) =>
            new ObjectifT3(TypeObjectifT1.Atteindre, c, l, n);

        /// <summary>Chaîne histoire 20->35, descente 1->50 en ordre,
        /// lieuDepart = lieuFin de la précédente (vérifié par valider_t3.py).</summary>
        public static readonly QueteT3[] Histoire =
        {
            new QueteT3 {
                Id="profondeurs", Titre="Les profondeurs",
                Chapitre="Mines 1-10 — le fer et les rats", ZoneId="mines_1_10",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=20,
                EtageMin=1, EtageMax=4, BossGate=0,
                DonneurId="pnj_bram_forgeron", DonneurNom="Bram, le forgeron",
                LieuDepart="Entrée des Mines", LieuFin="Galeries de fer",
                DialogueIntro=new[]{"Les Mines grondent sous la ville, et ma forge a faim de fer.", "Trois minerais, cinq rats des galeries : droit devant, pas de détour."},
                DialogueFin=new[]{"Du beau fer. Le palier sûr du 5e étage t'attend, avec son ascenseur."},
                Objectifs=new[]{ Collecter("minerai_fer","Ramasser du minerai de fer",3), Tuer("rat_galerie","Vaincre des rats des galeries",5) },
                Xp=990, Or=150,
                Items=new[]{ new RecompenseItemT3("potion_sante",2) } },
            new QueteT3 {
                Id="palier_cinq", Titre="Le palier sûr",
                Chapitre="Mines 1-10 — le fer et les rats", ZoneId="mines_1_10",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=21,
                PrerequisId="profondeurs",
                EtageMin=5, EtageMax=5, BossGate=0,
                DonneurId="pnj_contremaitre_mines", DonneurNom="La contremaître des Mines",
                LieuDepart="Galeries de fer", LieuFin="Palier sûr (étage 5)",
                DialogueIntro=new[]{"Bienvenue au palier sûr : ascenseur, comptoir, eau claire.", "Nettoie les slimes de poussière qui bouchent la descente."},
                DialogueFin=new[]{"Propre. Le conservateur étudie les leviers, juste en dessous."},
                Objectifs=new[]{ Atteindre("mines_palier5","Atteindre le palier sûr du 5e étage",1), Tuer("slime_poussiere","Nettoyer les slimes de poussière",5) },
                Xp=790, Or=180 },
            new QueteT3 {
                Id="leviers_profondeurs", Titre="Pioche, cristal, flamme",
                Chapitre="Mines 1-10 — le fer et les rats", ZoneId="mines_1_10",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=21,
                PrerequisId="palier_cinq",
                EtageMin=6, EtageMax=7, BossGate=0,
                DonneurId="pnj_conservateur", DonneurNom="Le conservateur",
                LieuDepart="Palier sûr (étage 5)", LieuFin="Grille des leviers (étage 7)",
                DialogueIntro=new[]{"La tablette dit : la pioche ouvre, le cristal éclaire, la flamme scelle.", "Trois leviers, dans cet ordre. Et chasse les chauves-souris."},
                DialogueFin=new[]{"La grille s'ouvre. Les cristaux chantent, en dessous."},
                Objectifs=new[]{ Parler("levier_pioche","Actionner le levier de la pioche",1), Parler("levier_cristal","Actionner le levier du cristal",1), Parler("levier_flamme","Actionner le levier de la flamme",1), Tuer("chauve_souris","Chasser les chauves-souris des galeries",6) },
                Xp=990, Or=210 },
            new QueteT3 {
                Id="cristaux_profonds", Titre="Les cristaux qui chantent",
                Chapitre="Mines 1-10 — le fer et les rats", ZoneId="mines_1_10",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=22,
                PrerequisId="leviers_profondeurs",
                EtageMin=8, EtageMax=9, BossGate=0,
                DonneurId="pnj_conservateur", DonneurNom="Le conservateur",
                LieuDepart="Grille des leviers (étage 7)", LieuFin="Galeries de cristal (étage 9)",
                DialogueIntro=new[]{"Les éclats chantent quand on les cogne : la brume les respire.", "Trois éclats, et libère les slimes de cristal qui les gardent."},
                DialogueFin=new[]{"Tout en bas, le Gardien veille. C'est lui qu'il faut convaincre."},
                Objectifs=new[]{ Collecter("eclat_cristal","Ramasser des éclats de cristal",3), Tuer("slime_cristal","Libérer des slimes de cristal",4) },
                Xp=990, Or=250,
                Items=new[]{ new RecompenseItemT3("elixir_sp",2) } },
            new QueteT3 {
                Id="gardien_profondeurs", Titre="Le Gardien des profondeurs",
                Chapitre="Mines 1-10 — le fer et les rats", ZoneId="mines_1_10",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=23,
                PrerequisId="cristaux_profonds",
                EtageMin=10, EtageMax=10, BossGate=10,
                DonneurId="pnj_eclaireuse_mines", DonneurNom="L'éclaireuse des Mines",
                LieuDepart="Galeries de cristal (étage 9)", LieuFin="Salle du Gardien (étage 10)",
                DialogueIntro=new[]{"Le Gardien garde une porte, pas un trésor. La brume l'a rendu fou.", "Allume les deux braseros pour l'affaiblir, puis vaincs-le."},
                DialogueFin=new[]{"La porte des étages 11 à 20 est ouverte. On descend."},
                Objectifs=new[]{ Parler("brasero_gardien","Allumer les braseros du Gardien",2), Tuer("gardien","Vaincre le Gardien des profondeurs",1), Collecter("relique_gardien","Prendre la relique du Gardien",1) },
                Xp=1390, Or=290,
                Items=new[]{ new RecompenseItemT3("minerai_acier_noir",3) } },
            new QueteT3 {
                Id="galeries_acier", Titre="Les galeries d'acier noir",
                Chapitre="Mines 11-20 — l'acier noir", ZoneId="mines_11_20",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=24,
                PrerequisId="gardien_profondeurs",
                EtageMin=11, EtageMax=14, BossGate=0,
                DonneurId="pnj_eclaireuse_mines", DonneurNom="L'éclaireuse des Mines",
                LieuDepart="Salle du Gardien (étage 10)", LieuFin="Veines d'acier noir (étage 14)",
                DialogueIntro=new[]{"L'acier noir affleure dès le 11e étage, entre les poutres.", "Quatre minerais, et les taupes d'acier qui rongent les veines."},
                DialogueFin=new[]{"Belle prise. Le palier du 15e a un comptoir, tu pourras vendre."},
                Objectifs=new[]{ Collecter("minerai_acier_noir","Ramasser du minerai d'acier noir",4), Tuer("taupe_acier","Chasser les taupes d'acier",6) },
                Xp=990, Or=340 },
            new QueteT3 {
                Id="palier_quinze", Titre="Le comptoir du 15e",
                Chapitre="Mines 11-20 — l'acier noir", ZoneId="mines_11_20",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=25,
                PrerequisId="galeries_acier",
                EtageMin=15, EtageMax=15, BossGate=0,
                DonneurId="pnj_marchand_mines", DonneurNom="Le marchand des Mines",
                LieuDepart="Veines d'acier noir (étage 14)", LieuFin="Palier sûr (étage 15)",
                DialogueIntro=new[]{"Mon comptoir achète tout ce qui brille, et vend de quoi tenir.", "Présente-toi, puis dégage les araignées de la descente."},
                DialogueFin=new[]{"Affaire conclue. Les vieilles forges éteintes sont en dessous."},
                Objectifs=new[]{ Atteindre("mines_palier15","Atteindre le palier sûr du 15e étage",1), Parler("pnj_marchand_mines","Se présenter au comptoir des Mines",1), Tuer("araignee_galerie","Dégager les araignées des galeries",4) },
                Xp=790, Or=400,
                Items=new[]{ new RecompenseItemT3("potion_sante",3) } },
            new QueteT3 {
                Id="forges_eteintes", Titre="Les forges éteintes",
                Chapitre="Mines 11-20 — l'acier noir", ZoneId="mines_11_20",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=25,
                PrerequisId="palier_quinze",
                EtageMin=16, EtageMax=19, BossGate=0,
                DonneurId="pnj_contremaitre_mines", DonneurNom="La contremaître des Mines",
                LieuDepart="Palier sûr (étage 15)", LieuFin="Forges éteintes (étage 19)",
                DialogueIntro=new[]{"Les anciennes forges dorment depuis avant la ville.", "Ranime un fourneau, prends le cuir des bêtes, brise les golems."},
                DialogueFin=new[]{"Le fourneau ronronne. Le Gardien d'acier garde l'étage 20."},
                Objectifs=new[]{ Parler("fourneau_eteint","Ranimer un fourneau éteint",1), Collecter("cuir_renforce","Ramasser du cuir renforcé",3), Tuer("golem_braise_mines","Briser des golems de braise",3) },
                Xp=1090, Or=480 },
            new QueteT3 {
                Id="gardien_acier", Titre="Le Gardien d'acier noir",
                Chapitre="Mines 11-20 — l'acier noir", ZoneId="mines_11_20",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=26,
                PrerequisId="forges_eteintes",
                EtageMin=20, EtageMax=20, BossGate=20,
                DonneurId="pnj_eclaireuse_mines", DonneurNom="L'éclaireuse des Mines",
                LieuDepart="Forges éteintes (étage 19)", LieuFin="Salle du Gardien d'acier (étage 20)",
                DialogueIntro=new[]{"Même rituel : les braseros d'abord, le Gardien ensuite.", "Il frappe en arc large : reste dans son dos entre les coups."},
                DialogueFin=new[]{"L'argent lunaire luit en dessous. La descente continue."},
                Objectifs=new[]{ Parler("brasero_gardien","Allumer les braseros du Gardien",2), Tuer("boss_mines_20","Vaincre le Gardien d'acier noir",1), Collecter("relique_acier","Prendre la relique d'acier",1) },
                Xp=1390, Or=560,
                Items=new[]{ new RecompenseItemT3("minerai_argent_lunaire",3) } },
            new QueteT3 {
                Id="veines_argent", Titre="Les veines d'argent lunaire",
                Chapitre="Mines 21-30 — l'argent lunaire", ZoneId="mines_21_30",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=27,
                PrerequisId="gardien_acier",
                EtageMin=21, EtageMax=24, BossGate=0,
                DonneurId="pnj_eclaireuse_mines", DonneurNom="L'éclaireuse des Mines",
                LieuDepart="Salle du Gardien d'acier (étage 20)", LieuFin="Veines d'argent lunaire (étage 24)",
                DialogueIntro=new[]{"L'argent lunaire capte la lumière des cristaux, on le voit de loin.", "Quatre minerais, six taupes d'argent. Reste sur la veine."},
                DialogueFin=new[]{"Le palier du 25e est juste là. Le comptoir y est mieux garni."},
                Objectifs=new[]{ Collecter("minerai_argent_lunaire","Ramasser du minerai d'argent lunaire",4), Tuer("taupe_argent","Chasser les taupes d'argent",6) },
                Xp=1090, Or=670 },
            new QueteT3 {
                Id="palier_vingtcinq", Titre="Le palier du 25e",
                Chapitre="Mines 21-30 — l'argent lunaire", ZoneId="mines_21_30",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=28,
                PrerequisId="veines_argent",
                EtageMin=25, EtageMax=25, BossGate=0,
                DonneurId="pnj_marchand_mines", DonneurNom="Le marchand des Mines",
                LieuDepart="Veines d'argent lunaire (étage 24)", LieuFin="Palier sûr (étage 25)",
                DialogueIntro=new[]{"Palier du 25e : ascenseur, comptoir garni, forge de campagne.", "Les chauves-souris nichent dans la descente, dégage-la."},
                DialogueFin=new[]{"Voie libre. Les galeries chantantes commencent en dessous."},
                Objectifs=new[]{ Atteindre("mines_palier25","Atteindre le palier sûr du 25e étage",1), Tuer("chauve_souris","Dégager les chauves-souris de la descente",8) },
                Xp=790, Or=790,
                Items=new[]{ new RecompenseItemT3("potion_doree",1) } },
            new QueteT3 {
                Id="galeries_chantantes", Titre="Les galeries chantantes",
                Chapitre="Mines 21-30 — l'argent lunaire", ZoneId="mines_21_30",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=28,
                PrerequisId="palier_vingtcinq",
                EtageMin=26, EtageMax=29, BossGate=0,
                DonneurId="pnj_conservateur", DonneurNom="Le conservateur",
                LieuDepart="Palier sûr (étage 25)", LieuFin="Galeries chantantes (étage 29)",
                DialogueIntro=new[]{"Ici, le cristal azur chante une note par galerie. Écoute.", "Trois cristaux azur, et les slimes qui les couvent."},
                DialogueFin=new[]{"La note grave vient de l'étage 30. Le Gardien d'argent t'attend."},
                Objectifs=new[]{ Collecter("cristal_azur","Ramasser des cristaux azur",3), Tuer("slime_cristal","Libérer des slimes de cristal",6) },
                Xp=1190, Or=930 },
            new QueteT3 {
                Id="gardien_argent", Titre="Le Gardien d'argent lunaire",
                Chapitre="Mines 21-30 — l'argent lunaire", ZoneId="mines_21_30",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=29,
                PrerequisId="galeries_chantantes",
                EtageMin=30, EtageMax=30, BossGate=30,
                DonneurId="pnj_eclaireuse_mines", DonneurNom="L'éclaireuse des Mines",
                LieuDepart="Galeries chantantes (étage 29)", LieuFin="Salle du Gardien d'argent (étage 30)",
                DialogueIntro=new[]{"Braseros, puis le Gardien. Tu connais la musique, maintenant.", "Le vaincre fera de toi un spécialiste, niveau 30."},
                DialogueFin=new[]{"Spécialiste ! L'adamantite t'attend dans les étages 31 à 40."},
                Objectifs=new[]{ Parler("brasero_gardien","Allumer les braseros du Gardien",2), Tuer("boss_mines_30","Vaincre le Gardien d'argent lunaire",1), Collecter("relique_argent","Prendre la relique d'argent",1) },
                Xp=1480, Or=1090, DeblocageId="specialisation",
                Items=new[]{ new RecompenseItemT3("cristal_royal",2) } },
            new QueteT3 {
                Id="descente_adamantite", Titre="La descente d'adamantite",
                Chapitre="Mines 31-40 — l'adamantite", ZoneId="mines_31_40",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=30,
                PrerequisId="gardien_argent",
                EtageMin=31, EtageMax=34, BossGate=0,
                DonneurId="pnj_eclaireuse_mines", DonneurNom="L'éclaireuse des Mines",
                LieuDepart="Salle du Gardien d'argent (étage 30)", LieuFin="Veines d'adamantite (étage 34)",
                DialogueIntro=new[]{"L'adamantite est le métal des légendes de Bram. Le voici.", "Trois minerais, et les golems qui dorment dans les veines."},
                DialogueFin=new[]{"Le palier du 35e est proche. Souffle un peu, tu l'as gagné."},
                Objectifs=new[]{ Collecter("minerai_adamantite","Ramasser du minerai d'adamantite",3), Tuer("golem_adamantite","Briser des golems d'adamantite",4) },
                Xp=1190, Or=1290 },
            new QueteT3 {
                Id="palier_trentecinq", Titre="Le palier du 35e",
                Chapitre="Mines 31-40 — l'adamantite", ZoneId="mines_31_40",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=30,
                PrerequisId="descente_adamantite",
                EtageMin=35, EtageMax=35, BossGate=0,
                DonneurId="pnj_contremaitre_mines", DonneurNom="La contremaître des Mines",
                LieuDepart="Veines d'adamantite (étage 34)", LieuFin="Palier sûr (étage 35)",
                DialogueIntro=new[]{"Dernier grand palier avant le cœur de la montagne.", "Dégage les araignées, le comptoir du 45e est encore loin."},
                DialogueFin=new[]{"Voie libre. Le cœur de montagne affleure en dessous."},
                Objectifs=new[]{ Atteindre("mines_palier35","Atteindre le palier sûr du 35e étage",1), Tuer("araignee_galerie","Dégager les araignées des galeries",6) },
                Xp=790, Or=1520,
                Items=new[]{ new RecompenseItemT3("potion_doree",2) } },
            new QueteT3 {
                Id="coeur_montagne_q", Titre="Le cœur qui affleure",
                Chapitre="Mines 31-40 — l'adamantite", ZoneId="mines_31_40",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=31,
                PrerequisId="palier_trentecinq",
                EtageMin=36, EtageMax=39, BossGate=0,
                DonneurId="pnj_conservateur", DonneurNom="Le conservateur",
                LieuDepart="Palier sûr (étage 35)", LieuFin="Affleurements du cœur (étage 39)",
                DialogueIntro=new[]{"Le cœur de montagne bat sous la pierre, on l'entend d'ici.", "Deux éclats du cœur, et les taupes qui le rongent."},
                DialogueFin=new[]{"Le Gardien d'adamantite garde l'étage 40. Braseros, comme toujours."},
                Objectifs=new[]{ Collecter("coeur_montagne","Ramasser des éclats du cœur de montagne",2), Tuer("taupe_adamantite","Chasser les taupes d'adamantite",6) },
                Xp=1290, Or=1800 },
            new QueteT3 {
                Id="gardien_adamantite", Titre="Le Gardien d'adamantite",
                Chapitre="Mines 31-40 — l'adamantite", ZoneId="mines_31_40",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=31,
                PrerequisId="coeur_montagne_q",
                EtageMin=40, EtageMax=40, BossGate=40,
                DonneurId="pnj_eclaireuse_mines", DonneurNom="L'éclaireuse des Mines",
                LieuDepart="Affleurements du cœur (étage 39)", LieuFin="Salle du Gardien d'adamantite (étage 40)",
                DialogueIntro=new[]{"C'est le plus dur des Gardiens. Braseros, dos, patience.", "Sa relique ouvre les dernières galeries, 41 à 50."},
                DialogueFin=new[]{"Ouvert. Plus que dix étages avant le cœur de la montagne."},
                Objectifs=new[]{ Parler("brasero_gardien","Allumer les braseros du Gardien",2), Tuer("boss_mines_40","Vaincre le Gardien d'adamantite",1), Collecter("relique_adamantite","Prendre la relique d'adamantite",1) },
                Xp=1580, Or=2120,
                Items=new[]{ new RecompenseItemT3("cuir_draconique",2) } },
            new QueteT3 {
                Id="dernieres_galeries", Titre="Les dernières galeries",
                Chapitre="Mines 41-50 — le cœur de la montagne", ZoneId="mines_41_50",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=32,
                PrerequisId="gardien_adamantite",
                EtageMin=41, EtageMax=45, BossGate=0,
                DonneurId="pnj_eclaireuse_mines", DonneurNom="L'éclaireuse des Mines",
                LieuDepart="Salle du Gardien d'adamantite (étage 40)", LieuFin="Palier sûr (étage 45)",
                DialogueIntro=new[]{"Le cristal astral éclaire sans flamme, comme des étoiles enterrées.", "Trois cristaux, huit slimes, et le palier du 45e au bout."},
                DialogueFin=new[]{"Dernier comptoir au 45e. Fais le plein, le seuil est en dessous."},
                Objectifs=new[]{ Collecter("cristal_astral","Ramasser des cristaux astraux",3), Tuer("slime_cristal","Libérer des slimes de cristal",8), Atteindre("mines_palier45","Atteindre le palier sûr du 45e étage",1) },
                Xp=1290, Or=2500 },
            new QueteT3 {
                Id="seuil_cinquante", Titre="Le seuil du 50e",
                Chapitre="Mines 41-50 — le cœur de la montagne", ZoneId="mines_41_50",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=33,
                PrerequisId="dernieres_galeries",
                EtageMin=46, EtageMax=49, BossGate=0,
                DonneurId="pnj_marchand_mines", DonneurNom="Le marchand des Mines",
                LieuDepart="Palier sûr (étage 45)", LieuFin="Seuil du 50e étage",
                DialogueIntro=new[]{"Un cœur d'étoile dort dans la galerie du 49e. Un seul.", "Prends-le, brise les golems du seuil, touche la porte du 50e."},
                DialogueFin=new[]{"La porte du cœur est devant toi. On y est, héros."},
                Objectifs=new[]{ Collecter("coeur_etoile","Ramasser un cœur d'étoile",1), Tuer("golem_coeur","Briser les golems du seuil",4), Parler("porte_cinquante","Toucher la porte du 50e étage",1) },
                Xp=1290, Or=2950,
                Items=new[]{ new RecompenseItemT3("potion_doree",2) } },
            new QueteT3 {
                Id="gardien_coeur_montagne", Titre="Le Gardien du cœur de la montagne",
                Chapitre="Mines 41-50 — le cœur de la montagne", ZoneId="mines_41_50",
                Famille=FamilleQueteT3.Histoire, NiveauRequis=34,
                PrerequisId="seuil_cinquante",
                EtageMin=50, EtageMax=50, BossGate=50,
                DonneurId="pnj_eclaireuse_mines", DonneurNom="L'éclaireuse des Mines",
                LieuDepart="Seuil du 50e étage", LieuFin="Cœur de la montagne (étage 50)",
                DialogueIntro=new[]{"Le dernier Gardien. Braseros, puis tout ce que tu as appris.", "Le cœur de la montagne battra pour Aubelia, pas contre elle."},
                DialogueFin=new[]{"Il bat doucement, comme un cœur apaisé. Niveau 35, descente complète !"},
                Objectifs=new[]{ Parler("brasero_gardien","Allumer les braseros du Gardien",2), Tuer("boss_mines_50","Vaincre le Gardien du cœur de la montagne",1), Collecter("relique_coeur_montagne","Prendre la relique du cœur de montagne",1) },
                Xp=1760, Or=3480, DeblocageId="mines_50",
                Items=new[]{ new RecompenseItemT3("coeur_montagne",2), new RecompenseItemT3("potion_doree",3) } },
        };

        /// <summary>Habitants des paliers + contrats répétables par tranche :
        /// parallèles à l'histoire, donneurs sur place, abandonnables.</summary>
        public static readonly QueteT3[] Secondaires =
        {
            new QueteT3 {
                Id="mineur_blesse", Titre="Le mineur blessé",
                Chapitre="Mines — habitants", ZoneId="mines_1_10",
                Famille=FamilleQueteT3.Habitants, NiveauRequis=21,
                PrerequisId="palier_cinq",
                EtageMin=5, EtageMax=5, BossGate=0,
                DonneurId="pnj_mineur_blesse", DonneurNom="Le mineur blessé",
                LieuDepart="Palier sûr (étage 5)", LieuFin="Palier sûr (étage 5)",
                DialogueIntro=new[]{"Une poutre m'est tombée sur la jambe, je peux plus descendre.", "Trois herbes de brume, et je remonte par l'ascenseur."},
                DialogueFin=new[]{"Merci. La contremaître te doit une tournée, et moi aussi."},
                Objectifs=new[]{ Collecter("herbe_brume","Ramasser de l'herbe de brume",3) },
                Xp=180, Or=120 },
            new QueteT3 {
                Id="carte_mines", Titre="Cartographier les galeries",
                Chapitre="Mines — habitants", ZoneId="mines_11_20",
                Famille=FamilleQueteT3.Habitants, NiveauRequis=25,
                PrerequisId="palier_quinze",
                EtageMin=15, EtageMax=15, BossGate=0,
                DonneurId="pnj_cartographe", DonneurNom="Le cartographe",
                LieuDepart="Palier sûr (étage 15)", LieuFin="Palier sûr (étage 15)",
                DialogueIntro=new[]{"Mes cartes s'arrêtent au 10e étage, c'est une honte.", "Deux fragments de carte des galeries, je complète le plan."},
                DialogueFin=new[]{"Parfait. La carte des Mines aura ton nom en marge."},
                Objectifs=new[]{ Collecter("fragment_carte","Ramasser des fragments de carte",2) },
                Xp=260, Or=200 },
            new QueteT3 {
                Id="forge_campagne", Titre="La forge de campagne",
                Chapitre="Mines — habitants", ZoneId="mines_21_30",
                Famille=FamilleQueteT3.Habitants, NiveauRequis=28,
                PrerequisId="palier_vingtcinq",
                EtageMin=25, EtageMax=25, BossGate=0,
                DonneurId="pnj_forgeron_mines", DonneurNom="Le forgeron des Mines",
                LieuDepart="Palier sûr (étage 25)", LieuFin="Palier sûr (étage 25)",
                DialogueIntro=new[]{"Ma forge de campagne manque d'argent lunaire pour les réparations.", "Trois minerais, et je te répare tout, gratuitement, toujours."},
                DialogueFin=new[]{"Voilà de quoi tenir. Reviens quand ta lame aura soif de lueur."},
                Objectifs=new[]{ Collecter("minerai_argent_lunaire","Ramasser du minerai d'argent lunaire",3) },
                Xp=340, Or=300 },
            new QueteT3 {
                Id="rep_minerai", Titre="Fer pour la forge (répétable)",
                Chapitre="Mines — contrats", ZoneId="mines_1_10",
                Famille=FamilleQueteT3.Contrats, NiveauRequis=20,
                PrerequisId="profondeurs",
                EtageMin=1, EtageMax=10, BossGate=0,
                DonneurId="pnj_bram_forgeron", DonneurNom="Bram, le forgeron",
                LieuDepart="Entrée des Mines", LieuFin="Entrée des Mines",
                DialogueIntro=new[]{"La forge a toujours faim de fer. Cinq minerais, comptant.", "Répétable : reviens quand tu veux, je paie pareil."},
                DialogueFin=new[]{"Cinq beaux minerais ! L'or circule, la forge chante."},
                Objectifs=new[]{ Collecter("minerai_fer","Ramasser du minerai de fer",5) },
                Xp=220, Or=180 },
            new QueteT3 {
                Id="rep_cristaux", Titre="Éclats pour le musée (répétable)",
                Chapitre="Mines — contrats", ZoneId="mines_1_10",
                Famille=FamilleQueteT3.Contrats, NiveauRequis=23,
                PrerequisId="cristaux_profonds",
                EtageMin=8, EtageMax=10, BossGate=0,
                DonneurId="pnj_conservateur", DonneurNom="Le conservateur",
                LieuDepart="Galeries de cristal (étage 9)", LieuFin="Galeries de cristal (étage 9)",
                DialogueIntro=new[]{"Les éclats qui chantent font la fierté du musée. Trois, s'il te plaît.", "Répétable : la vitrine n'est jamais assez belle."},
                DialogueFin=new[]{"Trois éclats qui chantent ! Le musée n'a jamais été aussi beau."},
                Objectifs=new[]{ Collecter("eclat_cristal","Ramasser des éclats de cristal",3) },
                Xp=300, Or=320 },
            new QueteT3 {
                Id="contrat_profondeurs", Titre="Contrat : matériaux des profondeurs",
                Chapitre="Mines — contrats", ZoneId="mines_1_10",
                Famille=FamilleQueteT3.Contrats, NiveauRequis=23,
                PrerequisId="gardien_profondeurs",
                EtageMin=4, EtageMax=10, BossGate=0,
                DonneurId="pnj_bram_forgeron", DonneurNom="Bram, le forgeron",
                LieuDepart="Salle du Gardien (étage 10)", LieuFin="Salle du Gardien (étage 10)",
                DialogueIntro=new[]{"Pour accorder les lames, il me faut la matière des profondeurs.", "Trois fers, trois éclats. Je paie le prix fort. Répétable."},
                DialogueFin=new[]{"La matière des accordages ! Ta lame peut changer d'élément."},
                Objectifs=new[]{ Collecter("minerai_fer","Ramasser du minerai de fer",3), Collecter("eclat_cristal","Ramasser des éclats de cristal",3) },
                Xp=380, Or=450 },
            new QueteT3 {
                Id="contrat_gardien", Titre="Contrat : le Gardien des profondeurs",
                Chapitre="Mines — contrats", ZoneId="mines_1_10",
                Famille=FamilleQueteT3.Contrats, NiveauRequis=24,
                PrerequisId="gardien_profondeurs",
                EtageMin=10, EtageMax=10, BossGate=0,
                DonneurId="pnj_conservateur", DonneurNom="Le conservateur",
                LieuDepart="Salle du Gardien (étage 10)", LieuFin="Salle du Gardien (étage 10)",
                DialogueIntro=new[]{"Le Gardien s'est reformé : la pierre se souvient.", "Braseros, combat, éclats de sa salle. Répétable, Éprouvé possible."},
                DialogueFin=new[]{"La salle chante à nouveau, doucement. Merci, héros des profondeurs."},
                Objectifs=new[]{ Parler("brasero_gardien","Allumer les braseros du Gardien",2), Tuer("gardien","Vaincre le Gardien des profondeurs",1) },
                Xp=520, Or=600 },
            new QueteT3 {
                Id="contrat_acier", Titre="Contrat : acier noir des galeries",
                Chapitre="Mines — contrats", ZoneId="mines_11_20",
                Famille=FamilleQueteT3.Contrats, NiveauRequis=26,
                PrerequisId="gardien_acier",
                EtageMin=11, EtageMax=20, BossGate=0,
                DonneurId="pnj_contremaitre_mines", DonneurNom="La contremaître des Mines",
                LieuDepart="Salle du Gardien d'acier (étage 20)", LieuFin="Salle du Gardien d'acier (étage 20)",
                DialogueIntro=new[]{"Les poutres des étages 11 à 20 demandent de l'acier noir.", "Cinq minerais, six taupes. Répétable, payé comptant."},
                DialogueFin=new[]{"De quoi refaire les poutres. Reviens quand tu veux."},
                Objectifs=new[]{ Collecter("minerai_acier_noir","Ramasser du minerai d'acier noir",5), Tuer("taupe_acier","Chasser les taupes d'acier",6) },
                Xp=640, Or=800 },
            new QueteT3 {
                Id="contrat_argent", Titre="Contrat : argent lunaire et azur",
                Chapitre="Mines — contrats", ZoneId="mines_21_30",
                Famille=FamilleQueteT3.Contrats, NiveauRequis=29,
                PrerequisId="gardien_argent",
                EtageMin=21, EtageMax=30, BossGate=0,
                DonneurId="pnj_marchand_mines", DonneurNom="Le marchand des Mines",
                LieuDepart="Salle du Gardien d'argent (étage 30)", LieuFin="Salle du Gardien d'argent (étage 30)",
                DialogueIntro=new[]{"Mes clients de la ville s'arrachent l'argent lunaire.", "Quatre minerais, trois cristaux azur. Répétable, prix d'ami."},
                DialogueFin=new[]{"Magnifique. La ville va se battre pour ça, tu vas voir."},
                Objectifs=new[]{ Collecter("minerai_argent_lunaire","Ramasser du minerai d'argent lunaire",4), Collecter("cristal_azur","Ramasser des cristaux azur",3) },
                Xp=780, Or=1100 },
            new QueteT3 {
                Id="contrat_adamantite", Titre="Contrat : adamantite des profondeurs",
                Chapitre="Mines — contrats", ZoneId="mines_31_40",
                Famille=FamilleQueteT3.Contrats, NiveauRequis=31,
                PrerequisId="gardien_adamantite",
                EtageMin=31, EtageMax=40, BossGate=0,
                DonneurId="pnj_bram_forgeron", DonneurNom="Bram, le forgeron",
                LieuDepart="Salle du Gardien d'adamantite (étage 40)", LieuFin="Salle du Gardien d'adamantite (étage 40)",
                DialogueIntro=new[]{"L'adamantite, c'est la matière des +8, +9, +10. J'en veux.", "Quatre minerais, quatre golems. Répétable, je paie très bien."},
                DialogueFin=new[]{"De l'adamantite ! Ta pièce va luire comme une étoile."},
                Objectifs=new[]{ Collecter("minerai_adamantite","Ramasser du minerai d'adamantite",4), Tuer("golem_adamantite","Briser des golems d'adamantite",4) },
                Xp=950, Or=1600 },
            new QueteT3 {
                Id="contrat_coeur", Titre="Contrat : le cœur de la montagne",
                Chapitre="Mines — contrats", ZoneId="mines_41_50",
                Famille=FamilleQueteT3.Contrats, NiveauRequis=34,
                PrerequisId="gardien_coeur_montagne",
                EtageMin=41, EtageMax=50, BossGate=0,
                DonneurId="pnj_conservateur", DonneurNom="Le conservateur",
                LieuDepart="Cœur de la montagne (étage 50)", LieuFin="Cœur de la montagne (étage 50)",
                DialogueIntro=new[]{"Le cœur de montagne et le cristal astral : le sommet de la forge.", "Deux éclats du cœur, trois cristaux astraux. Répétable."},
                DialogueFin=new[]{"Le sommet de la matière. Aubelia n'a jamais rien vu de tel."},
                Objectifs=new[]{ Collecter("coeur_montagne","Ramasser des éclats du cœur de montagne",2), Collecter("cristal_astral","Ramasser des cristaux astraux",3) },
                Xp=1200, Or=2400 },
            new QueteT3 {
                Id="rep_cuir_mines", Titre="Cuir des galeries (répétable)",
                Chapitre="Mines — contrats", ZoneId="mines_11_20",
                Famille=FamilleQueteT3.Contrats, NiveauRequis=24,
                PrerequisId="galeries_acier",
                EtageMin=11, EtageMax=20, BossGate=0,
                DonneurId="pnj_marchand_mines", DonneurNom="Le marchand des Mines",
                LieuDepart="Palier sûr (étage 15)", LieuFin="Palier sûr (étage 15)",
                DialogueIntro=new[]{"Le cuir renforcé des bêtes des galeries part comme des petits pains.", "Cinq pièces, comptant. Répétable."},
                DialogueFin=new[]{"Cinq beaux cuirs ! Mon étal va avoir de l'allure."},
                Objectifs=new[]{ Collecter("cuir_renforce","Ramasser du cuir renforcé",5) },
                Xp=420, Or=520 },
        };

        public static QueteT3 ParId(string id)
        {
            foreach (var q in Histoire) if (q.Id == id) return q;
            foreach (var q in Secondaires) if (q.Id == id) return q;
            return null;
        }

        /// <summary>Boss-gates dans l'ordre : vaincre celui de l'étage N
        /// ouvre les étages N+1..N+10 (ascenseur des paliers sûrs inclus).</summary>
        public static readonly int[] BossGates = { 10, 20, 30, 40, 50 };
        /// <summary>Paliers sûrs (ascenseur + comptoir) tous les 10 étages,
        /// décalés de 5 par rapport aux boss : repos entre deux descentes.</summary>
        public static readonly int[] PaliersSurs = { 5, 15, 25, 35, 45 };

        public static string TrancheDeEtage(int etage) =>
            etage <= 10 ? "mines_1_10" : etage <= 20 ? "mines_11_20" :
            etage <= 30 ? "mines_21_30" : etage <= 40 ? "mines_31_40" :
            "mines_41_50";

        public static string NomZone(string zoneId) => zoneId switch
        {
            "mines_1_10" => "Mines — étages 1 à 10",
            "mines_11_20" => "Mines — étages 11 à 20",
            "mines_21_30" => "Mines — étages 21 à 30",
            "mines_31_40" => "Mines — étages 31 à 40",
            "mines_41_50" => "Mines — étages 41 à 50",
            "ville" => "Ville d'Aubelia",
            _ => zoneId ?? "",
        };

        /// <summary>Normalise un id de zone rapporté par le Monde
        /// (mines, mines_etage_7, zone_mines_23, entree_mines…) vers la
        /// tranche. "" si inconnu (signal non filtré).</summary>
        public static string NormaliserZone(string zoneId)
        {
            if (string.IsNullOrEmpty(zoneId)) return "";
            string z = zoneId.StartsWith("zone_") ? zoneId.Substring(5) : zoneId;
            switch (z)
            {
                case "mines_1_10": case "mines_11_20": case "mines_21_30":
                case "mines_31_40": case "mines_41_50": return z;
                case "mines": case "entree_mines": return "mines_1_10";
            }
            // mines_etage_7 / mines_7 / etage_23 -> tranche par numéro.
            string chiffres = "";
            foreach (char c in z) if (char.IsDigit(c)) chiffres += c;
            if (z.Contains("mine") || z.Contains("etage"))
                if (int.TryParse(chiffres, out int etage) && etage >= 1)
                    return TrancheDeEtage(Math.Min(50, etage));
            return "";
        }
    }
}
