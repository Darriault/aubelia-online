using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay
{
    // Runtime minimal de combat — logique seulement. L'art (strips, motifs,
    // particules, sons réels) est branché par un présentateur VFX externe :
    // aucun effet n'est dessiné par code (règle Dave).
    //
    // Modèle cible (Dave, 14 déc. 2026) :
    //  - attaque/sort offensif à cible : effet d'arme sur le lanceur +
    //    impact centré sur le torse du monstre, jamais un gros effet devant
    //    le lanceur ; projectile parti de l'arme ;
    //  - buff/soin self : centré sur le corps, visage dégagé ;
    //  - zone/aura au sol : ellipse plate, personnage centré dedans,
    //    bottes visibles, couches back/front, rien qui monte le long du corps ;
    //  - dash : traînée derrière, opposée à la direction, ellipse horizontale ;
    //  - séquence : télégraphe (disque de portée + réticule séparés, zone)
    //    -> nom du sort au-dessus de la tête + anneau d'incantation aux pieds
    //    -> naissance verticale -> impact -> résidu au sol -> fin nette ;
    //  - dégâts agrégés par cible/fenêtre, plafond d'affichage (faiblesse
    //    RO3 à ne pas reproduire : nombres illisibles en multi-cible).

    /// <summary>Ancres fournies par les personnages/monstres 3D (pas de position devinée).</summary>
    public interface IAncresCombat
    {
        Transform Racine { get; }
        Transform Torse { get; }       // centre du torse : cible des impacts
        Transform Arme { get; }        // départ des projectiles et effet d'arme
        Transform Pieds { get; }       // anneau d'incantation, ellipse au sol
        Transform DessusTete { get; }  // nom du sort pendant l'incantation
        string Element { get; }
        bool Vivant { get; }
        void RecevoirDegats(int montant, string element, bool critique);
        void RecevoirSoin(int montant);
    }

    /// <summary>Présentation des effets : implémentée avec les assets dessinés.</summary>
    public interface IPresentateurVfxSorts
    {
        void TelegraphePortee(IAncresCombat lanceur, SortDef sort, float rayon);
        void TelegrapheReticule(Vector3 pointSol, float rayon);
        void AnnulerTelegraphe();
        void DebutIncantation(IAncresCombat lanceur, SortDef sort); // nom + anneau aux pieds
        // Fin d'incantation self/zone : bool coupe + geste de lancer.
        // target/front passent par EffetArme, dash par TraineeDash.
        void FinIncantation(IAncresCombat lanceur, SortDef sort);
        void EffetArme(IAncresCombat lanceur, SortDef sort);
        void Projectile(IAncresCombat lanceur, IAncresCombat cible, SortDef sort, Action aImpact);
        void ImpactTorse(IAncresCombat cible, SortDef sort);
        void EffetSelf(IAncresCombat lanceur, SortDef sort);        // buff/soin, visage dégagé
        void EllipseSol(Vector3 centreSol, SortDef sort, bool couchesBackFront);
        void TraineeDash(IAncresCombat lanceur, Vector3 direction, SortDef sort);
        void NombreDegats(IAncresCombat cible, int montant, bool critique, bool recuParJoueur);
        void NombreSoin(IAncresCombat cible, int montant);
    }

    public enum PhaseLancement { Aucune, Telegraphe, Incantation, Impact, Residu }

    /// <summary>Barre 1-5 + essence R + recharges, contrat repris de Godot.</summary>
    public sealed class BarreSortsRuntime
    {
        readonly CatalogueGameplay _cat;
        readonly string[] _emplacements = new string[5]; // sig, ult, s3, s4, s5
        readonly Dictionary<string, float> _pretA = new Dictionary<string, float>();
        public string Essence { get; private set; } = "feu";

        public BarreSortsRuntime(CatalogueGameplay cat) { _cat = cat; }

        public string SortAssigne(int touche1a5) =>
            touche1a5 >= 1 && touche1a5 <= 5 ? _emplacements[touche1a5 - 1] : null;

        /// <summary>Un sort = un emplacement ; passifs jamais assignables.</summary>
        public bool Assigner(int touche1a5, string slug, IReadOnlyDictionary<string, int> niveauxSorts)
        {
            var s = _cat.Sort(slug);
            if (s == null || s.EstPassif || touche1a5 < 1 || touche1a5 > 5) return false;
            if (!niveauxSorts.TryGetValue(slug, out var n) || n <= 0) return false;
            for (int i = 0; i < 5; i++) if (_emplacements[i] == slug) _emplacements[i] = null;
            _emplacements[touche1a5 - 1] = slug;
            return true;
        }

        /// <summary>Confort Godot : un actif nouvellement appris prend le 1er emplacement libre.</summary>
        public void AutoAssignerSiLibre(string slug)
        {
            var s = _cat.Sort(slug);
            if (s == null || s.EstPassif) return;
            // Un sort = un emplacement : monter un rang ne doit pas
            // remplir la barre de copies du même sort.
            for (int i = 0; i < 5; i++)
                if (_emplacements[i] == slug) return;
            for (int i = 0; i < 5; i++)
                if (string.IsNullOrEmpty(_emplacements[i])) { _emplacements[i] = slug; return; }
        }

        /// <summary>Touche R : cycle feu/eau/terre/vent/nature (sorts Runiste concernés).</summary>
        public string CyclerEssence()
        {
            var cycle = _cat.ClassesSorts?.essence?.cycle;
            if (cycle == null || cycle.Length == 0) return Essence;
            int i = Array.IndexOf(cycle, Essence);
            Essence = cycle[(i + 1) % cycle.Length];
            return Essence;
        }

        public string ElementEffectif(SortDef sort)
        {
            if (sort == null) return Essence;
            var concernes = _cat.ClassesSorts?.essence?.sortsConcernes;
            return concernes != null
                   && Array.IndexOf(concernes, sort.slug) >= 0
                ? Essence : sort.element;
        }

        public bool Pret(string slug, float maintenant) =>
            slug == null
            || !_pretA.TryGetValue(slug, out var t) || maintenant >= t;

        public void DeclencherRecharge(SortDef sort, float maintenant) =>
            _pretA[sort.slug] = maintenant + sort.recharge;
    }

    /// <summary>Agrégation des dégâts affichés : une fenêtre par cible, plafond global.</summary>
    public sealed class AgregateurDegats
    {
        struct Fenetre { public int total; public bool critique; public float fin; }
        readonly Dictionary<IAncresCombat, Fenetre> _fenetres = new Dictionary<IAncresCombat, Fenetre>();
        // PERF 2026-12-16 : Vider() est appelé chaque frame par les
        // zones/extensions ; tampon réutilisé, zéro allocation en régime.
        readonly List<IAncresCombat> _aRetirer = new List<IAncresCombat>();
        readonly IPresentateurVfxSorts _vfx;
        public float DureeFenetre = 0.35f;
        public int PlafondAffichagesSimultanes = 12; // lisibilité multi-cible (anti-RO3)

        public AgregateurDegats(IPresentateurVfxSorts vfx) { _vfx = vfx; }

        public void Ajouter(IAncresCombat cible, int montant, bool critique, float maintenant)
        {
            if (cible == null || montant <= 0) return; // clé Dictionary null = crash
            if (_fenetres.TryGetValue(cible, out var f) && maintenant < f.fin)
            {
                f.total += montant; f.critique |= critique; _fenetres[cible] = f;
            }
            else
            {
                if (_fenetres.Count >= PlafondAffichagesSimultanes) Vider(maintenant, forcer: true);
                _fenetres[cible] = new Fenetre { total = montant, critique = critique, fin = maintenant + DureeFenetre };
            }
        }

        public void Vider(float maintenant, bool forcer = false)
        {
            if (_fenetres.Count == 0) return;
            _aRetirer.Clear();
            foreach (var kv in _fenetres)
                if (forcer || maintenant >= kv.Value.fin)
                {
                    _vfx.NombreDegats(kv.Key, kv.Value.total, kv.Value.critique, false);
                    _aRetirer.Add(kv.Key);
                }
            foreach (var c in _aRetirer) _fenetres.Remove(c);
            _aRetirer.Clear();
        }
    }

    /// <summary>Machine de lancement : télégraphe -> incantation -> impact selon placement.
    /// Séquence P0 2026-12-16 : DebutIncantation (nom au-dessus de la
    /// tête + anneau aux pieds + clip d'incantation) tient toute la
    /// durée sort.incantation, PUIS seulement effet/projectile/impact
    /// (départ à l'arme, impact centré torse, ellipse au sol bottes
    /// visibles, traînée dash derrière). Avant, début et effet
    /// partaient dans le même appel : EffetArme coupait l'incantation
    /// avant la première frame et l'impact précédait le geste.
    /// Sort instantané (incantation 0) : résolution immédiate, aucun
    /// délai inventé. Interruption (mort du lanceur) : Interrompre()
    /// jette les résolutions en attente, aucun effet fantôme après
    /// réapparition. Cible morte pendant l'incantation : le geste de
    /// lancer joue, l'impact est abandonné (pas de dégâts sur un mort).</summary>
    public sealed class LanceurSorts
    {
        readonly CatalogueGameplay _cat;
        readonly IPresentateurVfxSorts _vfx;
        readonly BarreSortsRuntime _barre;
        readonly AgregateurDegats _degats;
        public PhaseLancement Phase { get; private set; } = PhaseLancement.Aucune;
        SortDef _enCours;
        float _finIncantation;

        struct ResolutionEnAttente
        {
            public float a;                 // Time.time de résolution
            public IAncresCombat lanceur;
            public Action<float> resoudre;  // reçoit Time.time de résolution
        }
        readonly List<ResolutionEnAttente> _enAttente =
            new List<ResolutionEnAttente>();

        public LanceurSorts(CatalogueGameplay cat, IPresentateurVfxSorts vfx, BarreSortsRuntime barre)
        {
            _cat = cat; _vfx = vfx; _barre = barre;
            _degats = new AgregateurDegats(vfx);
        }

        /// <summary>Zone : disque de portée + réticule montrés séparément, annulables.</summary>
        public void CommencerTelegraphe(IAncresCombat lanceur, SortDef sort, Vector3 pointVise, float rayonZone)
        {
            if (sort.placement != "zone") return;
            Phase = PhaseLancement.Telegraphe;
            _enCours = sort;
            _vfx.TelegraphePortee(lanceur, sort, sort.porteeVisee);
            _vfx.TelegrapheReticule(pointVise, rayonZone);
        }

        public void Annuler()
        {
            if (Phase == PhaseLancement.Telegraphe) _vfx.AnnulerTelegraphe();
            Phase = PhaseLancement.Aucune; _enCours = null;
        }

        /// <summary>Interruption dure (mort du lanceur) : les sorts en
        /// incantation ne se résolvent pas après réapparition. La
        /// recharge/SP déjà dépensés le restent (chiffres inchangés).</summary>
        public void Interrompre()
        {
            _enAttente.Clear();
            if (Phase == PhaseLancement.Telegraphe) _vfx.AnnulerTelegraphe();
            Phase = PhaseLancement.Aucune; _enCours = null;
        }

        public bool IncantationEnCours => _enAttente.Count > 0;

        /// <summary>Planifie la résolution d'un sort dont la présentation
        /// d'incantation est déjà lancée par l'appelant (chemin target
        /// T2/T3, dégâts élémentaires dédiés hors LanceurSorts) :
        /// immédiate si incantation 0, sinon à maintenant+incantation,
        /// via Tick. Même contrat d'interruption que Lancer.</summary>
        public void PlanifierResolution(IAncresCombat lanceur, SortDef sort,
            float maintenant, Action<float> resoudre)
        {
            if (resoudre == null) return;
            float delai = sort != null ? Mathf.Max(0f, sort.incantation) : 0f;
            if (delai <= 0.001f) { resoudre(maintenant); return; }
            Phase = PhaseLancement.Incantation;
            _enCours = sort;
            _finIncantation = maintenant + delai;
            _enAttente.Add(new ResolutionEnAttente
            {
                a = _finIncantation, lanceur = lanceur, resoudre = resoudre,
            });
        }

        /// <summary>
        /// Exécute un sort. degatsBase/critique viennent des stats du lanceur ;
        /// le multiplicateur élémentaire et l'agrégation sont appliqués ici.
        /// Retourne false si recharge/SP insuffisants (SP géré par l'appelant).
        /// </summary>
        /// <param name="aResolution">Effet gameplay secondaire de
        /// l'appelant (soin, dash physique, buff, zone posée...),
        /// invoqué à la résolution, après l'incantation — jamais au
        /// début. Reçoit Time.time de résolution.</param>
        public bool Lancer(IAncresCombat lanceur, SortDef sort, IAncresCombat cible,
            Vector3 pointVise, Vector3 direction, int degatsBase, bool critique, float maintenant,
            Action<float> aResolution = null)
        {
            if (sort == null || sort.EstPassif || !_barre.Pret(sort.slug, maintenant)) return false;
            // Placement inconnu : refuser AVANT recharge/incantation,
            // sinon le sort part en recharge sans aucun effet.
            if (sort.placement != "target" && sort.placement != "front"
                && sort.placement != "self" && sort.placement != "zone"
                && sort.placement != "dash")
            {
                Debug.LogWarning("Placement de sort inconnu : " + sort.slug + " (" + sort.placement + ")");
                return false;
            }
            _barre.DeclencherRecharge(sort, maintenant);
            _vfx.AnnulerTelegraphe();
            Phase = PhaseLancement.Incantation;
            _enCours = sort;
            _finIncantation = maintenant + Mathf.Max(0f, sort.incantation);
            _vfx.DebutIncantation(lanceur, sort); // nom au-dessus de la tête + anneau aux pieds

            string element = _barre.ElementEffectif(sort);
            // Résolution différée à la fin de l'incantation : pendant
            // sort.incantation, seuls nom + anneau + clip d'incantation
            // sont visibles ; l'effet ne part qu'ensuite.
            PlanifierResolution(lanceur, sort, maintenant, t =>
            {
                switch (sort.placement)
                {
                    case "target":
                        // Effet d'arme sur le lanceur, impact centré
                        // torse du monstre. Cible morte entre-temps :
                        // geste joué, impact abandonné proprement.
                        _vfx.EffetArme(lanceur, sort);
                        if (CibleValide(cible))
                        {
                            if (sort.impactDiffere)
                                _vfx.Projectile(lanceur, cible, sort,
                                    () => AppliquerImpact(cible, sort, element, degatsBase, critique, t));
                            else
                                AppliquerImpact(cible, sort, element, degatsBase, critique, t);
                        }
                        break;
                    case "front":
                        // Arme/bouclier devant le lanceur ; l'impact
                        // reste sur la cible touchée, centré torse.
                        _vfx.EffetArme(lanceur, sort);
                        if (CibleValide(cible) && sort.impactCentreTorse)
                            AppliquerImpact(cible, sort, element, degatsBase, critique, t);
                        break;
                    case "self":
                        _vfx.FinIncantation(lanceur, sort);
                        if (sort.ZoneAuSol)
                            _vfx.EllipseSol(lanceur.Pieds.position, sort, couchesBackFront: true);
                        else
                            _vfx.EffetSelf(lanceur, sort);
                        break;
                    case "zone":
                        _vfx.FinIncantation(lanceur, sort);
                        _vfx.EllipseSol(pointVise, sort, couchesBackFront: true);
                        break;
                    case "dash":
                        _vfx.TraineeDash(lanceur, direction, sort); // derrière, jamais sous/devant
                        break;
                }
                aResolution?.Invoke(t);
                Phase = PhaseLancement.Impact;
            });
            return true;
        }

        // Ancres d'un MonoBehaviour détruit : l'interface ne passe pas
        // par le == Unity, tester l'objet sous-jacent explicitement.
        static bool CibleValide(IAncresCombat cible)
            => cible != null && cible.Vivant
               && !(cible is UnityEngine.Object o && o == null);

        void AppliquerImpact(IAncresCombat cible, SortDef sort, string element,
            int degatsBase, bool critique, float maintenant)
        {
            // Projectile arrivé après la mort de la cible : aucun
            // impact visuel ni dégâts sur un cadavre.
            if (!CibleValide(cible)) return;
            _vfx.ImpactTorse(cible, sort);
            int montant = Mathf.Max(1, Mathf.RoundToInt(
                degatsBase * _cat.MultiplicateurElement(element, cible.Element) * (critique ? 1.5f : 1f)));
            cible.RecevoirDegats(montant, element, critique);
            _degats.Ajouter(cible, montant, critique, maintenant);
        }

        public void Tick(float maintenant)
        {
            _degats.Vider(maintenant);
            // Résolutions dues, dans l'ordre de lancement. Une
            // résolution peut en planifier une autre (relance) :
            // collecter d'abord, invoquer ensuite.
            var dues = new List<ResolutionEnAttente>();
            for (int i = _enAttente.Count - 1; i >= 0; i--)
                if (maintenant >= _enAttente[i].a)
                { dues.Insert(0, _enAttente[i]); _enAttente.RemoveAt(i); }
            foreach (var r in dues)
            {
                // Lanceur détruit ou mort : résolution abandonnée.
                // (Mort joueur = réapparition immédiate : JoueurT1 et
                // les extensions appellent Interrompre() sur JoueurMort,
                // Vivant du joueur ne passe jamais faux tout seul.)
                if (r.lanceur is UnityEngine.Object o && o == null) continue;
                if (r.lanceur != null && !r.lanceur.Vivant) continue;
                r.resoudre(maintenant);
            }
            if (Phase == PhaseLancement.Incantation && _enAttente.Count == 0
                && maintenant >= _finIncantation)
                Phase = PhaseLancement.Aucune;
            else if (Phase == PhaseLancement.Impact && _enAttente.Count == 0)
                Phase = PhaseLancement.Aucune;
        }
    }
}
