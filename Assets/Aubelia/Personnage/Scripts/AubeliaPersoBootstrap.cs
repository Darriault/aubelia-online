
using UnityEngine;
using UnityEngine.InputSystem;
using Aubelia.Physique;

namespace Aubelia.Personnage
{
    /// <summary>
    /// Scene CombatPrototype autonome: sol herbe, camera FOV 20 / inclinaison 43 deg
    /// (correctif anti-etirement valide), joueur homme-1 (ancre aubergiste),
    /// aubergiste temoin, slime + gobelin. Ne touche pas a la scene ville.
    /// Controles: WASD marcher, Shift courir, Espace sauter, Tab cibler, clic/F attaque,
    /// 1 Frappe franche, 2 Enduction de braise (projectile arme->torse),
    /// 3 Pluie de fleches (zone au sol sous la souris), 4 Petit soin.
    /// </summary>
    public class AubeliaPersoBootstrap : MonoBehaviour
    {
        PlayerController _player;
        MonsterController[] _monsters;
        int _targetIdx = -1;

        void Start()
        {
            BuildGround(); BuildLight(); var cam = BuildCamera();
            _player = BuildPlayer();
            BuildNpc("aubergiste", new Vector3(-4.5f, 0f, 2.5f), 1.8f);
            var slime = BuildMonster("slime", "Slime de seve", new Vector3(3.2f, 0f, 1.5f), 0.85f, 60, 68f);
            var gob = BuildMonster("gobelin", "Gobelin ramasseur", new Vector3(6.5f, 0f, -2.5f), 1.35f, 95, 93f);
            _monsters = new[] { slime, gob };
            foreach (var m in _monsters) m.target = _player.transform;
            cam.GetComponent<CameraRig>().target = _player.transform;
            // Vrais sons libres de droits : musique exploration + nappes vent/oiseaux.
            Aubelia.Audio.AubeliaAudio.SetMusic(Aubelia.Audio.MusicState.Exploration);
            SelectNextTarget();
        }

        void Update()
        {
            if (EntreesAubelia.Appuyee(Key.Tab)) SelectNextTarget();
        }

        void SelectNextTarget()
        {
            for (int i = 0; i < _monsters.Length; i++)
            {
                _targetIdx = (_targetIdx + 1) % _monsters.Length;
                if (_monsters[_targetIdx].Alive) { _player.SetTarget(_monsters[_targetIdx]); return; }
            }
        }

        void BuildGround()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "SolHerbe"; Destroy(ground.GetComponent<Collider>());
            ground.transform.localScale = new Vector3(4f, 1f, 3f); // 40 x 30 unites
            var tex = Resources.Load<Sprite>("AubeliaPerso/sol_herbe");
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")
                        ?? Shader.Find("Standard"));
            // Tuile miroir 512 sans couture.
            if (tex) { mat.mainTexture = tex.texture; mat.mainTextureScale = new Vector2(7f, 5.5f); }
            mat.color = new Color(1f, 0.98f, 0.90f); // lumiere chaude
            ground.GetComponent<MeshRenderer>().material = mat;
            // Sol physique : le joueur a maintenant gravite/saut/course/nage.
            var solPhysique = new GameObject("SolPhysique");
            var col = solPhysique.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, -0.5f, 0f);
            col.size = new Vector3(40f, 1f, 30f);
            solPhysique.AddComponent<SurfaceAuSol>().type = TypeSurface.Herbe;
        }

        void BuildLight()
        {
            var go = new GameObject("Soleil");
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional; l.intensity = 1.15f;
            l.color = new Color(1f, 0.93f, 0.80f);
            go.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.52f);
            var camBg = new Color(0.62f, 0.78f, 0.72f);
            RenderSettings.fog = true; RenderSettings.fogColor = camBg;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 28f; RenderSettings.fogEndDistance = 60f;
        }

        Camera BuildCamera()
        {
            var go = new GameObject("Main Camera"); go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 20f; // FOV valide Aubelia, ne pas rouvrir
            cam.backgroundColor = new Color(0.62f, 0.78f, 0.72f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 120f;
            go.AddComponent<AudioListener>();
            go.AddComponent<CameraRig>();
            return cam;
        }

        PlayerController BuildPlayer()
        {
            var go = new GameObject("Joueur");
            go.transform.position = new Vector3(0f, 0.2f, 0f);
            var anim = go.AddComponent<DirectionalSpriteAnimator>();
            anim.Init("joueur", 1.8f);
            return go.AddComponent<PlayerController>();
        }

        void BuildNpc(string folder, Vector3 pos, float height)
        {
            var go = new GameObject("Aubergiste (ancre style)");
            go.transform.position = pos;
            var anim = go.AddComponent<DirectionalSpriteAnimator>();
            anim.Init(folder, height);
            anim.SetFacing(Facing.Face);
            var label = SpellFx.CastName(go.transform, "Aubergiste");
            label.transform.localPosition = new Vector3(0f, height + 0.35f, 0f);
        }

        MonsterController BuildMonster(string folder, string name, Vector3 pos, float height, int hp, float bodyPx)
        {
            var go = new GameObject(name); go.transform.position = pos;
            var anim = go.AddComponent<DirectionalSpriteAnimator>();
            anim.Init(folder, height, bodyPx); anim.walkFps = 6f;
            var m = go.AddComponent<MonsterController>();
            m.Init(name, height, hp);
            return m;
        }

        void OnGUI()
        {
            // Interface contraste doux: charbon chaud brun translucide, texte creme.
            var bg = new GUIStyle(GUI.skin.box);
            bg.normal.background = MakeTex(new Color(0.16f, 0.12f, 0.09f, 0.82f));
            var label = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            label.normal.textColor = new Color(1f, 0.96f, 0.88f);
            GUI.Box(new Rect(14, 14, 430, 118), "", bg);
            string cible = _player && _player.CurrentTarget
                ? $"{_player.CurrentTarget.displayName}  {_player.CurrentTarget.Hp}/{_player.CurrentTarget.maxHp} PV"
                : "aucune";
            GUI.Label(new Rect(28, 22, 410, 104),
                $"Aubelia — prototype personnage/combat\n" +
                $"PV {_player.Hp}/{_player.maxHp}    Cible (Tab): {cible}\n" +
                "WASD: marcher   Shift: courir   Espace: sauter   clic/F: attaque\n" +
                "1 Frappe franche   2 Braise (arme -> torse)\n" +
                "3 Pluie de fleches (zone souris)   4 Petit soin", label);
        }

        static Texture2D MakeTex(Color c)
        {
            var t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply(); return t;
        }
    }
}
