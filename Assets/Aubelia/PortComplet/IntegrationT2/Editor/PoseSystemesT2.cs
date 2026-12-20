// Aubelia Online — T2 Intégration, pose éditeur (2026-12-15, local).
// Pose les systèmes des 4 lots dans une scène T2 déjà construite par
// le lot Monde (ou la racine additive T2 dans la scène T1) :
// AssembleurT1 + AssembleurT2, Bootstrap combat T1 (joueur seul) +
// T2 (extension seule, packs/PNJ par les directeurs d'intégration
// aux ancrages Monde), DirecteurAudioT2 (ancres rivière/feu/vent),
// physique de zone (rivière segmentée, couloir de vent à rafales,
// brume/braises/toiles Crypte, météo), étiquettes de surface,
// presets d'objets sur les props existants, objets de quête,
// interactables E, pool de butin, CameraRig basse sur la caméra de
// validation Monde. Aucun design/son par code : props PolyHaven CC0
// et supports Monde existants seulement. Idempotent : racine
// d'intégration remplacée, zones Monde doublées désactivées à chaque
// pose (le builder Monde les recrée, on re-désactive).
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.Physique;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Gameplay.T2Quetes;
using Aubelia.PortComplet.IntegrationT1;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.Monde.T2;
using Aubelia.PortComplet.PhysiqueAudio.T1;
using Aubelia.PortComplet.PhysiqueAudio.T2;

namespace Aubelia.PortComplet.IntegrationT2.Editor
{
    public static class PoseSystemesT2
    {
        public const string NomRacine =
            "T2 — Intégration (systèmes, ponts, physique, audio)";
        const string FbxTonneau =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
            "wine_barrel_01/wine_barrel_01_2k.fbx";
        const string FbxCaisse =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
            "wooden_crate_01/wooden_crate_01_2k.fbx";
        const string FbxRocher =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
            "rock_07/rock_07_2k.fbx";

        public static string SpawnDefaut(string zone) => zone switch
        {
            "falaises" => "spawn_gate",
            "crypte" => "spawn_gate",
            "ville" => "spawn_joueur",
            _ => "spawn_depuis_abords",
        };

        static Dictionary<string, Transform> Ancrages(string zone)
        {
            var d = new Dictionary<string, Transform>();
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (a.ZoneId == zone) d[a.Nom] = a.transform;
            return d;
        }

        static Transform Ancrage(Dictionary<string, Transform> d,
                                 string nom) =>
            d.TryGetValue(nom, out var t) ? t : null;

        static Vector3 Pos(Dictionary<string, Transform> d, string nom,
                           float dx = 0f, float dz = 0f)
        {
            var t = Ancrage(d, nom);
            return (t != null ? t.position : Vector3.zero) +
                   new Vector3(dx, 0f, dz);
        }

        /// <summary>Scène T2 (foret/falaises/crypte) après le builder
        /// Monde. Retourne le bilan journalisé par le builder unique.</summary>
        public static string PoserZone(string zone)
        {
            var ancrages = Ancrages(zone);
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacine);
            Transform parent = racine.transform;
            var bilan = new List<string>();

            // Alias spawn_joueur : BootstrapT1Combat y pose le joueur
            // (sinon repli coordonnées ville, dans la clairière boss).
            var spawn = Ancrage(ancrages, SpawnDefaut(zone));
            if (spawn != null)
            {
                var alias = new GameObject("spawn_joueur");
                alias.transform.SetParent(parent, false);
                alias.transform.position = spawn.position;
                alias.transform.rotation = spawn.rotation;
                var marqueur = alias.AddComponent<PointAncrageMonde>();
                marqueur.ZoneId = zone;
                marqueur.Nom = "spawn_joueur";
                marqueur.Type = TypeAncrage.SpawnJoueur;
                marqueur.Note = "Alias intégration T2 = " +
                                SpawnDefaut(zone) + " (BootstrapT1Combat).";
            }

            bilan.Add(PoserCamera(zone));
            bilan.Add(PresetsEtSurfaces(zone));
            PoserObjetsQuete(parent, zone, ancrages);
            PoserInteractables(parent, zone, ancrages);
            PoserPoolButin(parent);
            bilan.Add("objets de quête + interactables E + pool butin x8");

            var systemes = new GameObject(
                "T2 — Systèmes (quêtes, combat, pont, audio, physique)");
            systemes.transform.SetParent(parent, false);
            PoserSystemes(systemes, zone, ancrages, modeComplet: true);
            bilan.Add("AssembleurT1+T2, BootstrapT1+T2, directeurs, " +
                      "pont, DirecteurAudioT2, physique " + zone);
            return string.Join(", ", bilan.ToArray());
        }

        /// <summary>Scène T1 ville/Abords : racine additive seulement,
        /// rien du T1 n'est remplacé (PontT1 garde la main).</summary>
        public static string PoserVille()
        {
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacine);
            Transform parent = racine.transform;

            // Portail forêt des Abords : le Monde T1 a posé l'ancrage
            // (2,-146) sans transition ; on branche le hook T2 dessus.
            string bilanPortail = "portail forêt introuvable (défaut)";
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
            {
                if (a.Nom != "portail_foret") continue;
                var col = a.GetComponent<BoxCollider>() ??
                          a.gameObject.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(6f, 3.5f, 2.5f);
                col.center = Vector3.up * 1.75f;
                var transition = a.GetComponent<TransitionZoneT2>() ??
                                 a.gameObject.AddComponent<TransitionZoneT2>();
                transition.zoneSource = "abords";
                transition.zoneCible = "foret";
                transition.spawnCible = "spawn_depuis_abords";
                transition.gate = "";
                transition.chargerSceneAutomatiquement = false;
                bilanPortail = "transition Abords -> forêt branchée";
            }

            var systemes = new GameObject(
                "T2 — Systèmes ville (livre/carte/compétences, pont)");
            systemes.transform.SetParent(parent, false);
            systemes.AddComponent<AssembleurT2>()
                    .InteractionDonneurDistance = false;
            var pont = systemes.AddComponent<PontEvenementsT2>();
            pont.zoneId = "ville";
            pont.modeComplet = false;
            pont.spawnDefaut = "spawn_joueur";
            return bilanPortail + ", AssembleurT2 + pont ville additifs";
        }

        static string PoserCamera(string zone)
        {
            foreach (var cam in Object.FindObjectsByType<Camera>(
                         FindObjectsSortMode.None))
            {
                var existant = cam.GetComponent<CameraRig>();
                if (existant != null)
                {
                    // Crypte : cadrage donjon sérialisé (murs de
                    // premier plan, tournée T2) ; CameraRig le
                    // détecte aussi par nom de scène sans rebuild.
                    if (zone == "crypte")
                    {
                        existant.cadrageDonjon = true;
                        existant.distanceMin = 6f;
                        existant.distanceMax = 14.5f;
                        existant.distanceMinCollisionCamera = 4.2f;
                        return "CameraRig déjà présent (cadrage donjon Crypte)";
                    }
                    return "CameraRig déjà présent";
                }
                if (!cam.gameObject.name.StartsWith("Caméra validation"))
                    continue;
                var rig = cam.gameObject.AddComponent<CameraRig>();
                rig.presetInitial = 1; // basse MMORPG (décision Dave)
                if (zone == "crypte")
                {
                    rig.cadrageDonjon = true;
                    rig.distanceMin = 6f;
                    rig.distanceMax = 14.5f;
                    rig.distanceMinCollisionCamera = 4.2f;
                    return "CameraRig cadrage donjon sur la caméra Crypte";
                }
                return "CameraRig basse sur la caméra Monde";
            }
            return "caméra Monde introuvable (défaut nommé)";
        }

        static void PoserSystemes(GameObject go, string zone,
            Dictionary<string, Transform> ancrages, bool modeComplet)
        {
            var assembleur1 = go.AddComponent<AssembleurT1>();
            assembleur1.InteractionDonneurDistance = false; // E = proximité
            go.AddComponent<AssembleurT2>()
              .InteractionDonneurDistance = false;

            var bootstrap1 = go.AddComponent<BootstrapT1Combat>();
            bootstrap1.NiveauDepart = 11;
            bootstrap1.ClasseDepart = "ecuyer";
            bootstrap1.PoserPnj = false;      // donneurs : DirecteurQuetesT2
            bootstrap1.PoserMonstres = false; // packs : DirecteurCombatT2

            var bootstrap2 = go.AddComponent<BootstrapT2Combat>();
            bootstrap2.NiveauDepart = 11;
            bootstrap2.PoserPnj = false;
            bootstrap2.PoserForet = false;
            bootstrap2.PoserFalaises = false;
            bootstrap2.PoserCrypte = false;

            go.AddComponent<DirecteurCombatT2>().zoneId = zone;
            go.AddComponent<DirecteurQuetesT2>().zoneId = zone;

            var audio = go.AddComponent<DirecteurAudioT2>();
            audio.zoneDepart = zone switch
            {
                "falaises" => ZoneT2.Falaises,
                "crypte" => ZoneT2.Crypte,
                _ => ZoneT2.Foret,
            };
            audio.ancresRiviere = Ancres(ancrages,
                "poi_riviere", "poi_pont", "poi_cascade", "poi_gue");
            audio.ancresFeu = Ancres(ancrages,
                "poi_feu_camp", "poi_braseros_seuil");
            audio.ancresVentFalaises = Ancres(ancrages,
                "poi_sommet", "poi_pont_corniche", "poi_pont_nord");

            var pont = go.AddComponent<PontEvenementsT2>();
            pont.zoneId = zone;
            pont.modeComplet = modeComplet;
            pont.spawnDefaut = SpawnDefaut(zone);
            pont.directeurAudioT2 = audio;

            PoserPhysique(go, zone, ancrages, audio);
        }

        static Transform[] Ancres(Dictionary<string, Transform> d,
                                  params string[] noms)
        {
            var liste = new List<Transform>();
            foreach (string nom in noms)
            {
                var t = Ancrage(d, nom);
                if (t != null) liste.Add(t);
            }
            return liste.ToArray();
        }

        // ---- Physique de zone (volumes invisibles sur visuels Monde) ----
        static void PoserPhysique(GameObject go, string zone,
            Dictionary<string, Transform> ancrages, DirecteurAudioT2 audio)
        {
            if (zone == "foret")
            {
                // Segments rivière : source physique unique. Les zones
                // Monde (eau profonde + gué) sont désactivées pour ne
                // pas doubler courant/nage ; la vanne est rebranchée
                // par le pont (coupure des segments + lit boue).
                DesactiverZoneMonde("Zone rivière");
                DesactiverZoneMonde("Zone gué");
                var vanne = Object.FindFirstObjectByType<VanneRiviereT2>();
                if (vanne != null) vanne.zoneEau = null;
                var riviere = go.AddComponent<RiviereForetT2>();
                riviere.segments = new[]
                {
                    Segment("nord_cascade", TypeSegmentRiviereT2.CourantFort,
                            34f, 30f, 14f, 24f),
                    Segment("centre_pont", TypeSegmentRiviereT2.Calme,
                            33f, 6f, 13f, 26f),
                    Segment("gue", TypeSegmentRiviereT2.Gue,
                            30.5f, -14f, 12f, 8f),
                    Segment("sud_rapides", TypeSegmentRiviereT2.Rapides,
                            31f, -30f, 13f, 24f),
                };
                riviere.segmentGele = 3; // gate glace au sud du pont
                // pontGlace : art de scène absent (défaut nommé) ; le
                // gel coupe le segment sud, traversée sur le lit.
                var meteo = go.AddComponent<MeteoT2>();
                meteo.directeurAudio = audio;
            }
            else if (zone == "falaises")
            {
                // Couloir de vent à rafales : source unique, la zone
                // vent constante du Monde est désactivée.
                DesactiverZoneMonde("Zone vent de corniche");
                var falaises = go.AddComponent<FalaisesT2>();
                falaises.couloirs = new[]
                {
                    new CouloirVentT2
                    {
                        Nom = "corniche_sommet",
                        Centre = new Vector3(44f, 9f, 12f),
                        Taille = new Vector3(34f, 12f, 52f),
                        Direction = new Vector3(-1f, 0f, 0.35f),
                        ForceBase = 1.6f,
                        PeriodeRafale = 7f,
                    },
                };
                falaises.rochersEboulis = RochersEboulis();
                falaises.impulsionEboulis = new Vector3(-1.5f, 0f, 0.5f);
                audio.falaises = falaises;
                var meteo = go.AddComponent<MeteoT2>();
                meteo.directeurAudio = audio;
                meteo.falaises = falaises;
                var source = Ancrage(ancrages, "poi_source_brume");
                if (source != null)
                {
                    var brumeGo = new GameObject("Brume source nord-est (physique)");
                    brumeGo.transform.SetParent(go.transform, false);
                    brumeGo.transform.position =
                        source.position + Vector3.up * 2f;
                    var brume = brumeGo.AddComponent<ZoneBrumeT2>();
                    brume.taille = new Vector3(18f, 7f, 18f);
                    brume.densite = 0.7f;
                    brume.visuelsBrume = ObjetsNomme("Brume au sol");
                }
            }
            else if (zone == "crypte")
            {
                var coeur = Ancrage(ancrages, "poi_coeur_brume");
                if (coeur != null)
                {
                    var brumeGo = new GameObject("Brume salle du cœur (physique)");
                    brumeGo.transform.SetParent(go.transform, false);
                    brumeGo.transform.position =
                        coeur.position + Vector3.up * 2f;
                    var brume = brumeGo.AddComponent<ZoneBrumeT2>();
                    brume.taille = new Vector3(26f, 5f, 26f);
                    brume.densite = 0.8f;
                    brume.visuelsBrume = ObjetsNomme("Anneau de brume");
                }
                var seuil = Ancrage(ancrages, "poi_braseros_seuil");
                if (seuil != null)
                {
                    var braisesGo = new GameObject("Braises seuil arène (physique)");
                    braisesGo.transform.SetParent(go.transform, false);
                    braisesGo.transform.position =
                        seuil.position + Vector3.up * 0.6f;
                    var braises = braisesGo.AddComponent<BraisesCrypteT2>();
                    braises.taille = new Vector3(7f, 1.4f, 3f);
                    braises.ancreSon = seuil;
                }
                // Toiles aux alcôves/seuil : volumes physiques, visuels
                // entières/déchirées absents (art à produire, nommé).
                foreach (string nom in new[]
                         { "monstres_slime_cristal_seuil",
                           "monstres_slime_cristal_alcove_ouest",
                           "monstres_slime_cristal_alcove_est" })
                {
                    var a = Ancrage(ancrages, nom);
                    if (a == null) continue;
                    var toileGo = new GameObject("Toile crypte (physique) " + nom);
                    toileGo.transform.SetParent(go.transform, false);
                    toileGo.transform.position =
                        a.position + new Vector3(0f, 1f, -3f);
                    var col = toileGo.AddComponent<BoxCollider>();
                    col.isTrigger = true;
                    col.size = new Vector3(5f, 2.2f, 1.2f);
                    toileGo.AddComponent<ToileCrypteT2>();
                }
            }
        }

        static SegmentRiviereT2 Segment(string nom, TypeSegmentRiviereT2 type,
            float x, float z, float largeur, float longueur) =>
            new SegmentRiviereT2
            {
                Nom = nom, Type = type,
                Centre = new Vector3(x, -0.4f, z),
                Taille = new Vector3(largeur,
                    type == TypeSegmentRiviereT2.Gue ? 0.8f : 2.4f,
                    longueur),
                NiveauEau = 0.32f,
                DirectionCourant = new Vector3(0f, 0f, -1f),
                ForceCourant = 0f, // défauts du lot Physique par type
            };

        static void DesactiverZoneMonde(string prefixeNom)
        {
            foreach (var zone in Object.FindObjectsByType<ZoneSurface>(
                         FindObjectsSortMode.None))
                if (zone.gameObject.name.StartsWith(prefixeNom))
                    zone.gameObject.SetActive(false);
        }

        static GameObject[] ObjetsNomme(string prefixeNom)
        {
            var liste = new List<GameObject>();
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
                if (go.name.StartsWith(prefixeNom)) liste.Add(go);
            return liste.ToArray();
        }

        static Rigidbody[] RochersEboulis()
        {
            var liste = new List<Rigidbody>();
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                if (liste.Count >= 3) break;
                if (!go.name.StartsWith("Rocher mousse PolyHaven")) continue;
                var p = go.transform.position;
                if (p.x < 14f || p.x > 32f) continue; // bord de gorge
                CatalogueObjetsPhysiquesT2.AppliquerPreset(go,
                    TypeObjetT2.RocherEboulis);
                var rb = go.GetComponent<Rigidbody>();
                if (rb != null) liste.Add(rb);
            }
            return liste.ToArray();
        }

        // ---- Presets objets + étiquettes de surface sur le Monde ----
        static string PresetsEtSurfaces(string zone)
        {
            int presets = 0, surfaces = 0;
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                string nom = go.name;
                if (nom.StartsWith("Tonneau"))
                { CatalogueObjetsPhysiquesT1.AppliquerPreset(go,
                      TypeObjetT1.TonneauVide); presets++; }
                else if (nom.StartsWith("Caisse"))
                { CatalogueObjetsPhysiquesT1.AppliquerPreset(go,
                      TypeObjetT1.CaisseBois); presets++; }
                else if (nom.StartsWith("Couvercle sarcophage"))
                { CatalogueObjetsPhysiquesT2.AppliquerPreset(go,
                      TypeObjetT2.CouvercleSarcophage); presets++; }
                else if (nom.StartsWith("Cristal de brume"))
                { CatalogueObjetsPhysiquesT2.AppliquerPreset(go,
                      TypeObjetT2.CristalCrypte); presets++; }

                SurfaceT2? surface = null;
                if (nom.StartsWith("Tablier pont"))
                    surface = SurfaceT2.BoisPontCorde;
                else if (nom.StartsWith("Chemin") ||
                         nom.StartsWith("Sentier") ||
                         nom.StartsWith("Montée"))
                    surface = SurfaceT2.TerreSentier;
                else if (nom.StartsWith("Sol Crypte") ||
                         nom.StartsWith("Allée centrale") ||
                         nom.StartsWith("Arène salle") ||
                         nom.StartsWith("Sol aile"))
                    surface = SurfaceT2.DalleCrypte;
                else if (nom.StartsWith("Arène de pierre"))
                    surface = SurfaceT2.PierreFalaise;
                if (surface.HasValue && go.GetComponent<Collider>() != null)
                {
                    var etiquette = go.GetComponent<EtiquetteSurfaceT2>() ??
                                    go.AddComponent<EtiquetteSurfaceT2>();
                    etiquette.surface = surface.Value;
                    etiquette.Appliquer();
                    surfaces++;
                }
            }
            foreach (var terrain in Object.FindObjectsByType<Terrain>(
                         FindObjectsSortMode.None))
            {
                var etiquette = terrain.gameObject
                    .GetComponent<EtiquetteSurfaceT2>() ??
                    terrain.gameObject.AddComponent<EtiquetteSurfaceT2>();
                etiquette.surface = SurfaceT2.HerbeForet;
                etiquette.Appliquer();
                surfaces++;
            }
            return presets + " presets objets, " + surfaces +
                   " étiquettes de surface";
        }

        // ---- Objets de quête (props existants, E, visibilité directeur) ----
        static void PoserObjetsQuete(Transform parent, string zone,
            Dictionary<string, Transform> ancrages)
        {
            var groupe = new GameObject("Objets de quête T2 (E)");
            groupe.transform.SetParent(parent, false);
            Transform g = groupe.transform;
            if (zone == "foret")
            {
                Objet(g, ancrages, "poi_fossile_grotte", 0f, 0f,
                      "secret_chute", "fossile", "Fossile ancien", true,
                      FbxRocher);
                Objet(g, ancrages, "poi_fragment_carte", 0f, 0f,
                      "inscriptions_biblio", "fragment_carte",
                      "Fragment de carte", false, FbxCaisse);
                // Cuir du marchand (stock x4 + répétable x5, respawn
                // au rechargement de scène + butin araignée garanti).
                Objet(g, ancrages, "poi_pont", -5f, -3f,
                      "stock_marchand", "cuir", "Cuir", false, FbxCaisse);
                Objet(g, ancrages, "poi_gue", -4f, 2f,
                      "stock_marchand", "cuir", "Cuir", false, FbxCaisse);
                Objet(g, ancrages, "poi_camp_ruine", -3f, 3f,
                      "stock_marchand", "cuir", "Cuir", false, FbxCaisse);
                Objet(g, ancrages, "monstres_loups_ouest", 3f, -3f,
                      "stock_marchand", "cuir", "Cuir", false, FbxCaisse);
                Objet(g, ancrages, "monstres_dryades_centre", -3f, 3f,
                      "planches_charpentier", "outil",
                      "Outil de scierie", false, FbxCaisse);
                Objet(g, ancrages, "monstres_dryades_sud_ouest", 3f, 0f,
                      "planches_charpentier", "outil",
                      "Outil de scierie", false, FbxCaisse);
            }
            else if (zone == "falaises")
            {
                Objet(g, ancrages, "poi_cle_brume", 0f, 0f,
                      "cle_brume", "cle_brume", "Clé de brume", true,
                      FbxRocher);
                // Découvertes (queteId vide = toujours visibles).
                foreach (string nom in new[]
                         { "poi_herbe_brume_1", "poi_herbe_brume_2",
                           "poi_herbe_brume_3" })
                    Objet(g, ancrages, nom, 0f, 0f, "", "herbe_brume",
                          "Herbe de brume", false, FbxRocher);
                Objet(g, ancrages, "poi_cristal_azur", 0f, 0f, "",
                      "cristal_azur", "Cristal azur", false, FbxRocher);
                Objet(g, ancrages, "poi_fragment_carte", 0f, 0f, "",
                      "fragment_carte", "Fragment de carte", false,
                      FbxCaisse);
                Objet(g, ancrages, "poi_cuir_ombre", 0f, 0f, "", "cuir",
                      "Cuir d'ombre", false, FbxCaisse);
            }
            else if (zone == "crypte")
            {
                Objet(g, ancrages, "poi_coeur_brume", 0f, 0f,
                      "veilleur_brume", "coeur_brume", "Cœur de brume",
                      true, FbxRocher);
                Objet(g, ancrages, "poi_cristal_royal", 0f, 0f, "",
                      "cristal_royal", "Cristal royal", false, FbxRocher);
                Objet(g, ancrages, "poi_cristal_azur_ouest", 0f, 0f, "",
                      "cristal_azur", "Cristal azur", false, FbxRocher);
                Objet(g, ancrages, "poi_cristal_azur_est", 0f, 0f, "",
                      "cristal_azur", "Cristal azur", false, FbxRocher);
                Objet(g, ancrages, "poi_cristal_ancien", 0f, 0f, "",
                      "cristal_ancien", "Cristal ancien", false, FbxRocher);
            }
        }

        static void Objet(Transform parent,
            Dictionary<string, Transform> ancrages, string ancrage,
            float dx, float dz, string queteId, string cible,
            string libelle, bool objetHistoire, string fbx)
        {
            if (Ancrage(ancrages, ancrage) == null)
            {
                Debug.LogError("[T2/Intégration] Ancrage objet absent : " +
                               ancrage);
                return;
            }
            var go = OutilsPoseT1.ModeleExistant(parent,
                libelle + " (prop existant)", fbx,
                Pos(ancrages, ancrage, dx, dz),
                fbx == FbxRocher ? 0.7f : 0.55f, 30f, null);
            if (go == null) return;
            var point = go.AddComponent<PointInteractionT1>();
            point.queteId = queteId;
            point.cibleId = cible;
            point.libelle = libelle;
            point.objetQuete = objetHistoire;
            if (!string.IsNullOrEmpty(queteId)) go.SetActive(false);
        }

        // ---- Interactables E sur supports Monde existants ----
        static void PoserInteractables(Transform parent, string zone,
            Dictionary<string, Transform> ancrages)
        {
            var groupe = new GameObject("Interactables T2 (E)");
            groupe.transform.SetParent(parent, false);
            Transform g = groupe.transform;
            if (zone == "foret")
            {
                Interactable(g, ancrages, "poi_vanne", 0f, 0f,
                    ModeInteractionT2.Vanne, "", "Tourner la vanne");
                Interactable(g, ancrages, "portail_crypte", 0f, -2f,
                    ModeInteractionT2.PorteCrypte, "",
                    "Ouvrir avec la clé de brume");
                Interactable(g, ancrages, "portail_elementaire", -2f, 0f,
                    ModeInteractionT2.GateElementaire, "element_env_glace",
                    "Geler la rivière (rosée)");
            }
            else if (zone == "falaises")
            {
                // 4 stèles élémentaires au pied du sommet (q08).
                string[] accordages = { "braise", "rosee", "brume", "pierre" };
                string[] noms = { "Braise", "Rosée", "Brume", "Pierre" };
                for (int i = 0; i < 4; i++)
                    Interactable(g, ancrages, "poi_steles_elements",
                        (i - 1.5f) * 2.2f, 1.5f,
                        ModeInteractionT2.SteleAccordage, accordages[i],
                        "Stèle " + noms[i]);
            }
        }

        static void Interactable(Transform parent,
            Dictionary<string, Transform> ancrages, string ancrage,
            float dx, float dz, ModeInteractionT2 mode, string parametre,
            string libelle)
        {
            if (Ancrage(ancrages, ancrage) == null)
            {
                Debug.LogError("[T2/Intégration] Ancrage interactable " +
                               "absent : " + ancrage);
                return;
            }
            var go = new GameObject("Interactable " + libelle);
            go.transform.SetParent(parent, false);
            go.transform.position = Pos(ancrages, ancrage, dx, dz);
            var point = go.AddComponent<PointInteractionT2>();
            point.mode = mode;
            point.parametre = parametre;
            point.libelle = libelle;
        }

        static void PoserPoolButin(Transform parent)
        {
            var groupe = new GameObject("Pool butin physique T2");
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
    }
}
