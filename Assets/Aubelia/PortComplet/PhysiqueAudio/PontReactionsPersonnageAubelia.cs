// Aubelia Online — Port complet, lot Physique/Elements/Son.
// Pont reactions personnage : branche le moteur physique existant
// (MoteurPhysiquePersonnage + EffetsElementaires + Endurance) sur la carte
// audio reelle, pour le joueur ET les monstres/PNJ (meme moteur, regle
// Dave : vraie physique pour chaque personnage). Le PlayerController
// actuel joue deja ses pas ; ce pont sert aux monstres/PNJ et a tout
// personnage sans controleur dedie — ne pas le poser en double sur le
// joueur tant que PlayerController garde ses pas (pas en double = defaut).
// Sons : uniquement des clips reels de la carte. Saut/brulure/gel n'ont
// pas de clip reel dedie : silence assume, jamais synthetise.
using System;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio
{
    /// <summary>Instantane d'etat physique/elementaire pour HUD, IA, debug.</summary>
    [Serializable]
    public sealed class EtatPhysiquePersonnageAubelia
    {
        public EtatPersonnage Etat;
        public TypeSurface Surface;
        public bool AuSol, DansEau, Glisse, Court, Brule, Mouille, Epuise;
        public float VitesseHorizontale, Froid, Oxygene, EnduranceFraction;
        public float ProfondeurEau, HauteurAuDessusSol;
        public Vector3 Vent;
    }

    [RequireComponent(typeof(MoteurPhysiquePersonnage))]
    public class PontReactionsPersonnageAubelia : MonoBehaviour
    {
        [Header("Pas reels selon surface (distance, pas timer)")]
        public float distanceParPasMarche = 1.05f;
        public float distanceParPasCourse = 1.5f;
        public float distanceParBrasse = 1.6f;
        [Range(0f, 1f)] public float volumePas = 0.45f;
        [Tooltip("Monstre lourd = pas plus forts et plus graves via volume seulement " +
                 "(aucun pitch de synthese : les variantes reelles font la variete).")]
        public float multiplicateurVolume = 1f;

        MoteurPhysiquePersonnage _moteur;
        EffetsElementaires _effets;
        Vector3 _dernierePosition;
        float _distanceAccumulee;
        float _cooldownGlisse;

        public event Action<EtatPhysiquePersonnageAubelia> EtatChange;
        EtatPersonnage _dernierEtat;
        TypeSurface _derniereSurface;

        void Awake()
        {
            _moteur = GetComponent<MoteurPhysiquePersonnage>();
            _effets = GetComponent<EffetsElementaires>();
            _dernierePosition = transform.position;
            _dernierEtat = _moteur.Etat;
            _derniereSurface = _moteur.Surface;

            _moteur.Atterrissage += SurAtterrissage;
            _moteur.EntreeEau += SurEntreeEau;
            _moteur.SortieEau += SurSortieEau;
            // Saut : aucun clip reel dedie (carte physique/saut = manquant).
        }

        void OnDestroy()
        {
            if (_moteur == null) return;
            _moteur.Atterrissage -= SurAtterrissage;
            _moteur.EntreeEau -= SurEntreeEau;
            _moteur.SortieEau -= SurSortieEau;
        }

        public EtatPhysiquePersonnageAubelia Instantane()
        {
            return new EtatPhysiquePersonnageAubelia
            {
                Etat = _moteur.Etat,
                Surface = _moteur.Surface,
                AuSol = _moteur.AuSol,
                DansEau = _moteur.DansEau,
                Glisse = _moteur.Glisse,
                Court = _moteur.Court,
                Brule = _effets != null && _effets.Brule,
                Mouille = _effets != null && _effets.Mouille,
                Epuise = _moteur.Endurance != null && _moteur.Endurance.Epuise,
                VitesseHorizontale = _moteur.VitesseHorizontale,
                Froid = _effets != null ? _effets.Froid : 0f,
                Oxygene = _moteur.Oxygene,
                EnduranceFraction = _moteur.Endurance != null
                    ? _moteur.Endurance.Fraction : 1f,
                ProfondeurEau = _moteur.ProfondeurEau,
                HauteurAuDessusSol = _moteur.HauteurAuDessusSol,
                Vent = _moteur.VentActuel
            };
        }

        void Update()
        {
            float distance = Vector3.Distance(transform.position, _dernierePosition);
            _dernierePosition = transform.position;
            _cooldownGlisse -= Time.deltaTime;

            bool nage = _moteur.Etat == EtatPersonnage.Nage ||
                        _moteur.Etat == EtatPersonnage.SousLEau;
            if ((_moteur.AuSol || nage) && _moteur.VitesseHorizontale > 0.6f)
            {
                _distanceAccumulee += distance;
                float pas = nage ? distanceParBrasse
                    : _moteur.Court ? distanceParPasCourse : distanceParPasMarche;
                if (_distanceAccumulee >= pas)
                {
                    _distanceAccumulee = 0f;
                    JouerPas(nage ? 0.8f : _moteur.Court ? 1.15f : 1f);
                }
            }
            else
            {
                _distanceAccumulee = 0f; // aucun pas en l'air, jamais
            }

            // Glisse sur glace : crissement repete, volume selon la vitesse
            // reelle, seulement quand le moteur dit qu'on glisse vraiment.
            if (_moteur.Glisse && _cooldownGlisse <= 0f)
            {
                _cooldownGlisse = 0.45f;
                JouerPas(Mathf.Clamp01(_moteur.VitesseHorizontale / 7f) + 0.3f);
            }

            if (_moteur.Etat != _dernierEtat || _moteur.Surface != _derniereSurface)
            {
                _dernierEtat = _moteur.Etat;
                _derniereSurface = _moteur.Surface;
                EtatChange?.Invoke(Instantane());
            }
        }

        void JouerPas(float multiplicateur)
        {
            bool bois = SurfacesIntegrationAubelia.SolBoisSous(transform.position);
            var surface = SurfacesIntegrationAubelia.PasPour(_moteur.Surface, bois);
            AubeliaAudio.Footstep(surface, transform.position,
                Mathf.Clamp01(volumePas * multiplicateur * multiplicateurVolume));
        }

        void SurAtterrissage()
        {
            // Atterrissage = pas de la surface reelle, force selon l'impact.
            // Petit saut = petit bruit, chute de margelle = gros bruit.
            float force = Mathf.Clamp01(_moteur.DerniereVitesseImpact / 9f);
            if (force < 0.15f) return;
            bool bois = SurfacesIntegrationAubelia.SolBoisSous(transform.position);
            AubeliaAudio.Footstep(
                SurfacesIntegrationAubelia.PasPour(_moteur.Surface, bois),
                transform.position, Mathf.Clamp01(0.35f + force * 0.6f));
        }

        void SurEntreeEau()
        {
            // Eclaboussure reelle (pas_eau) proportionnelle a la chute :
            // remplace eclaboussure_*.wav synthetises de la fontaine.
            var ev = CarteEvenementsAudioAubelia.Trouver("physique/entree-eau");
            if (ev == null || ev.Clips.Length == 0) return;
            float force = Mathf.Clamp01(Mathf.Abs(_moteur.Velocite.y) / 7f + 0.25f);
            AubeliaAudio.PlayAt(ev.Clips[UnityEngine.Random.Range(0, ev.Clips.Length)],
                transform.position, Mathf.Clamp01(ev.Volume * force));
        }

        void SurSortieEau()
        {
            var ev = CarteEvenementsAudioAubelia.Trouver("physique/sortie-eau");
            if (ev == null || ev.Clips.Length == 0) return;
            AubeliaAudio.PlayAt(ev.Clips[UnityEngine.Random.Range(0, ev.Clips.Length)],
                transform.position, ev.Volume * 0.8f);
        }
    }
}
