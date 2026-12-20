using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Aubelia.UI
{
    [Serializable]
    public class ItemStack
    {
        public string id, name, category; // Arme / Armure / Consommable / Materiau / Divers
        public int quantity = 1, rarity;  // 0 commun, 1 rare, 2 epique, 3 legendaire
        public Sprite icon;               // optionnel : lettre coloree si absent
        public string description;
        public ItemStack(string id, string name, string cat, int qty, int rarity, string desc = "")
        { this.id = id; this.name = name; category = cat; quantity = qty; this.rarity = rarity; description = desc; }
    }

    [Serializable]
    public class EquipSlot
    {
        public string slotName;           // Arme, Bouclier, Casque, Armure, Gants, Bottes, Collier, Anneau...
        public ItemStack item;            // null = vide
        public EquipSlot(string n, ItemStack i = null) { slotName = n; item = i; }
    }

    /// <summary>
    /// Inventaire structure Flyff (validee par Dave) aux couleurs Aubelia obsidienne/or,
    /// contraste doux : fenetre verticale, equipement de CHAQUE COTE du personnage,
    /// recherche, grille d'items avec quantites, or en bas, onglets de categories.
    /// Touche I / B pour ouvrir-fermer. Construit au runtime, aucun prefab requis.
    /// Brancher : SetData(items, equip, or), OnUseItem / OnEquip pour la logique de jeu.
    /// </summary>
    public class InventoryFlyffWindow : MonoBehaviour
    {
        public event Action<ItemStack> OnUseItem;
        public event Action<EquipSlot> OnEquipSlotClicked;

        public string CharacterName = "Darriault";
        public string CharacterClass = "Garde-Brume";
        public int CharacterLevel = 12;
        public Sprite CharacterPortrait; // sprite plein corps affiche au centre

        readonly List<ItemStack> _items = new();
        readonly List<EquipSlot> _equip = new();
        long _gold;
        string _filter = "Tout", _search = "";

        GameObject _root;
        RectTransform _grid;
        Text _goldLabel, _tooltip, _titleStats;
        readonly List<GameObject> _cells = new();

        static readonly (string label, string filter)[] Tabs =
        { ("Tout","Tout"), ("Arme","Arme"), ("Armure","Armure"), ("Conso.","Consommable"), ("Mater.","Materiau"), ("Divers","Divers") };
        const int Cols = 5;
        const float Cell = 64f, Gap = 8f;

        public bool IsOpen => _root != null && _root.activeSelf;

        public void SetData(IEnumerable<ItemStack> items, IEnumerable<EquipSlot> equip, long gold)
        {
            _items.Clear(); _items.AddRange(items);
            _equip.Clear(); _equip.AddRange(equip);
            _gold = gold;
            if (_root != null) Refresh();
        }

        public void SetGold(long gold) { _gold = gold; if (_goldLabel) _goldLabel.text = gold.ToString("N0"); }

        void Awake() => Build();

        void Update()
        {
            if (UiFactory.KeyPressed(Key.I) || UiFactory.KeyPressed(Key.B)) Toggle();
            if (IsOpen && UiFactory.EscapeFerme()) Close();
        }

        public void Toggle() { _root.SetActive(!_root.activeSelf); if (IsOpen) Refresh(); }
        public void Open() { _root.SetActive(true); Refresh(); Aubelia.Audio.AubeliaAudio.Ui("ui_ouvrir"); }
        public void Close() { _root.SetActive(false); Aubelia.Audio.AubeliaAudio.Ui("ui_fermer"); }

        void Build()
        {
            UiFactory.EnsureEventSystem();
            var canvasGo = new GameObject("AubeliaInventoryCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Fenetre verticale Flyff, ancree a droite-centre comme l'original
            var win = UiFactory.FramedPanel(canvasGo.transform, "Inventaire",
                AubeliaPalette.PanelDeep, new Vector2(1, 0.5f), new Vector2(1, 0.5f),
                new Vector2(-560, -470), new Vector2(-40, 470), AubeliaPalette.Gold);
            _root = win.gameObject;

            UiFactory.Label(win.transform, "Inventaire", 30, AubeliaPalette.GoldBright,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(16, -52), new Vector2(-60, -8),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            var close = UiFactory.Button(win.transform, "X", 18,
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(-48, -48), new Vector2(-12, -12));
            close.onClick.AddListener(Close);

            BuildPaperDoll(win.transform);
            BuildSearchAndTabs(win.transform);
            BuildGrid(win.transform);
            BuildFooter(win.transform);
            _root.SetActive(false);
        }

        // Equipement de chaque cote du personnage (coeur de la structure Flyff)
        void BuildPaperDoll(Transform win)
        {
            var zone = UiFactory.FramedPanel(win, "Personnage", AubeliaPalette.Panel,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(14, -330), new Vector2(-14, -60));

            // Portrait centre
            var portrait = UiFactory.Panel(zone.transform, "Portrait", AubeliaPalette.PanelLight,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-62, -78), new Vector2(62, 96));
            if (CharacterPortrait != null)
            {
                portrait.sprite = CharacterPortrait;
                portrait.preserveAspect = true;
                portrait.color = Color.white;
            }
            else
            {
                UiFactory.Label(portrait.transform, CharacterName.Substring(0, 1), 64, AubeliaPalette.Gold,
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAnchor.MiddleCenter, FontStyle.Bold);
            }
            _titleStats = UiFactory.Label(zone.transform,
                $"{CharacterName} - {CharacterClass} - Niv. {CharacterLevel}", 17, AubeliaPalette.Cream,
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(8, 6), new Vector2(-8, 34), TextAnchor.MiddleCenter);

            // 4 slots a gauche, 4 a droite (ordre Flyff : arme/bouclier en haut)
            string[] left  = { "Arme", "Casque", "Armure", "Gants" };
            string[] right = { "Bouclier", "Collier", "Anneau", "Bottes" };
            for (int i = 0; i < 4; i++)
            {
                EquipCell(zone.transform, left[i],  new Vector2(0, 1), new Vector2(18, -18 - i * 62));
                EquipCell(zone.transform, right[i], new Vector2(1, 1), new Vector2(-82, -18 - i * 62));
            }
        }

        void EquipCell(Transform parent, string slotName, Vector2 anchor, Vector2 offset)
        {
            var slot = _equip.Find(s => s.slotName == slotName) ?? new EquipSlot(slotName);
            var cell = UiFactory.FramedPanel(parent, "Equip_" + slotName,
                slot.item != null ? AubeliaPalette.Slot : AubeliaPalette.SlotEmpty,
                anchor, anchor, offset, offset + new Vector2(64, 54),
                slot.item != null ? AubeliaPalette.Rarity(slot.item.rarity) : AubeliaPalette.Border);
            var btn = cell.gameObject.AddComponent<Button>();
                UiFactory.EtatsBouton(btn);
            btn.onClick.AddListener(() => { ShowTooltip(slot.item, slotName); OnEquipSlotClicked?.Invoke(slot); });
            UiFactory.Label(cell.transform, slotName, 11, AubeliaPalette.CreamDim,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(2, -16), new Vector2(-2, -2), TextAnchor.MiddleCenter);
            UiFactory.Label(cell.transform,
                slot.item != null ? Initials(slot.item.name) : "-", 20,
                slot.item != null ? AubeliaPalette.GoldBright : AubeliaPalette.CreamDim,
                new Vector2(0, 0), new Vector2(1, 1), new Vector2(2, 2), new Vector2(-2, -16),
                TextAnchor.MiddleCenter, FontStyle.Bold);
        }

        void BuildSearchAndTabs(Transform win)
        {
            var searchBg = UiFactory.FramedPanel(win, "Recherche", AubeliaPalette.Panel,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(14, -382), new Vector2(-14, -342));
            var input = searchBg.gameObject.AddComponent<InputField>();
            var ph = UiFactory.Label(searchBg.transform, "Rechercher un objet...", 16, AubeliaPalette.CreamDim,
                Vector2.zero, Vector2.one, new Vector2(12, 0), new Vector2(-12, 0));
            var txt = UiFactory.Label(searchBg.transform, "", 16, AubeliaPalette.Cream,
                Vector2.zero, Vector2.one, new Vector2(12, 0), new Vector2(-12, 0));
            input.textComponent = txt; input.placeholder = ph;
            input.onValueChanged.AddListener(v => { _search = v ?? ""; Refresh(); });

            float w = 492f / Tabs.Length;
            for (int i = 0; i < Tabs.Length; i++)
            {
                string tab = Tabs[i].filter;
                var b = UiFactory.Button(win, Tabs[i].label, 14, new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(14 + i * w, -422), new Vector2(10 + (i + 1) * w, -390),
                    tab == _filter ? AubeliaPalette.Hex("4A3A28") : AubeliaPalette.PanelLight);
                b.onClick.AddListener(() => { _filter = tab; Refresh(); });
            }
        }

        void BuildGrid(Transform win)
        {
            var bg = UiFactory.FramedPanel(win, "Sac", AubeliaPalette.Panel,
                new Vector2(0, 0), new Vector2(1, 1), new Vector2(14, 64), new Vector2(-14, -432));
            var scrollGo = UiFactory.Rect(bg.transform, "Scroll", Vector2.zero, Vector2.one,
                new Vector2(8, 8), new Vector2(-8, -8));
            var scroll = scrollGo.gameObject.AddComponent<ScrollRect>();
            var viewport = UiFactory.Rect(scrollGo, "Viewport", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            viewport.gameObject.AddComponent<RectMask2D>();
            _grid = UiFactory.Rect(viewport, "Grid", new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -400), Vector2.zero);
            scroll.viewport = viewport; scroll.content = _grid;
            scroll.horizontal = false; scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
        }

        void BuildFooter(Transform win)
        {
            // Or en bas (Flyff) + tooltip a gauche
            UiFactory.Label(win, "Or", 18, AubeliaPalette.Gold,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(18, 14), new Vector2(52, 50),
                TextAnchor.MiddleCenter, FontStyle.Bold);
            _goldLabel = UiFactory.Label(win, _gold.ToString("N0"), 20, AubeliaPalette.GoldBright,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(54, 14), new Vector2(190, 50),
                TextAnchor.MiddleLeft, FontStyle.Bold);
            _tooltip = UiFactory.Label(win, "Clique un objet pour le detail - double usage via le bouton Utiliser.",
                14, AubeliaPalette.CreamDim, new Vector2(0, 0), new Vector2(1, 0),
                new Vector2(200, 8), new Vector2(-14, 56), TextAnchor.MiddleRight);
        }

        void Refresh()
        {
            foreach (var c in _cells) Destroy(c);
            _cells.Clear();
            var shown = _items.FindAll(it =>
                (_filter == "Tout" || it.category == _filter) &&
                (string.IsNullOrEmpty(_search) ||
                 it.name.IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0));

            int rows = Mathf.Max(1, Mathf.CeilToInt(shown.Count / (float)Cols));
            _grid.offsetMin = new Vector2(0, -(rows * (Cell + Gap) + Gap));
            _grid.offsetMax = Vector2.zero;

            for (int i = 0; i < shown.Count; i++)
            {
                var item = shown[i];
                int col = i % Cols, row = i / Cols;
                var pos = new Vector2(Gap + col * (Cell + Gap), -Gap - row * (Cell + Gap));
                var cell = UiFactory.FramedPanel(_grid, "Item_" + item.id, AubeliaPalette.Slot,
                    new Vector2(0, 1), new Vector2(0, 1), pos + new Vector2(0, -Cell), pos + new Vector2(Cell, 0),
                    AubeliaPalette.Rarity(item.rarity));
                _cells.Add(cell.gameObject);

                if (item.icon != null)
                {
                    var ic = UiFactory.Panel(cell.transform, "Icon", Color.white,
                        new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-22, -16), new Vector2(22, 26));
                    ic.sprite = item.icon; ic.preserveAspect = true;
                }
                else
                {
                    UiFactory.Label(cell.transform, Initials(item.name), 22, AubeliaPalette.Rarity(item.rarity),
                        new Vector2(0, 0.25f), new Vector2(1, 1), Vector2.zero, Vector2.zero,
                        TextAnchor.MiddleCenter, FontStyle.Bold);
                }
                if (item.quantity > 1)
                    UiFactory.Label(cell.transform, "x" + item.quantity, 14, AubeliaPalette.Cream,
                        new Vector2(0, 0), new Vector2(1, 0), new Vector2(2, 2), new Vector2(-4, 22),
                        TextAnchor.MiddleRight, FontStyle.Bold);

                var btn = cell.gameObject.AddComponent<Button>();
                UiFactory.EtatsBouton(btn);
                btn.onClick.AddListener(() => ShowTooltip(item, item.category));
                // Double-clic = utiliser (consommables) : second clic rapide sur la meme case
                float last = -1f;
                btn.onClick.AddListener(() =>
                {
                    if (Time.unscaledTime - last < 0.35f && item.category == "Consommable")
                        OnUseItem?.Invoke(item);
                    last = Time.unscaledTime;
                });
            }
            if (_goldLabel) _goldLabel.text = _gold.ToString("N0");
        }

        void ShowTooltip(ItemStack item, string fallbackTitle)
        {
            if (_tooltip == null) return;
            _tooltip.text = item == null
                ? $"{fallbackTitle} : emplacement vide"
                : $"{item.name}  (x{item.quantity})\n{item.description}";
            _tooltip.color = item == null ? AubeliaPalette.CreamDim : AubeliaPalette.Rarity(item.rarity);
        }

        static string Initials(string name)
        {
            var parts = name.Split(new[] { ' ', '\'' }, StringSplitOptions.RemoveEmptyEntries);
            return parts.Length == 0 ? "?" :
                   parts.Length == 1 ? parts[0].Substring(0, Mathf.Min(2, parts[0].Length)).ToUpper() :
                   ("" + parts[0][0] + parts[1][0]).ToUpper();
        }
    }
}
