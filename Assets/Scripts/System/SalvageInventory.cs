using System;
using System.Collections.Generic;
using System.Text;
using Assets.Scripts.CarSystems;
using Assets.Scripts.CarSystems.Ui;
using Assets.Scripts.Entities;
using Assets.Scripts.System.Fileparsers;
using UnityEngine;

namespace Assets.Scripts.System
{
    public enum SalvageKind
    {
        Wheel = 0,
        Weapon = 1,
        Engine = 2,
        Suspension = 3,
        Brakes = 4,
        Special = 5
    }

    public class SalvagePart
    {
        public string Key;
        public string DisplayName;
        public SalvageKind Kind;
        public int Health;
        public int MaxHealth;
        public bool RandomCondition;
        public bool FromCar;
    }

    public static class SalvageInventory
    {
        private class TierEntry
        {
            public string Name;
            public int Training;
            public int Story;
            public bool Lowest;
        }

        private static readonly TierEntry[] WheelTiers =
        {
            new TierEntry { Name = "a", Training = 1, Story = 1, Lowest = true },
            new TierEntry { Name = "b", Training = 3, Story = 1, Lowest = false },
            new TierEntry { Name = "c", Training = 7, Story = 3, Lowest = false },
            new TierEntry { Name = "d", Training = 11, Story = 5, Lowest = false }
        };

        private static readonly TierEntry[] WeaponTiers =
        {
            Weapon("gmlight.gdf", 1, 1, true),
            Weapon("gmmedium.gdf", 3, 1, false),
            Weapon("gclight.gdf", 5, 2, false),
            Weapon("gcmedium.gdf", 7, 3, false),
            Weapon("gmheavy.gdf", 9, 4, false),
            Weapon("gcheavy.gdf", 12, 6, false),
            Weapon("gchades.gdf", 15, 7, false),
            Weapon("tmlight.gdf", 7, 3, true),
            Weapon("tmmedium.gdf", 7, 3, false),
            Weapon("tclight.gdf", 14, 7, false),
            Weapon("tcmedium.gdf", 14, 7, false),
            Weapon("tmheavy.gdf", 9, 4, false),
            Weapon("tcheavy.gdf", 14, 7, false),
            Weapon("tchades.gdf", 15, 7, false),
            Weapon("gdumb.gdf", 1, 1, true),
            Weapon("gsheat.gdf", 5, 2, false),
            Weapon("gsradar.gdf", 10, 5, false),
            Weapon("gscherub.gdf", 14, 7, false),
            Weapon("tdumb.gdf", 9, 4, true),
            Weapon("tsheat.gdf", 9, 4, false),
            Weapon("tsradar.gdf", 10, 5, false),
            Weapon("tscherub.gdf", 14, 7, false),
            Weapon("gflight.gdf", 2, 1, true),
            Weapon("gfmedium.gdf", 4, 2, false),
            Weapon("gfheavy.gdf", 8, 4, false),
            Weapon("gfpyro.gdf", 12, 6, false),
            Weapon("tflight.gdf", 14, 7, true),
            Weapon("tfmedium.gdf", 14, 7, false),
            Weapon("tfheavy.gdf", 14, 7, false),
            Weapon("tfpyro.gdf", 14, 7, false),
            Weapon("ggrenade.gdf", 2, 1, true),
            Weapon("gwhiteph.gdf", 6, 3, false),
            Weapon("gcluster.gdf", 10, 5, false),
            Weapon("gezkill.gdf", 13, 6, false),
            Weapon("goilslck.gdf", 1, 1, true),
            Weapon("gblox.gdf", 4, 2, false),
            Weapon("glandmin.gdf", 9, 4, false),
            Weapon("gfirdrop.gdf", 13, 6, false),
            Weapon("gceracer.gdf", 16, 7, false)
        };

        private static readonly TierEntry[] EngineTiers =
        {
            PartTier("01", 1, 1, true),
            PartTier("02", 5, 2, false),
            PartTier("03", 9, 4, false),
            PartTier("04", 13, 6, false)
        };

        private static readonly TierEntry[] SuspensionTiers =
        {
            PartTier("01", 1, 1, true),
            PartTier("02", 4, 2, false),
            PartTier("03", 8, 4, false),
            PartTier("04", 12, 6, false)
        };

        private static readonly TierEntry[] BrakeTiers =
        {
            PartTier("01", 1, 1, true),
            PartTier("02", 2, 1, false),
            PartTier("03", 6, 3, false),
            PartTier("04", 10, 5, false)
        };

        private static readonly TierEntry[] SpecialTiers =
        {
            PartTier("05", 1, 1, true),
            PartTier("02", 3, 1, false),
            PartTier("04", 5, 2, false),
            PartTier("07", 6, 3, false),
            PartTier("01", 7, 3, false),
            PartTier("06", 8, 4, false),
            PartTier("09", 10, 5, false),
            PartTier("03", 11, 5, false),
            PartTier("08", 13, 6, false)
        };

        private static readonly List<SalvagePart> Field = new List<SalvagePart>();
        private static readonly List<SalvagePart> Van = new List<SalvagePart>();
        private static List<SalvagePart> _vanAtMissionStart = new List<SalvagePart>();
        private static string _missionFile;
        private static readonly Dictionary<string, string> DisplayNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, int> MaxHealthByKey = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public static IList<SalvagePart> FieldParts
        {
            get { return Field; }
        }

        public static IList<SalvagePart> VanParts
        {
            get { return Van; }
        }

        public static void Clear()
        {
            Field.Clear();
            Van.Clear();
            _vanAtMissionStart = new List<SalvagePart>();
            _missionFile = null;
        }

        public static void BeginMission(string missionFile)
        {
            _missionFile = missionFile;
            Field.Clear();
            _vanAtMissionStart = CloneList(Van);
        }

        public static void PrepareRetry()
        {
            Field.Clear();
            Van.Clear();
            Van.AddRange(CloneList(_vanAtMissionStart));
        }

        public static bool ShowsSalvageScreen(string missionFile)
        {
            if (!TripCampaign.IsTripMission(missionFile))
            {
                return false;
            }

            return !string.Equals(Normalize(missionFile), "t13.msn", StringComparison.Ordinal);
        }

        public static void CollectWreck(Car car)
        {
            if (car == null || car.IsPlayer || car.Vcf == null || !TripCampaign.IsTripMission(_missionFile))
            {
                return;
            }

            Vcf vcf = car.Vcf;
            AddWheelPair(vcf.WdfFrontFilename, car.GetPartHealth(SystemType.TireFL), car.GetPartHealth(SystemType.TireFR));
            if (HasWheelFile(vcf.WdfMidFilename))
            {
                AddWheelPair(vcf.WdfMidFilename, car.GetPartHealth(SystemType.TireFL), car.GetPartHealth(SystemType.TireFR));
            }

            AddWheelPair(vcf.WdfBackFilename, car.GetPartHealth(SystemType.TireBL), car.GetPartHealth(SystemType.TireBR));

            int engineHealth = car.GetPartHealth(SystemType.Engine);
            if (engineHealth > 0)
            {
                Add("eng" + (vcf.EngineType + 1).ToString("00"), engineHealth, false);
            }

            int suspensionHealth = car.GetPartHealth(SystemType.Suspension);
            if (suspensionHealth > 0)
            {
                Add("sus" + (vcf.SuspensionType + 1).ToString("00"), suspensionHealth, false);
            }

            int brakeHealth = car.GetPartHealth(SystemType.Brakes);
            if (brakeHealth > 0)
            {
                Add("bra" + (vcf.BrakesType + 1).ToString("00"), brakeHealth, false);
            }

            if (car.WeaponsController != null && vcf.Weapons != null)
            {
                bool[] used = new bool[vcf.Weapons.Count];
                for (int i = 0; i < car.WeaponsController.WeaponCount; ++i)
                {
                    int health = car.WeaponsController.GetHealth(i);
                    if (health <= 0)
                    {
                        continue;
                    }

                    string filename = MatchWeaponFile(vcf, car.WeaponsController, i, used);
                    if (!string.IsNullOrEmpty(filename))
                    {
                        Add(filename, health, false);
                    }
                }
            }

            if (vcf.Specials != null)
            {
                for (int i = 0; i < vcf.Specials.Count; ++i)
                {
                    int health = car.SpecialsController != null ? car.SpecialsController.GetHealth(i) : 1;
                    if (health <= 0 || vcf.Specials[i] == SpecialType.None)
                    {
                        continue;
                    }

                    Add("spc" + ((int)vcf.Specials[i]).ToString("00"), health, false);
                }
            }
        }

        public static void AddScriptPart(string name)
        {
            if (string.IsNullOrEmpty(name) || !TripCampaign.IsTripMission(_missionFile))
            {
                return;
            }

            Add(name, -1, true);
        }

        public static void PrepareOffer(string missionFile)
        {
            _missionFile = missionFile;
            if (!ShowsSalvageScreen(missionFile))
            {
                Field.Clear();
                return;
            }

            string normalized = Normalize(missionFile);
            if (normalized != "t04.msn" && normalized != "t17.msn")
            {
                ReadMissionFile(missionFile);
            }

            PickGroups();
            for (int i = 0; i < Field.Count; ++i)
            {
                SalvagePart part = Field[i];
                if (part.RandomCondition || part.Health < 0)
                {
                    part.MaxHealth = LookupMaxHealth(part.Key, part.Kind);
                    part.Health = RollCondition(part.MaxHealth);
                    part.RandomCondition = false;
                }

                part.DisplayName = LookupDisplayName(part.Key, part.Kind);
            }

            Debug.Log("Field salvage offers " + Field.Count + " parts after " + missionFile + ".");
        }

        public static void TakeFieldPart(int index)
        {
            if (index < 0 || index >= Field.Count)
            {
                return;
            }

            SalvagePart part = Field[index];
            Field.RemoveAt(index);
            part.FromCar = false;
            Van.Add(part);
        }

        public static void ReturnVanPart(int index)
        {
            if (index < 0 || index >= Van.Count)
            {
                return;
            }

            SalvagePart part = Van[index];
            Van.RemoveAt(index);
            Field.Add(part);
        }

        public static void AcceptRemaining()
        {
            Field.Clear();
        }

        public static SalvagePart CreatePart(string key, int health)
        {
            return MakePart(key, health, false, false);
        }

        public static SalvagePart ClonePart(SalvagePart part)
        {
            if (part == null)
            {
                return null;
            }

            SalvagePart clone = new SalvagePart();
            clone.Key = part.Key;
            clone.DisplayName = part.DisplayName;
            clone.Kind = part.Kind;
            clone.Health = part.Health;
            clone.MaxHealth = part.MaxHealth;
            clone.RandomCondition = part.RandomCondition;
            clone.FromCar = part.FromCar;
            return clone;
        }

        public static List<SalvagePart> CopyVan()
        {
            return CloneList(Van);
        }

        public static List<SalvagePart> CopyParts(IList<SalvagePart> parts)
        {
            List<SalvagePart> copy = new List<SalvagePart>();
            if (parts == null)
            {
                return copy;
            }

            for (int i = 0; i < parts.Count; ++i)
            {
                copy.Add(ClonePart(parts[i]));
            }

            return copy;
        }

        public static void ReplaceVan(IList<SalvagePart> parts)
        {
            Van.Clear();
            if (parts == null)
            {
                return;
            }

            for (int i = 0; i < parts.Count; ++i)
            {
                Van.Add(ClonePart(parts[i]));
            }
        }

        public static void AddVanPart(SalvagePart part)
        {
            if (part != null)
            {
                Van.Add(part);
            }
        }

        public static SalvagePart TakeVanPart(int index)
        {
            if (index < 0 || index >= Van.Count)
            {
                return null;
            }

            SalvagePart part = Van[index];
            Van.RemoveAt(index);
            return part;
        }

        public static List<SalvagePart> DescribeCar(Car car)
        {
            List<SalvagePart> parts = new List<SalvagePart>();
            if (car == null || car.Vcf == null)
            {
                return parts;
            }

            Vcf vcf = car.Vcf;
            AddDescribedWheel(parts, vcf.WdfFrontFilename, car.GetPartHealth(SystemType.TireFL));
            AddDescribedWheel(parts, vcf.WdfFrontFilename, car.GetPartHealth(SystemType.TireFR));
            if (HasWheelFile(vcf.WdfMidFilename))
            {
                AddDescribedWheel(parts, vcf.WdfMidFilename, car.GetPartHealth(SystemType.TireFL));
                AddDescribedWheel(parts, vcf.WdfMidFilename, car.GetPartHealth(SystemType.TireFR));
            }

            AddDescribedWheel(parts, vcf.WdfBackFilename, car.GetPartHealth(SystemType.TireBL));
            AddDescribedWheel(parts, vcf.WdfBackFilename, car.GetPartHealth(SystemType.TireBR));
            parts.Add(MakePart("eng" + (vcf.EngineType + 1).ToString("00"), car.GetPartHealth(SystemType.Engine), false, true));
            parts.Add(MakePart("sus" + (vcf.SuspensionType + 1).ToString("00"), car.GetPartHealth(SystemType.Suspension), false, true));
            parts.Add(MakePart("bra" + (vcf.BrakesType + 1).ToString("00"), car.GetPartHealth(SystemType.Brakes), false, true));

            if (vcf.Weapons != null)
            {
                bool[] used = car.WeaponsController != null ? new bool[car.WeaponsController.WeaponCount] : null;
                for (int i = 0; i < vcf.Weapons.Count; ++i)
                {
                    string filename = vcf.Weapons[i].GdfFilename;
                    if (string.IsNullOrEmpty(filename))
                    {
                        continue;
                    }

                    int health = vcf.Weapons[i].Gdf != null ? vcf.Weapons[i].Gdf.Health : 0;
                    if (car.WeaponsController != null && vcf.Weapons[i].Gdf != null)
                    {
                        for (int w = 0; w < car.WeaponsController.WeaponCount; ++w)
                        {
                            if (used[w])
                            {
                                continue;
                            }

                            if (string.Equals(car.WeaponsController.GetWeaponFile(w), vcf.Weapons[i].Gdf.Name, StringComparison.OrdinalIgnoreCase))
                            {
                                used[w] = true;
                                health = car.WeaponsController.GetHealth(w);
                                break;
                            }
                        }
                    }

                    parts.Add(MakePart(filename, health, false, true));
                }
            }

            if (vcf.Specials != null)
            {
                for (int i = 0; i < vcf.Specials.Count; ++i)
                {
                    if (vcf.Specials[i] == SpecialType.None)
                    {
                        continue;
                    }

                    int health = car.SpecialsController != null ? car.SpecialsController.GetHealth(i) : 100;
                    parts.Add(MakePart("spc" + ((int)vcf.Specials[i]).ToString("00"), health, false, true));
                }
            }

            return parts;
        }

        public static Color ConditionColor(SalvagePart part)
        {
            if (part == null || part.Kind == SalvageKind.Special || part.MaxHealth <= 0)
            {
                return Color.white;
            }

            int level = 3 * part.Health / part.MaxHealth;
            if (level <= 0)
            {
                return new Color(0.85f, 0.15f, 0.12f);
            }

            if (level == 1)
            {
                return new Color(0.9f, 0.78f, 0.15f);
            }

            if (level == 2)
            {
                return new Color(0.25f, 0.75f, 0.28f);
            }

            return Color.white;
        }

        private static void AddWheelPair(string filename, int leftHealth, int rightHealth)
        {
            if (!HasWheelFile(filename))
            {
                return;
            }

            if (leftHealth > 0)
            {
                Add(filename, leftHealth, false);
            }

            if (rightHealth > 0)
            {
                Add(filename, rightHealth, false);
            }
        }

        private static void AddDescribedWheel(List<SalvagePart> parts, string filename, int health)
        {
            if (!HasWheelFile(filename))
            {
                return;
            }

            parts.Add(MakePart(filename, health, false, true));
        }

        private static bool HasWheelFile(string filename)
        {
            return !string.IsNullOrEmpty(filename) && !string.Equals(filename, "null", StringComparison.OrdinalIgnoreCase);
        }

        private static string MatchWeaponFile(Vcf vcf, WeaponsController weapons, int index, bool[] used)
        {
            string gdfName = weapons.GetWeaponFile(index);
            for (int i = 0; i < vcf.Weapons.Count; ++i)
            {
                if (used[i] || vcf.Weapons[i] == null || vcf.Weapons[i].Gdf == null)
                {
                    continue;
                }

                if (string.Equals(vcf.Weapons[i].Gdf.Name, gdfName, StringComparison.OrdinalIgnoreCase))
                {
                    used[i] = true;
                    return vcf.Weapons[i].GdfFilename;
                }
            }

            return null;
        }

        private static void ReadMissionFile(string missionFile)
        {
            string missionName = Normalize(missionFile);
            int dot = missionName.LastIndexOf('.');
            string fsiName = (dot >= 0 ? missionName.Substring(0, dot) : missionName) + ".fsi";
            FastBinaryReader reader = VirtualFilesystem.Instance.GetFileStream(fsiName);
            if (reader == null || reader.Data == null)
            {
                return;
            }

            string text = Encoding.ASCII.GetString(reader.Data, 0, reader.Data.Length);
            string[] lines = text.Replace("\r", "\n").Split('\n');
            for (int i = 0; i < lines.Length; ++i)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }

                int cut = line.IndexOfAny(new[] { ' ', '\t' });
                if (cut >= 0)
                {
                    line = line.Substring(0, cut);
                }

                Add(line, -1, true);
            }
        }

        private static void Add(string name, int health, bool randomCondition)
        {
            string key;
            SalvageKind kind;
            if (!TryNormalize(name, out key, out kind))
            {
                return;
            }

            int level = TierLevel(_missionFile);
            if (!Clamp(ref key, kind, level))
            {
                return;
            }

            SalvagePart part = MakePart(key, health, randomCondition, false);
            Field.Add(part);
        }

        private static SalvagePart MakePart(string key, int health, bool randomCondition, bool fromCar)
        {
            SalvageKind kind = KindOf(key);
            SalvagePart part = new SalvagePart();
            part.Key = key;
            part.Kind = kind;
            part.Health = health;
            part.MaxHealth = LookupMaxHealth(key, kind);
            part.RandomCondition = randomCondition;
            part.FromCar = fromCar;
            part.DisplayName = LookupDisplayName(key, kind);
            return part;
        }

        private static bool TryNormalize(string name, out string key, out SalvageKind kind)
        {
            key = null;
            kind = SalvageKind.Wheel;
            if (string.IsNullOrEmpty(name))
            {
                return false;
            }

            string trimmed = name.Trim().ToLowerInvariant();
            int slash = Math.Max(trimmed.LastIndexOf('/'), trimmed.LastIndexOf('\\'));
            if (slash >= 0)
            {
                trimmed = trimmed.Substring(slash + 1);
            }

            if (trimmed.EndsWith(".wdf", StringComparison.Ordinal))
            {
                kind = SalvageKind.Wheel;
                string stem = trimmed.Substring(0, trimmed.Length - 4);
                if (stem.Length >= 8)
                {
                    stem = "wauto_0" + stem.Substring(7);
                }

                key = stem + ".wdf";
                return true;
            }

            if (trimmed.EndsWith(".gdf", StringComparison.Ordinal))
            {
                kind = SalvageKind.Weapon;
                key = trimmed;
                return true;
            }

            if (trimmed.StartsWith("eng", StringComparison.Ordinal))
            {
                kind = SalvageKind.Engine;
                key = trimmed;
                return true;
            }

            if (trimmed.StartsWith("sus", StringComparison.Ordinal))
            {
                kind = SalvageKind.Suspension;
                key = trimmed;
                return true;
            }

            if (trimmed.StartsWith("bra", StringComparison.Ordinal))
            {
                kind = SalvageKind.Brakes;
                key = trimmed;
                return true;
            }

            if (trimmed.StartsWith("spc", StringComparison.Ordinal))
            {
                kind = SalvageKind.Special;
                key = trimmed;
                return true;
            }

            return false;
        }

        private static SalvageKind KindOf(string key)
        {
            SalvageKind kind;
            string normalized;
            if (TryNormalize(key, out normalized, out kind))
            {
                return kind;
            }

            return SalvageKind.Weapon;
        }

        private static bool Clamp(ref string key, SalvageKind kind, int level)
        {
            TierEntry[] table;
            int compareAt;
            switch (kind)
            {
                case SalvageKind.Wheel:
                    table = WheelTiers;
                    compareAt = 7;
                    break;
                case SalvageKind.Weapon:
                    table = WeaponTiers;
                    compareAt = 0;
                    break;
                case SalvageKind.Engine:
                    table = EngineTiers;
                    compareAt = 3;
                    break;
                case SalvageKind.Suspension:
                    table = SuspensionTiers;
                    compareAt = 3;
                    break;
                case SalvageKind.Brakes:
                    table = BrakeTiers;
                    compareAt = 3;
                    break;
                default:
                    table = SpecialTiers;
                    compareAt = 3;
                    break;
            }

            int match = -1;
            for (int i = 0; i < table.Length; ++i)
            {
                if (compareAt + table[i].Name.Length <= key.Length &&
                    string.Compare(key, compareAt, table[i].Name, 0, table[i].Name.Length, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    match = i;
                    break;
                }
            }

            if (match < 0)
            {
                return false;
            }

            int index = match;
            bool allowed = false;
            while (index >= 0 && !table[index].Lowest)
            {
                if (table[index].Story <= level)
                {
                    allowed = true;
                    break;
                }

                index--;
            }

            if (!allowed)
            {
                allowed = index >= 0 && table[index].Lowest;
            }

            if (!allowed)
            {
                return false;
            }

            if (index != match)
            {
                string replacement = table[index].Name;
                if (compareAt == 0)
                {
                    key = replacement;
                }
                else
                {
                    key = key.Substring(0, compareAt) + replacement + key.Substring(compareAt + replacement.Length);
                }
            }

            return true;
        }

        private static int TierLevel(string missionFile)
        {
            int index = TripIndex(missionFile);
            if (index < 0)
            {
                return 1;
            }

            return index + 2;
        }

        private static int TripIndex(string missionFile)
        {
            string normalized = Normalize(missionFile);
            string[] missions =
            {
                "t01.msn", "t02.msn", "t03.msn", "t04.msn", "t05.msn", "t06.msn", "t07.msn", "t08.msn",
                "t09.msn", "t10.msn", "t11.msn", "t12.msn", "t13.msn", "t14.msn", "t15.msn", "t16.msn", "t17.msn"
            };

            for (int i = 0; i < missions.Length; ++i)
            {
                if (missions[i] == normalized)
                {
                    return i;
                }
            }

            return -1;
        }

        private static void PickGroups()
        {
            List<SalvagePart> kept = new List<SalvagePart>();
            List<List<SalvagePart>> groups = new List<List<SalvagePart>>();
            for (int i = 0; i < Field.Count; ++i)
            {
                SalvagePart part = Field[i];
                List<SalvagePart> group = null;
                for (int g = 0; g < groups.Count; ++g)
                {
                    if (groups[g][0].Kind == part.Kind &&
                        string.Equals(groups[g][0].Key, part.Key, StringComparison.OrdinalIgnoreCase))
                    {
                        group = groups[g];
                        break;
                    }
                }

                if (group == null)
                {
                    group = new List<SalvagePart>();
                    groups.Add(group);
                }

                group.Add(part);
            }

            for (int g = 0; g < groups.Count; ++g)
            {
                List<SalvagePart> group = groups[g];
                int keep;
                if (group[0].Kind == SalvageKind.Wheel)
                {
                    keep = 4;
                }
                else if (group[0].Kind == SalvageKind.Special)
                {
                    keep = 1;
                }
                else
                {
                    keep = 2;
                    int roll = UnityEngine.Random.Range(0, int.MaxValue);
                    if ((roll & 1) != 0)
                    {
                        keep++;
                    }
                    else if ((roll & 2) != 0)
                    {
                        keep--;
                    }
                }

                if (keep > group.Count)
                {
                    keep = group.Count;
                }

                bool[] taken = new bool[group.Count];
                for (int n = 0; n < keep; ++n)
                {
                    int pick;
                    do
                    {
                        pick = UnityEngine.Random.Range(0, group.Count);
                    }
                    while (taken[pick]);

                    taken[pick] = true;
                    kept.Add(group[pick]);
                }
            }

            Field.Clear();
            Field.AddRange(kept);
        }

        private static int RollCondition(int full)
        {
            if (full <= 0)
            {
                full = 100;
            }

            int roll = UnityEngine.Random.Range(0, 100);
            if (roll < 5)
            {
                return full;
            }

            if (roll < 0x1e)
            {
                return full * 3 / 4;
            }

            if (roll < 0x32)
            {
                return full / 4;
            }

            return full / 2;
        }

        private static int LookupMaxHealth(string key, SalvageKind kind)
        {
            int cached;
            if (MaxHealthByKey.TryGetValue(key, out cached))
            {
                return cached;
            }

            int max = 100;
            try
            {
                if (kind == SalvageKind.Weapon)
                {
                    Gdf gdf = GdfParser.ParseGdf(key);
                    if (gdf != null && gdf.Health > 0)
                    {
                        max = gdf.Health;
                    }
                }
                else if (kind == SalvageKind.Engine || kind == SalvageKind.Suspension || kind == SalvageKind.Brakes)
                {
                    max = 250;
                }
            }
            catch (Exception)
            {
                max = kind == SalvageKind.Weapon ? 100 : 250;
            }

            MaxHealthByKey[key] = max;
            return max;
        }

        private static string LookupDisplayName(string key, SalvageKind kind)
        {
            string cached;
            if (DisplayNames.TryGetValue(key, out cached))
            {
                return cached;
            }

            string display = key;
            try
            {
                if (kind == SalvageKind.Weapon)
                {
                    Gdf gdf = GdfParser.ParseGdf(key);
                    if (gdf != null && !string.IsNullOrEmpty(gdf.Name))
                    {
                        display = gdf.Name;
                    }
                }
                else if (kind == SalvageKind.Wheel)
                {
                    Wdf wdf = WdfParser.ParseWdf(key);
                    if (wdf != null && !string.IsNullOrEmpty(wdf.Name))
                    {
                        display = wdf.Name;
                    }
                }
                else if (kind == SalvageKind.Engine)
                {
                    display = "Engine " + key.Substring(3);
                }
                else if (kind == SalvageKind.Suspension)
                {
                    display = "Suspension " + key.Substring(3);
                }
                else if (kind == SalvageKind.Brakes)
                {
                    display = "Brakes " + key.Substring(3);
                }
                else if (kind == SalvageKind.Special)
                {
                    display = SpecialName(key);
                }
            }
            catch (Exception)
            {
                display = key;
            }

            DisplayNames[key] = display;
            return display;
        }

        private static string SpecialName(string key)
        {
            int id;
            if (key.Length >= 5 && int.TryParse(key.Substring(3), out id) && Enum.IsDefined(typeof(SpecialType), id))
            {
                return ((SpecialType)id).ToString();
            }

            return key;
        }

        private static List<SalvagePart> CloneList(List<SalvagePart> source)
        {
            List<SalvagePart> copy = new List<SalvagePart>();
            if (source == null)
            {
                return copy;
            }

            for (int i = 0; i < source.Count; ++i)
            {
                SalvagePart part = source[i];
                SalvagePart clone = new SalvagePart();
                clone.Key = part.Key;
                clone.DisplayName = part.DisplayName;
                clone.Kind = part.Kind;
                clone.Health = part.Health;
                clone.MaxHealth = part.MaxHealth;
                clone.RandomCondition = part.RandomCondition;
                clone.FromCar = part.FromCar;
                copy.Add(clone);
            }

            return copy;
        }

        private static string Normalize(string missionFile)
        {
            if (string.IsNullOrEmpty(missionFile))
            {
                return string.Empty;
            }

            string name = missionFile.Replace('\\', '/');
            int slash = name.LastIndexOf('/');
            if (slash >= 0)
            {
                name = name.Substring(slash + 1);
            }

            return name.ToLowerInvariant();
        }

        private static TierEntry Weapon(string name, int training, int story, bool lowest)
        {
            return new TierEntry { Name = name, Training = training, Story = story, Lowest = lowest };
        }

        private static TierEntry PartTier(string name, int training, int story, bool lowest)
        {
            return new TierEntry { Name = name, Training = training, Story = story, Lowest = lowest };
        }
    }
}
