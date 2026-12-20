// Aubelia Online — Port complet T5 FINAL, lot Physique/Elements/Son.
// Pieges physiques de donjons/endgame : plaque a vrai poids,
// rocher qui tombe en gravite reelle, dards projectiles Rigidbody,
// herse kinematic a vitesse reelle. Jamais de degats invisibles ni
// de hitscan scripté : telegraphe visible (delai + evenement pour
// l'art de scene), declenchement par masse/vitesse reelles, degats
// publies par hook combat sur la vitesse d'impact reelle.
// Sons : impacts reels en repli nomme (audit T5 donjon/pieges),
// mecanismes/chaines silencieux nommes, jamais synthetises.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T5
{
    public enum TypePiegeT5
    {
        PlaquePoids,       // masse reelle sur la plaque (bloc/personnage)
        RocherChute,       // Rigidbody libere apres telegraphe
        Dards,             // projectiles Rigidbody reels
        Herse              // descente kinematic a vitesse reelle
    }

    public class PiegePhysiqueT5 : MonoBehaviour
    {
        [Header("Piege (art pose par la scene, aucun visuel cree ici)")]
        public TypePiegeT5 type = TypePiegeT5.PlaquePoids;
        [Tooltip("Masse minimale reelle pour declencher (kg). " +
                 "Personnage ~70 kg, bloc sanctuaire 80 kg.")]
        public float masseDeclenchementKg = 40f;
        [Tooltip("Telegraphe visible avant l'effet (s) : jamais injuste.")]
        public float delaiTelegraphe = 0.6f;
        public float cooldown = 4f;
        [Tooltip("Corps liberes/projetes (rochers, dards) poses en scene.")]
        public Rigidbody[] corps;
        [Tooltip("Impulsion reelle des dards (m/s, direction = forward).")]
        public float vitesseDards = 14f;
        [Tooltip("Herse : distance et vitesse de descente reelles.")]
        public float distanceHerse = 2.4f;
        public float vitesseHerse = 3.5f;
        public Transform herse;

        [Tooltip("Directeur audio T5 (impacts reels en repli nomme).")]
        public DirecteurAudioT5 audioT5;

        public bool Arme { get; private set; } = true;
        public event Action<PiegePhysiqueT5> Telegraphe;
        public event Action<PiegePhysiqueT5> Declenche;
        /// <summary>Degats par hook combat : (vitesse impact m/s, source).</summary>
        public event Action<float, string> ImpactReel;

        float _timerTelegraphe = -1f;
        float _timerCooldown;
        float _herseRestante;
        Vector3 _herseDepart;

        void Awake()
        {
            if (herse != null) _herseDepart = herse.position;
            // Rochers/dards en sommeil cinematique jusqu'au declenchement.
            if (corps != null)
                foreach (var rb in corps)
                    if (rb != null) { rb.isKinematic = true; rb.Sleep(); }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_timerCooldown > 0f)
            {
                _timerCooldown -= dt;
                if (_timerCooldown <= 0f) Arme = true;
            }
            if (_timerTelegraphe >= 0f)
            {
                _timerTelegraphe -= dt;
                if (_timerTelegraphe < 0f) Effet();
            }
            if (_herseRestante > 0f && herse != null)
            {
                float pas = Mathf.Min(_herseRestante, vitesseHerse * dt);
                herse.position += Vector3.down * pas;
                _herseRestante -= pas;
                if (_herseRestante <= 0f && audioT5 != null)
                    audioT5.PlaqueOuPiege(herse.position);
            }
        }

        /// <summary>Contact reel : masse du corps entrant, jamais un clic.</summary>
        void OnTriggerEnter(Collider autre)
        {
            if (!Arme || _timerTelegraphe >= 0f) return;
            var rb = autre.attachedRigidbody;
            float masse = rb != null ? rb.mass : 70f; // personnage sans rb
            if (masse < masseDeclenchementKg) return;
            _timerTelegraphe = delaiTelegraphe;
            Telegraphe?.Invoke(this);
            if (audioT5 != null) audioT5.PlaqueOuPiege(transform.position);
        }

        void Effet()
        {
            Arme = false;
            _timerCooldown = cooldown;
            Declenche?.Invoke(this);
            switch (type)
            {
                case TypePiegeT5.RocherChute:
                    if (corps != null)
                        foreach (var rb in corps)
                            if (rb != null)
                            {
                                rb.isKinematic = false;
                                rb.useGravity = true;
                                rb.WakeUp();
                            }
                    break;
                case TypePiegeT5.Dards:
                    if (corps != null)
                        foreach (var rb in corps)
                            if (rb != null)
                            {
                                rb.isKinematic = false;
                                rb.useGravity = true;
                                rb.linearVelocity =
                                    transform.forward * vitesseDards;
                            }
                    break;
                case TypePiegeT5.Herse:
                    _herseRestante = distanceHerse;
                    break;
                case TypePiegeT5.PlaquePoids:
                    break; // la plaque publie, la scene/combat reagit
            }
        }

        /// <summary>Impact reel d'un corps du piege (appele par la scene
        /// ou un relais de collision) : degats sur vitesse reelle.</summary>
        public void SignalerImpact(Vector3 position, float vitesse)
        {
            ImpactReel?.Invoke(vitesse, "piege_" + type);
            if (audioT5 != null)
                audioT5.Jouer("combat/impact-critique", position,
                              Mathf.Clamp01(0.3f + vitesse / 14f));
        }

        /// <summary>Re-armer (reset d'instance de donjon).</summary>
        public void Rearmer()
        {
            Arme = true;
            _timerTelegraphe = -1f;
            _timerCooldown = 0f;
            _herseRestante = 0f;
            if (herse != null) herse.position = _herseDepart;
            if (corps != null)
                foreach (var rb in corps)
                    if (rb != null)
                    {
                        rb.linearVelocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                        rb.isKinematic = true;
                        rb.Sleep();
                    }
        }

        public List<string> Verifier()
        {
            var problemes = new List<string>();
            if (masseDeclenchementKg <= 0f)
                problemes.Add(name + " : masse de declenchement nulle " +
                              "(piege declenche par rien, illogique).");
            if (delaiTelegraphe < 0.3f)
                problemes.Add(name + " : telegraphe < 0,3 s (injuste, " +
                              "regle lisibilite RO3).");
            if ((type == TypePiegeT5.RocherChute ||
                 type == TypePiegeT5.Dards) &&
                (corps == null || corps.Length == 0))
                problemes.Add(name + " : aucun corps physique pose en scene.");
            if (type == TypePiegeT5.Herse && herse == null)
                problemes.Add(name + " : herse non posee en scene.");
            if (type == TypePiegeT5.Dards &&
                (vitesseDards < 6f || vitesseDards > 25f))
                problemes.Add(name + " : vitesse dards hors 6..25 m/s.");
            return problemes;
        }
    }
}
