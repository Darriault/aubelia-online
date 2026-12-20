// Aubelia Online — Végétation DANS le cadre Play ville (2026-12-15 soir).
//
// CAUSE RACINE de l'invisibilité au Play 19 h 18 (prouvée 19 h 21) :
// layouts_nature_p1.json (et les FBX CC0 fern/shrub) n'avaient jamais
// été transférés sur le PC. MeshVariante retournait donc null pour
// TOUTE pose NatureP1 (haies, arbres, massifs, densité place, Abords) :
// racines et poses présentes en hiérarchie/scène, aucun mesh rendu.
// Correctif : transfert des assets manquants (MD5 PC=local) + rebuild
// complet, végétation rendue au Play iter1 19 h 25.
// Iter2 (cadre actuel spawn (0,5,-4,5), yaw -18°, distance 15 m,
// pitch 29°, FOV 45°, caméra ~(4,6,8,5,-17)) : l'arc 318° mettait un
// massif d'extrémité à (0,2,-4,8), sur le spawn ; les conifères cadre
// sud-est (9,-8) et sud-ouest (-7,5,-8,5) formaient deux masses noires
// de ~20 % du cadre. Arcs sud recentrés (248°/331°), garde spawn
// 2,6 m sur les massifs d'extrémité, conifère SE retiré, SO reculé,
// teinte buisson/haie olive dans NatureVolumetriqueP1 (les masses
// fleuries lisaient crème/cauliflower, pas haie de référence).
//
// PROPRIÉTAIRE UNIQUE du budget végétation de la place (audit nuit
// 2026-12-15 P0-2, verdict Dave 19 h 37 « beaucoup trop intense »,
// « plus de place pour marcher », référence place presque sans
// végétation) : ConstruirePlaceVilleT1 ne pose plus aucun arbre/haie/
// buisson/fougère de place ni de premier plan. Avec les cours
// d'AgrandirVilleT1, ce fichier est la seule source de végétation
// ville. Composition actuelle, en masses peintes P1 existantes
// seulement (aucun design par code) :
//  - 4 segments courts de haie basse 0,55-0,58 m à r=3,05 m autour de
//    la fontaine (juste hors bassin), larges passages aux chemins
//    sud/est/ouest/nord, centre et circulation dégagés ;
//  - 2 arbres de coin 7,2 m ((-13,5 ; 9,5) et (13,5 ; 10,5)), loin des
//    chemins et de l'axe caméra, qui cadrent sans remplir.
// Aucun buisson d'extrémité, aucun massif de premier plan, aucun
// anneau d'arbres/haies autour de la place.
// Idempotent : racine propre remplacée via RacineFraiche (placements
// Dave* préservés), placements de Dave hors racine intacts. Appelé par
// l'orchestrateur T1 après AgrandirVilleT1 + menu autonome pour itérer
// sans reconstruire la ville.
// Unity absent de la VM : jamais exécuté ici, verdict Play sur le PC.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aubelia.PortComplet.Monde.T1.Editor;

namespace Aubelia.PortComplet.Monde.NatureP1.Editor
{
    public static class VegetationCadreVilleT1
    {
        public const string NomRacine =
            "T1 — Végétation allégée (haie basse fontaine, arbres de coin)";

        [MenuItem("Aubelia/T1/5. Poser la végétation allégée (haie basse/arbres de coin)")]
        public static void MenuPoser()
        {
            Poser();
            EditorSceneManager.MarkSceneDirty(
                EditorSceneManager.GetActiveScene());
        }

        public static GameObject Poser()
        {
            Physics.SyncTransforms();
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacine);
            Transform g = racine.transform;

            Vector2 fontaine = TrouverFontaine();
            float repli = OutilsPoseT1.HauteurSol(fontaine.x + 14f, fontaine.y, 0f);
            System.Func<float, float, float> sol =
                (x, z) => OutilsPoseT1.HauteurSol(x, z, repli);

            int nbHaies = 0, nbArbres = 0;

            // Composition de la référence de Dave (verdict 19 h 37 :
            // « beaucoup trop intense », « plus de place pour marcher ») :
            // presque pas de végétation. La place pavée, les anneaux de
            // mousse et la terre ouverte dominent ; bancs, lampes, étals
            // et tonneaux vivent aux bordures ; quelques arbres dans les
            // coins seulement. Ici, uniquement l'anneau bas et continu
            // autour de la fontaine, en 4 segments courts de 0,58 m avec
            // de larges passages aux chemins sud/est/ouest/nord. Aucun
            // buisson d'extrémité, aucun massif de premier plan.
            foreach (var arc in new[]
                     {
                         new Vector2(42f, 0.58f),
                         new Vector2(132f, 0.58f),
                         new Vector2(222f, 0.55f),
                         new Vector2(318f, 0.55f),
                     })
            {
                float a = arc.x * Mathf.Deg2Rad;
                Vector2 p = fontaine + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 3.05f; // juste hors bassin Ø3,9 m référence
                NatureVolumetriqueP1.Poser(g, "Haie basse continue fontaine " + arc.x + "°",
                    new Vector3(p.x, sol(p.x, p.y), p.y), arc.y,
                    EspeceNatureP1.Haie, arc.x + 90f, 0f, 2100 + nbHaies);
                nbHaies++;
            }

            // Deux arbres de coin, loin des chemins et de l'axe caméra :
            // ils cadrent la place sans la remplir.
            foreach (var arbre in new[]
                     {
                         new { P = new Vector2(-13.5f, 9.5f), H = 7.2f, E = EspeceNatureP1.Chene },
                         new { P = new Vector2(13.5f, 10.5f), H = 7.2f, E = EspeceNatureP1.Parasol },
                     })
            {
                NatureVolumetriqueP1.Poser(g, "Arbre de coin place",
                    new Vector3(arbre.P.x, sol(arbre.P.x, arbre.P.y), arbre.P.y),
                    arbre.H, arbre.E, nbArbres * 47f, 0.42f, 2300 + nbArbres);
                nbArbres++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[T1 Végétation allégée] " + nbHaies +
                      " segments de haie basse 0,55-0,58 m autour de la fontaine " +
                      fontaine + ", " + nbArbres + " arbres de coin, " +
                      "aucun massif. Place, chemins et premier plan dégagés.");
            return racine;
        }

        static Vector2 TrouverFontaine()
        {
            foreach (var go in Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
                if (go.name.StartsWith("Fontaine realiste",
                        System.StringComparison.OrdinalIgnoreCase)
                    && go.transform.parent == null)
                    return new Vector2(go.transform.position.x,
                                       go.transform.position.z);
            // Repli : centre fontaine verrouille (jamais (0,0)).
            return new Vector2(-4.5f, 3f);
        }
    }
}
