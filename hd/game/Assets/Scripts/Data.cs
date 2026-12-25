using System; using System.Collections.Generic; using UnityEngine;
namespace TwinPenguin
{
    [Serializable] public class QuestState { public int id, goal, have; public bool done; }
    /// <summary>What was found and done on Penguin Island. One bit for every place, chest, fish, chick and shell; a job is 0 new, 1 started, 2 done.</summary>
    [Serializable] public class IsleSave { public int places, chests, fish, chicks, shells, lake, track = -1, hour; public int[] job = new int[Land.Jobs]; public bool seen, glider, hero, all; public float x, z, yaw, slideBest; }
    [Serializable] public class SaveData
    {
        public int ver = 1, coins = 600, gems = 15, xp, level = 1, runs, map, dailyStreak, tips, bestCombo; public float best, totalM; public int bestScore; public string dailyDay = "", name = "Explorer"; public int[] gear = { 1, 0, 0, 0, 0, 0 }, outfit = { 0, 0 }, chests = { 1, 0, 0 }, stars = new int[60]; public List<int> owned = new List<int> { 0 }; public List<QuestState> quests = new List<QuestState>(); public int questsDone;
        public float music = .7f, sfx = 1; public float voice = 1; public bool mic; public string nick = ""; public bool vibrate = true; public int quality = -1;
        /// <summary>One penguin or two, which one runs alone, and the records of that mode.</summary>
        public bool solo; public int one, goldFish, news; public float bestSolo;
        public IsleSave isle = new IsleSave();
    }
    /// <summary>All progress rules: levels, gear, outfits, quests, chests and the 60-stage journey. No Unity objects, so it can be tested directly.</summary>
    public static class Rpg
    {
        public static SaveData D = new SaveData(); public static event Action Changed; public static System.Random Rnd = new System.Random();
        const string Key = "tp.save";
        public static bool WelcomeBack; public static void Load() { try { var j = PlayerPrefs.GetString(Key, ""); D = j.Length > 0 ? JsonUtility.FromJson<SaveData>(j) : new SaveData(); if (j.Length == 0 && Cloud.Old(Cloud.OldUid).Length > 0) { D.coins += 1500; D.gems += 20; WelcomeBack = true; } } catch { D = new SaveData(); } Fix(); }
        public static void Fix() { if (D.gear == null || D.gear.Length != 6) { var o = D.gear ?? new int[0]; D.gear = new int[6]; Array.Copy(o, D.gear, Mathf.Min(6, o.Length)); } if (D.outfit == null || D.outfit.Length != 2) D.outfit = new[] { 0, 0 }; if (D.chests == null || D.chests.Length != 3) D.chests = new int[3]; if (D.stars == null || D.stars.Length != Stages) { var o = D.stars ?? new int[0]; D.stars = new int[Stages]; Array.Copy(o, D.stars, Mathf.Min(Stages, o.Length)); } D.one = Mathf.Clamp(D.one, 0, 1); D.isle ??= new IsleSave(); if (D.isle.job == null || D.isle.job.Length != Land.Jobs) { var o = D.isle.job ?? new int[0]; D.isle.job = new int[Land.Jobs]; Array.Copy(o, D.isle.job, Mathf.Min(Land.Jobs, o.Length)); } D.isle.hour = Mathf.Clamp(D.isle.hour, 0, 2); if (D.owned == null || !D.owned.Contains(0)) (D.owned ??= new List<int>()).Add(0); for (int i = 0; i < 2; i++) if (!D.owned.Contains(D.outfit[i])) D.outfit[i] = 0; D.level = Mathf.Clamp(D.level, 1, MaxLevel); D.quests ??= new List<QuestState>(); D.quests.RemoveAll(q => q.id < 0 || q.id >= Quests.Length); while (D.quests.Count < 3) D.quests.Add(NewQuest()); }
        /// <summary>Tests of the island never touch the real save.</summary>
        public static bool Dry; public static void Save() { if (Dry) { Changed?.Invoke(); return; } PlayerPrefs.SetString(Key, JsonUtility.ToJson(D)); PlayerPrefs.Save(); Changed?.Invoke(); }

        // ---- levels
        public const int MaxLevel = 60; public static int XpFor(int level) => 220 + (level - 1) * 140 + (level - 1) * (level - 1) * 9;
        public static readonly string[] Ranks = { "Hatchling", "Slider", "Trail Scout", "Ice Runner", "Storm Chaser", "Ridge Guard", "Glacier Knight", "Summit Hero", "Aurora Keeper", "Twin Legend" };
        public static string Rank(int level) => Ranks[Mathf.Clamp((level - 1) / 6, 0, Ranks.Length - 1)];
        /// <summary>Adds XP and returns how many levels were gained. Each level gives gems and a chest.</summary>
        public static int AddXp(int n) { D.xp += Mathf.Max(0, n); int up = 0; while (D.level < MaxLevel && D.xp >= XpFor(D.level)) { D.xp -= XpFor(D.level); D.level++; up++; D.gems += 5; D.chests[D.level % 5 == 0 ? 2 : D.level % 2 == 0 ? 1 : 0]++; } if (D.level >= MaxLevel) D.xp = Mathf.Min(D.xp, XpFor(MaxLevel)); return up; }

        // ---- gear
        public class Gear { public string name, icon, what; public int cost; public Func<int, string> val; }
        public const int GearMax = 15;
        public static readonly Gear[] Gears = {
            new Gear { name = "Trail Shield", icon = "shield", what = "Shield pickup lasts longer", cost = 220, val = l => $"{ShieldTime(l):0} s" }, new Gear { name = "Fish Magnet", icon = "magnet", what = "Magnet pickup lasts longer", cost = 200, val = l => $"{MagnetTime(l):0.0} s" }, new Gear { name = "Rocket Sled", icon = "dash", what = "Dash lasts longer and hits harder", cost = 260, val = l => $"{DashTime(l):0.0} s" },
            new Gear { name = "Lucky Pouch", icon = "coin", what = "More fish coins from every run", cost = 240, val = l => $"+{(CoinMul(l) - 1) * 100:0}%" }, new Gear { name = "Explorer Map", icon = "xp", what = "More XP from every run", cost = 240, val = l => $"+{(XpMul(l) - 1) * 100:0}%" }, new Gear { name = "Second Wind", icon = "heart", what = "Chance to get up after a crash", cost = 420, val = l => $"{WindChance(l) * 100:0}%" } };
        public static float ShieldTime(int l) => 12 + l * 2; public static float MagnetTime(int l) => 7 + l * .8f; public static float DashTime(int l) => 3.2f + l * .22f; public static float CoinMul(int l) => 1 + l * .05f; public static float XpMul(int l) => 1 + l * .05f; public static float WindChance(int l) => l * .035f; public const float DoubleTime = 10;
        public static int GearCost(int i) => Mathf.RoundToInt(Gears[i].cost * Mathf.Pow(1.34f, D.gear[i]) / 10) * 10; public static int GearNeed(int i) => 1 + D.gear[i] * 2;
        public static bool Upgrade(int i) { if (D.gear[i] >= GearMax || D.level < GearNeed(i) || D.coins < GearCost(i)) return false; D.coins -= GearCost(i); D.gear[i]++; Track(Q.Upgrade, 1); Save(); return true; }

        // ---- outfits
        public class Fit { public string name, perk; public int coins, gems, level; }
        public static readonly Fit[] Fits = { new Fit { name = "Classic", perk = "The original look" }, new Fit { name = "Cozy Scarf", perk = "+10% fish coins", coins = 1500, level = 2 }, new Fit { name = "Cool Shades", perk = "+15% score", coins = 4000, level = 4 }, new Fit { name = "Arctic Explorer", perk = "Magnet lasts 25% longer", coins = 9000, level = 8 }, new Fit { name = "Glacier Monarch", perk = "Starts every run with a shield", gems = 120, level = 12 }, new Fit { name = "Aurora Glow", perk = "+20% XP", gems = 200, level = 18 } };
        public static bool Buy(int i) { var f = Fits[i]; if (D.owned.Contains(i) || D.level < f.level || D.coins < f.coins || D.gems < f.gems) return false; D.coins -= f.coins; D.gems -= f.gems; D.owned.Add(i); Save(); return true; }
        public static bool Wearing(int fit) => D.outfit[0] == fit || D.outfit[1] == fit;

        // ---- quests
        public enum Q { Run, Coins, Jump, Slide, Swing, Swim, Near, Dash, Twin, Upgrade, Gems, Combo, Dodge, Ramp, Fly, Ring, Fish, Gate }
        public class Quest { public Q kind; public string text; public int goal, step; public bool oneRun; }
        public static readonly Quest[] Quests = { new Quest { kind = Q.Run, text = "Travel {0} m", goal = 1200, step = 400 }, new Quest { kind = Q.Run, text = "Travel {0} m in one run", goal = 500, step = 150, oneRun = true }, new Quest { kind = Q.Coins, text = "Collect {0} fish coins", goal = 200, step = 80 }, new Quest { kind = Q.Coins, text = "Collect {0} fish coins in one run", goal = 90, step = 30, oneRun = true }, new Quest { kind = Q.Jump, text = "Jump over {0} obstacles", goal = 20, step = 8 }, new Quest { kind = Q.Slide, text = "Slide under {0} gates", goal = 15, step = 6 }, new Quest { kind = Q.Swing, text = "Swing across {0} chasms", goal = 2, step = 1 }, new Quest { kind = Q.Swim, text = "Swim {0} rivers", goal = 2, step = 1 }, new Quest { kind = Q.Near, text = "Make {0} close calls", goal = 12, step = 5 }, new Quest { kind = Q.Dash, text = "Smash {0} obstacles with Dash", goal = 6, step = 3 }, new Quest { kind = Q.Twin, text = "Do {0} twin moves", goal = 8, step = 4 }, new Quest { kind = Q.Upgrade, text = "Upgrade gear {0} times", goal = 1, step = 1 }, new Quest { kind = Q.Gems, text = "Find {0} gems", goal = 4, step = 2 }, new Quest { kind = Q.Combo, text = "Reach a x{0} combo", goal = 15, step = 5, oneRun = true }, new Quest { kind = Q.Dodge, text = "Survive {0} avalanches", goal = 1, step = 1 },
            new Quest { kind = Q.Ramp, text = "Do {0} big jumps from ramps", goal = 4, step = 2 }, new Quest { kind = Q.Fly, text = "Fly {0} times with the glider", goal = 1, step = 1 }, new Quest { kind = Q.Ring, text = "Fly through {0} rings", goal = 6, step = 3 }, new Quest { kind = Q.Fish, text = "Find {0} golden fish", goal = 3, step = 2 }, new Quest { kind = Q.Gate, text = "Pass {0} checkpoints", goal = 4, step = 2 } };
        public static string QuestText(QuestState q) { var t = string.Format(Quests[q.id].text, q.goal); return q.goal > 1 ? t : t.Replace(" 1 times", " once").Replace("1 avalanches", "an avalanche").Replace("1 rivers", "a river").Replace("1 chasms", "a chasm"); } public static int QuestCoins(QuestState q) => 150 + D.level * 20; public static int QuestXp(QuestState q) => 80 + D.level * 12;
        static QuestState NewQuest() { int id, t = 0; do id = Rnd.Next(Quests.Length); while (D.quests.Exists(x => x.id == id || Quests[x.id].kind == Quests[id].kind) && ++t < 60 || D.solo && Quests[id].kind == Q.Twin); int tier = Mathf.Min(6, D.questsDone / 4); return new QuestState { id = id, goal = Quests[id].goal + Quests[id].step * tier }; }
        public static event Action<QuestState> QuestDone;
        public static void Track(Q k, int n, bool best = false) { foreach (var q in D.quests) { if (q.done || Quests[q.id].kind != k) continue; q.have = best ? Mathf.Max(q.have, n) : q.have + n; if (q.have >= q.goal) { q.have = q.goal; q.done = true; QuestDone?.Invoke(q); } } }
        public static void RunStarted() { foreach (var q in D.quests) if (!q.done && Quests[q.id].oneRun) q.have = 0; }
        public static bool Claim(int slot) { var q = D.quests[slot]; if (!q.done) return false; D.coins += QuestCoins(q); AddXp(QuestXp(q)); D.gems += 2; D.questsDone++; D.quests.RemoveAt(slot); D.quests.Insert(slot, NewQuest()); Save(); return true; }

        /// <summary>Changes a quest that does not fit, for some coins.</summary>
        public const int SwapCost = 100; public static bool SwapQuest(int slot) { if (D.quests[slot].done || D.coins < SwapCost) return false; D.coins -= SwapCost; var q = NewQuest(); D.quests[slot] = q; Save(); return true; }

        // ---- chests and daily gift
        public static readonly string[] ChestNames = { "Wooden chest", "Silver chest", "Golden chest" }; public struct Loot { public int coins, gems, xp; }
        public static Loot Open(int tier) { var l = new Loot(); if (D.chests[tier] <= 0) return l; D.chests[tier]--; int k = tier == 0 ? 1 : tier == 1 ? 3 : 8; l.coins = (120 + Rnd.Next(120)) * k; l.gems = tier == 0 ? Rnd.Next(3) : tier == 1 ? 3 + Rnd.Next(4) : 12 + Rnd.Next(10); l.xp = 40 * k; D.coins += l.coins; D.gems += l.gems; AddXp(l.xp); Save(); return l; }
        public static readonly Loot[] Daily = { new Loot { coins = 200 }, new Loot { coins = 350 }, new Loot { gems = 5 }, new Loot { coins = 600 }, new Loot { gems = 10 }, new Loot { coins = 1000 }, new Loot { coins = 1500, gems = 25 } };
        public static bool DailyReady(DateTime now) => D.dailyDay != now.ToString("yyyyMMdd"); public static int DailySlot(DateTime now) => D.dailyDay == now.AddDays(-1).ToString("yyyyMMdd") || D.dailyDay == now.ToString("yyyyMMdd") ? D.dailyStreak % 7 : 0;
        public static Loot TakeDaily(DateTime now) { if (!DailyReady(now)) return new Loot(); int s = DailySlot(now); var l = Daily[s]; D.coins += l.coins; D.gems += l.gems; D.dailyStreak = s + 1; D.dailyDay = now.ToString("yyyyMMdd"); Save(); return l; }

        // ---- journey: 60 stages. Part one has 10 short ones for each map (0-29), part two 10 long ones (30-59)
        public const int Stages = 60, PartTwo = 30; public struct Stage { public int n; public MapId map; public int metres, coins, start; public float speed, extra; }
        /// <summary>Where on the 3 km course a stage starts, so every stage shows other places.</summary>
        static readonly int[] StartOne = { 0, 650, 1650, 1000, 2100, 1350, 2850, 750, 1750, 1100 }, StartTwo = { 0, 1000, 1650, 2100, 750, 2850, 1350, 650, 1750, 0 };
        public static Stage GetStage(int i)
        {
            int k = i % 10, m = i % PartTwo / 10; if (i < PartTwo) return new Stage { n = i, map = (MapId)m, start = StartOne[k], metres = 350 + k * 90 + m * 100, coins = 40 + k * 12 + m * 15, speed = 11.5f + k * .45f + m * .8f, extra = 250 + k * 130 };
            return new Stage { n = i, map = (MapId)m, start = StartTwo[k], metres = 1300 + k * 170 + m * 80, coins = 150 + k * 20 + m * 15, speed = 13.5f + k * .45f + m * .6f, extra = 800 + k * 130 };
        }
        /// <summary>One penguin meets about half as many coins as two.</summary>
        public static int StageCoins(int i, bool solo) => solo ? Mathf.RoundToInt(GetStage(i).coins * .6f / 5) * 5 : GetStage(i).coins; public static int StagePay(int i) => 60 + i * 12;
        public static bool StageOpen(int i) => i == 0 || (i >= PartTwo && i % 10 == 0 ? D.stars[i - 21] > 0 : D.stars[i - 1] > 0) || (i < PartTwo && i % 10 == 0 && D.level >= i / 10 * 6); public static int StarSum() { int s = 0; foreach (var x in D.stars) s += x; return s; }
        public static int StageStars(int goal, int coins, bool clean) => 1 + (coins >= goal ? 1 : 0) + (clean ? 1 : 0);
        public static int ReviveCost(int used) => 3 << Mathf.Min(used, 5);
    }
}
