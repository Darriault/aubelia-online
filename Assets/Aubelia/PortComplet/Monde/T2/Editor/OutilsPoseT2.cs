// Aubelia Online — T2 Monde : outils de pose (intégration seulement).
// Réutilise les supports de pose T1 (OutilsPoseT1 : disque/anneau/ruban de
// chemin suivant le sol, boîtes/cylindres texturés, images croisées, FBX
// PolyHaven) sans modifier le lot T1, et ajoute ce qui est propre à T2 :
// terrain à splatmap par fonction, ancrages portails avec transition/gate,
// ponts de bois, murs de crypte, braseros/torches (lumière chaude réelle),
// soleil + AmbianceZoneT2, caméra de validation basse.
// Le code ne dessine rien : tout le visuel vient des textures PBR, images
// et modèles existants posés par ces supports.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Aubelia.Physique;
using Aubelia.PortComplet.Monde.T1.Editor;

namespace Aubelia.PortComplet.Monde.T2.Editor
{
    public static class OutilsPoseT2
    {
        public delegate float FonctionHauteurLocale(float x, float z);
        // Poids des 4 couches de terrain en (x,z) local, normalisés par l'appelant.
        public delegate void FonctionSplat(float x, float z, float[] poids);

        public static float Lisse(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Variation tonale continue 0..1 en coordonnees monde
        /// (nuit2 iter4, herbe plate en clairiere) : deux octaves Perlin
        /// basses frequences, plaques de ~10-18 m et ~5 m, jamais de
        /// seuil sec. Sert de poids splat entre herbe claire et
        /// sous-bois/sombre : la variation ne se repete pas d'une tuile
        /// a l'autre et couvre aussi le centre des clairieres, sans
        /// aucun decor pose au centre de combat.</summary>
        public static float VariationTonale(float x, float z, float graine)
        {
            float grande = Mathf.PerlinNoise(x * 0.028f + graine,
                                             z * 0.028f + graine * 1.7f);
            float moyenne = Mathf.PerlinNoise(x * 0.075f + graine * 2.3f,
                                              z * 0.075f + graine);
            return Mathf.Clamp01(grande * 0.72f + moyenne * 0.28f);
        }

        public static float Alea(System.Random rng, float min, float max)
        { return min + (float)rng.NextDouble() * (max - min); }

        /// <summary>Terrain relief + splatmap depuis les fonctions analytiques
        /// de la zone : le Terrain ET les placements lisent la même hauteur,
        /// donc rien ne flotte ni ne s'enterre (méthode Abords T1).</summary>
        public static GameObject ConstruireTerrain(
            Transform parent, string nom, float largeur, float profondeur,
            float hauteurMax, FonctionHauteurLocale hauteur, FonctionSplat splat,
            TerrainLayer[] couches, string nomAssetData, string nomAssetMateriau)
        {
            // Alphamap 256 -> 512 (nuit2 iter4) : texel ~0,25 m au lieu
            // de ~0,5 m, le halo de terre des chemins et les plaques
            // tonales de l'herbe fondent sans marches en escalier.
            const int resH = 129, resA = 512;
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

            System.IO.Directory.CreateDirectory(PaletteT2.DossierT2 + "/Terrain");
            string cheminData = PaletteT2.DossierT2 + "/Terrain/" + nomAssetData + ".asset";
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
                string cheminMat = PaletteT2.DossierT2 + "/Materiaux/" + nomAssetMateriau + ".mat";
                System.IO.Directory.CreateDirectory(PaletteT2.DossierT2 + "/Materiaux");
                AssetDatabase.DeleteAsset(cheminMat);
                AssetDatabase.CreateAsset(matTerrain, cheminMat);
                terrain.materialTemplate = matTerrain;
            }
            terrain.shadowCastingMode = ShadowCastingMode.Off;
            terrain.drawInstanced = true;
            return go;
        }

        /// <summary>Pose un ancrage T2 : PointAncrageMonde (retrouvé par Nom
        /// par les lots PNJ/monstres/quêtes) + TransitionZoneT2 si portail.</summary>
        public static GameObject PoserAncrage(Transform parent, AncrageT2 ancrage,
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
                var transition = go.AddComponent<TransitionZoneT2>();
                transition.zoneSource = ancrage.ZoneId;
                transition.zoneCible = ancrage.ZoneCible;
                transition.spawnCible = ancrage.SpawnCible;
                transition.gate = ancrage.Gate;
                transition.messageRefus = MessageRefus(ancrage.Gate);
                // chargerSceneAutomatiquement reste faux (intégration T2).
            }
            return go;
        }

        // Messages de refus repris de Godot quand ils existent.
        static string MessageRefus(string gate)
        {
            switch (gate)
            {
                case "quete:araignee_canopees":
                    return "Les toiles de l'araignée des canopées bloquent le " +
                           "passage des falaises. Le cartographe en sait plus.";
                case "objet:cle_brume":
                    return "Une porte de pierre scellée, avec une serrure en " +
                           "forme de brume. Il faut la clé de brume — le " +
                           "conservateur parle des falaises.";
                case "accordage:glace":
                    return "La rivière court trop vite : gèle-la d'abord avec " +
                           "un accordage de rosée (près de l'eau, au sud du pont).";
                case "tranche:T3":
                    return "La porte des Mines est scellée pour l'instant.";
                default: return "";
            }
        }

        // Boite en coordonnées LOCALES d'un groupe tourné. OutilsPoseT1.Boite
        // pose position/rotation en MONDE : dans un groupe yaw != 0, l'enfant
        // héritait d'une rotation locale -yaw qui annulait le groupe — c'est
        // le linteau flottant perpendiculaire aux piliers de la forêt 11
        // (tournée nuit2 itération 3, portail Falaises yaw 90 : linteau
        // 8,2 m le long de l'axe du chemin, aucun appui sur les piliers,
        // piliers carrés donc rotation invisible sur eux). Ici on repose
        // position ET rotation locales après la création.
        static GameObject BoiteLocale(Transform parent, string nom,
                                      Vector3 positionLocale, Vector3 taille,
                                      Material materiau, bool collider = true)
        {
            var go = OutilsPoseT1.Boite(parent, nom, Vector3.zero, taille,
                                        materiau, 0f, 0f, collider);
            go.transform.localPosition = positionLocale;
            go.transform.localRotation = Quaternion.identity;
            return go;
        }

        /// <summary>Portail habillé et HAUT, même langage que les portails
        /// T1 des Abords (validés tournée QA) : piliers pierre 6,4 m écartés
        /// de +-4,3 m (chemin 5,2-5,6 m + bord fondu libres, avant +-3,4 m
        /// plantés dans le bord du chemin), bases et chapiteaux pierre,
        /// corbeaux, double linteau bois épais appuyé sur les chapiteaux,
        /// lanternes chaudes côté chemin, panneau suspendu au centre.
        /// Linteau bas à ~6,7 m : la ligne caméra basse -> joueur passe
        /// dessous, jamais un cadre nu ni une poutre flottante. hauteurSol
        /// (optionnelle) ancre chaque pilier sur son sol local ; le linteau
        /// se cale sur le pilier le plus bas pour garder l'appui des deux
        /// côtés. Pose seulement : textures mur_pierre/planches existantes.</summary>
        // linteauComplet=false (iter6, portail retour Abords, foret 01) :
        // pas de poutre traversante ni panneau. A l'entree le joueur
        // franchit le portail camera derriere lui (15 m) : le linteau
        // baisse iter5 passait a ~3 m de la camera et remplissait le
        // premier plan (poutre geante bas d'ecran). Deux linteaux courts
        // appuyes sur chaque pilier gardent le langage, centre degage.
        // Defaut true : portail Falaises (foret 11, lisible) inchange.
        public static void PortailPiliers(Transform parent, string nom,
                                          Vector3 positionSol, float yawDeg,
                                          Material matPierre, Material matPlanches,
                                          FonctionHauteurLocale hauteurSol = null,
                                          bool linteauComplet = true)
        {
            var groupe = new GameObject(nom +
                " (piliers pierre + linteau haut + lanternes)");
            groupe.transform.SetParent(parent, false);
            groupe.transform.position = positionSol;
            groupe.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            var matBoisSombre = PaletteT2.MateriauPbr("T2_BoisSombre",
                "planches_chene", "Materiaux/", new Color(0.45f, 0.38f, 0.32f),
                false, Vector2.one);
            var matLanterne = PaletteT2.MateriauTeinte("T2_LanternePortail",
                new Color(1f, 0.78f, 0.45f), 0.3f,
                new Color(1.6f, 1.0f, 0.45f));

            float cos = Mathf.Cos(yawDeg * Mathf.Deg2Rad);
            float sin = Mathf.Sin(yawDeg * Mathf.Deg2Rad);
            float yRef = float.MaxValue;
            var yPiliers = new float[2];
            float[] cotes = { -4.3f, 4.3f };
            for (int i = 0; i < cotes.Length; i++)
            {
                // Sol local sous chaque pilier (repère monde : rotation Y
                // de Unity, x' = lx*cos + lz*sin, z' = -lx*sin + lz*cos).
                float y = 0f;
                if (hauteurSol != null)
                    y = hauteurSol(positionSol.x + cotes[i] * cos,
                                   positionSol.z - cotes[i] * sin)
                        - positionSol.y;
                yPiliers[i] = y;
                yRef = Mathf.Min(yRef, y);
            }
            for (int i = 0; i < cotes.Length; i++)
            {
                float cote = cotes[i], y = yPiliers[i];
                // Iter5 (foret 11) : section 1,0 -> 0,78 m et hauteur
                // 6,4 -> 5,3 m. En Play les piliers remplissaient le
                // cadre et le panneau/linteau sortaient par le haut en
                // camera basse. Ouverture libre inchangee (+-4,3 m).
                BoiteLocale(groupe.transform, "Base pilier " + nom,
                    new Vector3(cote, y + 0.22f, 0f),
                    new Vector3(1.18f, 0.8f, 1.18f), matPierre);
                BoiteLocale(groupe.transform, "Pilier " + nom,
                    new Vector3(cote, y + 2.65f, 0f),
                    new Vector3(0.78f, 5.3f, 0.78f), matPierre);
                BoiteLocale(groupe.transform, "Chapiteau " + nom,
                    new Vector3(cote, y + 5.42f, 0f),
                    new Vector3(1.12f, 0.3f, 1.12f), matPierre);
                BoiteLocale(groupe.transform, "Corbeau pierre " + nom,
                    new Vector3(cote, y + 5.24f, 0f),
                    new Vector3(1.04f, 0.4f, 1.04f), matPierre);
                // Lanterne suspendue côté chemin, sous le linteau.
                float xLanterne = cote - Mathf.Sign(cote) * 0.72f;
                BoiteLocale(groupe.transform, "Support lanterne " + nom,
                    new Vector3(xLanterne, yRef + 5.0f, 0f),
                    new Vector3(0.08f, 0.6f, 0.08f), matBoisSombre, false);
                BoiteLocale(groupe.transform, "Lanterne " + nom,
                    new Vector3(xLanterne, yRef + 4.55f, 0f),
                    new Vector3(0.32f, 0.42f, 0.32f), matLanterne, false);
            }
            // Double linteau appuyé : bas 6,66-7,24 m sur chapiteaux
            // (sommet 6,725 m), haut posé sur le bas. Extrémités en
            // débord franc au-delà des piliers (+-5,3 m contre +-4,8 m).
            // Sans collider : la camera basse passe dessous sans que
            // sa collision s'accroche au linteau (effondrement cadre).
            if (linteauComplet)
            {
                BoiteLocale(groupe.transform, "Linteau bas épais " + nom,
                    new Vector3(0f, yRef + 5.78f, 0f),
                    new Vector3(9.7f, 0.5f, 1.05f), matBoisSombre, false);
                BoiteLocale(groupe.transform, "Linteau haut " + nom,
                    new Vector3(0f, yRef + 6.28f, 0f),
                    new Vector3(9.0f, 0.48f, 0.92f), matPlanches, false);
            }
            else
            {
                // Linteaux courts en debord sur chaque pilier seulement :
                // extremite interieure a +-3,2 m de l'axe, jamais dans
                // l'axe camera -> joueur (chemin 5,6 m entierement libre).
                foreach (float cote in cotes)
                {
                    BoiteLocale(groupe.transform, "Linteau court " + nom,
                        new Vector3(cote, yRef + 5.78f, 0f),
                        new Vector3(2.2f, 0.5f, 1.05f), matBoisSombre, false);
                    BoiteLocale(groupe.transform, "Linteau court haut " + nom,
                        new Vector3(cote, yRef + 6.28f, 0f),
                        new Vector3(1.8f, 0.48f, 0.92f), matPlanches, false);
                }
            }
            // Panneau bois suspendu au centre sous le linteau (chaînes
            // courtes) : entrée de zone lisible, pas un cadre. Texte au
            // lot UI, planche teintée en attendant (comme T1).
            if (!linteauComplet) return; // pas de panneau sans linteau
            foreach (float cote in new[] { -0.72f, 0.72f })
                BoiteLocale(groupe.transform, "Chaîne panneau " + nom,
                    new Vector3(cote, yRef + 5.38f, 0f),
                    new Vector3(0.06f, 0.36f, 0.06f), matBoisSombre, false);
            BoiteLocale(groupe.transform, "Panneau suspendu " + nom,
                new Vector3(0f, yRef + 4.96f, 0f),
                new Vector3(1.95f, 0.5f, 0.1f), matPlanches, false);
            BoiteLocale(groupe.transform, "Bordure panneau " + nom,
                new Vector3(0f, yRef + 5.24f, 0f),
                new Vector3(2.06f, 0.09f, 0.14f), matBoisSombre, false);
        }

        /// <summary>Pont de bois large et plat entre deux points (tablier de
        /// planches existantes segmenté, poteaux, garde-corps sobres) avec
        /// colliders : on traverse pour de vrai, caméra basse, jamais coincé.</summary>
        public static GameObject PontBois(Transform parent, string nom,
                                          Vector3 depart, Vector3 arrivee,
                                          float largeur, Material matPlanches,
                                          Material matBoisSombre)
        {
            var groupe = new GameObject(nom);
            groupe.transform.SetParent(parent, false);
            Vector3 axe = arrivee - depart;
            float longueur = axe.magnitude;
            Vector3 dir = axe / longueur;
            float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            Vector3 cote = new Vector3(dir.z, 0f, -dir.x);

            int segments = Mathf.Max(2, Mathf.RoundToInt(longueur / 2.2f));
            for (int i = 0; i < segments; i++)
            {
                Vector3 centre = Vector3.Lerp(depart, arrivee, (i + 0.5f) / segments);
                OutilsPoseT1.Boite(groupe.transform, "Tablier pont (planches)",
                    centre, new Vector3(largeur, 0.28f, longueur / segments + 0.06f),
                    matPlanches, yaw);
            }
            // Poteaux + garde-corps des deux côtés.
            int poteaux = Mathf.Max(2, Mathf.RoundToInt(longueur / 3.2f));
            for (int i = 0; i <= poteaux; i++)
            {
                Vector3 p = Vector3.Lerp(depart, arrivee, i / (float)poteaux);
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 base_ = p + cote * (s * (largeur / 2f - 0.15f));
                    OutilsPoseT1.Boite(groupe.transform, "Poteau garde-corps pont",
                        base_ + Vector3.up * 0.55f,
                        new Vector3(0.16f, 1.1f, 0.16f), matBoisSombre, yaw);
                }
                if (i == poteaux) break;
                Vector3 milieu = Vector3.Lerp(depart, arrivee, (i + 0.5f) / poteaux);
                foreach (float s in new[] { -1f, 1f })
                foreach (float h in new[] { 0.55f, 1.0f })
                {
                    Vector3 base_ = milieu + cote * (s * (largeur / 2f - 0.15f));
                    OutilsPoseT1.Boite(groupe.transform, "Lisse garde-corps pont",
                        base_ + Vector3.up * h,
                        new Vector3(0.09f, 0.14f, longueur / poteaux),
                        matPlanches, yaw);
                }
            }
            // Piles de pierre aux extrémités (ancrage visuel dans les berges).
            foreach (Vector3 bout in new[] { depart, arrivee })
                OutilsPoseT1.Boite(groupe.transform, "Pile de pont (bois sombre)",
                    bout - Vector3.up * 1.1f,
                    new Vector3(largeur * 0.8f, 2.2f, 1.2f), matBoisSombre, yaw);
            return groupe;
        }

        /// <summary>Mur de crypte texturé mur_pierre existant, avec collider.</summary>
        public static GameObject Mur(Transform parent, string nom, Vector3 centre,
                                     Vector3 taille, float yawDeg, Material materiau)
        {
            return OutilsPoseT1.Boite(parent, nom, centre, taille, materiau, yawDeg);
        }

        /// <summary>Brasero/torche : support bois/pierre + braises émissives
        /// chaudes + PointLight sans ombres (perf RTX 3050). Le feu visible
        /// en particules et le son amb_feu réel sont des hooks (lot effets/
        /// audio) : ici lumière + émission seulement, aucun design par code.</summary>
        public static GameObject Brasero(Transform parent, string nom,
                                         Vector3 positionSol, Material matPierre,
                                         Material matBraises, float porteeLumiere = 11f)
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
            lumiereGo.transform.localPosition = Vector3.up * 1.7f;
            var lumiere = lumiereGo.AddComponent<Light>();
            lumiere.type = LightType.Point;
            lumiere.color = new Color(1f, 0.72f, 0.45f);
            // 14 -> 6,5 (nuit2 iteration2) : a 1-3 m le falloff
            // physique cramait sol/joueur en blanc plein cadre
            // (foret 06/10/11, coupe du brasero blanche). Chaude et
            // lisible, jamais un projecteur.
            lumiere.intensity = 6.5f;
            lumiere.range = porteeLumiere;
            lumiere.shadows = LightShadows.None;
            return groupe;
        }

        /// <summary>Volume physique existant (eau/courant/vent/boue) posé en
        /// trigger : le moteur physique du personnage fait le reste.</summary>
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

        /// <summary>Soleil chaud + brume contenue + AmbianceZoneT2 (jour/nuit
        /// et météo hooks). Contraste doux, jamais noir dur sur blanc dur.</summary>
        public static AmbianceZoneT2 SoleilEtAmbiance(
            Transform parent, string zoneId, bool interieurFixe,
            Color brumeJour, float densiteBrume, MeteoZoneT2 meteo)
        {
            var go = new GameObject(interieurFixe
                ? "Lumière crypte (fixe, froide douce)"
                : "Soleil chaud Aubelia (jour/nuit T2)");
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            var soleil = go.AddComponent<Light>();
            soleil.type = LightType.Directional;
            soleil.intensity = interieurFixe ? 0.25f : 1.15f;
            soleil.color = interieurFixe
                ? new Color(0.78f, 0.80f, 0.95f)
                : new Color(1f, 0.93f, 0.78f); // midi doré Godot
            soleil.shadows = interieurFixe ? LightShadows.None : LightShadows.Soft;
            // Ombres douces 0,62 posées à la source (passe totale
            // 2026-12-16) : avant, seul PaletteT2.AdoucirOmbres appelé
            // par forêt/Falaises le faisait — tout autre appelant de
            // SoleilEtAmbiance gardait le défaut Unity 1,0 (tas noirs).
            soleil.shadowStrength = 0.62f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = brumeJour;
            RenderSettings.fogDensity = densiteBrume;
            RenderSettings.ambientLight = interieurFixe
                ? new Color(0.30f, 0.29f, 0.38f)
                : new Color(0.62f, 0.60f, 0.54f);

            var ambianceGo = new GameObject("Ambiance zone T2 (jour/nuit + météo hooks)");
            ambianceGo.transform.SetParent(parent, false);
            var ambiance = ambianceGo.AddComponent<AmbianceZoneT2>();
            ambiance.zoneId = zoneId;
            ambiance.soleil = soleil;
            ambiance.interieurFixe = interieurFixe;
            ambiance.brumeJour = brumeJour;
            ambiance.densiteBrumeBase = densiteBrume;
            ambiance.meteo = meteo;
            ambiance.heure = 10f;
            return ambiance;
        }

        /// <summary>Caméra de validation basse provisoire (pas le rig officiel
        /// caméra/réglages, autre lot) : pitch ~29, FOV 43, pour juger la
        /// scène en Play sur le PC de Dave avant intégration.</summary>
        public static void CameraValidation(Transform parent, Vector3 position,
                                            float yawDeg)
        {
            var go = new GameObject("Caméra validation T2 (provisoire, pas CameraRig)");
            go.transform.SetParent(parent, false);
            go.tag = "MainCamera";
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(29f, yawDeg, 0f);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 43f;
            cam.farClipPlane = 320f;
            if (go.GetComponent<AudioListener>() == null)
                go.AddComponent<AudioListener>();
        }

        /// <summary>Vrai si (x,z) est hors de toutes les zones d'exclusion
        /// (clairières dégagées, chemins, rivière) : décor en bordures
        /// seulement, centre de combat libre (règle RO3).</summary>
        public static bool HorsExclusions(float x, float z,
                                          List<Vector3> exclusions)
        {
            foreach (var e in exclusions)
            {
                float dx = x - e.x, dz = z - e.y;
                if (dx * dx + dz * dz < e.z * e.z) return false;
            }
            return true;
        }

        /// <summary>Distance au point posé le plus proche (espacement
        /// minimal entre troncs/buissons/fougères : aucune intersection
        /// de colliders, aucun buisson dans un tronc).</summary>
        public static float DistanceMin(float x, float z, List<Vector2> points)
        {
            float d = float.MaxValue;
            foreach (var p in points)
                d = Mathf.Min(d, Vector2.Distance(p, new Vector2(x, z)));
            return d;
        }

        /// <summary>Score de lisière 0..1 (audit tournée nuit P1-6) :
        /// 1 au bord de carte, sur l'anneau qui borde une clairière
        /// (rayon + 2,5 m = limite d'exclusion), en lisière de chemin
        /// (~9,5 m de l'axe, canopée hors du chemin) ou sur la berge /
        /// le bord de gorge (distanceAxe ~12,5 m, hors exclusion).
        /// Sert à semer les arbres-semences des bosquets en bordures ;
        /// les centres de combat et les chemins restent exclus par les
        /// contrôles durs des builders, jamais par ce score.</summary>
        public static float ScoreLisiere(float x, float z,
                                         Vector3[] clairieres,
                                         float distanceChemin,
                                         float distanceAxe)
        {
            float dBord = Mathf.Min(65f - Mathf.Abs(x), 45f - Mathf.Abs(z));
            float score = Mathf.Clamp01(1f - dBord / 18f);
            foreach (var c in clairieres)
            {
                float anneau = Mathf.Abs(
                    Vector2.Distance(new Vector2(x, z), new Vector2(c.x, c.y))
                    - (c.z + 2.5f));
                score = Mathf.Max(score, Mathf.Exp(-(anneau / 6f) * (anneau / 6f)));
            }
            float chemin = (distanceChemin - 9.5f) / 5f;
            score = Mathf.Max(score, Mathf.Exp(-chemin * chemin));
            if (distanceAxe < 100f)
            {
                float axe = (distanceAxe - 12.5f) / 5f;
                score = Mathf.Max(score, Mathf.Exp(-axe * axe));
            }
            return score;
        }

        /// <summary>Chemin large lisible suivant le sol, ruban T2 a
        /// bord fondu (nuit2 iter4). Avant : double ruban opaque T1,
        /// largeur qui respire en sinus 7/16/31 + jitter de bord 43/71
        /// sur t = dents de scie graphiques tout le long du chemin
        /// (tournee iter3). Ici : UN ruban, largeur totale = largeur
        /// demandee + 1,8 m de fondu, respiration lente en longueur
        /// d'arc (periodes ~17 m et ~8 m, +-6 % au total, aucun jitter),
        /// bord dissous par l'alpha de l'image terre_battue_fondu
        /// (u = travers, v = longueur / 7 m). Le centre opaque garde
        /// ~la largeur demandee : chemin large et lisible en miniature,
        /// transition douce dans l'herbe, halo splat dessous.</summary>
        public static void CheminLarge(Transform parent, string nom,
                                       Vector2 depart, Vector2 controle, Vector2 arrivee,
                                       float largeur, Material matChemin,
                                       FonctionHauteurLocale hauteur,
                                       float graine = 0f, float releve = 0.04f)
        {
            float longueurApprox = Vector2.Distance(depart, controle)
                                 + Vector2.Distance(controle, arrivee);
            // Pas ~0,9 m : la courbe reste lisse, aucun segment ne
            // dessine de dent (la respiration est 10x plus lente).
            int pas = Mathf.Max(12, Mathf.RoundToInt(longueurApprox / 0.9f));
            float[] colonnes = { -1f, -0.75f, -0.5f, -0.25f, 0f,
                                 0.25f, 0.5f, 0.75f, 1f };
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            float distance = 0f;
            Vector2 precedent = depart;
            for (int i = 0; i <= pas; i++)
            {
                float t = i / (float)pas;
                float u = 1f - t;
                Vector2 p = u * u * depart + 2f * u * t * controle
                          + t * t * arrivee;
                Vector2 tangente = (2f * u * (controle - depart)
                                  + 2f * t * (arrivee - controle)).normalized;
                if (tangente.sqrMagnitude < 0.01f) tangente = Vector2.up;
                Vector2 cote = new Vector2(-tangente.y, tangente.x);
                if (i > 0) distance += Vector2.Distance(p, precedent);
                precedent = p;
                // Respiration lente en metres d'arc, jamais en t :
                // meme longueur d'onde sur les chemins courts et longs.
                float respire = 1f
                    + 0.04f * Mathf.Sin(distance * 0.37f + graine)
                    + 0.02f * Mathf.Sin(distance * 0.79f + graine * 2.7f);
                float demi = (largeur + 1.8f) * 0.5f * respire;
                for (int c = 0; c < colonnes.Length; c++)
                {
                    float f = colonnes[c];
                    Vector2 q = p + cote * (f * demi);
                    sommets.Add(new Vector3(q.x,
                        hauteur(q.x, q.y) + releve, q.y));
                    uvs.Add(new Vector2(f * 0.5f + 0.5f, distance / 7f));
                }
                if (i > 0)
                {
                    int a = (i - 1) * colonnes.Length;
                    int b = i * colonnes.Length;
                    for (int c = 0; c < colonnes.Length - 1; c++)
                        triangles.AddRange(new[]
                            { a + c, a + c + 1, b + c,
                              a + c + 1, b + c + 1, b + c });
                }
            }
            var mesh = new Mesh { name = nom };
            mesh.SetVertices(sommets);
            var normales = new Vector3[sommets.Count];
            for (int i = 0; i < normales.Length; i++)
                normales[i] = Vector3.up;
            mesh.SetNormals(normales);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();

            var go = new GameObject(nom + " (terre battue, bord fondu)");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rendu = go.AddComponent<MeshRenderer>();
            rendu.sharedMaterial = matChemin;
            // Meme tier que les sols transparents T1 : avant ombres de
            // contact (9) et personnages (10), jamais par-dessus eux.
            rendu.sortingOrder = OutilsPoseT1.TriSolTransparent;
            rendu.receiveShadows = true;
            rendu.shadowCastingMode = ShadowCastingMode.Off;
            var flags = GameObjectUtility.GetStaticEditorFlags(go);
            GameObjectUtility.SetStaticEditorFlags(go,
                flags | StaticEditorFlags.BatchingStatic);
        }
    }
}
