// Aubelia Online — T5 Monde/Perf/Durcissement : budgets perf
// consolidés par famille de zone, machine de Dave (RTX 3050
// 4 Go VRAM laptop / i7-12650H / 16 Go, écran externe 1080p
// 120 Hz, DLSS et réglages réduits déjà utilisés par Dave).
// Cible : 60 fps en 1080p préréglage Moyen (défaut), sans
// dégrader le design validé : on gagne par LOD, instancing,
// occlusion, sommeil physique et scènes séparées — jamais en
// rapetissant les cartes ni en baissant les sols HQ demandés.
// Cohérent avec BudgetsPerfT1-T4 (ville 350 draw calls, carte
// élémentaire 420 / village 320, textures 2K max, ombres 70 m).
// Constat T5 (2026-12-15) puis chantier PERF/LOD le meme jour
// (Docs/perf-lod.md) : LODGroup nature P1 pose par
// NatureVolumetriqueP1 (tous builders ville/foret), instancing
// materiaux partages, fusion statique decor fixe ville/foret/
// mines. Reste : occlusion bakée interieurs/Mines, mesure Play.
// Plafonds à MESURER en Play sur le PC de Dave : Unity absent
// de la VM, aucun fps prétendu ici.
using System.Collections.Generic;

namespace Aubelia.PortComplet.Monde.T5
{
    public sealed class BudgetZoneT5
    {
        public string Famille;        // zones couvertes
        public int DrawCallsMax;      // vue caméra basse, pic
        public int TrianglesMaxK;     // milliers, vue pic
        public int TexturesResidentesMo; // VRAM textures zone
        public int LumieresPonctuellesMax; // sans ombres sauf 1-2
        public int RigidbodyEveillesMax;
        public int ParticulesMax;
        public int ActeursVisiblesMax; // PNJ + monstres animés
        public string Note;
    }

    public static class BudgetsPerfMondeT5
    {
        // Budget frame 60 fps = 16,7 ms : rendu GPU <= 11 ms,
        // CPU jeu+physique <= 6 ms, marge 120 Hz = préréglage
        // Élevé seulement si Moyen tient 60 fps mesuré.
        public const int FpsCible = 60;
        public const int ResolutionCibleLargeur = 1920;
        public const int ResolutionCibleHauteur = 1080;
        public const int TextureMaxPx = 2048; // sols HQ inclus
        public const float OmbresDistanceMoyenM = 70f;

        public static readonly BudgetZoneT5[] Zones =
        {
            new BudgetZoneT5 { Famille = "Ville F5 + Abords (T1)",
                DrawCallsMax = 350, TrianglesMaxK = 900,
                TexturesResidentesMo = 650,
                LumieresPonctuellesMax = 12,
                RigidbodyEveillesMax = 22, ParticulesMax = 5000,
                ActeursVisiblesMax = 30,
                Note = "Place/fontaine = pire cas caméra basse ; " +
                       "fontaine eau + PNJ + marché en même temps" },
            new BudgetZoneT5 { Famille = "Forêt / Falaises / Crypte (T2)",
                DrawCallsMax = 400, TrianglesMaxK = 800,
                TexturesResidentesMo = 600,
                LumieresPonctuellesMax = 14,
                RigidbodyEveillesMax = 22, ParticulesMax = 7000,
                ActeursVisiblesMax = 26,
                Note = "Feuillage = poste n°1 : instancing + LOD " +
                       "arbres obligatoires, brume plafonnée" },
            new BudgetZoneT5 { Famille = "Mines tranche 10 étages (T3)",
                DrawCallsMax = 300, TrianglesMaxK = 600,
                TexturesResidentesMo = 450,
                LumieresPonctuellesMax = 16,
                RigidbodyEveillesMax = 26, ParticulesMax = 6000,
                ActeursVisiblesMax = 24,
                Note = "Intérieur : occlusion par galerie, " +
                       "étages non courants désactivés (pas " +
                       "seulement invisibles)" },
            new BudgetZoneT5 { Famille = "Carte élémentaire + village (T4)",
                DrawCallsMax = 420, TrianglesMaxK = 900,
                TexturesResidentesMo = 700,
                LumieresPonctuellesMax = 14,
                RigidbodyEveillesMax = 22, ParticulesMax = 7000,
                ActeursVisiblesMax = 28,
                Note = "Une carte chargée à la fois (18 scènes " +
                       "séparées) ; village 320 draw calls" },
            new BudgetZoneT5 { Famille = "Intérieur visité (à construire)",
                DrawCallsMax = 200, TrianglesMaxK = 400,
                TexturesResidentesMo = 350,
                LumieresPonctuellesMax = 10,
                RigidbodyEveillesMax = 12, ParticulesMax = 2000,
                ActeursVisiblesMax = 12,
                Note = "Petite scène additive ; extérieur " +
                       "déchargé ou gelé pendant l'intérieur" },
        };

        // Conseils builders — LOD/instancing/fusion appliques le
        // 2026-12-15 (Docs/perf-lod.md) ; occlusion et mesure
        // Profiler restent a faire sur le PC de Dave.
        public static readonly string[] ConseilsLodOcclusion =
        {
            "LODGroup nature P1 FAIT : arbre LOD0 art intact, " +
            "LOD1 ~33 m (grappes /2), LOD2 ~95 m (grappes /3, " +
            "fusion 2 sous-meshes, ombre coupee), cull quasi " +
            "jamais (horizon tenu) ; buisson LOD1 ~17 m. " +
            "Reste : rochers/tonneaux/maisons lointaines.",
            "Instancing GPU FAIT : materiaux nature P1 + " +
            "palettes T1/T2 + nature Corepunk (enableInstancing) ; " +
            "fusion statique decor fixe ville/foret/mines. " +
            "SRP Batcher URP prend le relais s'il est actif.",
            "Occlusion culling bakée par scène intérieure et " +
            "Mines (galeries) ; extérieur : occlusion par relief " +
            "+ scènes séparées, pas de bake géant fragile.",
            "Static batching / flags statiques sur bâtiments et " +
            "décor fixe des villages ; jamais sur portes, " +
            "objets physiques, PNJ/monstres.",
            "Terrain : heightmap 129 (T4) gardée, splatmap " +
            "<= 4 couches, detail distance courte, herbe en " +
            "cartes instanciées plafonnées par préréglage.",
            "Textures : 2K max (3 textures > 2048 constatées, " +
            "menu/sélection 2096 px), mipmaps partout, BC7 " +
            "couleur / BC5 normales, sols HQ 2K jamais baissés " +
            "par défaut (demande Dave) — le préréglage Faible " +
            "seul descend d'un mip.",
            "Ombres : une seule lumière directionnelle avec " +
            "ombres, distance 70 m Moyen / 45 m Faible / " +
            "100 m Élevé ; braseros/lanternes sans ombres, " +
            "1-2 ombres ponctuelles max près boss/puzzle.",
            "Physique : corps en sommeil, colliders fusionnés, " +
            "lointains sans collider, scans 4 Hz, aucun " +
            "FindObjectsByType par frame (règle T2-T4 gardée).",
            "Acteurs : noms/barres seulement proches ou ciblés " +
            "(règle RO3), animations des packs lointains " +
            "ralenties/gelées hors 60 m, dégâts agrégés.",
            "Chargement : une zone à la fois + racine additive " +
            "ville (intégrations T2-T4) ; précharger la zone " +
            "suivante seulement au portail, jamais les 18 cartes.",
            "Mesure avant optimisation : Profiler + Frame " +
            "Debugger sur le PC de Dave, captures F9 aux mêmes " +
            "points (place, forêt, boss Mines, village " +
            "élémentaire) ; ne pas dégrader le design validé " +
            "sur une hypothèse.",
        };

        public static List<string> VerifierCoherence()
        {
            var p = new List<string>();
            foreach (var z in Zones)
            {
                if (z.DrawCallsMax <= 0 || z.DrawCallsMax > 500)
                    p.Add(z.Famille + " : draw calls hors plage");
                if (z.TexturesResidentesMo > 900)
                    p.Add(z.Famille + " : textures > 900 Mo " +
                          "(RTX 3050 laptop 4 Go VRAM)");
                if (z.ParticulesMax > 8000)
                    p.Add(z.Famille + " : particules > 8000");
            }
            return p;
        }
    }
}
