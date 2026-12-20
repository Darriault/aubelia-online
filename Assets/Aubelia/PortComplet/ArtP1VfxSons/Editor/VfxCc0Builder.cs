// Aubelia - prefabs VFX CC0 Kenney + Cethiel (2026-12-16).
// Menu : Aubelia > Port complet > VFX CC0 Construire prefabs
// Aucun design par code : l'art vient des textures CC0 deposees
// dans ParticulesCC0/ (Kenney Particle Pack 1.1 CC0, effets
// Cethiel OpenGameArt CC0 assembles en planches). Le code ne fait
// que placement, duree, emission et securite, comme l'adaptateur
// VfxStoreAubelia qui consomme ces prefabs depuis
// Resources/AubeliaVfxStore/ (Impact_/Projectile_/Aura_/Zone_
// + element). Regles Dave : impact centre torse (pose par
// l'adaptateur), projectile parti de l'arme vers le torse,
// aura basse aux pieds visage degage, zone = anneau ellipse
// plat au sol, bottes visibles par-dessus, rien qui monte le
// long du corps. Idempotent : relancer recalcule les prefabs
// en place. Unity absent de la VM : jamais execute ici.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Aubelia.PortComplet.ArtP1VfxSons.Editor
{
    public static class VfxCc0Builder
    {
        const string Textures =
            "Assets/Aubelia/PortComplet/ArtP1VfxSons/ParticulesCC0";
        const string Materiaux = Textures + "/Materiaux";
        const string Sortie = "Assets/Resources/AubeliaVfxStore";

        struct Element
        {
            public string Nom;
            public string Texture;      // particule principale Kenney
            public string Texture2;     // etincelles / appoint
            public Color Couleur;
            public Color Couleur2;
            public float Gravite;       // chute (terre) ou montee
        }

        static readonly Element[] Elements =
        {
            new Element { Nom = "feu", Texture = "kenney_flame_03",
                Texture2 = "kenney_spark_01",
                Couleur = new Color(1f, 0.45f, 0.12f),
                Couleur2 = new Color(1f, 0.8f, 0.3f), Gravite = -0.15f },
            new Element { Nom = "eau", Texture = "kenney_circle_03",
                Texture2 = "kenney_light_01",
                Couleur = new Color(0.25f, 0.6f, 1f),
                Couleur2 = new Color(0.7f, 0.9f, 1f), Gravite = 0.1f },
            new Element { Nom = "terre", Texture = "kenney_dirt_01",
                Texture2 = "kenney_dirt_02",
                Couleur = new Color(0.62f, 0.45f, 0.28f),
                Couleur2 = new Color(0.8f, 0.65f, 0.42f), Gravite = 0.55f },
            new Element { Nom = "vent", Texture = "kenney_twirl_01",
                Texture2 = "kenney_twirl_02",
                Couleur = new Color(0.75f, 0.95f, 0.9f),
                Couleur2 = Color.white, Gravite = -0.05f },
            new Element { Nom = "nature", Texture = "kenney_star_04",
                Texture2 = "kenney_magic_04",
                Couleur = new Color(0.4f, 0.95f, 0.45f),
                Couleur2 = new Color(0.85f, 1f, 0.6f), Gravite = -0.1f },
            new Element { Nom = "ombre", Texture = "kenney_smoke_04",
                Texture2 = "kenney_magic_01",
                Couleur = new Color(0.55f, 0.3f, 0.95f),
                Couleur2 = new Color(0.85f, 0.6f, 1f), Gravite = -0.08f },
            new Element { Nom = "lumiere", Texture = "kenney_flare_01",
                Texture2 = "kenney_star_01",
                Couleur = new Color(1f, 0.9f, 0.55f),
                Couleur2 = Color.white, Gravite = -0.1f },
            new Element { Nom = "glace", Texture = "kenney_star_01",
                Texture2 = "kenney_circle_01",
                Couleur = new Color(0.65f, 0.9f, 1f),
                Couleur2 = Color.white, Gravite = 0.15f },
            new Element { Nom = "foudre", Texture = "kenney_spark_04",
                Texture2 = "kenney_trace_01",
                Couleur = new Color(1f, 0.95f, 0.4f),
                Couleur2 = new Color(0.8f, 0.9f, 1f), Gravite = 0f },
            new Element { Nom = "neutre", Texture = "kenney_magic_02",
                Texture2 = "kenney_spark_01",
                Couleur = new Color(0.9f, 0.85f, 1f),
                Couleur2 = Color.white, Gravite = -0.05f },
        };

        // Coeur dessine Cethiel (planche animee) pour 3 projectiles.
        static readonly Dictionary<string, (string, int, int)> Coeurs =
            new Dictionary<string, (string, int, int)>
            {
                ["feu"] = ("cethiel_fireball_sheet", 7, 4),
                ["eau"] = ("cethiel_water_sheet", 5, 1),
                ["ombre"] = ("cethiel_arcane_sheet", 7, 1),
            };

        [MenuItem("Aubelia/Port complet/VFX CC0 Construire prefabs")]
        public static void Construire()
        {
            var shader = Shader.Find(
                "Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                Debug.LogError("[Aubelia] VFX CC0 : shader URP "
                    + "Particles/Unlit introuvable, rien construit.");
                return;
            }
            Directory.CreateDirectory(Materiaux);
            Directory.CreateDirectory(Sortie);
            AssetDatabase.Refresh();

            int prefabs = 0;
            foreach (var e in Elements)
            {
                Sauver(Impact(e, shader), "Impact_" + e.Nom);
                Sauver(Projectile(e, shader), "Projectile_" + e.Nom);
                Sauver(Aura(e, shader), "Aura_" + e.Nom);
                Sauver(Zone(e, shader), "Zone_" + e.Nom);
                prefabs += 4;
            }
            // defaut = neutre (l'adaptateur retombe dessus).
            var neutre = Elements[Elements.Length - 1];
            Sauver(Impact(neutre, shader), "Impact_defaut");
            Sauver(Projectile(neutre, shader), "Projectile_defaut");
            Sauver(Aura(neutre, shader), "Aura_defaut");
            Sauver(Zone(neutre, shader), "Zone_defaut");
            prefabs += 4;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[Aubelia] VFX CC0 OK : " + prefabs
                + " prefabs dans Resources/AubeliaVfxStore "
                + "(Impact/Projectile/Aura/Zone x 10 elements + "
                + "defaut). Play : impact torse, projectile arme->"
                + "torse, aura aux pieds, zone ellipse au sol.");
        }

        static void Sauver(GameObject go, string nom)
        {
            go.name = nom;
            PrefabUtility.SaveAsPrefabAsset(go,
                Sortie + "/" + nom + ".prefab");
            Object.DestroyImmediate(go);
        }

        static Material Materiau(Shader shader, string texture)
        {
            string chemin = Materiaux + "/M_" + texture + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, chemin);
            }
            mat.shader = shader;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(
                Textures + "/" + texture + ".png");
            if (tex == null)
                Debug.LogWarning("[Aubelia] VFX CC0 texture absente "
                    + texture);
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            // Transparent additif, jamais d'ecriture profondeur :
            // les bottes et le corps restent lisibles par-dessus.
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 1f);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_BLENDMODE_ADD");
            mat.renderQueue = 3000;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static ParticleSystem Systeme(GameObject parent, string nom,
            Shader shader, string texture, Color couleur)
        {
            var go = new GameObject(nom);
            go.transform.SetParent(parent.transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = true;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startColor = couleur;
            var rendu = go.GetComponent<ParticleSystemRenderer>();
            rendu.material = Materiau(shader, texture);
            rendu.renderMode = ParticleSystemRenderMode.Billboard;
            rendu.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            rendu.receiveShadows = false;
            // Fondu de sortie systematique, pas de pop.
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(Color.white, 0f),
                    new GradientColorKey(Color.white, 1f),
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 0.55f),
                    new GradientAlphaKey(0f, 1f),
                });
            col.color = gradient;
            return ps;
        }

        static void Burst(ParticleSystem ps, short nombre)
        {
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[]
                { new ParticleSystem.Burst(0f, nombre) });
        }

        // Impact centre torse : eclat bref, rayon contenu, la
        // silhouette de la cible reste lisible.
        static GameObject Impact(Element e, Shader shader)
        {
            var racine = new GameObject("Impact");
            var ps = Systeme(racine, "Eclat", shader, e.Texture,
                e.Couleur);
            var main = ps.main;
            main.duration = 0.45f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startRotation =
                new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = e.Gravite;
            main.maxParticles = 40;
            Burst(ps, 16);
            var forme = ps.shape;
            forme.shapeType = ParticleSystemShapeType.Sphere;
            forme.radius = 0.18f;

            var ps2 = Systeme(racine, "Etincelles", shader, e.Texture2,
                e.Couleur2);
            var main2 = ps2.main;
            main2.duration = 0.4f;
            main2.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            main2.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            main2.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main2.gravityModifier = e.Gravite;
            main2.maxParticles = 40;
            Burst(ps2, 12);
            var forme2 = ps2.shape;
            forme2.shapeType = ParticleSystemShapeType.Sphere;
            forme2.radius = 0.1f;
            return racine;
        }

        // Projectile : noyau visible + trainee courte derriere,
        // attache au porteur arme->torse par l'adaptateur
        // (echelle 0,55). Duree longue : l'adaptateur detruit.
        static GameObject Projectile(Element e, Shader shader)
        {
            var racine = new GameObject("Projectile");
            if (Coeurs.TryGetValue(e.Nom, out var coeur))
            {
                var ps = Systeme(racine, "CoeurCethiel", shader,
                    coeur.Item1, Color.white);
                var main = ps.main;
                main.duration = 2.5f;
                main.startLifetime = 0.7f;
                main.startSpeed = 0f;
                main.startSize = 1.1f;
                main.maxParticles = 6;
                var emission = ps.emission;
                emission.rateOverTime = 2f;
                var forme = ps.shape;
                forme.shapeType = ParticleSystemShapeType.Sphere;
                forme.radius = 0.02f;
                var planche = ps.textureSheetAnimation;
                planche.enabled = true;
                planche.numTilesX = coeur.Item2;
                planche.numTilesY = coeur.Item3;
                planche.animation =
                    ParticleSystemAnimationType.WholeSheet;
                planche.frameOverTime =
                    new ParticleSystem.MinMaxCurve(1f,
                        AnimationCurve.Linear(0f, 0f, 1f, 1f));
                planche.cycleCount = 3;
            }
            else
            {
                var ps = Systeme(racine, "Noyau", shader, e.Texture,
                    e.Couleur);
                var main = ps.main;
                main.duration = 2.5f;
                main.startLifetime = 0.35f;
                main.startSpeed = 0f;
                main.startSize =
                    new ParticleSystem.MinMaxCurve(0.55f, 0.8f);
                main.startRotation =
                    new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                main.maxParticles = 12;
                var emission = ps.emission;
                emission.rateOverTime = 14f;
                var forme = ps.shape;
                forme.shapeType = ParticleSystemShapeType.Sphere;
                forme.radius = 0.05f;
            }
            var trainee = Systeme(racine, "Trainee", shader, e.Texture2,
                e.Couleur2);
            var mainT = trainee.main;
            mainT.duration = 2.5f;
            mainT.startLifetime =
                new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
            mainT.startSpeed = 0.15f;
            mainT.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            mainT.maxParticles = 60;
            var emissionT = trainee.emission;
            emissionT.rateOverTime = 40f;
            var formeT = trainee.shape;
            formeT.shapeType = ParticleSystemShapeType.Sphere;
            formeT.radius = 0.08f;
            return racine;
        }

        // Aura basse : posee a +0,55 m par l'adaptateur, emission
        // ramenee aux pieds (-0,5), montee limitee sous la
        // ceinture, visage toujours degage.
        static GameObject Aura(Element e, Shader shader)
        {
            var racine = new GameObject("Aura");
            var ps = Systeme(racine, "AnneauPieds", shader, e.Texture2,
                e.Couleur2);
            ps.transform.localPosition = new Vector3(0f, -0.5f, 0f);
            var main = ps.main;
            main.duration = 2.2f;
            main.startLifetime =
                new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
            main.gravityModifier = -0.12f;
            main.maxParticles = 70;
            var emission = ps.emission;
            emission.rateOverTime = 34f;
            var forme = ps.shape;
            forme.shapeType = ParticleSystemShapeType.Circle;
            forme.radius = 0.42f;
            forme.radiusThickness = 0.35f;
            // Cercle couche au sol via la rotation du shape
            // seulement : le transform reste droit, la gravite
            // negative monte vraiment vers le haut.
            forme.rotation = new Vector3(-90f, 0f, 0f);
            return racine;
        }

        // Zone au sol : anneau ellipse plat (billboards
        // horizontaux), rayon de reference 1,6 m, particules a
        // ras du sol sans montee le long du corps, bottes
        // visibles par-dessus. L'adaptateur met a l'echelle
        // selon le rayon reel du sort.
        static GameObject Zone(Element e, Shader shader)
        {
            var racine = new GameObject("Zone");
            var ps = Systeme(racine, "AnneauSol", shader, e.Texture,
                e.Couleur);
            ps.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            var main = ps.main;
            main.duration = 1.6f;
            main.startLifetime =
                new ParticleSystem.MinMaxCurve(0.6f, 1f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startRotation =
                new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.maxParticles = 90;
            var emission = ps.emission;
            emission.rateOverTime = 55f;
            var forme = ps.shape;
            forme.shapeType = ParticleSystemShapeType.Donut;
            forme.radius = 1.6f;
            forme.donutRadius = 0.22f;
            // Shape couche au sol, ellipse legere en profondeur
            // (perspective 3/4, a confirmer en Play camera basse).
            forme.rotation = new Vector3(-90f, 0f, 0f);
            forme.scale = new Vector3(1f, 0.78f, 1f);
            var rendu = ps.GetComponent<ParticleSystemRenderer>();
            rendu.renderMode =
                ParticleSystemRenderMode.HorizontalBillboard;

            var centre = Systeme(racine, "VoileCentre", shader,
                e.Texture2, e.Couleur2);
            centre.transform.localPosition =
                new Vector3(0f, 0.03f, 0f);
            var mainC = centre.main;
            mainC.duration = 1.6f;
            mainC.startLifetime =
                new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            mainC.startSpeed = 0f;
            mainC.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
            mainC.maxParticles = 50;
            var emissionC = centre.emission;
            emissionC.rateOverTime = 22f;
            var formeC = centre.shape;
            formeC.shapeType = ParticleSystemShapeType.Circle;
            formeC.radius = 1.35f;
            formeC.rotation = new Vector3(-90f, 0f, 0f);
            formeC.scale = new Vector3(1f, 0.78f, 1f);
            var renduC = centre.GetComponent<ParticleSystemRenderer>();
            renduC.renderMode =
                ParticleSystemRenderMode.HorizontalBillboard;
            return racine;
        }
    }
}
#endif
