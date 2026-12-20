// Aubelia Online — ciel, cercles de changement de zone, arches et
// forteresse de ville (Dave, 2026-12-16, local, sans rebuild).
//
// Demandes de Dave apres son test Play :
// - « J'ai pas remarque si on a un ciel » : le panorama existait
//   (GrandsDecors) mais la bande visible en camera basse, pres de
//   l'horizon, etait pale et les nuages trop hauts. La texture
//   Resources/AubeliaCiel est la meme image recomposee (nuages
//   descendus vers l'horizon, horizon bleui). Ici on garantit a
//   chaque scene exterieure : skybox panorama pose, cameras en
//   Skybox, rotation lente vivante, brume melangee vers l'horizon.
//   Interieurs, Mines, Crypte et accueil intacts.
// - « Pour les changements de zones ca prend un cercle anime a
//   terre comme dans Flyff ou Ragnarok » + « cercle anime terre
//   constant partout » : chaque ancrage Portail (T1/T2/T3/T4, hors
//   portes d'interieur deja integrees aux batiments) recoit un
//   cercle au sol anime en permanence : 3 anneaux image zone_disc
//   existante en contre-rotation, pulsation douce, motes dorees qui
//   montent, etiquette destination. Bottes visibles par-dessus
//   (tri 4-6, personnages 10), jamais tourne en plan vertical.
// - « Les portes brisent le decor puisque sont juste toutes seules
//   dans le paysage » : le linteau/panneau droit des portails seuls
//   est masque au runtime (scene et placements de Dave intacts,
//   reversible) et remplace par une arche de voussoirs pierre +
//   ailes de mur angulees qui relient les piliers au paysage,
//   chaperons mousse olive. Materiaux repris de la scene
//   (mur_pierre/planches existants), aucun design par code.
// - Correction Dave 2026-12-17 : ville et Abords sont contigus
//   dans la meme scene. Aucun rond au sol et aucun teleporteur
//   entre les deux : on marche par la porte sud sur le chemin
//   continu. Les cercles restent reserves aux vrais changements
//   de scene (foret, falaises, crypte, mines, cartes T4).
// - Correction Dave 2026-12-17 13 h 21, pilote Z1 : le rond plat
//   et l'arche generique ne changent pas assez le paysage. Le
//   chemin continue donc dans un defile rocheux pose par le
//   pilote Blueprint (prefabs existants), sans arche runtime.
// - Correction Dave 2026-12-19 : les points de teleportation
//   doivent etre visibles et bien places partout, dans le style
//   Flyff. Le defile/la porte restent le decor, et le seuil du
//   vrai changement de scene recoit le cercle anime Flyff
//   (anneaux zone_disc en contre-rotation, motes dorees,
//   etiquette destination) centre sur le trigger, pose au sol.
//   Seule exception : ville <-> Abords, meme scene contigue,
//   chemin continu sans rond ni teleporteur (2026-12-17).
// - « Ville entouree forteresse, portes seulement sorties ville » :
//   enceinte de pierre continue autour de la ville T1 (ellipse
//   centre fontaine, rayon bati ~50 m mesure dans AgrandirVilleT1),
//   tours a toit conique, creneaux, UNE seule ouverture : la porte
//   sud vers les Abords (chemin x=0), arche + tours de garde +
//   battants ouverts. Colliders reels sur mur et tours : on sort
//   par la porte, pas a travers le mur. L'entree des Mines NE et
//   tous les batiments restent a l'interieur.
// Se branche tout seul a chaque scene chargee (meme patron que
// EauAnimeeAubelia) : les scenes deja construites sur le PC en
// profitent sans rebuild. Aucun son par code, aucune sauvegarde
// touchee, aucun placement Dave* modifie.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Quetes;
using Aubelia.PortComplet.IntegrationT1;
using Aubelia.PortComplet.IntegrationT2;
using Aubelia.PortComplet.Monde.T1; // plan ville intermédiaire
using Aubelia.PortComplet.Monde.T2;
using Aubelia.PortComplet.Monde.T3;
using Aubelia.PortComplet.Monde.T4;
using Aubelia.PortComplet.PhysiqueAudio.T1;

namespace Aubelia.PortComplet.Monde
{
    public sealed class CielPortailsForteresseAubelia : MonoBehaviour
    {
        sealed class AnneauAnime
        {
            public Transform Tr;
            public SpriteRenderer Rend;
            public float VitesseDeg;
            public float DiametreBase;
            public float Phase;
            public Color CouleurBase;
        }

        readonly List<AnneauAnime> _anneaux = new List<AnneauAnime>();
        readonly List<Transform> _etiquettes = new List<Transform>();
        // V11 : re-scan borné sans doublons — ancrages déjà
        // équipés (cercle/étiquette) et groupes à synchroniser
        // avec l'activation de leur ancrage.
        readonly HashSet<int> _ancragesEquipes = new HashSet<int>();
        readonly List<System.Collections.Generic.KeyValuePair<
            PointAncrageMonde, GameObject>> _groupesPortails =
            new List<System.Collections.Generic.KeyValuePair<
                PointAncrageMonde, GameObject>>();
        GameObject _racineRuntime;
        bool _forteressePosee;
        Material _matCiel;
        float _timerRescan;
        int _scansFaits;
        const int ScansMax = 16; // rescans jusqu'a ~35 s, assembleurs lents

        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Installer()
        {
            if (FindAnyObjectByType<CielPortailsForteresseAubelia>()
                != null) return;
            var go = new GameObject(
                "Aubelia — ciel/portails/forteresse (runtime)");
            DontDestroyOnLoad(go);
            go.AddComponent<CielPortailsForteresseAubelia>();
        }

        void OnEnable()
        {
            SceneManager.sceneLoaded += SurSceneChargee;
            _timerRescan = 0.35f;
            _scansFaits = 0;
        }

        void OnDisable() =>
            SceneManager.sceneLoaded -= SurSceneChargee;

        void SurSceneChargee(Scene scene, LoadSceneMode mode)
        {
            _anneaux.Clear();
            _etiquettes.Clear();
            _ancragesEquipes.Clear();
            _groupesPortails.Clear();
            _racineRuntime = null;
            _forteressePosee = false;
            _scansFaits = 0;
            _timerRescan = 0.35f; // laisser les assembleurs passer
        }

        void Update()
        {
            if (_scansFaits < ScansMax)
            {
                _timerRescan -= Time.deltaTime;
                if (_timerRescan <= 0f)
                {
                    _scansFaits++;
                    Scanner();
                    // Re-scans bornés : les ancrages activés tard
                    // par les assembleurs sont rattrapés, sans
                    // doublons (HashSet) ni scan permanent.
                    _timerRescan = _scansFaits == 1 ? 1.2f
                        : _scansFaits == 2 ? 2.5f : 2f;
                }
            }
            float t = Time.time;
            // Ciel vivant : rotation tres lente du panorama.
            if (_matCiel != null && _matCiel.HasProperty("_Rotation"))
                _matCiel.SetFloat("_Rotation",
                    Mathf.Repeat(_matCiel.GetFloat("_Rotation")
                                 + Time.deltaTime * 0.12f, 360f));
            foreach (var a in _anneaux)
            {
                if (a.Tr == null) continue;
                a.Tr.Rotate(0f, a.VitesseDeg * Time.deltaTime, 0f,
                            Space.Self);
                float pulse = 1f + 0.035f *
                    Mathf.Sin(t * 1.6f + a.Phase);
                a.Tr.localScale = Vector3.one * pulse;
                if (a.Rend != null)
                {
                    var c = a.CouleurBase;
                    c.a = a.CouleurBase.a *
                          (0.82f + 0.18f * Mathf.Sin(t * 1.6f + a.Phase));
                    a.Rend.color = c;
                }
            }
            // Etiquettes destination : face camera (yaw seulement).
            var cam = Camera.main;
            if (cam != null)
                foreach (var e in _etiquettes)
                {
                    if (e == null) continue;
                    // TextMesh Unity : lisible quand +Z pointe
                    // a l'oppose de la camera. Le sens inverse
                    // donnait les etiquettes en miroir en zoom
                    // (Auberge, Braise, 2026-12-19).
                    var dir = e.position - cam.transform.position;
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 0.01f)
                        e.rotation = Quaternion.LookRotation(dir);
                }
        }

        // ---------------------------------------------------------- Scan
        void Scanner()
        {
            string scene = SceneManager.GetActiveScene().name ?? "";
            if (_racineRuntime == null)
                _racineRuntime = new GameObject(
                    "Ciel portails forteresse (pose runtime)");
            var racine = _racineRuntime;
            var matPierre = MateriauScene("mur_pierre", "MurPierre",
                new Color(0.52f, 0.50f, 0.46f));
            var matBois = MateriauScene("planches", "BoisSombre",
                new Color(0.45f, 0.38f, 0.32f));
            var matToit = MateriauScene("toit", "Tuile",
                new Color(0.55f, 0.32f, 0.24f));

            PoserCiel(scene);
            ReparierPortailsVille(scene, racine.transform);
            int cercles = PoserCerclesEtArches(scene, racine.transform,
                                               matPierre);
            if (!_forteressePosee && scene.IndexOf("VilleAbords",
                    System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                PoserForteresseVille(racine.transform, matPierre,
                                     matBois, matToit);
                _forteressePosee = true;
            }
            // Groupes posés sur ancrage inactif : synchroniser
            // leur visibilité avec l'activation de l'ancrage.
            foreach (var paire in _groupesPortails)
                if (paire.Key != null && paire.Value != null)
                    paire.Value.SetActive(
                        paire.Key.gameObject.activeInHierarchy);
            if (_scansFaits <= 1 || cercles > 0)
                Debug.Log("[Ciel/Portails] Scene " + scene +
                          " scan " + _scansFaits + "/" + ScansMax +
                          " : " + cercles +
                          " nouveau(x) point(s) de teleportation" +
                          " Flyff visible(s) au seuil.");
        }

        // ------------------------------------------------ Portails ville
        // Auto-reparation (Dave, 2026-12-16 : « les teleporteurs
        // entre endroits fonctionnent pas »). Cause prouvee sur le
        // PC : le rebuild T1 seul (lot 13 sol doux) a recree
        // T1VilleAbords sans les racines additives T2/T5 posees
        // apres coup par le builder jeu complet. La scene avait
        // donc les 3 cercles animes, mais aucun TransitionZoneT2
        // sur portail_foret et aucun PontEvenementsT2 pour charger
        // T2Foret. Le builder T1 repose maintenant ces racines
        // (ConstruireSceneT1Complete), et ce scanner runtime repare
        // aussi une scene deja construite sans rebuild : systemes
        // ville T2 si absents + transition foret branchee.
        // Ville <-> Abords : meme scene contigue, aucun cercle et
        // aucun teleporteur (Dave, 2026-12-17). Le seuil physique
        // de la porte sud signale seulement la zone quetes/audio ;
        // le joueur traverse a pied sur le chemin continu.
        void ReparierPortailsVille(string scene, Transform parent)
        {
            if (scene.IndexOf("VilleAbords",
                    System.StringComparison.OrdinalIgnoreCase) < 0)
                return;

            if (FindFirstObjectByType<PontEvenementsT2>(
                    FindObjectsInactive.Include) == null)
            {
                var systemes = new GameObject(
                    "T2 — Systèmes ville (reparation portails runtime)");
                systemes.transform.SetParent(parent, false);
                systemes.AddComponent<AssembleurT2>()
                        .InteractionDonneurDistance = false;
                var pont = systemes.AddComponent<PontEvenementsT2>();
                pont.zoneId = "ville";
                pont.modeComplet = false;
                pont.spawnDefaut = "spawn_joueur";
                Debug.Log("[Portails] Pont T2 ville absent de la " +
                          "scene : repose au runtime (transition " +
                          "Abords -> foret).");
            }

            foreach (var ancrage in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (ancrage.Nom == "portail_foret")
                {
                    var col = ancrage.GetComponent<BoxCollider>();
                    if (col == null)
                        col = ancrage.gameObject
                                     .AddComponent<BoxCollider>();
                    col.isTrigger = true;
                    col.enabled = true;
                    col.size = new Vector3(5.2f, 4f, 5.2f);
                    col.center = Vector3.up * 2f;
                    var transition =
                        ancrage.GetComponent<TransitionZoneT2>();
                    if (transition == null)
                        transition = ancrage.gameObject
                                            .AddComponent<TransitionZoneT2>();
                    transition.zoneSource = "abords";
                    transition.zoneCible = "foret";
                    transition.spawnCible = "spawn_depuis_abords";
                    transition.gate = "";
                    transition.messageRefus = "";
                    transition.chargerSceneAutomatiquement = false;
                    Debug.Log("[Portails] Transition Abords -> " +
                              "foret branchee sur portail_foret.");
                }
            }
        }

        // ---------------------------------------------------------- Ciel
        void PoserCiel(string scene)
        {
            string s = scene.ToLowerInvariant();
            if (s.Contains("interieur") || s.Contains("mines") ||
                s.Contains("crypte") || s.Contains("accueil"))
            { _matCiel = null; return; } // souterrain/interieur intact

            var tex = Resources.Load<Texture2D>(
                "AubeliaCiel/ciel_aubelia_panorama");
            if (tex == null)
            {
                Debug.LogWarning("[Ciel] Panorama Resources absent, " +
                                 "ciel de scene conserve.");
                return;
            }
            tex.wrapMode = TextureWrapMode.Repeat;
            var shader = Shader.Find("Skybox/Panoramic");
            if (shader == null) return;
            if (_matCiel == null)
                _matCiel = new Material(shader)
                    { name = "Ciel Aubelia panorama (runtime)" };
            _matCiel.SetTexture("_Tex", tex);
            _matCiel.SetColor("_Tint", TeinteCiel(s));
            _matCiel.SetFloat("_Exposure", 1.12f);
            _matCiel.SetFloat("_Mapping", 1f);   // latitude-longitude
            _matCiel.SetFloat("_ImageType", 0f); // 360 degres
            _matCiel.SetFloat("_MirrorOnBack", 0f);
            RenderSettings.skybox = _matCiel;
            foreach (var cam in FindObjectsByType<Camera>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                // Jamais les caméras d'aperçu (RenderTexture UI :
                // inventaire/sélection) : leur fond transparent
                // devenait le bas blanc du panorama (QA inventaire
                // 2026-12-17, fond blanc opaque derrière le perso).
                if (cam.targetTexture == null
                    && cam.clearFlags == CameraClearFlags.SolidColor)
                    cam.clearFlags = CameraClearFlags.Skybox;
            // Brume melangee vers l'horizon DU BIOME (lot nuit
            // 2026-12-17 : avant, bleu unique meme sur Braise/
            // Fournaise/Cendre chauds et Marais vert-gris, ce qui
            // refroidissait ces cartes a chaque scan). Densite et
            // distances validees intactes ; AmbianceZoneT2 reste
            // le levier principal en Play.
            if (RenderSettings.fog)
                RenderSettings.fogColor = Color.Lerp(
                    RenderSettings.fogColor,
                    BrumeHorizon(s), 0.35f);
            DynamicGI.UpdateEnvironment();
        }

        static Color TeinteCiel(string sceneMinuscule)
        {
            if (sceneMinuscule.Contains("braise") ||
                sceneMinuscule.Contains("fournaise") ||
                sceneMinuscule.Contains("cendre"))
                return new Color(1f, 0.88f, 0.78f);
            if (sceneMinuscule.Contains("givre") ||
                sceneMinuscule.Contains("lac") ||
                sceneMinuscule.Contains("crevasse"))
                return new Color(0.92f, 0.97f, 1f);
            if (sceneMinuscule.Contains("marais") ||
                sceneMinuscule.Contains("voile") ||
                sceneMinuscule.Contains("tourbiere"))
                return new Color(0.86f, 0.92f, 0.88f);
            if (sceneMinuscule.Contains("coeur") ||
                sceneMinuscule.Contains("sanctuaire") ||
                sceneMinuscule.Contains("jardins"))
                return new Color(0.96f, 0.90f, 1f);
            if (sceneMinuscule.Contains("foret") ||
                sceneMinuscule.Contains("clairiere") ||
                sceneMinuscule.Contains("racines"))
                return new Color(0.94f, 1f, 0.92f);
            if (sceneMinuscule.Contains("pierres") ||
                sceneMinuscule.Contains("carriere") ||
                sceneMinuscule.Contains("falaises"))
                return new Color(0.98f, 0.97f, 0.94f);
            return Color.white;
        }

        // ------------------------------------------- Cercles + arches
        // Points de teleportation Flyff (Dave, 2026-12-19) :
        // chaque vrai changement de scene est visible au sol,
        // cercle anime centre sur le trigger, dans le defile ou
        // devant la porte integree au decor. Ville <-> Abords
        // reste un chemin continu sans rond ni teleporteur.
        int PoserCerclesEtArches(string scene, Transform parent,
                                 Material matPierre)
        {
            var sprite = Resources.Load<Sprite>(
                "AubeliaPerso/fx/zone_disc");
            int compte = 0;
            foreach (var ancrage in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
              try
              {
                if (ancrage.Type != TypeAncrage.Portail) continue;
                if (_ancragesEquipes.Contains(
                        ancrage.GetInstanceID())) continue;
                string nom = ancrage.Nom ?? "";
                if (scene.IndexOf("VilleAbords",
                        System.StringComparison.OrdinalIgnoreCase) >= 0
                    && (nom == "portail_abords"
                        || nom == "portail_ville"))
                    continue;
                _ancragesEquipes.Add(ancrage.GetInstanceID());
                compte++;

                bool interieur = scene.IndexOf("interieur",
                        System.StringComparison.OrdinalIgnoreCase) >= 0
                    || nom.StartsWith("portail_interieur",
                        System.StringComparison.OrdinalIgnoreCase)
                    || nom == "portail_sortie_ville";
                bool mines = scene.IndexOf("Mines",
                        System.StringComparison.OrdinalIgnoreCase) >= 0
                    || nom.StartsWith("portail_haut_",
                        System.StringComparison.OrdinalIgnoreCase)
                    || nom.StartsWith("portail_bas_",
                        System.StringComparison.OrdinalIgnoreCase)
                    || nom.StartsWith("portail_ascenseur_",
                        System.StringComparison.OrdinalIgnoreCase)
                    || nom == "portail_crypte"
                       && scene.IndexOf("Mines",
                           System.StringComparison.OrdinalIgnoreCase) >= 0;
                bool ascenseur = nom.StartsWith("portail_ascenseur_",
                    System.StringComparison.OrdinalIgnoreCase);

                // Entree de maison : l'ancrage est sous le
                // porche, le cercle y etait cache par le
                // plancher (capture auberge). Avancer le seuil
                // vers spawn_devant_* (bas des marches), trigger
                // et cercle ensemble, spawn toujours hors volume.
                if (nom.StartsWith("portail_interieur_",
                        System.StringComparison.OrdinalIgnoreCase))
                    DeplacerSeuilInterieur(ancrage, nom);
                if (ascenseur)
                    DeplacerSeuilAscenseur(ancrage);

                // Rearmer le vrai trigger avant de dessiner le
                // cercle : le visuel et le volume qui transporte
                // partagent centre et emprise.
                if (scene.IndexOf("T4",
                        System.StringComparison.OrdinalIgnoreCase) >= 0)
                    ReparierTriggerPassageRocheux(ancrage);
                else if (mines)
                    ReparierTriggerT3Existant(ancrage, ascenseur);
                else if (!interieur)
                    ReparierTriggerT2Existant(ancrage);
                else
                    ReparierTriggerInterieur(ancrage);

                float diametre = interieur ? 3.4f
                    : ascenseur ? 3.6f
                    : mines ? 4.2f : 5.0f;
                var groupe = new GameObject(
                    "Point de teleportation Flyff — " + nom);
                groupe.transform.SetParent(parent, false);
                Vector3 pos = ancrage.transform.position;
                pos.y = HauteurSeuil(ancrage) + 0.04f;
                groupe.transform.position = pos;
                groupe.transform.rotation = Quaternion.Euler(
                    0f, ancrage.transform.eulerAngles.y, 0f);
                _groupesPortails.Add(new System.Collections.Generic
                    .KeyValuePair<PointAncrageMonde, GameObject>(
                        ancrage, groupe));
                groupe.SetActive(true);

                if (sprite != null)
                {
                    Anneau(groupe.transform, sprite, diametre, 0.05f,
                           new Color(1f, 0.82f, 0.45f, 0.95f),
                           16f, 4, compte * 1.7f);
                    Anneau(groupe.transform, sprite,
                           diametre * 0.74f, 0.08f,
                           new Color(0.75f, 0.92f, 1f, 0.88f),
                           -24f, 5, compte * 2.3f);
                    Anneau(groupe.transform, sprite,
                           diametre * 0.48f, 0.11f,
                           new Color(1f, 0.95f, 0.82f, 0.60f),
                           10f, 6, compte * 3.1f);
                }
                else
                    Debug.LogWarning("[Portails Flyff] Sprite " +
                        "zone_disc absent : cercle impossible sur " +
                        scene + "/" + nom);
                Motes(groupe.transform, diametre * 0.36f);
                if (!interieur && !mines)
                    MotesPassageRocheux(groupe.transform);
                Etiquette(groupe.transform, ancrage,
                          interieur || mines ? 2.55f : 3.0f);
                Debug.Log("[Portails Flyff] " + scene + "/" + nom +
                    " -> " + ancrage.ZoneCible + " (spawn " +
                    ancrage.SpawnCible + ", gate " +
                    (string.IsNullOrEmpty(ancrage.Gate)
                        ? "aucune" : ancrage.Gate) +
                    ") cercle " + diametre.ToString("0.0") +
                    " m au sol y=" + pos.y.ToString("0.00") + ".");
              }
              catch (System.Exception ex)
              {
                // Un ancrage fautif ne doit jamais priver les
                // autres points de leur cercle (Mines 21-30,
                // audit 2026-12-19 : 22 cercles absents).
                _ancragesEquipes.Remove(ancrage.GetInstanceID());
                Debug.LogError("[Portails Flyff] Echec " + scene +
                    "/" + ancrage.Nom + " : " + ex.Message);
              }
            }
            return compte;
        }

        static void DeplacerSeuilInterieur(
            PointAncrageMonde ancrage, string nom)
        {
            string suffixe = nom.Substring(
                "portail_interieur_".Length);
            string spawnNom = "spawn_devant_" + suffixe;
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (a.Nom != spawnNom) continue;
                Vector3 vers = a.transform.position
                               - ancrage.transform.position;
                vers.y = 0f;
                float dist = vers.magnitude;
                if (dist < 1.9f) return;
                float avance = Mathf.Min(1.1f, dist - 1.75f);
                if (avance <= 0.05f) return;
                ancrage.transform.position +=
                    vers.normalized * avance;
                Debug.Log("[Portails Flyff] Seuil " + nom +
                          " avance de " + avance.ToString("0.00") +
                          " m vers " + spawnNom +
                          " (bas des marches, cercle visible).");
                return;
            }
        }

        // Cage d'ascenseur : l'ancrage est sous la cage, le
        // cercle y etait invisible (zoom Mines 2026-12-19).
        // Avancer le point visible vers le spawn jouable du
        // meme etage; cage, hook E et destinations intacts.
        static void DeplacerSeuilAscenseur(
            PointAncrageMonde ancrage)
        {
            PointAncrageMonde meilleur = null;
            float distMin = float.MaxValue;
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (a.Type != TypeAncrage.SpawnJoueur) continue;
                if (Mathf.Abs(a.transform.position.y
                              - ancrage.transform.position.y) > 3f)
                    continue;
                float d = Vector2.Distance(
                    new Vector2(a.transform.position.x,
                                a.transform.position.z),
                    new Vector2(ancrage.transform.position.x,
                                ancrage.transform.position.z));
                if (d < distMin) { distMin = d; meilleur = a; }
            }
            if (meilleur == null || distMin < 8f) return;
            Vector3 vers = meilleur.transform.position
                           - ancrage.transform.position;
            vers.y = 0f;
            ancrage.transform.position +=
                vers.normalized * 2.4f;
            Debug.Log("[Portails Flyff] Seuil ascenseur avance " +
                      "de 2,40 m vers " + meilleur.Nom +
                      " (cercle devant la cage).");
        }

        // Sol reel du seuil : terrain, plancher de mine ou
        // d'interieur le plus proche de l'ancrage, jamais un
        // toit ni un prop. Repli : hauteur de l'ancrage.
        static float HauteurSeuil(PointAncrageMonde ancrage)
        {
            Vector3 p = ancrage.transform.position;
            var hits = Physics.RaycastAll(
                new Vector3(p.x, p.y + 8f, p.z), Vector3.down, 20f,
                ~0, QueryTriggerInteraction.Ignore);
            float meilleur = float.NaN;
            float meilleurScore = float.MaxValue;
            foreach (var hit in hits)
            {
                if (hit.collider == null) continue;
                if (hit.transform == ancrage.transform
                    || hit.transform.IsChildOf(ancrage.transform))
                    continue;
                if (hit.point.y > p.y + 2f
                    || hit.point.y < p.y - 4f) continue;
                string n = (hit.collider.gameObject.name ?? "")
                    .ToLowerInvariant();
                bool sol = hit.collider is TerrainCollider
                    || n.Contains("terrain") || n.Contains("sol")
                    || n.Contains("plancher") || n.Contains("dalle")
                    || n.Contains("pave") || n.Contains("chemin")
                    || n.Contains("plateforme")
                    || n.Contains("ascenseur");
                float score = Mathf.Abs(hit.point.y - p.y)
                    + (sol ? 0f : 2.5f);
                if (score < meilleurScore)
                {
                    meilleurScore = score;
                    meilleur = hit.point.y;
                }
            }
            return float.IsNaN(meilleur) ? p.y : meilleur;
        }

        static void ReparierTriggerInterieur(
            PointAncrageMonde ancrage)
        {
            if (ancrage == null) return;
            ancrage.gameObject.SetActive(true);
            ancrage.enabled = true;
            var col = ancrage.GetComponent<BoxCollider>();
            if (col == null)
                col = ancrage.gameObject.AddComponent<BoxCollider>();
            col.enabled = true;
            col.isTrigger = true;
            // Seuil avance au bas des marches : volume plus
            // petit et recule vers la maison, pour que le
            // spawn_devant (1,75 m) reste franchement dehors
            // pendant que le cercle reste visible devant.
            col.size = new Vector3(2.2f, 3.2f, 2.2f);
            col.center = Vector3.up * 1.6f;
            string nom = ancrage.Nom ?? "";
            if (nom.StartsWith("portail_interieur_",
                    System.StringComparison.OrdinalIgnoreCase))
            {
                string spawnNom = "spawn_devant_" + nom.Substring(
                    "portail_interieur_".Length);
                foreach (var a in FindObjectsByType<
                             PointAncrageMonde>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
                {
                    if (a.Nom != spawnNom) continue;
                    Vector3 vers = a.transform.position
                                   - ancrage.transform.position;
                    vers.y = 0f;
                    if (vers.sqrMagnitude > 0.01f)
                        col.center += ancrage.transform
                            .InverseTransformDirection(
                                -vers.normalized * 0.45f);
                    break;
                }
            }
        }

        // Echelles des Mines : trigger aligne sur le cercle.
        // Ascenseurs : voyage par E seulement, le trigger de
        // marche reste desactive (regle du builder/pont T3) ;
        // le cercle + l'etiquette « Ascenseur (E) » montrent
        // le point sans transporter en marchant dedans.
        static void ReparierTriggerT3Existant(
            PointAncrageMonde ancrage, bool ascenseur)
        {
            if (ancrage == null) return;
            var transition =
                ancrage.GetComponent<TransitionEtageT3>();
            if (transition == null) return;
            ancrage.gameObject.SetActive(true);
            ancrage.enabled = true;
            transition.enabled = true;
            var col = ancrage.GetComponent<BoxCollider>();
            if (col == null)
                col = ancrage.gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(3.8f, 4f, 3.8f);
            col.center = Vector3.up * 2f;
            col.enabled = !ascenseur;
        }

        // Dave 2026-12-17 13 h 37 : « y'a pu de téléporteur ».
        // Le défilé remplace le rond visuel, jamais le trigger :
        // on réarme ici, au runtime, un volume invisible large
        // dans l'axe du chemin (7,5 m de large x 7 m de profond)
        // sur l'ancrage portail existant. Aucun renderer, aucun
        // rond au sol ; marcher dans le défilé déclenche la vraie
        // TransitionZoneT4 (destination/spawn/gate inchangés).
        static void ReparierTriggerPassageRocheux(
            PointAncrageMonde ancrage)
        {
            if (ancrage == null) return;
            ancrage.gameObject.SetActive(true);
            ancrage.enabled = true;
            var col = ancrage.GetComponent<BoxCollider>();
            if (col == null)
                col = ancrage.gameObject.AddComponent<BoxCollider>();
            col.enabled = true;
            col.isTrigger = true;
            col.size = new Vector3(5.2f, 4f, 5.2f);
            col.center = Vector3.up * 2f;
            var transition =
                ancrage.GetComponent<TransitionZoneT4>();
            if (transition == null)
                transition = ancrage.gameObject
                    .AddComponent<TransitionZoneT4>();
            transition.enabled = true;
            transition.zoneSource = ancrage.ZoneId;
            transition.zoneCible = ancrage.ZoneCible;
            transition.spawnCible = ancrage.SpawnCible;
            transition.gate = ancrage.Gate ?? "";
            if (!string.IsNullOrEmpty(transition.gate) &&
                string.IsNullOrEmpty(transition.messageRefus))
                transition.messageRefus =
                    "Le passage est scellé : ouvre d'abord la " +
                    "gate élémentaire (E, avec le bon accordage " +
                    "de forge).";
            Debug.Log("[Portails Z1] Trigger invisible réarmé " +
                      "dans le défilé " + ancrage.Nom + " -> " +
                      transition.zoneCible + " (spawn " +
                      transition.spawnCible + ").");
        }

        // Lot nuit 2026-12-17 : horizon de brume par biome,
        // aligne sur BlueprintNuitCartes20261217 (editeur).
        static Color BrumeHorizon(string sceneMinuscule)
        {
            if (sceneMinuscule.Contains("braise") ||
                sceneMinuscule.Contains("fournaise") ||
                sceneMinuscule.Contains("cendre"))
                return new Color(0.82f, 0.70f, 0.60f);
            if (sceneMinuscule.Contains("marais") ||
                sceneMinuscule.Contains("tourbiere") ||
                sceneMinuscule.Contains("voile"))
                return new Color(0.62f, 0.72f, 0.66f);
            if (sceneMinuscule.Contains("givre") ||
                sceneMinuscule.Contains("lac") ||
                sceneMinuscule.Contains("crevasse"))
                return new Color(0.72f, 0.80f, 0.90f);
            if (sceneMinuscule.Contains("coeur") ||
                sceneMinuscule.Contains("sanctuaire") ||
                sceneMinuscule.Contains("jardins"))
                return new Color(0.78f, 0.74f, 0.86f);
            if (sceneMinuscule.Contains("foret") ||
                sceneMinuscule.Contains("clairiere") ||
                sceneMinuscule.Contains("nid") ||
                sceneMinuscule.Contains("racines"))
                return new Color(0.70f, 0.80f, 0.72f);
            if (sceneMinuscule.Contains("pierres") ||
                sceneMinuscule.Contains("carriere") ||
                sceneMinuscule.Contains("tombe") ||
                sceneMinuscule.Contains("falaises"))
                return new Color(0.76f, 0.76f, 0.74f);
            return new Color(0.76f, 0.82f, 0.88f);
        }

        // Lot nuit 2026-12-17 : T1/T2/T3, le trigger du defile
        // n'etait rearme au runtime que pour T4. Ici on rearme
        // seulement une TransitionZoneT2 DEJA posee par les
        // builders (destination/spawn/gate/chargement jamais
        // touches, aucun teleporteur invente) + son volume
        // invisible si absent/desactive.
        static void ReparierTriggerT2Existant(
            PointAncrageMonde ancrage)
        {
            if (ancrage == null) return;
            var transition =
                ancrage.GetComponent<TransitionZoneT2>();
            if (transition == null) return;
            ancrage.gameObject.SetActive(true);
            ancrage.enabled = true;
            transition.enabled = true;
            var col = ancrage.GetComponent<BoxCollider>();
            if (col == null)
                col = ancrage.gameObject.AddComponent<BoxCollider>();
            col.enabled = true;
            col.isTrigger = true;
            col.size = new Vector3(5.2f, 4f, 5.2f);
            col.center = Vector3.up * 2f;
        }

        void Anneau(Transform parent, Sprite sprite, float diametre,
                    float y, Color couleur, float vitesseDeg,
                    int tri, float phase)
        {
            var pivot = new GameObject("Anneau sol anime");
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = new Vector3(0f, y, 0f);
            var go = new GameObject("Disque zone_disc");
            go.transform.SetParent(pivot.transform, false);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var rend = go.AddComponent<SpriteRenderer>();
            rend.sprite = sprite;
            rend.color = couleur;
            rend.sortingOrder = tri; // sol -20, personnages 10
            float unite = sprite.bounds.size.x;
            if (unite <= 0.01f) unite = 1f;
            // L'anneau dessine est une ellipse (alpha 252x187
            // dans un canevas 256) : compenser pour un cercle
            // au sol dont le diametre reel = diametre demande,
            // aligne sur le trigger carre de meme emprise.
            float echelle = diametre / (unite * 252f / 256f);
            go.transform.localScale = new Vector3(
                echelle, echelle * 252f / 187f, 1f);
            _anneaux.Add(new AnneauAnime
            {
                Tr = pivot.transform, Rend = rend,
                VitesseDeg = vitesseDeg, DiametreBase = diametre,
                Phase = phase, CouleurBase = couleur,
            });
        }

        void Motes(Transform parent, float rayon = 1.7f)
        {
            var go = new GameObject("Motes dorees du cercle");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * 0.15f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 2.4f;
            main.startSpeed = 0.55f;
            main.startSize = 0.09f;
            main.startColor = new Color(1f, 0.86f, 0.55f, 0.75f);
            main.maxParticles = 42;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 14f;
            var forme = ps.shape;
            forme.shapeType = ParticleSystemShapeType.Circle;
            forme.radius = rayon;
            forme.rotation = new Vector3(90f, 0f, 0f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.y = 0.55f;
            var rendu = go.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find(
                             "Universal Render Pipeline/Particles/Unlit")
                         ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                var mat = new Material(shader)
                {
                    name = "Motes cercle zone (runtime)",
                    color = new Color(1f, 0.86f, 0.55f, 0.75f),
                };
                var tex = Resources.Load<Sprite>(
                    "AubeliaPerso/fx/braise");
                if (tex != null)
                {
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex.texture);
                    else mat.mainTexture = tex.texture;
                }
                ConfigurerParticuleTransparenteURP(mat);
                rendu.sharedMaterial = mat;
            }
            rendu.sortingOrder = 7;
        }

        // Z1 seulement : poudreuse fine dans l'axe du defile,
        // jamais un rond au sol. La forme allongee suit le yaw
        // de l'ancrage, donc le chemin qui continue dans la roche.
        void MotesPassageRocheux(Transform parent)
        {
            var go = new GameObject("Poudreuse du passage rocheux");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * 0.22f;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 2.8f;
            main.startSpeed = 0.06f;
            main.startSize = 0.055f;
            main.startColor = new Color(0.82f, 0.91f, 1f, 0.42f);
            main.maxParticles = 36;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = ps.emission;
            emission.rateOverTime = 7f;
            var forme = ps.shape;
            forme.shapeType = ParticleSystemShapeType.Box;
            forme.scale = new Vector3(2.6f, 0.45f, 13f);
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.y = 0.16f;
            var rendu = go.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find(
                             "Universal Render Pipeline/Particles/Unlit")
                         ?? Shader.Find("Sprites/Default");
            if (shader != null)
            {
                var mat = new Material(shader)
                {
                    name = "Poudreuse passage rocheux (runtime)",
                    color = new Color(0.82f, 0.91f, 1f, 0.42f),
                };
                var tex = Resources.Load<Sprite>(
                    "AubeliaPerso/fx/braise");
                if (tex != null)
                {
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex.texture);
                    else mat.mainTexture = tex.texture;
                }
                ConfigurerParticuleTransparenteURP(mat);
                rendu.sharedMaterial = mat;
            }
            rendu.sortingOrder = 7;
            rendu.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static void ConfigurerParticuleTransparenteURP(Material mat)
        {
            if (mat == null) return;
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_SrcBlend"))
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend"))
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }

        void Etiquette(Transform parent, PointAncrageMonde ancrage,
                       float hauteur = 3.0f)
        {
            string cible = NomDestination(ancrage);
            if (string.IsNullOrEmpty(cible)) return;
            var go = new GameObject("Etiquette destination " + cible);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * hauteur;
            // Texte creme doux sur contour charbon chaud (contraste
            // doux Dave, jamais noir/blanc dur).
            Texte(go.transform, cible, Vector3.zero,
                  new Color(0.98f, 0.93f, 0.82f), 8);
            Texte(go.transform, cible, new Vector3(0.035f, -0.035f, 0.02f),
                  new Color(0.16f, 0.12f, 0.09f, 0.85f), 7);
            _etiquettes.Add(go.transform);
        }

        static void Texte(Transform parent, string texte,
                          Vector3 offset, Color couleur, int tri)
        {
            var go = new GameObject("Texte destination");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = offset;
            var tm = go.AddComponent<TextMesh>();
            tm.text = texte;
            tm.fontSize = 64;
            tm.characterSize = 0.04f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = couleur;
            var rend = go.GetComponent<MeshRenderer>();
            if (rend != null) rend.sortingOrder = tri;
        }

        static string NomDestination(PointAncrageMonde ancrage)
        {
            string nom = ancrage.Nom ?? "";
            if (nom.StartsWith("portail_ascenseur_",
                    System.StringComparison.OrdinalIgnoreCase))
                return "Ascenseur (E)";
            var etage = ancrage.GetComponent<TransitionEtageT3>();
            if (etage != null)
            {
                if (etage.zoneCible == "crypte")
                    return "Crypte de brume";
                if (etage.etageCible >= 1)
                    return "Mines — étage " + etage.etageCible;
            }
            return NomLisible(ancrage.ZoneCible);
        }

        static string NomLisible(string zoneId)
        {
            if (string.IsNullOrEmpty(zoneId)) return "";
            string z = zoneId.ToLowerInvariant();
            // Destinations précises d'abord : les tests génériques
            // ci-dessous affichaient « Val de Givre » sur les
            // portails Lac Miroir et Crevasse de Givre, et « Forêt »
            // sur Forêt profonde (tour Z1, 2026-12-17).
            if (z.Contains("interieur_auberge")) return "Auberge";
            if (z.Contains("interieur_forge")) return "Forge";
            if (z.Contains("interieur_taverne")) return "Taverne";
            if (z.Contains("interieur_musee")) return "Musée";
            if (z.Contains("interieur_mairie")) return "Mairie";
            if (z.Contains("interieur_maison")) return "Maison";
            if (z.Contains("clairiere_seve"))
                return "Clairière de Sève";
            if (z.Contains("nid_racines")) return "Nid des Racines";
            if (z.Contains("champs_cendre"))
                return "Champs de Cendre";
            if (z.Contains("fournaise"))
                return "Fournaise Ancienne";
            if (z.Contains("tourbieres"))
                return "Tourbières du Voile";
            if (z.Contains("voile_perdu")) return "Voile Perdu";
            if (z.Contains("carriere"))
                return "Carrière d'Adamantite";
            if (z.Contains("tombe")) return "Tombe du Tailleur";
            if (z.Contains("jardins")) return "Jardins d'Aurore";
            if (z.Contains("sanctuaire"))
                return "Sanctuaire des Sept";
            if (z.Contains("lac_miroir")) return "Lac Miroir";
            if (z.Contains("crevasse")) return "Crevasse de Givre";
            if (z.Contains("foret_profonde"))
                return "Forêt profonde";
            if (z.Contains("ville")) return "Ville d'Aubelia";
            if (z.Contains("abords")) return "Abords";
            if (z == "foret" || z.Contains("foret"))
                return "Forêt";
            if (z.Contains("falaise")) return "Falaises de brume";
            if (z.Contains("crypte")) return "Crypte de brume";
            if (z.Contains("mines")) return "Mines";
            if (z.Contains("hiver") || z.Contains("givre"))
                return "Val de Givre";
            if (z.Contains("braise") || z.Contains("cendre") ||
                z.Contains("fournaise")) return "Terres de braise";
            if (z.Contains("marais") || z.Contains("voile") ||
                z.Contains("tourbiere")) return "Marais de brume";
            if (z.Contains("pierre") || z.Contains("carriere") ||
                z.Contains("tombe")) return "Hautes-Pierres";
            if (z.Contains("coeur") || z.Contains("sanctuaire") ||
                z.Contains("jardins")) return "Cœur élémentaire";
            if (z.Contains("racine") || z.Contains("sève") ||
                z.Contains("seve") || z.Contains("clairiere"))
                return "Forêt profonde";
            return char.ToUpperInvariant(zoneId[0]) +
                   zoneId.Substring(1).Replace('_', ' ');
        }

        // Arche integree : masque le linteau/panneau droit du portail
        // seul, pose voussoirs + ailes de mur vers le paysage.
        void IntegrerArche(PointAncrageMonde ancrage,
                           Material matPierre)
        {
            Vector3 centre = ancrage.transform.position;
            float yaw = ancrage.transform.eulerAngles.y;
            // Chercher les piliers existants pres de l'ancrage pour
            // caler l'arche sur la vraie ouverture.
            float demiOuverture = 3.4f, hauteurPilier = 4.2f;
            bool pilierTrouve = false;
            foreach (var rend in FindObjectsByType<MeshRenderer>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                string n = rend.gameObject.name ?? "";
                Vector3 p = rend.transform.position;
                float distH = Vector2.Distance(
                    new Vector2(p.x, p.z), new Vector2(centre.x, centre.z));
                if (distH > 7f) continue;
                if (n.StartsWith("Dave",
                        System.StringComparison.OrdinalIgnoreCase))
                    continue; // placements de Dave : jamais touches
                string bas = n.ToLowerInvariant();
                if (bas.Contains("linteau") || bas.Contains("panneau"))
                {
                    // Porte seule dans le paysage : on retire la
                    // poutre droite, l'arche prend le relais.
                    if (p.y > centre.y + 3.2f) rend.enabled = false;
                    continue;
                }
                if (bas.Contains("pilier"))
                {
                    float cote = Mathf.Abs(Vector3.Dot(
                        p - centre,
                        Quaternion.Euler(0f, yaw, 0f) * Vector3.right));
                    if (cote > 1.5f && cote < 6f)
                    {
                        demiOuverture = Mathf.Max(demiOuverture, cote);
                        hauteurPilier = Mathf.Max(hauteurPilier,
                            rend.bounds.max.y - centre.y);
                        pilierTrouve = true;
                    }
                }
            }
            if (!pilierTrouve) return; // grotte/gate sans piliers : cercle seul

            var groupe = new GameObject(
                "Arche integree au decor — " + ancrage.Nom);
            groupe.transform.position = centre;
            groupe.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            float rayon = demiOuverture + 0.35f;
            float yBase = hauteurPilier - 0.55f;
            // Voussoirs : segments de pierre suivant l'arc.
            const int segments = 13;
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.Lerp(12f, 168f, i / (segments - 1f));
                float rad = a * Mathf.Deg2Rad;
                var pos = new Vector3(Mathf.Cos(rad) * rayon,
                                      yBase + Mathf.Sin(rad) * rayon * 0.45f,
                                      0f);
                Boite(groupe.transform, "Voussoir arche", pos,
                      new Vector3(1.05f, 0.72f, 1.05f), matPierre,
                      new Vector3(0f, 0f, a - 90f), false);
            }
            // Cle de voute + chaperon mousse olive.
            Boite(groupe.transform, "Cle de voute",
                  new Vector3(0f, yBase + rayon * 0.45f + 0.42f, 0f),
                  new Vector3(0.85f, 1.05f, 1.2f), matPierre,
                  Vector3.zero, false);
            var matMousse = new Material(matPierre)
            {
                name = "Mousse olive arche (runtime)",
                color = new Color(0.45f, 0.52f, 0.34f),
            };
            Boite(groupe.transform, "Chaperon mousse arche",
                  new Vector3(0f, yBase + rayon * 0.45f + 1.0f, 0f),
                  new Vector3(2.4f, 0.22f, 1.35f), matMousse,
                  Vector3.zero, false);
            // Ailes de mur angulees : relient les piliers au paysage
            // (plus de porte seule), hauteur decroissante, colliders
            // reels hors du chemin central.
            foreach (float cote in new[] { -1f, 1f })
                for (int i = 0; i < 3; i++)
                {
                    float x = cote * (demiOuverture + 1.15f + i * 1.85f);
                    float z = -(0.55f + i * 0.85f);
                    float h = Mathf.Max(1.1f,
                        hauteurPilier * 0.62f - i * 0.85f);
                    Boite(groupe.transform, "Aile de mur portail",
                          new Vector3(x, h * 0.5f - 0.25f, z),
                          new Vector3(2.0f, h + 0.5f, 0.85f),
                          matPierre,
                          new Vector3(0f, cote * (18f + i * 9f), 0f),
                          true);
                    Boite(groupe.transform, "Chaperon aile",
                          new Vector3(x, h + 0.02f, z),
                          new Vector3(2.15f, 0.18f, 1.0f), matMousse,
                          new Vector3(0f, cote * (18f + i * 9f), 0f),
                          false);
                }
        }

        // -------------------------------------- Forteresse de la ville
        // Ville intermediaire (Dave, 2026-12-16, lot 12) : ellipse
        // du plan unique PlanVilleVasteT1, centre (-2, 7), rayons
        // 56 x 52 m. Tous les batiments rapproches et l'entree des
        // Mines NE sont a l'interieur. Une seule ouverture : porte
        // sud sur la rue x=0, z=-45, avant les Abords (z=-60). Le
        // seuil d'ouverture est relatif a la porte du plan (avant :
        // -48 en dur, faux des que la porte bouge).
        void PoserForteresseVille(Transform parent, Material matPierre,
                                  Material matBois, Material matToit)
        {
            var groupe = new GameObject(
                "Forteresse ville — enceinte + porte sud (runtime)");
            groupe.transform.SetParent(parent, false);
            var centre = PlanVilleVasteT1.CentreForteresse;
            float rx = PlanVilleVasteT1.RayonForteresseX;
            float rz = PlanVilleVasteT1.RayonForteresseZ;
            const int segments = 120;
            var matMousse = new Material(matPierre)
            {
                name = "Mousse olive rempart (runtime)",
                color = new Color(0.45f, 0.52f, 0.34f),
            };
            for (int i = 0; i < segments; i++)
            {
                float a0 = i / (float)segments * Mathf.PI * 2f;
                float a1 = (i + 1) / (float)segments * Mathf.PI * 2f;
                var p0 = new Vector2(centre.x + Mathf.Cos(a0) * rx,
                                     centre.y + Mathf.Sin(a0) * rz);
                var p1 = new Vector2(centre.x + Mathf.Cos(a1) * rx,
                                     centre.y + Mathf.Sin(a1) * rz);
                var milieu = (p0 + p1) * 0.5f;
                // Ouverture unique : porte sud du plan (rue x=0).
                if (milieu.y < PlanVilleVasteT1.PorteSud.y + 5.9f
                    && Mathf.Abs(milieu.x) < 5.6f)
                    continue;
                float longueur = Vector2.Distance(p0, p1) + 0.25f;
                float yaw = -Mathf.Atan2(p1.y - p0.y, p1.x - p0.x)
                            * Mathf.Rad2Deg;
                float sol = HauteurSol(milieu.x, milieu.y);
                // Mur enterre de 2 m, sommet a +7 m, chemin de ronde.
                Boite(groupe.transform, "Rempart forteresse",
                      new Vector3(milieu.x, sol + 2.5f, milieu.y),
                      new Vector3(longueur, 9f, 1.7f), matPierre,
                      new Vector3(0f, yaw, 0f), true);
                Boite(groupe.transform, "Chemin de ronde",
                      new Vector3(milieu.x, sol + 7.12f, milieu.y),
                      new Vector3(longueur, 0.28f, 2.15f), matPierre,
                      new Vector3(0f, yaw, 0f), false);
                // Creneaux exterieurs.
                var dir = (p1 - p0).normalized;
                var normale = new Vector2(-dir.y, dir.x);
                if (Vector2.Dot(normale, milieu - centre) < 0f)
                    normale = -normale;
                for (int m = 0; m < 3; m++)
                {
                    var pm = Vector2.Lerp(p0, p1, (m + 0.5f) / 3f)
                             + normale * 0.82f;
                    Boite(groupe.transform, "Creneau rempart",
                          new Vector3(pm.x, sol + 7.75f, pm.y),
                          new Vector3(0.95f, 1.0f, 0.42f), matPierre,
                          new Vector3(0f, yaw, 0f), false);
                }
            }
            // Tours regulieres (jamais dans l'ouverture sud).
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) / 8f * Mathf.PI * 2f;
                var p = new Vector2(centre.x + Mathf.Cos(a) * rx,
                                    centre.y + Mathf.Sin(a) * rz);
                if (p.y < PlanVilleVasteT1.PorteSud.y + 5.9f
                    && Mathf.Abs(p.x) < 12f) continue;
                Tour(groupe.transform, p, matPierre, matToit, 2.7f, 10.5f);
            }
            // Porte sud : tours de garde, arche, battants ouverts.
            float zPorte = PlanVilleVasteT1.PorteSud.y;
            float solPorte = HauteurSol(0f, zPorte);
            Tour(groupe.transform, new Vector2(-7.2f, zPorte + 0.6f),
                 matPierre, matToit, 3.1f, 12f);
            Tour(groupe.transform, new Vector2(7.2f, zPorte + 0.6f),
                 matPierre, matToit, 3.1f, 12f);
            const int voussoirs = 15;
            for (int i = 0; i < voussoirs; i++)
            {
                float a = Mathf.Lerp(10f, 170f, i / (voussoirs - 1f));
                float rad = a * Mathf.Deg2Rad;
                Boite(groupe.transform, "Voussoir porte sud forteresse",
                      new Vector3(Mathf.Cos(rad) * 5.6f,
                                  solPorte + 5.6f +
                                  Mathf.Sin(rad) * 3.5f,
                                  zPorte),
                      new Vector3(1.35f, 0.95f, 2.0f), matPierre,
                      new Vector3(0f, 0f, a - 90f), false);
            }
            Boite(groupe.transform, "Chaperon mousse porte sud",
                  new Vector3(0f, solPorte + 9.85f, zPorte),
                  new Vector3(3.2f, 0.26f, 2.3f), matMousse,
                  Vector3.zero, false);
            // Battants bois ouverts vers l'interieur, chemin libre.
            foreach (float cote in new[] { -1f, 1f })
                Boite(groupe.transform, "Battant porte sud ouvert",
                      new Vector3(cote * 5.1f, solPorte + 2.6f,
                                  zPorte + 1.9f),
                      new Vector3(0.28f, 5.2f, 3.6f), matBois,
                      new Vector3(0f, cote * 14f, 0f), true);
            // Lanternes chaudes de la porte (emissif, sans lumiere :
            // perf RTX 3050, l'eclairage de scene fait le reste).
            var matLanterne = new Material(matBois)
            {
                name = "Lanterne porte sud (runtime)",
            };
            if (matLanterne.HasProperty("_EmissionColor"))
            {
                matLanterne.EnableKeyword("_EMISSION");
                matLanterne.SetColor("_EmissionColor",
                    new Color(1.5f, 0.95f, 0.42f));
            }
            foreach (float cote in new[] { -1f, 1f })
                Boite(groupe.transform, "Lanterne porte sud",
                      new Vector3(cote * 4.6f, solPorte + 4.7f,
                                  zPorte - 1.15f),
                      new Vector3(0.42f, 0.55f, 0.42f), matLanterne,
                      Vector3.zero, false);
            StaticBatchingUtility.Combine(groupe);
            Debug.Log("[Forteresse] Enceinte ville posee, porte sud " +
                      "unique a z=" + zPorte.ToString("0.0") + ".");
        }

        void Tour(Transform parent, Vector2 p, Material matPierre,
                  Material matToit, float rayon, float hauteur)
        {
            float sol = HauteurSol(p.x, p.y);
            var corps = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            corps.name = "Tour forteresse";
            corps.transform.SetParent(parent, false);
            corps.transform.position =
                new Vector3(p.x, sol + hauteur * 0.5f - 1f, p.y);
            corps.transform.localScale =
                new Vector3(rayon * 2f, hauteur * 0.5f + 1f, rayon * 2f);
            corps.GetComponent<MeshRenderer>().sharedMaterial = matPierre;
            // Couronne + toit conique assemble (mesh simple, materiau
            // toit existant de la scene).
            Boite(parent, "Couronne tour",
                  new Vector3(p.x, sol + hauteur + 0.15f, p.y),
                  new Vector3(rayon * 2.25f, 0.4f, rayon * 2.25f),
                  matPierre, new Vector3(0f, 45f, 0f), false);
            var toit = new GameObject("Toit conique tour forteresse");
            toit.transform.SetParent(parent, false);
            toit.transform.position =
                new Vector3(p.x, sol + hauteur + 0.3f, p.y);
            toit.AddComponent<MeshFilter>().sharedMesh =
                Cone(rayon * 1.22f, 2.7f, 14);
            toit.AddComponent<MeshRenderer>().sharedMaterial = matToit;
        }


        static Mesh Cone(float rayon, float hauteur, int segments)
        {
            var sommets = new List<Vector3>();
            var triangles = new List<int>();
            var uvs = new List<Vector2>();
            sommets.Add(new Vector3(0f, hauteur, 0f));
            uvs.Add(new Vector2(0.5f, 1f));
            for (int i = 0; i <= segments; i++)
            {
                float a = i / (float)segments * Mathf.PI * 2f;
                sommets.Add(new Vector3(Mathf.Cos(a) * rayon, 0f,
                                        Mathf.Sin(a) * rayon));
                uvs.Add(new Vector2(i / (float)segments, 0f));
            }
            for (int i = 1; i <= segments; i++)
            {
                triangles.Add(0); triangles.Add(i + 1); triangles.Add(i);
            }
            var mesh = new Mesh { name = "Cone toit tour (runtime)" };
            mesh.SetVertices(sommets);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---------------------------------------------------------- Outils
        static GameObject Boite(Transform parent, string nom,
                                Vector3 position, Vector3 taille,
                                Material materiau, Vector3 euler,
                                bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nom;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = taille;
            go.GetComponent<MeshRenderer>().sharedMaterial = materiau;
            if (!collider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
            }
            return go;
        }

        static float HauteurSol(float x, float z)
        {
            var hits = Physics.RaycastAll(
                new Vector3(x, 40f, z), Vector3.down, 90f,
                ~0, QueryTriggerInteraction.Ignore);
            float meilleur = float.NaN;
            foreach (var hit in hits)
            {
                // Sol seulement : terrain ou grande surface basse,
                // jamais un toit/arbre/rocher de decor.
                bool estTerrain =
                    hit.collider is TerrainCollider ||
                    hit.collider.gameObject.name
                        .IndexOf("terrain",
                            System.StringComparison.OrdinalIgnoreCase)
                        >= 0;
                if (estTerrain)
                    meilleur = float.IsNaN(meilleur)
                        ? hit.point.y
                        : Mathf.Min(meilleur, hit.point.y);
            }
            return float.IsNaN(meilleur) ? 0f : meilleur;
        }

        Material MateriauScene(string fragment1, string fragment2,
                               Color repli)
        {
            foreach (var rend in FindObjectsByType<MeshRenderer>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                var mat = rend.sharedMaterial;
                if (mat == null) continue;
                string n = mat.name ?? "";
                if (n.IndexOf(fragment1,
                        System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf(fragment2,
                        System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return mat;
            }
            var shader = Shader.Find(
                             "Universal Render Pipeline/Lit")
                         ?? Shader.Find("Standard");
            return new Material(shader)
            {
                name = "Repli " + fragment1 + " (runtime)",
                color = repli,
            };
        }
    }
}
