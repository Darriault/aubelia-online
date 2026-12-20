// Aubelia Online — T2 Intégration, validateur éditeur (2026-12-15).
// Menu Aubelia > T2 > Valider intégration T2 en scène : contrôle la
// scène ouverte (zone détectée par ses ancrages) + le graphe complet
// (transitions, tables packs/donneurs contre DonneesAncragesT2,
// BuildSettings). Contrôle éditeur seulement, pas un Play Mode.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Gameplay.T2Quetes;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.Monde.T2;
using Aubelia.PortComplet.PhysiqueAudio.T2;

namespace Aubelia.PortComplet.IntegrationT2.Editor
{
    public static class ValiderIntegrationT2
    {
        [MenuItem("Aubelia/T2/Valider intégration T2 en scène")]
        public static void Valider()
        {
            int erreurs = 0;
            void Exiger(bool condition, string message)
            {
                if (!condition)
                {
                    Debug.LogError("[T2/Intégration] " + message);
                    erreurs++;
                }
            }

            // Graphe : chaque portail vise un spawn connu, chaque
            // ancrage de pack/donneur des directeurs existe en données.
            foreach (string zone in new[] { "foret", "falaises", "crypte" })
            {
                foreach (string nom in DirecteurCombatT2.AncragesAttendus(zone))
                    Exiger(DonneesAncragesT2.Existe(zone, nom),
                           "pack sans ancrage Monde : " + zone + "/" + nom);
                foreach (string nom in DirecteurQuetesT2.AncragesAttendus(zone))
                    Exiger(DonneesAncragesT2.Existe(zone, nom),
                           "donneur sans ancrage Monde : " + zone + "/" + nom);
                foreach (var a in DonneesAncragesT2.PourZone(zone))
                {
                    if (a.Type != TypeAncrage.Portail) continue;
                    string scene = DonneesAncragesT2.ScenePourZone(a.ZoneCible);
                    if (!string.IsNullOrEmpty(scene))
                        Exiger(Application.CanStreamedLevelBeLoaded(scene),
                               "scène cible hors BuildSettings : " + scene +
                               " (portail " + zone + "/" + a.Nom + ")");
                }
            }
            foreach (string chemin in new[]
                     {
                         ConstruireT1VilleAbords.CheminScene,
                         DonneesAncragesT2.SceneForet,
                         DonneesAncragesT2.SceneFalaises,
                         DonneesAncragesT2.SceneCrypte,
                     })
            {
                bool presente = false;
                foreach (var s in EditorBuildSettings.scenes)
                    if (s.path == chemin && s.enabled) presente = true;
                Exiger(presente, "BuildSettings sans " + chemin +
                                 " (relancer le builder T2 complet).");
            }

            // Scène ouverte : zone détectée par les ancrages présents.
            var presents = new HashSet<string>();
            string zoneScene = "";
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
            {
                presents.Add(a.ZoneId + "/" + a.Nom);
                if (a.ZoneId == "foret" || a.ZoneId == "falaises" ||
                    a.ZoneId == "crypte")
                    zoneScene = a.ZoneId;
            }
            if (zoneScene.Length > 0)
            {
                foreach (var a in DonneesAncragesT2.PourZone(zoneScene))
                    Exiger(presents.Contains(zoneScene + "/" + a.Nom),
                           "ancrage absent en scène : " + zoneScene +
                           "/" + a.Nom);
                Exiger(presents.Contains(zoneScene + "/spawn_joueur"),
                       "alias spawn_joueur absent (pose intégration).");
                Exiger(Object.FindFirstObjectByType<AssembleurT1>() != null,
                       "AssembleurT1 absent.");
                Exiger(Object.FindFirstObjectByType<AssembleurT2>() != null,
                       "AssembleurT2 absent.");
                var bootstrap2 = Object.FindFirstObjectByType<BootstrapT2Combat>();
                Exiger(bootstrap2 != null, "BootstrapT2Combat absent.");
                if (bootstrap2 != null)
                    Exiger(!bootstrap2.PoserPnj && !bootstrap2.PoserForet &&
                           !bootstrap2.PoserFalaises && !bootstrap2.PoserCrypte,
                           "BootstrapT2Combat doit rester extension seule " +
                           "(packs/PNJ par les directeurs d'intégration).");
                Exiger(Object.FindFirstObjectByType<DirecteurCombatT2>() != null,
                       "DirecteurCombatT2 absent.");
                Exiger(Object.FindFirstObjectByType<DirecteurQuetesT2>() != null,
                       "DirecteurQuetesT2 absent.");
                var pont = Object.FindFirstObjectByType<PontEvenementsT2>();
                Exiger(pont != null && pont.modeComplet &&
                       pont.zoneId == zoneScene,
                       "PontEvenementsT2 absent ou mal configuré.");
                Exiger(Object.FindFirstObjectByType<DirecteurAudioT2>() != null,
                       "DirecteurAudioT2 absent.");
                Exiger(Object.FindFirstObjectByType<CameraRig>() != null,
                       "CameraRig absent (caméra basse).");
                if (zoneScene == "foret")
                    Exiger(Object.FindFirstObjectByType<RiviereForetT2>() != null,
                           "RiviereForetT2 absente.");
                if (zoneScene == "falaises")
                    Exiger(Object.FindFirstObjectByType<FalaisesT2>() != null,
                           "FalaisesT2 absent.");
                if (zoneScene == "crypte")
                    Exiger(Object.FindFirstObjectByType<ZoneBrumeT2>() != null,
                           "ZoneBrumeT2 crypte absente.");
                foreach (var t in Object.FindObjectsByType<TransitionZoneT2>(
                             FindObjectsSortMode.None))
                    Exiger(!t.chargerSceneAutomatiquement,
                           "transition " + t.zoneSource + "->" + t.zoneCible +
                           " en chargement auto (le pont doit tenir " +
                           "spawn + sauvegarde).");
            }
            else
            {
                // Scène ville ou autre : racine additive attendue si T1.
                if (presents.Count > 0)
                {
                    Exiger(Object.FindFirstObjectByType<AssembleurT2>() != null,
                           "AssembleurT2 absent de la scène ville " +
                           "(relancer le builder T2 complet).");
                    var pont = Object.FindFirstObjectByType<PontEvenementsT2>();
                    Exiger(pont != null && !pont.modeComplet,
                           "Pont ville additif absent.");
                }
                else Debug.Log("[T2/Intégration] Aucun ancrage en scène : " +
                               "validation du graphe seulement.");
            }

            Debug.Log("[T2/Intégration] Validation : " + erreurs +
                      " erreur(s), zone scène « " +
                      (zoneScene.Length > 0 ? zoneScene : "ville/autre") +
                      " », " + presents.Count +
                      " ancrages. Contrôle éditeur, pas un Play Mode.");
        }
    }
}
