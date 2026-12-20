// Aubelia - Integration personnages sculptes, volet B editeur (2026-12-16).
// Prepare les copies Resources des prefabs sculptes (le runtime ne peut
// charger par chemin que Resources/) et valide la bascule progressive
// joueur + PNJ ville avec repli sprite. Ne modifie JAMAIS les assets
// sculptes d'origine (Sculpte/Prefabs, Modeles, Textures, Animations) :
// copies seulement, vers Assets/Resources/AubeliaSculpte/.
// Ne lance pas le builder prototype tout seul : il cree une nouvelle
// scene (travail en cours perdu) - si les prefabs sculptes sont absents,
// on le dit et Dave/l'agent lance le menu prototype en connaissance.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Aubelia.Personnage3D.Sculpte;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Combat;

public static class IntegrationSculptesBuilder
{
    const string DossierPrefabs = "Assets/Aubelia/Personnage3D/Sculpte/Prefabs";
    const string DossierResources = "Assets/Resources/AubeliaSculpte";

    // Prefabs attendus des maintenant (prototype valide par Dave).
    static readonly string[] PrefabsAttendus =
        { "JoueurSculpte", "JoueuseSculptee", "AubergisteSculpte" };

    [MenuItem("Aubelia/Personnages sculptes/Intégration : préparer prefabs Resources (joueur + PNJ ville)")]
    public static void PreparerResources()
    {
        string message = PreparerResourcesSansDialogue();
        EditorUtility.DisplayDialog("Intégration personnages sculptés",
            message, "OK");
    }

    /// <summary>Meme preparation, sans dialogue (appelee par le menu
    /// « Construire tous PNJ + archetypes + tenues classes »).</summary>
    public static string PreparerResourcesSansDialogue()
    {
        var bilan = new List<string>();
        var manquants = new List<string>();
        Directory.CreateDirectory(DossierResources);

        // Attendus + progressifs deja deposes (Pnj_<id>,
        // Classe_<sexe>_<classe>, ArmeJoueur) : tout prefab du
        // dossier sculpte est copie, aucun code a changer quand le
        // volet art livre un nouveau PNJ ville ou une tenue de classe.
        var noms = new HashSet<string>(PrefabsAttendus);
        if (Directory.Exists(DossierPrefabs))
            foreach (var guid in AssetDatabase.FindAssets(
                         "t:Prefab", new[] { DossierPrefabs }))
            {
                string chemin = AssetDatabase.GUIDToAssetPath(guid);
                noms.Add(Path.GetFileNameWithoutExtension(chemin));
            }

        foreach (var nom in noms)
        {
            string source = DossierPrefabs + "/" + nom + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(source);
            if (prefab == null)
            {
                if (System.Array.IndexOf(PrefabsAttendus, nom) >= 0)
                    manquants.Add(nom);
                continue;
            }
            string defaut = PresentationSculptee.ValiderPrefab(prefab);
            if (defaut != null)
            {
                // Prefab invalide : on ne copie pas, le runtime retombera
                // proprement sur le sprite et la raison sera visible ici.
                bilan.Add("NON copie " + nom + " : " + defaut);
                continue;
            }
            string destination = DossierResources + "/" + nom + ".prefab";
            // Copie fichier par-dessus la destination SANS toucher
            // son .meta : le GUID Resources reste stable d'une
            // preparation a l'autre (DeleteAsset+CopyAsset le
            // changeait a chaque fois). Refresh reimporte.
            try
            {
                File.Copy(source, destination, overwrite: true);
                bilan.Add("copie " + nom + " -> Resources/AubeliaSculpte/");
            }
            catch (System.Exception ex)
            {
                bilan.Add("ECHEC copie " + nom + " : " + ex.Message);
            }
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string message = string.Join("\n", bilan);
        if (manquants.Count > 0)
            message += "\n\nPrefabs sculptes absents : "
                + string.Join(", ", manquants)
                + "\nLancer d'abord « Aubelia > Personnages sculptes > "
                + "Construire prototype + scene » (attention : il cree "
                + "une nouvelle scene, sauvegarder le travail en cours), "
                + "puis relancer ce menu. En attendant, repli sprite "
                + "automatique en jeu, aucun blocage.";
        Debug.Log("[Aubelia] Integration sculptes Resources :\n" + message);
        return message;
    }

    [MenuItem("Aubelia/Personnages sculptes/Valider intégration (repli sprites)")]
    public static void Valider()
    {
        var erreurs = new List<string>();
        var infos = new List<string>();

        // 1) Prefabs sculptes : absents/invalides = repli sprite prevu
        //    (info, pas erreur : la bascule est progressive).
        foreach (var nom in PrefabsAttendus)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(
                DossierPrefabs + "/" + nom + ".prefab");
            var copie = Resources.Load<GameObject>("AubeliaSculpte/" + nom);
            if (source == null)
                infos.Add(nom + " : prefab sculpte absent (repli sprite)");
            else
            {
                string defaut = PresentationSculptee.ValiderPrefab(source);
                if (defaut != null)
                    infos.Add(nom + " : prefab invalide, repli sprite ("
                              + defaut + ")");
                else if (copie == null)
                    infos.Add(nom + " : valide mais copie Resources absente "
                              + "(lancer le menu Integration : preparer)");
                else
                    infos.Add(nom + " : sculpte pret (prefab + Resources)");
            }
        }

        // 2) PNJ ville T1 + T2 + interieurs d'ambiance : mapping
        //    progressif Pnj_<id> (aubergiste = AubergisteSculpte).
        //    Absent/invalide = repli sprite (info) ; repli sprite
        //    absent = seule erreur (corps invisible sinon).
        //    Interieurs : ids/dossiers de SystemeInterieurArt
        //    .PnjDeLaZone (taverne/mairie/maison) ; les donneurs
        //    repris dedans (bram_forgeron, marchand, conservateur,
        //    aubergiste) sont deja dans la liste ville, dedoublonnes.
        var pnjAValider = new List<(string id, string dossier,
                                    string origine)>();
        var pnjVus = new HashSet<string>();
        void AjouterPnj(string id, string dossier, string origine)
        {
            if (pnjVus.Add(id)) pnjAValider.Add((id, dossier, origine));
        }
        foreach (var def in RegistrePnjT1.Tous)
            if (def.ZoneId == "ville")
                AjouterPnj(def.Id, def.DossierSprite, "ville T1");
        foreach (var def in RegistrePnjT2.Tous)
            if (def.ZoneId == "ville")
                AjouterPnj(def.Id, def.DossierSprite, "ville T2");
        AjouterPnj("tavernier", "tavernier", "interieur taverne");
        AjouterPnj("voyageur", "voyageur", "interieur taverne");
        AjouterPnj("clerc_archives", "bibliothecaire",
                   "interieur mairie");
        AjouterPnj("habitante", "habitante", "interieur maison");

        int pnjSculptes = 0;
        foreach (var (id, dossier, origine) in pnjAValider)
        {
            // Meme cascade que le runtime : nomme -> alias -> archetype.
            string chemin = null, defaut = "aucun candidat";
            foreach (var candidat in PresentationSculptee
                         .CheminsCandidatsPnj(id, dossier, ""))
            {
                var prefab = Resources.Load<GameObject>(candidat);
                defaut = prefab == null ? "prefab absent"
                    : PresentationSculptee.ValiderPrefab(prefab);
                chemin = candidat;
                if (defaut == null) break;
            }
            bool pret = defaut == null;
            if (pret) pnjSculptes++;
            infos.Add("PNJ " + origine + " " + id + " -> Resources/"
                      + chemin + (pret ? " : sculpte"
                      : " : repli sprite (" + defaut + ")"));
            // Le repli doit exister, sinon corps invisible : erreur.
            if (string.IsNullOrEmpty(dossier)
                || Resources.Load<Sprite>("AubeliaPerso/" + dossier
                    + "/idle_face") == null)
                erreurs.Add("Repli sprite PNJ " + id + " introuvable : "
                            + "AubeliaPerso/" + dossier + "/idle_face");
        }
        infos.Add("PNJ ville+interieurs sculptes : " + pnjSculptes
                  + "/" + pnjAValider.Count + " (replis sprite : "
                  + (pnjAValider.Count - pnjSculptes)
                  + ", progressif)");

        // 2b) Tous les prefabs du menu « Construire tous PNJ +
        //     archetypes + tenues classes » + echantillon d'alias
        //     d'instance T2/T3/T4 (meme cascade que le runtime).
        var attendus = PersonnagesSculptesBuilder.PrefabsAttendusTous;
        int attendusPrets = 0;
        foreach (var nom in attendus)
        {
            var prefab = Resources.Load<GameObject>("AubeliaSculpte/" + nom);
            if (prefab != null
                && PresentationSculptee.ValiderPrefab(prefab) == null)
                attendusPrets++;
        }
        infos.Add("Prefabs tous PNJ/archetypes/classes prets : "
                  + attendusPrets + "/" + attendus.Length
                  + " (absents = repli sprite progressif, lancer le menu "
                  + "« Construire tous PNJ + archetypes + tenues classes »)");
        var echantillonsAlias = new[]
        {
            ("cartographe_falaises", "cartographe", ""),
            ("herboriste_foret", "herboriste", ""),
            ("bram_camp", "forgeron", ""),
            ("noe_pont", "noe", ""),
            ("pnj_contremaitre_mines", "", ""),
            ("pnj_eclaireuse_mines", "", ""),
            ("pnj_mineur_blesse", "", ""),
            ("pnj_jardiniere_aurore", "herboriste", ""),
            ("pnj_mira_givreval", "habitante", ""),
            ("pnj_decor_test_pnj_forgeron", "forgeron",
             "pnj_decor_test_pnj_forgeron"),
            ("ombre_joueur", "ombre_joueuse", ""),
            ("stele_brume", "", ""),
        };
        foreach (var (id, dossier, ancrage) in echantillonsAlias)
        {
            var candidats = PresentationSculptee.CheminsCandidatsPnj(
                id, dossier, ancrage);
            string etat = candidats.Count == 0
                ? "aucun corps (objet, voulu)"
                : string.Join(" -> ", candidats);
            infos.Add("Alias " + id + " : " + etat);
        }

        // 2c) Tenues de classe joueur : 13 classes x 2 sexes.
        //     Absente/invalide = repli base sculptee puis sprite
        //     (info seulement, jamais une erreur : le repli sprite
        //     joueur est controle en 3).
        int classesSculptees = 0, classesTotal = 0;
        foreach (var sexe in new[] { "joueur", "joueuse" })
        {
            int sexeSculptees = 0;
            foreach (var classe in PresentationSculptee.ClassesSculptees)
            {
                classesTotal++;
                string chemin = PresentationSculptee
                    .CheminPrefabClasse(sexe, classe);
                var prefab = Resources.Load<GameObject>(chemin);
                string defaut = prefab == null ? "prefab absent"
                    : PresentationSculptee.ValiderPrefab(prefab);
                if (defaut == null) { classesSculptees++; sexeSculptees++; }
                infos.Add("Tenue " + sexe + "/" + classe
                          + " -> Resources/" + chemin
                          + (defaut == null ? " : sculptee"
                             : " : repli base sculptee/sprite ("
                               + defaut + ")"));
            }
            infos.Add("Tenues " + sexe + " sculptees : " + sexeSculptees
                      + "/" + PresentationSculptee.ClassesSculptees.Length);
        }
        infos.Add("Tenues de classe sculptees : " + classesSculptees
                  + "/" + classesTotal + " (replis : "
                  + (classesTotal - classesSculptees) + ", progressif)");

        // 3) Repli joueur gars/fille : obligatoire.
        foreach (var dossier in new[] { "joueur", "joueur_fille" })
            if (Resources.Load<Sprite>("AubeliaPerso/" + dossier
                                       + "/idle_face") == null)
                erreurs.Add("Repli sprite joueur introuvable : AubeliaPerso/"
                            + dossier + "/idle_face");

        // 4) Arme joueur : optionnelle (defaut nomme du prototype).
        infos.Add(Resources.Load<GameObject>("AubeliaSculpte/ArmeJoueur")
                  != null
            ? "Arme joueur : prefab present (attache hand_r)"
            : "Arme joueur : absente, attaque a mains nues (defaut nomme)");

        // 5) Reglage global : defaut active, sauvegarde de partie intacte
        //    (PlayerPrefs seulement, aucun fichier Sauvegarde touche).
        infos.Add("Reglage Personnages sculptes : "
                  + (ReglagesAubelia.PersonnagesSculptes
                     ? "active" : "desactive (sprites partout)")
                  + " (Parametres en jeu ou menus ci-dessous)");

        infos.Insert(0, "Bilan sculptes/replis : PNJ "
            + pnjSculptes + "/" + pnjAValider.Count + ", tenues classe "
            + classesSculptees + "/" + classesTotal
            + " (erreurs seulement si un repli sprite manque)");

        string bilan = (erreurs.Count == 0
                ? "Aucune erreur bloquante.\n"
                : "ERREURS :\n- " + string.Join("\n- ", erreurs) + "\n")
            + string.Join("\n", infos);
        Debug.Log("[Aubelia] Validation integration sculptes :\n" + bilan);
        EditorUtility.DisplayDialog("Validation intégration sculptés",
            bilan, "OK");
    }

    [MenuItem("Aubelia/Personnages sculptes/Activer personnages sculptés (défaut)")]
    public static void Activer()
    {
        ReglagesAubelia.DefinirPersonnagesSculptes(true);
        Debug.Log("[Aubelia] Personnages sculptes actives "
                  + "(repli sprite automatique si prefab/clip absent).");
    }

    [MenuItem("Aubelia/Personnages sculptes/Désactiver (repli sprites partout)")]
    public static void Desactiver()
    {
        ReglagesAubelia.DefinirPersonnagesSculptes(false);
        Debug.Log("[Aubelia] Personnages sculptes desactives : "
                  + "sprites directionnels partout.");
    }
}
#endif
