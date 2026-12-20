// Aubelia Online — T1 Monde, orchestrateur ville -> Abords (2026-12-15).
//
// Menu Aubelia > T1 :
//  1. Construire ville Corepunk puis étendre T1 (place + Abords) :
//     appelle le builder scène existant par réflexion (contrat déjà en
//     place, aucun builder Corepunk modifié par ce menu), puis étend la
//     scène avec la place pavée/chemins et les Abords, sauvegarde sous
//     Assets/Scenes/PortComplet/T1VilleAbords.unity (la scène Corepunk3D
//     d'origine n'est pas écrasée après extension).
//  2./3. Extensions seules (menus des builders T1).
//  4. Valider les ancrages T1 en scène (présence, espacement des packs,
//     centre dégagé) — contrôle éditeur, pas un Play Mode.
// Unity absent de la VM : jamais exécuté ici, verdict Play sur le PC de Dave.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aubelia.PortComplet.Monde.T1.Editor
{
    public static class ConstruireT1VilleAbords
    {
        public const string CheminScene = "Assets/Scenes/PortComplet/T1VilleAbords.unity";

        [MenuItem("Aubelia/T1/1. Construire ville Corepunk puis étendre T1 (place + Abords)")]
        public static void ConstruireTout()
        {
            // Garde placements Dave* : ce menu recrée la scène ville.
            if (!OutilsPoseT1.GardeRebuildScene(CheminScene)) return;
            if (!AppelerBuilderSceneCorepunk())
            {
                Debug.LogError("[T1] Builder scène Corepunk introuvable " +
                    "(ConstruireSceneCorepunk.Construire) : extension annulée, " +
                    "scène courante inchangée.");
                return;
            }
            // T1 runtime crée son joueur (JoueurT1) et ses PNJ de quête
            // (PnjT1) : les sprites statiques de la scène Corepunk de
            // démonstration doublaient le joueur et l'aubergiste en Play
            // (deux aubergistes visibles, capture 2026-12-15 21 h 28).
            // Retirés ici seulement ; la scène Corepunk autonome garde
            // son joueur et son aubergiste ancre.
            foreach (string nomStatique in new[]
                     { "Joueur (sprite Aubelia existant)",
                       "Aubergiste (ancre de style)" })
            {
                var statique = GameObject.Find(nomStatique);
                if (statique != null) UnityEngine.Object.DestroyImmediate(statique);
            }
            ConstruirePlaceVilleT1.Construire();
            // Ville agrandie 2e anneau (retour Dave : pas aussi grosse
            // que Godot) avant les Abords, memes materiaux reutilises.
            AgrandirVilleT1.Construire();
            // Premier plan sol détaillé (plaques alpha référence) :
            // tranche fontaine/premier plan 2026-12-15 soir, fichier
            // dédié, végétation non touchée.
            ConstruirePremierPlanSolT1.Construire();
            // Végétation DANS le cadre Play sud (haies arcs fontaine,
            // arbres de cadre, massifs) : fichier dédié NatureP1,
            // tranche végétation 2026-12-15 soir.
            NatureP1.Editor.VegetationCadreVilleT1.Poser();
            ConstruireAbordsT1.Construire();
            // Nettoyage final (Dave 2026-12-15 soir : arbres dans les
            // maisons/toits) : toute végétation dont les bounds
            // intersectent un bâtiment est désactivée, maisons intactes.
            int intersections = NettoyerIntersectionsNatureBatiments();
            Debug.Log("[T1] Intersections nature/bâtiments retirées : " +
                      intersections);
            // Lot P0 décor-contre-décor (2026-12-16) : compte des
            // touches décoration simple encore actives après le
            // nettoyage (attendu 33/33), au lieu d'un retrait
            // silencieux découvert en Play. Les noms retirés sont
            // journalisés un par un dans le nettoyage ci-dessous.
            int touches = 0, touchesActives = 0;
            foreach (var go in UnityEngine.Object
                         .FindObjectsByType<GameObject>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
            {
                if (!go.name.Contains("decoration simple")) continue;
                touches++;
                if (go.activeInHierarchy) touchesActives++;
            }
            Debug.Log("[T1] Touches décoration simple après " +
                      "nettoyage : " + touchesActives + "/" + touches +
                      " actives (attendu 33/33).");
            Directory.CreateDirectory(Path.GetDirectoryName(CheminScene));
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), CheminScene);
            AssetDatabase.SaveAssets();
            Debug.Log("[T1] Scène ville -> Abords sauvée : " + CheminScene +
                      " — juger en Play caméra basse par défaut, capture F9 place " +
                      "(fontaine entière, maison + arbre visibles) puis Abords, " +
                      "grille cible verrouillée : saturation 0,43-0,55, plus de " +
                      "bulles lime, pavés + chemins lisibles.");
        }

        [MenuItem("Aubelia/T1/4. Valider les ancrages T1 en scène")]
        public static void ValiderAncrages()
        {
            var presents = new Dictionary<string, PointAncrageMonde>();
            foreach (var marqueur in UnityEngine.Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                presents[marqueur.ZoneId + "/" + marqueur.Nom] = marqueur;

            int erreurs = 0;
            foreach (var ancrage in DonneesAncragesT1.Ville)
                erreurs += VerifierPresent(presents, ancrage);
            foreach (var ancrage in DonneesAncragesT1.Abords)
                erreurs += VerifierPresent(presents, ancrage);

            // Packs des Abords espacés et centre dégagé (règle RO3).
            var packs = new List<AncrageT1>();
            foreach (var ancrage in DonneesAncragesT1.Abords)
                if (ancrage.Type == TypeAncrage.Monstre) packs.Add(ancrage);
            for (int i = 0; i < packs.Count; i++)
            {
                float dCentre = Vector2.Distance(
                    new Vector2(packs[i].Position.x, packs[i].Position.z),
                    new Vector2(DonneesAncragesT1.CentreAbords.x,
                                DonneesAncragesT1.CentreAbords.z));
                if (dCentre < 15f)
                {
                    Debug.LogError("[T1] Pack " + packs[i].Nom + " à " +
                        dCentre.ToString("0.0") + " m du centre des Abords (<15 m).");
                    erreurs++;
                }
                for (int j = i + 1; j < packs.Count; j++)
                {
                    float d = Vector3.Distance(packs[i].Position, packs[j].Position);
                    if (d < 18f)
                    {
                        Debug.LogError("[T1] Packs " + packs[i].Nom + " / " +
                            packs[j].Nom + " à " + d.ToString("0.0") + " m (<18 m).");
                        erreurs++;
                    }
                }
            }
            // Lot P0 décor-contre-décor (2026-12-16) : distances
            // arbre/étal/panneau/cluster/haie, emprise potagers
            // ±4,2 m, mur, place, touches décoration simple
            // actives (33/33). Même plan que le builder ville.
            erreurs += AgrandirVilleT1.ValiderDecorContreDecor();

            Debug.Log("[T1] Validation ancrages : " + presents.Count +
                      " marqueur(s) en scène, " + erreurs + " erreur(s) " +
                      "(ancrages + packs + décor-contre-décor). " +
                      "Contrôle éditeur seulement, pas un Play Mode.");
        }

        // Bounds monde d'un objet (renderers enfants), false si aucun.
        static bool BoundsDe(GameObject go, out Bounds bounds)
        {
            bounds = new Bounds(go.transform.position, Vector3.zero);
            bool trouve = false;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!trouve) { bounds = r.bounds; trouve = true; }
                else bounds.Encapsulate(r.bounds);
            }
            return trouve;
        }

        static bool NomNature(string nom)
        {
            string n = nom.ToLowerInvariant();
            foreach (string mot in new[] { "arbre", "haie", "buisson",
                     "massif", "conif", "peuplier",
                     "foug", "touffe", "naturep1", "nature p1" })
                if (n.Contains(mot)) return true;
            return false;
        }

        static int NettoyerIntersectionsNatureBatiments()
        {
            Physics.SyncTransforms();
            var batiments = new List<Bounds>();
            var candidats = new List<GameObject>();
            foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(
                         FindObjectsSortMode.None))
            {
                string n = go.name;
                bool estBatiment = n.Contains("(Corepunk 3D)") ||
                    (go.transform.parent != null &&
                     go.transform.parent.name.Contains("Bâtiments"));
                if (estBatiment && BoundsDe(go, out Bounds b))
                {
                    b.Expand(new Vector3(0.8f, 0f, 0.8f)); // marge toit/mur
                    batiments.Add(b);
                    continue;
                }
                // Racine nature seulement (parent non-nature), jamais un
                // descendant de bâtiment.
                if (!NomNature(n) || !go.activeSelf) continue;
                if (go.transform.parent != null &&
                    NomNature(go.transform.parent.name)) continue;
                bool dansBatiment = false;
                for (Transform t = go.transform; t != null; t = t.parent)
                    if (t.name.Contains("(Corepunk 3D)") ||
                        t.name.Contains("Bâtiments")) dansBatiment = true;
                if (!dansBatiment) candidats.Add(go);
            }
            int retires = 0;
            foreach (var go in candidats)
            {
                if (!BoundsDe(go, out Bounds bn)) continue;
                // Lot P0 suite Play (2026-12-16) : l'AABB d'un
                // bâtiment tourné couvre les coins de cour vides ;
                // elle supprimait 22/33 touches décoration simple
                // posées hors murs (11/33 actives au rebuild lot 21).
                // Pour un élément individuel, le critère réel est le
                // centre/tronc dans un collider de bâtiment. Les
                // grands groupes nature gardent l'ancien test AABB.
                bool individuel = bn.size.x <= 10f && bn.size.z <= 10f;
                bool intersection = individuel
                    ? CentreDansBatiment(go)
                    : batiments.Exists(bb => bn.Intersects(bb));
                if (!intersection) continue;
                // Lot P0 (2026-12-16) : nommer chaque retrait,
                // plus de désactivation silencieuse (la
                // décoration livrée en Play doit égaler le plan).
                Debug.LogWarning("[T1] Nature retirée " +
                    "(intersection bâtiment) : " + go.name +
                    " à (" +
                    go.transform.position.x.ToString("0.0") +
                    " ; " +
                    go.transform.position.z.ToString("0.0") + ").");
                go.SetActive(false);
                go.name += " (intersection bâtiment, retiré T1)";
                retires++;
            }
            return retires;
        }

        // Centre/tronc dans un collider de bâtiment (murs, porche,
        // toit bas) : un buisson de cour contre le mur ou un arbre
        // dont seule la canopée survole le toit reste en place ;
        // un tronc/centre réellement dans la maison est retiré.
        static bool CentreDansBatiment(GameObject go)
        {
            Vector3 centre = go.transform.position + Vector3.up * 0.5f;
            foreach (var col in Physics.OverlapSphere(
                         centre, 0.32f, Physics.DefaultRaycastLayers,
                         QueryTriggerInteraction.Ignore))
            {
                if (col.transform == go.transform
                    || col.transform.IsChildOf(go.transform)) continue;
                for (Transform t = col.transform; t != null; t = t.parent)
                {
                    if (t.name.Contains("(Corepunk 3D)")
                        || t.name.Contains("Bâtiments")
                        || t.name.Contains("Batiments"))
                        return true;
                }
            }
            return false;
        }

        static int VerifierPresent(Dictionary<string, PointAncrageMonde> presents,
                                   AncrageT1 ancrage)
        {
            if (presents.ContainsKey(ancrage.ZoneId + "/" + ancrage.Nom)) return 0;
            Debug.LogError("[T1] Ancrage absent en scène : " + ancrage.ZoneId +
                           "/" + ancrage.Nom + " (lancer les menus T1 n°2 et n°3).");
            return 1;
        }

        static bool AppelerBuilderSceneCorepunk()
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            foreach (var t in asm.GetTypes())
            {
                if (t.Name != "ConstruireSceneCorepunk") continue;
                var m = t.GetMethod("Construire",
                    BindingFlags.Public | BindingFlags.Static,
                    null, Type.EmptyTypes, null);
                if (m == null) continue;
                m.Invoke(null, null);
                Debug.Log("[T1] Builder réutilisé par réflexion : " +
                          "ConstruireSceneCorepunk.Construire");
                return true;
            }
            return false;
        }
    }
}
