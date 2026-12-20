// Aubelia Online — T1 Intégration (2026-12-15).
// Menu Aubelia > T1 > Construire scène T1 complète jouable :
//   1. builder Monde T1 (ville Corepunk + place pavée + Abords) ;
//   2. ancrages d'intégration (PNJ manquants + POI q05-q10 dans les
//      Abords, progression sud sans aller-retour) + props POI existants
//      (PolyHaven CC0 / planches texturées, aucun design par code) ;
//   3. systèmes : AssembleurT1 (quêtes/UI/sauvegarde), BootstrapT1Combat
//      (joueur/PNJ/packs), PontEvenementsT1, DirecteurQuetesT1,
//      FontaineT1, DirecteurAudioT1 (ancres forge/marché/fontaine) ;
//   4. presets physiques sur tonneaux/caisses/bancs/étals/clôtures/
//      rochers du Monde, étiquettes de surface (pavé/terre/herbe/bois),
//      déclencheurs de zone porte sud + POI (quêtes + musique + minimap),
//      pool de butin physique, objets de quête ramassables, portes
//      auberge/forge si un battant identifiable existe en scène (sinon
//      ancres nommées + défaut journalisé) ;
//   5. sauvegarde Assets/Scenes/PortComplet/T1VilleAbords.unity.
// Idempotent : la racine d'intégration est remplacée, les builders Monde
// remplacent leurs racines ; la scène Corepunk3D d'origine n'est pas
// écrasée (sauvegarde sous le chemin T1 seulement).
// Unity absent de la VM : jamais exécuté ici, verdict Play PC de Dave.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T1;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.PhysiqueAudio.T1;
using Aubelia.PortComplet.IntegrationT2.Editor;
using Aubelia.PortComplet.IntegrationT3.Editor;
using Aubelia.PortComplet.IntegrationT4.Editor;
using Aubelia.PortComplet.IntegrationT5.Editor;
using Aubelia.PortComplet.PhysiqueAudio.T5;
using Aubelia.PortComplet.Gameplay.T2Quetes;
using Aubelia.PortComplet.IntegrationT2;
using Aubelia.PortComplet.IntegrationT3;
using Aubelia.PortComplet.IntegrationT4;
using Aubelia.PortComplet.IntegrationT5;
using Aubelia.PortComplet.Monde.T2;

namespace Aubelia.PortComplet.IntegrationT1.Editor
{
    public static class ConstruireSceneT1Complete
    {
        public const string NomRacine =
            "T1 — Intégration (ponts, POI, physique, audio)";
        const string FbxTonneau =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
            "wine_barrel_01/wine_barrel_01_2k.fbx";
        const string FbxCaisse =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
            "wooden_crate_01/wooden_crate_01_2k.fbx";
        const string FbxRocher =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
            "rock_07/rock_07_2k.fbx";

        [MenuItem("Aubelia/T1/Construire scène T1 complète jouable")]
        public static void Construire()
        {
            // 1. Monde T1 (ville + place + Abords), sauvegarde T1 incluse.
            ConstruireT1VilleAbords.ConstruireTout();
            if (GameObject.Find(ConstruirePlaceVilleT1.NomRacine) == null ||
                GameObject.Find(ConstruireAbordsT1.NomRacine) == null)
            {
                Debug.LogError("[T1/Intégration] Racines Monde T1 absentes " +
                    "après le builder Monde : intégration annulée, scène " +
                    "non modifiée par ce menu.");
                return;
            }
            Physics.SyncTransforms();

            var racine = OutilsPoseT1.RacineFraiche(null, NomRacine);
            Transform parent = racine.transform;
            var bilan = new List<string>();

            // 2. Presets physiques + surfaces sur le Monde déjà posé
            //    (avant nos props, pour ne pas toucher pool/collectibles).
            bilan.Add(PresetsEtSurfacesMonde());

            // 3. Ancrages d'intégration (PNJ manquants + POI q05-q10).
            var ancrages = new GameObject("Ancrages intégration T1");
            ancrages.transform.SetParent(parent, false);
            foreach (var a in AncragesIntegrationT1.Ville)
                OutilsPoseT1.PoserAncrage(ancrages.transform, a,
                    HauteurSol(a.Position.x, a.Position.z));
            foreach (var a in AncragesIntegrationT1.Abords)
                OutilsPoseT1.PoserAncrage(ancrages.transform, a,
                    HauteurSol(a.Position.x, a.Position.z));
            bilan.Add((AncragesIntegrationT1.Ville.Length +
                       AncragesIntegrationT1.Abords.Length) +
                      " ancrages intégration");

            // 4. Props POI (modèles/images existants seulement).
            PoserPropsPoi(parent);
            bilan.Add("props POI camp/mines/pont/stèles/lisière/crypte");

            // 5. Objets de quête ramassables + pool de butin physique.
            PoserObjetsQuete(parent);
            PoserPoolButin(parent);
            bilan.Add("8 objets de quête + pool butin x8");

            // 6. Déclencheurs de zone (quêtes + musique + minimap).
            PoserDeclencheurs(parent);
            bilan.Add("7 déclencheurs de zone");

            // 7. Systèmes runtime d'abord : un défaut de porte ne
            // doit jamais couper PNJ/quêtes/combat (2026-12-15).
            PoserSystemes(parent);

            // 8. Portes auberge/forge si battant identifiable.
            try { bilan.Add(BrancherPortes(parent)); }
            catch (System.Exception e)
            {
                Debug.LogWarning("[T1/Intégration] Portes non branchées : " +
                                 e.Message);
                bilan.Add("portes : défaut nommé, systèmes posés");
            }
            bilan.Add("Assembleur/Bootstrap/Pont/DirecteurQuetes/" +
                      "Fontaine/DirecteurAudio");

            // 9. Racines additives des autres tranches en ville.
            //    CORRECTIF 2026-12-16 (Dave : teleporteurs morts) :
            //    ConstruireTout recree la scene entiere; sans cette
            //    etape, un rebuild T1 seul effacait la transition
            //    Abords -> foret (T2), les ponts T3/T4 ville et la
            //    racine T5 poses par le builder jeu complet. Chaque
            //    pose est idempotente (racine remplacee), donc le
            //    rebuild jeu complet ulterieur reste sans doublon.
            bilan.Add(PoseSystemesT2.PoserVille());
            bilan.Add(PoseSystemesT3.PoserVille());
            bilan.Add(PoseSystemesT4.PoserVille());
            bilan.Add(PoseSystemesT5.PoserSceneJeu(
                "ville", ContexteMusiqueT5.Ville));

            // 10. Matériaux physiques en assets (sinon références perdues
            //    à la sauvegarde de scène).
            SauverMateriauxPhysiques();

            Directory.CreateDirectory(
                Path.GetDirectoryName(ConstruireT1VilleAbords.CheminScene));
            EditorSceneManager.SaveScene(
                EditorSceneManager.GetActiveScene(),
                ConstruireT1VilleAbords.CheminScene);
            AssetDatabase.SaveAssets();
            Debug.Log("[T1/Intégration] Scène T1 complète jouable sauvée : " +
                      ConstruireT1VilleAbords.CheminScene + " — " +
                      string.Join(", ", bilan.ToArray()) +
                      ". Play caméra basse par défaut, F9 place puis " +
                      "Abords, checklist Docs/port-complet-20261215/" +
                      "t1-integration.md.");
        }

        // ---------------------------------------------------------------
        static float HauteurSol(float x, float z) =>
            OutilsPoseT1.HauteurSol(x, z, 0f);

        static Vector3 AuSol(float x, float z) =>
            new Vector3(x, HauteurSol(x, z), z);

        static string PresetsEtSurfacesMonde()
        {
            int presets = 0, surfaces = 0;
            var problemes = new List<string>();
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                string nom = go.name;
                TypeObjetT1? type = null;
                if (nom.StartsWith("Tonneau")) type = TypeObjetT1.TonneauVide;
                else if (nom.StartsWith("Caisse marché") ||
                         nom.StartsWith("Caisse fermière"))
                    type = TypeObjetT1.CaisseBois;
                else if (nom.StartsWith("Banc sobre")) type = TypeObjetT1.Banc;
                else if (nom.StartsWith("Étal de marché"))
                    type = TypeObjetT1.EtalMarche;
                else if (nom.StartsWith("Poteau clôture") ||
                         nom.StartsWith("Lisse clôture"))
                    type = TypeObjetT1.Cloture;
                else if (nom.StartsWith("Rocher PolyHaven"))
                    type = TypeObjetT1.Rocher;
                if (type.HasValue)
                {
                    problemes.AddRange(CatalogueObjetsPhysiquesT1
                        .AppliquerPreset(go, type.Value));
                    presets++;
                }

                // Lot 13 (tournée Play lot 12) : surfaces réelles
                // par nom d'objet opaque (fondus alpha sans
                // collider ni étiquette). Pavé seulement anneaux
                // de place, seuils de porche et bords pierre
                // discrets ; terre battue douce sur coeurs de
                // rues/anneau/radiales/cours/allées, nappe
                // cour-jardin, potagers et chemin hors murs.
                SurfaceT1? surface = null;
                bool colliderSol = false;
                if (nom.Contains("fondu")) { /* alpha : jamais de collider */ }
                else if (nom.StartsWith("Place anneaux") ||
                    nom.StartsWith("Seuil pavés doux") ||
                    nom.Contains("bord pierre discret"))
                { surface = SurfaceT1.Pave; colliderSol = true; }
                else if (nom.StartsWith("Sol cour-jardin") ||
                         nom.Contains("(terre battue douce)") ||
                         nom.StartsWith("Cour terre battue douce") ||
                         nom.StartsWith("Allée terre battue douce") ||
                         nom.StartsWith("Potager (terre") ||
                         nom.Contains("(terre hors murs)"))
                { surface = SurfaceT1.Terre; colliderSol = true; }
                else if (nom.StartsWith("Banc sobre")) surface = SurfaceT1.Bois;
                if (colliderSol && go.GetComponent<Collider>() == null)
                {
                    var filtre = go.GetComponent<MeshFilter>();
                    if (filtre != null && filtre.sharedMesh != null)
                        go.AddComponent<MeshCollider>().sharedMesh =
                            filtre.sharedMesh;
                }
                if (surface.HasValue && go.GetComponent<Collider>() != null)
                {
                    var etiquette = go.GetComponent<EtiquetteSurfaceT1>() ??
                                    go.AddComponent<EtiquetteSurfaceT1>();
                    etiquette.surface = surface.Value;
                    etiquette.Appliquer();
                    surfaces++;
                }
            }
            foreach (var terrain in Object.FindObjectsByType<Terrain>(
                         FindObjectsSortMode.None))
            {
                var etiquette = terrain.gameObject
                    .GetComponent<EtiquetteSurfaceT1>() ??
                    terrain.gameObject.AddComponent<EtiquetteSurfaceT1>();
                etiquette.surface = SurfaceT1.Herbe;
                etiquette.Appliquer();
                surfaces++;
            }
            foreach (var p in problemes)
                Debug.LogWarning("[T1/Intégration] Preset : " + p);
            return presets + " presets physiques, " + surfaces +
                   " étiquettes de surface";
        }

        static void PoserPropsPoi(Transform parent)
        {
            var groupe = new GameObject("POI q05-q10 (props existants)");
            groupe.transform.SetParent(parent, false);
            Transform g = groupe.transform;
            var matPlanches = PaletteOliveT1.MateriauPbr("T1_PlanchesChene",
                "planches_chene", "Materiaux/",
                new Color(0.96f, 0.92f, 0.86f), false, Vector2.one);
            var matBoisSombre = PaletteOliveT1.MateriauPbr("T1_BoisSombre",
                "planches_chene", "Materiaux/",
                new Color(0.45f, 0.38f, 0.32f), false, Vector2.one);

            // Camp des maîtres : tonneaux/caisse + pile de bois planches.
            OutilsPoseT1.ModeleExistant(g, "Tonneau camp des maîtres",
                FbxTonneau, AuSol(-13.5f, -113.5f), 0.95f, 40f, null);
            OutilsPoseT1.ModeleExistant(g, "Caisse camp des maîtres",
                FbxCaisse, AuSol(-10.5f, -113.5f), 0.85f, -20f, null);
            for (int i = 0; i < 3; i++)
                OutilsPoseT1.Cylindre(g, "Bûche pile de bois camp",
                    AuSol(-12f + (i - 1) * 0.45f, -114.2f) +
                    Vector3.up * 0.22f, 0.16f, 1.6f, matBoisSombre);

            // Entrée des Mines : rochers + cadre de poutres planches.
            OutilsPoseT1.ModeleExistant(g, "Rocher entrée des Mines",
                FbxRocher, AuSol(29f, -121f), 3.4f, 70f, null);
            OutilsPoseT1.ModeleExistant(g, "Rocher entrée des Mines",
                FbxRocher, AuSol(23f, -122f), 2.6f, 200f, null);
            CadrePoutres(g, "Cadre entrée des Mines", 26f, -120f,
                         matBoisSombre, matPlanches);

            // Pont de planches sur le chemin sud (rivière = T2, nommé).
            var pont = new GameObject("Pont de planches (rivière T2)");
            pont.transform.SetParent(g, false);
            Vector3 basePont = AuSol(2f, -132f);
            for (int i = -2; i <= 2; i++)
                OutilsPoseT1.Boite(pont.transform, "Planche du pont",
                    basePont + new Vector3(0f, 0.18f, i * 0.85f),
                    new Vector3(3.8f, 0.16f, 0.8f), matPlanches);
            foreach (float cote in new[] { -1.8f, 1.8f })
                OutilsPoseT1.Boite(pont.transform, "Garde-corps du pont",
                    basePont + new Vector3(cote, 0.75f, 0f),
                    new Vector3(0.1f, 0.12f, 4.4f), matBoisSombre);

            // Stèles : rochers dressés.
            OutilsPoseT1.ModeleExistant(g, "Stèle de pierre",
                FbxRocher, AuSol(-18f, -138f), 2.8f, 15f, null);
            OutilsPoseT1.ModeleExistant(g, "Stèle de pierre",
                FbxRocher, AuSol(-20.5f, -136f), 2.0f, 120f, null);
            OutilsPoseT1.ModeleExistant(g, "Stèle de pierre",
                FbxRocher, AuSol(-15.5f, -140.5f), 1.6f, 260f, null);

            // Lisière + entrée Crypte d'attente.
            OutilsPoseT1.ModeleExistant(g, "Rocher lisière",
                FbxRocher, AuSol(14.5f, -143f), 2.4f, 90f, null);
            OutilsPoseT1.ModeleExistant(g, "Tonneau lisière",
                FbxTonneau, AuSol(10f, -143.5f), 0.95f, 10f, null);
            OutilsPoseT1.ModeleExistant(g, "Rocher entrée Crypte",
                FbxRocher, AuSol(5.5f, -146f), 3.0f, 180f, null);
            CadrePoutres(g, "Cadre entrée Crypte", 2f, -145f,
                         matBoisSombre, matPlanches);
        }

        static void CadrePoutres(Transform parent, string nom, float x,
                                 float z, Material sombre, Material planches)
        {
            var groupe = new GameObject(nom + " (poutres planches)");
            groupe.transform.SetParent(parent, false);
            foreach (float cote in new[] { -1.6f, 1.6f })
                OutilsPoseT1.Boite(groupe.transform, "Poteau " + nom,
                    AuSol(x + cote, z) + Vector3.up * 1.5f,
                    new Vector3(0.28f, 3f, 0.28f), sombre);
            OutilsPoseT1.Boite(groupe.transform, "Linteau " + nom,
                AuSol(x, z) + Vector3.up * 3.1f,
                new Vector3(3.8f, 0.3f, 0.34f), planches);
        }

        static void PoserObjetsQuete(Transform parent)
        {
            var groupe = new GameObject("Objets de quête T1 (E)");
            groupe.transform.SetParent(parent, false);
            Transform g = groupe.transform;
            // q02 boulangère : trois objets NOMMÉS (Dave,
            // 2026-12-19), assortis aux props et au dialogue.
            ObjetQuete(g, "q02_objets_deplaces", "objet_deplace",
                "Caisse de pains", false, FbxCaisse, 37f, -4f);
            ObjetQuete(g, "q02_objets_deplaces", "objet_deplace",
                "Tonneau de farine", false, FbxTonneau, 40f, -12f);
            ObjetQuete(g, "q02_objets_deplaces", "objet_deplace",
                "Caisse de vaisselle du marché", false, FbxCaisse,
                35f, -13f);
            // q04 carnet de Noé au camp gobelin.
            ObjetQuete(g, "q04_pas_sans_pieds", "carnet_noe",
                "Carnet de Noé", true, FbxCaisse, 21.5f, -124.5f);
            // q06 éclats de fer chantant à l'entrée des Mines.
            ObjetQuete(g, "q06_fer_qui_chante", "eclat_fer_chantant",
                "Éclat de fer chantant", true, FbxRocher, 24f, -118.5f);
            ObjetQuete(g, "q06_fer_qui_chante", "eclat_fer_chantant",
                "Éclat de fer chantant", true, FbxRocher, 28.5f, -119f);
            ObjetQuete(g, "q06_fer_qui_chante", "eclat_fer_chantant",
                "Éclat de fer chantant", true, FbxRocher, 26f, -116.5f);
            // q09 registre des dettes aux stèles.
            ObjetQuete(g, "q09_receveur_encaisse", "registre_dettes",
                "Registre des dettes", true, FbxCaisse, -17f, -139.5f);
        }

        static void ObjetQuete(Transform parent, string queteId, string cible,
                               string libelle, bool objetHistoire,
                               string fbx, float x, float z)
        {
            var go = OutilsPoseT1.ModeleExistant(parent,
                libelle + " (prop existant)", fbx, AuSol(x, z),
                fbx == FbxRocher ? 0.7f : 0.55f, 30f, null);
            if (go == null) return;
            var point = go.AddComponent<PointInteractionT1>();
            point.queteId = queteId;
            point.cibleId = cible;
            point.libelle = libelle;
            point.objetQuete = objetHistoire;
            go.SetActive(false); // DirecteurQuetesT1 active pendant la quête
        }

        static void PoserPoolButin(Transform parent)
        {
            var groupe = new GameObject("Pool butin physique T1");
            groupe.transform.SetParent(parent, false);
            for (int i = 0; i < 8; i++)
            {
                var go = OutilsPoseT1.ModeleExistant(groupe.transform,
                    "Butin au sol (caisse existante)", FbxCaisse,
                    new Vector3(0f, -50f, 0f), 0.42f, i * 40f, null);
                if (go == null) continue;
                go.AddComponent<Rigidbody>();
                go.AddComponent<ButinAuSolT1>();
                go.SetActive(false);
            }
        }

        static void PoserDeclencheurs(Transform parent)
        {
            var groupe = new GameObject("Déclencheurs de zone T1");
            groupe.transform.SetParent(parent, false);
            Transform g = groupe.transform;
            // Porte sud : sens de traversée ville <-> Abords (q04 + musique).
            Declencheur(g, "Seuil porte sud forteresse (ville/Abords)",
                PlanVilleVasteT1.PorteSud.x, PlanVilleVasteT1.PorteSud.y,
                new Vector3(9f, 4f, 4f), "zone_abords_sud",
                ZoneT1.Abords, sens: true);
            Declencheur(g, "Zone camp des maîtres", -12f, -112f,
                new Vector3(16f, 4f, 14f), "zone_camp_maitres",
                ZoneT1.Abords, sens: false);
            Declencheur(g, "Zone entrée des Mines", 26f, -120f,
                new Vector3(16f, 4f, 14f), "zone_entree_mines",
                ZoneT1.Abords, sens: false);
            Declencheur(g, "Zone pont de la rivière", 2f, -132f,
                new Vector3(14f, 4f, 12f), "zone_pont_riviere",
                ZoneT1.Abords, sens: false);
            Declencheur(g, "Zone stèles des falaises", -18f, -138f,
                new Vector3(16f, 4f, 14f), "zone_steles_falaises",
                ZoneT1.Abords, sens: false);
            Declencheur(g, "Zone lisière de la forêt", 12f, -142f,
                new Vector3(14f, 4f, 12f), "zone_lisiere_foret",
                ZoneT1.Abords, sens: false);
            Declencheur(g, "Zone entrée de la Crypte", 2f, -145f,
                new Vector3(12f, 4f, 10f), "zone_entree_crypte",
                ZoneT1.Abords, sens: false);
        }

        static void Declencheur(Transform parent, string nom, float x,
                                float z, Vector3 taille, string zoneId,
                                ZoneT1 zoneAudio, bool sens)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            go.transform.position = AuSol(x, z) + Vector3.up * 2f;
            var col = go.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = taille;
            var decl = go.AddComponent<DeclencheurZoneQueteT1>();
            decl.zoneQueteId = zoneId;
            decl.zoneAudio = zoneAudio;
            decl.sensTraversee = sens;
        }

        static string BrancherPortes(Transform parent)
        {
            // Battant identifiable = objet « porte » avec rendu, hors
            // piliers/linteaux/porte sud/ancres d'intégration.
            var candidates = new List<GameObject>();
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                string nom = go.name.ToLowerInvariant();
                // Battant seulement : les montants/traverses/linteaux
                // ne sont pas des portes physiques (exception
                // HingeJoint 2026-12-15 qui coupait les systèmes).
                if (!nom.Contains("vantail porte")) continue;
                if (nom.Contains("sud") || nom.Contains("pilier") ||
                    nom.Contains("linteau") || nom.Contains("portail") ||
                    nom.StartsWith("porte_auberge") ||
                    nom.StartsWith("porte_forge"))
                    continue;
                if (go.GetComponentInChildren<Renderer>() == null) continue;
                if (go.transform.IsChildOf(parent)) continue;
                candidates.Add(go);
            }
            int branchees = 0;
            foreach (var go in candidates)
            {
                if (go.GetComponent<PorteBatimentT1>() != null) continue;
                bool auberge = go.transform.position.x < 0f;
                var porte = go.AddComponent<PorteBatimentT1>();
                porte.idPorte = auberge ? "porte_auberge" : "porte_forge";
                porte.libelle = auberge ? "Porte de l'auberge"
                                        : "Porte de la forge";
                branchees++;
            }
            if (branchees == 0)
            {
                Debug.LogWarning("[T1/Intégration] Aucun battant de porte " +
                    "auberge/forge identifiable en scène : ancres " +
                    "porte_auberge/porte_forge posées, PorteBatimentT1 à " +
                    "brancher quand l'art des bâtiments aura des battants " +
                    "séparés (défaut nommé, pas bloquant T1).");
                return "portes : ancres nommées (battants absents, défaut)";
            }
            return branchees + " porte(s) physique(s) branchée(s)";
        }

        static void PoserSystemes(Transform parent)
        {
            var go = new GameObject("T1 — Systèmes (quêtes, combat, pont, audio)");
            go.transform.SetParent(parent, false);

            var assembleur = go.AddComponent<AssembleurT1>();
            assembleur.InteractionDonneurDistance = false; // E = proximité

            var bootstrap = go.AddComponent<BootstrapT1Combat>();
            bootstrap.NombreSlimes = 5;
            bootstrap.NombreLapins = 4;
            bootstrap.NombreGobelins = 2; // + 4 de quête q04 niveau 4

            var directeur = go.AddComponent<DirecteurAudioT1>();
            directeur.ancreForge = Ancrage("pnj_forgeron");
            directeur.ancreMarche = Ancrage("pnj_marchand");
            directeur.ancreFontaine = Ancrage("poi_fontaine");
            // ancreFeu/ancreRiviere : pas de feu/rivière visuels en T1,
            // émetteurs laissés vides plutôt que son sans source visible.

            go.AddComponent<FontaineT1>();
            var pont = go.AddComponent<PontEvenementsT1>();
            pont.assembleur = assembleur;
            pont.directeurAudio = directeur;
            go.AddComponent<DirecteurQuetesT1>();
        }

        static Transform Ancrage(string nom)
        {
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (a.Nom == nom) return a.transform;
            return null;
        }

        static void SauverMateriauxPhysiques()
        {
            const string dossier =
                "Assets/Aubelia/PortComplet/IntegrationT1/MateriauxPhysiques";
            var vus = new HashSet<PhysicsMaterial>();
            foreach (var col in Object.FindObjectsByType<Collider>(
                         FindObjectsSortMode.None))
            {
                var mat = col.sharedMaterial;
                if (mat == null || !vus.Add(mat)) continue;
                if (AssetDatabase.Contains(mat)) continue;
                Directory.CreateDirectory(dossier);
                string chemin = dossier + "/" +
                    (string.IsNullOrEmpty(mat.name)
                        ? "PhysiqueT1" : mat.name) + ".physicMaterial";
                if (AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(chemin)
                        == null)
                    AssetDatabase.CreateAsset(mat, chemin);
            }
        }

        // ---------------------------------------------------------------
        [MenuItem("Aubelia/T1/Valider intégration T1 en scène")]
        public static void Valider()
        {
            int erreurs = 0;
            void Exiger(bool condition, string message)
            {
                if (!condition)
                {
                    Debug.LogError("[T1/Intégration] " + message);
                    erreurs++;
                }
            }
            Exiger(GameObject.Find(NomRacine) != null,
                   "racine d'intégration absente (lancer le builder).");
            Exiger(Object.FindFirstObjectByType<AssembleurT1>() != null,
                   "AssembleurT1 absent.");
            Exiger(Object.FindFirstObjectByType<BootstrapT1Combat>() != null,
                   "BootstrapT1Combat absent.");
            Exiger(Object.FindFirstObjectByType<PontEvenementsT1>() != null,
                   "PontEvenementsT1 absent.");
            Exiger(Object.FindFirstObjectByType<DirecteurQuetesT1>() != null,
                   "DirecteurQuetesT1 absent.");
            Exiger(Object.FindFirstObjectByType<FontaineT1>() != null,
                   "FontaineT1 absent.");
            Exiger(Object.FindFirstObjectByType<DirecteurAudioT1>() != null,
                   "DirecteurAudioT1 absent.");
            var ancrages = new HashSet<string>();
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                ancrages.Add(a.Nom);
            foreach (var a in DonneesAncragesT1.Ville)
                Exiger(ancrages.Contains(a.Nom), "ancrage absent : " + a.Nom);
            foreach (var a in DonneesAncragesT1.Abords)
                Exiger(ancrages.Contains(a.Nom), "ancrage absent : " + a.Nom);
            foreach (var a in AncragesIntegrationT1.Ville)
                Exiger(ancrages.Contains(a.Nom), "ancrage absent : " + a.Nom);
            foreach (var a in AncragesIntegrationT1.Abords)
                Exiger(ancrages.Contains(a.Nom), "ancrage absent : " + a.Nom);
            int declencheurs = Object
                .FindObjectsByType<DeclencheurZoneQueteT1>(
                    FindObjectsSortMode.None).Length;
            Exiger(declencheurs >= 7,
                   "déclencheurs de zone : " + declencheurs + " (< 7).");
            // Teleporteurs (2026-12-16) : la scene ville doit porter
            // la transition foret ET les ponts additifs, sinon les
            // cercles animes sont decoratifs. C'est exactement le
            // trou laisse par le rebuild T1 seul du lot 13.
            Exiger(Object.FindFirstObjectByType<AssembleurT2>() != null,
                   "AssembleurT2 absent (racine T2 ville).");
            Exiger(Object.FindFirstObjectByType<PontEvenementsT2>() != null,
                   "PontEvenementsT2 absent : portail foret mort.");
            Exiger(Object.FindFirstObjectByType<PontEvenementsT3>() != null,
                   "PontEvenementsT3 absent (racine T3 ville).");
            Exiger(Object.FindFirstObjectByType<PontEvenementsT4>() != null,
                   "PontEvenementsT4 absent (racine T4 ville).");
            Exiger(Object.FindFirstObjectByType<PontEvenementsT5>() != null,
                   "PontEvenementsT5 absent (racine T5 ville).");
            TransitionZoneT2 foret = null;
            foreach (var t in Object.FindObjectsByType<TransitionZoneT2>(
                         FindObjectsSortMode.None))
                if (t.zoneCible == "foret") foret = t;
            Exiger(foret != null,
                   "TransitionZoneT2 vers foret absente.");
            if (foret != null)
            {
                Exiger(foret.spawnCible == "spawn_depuis_abords",
                       "spawn foret incorrect : " + foret.spawnCible);
                var col = foret.GetComponent<BoxCollider>();
                Exiger(col != null && col.isTrigger && col.enabled,
                       "trigger portail foret absent/desactive.");
            }
            int butins = Object.FindObjectsByType<ButinAuSolT1>(
                FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            Exiger(butins >= 8, "pool butin : " + butins + " (< 8).");
            Debug.Log("[T1/Intégration] Validation scène : " + erreurs +
                      " erreur(s), " + ancrages.Count + " ancrages, " +
                      declencheurs + " déclencheurs, " + butins +
                      " butins pool. Contrôle éditeur, pas un Play Mode.");
        }
    }
}
