// Aubelia Online — T1 Monde : outils de pose (intégration seulement).
// Le code ne dessine rien : il pose des images/modèles existants sur des
// supports plats (disque de place, rubans de chemin suivant le sol),
// ajoute colliders et ancrages. Les formes de support (disque/anneau/
// ruban) sont de l'alignement au sol, pas du design : tout le visuel vient
// des textures PBR et images du projet.
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Aubelia.PortComplet.Monde.T1.Editor
{
    public static class OutilsPoseT1
    {
        // Fusion statique (static batching) d'un decor fixe, inline :
        // le lot sol-reference transfere sur le PC ne depend d'aucun
        // module PerfLod absent du projet de Dave (erreur CS0234
        // constatee en QA directe le 2026-12-15). BatchingStatic
        // seulement, piece toujours deplacable dans l'editeur.
        static void MarquerFusionStatique(GameObject go)
        {
            if (go == null) return;
            var flags = GameObjectUtility.GetStaticEditorFlags(go);
            GameObjectUtility.SetStaticEditorFlags(go,
                flags | StaticEditorFlags.BatchingStatic);
        }

        /// <summary>
        /// Hauteur du sol par raycast éditeur, en ignorant bâtiments, fontaine,
        /// arbres et props : seuls TerrainCollider et sols nommés comptent.
        /// </summary>
        public static float HauteurSol(float x, float z, float repli)
        {
            var touches = Physics.RaycastAll(new Vector3(x, 80f, z), Vector3.down, 160f);
            float meilleure = float.NaN;
            foreach (var t in touches)
            {
                bool sol = t.collider is TerrainCollider
                    || t.collider.gameObject.name.IndexOf("Sol", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || t.collider.gameObject.name.IndexOf("Terrain", System.StringComparison.OrdinalIgnoreCase) >= 0
                    || t.collider.gameObject.name.IndexOf("Prairie", System.StringComparison.OrdinalIgnoreCase) >= 0;
                if (sol && (float.IsNaN(meilleure) || t.point.y > meilleure))
                    meilleure = t.point.y;
            }
            return float.IsNaN(meilleure) ? repli : meilleure;
        }

        public delegate float FonctionHauteur(float x, float z);

        // Tiers de tri des transparents au sol (audit nuit 2026-12-15
        // P0-5, modele Godot sol3d_ville.gd) : un seul niveau -20 pour
        // tous faisait basculer l'ordre par distance des centres quand
        // deux transparents se chevauchent (toiles sur brume, glace sur
        // chemin). Eau/glace/marais sous les sols/anneaux, brume/toiles
        // au-dessus, tous AVANT ombre de contact (9), sprites
        // personnages (10) et bulle PNJ (11-12) : le correctif « tete
        // seule visible » derriere le disque de place reste intact.
        public const int TriEauGlaceMarais = -30;
        public const int TriSolTransparent = -20;
        public const int TriBrumeToiles = -10;
        // Panneaux image / rideau de cascade (verticaux transparents) :
        // entre les sols au sol et l'ombre/sprites, jamais par-dessus
        // un personnage.
        public const int TriPanneauCascade = 5;

        static GameObject MeshAuSol(Transform parent, string nom, Mesh mesh,
                                    Material materiau, bool collider,
                                    int triTransparent = TriSolTransparent)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rendu = go.AddComponent<MeshRenderer>();
            rendu.sharedMaterial = materiau;
            // Sol transparent (disque de place, plaques alpha) trie
            // AVANT ombres de contact (9) et personnages (10) : sinon
            // le tri par distance du centre du disque le redessine
            // par-dessus les PNJ derriere son centre - tete seule
            // visible (Dave 2026-12-15). Tier selon le type (voir
            // constantes ci-dessus), defaut sols/anneaux -20 : les
            // appels existants sans parametre gardent l'ancien tri.
            // Files transparentes 2997-3000 incluses : avant, le
            // seuil >= 3000 laissait chemin (2997), berge (2998) et
            // lit (2999) au tri 0, dessines apres l'eau (-30) qui
            // disparaissait sous eux (ruisseau des Abords invisible,
            // capture Dave 2026-12-17). Les opaques (< 2900) gardent
            // le tri par defaut.
            if (materiau != null && materiau.renderQueue >= 2900)
                rendu.sortingOrder = triTransparent;
            rendu.receiveShadows = true;
            rendu.shadowCastingMode = ShadowCastingMode.Off;
            MarquerFusionStatique(go); // sol fixe
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = mesh;
            return go;
        }

        /// <summary>Disque plat suivant le sol (place pavée), UV planaires monde.</summary>
        public static GameObject Disque(Transform parent, string nom, Vector2 centre,
                                        float rayon, Material materiau, float tuileMetres,
                                        float decalageY, FonctionHauteur hauteur,
                                        int triTransparent = TriSolTransparent)
        {
            const int segments = 64;
            float[] anneaux = { 0f, 0.35f, 0.7f, 1f };
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int a = 0; a < anneaux.Length; a++)
            {
                int n = a == 0 ? 1 : segments;
                for (int i = 0; i < n; i++)
                {
                    float angle = i / (float)segments * Mathf.PI * 2f;
                    float x = centre.x + Mathf.Cos(angle) * rayon * anneaux[a];
                    float z = centre.y + Mathf.Sin(angle) * rayon * anneaux[a];
                    sommets.Add(new Vector3(x, hauteur(x, z) + decalageY, z));
                    uvs.Add(new Vector2(x / tuileMetres, z / tuileMetres));
                }
            }
            // Centre (0) -> premier anneau (1..segments)
            for (int i = 0; i < segments; i++)
                triangles.AddRange(new[] { 0, 1 + (i + 1) % segments, 1 + i });
            for (int a = 1; a < anneaux.Length - 1; a++)
            {
                int debutA = 1 + (a - 1) * segments;
                int debutB = 1 + a * segments;
                for (int i = 0; i < segments; i++)
                {
                    int i2 = (i + 1) % segments;
                    triangles.AddRange(new[]
                    {
                        debutA + i, debutB + i2, debutB + i,
                        debutA + i, debutA + i2, debutB + i2,
                    });
                }
            }
            return MeshAuSol(parent, nom, VersMesh(nom, sommets, uvs, triangles),
                             materiau, false, triTransparent);
        }

        /// <summary>Anneau plat suivant le sol (transition pavés -> terre -> herbe).</summary>
        public static GameObject Anneau(Transform parent, string nom, Vector2 centre,
                                        float rayonInterieur, float rayonExterieur,
                                        Material materiau, float tuileMetres,
                                        float decalageY, FonctionHauteur hauteur,
                                        int triTransparent = TriSolTransparent)
        {
            const int segments = 64;
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int a = 0; a < 2; a++)
            {
                float rayon = a == 0 ? rayonInterieur : rayonExterieur;
                for (int i = 0; i < segments; i++)
                {
                    float angle = i / (float)segments * Mathf.PI * 2f;
                    float x = centre.x + Mathf.Cos(angle) * rayon;
                    float z = centre.y + Mathf.Sin(angle) * rayon;
                    sommets.Add(new Vector3(x, hauteur(x, z) + decalageY, z));
                    uvs.Add(new Vector2(x / tuileMetres, z / tuileMetres));
                }
            }
            for (int i = 0; i < segments; i++)
            {
                int i2 = (i + 1) % segments;
                triangles.AddRange(new[]
                {
                    i, segments + i2, segments + i,
                    i, i2, segments + i2,
                });
            }
            return MeshAuSol(parent, nom, VersMesh(nom, sommets, uvs, triangles),
                             materiau, false, triTransparent);
        }

        /// <summary>
        /// Ruban de chemin large et organique : axe en courbe de Bézier
        /// quadratique, largeur qui respire (bords irréguliers), suit le sol.
        /// </summary>
        public static GameObject Chemin(Transform parent, string nom,
                                        Vector2 depart, Vector2 controle, Vector2 arrivee,
                                        float largeur, Material materiau, float tuileMetres,
                                        float decalageY, FonctionHauteur hauteur,
                                        float graine = 0f,
                                        int triTransparent = TriSolTransparent)
        {
            float longueurApprox = Vector2.Distance(depart, controle)
                                 + Vector2.Distance(controle, arrivee);
            int pas = Mathf.Max(16, Mathf.RoundToInt(longueurApprox / 0.65f));
            // 5 colonnes : bords organiques jitterés (jamais deux lignes
            // droites parallèles), centre légèrement bombé en UV.
            float[] colonnes = { -1f, -0.5f, 0f, 0.5f, 1f };
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            float distance = 0f;
            Vector2 precedent = depart;
            for (int i = 0; i <= pas; i++)
            {
                float t = i / (float)pas;
                Vector2 p = Bezier(depart, controle, arrivee, t);
                Vector2 tangente = (Bezier(depart, controle, arrivee,
                                           Mathf.Min(1f, t + 0.01f)) - p).normalized;
                if (tangente.sqrMagnitude < 0.01f) tangente = Vector2.up;
                Vector2 cote = new Vector2(-tangente.y, tangente.x);
                // Largeur organique : jamais un couloir de largeur constante.
                float respire = 1f + 0.20f * Mathf.Sin(t * 7.1f + graine)
                                  + 0.11f * Mathf.Sin(t * 15.7f + graine * 2.7f)
                                  + 0.05f * Mathf.Sin(t * 31f + graine * 4.1f);
                float demi = largeur * 0.5f * respire;
                if (i > 0) distance += Vector2.Distance(p, precedent);
                precedent = p;
                for (int c = 0; c < colonnes.Length; c++)
                {
                    float f = colonnes[c];
                    // Jitter de bord seulement (colonnes extrêmes) :
                    // dents organiques le long du chemin, centre stable.
                    float jitter = Mathf.Abs(f) > 0.9f
                        ? 0.16f * Mathf.Sin(t * 43f + graine * 5.3f + f * 2.1f)
                        + 0.09f * Mathf.Sin(t * 71f + graine * 3.7f)
                        : 0f;
                    Vector2 q = p + cote * (f * demi * (1f + jitter))
                                  + tangente * (jitter * 0.6f);
                    sommets.Add(new Vector3(q.x,
                        hauteur(q.x, q.y) + decalageY, q.y));
                    uvs.Add(new Vector2((f * 0.5f + 0.5f) * largeur / tuileMetres,
                                        distance / tuileMetres));
                }
                if (i > 0)
                {
                    int a = (i - 1) * colonnes.Length;
                    int b = i * colonnes.Length;
                    for (int c = 0; c < colonnes.Length - 1; c++)
                        triangles.AddRange(new[]
                            { a + c, a + c + 1, b + c, a + c + 1, b + c + 1, b + c });
                }
            }
            return MeshAuSol(parent, nom, VersMesh(nom, sommets, uvs, triangles),
                             materiau, false, triTransparent);
        }

        static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * b + t * t * c;
        }

        /// <summary>
        /// Ruban CONTINU le long d'une polyligne d'axe échantillonnée
        /// (Abords 2026-12-16 : chemin de terre et ruisseau). Contraire
        /// de Chemin() : aucun jitter de bord, aucune respiration
        /// rapide, aucun joint de tronçon — la demi-largeur est fournie
        /// par point et ne varie que lentement, le fondu de bord est
        /// dans l'alpha de l'image (U = travers 0..1 une fois,
        /// V = distance / tuileV). Avant : dents de scie opaques du
        /// chemin et dalles rectangulaires du ruisseau en Play.
        /// platTravers : Y du centre imposé à toute la rangée (surface
        /// d'eau logique, plate en travers) ; sinon chaque sommet suit
        /// la hauteur du sol + decalageY + Y du centre (décalage
        /// vertical par rangée, ex. extrémités enfoncées ; 0 = chemin).
        /// Le code pose seulement ; tout le visuel est dans l'image.
        /// </summary>
        public static GameObject RubanContinu(Transform parent, string nom,
            List<Vector3> centres, List<float> demiLargeurs,
            Material materiau, float tuileV, float decalageY,
            FonctionHauteur hauteur, bool platTravers = false,
            int triTransparent = TriSolTransparent)
        {
            float[] colonnes = { -1f, -0.72f, -0.45f, -0.2f, 0f,
                                 0.2f, 0.45f, 0.72f, 1f };
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            float distance = 0f;
            for (int i = 0; i < centres.Count; i++)
            {
                Vector3 c = centres[i];
                Vector3 avant = centres[Mathf.Max(0, i - 1)];
                Vector3 apres = centres[Mathf.Min(centres.Count - 1, i + 1)];
                Vector2 tangente = new Vector2(apres.x - avant.x,
                                               apres.z - avant.z);
                if (tangente.sqrMagnitude < 0.0001f) tangente = Vector2.up;
                tangente = tangente.normalized;
                Vector2 cote = new Vector2(-tangente.y, tangente.x);
                if (i > 0)
                    distance += Vector2.Distance(
                        new Vector2(c.x, c.z),
                        new Vector2(centres[i - 1].x, centres[i - 1].z));
                foreach (float f in colonnes)
                {
                    float x = c.x + cote.x * f * demiLargeurs[i];
                    float z = c.z + cote.y * f * demiLargeurs[i];
                    float y = platTravers ? c.y + decalageY
                                          : hauteur(x, z) + decalageY + c.y;
                    sommets.Add(new Vector3(x, y, z));
                    uvs.Add(new Vector2(f * 0.5f + 0.5f, distance / tuileV));
                }
                if (i > 0)
                {
                    int a = (i - 1) * colonnes.Length;
                    int b = i * colonnes.Length;
                    for (int k = 0; k < colonnes.Length - 1; k++)
                        triangles.AddRange(new[]
                            { a + k, a + k + 1, b + k,
                              a + k + 1, b + k + 1, b + k });
                }
            }
            return MeshAuSol(parent, nom,
                VersMesh(nom, sommets, uvs, triangles),
                materiau, false, triTransparent);
        }

        static Mesh VersMesh(string nom, List<Vector3> sommets,
                             List<Vector2> uvs, List<int> triangles)
        {
            var mesh = new Mesh { name = nom };
            mesh.SetVertices(sommets);
            var normales = new Vector3[sommets.Count];
            for (int i = 0; i < normales.Length; i++) normales[i] = Vector3.up;
            mesh.SetNormals(normales);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }


        static float FacteurBord(float angle, float graine, float amplitude)
        {
            return 1f + amplitude * (0.55f * Mathf.Sin(angle * 3f + graine)
                + 0.30f * Mathf.Sin(angle * 7f + graine * 1.7f)
                + 0.15f * Mathf.Sin(angle * 13f + graine * 2.9f));
        }

        /// <summary>Disque à bord organique : la place n'est plus un cercle parfait.</summary>
        public static GameObject DisqueIrregulier(Transform parent, string nom,
            Vector2 centre, float rayon, Material materiau, float tuileMetres,
            float decalageY, FonctionHauteur hauteur, float graine = 0f,
            float amplitude = 0.055f, int triTransparent = TriSolTransparent)
        {
            const int segments = 128;
            float[] anneaux = { 0f, 0.28f, 0.55f, 0.78f, 0.92f, 1f };
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int a = 0; a < anneaux.Length; a++)
            {
                int n = a == 0 ? 1 : segments;
                for (int i = 0; i < n; i++)
                {
                    float angle = i / (float)segments * Mathf.PI * 2f;
                    float bord = Mathf.Lerp(1f,
                        FacteurBord(angle, graine, amplitude),
                        Mathf.Pow(anneaux[a], 2.2f));
                    float x = centre.x + Mathf.Cos(angle) * rayon * anneaux[a] * bord;
                    float z = centre.y + Mathf.Sin(angle) * rayon * anneaux[a] * bord;
                    sommets.Add(new Vector3(x, hauteur(x, z) + decalageY, z));
                    uvs.Add(new Vector2(x / tuileMetres, z / tuileMetres));
                }
            }
            for (int i = 0; i < segments; i++)
                triangles.AddRange(new[] { 0, 1 + (i + 1) % segments, 1 + i });
            for (int a = 1; a < anneaux.Length - 1; a++)
            {
                int debutA = 1 + (a - 1) * segments;
                int debutB = 1 + a * segments;
                for (int i = 0; i < segments; i++)
                {
                    int i2 = (i + 1) % segments;
                    triangles.AddRange(new[]
                    {
                        debutA + i, debutB + i2, debutB + i,
                        debutA + i, debutA + i2, debutB + i2,
                    });
                }
            }
            return MeshAuSol(parent, nom, VersMesh(nom, sommets, uvs, triangles),
                             materiau, false, triTransparent);
        }

        /// <summary>
        /// Disque image régulière UV 0..1 inscrit (place en anneaux
        /// concentriques générée en image, Dave 2026-12-15 soir) :
        /// aucun facteur de bord, les anneaux de l'image restent
        /// concentriques ; le fondu au pourtour est dans l'alpha de
        /// l'image. Le code pose seulement.
        /// </summary>
        public static GameObject DisqueImage(Transform parent, string nom,
            Vector2 centre, float rayon, Material materiau,
            float decalageY, FonctionHauteur hauteur,
            int triTransparent = TriSolTransparent)
        {
            const int segments = 160;
            float[] anneaux = { 0f, 0.25f, 0.5f, 0.75f, 0.9f, 1f };
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int a = 0; a < anneaux.Length; a++)
            {
                int n = a == 0 ? 1 : segments;
                for (int i = 0; i < n; i++)
                {
                    float angle = i / (float)segments * Mathf.PI * 2f;
                    float lx = Mathf.Cos(angle) * anneaux[a];
                    float lz = Mathf.Sin(angle) * anneaux[a];
                    float x = centre.x + lx * rayon;
                    float z = centre.y + lz * rayon;
                    sommets.Add(new Vector3(x, hauteur(x, z) + decalageY, z));
                    uvs.Add(new Vector2(lx * 0.5f + 0.5f, lz * 0.5f + 0.5f));
                }
            }
            for (int i = 0; i < segments; i++)
                triangles.AddRange(new[] { 0, 1 + (i + 1) % segments, 1 + i });
            for (int a = 1; a < anneaux.Length - 1; a++)
            {
                int debutA = 1 + (a - 1) * segments;
                int debutB = 1 + a * segments;
                for (int i = 0; i < segments; i++)
                {
                    int i2 = (i + 1) % segments;
                    triangles.AddRange(new[]
                    {
                        debutA + i, debutB + i2, debutB + i,
                        debutA + i, debutA + i2, debutB + i2,
                    });
                }
            }
            var go = MeshAuSol(parent, nom,
                VersMesh(nom, sommets, uvs, triangles), materiau, false,
                triTransparent);
            go.GetComponent<MeshRenderer>().receiveShadows = true;
            return go;
        }

        /// <summary>
        /// Nappe de sol continue (grille suivant le terrain, UV monde) :
        /// premier plan en terre texturée d'une seule pièce, sans
        /// plaques ni îlots angulaires (Dave 2026-12-15 soir). Le code
        /// pose seulement ; le détail est dans l'image de texture.
        /// </summary>
        public static GameObject NappeSol(Transform parent, string nom,
            Vector2 coinMin, Vector2 coinMax, Material materiau,
            float tuileMetres, float decalageY, FonctionHauteur hauteur,
            int triTransparent = TriSolTransparent)
        {
            const float pas = 2f;
            int nx = Mathf.Max(2, Mathf.RoundToInt((coinMax.x - coinMin.x) / pas));
            int nz = Mathf.Max(2, Mathf.RoundToInt((coinMax.y - coinMin.y) / pas));
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
            {
                float x = Mathf.Lerp(coinMin.x, coinMax.x, i / (float)nx);
                float z = Mathf.Lerp(coinMin.y, coinMax.y, j / (float)nz);
                sommets.Add(new Vector3(x, hauteur(x, z) + decalageY, z));
                uvs.Add(new Vector2(x / tuileMetres, z / tuileMetres));
            }
            for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int a = j * (nx + 1) + i;
                triangles.AddRange(new[]
                    { a, a + nx + 1, a + 1, a + 1, a + nx + 1, a + nx + 2 });
            }
            var go = MeshAuSol(parent, nom,
                VersMesh(nom, sommets, uvs, triangles), materiau, false,
                triTransparent);
            go.GetComponent<MeshRenderer>().receiveShadows = true;
            return go;
        }

        /// <summary>Anneau de transition à bords irréguliers des deux côtés.</summary>
        public static GameObject AnneauIrregulier(Transform parent, string nom,
            Vector2 centre, float rayonInterieur, float rayonExterieur,
            Material materiau, float tuileMetres, float decalageY,
            FonctionHauteur hauteur, float graine = 0f, float amplitude = 0.07f,
            int triTransparent = TriSolTransparent)
        {
            const int segments = 128;
            const int rangees = 5;
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int a = 0; a < rangees; a++)
            {
                float t = a / (float)(rangees - 1);
                float rayon = Mathf.Lerp(rayonInterieur, rayonExterieur, t);
                for (int i = 0; i < segments; i++)
                {
                    float angle = i / (float)segments * Mathf.PI * 2f;
                    float bord = FacteurBord(angle, graine + t * 1.35f, amplitude);
                    float x = centre.x + Mathf.Cos(angle) * rayon * bord;
                    float z = centre.y + Mathf.Sin(angle) * rayon * bord;
                    sommets.Add(new Vector3(x, hauteur(x, z) + decalageY, z));
                    uvs.Add(new Vector2(x / tuileMetres, z / tuileMetres));
                }
            }
            for (int a = 0; a < rangees - 1; a++)
            {
                int debutA = a * segments;
                int debutB = (a + 1) * segments;
                for (int i = 0; i < segments; i++)
                {
                    int i2 = (i + 1) % segments;
                    triangles.AddRange(new[]
                    {
                        debutA + i, debutB + i2, debutB + i,
                        debutA + i, debutA + i2, debutB + i2,
                    });
                }
            }
            return MeshAuSol(parent, nom, VersMesh(nom, sommets, uvs, triangles),
                             materiau, false, triTransparent);
        }

        /// <summary>Anneau elliptique irrégulier (rue en anneau de la
        /// ville vaste, Dave 2026-12-16) : mêmes bords organiques que
        /// AnneauIrregulier, rayons X/Z distincts.</summary>
        public static GameObject AnneauElliptiqueIrregulier(Transform parent,
            string nom, Vector2 centre, Vector2 rayonInterieur,
            Vector2 rayonExterieur, Material materiau, float tuileMetres,
            float decalageY, FonctionHauteur hauteur, float graine = 0f,
            float amplitude = 0.035f,
            int triTransparent = TriSolTransparent)
        {
            const int segments = 192;
            const int rangees = 5;
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int a = 0; a < rangees; a++)
            {
                float t = a / (float)(rangees - 1);
                Vector2 rayon = Vector2.Lerp(rayonInterieur, rayonExterieur, t);
                for (int i = 0; i < segments; i++)
                {
                    float angle = i / (float)segments * Mathf.PI * 2f;
                    float bord = FacteurBord(angle, graine + t * 1.35f, amplitude);
                    float x = centre.x + Mathf.Cos(angle) * rayon.x * bord;
                    float z = centre.y + Mathf.Sin(angle) * rayon.y * bord;
                    sommets.Add(new Vector3(x, hauteur(x, z) + decalageY, z));
                    uvs.Add(new Vector2(x / tuileMetres, z / tuileMetres));
                }
            }
            for (int a = 0; a < rangees - 1; a++)
            {
                int debutA = a * segments;
                int debutB = (a + 1) * segments;
                for (int i = 0; i < segments; i++)
                {
                    int i2 = (i + 1) % segments;
                    triangles.AddRange(new[]
                    {
                        debutA + i, debutB + i2, debutB + i,
                        debutA + i, debutA + i2, debutB + i2,
                    });
                }
            }
            return MeshAuSol(parent, nom, VersMesh(nom, sommets, uvs, triangles),
                             materiau, false, triTransparent);
        }

        /// <summary>Disque elliptique irrégulier suivant le sol (nappe
        /// roche/pierre de la ville vaste sous les rues pavées).</summary>
        public static GameObject DisqueElliptiqueIrregulier(Transform parent,
            string nom, Vector2 centre, Vector2 rayons, Material materiau,
            float tuileMetres, float decalageY, FonctionHauteur hauteur,
            float graine = 0f, float amplitude = 0.025f,
            int triTransparent = TriSolTransparent)
        {
            const int segments = 192;
            float[] anneaux = { 0f, 0.18f, 0.38f, 0.58f, 0.76f, 0.9f, 1f };
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int a = 0; a < anneaux.Length; a++)
            {
                int n = a == 0 ? 1 : segments;
                for (int i = 0; i < n; i++)
                {
                    float angle = i / (float)segments * Mathf.PI * 2f;
                    float bord = Mathf.Lerp(1f,
                        FacteurBord(angle, graine, amplitude),
                        Mathf.Pow(anneaux[a], 2.2f));
                    float x = centre.x + Mathf.Cos(angle) * rayons.x
                              * anneaux[a] * bord;
                    float z = centre.y + Mathf.Sin(angle) * rayons.y
                              * anneaux[a] * bord;
                    sommets.Add(new Vector3(x, hauteur(x, z) + decalageY, z));
                    uvs.Add(new Vector2(x / tuileMetres, z / tuileMetres));
                }
            }
            for (int i = 0; i < segments; i++)
                triangles.AddRange(new[] { 0, 1 + (i + 1) % segments, 1 + i });
            for (int a = 1; a < anneaux.Length - 1; a++)
            {
                int debutA = 1 + (a - 1) * segments;
                int debutB = 1 + a * segments;
                for (int i = 0; i < segments; i++)
                {
                    int i2 = (i + 1) % segments;
                    triangles.AddRange(new[]
                    {
                        debutA + i, debutB + i2, debutB + i,
                        debutA + i, debutA + i2, debutB + i2,
                    });
                }
            }
            return MeshAuSol(parent, nom, VersMesh(nom, sommets, uvs, triangles),
                             materiau, false, triTransparent);
        }

        /// <summary>
        /// Plaque image alpha posée au sol sur un disque à bord
        /// IRRÉGULIER (plus jamais un quad : le rectangle se lisait en
        /// Play, Dave 2026-12-15). UV 0..1 sur la plaque, bord dentelé
        /// qui casse toute couture circulaire/droite.
        /// </summary>
        public static GameObject PlaqueSol(Transform parent, string nom,
            Vector2 centre, Vector2 taille, float yawDeg, Material materiau,
            FonctionHauteur hauteur, float decalageY = 0.075f,
            int triTransparent = TriSolTransparent)
        {
            const int segments = 40;
            float[] anneaux = { 0f, 0.45f, 0.78f, 1f };
            float graine = nom.Length * 1.618f + centre.x * 0.37f + centre.y * 0.53f;
            float yaw = yawDeg * Mathf.Deg2Rad;
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int a = 0; a < anneaux.Length; a++)
            {
                int n = a == 0 ? 1 : segments;
                for (int i = 0; i < n; i++)
                {
                    float angle = i / (float)segments * Mathf.PI * 2f;
                    float bord = Mathf.Lerp(1f,
                        FacteurBord(angle, graine, 0.30f),
                        Mathf.Pow(anneaux[a], 2f));
                    float lx = Mathf.Cos(angle) * anneaux[a] * bord;
                    float lz = Mathf.Sin(angle) * anneaux[a] * bord;
                    float rx = lx * Mathf.Cos(yaw) - lz * Mathf.Sin(yaw);
                    float rz = lx * Mathf.Sin(yaw) + lz * Mathf.Cos(yaw);
                    float x = centre.x + rx * taille.x * 0.5f;
                    float z = centre.y + rz * taille.y * 0.5f;
                    sommets.Add(new Vector3(x, hauteur(x, z) + decalageY, z));
                    uvs.Add(new Vector2(lx * 0.5f + 0.5f, lz * 0.5f + 0.5f));
                }
            }
            for (int i = 0; i < segments; i++)
                triangles.AddRange(new[] { 0, 1 + (i + 1) % segments, 1 + i });
            for (int a = 1; a < anneaux.Length - 1; a++)
            {
                int debutA = a == 1 ? 1 : 1 + (a - 1) * segments;
                int debutB = 1 + a * segments;
                for (int i = 0; i < segments; i++)
                {
                    int i2 = (i + 1) % segments;
                    triangles.AddRange(new[]
                    {
                        debutA + i, debutB + i2, debutB + i,
                        debutA + i, debutA + i2, debutB + i2,
                    });
                }
            }
            var go = MeshAuSol(parent, nom,
                VersMesh(nom, sommets, uvs, triangles), materiau, false,
                triTransparent);
            // Une plaque transparente qui reçoit les ombres montre sa
            // forme (ombre clippée) en Play ; le sol dessous les reçoit.
            go.GetComponent<MeshRenderer>().receiveShadows = false;
            return go;
        }

        /// <summary>Boîte texturée posée (banc, étal, pilier) avec collider.</summary>
        public static GameObject Boite(Transform parent, string nom, Vector3 position,
                                       Vector3 taille, Material materiau,
                                       float yawDeg = 0f, float inclinaisonDeg = 0f,
                                       bool collider = true, bool statique = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nom;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(inclinaisonDeg, yawDeg, 0f);
            go.transform.localScale = taille;
            var rendu = go.GetComponent<MeshRenderer>();
            rendu.sharedMaterial = materiau;
            rendu.shadowCastingMode = ShadowCastingMode.On;
            rendu.receiveShadows = true;
            // Fusion statique (PERF/LOD) sauf piece mobile (statique:false,
            // ex. volant de vanne qui tourne en jeu).
            if (statique) MarquerFusionStatique(go);
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Cylindre texturé/teinté posé (poteau de lampadaire, tronc mort).</summary>
        public static GameObject Cylindre(Transform parent, string nom, Vector3 position,
                                          float rayon, float hauteur, Material materiau,
                                          bool collider = true, bool statique = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = nom;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = new Vector3(rayon * 2f, hauteur * 0.5f, rayon * 2f);
            var rendu = go.GetComponent<MeshRenderer>();
            rendu.sharedMaterial = materiau;
            rendu.shadowCastingMode = ShadowCastingMode.On;
            rendu.receiveShadows = true;
            if (statique) MarquerFusionStatique(go);
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>
        /// Clôture basse en bois (poteaux + 2 lisses) le long d'un segment
        /// au sol, colliders sur poteaux et lisses : bordure lisible de
        /// chemin, hauteur 0,85 m, jamais un mur. Le code pose des
        /// planches texturées existantes, il ne dessine rien.
        /// </summary>
        public static GameObject ClotureBasse(Transform parent, string nom,
                                              Vector2 debut, Vector2 fin,
                                              FonctionHauteur hauteur,
                                              Material materiau)
        {
            var racine = new GameObject(nom);
            racine.transform.SetParent(parent, false);
            Vector2 axe = fin - debut;
            float longueur = axe.magnitude;
            // Boite : longueur locale X, yaw Unity X -> (cos, 0, -sin).
            float yawDeg = -Mathf.Atan2(axe.y, axe.x) * Mathf.Rad2Deg;
            int nbPoteaux = Mathf.Max(2, Mathf.RoundToInt(longueur / 1.35f) + 1);
            for (int i = 0; i < nbPoteaux; i++)
            {
                Vector2 p = Vector2.Lerp(debut, fin, i / (float)(nbPoteaux - 1));
                Boite(racine.transform, "Poteau clôture",
                    new Vector3(p.x, hauteur(p.x, p.y) + 0.42f, p.y),
                    new Vector3(0.11f, 0.85f, 0.11f), materiau, yawDeg);
            }
            Vector2 milieu = (debut + fin) * 0.5f;
            float yMilieu = hauteur(milieu.x, milieu.y);
            foreach (float y in new[] { 0.38f, 0.68f })
                Boite(racine.transform, "Lisse clôture",
                    new Vector3(milieu.x, yMilieu + y, milieu.y),
                    new Vector3(longueur, 0.08f, 0.05f), materiau, yawDeg);
            return racine;
        }

        /// <summary>
        /// Image existante en quads croisés plantés au sol (buisson, arbre) :
        /// volume lisible sous tous les angles, ombre portée, collider tronc.
        /// Ce n'est pas un modèle 3D sculpté — défaut nommé dans la doc T1.
        /// </summary>
        public static GameObject ImageCroisee(Transform parent, string nom,
                                              Vector3 positionSol, float hauteur,
                                              Material materiau, Texture2D texture,
                                              float yawDeg, float rayonCollider)
        {
            float ratio = texture != null && texture.height > 0
                ? (float)texture.width / texture.height : 1f;
            var racine = new GameObject(nom);
            racine.transform.SetParent(parent, false);
            racine.transform.position = positionSol;
            racine.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            for (int i = 0; i < 2; i++)
            {
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = nom + " (image croisée " + (i + 1) + ")";
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.transform.SetParent(racine.transform, false);
                quad.transform.localPosition = Vector3.up * (hauteur * 0.5f);
                quad.transform.localRotation = Quaternion.Euler(0f, i * 90f, 0f);
                quad.transform.localScale = new Vector3(hauteur * ratio, hauteur, 1f);
                var rendu = quad.GetComponent<MeshRenderer>();
                rendu.sharedMaterial = materiau;
                rendu.shadowCastingMode = ShadowCastingMode.On;
                rendu.receiveShadows = true;
                MarquerFusionStatique(quad);
            }
            if (rayonCollider > 0f)
            {
                var col = racine.AddComponent<CapsuleCollider>();
                col.radius = rayonCollider;
                col.height = Mathf.Max(hauteur * 0.7f, rayonCollider * 2f);
                col.center = Vector3.up * (col.height * 0.5f);
            }
            return racine;
        }

        /// <summary>Modèle FBX existant (PolyHaven CC0) posé à taille cible en mètres.</summary>
        public static GameObject ModeleExistant(Transform parent, string nom,
                                                string cheminFbx, Vector3 positionSol,
                                                float tailleCible, float yawDeg,
                                                Material materiauRemplacement)
        {
            var modele = AssetDatabase.LoadAssetAtPath<GameObject>(cheminFbx);
            if (modele == null)
            {
                Debug.LogWarning("[T1] Modèle introuvable : " + cheminFbx);
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(modele);
            go.name = nom;
            go.transform.SetParent(parent, false);
            var bornes = new Bounds(go.transform.position, Vector3.zero);
            foreach (var rendu in go.GetComponentsInChildren<Renderer>())
                bornes.Encapsulate(rendu.bounds);
            float tailleNative = Mathf.Max(bornes.size.x, bornes.size.z);
            if (tailleNative < 0.01f) tailleNative = 1f;
            float echelle = tailleCible / tailleNative;
            go.transform.localScale = Vector3.one * echelle;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            // Pied du modèle au sol (les FBX PolyHaven ont l'origine au centre).
            go.transform.position = new Vector3(positionSol.x,
                positionSol.y + bornes.extents.y * echelle, positionSol.z);
            foreach (var rendu in go.GetComponentsInChildren<Renderer>())
            {
                if (materiauRemplacement != null && rendu is MeshRenderer mr)
                    mr.sharedMaterial = materiauRemplacement;
                rendu.shadowCastingMode = ShadowCastingMode.On;
                rendu.receiveShadows = true;
                MarquerFusionStatique(rendu.gameObject);
            }
            var col = go.AddComponent<BoxCollider>();
            col.center = bornes.center; // unités locales du FBX, l'échelle s'applique
            col.size = bornes.size;
            return go;
        }

        /// <summary>Pose un ancrage T1 (PointAncrageMonde + trigger si portail).</summary>
        public static GameObject PoserAncrage(Transform parent, AncrageT1 ancrage,
                                              float hauteurSol)
        {
            var go = new GameObject(ancrage.Nom);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(ancrage.Position.x, hauteurSol,
                                                ancrage.Position.z);
            go.transform.rotation = Quaternion.Euler(0f, ancrage.YawDeg, 0f);
            var marqueur = go.AddComponent<PointAncrageMonde>();
            marqueur.ZoneId = ancrage.ZoneId;
            marqueur.Nom = ancrage.Nom;
            marqueur.Type = ancrage.Type;
            marqueur.Note = ancrage.Note;
            if (ancrage.Type == TypeAncrage.Portail)
            {
                var col = go.AddComponent<BoxCollider>();
                col.isTrigger = true;
                col.size = new Vector3(6f, 3.5f, 2f);
                col.center = Vector3.up * 1.75f;
                marqueur.ZoneCible = ancrage.ZoneId == "ville" ? "abords"
                    : ancrage.Nom.Contains("foret") ? "foret" : "ville";
                marqueur.SpawnCible = ancrage.ZoneId == "ville" ? "spawn_depuis_ville"
                    : ancrage.Nom.Contains("foret") ? "spawn_depuis_abords" : "spawn_joueur";
                marqueur.Gate = "";
            }
            return go;
        }

        /// <summary>
        /// Racine de lot idempotente : remplace l'ancienne du meme nom,
        /// sans jamais toucher aux placements de Dave (audit nuit
        /// 2026-12-15 P0-3a/b, placements de Dave font foi).
        /// - Plus de GameObject.Find global : avec parent, seul l'enfant
        ///   direct de ce parent portant le nom exact est remplace ;
        ///   sans parent, seule une racine de la scene active au nom
        ///   exact et sans parent est remplacee. Un objet de Dave portant
        ///   le meme nom ailleurs (enfant, autre scene additive) survit.
        /// - Convention « Dave* » : tout descendant nomme Dave* (le plus
        ///   haut de chaque branche) est detache a la scene avant
        ///   destruction, position monde conservee, puis remis sous la
        ///   nouvelle racine. Nommer Dave... tout placement manuel pose
        ///   dans une racine builder pour le proteger des rebuilds.
        /// </summary>
        public static GameObject RacineFraiche(Transform parent, string nom)
        {
            Transform ancien = null;
            if (parent != null)
            {
                // Enfant direct seulement (Transform.Find ne descend pas).
                ancien = parent.Find(nom);
            }
            else
            {
                foreach (var racineScene in
                         SceneManager.GetActiveScene().GetRootGameObjects())
                    if (racineScene.name == nom)
                    { ancien = racineScene.transform; break; }
            }

            var preserves = new List<Transform>();
            if (ancien != null)
            {
                foreach (var descendant in
                         ancien.GetComponentsInChildren<Transform>(true))
                {
                    if (descendant == ancien) continue;
                    if (!descendant.name.StartsWith("Dave",
                            System.StringComparison.OrdinalIgnoreCase))
                        continue;
                    // Ne garder que le Dave* le plus haut de sa branche :
                    // ses propres enfants voyagent avec lui.
                    bool sousAutreDave = false;
                    for (var a = descendant.parent;
                         a != null && a != ancien; a = a.parent)
                        if (a.name.StartsWith("Dave",
                                System.StringComparison.OrdinalIgnoreCase))
                        { sousAutreDave = true; break; }
                    if (!sousAutreDave) preserves.Add(descendant);
                }
                // Detacher AVANT destruction, monde conserve.
                foreach (var preserve in preserves)
                    preserve.SetParent(null, true);
                Object.DestroyImmediate(ancien.gameObject);
            }

            var racine = new GameObject(nom);
            if (parent != null) racine.transform.SetParent(parent, false);
            foreach (var preserve in preserves)
                preserve.SetParent(racine.transform, true);
            if (preserves.Count > 0)
                Debug.Log("[OutilsPoseT1] Racine « " + nom + " » reconstruite : " +
                          preserves.Count + " placement(s) Dave* preserve(s).");
            return racine;
        }
        // ----------------------------------------------------------
        // Garde anti-écrasement des placements de Dave (passe totale
        // 2026-12-16) : les menus de rebuild font NewScene + SaveScene
        // par-dessus le fichier de scène — RacineFraiche ne protège
        // Dave* que lors d'une ré-exécution additive dans la scène
        // ouverte, pas lors d'un rebuild complet. Si la scène cible
        // sur disque contient des objets Dave*, le rebuild est REFUSÉ
        // tant qu'ils n'ont pas été exportés en prefab (menu ci-dessous)
        // après la dernière sauvegarde de la scène. Sans Dave*, aucun
        // changement de comportement.
        // ----------------------------------------------------------
        public const string DossierPlacementsDave =
            "Assets/Aubelia/PortComplet/Monde/PlacementsDave";

        public static string CheminExportDave(string cheminScene)
        {
            return DossierPlacementsDave + "/" +
                   Path.GetFileNameWithoutExtension(cheminScene) +
                   "-placements-dave.prefab";
        }

        public static bool GardeRebuildScene(string cheminScene)
        {
            if (string.IsNullOrEmpty(cheminScene) || !File.Exists(cheminScene))
                return true;
            string yaml;
            try { yaml = File.ReadAllText(cheminScene); }
            catch { return true; }
            int n = 0, i = 0;
            while ((i = yaml.IndexOf("m_Name: Dave", i,
                       System.StringComparison.OrdinalIgnoreCase)) >= 0)
            { n++; i += 12; }
            if (n == 0) return true;
            string export = CheminExportDave(cheminScene);
            if (File.Exists(export) &&
                File.GetLastWriteTimeUtc(export) >=
                File.GetLastWriteTimeUtc(cheminScene))
            {
                Debug.LogWarning("[Garde Dave*] " + cheminScene + " contient " +
                    n + " placement(s) Dave* ; export à jour trouvé (" +
                    export + ") : rebuild autorisé, réimporter les " +
                    "placements après le rebuild (menu Placements Dave).");
                return true;
            }
            Debug.LogError("[Garde Dave*] REBUILD REFUSÉ : " + cheminScene +
                " contient " + n + " placement(s) manuel(s) Dave* que " +
                "NewScene+SaveScene écraserait. Ouvrir cette scène, menu " +
                "Aubelia > Placements Dave > Exporter, puis relancer le " +
                "rebuild et réimporter. Aucune scène modifiée.");
            return false;
        }

        [MenuItem("Aubelia/Placements Dave/Exporter les Dave* de la scène courante")]
        public static void ExporterPlacementsDave()
        {
            var scene = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path))
            { Debug.LogError("[Placements Dave] Scène jamais sauvée : Ctrl+S d'abord."); return; }
            var branches = new List<GameObject>();
            foreach (var racine in scene.GetRootGameObjects())
                CollecterDave(racine.transform, branches);
            if (branches.Count == 0)
            { Debug.Log("[Placements Dave] Aucun objet Dave* dans " + scene.path); return; }
            var groupe = new GameObject(
                Path.GetFileNameWithoutExtension(scene.path) + "-placements-dave");
            foreach (var b in branches)
                Object.Instantiate(b, groupe.transform, true);
            Directory.CreateDirectory(DossierPlacementsDave);
            string chemin = CheminExportDave(scene.path);
            PrefabUtility.SaveAsPrefabAsset(groupe, chemin);
            Object.DestroyImmediate(groupe);
            AssetDatabase.SaveAssets();
            Debug.Log("[Placements Dave] " + branches.Count +
                " branche(s) Dave* exportée(s) : " + chemin);
        }

        [MenuItem("Aubelia/Placements Dave/Réimporter les Dave* de la scène courante")]
        public static void ImporterPlacementsDave()
        {
            var scene = SceneManager.GetActiveScene();
            string chemin = CheminExportDave(scene.path);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (prefab == null)
            { Debug.LogError("[Placements Dave] Export introuvable : " + chemin); return; }
            var instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
            if (instance != null)
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Placements Dave] Réimporté dans " + scene.path +
                " : " + chemin + " (vérifier positions, puis Ctrl+S).");
        }

        static void CollecterDave(Transform t, List<GameObject> branches)
        {
            if (t.name.StartsWith("Dave", System.StringComparison.OrdinalIgnoreCase))
            { branches.Add(t.gameObject); return; }
            foreach (Transform enfant in t) CollecterDave(enfant, branches);
        }

    }
}
