using System;
using System.Globalization;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BlacksmithMasterModMenu
{
    [BepInPlugin("n00bprograms.blacksmithmaster.modmenu", "Blacksmith Master Mod Menu", "1.0.0")]
    public class Plugin : BaseUnityPlugin
    {
        internal static Plugin Inst;
        internal bool _open;
        Rect _win = new Rect(-1, 0, 0, 0);
        Vector2 _scroll;
        internal int _tab;
        static readonly string[] Tabs = { "Coins", "Materials", "Research", "Staff", "Time" };

        string _moneyInput = "100000";
        string _resInput = "500";
        string _dpInput = "1000";
        string _status = "";
        float _statusUntil;

        bool _lockMoney;
        int _lockMoneyValue;
        bool _keepStamina;
        bool _keepMood;
        float _nextTick;

        ConfigEntry<KeyboardShortcut> _toggleKey;
        internal static ConfigEntry<bool> BlockAchievements;
        EventSystem _blockedEventSystem;
        Theme T;

        static readonly BasicIngredientType[] Ores = { BasicIngredientType.IronOre, BasicIngredientType.CopperOre, BasicIngredientType.SilverOre, BasicIngredientType.GoldOre };
        static readonly BasicIngredientType[] Woods = { BasicIngredientType.Oak, BasicIngredientType.Pine, BasicIngredientType.Birch };
        static readonly BasicIngredientType[] Gems = { BasicIngredientType.Topaz, BasicIngredientType.Emerald, BasicIngredientType.Ruby, BasicIngredientType.Diamond };
        static readonly BasicIngredientType[] Crafting = {
            BasicIngredientType.Sand, BasicIngredientType.Clay, BasicIngredientType.SheepSkin, BasicIngredientType.CowSkin, BasicIngredientType.DeerSkin, BasicIngredientType.WolfSkin,
            BasicIngredientType.BlackPaint, BasicIngredientType.WhitePaint, BasicIngredientType.RedPaint, BasicIngredientType.BluePaint, BasicIngredientType.GoldPaint, BasicIngredientType.MosaicTiles };

        void Awake()
        {
            Inst = this;
            _toggleKey = Config.Bind("General", "ToggleKey", new KeyboardShortcut(KeyCode.Insert), "Key that opens and closes the menu.");
            BlockAchievements = Config.Bind("General", "BlockSteamAchievements", true, "Stop the game from unlocking Steam achievements while this is on.");
            try { new Harmony("n00bprograms.blacksmithmaster.modmenu").PatchAll(typeof(Plugin).Assembly); }
            catch (Exception e) { Logger.LogError("Harmony patch failed: " + e); }
            Logger.LogInfo("Blacksmith Master Mod Menu loaded. Press " + _toggleKey.Value + " in game.");
        }

        // True only while a smithy is loaded (not on the main menu).
        internal static bool InGame
        {
            get
            {
                try { return AllSavableModels.I != null && AllSavableModels.I.TavernModel != null && UiController.I != null; }
                catch { return false; }
            }
        }

        // ---------- input ----------
        void Update()
        {
            bool pressed = false;
            try { pressed = _toggleKey.Value.IsDown(); } catch { }
            if (pressed) { _open = !_open; Logger.LogInfo("Menu " + (_open ? "opened" : "closed")); }
            UpdateClickBlock();

            if (Time.unscaledTime >= _nextTick)
            {
                _nextTick = Time.unscaledTime + 0.5f;
                if (InGame)
                {
                    try
                    {
                        if (_lockMoney && TavernModel.I.money < _lockMoneyValue) SetMoney(_lockMoneyValue, quiet: true);
                        if (_keepStamina) RefillStamina(quiet: true);
                        if (_keepMood) MaxMood(quiet: true);
                    }
                    catch (Exception e) { Logger.LogWarning("Lock tick: " + e.Message); }
                }
            }
#if DEVCMD
            DevCmd.Poll(this);
#endif
        }

        void UpdateClickBlock()
        {
            bool over = false;
            if (_open)
            {
                Vector2 m = Input.mousePosition;
                over = _win.Contains(new Vector2(m.x, Screen.height - m.y));
            }
            if (over)
            {
                var es = EventSystem.current;
                if (es != null && es.enabled) { _blockedEventSystem = es; es.enabled = false; }
            }
            else if (_blockedEventSystem != null)
            {
                _blockedEventSystem.enabled = true;
                _blockedEventSystem = null;
            }
        }

        // ---------- actions ----------
        internal void Say(string msg)
        {
            _status = msg;
            _statusUntil = Time.unscaledTime + 4f;
            Logger.LogInfo(msg);
        }

        bool Need()
        {
            if (InGame) return true;
            Say("Load your smithy first.");
            return false;
        }

        static int ClampInt(long v) => (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, v));

        internal void AddMoney(long delta)
        {
            if (!Need()) return;
            SetMoney(ClampInt(Math.Max(0, (long)TavernModel.I.money + delta)));
        }

        internal void SetMoney(int target, bool quiet = false)
        {
            if (!InGame) { if (!quiet) Say("Load your smithy first."); return; }
            if (target < 0) target = 0;
            var tm = TavernModel.I;
            tm.money = target;
            tm.OnMoneyChanged?.Invoke();
            if (!quiet) Say("Coins set to " + target.ToString("N0", CultureInfo.InvariantCulture));
        }

        internal void SetInfiniteMoney(bool on)
        {
            if (!Need()) return;
            var tm = TavernModel.I;
            if (tm.SandboxData == null) tm.SandboxData = new SandboxData();
            tm.SandboxData.IsInfiniteMoney = on;
            tm.OnMoneyChanged?.Invoke();
            Say(on ? "Infinite coins on (purchases are free)." : "Infinite coins off.");
        }

        internal void SetInfiniteDesign(bool on)
        {
            if (!Need()) return;
            var tm = TavernModel.I;
            if (tm.SandboxData == null) tm.SandboxData = new SandboxData();
            tm.SandboxData.IsInfiniteDesignPoints = on;
            Say(on ? "Infinite design points on." : "Infinite design points off.");
        }

        internal void AddIngredients(BasicIngredientType[] types, int amount, string what)
        {
            if (!Need()) return;
            var rm = ResourcesModel.I;
            foreach (var t in types)
            {
                try { rm.AddBasicIngredientToWarehouse(t, amount); }
                catch (Exception e) { Logger.LogWarning("Add " + t + ": " + e.Message); }
            }
            Say("Added " + amount.ToString("N0") + " of each " + what + ".");
        }

        internal void AddAllIngredients(int amount)
        {
            if (!Need()) return;
            AddIngredients(Ores, amount, "ore");
            AddIngredients(Woods, amount, "wood");
            AddIngredients(Crafting, amount, "material");
            AddIngredients(Gems, amount, "gem");
            Say("Added " + amount.ToString("N0") + " of every ore, wood, gem and crafting material.");
        }

        internal void FillIngotStorages()
        {
            if (!Need()) return;
            int n = 0;
            foreach (var s in ResourcesModel.I.StorageData)
            {
                if (s == null || s.Capacity <= 0 || s.IngotsStored >= s.Capacity) continue;
                s.IngotsStored = s.Capacity;
                n++;
            }
            Say(n == 0 ? "No ingot storage has room (build or empty one first)." : "Filled " + n + " ingot storage(s).");
        }

        internal void FillDucatRacks()
        {
            if (!Need()) return;
            int n = 0;
            foreach (var r in ResourcesModel.I.DucatRackData)
            {
                if (r == null || r.DucatType == DucatType.None || r.AmountStored >= r.Capacity) continue;
                r.AddDucat(r.Capacity - r.AmountStored);
                n++;
            }
            Say(n == 0 ? "No ducat rack has room (it needs a ducat type set)." : "Filled " + n + " ducat rack(s).");
        }

        internal void AddDesignPoints(int amount)
        {
            if (!Need()) return;
            ResourcesModel.I.ChangeResearchPoints(amount, TavernData.PropType.None);
            Say("Design points: " + ResourcesModel.I.GetResearchPoints().ToString("N0"));
        }

        internal void AddTechPoints(int amount)
        {
            if (!Need()) return;
            TechTreeModel.I.PointsForTechUnlock += amount;
            Say("Tech unlock points: " + TechTreeModel.I.PointsForTechUnlock);
        }

        internal void CompleteTechTree()
        {
            if (!Need()) return;
            var tt = TechTreeModel.I;
            tt.UnlockAll();
            tt.PropsLockedByMerchantOffers.Clear();
            tt.PaintsUnlockedThroughMerchantOffers.AddRange(StructureShopController.WallPaints);
            tt.FloorsUnlockedThroughMerchantOffers.AddRange(StructureShopController.FloorTypes);
            tt.PointsForTechUnlock = 0;
            Say("Tech tree completed.");
        }

        internal void UnlockBlueprints()
        {
            if (!Need()) return;
            ResourcesModel.I.UnlockAllBlueprints();
            Say("All blueprints unlocked.");
        }

        internal void MaxStaff()
        {
            if (!Need()) return;
            var sm = StaffModel.I;
            foreach (var s in sm.StaffInfos)
            {
                s.AddXp(1000000);
                foreach (var st in s.Stats) st.Points = 10;
                s.FreePoints = 0;
                s.OnUpdated?.Invoke(false);
            }
            sm.OnStaffUpdated?.Invoke();
            Say("Maxed level and skills for " + sm.StaffInfos.Count + " worker(s).");
        }

        internal void StaffXp(int amount)
        {
            if (!Need()) return;
            var sm = StaffModel.I;
            foreach (var s in sm.StaffInfos) { s.AddXp(amount); s.OnUpdated?.Invoke(false); }
            sm.OnStaffUpdated?.Invoke();
            Say("Gave " + amount.ToString("N0") + " XP to every worker.");
        }

        internal void RefillStamina(bool quiet = false)
        {
            if (!InGame) { if (!quiet) Say("Load your smithy first."); return; }
            int n = 0;
            foreach (var s in StaffModel.I.StaffInfos)
            {
                try
                {
                    int max = s.MaxStamina;
                    if (max > 0 && s.RemainingStamina < max) { s.RemainingStamina = max; n++; }
                }
                catch { }
            }
            if (!quiet) Say(n == 0 ? "Everyone already has full stamina." : "Refilled stamina for " + n + " worker(s).");
        }

        internal void MaxMood(bool quiet = false)
        {
            if (!InGame) { if (!quiet) Say("Load your smithy first."); return; }
            int n = 0;
            foreach (var s in StaffModel.I.StaffInfos)
                if (s.Mood < 100) { s.UpdateMood(100); n++; }
            if (!quiet) Say(n == 0 ? "Everyone is already happy." : "Mood set to 100 for " + n + " worker(s).");
        }

        internal void SetSpeed(int s)
        {
            if (!Need()) return;
            TemporaryModel.I.GameSpeed = s;
            Say(s == 0 ? "Paused." : "Speed " + s + "x");
        }

        internal void SkipHour()
        {
            if (!Need()) return;
            var t = TimeModel.I;
            t.DayTimer = Mathf.Min(t.DayDuration - 0.5f, t.DayTimer + TimeModel.InGameHourDuration);
            Say("Time is now " + t.GetHourAndMinuteString());
        }

        internal void EndDay()
        {
            if (!Need()) return;
            var t = TimeModel.I;
            if (t.IsDayEnded) { Say("The day is already over."); return; }
            t.DayTimer = t.DayDuration;
            Say("Ending the work day (the day summary will open).");
        }

        static bool TryParse(string s, out long v)
        {
            v = 0;
            if (string.IsNullOrEmpty(s)) return false;
            s = s.Trim().Replace(",", "").Replace(" ", "").ToLowerInvariant();
            double mul = 1;
            if (s.EndsWith("k")) { mul = 1e3; s = s.Substring(0, s.Length - 1); }
            else if (s.EndsWith("m")) { mul = 1e6; s = s.Substring(0, s.Length - 1); }
            else if (s.EndsWith("b")) { mul = 1e9; s = s.Substring(0, s.Length - 1); }
            if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) return false;
            d *= mul;
            if (d > int.MaxValue || d < int.MinValue) return false;
            v = (long)Math.Round(d);
            return true;
        }

        // ---------- GUI ----------
        void OnGUI()
        {
            if (!_open) return;
            float scale = Mathf.Clamp(Screen.height / 1080f, 0.85f, 2.5f);
            if (T == null || !Mathf.Approximately(T.Scale, scale)) T = new Theme(scale);

            float w = 540 * scale, h = 700 * scale;
            if (_win.x < 0 || !Mathf.Approximately(_win.width, w))
                _win = new Rect(Screen.width - w - 40 * scale, (Screen.height - h) / 2f, w, h);
            _win.height = h;
            _win = GUI.Window(0x42534D, _win, DrawWindow, GUIContent.none, T.Window);
            _win.x = Mathf.Clamp(_win.x, 0, Screen.width - _win.width);
            _win.y = Mathf.Clamp(_win.y, 0, Screen.height - _win.height);
        }

        float P(float v) => v * T.Scale;

        void DrawWindow(int id)
        {
            T.HeaderBand(new Rect(0, 0, _win.width, P(72)));
            T.Badge(new Rect(P(16), P(13), P(46), P(46)));
            GUI.Label(new Rect(P(74), P(12), _win.width - P(140), P(30)), "BLACKSMITH MASTER", T.Title);
            GUI.Label(new Rect(P(74), P(40), _win.width - P(140), P(20)), "Mod Menu  ·  " + _toggleKey.Value + " to close  ·  drag to move", T.Hint);
            if (GUI.Button(new Rect(_win.width - P(48), P(21), P(30), P(30)), "×", T.Close)) _open = false;

            bool inGame = InGame;
            float y = P(86);
            DrawStats(new Rect(P(18), y, _win.width - P(36), P(62)), inGame);
            y += P(74);

            float tw = (_win.width - P(36) - P(6) * (Tabs.Length - 1)) / Tabs.Length;
            for (int i = 0; i < Tabs.Length; i++)
                if (GUI.Button(new Rect(P(18) + i * (tw + P(6)), y, tw, P(34)), Tabs[i].ToUpperInvariant(), i == _tab ? T.TabOn : T.Tab)) { _tab = i; _scroll = Vector2.zero; }
            y += P(44);

            float bottom = P(40);
            var area = new Rect(P(18), y, _win.width - P(36), _win.height - y - bottom);
            GUILayout.BeginArea(area);
            _scroll = GUILayout.BeginScrollView(_scroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, GUIStyle.none);
            if (!inGame)
            {
                GUILayout.Space(P(20));
                GUILayout.Label("Start or load a game to use the menu.", T.Body);
            }
            else
            {
                try
                {
                    switch (_tab)
                    {
                        case 0: DrawCoins(); break;
                        case 1: DrawMaterials(); break;
                        case 2: DrawResearch(); break;
                        case 3: DrawStaff(); break;
                        case 4: DrawTime(); break;
                    }
                }
                catch (Exception e) { GUILayout.Label("Error: " + e.Message, T.Note); }
            }
            GUILayout.EndScrollView();
            GUILayout.EndArea();

            string footer = Time.unscaledTime < _statusUntil ? _status : "Single-player only · back up your saves";
            GUI.Label(new Rect(P(18), _win.height - P(34), _win.width - P(36), P(26)), footer, Time.unscaledTime < _statusUntil ? T.Status : T.Hint);

            GUI.DragWindow(new Rect(0, 0, _win.width, P(76)));
        }

        void DrawStats(Rect r, bool inGame)
        {
            GUI.Box(r, GUIContent.none, T.Card);
            string[] labels = { "COINS", "DESIGN PTS", "STAFF", "DAY" };
            string[] vals = { "—", "—", "—", "—" };
            bool neg = false;
            if (inGame)
            {
                try
                {
                    var tm = TavernModel.I;
                    vals[0] = tm.SandboxData != null && tm.SandboxData.IsInfiniteMoney ? "∞" : Short(tm.money);
                    neg = vals[0] != "∞" && tm.money < 0;
                    vals[1] = tm.SandboxData != null && tm.SandboxData.IsInfiniteDesignPoints ? "∞" : Short(ResourcesModel.I.GetResearchPoints());
                    vals[2] = StaffModel.I.StaffInfos.Count.ToString();
                    vals[3] = TimeModel.I.DaysPassed + " · " + TimeModel.I.GetHourAndMinuteString();
                }
                catch { }
            }
            float cw = r.width / 4f;
            for (int i = 0; i < 4; i++)
            {
                GUI.Label(new Rect(r.x + i * cw, r.y + P(8), cw, P(16)), labels[i], T.StatLabel);
                GUI.Label(new Rect(r.x + i * cw, r.y + P(24), cw, P(30)), vals[i], i == 0 && neg ? T.StatValueNeg : T.StatValue);
            }
        }

        static string Short(long v)
        {
            double a = Math.Abs((double)v);
            return a >= 1e9 ? (v / 1e9).ToString("0.##", CultureInfo.InvariantCulture) + "B"
                : a >= 1e6 ? (v / 1e6).ToString("0.##", CultureInfo.InvariantCulture) + "M"
                : a >= 1e4 ? (v / 1e3).ToString("0.#", CultureInfo.InvariantCulture) + "K"
                : v.ToString("N0", CultureInfo.InvariantCulture);
        }

        void Section(string title)
        {
            GUILayout.Space(P(8));
            var r = GUILayoutUtility.GetRect(10, P(24), GUILayout.ExpandWidth(true));
            T.Heading(r, title);
            GUILayout.Space(P(4));
        }

        bool Btn(string label, GUIStyle s = null) => GUILayout.Button(label, s ?? T.Button, GUILayout.Height(P(34)));

        bool Check(bool v, string label)
        {
            var r = GUILayoutUtility.GetRect(10, P(30), GUILayout.ExpandWidth(true));
            var box = new Rect(r.x, r.y + (r.height - P(20)) / 2f, P(20), P(20));
            T.Box(box, v);
            GUI.Label(new Rect(box.xMax + P(10), r.y, r.width - P(30), r.height), label, T.CheckLabel);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) return !v;
            return v;
        }

        void Row(params (string label, Action act, bool neg)[] items)
        {
            GUILayout.BeginHorizontal();
            for (int i = 0; i < items.Length; i++)
            {
                if (i > 0) GUILayout.Space(P(6));
                if (Btn(items[i].label, items[i].neg ? T.ButtonNeg : T.Button)) items[i].act();
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(P(6));
        }

        string Field(string v) => GUILayout.TextField(v ?? "", T.Field, GUILayout.Height(P(34)), GUILayout.ExpandWidth(true));

        void InputRow(ref string value, string button, Action<long> act, float bw = 110)
        {
            GUILayout.BeginHorizontal();
            value = Field(value);
            GUILayout.Space(P(6));
            string v = value;
            if (GUILayout.Button(button, T.Primary, GUILayout.Height(P(34)), GUILayout.Width(P(bw))))
            { if (TryParse(v, out var n)) act(n); else Say("Enter a number like 500, 25k or 2m."); }
            GUILayout.EndHorizontal();
            GUILayout.Space(P(6));
        }

        void DrawCoins()
        {
            var tm = TavernModel.I;
            Section("ADD COINS");
            Row(("+1K", () => AddMoney(1_000), false), ("+10K", () => AddMoney(10_000), false), ("+100K", () => AddMoney(100_000), false), ("+1M", () => AddMoney(1_000_000), false));
            Row(("-1K", () => AddMoney(-1_000), true), ("-10K", () => AddMoney(-10_000), true), ("-100K", () => AddMoney(-100_000), true), ("Zero", () => SetMoney(0), true));

            Section("EXACT AMOUNT");
            GUILayout.BeginHorizontal();
            _moneyInput = Field(_moneyInput);
            GUILayout.Space(P(6));
            if (GUILayout.Button("ADD", T.Primary, GUILayout.Height(P(34)), GUILayout.Width(P(80))))
            { if (TryParse(_moneyInput, out var v)) AddMoney(v); else Say("Enter a number like 250k or 2m."); }
            GUILayout.Space(P(6));
            if (GUILayout.Button("SET", T.Primary, GUILayout.Height(P(34)), GUILayout.Width(P(80))))
            { if (TryParse(_moneyInput, out var v)) SetMoney(ClampInt(v)); else Say("Enter a number like 250k or 2m."); }
            GUILayout.EndHorizontal();
            GUILayout.Space(P(6));

            bool lm = Check(_lockMoney, "Lock coins (keeps them topped up to " + Short(_lockMoney ? _lockMoneyValue : tm.money) + ")");
            if (lm != _lockMoney) { _lockMoney = lm; _lockMoneyValue = tm.money; Say(lm ? "Coins locked at " + tm.money.ToString("N0") : "Coins unlocked."); }

            Section("SANDBOX CHEATS");
            bool inf = tm.SandboxData != null && tm.SandboxData.IsInfiniteMoney;
            bool ni = Check(inf, "Infinite coins (the game's own sandbox setting)");
            if (ni != inf) SetInfiniteMoney(ni);
            GUILayout.Label("Saved with your game. Turn it off before saving to keep your normal balance.", T.Note);

            Section("STEAM");
            bool ba = Check(BlockAchievements.Value, "Block Steam achievements");
            if (ba != BlockAchievements.Value) { BlockAchievements.Value = ba; Say(ba ? "Achievements blocked." : "Achievements allowed."); }
        }

        void DrawMaterials()
        {
            var rm = ResourcesModel.I;
            Section("WAREHOUSE STOCK");
            GUILayout.Label("Iron " + rm.GetBasicIngredientInWarehouseCount(BasicIngredientType.IronOre).ToString("N0")
                + "  ·  Copper " + rm.GetBasicIngredientInWarehouseCount(BasicIngredientType.CopperOre).ToString("N0")
                + "  ·  Silver " + rm.GetBasicIngredientInWarehouseCount(BasicIngredientType.SilverOre).ToString("N0")
                + "  ·  Gold " + rm.GetBasicIngredientInWarehouseCount(BasicIngredientType.GoldOre).ToString("N0"), T.Body);
            GUILayout.Label("Oak " + rm.GetBasicIngredientInWarehouseCount(BasicIngredientType.Oak).ToString("N0")
                + "  ·  Pine " + rm.GetBasicIngredientInWarehouseCount(BasicIngredientType.Pine).ToString("N0")
                + "  ·  Birch " + rm.GetBasicIngredientInWarehouseCount(BasicIngredientType.Birch).ToString("N0")
                + "  ·  Clay " + rm.GetBasicIngredientInWarehouseCount(BasicIngredientType.Clay).ToString("N0"), T.Body);

            Section("ADD MATERIALS");
            int amt = TryParse(_resInput, out var parsed) && parsed > 0 ? ClampInt(parsed) : 500;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Amount of each:", T.CheckLabel, GUILayout.Width(P(140)), GUILayout.Height(P(34)));
            _resInput = Field(_resInput);
            GUILayout.EndHorizontal();
            GUILayout.Space(P(6));
            Row(("Ores", () => AddIngredients(Ores, amt, "ore"), false), ("Wood", () => AddIngredients(Woods, amt, "wood"), false), ("Gems", () => AddIngredients(Gems, amt, "gem"), false));
            Row(("Clay, sand, skins, paint", () => AddIngredients(Crafting, amt, "crafting material"), false));
            if (GUILayout.Button("ADD EVERYTHING", T.Primary, GUILayout.Height(P(34)))) AddAllIngredients(amt);
            GUILayout.Space(P(4));
            GUILayout.Label("Gems go straight into gem storage, so build one first.", T.Note);

            Section("STORAGE");
            Row(("Fill ingot storages", FillIngotStorages, false), ("Fill ducat racks", FillDucatRacks, false));
            GUILayout.Label("Tops up each ingot storage with the ingot it is set to hold, and each ducat rack with its ducat type.", T.Note);
        }

        void DrawResearch()
        {
            var tm = TavernModel.I;
            Section("DESIGN POINTS");
            Row(("+500", () => AddDesignPoints(500), false), ("+5K", () => AddDesignPoints(5_000), false), ("+50K", () => AddDesignPoints(50_000), false));
            InputRow(ref _dpInput, "ADD", n => AddDesignPoints(ClampInt(n)));
            bool inf = tm.SandboxData != null && tm.SandboxData.IsInfiniteDesignPoints;
            bool ni = Check(inf, "Infinite design points (sandbox setting)");
            if (ni != inf) SetInfiniteDesign(ni);

            Section("TECH TREE");
            GUILayout.Label("Tech unlock points: " + TechTreeModel.I.PointsForTechUnlock, T.Body);
            GUILayout.Space(P(4));
            Row(("+1 point", () => AddTechPoints(1), false), ("+10 points", () => AddTechPoints(10), false));
            Row(("Complete tech tree", CompleteTechTree, false));

            Section("BLUEPRINTS");
            Row(("Unlock all blueprints", UnlockBlueprints, false));
            GUILayout.Label("Completing the tree and unlocking blueprints can't be undone in that save.", T.Note);
        }

        void DrawStaff()
        {
            Section("WORKERS");
            GUILayout.Label(StaffModel.I.StaffInfos.Count + " worker(s) hired.", T.Body);
            GUILayout.Space(P(4));
            Row(("Refill stamina", () => RefillStamina(), false), ("Max mood", () => MaxMood(), false));
            _keepStamina = Check(_keepStamina, "Keep stamina full");
            _keepMood = Check(_keepMood, "Keep mood at 100");

            Section("TRAINING");
            Row(("+1,000 XP each", () => StaffXp(1000), false), ("+10,000 XP each", () => StaffXp(10_000), false));
            Row(("Max level & all skills", MaxStaff, false));
            GUILayout.Label("Workers set to \"Do not level up\" ignore XP.", T.Note);
        }

        void DrawTime()
        {
            Section("SPEED");
            int gs = TemporaryModel.I.GameSpeed;
            GUILayout.Label("Day " + TimeModel.I.DaysPassed + "  ·  " + TimeModel.I.GetHourAndMinuteString() + "  ·  " + (gs == 0 ? "Paused" : gs + "x"), T.Body);
            GUILayout.Space(P(4));
            Row(("Pause", () => SetSpeed(0), false), ("1x", () => SetSpeed(1), false), ("3x", () => SetSpeed(3), false), ("6x", () => SetSpeed(6), false));
            Row(("10x", () => SetSpeed(10), false), ("20x", () => SetSpeed(20), false), ("40x", () => SetSpeed(40), false));
            GUILayout.Label("The game tops out at 6x. Faster speeds stay until you press a speed button in the game.", T.Note);

            Section("SKIP AHEAD");
            Row(("+1 hour", SkipHour, false), ("End the day", EndDay, false));
            GUILayout.Label("Ending the day runs the normal day summary; salaries are still paid weekly.", T.Note);
        }
    }

    [HarmonyPatch(typeof(AchievementData), nameof(AchievementData.TryUnlock))]
    static class BlockAchievementPatch
    {
        static bool Prefix() => !(Plugin.BlockAchievements != null && Plugin.BlockAchievements.Value);
    }

    [HarmonyPatch(typeof(AchievementData), nameof(AchievementData.TryUnlockWithCondition))]
    static class BlockAchievementCondPatch
    {
        static bool Prefix() => !(Plugin.BlockAchievements != null && Plugin.BlockAchievements.Value);
    }
}
