// Aubelia Online — Port complet T1, lot Physique/Elements/Son.
// Preparation des elements de base (feu / eau / glace / terre / brume) pour
// le deblocage niveau 8 (accordages braise/rosee/brume/pierre, lame palier
// >= 2 — constantes ElementsAccordagesAubelia, source Godot). T1 ne livre
// PAS les zones elementaires completes (T2+) : il prepare les hooks pour
// que la ville/les Abords reagissent deja logiquement (brasero qui brule,
// fontaine qui eteint, plaque de glace qui glisse, boue qui ralentit,
// brume qui cache) et que les portes elementaires existantes
// (PorteElementaireAubelia, 14 flags Godot) se branchent sans refonte.
using System.Collections.Generic;

namespace Aubelia.PortComplet.PhysiqueAudio.T1
{
    [System.Serializable]
    public sealed class HookElementT1
    {
        public ElementAubelia Element;
        public AccordageAubelia Accordage;
        public SurfaceT1 Surface;
        public TypePorteElementaire Porte;
        public string ReactionT1;      // ce qui marche deja en ville/Abords
        public string ResteT2;         // ce qui attend les zones elementaires
    }

    public static class PreparationElementsT1
    {
        static readonly HookElementT1[] Hooks =
        {
            new HookElementT1 { Element = ElementAubelia.Feu, Accordage = AccordageAubelia.Braise,
                Surface = SurfaceT1.Feu, Porte = TypePorteElementaire.Ronces,
                ReactionT1 = "Brasero/atre : zone Feu 6 PV/s, brulure 3 s, caisses bois prennent feu, eau eteint.",
                ResteT2 = "Ronces en art 3D 6 etapes, zone braise complete, sons de sort feu reels." },
            new HookElementT1 { Element = ElementAubelia.Eau, Accordage = AccordageAubelia.Rosee,
                Surface = SurfaceT1.EauPeuProfonde, Porte = TypePorteElementaire.Glace,
                ReactionT1 = "Fontaine/riviere : patauge, nage, courant, eteint brulures et objets, flottabilite.",
                ResteT2 = "Geler la riviere en pont de glace jouable, zone hiver, sons de glace reels." },
            new HookElementT1 { Element = ElementAubelia.Ombre, Accordage = AccordageAubelia.Brume,
                Surface = SurfaceT1.Herbe, Porte = TypePorteElementaire.Brume,
                ReactionT1 = "Zone brume : evenements entree/sortie (IA perd le joueur, regen hook), visibilite a brancher.",
                ResteT2 = "Brume volumetrique en images, zone brume complete, nappe sonore dediee." },
            new HookElementT1 { Element = ElementAubelia.Terre, Accordage = AccordageAubelia.Pierre,
                Surface = SurfaceT1.Boue, Porte = TypePorteElementaire.Rocher,
                ReactionT1 = "Boue/terre : ralentit, enfonce, saut reduit ; rochers = collisions reelles, limites naturelles.",
                ResteT2 = "Rocher deplace en art 3D 6 etapes, zone pierre, sons de terre reels." },
        };

        public static IReadOnlyList<HookElementT1> Tous => Hooks;

        public static HookElementT1 De(ElementAubelia element)
        {
            foreach (var h in Hooks) if (h.Element == element) return h;
            return Hooks[0];
        }

        /// <summary>
        /// Diagnostic de deblocage niveau 8 (quete + forge = autres lots) :
        /// pret ou raison precise, jamais un refus muet.
        /// </summary>
        public static bool AccordagePret(int niveauJoueur, int palierLame,
            AccordageAubelia accordage, out string raison)
        {
            if (accordage == AccordageAubelia.Aucun)
            { raison = "Aucun accordage porte (forge, niveau 8)."; return false; }
            if (niveauJoueur < ElementsAccordagesAubelia.NiveauDeblocageAccordage)
            {
                raison = "Accordages debloques au niveau " +
                         ElementsAccordagesAubelia.NiveauDeblocageAccordage +
                         " (actuel " + niveauJoueur + ").";
                return false;
            }
            if (palierLame < ElementsAccordagesAubelia.PalierLameMinimumAccordage)
            {
                raison = "Lame palier " +
                         ElementsAccordagesAubelia.PalierLameMinimumAccordage +
                         " minimum requis (actuel " + palierLame + ").";
                return false;
            }
            raison = "Pret : " + ElementsAccordagesAubelia.IdGodot(accordage) +
                     " (" + ElementsAccordagesAubelia.IdGodot(
                         ElementsAccordagesAubelia.ElementDe(accordage)) + ").";
            return true;
        }
    }
}
