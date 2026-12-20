// Aubelia - Prefabs sculptes tous PNJ + archetypes + tenues de classe
// (2026-12-16, prepare localement sans PC, a generer dans Unity).
// Meme base sculptee CC0 Quaternius et memes correctifs que le prototype
// valide par Dave (corps decoupe sous tenue, Walk_Loop, bottes au sol) :
// ce fichier ne fait qu'assembler des variantes (modele, texture
// recoloree Aubelia, cheveux/barbe, tablier/jupe decoupes dans le
// peplum sculpte, capuche/epauliere gardees quand le sprite les porte,
// epee/chope en main). Aucun design par code, aucune scene creee,
// les 3 prefabs valides (joueur/joueuse/aubergiste) ne sont pas touches.
//
// Menu : Aubelia > Personnages sculptes > Construire tous PNJ +
// archetypes + tenues classes
// Genere dans Sculpte/Prefabs/ :
//   Pnj_<id>             PNJ nommes (ville, interieurs, maitres,
//                        donneurs Mines/Acte II)
//   PnjArchetype_<id>    corps par dossier sprite, repli sculpte de
//                        tout PNJ dynamique T3/T4 (PresentationSculptee)
//   Classe_<sexe>_<id>   13 classes x joueur/joueuse
// puis copie Resources via IntegrationSculptesBuilder (validation
// ValiderPrefab incluse). Repli sprite automatique si un prefab
// manque ou est invalide : aucun corps invisible.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Aubelia.Personnage3D.Sculpte;

public static partial class PersonnagesSculptesBuilder
{
    sealed class DefinitionSculptee
    {
        public string Nom;          // nom du prefab
        public string Modele;       // Male_Peasant / Female_Ranger / ...
        public string Texture;      // sous Textures/, sans .png
        public string Cheveux;      // FBX cheveux, "" = capuche seule
        public string CheveuxMat;   // suffixe materiau cheveux
        public Color CheveuxTeinte;
        public string Peau = "homme"; // homme / femme / foncee / pale
        public Vector3 Echelle = Vector3.one;
        public int Peplum;          // 0 rien, 1 tablier devant, 2 jupe
        public bool Capuche;
        public bool Epauliere;
        public bool Barbe;
        public bool Moustache;
        public int EnMain;          // 0 rien, 1 epee, 2 chope
    }

    static readonly Color Brun = new Color(0.36f, 0.24f, 0.16f);
    static readonly Color BrunClair = new Color(0.44f, 0.29f, 0.19f);
    static readonly Color Noir = new Color(0.15f, 0.13f, 0.12f);
    static readonly Color Gris = new Color(0.72f, 0.72f, 0.70f);
    static readonly Color Roux = new Color(0.58f, 0.28f, 0.14f);
    static readonly Color Blond = new Color(0.74f, 0.57f, 0.34f);
    static readonly Color Violet = new Color(0.38f, 0.24f, 0.48f);

    static DefinitionSculptee D(string nom, string modele, string texture,
        string cheveux, string cheveuxMat, Color teinte, string peau,
        Vector3 echelle, int peplum = 0, bool capuche = false,
        bool epauliere = false, bool barbe = false, int enMain = 0,
        bool moustache = false)
        => new DefinitionSculptee
        {
            Nom = nom, Modele = modele, Texture = texture,
            Cheveux = cheveux, CheveuxMat = cheveuxMat,
            CheveuxTeinte = teinte, Peau = peau, Echelle = echelle,
            Peplum = peplum, Capuche = capuche, Epauliere = epauliere,
            Barbe = barbe, EnMain = enMain, Moustache = moustache,
        };

    static Vector3 E(float x, float y, float z) => new Vector3(x, y, z);

    // PNJ nommes : ids runtime exacts (registres T1/T2, interieurs,
    // maitres du camp, donneurs Mines/Acte II). Sexe/cheveux/couleurs
    // relus contre les sprites idle_face (aubergiste = ancre).
    static readonly DefinitionSculptee[] DefinitionsPnj =
    {
        D("Pnj_boulangere", "Female_Peasant", "Tenues/T_Pnj_boulangere_Peasant",
          "Hair_Buns", "BrunClair", BrunClair, "femme", E(1.02f, 0.97f, 1f), peplum: 1),
        D("Pnj_bram_forgeron", "Male_Peasant", "Tenues/T_Pnj_bram_forgeron_Peasant",
          "Hair_Buzzed", "Noir", Noir, "homme", E(1.12f, 0.98f, 1.08f), peplum: 1, barbe: true),
        D("Pnj_marchand", "Male_Peasant", "Tenues/T_Pnj_marchand_Peasant",
          "Hair_SimpleParted", "Brun", Brun, "homme", E(1.04f, 0.98f, 1.02f), barbe: true),
        D("Pnj_conservateur", "Male_Peasant", "Tenues/T_Pnj_conservateur_Peasant",
          "Hair_SimpleParted", "Gris", Gris, "homme", E(0.98f, 0.99f, 0.98f), barbe: true),
        D("Pnj_herboriste", "Female_Ranger", "Tenues/T_Pnj_herboriste_Ranger",
          "Hair_Long", "Violet", Violet, "femme", E(0.96f, 0.98f, 0.96f), peplum: 2),
        D("Pnj_maitre_evolution_ecuyer", "Female_Ranger",
          "Tenues/T_Pnj_maitre_evolution_ecuyer_Ranger",
          "Hair_Long", "Gris", Gris, "femme", E(0.97f, 1f, 0.97f), peplum: 2),
        D("Pnj_tavernier", "Male_Peasant", "Tenues/T_Pnj_tavernier_Peasant",
          "Hair_Buzzed", "Brun", Brun, "homme", E(1.10f, 0.96f, 1.06f),
          peplum: 1, moustache: true, enMain: 2),
        D("Pnj_voyageur", "Male_Ranger", "Tenues/T_Pnj_voyageur_Ranger",
          "", "Brun", Brun, "homme", E(0.98f, 1f, 0.98f), capuche: true, barbe: true),
        D("Pnj_clerc_archives", "Female_Peasant", "Tenues/T_Pnj_clerc_archives_Peasant",
          "Hair_Buns", "Gris", Gris, "femme", E(0.96f, 0.97f, 0.96f), peplum: 2),
        D("Pnj_habitante", "Female_Peasant", "Tenues/T_Pnj_habitante_Peasant",
          "Hair_Long", "Blond", Blond, "femme", E(0.97f, 0.97f, 0.97f), peplum: 1),
        D("Pnj_maitre_ecuyer", "Male_Ranger", "Tenues/T_Pnj_maitre_ecuyer_Ranger",
          "Hair_SimpleParted", "Brun", Brun, "homme", E(1.06f, 1.02f, 1.04f),
          epauliere: true, barbe: true),
        D("Pnj_maitre_chasseur", "Female_Ranger", "Tenues/T_Pnj_maitre_chasseur_Ranger",
          "Hair_Long", "Roux", Roux, "femme", E(0.96f, 0.99f, 0.96f), peplum: 2),
        D("Pnj_maitre_runiste", "Male_Peasant", "Tenues/T_Pnj_maitre_runiste_Peasant",
          "Hair_Long", "Gris", Gris, "homme", E(0.98f, 1.01f, 0.98f), peplum: 2, barbe: true),
        D("Pnj_maitre_pelerin", "Female_Peasant", "Tenues/T_Pnj_maitre_pelerin_Peasant",
          "Hair_Long", "Blond", Blond, "femme", E(0.96f, 0.99f, 0.96f), peplum: 2),
        D("Pnj_noe_apprenti", "Male_Peasant", "Tenues/T_Pnj_noe_apprenti_Peasant",
          "Hair_SimpleParted", "BrunClair", BrunClair, "homme", E(0.94f, 0.96f, 0.94f), peplum: 1),
        D("Pnj_cartographe", "Male_Ranger", "Tenues/T_Pnj_cartographe_Ranger",
          "Hair_Buzzed", "Brun", Brun, "homme", E(0.99f, 1f, 0.99f), barbe: true),
        D("Pnj_bibliothecaire", "Female_Peasant", "Tenues/T_Pnj_bibliothecaire_Peasant",
          "Hair_Buns", "Gris", Gris, "femme", E(0.96f, 0.97f, 0.96f), peplum: 2),
        D("Pnj_charpentier", "Male_Peasant", "Tenues/T_Pnj_charpentier_Peasant",
          "Hair_Buzzed", "Brun", Brun, "homme", E(1.08f, 1f, 1.05f), peplum: 1, barbe: true),
        D("Pnj_collecteur", "Male_Peasant", "Tenues/T_Pnj_collecteur_Peasant",
          "Hair_SimpleParted", "Noir", Noir, "pale", E(0.88f, 1.03f, 0.90f)),
        D("Pnj_contremaitre_mines", "Female_Peasant",
          "Tenues/T_Pnj_contremaitre_mines_Peasant",
          "Hair_Buns", "Brun", Brun, "femme", E(1f, 0.98f, 1f), peplum: 1),
        D("Pnj_eclaireuse_mines", "Female_Ranger", "Tenues/T_Pnj_eclaireuse_mines_Ranger",
          "Hair_Long", "BrunClair", BrunClair, "femme", E(0.96f, 0.99f, 0.96f), peplum: 2),
        D("Pnj_marchand_mines", "Male_Peasant", "Tenues/T_Pnj_marchand_mines_Peasant",
          "Hair_SimpleParted", "Brun", Brun, "homme", E(1.03f, 0.98f, 1.01f), barbe: true),
        D("Pnj_forgeron_mines", "Male_Peasant", "Tenues/T_Pnj_forgeron_mines_Peasant",
          "Hair_Buzzed", "Noir", Noir, "homme", E(1.10f, 0.99f, 1.06f), peplum: 1, barbe: true),
        D("Pnj_mineur_blesse", "Male_Peasant", "Tenues/T_Pnj_mineur_blesse_Peasant",
          "Hair_SimpleParted", "Brun", Brun, "homme", E(1.02f, 0.98f, 1f), peplum: 1, barbe: true),
        D("Pnj_jardiniere_aurore", "Female_Ranger", "Tenues/T_Pnj_jardiniere_aurore_Ranger",
          "Hair_Long", "BrunClair", BrunClair, "femme", E(0.96f, 0.98f, 0.96f), peplum: 2),
    };

    // Archetypes par dossier sprite (repli sculpte T3/T4 + ombre).
    static readonly DefinitionSculptee[] DefinitionsArchetypes =
    {
        D("PnjArchetype_armurier", "Male_Peasant", "Tenues/T_Archetype_armurier_Peasant",
          "Hair_Buzzed", "Gris", Gris, "homme", E(1.08f, 1f, 1.05f), peplum: 1, barbe: true),
        D("PnjArchetype_bibliothecaire", "Female_Peasant",
          "Tenues/T_Archetype_bibliothecaire_Peasant",
          "Hair_Buns", "Gris", Gris, "femme", E(0.96f, 0.97f, 0.96f), peplum: 2),
        D("PnjArchetype_boulangere", "Female_Peasant", "Tenues/T_Archetype_boulangere_Peasant",
          "Hair_Buns", "BrunClair", BrunClair, "femme", E(1.02f, 0.97f, 1f), peplum: 1),
        D("PnjArchetype_cartographe", "Male_Ranger", "Tenues/T_Archetype_cartographe_Ranger",
          "Hair_Buzzed", "Brun", Brun, "homme", E(0.99f, 1f, 0.99f), barbe: true),
        D("PnjArchetype_charpentier", "Male_Peasant", "Tenues/T_Archetype_charpentier_Peasant",
          "Hair_Buzzed", "Brun", Brun, "homme", E(1.08f, 1f, 1.05f), peplum: 1, barbe: true),
        D("PnjArchetype_collecteur", "Male_Peasant", "Tenues/T_Archetype_collecteur_Peasant",
          "Hair_SimpleParted", "Noir", Noir, "pale", E(0.88f, 1.03f, 0.90f)),
        D("PnjArchetype_conservateur", "Male_Peasant", "Tenues/T_Archetype_conservateur_Peasant",
          "Hair_SimpleParted", "Gris", Gris, "homme", E(0.98f, 0.99f, 0.98f), barbe: true),
        D("PnjArchetype_forgeron", "Male_Peasant", "Tenues/T_Archetype_forgeron_Peasant",
          "Hair_Buzzed", "Noir", Noir, "homme", E(1.12f, 0.98f, 1.08f), peplum: 1, barbe: true),
        D("PnjArchetype_habitante", "Female_Peasant", "Tenues/T_Archetype_habitante_Peasant",
          "Hair_Long", "Blond", Blond, "femme", E(0.97f, 0.97f, 0.97f), peplum: 1),
        D("PnjArchetype_herboriste", "Female_Ranger", "Tenues/T_Archetype_herboriste_Ranger",
          "Hair_Long", "Violet", Violet, "femme", E(0.96f, 0.98f, 0.96f), peplum: 2),
        D("PnjArchetype_jardinier", "Male_Peasant", "Tenues/T_Archetype_jardinier_Peasant",
          "Hair_SimpleParted", "Brun", Brun, "homme", E(1f, 0.99f, 1f), barbe: true),
        D("PnjArchetype_maitre_brume", "Female_Ranger", "Tenues/T_Archetype_maitre_brume_Ranger",
          "Hair_Long", "Gris", Gris, "femme", E(0.97f, 1f, 0.97f), peplum: 2),
        D("PnjArchetype_maitre_chasseur", "Female_Ranger",
          "Tenues/T_Archetype_maitre_chasseur_Ranger",
          "Hair_Long", "Roux", Roux, "femme", E(0.96f, 0.99f, 0.96f), peplum: 2),
        D("PnjArchetype_maitre_ecuyer", "Male_Ranger", "Tenues/T_Archetype_maitre_ecuyer_Ranger",
          "Hair_SimpleParted", "Brun", Brun, "homme", E(1.06f, 1.02f, 1.04f),
          epauliere: true, barbe: true),
        D("PnjArchetype_maitre_pelerin", "Female_Peasant",
          "Tenues/T_Archetype_maitre_pelerin_Peasant",
          "Hair_Long", "Blond", Blond, "femme", E(0.96f, 0.99f, 0.96f), peplum: 2),
        D("PnjArchetype_maitre_runiste", "Male_Peasant",
          "Tenues/T_Archetype_maitre_runiste_Peasant",
          "Hair_Long", "Gris", Gris, "homme", E(0.98f, 1.01f, 0.98f), peplum: 2, barbe: true),
        D("PnjArchetype_marchand", "Male_Peasant", "Tenues/T_Archetype_marchand_Peasant",
          "Hair_SimpleParted", "Brun", Brun, "homme", E(1.04f, 0.98f, 1.02f), barbe: true),
        D("PnjArchetype_noe", "Male_Peasant", "Tenues/T_Archetype_noe_Peasant",
          "Hair_SimpleParted", "BrunClair", BrunClair, "homme", E(0.94f, 0.96f, 0.94f), peplum: 1),
        D("PnjArchetype_tavernier", "Male_Peasant", "Tenues/T_Archetype_tavernier_Peasant",
          "Hair_Buzzed", "Brun", Brun, "homme", E(1.10f, 0.96f, 1.06f),
          peplum: 1, moustache: true, enMain: 2),
        D("PnjArchetype_voyageur", "Male_Ranger", "Tenues/T_Archetype_voyageur_Ranger",
          "", "Brun", Brun, "homme", E(0.98f, 1f, 0.98f), capuche: true, barbe: true),
        D("PnjArchetype_ombre_joueur", "Male_Peasant", "Tenues/T_Archetype_ombre_joueur_Peasant",
          "Hair_SimpleParted", "Noir", Noir, "pale", Vector3.one),
        D("PnjArchetype_ombre_joueuse", "Female_Ranger",
          "Tenues/T_Archetype_ombre_joueuse_Ranger",
          "", "Noir", Noir, "pale", Vector3.one, peplum: 2, capuche: true),
    };

    // Tenues de classe : tenue recommandee du mapping textures,
    // capuche/epauliere selon la silhouette de classe (planche volet A).
    static readonly (string id, string tenue, bool capuche, bool epauliere)[] ClassesDef =
    {
        ("sans_classe", "Peasant", false, false),
        ("ecuyer", "Ranger", false, true),
        ("chasseur", "Ranger", true, false),
        ("runiste", "Peasant", false, false),
        ("pelerin", "Peasant", false, false),
        ("garde_brume", "Ranger", false, true),
        ("lame_cendres", "Ranger", false, true),
        ("pisteur_sylvestre", "Ranger", true, false),
        ("fauconnier_falaises", "Ranger", false, true),
        ("geomancien_profondeurs", "Peasant", false, false),
        ("tisseur_echos", "Peasant", false, false),
        ("veilleur_aube", "Peasant", false, false),
        ("passeur_ombres", "Ranger", true, false),
    };

    static IEnumerable<DefinitionSculptee> DefinitionsClasses()
    {
        foreach (var (id, tenue, capuche, epauliere) in ClassesDef)
        {
            string texture = "Tenues/T_Classe_" + id + "_" + tenue;
            yield return D("Classe_joueur_" + id, "Male_" + tenue, texture,
                capuche ? "" : "Hair_SimpleParted", "Brun", Brun, "homme",
                Vector3.one, capuche: capuche, epauliere: epauliere,
                barbe: id == "ecuyer" || id == "garde_brume"
                    || id == "lame_cendres" || id == "geomancien_profondeurs"
                    || id == "veilleur_aube",
                enMain: 1);
            yield return D("Classe_joueuse_" + id, "Female_" + tenue, texture,
                capuche ? "" : "Hair_Long", "BrunClair", BrunClair, "femme",
                Vector3.one, peplum: 2, capuche: capuche,
                epauliere: epauliere, enMain: 1);
        }
    }

    /// <summary>Tous les prefabs que ce menu genere (validateur).</summary>
    public static string[] PrefabsAttendusTous
    {
        get
        {
            var noms = new List<string>();
            foreach (var d in DefinitionsPnj) noms.Add(d.Nom);
            foreach (var d in DefinitionsArchetypes) noms.Add(d.Nom);
            foreach (var d in DefinitionsClasses()) noms.Add(d.Nom);
            return noms.ToArray();
        }
    }

    [MenuItem("Aubelia/Personnages sculptes/Construire tous PNJ + archetypes + tenues classes")]
    public static void ConstruireTousPnj()
    {
        // Controller existant reutilise tel quel : le recreer changerait
        // son GUID et casserait les 3 prefabs valides qui le referencent.
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(
            Base + "/Animations/PersonnageSculpte.controller");
        if (ctrl == null) ctrl = Controller();

        var yeux = Mat("Yeux", "T_Eye_Brown", null, Color.white, smoothness: 0.5f);
        var epee = Mat("Epee", "T_Epee_KayKit", null, Color.white, smoothness: 0.55f);
        var chope = Mat("Chope", "T_Chope_KayKit", null, Color.white, smoothness: 0.4f);
        var peaux = new Dictionary<string, Material>
        {
            ["homme"] = Mat("PeauHomme", "T_Peau_Homme", null,
                new Color(1f, 0.97f, 0.93f), smoothness: 0.25f),
            ["femme"] = Mat("PeauFemme", "T_Peau_Femme", null,
                new Color(1f, 0.97f, 0.94f), smoothness: 0.25f),
            ["foncee"] = Mat("PeauFoncee", "T_Peau_Femme", null,
                new Color(0.72f, 0.55f, 0.45f), smoothness: 0.25f),
            ["pale"] = Mat("PeauPale", "T_Peau_Homme", null,
                new Color(0.82f, 0.80f, 0.82f), smoothness: 0.25f),
        };
        var cheveuxMats = new Dictionary<string, Material>();
        Material CheveuxMat(DefinitionSculptee d)
        {
            if (!cheveuxMats.TryGetValue(d.CheveuxMat, out var m))
            {
                string tex = d.CheveuxMat == "BrunClair" || d.CheveuxMat == "Blond"
                    ? "T_Hair_2_BaseColor" : "T_Hair_1_BaseColor";
                m = Mat("Cheveux" + d.CheveuxMat, tex, null, d.CheveuxTeinte,
                        smoothness: 0.45f);
                cheveuxMats[d.CheveuxMat] = m;
            }
            return m;
        }

        var rotEpee = Quaternion.LookRotation(Vector3.right, Vector3.forward); // fusee sur +Z main, pointe cote pouce
        var rotChope = Quaternion.LookRotation(new Vector3(0, 0, 1), new Vector3(0, -1, 0));

        var toutes = new List<DefinitionSculptee>();
        toutes.AddRange(DefinitionsPnj);
        toutes.AddRange(DefinitionsArchetypes);
        toutes.AddRange(DefinitionsClasses());

        int ok = 0;
        var echecs = new List<string>();
        foreach (var d in toutes)
        {
            bool femme = d.Modele.StartsWith("Female");
            string normale = d.Modele.Contains("Ranger")
                ? "T_Ranger_Normal" : "T_Peasant_Normal";
            var tenue = Mat("Tenue_" + d.Nom, d.Texture, normale, Color.white);
            var cheveux = CheveuxMat(d);
            var cheveuxFbx = new List<string>();
            if (!string.IsNullOrEmpty(d.Cheveux)) cheveuxFbx.Add(d.Cheveux);
            if (d.Barbe) cheveuxFbx.Add("Hair_Beard");
            cheveuxFbx.Add(femme ? "Eyebrows_Female" : "Eyebrows_Regular");

            var root = Construire(d.Nom, d.Modele, tenue, peaux[d.Peau], yeux,
                cheveux, cheveuxFbx.ToArray(), d.Echelle, ctrl,
                femme ? "Superhero_Female_FullBody" : "Superhero_Male_FullBody",
                garderAvantBras: d.Modele == "Male_Peasant",
                extras: r =>
                {
                    if (d.Peplum != 0)
                    {
                        var peplumMat = Mat("Peplum_" + d.Nom, d.Texture, normale,
                            d.Peplum == 1
                                ? new Color(0.98f, 0.95f, 0.90f)
                                : new Color(0.95f, 0.92f, 0.88f),
                            doubleFace: true);
                        AjouterPeplum(r, d.Peplum == 1 ? "Tablier" : "Jupe",
                            peplumMat, avantSeulement: d.Peplum == 1,
                            facteurY: d.Peplum == 1 ? 5.2f : 3.6f,
                            echelleXZ: d.Peplum == 1 ? 1.24f : 1.16f);
                    }
                    if (d.Moustache) AjouterMoustache(r, cheveux);
                    if (d.EnMain == 1)
                        AjouterEnMain(r, "sword_1handed", "Epee", epee,
                            femme ? 1.00f : 1.07f, femme ? new Vector3(-0.008f, 0.042f, -0.010f) : new Vector3(-0.010f, 0.050f, -0.010f), rotEpee);
                    else if (d.EnMain == 2)
                        AjouterEnMain(r, "mug_full", "Chope", chope, 0.18f,
                            new Vector3(-0.03f, 0.08f, 0), rotChope);
                },
                garderCapuche: d.Capuche, garderEpauliere: d.Epauliere);

            if (root == null)
            {
                echecs.Add(d.Nom + " : modele " + d.Modele + " introuvable");
                continue;
            }
            // Prefab deja sauve par Construire : la racine de scene ne
            // doit pas polluer la scene ouverte de Dave.
            UnityEngine.Object.DestroyImmediate(root);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                Base + "/Prefabs/" + d.Nom + ".prefab");
            string defaut = prefab == null ? "prefab non sauve"
                : PresentationSculptee.ValiderPrefab(prefab);
            if (defaut != null) echecs.Add(d.Nom + " : " + defaut);
            else ok++;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // Copies Resources (runtime) + validation, sans dialogue bloquant.
        string bilanResources = IntegrationSculptesBuilder
            .PreparerResourcesSansDialogue();
        string message = "Prefabs sculptes generes : " + ok + "/"
            + toutes.Count + " valides (PNJ nommes "
            + DefinitionsPnj.Length + ", archetypes "
            + DefinitionsArchetypes.Length + ", tenues classes "
            + (ClassesDef.Length * 2) + ")."
            + (echecs.Count > 0
                ? "\nECHECS (repli sprite automatique) :\n- "
                  + string.Join("\n- ", echecs) : "")
            + "\n\n" + bilanResources;
        Debug.Log("[Aubelia] " + message);
        EditorUtility.DisplayDialog("Personnages sculptés — tous PNJ",
            message, "OK");
    }
}
#endif
