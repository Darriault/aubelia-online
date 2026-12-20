
using System.Collections;
using UnityEngine;
using Aubelia.Physique;
using Aubelia.Audio;

namespace Aubelia.Personnage
{
    public class MonsterController : MonoBehaviour
    {
        public string displayName = "Slime de seve";
        public int maxHp = 60;
        public int Hp { get; private set; }
        public bool Alive => Hp > 0;
        public float heightUnits = 1.15f;
        public Transform target; // joueur
        public DirectionalSpriteAnimator Anim { get; private set; }

        Vector3 _home; float _attackCd; GameObject _hpBarBg, _hpBarFill; TextMesh _nameLabel;
        MoteurPhysiquePersonnage _moteur; EffetsElementaires _effets;

        void Awake()
        {
            Anim = GetComponent<DirectionalSpriteAnimator>();
            // Physique optionnelle : si un moteur est present (scene physique),
            // le monstre glisse sur la glace, brule dans le feu, nage, etc.
            // Sans moteur (scene combat), ancien deplacement direct inchange.
            _moteur = GetComponent<MoteurPhysiquePersonnage>();
            if (_moteur)
            {
                _moteur.vitesseMarche = 2.6f; _moteur.vitesseCourse = 3.6f;
                _moteur.ConfigurerHauteur(heightUnits > 0f ? heightUnits : 1.35f);
                _effets = GetComponent<EffetsElementaires>()
                          ?? gameObject.AddComponent<EffetsElementaires>();
                _effets.Degats += (montant, source) => TakeDamage(montant, false);
                _moteur.DegatsChute += montant => TakeDamage(montant, false);
            }
        }
        public void Init(string name, float height, int hp)
        {
            displayName = name; heightUnits = height; maxHp = hp; Hp = hp;
            if (_moteur) _moteur.ConfigurerHauteur(height);
            _home = transform.position; BuildOverhead();
        }

        void BuildOverhead()
        {
            // Nom + barre seulement quand proche/cible (fondu gere dans Update).
            var holder = new GameObject("Overhead"); holder.transform.SetParent(transform, false);
            holder.transform.localPosition = new Vector3(0f, heightUnits + 0.35f, 0f);
            holder.AddComponent<BillboardYaw>();
            var nameGo = new GameObject("Nom"); nameGo.transform.SetParent(holder.transform, false);
            nameGo.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            _nameLabel = nameGo.AddComponent<TextMesh>();
            _nameLabel.text = displayName; _nameLabel.fontSize = 40; _nameLabel.characterSize = 0.04f;
            _nameLabel.anchor = TextAnchor.MiddleCenter; _nameLabel.fontStyle = FontStyle.Bold;
            _nameLabel.color = new Color(1f, 0.96f, 0.88f);
            _hpBarBg = Bar(holder.transform, new Color(0.16f, 0.12f, 0.09f, 0.85f), 0.9f, 0f);
            _hpBarFill = Bar(holder.transform, new Color(0.62f, 0.85f, 0.42f, 0.95f), 0.86f, -0.01f);
            RefreshBar();
        }

        static GameObject Bar(Transform parent, Color c, float w, float z)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, z);
            go.transform.localScale = new Vector3(w, 0.09f, 1f);
            var m = new Material(Shader.Find("Sprites/Default")); m.color = c;
            go.GetComponent<MeshRenderer>().material = m;
            return go;
        }

        void RefreshBar()
        {
            float r = Mathf.Clamp01((float)Hp / maxHp);
            _hpBarFill.transform.localScale = new Vector3(0.86f * r, 0.09f, 1f);
            _hpBarFill.transform.localPosition = new Vector3(-0.43f * (1f - r), 0f, -0.01f);
        }

        public void TakeDamage(int amount, bool crit)
        {
            if (!Alive) return;
            Hp = Mathf.Max(0, Hp - amount); RefreshBar();
            SpellFx.DamageNumber(transform.position + Vector3.up * (heightUnits + 0.55f), amount, crit);
            StartCoroutine(HitFlash());
            if (!Alive) { AubeliaAudio.PlayAt("cbt_mort", transform.position, 0.7f);
                StartCoroutine(DieAndRespawn()); }
        }

        IEnumerator HitFlash()
        {
            Anim.Flash(new Color(1f, 0.55f, 0.45f));
            yield return new WaitForSeconds(0.12f);
            Anim.ResetTint();
        }

        IEnumerator DieAndRespawn()
        {
            Anim.Moving = false;
            for (float s = 1f; s > 0f; s -= Time.deltaTime * 2.2f)
            { transform.localScale = Vector3.one * s; yield return null; }
            yield return new WaitForSeconds(3.5f);
            if (_moteur) _moteur.Teleporter(_home); else transform.position = _home;
            transform.localScale = Vector3.one;
            Hp = maxHp; RefreshBar();
        }

        void Update()
        {
            if (!Alive || target == null) return;
            var to = target.position - transform.position; to.y = 0f;
            float dist = to.magnitude;
            bool show = dist < 9f;
            _hpBarBg.SetActive(show); _hpBarFill.SetActive(show); _nameLabel.gameObject.SetActive(show);
            _attackCd -= Time.deltaTime;
            if (_moteur)
            {
                Anim.VitesseHorizontale = _moteur.VitesseHorizontale;
                Anim.VitesseVerticale = _moteur.Velocite.y;
                Anim.EnLAir = _moteur.Etat == EtatPersonnage.EnLAir;
                Anim.Nage = _moteur.Etat == EtatPersonnage.Nage
                            || _moteur.Etat == EtatPersonnage.SousLEau;
                Anim.Glisse = _moteur.Glisse;
                Anim.Enfoncement = _moteur.AuSol ? _moteur.Proprietes.enfoncement : 0f;
                Anim.HauteurAuDessusSol = _moteur.HauteurAuDessusSol;
                if (_moteur.VitesseHorizontale > 0.35f) Anim.Moving = true;
            }
            if (dist > 1.45f && dist < 10f)
            {
                Anim.Moving = true; Anim.FaceTowards(to);
                if (_moteur) _moteur.DefinirIntention(to.normalized, false, false);
                else transform.position += to.normalized * 1.55f * Time.deltaTime;
            }
            else
            {
                Anim.Moving = false;
                if (_moteur) _moteur.DefinirIntention(Vector3.zero, false, false);
                if (dist <= 1.45f)
                {
                    Anim.FaceTowards(to);
                    if (_attackCd <= 0f && !Anim.Attacking)
                    {
                        _attackCd = 1.7f;
                        var pc = target.GetComponent<PlayerController>();
                        Anim.PlayAttack(() => { if (pc) pc.TakeDamage(Random.Range(4, 9)); });
                    }
                }
            }
        }
    }
}
