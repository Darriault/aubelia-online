using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.Monstres3D;
using Aubelia.Personnage;
using Aubelia.Physique;
using Aubelia.PortComplet.Gameplay.T1Combat;

namespace Aubelia.PortComplet.Gameplay.T2Combat
{
    public enum EtatMonstreT2
    {
        Patrouille, Poursuite, Telegraphe, Attaque, Retour, Mort
    }

    /// <summary>
    /// Monstre T2 (forêt / Falaises / Crypte) sur le moteur physique
    /// existant. Comportements Godot par famille : loup encercle puis
    /// bondit, dryade crache à distance, loutre/Veilleur chargent en
    /// ligne télégraphiée, araignée pose une toile au sol (root),
    /// chauve-souris pique, rat grignote, slime de cristal éclate de
    /// près. Toute attaque spéciale est télégraphiée au sol (ellipse
    /// plate rouge doux réservé, nom au-dessus de la tête, wind-up
    /// 0,8-1,2 s commun / 1,5-2,5 s boss, jamais &lt; 0,6 s : monster.gd)
    /// et esquivable en sortant de l'ellipse avant l'impact.
    /// Boss de zone (araignée des canopées, Araignée-mère, Veilleur) :
    /// phases à 66 % / 33 % PV publiées sur EvenementsCombatT2,
    /// Araignée-mère invoque 2 petites araignées sous cercles
    /// télégraphiés à chaque seuil, Veilleur pose son anneau de brume
    /// (donut 92-176 px Godot = 5,75-11 m, centre sûr, dégâts 14,
    /// recharge 11 s : monster.gd). Mort : MonstreTue + ButinTombe +
    /// expérience via EvenementsCombatT1/JoueurT1 (compatible T1),
    /// réapparition au poste (13 s, élite 45 s, boss 60-180 s).
    /// Nom/barre en fondu selon distance, contraste doux.
    /// Présentation : sprite directionnel de repli (définition), art
    /// Godot art-adulte à porter — jamais présenté comme final.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(MoteurPhysiquePersonnage))]
    [RequireComponent(typeof(DirectionalSpriteAnimator))]
    [RequireComponent(typeof(AncresCombatT1))]
    public sealed class MonstreT2 : MonoBehaviour
    {
        // PERF 2026-12-16 : registre des monstres actifs (remplace les
        // FindObjectsByType des zones de sort T2/T3, déjà branchées, et
        // du ciblage ExtensionJoueurT2/T3 à adopter ; sémantique =
        // actifs seulement, Vivant reste le filtre des appelants).
        // Itérer sur une copie tampon si l'itération peut faire
        // apparaître/disparaître un monstre (adds de boss).
        static readonly List<MonstreT2> _actifs = new List<MonstreT2>();
        public static IReadOnlyList<MonstreT2> Actifs => _actifs;

        void OnEnable()
        {
            if (!_actifs.Contains(this)) _actifs.Add(this);
        }

        void OnDisable() => _actifs.Remove(this);

        public DefinitionMonstreT2 Definition { get; private set; }
        public int Pv { get; private set; }
        public bool Vivant => Pv > 0;
        public EtatMonstreT2 Etat { get; private set; } = EtatMonstreT2.Patrouille;
        public int PhaseBoss { get; private set; } = 1;
        public RegistreStatutsT2 Statuts { get; } = new RegistreStatutsT2();
        public MoteurPhysiquePersonnage Moteur { get; private set; }
        public DirectionalSpriteAnimator Anim { get; private set; }
        public AncresCombatT1 Ancres { get; private set; }
        public bool EstAddBoss; // invoqué par un boss : pas de réapparition

        JoueurT1 _joueur;
        PresentateurVfxT2 _vfx;
        PresentationMonstreSculpte _sculpte; // null = repli sprite
        Vector3 _poste, _pointPatrouille;
        float _pausePatrouille, _delaiSpeciale, _finProvocation;
        float _memoireAggro, _sensEncercle = 1f;
        bool _initialise, _seuil66Fait, _seuil33Fait;
        float _anneauCooldown, _anneauWindup;
        float _accumSoinRetour; // soin de retour fractionnaire (PV/s réels)
        GameObject _telegraphe, _surTete;
        TextMesh _nom;
        MeshRenderer _barreVie;
        Material _matFond, _matVie;
        Material _matFondNom, _matContourNom;
        Color _couleurNom = Creme;
        float _alphaOcclusion = 1f, _cibleOcclusion = 1f;
        float _prochainTestOcclusion, _echelleSurTete = 1f;

        static readonly Color Creme = new Color(1f, 0.96f, 0.88f);
        static readonly Color Dore = new Color(1f, 0.82f, 0.42f);

        public void Initialiser(DefinitionMonstreT2 definition, JoueurT1 joueur,
            PresentateurVfxT2 vfx = null)
        {
            Definition = definition;
            _joueur = joueur;
            _vfx = vfx ?? FindFirstObjectByType<PresentateurVfxT2>();
            Pv = definition.PvMax;
            _poste = transform.position;
            _pointPatrouille = _poste;
            // Art P0 suite : sprite art-adulte importé (idle/marche/
            // attaque 4 directions) ; repli seulement s'il est absent.
            string dossierArt = definition.DossierSpriteEffectif;
            float corpsPx = definition.HauteurCorpsPxEffectif;
            if (Resources.Load<Sprite>("AubeliaPerso/" + dossierArt
                    + "/idle_face") == null)
            { Debug.LogWarning("[T2] Sprite absent, repli " +
                  definition.DossierSpriteRepli + " pour " +
                  definition.NomAffiche + " (dossier attendu : " +
                  dossierArt + ") - verifier le transfert Resources.");
              dossierArt = definition.DossierSpriteRepli;
              corpsPx = definition.HauteurCorpsPx; }
            Anim.Init(dossierArt, definition.Hauteur, corpsPx);
            Moteur.vitesseMarche = definition.VitesseMarche;
            Moteur.vitesseCourse = definition.VitessePoursuite;
            Moteur.Endurance.Illimitee = true; // poursuite sans épuisement
            Moteur.ConfigurerHauteur(Mathf.Max(0.5f, definition.Hauteur));
            Ancres.Configurer(definition.Hauteur, definition.Element);
            Ancres.Vivant = true;
            _sensEncercle = Random.value < 0.5f ? -1f : 1f;
            _anneauCooldown = 5f; // monster.gd : premier anneau après 5 s
            ConstruireSurTete();
            // Monstre sculpté 3D si famille branchée (slimes variantes,
            // chauve-souris, veilleur, gardien) et prefab valide ;
            // sinon null, sprite intégral. Famille = dossier art
            // effectif (indépendant du repli sprite ci-dessus).
            // Nom/barre/ombre/ancres/télégraphes intacts.
            _sculpte = PresentationMonstreSculpte.Brancher(
                gameObject, definition.DossierSpriteEffectif,
                definition.Hauteur);
            _initialise = true;
        }

        void Awake()
        {
            Moteur = GetComponent<MoteurPhysiquePersonnage>();
            Anim = GetComponent<DirectionalSpriteAnimator>();
            Ancres = GetComponent<AncresCombatT1>();
            Ancres.SurDegats = (montant, element, critique) =>
                RecevoirDegatsT2(montant, element, critique);
            Ancres.SurSoin = montant =>
            {
                Pv = Mathf.Min(Definition.PvMax, Pv + montant);
                RafraichirBarre();
            };
            var effets = GetComponent<EffetsElementaires>()
                         ?? gameObject.AddComponent<EffetsElementaires>();
            effets.Degats += (montant, source) =>
                RecevoirDegatsT2(montant, source, false);
        }

        // --- Nom + barre, fondu par distance (proche ou ciblé) ---
        void ConstruireSurTete()
        {
            if (_surTete) Destroy(_surTete);
            _surTete = new GameObject("SurTeteT2");
            _surTete.transform.SetParent(transform, false);
            _surTete.transform.localPosition =
                new Vector3(0f, Definition.Hauteur + 0.34f, 0f);
            _surTete.AddComponent<BillboardYaw>();
            var nomGo = new GameObject("Nom");
            nomGo.transform.SetParent(_surTete.transform, false);
            nomGo.transform.localPosition = new Vector3(0f, 0.17f, 0f);
            _nom = nomGo.AddComponent<TextMesh>();
            _nom.text = Definition.NomAffiche + "  niv. " + Definition.Niveau
                        + (Definition.Boss ? "  ◆" : Definition.Elite ? "  ★" : "");
            _nom.fontSize = 40; _nom.characterSize = 0.038f;
            _nom.anchor = TextAnchor.MiddleCenter;
            _nom.fontStyle = FontStyle.Bold;
            _couleurNom = Definition.Boss || Definition.Elite ? Dore : Creme;
            _nom.color = _couleurNom;
            nomGo.GetComponent<MeshRenderer>().sortingOrder = 12;
            // Fond charbon chaud + contour brun (patron PNJ/T1).
            // Nom long : texte reduit dans sa plaque (clamp seul
            // avant = debordement, Dave 2026-12-17).
            float largeurBrute = _nom.text.Length * 0.085f + 0.3f;
            if (largeurBrute > 3.4f)
                _nom.characterSize *= 3.4f / largeurBrute;
            float largeurNom = Mathf.Clamp(largeurBrute, 1.0f, 3.4f);
            Barre(new Color(0.45f, 0.33f, 0.18f, 0.55f),
                largeurNom + 0.06f, 0.035f, out _matContourNom,
                0.17f, 0.46f, 10);
            Barre(new Color(0.16f, 0.12f, 0.09f, 0.78f),
                largeurNom, 0.02f, out _matFondNom, 0.17f, 0.40f, 11);
            _prochainTestOcclusion =
                Time.time + (GetInstanceID() & 7) * 0.015f;
            Barre(new Color(0.16f, 0.12f, 0.09f, 0.85f), 0.92f, 0f, out _matFond);
            _barreVie = Barre(new Color(0.62f, 0.85f, 0.42f, 0.95f), 0.88f,
                -0.01f, out _matVie);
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

        void RafraichirBarre()
        {
            if (!_barreVie || Definition == null) return;
            float r = Mathf.Clamp01((float)Pv / Definition.PvMax);
            _barreVie.transform.localScale = new Vector3(0.88f * r, 0.09f, 1f);
            _barreVie.transform.localPosition =
                new Vector3(-0.44f * (1f - r), 0f, -0.01f);
            _matVie.color = new Color(
                Mathf.Lerp(0.92f, 0.62f, r), Mathf.Lerp(0.45f, 0.85f, r),
                0.42f, 0.95f);
        }

        void FonduSurTete(float distanceJoueur)
        {
            float alpha = Mathf.Clamp01((14f - distanceJoueur) / 4f);
            bool bossEngage = Definition.Boss
                && Etat != EtatMonstreT2.Patrouille;
            if (bossEngage) alpha = 1f;
            // Occlusion + echelle contenue (VisibiliteNomMonde) ;
            // boss engage : occlusion adoucie 0,35 (suivi de cible).
            var cam = Camera.main;
            if (cam != null && alpha > 0.02f)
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
                        ? (bossEngage ? 0.35f : 0f) : 1f;
                }
            }
            _alphaOcclusion = Mathf.MoveTowards(_alphaOcclusion,
                _cibleOcclusion, Time.deltaTime * 6f);
            alpha *= _alphaOcclusion;
            _surTete.SetActive(Vivant && alpha > 0.02f);
            if (!_surTete.activeSelf) return;
            var c = _couleurNom; c.a = alpha; _nom.color = c;
            var f = _matFond.color; f.a = 0.85f * alpha; _matFond.color = f;
            var v = _matVie.color; v.a = 0.95f * alpha; _matVie.color = v;
            if (_matFondNom != null)
            { var n = _matFondNom.color; n.a = 0.78f * alpha; _matFondNom.color = n; }
            if (_matContourNom != null)
            { var n = _matContourNom.color; n.a = 0.55f * alpha; _matContourNom.color = n; }
        }

        // --- Dégâts / statuts / phases / mort ---
        /// <summary>
        /// Dégâts déjà multipliés par l'élément par l'appelant ; la Marque
        /// (+dégâts reçus) s'applique ici, source unique.
        /// </summary>
        public void RecevoirDegatsT2(int montant, string element, bool critique)
        {
            if (!_initialise || !Vivant || montant <= 0) return;
            montant = Mathf.Max(1, Mathf.RoundToInt(
                montant * (1f + Statuts.BonusDegatsRecus)));
            Statuts.SurCoupRecu(); // réveille
            Pv = Mathf.Max(0, Pv - montant);
            RafraichirBarre();
            StartCoroutine(FlashTouche());
            if (!Vivant) { Mourir(); return; }
            _memoireAggro = Time.time + 5f; // mémoire d'aggro Godot
            if (Etat == EtatMonstreT2.Patrouille || Etat == EtatMonstreT2.Retour)
                Etat = EtatMonstreT2.Poursuite;
            VerifierPhasesBoss();
        }

        void VerifierPhasesBoss()
        {
            if (!Definition.Boss) return;
            float fraction = (float)Pv / Definition.PvMax;
            if (!_seuil66Fait && fraction <= 0.66f)
            {
                _seuil66Fait = true;
                ChangerPhase(2, fraction);
            }
            if (!_seuil33Fait && fraction <= 0.33f)
            {
                _seuil33Fait = true;
                ChangerPhase(3, fraction);
            }
        }

        void ChangerPhase(int phase, float fraction)
        {
            PhaseBoss = phase;
            EvenementsCombatT2.PublierPhaseBoss(new PhaseBossT2
            {
                MonstreId = Definition.IdEffectif,
                NomAffiche = Definition.NomAffiche,
                ZoneId = Definition.ZoneId,
                Phase = phase, FractionPv = fraction,
                Position = transform.position,
            });
            if (_vfx) _vfx.TexteEtat(Ancres,
                Definition.NomAffiche + " — phase " + phase + " !");
            AubeliaAudio.PlayAt("cbt_mort", transform.position, 0.5f);
            // Araignée-mère : 2 petites araignées sous cercles télégraphiés.
            if (Definition.IdEffectif == "araignee_mere")
                StartCoroutine(InvoquerAdds());
            // Veilleur : l'anneau revient plus vite à chaque phase.
            if (Definition.IdEffectif == "veilleur")
                _anneauCooldown = Mathf.Min(_anneauCooldown, 4f);
        }

        IEnumerator InvoquerAdds()
        {
            for (int i = 0; i < 2; i++)
            {
                float angle = i * Mathf.PI + Random.Range(-0.5f, 0.5f);
                Vector3 pos = transform.position
                    + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 3.2f;
                GameObject cercle = _vfx
                    ? _vfx.TelegrapheEnnemiSol(pos, 1.1f) : null;
                yield return new WaitForSeconds(1.5f); // télégraphe lisible
                if (cercle) Destroy(cercle);
                if (!Vivant) yield break;
                var go = new GameObject("Add_PetiteAraignee");
                go.transform.position = pos + Vector3.up * 0.1f;
                go.AddComponent<DirectionalSpriteAnimator>();
                var add = go.AddComponent<MonstreT2>();
                add.EstAddBoss = true;
                add.Initialiser(CatalogueMonstresT2.PetiteAraignee, _joueur, _vfx);
                add.ForcerCible(_joueur, 30f);
            }
        }

        public void ForcerCible(JoueurT1 joueur, float duree)
        {
            if (!Vivant) return;
            _joueur = joueur;
            _finProvocation = Time.time + duree;
            _memoireAggro = Time.time + duree;
            Etat = EtatMonstreT2.Poursuite;
        }

        IEnumerator FlashTouche()
        {
            Anim.Flash(new Color(1f, 0.62f, 0.52f));
            yield return new WaitForSeconds(0.12f);
            Anim.ResetTint();
        }

        void Mourir()
        {
            Etat = EtatMonstreT2.Mort;
            if (_sculpte) _sculpte.JouerMort();
            Ancres.Vivant = false;
            Anim.Moving = false;
            Moteur.DefinirIntention(Vector3.zero, false, false);
            if (_telegraphe) Destroy(_telegraphe);
            AubeliaAudio.PlayAt("cbt_mort", transform.position, 0.7f);
            // Compatible T1 : mêmes événements que les Abords.
            EvenementsCombatT1.PublierMonstreTue(new MortMonstreT1
            {
                MonstreId = Definition.IdEffectif,
                NomAffiche = Definition.NomAffiche,
                Niveau = Definition.Niveau,
                ZoneId = Definition.ZoneId,
                Position = transform.position,
                TueurId = "joueur",
            });
            EvenementsCombatT1.PublierButin(Definition.TirerButin(transform.position));
            if (_joueur)
                _joueur.GagnerExperience(Definition.Experience,
                    "monstre:" + Definition.IdEffectif);
            if (Definition.Boss)
                EvenementsCombatT2.PublierBossVaincu(new BossVaincuT2
                {
                    MonstreId = Definition.IdEffectif,
                    NomAffiche = Definition.NomAffiche,
                    ZoneId = Definition.ZoneId,
                    Position = transform.position,
                });
            if (EstAddBoss || Definition.DelaiReapparition <= 0f)
            {
                Destroy(gameObject, 0.6f);
                return;
            }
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
                {
                    transform.localScale = Vector3.one * Mathf.Max(0f, s);
                    yield return null;
                }
            _surTete.SetActive(false);
            yield return new WaitForSeconds(Definition.DelaiReapparition);
            Moteur.Teleporter(_poste);
            transform.localScale = Vector3.one;
            if (_sculpte) _sculpte.Reinitialiser();
            Pv = Definition.PvMax;
            PhaseBoss = 1;
            _seuil66Fait = _seuil33Fait = false;
            Statuts.ToutRetirer();
            Ancres.Vivant = true;
            Etat = EtatMonstreT2.Patrouille;
            RafraichirBarre();
        }

        // --- IA ---
        void Update()
        {
            if (!_initialise || !Vivant || _joueur == null) return;
            _delaiSpeciale -= Time.deltaTime;

            // Brûlure (statut) : dégâts agrégés par l'affichage de l'extension.
            int brulure = Statuts.TickBrulure(Time.deltaTime);
            if (brulure > 0) RecevoirDegatsT2(brulure, "feu", false);
            if (!Vivant) return;

            Vector3 versJoueur = _joueur.transform.position - transform.position;
            versJoueur.y = 0f;
            float distJoueur = versJoueur.magnitude;
            float distPoste = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(_poste.x, 0f, _poste.z));
            FonduSurTete(distJoueur);
            SynchroniserAnim();

            if (!Statuts.PeutAgir) { Arreter(); return; } // sommeil

            bool provoque = Time.time < _finProvocation;
            bool voitJoueur = (!ZoneSortT2.JoueurDansBrume(_joueur.transform.position)
                               && !ExtensionJoueurT2.JoueurCamoufle) || provoque;
            switch (Etat)
            {
                case EtatMonstreT2.Patrouille:
                    if (voitJoueur && distJoueur < Definition.RayonAggro)
                    {
                        Etat = EtatMonstreT2.Poursuite;
                        _memoireAggro = Time.time + 5f;
                    }
                    else Patrouiller();
                    break;

                case EtatMonstreT2.Poursuite:
                    if (!provoque && distPoste > Definition.RayonLaisse)
                        Etat = EtatMonstreT2.Retour;
                    else if (!voitJoueur && Time.time > _memoireAggro && !provoque)
                        Etat = EtatMonstreT2.Retour; // brume : perdu de vue
                    else
                    {
                        if (voitJoueur) _memoireAggro = Time.time + 5f;
                        Poursuivre(versJoueur, distJoueur);
                    }
                    break;

                case EtatMonstreT2.Retour:
                    // 10 PV/s réels : CeilToInt(dt*10) valait 1 PV/frame
                    // (~60 PV/s à 60 fps), soin quasi instantané.
                    _accumSoinRetour += Time.deltaTime * 10f;
                    int soinRetour = Mathf.FloorToInt(_accumSoinRetour);
                    if (soinRetour > 0)
                    {
                        _accumSoinRetour -= soinRetour;
                        Pv = Mathf.Min(Definition.PvMax, Pv + soinRetour);
                        RafraichirBarre();
                    }
                    if (distPoste < 0.6f)
                    {
                        Etat = EtatMonstreT2.Patrouille;
                        PhaseBoss = 1;
                        _seuil66Fait = _seuil33Fait = false;
                        Arreter();
                    }
                    else AvancerVers(_poste, courir: true);
                    break;
                // Telegraphe/Attaque : pilotés par coroutines.
            }

            if (Definition.IdEffectif == "veilleur"
                && Etat == EtatMonstreT2.Poursuite)
                TickAnneauVeilleur(distJoueur);
        }

        void Poursuivre(Vector3 versJoueur, float distJoueur)
        {
            float facteur = Statuts.FacteurVitesse;
            if (facteur <= 0f) { Arreter(); return; } // enraciné

            bool specialePrete = _delaiSpeciale <= 0f && Statuts.PeutAttaqueSpeciale;
            switch (Definition.Comportement)
            {
                case ComportementMonstreT2.Encercle:
                    if (specialePrete && distJoueur <= Definition.PorteeAttaque
                        && distJoueur > 1.6f)
                    { StartCoroutine(BondTelegraphie(versJoueur)); return; }
                    if (distJoueur > 2.6f) AvancerVers(_joueur.transform.position, true);
                    else
                    {
                        // Tourne autour du joueur avant de bondir.
                        Vector3 tangente = new Vector3(-versJoueur.z, 0f, versJoueur.x)
                                           .normalized * _sensEncercle;
                        AvancerVers(transform.position + tangente * 2f, false);
                        if (distJoueur <= 1.6f) FrapperContact(versJoueur);
                    }
                    break;

                case ComportementMonstreT2.Crache:
                    if (specialePrete && distJoueur <= Definition.PorteeAttaque)
                    { StartCoroutine(CrachatTelegraphie(versJoueur)); return; }
                    if (distJoueur < 4.5f)
                        AvancerVers(transform.position - versJoueur.normalized * 3f, true);
                    else if (distJoueur > 7.5f)
                        AvancerVers(_joueur.transform.position, true);
                    else ArreterFaceA(versJoueur);
                    break;

                case ComportementMonstreT2.Charge:
                    if (specialePrete && distJoueur <= Definition.PorteeAttaque
                        && distJoueur > 2.2f)
                    { StartCoroutine(ChargeTelegraphiee(versJoueur)); return; }
                    if (distJoueur <= 1.8f) FrapperContact(versJoueur);
                    else AvancerVers(_joueur.transform.position, true);
                    break;

                case ComportementMonstreT2.Toile:
                    if (specialePrete && distJoueur <= Definition.PorteeAttaque)
                    { StartCoroutine(ToileTelegraphiee()); return; }
                    if (distJoueur <= 1.9f) FrapperContact(versJoueur);
                    else AvancerVers(_joueur.transform.position, true);
                    break;

                case ComportementMonstreT2.Plongeon:
                    if (specialePrete && distJoueur <= Definition.PorteeAttaque
                        && distJoueur > 1.8f)
                    { StartCoroutine(PlongeonTelegraphie(versJoueur)); return; }
                    if (distJoueur <= 1.5f) FrapperContact(versJoueur);
                    else AvancerVers(_joueur.transform.position, true);
                    break;

                case ComportementMonstreT2.Eclat:
                    if (specialePrete && distJoueur <= Definition.PorteeAttaque)
                    { StartCoroutine(EclatTelegraphie()); return; }
                    if (distJoueur <= 1.5f) FrapperContact(versJoueur);
                    else AvancerVers(_joueur.transform.position, true);
                    break;

                default: // Grignote, Errance : contact
                    if (distJoueur <= Definition.PorteeAttaque)
                        FrapperContact(versJoueur);
                    else AvancerVers(_joueur.transform.position, true);
                    break;
            }
        }

        // Wind-up Godot : commun 0,8-1,2 s, boss 1,5-2,5 s, jamais < 0,6 s ;
        // phases boss : un peu plus rapide mais toujours lisible.
        float Windup(float baseSecondes)
        {
            float d = baseSecondes;
            if (Definition.Boss) d = Mathf.Max(d, 1.5f);
            if (PhaseBoss == 2) d *= 0.9f;
            if (PhaseBoss == 3) d *= 0.8f;
            return Mathf.Max(0.6f, d);
        }

        int DegatsCoup(float mult = 1f)
        {
            float phase = PhaseBoss == 3 ? 1.15f : 1f;
            return Mathf.Max(1, Mathf.RoundToInt(
                Definition.Degats * mult * phase * Random.Range(0.8f, 1.25f)));
        }

        void FrapperContact(Vector3 versJoueur)
        {
            ArreterFaceA(versJoueur);
            if (_delaiSpeciale > 0f || Anim.Attacking) return;
            _delaiSpeciale = Definition.Comportement == ComportementMonstreT2.Grignote
                ? Definition.DelaiAttaque : 1.6f;
            Anim.PlayAttack(() =>
            {
                if (!Vivant || _joueur == null) return;
                float d = Vector3.Distance(transform.position,
                    _joueur.transform.position);
                if (d > Definition.PorteeAttaque * 1.6f) return; // esquivé
                _joueur.RecevoirDegats(DegatsCoup());
            });
        }

        IEnumerator BondTelegraphie(Vector3 versJoueur)
        {
            Etat = EtatMonstreT2.Telegraphe;
            _delaiSpeciale = Definition.DelaiAttaque;
            Vector3 cible = _joueur.transform.position;
            if (_vfx)
            {
                _telegraphe = _vfx.TelegrapheEnnemiSol(cible, 1.5f);
                _vfx.NomAttaqueEnnemie(Ancres, "Bond !", Windup(0.9f));
            }
            ArreterFaceA(versJoueur);
            yield return new WaitForSeconds(Windup(0.9f));
            if (_telegraphe) Destroy(_telegraphe);
            if (!Vivant) yield break;
            Etat = EtatMonstreT2.Attaque;
            Vector3 dir = cible - transform.position; dir.y = 0f;
            Moteur.AppliquerImpulsion(dir.normalized * 6.5f + Vector3.up * 3.2f);
            Anim.PlayAttack(null);
            yield return new WaitForSeconds(0.45f);
            if (Vivant && Vector3.Distance(transform.position,
                    _joueur.transform.position) <= 1.7f)
                _joueur.RecevoirDegats(DegatsCoup(1.2f));
            Etat = EtatMonstreT2.Poursuite;
        }

        IEnumerator CrachatTelegraphie(Vector3 versJoueur)
        {
            Etat = EtatMonstreT2.Telegraphe;
            _delaiSpeciale = Definition.DelaiAttaque;
            if (_vfx) _vfx.NomAttaqueEnnemie(Ancres, "Crachat de sève", Windup(0.9f));
            ArreterFaceA(versJoueur);
            yield return new WaitForSeconds(Windup(0.9f));
            if (!Vivant) yield break;
            Etat = EtatMonstreT2.Attaque;
            Anim.PlayAttack(null);
            // Projectile parti de la bouche (ancre arme), impact sur le joueur.
            if (_vfx)
            {
                var sortFactice = new SortDef { slug = "crachat_dryade" };
                _vfx.Projectile(Ancres, _joueur.Ancres, sortFactice, () =>
                {
                    if (Vivant && _joueur != null)
                        _joueur.RecevoirDegats(DegatsCoup());
                });
            }
            else _joueur.RecevoirDegats(DegatsCoup());
            yield return new WaitForSeconds(0.3f);
            Etat = EtatMonstreT2.Poursuite;
        }

        IEnumerator ChargeTelegraphiee(Vector3 versJoueur)
        {
            Etat = EtatMonstreT2.Telegraphe;
            _delaiSpeciale = Definition.DelaiAttaque;
            Vector3 dir = versJoueur.normalized;
            Vector3 bout = transform.position + dir * Definition.PorteeAttaque;
            if (_vfx)
            {
                // Couloir plat allongé dans l'axe réel de la charge + nom
                // du boss concerné : on lit la ligne dangereuse, on sort.
                _telegraphe = _vfx.TelegrapheEnnemiSol(
                    transform.position + dir * (Definition.PorteeAttaque * 0.5f),
                    Definition.PorteeAttaque * 0.5f);
                _telegraphe.transform.rotation = Quaternion.Euler(0f,
                    Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, 0f);
                _telegraphe.transform.localScale = new Vector3(0.34f, 1f, 1f);
                _vfx.NomAttaqueEnnemie(Ancres,
                    Definition.Boss
                        ? "Charge — " + Definition.NomAffiche + " !"
                        : "Charge !",
                    Windup(1.1f));
            }
            ArreterFaceA(versJoueur);
            yield return new WaitForSeconds(Windup(1.1f));
            if (_telegraphe) Destroy(_telegraphe);
            if (!Vivant) yield break;
            Etat = EtatMonstreT2.Attaque;
            Anim.PlayAttack(null);
            Moteur.AppliquerImpulsion(dir * 9.5f);
            bool touche = false;
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                if (!touche && Vector3.Distance(transform.position,
                        _joueur.transform.position) <= 1.6f)
                {
                    touche = true;
                    _joueur.RecevoirDegats(DegatsCoup(1.4f));
                    _joueur.Moteur.AppliquerImpulsion(dir * 4f + Vector3.up * 1.5f);
                }
                yield return null;
            }
            Etat = EtatMonstreT2.Poursuite;
        }

        IEnumerator ToileTelegraphiee()
        {
            Etat = EtatMonstreT2.Telegraphe;
            _delaiSpeciale = Definition.DelaiAttaque;
            Vector3 cible = _joueur.transform.position;
            if (_vfx)
            {
                _telegraphe = _vfx.TelegrapheEnnemiSol(cible, 2.4f);
                _vfx.NomAttaqueEnnemie(Ancres, "Toile de brume !", Windup(1.2f));
            }
            ArreterFaceA(cible - transform.position);
            yield return new WaitForSeconds(Windup(1.2f));
            if (_telegraphe) Destroy(_telegraphe);
            if (!Vivant) yield break;
            Etat = EtatMonstreT2.Attaque;
            Anim.PlayAttack(null);
            // Toile au sol : root si le joueur est resté dans l'ellipse.
            if (_vfx) _vfx.EllipseSolRayon(cible, 2.4f, true, 3f,
                new Color(0.85f, 0.82f, 0.95f, 0.55f));
            Vector3 d = _joueur.transform.position - cible; d.y = 0f;
            if (d.magnitude <= 2.4f)
            {
                var ext = _joueur.GetComponent<ExtensionJoueurT2>();
                if (ext) ext.Statuts.Appliquer(StatutT2.Enracinement, 2f, 1f);
                _joueur.RecevoirDegats(DegatsCoup(0.7f));
            }
            yield return new WaitForSeconds(0.3f);
            Etat = EtatMonstreT2.Poursuite;
        }

        IEnumerator PlongeonTelegraphie(Vector3 versJoueur)
        {
            Etat = EtatMonstreT2.Telegraphe;
            _delaiSpeciale = Definition.DelaiAttaque;
            Vector3 cible = _joueur.transform.position;
            if (_vfx)
            {
                _telegraphe = _vfx.TelegrapheEnnemiSol(cible, 1.4f);
                _vfx.NomAttaqueEnnemie(Ancres, "Piqué !", Windup(0.8f));
            }
            ArreterFaceA(versJoueur);
            yield return new WaitForSeconds(Windup(0.8f));
            if (_telegraphe) Destroy(_telegraphe);
            if (!Vivant) yield break;
            Etat = EtatMonstreT2.Attaque;
            Vector3 dir = cible - transform.position; dir.y = 0f;
            Moteur.AppliquerImpulsion(dir.normalized * 7.5f + Vector3.up * 2.4f);
            Anim.PlayAttack(null);
            yield return new WaitForSeconds(0.4f);
            if (Vivant && Vector3.Distance(transform.position,
                    _joueur.transform.position) <= 1.6f)
                _joueur.RecevoirDegats(DegatsCoup(1.1f));
            Etat = EtatMonstreT2.Poursuite;
        }

        IEnumerator EclatTelegraphie()
        {
            Etat = EtatMonstreT2.Telegraphe;
            _delaiSpeciale = Definition.DelaiAttaque;
            if (_vfx)
            {
                _telegraphe = _vfx.TelegrapheEnnemiSol(transform.position, 2.8f);
                _telegraphe.transform.SetParent(transform, true);
                _vfx.NomAttaqueEnnemie(Ancres, "Éclat de cristal !", Windup(1.0f));
            }
            Arreter();
            yield return new WaitForSeconds(Windup(1.0f));
            if (_telegraphe) Destroy(_telegraphe);
            if (!Vivant) yield break;
            Etat = EtatMonstreT2.Attaque;
            Anim.PlayAttack(null);
            if (Vector3.Distance(transform.position,
                    _joueur.transform.position) <= 2.8f)
            {
                _joueur.RecevoirDegats(DegatsCoup(1.5f));
                Vector3 dir = _joueur.transform.position - transform.position;
                dir.y = 0f;
                _joueur.Moteur.AppliquerImpulsion(
                    dir.normalized * 4.5f + Vector3.up * 1.8f);
            }
            yield return new WaitForSeconds(0.3f);
            Etat = EtatMonstreT2.Poursuite;
        }

        // Anneau de brume du Veilleur (monster.gd) : donut dangereux
        // 5,75-11 m, centre sûr près de lui, wind-up 2 s, dégâts 14,
        // recharge 11 s (plus courte en phases 2/3).
        void TickAnneauVeilleur(float distJoueur)
        {
            if (_anneauWindup > 0f)
            {
                _anneauWindup -= Time.deltaTime;
                if (_anneauWindup <= 0f)
                {
                    if (_telegraphe) Destroy(_telegraphe);
                    if (distJoueur >= 5.75f && distJoueur <= 11f)
                        _joueur.RecevoirDegats(14);
                }
                return;
            }
            _anneauCooldown -= Time.deltaTime;
            if (_anneauCooldown > 0f || distJoueur > 12f) return;
            _anneauCooldown = PhaseBoss == 1 ? 11f : PhaseBoss == 2 ? 9f : 7.5f;
            _anneauWindup = 2f;
            if (_vfx)
            {
                _telegraphe = _vfx.AnneauDonutEnnemi(transform.position, 5.75f, 11f);
                _telegraphe.transform.SetParent(transform, true);
                _vfx.NomAttaqueEnnemie(Ancres, "Anneau de brume !", 2f);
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
                _pausePatrouille = Random.Range(1.2f, 3.2f);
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
            Anim.Moving = true;
            // Ralentissement/root : intention réduite, moteur inchangé.
            Moteur.DefinirIntention(dir * Statuts.FacteurVitesse, courir, false);
        }

        void ArreterFaceA(Vector3 vers)
        {
            vers.y = 0f;
            if (vers.sqrMagnitude > 0.001f)
            {
                Anim.FaceTowards(vers);
                transform.rotation = Quaternion.LookRotation(vers.normalized);
            }
            Arreter();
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
