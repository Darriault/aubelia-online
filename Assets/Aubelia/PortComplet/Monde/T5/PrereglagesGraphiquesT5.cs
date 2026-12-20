// Aubelia Online — T5 Monde/Perf/Durcissement : préréglages
// graphiques joueur (absents avant T5 : ReglagesAubelia ne
// gérait que la caméra). Quatre niveaux, défaut = Moyen
// calibré RTX 3050 / 1080p / 60 fps (machine de Dave).
// V11 (2026-12-17) : QualitySettings.shadowDistance /
// shadowResolution / antiAliasing sont des NO-OP en URP —
// les écrire donnait l'illusion du réglage. Appliquer règle
// maintenant l'asset URP COURANT au runtime (shadowDistance,
// cascades, shadowmap, MSAA, renderScale) et le NOMME dans le
// log : en Play éditeur, muter l'asset partagé persiste après
// l'arrêt (c'est nommé, pas silencieux) ; en build, runtime
// seulement. QualitySettings ne garde que ce qui agit encore
// (mipmaps, anisotropique, lodBias, vsync). Choix persisté en
// PlayerPrefs, clé séparée de la caméra et de la sauvegarde.
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
// CS0104 (2026-12-17) : ShadowResolution existe dans
// UnityEngine (Low/Medium/High/VeryHigh, celui voulu ici)
// ET dans UnityEngine.Rendering.Universal (résolutions
// numériques _256.._4096). Alias explicite = plus d'ambiguïté.
using ShadowResolution = UnityEngine.ShadowResolution;

namespace Aubelia.PortComplet.Monde.T5
{
    public sealed class PrereglageGraphiqueT5
    {
        public string Nom;
        public string Description;
        public int TextureMipmapLimite;   // 0 = pleine résolution
        public int Anisotropique;         // 1/2/4/8/16
        public float OmbresDistanceM;
        public ShadowResolution OmbresResolution;
        public float LodBias;
        public int AntiAliasing;          // MSAA asset URP (1/2/4/8)
        public float RenderScaleUrp;      // renderScale asset URP
        public int CascadesOmbre;         // shadowCascadeCount URP
        public int ShadowmapResolution;   // mainLightShadowmapResolution
        public int FpsPlafond;            // -1 = illimité
        public bool VSync;
    }

    public static class PrereglagesGraphiquesT5
    {
        public const int Faible = 0;
        public const int Moyen = 1;    // défaut RTX 3050 1080p
        public const int Eleve = 2;
        public const int Ultra = 3;
        public const int ParDefaut = Moyen;

        const string Cle = "Aubelia.Reglages.GraphiquesPreset";

        public static readonly PrereglageGraphiqueT5[] Tous =
        {
            new PrereglageGraphiqueT5 {
                Nom = "Faible",
                Description = "Fluidité d'abord : textures un " +
                    "cran sous le HQ, ombres courtes, rendu " +
                    "0,85x. ATTENTION pop-in : LOD bias 0,7, le " +
                    "décor lointain peut apparaître en " +
                    "approchant (contraire au « tout doit " +
                    "s'afficher » de Dave) — seulement si le " +
                    "Moyen ne tient pas 60 fps.",
                TextureMipmapLimite = 1, Anisotropique = 2,
                OmbresDistanceM = 45f,
                OmbresResolution = ShadowResolution.Low,
                LodBias = 0.7f, AntiAliasing = 1,
                RenderScaleUrp = 0.85f, CascadesOmbre = 1,
                ShadowmapResolution = 1024, FpsPlafond = 60,
                VSync = true },
            new PrereglageGraphiqueT5 {
                Nom = "Moyen (RTX 3050)",
                Description = "Défaut Aubelia : sols HQ 2K " +
                    "pleins, ombres 70 m, 1080p 60 fps visés " +
                    "sur la machine de Dave.",
                TextureMipmapLimite = 0, Anisotropique = 4,
                OmbresDistanceM = 70f,
                OmbresResolution = ShadowResolution.Medium,
                // Dave 2026-12-17 : tout doit s'afficher dans la
                // carte, pas apparaitre a cote du joueur. Le
                // budget reste tenu par les seuils LOD Z1 et les
                // ombres courtes, pas par du pop-in visible.
                LodBias = 1.6f, AntiAliasing = 2,
                RenderScaleUrp = 1.0f, CascadesOmbre = 2,
                ShadowmapResolution = 2048, FpsPlafond = 60,
                VSync = true },
            new PrereglageGraphiqueT5 {
                Nom = "Élevé",
                Description = "Ombres 100 m plus nettes, LOD " +
                    "lointain, MSAA 4x ; plafond 120 fps pour " +
                    "l'écran 120 Hz si le Moyen tient 60.",
                TextureMipmapLimite = 0, Anisotropique = 8,
                OmbresDistanceM = 100f,
                OmbresResolution = ShadowResolution.High,
                // V11 : Élevé >= Moyen partout (avant LOD bias
                // 1,4 < 1,6 du Moyen : plus de pop-in en Élevé).
                LodBias = 2.0f, AntiAliasing = 4,
                RenderScaleUrp = 1.0f, CascadesOmbre = 4,
                ShadowmapResolution = 4096, FpsPlafond = 120,
                VSync = false },
            new PrereglageGraphiqueT5 {
                Nom = "Ultra",
                Description = "Tout au maximum, captures et " +
                    "machines fortes ; pas la cible RTX 3050.",
                TextureMipmapLimite = 0, Anisotropique = 16,
                OmbresDistanceM = 140f,
                OmbresResolution = ShadowResolution.VeryHigh,
                LodBias = 2.5f, AntiAliasing = 4,
                RenderScaleUrp = 1.15f, CascadesOmbre = 4,
                ShadowmapResolution = 4096, FpsPlafond = -1,
                VSync = false },
        };

        public static event Action<int> Change;

        public static int Actuel =>
            Mathf.Clamp(PlayerPrefs.GetInt(Cle, ParDefaut),
                        0, Tous.Length - 1);

        /// <summary>Applique et persiste le préréglage : asset
        /// URP courant réglé au runtime et nommé dans le log
        /// (en Play éditeur la mutation d'asset persiste après
        /// l'arrêt — assumé et nommé, jamais silencieux).</summary>
        public static PrereglageGraphiqueT5 Appliquer(int preset)
        {
            preset = Mathf.Clamp(preset, 0, Tous.Length - 1);
            var p = Tous[preset];
            QualitySettings.globalTextureMipmapLimit =
                p.TextureMipmapLimite;
            QualitySettings.anisotropicFiltering =
                p.Anisotropique <= 1 ? AnisotropicFiltering.Disable
                : p.Anisotropique >= 16
                    ? AnisotropicFiltering.ForceEnable
                    : AnisotropicFiltering.Enable;
            // shadowDistance/shadowResolution/antiAliasing de
            // QualitySettings : no-op URP, retirés (v11).
            QualitySettings.lodBias = p.LodBias;
            QualitySettings.vSyncCount = p.VSync ? 1 : 0;
            Application.targetFrameRate = p.FpsPlafond;

            var urp = GraphicsSettings.currentRenderPipeline
                      as UniversalRenderPipelineAsset
                  ?? QualitySettings.renderPipeline
                      as UniversalRenderPipelineAsset;
            if (urp != null)
            {
                urp.shadowDistance = p.OmbresDistanceM;
                urp.shadowCascadeCount = p.CascadesOmbre;
                urp.mainLightShadowmapResolution =
                    p.ShadowmapResolution;
                urp.msaaSampleCount = p.AntiAliasing;
                urp.renderScale = p.RenderScaleUrp;
                Debug.Log("[Graphiques] Préréglage " + p.Nom +
                    " appliqué à l'asset URP courant « " + urp.name +
                    " » (runtime ; en Play éditeur l'asset partagé " +
                    "garde ces valeurs après l'arrêt) : ombres " +
                    p.OmbresDistanceM + " m, cascades " +
                    p.CascadesOmbre + ", shadowmap " +
                    p.ShadowmapResolution + ", MSAA " +
                    p.AntiAliasing + ", renderScale " +
                    p.RenderScaleUrp + ", LOD bias " + p.LodBias +
                    (preset == Faible
                        ? ". Faible = pop-in LOD assumé." : "."));
            }
            else
                Debug.LogWarning("[Graphiques] Aucun asset URP " +
                    "courant : préréglage " + p.Nom + " appliqué " +
                    "sans ombres/MSAA/renderScale (pipeline " +
                    "non-URP ou non assigné).");
            PlayerPrefs.SetInt(Cle, preset);
            PlayerPrefs.Save();
            Change?.Invoke(preset);
            return p;
        }

        /// <summary>À appeler au démarrage (menu accueil /
        /// bootstrap intégration T5) avant la première scène.</summary>
        public static void AppliquerSauvegarde() =>
            Appliquer(Actuel);
    }
}
