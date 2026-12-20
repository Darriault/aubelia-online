// Aubelia Online — Art P1 VFX + sons de sorts (15 dec. 2026).
// Validation editeur (menu Aubelia) a lancer sur le PC de Dave au
// premier import : strips portes charges depuis Resources, couches
// back/front presentes, clips sorts/arc/caverne reels charges,
// audit T5 a jour (sorts dedies, ombre silencieuse assumee).
// Unity absent de la VM : jamais execute ici, aucun Play pretendu.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.Personnage;
using Aubelia.PortComplet.PhysiqueAudio;
using Aubelia.PortComplet.PhysiqueAudio.T5;

namespace Aubelia.PortComplet.ArtP1VfxSons.Editor
{
    public static class ValiderArtP1VfxSons
    {
        [MenuItem("Aubelia/Port complet/Art P1 Valider VFX et sons de sorts")]
        public static void Valider()
        {
            var problemes = new List<string>();
            problemes.AddRange(CatalogueStripsVfxAubelia.Verifier());

            // 1. Strips portes : 6 frames chargeables par strip,
            // couches back/front comprises (852 frames au total :
            // 300 debut + 552 evolutions, enduction comprise).
            string[] strips =
            {
                "petit_soin", "frappe_maladroite", "frappe_franche",
                "provocation_du_chemin", "pas_d_arme", "garde_levee",
                "serment_du_premier_pas", "tir_double", "piege_de_ronce",
                "recul_vif", "marque_de_proie",
                "pluie_de_fleches_des_champs", "eclat_runique",
                "cercle_de_garde", "mur_elementaire",
                "detonation_de_rune", "grande_inscription",
                "lumiere_douce", "benediction_du_chemin",
                "cercle_de_repos", "renvoi_des_maux", "aube_partagee",
                "attaque_combo_1", "attaque_combo_2", "attaque_combo_3",
                "impact_novice", "impact_ecuyer", "provocation_marque",
                // Evolutions (suite Art P1, 40 sorts)
                "mur_de_brume", "bouclier_d_aube_pale", "ancre_de_garde",
                "riposte_blanche", "forteresse_blanche",
                "pas_de_cendre", "laceration_vive", "enduction_de_braise",
                "danse_d_esquive", "danse_des_braises",
                "collet_de_seve", "spores_endormantes",
                "appel_du_sous_bois", "camouflage_de_feuilles",
                "foret_qui_se_referme",
                "plongeon_du_faucon", "tir_de_corniche", "bourrasque",
                "oeil_du_rapace", "chute_du_ciel",
                "piliers_de_pierre", "pluie_de_rocs", "faille_lente",
                "peau_de_cristal", "eveil_de_la_montagne",
                "vortex_de_rosee", "tonnerre_en_retour",
                "double_inscription", "silence_tisse", "choeur_des_echos",
                "rayon_d_aube", "egide_solaire", "croix_de_lumiere",
                "reveil", "lever_du_jour",
                "lame_de_brume", "pas_d_ombre", "voile_de_silence",
                "marque_du_passeur", "traversee_des_ombres",
            };
            int frames = 0;
            foreach (var slug in strips)
            {
                var f = SpellFx.Strip(slug);
                frames += f.Length;
                if (f.Length != 6)
                    problemes.Add(slug + " : " + f.Length +
                                  " frames au lieu de 6.");
                if (CatalogueStripsVfxAubelia.ACouchesBackFront(slug))
                    foreach (var couche in new[] { "_back", "_front" })
                    {
                        var fc = SpellFx.Strip(slug + couche);
                        frames += fc.Length;
                        if (fc.Length != 6)
                            problemes.Add(slug + couche + " : " +
                                          fc.Length +
                                          " frames au lieu de 6.");
                    }
            }
            if (frames != 852)
                problemes.Add("Frames strips chargees " + frames +
                              " au lieu de 852 (300 debut + 552 evolutions).");

            // 2. Sons reels sorts/arc/caverne charges + credits.
            // Editeur : jamais AubeliaAudio.Engine (DontDestroyOnLoad
            // hors Play) ; clips verifies dans Resources/AubeliaAudio.
            var nomsClips = new System.Collections.Generic.HashSet<string>();
            foreach (var c in Resources.LoadAll<AudioClip>("AubeliaAudio"))
                nomsClips.Add(c.name);
            foreach (var clip in new[]
                     {
                         "cbt_arc_1", "cbt_arc_2", "sort_feu",
                         "sort_glace", "sort_foudre", "sort_terre",
                         "sort_eau", "sort_vent", "sort_nature",
                         "sort_soin", "sort_lumiere", "sort_bouclier",
                         "sort_rune", "sort_ultime", "sort_echo",
                         "amb_caverne",
                     })
                if (!nomsClips.Contains(clip))
                    problemes.Add("Clip reel introuvable : " + clip);
            problemes.AddRange(CreditsAudioT5.Verifier(
                nom => nomsClips.Contains(nom)));

            // 3. Audit T5 branche : sorts/arc/caverne dedies reels,
            // ombre silencieuse assumee, aucun repli deguise.
            problemes.AddRange(AuditEvenementsSilencieuxT5.Verifier());
            foreach (var id in new[]
                     { "sort/elementaire", "combat/arc",
                       "mines/nappe-caverne", "crypte/nappe-gouttes-echo" })
            {
                var e = AuditEvenementsSilencieuxT5.De(id);
                if (e == null ||
                    e.Disposition != DispositionAudioT5.DedieReel)
                    problemes.Add(id + " doit etre dedie reel (Art P1).");
            }
            var ombre = AuditEvenementsSilencieuxT5.De("sort/ombre");
            if (ombre == null ||
                ombre.Disposition != DispositionAudioT5.SilenceAssume)
                problemes.Add("sort/ombre doit rester silencieux assume.");
            foreach (var ev in new[]
                     { "sort/feu", "sort/glace", "sort/foudre",
                       "sort/terre", "sort/eau", "sort/vent",
                       "sort/nature", "sort/soin", "sort/lumiere",
                       "sort/bouclier", "sort/rune", "sort/ultime",
                       "sort/echo", "combat/arc", "nappe/mines" })
            {
                var e = CarteEvenementsAudioAubelia.Trouver(ev);
                if (e == null || e.Clips.Length == 0 ||
                    e.Etat == EtatEvenementAudioAubelia.ManquantAEnregistrer)
                    problemes.Add("Evenement reel absent : " + ev);
            }

            if (problemes.Count == 0)
                Debug.Log("[ArtP1] VFX + sons de sorts : validation OK " +
                          "(68 strips, 852 frames, 78 clips reels, " +
                          "ombre silencieuse assumee).");
            else
                foreach (var p in problemes)
                    Debug.LogError("[ArtP1] " + p);
        }
    }
}
