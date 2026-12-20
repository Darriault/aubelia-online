// Aubelia Online — Port complet T1, lot Physique/Elements/Son.
// Validation editeur (menu Aubelia) a lancer sur le PC de Dave au premier
// import : carte audio reelle, presets objets/surfaces, hooks elements,
// budgets scene. Unity absent de la VM : jamais execute ici, aucun Play
// pretendu. Ne modifie ni scene ni placements.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Aubelia.Audio;

namespace Aubelia.PortComplet.PhysiqueAudio.T1.Editor
{
    public static class ValiderT1PhysiqueSon
    {
        [MenuItem("Aubelia/Port complet/T1 Valider physique-objets-son")]
        public static void Valider()
        {
            var problemes = new List<string>();

            // 1. Carte audio : 78 clips reels presents, aucun synthetise.
            // Editeur : jamais AubeliaAudio.Engine (DontDestroyOnLoad
            // hors Play, crash prouve 2026-12-16) ; clips verifies
            // dans Resources/AubeliaAudio, comme ValiderT3.
            var nomsClips = new HashSet<string>();
            foreach (var clip in Resources.LoadAll<AudioClip>("AubeliaAudio"))
                nomsClips.Add(clip.name);
            problemes.AddRange(CarteEvenementsAudioAubelia.Verifier(
                nom => nomsClips.Contains(nom)));

            // 2. Presets objets : masses/frictions logiques.
            foreach (var p in CatalogueObjetsPhysiquesT1.Tous)
            {
                if (p.Poussable && (p.MasseKg <= 0f || p.MasseKg > 90f))
                    problemes.Add(p.Libelle + " : masse poussable illogique " + p.MasseKg);
                if (p.FrictionDynamique < 0f || p.FrictionDynamique > 1f)
                    problemes.Add(p.Libelle + " : friction hors 0..1");
                if (p.Rebond > 0.2f)
                    problemes.Add(p.Libelle + " : rebond trop eleve pour bois/pierre");
            }

            // 3. Surfaces : evenement pas reel ou repli nomme, jamais manquant.
            foreach (var s in CatalogueSurfacesT1.Toutes)
            {
                var ev = CarteEvenementsAudioAubelia.Trouver(s.EvenementPas);
                if (ev == null || ev.Clips.Length == 0)
                    problemes.Add("Surface " + s.Libelle + " : pas sans clip reel (" +
                                  s.EvenementPas + ")");
            }

            // 4. Elements niveau 8 : diagnostic coherent.
            if (!PreparationElementsT1.AccordagePret(8, 2, AccordageAubelia.Braise,
                    out string raisonOk))
                problemes.Add("Accordage braise niv.8/palier2 refuse : " + raisonOk);
            if (PreparationElementsT1.AccordagePret(7, 2, AccordageAubelia.Braise,
                    out _))
                problemes.Add("Accordage accepte avant niveau 8 (illogique).");

            // 5. Fontaine(s) de la scene ouverte, si presentes.
            foreach (var fontaine in Object.FindObjectsByType<Aubelia.Fontaine.FontaineEau>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                problemes.AddRange(FontaineT1.Verifier(fontaine));

            // 6. Budgets perf de la scene ouverte.
            problemes.AddRange(BudgetsPerfT1.VerifierScene());

            foreach (var silencieux in DirecteurAudioT1.EvenementsSilencieux())
                Debug.Log("[T1/Audio] Silencieux assume : " + silencieux);

            if (problemes.Count == 0)
                Debug.Log("[T1] Validation physique/objets/son : OK (statique, " +
                          "verdict ressenti en Play sur ce PC).");
            else
                foreach (var p in problemes)
                    Debug.LogWarning("[T1] " + p);
        }
    }
}
