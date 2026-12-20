// Aubelia Online — PERF RTX 3050 (2026-12-16, local, aucun
// transfert). Audit textures/import + snapshot scene, a executer
// plus tard sur le PC de Dave dans Unity (Unity absent de la VM :
// aucun Play, aucun fps pretendu ici). Detail et plan Profiler :
// Docs/perf-rtx3050-20261216.md.
//
// Regles : lecture seule par defaut ; l'application import ne
// touche QUE les textures 3D (Default/NormalMap) : mipmaps on,
// compression Compressed, aniso >= 4. Jamais de baisse de
// maxTextureSize (sols HQ 2K pleins en Moyen, regle Dave),
// jamais les sprites/UI (type Sprite intouche).
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aubelia.PortComplet.Monde.PerfLod.Editor
{
    public static class AuditPerfRtx3050
    {
        [MenuItem("Aubelia/Perf LOD/Rapport textures RTX 3050 (lecture seule)")]
        public static void RapportTextures()
        {
            var lignes = new List<string>();
            int total = 0, npot = 0, plus2048 = 0, ressources = 0;
            int sansMip3D = 0, nonCompresse3D = 0;
            double vramBc7Mo = 0;
            var grosses = new List<(long px, string ligne)>();
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D"))
            {
                string chemin = AssetDatabase.GUIDToAssetPath(guid);
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
                if (tex == null) continue;
                total++;
                bool pot = (tex.width & (tex.width - 1)) == 0
                        && (tex.height & (tex.height - 1)) == 0;
                if (!pot) npot++;
                if (tex.width > 2048 || tex.height > 2048) plus2048++;
                if (chemin.Contains("/Resources/")) ressources++;
                long px = (long)tex.width * tex.height;
                vramBc7Mo += px * 1.333 / (1024.0 * 1024.0); // BC7 ~1 o/px + mips
                var imp = AssetImporter.GetAtPath(chemin) as TextureImporter;
                bool est3D = imp != null
                    && (imp.textureType == TextureImporterType.Default
                     || imp.textureType == TextureImporterType.NormalMap);
                if (est3D && !imp.mipmapEnabled) sansMip3D++;
                if (est3D && imp.textureCompression
                        == TextureImporterCompression.Uncompressed)
                    nonCompresse3D++;
                if (tex.width >= 1024 || tex.height >= 1024)
                    grosses.Add((px, tex.width + "x" + tex.height
                        + (pot ? "" : " NPOT") + " " + chemin));
            }
            grosses.Sort((a, b) => b.px.CompareTo(a.px));
            var sb = new StringBuilder();
            sb.AppendLine("[Perf RTX 3050] Textures : " + total
                + " | NPOT " + npot + " | >2048 " + plus2048
                + " | dans Resources " + ressources
                + " | 3D sans mip " + sansMip3D
                + " | 3D non compressees " + nonCompresse3D);
            sb.AppendLine("VRAM estimee si TOUT resident (BC7+mips) : ~"
                + vramBc7Mo.ToString("0") + " Mo"
                + " (budget resident par zone : 450-700 Mo, une zone a la fois)");
            sb.AppendLine("Plus grosses textures (>=1024) :");
            for (int i = 0; i < grosses.Count && i < 30; i++)
                sb.AppendLine("  " + grosses[i].ligne);
            Debug.Log(sb.ToString());
        }

        [MenuItem("Aubelia/Perf LOD/Appliquer import textures 3D sur (mip+compression+aniso4)")]
        public static void AppliquerImportSur()
        {
            if (!EditorUtility.DisplayDialog("Perf RTX 3050",
                "Appliquer aux textures 3D seulement (Default/NormalMap) :\n"
                + "- mipmaps actives\n- compression Compressed\n"
                + "- aniso au moins 4\n\n"
                + "Aucune baisse de resolution, sprites/UI intouches.\n"
                + "Reimport des seules textures modifiees.",
                "Appliquer", "Annuler"))
                return;
            int modifiees = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D"))
            {
                string chemin = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(chemin) as TextureImporter;
                if (imp == null) continue;
                if (imp.textureType != TextureImporterType.Default
                    && imp.textureType != TextureImporterType.NormalMap)
                    continue;
                bool change = false;
                if (!imp.mipmapEnabled) { imp.mipmapEnabled = true; change = true; }
                if (imp.textureCompression
                        == TextureImporterCompression.Uncompressed)
                { imp.textureCompression
                      = TextureImporterCompression.Compressed; change = true; }
                if (imp.anisoLevel < 4) { imp.anisoLevel = 4; change = true; }
                if (change) { imp.SaveAndReimport(); modifiees++; }
            }
            Debug.Log("[Perf RTX 3050] Import textures 3D : "
                + modifiees + " texture(s) modifiee(s) et reimportee(s).");
        }

        [MenuItem("Aubelia/Perf LOD/Snapshot scene (lumieres/particules/skinned/ombres)")]
        public static void SnapshotScene()
        {
            int lumieres = 0, lumieresOmbre = 0;
            foreach (var l in Object.FindObjectsByType<Light>(
                         FindObjectsSortMode.None))
            {
                if (!l.isActiveAndEnabled) continue;
                lumieres++;
                if (l.shadows != LightShadows.None) lumieresOmbre++;
            }
            int particules = 0, maxParticules = 0;
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(
                         FindObjectsSortMode.None))
            {
                if (!ps.gameObject.activeInHierarchy) continue;
                particules++;
                maxParticules += ps.main.maxParticles;
            }
            int skinned = Object.FindObjectsByType<SkinnedMeshRenderer>(
                FindObjectsSortMode.None).Length;
            int sprites = Object.FindObjectsByType<SpriteRenderer>(
                FindObjectsSortMode.None).Length;
            int lanceursOmbre = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(
                         FindObjectsSortMode.None))
                if (r.gameObject.activeInHierarchy
                    && r.shadowCastingMode != ShadowCastingMode.Off)
                    lanceursOmbre++;
            Debug.Log("[Perf RTX 3050] Snapshot scene : lumieres "
                + lumieres + " (avec ombres " + lumieresOmbre
                + ", cible 1 directionnelle) | systemes particules "
                + particules + " maxParticles cumule " + maxParticules
                + " (budget zone 2000-7000 vivantes) | skinned "
                + skinned + " | sprites " + sprites
                + " | lanceurs d'ombre " + lanceursOmbre
                + ". Completer par Auditer la scene ouverte + Profiler Play.");
        }
    }
}
