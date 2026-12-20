// Aubelia Online — Port complet T4, lot Physique/Elements/Son.
// Budgets performance RTX 3050 / i7-12650H / 16 Go (machine de Dave),
// par carte elementaire chargee (une carte 6+12 a la fois + village),
// SANS degrader le design : sommeil des corps, LOD/instancing,
// occlusion par relief, emetteurs espaces — jamais en rapetissant
// les cartes (grande echelle, jamais coincé) ni en baissant les
// textures HQ validees. Plafonds a mesurer en Play sur le PC
// (Unity absent de la VM, aucun Play pretendu).
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T4
{
    public static class BudgetsPerfT4
    {
        // Par carte chargee (exterieur grande echelle + village).
        public const int RigidbodyDynamiquesMax = 60; // objets villages, rochers, blocs
        public const int RigidbodyEveillesMax = 22;
        public const int RochersEboulisMaxParCarte = 14;
        public const int PlaquesPressionMaxParCarte = 6;
        public const int ZonesEnvironnementMaxParCarte = 24; // lave/glace/brume/vent...
        public const int CollidersMax = 700;          // relief fusionne, lointains sans collider
        public const int AudioSourcesMax = 48;        // pools + forge/feu/eau/marche/vent
        public const int Emetteurs3DProchesMax = 8;
        public const int LumieresPonctuellesMax = 14; // braseros/lanternes, sans ombres sauf 1-2
        public const int ParticulesMax = 7000;        // brume + vapeur + sorts de zone
        public const int DrawCallsCibleCarte = 420;   // exterieur RO3, centre degage
        public const int DrawCallsCibleVillage = 320;
        public const int TextureMaxPx = 2048;
        public const float OmbresDistanceM = 70f;     // exterieur, portee carte
        public const float PhysiquePasFixe = 1f / 50f;

        public static readonly string[] ConseilsBuilders =
        {
            "Une carte chargee a la fois : gate/portail = chargement de " +
            "la suivante, jamais les 18 en memoire.",
            "Grande echelle sans cout : decor concentre en bordures et " +
            "points de repere (RO3), centre degage, instancing arbres/" +
            "rochers, colliders fusionnes, lointains sans collider.",
            "Eboulis et rochers cinematiques en sommeil jusqu'au " +
            "declenchement ; ContinuousDynamic seulement <= 65 kg.",
            "Brume/lave : nappes images + particules plafonnees, pas de " +
            "volumetrique plein ecran ; braseros/lanternes sans ombres, " +
            "1-2 ombres max pres du boss/puzzle.",
            "Audio : emetteurs mono 3D espaces (forge/feu/eau/marche/" +
            "vent), aucun AudioSource par prop, silencieux = 0 cout.",
            "Scans a 4 Hz (brume, plaques, zones) : aucun " +
            "FindObjectsByType par frame dans les lots T4.",
            "Textures sols elementaires HQ 2K gardes (demande Dave), " +
            "mipmaps + BC7/BC5 ; sols de branche dedies a generer, " +
            "jamais la teinte Godot portee telle quelle.",
        };

        public static List<string> VerifierScene(string carteId)
        {
            var problemes = new List<string>();
            if (CartesElementairesT4.De(carteId) == null)
                problemes.Add("carteId inconnu : " + carteId);
            var corps = Object.FindObjectsByType<Rigidbody>(
                FindObjectsSortMode.None);
            int dynamiques = 0, eveilles = 0;
            foreach (var rb in corps)
            {
                if (rb.isKinematic) continue;
                dynamiques++;
                if (!rb.IsSleeping()) eveilles++;
            }
            if (dynamiques > RigidbodyDynamiquesMax)
                problemes.Add("Rigidbody dynamiques " + dynamiques + " > " +
                    RigidbodyDynamiquesMax + " (carte " + carteId + ").");
            if (eveilles > RigidbodyEveillesMax)
                problemes.Add("Rigidbody eveilles " + eveilles + " > " +
                    RigidbodyEveillesMax + " (sommeil a regler).");

            int plaques = Object.FindObjectsByType<PlaquePressionT4>(
                FindObjectsSortMode.None).Length;
            if (plaques > PlaquesPressionMaxParCarte)
                problemes.Add("Plaques de pression " + plaques + " > " +
                    PlaquesPressionMaxParCarte + " par carte.");
            int zones = 0;
            foreach (var env in Object.FindObjectsByType<
                         EnvironnementsElementairesT4>(
                         FindObjectsSortMode.None))
                if (env.zones != null) zones += env.zones.Length;
            if (zones > ZonesEnvironnementMaxParCarte)
                problemes.Add("Zones environnement " + zones + " > " +
                    ZonesEnvironnementMaxParCarte + " par carte.");

            int colliders = Object.FindObjectsByType<Collider>(
                FindObjectsSortMode.None).Length;
            if (colliders > CollidersMax)
                problemes.Add("Colliders " + colliders + " > " + CollidersMax +
                    " (fusionner relief, retirer les lointains).");
            int sources = Object.FindObjectsByType<AudioSource>(
                FindObjectsSortMode.None).Length;
            if (sources > AudioSourcesMax)
                problemes.Add("AudioSources " + sources + " > " +
                    AudioSourcesMax + ".");
            int particules = 0;
            foreach (var ps in Object.FindObjectsByType<ParticleSystem>(
                         FindObjectsSortMode.None))
                particules += ps.main.maxParticles;
            if (particules > ParticulesMax)
                problemes.Add("Plafond particules " + particules + " > " +
                    ParticulesMax + " (brume/vapeur/sorts).");
            int lumieres = 0;
            foreach (var l in Object.FindObjectsByType<Light>(
                         FindObjectsSortMode.None))
                if (l.type == LightType.Point || l.type == LightType.Spot)
                    lumieres++;
            if (lumieres > LumieresPonctuellesMax + 4)
                problemes.Add("Lumieres ponctuelles " + lumieres +
                    " (budget braseros/lanternes " +
                    LumieresPonctuellesMax + " + boss) : regrouper, " +
                    "pas d'ombre par brasero.");
            return problemes;
        }
    }
}
