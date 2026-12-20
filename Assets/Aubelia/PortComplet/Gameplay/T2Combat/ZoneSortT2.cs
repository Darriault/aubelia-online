using System.Collections.Generic;
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T1Combat;

namespace Aubelia.PortComplet.Gameplay.T2Combat
{
    /// <summary>Configuration d'une zone de sort persistante au sol.</summary>
    public sealed class ConfigZoneT2
    {
        public string Slug;
        public Vector3 CentreSol;
        public float Rayon = 4f;
        public float Duree = 5f;
        public string Element = "neutre";
        public int DegatsParTick;          // 0 = zone de contrôle/soin seulement
        public float IntervalleTick = 0.5f;
        public StatutT2? Statut;           // posé/renouvelé à chaque tick
        public float DureeStatut = 1.5f;
        public float ForceStatut;
        public float FacteurRalentissement = 1f; // < 1 : slow dans la zone
        public int SoinParTickJoueur;      // brume/forteresse : régénération
        public bool Brume;                 // les monstres y perdent le joueur
        public int DegatsDetonation;       // à la fin de la zone (mur/forteresse)
    }

    /// <summary>
    /// Zone de sort T2 posée au sol : ellipse plate (présentateur, bottes
    /// visibles), ticks de dégâts agrégés pour l'affichage (fenêtre du
    /// runtime, plafond anti-illisibilité), statuts, ralentissement,
    /// soin du joueur dans la brume, détonation finale. Séquence Dave :
    /// télégraphe annulable (extension) -> nom/incantation -> ellipse +
    /// effet vertical (strip) -> résidu au sol -> fin nette.
    /// Les dégâts élémentaires passent par CatalogueGameplay
    /// (fort +50 %, faible 50 %, même élément 60 %).
    /// </summary>
    public sealed class ZoneSortT2 : MonoBehaviour
    {
        static readonly List<ZoneSortT2> _actives = new List<ZoneSortT2>();
        public static IReadOnlyList<ZoneSortT2> Actives => _actives;

        /// <summary>Le joueur est-il dans une brume alliée ? (perte d'aggro)</summary>
        public static bool JoueurDansBrume(Vector3 positionJoueur)
        {
            foreach (var z in _actives)
                if (z._cfg != null && z._cfg.Brume && z.Contient(positionJoueur))
                    return true;
            return false;
        }

        ConfigZoneT2 _cfg;
        CatalogueGameplay _catalogue;
        PresentateurVfxT2 _vfx;
        AgregateurDegats _agregateur;
        JoueurT1 _joueur;
        GameObject _ellipse;
        float _fin, _prochainTick;
        // PERF 2026-12-16 : copie tampon du registre MonstreT2 (même
        // sémantique instantané que FindObjectsByType, zéro alloc).
        readonly List<MonstreT2> _tamponMonstres = new List<MonstreT2>();

        List<MonstreT2> Monstres()
        {
            _tamponMonstres.Clear();
            _tamponMonstres.AddRange(MonstreT2.Actifs);
            return _tamponMonstres;
        }

        public string Slug => _cfg != null ? _cfg.Slug : "";
        public bool Contient(Vector3 position)
        {
            if (_cfg == null) return false;
            Vector3 d = position - _cfg.CentreSol; d.y = 0f;
            return d.magnitude <= _cfg.Rayon;
        }

        public void Initialiser(ConfigZoneT2 cfg, CatalogueGameplay catalogue,
            PresentateurVfxT2 vfx, JoueurT1 joueur)
        {
            _cfg = cfg;
            _catalogue = catalogue;
            _vfx = vfx;
            _joueur = joueur;
            _agregateur = new AgregateurDegats(vfx);
            transform.position = cfg.CentreSol;
            _fin = Time.time + cfg.Duree;
            _prochainTick = Time.time + cfg.IntervalleTick;
            // Ellipse plate persistante, couches back/front, sol seulement.
            _ellipse = vfx.EllipseSolRayon(cfg.CentreSol, cfg.Rayon,
                couchesBackFront: true, duree: 0f);
            _ellipse.transform.SetParent(transform, true);
            if (!_actives.Contains(this)) _actives.Add(this);
            EvenementsCombatT2.PublierZonePosee(new ZoneSortEvenementT2
            {
                Slug = cfg.Slug, CentreSol = cfg.CentreSol,
                Rayon = cfg.Rayon, Duree = cfg.Duree,
            });
        }

        void Update()
        {
            if (_cfg == null) return;
            _agregateur.TickVide();
            if (Time.time >= _fin) { Terminer(); return; }
            if (Time.time < _prochainTick) return;
            _prochainTick = Time.time + _cfg.IntervalleTick;
            Tick();
        }

        void Tick()
        {
            foreach (var m in Monstres())
            {
                if (!m.Vivant || !Contient(m.transform.position)) continue;
                if (_cfg.FacteurRalentissement < 1f)
                    m.Statuts.Appliquer(StatutT2.Ralentissement,
                        _cfg.IntervalleTick + 0.25f, _cfg.FacteurRalentissement);
                if (_cfg.Statut.HasValue)
                    m.Statuts.Appliquer(_cfg.Statut.Value,
                        _cfg.DureeStatut, _cfg.ForceStatut);
                if (_cfg.DegatsParTick > 0)
                {
                    int montant = DegatsElementaires(_cfg.DegatsParTick, m);
                    m.RecevoirDegatsT2(montant, _cfg.Element, false);
                    _agregateur.Ajouter(m.Ancres, montant, false, Time.time);
                }
            }
            if (_cfg.SoinParTickJoueur > 0 && _joueur != null
                && Contient(_joueur.transform.position))
            {
                _joueur.Soigner(_cfg.SoinParTickJoueur);
                _vfx.NombreSoin(_joueur.Ancres, _cfg.SoinParTickJoueur);
            }
        }

        int DegatsElementaires(int baseDegats, MonstreT2 cible)
        {
            float mult = _catalogue.MultiplicateurElement(
                _cfg.Element, cible.Definition.Element);
            return Mathf.Max(1, Mathf.RoundToInt(baseDegats * mult));
        }

        void Terminer()
        {
            if (_cfg.DegatsDetonation > 0)
            {
                foreach (var m in Monstres())
                {
                    if (!m.Vivant || !Contient(m.transform.position)) continue;
                    int montant = DegatsElementaires(_cfg.DegatsDetonation, m);
                    m.RecevoirDegatsT2(montant, _cfg.Element, false);
                    _vfx.ImpactTorseStrip(m.Ancres, "enduction_de_braise");
                    _agregateur.Ajouter(m.Ancres, montant, false, Time.time);
                }
            }
            _agregateur.Vider(Time.time, forcer: true);
            EvenementsCombatT2.PublierZoneTerminee(new ZoneSortEvenementT2
            {
                Slug = _cfg.Slug, CentreSol = _cfg.CentreSol,
                Rayon = _cfg.Rayon, Duree = _cfg.Duree,
            });
            Destroy(gameObject);
        }

        void OnDestroy() => _actives.Remove(this);
    }

    // Petit pont : AgregateurDegats du runtime expose Vider(maintenant).
    static class AgregateurDegatsExtensionsT2
    {
        public static void TickVide(this AgregateurDegats agregateur)
            => agregateur.Vider(Time.time);
    }
}
