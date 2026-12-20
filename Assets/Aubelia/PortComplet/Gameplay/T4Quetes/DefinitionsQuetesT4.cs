// Définitions T4 (Acte II élémentaire, niveaux 35-50) — lot
// Quêtes/Interface T4, 2026-12-15. Données Godot reprises de
// zones_elementaires.gd (6 cartes hiver→foret_profonde→braise→brume→
// pierre→coeur, 12 branches par paires, villages, PNJ nommés, monstres,
// gates glace/ronces/brume/rocher) et RESEQUENCÉES après la descente
// T3 : Godot ouvrait les élémentaires aux niveaux 20-44, ici c'est la
// tranche 35->50 du PLAN (2,5 niveaux par carte principale).
// Règles Dave : dialogues 2 lignes / 1 ligne (<=110 car.), donneur
// suivant là où la précédente finit, retour au donneur pour la
// remise (Dave, 2026-12-19),
// objectifs ordonnés (services du village, préparation, gate, gardien).
// XP histoire zéro grind sur la courbe EtatJoueurT1 : 33 780 (niv. 35
// exact, fin T3) -> 70 830 (niv. 50 exact) en 24 quêtes, sans contrat
// ni combat obligatoires. Éveil (niv. 50) accordé par le boss final ;
// le contenu d'endgame reste T5.
using System;
using Aubelia.PortComplet.Gameplay.T1Quetes;

namespace Aubelia.PortComplet.Gameplay.T4Quetes
{
    public enum FamilleQueteT4 { Histoire, Habitants, Contrats, Deblocage }

    public sealed class ObjectifT4
    {
        public TypeObjectifT1 Type;
        public string CibleId;
        public string Libelle;
        public int Quantite = 1;
        public ObjectifT4(TypeObjectifT1 type, string cible, string libelle, int qte = 1)
        { Type = type; CibleId = cible; Libelle = libelle; Quantite = Math.Max(1, qte); }
    }

    public sealed class RecompenseItemT4
    {
        public string ItemId; public int Quantite;
        public RecompenseItemT4(string id, int qte) { ItemId = id; Quantite = qte; }
    }

    public sealed class QueteT4
    {
        public string Id, Titre, Chapitre, ZoneId; // elem_hiver… ou branche
        public FamilleQueteT4 Famille;
        public int NiveauRequis;
        public string PrerequisId = "";
        public string DonneurId, DonneurNom, LieuDepart, LieuFin;
        public string[] DialogueIntro, DialogueFin; // 2 lignes / 1 ligne
        public ObjectifT4[] Objectifs;
        public int Xp, Or;
        public RecompenseItemT4[] Items = Array.Empty<RecompenseItemT4>();
        public string DeblocageId = ""; // carte_<zone>, eveil
        public bool Repetables => Famille == FamilleQueteT4.Contrats;
        public bool Abandonnable => Famille != FamilleQueteT4.Histoire
                                    && Famille != FamilleQueteT4.Deblocage;
    }

    /// <summary>Carte élémentaire principale ou branche (6 + 12).
    /// Gate = obstacle element_env Godot qui verrouille la sortie est
    /// ("" au Cœur et sur la plupart des branches) ; AccordageGate =
    /// accordage de forge qui l'ouvre (braise/rosee/brume/pierre).</summary>
    public sealed class ZoneElementaireT4
    {
        public string Id, Nom, Village, Element, Gate, AccordageGate;
        public string ParentId = "";   // "" = carte principale
        public string Cible = "";      // branche : farm/boss/puzzle/donjon
        public string BossNom = "";    // branche boss/donjon, Cœur
        public int NiveauMin, NiveauMax, PalierMateriaux; // 4..6 (hauts)
        public string[] Monstres;      // ids à spawner (Monde/Combat)
        public bool Principale => ParentId.Length == 0;
    }

    /// <summary>Village (6) ou camp de branche (12) et ses services :
    /// auberge (repos), forge (amélioration + accordage, clé des gates),
    /// marchand (consommables + matériaux T4 en stock limité, jamais
    /// T5/T6), panneau de contrats. PNJ nommés Godot.</summary>
    public sealed class VillageT4
    {
        public string ZoneId, Nom;
        public string AubergisteId, AubergisteNom;
        public string ForgeronId, ForgeronNom;
        public string MarchandId, MarchandNom;
        public bool Auberge, Forge, Marchand, PanneauContrats;
    }

    public static class DefinitionsQuetesT4
    {
        static ObjectifT4 Tuer(string c, string l, int n = 1) =>
            new ObjectifT4(TypeObjectifT1.Tuer, c, l, n);
        static ObjectifT4 Collecter(string c, string l, int n = 1) =>
            new ObjectifT4(TypeObjectifT1.Collecter, c, l, n);
        static ObjectifT4 Parler(string c, string l, int n = 1) =>
            new ObjectifT4(TypeObjectifT1.Parler, c, l, n);
        static ObjectifT4 Atteindre(string c, string l) =>
            new ObjectifT4(TypeObjectifT1.Atteindre, c, l);

        /// <summary>6 cartes principales, ordre Godot, niveaux reséquencés
        /// 35-50, paliers matériaux hauts (T4 hiver/forêt, T5 braise/
        /// brume, T6 pierre/Cœur — branches au palier de leur cible).</summary>
        public static readonly ZoneElementaireT4[] Principales =
        {
            new ZoneElementaireT4 { Id="elem_hiver", Nom="Val de Givre",
                Village="Givreval", Element="eau", Gate="glace",
                AccordageGate="rosee", NiveauMin=35, NiveauMax=37,
                PalierMateriaux=4,
                Monstres=new[]{"loup_neiges","loutre_glaces","slime_givre","chauve_souris_boreale"} },
            new ZoneElementaireT4 { Id="elem_foret_profonde", Nom="Forêt profonde",
                Village="Racinebasse", Element="nature", Gate="ronces",
                AccordageGate="braise", NiveauMin=38, NiveauMax=40,
                PalierMateriaux=4,
                Monstres=new[]{"dryade_profonde","araignee_racines","loup_sylvestre","slime_seve_ancienne"} },
            new ZoneElementaireT4 { Id="elem_braise", Nom="Terres de braise",
                Village="Cendrefour", Element="feu", Gate="brume",
                AccordageGate="brume", NiveauMin=40, NiveauMax=42,
                PalierMateriaux=5,
                Monstres=new[]{"slime_braise","scarabee_cendre","gobelin_fournaises","chauve_souris_suie"} },
            new ZoneElementaireT4 { Id="elem_brume", Nom="Marais de brume",
                Village="Voilebas", Element="ombre", Gate="rocher",
                AccordageGate="pierre", NiveauMin=43, NiveauMax=45,
                PalierMateriaux=5,
                Monstres=new[]{"araignee_brume","chauve_souris_spectrale","rat_marais","dryade_voilee"} },
            new ZoneElementaireT4 { Id="elem_pierre", Nom="Hautes-Pierres",
                Village="Taillebasse", Element="terre", Gate="glace",
                AccordageGate="rosee", NiveauMin=45, NiveauMax=47,
                PalierMateriaux=6,
                Monstres=new[]{"scarabee_granit","rat_eboulis","gobelin_tailleur","slime_gravier"} },
            new ZoneElementaireT4 { Id="elem_coeur", Nom="Cœur élémentaire",
                Village="Seuil du Cœur", Element="lumiere", Gate="",
                AccordageGate="", NiveauMin=48, NiveauMax=50,
                PalierMateriaux=6, BossNom="Gardien du Cœur élémentaire",
                Monstres=new[]{"slime_coeur","dryade_primordiale","araignee_coeur","chauve_souris_aurore"} },
        };

        /// <summary>12 branches Godot par paires (farm + boss/puzzle/
        /// donjon), niveaux reséquencés dans la fenêtre de leur carte.</summary>
        public static readonly ZoneElementaireT4[] Branches =
        {
            new ZoneElementaireT4 { Id="lac_miroir", Nom="Lac Miroir",
                Village="Camp du Lac Miroir", Element="eau", Gate="",
                AccordageGate="", ParentId="elem_hiver", Cible="farm",
                NiveauMin=36, NiveauMax=37, PalierMateriaux=4,
                Monstres=new[]{"loutre_lac_miroir","slime_banquise","loup_lac","chauve_souris_glaces"} },
            new ZoneElementaireT4 { Id="crevasse_givre", Nom="Crevasse de Givre",
                Village="Abri de la Crevasse", Element="eau", Gate="",
                AccordageGate="", ParentId="elem_hiver", Cible="boss",
                BossNom="Mammouth de la Crevasse",
                NiveauMin=37, NiveauMax=38, PalierMateriaux=5,
                Monstres=new[]{"loup_crevasse","slime_crevasse","loutre_profondeurs","geant_glace"} },
            new ZoneElementaireT4 { Id="clairiere_seve", Nom="Clairière de Sève",
                Village="Camp de la Sève", Element="nature", Gate="",
                AccordageGate="", ParentId="elem_foret_profonde", Cible="farm",
                NiveauMin=39, NiveauMax=40, PalierMateriaux=4,
                Monstres=new[]{"dryade_seve","slime_seve_doree","araignee_clairieres","loup_clairiere"} },
            new ZoneElementaireT4 { Id="nid_racines", Nom="Nid des Racines",
                Village="Camp du Nid", Element="nature", Gate="ronces",
                AccordageGate="braise", ParentId="elem_foret_profonde",
                Cible="puzzle", NiveauMin=40, NiveauMax=41, PalierMateriaux=5,
                Monstres=new[]{"araignee_nid","dryade_racines","slime_mousse","loup_racines"} },
            new ZoneElementaireT4 { Id="champs_cendre", Nom="Champs de Cendre",
                Village="Camp des Champs", Element="feu", Gate="",
                AccordageGate="", ParentId="elem_braise", Cible="farm",
                NiveauMin=41, NiveauMax=42, PalierMateriaux=5,
                Monstres=new[]{"slime_champs_cendre","scarabee_champs","gobelin_moissonneur","chauve_souris_champs"} },
            new ZoneElementaireT4 { Id="fournaise_ancienne", Nom="Fournaise Ancienne",
                Village="Abri de la Fournaise", Element="feu", Gate="",
                AccordageGate="", ParentId="elem_braise", Cible="boss",
                BossNom="Cœur de Fournaise",
                NiveauMin=42, NiveauMax=43, PalierMateriaux=6,
                Monstres=new[]{"gobelin_fondeur","scarabee_magma","slime_magma","geant_scories"} },
            new ZoneElementaireT4 { Id="tourbieres_voile", Nom="Tourbières du Voile",
                Village="Camp des Tourbières", Element="ombre", Gate="",
                AccordageGate="", ParentId="elem_brume", Cible="farm",
                NiveauMin=44, NiveauMax=45, PalierMateriaux=5,
                Monstres=new[]{"rat_tourbieres","araignee_tourbieres","dryade_tourbieres","chauve_souris_tourbieres"} },
            new ZoneElementaireT4 { Id="voile_perdu", Nom="Voile Perdu",
                Village="Camp du Voile Perdu", Element="ombre", Gate="brume",
                AccordageGate="brume", ParentId="elem_brume", Cible="puzzle",
                NiveauMin=45, NiveauMax=46, PalierMateriaux=6,
                Monstres=new[]{"chauve_souris_voile_perdu","araignee_spectrale","rat_spectral","dryade_perdue"} },
            new ZoneElementaireT4 { Id="carriere_adamantite", Nom="Carrière d'Adamantite",
                Village="Camp de la Carrière", Element="terre", Gate="",
                AccordageGate="", ParentId="elem_pierre", Cible="farm",
                NiveauMin=46, NiveauMax=47, PalierMateriaux=5,
                Monstres=new[]{"scarabee_carriere","rat_carriere","gobelin_carrier","slime_poussiere_carriere"} },
            new ZoneElementaireT4 { Id="tombe_tailleur", Nom="Tombe du Tailleur",
                Village="Camp de la Tombe", Element="terre", Gate="",
                AccordageGate="", ParentId="elem_pierre", Cible="donjon",
                BossNom="Gardien de la Tombe",
                NiveauMin=47, NiveauMax=48, PalierMateriaux=6,
                Monstres=new[]{"scarabee_funeraire","gobelin_pillard_tombe","rat_cryptes_pierre","geant_funeraire"} },
            new ZoneElementaireT4 { Id="jardins_aurore", Nom="Jardins d'Aurore",
                Village="Camp des Jardins", Element="lumiere", Gate="",
                AccordageGate="", ParentId="elem_coeur", Cible="farm",
                NiveauMin=49, NiveauMax=50, PalierMateriaux=6,
                Monstres=new[]{"dryade_aurore","slime_aurore","araignee_aurore","chauve_souris_aurore_vive"} },
            new ZoneElementaireT4 { Id="sanctuaire_sept", Nom="Sanctuaire des Sept",
                Village="Camp du Sanctuaire", Element="lumiere", Gate="",
                AccordageGate="", ParentId="elem_coeur", Cible="donjon",
                BossNom="Septième Gardien",
                NiveauMin=50, NiveauMax=50, PalierMateriaux=6,
                Monstres=new[]{"dryade_sanctuaire","slime_sanctuaire","araignee_sanctuaire","chauve_souris_sanctuaire"} },
        };

        /// <summary>Villages des 6 cartes : auberge + forge + marchand +
        /// panneau, PNJ nommés Godot (rôles de service assignés ici).</summary>
        public static readonly VillageT4[] Villages =
        {
            new VillageT4 { ZoneId="elem_hiver", Nom="Givreval",
                AubergisteId="pnj_mira_givreval", AubergisteNom="Mira de Givreval",
                ForgeronId="pnj_tomas_givre", ForgeronNom="Tomas le Givré",
                MarchandId="pnj_seve_louise", MarchandNom="Sève-Louise",
                Auberge=true, Forge=true, Marchand=true, PanneauContrats=true },
            new VillageT4 { ZoneId="elem_foret_profonde", Nom="Racinebasse",
                AubergisteId="pnj_pelerin_sans_carte", AubergisteNom="Pèlerin sans carte",
                ForgeronId="pnj_bois_debout", ForgeronNom="Bois-Debout",
                MarchandId="pnj_vieille_brindille", MarchandNom="Vieille Brindille",
                Auberge=true, Forge=true, Marchand=true, PanneauContrats=true },
            new VillageT4 { ZoneId="elem_braise", Nom="Cendrefour",
                AubergisteId="pnj_poussiere", AubergisteNom="Poussière",
                ForgeronId="pnj_fournaise", ForgeronNom="Fournaise",
                MarchandId="pnj_cendre_et_sel", MarchandNom="Cendre-et-Sel",
                Auberge=true, Forge=true, Marchand=true, PanneauContrats=true },
            new VillageT4 { ZoneId="elem_brume", Nom="Voilebas",
                AubergisteId="pnj_passeur_voilebas", AubergisteNom="Passeur de Voilebas",
                ForgeronId="pnj_mousse_claire", ForgeronNom="Mousse-Claire",
                MarchandId="pnj_archiviste_voile", MarchandNom="Archiviste du Voile",
                Auberge=true, Forge=true, Marchand=true, PanneauContrats=true },
            new VillageT4 { ZoneId="elem_pierre", Nom="Taillebasse",
                AubergisteId="pnj_granitine", AubergisteNom="Granitine",
                ForgeronId="pnj_maitre_tailleur", ForgeronNom="Maître Tailleur",
                MarchandId="pnj_pesee_juste", MarchandNom="Pesée Juste",
                Auberge=true, Forge=true, Marchand=true, PanneauContrats=true },
            new VillageT4 { ZoneId="elem_coeur", Nom="Seuil du Cœur",
                AubergisteId="pnj_gardienne_seuil", AubergisteNom="Gardienne du Seuil",
                ForgeronId="pnj_derniere_enclume", ForgeronNom="Dernière Enclume",
                MarchandId="pnj_celui_qui_est_revenu", MarchandNom="Celui qui est revenu",
                Auberge=true, Forge=true, Marchand=true, PanneauContrats=true },
        };

        /// <summary>Camps des 12 branches : forge d'accordage + panneau
        /// seulement (pas d'auberge ni de marchand : retour au village
        /// parent pour repos/vente, la branche reste une sortie courte).
        /// Forgeron = PNJ Godot de la branche.</summary>
        public static readonly VillageT4[] Camps =
        {
            new VillageT4 { ZoneId="lac_miroir", Nom="Camp du Lac Miroir",
                ForgeronId="pnj_patineur_perdu", ForgeronNom="Patineur perdu",
                Forge=true, PanneauContrats=true },
            new VillageT4 { ZoneId="crevasse_givre", Nom="Abri de la Crevasse",
                ForgeronId="pnj_sculpteur_glace", ForgeronNom="Sculpteur de glace",
                Forge=true, PanneauContrats=true },
            new VillageT4 { ZoneId="clairiere_seve", Nom="Camp de la Sève",
                ForgeronId="pnj_recolteuse_ambre", ForgeronNom="Récolteuse Ambre",
                Forge=true, PanneauContrats=true },
            new VillageT4 { ZoneId="nid_racines", Nom="Camp du Nid",
                ForgeronId="pnj_tisseuse_racines", ForgeronNom="Tisseuse de racines",
                Forge=true, PanneauContrats=true },
            new VillageT4 { ZoneId="champs_cendre", Nom="Camp des Champs",
                ForgeronId="pnj_moissonneuse_cendre", ForgeronNom="Moissonneuse de cendre",
                Forge=true, PanneauContrats=true },
            new VillageT4 { ZoneId="fournaise_ancienne", Nom="Abri de la Fournaise",
                ForgeronId="pnj_maitre_fondeur", ForgeronNom="Maître Fondeur",
                Forge=true, PanneauContrats=true },
            new VillageT4 { ZoneId="tourbieres_voile", Nom="Camp des Tourbières",
                ForgeronId="pnj_coupeuse_tourbe", ForgeronNom="Coupeuse de tourbe",
                Forge=true, PanneauContrats=true },
            new VillageT4 { ZoneId="voile_perdu", Nom="Camp du Voile Perdu",
                ForgeronId="pnj_cartographe_voile", ForgeronNom="Cartographe du voile",
                Forge=true, PanneauContrats=true },
            new VillageT4 { ZoneId="carriere_adamantite", Nom="Camp de la Carrière",
                ForgeronId="pnj_chef_carrier", ForgeronNom="Chef carrier",
                Forge=true, PanneauContrats=true },
            new VillageT4 { ZoneId="tombe_tailleur", Nom="Camp de la Tombe",
                ForgeronId="pnj_gardienne_tombe", ForgeronNom="Gardienne de la tombe",
                Forge=true, PanneauContrats=true },
            new VillageT4 { ZoneId="jardins_aurore", Nom="Camp des Jardins",
                ForgeronId="pnj_jardiniere_aurore", ForgeronNom="Jardinière d'aurore",
                Forge=true, PanneauContrats=true },
            new VillageT4 { ZoneId="sanctuaire_sept", Nom="Camp du Sanctuaire",
                ForgeronId="pnj_veilleur_sanctuaire", ForgeronNom="Veilleur du Sanctuaire",
                Forge=true, PanneauContrats=true },
        };

        /// <summary>Chaîne histoire Acte II 35->50, 4 quêtes par carte
        /// (arrivée services → chasse/récolte → préparation → gate/
        /// gardien), lieuDepart = lieuFin de la précédente (vérifié par
        /// valider_t4.py). Première quête : départ au Cœur de la
        /// montagne, là où T3 finit.</summary>
        public static readonly QueteT4[] Histoire =
        {
            // ---- Val de Givre / Givreval (35-37, gate glace → rosée) ----
            new QueteT4 {
                Id="route_du_givre", Titre="La route du givre",
                Chapitre="Acte II — Val de Givre (35-37)", ZoneId="elem_hiver",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=35,
                DonneurId="pnj_eclaireuse_mines", DonneurNom="L'éclaireuse des Mines",
                LieuDepart="Cœur de la montagne (étage 50)", LieuFin="Givreval",
                DialogueIntro=new[]{"Remonte à la surface : l'est de la forêt mène au Val de Givre.", "Givreval t'attend. Auberge, forge, marchand : fais le tour."},
                DialogueFin=new[]{"Mira et Tomas te connaissent déjà de nom. Bienvenue à Givreval."},
                Objectifs=new[]{ Atteindre("elem_hiver","Atteindre le Val de Givre"), Parler("pnj_mira_givreval","Parler à Mira, l'aubergiste"), Parler("pnj_tomas_givre","Parler à Tomas, le forgeron") },
                Xp=1140, Or=920 },
            new QueteT4 {
                Id="loups_des_neiges", Titre="Les loups des neiges",
                Chapitre="Acte II — Val de Givre (35-37)", ZoneId="elem_hiver",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=35,
                PrerequisId="route_du_givre",
                DonneurId="pnj_mira_givreval", DonneurNom="Mira de Givreval",
                LieuDepart="Givreval", LieuFin="Rivière de fonte",
                DialogueIntro=new[]{"Les loups des neiges rôdent dès que le vent tourne.", "Éclaircis la meute vers l'est, jusqu'à la rivière de fonte."},
                DialogueFin=new[]{"La route respire à nouveau. La rivière, elle, court trop vite."},
                Objectifs=new[]{ Tuer("loup_neiges","Chasser les loups des neiges",8), Collecter("cuir_ombre","Ramasser du cuir d'ombre",3) },
                Xp=1250, Or=1010 },
            new QueteT4 {
                Id="riviere_de_fonte", Titre="La rivière de fonte",
                Chapitre="Acte II — Val de Givre (35-37)", ZoneId="elem_hiver",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=36,
                PrerequisId="loups_des_neiges",
                DonneurId="pnj_tomas_givre", DonneurNom="Tomas le Givré",
                LieuDepart="Rivière de fonte", LieuFin="Bergerie de glace",
                DialogueIntro=new[]{"Ta lame a l'air gelée jusqu'au cœur. Un accordage de rosée, ça te parle ?", "Cristal royal d'abord, puis les loutres qui gardent le gué."},
                DialogueFin=new[]{"Lame accordée à la rosée : la rivière peut geler sous tes bottes."},
                Objectifs=new[]{ Collecter("cristal_royal","Ramasser du cristal royal",3), Tuer("loutre_glaces","Repousser les loutres des glaces",6), Parler("forge_givreval","Accorder ta lame à la rosée (forge de Givreval)") },
                Xp=1250, Or=1010,
                Items=new[]{ new RecompenseItemT4("potion_doree",2) } },
            new QueteT4 {
                Id="gate_de_glace", Titre="Le pont de glace",
                Chapitre="Acte II — Val de Givre (35-37)", ZoneId="elem_hiver",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=36,
                PrerequisId="riviere_de_fonte",
                DonneurId="pnj_seve_louise", DonneurNom="Sève-Louise",
                LieuDepart="Bergerie de glace", LieuFin="Rive est du Val de Givre",
                DialogueIntro=new[]{"Gèle la rivière avec ta lame de rosée, traverse droit devant.", "Le gardien de glace n'aime pas qu'on marche sur son pont."},
                DialogueFin=new[]{"Pont tenu. La Forêt profonde commence de l'autre côté."},
                Objectifs=new[]{ Parler("gate_glace_hiver","Geler la rivière (accordage de rosée)"), Tuer("gardien_glace","Vaincre le gardien de glace"), Collecter("relique_givre","Prendre la relique de givre") },
                Xp=1560, Or=1260, DeblocageId="carte_elem_foret_profonde",
                Items=new[]{ new RecompenseItemT4("cristal_royal",2) } },
            // ---- Forêt profonde / Racinebasse (38-40, gate ronces → braise) ----
            new QueteT4 {
                Id="racinebasse", Titre="Racinebasse écoute",
                Chapitre="Acte II — Forêt profonde (38-40)", ZoneId="elem_foret_profonde",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=37,
                PrerequisId="gate_de_glace",
                DonneurId="pnj_pelerin_sans_carte", DonneurNom="Pèlerin sans carte",
                LieuDepart="Rive est du Val de Givre", LieuFin="Racinebasse",
                DialogueIntro=new[]{"Les arbres sont plus vieux que la ville, et ils écoutent.", "Racinebasse est droit devant. Présente-toi à l'auberge et à la forge."},
                DialogueFin=new[]{"La forêt sait ton nom, maintenant. Ça peut servir."},
                Objectifs=new[]{ Atteindre("elem_foret_profonde","Atteindre la Forêt profonde"), Parler("pnj_pelerin_sans_carte","Parler au Pèlerin sans carte"), Parler("pnj_bois_debout","Parler à Bois-Debout, le forgeron") },
                Xp=1230, Or=1060 },
            new QueteT4 {
                Id="dryades_profondes", Titre="Les dryades profondes",
                Chapitre="Acte II — Forêt profonde (38-40)", ZoneId="elem_foret_profonde",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=38,
                PrerequisId="racinebasse",
                DonneurId="pnj_vieille_brindille", DonneurNom="Vieille Brindille",
                LieuDepart="Racinebasse", LieuFin="Clairière des racines",
                DialogueIntro=new[]{"La sève ancienne vaut de l'or, mais les dryades la gardent jalousement.", "Négocie à la lame, vers l'est. Trois fioles suffisent."},
                DialogueFin=new[]{"Belle sève. Les ronces de l'est, elles, ne négocient pas."},
                Objectifs=new[]{ Tuer("dryade_profonde","Affronter les dryades profondes",7), Collecter("seve","Ramasser de la sève épaisse",3) },
                Xp=1340, Or=1150 },
            new QueteT4 {
                Id="mur_de_ronces", Titre="Le mur de ronces",
                Chapitre="Acte II — Forêt profonde (38-40)", ZoneId="elem_foret_profonde",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=38,
                PrerequisId="dryades_profondes",
                DonneurId="pnj_bois_debout", DonneurNom="Bois-Debout",
                LieuDepart="Clairière des racines", LieuFin="Lisière des ronces",
                DialogueIntro=new[]{"Des ronces comme un mur, à l'est. Seule la braise en vient à bout.", "Orichalque pour la forge, araignées écartées, lame accordée."},
                DialogueFin=new[]{"Lame de braise prête. Les ronces vont reculer devant toi."},
                Objectifs=new[]{ Collecter("minerai_orichalque","Ramasser du minerai d'orichalque",3), Tuer("araignee_racines","Écarter les araignées des racines",6), Parler("forge_racinebasse","Accorder ta lame à la braise (forge de Racinebasse)") },
                Xp=1340, Or=1150,
                Items=new[]{ new RecompenseItemT4("potion_doree",2) } },
            new QueteT4 {
                Id="gate_de_ronces", Titre="Brûler le passage",
                Chapitre="Acte II — Forêt profonde (38-40)", ZoneId="elem_foret_profonde",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=39,
                PrerequisId="mur_de_ronces",
                DonneurId="pnj_vieille_brindille", DonneurNom="Vieille Brindille",
                LieuDepart="Lisière des ronces", LieuFin="Cendres de la lisière",
                DialogueIntro=new[]{"Brûle un passage droit dans les ronces, sans t'arrêter.", "La mère des racines garde l'autre côté. Elle déteste le feu."},
                DialogueFin=new[]{"Passage ouvert. L'air sent déjà la cendre chaude."},
                Objectifs=new[]{ Parler("gate_ronces_foret","Brûler les ronces (accordage de braise)"), Tuer("mere_racines","Vaincre la mère des racines"), Collecter("relique_racines","Prendre la relique des racines") },
                Xp=1690, Or=1440, DeblocageId="carte_elem_braise",
                Items=new[]{ new RecompenseItemT4("cuir_ombre",2) } },
            // ---- Terres de braise / Cendrefour (40-42, gate brume → brume) ----
            new QueteT4 {
                Id="cendrefour", Titre="Cendrefour tient bon",
                Chapitre="Acte II — Terres de braise (40-42)", ZoneId="elem_braise",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=39,
                PrerequisId="gate_de_ronces",
                DonneurId="pnj_poussiere", DonneurNom="Poussière",
                LieuDepart="Cendres de la lisière", LieuFin="Cendrefour",
                DialogueIntro=new[]{"Le sol est chaud sous les bottes. Cendrefour tient bon, droit devant.", "Auberge d'abord, forge ensuite : ici, l'ordre compte."},
                DialogueFin=new[]{"Installé. Ici, la forge n'a même pas besoin de charbon."},
                Objectifs=new[]{ Atteindre("elem_braise","Atteindre les Terres de braise"), Parler("pnj_poussiere","Parler à Poussière, l'aubergiste"), Parler("pnj_fournaise","Parler à Fournaise, le forgeron") },
                Xp=1320, Or=1190 },
            new QueteT4 {
                Id="gobelins_fournaises", Titre="Les gobelins des fournaises",
                Chapitre="Acte II — Terres de braise (40-42)", ZoneId="elem_braise",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=40,
                PrerequisId="cendrefour",
                DonneurId="pnj_cendre_et_sel", DonneurNom="Cendre-et-Sel",
                LieuDepart="Cendrefour", LieuFin="Champ de scories",
                DialogueIntro=new[]{"Du sel, de l'eau, des bottes épaisses : je vends la survie, moi.", "Les gobelins des fournaises pillent mes convois vers l'est."},
                DialogueFin=new[]{"Convois sauvés. L'adamantite des scories, c'est ton salaire."},
                Objectifs=new[]{ Tuer("gobelin_fournaises","Repousser les gobelins des fournaises",8), Collecter("minerai_adamantite","Ramasser du minerai d'adamantite",3) },
                Xp=1440, Or=1300 },
            new QueteT4 {
                Id="mur_de_brume", Titre="Le mur de brume violette",
                Chapitre="Acte II — Terres de braise (40-42)", ZoneId="elem_braise",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=41,
                PrerequisId="gobelins_fournaises",
                DonneurId="pnj_fournaise", DonneurNom="Fournaise",
                LieuDepart="Champ de scories", LieuFin="Lisière de brume",
                DialogueIntro=new[]{"À l'est, un mur de brume violette. Une lame de brume le dissipe.", "Cristal astral, scarabées écartés, accordage : dans cet ordre."},
                DialogueFin=new[]{"Lame de brume prête. Le mur va s'ouvrir comme un rideau."},
                Objectifs=new[]{ Collecter("cristal_astral","Ramasser du cristal astral",3), Tuer("scarabee_cendre","Briser les scarabées de cendre",6), Parler("forge_cendrefour","Accorder ta lame à la brume (forge de Cendrefour)") },
                Xp=1440, Or=1300,
                Items=new[]{ new RecompenseItemT4("potion_doree",3) } },
            new QueteT4 {
                Id="gate_de_brume", Titre="Dissiper le voile",
                Chapitre="Acte II — Terres de braise (40-42)", ZoneId="elem_braise",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=41,
                PrerequisId="mur_de_brume",
                DonneurId="pnj_cendre_et_sel", DonneurNom="Cendre-et-Sel",
                LieuDepart="Lisière de brume", LieuFin="Rive du marais",
                DialogueIntro=new[]{"Dissipe la brume et avance sans te retourner.", "Le veilleur de suie niche dans le mur. Il voit dans le noir."},
                DialogueFin=new[]{"Voile dissipé. Le marais commence, et il t'a déjà vu."},
                Objectifs=new[]{ Parler("gate_brume_braise","Dissiper la brume (accordage de brume)"), Tuer("veilleur_suie","Vaincre le veilleur de suie"), Collecter("relique_braise","Prendre la relique de braise") },
                Xp=1800, Or=1610, DeblocageId="carte_elem_brume",
                Items=new[]{ new RecompenseItemT4("minerai_adamantite",2) } },
            // ---- Marais de brume / Voilebas (43-45, gate rocher → pierre) ----
            new QueteT4 {
                Id="voilebas", Titre="Suis les lampes",
                Chapitre="Acte II — Marais de brume (43-45)", ZoneId="elem_brume",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=42,
                PrerequisId="gate_de_brume",
                DonneurId="pnj_passeur_voilebas", DonneurNom="Passeur de Voilebas",
                LieuDepart="Rive du marais", LieuFin="Voilebas",
                DialogueIntro=new[]{"Suis les lampes, jamais les voix. Les voix, c'est pas nous.", "Voilebas est au bout des lampes. Auberge, puis forge."},
                DialogueFin=new[]{"Arrivé entier. Ici, on y voit à trois pas, pas plus."},
                Objectifs=new[]{ Atteindre("elem_brume","Atteindre le Marais de brume"), Parler("pnj_passeur_voilebas","Parler au Passeur de Voilebas"), Parler("pnj_mousse_claire","Parler à Mousse-Claire, la forgeronne") },
                Xp=1410, Or=1320 },
            new QueteT4 {
                Id="voix_du_marais", Titre="Les voix du marais",
                Chapitre="Acte II — Marais de brume (43-45)", ZoneId="elem_brume",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=43,
                PrerequisId="voilebas",
                DonneurId="pnj_archiviste_voile", DonneurNom="Archiviste du Voile",
                LieuDepart="Voilebas", LieuFin="Tourbière des voix",
                DialogueIntro=new[]{"Je note tout ce que la brume montre. Elle montre rarement deux fois la même chose.", "Dryades voilées vers l'est, et leur cuir d'ombre pour mes archives."},
                DialogueFin=new[]{"Archives à jour. Le rocher de l'est bouche toujours le col."},
                Objectifs=new[]{ Tuer("dryade_voilee","Affronter les dryades voilées",7), Collecter("cuir_draconique","Ramasser du cuir draconique",3) },
                Xp=1540, Or=1440 },
            new QueteT4 {
                Id="rocher_du_col", Titre="Le rocher du col",
                Chapitre="Acte II — Marais de brume (43-45)", ZoneId="elem_brume",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=43,
                PrerequisId="voix_du_marais",
                DonneurId="pnj_mousse_claire", DonneurNom="Mousse-Claire",
                LieuDepart="Tourbière des voix", LieuFin="Col du rocher",
                DialogueIntro=new[]{"Le rocher de l'est bouche le col vers la Pierre. La pierre le fait descendre.", "Herbe de brume, araignées écartées, lame accordée à la pierre."},
                DialogueFin=new[]{"Lame de pierre prête. Le rocher va écouter, pour une fois."},
                Objectifs=new[]{ Collecter("herbe_brume","Ramasser de l'herbe de brume",4), Tuer("araignee_brume","Écarter les araignées de brume",6), Parler("forge_voilebas","Accorder ta lame à la pierre (forge de Voilebas)") },
                Xp=1540, Or=1440,
                Items=new[]{ new RecompenseItemT4("potion_doree",3) } },
            new QueteT4 {
                Id="gate_de_pierre", Titre="Faire descendre le rocher",
                Chapitre="Acte II — Marais de brume (43-45)", ZoneId="elem_brume",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=44,
                PrerequisId="rocher_du_col",
                DonneurId="pnj_archiviste_voile", DonneurNom="Archiviste du Voile",
                LieuDepart="Col du rocher", LieuFin="Pied des Hautes-Pierres",
                DialogueIntro=new[]{"Pose ta lame de pierre sur le rocher. Il descendra tout seul.", "Ce qui dormait dessous, par contre, va se réveiller."},
                DialogueFin=new[]{"Col ouvert. Les Hautes-Pierres sont lourdes, lentes, très vieilles."},
                Objectifs=new[]{ Parler("gate_rocher_brume","Faire descendre le rocher (accordage de pierre)"), Tuer("dormeur_col","Vaincre le dormeur du col"), Collecter("relique_voile","Prendre la relique du voile") },
                Xp=1910, Or=1800, DeblocageId="carte_elem_pierre",
                Items=new[]{ new RecompenseItemT4("cuir_draconique",2) } },
            // ---- Hautes-Pierres / Taillebasse (45-47, gate glace → rosée) ----
            new QueteT4 {
                Id="taillebasse", Titre="Taillebasse, six générations",
                Chapitre="Acte II — Hautes-Pierres (45-47)", ZoneId="elem_pierre",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=45,
                PrerequisId="gate_de_pierre",
                DonneurId="pnj_granitine", DonneurNom="Granitine",
                LieuDepart="Pied des Hautes-Pierres", LieuFin="Taillebasse",
                DialogueIntro=new[]{"On taille la pierre depuis six générations. Elle nous taille un peu aussi.", "Taillebasse est droit devant. Auberge, forge, dans cet ordre."},
                DialogueFin=new[]{"Installé. Dors dur : demain, la pierre décidera."},
                Objectifs=new[]{ Atteindre("elem_pierre","Atteindre les Hautes-Pierres"), Parler("pnj_granitine","Parler à Granitine, l'aubergiste"), Parler("pnj_maitre_tailleur","Parler au Maître Tailleur") },
                Xp=1500, Or=1450 },
            new QueteT4 {
                Id="carriers_gobelins", Titre="Les carriers gobelins",
                Chapitre="Acte II — Hautes-Pierres (45-47)", ZoneId="elem_pierre",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=45,
                PrerequisId="taillebasse",
                DonneurId="pnj_pesee_juste", DonneurNom="Pesée Juste",
                LieuDepart="Taillebasse", LieuFin="Carrière est",
                DialogueIntro=new[]{"De l'adamantite, du cuir draconique : les Hautes-Pierres paient ceux qui osent.", "Les gobelins tailleurs volent mes blocs vers l'est."},
                DialogueFin=new[]{"Blocs récupérés. Le sceau de givre garde toujours le Cœur."},
                Objectifs=new[]{ Tuer("gobelin_tailleur","Repousser les gobelins tailleurs",8), Collecter("coeur_montagne","Ramasser des éclats du cœur de montagne",2) },
                Xp=1630, Or=1580 },
            new QueteT4 {
                Id="sceau_de_givre", Titre="Le sceau de givre",
                Chapitre="Acte II — Hautes-Pierres (45-47)", ZoneId="elem_pierre",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=46,
                PrerequisId="carriers_gobelins",
                DonneurId="pnj_maitre_tailleur", DonneurNom="Maître Tailleur",
                LieuDepart="Carrière est", LieuFin="Seuil de givre",
                DialogueIntro=new[]{"Le sceau de givre, à l'est, garde le Cœur. La rosée seule le rouvre.", "Cœur d'étoile, scarabées brisés, lame accordée à la rosée."},
                DialogueFin=new[]{"Lame de rosée prête. Le sceau va fondre à ton contact."},
                Objectifs=new[]{ Collecter("coeur_etoile","Ramasser un cœur d'étoile",1), Tuer("scarabee_granit","Briser les scarabées de granit",6), Parler("forge_taillebasse","Accorder ta lame à la rosée (forge de Taillebasse)") },
                Xp=1630, Or=1580,
                Items=new[]{ new RecompenseItemT4("potion_doree",3) } },
            new QueteT4 {
                Id="gate_du_sceau", Titre="Rouvrir le sceau",
                Chapitre="Acte II — Hautes-Pierres (45-47)", ZoneId="elem_pierre",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=46,
                PrerequisId="sceau_de_givre",
                DonneurId="pnj_pesee_juste", DonneurNom="Pesée Juste",
                LieuDepart="Seuil de givre", LieuFin="Route du Cœur",
                DialogueIntro=new[]{"Fonds le sceau avec ta lame de rosée, avance sans t'arrêter.", "Le géant de granit dormait dans la glace. Il se lève."},
                DialogueFin=new[]{"Sceau rouvert. Tous les éléments battent ensemble, devant."},
                Objectifs=new[]{ Parler("gate_glace_pierre","Fondre le sceau (accordage de rosée)"), Tuer("geant_granit","Vaincre le géant de granit"), Collecter("relique_pierre","Prendre la relique de pierre") },
                Xp=2040, Or=1990, DeblocageId="carte_elem_coeur",
                Items=new[]{ new RecompenseItemT4("coeur_montagne",2) } },
            // ---- Cœur élémentaire / Seuil du Cœur (48-50, boss final) ----
            new QueteT4 {
                Id="seuil_du_coeur", Titre="Le Seuil du Cœur",
                Chapitre="Acte II — Cœur élémentaire (48-50)", ZoneId="elem_coeur",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=47,
                PrerequisId="gate_du_sceau",
                DonneurId="pnj_gardienne_seuil", DonneurNom="Gardienne du Seuil",
                LieuDepart="Route du Cœur", LieuFin="Seuil du Cœur",
                DialogueIntro=new[]{"Peu de gens arrivent jusqu'ici. Moins encore repartent en racontant.", "Le Seuil est droit devant. Auberge, puis dernière forge."},
                DialogueFin=new[]{"Le Gardien du Cœur ne dort pas. Il attend. C'est différent."},
                Objectifs=new[]{ Atteindre("elem_coeur","Atteindre le Cœur élémentaire"), Parler("pnj_gardienne_seuil","Parler à la Gardienne du Seuil"), Parler("pnj_derniere_enclume","Parler à Dernière Enclume") },
                Xp=1550, Or=1580 },
            new QueteT4 {
                Id="elements_en_colere", Titre="Les éléments en colère",
                Chapitre="Acte II — Cœur élémentaire (48-50)", ZoneId="elem_coeur",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=48,
                PrerequisId="seuil_du_coeur",
                DonneurId="pnj_celui_qui_est_revenu", DonneurNom="Celui qui est revenu",
                LieuDepart="Seuil du Cœur", LieuFin="Jardins du Cœur",
                DialogueIntro=new[]{"Je l'ai vu. Je suis parti en courant, et je n'ai pas honte.", "Dryades primordiales vers l'est. Le cuir primordial, c'est ton salaire."},
                DialogueFin=new[]{"Tu tiens bon. Moi, j'avais déjà fait demi-tour, à ce stade."},
                Objectifs=new[]{ Tuer("dryade_primordiale","Affronter les dryades primordiales",7), Collecter("cuir_primordial","Ramasser du cuir primordial",3) },
                Xp=1690, Or=1730 },
            new QueteT4 {
                Id="derniere_enclume_q", Titre="La dernière enclume",
                Chapitre="Acte II — Cœur élémentaire (48-50)", ZoneId="elem_coeur",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=48,
                PrerequisId="elements_en_colere",
                DonneurId="pnj_derniere_enclume", DonneurNom="Dernière Enclume",
                LieuDepart="Jardins du Cœur", LieuFin="Arène du Cœur",
                DialogueIntro=new[]{"Ici, on forge avec ce que le Cœur laisse tomber.", "Cœur d'étoile, araignées écartées, accordage vérifié avant l'arène."},
                DialogueFin=new[]{"Lame prête. Après l'arène, c'est trop tard pour vérifier."},
                Objectifs=new[]{ Collecter("coeur_etoile","Ramasser un cœur d'étoile",1), Tuer("araignee_coeur","Écarter les araignées du Cœur",6), Parler("forge_seuil_coeur","Vérifier ton accordage (forge du Seuil)") },
                Xp=1690, Or=1730,
                Items=new[]{ new RecompenseItemT4("potion_doree",4) } },
            new QueteT4 {
                Id="gardien_du_coeur", Titre="Le Gardien du Cœur élémentaire",
                Chapitre="Acte II — Cœur élémentaire (48-50)", ZoneId="elem_coeur",
                Famille=FamilleQueteT4.Histoire, NiveauRequis=49,
                PrerequisId="derniere_enclume_q",
                DonneurId="pnj_gardienne_seuil", DonneurNom="Gardienne du Seuil",
                LieuDepart="Arène du Cœur", LieuFin="Cœur apaisé",
                DialogueIntro=new[]{"Le Gardien veille à l'est de l'arène. Braseros, puis tout ce que tu sais.", "S'il tombe, le Cœur battra pour Aubelia. Niveau 50, éveil."},
                DialogueFin=new[]{"Il bat doucement, comme un cœur apaisé. Éveil, héros d'Aubelia."},
                Objectifs=new[]{ Parler("brasero_coeur","Allumer les braseros de l'arène",2), Tuer("gardien_coeur_elementaire","Vaincre le Gardien du Cœur élémentaire"), Collecter("relique_coeur_elementaire","Prendre la relique du Cœur") },
                Xp=2120, Or=2160, DeblocageId="eveil",
                Items=new[]{ new RecompenseItemT4("coeur_etoile",2), new RecompenseItemT4("cuir_primordial",2) } },
        };

        /// <summary>Habitants des 6 villages + contrats répétables des
        /// 12 branches : parallèles à l'histoire, donneurs sur place,
        /// abandonnables, remise chez le donneur du village/camp.</summary>
        public static readonly QueteT4[] Secondaires =
        {
            // ---- Habitants (1 par village) ----
            new QueteT4 {
                Id="bois_de_givreval", Titre="Le bois avant la tempête",
                Chapitre="Acte II — habitants", ZoneId="elem_hiver",
                Famille=FamilleQueteT4.Habitants, NiveauRequis=35,
                PrerequisId="route_du_givre",
                DonneurId="pnj_seve_louise", DonneurNom="Sève-Louise",
                LieuDepart="Givreval", LieuFin="Givreval",
                DialogueIntro=new[]{"On ramasse le bois mort avant les tempêtes, sinon on gèle pour vrai.", "Les chauves-souris boréales nichent dans les pins, vers l'est."},
                DialogueFin=new[]{"Bois rentré. Le feu de l'auberge tiendra tout l'hiver."},
                Objectifs=new[]{ Tuer("chauve_souris_boreale","Chasser les chauves-souris boréales",6), Collecter("seve","Ramasser de la sève épaisse",2) },
                Xp=320, Or=420 },
            new QueteT4 {
                Id="toits_de_racinebasse", Titre="Les toits de Racinebasse",
                Chapitre="Acte II — habitants", ZoneId="elem_foret_profonde",
                Famille=FamilleQueteT4.Habitants, NiveauRequis=38,
                PrerequisId="racinebasse",
                DonneurId="pnj_bois_debout", DonneurNom="Bois-Debout",
                LieuDepart="Racinebasse", LieuFin="Racinebasse",
                DialogueIntro=new[]{"Je répare les toits entre deux pluies de feuilles.", "Les loups sylvestres rôdent sous les échafaudages, vers l'est."},
                DialogueFin=new[]{"Toits réparés. On entend les araignées tisser, la nuit."},
                Objectifs=new[]{ Tuer("loup_sylvestre","Chasser les loups sylvestres",6), Collecter("cuir_ombre","Ramasser du cuir d'ombre",2) },
                Xp=420, Or=560 },
            new QueteT4 {
                Id="cendre_du_matin", Titre="Balayer la cendre",
                Chapitre="Acte II — habitants", ZoneId="elem_braise",
                Famille=FamilleQueteT4.Habitants, NiveauRequis=40,
                PrerequisId="cendrefour",
                DonneurId="pnj_poussiere", DonneurNom="Poussière",
                LieuDepart="Cendrefour", LieuFin="Cendrefour",
                DialogueIntro=new[]{"On balaie la cendre le matin, elle revient le soir. C'est notre neige.", "Les slimes de braise laissent des traînées partout, vers l'est."},
                DialogueFin=new[]{"Rues propres, jusqu'à demain matin. Dors à l'auberge."},
                Objectifs=new[]{ Tuer("slime_braise","Éteindre les slimes de braise",7), Collecter("carapace","Ramasser des carapaces de scarabée",3) },
                Xp=520, Or=700 },
            new QueteT4 {
                Id="lampes_de_voilebas", Titre="Les lampes de Voilebas",
                Chapitre="Acte II — habitants", ZoneId="elem_brume",
                Famille=FamilleQueteT4.Habitants, NiveauRequis=43,
                PrerequisId="voilebas",
                DonneurId="pnj_passeur_voilebas", DonneurNom="Passeur de Voilebas",
                LieuDepart="Voilebas", LieuFin="Voilebas",
                DialogueIntro=new[]{"La nuit, la brume monte jusqu'aux fenêtres. On lit à la chandelle.", "Les rats des marais éteignent les lampes du chemin, vers l'est."},
                DialogueFin=new[]{"Lampes rallumées. Si tu entends ton nom, réponds pas."},
                Objectifs=new[]{ Tuer("rat_marais","Chasser les rats des marais",7), Collecter("herbe_brume","Ramasser de l'herbe de brume",3) },
                Xp=620, Or=840 },
            new QueteT4 {
                Id="peser_juste", Titre="Peser juste",
                Chapitre="Acte II — habitants", ZoneId="elem_pierre",
                Famille=FamilleQueteT4.Habitants, NiveauRequis=45,
                PrerequisId="taillebasse",
                DonneurId="pnj_pesee_juste", DonneurNom="Pesée Juste",
                LieuDepart="Taillebasse", LieuFin="Taillebasse",
                DialogueIntro=new[]{"Ferme l'étal, les rats des éboulis volent tout ce qui brille.", "Ils nichent dans les éboulis de l'est, avec mes poids en laiton."},
                DialogueFin=new[]{"Poids retrouvés. Ma balance dit vrai, encore une fois."},
                Objectifs=new[]{ Tuer("rat_eboulis","Chasser les rats des éboulis",7), Collecter("minerai_orichalque","Ramasser du minerai d'orichalque",2) },
                Xp=720, Or=980 },
            new QueteT4 {
                Id="forge_chaude", Titre="Garder la forge chaude",
                Chapitre="Acte II — habitants", ZoneId="elem_coeur",
                Famille=FamilleQueteT4.Habitants, NiveauRequis=48,
                PrerequisId="seuil_du_coeur",
                DonneurId="pnj_derniere_enclume", DonneurNom="Dernière Enclume",
                LieuDepart="Seuil du Cœur", LieuFin="Seuil du Cœur",
                DialogueIntro=new[]{"Je garde la forge chaude toute la nuit. Au cas où tu reviens.", "Les slimes du Cœur refroidissent mes braises, vers l'est."},
                DialogueFin=new[]{"Forge chaude. La nuit, le Cœur bat plus fort, on le sent."},
                Objectifs=new[]{ Tuer("slime_coeur","Écarter les slimes du Cœur",7), Collecter("cristal_astral","Ramasser du cristal astral",2) },
                Xp=840, Or=1150 },
            // ---- Contrats des 12 branches (répétables) ----
            new QueteT4 {
                Id="contrat_lac_miroir", Titre="Contrat : le Lac Miroir",
                Chapitre="Acte II — contrats des branches", ZoneId="lac_miroir",
                Famille=FamilleQueteT4.Contrats, NiveauRequis=36,
                PrerequisId="loups_des_neiges",
                DonneurId="pnj_patineur_perdu", DonneurNom="Patineur perdu",
                LieuDepart="Camp du Lac Miroir", LieuFin="Camp du Lac Miroir",
                DialogueIntro=new[]{"Une glace parfaite, des packs partout : le farm de givre par excellence.", "Loutres et cristal royal. Répétable, payé comptant."},
                DialogueFin=new[]{"Glace tenue, packs éclaircis. Reviens quand tu veux."},
                Objectifs=new[]{ Tuer("loutre_lac_miroir","Chasser les loutres du lac miroir",8), Collecter("cristal_royal","Ramasser du cristal royal",3) },
                Xp=560, Or=900 },
            new QueteT4 {
                Id="contrat_crevasse", Titre="Contrat : le Mammouth de la Crevasse",
                Chapitre="Acte II — contrats des branches", ZoneId="crevasse_givre",
                Famille=FamilleQueteT4.Contrats, NiveauRequis=37,
                PrerequisId="gate_de_glace",
                DonneurId="pnj_sculpteur_glace", DonneurNom="Sculpteur de glace",
                LieuDepart="Abri de la Crevasse", LieuFin="Abri de la Crevasse",
                DialogueIntro=new[]{"Au fond, quelque chose de très gros respire lentement.", "Le Mammouth de la Crevasse. Répétable, cuir draconique à la clé."},
                DialogueFin=new[]{"La crevasse respire plus doucement. Merci, héros."},
                Objectifs=new[]{ Tuer("geant_glace","Briser les géants de glace",3), Tuer("mammouth_crevasse","Vaincre le Mammouth de la Crevasse") },
                Xp=760, Or=1400 },
            new QueteT4 {
                Id="contrat_clairiere_seve", Titre="Contrat : la Clairière de Sève",
                Chapitre="Acte II — contrats des branches", ZoneId="clairiere_seve",
                Famille=FamilleQueteT4.Contrats, NiveauRequis=39,
                PrerequisId="dryades_profondes",
                DonneurId="pnj_recolteuse_ambre", DonneurNom="Récolteuse Ambre",
                LieuDepart="Camp de la Sève", LieuFin="Camp de la Sève",
                DialogueIntro=new[]{"La sève coule, les dryades veillent, le cuir abonde.", "Sève épaisse et dryades écartées. Répétable."},
                DialogueFin=new[]{"Belle récolte. La clairière te reconnaît, maintenant."},
                Objectifs=new[]{ Tuer("dryade_seve","Affronter les dryades de sève",7), Collecter("seve","Ramasser de la sève épaisse",4) },
                Xp=640, Or=1050 },
            new QueteT4 {
                Id="contrat_nid_racines", Titre="Contrat : le Nid des Racines",
                Chapitre="Acte II — contrats des branches", ZoneId="nid_racines",
                Famille=FamilleQueteT4.Contrats, NiveauRequis=40,
                PrerequisId="gate_de_ronces",
                DonneurId="pnj_tisseuse_racines", DonneurNom="Tisseuse de racines",
                LieuDepart="Camp du Nid", LieuFin="Camp du Nid",
                DialogueIntro=new[]{"Un mur de ronces garde le cœur du nid. La braise ouvre.", "Brûle le mur, prends les œufs de cristal. Répétable."},
                DialogueFin=new[]{"Nid ouvert, œufs intacts. La forêt pardonne, parfois."},
                Objectifs=new[]{ Parler("gate_ronces_nid","Brûler les ronces du nid (accordage de braise)"), Collecter("cristal_astral","Ramasser du cristal astral",3), Tuer("araignee_nid","Écarter les araignées du nid",6) },
                Xp=820, Or=1500 },
            new QueteT4 {
                Id="contrat_champs_cendre", Titre="Contrat : les Champs de Cendre",
                Chapitre="Acte II — contrats des branches", ZoneId="champs_cendre",
                Famille=FamilleQueteT4.Contrats, NiveauRequis=41,
                PrerequisId="gobelins_fournaises",
                DonneurId="pnj_moissonneuse_cendre", DonneurNom="Moissonneuse de cendre",
                LieuDepart="Camp des Champs", LieuFin="Camp des Champs",
                DialogueIntro=new[]{"On récolte le minerai comme du blé, entre deux packs.", "Adamantite et moissonneurs gobelins. Répétable."},
                DialogueFin=new[]{"Moisson rentrée. Les champs fument, contents."},
                Objectifs=new[]{ Tuer("gobelin_moissonneur","Repousser les gobelins moissonneurs",8), Collecter("minerai_adamantite","Ramasser du minerai d'adamantite",4) },
                Xp=740, Or=1250 },
            new QueteT4 {
                Id="contrat_fournaise", Titre="Contrat : le Cœur de Fournaise",
                Chapitre="Acte II — contrats des branches", ZoneId="fournaise_ancienne",
                Famille=FamilleQueteT4.Contrats, NiveauRequis=42,
                PrerequisId="gate_de_brume",
                DonneurId="pnj_maitre_fondeur", DonneurNom="Maître Fondeur",
                LieuDepart="Abri de la Fournaise", LieuFin="Abri de la Fournaise",
                DialogueIntro=new[]{"Le cœur de la forge des anciens bat encore, et il n'aime pas les visiteurs.", "Éteins-le, prends un cœur de montagne. Répétable."},
                DialogueFin=new[]{"Fournaise apaisée. Les anciens peuvent dormir."},
                Objectifs=new[]{ Tuer("geant_scories","Briser les géants de scories",3), Tuer("coeur_fournaise","Vaincre le Cœur de Fournaise"), Collecter("coeur_montagne","Ramasser un éclat du cœur de montagne",1) },
                Xp=980, Or=1900 },
            new QueteT4 {
                Id="contrat_tourbieres", Titre="Contrat : les Tourbières du Voile",
                Chapitre="Acte II — contrats des branches", ZoneId="tourbieres_voile",
                Famille=FamilleQueteT4.Contrats, NiveauRequis=44,
                PrerequisId="voix_du_marais",
                DonneurId="pnj_coupeuse_tourbe", DonneurNom="Coupeuse de tourbe",
                LieuDepart="Camp des Tourbières", LieuFin="Camp des Tourbières",
                DialogueIntro=new[]{"Cuir d'ombre et cristal azur, si tu sais où poser les pieds.", "Rats écartés, cuir draconique ramassé. Répétable."},
                DialogueFin=new[]{"Tourbe coupée, pieds secs. Beau travail."},
                Objectifs=new[]{ Tuer("rat_tourbieres","Chasser les rats des tourbières",8), Collecter("cuir_draconique","Ramasser du cuir draconique",3) },
                Xp=860, Or=1450 },
            new QueteT4 {
                Id="contrat_voile_perdu", Titre="Contrat : le Voile Perdu",
                Chapitre="Acte II — contrats des branches", ZoneId="voile_perdu",
                Famille=FamilleQueteT4.Contrats, NiveauRequis=45,
                PrerequisId="gate_de_pierre",
                DonneurId="pnj_cartographe_voile", DonneurNom="Cartographe du voile",
                LieuDepart="Camp du Voile Perdu", LieuFin="Camp du Voile Perdu",
                DialogueIntro=new[]{"Un mur de brume scelle le sanctuaire. Une lame de brume le dissipe.", "Dissipe, cartographie, rapporte un cœur d'étoile. Répétable."},
                DialogueFin=new[]{"Sanctuaire cartographié. La brume déteste les cartes."},
                Objectifs=new[]{ Parler("gate_brume_voile","Dissiper la brume du sanctuaire (accordage de brume)"), Tuer("araignee_spectrale","Écarter les araignées spectrales",6), Collecter("coeur_etoile","Ramasser un cœur d'étoile",1) },
                Xp=1040, Or=2000 },
            new QueteT4 {
                Id="contrat_carriere", Titre="Contrat : la Carrière d'Adamantite",
                Chapitre="Acte II — contrats des branches", ZoneId="carriere_adamantite",
                Famille=FamilleQueteT4.Contrats, NiveauRequis=46,
                PrerequisId="carriers_gobelins",
                DonneurId="pnj_chef_carrier", DonneurNom="Chef carrier",
                LieuDepart="Camp de la Carrière", LieuFin="Camp de la Carrière",
                DialogueIntro=new[]{"Le minerai affleure partout, les carriers-gobelins aussi.", "Adamantite à pleins sacs, gobelins écartés. Répétable."},
                DialogueFin=new[]{"Carrière tenue. L'adamantite paie les braves."},
                Objectifs=new[]{ Tuer("gobelin_carrier","Repousser les gobelins carriers",8), Collecter("minerai_adamantite","Ramasser du minerai d'adamantite",5) },
                Xp=960, Or=1700 },
            new QueteT4 {
                Id="contrat_tombe", Titre="Contrat : le Gardien de la Tombe",
                Chapitre="Acte II — contrats des branches", ZoneId="tombe_tailleur",
                Famille=FamilleQueteT4.Contrats, NiveauRequis=47,
                PrerequisId="gate_du_sceau",
                DonneurId="pnj_gardienne_tombe", DonneurNom="Gardienne de la tombe",
                LieuDepart="Camp de la Tombe", LieuFin="Camp de la Tombe",
                DialogueIntro=new[]{"Un donjon de pierre : packs d'élites et gardien au fond.", "Le Gardien de la Tombe, cœur de montagne à la clé. Répétable."},
                DialogueFin=new[]{"Tombe apaisée. Le Tailleur peut reposer, encore un peu."},
                Objectifs=new[]{ Tuer("geant_funeraire","Briser les géants funéraires",3), Tuer("gardien_tombe","Vaincre le Gardien de la Tombe"), Collecter("coeur_montagne","Ramasser un éclat du cœur de montagne",1) },
                Xp=1180, Or=2300 },
            new QueteT4 {
                Id="contrat_jardins_aurore", Titre="Contrat : les Jardins d'Aurore",
                Chapitre="Acte II — contrats des branches", ZoneId="jardins_aurore",
                Famille=FamilleQueteT4.Contrats, NiveauRequis=49,
                PrerequisId="elements_en_colere",
                DonneurId="pnj_jardiniere_aurore", DonneurNom="Jardinière d'aurore",
                LieuDepart="Camp des Jardins", LieuFin="Camp des Jardins",
                DialogueIntro=new[]{"Le farm du Cœur : cuir primordial et cœur d'étoile y poussent presque.", "Dryades écartées, récolte au sommet. Répétable."},
                DialogueFin=new[]{"Jardins en fleurs. L'aurore te doit une tournée."},
                Objectifs=new[]{ Tuer("dryade_aurore","Affronter les dryades d'aurore",7), Collecter("cuir_primordial","Ramasser du cuir primordial",3) },
                Xp=1120, Or=2100 },
            new QueteT4 {
                Id="contrat_sanctuaire_sept", Titre="Contrat : le Septième Gardien",
                Chapitre="Acte II — contrats des branches", ZoneId="sanctuaire_sept",
                Famille=FamilleQueteT4.Contrats, NiveauRequis=50,
                PrerequisId="gardien_du_coeur",
                DonneurId="pnj_veilleur_sanctuaire", DonneurNom="Veilleur du Sanctuaire",
                LieuDepart="Camp du Sanctuaire", LieuFin="Camp du Sanctuaire",
                DialogueIntro=new[]{"Sept gardiens veillaient ici. Six dorment. Le septième, non.", "Le donjon final d'Aubelia. Répétable, Éprouvé possible."},
                DialogueFin=new[]{"Septième gardien apaisé. Aubelia respire, grâce à toi."},
                Objectifs=new[]{ Parler("brasero_sanctuaire","Allumer les braseros du sanctuaire",2), Tuer("septieme_gardien","Vaincre le Septième Gardien"), Collecter("coeur_etoile","Ramasser un cœur d'étoile",1) },
                Xp=1400, Or=3000 },
        };

        public static QueteT4 ParId(string id)
        {
            foreach (var q in Histoire) if (q.Id == id) return q;
            foreach (var q in Secondaires) if (q.Id == id) return q;
            return null;
        }

        public static ZoneElementaireT4 ZoneParId(string id)
        {
            foreach (var z in Principales) if (z.Id == id) return z;
            foreach (var z in Branches) if (z.Id == id) return z;
            return null;
        }

        public static VillageT4 VillageParZone(string zoneId)
        {
            foreach (var v in Villages) if (v.ZoneId == zoneId) return v;
            foreach (var v in Camps) if (v.ZoneId == zoneId) return v;
            return null;
        }

        /// <summary>Carte principale suivante dans la chaîne (null au
        /// Cœur), et branches rattachées à une carte.</summary>
        public static ZoneElementaireT4 Suivante(string zoneId)
        {
            for (int i = 0; i + 1 < Principales.Length; i++)
                if (Principales[i].Id == zoneId) return Principales[i + 1];
            return null;
        }

        public static string NomZone(string zoneId)
        {
            var z = ZoneParId(zoneId);
            return z != null ? z.Nom + " — " + z.Village : (zoneId ?? "");
        }

        /// <summary>Normalise un id de zone rapporté par le Monde
        /// (hiver, elem_hiver, zone_elem_hiver, givreval, lac_miroir…)
        /// vers l'id canonique. "" si inconnu (signal non filtré).</summary>
        public static string NormaliserZone(string zoneId)
        {
            if (string.IsNullOrEmpty(zoneId)) return "";
            string z = zoneId.StartsWith("zone_") ? zoneId.Substring(5) : zoneId;
            if (ZoneParId(z) != null) return z;
            if (ZoneParId("elem_" + z) != null) return "elem_" + z;
            switch (z)
            {
                case "foret_profonde": case "racinebasse":
                    return "elem_foret_profonde";
                case "givreval": return "elem_hiver";
                case "cendrefour": return "elem_braise";
                case "voilebas": return "elem_brume";
                case "taillebasse": return "elem_pierre";
                case "seuil_coeur": case "seuil_du_coeur":
                    return "elem_coeur";
            }
            return "";
        }

        /// <summary>Id d'interactable de gate d'une zone
        /// (gate_glace_hiver, gate_ronces_nid…), "" si pas de gate.
        /// Le coordinateur intercepte ces Parler : accordage vérifié.</summary>
        public static string GateInteractable(string zoneId) => zoneId switch
        {
            "elem_hiver" => "gate_glace_hiver",
            "elem_foret_profonde" => "gate_ronces_foret",
            "elem_braise" => "gate_brume_braise",
            "elem_brume" => "gate_rocher_brume",
            "elem_pierre" => "gate_glace_pierre",
            "nid_racines" => "gate_ronces_nid",
            "voile_perdu" => "gate_brume_voile",
            _ => "",
        };

        public static string ZoneDeGate(string interactableId)
        {
            foreach (var z in Principales)
                if (GateInteractable(z.Id) == interactableId) return z.Id;
            foreach (var z in Branches)
                if (GateInteractable(z.Id) == interactableId) return z.Id;
            return "";
        }
    }
}
