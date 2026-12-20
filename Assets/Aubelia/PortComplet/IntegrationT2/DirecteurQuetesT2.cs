// Aubelia Online — T2 Intégration (2026-12-15, local seulement).
// Rend la chaîne 11-20 jouable sur place (remise chez le donneur, Dave 2026-12-19) :
//  - donneurs T2 posés aux ancrages Monde, là où la quête précédente
//    finit (Bram à la lisière, herboriste au pont, conservateur à la
//    cascade, marchand + bibliothécaire au camp ruiné, cartographe au
//    camp puis à l'entrée et au pied du sommet des Falaises,
//    conservateur à l'entrée de la Crypte et dans la salle du cœur).
//    Le lot Monde n'a posé que pnj_cartographe/pnj_conservateur en
//    forêt et un emplacement guide aux Falaises ; le lot Combat pose
//    des ids (cartographe, herboriste_foret…) sur des ancres
//    inexistantes (pnj_cartographe_foret…) : couture corrigée ici,
//    BootstrapT2Combat.PoserPnj = faux côté builder.
//  - objets de quête posés par le builder (PointInteractionT1, props
//    existants) visibles seulement quand un objectif Collecter actif
//    les demande (fossile, clé, cœur, cuir, outils, fragments) ;
//    queteId vide = découverte toujours visible (cristaux, herbes).
// Art PNJ : aucun corps T2 (défaut nommé des lots Combat/Monde, seul
// l'aubergiste a un sprite) — nom/marqueur/interaction E fonctionnent.
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T2Quetes;
using Aubelia.PortComplet.IntegrationT1;
using Aubelia.PortComplet.Monde;

namespace Aubelia.PortComplet.IntegrationT2
{
    [DefaultExecutionOrder(650)]
    public sealed class DirecteurQuetesT2 : MonoBehaviour
    {
        [Tooltip("foret / falaises / crypte / ville (posé par le builder).")]
        public string zoneId = "foret";

        bool _pnjPoses;
        float _timer;

        struct Donneur
        {
            public string IdCombat;   // PnjT1.Id (événement interaction)
            public string Nom;
            public string Role;
            public string Ancrage;    // PointAncrageMonde de la zone
            public Vector3 Decalage;  // à côté de l'ancrage, jamais dedans
            public Donneur(string id, string nom, string role,
                           string ancrage, float dx, float dz)
            {
                IdCombat = id; Nom = nom; Role = role;
                Ancrage = ancrage; Decalage = new Vector3(dx, 0f, dz);
            }
        }

        // Nettoyage placements 2026-12-16 : décalages recalculés hors
        // moteur — aucun donneur sur un chemin (Bram/herboriste/camp),
        // dans un pack (charpentier dryades), dans l'arène boss
        // (cartographe sommet) ni collé au slime du seuil (Crypte).
        static Donneur[] Table(string zone)
        {
            switch (zone)
            {
                case "foret": return new[]
                {
                    // Lisière : foret_loups + répétable chasse.
                    new Donneur("bram_forgeron", "Bram, le forgeron",
                        "Lisière de la forêt", "spawn_depuis_abords", 2f, -3.2f),
                    // Berges (pont, rive ouest) : dryades_corrompues.
                    new Donneur("herboriste", "L'herboriste",
                        "Berges de la rivière", "poi_pont", -6.5f, -3.5f),
                    // Cascade : secret_chute (ancrage Monde dédié).
                    new Donneur("conservateur", "Le conservateur",
                        "Sentier de la cascade", "pnj_conservateur", 0f, 0f),
                    // Camp ruiné : loutres (route avant), stock/répétable
                    // cuir, bibliothécaire (fragments).
                    new Donneur("marchand", "Le marchand",
                        "Camp ruiné", "poi_camp_ruine", -3.5f, 3.5f),
                    new Donneur("bibliothecaire", "La bibliothécaire",
                        "Camp ruiné", "poi_camp_ruine", 3.5f, 4.5f),
                    // Camp ruiné : araignee_canopees (ancrage Monde).
                    new Donneur("cartographe", "Le cartographe",
                        "Camp ruiné", "pnj_cartographe", 0f, 0f),
                    // Sous-bois : outils du charpentier.
                    new Donneur("charpentier", "Le charpentier",
                        "Sous-bois", "monstres_dryades_centre", -11f, 7f),
                };
                case "falaises": return new[]
                {
                    // Entrée : brume_monte + chasse_falaises.
                    new Donneur("cartographe", "Le cartographe",
                        "Entrée des Falaises", "pnj_guide_falaises", 0f, 0f),
                    // Pied du sommet : cle_brume, là où la chasse finit
                    // (pas de redescente pour prendre la quête du boss).
                    new Donneur("cartographe_sommet", "Le cartographe",
                        "Sentier du sommet", "poi_steles_elements", -4.5f, -0.5f),
                };
                case "crypte": return new[]
                {
                    // Entrée : veilleur_brume.
                    new Donneur("conservateur", "Le conservateur",
                        "Entrée de la Crypte", "spawn_gate", 2.5f, 0f),
                    // Seuil sud de l'arene, HORS anneau du Veilleur
                    // (nuit2 iteration2 : avant poi_coeur_brume +(3,5,-3)
                    // = (3,5,17), PNJ rouge debout dans l'arene pendant
                    // le boss). Au sud de la cloison z=8, pres des
                    // braseros de seuil : debloc_eprouve sur la sortie,
                    // sans ressortir chercher le donneur.
                    new Donneur("conservateur_coeur", "Le conservateur",
                        "Seuil de la salle du cœur", "poi_braseros_seuil", 8f, -5.5f),
                };
                default: return new Donneur[0]; // ville : PNJ T1 déjà là
            }
        }

        /// <summary>Ancrages donneurs attendus (validateur éditeur).</summary>
        public static string[] AncragesAttendus(string zone)
        {
            var noms = new List<string>();
            foreach (var d in Table(zone))
                if (!noms.Contains(d.Ancrage)) noms.Add(d.Ancrage);
            return noms.ToArray();
        }

        void Update()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = 0.5f;
            var joueur = FindFirstObjectByType<JoueurT1>();
            var assembleur = FindFirstObjectByType<AssembleurT2>();
            if (joueur == null || assembleur == null ||
                assembleur.Coordinateur == null) return;
            if (!_pnjPoses) { PoserDonneurs(joueur); _pnjPoses = true; }
            SynchroniserObjets(assembleur.Coordinateur);
        }

        void PoserDonneurs(JoueurT1 joueur)
        {
            var ancrages = new Dictionary<string, Vector3>();
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (a.ZoneId == zoneId) ancrages[a.Nom] = a.transform.position;
            foreach (var d in Table(zoneId))
            {
                if (!ancrages.TryGetValue(d.Ancrage, out var pos))
                {
                    Debug.LogError("[T2/Intégration] Ancrage donneur " +
                        "absent : " + zoneId + "/" + d.Ancrage +
                        " (relancer le builder T2 complet).");
                    continue;
                }
                var go = new GameObject("PNJ_" + d.IdCombat);
                go.transform.SetParent(transform, false);
                go.transform.position = pos + d.Decalage;
                go.AddComponent<DirectionalSpriteAnimator>();
                go.AddComponent<PnjT1>().Initialiser(new DefinitionPnjT1
                {
                    Id = d.IdCombat, NomAffiche = d.Nom, Role = d.Role,
                    AncrageMonde = d.Ancrage, ZoneId = zoneId,
                    PositionRepli = go.transform.position,
                    // Art P0 : corps du donneur (sprite Godot validé).
                    DossierSprite = d.IdCombat switch
                    {
                        "bram_forgeron" => "forgeron",
                        "herboriste" => "herboriste",
                        "conservateur" => "conservateur",
                        "conservateur_coeur" => "conservateur",
                        "marchand" => "marchand",
                        "bibliothecaire" => "bibliothecaire",
                        "cartographe" => "cartographe",
                        "cartographe_sommet" => "cartographe",
                        "charpentier" => "charpentier",
                        _ => "",
                    },
                }, joueur);
            }
        }

        // Objets builder : visibles si un objectif Collecter actif et
        // non fini demande la cible (ou découverte, queteId vide).
        void SynchroniserObjets(CoordinateurT2 coord)
        {
            var demandees = new HashSet<string>();
            foreach (string id in coord.Chaine.Actives)
            {
                var q = DefinitionsQuetesT2.ParId(id);
                if (q == null) continue;
                for (int i = 0; i < q.Objectifs.Length; i++)
                {
                    var o = q.Objectifs[i];
                    if (o.Type == TypeObjectifT1.Collecter &&
                        coord.Chaine.ProgressionDe(q, i) < o.Quantite)
                        demandees.Add(o.CibleId);
                }
            }
            foreach (var point in FindObjectsByType<PointInteractionT1>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (point.Ramasse) continue;
                bool visible = string.IsNullOrEmpty(point.queteId) ||
                               demandees.Contains(point.cibleId);
                if (point.gameObject.activeSelf != visible)
                    point.gameObject.SetActive(visible);
            }
        }
    }
}
