// Aubelia - demo claire des packs Store (2026-12-16).
// Scene de test seulement : camera libre, boutons de points de vue,
// animations Store en boucle sur les mannequins des packs, effets
// relances en boucle. Aucune sauvegarde, aucun systeme de jeu branche.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.StorePacks.Runtime
{
    public sealed class DemoStoreClaireRuntime : MonoBehaviour
    {
        [Serializable]
        public sealed class EntreeAnimation
        {
            public Animator animator;
            public string[] etats;
            public float[] durees;
            [NonSerialized] public int index;
            [NonSerialized] public float prochain;
        }

        public Camera cameraDemo;
        public List<EntreeAnimation> animations = new List<EntreeAnimation>();
        public Transform[] racinesEffets;
        public float intervalleEffets = 3.2f;

        float _yaw;
        float _pitch = 18f;
        float _prochainEffet;
        float _environnementJusqua;
        GUIStyle _styleBouton;
        GUIStyle _styleTitre;

        static readonly string[] NomsVues =
        {
            "1 Vue ensemble", "2 Maisons medievales", "3 Maisons slaves",
            "4 Montagnes", "5 Eau ShoreLine", "6 Animations", "7 Effets"
        };

        void Awake()
        {
            if (cameraDemo == null) cameraDemo = Camera.main;
            if (cameraDemo != null)
            {
                var e = cameraDemo.transform.eulerAngles;
                _yaw = e.y;
                _pitch = e.x > 180f ? e.x - 360f : e.x;
            }
            _environnementJusqua = Time.time + 4f;
            AppliquerEnvironnement();
            foreach (var entree in animations)
            {
                entree.index = 0;
                entree.prochain = Time.time + Duree(entree, 0) + 0.35f;
            }
            _prochainEffet = Time.time + 0.4f;
        }

        void Update()
        {
            if (Time.time < _environnementJusqua) AppliquerEnvironnement();
            AvancerAnimations();
            if (Time.time >= _prochainEffet)
            {
                RelancerEffets();
                _prochainEffet = Time.time + intervalleEffets;
            }
            if (cameraDemo == null) return;

            for (var i = 0; i < NomsVues.Length; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) AllerVue(i);

            if (Input.GetMouseButton(1))
            {
                _yaw += Input.GetAxis("Mouse X") * 3.2f;
                _pitch = Mathf.Clamp(_pitch - Input.GetAxis("Mouse Y") * 3.2f,
                                     -55f, 75f);
            }
            cameraDemo.transform.rotation = Quaternion.Euler(_pitch, _yaw, 0f);

            var avance = 0f;
            var cote = 0f;
            var vertical = 0f;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) avance += 1f;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) avance -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) cote += 1f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) cote -= 1f;
            if (Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.PageUp)) vertical += 1f;
            if (Input.GetKey(KeyCode.Q) || Input.GetKey(KeyCode.PageDown)) vertical -= 1f;

            var vitesse = Input.GetKey(KeyCode.LeftShift) ? 26f : 10f;
            var direction = Quaternion.Euler(0f, _yaw, 0f) *
                            new Vector3(cote, 0f, avance);
            if (direction.sqrMagnitude > 1f) direction.Normalize();
            cameraDemo.transform.position +=
                (direction * vitesse + Vector3.up * vertical * vitesse * 0.7f) *
                Time.deltaTime;
            var molette = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(molette) > 0.001f)
                cameraDemo.transform.position +=
                    cameraDemo.transform.forward * molette * 18f;
        }

        void AppliquerEnvironnement()
        {
            // La demo doit rester lisible : pas de brume pale qui lave
            // les elements (defaut des captures precedentes).
            RenderSettings.fog = false;
            RenderSettings.ambientMode =
                UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.88f);
            RenderSettings.ambientEquatorColor = new Color(0.58f, 0.58f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.32f, 0.25f);
            RenderSettings.ambientIntensity = 0.85f;
            if (cameraDemo != null)
            {
                cameraDemo.clearFlags = CameraClearFlags.SolidColor;
                cameraDemo.backgroundColor = new Color(0.58f, 0.74f, 0.90f);
            }
        }

        static float Duree(EntreeAnimation entree, int index)
        {
            if (entree.durees == null || entree.durees.Length == 0) return 2f;
            return Mathf.Clamp(entree.durees[index % entree.durees.Length],
                               0.6f, 6f);
        }

        void AvancerAnimations()
        {
            foreach (var entree in animations)
            {
                if (entree.animator == null || entree.etats == null ||
                    entree.etats.Length == 0) continue;
                if (Time.time < entree.prochain) continue;
                entree.index = (entree.index + 1) % entree.etats.Length;
                entree.animator.CrossFade(entree.etats[entree.index], 0.15f);
                entree.prochain = Time.time + Duree(entree, entree.index) + 0.35f;
            }
        }

        public void MontrerAnimationsPourCapture()
        {
            foreach (var entree in animations)
            {
                if (entree.animator == null || entree.etats == null ||
                    entree.etats.Length == 0) continue;
                entree.index = entree.etats.Length > 1 ? 1 : 0;
                entree.animator.CrossFade(entree.etats[entree.index], 0.05f);
                entree.prochain = Time.time + Duree(entree, entree.index) + 1.5f;
            }
        }

        public void RelancerEffets()
        {
            if (racinesEffets == null) return;
            foreach (var racine in racinesEffets)
            {
                if (racine == null) continue;
                foreach (var ps in racine.GetComponentsInChildren<ParticleSystem>(true))
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.Play(true);
                }
                foreach (var anim in racine.GetComponentsInChildren<Animator>(true))
                    anim.Rebind();
            }
        }

        public void AllerVue(int index)
        {
            if (cameraDemo == null) return;
            Vector3 position;
            Vector3 cible;
            float fov;
            switch (index)
            {
                case 1:
                    position = new Vector3(-32f, 11f, -24f);
                    cible = new Vector3(-30f, 4f, 20f); fov = 46f; break;
                case 2:
                    position = new Vector3(31f, 11f, -18f);
                    cible = new Vector3(31f, 4f, 20f); fov = 46f; break;
                case 3:
                    position = new Vector3(0f, 20f, -18f);
                    cible = new Vector3(0f, 7f, 68f); fov = 52f; break;
                case 4:
                    position = new Vector3(36f, 16f, -52f);
                    cible = new Vector3(36f, 0f, -12f); fov = 46f; break;
                case 5:
                    position = new Vector3(-34f, 4.2f, -38f);
                    cible = new Vector3(-34f, 1.4f, -18f); fov = 46f; break;
                case 6:
                    position = new Vector3(-25f, 6.5f, -66f);
                    cible = new Vector3(-25f, 1.5f, -36f); fov = 52f; break;
                default:
                    position = new Vector3(0f, 52f, -108f);
                    cible = new Vector3(0f, 2f, 18f); fov = 50f; break;
            }
            cameraDemo.transform.position = position;
            cameraDemo.transform.LookAt(cible);
            cameraDemo.fieldOfView = fov;
            var e = cameraDemo.transform.eulerAngles;
            _yaw = e.y;
            _pitch = e.x > 180f ? e.x - 360f : e.x;
        }

        void OnGUI()
        {
            if (_styleBouton == null)
            {
                _styleBouton = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 15,
                    alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(10, 10, 5, 5)
                };
                _styleTitre = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 17,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = new Color(1f, 0.95f, 0.82f) }
                };
            }
            var fond = new Rect(12f, 12f, 250f, 330f);
            GUI.Box(fond, "");
            GUI.Label(new Rect(24f, 18f, 230f, 28f),
                      "DEMO PACKS STORE", _styleTitre);
            for (var i = 0; i < NomsVues.Length; i++)
                if (GUI.Button(new Rect(24f, 50f + i * 34f, 226f, 29f),
                               NomsVues[i], _styleBouton))
                    AllerVue(i);
            GUI.Label(new Rect(24f, 292f, 230f, 42f),
                      "WASD bouger - clic droit regarder\nQ/E bas/haut - Shift rapide");
        }
    }
}
