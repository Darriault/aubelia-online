// Aubelia Online — Port complet T2, lot Physique/Elements/Son.
// Validation editeur (menu Aubelia) a lancer sur le PC de Dave au premier
// import T2 : carte audio 78 clips reels, gates niveau 8, segments de
// riviere, couloirs de vent, presets objets/surfaces, budgets scene.
// Unity absent de la VM : jamais execute ici, aucun Play pretendu.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Aubelia.Audio;

namespace Aubelia.PortComplet.PhysiqueAudio.T2.Editor
{
    public static class ValiderT2PhysiqueSon
    {
        [MenuItem("Aubelia/Port complet/T2 Valider physique-elements-son")]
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
            if (CarteEvenementsAudioAubelia.RegistreClips.Count != 78)
                problemes.Add("Registre audio " +
                    CarteEvenementsAudioAubelia.RegistreClips.Count +
                    " clips au lieu de 78 (banque existante T2 + Art P1).");

            // 2. Gates T2 : flags exacts du catalogue Godot, niveau 8.
            problemes.AddRange(GatesElementairesT2.VerifierCatalogue());
            foreach (var gate in GatesElementairesT2.Toutes)
            {
                var definition = ElementsAccordagesAubelia.DefinitionDe(gate.Type);
                if (!GatesElementairesT2.PeutOuvrir(gate, 8, 2,
                        definition.AccordageRequis, out string raison))
                    problemes.Add(gate.Flag + " refuse au niveau 8/palier 2 : " + raison);
                if (GatesElementairesT2.PeutOuvrir(gate, 7, 2,
                        definition.AccordageRequis, out _))
                    problemes.Add(gate.Flag + " accepte avant niveau 8 (illogique).");
            }
            foreach (var porte in Object.FindObjectsByType<PorteElementaireAubelia>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var gate = GatesElementairesT2.De(porte.Flag);
                if (gate != null)
                    problemes.AddRange(GatesElementairesT2.VerifierEtapes(porte, gate));
            }

            // 3. Riviere / falaises posees en scene.
            foreach (var riviere in Object.FindObjectsByType<RiviereForetT2>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                problemes.AddRange(riviere.VerifierSegments());
            foreach (var falaises in Object.FindObjectsByType<FalaisesT2>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                problemes.AddRange(falaises.VerifierCouloirs());

            // 4. Surfaces T2 : pas reel ou repli nomme, jamais manquant.
            foreach (var s in CatalogueSurfacesT2.Toutes)
            {
                var ev = CarteEvenementsAudioAubelia.Trouver(s.EvenementPas);
                if (ev == null || ev.Clips.Length == 0)
                    problemes.Add("Surface " + s.Libelle + " : pas sans clip reel (" +
                                  s.EvenementPas + ").");
            }

            // 5. Objets T2 : masses/frictions/flottabilite logiques.
            foreach (var p in CatalogueObjetsPhysiquesT2.Tous)
            {
                if (p.Poussable && p.MasseKg <= 0f)
                    problemes.Add(p.Libelle + " : masse poussable nulle.");
                if (p.FrictionDynamique < 0f || p.FrictionDynamique > 1f)
                    problemes.Add(p.Libelle + " : friction hors 0..1.");
                if (p.Rebond > 0.15f)
                    problemes.Add(p.Libelle + " : rebond trop eleve.");
            }
            var tronc = CatalogueObjetsPhysiquesT2.De(TypeObjetT2.TroncFlottant);
            if (tronc.MasseKg >= 1000f * tronc.VolumeDeplaceM3)
                problemes.Add("Tronc flottant coule (masse/volume illogiques).");
            var rocher = CatalogueObjetsPhysiquesT2.De(TypeObjetT2.RocherEboulis);
            if (rocher.MasseKg < 1000f * rocher.VolumeDeplaceM3)
                problemes.Add("Rocher d'eboulis flotte (illogique).");

            // 6. Budgets perf de la scene ouverte (zone foret par defaut).
            problemes.AddRange(BudgetsPerfT2.VerifierScene(ZoneT2.Foret));

            foreach (var silencieux in DirecteurAudioT2.SilencieuxT2())
                Debug.Log("[T2/Audio] Silencieux assume : " + silencieux);

            if (problemes.Count == 0)
                Debug.Log("[T2] Validation physique/elements/son : OK (statique, " +
                          "verdict ressenti en Play sur ce PC).");
            else
                foreach (var p in problemes)
                    Debug.LogWarning("[T2] " + p);
        }
    }
}
