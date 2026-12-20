// Aperçu 3D réel du personnage dans l'inventaire Flyff
// (2026-12-17, polish interface). Même principe que
// ApercuPersonnageSelectionAubelia (sélection/création) : le VRAI
// modèle sculpté du joueur (sexe + tenue de classe/évolution +
// cheveux teintés), rig isolé couche 31, caméra dédiée,
// RenderTexture transparente, idle vivant, glisser = tourner.
// Le look se met à jour selon l'équipement PORTÉ, avec les seules
// pièces qui existent réellement sur le rig sculpté :
//   arme    -> épée en main montrée/cachée, teinte du kit,
//              lueur d'émission selon le + de forge et la couleur
//              d'accordage (ForgeAubelia.CouleurLueur, lecture seule)
//   coiffe  -> capuche du modèle Ranger montrée (cheveux cachés
//              dessous, comme les tenues à capuche du builder),
//              teinte du kit de la coiffe
//   armure  -> épaulière Ranger montrée, torse/jambes/manches
//              teintés du kit de l'armure
//   gants   -> brassards teintés du kit des gants
//   ceinture-> ceintures du modèle teintées du kit
//   bottes  -> bottes du modèle teintées du kit
// LIMITES HONNÊTES (assets réels au 2026-12-17) : aucun maillage
// sculpté par pièce pour cape/masque/collier/anneau/bouclier, ni
// arc/bâton (l'arme portée reste l'épée du rig, teintée), et les
// tenues Peasant n'ont ni capuche/épaulière/brassard/ceinture/
// bottes séparés (seule la teinte du torse y répond). Les pièces
// OBJ des kits Braise/Voyageur (PortComplet/Modeles/Kits) sont
// faites pour l'ancien personnage bloc, pas pour ce rig : les
// poser ici serait du design par code déformé, donc refusé.
// Aucun design par code : modèle, tenue, capuche, épaulière et
// épée sont les assets existants ; le code ne fait qu'intégrer,
// montrer/cacher et recolorer (règle Dave). Aucune sauvegarde
// lue/écrite, aucun gameplay.
using System.Collections.Generic;
using Aubelia.Personnage3D.Sculpte;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.InterfaceEquipement;
using Aubelia.UI.T5;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Aubelia.UI.T1
{
    public sealed class ApercuPersonnageInventaireAubelia
        : MonoBehaviour, IDragHandler, IPointerDownHandler
    {
        const int CoucheApercu = 31;
        // Origines séparées des rigs sélection/création (y=-600)
        // et entre inventaires : les caméras couche 31 ne doivent
        // jamais voir le modèle d'un autre aperçu.
        static int _compteurRigs;

        RawImage _image;
        Image _repli;
        GameObject _rig, _modele;
        Camera _camera;
        RenderTexture _texture;
        float _yawCible = -12f, _yaw = -12f;
        bool _visible;
        string _cleModele = "", _cleEquipement = "";

        // Teintes de kit (multiplication douce sur la texture de
        // tenue existante, contraste doux) : une famille par kit,
        // matière/accent du CatalogueItems.Kits. Recolorer seulement.
        static Color TeinteKit(string kit)
        {
            switch (kit)
            {
                case "voyageur": return new Color(1.07f, 0.99f, 0.85f);
                case "soldat":   return new Color(0.84f, 0.92f, 1.12f);
                case "chasseur": return new Color(0.87f, 1.05f, 0.83f);
                case "brume":    return new Color(0.83f, 0.94f, 1.14f);
                case "aube":     return new Color(1.14f, 1.07f, 0.87f);
                case "braise":   return new Color(1.12f, 0.79f, 0.73f);
                default:         return Color.white;
            }
        }

        // Couleurs mesurées sur les lueurs dessinées existantes
        // (Resources/AubeliaForge/lueur_*.png, moyenne des pixels
        // opaques) : l'émission de l'arme suit la même couleur
        // que le halo des cases, pas une couleur inventée.
        static Color CouleurLueur(string couleur)
        {
            switch (couleur)
            {
                case "braise":  return new Color(0.82f, 0.52f, 0.38f);
                case "brume":   return new Color(0.58f, 0.61f, 0.70f);
                case "pierre":  return new Color(0.73f, 0.55f, 0.39f);
                case "rosee":   return new Color(0.55f, 0.62f, 0.80f);
                case "argente": return new Color(0.67f, 0.69f, 0.74f);
                default:        return new Color(0.83f, 0.65f, 0.55f);
            }
        }

        /// <summary>Construit l'aperçu au centre de la zone
        /// paper-doll (entre les deux colonnes d'équipement,
        /// au-dessus du nom/kit). Socle peint doux sous les bottes,
        /// même art que l'aperçu sélection.</summary>
        public void Construire(Transform zone)
        {
            // Halo ornemental peint derrière le personnage (anneau
            // portrait du kit HUD, atténué) + socle en anneau doré
            // aplati sous les bottes (bezel minimap peint) : le
            // personnage est posé dans la scène inset Flyff, plus
            // flottant dans un fond noir. Assets existants, layout
            // seulement.
            var halo = ImageHudApercu(zone, "portrait_ring",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-100f, 150f), new Vector2(100f, 358f),
                new Color(1.05f, 0.95f, 0.80f, 0.42f));
            var socle = ImageHudApercu(zone, "minimap_bezel",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-118f, 136f), new Vector2(118f, 178f),
                new Color(1.08f, 0.98f, 0.84f, 0.95f));
            if (socle != null) socle.preserveAspect = false;
            if (halo != null) halo.preserveAspect = true;

            // Rect au ratio de la RenderTexture (400x640) : jamais
            // de personnage étiré. 200x320 calé bas : bottes
            // visuelles vers y=147 (sur le socle/plaque nom, scène
            // inset 152..388), tête vers y=376, jamais sur le titre
            // (QA zoom 2026-12-17 : tête sur « Inventaire » corrigée).
            var imgRt = UiFactory.Rect(zone, "RenduPersonnageInventaire",
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-100f, 78f), new Vector2(100f, 398f));
            _image = imgRt.gameObject.AddComponent<RawImage>();
            _image.raycastTarget = true; // glisser = tourner
            _image.color = Color.white;

            // Repli seulement si aucun prefab sculpté n'existe :
            // l'ancien portrait sprite, jamais un trou (et jamais
            // affiché quand le vrai modèle est là).
            _repli = UiFactory.Panel(zone, "PortraitRepli",
                AubeliaPalette.PanelLight, new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f), new Vector2(-78f, -84f),
                new Vector2(78f, 154f));
            _repli.preserveAspect = true;
            _repli.raycastTarget = false;
            _repli.gameObject.SetActive(false);
            AssurerRig();
        }


        // Image peinte du kit HUD (Resources/AubeliaHud) posée en
        // layout seulement ; null si absente (jamais d'écran cassé).
        static Image ImageHudApercu(Transform parent, string nom,
            Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax,
            Color teinte)
        {
            var tex = Resources.Load<Texture2D>("AubeliaHud/" + nom);
            if (tex == null) return null;
            var rt = UiFactory.Rect(parent, "Apercu_" + nom,
                aMin, aMax, oMin, oMax);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Sprite.Create(tex,
                new Rect(0, 0, tex.width, tex.height),
                new Vector2(0.5f, 0.5f), 100f);
            img.color = teinte;
            img.raycastTarget = false;
            return img;
        }

        void AssurerRig()
        {
            if (_rig != null) return;
            _texture = new RenderTexture(400, 640, 24,
                                         RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4,
                name = "ApercuPersonnageInventaire",
            };
            _texture.Create();
            if (_image != null) _image.texture = _texture;

            // Rig à la racine de la scène, PAS sous le canvas :
            // l'échelle du CanvasScaler déformerait distances
            // caméra/lumières selon la résolution.
            _rig = new GameObject("RigApercuPersonnageInventaire");
            _rig.transform.position =
                new Vector3(500f + _compteurRigs++ * 40f, -900f, 0f);

            var camGo = new GameObject("CameraApercuInventaire");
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
            // Scène jeu (contrairement à la sélection) : le volume
            // global URP ne doit jamais toucher cet aperçu, sinon
            // le fond transparent de la RenderTexture ressort
            // opaque. Postprocess coupé + aucun layer de volume :
            // même rendu qu'à la sélection, fond transparent sur
            // le panneau sombre de la zone paper-doll.
            var camData = _camera.gameObject
                .AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = false;
            camData.volumeLayerMask = 0;
            camData.antialiasing = AntialiasingMode.None;

            // Même lumière de menu que la sélection : clé chaude
            // dorée, remplissage froid doux, contour or.
            Lumiere("CleChaudeInventaire", LightType.Directional,
                    new Color(1f, 0.86f, 0.68f), 2.6f,
                    new Vector3(38f, -32f, 0f), Vector3.zero);
            Lumiere("RemplissageFroidInventaire", LightType.Point,
                    new Color(0.62f, 0.74f, 0.95f), 14f,
                    Vector3.zero, new Vector3(-2.4f, 1.8f, -2.6f));
            Lumiere("ContourOrInventaire", LightType.Point,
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

        /// <summary>Affiche le personnage porté (sexe/classe/
        /// évolution/cheveux + équipement). Fermé : on diffère la
        /// construction à l'ouverture (les bounds d'un modèle sous
        /// une hiérarchie inactive ne sont pas fiables).</summary>
        public void Afficher(EtatJoueurT1 joueur, bool visible)
        {
            if (joueur == null) return;
            if (!visible) { Masquer(); return; }
            AssurerRig();
            _visible = true;
            if (_rig != null) _rig.SetActive(true);
            // Réaffirmé à chaque ouverture : le scanner ciel
            // (CielPortailsForteresseAubelia) convertissait toutes
            // les caméras SolidColor en Skybox, fond blanc opaque
            // derrière le personnage en scène jeu (QA 2026-12-17).
            // Il ignore maintenant les caméras RenderTexture ;
            // ceci reste le filet si un autre scan repasse.
            if (_camera != null)
            {
                _camera.clearFlags = CameraClearFlags.SolidColor;
                _camera.backgroundColor = new Color(0f, 0f, 0f, 0f);
            }

            string sexe = joueur.Apparence == "heroine"
                ? "joueuse" : "joueur";
            string classe = PresentationSculptee.EstClasseSculptee(
                                joueur.EvolutionId)
                ? joueur.EvolutionId
                : PresentationSculptee.EstClasseSculptee(joueur.ClasseId)
                    ? joueur.ClasseId : "sans_classe";
            string cleModele = sexe + "|" + classe + "|"
                               + (joueur.Cheveux ?? "");
            string cleEquipement = CleEquipement(joueur);
            if (cleModele == _cleModele && _modele != null)
            {
                if (cleEquipement != _cleEquipement)
                {
                    _cleEquipement = cleEquipement;
                    AppliquerEquipement(joueur);
                }
                return;
            }
            _cleModele = cleModele;
            _cleEquipement = cleEquipement;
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
                Debug.LogWarning("[ApercuInventaire] Prefab absent : "
                                 + cheminClasse + " et " + chemin
                                 + " (repli portrait sprite)");
                AfficherRepli(joueur);
                return;
            }
            if (_repli != null) _repli.gameObject.SetActive(false);
            if (_image != null) _image.gameObject.SetActive(true);

            _modele = Instantiate(prefab, _rig.transform, false);
            _modele.name = "PersonnageInventaire_" + sexe + "_" + classe;
            _modele.transform.localPosition = Vector3.zero;
            _modele.transform.localRotation =
                Quaternion.Euler(0f, _yaw, 0f);
            PreparerModele(_modele, sexe == "joueuse", joueur.Cheveux);
            AppliquerEquipement(joueur);
            Debug.Log("[ApercuInventaire] " + joueur.Nom + " : " + chemin
                      + " (sexe " + sexe + ", classe " + classe
                      + ", équipement " + cleEquipement + ")");
        }

        static string CleEquipement(EtatJoueurT1 joueur)
        {
            var morceaux = new List<string>();
            foreach (string slot in CatalogueItems.Slots)
                if (joueur.Inventaire.Equipe.TryGetValue(slot, out var id)
                    && !string.IsNullOrEmpty(id))
                    morceaux.Add(slot + "=" + id + "+"
                                 + joueur.Inventaire.Plus(id));
            morceaux.Add("lueur=" + (joueur.Inventaire.Equipe
                .TryGetValue("arme", out var armeId)
                ? joueur.Forge.CouleurLueur(armeId) : "-"));
            return string.Join(";", morceaux);
        }

        void AfficherRepli(EtatJoueurT1 joueur)
        {
            if (_image != null) _image.gameObject.SetActive(false);
            if (_repli == null) return;
            string dossier = joueur.Apparence == "heroine"
                ? "joueur_fille" : "joueur";
            var tex = Resources.Load<Texture2D>(
                "AubeliaPerso/" + dossier + "/idle_face");
            if (tex != null)
            {
                _repli.sprite = Sprite.Create(tex,
                    new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f));
                _repli.color = Color.white;
            }
            _repli.gameObject.SetActive(true);
        }

        public void Masquer()
        {
            _visible = false;
            if (_rig != null) _rig.SetActive(false);
        }

        void PreparerModele(GameObject modele, bool femme,
                            string cheveuxId)
        {
            // Même préparation que le jeu et la sélection : grip/
            // échelle d'épée, colliders coupés, couche isolée.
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
                if (EstCheveux(n))
                {
                    rendu.GetPropertyBlock(bloc);
                    bloc.SetColor("_BaseColor", noir
                        ? new Color(0.16f, 0.14f, 0.13f)
                        : new Color(0.38f, 0.25f, 0.16f));
                    rendu.SetPropertyBlock(bloc);
                }
            }

            // Hauteur réelle du corps (arme exclue), bottes à y=0,
            // centre horizontal sur l'axe caméra (comme sélection).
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

        static bool EstCheveux(string nomMinuscule) =>
            nomMinuscule.Contains("hair") || nomMinuscule.Contains("beard")
            || nomMinuscule.Contains("eyebrow")
            || nomMinuscule.Contains("cheveux")
            || nomMinuscule.Contains("barbe")
            || nomMinuscule.Contains("moustache");

        static bool EstArme(string nom)
        {
            string n = nom.ToLowerInvariant();
            return n.Contains("sword") || n.Contains("epee")
                || n.Contains("épée") || n == "arme";
        }

        /// <summary>Applique l'équipement porté sur les pièces
        /// réelles du rig (voir en-tête pour les limites). Chaque
        /// pièce visible prend la teinte du kit de SON slot : un
        /// mélange de kits se voit pièce par pièce.</summary>
        void AppliquerEquipement(EtatJoueurT1 joueur)
        {
            if (_modele == null) return;
            var equipe = joueur.Inventaire.Equipe;
            string KitDuSlot(string slot) =>
                equipe.TryGetValue(slot, out var id)
                && CatalogueItems.Def(id) != null
                    ? CatalogueItems.Def(id).Kit : "";
            bool Porte(string slot) =>
                equipe.TryGetValue(slot, out var id)
                && !string.IsNullOrEmpty(id);

            string kitArme = KitDuSlot("arme");
            string kitCoiffe = KitDuSlot("coiffe");
            string kitArmure = KitDuSlot("armure");
            string kitGants = KitDuSlot("gants");
            string kitCeinture = KitDuSlot("ceinture");
            string kitBottes = KitDuSlot("bottes");
            int plusArme = Porte("arme")
                ? joueur.Inventaire.Plus(equipe["arme"]) : 0;
            int plusArmure = Porte("armure")
                ? joueur.Inventaire.Plus(equipe["armure"]) : 0;
            Color lueurArme = Porte("arme")
                ? CouleurLueur(joueur.Forge.CouleurLueur(equipe["arme"]))
                : Color.black;

            var rendus = _modele
                .GetComponentsInChildren<Renderer>(true);
            // Capuche sans cheveux dessous (tenues à capuche du
            // builder) : ne jamais montrer une tête chauve quand
            // aucune coiffe n'est portée.
            bool aCheveux = false;
            foreach (var r in rendus)
            {
                string n = r.gameObject.name.ToLowerInvariant();
                if ((n.Contains("hair") || n.Contains("cheveux"))
                    && !n.Contains("beard") && !n.Contains("barbe"))
                    aCheveux = true;
            }
            bool aCapuche = false;
            foreach (var r in rendus)
                if (r.gameObject.name.ToLowerInvariant()
                        .Contains("hood"))
                    aCapuche = true;
            // Sans maillage capuche (Peasant), garder les cheveux :
            // jamais de tete chauve blanche a la place du chapeau.
            bool capucheVisible = aCapuche
                && (Porte("coiffe") || !aCheveux);

            var bloc = new MaterialPropertyBlock();
            foreach (var rendu in rendus)
            {
                string nom = rendu.gameObject.name;
                string n = nom.ToLowerInvariant();
                string mat = rendu.sharedMaterial != null
                    ? rendu.sharedMaterial.name : "";
                // Tenue_<classe> (builder) ou TenueHeros/Heroine
                // (prefab de repli), Peplum_/Jupe du builder.
                bool tenue = mat.StartsWith("Tenue")
                             || mat.StartsWith("Peplum")
                             || mat.StartsWith("Jupe");

                if (EstArme(nom))
                {
                    rendu.enabled = Porte("arme");
                    if (rendu.enabled)
                    {
                        rendu.GetPropertyBlock(bloc);
                        // Teinte acier du jeu relevée vers l'accent
                        // du kit de l'arme portée.
                        bloc.SetColor("_BaseColor", Color.Lerp(
                            new Color(0.82f, 0.85f, 0.90f),
                            TeinteKit(kitArme), 0.55f));
                        bloc.SetColor("_EmissionColor",
                            lueurArme * (plusArme * 0.055f));
                        rendu.SetPropertyBlock(bloc);
                    }
                    continue;
                }
                if (EstCheveux(n))
                {
                    // Cheveux cachés sous la capuche portée (barbe
                    // et sourcils restent, comme le builder).
                    bool coiffure = n.Contains("hair")
                                    || n.Contains("cheveux");
                    rendu.enabled = !(capucheVisible && Porte("coiffe")
                                      && coiffure);
                    continue;
                }
                if (!tenue) continue; // peau/yeux jamais teintés

                Color teinte = Color.white;
                Color emission = Color.black;
                bool visible = true;
                if (n.Contains("hood"))
                {
                    visible = capucheVisible;
                    teinte = TeinteKit(kitCoiffe);
                }
                else if (n.Contains("pauldron"))
                {
                    visible = Porte("armure");
                    teinte = TeinteKit(kitArmure);
                    emission = CouleurLueur("neutre")
                               * (plusArmure * 0.03f);
                }
                else if (n.Contains("bracer"))
                    teinte = TeinteKit(kitGants);
                else if (n.Contains("belt"))
                    teinte = TeinteKit(kitCeinture);
                else if (n.Contains("boots") || n.Contains("feet"))
                    teinte = TeinteKit(kitBottes);
                else if (n.Contains("_body") || n.Contains("jupe")
                         || n.Contains("tablier"))
                    // Torse : teinte adoucie pour ne pas salir la
                    // texture de classe peinte.
                    teinte = Color.Lerp(Color.white,
                                        TeinteKit(kitArmure), 0.65f);
                else if (n.Contains("_arms"))
                    teinte = Color.Lerp(Color.white,
                                        TeinteKit(kitArmure), 0.5f);
                else if (n.Contains("_legs"))
                    teinte = Color.Lerp(Color.white,
                                        TeinteKit(kitArmure), 0.45f);
                else
                    continue; // pièce inconnue : tenue d'origine

                rendu.enabled = visible;
                if (!visible) continue;
                rendu.GetPropertyBlock(bloc);
                bloc.SetColor("_BaseColor", teinte);
                bloc.SetColor("_EmissionColor", emission);
                rendu.SetPropertyBlock(bloc);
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
                if (EstArme(n) || n == "Chope" || n.StartsWith("mug"))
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
            // Respiration/rotation très douce + glisser amorti,
            // comme la sélection (jamais une toupie).
            float cible = _yawCible
                + Mathf.Sin(Time.unscaledTime * 0.45f) * 4f;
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
            if (_rig != null) Destroy(_rig);
            if (_texture != null)
            {
                _texture.Release();
                Destroy(_texture);
            }
        }
    }
}
