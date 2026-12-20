// Aubelia Online — T3 Intégration, pose éditeur (2026-12-15, local).
// Pose les systèmes des 4 lots T3 (+ T1/T2) dans une scène-tranche
// déjà construite par le lot Monde T3, et les racines additives
// Crypte (ouverture tranche:T3) et ville (continuité sauvegarde) :
// AssembleurT1+T2+T3, Bootstrap combat T1 (joueur seul) + T2/T3
// (extensions seules, packs/donneurs par les directeurs aux
// ancrages Monde), pont, DirecteurAudioT3 (ancres torches/forge/
// lave), physique posée sur les supports Monde existants (portes
// boss-gate sur les battants, wagonnets sur leurs rails, plateformes
// d'ascenseur, éboulis d'étaiement, zones brume/glace/lave par
// tranche, filons/cristaux récoltables, presets et surfaces),
// interactables E (leviers, tablette, ascenseurs, coffres,
// wagonnet, éboulis), pool de butin, CameraRig basse.
// Aucun design/son par code : supports texturés et modèles
// PolyHaven CC0 existants seulement, sons réels du directeur.
// Idempotent : racine d'intégration remplacée à chaque pose, le
// builder Monde recrée sa racine avant (placements hors racines
// intacts).
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Gameplay.T2Quetes;
using Aubelia.PortComplet.Gameplay.T3Combat;
using Aubelia.PortComplet.Gameplay.T3Quetes;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.Monde.T3;
using Aubelia.PortComplet.Monde.T3.Editor;
using Aubelia.PortComplet.PhysiqueAudio.T1;
using Aubelia.PortComplet.PhysiqueAudio.T3;

namespace Aubelia.PortComplet.IntegrationT3.Editor
{
    public static class PoseSystemesT3
    {
        public const string NomRacine =
            "T3 — Intégration (systèmes, pont, physique, audio)";
        public const string NomRacineCrypte =
            "T3 — Intégration Crypte (porte des Mines additive)";
        public const string NomRacineVille =
            "T3 — Intégration ville (continuité Mines additive)";
        const string FbxCaisse =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
            "wooden_crate_01/wooden_crate_01_2k.fbx";
        const string FbxRocher =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
            "rock_07/rock_07_2k.fbx";
        const string FbxTonneau =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
            "wine_barrel_01/wine_barrel_01_2k.fbx";

        static Dictionary<string, Transform> AncragesMines()
        {
            var d = new Dictionary<string, Transform>();
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (a.ZoneId == "mines") d[a.Nom] = a.transform;
            return d;
        }

        static Transform Ancrage(Dictionary<string, Transform> d,
                                 string nom) =>
            d.TryGetValue(nom, out var t) ? t : null;

        /// <summary>Étage d'un objet Monde : ancêtre « Étage N — … ».</summary>
        static int EtageDe(Transform t)
        {
            for (var c = t; c != null; c = c.parent)
            {
                if (!c.name.StartsWith("Étage ")) continue;
                string reste = c.name.Substring(6);
                int espace = reste.IndexOf(' ');
                if (espace > 0
                    && int.TryParse(reste.Substring(0, espace), out int n))
                    return n;
            }
            return 0;
        }

        /// <summary>Scène-tranche Mines après le builder Monde T3.</summary>
        public static string PoserTranche(int trancheIndex)
        {
            var ancrages = AncragesMines();
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacine);
            Transform parent = racine.transform;
            var bilan = new List<string>();
            int premier = DonneesMinesT3.Tranches[trancheIndex].Debut;

            // Alias spawn_joueur : BootstrapT1Combat y pose le joueur
            // (sinon repli coordonnées ville, hors des Mines).
            string spawnDefaut = premier == 1
                ? "spawn_etage_1" : "spawn_haut_e" + premier;
            var spawn = Ancrage(ancrages, spawnDefaut);
            if (spawn != null)
            {
                var alias = new GameObject("spawn_joueur");
                alias.transform.SetParent(parent, false);
                alias.transform.position = spawn.position;
                alias.transform.rotation = spawn.rotation;
                var marqueur = alias.AddComponent<PointAncrageMonde>();
                marqueur.ZoneId = "mines";
                marqueur.Nom = "spawn_joueur";
                marqueur.Type = TypeAncrage.SpawnJoueur;
                marqueur.Note = "Alias intégration T3 = " + spawnDefaut
                                + " (BootstrapT1Combat).";
            }

            bilan.Add(PoserCamera());
            bilan.Add(PoserPhysique(parent, trancheIndex, ancrages));
            bilan.Add(PresetsEtSurfaces());
            PoserInteractables(parent, trancheIndex, ancrages);
            bilan.Add(PoserCorpsPnj(parent, trancheIndex, ancrages));
            PoserPoolButin(parent);
            bilan.Add("interactables E + pool butin x8");

            var systemes = new GameObject(
                "T3 — Systèmes (quêtes, combat, pont, audio)");
            systemes.transform.SetParent(parent, false);
            PoserSystemes(systemes, trancheIndex, ancrages);
            bilan.Add("AssembleurT1+T2+T3, BootstrapT1+T2+T3, " +
                      "directeurs, pont, DirecteurAudioT3");
            return string.Join(", ", bilan.ToArray());
        }

        /// <summary>Crypte T2 : racine additive seulement, rien du
        /// T2 n'est remplacé (PontT2 garde la main, PontT3 ouvre
        /// le gate tranche:T3 et charge les Mines).</summary>
        public static string PoserCrypte()
        {
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacineCrypte);
            var systemes = new GameObject(
                "T3 — Systèmes Crypte (journal/carte/forge, pont)");
            systemes.transform.SetParent(racine.transform, false);
            systemes.AddComponent<AssembleurT3>()
                    .InteractionDonneurDistance = false;
            var pont = systemes.AddComponent<PontEvenementsT3>();
            pont.mode = ModePontT3.Crypte;
            return "AssembleurT3 + pont Crypte additifs (gate tranche:T3)";
        }

        /// <summary>Ville T1 : continuité de sauvegarde seulement,
        /// aucune interface T3 imposée avant la descente.</summary>
        public static string PoserVille()
        {
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacineVille);
            var systemes = new GameObject(
                "T3 — Systèmes ville (continuité Mines)");
            systemes.transform.SetParent(racine.transform, false);
            var pont = systemes.AddComponent<PontEvenementsT3>();
            pont.mode = ModePontT3.Ville;
            return "pont ville additif (redirection sauvegarde Mines)";
        }

        static string PoserCamera()
        {
            foreach (var cam in Object.FindObjectsByType<Camera>(
                         FindObjectsSortMode.None))
            {
                if (cam.GetComponent<CameraRig>() != null)
                    return "CameraRig déjà présent";
                if (!cam.gameObject.name.StartsWith("Caméra validation"))
                    continue;
                var rig = cam.gameObject.AddComponent<CameraRig>();
                rig.presetInitial = 1; // basse MMORPG (décision Dave)
                return "CameraRig basse sur la caméra Monde";
            }
            return "caméra Monde introuvable (défaut nommé)";
        }

        static void PoserSystemes(GameObject go, int trancheIndex,
            Dictionary<string, Transform> ancrages)
        {
            int premier = DonneesMinesT3.Tranches[trancheIndex].Debut;
            var assembleur1 = go.AddComponent<AssembleurT1>();
            assembleur1.InteractionDonneurDistance = false; // E = proximité
            go.AddComponent<AssembleurT2>()
              .InteractionDonneurDistance = false;
            go.AddComponent<AssembleurT3>()
              .InteractionDonneurDistance = false;

            var bootstrap1 = go.AddComponent<BootstrapT1Combat>();
            bootstrap1.NiveauDepart = 20;
            bootstrap1.ClasseDepart = "runiste";
            bootstrap1.PoserPnj = false;      // donneurs : directeur T3
            bootstrap1.PoserMonstres = false; // packs : directeur T3

            var bootstrap2 = go.AddComponent<BootstrapT2Combat>();
            bootstrap2.NiveauDepart = 20;
            bootstrap2.PoserPnj = false;
            bootstrap2.PoserForet = false;
            bootstrap2.PoserFalaises = false;
            bootstrap2.PoserCrypte = false;

            var bootstrap3 = go.AddComponent<BootstrapT3Combat>();
            bootstrap3.NiveauDepart = 20;
            bootstrap3.ClasseBaseDepart = "runiste";
            bootstrap3.Etage = premier;
            bootstrap3.PoserMonstres = false; // ancres Monde : directeur

            go.AddComponent<DirecteurCombatT3>().trancheIndex = trancheIndex;
            go.AddComponent<DirecteurQuetesT3>().trancheIndex = trancheIndex;

            var audio = go.AddComponent<DirecteurAudioT3>();
            audio.etageDepart = premier;
            audio.ancresTorches = AncresNommees("Brasero de mine", 24);
            audio.ancresForge = AncresNommees("Feu du palier sûr", 4);
            audio.ancresLave = AncresNommees("Nappe de lave", 8);

            var pont = go.AddComponent<PontEvenementsT3>();
            pont.mode = ModePontT3.Mines;
            pont.trancheIndex = trancheIndex;
            pont.directeurAudioT3 = audio;
        }

        static Transform[] AncresNommees(string prefixe, int max)
        {
            var liste = new List<Transform>();
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                if (liste.Count >= max) break;
                if (go.name.StartsWith(prefixe)) liste.Add(go.transform);
            }
            return liste.ToArray();
        }

        // ---- Physique posée sur les supports Monde existants ----
        static string PoserPhysique(Transform parent, int trancheIndex,
            Dictionary<string, Transform> ancrages)
        {
            int portes = PoserPortesBossGate();
            int wagons = PoserWagonnets(parent);
            int ascenseurs = PoserAscenseurs(parent, ancrages);
            int filons = PoserFilons(parent, trancheIndex);
            int zones = PoserZonesElementaires(parent, trancheIndex);
            int eboulis = PoserEboulis(parent, trancheIndex);
            // Ascenseurs : voyage par E seulement, jamais en marchant
            // dans le trigger (boucle de téléportation sinon).
            foreach (var t in Object.FindObjectsByType<TransitionEtageT3>(
                         FindObjectsSortMode.None))
                if (t.gate == "palier:mines")
                {
                    var col = t.GetComponent<BoxCollider>();
                    if (col != null) col.enabled = false;
                }
            return portes + " porte(s) boss-gate, " + wagons
                   + " wagonnet(s) sur rails, " + ascenseurs
                   + " ascenseur(s) physique(s), " + filons
                   + " filon(s) récoltable(s), " + zones
                   + " zone(s) élémentaire(s), " + eboulis + " éboulis";
        }

        static int PoserPortesBossGate()
        {
            int posees = 0;
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                // Battant Monde : « Battant de porte (pierre, gate
                // boss:mines_X) », porte pleine des descentes x10.
                if (!go.name.StartsWith("Battant de porte")) continue;
                int etage = EtageDe(go.transform);
                if (etage % 10 != 0 || etage == 0) continue;
                var porte = go.GetComponent<PorteBossGateT3>();
                if (porte == null) porte = go.AddComponent<PorteBossGateT3>();
                porte.etageBoss = etage;
                porte.battant = go.transform;
                porte.deplacementOuvert = new Vector3(0f, 3.4f, 0f);
                porte.dureeOuverture = 3.5f;
                var col = go.GetComponent<Collider>();
                porte.collidersFermes = col != null
                    ? new[] { col } : new Collider[0];
                CatalogueObjetsPhysiquesT3.AppliquerPreset(go,
                    TypeObjetT3.GrilleBossGate);
                posees++;
            }
            return posees;
        }

        static int PoserWagonnets(Transform parent)
        {
            int poses = 0;
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                if (!go.name.StartsWith("Wagonnet de mine")) continue;
                int etage = EtageDe(go.transform);
                CatalogueObjetsPhysiquesT3.AppliquerPreset(go,
                    TypeObjetT3.WagonnetCharge);
                var rb = go.GetComponent<Rigidbody>();
                if (rb == null) rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = false;
                // Voie = axe du wagonnet Monde (rails du couloir 0),
                // points aux extrémités du tronçon posé. Sol plat :
                // poussée E + frein long, pente = art futur nommé.
                Vector3 avant = go.transform.forward;
                avant.y = 0f;
                avant.Normalize();
                var groupe = new GameObject(
                    "Voie wagonnet étage " + etage);
                groupe.transform.SetParent(parent, false);
                var points = new Transform[2];
                for (int i = 0; i < 2; i++)
                {
                    var point = new GameObject(
                        "Point voie " + (i == 0 ? "A" : "B")
                        + " étage " + etage);
                    point.transform.SetParent(groupe.transform, false);
                    point.transform.position = go.transform.position
                        + avant * (i == 0 ? -9f : 9f)
                        + Vector3.down * 0.45f;
                    points[i] = point.transform;
                }
                var wagon = go.GetComponent<WagonnetRailsT3>();
                if (wagon == null) wagon = go.AddComponent<WagonnetRailsT3>();
                wagon.pointsVoie = points;
                wagon.voieEnBoucle = false;
                wagon.freinSerre = true;
                poses++;
            }
            return poses;
        }

        static int PoserAscenseurs(Transform parent,
            Dictionary<string, Transform> ancrages)
        {
            int poses = 0;
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                if (!go.name.StartsWith("Plateforme d'ascenseur"))
                    continue;
                int etage = EtageDe(go.transform);
                if (etage == 0) continue;
                CatalogueObjetsPhysiquesT3.AppliquerPreset(go,
                    TypeObjetT3.ChainePalan);
                var rb = go.GetComponent<Rigidbody>();
                if (rb == null) rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                var groupe = new GameObject(
                    "Course ascenseur étage " + etage);
                groupe.transform.SetParent(parent, false);
                var bas = new GameObject("Point bas ascenseur " + etage);
                bas.transform.SetParent(groupe.transform, false);
                bas.transform.position = go.transform.position;
                var haut = new GameObject("Point haut ascenseur " + etage);
                haut.transform.SetParent(groupe.transform, false);
                haut.transform.position = go.transform.position
                                          + Vector3.up * 3.4f;
                var ascenseur = go.GetComponent<AscenseurPhysiqueMinesT3>();
                if (ascenseur == null) ascenseur = go.AddComponent<AscenseurPhysiqueMinesT3>();
                ascenseur.pointBas = bas.transform;
                ascenseur.pointHaut = haut.transform;
                ascenseur.etageBas = etage;
                ascenseur.etageHaut = etage + 1;
                poses++;
            }
            return poses;
        }

        /// <summary>Matériau de récolte aligné quête (couture Monde/
        /// Physique/Quêtes : les paliers visuels Monde et les sources
        /// forge ne donnent pas toujours l'id collecté par la chaîne
        /// à l'étage où elle le demande).</summary>
        public static string MateriauRecolte(int etage, bool cristal)
        {
            int tranche = DonneesMinesT3.TrancheIndexPourEtage(etage);
            int position = DonneesMinesT3.PositionDansTranche(etage);
            if (cristal)
            {
                if (tranche == 0) return "eclat_cristal";
                if (tranche == 1) return "cristal_brume";
                if (tranche == 2) return "cristal_azur";
                if (tranche == 3) return "cristal_astral";
                return etage >= 49 ? "coeur_etoile" : "cristal_astral";
            }
            switch (tranche)
            {
                case 0:
                    return position <= 5 ? "minerai_fer"
                         : position <= 7 ? "minerai_acier_noir"
                         : position <= 9 ? "minerai_argent_lunaire"
                         : "minerai_orichalque";
                case 1:
                    return position <= 7 ? "minerai_acier_noir"
                         : "minerai_argent_lunaire";
                case 2:
                    return position <= 7 ? "minerai_argent_lunaire"
                         : "minerai_adamantite";
                case 3:
                    return position <= 5 ? "minerai_adamantite"
                         : "coeur_montagne";
                default:
                    return "coeur_montagne";
            }
        }

        static int PoserFilons(Transform parent, int trancheIndex)
        {
            // Éclat physique éjecté : caisse existante en prefab de
            // scène (inactif), il roule/glisse pour de vrai.
            var prefab = OutilsPoseT1.ModeleExistant(parent,
                "Éclat de récolte (caisse existante, prefab scène)",
                FbxCaisse, new Vector3(0f, -60f, 0f), 0.35f, 20f, null);
            if (prefab != null)
            {
                prefab.AddComponent<Rigidbody>();
                prefab.SetActive(false);
            }
            int poses = 0;
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                bool filon = go.name.StartsWith("Filon ");
                bool cristal = go.name.StartsWith("Cristal ");
                if (!filon && !cristal) continue;
                int etage = EtageDe(go.transform);
                if (etage == 0) continue;
                string materiau = MateriauRecolte(etage, cristal);
                // Nom unique = id du nœud de récolte (sauvegarde v3).
                go.name = "FilonRecolte_" + materiau + "_e" + etage
                          + "_" + poses;
                var recolte = go.GetComponent<RecolteFilonT3>();
                if (recolte == null) recolte = go.AddComponent<RecolteFilonT3>();
                recolte.type = cristal ? TypeFilonT3.Cristal
                                       : TypeFilonT3.Minerai;
                recolte.etage = etage;
                recolte.materiauForce = materiau;
                recolte.coupsPourEpuiser = 3; // = charges du nœud quête
                recolte.eclatsParCoup = 1;
                recolte.delaiRepousse = 180f;
                recolte.prefabEclat = prefab;
                recolte.visuelsPlein = new[] { go };
                recolte.visuelsEpuise = new GameObject[0];
                CatalogueObjetsPhysiquesT3.AppliquerPreset(go,
                    cristal ? TypeObjetT3.CristalRecoltable
                            : TypeObjetT3.BlocMinerai);
                var point = go.AddComponent<PointInteractionT3>();
                point.mode = ModeInteractionT3.Recolte;
                point.parametre = go.name;
                point.etage = etage;
                point.libelle = "Récolter (pioche)";
                point.afficherLibelle = false; // filons nombreux
                point.portee = 3.2f;
                poses++;
            }
            return poses;
        }

        static int PoserZonesElementaires(Transform parent,
                                          int trancheIndex)
        {
            // Élément physique dominant par tranche (lot Physique) :
            // brume 11-20, glace 21-30, lave 31-50. Volumes posés en
            // bord de salle (jamais au centre de combat, jamais un
            // chemin bloqué sans croûte franchissable).
            var mat = PaletteMinesT3.CreerMateriaux(trancheIndex);
            var zones = new List<ZoneMinesT3>();
            int etageRef = DonneesMinesT3.Tranches[trancheIndex].Debut;
            if (trancheIndex == 1)
            {
                foreach (int etage in new[] { 18, 19 })
                {
                    var e = DonneesMinesT3.GenererEtage(etage);
                    var salle = e.Salles[2 % e.Salles.Length];
                    zones.Add(new ZoneMinesT3
                    {
                        Nom = "brume_e" + etage,
                        Type = TypeZoneMinesT3.Brume,
                        Centre = CentreEtage(etage, salle.X, salle.Z)
                                 + Vector3.up * 2f,
                        Taille = new Vector3(16f, 5f, 16f),
                        DensiteBrume = 0.7f,
                    });
                }
            }
            else if (trancheIndex == 2)
            {
                foreach (int etage in new[] { 24, 28 })
                {
                    var e = DonneesMinesT3.GenererEtage(etage);
                    var salle = e.Salles[1 % e.Salles.Length];
                    var racineEtage = RacineEtage(etage);
                    if (racineEtage != null)
                    {
                        var glace = OutilsPoseT1.Disque(racineEtage,
                            "Glace souterraine étage " + etage
                            + " (support ardoise pâle)",
                            new Vector2(salle.X + salle.R * 0.35f,
                                        salle.Z),
                            salle.R * 0.55f, mat.Ardoise, 3.4f, 0.06f,
                            (x, z) => 0f);
                        // Collider d'abord : EtiquetteSurfaceT3 exige
                        // un Collider (RequireComponent), sinon
                        // AddComponent retourne null (crash tranche
                        // 21-30 prouvé en rebuild 2026-12-16).
                        var col = glace.AddComponent<BoxCollider>();
                        col.size = new Vector3(salle.R, 0.4f, salle.R);
                        var etiquette = glace.AddComponent<
                            EtiquetteSurfaceT3>();
                        etiquette.surface = SurfaceT3.GlaceSouterraine;
                        etiquette.Appliquer();
                        zones.Add(new ZoneMinesT3
                        {
                            Nom = "glace_e" + etage,
                            Type = TypeZoneMinesT3.Glace,
                            Centre = CentreEtage(etage, salle.X, salle.Z),
                            Taille = new Vector3(salle.R, 1f, salle.R),
                            Visuels = new[] { glace },
                        });
                    }
                }
            }
            else if (trancheIndex >= 3)
            {
                int[] etages = trancheIndex == 3
                    ? new[] { 36, 39 } : new[] { 46, 49 };
                foreach (int etage in etages)
                {
                    var e = DonneesMinesT3.GenererEtage(etage);
                    var salle = e.Salles[2 % e.Salles.Length];
                    var racineEtage = RacineEtage(etage);
                    if (racineEtage == null) continue;
                    float cx = salle.X + salle.R * 0.4f;
                    var nappe = OutilsPoseT1.Disque(racineEtage,
                        "Nappe de lave étage " + etage
                        + " (support braises existant)",
                        new Vector2(cx, salle.Z), salle.R * 0.5f,
                        mat.Braises, 2.2f, 0.05f, (x, z) => 0f);
                    // Croûte refroidie franchissable au milieu.
                    var croute = OutilsPoseT1.Disque(racineEtage,
                        "Croûte de lave refroidie étage " + etage,
                        new Vector2(cx, salle.Z), salle.R * 0.22f,
                        mat.Pierre, 3.4f, 0.09f, (x, z) => 0f);
                    var colCroute = croute.AddComponent<BoxCollider>();
                    colCroute.size = new Vector3(
                        salle.R * 0.44f, 0.4f, salle.R * 0.44f);
                    var etiquette = croute.AddComponent<
                        EtiquetteSurfaceT3>();
                    etiquette.surface = SurfaceT3.CrouteLaveRefroidie;
                    etiquette.Appliquer();
                    zones.Add(new ZoneMinesT3
                    {
                        Nom = "lave_e" + etage,
                        Type = TypeZoneMinesT3.Lave,
                        Centre = CentreEtage(etage, cx, salle.Z)
                                 + Vector3.up * 0.4f,
                        Taille = new Vector3(salle.R * 0.9f, 1.2f,
                                             salle.R * 0.9f),
                        Visuels = new[] { nappe },
                    });
                }
            }
            if (zones.Count == 0) return 0;
            var go = new GameObject("Zones élémentaires Mines T3");
            go.transform.SetParent(parent, false);
            var composant = go.AddComponent<ZonesElementairesMinesT3>();
            composant.etage = etageRef;
            composant.zones = zones.ToArray();
            return zones.Count;
        }

        static Transform RacineEtage(int etage)
        {
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
                if (go.name.StartsWith("Étage " + etage + " —"))
                    return go.transform;
            return null;
        }

        static Vector3 CentreEtage(int etage, float x, float z)
        {
            int position = DonneesMinesT3.PositionDansTranche(etage);
            return new Vector3(x,
                (position - 1) * DonneesMinesT3.PasVertical, z);
        }

        static int PoserEboulis(Transform parent, int trancheIndex)
        {
            // Un éboulis d'étaiement par tranche, à l'étage x6 :
            // rochers existants tenus en hauteur au bord d'une salle,
            // libérables par E sur la poutre (jamais sur le chemin
            // principal, cascade physique réelle).
            int etage = DonneesMinesT3.Tranches[trancheIndex].Debut + 5;
            var e = DonneesMinesT3.GenererEtage(etage);
            var salle = e.Salles[e.Salles.Length - 1];
            var groupe = new GameObject("Éboulis d'étaiement étage "
                                        + etage);
            groupe.transform.SetParent(parent, false);
            Vector3 centre = CentreEtage(etage,
                salle.X + salle.R * 0.55f, salle.Z);
            groupe.transform.position = centre;
            var rochers = new List<Rigidbody>();
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 1.05f;
                var rocher = OutilsPoseT1.ModeleExistant(groupe.transform,
                    "Rocher d'éboulis étage " + etage,
                    FbxRocher,
                    centre + new Vector3(Mathf.Cos(angle) * 1.8f,
                                         3.6f + (i % 3) * 0.7f,
                                         Mathf.Sin(angle) * 1.8f),
                    1.6f + (i % 3) * 0.4f, angle * Mathf.Rad2Deg, null);
                if (rocher == null) continue;
                CatalogueObjetsPhysiquesT3.AppliquerPreset(rocher,
                    TypeObjetT3.RocherEboulis);
                var rb = rocher.GetComponent<Rigidbody>();
                if (rb == null) rb = rocher.AddComponent<Rigidbody>();
                rb.isKinematic = true; // tenu par l'étaiement
                rochers.Add(rb);
            }
            var eboulis = groupe.AddComponent<EboulisMinesT3>();
            eboulis.rochers = rochers.ToArray();
            eboulis.declencherALEntree = false;
            eboulis.impulsionAval = new Vector3(-1.2f, 0f, 0.4f);
            return rochers.Count > 0 ? 1 : 0;
        }

        static string PresetsEtSurfaces()
        {
            int presets = 0, surfaces = 0;
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                string nom = go.name;
                if (nom.StartsWith("Tonneau"))
                {
                    CatalogueObjetsPhysiquesT3.AppliquerPreset(go,
                        TypeObjetT3.BarilMine);
                    presets++;
                }
                else if (nom.StartsWith("Caisse"))
                {
                    CatalogueObjetsPhysiquesT3.AppliquerPreset(go,
                        TypeObjetT3.CaisseMine);
                    presets++;
                }
                SurfaceT3? surface = null;
                if (nom.StartsWith("Rail de mine"))
                    surface = SurfaceT3.RailsMetal;
                else if (nom.StartsWith("Traverse de rail"))
                    surface = SurfaceT3.TraversesBois;
                else if (nom.StartsWith("Anneau d'arène boss"))
                    surface = SurfaceT3.DalleBossGate;
                else if (nom.StartsWith("Salle dallée")
                         || nom.StartsWith("Couloir large"))
                    surface = SurfaceT3.RocheGalerie;
                else if (nom.StartsWith("Sol étage"))
                    surface = SurfaceT3.GravierMine;
                if (surface.HasValue && go.GetComponent<Collider>() != null
                    && go.GetComponent<EtiquetteSurfaceT3>() == null)
                {
                    var etiquette = go.AddComponent<EtiquetteSurfaceT3>();
                    etiquette.surface = surface.Value;
                    etiquette.Appliquer();
                    surfaces++;
                }
            }
            return presets + " presets objets, " + surfaces
                   + " étiquettes de surface";
        }

        // ---- Interactables E sur supports Monde existants ----
        static void PoserInteractables(Transform parent, int trancheIndex,
            Dictionary<string, Transform> ancrages)
        {
            var groupe = new GameObject("Interactables T3 (E)");
            groupe.transform.SetParent(parent, false);
            Transform g = groupe.transform;
            foreach (var etage in DonneesMinesT3.GenererTranche(
                         trancheIndex))
            foreach (var a in etage.Ancrages)
            {
                if (a.Nom.StartsWith("poi_levier_"))
                {
                    string levier = a.Nom.Substring(
                        "poi_levier_".Length).Split('_')[0];
                    // Nom propre capitalisé, lisible de loin avec le
                    // repère ◆ doré de PointInteractionT3.
                    string nomLevier = levier.Length > 0
                        ? char.ToUpper(levier[0]) + levier.Substring(1)
                        : levier;
                    Interactable(g, ancrages, a.Nom, 0f, 1.6f,
                        ModeInteractionT3.Levier, levier, a.Etage,
                        "Levier " + nomLevier);
                }
                else if (a.Nom.StartsWith("poi_tablette"))
                    Interactable(g, ancrages, a.Nom, 0f, 1.8f,
                        ModeInteractionT3.Tablette, "", a.Etage,
                        "Lire la tablette");
                else if (a.Nom.StartsWith("portail_ascenseur"))
                    Interactable(g, ancrages, a.Nom, 0f, 2.8f,
                        ModeInteractionT3.Ascenseur, "", a.Etage,
                        a.Etage % 10 == 9
                            ? "Ascenseur vers le palier sûr [Maj+E : profond]"
                            : "Ascenseur : surface [Maj+E : palier profond]");
                else if (a.Nom.StartsWith("poi_coffre"))
                    Interactable(g, ancrages, a.Nom, 0f, 1.4f,
                        ModeInteractionT3.Coffre, "", a.Etage,
                        "Ouvrir le coffre d'alcôve");
            }
            // Wagonnet + éboulis de la tranche.
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                if (go.name.StartsWith("Wagonnet de mine"))
                {
                    var point = new GameObject("Interactable wagonnet");
                    point.transform.SetParent(g, false);
                    point.transform.position = go.transform.position
                                               + Vector3.up * 0.4f;
                    var interaction = point.AddComponent<
                        PointInteractionT3>();
                    interaction.mode = ModeInteractionT3.Wagonnet;
                    interaction.etage = EtageDe(go.transform);
                    interaction.libelle = "Pousser / freiner le wagonnet";
                    interaction.portee = 4.2f;
                }
                else if (go.name.StartsWith("Éboulis d'étaiement"))
                {
                    var point = new GameObject("Interactable éboulis");
                    point.transform.SetParent(g, false);
                    point.transform.position = go.transform.position
                        + new Vector3(-3.2f, 0f, 0f);
                    var interaction = point.AddComponent<
                        PointInteractionT3>();
                    interaction.mode = ModeInteractionT3.Eboulis;
                    interaction.libelle =
                        "Casser la poutre d'étai (éboulis)";
                    interaction.portee = 3.6f;
                }
            }
        }

        static void Interactable(Transform parent,
            Dictionary<string, Transform> ancrages, string ancrage,
            float dx, float dz, ModeInteractionT3 mode, string parametre,
            int etage, string libelle)
        {
            if (!ancrages.TryGetValue(ancrage, out var t))
            {
                Debug.LogError("[T3/Intégration] Ancrage interactable " +
                               "absent : " + ancrage);
                return;
            }
            var go = new GameObject("Interactable " + libelle);
            go.transform.SetParent(parent, false);
            go.transform.position = t.position + new Vector3(dx, 0f, dz);
            var point = go.AddComponent<PointInteractionT3>();
            point.mode = mode;
            point.parametre = parametre;
            point.etage = etage;
            point.libelle = libelle;
        }

        // ---- Corps PNJ visibles (tranche lisibilité 2026-12-16) ----
        // DirecteurQuetesT3 pose nom/marqueur/E à l'étage courant avec
        // DossierSprite="" (art à produire, défaut nommé) : aucun corps
        // sur les captures de palier. Ici, corps posés en éditeur aux
        // MÊMES ancrages et offsets que le directeur runtime, sprites
        // adultes EXISTANTS du même style que l'aubergiste (ancre),
        // pieds/bottes plantés au sol (pivot bas du sprite, ombre de
        // contact de l'animateur), initialiserAuReveil pour que le
        // corps existe en Play. Aucun design par code : réutilisation
        // d'images, placement/ancrage seulement. Limite nommée : face
        // billboard yaw, pas de profil/dos dynamique (le nom runtime
        // suit l'étage courant, le corps reste à son palier/étage).
        static string DossierSpritePnj(string id) => id switch
        {
            "pnj_bram_forgeron" => "forgeron",
            "pnj_forgeron_mines" => "armurier",
            "pnj_marchand_mines" => "marchand",
            "pnj_conservateur" => "conservateur",
            "pnj_cartographe" => "cartographe",
            "pnj_contremaitre_mines" => "habitante",
            "pnj_eclaireuse_mines" => "voyageur",
            "pnj_mineur_blesse" => "charpentier",
            _ => "aubergiste", // ancre de style, jamais invisible
        };

        static float HauteurPnj(string id) => id switch
        {
            "pnj_bram_forgeron" => 1.85f,
            "pnj_forgeron_mines" => 1.82f,
            "pnj_conservateur" => 1.74f,
            "pnj_contremaitre_mines" => 1.70f,
            "pnj_eclaireuse_mines" => 1.72f,
            "pnj_mineur_blesse" => 1.76f,
            _ => 1.78f,
        };

        // Même mapping ancrage que DirecteurQuetesT3.AncrageDonneur.
        static string AncrageDonneurPnj(string id, int etage)
        {
            if (etage == 1 && id == "pnj_bram_forgeron")
                return "pnj_guide_mines_e1";
            if (etage % 10 == 5)
            {
                if (id == "pnj_mineur_blesse"
                    || id == "pnj_contremaitre_mines")
                    return "pnj_mineur_palier_e" + etage;
                if (id == "pnj_forgeron_mines")
                    return "pnj_forgeron_palier_e" + etage;
                return "poi_feu_palier_e" + etage;
            }
            return etage == 1 ? "spawn_etage_1" : "spawn_haut_e" + etage;
        }

        static string PoserCorpsPnj(Transform parent, int trancheIndex,
            Dictionary<string, Transform> ancrages)
        {
            var groupe = new GameObject(
                "Corps PNJ Mines (sprites existants, style aubergiste)");
            groupe.transform.SetParent(parent, false);
            int poses = 0;
            int debut = DonneesMinesT3.Tranches[trancheIndex].Debut;
            for (int etage = debut; etage < debut + 10; etage++)
            {
                var donneurs = DirecteurQuetesT3.DonneursPourEtage(etage);
                for (int i = 0; i < donneurs.Count; i++)
                {
                    string id = donneurs[i];
                    string ancrage = AncrageDonneurPnj(id, etage);
                    if (!ancrages.TryGetValue(ancrage, out var t))
                    {
                        Debug.LogError("[T3/Intégration] Ancrage corps "
                                       + "PNJ absent : " + ancrage
                                       + " (" + id + ").");
                        continue;
                    }
                    var go = new GameObject("CorpsPNJ_" + id
                                            + "_e" + etage);
                    go.transform.SetParent(groupe.transform, false);
                    // Même offset que le PNJ runtime (nom/marqueur/E
                    // tombent sur le corps, bottes au sol de l'ancrage).
                    go.transform.position = t.position
                        + new Vector3((i % 3 - 1) * 2.2f, 0f,
                                      2.2f + i * 0.4f);
                    var anim = go.AddComponent<
                        DirectionalSpriteAnimator>();
                    anim.folder = DossierSpritePnj(id);
                    anim.heightUnits = HauteurPnj(id);
                    anim.initialiserAuReveil = true;
                    poses++;
                }
            }
            return poses + " corps PNJ visibles ancrés";
        }

        static void PoserPoolButin(Transform parent)
        {
            var groupe = new GameObject("Pool butin physique T3");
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
