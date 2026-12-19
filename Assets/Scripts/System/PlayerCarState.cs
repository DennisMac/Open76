using Assets.Scripts.Entities;

namespace Assets.Scripts.System
{
    public class PlayerCarState
    {
        public string VcfFilename;
        public int[] HitPoints;
        public int[] StartHitPoints;
        public int[] WeaponAmmo;
        public int[] WeaponHealth;
        public string[] WeaponFiles;
        public int[] SpecialAmmo;
        public int[] SpecialHealth;

        private static PlayerCarState _pending;
        private static PlayerCarState _missionStart;

        public static bool HasPending
        {
            get { return _pending != null; }
        }

        public static string PendingVcfFilename
        {
            get { return _pending != null ? _pending.VcfFilename : null; }
        }

        public static void Clear()
        {
            _pending = null;
            _missionStart = null;
        }

        public static void SetPending(PlayerCarState state)
        {
            _pending = Clone(state);
        }

        public static PlayerCarState CopyPending()
        {
            return Clone(_pending);
        }

        public static PlayerCarState CopyMissionStart()
        {
            return Clone(_missionStart);
        }

        public static void CaptureMissionStart(Car car)
        {
            _missionStart = Capture(car);
            _pending = null;
        }

        public static void PrepareRetry()
        {
            _pending = Clone(_missionStart);
        }

        public static void CaptureForNextMission(Car car)
        {
            _pending = Capture(car);
        }

        public static PlayerCarState Capture(Car car)
        {
            if (car == null || car.Vcf == null)
            {
                return null;
            }

            PlayerCarState state = new PlayerCarState();
            state.VcfFilename = car.VcfFilename;
            state.HitPoints = car.CopyHitPoints();
            state.StartHitPoints = car.CopyStartHitPoints();

            if (car.WeaponsController != null)
            {
                int weaponCount = car.WeaponsController.WeaponCount;
                state.WeaponAmmo = new int[weaponCount];
                state.WeaponHealth = new int[weaponCount];
                state.WeaponFiles = new string[weaponCount];
                for (int i = 0; i < weaponCount; ++i)
                {
                    state.WeaponAmmo[i] = car.WeaponsController.GetAmmo(i);
                    state.WeaponHealth[i] = car.WeaponsController.GetHealth(i);
                    state.WeaponFiles[i] = car.WeaponsController.GetWeaponFile(i);
                }
            }

            if (car.SpecialsController != null)
            {
                int specialCount = car.SpecialsController.SpecialCount;
                state.SpecialAmmo = new int[specialCount];
                state.SpecialHealth = new int[specialCount];
                for (int i = 0; i < specialCount; ++i)
                {
                    state.SpecialAmmo[i] = car.SpecialsController.GetAmmo(i);
                    state.SpecialHealth[i] = car.SpecialsController.GetHealth(i);
                }
            }

            return state;
        }

        public static void ApplyPending(Car car)
        {
            if (_pending == null || car == null || !car.IsPlayer)
            {
                return;
            }

            car.ApplyCarriedState(_pending);
        }

        public static Car FindPlayerCar()
        {
            foreach (Car car in EntityManager.Instance.Cars)
            {
                if (car != null && car.IsPlayer)
                {
                    return car;
                }
            }

            return null;
        }

        private static PlayerCarState Clone(PlayerCarState source)
        {
            if (source == null)
            {
                return null;
            }

            PlayerCarState copy = new PlayerCarState();
            copy.VcfFilename = source.VcfFilename;
            copy.HitPoints = Copy(source.HitPoints);
            copy.StartHitPoints = Copy(source.StartHitPoints);
            copy.WeaponAmmo = Copy(source.WeaponAmmo);
            copy.WeaponHealth = Copy(source.WeaponHealth);
            copy.SpecialAmmo = Copy(source.SpecialAmmo);
            copy.SpecialHealth = Copy(source.SpecialHealth);
            if (source.WeaponFiles != null)
            {
                copy.WeaponFiles = (string[])source.WeaponFiles.Clone();
            }

            return copy;
        }

        private static int[] Copy(int[] source)
        {
            return source == null ? null : (int[])source.Clone();
        }
    }
}
