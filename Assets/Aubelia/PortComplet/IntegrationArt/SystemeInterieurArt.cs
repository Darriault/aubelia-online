// Aubelia Online — Intégration art (2026-12-15, local). Système
// runtime des scènes intérieures Art P2 (auberge/forge), posé par
// le builder jeu complet (PoseSystemesInterieursArt) avec le socle
// T1 (Assembleur/Bootstrap joueur seul/Pont/DirecteurAudio) :
//   - corps PNJ Art P0 à l'ancrage intérieur (aubergiste derrière
//     le comptoir = ancre de style, Bram près de l'enclume),
//     interaction E par le pont T1 existant (mêmes ids de quête
//     que dehors : un seul donneur, deux lieux) ;
//   - portails de sortie branchés (scanner runtime aussi) ;
//   - ambiance (2026-12-16, tranche audio intérieurs) : CE système
//     est le propriétaire unique des émetteurs intérieurs, clips
//     réels existants seulement (CREDITS-AUDIO.md, aucun clip
//     inventé) : auberge/taverne = amb_feu au foyer + murmures
//     amb_marche (foule réelle CC0) bas au comptoir/bar, musique
//     auberge Teller of the Tales (CC BY) ; forge = amb_forge
//     (vrai forgeron, enclume dans l'enregistrement) sur poi_forge,
//     pas de musique par-dessus ; musée = calme musique auberge
//     seule (aucun foyer ni foule honnête à poser) ; mairie/maison
//     = musique calme + amb_feu cheminée bas. DirecteurAudioT1/T5
//     ne posent ni musique ni émetteur en scène Interieur* (fini
//     les doublons et les warnings d'ancres T5 absentes dedans),
//     nappes extérieures (oiseaux/vent/grillons) étouffées par les
//     murs, AudioListener unique garanti.
// Aucun design ni son par code. Unity absent : aucun Play prétendu.
using UnityEngine;
using Aubelia.Audio;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.IntegrationT1;
using Aubelia.PortComplet.IntegrationT2;

namespace Aubelia.PortComplet.IntegrationArt
{
    public sealed class SystemeInterieurArt : MonoBehaviour
    {
        [Tooltip("interieur_* (builder Art P2, 6 intérieurs Godot).")]
        public string zoneId = "interieur_auberge";

        bool _pnjPose;
        bool _cadragePose;
        
        void Start()
        {
            PortailsInterieursArt.BrancherPortailsScene();
            AssurerAudioListenerUnique();
            InstallerAmbianceInterieur();
            // Zone réelle pour minimap/quêtes (capture Play
            // 2026-12-16 : « foret » affiché dans l'auberge, défaut
            // hérité des ponts T1/T2 posés par le socle).
            PoserZonePonts();
        }

        void Update()
        {
            // Ponts créés par les assembleurs runtime, parfois après
            // Start, et leur initialisation repose la zone sauvée
            // (« foret ») après nous : imposer la zone de la scène
            // chaque frame tant qu'elle diffère.
            PoserZonePonts();
            if (!_cadragePose)
            {
                var rig = FindFirstObjectByType<CameraRig>();
                if (rig != null && rig.target != null)
                {
                    _cadragePose = true;
                    rig.AppliquerCadrageInterieur();
                    rig.CadrerYawInitial(0f); // face à la salle, porte au dos
                }
            }
            if (_pnjPose) return;
            var joueur = FindFirstObjectByType<JoueurT1>();
            if (joueur == null) return; // Bootstrap pas encore passé
            _pnjPose = true;
            // Les ponts peuvent naître après Start (assembleurs
            // runtime) : reposer la zone quand le joueur existe.
            PoserZonePonts();
            PoserPnjInterieur(joueur);
        }

        // ------------------------------------------------ Ambiance
        // Table par intérieur : (clip réel existant, ancrage, volume,
        // min, max). Volumes sous ceux de la carte extérieure : une
        // pièce de 10-14 m, pas une place. Murmures = amb_marche
        // (foule de marché réelle, CC0 Sadiquecat) très bas et
        // localisé au comptoir/bar : réutilisation honnête nommée,
        // aucun clip de taverne dédié n'existe dans la banque.
        (string clip, string ancrage, float volume, float min,
         float max)[] EmetteursDeLaZone()
        {
            switch (zoneId)
            {
                case "interieur_forge":
                    return new[]
                    {
                        ("amb_forge", "poi_forge", 0.85f, 2f, 18f),
                    };
                case "interieur_taverne":
                    return new[]
                    {
                        ("amb_feu", "poi_salon", 0.5f, 1.5f, 14f),
                        ("amb_marche", "poi_bar", 0.16f, 3f, 15f),
                    };
                case "interieur_musee":
                    return new (string, string, float, float, float)[0];
                case "interieur_mairie":
                case "interieur_maison":
                    return new[]
                    {
                        ("amb_feu", "poi_cheminee", 0.38f, 1.5f, 12f),
                    };
                default: // auberge
                    return new[]
                    {
                        ("amb_feu", "poi_cheminee", 0.5f, 1.5f, 14f),
                        ("amb_marche", "pnj_aubergiste", 0.13f, 3f, 14f),
                    };
            }
        }

        void InstallerAmbianceInterieur()
        {
            // Musique : forge silencieuse (le foyer/enclume réels
            // portent la pièce), autres intérieurs = auberge calme.
            // DirecteurAudioT5 pose le même contexte corrigé : le
            // moteur singleton ignore un SetMusic identique, aucun
            // double fondu.
            AubeliaAudio.SetMusic(
                zoneId == "interieur_forge"
                    ? MusicState.Aucune : MusicState.Auberge, 2.5f);
            // Dehors étouffé par les murs (oiseaux/vent/grillons).
            AubeliaAudio.SetInteriorFactor(0.12f);

            int poses = 0;
            foreach (var (clipNom, ancrageNom, volume, min, max)
                     in EmetteursDeLaZone())
            {
                Transform ancrage = null;
                foreach (var a in FindObjectsByType<PointAncrageMonde>(
                             FindObjectsSortMode.None))
                    if (a.Nom == ancrageNom && a.ZoneId == zoneId)
                        ancrage = a.transform;
                var clip = AubeliaAudio.Engine.Get(clipNom);
                if (ancrage == null || clip == null)
                {
                    Debug.LogError("[Audio intérieur] " + zoneId
                        + " : émetteur " + clipNom + " @ " + ancrageNom
                        + " impossible (ancrage/clip absent) — "
                        + "relancer le builder intérieurs Art P2.");
                    continue;
                }
                // Anti-doublon : une boucle du même clip déjà posée
                // à moins de 1 m (ancien directeur) suffit.
                bool doublon = false;
                foreach (var s in FindObjectsByType<AudioSource>(
                             FindObjectsSortMode.None))
                    if (s.loop && s.clip == clip
                        && Vector3.Distance(s.transform.position,
                                            ancrage.position) < 1f)
                        doublon = true;
                if (doublon)
                {
                    Debug.Log("[Audio intérieur] " + zoneId + " : "
                        + clipNom + " déjà en boucle @ " + ancrageNom
                        + ", doublon évité.");
                    poses++;
                    continue;
                }
                var go = new GameObject("EmetteurInterieur_" + clipNom
                                        + "_" + ancrageNom);
                go.transform.SetParent(ancrage, false);
                go.transform.localPosition = Vector3.up * 0.9f;
                var source = go.AddComponent<AudioSource>();
                source.clip = clip;
                source.loop = true;
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.minDistance = min;
                source.maxDistance = max;
                source.volume = volume;
                source.dopplerLevel = 0f;
                source.spread = 60f;
                source.Play();
                poses++;
                Debug.Log("[Audio intérieur] " + zoneId + " : "
                    + clipNom + " @ " + ancrageNom + " vol "
                    + volume.ToString("0.00") + " (" + min + "-"
                    + max + " m).");
            }
            Debug.Log("[Audio intérieur] " + zoneId + " : " + poses
                + " émetteur(s) réel(s), musique "
                + (zoneId == "interieur_forge"
                    ? "aucune (forge seule)" : "auberge calme")
                + ", nappes extérieures x0,12.");
        }

        void OnDestroy() => AubeliaAudio.SetInteriorFactor(1f);

        // Un seul AudioListener actif : celui de la MainCamera si
        // présent, sinon le premier ; les autres sont désactivés
        // (pas détruits : placements builder intacts). Aucun =
        // posé sur la MainCamera (sinon intérieur muet + spam).
        static void AssurerAudioListenerUnique()
        {
            var listeners = FindObjectsByType<AudioListener>(
                FindObjectsSortMode.None);
            AudioListener garde = null;
            foreach (var l in listeners)
                if (l.gameObject.CompareTag("MainCamera"))
                    garde = l;
            if (garde == null && listeners.Length > 0)
                garde = listeners[0];
            if (garde == null)
            {
                var cam = Camera.main;
                if (cam != null)
                {
                    garde = cam.gameObject.AddComponent<AudioListener>();
                    Debug.LogWarning("[Audio intérieur] Aucun "
                        + "AudioListener en scène : posé sur la "
                        + "MainCamera.");
                }
                else
                {
                    Debug.LogError("[Audio intérieur] Ni "
                        + "AudioListener ni MainCamera : intérieur "
                        + "muet (défaut nommé).");
                    return;
                }
            }
            int coupes = 0;
            foreach (var l in listeners)
                if (l != garde && l.enabled)
                {
                    l.enabled = false;
                    coupes++;
                }
            garde.enabled = true;
            if (coupes > 0)
                Debug.Log("[Audio intérieur] AudioListener unique : "
                    + garde.gameObject.name + " (" + coupes
                    + " doublon(s) désactivé(s)).");
        }

        bool PoserZonePonts()
        {
            var pontT1 = FindFirstObjectByType<PontEvenementsT1>();
            if (pontT1 != null) pontT1.DefinirZoneActuelle(zoneId);
            var pontT2 = FindFirstObjectByType<PontEvenementsT2>();
            if (pontT2 != null) pontT2.zoneId = zoneId;
            // La minimap T1 lit CoordinateurT1.Joueur.ZoneId, pas le
            // pont : sans ceci elle affiche la zone sauvée
            // (« foret ») dans l'auberge (capture 2026-12-16).
            var coord = FindFirstObjectByType<CoordinateurT1>();
            if (coord != null && coord.Joueur.ZoneId != zoneId)
                coord.Joueur.ZoneId = zoneId;
            return pontT1 != null && pontT2 != null;
        }

        // PNJ par intérieur : donneurs du registre quand ils existent
        // (même id dedans/dehors), sinon définition d'ambiance sur un
        // dossier sprite Art P0 existant (tavernier, voyageur,
        // habitante, bibliothécaire en clerc des archives).
        (DefinitionPnjT1 def, string ancrage)[] PnjDeLaZone()
        {
            DefinitionPnjT1 Ambiance(string id, string nom, string role,
                                     string dossier, float hauteur)
                => new DefinitionPnjT1
                {
                    Id = id, NomAffiche = nom, Role = role,
                    AncrageMonde = "", ZoneId = zoneId,
                    DossierSprite = dossier, Hauteur = hauteur,
                };
            switch (zoneId)
            {
                case "interieur_forge":
                    return new[] { (RegistrePnjT1.ParId("bram_forgeron"),
                                    "pnj_forgeron") };
                case "interieur_taverne":
                    return new[]
                    {
                        (Ambiance("tavernier", "Le tavernier",
                                  "La Chope Dorée, rumeurs", "tavernier",
                                  1.82f), "pnj_tavernier"),
                        (RegistrePnjT1.ParId("marchand"), "pnj_marchand"),
                        (Ambiance("voyageur", "Le voyageur",
                                  "Client de la taverne", "voyageur",
                                  1.78f), "pnj_voyageur"),
                    };
                case "interieur_musee":
                    return new[] { (RegistrePnjT1.ParId("conservateur"),
                                    "pnj_conservateur") };
                case "interieur_mairie":
                    return new[]
                    {
                        (Ambiance("clerc_archives", "Le clerc des archives",
                                  "Registres de la mairie", "bibliothecaire",
                                  1.72f), "pnj_clerc"),
                    };
                case "interieur_maison":
                    return new[]
                    {
                        (Ambiance("habitante", "L'habitante",
                                  "Maison de la rue ouest", "habitante",
                                  1.68f), "pnj_habitante"),
                    };
                default:
                    return new[] { (RegistrePnjT1.ParId("aubergiste"),
                                    "pnj_aubergiste") };
            }
        }

        void PoserPnjInterieur(JoueurT1 joueur)
        {
            foreach (var (def, ancrageNom) in PnjDeLaZone())
            {
                Transform ancrage = null;
                foreach (var a in FindObjectsByType<PointAncrageMonde>(
                             FindObjectsSortMode.None))
                    if (a.Nom == ancrageNom && a.ZoneId == zoneId)
                        ancrage = a.transform;
                if (def == null || ancrage == null)
                {
                    Debug.LogError("[Intégration art] PNJ intérieur "
                        + "introuvable : " + (def?.Id ?? "?") + " @ "
                        + ancrageNom + " (" + zoneId
                        + ") — relancer le builder intérieurs Art P2.");
                    continue;
                }
                var go = new GameObject("PNJ_" + def.Id + " (intérieur)");
                go.transform.position = ancrage.position;
                go.transform.rotation = ancrage.rotation;
                go.AddComponent<DirectionalSpriteAnimator>();
                go.AddComponent<PnjT1>().Initialiser(def, joueur);
                Debug.Log("[Intégration art] " + def.NomAffiche
                          + " posé à " + ancrageNom + " (" + zoneId
                          + ", corps sprite Art P0).");
            }
        }
    }
}
