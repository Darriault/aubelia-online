using UnityEngine;

namespace Aubelia.Physique
{
    /// <summary>Nature du sol / du milieu sous les pieds du personnage.</summary>
    public enum TypeSurface
    {
        Herbe, Pierre, Terre, Boue, Sable, Neige, Glace,
        EauPeuProfonde, EauProfonde, Feu, Lave
    }

    /// <summary>
    /// Proprietes physiques d'une surface. Le coeur du ressenti :
    /// - acceleration : a quelle vitesse la velocite horizontale rejoint la
    ///   vitesse voulue (demarrage, freinage ET virages). Faible = glissant.
    ///   Glace 3,5 m/s2 : lance a 6,8 m/s (course), on glisse ~6,5 m avant
    ///   de s'arreter et les virages sont tres larges, comme en vrai.
    /// - vitesseMaxMult : plafond de vitesse sur cette surface (boue = lent).
    /// - enfoncement : enfoncement visuel des bottes (boue, neige, sable).
    /// - degatsParSeconde : feu / lave (appliques par EffetsElementaires).
    /// </summary>
    public struct ProprietesSurface
    {
        public float acceleration;
        public float vitesseMaxMult;
        public float enfoncement;
        public float degatsParSeconde;
        public bool glissant;

        public ProprietesSurface(float accel, float vitMult, float enf, float dps, bool glissant)
        {
            acceleration = accel; vitesseMaxMult = vitMult; enfoncement = enf;
            degatsParSeconde = dps; this.glissant = glissant;
        }
    }

    public static class Surfaces
    {
        public static ProprietesSurface De(TypeSurface t)
        {
            switch (t)
            {
                case TypeSurface.Pierre:         return new ProprietesSurface(46f, 1.00f, 0.00f, 0f, false);
                case TypeSurface.Terre:          return new ProprietesSurface(34f, 0.95f, 0.02f, 0f, false);
                case TypeSurface.Boue:           return new ProprietesSurface(10f, 0.45f, 0.14f, 0f, false);
                case TypeSurface.Sable:          return new ProprietesSurface(15f, 0.62f, 0.06f, 0f, false);
                case TypeSurface.Neige:          return new ProprietesSurface(17f, 0.70f, 0.10f, 0f, false);
                case TypeSurface.Glace:          return new ProprietesSurface(3.5f, 1.05f, 0.00f, 0f, true);
                case TypeSurface.EauPeuProfonde: return new ProprietesSurface(13f, 0.55f, 0.00f, 0f, false);
                case TypeSurface.EauProfonde:    return new ProprietesSurface(6f, 0.60f, 0.00f, 0f, false);
                case TypeSurface.Feu:            return new ProprietesSurface(34f, 1.00f, 0.00f, 6f, false);
                case TypeSurface.Lave:           return new ProprietesSurface(20f, 0.80f, 0.05f, 18f, false);
                default:                         return new ProprietesSurface(42f, 1.00f, 0.00f, 0f, false); // Herbe
            }
        }

        public static string NomFr(TypeSurface t)
        {
            switch (t)
            {
                case TypeSurface.Pierre: return "Pierre";
                case TypeSurface.Terre: return "Terre";
                case TypeSurface.Boue: return "Boue";
                case TypeSurface.Sable: return "Sable";
                case TypeSurface.Neige: return "Neige";
                case TypeSurface.Glace: return "Glace (glissant !)";
                case TypeSurface.EauPeuProfonde: return "Eau peu profonde";
                case TypeSurface.EauProfonde: return "Eau profonde (nage)";
                case TypeSurface.Feu: return "Feu (ca brule !)";
                case TypeSurface.Lave: return "Lave !!";
                default: return "Herbe";
            }
        }
    }
}
