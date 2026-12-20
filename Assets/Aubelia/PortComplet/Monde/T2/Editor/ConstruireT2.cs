// Aubelia Online — T2 Monde, orchestrateur forêt/Falaises/Crypte
// (2026-12-15, préparé LOCALEMENT : aucun transfert PC, T1 intact).
//
// Menu Aubelia > T2 :
//  1./2./3. Construire chaque zone en scène séparée (menus des builders).
//  4. Construire les 3 zones T2 (scènes séparées, l'une après l'autre ;
//     la dernière construite, la Crypte, reste ouverte).
//  5. Valider ancrages + transitions T2 : graphe des données (chaque
//     portail vise une zone/spawn connus : T2, T1 ville/Abords, ou tranche
//     future T3/T4 nommée), espacement des packs >= 18 m (exception nommée
//     du seuil d'arène Crypte), et présence des ancrages de la zone dans la
//     scène courante si c'en est une des trois.
// Unity absent de la VM : jamais exécuté ici, verdict Play sur le PC de Dave
// après son verdict T1 (ville -> Abords) et son signal de transfert.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Aubelia.PortComplet.Monde.T2.Editor
{
    public static class ConstruireT2
    {
        [MenuItem("Aubelia/T2/4. Construire les 3 zones T2 (scènes séparées)")]
        public static void ConstruireTout()
        {
            ConstruireForetT2.MenuConstruire();
            ConstruireFalaisesT2.MenuConstruire();
            ConstruireCrypteT2.MenuConstruire();
            Debug.Log("[T2] 3 zones construites en scènes séparées : " +
                      DonneesAncragesT2.SceneForet + ", " +
                      DonneesAncragesT2.SceneFalaises + ", " +
                      DonneesAncragesT2.SceneCrypte +
                      ". Transitions en hooks (chargerSceneAutomatiquement " +
                      "faux) jusqu'à l'intégration T2.");
        }

        [MenuItem("Aubelia/T2/5. Valider ancrages + transitions T2")]
        public static void Valider()
        {
            int erreurs = 0;
            erreurs += ValiderGraphe();
            erreurs += ValiderEspacement();
            erreurs += ValiderSceneCourante();
            Debug.Log("[T2] Validation ancrages/transitions : " + erreurs +
                      " erreur(s). Contrôle éditeur seulement, pas un Play Mode.");
        }

        // Spawns connus hors T2 : T1 ville/Abords (DonneesAncragesT1) et
        // tranches futures (mines T3, élémentaire T4) nommées par gate.
        static readonly Dictionary<string, string[]> SpawnsConnusHorsT2 =
            new Dictionary<string, string[]>
            {
                { "ville", new[] { "spawn_joueur" } },
                { "abords", new[] { "spawn_depuis_ville", "spawn_depuis_foret" } },
                { "mines", new[] { "spawn_etage_1" } },
                { "elem_hiver", new[] { "spawn_ouest" } },
            };

        static int ValiderGraphe()
        {
            int erreurs = 0;
            foreach (string zone in new[] { "foret", "falaises", "crypte" })
            foreach (var a in DonneesAncragesT2.PourZone(zone))
            {
                if (a.Type != TypeAncrage.Portail) continue;
                bool cibleConnue = DonneesAncragesT2.Existe(a.ZoneCible, a.SpawnCible);
                if (!cibleConnue && SpawnsConnusHorsT2.ContainsKey(a.ZoneCible))
                    foreach (string s in SpawnsConnusHorsT2[a.ZoneCible])
                        if (s == a.SpawnCible) cibleConnue = true;
                if (!cibleConnue)
                {
                    Debug.LogError("[T2] Portail " + zone + "/" + a.Nom +
                        " vise un spawn inconnu : " + a.ZoneCible + "/" +
                        a.SpawnCible);
                    erreurs++;
                }
                if (RegistreZonesAubelia.ParId(a.ZoneCible) == null &&
                    !SpawnsConnusHorsT2.ContainsKey(a.ZoneCible))
                {
                    Debug.LogError("[T2] Portail " + zone + "/" + a.Nom +
                        " vise une zone hors registre : " + a.ZoneCible);
                    erreurs++;
                }
            }
            return erreurs;
        }

        static int ValiderEspacement()
        {
            int erreurs = 0;
            foreach (string zone in new[] { "foret", "falaises", "crypte" })
            {
                var packs = new List<AncrageT2>();
                foreach (var a in DonneesAncragesT2.PourZone(zone))
                    if (a.Type == TypeAncrage.Monstre || a.Type == TypeAncrage.Boss)
                        packs.Add(a);
                for (int i = 0; i < packs.Count; i++)
                for (int j = i + 1; j < packs.Count; j++)
                {
                    // Exception nommée Godot : slime solitaire au seuil de
                    // l'arène de la Crypte, proche du Veilleur par design.
                    if (packs[i].Nom == "monstres_slime_cristal_seuil" ||
                        packs[j].Nom == "monstres_slime_cristal_seuil")
                        continue;
                    float d = Vector3.Distance(packs[i].Position, packs[j].Position);
                    if (d < 18f)
                    {
                        Debug.LogError("[T2] Packs " + zone + " " + packs[i].Nom +
                            " / " + packs[j].Nom + " à " + d.ToString("0.0") +
                            " m (<18 m, règle RO3).");
                        erreurs++;
                    }
                }
            }
            return erreurs;
        }

        static int ValiderSceneCourante()
        {
            var presents = new Dictionary<string, PointAncrageMonde>();
            foreach (var m in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                presents[m.ZoneId + "/" + m.Nom] = m;
            if (presents.Count == 0)
            {
                Debug.Log("[T2] Aucun ancrage en scène courante : validation " +
                          "des données seulement (lancer un menu T2 n°1-3).");
                return 0;
            }
            int erreurs = 0;
            foreach (string zone in new[] { "foret", "falaises", "crypte" })
            {
                // Ne vérifier que la zone présente en scène (scènes séparées).
                bool zonePresente = false;
                foreach (var cle in presents.Keys)
                    if (cle.StartsWith(zone + "/")) zonePresente = true;
                if (!zonePresente) continue;
                foreach (var a in DonneesAncragesT2.PourZone(zone))
                    if (!presents.ContainsKey(zone + "/" + a.Nom))
                    {
                        Debug.LogError("[T2] Ancrage absent en scène : " +
                                       zone + "/" + a.Nom);
                        erreurs++;
                    }
            }
            Debug.Log("[T2] " + presents.Count + " ancrage(s) en scène courante.");
            return erreurs;
        }
    }
}
