// Aubelia Online — T2 Monde, forêt : vanne qui détourne la rivière
// (2026-12-15, réversible 2026-12-17). Logique reprise de Godot
// forest.gd (_divert_river) : tourner la vanne -> l'eau part par le
// canal de dérivation, la chute s'assèche (rideau de cascade masqué),
// le lit devient praticable (boue), le rocher-contrepoids derrière la
// cascade glisse sur le côté (grotte ouverte), un cristal ancien
// apparaît dans le lit asséché. La manoeuvre est REVERSIBLE : tourner
// la vanne dans l'autre sens refait couler la rivière (surface
// ShoreLine + cascade reviennent, rocher et cristal repartent). Le
// flag de quête riviere_detournee (secret_chute) n'est jamais effacé
// par un retour à la normale : la position physique actuelle est un
// flag séparé (vanne_detournee, géré par PontEvenementsT2).
// Auto-réparation runtime (2026-12-17, Dave voit toujours sec) :
// toutes les 0,75 s hors manoeuvre, l'état est revérifié sans menu —
// vanne normale = groupe d'eau actif, offset 0, surface ShoreLine
// reposée à niveauNormal si son y a dérivé (sous le lit/double
// offset), repli eau maison si ShoreLine absente/masquée/sans mesh/
// alpha nul/hors niveau ; vanne détournée = flaques résiduelles
// visibles dans le bassin, sous le pont et au gué (image d'eau
// existante, jamais zéro eau) + prompt/toast d'état côté pont.
// L'interaction (touche E, prompt) appartient au lot système : il
// appelle DemanderBasculer(). Aucun design ni son par code : on
// déplace/masque des objets posés par le builder, son réel ui_porte
// existant.
using System;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.Physique;

namespace Aubelia.PortComplet.Monde.T2
{
    public sealed class VanneRiviereT2 : MonoBehaviour
    {
        [Header("Objets posés par le builder forêt T2")]
        public Transform eauRiviere;        // ruban d'eau (y animé)
        public GameObject rideauCascade;    // masqué quand détournée
        public Transform rocherGrotte;      // glisse sur le côté
        public GameObject cristalLit;       // révélé dans le lit asséché
        public ZoneSurface zoneEau;         // eau profonde -> boue praticable
        public Transform volantVanne;       // tourne pendant la manoeuvre

        [Header("Réglages")]
        public string flagId = "riviere_detournee";
        public float niveauNormal = 0.32f;
        public float niveauDetourne = -0.85f;
        public float dureeManoeuvre = 3.5f;
        public Vector3 deplacementRocher = new Vector3(3.2f, 0.4f, 0f);

        public bool Detournee { get; private set; }
        /// <summary>Émis à la fin de la manoeuvre (ou à l'application
        /// immédiate) : le lot sauvegarde persiste la position, le lot
        /// quêtes notifie l'objectif au détournement (Godot
        /// QuestManager.notify_flag).</summary>
        public event Action<bool> OnDetournement;

        float _progression = 1f; // 1 = état cible atteint
        bool _cibleDetournee;
        Vector3 _rocherDepart;
        bool _rocherMemorise;
        GameObject _flaques;          // eau résiduelle, vanne détournée
        float _timerAutoReparation;
        bool _repliSignale;

        void Awake()
        {
            if (rocherGrotte != null)
            {
                _rocherDepart = rocherGrotte.position;
                _rocherMemorise = true;
            }
            RetrouverEauSiAbsente();
            AssurerBornesSurface();
            Appliquer(0f); // état normal au départ, sauf réapplication save
            CreerFlaquesResiduelles();
            Appliquer(0f);
            VerifierRepliEauMaison();
        }

        /// <summary>Interaction joueur (lot système) : tourne la vanne
        /// dans l'autre sens. Détournée -> normale (la rivière refait
        /// couler), normale -> détournée (lit asséché). Retourne faux
        /// seulement pendant une manoeuvre déjà en cours.</summary>
        public bool DemanderBasculer()
        {
            if (_progression < 1f) return false;
            AubeliaAudio.PlayAt("ui_porte", transform.position, 0.9f);
            DefinirDetournee(!Detournee, false);
            return true;
        }

        /// <summary>Ancien nom gardé pour les appelants existants :
        /// même bascule réversible que DemanderBasculer().</summary>
        public bool DemanderDetournement() => DemanderBasculer();

        /// <summary>Applique l'état (chargement de sauvegarde = immediat).</summary>
        public void DefinirDetournee(bool detournee, bool immediat)
        {
            _cibleDetournee = detournee;
            if (immediat)
            {
                _progression = 1f;
                Detournee = detournee;
                Appliquer(detournee ? 1f : 0f);
                if (!detournee) VerifierRepliEauMaison();
                if (OnDetournement != null) OnDetournement(Detournee);
            }
            else
            {
                _progression = 0f;
            }
        }

        void Update()
        {
            if (_progression >= 1f)
            {
                // Auto-réparation continue, sans menu : si un autre
                // système masque/déplace la surface, elle revient.
                _timerAutoReparation -= Time.deltaTime;
                if (_timerAutoReparation <= 0f)
                {
                    _timerAutoReparation = 0.75f;
                    AutoReparer();
                }
                return;
            }
            _progression = Mathf.Min(1f,
                _progression + Time.deltaTime / Mathf.Max(0.1f, dureeManoeuvre));
            float t = _cibleDetournee ? _progression : 1f - _progression;
            Appliquer(t * t * (3f - 2f * t)); // lisse, pas de saut
            if (volantVanne != null)
                volantVanne.Rotate(Vector3.forward, 140f * Time.deltaTime,
                                   Space.Self);
            if (_progression >= 1f)
            {
                Detournee = _cibleDetournee;
                if (!Detournee) VerifierRepliEauMaison();
                if (OnDetournement != null) OnDetournement(Detournee);
            }
        }

        // t = 0 rivière normale, t = 1 détournée (lit asséché praticable).
        void Appliquer(float t)
        {
            if (eauRiviere != null)
            {
                Vector3 p = eauRiviere.position;
                // Iter12 : les sommets du mesh d'eau sont deja cuits a
                // y = niveauNormal (0,32) dans le builder ; le groupe
                // est donc un OFFSET (0 en normal), pas le niveau
                // absolu. Avant : p.y = 0,32 + sommets 0,32 = surface
                // visuelle a 0,64 m pour un niveau logique de 0,32
                // (ecume du bassin a 0,37/0,41, sous la surface).
                // La surface ShoreLine (enfant du groupe, transform
                // y = 0,32, sommets a 0) suit le meme offset.
                p.y = Mathf.Lerp(0f, niveauDetourne - niveauNormal, t);
                eauRiviere.position = p;
                eauRiviere.gameObject.SetActive(t < 0.98f);
            }
            if (rideauCascade != null) rideauCascade.SetActive(t < 0.5f);
            if (cristalLit != null) cristalLit.SetActive(t > 0.6f);
            if (_flaques != null) _flaques.SetActive(t > 0.6f);
            if (rocherGrotte != null && _rocherMemorise)
            {
                rocherGrotte.position = _rocherDepart + deplacementRocher * t;
                var col = rocherGrotte.GetComponentInChildren<Collider>();
                if (col != null) col.enabled = t < 0.5f;
            }
            if (zoneEau != null)
            {
                // Lit asséché = boue lente mais praticable (physique réelle
                // existante), plus de nage ni de courant.
                zoneEau.type = t > 0.5f ? TypeSurface.Boue
                                        : TypeSurface.EauProfonde;
                zoneEau.niveauEau = Mathf.Lerp(niveauNormal, niveauDetourne, t);
                zoneEau.courant = t > 0.5f ? Vector3.zero
                                           : new Vector3(0f, 0f, -1.1f);
            }
        }

        // -------------------------------------------------- Repli eau
        // Jamais zéro eau quand la vanne est normale : si la surface
        // ShoreLine est absente, masquée, sans matériau ou avec un
        // shader non supporté (pack retiré, menu 25, import cassé),
        // l'eau maison masquée par l'intégration Store est réactivée
        // (mesh continu + écume de rive image). Si ShoreLine est là,
        // l'eau maison reste masquée (pas de doublon). Noms posés par
        // les builders, aucun objet de Dave touché.
        void RetrouverEauSiAbsente()
        {
            if (eauRiviere != null) return;
            foreach (var t in FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (t != null && t.name.StartsWith("Rivière (eau",
                        StringComparison.Ordinal))
                { eauRiviere = t; return; }
        }

        // État revérifié en continu : jamais zéro eau vanne normale,
        // jamais un lit 100 % sec sans explication vanne détournée.
        void AutoReparer()
        {
            RetrouverEauSiAbsente();
            if (Detournee)
            {
                if (eauRiviere != null && eauRiviere.gameObject.activeSelf)
                    eauRiviere.gameObject.SetActive(false);
                if (rideauCascade != null && rideauCascade.activeSelf)
                    rideauCascade.SetActive(false);
                if (cristalLit != null && !cristalLit.activeSelf)
                    cristalLit.SetActive(true);
                if (_flaques == null) CreerFlaquesResiduelles();
                if (_flaques != null && !_flaques.activeSelf)
                    _flaques.SetActive(true);
                return;
            }
            if (_flaques != null && _flaques.activeSelf)
                _flaques.SetActive(false);
            if (eauRiviere != null)
            {
                if (!eauRiviere.gameObject.activeSelf)
                    eauRiviere.gameObject.SetActive(true);
                var p = eauRiviere.position;
                if (Mathf.Abs(p.y) > 0.02f) { p.y = 0f;
                    eauRiviere.position = p; }
            }
            if (rideauCascade != null && !rideauCascade.activeSelf)
                rideauCascade.SetActive(true);
            if (cristalLit != null && cristalLit.activeSelf)
                cristalLit.SetActive(false);
            VerifierRepliEauMaison();
        }

        void VerifierRepliEauMaison()
        {
            if (eauRiviere == null || Detournee) return;
            Renderer surfaceStore = null;
            var eauMaison = new System.Collections.Generic.List<Renderer>();
            var ecumeMaison = new System.Collections.Generic.List<Renderer>();
            foreach (var rend in eauRiviere.GetComponentsInChildren<Renderer>(true))
            {
                if (rend == null) continue;
                if (rend.gameObject.name.StartsWith("Surface ShoreLine",
                        StringComparison.Ordinal))
                    surfaceStore = rend;
                else if (rend.gameObject.name.StartsWith("Eau rivière",
                             StringComparison.Ordinal))
                    eauMaison.Add(rend);
                else if (rend.gameObject.name.StartsWith("Ecume rive",
                             StringComparison.Ordinal))
                    ecumeMaison.Add(rend);
            }
            // Hauteurs reposées : ShoreLine sommets à 0, transform à
            // niveauNormal ; eau/écume maison sommets cuits à
            // niveauNormal (+0,025), transform à 0. Tout écart =
            // surface sous le lit ou double offset (ancien bug 0,64),
            // corrigé sur place.
            if (surfaceStore != null)
            {
                var lp = surfaceStore.transform.localPosition;
                if (Mathf.Abs(lp.y - niveauNormal) > 0.02f)
                {
                    Debug.LogWarning("[T2] Surface ShoreLine à y local " +
                        lp.y.ToString("F2") + " au lieu de " +
                        niveauNormal.ToString("F2") +
                        " : reposée au niveau de la rivière.");
                    lp.y = niveauNormal;
                    surfaceStore.transform.localPosition = lp;
                }
            }
            foreach (var rend in eauMaison)
            {
                var lp = rend.transform.localPosition;
                if (Mathf.Abs(lp.y) > 0.02f)
                { lp.y = 0f; rend.transform.localPosition = lp; }
            }
            foreach (var rend in ecumeMaison)
            {
                var lp = rend.transform.localPosition;
                if (Mathf.Abs(lp.y) > 0.02f)
                { lp.y = 0f; rend.transform.localPosition = lp; }
                if (!rend.gameObject.activeSelf)
                    rend.gameObject.SetActive(true);
                rend.enabled = true;
            }
            bool storeVisible = SurfaceStoreVisible(surfaceStore);
            foreach (var rend in eauMaison)
            {
                if (!storeVisible && !rend.gameObject.activeSelf)
                    rend.gameObject.SetActive(true);
                rend.enabled = !storeVisible;
            }
            if (!storeVisible && eauMaison.Count > 0 && !_repliSignale)
            {
                _repliSignale = true;
                Debug.LogWarning("[T2] Surface ShoreLine absente ou " +
                    "invisible, vanne normale : eau maison réactivée " +
                    "(repli automatique, jamais de rivière invisible).");
            }
            if (storeVisible) _repliSignale = false;
        }

        bool SurfaceStoreVisible(Renderer rend)
        {
            if (rend == null || !rend.gameObject.activeInHierarchy
                || !rend.enabled || rend.sharedMaterial == null
                || rend.sharedMaterial.shader == null
                || !rend.sharedMaterial.shader.isSupported)
                return false;
            var filtre = rend.GetComponent<MeshFilter>();
            if (filtre == null || filtre.sharedMesh == null) return false;
            var b = rend.bounds;
            if (b.size.x < 1f || b.size.z < 1f) return false;
            // Centre hors niveau = surface enterrée ou doublée.
            if (Mathf.Abs(b.center.y - niveauNormal) > 0.6f)
                return false;
            var mat = rend.sharedMaterial;
            if (mat.HasProperty("_BaseColor")
                && mat.GetColor("_BaseColor").a < 0.05f)
                return false;
            if (mat.HasProperty("_Color")
                && mat.GetColor("_Color").a < 0.05f)
                return false;
            return true;
        }

        // Flaques résiduelles du lit détourné : image/matériau d'eau
        // maison existants posés à plat dans les points bas (bassin
        // lit 0,10 -> 0,17 ; pont/gué sud lit -0,95/0,02 -> -0,80/
        // 0,09), berges contenues (demi-largeur <= 2,6 m < lit plat
        // 3,1 m). Le lit reste praticable et le cristal visible :
        // on lit « eau détournée », pas « rivière cassée ».
        void CreerFlaquesResiduelles()
        {
            if (_flaques != null || eauRiviere == null) return;
            Material source = null;
            foreach (var rend in eauRiviere
                         .GetComponentsInChildren<Renderer>(true))
                if (rend != null && rend.sharedMaterial != null
                    && rend.gameObject.name.StartsWith("Eau rivière",
                        StringComparison.Ordinal))
                { source = rend.sharedMaterial; break; }
            if (source == null) return;
            var mat = new Material(source)
            { name = source.name + " (flaques résiduelles vanne)" };
            mat.renderQueue = 3000;
            _flaques = new GameObject(
                "Flaques résiduelles lit détourné (vanne)");
            // z, y, largeur (x), longueur (z)
            var poses = new[]
            {
                new Vector4(32.7f, 0.17f, 5.2f, 3.0f),   // bassin
                new Vector4(8f, -0.80f, 4.4f, 2.4f),     // sous le pont
                new Vector4(-14f, 0.09f, 4.0f, 2.2f),    // gué
                new Vector4(-28f, -0.80f, 4.2f, 2.3f),   // aval sud
            };
            foreach (var pose in poses)
            {
                float axe = 33f + 3.5f * Mathf.Sin(pose.x * 0.045f);
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(go.GetComponent<Collider>());
                go.name = "Flaque résiduelle (eau maison, vanne)";
                go.transform.SetParent(_flaques.transform, false);
                go.transform.position = new Vector3(axe, pose.y, pose.x);
                go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                go.transform.localScale =
                    new Vector3(pose.z, pose.w, 1f);
                var rend = go.GetComponent<MeshRenderer>();
                rend.sharedMaterial = mat;
                rend.sortingOrder = -29;
                rend.shadowCastingMode =
                    UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = true;
            }
            _flaques.SetActive(Detournee);
        }

        // Le mesh ShoreLine cloné est plat (bornes Y d'épaisseur 0) :
        // les vagues Gerstner déplacent les sommets dans le shader,
        // hors bornes, et un AABB plat peut être culled en caméra
        // basse rasante. On épaissit les bornes de ±0,35 m en Y
        // (profondeur gué 0,30 m, vagues ~0,1 m : marge sûre, aucun
        // effet visuel). Idempotent.
        void AssurerBornesSurface()
        {
            if (eauRiviere == null) return;
            foreach (var filtre in eauRiviere
                         .GetComponentsInChildren<MeshFilter>(true))
            {
                if (filtre == null || filtre.sharedMesh == null) continue;
                if (!filtre.gameObject.name.StartsWith("Surface ShoreLine",
                        StringComparison.Ordinal)) continue;
                var bornes = filtre.sharedMesh.bounds;
                if (bornes.extents.y >= 0.35f) continue;
                bornes.extents = new Vector3(bornes.extents.x, 0.35f,
                                             bornes.extents.z);
                filtre.sharedMesh.bounds = bornes;
            }
        }
    }
}
