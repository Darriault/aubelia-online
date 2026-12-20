// Aubelia Online — Port complet T2 (foret / falaises / crypte), lot
// Physique/Elements/Son. Riviere de la foret : segments de courant reels,
// gues de patauge, bassin de nage, rapides qui repoussent, gel elementaire
// (porte glace niveau 8 : pont de glace glissant). Le moteur existant fait
// deja nage / patauge / courant / oxygene / endurance (MoteurPhysique
// Personnage) et la flottabilite des objets (ReactionPhysiqueObjetAubelia
// lit les memes ZoneSurface) : ce composant pose les segments coherents et
// expose les requetes, il ne reimplemente aucune physique.
// Aucun design par code : le plan d'eau, les pierres du gue et le pont de
// glace sont des images/modeles poses par la scene ; ici seulement des
// volumes physiques invisibles ancres sur ces visuels.
// Chiffres (simulation, moteur existant) : nage 2,7 / rapide 3,9 m/s ;
// courant calme 0,6 (nette amont +2,1), courant fort 1,8 (+0,9, derive
// 8,0 m sur une traversee de 12 m), rapides 3,2 (nage normale repoussee
// -0,5, rapide +0,7 : passage a sens unique logique). Gue 0,45 m : patauge
// x0,55, traversee de 6 m en 2,6 s a la marche.
using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T2
{
    public enum TypeSegmentRiviereT2
    {
        Gue,        // peu profond : patauge, courant faible, pierres posees
        Calme,      // profond : nage tranquille
        CourantFort,// profond : nage contre le courant = effort + endurance
        Rapides     // profond : courant > nage normale, sens unique
    }

    [Serializable]
    public sealed class SegmentRiviereT2
    {
        public string Nom = "segment";
        public TypeSegmentRiviereT2 Type = TypeSegmentRiviereT2.Calme;
        [Tooltip("Centre monde du volume d'eau (ancre sur le plan d'eau de scene).")]
        public Vector3 Centre;
        [Tooltip("Taille du volume (m). Y = profondeur totale du lit a la surface.")]
        public Vector3 Taille = new Vector3(10f, 2f, 6f);
        [Tooltip("Y monde de la surface de l'eau sur ce segment.")]
        public float NiveauEau;
        [Tooltip("Direction du courant (horizontale, normalisee par le code).")]
        public Vector3 DirectionCourant = Vector3.right;
        [Tooltip("Force du courant (m/s). 0 = valeur par defaut du type.")]
        public float ForceCourant;

        public float ForceEffective => ForceCourant > 0f ? ForceCourant : ForceParDefaut(Type);
        public float ProfondeurMax => Taille.y;
        public bool EstGue => Type == TypeSegmentRiviereT2.Gue;

        public static float ForceParDefaut(TypeSegmentRiviereT2 type)
        {
            switch (type)
            {
                case TypeSegmentRiviereT2.Gue: return 0.35f;
                case TypeSegmentRiviereT2.CourantFort: return 1.8f;
                case TypeSegmentRiviereT2.Rapides: return 3.2f;
                default: return 0.6f; // Calme
            }
        }
    }

    public class RiviereForetT2 : MonoBehaviour
    {
        [Header("Segments poses par la scene (visuel d'eau deja en place)")]
        public SegmentRiviereT2[] segments;

        [Header("Gel elementaire (porte glace, accordage de rosee niveau 8)")]
        [Tooltip("Pont de glace en art de scene (SurfaceAuSol Glace + collider). " +
                 "Active par Geler(), jamais cree ici.")]
        public GameObject pontGlace;
        [Tooltip("Segment gele par la porte (index). -1 = aucun gel branche.")]
        public int segmentGele = -1;
        [Tooltip("Gel temporaire par sort (s). 0 = gel de porte permanent (flag).")]
        public float dureeGelTemporaire;

        public bool Gelee { get; private set; }
        public event Action<bool> ChangementGel;

        readonly List<ZoneSurface> _zones = new List<ZoneSurface>();
        float _timerFonte;

        void Awake()
        {
            if (segments == null) return;
            foreach (var seg in segments)
            {
                if (seg == null) continue;
                var dir = seg.DirectionCourant; dir.y = 0f;
                dir = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.right;
                var type = seg.EstGue ? TypeSurface.EauPeuProfonde
                                       : TypeSurface.EauProfonde;
                var zone = ZoneSurface.Creer("RiviereT2_" + seg.Nom, type,
                    seg.Centre, seg.Taille,
                    niveauEau: seg.NiveauEau,
                    courant: dir * seg.ForceEffective);
                zone.transform.SetParent(transform, true);
                _zones.Add(zone);
            }
            if (pontGlace != null) pontGlace.SetActive(false);
        }

        void Update()
        {
            if (!Gelee || dureeGelTemporaire <= 0f) return;
            _timerFonte -= Time.deltaTime;
            if (_timerFonte <= 0f) Degeler();
        }

        // ---------------------------------------------------------- Gel
        /// <summary>
        /// Gele le segment de la porte : la zone d'eau se coupe (plus de
        /// nage ni de courant dessous), le pont de glace de scene s'active
        /// avec sa surface Glace reelle (glisse ~6,6 m depuis la course,
        /// froid -18 % via EffetsElementaires). Appele par la porte
        /// elementaire (aActiverApresOuverture / aDesactiverApresOuverture)
        /// ou directement par un sort de gel temporaire.
        /// </summary>
        public bool Geler()
        {
            if (Gelee) return false;
            if (segmentGele < 0 || segmentGele >= _zones.Count) return false;
            Gelee = true;
            _timerFonte = dureeGelTemporaire;
            _zones[segmentGele].gameObject.SetActive(false);
            if (pontGlace != null) pontGlace.SetActive(true);
            ChangementGel?.Invoke(true);
            return true;
        }

        public bool Degeler()
        {
            if (!Gelee) return false;
            Gelee = false;
            if (segmentGele >= 0 && segmentGele < _zones.Count)
                _zones[segmentGele].gameObject.SetActive(true);
            if (pontGlace != null) pontGlace.SetActive(false);
            ChangementGel?.Invoke(false);
            return true;
        }

        // ------------------------------------------------------- Requetes
        /// <summary>Segment contenant un point (null hors riviere).</summary>
        public SegmentRiviereT2 SegmentA(Vector3 position)
        {
            if (segments == null) return null;
            for (int i = 0; i < segments.Length; i++)
            {
                var seg = segments[i];
                if (seg == null) continue;
                if (Gelee && i == segmentGele) continue; // gele : plus de l'eau
                var b = new Bounds(seg.Centre, seg.Taille);
                if (b.Contains(position)) return seg;
            }
            return null;
        }

        /// <summary>Profondeur d'eau sous un point (0 hors riviere / gele).</summary>
        public float ProfondeurA(Vector3 position)
        {
            var seg = SegmentA(position);
            return seg == null ? 0f : Mathf.Max(0f, seg.NiveauEau - position.y);
        }

        /// <summary>Courant reel a un point (personnages et objets flottants).</summary>
        public Vector3 CourantA(Vector3 position)
        {
            var seg = SegmentA(position);
            if (seg == null) return Vector3.zero;
            var dir = seg.DirectionCourant; dir.y = 0f;
            return (dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.right)
                   * seg.ForceEffective;
        }

        public bool EstDansGue(Vector3 position)
        {
            var seg = SegmentA(position);
            return seg != null && seg.EstGue;
        }

        /// <summary>
        /// Coherence des segments (validateur editeur + scene) : un gue doit
        /// rester sous le seuil de nage (0,95 m), un segment de nage au
        /// dessus, les rapides doivent repousser la nage normale (2,7 m/s)
        /// sans bloquer la nage rapide (3,9) — sinon passage illogique.
        /// </summary>
        public List<string> VerifierSegments()
        {
            var problemes = new List<string>();
            if (segments == null || segments.Length == 0)
            {
                problemes.Add("Riviere T2 : aucun segment pose.");
                return problemes;
            }
            foreach (var seg in segments)
            {
                if (seg == null) continue;
                if (seg.EstGue && seg.ProfondeurMax >= 0.95f)
                    problemes.Add("Gue " + seg.Nom + " : profondeur " +
                        seg.ProfondeurMax.ToString("0.00") +
                        " m >= seuil de nage 0,95 m (ce n'est plus un gue).");
                if (!seg.EstGue && seg.ProfondeurMax < 0.95f)
                    problemes.Add("Segment " + seg.Nom + " : profondeur " +
                        seg.ProfondeurMax.ToString("0.00") +
                        " m < 0,95 m mais type nage (patauge en realite).");
                if (seg.Type == TypeSegmentRiviereT2.Rapides &&
                    (seg.ForceEffective <= 2.7f || seg.ForceEffective >= 3.9f))
                    problemes.Add("Rapides " + seg.Nom + " : courant " +
                        seg.ForceEffective.ToString("0.0") +
                        " m/s hors 2,7..3,9 (doit repousser la nage normale, " +
                        "pas la rapide).");
                if (seg.Type == TypeSegmentRiviereT2.CourantFort &&
                    seg.ForceEffective >= 2.7f)
                    problemes.Add("Courant fort " + seg.Nom + " : " +
                        seg.ForceEffective.ToString("0.0") +
                        " m/s >= nage 2,7 (devient des rapides, le renommer).");
            }
            if (segmentGele >= 0 && pontGlace == null)
                problemes.Add("Gel branche (segment " + segmentGele +
                    ") mais pontGlace non assigne (art de scene requis).");
            return problemes;
        }
    }
}
