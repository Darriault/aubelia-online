// Aubelia Online — T5 Intégration finale, validation éditeur
// (2026-12-15, local). Menu Aubelia > T5 > Valider l'intégration
// T5 (jeu complet) : cohérence des registres des 4 lots T5
// (16 voies, 8 ultimes éveillés, 7 quêtes d'éveil, 18 contrats
// journal + 12 contrats panneau, paliers alignés éveil complet,
// crédits audio, préréglages monotones), racine T5 de la scène
// ouverte, BuildSettings (accueil en tête, 29 scènes de jeu
// dont 2 intérieurs Art P2, intégration art).
// À exécuter sur le PC de Dave après le builder ; Unity absent de
// la VM, rien n'est prétendu exécuté ici.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T5Combat;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using Aubelia.PortComplet.Monde.T5;
using Aubelia.PortComplet.PhysiqueAudio.T5;

namespace Aubelia.PortComplet.IntegrationT5.Editor
{
    public static class ValiderIntegrationT5
    {
        [MenuItem("Aubelia/T5/Valider l'intégration T5 (jeu complet)")]
        public static void Valider()
        {
            var erreurs = new List<string>();
            var infos = new List<string>();

            // Éveil combat : 16 voies, 8 ultimes, 2 par évolution.
            if (CatalogueEveilT5.Voies.Length != 16)
                erreurs.Add("Voies d'éveil : "
                            + CatalogueEveilT5.Voies.Length
                            + " (16 attendues).");
            if (CatalogueEveilT5.Ultimes.Length != 8)
                erreurs.Add("Ultimes éveillés : "
                            + CatalogueEveilT5.Ultimes.Length
                            + " (8 attendus).");
            var parClasse = new Dictionary<string, int>();
            foreach (var v in CatalogueEveilT5.Voies)
                parClasse[v.ClasseEvolutionId] =
                    parClasse.TryGetValue(v.ClasseEvolutionId,
                                          out int n) ? n + 1 : 1;
            foreach (var kv in parClasse)
                if (kv.Value != 2)
                    erreurs.Add("Voies " + kv.Key + " : " + kv.Value
                                + " (2 attendues).");
            infos.Add(parClasse.Count + " évolutions × 2 voies");

            // Éveil quête : 7 quêtes, drapeaux alignés combat.
            if (DefinitionsEndgameT5.Eveil.Length != 7)
                erreurs.Add("Quêtes d'éveil : "
                            + DefinitionsEndgameT5.Eveil.Length
                            + " (7 attendues).");
            bool complet = false;
            foreach (var q in DefinitionsEndgameT5.Eveil)
                if (q.DeblocageId
                    == DefinitionsEndgameT5.DeblocageEveilComplet)
                    complet = true;
            if (!complet)
                erreurs.Add("Drapeau eveil_complet absent de la "
                            + "chaîne d'éveil (alignement voie).");
            if (DefinitionsEndgameT5.Contrats.Length != 18)
                erreurs.Add("Contrats journal : "
                            + DefinitionsEndgameT5.Contrats.Length
                            + " (18 attendus).");
            if (CatalogueContratsT5.Contrats.Length != 12)
                erreurs.Add("Contrats panneau : "
                            + CatalogueContratsT5.Contrats.Length
                            + " (12 attendus).");
            var palier3 = CatalogueContratsT5.Palier(3);
            if (palier3 == null || !palier3.ExigeEveil)
                erreurs.Add("Palier 3 Éveil sans ExigeEveil "
                            + "(alignement éveil complet).");

            // Crédits audio : texte complet CC BY/CC0 présent.
            string credits = CreditsAudioT5.TexteCreditsJeu();
            if (!credits.Contains("Kevin MacLeod")
                || !credits.Contains("CC BY"))
                erreurs.Add("Crédits audio incomplets (CC BY "
                            + "obligatoire).");
            infos.Add(CreditsAudioT5.ClipsAttendus + " clips réels, "
                      + "crédits CC BY/CC0");

            // Préréglages : monotonie ombres Faible→Ultra.
            var tous = PrereglagesGraphiquesT5.Tous;
            for (int i = 1; i < tous.Length; i++)
                if (tous[i].OmbresDistanceM
                    < tous[i - 1].OmbresDistanceM)
                    erreurs.Add("Préréglages non monotones : "
                                + tous[i].Nom + ".");
            infos.Add("préréglages " + tous.Length
                      + ", défaut Moyen RTX 3050");

            // Scène ouverte : racine T5 si scène de jeu/accueil.
            var racine = GameObject.Find(PoseSystemesT5.NomRacine);
            var accueil = GameObject.Find(
                PoseSystemesT5.NomRacineAccueil);
            infos.Add("scène ouverte : racine T5 "
                      + (racine != null ? "présente"
                         : accueil != null ? "accueil présent"
                         : "absente (builder à lancer)"));

            // BuildSettings : accueil en tête.
            var scenes = EditorBuildSettings.scenes;
            if (scenes.Length == 0
                || scenes[0].path
                   != ConstruireJeuCompletT5.CheminSceneAccueil)
                erreurs.Add("BuildSettings : l'accueil T5 n'est pas "
                            + "la première scène (builder à lancer).");
            // Intérieurs Art P2 aux BuildSettings (intégration art).
            foreach (string interieur in new[] {
                         IntegrationArt.PortailsInterieursArt
                             .CheminSceneAuberge,
                         IntegrationArt.PortailsInterieursArt
                             .CheminSceneForge,
                         IntegrationArt.PortailsInterieursArt
                             .CheminSceneTaverne,
                         IntegrationArt.PortailsInterieursArt
                             .CheminSceneMusee,
                         IntegrationArt.PortailsInterieursArt
                             .CheminSceneMairie,
                         IntegrationArt.PortailsInterieursArt
                             .CheminSceneMaison })
            {
                bool presente = false;
                foreach (var s in scenes)
                    if (s.path == interieur && s.enabled)
                        presente = true;
                if (!presente)
                    erreurs.Add("BuildSettings : intérieur absent "
                                + interieur + " (builder jeu complet "
                                + "à relancer).");
            }
            infos.Add("BuildSettings : " + scenes.Length
                      + " scène(s), intérieurs Art P2 inclus");

            string bilan = string.Join(" | ", infos.ToArray());
            if (erreurs.Count == 0)
                Debug.Log("[T5/Intégration] Validation OK : " + bilan
                          + ". Aucun Play prétendu : verdict moteur "
                          + "sur ce PC après verdicts T1-T4.");
            else
                Debug.LogError("[T5/Intégration] "
                               + erreurs.Count + " erreur(s) : "
                               + string.Join(" ", erreurs.ToArray())
                               + " (" + bilan + ")");
        }
    }
}
