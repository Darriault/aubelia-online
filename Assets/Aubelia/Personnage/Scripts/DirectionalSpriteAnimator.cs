
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.Personnage
{
    public enum Facing { Face, Dos, ProfilEst, ProfilOuest }

    /// <summary>
    /// Sprite vertical plante dans le sol (jamais penche/deforme par la camera):
    /// seul le yaw suit la camera, le pivot est aux pieds.
    /// Frames chargees depuis Resources/AubeliaPerso/&lt;dossier&gt;/ (idle_/marche_/attaque_).
    /// </summary>
    public class DirectionalSpriteAnimator : MonoBehaviour
    {
        public string folder = "joueur";       // joueur, aubergiste, slime, gobelin
        public float heightUnits = 1.8f;        // hauteur monde du personnage
        // Posé en éditeur (corps PNJ statiques, ex. paliers Mines T3) :
        // Init(folder, heightUnits) dès Awake, sinon _ready non
        // sérialisé = sprite invisible en Play. Faux par défaut :
        // les poses runtime appellent Init() elles-mêmes, inchangées.
        public bool initialiserAuReveil;
        public float walkFps = 10f;
        static Camera _camPartagee; // PERF 2026-12-16 : Camera.main partagée entre acteurs, rafraîchie si détruite
        public Facing Facing { get; private set; } = Facing.Face;
        public bool Moving;
        public bool Attacking { get; private set; }

        // --- Etat physique (pose par le controleur, pilote l'animation) ---
        public float VitesseHorizontale;   // m/s reels : cadence de pas proportionnelle
        public float VitesseVerticale;     // >0 montee du saut, <0 chute
        public bool EnLAir;
        public bool Nage;
        public bool Glisse;
        public float Enfoncement;          // boue/neige : bottes enfoncees (m)
        public float HauteurAuDessusSol;   // ombre de contact qui retrecit en l'air
        // Correction de marge transparente du canvas sprite (m) :
        // négative quand les bottes flottent au-dessus du pivot.
        // Le corps sculpté, ancré par bounds, n'est pas touché.
        public float DecalageVerticalSprite;

        // --- Etat de presentation 3D (2026-12-16) ---
        // Le sprite reste le repli et la source physique ; ces signaux
        // permettent au corps sculpte de jouer les vrais clips UAL
        // (incantation/sort/touche/mort/roulade) sans coupler le
        // gameplay a PresentationSculptee. Compteurs plutot que
        // triggers Unity : aucun evenement perdu si le prefab bascule
        // sprite<->sculpte dans la meme frame.
        public bool Incantation;
        public float IncantationJusqua;
        public bool EnIncantationPresentation =>
            Incantation || Time.time < IncantationJusqua;
        public bool Mort;
        public int CompteurSort { get; private set; }
        public int CompteurTouche { get; private set; }
        public int CompteurEsquive { get; private set; }
        public void JouerSort() => CompteurSort++;
        public void JouerTouche() => CompteurTouche++;
        public void JouerEsquive() => CompteurEsquive++;
        public void DefinirIncantation(bool actif) => Incantation = actif;
        public void DefinirIncantationDuree(float duree) =>
            IncantationJusqua = Mathf.Max(IncantationJusqua,
                                          Time.time + Mathf.Max(0f, duree));
        public void TerminerIncantation()
        { Incantation = false; IncantationJusqua = 0f; }
        public void DefinirMort(bool mort) => Mort = mort;

        SpriteRenderer _sr;
        Transform _shadow; Material _shadowMat; float _bobT;
        readonly Dictionary<string, Sprite[]> _cache = new Dictionary<string, Sprite[]>();
        float _t; int _frame; float _attackT; System.Action _onStrike;

        static string DirName(Facing f) => f switch {
            Facing.Face => "face", Facing.Dos => "dos",
            Facing.ProfilEst => "profil-est", _ => "profil-ouest" };

        bool _ready;
        // bodyPx = hauteur reelle du corps dans le canvas (joueur 127, slime 68, gobelin 93):
        // height = hauteur monde du CORPS, pour que torse/PV/nom tombent juste.
        public void Init(string folderName, float height, float bodyPx = 127f)
        { folder = folderName; heightUnits = height; _cache.Clear(); _ready = true;
          if (_sr) { _sr.transform.localScale = Vector3.one * (height * 128f / bodyPx);
                     SetSpriteIdle(); } }

        void Awake()
        {
            var go = new GameObject("Sprite");
            go.transform.SetParent(transform, false);
            _sr = go.AddComponent<SpriteRenderer>();
            // Les disques/plaques de sol transparents (place pavée,
            // transitions alpha) sont triés avant les personnages :
            // sans cet ordre, un disque dont le centre est plus proche
            // de la caméra se redessine par-dessus le corps d'un PNJ
            // placé derrière son centre (tête seule visible, Dave
            // 2026-12-15). Le test de profondeur contre le décor
            // opaque continue de masquer ce qui est vraiment derrière.
            _sr.sortingOrder = 10;
            _sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Canvas 256px, PPU 128 => 2 unites; on scale pour heightUnits reelles (~127px de corps).
            go.transform.localScale = Vector3.one * heightUnits;
            AddContactShadow();
            if (initialiserAuReveil && !string.IsNullOrEmpty(folder))
                Init(folder, heightUnits);
        }

        void AddContactShadow()
        {
            // Ombre de contact douce au sol (ellipse plate, jamais un tas noir).
            var sh = GameObject.CreatePrimitive(PrimitiveType.Quad);
            sh.name = "OmbreContact"; Destroy(sh.GetComponent<Collider>());
            sh.transform.SetParent(transform, false);
            sh.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            sh.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            sh.transform.localScale = new Vector3(0.85f, 0.32f, 1f);
            var m = new Material(Shader.Find("Sprites/Default"));
            m.color = new Color(0.12f, 0.10f, 0.06f, 0.30f);
            var doux = Resources.Load<Sprite>("AubeliaPerso/fx/particule_douce");
            if (doux) m.mainTexture = doux.texture; // ellipse douce, pas un rectangle
            var renduOmbre = sh.GetComponent<MeshRenderer>();
            renduOmbre.material = m;
            // Au-dessus des plaques de sol transparentes (-20), sous le
            // sprite du personnage (10) : jamais recouverte par le sol,
            // jamais par-dessus les bottes.
            renduOmbre.sortingOrder = 9;
            _shadow = sh.transform; _shadowMat = m;
        }

        Sprite[] Frames(string kind)
        {
            string key = kind + "_" + DirName(Facing);
            if (_cache.TryGetValue(key, out var arr)) return arr;
            var list = new List<Sprite>();
            if (kind == "idle")
            {
                var s = Resources.Load<Sprite>($"AubeliaPerso/{folder}/idle_{DirName(Facing)}")
                     ?? Resources.Load<Sprite>($"AubeliaPerso/{folder}/idle_face");
                if (s) list.Add(s);
            }
            else if (kind == "marche")
            {
                for (int i = 1; i <= 8; i++)
                {
                    var s = Resources.Load<Sprite>($"AubeliaPerso/{folder}/marche_{DirName(Facing)}_{i}");
                    if (s) list.Add(s);
                }
            }
            else // attaque: anticipation -> frappe -> recuperation
            {
                foreach (var ph in new[] { "anticipation", "frappe", "recuperation" })
                {
                    var s = Resources.Load<Sprite>($"AubeliaPerso/{folder}/attaque_{DirName(Facing)}_{ph}");
                    if (s) list.Add(s);
                }
            }
            arr = list.ToArray(); _cache[key] = arr; return arr;
        }

        void SetSprite(Sprite s) { if (s) _sr.sprite = s; }
        void SetSpriteIdle()
        {
            var fr = Frames("idle");
            if (fr.Length > 0) SetSprite(fr[0]);
        }
        public void SetFacing(Facing f) { if (f != Facing) { Facing = f; _frame = 0; } }
        public void FaceTowards(Vector3 worldDir)
        {
            if (worldDir.sqrMagnitude < 0.001f) return;
            if (Mathf.Abs(worldDir.x) > Mathf.Abs(worldDir.z))
                SetFacing(worldDir.x > 0 ? Facing.ProfilEst : Facing.ProfilOuest);
            else
                SetFacing(worldDir.z > 0 ? Facing.Dos : Facing.Face);
        }
        public void Flash(Color c) { _sr.color = c; }
        public void ResetTint() { _sr.color = Color.white; }

        /// <summary>Attaque arme: anticipation/frappe/recuperation. onStrike = instant de la frappe.</summary>
        public void PlayAttack(System.Action onStrike)
        {
            if (Attacking) return;
            Attacking = true; _attackT = 0f; _onStrike = onStrike;
        }

        void LateUpdate()
        {
            if (!_ready) return;
            // Billboard yaw seulement: le sprite reste debout a la verticale.
            // Inclinaison legere selon l'action (jamais de deformation de l'art) :
            // course penche en avant, glisse sur glace en arriere, nage a plat,
            // montee du saut en avant / chute en arriere.
            _bobT += Time.deltaTime;
            float pitch = 0f, sink = -Enfoncement + DecalageVerticalSprite;
            if (Nage)
            {
                pitch = 24f;
                sink = -0.52f + Mathf.Sin(_bobT * 3.2f) * 0.05f; // flotte, torse emerge
            }
            else if (EnLAir)
                pitch = VitesseVerticale > 0.5f ? 7f : -6f;
            else if (Glisse)
                pitch = -9f;
            else if (Moving)
                pitch = Mathf.Clamp(VitesseHorizontale * 1.1f, 0f, 8f); // course = penche
            if (!_camPartagee) _camPartagee = Camera.main;
            var cam = _camPartagee;
            if (cam)
            {
                var fwd = cam.transform.forward; fwd.y = 0f;
                if (fwd.sqrMagnitude > 0.001f)
                    _sr.transform.rotation = Quaternion.LookRotation(fwd.normalized)
                                             * Quaternion.Euler(pitch, 0f, 0f);
            }
            _sr.transform.localPosition = new Vector3(0f, sink, 0f);
            // Ombre de contact : retrecit et palit quand on est en l'air,
            // disparait sous l'eau (le personnage nage, pas d'ombre au fond).
            if (_shadow)
            {
                float k = Nage ? 0f : Mathf.Clamp01(1f - HauteurAuDessusSol * 0.22f);
                _shadow.localScale = new Vector3(0.85f * (0.55f + 0.45f * k), 0.32f * (0.55f + 0.45f * k), 1f);
                _shadow.localPosition = new Vector3(0f, 0.02f - HauteurAuDessusSol, 0f);
                _shadowMat.color = new Color(0.12f, 0.10f, 0.06f, 0.30f * k);
            }
            if (Attacking)
            {
                var fr = Frames("attaque");
                _attackT += Time.deltaTime;
                int idx = _attackT < 0.14f ? 0 : _attackT < 0.30f ? 1 : 2;
                if (fr.Length > idx) SetSprite(fr[idx]);
                if (_attackT >= 0.16f && _onStrike != null) { var cb = _onStrike; _onStrike = null; cb(); }
                if (_attackT >= 0.48f) { Attacking = false; SetSpriteIdle(); }
                return;
            }
            if (EnLAir && !Nage)
            {
                // Saut/chute : pose figee jambes en mouvement (frame de marche),
                // l'inclinaison ci-dessus raconte montee vs chute.
                var fr = Frames("marche");
                if (fr.Length > 2) SetSprite(fr[VitesseVerticale > 0f ? 1 : 5 % fr.Length]);
                else SetSpriteIdle();
            }
            else if (Moving || Nage)
            {
                var fr = Frames("marche");
                if (fr.Length > 0)
                {
                    // Cadence proportionnelle a la vitesse reelle : marche lente,
                    // course rapide, nage lente et ample. Pieds synchronises au sol.
                    float fps = Nage ? 5.5f
                              : VitesseHorizontale > 0.1f
                                  ? Mathf.Clamp(3.5f + VitesseHorizontale * 1.9f, 5f, 17f)
                                  : walkFps;
                    _t += Time.deltaTime * fps;
                    _frame = (int)_t % fr.Length;
                    SetSprite(fr[_frame]);
                }
            }
            else SetSpriteIdle();
        }
    }
}
