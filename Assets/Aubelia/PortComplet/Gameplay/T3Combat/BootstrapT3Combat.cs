using System.Collections;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Monde;

namespace Aubelia.PortComplet.Gameplay.T3Combat
{
    /// <summary>
    /// Pose la tranche T3 classes/combat dans une scène des Mines :
    /// extension T3 sur le joueur T1 existant (ou minimal en scène de
    /// test), packs de l'étage demandé en 3 groupes lâches espacés
    /// (règle RO3/Godot : centre et échelles dégagés, jamais toute la
    /// salle), boss-gate seul aux étages 10/20/30/40/50, palier sûr
    /// vide aux 5/15/25/35/45. Ne construit ni monde ni interface :
    /// lit les PointAncrageMonde en scène (mines_monstres_a/b/c,
    /// boss_mines_&lt;étage&gt;, spawn_joueur), replis de test
    /// documentés si l'ancre est absente — le lot Monde T3 pose les
    /// ancres réelles par étage.
    /// Arbitrage barre : une seule extension prend les touches 1-5
    /// selon la lignée — Runiste/Pèlerin = T3 (ExtensionJoueurT2
    /// désactivée si présente), Écuyer/Chasseur = T2 (T3 inactive,
    /// mais bestiaire/boss/Éprouvé fonctionnent pour toutes les
    /// classes). Entrée d'étage refusée au-delà de la gate ouverte
    /// (GatesMinesT3), sauf ForcerEtage pour les scènes de test.
    /// </summary>
    public sealed class BootstrapT3Combat : MonoBehaviour
    {
        [Header("Joueur T3")]
        public int NiveauDepart = 20;
        public string ClasseBaseDepart = "runiste"; // runiste / pelerin
        public string EvolutionDepart = "";         // niveau 10
        public string AccordageDepart = "";         // niveau 8
        public bool EprouveDepart;                  // niveau 17

        [Header("Étage des Mines")]
        [Range(1, 50)] public int Etage = 10;
        public bool PoserMonstres = true;
        [Tooltip("Scène de test seulement : ignore la gate de tranche.")]
        public bool ForcerEtage;

        public JoueurT1 Joueur { get; private set; }
        public ExtensionJoueurT3 Extension { get; private set; }
        PresentateurVfxT3 _vfx;

        void Start() => StartCoroutine(Demarrer());

        // Attendre le joueur réel de l'assembleur T1 avant de créer
        // un joueur minimal de test : sinon doublon statue au spawn
        // qui bloque le retour forêt -> Abords (Play 2026-12-16).
        IEnumerator Demarrer()
        {
            float limite = Time.time + 3f;
            while (FindFirstObjectByType<JoueurT1>() == null
                   && Time.time < limite)
                yield return null;
            Joueur = FindFirstObjectByType<JoueurT1>() ?? PoserJoueurMinimal();
            Extension = Joueur.GetComponent<ExtensionJoueurT3>();
            if (Extension == null) Extension = Joueur.gameObject.AddComponent<ExtensionJoueurT3>();
            Extension.DefinirProgressionT3(NiveauDepart, ClasseBaseDepart,
                EvolutionDepart);
            if (!string.IsNullOrEmpty(AccordageDepart))
                Extension.ChoisirAccordage(AccordageDepart);
            if (EprouveDepart) Extension.DefinirEprouve(true);
            _vfx = Joueur.GetComponent<PresentateurVfxT3>();

            ArbitrerBarre();
            if (PoserMonstres) PoserEtage();
        }

        void ArbitrerBarre()
        {
            bool ligneeT3 = ClasseBaseDepart == "runiste"
                            || ClasseBaseDepart == "pelerin";
            var t2 = Joueur.GetComponent<ExtensionJoueurT2>();
            if (ligneeT3)
            {
                Extension.PrendreBarre = true;
                if (t2 != null) { t2.PrendreBarre = false; t2.enabled = false; }
            }
            else
            {
                // Écuyer/Chasseur (dont Pisteur/Fauconnier T2) : T2 garde
                // la barre, T3 ne sert qu'au bestiaire/boss/Éprouvé.
                Extension.PrendreBarre = false;
                Extension.enabled = false;
                if (t2 != null) { t2.enabled = true; t2.PrendreBarre = true; }
            }
        }

        JoueurT1 PoserJoueurMinimal()
        {
            var go = new GameObject("JoueurT1_T3");
            go.transform.position = PositionAncrage("spawn_joueur",
                new Vector3(2.5f, 0.2f, -6.5f)) + Vector3.up * 0.2f;
            go.AddComponent<DirectionalSpriteAnimator>().Init("joueur", 1.8f);
            var joueur = go.AddComponent<JoueurT1>();
            joueur.DefinirProgression(Mathf.Min(10, NiveauDepart),
                ClasseBaseDepart, EvolutionDepart);
            return joueur;
        }

        static Vector3 PositionAncrage(string nom, Vector3 repli)
        {
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (a.Nom == nom) return a.transform.position;
            return repli;
        }

        void PoserEtage()
        {
            int etage = Mathf.Clamp(Etage, 1, CatalogueMinesT3.EtageMax);
            if (!ForcerEtage && !GatesMinesT3.PeutEntrer(etage))
            {
                Debug.LogWarning("Mines étage " + etage + " verrouillé : "
                    + "vaincre le boss-gate de l'étage "
                    + (GatesMinesT3.EtageMaxDebloque) + " d'abord.");
                etage = GatesMinesT3.EtageMaxDebloque;
            }
            bool eprouve = Extension.Eprouve;
            int poses = 0;

            if (CatalogueMinesT3.EstEtageBoss(etage))
            {
                var def = CatalogueMinesT3.CreerBoss(etage, eprouve);
                Vector3 centre = PositionAncrage("boss_mines_" + etage,
                    new Vector3(0f, 0f, -40f - etage));
                var go = new GameObject("BossMines_" + etage + "_" + def.IdEffectif);
                go.transform.position = centre + Vector3.up * 0.1f;
                go.AddComponent<DirectionalSpriteAnimator>();
                go.AddComponent<MonstreT2>().Initialiser(def, Joueur, _vfx.T2);
                go.AddComponent<BossMinesT3>().Initialiser(etage, Joueur, _vfx,
                    eprouve);
                poses = 1;
            }
            else
            {
                string[] familles = CatalogueMinesT3.FamillesPourEtage(etage);
                string[] ancres = { "mines_monstres_a", "mines_monstres_b",
                                    "mines_monstres_c" };
                Vector3[] replis =
                {
                    new Vector3(-14f, 0f, -30f), new Vector3(14f, 0f, -34f),
                    new Vector3(0f, 0f, -48f),
                };
                // 3 packs lâches de 2-3 (effectifs mines.gd : 7-9 par étage).
                for (int pack = 0; pack < familles.Length && pack < 3; pack++)
                {
                    Vector3 centre = PositionAncrage(ancres[pack], replis[pack]);
                    int nombre = pack == 2 ? 3 : 2;
                    for (int i = 0; i < nombre; i++)
                    {
                        var def = CatalogueMinesT3.CreerMonstre(
                            familles[(pack + i) % familles.Length], etage, eprouve);
                        float angle = i * Mathf.PI * 2f / nombre;
                        var pos = centre + new Vector3(Mathf.Cos(angle), 0f,
                            Mathf.Sin(angle)) * 2.4f;
                        var go = new GameObject("MonstreMines_" + def.Id
                            + "_e" + etage + "_" + (poses + 1));
                        go.transform.position = pos + Vector3.up * 0.1f;
                        go.AddComponent<DirectionalSpriteAnimator>();
                        go.AddComponent<MonstreT2>().Initialiser(def, Joueur,
                            _vfx.T2);
                        poses++;
                    }
                }
            }

            EvenementsCombatT3.PublierEtage(new EtageMinesT3
            {
                Etage = etage,
                PalierSur = CatalogueMinesT3.EstPalierSur(etage),
                EtageBoss = CatalogueMinesT3.EstEtageBoss(etage),
                Eprouve = eprouve, NombreMonstres = poses,
            });
        }
    }
}
