// Aubelia Online — Port complet T1, lot Physique/Elements/Son.
// Surfaces T1 ville/Abords : pave, herbe, terre, bois, eau (fontaine/riviere),
// plus glace/feu/boue prepares pour les elements (niveau 8). Chaque surface
// relie TROIS choses qui doivent rester coherentes : la physique personnage
// (TypeSurface + ProprietesSurface existants), la friction des OBJETS
// (PhysicsMaterial : une caisse glisse sur glace, tient sur pave), et le pas
// reel enregistre (carte audio). Ecart connu et nomme : TypeSurface n'a pas
// Bois — le bois utilise la physique Pierre (plancher ferme) + le marqueur
// MarqueurPasBoisAubelia pour le son pas_bois reel.
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T1
{
    public enum SurfaceT1
    {
        Pave, Herbe, Terre, Bois, EauPeuProfonde, EauProfonde,
        Glace, Feu, Boue
    }

    [System.Serializable]
    public sealed class DefinitionSurfaceT1
    {
        public SurfaceT1 Surface;
        public string Libelle;
        public string OuT1;                 // ou on la pose en T1
        public TypeSurface Physique;        // moteur personnage existant
        public FootSurface Pas;             // pas reel (62 clips)
        public string EvenementPas;         // id carte audio
        public float FrictionObjet;         // PhysicsMaterial dynamique/statique
        public float RebondObjet;
        public string Note;
    }

    public static class CatalogueSurfacesT1
    {
        static readonly DefinitionSurfaceT1[] Definitions =
        {
            new DefinitionSurfaceT1 { Surface = SurfaceT1.Pave, Libelle = "Pave de la place",
                OuT1 = "Place, devant auberge/forge/mairie", Physique = TypeSurface.Pierre,
                Pas = FootSurface.Pierre, EvenementPas = "pas/pierre",
                FrictionObjet = 0.75f, RebondObjet = 0.02f,
                Note = "Accel 46 m/s2, vitesse x1,00 : depart/ freinage francs." },
            new DefinitionSurfaceT1 { Surface = SurfaceT1.Herbe, Libelle = "Herbe des Abords",
                OuT1 = "Champs, cours, bords de chemin", Physique = TypeSurface.Herbe,
                Pas = FootSurface.Herbe, EvenementPas = "pas/herbe",
                FrictionObjet = 0.65f, RebondObjet = 0f,
                Note = "Accel 42, x1,00. Defaut du moteur si rien n'est etiquete." },
            new DefinitionSurfaceT1 { Surface = SurfaceT1.Terre, Libelle = "Chemin de terre",
                OuT1 = "Route ville->Abords, sentiers", Physique = TypeSurface.Terre,
                Pas = FootSurface.Terre, EvenementPas = "pas/terre",
                FrictionObjet = 0.7f, RebondObjet = 0f,
                Note = "Accel 34, x0,95, enfoncement bottes 0,02 m." },
            new DefinitionSurfaceT1 { Surface = SurfaceT1.Bois, Libelle = "Plancher / porche bois",
                OuT1 = "Interieurs auberge/forge, porches, ponts", Physique = TypeSurface.Pierre,
                Pas = FootSurface.Bois, EvenementPas = "pas/bois",
                FrictionObjet = 0.55f, RebondObjet = 0.04f,
                Note = "Physique Pierre (ferme) + marqueur pas bois : TypeSurface sans Bois, nomme." },
            new DefinitionSurfaceT1 { Surface = SurfaceT1.EauPeuProfonde, Libelle = "Eau peu profonde",
                OuT1 = "Bassin fontaine (0,44 m), gués", Physique = TypeSurface.EauPeuProfonde,
                Pas = FootSurface.Eau, EvenementPas = "pas/eau-peu-profonde",
                FrictionObjet = 0.3f, RebondObjet = 0f,
                Note = "Patauge : accel 13, x0,55. ZoneSurface avec niveauEau reel." },
            new DefinitionSurfaceT1 { Surface = SurfaceT1.EauProfonde, Libelle = "Eau profonde (nage)",
                OuT1 = "Riviere des Abords (> 0,95 m)", Physique = TypeSurface.EauProfonde,
                Pas = FootSurface.Eau, EvenementPas = "nage/brasse",
                FrictionObjet = 0.2f, RebondObjet = 0f,
                Note = "Nage 2,7 / rapide 3,9 m/s, endurance, oxygene ~11 s sous l'eau." },
            new DefinitionSurfaceT1 { Surface = SurfaceT1.Glace, Libelle = "Glace (prepare, niv. 8)",
                OuT1 = "Plaque test Abords, pont de porte glace plus tard", Physique = TypeSurface.Glace,
                Pas = FootSurface.Gravier, EvenementPas = "pas/glace",
                FrictionObjet = 0.02f, RebondObjet = 0f,
                Note = "Accel 3,5 : glisse ~6,5 m depuis la course. Pas glace = repli gravier, nomme." },
            new DefinitionSurfaceT1 { Surface = SurfaceT1.Feu, Libelle = "Braises / feu (prepare)",
                OuT1 = "Brasero, atre forge, ronces brulees", Physique = TypeSurface.Feu,
                Pas = FootSurface.Gravier, EvenementPas = "pas/feu-lave",
                FrictionObjet = 0.6f, RebondObjet = 0f,
                Note = "6 PV/s + brulure 3 s, eteinte par l'eau. Objets bois prennent feu." },
            new DefinitionSurfaceT1 { Surface = SurfaceT1.Boue, Libelle = "Boue (terre detrempee)",
                OuT1 = "Bord de riviere, cour apres pluie", Physique = TypeSurface.Boue,
                Pas = FootSurface.Terre, EvenementPas = "pas/boue-sable-neige",
                FrictionObjet = 0.85f, RebondObjet = 0f,
                Note = "Accel 10, x0,45, enfoncement 0,14 m, saut reduit. Pas boue = repli terre." },
        };

        public static IReadOnlyList<DefinitionSurfaceT1> Toutes => Definitions;

        public static DefinitionSurfaceT1 De(SurfaceT1 surface)
        {
            foreach (var d in Definitions) if (d.Surface == surface) return d;
            return Definitions[1];
        }

        /// <summary>Chiffres moteur existants (accel, vitesse, enfoncement, degats).</summary>
        public static ProprietesSurface Proprietes(SurfaceT1 surface)
            => Surfaces.De(De(surface).Physique);

        static readonly Dictionary<SurfaceT1, PhysicsMaterial> Materiaux =
            new Dictionary<SurfaceT1, PhysicsMaterial>();

        /// <summary>Friction des OBJETS sur cette surface (partagee, pas un visuel).</summary>
        public static PhysicsMaterial MateriauPhysique(SurfaceT1 surface)
        {
            if (Materiaux.TryGetValue(surface, out var m) && m != null) return m;
            var d = De(surface);
            m = new PhysicsMaterial("SurfaceT1_" + surface)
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
