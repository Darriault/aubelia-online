// Aubelia - Monstres/boss sculptes 3D, integration progressive (2026-12-16).
// Meme principe que PresentationSculptee (joueur/PNJ) : le
// DirectionalSpriteAnimator reste la source de verite (vitesse reelle,
// Moving, Attacking, nage, enfoncement, flash de degats). Si le prefab
// Resources/AubeliaMonstres/Monstre_<famille> existe ET est valide
// (Animator + controller Vitesse/Attaque/Mort + clips Idle/Marche ou
// Flying/Attaque + SkinnedMeshRenderer), on affiche le modele 3D et on
// masque l'enfant "Sprite" seulement (ombre de contact, nom/barre,
// ancres de combat intacts). Sinon repli sprite integral, raison
// journalisee une fois. Aucun gameplay/quetes/sauvegarde touche ici.
// Branchement (2026-12-16) : Brancher() appele par
// MonstreT1/MonstreT2.Initialiser (familles FamillesBranchees
// seulement), JouerMort() a la mort, Reinitialiser() a la
// reapparition ; boss Mines re-Configure a sa hauteur finale.
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Personnage;

namespace Aubelia.Monstres3D
{
    [DisallowMultipleComponent]
    public sealed class PresentationMonstreSculpte : MonoBehaviour
    {
        [Tooltip("Id famille du manifeste (slime, chauve_souris, ...).")]
        public string IdFamille = "slime";
        [Tooltip("Hauteur monde cible du corps (m), echelle uniforme sur bounds.")]
        public float HauteurCible = 0.85f;
        public bool ActiverSculpte = true;
        [Tooltip("Modeles Quaternius : verifier en Play, 0 ou 180 selon FBX.")]
        public float DecalageYawDegres = 180f;
        [Tooltip("Vitesse de reference du clip de marche (m/s).")]
        public float VitesseReference = 2.6f;
        [Tooltip("Volant : hauteur de vol au-dessus du sol (m), 0 = au sol.")]
        public float HauteurVol = 0f;

        public bool SculpteActif { get; private set; }
        public string RaisonRepli { get; private set; } = "pas encore evalue";
        public Animator AnimatorSculpte { get; private set; }
        public bool MortJouee { get; private set; }

        DirectionalSpriteAnimator _anim;
        GameObject _sprite;
        SpriteRenderer _spriteRendu;
        GameObject _instance;
        Transform _racine;
        float _hauteurBounds;
        float _minYBounds; // bas du corps relatif a la racine (sol)
        Renderer[] _rendus;
        Color[] _couleursOrigine;
        MaterialPropertyBlock _mpb;
        Color _dernierTeint = Color.white;
        bool _attaquait;

        static readonly Dictionary<string, GameObject> _cache =
            new Dictionary<string, GameObject>();
        static readonly HashSet<string> _journalises = new HashSet<string>();

        public static string CheminPrefab(string famille)
            => string.IsNullOrEmpty(famille)
                ? null : "AubeliaMonstres/Monstre_" + famille;

        // Familles dont le prefab est construit par le menu editeur
        // (MonstresSculptesBuilder.Entrees). Hors liste : aucun
        // composant pose, sprite integral, zero risque. Ajouter une
        // famille ici quand son prefab est construit + valide.
        static readonly HashSet<string> FamillesBranchees =
            new HashSet<string>
            {
                "slime", "slime_seve", "slime_poussiere", "slime_cristal",
                "chauve_souris", "veilleur_brume", "gardien_profondeurs",
                // Ultimate Monsters / Animals / Easy Enemy CC0
                // (2026-12-16) : prefab absent = repli sprite integral.
                "gobelin", "gobelin_ramasseur", "lapin_des_pres",
                "geant_broyeur", "loup_berges", "araignee_canopees",
                "araignee_mere", "rat_galeries", "rat", "loutre_vase",
            };

        public static bool FamilleBranchee(string famille)
            => famille != null && FamillesBranchees.Contains(famille);

        /// <summary>
        /// Branchement spawn (MonstreT1/MonstreT2.Initialiser, couvre
        /// T1-T5 : adds, boss Mines/elementaires inclus) : pose le
        /// composant seulement pour une famille branchee, sinon null
        /// et le monstre garde son sprite tel quel. Reutilisation du
        /// meme GameObject : composant existant reconfigure.
        /// </summary>
        public static PresentationMonstreSculpte Brancher(
            GameObject monstre, string famille, float hauteur)
        {
            if (monstre == null || !FamilleBranchee(famille)) return null;
            var presentation =
                monstre.GetComponent<PresentationMonstreSculpte>()
                ?? monstre.AddComponent<PresentationMonstreSculpte>();
            // Volant : corps au-dessus du sol, ombre de contact au sol.
            // A calibrer en Play (envergure vs hauteur, nameplate).
            presentation.HauteurVol =
                famille == "chauve_souris" ? 0.35f : 0f;
            presentation.Configurer(famille, hauteur);
            presentation.Reinitialiser(); // reutilisation apres mort
            return presentation;
        }

        /// <summary>Pose par le spawner/monstre apres AddComponent.
        /// Reconfigurable : changement de famille = ancienne instance
        /// detruite ; changement de hauteur seul (boss Mines 2,6 ->
        /// 3,35 m apres spawn) = re-echelle uniforme, sans recharger.</summary>
        public void Configurer(string famille, float hauteur)
        {
            bool familleChange = _instance != null && famille != IdFamille;
            IdFamille = famille;
            if (hauteur > 0.1f) HauteurCible = hauteur;
            if (familleChange)
            {
                if (_racine != null) Destroy(_racine.gameObject);
                _instance = null; _racine = null;
                _rendus = null; _couleursOrigine = null;
                AnimatorSculpte = null; SculpteActif = false;
                MortJouee = false;
            }
            else if (_instance != null) AppliquerEchelle();
            if (isActiveAndEnabled) Evaluer();
        }

        void AppliquerEchelle()
        {
            if (_racine == null) return;
            if (_hauteurBounds > 0.05f && HauteurCible > 0.1f)
            {
                float k = Mathf.Clamp(
                    HauteurCible / _hauteurBounds, 0.15f, 4f);
                _racine.localScale = Vector3.one * k;
                // Pieds/bas du corps au sol (volant : a HauteurVol
                // pres, via le sink de LateUpdate) quel que soit
                // l'origine du FBX, jamais flottant ni enterre.
                if (_instance != null)
                {
                    var pos = _instance.transform.localPosition;
                    pos.y = -_minYBounds;
                    _instance.transform.localPosition = pos;
                }
            }
        }

        void Awake()
        {
            _anim = GetComponent<DirectionalSpriteAnimator>();
            var sprite = transform.Find("Sprite");
            if (sprite != null)
            {
                _sprite = sprite.gameObject;
                _spriteRendu = sprite.GetComponent<SpriteRenderer>();
            }
        }

        void Start() => Evaluer();
        void OnEnable() =>
            ReglagesAubelia.PersonnagesSculptesChange += SurReglage;
        void OnDisable() =>
            ReglagesAubelia.PersonnagesSculptesChange -= SurReglage;
        void SurReglage(bool actif) => Evaluer();

        public void Evaluer()
        {
            if (!ActiverSculpte) { Replier("desactive sur ce monstre"); return; }
            if (!ReglagesAubelia.PersonnagesSculptes)
            { Replier("desactive dans les Parametres"); return; }
            if (_anim == null)
            { Replier("DirectionalSpriteAnimator absent"); return; }
            string chemin = CheminPrefab(IdFamille);
            if (!_cache.TryGetValue(chemin, out var prefab))
            {
                prefab = Resources.Load<GameObject>(chemin);
                _cache[chemin] = prefab;
            }
            if (prefab == null)
            { Replier("prefab absent : Resources/" + chemin); return; }
            string defaut = ValiderPrefab(prefab);
            if (defaut != null)
            { Replier("prefab invalide (" + chemin + ") : " + defaut); return; }
            if (_instance != null) { Activer(); return; }
            Instancier(prefab);
        }

        /// <summary>Meme controle runtime + editeur. Mort recommande mais
        /// non bloquant (repli = retrecissement sprite existant).</summary>
        public static string ValiderPrefab(GameObject prefab)
        {
            var animator = prefab.GetComponentInChildren<Animator>(true);
            if (animator == null) return "Animator absent";
            var controller = animator.runtimeAnimatorController;
            if (controller == null) return "Animator sans controller";
            // Parametres pilotes par le runtime (si lisibles sur le
            // prefab asset, meme garde que PresentationSculptee).
            if (animator.parameters.Length > 0)
            {
                bool vitesse = false, attaqueP = false, mortP = false;
                foreach (var p in animator.parameters)
                {
                    if (p.name == "Vitesse"
                        && p.type == AnimatorControllerParameterType.Float)
                        vitesse = true;
                    if (p.name == "Attaque"
                        && p.type == AnimatorControllerParameterType.Trigger)
                        attaqueP = true;
                    if (p.name == "Mort"
                        && p.type == AnimatorControllerParameterType.Trigger)
                        mortP = true;
                }
                if (!vitesse) return "parametre Float Vitesse absent";
                if (!attaqueP) return "parametre Trigger Attaque absent";
                if (!mortP) return "parametre Trigger Mort absent";
            }
            bool idle = false, marche = false, attaque = false;
            foreach (var clip in controller.animationClips)
            {
                if (clip == null || clip.name.Contains("__preview__")) continue;
                string n = clip.name;
                if (n.Contains("Idle") || n.Contains("Flying")) idle = true;
                if (n.Contains("Walk") || n.Contains("Running")
                    || n.Contains("Flying") || n.Contains("Jog")) marche = true;
                // Punch (Ultimate Monsters Big) et Bite_Front (Blob)
                // sont les clips d'attaque de ces packs CC0.
                if (n.Contains("Attack") || n.Contains("Punch")
                    || n.Contains("Bite")) attaque = true;
            }
            if (!idle) return "clip Idle/Flying absent";
            if (!marche) return "clip Marche/Running/Flying absent";
            if (!attaque) return "clip Attaque absent";
            foreach (var smr in prefab.GetComponentsInChildren
                         <SkinnedMeshRenderer>(true))
                if (smr.sharedMesh != null) return null;
            return "aucun SkinnedMeshRenderer avec mesh";
        }

        void Instancier(GameObject prefab)
        {
            var racine = new GameObject("RacineMonstreSculpte");
            racine.transform.SetParent(transform, false);
            _racine = racine.transform;
            _instance = Instantiate(prefab, _racine, false);
            _instance.name = prefab.name;
            _instance.transform.localPosition = Vector3.zero;
            _instance.transform.localRotation =
                Quaternion.Euler(0f, DecalageYawDegres, 0f);
            AnimatorSculpte = _instance.GetComponentInChildren<Animator>(true);
            if (AnimatorSculpte != null)
            {
                AnimatorSculpte.applyRootMotion = false; // physique = moteur
                AnimatorSculpte.cullingMode =
                    AnimatorCullingMode.CullUpdateTransforms;
            }
            Bounds bounds = BoundsCorps(_instance);
            // Volant (chauve-souris) : la hauteur cible du manifeste
            // est l'ENVERGURE (0,7 m), pas la hauteur du corps ailes
            // repliees — scaler sur la hauteur donnerait une
            // chauve-souris geante. Au sol : hauteur du corps.
            _hauteurBounds = HauteurVol > 0f
                ? Mathf.Max(bounds.size.x, bounds.size.z)
                : bounds.size.y;
            _minYBounds = bounds.min.y - transform.position.y;
            AppliquerEchelle();
            _rendus = _instance.GetComponentsInChildren<Renderer>(true);
            _couleursOrigine = new Color[_rendus.Length];
            for (int i = 0; i < _rendus.Length; i++)
            {
                _rendus[i].shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.On;
                _rendus[i].receiveShadows = true;
                var mat = _rendus[i].sharedMaterial;
                _couleursOrigine[i] = mat != null
                    && mat.HasProperty("_BaseColor")
                    ? mat.GetColor("_BaseColor") : Color.white;
            }
            _mpb = new MaterialPropertyBlock();
            Activer();
            RaisonRepli = "";
            Debug.Log("[Aubelia] Monstre sculpte actif : " + IdFamille
                      + " (hauteur cible "
                      + HauteurCible.ToString("0.00") + " m).");
        }

        static Bounds BoundsCorps(GameObject go)
        {
            bool premier = true;
            var bounds = new Bounds();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue;
                if (premier) { bounds = r.bounds; premier = false; }
                else bounds.Encapsulate(r.bounds);
            }
            return premier
                ? new Bounds(go.transform.position, Vector3.zero)
                : bounds;
        }

        void Activer()
        {
            if (_racine != null) _racine.gameObject.SetActive(true);
            SculpteActif = true;
            if (_sprite != null) _sprite.SetActive(false);
        }

        void Replier(string raison)
        {
            SculpteActif = false;
            RaisonRepli = raison;
            if (_racine != null) _racine.gameObject.SetActive(false);
            if (_sprite != null) _sprite.SetActive(true);
            if (_journalises.Add(IdFamille + raison))
                Debug.Log("[Aubelia] Repli sprite monstre " + IdFamille
                          + " : " + raison);
        }

        public void JouerAttaque()
        {
            if (SculpteActif && AnimatorSculpte != null && !MortJouee)
                AnimatorSculpte.SetTrigger("Attaque");
        }

        /// <summary>Clip de mort 3D; sans sculpte, le monstre garde son
        /// comportement sprite actuel (aucun changement force).</summary>
        public void JouerMort()
        {
            MortJouee = true;
            if (SculpteActif && AnimatorSculpte != null)
            {
                // Aucun coup en file apres la mort (cadavre qui
                // frappe a la reapparition).
                AnimatorSculpte.ResetTrigger("Attaque");
                AnimatorSculpte.SetTrigger("Mort");
            }
        }

        public void Reinitialiser()
        {
            MortJouee = false;
            if (SculpteActif && AnimatorSculpte != null)
            {
                AnimatorSculpte.ResetTrigger("Mort");
                AnimatorSculpte.ResetTrigger("Attaque");
                AnimatorSculpte.Play("Idle", 0, 0f);
            }
        }

        void LateUpdate()
        {
            if (!SculpteActif || AnimatorSculpte == null || _anim == null)
                return;
            // Vitesse reelle du moteur, jamais forcee a 0 sur
            // Moving faux (meme cause que la marche joueur qui
            // arretait pendant l'attaque, 2026-12-17) : un
            // monstre qui glisse/reculait passait en Idle jambes
            // arretees corps en mouvement.
            float vitesse = MortJouee ? 0f : _anim.VitesseHorizontale;
            float normalisee = VitesseReference > 0.01f
                ? vitesse / VitesseReference : 0f;
            AnimatorSculpte.SetFloat("Vitesse", normalisee, 0.12f,
                                     Time.deltaTime);
            AnimatorSculpte.speed = _anim.Attacking || MortJouee
                || vitesse < 0.35f
                ? 1f : Mathf.Clamp(normalisee, 0.7f, 1.6f);
            // Filet anti-gel boucle (prefabs deja generes sur le
            // PC sans loopTime, meme filet que le joueur) : etat
            // Idle/Marche dont le clip ne boucle pas et norm >= 1
            // = relancer le meme etat a la fraction courante.
            // Inactif des que Construire prefabs a force loopTime.
            var info = AnimatorSculpte.GetCurrentAnimatorStateInfo(0);
            if (info.normalizedTime >= 1f && !MortJouee
                && (info.IsName("Idle") || info.IsName("Marche"))
                && !AnimatorSculpte.IsInTransition(0))
            {
                var clips = AnimatorSculpte
                    .GetCurrentAnimatorClipInfo(0);
                bool boucle = clips.Length > 0
                    && clips[0].clip != null && clips[0].clip.isLooping;
                if (!boucle)
                    AnimatorSculpte.Play(info.shortNameHash, 0,
                        info.normalizedTime
                        - Mathf.Floor(info.normalizedTime));
            }
            if (_anim.Attacking && !_attaquait) JouerAttaque();
            _attaquait = _anim.Attacking;

            // Orientation depuis le Facing sprite (racine monstre libre).
            if (_racine != null)
            {
                Vector3 avant = _anim.Facing switch
                {
                    Facing.Dos => Vector3.forward,
                    Facing.ProfilEst => Vector3.right,
                    Facing.ProfilOuest => Vector3.left,
                    _ => Vector3.back,
                };
                _racine.localRotation = Quaternion.Slerp(
                    _racine.localRotation, Quaternion.LookRotation(avant),
                    1f - Mathf.Exp(-10f * Time.deltaTime));
                float sink = (_anim.Nage ? -0.35f : -_anim.Enfoncement)
                             + HauteurVol;
                var pos = _racine.localPosition;
                pos.y = Mathf.Lerp(pos.y, sink,
                                   1f - Mathf.Exp(-8f * Time.deltaTime));
                _racine.localPosition = pos;
            }

            // Flash de degats reporte du sprite masque sur les materiaux.
            if (_spriteRendu != null && _rendus != null
                && _spriteRendu.color != _dernierTeint)
            {
                _dernierTeint = _spriteRendu.color;
                for (int i = 0; i < _rendus.Length; i++)
                {
                    if (_rendus[i] == null) continue;
                    _rendus[i].GetPropertyBlock(_mpb);
                    _mpb.SetColor("_BaseColor",
                                  _couleursOrigine[i] * _dernierTeint);
                    _rendus[i].SetPropertyBlock(_mpb);
                }
            }
        }
    }
}
