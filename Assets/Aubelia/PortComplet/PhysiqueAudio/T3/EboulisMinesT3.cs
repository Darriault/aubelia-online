// Aubelia Online — Port complet T3, lot Physique/Son (Mines).
// Eboulis de galerie : rochers/stalactites Rigidbody de scene tenus
// cinematiques, liberes en cascade (delai par rocher, impulsion aval),
// gravite et impacts reels (ReactionPhysiqueObjetAubelia : sons
// d'impact reels selon impulsion). Declencheurs logiques : poutre
// d'etai brulee/cassee, levier, boss, entree du joueur (optionnel et
// desactive par defaut : un eboulis surprise sans alerte visuelle
// serait injuste, l'alerte = art de scene). Degats aux personnages =
// hook lot combat sur l'evenement Degats des reactions + vitesse
// reelle des rochers exposee ici. Rearmement = rechargement d'etage.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T3
{
    public class EboulisMinesT3 : MonoBehaviour
    {
        [Header("Rochers de scene (cinematiques jusqu'a liberation)")]
        public Rigidbody[] rochers;
        [Tooltip("Delai de cascade entre rochers (s).")]
        public float delaiCascade = 0.18f;
        [Tooltip("Impulsion de depart vers l'aval de la galerie (m/s).")]
        public Vector3 impulsionAval = new Vector3(1.2f, 0f, 0f);
        [Tooltip("Bloque le passage apres chute (les rochers restent au sol).")]
        public bool bloquePassage = true;

        [Header("Declenchement a l'entree (alerte visuelle requise en scene)")]
        public bool declencherALEntree;
        public Vector3 tailleZoneEntree = new Vector3(4f, 3f, 4f);

        public bool Declenche { get; private set; }
        public event Action<EboulisMinesT3> EboulisDeclenche;
        /// <summary>(rocher, vitesse m/s) quand un rocher frappe fort :
        /// le lot combat decide des degats, jamais un montant scripte ici.</summary>
        public event Action<Rigidbody, float> ImpactFort;

        readonly Dictionary<Rigidbody, float> _cooldownImpact =
            new Dictionary<Rigidbody, float>();
        readonly List<Rigidbody> _rochersAPurger = new List<Rigidbody>();
        float _timerScan;

        void Awake()
        {
            if (rochers != null)
                foreach (var rb in rochers)
                    if (rb != null) rb.isKinematic = true;
        }

        void Update()
        {
            if (Declenche && declencherALEntree) { /* deja tombe */ }
            else if (!Declenche && declencherALEntree)
            {
                _timerScan -= Time.deltaTime;
                if (_timerScan <= 0f)
                {
                    _timerScan = 0.25f; // scan 4 Hz, budget perf T3
                    foreach (var moteur in MoteurPhysiquePersonnage.Actifs)
                    {
                        var local = transform.InverseTransformPoint(
                            moteur.transform.position);
                        if (Mathf.Abs(local.x) <= tailleZoneEntree.x * 0.5f &&
                            Mathf.Abs(local.y) <= tailleZoneEntree.y * 0.5f &&
                            Mathf.Abs(local.z) <= tailleZoneEntree.z * 0.5f)
                        { Liberer(); break; }
                    }
                }
            }
            if (!Declenche) return;
            // Impacts forts : vitesse reelle, cooldown par rocher.
            if (rochers == null) return;
            // Fuite 2026-12-16 : rochers détruits retirés du cooldown.
            if (_cooldownImpact.Count > rochers.Length)
            {
                _rochersAPurger.Clear();
                foreach (var kv in _cooldownImpact)
                    if (kv.Key == null) _rochersAPurger.Add(kv.Key);
                foreach (var rb in _rochersAPurger)
                    _cooldownImpact.Remove(rb);
                _rochersAPurger.Clear();
            }
            foreach (var rb in rochers)
            {
                if (rb == null || rb.isKinematic || rb.IsSleeping()) continue;
                float v = rb.linearVelocity.magnitude;
                if (v < 5f) continue;
                if (_cooldownImpact.TryGetValue(rb, out float t) &&
                    Time.time - t < 0.5f) continue;
                _cooldownImpact[rb] = Time.time;
                ImpactFort?.Invoke(rb, v);
            }
        }

        /// <summary>Libere l'eboulis (poutre cassee, levier, boss...).</summary>
        public bool Liberer()
        {
            if (Declenche) return false;
            Declenche = true;
            EboulisDeclenche?.Invoke(this);
            StartCoroutine(Cascade());
            return true;
        }

        IEnumerator Cascade()
        {
            if (rochers == null) yield break;
            foreach (var rb in rochers)
            {
                if (rb != null)
                {
                    rb.isKinematic = false;
                    rb.WakeUp();
                    rb.linearVelocity = impulsionAval;
                }
                if (delaiCascade > 0f)
                    yield return new WaitForSeconds(delaiCascade);
            }
        }

        public List<string> Verifier()
        {
            var problemes = new List<string>();
            if (rochers == null || rochers.Length == 0)
                problemes.Add(name + " : aucun rocher pose (art de scene requis).");
            else
            {
                if (rochers.Length > BudgetsPerfT3.RochersEboulisMaxParEtage)
                    problemes.Add(name + " : " + rochers.Length + " rochers > budget " +
                        BudgetsPerfT3.RochersEboulisMaxParEtage + " par etage.");
                foreach (var rb in rochers)
                {
                    if (rb == null) { problemes.Add(name + " : rocher null."); continue; }
                    if (rb.mass < 30f)
                        problemes.Add(rb.name + " : " + rb.mass + " kg, trop leger " +
                            "pour un eboulis credible (preset 120 kg).");
                    if (rb.GetComponent<ReactionPhysiqueObjetAubelia>() == null)
                        problemes.Add(rb.name + " : sans ReactionPhysiqueObjet " +
                            "(impacts reels absents).");
                }
            }
            if (declencherALEntree && tailleZoneEntree.magnitude < 1f)
                problemes.Add(name + " : zone d'entree minuscule, declenchement injuste.");
            return problemes;
        }
    }
}
