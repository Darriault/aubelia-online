using System.Collections.Generic;
using System.IO;
using Aubelia.Audio;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aubelia.UI
{
    /// <summary>
    /// Demo autonome du volet interface + audio : pose ce composant sur un GameObject vide
    /// dans n'importe quelle scene et lance Play. Les sons sont de vrais enregistrements
    /// libres de droits charges automatiquement (AubeliaAudio, voir CREDITS-AUDIO.md) ;
    /// les champs de clips ci-dessous ne servent qu'a surcharger un son precis.
    /// I = inventaire Flyff, J = replier les quetes, F9 = capture d'ecran PNG.
    /// Les donnees ci-dessous sont des exemples a remplacer par les vraies donnees de jeu.
    /// </summary>
    public class UiAudioDemoBootstrap : MonoBehaviour
    {
        [Header("Surcharge optionnelle de clips (vide = vrais sons AubeliaAudio)")]
        public AudioClip Wind, Birds, Crickets, Fountain, Forge, River, Market;
        [Header("Positions des emetteurs 3D (monde)")]
        public Vector3 FountainPos = new(6, 1, 4);
        public Vector3 ForgePos = new(-10, 1, 2);
        public Vector3 RiverPos = new(18, 0, -12);
        public Vector3 MarketPos = new(-4, 1, 12);
        public Transform Player;

        InventoryFlyffWindow _inv;
        QuestHud _quests;
        SpatialAmbience _amb;

        void Start()
        {
            _inv = gameObject.AddComponent<InventoryFlyffWindow>();
            _inv.SetData(SampleItems(), SampleEquip(), 1250);
            _inv.OnUseItem += it => Debug.Log($"[Aubelia] Utiliser {it.name} (x{it.quantity})");

            _quests = gameObject.AddComponent<QuestHud>();
            _quests.SetQuests(SampleQuests());

            // Vrais sons : musique de village + nappes vent/oiseaux (AubeliaAudio)
            // et emetteurs 3D mono spatialises aux positions ci-dessus.
            AubeliaAudio.SetMusic(MusicState.Ville);
            AubeliaAudio.InstallEmitters(FountainPos, ForgePos, RiverPos, MarketPos,
                new Vector3(2, 1, -6)); // feu d'auberge
            if (Wind || Birds || Crickets || Fountain || Forge || River || Market)
            {
                _amb = gameObject.AddComponent<SpatialAmbience>();
                _amb.Listener = Player != null ? Player : Camera.main?.transform;
                _amb.WindClip = Wind; _amb.BirdsClip = Birds; _amb.CricketsClip = Crickets;
                _amb.RefreshBeds();
                if (Fountain) _amb.AddEmitter("FontaineCustom", FountainPos, Fountain, 0.7f, 2.5f, 24f);
                if (Forge) _amb.AddEmitter("ForgeCustom", ForgePos, Forge, 0.65f, 3f, 30f);
                if (River) _amb.AddEmitter("RiviereCustom", RiverPos, River, 0.75f, 4f, 36f);
                if (Market) _amb.AddEmitter("MarcheCustom", MarketPos, Market, 0.55f, 5f, 32f);
            }

            _inv.Open(); // visible des le lancement pour validation visuelle
        }

        void Update()
        {
            if (!UiFactory.KeyPressed(Key.F9)) return;
            string dir = Path.Combine(Application.dataPath, "..", "Captures", "ui-audio-20261215");
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, $"capture-unity-{System.DateTime.Now:yyyyMMdd-HHmmss}.png");
            ScreenCapture.CaptureScreenshot(file);
            Debug.Log("[Aubelia] Capture : " + file);
        }

        static List<ItemStack> SampleItems() => new()
        {
            new("potion_sante", "Potion de sante", "Consommable", 4, 0, "Rend 80 PV."),
            new("elixir_souffle", "Elixir de souffle (SP)", "Consommable", 1, 2, "Rend 50 SP."),
            new("repas_auberge", "Repas d'auberge a emporter", "Consommable", 2, 1, "Regeneration douce 10 min."),
            new("herbe_brume", "Herbe de brume", "Materiau", 5, 1, "Ingredient d'alchimie."),
            new("minerai_fer", "Minerai de fer", "Materiau", 9, 0, "A fondre a la forge."),
            new("carapace", "Carapace de scarabee", "Materiau", 12, 0, "Armure legere."),
            new("cuir_gobelin", "Cuir de gobelin", "Materiau", 4, 0, "Souple et resistant."),
            new("eclat_cristal", "Eclat de cristal", "Materiau", 3, 3, "Pulse d'une lumiere froide."),
            new("fossile", "Fossile ancien", "Divers", 2, 2, "Le musee en raffole."),
            new("seve", "Seve epaisse", "Materiau", 7, 0, "Colle naturelle."),
            new("lame_brume", "Lame de brume", "Arme", 1, 3, "Palier 3 - 19 degats."),
            new("cape_voyageur", "Cape du voyageur", "Armure", 1, 1, "Protection contre la pluie."),
        };

        static List<EquipSlot> SampleEquip() => new()
        {
            new("Arme", new ItemStack("lame_brume", "Lame de brume", "Arme", 1, 3, "Palier 3 - 19 degats.")),
            new("Armure", new ItemStack("tenue_classe", "Tenue de classe", "Armure", 1, 1)),
            new("Casque"), new("Bouclier"), new("Gants"), new("Bottes"),
            new("Collier", new ItemStack("amulette_or", "Amulette doree", "Divers", 1, 2)),
            new("Anneau"),
        };

        static List<TrackedQuest> SampleQuests()
        {
            var q1 = new TrackedQuest("Bienvenue a Aubelia", "Ville d'Aubelia") { distanceMeters = 42f };
            q1.objectives.Add(new QuestObjective("Parler au conservateur du musee", 1, 1));
            q1.objectives.Add(new QuestObjective("Parler au forgeron", 0, 1));
            var q2 = new TrackedQuest("Herbes de brume", "Abords de la ville") { distanceMeters = 128f };
            q2.objectives.Add(new QuestObjective("Cueillir des herbes de brume", 3, 5));
            q2.objectives.Add(new QuestObjective("Chasser les slimes des abords", 2, 6));
            return new List<TrackedQuest> { q1, q2 };
        }
    }
}
