// Aubelia Online — Blueprint lot D, décor (2026-12-17) :
// horizon, densité de bordures, cours de village, micro-scènes,
// récoltes visibles, parvis et défilés rocheux T4, chemins en
// alphamap (neige tassée / terre, rubans mesh désactivés),
// galeries défilés + récoltes Mines. Mêmes règles que le
// pilote Z1 v11 : prefabs existants seulement, échelle
// uniforme bornée en empreinte, ancrage par bounds au point
// de sol le plus bas, aucun design par primitives, aucun
// effet de sort en décor, centres de combat/chemins/place
// toujours dégagés.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T3;
using Aubelia.PortComplet.Monde.T4;

namespace Aubelia.Blueprint.Editor
{
    public static partial class BlueprintLotD
    {
        // Roches de défilé par thème : pics volumétriques
        // seulement (leçon Z1 v9 : jamais Flat/Stonehenge/cliff
        // en paroi, jamais de teinte qui écrase la texture).
        static string[] RochesDefile()
        {
            return _scene.Theme == ThemeLotD.Neige
                ? new[]
                {
                    Rocks + "Aubelia_Sharp_Snow_Rock_5.prefab",
                    Rocks + "Aubelia_Sharp_Snow_Rock_6.prefab",
                    Rocks + "Aubelia_Sharp_Snow_Rock_8.prefab",
                    Rocks + "Aubelia_Sharp_Snow_Rock_11.prefab",
                }
                : new[]
                {
                    Rocks + "Aubelia_Sharp_Rock_6.prefab",
                    Rocks + "Aubelia_Sharp_Rock_3.prefab",
                    Rocks + "Aubelia_Sharp_Rock_9.prefab",
                };
        }

        static string BasePlate(int graine)
        {
            return _scene.Theme == ThemeLotD.Neige
                ? Rocks + "Aubelia_Flat_Snow_Rock_" +
                  (3 + Mathf.Abs(graine) % 8) + ".prefab"
                : Rocks + "Aubelia_Flat_Rock_4.prefab";
        }

        // ------------------------------------------------ chemins T4
        // Chemin continu sans ruban opaque : alphamap repeinte
        // en cloche le long des polylignes DonneesMondeT4 +
        // liaisons portails/récoltes/place + prolongement
        // au-delà de chaque seuil dans le défilé. Blend en max
        // = idempotent (réappliquer ne change rien). Couche
        // chemin : secondaire = neige tassée (cartes neige,
        // comme Z1), terre (cartes lumière). Noms ET ordre des
        // 4 couches exigés, sinon abandon nommé et rubans
        // conservés (le chemin reste visible).
        static string CheminsAlphamapEtRubans()
        {
            if (_terrain == null || _terrain.terrainData == null)
                return "terrain absent, alphamap non repeinte, " +
                       "rubans conservés";
            var data = _terrain.terrainData;
            string[] attendues =
            {
                "T4_" + _zone.Id + "_sol",
                "T4_" + _zone.Id + "_roche",
                "T4_" + _zone.Id + "_terre",
                "T4_" + _zone.Id + "_secondaire",
            };
            var couches = data.terrainLayers;
            bool valides = couches.Length == 4;
            var lues = new List<string>();
            for (int i = 0; i < couches.Length; i++)
            {
                lues.Add(couches[i] != null ? couches[i].name : "?");
                if (valides && (couches[i] == null ||
                    couches[i].name != attendues[i]))
                    valides = false;
            }
            if (!valides)
            {
                Debug.LogWarning("[Blueprint Lot D] " +
                    _scene.Scene + " alphamap abandonnée : " +
                    "couches lues [" + string.Join(", ", lues) +
                    "], attendues exactement [" +
                    string.Join(", ", attendues) + "] dans cet " +
                    "ordre. Rubans de chemin conservés.");
                return "alphamap abandonnée (couches [" +
                       string.Join(", ", lues) + "]), rubans " +
                       "conservés";
            }
            int coucheChemin = _scene.Theme == ThemeLotD.Neige
                ? 3 : 2;

            var segments = new List<Vector4>(); // ax, az, bx, bz
            foreach (var chemin in _zone.Chemins)
                for (int i = 0; i + 1 < chemin.Length; i++)
                    segments.Add(new Vector4(chemin[i].x,
                        chemin[i].y, chemin[i + 1].x,
                        chemin[i + 1].y));
            var parvis = new List<Vector2>();
            foreach (var a in _zone.Ancrages)
            {
                var p = new Vector2(a.Position.x, a.Position.z);
                if (a.Type == TypeAncrage.Portail)
                {
                    var proche = PointCheminProche(p);
                    var sortie = p + DirectionSortie(a) * 13f;
                    segments.Add(new Vector4(proche.x, proche.y,
                        p.x, p.y));
                    segments.Add(new Vector4(p.x, p.y,
                        sortie.x, sortie.y));
                    parvis.Add(p);
                }
                else if (a.Nom.StartsWith("poi_recolte_"))
                {
                    var proche = PointCheminProche(p);
                    if (Vector2.Distance(p, proche) > 3f)
                        segments.Add(new Vector4(proche.x,
                            proche.y, p.x, p.y));
                    parvis.Add(p);
                }
            }
            var prochePlace = PointCheminProche(_zone.PlazaCentre);
            segments.Add(new Vector4(_zone.PlazaCentre.x,
                _zone.PlazaCentre.y, prochePlace.x, prochePlace.y));

            int res = data.alphamapResolution;
            var alpha = data.GetAlphamaps(0, 0, res, res);
            Vector3 origine = _terrain.transform.position;
            Vector3 taille = data.size;
            int touches = 0;
            for (int y = 0; y < res; y++)
                for (int x = 0; x < res; x++)
                {
                    float wx = origine.x +
                        taille.x * x / (res - 1f);
                    float wz = origine.z +
                        taille.z * y / (res - 1f);
                    var p = new Vector2(wx, wz);
                    float d = float.MaxValue;
                    foreach (var s in segments)
                        d = Mathf.Min(d, DistanceSegment(p,
                            new Vector2(s.x, s.y),
                            new Vector2(s.z, s.w)));
                    foreach (var c in parvis)
                        d = Mathf.Min(d,
                            Vector2.Distance(p, c) - 2.5f);
                    // Cloche sans plateau : cœur ~2,2 m,
                    // fondu jusqu'à ~5,2 m, bords irréguliers
                    // par bruit déterministe (jamais un ruban
                    // de terre large et lisse).
                    float bruit = Mathf.PerlinNoise(
                        wx * 0.11f + _scene.Graine,
                        wz * 0.11f) - 0.5f;
                    float dd = d + bruit * 1.6f;
                    float w = dd <= 2.2f ? 0.92f
                        : dd >= 5.2f ? 0f
                        : 0.92f * 0.5f * (1f + Mathf.Cos(
                            Mathf.PI * (dd - 2.2f) / 3f));
                    float avant = alpha[y, x, coucheChemin];
                    if (w <= avant) continue;
                    float resteAvant = 1f - avant;
                    float resteApres = 1f - w;
                    for (int c = 0; c < 4; c++)
                    {
                        if (c == coucheChemin) continue;
                        alpha[y, x, c] = resteAvant > 0.001f
                            ? alpha[y, x, c] * resteApres / resteAvant
                            : 0f;
                    }
                    alpha[y, x, coucheChemin] = w;
                    touches++;
                }
            data.SetAlphamaps(0, 0, alpha);
            EditorUtility.SetDirty(data);

            int rubans = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!t.gameObject.activeSelf) continue;
                if (SousDave(t)) continue;
                string nom = t.name;
                if (!nom.Contains("(chemin_terre)") &&
                    !nom.Contains("(bord fondu)") &&
                    !nom.StartsWith("Couronne terre battue") &&
                    !nom.StartsWith("Fondu de place") &&
                    !nom.Contains("(terre sombre")) continue;
                t.gameObject.SetActive(false);
                EnregistrerInstance(t.gameObject);
                rubans++;
            }
            return "alphamap " +
                   (_scene.Theme == ThemeLotD.Neige
                       ? "neige tassée (couche secondaire)"
                       : "terre (couche terre)") + ", " + touches +
                   " texel(s) relevé(s) en max (idempotent), " +
                   segments.Count + " segment(s) dont liaisons " +
                   "portails/récoltes/place et prolongements " +
                   "dans les défilés, " + rubans +
                   " ruban(s) mesh désactivé(s)";
        }

        // ------------------------------------------------ horizon T4
        // Silhouettes Mountain_L sans colliders, trouées aux
        // sorties de portails (le chemin entre dans la roche,
        // pas dans un pic d'horizon).
        static void HorizonLotD(Transform parent)
        {
            var groupe = Groupe(parent,
                "Horizon LOD (sans colliders)");
            var rng = new System.Random(_scene.Graine);
            var sorties = new List<Vector2>();
            foreach (var a in _zone.Ancrages)
                if (a.Type == TypeAncrage.Portail)
                    sorties.Add(DirectionSortie(a));
            int poses = 0;
            for (int i = 0; i < 14 && poses < 10; i++)
            {
                float ang = i * Mathf.PI * 2f / 14f +
                            (float)rng.NextDouble() * 0.2f;
                var dir = new Vector2(Mathf.Cos(ang),
                                      Mathf.Sin(ang));
                bool trou = false;
                foreach (var s in sorties)
                    if (Vector2.Dot(dir, s) > 0.92f) trou = true;
                if (trou) continue;
                float rx = _zone.Largeur / 2f + 62f +
                           (float)rng.NextDouble() * 30f;
                float rz = _zone.Profondeur / 2f + 62f +
                           (float)rng.NextDouble() * 30f;
                float hauteur = 42f +
                    (float)rng.NextDouble() * 26f;
                var go = Poser(groupe,
                    Rocks + "Aubelia_Mountain_L_0" +
                    (1 + i % 6) + "_LOD.prefab",
                    dir.x * rx, dir.y * rz, hauteur,
                    ang * Mathf.Rad2Deg, true);
                if (go == null) continue;
                Teinter(go, _scene.TeinteHorizon);
                poses++;
            }
        }

        // ------------------------------------------------ densité
        // Exclusions décor : place, chemins, packs réels,
        // portails, récoltes, spawns/PNJ, arène boss.
        static bool ExcluLotD(float x, float z)
        {
            var p = new Vector2(x, z);
            if (DansPlace(p, 3f)) return true;
            if (DistanceChemins(p) < 7f) return true;
            foreach (var kv in _packsReels)
                if (Vector2.Distance(p, kv.Value) < 11f)
                    return true;
            foreach (var a in _zone.Ancrages)
            {
                float rayon = a.Type == TypeAncrage.Portail ? 14f
                    : a.Type == TypeAncrage.Boss ? 15f
                    : a.Nom.StartsWith("poi_recolte_") ? 7f
                    : a.Type == TypeAncrage.SpawnJoueur ||
                      a.Type == TypeAncrage.Pnj ? 8f : 0f;
                if (rayon > 0f && Vector2.Distance(p, new Vector2(
                        a.Position.x, a.Position.z)) < rayon)
                    return true;
            }
            return false;
        }

        // Densité en bordures et grappes (jamais centre de
        // combat/chemin/place) : rochers du thème, buissons
        // secs, souches, roseaux gelés en neige.
        static void DensiteBorduresLotD(Transform parent)
        {
            var groupe = Groupe(parent,
                "Densité bordures (hors chemins/packs/place)");
            var rng = new System.Random(_scene.Graine + 7);
            string[] roches = RochesDefile();
            int poses = 0;
            for (int essai = 0; essai < 420 && poses < 96; essai++)
            {
                float x, z;
                if (essai % 2 == 0)
                {
                    // Anneau de bordure intérieure.
                    float t = (float)rng.NextDouble();
                    int cote = rng.Next(4);
                    float mx = _zone.Largeur / 2f - 5f -
                               (float)rng.NextDouble() * 9f;
                    float mz = _zone.Profondeur / 2f - 5f -
                               (float)rng.NextDouble() * 9f;
                    x = cote == 0 ? -mx : cote == 1 ? mx
                        : (t - 0.5f) * _zone.Largeur;
                    z = cote == 2 ? -mz : cote == 3 ? mz
                        : (t - 0.5f) * _zone.Profondeur;
                }
                else
                {
                    x = ((float)rng.NextDouble() - 0.5f) *
                        (_zone.Largeur - 12f);
                    z = ((float)rng.NextDouble() - 0.5f) *
                        (_zone.Profondeur - 12f);
                }
                if (ExcluLotD(x, z)) continue;
                int choix = rng.Next(10);
                string chemin;
                float hauteur;
                if (choix < 5)
                {
                    chemin = roches[rng.Next(roches.Length)];
                    hauteur = 0.9f +
                        (float)rng.NextDouble() * 1.9f;
                }
                else if (choix < 7)
                {
                    chemin = BasePlate(rng.Next(100));
                    hauteur = 0.35f +
                        (float)rng.NextDouble() * 0.4f;
                }
                else if (choix == 7)
                {
                    chemin = Village + "Aubelia_Stump_A_URP.prefab";
                    hauteur = 0.7f;
                }
                else if (choix == 8)
                {
                    chemin = Repli +
                        "Aubelia_EA03_Nature_Bush_04a_PRE.prefab";
                    hauteur = 0.95f;
                }
                else
                {
                    chemin = _scene.Theme == ThemeLotD.Neige
                        ? Repli +
                          "Aubelia_EA03_Nature_SweetFlag_01a_PRE.prefab"
                        : Repli +
                          "Aubelia_EA03_Nature_Bush_04a_PRE.prefab";
                    hauteur = 1.15f;
                }
                var go = PoserPetit(groupe, chemin, x, z, hauteur,
                    (float)rng.NextDouble() * 360f);
                if (go == null) continue;
                if (_scene.Theme == ThemeLotD.Neige &&
                    chemin.Contains("Bush"))
                    Teinter(go, new Color(0.85f, 0.82f, 0.74f));
                if (_scene.Theme == ThemeLotD.Lumiere &&
                    chemin.Contains("Bush"))
                    Teinter(go, new Color(0.72f, 0.66f, 0.84f));
                poses++;
            }
        }

        // Cours de village : props en bordure extérieure de la
        // place (centre toujours dégagé, espace de marche
        // d'abord — leçon place à fontaine).
        static void CoursVillageLotD(Transform parent)
        {
            var groupe = Groupe(parent,
                "Cours village (bordure de place)");
            var c = _zone.PlazaCentre;
            var t = _zone.PlazaTaille;
            float[][] coins =
            {
                new[] { -1f, -1f }, new[] { 1f, -1f },
                new[] { -1f, 1f }, new[] { 1f, 1f },
            };
            int i = 0;
            foreach (var coin in coins)
            {
                float x = c.x + coin[0] * (t.x / 2f + 3.5f);
                float z = c.y + coin[1] * (t.y / 2f + 3.5f);
                if (DistanceChemins(new Vector2(x, z)) < 5f)
                { i++; continue; }
                PoserPetit(groupe, Village +
                    "Aubelia_Wooden_Barrel_URP.prefab",
                    x, z, 1f, i * 40f);
                PoserPetit(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                    x + coin[0] * 1.6f, z + 0.8f, 0.9f, i * 25f);
                PoserPetit(groupe, Repli +
                    "Aubelia_EA03_Fence_Plank_02" +
                    (char)('a' + i % 4) + "_PRE.prefab",
                    x - coin[0] * 2.2f, z - coin[1] * 1.2f,
                    1.1f, coin[0] > 0f ? 90f : -90f);
                if (i % 2 == 0)
                    PoserPetit(groupe, Fantasy +
                        "CC0_QuaterniusFantasyProps_Bench.prefab",
                        x, z - coin[1] * 3f, 0.8f,
                        coin[1] > 0f ? 180f : 0f);
                else
                    PoserPetit(groupe, Village +
                        "Aubelia_Wooden_Bucket_URP.prefab",
                        x + 1.2f, z - coin[1] * 2.4f, 0.55f, 0f);
                i++;
            }
        }

        // Micro-scènes aux jonctions de chemins : repère bas en
        // bordure, axe de marche libre.
        static void MicroScenesLotD(Transform parent)
        {
            var groupe = Groupe(parent,
                "Micro-scènes jonctions (bordure)");
            int poses = 0;
            foreach (var chemin in _zone.Chemins)
                for (int i = 1; i + 1 < chemin.Length && poses < 6;
                     i++)
                {
                    var v = chemin[i];
                    if (ExcluLotD(v.x, v.y)) continue;
                    var dir = (chemin[i + 1] - chemin[i - 1])
                        .normalized;
                    var cote = new Vector2(-dir.y, dir.x);
                    var p = v + cote * 6.5f;
                    if (ExcluLotD(p.x, p.y)) p = v - cote * 6.5f;
                    if (ExcluLotD(p.x, p.y)) continue;
                    PoserPetit(groupe, BasePlate(poses * 3 + 1),
                        p.x, p.y, 0.5f, poses * 55f);
                    PoserPetit(groupe, poses % 2 == 0
                        ? Village + "Aubelia_Stump_A_URP.prefab"
                        : Village +
                          "Aubelia_Wooden_Barrel_URP.prefab",
                        p.x + cote.x * 1.8f, p.y + cote.y * 1.8f,
                        poses % 2 == 0 ? 0.7f : 1f, poses * 30f);
                    poses++;
                }
        }

        // ------------------------------------------------ récoltes T4
        // Chaque point de récolte a un visuel reconnaissable
        // centré sur son ancrage (interaction E), colliders
        // retirés : un gisement/rack bas ne bloque ni le chemin
        // ni le combat. Minerai = filon sombre, cuir = rack de
        // séchage, cristal = éclats dressés teintés du thème.
        static void RecoltesVisuellesLotD(Transform parent)
        {
            var groupe = Groupe(parent,
                "Récoltes visibles (minerai/cuir/cristal)");
            int i = 0;
            foreach (var a in _zone.Ancrages)
            {
                if (!a.Nom.StartsWith("poi_recolte_")) continue;
                float x = a.Position.x, z = a.Position.z;
                float yaw = (_scene.Graine + i * 47) % 360;
                var sous = Groupe(groupe,
                    "Récolte visible " + a.Nom);
                if (a.Nom.Contains("minerai"))
                {
                    var gisement = PoserPetit(sous,
                        Rocks + "Aubelia_Sharp_Rock_6.prefab",
                        x, z, 1.55f, yaw);
                    if (gisement != null)
                    {
                        gisement.name = "Gisement minerai visible (" +
                                        a.Nom + ")";
                        Teinter(gisement,
                            new Color(0.36f, 0.42f, 0.54f));
                    }
                    var sat = PoserPetit(sous,
                        Rocks + "Aubelia_Sharp_Rock_3.prefab",
                        x - 1.4f, z - 0.9f, 0.8f, yaw + 115f);
                    if (sat != null)
                        Teinter(sat, new Color(0.42f, 0.48f, 0.60f));
                    PoserPetit(sous, BasePlate(i + 2),
                        x - 0.2f, z + 1.6f, 0.45f, yaw + 45f);
                    PoserPetit(sous, Fantasy +
                        "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                        x - 2.6f, z + 1.9f, 0.9f, 15f);
                    PoserPetit(sous, Village +
                        "Aubelia_Wooden_Bucket_URP.prefab",
                        x + 2.1f, z - 1.8f, 0.55f, 0f);
                }
                else if (a.Nom.Contains("cuir"))
                {
                    var rack = PoserPetit(sous, Repli +
                        "Aubelia_EA03_Fence_Plank_02a_PRE.prefab",
                        x, z, 1.15f, yaw);
                    if (rack != null)
                        rack.name = "Rack cuir visible (" +
                                    a.Nom + ")";
                    PoserPetit(sous, Repli +
                        "Aubelia_EA03_Fence_Plank_02c_PRE.prefab",
                        x, z - 0.9f, 1.15f, yaw);
                    var sac = PoserPetit(sous, Fantasy +
                        "CC0_QuaterniusFantasyProps_Bag.prefab",
                        x, z + 0.9f, 0.75f, yaw - 15f);
                    if (sac != null)
                        Teinter(sac, new Color(0.62f, 0.45f, 0.30f));
                    PoserPetit(sous, Village +
                        "Aubelia_Spear_URP.prefab",
                        x + 1.8f, z + 0.6f, 2.2f, 10f);
                    PoserPetit(sous, Village +
                        "Aubelia_Wooden_Barrel_URP.prefab",
                        x + 2.1f, z - 1.2f, 1f, 0f);
                    PoserPetit(sous, Village +
                        "Aubelia_Stump_A_URP.prefab",
                        x - 1.6f, z + 1.2f, 0.7f, 0f);
                }
                else // cristal
                {
                    bool neige = _scene.Theme == ThemeLotD.Neige;
                    var cristal = PoserPetit(sous, neige
                        ? Rocks + "Aubelia_Sharp_Snow_Rock_7.prefab"
                        : Rocks + "Aubelia_Sharp_Rock_9.prefab",
                        x, z, 1.7f, yaw);
                    if (cristal != null)
                    {
                        cristal.name = "Cristal visible (" +
                                       a.Nom + ")";
                        Teinter(cristal, neige
                            ? new Color(0.58f, 0.80f, 1.0f)
                            : new Color(0.72f, 0.62f, 0.95f));
                    }
                    var eclat = PoserPetit(sous, neige
                        ? Rocks + "Aubelia_Sharp_Snow_Rock_2.prefab"
                        : Rocks + "Aubelia_Sharp_Rock_3.prefab",
                        x - 1.2f, z - 0.8f, 0.95f, yaw + 130f);
                    if (eclat != null)
                        Teinter(eclat, neige
                            ? new Color(0.66f, 0.85f, 1.0f)
                            : new Color(0.80f, 0.70f, 1.0f));
                    PoserPetit(sous, BasePlate(i + 5),
                        x + 0.1f, z + 1.5f, 0.5f, yaw + 30f);
                    PoserPetit(sous, Fantasy +
                        "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                        x + 2.3f, z - 1.3f, 0.9f, -20f);
                    PoserPetit(sous, Village +
                        "Aubelia_Wooden_Bucket_URP.prefab",
                        x - 1.8f, z - 1.9f, 0.55f, 0f);
                }
                foreach (var col in sous.gameObject
                             .GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(col);
                i++;
            }
        }

        // Parvis de portails : halte logique en bordure de
        // l'approche, centre de marche et défilé dégagés.
        static void ParvisPortailsLotD(Transform parent)
        {
            var groupe = Groupe(parent,
                "Parvis portails (places logiques)");
            int i = 0;
            foreach (var a in _zone.Ancrages)
            {
                if (a.Type != TypeAncrage.Portail) continue;
                var centre = new Vector2(a.Position.x,
                                         a.Position.z);
                var sortie = DirectionSortie(a);
                var cote = new Vector2(-sortie.y, sortie.x);
                float yaw = Mathf.Atan2(sortie.x, sortie.y) *
                            Mathf.Rad2Deg;
                var banniere = centre - sortie * 9f + cote * 5.5f;
                PoserPetit(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Banner_1.prefab",
                    banniere.x, banniere.y, 2.6f, yaw + 180f);
                var banc = centre - sortie * 9.5f - cote * 5.5f;
                PoserPetit(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Bench.prefab",
                    banc.x, banc.y, 0.8f, yaw + 180f);
                var reserves = centre - sortie * 11f + cote * 6.2f;
                PoserPetit(groupe, Village +
                    "Aubelia_Wooden_Barrel_URP.prefab",
                    reserves.x, reserves.y, 1f, i * 35f);
                PoserPetit(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                    reserves.x + cote.x * 1.5f,
                    reserves.y + cote.y * 1.5f, 0.9f, i * 20f);
                var cloture = centre - sortie * 7f - cote * 6f;
                PoserPetit(groupe, Repli +
                    "Aubelia_EA03_Fence_Plank_02" +
                    (char)('a' + i % 4) + "_PRE.prefab",
                    cloture.x, cloture.y, 1.1f, yaw + 90f);
                var plaque = centre - sortie * 6f + cote * 5.2f;
                PoserPetit(groupe, BasePlate(i + 3),
                    plaque.x, plaque.y, 0.6f, yaw + 40f);
                i++;
            }
        }

        // ------------------------------------------------ défilés T4
        // Même géométrie validée Z1 v9 : parois internes 4
        // stations, épaules chevauchées, congère/base au pied,
        // masse externe, épaules de sortie hautes ; centre de
        // marche ~8 m libre, chemin alphamap continu au-delà.
        static void PassagesRocheuxLotD(Transform parent)
        {
            var groupe = Groupe(parent,
                "Passages rocheux portails (chemin continue)");
            string[] roches = RochesDefile();
            int s = 0;
            foreach (var a in _zone.Ancrages)
            {
                if (a.Type != TypeAncrage.Portail) continue;
                var centre = new Vector2(a.Position.x,
                                         a.Position.z);
                var sortie = DirectionSortie(a);
                var cote = new Vector2(-sortie.y, sortie.x);
                var defile = Groupe(groupe,
                    "Défilé rocheux — " + a.Nom);
                float yaw = Mathf.Atan2(sortie.x, sortie.y) *
                            Mathf.Rad2Deg;
                int compteur = 0;
                float[] stations = { -8f, -2.7f, 2.7f, 8f };
                for (int i = 0; i < stations.Length; i++)
                    foreach (float signe in new[] { -1f, 1f })
                    {
                        var p = centre + sortie * stations[i] +
                                cote * (signe * 7.2f);
                        float hauteur = 4.4f + i * 0.65f +
                            (signe > 0f ? 0.35f : 0f);
                        PoserRocheDefile(defile,
                            roches[(compteur + s) % roches.Length],
                            p, hauteur,
                            yaw + signe * (12f + i * 7f),
                            a.Nom, null);
                        compteur++;
                        var pe = centre +
                            sortie * (stations[i] + 1.6f) +
                            cote * (signe * 8.6f);
                        PoserRocheDefile(defile,
                            roches[(compteur + s + 1) %
                                   roches.Length],
                            pe, hauteur * 0.68f,
                            yaw + signe * (58f + i * 11f),
                            a.Nom, null);
                        compteur++;
                        var pc = centre +
                            sortie * (stations[i] - 0.8f) +
                            cote * (signe * 5.1f);
                        var congere = Poser(defile,
                            BasePlate(compteur + s),
                            pc.x, pc.y, 0.35f,
                            yaw + signe * 30f, false);
                        if (congere != null)
                        {
                            congere.name = "Congère défilé " +
                                a.Nom + " — " + congere.name;
                            OmbresOff(congere);
                        }
                    }
                float[] stationsOuter = { -5.5f, 5.5f };
                for (int i = 0; i < stationsOuter.Length; i++)
                    foreach (float signe in new[] { -1f, 1f })
                    {
                        var p = centre + sortie * stationsOuter[i] +
                                cote * (signe * 10.4f);
                        PoserRocheDefile(defile,
                            roches[(compteur + s + 2) %
                                   roches.Length],
                            p, 6.4f + i * 1.1f,
                            yaw - signe * 18f, a.Nom, null);
                        compteur++;
                    }
                foreach (float signe in new[] { -1f, 1f })
                {
                    var p = centre + sortie * 11.5f +
                            cote * (signe * 6.1f);
                    PoserRocheDefile(defile,
                        roches[(compteur + s + 1) % roches.Length],
                        p, 8f, yaw + signe * 24f, a.Nom, null);
                    compteur++;
                }
                s++;
            }
        }

        // ------------------------------------------------ Mines
        // Galerie défilé autour de chaque échelle/porte :
        // masses Sharp_Rock des deux côtés de l'axe, centre
        // 5 m libre pour échelle/battant (porte pleine 5,6 m),
        // sol = y de l'étage (ancrage de scène). Ascenseurs :
        // cage intégrée existante, pas de défilé (parvis seul).
        static void DefilesGaleriesMines(Transform parent)
        {
            var groupe = Groupe(parent,
                "Passages rocheux galeries (chemin continue)");
            string[] roches = RochesDefile();
            var ancragesScene = AncragesScene();
            int s = 0;
            foreach (var etage in DonneesMinesT3.GenererTranche(
                         _scene.Tranche))
                foreach (var a in etage.Ancrages)
                {
                    if (a.Type != TypeAncrage.Portail) continue;
                    if (a.Nom.StartsWith("portail_ascenseur"))
                        continue;
                    PointAncrageMonde sceneA;
                    Vector3 pos;
                    Vector2 sortie;
                    if (ancragesScene.TryGetValue(a.Nom, out sceneA))
                    {
                        pos = sceneA.transform.position;
                        var avant = sceneA.transform.forward;
                        sortie = new Vector2(avant.x, avant.z);
                        if (sortie.sqrMagnitude < 0.01f)
                            sortie = Vector2.up;
                        sortie = sortie.normalized;
                    }
                    else
                    {
                        pos = new Vector3(a.Position.x,
                            (etage.Position - 1) *
                            DonneesMinesT3.PasVertical,
                            a.Position.z);
                        float rad = a.YawDeg * Mathf.Deg2Rad;
                        sortie = new Vector2(Mathf.Sin(rad),
                                             Mathf.Cos(rad));
                    }
                    var centre = new Vector2(pos.x, pos.z);
                    var cote = new Vector2(-sortie.y, sortie.x);
                    var defile = Groupe(groupe,
                        "Défilé rocheux — " + a.Nom);
                    float yaw = Mathf.Atan2(sortie.x, sortie.y) *
                                Mathf.Rad2Deg;
                    float[] stations = { -4.5f, -1.5f, 1.5f };
                    int compteur = 0;
                    for (int i = 0; i < stations.Length; i++)
                        foreach (float signe in new[] { -1f, 1f })
                        {
                            var p = centre +
                                sortie * stations[i] +
                                cote * (signe * 5.0f);
                            PoserRocheDefile(defile,
                                roches[(compteur + s) %
                                       roches.Length],
                                p, 3.4f + i * 0.45f,
                                yaw + signe * (15f + i * 12f),
                                a.Nom, pos.y);
                            compteur++;
                        }
                    s++;
                }
        }

        // Filons/cristaux Mines déjà visuels (rocher teinté
        // émissif du builder) : satellite + base plate en
        // bordure de salle pour les lire de loin, colliders
        // retirés, teinte par palier (clone partagé).
        static void RecoltesVisiblesMines(Transform parent)
        {
            var groupe = Groupe(parent,
                "Récoltes visibles (filons/cristaux)");
            var ancragesScene = AncragesScene();
            Color[] teintesMinerai =
            {
                new Color(0.45f, 0.38f, 0.32f),
                new Color(0.30f, 0.30f, 0.34f),
                new Color(0.72f, 0.76f, 0.84f),
                new Color(0.72f, 0.55f, 0.30f),
                new Color(0.38f, 0.62f, 0.58f),
                new Color(0.66f, 0.48f, 0.36f),
            };
            Color[] teintesCristal =
            {
                new Color(0.62f, 0.78f, 0.92f),
                new Color(0.66f, 0.84f, 0.80f),
                new Color(0.40f, 0.58f, 0.95f),
                new Color(0.72f, 0.56f, 0.95f),
                new Color(0.82f, 0.68f, 0.98f),
                new Color(0.95f, 0.82f, 0.55f),
            };
            foreach (var etage in DonneesMinesT3.GenererTranche(
                         _scene.Tranche))
                foreach (var a in etage.Ancrages)
                {
                    bool filon = a.Nom.StartsWith("poi_filon_");
                    bool cristal = a.Nom.StartsWith("poi_") &&
                        a.Nom.Contains(DonneesMinesT3.Cristaux[
                            etage.PalierCristal - 1]);
                    if (!filon && !cristal) continue;
                    PointAncrageMonde sceneA;
                    Vector3 pos = ancragesScene.TryGetValue(
                            a.Nom, out sceneA)
                        ? sceneA.transform.position
                        : new Vector3(a.Position.x,
                            (etage.Position - 1) *
                            DonneesMinesT3.PasVertical,
                            a.Position.z);
                    var sous = Groupe(groupe,
                        "Récolte visible " + a.Nom);
                    var satellite = Poser(sous,
                        Rocks + "Aubelia_Sharp_Rock_3.prefab",
                        pos.x + 1.5f, pos.z - 1.1f, 0.95f,
                        etage.Etage * 37f, false, pos.y);
                    if (satellite != null)
                    {
                        satellite.name = (filon
                            ? "Filon visible (" : "Cristal visible (") +
                            a.Nom + ")";
                        Teinter(satellite, filon
                            ? teintesMinerai[
                                etage.PalierMinerai - 1]
                            : teintesCristal[
                                etage.PalierCristal - 1]);
                        OmbresOff(satellite);
                    }
                    var basePlate = Poser(sous,
                        Rocks + "Aubelia_Flat_Rock_4.prefab",
                        pos.x - 0.4f, pos.z + 1.4f, 0.4f,
                        etage.Etage * 53f, false, pos.y);
                    if (basePlate != null) OmbresOff(basePlate);
                    foreach (var col in sous.gameObject
                                 .GetComponentsInChildren<Collider>(
                                     true))
                        Object.DestroyImmediate(col);
                }
        }

        // Parvis ascenseurs : réserves en bordure de cage,
        // centre et cage dégagés.
        static void ParvisAscenseursMines(Transform parent)
        {
            var groupe = Groupe(parent,
                "Parvis ascenseurs (places logiques)");
            var ancragesScene = AncragesScene();
            foreach (var etage in DonneesMinesT3.GenererTranche(
                         _scene.Tranche))
                foreach (var a in etage.Ancrages)
                {
                    if (!a.Nom.StartsWith("portail_ascenseur"))
                        continue;
                    PointAncrageMonde sceneA;
                    Vector3 pos = ancragesScene.TryGetValue(
                            a.Nom, out sceneA)
                        ? sceneA.transform.position
                        : new Vector3(a.Position.x,
                            (etage.Position - 1) *
                            DonneesMinesT3.PasVertical,
                            a.Position.z);
                    var tonneau = Poser(groupe, Village +
                        "Aubelia_Wooden_Barrel_URP.prefab",
                        pos.x + 4.6f, pos.z - 3.2f, 1f,
                        etage.Etage * 29f, false, pos.y);
                    if (tonneau != null) OmbresOff(tonneau);
                    var caisse = Poser(groupe, Fantasy +
                        "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                        pos.x - 4.6f, pos.z - 3.0f, 0.9f,
                        etage.Etage * 41f, false, pos.y);
                    if (caisse != null) OmbresOff(caisse);
                    var banniere = Poser(groupe, Fantasy +
                        "CC0_QuaterniusFantasyProps_Banner_1.prefab",
                        pos.x + 4.8f, pos.z + 3.4f, 2.6f, 180f,
                        false, pos.y);
                    if (banniere != null) OmbresOff(banniere);
                }
        }

        // ------------------------------------------------ pose
        static GameObject PoserPetit(Transform parent, string chemin,
            float x, float z, float hauteurCible, float yaw)
        {
            var go = Poser(parent, chemin, x, z, hauteurCible, yaw,
                           false);
            if (go != null && hauteurCible < 4f) OmbresOff(go);
            return go;
        }

        // Roche de défilé : aucune teinte (texture d'origine),
        // collision réelle conservée/ajoutée alignée sur le yaw
        // (leçon v11 : un trigger minuscule ne compte pas).
        static void PoserRocheDefile(Transform parent, string chemin,
            Vector2 position, float hauteur, float yaw, string seuil,
            float? solY)
        {
            var go = Poser(parent, chemin, position.x, position.y,
                           hauteur, yaw, false, solY);
            if (go == null) return;
            go.name = "Roche défilé " + seuil + " — " + go.name;
            bool collisionReelle = false;
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
            {
                if (!c.enabled || c.isTrigger) continue;
                var bc = c.bounds;
                if (bc.size.y > 0.5f &&
                    Mathf.Max(bc.size.x, bc.size.z) > 0.5f)
                    collisionReelle = true;
            }
            if (!collisionReelle)
            {
                var b = BoundsDe(go);
                var col = go.GetComponent<BoxCollider>();
                if (col == null)
                    col = go.AddComponent<BoxCollider>();
                col.enabled = true;
                col.isTrigger = false;
                col.center = go.transform.InverseTransformPoint(
                    b.center);
                var droite = go.transform.right;
                var avant = go.transform.forward;
                float lx = Mathf.Abs(droite.x) * b.size.x +
                           Mathf.Abs(droite.z) * b.size.z;
                float lz = Mathf.Abs(avant.x) * b.size.x +
                           Mathf.Abs(avant.z) * b.size.z;
                var echelle = go.transform.lossyScale;
                col.size = new Vector3(
                    lx / Mathf.Max(0.01f, Mathf.Abs(echelle.x)),
                    b.size.y / Mathf.Max(0.01f,
                        Mathf.Abs(echelle.y)),
                    lz / Mathf.Max(0.01f, Mathf.Abs(echelle.z)));
                EnregistrerModifications(go);
            }
        }

        // Pose un prefab existant, échelle UNIFORME vers la
        // hauteur cible (0 = native), ancré au sol par ses
        // bounds. solY forcé = plancher d'étage Mines.
        static GameObject Poser(Transform parent, string chemin,
            float x, float z, float hauteurCible, float yaw,
            bool horizon, float? solY = null)
        {
            if (chemin.Contains("_Block_Snow_Rock_") ||
                chemin.Contains("_Square_Snow_Rock_") ||
                chemin.Contains("_Tile_Snow_Rock_") ||
                chemin.Contains("_Block_Rock_") ||
                chemin.Contains("_Square_Rock_") ||
                chemin.Contains("_Tile_Rock_"))
            {
                _manquants++;
                if (!_absents.Contains(chemin + " (dalle interdite)"))
                    _absents.Add(chemin + " (dalle interdite)");
                return null;
            }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                chemin);
            if (prefab == null)
            {
                _manquants++;
                if (!_absents.Contains(chemin)) _absents.Add(chemin);
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(
                prefab);
            go.transform.SetParent(parent, false);
            float solBase = solY.HasValue ? solY.Value : Sol(x, z);
            go.transform.position = new Vector3(x, solBase, z);
            // Préserver la rotation bakée du prefab (FBX X -90),
            // le yaw tourne autour de cette pose (leçon v3).
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f)
                * prefab.transform.rotation;
            if (hauteurCible > 0f)
            {
                var bounds = BoundsDe(go);
                if (bounds.size.y > 0.01f)
                {
                    float s = Mathf.Clamp(
                        hauteurCible / bounds.size.y, 0.02f, 8f);
                    go.transform.localScale *= s;
                }
            }
            if (!horizon)
            {
                var bf = BoundsDe(go);
                float empreinte = Mathf.Max(bf.size.x, bf.size.z);
                float plafond = hauteurCible > 0f
                    ? Mathf.Clamp(hauteurCible * 4f, 2.4f, 6.5f)
                    : 6.5f;
                if (empreinte > plafond)
                    go.transform.localScale *= plafond / empreinte;
            }
            else
            {
                var bh = BoundsDe(go);
                float largeur = Mathf.Max(bh.size.x, bh.size.z);
                float plafondLargeur = Mathf.Clamp(
                    hauteurCible * 3.2f, 120f, 280f);
                if (largeur > plafondLargeur)
                    go.transform.localScale *=
                        plafondLargeur / largeur;
            }
            // Ancrage : bas des bounds sur le point de sol le
            // plus bas sous l'empreinte, enfoncement borné.
            var b = BoundsDe(go);
            float solBas = solBase;
            if (!solY.HasValue)
                foreach (float cx in new[] { b.min.x, b.max.x })
                    foreach (float cz in new[] { b.min.z, b.max.z })
                        solBas = Mathf.Min(solBas, Sol(cx, cz));
            float enfonce = horizon ? 2f
                : Mathf.Clamp(0.06f + b.size.y * 0.04f,
                              0.06f, 0.35f);
            var p = go.transform.position;
            p.y += solBas - b.min.y - enfonce;
            go.transform.position = p;

            foreach (var rb in go.GetComponentsInChildren<Rigidbody>(
                         true))
                Object.DestroyImmediate(rb);
            foreach (var r in go.GetComponentsInChildren<Renderer>(
                         true))
                if (b.size.y < 4f || horizon)
                    r.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var l in go.GetComponentsInChildren<Light>(true))
                l.shadows = LightShadows.None;
            if (horizon)
                foreach (var c in go.GetComponentsInChildren<Collider>(
                             true))
                    Object.DestroyImmediate(c);
            bool petitProp = b.size.y < 2.5f;
            var flags = horizon
                ? StaticEditorFlags.OccludeeStatic
                : StaticEditorFlags.BatchingStatic |
                  StaticEditorFlags.OccludeeStatic |
                  (petitProp ? 0 : StaticEditorFlags.OccluderStatic);
            foreach (var t in go.GetComponentsInChildren<Transform>(
                         true))
                GameObjectUtility.SetStaticEditorFlags(
                    t.gameObject,
                    GameObjectUtility.GetStaticEditorFlags(
                        t.gameObject) | flags);
            EnregistrerModifications(go);
            _poses++;
            return go;
        }

        // Bounds mesh LOD0 seulement (particules/LOD secondaires
        // faussaient ancrage et échelle, leçon v3).
        static Bounds BoundsDe(GameObject go)
        {
            var lod0 = new HashSet<Renderer>();
            foreach (var groupe in
                     go.GetComponentsInChildren<LODGroup>(true))
            {
                var lods = groupe.GetLODs();
                if (lods.Length > 0)
                    foreach (var r in lods[0].renderers)
                        if (r != null) lod0.Add(r);
            }
            bool init = false;
            var bounds = new Bounds(go.transform.position,
                                    Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>(
                         true))
            {
                if (!(r is MeshRenderer) &&
                    !(r is SkinnedMeshRenderer)) continue;
                if (lod0.Count > 0 && !lod0.Contains(r) &&
                    r.GetComponentInParent<LODGroup>() != null)
                    continue;
                if (!init) { bounds = r.bounds; init = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (!init)
                return new Bounds(go.transform.position,
                                  Vector3.one);
            return bounds;
        }

        static void OmbresOff(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(
                         true))
                if (r.shadowCastingMode != ShadowCastingMode.Off)
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                    EnregistrerInstance(r);
                }
        }

        // Recoloration par clones partagés par teinte (jamais
        // le matériau d'origine, jamais de property block).
        static readonly Dictionary<string, Material> _teintes =
            new Dictionary<string, Material>();
        static void Teinter(GameObject go, Color teinte)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(
                         true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string cle = mats[i].GetInstanceID() + ":" +
                        teinte.r.ToString("0.00") + "," +
                        teinte.g.ToString("0.00") + "," +
                        teinte.b.ToString("0.00");
                    Material clone;
                    if (!_teintes.TryGetValue(cle, out clone) ||
                        clone == null)
                    {
                        clone = new Material(mats[i]);
                        clone.name = mats[i].name +
                                     " (teinte lot D)";
                        if (clone.HasProperty("_BaseColor"))
                            clone.SetColor("_BaseColor", teinte);
                        if (clone.HasProperty("_Color"))
                            clone.SetColor("_Color", teinte);
                        clone.enableInstancing = true;
                        _teintes[cle] = clone;
                    }
                    mats[i] = clone;
                }
                r.sharedMaterials = mats;
                r.SetPropertyBlock(null);
                EnregistrerInstance(r);
            }
        }
    }
}
