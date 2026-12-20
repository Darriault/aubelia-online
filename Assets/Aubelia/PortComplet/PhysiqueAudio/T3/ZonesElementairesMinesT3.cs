// Aubelia Online — Port complet T3, lot Physique/Son (Mines).
// Lave / glace / brume souterraines, sur le moteur existant :
// - Lave : volume ZoneSurface.Lave (18 PV/s + brulure, eteinte par
//   l'eau) + croute refroidie franchissable posee en scene ; eau
//   versee sur lave = vapeur qui pousse vers le haut (vent vertical
//   temporaire, evenement pour le lot VFX, visuel en images de scene).
// - Glace : sol Glace reel (glisse ~6,6 m, froid moteur), fonte
//   temporaire par feu/braise puis regel (logique reelle).
// - Brume : ZoneBrumeT2 reutilisee telle quelle sous terre
//   (visibilite monstres, regen hook), jamais reimplementee.
// Aucun visuel genere : nappes, croutes et brumes = art de scene.
using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Physique;
using Aubelia.PortComplet.PhysiqueAudio.T2;

namespace Aubelia.PortComplet.PhysiqueAudio.T3
{
    public enum TypeZoneMinesT3 { Lave, Glace, Brume }

    [Serializable]
    public sealed class ZoneMinesT3
    {
        public string Nom = "zone";
        public TypeZoneMinesT3 Type;
        public Vector3 Centre;
        public Vector3 Taille = new Vector3(6f, 2f, 6f);
        [Tooltip("Brume seulement : densite 0..1 (ZoneBrumeT2).")]
        [Range(0f, 1f)] public float DensiteBrume = 0.75f;
        [Tooltip("Visuels de scene a basculer (flammes, brume, glace fondue).")]
        public GameObject[] Visuels;
    }

    public class ZonesElementairesMinesT3 : MonoBehaviour
    {
        [Header("Zones posees par la scene (volumes ancres sur l'art)")]
        public ZoneMinesT3[] zones;
        [Tooltip("Etage courant (coherence tranche verifiee).")]
        public int etage = 1;
        [Tooltip("Duree de fonte temporaire de la glace (s).")]
        public float dureeFonteGlace = 20f;
        [Tooltip("Poussee verticale de vapeur eau-sur-lave (m/s2, 4 s).")]
        public float pousseeVapeur = 5f;

        readonly List<ZoneSurface> _volumesLave = new List<ZoneSurface>();
        readonly List<ZoneBrumeT2> _brumes = new List<ZoneBrumeT2>();
        readonly Dictionary<ZoneMinesT3, EtiquetteSurfaceT3> _glaces =
            new Dictionary<ZoneMinesT3, EtiquetteSurfaceT3>();
        float _timerFonte, _timerVapeur;
        ZoneSurface _vapeurActive;

        public event Action<ZoneMinesT3> VapeurDeclenchee;
        public event Action<bool> GlaceFondu;   // true fondu, false regel

        void Awake()
        {
            if (zones == null) return;
            foreach (var z in zones)
            {
                if (z == null) continue;
                switch (z.Type)
                {
                    case TypeZoneMinesT3.Lave:
                        var lave = ZoneSurface.Creer("LaveT3_" + z.Nom,
                            TypeSurface.Lave, z.Centre, z.Taille);
                        lave.transform.SetParent(transform, true);
                        _volumesLave.Add(lave);
                        break;
                    case TypeZoneMinesT3.Brume:
                        var go = new GameObject("BrumeT3_" + z.Nom);
                        go.transform.position = z.Centre;
                        go.transform.SetParent(transform, true);
                        var brume = go.AddComponent<ZoneBrumeT2>();
                        brume.taille = z.Taille;
                        brume.densite = z.DensiteBrume;
                        brume.visuelsBrume = z.Visuels;
                        _brumes.Add(brume);
                        break;
                    case TypeZoneMinesT3.Glace:
                        // Le sol glace lui-meme = etiquette de scene sur
                        // l'art ; ici on ne cree aucun sol invisible.
                        break;
                }
            }
        }

        void Update()
        {
            if (_timerFonte > 0f)
            {
                _timerFonte -= Time.deltaTime;
                if (_timerFonte <= 0f) BasculerGlace(false);
            }
            if (_timerVapeur > 0f)
            {
                _timerVapeur -= Time.deltaTime;
                if (_timerVapeur <= 0f && _vapeurActive != null)
                {
                    Destroy(_vapeurActive.gameObject);
                    _vapeurActive = null;
                }
            }
        }

        /// <summary>Eau versee / sort d'eau sur une nappe de lave :
        /// vapeur reelle qui pousse vers le haut 4 s (on peut s'en
        /// servir pour monter, ou etre repousse : physique, pas script).</summary>
        public bool VerserEauSurLave(ZoneMinesT3 zone)
        {
            if (zone == null || zone.Type != TypeZoneMinesT3.Lave) return false;
            if (_vapeurActive != null) Destroy(_vapeurActive.gameObject);
            _vapeurActive = ZoneSurface.Creer("VapeurT3_" + zone.Nom,
                TypeSurface.Herbe,
                zone.Centre + Vector3.up * zone.Taille.y,
                new Vector3(zone.Taille.x, zone.Taille.y * 2f, zone.Taille.z),
                vent: Vector3.up * pousseeVapeur);
            _vapeurActive.transform.SetParent(transform, true);
            _timerVapeur = 4f;
            VapeurDeclenchee?.Invoke(zone);
            return true;
        }

        /// <summary>Feu/braise sur glace souterraine : fonte temporaire,
        /// le sol redevient roche mouillee puis regele tout seul.</summary>
        public void FondreGlace(EtiquetteSurfaceT3 solGlace)
        {
            if (solGlace == null ||
                solGlace.surface != SurfaceT3.GlaceSouterraine) return;
            solGlace.ChangerSurface(SurfaceT3.RocheGalerie);
            _glaces[new ZoneMinesT3 { Nom = solGlace.name }] = solGlace;
            _timerFonte = dureeFonteGlace;
            GlaceFondu?.Invoke(true);
        }

        void BasculerGlace(bool fondu)
        {
            foreach (var sol in _glaces.Values)
                if (sol != null)
                    sol.ChangerSurface(fondu ? SurfaceT3.RocheGalerie
                                             : SurfaceT3.GlaceSouterraine);
            if (!fondu) _glaces.Clear();
            GlaceFondu?.Invoke(fondu);
        }

        public IReadOnlyList<ZoneBrumeT2> Brumes => _brumes;
        public int NombreNappesLave => _volumesLave.Count;

        public List<string> Verifier()
        {
            var problemes = new List<string>();
            var tranche = EtagesMinesT3.TrancheDe(etage);
            if (tranche == null)
            {
                problemes.Add(name + " : etage " + etage + " hors 1-50.");
                return problemes;
            }
            if (zones == null) return problemes;
            foreach (var z in zones)
            {
                if (z == null) { problemes.Add(name + " : zone null."); continue; }
                if (z.Taille.x < 1f || z.Taille.z < 1f)
                    problemes.Add(z.Nom + " : zone trop petite pour etre lisible.");
                // Coherence tranche : pas de lave aux etages de glace
                // sauf coeur mixte 41-50 (poches nommees par la scene).
                if (z.Type == TypeZoneMinesT3.Lave &&
                    tranche.Element == ElementMinesT3.GlaceProfonde)
                    problemes.Add(z.Nom + " : lave en tranche glace 21-30 " +
                        "(incoherence a assumer en scene ou retirer).");
                if (z.Type == TypeZoneMinesT3.Glace &&
                    tranche.Element == ElementMinesT3.Lave)
                    problemes.Add(z.Nom + " : glace en tranche lave 31-40 " +
                        "(fondrait : incoherence a assumer ou retirer).");
                if (z.Type == TypeZoneMinesT3.Brume &&
                    (z.DensiteBrume < 0.2f || z.DensiteBrume > 0.95f))
                    problemes.Add(z.Nom + " : densite brume hors 0,2-0,95.");
            }
            if (pousseeVapeur > 9f)
                problemes.Add(name + " : vapeur " + pousseeVapeur +
                    " m/s2, ascenseur gratuit illogique (max ~5).");
            return problemes;
        }
    }
}
