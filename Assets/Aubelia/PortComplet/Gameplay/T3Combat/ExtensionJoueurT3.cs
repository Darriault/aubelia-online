using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Aubelia.Audio;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.PhysiqueAudio;

namespace Aubelia.PortComplet.Gameplay.T3Combat
{
    /// <summary>
    /// Extension T3 du joueur : se pose sur le même GameObject que
    /// JoueurT1 et branche les lignées restantes du catalogue
    /// 13 classes — base niveau 5 Runiste / Pèlerin, évolution
    /// niveau 10 Géomancien des Profondeurs / Tisseur d'Échos /
    /// Veilleur d'Aube / Passeur d'Ombres (Pisteur Sylvestre et
    /// Fauconnier des Falaises sont déjà T2, vérifiés par le
    /// validateur du lot). Sorts du catalogue (SP, incantations,
    /// recharges, placements déclarés) sur la barre 1-5
    /// sig/ult/s3/s4/s5, apprentissage par points/prérequis,
    /// essence runique touche R (feu/eau/terre/vent/nature),
    /// accordages niveau 8, difficulté Éprouvé niveau 17.
    /// Règles de placement Dave strictes via LanceurSorts +
    /// PresentateurVfxT3 : effet d'arme sur le lanceur, impact
    /// centré torse du monstre, projectile parti de l'arme, nom du
    /// sort au-dessus de la tête + anneau aux pieds, zone/aura =
    /// ellipse plate au sol back/front personnage centré dedans
    /// bottes visibles, dash = traînée derrière, dégâts agrégés
    /// contraste doux, zones télégraphiées annulables sans coût.
    /// Effets chiffrés repris de player.gd (_apply_spell_effect) :
    /// multiples du coup de base (~12, +2 %/niveau), rayons/durées
    /// Godot convertis 16 px = 1 m.
    /// Coutures nommées : une seule extension prend la barre selon
    /// la lignée (BootstrapT3Combat désactive ExtensionJoueurT2
    /// pour Runiste/Pèlerin et l'inverse) ; pool SP propre publié
    /// sur EvenementsCombatT3 (JoueurT1 n'expose pas de dépense SP) ;
    /// bouclier remboursé après encaissement, Réveil = soin de
    /// secours à PV critique (pas d'interception de la mort T1).
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(JoueurT1))]
    public sealed class ExtensionJoueurT3 : MonoBehaviour
    {
        [Header("Progression T3")]
        public int Niveau = 20;
        public string ClasseBaseId = "runiste";   // runiste / pelerin (q05)
        public string ClasseEvolutionId = "";     // niveau 10
        public string AccordageId = "";           // braise/rosee/brume/pierre (niv. 8)
        [Tooltip("Apprend les sorts dont le niveau requis est atteint et " +
                 "remplit la barre (tranche jouable ; l'arbre UI utilisera " +
                 "ApprendreSort avec les points).")]
        public bool ConfigurationDepart = true;
        [Tooltip("L'extension prend les touches 1-5 et R (barre T3).")]
        public bool PrendreBarre = true;

        public JoueurT1 Joueur { get; private set; }
        public int Sp { get; private set; }
        public int SpMax => 60 + Mathf.Max(0, Niveau - 10) * 6;
        public bool EvolutionFaite => !string.IsNullOrEmpty(ClasseEvolutionId);
        public bool AccordageDebloque => Niveau >= ElementsAccordagesAubelia
            .NiveauDeblocageAccordage;
        public bool EprouveDebloque => Niveau >= CatalogueMinesT3
            .NiveauDeblocageEprouve;
        public bool Eprouve { get; private set; }
        public string EssenceId => _barre != null ? _barre.Essence : "feu";
        public int Runes { get; private set; }
        public string ElementAccordage => AccordageDebloque
            ? ElementsAccordagesAubelia.IdGodot(ElementsAccordagesAubelia.ElementDe(
                ElementsAccordagesAubelia.AccordageDepuisIdGodot(AccordageId)))
            : "neutre";
        /// <summary>Élément du coup d'arme de base (accordage).</summary>
        public string ElementCoupArme => ElementAccordage;

        CatalogueGameplay _catalogue;
        BarreSortsRuntime _barre;
        LanceurSorts _lanceur;
        PresentateurVfxT3 _vfx;
        AgregateurDegats _agregateur;
        readonly Dictionary<string, int> _niveauxSorts =
            new Dictionary<string, int>();
        readonly Dictionary<string, float> _pretA = new Dictionary<string, float>();
        readonly List<string> _historique = new List<string>();
        int _pointsDepenses;
        float _finIncantation, _regenSp, _dernierTexteFaiblesse;
        float _bouclier, _finBenediction, _bonusBenediction;
        float _finInvisible, _finRegenEgide, _regenEgideParSeconde;
        bool _reveilPret, _desactiverJoueurCeFrame;
        int _dernierPvConnu = -1;
        SortDef _telegrapheEnCours;
        Vector3 _pointVise;

        // Multiples de dégâts Godot (player.gd) par sort à cible.
        static float MultSort(string slug, int lv)
        {
            switch (slug)
            {
                case "eclat_runique": return 1.25f + 0.32f * lv;
                case "detonation_de_rune": return 1.1f + 0.3f * lv; // repli sans zone
                case "tonnerre_en_retour": return 1.35f + 0.3f * lv;
                case "lumiere_douce": return 1.15f + 0.3f * lv;
                case "rayon_d_aube": return 1.30f + 0.30f * lv;
                case "lame_de_brume": return 1.40f + 0.30f * lv;
                case "marque_du_passeur": return 0.32f + 0.09f * lv; // force marque
                case "traversee_des_ombres": return 1.7f + 0.42f * lv;
                default: return 0f; // zones/buffs/dash : effets dédiés
            }
        }

        void Awake()
        {
            Joueur = GetComponent<JoueurT1>();
            _catalogue = CatalogueGameplay.Charger();
            _vfx = GetComponent<PresentateurVfxT3>();
            if (_vfx == null) _vfx = gameObject.AddComponent<PresentateurVfxT3>();
            _barre = new BarreSortsRuntime(_catalogue);
            _lanceur = new LanceurSorts(_catalogue, _vfx, _barre);
            _agregateur = new AgregateurDegats(_vfx);
            Sp = SpMax;
            if (Joueur.ClasseId == "runiste" || Joueur.ClasseId == "pelerin")
                ClasseBaseId = Joueur.ClasseId;
            DefinirProgressionT3(Niveau, ClasseBaseId, ClasseEvolutionId);
            EvenementsCombatT1.RessourcesJoueurChangees += SurRessourcesT1;
            EvenementsCombatT1.ExperienceGagnee += SurExperienceT1;
            EvenementsCombatT1.JoueurMort += SurJoueurMort;
        }

        void OnDestroy()
        {
            EvenementsCombatT1.RessourcesJoueurChangees -= SurRessourcesT1;
            EvenementsCombatT1.ExperienceGagnee -= SurExperienceT1;
            EvenementsCombatT1.JoueurMort -= SurJoueurMort;
        }

        // Mort pendant une incantation T3 : résolution abandonnée,
        // aucun effet fantôme après réapparition, blocage levé.
        void SurJoueurMort()
        {
            _lanceur.Interrompre();
            _finIncantation = 0f;
        }

        // Bouclier (Cercle de garde / Peau de cristal / Égide solaire) :
        // JoueurT1 encaisse, l'extension rembourse depuis la réserve.
        // Réveil : à PV critique, soin de secours (couture nommée).
        void SurRessourcesT1(RessourcesJoueurT1 r)
        {
            if (_dernierPvConnu >= 0 && r.Pv < _dernierPvConnu)
            {
                if (_bouclier > 0f)
                {
                    int perte = _dernierPvConnu - r.Pv;
                    int absorbe = Mathf.Min(perte, Mathf.FloorToInt(_bouclier));
                    if (absorbe > 0)
                    {
                        _bouclier -= absorbe;
                        _dernierPvConnu = r.Pv + absorbe;
                        Joueur.Soigner(absorbe);
                        return;
                    }
                }
                if (_reveilPret && r.Pv > 0 && r.Pv <= r.PvMax / 5)
                {
                    _reveilPret = false;
                    int soin = 16 + 6 * Mathf.Max(1, NiveauSort("reveil"));
                    _dernierPvConnu = r.Pv + soin;
                    Joueur.Soigner(soin);
                    _vfx.TexteEtat(Joueur.Ancres, "Réveil !");
                    return;
                }
            }
            _dernierPvConnu = r.Pv;
        }

        void SurExperienceT1(ExperienceT1 e)
        {
            if (e.Source == null || !e.Source.StartsWith("monstre:")) return;
            GagnerExperienceT3(e.Montant);
        }

        int _experienceT3;
        public void GagnerExperienceT3(int montant)
        {
            if (montant <= 0 || Niveau >= 50) return;
            _experienceT3 += montant;
            while (Niveau < 50 && _experienceT3 >= 100 * Niveau)
            {
                _experienceT3 -= 100 * Niveau;
                Niveau++;
                Sp = SpMax;
                if (ConfigurationDepart) ApprendreSelonNiveau();
                RemplirBarreParDefaut();
                PublierRessources();
            }
        }

        /// <summary>(Re)construit classe/évolution/barre pour la tranche.</summary>
        public void DefinirProgressionT3(int niveau, string classeBase,
            string classeEvolution)
        {
            Niveau = Mathf.Clamp(niveau, 1, 50);
            ClasseBaseId = classeBase;
            ClasseEvolutionId = Niveau >= 10 ? classeEvolution : "";
            _niveauxSorts.Clear();
            _pointsDepenses = 0;
            if (ConfigurationDepart) ApprendreSelonNiveau();
            RemplirBarreParDefaut();
            PublierClasse();
            PublierAccordage();
            PublierRessources();
        }

        /// <summary>Évolution niveau 10 (quête evolution_brume côté quêtes).</summary>
        public bool ChoisirEvolution(string evolutionId)
        {
            if (Niveau < 10) return false;
            var classe = _catalogue.Classe(evolutionId);
            if (classe == null || classe.baseId != ClasseBaseId
                || classe.palier != "evolution") return false;
            ClasseEvolutionId = evolutionId;
            if (ConfigurationDepart) ApprendreSelonNiveau();
            RemplirBarreParDefaut();
            PublierClasse();
            return true;
        }

        /// <summary>Accordage niveau 8 : braise/rosee/brume/pierre ou "".</summary>
        public bool ChoisirAccordage(string accordageId)
        {
            if (!AccordageDebloque && !string.IsNullOrEmpty(accordageId))
                return false;
            AccordageId = accordageId ?? "";
            PublierAccordage();
            return true;
        }

        /// <summary>Éprouvé niveau 17 (debloc_eprouve) : refusé avant.</summary>
        public bool DefinirEprouve(bool eprouve)
        {
            if (eprouve && !EprouveDebloque)
            {
                PublierDifficulte();
                return false;
            }
            Eprouve = eprouve;
            PublierDifficulte();
            PublierRessources();
            return true;
        }

        void ApprendreSelonNiveau()
        {
            foreach (var s in _catalogue.ClassesSorts.sorts)
            {
                if (s.classe != ClasseBaseId && s.classe != ClasseEvolutionId)
                    continue;
                if (Niveau >= s.niveauRequis && !_niveauxSorts.ContainsKey(s.slug))
                    _niveauxSorts[s.slug] = 1;
            }
        }

        /// <summary>Apprentissage par points (arbre UI), règles du catalogue.</summary>
        public bool ApprendreSort(string slug, out string raison)
        {
            int points = CatalogueGameplay.PointsCompetenceGagnes(
                Niveau, EvolutionFaite) - _pointsDepenses;
            if (!_catalogue.PeutApprendre(slug, Niveau, ClasseBaseId,
                    ClasseEvolutionId, _niveauxSorts, points, out raison))
                return false;
            var sort = _catalogue.Sort(slug);
            _niveauxSorts[slug] = (_niveauxSorts.TryGetValue(slug, out var n)
                ? n : 0) + 1;
            _pointsDepenses += sort.coutPoints;
            _barre.AutoAssignerSiLibre(slug);
            EvenementsCombatT2.PublierSortAppris(slug);
            return true;
        }

        public int NiveauSort(string slug) =>
            _niveauxSorts.TryGetValue(slug, out var n) ? n : 0;

        public string SortBarre(int touche1a5) => _barre.SortAssigne(touche1a5);

        public float RechargeRestante(string slug) =>
            _pretA.TryGetValue(slug, out var t)
                ? Mathf.Max(0f, t - Time.time) : 0f;

        // Barre par défaut : signature, ultime, puis actifs d'évolution,
        // puis actifs de base — 5 emplacements (sig/ult/s3/s4/s5).
        void RemplirBarreParDefaut()
        {
            var ordre = new List<string>();
            string principale = EvolutionFaite ? ClasseEvolutionId : ClasseBaseId;
            AjouterSortsClasse(ordre, principale);
            if (EvolutionFaite) AjouterSortsClasse(ordre, ClasseBaseId);
            int touche = 1;
            foreach (var slug in ordre)
            {
                if (touche > 5) break;
                if (_barre.Assigner(touche, slug, _niveauxSorts)) touche++;
            }
        }

        void AjouterSortsClasse(List<string> ordre, string classeId)
        {
            foreach (int index in new[] { 1, 5, 2, 3, 4 })
                foreach (var s in _catalogue.SortsDeClasse(classeId))
                    if (s.index == index && !s.EstPassif
                        && NiveauSort(s.slug) > 0 && !ordre.Contains(s.slug))
                        ordre.Add(s.slug);
        }

        void Update()
        {
            _lanceur.Tick(Time.time);
            _agregateur.Vider(Time.time);
            Regen();
            if (!PrendreBarre) return;
            if (EntreesAubelia.Appuyee(Key.R)
                && ClasseBaseId == "runiste")
            {
                _barre.CyclerEssence();
                EvenementsCombatT3.PublierEssence(
                    new EssenceT3 { ElementId = EssenceId });
                _vfx.TexteEtat(Joueur.Ancres, "Essence : " + EssenceId);
                PublierRessources();
            }
            if (_telegrapheEnCours != null) { TickTelegraphe(); return; }
            for (int i = 1; i <= 5; i++)
                if (EntreesAubelia.Appuyee(Key.Digit1 + (i - 1)))
                    LancerSortBarre(i);
        }

        void LateUpdate()
        {
            if (_desactiverJoueurCeFrame)
            {
                _desactiverJoueurCeFrame = false;
                Joueur.enabled = true;
            }
        }

        void ConsommerToucheCeFrame()
        {
            Joueur.enabled = false;
            _desactiverJoueurCeFrame = true;
        }

        void Regen()
        {
            _regenSp += Time.deltaTime;
            if (_regenSp < 0.5f) return;
            _regenSp = 0f;
            int sp = Mathf.Min(SpMax, Sp + 2);
            // Pas du voyageur : régénération hors combat / près d'un feu.
            if (NiveauSort("pas_du_voyageur") > 0) sp = Mathf.Min(SpMax, sp + 1);
            if (Time.time < _finRegenEgide)
                Joueur.Soigner(Mathf.RoundToInt(_regenEgideParSeconde * 0.5f));
            if (sp != Sp) { Sp = sp; PublierRessources(); }
        }

        // --- Visée de zone : télégraphe séparé, annulable, sans coût ---
        void TickTelegraphe()
        {
            _pointVise = PointSolSouris(_telegrapheEnCours);
            _vfx.TelegrapheReticule(_pointVise,
                PresentateurVfxT3.RayonZonePour(_telegrapheEnCours,
                    Mathf.Max(1, NiveauSort(_telegrapheEnCours.slug))));
            if (EntreesAubelia.Appuyee(Key.Escape)
                || (Mouse.current != null
                    && Mouse.current.rightButton.wasPressedThisFrame))
            {
                Aubelia.UI.UiFactory.ConsommerEscape();
                _lanceur.Annuler();
                _telegrapheEnCours = null;
                ConsommerToucheCeFrame();
                return;
            }
            if (EntreesAubelia.ClicGaucheAppuye())
            {
                var sort = _telegrapheEnCours;
                _telegrapheEnCours = null;
                ConsommerToucheCeFrame();
                ExecuterSort(sort, null, _pointVise, gratuit: false,
                    puissance: 1f);
            }
        }

        Vector3 PointSolSouris(SortDef sort)
        {
            var cam = Camera.main;
            Vector3 repli = transform.position + transform.forward * 5f;
            if (cam == null) return repli;
            var rayon = cam.ScreenPointToRay(EntreesAubelia.PositionSouris());
            var plan = new Plane(Vector3.up, transform.position);
            if (!plan.Raycast(rayon, out float dist)) return repli;
            Vector3 point = rayon.GetPoint(dist);
            float porteeMax = Mathf.Clamp(sort.porteeVisee / 16f, 4f, 14f);
            Vector3 delta = point - transform.position; delta.y = 0f;
            if (delta.magnitude > porteeMax)
                point = transform.position + delta.normalized * porteeMax;
            point.y = transform.position.y;
            return point;
        }

        /// <summary>Lance le sort de la barre (touche 1-5) ou entre en télégraphe.</summary>
        public bool LancerSortBarre(int touche1a5)
        {
            var slug = _barre.SortAssigne(touche1a5);
            if (string.IsNullOrEmpty(slug)) return false;
            var sort = _catalogue.Sort(slug);
            if (sort == null || Sp < sort.coutSP
                || !_barre.Pret(slug, Time.time)
                || Time.time < _finIncantation
                || Joueur.EnIncantation || Joueur.Anim.Attacking)
                return false;

            ConsommerToucheCeFrame();
            if (sort.placement == "zone" && sort.porteeVisee > 0f)
            {
                _telegrapheEnCours = sort;
                _pointVise = PointSolSouris(sort);
                _lanceur.CommencerTelegraphe(Joueur.Ancres, sort, _pointVise,
                    PresentateurVfxT3.RayonZonePour(sort,
                        Mathf.Max(1, NiveauSort(slug))));
                return true;
            }
            MonstreT2 cible = null;
            // Front défensif (mur élémentaire) : aucun monstre requis.
            if (sort.placement == "target"
                || (sort.placement == "front" && sort.impactCentreTorse))
            {
                cible = CibleOuPlusProche(14f);
                if (cible == null && sort.slug != "lumiere_douce"
                    && sort.slug != "detonation_de_rune") return false;
                if (cible != null) VisageVers(cible.transform.position);
            }
            return ExecuterSort(sort, cible, transform.position,
                gratuit: false, puissance: 1f);
        }

        bool ExecuterSort(SortDef sort, MonstreT2 cible, Vector3 pointVise,
            bool gratuit, float puissance)
        {
            // Recharge vérifiée avant de consommer les runes.
            if (!gratuit && !_barre.Pret(sort.slug, Time.time)) return false;
            int lv = Mathf.Max(1, NiveauSort(sort.slug));
            string element = ElementEffectif(sort);
            bool critique = Random.value < 0.15f;
            // Runes en réserve : à 3, le prochain sort est renforcé.
            float renfort = 1f;
            if (!gratuit && NiveauSort("runes_en_reserve") > 0)
            {
                if (Runes >= 3) { renfort = 1.5f; Runes = 0; }
                else Runes++;
                EvenementsCombatT3.PublierRunes(new RunesT3
                {
                    Charges = Runes, RenforcePret = Runes >= 3,
                });
            }
            puissance *= renfort;
            int degats = Mathf.RoundToInt(
                DegatsSort(sort, lv, cible) * puissance);

            // Séquence P0 : DebutIncantation (nom + anneau + clip)
            // tient sort.incantation, puis effet d'arme, projectile
            // parti de l'arme et impact centré torse à la résolution.
            // Avant, EffetArme coupait l'incantation dans le même
            // appel et AppliquerEffet frappait avant le geste.
            // SP/recharge dépensés au début, chiffres inchangés.
            // Relance gratuite (écho/chœur/rune) : rejeu instantané
            // assumé, sans nouvelle incantation ni blocage — c'est un
            // écho du sort déjà incanté, pas un second lancement.
            if (gratuit)
            {
                // Présentation seule, SANS passer par LanceurSorts —
                // sinon, si le sort était redevenu prêt, la relance
                // redéclenchait sa recharge pleine.
                _vfx.DebutIncantation(Joueur.Ancres, sort);
                if (sort.placement == "zone")
                {
                    _vfx.FinIncantation(Joueur.Ancres, sort);
                    _vfx.EllipseSol(pointVise, sort, couchesBackFront: true);
                }
                else if (sort.placement == "dash")
                    _vfx.TraineeDash(Joueur.Ancres, DirectionVisage(), sort);
                else if (sort.placement == "self" && sort.ZoneAuSol)
                {
                    _vfx.FinIncantation(Joueur.Ancres, sort);
                    _vfx.EllipseSol(Joueur.Ancres.Pieds.position, sort,
                        couchesBackFront: true);
                }
                else if (sort.placement == "self")
                {
                    _vfx.FinIncantation(Joueur.Ancres, sort);
                    _vfx.EffetSelf(Joueur.Ancres, sort);
                }
                else
                    _vfx.EffetArme(Joueur.Ancres, sort);
                AppliquerEffet(sort, lv, cible, pointVise, element,
                    critique, degats, puissance);
            }
            else if (sort.placement == "target")
            {
                if (!_barre.Pret(sort.slug, Time.time)) return false;
                _barre.DeclencherRecharge(sort, Time.time);
                _vfx.AnnulerTelegraphe();
                _vfx.DebutIncantation(Joueur.Ancres, sort);
                _lanceur.PlanifierResolution(Joueur.Ancres, sort, Time.time,
                    _ =>
                    {
                        _vfx.EffetArme(Joueur.Ancres, sort);
                        AppliquerEffet(sort, lv, cible, pointVise,
                            element, critique, degats, puissance);
                    });
            }
            else if (!_lanceur.Lancer(Joueur.Ancres, sort, cible?.Ancres,
                         pointVise, DirectionVisage(), 0, critique, Time.time,
                         _ => AppliquerEffet(sort, lv, cible, pointVise,
                             element, critique, degats, puissance)))
                return false;

            if (!gratuit)
            {
                Sp -= sort.coutSP;
                _pretA[sort.slug] = Time.time + sort.recharge;
                _finIncantation = Time.time + sort.incantation;
                Joueur.BloquerIncantation(sort.incantation);
                AubeliaAudio.Swing(transform.position);
            }
            if (!gratuit)
            {
                _historique.Remove(sort.slug);
                _historique.Add(sort.slug);
                if (_historique.Count > 6) _historique.RemoveAt(0);
                // Écho fidèle : une partie des sorts se répète, réduite.
                int echo = NiveauSort("echo_fidele");
                if (echo > 0 && sort.slug != "choeur_des_echos"
                    && Random.value < 0.12f + 0.05f * echo)
                    StartCoroutine(EchoFidele(sort, pointVise));
            }
            PublierRessources();
            return true;
        }

        IEnumerator EchoFidele(SortDef sort, Vector3 pointVise)
        {
            yield return new WaitForSeconds(1.2f);
            EvenementsCombatT3.PublierSortRelance(sort.slug);
            ExecuterSort(sort, CibleOuPlusProche(14f), pointVise,
                gratuit: true, puissance: 0.5f);
        }

        void ImpactCible(MonstreT2 cible, SortDef sort, int degats,
            string element, bool critique, System.Action apresImpact = null)
        {
            // Cible morte pendant l'incantation : geste déjà joué,
            // impact abandonné proprement.
            if (cible == null || !cible.Vivant) return;
            if (sort.impactDiffere)
                _vfx.Projectile(Joueur.Ancres, cible.Ancres, sort, () =>
                {
                    // Cible morte pendant le vol : pas d'impact sur
                    // un cadavre (le projectile s'est déjà éteint).
                    if (cible == null || !cible.Vivant) return;
                    _vfx.ImpactTorse(cible.Ancres, sort);
                    ImpactElementaire(cible, degats, element, critique);
                    apresImpact?.Invoke();
                });
            else
            {
                _vfx.ImpactTorse(cible.Ancres, sort);
                ImpactElementaire(cible, degats, element, critique);
                apresImpact?.Invoke();
            }
        }

        string ElementEffectif(SortDef sort)
        {
            // Essence R : éclat runique, mur élémentaire, grande inscription.
            if (sort.slug == "eclat_runique" || sort.slug == "mur_elementaire"
                || sort.slug == "grande_inscription")
                return EssenceId;
            return sort.element == "neutre" && ElementAccordage != "neutre"
                ? ElementAccordage : sort.element;
        }

        int DegatsSort(SortDef sort, int lv, MonstreT2 cible)
        {
            float mult = MultSort(sort.slug, lv);
            float baseDegats = 12f * (1f + 0.02f * (Niveau - 1)) * mult;
            if (Time.time < _finBenediction)
                baseDegats *= 1f + _bonusBenediction;
            // Première lueur : lumière bonus contre l'ombre.
            if (sort.element == "lumiere" && cible != null
                && cible.Definition.Element == "ombre"
                && NiveauSort("premiere_lueur") > 0)
                baseDegats *= 1.2f;
            // Entre-deux : dégâts bonus depuis le dos / après esquive.
            if (Time.time < _finInvisible
                && NiveauSort("entre_deux") > 0)
                baseDegats *= 1.35f;
            return Mathf.RoundToInt(baseDegats);
        }

        void ImpactElementaire(MonstreT2 cible, int degatsBase, string element,
            bool critique)
        {
            if (cible == null || !cible.Vivant || degatsBase <= 0) return;
            float mult = _catalogue.MultiplicateurElement(
                element, cible.Definition.Element);
            int montant = Mathf.Max(1, Mathf.RoundToInt(
                degatsBase * mult * (critique ? 1.5f : 1f)));
            cible.RecevoirDegatsT2(montant, element, critique);
            _agregateur.Ajouter(cible.Ancres, montant, critique, Time.time);
            if (mult > 1f && Time.time - _dernierTexteFaiblesse > 1.2f)
            {
                _dernierTexteFaiblesse = Time.time;
                _vfx.TexteEtat(cible.Ancres, "Faiblesse !");
                EvenementsCombatT2.PublierFaiblesse(cible.Definition.Id);
            }
        }

        /// <summary>
        /// Hook intégration : coup d'arme de base touché (accordage).
        /// L'attaque de base T1 reste neutre tant que l'intégration
        /// n'appelle pas ce hook.
        /// </summary>
        public void SurCoupArme(MonstreT2 cible, int degatsBase)
        {
            if (cible == null || !cible.Vivant || ElementCoupArme == "neutre") return;
            float mult = _catalogue.MultiplicateurElement(
                ElementCoupArme, cible.Definition.Element);
            // Delta exact appliqué tel quel (pas de double
            // multiplicateur via ImpactElementaire). Résistance :
            // non réductible après coup, défaut nommé intégration.
            int bonus = Mathf.RoundToInt(degatsBase * (mult - 1f));
            if (bonus > 0)
            {
                cible.RecevoirDegatsT2(bonus, ElementCoupArme, false);
                _agregateur.Ajouter(cible.Ancres, bonus, false, Time.time);
            }
        }

        int DegatsTick(float mult, int lv, float puissance) =>
            Mathf.Max(1, Mathf.RoundToInt(
                12f * (1f + 0.02f * (Niveau - 1)) * mult * puissance));

        void PoserZone(SortDef sort, Vector3 centre, int lv, ConfigZoneT3 cfg,
            float duree, float rayon = -1f)
        {
            cfg.Slug = sort.slug;
            cfg.CentreSol = new Vector3(centre.x, transform.position.y, centre.z);
            cfg.Rayon = rayon > 0f ? rayon
                : PresentateurVfxT3.RayonZonePour(sort, lv);
            // Pieds de pierre : sorts de Terre plus larges dans les Mines.
            if (cfg.Element == "terre" && NiveauSort("pieds_de_pierre") > 0)
                cfg.Rayon *= 1.15f;
            cfg.Duree = duree;
            var go = new GameObject("ZoneT3_" + sort.slug);
            go.AddComponent<ZoneSortT3>().Initialiser(cfg, _catalogue, _vfx, Joueur);
        }

        void AppliquerEffet(SortDef sort, int lv, MonstreT2 cible,
            Vector3 pointVise, string element, bool critique, int degats,
            float puissance)
        {
            switch (sort.slug)
            {
                // ---------- Runiste ----------
                case "eclat_runique":
                    ImpactCible(cible, sort, degats, element, critique);
                    break;
                case "cercle_de_garde":
                    _bouclier += 14 + 7 * lv;
                    PoserZone(sort, transform.position, lv, new ConfigZoneT3
                    {
                        Element = "lumiere",
                        SoinParTickJoueur = Mathf.RoundToInt(
                            (1.5f + 0.7f * lv) * puissance),
                    }, duree: 6f);
                    break;
                case "mur_elementaire":
                    // Mur devant le lanceur, ellipse horizontale au sol :
                    // blesse et ralentit qui le traverse (jamais tournée).
                    PoserZone(sort, transform.position + DirectionVisage() * 2.9f,
                        lv, new ConfigZoneT3
                        {
                            Element = element,
                            DegatsParTick = DegatsTick(0.40f + 0.13f * lv, lv, puissance),
                            FacteurRalentissement = 0.5f,
                            DegatsDetonation = 18,
                        }, duree: 6f);
                    break;
                case "detonation_de_rune":
                {
                    int detonated = 0;
                    foreach (var zone in new List<ZoneSortT3>(ZoneSortT3.Actives))
                    {
                        if (!zone.EstDetonable) continue;
                        zone.Detoner(0.9f + 0.25f * lv);
                        detonated++;
                    }
                    if (detonated == 0)
                    {
                        // Repli Godot : explosion autour du lanceur.
                        _vfx.T2.EllipseSolRayon(transform.position, 76f / 16f,
                            couchesBackFront: true, duree: 0.8f);
                        foreach (var m in MonstresAutour(transform.position, 76f / 16f))
                        {
                            _vfx.ImpactTorse(m.Ancres, sort);
                            ImpactElementaire(m, degats, "feu", critique);
                        }
                        _vfx.TexteEtat(Joueur.Ancres, "Aucune zone posée");
                    }
                    break;
                }
                case "grande_inscription":
                    PoserZone(sort, pointVise, lv, new ConfigZoneT3
                    {
                        Element = element,
                        DegatsParTick = DegatsTick(0.55f + 0.18f * lv, lv, puissance),
                        IntervalleTick = 0.6f, DegatsDetonation = 26,
                    }, duree: 6f);
                    break;

                // ---------- Géomancien des Profondeurs ----------
                case "piliers_de_pierre":
                {
                    int count = 3 + (lv >= 3 ? 1 : 0) + (lv >= 5 ? 1 : 0);
                    Vector3 centre = transform.position + DirectionVisage() * (78f / 16f);
                    Vector3 perp = Vector3.Cross(Vector3.up, DirectionVisage());
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 pos = centre + perp
                            * ((i - (count - 1) / 2f) * (34f / 16f));
                        PoserZone(sort, pos, lv, new ConfigZoneT3
                        {
                            Element = "terre",
                            DegatsParTick = DegatsTick(0.34f + 0.11f * lv, lv, puissance),
                            Statut = StatutT2.Enracinement, DureeStatut = 0.7f,
                            DegatsDetonation = 14,
                        }, duree: 5f);
                    }
                    break;
                }
                case "pluie_de_rocs":
                    PoserZone(sort, pointVise, lv, new ConfigZoneT3
                    {
                        Element = "terre",
                        DegatsParTick = DegatsTick(0.45f + 0.15f * lv, lv, puissance),
                        IntervalleTick = 0.55f,
                        Statut = StatutT2.Enracinement, DureeStatut = 0.45f,
                    }, duree: 5.5f);
                    break;
                case "faille_lente":
                    // Ligne au sol devant, ellipse horizontale : ralentit
                    // et fissure l'armure (marque = +dégâts reçus).
                    PoserZone(sort, transform.position + DirectionVisage() * 4f,
                        lv, new ConfigZoneT3
                        {
                            Element = "terre",
                            DegatsParTick = DegatsTick(0.26f + 0.09f * lv, lv, puissance),
                            FacteurRalentissement = 0.42f,
                            Statut = StatutT2.Marque, DureeStatut = 1.4f,
                            ForceStatut = 0.18f + 0.04f * lv,
                        }, duree: 6f);
                    break;
                case "peau_de_cristal":
                    _bouclier += 24 + 11 * lv;
                    _vfx.TexteEtat(Joueur.Ancres, "Peau de cristal");
                    break;
                case "eveil_de_la_montagne":
                    PoserZone(sort, pointVise, lv, new ConfigZoneT3
                    {
                        Element = "terre",
                        DegatsParTick = DegatsTick(0.62f + 0.20f * lv, lv, puissance),
                        IntervalleTick = 0.6f, FacteurRalentissement = 0.55f,
                        ForceAspiration = 55f / 16f,
                    }, duree: 6f);
                    break;

                // ---------- Tisseur d'Échos ----------
                case "vortex_de_rosee":
                    PoserZone(sort, pointVise, lv, new ConfigZoneT3
                    {
                        Element = "eau",
                        DegatsParTick = DegatsTick(0.36f + 0.12f * lv, lv, puissance),
                        IntervalleTick = 0.55f, FacteurRalentissement = 0.5f,
                        ForceAspiration = (72f + 8f * lv) / 16f,
                        Statut = StatutT2.Enracinement, DureeStatut = 0.55f,
                    }, duree: 6f);
                    break;
                case "tonnerre_en_retour":
                    StartCoroutine(Tonnerre(cible, sort, degats, element, critique, lv));
                    break;
                case "double_inscription":
                {
                    string retenu = DernierSortRelancable();
                    if (string.IsNullOrEmpty(retenu))
                    {
                        PoserZone(sort, pointVise, lv, new ConfigZoneT3
                        {
                            Element = "eau", Piege = true,
                            DegatsParTick = DegatsTick(1.2f + 0.3f * lv, lv, puissance),
                            DegatsDetonation = DegatsTick(1.2f + 0.3f * lv, lv, puissance),
                        }, duree: 16f);
                        _vfx.TexteEtat(Joueur.Ancres, "Rune explosive");
                    }
                    else
                    {
                        string slugRelance = retenu;
                        PoserZone(sort, pointVise, lv, new ConfigZoneT3
                        {
                            Element = "eau", Piege = true,
                            SurDeclenchement = pos =>
                            {
                                var relance = _catalogue.Sort(slugRelance);
                                if (relance == null) return;
                                EvenementsCombatT3.PublierSortRelance(slugRelance);
                                ExecuterSort(relance, CibleOuPlusProche(14f), pos,
                                    gratuit: true, puissance: 0.6f);
                            },
                        }, duree: 16f);
                        _vfx.TexteEtat(Joueur.Ancres,
                            "Rune : " + _catalogue.Sort(retenu).nom);
                    }
                    break;
                }
                case "silence_tisse":
                    PoserZone(sort, pointVise, lv, new ConfigZoneT3
                    {
                        Element = "ombre", Silence = true,
                        DureeSilence = 1.6f + 0.4f * lv,
                        FacteurRalentissement = 0.7f,
                    }, duree: 6f);
                    break;
                case "choeur_des_echos":
                    StartCoroutine(Choeur(lv, puissance));
                    break;

                // ---------- Pèlerin ----------
                case "lumiere_douce":
                    // PV bas (< 65 %) : soin ; sinon dégâts lumière torse.
                    if (cible != null && Joueur.Pv >= Joueur.PvMax * 0.65f)
                        ImpactCible(cible, sort, degats, "lumiere", critique);
                    else
                    {
                        int soin = Mathf.RoundToInt((12 + 5 * lv) * puissance);
                        Joueur.Soigner(soin);
                        _vfx.NombreSoin(Joueur.Ancres, soin);
                    }
                    break;
                case "benediction_du_chemin":
                    _finBenediction = Time.time + 14f + 2f * lv;
                    _bonusBenediction = 0.14f + 0.04f * lv;
                    _vfx.TexteEtat(Joueur.Ancres, "Bénédiction !");
                    break;
                case "cercle_de_repos":
                    PoserZone(sort, transform.position, lv, new ConfigZoneT3
                    {
                        Element = "lumiere",
                        SoinParTickJoueur = Mathf.RoundToInt(
                            (2.2f + 0.8f * lv) * puissance),
                    }, duree: 8f);
                    break;
                case "renvoi_des_maux":
                {
                    int soin = Mathf.RoundToInt((10 + 5 * lv) * puissance);
                    Joueur.Soigner(soin);
                    _vfx.NombreSoin(Joueur.Ancres, soin);
                    _vfx.TexteEtat(Joueur.Ancres, "Purifié");
                    break;
                }
                case "aube_partagee":
                {
                    int soin = Mathf.RoundToInt((30 + 10 * lv) * puissance);
                    Joueur.Soigner(soin);
                    _vfx.NombreSoin(Joueur.Ancres, soin);
                    _finBenediction = Time.time + 12f;
                    _bonusBenediction = 0.16f;
                    PoserZone(sort, transform.position, lv, new ConfigZoneT3
                    {
                        Element = "lumiere",
                        SoinParTickJoueur = Mathf.RoundToInt(
                            (3.0f + 1.0f * lv) * puissance),
                    }, duree: 6f);
                    break;
                }

                // ---------- Veilleur d'Aube ----------
                case "rayon_d_aube":
                    ImpactCible(cible, sort, degats, "lumiere", critique);
                    break;
                case "egide_solaire":
                    _bouclier += 20 + 9 * lv;
                    _finRegenEgide = Time.time + 8f;
                    _regenEgideParSeconde = 2.0f + 0.8f * lv;
                    _vfx.TexteEtat(Joueur.Ancres, "Égide solaire");
                    break;
                case "croix_de_lumiere":
                    PoserZone(sort, pointVise, lv, new ConfigZoneT3
                    {
                        Element = "lumiere",
                        DegatsParTick = DegatsTick(0.34f + 0.11f * lv, lv, puissance),
                        SoinParTickJoueur = Mathf.RoundToInt(
                            (2.0f + 0.7f * lv) * puissance),
                        ElementFavori = "ombre", FacteurHorsFavori = 0.35f,
                    }, duree: 7f);
                    break;
                case "reveil":
                    _reveilPret = true;
                    Joueur.Soigner(Mathf.RoundToInt((16 + 6 * lv) * puissance));
                    _vfx.TexteEtat(Joueur.Ancres, "Réveil prêt");
                    break;
                case "lever_du_jour":
                {
                    int soin = Mathf.RoundToInt((26 + 9 * lv) * puissance);
                    Joueur.Soigner(soin);
                    _vfx.NombreSoin(Joueur.Ancres, soin);
                    PoserZone(sort, transform.position, lv, new ConfigZoneT3
                    {
                        Element = "lumiere",
                        DegatsParTick = DegatsTick(0.45f + 0.15f * lv, lv, puissance),
                        SoinParTickJoueur = 3,
                        Statut = StatutT2.Aveuglement,
                        DureeStatut = 2.0f + 0.5f * lv,
                        ElementFavori = "ombre", FacteurHorsFavori = 0.35f,
                    }, duree: 6f);
                    break;
                }

                // ---------- Passeur d'Ombres ----------
                case "lame_de_brume":
                    ImpactCible(cible, sort, degats, "ombre", critique, () =>
                    {
                        if (cible) cible.Statuts.Appliquer(StatutT2.Marque,
                            5f + lv, 0.20f);
                    });
                    break;
                case "pas_d_ombre":
                {
                    // Téléportation courte derrière la cible, traînée
                    // derrière au départ (présentateur dash), jamais
                    // d'effet collé au corps à l'arrivée.
                    MonstreT2 proche = CibleOuPlusProche((210f + 20f * lv) / 16f);
                    Vector3 destination;
                    if (proche != null)
                    {
                        Vector3 dir = proche.transform.position - transform.position;
                        dir.y = 0f;
                        destination = proche.transform.position
                            + dir.normalized * (26f / 16f);
                    }
                    else destination = transform.position
                        + DirectionVisage() * ((96f + 14f * lv) / 16f);
                    destination.y = transform.position.y;
                    Joueur.Moteur.Teleporter(destination);
                    if (proche != null) VisageVers(proche.transform.position);
                    _finInvisible = Time.time + 1.2f; // entre-deux
                    _vfx.TexteEtat(Joueur.Ancres, "Pas d'ombre");
                    break;
                }
                case "voile_de_silence":
                    PoserZone(sort, pointVise, lv, new ConfigZoneT3
                    {
                        Element = "ombre", Silence = true,
                        DureeSilence = 1.8f + 0.4f * lv,
                        Statut = StatutT2.Aveuglement, DureeStatut = 1.6f,
                    }, duree: 6f);
                    break;
                case "marque_du_passeur":
                    if (cible != null)
                    {
                        cible.Statuts.Appliquer(StatutT2.Marque,
                            8f + lv, MultSort(sort.slug, lv));
                        _vfx.TexteEtat(cible.Ancres, "Marqué");
                        ImpactCible(cible, sort,
                            DegatsTick(0.4f, lv, puissance), "ombre", critique);
                    }
                    break;
                case "traversee_des_ombres":
                    StartCoroutine(Traversee(sort, lv, degats, critique));
                    break;
            }
        }

        IEnumerator Tonnerre(MonstreT2 premiere, SortDef sort, int degats,
            string element, bool critique, int lv)
        {
            int rebonds = 2 + (lv >= 3 ? 1 : 0) + (lv >= 5 ? 1 : 0);
            var touchees = new HashSet<MonstreT2>();
            MonstreT2 courant = premiere;
            for (int i = 0; i <= rebonds && courant != null && courant.Vivant; i++)
            {
                touchees.Add(courant);
                var cible = courant;
                _vfx.Projectile(Joueur.Ancres, cible.Ancres, sort, () =>
                {
                    _vfx.ImpactTorse(cible.Ancres, sort);
                    ImpactElementaire(cible, degats, element, critique);
                });
                yield return new WaitForSeconds(0.22f);
                courant = null;
                float meilleur = 8f;
                foreach (var m in FindObjectsByType<MonstreT2>(
                             FindObjectsSortMode.None))
                {
                    if (!m.Vivant || touchees.Contains(m)) continue;
                    float d = Vector3.Distance(cible.transform.position,
                        m.transform.position);
                    // Rebonds entre cibles marquées d'abord (description).
                    if (m.Statuts.Actif(StatutT2.Marque)) d *= 0.5f;
                    if (d < meilleur) { meilleur = d; courant = m; }
                }
            }
        }

        IEnumerator Choeur(int lv, float puissance)
        {
            var replay = new List<string>(_historique);
            replay.Remove("choeur_des_echos");
            int count = Mathf.Min(replay.Count, lv + 1);
            if (count == 0)
            {
                var sort = _catalogue.Sort("choeur_des_echos");
                PoserZone(sort, transform.position, lv, new ConfigZoneT3
                {
                    Element = "eau",
                    DegatsParTick = DegatsTick(0.55f, lv, puissance),
                }, duree: 5f);
                yield break;
            }
            for (int i = 0; i < count; i++)
            {
                yield return new WaitForSeconds(0.55f);
                var relance = _catalogue.Sort(replay[replay.Count - count + i]);
                if (relance == null) continue;
                EvenementsCombatT3.PublierSortRelance(relance.slug);
                ExecuterSort(relance, CibleOuPlusProche(14f),
                    transform.position + DirectionVisage() * 5f,
                    gratuit: true, puissance: 0.6f * puissance);
            }
        }

        IEnumerator Traversee(SortDef sort, int lv, int degats, bool critique)
        {
            var cibles = MonstresAutour(transform.position,
                (150f + 12f * lv) / 16f);
            if (cibles.Count == 0)
            {
                _vfx.T2.EllipseSolRayon(transform.position, 110f / 16f,
                    couchesBackFront: true, duree: 0.8f);
                yield break;
            }
            foreach (var cible in cibles)
            {
                if (cible == null || !cible.Vivant) continue;
                Vector3 dir = cible.transform.position - transform.position;
                dir.y = 0f;
                Vector3 destination = cible.transform.position
                    + dir.normalized * 1.5f;
                destination.y = transform.position.y;
                Joueur.Moteur.Teleporter(destination);
                VisageVers(cible.transform.position);
                _vfx.ImpactTorse(cible.Ancres, sort);
                ImpactElementaire(cible, degats, "ombre", critique);
                yield return new WaitForSeconds(0.16f);
            }
            _finInvisible = Time.time + 1.2f;
        }

        string DernierSortRelancable()
        {
            for (int i = _historique.Count - 1; i >= 0; i--)
                if (_historique[i] != "double_inscription"
                    && _historique[i] != "choeur_des_echos")
                    return _historique[i];
            return "";
        }

        List<MonstreT2> MonstresAutour(Vector3 centre, float rayon)
        {
            var liste = new List<MonstreT2>();
            foreach (var m in FindObjectsByType<MonstreT2>(FindObjectsSortMode.None))
            {
                if (!m.Vivant) continue;
                Vector3 d = m.transform.position - centre; d.y = 0f;
                if (d.magnitude <= rayon) liste.Add(m);
            }
            return liste;
        }

        MonstreT2 CibleOuPlusProche(float portee)
        {
            MonstreT2 meilleur = null;
            float dist = portee;
            foreach (var m in FindObjectsByType<MonstreT2>(FindObjectsSortMode.None))
            {
                if (!m.Vivant) continue;
                float d = Vector3.Distance(transform.position, m.transform.position);
                if (d < dist) { dist = d; meilleur = m; }
            }
            return meilleur;
        }

        Vector3 DirectionVisage()
        {
            Vector3 dir = transform.forward; dir.y = 0f;
            return dir.sqrMagnitude < 0.001f ? Vector3.forward : dir.normalized;
        }

        void VisageVers(Vector3 position)
        {
            Vector3 dir = position - transform.position; dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.LookRotation(dir.normalized);
            Joueur.Anim.FaceTowards(dir);
        }

        // Republication T2 : HUD/pont T2 lisent classe/accordage tels quels.
        // Hors lignée T3 (Écuyer/Chasseur), T2 reste la source : silence ici.
        bool LigneeT3 => ClasseBaseId == "runiste" || ClasseBaseId == "pelerin";

        void PublierClasse()
        {
            if (!LigneeT3) return;
            EvenementsCombatT2.PublierClasse(new ClasseT2
            {
                ClasseBaseId = ClasseBaseId,
                ClasseEvolutionId = ClasseEvolutionId,
                Niveau = Niveau,
            });
        }

        void PublierAccordage()
        {
            if (!LigneeT3) return;
            EvenementsCombatT2.PublierAccordage(new AccordageT2
            {
                AccordageId = AccordageId,
                ElementId = ElementAccordage,
                Debloque = AccordageDebloque,
            });
        }

        void PublierDifficulte() =>
            EvenementsCombatT3.PublierDifficulte(new DifficulteT3
            {
                Eprouve = Eprouve, NiveauJoueur = Niveau,
                Debloque = EprouveDebloque,
            });

        void PublierRessources()
        {
            var r = new RessourcesT3
            {
                Pv = Joueur != null ? Joueur.Pv : 0,
                PvMax = Joueur != null ? Joueur.PvMax : 0,
                Sp = Sp, SpMax = SpMax, Niveau = Niveau,
                ClasseBaseId = ClasseBaseId,
                ClasseEvolutionId = ClasseEvolutionId,
                AccordageId = AccordageId, EssenceId = EssenceId,
                Runes = Runes, Eprouve = Eprouve,
            };
            EvenementsCombatT3.PublierRessources(r);
            EvenementsCombatT2.PublierRessources(new RessourcesT2
            {
                Pv = r.Pv, PvMax = r.PvMax, Sp = r.Sp, SpMax = r.SpMax,
                Niveau = r.Niveau, ClasseBaseId = r.ClasseBaseId,
                ClasseEvolutionId = r.ClasseEvolutionId,
                AccordageId = r.AccordageId,
            });
        }
    }
}
