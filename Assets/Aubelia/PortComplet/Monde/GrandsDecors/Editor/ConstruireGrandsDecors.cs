// Aubelia Online — Builder Grands décors / verticalité (2026-12-16,
// local seulement, aucun transfert, aucun Play prétendu).
//
// Couche ADDITIVE et idempotente : une seule racine
// « Grands décors — verticalité exploration (additif) » par scène,
// reconstruite par RacineFraiche (placements Dave* préservés).
// Elle ne reconstruit aucun monde, ne déplace aucun ancrage, ne
// touche ni sauvegarde ni placements de Dave. À lancer APRÈS le
// builder de la tranche (les exclusions sont lues sur les ancrages
// PointAncrageMonde présents en scène) ; le builder T5 complet
// l'appelle automatiquement après la base T4.
//
// Menus Aubelia > Grands décors :
//   1. Poser dans la scène courante
//   2. Poser dans toutes les scènes T1-T5 (27, celles qui existent)
//   3. Valider données + scène courante
//
// Modèles/images seulement : rocher PolyHaven CC0 rock_07 déjà
// intégré (échelle uniforme, teinte par biome sur sa texture
// existante), arbres 3D CC0 NatureP1, herbe image existante,
// ciel panorama image Aubelia et caisse CC0 wooden_crate_01.
// Exemple hauteur de Dave : pics en plans successifs, falaises
// étagées, terrasses herbeuses, arbres d'accent, ciel bleu.
// Aucun mesh, aucune texture, aucun son créés par code. Les
// marches de corniche sont des rochers enfoncés dans le sol pour
// aligner leur dessus (pas de 0,35 m max, stepOffset joueur
// 0,38 m) ; colliders boîtes statiques du modèle, aucun Rigidbody.
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.Monde.T3;
using Aubelia.PortComplet.Monde.T4;
using Aubelia.PortComplet.Monde.T4.Editor;
using Aubelia.PortComplet.Monde.NatureP1.Editor;

namespace Aubelia.PortComplet.Monde.GrandsDecors.Editor
{
    public static class ConstruireGrandsDecors
    {
        struct Exclusion
        {
            public Vector2 Pos; public float Rayon; public string Nom;
        }

        [MenuItem("Aubelia/Grands décors/1. Poser dans la scène courante")]
        public static void MenuSceneCourante()
        {
            var scene = EditorSceneManager.GetActiveScene();
            string bilan = PoserDansSceneOuverte(scene.path);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Grands décors] " + bilan +
                      " Scène non sauvée par ce menu (Ctrl+S).");
        }

        [MenuItem("Aubelia/Grands décors/2. Poser dans toutes les scènes T1-T5")]
        public static void MenuToutesScenes()
        {
            Debug.Log("[Grands décors] " + PoserToutesScenes());
        }

        /// <summary>Réparation ciblée 2026-12-16 : les rochers de
        /// l'anneau « hors zone jouable » avaient des BoxCollider
        /// pleines bornes (45 m de large) qui débordaient dans la
        /// zone jouable et bloquaient le retour forêt → Abords,
        /// en plus de servir de sol au spawn (y=15,77). On retire
        /// seulement ces colliders, visuels et placements intacts ;
        /// corniche/descente gardent les leurs (explorables).</summary>
        [MenuItem("Aubelia/Grands décors/3. Retirer colliders anneau hors zone (toutes scènes)")]
        public static void MenuRetirerCollidersAnneau()
        {
            int scenes = 0, retires = 0;
            foreach (string chemin in DonneesGrandsDecors.Scenes())
            {
                if (!File.Exists(chemin)) continue;
                var scene = EditorSceneManager.OpenScene(
                    chemin, OpenSceneMode.Single);
                int avant = retires;
                foreach (var t in UnityEngine.Object
                             .FindObjectsByType<Transform>(
                                 FindObjectsSortMode.None))
                {
                    if (!t.name.StartsWith(
                            "Montagnes pics/falaises étagées"))
                        continue;
                    foreach (var col in t.GetComponentsInChildren<
                                 Collider>(true))
                    {
                        UnityEngine.Object.DestroyImmediate(col);
                        retires++;
                    }
                }
                if (retires > avant)
                {
                    EditorSceneManager.SaveScene(scene, chemin);
                    scenes++;
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Grands décors] Colliders anneau hors zone " +
                      "retirés : " + retires + " dans " + scenes +
                      " scène(s). Visuels inchangés, portails dégagés.");
        }

        /// <summary>Pose la couche dans les 27 scènes du catalogue
        /// qui existent déjà sur le disque (les autres sont nommées,
        /// jamais créées vides). Appelé par le builder T5 complet.</summary>
        public static string PoserToutesScenes()
        {
            var bilan = new List<string>();
            foreach (string chemin in DonneesGrandsDecors.Scenes())
            {
                if (!File.Exists(chemin))
                {
                    bilan.Add(Path.GetFileNameWithoutExtension(chemin) +
                              " : scène absente (builder de tranche d'abord)");
                    continue;
                }
                EditorSceneManager.OpenScene(chemin, OpenSceneMode.Single);
                bilan.Add(PoserDansSceneOuverte(chemin));
                EditorSceneManager.SaveScene(
                    EditorSceneManager.GetActiveScene(), chemin);
            }
            AssetDatabase.SaveAssets();
            return string.Join(" | ", bilan.ToArray());
        }

        /// <summary>Pose dans la scène déjà ouverte. Retourne le bilan.</summary>
        public static string PoserDansSceneOuverte(string cheminScene)
        {
            var cartes = DonneesGrandsDecors.PourScene(cheminScene);
            if (cartes.Count == 0)
                return cheminScene + " : hors catalogue, rien posé.";
            var racine = OutilsPoseT1.RacineFraiche(
                null, DonneesGrandsDecors.NomRacine);
            var exclusions = CollecterExclusions();
            var exclusionsDecor = ExclusionsDecorExistant();
            var compteurs = new Dictionary<string, int>();
            compteurs["exclusions décor existant"] = exclusionsDecor.Count;
            foreach (var carte in cartes)
            {
                var groupe = new GameObject(
                    carte.Tranche + " — " + carte.Nom +
                    " (anneau/corniche/descente)");
                groupe.transform.SetParent(racine.transform, false);
                var mat = MateriauRocher(carte.Theme);
                var matHerbe = MateriauHerbe(carte.Theme);
                if (!carte.Interieur)
                    PoserCiel(carte, compteurs);
                if (carte.CarteId.StartsWith("mines_"))
                    PoserMines(groupe.transform, carte, mat, compteurs);
                else
                {
                    if (carte.Anneau)
                        PoserAnneau(groupe.transform, carte, mat,
                                    matHerbe, exclusions, compteurs);
                    if (carte.Interieur)
                    {
                        PoserCoinsInterieur(groupe.transform, carte, mat,
                                            exclusions, compteurs,
                                            exclusionsDecor);
                        if (!carte.Corniche)
                            PoserAlcoveInterieur(groupe.transform, carte,
                                mat, exclusions, compteurs, exclusionsDecor);
                    }
                    if (carte.Corniche)
                        PoserCorniche(groupe.transform, carte,
                            new Vector2(carte.CentreX, carte.CentreZ),
                            carte.DemiLargeur, carte.DemiProfondeur,
                            float.NaN, exclusions, mat, matHerbe,
                            compteurs, carte.CarteId, exclusionsDecor);
                }
            }
            var bilan = new List<string>();
            foreach (var kv in compteurs) bilan.Add(kv.Key + " x" + kv.Value);
            return Path.GetFileNameWithoutExtension(cheminScene) + " : " +
                   string.Join(", ", bilan.ToArray()) + ".";
        }

        // ----------------------------------------------------------
        // Matériau : texture existante du rocher, teinte par biome
        // (même patron que ConstruireAbordsT1). Partagé + instancing.
        // ----------------------------------------------------------
        static Material MateriauRocher(ThemeDecor theme)
        {
            return PaletteOliveT1.MateriauImage(
                "GD_Rocher_" + theme,
                PaletteOliveT1.Charger(DonneesGrandsDecors.TextureRocher),
                DonneesGrandsDecors.Teinte(theme), false);
        }

        static Material MateriauHerbe(ThemeDecor theme)
        {
            return PaletteOliveT1.MateriauImage(
                "GD_HerbeCorniche_" + theme,
                PaletteOliveT1.Charger(
                    DonneesGrandsDecors.TextureHerbeCorniche),
                DonneesGrandsDecors.TeinteHerbe(theme), false);
        }

        /// <summary>Ciel extérieur de l'exemple hauteur : panorama
        /// image bleu lumineux à gros nuages, posé comme skybox de
        /// la scène. Intérieurs intacts. Aucune lumière de gameplay
        /// n'est changée ici ; seule la brume lointaine est éclaircie
        /// pour laisser lire les pics en plans.</summary>
        static void PoserCiel(CarteGrandsDecors carte,
                              Dictionary<string, int> compteurs)
        {
            var texture = PaletteOliveT1.Charger(
                DonneesGrandsDecors.TextureCiel);
            if (texture == null)
            {
                Debug.LogWarning("[Grands décors] Ciel panorama absent : " +
                    DonneesGrandsDecors.TextureCiel);
                Compter(compteurs, "ciel absent (défaut nommé)");
                return;
            }
            var importeur = AssetImporter.GetAtPath(
                DonneesGrandsDecors.TextureCiel) as TextureImporter;
            if (importeur != null &&
                (importeur.wrapMode != TextureWrapMode.Repeat ||
                 !importeur.mipmapEnabled || importeur.anisoLevel < 4))
            {
                importeur.wrapMode = TextureWrapMode.Repeat;
                importeur.mipmapEnabled = true;
                importeur.anisoLevel = 4;
                importeur.SaveAndReimport();
                texture = PaletteOliveT1.Charger(
                    DonneesGrandsDecors.TextureCiel);
            }
            string dossier = "Assets/Aubelia/PortComplet/Monde/" +
                             "GrandsDecors/Materiaux";
            Directory.CreateDirectory(dossier);
            string chemin = dossier + "/GD_Ciel_" + carte.Theme + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (mat == null)
            {
                var shader = Shader.Find("Skybox/Panoramic");
                if (shader == null)
                {
                    Debug.LogWarning("[Grands décors] Shader " +
                        "Skybox/Panoramic introuvable, ciel non posé.");
                    Compter(compteurs, "ciel absent (défaut nommé)");
                    return;
                }
                mat = new Material(shader) { name = "GD_Ciel_" + carte.Theme };
                AssetDatabase.CreateAsset(mat, chemin);
            }
            mat.SetTexture("_Tex", texture);
            mat.SetColor("_Tint", DonneesGrandsDecors.TeinteCiel(carte.Theme));
            mat.SetFloat("_Exposure", 1.05f);
            mat.SetFloat("_Rotation", (carte.Graine % 360) * 1f);
            mat.SetFloat("_Mapping", 1f);   // latitude-longitude
            mat.SetFloat("_ImageType", 0f); // 360 degrés
            mat.SetFloat("_MirrorOnBack", 0f);
            EditorUtility.SetDirty(mat);
            RenderSettings.skybox = mat;
            RenderSettings.fog = true;
            // Brume de biome préservée (passe totale 2026-12-16) :
            // avant, un bleu dur écrasait braise/marais/cœur en
            // éditeur. Mélange 45 % vers le ciel seulement.
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor,
                new Color(0.74f, 0.84f, 0.94f), 0.45f);
            if (RenderSettings.fogMode == FogMode.Linear)
            {
                // Ville Corepunk en Linear 32-88 m : sans extension,
                // les pics nord (anneau +12 m) finissaient lavés à
                // 100 % de brume. On recule la fin, début inchangé
                // (premier plan validé intact).
                if (RenderSettings.fogEndDistance < 150f)
                    RenderSettings.fogEndDistance = 150f;
            }
            else if (RenderSettings.fogDensity > 0.0045f)
                RenderSettings.fogDensity = 0.0045f;
            foreach (var cam in UnityEngine.Object
                         .FindObjectsByType<Camera>(FindObjectsSortMode.None))
                cam.clearFlags = CameraClearFlags.Skybox;
            DynamicGI.UpdateEnvironment();
            Compter(compteurs, "ciel panorama");
        }

        /// <summary>Terrasse herbeuse sur falaise : disque image
        /// d'herbe existante à bord organique, posé à hauteur fixe
        /// sur les rochers de support. Aucun collider nouveau :
        /// hors zone jouable, ou simple cap visuel sur la corniche
        /// dont les rochers portent déjà le joueur.</summary>
        static void PoserTerrasseHerbe(Transform parent, string nom,
            Vector2 centre, float y, float rayon, float graine,
            Material matHerbe, Dictionary<string, int> compteurs)
        {
            if (matHerbe == null) return;
            OutilsPoseT1.DisqueIrregulier(parent, nom, centre, rayon,
                matHerbe, 3.2f, 0f, (x, z) => y, graine, 0.16f);
            Compter(compteurs, "terrasses herbeuses");
        }

        static void Compter(Dictionary<string, int> c, string cle)
        { c[cle] = c.TryGetValue(cle, out int n) ? n + 1 : 1; }

        static float Alea(System.Random rng, float min, float max)
        { return min + (float)rng.NextDouble() * (max - min); }

        // ----------------------------------------------------------
        // Rocher modèle existant, échelle UNIFORME recalée sur la
        // hauteur voulue (mesurée sur les bounds réels du modèle),
        // base enfoncée de « enfoncement » sous le sol donné.
        // ----------------------------------------------------------
        static GameObject PoserRocher(Transform parent, string nom,
            float x, float z, float solY, float hauteur, float yaw,
            Material mat, float enfoncement = -1f, bool collider = true)
        {
            var go = OutilsPoseT1.ModeleExistant(parent, nom,
                DonneesGrandsDecors.FbxRocher,
                new Vector3(x, solY, z), hauteur, yaw, mat);
            if (go == null) return null;
            if (!collider)
                foreach (var col in go.GetComponentsInChildren<
                             Collider>(true))
                    UnityEngine.Object.DestroyImmediate(col);
            var bornes = Bornes(go);
            if (bornes.size.y > 0.01f)
            {
                float facteur = hauteur / bornes.size.y;
                go.transform.localScale *= facteur;
                bornes = Bornes(go);
            }
            float enf = enfoncement >= 0f ? enfoncement : hauteur * 0.10f;
            go.transform.position += Vector3.up *
                (solY - enf - bornes.min.y);
            return go;
        }

        /// <summary>Marche de corniche : dessus du rocher aligné à
        /// topY (le reste est enfoncé, modèle jamais écrasé).</summary>
        static GameObject PoserMarche(Transform parent, string nom,
            Vector2 pos, float topY, float taille, float yaw, Material mat,
            bool collider = true)
        {
            var go = OutilsPoseT1.ModeleExistant(parent, nom,
                DonneesGrandsDecors.FbxRocher,
                new Vector3(pos.x, topY - taille, pos.y), taille, yaw, mat);
            if (go == null) return null;
            if (!collider)
                foreach (var col in go.GetComponentsInChildren<
                             Collider>(true))
                    UnityEngine.Object.DestroyImmediate(col);
            var bornes = Bornes(go);
            go.transform.position += Vector3.up * (topY - bornes.max.y);
            return go;
        }

        static Bounds Bornes(GameObject go)
        {
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                b.Encapsulate(r.bounds);
            return b;
        }

        static float Sol(CarteGrandsDecors carte, float x, float z,
                         float solBase)
        {
            if (!float.IsNaN(solBase)) return solBase;
            return OutilsPoseT1.HauteurSol(x, z, carte.Interieur ? 0f : -1.2f);
        }

        // ----------------------------------------------------------
        // Exclusions : ancrages en scène (packs/boss = clairières
        // dégagées, spawn/portail/PNJ protégés) — jamais un décor
        // nouveau dans un centre de combat, un chemin ou la place.
        // ----------------------------------------------------------
        static List<Exclusion> CollecterExclusions()
        {
            var l = new List<Exclusion>();
            foreach (var a in UnityEngine.Object
                         .FindObjectsByType<PointAncrageMonde>(
                             FindObjectsSortMode.None))
            {
                float rayon;
                switch (a.Type)
                {
                    case TypeAncrage.Boss:
                        rayon = DonneesGrandsDecors.DistanceMinMonstre + 2f; break;
                    case TypeAncrage.Monstre:
                        rayon = DonneesGrandsDecors.DistanceMinMonstre; break;
                    case TypeAncrage.PointInteret: rayon = 8f; break;
                    default:
                        rayon = DonneesGrandsDecors.DistanceMinAncrage; break;
                }
                l.Add(new Exclusion
                {
                    Pos = new Vector2(a.transform.position.x,
                                      a.transform.position.z),
                    Rayon = rayon, Nom = a.Nom,
                });
            }
            return l;
        }

        /// <summary>Décor DÉJÀ posé en scène (arbres, bâtiments,
        /// props) en exclusions pour corniche/alcôve/coins seulement
        /// (passe totale 2026-12-16 ; défaut nommé du rapport grands
        /// décors). Liste séparée des ancrages : l'anneau ne doit pas
        /// se trouer devant chaque arbre de bordure. Rayon = emprise
        /// réelle du renderer + 1 m, borné 1,2-7 m, dédupliqué sur
        /// grille 2 m. Sols/chemins/terrain exclus par nom.</summary>
        static List<Exclusion> ExclusionsDecorExistant()
        {
            string[] mots = { "arbre", "conif", "peuplier", "chene", "haie",
                "buisson", "rocher", "batiment", "maison", "auberge",
                "forge", "taverne", "mairie", "musee", "etal", "banc",
                "lampadaire", "fontaine", "panneau", "enseigne",
                "cloture", "tonneau", "caisse", "potager", "stele",
                "cristal", "brasero", "enclume", "comptoir", "naturep1" };
            string[] exclus = { "sol", "chemin", "terrain", "disque",
                "anneau", "cour ", "rue", "allee", "place", "herbe",
                "grands décors", "grands decors" };
            var parCase = new Dictionary<string, Exclusion>();
            foreach (var r in UnityEngine.Object
                         .FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                bool garde = false;
                foreach (string m in mots) if (n.Contains(m)) { garde = true; break; }
                if (!garde) continue;
                foreach (string m in exclus) if (n.Contains(m)) { garde = false; break; }
                if (!garde) continue;
                var b = r.bounds;
                float emprise = Mathf.Max(b.size.x, b.size.z);
                if (b.size.y < 0.4f || emprise < 0.3f || emprise > 16f) continue;
                var e = new Exclusion
                {
                    Pos = new Vector2(b.center.x, b.center.z),
                    Rayon = Mathf.Clamp(emprise / 2f + 1f, 1.2f, 7f),
                    Nom = r.gameObject.name,
                };
                string cle = Mathf.RoundToInt(e.Pos.x / 2f) + ":" +
                             Mathf.RoundToInt(e.Pos.y / 2f);
                if (!parCase.TryGetValue(cle, out var deja) || e.Rayon > deja.Rayon)
                    parCase[cle] = e;
            }
            return new List<Exclusion>(parCase.Values);
        }

        static float ScoreExclusions(List<Exclusion> exclusions,
                                     Vector2 pos)
        {
            float pire = float.MaxValue;
            foreach (var e in exclusions)
                pire = Mathf.Min(pire,
                    Vector2.Distance(pos, e.Pos) - e.Rayon);
            return pire;
        }

        /// <summary>Distance aux chemins/place/rivière/gorge connus
        /// (données existantes, pas de nouvelle géographie).</summary>
        static float DistanceChemins(CarteGrandsDecors carte, float x, float z)
        {
            float d = float.MaxValue;
            var p = new Vector2(x, z);
            if (carte.Tranche == "T4")
            {
                var c4 = DonneesMondeT4.ParId(carte.CarteId);
                if (c4 != null)
                {
                    // Place du village : rectangle protégé.
                    float dx = Mathf.Max(0f, Mathf.Abs(x - c4.PlazaCentre.x)
                                         - c4.PlazaTaille.x / 2f);
                    float dz = Mathf.Max(0f, Mathf.Abs(z - c4.PlazaCentre.y)
                                         - c4.PlazaTaille.y / 2f);
                    d = Mathf.Min(d, Mathf.Sqrt(dx * dx + dz * dz));
                    foreach (var chemin in c4.Chemins)
                        for (int i = 0; i + 1 < chemin.Length; i++)
                            d = Mathf.Min(d, OutilsPoseT4.DistanceSegment(
                                x, z, chemin[i], chemin[i + 1]));
                }
            }
            else if (carte.CarteId == "ville")
            {
                // Place à fontaine : rien de nouveau dedans.
                d = Vector2.Distance(p, new Vector2(-4.5f, 3f)) - 13f;
            }
            else if (carte.CarteId == "abords")
            {
                // Chemin en S des Abords (axe ConstruireAbordsT1).
                for (float zl = -45f; zl <= 45f; zl += 5f)
                {
                    float axe = 5f * Mathf.Sin((zl - 45f) * 0.04f);
                    d = Mathf.Min(d, Vector2.Distance(p,
                        new Vector2(axe, -105f + zl)));
                }
                // Centre de champ dégagé (combat/kite).
                d = Mathf.Min(d, Vector2.Distance(p,
                    new Vector2(0f, -105f)) - 13f);
            }
            else if (carte.CarteId == "foret")
            {
                // Rivière : axe DonneesAncragesT2.
                for (float zz = -45f; zz <= 45f; zz += 5f)
                {
                    float axe = 33f + 3.5f * Mathf.Sin(zz * 0.045f);
                    d = Mathf.Min(d, Vector2.Distance(p,
                        new Vector2(axe, zz)) - 4f);
                }
            }
            else if (carte.CarteId == "falaises")
            {
                // Gorge diagonale + ponts (ConstruireFalaisesT2).
                for (float zz = -45f; zz <= 45f; zz += 5f)
                    d = Mathf.Min(d, Vector2.Distance(p,
                        new Vector2(22f + 0.12f * zz, zz)) - 5f);
            }
            return d;
        }

        // ----------------------------------------------------------
        // Anneau de montagnes/falaises HORS zone jouable : pic +
        // base + pied, trouees devant portails/spawns, sud bas
        // (premier plan caméra basse), nord haut (arrière-plan).
        // ----------------------------------------------------------
        static void PoserAnneau(Transform parent, CarteGrandsDecors carte,
            Material mat, Material matHerbe,
            List<Exclusion> exclusions,
            Dictionary<string, int> compteurs)
        {
            var rng = new System.Random(carte.Graine);
            var groupe = new GameObject(
                "Montagnes pics/falaises étagées (hors zone jouable)");
            groupe.transform.SetParent(parent, false);
            float recul = DonneesGrandsDecors.ReculAnneau;
            // Côtés : 0 nord, 1 sud, 2 est, 3 ouest. Exemple Dave :
            // plusieurs plans de pics gris, terrasses herbeuses entre
            // les falaises, ciel dégagé au-dessus. Nord = fond le
            // plus haut, sud = premier plan bas pour la caméra.
            for (int cote = 0; cote < 4; cote++)
            {
                if (cote == 0 && carte.SauterNord) continue;
                if (cote == 1 && carte.SauterSud) continue;
                float facteur = cote == 0 ? 1f : cote == 1 ? 0.30f : 0.78f;
                float longueur = (cote < 2 ? carte.DemiLargeur
                                           : carte.DemiProfondeur) * 2f;
                int pas = Mathf.Max(3, Mathf.RoundToInt(longueur / 18f));
                for (int i = 0; i <= pas; i++)
                {
                    if (compteurs.TryGetValue("rochers", out int deja) &&
                        deja >= DonneesGrandsDecors.RochersMaxParScene)
                        return;
                    float t = -1f + 2f * i / pas;
                    Vector2 pos, dehors;
                    if (cote == 0)
                    { pos = new Vector2(carte.CentreX + t * carte.DemiLargeur,
                                        carte.CentreZ + carte.DemiProfondeur + recul);
                      dehors = Vector2.up; }
                    else if (cote == 1)
                    { pos = new Vector2(carte.CentreX + t * carte.DemiLargeur,
                                        carte.CentreZ - carte.DemiProfondeur - recul);
                      dehors = Vector2.down; }
                    else if (cote == 2)
                    { pos = new Vector2(carte.CentreX + carte.DemiLargeur + recul,
                                        carte.CentreZ + t * carte.DemiProfondeur);
                      dehors = Vector2.right; }
                    else
                    { pos = new Vector2(carte.CentreX - carte.DemiLargeur - recul,
                                        carte.CentreZ + t * carte.DemiProfondeur);
                      dehors = Vector2.left; }
                    pos += new Vector2(Alea(rng, -1.6f, 1.6f),
                                       Alea(rng, -1.6f, 1.6f));
                    Vector2 tangente = new Vector2(dehors.y, -dehors.x);
                    // Trouée devant portail/spawn proche du bord.
                    bool trouee = false;
                    foreach (var e in exclusions)
                        if (e.Rayon <= DonneesGrandsDecors.DistanceMinAncrage &&
                            Vector2.Distance(pos, e.Pos) < 16f)
                            trouee = true;
                    if (trouee) continue;

                    float h = carte.HauteurAnneau * facteur *
                              Alea(rng, 0.72f, 1.18f);
                    float sol = Sol(carte, pos.x, pos.y, float.NaN);
                    // Plan arrière : pic le plus haut, silhouette
                    // élancée par empilement du même modèle (échelle
                    // uniforme, rotations différentes, rien déformé).
                    var arriere = pos + dehors * 8.5f +
                                  tangente * Alea(rng, -2.5f, 2.5f);
                    PoserRocher(groupe.transform,
                        "Pic arrière montagne (rock_07 CC0)",
                        arriere.x, arriere.y,
                        Sol(carte, arriere.x, arriere.y, float.NaN),
                        h * 1.22f, Alea(rng, 0f, 360f), mat, h * 0.14f, false);
                    Compter(compteurs, "rochers");
                    if (cote != 1 && i % 2 == 0)
                    {
                        PoserRocher(groupe.transform,
                            "Pointe de pic empilée (rock_07 CC0)",
                            arriere.x, arriere.y, sol + h * 0.72f,
                            h * 0.62f, Alea(rng, 0f, 360f), mat, h * 0.18f, false);
                        Compter(compteurs, "rochers");
                    }
                    // Plan moyen : falaise principale.
                    var pic = pos + dehors * 2.2f;
                    PoserRocher(groupe.transform,
                        "Falaise principale bordure (rock_07 CC0)",
                        pic.x, pic.y, Sol(carte, pic.x, pic.y, float.NaN),
                        h, Alea(rng, 0f, 360f), mat, h * 0.12f, false);
                    Compter(compteurs, "rochers");
                    // Épaule latérale : casse la répétition et crée
                    // les paliers de l'exemple.
                    float sensEpaule = i % 2 == 0 ? 1f : -1f;
                    var epaule = pos + tangente * (5.2f * sensEpaule) +
                                 dehors * 0.6f;
                    PoserRocher(groupe.transform,
                        "Épaule de falaise étagée (rock_07 CC0)",
                        epaule.x, epaule.y,
                        Sol(carte, epaule.x, epaule.y, float.NaN),
                        h * Alea(rng, 0.52f, 0.72f),
                        Alea(rng, 0f, 360f), mat, h * 0.10f, false);
                    Compter(compteurs, "rochers");
                    // Base avant + support de terrasse.
                    var base_ = pos - dehors * 1.8f;
                    PoserRocher(groupe.transform,
                        "Base de falaise bordure (rock_07 CC0)",
                        base_.x, base_.y,
                        Sol(carte, base_.x, base_.y, float.NaN),
                        h * 0.46f, Alea(rng, 0f, 360f), mat, h * 0.10f, false);
                    Compter(compteurs, "rochers");

                    // Terrasse herbeuse entre base et épaule, avec
                    // arbre d'accent occasionnel (conifère, chêne,
                    // automne doré rare comme l'exemple). Jamais au
                    // sud premier plan, jamais dans la zone jouable.
                    if (cote != 1 && i % 2 == 1)
                    {
                        var terrasse = pos + tangente * (2.6f * sensEpaule)
                                       - dehors * 0.6f;
                        float yTerrasse = sol + h * Alea(rng, 0.30f, 0.40f);
                        PoserMarche(groupe.transform,
                            "Support rocheux de terrasse herbeuse",
                            terrasse, yTerrasse, Mathf.Max(3.2f, h * 0.42f),
                            Alea(rng, 0f, 360f), mat, false);
                        Compter(compteurs, "rochers");
                        PoserTerrasseHerbe(groupe.transform,
                            "Terrasse herbeuse de falaise (herbe image)",
                            terrasse, yTerrasse + 0.05f,
                            Alea(rng, 3.6f, 5.0f), carte.Graine + i * 7 + cote,
                            matHerbe, compteurs);
                        if (i % 4 == 1)
                        {
                            bool automne = (i + cote) % 8 == 1;
                            var espece = automne
                                ? EspeceNatureP1.Chene
                                : (i % 8 == 5 ? EspeceNatureP1.Conifere
                                              : EspeceNatureP1.Peuplier);
                            NatureVolumetriqueP1.Poser(groupe.transform,
                                automne ? "Arbre doré de terrasse (CC0)"
                                        : "Arbre de terrasse falaise (CC0)",
                                new Vector3(terrasse.x, yTerrasse + 0.05f,
                                            terrasse.y),
                                Alea(rng, 4.2f, 6.2f), espece,
                                Alea(rng, 0f, 360f), 0f,
                                carte.Graine + i * 101 + cote * 17, automne);
                            Compter(compteurs, "arbres de terrasse");
                        }
                    }
                    if (i % 3 == 0)
                    {
                        var pied = pos + tangente * 4.2f - dehors * 3.4f;
                        PoserRocher(groupe.transform,
                            "Pied de falaise bordure (rock_07 CC0)",
                            pied.x, pied.y,
                            Sol(carte, pied.x, pied.y, float.NaN),
                            h * 0.26f, Alea(rng, 0f, 360f), mat,
                            h * 0.10f, false);
                        Compter(compteurs, "rochers");
                    }
                }
            }
        }

        /// <summary>Intérieur (Crypte) : amas rocheux dans les coins,
        /// hors ancrages, sous la hauteur des murs (caméra donjon).</summary>
        static void PoserCoinsInterieur(Transform parent,
            CarteGrandsDecors carte, Material mat,
            List<Exclusion> exclusions, Dictionary<string, int> compteurs,
            List<Exclusion> exclusionsDecor = null)
        {
            var rng = new System.Random(carte.Graine + 7);
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                var coin = new Vector2(
                    carte.CentreX + sx * (carte.DemiLargeur - 3.5f),
                    carte.CentreZ + sz * (carte.DemiProfondeur - 3.5f));
                if (ScoreExclusions(exclusions, coin) < -4f) continue;
                if (exclusionsDecor != null &&
                    ScoreExclusions(exclusionsDecor, coin) < 0f) continue;
                for (int i = 0; i < 3; i++)
                {
                    var p = coin + new Vector2(Alea(rng, -1.8f, 1.8f),
                                               Alea(rng, -1.8f, 1.8f));
                    PoserRocher(parent, "Amas rocheux de coin (rock_07 CC0)",
                        p.x, p.y, 0f, Alea(rng, 1.8f, 3.1f),
                        Alea(rng, 0f, 360f), mat);
                    Compter(compteurs, "rochers");
                }
            }
        }

        /// <summary>Intérieur sans corniche possible (Crypte) :
        /// alcôve basse secrète dans le coin le plus loin des
        /// ancrages, coffre de découverte, arène intacte.</summary>
        static void PoserAlcoveInterieur(Transform parent,
            CarteGrandsDecors carte, Material mat,
            List<Exclusion> exclusions, Dictionary<string, int> compteurs,
            List<Exclusion> exclusionsDecor = null)
        {
            Vector2 meilleur = Vector2.zero;
            float meilleurScore = float.MinValue;
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
            {
                var coin = new Vector2(
                    carte.CentreX + sx * (carte.DemiLargeur - 5f),
                    carte.CentreZ + sz * (carte.DemiProfondeur - 5f));
                float score = ScoreExclusions(exclusions, coin);
                if (exclusionsDecor != null)
                    score = Mathf.Min(score,
                        ScoreExclusions(exclusionsDecor, coin) + 6f);
                if (score > meilleurScore)
                { meilleurScore = score; meilleur = coin; }
            }
            PoserCoffre(parent, meilleur, 0f,
                "alcove_" + carte.CarteId,
                "Alcôve secrète — " + carte.Nom,
                carte.RecompenseOr, carte.RecompenseXp,
                carte.ItemId, carte.ItemQte, true);
            Compter(compteurs, "alcôves basses");
        }

        // ----------------------------------------------------------
        // Corniche explorable : bas -> marches -> point de vue +
        // coffre -> descente en paliers -> alcôve basse secrète.
        // Emplacement choisi parmi 8 candidats (coins/bords) au
        // meilleur score d'exclusion ; si aucun ne passe les
        // distances minimales, rien n'est posé et c'est journalisé
        // comme défaut nommé (jamais forcé dans un pack/chemin).
        // ----------------------------------------------------------
        static void PoserCorniche(Transform parent, CarteGrandsDecors carte,
            Vector2 centre, float demiL, float demiP, float solBase,
            List<Exclusion> exclusions, Material mat,
            Material matHerbe, Dictionary<string, int> compteurs,
            string suffixeId, List<Exclusion> exclusionsDecor = null)
        {
            // 24 candidats : coins/bords à 3 retraits du bord
            // (10/14/18 m, bornés aux petites salles des Mines).
            var candidats = new List<Vector2>();
            foreach (float retrait in new[] { 10f, 14f, 18f })
            {
                float inset = Mathf.Min(retrait,
                    Mathf.Min(demiL, demiP) * 0.55f);
                foreach (float sx in new[] { -1f, 0f, 1f })
                foreach (float sz in new[] { -1f, 0f, 1f })
                {
                    if (sx == 0f && sz == 0f) continue;
                    candidats.Add(new Vector2(
                        centre.x + sx * (demiL - inset),
                        centre.y + sz * (demiP - inset)));
                }
            }
            Vector2 meilleur = Vector2.zero;
            float meilleurScore = float.MinValue;
            foreach (var cand in candidats)
            {
                float score = Mathf.Min(ScoreExclusions(exclusions, cand),
                    DistanceChemins(carte, cand.x, cand.y) -
                    DonneesGrandsDecors.DistanceMinChemin);
                // Emprise corniche (entrée/marches/descente ~10 m) :
                // marge 4 m autour du centre contre le décor existant.
                if (exclusionsDecor != null)
                    score = Mathf.Min(score,
                        ScoreExclusions(exclusionsDecor, cand) - 4f);
                if (score > meilleurScore)
                { meilleurScore = score; meilleur = cand; }
            }
            if (meilleurScore < 0f)
            {
                Debug.LogWarning("[Grands décors] " + carte.Nom +
                    " : aucun emplacement de corniche ne respecte les " +
                    "distances (packs/chemins/place), corniche NON " +
                    "posée — défaut nommé, à replacer à la main.");
                Compter(compteurs, "corniches refusées (défaut nommé)");
                return;
            }

            var rng = new System.Random(carte.Graine + 31);
            var groupe = new GameObject(
                "Corniche explorable bas/moyen/haut + descente");
            groupe.transform.SetParent(parent, false);

            Vector2 u = meilleur - centre;
            u = u.sqrMagnitude < 0.01f ? Vector2.up : u.normalized;
            Vector2 v = new Vector2(-u.y, u.x);
            float sommet = carte.HauteurSommet;
            int marches = Mathf.Max(3,
                Mathf.CeilToInt(sommet / DonneesGrandsDecors.PasMax));
            float pasReel = sommet / marches; // <= 0,35 m
            Vector2 entree = meilleur - u * (marches * 0.95f + 2.4f);
            float solEntree = Sol(carte, entree.x, entree.y, solBase);
            float topSommet = solEntree + sommet;

            // Piliers d'entrée : lisibles en caméra basse, sans
            // végétation ni panneau inventé.
            foreach (float s in new[] { -1f, 1f })
            {
                var p = entree - u * 0.6f + v * (1.9f * s);
                PoserRocher(groupe.transform,
                    "Pilier d'entrée de corniche (rock_07 CC0)",
                    p.x, p.y, Sol(carte, p.x, p.y, solBase), 2.3f,
                    Alea(rng, 0f, 360f), mat);
                Compter(compteurs, "rochers");
            }
            // Montée en marches de rochers.
            for (int i = 1; i <= marches; i++)
            {
                var p = entree + u * (i * 0.95f) +
                        v * Alea(rng, -0.25f, 0.25f);
                PoserMarche(groupe.transform,
                    "Marche de corniche " + i + "/" + marches +
                    " (pas " + pasReel.ToString("0.00") + " m)",
                    p, solEntree + pasReel * i, 2.7f,
                    Alea(rng, 0f, 360f), mat);
                Compter(compteurs, "rochers");
            }
            // Plateforme du point de vue (3 rochers, dessus alignés).
            foreach (float s in new[] { -2.3f, 0f, 2.3f })
            {
                var p = meilleur + v * s;
                PoserMarche(groupe.transform,
                    "Plateforme point de vue (rock_07 CC0)",
                    p, topSommet, 3.2f, Alea(rng, 0f, 360f), mat);
                Compter(compteurs, "rochers");
            }
            // Cap herbeux du point de vue : corniche verte de
            // l'exemple, rochers de plateforme toujours porteurs.
            PoserTerrasseHerbe(groupe.transform,
                "Corniche herbeuse du point de vue (herbe image)",
                meilleur, topSommet + 0.04f, 3.9f,
                carte.Graine + 77, matHerbe, compteurs);
            if (matHerbe != null)
            {
                var arbreSommet = meilleur + u * 3.9f + v * 3.5f;
                NatureVolumetriqueP1.Poser(groupe.transform,
                    "Pin du point de vue (CC0)",
                    new Vector3(arbreSommet.x, topSommet, arbreSommet.y),
                    4.8f, EspeceNatureP1.Conifere, Alea(rng, 0f, 360f),
                    0f, carte.Graine + 909);
                Compter(compteurs, "arbres de terrasse");
            }
            // Garde naturelle côté vide (pas de chute forcée dehors).
            foreach (float s in new[] { -2.4f, 0f, 2.4f })
            {
                var p = meilleur + u * 2.7f + v * s;
                PoserRocher(groupe.transform,
                    "Garde rocheuse du point de vue (rock_07 CC0)",
                    p.x, p.y, topSommet - 0.4f, 1.5f,
                    Alea(rng, 0f, 360f), mat, 0.35f);
                Compter(compteurs, "rochers");
            }
            // Coffre du sommet (caisse CC0 existante).
            PoserCoffre(groupe.transform, meilleur, topSommet,
                "corniche_" + suffixeId, "Coffre du point de vue — " +
                carte.Nom, carte.RecompenseOr, carte.RecompenseXp,
                carte.ItemId, carte.ItemQte, false);
            Compter(compteurs, "coffres sommet");

            // Descente en paliers de l'autre côté (boucle) : sens
            // choisi pour rester dans la carte.
            float sens = 1f;
            var sortieTest = meilleur + v * (marches * 0.95f + 6f);
            if (Mathf.Abs(sortieTest.x - centre.x) > demiL - 4f ||
                Mathf.Abs(sortieTest.y - centre.y) > demiP - 4f)
                sens = -1f;
            Vector2 w = v * sens;
            for (int i = 1; i <= marches; i++)
            {
                var p = meilleur + w * (2.6f + i * 0.95f) +
                        u * Alea(rng, -0.25f, 0.25f);
                float top = topSommet - pasReel * i;
                PoserMarche(groupe.transform,
                    "Descente en paliers " + i + "/" + marches,
                    p, top, i == marches / 2 ? 3.4f : 2.7f,
                    Alea(rng, 0f, 360f), mat);
                Compter(compteurs, "rochers");
                if (i == marches / 2)
                    PoserTerrasseHerbe(groupe.transform,
                        "Palier herbeux de descente (herbe image)",
                        p, top + 0.04f, 2.2f, carte.Graine + 55,
                        matHerbe, compteurs);
            }
            // Alcôve basse secrète à la sortie (bas récompensé).
            var alcove = meilleur + w * (marches * 0.95f + 6.2f);
            float solAlcove = Sol(carte, alcove.x, alcove.y, solBase);
            foreach (float s in new[] { -1f, 1f })
            {
                var p = alcove + u * (1.8f * s) + w * 0.8f;
                PoserRocher(groupe.transform,
                    "Alcôve basse secrète (rock_07 CC0)",
                    p.x, p.y, Sol(carte, p.x, p.y, solBase), 2.6f,
                    Alea(rng, 0f, 360f), mat);
                Compter(compteurs, "rochers");
            }
            PoserCoffre(groupe.transform, alcove, solAlcove,
                "alcove_" + suffixeId, "Alcôve secrète — " + carte.Nom,
                carte.RecompenseOr / 2, carte.RecompenseXp / 2,
                carte.ItemId, 1, true);
            Compter(compteurs, "alcôves basses");
            Compter(compteurs, "corniches");
            Debug.Log("[Grands décors] " + carte.Nom + " : corniche à (" +
                meilleur.x.ToString("0") + "," + meilleur.y.ToString("0") +
                "), sommet +" + sommet.ToString("0.00") + " m, " + marches +
                " marches de " + pasReel.ToString("0.00") +
                " m, descente en paliers + alcôve basse.");
        }

        static void PoserCoffre(Transform parent, Vector2 pos, float solY,
            string id, string libelle, int or, int xp, string itemId,
            int itemQte, bool automatique)
        {
            var go = OutilsPoseT1.ModeleExistant(parent,
                libelle + " (caisse CC0)", DonneesGrandsDecors.FbxCaisse,
                new Vector3(pos.x, solY, pos.y), 0.95f, 20f, null);
            if (go == null)
            {
                // Repli honnête : marqueur sans modèle, journalisé.
                go = new GameObject(libelle + " (caisse absente, défaut)");
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3(pos.x, solY, pos.y);
                Debug.LogWarning("[Grands décors] Caisse CC0 introuvable " +
                    "pour " + id + " — récompense posée sans modèle.");
            }
            var r = go.AddComponent<RecompenseExploration>();
            r.id = id; r.libelle = libelle; r.or = or; r.xp = xp;
            r.itemId = itemId; r.itemQte = itemQte;
            r.automatique = automatique;
        }

        // ----------------------------------------------------------
        // Mines T3 : parois rocheuses en bordures de salles (jamais
        // centre de combat, couloirs et ancrages exclus), corniche
        // basse + coffre au palier sûr (étage x5) de la tranche.
        // ----------------------------------------------------------
        static void PoserMines(Transform parent, CarteGrandsDecors carte,
            Material mat, Dictionary<string, int> compteurs)
        {
            int tranche = (carte.Niveau / 10) - 1; // niv. 10,20,..50
            tranche = Mathf.Clamp(tranche, 0, 4);
            var rng = new System.Random(carte.Graine + 53);
            foreach (var etage in DonneesMinesT3.GenererTranche(tranche))
            {
                float y = (etage.Position - 1) *
                          DonneesMinesT3.PasVertical;
                var groupe = new GameObject(
                    "Parois rocheuses étage " + etage.Etage);
                groupe.transform.SetParent(parent, false);
                var poses = new List<Vector2>();
                int posesEtage = 0;
                foreach (var salle in etage.Salles)
                {
                    for (int k = 0; k < 6 && posesEtage < 5; k++)
                    {
                        float ang = k * Mathf.PI / 3f +
                                    etage.Etage * 0.7f;
                        var p = new Vector2(
                            salle.X + Mathf.Cos(ang) * (salle.R - 1.1f),
                            salle.Z + Mathf.Sin(ang) * (salle.R - 1.1f));
                        bool libre = true;
                        foreach (var a in etage.Ancrages)
                            if (Vector2.Distance(p, new Vector2(
                                    a.Position.x, a.Position.z)) < 8f)
                                libre = false;
                        foreach (var couloir in etage.Couloirs)
                        {
                            var sa = etage.Salles[couloir.A];
                            var sb = etage.Salles[couloir.B];
                            if (OutilsPoseT4.DistanceSegment(p.x, p.y,
                                    new Vector2(sa.X, sa.Z),
                                    new Vector2(sb.X, sb.Z)) <
                                couloir.Largeur / 2f + 2.5f)
                                libre = false;
                        }
                        foreach (var deja in poses)
                            if (Vector2.Distance(p, deja) < 9f) libre = false;
                        if (!libre) continue;
                        PoserRocher(groupe.transform,
                            "Paroi rocheuse de galerie (rock_07 CC0)",
                            p.x, p.y, y, Alea(rng, 1.9f, 3.1f),
                            Alea(rng, 0f, 360f), mat);
                        poses.Add(p); posesEtage++;
                        Compter(compteurs, "rochers");
                    }
                }
                // Corniche au palier sûr seulement (position 5).
                if (etage.Position == 5 && etage.Salles.Length > 0)
                {
                    var salle = etage.Salles[0];
                    foreach (var s in etage.Salles)
                        if (s.R > salle.R) salle = s;
                    var exclusions = new List<Exclusion>();
                    foreach (var a in etage.Ancrages)
                        exclusions.Add(new Exclusion
                        {
                            Pos = new Vector2(a.Position.x, a.Position.z),
                            Rayon = a.Type == TypeAncrage.Monstre ||
                                    a.Type == TypeAncrage.Boss ? 17f : 8f,
                            Nom = a.Nom,
                        });
                    PoserCorniche(parent, carte,
                        new Vector2(salle.X, salle.Z),
                        salle.R, salle.R, y, exclusions, mat, null,
                        compteurs,
                        carte.CarteId + "_palier");
                }
            }
        }

        // ----------------------------------------------------------
        [MenuItem("Aubelia/Grands décors/3. Valider données + scène courante")]
        public static void MenuValider()
        {
            int erreurs = 0;
            var catalogue = DonneesGrandsDecors.Catalogue();
            var scenes = DonneesGrandsDecors.Scenes();
            if (scenes.Count != 27)
            { erreurs++; Debug.LogError("[Grands décors] " + scenes.Count +
                " scènes au catalogue, 27 attendues (T1+T2x3+T3x5+T4x18)."); }
            var ids = new HashSet<string>();
            foreach (var c in catalogue)
            {
                if (!ids.Add(c.CarteId))
                { erreurs++; Debug.LogError("[Grands décors] CarteId en double : " + c.CarteId); }
                if (c.Corniche && c.HauteurSommet <= 0f)
                { erreurs++; Debug.LogError("[Grands décors] " + c.Nom + " : sommet nul."); }
                if (c.Corniche && c.HauteurSommet > 3.85f)
                { erreurs++; Debug.LogError("[Grands décors] " + c.Nom + " : sommet trop haut."); }
            }
            if (DonneesGrandsDecors.PasMax > 0.38f)
            { erreurs++; Debug.LogError("[Grands décors] PasMax > stepOffset joueur."); }
            if (!File.Exists(DonneesGrandsDecors.FbxRocher))
            { erreurs++; Debug.LogError("[Grands décors] Modèle rocher absent : " +
                DonneesGrandsDecors.FbxRocher); }
            if (!File.Exists(DonneesGrandsDecors.TextureCiel))
            { erreurs++; Debug.LogError("[Grands décors] Ciel absent : " +
                DonneesGrandsDecors.TextureCiel); }
            if (!File.Exists(DonneesGrandsDecors.TextureHerbeCorniche))
            { erreurs++; Debug.LogError("[Grands décors] Herbe corniche absente : " +
                DonneesGrandsDecors.TextureHerbeCorniche); }
            if (!File.Exists(DonneesGrandsDecors.FbxCaisse))
            { erreurs++; Debug.LogError("[Grands décors] Caisse absente : " +
                DonneesGrandsDecors.FbxCaisse); }

            // Scène courante : racine, rochers, colliders, récompenses.
            int rochers = 0, colliders = 0, recompenses = 0;
            foreach (var racine in EditorSceneManager.GetActiveScene()
                         .GetRootGameObjects())
            {
                if (racine.name != DonneesGrandsDecors.NomRacine) continue;
                foreach (var r in racine.GetComponentsInChildren<Renderer>())
                    rochers++;
                colliders = racine.GetComponentsInChildren<Collider>().Length;
                recompenses = racine
                    .GetComponentsInChildren<RecompenseExploration>().Length;
            }
            if (rochers > DonneesGrandsDecors.RochersMaxParScene)
                Debug.LogWarning("[Grands décors] " + rochers +
                    " renderers de rochers en scène, plafond " +
                    DonneesGrandsDecors.RochersMaxParScene +
                    " — mesurer draw calls en Play (RTX 3050).");
            Debug.Log("[Grands décors] Validation : " + erreurs +
                " erreur(s), catalogue " + catalogue.Count + " cartes / " +
                scenes.Count + " scènes ; scène courante : " + rochers +
                " renderers rochers, " + colliders + " colliders, " +
                recompenses + " récompenses. Contrôle éditeur seulement, " +
                "pas un Play Mode.");
        }
    }
}
