// Aubelia Online — Intégration art (2026-12-15, local). Voir
// PortailsInterieursArt.cs pour la couture complète.
using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;

namespace Aubelia.PortComplet.IntegrationArt
{
    /// <summary>Scanner runtime : à chaque scène chargée, branche
    /// les portails intérieurs présents. Créé une fois au démarrage
    /// (aucune pose builder requise, tranche T1 incluse).</summary>
    public sealed class ScannerPortailsInterieursArt : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(
            RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Installer()
        {
            var go = new GameObject(
                "Intégration art — scanner portails intérieurs");
            DontDestroyOnLoad(go);
            go.AddComponent<ScannerPortailsInterieursArt>();
        }

        void OnEnable()
        {
            SceneManager.sceneLoaded += SurSceneChargee;
            PortailsInterieursArt.BrancherPortailsScene();
        }

        void OnDisable()
            => SceneManager.sceneLoaded -= SurSceneChargee;

        void SurSceneChargee(Scene scene, LoadSceneMode mode)
            => PortailsInterieursArt.BrancherPortailsScene();
    }
}
