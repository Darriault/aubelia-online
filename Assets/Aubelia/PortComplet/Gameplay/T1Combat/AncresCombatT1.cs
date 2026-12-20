using System;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T1Combat
{
    /// <summary>
    /// Ancres de combat d'un personnage/monstre (contrat IAncresCombat du
    /// runtime sorts) : torse = centre des impacts, arme = départ des
    /// projectiles et effet d'arme, pieds = anneau d'incantation/ellipse au
    /// sol, dessus de tête = nom du sort. Positions dérivées de la hauteur
    /// réelle du corps, jamais devinées au cas par cas.
    /// Les dégâts/soins sont délégués au propriétaire (JoueurT1/MonstreT1)
    /// via les callbacks, pour garder une seule source de PV.
    /// </summary>
    public sealed class AncresCombatT1 : MonoBehaviour, IAncresCombat
    {
        public float HauteurCorps = 1.8f;
        public string Element { get; set; } = "neutre";
        public bool Vivant { get; set; } = true;

        public Action<int, string, bool> SurDegats;  // montant, élément, critique
        public Action<int> SurSoin;

        Transform _torse, _arme, _pieds, _dessusTete;

        public Transform Racine => transform;
        public Transform Torse => _torse;
        public Transform Arme => _arme;
        public Transform Pieds => _pieds;
        public Transform DessusTete => _dessusTete;

        void Awake() => Construire();

        /// <summary>À rappeler si la hauteur change après Awake (monstre).</summary>
        public void Configurer(float hauteurCorps, string element)
        {
            HauteurCorps = hauteurCorps;
            Element = element;
            Construire();
        }

        void Construire()
        {
            _torse = Ancre("AncreTorse", new Vector3(0f, HauteurCorps * 0.55f, 0f));
            // Main d'arme : à hauteur de torse, décalée du corps ; le
            // projectile part d'ici, jamais du ciel ni du centre du corps.
            _arme = Ancre("AncreArme", new Vector3(0.38f, HauteurCorps * 0.62f, 0.12f));
            _pieds = Ancre("AncrePieds", new Vector3(0f, 0.03f, 0f));
            _dessusTete = Ancre("AncreDessusTete", new Vector3(0f, HauteurCorps + 0.38f, 0f));
        }

        Transform Ancre(string nom, Vector3 local)
        {
            // Recherche recursive : AncreArme peut etre reparentee
            // sur l'os de main du personnage sculpte
            // (PresentationSculptee) — transform.Find la ratait et
            // Configurer creait un doublon a la racine, le
            // projectile repartait alors de l'ancienne ancre fixe.
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == nom)
                {
                    // Reparentee (main sculptee) : ne pas ecraser
                    // sa position locale, elle suit l'arme reelle.
                    if (t.parent == transform) t.localPosition = local;
                    return t;
                }
            var go = new GameObject(nom);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = local;
            return go.transform;
        }

        public void RecevoirDegats(int montant, string element, bool critique)
            => SurDegats?.Invoke(montant, element, critique);

        public void RecevoirSoin(int montant) => SurSoin?.Invoke(montant);
    }
}
