// Aubelia Online — T4 Intégration (2026-12-15, local seulement).
// Donneurs et services de l'Acte II posés aux ancrages PNJ RÉELS du
// lot Monde T4 : les notes d'ancrage Monde portent les noms Godot
// exacts (Mira de Givreval, Tomas le Givré…) que le lot Quêtes a
// repris comme aubergiste/forgeron/marchand de village et forgeron
// de camp — le mapping se fait par nom, jamais par position de
// test. L'éclaireuse des Mines (donneuse de la première quête,
// départ « Cœur de la montagne ») attend à l'arrivée du Val de
// Givre : la quête démarre sur place, l'objectif Atteindre déjà
// vrai est re-signalé par le pont ; remise chez le donneur
// (retour au donneur, Dave, 2026-12-19).
// Interactables E : gate d'accordage, forge (objectif Parler
// forge_<village> + fenêtre forge T3), auberge (repos), panneau de
// contrats, braseros du Cœur/sanctuaire (objectifs ordonnés).
// Art PNJ (tranche PNJ/minimap 2026-12-16, défaut tournée T4 :
// noms blancs minuscules sans corps sur les plazas) : corps sprite
// adulte EXISTANT au style aubergiste, déduit du nom d'ancrage Monde
// (pnj_forgeron -> dossier forgeron, pnj_habitante -> habitante…,
// notes Monde « art adulte ancre aubergiste »), pivot aux pieds donc
// bottes plantées au sol de l'ancrage, jamais tête seule ni enterré.
// Même patron que les corps PNJ T3 (PoseSystemesT3), mais runtime :
// corps, nom, marqueur « !/? », bulle et E sur le même objet, le PNJ
// se tourne vers le joueur (PnjT1). Aucun design par code :
// réutilisation d'images, placement/ancrage seulement. Replis nommés :
// éclaireuse des Mines (ancrage spawn_ouest) -> maitre_chasseur,
// PNJ sans ancrage nommé (place) -> sprite selon le rôle.
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T4Quetes;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T4;

namespace Aubelia.PortComplet.IntegrationT4
{
    [DefaultExecutionOrder(650)]
    public sealed class DirecteurQuetesT4 : MonoBehaviour
    {
        [Tooltip("Carte Monde de la scène (hiver, lac_miroir…), " +
                 "posée par le builder.")]
        public string carteId = "hiver";

        readonly List<GameObject> _poses = new List<GameObject>();

        /// <summary>Ids PNJ quête attendus sur une carte (validateur
        /// éditeur + planche) : services du village/camp + donneurs
        /// des quêtes de la zone + éclaireuse au Val de Givre.</summary>
        public static List<string> PnjPourCarte(string idCarte)
        {
            var carte = DonneesMondeT4.ParId(idCarte);
            var ids = new List<string>();
            if (carte == null) return ids;
            string zone = DirecteurCombatT4.ZoneQuete(carte);
            var village = DefinitionsQuetesT4.VillageParZone(zone);
            if (village != null)
            {
                foreach (string id in new[]
                         {
                             village.AubergisteId, village.ForgeronId,
                             village.MarchandId,
                         })
                    if (!string.IsNullOrEmpty(id) && !ids.Contains(id))
                        ids.Add(id);
            }
            foreach (var q in DefinitionsQuetesT4.Histoire)
                if (q.ZoneId == zone && !ids.Contains(q.DonneurId))
                    ids.Add(q.DonneurId);
            foreach (var q in DefinitionsQuetesT4.Secondaires)
                if (q.ZoneId == zone && !ids.Contains(q.DonneurId))
                    ids.Add(q.DonneurId);
            return ids;
        }

        static string NomPnj(string id, VillageT4 village)
        {
            if (village != null)
            {
                if (id == village.AubergisteId) return village.AubergisteNom;
                if (id == village.ForgeronId) return village.ForgeronNom;
                if (id == village.MarchandId) return village.MarchandNom;
            }
            foreach (var q in DefinitionsQuetesT4.Histoire)
                if (q.DonneurId == id) return q.DonneurNom;
            foreach (var q in DefinitionsQuetesT4.Secondaires)
                if (q.DonneurId == id) return q.DonneurNom;
            return id;
        }

        static string RolePnj(string id, VillageT4 village)
        {
            if (village != null)
            {
                if (id == village.AubergisteId)
                    return "Auberge de " + village.Nom + " (repos)";
                if (id == village.ForgeronId)
                    return "Forge de " + village.Nom
                           + " (accordages, +10)";
                if (id == village.MarchandId)
                    return "Marchand de " + village.Nom;
            }
            return "Acte II";
        }

        public void PoserCarte(JoueurT1 joueur)
        {
            RetirerCarte();
            if (joueur == null) return;
            var carte = DonneesMondeT4.ParId(carteId);
            if (carte == null) return;
            string zone = DirecteurCombatT4.ZoneQuete(carte);
            var village = DefinitionsQuetesT4.VillageParZone(zone);
            var ancrages = new Dictionary<string, Transform>();
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (a.ZoneId == carte.ZoneId) ancrages[a.Nom] = a.transform;

            // Ancrages PNJ Monde de la carte, par nom Godot en note.
            var ancragesPnj = new List<AncrageT4>();
            foreach (var a in carte.Ancrages)
                if (a.Type == TypeAncrage.Pnj) ancragesPnj.Add(a);
            var ancragesUtilises = new HashSet<string>();

            var ids = PnjPourCarte(carteId);
            for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i];
                string nom = NomPnj(id, village);
                AncrageT4? choisi = null;
                foreach (var a in ancragesPnj)
                    if (!ancragesUtilises.Contains(a.Nom)
                        && a.Note.StartsWith(nom))
                        choisi = a;
                // Repli : premier ancrage PNJ libre (sanctuaire :
                // Veilleur quête vs Prêtresse/Forgeron Monde, couture
                // nommée), sinon place du village.
                if (choisi == null)
                    foreach (var a in ancragesPnj)
                        if (!ancragesUtilises.Contains(a.Nom))
                        { choisi = a; break; }
                Vector3 pos;
                string nomAncrage;
                float yaw = 180f;
                if (choisi != null
                    && ancrages.TryGetValue(choisi.Value.Nom, out var t))
                {
                    pos = t.position;
                    yaw = choisi.Value.YawDeg;
                    nomAncrage = choisi.Value.Nom;
                    ancragesUtilises.Add(nomAncrage);
                }
                else if (id == "pnj_eclaireuse_mines"
                         && ancrages.TryGetValue("spawn_ouest", out var s))
                {
                    // Arrivée du Val de Givre, là où la route commence.
                    pos = s.position + new Vector3(3f, 0f, 2f);
                    yaw = 270f; // face à l'arrivant, dos à la route
                    nomAncrage = "spawn_ouest";
                }
                else if (ancrages.TryGetValue("poi_plaza", out var p))
                {
                    pos = p.position + new Vector3((i % 3 - 1) * 3f, 0f,
                                                   3f + i * 0.5f);
                    nomAncrage = "poi_plaza";
                    Debug.LogWarning("[T4/Intégration] PNJ " + id
                                     + " sans ancrage nommé sur "
                                     + carteId + " : posé à la place.");
                }
                else continue;
                PoserPnj(id, nom, RolePnj(id, village), nomAncrage, pos,
                         zone, joueur, yaw);
            }

            // Habitants de décor restants (2e ancrage des branches) :
            // même corps sprite adulte par suffixe d'ancrage, nom +
            // bulle, aucun marqueur (pas donneurs).
            foreach (var a in ancragesPnj)
            {
                if (ancragesUtilises.Contains(a.Nom)) continue;
                if (!ancrages.TryGetValue(a.Nom, out var t)) continue;
                string nom = a.Note.Split('(')[0].Trim();
                PoserPnj("pnj_decor_" + carteId + "_" + a.Nom, nom,
                         carte.Village, a.Nom, t.position, zone, joueur,
                         a.YawDeg);
            }

            PoserInteractables(carte, zone, village, ancrages);
            Debug.Log("[T4/Intégration] " + carte.Nom + " : " + ids.Count
                      + " donneur(s)/service(s) aux ancrages Monde.");
        }

        void PoserPnj(string id, string nom, string role,
                      string ancrage, Vector3 pos, string zone,
                      JoueurT1 joueur, float yawDeg = 180f)
        {
            var go = new GameObject("PNJ_" + id);
            go.transform.SetParent(transform, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            string dossier = DossierSpritePnj(id, ancrage, role);
            var anim = go.AddComponent<DirectionalSpriteAnimator>();
            // Orientation initiale de l'ancrage (avant, tous les
            // PNJ démarraient Face, dos ou non à leur poste).
            float rad = yawDeg * Mathf.Deg2Rad;
            anim.FaceTowards(new Vector3(
                Mathf.Sin(rad), 0f, Mathf.Cos(rad)));
            go.AddComponent<PnjT1>().Initialiser(new DefinitionPnjT1
            {
                Id = id, NomAffiche = nom, Role = role,
                AncrageMonde = ancrage, ZoneId = zone,
                PositionRepli = pos,
                DossierSprite = dossier,
                Hauteur = HauteurPnj(dossier),
                // Mesuré Z1 : bottes à 4 px du bord bas du canvas
                // (flottement ~5,6 cm) ; mêmes corps sprite sur
                // toutes les cartes T4, donc -0,05 partout (v11,
                // avant hiver seulement = bottes flottantes
                // ailleurs).
                DecalagePiedsSprite = -0.05f,
            }, joueur);
            _poses.Add(go);
        }

        /// <summary>Corps sprite adulte existant du PNJ : le suffixe de
        /// l'ancrage Monde nomme le dossier Resources/AubeliaPerso
        /// (pnj_aubergiste/forgeron/habitante/herboriste/charpentier/
        /// voyageur/marchand/bibliothecaire/conservateur — les 42
        /// ancrages PNJ des 18 cartes, vérifiés par le validateur
        /// éditeur). Replis : éclaireuse -> maitre_chasseur (archère
        /// adulte existante), sinon rôle du service, sinon habitante
        /// (jamais invisible, jamais tête seule).</summary>
        public static string DossierSpritePnj(string id, string ancrage,
                                              string role)
        {
            if (!string.IsNullOrEmpty(ancrage)
                && ancrage.StartsWith("pnj_") && ancrage.Length > 4)
                return ancrage.Substring(4);
            if (id == "pnj_eclaireuse_mines") return "maitre_chasseur";
            if (!string.IsNullOrEmpty(role))
            {
                if (role.StartsWith("Auberge")) return "tavernier";
                if (role.StartsWith("Forge")) return "forgeron";
                if (role.StartsWith("Marchand")) return "marchand";
            }
            return "habitante";
        }

        /// <summary>Hauteur adulte par dossier (mêmes valeurs que les
        /// registres T1/T2 et les corps PNJ T3).</summary>
        public static float HauteurPnj(string dossier) => dossier switch
        {
            "forgeron" => 1.85f,
            "charpentier" => 1.80f,
            "aubergiste" => 1.78f,
            "tavernier" => 1.78f,
            "marchand" => 1.78f,
            "voyageur" => 1.76f,
            "conservateur" => 1.74f,
            "habitante" => 1.70f,
            "herboriste" => 1.70f,
            "maitre_chasseur" => 1.70f,
            "bibliothecaire" => 1.68f,
            _ => 1.76f,
        };

        void PoserInteractables(ZoneElementaireMondeT4 carte,
                                string zone, VillageT4 village,
                                Dictionary<string, Transform> ancrages)
        {
            // Gate d'accordage de la carte (principales + pockets).
            string gateInteractable =
                DefinitionsQuetesT4.GateInteractable(zone);
            if (gateInteractable.Length > 0)
            {
                string ancrageGate = null;
                foreach (var a in carte.Ancrages)
                    if (a.Nom.StartsWith("poi_gate_")) ancrageGate = a.Nom;
                if (ancrageGate != null)
                {
                    // Devant l'obstacle, côté arrivée (direction
                    // de la place), jamais sur le bord du chemin.
                    var dGate = VersPlaza(carte, carte.GatePos, 3f);
                    Interactable(ancrages, ancrageGate,
                        dGate.x, dGate.y,
                        ModeInteractionT4.Gate, zone,
                        "Gate de " + carte.GateKind + " (accordage "
                        + carte.GateAccordage + ")");
                }
            }
            // Forge du village/camp : objectif Parler + fenêtre T3.
            string forgeId = "forge_" + SlugVillage(zone);
            // Façade côté place : le brasero/enclume du builder est
            // à 22 % du trajet bâtiment -> place (~3,2 m à Givreval).
            // L'ancien +z mettait le point derrière le bâtiment.
            var dForge = VersPlaza(carte, carte.BatimentForge, 3.2f);
            Interactable(ancrages, "poi_forge_accordage",
                dForge.x, dForge.y,
                ModeInteractionT4.Forge, forgeId,
                "Forge de " + carte.Village + " (+10, accordages)");
            // Auberge (villages seulement ; camps : refus explicite
            // du coordinateur, pas d'interactable trompeur).
            if (village != null && village.Auberge)
            {
                var dAuberge = VersPlaza(carte, carte.Landmark, 3f);
                Interactable(ancrages, "poi_auberge",
                    dAuberge.x, dAuberge.y,
                    ModeInteractionT4.Auberge, zone,
                    "Auberge de " + village.Nom + " (repos)");
            }
            // Panneau de contrats SUR son support physique, jamais
            // au centre de la place : ancrage panneau si présent,
            // sinon bâtiment second (type panneau), sinon panneau
            // art du builder en bordure sud-est de la couronne.
            if (ancrages.ContainsKey("poi_panneau"))
                Interactable(ancrages, "poi_panneau", 0f, 0f,
                    ModeInteractionT4.Panneau, zone,
                    "Panneau de contrats — " + carte.Village);
            else if (carte.SecondType == "panneau")
                Interactable(ancrages, "poi_plaza",
                    carte.BatimentSecond.x - carte.PlazaCentre.x,
                    carte.BatimentSecond.y - carte.PlazaCentre.y,
                    ModeInteractionT4.Panneau, zone,
                    "Panneau de contrats — " + carte.Village);
            else
            {
                float rayonPlace = Mathf.Clamp(
                    Mathf.Min(carte.PlazaTaille.x,
                              carte.PlazaTaille.y) * 0.30f,
                    7.8f, 9.2f);
                Interactable(ancrages, "poi_plaza",
                    rayonPlace + 2.2f, -rayonPlace * 0.55f,
                    ModeInteractionT4.Panneau, zone,
                    "Panneau de contrats — " + carte.Village);
            }
            // Braseros d'objectif ordonné (Cœur + sanctuaire).
            if (zone == "elem_coeur")
                Interactable(ancrages, "poi_brasero", 0f, 2f,
                    ModeInteractionT4.Brasero, "brasero_coeur",
                    "Allumer le brasero du Cœur");
            if (zone == "sanctuaire_sept")
                Interactable(ancrages, "boss_sanctuaire_sept", -4f, -4f,
                    ModeInteractionT4.Brasero, "brasero_sanctuaire",
                    "Allumer un brasero du sanctuaire");
        }

        // Décalage horizontal d'un point vers le centre de la
        // place (façades des bâtiments du village).
        static Vector2 VersPlaza(ZoneElementaireMondeT4 carte,
                                 Vector2 depuis, float distance)
        {
            var dir = carte.PlazaCentre - depuis;
            if (dir.sqrMagnitude < 0.01f) return new Vector2(0f, -distance);
            return dir.normalized * distance;
        }

        /// <summary>Slug village des interactables forge_<slug> de la
        /// chaîne (forge_givreval, forge_seuil_coeur…).</summary>
        public static string SlugVillage(string zone) => zone switch
        {
            "elem_hiver" => "givreval",
            "elem_foret_profonde" => "racinebasse",
            "elem_braise" => "cendrefour",
            "elem_brume" => "voilebas",
            "elem_pierre" => "taillebasse",
            "elem_coeur" => "seuil_coeur",
            _ => zone,
        };

        void Interactable(Dictionary<string, Transform> ancrages,
                          string ancrage, float dx, float dz,
                          ModeInteractionT4 mode, string parametre,
                          string libelle)
        {
            if (!ancrages.TryGetValue(ancrage, out var t))
            {
                Debug.LogError("[T4/Intégration] Ancrage interactable "
                               + "absent : " + ancrage + " (" + libelle
                               + ").");
                return;
            }
            var go = new GameObject("InteractableT4_" + mode + "_"
                                    + parametre);
            go.transform.SetParent(transform, false);
            go.transform.position = t.position + new Vector3(dx, 0f, dz);
            var point = go.AddComponent<PointInteractionT4>();
            point.mode = mode;
            point.parametre = parametre;
            point.libelle = libelle;
            _poses.Add(go);
        }

        /// <summary>Marqueurs donneurs rafraîchis à chaque changement
        /// d'état (pont) : « ! » quête disponible chez ce PNJ,
        /// « ? » quête en cours à lui rapporter, rien sinon.</summary>
        public void RafraichirMarqueurs(CoordinateurT4 coord)
        {
            if (coord == null || coord.Chaine == null) return;
            foreach (var go in _poses)
            {
                if (go == null) continue;
                var pnj = go.GetComponent<PnjT1>();
                if (pnj == null) continue;
                string id = go.name.StartsWith("PNJ_")
                    ? go.name.Substring(4) : go.name;
                var marqueur = EtatMarqueurQuete.Aucun;
                // Priorité WoW (Dave, 2026-12-19) : ? doré prête
                // > ! doré nouvelle > ? gris en cours. T4 et T5
                // partagent les mêmes donneurs (éveil/contrats) :
                // le ? doré T5 est piloté ici aussi.
                foreach (var q in coord.Chaine.Toutes)
                {
                    if (q.DonneurId != id) continue;
                    var etat = coord.Chaine.Etat(q);
                    if (coord.Chaine.PreteARendre(q))
                        marqueur = EtatMarqueurQuete.PretARendre;
                    else if (etat == EtatQueteT4.Disponible
                             && marqueur != EtatMarqueurQuete.PretARendre)
                        marqueur = EtatMarqueurQuete.DisponibleHistoire;
                    else if (etat == EtatQueteT4.EnCours
                             && marqueur == EtatMarqueurQuete.Aucun)
                        marqueur = EtatMarqueurQuete.EnCours;
                }
                var coord5 = FindFirstObjectByType<CoordinateurT5>();
                if (coord5 != null && coord5.Chaine != null)
                    foreach (var q in coord5.Chaine.Toutes)
                    {
                        if (q.DonneurId != id) continue;
                        var etat = coord5.Chaine.Etat(q);
                        if (coord5.Chaine.PreteARendre(q))
                            marqueur = EtatMarqueurQuete.PretARendre;
                        else if (etat == EtatQueteT5.Disponible
                                 && marqueur
                                    != EtatMarqueurQuete.PretARendre)
                            marqueur =
                                EtatMarqueurQuete.DisponibleHistoire;
                        else if (etat == EtatQueteT5.EnCours
                                 && marqueur
                                    == EtatMarqueurQuete.Aucun)
                            marqueur = EtatMarqueurQuete.EnCours;
                    }
                pnj.DefinirMarqueur(marqueur, "t4t5");
            }
        }

        public void RetirerCarte()
        {
            foreach (var go in _poses)
                if (go != null) Destroy(go);
            _poses.Clear();
        }
    }
}
