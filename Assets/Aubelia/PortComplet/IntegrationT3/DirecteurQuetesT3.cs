// Aubelia Online — T3 Intégration (2026-12-15, local seulement).
// Rend la chaîne Mines 20->35 jouable sur place (remise chez le donneur, Dave 2026-12-19) :
// donneurs posés à l'étage où leur quête commence (EtageMin des
// définitions T3, là où la précédente finit : Bram à l'entrée,
// contremaître/conservateur aux paliers, éclaireuse aux seuils de
// boss, marchand aux comptoirs 15/25/45, forgeron des Mines aux
// paliers sûrs, mineur blessé au 5, cartographe au 15), comptoirs
// et forge de campagne en interactables E, braseros de boss,
// fourneau éteint, porte du 50e, herbe de brume et fragments de
// carte ramassables. Étage courant seulement (comme les packs) :
// le pont repose à chaque changement d'étage.
// Le lot Monde n'a posé que des ancrages PNJ RÉSERVÉS
// (pnj_mineur_palier_eX, pnj_forgeron_palier_eX, pnj_guide_mines_e1)
// et aucun corps : couture corrigée ici, art PNJ au style
// aubergiste à produire (défaut nommé, nom/marqueur/E fonctionnent).
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T3Quetes;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T3;

namespace Aubelia.PortComplet.IntegrationT3
{
    [DefaultExecutionOrder(650)]
    public sealed class DirecteurQuetesT3 : MonoBehaviour
    {
        [Tooltip("Tranche de la scène (0..4), posée par le builder.")]
        public int trancheIndex;

        readonly List<GameObject> _poses = new List<GameObject>();
        int _etagePose = -1;
        public int EtagePose => _etagePose;

        struct DonneurT3
        {
            public string Id, Nom, Role, Ancrage;
            public Vector3 Decalage;
            public DonneurT3(string id, string nom, string role,
                           string ancrage, float dx, float dz)
            {
                Id = id; Nom = nom; Role = role; Ancrage = ancrage;
                Decalage = new Vector3(dx, 0f, dz);
            }
        }

        /// <summary>Donneurs/comptoirs attendus à un étage (validateur
        /// éditeur + planche) : dérivés des définitions de quêtes.</summary>
        public static List<string> DonneursPourEtage(int etage)
        {
            var ids = new List<string>();
            foreach (var q in DefinitionsQuetesT3.Histoire)
                if (q.EtageMin == etage && !ids.Contains(q.DonneurId))
                    ids.Add(q.DonneurId);
            foreach (var q in DefinitionsQuetesT3.Secondaires)
                if (q.EtageMin == etage && !ids.Contains(q.DonneurId))
                    ids.Add(q.DonneurId);
            // Comptoirs des paliers sûrs (marchand + forgeron) même
            // quand aucune quête ne commence à cet étage (45).
            if (etage == 15 || etage == 25 || etage == 45)
            {
                if (!ids.Contains("pnj_marchand_mines"))
                    ids.Add("pnj_marchand_mines");
                if (!ids.Contains("pnj_forgeron_mines"))
                    ids.Add("pnj_forgeron_mines");
            }
            if (etage % 10 == 5 && !ids.Contains("pnj_forgeron_mines"))
                ids.Add("pnj_forgeron_mines");
            return ids;
        }

        static string NomDonneur(string id) => id switch
        {
            "pnj_bram_forgeron" => "Bram, le forgeron",
            "pnj_contremaitre_mines" => "La contremaître des Mines",
            "pnj_conservateur" => "Le conservateur",
            "pnj_eclaireuse_mines" => "L'éclaireuse des Mines",
            "pnj_marchand_mines" => "Le marchand des Mines",
            "pnj_mineur_blesse" => "Le mineur blessé",
            "pnj_cartographe" => "Le cartographe",
            "pnj_forgeron_mines" => "Le forgeron des Mines",
            _ => id,
        };

        static string RoleDonneur(string id, int etage) => id switch
        {
            "pnj_marchand_mines" => "Comptoir du palier " + etage,
            "pnj_forgeron_mines" => "Forge de campagne, palier " + etage,
            "pnj_bram_forgeron" => "Entrée des Mines",
            _ => "Mines, étage " + etage,
        };

        string AncrageDonneur(string id, int etage, int index)
        {
            if (etage == 1 && id == "pnj_bram_forgeron")
                return "pnj_guide_mines_e1";
            if (etage % 10 == 5)
            {
                if (id == "pnj_mineur_blesse"
                    || id == "pnj_contremaitre_mines")
                    return "pnj_mineur_palier_e" + etage;
                if (id == "pnj_forgeron_mines")
                    return "pnj_forgeron_palier_e" + etage;
                return "poi_feu_palier_e" + etage;
            }
            return etage == 1 ? "spawn_etage_1" : "spawn_haut_e" + etage;
        }

        public void PoserEtage(int etage, JoueurT1 joueur)
        {
            RetirerEtage();
            _etagePose = etage;
            if (joueur == null) return;
            var ancrages = new Dictionary<string, Transform>();
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (a.ZoneId == "mines") ancrages[a.Nom] = a.transform;

            var donneurs = DonneursPourEtage(etage);
            for (int i = 0; i < donneurs.Count; i++)
            {
                string id = donneurs[i];
                string ancrage = AncrageDonneur(id, etage, i);
                if (!ancrages.TryGetValue(ancrage, out var t))
                {
                    Debug.LogError("[T3/Intégration] Ancrage donneur " +
                                   "absent : " + ancrage + " (" + id + ").");
                    continue;
                }
                var go = new GameObject("PNJ_" + id + "_e" + etage);
                go.transform.SetParent(transform, false);
                go.transform.position = t.position
                    + new Vector3((i % 3 - 1) * 2.2f, 0f, 2.2f + i * 0.4f);
                go.AddComponent<DirectionalSpriteAnimator>();
                go.AddComponent<PnjT1>().Initialiser(new DefinitionPnjT1
                {
                    Id = id, NomAffiche = NomDonneur(id),
                    Role = RoleDonneur(id, etage),
                    AncrageMonde = ancrage, ZoneId = "mines",
                    PositionRepli = go.transform.position,
                    DossierSprite = "", // art à produire, défaut nommé
                }, joueur);
                _poses.Add(go);
            }

            PoserInteractablesEtage(etage, ancrages);
            Debug.Log("[T3/Intégration] Étage " + etage + " : "
                      + donneurs.Count + " donneur(s)/comptoir(s) posés.");
        }

        void PoserInteractablesEtage(
            int etage, Dictionary<string, Transform> ancrages)
        {
            // Braseros du Gardien : au seuil d'arène (spawn haut),
            // objectif ordonné avant le boss (le pont signale aussi
            // le rituel à la victoire si le joueur a foncé).
            if (etage % 10 == 0)
            {
                foreach (float dx in new[] { -3.5f, 3.5f })
                    Interactable(ancrages, "spawn_haut_e" + etage, dx, 1.5f,
                        ModeInteractionT3.Brasero, "brasero_gardien",
                        etage, "Allumer le brasero du Gardien");
            }
            // Fourneau éteint des forges (16-19) : près de
            // l'ascenseur du 19, là où la quête se termine.
            if (etage == 19)
                Interactable(ancrages, "portail_ascenseur_e19", 3f, 0f,
                    ModeInteractionT3.Fourneau, "fourneau_eteint", etage,
                    "Ranimer le fourneau éteint");
            // Porte du 50e : au seuil, avant la descente finale.
            if (etage == 49)
                Interactable(ancrages, "portail_bas_e49", -2.5f, 0f,
                    ModeInteractionT3.PorteCinquante, "porte_cinquante",
                    etage, "Toucher la porte du 50e étage");
            // Herbe de brume (mineur blessé) : galeries de cristaux
            // 8-9, près des champignons image du Monde.
            if (etage == 8 || etage == 9)
                for (int i = 0; i < 2; i++)
                    Interactable(ancrages, "spawn_haut_e" + etage,
                        -4f + i * 8f, 4f, ModeInteractionT3.Ramasser,
                        "herbe_brume", etage, "Ramasser l'herbe de brume");
            // Fragments de carte (cartographe) : comptoir du 15.
            if (etage == 15)
                for (int i = 0; i < 2; i++)
                    Interactable(ancrages, "poi_feu_palier_e15",
                        -4.5f + i * 9f, -2.5f, ModeInteractionT3.Ramasser,
                        "fragment_carte", etage,
                        "Ramasser le fragment de carte");
            // Comptoir + forge des paliers sûrs marchands.
            if (etage == 15 || etage == 25 || etage == 45)
            {
                string marchand = "comptoir_palier" + etage;
                Interactable(ancrages, "poi_feu_palier_e" + etage,
                    3.2f, 2.8f, ModeInteractionT3.Comptoir, marchand,
                    etage, "Comptoir du " + etage + "e (marchand)");
            }
            if (etage % 10 == 5)
            {
                Interactable(ancrages, "pnj_forgeron_palier_e" + etage,
                    1.8f, 1.2f, ModeInteractionT3.Forge, "", etage,
                    "Forge de campagne (+10, accordages)");
                Interactable(ancrages, "poi_feu_palier_e" + etage,
                    0f, 2.6f, ModeInteractionT3.FeuPalier, "", etage,
                    "Se reposer au feu du palier sûr");
            }
        }

        void Interactable(Dictionary<string, Transform> ancrages,
                          string ancrage, float dx, float dz,
                          ModeInteractionT3 mode, string parametre,
                          int etage, string libelle)
        {
            if (!ancrages.TryGetValue(ancrage, out var t))
            {
                Debug.LogError("[T3/Intégration] Ancrage interactable " +
                               "absent : " + ancrage + " (" + libelle + ").");
                return;
            }
            var go = new GameObject("InteractableT3_" + mode + "_e" + etage);
            go.transform.SetParent(transform, false);
            go.transform.position = t.position + new Vector3(dx, 0f, dz);
            var point = go.AddComponent<PointInteractionT3>();
            point.mode = mode;
            point.parametre = parametre;
            point.etage = etage;
            point.libelle = libelle;
            _poses.Add(go);
        }

        public void RetirerEtage()
        {
            foreach (var go in _poses)
                if (go != null) Destroy(go);
            _poses.Clear();
            _etagePose = -1;
        }
    }
}
