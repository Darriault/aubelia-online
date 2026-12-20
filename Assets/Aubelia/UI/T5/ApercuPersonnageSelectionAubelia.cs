// Aperçu 3D réel du personnage (sélection + création, 2026-12-17).
// Dave : le menu personnage doit afficher LE personnage du joueur
// (modèle sculpté, tenue de classe/évolution, sexe, cheveux), pas
// une image statique de chevalier. Ce composant instancie le même
// prefab Resources/AubeliaSculpte que le jeu (Classe_<sexe>_<classe>,
// repli JoueurSculpte/JoueuseSculptee), en idle, dans un rig isolé
// loin de la scène, rendu en RenderTexture transparente posée sur
// le fond peint. Aucun design par code : modèle, tenue et art sont
// les assets existants ; le code ne fait que cadrer, éclairer et
// intégrer. Aucun gameplay, aucune sauvegarde lue/écrite ici.
using Aubelia.Personnage3D.Sculpte;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Aubelia.UI.T5
{
    public sealed class ApercuPersonnageSelectionAubelia
        : MonoBehaviour, IDragHandler, IPointerDownHandler
    {
        const int CoucheApercu = 31;
        // Sélection et création ont chacune leur rig : origines
        // séparées pour que les caméras ne voient jamais l'autre
        // modèle (même couche isolée).
        static int _compteurRigs;

        RawImage _image;
        Text _nom, _detail, _vide;
        GameObject _rig, _modele;
        Camera _camera;
        RenderTexture _texture;
        float _yawCible = -14f, _yaw = -14f;
        bool _visible;
        string _cleAffichee = "";

        /// <summary>Construit l'aperçu dans un parent UI (ancres et
        /// offsets en px canvas 1920x1080). Plaque nom/classe en bas,
        /// glisser horizontalement = tourner le personnage.</summary>
        public void Construire(Transform parent, Vector2 aMin,
                               Vector2 aMax, Vector2 oMin, Vector2 oMax,
                               float demiLargeurPlaque = 300f)
        {
            var rt = UiFactory.Rect(parent, "ApercuPersonnageReel",
                                    aMin, aMax, oMin, oMax);
            // Ombre de contact peinte sous les bottes : le cadre
            // ornemental existant, très atténué, sert de socle doux
            // (jamais un tas noir, jamais une primitive dessinée).
            var socle = HabillageMenuAubelia.ImagePeinte(rt,
                "SocleApercu", "cadre-fenetre-aubelia",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-demiLargeurPlaque * 0.84f, 100f),
                new Vector2(demiLargeurPlaque * 0.84f, 172f),
                new Color(0.55f, 0.42f, 0.26f, 0.28f));
            if (socle != null) socle.preserveAspect = false;

            // Rect au ratio de la RenderTexture (640x1024) :
            // jamais de personnage étiré.
            var imgRt = UiFactory.Rect(rt, "RenduPersonnage",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 1f),
                new Vector2(-220f, 96f), new Vector2(220f, 0f));
            _image = imgRt.gameObject.AddComponent<RawImage>();
            _image.raycastTarget = true;
            _image.color = Color.white;

            // Plaque d'identité peinte (nom + classe/niveau/zone).
            var plaque = UiFactory.FramedPanel(rt, "PlaquePersonnage",
                AubeliaPalette.PanelDeep,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-demiLargeurPlaque, 0f),
                new Vector2(demiLargeurPlaque, 104f));
            HabillageMenuAubelia.Panneau(plaque);
            _nom = UiFactory.Label(plaque.transform, "", 28,
                AubeliaPalette.GoldBright,
                new Vector2(0f, 0.48f), new Vector2(1f, 1f),
                new Vector2(40f, 0f), new Vector2(-40f, -6f),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            _detail = UiFactory.Label(plaque.transform, "",
                demiLargeurPlaque < 250f ? 15 : 17,
                AubeliaPalette.Cream,
                new Vector2(0f, 0f), new Vector2(1f, 0.52f),
                new Vector2(40f, 16f), new Vector2(-40f, 2f),
                TextAnchor.MiddleCenter);
            _vide = UiFactory.Label(rt, "", 20, AubeliaPalette.Cream,
                new Vector2(0f, 0.42f), new Vector2(1f, 0.62f),
                new Vector2(40f, 0f), new Vector2(-40f, 0f),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            _vide.raycastTarget = false;
            UiFactory.Contenir(_nom, 18);
            UiFactory.Contenir(_detail, 12);
            AssurerRig();
        }

        void AssurerRig()
        {
            if (_rig != null) return;
            _texture = new RenderTexture(640, 1024, 24,
                                         RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4,
                name = "ApercuPersonnageSelection",
            };
            _texture.Create();
            if (_image != null) _image.texture = _texture;

            _rig = new GameObject("RigApercuPersonnageSelection");
            _rig.transform.SetParent(transform, false);
            _rig.transform.localPosition =
                new Vector3(_compteurRigs++ * 40f, -600f, 0f);

            var camGo = new GameObject("CameraApercuPersonnage");
            camGo.transform.SetParent(_rig.transform, false);
            camGo.transform.localPosition =
                new Vector3(0f, 1.00f, -3.55f);
            camGo.transform.localRotation =
                Quaternion.Euler(3.5f, 0f, 0f);
            _camera = camGo.AddComponent<Camera>();
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _camera.cullingMask = 1 << CoucheApercu;
            _camera.fieldOfView = 29f;
            _camera.nearClipPlane = 0.1f;
            _camera.farClipPlane = 20f;
            _camera.targetTexture = _texture;
            _camera.allowHDR = true;
            _camera.allowMSAA = true;

            // Lumière de menu : clé chaude dorée, remplissage froid
            // doux, contour arrière pour détacher la silhouette du
            // fond peint (profondeur demandée par Dave).
            Lumiere("CleChaude", LightType.Directional,
                    new Color(1f, 0.86f, 0.68f), 2.6f,
                    new Vector3(38f, -32f, 0f), Vector3.zero);
            Lumiere("RemplissageFroid", LightType.Point,
                    new Color(0.62f, 0.74f, 0.95f), 14f,
                    Vector3.zero, new Vector3(-2.4f, 1.8f, -2.6f));
            Lumiere("ContourOr", LightType.Point,
                    new Color(1f, 0.72f, 0.38f), 20f,
                    Vector3.zero, new Vector3(1.8f, 2.2f, 2.2f));
            _rig.SetActive(false);
        }

        void Lumiere(string nom, LightType type, Color couleur,
                     float intensite, Vector3 rotation,
                     Vector3 position)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(_rig.transform, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(rotation);
            var lumiere = go.AddComponent<Light>();
            lumiere.type = type;
            lumiere.color = couleur;
            lumiere.intensity = intensite;
            lumiere.range = 12f;
            lumiere.cullingMask = 1 << CoucheApercu;
            lumiere.shadows = LightShadows.None;
        }

        /// <summary>Affiche un vrai personnage sauvegardé (ou un
        /// aperçu de création : nom/classe peuvent être provisoires).
        /// apparence heros/heroine, classe/évolution ids catalogue,
        /// cheveux id de création. Repli base sculptée si la tenue
        /// de classe est absente, jamais un trou ni le chevalier.</summary>
        public void Afficher(string nom, string detail,
                             string apparence, string classeId,
                             string evolutionId, string cheveuxId)
        {
            AssurerRig();
            _visible = true;
            if (_rig != null) _rig.SetActive(true);
            if (_nom != null) _nom.text = nom ?? "";
            if (_detail != null) _detail.text = detail ?? "";
            if (_vide != null) _vide.text = "";

            string sexe = apparence == "heroine"
                ? "joueuse" : "joueur";
            string classe = PresentationSculptee.EstClasseSculptee(
                                evolutionId)
                ? evolutionId
                : PresentationSculptee.EstClasseSculptee(classeId)
                    ? classeId : "sans_classe";
            string cle = sexe + "|" + classe + "|" + (cheveuxId ?? "");
            if (cle == _cleAffichee && _modele != null) return;
            _cleAffichee = cle;
            DetruireModele();

            string cheminClasse =
                PresentationSculptee.CheminPrefabClasse(sexe, classe);
            var prefab = Resources.Load<GameObject>(cheminClasse);
            string chemin = cheminClasse;
            if (prefab == null)
            {
                chemin = PresentationSculptee.CheminPrefab(sexe);
                prefab = Resources.Load<GameObject>(chemin);
            }
            if (prefab == null)
            {
                if (_vide != null)
                    _vide.text = "Modèle du personnage introuvable\n" +
                                 "(repli : aucun personnage affiché)";
                Debug.LogWarning("[ApercuPersonnage] Prefab absent : " +
                                 cheminClasse + " et " + chemin);
                return;
            }

            _modele = Instantiate(prefab, _rig.transform, false);
            _modele.name = "PersonnageSelection_" + sexe + "_" + classe;
            _modele.transform.localPosition = Vector3.zero;
            _modele.transform.localRotation = Quaternion.Euler(0f, _yaw, 0f);
            PreparerModele(_modele, sexe == "joueuse", cheveuxId);
            Debug.Log("[ApercuPersonnage] " + nom + " : " + chemin +
                      " (sexe " + sexe + ", classe " + classe +
                      ", cheveux " + (cheveuxId ?? "defaut") + ")");
        }

        /// <summary>Emplacement libre/illisible : aucun personnage
        /// factice, message clair sur le fond peint.</summary>
        public void AfficherVide(string titre, string detail)
        {
            AssurerRig();
            _visible = true;
            _cleAffichee = "";
            DetruireModele();
            if (_rig != null) _rig.SetActive(false);
            if (_nom != null) _nom.text = titre ?? "";
            if (_detail != null) _detail.text = detail ?? "";
            // Pas de doublon flottant : le titre vit deja sur la
            // plaque peinte (capture 2026-12-17 : « Emplacement
            // libre » nu au milieu du fond + sur la plaque).
            if (_vide != null) _vide.text = "";
        }

        public void Masquer()
        {
            _visible = false;
            if (_rig != null) _rig.SetActive(false);
        }

        void PreparerModele(GameObject modele, bool femme,
                            string cheveuxId)
        {
            // Même préparation que le jeu : grip/échelle d'épée,
            // colliders coupés, couche isolée de l'aperçu.
            PresentationSculptee.PreparerApercu(modele, femme);
            foreach (var t in modele
                         .GetComponentsInChildren<Transform>(true))
                t.gameObject.layer = CoucheApercu;

            // Cheveux de la sauvegarde : teinte noir/brun sur les
            // maillages cheveux/barbe/sourcils existants seulement
            // (modèle fixe, tête/visage/corps intouchés).
            bool noir = !string.IsNullOrEmpty(cheveuxId)
                        && cheveuxId.Contains("noir");
            var bloc = new MaterialPropertyBlock();
            foreach (var rendu in modele
                         .GetComponentsInChildren<Renderer>(true))
            {
                rendu.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                rendu.receiveShadows = false;
                string n = rendu.gameObject.name.ToLowerInvariant();
                if (n.Contains("hair") || n.Contains("beard")
                    || n.Contains("eyebrow") || n.Contains("cheveux")
                    || n.Contains("barbe") || n.Contains("moustache"))
                {
                    rendu.GetPropertyBlock(bloc);
                    bloc.SetColor("_BaseColor", noir
                        ? new Color(0.16f, 0.14f, 0.13f)
                        : new Color(0.38f, 0.25f, 0.16f));
                    rendu.SetPropertyBlock(bloc);
                }
            }

            // Hauteur réelle du corps (arme exclue), bottes à y=0,
            // centre horizontal sur l'axe caméra.
            Bounds bounds = BoundsCorps(modele);
            if (bounds.size.y > 0.05f)
            {
                float k = Mathf.Clamp(1.78f / bounds.size.y, 0.4f, 2.5f);
                modele.transform.localScale = Vector3.one * k;
                Vector3 centre = bounds.center - _rig.transform.position;
                modele.transform.localPosition = new Vector3(
                    -centre.x * k,
                    -(bounds.min.y - _rig.transform.position.y) * k,
                    -centre.z * k);
            }

            var animator = modele.GetComponentInChildren<Animator>(true);
            if (animator != null)
            {
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.updateMode = AnimatorUpdateMode.Normal;
                animator.speed = 0.85f;
                foreach (var p in animator.parameters)
                {
                    if (p.type == AnimatorControllerParameterType.Float
                        && p.name == "Vitesse")
                        animator.SetFloat(p.name, 0f);
                    if (p.type == AnimatorControllerParameterType.Bool)
                        animator.SetBool(p.name, false);
                }
                animator.Play("Idle", 0, 0f);
            }
        }

        static Bounds BoundsCorps(GameObject go)
        {
            bool premier = true;
            var bounds = new Bounds();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue;
                string n = r.gameObject.name;
                if (n == "Epee" || n == "Chope" || n == "Arme"
                    || n.StartsWith("sword") || n.StartsWith("mug"))
                    continue;
                if (premier) { bounds = r.bounds; premier = false; }
                else bounds.Encapsulate(r.bounds);
            }
            return premier
                ? new Bounds(go.transform.position, Vector3.zero)
                : bounds;
        }

        void Update()
        {
            if (!_visible || _modele == null) return;
            // Respiration/rotation très douce : vivant, jamais un
            // mannequin qui tourne comme une toupie. Glisser déplace
            // la cible, le retour reste amorti.
            float cible = _yawCible
                + Mathf.Sin(Time.unscaledTime * 0.45f) * 5f;
            _yaw = Mathf.LerpAngle(_yaw, cible,
                                   1f - Mathf.Exp(-6f *
                                       Time.unscaledDeltaTime));
            _modele.transform.localRotation =
                Quaternion.Euler(0f, _yaw, 0f);
        }

        public void OnPointerDown(PointerEventData eventData) { }

        public void OnDrag(PointerEventData eventData)
        {
            _yawCible = Mathf.Clamp(_yawCible - eventData.delta.x * 0.35f,
                                    -70f, 70f);
        }

        void DetruireModele()
        {
            if (_modele != null) Destroy(_modele);
            _modele = null;
        }

        void OnDestroy()
        {
            DetruireModele();
            if (_texture != null)
            {
                _texture.Release();
                Destroy(_texture);
            }
        }
    }
}
