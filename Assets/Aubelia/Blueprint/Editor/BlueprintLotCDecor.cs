// Aubelia Online — Blueprint lot C, volet DÉCOR (2026-12-17).
// Fichier compagnon de BlueprintLotC.cs : même classe partial.
// Horizon deux rangées teinté thème, grappes de rochers en
// bordures, cours de village/camp en bordure de place (centre
// dégagé), micro-scènes le long des chemins, récoltes visibles
// centrées sur les ancrages poi_recolte_*, parvis de portails
// meublés, défilés rocheux à chemin continu (pics Sharp_Rock
// volumétriques seulement en paroi : jamais Flat/Stonehenge/
// cliff/dalle, leçon « blocs bleus plats » Z1 v9), ambiance feu
// (flammes/vapeur existantes bornées) ou pierre (bougies).
// Aucun effet de sort en décor, aucun design par primitives.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T4;

namespace Aubelia.Blueprint.Editor
{
    public static partial class BlueprintLotC
    {
        // Pics volumétriques prouvés en défilé Z1 (variantes
        // neige là-bas, variantes roche nue ici : feu/pierre).
        static readonly string[] RochesDefile =
        {
            Rocks + "Aubelia_Sharp_Rock_5.prefab",
            Rocks + "Aubelia_Sharp_Rock_6.prefab",
            Rocks + "Aubelia_Sharp_Rock_8.prefab",
            Rocks + "Aubelia_Sharp_Rock_11.prefab",
        };
        static readonly string[] EpaulesDefile =
        {
            Rocks + "Aubelia_Sharp_Rock_11.prefab",
            Rocks + "Aubelia_Sharp_Rock_5.prefab",
            Rocks + "Aubelia_Sharp_Rock_6.prefab",
            Rocks + "Aubelia_Sharp_Rock_8.prefab",
        };

        // ------------------------------------------------ horizon
        // Deux rangées Mountain_L_LOD sans colliders autour de la
        // carte, sud bas et loin pour la caméra basse, trouées
        // aux portails de bordure (le défilé reste la sortie
        // lisible, pas un pic posé dessus).
        static void HorizonLotC(Transform parent)
        {
            var groupe = Groupe(parent,
                "Horizon Lot C (2 rangées, sans colliders)");
            float lx = _zone.Largeur / 2f, lz = _zone.Profondeur / 2f;
            var rng = new System.Random(_carte.Graine);
            // Rangée A proche, rangée B lointaine plus pâle.
            PoserRangeeHorizon(groupe, lx + 42f, lz + 42f, 52f,
                _carte.TeinteHorizon, rng, 1);
            PoserRangeeHorizon(groupe, lx + 88f, lz + 88f, 72f,
                _carte.TeinteHorizonLointain, rng, 8);
        }

        static void PoserRangeeHorizon(Transform groupe,
            float rx, float rz, float hauteurBase, Color teinte,
            System.Random rng, int decalageIndice)
        {
            // Périmètre échantillonné tous les ~55 m, sud abaissé.
            var points = new List<Vector2>();
            for (float x = -rx; x <= rx; x += 55f)
            {
                points.Add(new Vector2(x, rz));
                points.Add(new Vector2(x, -rz));
            }
            for (float z = -rz + 55f; z < rz; z += 55f)
            {
                points.Add(new Vector2(-rx, z));
                points.Add(new Vector2(rx, z));
            }
            int i = 0;
            foreach (var p in points)
            {
                i++;
                // Trouée aux portails : aucun pic dans l'axe de
                // sortie d'un défilé (30 m).
                bool trou = false;
                foreach (var a in _zone.Ancrages)
                    if (a.Type == TypeAncrage.Portail &&
                        Vector2.Distance(p, new Vector2(
                            a.Position.x, a.Position.z)) < 34f)
                        trou = true;
                if (trou) continue;
                float hauteur = hauteurBase +
                    (float)rng.NextDouble() * 14f;
                if (p.y < 0f) hauteur *= 0.45f;   // sud bas
                int indice = 1 + ((i + decalageIndice) % 20);
                var go = Poser(groupe,
                    Rocks + "Aubelia_Mountain_L_" +
                    indice.ToString("00") + "_LOD.prefab",
                    p.x, p.y, hauteur,
                    Mathf.Atan2(-p.x, -p.y) * Mathf.Rad2Deg, true);
                if (go == null) continue;
                foreach (var c in go
                             .GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                foreach (var r in go
                             .GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.Off;
                Teinter(go, teinte);
            }
        }

        // ------------------------------------------------ densité
        // Grappes de rochers en bordures et îlots intérieurs
        // libres (un gros + satellites), jamais un semis
        // uniforme, jamais place/chemins/packs/portails/récoltes
        // (ExcluLotC). Feu : roche sombre teintée braise douce ;
        // pierre : roche claire. Buissons secs rares en bordure.
        static void DensiteLotC(Transform parent)
        {
            var groupe = Groupe(parent,
                "Densité Lot C bordures (grappes)");
            var rng = new System.Random(_carte.Graine + 17);
            float lx = _zone.Largeur / 2f - 6f;
            float lz = _zone.Profondeur / 2f - 6f;
            int grappes = 0, essais = 0;
            while (grappes < 26 && essais++ < 400)
            {
                float x, z;
                if (grappes % 2 == 0)
                {
                    // Bande de bordure (nord/sud/est/ouest).
                    int cote = rng.Next(4);
                    x = -lx + (float)rng.NextDouble() * 2f * lx;
                    z = -lz + (float)rng.NextDouble() * 2f * lz;
                    if (cote == 0) z = lz - (float)rng.NextDouble() * 7f;
                    if (cote == 1) z = -lz + (float)rng.NextDouble() * 7f;
                    if (cote == 2) x = -lx + (float)rng.NextDouble() * 7f;
                    if (cote == 3) x = lx - (float)rng.NextDouble() * 7f;
                }
                else
                {
                    x = -lx + (float)rng.NextDouble() * 2f * lx;
                    z = -lz + (float)rng.NextDouble() * 2f * lz;
                }
                if (ExcluLotC(x, z)) continue;
                grappes++;
                int membres = 3 + rng.Next(2);
                for (int j = 0; j < membres; j++)
                {
                    float angle = j * 2.4f +
                        (float)rng.NextDouble();
                    float rayon = j == 0 ? 0f
                        : 1.6f + (float)rng.NextDouble() * 1.4f;
                    float px = x + Mathf.Cos(angle) * rayon;
                    float pz = z + Mathf.Sin(angle) * rayon;
                    if (ExcluLotC(px, pz)) continue;
                    int n = 1 + rng.Next(11);
                    float hauteur = j == 0
                        ? 2.4f + (float)rng.NextDouble() * 1.2f
                        : 0.7f + (float)rng.NextDouble() * 1.3f;
                    var go = PoserPetit(groupe,
                        Rocks + "Aubelia_Sharp_Rock_" + n + ".prefab",
                        px, pz, hauteur,
                        (float)rng.NextDouble() * 360f);
                    if (go != null && _carte.Feu)
                        Teinter(go, _carte.TeinteRoche);
                }
            }
            // Buissons secs / souches en bordure, teinte désaturée.
            int buissons = 0;
            essais = 0;
            while (buissons < 10 && essais++ < 200)
            {
                float x = -lx + (float)rng.NextDouble() * 2f * lx;
                float z = (rng.Next(2) == 0 ? -1f : 1f) *
                    (lz - (float)rng.NextDouble() * 8f);
                if (ExcluLotC(x, z)) continue;
                buissons++;
                var go = PoserPetit(groupe, Repli +
                    "Aubelia_EA03_Nature_Bush_04a_PRE.prefab",
                    x, z, 0.9f + (buissons % 3) * 0.2f,
                    buissons * 53f);
                if (go != null)
                    Teinter(go, _carte.Feu
                        ? new Color(0.72f, 0.58f, 0.44f)
                        : new Color(0.78f, 0.74f, 0.62f));
            }
        }

        // ------------------------------------------------ cours village
        // Cours vivantes en bordure de place autour de l'auberge
        // (Landmark) et de la forge : clôtures, réserves, enclume,
        // bancs, bannières. Centre de place et postes PNJ
        // dégagés (vérifiés un par un), jamais sur un chemin.
        static void CoursVillageLotC(Transform parent)
        {
            var groupe = Groupe(parent,
                "Cours village Lot C (bordure de place)");
            Vector2 centre = _zone.PlazaCentre;
            // Anneau de bordure de place : 8 emplacements aux
            // coins/côtés, reculés de 3 m vers l'intérieur.
            float hx = _zone.PlazaTaille.x / 2f - 3f;
            float hz = _zone.PlazaTaille.y / 2f - 3f;
            string[] props =
            {
                Village + "Aubelia_Wooden_Barrel_URP.prefab",
                Fantasy + "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                Fantasy + "CC0_QuaterniusFantasyProps_Bench.prefab",
                Fantasy + "CC0_QuaterniusFantasyProps_Bag.prefab",
                Village + "Aubelia_Stump_A_URP.prefab",
                Fantasy + "CC0_QuaterniusFantasyProps_Barrel_Apples.prefab",
                Village + "Aubelia_Wooden_Bucket_URP.prefab",
                Fantasy + "CC0_QuaterniusFantasyProps_Cauldron.prefab",
            };
            float[] hauteurs = { 1f, 0.9f, 0.8f, 0.7f, 0.7f, 0.9f,
                0.55f, 0.9f };
            var coins = new[]
            {
                new Vector2(-hx, -hz), new Vector2(0f, -hz),
                new Vector2(hx, -hz), new Vector2(hx, 0f),
                new Vector2(hx, hz), new Vector2(0f, hz),
                new Vector2(-hx, hz), new Vector2(-hx, 0f),
            };
            for (int i = 0; i < coins.Length; i++)
            {
                var p = centre + coins[i];
                if (!LibreCours(p)) continue;
                PoserPetit(groupe, props[i], p.x, p.y,
                    hauteurs[i], i * 45f);
                var p2 = p + new Vector2(
                    coins[i].x >= 0f ? -1.6f : 1.6f,
                    coins[i].y >= 0f ? -1.2f : 1.2f);
                if (LibreCours(p2))
                    PoserPetit(groupe,
                        Village + "Aubelia_Wooden_Barrel_URP.prefab",
                        p2.x, p2.y, 1f, i * 70f);
            }
            // Forge : enclume, râtelier, lance en bordure de cour,
            // décalés du bâtiment vers la place.
            Vector2 forge = _zone.BatimentForge;
            Vector2 versPlace = (centre - forge).normalized;
            Vector2 cote = new Vector2(-versPlace.y, versPlace.x);
            PoserSiLibreCours(groupe,
                Village + "Aubelia_Anvil_URP.prefab",
                forge + versPlace * 6f + cote * 2.5f, 0.9f, 30f);
            PoserSiLibreCours(groupe,
                Village + "Aubelia_Weapon_Stand_URP.prefab",
                forge + versPlace * 6f - cote * 2.5f, 1.6f, -90f);
            PoserSiLibreCours(groupe,
                Village + "Aubelia_Spear_URP.prefab",
                forge + versPlace * 7.5f, 2.2f, 15f);
            // Auberge : bannière + banc face à la place.
            Vector2 auberge = _zone.Landmark;
            Vector2 versPlaceA = (centre - auberge).normalized;
            Vector2 coteA = new Vector2(-versPlaceA.y, versPlaceA.x);
            PoserSiLibreCours(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Banner_1.prefab",
                auberge + versPlaceA * 6f + coteA * 3f, 2.6f, 180f);
            PoserSiLibreCours(groupe, Fantasy +
                "CC0_QuaterniusFantasyProps_Bench.prefab",
                auberge + versPlaceA * 6f - coteA * 3f, 0.8f, 180f);
        }

        static bool LibreCours(Vector2 p)
        {
            // Pas sur un chemin, pas sur un poste PNJ/ancrage,
            // pas au centre de la place (anneau seulement).
            if (DistanceChemins(p) < 3.5f) return false;
            foreach (var a in _zone.Ancrages)
                if (Vector2.Distance(p, new Vector2(
                        a.Position.x, a.Position.z)) < 3.2f)
                    return false;
            return true;
        }

        static void PoserSiLibreCours(Transform groupe, string chemin,
            Vector2 p, float hauteur, float yaw)
        {
            if (LibreCours(p))
                PoserPetit(groupe, chemin, p.x, p.y, hauteur, yaw);
        }

        // ------------------------------------------------ micro-scènes
        // Haltes logiques le long du chemin principal, hors axe
        // (8-12 m), espacées : convoi, camp, halte de mineur/
        // carrier selon le thème. Positions dérivées des points
        // de chemin des données, vérifiées libres une par une.
        static void MicroScenesLotC(Transform parent)
        {
            var groupe = Groupe(parent,
                "Micro-scènes Lot C (règle 45 m)");
            if (_zone.Chemins == null || _zone.Chemins.Length == 0)
                return;
            var principal = _zone.Chemins[0];
            int scene = 0;
            for (int i = 1; i + 1 < principal.Length && scene < 4; i++)
            {
                Vector2 a = principal[i], b = principal[i + 1];
                Vector2 dir = (b - a).normalized;
                Vector2 cote = new Vector2(-dir.y, dir.x);
                float signe = scene % 2 == 0 ? 1f : -1f;
                Vector2 baseP = a + cote * (signe * 10f);
                if (ExcluLotC(baseP.x, baseP.y) ||
                    DistanceChemins(baseP) < 7f) continue;
                scene++;
                if (scene == 1)
                {
                    PoserPetit(groupe,
                        Village + "Aubelia_Wooden_Cart_URP.prefab",
                        baseP.x, baseP.y, 1.5f, scene * 35f);
                    PoserPetit(groupe,
                        Village + "Aubelia_Wooden_Barrel_URP.prefab",
                        baseP.x + 2.2f, baseP.y + 1f, 1f, 0f);
                    PoserPetit(groupe, Fantasy +
                        "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                        baseP.x - 1.8f, baseP.y - 1.4f, 0.9f, 20f);
                    PoserPetit(groupe, Fantasy +
                        "CC0_QuaterniusFantasyProps_Bag.prefab",
                        baseP.x + 1f, baseP.y - 2f, 0.7f, -15f);
                }
                else if (scene == 2)
                {
                    var bougies = PoserPetit(groupe, Candles,
                        baseP.x, baseP.y, 0f, 0f);
                    if (bougies != null) BornerVfx(bougies, 60);
                    PoserPetit(groupe, Fantasy +
                        "CC0_QuaterniusFantasyProps_Cauldron.prefab",
                        baseP.x + 1.4f, baseP.y + 0.8f, 0.9f, 0f);
                    PoserPetit(groupe, Fantasy +
                        "CC0_QuaterniusFantasyProps_Bench.prefab",
                        baseP.x - 1.6f, baseP.y - 1f, 0.8f, 140f);
                    PoserPetit(groupe,
                        Village + "Aubelia_Stump_A_URP.prefab",
                        baseP.x + 0.8f, baseP.y - 1.8f, 0.7f, 0f);
                }
                else
                {
                    // Halte de travail : mineur (feu) / carrier
                    // (pierre), même logique de props existants.
                    PoserPetit(groupe, Repli +
                        "Aubelia_EA03_Prop_Container_Crate_01a_PRE.prefab",
                        baseP.x, baseP.y, 0.9f, 10f);
                    PoserPetit(groupe,
                        Village + "Aubelia_Wooden_Bucket_URP.prefab",
                        baseP.x + 1.5f, baseP.y - 1f, 0.55f, 0f);
                    PoserPetit(groupe, Repli +
                        "Aubelia_EA03_Prop_House_Stove_01b_PRE.prefab",
                        baseP.x + 2f, baseP.y + 1.5f, 1.1f, -30f);
                    PoserPetit(groupe, Repli +
                        "Aubelia_EA03_Prop_Container_Chest_02a_PRE.prefab",
                        baseP.x - 1.5f, baseP.y + 1.6f, 0.9f, 35f);
                    var roche = PoserPetit(groupe,
                        Rocks + "Aubelia_Sharp_Rock_4.prefab",
                        baseP.x - 2.4f, baseP.y - 1.2f, 1.1f, 60f);
                    if (roche != null && _carte.Feu)
                        Teinter(roche, _carte.TeinteRoche);
                }
            }
        }

        // ------------------------------------------------ récoltes
        // Chaque poi_recolte_* reçoit un visuel reconnaissable
        // centré sur l'ancrage exact (leçon Z1 v7) : gisement
        // minerai (roche sombre teintée + satellites + caisse/
        // seau), rack cuir (clôture-étendoir + sac tanné + lance),
        // cristal (éclats dressés teintés selon le thème : braise
        // orangée douce en feu, adamantite bleu-gris en pierre).
        // IDs/flags de récolte intacts, portée E dégagée.
        static void RecoltesVisuellesLotC(Transform parent)
        {
            var groupe = Groupe(parent,
                "Récoltes visibles Lot C (minerai/cuir/cristal)");
            int idx = 0;
            foreach (var a in _zone.Ancrages)
            {
                if (!a.Nom.StartsWith("poi_recolte_")) continue;
                idx++;
                float x = a.Position.x, z = a.Position.z;
                if (a.Nom.Contains("minerai"))
                {
                    var gisement = PoserPetit(groupe,
                        Rocks + "Aubelia_Sharp_Rock_6.prefab",
                        x, z, 1.55f, 25f + idx * 40f);
                    if (gisement != null)
                    {
                        gisement.name = "Gisement minerai visible (" +
                            a.Nom + ")";
                        Teinter(gisement, _carte.Feu
                            ? new Color(0.42f, 0.34f, 0.32f)
                            : new Color(0.40f, 0.46f, 0.58f));
                    }
                    var sat = PoserPetit(groupe,
                        Rocks + "Aubelia_Sharp_Rock_3.prefab",
                        x - 1.4f, z - 0.9f, 0.8f, 140f);
                    if (sat != null) Teinter(sat, _carte.Feu
                        ? new Color(0.48f, 0.38f, 0.36f)
                        : new Color(0.46f, 0.52f, 0.64f));
                    PoserPetit(groupe,
                        Rocks + "Aubelia_Flat_Rock_4.prefab",
                        x - 0.2f, z + 1.6f, 0.45f, 70f);
                    PoserPetit(groupe, Fantasy +
                        "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                        x - 2.6f, z + 1.9f, 0.9f, 15f);
                    PoserPetit(groupe,
                        Village + "Aubelia_Wooden_Bucket_URP.prefab",
                        x + 2.1f, z - 1.8f, 0.55f, 0f);
                }
                else if (a.Nom.Contains("cuir"))
                {
                    var rack = PoserPetit(groupe, Repli +
                        "Aubelia_EA03_Fence_Plank_02a_PRE.prefab",
                        x, z, 1.15f, idx * 30f);
                    if (rack != null)
                        rack.name = "Rack cuir visible (" + a.Nom + ")";
                    PoserPetit(groupe, Repli +
                        "Aubelia_EA03_Fence_Plank_02c_PRE.prefab",
                        x, z - 0.9f, 1.15f, idx * 30f);
                    var sac = PoserPetit(groupe, Fantasy +
                        "CC0_QuaterniusFantasyProps_Bag.prefab",
                        x, z + 0.9f, 0.75f, -15f);
                    if (sac != null)
                        Teinter(sac, new Color(0.62f, 0.45f, 0.30f));
                    PoserPetit(groupe,
                        Village + "Aubelia_Spear_URP.prefab",
                        x + 1.8f, z + 0.6f, 2.2f, 10f);
                    PoserPetit(groupe,
                        Village + "Aubelia_Stump_A_URP.prefab",
                        x - 1.6f, z + 1.2f, 0.7f, 0f);
                    PoserPetit(groupe,
                        Village + "Aubelia_Wooden_Barrel_URP.prefab",
                        x + 2.1f, z - 1.2f, 1f, 0f);
                }
                else if (a.Nom.Contains("cristal"))
                {
                    Color teinteCristal = _carte.Feu
                        ? new Color(0.95f, 0.58f, 0.34f)
                        : new Color(0.58f, 0.74f, 0.95f);
                    var cristal = PoserPetit(groupe,
                        Rocks + "Aubelia_Sharp_Rock_7.prefab",
                        x, z, 1.7f, -20f + idx * 35f);
                    if (cristal != null)
                    {
                        cristal.name = "Cristal visible (" + a.Nom + ")";
                        Teinter(cristal, teinteCristal);
                    }
                    var eclat = PoserPetit(groupe,
                        Rocks + "Aubelia_Sharp_Rock_2.prefab",
                        x - 1.2f, z - 0.8f, 0.95f, 110f);
                    if (eclat != null) Teinter(eclat, teinteCristal);
                    var eclat2 = PoserPetit(groupe,
                        Rocks + "Aubelia_Sharp_Rock_10.prefab",
                        x + 1.3f, z + 0.8f, 0.75f, -80f);
                    if (eclat2 != null) Teinter(eclat2, teinteCristal);
                    PoserPetit(groupe,
                        Rocks + "Aubelia_Flat_Rock_9.prefab",
                        x + 0.1f, z + 1.5f, 0.5f, 30f);
                    PoserPetit(groupe, Fantasy +
                        "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                        x + 2.3f, z - 1.3f, 0.9f, -20f);
                }
            }
        }

        // ------------------------------------------------ parvis + défilés
        // Direction de sortie d'un portail (vérifiée hors moteur
        // sur les 12 portails du lot) : portail en bordure de
        // carte (<= 8 m) = vers l'extérieur par le bord le plus
        // proche ; portail de branche intérieur = vers son
        // spawn_branche_* (point de retour, dans l'axe du
        // défilé) ; repli = de la place vers le portail. La
        // seule direction place->portail donnait ouest pour les
        // retours nord Fournaise/Tombe (place décalée à l'est).
        static Vector2 DirectionSortie(AncrageT4 portail)
        {
            float x = portail.Position.x, z = portail.Position.z;
            float lx = _zone.Largeur / 2f, lz = _zone.Profondeur / 2f;
            float dEst = lx - x, dOuest = x + lx;
            float dNord = lz - z, dSud = z + lz;
            float dMin = Mathf.Min(Mathf.Min(dEst, dOuest),
                Mathf.Min(dNord, dSud));
            if (dMin <= 8f)
            {
                if (dMin == dEst) return Vector2.right;
                if (dMin == dOuest) return Vector2.left;
                if (dMin == dNord) return Vector2.up;
                return Vector2.down;
            }
            string nomSpawn = "spawn_branche_" +
                portail.Nom.Replace("portail_", "");
            foreach (var a in _zone.Ancrages)
                if (a.Nom == nomSpawn)
                {
                    Vector2 d = new Vector2(a.Position.x - x,
                        a.Position.z - z);
                    if (Mathf.Abs(d.x) >= Mathf.Abs(d.y))
                        return new Vector2(Mathf.Sign(d.x), 0f);
                    return new Vector2(0f, Mathf.Sign(d.y));
                }
            Vector2 dp = new Vector2(x, z) - _zone.PlazaCentre;
            if (Mathf.Abs(dp.x) >= Mathf.Abs(dp.y))
                return new Vector2(Mathf.Sign(dp.x), 0f);
            return new Vector2(0f, Mathf.Sign(dp.y));
        }

        // Point dans l'empreinte d'un défilé (station le long de
        // l'axe, latéral) : paroi seulement ou couloir entier.
        static bool DansDefile(Vector2 p, bool paroiSeulement)
        {
            foreach (var a in _zone.Ancrages)
            {
                if (a.Type != TypeAncrage.Portail) continue;
                Vector2 centre = new Vector2(a.Position.x,
                    a.Position.z);
                Vector2 sortie = DirectionSortie(a);
                Vector2 cote = new Vector2(-sortie.y, sortie.x);
                Vector2 rel = p - centre;
                float station = Vector2.Dot(rel, sortie);
                float lateral = Mathf.Abs(Vector2.Dot(rel, cote));
                if (station < -11f || station > 13f) continue;
                if (paroiSeulement
                        ? lateral >= 3.8f && lateral <= 13.5f
                        : lateral <= 13.5f)
                    return true;
            }
            return false;
        }

        static string NomLisiblePortail(AncrageT4 portail)
        {
            var cible = DonneesMondeT4.ParId(portail.ZoneCible);
            if (cible != null) return cible.Nom;
            if (portail.ZoneCible == "foret") return "Forêt";
            return portail.Nom;
        }

        // Parvis meublés en bordure du couloir de défilé : halte
        // logique avant le passage, centre de marche dégagé.
        static void ParvisPortailsLotC(Transform parent)
        {
            var groupe = Groupe(parent,
                "Parvis portails Lot C (places logiques)");
            foreach (var a in _zone.Ancrages)
            {
                if (a.Type != TypeAncrage.Portail) continue;
                Vector2 centre = new Vector2(a.Position.x,
                    a.Position.z);
                Vector2 sortie = DirectionSortie(a);
                Vector2 cote = new Vector2(-sortie.y, sortie.x);
                float yaw = Mathf.Atan2(sortie.x, sortie.y) *
                    Mathf.Rad2Deg;
                // Reculés de 7 m avant le seuil, latéral ±6 m :
                // hors couloir (bord rocheux ~4 m de l'axe).
                Vector2 p1 = centre - sortie * 7f + cote * 6f;
                Vector2 p2 = centre - sortie * 7f - cote * 6f;
                PoserPetit(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Banner_1.prefab",
                    p1.x, p1.y, 2.6f, yaw + 180f);
                PoserPetit(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Bench.prefab",
                    p2.x, p2.y, 0.8f, yaw);
                PoserPetit(groupe,
                    Village + "Aubelia_Wooden_Barrel_URP.prefab",
                    p1.x + cote.x * 1.6f, p1.y + cote.y * 1.6f,
                    1f, 0f);
                PoserPetit(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                    p2.x - cote.x * 1.6f, p2.y - cote.y * 1.6f,
                    0.9f, 20f);
                PoserPetit(groupe,
                    Village + "Aubelia_Spear_URP.prefab",
                    p1.x - sortie.x * 1.5f, p1.y - sortie.y * 1.5f,
                    2.2f, 10f);
            }
        }

        // Défilés rocheux (Dave Z1 13 h 21/13 h 37 validé) :
        // 22 roches par seuil — parois internes 4 stations x2 +
        // épaules chevauchées x2, masse externe 4, épaules de
        // sortie 2 — pics Sharp_Rock volumétriques teintés
        // thème en douceur (jamais aplat : teinte proche de la
        // texture d'origine), éboulis bas Flat_Rock au pied
        // (jamais une paroi), centre de marche ~8 m libre,
        // collision réelle sur les parois.
        static void PassagesRocheuxLotC(Transform parent)
        {
            var groupe = Groupe(parent,
                "Passages rocheux portails Lot C (chemin continue)");
            int s = 0;
            foreach (var a in _zone.Ancrages)
            {
                if (a.Type != TypeAncrage.Portail) continue;
                s++;
                string nom = NomLisiblePortail(a);
                Vector2 centre = new Vector2(a.Position.x,
                    a.Position.z);
                Vector2 sortie = DirectionSortie(a);
                Vector2 cote = new Vector2(-sortie.y, sortie.x);
                var defile = Groupe(groupe,
                    "Défilé rocheux — " + nom);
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
                        PoserRocheDefileLotC(defile,
                            RochesDefile[(compteur + s) %
                                RochesDefile.Length],
                            p, hauteur,
                            yaw + signe * (12f + i * 7f), nom);
                        compteur++;
                        var pe = centre +
                            sortie * (stations[i] + 1.6f) +
                            cote * (signe * 8.6f);
                        PoserRocheDefileLotC(defile,
                            EpaulesDefile[(compteur + s) %
                                EpaulesDefile.Length],
                            pe, hauteur * 0.68f,
                            yaw + signe * (58f + i * 11f), nom);
                        compteur++;
                        var pc = centre +
                            sortie * (stations[i] - 0.8f) +
                            cote * (signe * 5.1f);
                        var eboulis = Poser(defile,
                            Rocks + "Aubelia_Flat_Rock_" +
                            (3 + (compteur % 8)) + ".prefab",
                            pc.x, pc.y, 0.35f,
                            yaw + signe * 30f, false);
                        if (eboulis != null)
                        {
                            eboulis.name = "Éboulis défilé " + nom +
                                " — " + eboulis.name;
                            OmbresOff(eboulis);
                            if (_carte.Feu)
                                Teinter(eboulis, _carte.TeinteRoche);
                        }
                    }

                float[] stationsOuter = { -5.5f, 5.5f };
                for (int i = 0; i < stationsOuter.Length; i++)
                    foreach (float signe in new[] { -1f, 1f })
                    {
                        var p = centre + sortie * stationsOuter[i] +
                                cote * (signe * 10.4f);
                        PoserRocheDefileLotC(defile,
                            RochesDefile[(compteur + s + 2) %
                                RochesDefile.Length],
                            p, 6.4f + i * 1.1f,
                            yaw - signe * 18f, nom);
                        compteur++;
                    }

                foreach (float signe in new[] { -1f, 1f })
                {
                    var p = centre + sortie * 11.5f +
                            cote * (signe * 6.1f);
                    PoserRocheDefileLotC(defile,
                        RochesDefile[(compteur + s + 1) %
                            RochesDefile.Length],
                        p, 8f, yaw + signe * 24f, nom);
                    compteur++;
                }
            }
        }

        static void PoserRocheDefileLotC(Transform parent,
            string chemin, Vector2 position, float hauteur,
            float yaw, string seuil)
        {
            // Jamais une paroi sur un spawn/PNJ/récolte : roche
            // sautée et loguée (audit tolère >= 18/22 par défilé).
            foreach (var a in _zone.Ancrages)
            {
                if (a.Type == TypeAncrage.Portail ||
                    a.Type == TypeAncrage.Monstre ||
                    a.Type == TypeAncrage.Boss) continue;
                if (Vector2.Distance(position, new Vector2(
                        a.Position.x, a.Position.z)) < 4.5f)
                {
                    Debug.Log("[Blueprint Lot C] " + _zone.Scene +
                        " défilé " + seuil + " : roche sautée à " +
                        position + " (à moins de 4,5 m de " + a.Nom +
                        ").");
                    return;
                }
            }
            var go = Poser(parent, chemin, position.x, position.y,
                hauteur, yaw, false);
            if (go == null) return;
            go.name = "Roche défilé " + seuil + " — " + go.name;
            if (_carte.Feu) Teinter(go, _carte.TeinteRoche);
            // Collision réelle : MeshCollider prefab conservé ;
            // sinon BoxCollider dimensionné sur les axes locaux
            // du yaw (leçon v11).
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
                    b.size.y / Mathf.Max(0.01f, Mathf.Abs(echelle.y)),
                    lz / Mathf.Max(0.01f, Mathf.Abs(echelle.z)));
                EnregistrerModifications(go);
            }
        }

        // ------------------------------------------------ ambiance
        // Feu : flammes réelles existantes sur le brasero/forge
        // du village et vapeur bornée en bordure de chemin
        // (fournaise/champs), jamais un effet de sort. Pierre :
        // bougies aux haltes. Matériau braise existant sur deux
        // rochers repères près de la gate (feu) quand présent.
        static void AmbianceFeuPierreLotC(Transform parent)
        {
            var groupe = Groupe(parent,
                "Ambiance Lot C (flammes/vapeur/bougies bornées)");
            if (_carte.Feu)
            {
                // Flamme sur le point brasero/forge du village.
                Vector2 point = _zone.BatimentSecond;
                foreach (var a in _zone.Ancrages)
                    if (a.Nom == "poi_brasero")
                        point = new Vector2(a.Position.x,
                            a.Position.z);
                var flamme = PoserPetit(groupe, TinyFlames,
                    point.x, point.y, 0f, 0f);
                if (flamme != null)
                {
                    var pf = flamme.transform.position;
                    pf.y = Sol(point.x, point.y) + 1.25f;
                    flamme.transform.position = pf;
                    BornerVfx(flamme, 80);
                }
                // Vapeur en bordure, hors chemin et hors packs.
                var rng = new System.Random(_carte.Graine + 31);
                int vapeurs = 0, essais = 0;
                float lx = _zone.Largeur / 2f - 10f;
                float lz = _zone.Profondeur / 2f - 8f;
                while (vapeurs < 3 && essais++ < 200)
                {
                    float x = -lx + (float)rng.NextDouble() * 2f * lx;
                    float z = -lz + (float)rng.NextDouble() * 2f * lz;
                    if (ExcluLotC(x, z)) continue;
                    vapeurs++;
                    var vapeur = PoserPetit(groupe, Steam +
                        (vapeurs % 2 == 0 ? "RisingSteam.prefab"
                                           : "PressurisedSteam.prefab"),
                        x, z, 0f, 0f);
                    if (vapeur != null) BornerVfx(vapeur, 140);
                }
                // Rochers braise repères près de la gate brume
                // (Terres de braise seulement, GateKind non vide).
                if (_zone.GateKind != "")
                {
                    var matBraise = UnityEditor.AssetDatabase
                        .LoadAssetAtPath<Material>(MatBraise);
                    for (int i = 0; i < 2; i++)
                    {
                        var roche = PoserPetit(groupe,
                            Rocks + "Aubelia_Sharp_Rock_" +
                            (2 + i * 4) + ".prefab",
                            _zone.GatePos.x - 6f + i * 3f,
                            _zone.GatePos.y + (i == 0 ? -6f : 6f),
                            2.6f + i * 0.5f, i * 70f);
                        if (roche != null && matBraise != null)
                            foreach (var r in roche
                                         .GetComponentsInChildren<
                                             Renderer>(true))
                            {
                                var mats = r.sharedMaterials;
                                for (int m = 0; m < mats.Length; m++)
                                    mats[m] = matBraise;
                                r.sharedMaterials = mats;
                                EnregistrerInstance(r);
                            }
                    }
                }
            }
            else
            {
                // Pierre : bougies à la forge et à l'auberge,
                // en bordure de cour.
                Vector2 forge = _zone.BatimentForge;
                Vector2 auberge = _zone.Landmark;
                var b1 = PoserPetit(groupe, Candles,
                    forge.x - 4f, forge.y - 4f, 0f, 0f);
                if (b1 != null) BornerVfx(b1, 60);
                var b2 = PoserPetit(groupe, Candles,
                    auberge.x + 4f, auberge.y - 4f, 0f, 0f);
                if (b2 != null) BornerVfx(b2, 60);
            }
        }
    }
}
