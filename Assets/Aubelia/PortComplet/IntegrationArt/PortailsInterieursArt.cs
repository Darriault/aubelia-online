// Aubelia Online — Intégration art (2026-12-15, local, aucun
// transfert). Couture nommée par Art P2 : « le chargement de scène
// sur ces portails (et les spawns retour en ville) appartient au
// lot intégration ». Ici, et seulement ici :
//   ville portail_interieur_auberge/forge (ancrages Art P2 posés par
//     ConstruirePlaceVilleT1) -> InterieurAuberge/InterieurForge,
//     spawn_entree_auberge/forge (face à la salle, hors trigger de
//     sortie : aucun rebond) ;
//   intérieur portail_sortie_ville -> T1VilleAbords,
//     spawn_devant_auberge/forge (ancrages ajoutés par
//     ConstruirePlaceVilleT1, 2,8 m au sud du portail, hors trigger).
// Le spawn en attente est consommé par PontEvenementsT1 à
// l'initialisation (avant la position sauvée, qui appartient à
// l'autre scène) ; la zone sauvée devient interieur_* / zone_fontaine
// et PontEvenementsT2 (ville) renvoie dans l'intérieur si la partie
// a été sauvée dedans. Sauvegarde avant de quitter : le pont T1
// sauvegarde position/zone courantes via le coordinateur quand il
// est branché (même contrat que les transitions T2).
// Branchement des triggers : scanner runtime (sceneLoaded) qui pose
// PortailInterieurArt sur les ancrages portail des intérieurs dans
// TOUTE scène (tranche T1 seule incluse, sans dépendre du builder
// jeu complet). Aucun design ni son par code : son de porte réel
// ui_porte existant. Unity absent de la VM : aucun Play prétendu.
using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.Audio;
using Aubelia.PortComplet.Monde;

namespace Aubelia.PortComplet.IntegrationArt
{
    public static class PortailsInterieursArt
    {
        public const string SceneAuberge = "InterieurAuberge";
        public const string SceneForge = "InterieurForge";
        public const string SceneTaverne = "InterieurTaverne";
        public const string SceneMusee = "InterieurMusee";
        public const string SceneMairie = "InterieurMairie";
        public const string SceneMaison = "InterieurMaison";
        public const string SceneVille = "T1VilleAbords";
        public const string CheminSceneAuberge =
            "Assets/Scenes/PortComplet/InterieurAuberge.unity";
        public const string CheminSceneForge =
            "Assets/Scenes/PortComplet/InterieurForge.unity";
        public const string CheminSceneTaverne =
            "Assets/Scenes/PortComplet/InterieurTaverne.unity";
        public const string CheminSceneMusee =
            "Assets/Scenes/PortComplet/InterieurMusee.unity";
        public const string CheminSceneMairie =
            "Assets/Scenes/PortComplet/InterieurMairie.unity";
        public const string CheminSceneMaison =
            "Assets/Scenes/PortComplet/InterieurMaison.unity";

        static string _zoneEnAttente = "";
        static string _spawnEnAttente = "";
        static string _sceneEnAttente = "";
        static float _dernierChargement = -100f;
        static string _sceneArriveeExplicite = "";
        static float _heureArriveeExplicite = -100f;

        /// <summary>Arrivée explicite récente par un portail
        /// intérieur dans cette scène : elle prime sur la zone
        /// sauvée (sortir d'un intérieur en ville ne doit jamais
        /// renvoyer en forêt parce que la sauvegarde disait foret,
        /// défaut prouvé en Play taverne 2026-12-16).</summary>
        public static bool ArriveeExpliciteRecente(string sceneActuelle)
            => _sceneArriveeExplicite == sceneActuelle
               && Time.time - _heureArriveeExplicite < 60f;

        /// <summary>Nom de scène Unity pour une zone intérieur/ville
        /// ("" = zone hors couture intérieurs, jamais un chargement
        /// cassé).</summary>
        public static string ScenePourZone(string zoneId)
        {
            switch (zoneId)
            {
                case "interieur_auberge": return SceneAuberge;
                case "interieur_forge": return SceneForge;
                case "interieur_taverne": return SceneTaverne;
                case "interieur_musee": return SceneMusee;
                case "interieur_mairie": return SceneMairie;
                case "interieur_maison": return SceneMaison;
                case "ville": return SceneVille;
                default: return "";
            }
        }

        /// <summary>Spawn d'entrée d'un intérieur (continuité
        /// sauvegarde dedans -> retour par l'entrée, jamais dans un
        /// meuble).</summary>
        public static string SpawnEntree(string zoneId)
        {
            switch (zoneId)
            {
                case "interieur_auberge": return "spawn_entree_auberge";
                case "interieur_forge": return "spawn_entree_forge";
                case "interieur_taverne": return "spawn_entree_taverne";
                case "interieur_musee": return "spawn_entree_musee";
                case "interieur_mairie": return "spawn_entree_mairie";
                case "interieur_maison": return "spawn_entree_maison";
                default: return "";
            }
        }

        /// <summary>Zone de sauvegarde/quête après arrivée : les
        /// intérieurs gardent leur id (continuité PontT2), le retour
        /// ville retombe sur la place (déclencheurs de zone T1
        /// reprennent la main).</summary>
        public static string ZoneApresArrivee(string zoneCible)
            => zoneCible == "ville" ? "zone_fontaine" : zoneCible;

        public static bool EstPortailInterieur(PointAncrageMonde a)
        {
            if (a == null || a.Type != TypeAncrage.Portail) return false;
            return a.Nom == "portail_interieur_auberge"
                || a.Nom == "portail_interieur_forge"
                || a.Nom == "portail_interieur_taverne"
                || a.Nom == "portail_interieur_musee"
                || a.Nom == "portail_interieur_mairie"
                || a.Nom == "portail_interieur_maison"
                || a.Nom == "portail_sortie_ville";
        }

        /// <summary>Pose PortailInterieurArt sur les ancrages portail
        /// intérieurs de la scène ouverte (idempotent). Retourne le
        /// nombre de portails branchés.</summary>
        public static int BrancherPortailsScene()
        {
            int branches = 0;
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
            {
                if (!EstPortailInterieur(a)) continue;
                var portail = a.GetComponent<PortailInterieurArt>()
                    ?? a.gameObject.AddComponent<PortailInterieurArt>();
                portail.zoneSource = a.ZoneId;
                portail.zoneCible = a.ZoneCible;
                portail.spawnCible = a.SpawnCible;
                if (a.GetComponent<Collider>() == null)
                {
                    var col = a.gameObject.AddComponent<BoxCollider>();
                    col.isTrigger = true;
                    col.size = new Vector3(2.4f, 3.2f, 1.6f);
                    col.center = Vector3.up * 1.6f;
                }
                branches++;
            }
            return branches;
        }

        /// <summary>Charge la scène cible et mémorise le spawn
        /// d'arrivée (consommé par PontEvenementsT1). Refuse propre
        /// si la scène n'est pas aux BuildSettings : message nommant
        /// le builder, aucun chargement cassé, joueur sur place.</summary>
        public static bool DemanderChargement(string zoneCible,
                                              string spawnCible)
        {
            if (Time.time - _dernierChargement < 1.5f) return false;
            string scene = ScenePourZone(zoneCible);
            if (string.IsNullOrEmpty(scene)
                || string.IsNullOrEmpty(spawnCible))
            {
                Debug.LogError("[Intégration art] Portail intérieur "
                    + "sans cible valide : " + zoneCible + "/"
                    + spawnCible + " (ancrage à corriger).");
                return false;
            }
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError("[Intégration art] Scène " + scene
                    + " absente des BuildSettings : relancer Aubelia "
                    + "> T5 > Construire jeu complet T1-T5 jouable "
                    + "(intérieurs Art P2 inclus) ou Aubelia > Art P2 "
                    + "> 8. Construire les 6 intérieurs.");
                AubeliaAudio.Ui("ui_erreur", 0.7f);
                return false;
            }
            _dernierChargement = Time.time;
            _sceneArriveeExplicite = scene;
            _heureArriveeExplicite = Time.time;
            _zoneEnAttente = zoneCible;
            _spawnEnAttente = spawnCible;
            _sceneEnAttente = scene;
            AubeliaAudio.Ui("ui_porte", 0.8f); // porte réelle existante
            Debug.Log("[Intégration art] Portail intérieur -> "
                      + zoneCible + " (spawn " + spawnCible + ")");
            SceneManager.LoadScene(scene);
            return true;
        }

        /// <summary>Spawn d'arrivée pour la scène qui vient de se
        /// charger (une seule consommation, PontEvenementsT1).</summary>
        public static bool ConsommerEnAttente(string sceneActuelle,
                                              out string zoneCible,
                                              out string spawnCible)
        {
            zoneCible = _zoneEnAttente;
            spawnCible = _spawnEnAttente;
            if (string.IsNullOrEmpty(_sceneEnAttente)
                || _sceneEnAttente != sceneActuelle)
                return false;
            _zoneEnAttente = "";
            _spawnEnAttente = "";
            _sceneEnAttente = "";
            return true;
        }
    }
}
