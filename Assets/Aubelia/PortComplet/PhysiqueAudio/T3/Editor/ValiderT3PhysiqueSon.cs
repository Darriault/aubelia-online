// Aubelia Online — Port complet T3, lot Physique/Son (Mines).
// Validation editeur (menu Aubelia) a lancer sur le PC de Dave au
// premier import T3 : etages 1-50 et boss-gates, carte audio 62 clips
// reels, surfaces/objets mines, composants poses en scene, budgets
// par etage. Unity absent de la VM : jamais execute ici, aucun Play.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Aubelia.Audio;

namespace Aubelia.PortComplet.PhysiqueAudio.T3.Editor
{
    public static class ValiderT3PhysiqueSon
    {
        [MenuItem("Aubelia/Port complet/T3 Valider physique-son mines")]
        public static void Valider()
        {
            var problemes = new List<string>();

            // 1. Etages 1-50, boss-gates 10/20/30/40/50, descente logique.
            problemes.AddRange(EtagesMinesT3.VerifierCatalogue());
            if (EtagesMinesT3.PeutDescendre(10, _ => false, out _))
                problemes.Add("Descente 10->11 sans boss vaincu (illogique).");
            if (!EtagesMinesT3.PeutDescendre(10,
                    f => f == "mines_boss_10_vaincu", out string raison))
                problemes.Add("Descente 10->11 refusee boss vaincu : " + raison);
            if (!EtagesMinesT3.PeutDescendre(9, _ => false, out raison))
                problemes.Add("Descente 9->10 refusee sans raison : " + raison);
            if (EtagesMinesT3.PeutDescendre(50, _ => true, out _))
                problemes.Add("Descente au-dela de 50 acceptee (illogique).");

            // 2. Materiaux par etage = ids forge exacts.
            if (RecolteFilonT3.MateriauPourEtage(TypeFilonT3.Minerai, 4)
                    != "minerai_fer")
                problemes.Add("Filon etage 4 != minerai_fer (source forge).");
            if (RecolteFilonT3.MateriauPourEtage(TypeFilonT3.Minerai, 25)
                    != "minerai_adamantite")
                problemes.Add("Filon etage 25 != minerai_adamantite.");
            if (RecolteFilonT3.MateriauPourEtage(TypeFilonT3.Cristal, 45)
                    != "coeur_etoile")
                problemes.Add("Cristal etage 45 != coeur_etoile.");

            // 3. Carte audio : 62 clips reels, nappe mines manquante assumee.
            // Éditeur : jamais AubeliaAudio.Engine (DontDestroyOnLoad
            // interdit hors Play, crash prouvé 2026-12-16) ; les clips
            // réels se vérifient dans Resources/AubeliaAudio.
            var nomsClips = new System.Collections.Generic.HashSet<string>();
            foreach (var clip in Resources.LoadAll<AudioClip>("AubeliaAudio"))
                nomsClips.Add(clip.name);
            problemes.AddRange(CarteEvenementsAudioAubelia.Verifier(
                nom => nomsClips.Contains(nom)));
            if (CarteEvenementsAudioAubelia.RegistreClips.Count != 78)
                problemes.Add("Registre audio " +
                    CarteEvenementsAudioAubelia.RegistreClips.Count +
                    " clips au lieu de 78 (banque existante T3).");
            // nappe/mines = amb_caverne reel licencie (CREDITS-AUDIO,
            // mentos987) : presente dans les 78 clips, rien a signaler.
            var nappe = CarteEvenementsAudioAubelia.Trouver("nappe/mines");
            if (nappe == null || nappe.Clips.Length == 0)
                problemes.Add("nappe/mines sans clip reel (amb_caverne).");

            // 4. Surfaces T3 : pas reel ou repli nomme, jamais manquant.
            foreach (var s in CatalogueSurfacesT3.Toutes)
            {
                var ev = CarteEvenementsAudioAubelia.Trouver(s.EvenementPas);
                if (ev == null || ev.Clips.Length == 0)
                    problemes.Add("Surface " + s.Libelle + " : pas sans clip reel (" +
                                  s.EvenementPas + ").");
            }
            if (CatalogueSurfacesT3.Proprietes(SurfaceT3.Lave).degatsParSeconde
                    != 18f)
                problemes.Add("Lave != 18 PV/s (moteur existant modifie ?).");
            if (!CatalogueSurfacesT3.Proprietes(SurfaceT3.GlaceSouterraine)
                    .glissant)
                problemes.Add("Glace souterraine non glissante (illogique).");

            // 5. Objets T3 : masses/frictions/flottabilite logiques.
            foreach (var p in CatalogueObjetsPhysiquesT3.Tous)
            {
                if (p.Poussable && p.MasseKg <= 0f)
                    problemes.Add(p.Libelle + " : masse poussable nulle.");
                if (p.FrictionDynamique < 0f || p.FrictionDynamique > 1f)
                    problemes.Add(p.Libelle + " : friction hors 0..1.");
                if (p.Rebond > 0.15f)
                    problemes.Add(p.Libelle + " : rebond trop eleve.");
            }
            var charge = CatalogueObjetsPhysiquesT3.De(
                TypeObjetT3.WagonnetCharge);
            if (charge.MasseKg <= CatalogueObjetsPhysiquesT3.De(
                    TypeObjetT3.WagonnetVide).MasseKg)
                problemes.Add("Wagonnet charge pas plus lourd que vide.");
            var rocher = CatalogueObjetsPhysiquesT3.De(TypeObjetT3.RocherEboulis);
            if (rocher.MasseKg < 1000f * rocher.VolumeDeplaceM3)
                problemes.Add("Rocher d'eboulis flotte (illogique).");

            // 6. Composants poses dans la scene ouverte.
            foreach (var e in Object.FindObjectsByType<EboulisMinesT3>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                problemes.AddRange(e.Verifier());
            foreach (var w in Object.FindObjectsByType<WagonnetRailsT3>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                problemes.AddRange(w.Verifier());
            foreach (var a in Object.FindObjectsByType<AscenseurPhysiqueMinesT3>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                problemes.AddRange(a.Verifier());
            foreach (var p in Object.FindObjectsByType<PorteBossGateT3>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                problemes.AddRange(p.Verifier());
            foreach (var z in Object.FindObjectsByType<ZonesElementairesMinesT3>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                problemes.AddRange(z.Verifier());
            foreach (var f in Object.FindObjectsByType<RecolteFilonT3>(
                         FindObjectsInactive.Include, FindObjectsSortMode.None))
                problemes.AddRange(f.Verifier());

            // 7. Budgets perf par etage, seulement en scene Mines
            // (en ville, les compteurs donnaient la ville entiere).
            string nomScene = UnityEngine.SceneManagement.SceneManager
                .GetActiveScene().name;
            if (nomScene.StartsWith("T3Mines"))
            {
                int debut = nomScene.Contains("41_50") ? 41
                    : nomScene.Contains("31_40") ? 31
                    : nomScene.Contains("21_30") ? 21
                    : nomScene.Contains("11_20") ? 11 : 1;
                problemes.AddRange(BudgetsPerfT3.VerifierScene(debut));
                problemes.AddRange(BudgetsPerfT3.VerifierScene(debut + 4));
                problemes.AddRange(BudgetsPerfT3.VerifierScene(debut + 9));
            }

            foreach (var silencieux in DirecteurAudioT3.SilencieuxT3())
                Debug.Log("[T3/Audio] Silencieux assume : " + silencieux);

            if (problemes.Count == 0)
                Debug.Log("[T3] Validation physique/son mines : OK (statique, " +
                          "verdict ressenti en Play sur ce PC).");
            else
                foreach (var p in problemes)
                    Debug.LogWarning("[T3] " + p);
        }
    }
}
