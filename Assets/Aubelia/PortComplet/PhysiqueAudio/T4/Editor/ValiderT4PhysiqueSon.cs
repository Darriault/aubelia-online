// Aubelia Online — Port complet T4, lot Physique/Elements/Son.
// Validation editeur (menu Aubelia) a lancer sur le PC de Dave au
// premier import T4 : cartes 6+12, gates d'accordage, puzzles
// multi-elements, carte audio 78 clips reels, surfaces/objets
// villages, composants poses en scene, budgets par carte.
// Unity absent de la VM : jamais execute ici, aucun Play.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T4.Editor
{
    public static class ValiderT4PhysiqueSon
    {
        [MenuItem("Aubelia/Port complet/T4 Valider physique-son elementaire")]
        public static void Valider()
        {
            var problemes = new List<string>();

            // 1. Cartes 6+12, chaine, gates, puzzles.
            problemes.AddRange(CartesElementairesT4.VerifierCatalogue());
            problemes.AddRange(GatesAccordageT4.VerifierCatalogue());
            problemes.AddRange(CataloguePuzzlesT4.VerifierCatalogue());
            if (GatesAccordageT4.PeutSortir("elem_hiver", _ => false, out _))
                problemes.Add("Sortie hiver sans gate glace (illogique).");
            if (!GatesAccordageT4.PeutSortir("elem_hiver",
                    f => f == "element_env_hiver_glace", out string raison))
                problemes.Add("Sortie hiver refusee gate ouverte : " + raison);
            if (!GatesAccordageT4.PeutSortir("elem_coeur", _ => false,
                    out raison))
                problemes.Add("Sortie coeur refusee sans raison : " + raison);
            var gateGlace = GatesAccordageT4.De("element_env_hiver_glace");
            if (GatesAccordageT4.PeutOuvrir(gateGlace, 20, 3,
                    AccordageAubelia.Braise, out _))
                problemes.Add("Gate glace ouverte a la braise (illogique).");
            if (!GatesAccordageT4.PeutOuvrir(gateGlace, 20, 3,
                    AccordageAubelia.Rosee, out raison))
                problemes.Add("Gate glace refusee a la rosee : " + raison);

            // 2. Carte audio : 78 clips reels, silencieux nommes.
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
                    " clips au lieu de 78 (banque existante T4 + Art P1).");
            foreach (var id in new[] { "physique/gel", "physique/brulure",
                         "sort/elementaire" })
            {
                var ev = CarteEvenementsAudioAubelia.Trouver(id);
                if (ev != null && ev.Clips.Length > 0)
                    problemes.Add(id + " a des clips : verifier qu'ils " +
                        "sont reels et licencies avant de les jouer.");
            }

            // 3. Surfaces T4 : pas reel ou repli nomme, physique logique.
            foreach (var s in CatalogueSurfacesT4.Toutes)
            {
                var ev = CarteEvenementsAudioAubelia.Trouver(s.EvenementPas);
                if (ev == null || ev.Clips.Length == 0)
                    problemes.Add("Surface " + s.Libelle +
                        " : pas sans clip reel (" + s.EvenementPas + ").");
            }
            if (CatalogueSurfacesT4.Proprietes(SurfaceT4.Lave)
                    .degatsParSeconde != 18f)
                problemes.Add("Lave != 18 PV/s (moteur existant modifie ?).");
            if (CatalogueSurfacesT4.Proprietes(SurfaceT4.CendreChaude)
                    .degatsParSeconde != 6f)
                problemes.Add("Cendre chaude != 6 PV/s.");
            if (!CatalogueSurfacesT4.Proprietes(SurfaceT4.GlaceLac).glissant)
                problemes.Add("Glace de lac non glissante (illogique).");
            if (Surfaces.De(TypeSurface.Glace).acceleration != 3.5f)
                problemes.Add("Accel glace != 3,5 (glisse ~6,6 m changee).");

            // 4. Objets villages : masses/frictions/flottabilite logiques.
            foreach (var p in CatalogueObjetsPhysiquesT4.Tous)
            {
                if (p.Poussable && p.MasseKg <= 0f)
                    problemes.Add(p.Libelle + " : masse poussable nulle.");
                if (p.FrictionDynamique < 0f || p.FrictionDynamique > 1f)
                    problemes.Add(p.Libelle + " : friction hors 0..1.");
                if (p.Rebond > 0.15f)
                    problemes.Add(p.Libelle + " : rebond trop eleve.");
            }
            var bloc = CatalogueObjetsPhysiquesT4.De(
                TypeObjetT4.BlocPierrePoussable);
            if (bloc.MasseKg < 1000f * bloc.VolumeDeplaceM3)
                problemes.Add("Bloc de pierre flotte (illogique).");
            var tronc = CatalogueObjetsPhysiquesT4.De(
                TypeObjetT4.TroncFlottant);
            if (tronc.MasseKg > 1000f * tronc.VolumeDeplaceM3)
                problemes.Add("Tronc flottant coule (illogique).");
            var rocher = CatalogueObjetsPhysiquesT4.De(
                TypeObjetT4.RocherEboulis);
            if (rocher.MasseKg <= 90f)
                problemes.Add("Rocher d'eboulis poussable a la main " +
                    "(doit rester > 90 kg).");

            // 5. Composants poses dans la scene ouverte.
            foreach (var e in Object.FindObjectsByType<
                         EnvironnementsElementairesT4>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                problemes.AddRange(e.Verifier());
            foreach (var p in Object.FindObjectsByType<
                         PuzzleMultiElementsT4>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                problemes.AddRange(p.Verifier());
            foreach (var porte in Object.FindObjectsByType<
                         PorteElementaireAubelia>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (GatesAccordageT4.De(porte.Flag) != null)
                    problemes.AddRange(GatesAccordageT4.ConfigurerPorte(
                        porte, porte.Flag));

            // 6. Budgets perf de la carte ouverte (hiver par defaut).
            problemes.AddRange(BudgetsPerfT4.VerifierScene("elem_hiver"));

            foreach (var silencieux in DirecteurAudioT4.SilencieuxT4())
                Debug.Log("[T4/Audio] Silencieux assume : " + silencieux);

            if (problemes.Count == 0)
                Debug.Log("[T4] Validation physique/son elementaire : OK " +
                    "(statique, verdict ressenti en Play sur ce PC).");
            else
                foreach (var p in problemes)
                    Debug.LogWarning("[T4] " + p);
        }
    }
}
