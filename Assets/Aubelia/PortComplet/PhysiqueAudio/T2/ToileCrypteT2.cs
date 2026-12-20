// Aubelia Online — Port complet T2, lot Physique/Elements/Son.
// Toiles d'araignee de la crypte : trainee physique reelle (force opposee
// a la velocite horizontale, comme traverser un rideau de soie), dechirement
// a la vitesse ou au feu, repousse lente. Logique reelle : marcher dedans
// ralentit (~71 % de la marche a k=4/s, simulation), courir dedans la
// dechire, une torche/zone de feu la brule, l'eau la rend lourde et
// indechirable a la course tant qu'elle est mouillee.
// Aucun design par code : la toile est une image/modele de scene bascule
// par ce composant (entiere / dechiree), jamais dessinee ici.
// Son : aucun clip reel de dechirement dans les 62 clips — silencieux
// assume et nomme (DirecteurAudioT2), jamais synthetise.
using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T2
{
    [RequireComponent(typeof(Collider))]
    public class ToileCrypteT2 : MonoBehaviour
    {
        [Tooltip("Trainee (1/s) : accel opposee = k * vitesse. 4 = toile epaisse.")]
        public float trainee = 4f;
        [Tooltip("Vitesse horizontale (m/s) qui dechire la toile en la traversant.")]
        public float vitesseDechirement = 5.2f; // entre marche 4,2 et course 6,8
        [Tooltip("Secondes avant repousse complete apres dechirement. 0 = jamais.")]
        public float delaiRepousse = 90f;
        [Tooltip("Visuel toile entiere (art de scene).")]
        public GameObject visuelEntiere;
        [Tooltip("Visuel toile dechiree (art de scene, optionnel).")]
        public GameObject visuelDechiree;

        public bool Dechiree { get; private set; }
        public bool Mouillee => _mouilleRestant > 0f;
        public event Action<ToileCrypteT2> Dechirement;
        public event Action<ToileCrypteT2> Repousse;

        readonly HashSet<MoteurPhysiquePersonnage> _dedans =
            new HashSet<MoteurPhysiquePersonnage>();
        // PERF 2026-12-16 : EffetsElementaires caché par moteur
        // (avant : GetComponent à chaque frame pour chaque occupant).
        readonly Dictionary<MoteurPhysiquePersonnage, EffetsElementaires>
            _effetsParMoteur =
                new Dictionary<MoteurPhysiquePersonnage,
                    EffetsElementaires>();
        readonly List<MoteurPhysiquePersonnage> _moteursAPurger =
            new List<MoteurPhysiquePersonnage>();
        float _timerRepousse, _mouilleRestant;

        void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
            AppliquerVisuel();
        }

        void OnTriggerEnter(Collider autre)
        {
            var moteur = autre.GetComponentInParent<MoteurPhysiquePersonnage>();
            if (moteur != null) _dedans.Add(moteur);
        }

        void OnTriggerExit(Collider autre)
        {
            var moteur = autre.GetComponentInParent<MoteurPhysiquePersonnage>();
            if (moteur != null)
            {
                _dedans.Remove(moteur);
                _effetsParMoteur.Remove(moteur);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _mouilleRestant = Mathf.Max(0f, _mouilleRestant - dt);

            if (Dechiree)
            {
                if (delaiRepousse > 0f)
                {
                    _timerRepousse -= dt;
                    if (_timerRepousse <= 0f) Repousser();
                }
                return;
            }

            // Occupant détruit dans la toile : OnTriggerExit ne part
            // pas, on purge les faux-null Unity.
            _dedans.RemoveWhere(m => m == null);
            if (_effetsParMoteur.Count > _dedans.Count)
            {
                _moteursAPurger.Clear();
                foreach (var kv in _effetsParMoteur)
                    if (kv.Key == null) _moteursAPurger.Add(kv.Key);
                foreach (var m in _moteursAPurger)
                    _effetsParMoteur.Remove(m);
                _moteursAPurger.Clear();
            }

            foreach (var moteur in _dedans)
            {
                if (moteur == null || !moteur.AuSol) continue;
                float vitesse = moteur.VitesseHorizontale;
                // Courir dedans la dechire (sauf mouillee : soie lourde).
                if (vitesse >= vitesseDechirement && !Mouillee)
                {
                    Dechirer();
                    return;
                }
                // Trainee reelle : impulsion opposee proportionnelle a la
                // velocite, bornee pour ne jamais inverser le mouvement.
                var horiz = new Vector3(moteur.Velocite.x, 0f, moteur.Velocite.z);
                if (horiz.sqrMagnitude > 0.01f)
                {
                    float frein = Mathf.Min(trainee * dt, 0.85f);
                    moteur.AppliquerImpulsion(-horiz * frein);
                }
                // Personnage en feu qui touche la toile : elle brule.
                if (!_effetsParMoteur.TryGetValue(moteur, out var effets)
                    || effets == null)
                {
                    effets = moteur.GetComponent<EffetsElementaires>();
                    if (effets != null) _effetsParMoteur[moteur] = effets;
                }
                if (effets != null && effets.Brule && !Mouillee)
                {
                    Dechirer();
                    return;
                }
            }
        }

        /// <summary>Zone de feu / torche / sort de feu : brule la toile seche.</summary>
        public bool Bruler()
        {
            if (Dechiree || Mouillee) return false;
            Dechirer();
            return true;
        }

        /// <summary>Eau (sort, seau, pluie de crypte) : toile lourde 20 s.</summary>
        public void Mouiller(float duree = 20f)
            => _mouilleRestant = Mathf.Max(_mouilleRestant, duree);

        public void Dechirer()
        {
            if (Dechiree) return;
            Dechiree = true;
            _timerRepousse = delaiRepousse;
            AppliquerVisuel();
            Dechirement?.Invoke(this);
        }

        public void Repousser()
        {
            if (!Dechiree) return;
            Dechiree = false;
            AppliquerVisuel();
            Repousse?.Invoke(this);
        }

        void AppliquerVisuel()
        {
            if (visuelEntiere != null) visuelEntiere.SetActive(!Dechiree);
            if (visuelDechiree != null) visuelDechiree.SetActive(Dechiree);
        }
    }
}
