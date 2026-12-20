using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.Monstres3D;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Monde.T3;

namespace Aubelia.PortComplet.Gameplay.T3Combat
{
    /// <summary>
    /// Spéciales des 5 boss-gates des Mines (10/20/30/40/50), en
    /// compagnon du MonstreT2 existant (charge télégraphiée, phases
    /// 66/33 % publiées sur EvenementsCombatT2, mort/butin/XP sur
    /// EvenementsCombatT1 : rien de T1/T2 n'est modifié). Ajoute, par
    /// tranche et par phase, des télégraphes au sol esquivables
    /// (ellipse plate rouge doux réservé + nom au-dessus de la tête,
    /// wind-up boss 1,5-2,5 s, jamais &lt; 0,6 s) :
    ///  - anneau de rocs en donut, centre sûr lisible (toutes tranches,
    ///    recharge qui raccourcit à chaque phase) ;
    ///  - piliers de pierre sous cercles télégraphiés autour du joueur
    ///    (dès la phase 2, plus de cercles en phase 3) ;
    ///  - invocation d'adds de la tranche sous cercles télégraphiés
    ///    aux seuils 66/33 % (rat/slime, pas de réapparition).
    /// Silence tissé / voile de silence bloquent ces spéciales
    /// (ZoneSortT3.EstSilencie), l'attaque de base du boss reste.
    /// Victoire : GatesMinesT3.OuvrirGate (tranche suivante ouverte
    /// pour toujours, événement GateChangee) en plus du BossVaincu T2.
    /// Aucun design/son par code : télégraphes du présentateur
    /// existant, sons réels via AubeliaAudio.
    ///
    /// Lisibilité boss (2026-12-16, captures tournée T3) : corps
    /// 2,6 -> 3,35 m en échelle uniforme du sprite existant (jamais
    /// déformé), nameplate remontée/agrandie pour ne plus être
    /// écrasée par le nom d'attaque (ancre DessusTete = hauteur
    /// + 0,38, entre barre + 0,34 et nom + 0,51 : superposition
    /// exacte), anneau de rocs 3,2/8,5 m en zone_disc à pics ->
    /// 2,7/6,6 m en disques doux du présentateur T3, poteaux
    /// d'étaiement du couloir de descente masqués le temps du boss
    /// quand ils tombent dans la zone de combat (restaurés à la
    /// mort/au retrait d'étage, scène jamais modifiée), repères
    /// dorés au pourtour de l'arène seulement, centre dégagé.
    /// </summary>
    [RequireComponent(typeof(MonstreT2))]
    public sealed class BossMinesT3 : MonoBehaviour
    {
        public int EtageBoss { get; private set; }
        public TrancheMinesT3 Tranche { get; private set; }

        // Présentation boss Mines : ~1,86x le joueur (1,8 m), lu de
        // loin en caméra basse sans écraser l'arène (R ~17-21 m).
        const float HauteurBoss = 3.35f;
        const float RayonAnneauInterne = 2.7f;  // centre sûr (mêlée OK)
        const float RayonAnneauExterne = 6.6f;  // diam. 13,2 m, pas 17

        MonstreT2 _boss;
        JoueurT1 _joueur;
        PresentateurVfxT3 _vfx;
        bool _eprouve;
        float _prochainAnneau, _prochainsPiliers;
        bool _specialeEnCours;
        readonly List<GameObject> _etaiementsMasques =
            new List<GameObject>();
        GameObject _reperesArene;

        public void Initialiser(int etageBoss, JoueurT1 joueur,
            PresentateurVfxT3 vfx, bool eprouve)
        {
            EtageBoss = etageBoss;
            Tranche = CatalogueMinesT3.TranchePour(etageBoss);
            _joueur = joueur;
            _vfx = vfx;
            _eprouve = eprouve;
            _prochainAnneau = Time.time + 6f;
            _prochainsPiliers = Time.time + 9f;
            if (_boss == null) _boss = GetComponent<MonstreT2>();
            RestaurerEtaiements(); // ré-initialisation éventuelle
            if (_reperesArene != null) Destroy(_reperesArene);
            _reperesArene = null;
            AppliquerPresentationBoss();
            PreparerArene();
        }

        /// <summary>Corps plus grand/lisible, nameplate propre.
        /// Appelé après MonstreT2.Initialiser (DirecteurCombatT3 et
        /// BootstrapT3Combat) : on re-dérive sprite/capsule/ancres de
        /// la nouvelle hauteur, échelle uniforme seulement.</summary>
        void AppliquerPresentationBoss()
        {
            if (_boss == null || _boss.Definition == null) return;
            var def = _boss.Definition;
            def.Hauteur = HauteurBoss;
            // Même repli sprite que MonstreT2.Initialiser.
            string dossier = def.DossierSpriteEffectif;
            float corpsPx = def.HauteurCorpsPxEffectif;
            if (Resources.Load<Sprite>("AubeliaPerso/" + dossier
                    + "/idle_face") == null)
            { dossier = def.DossierSpriteRepli; corpsPx = def.HauteurCorpsPx; }
            _boss.Anim.Init(dossier, HauteurBoss, corpsPx);
            // Corps sculpté (proxy gardien) re-échellé à la hauteur
            // boss finale, comme le sprite ; absent = repli sprite.
            var sculpte = GetComponent<PresentationMonstreSculpte>();
            if (sculpte) sculpte.Configurer(sculpte.IdFamille, HauteurBoss);
            _boss.Moteur.ConfigurerHauteur(HauteurBoss);
            _boss.Ancres.Configurer(HauteurBoss, def.Element);
            // Nameplate au-dessus du nom d'attaque (DessusTete =
            // hauteur + 0,38) et des dégâts (+ 0,63), agrandie x1,45 :
            // ordre lisible nom / barre / attaque / tête, sans contact.
            var surTete = transform.Find("SurTeteT2");
            if (surTete != null)
            {
                surTete.localPosition =
                    new Vector3(0f, HauteurBoss + 1.02f, 0f);
                surTete.localScale = Vector3.one * 1.45f;
            }
        }

        /// <summary>Arène dégagée + repères de bordure. Seulement si
        /// le boss est bien à son ancrage Monde (XZ générés, offset
        /// d'étage en Y) : en position de repli Bootstrap, on ne
        /// touche à rien et on le dit.</summary>
        void PreparerArene()
        {
            var arene = DonneesMinesT3.GenererEtage(EtageBoss).Salles[1];
            var ancrage = new Vector2(arene.X, arene.Z + arene.R * 0.45f);
            var pos = transform.position;
            if (Vector2.Distance(new Vector2(pos.x, pos.z), ancrage) > 3f)
            {
                Debug.Log("[T3/Boss] Boss hors ancrage Monde : arène " +
                          "non préparée (poteaux/repères inchangés).");
                return;
            }
            DegagerEtaiements(pos);
            if (_vfx != null)
            {
                // Centre d'arène = ancrage boss - R*0,45 en Z (données
                // Monde), sol = y du boss - 0,1 (pose Directeur).
                var centre = new Vector3(arene.X, pos.y - 0.1f, arene.Z);
                _reperesArene = _vfx.ReperesBordureArene(
                    centre, arene.R - 2.2f);
            }
        }

        /// <summary>Masque les poteaux/linteau d'étaiement du même
        /// étage tombés dans la zone de combat (couloir de descente :
        /// ~5 m du poste boss, en plein télégraphe en capture e50).
        /// Réversible : restaurés à la mort du boss et au retrait
        /// d'étage, la scène et les placements de Dave ne bougent pas.</summary>
        void DegagerEtaiements(Vector3 posteBoss)
        {
            foreach (var t in FindObjectsByType<Transform>(
                         FindObjectsSortMode.None))
            {
                if (t.name != "Poteau d'étaiement (bois)"
                    && t.name != "Linteau d'étaiement (planches)")
                    continue;
                var p = t.position;
                // Même étage : poteau +2,3 m / linteau +4,75 m au
                // dessus du sol, étages empilés tous les 14 m.
                if (Mathf.Abs(p.y - posteBoss.y) > 6.5f) continue;
                float dx = p.x - posteBoss.x, dz = p.z - posteBoss.z;
                if (dx * dx + dz * dz > 10.5f * 10.5f) continue;
                _etaiementsMasques.Add(t.gameObject);
                t.gameObject.SetActive(false);
            }
            if (_etaiementsMasques.Count > 0)
                Debug.Log("[T3/Boss] " + _etaiementsMasques.Count +
                          " élément(s) d'étaiement masqué(s) dans " +
                          "l'arène (restaurés à la mort du boss).");
        }

        void RestaurerEtaiements()
        {
            foreach (var go in _etaiementsMasques)
                if (go != null) go.SetActive(true);
            _etaiementsMasques.Clear();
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
            RestaurerEtaiements();
            if (_reperesArene != null) Destroy(_reperesArene);
            _reperesArene = null;
        }

        bool EstCeBoss(string monstreId) =>
            _boss != null && _boss.Definition != null
            && _boss.Definition.IdEffectif == monstreId
            && _boss.Definition.ZoneId == "mines";

        void SurPhase(PhaseBossT2 e)
        {
            if (!EstCeBoss(e.MonstreId) || !_boss.Vivant) return;
            // Adds de tranche sous cercles télégraphiés à chaque seuil.
            StartCoroutine(InvoquerAdds(e.Phase));
            _prochainAnneau = Mathf.Min(_prochainAnneau, Time.time + 3f);
        }

        void SurBossVaincu(BossVaincuT2 e)
        {
            if (!EstCeBoss(e.MonstreId)) return;
            RestaurerEtaiements(); // portique de descente de retour
            GatesMinesT3.OuvrirGate(EtageBoss);
        }

        void Update()
        {
            if (_boss == null || !_boss.Vivant || _joueur == null
                || _specialeEnCours) return;
            if (_boss.Etat == EtatMonstreT2.Patrouille
                || _boss.Etat == EtatMonstreT2.Retour) return;
            if (ZoneSortT3.EstSilencie(_boss)) return; // silence : pas de spéciale
            // Sommeil/enracinement/aveuglement bloquent aussi les
            // spéciales (même règle que les monstres T2).
            if (!_boss.Statuts.PeutAttaqueSpeciale) return;
            float dist = Vector3.Distance(transform.position,
                _joueur.transform.position);
            if (Time.time >= _prochainAnneau && dist < 11f)
            {
                // Recharge d'anneau raccourcie à chaque phase.
                float recharge = _boss.PhaseBoss >= 3 ? 7.5f
                    : _boss.PhaseBoss == 2 ? 9f : 11f;
                _prochainAnneau = Time.time + recharge;
                StartCoroutine(AnneauDeRocs());
            }
            else if (_boss.PhaseBoss >= 2 && Time.time >= _prochainsPiliers
                     && dist < 16f)
            {
                _prochainsPiliers = Time.time
                    + (_boss.PhaseBoss >= 3 ? 8f : 11f);
                StartCoroutine(Piliers());
            }
        }

        int DegatsSpeciale(float mult) =>
            Mathf.Max(1, Mathf.RoundToInt(
                _boss.Definition.Degats * mult));

        IEnumerator AnneauDeRocs()
        {
            _specialeEnCours = true;
            float rayonInterne = RayonAnneauInterne;
            float rayonExterne = RayonAnneauExterne;
            Vector3 centre = transform.position;
            centre.y = _joueur.transform.position.y;
            _vfx.T2.NomAttaqueEnnemie(_boss.Ancres, "Anneau de rocs", 2f);
            var donut = _vfx.TelegrapheAnneauBoss(centre, rayonInterne, rayonExterne);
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

        IEnumerator Piliers()
        {
            _specialeEnCours = true;
            int cercles = _boss.PhaseBoss >= 3 ? 4 : 3;
            var holders = new GameObject[cercles];
            var centres = new Vector3[cercles];
            _vfx.T2.NomAttaqueEnnemie(_boss.Ancres, "Piliers de pierre", 1.8f);
            for (int i = 0; i < cercles; i++)
            {
                Vector3 pos = _joueur.transform.position;
                if (i > 0)
                {
                    float angle = i * Mathf.PI * 2f / cercles
                                  + Random.Range(-0.4f, 0.4f);
                    pos += new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle))
                           * Random.Range(2.5f, 4.5f);
                }
                pos.y = _joueur.transform.position.y;
                centres[i] = pos;
                holders[i] = _vfx.T2.TelegrapheEnnemiSol(pos, 1.75f);
            }
            yield return new WaitForSeconds(1.8f);
            foreach (var h in holders) if (h) Destroy(h);
            _specialeEnCours = false;
            if (!_boss.Vivant) yield break;
            foreach (var centre in centres)
            {
                AubeliaAudio.PlayAt("cbt_impact_lourd_2", centre, 0.7f);
                Vector3 d = _joueur.transform.position - centre; d.y = 0f;
                if (d.magnitude <= 1.75f)
                {
                    _joueur.RecevoirDegats(DegatsSpeciale(1.2f));
                    break; // un seul pilier touche, jamais les 4 en pile
                }
            }
        }

        IEnumerator InvoquerAdds(int phase)
        {
            // Familles de la tranche : cristal dès l'étage 21.
            string famille = EtageBoss >= 30 ? "slime_cristal" : "rat";
            int nombre = phase >= 3 ? 3 : 2;
            for (int i = 0; i < nombre; i++)
            {
                float angle = i * Mathf.PI * 2f / nombre
                              + Random.Range(-0.5f, 0.5f);
                Vector3 pos = transform.position
                    + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 3.8f;
                pos.y = _joueur.transform.position.y;
                var cercle = _vfx.T2.TelegrapheEnnemiSol(pos, 1.1f);
                yield return new WaitForSeconds(1.5f); // télégraphe lisible
                if (cercle) Destroy(cercle);
                if (!_boss.Vivant) yield break;
                var go = new GameObject("AddMines_" + famille);
                go.transform.position = pos + Vector3.up * 0.1f;
                go.AddComponent<DirectionalSpriteAnimator>();
                var add = go.AddComponent<MonstreT2>();
                add.EstAddBoss = true;
                add.Initialiser(
                    CatalogueMinesT3.CreerMonstre(famille, EtageBoss, _eprouve),
                    _joueur, _vfx.T2);
                add.ForcerCible(_joueur, 30f);
            }
        }
    }
}
