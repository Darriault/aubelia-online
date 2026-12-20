// Aubelia Online — Port complet T3, lot Physique/Son (Mines).
// Surfaces mines : physique personnage (TypeSurface existant), friction
// objet, pas reel de la carte audio. Roche/metal/lave demandes par le
// lot : rails metal = physique Pierre + pas pierre (aucun pas metal
// reel dans les 62 clips : repli nomme, jamais synthetise), lave =
// TypeSurface.Lave reel (18 PV/s), croute refroidie = Pierre chaude
// franchissable. Glace souterraine = vraie glisse moteur.
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T3
{
    public enum SurfaceT3
    {
        RocheGalerie, GravierMine, RailsMetal, TraversesBois, EboulisMine,
        DalleBossGate, GlaceSouterraine, Lave, CrouteLaveRefroidie,
        CendreChaude, CristalLisse, BoueSouterraine
    }

    [System.Serializable]
    public sealed class DefinitionSurfaceT3
    {
        public SurfaceT3 Surface;
        public string Libelle;
        public string OuT3;
        public TypeSurface Physique;
        public FootSurface Pas;
        public string EvenementPas;
        public float FrictionObjet;
        public float RebondObjet;
        public string Note;
    }

    public static class CatalogueSurfacesT3
    {
        static readonly DefinitionSurfaceT3[] Definitions =
        {
            Def(SurfaceT3.RocheGalerie, "Roche de galerie taillee",
                "Sols etages 1-50", TypeSurface.Pierre, FootSurface.Pierre,
                "pas/pierre", 0.8f, 0.02f,
                "Accel 46, x1,00 : appui franc, le danger vient des objets."),
            Def(SurfaceT3.GravierMine, "Gravier et poussier de mine",
                "Bords de galeries, zones de filons", TypeSurface.Sable,
                FootSurface.Gravier, "pas/glace", 0.5f, 0.03f,
                "Accel 15 : freinage 1,5 m depuis la course. Pas gravier " +
                "reel (evenement pas/glace = repli gravier de la carte)."),
            Def(SurfaceT3.RailsMetal, "Rails metal (entre traverses)",
                "Voies de wagonnets", TypeSurface.Pierre, FootSurface.Pierre,
                "pas/pierre", 0.08f, 0f,
                "Personnage : appui Pierre. Objets : friction 0,08, le " +
                "wagonnet roule (WagonnetRailsT3). Pas metal = repli " +
                "pierre nomme, aucun clip metal reel dans les 62."),
            Def(SurfaceT3.TraversesBois, "Traverses et planches",
                "Voies, passerelles, ascenseurs", TypeSurface.Pierre,
                FootSurface.Bois, "pas/bois", 0.55f, 0.04f,
                "Physique Pierre + marqueur pas bois (meme ecart T1/T2)."),
            Def(SurfaceT3.EboulisMine, "Eboulis de galerie",
                "Pentes d'eboulis, zones effondrees", TypeSurface.Sable,
                FootSurface.Gravier, "pas/glace", 0.45f, 0.05f,
                "Accel 15, pente > 45 deg = glissade moteur. Rochers " +
                "liberes par EboulisMinesT3, pas un sol qui tue tout seul."),
            Def(SurfaceT3.DalleBossGate, "Dalle d'arene boss-gate",
                "Etages 10/20/30/40/50", TypeSurface.Pierre,
                FootSurface.Pierre, "pas/pierre", 0.75f, 0.02f,
                "Sol d'arene lisible, centre degage pour kiter (regle RO3)."),
            Def(SurfaceT3.GlaceSouterraine, "Glace souterraine",
                "Tranche 21-30, poches gelees", TypeSurface.Glace,
                FootSurface.Gravier, "pas/glace", 0.02f, 0f,
                "Accel 3,5 : glisse ~6,6 m depuis la course, froid " +
                "moteur. Objets friction 0,02 : caisses et eclats filent."),
            Def(SurfaceT3.Lave, "Lave (nappe ou riviere)",
                "Tranche 31-50", TypeSurface.Lave, FootSurface.Gravier,
                "pas/feu-lave", 0.6f, 0f,
                "18 PV/s + brulure persistante eteinte par l'eau ; " +
                "traversee 3 m a la marche = ~0,9 s, ~16 PV : on saute " +
                "par-dessus ou on passe par la croute, jamais a pied sec."),
            Def(SurfaceT3.CrouteLaveRefroidie, "Croute de lave refroidie",
                "Ponts naturels sur lave", TypeSurface.Pierre,
                FootSurface.Pierre, "pas/pierre", 0.7f, 0.02f,
                "Franchissable sans degats ; si le lot Monde la casse, " +
                "la nappe Lave dessous prend le relais (logique reelle)."),
            Def(SurfaceT3.CendreChaude, "Cendre chaude / braises de forge",
                "Forges de mine, bords de lave", TypeSurface.Feu,
                FootSurface.Gravier, "pas/feu-lave", 0.6f, 0f,
                "6 PV/s + brulure 3 s, eteinte par l'eau (moteur existant)."),
            Def(SurfaceT3.CristalLisse, "Cristal lisse",
                "Galeries de cristaux 8-9 et profondes", TypeSurface.Pierre,
                FootSurface.Pierre, "pas/pierre", 0.15f, 0.05f,
                "Personnage stable, objets qui glissent (friction 0,15) : " +
                "les eclats recoltes roulent, a ramasser vite."),
            Def(SurfaceT3.BoueSouterraine, "Boue souterraine",
                "Galeries humides, tranche brume", TypeSurface.Boue,
                FootSurface.Terre, "pas/boue-sable-neige", 0.85f, 0f,
                "Accel 10, x0,45, enfoncement 0,14. Pas boue = repli terre."),
        };

        static DefinitionSurfaceT3 Def(SurfaceT3 s, string libelle, string ou,
            TypeSurface physique, FootSurface pas, string evenement,
            float friction, float rebond, string note)
            => new DefinitionSurfaceT3
            {
                Surface = s, Libelle = libelle, OuT3 = ou, Physique = physique,
                Pas = pas, EvenementPas = evenement, FrictionObjet = friction,
                RebondObjet = rebond, Note = note,
            };

        public static IReadOnlyList<DefinitionSurfaceT3> Toutes => Definitions;

        public static DefinitionSurfaceT3 De(SurfaceT3 surface)
        {
            foreach (var d in Definitions) if (d.Surface == surface) return d;
            return Definitions[0];
        }

        public static ProprietesSurface Proprietes(SurfaceT3 surface)
            => Surfaces.De(De(surface).Physique);

        static readonly Dictionary<SurfaceT3, PhysicsMaterial> Materiaux =
            new Dictionary<SurfaceT3, PhysicsMaterial>();

        public static PhysicsMaterial MateriauPhysique(SurfaceT3 surface)
        {
            if (Materiaux.TryGetValue(surface, out var m) && m != null) return m;
            var d = De(surface);
            m = new PhysicsMaterial("SurfaceT3_" + surface)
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
