// Aubelia Online — Port complet T3, lot Physique/Son (Mines).
// Porte/grille de boss-gate (etages 10/20/30/40/50) : cinematique
// lourde qui coulisse/souleve lentement (art de scene deplace, jamais
// genere), collider actif pendant toute l'ouverture et coupe seulement
// a la fin (on ne traverse pas une grille a moitie ouverte). Verrou :
// flag de victoire du boss (EtagesMinesT3) lu dans le registre de
// flags existant ; refus nomme le boss a vaincre, aucun chemin inutile.
// Naissance ouverte si le flag est deja vrai (rechargement d'etage).
// Son grille lourde = silencieux nomme, repli ui_porte reel seulement.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T3
{
    public class PorteBossGateT3 : MonoBehaviour
    {
        [Header("Boss-gate desservi (10/20/30/40/50)")]
        public int etageBoss = 10;
        [Header("Battant de scene (grille/porte posee par le lot Monde)")]
        public Transform battant;
        [Tooltip("Deplacement monde du battant ouvert (coulisse/souleve).")]
        public Vector3 deplacementOuvert = new Vector3(0f, 3.2f, 0f);
        [Tooltip("Duree d'ouverture lente et lourde (s).")]
        public float dureeOuverture = 3.5f;
        public Collider[] collidersFermes;

        Vector3 _positionFermee;
        float _progression;
        bool _enOuverture;
        public bool Ouverte => _progression >= 1f;
        public bool EnOuverture => _enOuverture;
        public float Progression => _progression;
        public event Action<PorteBossGateT3> OuvertureTerminee;
        public event Action<PorteBossGateT3, string> Refus;  // raison lisible

        BossGateT3 Gate => EtagesMinesT3.BossGateDe(etageBoss);

        void Awake()
        {
            if (battant != null) _positionFermee = battant.position;
            _progression = BossVaincu() ? 1f : 0f;
            AppliquerProgression(_progression);
        }

        public bool BossVaincu()
        {
            var gate = Gate;
            var registre = RegistreFlagsPhysiqueAudio.Courant;
            return gate != null && registre != null &&
                   registre.Lire(gate.FlagVictoire);
        }

        /// <summary>Le lot combat signale la victoire : flag ecrit,
        /// ouverture lancee. C'est le seul chemin d'ouverture.</summary>
        public bool SignalerBossVaincu()
        {
            var gate = Gate;
            if (gate == null) return false;
            RegistreFlagsPhysiqueAudio.Courant?.Ecrire(gate.FlagVictoire, true);
            return Ouvrir();
        }

        /// <summary>Tentative d'ouverture (interaction joueur) : refuse
        /// avec la raison exacte si le boss vit encore.</summary>
        public bool Ouvrir()
        {
            if (Ouverte || _enOuverture) return Ouverte;
            var gate = Gate;
            if (gate == null)
            {
                Refus?.Invoke(this, "Etage " + etageBoss +
                    " sans boss-gate (multiples de 10 seulement).");
                return false;
            }
            if (!BossVaincu())
            {
                Refus?.Invoke(this, "Grille scellee : vaincre " +
                    gate.Libelle + " (etage " + gate.Etage + ") d'abord.");
                return false;
            }
            _enOuverture = true;
            return true;
        }

        void Update()
        {
            if (!_enOuverture) return;
            _progression = Mathf.Min(1f,
                _progression + Time.deltaTime / Mathf.Max(0.1f, dureeOuverture));
            // Ease lente aux deux bouts : masse reelle, pas un panneau UI.
            float t = _progression * _progression * (3f - 2f * _progression);
            AppliquerProgression(t, couperColliders: _progression >= 1f);
            if (_progression >= 1f)
            {
                _enOuverture = false;
                OuvertureTerminee?.Invoke(this);
            }
        }

        void AppliquerProgression(float t, bool couperColliders = true)
        {
            if (battant != null)
                battant.position = _positionFermee + deplacementOuvert * t;
            if (collidersFermes != null)
                foreach (var c in collidersFermes)
                    if (c != null) c.enabled = !(couperColliders && t >= 1f);
        }

        public List<string> Verifier()
        {
            var problemes = new List<string>();
            if (Gate == null)
                problemes.Add(name + " : etage " + etageBoss +
                    " n'est pas un boss-gate (10/20/30/40/50).");
            if (battant == null)
                problemes.Add(name + " : battant non pose (art de scene requis).");
            if (deplacementOuvert.magnitude < 1.5f)
                problemes.Add(name + " : deplacement ouvert < 1,5 m, " +
                    "passage joueur impossible.");
            if (collidersFermes == null || collidersFermes.Length == 0)
                problemes.Add(name + " : aucun collider ferme, grille traversable.");
            if (dureeOuverture < 1f)
                problemes.Add(name + " : ouverture trop rapide pour une " +
                    "grille lourde (min 1 s, vise 3,5 s).");
            return problemes;
        }
    }
}
