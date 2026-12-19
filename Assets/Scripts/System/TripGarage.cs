using System;
using System.Collections.Generic;
using System.Text;
using Assets.Scripts.CarSystems.Ui;
using Assets.Scripts.Entities;
using Assets.Scripts.System.Fileparsers;
using UnityEngine;

namespace Assets.Scripts.System
{
    public class GarageSlot
    {
        public string Label;
        public SalvageKind Kind;
        public int MountPoint;
        public HardpointMeshType MeshType;
        public bool Required;
        public bool WheelPair;
        public SalvagePart Part;
        public int HealthB;
        public int Ammo;
    }

    public static class TripGarage
    {
        public const string CarFilename = "open76car";
        public const int RepairBudgetMax = 32;

        private static readonly List<GarageSlot> Slots = new List<GarageSlot>();
        private static readonly List<SalvagePart> Repairs = new List<SalvagePart>();
        private static readonly List<int> RepairCosts = new List<int>();
        private static List<SalvagePart> _repairsAtMissionStart = new List<SalvagePart>();
        private static PlayerCarState _carried;
        private static Vcf _baseVcf;
        private static string _status = "";
        private static int _repairLeft = RepairBudgetMax;
        private static bool _open;

        public static IList<GarageSlot> CarSlots
        {
            get { return Slots; }
        }

        public static IList<SalvagePart> RepairParts
        {
            get { return Repairs; }
        }

        public static int RepairLeft
        {
            get { return _repairLeft; }
        }

        public static string Status
        {
            get { return _status; }
        }

        public static bool IsOpen
        {
            get { return _open; }
        }

        public static void Clear()
        {
            Slots.Clear();
            Repairs.Clear();
            RepairCosts.Clear();
            _repairsAtMissionStart = new List<SalvagePart>();
            _carried = null;
            _baseVcf = null;
            _repairLeft = RepairBudgetMax;
            _open = false;
            _status = "";
        }

        public static void BeginMission()
        {
            _repairsAtMissionStart = SalvageInventory.CopyParts(Repairs);
        }

        public static void PrepareRetry()
        {
            Repairs.Clear();
            RepairCosts.Clear();
            List<SalvagePart> restored = SalvageInventory.CopyParts(_repairsAtMissionStart);
            for (int i = 0; i < restored.Count; ++i)
            {
                Repairs.Add(restored[i]);
                RepairCosts.Add(0);
            }

            _open = false;
        }

        public static void CompleteRepairs()
        {
            if (Repairs.Count == 0)
            {
                return;
            }

            for (int i = 0; i < Repairs.Count; ++i)
            {
                SalvagePart part = Repairs[i];
                part.Health = part.MaxHealth > 0 ? part.MaxHealth : part.Health;
                part.FromCar = false;
                SalvageInventory.AddVanPart(part);
            }

            Debug.Log("Skeeter finished " + Repairs.Count + " repairs.");
            Repairs.Clear();
            RepairCosts.Clear();
        }

        public static void OpenFromCar(Car car)
        {
            _carried = PlayerCarState.Capture(car);
            _baseVcf = car != null ? car.Vcf : null;
            BuildSlots(car);
            _repairLeft = RepairBudgetMax;
            _open = true;
            _status = "Click a van part to fit it. Click a car part to put it in the van.";
        }

        public static void OpenFromState(PlayerCarState state, Vcf vcf, Vdf vdf)
        {
            _carried = state;
            _baseVcf = vcf;
            BuildSlotsFromVcf(vcf, vdf, state);
            _open = true;
            _status = "Click a van part to fit it. Click a car part to put it in the van.";
        }

        public static bool FitVanPart(int index)
        {
            IList<SalvagePart> van = SalvageInventory.VanParts;
            if (index < 0 || index >= van.Count)
            {
                return false;
            }

            SalvagePart part = van[index];
            if (part.Kind == SalvageKind.Wheel)
            {
                return FitWheel(index);
            }

            int slotIndex = FindSlotFor(part);
            if (slotIndex < 0)
            {
                _status = "No free mount for " + part.DisplayName + ".";
                return false;
            }

            SalvageInventory.TakeVanPart(index);
            GarageSlot slot = Slots[slotIndex];
            int ammo = AmmoFor(part, slot);
            if (slot.Part != null)
            {
                ReturnSlotToVan(slot);
            }

            slot.Part = part;
            slot.Ammo = ammo;
            _status = "Fitted " + part.DisplayName + ".";
            return true;
        }

        public static bool RemoveSlot(int index)
        {
            if (index < 0 || index >= Slots.Count || Slots[index].Part == null)
            {
                return false;
            }

            ReturnSlotToVan(Slots[index]);
            _status = "Moved " + Slots[index].Label + " to the van.";
            return true;
        }

        public static bool RepairVanPart(int index)
        {
            IList<SalvagePart> van = SalvageInventory.VanParts;
            if (index < 0 || index >= van.Count)
            {
                return false;
            }

            SalvagePart part = van[index];
            int cost = RepairCost(part);
            if (cost <= 0)
            {
                _status = part.DisplayName + " does not need repair.";
                return false;
            }

            if (cost > _repairLeft)
            {
                _status = "Skeeter does not have enough repair time left.";
                return false;
            }

            SalvageInventory.TakeVanPart(index);
            QueueRepair(part, cost);
            _status = "Left " + part.DisplayName + " for repair.";
            return true;
        }

        public static bool RepairSlot(int index)
        {
            if (index < 0 || index >= Slots.Count || Slots[index].Part == null)
            {
                return false;
            }

            GarageSlot slot = Slots[index];
            int cost = RepairCost(slot.Part);
            if (slot.WheelPair)
            {
                cost += RepairCost(WheelPart(slot.Part.Key, slot.HealthB));
            }

            if (cost <= 0)
            {
                _status = slot.Part.DisplayName + " does not need repair.";
                return false;
            }

            if (cost > _repairLeft)
            {
                _status = "Skeeter does not have enough repair time left.";
                return false;
            }

            SalvagePart first = slot.Part;
            int healthB = slot.HealthB;
            bool pair = slot.WheelPair;
            slot.Part = null;
            slot.HealthB = 0;
            slot.Ammo = 0;
            QueueRepair(first, pair ? RepairCost(first) : cost);
            if (pair)
            {
                QueueRepair(WheelPart(first.Key, healthB), RepairCost(WheelPart(first.Key, healthB)));
            }

            _status = "Left " + first.DisplayName + " for repair.";
            return true;
        }

        public static bool CancelRepair(int index)
        {
            if (index < 0 || index >= Repairs.Count)
            {
                return false;
            }

            SalvagePart part = Repairs[index];
            int cost = index < RepairCosts.Count ? RepairCosts[index] : 0;
            Repairs.RemoveAt(index);
            if (index < RepairCosts.Count)
            {
                RepairCosts.RemoveAt(index);
            }

            _repairLeft = Mathf.Min(RepairBudgetMax, _repairLeft + cost);
            SalvageInventory.AddVanPart(part);
            _status = "Took " + part.DisplayName + " back from repair.";
            return true;
        }

        public static bool CanFinish(out string reason)
        {
            for (int i = 0; i < Slots.Count; ++i)
            {
                if (Slots[i].Required && Slots[i].Part == null)
                {
                    reason = "Fit " + Slots[i].Label + " before leaving the garage.";
                    return false;
                }
            }

            reason = null;
            return true;
        }

        public static bool Commit()
        {
            string reason;
            if (!CanFinish(out reason))
            {
                _status = reason;
                return false;
            }

            byte[] bytes = WriteVcf();
            string folder = Application.persistentDataPath + "/Open76";
            global::System.IO.Directory.CreateDirectory(folder);
            global::System.IO.File.WriteAllBytes(folder + "/open76car.vcf", bytes);
            PlayerCarState.SetPending(BuildPendingState());
            _open = false;
            Debug.Log("Garage loadout written for the next mission.");
            return true;
        }

        public static BookmarkData CaptureBookmark(string missionFile, string resumeMission)
        {
            BookmarkData data = new BookmarkData();
            data.missionFile = missionFile;
            data.resumeMission = resumeMission;
            data.repairLeft = _repairLeft;
            data.van = ToRecords(SalvageInventory.VanParts);
            data.repairs = ToRecords(Repairs);
            data.repairCosts = RepairCosts.ToArray();
            data.slots = new GarageSlotRecord[Slots.Count];
            for (int i = 0; i < Slots.Count; ++i)
            {
                data.slots[i] = ToRecord(Slots[i]);
            }

            PlayerCarState state = _open ? BuildPendingState() : (_carried ?? PlayerCarState.Capture(PlayerCarState.FindPlayerCar()));
            if (state == null)
            {
                state = PlayerCarState.CopyPending() ?? PlayerCarState.CopyMissionStart();
            }

            data.car = CarRecord.FromState(state);
            if (_baseVcf != null)
            {
                data.vcf = VcfRecord.FromVcf(_baseVcf);
            }

            return data;
        }

        public static void RestoreBookmark(BookmarkData data)
        {
            if (data == null)
            {
                return;
            }

            Clear();
            SalvageInventory.Clear();
            SalvageInventory.ReplaceVan(FromRecords(data.van));
            List<SalvagePart> repairs = FromRecords(data.repairs);
            for (int i = 0; i < repairs.Count; ++i)
            {
                Repairs.Add(repairs[i]);
                int cost = data.repairCosts != null && i < data.repairCosts.Length ? data.repairCosts[i] : 0;
                RepairCosts.Add(cost);
            }

            _repairLeft = data.repairLeft > 0 ? data.repairLeft : RepairBudgetMax;
            _carried = data.car != null ? data.car.ToState() : null;
            _baseVcf = data.vcf != null ? data.vcf.ToVcf() : null;
            if (_carried != null)
            {
                PlayerCarState.SetPending(_carried);
            }

            if (data.slots != null && data.slots.Length > 0)
            {
                Slots.Clear();
                for (int i = 0; i < data.slots.Length; ++i)
                {
                    Slots.Add(FromRecord(data.slots[i]));
                }
            }
            else if (_baseVcf != null)
            {
                Vdf vdf = null;
                try
                {
                    vdf = VdfParser.ParseVdf(_baseVcf.VdfFilename);
                }
                catch (Exception)
                {
                    vdf = null;
                }

                BuildSlotsFromVcf(_baseVcf, vdf, _carried);
            }

            _open = true;
        }

        public static int RepairCost(SalvagePart part)
        {
            if (part == null || part.Kind == SalvageKind.Special || part.MaxHealth <= 0 || part.Health >= part.MaxHealth)
            {
                return 0;
            }

            int level;
            if (part.Health * 3 >= part.MaxHealth * 2)
            {
                level = 1;
            }
            else if (part.Health * 3 >= part.MaxHealth)
            {
                level = 2;
            }
            else
            {
                level = 3;
            }

            return KindCost(part.Kind) * level;
        }

        private static void BuildSlots(Car car)
        {
            Slots.Clear();
            if (car == null || car.Vcf == null)
            {
                return;
            }

            Vcf vcf = car.Vcf;
            AddCoreSlots(vcf, car);
            AddWheelSlot("Front wheels", vcf.WdfFrontFilename, car.GetPartHealth(SystemType.TireFL), car.GetPartHealth(SystemType.TireFR), true);
            if (HasFile(vcf.WdfMidFilename))
            {
                AddWheelSlot("Middle wheels", vcf.WdfMidFilename, car.GetPartHealth(SystemType.TireFL), car.GetPartHealth(SystemType.TireFR), true);
            }

            AddWheelSlot("Rear wheels", vcf.WdfBackFilename, car.GetPartHealth(SystemType.TireBL), car.GetPartHealth(SystemType.TireBR), true);
            AddWeaponSlots(car.Vdf, vcf, car);
            AddSpecialSlots(vcf, car);
        }

        private static void BuildSlotsFromVcf(Vcf vcf, Vdf vdf, PlayerCarState state)
        {
            Slots.Clear();
            if (vcf == null)
            {
                return;
            }

            int engine = PartHealth(state, SystemType.Engine, 250);
            int brakes = PartHealth(state, SystemType.Brakes, 250);
            int suspension = PartHealth(state, SystemType.Suspension, 250);
            AddPartSlot("Engine", SalvageKind.Engine, "eng" + (vcf.EngineType + 1).ToString("00"), engine, true);
            AddPartSlot("Suspension", SalvageKind.Suspension, "sus" + (vcf.SuspensionType + 1).ToString("00"), suspension, true);
            AddPartSlot("Brakes", SalvageKind.Brakes, "bra" + (vcf.BrakesType + 1).ToString("00"), brakes, true);
            AddWheelSlot("Front wheels", vcf.WdfFrontFilename, PartHealth(state, SystemType.TireFL, 100), PartHealth(state, SystemType.TireFR, 100), true);
            if (HasFile(vcf.WdfMidFilename))
            {
                AddWheelSlot("Middle wheels", vcf.WdfMidFilename, PartHealth(state, SystemType.TireFL, 100), PartHealth(state, SystemType.TireFR, 100), true);
            }

            AddWheelSlot("Rear wheels", vcf.WdfBackFilename, PartHealth(state, SystemType.TireBL, 100), PartHealth(state, SystemType.TireBR, 100), true);
            AddWeaponSlots(vdf, vcf, null);
            AddSpecialSlots(vcf, null);
            ApplySavedWeaponState(state);
        }

        private static void AddCoreSlots(Vcf vcf, Car car)
        {
            AddPartSlot("Engine", SalvageKind.Engine, "eng" + (vcf.EngineType + 1).ToString("00"), car.GetPartHealth(SystemType.Engine), true);
            AddPartSlot("Suspension", SalvageKind.Suspension, "sus" + (vcf.SuspensionType + 1).ToString("00"), car.GetPartHealth(SystemType.Suspension), true);
            AddPartSlot("Brakes", SalvageKind.Brakes, "bra" + (vcf.BrakesType + 1).ToString("00"), car.GetPartHealth(SystemType.Brakes), true);
        }

        private static void AddPartSlot(string label, SalvageKind kind, string key, int health, bool required)
        {
            GarageSlot slot = new GarageSlot();
            slot.Label = label;
            slot.Kind = kind;
            slot.Required = required;
            slot.Part = SalvageInventory.CreatePart(key, health);
            slot.Part.FromCar = true;
            Slots.Add(slot);
        }

        private static void AddWheelSlot(string label, string filename, int healthA, int healthB, bool required)
        {
            GarageSlot slot = new GarageSlot();
            slot.Label = label;
            slot.Kind = SalvageKind.Wheel;
            slot.Required = required;
            slot.WheelPair = true;
            if (HasFile(filename))
            {
                slot.Part = SalvageInventory.CreatePart(filename, healthA);
                slot.Part.FromCar = true;
                slot.HealthB = healthB;
            }

            Slots.Add(slot);
        }

        private static void AddWeaponSlots(Vdf vdf, Vcf vcf, Car car)
        {
            int mounts = vdf != null && vdf.HLocs != null ? vdf.HLocs.Count : 0;
            for (int i = 0; i < mounts; ++i)
            {
                GarageSlot slot = new GarageSlot();
                slot.Label = "Mount " + (i + 1);
                slot.Kind = SalvageKind.Weapon;
                slot.MountPoint = i;
                slot.MeshType = vdf.HLocs[i].MeshType;
                Slots.Add(slot);
            }

            if (vcf.Weapons == null)
            {
                return;
            }

            bool[] used = car != null && car.WeaponsController != null ? new bool[car.WeaponsController.WeaponCount] : null;
            for (int i = 0; i < vcf.Weapons.Count; ++i)
            {
                VcfWeapon weapon = vcf.Weapons[i];
                if (weapon.MountPoint < 0 || weapon.MountPoint >= mounts || string.IsNullOrEmpty(weapon.GdfFilename))
                {
                    continue;
                }

                GarageSlot slot = FindWeaponSlot(weapon.MountPoint);
                if (slot == null)
                {
                    continue;
                }

                int health = weapon.Gdf != null ? weapon.Gdf.Health : 100;
                int ammo = weapon.Gdf != null ? weapon.Gdf.AmmoCount : 0;
                if (car != null && car.WeaponsController != null && weapon.Gdf != null)
                {
                    for (int w = 0; w < car.WeaponsController.WeaponCount; ++w)
                    {
                        if (used[w])
                        {
                            continue;
                        }

                        if (string.Equals(car.WeaponsController.GetWeaponFile(w), weapon.Gdf.Name, StringComparison.OrdinalIgnoreCase))
                        {
                            used[w] = true;
                            health = car.WeaponsController.GetHealth(w);
                            ammo = car.WeaponsController.GetAmmo(w);
                            break;
                        }
                    }
                }

                slot.Part = SalvageInventory.CreatePart(weapon.GdfFilename, health);
                slot.Part.FromCar = true;
                slot.Ammo = ammo;
            }
        }

        private static void AddSpecialSlots(Vcf vcf, Car car)
        {
            for (int i = 0; i < 3; ++i)
            {
                GarageSlot slot = new GarageSlot();
                slot.Label = "Special " + (i + 1);
                slot.Kind = SalvageKind.Special;
                slot.MountPoint = i;
                if (vcf.Specials != null && i < vcf.Specials.Count && vcf.Specials[i] != SpecialType.None)
                {
                    int health = car != null && car.SpecialsController != null ? car.SpecialsController.GetHealth(i) : 100;
                    int ammo = car != null && car.SpecialsController != null ? car.SpecialsController.GetAmmo(i) : 1;
                    slot.Part = SalvageInventory.CreatePart("spc" + ((int)vcf.Specials[i]).ToString("00"), health);
                    slot.Part.FromCar = true;
                    slot.Ammo = ammo;
                }

                Slots.Add(slot);
            }
        }

        private static void ApplySavedWeaponState(PlayerCarState state)
        {
            if (state == null || state.WeaponFiles == null)
            {
                return;
            }

            bool[] used = new bool[Slots.Count];
            for (int i = 0; i < state.WeaponFiles.Length; ++i)
            {
                for (int s = 0; s < Slots.Count; ++s)
                {
                    GarageSlot slot = Slots[s];
                    if (used[s] || slot.Kind != SalvageKind.Weapon || slot.Part == null)
                    {
                        continue;
                    }

                    string weaponName = WeaponName(slot.Part.Key);
                    if (string.Equals(state.WeaponFiles[i], weaponName, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(state.WeaponFiles[i], slot.Part.Key, StringComparison.OrdinalIgnoreCase))
                    {
                        used[s] = true;
                        if (state.WeaponHealth != null && i < state.WeaponHealth.Length)
                        {
                            slot.Part.Health = state.WeaponHealth[i];
                        }

                        if (state.WeaponAmmo != null && i < state.WeaponAmmo.Length)
                        {
                            slot.Ammo = state.WeaponAmmo[i];
                        }

                        break;
                    }
                }
            }
        }

        private static bool FitWheel(int vanIndex)
        {
            IList<SalvagePart> van = SalvageInventory.VanParts;
            SalvagePart part = van[vanIndex];
            int match = -1;
            for (int i = 0; i < van.Count; ++i)
            {
                if (i != vanIndex && string.Equals(van[i].Key, part.Key, StringComparison.OrdinalIgnoreCase))
                {
                    match = i;
                    break;
                }
            }

            if (match < 0)
            {
                _status = "Need two " + part.DisplayName + " wheels to fit an axle.";
                return false;
            }

            int slotIndex = FindWheelSlot();
            if (slotIndex < 0)
            {
                _status = "No wheel axle is free.";
                return false;
            }

            int first = Math.Max(vanIndex, match);
            int second = Math.Min(vanIndex, match);
            SalvagePart wheelA = SalvageInventory.TakeVanPart(first);
            SalvagePart wheelB = SalvageInventory.TakeVanPart(second);
            GarageSlot slot = Slots[slotIndex];
            if (slot.Part != null)
            {
                ReturnSlotToVan(slot);
            }

            slot.Part = wheelA;
            slot.HealthB = wheelB.Health;
            _status = "Fitted " + wheelA.DisplayName + ".";
            return true;
        }

        private static int FindSlotFor(SalvagePart part)
        {
            if (part.Kind == SalvageKind.Weapon)
            {
                int empty = -1;
                int occupied = -1;
                for (int i = 0; i < Slots.Count; ++i)
                {
                    GarageSlot slot = Slots[i];
                    if (slot.Kind != SalvageKind.Weapon || !WeaponFits(part.Key, slot.MeshType))
                    {
                        continue;
                    }

                    if (slot.Part == null && empty < 0)
                    {
                        empty = i;
                    }
                    else if (slot.Part != null && occupied < 0)
                    {
                        occupied = i;
                    }
                }

                return empty >= 0 ? empty : occupied;
            }

            if (part.Kind == SalvageKind.Special)
            {
                int empty = -1;
                int occupied = -1;
                for (int i = 0; i < Slots.Count; ++i)
                {
                    if (Slots[i].Kind != SalvageKind.Special)
                    {
                        continue;
                    }

                    if (Slots[i].Part == null && empty < 0)
                    {
                        empty = i;
                    }
                    else if (Slots[i].Part != null && occupied < 0)
                    {
                        occupied = i;
                    }
                }

                return empty >= 0 ? empty : occupied;
            }

            for (int i = 0; i < Slots.Count; ++i)
            {
                if (Slots[i].Kind == part.Kind && !Slots[i].WheelPair)
                {
                    return i;
                }
            }

            return -1;
        }

        private static int FindWheelSlot()
        {
            int occupied = -1;
            for (int i = 0; i < Slots.Count; ++i)
            {
                if (!Slots[i].WheelPair)
                {
                    continue;
                }

                if (Slots[i].Part == null)
                {
                    return i;
                }

                if (occupied < 0)
                {
                    occupied = i;
                }
            }

            return occupied;
        }

        private static void ReturnSlotToVan(GarageSlot slot)
        {
            if (slot.Part == null)
            {
                return;
            }

            slot.Part.FromCar = false;
            SalvageInventory.AddVanPart(slot.Part);
            if (slot.WheelPair)
            {
                SalvageInventory.AddVanPart(WheelPart(slot.Part.Key, slot.HealthB));
            }

            slot.Part = null;
            slot.HealthB = 0;
            slot.Ammo = 0;
        }

        private static void QueueRepair(SalvagePart part, int cost)
        {
            part.FromCar = false;
            Repairs.Add(part);
            RepairCosts.Add(cost);
            _repairLeft -= cost;
        }

        private static int AmmoFor(SalvagePart part, GarageSlot slot)
        {
            if (part.Kind == SalvageKind.Special)
            {
                return slot.Ammo > 0 ? slot.Ammo : 1;
            }

            if (part.Kind != SalvageKind.Weapon)
            {
                return 0;
            }

            if (slot.Part != null && string.Equals(slot.Part.Key, part.Key, StringComparison.OrdinalIgnoreCase))
            {
                return slot.Ammo;
            }

            try
            {
                Gdf gdf = GdfParser.ParseGdf(part.Key);
                return gdf != null ? gdf.AmmoCount : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        private static bool WeaponFits(string key, HardpointMeshType mesh)
        {
            try
            {
                Gdf gdf = GdfParser.ParseGdf(key);
                if (gdf == null)
                {
                    return false;
                }

                bool top = HasParts(gdf.TopParts);
                bool side = HasParts(gdf.SideParts);
                bool inside = HasParts(gdf.InsideParts);
                bool turret = HasParts(gdf.TurretParts);
                bool gun = top || side || inside || turret;
                if (mesh == HardpointMeshType.Dropper)
                {
                    return !gun;
                }

                return gun && mesh != HardpointMeshType.None;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool HasParts(SdfPart[] parts)
        {
            if (parts == null)
            {
                return false;
            }

            for (int i = 0; i < parts.Length; ++i)
            {
                if (parts[i] != null)
                {
                    return true;
                }
            }

            return false;
        }

        private static PlayerCarState BuildPendingState()
        {
            PlayerCarState state = new PlayerCarState();
            state.VcfFilename = CarFilename;
            int systemCount = (int)SystemType.TotalSystems;
            state.HitPoints = new int[systemCount];
            state.StartHitPoints = new int[systemCount];
            if (_carried != null && _carried.HitPoints != null)
            {
                int count = Mathf.Min(systemCount, _carried.HitPoints.Length);
                for (int i = 0; i < count; ++i)
                {
                    state.HitPoints[i] = _carried.HitPoints[i];
                }
            }

            if (_carried != null && _carried.StartHitPoints != null)
            {
                int count = Mathf.Min(systemCount, _carried.StartHitPoints.Length);
                for (int i = 0; i < count; ++i)
                {
                    state.StartHitPoints[i] = _carried.StartHitPoints[i];
                }
            }

            GarageSlot engine = FindKind(SalvageKind.Engine);
            GarageSlot suspension = FindKind(SalvageKind.Suspension);
            GarageSlot brakes = FindKind(SalvageKind.Brakes);
            if (engine != null && engine.Part != null)
            {
                state.HitPoints[(int)SystemType.Engine] = engine.Part.Health;
            }

            if (suspension != null && suspension.Part != null)
            {
                state.HitPoints[(int)SystemType.Suspension] = suspension.Part.Health;
            }

            if (brakes != null && brakes.Part != null)
            {
                state.HitPoints[(int)SystemType.Brakes] = brakes.Part.Health;
            }

            GarageSlot front = FindWheel("Front wheels");
            GarageSlot rear = FindWheel("Rear wheels");
            if (front != null && front.Part != null)
            {
                state.HitPoints[(int)SystemType.TireFL] = front.Part.Health;
                state.HitPoints[(int)SystemType.TireFR] = front.HealthB;
            }

            if (rear != null && rear.Part != null)
            {
                state.HitPoints[(int)SystemType.TireBL] = rear.Part.Health;
                state.HitPoints[(int)SystemType.TireBR] = rear.HealthB;
            }

            List<int> ammo = new List<int>();
            List<int> health = new List<int>();
            List<string> files = new List<string>();
            for (int i = 0; i < Slots.Count; ++i)
            {
                GarageSlot slot = Slots[i];
                if (slot.Kind != SalvageKind.Weapon || slot.Part == null)
                {
                    continue;
                }

                ammo.Add(slot.Ammo);
                health.Add(slot.Part.Health);
                files.Add(WeaponName(slot.Part.Key));
            }

            state.WeaponAmmo = ammo.ToArray();
            state.WeaponHealth = health.ToArray();
            state.WeaponFiles = files.ToArray();

            List<int> specialAmmo = new List<int>();
            List<int> specialHealth = new List<int>();
            for (int i = 0; i < Slots.Count; ++i)
            {
                GarageSlot slot = Slots[i];
                if (slot.Kind != SalvageKind.Special)
                {
                    continue;
                }

                specialAmmo.Add(slot.Part != null ? slot.Ammo : 0);
                specialHealth.Add(slot.Part != null ? slot.Part.Health : 0);
            }

            state.SpecialAmmo = specialAmmo.ToArray();
            state.SpecialHealth = specialHealth.ToArray();
            return state;
        }

        private static byte[] WriteVcf()
        {
            Vcf vcf = _baseVcf ?? new Vcf();
            List<byte> data = new List<byte>();
            WriteChunk(data, "BWD2", new byte[0]);
            WriteChunk(data, "REV", BitConverter.GetBytes(3));

            List<byte> vcfc = new List<byte>();
            WriteFixed(vcfc, string.IsNullOrEmpty(vcf.VariantName) ? "Open76" : vcf.VariantName, 16);
            WriteFixed(vcfc, string.IsNullOrEmpty(vcf.VdfFilename) ? "vppirnha.vdf" : vcf.VdfFilename, 13);
            WriteFixed(vcfc, string.IsNullOrEmpty(vcf.VtfFilename) ? "piranha1.vtf" : vcf.VtfFilename, 13);
            WriteUInt(vcfc, PartNumber(FindKind(SalvageKind.Engine), vcf.EngineType));
            WriteUInt(vcfc, PartNumber(FindKind(SalvageKind.Suspension), vcf.SuspensionType));
            WriteUInt(vcfc, PartNumber(FindKind(SalvageKind.Brakes), vcf.BrakesType));
            WriteFixed(vcfc, WheelFile("Front wheels", vcf.WdfFrontFilename), 13);
            WriteFixed(vcfc, HasFile(vcf.WdfMidFilename) ? WheelFile("Middle wheels", vcf.WdfMidFilename) : "null", 13);
            WriteFixed(vcfc, WheelFile("Rear wheels", vcf.WdfBackFilename), 13);
            WriteUInt(vcfc, vcf.ArmorFront);
            WriteUInt(vcfc, vcf.ArmorLeft);
            WriteUInt(vcfc, vcf.ArmorRight);
            WriteUInt(vcfc, vcf.ArmorRear);
            WriteUInt(vcfc, vcf.ChassisFront);
            WriteUInt(vcfc, vcf.ChassisLeft);
            WriteUInt(vcfc, vcf.ChassisRight);
            WriteUInt(vcfc, vcf.ChassisRear);
            WriteUInt(vcfc, vcf.ArmorOrChassisLeftToAdd);
            WriteChunk(data, "VCFC", vcfc.ToArray());

            for (int i = 0; i < 3; ++i)
            {
                GarageSlot special = FindSpecial(i);
                int id = 0;
                if (special != null && special.Part != null)
                {
                    id = SpecialId(special.Part.Key);
                }

                WriteChunk(data, "SPEC", BitConverter.GetBytes(id));
            }

            for (int i = 0; i < Slots.Count; ++i)
            {
                GarageSlot slot = Slots[i];
                if (slot.Kind != SalvageKind.Weapon || slot.Part == null)
                {
                    continue;
                }

                List<byte> wepn = new List<byte>();
                wepn.AddRange(BitConverter.GetBytes(slot.MountPoint));
                WriteFixed(wepn, slot.Part.Key, 13);
                WriteChunk(data, "WEPN", wepn.ToArray());
            }

            WriteChunk(data, "EXIT", new byte[0]);
            return data.ToArray();
        }

        private static void WriteChunk(List<byte> data, string tag, byte[] payload)
        {
            byte[] name = Encoding.ASCII.GetBytes(tag);
            for (int i = 0; i < 4; ++i)
            {
                data.Add(i < name.Length ? name[i] : (byte)0);
            }

            data.AddRange(BitConverter.GetBytes(payload.Length + 8));
            data.AddRange(payload);
        }

        private static void WriteFixed(List<byte> data, string value, int length)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(value ?? "");
            for (int i = 0; i < length; ++i)
            {
                data.Add(i < bytes.Length ? bytes[i] : (byte)0);
            }
        }

        private static void WriteUInt(List<byte> data, uint value)
        {
            data.AddRange(BitConverter.GetBytes(value));
        }

        private static uint PartNumber(GarageSlot slot, uint fallback)
        {
            if (slot == null || slot.Part == null || slot.Part.Key == null || slot.Part.Key.Length < 5)
            {
                return fallback;
            }

            int number;
            if (int.TryParse(slot.Part.Key.Substring(3), out number) && number > 0)
            {
                return (uint)(number - 1);
            }

            return fallback;
        }

        private static string WheelFile(string label, string fallback)
        {
            GarageSlot slot = FindWheel(label);
            if (slot != null && slot.Part != null && !string.IsNullOrEmpty(slot.Part.Key))
            {
                return slot.Part.Key;
            }

            return string.IsNullOrEmpty(fallback) ? "null" : fallback;
        }

        private static GarageSlot FindKind(SalvageKind kind)
        {
            for (int i = 0; i < Slots.Count; ++i)
            {
                if (Slots[i].Kind == kind && !Slots[i].WheelPair)
                {
                    return Slots[i];
                }
            }

            return null;
        }

        private static GarageSlot FindWheel(string label)
        {
            for (int i = 0; i < Slots.Count; ++i)
            {
                if (Slots[i].WheelPair && Slots[i].Label == label)
                {
                    return Slots[i];
                }
            }

            return null;
        }

        private static GarageSlot FindWeaponSlot(int mount)
        {
            for (int i = 0; i < Slots.Count; ++i)
            {
                if (Slots[i].Kind == SalvageKind.Weapon && Slots[i].MountPoint == mount)
                {
                    return Slots[i];
                }
            }

            return null;
        }

        private static GarageSlot FindSpecial(int index)
        {
            for (int i = 0; i < Slots.Count; ++i)
            {
                if (Slots[i].Kind == SalvageKind.Special && Slots[i].MountPoint == index)
                {
                    return Slots[i];
                }
            }

            return null;
        }

        private static int SpecialId(string key)
        {
            int id;
            if (!string.IsNullOrEmpty(key) && key.Length >= 5 && int.TryParse(key.Substring(3), out id))
            {
                return id;
            }

            return 0;
        }

        private static string WeaponName(string key)
        {
            try
            {
                Gdf gdf = GdfParser.ParseGdf(key);
                if (gdf != null && !string.IsNullOrEmpty(gdf.Name))
                {
                    return gdf.Name;
                }
            }
            catch (Exception)
            {
            }

            return key;
        }

        private static SalvagePart WheelPart(string key, int health)
        {
            return SalvageInventory.CreatePart(key, health);
        }

        private static int KindCost(SalvageKind kind)
        {
            switch (kind)
            {
                case SalvageKind.Engine:
                    return 4;
                case SalvageKind.Suspension:
                    return 3;
                case SalvageKind.Weapon:
                    return 3;
                case SalvageKind.Brakes:
                    return 2;
                case SalvageKind.Special:
                    return 2;
                default:
                    return 1;
            }
        }

        private static bool HasFile(string filename)
        {
            return !string.IsNullOrEmpty(filename) && !string.Equals(filename, "null", StringComparison.OrdinalIgnoreCase);
        }

        private static int PartHealth(PlayerCarState state, SystemType system, int fallback)
        {
            int index = (int)system;
            if (state != null && state.HitPoints != null && index < state.HitPoints.Length)
            {
                return state.HitPoints[index];
            }

            return fallback;
        }

        private static PartRecord[] ToRecords(IList<SalvagePart> parts)
        {
            if (parts == null)
            {
                return new PartRecord[0];
            }

            PartRecord[] records = new PartRecord[parts.Count];
            for (int i = 0; i < parts.Count; ++i)
            {
                records[i] = PartRecord.FromPart(parts[i]);
            }

            return records;
        }

        private static List<SalvagePart> FromRecords(PartRecord[] records)
        {
            List<SalvagePart> parts = new List<SalvagePart>();
            if (records == null)
            {
                return parts;
            }

            for (int i = 0; i < records.Length; ++i)
            {
                if (records[i] != null)
                {
                    parts.Add(records[i].ToPart());
                }
            }

            return parts;
        }

        private static GarageSlotRecord ToRecord(GarageSlot slot)
        {
            GarageSlotRecord record = new GarageSlotRecord();
            record.label = slot.Label;
            record.kind = (int)slot.Kind;
            record.mountPoint = slot.MountPoint;
            record.meshType = (int)slot.MeshType;
            record.required = slot.Required;
            record.wheelPair = slot.WheelPair;
            record.healthB = slot.HealthB;
            record.ammo = slot.Ammo;
            record.part = slot.Part != null ? PartRecord.FromPart(slot.Part) : null;
            return record;
        }

        private static GarageSlot FromRecord(GarageSlotRecord record)
        {
            GarageSlot slot = new GarageSlot();
            slot.Label = record.label;
            slot.Kind = (SalvageKind)record.kind;
            slot.MountPoint = record.mountPoint;
            slot.MeshType = (HardpointMeshType)record.meshType;
            slot.Required = record.required;
            slot.WheelPair = record.wheelPair;
            slot.HealthB = record.healthB;
            slot.Ammo = record.ammo;
            slot.Part = record.part != null ? record.part.ToPart() : null;
            return slot;
        }
    }

    [Serializable]
    public class PartRecord
    {
        public string key;
        public string displayName;
        public int kind;
        public int health;
        public int maxHealth;

        public static PartRecord FromPart(SalvagePart part)
        {
            PartRecord record = new PartRecord();
            record.key = part.Key;
            record.displayName = part.DisplayName;
            record.kind = (int)part.Kind;
            record.health = part.Health;
            record.maxHealth = part.MaxHealth;
            return record;
        }

        public SalvagePart ToPart()
        {
            SalvagePart part = SalvageInventory.CreatePart(key, health);
            if (!string.IsNullOrEmpty(displayName))
            {
                part.DisplayName = displayName;
            }

            if (maxHealth > 0)
            {
                part.MaxHealth = maxHealth;
            }

            return part;
        }
    }

    [Serializable]
    public class GarageSlotRecord
    {
        public string label;
        public int kind;
        public int mountPoint;
        public int meshType;
        public bool required;
        public bool wheelPair;
        public int healthB;
        public int ammo;
        public PartRecord part;
    }

    [Serializable]
    public class CarRecord
    {
        public string vcfFilename;
        public int[] hitPoints;
        public int[] startHitPoints;
        public int[] weaponAmmo;
        public int[] weaponHealth;
        public string[] weaponFiles;
        public int[] specialAmmo;
        public int[] specialHealth;

        public static CarRecord FromState(PlayerCarState state)
        {
            if (state == null)
            {
                return null;
            }

            CarRecord record = new CarRecord();
            record.vcfFilename = state.VcfFilename;
            record.hitPoints = state.HitPoints;
            record.startHitPoints = state.StartHitPoints;
            record.weaponAmmo = state.WeaponAmmo;
            record.weaponHealth = state.WeaponHealth;
            record.weaponFiles = state.WeaponFiles;
            record.specialAmmo = state.SpecialAmmo;
            record.specialHealth = state.SpecialHealth;
            return record;
        }

        public PlayerCarState ToState()
        {
            PlayerCarState state = new PlayerCarState();
            state.VcfFilename = vcfFilename;
            state.HitPoints = hitPoints;
            state.StartHitPoints = startHitPoints;
            state.WeaponAmmo = weaponAmmo;
            state.WeaponHealth = weaponHealth;
            state.WeaponFiles = weaponFiles;
            state.SpecialAmmo = specialAmmo;
            state.SpecialHealth = specialHealth;
            return state;
        }
    }

    [Serializable]
    public class VcfRecord
    {
        public string variantName;
        public string vdfFilename;
        public string vtfFilename;
        public uint engineType;
        public uint suspensionType;
        public uint brakesType;
        public string wdfFrontFilename;
        public string wdfMidFilename;
        public string wdfBackFilename;
        public uint armorFront;
        public uint armorLeft;
        public uint armorRight;
        public uint armorRear;
        public uint chassisFront;
        public uint chassisLeft;
        public uint chassisRight;
        public uint chassisRear;
        public uint armorOrChassisLeftToAdd;

        public static VcfRecord FromVcf(Vcf vcf)
        {
            VcfRecord record = new VcfRecord();
            record.variantName = vcf.VariantName;
            record.vdfFilename = vcf.VdfFilename;
            record.vtfFilename = vcf.VtfFilename;
            record.engineType = vcf.EngineType;
            record.suspensionType = vcf.SuspensionType;
            record.brakesType = vcf.BrakesType;
            record.wdfFrontFilename = vcf.WdfFrontFilename;
            record.wdfMidFilename = vcf.WdfMidFilename;
            record.wdfBackFilename = vcf.WdfBackFilename;
            record.armorFront = vcf.ArmorFront;
            record.armorLeft = vcf.ArmorLeft;
            record.armorRight = vcf.ArmorRight;
            record.armorRear = vcf.ArmorRear;
            record.chassisFront = vcf.ChassisFront;
            record.chassisLeft = vcf.ChassisLeft;
            record.chassisRight = vcf.ChassisRight;
            record.chassisRear = vcf.ChassisRear;
            record.armorOrChassisLeftToAdd = vcf.ArmorOrChassisLeftToAdd;
            return record;
        }

        public Vcf ToVcf()
        {
            Vcf vcf = new Vcf();
            vcf.VariantName = variantName;
            vcf.VdfFilename = vdfFilename;
            vcf.VtfFilename = vtfFilename;
            vcf.EngineType = engineType;
            vcf.SuspensionType = suspensionType;
            vcf.BrakesType = brakesType;
            vcf.WdfFrontFilename = wdfFrontFilename;
            vcf.WdfMidFilename = wdfMidFilename;
            vcf.WdfBackFilename = wdfBackFilename;
            vcf.ArmorFront = armorFront;
            vcf.ArmorLeft = armorLeft;
            vcf.ArmorRight = armorRight;
            vcf.ArmorRear = armorRear;
            vcf.ChassisFront = chassisFront;
            vcf.ChassisLeft = chassisLeft;
            vcf.ChassisRight = chassisRight;
            vcf.ChassisRear = chassisRear;
            vcf.ArmorOrChassisLeftToAdd = armorOrChassisLeftToAdd;
            vcf.Weapons = new List<VcfWeapon>();
            vcf.Specials = new List<SpecialType>();
            return vcf;
        }
    }

    [Serializable]
    public class BookmarkData
    {
        public string name;
        public string missionFile;
        public string resumeMission;
        public int repairLeft;
        public PartRecord[] van;
        public PartRecord[] repairs;
        public int[] repairCosts;
        public GarageSlotRecord[] slots;
        public CarRecord car;
        public VcfRecord vcf;
    }
}
