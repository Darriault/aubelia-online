using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Aubelia.Audio;
using Aubelia.Personnage;
using Aubelia.Personnage3D.Sculpte;
using Aubelia.Physique;

namespace Aubelia.PortComplet.Gameplay.T1Combat
{
    /// <summary>
    /// Joueur jouable T1 (boucle ville -> Abords, niveaux 1-10).
    /// Déplacement relatif à la caméra basse, saut/course/endurance/nage
    /// fontaine via MoteurPhysiquePersonnage existant (vraie physique :
    /// gravité, coyote/buffer, surfaces, flottabilité). Attaque de base
    /// (clic/F) + sorts de la barre 1-5 depuis les données du catalogue
    /// (sans classe niv. 1-4, Écuyer niv. 5-10), ciblage Tab, cooldowns et
    /// SP du catalogue, placement des effets par LanceurSorts +
    /// PresentateurVfxT1 (arme sur lanceur, impact torse monstre).
    /// Présentation : sprites directionnels Aubelia (repli assumé T1) ou
    /// racine 3D assignée dans l'inspecteur — voir doc du lot, aucun
    /// Play Mode prétendu (Unity absent de la VM).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(MoteurPhysiquePersonnage))]
    [RequireComponent(typeof(DirectionalSpriteAnimator))]
    [RequireComponent(typeof(AncresCombatT1))]
    public sealed class JoueurT1 : MonoBehaviour
    {
        [Header("Progression T1")]
        public int Niveau = 1;
        public string ClasseId = "sans_classe";   // "ecuyer" dès le niveau 5
        [Tooltip("Miroir PRESENTATION seulement de " +
                 "EtatJoueurT1.EvolutionId (tenue sculptée de classe), " +
                 "posé par les ponts d'intégration via " +
                 "DefinirProgression/DefinirClasseSculptee. La source " +
                 "de vérité gameplay/sauvegarde reste EtatJoueurT1 : " +
                 "ce champ n'est ni lu par le gameplay ni sauvegardé ici.")]
        public string EvolutionIdSculptee = "";
        public int PvMax = 140;
        public int SpMax = 60;
        public Vector3 PointReapparition = new Vector3(0.5f, 0.2f, -4.5f); // ancrage ville spawn_joueur

        [Header("Présentation (repli sprite par défaut, 3D si assignée)")]
        [Tooltip("F = attaque de base. Intégration T1 : faux (F = forge, " +
                 "attaque au clic gauche).")]
        public bool AttaqueBaseSurToucheF = true;
        public GameObject Racine3D;
        public bool Presentation3D;
        [Tooltip("Dossier sprite joueur : joueur (gars) ou joueur_fille " +
                 "(femme-1, art P0) - même style ancre aubergiste.")]
        public string DossierSpriteJoueur = "joueur";

        public int Pv { get; private set; }
        public int Sp { get; private set; }
        public int Experience { get; private set; }
        public int ExperienceNiveauSuivant => 100 * Niveau;
        public MonstreT1 Cible { get; private set; }
        public MoteurPhysiquePersonnage Moteur { get; private set; }
        public DirectionalSpriteAnimator Anim { get; private set; }
        public AncresCombatT1 Ancres { get; private set; }
        public bool EnIncantation => Time.time < _finIncantation;

        /// <summary>Extensions T2/T3 : bloque déplacement, attaque de
        /// base et sorts T1 pendant leur incantation (même contrat
        /// que LancerSortBarre T1). Sans ça, le personnage glissait
        /// en pose d'incantation pendant un sort T2/T3.</summary>
        public void BloquerIncantation(float duree)
            => _finIncantation = Mathf.Max(_finIncantation,
                                           Time.time + Mathf.Max(0f, duree));

        CatalogueGameplay _catalogue;
        BarreSortsRuntime _barre;
        LanceurSorts _lanceur;
        PresentateurVfxT1 _vfx;
        EffetsElementaires _effets;
        readonly Dictionary<string, int> _niveauxSorts = new Dictionary<string, int>();
        readonly Dictionary<string, float> _pretA = new Dictionary<string, float>();
        PresentationSculptee _presentation;
        GameObject _anneauCible;
        float _finIncantation, _pretAttaqueBase, _regenSp, _dernierCombat;
        float _finGarde, _finSerment, _pasTimer;
        Vector3 _directionVisage = Vector3.forward;

        // Dégâts de base T1 par sort : les formules Godot vivent dans
        // player.gd (non portées, lot équilibrage) ; valeurs d'attente
        // documentées, échelle +2 %/niveau comme Godot.
        static int DegatsBaseSort(string slug)
        {
            switch (slug)
            {
                case "frappe_franche": return 17;
                case "frappe_maladroite": return 13;
                default: return 0; // provocation, pas d'arme, garde, serment, soin
            }
        }

        void Awake()
        {
            Pv = PvMax; Sp = SpMax;
            Moteur = GetComponent<MoteurPhysiquePersonnage>();
            Anim = GetComponent<DirectionalSpriteAnimator>();
            Anim.Init(DossierSpriteJoueur, 1.8f); // sprite directionnel (ancre aubergiste)
            Ancres = GetComponent<AncresCombatT1>();
            Ancres.Configurer(1.8f, "neutre");
            Ancres.SurDegats = (montant, element, critique) => RecevoirDegats(montant);
            Ancres.SurSoin = Soigner;
            _effets = GetComponent<EffetsElementaires>() ?? gameObject.AddComponent<EffetsElementaires>();
            _effets.Degats += (montant, source) => RecevoirDegats(montant);
            Moteur.DegatsChute += RecevoirDegats;

            _catalogue = CatalogueGameplay.Charger();
            _vfx = GetComponent<PresentateurVfxT1>() ?? gameObject.AddComponent<PresentateurVfxT1>();
            _barre = new BarreSortsRuntime(_catalogue);
            _lanceur = new LanceurSorts(_catalogue, _vfx, _barre);
            DefinirProgression(Niveau, ClasseId);
            // Bascule sculptee progressive (volet B 2026-12-16) : prefab
            // joueur/joueuse si present et valide, repli sprite sinon.
            // Une Racine3D assignee a la main reste prioritaire
            // (AppliquerPresentation ci-dessous le signale au composant).
            _presentation = gameObject.AddComponent<PresentationSculptee>();
            _presentation.Configurer("joueur", 1.8f,
                                     OrientationSculptee.SuivreRacine);
            // Tenue de classe : champs déjà posés (inspecteur/bootstrap
            // avant AddComponent, ou DefinirProgression ci-dessus).
            _presentation.DefinirClasseSculptee(ClasseId,
                                                EvolutionIdSculptee);
            AppliquerPresentation(Presentation3D);

            _anneauCible = SpellFx.GroundRing(transform, "zone_disc", 1.3f,
                new Color(1f, 0.82f, 0.42f, 0.9f));
            _anneauCible.SetActive(false);
            PublierRessources();
        }

        /// <summary>
        /// (Re)construit sorts appris + barre 1-5 pour un niveau/classe.
        /// Sans classe : Petit soin, Frappe maladroite. Écuyer : Frappe
        /// franche, Provocation du chemin, Pas d'arme, Garde levée,
        /// Serment du premier pas (selon niveauRequis du catalogue).
        /// </summary>
        /// <param name="evolutionId">Évolution (EtatJoueurT1.EvolutionId,
        /// posée par les ponts) pour la tenue sculptée seulement ;
        /// null = garder le miroir actuel (montées de niveau internes
        /// et bootstraps sans évolution), "" = effacer (nouveau
        /// personnage / avant le choix niveau 10).</param>
        public void DefinirProgression(int niveau, string classeId,
                                       string evolutionId = null)
        {
            // Audit équilibrage 2026-12-16 : le niveau réel va jusqu'à
            // 50 (les ponts T2-T5 synchronisent sur EtatJoueurT1) ; le
            // plafond 10 gelait PvMax à 248, SpMax à 96 et l'attaque
            // de base au niveau 10 pendant que les monstres montent à
            // 29 dégâts / 1290 PV au niveau 50. PvMax/SpMax suivent la
            // même formule que GagnerExperience (+12 PV / +4 SP par
            // niveau, base 140/60), proportion courante conservée.
            Niveau = Mathf.Clamp(niveau, 1, 50);
            float fractionPv = PvMax > 0 ? (float)Pv / PvMax : 1f;
            float fractionSp = SpMax > 0 ? (float)Sp / SpMax : 1f;
            PvMax = 140 + (Niveau - 1) * 12;
            SpMax = 60 + (Niveau - 1) * 4;
            Pv = Mathf.Clamp(Mathf.RoundToInt(PvMax * fractionPv), 0, PvMax);
            Sp = Mathf.Clamp(Mathf.RoundToInt(SpMax * fractionSp), 0, SpMax);
            ClasseId = classeId;
            if (evolutionId != null) EvolutionIdSculptee = evolutionId;
            PousserClasseSculptee();
            _niveauxSorts.Clear();
            string[] ordre = classeId == "ecuyer"
                ? new[] { "frappe_franche", "provocation_du_chemin", "pas_d_arme", "garde_levee", "serment_du_premier_pas" }
                : new[] { "petit_soin", "frappe_maladroite" };
            for (int i = 0; i < ordre.Length; i++)
            {
                var sort = _catalogue.Sort(ordre[i]);
                if (sort == null || Niveau < sort.niveauRequis) continue;
                _niveauxSorts[ordre[i]] = 1;
                _barre.Assigner(i + 1, ordre[i], _niveauxSorts);
            }
        }

        /// <summary>Tenue sculptée de classe, présentation seulement :
        /// pose le miroir d'évolution et rebascule le modèle
        /// (Classe_&lt;sexe&gt;_&lt;évolution ou classe&gt;, repli base
        /// sculptée puis sprite). Appelée par les ponts aux points où
        /// EtatJoueurT1.EvolutionId change/se restaure sans passer par
        /// DefinirProgression (évolution choisie en combat T2-T4).
        /// Ne touche ni ClasseId gameplay, ni sorts, ni sauvegarde :
        /// la source de vérité reste EtatJoueurT1.</summary>
        public void DefinirClasseSculptee(string classeId, string evolutionId)
        {
            EvolutionIdSculptee = evolutionId ?? "";
            var sculpte = _presentation
                          ?? GetComponent<PresentationSculptee>();
            if (sculpte != null)
                sculpte.DefinirClasseSculptee(
                    string.IsNullOrEmpty(classeId) ? ClasseId : classeId,
                    EvolutionIdSculptee);
        }

        void PousserClasseSculptee()
        {
            var sculpte = _presentation
                          ?? GetComponent<PresentationSculptee>();
            if (sculpte != null)
                sculpte.DefinirClasseSculptee(ClasseId,
                                              EvolutionIdSculptee);
        }

        /// <summary>Change de modèle joueur (gars/fille, cheveux plus tard
        /// sur base fixe) sans toucher au gameplay. La tenue sculptée
        /// suit le sexe immédiatement (Classe_joueur_* /
        /// Classe_joueuse_*), en plus du suivi LateUpdate existant.</summary>
        public void DefinirModeleJoueur(string dossierSprite)
        {
            DossierSpriteJoueur = dossierSprite;
            Anim.Init(DossierSpriteJoueur, 1.8f);
            var sculpte = _presentation
                          ?? GetComponent<PresentationSculptee>();
            if (sculpte != null) sculpte.Evaluer();
        }

        /// <summary>Bascule sprite directionnel / modèle 3D (verdict Dave).</summary>
        public void AppliquerPresentation(bool troisD)
        {
            Presentation3D = troisD && Racine3D != null;
            if (Racine3D) Racine3D.SetActive(Presentation3D);
            var sprite = transform.Find("Sprite");
            if (sprite) sprite.gameObject.SetActive(!Presentation3D);
            // Racine3D manuelle active = sculpte automatique en repli
            // (jamais deux corps) et sprite gere ici, pas par le composant.
            var sculpte = GetComponent<PresentationSculptee>();
            if (sculpte) sculpte.DefinirAutorise(!Presentation3D,
                                                 Presentation3D);
        }

        public string SortBarre(int touche1a5) => _barre.SortAssigne(touche1a5);

        /// <summary>Buffs self restants (secondes) pour le HUD.</summary>
        public float GardeRestante => Mathf.Max(0f, _finGarde - Time.time);
        public float SermentRestant => Mathf.Max(0f, _finSerment - Time.time);

        public float RechargeRestante(string slug)
            => _pretA.TryGetValue(slug, out var t) ? Mathf.Max(0f, t - Time.time) : 0f;

        void Update()
        {
            // Filet anti-chute infinie (tournee T5 2026-12-16) :
            // sous y=-25, retour au point de reapparition recale
            // au sol, ou a l'ancrage spawn de la scene.
            if (transform.position.y < -25f)
            {
                var cible = PointReapparition;
                float solY = float.NaN;
                var depart = new Vector3(cible.x, 70f, cible.z);
                foreach (var touche in Physics.RaycastAll(
                             depart, Vector3.down, 160f, ~0,
                             QueryTriggerInteraction.Ignore))
                {
                    if (touche.transform.IsChildOf(transform))
                        continue;
                    if (float.IsNaN(solY) || touche.point.y > solY)
                        solY = touche.point.y;
                }
                if (!float.IsNaN(solY)) cible.y = solY + 0.3f;
                else
                    foreach (var a in FindObjectsByType<
                                 Aubelia.PortComplet.Monde
                                     .PointAncrageMonde>(
                                 FindObjectsSortMode.None))
                        if (a.Nom != null
                            && a.Nom.StartsWith("spawn"))
                        { cible = a.transform.position
                                  + Vector3.up * 0.3f; break; }
                Moteur.Teleporter(cible);
            }
            _lanceur.Tick(Time.time);
            Regen();
            Deplacement();
            Ciblage();
            if ((AttaqueBaseSurToucheF && EntreesAubelia.Appuyee(Key.F)) ||
                EntreesAubelia.ClicGaucheAppuye()) AttaqueBase();
            for (int i = 1; i <= 5; i++)
                if (EntreesAubelia.Appuyee(Key.Digit1 + (i - 1))) LancerSortBarre(i);
        }

        void Regen()
        {
            _regenSp += Time.deltaTime;
            if (_regenSp >= 0.5f)
            {
                _regenSp = 0f;
                int sp = Mathf.Min(SpMax, Sp + 2);
                // Curiosité du débutant (passif) : régénération hors combat.
                int pv = Time.time - _dernierCombat > 6f && Pv > 0
                    ? Mathf.Min(PvMax, Pv + 2) : Pv;
                if (sp != Sp || pv != Pv) { Sp = sp; Pv = pv; PublierRessources(); }
            }
        }

        void Deplacement()
        {
            float x = EntreesAubelia.AxeX(), z = EntreesAubelia.AxeZ();
            var move = EntreesAubelia.DirectionRelativeCamera(x, z);
            // Dave 2026-12-17 : la marche ne doit pas arrêter pendant
            // l'attaque de base. Seule l'incantation bloque le
            // déplacement ; le combo se joue en avançant.
            bool bloque = EnIncantation;
            bool courir = EntreesAubelia.Enfoncee(Key.LeftShift)
                          || EntreesAubelia.Enfoncee(Key.RightShift);
            // Intention seulement : le moteur intègre gravité, friction de
            // surface, nage fontaine/rivière, endurance, vent, reculs.
            Moteur.DefinirIntention(bloque ? Vector3.zero : move, courir && !bloque,
                EntreesAubelia.Appuyee(Key.Space) && !bloque,
                monter: EntreesAubelia.Enfoncee(Key.Space),
                descendre: EntreesAubelia.Enfoncee(Key.C) || EntreesAubelia.Enfoncee(Key.LeftCtrl),
                sautRelache: EntreesAubelia.Relachee(Key.Space));

            if (move.sqrMagnitude > 0.01f && !bloque)
            {
                _directionVisage = move.normalized;
                // Orientation douce (2026-12-17) : avant, rotation
                // instantanee LookRotation - le corps claquait a
                // 180 deg en une frame pendant que la velocite
                // (surtout en l'air, controle 9 m/s2) tournait
                // encore, d'ou glissement lateral visible. 720 deg/s
                // au sol (demi-tour ~0,25 s, reactif), 540 en l'air.
                // VisageVers (attaque/ciblage) garde le snap.
                float vitesseAngulaire =
                    Moteur.AuSol ? 720f : 540f;
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    Quaternion.LookRotation(_directionVisage),
                    vitesseAngulaire * Time.deltaTime);
                Anim.FaceTowards(move);
            }
            else if (Moteur.VitesseHorizontale > 1.2f) Anim.FaceTowards(Moteur.Velocite);

            Anim.Moving = Moteur.VitesseHorizontale > 0.35f;
            Anim.VitesseHorizontale = Moteur.VitesseHorizontale;
            Anim.VitesseVerticale = Moteur.Velocite.y;
            Anim.EnLAir = Moteur.Etat == EtatPersonnage.EnLAir;
            Anim.Nage = Moteur.Etat == EtatPersonnage.Nage
                        || Moteur.Etat == EtatPersonnage.SousLEau;
            Anim.Glisse = Moteur.Glisse;
            Anim.Enfoncement = Moteur.AuSol ? Moteur.Proprietes.enfoncement : 0f;
            Anim.HauteurAuDessusSol = Moteur.HauteurAuDessusSol;
            Pas();
        }

        void Pas()
        {
            _pasTimer -= Time.deltaTime;
            if (!Anim.Moving || !Moteur.AuSol || _pasTimer > 0f) return;
            _pasTimer = Mathf.Clamp(1.7f / Mathf.Max(1f, Moteur.VitesseHorizontale), 0.26f, 0.55f);
            var surf = Moteur.Surface switch
            {
                TypeSurface.Pierre => FootSurface.Pierre,
                TypeSurface.Terre or TypeSurface.Boue or TypeSurface.Sable
                    or TypeSurface.Neige => FootSurface.Terre,
                TypeSurface.Glace => FootSurface.Gravier,
                TypeSurface.EauPeuProfonde => FootSurface.Eau,
                _ => FootSurface.Herbe,
            };
            AubeliaAudio.Footstep(surf, transform.position, 0.45f);
        }

        // --- Ciblage : Tab cycle les monstres vivants proches, triés ---
        void Ciblage()
        {
            if (Cible != null && (!Cible.Vivant
                || Vector3.Distance(transform.position, Cible.transform.position) > 20f))
                DefinirCible(null);
            if (!EntreesAubelia.Appuyee(Key.Tab)) return;
            var candidats = new List<MonstreT1>();
            foreach (var m in FindObjectsByType<MonstreT1>(FindObjectsSortMode.None))
                if (m.Vivant && Vector3.Distance(transform.position, m.transform.position) < 20f)
                    candidats.Add(m);
            candidats.Sort((a, b) => Vector3.Distance(transform.position, a.transform.position)
                .CompareTo(Vector3.Distance(transform.position, b.transform.position)));
            if (candidats.Count == 0) { DefinirCible(null); return; }
            int idx = Cible != null ? candidats.IndexOf(Cible) : -1;
            DefinirCible(candidats[(idx + 1) % candidats.Count]);
        }

        public void DefinirCible(MonstreT1 monstre)
        {
            Cible = monstre;
            if (monstre != null)
            {
                _anneauCible.transform.SetParent(monstre.transform, false);
                _anneauCible.transform.localPosition = new Vector3(0f, 0.03f, 0f);
                _anneauCible.SetActive(true);
            }
            else _anneauCible.SetActive(false);
        }

        MonstreT1 CibleOuPlusProche(float portee)
        {
            if (Cible != null && Cible.Vivant) return Cible;
            MonstreT1 meilleur = null; float dist = portee;
            foreach (var m in FindObjectsByType<MonstreT1>(FindObjectsSortMode.None))
            {
                if (!m.Vivant) continue;
                float d = Vector3.Distance(transform.position, m.transform.position);
                if (d < dist) { dist = d; meilleur = m; }
            }
            if (meilleur) DefinirCible(meilleur);
            return meilleur;
        }

        void VisageVers(Vector3 position)
        {
            var dir = position - transform.position; dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) return;
            _directionVisage = dir.normalized;
            transform.rotation = Quaternion.LookRotation(_directionVisage);
            Anim.FaceTowards(dir);
        }

        // --- Attaque de base : un seul effet propre, impact torse ---
        public void AttaqueBase()
        {
            if (Anim.Attacking || EnIncantation || Time.time < _pretAttaqueBase) return;
            var cible = CibleOuPlusProche(6f);
            if (cible) VisageVers(cible.transform.position);
            _pretAttaqueBase = Time.time + 0.9f;
            AubeliaAudio.Swing(transform.position);
            Anim.PlayAttack(() =>
            {
                if (cible == null || !cible.Vivant) return;
                if (Vector3.Distance(transform.position, cible.transform.position) > 2.4f) return;
                bool critique = Random.value < 0.18f;
                int montant = Mathf.RoundToInt(Random.Range(9, 15)
                    * (1f + 0.02f * (Niveau - 1)) * (critique ? 1.5f : 1f)
                    * (Time.time < _finSerment ? 1.25f : 1f));
                // Impact distinct centré torse, jamais devant le lanceur.
                _vfx.ImpactTorse(cible.Ancres, _catalogue.Sort("frappe_franche"));
                AubeliaAudio.Impact(cible.transform.position, critique);
                cible.RecevoirDegats(montant, "neutre", critique);
                _vfx.NombreDegats(cible.Ancres, montant, critique, false);
                _dernierCombat = Time.time;
            });
        }

        // --- Sorts barre 1-5 (données catalogue, placement runtime) ---
        public bool LancerSortBarre(int touche1a5)
        {
            var slug = _barre.SortAssigne(touche1a5);
            if (string.IsNullOrEmpty(slug) || Anim.Attacking || EnIncantation) return false;
            var sort = _catalogue.Sort(slug);
            if (sort == null || Sp < sort.coutSP || !_barre.Pret(slug, Time.time)) return false;

            // Front défensif (garde levée) : aucun monstre requis,
            // sinon impossible à lever hors combat.
            bool offensif = sort.placement == "target"
                || (sort.placement == "front" && sort.impactCentreTorse);
            var cible = offensif ? CibleOuPlusProche(14f) : null;
            if (offensif && (cible == null
                || Vector3.Distance(transform.position, cible.transform.position) > 14f))
                return false;
            if (cible) VisageVers(cible.transform.position);

            int degats = Mathf.RoundToInt(DegatsBaseSort(slug)
                * (1f + 0.02f * (Niveau - 1))
                * (Time.time < _finSerment ? 1.25f : 1f));
            bool critique = Random.value < 0.15f;
            // Séquence P0 : nom + anneau + incantation pendant
            // sort.incantation (déplacement bloqué par EnIncantation),
            // puis effet/projectile/impact ET effet secondaire
            // (soin, dash physique, buff) à la résolution seulement.
            // SP/recharge dépensés au début, chiffres inchangés.
            if (!_lanceur.Lancer(Ancres, sort, cible?.Ancres, transform.position,
                    _directionVisage, degats, critique, Time.time,
                    _ => AppliquerEffetSecondaire(slug, cible)))
                return false;

            Sp -= sort.coutSP;
            _pretA[slug] = Time.time + sort.recharge;
            _finIncantation = Time.time + sort.incantation;
            _dernierCombat = Time.time;
            AubeliaAudio.Swing(transform.position);
            PublierRessources();
            return true;
        }

        void AppliquerEffetSecondaire(string slug, MonstreT1 cible)
        {
            switch (slug)
            {
                case "petit_soin":
                    Soigner(22 + 2 * Niveau);
                    _vfx.NombreSoin(Ancres, 22 + 2 * Niveau);
                    break;
                case "frappe_maladroite": // recul physique du petit monstre
                    // Cible morte pendant l'incantation : pas d'impulsion
                    // sur un cadavre, l'impact a déjà été abandonné.
                    if (cible && cible.Vivant) cible.Moteur.AppliquerImpulsion(
                        _directionVisage * 3.2f + Vector3.up * 1.2f);
                    break;
                case "provocation_du_chemin": // aggro forcée autour du lanceur
                    foreach (var m in FindObjectsByType<MonstreT1>(FindObjectsSortMode.None))
                        if (m.Vivant && m.Definition.RayonAggro > 0f
                            && Vector3.Distance(transform.position, m.transform.position) < 7f)
                            m.ForcerCible(this, 6f);
                    break;
                case "pas_d_arme": // dash physique, traînée derrière (runtime)
                    Anim.JouerEsquive();
                    Moteur.AppliquerImpulsion(_directionVisage * 7.5f);
                    break;
                case "garde_levee":
                    _finGarde = Time.time + 4f;
                    break;
                case "serment_du_premier_pas":
                    _finSerment = Time.time + 10f;
                    break;
            }
        }

        // --- PV / dégâts reçus / mort / réapparition ---
        public void RecevoirDegats(int montant)
        {
            if (Pv <= 0 || montant <= 0) return;
            if (Time.time < _finGarde) montant = Mathf.Max(1, Mathf.RoundToInt(montant * 0.6f));
            Pv = Mathf.Max(0, Pv - montant);
            _dernierCombat = Time.time;
            _vfx.NombreDegats(Ancres, montant, false, true); // rouge doux, près du joueur
            AubeliaAudio.Hurt(transform.position);
            PublierRessources();
            if (Pv > 0) { Anim.JouerTouche(); return; }
            // Mort pendant une incantation : résolution abandonnée
            // (aucun effet fantôme après réapparition), blocage levé,
            // triggers one-shot en file purgés (coups fantômes P0-3).
            _lanceur.Interrompre();
            _finIncantation = 0f;
            Anim.TerminerIncantation();
            _presentation?.PurgerTriggersOneShot();
            Anim.DefinirMort(true);
            EvenementsCombatT1.PublierJoueurMort();
            Pv = PvMax; Sp = SpMax;
            _effets.Eteindre();
            Moteur.Endurance.Restaurer();
            Moteur.Teleporter(PointReapparition);
            Anim.DefinirMort(false);
            DefinirCible(null);
            PublierRessources();
        }

        public void Soigner(int montant)
        {
            if (Pv <= 0) return;
            Pv = Mathf.Min(PvMax, Pv + montant);
            PublierRessources();
        }

        // --- Expérience / niveaux (lot Quêtes peut aussi créditer ici) ---
        public void GagnerExperience(int montant, string source)
        {
            if (montant <= 0) return;
            Experience += montant;
            while (Niveau < 50 && Experience >= ExperienceNiveauSuivant)
            {
                Experience -= ExperienceNiveauSuivant;
                Niveau++;
                PvMax += 12; SpMax += 4; Pv = PvMax; Sp = SpMax;
                DefinirProgression(Niveau, ClasseId);
                EvenementsCombatT1.PublierNiveau(Niveau);
            }
            EvenementsCombatT1.PublierExperience(new ExperienceT1
            {
                Montant = montant, Source = source, NiveauApres = Niveau,
                ExperienceApres = Experience,
                ExperienceNiveauSuivant = ExperienceNiveauSuivant,
            });
            PublierRessources();
        }

        void PublierRessources() => EvenementsCombatT1.PublierRessources(new RessourcesJoueurT1
        {
            Pv = Pv, PvMax = PvMax, Sp = Sp, SpMax = SpMax, Niveau = Niveau,
        });
    }
}
