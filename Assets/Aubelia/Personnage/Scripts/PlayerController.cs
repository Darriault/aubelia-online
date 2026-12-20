
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using Aubelia.Physique;
using Aubelia.Audio;

namespace Aubelia.Personnage
{
    /// <summary>
    /// Joueur physique : WASD/fleches marcher, Shift courir (endurance),
    /// Espace sauter (ou remonter en nageant), C plonger, clic/F attaque,
    /// sorts 1-4 avec placement cible/sol/self selon les regles de Dave.
    /// Tout le deplacement passe par MoteurPhysiquePersonnage : gravite,
    /// surfaces (glace qui glisse, boue lente...), eau/nage, feu, vent.
    /// La physique continue pendant les sorts : on glisse sur la glace
    /// en incantant, le vent derive un saut, etc.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public int maxHp = 120;
        public int Hp { get; private set; }
        public MonsterController CurrentTarget { get; private set; }
        public DirectionalSpriteAnimator Anim { get; private set; }
        public MoteurPhysiquePersonnage Moteur { get; private set; }
        public EffetsElementaires Effets { get; private set; }

        bool _casting; GameObject _targetRing; float _stepTimer;

        void Awake()
        {
            Hp = maxHp;
            Anim = GetComponent<DirectionalSpriteAnimator>();
            Moteur = GetComponent<MoteurPhysiquePersonnage>()
                     ?? gameObject.AddComponent<MoteurPhysiquePersonnage>();
            Effets = GetComponent<EffetsElementaires>()
                     ?? gameObject.AddComponent<EffetsElementaires>();
            Effets.Degats += (montant, source) => TakeDamage(montant);
            Moteur.DegatsChute += montant => TakeDamage(montant);
            _targetRing = SpellFx.GroundRing(transform, "telegraph_ring", 1.15f,
                new Color(1f, 0.82f, 0.42f, 0.9f));
            _targetRing.SetActive(false);
        }

        public void SetTarget(MonsterController m)
        {
            CurrentTarget = m;
            if (m) { _targetRing.transform.SetParent(m.transform, false);
                     _targetRing.transform.localPosition = new Vector3(0f, 0.03f, 0f);
                     _targetRing.SetActive(true); }
            else _targetRing.SetActive(false);
        }

        public void TakeDamage(int amount)
        {
            Hp = Mathf.Max(0, Hp - amount);
            SpellFx.DamageNumber(transform.position + Vector3.up * 2.05f, amount, false);
            StartCoroutine(HitFlash());
            if (Hp <= 0)
            {
                Hp = maxHp; Effets.Eteindre(); Moteur.Endurance.Restaurer();
                Moteur.Teleporter(new Vector3(0f, 0.2f, 0f));
            }
        }
        IEnumerator HitFlash()
        { Anim.Flash(new Color(1f, 0.6f, 0.5f)); yield return new WaitForSeconds(0.12f); Anim.ResetTint(); }

        void Update()
        {
            float x = EntreesAubelia.AxeX(), z = EntreesAubelia.AxeZ();
            var move = EntreesAubelia.DirectionRelativeCamera(x, z);
            // Dave 2026-12-17 : attaque de base en avançant, seule
            // l'incantation bloque le déplacement.
            bool bloque = _casting;
            bool courir = EntreesAubelia.Enfoncee(Key.LeftShift) || EntreesAubelia.Enfoncee(Key.RightShift);
            bool saut = EntreesAubelia.Appuyee(Key.Space);
            // Intention seulement : le moteur integre velocite, gravite,
            // friction de la surface, eau, vent... Meme bloque (sort/attaque),
            // l'elan continue (glisse sur glace, derive au vent).
            Moteur.DefinirIntention(bloque ? Vector3.zero : move, courir && !bloque,
                saut && !bloque,
                monter: EntreesAubelia.Enfoncee(Key.Space),
                descendre: EntreesAubelia.Enfoncee(Key.C) || EntreesAubelia.Enfoncee(Key.LeftCtrl),
                sautRelache: EntreesAubelia.Relachee(Key.Space));

            Anim.Moving = Moteur.VitesseHorizontale > 0.35f;
            // Vrais pas enregistres selon la surface reelle du moteur physique,
            // cadence selon la vitesse, aucun pas en l'air ni en nage profonde.
            _stepTimer -= Time.deltaTime;
            if (Anim.Moving && Moteur.AuSol && _stepTimer <= 0f)
            {
                _stepTimer = Mathf.Clamp(1.7f / Mathf.Max(1f, Moteur.VitesseHorizontale), 0.26f, 0.55f);
                var surf = Moteur.Surface switch
                {
                    TypeSurface.Pierre => FootSurface.Pierre,
                    TypeSurface.Terre or TypeSurface.Boue or TypeSurface.Sable
                        or TypeSurface.Neige => FootSurface.Terre,
                    TypeSurface.Glace => FootSurface.Gravier,
                    TypeSurface.EauPeuProfonde => FootSurface.Eau,
                    _ => FootSurface.Herbe,
                };
                AubeliaAudio.Footstep(surf, transform.position, 0.45f);
            }
            if (move.sqrMagnitude > 0.01f && !bloque) Anim.FaceTowards(move);
            else if (Moteur.VitesseHorizontale > 1.2f) Anim.FaceTowards(Moteur.Velocite);
            Anim.VitesseHorizontale = Moteur.VitesseHorizontale;
            Anim.VitesseVerticale = Moteur.Velocite.y;
            Anim.EnLAir = Moteur.Etat == EtatPersonnage.EnLAir;
            Anim.Nage = Moteur.Etat == EtatPersonnage.Nage
                        || Moteur.Etat == EtatPersonnage.SousLEau;
            Anim.Glisse = Moteur.Glisse;
            Anim.Enfoncement = Moteur.AuSol ? Moteur.Proprietes.enfoncement : 0f;
            Anim.HauteurAuDessusSol = Moteur.HauteurAuDessusSol;

            if (CurrentTarget && (!CurrentTarget.Alive ||
                Vector3.Distance(transform.position, CurrentTarget.transform.position) > 14f))
                SetTarget(null);

            if (EntreesAubelia.Appuyee(Key.F) || EntreesAubelia.ClicGaucheAppuye()) BasicAttack();
            if (EntreesAubelia.Appuyee(Key.Digit1)) StartCoroutine(CastTarget("Frappe franche", "frappe_franche", 14, 22, false));
            if (EntreesAubelia.Appuyee(Key.Digit2)) StartCoroutine(CastTarget("Enduction de braise", "enduction_de_braise", 18, 28, true));
            if (EntreesAubelia.Appuyee(Key.Digit3)) StartCoroutine(CastZone());
            if (EntreesAubelia.Appuyee(Key.Digit4)) StartCoroutine(CastHeal());
        }

        void BasicAttack()
        {
            if (_casting || Anim.Attacking) return;
            if (CurrentTarget) Anim.FaceTowards(CurrentTarget.transform.position - transform.position);
            AubeliaAudio.Swing(transform.position); // balayage sur le lanceur
            // Effet d'epee sur le personnage (frames d'attaque), impact sur le monstre.
            Anim.PlayAttack(() =>
            {
                if (CurrentTarget && Vector3.Distance(transform.position, CurrentTarget.transform.position) < 2.3f)
                {
                    bool crit = Random.value < 0.18f;
                    StartCoroutine(SpellFx.ImpactOnTorso(this, "frappe_franche",
                        CurrentTarget.transform, CurrentTarget.heightUnits, 1.35f));
                    AubeliaAudio.Impact(CurrentTarget.transform.position, crit); // impact sur la cible
                    CurrentTarget.TakeDamage(crit ? Random.Range(20, 30) : Random.Range(9, 15), crit);
                }
            });
        }

        IEnumerator CastTarget(string spellName, string strip, int min, int max, bool projectile)
        {
            if (_casting || CurrentTarget == null) yield break;
            _casting = true;
            var target = CurrentTarget;
            Anim.FaceTowards(target.transform.position - transform.position);
            var nameGo = SpellFx.CastName(transform, spellName);
            var ring = SpellFx.GroundRing(transform, "telegraph_ring", 1.5f,
                new Color(1f, 0.85f, 0.5f, 0.85f));
            yield return new WaitForSeconds(0.55f); // incantation lisible
            Destroy(nameGo); Destroy(ring);
            Anim.PlayAttack(null);
            if (projectile)
                yield return SpellFx.Projectile(transform, target.transform, target.heightUnits);
            else
                yield return new WaitForSeconds(0.16f);
            if (target && target.Alive)
            {
                // L'impact va sur le monstre touche, jamais sur la lame/le lanceur.
                yield return SpellFx.ImpactOnTorso(this, strip, target.transform, target.heightUnits, 1.6f);
                bool crit = Random.value < 0.2f;
                target.TakeDamage(crit ? Random.Range(max, max + 12) : Random.Range(min, max), crit);
            }
            _casting = false;
        }

        IEnumerator CastZone()
        {
            if (_casting) yield break;
            _casting = true;
            // Point vise au sol sous la souris (plan y=0), disque plat centre dessus.
            var ray = Camera.main.ScreenPointToRay(EntreesAubelia.PositionSouris());
            var plane = new Plane(Vector3.up, Vector3.zero);
            Vector3 point = transform.position + Vector3.forward * 4f;
            if (plane.Raycast(ray, out float enter)) point = ray.GetPoint(enter);
            var nameGo = SpellFx.CastName(transform, "Pluie de fleches des champs");
            var ring = SpellFx.GroundRing(transform, "telegraph_ring", 1.5f,
                new Color(0.75f, 0.95f, 0.6f, 0.85f));
            yield return new WaitForSeconds(0.5f);
            Destroy(nameGo); Destroy(ring);
            Anim.PlayAttack(null);
            float radius = 2.6f;
            StartCoroutine(SpellFx.GroundZone(point, radius));
            yield return new WaitForSeconds(0.65f);
            foreach (var m in FindObjectsByType<MonsterController>(FindObjectsSortMode.None))
                if (m.Alive && Vector3.Distance(m.transform.position, point) < radius)
                    m.TakeDamage(Random.Range(16, 26), Random.value < 0.15f);
            _casting = false;
        }

        IEnumerator CastHeal()
        {
            if (_casting) yield break;
            _casting = true;
            var nameGo = SpellFx.CastName(transform, "Petit soin");
            var ring = SpellFx.GroundRing(transform, "telegraph_ring", 1.5f,
                new Color(0.6f, 0.95f, 0.6f, 0.85f));
            yield return new WaitForSeconds(0.45f);
            Destroy(nameGo); Destroy(ring);
            yield return SpellFx.SelfHeal(transform);
            int heal = Random.Range(18, 30);
            Hp = Mathf.Min(maxHp, Hp + heal);
            SpellFx.DamageNumber(transform.position + Vector3.up * 2.05f, heal, false, heal: true);
            _casting = false;
        }
    }
}
