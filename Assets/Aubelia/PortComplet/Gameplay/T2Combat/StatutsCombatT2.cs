using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T2Combat
{
    // Statuts de combat T2, repris de monster.gd (document 4.4 Godot) :
    // slow (facteur), root, sleep, blind, mark (+dégâts reçus), burn
    // (dégâts/s). Un seul registre par combattant (monstre ou joueur) ;
    // les sorts/zones T2 posent, l'IA et les dégâts lisent. Aucun art ici :
    // l'affichage passe par le présentateur (texte doux au-dessus de la tête).

    public enum StatutT2
    {
        Ralentissement,  // facteur de vitesse (0,38 = très lent)
        Enracinement,    // ne bouge plus, peut encore frapper au contact
        Sommeil,         // ne bouge plus, ne frappe plus ; un coup le réveille
        Aveuglement,     // attaques spéciales impossibles, précision réduite
        Marque,          // +dégâts reçus (force = bonus, ex. 0,37 = +37 %)
        Brulure,         // dégâts par seconde (force = dégâts/s)
    }

    /// <summary>Registre de statuts d'un combattant, horloge Time.time.</summary>
    public sealed class RegistreStatutsT2
    {
        struct Entree { public float Fin; public float Force; }

        readonly Dictionary<StatutT2, Entree> _actifs =
            new Dictionary<StatutT2, Entree>();
        float _accumBrulure;

        /// <summary>Pose/renouvelle : garde la fin la plus lointaine et
        /// la force la plus forte. Ralentissement : la force est un
        /// facteur de vitesse (0,38 = très lent), donc la plus forte
        /// est la PLUS PETITE — garder le max laissait le slow faible
        /// écraser le slow fort.</summary>
        public void Appliquer(StatutT2 statut, float duree, float force)
        {
            float fin = Time.time + Mathf.Max(0f, duree);
            if (_actifs.TryGetValue(statut, out var e) && Time.time < e.Fin)
                _actifs[statut] = new Entree
                {
                    Fin = Mathf.Max(e.Fin, fin),
                    Force = statut == StatutT2.Ralentissement
                        ? Mathf.Min(e.Force, force)
                        : Mathf.Max(e.Force, force),
                };
            else
                _actifs[statut] = new Entree { Fin = fin, Force = force };
        }

        public bool Actif(StatutT2 statut) =>
            _actifs.TryGetValue(statut, out var e) && Time.time < e.Fin;

        public float Force(StatutT2 statut) =>
            Actif(statut) ? _actifs[statut].Force : 0f;

        /// <summary>Statuts actifs + secondes restantes, pour le HUD
        /// (buffs/debuffs visibles, audit interface 2026-12-16).</summary>
        public IEnumerable<(StatutT2 statut, float reste)> Actifs()
        {
            foreach (var kv in _actifs)
                if (Time.time < kv.Value.Fin)
                    yield return (kv.Key, kv.Value.Fin - Time.time);
        }

        public void Retirer(StatutT2 statut) => _actifs.Remove(statut);
        public void ToutRetirer() { _actifs.Clear(); _accumBrulure = 0f; }

        /// <summary>Multiplicateur de vitesse de déplacement (0 si root/sleep).</summary>
        public float FacteurVitesse
        {
            get
            {
                if (Actif(StatutT2.Enracinement) || Actif(StatutT2.Sommeil)) return 0f;
                return Actif(StatutT2.Ralentissement)
                    ? Mathf.Clamp(Force(StatutT2.Ralentissement), 0.1f, 1f)
                    : 1f;
            }
        }

        public bool PeutAgir => !Actif(StatutT2.Sommeil);
        public bool PeutAttaqueSpeciale =>
            PeutAgir && !Actif(StatutT2.Aveuglement) && !Actif(StatutT2.Enracinement);

        /// <summary>Bonus de dégâts reçus de la Marque (0 si absente).</summary>
        public float BonusDegatsRecus => Force(StatutT2.Marque);

        /// <summary>
        /// Brûlure : retourne les dégâts entiers à appliquer ce frame
        /// (accumulés, jamais de fraction affichée). L'appelant agrège
        /// l'affichage (règle Dave : pas de nombres illisibles).
        /// </summary>
        public int TickBrulure(float deltaTime)
        {
            if (!Actif(StatutT2.Brulure)) { _accumBrulure = 0f; return 0; }
            _accumBrulure += Force(StatutT2.Brulure) * deltaTime;
            int entier = Mathf.FloorToInt(_accumBrulure);
            _accumBrulure -= entier;
            return entier;
        }

        /// <summary>Un coup reçu réveille (règle Godot du sommeil).</summary>
        public void SurCoupRecu() => Retirer(StatutT2.Sommeil);
    }
}
