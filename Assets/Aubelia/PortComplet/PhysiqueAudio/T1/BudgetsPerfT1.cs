// Aubelia Online — Port complet T1, lot Physique/Elements/Son.
// Budgets performance RTX 3050 / i7-12650H / 16 Go (machine de Dave),
// cible 60 fps en ville/Abords SANS degrader le design : on gagne par le
// sommeil des corps, le pooling, les LOD et le culling, jamais en
// rapetissant les zones, en enlevant des props ou en baissant les textures
// HQ validees. VerifierScene() compte ce qui existe vraiment dans la scene
// ouverte et nomme les depassements (a lancer sur le PC, Unity absent VM).
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T1
{
    public static class BudgetsPerfT1
    {
        // Plafonds T1 par zone chargee (ville OU Abords, pas les deux).
        public const int RigidbodyDynamiquesMax = 60;    // tonneaux/caisses/butin/portes
        public const int RigidbodyEveillesMax = 24;      // le reste doit dormir
        public const int CollidersMax = 450;             // props statiques inclus
        public const int AudioSourcesMax = 40;           // pools 16+4, emetteurs, fontaine
        public const int ParticulesFontaineMax = 4500;   // jets+gerbe+brume existants
        public const int DrawCallsCible = 350;           // ville dense, camera basse
        public const int TextureMaxPx = 2048;            // sols HQ 2K, props 2K max
        public const float OmbresDistanceM = 55f;        // ombres douces lisibles, pas plus loin
        public const float PhysiquePasFixe = 1f / 50f;   // defaut Unity, ne pas monter

        public static readonly string[] ConseilsBuilders =
        {
            "Un collider simple par prop (boite/capsule/cylindre), jamais de MeshCollider " +
            "dynamique detaille ; MeshCollider non convexe seulement en statique (rocher).",
            "Props repetes (clotures, tonneaux, bancs) : meme mesh + meme materiau = " +
            "GPU instancing / SRP Batcher, pas un materiau par objet.",
            "LOD par prop selon CatalogueObjetsPhysiquesT1.DistanceLodM (35-70 m) + " +
            "occlusion culling des interieurs ; le design pres reste intact.",
            "Rigidbody : sleepThreshold 0,08, interpolation seulement sur les poussables, " +
            "ContinuousDynamic seulement <= 20 kg (butin, caisse), Continuous au-dela.",
            "Butin et effets : pool (SetActive), jamais Instantiate/Destroy en boucle de combat.",
            "Fontaine : grille d'ondes 96x96 a 60 Hz deja budgetee ; ne pas ajouter de " +
            "deuxieme fontaine sans mesurer (particules jets 2600 + gerbe 1600 + brume 220).",
            "Audio : clips courts en memoire, musiques/ambiances longues en streaming " +
            "(reglage d'import), emetteurs mono 3D, pas plus de 4 boucles 3D proches.",
            "Scans de zones a 4-5 Hz (objets, elements, butin) : aucun FindObjectsByType " +
            "par frame ; les listes se rafraichissent au scan, pas a chaque Update.",
            "Textures : sols HQ 2K gardes (demande Dave), props 2K max, mipmaps + " +
            "compression BC7/BC5 ; ne jamais redescendre la qualite pour tenir le budget.",
            "Ombres : cascade courte (~55 m) + ombres de contact des props ; la lisibilite " +
            "RO3 (grand espace, centre degage) aide deja le culling naturel.",
        };

        /// <summary>Compte la scene ouverte et nomme les depassements de budget.</summary>
        public static List<string> VerifierScene()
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
                              RigidbodyDynamiquesMax + " (rendre statiques les props fixes).");
            if (eveilles > RigidbodyEveillesMax)
                problemes.Add("Rigidbody eveilles " + eveilles + " > " +
                              RigidbodyEveillesMax + " (sommeil/LOD physique a regler).");

            int colliders = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Length;
            if (colliders > CollidersMax)
                problemes.Add("Colliders " + colliders + " > " + CollidersMax +
                              " (fusionner piles/clotures en boites uniques).");

            int sources = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Length;
            if (sources > AudioSourcesMax)
                problemes.Add("AudioSources " + sources + " > " + AudioSourcesMax +
                              " (pool, pas une source par prop).");

            int particules = 0;
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None))
                particules += ps.main.maxParticles;
            if (particules > ParticulesFontaineMax * 2)
                problemes.Add("Plafond particules total " + particules +
                              " : verifier fontaine + effets de sorts (budget fontaine " +
                              ParticulesFontaineMax + ").");
            return problemes;
        }
    }
}
