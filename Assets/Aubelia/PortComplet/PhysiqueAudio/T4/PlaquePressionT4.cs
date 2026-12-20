// Aubelia Online — Port complet T4, lot Physique/Elements/Son.
// Plaque de pression des puzzles multi-elements (carriere, voile,
// sanctuaire) : vrai poids Rigidbody, jamais un interrupteur scripte.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T4
{
    /// <summary>Plaque de pression physique : vrai poids Rigidbody
    /// (bloc 65 kg = ~638 N), le personnage seul (avec equipement)
    /// peut l'enfoncer mais elle remonte quand il part — logique.</summary>
    [RequireComponent(typeof(Collider))]
    public class PlaquePressionT4 : MonoBehaviour
    {
        [Tooltip("Masse minimale pour enfoncer (kg). Bloc T4 = 65 kg.")]
        public float masseRequiseKg = 40f;
        [Tooltip("Visuel de scene de la plaque enfoncee (art pose).")]
        public GameObject visuelEnfoncee;
        [Tooltip("Visuel de scene de la plaque relevee (art pose).")]
        public GameObject visuelRelevee;

        public bool Enfoncee { get; private set; }
        public float MasseDessusKg { get; private set; }
        public event Action<bool> Changement;

        readonly HashSet<Rigidbody> _dessus = new HashSet<Rigidbody>();
        float _timerScan;

        void Awake() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider autre)
        {
            var rb = autre.GetComponentInParent<Rigidbody>();
            if (rb != null) _dessus.Add(rb);
        }

        void OnTriggerExit(Collider autre)
        {
            var rb = autre.GetComponentInParent<Rigidbody>();
            if (rb != null) _dessus.Remove(rb);
        }

        void Update()
        {
            _timerScan -= Time.deltaTime;
            if (_timerScan > 0f) return;
            _timerScan = 0.25f; // 4 Hz, budget perf
            float masse = 0f;
            _dessus.RemoveWhere(rb => rb == null);
            foreach (var rb in _dessus) masse += rb.mass;
            MasseDessusKg = masse;
            bool enfoncee = masse >= masseRequiseKg;
            if (enfoncee == Enfoncee) return;
            Enfoncee = enfoncee;
            if (visuelEnfoncee != null) visuelEnfoncee.SetActive(enfoncee);
            if (visuelRelevee != null) visuelRelevee.SetActive(!enfoncee);
            Changement?.Invoke(enfoncee);
        }
    }

}
