// Aubelia Online — Blueprint lot B, volet décor (2026-12-17) :
// horizon, densité en bordures, cours de village, micro-scènes,
// récoltes visibles, parvis et défilés rocheux des portails,
// flancs de gate. Même classe partial que BlueprintLotB.cs.
// Assets existants seulement, noms prouvés par le catalogue
// Docs/store-integration-20261216-soir/integration-batch :
// Sharp_Moss_Rock 1-11 et Sharp_Rock 1-11 volumétriques
// (ex. _5 : 3,3x12,7x3,2 m), Flat_Moss_Rock/Flat_Rock dalles
// plates au sol seulement (0,1 m d'épaisseur, jamais paroi),
// Mountain_L_01..20_LOD horizon, EA03 arbres 01b/02b/02c/05a/
// 06b (03b/03c écartés : 12-22k tris), buissons 01a/02a/03c/04a,
// SweetFlag 01a/01d/02c roseaux, Grass_02a (32 tris, les autres
// herbes font 2,4k tris), AnimalSkin, Tool_Pick, clôtures,
// tonneaux/caisses/sacs/bannières/bancs du village existant.
// Aucun effet de sort en décor : seules les bougies Candles
// bornées des micro-scènes (ambiance, comme Z1).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T4;

namespace Aubelia.Blueprint.Editor
{
    public static partial class BlueprintLotB
    {
        // -----------------------------------------------------
        // Horizon : anneau de pics Mountain_L_LOD hors carte,
        // teinte du thème, sud bas et loin (caméra basse garde
        // son ciel), sans colliders, ombres coupées.
        // -----------------------------------------------------
        static void HorizonLotB(Transform parent)
        {
            var groupe = Groupe(parent, "Horizon lot B (sans colliders)");
            float rx = _zone.Largeur * 0.5f + 62f;
            float rz = _zone.Profondeur * 0.5f + 58f;
            for (int i = 0; i < 10; i++)
            {
                float angle = i * Mathf.PI * 2f / 10f + 0.31f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                bool sud = sin < -0.45f;
                float recul = sud ? 1.35f : 1f;
                float x = cos * rx * recul;
                float z = sin * rz * recul;
                float hauteur = sud ? 26f : 52f + (i % 3) * 8f;
                var go = Poser(groupe, Rocks +
                    "Aubelia_Mountain_L_" +
                    ((i * 2 + _carte.Graine) % 20 + 1)
                        .ToString("00") + "_LOD.prefab",
                    x, z, hauteur,
                    Mathf.Atan2(-x, -z) * Mathf.Rad2Deg, true);
                if (go == null) continue;
                foreach (var c in go.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(c);
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                    r.shadowCastingMode = ShadowCastingMode.Off;
                Teinter(go, _carte.TeinteHorizon);
            }
        }

        // -----------------------------------------------------
        // Densité en bordures : échantillonnage déterministe
        // (graine par carte) rejeté par ExcluLotB — place,
        // chemins, clairières de packs, seuils, récoltes et
        // barrières toujours dégagés. Composition par thème :
        // forêt = arbres/buissons, marais = roseaux, voile =
        // rochers. Jamais de semis dans l'espace de marche.
        // -----------------------------------------------------
        static readonly string[] ArbresLotB =
        {
            "Aubelia_EA03_Nature_Tree_01b_PRE.prefab",
            "Aubelia_EA03_Nature_Tree_02b_PRE.prefab",
            "Aubelia_EA03_Nature_Tree_02c_PRE.prefab",
            "Aubelia_EA03_Nature_Tree_05a_PRE.prefab",
            "Aubelia_EA03_Nature_Tree_06b_PRE.prefab",
        };
        static readonly string[] BuissonsLotB =
        {
            "Aubelia_EA03_Nature_Bush_01a_PRE.prefab",
            "Aubelia_EA03_Nature_Bush_02a_PRE.prefab",
            "Aubelia_EA03_Nature_Bush_03c_PRE.prefab",
            "Aubelia_EA03_Nature_Bush_04a_PRE.prefab",
        };
        static readonly string[] RoseauxLotB =
        {
            "Aubelia_EA03_Nature_SweetFlag_01a_PRE.prefab",
            "Aubelia_EA03_Nature_SweetFlag_01d_PRE.prefab",
            "Aubelia_EA03_Nature_SweetFlag_02c_PRE.prefab",
        };

        static void DensiteLotB(Transform parent)
        {
            var groupe = Groupe(parent, "Densité bordures lot B");
            var rng = new System.Random(_carte.Graine);
            int poses = 0, essais = 0;
            while (poses < _carte.Densite && essais++ < 900)
            {
                float x = (float)(rng.NextDouble() - 0.5) *
                          (_zone.Largeur - 8f);
                float z = (float)(rng.NextDouble() - 0.5) *
                          (_zone.Profondeur - 8f);
                if (ExcluLotB(new Vector2(x, z))) continue;
                float tirage = (float)rng.NextDouble();
                float yaw = (float)rng.NextDouble() * 360f;
                GameObject go = null;
                // Seuils cumulés par thème (arbre, buisson,
                // roseau, rocher, sol plat, herbe).
                float[] seuils = _carte.Theme == ThemeLotB.Foret
                    ? new[] { 0.34f, 0.60f, 0.68f, 0.86f, 0.95f }
                    : _carte.Theme == ThemeLotB.Marais
                    ? new[] { 0.16f, 0.36f, 0.70f, 0.86f, 0.96f }
                    : new[] { 0.22f, 0.44f, 0.56f, 0.86f, 0.96f };
                if (tirage < seuils[0])
                    go = Poser(groupe, Repli +
                        ArbresLotB[rng.Next(ArbresLotB.Length)],
                        x, z, 7.5f + (float)rng.NextDouble() * 3.5f,
                        yaw, false);
                else if (tirage < seuils[1])
                    go = PoserPetit(groupe, Repli +
                        BuissonsLotB[rng.Next(BuissonsLotB.Length)],
                        x, z, 1.2f + (float)rng.NextDouble() * 0.7f,
                        yaw);
                else if (tirage < seuils[2])
                    go = PoserPetit(groupe, Repli +
                        RoseauxLotB[rng.Next(RoseauxLotB.Length)],
                        x, z, 1.4f + (float)rng.NextDouble() * 0.7f,
                        yaw);
                else if (tirage < seuils[3])
                    go = PoserPetit(groupe, Rocks + "Aubelia_" +
                        _carte.RocheDefile + "_" +
                        (1 + rng.Next(11)) + ".prefab",
                        x, z, 2.2f + (float)rng.NextDouble() * 1.6f,
                        yaw);
                else if (tirage < seuils[4])
                    // Flat_* à plat au sol (sa vraie nature),
                    // jamais une paroi verticale.
                    go = PoserPetit(groupe, Rocks + "Aubelia_" +
                        _carte.SolDefile + "_" +
                        (1 + rng.Next(12)) + ".prefab",
                        x, z, 0.35f, yaw);
                else
                    go = PoserPetit(groupe, Repli +
                        "Aubelia_EA03_Plant_Grass_02a_PRE.prefab",
                        x, z, 0.55f, yaw);
                if (go != null) poses++;
            }
            if (poses < _carte.Densite)
                Debug.LogWarning("[Blueprint lot B] Densité " +
                    _carte.Scene + " : " + poses + "/" +
                    _carte.Densite + " posée(s) après " + essais +
                    " essais (exclusions place/chemins/packs).");
        }

        // -----------------------------------------------------
        // Cours de village : props en bordure de place
        // seulement, centre de marche entièrement dégagé,
        // postes PNJ et chemins respectés.
        // -----------------------------------------------------
        static void CoursVillageLotB(Transform parent)
        {
            var groupe = Groupe(parent, "Cours village lot B");
            var c = _zone.PlazaCentre;
            float hx = _zone.PlazaTaille.x * 0.5f - 2.5f;
            float hz = _zone.PlazaTaille.y * 0.5f - 2.5f;
            // x, z relatifs au centre de place, indice de prop.
            var spots = new[]
            {
                new Vector3(-hx, -hz, 0), new Vector3(hx, -hz, 1),
                new Vector3(-hx, hz, 2), new Vector3(hx, hz, 3),
                new Vector3(-hx, 0f, 4), new Vector3(hx, 0f, 5),
                new Vector3(0f, -hz, 6), new Vector3(0f, hz, 7),
            };
            string[] props =
            {
                Village + "Aubelia_Wooden_Barrel_URP.prefab",
                Fantasy + "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                Fantasy + "CC0_QuaterniusFantasyProps_Bench.prefab",
                Fantasy + "CC0_QuaterniusFantasyProps_Banner_1.prefab",
                Village + "Aubelia_Wooden_Cart_URP.prefab",
                Village + "Aubelia_Stump_A_URP.prefab",
                Fantasy + "CC0_QuaterniusFantasyProps_Cauldron.prefab",
                Fantasy + "CC0_QuaterniusFantasyProps_Bag.prefab",
            };
            float[] hauteurs = { 1f, 0.9f, 0.8f, 2.6f, 1.5f, 0.7f, 0.9f, 0.7f };
            for (int i = 0; i < spots.Length; i++)
            {
                var p = new Vector2(c.x + spots[i].x, c.y + spots[i].y);
                if (DistanceChemins(p) < 4f) continue;
                bool presPnj = false;
                foreach (var a in _zone.Ancrages)
                    if (a.Type == TypeAncrage.Pnj &&
                        Vector2.Distance(p, new Vector2(
                            a.Position.x, a.Position.z)) < 4f)
                        presPnj = true;
                if (presPnj) continue;
                PoserPetit(groupe, props[i], p.x, p.y,
                    hauteurs[i], i * 47f);
            }
        }

        // -----------------------------------------------------
        // Micro-scènes (règle 45 m) : haltes logiques en
        // bordure de chemin, décalées perpendiculairement de
        // 10 m, validées par ExcluLotB, 5-6 props chacune.
        // -----------------------------------------------------
        static void MicroScenesLotB(Transform parent)
        {
            var groupe = Groupe(parent, "Micro-scènes lot B (règle 45 m)");
            if (_zone.Chemins == null || _zone.Chemins.Length == 0)
                return;
            var chemin = _zone.Chemins[0];
            int posees = 0;
            for (int s = 0; s < 3 && chemin.Length > 2; s++)
            {
                float fraction = 0.22f + s * 0.28f;
                int idx = Mathf.Clamp(
                    Mathf.RoundToInt(fraction * (chemin.Length - 1)),
                    1, chemin.Length - 2);
                var a = chemin[idx];
                var dir = (chemin[idx + 1] - chemin[idx - 1]);
                if (dir.sqrMagnitude < 0.01f) continue;
                dir.Normalize();
                var perp = new Vector2(-dir.y, dir.x);
                Vector2 centre = a;
                bool trouve = false;
                foreach (float signe in new[] { 1f, -1f })
                {
                    var candidat = a + perp * (signe * 10f);
                    if (!ExcluLotB(candidat))
                    {
                        centre = candidat;
                        trouve = true;
                        break;
                    }
                }
                if (!trouve) continue;
                posees++;
                float yaw = s * 63f;
                if (s == 0)
                {
                    var bougies = PoserPetit(groupe, Candles,
                        centre.x, centre.y, 0f, 0f);
                    if (bougies != null) BornerVfx(bougies, 60);
                    PoserPetit(groupe, Fantasy +
                        "CC0_QuaterniusFantasyProps_Cauldron.prefab",
                        centre.x + 1.4f, centre.y + 0.8f, 0.9f, 0f);
                    PoserPetit(groupe, Fantasy +
                        "CC0_QuaterniusFantasyProps_Bench.prefab",
                        centre.x - 1.6f, centre.y - 0.6f, 0.8f,
                        yaw + 140f);
                    PoserPetit(groupe, Village +
                        "Aubelia_Stump_A_URP.prefab",
                        centre.x + 0.8f, centre.y - 1.4f, 0.7f, 0f);
                    PoserPetit(groupe, Fantasy +
                        "CC0_QuaterniusFantasyProps_Bag.prefab",
                        centre.x - 1.2f, centre.y + 1.2f, 0.7f, 25f);
                }
                else if (s == 1)
                {
                    PoserPetit(groupe, Village +
                        "Aubelia_Wooden_Cart_URP.prefab",
                        centre.x, centre.y, 1.5f, yaw + 75f);
                    PoserPetit(groupe, Village +
                        "Aubelia_Wooden_Barrel_URP.prefab",
                        centre.x + 2.4f, centre.y - 1f, 1f, 0f);
                    PoserPetit(groupe, Fantasy +
                        "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                        centre.x - 2f, centre.y - 1.4f, 0.9f, 20f);
                    PoserPetit(groupe, Repli +
                        "Aubelia_EA03_Prop_Container_Chest_02a_PRE.prefab",
                        centre.x + 1.6f, centre.y + 1.8f, 0.9f, -30f);
                    PoserPetit(groupe, Village +
                        "Aubelia_Spear_URP.prefab",
                        centre.x + 3.4f, centre.y + 0.6f, 2.2f, 10f);
                }
                else
                {
                    PoserPetit(groupe, Repli +
                        "Aubelia_EA03_Prop_House_Stove_01b_PRE.prefab",
                        centre.x, centre.y, 1.1f, yaw - 30f);
                    PoserPetit(groupe, Repli +
                        "Aubelia_EA03_Prop_Container_Crate_01a_PRE.prefab",
                        centre.x - 1.8f, centre.y + 0.8f, 0.9f, 10f);
                    PoserPetit(groupe, Village +
                        "Aubelia_Wooden_Bucket_URP.prefab",
                        centre.x + 1.4f, centre.y - 0.8f, 0.55f, 0f);
                    PoserPetit(groupe, Village +
                        "Aubelia_Stump_A_URP.prefab",
                        centre.x + 0.6f, centre.y + 1.6f, 0.7f, 0f);
                    PoserPetit(groupe, Repli +
                        "Aubelia_EA03_Prop_Container_Barrel_01d_PRE.prefab",
                        centre.x - 1f, centre.y - 1.6f, 1f, 0f);
                }
            }
            if (posees < 3)
                Debug.Log("[Blueprint lot B] Micro-scènes " +
                    _carte.Scene + " : " + posees +
                    "/3 posée(s) (emplacements exclus par " +
                    "place/chemins/packs, pas forcés).");
        }

        // -----------------------------------------------------
        // Récoltes visibles : chaque ancrage poi_recolte_* de
        // la donnée reçoit son visuel reconnaissable, décalé
        // de 2,6 m hors du chemin quand l'ancrage est dessus
        // (portée E 3,6 m gardée, chemin libre). IDs et flags
        // de récolte intacts, aucun effet de sort.
        // -----------------------------------------------------
        static void RecoltesVisiblesLotB(Transform parent)
        {
            var groupe = Groupe(parent,
                "Récoltes visibles lot B (minerai/cuir/cristal)");
            foreach (var a in _zone.Ancrages)
            {
                if (!a.Nom.StartsWith("poi_recolte_")) continue;
                var centre = new Vector2(a.Position.x, a.Position.z);
                if (DistanceChemins(centre) < 3.5f)
                {
                    var proche = PointCheminProche(centre,
                        out var dirSeg);
                    var perp = new Vector2(-dirSeg.y, dirSeg.x);
                    float cote = Vector2.Dot(centre - proche, perp);
                    if (Mathf.Abs(cote) < 0.5f)
                        cote = Vector2.Dot(
                            centre - _zone.PlazaCentre, perp);
                    var decale = proche +
                        perp * (cote >= 0f ? 2.6f : -2.6f);
                    if (DansCarte(decale, 3f) &&
                        !DansPlace(decale, 0f))
                        centre = decale;
                }
                float x = centre.x, z = centre.y;
                if (a.Nom.Contains("minerai"))
                {
                    var filon = PoserPetit(groupe,
                        Rocks + "Aubelia_Sharp_Rock_6.prefab",
                        x, z, 1.55f, 25f);
                    if (filon != null)
                    {
                        filon.name = "Gisement minerai visible (" +
                                     a.Nom + ")";
                        Teinter(filon, new Color(0.36f, 0.42f, 0.54f));
                    }
                    var sat = PoserPetit(groupe,
                        Rocks + "Aubelia_Sharp_Rock_3.prefab",
                        x - 1.4f, z - 0.9f, 0.8f, 140f);
                    if (sat != null)
                        Teinter(sat, new Color(0.42f, 0.48f, 0.60f));
                    PoserPetit(groupe,
                        Rocks + "Aubelia_Flat_Rock_4.prefab",
                        x - 0.2f, z + 1.6f, 0.45f, 70f);
                    PoserPetit(groupe, Repli +
                        "Aubelia_EA03_Prop_Tool_Pick_01a_PRE.prefab",
                        x + 1.2f, z + 0.9f, 0.14f, 40f);
                    PoserPetit(groupe, Fantasy +
                        "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                        x - 2.4f, z + 1.7f, 0.9f, 15f);
                    PoserPetit(groupe, Village +
                        "Aubelia_Wooden_Bucket_URP.prefab",
                        x + 2f, z - 1.6f, 0.55f, 0f);
                }
                else if (a.Nom.Contains("cuir"))
                {
                    var rack = PoserPetit(groupe, Repli +
                        "Aubelia_EA03_Fence_Plank_02a_PRE.prefab",
                        x, z, 1.15f, 0f);
                    if (rack != null)
                        rack.name = "Rack cuir visible (" + a.Nom + ")";
                    PoserPetit(groupe, Repli +
                        "Aubelia_EA03_Fence_Plank_02c_PRE.prefab",
                        x, z - 0.9f, 1.15f, 0f);
                    // Peau posée à plat devant le rack (sa
                    // vraie pose, 0,1 m d'épaisseur native).
                    PoserPetit(groupe, Repli +
                        "Aubelia_EA03_Prop_Town_AnimalSkin_01b_PRE.prefab",
                        x + 0.4f, z + 1.3f, 0.12f, 20f);
                    var sac = PoserPetit(groupe, Fantasy +
                        "CC0_QuaterniusFantasyProps_Bag.prefab",
                        x, z + 0.9f, 0.75f, -15f);
                    if (sac != null)
                        Teinter(sac, new Color(0.62f, 0.45f, 0.30f));
                    PoserPetit(groupe, Village +
                        "Aubelia_Spear_URP.prefab",
                        x + 1.8f, z + 0.6f, 2.2f, 10f);
                    PoserPetit(groupe, Village +
                        "Aubelia_Stump_A_URP.prefab",
                        x - 1.6f, z + 1.2f, 0.7f, 0f);
                    PoserPetit(groupe, Village +
                        "Aubelia_Wooden_Barrel_URP.prefab",
                        x + 2.1f, z - 1.2f, 1f, 0f);
                }
                else if (a.Nom.Contains("cristal"))
                {
                    var cristal = PoserPetit(groupe,
                        Rocks + "Aubelia_Sharp_Rock_7.prefab",
                        x, z, 1.7f, -20f);
                    if (cristal != null)
                    {
                        cristal.name = "Cristal visible (" +
                                       a.Nom + ")";
                        Teinter(cristal, _carte.TeinteCristal);
                    }
                    var eclat = PoserPetit(groupe,
                        Rocks + "Aubelia_Sharp_Rock_10.prefab",
                        x - 1.2f, z - 0.8f, 0.95f, 110f);
                    if (eclat != null)
                        Teinter(eclat, _carte.TeinteCristal);
                    var eclat2 = PoserPetit(groupe,
                        Rocks + "Aubelia_Sharp_Rock_9.prefab",
                        x + 1.3f, z + 0.8f, 0.75f, -80f);
                    if (eclat2 != null)
                        Teinter(eclat2, _carte.TeinteCristal);
                    PoserPetit(groupe, Rocks + "Aubelia_" +
                        _carte.SolDefile + "_9.prefab",
                        x + 0.1f, z + 1.5f, 0.4f, 30f);
                    PoserPetit(groupe, Repli +
                        RoseauxLotB[0],
                        x - 2f, z + 1.1f, 1.15f, 20f);
                    PoserPetit(groupe, Fantasy +
                        "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                        x + 2.3f, z - 1.3f, 0.9f, -20f);
                }
            }
        }

        // -----------------------------------------------------
        // Défilés rocheux : direction de sortie lue sur les
        // chemins de la donnée (segment le plus proche orienté
        // loin de la place, ou de l'approche vers le portail
        // quand il est hors chemin). Parois = pics Sharp_*
        // volumétriques chevauchés, aucune teinte (leçon Z1
        // v9 « blocs bleus »), Flat_* seulement à plat au pied,
        // centre de marche libre, collision réelle sur parois.
        // -----------------------------------------------------
        static Vector2 DirectionSortie(Vector2 portail)
        {
            // Sortie = vers l'extérieur de la carte (tous les
            // portails du lot sont près d'un bord), redressée
            // vers l'axe du chemin d'approche quand il passe au
            // seuil. L'axe seul trompait : au retour Forêt
            // profonde (0,-48) le segment part vers le nord-
            // ouest dans la carte, la sortie est plein sud.
            var exterieur = new Vector2(
                portail.x / Mathf.Max(1f, _zone.Largeur * 0.5f),
                portail.y / Mathf.Max(1f, _zone.Profondeur * 0.5f));
            if (exterieur.sqrMagnitude < 0.01f)
                exterieur = portail - _zone.PlazaCentre;
            exterieur.Normalize();
            var proche = PointCheminProche(portail, out var dirSeg);
            if (Vector2.Distance(portail, proche) <= 3f)
            {
                if (Vector2.Dot(dirSeg, exterieur) < 0f)
                    dirSeg = -dirSeg;
                return (exterieur + dirSeg * 0.5f).normalized;
            }
            return exterieur;
        }

        static int DesactiverAnciensPortailsLotB()
        {
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!t.gameObject.activeSelf) continue;
                if (SousDave(t)) continue;
                if (!t.name.StartsWith("Portail portail_") ||
                    !t.name.Contains("(piliers pierre + linteau)"))
                    continue;
                t.gameObject.SetActive(false);
                EnregistrerInstance(t.gameObject);
                n++;
            }
            return n;
        }

        static void DefilesPortailsLotB(Transform parent)
        {
            var groupe = Groupe(parent,
                "Passages rocheux portails lot B (chemin continue)");
            string[] roches =
            {
                Rocks + "Aubelia_" + _carte.RocheDefile + "_5.prefab",
                Rocks + "Aubelia_" + _carte.RocheDefile + "_6.prefab",
                Rocks + "Aubelia_" + _carte.RocheDefile + "_8.prefab",
                Rocks + "Aubelia_" + _carte.RocheDefile + "_11.prefab",
            };
            string[] epaules =
            {
                Rocks + "Aubelia_" + _carte.RocheDefile + "_11.prefab",
                Rocks + "Aubelia_" + _carte.RocheDefile + "_5.prefab",
                Rocks + "Aubelia_" + _carte.RocheDefile + "_6.prefab",
                Rocks + "Aubelia_" + _carte.RocheDefile + "_8.prefab",
            };
            int s = 0;
            foreach (var a in _zone.Ancrages)
            {
                if (a.Type != TypeAncrage.Portail) continue;
                var centre = new Vector2(a.Position.x, a.Position.z);
                var sortie = DirectionSortie(centre);
                var cote = new Vector2(-sortie.y, sortie.x);
                string nom = a.Nom + " -> " + a.ZoneCible;
                var defile = Groupe(groupe, "Défilé rocheux — " + nom);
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
                        PoserRocheDefileLotB(defile,
                            roches[(compteur + s) % roches.Length],
                            p, hauteur, yaw + signe * (12f + i * 7f),
                            nom);
                        compteur++;
                        var pe = centre +
                            sortie * (stations[i] + 1.6f) +
                            cote * (signe * 8.6f);
                        PoserRocheDefileLotB(defile,
                            epaules[(compteur + s) % epaules.Length],
                            pe, hauteur * 0.68f,
                            yaw + signe * (58f + i * 11f), nom);
                        compteur++;
                        var pc = centre +
                            sortie * (stations[i] - 0.8f) +
                            cote * (signe * 5.1f);
                        var sol = Poser(defile, Rocks + "Aubelia_" +
                            _carte.SolDefile + "_" +
                            (3 + (compteur % 8)) + ".prefab",
                            pc.x, pc.y, 0.35f, yaw + signe * 30f,
                            false);
                        if (sol != null)
                        {
                            sol.name = "Sol défilé " + nom + " — " +
                                       sol.name;
                            OmbresOff(sol);
                        }
                    }
                float[] stationsOuter = { -5.5f, 5.5f };
                for (int i = 0; i < stationsOuter.Length; i++)
                    foreach (float signe in new[] { -1f, 1f })
                    {
                        var p = centre + sortie * stationsOuter[i] +
                                cote * (signe * 10.4f);
                        PoserRocheDefileLotB(defile,
                            roches[(compteur + s + 2) % roches.Length],
                            p, 6.4f + i * 1.1f, yaw - signe * 18f,
                            nom);
                        compteur++;
                    }
                foreach (float signe in new[] { -1f, 1f })
                {
                    var p = centre + sortie * 11.5f +
                            cote * (signe * 6.1f);
                    PoserRocheDefileLotB(defile,
                        roches[(compteur + s + 1) % roches.Length],
                        p, 8f, yaw + signe * 24f, nom);
                    compteur++;
                }
                s++;
            }
        }

        static void PoserRocheDefileLotB(Transform parent,
            string chemin, Vector2 position, float hauteur,
            float yaw, string seuil)
        {
            var go = Poser(parent, chemin, position.x, position.y,
                           hauteur, yaw, false);
            if (go == null) return;
            go.name = "Roche défilé " + seuil + " — " + go.name;
            // Collision réelle : MeshCollider prefab conservé ;
            // un collider enfant trigger/minuscule ne compte
            // pas ; BoxCollider ajouté dimensionné sur les axes
            // locaux du yaw (leçon Z1 v11).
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
                col.center = go.transform.InverseTransformPoint(b.center);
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

        // Parvis : halte logique avant l'entrée du défilé
        // (station -12 m, hors parois), centre de marche libre.
        static void ParvisPortailsLotB(Transform parent)
        {
            var groupe = Groupe(parent, "Parvis portails lot B");
            int s = 0;
            foreach (var a in _zone.Ancrages)
            {
                if (a.Type != TypeAncrage.Portail) continue;
                var centre = new Vector2(a.Position.x, a.Position.z);
                var sortie = DirectionSortie(centre);
                var cote = new Vector2(-sortie.y, sortie.x);
                var baseParvis = centre - sortie * 12f;
                float yaw = Mathf.Atan2(sortie.x, sortie.y) *
                            Mathf.Rad2Deg;
                var p1 = baseParvis + cote * 5.2f;
                var p2 = baseParvis - cote * 5.2f;
                var p3 = baseParvis + cote * 6.4f - sortie * 1.6f;
                var p4 = baseParvis - cote * 6.4f - sortie * 1.6f;
                PoserPetit(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Banner_1.prefab",
                    p1.x, p1.y, 2.6f, yaw + 180f);
                PoserPetit(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Bench.prefab",
                    p2.x, p2.y, 0.8f, yaw + 90f);
                PoserPetit(groupe, Village +
                    "Aubelia_Wooden_Barrel_URP.prefab",
                    p3.x, p3.y, 1f, s * 40f);
                PoserPetit(groupe, Fantasy +
                    "CC0_QuaterniusFantasyProps_Crate_Wooden.prefab",
                    p4.x, p4.y, 0.9f, s * 25f);
                PoserPetit(groupe, Village +
                    "Aubelia_Spear_URP.prefab",
                    p1.x - cote.x * 1.2f, p1.y - cote.y * 1.2f,
                    2.2f, yaw + 10f);
                PoserPetit(groupe, Repli + RoseauxLotB[s % 3],
                    p2.x + cote.x * 1.4f, p2.y + cote.y * 1.4f,
                    1.3f, s * 61f);
                s++;
            }
        }

        // Flancs de gate élémentaire : masses/buissons en
        // bordure du passage, obstacle et flag intacts, centre
        // toujours libre. Rien si la carte n'a pas de gate.
        static void FlancsGateLotB(Transform parent)
        {
            if (string.IsNullOrEmpty(_zone.GateKind)) return;
            var groupe = Groupe(parent,
                "Flancs gate " + _zone.GateKind + " lot B");
            var centre = _zone.GatePos;
            var sortie = DirectionSortie(centre);
            var cote = new Vector2(-sortie.y, sortie.x);
            float yaw = Mathf.Atan2(sortie.x, sortie.y) *
                        Mathf.Rad2Deg;
            foreach (float signe in new[] { -1f, 1f })
            {
                var p = centre + cote * (signe * 6.8f) -
                        sortie * 2f;
                PoserRocheDefileLotB(groupe, Rocks + "Aubelia_" +
                    _carte.RocheDefile + "_" +
                    (signe > 0f ? "6" : "8") + ".prefab",
                    p, 5.2f, yaw + signe * 20f,
                    "gate " + _zone.GateKind);
                var pb = centre + cote * (signe * 5.4f) +
                         sortie * 2.5f;
                PoserPetit(groupe, Repli +
                    BuissonsLotB[signe > 0f ? 0 : 2],
                    pb.x, pb.y, 1.5f, yaw + signe * 45f);
            }
        }

        // Trigger invisible large dans l'axe du défilé sur
        // chaque ancrage portail de scène : marcher dedans
        // téléporte, jamais de refus silencieux (gate lue sur
        // l'ancrage, destination/spawn inchangés).
        static int ArmerTriggersPortailsLotB()
        {
            int n = 0;
            foreach (var a in AncragesScene())
            {
                if (a.Type != TypeAncrage.Portail) continue;
                if (SousDave(a.transform)) continue;
                a.gameObject.SetActive(true);
                a.enabled = true;
                var col = a.GetComponent<BoxCollider>();
                if (col == null)
                    col = a.gameObject.AddComponent<BoxCollider>();
                col.enabled = true;
                col.isTrigger = true;
                col.size = new Vector3(7.5f, 4f, 7f);
                col.center = Vector3.up * 2f;
                var transition = a.GetComponent<TransitionZoneT4>();
                if (transition == null)
                    transition = a.gameObject
                        .AddComponent<TransitionZoneT4>();
                transition.enabled = true;
                transition.zoneSource = a.ZoneId;
                transition.zoneCible = a.ZoneCible;
                transition.spawnCible = a.SpawnCible;
                transition.gate = a.Gate ?? "";
                EnregistrerModifications(a.gameObject);
                n++;
            }
            return n;
        }
    }
}
