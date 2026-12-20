// Aubelia Online — Port complet T3, lot Physique/Son (Mines).
// Budgets performance RTX 3050 / i7-12650H / 16 Go (machine de Dave),
// par etage charge (un etage a la fois + seuils d'ascenseur), SANS
// degrader le design : sommeil des corps, pooling des eclats, LOD,
// occlusion par galerie — jamais en rapetissant les etages ni en
// baissant les textures HQ validees. Plafonds a mesurer en Play sur
// le PC (Unity absent de la VM, aucun Play pretendu).
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T3
{
    public static class BudgetsPerfT3
    {
        // Par etage charge.
        public const int RigidbodyDynamiquesMax = 45;  // wagonnets, eboulis, eclats, caisses
        public const int RigidbodyEveillesMax = 18;
        public const int RochersEboulisMaxParEtage = 12;
        public const int WagonnetsMaxParEtage = 3;
        public const int FilonsMaxParEtage = 14;
        public const int EclatsButinMax = 30;          // pool, recyclage au-dela
        public const int CollidersMax = 500;           // galeries fermees, murs fusionnes
        public const int AudioSourcesMax = 40;         // pools + forge/lave/torches
        public const int Emetteurs3DProchesMax = 6;    // forge x1, lave x2, torches x3
        public const int LumieresTorcheMax = 10;       // sans ombres sauf 1-2 boss
        public const int ParticulesMax = 5000;         // brume + vapeur + sorts zone
        public const int DrawCallsCibleEtage = 240;    // occlusion galeries
        public const int DrawCallsCibleAreneBoss = 200;
        public const int TextureMaxPx = 2048;
        public const float OmbresDistanceM = 45f;      // sous terre, portee courte
        public const float PhysiquePasFixe = 1f / 50f;

        public static readonly string[] ConseilsBuilders =
        {
            "Un etage charge a la fois : descente par ascenseur/porte = " +
            "chargement de l'etage suivant, jamais les 50 en memoire.",
            "Galeries : occlusion culling par troncon, murs/rochers en " +
            "instancing, colliders fusionnes par paroi, aucun MeshCollider " +
            "dynamique (wagonnet/eboulis en boites/capsules convexes).",
            "Eboulis et stalactites cinematiques en sommeil jusqu'au " +
            "declenchement ; ContinuousDynamic seulement <= 65 kg.",
            "Eclats de filon en pool (30 max) : au-dela, recyclage du " +
            "plus vieux, jamais d'Instantiate en boucle sans plafond.",
            "Lave/brume : nappes images + particules plafonnees, pas de " +
            "volumetrique plein ecran ; torches sans ombres, 1-2 ombres " +
            "max en arene boss-gate.",
            "Audio : emetteurs mono 3D espaces (forge/lave/torches), " +
            "aucun AudioSource par prop, nappe mines absente = 0 cout.",
            "Scans a 4 Hz (eboulis entree, zones) : aucun " +
            "FindObjectsByType par frame dans les lots T3.",
            "Textures sols roche HQ 2K gardes (demande Dave), mipmaps + " +
            "BC7/BC5 ; on ne redescend jamais la qualite pour le budget.",
        };

        // Bande verticale de l'étage dans sa scène-tranche
        // (10 étages empilés à -14 m : compter toute la scène
        // donnait x10 les budgets par étage, faux positif prouvé
        // en validation éditeur 2026-12-16).
        static bool DansEtage(Transform t, int etage)
        {
            int position = (etage - 1) % 10 + 1;
            float centre = (position - 1) * -14f;
            return t.position.y > centre - 7f
                   && t.position.y <= centre + 7f;
        }

        public static List<string> VerifierScene(int etage)
        {
            var problemes = new List<string>();
            var corps = Object.FindObjectsByType<Rigidbody>(FindObjectsSortMode.None);
            int dynamiques = 0, eveilles = 0;
            foreach (var rb in corps)
            {
                if (!DansEtage(rb.transform, etage)) continue;
                if (rb.isKinematic) continue;
                dynamiques++;
                if (!rb.IsSleeping()) eveilles++;
            }
            if (dynamiques > RigidbodyDynamiquesMax)
                problemes.Add("Rigidbody dynamiques " + dynamiques + " > " +
                    RigidbodyDynamiquesMax + " (etage " + etage + ").");
            if (eveilles > RigidbodyEveillesMax)
                problemes.Add("Rigidbody eveilles " + eveilles + " > " +
                    RigidbodyEveillesMax + " (sommeil a regler).");

            int wagonnets = 0;
            foreach (var w in Object.FindObjectsByType<WagonnetRailsT3>(
                         FindObjectsSortMode.None))
                if (DansEtage(w.transform, etage)) wagonnets++;
            if (wagonnets > WagonnetsMaxParEtage)
                problemes.Add("Wagonnets " + wagonnets + " > " +
                    WagonnetsMaxParEtage + " par etage.");
            int filons = 0;
            foreach (var f in Object.FindObjectsByType<RecolteFilonT3>(
                         FindObjectsSortMode.None))
                if (DansEtage(f.transform, etage)) filons++;
            if (filons > FilonsMaxParEtage)
                problemes.Add("Filons " + filons + " > " +
                    FilonsMaxParEtage + " par etage.");

            int colliders = 0;
            foreach (var c in Object.FindObjectsByType<Collider>(
                         FindObjectsSortMode.None))
                if (DansEtage(c.transform, etage)) colliders++;
            if (colliders > CollidersMax)
                problemes.Add("Colliders " + colliders + " > " + CollidersMax +
                    " (fusionner parois, retirer les lointains).");
            int sources = 0;
            foreach (var a in Object.FindObjectsByType<AudioSource>(
                         FindObjectsSortMode.None))
                if (DansEtage(a.transform, etage)) sources++;
            if (sources > AudioSourcesMax)
                problemes.Add("AudioSources " + sources + " > " +
                    AudioSourcesMax + ".");
            int particules = 0;
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(
                         FindObjectsSortMode.None))
                if (DansEtage(ps.transform, etage))
                    particules += ps.main.maxParticles;
            if (particules > ParticulesMax)
                problemes.Add("Plafond particules " + particules + " > " +
                    ParticulesMax + " (brume/vapeur/sorts).");
            int lumieres = 0;
            foreach (var l in Object.FindObjectsByType<Light>(
                         FindObjectsSortMode.None))
                if (DansEtage(l.transform, etage)
                    && (l.type == LightType.Point
                        || l.type == LightType.Spot))
                    lumieres++;
            if (lumieres > LumieresTorcheMax + 4)
                problemes.Add("Lumieres ponctuelles " + lumieres +
                    " (budget torches " + LumieresTorcheMax +
                    " + boss) : regrouper, pas d'ombre par torche.");
            return problemes;
        }
    }
}
