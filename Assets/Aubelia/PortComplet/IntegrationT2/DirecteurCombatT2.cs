// Aubelia Online — T2 Intégration (2026-12-15, local seulement).
// Packs et boss T2 posés aux ancrages RÉELS du lot Monde
// (DonneesAncragesT2 : 73 ancrages, clairières dégagées RO3, packs
// espacés >= 18 m, boss seul dans son arène).
//
// Pourquoi pas BootstrapT2Combat.PoserForet/Falaises/Crypte : ses noms
// d'ancres (monstres_foret_loups, boss_foret_araignee,
// monstres_crypte_rats…) ne correspondent à aucun ancrage Monde
// (monstres_loups_ouest/nord, boss_araignee_canopees,
// monstres_rats_sud_ouest/est…) : en scène T2, tous ses packs
// tomberaient sur ses positions de repli de test, hors des clairières
// (défaut de couture entre lots, corrigé ici sans toucher le lot
// Combat : le builder pose BootstrapT2Combat avec PoserPnj/PoserForet/
// PoserFalaises/PoserCrypte = faux, il ne sert qu'à greffer
// ExtensionJoueurT2 sur le joueur T1). Effectifs = ceux du bootstrap
// (SPAWNS Godot), distribués sur les clairières Monde de chaque zone.
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Monde;

namespace Aubelia.PortComplet.IntegrationT2
{
    [DefaultExecutionOrder(650)]
    public sealed class DirecteurCombatT2 : MonoBehaviour
    {
        [Tooltip("foret / falaises / crypte (posé par le builder).")]
        public string zoneId = "foret";

        bool _poses;
        float _timer;

        struct EntreePack
        {
            public string Ancrage;
            public DefinitionMonstreT2 Definition;
            public int Nombre;
            public EntreePack(string ancrage, DefinitionMonstreT2 def,
                              int nombre)
            { Ancrage = ancrage; Definition = def; Nombre = nombre; }
        }

        // Effectifs bootstrap/Godot distribués par clairière Monde.
        static EntreePack[] Table(string zone)
        {
            switch (zone)
            {
                case "foret": return new[]
                {
                    new EntreePack("monstres_loups_ouest",
                        CatalogueMonstresT2.LoupForet, 3),
                    new EntreePack("monstres_loups_nord",
                        CatalogueMonstresT2.LoupForet, 3),
                    new EntreePack("monstres_dryades_centre",
                        CatalogueMonstresT2.DryadeForet, 3),
                    new EntreePack("monstres_dryades_sud_ouest",
                        CatalogueMonstresT2.DryadeForet, 2),
                    new EntreePack("monstres_loutres_berge_est",
                        CatalogueMonstresT2.LoutreForet, 4),
                    new EntreePack("monstres_loup_alpha_est",
                        CatalogueMonstresT2.LoupForetElite, 1),
                    new EntreePack("boss_araignee_canopees",
                        CatalogueMonstresT2.AraigneeForet, 1),
                };
                case "falaises": return new[]
                {
                    new EntreePack("monstres_loups_nord_ouest",
                        CatalogueMonstresT2.LoupFalaises, 4),
                    new EntreePack("monstres_dryades_sud_ouest",
                        CatalogueMonstresT2.DryadeFalaises, 1),
                    new EntreePack("monstres_dryades_sud_ouest",
                        CatalogueMonstresT2.LoupFalaises, 1),
                    new EntreePack("monstres_chauves_centre_nord",
                        CatalogueMonstresT2.ChauveSouris, 2),
                    new EntreePack("monstres_chauves_centre_nord",
                        CatalogueMonstresT2.DryadeFalaises, 1),
                    new EntreePack("monstres_loups_sud_centre",
                        CatalogueMonstresT2.LoupFalaises, 2),
                    new EntreePack("monstres_loups_sud_centre",
                        CatalogueMonstresT2.DryadeFalaises, 1),
                    new EntreePack("monstres_dryades_sud_est",
                        CatalogueMonstresT2.DryadeFalaises, 1),
                    new EntreePack("monstres_dryades_sud_est",
                        CatalogueMonstresT2.LoupFalaises, 1),
                    new EntreePack("monstres_loup_alpha_est",
                        CatalogueMonstresT2.LoupFalaisesElite, 1),
                    new EntreePack("boss_araignee_mere",
                        CatalogueMonstresT2.AraigneeMere, 1),
                };
                case "crypte": return new[]
                {
                    new EntreePack("monstres_rats_sud_ouest",
                        CatalogueMonstresT2.RatCrypte, 2),
                    new EntreePack("monstres_rats_sud_est",
                        CatalogueMonstresT2.RatCrypte, 2),
                    new EntreePack("monstres_chauves_vestibule",
                        CatalogueMonstresT2.ChauveSourisCrypte, 1),
                    new EntreePack("monstres_slimes_poussiere_ouest",
                        CatalogueMonstresT2.SlimeCendre, 2),
                    new EntreePack("monstres_slimes_poussiere_est",
                        CatalogueMonstresT2.SlimeCendre, 1),
                    new EntreePack("monstres_slime_cristal_alcove_ouest",
                        CatalogueMonstresT2.SlimeCristal, 2),
                    new EntreePack("monstres_slime_cristal_alcove_est",
                        CatalogueMonstresT2.SlimeCristalElite, 1),
                    new EntreePack("monstres_slime_cristal_alcove_est",
                        CatalogueMonstresT2.SlimeCristal, 1),
                    // Seuil d'arène : exception d'espacement Godot nommée.
                    new EntreePack("monstres_slime_cristal_seuil",
                        CatalogueMonstresT2.SlimeCristal, 1),
                    new EntreePack("boss_veilleur_brume",
                        CatalogueMonstresT2.Veilleur, 1),
                };
                default: return new EntreePack[0];
            }
        }

        /// <summary>Ancrages de packs attendus (validateur éditeur).</summary>
        public static string[] AncragesAttendus(string zone)
        {
            var noms = new List<string>();
            foreach (var e in Table(zone))
                if (!noms.Contains(e.Ancrage)) noms.Add(e.Ancrage);
            return noms.ToArray();
        }

        void Update()
        {
            if (_poses) return;
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            _timer = 0.25f;
            var joueur = FindFirstObjectByType<JoueurT1>();
            if (joueur == null) return; // BootstrapT1 pas encore passé
            _poses = true;
            PoserPacks(joueur);
        }

        void PoserPacks(JoueurT1 joueur)
        {
            var ancrages = new Dictionary<string, Vector3>();
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (a.ZoneId == zoneId) ancrages[a.Nom] = a.transform.position;

            int poses = 0, manquants = 0;
            foreach (var entree in Table(zoneId))
            {
                if (!ancrages.TryGetValue(entree.Ancrage, out var centre))
                {
                    // Jamais de repli dans le vide : ancrage absent =
                    // défaut nommé, pack non posé (builder à relancer).
                    Debug.LogError("[T2/Intégration] Ancrage pack absent : " +
                        zoneId + "/" + entree.Ancrage +
                        " (relancer Aubelia > T2 > Construire T2 complet).");
                    manquants++;
                    continue;
                }
                for (int i = 0; i < entree.Nombre; i++)
                {
                    float angle = i * Mathf.PI * 2f /
                                  Mathf.Max(1, entree.Nombre);
                    float rayon = entree.Nombre > 1 ? 2.6f : 0f;
                    var pos = centre + new Vector3(Mathf.Cos(angle), 0f,
                        Mathf.Sin(angle)) * rayon;
                    var go = new GameObject("MonstreT2_" +
                        entree.Definition.IdEffectif + "_" +
                        entree.Ancrage + "_" + (i + 1));
                    go.transform.SetParent(transform, false);
                    go.transform.position = pos + Vector3.up * 0.1f;
                    go.AddComponent<DirectionalSpriteAnimator>();
                    go.AddComponent<MonstreT2>()
                      .Initialiser(entree.Definition, joueur);
                    poses++;
                }
            }
            Debug.Log("[T2/Intégration] Packs " + zoneId + " : " + poses +
                      " monstres/boss aux ancrages Monde, " + manquants +
                      " ancrage(s) manquant(s).");
        }
    }
}
