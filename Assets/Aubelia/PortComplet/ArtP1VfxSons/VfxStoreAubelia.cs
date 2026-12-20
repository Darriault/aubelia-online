// Aubelia - adaptateur VFX Unity Store gratuit (2026-12-16).
// Aucun prefab Store n'est impose : si Dave importe un pack gratuit
// (Hovl Magic Effects FREE, Cartoon FX Remaster Free, Eric URP,
// Particle Pack Unity) et depose une copie choisie sous
// Resources/AubeliaVfxStore/, elle remplace progressivement le
// strip pixel au meme ancrage valide. Absente = comportement
// actuel integral, aucun trou visuel.
//
// Noms attendus (premier trouve gagne) :
//   Impact_<slug>, Impact_<element>, Impact_defaut
//   Aura_<slug>, Aura_<element>, Aura_defaut
//   Projectile_<slug>, Projectile_<element>, Projectile_defaut
//   Zone_<slug>, Zone_<element>, Zone_defaut (sol, voir EssayerZone)
// Depuis le 2026-12-16, le menu VFX CC0 Construire prefabs
// (VfxCc0Builder) remplit ce dossier avec les prefabs CC0
// Kenney/Cethiel : aucun compte Store requis pour cette base.
// Elements du catalogue : feu/eau/terre/vent/nature/ombre/lumiere/
// neutre selon les sorts. Le code ne dessine rien : placement,
// echelle, duree de vie et securite seulement (regle Dave).
// Placement Torebia/RO3 inchange : impact centre torse cible,
// projectile parti de l'arme, aura basse visage degage. Les
// zones au sol restent en strips back/front valides tant qu'un
// prefab Store n'a pas prouve bottes visibles en Play.
using System.Collections.Generic;
using UnityEngine;
using Aubelia.PortComplet.Gameplay;

namespace Aubelia.PortComplet.ArtP1VfxSons
{
    public static class VfxStoreAubelia
    {
        static readonly Dictionary<string, GameObject> Cache =
            new Dictionary<string, GameObject>();

        static GameObject Charger(string nom)
        {
            if (string.IsNullOrEmpty(nom)) return null;
            if (Cache.TryGetValue(nom, out var enCache)) return enCache;
            var prefab = Resources.Load<GameObject>(
                "AubeliaVfxStore/" + nom);
            Cache[nom] = prefab;
            return prefab;
        }

        static GameObject Prefab(string famille, SortDef sort)
        {
            if (sort == null) return Charger(famille + "_defaut");
            return Charger(famille + "_" + sort.slug)
                ?? Charger(famille + "_" + (sort.element ?? "neutre"))
                ?? Charger(famille + "_defaut");
        }

        static GameObject Poser(GameObject prefab, Vector3 position,
                                Transform parent, float echelle,
                                float dureeMax)
        {
            if (prefab == null) return null;
            var go = Object.Instantiate(prefab, position,
                                        Quaternion.identity, parent);
            go.name = prefab.name + "_Aubelia";
            // V11 : position MONDE conservée après parentage
            // (Instantiate avec parent peut la relire en local)
            // et échelle compensée de celle du parent.
            go.transform.position = position;
            Vector3 echelleParent = parent != null
                ? parent.lossyScale : Vector3.one;
            float e = Mathf.Max(0.05f, echelle);
            go.transform.localScale = new Vector3(
                e / Mathf.Max(0.01f, Mathf.Abs(echelleParent.x)),
                e / Mathf.Max(0.01f, Mathf.Abs(echelleParent.y)),
                e / Mathf.Max(0.01f, Mathf.Abs(echelleParent.z)));

            float duree = 0.8f;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.loop = false;
                main.playOnAwake = true;
                main.stopAction = ParticleSystemStopAction.Destroy;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                duree = Mathf.Max(duree,
                    main.duration + main.startLifetime.constantMax);
                ps.Play(true);
            }
            // Un VFX importe ne doit jamais bloquer le joueur, les
            // monstres ou les projectiles physiques.
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
                c.enabled = false;
            // Lumiere seulement si le prefab en porte deja une :
            // intensite bornee pour RTX 3050 et contraste doux.
            foreach (var l in go.GetComponentsInChildren<Light>(true))
            {
                l.intensity = Mathf.Min(l.intensity, 2.5f);
                l.range = Mathf.Min(l.range, 6f);
                l.shadows = LightShadows.None;
            }
            Object.Destroy(go, Mathf.Clamp(duree, 0.35f, dureeMax));
            return go;
        }

        /// <summary>Impact Store centre torse, parenté à la
        /// cible (il suit le monstre pendant l'effet), sinon
        /// false = strip.</summary>
        public static bool EssayerImpact(IAncresCombat cible, SortDef sort)
        {
            if (cible == null || cible.Torse == null) return false;
            return Poser(Prefab("Impact", sort), cible.Torse.position,
                         cible.Racine, 1f, 2.5f) != null;
        }

        /// <summary>Aura/buff Store basse sur le lanceur, sinon strip.</summary>
        public static bool EssayerAura(IAncresCombat lanceur, SortDef sort)
        {
            if (lanceur == null || lanceur.Racine == null) return false;
            return Poser(Prefab("Aura", sort),
                         lanceur.Racine.position + Vector3.up * 0.55f,
                         lanceur.Racine, 1f, 3f) != null;
        }

        /// <summary>Visuel de projectile Store a attacher au porteur
        /// existant (depart arme -> torse gere par le presentateur).</summary>
        public static GameObject CreerProjectile(Transform porteur,
                                                 SortDef sort)
        {
            if (porteur == null) return null;
            var prefab = Prefab("Projectile", sort);
            if (prefab == null) return null;
            return Poser(prefab, porteur.position, porteur, 0.55f, 3f);
        }

        /// <summary>Zone au sol CC0/Store : anneau ellipse plat
        /// centre sur le point vise au sol, bottes visibles
        /// par-dessus, rien qui monte le long du corps. Prefab
        /// de reference rayon 1,6 m, mis a l'echelle du rayon
        /// reel. Non branchee aux presentateurs tant que le
        /// rendu bottes/back-front n'est pas prouve en Play
        /// (regle du lot animations-effets 2026-12-16) : les
        /// strips de zone valides restent en place.</summary>
        public static bool EssayerZone(Vector3 pointSol, SortDef sort,
                                       float rayon)
        {
            float echelle = Mathf.Clamp(rayon / 1.6f, 0.3f, 4f);
            return Poser(Prefab("Zone", sort),
                         pointSol + Vector3.up * 0.02f,
                         null, echelle, 3f) != null;
        }
    }
}
