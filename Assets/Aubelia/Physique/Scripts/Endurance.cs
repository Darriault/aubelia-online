using System;
using UnityEngine;

namespace Aubelia.Physique
{
    /// <summary>
    /// Endurance (stamina) du personnage : la course, le saut et la nage
    /// rapide la consomment ; elle se regenere au repos / en marchant.
    /// Tombee a zero = epuise : plus de course tant qu'elle n'est pas
    /// remontee a 30 % (evite le clignotement course/marche).
    /// </summary>
    public class Endurance : MonoBehaviour
    {
        public float max = 100f;
        public float regenParSeconde = 15f;
        public float delaiRegen = 0.8f;      // pause apres un effort
        public float seuilReprise = 0.30f;   // fraction pour sortir de l'epuisement

        // Monstres/PNJ : la poursuite utilise la même intention
        // « courir » que le joueur ; sans ce drapeau, un monstre
        // s'épuisait après ~6 s de poursuite et retombait à sa
        // vitesse de marche en pleine chasse. Illimitee = l'effort
        // ne coûte rien (le joueur garde la vraie endurance).
        public bool Illimitee;
        public float Valeur { get; private set; }
        public float Fraction => Illimitee ? 1f : max > 0f ? Valeur / max : 0f;
        public bool Epuise { get; private set; }
        public event Action Changement;

        float _dernierEffort = -99f;

        void Awake() { Valeur = max; }

        /// <summary>Consomme en continu (course, nage rapide). False si vide.</summary>
        public bool Consommer(float parSeconde, float dt)
        {
            if (Illimitee) return true;
            if (Valeur <= 0f) { Epuise = true; return false; }
            Valeur = Mathf.Max(0f, Valeur - parSeconde * dt);
            _dernierEffort = Time.time;
            if (Valeur <= 0f) Epuise = true;
            Changement?.Invoke();
            return true;
        }

        /// <summary>Depense ponctuelle (saut). Refuse si epuise ou insuffisant.</summary>
        public bool Depenser(float cout)
        {
            if (Illimitee) return true;
            if (Epuise || Valeur < cout) return false;
            Valeur -= cout;
            _dernierEffort = Time.time;
            if (Valeur <= 0f) Epuise = true;
            Changement?.Invoke();
            return true;
        }

        public bool PeutCourir => Illimitee || (!Epuise && Valeur > 0.5f);

        void Update()
        {
            if (Valeur >= max) return;
            if (Time.time - _dernierEffort < delaiRegen) return;
            Valeur = Mathf.Min(max, Valeur + regenParSeconde * Time.deltaTime);
            if (Epuise && Fraction >= seuilReprise) Epuise = false;
            Changement?.Invoke();
        }

        public void Restaurer() { Valeur = max; Epuise = false; Changement?.Invoke(); }
    }
}
