// Aubelia Online — Intégration art, pose éditeur intérieurs
// (2026-12-15, local). Pose le socle jouable dans une scène
// intérieure Art P2 déjà construite (décor/ancrages/porte
// physique) : AssembleurT1 (quêtes/UI/sauvegarde), BootstrapT1Combat
// joueur seul (PNJ intérieur par SystemeInterieurArt, aucun pack),
// PontEvenementsT1 (spawn en attente des portails, interaction E),
// DirecteurAudioT1 sérialisé cohérent (forge silencieuse, autres
// auberge calme ; en Play, SystemeInterieurArt possède musique +
// émetteurs dedans, T1/T5 ne doublent pas), alias spawn_joueur
// (Bootstrap), CameraRig basse MMORPG sur la caméra de validation
// Art P2. Idempotent : racine d'intégration remplacée, décor Art P2
// et placements hors racine intacts. Unity absent : jamais exécuté
// ici, verdict Play sur le PC de Dave.
using UnityEditor;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.IntegrationT1;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.PhysiqueAudio.T1;

namespace Aubelia.PortComplet.IntegrationArt.Editor
{
    public static class PoseSystemesInterieursArt
    {
        public const string NomRacine =
            "Intégration art — intérieur jouable (socle T1, PNJ, portail)";

        /// <summary>Pose le socle dans la scène intérieure ouverte.
        /// zoneId = interieur_* (6 intérieurs Godot).</summary>
        public static string PoserInterieur(string zoneId)
        {
            bool forge = zoneId == "interieur_forge";
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacine);
            Transform parent = racine.transform;

            // Alias spawn_joueur : BootstrapT1Combat y pose le joueur
            // (sinon repli coordonnées ville, dans un mur).
            string spawnEntree = PortailsInterieursArt.SpawnEntree(zoneId);
            Transform entree = Ancrage(zoneId, spawnEntree);
            if (entree != null)
            {
                var alias = new GameObject("spawn_joueur");
                alias.transform.SetParent(parent, false);
                alias.transform.position = entree.position;
                alias.transform.rotation = entree.rotation;
                var marqueur = alias.AddComponent<PointAncrageMonde>();
                marqueur.ZoneId = zoneId;
                marqueur.Nom = "spawn_joueur";
                marqueur.Type = TypeAncrage.SpawnJoueur;
                marqueur.Note = "Alias intégration art = " + spawnEntree
                                + " (BootstrapT1Combat).";
            }

            string camera = PoserCamera();

            var systemes = new GameObject(
                "Intérieur — Systèmes (quêtes, joueur, pont, audio)");
            systemes.transform.SetParent(parent, false);
            systemes.AddComponent<AssembleurT1>()
                    .InteractionDonneurDistance = false; // E proximité
            var bootstrap = systemes.AddComponent<BootstrapT1Combat>();
            bootstrap.PoserPnj = false;      // PNJ : SystemeInterieurArt
            bootstrap.PoserMonstres = false; // intérieur paisible
            var audio = systemes.AddComponent<DirecteurAudioT1>();
            // Musée/mairie/maison = calme intérieur (musique
            // auberge), plus la musique de place de ville dedans.
            audio.zoneDepart = forge ? ZoneT1.ForgeInterieur
                                     : ZoneT1.Auberge;
            if (forge)
                audio.ancreForge = Ancrage(zoneId, "poi_forge");
            else if (zoneId == "interieur_taverne")
            {
                audio.ancreFeu = Ancrage(zoneId, "poi_salon");
                audio.ancreMarche = Ancrage(zoneId, "poi_bar");
            }
            else if (zoneId != "interieur_musee")
            {
                audio.ancreFeu = Ancrage(zoneId, "poi_cheminee");
                if (zoneId == "interieur_auberge")
                    audio.ancreMarche =
                        Ancrage(zoneId, "pnj_aubergiste");
            }
            var pont = systemes.AddComponent<PontEvenementsT1>();
            pont.directeurAudio = audio;
            systemes.AddComponent<SystemeInterieurArt>().zoneId = zoneId;

            return "socle T1 + PNJ intérieur + portail sortie + "
                   + camera + (entree != null
                       ? ", spawn_joueur = " + spawnEntree
                       : ", SPAWN ENTRÉE INTROUVABLE (défaut)");
        }

        static Transform Ancrage(string zoneId, string nom)
        {
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (a.Nom == nom && a.ZoneId == zoneId)
                    return a.transform;
            return null;
        }

        static string PoserCamera()
        {
            foreach (var cam in Object.FindObjectsByType<Camera>(
                         FindObjectsSortMode.None))
            {
                if (cam.GetComponent<CaptureAubelia>() == null)
                    cam.gameObject.AddComponent<CaptureAubelia>();
                var existant = cam.GetComponent<CameraRig>();
                if (existant != null)
                {
                    existant.cadrageInterieur = true;
                    existant.distanceMin = 3.2f;
                    existant.distanceMax = 9.5f;
                    existant.distanceMinCollisionCamera = 3.4f;
                    return "CameraRig déjà présent (cadrage intérieur)";
                }
                if (!cam.gameObject.name.StartsWith("Caméra validation"))
                    continue;
                var rig = cam.gameObject.AddComponent<CameraRig>();
                rig.presetInitial = 1; // basse MMORPG (décision Dave)
                rig.cadrageInterieur = true;
                rig.distanceMin = 3.2f;
                rig.distanceMax = 9.5f;
                rig.distanceMinCollisionCamera = 3.4f;
                return "CameraRig cadrage intérieur sur la caméra Art P2";
            }
            return "caméra Art P2 introuvable (défaut nommé)";
        }
    }
}
