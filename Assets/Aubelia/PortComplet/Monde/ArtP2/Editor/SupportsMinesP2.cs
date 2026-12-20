// Aubelia Online — Art P2 : supports des Mines (2026-12-15).
//
// Corrige le défaut P2 « supports-mines » (rails/wagonnet/échelles/cage/
// leviers en boîtes de repli, wagonnet sur sol plat). Le visuel vient des
// images du lot (atlas supports Mines : flanc wagonnet riveté, roue fer,
// voie ballastée, échelle, cage, levier) + modèles PolyHaven CC0 existants
// (rocher minerai, tonneau, caisse) + PBR planches/pierre existants.
// Le code ne fait qu'assembler/ancrer ces designs sur des supports :
// ballast image au sol + rails métal en profil (semelle + champignon) sur
// traverses, wagonnet ouvert chargé de minerai sur roues image, échelle
// image + montants/barreaux réels + plateforme/poulie, cage image sur
// 4 faces + cadre/poulie/contrepoids, levier image + manche réel.
// Aucun design par code, aucun son par code.
using UnityEngine;
using UnityEngine.Rendering;
using Aubelia.PortComplet.Monde.T1.Editor;

namespace Aubelia.PortComplet.Monde.ArtP2.Editor
{
    public static class SupportsMinesP2
    {
        const string RocherFbx =
            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx";

        static Material _wagonnet, _roue, _echelle, _cage, _levier;

        static void AssurerMateriaux()
        {
            if (_wagonnet != null) return;
            _wagonnet = PaletteArtP2.Materiau("P2_MinesWagonnet",
                "mines_wagonnet", Vector2.one);
            _roue = PaletteArtP2.Materiau("P2_MinesRoue",
                "mines_roue_alpha", Vector2.one, default(Color), true);
            _echelle = PaletteArtP2.Materiau("P2_MinesEchelle",
                "mines_echelle", Vector2.one);
            _cage = PaletteArtP2.Materiau("P2_MinesCage",
                "mines_cage", Vector2.one);
            _levier = PaletteArtP2.Materiau("P2_MinesLevier",
                "mines_levier", Vector2.one);
        }

        /// <summary>Voie ballastée (image rails tuilée au sol) + rails métal
        /// en profil sur traverses + butoir + wagonnet ouvert chargé.</summary>
        public static void PoserRailsWagonnet(
            Transform parent, Vector2 centre, Vector2 dir, Vector2 cote,
            float yawDeg, float longueur, Material matBoisSombre,
            Material matMetal, Material matMinerai)
        {
            AssurerMateriaux();
            var groupe = new GameObject("Voie de mine Art P2 (ballast image "
                                        + "+ rails profil + wagonnet)");
            groupe.transform.SetParent(parent, false);
            groupe.transform.position = new Vector3(centre.x, 0f, centre.y);
            groupe.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            Transform g = groupe.transform;

            // Ballast + traverses + rails dessinés (image mines_rails,
            // tuilée le long de la voie), posé au sol, jamais flottant.
            var matRails = PaletteArtP2.Materiau("P2_MinesRails",
                "mines_rails", new Vector2(1f, longueur / 2.7f));
            var ballast = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ballast.name = "Ballast et voie (image mines_rails tuilée)";
            Object.DestroyImmediate(ballast.GetComponent<Collider>());
            ballast.transform.SetParent(g, false);
            ballast.transform.localPosition = Vector3.up * 0.045f;
            ballast.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ballast.transform.localScale = new Vector3(2.7f, longueur, 1f);
            var renduBallast = ballast.GetComponent<MeshRenderer>();
            renduBallast.sharedMaterial = matRails;
            renduBallast.shadowCastingMode = ShadowCastingMode.Off;
            renduBallast.receiveShadows = true;

            // Rails réels en profil par-dessus l'image : semelle large +
            // champignon étroit, écartement 1,1 m (roues du wagonnet).
            foreach (float s in new[] { -0.55f, 0.55f })
            {
                var semelle = OutilsPoseT1.Boite(g, "Semelle de rail (métal)",
                    Vector3.zero, new Vector3(0.24f, 0.05f, longueur),
                    matMetal, 0f, 0f, false);
                semelle.transform.localPosition = new Vector3(s, 0.13f, 0f);
                var champignon = OutilsPoseT1.Boite(g,
                    "Champignon de rail (métal poli par les roues)",
                    Vector3.zero, new Vector3(0.11f, 0.13f, longueur),
                    matMetal, 0f, 0f, false);
                champignon.transform.localPosition = new Vector3(s, 0.22f, 0f);
            }
            // Traverses réelles en relief, légère variation déterministe.
            int traverses = Mathf.Max(4, Mathf.RoundToInt(longueur / 1.05f));
            for (int i = 0; i < traverses; i++)
            {
                float z = (i / (float)(traverses - 1) - 0.5f) * (longueur - 0.6f);
                var traverse = OutilsPoseT1.Boite(g,
                    "Traverse de voie (planches sombres)", Vector3.zero,
                    new Vector3(1.85f, 0.1f, 0.36f), matBoisSombre,
                    Mathf.Sin(i * 12.9898f) * 2.2f, 0f, false);
                traverse.transform.localPosition =
                    new Vector3(Mathf.Sin(i * 78.233f) * 0.05f, 0.08f, z);
            }
            // Butoir en bout de voie (poutre + équerres) : la voie finit
            // pour une raison lisible, pas dans le vide.
            float zBout = -longueur / 2f + 0.45f;
            foreach (float s in new[] { -0.55f, 0.55f })
            {
                var montant = OutilsPoseT1.Boite(g, "Montant de butoir (bois)",
                    Vector3.zero, new Vector3(0.22f, 0.85f, 0.22f),
                    matBoisSombre, 0f, -18f);
                montant.transform.localPosition = new Vector3(s, 0.42f, zBout);
            }
            var poutre = OutilsPoseT1.Boite(g, "Poutre de butoir (bois)",
                Vector3.zero, new Vector3(1.7f, 0.3f, 0.24f), matBoisSombre);
            poutre.transform.localPosition = new Vector3(0f, 0.72f, zBout + 0.14f);

            PoserWagonnet(g, longueur * 0.28f, matBoisSombre, matMetal,
                          matMinerai);
        }

        static void PoserWagonnet(Transform voie, float z, Material matBoisSombre,
                                  Material matMetal, Material matMinerai)
        {
            var wagon = new GameObject("Wagonnet de mine Art P2 (flancs "
                                       + "image rivetés, chargé de minerai)");
            wagon.transform.SetParent(voie, false);
            wagon.transform.localPosition = new Vector3(0f, 0f, z);
            Transform w = wagon.transform;

            // Caisse ouverte : fond + 4 parois, flancs longs en image
            // wagonnet (rivets/ferrures dessinés), bouts en planches.
            var fond = OutilsPoseT1.Boite(w, "Fond de wagonnet (planches)",
                Vector3.zero, new Vector3(1.45f, 0.14f, 2.15f), matBoisSombre);
            fond.transform.localPosition = Vector3.up * 0.52f;
            foreach (float s in new[] { -1f, 1f })
            {
                var paroi = OutilsPoseT1.Boite(w, "Paroi de wagonnet (planches)",
                    Vector3.zero, new Vector3(0.1f, 0.85f, 2.15f), matBoisSombre);
                paroi.transform.localPosition = new Vector3(s * 0.7f, 0.98f, 0f);
                var flanc = PaletteArtP2.Panneau(w,
                    "Flanc wagonnet (image rivetée Art P2)", Vector3.zero,
                    s > 0 ? 90f : -90f, 2.15f, 0.92f, _wagonnet);
                flanc.transform.localPosition = new Vector3(s * 0.76f, 1.0f, 0f);
                var bout = OutilsPoseT1.Boite(w, "Bout de wagonnet (planches)",
                    Vector3.zero, new Vector3(1.45f, 0.85f, 0.1f), matBoisSombre);
                bout.transform.localPosition = new Vector3(0f, 0.98f, s * 1.05f);
            }
            // Rebord fer + châssis + attelage.
            foreach (float s in new[] { -1f, 1f })
            {
                var rebord = OutilsPoseT1.Boite(w, "Rebord de wagonnet (fer)",
                    Vector3.zero, new Vector3(0.16f, 0.09f, 2.25f), matMetal,
                    0f, 0f, false);
                rebord.transform.localPosition = new Vector3(s * 0.7f, 1.44f, 0f);
            }
            var chassis = OutilsPoseT1.Boite(w, "Châssis de wagonnet (fer)",
                Vector3.zero, new Vector3(1.2f, 0.18f, 1.9f), matMetal);
            chassis.transform.localPosition = Vector3.up * 0.4f;
            var attelage = OutilsPoseT1.Boite(w, "Attelage de wagonnet (fer)",
                Vector3.zero, new Vector3(0.14f, 0.14f, 0.55f), matMetal,
                0f, 0f, false);
            attelage.transform.localPosition = new Vector3(0f, 0.45f, 1.3f);

            // Roues image (disques alpha) sur essieux réels, posées sur
            // les champignons de rail (y = 0,28 + rayon 0,3 - gorge).
            foreach (float sz in new[] { -0.72f, 0.72f })
            {
                var essieu = OutilsPoseT1.Cylindre(w, "Essieu de wagonnet (fer)",
                    Vector3.zero, 0.07f, 1.25f, matMetal, false);
                essieu.transform.localPosition = new Vector3(0f, 0.32f, sz);
                essieu.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                foreach (float sx in new[] { -0.62f, 0.62f })
                {
                    var roue = PaletteArtP2.Panneau(w,
                        "Roue de wagonnet (image fer Art P2)", Vector3.zero,
                        sx > 0 ? 90f : -90f, 0.62f, 0.62f, _roue);
                    roue.transform.localPosition = new Vector3(sx, 0.32f, sz);
                }
            }
            // Chargement : rochers minerai existants, dépassant la caisse.
            for (int i = 0; i < 3; i++)
            {
                var bloc = OutilsPoseT1.ModeleExistant(w,
                    "Bloc de minerai chargé (rocher existant teinté filon)",
                    RocherFbx, Vector3.zero, 0.95f - i * 0.12f, i * 67f,
                    matMinerai);
                if (bloc != null)
                    bloc.transform.localPosition =
                        new Vector3((i - 1) * 0.34f, 1.28f, (i % 2 - 0.5f) * 0.9f);
            }
        }

        /// <summary>Échelle de descente : panneau image échelle en fond +
        /// montants/barreaux réels en relief + plateforme + poulie/corde.</summary>
        public static void PoserEchelle(Transform groupe, Material matBois,
                                        Material matBoisSombre, Material matMetal)
        {
            AssurerMateriaux();
            var fond = PaletteArtP2.Panneau(groupe,
                "Échelle de mine (image Art P2, paroi rocheuse)", Vector3.zero,
                180f, 2.3f, 4.6f, _echelle);
            fond.transform.localPosition = new Vector3(0f, 2.3f, 0.62f);
            foreach (float s in new[] { -0.55f, 0.55f })
            {
                var montant = OutilsPoseT1.Boite(groupe,
                    "Montant d'échelle (bois, relief)", Vector3.zero,
                    new Vector3(0.17f, 4.6f, 0.17f), matBoisSombre);
                montant.transform.localPosition = new Vector3(s, 2.3f, 0.42f);
            }
            for (int i = 0; i < 7; i++)
            {
                var barreau = OutilsPoseT1.Boite(groupe,
                    "Barreau d'échelle (bois, relief)", Vector3.zero,
                    new Vector3(1.16f, 0.13f, 0.13f), matBois, 0f, 0f, false);
                barreau.transform.localPosition =
                    new Vector3(0f, 0.5f + i * 0.62f, 0.42f);
            }
            // Plateforme de palier + garde-corps + poulie et corde de
            // descente (logique réelle : on descend avec quelque chose).
            var plateforme = OutilsPoseT1.Boite(groupe,
                "Plateforme de palier d'échelle (planches)", Vector3.zero,
                new Vector3(2.4f, 0.16f, 1.1f), matBois);
            plateforme.transform.localPosition = new Vector3(0f, 0.1f, 0.1f);
            foreach (float s in new[] { -1.1f, 1.1f })
            {
                var poteau = OutilsPoseT1.Boite(groupe,
                    "Poteau de garde-corps (bois)", Vector3.zero,
                    new Vector3(0.14f, 1.0f, 0.14f), matBoisSombre);
                poteau.transform.localPosition = new Vector3(s, 0.6f, -0.35f);
            }
            var lisse = OutilsPoseT1.Boite(groupe,
                "Lisse de garde-corps (bois)", Vector3.zero,
                new Vector3(2.35f, 0.12f, 0.12f), matBois, 0f, 0f, false);
            lisse.transform.localPosition = new Vector3(0f, 1.08f, -0.35f);
            var poulie = PaletteArtP2.Panneau(groupe,
                "Poulie de descente (image roue fer)", Vector3.zero,
                180f, 0.55f, 0.55f, _roue);
            poulie.transform.localPosition = new Vector3(0.95f, 4.35f, 0.4f);
            var corde = OutilsPoseT1.Cylindre(groupe,
                "Corde de descente (support)", Vector3.zero, 0.035f, 3.6f,
                matBois, false);
            corde.transform.localPosition = new Vector3(0.95f, 2.5f, 0.4f);
        }

        /// <summary>Cage d'ascenseur : panneaux image cage sur 4 faces +
        /// cadre bois/fer, toit, plateforme, câble, poulie, contrepoids.</summary>
        public static void PoserCage(Transform groupe, Material matBois,
                                     Material matBoisSombre, Material matMetal,
                                     Material matRoche)
        {
            AssurerMateriaux();
            foreach (float sx in new[] { -1.8f, 1.8f })
            foreach (float sz in new[] { -1.8f, 1.8f })
            {
                var poteau = OutilsPoseT1.Boite(groupe,
                    "Poteau de cage d'ascenseur (bois)", Vector3.zero,
                    new Vector3(0.36f, 5.2f, 0.36f), matBoisSombre);
                poteau.transform.localPosition = new Vector3(sx, 2.6f, sz);
            }
            // Faces image cage (barreaux/chaîne/poulie dessinés) sur les
            // 4 côtés : volume lisible sous tous les angles, caméra basse.
            for (int i = 0; i < 4; i++)
            {
                float yaw = i * 90f;
                var face = PaletteArtP2.Panneau(groupe,
                    "Face de cage d'ascenseur (image Art P2)", Vector3.zero,
                    yaw + 180f, 3.5f, 4.4f, _cage);
                var dirFace = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f,
                                          Mathf.Cos(yaw * Mathf.Deg2Rad));
                face.transform.localPosition = dirFace * 1.78f
                                               + Vector3.up * 2.35f;
            }
            var toit = OutilsPoseT1.Boite(groupe,
                "Toit de cage d'ascenseur (planches)", Vector3.zero,
                new Vector3(4.6f, 0.3f, 4.6f), matBois);
            toit.transform.localPosition = Vector3.up * 5.35f;
            var plateforme = OutilsPoseT1.Boite(groupe,
                "Plateforme d'ascenseur (planches)", Vector3.zero,
                new Vector3(3.6f, 0.28f, 3.6f), matBois);
            plateforme.transform.localPosition = Vector3.up * 0.16f;
            var cable = OutilsPoseT1.Cylindre(groupe,
                "Câble d'ascenseur (fer)", Vector3.zero, 0.05f, 5f,
                matMetal, false);
            cable.transform.localPosition = Vector3.up * 2.8f;
            var poulie = PaletteArtP2.Panneau(groupe,
                "Poulie d'ascenseur (image roue fer)", Vector3.zero,
                180f, 0.9f, 0.9f, _roue);
            poulie.transform.localPosition = new Vector3(0f, 5.85f, 0f);
            var contrepoids = OutilsPoseT1.ModeleExistant(groupe,
                "Contrepoids d'ascenseur (rocher existant)", RocherFbx,
                Vector3.zero, 1.1f, 30f, matRoche);
            if (contrepoids != null)
                contrepoids.transform.localPosition =
                    new Vector3(2.35f, 1.6f, 0f);
            var cableContre = OutilsPoseT1.Cylindre(groupe,
                "Câble du contrepoids (fer)", Vector3.zero, 0.04f, 3.4f,
                matMetal, false);
            cableContre.transform.localPosition = new Vector3(2.35f, 3.8f, 0f);
        }

        /// <summary>Levier d'énigme : panneau image levier/engrenages +
        /// socle pierre et manche réel par-dessus (interaction lisible).</summary>
        public static void PoserLevier(Transform parent, Vector3 pos,
                                       Material matPierre, Material matBoisSombre,
                                       Material matBraises)
        {
            AssurerMateriaux();
            var fond = PaletteArtP2.Panneau(parent,
                "Mécanisme de levier (image Art P2)", pos + Vector3.up * 1.05f,
                180f, 2.1f, 2.1f, _levier, true);
            fond.transform.position = pos + new Vector3(0f, 1.05f, 0.55f);
            OutilsPoseT1.Boite(parent, "Socle de levier (pierre)",
                pos + Vector3.up * 0.3f, new Vector3(1.5f, 0.6f, 1.0f),
                matPierre);
            OutilsPoseT1.Boite(parent, "Manche de levier (bois, relief)",
                pos + new Vector3(0f, 1.3f, -0.1f),
                new Vector3(0.15f, 1.25f, 0.15f), matBoisSombre, 0f, 24f, false);
            OutilsPoseT1.Cylindre(parent, "Poignée de levier (braises douces)",
                pos + new Vector3(0f, 1.86f, -0.36f), 0.17f, 0.17f,
                matBraises, false);
        }

        /// <summary>Coffre d'alcôve : caisse planches + couvercle + ferrures
        /// fer + serrure (le design coffre de l'image levier en référence).</summary>
        public static void PoserCoffre(Transform parent, Vector3 pos, float yawDeg,
                                       Material matBois, Material matBoisSombre,
                                       Material matMetal)
        {
            var groupe = new GameObject("Coffre d'alcôve Art P2 (planches "
                                        + "+ ferrures fer)");
            groupe.transform.SetParent(parent, false);
            groupe.transform.position = pos;
            groupe.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            Transform g = groupe.transform;
            var corps = OutilsPoseT1.Boite(g, "Corps de coffre (planches)",
                Vector3.zero, new Vector3(1.35f, 0.8f, 0.9f), matBoisSombre);
            corps.transform.localPosition = Vector3.up * 0.42f;
            var couvercle = OutilsPoseT1.Boite(g, "Couvercle de coffre (planches)",
                Vector3.zero, new Vector3(1.42f, 0.22f, 0.96f), matBois);
            couvercle.transform.localPosition = Vector3.up * 0.93f;
            foreach (float s in new[] { -0.45f, 0.45f })
            {
                var ferrure = OutilsPoseT1.Boite(g, "Ferrure de coffre (fer)",
                    Vector3.zero, new Vector3(0.14f, 1.06f, 0.98f), matMetal,
                    0f, 0f, false);
                ferrure.transform.localPosition = new Vector3(s, 0.53f, 0f);
            }
            var serrure = OutilsPoseT1.Boite(g, "Serrure de coffre (fer)",
                Vector3.zero, new Vector3(0.24f, 0.34f, 0.08f), matMetal,
                0f, 0f, false);
            serrure.transform.localPosition = new Vector3(0f, 0.78f, -0.5f);
        }
    }
}
