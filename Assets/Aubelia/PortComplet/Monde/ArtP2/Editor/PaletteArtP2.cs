// Aubelia Online — Art P2 : palette intérieurs/supports/gates (2026-12-15).
//
// Aucun design par code : matériaux sur les images générées du lot
// (Textures/, découpées des 3 atlas par Outils/decouper_art_p2.py,
// références cible Corepunk + intérieurs Godot) et sur les jeux PBR
// existants de TexturesRealistes. Le code ne fait que poser/ancrer.
// Contraste doux, saturation contenue (mesurée dans le script).
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Aubelia.PortComplet.Monde.ArtP2.Editor
{
    public static class PaletteArtP2
    {
        public const string Dossier = "Assets/Aubelia/PortComplet/Monde/ArtP2";
        public const string DossierTextures = Dossier + "/Textures/";

        public static Texture2D Charger(string fichier)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(
                DossierTextures + fichier + ".png");
            if (t == null)
                Debug.LogWarning("[ArtP2] Texture manquante : " + fichier
                                 + " (relancer Outils/decouper_art_p2.py)");
            return t;
        }

        /// <summary>Matériau URP Lit sur une image du lot (tuilage monde).</summary>
        public static Material Materiau(string nom, string fichier,
                                        Vector2 tuilage,
                                        Color emission = default(Color),
                                        bool alphaClip = false)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit")
                         ?? Shader.Find("Standard");
            var m = new Material(shader) { name = nom, enableInstancing = true };
            var texture = Charger(fichier);
            m.SetTexture("_BaseMap", texture);
            m.SetTextureScale("_BaseMap", tuilage);
            m.SetColor("_BaseColor", new Color(0.92f, 0.88f, 0.82f));
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.14f);
            m.SetFloat("_Cull", 0f);
            if (alphaClip)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.42f);
                m.EnableKeyword("_ALPHATEST_ON");
            }
            if (emission.maxColorComponent > 0f)
            {
                m.EnableKeyword("_EMISSION");
                if (texture != null) m.SetTexture("_EmissionMap", texture);
                m.SetColor("_EmissionColor", emission);
            }
            string dossier = Dossier + "/Materiaux";
            Directory.CreateDirectory(dossier);
            string chemin = dossier + "/" + nom + ".mat";
            // Reutiliser l'asset existant (meme GUID) : DeleteAsset
            // detruisait le materiau deja reference en scene -> magenta
            // (chemins/anneaux T1, capture Dave 2026-12-15 17 h 41).
            var existant = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (existant != null)
            {
                EditorUtility.CopySerialized(m, existant);
                EditorUtility.SetDirty(existant);
                UnityEngine.Object.DestroyImmediate(m);
                return existant;
            }
            AssetDatabase.CreateAsset(m, chemin);
            return m;
        }

        /// <summary>Panneau image posé (quad) : le design vient de l'image,
        /// le quad n'est qu'un support d'ancrage, comme les panneaux T4.</summary>
        public static GameObject Panneau(Transform parent, string nom,
                                         Vector3 position, float yawDeg,
                                         float largeur, float hauteur,
                                         Material materiau, bool collider = false)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = nom;
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.position = position;
            // Quad Unity : face +Z ; yaw 180 = face sud (caméra basse).
            quad.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            quad.transform.localScale = new Vector3(largeur, hauteur, 1f);
            var rendu = quad.GetComponent<MeshRenderer>();
            rendu.sharedMaterial = materiau;
            rendu.shadowCastingMode = ShadowCastingMode.Off;
            rendu.receiveShadows = true;
            if (collider)
            {
                var col = quad.AddComponent<BoxCollider>();
                col.size = new Vector3(1f, 1f, 0.08f);
            }
            return quad;
        }

        /// <summary>Lumière chaude ponctuelle sans ombres (perf RTX 3050).</summary>
        public static void LumiereChaude(Transform parent, string nom,
                                         Vector3 position, Color couleur,
                                         float intensite, float portee)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var lumiere = go.AddComponent<Light>();
            lumiere.type = LightType.Point;
            lumiere.color = couleur;
            lumiere.intensity = intensite;
            lumiere.range = portee;
            lumiere.shadows = LightShadows.None;
        }
    }
}
