// Aubelia Online — Port complet T4, lot Physique/Elements/Son.
// Surfaces des cartes elementaires : physique personnage (TypeSurface
// existant), friction objet, pas reel de la carte audio. Glace =
// vraie glisse, lave 18 PV/s, cendre chaude 6 PV/s, tourbe boueuse
// lente, neige qui enfonce. Replis de pas nommes (aucun pas
// glace/neige/boue dedie dans les 62 clips reels, jamais synthetise).
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T4
{
    public enum SurfaceT4
    {
        GlaceLac, NeigeGivre, Lave, CrouteRefroidie, CendreChaude,
        TourbeBoueuse, SeveCollante, RocheCime, GravierCarriere,
        HerbeAube, DalleSanctuaire, PlanchesVillage, SableCendre,
        EauPeuProfonde
    }

    [System.Serializable]
    public sealed class DefinitionSurfaceT4
    {
        public SurfaceT4 Surface;
        public string Libelle;
        public string OuT4;
        public TypeSurface Physique;
        public FootSurface Pas;
        public string EvenementPas;
        public float FrictionObjet;
        public float RebondObjet;
        public string Note;
    }

    public static class CatalogueSurfacesT4
    {
        static readonly DefinitionSurfaceT4[] Definitions =
        {
            Def(SurfaceT4.GlaceLac, "Glace de lac / pont gele",
                "Val de Givre, Lac Miroir, Crevasse, gate pierre",
                TypeSurface.Glace, FootSurface.Gravier, "pas/glace",
                0.02f, 0f,
                "Accel 3,5 : glisse ~6,6 m depuis la course, froid " +
                "moteur -18 % max. Objets friction 0,02 : caisses et " +
                "blocs filent, a caler contre un obstacle reel."),
            Def(SurfaceT4.NeigeGivre, "Neige de givre",
                "Val de Givre, abords de Givreval",
                TypeSurface.Neige, FootSurface.Terre,
                "pas/boue-sable-neige", 0.55f, 0f,
                "Accel 17, x0,70, enfoncement 0,10 : bottes visibles, " +
                "pas neige = repli terre nomme."),
            Def(SurfaceT4.Lave, "Lave (riviere / nappe)",
                "Terres de braise, Champs de Cendre, Fournaise",
                TypeSurface.Lave, FootSurface.Gravier, "pas/feu-lave",
                0.6f, 0f,
                "18 PV/s + brulure persistante eteinte par l'eau ; " +
                "traversee 4 m a la marche ~0,95 s, ~17 PV : croute, " +
                "saut ou vapeur, jamais a pied sec."),
            Def(SurfaceT4.CrouteRefroidie, "Croute de lave refroidie",
                "Ponts naturels sur lave, Cendrefour",
                TypeSurface.Pierre, FootSurface.Pierre, "pas/pierre",
                0.7f, 0.02f,
                "Franchissable sans degats ; cassee par le lot Monde, " +
                "la lave dessous prend le relais (logique reelle)."),
            Def(SurfaceT4.CendreChaude, "Cendre chaude / braises",
                "Terres de braise, ronces qui brulent",
                TypeSurface.Feu, FootSurface.Gravier, "pas/feu-lave",
                0.6f, 0f,
                "6 PV/s + brulure 3 s, eteinte par l'eau/pluie " +
                "(moteur existant). Sac de sable = etouffement reel."),
            Def(SurfaceT4.TourbeBoueuse, "Tourbe / boue de marais",
                "Marais de brume, Tourbieres du Voile",
                TypeSurface.Boue, FootSurface.Terre,
                "pas/boue-sable-neige", 0.85f, 0f,
                "Accel 10, x0,45, enfoncement 0,14 : on patauge, les " +
                "objets lourds s'y enfoncent et y restent."),
            Def(SurfaceT4.SeveCollante, "Seve collante / sous-bois",
                "Foret profonde, Clairiere de Seve",
                TypeSurface.Boue, FootSurface.Terre,
                "pas/boue-sable-neige", 0.9f, 0f,
                "Meme physique boue : lenteur reelle, pas un ralentissement scripte."),
            Def(SurfaceT4.RocheCime, "Roche de cime taillee",
                "Hautes-Pierres, Taillebasse, Tombe du Tailleur",
                TypeSurface.Pierre, FootSurface.Pierre, "pas/pierre",
                0.8f, 0.02f,
                "Appui franc accel 46 ; le danger vient du vent/eboulis."),
            Def(SurfaceT4.GravierCarriere, "Gravier de carriere / eboulis",
                "Carriere d'Adamantite, pentes d'eboulis",
                TypeSurface.Sable, FootSurface.Gravier, "pas/glace",
                0.5f, 0.03f,
                "Accel 15 : freinage ~1,5 m depuis la course, pentes " +
                "> 45 deg = glissade moteur. Pas gravier reel."),
            Def(SurfaceT4.HerbeAube, "Herbe d'aube / jardins",
                "Coeur elementaire, Jardins d'Aurore",
                TypeSurface.Herbe, FootSurface.Herbe, "pas/herbe",
                0.65f, 0.02f,
                "Surface de repos du Coeur : centre degage (RO3)."),
            Def(SurfaceT4.DalleSanctuaire, "Dalle du sanctuaire",
                "Seuil du Coeur, Sanctuaire des Sept",
                TypeSurface.Pierre, FootSurface.Pierre, "pas/pierre",
                0.75f, 0.02f,
                "Sol d'arene/puzzle lisible, plaques de pression dessus."),
            Def(SurfaceT4.PlanchesVillage, "Planches / ponts de village",
                "Villages et camps des 18 cartes",
                TypeSurface.Pierre, FootSurface.Bois, "pas/bois",
                0.55f, 0.04f,
                "Physique Pierre + marqueur pas bois reel (T1/T2/T3)."),
            Def(SurfaceT4.SableCendre, "Sable de cendre",
                "Champs de Cendre, bords de lave",
                TypeSurface.Sable, FootSurface.Terre,
                "pas/boue-sable-neige", 0.55f, 0.02f,
                "Accel 15, x0,62, enfoncement 0,06 ; pas sable = repli terre."),
            Def(SurfaceT4.EauPeuProfonde, "Gue / bord de lac",
                "Lac Miroir, tourbieres, bassin du sanctuaire",
                TypeSurface.EauPeuProfonde, FootSurface.Eau,
                "pas/eau-peu-profonde", 0.4f, 0f,
                "Patauge x0,55, bottes visibles ; eteint la brulure."),
        };

        static DefinitionSurfaceT4 Def(SurfaceT4 s, string libelle, string ou,
            TypeSurface physique, FootSurface pas, string evenement,
            float friction, float rebond, string note)
            => new DefinitionSurfaceT4
            {
                Surface = s, Libelle = libelle, OuT4 = ou, Physique = physique,
                Pas = pas, EvenementPas = evenement, FrictionObjet = friction,
                RebondObjet = rebond, Note = note,
            };

        public static IReadOnlyList<DefinitionSurfaceT4> Toutes => Definitions;

        public static DefinitionSurfaceT4 De(SurfaceT4 surface)
        {
            foreach (var d in Definitions) if (d.Surface == surface) return d;
            return Definitions[0];
        }

        public static ProprietesSurface Proprietes(SurfaceT4 surface)
            => Surfaces.De(De(surface).Physique);

        static readonly Dictionary<SurfaceT4, PhysicsMaterial> Materiaux =
            new Dictionary<SurfaceT4, PhysicsMaterial>();

        public static PhysicsMaterial MateriauPhysique(SurfaceT4 surface)
        {
            if (Materiaux.TryGetValue(surface, out var m) && m != null) return m;
            var d = De(surface);
            m = new PhysicsMaterial("SurfaceT4_" + surface)
            {
                dynamicFriction = d.FrictionObjet,
                staticFriction = Mathf.Min(1f, d.FrictionObjet + 0.1f),
                bounciness = d.RebondObjet,
                frictionCombine = PhysicsMaterialCombine.Average,
                bounceCombine = PhysicsMaterialCombine.Minimum,
            };
            Materiaux[surface] = m;
            return m;
        }
    }
}
