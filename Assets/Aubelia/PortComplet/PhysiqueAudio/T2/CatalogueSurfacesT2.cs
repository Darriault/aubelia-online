// Aubelia Online — Port complet T2, lot Physique/Elements/Son.
// Surfaces foret / falaises / crypte : meme coherence qu'en T1 — physique
// personnage (TypeSurface existant), friction des objets, pas reel de la
// carte audio. Nouveautes T2 : eboulis de falaise, dalle de crypte,
// cendre de braise, mousse humide, neige de sommet, pont de glace.
// Replis de pas nommes (aucun clip dedie dans les 62) : glace -> gravier,
// boue/sable/neige -> terre, cendre -> gravier. Jamais synthetise.
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T2
{
    public enum SurfaceT2
    {
        HerbeForet, TerreSentier, BoueBerge, SableBerge, EboulisFalaise,
        PierreFalaise, NeigeSommet, PontGlace, GueRiviere, EauProfonde,
        DalleCrypte, CendreBraise, MousseHumide, BoisPontCorde
    }

    [System.Serializable]
    public sealed class DefinitionSurfaceT2
    {
        public SurfaceT2 Surface;
        public string Libelle;
        public string OuT2;
        public TypeSurface Physique;
        public FootSurface Pas;
        public string EvenementPas;
        public float FrictionObjet;
        public float RebondObjet;
        public string Note;
    }

    public static class CatalogueSurfacesT2
    {
        static readonly DefinitionSurfaceT2[] Definitions =
        {
            new DefinitionSurfaceT2 { Surface = SurfaceT2.HerbeForet,
                Libelle = "Herbe de foret", OuT2 = "Clairieres, sous-bois",
                Physique = TypeSurface.Herbe, Pas = FootSurface.Herbe,
                EvenementPas = "pas/herbe", FrictionObjet = 0.65f, RebondObjet = 0f,
                Note = "Accel 42, x1,00. Centre des clairieres degage (regle RO3)." },
            new DefinitionSurfaceT2 { Surface = SurfaceT2.TerreSentier,
                Libelle = "Sentier de terre", OuT2 = "Chemins foret/falaises",
                Physique = TypeSurface.Terre, Pas = FootSurface.Terre,
                EvenementPas = "pas/terre", FrictionObjet = 0.7f, RebondObjet = 0f,
                Note = "Accel 34, x0,95. Sous pluie forte : MeteoT2 peut passer en boue." },
            new DefinitionSurfaceT2 { Surface = SurfaceT2.BoueBerge,
                Libelle = "Boue de berge / marais", OuT2 = "Bords de riviere, marais de brume",
                Physique = TypeSurface.Boue, Pas = FootSurface.Terre,
                EvenementPas = "pas/boue-sable-neige", FrictionObjet = 0.85f, RebondObjet = 0f,
                Note = "Accel 10, x0,45, enfoncement 0,14, saut reduit. Pas boue = repli terre." },
            new DefinitionSurfaceT2 { Surface = SurfaceT2.SableBerge,
                Libelle = "Sable de berge", OuT2 = "Plages de riviere, gues",
                Physique = TypeSurface.Sable, Pas = FootSurface.Terre,
                EvenementPas = "pas/boue-sable-neige", FrictionObjet = 0.75f, RebondObjet = 0f,
                Note = "Accel 15, x0,62, enfoncement 0,06. Pas sable = repli terre." },
            new DefinitionSurfaceT2 { Surface = SurfaceT2.EboulisFalaise,
                Libelle = "Eboulis de falaise", OuT2 = "Pentes d'eboulis, pied de falaise",
                Physique = TypeSurface.Sable, Pas = FootSurface.Gravier,
                EvenementPas = "pas/glace", FrictionObjet = 0.45f, RebondObjet = 0.05f,
                Note = "Accel 15 : freinage 1,5 m depuis la course, virages larges ; " +
                       "pente > 45 deg = glissade moteur. Pas = gravier reel (repli nomme)." },
            new DefinitionSurfaceT2 { Surface = SurfaceT2.PierreFalaise,
                Libelle = "Pierre de falaise", OuT2 = "Rebords, plateaux, marches de rocher",
                Physique = TypeSurface.Pierre, Pas = FootSurface.Pierre,
                EvenementPas = "pas/pierre", FrictionObjet = 0.8f, RebondObjet = 0.02f,
                Note = "Accel 46, x1,00 : appui franc avant le vide (le vent fait le danger)." },
            new DefinitionSurfaceT2 { Surface = SurfaceT2.NeigeSommet,
                Libelle = "Neige de sommet", OuT2 = "Hauts plateaux des falaises",
                Physique = TypeSurface.Neige, Pas = FootSurface.Terre,
                EvenementPas = "pas/boue-sable-neige", FrictionObjet = 0.35f, RebondObjet = 0f,
                Note = "Accel 17, x0,70, enfoncement 0,10. Pas neige = repli terre." },
            new DefinitionSurfaceT2 { Surface = SurfaceT2.PontGlace,
                Libelle = "Pont de glace (gate eau)", OuT2 = "Riviere gelee, niveau 8",
                Physique = TypeSurface.Glace, Pas = FootSurface.Gravier,
                EvenementPas = "pas/glace", FrictionObjet = 0.02f, RebondObjet = 0f,
                Note = "Accel 3,5 : glisse ~6,6 m depuis la course, froid -18 %. " +
                       "Objets glissent aussi (friction 0,02). Pas glace = repli gravier." },
            new DefinitionSurfaceT2 { Surface = SurfaceT2.GueRiviere,
                Libelle = "Gue de riviere", OuT2 = "Traversees peu profondes foret",
                Physique = TypeSurface.EauPeuProfonde, Pas = FootSurface.Eau,
                EvenementPas = "pas/eau-peu-profonde", FrictionObjet = 0.3f, RebondObjet = 0f,
                Note = "Patauge x0,55, bottes visibles, courant faible 0,35 m/s." },
            new DefinitionSurfaceT2 { Surface = SurfaceT2.EauProfonde,
                Libelle = "Eau profonde (nage)", OuT2 = "Bassins, courant fort, rapides",
                Physique = TypeSurface.EauProfonde, Pas = FootSurface.Eau,
                EvenementPas = "nage/brasse", FrictionObjet = 0.2f, RebondObjet = 0f,
                Note = "Nage 2,7 / rapide 3,9, oxygene ~11 s. Brasse = repli pas_eau." },
            new DefinitionSurfaceT2 { Surface = SurfaceT2.DalleCrypte,
                Libelle = "Dalle de crypte", OuT2 = "Sols, escaliers, sarcophages",
                Physique = TypeSurface.Pierre, Pas = FootSurface.Pierre,
                EvenementPas = "pas/pierre", FrictionObjet = 0.7f, RebondObjet = 0.02f,
                Note = "Pas pierre reel ; l'echo de crypte est un silencieux nomme " +
                       "(aucun clip de reverberation reelle dans les 62)." },
            new DefinitionSurfaceT2 { Surface = SurfaceT2.CendreBraise,
                Libelle = "Cendre et braises", OuT2 = "Zones de braises crypte/clairiere",
                Physique = TypeSurface.Feu, Pas = FootSurface.Gravier,
                EvenementPas = "pas/feu-lave", FrictionObjet = 0.6f, RebondObjet = 0f,
                Note = "6 PV/s + brulure 3 s, eteinte par l'eau (BraisesCrypteT2)." },
            new DefinitionSurfaceT2 { Surface = SurfaceT2.MousseHumide,
                Libelle = "Mousse humide", OuT2 = "Rochers de foret, entree crypte",
                Physique = TypeSurface.Terre, Pas = FootSurface.Herbe,
                EvenementPas = "pas/herbe", FrictionObjet = 0.4f, RebondObjet = 0f,
                Note = "Physique Terre (pas de surface mousse au moteur, nomme) ; " +
                       "friction objet basse : les caisses y glissent un peu." },
            new DefinitionSurfaceT2 { Surface = SurfaceT2.BoisPontCorde,
                Libelle = "Planches de pont de corde", OuT2 = "Ponts falaises, passerelles",
                Physique = TypeSurface.Pierre, Pas = FootSurface.Bois,
                EvenementPas = "pas/bois", FrictionObjet = 0.55f, RebondObjet = 0.04f,
                Note = "Physique Pierre + marqueur pas bois (TypeSurface sans Bois, " +
                       "ecart connu T1). Le balancement = art/animation de scene." },
        };

        public static IReadOnlyList<DefinitionSurfaceT2> Toutes => Definitions;

        public static DefinitionSurfaceT2 De(SurfaceT2 surface)
        {
            foreach (var d in Definitions) if (d.Surface == surface) return d;
            return Definitions[0];
        }

        public static ProprietesSurface Proprietes(SurfaceT2 surface)
            => Surfaces.De(De(surface).Physique);

        static readonly Dictionary<SurfaceT2, PhysicsMaterial> Materiaux =
            new Dictionary<SurfaceT2, PhysicsMaterial>();

        public static PhysicsMaterial MateriauPhysique(SurfaceT2 surface)
        {
            if (Materiaux.TryGetValue(surface, out var m) && m != null) return m;
            var d = De(surface);
            m = new PhysicsMaterial("SurfaceT2_" + surface)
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
