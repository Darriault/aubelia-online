// Aubelia Online — Blueprint lot A, défilés rocheux (2026-12-17).
// Même langage que le pilote Z1 v8/v9 : chaque vrai changement de
// scène devient un passage taillé dans la roche où le chemin
// continue, sans rond au sol et sans arche piliers/linteau.
// Parois = grappes de pics volumétriques Sharp_Rock existants
// (section 1), chevauchés à angles variés, SANS teinte (la teinte
// uniforme écrasait la texture en aplat, défaut v8), centre de
// marche ~8 m toujours libre, colliders réels sur les parois.
// Ville <-> Abords (même scène contiguë) : AUCUN défilé, AUCUN
// rond, chemin continu — seule la sortie forêt des Abords, vrai
// changement de scène, reçoit un défilé.
// Les triggers d'ancrage existants ne sont ni déplacés ni
// renommés : marcher dans le défilé déclenche la transition
// existante (gate comprise). Aucun flag touché.
using UnityEngine;

namespace Aubelia.Blueprint.Editor
{
    public static partial class BlueprintLotA
    {
        sealed class Seuil
        {
            public string Ancrage;   // nom PointAncrageMonde
            public string Nom;       // libellé lisible
            public float X, Z;       // repli DonneesAncrages*
            public float SortieX, SortieZ; // direction de sortie
            public bool Reduit;      // crypte/grotte/mines scellée
        }

        static Seuil[] SeuilsDeLaCarte()
        {
            switch (_carte.Id)
            {
                case "t1": return new[]
                {
                    // Abords sud -> forêt. Ville/Abords : rien.
                    new Seuil { Ancrage = "portail_foret",
                        Nom = "Forêt (sortie sud des Abords)",
                        X = 2f, Z = -146f,
                        SortieX = 0f, SortieZ = -1f },
                };
                case "foret": return new[]
                {
                    new Seuil { Ancrage = "portail_abords",
                        Nom = "Retour Abords",
                        X = -62f, Z = 0f,
                        SortieX = -1f, SortieZ = 0f },
                    new Seuil { Ancrage = "portail_falaises",
                        Nom = "Montée des Falaises",
                        X = 62f, Z = 12f,
                        SortieX = 1f, SortieZ = 0f },
                    // Bouche de la grotte derrière la cascade :
                    // encadrement rocheux réduit, la porte de
                    // pierre existante reste le seuil lisible.
                    new Seuil { Ancrage = "portail_crypte",
                        Nom = "Grotte de la Crypte (clé de brume)",
                        X = 47f, Z = 36f,
                        SortieX = 0f, SortieZ = 1f, Reduit = true },
                    new Seuil { Ancrage = "portail_ville_raccourci",
                        Nom = "Raccourci secret vers la ville",
                        X = -54f, Z = -38f,
                        SortieX = -0.707f, SortieZ = -0.707f },
                    new Seuil { Ancrage = "portail_elementaire",
                        Nom = "Route du Val de Givre (glace)",
                        X = 60f, Z = -34f,
                        SortieX = 1f, SortieZ = 0f },
                };
                case "falaises": return new[]
                {
                    new Seuil { Ancrage = "portail_foret",
                        Nom = "Redescente vers la forêt",
                        X = -62f, Z = 0f,
                        SortieX = -1f, SortieZ = 0f },
                };
                case "crypte": return new[]
                {
                    // Intérieur : défilé pierre réduit sous le
                    // linteau d'entrée sud existant (murs 5 m).
                    new Seuil { Ancrage = "portail_foret",
                        Nom = "Remontée derrière la chute",
                        X = 0f, Z = -30f,
                        SortieX = 0f, SortieZ = -1f, Reduit = true },
                    // Porte scellée des Mines (T3) : encadrement
                    // rocheux d'approche seulement, jamais
                    // d'ouverture inventée, trigger intact.
                    new Seuil { Ancrage = "portail_mines",
                        Nom = "Porte scellée des Mines (T3)",
                        X = 40f, Z = 28f,
                        SortieX = 0f, SortieZ = 1f, Reduit = true },
                };
                default: return new Seuil[0];
            }
        }

        // Anciens portails piliers/linteau des builders T1/T2 :
        // désactivés réversiblement (jamais détruits, jamais
        // Dave*), le défilé prend le relais visuel.
        static int DesactiverAnciensPortails()
        {
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!t.gameObject.activeSelf) continue;
                if (SousDave(t) || SousRacineLotA(t)) continue;
                if (!t.name.StartsWith("Portail ") ||
                    !t.name.Contains(
                        "(piliers pierre + linteau haut + lanternes)"))
                    continue;
                t.gameObject.SetActive(false);
                EnregistrerInstance(t.gameObject);
                Debug.Log("[Blueprint lot A] Ancien portail " +
                    "désactivé (réversible) : " + t.name);
                n++;
            }
            return n;
        }

        static void DefilesEtParvis(Transform parent)
        {
            var groupe = Groupe(parent,
                "Défilés rocheux (chemin continue, sans rond)");
            foreach (var seuil in SeuilsDeLaCarte())
                Defile(groupe, seuil);
        }

        // Pics volumétriques non-neige section 1, replis en
        // cascade si une variante numérotée manque sur le PC.
        static string[] RocheDefile(int variante)
        {
            string[] noms =
            {
                "Aubelia_Sharp_Rock_6.prefab",
                "Aubelia_Sharp_Rock_9.prefab",
                "Aubelia_Sharp_Rock_3.prefab",
            };
            var liste = new string[noms.Length];
            for (int i = 0; i < noms.Length; i++)
                liste[i] = Rocks + noms[(variante + i) % noms.Length];
            return liste;
        }

        static void Defile(Transform parent, Seuil seuil)
        {
            var centre = CentreSeuil(seuil.Ancrage, seuil.X, seuil.Z);
            var sortie = new Vector2(seuil.SortieX, seuil.SortieZ)
                .normalized;
            var cote = new Vector2(-sortie.y, sortie.x);
            var defile = Groupe(parent,
                "Défilé rocheux — " + seuil.Nom);
            float yaw = Mathf.Atan2(sortie.x, sortie.y) *
                        Mathf.Rad2Deg;
            int compteur = 0;

            // Parois internes : stations de l'approche à la
            // sortie, hauteur croissante. Latéral 7,2 m +
            // empreinte bornée 6,5 m = bord rocheux à ~4 m de
            // l'axe, chemin libre. Réduit (intérieur/grotte) :
            // latéral 6,4 m, hauteurs sous les murs de 5 m.
            float lateral = seuil.Reduit ? 6.4f : 7.2f;
            float[] stations = seuil.Reduit
                ? new[] { -6f, -2f, 2f, 6f }
                : new[] { -8f, -2.7f, 2.7f, 8f };
            for (int i = 0; i < stations.Length; i++)
                foreach (float signe in new[] { -1f, 1f })
                {
                    var p = centre + sortie * stations[i] +
                            cote * (signe * lateral);
                    float hauteur = seuil.Reduit
                        ? 2.6f + i * 0.45f +
                          (signe > 0f ? 0.25f : 0f)
                        : 4.4f + i * 0.65f +
                          (signe > 0f ? 0.35f : 0f);
                    PoserRocheDefile(defile,
                        RocheDefile(compteur), p, hauteur,
                        yaw + signe * (12f + i * 7f), seuil.Nom);
                    compteur++;
                    // Épaule chevauchée plus basse, angle franc :
                    // masse irrégulière, pas un mur.
                    var pe = centre +
                        sortie * (stations[i] + 1.6f) +
                        cote * (signe * (lateral + 1.4f));
                    PoserRocheDefile(defile,
                        RocheDefile(compteur + 1), pe,
                        hauteur * 0.68f,
                        yaw + signe * (58f + i * 11f), seuil.Nom);
                    compteur++;
                    // Pierre plate au pied de la paroi, bordure
                    // du chemin, jamais une paroi verticale.
                    var pc = centre +
                        sortie * (stations[i] - 0.8f) +
                        cote * (signe * (lateral - 2.1f));
                    var plate = Poser(defile, new[]
                        {
                            Rocks + "Aubelia_Flat_Rock_4.prefab",
                            Rocks + "Aubelia_Sharp_Rock_3.prefab",
                        },
                        pc.x, pc.y, 0.35f, yaw + signe * 30f);
                    if (plate != null)
                        plate.name = "Pierre plate défilé " +
                            seuil.Nom + " — " + plate.name;
                }

            if (!seuil.Reduit)
            {
                // Deuxième rang externe : le passage se lit
                // taillé dans le massif, trous fermés.
                foreach (float station in new[] { -5.5f, 5.5f })
                    foreach (float signe in new[] { -1f, 1f })
                    {
                        var p = centre + sortie * station +
                                cote * (signe * 10.4f);
                        PoserRocheDefile(defile,
                            RocheDefile(compteur + 2), p,
                            station < 0f ? 6.4f : 7.5f,
                            yaw - signe * 18f, seuil.Nom);
                        compteur++;
                    }
                // Épaules de sortie hautes, centre ouvert : on
                // voit le chemin entrer dans la roche.
                foreach (float signe in new[] { -1f, 1f })
                {
                    var p = centre + sortie * 11.5f +
                            cote * (signe * 6.1f);
                    PoserRocheDefile(defile,
                        RocheDefile(compteur + 1), p, 8f,
                        yaw + signe * 24f, seuil.Nom);
                    compteur++;
                }
            }
        }

        static void PoserRocheDefile(Transform parent,
            string[] chemins, Vector2 position, float hauteur,
            float yaw, string seuil)
        {
            var go = Poser(parent, chemins, position.x, position.y,
                hauteur, yaw);
            if (go == null) return;
            go.name = "Roche défilé " + seuil + " — " + go.name;
            // Aucune teinte (leçon v9). Collision réelle : un
            // MeshCollider prefab est conservé ; sinon BoxCollider
            // dimensionné sur les axes locaux du yaw (leçon v11).
            bool collisionReelle = false;
            foreach (var c in go
                         .GetComponentsInChildren<Collider>(true))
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
                    b.size.y /
                        Mathf.Max(0.01f, Mathf.Abs(echelle.y)),
                    lz / Mathf.Max(0.01f, Mathf.Abs(echelle.z)));
                EnregistrerModifications(go);
            }
        }
    }
}
