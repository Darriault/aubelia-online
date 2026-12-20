// Aubelia Online — T4 Monde élémentaire : outils de pose
// (intégration seulement, aucun design par code). Réutilise les
// supports T1 (ruban de chemin, disque, boîte, image croisée,
// modèle PolyHaven existant) et l'ambiance jour/nuit T2, sans
// modifier ces lots ; les assets générés (terrain, matériaux)
// s'écrivent uniquement sous Monde/T4/.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Aubelia.Physique;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.Monde.T2;
using Aubelia.PortComplet.Monde.ArtP2.Editor;

namespace Aubelia.PortComplet.Monde.T4.Editor
{
    public static class OutilsPoseT4
    {
        public delegate float FonctionHauteurLocale(float x, float z);
        public delegate void FonctionSplat(float x, float z, float[] poids);

        public static float Lisse(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        public static float Alea(System.Random rng, float min, float max)
        { return min + (float)rng.NextDouble() * (max - min); }

        /// <summary>Terrain relief + splatmap depuis les fonctions de la
        /// carte : terrain et placements lisent la même hauteur.</summary>
        public static GameObject ConstruireTerrain(
            Transform parent, string nom, float largeur, float profondeur,
            float hauteurMax, FonctionHauteurLocale hauteur, FonctionSplat splat,
            TerrainLayer[] couches, string nomAssetData, string nomAssetMateriau)
        {
            // Alphamap 256 gardée (le splat évalue le relief 4x par
            // texel : 512 quadruplerait le temps de build des 18
            // cartes) ; les bords de plaques se fondent par les poids
            // doux du splat, pas par la résolution. Basemap 1024 :
            // sol lointain moins mou, coût négligeable.
            const int resH = 257, resA = 256; // 2^n+1 obligatoire (193 cassait le terrain, iter2)
            var data = new TerrainData
            {
                heightmapResolution = resH,
                alphamapResolution = resA,
                baseMapResolution = 1024,
                size = new Vector3(largeur, hauteurMax, profondeur),
            };
            var hauteurs = new float[resH, resH];
            for (int j = 0; j < resH; j++)
                for (int i = 0; i < resH; i++)
                {
                    float x = -largeur / 2f + largeur * i / (resH - 1);
                    float z = -profondeur / 2f + profondeur * j / (resH - 1);
                    hauteurs[j, i] = Mathf.Clamp(hauteur(x, z), 0f, hauteurMax - 0.3f)
                                     / hauteurMax;
                }
            data.SetHeights(0, 0, hauteurs);
            data.terrainLayers = couches;

            var alpha = new float[resA, resA, couches.Length];
            var poids = new float[couches.Length];
            for (int j = 0; j < resA; j++)
                for (int i = 0; i < resA; i++)
                {
                    float x = -largeur / 2f + largeur * i / (resA - 1);
                    float z = -profondeur / 2f + profondeur * j / (resA - 1);
                    for (int c = 0; c < poids.Length; c++) poids[c] = 0f;
                    splat(x, z, poids);
                    float total = 0f;
                    foreach (float p in poids) total += Mathf.Max(0f, p);
                    if (total <= 0.001f) { poids[0] = 1f; total = 1f; }
                    for (int c = 0; c < poids.Length; c++)
                        alpha[j, i, c] = Mathf.Max(0f, poids[c]) / total;
                }
            data.SetAlphamaps(0, 0, alpha);

            System.IO.Directory.CreateDirectory(PaletteT4.DossierT4 + "/Terrain");
            string cheminData = PaletteT4.DossierT4 + "/Terrain/" + nomAssetData + ".asset";
            AssetDatabase.DeleteAsset(cheminData);
            AssetDatabase.CreateAsset(data, cheminData);

            var go = Terrain.CreateTerrainGameObject(data);
            go.name = nom;
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(-largeur / 2f, 0f, -profondeur / 2f);
            var terrain = go.GetComponent<Terrain>();
            var shaderTerrain = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            if (shaderTerrain != null)
            {
                var matTerrain = new Material(shaderTerrain);
                string cheminMat = PaletteT4.DossierT4 + "/Materiaux/" + nomAssetMateriau + ".mat";
                System.IO.Directory.CreateDirectory(PaletteT4.DossierT4 + "/Materiaux");
                AssetDatabase.DeleteAsset(cheminMat);
                AssetDatabase.CreateAsset(matTerrain, cheminMat);
                terrain.materialTemplate = matTerrain;
            }
            terrain.shadowCastingMode = ShadowCastingMode.Off;
            terrain.drawInstanced = true;
            return go;
        }

        /// <summary>Ancrage T4 : PointAncrageMonde + TransitionZoneT4 si portail.</summary>
        public static GameObject PoserAncrage(Transform parent, AncrageT4 ancrage,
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
                col.size = new Vector3(6f, 3.5f, 2.5f);
                col.center = Vector3.up * 1.75f;
                marqueur.ZoneCible = ancrage.ZoneCible;
                marqueur.SpawnCible = ancrage.SpawnCible;
                marqueur.Gate = ancrage.Gate;
                var transition = go.AddComponent<TransitionZoneT4>();
                transition.zoneSource = ancrage.ZoneId;
                transition.zoneCible = ancrage.ZoneCible;
                transition.spawnCible = ancrage.SpawnCible;
                transition.gate = ancrage.Gate;
                transition.messageRefus = string.IsNullOrEmpty(ancrage.Gate) ? ""
                    : "Le passage est scellé : ouvre d'abord la gate élémentaire " +
                      "(E, avec le bon accordage de forge).";
                // chargerSceneAutomatiquement reste faux (intégration T4).
            }
            return go;
        }

        /// <summary>Réseau de chemins Godot : chaque polyligne en rubans
        /// larges organiques suivant le sol (bord fondu + chemin_terre
        /// existant), lisible en miniature, jamais un couloir étroit.</summary>
        public static void CheminsPolyligne(Transform parent, string nom,
                                            Vector2[] polyligne, float largeur,
                                            Material matChemin, Material matBord,
                                            FonctionHauteurLocale hauteur,
                                            float graine)
        {
            OutilsPoseT1.FonctionHauteur sol = (x, z) => hauteur(x, z);
            for (int i = 0; i < polyligne.Length - 1; i++)
            {
                Vector2 a = polyligne[i], b = polyligne[i + 1];
                if (Vector2.Distance(a, b) < 1.5f) continue;
                // Contrôle décalé : la courbe respire entre les points Godot.
                Vector2 dir = (b - a).normalized;
                Vector2 cote = new Vector2(-dir.y, dir.x);
                Vector2 controle = (a + b) * 0.5f
                    + cote * Mathf.Sin(graine + i * 1.7f) * 1.6f;
                // Bord fondu large (+2,6 m) et tuile 4,6 m : le ruban
                // étroit à bord net lisait en plaque zigzag / bande
                // lavande unie (Cœur élite, planche 0237). Même filtre
                // que T3 : chemin étroit, transition large et douce.
                OutilsPoseT1.Chemin(parent, nom + " seg" + i + " (bord fondu)",
                    a, controle, b, largeur + 2.6f, matBord, 4.6f, 0.028f, sol,
                    graine + i);
                OutilsPoseT1.Chemin(parent, nom + " seg" + i + " (chemin_terre)",
                    a, controle, b, largeur, matChemin, 4.6f, 0.045f, sol,
                    graine + i);
            }
        }

        /// <summary>Portail piliers pierre + linteau planches (langage T1/T2).</summary>
        public static void PortailPiliers(Transform parent, string nom,
                                          Vector3 positionSol, float yawDeg,
                                          Material matPierre, Material matPlanches)
        {
            var groupe = new GameObject(nom + " (piliers pierre + linteau)");
            groupe.transform.SetParent(parent, false);
            groupe.transform.position = positionSol;
            groupe.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            foreach (float cote in new[] { -3.4f, 3.4f })
            {
                var pilier = OutilsPoseT1.Boite(groupe.transform, "Pilier " + nom,
                    Vector3.zero, new Vector3(0.9f, 4.2f, 0.9f), matPierre);
                pilier.transform.localPosition = new Vector3(cote, 2.1f, 0f);
            }
            var linteau = OutilsPoseT1.Boite(groupe.transform, "Linteau " + nom,
                Vector3.zero, new Vector3(8.2f, 0.55f, 1.1f), matPlanches);
            linteau.transform.localPosition = new Vector3(0f, 4.45f, 0f);
        }

        /// <summary>Brasero : support pierre + braises émissives + lumière
        /// chaude sans ombres (perf RTX 3050). Son amb_feu réel = hook audio.</summary>
        public static GameObject Brasero(Transform parent, string nom,
                                         Vector3 positionSol, Material matPierre,
                                         Material matBraises, float portee = 9f)
        {
            var groupe = new GameObject(nom);
            groupe.transform.SetParent(parent, false);
            groupe.transform.position = positionSol;
            var pied = OutilsPoseT1.Cylindre(groupe.transform, "Pied brasero (pierre)",
                Vector3.zero, 0.32f, 0.9f, matPierre);
            pied.transform.localPosition = Vector3.up * 0.45f;
            var coupe = OutilsPoseT1.Cylindre(groupe.transform, "Coupe brasero (pierre)",
                Vector3.zero, 0.55f, 0.35f, matPierre);
            coupe.transform.localPosition = Vector3.up * 1.05f;
            var braises = OutilsPoseT1.Cylindre(groupe.transform, "Braises (émissif chaud)",
                Vector3.zero, 0.44f, 0.16f, matBraises, false);
            braises.transform.localPosition = Vector3.up * 1.24f;
            var lumiereGo = new GameObject("Lumière brasero (chaude, sans ombres)");
            lumiereGo.transform.SetParent(groupe.transform, false);
            // Intensité 14 -> 5,5 et hauteur relevée (nuit 2026-12-16) :
            // à 14 la place pavée cramait en blanc dur autour du
            // brasero dès le crépuscule (plazas braise/Cœur, planche
            // 0237). Halo chaud doux, contraste doux Dave.
            lumiereGo.transform.localPosition = Vector3.up * 2.3f;
            var lumiere = lumiereGo.AddComponent<Light>();
            lumiere.type = LightType.Point;
            lumiere.color = new Color(1f, 0.66f, 0.38f);
            lumiere.intensity = 5.5f;
            lumiere.range = portee;
            lumiere.shadows = LightShadows.None;
            return groupe;
        }

        /// <summary>Volume physique existant (glace/lave/eau/boue/vent).</summary>
        public static ZoneSurface ZonePhysique(Transform parent, string nom,
                                               TypeSurface type, Vector3 centre,
                                               Vector3 taille, float niveauEau = 0f,
                                               Vector3 courant = default(Vector3),
                                               Vector3 vent = default(Vector3))
        {
            var go = new GameObject(nom);
            go.transform.SetParent(parent, false);
            go.transform.position = centre;
            var col = go.AddComponent<BoxCollider>();
            col.size = taille;
            col.isTrigger = true;
            var zone = go.AddComponent<ZoneSurface>();
            zone.type = type;
            zone.niveauEau = niveauEau;
            zone.courant = courant;
            zone.vent = vent;
            zone.priorite = zone.EstEau ? 30 : (zone.EstVent ? 10 : 0);
            return zone;
        }

        /// <summary>Gate d'accordage en VOLUME (Art P2) : frames
        /// dessinées existantes en 3 couches décalées + masses
        /// volumétriques latérales (rochers/buissons Nature P1), limites
        /// naturelles visibles le long des barrières du pocket Godot,
        /// le tout retiré à l'ouverture par GateAccordageT4.</summary>
        public static GateAccordageT4 PoserGate(Transform parent, ZoneElementaireMondeT4 carte,
                                                Vector3 positionSol,
                                                FonctionHauteurLocale hauteur)
        {
            var groupe = new GameObject("Gate accordage " + carte.GateKind +
                                        " (" + carte.GateFlag + ", volume Art P2)");
            groupe.transform.SetParent(parent, false);
            groupe.transform.position = positionSol;

            var frames = new Sprite[6];
            for (int i = 0; i < 6; i++)
                frames[i] = PaletteT4.ChargerSprite(
                    PaletteT4.DossierT4 + "/TexturesDediees/gates/" +
                    carte.GateKind + "_" + (i + 1) + ".png");

            var matRoche = PaletteT4.MateriauPbr("T4_GateRoche",
                "roche_mousse", "Materiaux/", PaletteT4.TeinteRoche,
                false, Vector2.one);
            SpriteRenderer[] rendus;
            GameObject[] volumes;
            GatesVolumesP2.PoserVolume(groupe.transform, carte.GateKind,
                frames, matRoche, out rendus, out volumes);
            var listeVolumes = new List<GameObject>(volumes);

            var col = groupe.AddComponent<BoxCollider>();
            col.size = new Vector3(7.5f, 4.4f, 2.6f);
            col.center = Vector3.up * 2.2f;

            var barrieres = new List<GameObject>();
            foreach (var b in carte.Barrieres)
            {
                var mur = new GameObject("Barrière gate (pocket Godot)");
                mur.transform.SetParent(parent, false);
                float h = hauteur(b.x, b.y);
                mur.transform.position = new Vector3(b.x, h + 3f, b.y);
                var c = mur.AddComponent<BoxCollider>();
                c.size = new Vector3(Mathf.Max(b.z, 0.8f), 8f, Mathf.Max(b.w, 0.8f));
                barrieres.Add(mur);
                // Limite naturelle visible sur la barrière (Art P2) :
                // rochers/buissons espacés, retirés à l'ouverture.
                listeVolumes.AddRange(GatesVolumesP2.PoserLimitesNaturelles(
                    parent, carte.GateKind, b,
                    (x, z) => hauteur(x, z), matRoche));
            }

            var gate = groupe.AddComponent<GateAccordageT4>();
            gate.zoneId = carte.ZoneId;
            gate.kind = carte.GateKind;
            gate.elementRequis = carte.GateElement;
            gate.accordage = carte.GateAccordage;
            gate.flagId = carte.GateFlag;
            gate.prompt = carte.GatePrompt;
            gate.indice = carte.GateHint;
            gate.messageOuvert = carte.GateDone;
            gate.rendu = rendus.Length > 1 ? rendus[1] : null;
            gate.rendusSupplementaires = rendus;
            gate.frames = frames;
            gate.barrieres = barrieres.ToArray();
            gate.volumes = listeVolumes.ToArray();
            return gate;
        }

        /// <summary>Panneau village : art village_<zone> Godot existant sur
        /// planches, à la place (la maison 3D dédiée reste à sculpter —
        /// défaut nommé ; le volume vient des bâtiments Corepunk).</summary>
        public static void PanneauImage(Transform parent, string nom,
                                        Vector3 positionSol, float yawDeg,
                                        Texture2D image, Material matPlanches,
                                        Material matBoisSombre)
        {
            var groupe = new GameObject(nom);
            groupe.transform.SetParent(parent, false);
            groupe.transform.position = positionSol;
            groupe.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            foreach (float cote in new[] { -1.2f, 1.2f })
            {
                var poteau = OutilsPoseT1.Cylindre(groupe.transform, "Poteau panneau",
                    Vector3.zero, 0.09f, 2.2f, matBoisSombre);
                poteau.transform.localPosition = new Vector3(cote, 1.1f, 0f);
            }
            var fond = OutilsPoseT1.Boite(groupe.transform, "Fond panneau (planches)",
                Vector3.zero, new Vector3(2.9f, 1.8f, 0.12f), matPlanches, 0f, 0f, false);
            fond.transform.localPosition = Vector3.up * 1.9f;
            if (image != null)
            {
                var mat = PaletteT4.MateriauImage("T4_Panneau_" + nom, image,
                                                  Color.white, true);
                var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name = "Art village Godot (image existante)";
                Object.DestroyImmediate(quad.GetComponent<Collider>());
                quad.transform.SetParent(groupe.transform, false);
                quad.transform.localPosition = new Vector3(0f, 1.9f, -0.09f);
                quad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                float ratio = (float)image.width / Mathf.Max(1, image.height);
                quad.transform.localScale = new Vector3(1.7f * ratio, 1.7f, 1f);
                var rendu = quad.GetComponent<MeshRenderer>();
                rendu.sharedMaterial = mat;
                rendu.shadowCastingMode = ShadowCastingMode.Off;
                // Tri explicite (audit nuit P0-5) : entre sols
                // transparents (-30..-10) et ombre/sprites (9/10).
                rendu.sortingOrder = OutilsPoseT1.TriPanneauCascade;
            }
        }

        /// <summary>Soleil chaud teinté zone + brume Godot adoucie +
        /// ambiance T2. Attention : AmbianceZoneT2 écrase au runtime
        /// couleur/intensité du soleil, ambient et fogColor (clés
        /// jour/nuit T2) ; les leviers par carte qui survivent sont
        /// brumeJour, densiteBrumeBase et les teintes de matériaux.
        /// La teinte soleil ci-dessous ne sert qu'à l'éditeur.</summary>
        public static void SoleilEtAmbiance(Transform parent, ZoneElementaireMondeT4 carte,
                                            float densiteBrume, MeteoZoneT2 meteo)
        {
            var go = new GameObject("Soleil chaud Aubelia (teinte " + carte.Id + ")");
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            var soleil = go.AddComponent<Light>();
            soleil.type = LightType.Directional;
            soleil.intensity = 1.05f;
            // Teinte lumière Godot adoucie vers le midi doré validé.
            soleil.color = Color.Lerp(new Color(1f, 0.93f, 0.78f),
                new Color(Mathf.Min(carte.Lumiere.r, 1f),
                          Mathf.Min(carte.Lumiere.g, 1f),
                          Mathf.Min(carte.Lumiere.b, 1f)), 0.35f);
            soleil.shadows = LightShadows.Soft;
            // Polish maps 2026-12-16 : force d'ombre 0,62 comme
            // T1/T2/ville validés — jamais réglée en T4, défaut
            // Unity 1,0 = ombres de canopée noires pleines
            // (planche t4c iter4, clairière de Sève). AmbianceZoneT2
            // ne touche pas shadowStrength au runtime.
            soleil.shadowStrength = 0.62f;

            // Brume désaturée (PaletteT4.BrumeDouce) : le violet brut
            // du Cœur / bleu de brume teintait tout le cadre.
            Color brumeDouce = PaletteT4.BrumeDouce(carte.Brume);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = brumeDouce;
            RenderSettings.fogDensity = densiteBrume;
            RenderSettings.ambientLight = new Color(0.58f, 0.56f, 0.51f);

            var ambianceGo = new GameObject("Ambiance zone T4 (jour/nuit + météo hooks)");
            ambianceGo.transform.SetParent(parent, false);
            var ambiance = ambianceGo.AddComponent<AmbianceZoneT2>();
            ambiance.zoneId = carte.ZoneId;
            ambiance.soleil = soleil;
            ambiance.interieurFixe = false;
            ambiance.brumeJour = brumeDouce;
            ambiance.densiteBrumeBase = densiteBrume;
            ambiance.meteo = meteo;
            ambiance.heure = 10f;
        }

        /// <summary>Caméra de validation basse provisoire (pitch 29, FOV 43 ;
        /// le rig officiel caméra/réglages appartient à un autre lot).</summary>
        public static void CameraValidation(Transform parent, Vector3 position,
                                            float yawDeg)
        {
            var go = new GameObject("Caméra validation T4 (provisoire, pas CameraRig)");
            go.transform.SetParent(parent, false);
            go.tag = "MainCamera";
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(29f, yawDeg, 0f);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 43f;
            cam.farClipPlane = 380f;
            if (go.GetComponent<AudioListener>() == null)
                go.AddComponent<AudioListener>();
        }

        public static bool HorsExclusions(float x, float z, List<Vector3> exclusions)
        {
            foreach (var e in exclusions)
            {
                float dx = x - e.x, dz = z - e.y;
                if (dx * dx + dz * dz < e.z * e.z) return false;
            }
            return true;
        }

        /// <summary>Distance à un segment (chemins, couloirs).</summary>
        public static float DistanceSegment(float x, float z, Vector2 a, Vector2 b)
        {
            Vector2 p = new Vector2(x, z), ab = b - a;
            float t = ab.sqrMagnitude < 0.001f ? 0f
                : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }

        public static float DistanceChemins(ZoneElementaireMondeT4 carte, float x, float z)
        {
            float d = float.MaxValue;
            foreach (var poly in carte.Chemins)
                for (int i = 0; i < poly.Length - 1; i++)
                    d = Mathf.Min(d, DistanceSegment(x, z, poly[i], poly[i + 1]));
            return d;
        }
    }
}
