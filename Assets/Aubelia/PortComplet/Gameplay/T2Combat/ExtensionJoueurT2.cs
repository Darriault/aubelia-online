using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Aubelia.Audio;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.PhysiqueAudio;

namespace Aubelia.PortComplet.Gameplay.T2Combat
{
    /// <summary>
    /// Extension T2 du joueur : se pose sur le même GameObject que
    /// JoueurT1 (mouvement/physique/PV/attaque de base T1 inchangés) et
    /// ajoute la tranche 5-20 —
    ///  - classes de base niveau 5 : Chasseur (Écuyer déjà T1), choix
    ///    déjà fait en q05, lu depuis JoueurT1.ClasseId ou le champ ;
    ///  - évolution niveau 10 : Écuyer -> Garde-Brume / Lame des Cendres,
    ///    Chasseur -> Pisteur Sylvestre / Fauconnier des Falaises ;
    ///  - sorts du catalogue existant (classes-sorts.json) branchés sur
    ///    la barre 1-5 (sig/ult/s3/s4/s5), points/prérequis du catalogue,
    ///    SP/recharges/incantations du catalogue ;
    ///  - accordages élémentaires niveau 8 (braise/feu, rosée/eau,
    ///    brume/ombre, pierre/terre) : élément des sorts neutres et du
    ///    coup d'arme (API ElementCoupArme/SurCoupArme pour l'intégration),
    ///    faiblesses monstres +50 % avec texte « Faiblesse ! » throttlé ;
    ///  - zones au sol télégraphiées annulables : touche du sort ->
    ///    disque de portée + réticule souris séparés -> clic gauche
    ///    confirme, clic droit/Échap annule, aucun SP dépensé si annulé.
    /// Règles de placement Dave via LanceurSorts + PresentateurVfxT2 :
    /// effet d'arme sur le lanceur, impact centré torse du monstre,
    /// projectile parti de l'arme, nom d'incantation au-dessus de la
    /// tête, ellipse plate au sol bottes visibles, dégâts agrégés.
    /// Effets chiffrés repris de player.gd (_apply_spell_effect) :
    /// dégâts en multiples du coup de base (~12, +2 %/niveau), zones et
    /// statuts aux mêmes durées/rayons (px Godot / 16 = mètres).
    /// Coutures nommées (lot exclusif, T1 non touché) : JoueurT1 écoute
    /// aussi 1-5, donc l'extension (exécution avant lui) consomme la
    /// touche et le désactive un seul frame quand elle lance un sort T2
    /// (le moteur physique continue, intention conservée) ; le SP T2 est
    /// un pool propre publié sur EvenementsCombatT2 car JoueurT1
    /// n'expose pas de dépense SP — l'intégration T2 branchera le HUD
    /// dessus ou ajoutera l'API côté T1.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(JoueurT1))]
    public sealed class ExtensionJoueurT2 : MonoBehaviour
    {
        [Header("Progression T2")]
        public int Niveau = 10;
        public string ClasseBaseId = "chasseur";   // ecuyer / chasseur (q05)
        public string ClasseEvolutionId = "";      // niveau 10
        public string AccordageId = "";            // braise/rosee/brume/pierre (niv. 8)
        [Tooltip("Apprend les sorts dont le niveau requis est atteint et " +
                 "remplit la barre (tranche jouable ; l'arbre UI utilisera " +
                 "ApprendreSort avec les points).")]
        public bool ConfigurationDepart = true;
        [Tooltip("L'extension prend les touches 1-5 (barre T2).")]
        public bool PrendreBarre = true;

        public JoueurT1 Joueur { get; private set; }
        public RegistreStatutsT2 Statuts { get; } = new RegistreStatutsT2();
        public int Sp { get; private set; }
        public int SpMax => 60 + Mathf.Max(0, Niveau - 10) * 6;
        public bool EvolutionFaite => !string.IsNullOrEmpty(ClasseEvolutionId);
        public bool AccordageDebloque => Niveau >= ElementsAccordagesAubelia
            .NiveauDeblocageAccordage;
        public string ElementAccordage => AccordageDebloque
            ? ElementsAccordagesAubelia.IdGodot(ElementsAccordagesAubelia.ElementDe(
                ElementsAccordagesAubelia.AccordageDepuisIdGodot(AccordageId)))
            : "neutre";
        public static bool JoueurCamoufle { get; private set; }

        CatalogueGameplay _catalogue;
        BarreSortsRuntime _barre;
        LanceurSorts _lanceur;
        PresentateurVfxT2 _vfx;
        AgregateurDegats _agregateur;
        readonly Dictionary<string, int> _niveauxSorts =
            new Dictionary<string, int>();
        readonly Dictionary<string, float> _pretA = new Dictionary<string, float>();
        int _pointsDepenses;
        float _finIncantation, _regenSp, _dernierTexteFaiblesse;
        float _bouclier, _finAncre, _finEnduction, _finCamouflage;
        float _finRiposte, _bonusPremierCoup;
        bool _prochainCritique, _ventPorteurPret;
        int _dernierPvConnu = -1;
        SortDef _telegrapheEnCours;
        Vector3 _pointVise;
        bool _desactiverJoueurCeFrame;

        // Multiples de dégâts Godot (player.gd) par sort, niveau 1 du sort ;
        // +par niveau de sort dans DegatsSort.
        static float MultSort(string slug, int lv)
        {
            switch (slug)
            {
                case "tir_double": return 0.75f + 0.20f * lv;      // x2 projectiles
                case "recul_vif": return 1.0f + 0.25f * lv;
                case "laceration_vive": return 0.68f + 0.14f * lv; // par coup, 3-5 coups
                case "riposte_blanche": return 1.3f + 0.3f * lv;   // 2,2+0,4 en fenêtre
                case "plongeon_du_faucon": return 1.4f + 0.3f * lv; // 1,9 si marqué
                case "tir_de_corniche": return 2.1f + 0.45f * lv;
                case "bourrasque": return 0.8f + 0.22f * lv;
                case "danse_des_braises": return 1.8f + 0.35f * lv;
                case "enduction_de_braise": return 0.9f + 0.2f * lv; // impact + brûlure
                case "marque_de_proie": return 0.4f + 0.1f * lv;
                default: return 0f; // zones/buffs/dash : effets dédiés
            }
        }

        void Awake()
        {
            Joueur = GetComponent<JoueurT1>();
            _catalogue = CatalogueGameplay.Charger();
            _vfx = GetComponent<PresentateurVfxT2>()
                   ?? gameObject.AddComponent<PresentateurVfxT2>();
            _barre = new BarreSortsRuntime(_catalogue);
            _lanceur = new LanceurSorts(_catalogue, _vfx, _barre);
            _agregateur = new AgregateurDegats(_vfx);
            Sp = SpMax;
            // Choix q05 déjà fait côté T1 : le reprendre s'il est connu.
            if (Joueur.ClasseId == "ecuyer" || Joueur.ClasseId == "chasseur")
                ClasseBaseId = Joueur.ClasseId;
            DefinirProgressionT2(Niveau, ClasseBaseId, ClasseEvolutionId);
            EvenementsCombatT1.RessourcesJoueurChangees += SurRessourcesT1;
            EvenementsCombatT1.ExperienceGagnee += SurExperienceT1;
            EvenementsCombatT1.JoueurMort += SurJoueurMort;
        }

        void OnDestroy()
        {
            EvenementsCombatT1.RessourcesJoueurChangees -= SurRessourcesT1;
            EvenementsCombatT1.ExperienceGagnee -= SurExperienceT1;
            EvenementsCombatT1.JoueurMort -= SurJoueurMort;
            JoueurCamoufle = false;
        }

        // Mort pendant une incantation T2 : résolution abandonnée,
        // aucun effet fantôme après réapparition, blocage levé.
        void SurJoueurMort()
        {
            _lanceur.Interrompre();
            _finIncantation = 0f;
        }

        // Bouclier (Bouclier d'aube pâle / Forteresse / Peau de brume) :
        // JoueurT1 encaisse, l'extension rembourse depuis la réserve.
        void SurRessourcesT1(RessourcesJoueurT1 r)
        {
            if (_dernierPvConnu >= 0 && r.Pv < _dernierPvConnu && _bouclier > 0f)
            {
                int perte = _dernierPvConnu - r.Pv;
                int absorbe = Mathf.Min(perte, Mathf.FloorToInt(_bouclier));
                if (absorbe > 0)
                {
                    _bouclier -= absorbe;
                    _finRiposte = Time.time + 3f; // fenêtre de riposte
                    _dernierPvConnu = r.Pv + absorbe;
                    Joueur.Soigner(absorbe);
                    return;
                }
            }
            _dernierPvConnu = r.Pv;
        }

        // Expérience de monstre : déjà publiée par JoueurT1 (source
        // monstre:) ; l'extension suit le niveau 10-20 sans doubler l'XP
        // côté quêtes (le pont T1 reste la source de l'état quêtes).
        void SurExperienceT1(ExperienceT1 e)
        {
            if (e.Source == null || !e.Source.StartsWith("monstre:")) return;
            GagnerExperienceT2(e.Montant);
        }

        int _experienceT2;
        public void GagnerExperienceT2(int montant)
        {
            // Audit 2026-12-16 : plafond 50 (voir DefinirProgressionT2).
            if (montant <= 0 || Niveau >= 50) return;
            _experienceT2 += montant;
            while (Niveau < 50 && _experienceT2 >= 100 * Niveau)
            {
                _experienceT2 -= 100 * Niveau;
                Niveau++;
                Sp = SpMax;
                if (ConfigurationDepart) ApprendreSelonNiveau();
                PublierRessources();
            }
        }

        /// <summary>(Re)construit classe/évolution/barre pour la tranche.</summary>
        public void DefinirProgressionT2(int niveau, string classeBase,
            string classeEvolution)
        {
            // Audit équilibrage 2026-12-16 : l'extension T2 porte les
            // lignées Écuyer/Chasseur jusqu'au niveau 50 (ponts T3-T5),
            // comme T3 pour Runiste/Pèlerin. Le plafond 20 gelait
            // leurs dégâts de sorts (unité niveau 20) et leur SP (120)
            // pendant 30 niveaux : -30 % de DPS vs l'autre moitié des
            // classes au niveau 50, à chiffres de catalogue égaux.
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
            // index catalogue : 1 signature, 5 ultime, 2/3/4 actifs.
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
            JoueurCamoufle = Time.time < _finCamouflage;
            if (!PrendreBarre) return;
            if (_telegrapheEnCours != null) { TickTelegraphe(); return; }
            for (int i = 1; i <= 5; i++)
                if (EntreesAubelia.Appuyee(Key.Digit1 + (i - 1)))
                    LancerSortBarre(i);
        }

        void LateUpdate()
        {
            // Réactive JoueurT1 après le frame où la touche a été consommée.
            if (_desactiverJoueurCeFrame)
            {
                _desactiverJoueurCeFrame = false;
                Joueur.enabled = true;
            }
        }

        void ConsommerToucheCeFrame()
        {
            // JoueurT1 écoute aussi 1-5/clic : un frame désactivé évite le
            // double lancement, le moteur physique continue sur l'intention.
            Joueur.enabled = false;
            _desactiverJoueurCeFrame = true;
        }

        void Regen()
        {
            _regenSp += Time.deltaTime;
            if (_regenSp < 0.5f) return;
            _regenSp = 0f;
            int sp = Mathf.Min(SpMax, Sp + 2);
            if (sp != Sp) { Sp = sp; PublierRessources(); }
        }

        // --- Visée de zone : télégraphe séparé, annulable, sans coût ---
        void TickTelegraphe()
        {
            _pointVise = PointSolSouris(_telegrapheEnCours);
            _vfx.TelegrapheReticule(_pointVise,
                PresentateurVfxT2.RayonZonePour(_telegrapheEnCours));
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
                ConsommerToucheCeFrame(); // le clic confirme, pas d'attaque de base
                ExecuterSort(sort, null, _pointVise);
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
            // Borné à la portée visée du catalogue (px / 16 = mètres).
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
            if (Statuts.Actif(StatutT2.Enracinement)
                && sort.placement == "dash") return false;

            ConsommerToucheCeFrame();
            if (sort.placement == "zone")
            {
                _telegrapheEnCours = sort;
                _pointVise = PointSolSouris(sort);
                _lanceur.CommencerTelegraphe(Joueur.Ancres, sort, _pointVise,
                    PresentateurVfxT2.RayonZonePour(sort));
                return true;
            }
            MonstreT2 cible = null;
            // Front défensif (bouclier, garde) : aucun monstre requis,
            // sinon impossible à lever hors combat. Front offensif
            // (impact torse) et target exigent une cible.
            if (sort.placement == "target"
                || (sort.placement == "front" && sort.impactCentreTorse))
            {
                cible = CibleOuPlusProche(14f);
                if (cible == null) return false;
                VisageVers(cible.transform.position);
            }
            return ExecuterSort(sort, cible, transform.position);
        }

        bool ExecuterSort(SortDef sort, MonstreT2 cible, Vector3 pointVise)
        {
            // Recharge vérifiée avant de consommer critique/bonus :
            // un lancement refusé ne doit rien dépenser.
            if (!_barre.Pret(sort.slug, Time.time)) return false;
            int lv = Mathf.Max(1, NiveauSort(sort.slug));
            string element = ElementEffectif(sort);
            int degats = DegatsSort(sort, lv, cible);
            bool critique = _prochainCritique || Random.value < 0.15f;
            _prochainCritique = false;

            // Séquence P0 : DebutIncantation (nom + anneau + clip)
            // tient sort.incantation, puis effet d'arme, projectile
            // parti de l'arme et impact centré torse à la résolution.
            // Avant, EffetArme coupait l'incantation dans le même
            // appel et AppliquerEffet frappait avant le geste.
            // SP/recharge dépensés au début, chiffres inchangés.
            if (sort.placement == "target")
            {
                // Présentation directe (même contrat que le runtime) :
                // dégâts élémentaires dédiés, jamais en double avec
                // LanceurSorts ; seule la planification est partagée.
                if (!_barre.Pret(sort.slug, Time.time)) return false;
                _barre.DeclencherRecharge(sort, Time.time);
                _vfx.AnnulerTelegraphe();
                _vfx.DebutIncantation(Joueur.Ancres, sort);
                _lanceur.PlanifierResolution(Joueur.Ancres, sort, Time.time,
                    _ =>
                    {
                        _vfx.EffetArme(Joueur.Ancres, sort);
                        AppliquerEffet(sort, lv, cible, pointVise,
                            element, critique, degats);
                    });
            }
            else if (!_lanceur.Lancer(Joueur.Ancres, sort, cible?.Ancres,
                    pointVise, DirectionVisage(), 0, critique, Time.time,
                    _ => AppliquerEffet(sort, lv, cible, pointVise,
                        element, critique, degats)))
                return false;

            Sp -= sort.coutSP;
            _pretA[sort.slug] = Time.time + sort.recharge;
            _finIncantation = Time.time + sort.incantation;
            Joueur.BloquerIncantation(sort.incantation);
            AubeliaAudio.Swing(transform.position);
            PublierRessources();
            return true;
        }

        // Impact à cible : projectile depuis l'arme ou impact torse direct,
        // dégâts élémentaires à l'arrivée (jamais devant le lanceur).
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

        string ElementEffectif(SortDef sort) =>
            sort.element == "neutre" && ElementAccordage != "neutre"
                ? ElementAccordage : sort.element;

        /// <summary>Élément du coup d'arme de base (accordage ou enduction).</summary>
        public string ElementCoupArme =>
            Time.time < _finEnduction ? "feu" : ElementAccordage;

        int DegatsSort(SortDef sort, int lv, MonstreT2 cible)
        {
            float mult = MultSort(sort.slug, lv);
            if (sort.slug == "riposte_blanche" && Time.time < _finRiposte)
                mult = 2.2f + 0.4f * lv;
            if (sort.slug == "plongeon_du_faucon" && cible != null
                && cible.Statuts.Actif(StatutT2.Marque))
                mult = 1.9f + 0.3f * lv;
            float baseDegats = 12f * (1f + 0.02f * (Niveau - 1)) * mult;
            int oeil = NiveauSort("oeil_de_piste");
            if (oeil > 0 && cible != null && cible.Statuts.Actif(StatutT2.Marque))
                baseDegats *= 1f + 0.05f * oeil;
            if (_bonusPremierCoup > 0f)
            {
                baseDegats *= 1f + _bonusPremierCoup;
                _bonusPremierCoup = 0f;
            }
            return Mathf.RoundToInt(baseDegats);
        }

        // Impact élémentaire complet : multiplicateur, faiblesse, marque,
        // enduction (flamme sur le monstre touché, jamais sur la lame),
        // double braise, affichage agrégé.
        void ImpactElementaire(MonstreT2 cible, int degatsBase, string element,
            bool critique, bool peutDoubleBraise = true)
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
            if (Time.time < _finEnduction && cible.Vivant)
            {
                cible.Statuts.Appliquer(StatutT2.Brulure, 3f, 4f + Niveau * 0.3f);
                _vfx.ImpactTorseStrip(cible.Ancres, "enduction_de_braise");
            }
            int braise = NiveauSort("double_braise");
            // Le coup bonus ne re-déclenche pas Double Braise
            // (récursion géométrique possible sinon).
            if (peutDoubleBraise && braise > 0 && cible.Vivant
                && Random.value < 0.10f + 0.04f * braise)
                StartCoroutine(DoubleBraise(cible, montant));
        }

        IEnumerator DoubleBraise(MonstreT2 cible, int montantInitial)
        {
            yield return new WaitForSeconds(0.12f);
            if (cible == null || !cible.Vivant) yield break;
            _vfx.ImpactTorseStrip(cible.Ancres, "enduction_de_braise");
            ImpactElementaire(cible, Mathf.Max(1, montantInitial / 2),
                "feu", false, peutDoubleBraise: false);
        }

        /// <summary>
        /// Hook intégration : coup d'arme de base touché (accordage,
        /// enduction, passifs). L'attaque de base T1 reste neutre tant
        /// que l'intégration n'appelle pas ce hook.
        /// </summary>
        public void SurCoupArme(MonstreT2 cible, int degatsBase)
        {
            if (cible == null || !cible.Vivant) return;
            float mult = _catalogue.MultiplicateurElement(
                ElementCoupArme, cible.Definition.Element);
            // Delta exact, appliqué tel quel : repasser par
            // ImpactElementaire ré-appliquait le multiplicateur
            // (faiblesse ×1,5 devenait ~×1,75 au total). Résistance
            // (mult < 1) : le coup de base déjà porté ne peut pas
            // être réduit après coup — l'intégration doit porter
            // l'élément dès le coup, pas en bonus (défaut nommé).
            int bonus = Mathf.RoundToInt(degatsBase * (mult - 1f));
            if (bonus > 0)
            {
                cible.RecevoirDegatsT2(bonus, ElementCoupArme, false);
                _agregateur.Ajouter(cible.Ancres, bonus, false, Time.time);
            }
            if (Time.time < _finEnduction && cible.Vivant)
            {
                cible.Statuts.Appliquer(StatutT2.Brulure, 3f, 4f + Niveau * 0.3f);
                _vfx.ImpactTorseStrip(cible.Ancres, "enduction_de_braise");
            }
        }

        void AppliquerEffet(SortDef sort, int lv, MonstreT2 cible,
            Vector3 pointVise, string element, bool critique, int degats)
        {
            switch (sort.slug)
            {
                // ---------- Garde-Brume ----------
                case "mur_de_brume":
                    PoserZone(sort, transform.position, lv, new ConfigZoneT2
                    {
                        Element = "ombre", Brume = true,
                        FacteurRalentissement = 0.55f,
                        SoinParTickJoueur = Mathf.RoundToInt(1.2f + 0.6f * lv),
                        DegatsDetonation = 12,
                    }, duree: 7f + lv);
                    break;
                case "bouclier_d_aube_pale":
                    _bouclier += 22 + 10 * lv;
                    _vfx.TexteEtat(Joueur.Ancres, "Barrière");
                    break;
                case "ancre_de_garde":
                    _finAncre = Time.time + 5f + lv;
                    ProvoquerAutour(6.5f + 0.6f * lv, 5f);
                    break;
                case "riposte_blanche":
                    _finRiposte = 0f;
                    ImpactCible(cible, sort, degats, element, critique);
                    break;
                case "forteresse_blanche":
                    _bouclier += 16 + 8 * lv;
                    PoserZone(sort, transform.position, lv, new ConfigZoneT2
                    {
                        Element = "ombre", Brume = true,
                        FacteurRalentissement = 0.4f,
                        Statut = StatutT2.Aveuglement, DureeStatut = 1.4f,
                        SoinParTickJoueur = Mathf.RoundToInt(3f + 1.2f * lv),
                        DegatsDetonation = 20,
                    }, duree: 6f);
                    break;

                // ---------- Lame des Cendres ----------
                case "pas_de_cendre":
                    Dash(DirectionVisage(), 8f);
                    PoserZone(sort, transform.position, lv, new ConfigZoneT2
                    {
                        Element = "feu", DegatsParTick = DegatsTick(0.25f, lv),
                        Statut = StatutT2.Brulure, DureeStatut = 2f,
                        ForceStatut = 3f + lv,
                    }, duree: 4f, rayon: 1.8f);
                    break;
                case "laceration_vive":
                    StartCoroutine(Laceration(cible, degats, element, critique));
                    break;
                case "enduction_de_braise":
                    // Attaque du personnage : flamme sur le monstre touché.
                    _finEnduction = Time.time + 14f + 3f * lv;
                    ImpactCible(cible, sort, degats, "feu", critique, () =>
                    {
                        if (cible) cible.Statuts.Appliquer(
                            StatutT2.Brulure, 3f, 4f + 1.5f * lv);
                    });
                    break;
                case "danse_d_esquive":
                    Dash(DirectionVisage(), 8f);
                    _prochainCritique = true;
                    break;
                case "danse_des_braises":
                    ExplosionAutour(sort, lv, element);
                    break;

                // ---------- Chasseur ----------
                case "tir_double":
                    StartCoroutine(TirDouble(cible, degats, element, critique));
                    break;
                case "piege_de_ronce":
                    PoserZone(sort, pointVise, lv, new ConfigZoneT2
                    {
                        Element = "nature",
                        DegatsParTick = DegatsTick(0.7f + 0.2f * lv, lv),
                        Statut = StatutT2.Enracinement,
                        DureeStatut = 1.8f + 0.45f * lv,
                    }, duree: 14f);
                    break;
                case "recul_vif":
                    ImpactCible(cible, sort, degats, element, critique);
                    Dash(-DirectionVisage(), 7.5f);
                    break;
                case "marque_de_proie":
                    if (cible)
                    {
                        cible.Statuts.Appliquer(StatutT2.Marque,
                            7f + lv, 0.28f + 0.09f * lv);
                        _vfx.TexteEtat(cible.Ancres, "Marqué");
                        ImpactCible(cible, sort, degats, element, critique);
                    }
                    break;
                case "pluie_de_fleches_des_champs":
                    PoserZone(sort, pointVise, lv, new ConfigZoneT2
                    {
                        Element = "nature",
                        DegatsParTick = DegatsTick(0.55f + 0.18f * lv, lv),
                        FacteurRalentissement = 0.75f,
                    }, duree: 5f);
                    break;

                // ---------- Pisteur Sylvestre ----------
                case "collet_de_seve":
                    PoserZone(sort, pointVise, lv, new ConfigZoneT2
                    {
                        Element = "nature",
                        DegatsParTick = DegatsTick(0.22f + 0.08f * lv, lv),
                        FacteurRalentissement = 0.38f,
                    }, duree: 7f);
                    break;
                case "spores_endormantes":
                    PoserZone(sort, pointVise, lv, new ConfigZoneT2
                    {
                        Element = "nature",
                        Statut = StatutT2.Sommeil,
                        DureeStatut = 1.6f + 0.4f * lv,
                    }, duree: 5f);
                    break;
                case "appel_du_sous_bois":
                    PoserZone(sort, transform.position
                        + DirectionVisage() * (4.5f + 0.5f * lv), lv,
                        new ConfigZoneT2
                        {
                            Element = "nature",
                            DegatsParTick = DegatsTick(0.32f + 0.10f * lv, lv),
                            Statut = StatutT2.Enracinement,
                            DureeStatut = 1.5f + 0.4f * lv,
                        }, duree: 4.5f);
                    break;
                case "camouflage_de_feuilles":
                    _finCamouflage = Time.time + 3.5f + 0.8f * lv;
                    _bonusPremierCoup = 0.5f + 0.12f * lv;
                    break;
                case "foret_qui_se_referme":
                    PoserZone(sort, pointVise, lv, new ConfigZoneT2
                    {
                        Element = "nature",
                        DegatsParTick = DegatsTick(0.42f + 0.14f * lv, lv),
                        FacteurRalentissement = 0.35f,
                        Statut = StatutT2.Enracinement, DureeStatut = 1.1f,
                    }, duree: 7f);
                    break;

                // ---------- Fauconnier des Falaises ----------
                case "plongeon_du_faucon":
                    if (cible)
                    {
                        ImpactCible(cible, sort, degats, element, critique, () =>
                        {
                            if (cible) cible.Statuts.Appliquer(
                                StatutT2.Aveuglement, 1.6f + 0.4f * lv, 1f);
                        });
                        _vfx.TexteEtat(cible.Ancres, "Faucon !");
                    }
                    break;
                case "tir_de_corniche":
                    ImpactCible(cible, sort, degats, element, critique);
                    break;
                case "bourrasque":
                    ExplosionAutour(sort, lv, element);
                    Dash(-DirectionVisage(), 7.5f);
                    break;
                case "oeil_du_rapace":
                    _prochainCritique = true;
                    RevelerAutour(14f + 2f * lv);
                    break;
                case "chute_du_ciel":
                    PoserZone(sort, pointVise, lv, new ConfigZoneT2
                    {
                        Element = "vent",
                        DegatsParTick = DegatsTick(0.50f + 0.16f * lv, lv),
                        IntervalleTick = 0.55f,
                    }, duree: 4.5f);
                    break;
            }
        }

        int DegatsTick(float mult, int lv) =>
            Mathf.Max(1, Mathf.RoundToInt(
                12f * (1f + 0.02f * (Niveau - 1)) * mult));

        void PoserZone(SortDef sort, Vector3 centre, int lv, ConfigZoneT2 cfg,
            float duree, float rayon = -1f)
        {
            cfg.Slug = sort.slug;
            cfg.CentreSol = new Vector3(centre.x, transform.position.y, centre.z);
            cfg.Rayon = rayon > 0f ? rayon : PresentateurVfxT2.RayonZonePour(sort);
            cfg.Duree = duree;
            var go = new GameObject("Zone_" + sort.slug);
            go.AddComponent<ZoneSortT2>().Initialiser(cfg, _catalogue, _vfx, Joueur);
        }

        void ExplosionAutour(SortDef sort, int lv, string element)
        {
            float rayon = PresentateurVfxT2.RayonZonePour(sort);
            foreach (var m in FindObjectsByType<MonstreT2>(FindObjectsSortMode.None))
            {
                if (!m.Vivant) continue;
                Vector3 d = m.transform.position - transform.position; d.y = 0f;
                if (d.magnitude > rayon) continue;
                // Strip en couches (danse_des_braises) : ellipse
                // back/front au sol autour du lanceur deja jouee par
                // le runtime, jamais recopiee centree torse par
                // monstre. Sans couches (bourrasque) : impact torse.
                if (!sort.stripBack)
                    _vfx.ImpactTorseStrip(m.Ancres,
                        PresentateurVfxT2.StripPour(sort));
                ImpactElementaire(m, DegatsSort(sort, lv, m), element, false);
                if (sort.slug == "danse_des_braises")
                    m.Statuts.Appliquer(StatutT2.Brulure, 3f, 4f + 1.5f * lv);
                if (sort.slug == "bourrasque")
                    m.Moteur.AppliquerImpulsion(
                        d.normalized * 6f + Vector3.up * 2f);
            }
        }

        IEnumerator Laceration(MonstreT2 cible, int degatsParCoup,
            string element, bool critique)
        {
            int lv = NiveauSort("laceration_vive");
            int coups = 3 + (lv >= 3 ? 1 : 0) + (lv >= 5 ? 1 : 0);
            for (int i = 0; i < coups; i++)
            {
                if (cible == null || !cible.Vivant) yield break;
                // Griffe laceration_vive centree torse a chaque coup
                // (strip porte suite Art P1, plus le repli enduction).
                _vfx.ImpactTorseStrip(cible.Ancres, "laceration_vive");
                // Rafale agrégée à l'affichage (fenêtre 0,35 s du runtime).
                ImpactElementaire(cible, degatsParCoup,
                    element, critique && i == 0);
                yield return new WaitForSeconds(0.11f);
            }
        }

        IEnumerator TirDouble(MonstreT2 cible, int degatsParTir,
            string element, bool critique)
        {
            for (int i = 0; i < 2; i++)
            {
                if (cible == null || !cible.Vivant) yield break;
                var sort = _catalogue.Sort("tir_double");
                _vfx.Projectile(Joueur.Ancres, cible.Ancres, sort, () =>
                {
                    _vfx.ImpactTorse(cible.Ancres, sort);
                    ImpactElementaire(cible, degatsParTir, element, critique);
                });
                yield return new WaitForSeconds(0.16f);
            }
        }

        void Dash(Vector3 direction, float force)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) direction = transform.forward;
            Joueur.Anim.JouerEsquive();
            Joueur.Moteur.AppliquerImpulsion(direction.normalized * force);
            if (NiveauSort("vent_porteur") > 0) _ventPorteurPret = true;
            if (_ventPorteurPret && NiveauSort("vent_porteur") > 0)
                _prochainCritique = true;
        }

        void ProvoquerAutour(float rayon, float duree)
        {
            foreach (var m in FindObjectsByType<MonstreT2>(FindObjectsSortMode.None))
                if (m.Vivant && Vector3.Distance(transform.position,
                        m.transform.position) < rayon)
                    m.ForcerCible(Joueur, duree);
            foreach (var m in FindObjectsByType<MonstreT1>(FindObjectsSortMode.None))
                if (m.Vivant && m.Definition.RayonAggro > 0f
                    && Vector3.Distance(transform.position,
                        m.transform.position) < rayon)
                    m.ForcerCible(Joueur, duree);
        }

        void RevelerAutour(float rayon)
        {
            int reveles = 0;
            foreach (var m in FindObjectsByType<MonstreT2>(FindObjectsSortMode.None))
            {
                if (!m.Vivant || reveles >= 8) continue;
                if (Vector3.Distance(transform.position,
                        m.transform.position) > rayon) continue;
                _vfx.TexteEtat(m.Ancres, m.Definition.NomAffiche + " · "
                    + m.Definition.Element);
                reveles++;
            }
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

        void PublierClasse() => EvenementsCombatT2.PublierClasse(new ClasseT2
        {
            ClasseBaseId = ClasseBaseId,
            ClasseEvolutionId = ClasseEvolutionId,
            Niveau = Niveau,
        });

        void PublierAccordage() =>
            EvenementsCombatT2.PublierAccordage(new AccordageT2
            {
                AccordageId = AccordageId,
                ElementId = ElementAccordage,
                Debloque = AccordageDebloque,
            });

        void PublierRessources() =>
            EvenementsCombatT2.PublierRessources(new RessourcesT2
            {
                Pv = Joueur != null ? Joueur.Pv : 0,
                PvMax = Joueur != null ? Joueur.PvMax : 0,
                Sp = Sp, SpMax = SpMax, Niveau = Niveau,
                ClasseBaseId = ClasseBaseId,
                ClasseEvolutionId = ClasseEvolutionId,
                AccordageId = AccordageId,
            });
    }
}
