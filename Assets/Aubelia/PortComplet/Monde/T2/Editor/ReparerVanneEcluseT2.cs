// Aubelia Online — T2 Monde, forêt : réparation vanne-écluse intégrée
// (2026-12-17, préparation locale seulement, aucun contrôle Unity ici).
//
// Verdict Dave en Play : l'ancienne « Vanne de la vieille écluse » à
// (24,26), ~12 m à l'ouest de la rivière, seule dans l'herbe, lisait
// comme une porte random qui mène nulle part. Ce script applique la
// refonte ConstruireForetT2.PoserVanne à la scène PC existante
// T2Foret SANS rebuild complet : écluse enjambant le canal de sortie
// du bassin (z=30, axe x≈36,42), piliers pierre dans le lit/berges,
// pelle dans l'eau, poutre-linteau, culées rocheuses, plateforme
// pierre rive ouest au bout du sentier avec le volant, canal de
// dérivation bordé de pierres vers une bouche de tunnel sombre dans
// le rocher au nord-ouest (l'eau détournée part dans la montagne),
// panneau déplacé près de la plateforme.
// Itération 2 (captures Play tournée 1, 06/07) : pelle verticale en
// planches + traverses (fini la rampe), panneau latéral petit hors
// axe, volant 1,4 m avec jante sur socle sud-est + arbre de
// transmission vers la pelle, canal en terrasses sombres élargies
// avec flaques résiduelles et bordures renforcées, bouche de tunnel
// agrandie à linteau clair dégagée (corridor végétation/rochers),
// écume réduite au pied aval dans le lit, flanc rocheux ouest vers
// le massif. Même source unique PoserVanne, idempotent.
//
// Idempotent : ré-exécution = même résultat, pas de doublons (l'ancien
// groupe remplaçable et l'ancien panneau sont retirés avant repose).
// Ne touche à AUCUN objet Dave*, ni à la sauvegarde/flags (la vanne
// détournée de Dave reste détournée : seul le décor change, l'état
// runtime est réappliqué par le lot sauvegarde comme avant).
// Rapport texte dans Captures/ (comptes, positions, refs OK).
// Unity absent de la VM : jamais exécuté ici, verdict Play sur le PC.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aubelia.Physique;
using Aubelia.PortComplet.Monde;

namespace Aubelia.PortComplet.Monde.T2.Editor
{
    public static class ReparerVanneEcluseT2
    {
        const string NomGroupe = "Vanne de la vieille écluse";
        // Ancien panneau posé hors groupe par l'ancien PoserVanne.
        static readonly string[] NomsAncienPanneau =
            { "Poteau panneau vanne", "Planche panneau vanne (bois)" };

        [MenuItem("Aubelia/T2/Reparer vanne ecluse integree")]
        public static void MenuReparer() { ExecuterBatch(); }

        /// <summary>Batch sans dialogue (parent : transfert + exécution
        /// sur le PC, puis Play). Ouvre T2Foret, refait l'écluse,
        /// déplace ancrage + interactable, rebranche VanneRiviereT2,
        /// sauvegarde la scène, écrit le rapport Captures/.</summary>
        public static void ExecuterBatch()
        {
            var rapport = new List<string>();
            rapport.Add("ReparerVanneEcluseT2 — " +
                        DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            rapport.Add("Scene : " + DonneesAncragesT2.SceneForet);

            var scene = EditorSceneManager.OpenScene(
                DonneesAncragesT2.SceneForet, OpenSceneMode.Single);

            // --- Refs à préserver AVANT de retirer l'ancien groupe.
            var ancienne = UnityEngine.Object
                .FindFirstObjectByType<VanneRiviereT2>();
            Transform eau = ancienne != null ? ancienne.eauRiviere : null;
            GameObject rideau = ancienne != null
                ? ancienne.rideauCascade : null;
            Transform rocher = ancienne != null
                ? ancienne.rocherGrotte : null;
            GameObject cristal = ancienne != null
                ? ancienne.cristalLit : null;
            ZoneSurface zoneEau = ancienne != null
                ? ancienne.zoneEau : null;
            Transform parent = ancienne != null
                ? ancienne.transform.parent : null;

            // Repli par nom/type si une ref était déjà cassée en scène.
            foreach (var t in TousTransforms())
            {
                if (eau == null && t.name.StartsWith("Rivière (eau"))
                    eau = t;
                if (rideau == null && t.name.StartsWith("Cascade — chute"))
                    rideau = t.gameObject;
                if (rocher == null &&
                    t.name.StartsWith("Rocher-contrepoids"))
                    rocher = t;
                if (cristal == null &&
                    t.name.StartsWith("Cristal ancien du lit"))
                    cristal = t.gameObject;
            }
            if (zoneEau == null)
                foreach (var z in UnityEngine.Object
                             .FindObjectsByType<ZoneSurface>(
                                 FindObjectsSortMode.None))
                    if (z.name.Contains("Zone rivière")) { zoneEau = z; break; }
            if (parent == null)
                foreach (var racine in scene.GetRootGameObjects())
                    if (racine.name == ConstruireForetT2.NomRacine)
                        parent = racine.transform;
            if (parent == null && scene.GetRootGameObjects().Length > 0)
                parent = scene.GetRootGameObjects()[0].transform;
            rapport.Add("Parent de pose : " +
                        (parent != null ? parent.name : "AUCUN"));
            if (parent == null)
            {
                EcrireRapport(rapport, "ECHEC : aucun parent de pose.");
                return;
            }

            // --- Retrait idempotent : ancien groupe + ancien panneau,
            // jamais un objet Dave* (placements de Dave font foi).
            int retires = 0;
            foreach (var t in TousTransforms())
            {
                if (t == null || EstDave(t)) continue;
                if (t.name == NomGroupe ||
                    Array.IndexOf(NomsAncienPanneau, t.name) >= 0)
                {
                    rapport.Add("Retire : " + Chemin(t) + " @ " +
                                t.position.ToString("F1"));
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
                    retires++;
                }
            }
            rapport.Add("Objets retires (groupe/panneau) : " + retires);

            // --- Végétation + rochers builder dans le corridor
            // (plateforme/volant, canal, tunnel, vue plateforme ->
            // tunnel) : l'ancien semis ne connaissait pas l'écluse.
            // Iter2 (captures 06/07) : canal/tunnel invisibles depuis
            // le sentier, volant masque ; on degage aussi les rochers
            // builder qui masquent (ex. rocher de berge z=26 devant
            // la plateforme), jamais Dave*, jamais le rocher-
            // contrepoids de la grotte, le cadre cascade ni le
            // cristal (refs vanne/quetes). L'ancien groupe vanne est
            // deja retire a ce stade : ses culees/bordures, reposees
            // ensuite par PoserVanne, ne sont pas concernees.
            int vegetation = 0;
            foreach (var t in TousTransforms())
            {
                if (t == null || EstDave(t)) continue;
                bool veg = t.name.StartsWith("Arbre ") ||
                           t.name.StartsWith("Buisson ") ||
                           t.name.StartsWith("Souche champignons") ||
                           t.name.StartsWith("Fougère ") ||
                           t.name.StartsWith("Conifere horizon") ||
                           t.name.StartsWith("Conifère");
                bool rocherMasquant =
                    (t.name.StartsWith("Rocher de berge") ||
                     t.name.StartsWith("Rocher mousse") ||
                     t.name.StartsWith("Masse rocher")) &&
                    !t.name.Contains("contrepoids") &&
                    !t.name.Contains("cadre");
                if (!veg && !rocherMasquant) continue;
                Vector3 p = t.position;
                bool corridor =
                    Distance2D(p, 29.6f, 28.4f) < 4.5f ||   // plateforme/volant
                    Distance2D(p, 29.6f, 33.1f) < 4.0f ||   // canal bas
                    Distance2D(p, 28.0f, 34.6f) < 4.0f ||   // canal milieu
                    Distance2D(p, 27.1f, 36.0f) < 4.5f ||   // canal haut
                    Distance2D(p, 26.6f, 37.6f) < 5.0f ||   // bouche tunnel
                    Distance2D(p, 28.2f, 33.0f) < 4.0f ||   // vue plateforme->tunnel
                    Distance2D(p, 33f, 30f) < 5.0f;         // écluse ouest
                if (!corridor) continue;
                rapport.Add((veg ? "Vegetation" : "Rocher masquant") +
                            " retire du corridor : " + t.name +
                            " @ " + p.ToString("F1"));
                UnityEngine.Object.DestroyImmediate(t.gameObject);
                vegetation++;
            }
            rapport.Add("Vegetation/rochers retires du corridor : " +
                        vegetation);

            // --- Repose : même code que le builder (source unique).
            var matPierre = PaletteT2.MateriauPbr("T2_MurPierre",
                "mur_pierre", "Materiaux/", PaletteT2.TeintePaves, false,
                Vector2.one);
            var matPlanches = PaletteT2.MateriauPbr("T2_PlanchesChene",
                "planches_chene", "Materiaux/", PaletteT2.TeinteBoisPont,
                false, Vector2.one);
            var matBoisSombre = PaletteT2.MateriauPbr("T2_BoisSombre",
                "planches_chene", "Materiaux/",
                new Color(0.45f, 0.38f, 0.32f), false, Vector2.one);
            var cascade = new[] { rideau,
                rocher != null ? rocher.gameObject : null };
            var vanne = ConstruireForetT2.PoserVanne(parent, matPierre,
                matPlanches, matBoisSombre, eau, cascade, null);
            if (cristal != null) vanne.cristalLit = cristal;
            vanne.zoneEau = zoneEau; // préservée telle quelle si présente

            // --- Sentier vanne reposé jusqu'à la plateforme (l'ancien
            // ruban s'arrêtait à (21,23), devant l'ancienne porte).
            int sentiers = 0;
            foreach (var t in TousTransforms())
            {
                if (t == null || EstDave(t)) continue;
                if (t.name.StartsWith("Sentier vanne (rive ouest)"))
                {
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
                    sentiers++;
                }
            }
            OutilsPoseT2.CheminLarge(parent, "Sentier vanne (rive ouest)",
                new Vector2(12f, 6f), new Vector2(20f, 17f),
                new Vector2(28.6f, 27.6f), 4.6f,
                PaletteT2.MateriauCheminFondu("T2_CheminTerre"),
                ConstruireForetT2.HauteurLocale, 6f);
            rapport.Add("Sentier vanne repose (anciens rubans retires : " +
                        sentiers + ") : (12,6)->(20,17)->(28.6,27.6)");

            // --- Ancrages + interactable déplacés à la plateforme.
            Vector2 poi = ConstruireForetT2.PositionPlateformeVanne;
            Vector2 pan = ConstruireForetT2.PositionPanneauVanne;
            int ancragesDeplaces = 0;
            foreach (var a in UnityEngine.Object
                         .FindObjectsByType<PointAncrageMonde>(
                             FindObjectsSortMode.None))
            {
                if (EstDave(a.transform)) continue;
                if (a.Nom == "poi_vanne")
                {
                    a.transform.position = AuSol(poi);
                    ancragesDeplaces++;
                }
                else if (a.Nom == "poi_panneau_vanne")
                {
                    a.transform.position = AuSol(pan);
                    ancragesDeplaces++;
                }
            }
            int interactables = 0;
            foreach (var t in TousTransforms())
            {
                if (t == null || EstDave(t)) continue;
                if (t.name == "Interactable Tourner la vanne")
                {
                    t.position = AuSol(poi);
                    interactables++;
                }
            }
            rapport.Add("Ancrages deplaces : " + ancragesDeplaces +
                        " (poi_vanne " + poi + ", poi_panneau_vanne " +
                        pan + ")");
            rapport.Add("Interactable Tourner la vanne deplace : " +
                        interactables);

            // --- Bilan refs + comptes du nouveau groupe.
            int enfants = vanne.GetComponentsInChildren<Transform>(true)
                              .Length - 1;
            rapport.Add("Nouveau groupe : " + NomGroupe + ", " + enfants +
                        " objets, volant @ " +
                        (vanne.volantVanne != null
                            ? vanne.volantVanne.position.ToString("F2")
                            : "MANQUANT"));
            rapport.Add("Refs VanneRiviereT2 : eau=" + Oui(eau) +
                        " rideauCascade=" + Oui(rideau) +
                        " rocherGrotte=" + Oui(rocher) +
                        " cristalLit=" + Oui(cristal) +
                        " zoneEau=" + Oui(zoneEau) +
                        " volant=" + Oui(vanne.volantVanne));
            rapport.Add("Axe riviere z=30 : x=" +
                        ConstruireForetT2.AxeRiviere(30f).ToString("F2") +
                        ", niveau eau=" +
                        ConstruireForetT2.NiveauEau.ToString("F2"));

            EditorSceneManager.MarkSceneDirty(scene);
            bool sauvee = EditorSceneManager.SaveScene(scene,
                DonneesAncragesT2.SceneForet);
            AssetDatabase.SaveAssets();
            rapport.Add("Scene sauvegardee : " + sauvee);
            EcrireRapport(rapport, sauvee ? "OK" : "ECHEC sauvegarde");
            Debug.Log("[T2] Vanne-écluse intégrée réparée : " + enfants +
                      " objets, refs eau/rideau/rocher/cristal/zone = " +
                      Oui(eau) + "/" + Oui(rideau) + "/" + Oui(rocher) +
                      "/" + Oui(cristal) + "/" + Oui(zoneEau) +
                      ". Juger en Play caméra basse, zoom pelle/volant/" +
                      "tunnel.");
        }

        static string Oui(UnityEngine.Object o) { return o != null ? "OK" : "MANQUANT"; }

        static Vector3 AuSol(Vector2 p)
        {
            return new Vector3(p.x,
                ConstruireForetT2.HauteurLocale(p.x, p.y), p.y);
        }

        static float Distance2D(Vector3 p, float x, float z)
        {
            float dx = p.x - x, dz = p.z - z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // Dave* sur l'objet ou un ancêtre : intouchable.
        static bool EstDave(Transform t)
        {
            for (Transform c = t; c != null; c = c.parent)
                if (c.name.StartsWith("Dave",
                        StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        static string Chemin(Transform t)
        {
            string chemin = t.name;
            for (Transform c = t.parent; c != null; c = c.parent)
                chemin = c.name + "/" + chemin;
            return chemin;
        }

        // Tous les transforms de la scène active, inactifs inclus.
        // Liste matérialisée : destruction sûre pendant l'itération.
        static List<Transform> TousTransforms()
        {
            var liste = new List<Transform>();
            foreach (var racine in SceneManager.GetActiveScene()
                         .GetRootGameObjects())
                liste.AddRange(
                    racine.GetComponentsInChildren<Transform>(true));
            return liste;
        }

        static void EcrireRapport(List<string> lignes, string verdict)
        {
            lignes.Add("Verdict : " + verdict);
            string texte = string.Join("\n", lignes.ToArray());
            try
            {
                // Racine du projet = parent de Assets (convention Captures/).
                string racine = Directory.GetParent(
                    Application.dataPath).FullName;
                string dossier = Path.Combine(racine, "Captures");
                Directory.CreateDirectory(dossier);
                string fichier = Path.Combine(dossier,
                    "reparer-vanne-ecluse-t2-" +
                    DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt");
                File.WriteAllText(fichier, texte);
                Debug.Log("[T2] Rapport vanne-écluse : " + fichier);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[T2] Rapport vanne-écluse non écrit : " +
                                 e.Message + "\n" + texte);
            }
        }
    }
}
