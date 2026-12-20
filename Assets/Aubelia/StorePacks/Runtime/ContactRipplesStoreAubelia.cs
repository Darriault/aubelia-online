// Aubelia - pont ripples ShoreLine sans dependance compilee (2026-12-16).
// Le pack ShoreLine est lie au compte de Dave : son API exacte n'est
// connue qu'apres import (menu Aubelia > Store packs > ShoreLine eau >
// Detecter API). Ce composant cherche donc au contact, par reflection,
// une methode publique du pack dont le nom contient Ripple/Wake/
// SurfaceEffect et qui accepte une position Vector3. Trouvee : appelee
// au pas/saut/contact Rigidbody, cadence bornee. Absente : ne fait
// rien, EauAnimeeAubelia (cascade/riviere/contact deja valides en
// attente Play) reste la base. Aucun son, aucun design par code.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Aubelia.StorePacks.Runtime
{
    [DisallowMultipleComponent]
    public sealed class ContactRipplesStoreAubelia : MonoBehaviour
    {
        [Tooltip("Surface d'eau ShoreLine (optionnel : cherchee dans la scene si vide)")]
        public Transform SurfaceEau;
        [Tooltip("Distance minimale entre deux ripples de pas (m)")]
        public float DistancePas = 0.55f;
        [Tooltip("Force transmise si l'API accepte un float")]
        public float Force = 1f;

        readonly Dictionary<Transform, Vector3> _dernierPas =
            new Dictionary<Transform, Vector3>();
        MethodInfo _methode;
        object _cible;
        bool _cherche;

        void ChercherApi()
        {
            _cherche = true;
            var racines = new List<Transform>();
            if (SurfaceEau != null) racines.Add(SurfaceEau);
            else
            {
                foreach (var go in FindObjectsByType<GameObject>(
                             FindObjectsSortMode.None))
                {
                    if (go.name.IndexOf("Shore", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        go.name.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0)
                        racines.Add(go.transform);
                }
            }
            foreach (var racine in racines)
            {
                foreach (var comp in racine.GetComponentsInChildren<Component>(true))
                {
                    if (comp == null || comp is Transform) continue;
                    var type = comp.GetType();
                    var nomType = type.FullName ?? "";
                    if (nomType.IndexOf("Shore", StringComparison.OrdinalIgnoreCase) < 0 &&
                        nomType.IndexOf("Surface", StringComparison.OrdinalIgnoreCase) < 0 &&
                        nomType.IndexOf("Water", StringComparison.OrdinalIgnoreCase) < 0)
                        continue;
                    foreach (var m in type.GetMethods(
                                 BindingFlags.Public | BindingFlags.Instance))
                    {
                        var n = m.Name.ToLowerInvariant();
                        // API reelle verifiee 2026-12-16 :
                        // HardArtcore.ShoreLine.WaterEffectSource.AddSurface
                        if (!n.Contains("ripple") && !n.Contains("wake") &&
                            !n.Contains("surface") && !n.Contains("splash"))
                            continue;
                        var parametres = m.GetParameters();
                        if (parametres.Length == 0 ||
                            parametres[0].ParameterType != typeof(Vector3))
                            continue;
                        _methode = m;
                        _cible = comp;
                        Debug.Log("[StorePacks] API ripples branchee : " +
                                  nomType + "." + m.Name);
                        return;
                    }
                }
            }
            Debug.Log("[StorePacks] Aucune API ripples ShoreLine trouvee : " +
                      "pont inactif, eau Aubelia inchangee (normal avant import).");
        }

        void Emettre(Vector3 position, float force)
        {
            if (!_cherche) ChercherApi();
            if (_methode == null) return;
            try
            {
                var parametres = _methode.GetParameters();
                var args = new object[parametres.Length];
                args[0] = position;
                for (var i = 1; i < parametres.Length; i++)
                {
                    var t = parametres[i].ParameterType;
                    if (t == typeof(float)) args[i] = force;
                    else if (t == typeof(int)) args[i] = 1;
                    else if (t == typeof(bool)) args[i] = true;
                    else if (t == typeof(Vector3)) args[i] = Vector3.up;
                    else if (parametres[i].HasDefaultValue)
                        args[i] = parametres[i].DefaultValue;
                    else return; // signature inconnue : ne pas deviner
                }
                _methode.Invoke(_cible, args);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[StorePacks] Ripple refuse par l'API du pack : " +
                                 e.GetBaseException().Message +
                                 " Pont desactive, eau Aubelia inchangee.");
                _methode = null;
            }
        }

        Vector3 PointContact(Collider autre)
        {
            // ClosestPoint n'est supporte que sur Box/Sphere/Capsule/
            // mesh convexe : repli position sinon, jamais d'exception.
            try { return autre.ClosestPoint(transform.position); }
            catch { return autre.transform.position; }
        }

        void OnTriggerStay(Collider autre)
        {
            if (autre == null || autre.isTrigger) return;
            var racine = autre.attachedRigidbody != null
                ? autre.attachedRigidbody.transform
                : autre.transform;
            var pos = PointContact(autre);
            Vector3 precedent;
            if (_dernierPas.TryGetValue(racine, out precedent) &&
                Vector3.Distance(precedent, pos) < DistancePas)
                return;
            _dernierPas[racine] = pos;
            Emettre(pos, Force);
        }

        void OnTriggerEnter(Collider autre)
        {
            if (autre == null || autre.isTrigger) return;
            // Entree dans l'eau / saut dans le bassin : ripple plus fort.
            Emettre(PointContact(autre), Force * 1.8f);
        }
    }
}
