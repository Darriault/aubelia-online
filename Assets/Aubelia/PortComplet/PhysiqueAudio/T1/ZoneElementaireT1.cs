// Aubelia Online — Port complet T1, lot Physique/Elements/Son.
// Zone elementaire de base posee en ville/Abords (brasero feu, gue eau,
// plaque glace, boue terre, poche de brume) : branche le moteur existant
// (ZoneSurface / SurfaceAuSol / EffetsElementaires) et expose des
// evenements entree/sortie/sejour pour l'IA, le HUD et les quetes, sans
// toucher leurs lots. Preparation niveau 8 : les reactions sont reelles
// des T1, les zones elementaires completes arrivent en T2 (voir
// PreparationElementsT1). Aucun visuel cree ici : flammes/brume/glace en
// images/modeles poses par les scenes.
using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Physique;

namespace Aubelia.PortComplet.PhysiqueAudio.T1
{
    public enum TypeZoneElementaireT1 { Feu, Eau, Glace, TerreBoue, Brume }

    public class ZoneElementaireT1 : MonoBehaviour
    {
        public TypeZoneElementaireT1 type = TypeZoneElementaireT1.Feu;
        [Tooltip("Taille du volume (m). Centre = position de l'objet.")]
        public Vector3 taille = new Vector3(2.4f, 1.6f, 2.4f);
        [Tooltip("Eau seulement : Y monde de la surface. 0 = position Y.")]
        public float niveauEau;
        [Tooltip("Eau seulement : courant (m/s).")]
        public Vector3 courant;
        [Tooltip("Glace seulement : sol a etiqueter Glace. Vide = ce collider.")]
        public Collider solGlace;
        [Tooltip("Brume : regen par seconde via hook (0 = aucune, Godot mist_zone).")]
        public float regenBrumeParSeconde = 1.5f;

        public event Action<MoteurPhysiquePersonnage> PersonnageEntre;
        public event Action<MoteurPhysiquePersonnage> PersonnageSorti;
        /// <summary>(personnage, dt) pendant le sejour : regen brume, IA, HUD.</summary>
        public event Action<MoteurPhysiquePersonnage, float> PersonnageSejour;

        ZoneSurface _zone;
        readonly HashSet<MoteurPhysiquePersonnage> _dedans =
            new HashSet<MoteurPhysiquePersonnage>();
        readonly List<MoteurPhysiquePersonnage> _moteurs =
            new List<MoteurPhysiquePersonnage>();
        // PERF 2026-12-16 : tampons de scan réutilisés (avant :
        // HashSet + List alloués à chaque scan 4 Hz, par zone).
        readonly HashSet<MoteurPhysiquePersonnage> _maintenant =
            new HashSet<MoteurPhysiquePersonnage>();
        readonly List<MoteurPhysiquePersonnage> _sortis =
            new List<MoteurPhysiquePersonnage>();
        float _timerScan;

        void Awake()
        {
            switch (type)
            {
                case TypeZoneElementaireT1.Feu:
                    _zone = CreerZone(TypeSurface.Feu, 0f, Vector3.zero);
                    break;
                case TypeZoneElementaireT1.Eau:
                    _zone = CreerZone(
                        taille.y >= 0.95f ? TypeSurface.EauProfonde
                                          : TypeSurface.EauPeuProfonde,
                        niveauEau != 0f ? niveauEau : transform.position.y,
                        courant);
                    break;
                case TypeZoneElementaireT1.TerreBoue:
                    _zone = CreerZone(TypeSurface.Boue, 0f, Vector3.zero);
                    break;
                case TypeZoneElementaireT1.Glace:
                {
                    // La glace est un SOL (friction 3,5 + froid), pas un volume :
                    // etiquette sur le sol assigne, objets glissants via friction.
                    var cible = solGlace != null ? solGlace.gameObject : gameObject;
                    var etiquette = cible.GetComponent<EtiquetteSurfaceT1>()
                                    ?? cible.AddComponent<EtiquetteSurfaceT1>();
                    etiquette.surface = SurfaceT1.Glace;
                    etiquette.Appliquer();
                    break;
                }
                case TypeZoneElementaireT1.Brume:
                    // Pas de surface : evenements seulement (visibilite/IA/regen
                    // branches par leurs lots). Le visuel brume = art de scene.
                    break;
            }
        }

        ZoneSurface CreerZone(TypeSurface surface, float niveau, Vector3 courantZone)
        {
            var zone = ZoneSurface.Creer("ZoneT1_" + type, surface,
                transform.position, taille, niveauEau: niveau, courant: courantZone);
            zone.transform.SetParent(transform, true);
            return zone;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _timerScan -= dt;
            if (_timerScan <= 0f)
            {
                _timerScan = 0.25f; // 4 Hz : budget perf, reactions deja physiques
                _moteurs.Clear();
                _moteurs.AddRange(MoteurPhysiquePersonnage.Actifs);
                VerifierEntreesSorties();
            }
            foreach (var moteur in _dedans)
                if (moteur != null) PersonnageSejour?.Invoke(moteur, dt);
        }

        void VerifierEntreesSorties()
        {
            var bounds = new Bounds(transform.position, taille);
            _maintenant.Clear();
            foreach (var moteur in _moteurs)
            {
                if (moteur == null) continue;
                if (bounds.Contains(moteur.transform.position + Vector3.up * 0.4f))
                    _maintenant.Add(moteur);
            }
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
            => moteur != null && _dedans.Contains(moteur);
    }
}
