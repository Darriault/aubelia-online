// Aubelia Online — T5 Intégration finale, pose éditeur
// (2026-12-15, local). Pose la racine additive T5 dans chaque
// scène de jeu déjà construite par les builders T1-T4 (jamais de
// reconstruction du monde ici, placements de Dave hors racine
// intacts) : AssembleurT5 (journal/carte endgame + accessibilité,
// se branche quand AssembleurT4 est là), pont T5 (éveil aligné,
// contrats combat, sauvegarde v5, audio T5, préréglages), fenêtre
// Éveil/Contrats (U), fenêtre Paramètres/Crédits (P), directeur
// audio T5 avec ancres émetteurs réelles de la scène.
// Scène d'accueil : AccueilT5 seul (cinématique → menu →
// sélection → ville), aucun FluxAccueilAubelia en double.
// Idempotent : racine T5 remplacée à chaque pose.
// Unity absent de la VM : jamais exécuté ici.
using System.Collections.Generic;
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.PhysiqueAudio.T5;

namespace Aubelia.PortComplet.IntegrationT5.Editor
{
    public static class PoseSystemesT5
    {
        public const string NomRacine =
            "T5 — Intégration finale (éveil, contrats, audio, paramètres)";
        public const string NomRacineAccueil =
            "T5 — Accueil (cinématique, menu, sélection)";

        /// <summary>Pose T5 dans la scène de jeu ouverte.
        /// carteId = id combat de la scène (coeur, mines, ville…).</summary>
        public static string PoserSceneJeu(string carteId,
                                           ContexteMusiqueT5 calme)
        {
            var racine = OutilsPoseT1.RacineFraiche(null, NomRacine);
            var systemes = new GameObject(
                "T5 — Systèmes (assembleur, pont, fenêtres, audio)");
            systemes.transform.SetParent(racine.transform, false);

            systemes.AddComponent<AssembleurT5>()
                .InteractionDonneurDistance = false; // E proximité T4
            var pont = systemes.AddComponent<PontEvenementsT5>();
            pont.carteId = carteId;
            pont.contexteCalme = calme;
            systemes.AddComponent<FenetreEveilContratsT5>();
            systemes.AddComponent<FenetreParametresCreditsT5>();

            var audio = systemes.AddComponent<DirecteurAudioT5>();
            audio.contexteCalme = calme;
            audio.ancresForge = AncresParNom("forge");
            audio.ancresFeu = AncresParNom("feu", "brasero", "cheminee", "salon");
            // Fontaine exclue : FontaineEau possede sa boucle
            // amb_fontaine ; poser amb_riviere sur poi_fontaine
            // empilait une riviere sur la fontaine de la place.
            audio.ancresEau = AncresParNom("riviere");
            audio.ancresMarche = AncresParNom("marche", "plaza");
            audio.ancresVent = AncresParNom("vent");
            // Nappe caverne reelle (integration art) : ancres Mines/
            // Crypte selectionnees par nom, plafonnees a 12.
            audio.ancresCaverne = (carteId == "mines"
                                   || carteId == "crypte")
                ? DirecteurAudioT5.AncresCaverneDepuisScene()
                : new Transform[0];
            int ancres = audio.ancresForge.Length
                         + audio.ancresFeu.Length
                         + audio.ancresEau.Length
                         + audio.ancresMarche.Length
                         + audio.ancresVent.Length
                         + audio.ancresCaverne.Length;
            return "AssembleurT5 + pont T5 (carte " + carteId
                   + ") + fenêtres U/P + DirecteurAudioT5 ("
                   + ancres + " ancre(s) émetteur réelle(s))";
        }

        /// <summary>Scène d'accueil neuve : AccueilT5 pose la
        /// cinématique T5 et ses hooks sauvegarde.</summary>
        public static string PoserAccueil()
        {
            var racine = OutilsPoseT1.RacineFraiche(null,
                                                    NomRacineAccueil);
            var go = new GameObject(
                "T5 — Accueil (cinématique → menu → sélection)");
            go.transform.SetParent(racine.transform, false);
            go.AddComponent<AccueilT5>();
            // Caméra + AudioListener : sans eux la cinématique est
            // muette et Unity spamme « no audio listeners » en Play
            // (tournee T5 2026-12-16). Canvas en overlay par-dessus.
            var camGo = new GameObject("Caméra accueil T5");
            camGo.transform.SetParent(racine.transform, false);
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.04f, 0.03f);
            camGo.AddComponent<AudioListener>();
            return "AccueilT5 (cinématique existante, sélection "
                   + "simpliste, ville " + AccueilT5.SceneVille + ")";
        }

        static Transform[] AncresParNom(params string[] fragments)
        {
            var liste = new List<Transform>();
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
            {
                // Un portail/spawn n'est jamais une source sonore
                // (portail_interieur_forge/spawn_devant_forge
                // empilaient amb_forge sur la porte, 2026-12-16).
                if (a.Nom.StartsWith("portail_")
                    || a.Nom.StartsWith("spawn_")) continue;
                foreach (string f in fragments)
                    if (a.Nom.IndexOf(f,
                            System.StringComparison.OrdinalIgnoreCase)
                        >= 0)
                    { liste.Add(a.transform); break; }
            }
            return liste.ToArray();
        }
    }
}
