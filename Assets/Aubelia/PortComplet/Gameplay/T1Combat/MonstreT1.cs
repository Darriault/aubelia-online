using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.Monstres3D;
using Aubelia.Personnage;
using Aubelia.Physique;

namespace Aubelia.PortComplet.Gameplay.T1Combat
{
    public enum EtatMonstreT1 { Patrouille, Poursuite, Attaque, Retour, Fuite, Mort }

    /// <summary>
    /// Monstre des Abords (slime bondissant, lapin brouteur/fuyard, gobelin
    /// harceleur) sur le moteur physique existant : patrouille autour du
    /// poste, poursuite si le joueur entre dans le rayon d'aggro (ou frappe,
    /// ou Provocation du chemin), attaque au contact avec animation d'arme,
    /// retour au poste + soin si le joueur sort de la laisse. Nom et barre
    /// de vie en fondu selon la distance (règle RO3 adaptée : seulement
    /// proche ou ciblé). Mort : publie MortMonstreT1 + ExperienceT1 +
    /// ButinT1 sur EvenementsCombatT1 (lots Quêtes/Inventaire), puis
    /// réapparition au poste après délai.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(MoteurPhysiquePersonnage))]
    [RequireComponent(typeof(DirectionalSpriteAnimator))]
    [RequireComponent(typeof(AncresCombatT1))]
    public sealed class MonstreT1 : MonoBehaviour
    {
        // PERF 2026-12-16 : registre des monstres actifs (remplace les
        // FindObjectsByType du ciblage JoueurT1/ExtensionJoueurT2 à
        // adopter ; sémantique = actifs seulement, Vivant reste le
        // filtre des appelants). Itérer sur une copie tampon si
        // l'itération peut faire apparaître/disparaître un monstre.
        static readonly List<MonstreT1> _actifs = new List<MonstreT1>();
        public static IReadOnlyList<MonstreT1> Actifs => _actifs;

        void OnEnable()
        {
            if (!_actifs.Contains(this)) _actifs.Add(this);
        }

        void OnDisable()
        {
            _actifs.Remove(this);
            LibererJetonAttaque();
        }

        public DefinitionMonstreT1 Definition { get; private set; }
        public int Pv { get; private set; }
        public bool Vivant => Pv > 0;
        public EtatMonstreT1 Etat { get; private set; } = EtatMonstreT1.Patrouille;
        public MoteurPhysiquePersonnage Moteur { get; private set; }
        public DirectionalSpriteAnimator Anim { get; private set; }
        public AncresCombatT1 Ancres { get; private set; }
        public string ZoneId = "abords";
        public float DelaiReapparition = 12f;

        JoueurT1 _joueur;
        PresentationMonstreSculpte _sculpte; // null = repli sprite
        Vector3 _poste;
        Vector3 _pointPatrouille;
        float _pausePatrouille, _delaiCoup, _finProvocation, _prochainBond, _reculGobelin;
        float _accumSoinRetour; // soin de retour fractionnaire (PV/s réels)
        bool _initialise;
        GameObject _surTete;
        TextMesh _nom, _pointQuete, _pointQueteOmbre;
        bool _marqueurQuete;
        MeshRenderer _barreFond, _barreVie;
        Material _matFond, _matVie;
        Material _matFondNom, _matContourNom;
        float _alphaOcclusion = 1f, _cibleOcclusion = 1f;
        float _prochainTestOcclusion, _echelleSurTete = 1f;

        static readonly Color Creme = new Color(1f, 0.96f, 0.88f);

        // Jetons d'attaque (Dave, 2026-12-20 : « ennemis trop
        // intenses qui nous attaquent tous ») : au plus 2
        // monstres T1 frappent en même temps. Les autres
        // encerclent à distance de menace et entrent à tour de
        // rôle, comme un pack lisible plutôt qu'un mur de coups
        // synchronisés. Le jeton expire tout seul (filet si un
        // callback d'animation ne revient jamais).
        const int MaxAttaquantsSimultanes = 2;
        static readonly HashSet<MonstreT1> _jetonsAttaque =
            new HashSet<MonstreT1>();
        bool _jetonAttaque;
        float _finJetonAttaque;

        bool EssayerPrendreJetonAttaque()
        {
            if (_jetonAttaque) return true;
            _jetonsAttaque.RemoveWhere(m => m == null || !m.Vivant);
            if (_jetonsAttaque.Count >= MaxAttaquantsSimultanes)
                return false;
            _jetonsAttaque.Add(this);
            _jetonAttaque = true;
            _finJetonAttaque = Time.time + 1.25f;
            return true;
        }

        void LibererJetonAttaque()
        {
            if (!_jetonAttaque) return;
            _jetonsAttaque.Remove(this);
            _jetonAttaque = false;
        }

        /// <summary>À appeler juste après AddComponent (bootstrap/spawner).</summary>
        public void Initialiser(DefinitionMonstreT1 definition, JoueurT1 joueur)
        {
            Definition = definition;
            _joueur = joueur;
            Pv = definition.PvMax;
            _poste = transform.position;
            _pointPatrouille = _poste;
            Anim.Init(definition.DossierSprite, definition.Hauteur, definition.HauteurCorpsPx);
            Anim.walkFps = definition.Comportement == ComportementMonstreT1.Bondissant ? 6f : 9f;
            Moteur.vitesseMarche = definition.VitesseMarche;
            Moteur.vitesseCourse = definition.VitessePoursuite;
            Moteur.Endurance.Illimitee = true; // poursuite sans épuisement
            Moteur.ConfigurerHauteur(Mathf.Max(0.5f, definition.Hauteur));
            Ancres.Configurer(definition.Hauteur, definition.Element);
            Ancres.Vivant = true;
            ConstruireSurTete();
            // Monstre sculpté 3D si famille branchée (slime) et prefab
            // valide ; sinon null, sprite intégral. Nom/barre/ombre/
            // ancres intacts (seul l'enfant Sprite est masqué en 3D).
            _sculpte = PresentationMonstreSculpte.Brancher(
                gameObject, definition.DossierSprite, definition.Hauteur);
            // Premier coup décalé par individu : un pack qui
            // aggro ensemble ne frappe plus à la même frame.
            _delaiCoup = (GetInstanceID() & 3) * 0.28f;
            _initialise = true;
        }

        void Awake()
        {
            Moteur = GetComponent<MoteurPhysiquePersonnage>();
            Anim = GetComponent<DirectionalSpriteAnimator>();
            Ancres = GetComponent<AncresCombatT1>();
            Ancres.SurDegats = (montant, element, critique) => RecevoirDegats(montant, element, critique);
            Ancres.SurSoin = montant => { Pv = Mathf.Min(Definition.PvMax, Pv + montant); RafraichirBarre(); };
            var effets = GetComponent<EffetsElementaires>() ?? gameObject.AddComponent<EffetsElementaires>();
            effets.Degats += (montant, source) => RecevoirDegats(montant, source, false);
            Moteur.DegatsChute += montant => RecevoirDegats(montant, "chute", false);
        }

        // --- Nom + barre de vie, fondu par distance, contraste doux ---
        void ConstruireSurTete()
        {
            if (_surTete) Destroy(_surTete);
            _surTete = new GameObject("SurTeteT1");
            _surTete.transform.SetParent(transform, false);
            _surTete.transform.localPosition = new Vector3(0f, Definition.Hauteur + 0.34f, 0f);
            _surTete.AddComponent<BillboardYaw>();
            var nomGo = new GameObject("Nom");
            nomGo.transform.SetParent(_surTete.transform, false);
            nomGo.transform.localPosition = new Vector3(0f, 0.17f, 0f);
            _nom = nomGo.AddComponent<TextMesh>();
            _nom.text = Definition.NomAffiche + "  niv. " + Definition.Niveau;
            _nom.fontSize = 40; _nom.characterSize = 0.038f;
            _nom.anchor = TextAnchor.MiddleCenter; _nom.fontStyle = FontStyle.Bold;
            _nom.color = Creme;
            nomGo.GetComponent<MeshRenderer>().sortingOrder = 12;
            // Fond charbon chaud + contour brun fin derriere le nom
            // (meme patron que les PNJ : creme lisible sur sol clair,
            // contraste doux, jamais texte nu sur le decor).
            // Nom long : texte reduit dans sa plaque (clamp seul
            // avant = debordement, Dave 2026-12-17).
            float largeurBrute = _nom.text.Length * 0.085f + 0.3f;
            if (largeurBrute > 3.2f)
                _nom.characterSize *= 3.2f / largeurBrute;
            float largeurNom = Mathf.Clamp(largeurBrute, 1.0f, 3.2f);
            Barre(new Color(0.45f, 0.33f, 0.18f, 0.55f),
                largeurNom + 0.06f, 0.035f, out _matContourNom,
                0.17f, 0.46f, 10);
            Barre(new Color(0.16f, 0.12f, 0.09f, 0.78f),
                largeurNom, 0.02f, out _matFondNom, 0.17f, 0.40f, 11);
            _prochainTestOcclusion =
                Time.time + (GetInstanceID() & 7) * 0.015f;
            // Point ◆ doré des ennemis de quête, comme les
            // objets et les PNJ de quête (Dave, 2026-12-20) :
            // on voit quels gobelins comptent pour la quête au
            // lieu de deviner dans le pack. Posé par le
            // directeur de quêtes, jamais par le décor.
            _pointQueteOmbre = TexteSurTete(
                new Vector3(0.018f, 0.548f, 0.012f),
                new Color(0.16f, 0.11f, 0.07f, 0.85f), 12);
            _pointQuete = TexteSurTete(
                new Vector3(0f, 0.57f, 0f),
                new Color(1f, 0.82f, 0.42f), 13);
            _pointQuete.gameObject.SetActive(false);
            _pointQueteOmbre.gameObject.SetActive(false);
            _barreFond = Barre(new Color(0.16f, 0.12f, 0.09f, 0.85f), 0.92f, 0f, out _matFond);
            _barreVie = Barre(new Color(0.62f, 0.85f, 0.42f, 0.95f), 0.88f, -0.01f, out _matVie);
            RafraichirBarre();
        }

        MeshRenderer Barre(Color couleur, float largeur, float z, out Material mat,
            float y = 0f, float hauteur = 0.09f, int ordre = 11)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_surTete.transform, false);
            go.transform.localPosition = new Vector3(0f, y, z);
            go.transform.localScale = new Vector3(largeur, hauteur, 1f);
            mat = new Material(Shader.Find("Sprites/Default")) { color = couleur };
            var rendu = go.GetComponent<MeshRenderer>();
            rendu.material = mat;
            rendu.sortingOrder = ordre;
            return rendu;
        }

        TextMesh TexteSurTete(Vector3 local, Color couleur, int ordre)
        {
            var go = new GameObject("PointQueteMonstreT1");
            go.transform.SetParent(_surTete.transform, false);
            go.transform.localPosition = local;
            var tm = go.AddComponent<TextMesh>();
            tm.text = "◆";
            tm.fontSize = 72;
            tm.characterSize = 0.052f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = couleur;
            go.GetComponent<MeshRenderer>().sortingOrder = ordre;
            return tm;
        }

        /// <summary>Ennemi posé pour l'objectif de quête actif :
        /// point ◆ doré au-dessus de la tête.</summary>
        public void DefinirMarqueurQuete(bool actif)
            => _marqueurQuete = actif;

        void RafraichirBarre()
        {
            if (!_barreVie || Definition == null) return;
            float r = Mathf.Clamp01((float)Pv / Definition.PvMax);
            _barreVie.transform.localScale = new Vector3(0.88f * r, 0.09f, 1f);
            _barreVie.transform.localPosition = new Vector3(-0.44f * (1f - r), 0f, -0.01f);
            _matVie.color = new Color(
                Mathf.Lerp(0.92f, 0.62f, r), Mathf.Lerp(0.45f, 0.85f, r), 0.42f, 0.95f);
        }

        void FonduSurTete(float distanceJoueur)
        {
            // Visible proche ou ciblé, fondu 9 -> 13 m, invisible au-delà.
            bool cible = _joueur != null && _joueur.Cible == this;
            float alpha = cible ? 1f : Mathf.Clamp01((13f - distanceJoueur) / 4f);
            // Occlusion murs/cloisons + echelle ecran contenue
            // (VisibiliteNomMonde, comme les PNJ) : un nom de
            // monstre ne traverse plus un mur de crypte/maison et
            // ne remplit plus l'ecran au corps a corps. Cible
            // verrouillee : occlusion adoucie (0,35) pour garder le
            // suivi de cible lisible derriere un pilier (WoW).
            var cam = Camera.main;
            if (cam != null && (alpha > 0.02f || _marqueurQuete))
            {
                float distCam = Vector3.Distance(
                    cam.transform.position, _surTete.transform.position);
                _echelleSurTete = Mathf.Lerp(_echelleSurTete,
                    VisibiliteNomMonde.FacteurEchelle(distCam),
                    Time.deltaTime * 8f);
                _surTete.transform.localScale =
                    Vector3.one * _echelleSurTete;
                if (Time.time >= _prochainTestOcclusion)
                {
                    _prochainTestOcclusion = Time.time + 0.12f;
                    _cibleOcclusion = VisibiliteNomMonde.Occluse(
                        cam.transform.position,
                        _surTete.transform.position)
                        ? (cible ? 0.35f : 0f) : 1f;
                }
            }
            _alphaOcclusion = Mathf.MoveTowards(_alphaOcclusion,
                _cibleOcclusion, Time.deltaTime * 6f);
            alpha *= _alphaOcclusion;
            // Désencombrement des plaques en pack (capture Dave
            // 2026-12-20 : quatre plaques gobelins empilées,
            // illisibles) : dans un groupe serré, la cible et
            // le monstre le plus proche gardent leur plaque
            // pleine ; les autres passent en retrait discret.
            // Le point ◆ de quête, lui, reste toujours visible.
            if (!cible && _joueur != null && alpha > 0.02f)
            {
                int plusProches = 0;
                foreach (var autre in _actifs)
                {
                    if (autre == null || autre == this
                        || !autre.Vivant) continue;
                    if (Vector3.Distance(transform.position,
                            autre.transform.position) > 3.2f)
                        continue;
                    float dAutre = Vector3.Distance(
                        _joueur.transform.position,
                        autre.transform.position);
                    if (dAutre < distanceJoueur - 0.05f)
                        plusProches++;
                }
                if (plusProches >= 2) alpha *= 0.16f;
                else if (plusProches == 1) alpha *= 0.55f;
            }
            float alphaPoint = !_marqueurQuete ? 0f
                : VisibiliteNomMonde.AlphaDistance(
                      distanceJoueur, 20f, 38f)
                  * _alphaOcclusion;
            _surTete.SetActive(Vivant
                && (alpha > 0.02f || alphaPoint > 0.02f));
            if (!_surTete.activeSelf) return;
            var c = Creme; c.a = alpha; _nom.color = c;
            var f = _matFond.color; f.a = 0.85f * alpha; _matFond.color = f;
            var v = _matVie.color; v.a = 0.95f * alpha; _matVie.color = v;
            if (_matFondNom != null)
            { var n = _matFondNom.color; n.a = 0.78f * alpha; _matFondNom.color = n; }
            if (_matContourNom != null)
            { var n = _matContourNom.color; n.a = 0.55f * alpha; _matContourNom.color = n; }
            if (_pointQuete != null)
            {
                bool pointVisible = alphaPoint > 0.02f;
                if (_pointQuete.gameObject.activeSelf
                    != pointVisible)
                {
                    _pointQuete.gameObject.SetActive(pointVisible);
                    _pointQueteOmbre.gameObject
                        .SetActive(pointVisible);
                }
                if (pointVisible)
                {
                    var pc = _pointQuete.color;
                    pc.a = alphaPoint;
                    _pointQuete.color = pc;
                    var po = _pointQueteOmbre.color;
                    po.a = 0.85f * alphaPoint;
                    _pointQueteOmbre.color = po;
                    float pulse = 1f + 0.14f * Mathf.Sin(
                        Time.time * 3.2f
                        + (GetInstanceID() & 63) * 0.1f);
                    _pointQuete.transform.localScale =
                        Vector3.one * pulse;
                    _pointQueteOmbre.transform.localScale =
                        Vector3.one * pulse;
                }
            }
        }

        // --- Dégâts / provocation / mort ---
        public void RecevoirDegats(int montant, string element, bool critique)
        {
            if (!_initialise || !Vivant || montant <= 0) return;
            Pv = Mathf.Max(0, Pv - montant);
            RafraichirBarre();
            StartCoroutine(FlashTouche());
            if (!Vivant) { Mourir(); return; }
            // Frappé = aggro (sauf lapin : fuite), même hors rayon d'aggro.
            if (Etat != EtatMonstreT1.Poursuite
                && Etat != EtatMonstreT1.Attaque)
                _delaiCoup = Mathf.Max(_delaiCoup, 0.5f);
            Etat = Definition.Comportement == ComportementMonstreT1.Brouteur
                ? EtatMonstreT1.Fuite : EtatMonstreT1.Poursuite;
        }

        public void ForcerCible(JoueurT1 joueur, float duree)
        {
            if (!Vivant || Definition.RayonAggro <= 0f) return;
            _joueur = joueur;
            _finProvocation = Time.time + duree;
            if (Etat != EtatMonstreT1.Poursuite
                && Etat != EtatMonstreT1.Attaque)
                _delaiCoup = Mathf.Max(_delaiCoup, 0.5f);
            Etat = EtatMonstreT1.Poursuite;
        }

        IEnumerator FlashTouche()
        {
            Anim.Flash(new Color(1f, 0.62f, 0.52f));
            yield return new WaitForSeconds(0.12f);
            Anim.ResetTint();
        }

        void Mourir()
        {
            LibererJetonAttaque();
            Etat = EtatMonstreT1.Mort;
            if (_sculpte) _sculpte.JouerMort();
            Ancres.Vivant = false;
            Anim.Moving = false;
            Moteur.DefinirIntention(Vector3.zero, false, false);
            AubeliaAudio.PlayAt("cbt_mort", transform.position, 0.7f);
            EvenementsCombatT1.PublierMonstreTue(new MortMonstreT1
            {
                MonstreId = Definition.Id, NomAffiche = Definition.NomAffiche,
                Niveau = Definition.Niveau, ZoneId = ZoneId,
                Position = transform.position, TueurId = "joueur",
            });
            EvenementsCombatT1.PublierButin(Definition.TirerButin(transform.position));
            if (_joueur) _joueur.GagnerExperience(Definition.Experience, "monstre:" + Definition.Id);
            StartCoroutine(DisparaitreEtReapparaitre());
        }

        IEnumerator DisparaitreEtReapparaitre()
        {
            if (_sculpte != null && _sculpte.SculpteActif)
            {
                // Clip de mort 3D lisible, pas de rétrécissement.
                _surTete.SetActive(false);
                yield return new WaitForSeconds(0.9f);
                transform.localScale = Vector3.zero;
            }
            else
                for (float s = 1f; s > 0f; s -= Time.deltaTime * 2.2f)
                { transform.localScale = Vector3.one * Mathf.Max(0f, s); yield return null; }
            _surTete.SetActive(false);
            yield return new WaitForSeconds(DelaiReapparition);
            Moteur.Teleporter(_poste);
            transform.localScale = Vector3.one;
            if (_sculpte) _sculpte.Reinitialiser();
            Pv = Definition.PvMax;
            Ancres.Vivant = true;
            Etat = EtatMonstreT1.Patrouille;
            RafraichirBarre();
        }

        // --- IA ---
        void Update()
        {
            if (!_initialise || !Vivant || _joueur == null) return;
            _delaiCoup -= Time.deltaTime;
            if (_jetonAttaque && Time.time >= _finJetonAttaque)
                LibererJetonAttaque();
            Vector3 versJoueur = _joueur.transform.position - transform.position;
            versJoueur.y = 0f;
            float distJoueur = versJoueur.magnitude;
            float distPoste = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(_poste.x, 0f, _poste.z));
            FonduSurTete(distJoueur);
            SynchroniserAnim();

            bool provoque = Time.time < _finProvocation;
            switch (Etat)
            {
                case EtatMonstreT1.Patrouille:
                    if (Definition.RayonAggro > 0f && distJoueur < Definition.RayonAggro)
                    {
                        // Grâce d'aggro : le pack ne frappe pas
                        // dans la même seconde où il voit le joueur.
                        _delaiCoup = Mathf.Max(_delaiCoup, 0.65f);
                        Etat = EtatMonstreT1.Poursuite;
                    }
                    else if (Definition.Comportement == ComportementMonstreT1.Brouteur
                             && distJoueur < 3.2f)
                        Etat = EtatMonstreT1.Fuite;
                    else Patrouiller();
                    break;

                case EtatMonstreT1.Poursuite:
                    if (!provoque && distPoste > Definition.RayonLaisse)
                        Etat = EtatMonstreT1.Retour;
                    else if (distJoueur <= Definition.PorteeAttaque)
                        Etat = EtatMonstreT1.Attaque;
                    else AvancerVers(_joueur.transform.position, courir: true);
                    break;

                case EtatMonstreT1.Attaque:
                    if (distJoueur > Definition.PorteeAttaque * 1.35f)
                        Etat = EtatMonstreT1.Poursuite;
                    else Attaquer(versJoueur);
                    break;

                case EtatMonstreT1.Retour:
                    // 8 PV/s réels : CeilToInt(dt*8) valait 1 PV/frame
                    // (~60 PV/s à 60 fps), soin quasi instantané.
                    _accumSoinRetour += Time.deltaTime * 8f;
                    int soinRetour = Mathf.FloorToInt(_accumSoinRetour);
                    if (soinRetour > 0)
                    {
                        _accumSoinRetour -= soinRetour;
                        Pv = Mathf.Min(Definition.PvMax, Pv + soinRetour);
                        RafraichirBarre();
                    }
                    if (distPoste < 0.6f) { Etat = EtatMonstreT1.Patrouille; Arreter(); }
                    else AvancerVers(_poste, courir: true);
                    break;

                case EtatMonstreT1.Fuite: // lapin : jamais d'attaque
                    if (distJoueur > 7f) Etat = EtatMonstreT1.Retour;
                    else AvancerVers(transform.position - versJoueur.normalized * 4f, courir: true);
                    break;
            }
        }

        void Patrouiller()
        {
            if (_pausePatrouille > 0f)
            {
                _pausePatrouille -= Time.deltaTime;
                Arreter();
                return;
            }
            Vector3 vers = _pointPatrouille - transform.position; vers.y = 0f;
            if (vers.magnitude < 0.5f)
            {
                _pausePatrouille = Random.Range(1.2f, 3.2f); // broute / flaire
                var hasard = Random.insideUnitCircle * 3.5f;
                _pointPatrouille = _poste + new Vector3(hasard.x, 0f, hasard.y);
                Arreter();
                return;
            }
            AvancerVers(_pointPatrouille, courir: false);
        }

        void AvancerVers(Vector3 point, bool courir)
        {
            Vector3 dir = point - transform.position; dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) { Arreter(); return; }
            dir.Normalize();
            Anim.FaceTowards(dir);
            transform.rotation = Quaternion.LookRotation(dir);
            if (Definition.Comportement == ComportementMonstreT1.Bondissant && courir)
            {
                // Slime : bonds physiques (impulsion + petit saut), pauses
                // entre les bonds — pas de glissement continu.
                Arreter();
                if (Time.time >= _prochainBond && Moteur.AuSol)
                {
                    _prochainBond = Time.time + 0.85f;
                    Moteur.AppliquerImpulsion(dir * 3.1f + Vector3.up * 2.6f);
                }
                return;
            }
            Anim.Moving = true;
            Moteur.DefinirIntention(dir, courir, false);
        }

        void Attaquer(Vector3 versJoueur)
        {
            Arreter();
            if (versJoueur.sqrMagnitude > 0.001f)
            {
                Anim.FaceTowards(versJoueur);
                transform.rotation = Quaternion.LookRotation(versJoueur.normalized);
            }
            // Gobelin harceleur : après le coup, petit recul puis il revient.
            if (_reculGobelin > 0f)
            {
                _reculGobelin -= Time.deltaTime;
                Moteur.DefinirIntention(-versJoueur.normalized, false, false);
                Anim.Moving = true;
                return;
            }
            if (_delaiCoup > 0f || Anim.Attacking || Definition.Degats <= 0) return;
            // Plafond d'attaquants simultanés : sans jeton, le
            // monstre encercle le joueur à distance de menace
            // (tangente + léger recul) au lieu de frapper en
            // même temps que tout le pack.
            if (!EssayerPrendreJetonAttaque())
            {
                Vector3 radial = -versJoueur.normalized;
                Vector3 tangente = new Vector3(
                    -radial.z, 0f, radial.x)
                    * ((GetInstanceID() & 1) == 0 ? 1f : -1f);
                float ecart = versJoueur.magnitude - 2.0f;
                Vector3 intention = tangente
                    + radial * Mathf.Clamp(ecart, -0.7f, 0.7f);
                Moteur.DefinirIntention(
                    intention.normalized, false, false);
                Anim.Moving = true;
                return;
            }
            _delaiCoup = Definition.DelaiAttaque;
            Anim.PlayAttack(() =>
            {
                LibererJetonAttaque();
                if (!Vivant || _joueur == null) return;
                float d = Vector3.Distance(transform.position, _joueur.transform.position);
                if (d > Definition.PorteeAttaque * 1.5f) return; // esquivé en bougeant
                int montant = Mathf.Max(1, Mathf.RoundToInt(
                    Definition.Degats * Random.Range(0.8f, 1.25f)));
                _joueur.RecevoirDegats(montant);
                if (Definition.Comportement == ComportementMonstreT1.Harceleur)
                    _reculGobelin = 0.55f;
            });
        }

        void Arreter()
        {
            Anim.Moving = Moteur.VitesseHorizontale > 0.35f;
            Moteur.DefinirIntention(Vector3.zero, false, false);
        }

        void SynchroniserAnim()
        {
            Anim.VitesseHorizontale = Moteur.VitesseHorizontale;
            Anim.VitesseVerticale = Moteur.Velocite.y;
            Anim.EnLAir = Moteur.Etat == EtatPersonnage.EnLAir;
            Anim.Nage = Moteur.Etat == EtatPersonnage.Nage
                        || Moteur.Etat == EtatPersonnage.SousLEau;
            Anim.Glisse = Moteur.Glisse;
            Anim.Enfoncement = Moteur.AuSol ? Moteur.Proprietes.enfoncement : 0f;
            Anim.HauteurAuDessusSol = Moteur.HauteurAuDessusSol;
            if (Moteur.VitesseHorizontale > 0.35f) Anim.Moving = true;
        }
    }
}
