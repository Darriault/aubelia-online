using System.Collections;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Gameplay.T3Combat;

namespace Aubelia.PortComplet.Gameplay.T4Combat
{
    /// <summary>
    /// Spéciales des boss élémentaires (4 boss de branche + Gardien
    /// du Cœur élémentaire niveau 46), en compagnon du MonstreT2
    /// existant (charge télégraphiée, phases 66/33 % publiées sur
    /// EvenementsCombatT2, mort/butin/XP sur EvenementsCombatT1,
    /// boss vaincu sur EvenementsCombatT2 : rien de T1/T2/T3 n'est
    /// modifié). Ajoute, par phase, des télégraphes au sol
    /// esquivables (ellipse plate rouge doux réservé + nom au-dessus
    /// de la tête, wind-up boss 1,5-2,5 s, jamais &lt; 0,6 s) :
    ///  - anneau élémentaire en donut, centre sûr lisible (recharge
    ///    qui raccourcit à chaque phase) ;
    ///  - cercles élémentaires sous le joueur dès la phase 2
    ///    (3 puis 4 cercles, un seul touche) ;
    ///  - invocation d'adds de la carte sous cercles télégraphiés
    ///    aux seuils 66/33 % (pas de réapparition).
    /// Gardien du Cœur : « tous les éléments y battent ensemble »
    /// (toast Godot du Cœur) — son élément tourne avec les phases,
    /// annoncé au joueur (TexteEtat + ElementBossChange T4) pour
    /// qu'il change d'accordage/sort en connaissance :
    /// phase 1 lumière (faible ombre), phase 2 feu (faible
    /// eau/terre), phase 3 ombre (faible lumière). La faiblesse
    /// suit l'élément (Definition + Ancres mis à jour, source unique
    /// des dégâts : les extensions lisent Definition.Element).
    /// Silence tissé / voile de silence bloquent ces spéciales
    /// (ZoneSortT3.EstSilencie), l'attaque de base du boss reste.
    /// Victoire : BossElementairesT4.MarquerVaincu (flag Godot posé
    /// pour toujours, événement T4) en plus du BossVaincu T2.
    /// Aucun design/son par code : télégraphes du présentateur
    /// existant, sons réels via AubeliaAudio.
    /// </summary>
    [RequireComponent(typeof(MonstreT2))]
    public sealed class BossElementaireT4 : MonoBehaviour
    {
        public CarteElementaireDefT4 Carte { get; private set; }
        public bool EstGardienDuCoeur => Carte != null && Carte.Id == "coeur";

        // Rotation du Gardien du Cœur par phase (1, 2, 3).
        static readonly string[] ElementsGardien =
            { "lumiere", "feu", "ombre" };
        static readonly string[] NomsAnneauGardien =
            { "Anneau d'aurore", "Anneau de braise", "Anneau de brume" };

        MonstreT2 _boss;
        JoueurT1 _joueur;
        PresentateurVfxT2 _vfx;
        bool _eprouve;
        float _prochainAnneau, _prochainsCercles;
        bool _specialeEnCours;

        public void Initialiser(CarteElementaireDefT4 carte,
            JoueurT1 joueur, PresentateurVfxT2 vfx, bool eprouve)
        {
            Carte = carte;
            _joueur = joueur;
            _vfx = vfx;
            _eprouve = eprouve;
            _prochainAnneau = Time.time + 6f;
            _prochainsCercles = Time.time + 9f;
            if (EstGardienDuCoeur) AppliquerElementPhase(1);
        }

        void Awake() => _boss = GetComponent<MonstreT2>();

        void OnEnable()
        {
            EvenementsCombatT2.PhaseBossChangee += SurPhase;
            EvenementsCombatT2.BossVaincu += SurBossVaincu;
        }

        void OnDisable()
        {
            EvenementsCombatT2.PhaseBossChangee -= SurPhase;
            EvenementsCombatT2.BossVaincu -= SurBossVaincu;
        }

        bool EstCeBoss(string monstreId) =>
            _boss != null && _boss.Definition != null && Carte != null
            && _boss.Definition.IdEffectif == monstreId
            && _boss.Definition.ZoneId == Carte.Id;

        void SurPhase(PhaseBossT2 e)
        {
            if (!EstCeBoss(e.MonstreId) || !_boss.Vivant) return;
            if (EstGardienDuCoeur) AppliquerElementPhase(e.Phase);
            // Adds de la carte sous cercles télégraphiés à chaque seuil.
            StartCoroutine(InvoquerAdds(e.Phase));
            _prochainAnneau = Mathf.Min(_prochainAnneau, Time.time + 3f);
        }

        void SurBossVaincu(BossVaincuT2 e)
        {
            if (!EstCeBoss(e.MonstreId)) return;
            BossElementairesT4.MarquerVaincu(Carte, e.Position);
        }

        /// <summary>
        /// Rotation d'élément du Gardien : définition, faiblesses et
        /// ancres changent ensemble, le joueur est prévenu (nom
        /// d'état + événement T4 avec les nouvelles faiblesses).
        /// </summary>
        void AppliquerElementPhase(int phase)
        {
            int i = Mathf.Clamp(phase, 1, 3) - 1;
            string element = ElementsGardien[i];
            if (_boss.Definition != null)
            {
                _boss.Definition.Element = element;
                _boss.Definition.Faiblesses =
                    CatalogueElementaireT4.FaiblessesPour(element);
            }
            if (_boss.Ancres != null) _boss.Ancres.Element = element;
            if (_vfx != null && _boss.Ancres != null)
                _vfx.TexteEtat(_boss.Ancres,
                    "Le Cœur bat en " + NomElement(element) + " !");
            EvenementsCombatT4.PublierElementBoss(new ElementBossT4
            {
                MonstreId = "gardien_coeur_elementaire",
                NomAffiche = Carte.BossNom, CarteId = Carte.Id,
                Phase = phase, ElementId = element,
                Faiblesses = CatalogueElementaireT4.FaiblessesPour(element),
                Position = transform.position,
            });
        }

        static string NomElement(string element)
        {
            switch (element)
            {
                case "lumiere": return "lumière";
                case "feu": return "braise";
                case "ombre": return "brume";
                case "eau": return "rosée";
                case "terre": return "pierre";
                case "nature": return "sève";
                case "vent": return "vent";
                default: return element;
            }
        }

        string NomAnneau()
        {
            if (EstGardienDuCoeur)
                return NomsAnneauGardien[
                    Mathf.Clamp(_boss.PhaseBoss, 1, 3) - 1];
            return "Anneau de " + NomElement(Carte.Element);
        }

        string NomCercles()
        {
            string element = EstGardienDuCoeur
                ? ElementsGardien[Mathf.Clamp(_boss.PhaseBoss, 1, 3) - 1]
                : Carte.Element;
            return "Éclats de " + NomElement(element);
        }

        void Update()
        {
            if (_boss == null || !_boss.Vivant || _joueur == null
                || _specialeEnCours || Carte == null) return;
            if (_boss.Etat == EtatMonstreT2.Patrouille
                || _boss.Etat == EtatMonstreT2.Retour) return;
            if (ZoneSortT3.EstSilencie(_boss)) return; // silence : pas de spéciale
            // Sommeil/enracinement/aveuglement bloquent aussi les
            // spéciales (même règle que les monstres T2).
            if (!_boss.Statuts.PeutAttaqueSpeciale) return;
            float dist = Vector3.Distance(transform.position,
                _joueur.transform.position);
            if (Time.time >= _prochainAnneau && dist < 14f)
            {
                // Recharge d'anneau raccourcie à chaque phase.
                float recharge = _boss.PhaseBoss >= 3 ? 7.5f
                    : _boss.PhaseBoss == 2 ? 9f : 11f;
                _prochainAnneau = Time.time + recharge;
                StartCoroutine(AnneauElementaire());
            }
            else if (_boss.PhaseBoss >= 2 && Time.time >= _prochainsCercles
                     && dist < 16f)
            {
                _prochainsCercles = Time.time
                    + (_boss.PhaseBoss >= 3 ? 8f : 11f);
                StartCoroutine(CerclesElementaires());
            }
        }

        int DegatsSpeciale(float mult) =>
            Mathf.Max(1, Mathf.RoundToInt(
                _boss.Definition.Degats * mult));

        IEnumerator AnneauElementaire()
        {
            _specialeEnCours = true;
            float rayonInterne = 3.2f, rayonExterne = 8.5f;
            Vector3 centre = transform.position;
            centre.y = _joueur.transform.position.y;
            _vfx.NomAttaqueEnnemie(_boss.Ancres, NomAnneau(), 2f);
            var donut = _vfx.AnneauDonutEnnemi(centre, rayonInterne,
                rayonExterne);
            yield return new WaitForSeconds(2f); // wind-up boss lisible
            if (donut) Destroy(donut);
            _specialeEnCours = false;
            if (!_boss.Vivant) yield break;
            AubeliaAudio.PlayAt("cbt_impact_lourd_1", centre, 0.8f);
            Vector3 d = _joueur.transform.position - centre; d.y = 0f;
            // Centre sûr : rester près du boss évite l'anneau.
            if (d.magnitude >= rayonInterne && d.magnitude <= rayonExterne)
                _joueur.RecevoirDegats(DegatsSpeciale(1.4f));
        }

        IEnumerator CerclesElementaires()
        {
            _specialeEnCours = true;
            int cercles = _boss.PhaseBoss >= 3 ? 4 : 3;
            var holders = new GameObject[cercles];
            var centres = new Vector3[cercles];
            _vfx.NomAttaqueEnnemie(_boss.Ancres, NomCercles(), 1.8f);
            for (int i = 0; i < cercles; i++)
            {
                Vector3 pos = _joueur.transform.position;
                if (i > 0)
                {
                    float angle = i * Mathf.PI * 2f / cercles
                                  + Random.Range(-0.4f, 0.4f);
                    pos += new Vector3(Mathf.Cos(angle), 0f,
                        Mathf.Sin(angle)) * Random.Range(2.5f, 4.5f);
                }
                pos.y = _joueur.transform.position.y;
                centres[i] = pos;
                holders[i] = _vfx.TelegrapheEnnemiSol(pos, 1.9f);
            }
            yield return new WaitForSeconds(1.8f);
            foreach (var h in holders) if (h) Destroy(h);
            _specialeEnCours = false;
            if (!_boss.Vivant) yield break;
            foreach (var centre in centres)
            {
                AubeliaAudio.PlayAt("cbt_impact_lourd_2", centre, 0.7f);
                Vector3 d = _joueur.transform.position - centre; d.y = 0f;
                if (d.magnitude <= 1.9f)
                {
                    _joueur.RecevoirDegats(DegatsSpeciale(1.2f));
                    break; // un seul cercle touche, jamais les 4 en pile
                }
            }
        }

        IEnumerator InvoquerAdds(int phase)
        {
            // Familles de la carte, cyclées (packs Godot).
            int nombre = phase >= 3 ? 3 : 2;
            for (int i = 0; i < nombre; i++)
            {
                float angle = i * Mathf.PI * 2f / nombre
                              + Random.Range(-0.5f, 0.5f);
                Vector3 pos = transform.position
                    + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle))
                    * 3.4f;
                pos.y = _joueur.transform.position.y;
                var cercle = _vfx.TelegrapheEnnemiSol(pos, 1.1f);
                yield return new WaitForSeconds(1.5f); // télégraphe lisible
                if (cercle) Destroy(cercle);
                if (!_boss.Vivant) yield break;
                var def = CatalogueElementaireT4.CreerMonstre(Carte, i,
                    false, _eprouve);
                var go = new GameObject("AddElementaire_" + def.Id);
                go.transform.position = pos + Vector3.up * 0.1f;
                go.AddComponent<DirectionalSpriteAnimator>();
                var add = go.AddComponent<MonstreT2>();
                add.EstAddBoss = true;
                add.Initialiser(def, _joueur, _vfx);
                add.ForcerCible(_joueur, 30f);
            }
        }
    }
}
