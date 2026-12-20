// Aubelia Online — Port complet T1, lot Physique/Elements/Son.
// Butin au sol ramassable : tombe pour de vrai (arc depuis le monstre,
// rebond faible, roule/glisse selon la surface, flotte ou coule selon
// ReactionPhysiqueObjetAubelia), se pose, puis aimant doux + ramassage
// quand le joueur approche. Le ramassage passe par un HOOK : l'inventaire
// (lot interface/equipement) decide d'accepter (place, poids) — ce
// composant ne touche jamais l'inventaire lui-meme. Sons reels seulement :
// ui_cuir (repli ramassage) + ui_pieces (or), carte monde/ramassage, monde/or.
// Aucun design par code : l'objet visible (sac, piece, item 3D) est pose
// par la scene/le lot combat ; ici mecanique + hook seulement.
using System;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.Physique;
using Aubelia.PortComplet.Gameplay.T1Combat;

namespace Aubelia.PortComplet.PhysiqueAudio.T1
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class ButinAuSolT1 : MonoBehaviour
    {
        [Header("Contenu (donnees, pas d'inventaire ici)")]
        public string idItem = "";        // slug catalogue items, "" = or seulement
        public int quantite = 1;
        public int or = 0;
        public string libelle = "Butin";

        [Header("Physique de chute")]
        public float masseKg = 0.8f;
        [Tooltip("Delai avant ramassage possible (le temps de voir tomber).")]
        public float delaiRamassage = 0.55f;
        [Tooltip("Duree de vie au sol (s, 0 = jusqu'au ramassage).")]
        public float dureeDeVie = 180f;

        [Header("Ramassage")]
        public float rayonAimant = 2.6f;      // commence a glisser vers le joueur
        public float rayonRamassage = 1.15f;  // ramasse a cette distance
        public float vitesseAimant = 3.2f;
        [Tooltip("Joueur vise. Vide = JoueurT1 de la scene (repli " +
                 "prototype sans JoueurT1 : premier moteur trouve).")]
        public Transform joueur;

        /// <summary>
        /// Hook inventaire : retourner true si le butin est accepte.
        /// Non branche = ramasse quand meme (demo) + evenement Ramasse.
        /// </summary>
        public Func<ButinAuSolT1, bool> Accepter;
        public event Action<ButinAuSolT1> Ramasse;
        public event Action<ButinAuSolT1> Expire;

        Rigidbody _rb;
        float _age, _cooldownRefus, _timerScan;
        bool _termine;

        void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _rb.mass = masseKg;
            _rb.linearDamping = 0.25f;
            _rb.angularDamping = 0.8f;
            _rb.sleepThreshold = 0.1f;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var reaction = GetComponent<ReactionPhysiqueObjetAubelia>()
                           ?? gameObject.AddComponent<ReactionPhysiqueObjetAubelia>();
            reaction.volumeDeplace = 0.01f;   // petit objet : coule lentement
            reaction.hauteurObjet = 0.25f;
            reaction.inflammable = false;
        }

        /// <summary>Configure puis lance depuis un monstre/coffre (arc reel).</summary>
        public void LancerDepuis(Vector3 origine, string item, int qte, int piecesOr,
            string nom, float forceArc = 1f)
        {
            idItem = item; quantite = qte; or = piecesOr; libelle = nom;
            transform.position = origine + Vector3.up * 0.7f;
            _age = 0f; _termine = false;
            Vector2 alea = UnityEngine.Random.insideUnitCircle;
            _rb.WakeUp();
            _rb.linearVelocity = new Vector3(alea.x * 1.4f, 2.6f, alea.y * 1.4f)
                                 * forceArc;
            _rb.angularVelocity = UnityEngine.Random.insideUnitSphere * 4f;
        }

        void FixedUpdate()
        {
            if (_termine) return;
            float dt = Time.fixedDeltaTime;
            _age += dt;
            _cooldownRefus -= dt;
            if (dureeDeVie > 0f && _age > dureeDeVie)
            {
                _termine = true;
                Expire?.Invoke(this);
                gameObject.SetActive(false); // pool du lot combat, pas Destroy
                return;
            }
            if (_age < delaiRamassage) return;

            if (joueur == null)
            {
                _timerScan -= dt;
                if (_timerScan > 0f) return;
                _timerScan = 0.5f; // scan rare : budget perf
                // Logique 2026-12-16 : viser le JOUEUR, pas le premier
                // moteur venu (monstre/PNJ = aimant + ramassage auto
                // sur lui). Repli premier moteur seulement sans
                // JoueurT1 en scène (prototype physique).
                var joueurT1 = FindFirstObjectByType<JoueurT1>();
                if (joueurT1 != null) joueur = joueurT1.transform;
                else if (MoteurPhysiquePersonnage.Actifs.Count > 0)
                    joueur = MoteurPhysiquePersonnage.Actifs[0].transform;
                if (joueur == null) return;
            }

            Vector3 vers = joueur.position + Vector3.up * 0.6f - transform.position;
            float distance = vers.magnitude;
            if (distance <= rayonRamassage && _cooldownRefus <= 0f)
            {
                TenterRamassage();
                return;
            }
            if (distance <= rayonAimant)
            {
                // Aimant seulement une fois pose (pas pendant l'arc de chute) :
                // vitesse horizontale douce, la gravite garde la main en Y.
                bool pose = _rb.IsSleeping() || _rb.linearVelocity.magnitude < 1.2f;
                if (pose)
                {
                    Vector3 v = _rb.linearVelocity;
                    Vector3 cible = vers.normalized * vitesseAimant;
                    _rb.WakeUp();
                    _rb.linearVelocity = new Vector3(cible.x,
                        Mathf.Max(v.y, 0.4f), cible.z);
                }
            }
        }

        void TenterRamassage()
        {
            bool accepte = Accepter == null || Accepter(this);
            if (!accepte)
            {
                // Inventaire plein : le butin reste au sol, re-essai plus tard.
                _cooldownRefus = 1.5f;
                AubeliaAudio.Ui("ui_erreur", 0.45f);
                return;
            }
            _termine = true;
            var ev = CarteEvenementsAudioAubelia.Trouver("monde/ramassage");
            if (ev != null && ev.Clips.Length > 0)
                AubeliaAudio.PlayAt(ev.Clips[0], transform.position, ev.Volume);
            if (or > 0) AubeliaAudio.Ui("ui_pieces", 0.65f);
            Ramasse?.Invoke(this);
            gameObject.SetActive(false); // pool, jamais Destroy en pleine boucle
        }
    }
}
