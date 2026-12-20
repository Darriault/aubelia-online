using System.Collections;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Monde;

namespace Aubelia.PortComplet.Gameplay.T2Combat
{
    /// <summary>
    /// Pose la tranche T2 classes/sorts/combat dans une scène
    /// forêt/Falaises/Crypte : extension T2 sur le joueur T1 existant
    /// (ou joueur minimal si scène de test), PNJ T2 à leurs ancrages,
    /// packs de monstres espacés par zone et boss seuls dans leur
    /// arène (centre dégagé, packs lâches : règle RO3/Godot). Ne
    /// construit ni monde ni interface : lit les PointAncrageMonde en
    /// scène, replis documentés seulement si l'ancre est absente
    /// (positions de test à remplacer par les ancres du lot Monde T2).
    /// T1 n'est pas modifié : l'extension se greffe sur JoueurT1.
    /// </summary>
    public sealed class BootstrapT2Combat : MonoBehaviour
    {
        [Header("Joueur T2")]
        public int NiveauDepart = 10;
        public string ClasseBaseDepart = "chasseur"; // ecuyer / chasseur
        public string EvolutionDepart = "";          // niveau 10
        public string AccordageDepart = "";          // niveau 8

        [Header("Contenu")]
        public bool PoserPnj = true;
        public bool PoserForet = true;
        public bool PoserFalaises = true;
        public bool PoserCrypte = true;

        public JoueurT1 Joueur { get; private set; }
        public ExtensionJoueurT2 Extension { get; private set; }
        PresentateurVfxT2 _vfx;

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
            Extension = Joueur.GetComponent<ExtensionJoueurT2>()
                        ?? Joueur.gameObject.AddComponent<ExtensionJoueurT2>();
            Extension.DefinirProgressionT2(NiveauDepart, ClasseBaseDepart,
                EvolutionDepart);
            if (!string.IsNullOrEmpty(AccordageDepart))
                Extension.ChoisirAccordage(AccordageDepart);
            _vfx = Joueur.GetComponent<PresentateurVfxT2>();

            if (PoserPnj) PoserTousPnj();
            if (PoserForet) PoserForetPacks();
            if (PoserFalaises) PoserFalaisesPacks();
            if (PoserCrypte) PoserCryptePacks();
        }

        JoueurT1 PoserJoueurMinimal()
        {
            var go = new GameObject("JoueurT1_T2");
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

        void PoserTousPnj()
        {
            foreach (var def in RegistrePnjT2.Tous)
            {
                if (PnjT1.ParId(def.Id) != null) continue; // déjà posé (T1/intégration)
                var go = new GameObject("PNJ_" + def.Id);
                go.transform.position =
                    PositionAncrage(def.AncrageMonde, def.PositionRepli);
                go.AddComponent<DirectionalSpriteAnimator>();
                go.AddComponent<PnjT1>().Initialiser(def, Joueur);
            }
        }

        // Packs Godot (effectifs des SPAWNS, regroupés par ancre) :
        // forêt 6 loups + 1 alpha, 5 dryades, 4 loutres, araignée boss ;
        // Falaises 8 loups + 1 alpha, 4 dryades, 2 chauves-souris,
        // Araignée-mère seule au sommet ; Crypte 4 rats, 3 slimes de
        // cendre, 4 slimes de cristal + 1 ancien, 1 chauve-souris,
        // Veilleur seul dans l'arène du cœur.
        void PoserForetPacks()
        {
            PoserPack(CatalogueMonstresT2.LoupForet, 6,
                "monstres_foret_loups", new Vector3(-18f, 0f, -196f));
            PoserPack(CatalogueMonstresT2.LoupForetElite, 1,
                "monstres_foret_loup_alpha", new Vector3(14f, 0f, -214f));
            PoserPack(CatalogueMonstresT2.DryadeForet, 5,
                "monstres_foret_dryades", new Vector3(-26f, 0f, -224f));
            PoserPack(CatalogueMonstresT2.LoutreForet, 4,
                "monstres_foret_loutres", new Vector3(22f, 0f, -232f));
            PoserPack(CatalogueMonstresT2.AraigneeForet, 1,
                "boss_foret_araignee", new Vector3(0f, 0f, -248f));
        }

        void PoserFalaisesPacks()
        {
            PoserPack(CatalogueMonstresT2.LoupFalaises, 8,
                "monstres_falaises_loups", new Vector3(104f, 0f, -196f));
            PoserPack(CatalogueMonstresT2.LoupFalaisesElite, 1,
                "monstres_falaises_loup_alpha", new Vector3(128f, 0f, -210f));
            PoserPack(CatalogueMonstresT2.DryadeFalaises, 4,
                "monstres_falaises_dryades", new Vector3(96f, 0f, -222f));
            PoserPack(CatalogueMonstresT2.ChauveSouris, 2,
                "monstres_falaises_chauves", new Vector3(120f, 0f, -228f));
            PoserPack(CatalogueMonstresT2.AraigneeMere, 1,
                "boss_falaises_araignee_mere", new Vector3(112f, 0f, -248f));
        }

        void PoserCryptePacks()
        {
            PoserPack(CatalogueMonstresT2.RatCrypte, 4,
                "monstres_crypte_rats", new Vector3(-104f, 0f, -196f));
            PoserPack(CatalogueMonstresT2.SlimeCendre, 3,
                "monstres_crypte_slimes", new Vector3(-124f, 0f, -210f));
            PoserPack(CatalogueMonstresT2.SlimeCristal, 4,
                "monstres_crypte_cristaux", new Vector3(-96f, 0f, -222f));
            PoserPack(CatalogueMonstresT2.SlimeCristalElite, 1,
                "monstres_crypte_cristal_ancien", new Vector3(-128f, 0f, -230f));
            PoserPack(CatalogueMonstresT2.ChauveSourisCrypte, 1,
                "monstres_crypte_chauve", new Vector3(-112f, 0f, -216f));
            PoserPack(CatalogueMonstresT2.Veilleur, 1,
                "boss_crypte_veilleur", new Vector3(-112f, 0f, -248f));
        }

        void PoserPack(DefinitionMonstreT2 def, int nombre, string ancrage,
            Vector3 repli)
        {
            Vector3 centre = PositionAncrage(ancrage, repli);
            for (int i = 0; i < nombre; i++)
            {
                // Pack espacé en anneau, jamais empilé (lisibilité RO3).
                float angle = i * Mathf.PI * 2f / Mathf.Max(1, nombre);
                float rayon = nombre > 1 ? 2.6f : 0f;
                var pos = centre + new Vector3(Mathf.Cos(angle), 0f,
                    Mathf.Sin(angle)) * rayon;
                var go = new GameObject(
                    "MonstreT2_" + def.IdEffectif + "_" + (i + 1));
                go.transform.position = pos + Vector3.up * 0.1f;
                go.AddComponent<DirectionalSpriteAnimator>();
                go.AddComponent<MonstreT2>().Initialiser(def, Joueur, _vfx);
            }
        }
    }
}
