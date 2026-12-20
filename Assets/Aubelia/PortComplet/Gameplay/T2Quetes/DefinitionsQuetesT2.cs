// Définitions T2 (Forêt / Falaises / Crypte, niveaux 10-20) — lot
// Quêtes+Interface T2, 2026-12-15. Source : quetes.json Godot (ids, titres,
// objectifs, or, objets repris tels quels) RESSERRÉ aux règles Dave :
// dialogues 2 lignes / 1 ligne (<=110 car.), donneur de la quête suivante
// là où la précédente finit, retour au donneur pour la remise
// (Dave, 2026-12-19), aucun chemin inutile hors ce retour. XP histoire recalibrée « zéro grind » sur la courbe
// EtatJoueurT1 : départ niveau 11 (2580 XP, fin T1) -> niveau 20 exact
// (10230) à la quête Éprouvé, épilogue en bonus. Écarts nommés vs Godot :
//  - brume_monte ne requiert plus gardien_profondeurs (Mines = T3) : la
//    route des Falaises s'ouvre par l'araignée des canopées, comme le gate
//    du registre des zones (quete:araignee_canopees).
//  - secret_chute est séquencée avant les loutres (route en avant :
//    berges -> sous-bois -> chute -> berges aval -> canopées).
//  - cle_brume -> porte_crypte : descente directe du sommet vers la chute
//    (boucle en avant, pas de retour par le même sentier).
//  - debloc_eprouve avant l'épilogue, sur le chemin de sortie de la
//    Crypte ; niveau catalogue 17 = minimum, gate réel = Crypte ouverte.
//  - épilogue : raccourci forêt->ville du registre, tour des PNJ en ville.
using System;
using Aubelia.PortComplet.Gameplay.T1Quetes;

namespace Aubelia.PortComplet.Gameplay.T2Quetes
{
    public enum FamilleQueteT2 { Histoire, Habitants, Repetables, Deblocage }

    public sealed class ObjectifT2
    {
        public TypeObjectifT1 Type;
        public string CibleId;
        public string Libelle;
        public int Quantite = 1;
        public ObjectifT2(TypeObjectifT1 type, string cible, string libelle, int qte = 1)
        { Type = type; CibleId = cible; Libelle = libelle; Quantite = Math.Max(1, qte); }
    }

    public sealed class RecompenseItemT2
    {
        public string ItemId; public int Quantite;
        public RecompenseItemT2(string id, int qte) { ItemId = id; Quantite = qte; }
    }

    public sealed class QueteT2
    {
        public string Id, Titre, Chapitre, ZoneId;      // zone registre Monde
        public FamilleQueteT2 Famille;
        public int NiveauRequis;
        public string PrerequisId = "";                  // "" = aucun (ou T1 fini)
        public string DonneurId, DonneurNom, LieuDepart, LieuFin;
        public string[] DialogueIntro, DialogueFin;      // 2 lignes / 1 ligne
        public ObjectifT2[] Objectifs;
        public int Xp, Or;
        public RecompenseItemT2[] Items = Array.Empty<RecompenseItemT2>();
        public string DeblocageId = "";                  // ex. "eprouve"
        public bool Repetables => Famille == FamilleQueteT2.Repetables;
        public bool Abandonnable => Famille != FamilleQueteT2.Histoire
                                    && Famille != FamilleQueteT2.Deblocage;
    }

    public static class DefinitionsQuetesT2
    {
        static ObjectifT2 Tuer(string c, string l, int n = 1) =>
            new ObjectifT2(TypeObjectifT1.Tuer, c, l, n);
        static ObjectifT2 Collecter(string c, string l, int n = 1) =>
            new ObjectifT2(TypeObjectifT1.Collecter, c, l, n);
        static ObjectifT2 Parler(string c, string l) =>
            new ObjectifT2(TypeObjectifT1.Parler, c, l);
        static ObjectifT2 Atteindre(string c, string l) =>
            new ObjectifT2(TypeObjectifT1.Atteindre, c, l);

        /// <summary>Chaîne histoire 11->20, en ordre, lieuDepart = lieuFin
        /// de la précédente (vérifié par valider_t2.py).</summary>
        public static readonly QueteT2[] Histoire =
        {
            new QueteT2 {
                Id="foret_loups", Titre="Les loups des berges",
                Chapitre="Forêt — la rivière qui remonte", ZoneId="foret",
                Famille=FamilleQueteT2.Histoire, NiveauRequis=11,
                DonneurId="pnj_bram_forgeron", DonneurNom="Bram, le forgeron",
                LieuDepart="Lisière de la forêt", LieuFin="Berges de la rivière",
                DialogueIntro=new[]{
                    "Les loups des berges chassent en meute, droit devant.",
                    "Cinq d'entre eux, et la rivière redevient passable."},
                DialogueFin=new[]{
                    "Propre. L'herboriste t'attend aux berges, elle a un souci."},
                Objectifs=new[]{ Tuer("loup","Vaincre des loups des berges",5) },
                Xp=610, Or=50 },
            new QueteT2 {
                Id="dryades_corrompues", Titre="Les dryades corrompues",
                Chapitre="Forêt — la rivière qui remonte", ZoneId="foret",
                Famille=FamilleQueteT2.Histoire, NiveauRequis=12,
                PrerequisId="foret_loups",
                DonneurId="pnj_herboriste", DonneurNom="L'herboriste",
                LieuDepart="Berges de la rivière", LieuFin="Sous-bois",
                DialogueIntro=new[]{
                    "Les dryades du sous-bois crachent sur tout ce qui bouge.",
                    "La brume les a rendues folles. Libère-en quatre."},
                DialogueFin=new[]{
                    "Merci. Tu entends ? La voix vient de la chute, au nord."},
                Objectifs=new[]{ Tuer("dryade","Libérer des dryades corrompues",4) },
                Xp=670, Or=60,
                Items=new[]{ new RecompenseItemT2("herbe_brume",3) } },
            new QueteT2 {
                Id="secret_chute", Titre="Le secret de la chute",
                Chapitre="Forêt — la rivière qui remonte", ZoneId="foret",
                Famille=FamilleQueteT2.Histoire, NiveauRequis=13,
                PrerequisId="dryades_corrompues",
                DonneurId="pnj_conservateur", DonneurNom="Le conservateur",
                LieuDepart="Sous-bois", LieuFin="Derrière la chute",
                DialogueIntro=new[]{
                    "Derrière la chute dort un fossile aux runes anciennes.",
                    "Tourne la vieille vanne : l'eau se détourne, le rocher glisse."},
                DialogueFin=new[]{
                    "Les mêmes runes ! Et là, une porte de pierre scellée…"},
                Objectifs=new[]{
                    Parler("interactable_vanne_riviere","Tourner la vanne de la rivière"),
                    Collecter("fossile","Ramasser le fossile derrière la chute") },
                Xp=730, Or=50 },
            new QueteT2 {
                Id="loutres_vase", Titre="Les loutres de vase",
                Chapitre="Forêt — la rivière qui remonte", ZoneId="foret",
                Famille=FamilleQueteT2.Histoire, NiveauRequis=14,
                PrerequisId="secret_chute",
                DonneurId="pnj_marchand", DonneurNom="Le marchand",
                LieuDepart="Derrière la chute", LieuFin="Berges aval",
                DialogueIntro=new[]{
                    "Des loutres de vase géantes bloquent les berges aval.",
                    "Chasse-m'en trois, leur cuir imperméable vaut de l'or."},
                DialogueFin=new[]{
                    "La route est rouverte. Le cartographe t'attend plus loin."},
                Objectifs=new[]{ Tuer("loutre","Chasser des loutres de vase géantes",3) },
                Xp=790, Or=80 },
            new QueteT2 {
                Id="araignee_canopees", Titre="L'araignée des canopées",
                Chapitre="Forêt — la rivière qui remonte", ZoneId="foret",
                Famille=FamilleQueteT2.Histoire, NiveauRequis=15,
                PrerequisId="loutres_vase",
                DonneurId="pnj_cartographe", DonneurNom="Le cartographe",
                LieuDepart="Berges aval", LieuFin="Passage des canopées",
                DialogueIntro=new[]{
                    "Une araignée géante bloque le passage vers les falaises.",
                    "Garde tes distances entre ses jets de toile, et frappe."},
                DialogueFin=new[]{
                    "La route des falaises est ouverte. On monte !"},
                Objectifs=new[]{ Tuer("araignee","Vaincre l'araignée des canopées") },
                Xp=850, Or=100,
                Items=new[]{ new RecompenseItemT2("potion_sante",2) } },
            new QueteT2 {
                Id="brume_monte", Titre="La brume monte",
                Chapitre="Falaises — là où la brume naît", ZoneId="falaises",
                Famille=FamilleQueteT2.Histoire, NiveauRequis=16,
                PrerequisId="araignee_canopees",
                DonneurId="pnj_cartographe", DonneurNom="Le cartographe",
                LieuDepart="Passage des canopées", LieuFin="Entrée des Falaises",
                DialogueIntro=new[]{
                    "C'est là-haut que la brume naît, je le sens dans mes crayons.",
                    "Explore l'entrée des Falaises, je dessine derrière toi."},
                DialogueFin=new[]{
                    "Des loups alpha, des dryades anciennes… et le sommet brille."},
                Objectifs=new[]{ Atteindre("falaises","Explorer les Falaises de brume") },
                Xp=910, Or=80 },
            new QueteT2 {
                Id="chasse_falaises", Titre="La chasse des falaises",
                Chapitre="Falaises — là où la brume naît", ZoneId="falaises",
                Famille=FamilleQueteT2.Histoire, NiveauRequis=17,
                PrerequisId="brume_monte",
                DonneurId="pnj_cartographe", DonneurNom="Le cartographe",
                LieuDepart="Entrée des Falaises", LieuFin="Sentier du sommet",
                DialogueIntro=new[]{
                    "Le sentier du sommet est bloqué par les bêtes de brume.",
                    "Six loups, quatre dryades anciennes, et la voie est libre."},
                DialogueFin=new[]{
                    "Le sommet est libre. L'araignée-mère garde la clé."},
                Objectifs=new[]{
                    Tuer("loup","Chasser des loups des falaises",6),
                    Tuer("dryade","Libérer des dryades anciennes",4) },
                Xp=970, Or=120,
                Items=new[]{ new RecompenseItemT2("potion_sante",2) } },
            new QueteT2 {
                Id="cle_brume", Titre="La clé de brume",
                Chapitre="Falaises — là où la brume naît", ZoneId="falaises",
                Famille=FamilleQueteT2.Histoire, NiveauRequis=18,
                PrerequisId="chasse_falaises",
                DonneurId="pnj_cartographe", DonneurNom="Le cartographe",
                LieuDepart="Sentier du sommet", LieuFin="Sommet des Falaises",
                DialogueIntro=new[]{
                    "L'araignée-mère garde la clé de brume dans ses toiles.",
                    "Elle est lente à se retourner : frappe, esquive, recommence."},
                DialogueFin=new[]{
                    "La clé est chaude, comme si elle respirait. Descends par l'est."},
                Objectifs=new[]{
                    Tuer("araignee_mere","Vaincre l'araignée-mère des falaises"),
                    Collecter("cle_brume","Prendre la clé de brume") },
                Xp=1030, Or=120 },
            new QueteT2 {
                Id="porte_crypte", Titre="La porte derrière la chute",
                Chapitre="Crypte — la voix sous la pierre", ZoneId="crypte",
                Famille=FamilleQueteT2.Histoire, NiveauRequis=19,
                PrerequisId="cle_brume",
                DonneurId="pnj_cartographe", DonneurNom="Le cartographe",
                LieuDepart="Sommet des Falaises", LieuFin="Entrée de la Crypte",
                DialogueIntro=new[]{
                    "La descente de l'est mène droit à la chute, sans revenir.",
                    "Ta clé ouvre la porte de pierre. Le conservateur t'y attend."},
                DialogueFin=new[]{
                    "La porte s'ouvre. Quelque chose veille là-dessous…"},
                Objectifs=new[]{
                    Parler("interactable_porte_crypte","Ouvrir la porte avec la clé de brume"),
                    Atteindre("crypte","Explorer la Crypte de brume") },
                Xp=500, Or=100,
                Items=new[]{ new RecompenseItemT2("elixir_sp",2) } },
            new QueteT2 {
                Id="veilleur_brume", Titre="Le Veilleur de brume",
                Chapitre="Crypte — la voix sous la pierre", ZoneId="crypte",
                Famille=FamilleQueteT2.Histoire, NiveauRequis=19,
                PrerequisId="porte_crypte",
                DonneurId="pnj_conservateur", DonneurNom="Le conservateur",
                LieuDepart="Entrée de la Crypte", LieuFin="Salle du cœur",
                DialogueIntro=new[]{
                    "Le Veilleur garde le cœur qui souffle la brume sur Aubelia.",
                    "Vaincs-le et rapporte le cœur. Reviens-nous."},
                DialogueFin=new[]{
                    "Il bat encore, doucement. La brume se lève déjà."},
                Objectifs=new[]{
                    Tuer("veilleur","Vaincre le Veilleur de brume"),
                    Collecter("coeur_brume","Prendre le cœur de brume") },
                Xp=300, Or=300,
                Items=new[]{ new RecompenseItemT2("potion_sante",3) } },
            new QueteT2 {
                Id="debloc_eprouve", Titre="Donjons éprouvés",
                Chapitre="Crypte — la voix sous la pierre", ZoneId="crypte",
                Famille=FamilleQueteT2.Deblocage, NiveauRequis=19,
                PrerequisId="veilleur_brume",
                DonneurId="pnj_conservateur", DonneurNom="Le conservateur",
                LieuDepart="Salle du cœur", LieuFin="Sortie de la Crypte",
                DialogueIntro=new[]{
                    "Sur le chemin de sortie, cinq slimes de cristal rôdent.",
                    "Nettoie-les, et j'ouvre le mode Éprouvé des donjons."},
                DialogueFin=new[]{
                    "Impressionnant. Le mode Éprouvé est à toi."},
                Objectifs=new[]{ Tuer("slime_cristal","Tuer des slimes de cristal (Crypte)",5) },
                Xp=290, Or=150, DeblocageId="eprouve" },
            new QueteT2 {
                Id="epilogue_aubelia", Titre="La brume se lève",
                Chapitre="Ville — la brume se lève", ZoneId="ville",
                Famille=FamilleQueteT2.Histoire, NiveauRequis=20,
                PrerequisId="debloc_eprouve",
                DonneurId="pnj_conservateur", DonneurNom="Le conservateur",
                LieuDepart="Sortie de la Crypte", LieuFin="Ville d'Aubelia",
                DialogueIntro=new[]{
                    "Le raccourci de la forêt te ramène en ville en un pas.",
                    "L'aubergiste, Bram, puis ma vitrine : c'est ton tour d'honneur."},
                DialogueFin=new[]{
                    "Ton nom est dans le musée. Aubelia respire, grâce à toi."},
                Objectifs=new[]{
                    Parler("pnj_aubergiste","Passer à l'auberge"),
                    Parler("pnj_bram_forgeron","Passer à la forge"),
                    Parler("pnj_conservateur","Voir la nouvelle vitrine du musée") },
                Xp=400, Or=200 },
        };

        /// <summary>Habitants + répétables : parallèles à l'histoire,
        /// donneurs sur place en forêt, abandonnables, suivi libre.</summary>
        public static readonly QueteT2[] Secondaires =
        {
            new QueteT2 {
                Id="inscriptions_biblio", Titre="Les inscriptions de la bibliothécaire",
                Chapitre="Forêt — habitants", ZoneId="foret",
                Famille=FamilleQueteT2.Habitants, NiveauRequis=11,
                DonneurId="pnj_bibliothecaire", DonneurNom="La bibliothécaire",
                LieuDepart="Berges de la rivière", LieuFin="Berges de la rivière",
                DialogueIntro=new[]{
                    "Les fragments de carte portent des inscriptions runiques.",
                    "Rapporte-m'en deux, je les consigne dans le grand registre."},
                DialogueFin=new[]{ "Belles inscriptions ! On finira par lire cette langue." },
                Objectifs=new[]{ Collecter("fragment_carte","Ramasser des fragments de carte",2) },
                Xp=90, Or=30 },
            new QueteT2 {
                Id="stock_marchand", Titre="Le stock du marchand",
                Chapitre="Forêt — habitants", ZoneId="foret",
                Famille=FamilleQueteT2.Habitants, NiveauRequis=11,
                DonneurId="pnj_marchand", DonneurNom="Le marchand",
                LieuDepart="Berges de la rivière", LieuFin="Berges de la rivière",
                DialogueIntro=new[]{
                    "Il me faut du cuir pour mon étal : quatre pièces.",
                    "Loup ou loutre, je suis pas difficile. Je paie comptant."},
                DialogueFin=new[]{ "Quatre beaux cuirs ! Mon étal va avoir de l'allure." },
                Objectifs=new[]{ Collecter("cuir","Ramasser du cuir",4) },
                Xp=100, Or=50 },
            new QueteT2 {
                Id="planches_charpentier", Titre="Les outils de la scierie",
                Chapitre="Forêt — habitants", ZoneId="foret",
                Famille=FamilleQueteT2.Habitants, NiveauRequis=12,
                DonneurId="pnj_charpentier", DonneurNom="Le charpentier",
                LieuDepart="Sous-bois", LieuFin="Sous-bois",
                DialogueIntro=new[]{
                    "Les gobelins du bois m'ont volé deux outils de scierie.",
                    "Récupère-les, et la scie repart cet après-midi."},
                DialogueFin=new[]{ "Mes outils ! Du bon bois, une bonne scie, la ville tient." },
                Objectifs=new[]{ Collecter("outil","Récupérer des outils de scierie",2) },
                Xp=80, Or=35 },
            new QueteT2 {
                Id="rep_chasse_loups", Titre="Chasse aux loups (répétable)",
                Chapitre="Forêt — répétables", ZoneId="foret",
                Famille=FamilleQueteT2.Repetables, NiveauRequis=12,
                PrerequisId="foret_loups",
                DonneurId="pnj_bram_forgeron", DonneurNom="Bram, le forgeron",
                LieuDepart="Berges de la rivière", LieuFin="Berges de la rivière",
                DialogueIntro=new[]{
                    "Les loups rôdent toujours près de la rivière.",
                    "Huit de plus, je prends les fourrures. Répétable."},
                DialogueFin=new[]{ "Huit loups, propres ! Reviens quand tu veux." },
                Objectifs=new[]{ Tuer("loup","Chasser des loups des berges",8) },
                Xp=160, Or=70 },
            new QueteT2 {
                Id="rep_cuir", Titre="Cuir pour l'étal (répétable)",
                Chapitre="Forêt — répétables", ZoneId="foret",
                Famille=FamilleQueteT2.Repetables, NiveauRequis=12,
                PrerequisId="stock_marchand",
                DonneurId="pnj_marchand", DonneurNom="Le marchand",
                LieuDepart="Berges de la rivière", LieuFin="Berges de la rivière",
                DialogueIntro=new[]{
                    "Mon étal a toujours besoin de cuir : cinq pièces.",
                    "Je paie comptant, comme toujours. Répétable."},
                DialogueFin=new[]{ "Cinq beaux cuirs ! L'or circule, les affaires roulent." },
                Objectifs=new[]{ Collecter("cuir","Ramasser du cuir",5) },
                Xp=110, Or=70 },
        };

        public static QueteT2 ParId(string id)
        {
            foreach (var q in Histoire) if (q.Id == id) return q;
            foreach (var q in Secondaires) if (q.Id == id) return q;
            return null;
        }

        /// <summary>Zones T2 (ids registre Monde) + libellés carte.</summary>
        public static string NomZone(string zoneId) => zoneId switch
        {
            "foret" => "Forêt et rivière",
            "falaises" => "Falaises de brume",
            "crypte" => "Crypte de brume",
            "ville" => "Ville d'Aubelia",
            "abords" => "Abords de la ville",
            "interieur_auberge" => "Auberge",
            "interieur_forge" => "Forge",
            "interieur_taverne" => "Taverne",
            "interieur_musee" => "Musée",
            "interieur_mairie" => "Mairie",
            "interieur_maison" => "Maison",
            _ => zoneId ?? "",
        };

        /// <summary>Normalise un id de zone rapporté par T1/Monde
        /// (zone_foret, zone_entree_crypte…) vers l'id registre.</summary>
        public static string NormaliserZone(string zoneId)
        {
            if (string.IsNullOrEmpty(zoneId)) return "";
            string z = zoneId.StartsWith("zone_") ? zoneId.Substring(5) : zoneId;
            return z switch
            {
                "foret" or "lisiere_foret" or "pont_riviere" => "foret",
                "falaises" or "steles_falaises" => "falaises",
                "crypte" or "entree_crypte" => "crypte",
                "auberge" or "fontaine" or "marche" or "forge" => "ville",
                "abords_sud" or "camp_maitres" or "entree_mines" => "abords",
                _ => z,
            };
        }
    }
}
