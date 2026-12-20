// Aubelia Online — Port complet T2, lot Physique/Elements/Son.
// Brume (crypte + marais de foret + passage de la porte brume) : regles
// Godot portees — dans la brume, les monstres perdent le joueur
// (mist_zone.gd) et le joueur regenere lentement. Ici : volume logique
// avec densite, facteur de visibilite pour l'IA, regen par hook (les PV
// appartiennent au lot combat/joueur), evenements entree/sejour/sortie.
// Dissipation : la porte brume (accordage niveau 8) ou un sort appelle
// Dissiper() ; le visuel (nappes en images/modeles de scene, jamais
// genere ici) est bascule par les listes de la porte / de ce composant.
// Aucune surface physique : la brume ne ralentit pas les pieds, elle
// cache — c'est sa logique reelle.
using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T2
{
    public class ZoneBrumeT2 : MonoBehaviour
    {
        [Tooltip("Taille du volume de brume (m). Centre = position de l'objet.")]
        public Vector3 taille = new Vector3(8f, 3f, 8f);
        [Tooltip("Densite 0..1 : 1 = on ne voit pas a 3 m (crypte), 0,5 = marais.")]
        [Range(0f, 1f)] public float densite = 0.8f;
        [Tooltip("Regen PV/s dans la brume (Godot mist_zone), via hook.")]
        public float regenParSeconde = 1.5f;
        [Tooltip("Visuels de brume poses par la scene (nappes en images). " +
                 "Bascules a la dissipation, jamais crees ici.")]
        public GameObject[] visuelsBrume;

        public bool Dissipee { get; private set; }
        /// <summary>0 = invisible pour l'IA, 1 = pleine vue. Densite 0,8 -> 0,2.</summary>
        public float FacteurVisibilite => Dissipee ? 1f : 1f - densite;

        public event Action<MoteurPhysiquePersonnage> PersonnageEntre;
        public event Action<MoteurPhysiquePersonnage> PersonnageSorti;
        /// <summary>(personnage, dt, regen PV a appliquer) pendant le sejour.</summary>
        public event Action<MoteurPhysiquePersonnage, float, float> PersonnageSejour;
        public event Action ChangementDissipation;

        readonly HashSet<MoteurPhysiquePersonnage> _dedans =
            new HashSet<MoteurPhysiquePersonnage>();
        // PERF 2026-12-16 : tampons de scan réutilisés + registre
        // moteurs (avant : HashSet/List/FindObjects à chaque scan 4 Hz).
        readonly HashSet<MoteurPhysiquePersonnage> _maintenant =
            new HashSet<MoteurPhysiquePersonnage>();
        readonly List<MoteurPhysiquePersonnage> _sortis =
            new List<MoteurPhysiquePersonnage>();
        float _timerScan;

        void Update()
        {
            float dt = Time.deltaTime;
            _timerScan -= dt;
            if (_timerScan <= 0f)
            {
                _timerScan = 0.25f; // 4 Hz : budget perf T2
                VerifierEntreesSorties();
            }
            if (Dissipee) return;
            foreach (var moteur in _dedans)
                if (moteur != null)
                    PersonnageSejour?.Invoke(moteur, dt, regenParSeconde * dt);
        }

        void VerifierEntreesSorties()
        {
            var bounds = new Bounds(transform.position, taille);
            _maintenant.Clear();
            if (!Dissipee)
                foreach (var moteur in MoteurPhysiquePersonnage.Actifs)
                    if (moteur != null &&
                        bounds.Contains(moteur.transform.position + Vector3.up * 0.6f))
                        _maintenant.Add(moteur);
            foreach (var moteur in _maintenant)
                if (!_dedans.Contains(moteur)) PersonnageEntre?.Invoke(moteur);
            _sortis.Clear();
            foreach (var moteur in _dedans)
                if (!_maintenant.Contains(moteur)) _sortis.Add(moteur);
            foreach (var moteur in _sortis) PersonnageSorti?.Invoke(moteur);
            _dedans.Clear();
            foreach (var moteur in _maintenant) _dedans.Add(moteur);
        }

        public bool Contient(MoteurPhysiquePersonnage moteur)
            => !Dissipee && moteur != null && _dedans.Contains(moteur);

        /// <summary>
        /// Dissipe la brume (porte brume ouverte / sort d'ombre) : visuels
        /// de scene coupes, regen et camouflage termines, occupants signales
        /// comme sortis. Reversible pour les zones temporaires (sort).
        /// </summary>
        public void Dissiper(bool dissipee = true)
        {
            if (Dissipee == dissipee) return;
            Dissipee = dissipee;
            if (visuelsBrume != null)
                foreach (var v in visuelsBrume)
                    if (v != null) v.SetActive(!dissipee);
            if (dissipee)
            {
                foreach (var moteur in _dedans)
                    if (moteur != null) PersonnageSorti?.Invoke(moteur);
                _dedans.Clear();
            }
            ChangementDissipation?.Invoke();
        }
    }
}
