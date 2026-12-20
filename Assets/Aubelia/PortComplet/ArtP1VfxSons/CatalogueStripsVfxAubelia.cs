// Aubelia Online — Art P1 VFX + sons de sorts (15 dec. 2026).
// Catalogue des strips pixel Godot REELLEMENT portes en Unity :
// classes de debut (sans classe + ecuyer/chasseur/runiste/pelerin,
// actifs + ultimes niveau 10), attaque de base (combo 1-3, impacts
// novice/ecuyer), provocation_marque, + enduction_de_braise deja en
// place (28 strips / 300 frames, manifeste-strips-debut.json), puis
// suite evolutions du 15 dec. au soir : garde-brume, lame des
// cendres, pisteur, fauconnier, geomancien, tisseur, veilleur,
// passeur (40 sorts, 26 avec couches back/front, 552 frames dont
// les 6 d'enduction deja presentes, manifeste-strips-evolutions.json).
// Total : 68 slugs / 852 frames dans Resources/AubeliaPerso/fx
// (frame 128 collee au centre d'un canvas 256, aucun pixel retouche),
// soit les 142 fichiers strips Godot couches comprises. Aucun sort
// actif/ultime du catalogue ne garde de repli : ce catalogue ne
// pretend jamais qu'un strip absent existe.
//
// Regles de placement Dave (14 dec. 2026) portees ici :
// - offensif a cible : effet d'arme sur le lanceur, impact centre
//   sur le TORSE du monstre (jamais un gros effet devant le lanceur) ;
// - projectile parti de l'arme, jamais du ciel ;
// - self/zone avec couches back/front : ellipse plate au sol,
//   personnage centre dedans, bottes entierement visibles par-dessus,
//   bord nord derriere les jambes, bord sud devant sous les semelles,
//   rien qui monte le long du corps, aucun squash (la forme au sol
//   vient de l'art) ;
// - dash : trainee derriere, opposee a la direction, horizontale ;
// - marque au-dessus de la tete : visage degage.
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay;

namespace Aubelia.PortComplet.ArtP1VfxSons
{
    public static class CatalogueStripsVfxAubelia
    {
        // Strips portes (slug = nom Resources/AubeliaPerso/fx/<slug>_1..6).
        static readonly HashSet<string> Portes = new HashSet<string>
        {
            // Sans classe + ecuyer
            "petit_soin", "frappe_maladroite", "frappe_franche",
            "provocation_du_chemin", "pas_d_arme", "garde_levee",
            "serment_du_premier_pas",
            // Chasseur
            "tir_double", "piege_de_ronce", "recul_vif",
            "marque_de_proie", "pluie_de_fleches_des_champs",
            // Runiste
            "eclat_runique", "cercle_de_garde", "mur_elementaire",
            "detonation_de_rune", "grande_inscription",
            // Pelerin
            "lumiere_douce", "benediction_du_chemin", "cercle_de_repos",
            "renvoi_des_maux", "aube_partagee",
            // Attaque de base + marque de provocation
            "attaque_combo_1", "attaque_combo_2", "attaque_combo_3",
            "impact_novice", "impact_ecuyer", "provocation_marque",
            // Evolutions (suite Art P1, 15 dec. au soir)
            // Garde-Brume
            "mur_de_brume", "bouclier_d_aube_pale", "ancre_de_garde",
            "riposte_blanche", "forteresse_blanche",
            // Lame des Cendres (enduction deja en Unity avant le lot)
            "pas_de_cendre", "laceration_vive", "enduction_de_braise",
            "danse_d_esquive", "danse_des_braises",
            // Pisteur Sylvestre
            "collet_de_seve", "spores_endormantes",
            "appel_du_sous_bois", "camouflage_de_feuilles",
            "foret_qui_se_referme",
            // Fauconnier des Falaises
            "plongeon_du_faucon", "tir_de_corniche", "bourrasque",
            "oeil_du_rapace", "chute_du_ciel",
            // Geomancien des Profondeurs
            "piliers_de_pierre", "pluie_de_rocs", "faille_lente",
            "peau_de_cristal", "eveil_de_la_montagne",
            // Tisseur d'Echos
            "vortex_de_rosee", "tonnerre_en_retour",
            "double_inscription", "silence_tisse", "choeur_des_echos",
            // Veilleur d'Aube
            "rayon_d_aube", "egide_solaire", "croix_de_lumiere",
            "reveil", "lever_du_jour",
            // Passeur d'Ombres
            "lame_de_brume", "pas_d_ombre", "voile_de_silence",
            "marque_du_passeur", "traversee_des_ombres",
        };

        // Couches back/front portees (ellipse au sol bottes visibles).
        static readonly HashSet<string> AvecCouches = new HashSet<string>
        {
            // Debut (11)
            "petit_soin", "provocation_du_chemin",
            "serment_du_premier_pas", "piege_de_ronce",
            "pluie_de_fleches_des_champs", "cercle_de_garde",
            "grande_inscription", "benediction_du_chemin",
            "cercle_de_repos", "renvoi_des_maux", "aube_partagee",
            // Evolutions (26) : ellipse au sol bottes visibles,
            // marque_du_passeur comprise (lanterne + ombre au sol
            // autour de la cible, centre degage).
            "mur_de_brume", "ancre_de_garde", "forteresse_blanche",
            "pas_de_cendre", "danse_des_braises",
            "collet_de_seve", "spores_endormantes",
            "appel_du_sous_bois", "foret_qui_se_referme",
            "chute_du_ciel",
            "piliers_de_pierre", "pluie_de_rocs", "faille_lente",
            "peau_de_cristal", "eveil_de_la_montagne",
            "vortex_de_rosee", "double_inscription", "silence_tisse",
            "choeur_des_echos",
            "egide_solaire", "croix_de_lumiere", "reveil",
            "lever_du_jour",
            "pas_d_ombre", "voile_de_silence", "marque_du_passeur",
        };

        public static int NombreStripsPortes => Portes.Count;
        public static int NombreAvecCouches => AvecCouches.Count;

        public static bool EstPorte(string slug) =>
            slug != null && Portes.Contains(slug);

        public static bool ACouchesBackFront(string slug) =>
            slug != null && AvecCouches.Contains(slug);

        /// <summary>
        /// Strip a jouer pour un sort : son propre strip Godot s'il est
        /// porte, sinon le repli nomme du presentateur appelant.
        /// </summary>
        public static string StripPour(SortDef sort, string repli)
        {
            if (sort == null) return repli;
            return EstPorte(sort.slug) ? sort.slug : repli;
        }

        // Calibration Godot -> Unity : corps joueur 127 px = 1,8 m
        // (DirectionalSpriteAnimator), cellule strip 128 px = 1 m a
        // l'echelle 1 (canvas 256, PPU 128). Echelle Unity =
        // pixelEchelle * 128 * 1,8 / 127 ~= pixelEchelle * 1,815,
        // pour garder la taille relative au personnage validee en GIF.
        public const float FacteurEchelle = 1.815f;
        public const float MetresParPixelGodot = 1.8f / 127f;

        public static float EchelleUnity(SortDef sort)
        {
            float e = sort != null && sort.pixelEchelle > 0f
                ? sort.pixelEchelle : 0.55f;
            return e * FacteurEchelle;
        }

        /// <summary>Duree d'une frame : pixelDuree Godot / 6 frames.</summary>
        public static float DureeFrame(SortDef sort)
        {
            float d = sort != null && sort.pixelDuree > 0f
                ? sort.pixelDuree : 0.5f;
            return d / 6f;
        }

        /// <summary>
        /// Hauteur du centre du strip au-dessus du sol pour une ellipse
        /// back/front : y_off Godot (centre ellipse cellule y=88,
        /// y_off 24 = 88-64) converti en metres, a l'echelle du sort.
        /// Le bord sud (front) tombe sous les semelles, le bord nord
        /// (back) derriere les jambes : bottes visibles, jamais enterre.
        /// </summary>
        public static float HauteurCentreEllipse(SortDef sort)
        {
            float yOff = sort != null && sort.pixelYOffset > 0f
                ? sort.pixelYOffset : 24f;
            float e = sort != null && sort.pixelEchelle > 0f
                ? sort.pixelEchelle : 0.72f;
            return yOff * e * MetresParPixelGodot;
        }

        /// <summary>
        /// Marque au-dessus de la tete (marque_de_proie y_off 86,
        /// provocation_marque y_off 150) : hauteur au-dessus des pieds
        /// de la cible, visage degage. 0 si le sort n'est pas une marque.
        /// </summary>
        public static float HauteurMarque(SortDef sort)
        {
            if (sort == null) return 0f;
            if (sort.slug == "marque_de_proie") return 1.95f;
            if (sort.slug == "provocation_marque") return 2.05f;
            return 0f;
        }

        /// <summary>
        /// Verification statique du catalogue (editeur/validateur) :
        /// comptes attendus, couches incluses dans les portes.
        /// </summary>
        public static List<string> Verifier()
        {
            var problemes = new List<string>();
            if (Portes.Count != 68)
                problemes.Add("Strips portes " + Portes.Count +
                              " au lieu de 68 (28 debut + 40 evolutions).");
            if (AvecCouches.Count != 37)
                problemes.Add("Strips back/front " + AvecCouches.Count +
                              " au lieu de 37 (11 debut + 26 evolutions).");
            foreach (var slug in AvecCouches)
                if (!Portes.Contains(slug))
                    problemes.Add(slug + " : couches sans strip porte.");
            return problemes;
        }
    }
}
