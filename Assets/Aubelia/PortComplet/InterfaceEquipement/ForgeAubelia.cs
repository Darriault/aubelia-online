// Forge Aubelia — logique PURE testable hors Play (tirage injectable).
// Port fidèle de Godot game_data.gd (2026-12-15) :
//  - améliorations +0..+10 par pièce, échec DOUX (jamais destruction/recul,
//    seuls matériaux + or de la tentative sont consommés) ;
//  - chances [100,100,95,90,85,75,65,55,45,35] % ;
//  - matériau selon famille (minerai/cuir/cristal) et palier de niveau
//    de la pièce T1..T6, or croissant avec +, rareté et palier ;
//  - lueur DESSINÉE (Resources/AubeliaForge/lueur_<couleur>.png) qui
//    grandit à chaque +1 : alpha 0,06+0,03×plus, échelle 0,72+0,04×plus
//    (EquipementImages.glow_alpha/glow_scale) — aucun effet par code ;
//  - accordages Braise/Rosée/Brume/Pierre (arme, palier lame >= 2) ;
//  - palier de lame 0..5 et 16 fabrications du forgeron.
// Les déblocages par quêtes (forge niv.3, améliorations, accordage niv.8)
// sont injectés en booléens : ce lot ne touche ni quêtes ni sauvegarde.
using System;
using System.Collections.Generic;

namespace Aubelia.PortComplet.InterfaceEquipement
{
    public sealed class CoutAmelioration
    {
        public int Cible, Chance, Nombre, Or, Palier;
        public string Materiau, Famille, Source;
    }

    public sealed class Accordage
    {
        public string Id, Nom, Element, Description, Materiau;
        public int Nombre, Or;
    }

    public sealed class ForgeAubelia
    {
        public const int PlusMax = 10;
        public static readonly int[] Chances = { 100, 100, 95, 90, 85, 75, 65, 55, 45, 35 };
        public const int PalierLameMax = 5;
        public const int PalierMinAccordage = 2;
        public static readonly int[] CoutsOrPalierLame = { 30, 60, 100, 150, 220 };
        public static readonly (string item, int nombre, string nom)[] CoutsPalierLame =
        { ("seve",3,"Sève épaisse"), ("carapace",4,"Carapace de scarabée"),
          ("cuir",4,"Cuir de gobelin"), ("minerai_fer",4,"Minerai de fer"),
          ("eclat_cristal",3,"Éclat de cristal") };

        static readonly Dictionary<string, string[]> Materiaux = new()
        {
            {"minerai", new[]{"minerai_fer","minerai_acier_noir","minerai_argent_lunaire",
                              "minerai_orichalque","minerai_adamantite","coeur_montagne"}},
            {"cuir",    new[]{"cuir","cuir_renforce","cuir_loup","cuir_ombre",
                              "cuir_draconique","cuir_primordial"}},
            {"cristal", new[]{"eclat_cristal","cristal_brume","cristal_azur",
                              "cristal_royal","cristal_astral","coeur_etoile"}},
        };
        static readonly Dictionary<string, string[]> Sources = new()
        {
            {"minerai", new[]{"Mines étage 4, rats et slimes des galeries",
                "Mines étages 6-7, galeries profondes","Mines étages 8-9, galeries de cristaux",
                "Mines étage 10, Gardien et filons profonds",
                "Mines étages 21-30, boss de l'étage 20 vaincu",
                "Mines étages 31-50, boss des étages 30/40 vaincus"}},
            {"cuir", new[]{"gobelins des Abords","loups de la forêt",
                "loups et dryades des Falaises","Araignée-mère et Crypte de brume",
                "boss et contrats profonds","boss majeurs et contrats d'éveil (niv. 36-50+)"}},
            {"cristal", new[]{"slimes de cristal, Mines étages 8-9",
                "brume des Falaises et de la Crypte","Veilleur de brume et galeries profondes",
                "Gardien des Mines et Veilleur, en farm","boss et contrats profonds",
                "boss majeurs et contrats d'éveil (niv. 36-50+)"}},
        };

        public static readonly Dictionary<string, Accordage> Accordages = new()
        {
            {"braise", new Accordage{Id="braise",Nom="Accordage de braise",Element="feu",
                Description="Coups de base en Feu : fort contre Nature, faible contre Eau/Terre.",
                Materiau="seve",Nombre=3,Or=80}},
            {"rosee", new Accordage{Id="rosee",Nom="Accordage de rosée",Element="eau",
                Description="Coups de base en Eau : fort contre Feu/Terre, faible contre Vent/Nature.",
                Materiau="herbe_brume",Nombre=3,Or=80}},
            {"brume", new Accordage{Id="brume",Nom="Accordage de brume",Element="ombre",
                Description="Coups de base en Ombre (fort contre Lumière) et +6 % de critique.",
                Materiau="eclat_cristal",Nombre=2,Or=100}},
            {"pierre", new Accordage{Id="pierre",Nom="Accordage de pierre",Element="terre",
                Description="Coups de base en Terre (fort contre Vent/Feu) et dégâts reçus −2 (min. 1).",
                Materiau="minerai_fer",Nombre=3,Or=80}},
        };

        /// <summary>16 fabrications du forgeron (FORGE_CRAFTS Godot).</summary>
        public static readonly Dictionary<string, (string item, int nombre, int or)> Fabrications = new()
        {
            {"casque_fer",("minerai_fer",4,150)},{"bouclier_fer",("minerai_fer",5,180)},
            {"gants_maille",("minerai_fer",3,120)},{"armure_maille",("minerai_fer",6,220)},
            {"bottes_fer",("minerai_fer",4,150)},{"anneau_cristal",("eclat_cristal",3,200)},
            {"collier_brume",("eclat_cristal",4,350)},{"gants_cristal",("eclat_cristal",4,350)},
            {"ceinture_cristal",("eclat_cristal",4,350)},{"cape_etoilee",("herbe_brume",5,300)},
            {"armure_chasseur",("cuir",5,160)},{"bouclier_braise",("minerai_fer",6,320)},
            {"carquois_chasseur",("cuir",4,180)},{"grimoire_brume",("eclat_cristal",3,220)},
            {"ceinture_soldat",("minerai_fer",3,140)},{"ceinture_braise",("minerai_fer",4,300)},
        };

        static readonly Random Aleatoire = new Random();
        readonly EtatInventaireEquipement _etat;
        public int PalierLame;
        public string AccordageActuel = "";
        // Déblocages injectés (quêtes debloc_forge / améliorations / debloc_accordage).
        public bool ForgeDebloquee, AmeliorationsDebloquees, AccordageDebloque;
        public event Action Change;

        public ForgeAubelia(EtatInventaireEquipement etat) { _etat = etat; }

        public static int PalierMateriau(int niveauPiece) =>
            niveauPiece <= 5 ? 1 : niveauPiece <= 10 ? 2 : niveauPiece <= 15 ? 3 :
            niveauPiece <= 20 ? 4 : niveauPiece <= 35 ? 5 : 6;

        public static string FamilleMateriau(string id)
        {
            var d = CatalogueItems.Def(id);
            if (d == null) return "minerai";
            if (d.Slot == "collier" || d.Slot == "anneau" ||
                id.StartsWith("robe_") || id.StartsWith("grimoire_") || id.StartsWith("baton_"))
                return "cristal";
            if (d.Slot == "cape" || d.Slot == "masque" || d.Slot == "gants" ||
                d.Slot == "ceinture" || d.Slot == "bottes" ||
                id.Contains("chasseur") || id.Contains("cuir"))
                return "cuir";
            return "minerai";
        }

        /// <summary>Coût du prochain + ; null si +10 ou non-équipement (upgrade_cost).</summary>
        public CoutAmelioration CoutProchainPlus(string id)
        {
            int plus = _etat.Plus(id);
            if (plus >= PlusMax || !CatalogueItems.EstEquipement(id)) return null;
            int cible = plus + 1;
            var d = CatalogueItems.Def(id);
            string famille = FamilleMateriau(id);
            int palier = PalierMateriau(d.Niveau);
            int or = (int)Math.Round((20 + cible * cible * 6) *
                        (1.0 + d.Rarete * 0.6) * (1.0 + (palier - 1) * 0.35));
            return new CoutAmelioration
            {
                Cible = cible, Chance = Chances[cible - 1],
                Materiau = Materiaux[famille][palier - 1],
                Nombre = 1 + (cible - 1) / 3 + d.Rarete,
                Or = or, Famille = famille, Palier = palier,
                Source = Sources[famille][palier - 1],
            };
        }

        /// <summary>
        /// Tente le prochain + (try_upgrade_equipment). tirage 0..1 injectable
        /// pour les tests, &lt;0 = aléatoire. Échec doux : pièce intacte.
        /// </summary>
        public string TenterAmelioration(string id, double tirage = -1)
        {
            if (!AmeliorationsDebloquees)
                return "Le forgeron t'apprendra la lueur des pièces.";
            if (!CatalogueItems.EstEquipement(id)) return "Ça ne s'améliore pas à la forge.";
            if (!_etat.Porte(id) && _etat.Compte(id) <= 0) return "Tu n'as pas cette pièce sur toi.";
            var cout = CoutProchainPlus(id);
            string nom = CatalogueItems.NomAffiche(id, _etat.Plus(id));
            if (cout == null) return $"{nom} est déjà à +{PlusMax}, le maximum.";
            if (_etat.Compte(cout.Materiau) < cout.Nombre || _etat.Or < cout.Or)
                return $"Pour passer {nom} à +{cout.Cible} ({cout.Chance} % de réussite), " +
                       $"il me faut {cout.Nombre} {NomJoueurAubelia.Nom(cout.Materiau)} (matériau palier {cout.Palier} : " +
                       $"{cout.Source}) et {cout.Or} or. Tu as {_etat.Compte(cout.Materiau)} " +
                       $"{NomJoueurAubelia.Nom(cout.Materiau)} et {_etat.Or} or.";
            _etat.DepenserOr(cout.Or);
            _etat.Retirer(cout.Materiau, cout.Nombre);
            // Générateur partagé : un new Random() par tentative peut
            // répéter le même tirage sur des clics rapprochés (graine
            // horloge), ce qui fausse les chances affichées.
            double r = tirage < 0 ? Aleatoire.NextDouble() : tirage;
            if (r * 100.0 >= cout.Chance)
                return $"Raté de peu… {nom} reste à +{_etat.Plus(id)}, intacte, sans recul. " +
                       "Les matériaux et l'or de la tentative sont consommés — réessaie quand tu veux.";
            _etat.Ameliorations[id] = cout.Cible;
            Change?.Invoke();
            return $"C'est fait ! {CatalogueItems.NomAffiche(id, cout.Cible)} — sa lueur grandit. " +
                   CatalogueItems.TexteStats(id, cout.Cible);
        }

        /// <summary>Couleur de lueur dessinée (glow_color_for) : arme = accordage,
        /// armure/arme sans accordage = neutre doré, autres pièces = argenté.</summary>
        public string CouleurLueur(string id)
        {
            var d = CatalogueItems.Def(id);
            string slot = d != null ? d.Slot : "";
            if (slot == "arme" && AccordageActuel != "") return AccordageActuel;
            return (slot == "arme" || slot == "armure") ? "neutre" : "argente";
        }
        public string LueurResources(string id) => "AubeliaForge/lueur_" + CouleurLueur(id);
        /// <summary>Opacité de la lueur dessinée, grandit à chaque +1 (0 si +0).</summary>
        public static float AlphaLueur(int plus) =>
            plus <= 0 ? 0f : 0.06f + Math.Min(plus, 10) * 0.03f;
        /// <summary>Échelle de la lueur dessinée, grandit à chaque +1.</summary>
        public static float EchelleLueur(int plus) =>
            0.72f + Math.Min(Math.Max(plus, 0), 10) * 0.04f;

        public string NomAccordage() =>
            Accordages.TryGetValue(AccordageActuel, out var a) ? a.Nom : "Aucun accordage";
        public string ElementAccordage() =>
            Accordages.TryGetValue(AccordageActuel, out var a) ? a.Element : "neutre";

        /// <summary>Pose/change l'accordage, même prix à chaque changement.</summary>
        public string TenterAccordage(string accordageId)
        {
            if (!AccordageDebloque)
                return "Le forgeron t'apprendra à accorder les éléments.";
            if (!Accordages.TryGetValue(accordageId ?? "", out var a)) return "Accordage inconnu.";
            if (PalierLame < PalierMinAccordage)
                return $"Il faut d'abord une lame au palier {PalierMinAccordage} pour l'accorder (tu es au palier {PalierLame}).";
            if (AccordageActuel == accordageId) return $"Ta lame porte déjà {NomAccordage()}.";
            if (_etat.Compte(a.Materiau) < a.Nombre || _etat.Or < a.Or)
                return $"{a.Nom} : il me faut {a.Nombre} {NomJoueurAubelia.Nom(a.Materiau)} et {a.Or} or. " +
                       $"Tu as {_etat.Compte(a.Materiau)} {NomJoueurAubelia.Nom(a.Materiau)} et {_etat.Or} or.";
            _etat.DepenserOr(a.Or);
            _etat.Retirer(a.Materiau, a.Nombre);
            AccordageActuel = accordageId;
            Change?.Invoke();
            return $"C'est fait ! {a.Nom} — {a.Description} Ta lame luit maintenant de cette couleur quand elle est améliorée.";
        }

        public string TenterFabrication(string id)
        {
            if (!ForgeDebloquee) return "Prouve-toi au forgeron d'abord.";
            if (!Fabrications.TryGetValue(id ?? "", out var c)) return "Je ne fabrique pas ça ici.";
            var d = CatalogueItems.Def(id);
            if (_etat.Compte(c.item) < c.nombre || _etat.Or < c.or)
                return $"{d.Nom} : il me faut {c.nombre} {NomJoueurAubelia.Nom(c.item)} et {c.or} or. " +
                       $"Tu as {_etat.Compte(c.item)} {NomJoueurAubelia.Nom(c.item)} et {_etat.Or} or.";
            _etat.DepenserOr(c.or);
            _etat.Retirer(c.item, c.nombre);
            _etat.Ajouter(id, 1);
            return $"C'est fait ! {d.Nom} [{CatalogueItems.NomsRaretes[d.Rarete]}] — " +
                   $"{CatalogueItems.TexteStats(id, 0)}. Équipe-le depuis l'inventaire (I).";
        }

        /// <summary>Palier de lame 0..5 (try_forge_upgrade Godot).</summary>
        public string TenterPalierLame()
        {
            if (!ForgeDebloquee) return "Rapporte des carapaces au forgeron pour ouvrir sa forge.";
            if (PalierLame >= PalierLameMax) return "Ton épée est déjà au palier maximum du prototype.";
            var c = CoutsPalierLame[PalierLame];
            int or = CoutsOrPalierLame[PalierLame];
            if (_etat.Compte(c.item) < c.nombre)
                return $"Pour le palier {PalierLame + 1}, il me faut {c.nombre} {c.nom} et {or} or. " +
                       $"Tu as {_etat.Compte(c.item)} {c.nom} et {_etat.Or} or.";
            if (_etat.Or < or)
                return $"Les matériaux y sont, mais la forge coûte aussi {or} or (charbon, temps, " +
                       $"savoir-faire). Tu en as {_etat.Or} — le marchand achète tes surplus, et les quêtes paient bien.";
            _etat.DepenserOr(or);
            _etat.Retirer(c.item, c.nombre);
            PalierLame++;
            Change?.Invoke();
            return $"C'est fait ! Ton épée est au palier {PalierLame}.";
        }
    }
}
