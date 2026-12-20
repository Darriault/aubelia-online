// Aubelia Online — Port complet T2, lot Physique/Elements/Son.
// Budgets performance RTX 3050 / i7-12650H / 16 Go (machine de Dave),
// zones foret / falaises / crypte, SANS degrader le design : on gagne par
// sommeil des corps, pooling, LOD, instancing des arbres, occlusion de la
// crypte — jamais en rapetissant les zones ni en baissant les textures
// HQ validees. Plafonds a mesurer en Play sur le PC (Unity absent VM).
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T2
{
    public static class BudgetsPerfT2
    {
        // Par zone chargee (une des trois a la fois + seuils).
        public const int RigidbodyDynamiquesMax = 50;   // troncs, eboulis, urnes, butin
        public const int RigidbodyEveillesMax = 20;
        public const int CollidersMax = 600;            // foret dense : arbres fusionnes
        public const int AudioSourcesMax = 44;          // pools + emetteurs riviere/feu/vent
        public const int Emetteurs3DProchesMax = 6;     // riviere x3, feu x2, vent x1
        public const int LumieresTorcheMax = 8;         // crypte, sans ombres sauf 1-2
        public const int ParticulesMax = 6000;          // brume + braises + sorts zone
        public const int DrawCallsCibleForet = 380;     // arbres instances, centre degage
        public const int DrawCallsCibleCrypte = 260;    // occlusion, pieces fermees
        public const int TextureMaxPx = 2048;
        public const float OmbresDistanceM = 55f;
        public const float PhysiquePasFixe = 1f / 50f;

        public static readonly string[] ConseilsBuilders =
        {
            "Foret : arbres en GPU instancing (meme mesh/materiau), un collider " +
            "cylindre par tronc seulement pres des chemins, les lointains sans " +
            "collider (limite naturelle visuelle + colliders de bord de zone).",
            "Riviere : 3 emetteurs amb_riviere max audibles a la fois (espacer " +
            "les ancres de 25 m+), segments d'eau en volumes simples, aucun " +
            "MeshCollider dynamique dans le courant.",
            "Falaises : eboulis en sommeil cinematique jusqu'au declenchement, " +
            "ContinuousDynamic seulement <= 20 kg (le rocher 180 kg reste " +
            "Continuous), LOD rochers 70 m.",
            "Crypte : occlusion culling par piece, torches sans ombres (1-2 " +
            "ombres max par salle de boss), brume en nappes images + " +
            "particules plafonnees, pas de volumetrique plein ecran.",
            "Audio : emetteurs mono 3D, musiques/ambiances en streaming, " +
            "nappe crypte unique, aucun AudioSource par prop.",
            "Scans zones a 4 Hz (brume, chutes, objets) : aucun " +
            "FindObjectsByType par frame dans les lots T2.",
            "Textures sols HQ 2K gardes (demande Dave), mipmaps + BC7/BC5 ; " +
            "on ne redescend jamais la qualite pour tenir le budget.",
        };

        public static List<string> VerifierScene(ZoneT2 zone)
        {
            var problemes = new List<string>();
            var corps = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None);
            int dynamiques = 0, eveilles = 0;
            foreach (var rb in corps)
            {
                if (rb.isKinematic) continue;
                dynamiques++;
                if (!rb.IsSleeping()) eveilles++;
            }
            if (dynamiques > RigidbodyDynamiquesMax)
                problemes.Add("Rigidbody dynamiques " + dynamiques + " > " +
                              RigidbodyDynamiquesMax + " (zone " + zone + ").");
            if (eveilles > RigidbodyEveillesMax)
                problemes.Add("Rigidbody eveilles " + eveilles + " > " +
                              RigidbodyEveillesMax + " (sommeil a regler).");

            int colliders = Object.FindObjectsByType<Collider>(
                FindObjectsSortMode.None).Length;
            if (colliders > CollidersMax)
                problemes.Add("Colliders " + colliders + " > " + CollidersMax +
                              " (fusionner troncs/clotures, retirer les lointains).");

            int sources = Object.FindObjectsByType<AudioSource>(
                FindObjectsSortMode.None).Length;
            if (sources > AudioSourcesMax)
                problemes.Add("AudioSources " + sources + " > " + AudioSourcesMax + ".");

            int particules = 0;
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(
                         FindObjectsSortMode.None))
                particules += ps.main.maxParticles;
            if (particules > ParticulesMax)
                problemes.Add("Plafond particules " + particules + " > " +
                              ParticulesMax + " (brume/braises/sorts).");

            if (zone == ZoneT2.Crypte)
            {
                int lumieres = 0;
                foreach (var l in Object.FindObjectsByType<Light>(
                             FindObjectsSortMode.None))
                    if (l.type == LightType.Point || l.type == LightType.Spot)
                        lumieres++;
                if (lumieres > LumieresTorcheMax + 4)
                    problemes.Add("Lumieres ponctuelles crypte " + lumieres +
                                  " (budget torches " + LumieresTorcheMax +
                                  " + boss) : regrouper, pas d'ombre par torche.");
            }
            return problemes;
        }
    }
}
