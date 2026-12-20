// Aubelia Online — Port complet T2, lot Physique/Elements/Son.
// Meteo des zones T2 avec consequences PHYSIQUES reelles, pas seulement
// visuelles : pluie forte -> sentiers en boue (x0,45), braises exterieures
// eteintes, toiles mouillees ; vent de tempete -> rafales falaises
// renforcees ; brume matinale foret -> ZoneBrumeT2 activee. Le visuel
// (pluie en images/particules de scene, ciel) appartient aux lots Monde/
// Art : ici les regles, les transitions en fondu et les hooks audio reels
// (amb_pluie via DirecteurAudioT2, jamais de tonnerre synthetise —
// silencieux nomme).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T2
{
    public enum MeteoPhysiqueT2 { Clair, Pluie, Tempete, BrumeMatinale }

    public class MeteoT2 : MonoBehaviour
    {
        [Header("Branchements (poses par la scene)")]
        public DirecteurAudioT2 directeurAudio;
        public FalaisesT2 falaises;
        [Tooltip("Sentiers qui deviennent boue sous pluie forte.")]
        public EtiquetteSurfaceT2[] sentiers;
        [Tooltip("Braises exterieures eteintes par la pluie (pas la crypte).")]
        public BraisesCrypteT2[] braisesExterieures;
        [Tooltip("Toiles mouillees par la pluie (indechirables a la course).")]
        public ToileCrypteT2[] toiles;
        [Tooltip("Brume matinale de foret (dissipee par temps clair).")]
        public ZoneBrumeT2 brumeMatinale;

        [Header("Reglages")]
        [Tooltip("Secondes de transition entre deux meteos (fondu reel).")]
        public float dureeTransition = 20f;
        [Tooltip("Pluie 0..1 au-dela de laquelle les sentiers passent en boue.")]
        [Range(0f, 1f)] public float seuilBoue = 0.65f;

        public MeteoPhysiqueT2 MeteoActuelle { get; private set; } = MeteoPhysiqueT2.Clair;
        /// <summary>Pluie courante 0..1 (fondu en cours inclus).</summary>
        public float PluieCourante { get; private set; }
        public event Action<MeteoPhysiqueT2> MeteoChangee;

        float _pluieCible;
        bool _sentiersEnBoue;
        readonly Dictionary<CouloirVentT2, float> _forcesBaseVent =
            new Dictionary<CouloirVentT2, float>();

        void Awake()
        {
            if (falaises != null && falaises.couloirs != null)
                foreach (var c in falaises.couloirs)
                    if (c != null) _forcesBaseVent[c] = c.ForceBase;
            if (brumeMatinale != null) brumeMatinale.Dissiper(true);
        }

        /// <summary>Change la meteo (cycle jour/nuit et quetes = autres lots).</summary>
        public void DefinirMeteo(MeteoPhysiqueT2 meteo)
        {
            if (meteo == MeteoActuelle) return;
            MeteoActuelle = meteo;
            switch (meteo)
            {
                case MeteoPhysiqueT2.Pluie: _pluieCible = 0.7f; break;
                case MeteoPhysiqueT2.Tempete: _pluieCible = 1f; break;
                case MeteoPhysiqueT2.BrumeMatinale: _pluieCible = 0.15f; break;
                default: _pluieCible = 0f; break;
            }
            // Vent : tempete = couloirs falaises x1,6 (plafonne par le
            // validateur a 6 m/s2 effectifs cote scene), sinon base.
            if (falaises != null && falaises.couloirs != null)
                foreach (var c in falaises.couloirs)
                    if (c != null && _forcesBaseVent.TryGetValue(c, out var baseForce))
                        c.ForceBase = meteo == MeteoPhysiqueT2.Tempete
                            ? Mathf.Min(6f, baseForce * 1.6f) : baseForce;
            if (brumeMatinale != null)
                brumeMatinale.Dissiper(meteo != MeteoPhysiqueT2.BrumeMatinale);
            MeteoChangee?.Invoke(meteo);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            float pas = dureeTransition > 0f ? dt / dureeTransition : 1f;
            PluieCourante = Mathf.MoveTowards(PluieCourante, _pluieCible, pas);
            if (directeurAudio != null)
                directeurAudio.DefinirPluie(PluieCourante);

            // Sentiers -> boue sous pluie forte, retour au sec.
            bool boue = PluieCourante >= seuilBoue;
            if (boue != _sentiersEnBoue)
            {
                _sentiersEnBoue = boue;
                if (sentiers != null)
                    foreach (var s in sentiers)
                        if (s != null)
                            s.ChangerSurface(boue ? SurfaceT2.BoueBerge
                                                  : SurfaceT2.TerreSentier);
            }
            // Pluie soutenue : braises exterieures eteintes, toiles mouillees.
            if (PluieCourante >= 0.5f)
            {
                if (braisesExterieures != null)
                    foreach (var b in braisesExterieures)
                        if (b != null && b.Allumee) b.Eteindre(60f);
                if (toiles != null)
                    foreach (var t in toiles)
                        if (t != null) t.Mouiller(30f);
            }
        }
    }
}
