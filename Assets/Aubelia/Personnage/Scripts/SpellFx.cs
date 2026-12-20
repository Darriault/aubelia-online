
using System.Collections;
using UnityEngine;

namespace Aubelia.Personnage
{
    /// <summary>
    /// Regles de placement des sorts (Dave, 2026-12-14):
    /// - offensif a cible: effet d'arme sur le lanceur, impact centre sur le TORSE du monstre;
    /// - projectile: depart depuis l'arme, jamais du ciel;
    /// - zone au sol: disque plat en ellipse au sol, centre sur le point vise, jamais tourne;
    /// - soin/buff self: centre sur le corps sans cacher le visage;
    /// - nom du sort au-dessus de la tete pendant l'incantation, anneau aux pieds.
    /// </summary>
    public static class SpellFx
    {
        public static Sprite[] Strip(string name)
        {
            var list = new System.Collections.Generic.List<Sprite>();
            for (int i = 1; i <= 6; i++)
            {
                var s = Resources.Load<Sprite>($"AubeliaPerso/fx/{name}_{i}");
                if (s) list.Add(s);
            }
            return list.ToArray();
        }

        static GameObject Billboard(string name, Vector3 pos, float scale)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<SpriteRenderer>();
            go.AddComponent<BillboardYaw>();
            return go;
        }

        /// <summary>Impact centre sur le torse de la cible (hauteur ~55% du corps).</summary>
        public static IEnumerator ImpactOnTorso(MonoBehaviour host, string strip, Transform target, float targetHeight, float scale = 1.5f)
        {
            var frames = Strip(strip);
            var go = Billboard("Impact_" + strip, target.position + Vector3.up * (targetHeight * 0.55f), scale);
            var sr = go.GetComponent<SpriteRenderer>(); sr.sortingOrder = 20;
            foreach (var f in frames)
            {
                if (target) go.transform.position = target.position + Vector3.up * (targetHeight * 0.55f);
                sr.sprite = f;
                yield return new WaitForSeconds(0.07f);
            }
            Object.Destroy(go);
        }

        /// <summary>Projectile parti de l'arme (hauteur main) vers le torse de la cible.</summary>
        public static IEnumerator Projectile(Transform caster, Transform target, float targetHeight, float speed = 14f)
        {
            var go = Billboard("ProjectileBraise", caster.position + Vector3.up * 1.15f, 0.55f);
            var sr = go.GetComponent<SpriteRenderer>();
            sr.sprite = Resources.Load<Sprite>("AubeliaPerso/fx/braise"); sr.sortingOrder = 21;
            while (target)
            {
                var dest = target.position + Vector3.up * (targetHeight * 0.55f);
                go.transform.position = Vector3.MoveTowards(go.transform.position, dest, speed * Time.deltaTime);
                if (Vector3.Distance(go.transform.position, dest) < 0.12f) break;
                yield return null;
            }
            Object.Destroy(go);
        }

        /// <summary>Anneau d'incantation: ellipse plate au sol autour des pieds, bottes visibles.</summary>
        public static GameObject GroundRing(Transform parent, string sprite, float diameter, Color tint)
        {
            var go = new GameObject("AnneauSol");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // a plat, jamais tourne en plan
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Resources.Load<Sprite>($"AubeliaPerso/fx/{sprite}");
            // Vrai diametre monde : le canvas fait 2 unites (256 px /
            // 128 ppu), scaler par "diameter" rendait 2x trop grand
            // (telegraphe Crypte point 07 enorme, 2026-12-15).
            float unite = sr.sprite ? sr.sprite.bounds.size.x : 1f;
            go.transform.localScale =
                new Vector3(diameter / unite, diameter / unite, 1f);
            sr.color = tint; sr.sortingOrder = 2;
            return go;
        }

        /// <summary>Zone: telegraphe disque plat au sol, puis effet vertical + residu qui s'efface.</summary>
        public static IEnumerator GroundZone(Vector3 point, float radius)
        {
            var holder = new GameObject("ZoneSol"); holder.transform.position = point;
            var disc = GroundRing(holder.transform, "zone_disc", radius * 2f, new Color(1f, 0.85f, 0.55f, 0.85f));
            yield return new WaitForSeconds(0.55f); // telegraphe lisible avant impact
            var frames = Strip("pluie_de_fleches_des_champs");
            var go = Billboard("ZoneEffet", point + Vector3.up * 0.9f, radius * 1.5f);
            var sr = go.GetComponent<SpriteRenderer>(); sr.sortingOrder = 19;
            foreach (var f in frames) { sr.sprite = f; yield return new WaitForSeconds(0.08f); }
            Object.Destroy(go);
            var dsr = disc.GetComponent<SpriteRenderer>();
            for (float a = 0.85f; a > 0f; a -= Time.deltaTime * 1.4f)
            { var c = dsr.color; c.a = a; dsr.color = c; yield return null; }
            Object.Destroy(holder);
        }

        /// <summary>Soin self: centre bas du corps, visage toujours lisible.</summary>
        public static IEnumerator SelfHeal(Transform caster)
        {
            var frames = Strip("petit_soin");
            var go = Billboard("Soin", caster.position + Vector3.up * 0.75f, 1.25f);
            var sr = go.GetComponent<SpriteRenderer>(); sr.sortingOrder = 18;
            foreach (var f in frames)
            {
                go.transform.position = caster.position + Vector3.up * 0.75f;
                sr.sprite = f; yield return new WaitForSeconds(0.08f);
            }
            Object.Destroy(go);
        }

        public static void DamageNumber(Vector3 pos, int amount, bool crit, bool heal = false)
        {
            var go = new GameObject("Degats"); go.transform.position = pos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = (heal ? "+" : "") + amount + (crit ? " !" : "");
            tm.fontSize = crit ? 72 : 56; tm.characterSize = 0.055f;
            tm.anchor = TextAnchor.MiddleCenter; tm.fontStyle = FontStyle.Bold;
            // Contraste doux Aubelia: creme/dore/vert, jamais noir dur sur blanc dur.
            tm.color = heal ? new Color(0.55f, 0.95f, 0.55f)
                     : crit ? new Color(1f, 0.82f, 0.35f)
                     : new Color(1f, 0.96f, 0.88f);
            go.AddComponent<BillboardYaw>();
            go.AddComponent<FloatAndFade>();
        }

        public static GameObject CastName(Transform caster, string spellName)
        {
            var go = new GameObject("NomSort");
            go.transform.SetParent(caster, false);
            go.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text = spellName; tm.fontSize = 48; tm.characterSize = 0.045f;
            tm.anchor = TextAnchor.MiddleCenter; tm.fontStyle = FontStyle.Bold;
            tm.color = new Color(1f, 0.90f, 0.66f); // or adouci
            go.AddComponent<BillboardYaw>();
            return go;
        }
    }
}
