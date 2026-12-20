// Aubelia Online — T4 Intégration, pose éditeur (2026-12-15, local).
// Pose les systèmes des 4 lots T4 (+ T1/T2/T3) dans chaque scène
// carte déjà construite par le lot Monde T4, et les racines
// additives forêt (portail élémentaire Acte II) et ville
// (continuité sauvegarde) : AssembleurT1+T2+T3+T4, Bootstrap combat
// T1 (joueur seul) + T2/T3/T4 (extensions seules — packs, donneurs,
// boss et donjons par les directeurs d'intégration aux ancrages
// Monde, jamais aux ancres de test des lots), pont, DirecteurAudioT4
// (ancres forge/feu/eau/marché/vent réelles), physique posée sur
// les supports Monde existants (environnements glace/lave/marais/
// brume/ronces/éboulis, presets tonneaux/caisses/bancs/enclume/
// braseros, étiquettes de surfaces), puzzles multi-éléments +
// plaque de pression + coffre modèle existant, nœuds de récolte aux
// ancrages poi_recolte_*, entrée donjon, pool de butin, CameraRig
// basse MMORPG (décision Dave).
// Aucun design/son par code : modèles PolyHaven CC0 et supports
// texturés existants seulement, sons réels du directeur.
// Idempotent : racine d'intégration remplacée à chaque pose, le
// builder Monde recrée sa racine avant (placements hors racines
// intacts, modifications éditeur de Dave jamais écrasées).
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
using Aubelia.PortComplet.Gameplay.T4Combat;
using Aubelia.PortComplet.Gameplay.T4Quetes;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.Monde.T4;
using Aubelia.PortComplet.PhysiqueAudio.T1;
using Aubelia.PortComplet.PhysiqueAudio.T4;

namespace Aubelia.PortComplet.IntegrationT4.Editor
{
    public static class PoseSystemesT4
    {
        public const string NomRacine =
            "T4 — Intégration (systèmes, pont, physique, audio)";
        public const string NomRacineForet =
            "T4 — Intégration forêt (portail élémentaire additif)";
        public const string NomRacineVille =
            "T4 — Intégration ville (continuité Acte II additive)";
        const string FbxCaisse =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
            "wooden_crate_01/wooden_crate_01_2k.fbx";
        const string FbxTonneau =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
            "wine_barrel_01/wine_barrel_01_2k.fbx";
        const string FbxRocher =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/" +
            "rock_07/rock_07_2k.fbx";

        static Dictionary<string, Transform> AncragesCarte(
            ZoneElementaireMondeT4 carte)
        {
            var d = new Dictionary<string, Transform>();
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (a.ZoneId == carte.ZoneId) d[a.Nom] = a.transform;
            return d;
        }

        static Transform Ancrage(Dictionary<string, Transform> d,
                                 string nom) =>
            d.TryGetValue(nom, out var t) ? t : null;

        /// <summary>Scène carte T4 après le builder Monde T4.</summary>
        public static string PoserCarte(ZoneElementaireMondeT4 carte)
        {
            var ancrages = AncragesCarte(carte);
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacine);
            Transform parent = racine.transform;
            var bilan = new List<string>();

            // Alias spawn_joueur : BootstrapT1Combat y pose le joueur
            // (sinon repli coordonnées ville, hors de la carte).
            string spawnDefaut = carte.Branche
                ? PremierSpawnBranche(carte) : "spawn_ouest";
            var spawn = Ancrage(ancrages, spawnDefaut);
            if (spawn != null)
            {
                var alias = new GameObject("spawn_joueur");
                alias.transform.SetParent(parent, false);
                alias.transform.position = spawn.position;
                alias.transform.rotation = spawn.rotation;
                var marqueur = alias.AddComponent<PointAncrageMonde>();
                marqueur.ZoneId = carte.ZoneId;
                marqueur.Nom = "spawn_joueur";
                marqueur.Type = TypeAncrage.SpawnJoueur;
                marqueur.Note = "Alias intégration T4 = " + spawnDefaut
                                + " (BootstrapT1Combat).";
            }
            else bilan.Add("spawn défaut absent (défaut nommé)");

            bilan.Add(PoserCamera());
            var environnement = PoserEnvironnement(parent, carte,
                                                   ancrages);
            bilan.Add("environnement " + environnement.zones.Length
                      + " zone(s) physique(s)");
            bilan.Add(PresetsEtSurfaces(carte));
            int interactables = PoserInteractables(parent, carte,
                                                   ancrages);
            bilan.Add(interactables + " interactable(s) E "
                      + "(récolte/donjon/puzzle/coffre)");
            PoserPoolButin(parent);
            bilan.Add("pool butin x8");

            var systemes = new GameObject(
                "T4 — Systèmes (quêtes, combat, pont, audio)");
            systemes.transform.SetParent(parent, false);
            PoserSystemes(systemes, carte, ancrages, environnement);
            bilan.Add("AssembleurT1+T2+T3+T4, BootstrapT1+T2+T3+T4, "
                      + "directeurs, pont, DirecteurAudioT4");
            return string.Join(", ", bilan.ToArray());
        }

        static string PremierSpawnBranche(ZoneElementaireMondeT4 carte)
        {
            foreach (var a in carte.Ancrages)
                if (a.Type == TypeAncrage.SpawnJoueur) return a.Nom;
            return "spawn_ouest";
        }

        /// <summary>Forêt T2 : racine additive seulement, rien du T2
        /// n'est remplacé (PontT2 garde la main, PontT4 ouvre le
        /// portail élémentaire quand l'Acte II l'est).</summary>
        public static string PoserForet()
        {
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacineForet);
            var systemes = new GameObject(
                "T4 — Systèmes forêt (pont Acte II)");
            systemes.transform.SetParent(racine.transform, false);
            var pont = systemes.AddComponent<PontEvenementsT4>();
            pont.mode = ModePontT4.Foret;
            pont.carteId = "hiver";
            return "pont forêt additif (portail élémentaire Acte II)";
        }

        /// <summary>Ville T1 : continuité de sauvegarde seulement,
        /// aucune interface Acte II imposée avant le niveau 35.</summary>
        public static string PoserVille()
        {
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacineVille);
            var systemes = new GameObject(
                "T4 — Systèmes ville (continuité Acte II)");
            systemes.transform.SetParent(racine.transform, false);
            var pont = systemes.AddComponent<PontEvenementsT4>();
            pont.mode = ModePontT4.Ville;
            pont.carteId = "hiver";
            return "pont ville additif (redirection sauvegarde Acte II)";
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

        static void PoserSystemes(GameObject go,
            ZoneElementaireMondeT4 carte,
            Dictionary<string, Transform> ancrages,
            EnvironnementsElementairesT4 environnement)
        {
            int niveau = DirecteurCombatT4.NiveauQuete(carte);
            var assembleur1 = go.AddComponent<AssembleurT1>();
            assembleur1.InteractionDonneurDistance = false; // E proximité
            go.AddComponent<AssembleurT2>()
              .InteractionDonneurDistance = false;
            go.AddComponent<AssembleurT3>()
              .InteractionDonneurDistance = false;
            go.AddComponent<AssembleurT4>()
              .InteractionDonneurDistance = false;

            var bootstrap1 = go.AddComponent<BootstrapT1Combat>();
            bootstrap1.NiveauDepart = niveau;
            bootstrap1.ClasseDepart = "runiste";
            bootstrap1.PoserPnj = false;      // donneurs : directeur T4
            bootstrap1.PoserMonstres = false; // packs : directeur T4

            var bootstrap2 = go.AddComponent<BootstrapT2Combat>();
            bootstrap2.NiveauDepart = niveau;
            bootstrap2.PoserPnj = false;
            bootstrap2.PoserForet = false;
            bootstrap2.PoserFalaises = false;
            bootstrap2.PoserCrypte = false;

            var bootstrap3 = go.AddComponent<BootstrapT3Combat>();
            bootstrap3.NiveauDepart = niveau;
            bootstrap3.ClasseBaseDepart = "runiste";
            bootstrap3.Etage = 50;
            bootstrap3.PoserMonstres = false; // ancres Monde : directeur

            // Bootstrap T4 : extension spécialisation seulement, ses
            // ancres de test (elem_monstres_*) ne sont pas les
            // ancrages Monde — le directeur pose aux vrais ancrages.
            var bootstrap4 = go.AddComponent<BootstrapT4Combat>();
            bootstrap4.NiveauDepart = niveau;
            bootstrap4.CarteId = carte.Id;
            bootstrap4.DeblocageSpecialisation = true;
            bootstrap4.EprouveDepart = true;
            bootstrap4.PoserMonstres = false;
            bootstrap4.PoserEliteGate = false;
            bootstrap4.PoserBoss = false;
            bootstrap4.DonjonId = "";

            go.AddComponent<DirecteurCombatT4>().carteId = carte.Id;
            go.AddComponent<DirecteurQuetesT4>().carteId = carte.Id;

            var audio = go.AddComponent<DirecteurAudioT4>();
            audio.carteId = carte.ZoneId;
            audio.auVillage = false;
            audio.environnement = environnement;
            audio.ancresForge = Ancres(ancrages, "poi_forge_accordage");
            audio.ancresFeu = AncresNommees(new[]
                { "Brasero", "Lave", "brasero" }, 8);
            audio.ancresEau = AncresNommees(new[]
                { "Fontaine", "Marais", "fontaine", "marais" }, 6);
            audio.ancresMarche = Ancres(ancrages, "poi_plaza");
            audio.ancresVent = carte.Element == "terre"
                               || carte.Element == "eau"
                ? Ancres(ancrages, "monstres_elite")
                : new Transform[0];

            var pont = go.AddComponent<PontEvenementsT4>();
            pont.mode = ModePontT4.Carte;
            pont.carteId = carte.Id;
            pont.directeurAudioT4 = audio;
            pont.environnementT4 = environnement;
        }

        static Transform[] Ancres(Dictionary<string, Transform> d,
                                  string nom)
        {
            var t = Ancrage(d, nom);
            return t != null ? new[] { t } : new Transform[0];
        }

        static Transform[] AncresNommees(string[] prefixes, int max)
        {
            var liste = new List<Transform>();
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                if (liste.Count >= max) break;
                foreach (string p in prefixes)
                    if (go.name.Contains(p)) { liste.Add(go.transform); break; }
            }
            return liste.ToArray();
        }

        // ---- Physique : environnements sur supports Monde ----
        static EnvironnementsElementairesT4 PoserEnvironnement(
            Transform parent, ZoneElementaireMondeT4 carte,
            Dictionary<string, Transform> ancrages)
        {
            var go = new GameObject("T4 — Environnement physique ("
                                    + carte.Nom + ")");
            go.transform.SetParent(parent, false);
            var env = go.AddComponent<EnvironnementsElementairesT4>();
            env.carteId = carte.ZoneId;
            var zones = new List<ZoneT4>();
            foreach (var objet in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                string nom = objet.name.ToLowerInvariant();
                TypeZoneT4? type = null;
                if (nom.Contains("lave")) type = TypeZoneT4.Lave;
                else if (nom.Contains("glace") || nom.Contains("gelée")
                         || nom.Contains("gelee"))
                    type = TypeZoneT4.Glace;
                else if (nom.Contains("marais") || nom.Contains("boue")
                         || nom.Contains("tourbi"))
                    type = TypeZoneT4.Eau;
                else if (nom.Contains("brume")) type = TypeZoneT4.Brume;
                else if (nom.Contains("ronces")) type = TypeZoneT4.Ronces;
                else if (nom.Contains("éboulis")
                         || nom.Contains("eboulis"))
                    type = TypeZoneT4.Eboulis;
                else if (nom.Contains("vent")) type = TypeZoneT4.Vent;
                if (type == null || zones.Count >= 12) continue;
                var rendu = objet.GetComponentInChildren<Renderer>();
                if (rendu == null) continue;
                var b = rendu.bounds;
                zones.Add(new ZoneT4
                {
                    Nom = objet.name, Type = type.Value,
                    Centre = b.center,
                    Taille = new Vector3(
                        Mathf.Max(4f, b.size.x), 3f,
                        Mathf.Max(4f, b.size.z)),
                    Intensite = 0.8f,
                    Direction = Vector3.right,
                    NiveauEau = b.center.y,
                    Visuels = new[] { objet },
                });
            }
            // Repli élémentaire nommé : au moins la réaction signature
            // de la carte existe physiquement (ancrage élite/place).
            if (zones.Count == 0)
            {
                var ancre = Ancrage(ancrages, "monstres_elite")
                            ?? Ancrage(ancrages, "poi_plaza");
                if (ancre != null)
                    zones.Add(new ZoneT4
                    {
                        Nom = "Zone " + carte.Element + " ("
                              + carte.Nom + ")",
                        Type = carte.Element switch
                        {
                            "feu" => TypeZoneT4.Lave,
                            "eau" => TypeZoneT4.Glace,
                            "ombre" => TypeZoneT4.Brume,
                            "nature" => TypeZoneT4.Ronces,
                            "terre" => TypeZoneT4.Eboulis,
                            _ => TypeZoneT4.Brume,
                        },
                        Centre = ancre.position + Vector3.up,
                        Taille = new Vector3(16f, 3f, 16f),
                        Intensite = 0.8f,
                        Direction = Vector3.right,
                        NiveauEau = ancre.position.y,
                    });
            }
            env.zones = zones.ToArray();
            return env;
        }

        static string PresetsEtSurfaces(ZoneElementaireMondeT4 carte)
        {
            int presets = 0, surfaces = 0;
            foreach (var objet in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                string nom = objet.name.ToLowerInvariant();
                TypeObjetT4? preset = null;
                if (nom.Contains("tonneau")) preset = TypeObjetT4.TonneauEau;
                else if (nom.Contains("caisse"))
                    preset = TypeObjetT4.CaisseVillage;
                else if (nom.Contains("banc"))
                    preset = TypeObjetT4.BancVillage;
                else if (nom.Contains("enclume"))
                    preset = TypeObjetT4.EnclumeVillage;
                else if (nom.Contains("brasero"))
                    preset = TypeObjetT4.Brasero;
                if (preset != null && presets < 60
                    && objet.GetComponent<Rigidbody>() == null)
                {
                    CatalogueObjetsPhysiquesT4.AppliquerPreset(objet,
                                                               preset.Value);
                    presets++;
                }
                if (objet.GetComponent<Collider>() == null) continue;
                SurfaceT4? surface = null;
                if (nom.Contains("glace") || nom.Contains("gelée"))
                    surface = SurfaceT4.GlaceLac;
                else if (nom.Contains("lave")) surface = SurfaceT4.Lave;
                else if (nom.Contains("marais") || nom.Contains("boue")
                         || nom.Contains("tourbi"))
                    surface = SurfaceT4.TourbeBoueuse;
                else if (nom.Contains("place") || nom.Contains("plaza"))
                    surface = carte.Id == "coeur"
                        ? SurfaceT4.DalleSanctuaire
                        : SurfaceT4.PlanchesVillage;
                else if (nom.Contains("chemin"))
                    surface = carte.Element == "terre"
                        ? SurfaceT4.GravierCarriere
                        : SurfaceT4.HerbeAube;
                if (surface != null && surfaces < 80
                    && objet.GetComponent<EtiquetteSurfaceT4>() == null)
                {
                    var etiquette =
                        objet.AddComponent<EtiquetteSurfaceT4>();
                    etiquette.surface = surface.Value;
                    etiquette.Appliquer();
                    surfaces++;
                }
            }
            return presets + " preset(s) physique(s), " + surfaces
                   + " surface(s) étiquetée(s)";
        }

        // ---- Interactables E : récolte, donjon, puzzle, coffre ----
        static int PoserInteractables(Transform parent,
            ZoneElementaireMondeT4 carte,
            Dictionary<string, Transform> ancrages)
        {
            int poses = 0;
            // Nœuds de récolte aux ancrages Monde (famille dans l'id,
            // matériau résolu par le pont depuis les sources Acte II).
            foreach (var a in carte.Ancrages)
            {
                if (!a.Nom.StartsWith("poi_recolte_")) continue;
                string famille = a.Nom.Contains("minerai") ? "minerai"
                    : a.Nom.Contains("cuir") ? "cuir" : "cristal";
                string numero = a.Nom.Substring(
                    a.Nom.LastIndexOf('_') + 1);
                string noeudId = "recolte_" + carte.Id + "_" + famille
                                 + "_" + numero;
                if (Interactable(parent, ancrages, a.Nom, 0f, 0f,
                        ModeInteractionT4.Recolte, noeudId,
                        "Récolter (" + famille + ") — " + carte.Nom))
                    poses++;
            }
            // Entrée donjon à la place du camp (ailes aux ancrages
            // packs, boss à l'ancrage boss/élite).
            var donjon = DirecteurCombatT4.DonjonDeCarte(carte.Id);
            if (donjon != null
                && Interactable(parent, ancrages, "poi_plaza", -2.6f, 0f,
                        ModeInteractionT4.Donjon, donjon.Id,
                        "Entrer dans le donjon " + donjon.Nom
                        + " (solo ou groupe 1-4)"))
                poses++;
            // Puzzles multi-éléments de la carte + plaque + coffre.
            foreach (var puzzle in CataloguePuzzlesT4.Tous)
            {
                if (puzzle.Carte != carte.ZoneId) continue;
                var ancre = Ancrage(ancrages, "monstres_elite")
                            ?? Ancrage(ancrages, "poi_plaza");
                if (ancre == null) continue;
                var goPuzzle = new GameObject("PuzzleT4_" + puzzle.Id);
                goPuzzle.transform.SetParent(parent, false);
                goPuzzle.transform.position = ancre.position
                    + new Vector3(6f, 0f, 6f);
                var composant =
                    goPuzzle.AddComponent<PuzzleMultiElementsT4>();
                composant.puzzleId = puzzle.Id;
                // Plaque de pression réelle + bloc poussable modèle
                // existant : le poids physique fait foi (40 kg).
                var plaqueGo = OutilsPoseT1.Boite(parent,
                    "Plaque de pression — " + puzzle.Libelle,
                    ancre.position + new Vector3(9f, 0.15f, 6f),
                    new Vector3(2.2f, 0.3f, 2.2f),
                    MateriauBois(), 0f, 0f, true);
                plaqueGo.AddComponent<PlaquePressionT4>();
                var bloc = OutilsPoseT1.ModeleExistant(parent,
                    "Bloc poussable — " + puzzle.Libelle, FbxRocher,
                    ancre.position + new Vector3(12f, 0f, 6f),
                    1.6f, 20f, null);
                if (bloc != null)
                    CatalogueObjetsPhysiquesT4.AppliquerPreset(bloc,
                        TypeObjetT4.BlocPierrePoussable);
                // Coffre de récompense (modèle caisse existant),
                // activé à la résolution par le pont.
                var coffre = OutilsPoseT1.ModeleExistant(parent,
                    "Coffre puzzle — " + puzzle.Libelle, FbxCaisse,
                    ancre.position + new Vector3(6f, 0f, 9f),
                    1.1f, 35f, null);
                if (coffre != null)
                {
                    var pointCoffre =
                        coffre.AddComponent<PointInteractionT4>();
                    pointCoffre.mode = ModeInteractionT4.Coffre;
                    pointCoffre.parametre = puzzle.Id;
                    pointCoffre.libelle = "Coffre — " + puzzle.Libelle;
                    coffre.SetActive(false);
                    composant.aActiverResolu = new[] { coffre };
                }
                if (Interactable(parent, ancrages, "monstres_elite",
                        6f, 6f, ModeInteractionT4.Puzzle, puzzle.Id,
                        puzzle.Libelle))
                    poses++;
            }
            return poses;
        }

        static Material MateriauBois()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit")
                         ?? Shader.Find("Standard");
            var materiau = new Material(shader);
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/"
                + "wooden_crate_01/textures/"
                + "wooden_crate_01_diff_2k.jpg");
            if (texture != null) materiau.mainTexture = texture;
            return materiau;
        }

        static bool Interactable(Transform parent,
            Dictionary<string, Transform> ancrages, string ancrage,
            float dx, float dz, ModeInteractionT4 mode,
            string parametre, string libelle)
        {
            if (!ancrages.TryGetValue(ancrage, out var t))
            {
                Debug.LogError("[T4/Intégration] Ancrage interactable "
                               + "absent : " + ancrage + " (" + libelle
                               + ").");
                return false;
            }
            var go = new GameObject("InteractableT4_" + mode + "_"
                                    + parametre);
            go.transform.SetParent(parent, false);
            go.transform.position = t.position + new Vector3(dx, 0f, dz);
            var point = go.AddComponent<PointInteractionT4>();
            point.mode = mode;
            point.parametre = parametre;
            point.libelle = libelle;
            return true;
        }

        static void PoserPoolButin(Transform parent)
        {
            for (int i = 0; i < 8; i++)
            {
                var go = OutilsPoseT1.ModeleExistant(parent,
                    "Butin au sol T4 " + (i + 1), FbxCaisse,
                    new Vector3(0f, -50f, 0f), 0.7f, i * 40f, null);
                if (go == null)
                {
                    go = new GameObject("Butin au sol T4 " + (i + 1));
                    go.transform.SetParent(parent, false);
                    go.transform.position = new Vector3(0f, -50f, 0f);
                }
                go.AddComponent<ButinAuSolT1>();
                go.SetActive(false);
            }
        }
    }
}
