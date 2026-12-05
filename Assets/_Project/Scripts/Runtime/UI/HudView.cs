using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace IstenmeyenMiras.UI
{
    /// <summary>
    /// HUD for Playing and Hub (design §9): 5 muska stones, hp and mana bars, heirloom icons, boss bar,
    /// floor banner (Toast), Tab-held inventory with hover tooltips. Reads session values every frame; writes nothing.
    /// </summary>
    public sealed class HudView : UIScreen
    {
        private const float BannerTime = 2f, BannerFade = 0.35f;

        private readonly RectTransform _stones, _icons, _boss, _inventory, _invList, _tooltip, _hint;
        private readonly Image _hpFill, _manaFill, _bossHp, _bossArmor;
        private readonly Text _hpText, _manaText, _bossName, _bossHpText, _bossArmorText, _bannerText, _tooltipText, _hintText;
        private readonly CanvasGroup _banner;
        private readonly List<Image> _stoneImages = new List<Image>();
        private float _bannerTimer;
        private RunState _builtRun;
        private int _builtCount = -1, _builtStones = -1, _builtCracked = -1;

        public HudView(Transform parent, GameSession session) : base(session)
        {
            Root = UIKit.Fill(parent, "HUD");

            var panel = UIKit.Rect(Root, "StatusPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -150f), new Vector2(312f, -12f));
            UIKit.Parchment(panel, new Color(0.96f, 0.89f, 0.72f, 0.92f));
            _stones = UIKit.Rect(panel, "Stones", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(10f, -50f), new Vector2(-10f, -8f));
            var hl = _stones.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 6f; hl.childAlignment = TextAnchor.MiddleLeft; hl.childControlWidth = false; hl.childControlHeight = false;
            hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;

            _hpFill = UIKit.Bar(panel, "Hp", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(10f, -78f), new Vector2(-10f, -56f), UIColors.Hp, out _hpText);
            _manaFill = UIKit.Bar(panel, "Mana", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(10f, -100f), new Vector2(-10f, -82f), UIColors.ManaBar, out _manaText);
            _icons = UIKit.Rect(panel, "Heirlooms", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(10f, -134f), new Vector2(-10f, -106f));
            var il = _icons.gameObject.AddComponent<HorizontalLayoutGroup>();
            il.spacing = 4f; il.childAlignment = TextAnchor.MiddleLeft; il.childControlWidth = false; il.childControlHeight = false;
            il.childForceExpandWidth = false; il.childForceExpandHeight = false;

            // Boss bar.
            _boss = UIKit.Rect(Root, "BossBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-300f, -92f), new Vector2(300f, -12f));
            UIKit.Parchment(_boss, new Color(0.96f, 0.89f, 0.72f, 0.92f));
            var bn = UIKit.Rect(_boss, "Name", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(10f, -32f), new Vector2(-10f, -4f));
            _bossName = UIKit.Label(bn, "", 22, UIColors.Seal, TextAnchor.MiddleCenter, FontStyle.Bold);
            _bossHp = UIKit.Bar(_boss, "BossHp", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -56f), new Vector2(-12f, -36f), UIColors.Hp, out _bossHpText);
            _bossArmor = UIKit.Bar(_boss, "BossArmor", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(12f, -74f), new Vector2(-12f, -60f), UIColors.ArmorBar, out _bossArmorText);

            // Floor banner.
            var banner = UIKit.Box(Root, "Banner", new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(640f, 80f));
            UIKit.Parchment(banner);
            _banner = banner.gameObject.AddComponent<CanvasGroup>();
            _banner.alpha = 0f; _banner.blocksRaycasts = false;
            _bannerText = UIKit.Text(banner, "Text", "", 34, UIColors.Seal, TextAnchor.MiddleCenter, FontStyle.Bold, 10f);
            _bannerText.resizeTextForBestFit = true;
            _bannerText.resizeTextMinSize = 18;
            _bannerText.resizeTextMaxSize = 34;

            // Hints.
            _hint = UIKit.Rect(Root, "Hint", new Vector2(0f, 0f), new Vector2(0.5f, 0f), new Vector2(16f, 8f), new Vector2(0f, 40f));
            _hintText = UIKit.Label(_hint, "", 17, UIColors.Parchment, TextAnchor.MiddleLeft, FontStyle.Italic);
            _hintText.gameObject.AddComponent<Shadow>().effectColor = Color.black;

            // Inventory (Tab held).
            _inventory = UIKit.Box(Root, "Inventory", new Vector2(0.5f, 0.5f), new Vector2(-120f, 0f), new Vector2(460f, 460f));
            UIKit.Parchment(_inventory);
            var it = UIKit.Rect(_inventory, "Title", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(10f, -52f), new Vector2(-10f, -8f));
            UIKit.Label(it, UIStrings.InventoryTitle, 30, UIColors.Seal, TextAnchor.MiddleCenter, FontStyle.Bold);
            _invList = UIKit.Rect(_inventory, "List", Vector2.zero, Vector2.one, new Vector2(16f, 16f), new Vector2(-16f, -60f));
            var vl = _invList.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 6f; vl.childAlignment = TextAnchor.UpperLeft; vl.childControlWidth = true; vl.childControlHeight = false;
            vl.childForceExpandWidth = true; vl.childForceExpandHeight = false;

            _tooltip = UIKit.Box(Root, "Tooltip", new Vector2(0.5f, 0.5f), new Vector2(250f, 0f), new Vector2(380f, 300f));
            UIKit.Parchment(_tooltip, new Color(0.99f, 0.95f, 0.85f));
            _tooltipText = UIKit.Text(_tooltip, "Text", "", 18, UIColors.Ink, TextAnchor.UpperLeft, FontStyle.Normal, 16f);
            _inventory.gameObject.SetActive(false);
            _tooltip.gameObject.SetActive(false);
            _boss.gameObject.SetActive(false);
        }

        /// <summary>Shows the floor banner for 2 s.</summary>
        public void ShowToast(string text)
        {
            _bannerText.text = text;
            _bannerTimer = BannerTime;
        }

        /// <summary>Forces the inventory open (AutoCapture / gamepad testing).</summary>
        public bool ForceInventory { get; set; }

        /// <summary>When true the hub door hint is shown.</summary>
        public bool ShowDoorHint { get; set; }

        public override void Tick(float dt)
        {
            var s = Session;
            var rules = s.Db.runRules;
            int max = rules != null ? Mathf.Max(1, rules.maxStones) : 5;
            int cracked = Mathf.Clamp(s.Run.DeathCount, 0, max);
            if (max != _builtStones || cracked != _builtCracked) RebuildStones(max, cracked, rules);

            _hpFill.fillAmount = s.MaxHp > 0f ? Mathf.Clamp01(s.Hp / s.MaxHp) : 0f;
            _hpText.text = UIStrings.Hp + " " + Mathf.CeilToInt(Mathf.Max(0f, s.Hp)) + "/" + Mathf.CeilToInt(s.MaxHp);
            _manaFill.fillAmount = s.ManaMax > 0f ? Mathf.Clamp01(s.Mana / s.ManaMax) : 0f;
            _manaText.text = UIStrings.Mana + " " + Mathf.FloorToInt(Mathf.Max(0f, s.Mana)) + "/" + Mathf.CeilToInt(s.ManaMax);

            var owned = s.Run.OwnedHeirlooms;
            if (s.Run != _builtRun || owned.Count != _builtCount) RebuildHeirlooms(owned);

            bool boss = !string.IsNullOrEmpty(s.BossName) && s.Phase == GamePhase.Playing;
            _boss.gameObject.SetActive(boss);
            if (boss)
            {
                _bossName.text = s.BossName;
                _bossHp.fillAmount = s.BossMaxHp > 0f ? Mathf.Clamp01(s.BossHp / s.BossMaxHp) : 0f;
                _bossHpText.text = Mathf.CeilToInt(Mathf.Max(0f, s.BossHp)) + "/" + Mathf.CeilToInt(s.BossMaxHp);
                bool armor = s.BossMaxArmor > 0f;
                _bossArmor.transform.parent.gameObject.SetActive(armor);
                if (armor)
                {
                    _bossArmor.fillAmount = Mathf.Clamp01(s.BossArmor / s.BossMaxArmor);
                    _bossArmorText.text = UIStrings.Armor + " " + Mathf.CeilToInt(Mathf.Max(0f, s.BossArmor));
                }
            }

            if (_bannerTimer > 0f)
            {
                _bannerTimer -= dt;
                float shown = BannerTime - _bannerTimer;
                _banner.alpha = Mathf.Clamp01(Mathf.Min(shown, _bannerTimer) / BannerFade);
            }
            else _banner.alpha = 0f;

            _hintText.text = (ShowDoorHint ? UIStrings.HintEnterTower + "    " : "") + UIStrings.HintInventory;

            bool inv = ForceInventory || UIInput.InventoryHeld();
            if (inv != _inventory.gameObject.activeSelf)
            {
                _inventory.gameObject.SetActive(inv);
                if (!inv) _tooltip.gameObject.SetActive(false);
            }
        }

        private void RebuildStones(int max, int cracked, RunRules rules)
        {
            _builtStones = max; _builtCracked = cracked;
            for (int i = _stones.childCount - 1; i >= 0; i--) Object.Destroy(_stones.GetChild(i).gameObject);
            _stoneImages.Clear();
            Sprite intact = rules != null && rules.stoneIntactSprite != null ? rules.stoneIntactSprite : UIKit.StoneIntact;
            Sprite broken = rules != null && rules.stoneCrackedSprite != null ? rules.stoneCrackedSprite : UIKit.StoneCracked;
            for (int i = 0; i < max; i++)
            {
                // Stones crack from the right: the leftmost ones are the lives still left.
                bool isCracked = i >= max - cracked;
                var rt = UIKit.Box(_stones, "Stone" + i, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36f, 36f));
                var img = UIKit.Img(rt, Color.white, isCracked ? broken : intact);
                img.preserveAspect = true;
                _stoneImages.Add(img);
            }
        }

        private void RebuildHeirlooms(IReadOnlyList<HeirloomDefinition> owned)
        {
            _builtRun = Session.Run; _builtCount = owned.Count;
            for (int i = _icons.childCount - 1; i >= 0; i--) Object.Destroy(_icons.GetChild(i).gameObject);
            for (int i = _invList.childCount - 1; i >= 0; i--) Object.Destroy(_invList.GetChild(i).gameObject);
            if (owned.Count == 0)
            {
                var empty = UIKit.Rect(_invList, "Empty", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                empty.sizeDelta = new Vector2(0f, 40f);
                UIKit.Label(empty, UIStrings.InventoryEmpty, 20, UIColors.InkSoft, TextAnchor.MiddleCenter, FontStyle.Italic);
            }
            foreach (var h in owned)
            {
                if (h == null) continue;
                var icon = UIKit.Box(_icons, "Icon", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(28f, 28f));
                UIKit.HeirloomIcon(icon, h);
                AddHover(icon.gameObject, h);

                var row = UIKit.Rect(_invList, "Row", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                row.sizeDelta = new Vector2(0f, 44f);
                UIKit.Img(row, new Color(1f, 1f, 1f, 0.25f), null, true);
                var ri = UIKit.Rect(row, "Icon", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
                ri.sizeDelta = new Vector2(38f, 38f); ri.anchoredPosition = new Vector2(24f, 0f);
                UIKit.HeirloomIcon(ri, h);
                var rn = UIKit.Rect(row, "Name", Vector2.zero, Vector2.one, new Vector2(52f, 0f), new Vector2(-6f, 0f));
                UIKit.Label(rn, h.displayName, 20, UIColors.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
                AddHover(row.gameObject, h);
            }
        }

        private void AddHover(GameObject go, HeirloomDefinition h)
        {
            var trigger = go.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => ShowTooltip(h));
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => _tooltip.gameObject.SetActive(false));
            trigger.triggers.Add(enter); trigger.triggers.Add(exit);
        }

        /// <summary>Shows the tooltip for an heirloom.</summary>
        public void ShowTooltip(HeirloomDefinition h)
        {
            _tooltip.gameObject.SetActive(true);
            _tooltip.SetAsLastSibling();
            _tooltipText.text = "<b><color=#B81F1A>" + h.displayName + "</color></b>\n\n<b>" + UIStrings.Buff + "</b>" + h.buffText +
                                "\n\n<b>" + UIStrings.Debuff + "</b>" + h.debuffText + "\n\n<i>" + h.tooltip + "</i>";
        }
    }
}
