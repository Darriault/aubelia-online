using UnityEngine;
using Aubelia.Personnage;

namespace Aubelia.Physique
{
    /// <summary>
    /// Terrain d'essai PHYSIQUE (scene PhysiquePrototype, autonome) :
    /// mare a nager avec berge en pente, lac de glace qui glisse, braises
    /// qui brulent, lave qui fait bondir, boue/sable/neige qui ralentissent,
    /// couloir de vent qui pousse (surtout en sautant), plateformes a sauter.
    /// Le gobelin a le meme moteur physique : il glisse sur la glace en
    /// poursuivant le joueur et brule s'il traverse le feu.
    /// Visuel = blocs de test colores etiquetes (pas l'art final Aubelia,
    /// qui viendra en images comme toujours).
    /// Controles : WASD marcher, Shift courir (endurance), Espace sauter /
    /// remonter en nageant, C plonger, clic/F attaque, 1-4 sorts, Tab cible.
    /// </summary>
    public class PhysiqueBootstrap : MonoBehaviour
    {
        PlayerController _player;
        MonsterController _gobelin;

        void Start()
        {
            BuildLight();
            var cam = BuildCamera();
            BuildTerrain();
            _player = BuildPlayer(new Vector3(0f, 0.2f, -2f));
            BuildNpc(new Vector3(-5f, 0f, 3.5f));
            _gobelin = BuildGobelin(new Vector3(13.5f, 0.2f, -1.5f));
            _gobelin.target = _player.transform;
            _player.SetTarget(_gobelin);
            cam.GetComponent<CameraRig>().target = _player.transform;
        }

        // ------------------------------------------------------------------
        void BuildTerrain()
        {
            var herbe = new Color(0.42f, 0.62f, 0.30f);
            var herbeTex = Resources.Load<Sprite>("AubeliaPerso/sol_herbe");
            // Sol d'herbe en pieces autour de la mare (trou x[-17,-8] z[-4,5]).
            Bloc("HerbeEst", new Vector3(6f, -0.5f, 0f), new Vector3(28f, 1f, 28f),
                 herbe, TypeSurface.Herbe, herbeTex);
            Bloc("HerbeOuest", new Vector3(-18.5f, -0.5f, 0f), new Vector3(3f, 1f, 28f),
                 herbe, TypeSurface.Herbe, herbeTex);
            Bloc("HerbeSudMare", new Vector3(-12.5f, -0.5f, -9f), new Vector3(9f, 1f, 10f),
                 herbe, TypeSurface.Herbe, herbeTex);
            Bloc("HerbeNordMare", new Vector3(-12.5f, -0.5f, 9.5f), new Vector3(9f, 1f, 9f),
                 herbe, TypeSurface.Herbe, herbeTex);

            // --- Mare : fond en terre, berge en pente, eau profonde au centre ---
            Bloc("FondMare", new Vector3(-12.5f, -2.2f, 0.5f), new Vector3(9f, 1f, 9f),
                 new Color(0.45f, 0.36f, 0.24f), TypeSurface.Terre);
            var berge = Bloc("BergeMare", new Vector3(-9.5f, -0.95f, 0.5f),
                             new Vector3(3.6f, 0.3f, 4.5f),
                             new Color(0.55f, 0.44f, 0.28f), TypeSurface.Terre);
            berge.transform.rotation = Quaternion.Euler(0f, 0f, 28f);
            var eau = GameObject.CreatePrimitive(PrimitiveType.Plane);
            eau.name = "SurfaceEau"; Destroy(eau.GetComponent<Collider>());
            eau.transform.position = new Vector3(-12.5f, -0.3f, 0.5f);
            eau.transform.localScale = new Vector3(0.9f, 1f, 0.9f);
            eau.GetComponent<MeshRenderer>().material =
                Mat(new Color(0.25f, 0.55f, 0.75f, 0.72f), transparent: true);
            ZoneSurface.Creer("ZoneMare", TypeSurface.EauProfonde,
                              new Vector3(-12.5f, -0.9f, 0.5f), new Vector3(9f, 1.8f, 9f),
                              niveauEau: -0.3f, courant: new Vector3(0.45f, 0f, 0.15f));
            Etiquette("MARE - nage (Espace remonte, C plonge)", new Vector3(-12.5f, 1.1f, 5.6f));

            // --- Glace : on glisse, elan conserve ---
            var glace = Bloc("LacGlace", new Vector3(13.5f, -0.47f, -1.5f),
                             new Vector3(9f, 1f, 9f),
                             new Color(0.78f, 0.90f, 0.97f), TypeSurface.Glace);
            glace.GetComponent<MeshRenderer>().material.SetFloat("_Smoothness", 0.9f);
            Etiquette("GLACE - ca glisse !", new Vector3(13.5f, 1.1f, 3.6f));

            // --- Feu (braises) + lave ---
            Bloc("Braises", new Vector3(0f, -0.47f, 10f), new Vector3(6f, 1f, 4f),
                 new Color(0.22f, 0.16f, 0.13f), TypeSurface.Feu);
            ZoneSurface.Creer("ZoneFeu", TypeSurface.Feu,
                              new Vector3(0f, 0.4f, 10f), new Vector3(6f, 0.9f, 4f));
            BraisesVisuelles(new Vector3(0f, 0.05f, 10f), new Vector3(5.6f, 0f, 3.6f), 42);
            FlammesStatiques(new Vector3(0f, 0.15f, 10f), new Vector3(5.4f, 0.2f, 3.4f));
            Etiquette("FEU - ca brule (l'eau eteint)", new Vector3(0f, 1.6f, 12.6f));

            var lave = Bloc("Lave", new Vector3(6.7f, -0.47f, 10f), new Vector3(3.4f, 1f, 4f),
                            new Color(0.95f, 0.35f, 0.08f), TypeSurface.Lave);
            lave.GetComponent<MeshRenderer>().material.SetColor("_EmissionColor",
                new Color(1f, 0.32f, 0.05f) * 1.6f);
            lave.GetComponent<MeshRenderer>().material.EnableKeyword("_EMISSION");
            ZoneSurface.Creer("ZoneLave", TypeSurface.Lave,
                              new Vector3(6.7f, 0.4f, 10f), new Vector3(3.4f, 0.9f, 4f));
            Etiquette("LAVE !!", new Vector3(6.7f, 1.6f, 12.6f));

            // --- Boue / neige / sable : lents, bottes enfoncees ---
            Bloc("Boue", new Vector3(-12.5f, -0.48f, -9.5f), new Vector3(7f, 1f, 5f),
                 new Color(0.38f, 0.29f, 0.18f), TypeSurface.Boue);
            Etiquette("BOUE - lent, saut reduit", new Vector3(-12.5f, 1.1f, -6.4f));
            Bloc("Neige", new Vector3(-4.5f, -0.48f, -10f), new Vector3(5f, 1f, 4f),
                 new Color(0.93f, 0.96f, 1f), TypeSurface.Neige);
            Etiquette("NEIGE", new Vector3(-4.5f, 1.1f, -7.4f));
            Bloc("Sable", new Vector3(13.5f, -0.48f, -10f), new Vector3(7f, 1f, 4f),
                 new Color(0.88f, 0.78f, 0.52f), TypeSurface.Sable);
            Etiquette("SABLE", new Vector3(13.5f, 1.1f, -7.4f));

            // --- Couloir de vent (pousse vers l'est, fort en l'air) ---
            ZoneSurface.Creer("ZoneVent", TypeSurface.Herbe,
                              new Vector3(-15f, 1.6f, 10f), new Vector3(8f, 3.2f, 6f),
                              vent: new Vector3(8.5f, 0f, 0f));
            StriesVent(new Vector3(-18.6f, 1.1f, 10f));
            Etiquette("VENT -> (saute dedans !)", new Vector3(-15f, 2.2f, 13.4f));

            // --- Plateformes a sauter (escalier + trou) ---
            var pierre = new Color(0.62f, 0.60f, 0.55f);
            Bloc("Marche1", new Vector3(0f, 0.3f, -9f), new Vector3(2.2f, 0.6f, 2.2f), pierre, TypeSurface.Pierre);
            Bloc("Marche2", new Vector3(2.6f, 0.6f, -9f), new Vector3(2.2f, 1.2f, 2.2f), pierre, TypeSurface.Pierre);
            Bloc("Plateforme", new Vector3(5.2f, 0.9f, -9f), new Vector3(2.2f, 1.8f, 2.2f), pierre, TypeSurface.Pierre);
            Bloc("Plateforme2", new Vector3(8.8f, 0.9f, -9f), new Vector3(2.4f, 1.8f, 2.4f), pierre, TypeSurface.Pierre);
            Etiquette("SAUT (Espace) - enchainement", new Vector3(4.4f, 2.9f, -9f));

            // Haies de bordure (collisions reelles, on ne sort pas du terrain).
            var haie = new Color(0.20f, 0.38f, 0.18f);
            Bloc("HaieNord", new Vector3(0f, 1.1f, 14.3f), new Vector3(41f, 2.2f, 0.8f), haie, TypeSurface.Herbe);
            Bloc("HaieSud", new Vector3(0f, 1.1f, -14.3f), new Vector3(41f, 2.2f, 0.8f), haie, TypeSurface.Herbe);
            Bloc("HaieEst", new Vector3(20.3f, 1.1f, 0f), new Vector3(0.8f, 2.2f, 29f), haie, TypeSurface.Herbe);
            Bloc("HaieOuest", new Vector3(-20.3f, 1.1f, 0f), new Vector3(0.8f, 2.2f, 29f), haie, TypeSurface.Herbe);
        }

        // ------------------------------------------------------------------
        GameObject Bloc(string nom, Vector3 centre, Vector3 taille, Color couleur,
                        TypeSurface surface, Sprite texture = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nom;
            go.transform.position = centre;
            go.transform.localScale = taille;
            var mat = Mat(couleur);
            if (texture) { mat.mainTexture = texture.texture; mat.color = new Color(1f, 0.98f, 0.90f); }
            go.GetComponent<MeshRenderer>().material = mat;
            go.AddComponent<SurfaceAuSol>().type = surface;
            return go;
        }

        static Material Mat(Color c, bool transparent = false)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Lit")
                                 ?? Shader.Find("Standard"));
            m.color = c;
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetInt("_ZWrite", 0);
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            return m;
        }

        void Etiquette(string texte, Vector3 pos)
        {
            var go = new GameObject("Etiquette " + texte);
            go.transform.position = pos;
            go.AddComponent<BillboardYaw>();
            var tm = go.AddComponent<TextMesh>();
            tm.text = texte; tm.fontSize = 44; tm.characterSize = 0.042f;
            tm.anchor = TextAnchor.MiddleCenter; tm.fontStyle = FontStyle.Bold;
            tm.color = new Color(1f, 0.96f, 0.88f); // creme doux, jamais noir sur blanc
        }

        void BraisesVisuelles(Vector3 centre, Vector3 etendue, int nombre)
        {
            var mat = Mat(new Color(1f, 0.42f, 0.10f));
            mat.SetColor("_EmissionColor", new Color(1f, 0.35f, 0.06f) * 1.8f);
            mat.EnableKeyword("_EMISSION");
            var rng = new System.Random(1234);
            for (int i = 0; i < nombre; i++)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.name = "Braise"; Destroy(s.GetComponent<Collider>());
                float x = centre.x + ((float)rng.NextDouble() - 0.5f) * etendue.x;
                float z = centre.z + ((float)rng.NextDouble() - 0.5f) * etendue.z;
                float r = 0.10f + (float)rng.NextDouble() * 0.16f;
                s.transform.position = new Vector3(x, centre.y, z);
                s.transform.localScale = new Vector3(r, r * 0.55f, r);
                s.GetComponent<MeshRenderer>().material = mat;
            }
        }

        void FlammesStatiques(Vector3 centre, Vector3 etendue)
        {
            var go = new GameObject("FlammesBraises");
            go.transform.position = centre;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 0.7f; main.startSize = 0.34f; main.startSpeed = 1.5f;
            main.startColor = new Color(1f, 0.5f, 0.15f, 0.75f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission; emission.rateOverTime = 55f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = etendue;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(
                Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Sprites/Default")) { color = new Color(1f, 0.5f, 0.15f, 0.75f) };
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void StriesVent(Vector3 depart)
        {
            var go = new GameObject("StriesVent");
            go.transform.position = depart;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 1.1f; main.startSize = 0.09f; main.startSpeed = 0f;
            main.startColor = new Color(0.95f, 0.98f, 1f, 0.55f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission; emission.rateOverTime = 36f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(0.4f, 2.0f, 5.4f);
            var vel = ps.velocityOverLifetime; vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(7.5f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = new Material(
                Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Sprites/Default")) { color = new Color(0.95f, 0.98f, 1f, 0.55f) };
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------------
        PlayerController BuildPlayer(Vector3 pos)
        {
            var go = new GameObject("Joueur");
            go.transform.position = pos;
            var anim = go.AddComponent<DirectionalSpriteAnimator>();
            anim.Init("joueur", 1.8f);
            go.AddComponent<MoteurPhysiquePersonnage>();
            go.AddComponent<EffetsElementaires>();
            return go.AddComponent<PlayerController>();
        }

        void BuildNpc(Vector3 pos)
        {
            var go = new GameObject("Aubergiste (ancre style)");
            go.transform.position = pos;
            var anim = go.AddComponent<DirectionalSpriteAnimator>();
            anim.Init("aubergiste", 1.8f);
            anim.SetFacing(Facing.Face);
            var label = SpellFx.CastName(go.transform, "Aubergiste");
            label.transform.localPosition = new Vector3(0f, 2.15f, 0f);
        }

        MonsterController BuildGobelin(Vector3 pos)
        {
            var go = new GameObject("Gobelin ramasseur");
            go.transform.position = pos;
            var anim = go.AddComponent<DirectionalSpriteAnimator>();
            anim.Init("gobelin", 1.35f, 93f); anim.walkFps = 6f;
            go.AddComponent<MoteurPhysiquePersonnage>(); // meme physique que le joueur
            var m = go.AddComponent<MonsterController>();
            m.Init("Gobelin ramasseur", 1.35f, 95);
            return m;
        }

        void BuildLight()
        {
            var go = new GameObject("Soleil");
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional; l.intensity = 1.15f;
            l.color = new Color(1f, 0.93f, 0.80f);
            go.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            RenderSettings.ambientLight = new Color(0.55f, 0.58f, 0.52f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.62f, 0.78f, 0.72f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 30f; RenderSettings.fogEndDistance = 65f;
        }

        Camera BuildCamera()
        {
            var go = new GameObject("Main Camera"); go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 20f; // FOV valide Aubelia, ne pas rouvrir
            cam.backgroundColor = new Color(0.62f, 0.78f, 0.72f);
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 140f;
            go.AddComponent<AudioListener>();
            var rig = go.AddComponent<CameraRig>();
            rig.distance = 19f; rig.pitchDeg = 43f;
            return cam;
        }

        // ------------------------------------------------------------------
        void OnGUI()
        {
            if (_player == null) return;
            var moteur = _player.Moteur;
            var bg = new GUIStyle(GUI.skin.box);
            bg.normal.background = MakeTex(new Color(0.16f, 0.12f, 0.09f, 0.85f));
            var label = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            label.normal.textColor = new Color(1f, 0.96f, 0.88f);
            GUI.Box(new Rect(14, 14, 470, 168), "", bg);

            string etat = moteur.Etat == EtatPersonnage.EnLAir ? "EN L'AIR"
                        : moteur.Etat == EtatPersonnage.Nage ? "NAGE"
                        : moteur.Etat == EtatPersonnage.SousLEau ? "SOUS L'EAU"
                        : moteur.Etat == EtatPersonnage.Patauge ? "PATAUGE"
                        : moteur.Glisse ? "GLISSE" : moteur.Court ? "COURSE" : "au sol";
            string extra = (_player.Effets.Brule ? "  BRULE !" : "")
                         + (_player.Effets.Mouille ? "  mouille" : "")
                         + (_player.Effets.Froid > 0.25f ? "  engourdi (froid)" : "")
                         + (moteur.Endurance.Epuise ? "  EPUISE" : "");
            GUI.Label(new Rect(28, 20, 450, 92),
                $"Aubelia — terrain d'essai physique\n" +
                $"PV {_player.Hp}/{_player.maxHp}    {etat} sur {Surfaces.NomFr(moteur.Surface)}" +
                $"    {moteur.VitesseHorizontale:0.0} m/s{extra}\n" +
                "WASD marcher - Shift courir - Espace sauter/remonter\n" +
                "C plonger - clic/F attaque - 1-4 sorts - Tab cible", label);

            // Barre d'endurance (or adouci Aubelia, rouge doux si epuise).
            Barre(new Rect(28, 118, 300, 14), moteur.Endurance.Fraction,
                  moteur.Endurance.Epuise ? new Color(0.85f, 0.42f, 0.32f)
                                          : new Color(0.88f, 0.72f, 0.38f),
                  "Endurance");
            if (moteur.Oxygene < moteur.oxygeneMax - 0.5f)
                Barre(new Rect(28, 140, 300, 14), moteur.Oxygene / moteur.oxygeneMax,
                      new Color(0.45f, 0.72f, 0.92f), "Oxygene");
        }

        void Barre(Rect rect, float fraction, Color couleur, string nom)
        {
            GUI.Box(rect, "", new GUIStyle(GUI.skin.box)
                { normal = { background = MakeTex(new Color(0.10f, 0.08f, 0.06f, 0.9f)) } });
            var fill = new Rect(rect.x + 2, rect.y + 2,
                                (rect.width - 4) * Mathf.Clamp01(fraction), rect.height - 4);
            GUI.Box(fill, "", new GUIStyle(GUI.skin.box)
                { normal = { background = MakeTex(couleur) } });
            var style = new GUIStyle(GUI.skin.label) { fontSize = 12 };
            style.normal.textColor = new Color(1f, 0.96f, 0.88f);
            GUI.Label(new Rect(rect.x + rect.width + 10, rect.y - 2, 120, 18), nom, style);
        }

        static readonly System.Collections.Generic.Dictionary<Color, Texture2D> _texCache =
            new System.Collections.Generic.Dictionary<Color, Texture2D>();
        static Texture2D MakeTex(Color c)
        {
            if (_texCache.TryGetValue(c, out var t)) return t;
            t = new Texture2D(1, 1); t.SetPixel(0, 0, c); t.Apply();
            _texCache[c] = t; return t;
        }
    }
}
