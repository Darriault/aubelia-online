using System.Collections;
using UnityEngine;
using Aubelia.Personnage;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T2Combat;
using Aubelia.PortComplet.Monde;

namespace Aubelia.PortComplet.Gameplay.T4Combat
{
    /// <summary>
    /// Pose la tranche T4 combat/spécialisation dans une scène du
    /// monde élémentaire : extension spécialisation sur le joueur T1
    /// existant (ou minimal en scène de test, barre 1-5 laissée à
    /// T2/T3), packs de la carte demandée en 3 groupes lâches
    /// espacés (règle RO3/Godot : centre dégagé, jamais toute la
    /// carte), élite gardienne de la gate, boss de branche ou
    /// Gardien du Cœur si la carte en a un et qu'il n'est pas déjà
    /// vaincu (flag Godot). Mode donjon : session multi-éléments
    /// (solo par défaut, hook groupe via DefinirSourceGroupe),
    /// packs de la première aile + boss final.
    /// Ne construit ni monde ni interface : lit les
    /// PointAncrageMonde en scène (elem_monstres_a/b/c,
    /// elem_elite_gate, boss_zone, spawn_joueur), replis de test
    /// documentés si l'ancre est absente — le lot Monde T4 pose les
    /// ancres réelles par carte. La gate d'accordage de la carte est
    /// publiée (GateChangee T4) : l'ouverture physique appartient
    /// aux portes élémentaires existantes (PorteElementaireAubelia).
    /// </summary>
    public sealed class BootstrapT4Combat : MonoBehaviour
    {
        [Header("Joueur T4")]
        public int NiveauDepart = 30;
        public string ClasseEvolutionDepart = ""; // niveau 10
        public string AccordageDepart = "";       // braise/rosee/brume/pierre
        public bool DeblocageSpecialisation;      // boss 30 des Mines
        public string BrancheDepart = "";         // spécialisation niveau 30
        public bool EprouveDepart;                // niveau 17

        [Header("Carte élémentaire (6 + 12)")]
        public string CarteId = "hiver";
        public bool PoserMonstres = true;
        public bool PoserEliteGate = true;
        public bool PoserBoss = true;
        [Tooltip("Scène de test seulement : repose un boss déjà vaincu.")]
        public bool ForcerBoss;

        [Header("Donjon multi-éléments (optionnel)")]
        public string DonjonId = ""; // vide = carte libre

        public JoueurT1 Joueur { get; private set; }
        public ExtensionSpecialisationT4 Specialisation { get; private set; }
        public SessionDonjonT4 SessionDonjon { get; private set; }
        PresentateurVfxT2 _vfx;
        ISourceGroupeT4 _sourceGroupe;

        /// <summary>Hook groupe : l'intégration fournit les membres.</summary>
        public void DefinirSourceGroupe(ISourceGroupeT4 source) =>
            _sourceGroupe = source;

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
            Joueur = FindFirstObjectByType<JoueurT1>()
                     ?? PoserJoueurMinimal();
            Specialisation =
                Joueur.GetComponent<ExtensionSpecialisationT4>()
                ?? Joueur.gameObject
                    .AddComponent<ExtensionSpecialisationT4>();
            Specialisation.Niveau = NiveauDepart;
            Specialisation.ClasseEvolutionId = ClasseEvolutionDepart;
            Specialisation.AccordageId = AccordageDepart;
            Specialisation.DeblocageSpecialisation =
                DeblocageSpecialisation;
            Specialisation.Synchroniser();
            if (!string.IsNullOrEmpty(BrancheDepart))
                Specialisation.Restaurer(ClasseEvolutionDepart,
                    BrancheDepart, DeblocageSpecialisation);
            _vfx = Joueur.GetComponent<PresentateurVfxT2>()
                   ?? Joueur.gameObject.AddComponent<PresentateurVfxT2>();

            if (!string.IsNullOrEmpty(DonjonId)) PoserDonjon();
            else if (PoserMonstres) PoserCarte();
        }

        JoueurT1 PoserJoueurMinimal()
        {
            var go = new GameObject("JoueurT1_T4");
            go.transform.position = PositionAncrage("spawn_joueur",
                new Vector3(2.5f, 0.2f, -6.5f)) + Vector3.up * 0.2f;
            go.AddComponent<DirectionalSpriteAnimator>().Init("joueur", 1.8f);
            var joueur = go.AddComponent<JoueurT1>();
            // Tenue sculptée d'évolution en scène de test standalone.
            joueur.DefinirProgression(Mathf.Min(10, NiveauDepart),
                "sans_classe", ClasseEvolutionDepart);
            return joueur;
        }

        static Vector3 PositionAncrage(string nom, Vector3 repli)
        {
            foreach (var a in FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                if (a.Nom == nom) return a.transform.position;
            return repli;
        }

        MonstreT2 PoserMonstre(DefinitionMonstreT2 def, Vector3 pos,
            string prefixe)
        {
            var go = new GameObject(prefixe + "_" + def.IdEffectif);
            go.transform.position = pos + Vector3.up * 0.1f;
            go.AddComponent<DirectionalSpriteAnimator>();
            var monstre = go.AddComponent<MonstreT2>();
            monstre.Initialiser(def, Joueur, _vfx);
            return monstre;
        }

        void PoserCarte()
        {
            var carte = CatalogueElementaireT4.Carte(CarteId);
            if (carte == null)
            {
                Debug.LogWarning("Carte élémentaire inconnue : " + CarteId);
                return;
            }
            int poses = 0;
            string[] ancres =
                { "elem_monstres_a", "elem_monstres_b", "elem_monstres_c" };
            Vector3[] replis =
            {
                new Vector3(-14f, 0f, -30f), new Vector3(14f, 0f, -34f),
                new Vector3(0f, 0f, -48f),
            };
            // 3 packs lâches de 3, familles cyclées (Godot), donjon
            // Godot : un pack sur deux en élites.
            for (int pack = 0; pack < 3; pack++)
            {
                Vector3 centre = PositionAncrage(ancres[pack], replis[pack]);
                bool elite = carte.Cible == "donjon" && pack % 2 == 1;
                for (int i = 0; i < 3; i++)
                {
                    var def = CatalogueElementaireT4.CreerMonstre(carte,
                        pack * 3 + i, elite, EprouveDepart);
                    float angle = i * Mathf.PI * 2f / 3f;
                    var pos = centre + new Vector3(Mathf.Cos(angle), 0f,
                        Mathf.Sin(angle)) * 2.4f;
                    PoserMonstre(def, pos, "MonstreElementaire");
                    poses++;
                }
            }

            if (PoserEliteGate)
            {
                var def = CatalogueElementaireT4.CreerEliteGate(carte,
                    EprouveDepart);
                Vector3 centre = PositionAncrage("elem_elite_gate",
                    new Vector3(10f, 0f, -20f));
                PoserMonstre(def, centre, "EliteGate");
                poses++;
            }

            bool bossPose = false;
            if (PoserBoss && !string.IsNullOrEmpty(carte.BossNom)
                && (ForcerBoss || !BossElementairesT4.EstVaincu(carte)))
            {
                var def = CatalogueElementaireT4.CreerBoss(carte,
                    EprouveDepart);
                Vector3 centre = PositionAncrage("boss_zone",
                    new Vector3(0f, 0f, -60f));
                var boss = PoserMonstre(def, centre, "BossElementaire");
                boss.gameObject.AddComponent<BossElementaireT4>()
                    .Initialiser(carte, Joueur, _vfx, EprouveDepart);
                bossPose = true;
                poses++;
            }

            if (!string.IsNullOrEmpty(carte.Gate))
            {
                EvenementsCombatT4.PublierGate(new GateElementaireT4
                {
                    CarteId = carte.Id, GateId = carte.Gate,
                    AccordageRequis =
                        CatalogueElementaireT4.AccordageGate(carte),
                    ElementRequis = ElementGate(carte.Gate),
                    FlagGodot = carte.FlagGate, Ouverte = false,
                });
            }

            EvenementsCombatT4.PublierCarte(new CarteElementaireT4
            {
                CarteId = carte.Id, NomCarte = carte.Nom,
                Village = carte.Village, ElementId = carte.Element,
                Niveau = carte.Niveau, PalierMateriaux = carte.Palier,
                Branche = carte.EstBranche, Cible = carte.Cible ?? "",
                NombreMonstres = poses, BossPose = bossPose,
                Eprouve = EprouveDepart,
            });
        }

        static string ElementGate(string gate)
        {
            switch (gate)
            {
                case "glace": return "eau";
                case "ronces": return "feu";
                case "brume": return "ombre";
                case "rocher": return "terre";
                default: return "neutre";
            }
        }

        void PoserDonjon()
        {
            var donjon = CatalogueDonjonsT4.ParId(DonjonId);
            if (donjon == null)
            {
                Debug.LogWarning("Donjon inconnu : " + DonjonId);
                return;
            }
            var source = _sourceGroupe ?? new SourceGroupeFixeT4(
                new MembreGroupeT4
                {
                    Id = "joueur", Niveau = NiveauDepart,
                    ClasseEvolutionId = ClasseEvolutionDepart,
                    AccordageId = AccordageDepart,
                    SpecialisationId = BrancheDepart, Role = "degats",
                });
            SessionDonjon = new SessionDonjonT4();
            if (!SessionDonjon.Ouvrir(donjon, source, out string raison))
            {
                Debug.LogWarning("Donjon " + DonjonId + " refusé : "
                    + raison);
                return;
            }
            if (!PoserMonstres) return;

            // Première aile posée ; les ailes suivantes et le boss
            // sont posés par l'intégration quand la session avance
            // (MarquerAileTerminee / BossAccessible), replis de test.
            var aile = donjon.Ailes[0];
            Vector3 centre = PositionAncrage("donjon_aile_a",
                new Vector3(-10f, 0f, -32f));
            for (int i = 0; i < 3; i++)
            {
                var def = SessionDonjon.CreerMonstreAile(aile, i, false,
                    EprouveDepart);
                float angle = i * Mathf.PI * 2f / 3f;
                PoserMonstre(def,
                    centre + new Vector3(Mathf.Cos(angle), 0f,
                        Mathf.Sin(angle)) * 2.4f,
                    "MonstreDonjon");
            }
            if (PoserBoss)
            {
                var carteBoss =
                    CatalogueElementaireT4.Carte(donjon.CarteBossId);
                var def = SessionDonjon.CreerBossFinal(EprouveDepart);
                Vector3 centreBoss = PositionAncrage("boss_zone",
                    new Vector3(0f, 0f, -60f));
                var boss = PoserMonstre(def, centreBoss, "BossDonjon");
                // Spéciales élémentaires seulement pour les vrais
                // boss Godot de la carte (Tombe/Fournaise).
                if (!string.IsNullOrEmpty(carteBoss.BossNom))
                    boss.gameObject.AddComponent<BossElementaireT4>()
                        .Initialiser(carteBoss, Joueur, _vfx,
                            EprouveDepart);
            }
        }
    }
}
