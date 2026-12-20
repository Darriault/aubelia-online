// Aubelia Online — T1 Intégration (2026-12-15).
// Seuil de zone physique (porte sud ville->Abords, POI camp/mines/pont/
// stèles/lisière/crypte) : quand le JOUEUR traverse le volume, le pont
// signale la zone aux quêtes (objectif q04 « Atteindre les Abords sud »),
// change la musique (DirecteurAudioT1) et recentre la minimap.
// Porte sud : le sens de traversée décide (sortie sud = Abords, sortie
// nord = retour ville) — un simple OnTriggerEnter signalerait les Abords
// aussi en rentrant en ville. POI : entrée simple, zone du lieu.
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.PhysiqueAudio.T1;

namespace Aubelia.PortComplet.IntegrationT1
{
    [RequireComponent(typeof(Collider))]
    public sealed class DeclencheurZoneQueteT1 : MonoBehaviour
    {
        [Tooltip("Zone quêtes signalée, ex. zone_abords_sud.")]
        public string zoneQueteId = "zone_abords_sud";
        public ZoneT1 zoneAudio = ZoneT1.Abords;
        [Tooltip("Porte sud : vrai = le sens de sortie décide ville/Abords.")]
        public bool sensTraversee;
        [Tooltip("Zone signalée en ressortant vers le nord (retour ville).")]
        public string zoneRetourId = "zone_fontaine";

        PontEvenementsT1 _pont;

        void Awake()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        PontEvenementsT1 Pont =>
            _pont != null ? _pont
                          : (_pont = FindFirstObjectByType<PontEvenementsT1>());

        static bool EstJoueur(Collider autre) =>
            autre.GetComponentInParent<JoueurT1>() != null;

        void OnTriggerEnter(Collider autre)
        {
            if (sensTraversee || !EstJoueur(autre) || Pont == null) return;
            Pont.SignalerEntreeZone(zoneQueteId, zoneAudio);
        }

        void OnTriggerExit(Collider autre)
        {
            if (!sensTraversee || !EstJoueur(autre) || Pont == null) return;
            bool versSud = autre.transform.position.z < transform.position.z;
            if (versSud) Pont.SignalerEntreeZone(zoneQueteId, zoneAudio);
            else Pont.SignalerEntreeZone(zoneRetourId, ZoneT1.Ville);
        }
    }
}
