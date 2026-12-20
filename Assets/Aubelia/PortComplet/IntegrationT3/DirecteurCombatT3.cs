// Aubelia Online — T3 Intégration (2026-12-15, local seulement).
// Packs et boss des Mines posés aux ancrages RÉELS du lot Monde T3
// (DonneesMinesT3 : monstres_e{étage}_pack{n}, boss_e{étage}, 576
// ancrages, packs espacés >= 18 m, arène boss vide, palier sûr vide),
// étage courant seulement : les 10 étages d'une scène-tranche sont
// empilés en y, poser les 10 d'un coup = ~70 monstres actifs et des
// aggros à travers les planchers. Le pont appelle PoserEtage à
// chaque descente/remontée/ascenseur ; l'étage précédent est retiré
// (réapparition 14 s du moteur MonstreT2 pour les packs vivants).
//
// Pourquoi pas BootstrapT3Combat.PoserMonstres : ses ancres
// (mines_monstres_a/b/c, boss_mines_<étage>) ne correspondent à
// aucun ancrage Monde : tous ses packs tomberaient sur ses positions
// de repli de test (couture entre lots, corrigée ici sans toucher le
// lot Combat : le builder pose BootstrapT3Combat avec
// PoserMonstres = faux, il ne sert qu'à greffer ExtensionJoueurT3 et
// arbitrer la barre 1-5 selon la lignée).
//
// Couture cibles de quête : le bestiaire combat connaît 4 familles
// (rat, slime_poussiere, chauve_souris, slime_cristal, boss
// gardien_<étage>) ; la chaîne quêtes T3 demande des variantes par
// tranche (rat_galerie, taupe_acier, araignee_galerie,
// golem_braise_mines, boss_mines_20…). Le directeur pose donc
// IdQuete + ZoneId (tranche mines_1_10…) + butin alignés sur la
// quête de la tranche : un kill compte exactement là où la quête
// l'attend, art de repli des familles inchangé (défaut nommé).
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Gameplay.T3Combat;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T3;

namespace Aubelia.PortComplet.IntegrationT3
{
    [DefaultExecutionOrder(650)]
    public sealed class DirecteurCombatT3 : MonoBehaviour
    {
        [Tooltip("Tranche de la scène (0..4), posée par le builder.")]
        public int trancheIndex;

        readonly List<GameObject> _poses = new List<GameObject>();
        int _etagePose = -1;
        public int EtagePose => _etagePose;

        /// <summary>Cible de quête d'une famille combat à un étage
        /// (couture Combat -> Quêtes, vérifiée par le validateur).</summary>
        public static string CibleQuete(string famille, int etage)
        {
            int tranche = DonneesMinesT3.TrancheIndexPourEtage(etage);
            switch (famille)
            {
                case "rat":
                    return tranche == 0 ? "rat_galerie"
                         : tranche == 1 ? "taupe_acier"
                         : tranche == 2 ? "taupe_argent"
                         : "taupe_adamantite";
                case "chauve_souris":
                    return tranche == 1 || tranche == 3
                        ? "araignee_galerie" : "chauve_souris";
                case "slime_poussiere":
                    return tranche == 1 ? "golem_braise_mines"
                         : tranche == 3 ? "golem_adamantite"
                         : tranche == 4 ? "golem_coeur"
                         : "slime_poussiere";
                default:
                    return famille; // slime_cristal partout
            }
        }

        /// <summary>Nom affiché de la variante de tranche (le corps
        /// reste le sprite de repli de la famille, défaut nommé).</summary>
        public static string NomVariante(string cibleQuete) => cibleQuete switch
        {
            "rat_galerie" => "Rat des galeries",
            "taupe_acier" => "Taupe d'acier",
            "taupe_argent" => "Taupe d'argent",
            "taupe_adamantite" => "Taupe d'adamantite",
            "araignee_galerie" => "Araignée des galeries",
            "golem_braise_mines" => "Golem de braise",
            "golem_adamantite" => "Golem d'adamantite",
            "golem_coeur" => "Golem du seuil",
            _ => "",
        };

        /// <summary>Cible de quête du boss d'un étage x10 : gardien
        /// (10, id Godot) puis boss_mines_<étage> (20/30/40/50).</summary>
        public static string CibleBoss(int etageBoss) =>
            etageBoss <= 10 ? "gardien" : "boss_mines_" + etageBoss;

        /// <summary>Relique ramassée à la victoire (objectif Collecter
        /// ordonné après le kill, signalée par le pont).</summary>
        public static string ReliqueBoss(int etageBoss) => etageBoss switch
        {
            10 => "relique_gardien",
            20 => "relique_acier",
            30 => "relique_argent",
            40 => "relique_adamantite",
            _ => "relique_coeur_montagne",
        };

        /// <summary>Butin aligné quête : cuir renforcé là où la chaîne
        /// le demande (11-20), cristal de la tranche là où elle le
        /// collecte (éclat 1-10, azur 21-30, astral 41-50).</summary>
        static (string, float)[] ButinAligne(string famille, int etage)
        {
            int tranche = DonneesMinesT3.TrancheIndexPourEtage(etage);
            string cristal = tranche == 0 ? "eclat_cristal"
                           : tranche == 2 ? "cristal_azur"
                           : tranche == 4 ? "cristal_astral"
                           : DonneesMinesT3.Cristaux[
                                 DonneesMinesT3.GenererEtage(etage)
                                     .PalierCristal - 1];
            string minerai = DonneesMinesT3.Minerais[
                DonneesMinesT3.GenererEtage(etage).PalierMinerai - 1];
            switch (famille)
            {
                case "slime_cristal":
                    return new[] { (cristal, 0.40f), ("eclat_cristal", 0.20f) };
                case "rat":
                    return tranche >= 1
                        ? new[] { ("cuir_renforce", 0.35f), (minerai, 0.10f) }
                        : new[] { ("cuir", 0.25f), (minerai, 0.08f) };
                case "chauve_souris":
                    return tranche == 1 || tranche == 3
                        ? new[] { ("cuir_renforce", 0.30f) }
                        : new[] { (cristal, 0.08f) };
                default:
                    return new[] { (minerai, 0.20f) };
            }
        }

        /// <summary>Pose packs/boss de l'étage courant aux ancrages
        /// Monde. bossDejaVaincu : pas de réapparition du boss-gate
        /// (sauf contrat gardien actif, décidé par le pont).</summary>
        public void PoserEtage(int etage, JoueurT1 joueur, bool eprouve,
                               bool bossDejaVaincu)
        {
            RetirerEtage();
            _etagePose = etage;
            if (joueur == null) return;
            var ancrages = new Dictionary<string, Transform>();
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (a.ZoneId == "mines") ancrages[a.Nom] = a.transform;

            // Le pont peut poser l'étage avant l'Awake de
            // l'ExtensionJoueurT3 (ordre Awake/Start) : poser le
            // présentateur ici comme elle le fait, sinon les
            // spéciales boss (BossMinesT3) ne sont jamais posées.
            var vfx = joueur.GetComponent<PresentateurVfxT3>();
            if (vfx == null)
                vfx = joueur.gameObject.AddComponent<PresentateurVfxT3>();
            string zoneTranche = "mines_"
                + DonneesMinesT3.Tranches[trancheIndex].Debut + "_"
                + DonneesMinesT3.Tranches[trancheIndex].Fin;
            int poses = 0;

            if (CatalogueMinesT3.EstEtageBoss(etage))
            {
                if (bossDejaVaincu)
                {
                    Debug.Log("[T3/Intégration] Étage " + etage +
                              " : boss-gate déjà vaincu, arène vide, " +
                              "descente ouverte.");
                    return;
                }
                string nom = "boss_e" + etage;
                if (!ancrages.TryGetValue(nom, out var ancreBoss))
                {
                    Debug.LogError("[T3/Intégration] Ancrage boss absent : "
                                   + nom + " (relancer le builder T3).");
                    return;
                }
                var defBoss = CatalogueMinesT3.CreerBoss(etage, eprouve);
                defBoss.IdQuete = CibleBoss(etage);
                defBoss.ZoneId = zoneTranche;
                var goBoss = new GameObject("BossMines_" + etage + "_"
                                            + defBoss.IdQuete);
                goBoss.transform.SetParent(transform, false);
                goBoss.transform.position = ancreBoss.position
                                            + Vector3.up * 0.1f;
                goBoss.AddComponent<DirectionalSpriteAnimator>();
                goBoss.AddComponent<MonstreT2>()
                      .Initialiser(defBoss, joueur, vfx != null ? vfx.T2 : null);
                if (vfx != null)
                    goBoss.AddComponent<BossMinesT3>()
                          .Initialiser(etage, joueur, vfx, eprouve);
                else
                    Debug.LogWarning("[T3/Intégration] PresentateurVfxT3 " +
                                     "absent : spéciales boss non posées.");
                _poses.Add(goBoss);
                poses = 1;
            }
            else if (!CatalogueMinesT3.EstPalierSur(etage))
            {
                string[] familles = CatalogueMinesT3.FamillesPourEtage(etage);
                // Ancrages packs Monde de l'étage (2-4, centres dégagés).
                var packs = new List<string>();
                foreach (var a in DonneesMinesT3.GenererEtage(etage).Ancrages)
                    if (a.Type == TypeAncrage.Monstre) packs.Add(a.Nom);
                for (int p = 0; p < packs.Count; p++)
                {
                    if (!ancrages.TryGetValue(packs[p], out var centre))
                    {
                        Debug.LogError("[T3/Intégration] Ancrage pack " +
                                       "absent : " + packs[p] +
                                       " (relancer le builder T3).");
                        continue;
                    }
                    // 2-3 par pack, familles en rotation : chaque
                    // cible de quête de la tranche est présente à
                    // chaque étage de combat (respawn 14 s en plus).
                    int nombre = p == packs.Count - 1 ? 3 : 2;
                    for (int i = 0; i < nombre; i++)
                    {
                        string famille = familles[(p + i) % familles.Length];
                        var def = CatalogueMinesT3.CreerMonstre(
                            famille, etage, eprouve);
                        def.IdQuete = CibleQuete(famille, etage);
                        def.ZoneId = zoneTranche;
                        string nomVariante = NomVariante(def.IdQuete);
                        if (nomVariante.Length > 0)
                            def.NomAffiche = nomVariante;
                        def.ButinChance = ButinAligne(famille, etage);
                        float angle = i * Mathf.PI * 2f / nombre;
                        var pos = centre.position + new Vector3(
                            Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 2.4f;
                        var go = new GameObject("MonstreMines_"
                            + def.IdQuete + "_e" + etage + "_" + (poses + 1));
                        go.transform.SetParent(transform, false);
                        go.transform.position = pos + Vector3.up * 0.1f;
                        go.AddComponent<DirectionalSpriteAnimator>();
                        go.AddComponent<MonstreT2>().Initialiser(
                            def, joueur, vfx != null ? vfx.T2 : null);
                        _poses.Add(go);
                        poses++;
                    }
                }
            }
            Debug.Log("[T3/Intégration] Étage " + etage + " : " + poses +
                      " monstre(s)/boss aux ancrages Monde"
                      + (eprouve ? " (Éprouvé)" : "") + ".");
        }

        public void RetirerEtage()
        {
            foreach (var go in _poses)
                if (go != null) Destroy(go);
            _poses.Clear();
            // Adds de boss invoqués à l'étage précédent.
            foreach (var m in FindObjectsByType<MonstreT2>(
                         FindObjectsSortMode.None))
                if (m.EstAddBoss) Destroy(m.gameObject);
            _etagePose = -1;
        }
    }
}
