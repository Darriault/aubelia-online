// Aubelia Online — Port complet T5 FINAL, lot Physique/Elements/Son.
// Validation editeur (menu Aubelia) a lancer sur le PC de Dave au
// premier import T5 : audit silencieux toutes zones, replis reels
// branches, credits 78 clips verifies (Art P1), objets/pieges donjons-
// endgame, budgets finaux, composants poses en scene.
// Unity absent de la VM : jamais execute ici, aucun Play pretendu.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Aubelia.Audio;

namespace Aubelia.PortComplet.PhysiqueAudio.T5.Editor
{
    public static class ValiderT5PhysiqueSonFinal
    {
        [MenuItem("Aubelia/Port complet/T5 Valider physique-son final")]
        public static void Valider()
        {
            var problemes = new List<string>();

            // 1. Audit silencieux toutes zones + replis branches.
            problemes.AddRange(AuditEvenementsSilencieuxT5.Verifier());
            if (AuditEvenementsSilencieuxT5.Compter(
                    DispositionAudioT5.SilenceAssume) == 0)
                problemes.Add("Audit T5 sans silencieux : incomplet.");
            var sort = AuditEvenementsSilencieuxT5.De("sort/elementaire");
            if (sort == null ||
                sort.Disposition != DispositionAudioT5.DedieReel)
                problemes.Add("sort/elementaire doit etre dedie reel " +
                              "(banque de sorts CC0 Art P1 branchee).");
            var ombre = AuditEvenementsSilencieuxT5.De("sort/ombre");
            if (ombre == null ||
                ombre.Disposition != DispositionAudioT5.SilenceAssume)
                problemes.Add("sort/ombre doit rester silencieux assume " +
                              "(aucun enregistrement reel honnete).");

            // 2. Credits complets verifies (78 clips, CC BY + CC0).
            // Editeur : jamais AubeliaAudio.Engine (DontDestroyOnLoad
            // hors Play) ; clips verifies dans Resources/AubeliaAudio.
            var nomsClips = new HashSet<string>();
            foreach (var clip in Resources.LoadAll<AudioClip>("AubeliaAudio"))
                nomsClips.Add(clip.name);
            problemes.AddRange(CreditsAudioT5.Verifier(
                nom => nomsClips.Contains(nom)));

            // 3. Objets/pieges donjons-endgame, logique physique.
            problemes.AddRange(
                CatalogueObjetsPhysiquesT5.VerifierCatalogue());
            problemes.AddRange(DonjonsPhysiqueT5.VerifierCatalogue());
            foreach (var piege in Object.FindObjectsByType<PiegePhysiqueT5>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                problemes.AddRange(piege.Verifier());

            // 4. Budgets finaux + scene ouverte (donjon par defaut).
            problemes.AddRange(BudgetsAudioPhysiqueT5.VerifierCatalogue());
            problemes.AddRange(BudgetsAudioPhysiqueT5.VerifierScene(
                ContexteBudgetT5.Donjon));

            foreach (var silencieux in
                     AuditEvenementsSilencieuxT5.SilencieuxFinaux())
                Debug.Log("[T5/Audio] Silencieux assume : " + silencieux);
            foreach (var repli in
                     AuditEvenementsSilencieuxT5.ReplisBranches())
                Debug.Log("[T5/Audio] Repli reel branche : " + repli);

            if (problemes.Count == 0)
                Debug.Log("[T5] Validation physique/son final : OK " +
                          "(statique, verdict ressenti en Play sur ce PC).");
            else
                foreach (var p in problemes)
                    Debug.LogWarning("[T5] " + p);
        }
    }
}
