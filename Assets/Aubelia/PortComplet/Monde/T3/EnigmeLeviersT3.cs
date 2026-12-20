// Aubelia Online — T3 Monde : énigme des 3 leviers (étages x7, 2026-12-15).
//
// Logique Godot (mines.gd LEVER_ORDER) : actionner Pioche, Cristal, Flamme
// dans l'ordre gravé sur la tablette déplace le rocher qui bloque la
// descente ; un mauvais levier réinitialise la séquence (sans punition).
// Ici seulement la logique + le déplacement du rocher-gate posé par le
// builder ; l'interaction (touche E, prompts) et la persistance du flag
// appartiennent aux lots système/sauvegarde. Sons réels existants
// (ui_selection / ui_confirmation / ui_erreur), aucun son par code.
using System;
using UnityEngine;
using Aubelia.Audio;

namespace Aubelia.PortComplet.Monde.T3
{
    public sealed class EnigmeLeviersT3 : MonoBehaviour
    {
        public int etage = 7;
        [Tooltip("Rocher qui bloque le couloir de descente (posé par le builder).")]
        public Transform rocherGate;
        public Vector3 deplacementRocher = new Vector3(0f, 0f, -4.5f);
        public float dureeOuverture = 1.6f;

        /// <summary>Énigme résolue : l'intégration persiste le flag et
        /// ouvre le gate "enigme:leviers_e{etage}".</summary>
        public static event Action<int> OnEnigmeResolue;

        static readonly string[] Ordre = { "pioche", "cristal", "flamme" };
        int _etape;
        bool _resolue;
        Vector3 _rocherDepart;
        float _ouverture;

        void Start()
        {
            if (rocherGate != null) _rocherDepart = rocherGate.position;
        }

        /// <summary>Actionne un levier ("pioche"/"cristal"/"flamme").
        /// Retourne vrai si la séquence avance ou se termine.</summary>
        public bool ActionnerLevier(string levier)
        {
            if (_resolue) return true;
            if (levier == Ordre[_etape])
            {
                _etape++;
                AubeliaAudio.Ui("ui_selection", 0.7f);
                if (_etape >= Ordre.Length)
                {
                    _resolue = true;
                    AubeliaAudio.Ui("ui_confirmation", 0.8f);
                    Debug.Log("[T3] Énigme des leviers résolue, étage " + etage +
                              " : le rocher de descente glisse.");
                    if (OnEnigmeResolue != null) OnEnigmeResolue(etage);
                }
                return true;
            }
            _etape = 0;
            AubeliaAudio.Ui("ui_erreur", 0.6f);
            Debug.Log("[T3] Mauvais levier (" + levier + "), étage " + etage +
                      " : la tablette dit Pioche, Cristal, Flamme.");
            return false;
        }

        /// <summary>Réapplique l'état au chargement (flag sauvegarde).</summary>
        public void DefinirResolue(bool resolue, bool immediat = false)
        {
            _resolue = resolue;
            _etape = resolue ? Ordre.Length : 0;
            if (immediat) _ouverture = resolue ? 1f : 0f;
            AppliquerRocher();
        }

        void Update()
        {
            float cible = _resolue ? 1f : 0f;
            if (Mathf.Abs(_ouverture - cible) < 0.001f) return;
            _ouverture = Mathf.MoveTowards(_ouverture, cible,
                                           Time.deltaTime / dureeOuverture);
            AppliquerRocher();
        }

        void AppliquerRocher()
        {
            if (rocherGate == null) return;
            float t = _ouverture * _ouverture * (3f - 2f * _ouverture);
            rocherGate.position = _rocherDepart + deplacementRocher * t;
            var col = rocherGate.GetComponent<Collider>();
            if (col != null) col.enabled = _ouverture < 0.6f;
        }
    }
}
