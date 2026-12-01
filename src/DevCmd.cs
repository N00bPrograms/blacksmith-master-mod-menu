#if DEVCMD
using System;
using System.IO;
using BepInEx;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BlacksmithMasterModMenu
{
    // Dev-only: runs one command from BepInEx/bmcmd.txt and writes the result to bmcmd.out.
    static class DevCmd
    {
        static float _next;
        public static void Poll(Plugin p)
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.5f;
            string f = Path.Combine(Paths.BepInExRootPath, "bmcmd.txt");
            if (!File.Exists(f)) return;
            string cmd = File.ReadAllText(f).Trim();
            File.Delete(f);
            string outp;
            try { outp = Run(p, cmd); } catch (Exception e) { outp = "ERR " + e; }
            File.WriteAllText(Path.Combine(Paths.BepInExRootPath, "bmcmd.out"), outp);
        }

        static string Dump()
        {
            string scene = SceneManager.GetActiveScene().name + "#" + SceneManager.GetActiveScene().buildIndex;
            if (!Plugin.InGame) return "scene=" + scene + " not in game";
            var tm = TavernModel.I; var rm = ResourcesModel.I; var t = TimeModel.I;
            string staff = "";
            foreach (var s in StaffModel.I.StaffInfos) { int mx = -1; try { mx = s.MaxStamina; } catch { } staff += $"[{s.Type} L{s.Level} xp{s.Xp} mood{s.Mood} st{s.RemainingStamina:0}/{mx}] "; }
            string ing = "";
            foreach (BasicIngredientType b in Enum.GetValues(typeof(BasicIngredientType))) if (b != BasicIngredientType.None) ing += b + "=" + rm.GetTotalBasicIngredientCount(b) + " ";
            string st = "";
            foreach (var s in rm.StorageData) st += $"[{s.IngotTypeChosen}/{s.IngotSizeChosen} {s.IngotsStored}/{s.Capacity}] ";
            foreach (var d in rm.DucatRackData) st += $"[duc {d.DucatType} {d.AmountStored}/{d.Capacity}] ";
            return $"scene={scene} day={t.DaysPassed + 1} {t.GetHourAndMinuteString()} timer={t.DayTimer:0}/{t.DayDuration:0} ended={t.IsDayEnded} speed={TemporaryModel.I.GameSpeed} ts={Time.timeScale} money={tm.money} infM={tm.SandboxData?.IsInfiniteMoney} dp={rm.GetResearchPoints()} techpts={TechTreeModel.I.PointsForTechUnlock} block={Plugin.BlockAchievements.Value}\nstaff: {staff}\ning: {ing}\nstorage: {st}";
        }

        static string Run(Plugin p, string cmd)
        {
            var a = cmd.Split(new[] { ' ' }, 2);
            switch (a[0])
            {
                case "state": return Dump();
                case "open": p._open = !p._open; return "open=" + p._open;
                case "tab": p._tab = int.Parse(a[1]); return "tab=" + p._tab;
                case "fonts": { string o = ""; foreach (var f in Resources.FindObjectsOfTypeAll<Font>()) o += f.name + "\n"; foreach (var t in Resources.FindObjectsOfTypeAll<TMPro.TMP_FontAsset>()) o += "TMP " + t.name + " src=" + (t.sourceFontFile ? t.sourceFontFile.name : "null") + "\n"; return o; }
                case "money": p.AddMoney(long.Parse(a[1])); return Dump();
                case "setmoney": p.SetMoney(int.Parse(a[1])); return Dump();
                case "infmoney": p.SetInfiniteMoney(a[1] == "1"); return Dump();
                case "ing": p.AddAllIngredients(int.Parse(a[1])); return Dump();
                case "ingots": p.FillIngotStorages(); return Dump();
                case "ducats": p.FillDucatRacks(); return Dump();
                case "dp": p.AddDesignPoints(int.Parse(a[1])); return Dump();
                case "tech": p.AddTechPoints(int.Parse(a[1])); return Dump();
                case "techall": p.CompleteTechTree(); return Dump();
                case "bp": p.UnlockBlueprints(); return Dump();
                case "staffmax": p.MaxStaff(); return Dump();
                case "staffxp": p.StaffXp(int.Parse(a[1])); return Dump();
                case "stamina": p.RefillStamina(); return Dump();
                case "mood": p.MaxMood(); return Dump();
                case "speed": p.SetSpeed(int.Parse(a[1])); return Dump();
                case "hour": p.SkipHour(); return Dump();
                case "endday": p.EndDay(); return Dump();
                case "newday": UnityEngine.Object.FindObjectOfType<TavernController>().OnStartNewDayClicked(); return Dump();
                case "wh": { string o = ""; foreach (BasicIngredientType b in Enum.GetValues(typeof(BasicIngredientType))) if (b != BasicIngredientType.None) o += b + "=" + ResourcesModel.I.GetBasicIngredientInWarehouseCount(b) + "/" + ResourcesModel.I.GetTotalBasicIngredientCount(b) + " "; return o; }
                case "block": Plugin.BlockAchievements.Value = a[1] == "1"; return "block=" + Plugin.BlockAchievements.Value;
                case "shot": ScreenCapture.CaptureScreenshot(a[1]); return "shot " + a[1];
                case "load": SceneReloader.LoadNewScene(a[1]); return "loading " + a[1];
            }
            return "unknown";
        }
    }
}
#endif
