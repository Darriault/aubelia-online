// Aubelia Online — Port complet T4, lot Physique/Elements/Son.
// Environnements elementaires a GRANDE ECHELLE (cartes 6+12), sur le
// moteur existant, rien reimplemente :
// - LAVE (Terres de braise) : ZoneSurface.Lave 18 PV/s + brulure
//   persistante eteinte par l'eau ; croutes refroidies franchissables
//   posees en scene ; eau versee = vapeur reelle (+5 m/s2, 4 s).
// - GLACE (Val de Givre) : sol Glace reel, accel 3,5 -> glisse ~6,6 m
//   depuis la course (6,8 m/s), froid moteur -18 % max ; fonte par
//   feu/braise puis regel ; objets friction 0,02, ils filent.
// - BRUME (Marais) : ZoneBrumeT2 reutilisee (cache aux monstres,
//   regen 1,5 PV/s par hook) ; vent fort ou aube la REVELENT par
//   moments (dissipation temporaire, jamais definitive hors gate).
// - VENT (Hautes-Pierres, crevasse) : couloirs a rafales deterministes
//   (moteur x1,6 en l'air / x0,55 au sol) ; rafale 3,5 m/s2 = derive
//   ~1,26 m sur un saut, plafond valide 6 m/s2, accalmie reelle.
// - TERRE (Hautes-Pierres) : eboulis Rigidbody liberes en cascade,
//   rochers poussables ; gravite et impacts reels, degats par hook.
// - RONCES (Foret profonde) : nappe Feu reelle derriere les ronces
//   qui brulent (6 PV/s + brulure eteinte par l'eau), extinction
//   temporaire par eau/pluie puis rallumage si sec.
// - EAU (lac, tourbieres) : volumes eau + courant, nage/patauge
//   moteur ; gele par la gate glace (zone d'eau coupee, pont pose).
// Aucun visuel genere : nappes, croutes, brumes, ronces = art de
// scene au niveau des references (RO3/Corepunk), pose par Monde/Art.
using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Physique;
using Aubelia.PortComplet.PhysiqueAudio.T2;

namespace Aubelia.PortComplet.PhysiqueAudio.T4
{
    public enum TypeZoneT4
    {
        Lave, CendreChaude, Glace, Brume, Vent, Ronces, Eau, Eboulis
    }

    [Serializable]
    public sealed class ZoneT4
    {
        public string Nom = "zone";
        public TypeZoneT4 Type;
        public Vector3 Centre;
        [Tooltip("Grande echelle T4 : une nappe de carte fait 12-40 m.")]
        public Vector3 Taille = new Vector3(16f, 3f, 16f);
        [Tooltip("Brume : densite 0..1. Vent : force de base m/s2 (<= 6). " +
                 "Eau : courant m/s le long de Direction.")]
        public float Intensite = 0.8f;
        [Tooltip("Vent/eau/eboulis : direction horizontale (normalisee).")]
        public Vector3 Direction = Vector3.right;
        [Tooltip("Eau seulement : Y monde de la surface.")]
        public float NiveauEau;
        [Tooltip("Visuels de scene a basculer (flammes, brume, glace fondue).")]
        public GameObject[] Visuels;
        [Tooltip("Eboulis seulement : rochers Rigidbody de scene, tenus " +
                 "cinematiques jusqu'a LibererEboulis().")]
        public Rigidbody[] Rochers;
    }

    public class EnvironnementsElementairesT4 : MonoBehaviour
    {
        [Header("Carte chargee (catalogue CartesElementairesT4)")]
        public string carteId = "elem_hiver";
        [Header("Zones posees par la scene (volumes ancres sur l'art)")]
        public ZoneT4[] zones;

        [Header("Reactions (logique reelle, valeurs de depart simulees)")]
        [Tooltip("Fonte temporaire d'une zone glace par feu/braise (s).")]
        public float dureeFonteGlace = 20f;
        [Tooltip("Poussee verticale de vapeur eau-sur-lave (m/s2, 4 s).")]
        public float pousseeVapeur = 5f;
        [Tooltip("Revelation brume par vent/aube : duree (s) avant retour.")]
        public float dureeRevelationBrume = 12f;
        [Tooltip("Extinction ronces par eau : duree (s) avant rallumage sec.")]
        public float dureeExtinctionRonces = 15f;

        readonly List<ZoneSurface> _volumes = new List<ZoneSurface>();
        readonly List<ZoneBrumeT2> _brumes = new List<ZoneBrumeT2>();
        readonly Dictionary<ZoneT4, ZoneSurface> _ventParZone =
            new Dictionary<ZoneT4, ZoneSurface>();
        readonly Dictionary<ZoneT4, ZoneSurface> _feuParZone =
            new Dictionary<ZoneT4, ZoneSurface>();
        float _timerFonte, _timerVapeur, _timerRevelation, _timerRonces;
        ZoneSurface _vapeurActive;
        bool _glaceFondu, _brumeRevelee, _roncesEteintes;

        public CarteT4 Carte => CartesElementairesT4.De(carteId);
        /// <summary>Force de vent courante max (audio/UI, rafales reelles).</summary>
        public float VentCourantMax { get; private set; }
        public bool BrumeRevelee => _brumeRevelee;

        public event Action<ZoneT4> VapeurDeclenchee;
        public event Action<bool> GlaceFondu;        // true fondu, false regel
        public event Action<bool> BrumeRevelation;   // true revelee, false retour
        public event Action<bool> RoncesFeu;         // true brule, false eteint
        public event Action<ZoneT4> EboulisDeclenche;

        void Awake()
        {
            if (zones == null) return;
            foreach (var z in zones)
            {
                if (z == null) continue;
                switch (z.Type)
                {
                    case TypeZoneT4.Lave:
                        AjouterVolume(z, TypeSurface.Lave); break;
                    case TypeZoneT4.CendreChaude:
                    case TypeZoneT4.Ronces:
                        _feuParZone[z] = AjouterVolume(z, TypeSurface.Feu);
                        break;
                    case TypeZoneT4.Eau:
                        AjouterVolume(z,
                            z.Taille.y > 1.2f ? TypeSurface.EauProfonde
                                              : TypeSurface.EauPeuProfonde,
                            z.NiveauEau,
                            DirectionDe(z) * Mathf.Clamp(z.Intensite, 0f, 3.2f));
                        break;
                    case TypeZoneT4.Vent:
                        _ventParZone[z] = ZoneSurface.Creer("VentT4_" + z.Nom,
                            TypeSurface.Herbe, z.Centre, z.Taille,
                            vent: DirectionDe(z) * ForceVent(z));
                        _ventParZone[z].transform.SetParent(transform, true);
                        _volumes.Add(_ventParZone[z]);
                        break;
                    case TypeZoneT4.Brume:
                        var go = new GameObject("BrumeT4_" + z.Nom);
                        go.transform.SetParent(transform, false);
                        go.transform.position = z.Centre;
                        var brume = go.AddComponent<ZoneBrumeT2>();
                        brume.taille = z.Taille;
                        brume.densite = Mathf.Clamp01(z.Intensite);
                        brume.visuelsBrume = z.Visuels;
                        _brumes.Add(brume);
                        break;
                    case TypeZoneT4.Eboulis:
                        if (z.Rochers != null)
                            foreach (var rb in z.Rochers)
                                if (rb != null) rb.isKinematic = true;
                        break;
                    case TypeZoneT4.Glace:
                        // Sol Glace reel = EtiquetteSurfaceT4 posee sur
                        // l'art du lac ; ici on ne garde que la fonte.
                        break;
                }
            }
        }

        ZoneSurface AjouterVolume(ZoneT4 z, TypeSurface type,
            float niveauEau = 0f, Vector3 courant = default)
        {
            var volume = ZoneSurface.Creer("ZoneT4_" + z.Nom, type,
                z.Centre, z.Taille, niveauEau, courant);
            volume.transform.SetParent(transform, true);
            _volumes.Add(volume);
            return volume;
        }

        static Vector3 DirectionDe(ZoneT4 z)
        {
            var d = new Vector3(z.Direction.x, 0f, z.Direction.z);
            return d.sqrMagnitude > 0.001f ? d.normalized : Vector3.right;
        }

        static float ForceVent(ZoneT4 z) => Mathf.Clamp(z.Intensite, 0f, 6f);

        void Update()
        {
            float dt = Time.deltaTime;
            // Rafales deterministes : accalmie reelle, jamais d'inversion.
            VentCourantMax = 0f;
            foreach (var paire in _ventParZone)
            {
                float baseForce = ForceVent(paire.Key);
                float rafale = 0.45f + 0.55f *
                    (0.5f + 0.5f * Mathf.Sin(Time.time * 0.9f +
                        paire.Key.Centre.x * 0.13f + paire.Key.Centre.z * 0.07f));
                float force = baseForce * rafale;
                paire.Value.vent = DirectionDe(paire.Key) * force;
                if (force > VentCourantMax) VentCourantMax = force;
            }
            if (_timerFonte > 0f && (_timerFonte -= dt) <= 0f && _glaceFondu)
            { _glaceFondu = false; GlaceFondu?.Invoke(false); }
            if (_timerVapeur > 0f && (_timerVapeur -= dt) <= 0f &&
                _vapeurActive != null)
            { _vapeurActive.vent = Vector3.zero; _vapeurActive = null; }
            if (_timerRevelation > 0f && (_timerRevelation -= dt) <= 0f &&
                _brumeRevelee)
                RevelerBrume(false);
            if (_timerRonces > 0f && (_timerRonces -= dt) <= 0f &&
                _roncesEteintes)
                DefinirRonces(true);
        }

        // ---- Reactions elementaires (appelees par sorts/objets/gates) ----

        /// <summary>Eau versee sur lave : vapeur reelle qui pousse vers
        /// le haut (montee possible ou repoussee, physique pas script).
        /// La brulure du personnage est eteinte par l'eau (moteur).</summary>
        public void EauSurLave(ZoneT4 zoneLave)
        {
            if (zoneLave == null || zoneLave.Type != TypeZoneT4.Lave) return;
            if (_vapeurActive == null)
            {
                _vapeurActive = ZoneSurface.Creer("VapeurT4_" + zoneLave.Nom,
                    TypeSurface.Herbe, zoneLave.Centre +
                    Vector3.up * (zoneLave.Taille.y * 0.5f + 1.5f),
                    new Vector3(zoneLave.Taille.x, 4f, zoneLave.Taille.z),
                    vent: Vector3.up * pousseeVapeur);
                _vapeurActive.transform.SetParent(transform, true);
            }
            _vapeurActive.vent = Vector3.up * pousseeVapeur;
            _timerVapeur = 4f;
            VapeurDeclenchee?.Invoke(zoneLave);
        }

        /// <summary>Feu/braise sur glace : fonte temporaire, regel ensuite
        /// (le froid de la carte reprend ses droits, logique reelle).</summary>
        public void FondreGlace()
        {
            _timerFonte = dureeFonteGlace;
            if (!_glaceFondu) { _glaceFondu = true; GlaceFondu?.Invoke(true); }
        }

        /// <summary>Vent fort / aube / lumiere : la brume revele ce
        /// qu'elle cachait, puis revient (hors gate brume permanente).</summary>
        public void RevelerBrume(bool revelee = true)
        {
            _brumeRevelee = revelee;
            _timerRevelation = revelee ? dureeRevelationBrume : 0f;
            foreach (var brume in _brumes)
                if (brume != null) brume.Dissiper(revelee);
            BrumeRevelation?.Invoke(revelee);
        }

        /// <summary>Eau/pluie sur ronces en feu : extinction temporaire,
        /// rallumage quand c'est sec. Le feu eteint = passage libre.</summary>
        public void EteindreRonces() => DefinirRonces(false);

        void DefinirRonces(bool brule)
        {
            _roncesEteintes = !brule;
            _timerRonces = brule ? 0f : dureeExtinctionRonces;
            foreach (var paire in _feuParZone)
                if (EstRonces(paire.Key) && paire.Value != null)
                    paire.Value.gameObject.SetActive(brule);
            RoncesFeu?.Invoke(brule);
        }

        static bool EstRonces(ZoneT4 z) => z.Type == TypeZoneT4.Ronces;

        /// <summary>Eboulis terre : rochers liberes en cascade, gravite
        /// et impacts reels. Degats personnages = hook combat sur
        /// vitesse reelle, jamais un montant scripte.</summary>
        public void LibererEboulis(ZoneT4 zone)
        {
            if (zone == null || zone.Type != TypeZoneT4.Eboulis ||
                zone.Rochers == null) return;
            StartCoroutine(CascadeEboulis(zone));
            EboulisDeclenche?.Invoke(zone);
        }

        System.Collections.IEnumerator CascadeEboulis(ZoneT4 zone)
        {
            foreach (var rb in zone.Rochers)
            {
                if (rb == null) continue;
                rb.isKinematic = false;
                rb.WakeUp();
                rb.AddForce(DirectionDe(zone) * rb.mass * 1.2f,
                    ForceMode.Impulse);
                yield return new WaitForSeconds(0.18f);
            }
        }

        /// <summary>Visibilite IA combinee des brumes (1 = pleine vue).</summary>
        public float FacteurVisibiliteBrume()
        {
            float facteur = 1f;
            foreach (var brume in _brumes)
                if (brume != null)
                    facteur = Mathf.Min(facteur, brume.FacteurVisibilite);
            return facteur;
        }

        public List<string> Verifier()
        {
            var problemes = new List<string>();
            var carte = Carte;
            if (carte == null)
                problemes.Add("carteId inconnu : " + carteId +
                    " (catalogue 6+12).");
            if (zones == null || zones.Length == 0)
            {
                problemes.Add(carteId + " : aucune zone posee, " +
                    "l'environnement T4 ne joue pas.");
                return problemes;
            }
            bool aDominant = false;
            foreach (var z in zones)
            {
                if (z == null) continue;
                if (z.Taille.x < 4f || z.Taille.z < 4f)
                    problemes.Add(z.Nom + " : zone trop petite (" +
                        z.Taille.x + "x" + z.Taille.z +
                        " m), T4 = grande echelle, jamais coincé.");
                if (z.Type == TypeZoneT4.Vent && z.Intensite > 6f)
                    problemes.Add(z.Nom + " : vent " + z.Intensite +
                        " m/s2 > plafond 6 (injuste en saut).");
                if (z.Type == TypeZoneT4.Brume &&
                    (z.Intensite < 0f || z.Intensite > 1f))
                    problemes.Add(z.Nom + " : densite brume hors 0..1.");
                if (z.Type == TypeZoneT4.Eboulis &&
                    (z.Rochers == null || z.Rochers.Length == 0))
                    problemes.Add(z.Nom + " : eboulis sans rocher pose.");
                if (carte != null && Correspond(z.Type, carte.Environnement))
                    aDominant = true;
                // Incoherences de carte a assumer en scene ou retirer.
                if (carte != null &&
                    carte.Environnement == EnvironnementT4.Glace &&
                    z.Type == TypeZoneT4.Lave)
                    problemes.Add(z.Nom + " : lave en carte glace " +
                        "(a assumer : source chaude, ou retirer).");
                if (carte != null &&
                    carte.Environnement == EnvironnementT4.Lave &&
                    z.Type == TypeZoneT4.Glace)
                    problemes.Add(z.Nom + " : glace en carte lave " +
                        "(elle fondrait : incoherent).");
            }
            if (carte != null && !aDominant)
                problemes.Add(carteId + " : aucune zone de l'environnement " +
                    "dominant " + carte.Environnement + " posee.");
            return problemes;
        }

        static bool Correspond(TypeZoneT4 type, EnvironnementT4 env)
        {
            switch (env)
            {
                case EnvironnementT4.Glace: return type == TypeZoneT4.Glace ||
                    type == TypeZoneT4.Eau;
                case EnvironnementT4.Ronces: return type == TypeZoneT4.Ronces;
                case EnvironnementT4.Lave: return type == TypeZoneT4.Lave ||
                    type == TypeZoneT4.CendreChaude;
                case EnvironnementT4.Brume: return type == TypeZoneT4.Brume;
                case EnvironnementT4.Terre: return type == TypeZoneT4.Eboulis;
                default: return type == TypeZoneT4.Brume ||
                    type == TypeZoneT4.Eau; // Lumiere : brume a reveler
            }
        }
    }
}
