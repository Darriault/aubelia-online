using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Combat;

namespace Aubelia.PortComplet.Gameplay.T3Combat
{
    /// <summary>Configuration d'une zone de sort T3 posée au sol.</summary>
    public sealed class ConfigZoneT3
    {
        public string Slug;
        public Vector3 CentreSol;
        public float Rayon = 4f;
        public float Duree = 5f;
        public string Element = "neutre";
        public int DegatsParTick;
        public float IntervalleTick = 0.55f;
        public StatutT2? Statut;
        public float DureeStatut = 1.5f;
        public float ForceStatut;
        public float FacteurRalentissement = 1f;
        public int SoinParTickJoueur;
        public int DegatsDetonation;      // fin de zone ou Détonation de rune
        public float ForceAspiration;     // m/s vers le centre (vortex, montagne)
        public bool Piege;                // double inscription : déclenche à l'entrée
        public Action<Vector3> SurDeclenchement;
        // Croix/Lever : dégâts pleins contre l'élément favori (ombre),
        // facteur réduit contre les autres (player.gd off_element_factor).
        public string ElementFavori;
        public float FacteurHorsFavori = 1f;
        public bool Silence;              // silence tissé / voile : spéciales bloquées
        public float DureeSilence = 2f;
    }

    /// <summary>
    /// Zone de sort T3 au sol : ellipse plate back/front du
    /// présentateur (personnage centré dedans, bottes entièrement
    /// visibles, rien qui monte le long du corps), ticks agrégés à
    /// l'affichage, statuts T2, aspiration physique vers le centre
    /// (impulsion du moteur, jamais de téléportation), soin du
    /// joueur, piège-rune déclenché à l'entrée, détonation manuelle
    /// (Détonation de rune) ou en fin de zone. Dégâts élémentaires
    /// via CatalogueGameplay (fort +50 %, faible 50 %, même 60 %) ;
    /// faiblesse exploitée republiée sur EvenementsCombatT2.
    /// Silence : registre statique lu par BossMinesT3 (les spéciales
    /// de boss sont bloquées, l'attaque de base reste possible).
    /// </summary>
    public sealed class ZoneSortT3 : MonoBehaviour
    {
        static readonly List<ZoneSortT3> _actives = new List<ZoneSortT3>();
        public static IReadOnlyList<ZoneSortT3> Actives => _actives;

        static readonly Dictionary<MonstreT2, float> _silences =
            new Dictionary<MonstreT2, float>();

        public static bool EstSilencie(MonstreT2 monstre) =>
            monstre != null && _silences.TryGetValue(monstre, out var fin)
            && Time.time < fin;

        public static void AppliquerSilence(MonstreT2 monstre, float duree)
        {
            if (monstre == null) return;
            float fin = Time.time + Mathf.Max(0f, duree);
            if (!_silences.TryGetValue(monstre, out var actuel) || fin > actuel)
                _silences[monstre] = fin;
            // PERF/fuite 2026-12-16 : le registre statique ne purgeait
            // jamais (clés monstres détruits accumulées entre scènes).
            if (_silences.Count > 32) PurgerSilences();
        }

        static readonly List<MonstreT2> _silencesAPurger =
            new List<MonstreT2>();

        static void PurgerSilences()
        {
            _silencesAPurger.Clear();
            foreach (var kv in _silences)
                if (kv.Key == null || Time.time >= kv.Value)
                    _silencesAPurger.Add(kv.Key);
            foreach (var m in _silencesAPurger) _silences.Remove(m);
            _silencesAPurger.Clear();
        }

        ConfigZoneT3 _cfg;
        CatalogueGameplay _catalogue;
        PresentateurVfxT3 _vfx;
        AgregateurDegats _agregateur;
        JoueurT1 _joueur;
        float _fin, _prochainTick, _dernierTexteFaiblesse;
        bool _declenchee, _terminee;
        // PERF 2026-12-16 : copie tampon du registre MonstreT2. Le
        // piège-rune vérifiait FindObjectsByType à CHAQUE frame
        // jusqu'au déclenchement (balayage scène + alloc/frame).
        readonly List<MonstreT2> _tamponMonstres = new List<MonstreT2>();

        List<MonstreT2> Monstres()
        {
            _tamponMonstres.Clear();
            _tamponMonstres.AddRange(MonstreT2.Actifs);
            return _tamponMonstres;
        }

        public string Slug => _cfg != null ? _cfg.Slug : "";
        public Vector3 CentreSol => _cfg != null ? _cfg.CentreSol : transform.position;

        public bool Contient(Vector3 position)
        {
            if (_cfg == null) return false;
            Vector3 d = position - _cfg.CentreSol; d.y = 0f;
            return d.magnitude <= _cfg.Rayon;
        }

        public void Initialiser(ConfigZoneT3 cfg, CatalogueGameplay catalogue,
            PresentateurVfxT3 vfx, JoueurT1 joueur)
        {
            _cfg = cfg;
            _catalogue = catalogue;
            _vfx = vfx;
            _joueur = joueur;
            _agregateur = new AgregateurDegats(vfx);
            transform.position = cfg.CentreSol;
            _fin = Time.time + cfg.Duree;
            _prochainTick = Time.time + cfg.IntervalleTick;
            var ellipse = vfx.T2.EllipseSolRayon(cfg.CentreSol, cfg.Rayon,
                couchesBackFront: true, duree: 0f);
            ellipse.transform.SetParent(transform, true);
            if (!_actives.Contains(this)) _actives.Add(this);
            EvenementsCombatT2.PublierZonePosee(new ZoneSortEvenementT2
            {
                Slug = cfg.Slug, CentreSol = cfg.CentreSol,
                Rayon = cfg.Rayon, Duree = cfg.Duree,
            });
        }

        void Update()
        {
            if (_cfg == null || _terminee) return;
            _agregateur.Vider(Time.time);
            if (Time.time >= _fin) { Terminer(detoner: true); return; }
            if (_cfg.Piege && !_declenchee) VerifierPiege();
            if (Time.time < _prochainTick) return;
            _prochainTick = Time.time + _cfg.IntervalleTick;
            Tick();
        }

        void VerifierPiege()
        {
            foreach (var m in Monstres())
            {
                if (!m.Vivant || !Contient(m.transform.position)) continue;
                _declenchee = true;
                _cfg.SurDeclenchement?.Invoke(_cfg.CentreSol);
                Terminer(detoner: _cfg.SurDeclenchement == null);
                return;
            }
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
                if (_cfg.Silence) AppliquerSilence(m, _cfg.DureeSilence);
                if (_cfg.ForceAspiration > 0f)
                {
                    Vector3 vers = _cfg.CentreSol - m.transform.position;
                    vers.y = 0f;
                    if (vers.magnitude > 0.6f)
                        m.Moteur.AppliquerImpulsion(
                            vers.normalized * _cfg.ForceAspiration
                            * _cfg.IntervalleTick);
                }
                if (_cfg.DegatsParTick > 0)
                    Infliger(m, _cfg.DegatsParTick);
            }
            if (_cfg.SoinParTickJoueur > 0 && _joueur != null
                && Contient(_joueur.transform.position))
            {
                _joueur.Soigner(_cfg.SoinParTickJoueur);
                _vfx.NombreSoin(_joueur.Ancres, _cfg.SoinParTickJoueur);
            }
        }

        int DegatsElementaires(int baseDegats, MonstreT2 cible,
            out float multCatalogue)
        {
            multCatalogue = _catalogue.MultiplicateurElement(
                _cfg.Element, cible.Definition.Element);
            float mult = multCatalogue;
            if (!string.IsNullOrEmpty(_cfg.ElementFavori)
                && cible.Definition.Element != _cfg.ElementFavori)
                mult *= _cfg.FacteurHorsFavori;
            return Mathf.Max(1, Mathf.RoundToInt(baseDegats * mult));
        }

        void Infliger(MonstreT2 cible, int baseDegats)
        {
            int montant = DegatsElementaires(baseDegats, cible, out var mult);
            cible.RecevoirDegatsT2(montant, _cfg.Element, false);
            _agregateur.Ajouter(cible.Ancres, montant, false, Time.time);
            if (mult > 1f && Time.time - _dernierTexteFaiblesse > 1.2f)
            {
                _dernierTexteFaiblesse = Time.time;
                _vfx.TexteEtat(cible.Ancres, "Faiblesse !");
                EvenementsCombatT2.PublierFaiblesse(cible.Definition.Id);
            }
        }

        /// <summary>Zone offensive détonable. Les zones de soin/
        /// silence/piège sans dégâts ne doivent pas être consommées
        /// par Détonation de rune pour 0 dégât.</summary>
        public bool EstDetonable => _cfg != null
            && (_cfg.DegatsParTick > 0 || _cfg.DegatsDetonation > 0);

        /// <summary>Détonation de rune : explose maintenant, zone consommée.</summary>
        public void Detoner(float multiplicateur)
        {
            if (_terminee) return;
            int baseDegats = Mathf.RoundToInt(
                Mathf.Max(_cfg.DegatsDetonation, _cfg.DegatsParTick * 2)
                * multiplicateur);
            if (baseDegats > 0)
                foreach (var m in Monstres())
                {
                    if (!m.Vivant || !Contient(m.transform.position)) continue;
                    _vfx.T2.ImpactTorseStrip(m.Ancres, "enduction_de_braise");
                    Infliger(m, baseDegats);
                }
            Terminer(detoner: false);
        }

        void Terminer(bool detoner)
        {
            if (_terminee) return;
            _terminee = true;
            if (detoner && _cfg.DegatsDetonation > 0)
                foreach (var m in Monstres())
                {
                    if (!m.Vivant || !Contient(m.transform.position)) continue;
                    _vfx.T2.ImpactTorseStrip(m.Ancres, "enduction_de_braise");
                    Infliger(m, _cfg.DegatsDetonation);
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
}
