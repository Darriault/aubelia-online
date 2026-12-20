// Aubelia Online — Art P2 : gates élémentaires en volume (2026-12-15).
//
// Corrige le défaut P2 « gate-volume » (sprite dessiné planté au sol,
// face sud, barrières invisibles pleine carte). Le design reste les
// 6 frames dessinées existantes (glace/ronces/brume/rocher) : elles sont
// posées en 3 couches décalées en profondeur (parallaxe réelle en caméra
// basse, animation frame par frame conservée sur les 3 couches), flanquées
// de masses volumétriques existantes — rochers PolyHaven CC0 (teintés
// glace pour la gate de glace), buissons volumétriques Nature P1 pour
// ronces/brume — et les barrières du pocket Godot reçoivent des limites
// naturelles visibles (rochers/buissons espacés le long des rectangles,
// règle RO3 : limites naturelles plutôt que murs invisibles).
// À l'ouverture, GateAccordageT4 retire couches + volumes + barrières.
// Aucun design par code.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Aubelia.PortComplet.Monde.NatureP1.Editor;
using Aubelia.PortComplet.Monde.T1.Editor;

namespace Aubelia.PortComplet.Monde.ArtP2.Editor
{
    public static class GatesVolumesP2
    {
        const string RocherFbx =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx";

        /// <summary>Pose le volume de gate sous groupe (déjà positionné au
        /// sol). Retourne les rendus animés et les volumes à retirer.</summary>
        public static void PoserVolume(Transform groupe, string kind,
                                       Sprite[] frames, Material matRoche,
                                       out SpriteRenderer[] rendus,
                                       out GameObject[] volumes)
        {
            var listeRendus = new List<SpriteRenderer>();
            var listeVolumes = new List<GameObject>();

            // 3 couches de frames décalées : avant/arrière plus larges et
            // légèrement translucides, centre pleine et lisible. Glace =
            // pont/rivière gelée AU SOL (échelle Godot 0,42x0,24, ellipse
            // plate, bottes visibles dessus) ; autres kinds = obstacle
            // debout planté au sol (offset Godot -128).
            bool auSol = kind == "glace";
            float[] profondeurs = { -1.05f, 0f, 1.05f };
            float[] largeurs = { 8.8f, 7.5f, 8.8f };
            float[] alphas = { 0.82f, 1f, 0.82f };
            for (int i = 0; i < 3; i++)
            {
                var couche = new GameObject("Obstacle dessiné " + kind
                    + " couche " + (i + 1) + "/3 (frames existantes, volume"
                    + (auSol ? ", ellipse au sol" : "") + ")");
                couche.transform.SetParent(groupe, false);
                couche.transform.localPosition = auSol
                    ? new Vector3(0f, 0.07f + i * 0.06f, profondeurs[i] * 0.35f)
                    : new Vector3(0f, 2.2f, profondeurs[i]);
                if (auSol)
                    couche.transform.localRotation =
                        Quaternion.Euler(90f, 0f, 0f);
                var rendu = couche.AddComponent<SpriteRenderer>();
                rendu.sprite = frames != null && frames.Length > 0
                    ? frames[0] : null;
                rendu.color = new Color(1f, 1f, 1f, alphas[i]);
                rendu.shadowCastingMode = i == 1 && !auSol
                    ? ShadowCastingMode.On : ShadowCastingMode.Off;
                float largeurSprite = rendu.sprite != null
                    ? rendu.sprite.bounds.size.x : 1f;
                float echelle = largeurs[i] / Mathf.Max(0.1f, largeurSprite);
                couche.transform.localScale = auSol
                    ? new Vector3(echelle, echelle * 0.58f, echelle)
                    : Vector3.one * echelle;
                listeRendus.Add(rendu);
                listeVolumes.Add(couche);
            }

            // Masses latérales volumétriques : la gate a une épaisseur et
            // des flancs, on ne voit plus une carte de profil.
            bool vegetal = kind == "ronces" || kind == "brume";
            Material matGlace = kind == "glace"
                ? PaletteArtP2.Materiau("P2_GateGlaceRoche", "forge_mur",
                    Vector2.one, new Color(0.18f, 0.28f, 0.42f))
                : matRoche;
            int graine = kind.GetHashCode();
            foreach (float s in new[] { -1f, 1f })
            {
                for (int i = 0; i < 3; i++)
                {
                    float x = s * (4.3f + i * 1.55f);
                    float z = (i - 1) * 1.15f;
                    float taille = 3.6f - i * 0.75f;
                    GameObject masse;
                    if (vegetal)
                    {
                        masse = NatureVolumetriqueP1.Poser(groupe,
                            "Masse " + kind + " volumétrique (Nature P1)",
                            new Vector3(x, 0f, z), taille,
                            EspeceNatureP1.Buisson,
                            (graine + i * 47) % 360, 0.85f, graine + i * 13
                            + (s > 0 ? 100 : 0));
                    }
                    else
                    {
                        masse = OutilsPoseT1.ModeleExistant(groupe,
                            "Masse " + kind + " volumétrique (rocher "
                            + "PolyHaven existant)", RocherFbx,
                            new Vector3(x, -0.25f, z), taille,
                            (graine + i * 61) % 360,
                            kind == "glace" ? matGlace : matRoche);
                    }
                    if (masse != null) listeVolumes.Add(masse);
                }
                // Couronne : une masse haute au centre-arrière casse la
                // silhouette rectangulaire du sprite.
                var couronne = OutilsPoseT1.ModeleExistant(groupe,
                    "Couronne de gate " + kind + " (rocher existant)",
                    RocherFbx, new Vector3(s * 2.6f, 2.9f, 1.25f), 2.6f,
                    (graine + (s > 0 ? 31 : 97)) % 360,
                    kind == "glace" ? matGlace : matRoche);
                if (couronne != null) listeVolumes.Add(couronne);
            }

            rendus = listeRendus.ToArray();
            volumes = listeVolumes.ToArray();
        }

        /// <summary>Limites naturelles visibles le long d'une barrière du
        /// pocket (rochers ou buissons espacés, colliders réels) : le
        /// joueur voit pourquoi il ne passe pas. Plafonné pour la perf.</summary>
        public static GameObject[] PoserLimitesNaturelles(
            Transform parent, string kind, Vector4 barriere,
            System.Func<float, float, float> hauteur, Material matRoche)
        {
            var poses = new List<GameObject>();
            bool vegetal = kind == "ronces" || kind == "brume";
            float largeur = Mathf.Max(barriere.z, 0.8f);
            float profondeur = Mathf.Max(barriere.w, 0.8f);
            bool leLongX = largeur >= profondeur;
            float longueur = leLongX ? largeur : profondeur;
            int n = Mathf.Clamp(Mathf.RoundToInt(longueur / 4.2f), 1, 14);
            int graine = kind.GetHashCode() + (int)(barriere.x * 10f);
            for (int i = 0; i < n; i++)
            {
                float t = n == 1 ? 0.5f : i / (float)(n - 1);
                float x = barriere.x + (leLongX
                    ? (t - 0.5f) * (largeur - 1.5f) : 0f);
                float z = barriere.y + (leLongX
                    ? 0f : (t - 0.5f) * (profondeur - 1.5f));
                float y = hauteur(x, z);
                GameObject masse;
                if (vegetal)
                {
                    masse = NatureVolumetriqueP1.Poser(parent,
                        "Limite naturelle " + kind + " (buisson "
                        + "volumétrique, barrière lisible)",
                        new Vector3(x, y, z), 2.3f + (i % 3) * 0.45f,
                        EspeceNatureP1.Buisson, (graine + i * 53) % 360,
                        0.95f, graine + i * 7);
                }
                else
                {
                    masse = OutilsPoseT1.ModeleExistant(parent,
                        "Limite naturelle " + kind + " (rocher existant, "
                        + "barrière lisible)", RocherFbx,
                        new Vector3(x, y - 0.3f, z), 2.9f + (i % 3) * 0.6f,
                        (graine + i * 71) % 360, matRoche);
                }
                if (masse != null) poses.Add(masse);
            }
            return poses.ToArray();
        }
    }
}
