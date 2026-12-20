// Aubelia Online — Port complet, lot Physique/Elements/Son.
// Integration surfaces : relie le moteur physique existant
// (TypeSurface/Surfaces/ZoneSurface, Assets/Aubelia/Physique) a la carte
// audio reelle et aux reactions. Ne modifie aucune constante physique :
// les chiffres restent ceux valides par simulation (glace 3,5 m/s2,
// boue x0,45, feu 6 PV/s, lave 18 PV/s...).
// Ecart nomme : TypeSurface n'a pas de Bois alors que FootSurface l'a et
// que les interieurs/auberge sont en bois. En attendant l'ajout de
// TypeSurface.Bois par le lot Physique (fichier hors de ce lot), un sol
// bois porte SurfaceAuSol.Pierre (friction franche, proche du bois sec)
// + MarqueurPasBoisAubelia pour le son reel pas_bois.
using UnityEngine;
using Aubelia.Audio;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio
{
    /// <summary>A poser sur un sol en bois (plancher, pont, quai, scene).</summary>
    public class MarqueurPasBoisAubelia : MonoBehaviour { }

    public static class SurfacesIntegrationAubelia
    {
        /// <summary>Surface de pas reelle pour le son, bois compris.</summary>
        public static FootSurface PasPour(TypeSurface surface, bool solBois)
        {
            if (solBois) return FootSurface.Bois;
            switch (surface)
            {
                case TypeSurface.Pierre: return FootSurface.Pierre;
                case TypeSurface.Terre:
                case TypeSurface.Boue:      // repli assume, pas de pas boue dedie
                case TypeSurface.Sable:     // repli assume
                case TypeSurface.Neige:     // repli assume
                    return FootSurface.Terre;
                case TypeSurface.Glace: return FootSurface.Gravier; // crissement, repli
                case TypeSurface.EauPeuProfonde:
                case TypeSurface.EauProfonde: return FootSurface.Eau;
                case TypeSurface.Feu:
                case TypeSurface.Lave: return FootSurface.Gravier; // cendre, repli
                default: return FootSurface.Herbe;
            }
        }

        /// <summary>Le sol sous les pieds est-il en bois ? (raycast court)</summary>
        public static bool SolBoisSous(Vector3 pieds)
        {
            return Physics.Raycast(pieds + Vector3.up * 0.35f, Vector3.down,
                       out RaycastHit hit, 1.1f, ~0, QueryTriggerInteraction.Ignore)
                   && hit.collider.GetComponentInParent<MarqueurPasBoisAubelia>() != null;
        }

        /// <summary>
        /// Resume lisible d'une surface pour HUD/debug/acceptation :
        /// friction, plafond de vitesse, enfoncement, degats, son de pas.
        /// </summary>
        public static string Decrire(TypeSurface surface, bool solBois = false)
        {
            var p = Surfaces.De(surface);
            var ev = CarteEvenementsAudioAubelia.EvenementPas(surface, solBois);
            return Surfaces.NomFr(surface) +
                   " — accel " + p.acceleration.ToString("0.0") + " m/s2" +
                   ", vitesse x" + p.vitesseMaxMult.ToString("0.00") +
                   ", enfoncement " + p.enfoncement.ToString("0.00") + " m" +
                   (p.degatsParSeconde > 0f
                       ? ", degats " + p.degatsParSeconde.ToString("0") + " PV/s" : "") +
                   (p.glissant ? ", GLISSANT" : "") +
                   ", pas " + (ev != null ? ev.Id + " (" + ev.Etat + ")" : "aucun");
        }

        /// <summary>
        /// Zone d'ambiance audio conseillee pour une surface dominante
        /// (le lot Monde pose les emetteurs aux vraies positions).
        /// </summary>
        public static ZoneAudioAubelia ZoneAudioPour(TypeSurface surface)
        {
            switch (surface)
            {
                case TypeSurface.Glace:
                case TypeSurface.Neige: return ZoneAudioAubelia.Hiver;
                case TypeSurface.Feu:
                case TypeSurface.Lave: return ZoneAudioAubelia.Braise;
                case TypeSurface.EauPeuProfonde:
                case TypeSurface.EauProfonde: return ZoneAudioAubelia.Riviere;
                case TypeSurface.Pierre: return ZoneAudioAubelia.Ville;
                default: return ZoneAudioAubelia.Abords;
            }
        }
    }
}
