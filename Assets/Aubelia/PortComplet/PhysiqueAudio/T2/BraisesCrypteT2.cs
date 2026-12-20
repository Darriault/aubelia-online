// Aubelia Online — Port complet T2, lot Physique/Elements/Son.
// Zones de braises (crypte, clairiere des braises en foret) : feu reel du
// moteur existant (ZoneSurface Feu = 6 PV/s + brulure persistante 3 s
// eteinte par l'eau, objets bois qui prennent feu), extinction temporaire
// par l'eau (sort/seau/pluie) puis rallumage, ancre sonore reelle amb_feu
// branchee par DirecteurAudioT2. Traverser 2 s = 12 PV + jusqu'a 12 PV de
// brulure si on ne se mouille pas (simulation) : un raccourci qui coute,
// pas un mur invisible.
// Aucun design par code : braises/flammes en images/modeles de scene,
// bascules ici ; aucun son cree (emetteur reel seulement).
using System;
using UnityEngine;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T2
{
    public class BraisesCrypteT2 : MonoBehaviour
    {
        [Tooltip("Taille de la nappe de braises (m). Centre = position.")]
        public Vector3 taille = new Vector3(3f, 1.2f, 3f);
        [Tooltip("Visuels de flammes/braises poses par la scene.")]
        public GameObject[] visuelsFlammes;
        [Tooltip("Secondes eteintes apres un vrai arrosage, puis rallumage.")]
        public float dureeExtinction = 25f;
        [Tooltip("Ancre de l'emetteur sonore reel amb_feu (DirecteurAudioT2).")]
        public Transform ancreSon;

        public bool Allumee { get; private set; } = true;
        public event Action<bool> ChangementFeu;

        ZoneSurface _zone;
        float _timerRallumage;

        void Awake()
        {
            _zone = ZoneSurface.Creer("BraisesT2_" + name, TypeSurface.Feu,
                transform.position, taille);
            _zone.transform.SetParent(transform, true);
            if (ancreSon == null) ancreSon = transform;
        }

        void Update()
        {
            if (Allumee) return;
            _timerRallumage -= Time.deltaTime;
            if (_timerRallumage <= 0f) Rallumer();
        }

        /// <summary>
        /// Eau reelle sur les braises : zone de feu coupee, visuels coupes,
        /// passage libre pendant dureeExtinction. Le feu de crypte se
        /// rallume tout seul (braises profondes) — logique, pas un reset.
        /// </summary>
        public bool Eteindre(float duree = -1f)
        {
            if (!Allumee) return false;
            Allumee = false;
            _timerRallumage = duree > 0f ? duree : dureeExtinction;
            Appliquer();
            ChangementFeu?.Invoke(false);
            return true;
        }

        public bool Rallumer()
        {
            if (Allumee) return false;
            Allumee = true;
            Appliquer();
            ChangementFeu?.Invoke(true);
            return true;
        }

        void Appliquer()
        {
            if (_zone != null) _zone.gameObject.SetActive(Allumee);
            if (visuelsFlammes != null)
                foreach (var v in visuelsFlammes)
                    if (v != null) v.SetActive(Allumee);
        }
    }
}
