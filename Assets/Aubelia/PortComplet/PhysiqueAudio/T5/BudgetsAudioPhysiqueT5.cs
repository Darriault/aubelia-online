// Aubelia Online — Port complet T5 FINAL, lot Physique/Elements/Son.
// Budgets audio/physique finaux, toutes zones, pour la machine de
// Dave (RTX 3050, i7-12650H, 16 Go) : plafonds par contexte charge
// (une zone/carte/etage/donjon a la fois), sans degrader le design
// valide (cartes vastes, sols HQ 2K, personnages adultes). On gagne
// par sommeil/pool/LOD/occlusion/emetteurs espaces — jamais en
// rapetissant les cartes ni en baissant les textures validees.
// Plafonds a MESURER en Play sur le PC (Unity absent de la VM,
// aucune perf reelle pretendue ici).
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T5
{
    public enum ContexteBudgetT5
    {
        Ville, Exterieur, CrypteMines, CarteElementaire, Donjon, AreneBoss
    }

    [System.Serializable]
    public sealed class BudgetT5
    {
        public ContexteBudgetT5 Contexte;
        public int RigidbodyDynamiquesMax;
        public int RigidbodyEveillesMax;
        public int CollidersMax;
        public int AudioSourcesMax;
        public int Emetteurs3DProchesMax;
        public int VoixOneShotMax;       // pool one-shots simultanes
        public int LumieresPonctuellesMax;
        public int ParticulesMax;
        public int DrawCallsCible;
        public float OmbresDistanceM;
    }

    public static class BudgetsAudioPhysiqueT5
    {
        // Constantes globales finales (toutes zones).
        public const int TextureMaxPx = 2048;          // sols HQ gardes
        public const float PhysiquePasFixe = 1f / 50f; // defaut Unity
        public const float ScanZonesHz = 4f;           // brume/plaques/zones
        public const int MusiquesEnStreaming = 4;      // MP3 CC BY, streaming
        public const int ClipsReelsTotal = 78;         // 62 T5 + 16 Art P1
        // Banque disque mesuree le 15 dec. 2026 : 35 817 055 octets
        // (~34,2 Mio, 78 clips), dont ~28,0 Mio de musiques en streaming ; les
        // SFX/ambiances compresses en memoire restent < 8 Mio.
        public const long BanqueAudioOctetsMesures = 35817055L;

        static readonly BudgetT5[] Budgets =
        {
            B(ContexteBudgetT5.Ville,          60, 24, 450, 40, 6, 16, 10, 6000, 350, 55f),
            B(ContexteBudgetT5.Exterieur,      55, 20, 650, 44, 6, 16,  8, 6000, 400, 65f),
            B(ContexteBudgetT5.CrypteMines,    45, 18, 500, 40, 6, 16, 10, 5000, 240, 45f),
            B(ContexteBudgetT5.CarteElementaire, 60, 22, 700, 48, 8, 16, 14, 7000, 420, 70f),
            B(ContexteBudgetT5.Donjon,         50, 20, 550, 42, 7, 16, 12, 5500, 280, 50f),
            B(ContexteBudgetT5.AreneBoss,      40, 18, 400, 40, 6, 20,  8, 7000, 220, 55f),
        };

        static BudgetT5 B(ContexteBudgetT5 contexte, int dynamiques,
            int eveilles, int colliders, int sources, int emetteurs,
            int voix, int lumieres, int particules, int drawCalls,
            float ombres)
            => new BudgetT5
            {
                Contexte = contexte, RigidbodyDynamiquesMax = dynamiques,
                RigidbodyEveillesMax = eveilles, CollidersMax = colliders,
                AudioSourcesMax = sources, Emetteurs3DProchesMax = emetteurs,
                VoixOneShotMax = voix, LumieresPonctuellesMax = lumieres,
                ParticulesMax = particules, DrawCallsCible = drawCalls,
                OmbresDistanceM = ombres
            };

        public static IReadOnlyList<BudgetT5> Tous => Budgets;

        public static BudgetT5 De(ContexteBudgetT5 contexte)
        {
            foreach (var b in Budgets) if (b.Contexte == contexte) return b;
            return Budgets[1];
        }

        public static readonly string[] ConseilsBuilders =
        {
            "Une zone/carte/etage/donjon charge a la fois : portail/gate " +
            "= chargement du suivant, jamais tout le monde en memoire.",
            "Physique : corps cinematiques en sommeil jusqu'au " +
            "declenchement (pieges, eboulis), ContinuousDynamic " +
            "seulement <= 65 kg, pas fixe 50 Hz jamais monte.",
            "Audio : emetteurs mono 3D espaces (forge/feu/eau/marche/" +
            "vent), pool one-shots plafonne, musiques en streaming, " +
            "silencieux assumes = 0 cout, aucun AudioSource par prop.",
            "Lumieres ponctuelles sans ombres ; 1-2 ombres max pres " +
            "d'un boss/puzzle, ombres douces lisibles pas de tas noirs.",
            "Textures sols HQ 2K gardees (demande Dave), mipmaps, " +
            "instancing arbres/props, colliders fusionnes, lointains " +
            "sans collider, centre des champs degage (RO3).",
            "Scans a 4 Hz (zones, plaques, brume) : aucun " +
            "FindObjectsByType par frame dans les lots physique/audio.",
            "Cible a confirmer avec Dave : 60 fps 1080p reglages moyens " +
            "sur RTX 3050, mesuree en Play sur son PC, jamais ici.",
        };

        /// <summary>Compte la scene ouverte et nomme les depassements.</summary>
        public static List<string> VerifierScene(ContexteBudgetT5 contexte)
        {
            var budget = De(contexte);
            var problemes = new List<string>();
            var corps = Object.FindObjectsByType<Rigidbody>(
                FindObjectsSortMode.None);
            int dynamiques = 0, eveilles = 0;
            foreach (var rb in corps)
            {
                if (rb.isKinematic) continue;
                dynamiques++;
                if (!rb.IsSleeping()) eveilles++;
            }
            if (dynamiques > budget.RigidbodyDynamiquesMax)
                problemes.Add("Rigidbody dynamiques " + dynamiques + " > " +
                    budget.RigidbodyDynamiquesMax + " (" + contexte + ").");
            if (eveilles > budget.RigidbodyEveillesMax)
                problemes.Add("Rigidbody eveilles " + eveilles + " > " +
                    budget.RigidbodyEveillesMax + " (sommeil a regler).");
            int colliders = Object.FindObjectsByType<Collider>(
                FindObjectsSortMode.None).Length;
            if (colliders > budget.CollidersMax)
                problemes.Add("Colliders " + colliders + " > " +
                    budget.CollidersMax + " (" + contexte + ").");
            int sources = Object.FindObjectsByType<AudioSource>(
                FindObjectsSortMode.None).Length;
            if (sources > budget.AudioSourcesMax)
                problemes.Add("AudioSources " + sources + " > " +
                    budget.AudioSourcesMax + " (" + contexte + ").");
            int pieges = Object.FindObjectsByType<PiegePhysiqueT5>(
                FindObjectsInactive.Include, FindObjectsSortMode.None).Length;
            if (pieges > 12)
                problemes.Add("Pieges physiques " + pieges + " > 12 par " +
                              "donjon/etage (budget T5).");
            return problemes;
        }

        /// <summary>Coherence des plafonds (jamais un budget absurde).</summary>
        public static List<string> VerifierCatalogue()
        {
            var problemes = new List<string>();
            foreach (var b in Budgets)
            {
                if (b.RigidbodyEveillesMax > b.RigidbodyDynamiquesMax)
                    problemes.Add(b.Contexte + " : eveilles > dynamiques.");
                if (b.AudioSourcesMax < b.Emetteurs3DProchesMax + b.VoixOneShotMax)
                    problemes.Add(b.Contexte + " : AudioSources < emetteurs " +
                                  "+ pool one-shots.");
                if (b.DrawCallsCible <= 0 || b.ParticulesMax <= 0)
                    problemes.Add(b.Contexte + " : budget rendu nul.");
            }
            return problemes;
        }
    }
}
