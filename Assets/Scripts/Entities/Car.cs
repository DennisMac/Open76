using System;
using Assets.Scripts.Camera;
using Assets.Scripts.CarSystems;
using Assets.Scripts.CarSystems.Ui;
using Assets.Scripts.System;
using Assets.Scripts.System.Fileparsers;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Assets.Scripts.Entities
{
    public enum DamageType
    {
        Projectile,
        Force
    }

    public class Car : WorldEntity
    {
        public static bool FireWeapons;

        private const int VehicleStartHealth = 550; // TODO: Figure out where this is stored?
        private const int CoreStartHealth = 250; // TODO: Figure out where this is stored?
        private const int TireStartHealth = 100; // TODO: Parse.

        private Transform _transform;
        private Rigidbody _rigidBody;

        public WeaponsController WeaponsController;
        public SpecialsController SpecialsController;
        public SystemsPanel SystemsPanel;
        public GearPanel GearPanel;
        public RadarPanel RadarPanel;
        private CompassPanel _compassPanel;
        private CameraController _camera;
        private int _vehicleHealthGroups;
        private int _currentVehicleHealthGroup;
        private int _healthUpdateDepth;
        private bool _survivedDestruction;
        private bool _gliding;
        private bool _glidePhysicsEnabled;
        private bool _glideDetectCollisions;
        private RigidbodyInterpolation _glideInterpolation;
        private Collider[] _glideColliders;
        private bool[] _glideColliderEnabled;
        private AudioSource _engineStartSound;
        private AudioSource _engineLoopSound;
        private bool _engineStarting;
        private float _engineStartTimer;
        private GameObject _gameObject;
        private CacheManager _cacheManager;
        private int[] _vehicleHitPoints;
        private int[] _vehicleStartHitPoints;

        public bool EngineRunning { get; private set; }
        public bool Arrived { get; set; }
        public Vdf Vdf { get; private set; }
        public Vcf Vcf { get; private set; }
        public string VcfFilename { get; set; }
        private bool _salvageCollected;

        public override bool Alive
        {
            get { return GetComponentHealth(SystemType.Vehicle) > 0; }
        }

        public bool Attacked { get; private set; }
        public int TeamId { get; set; }
        public bool IsPlayer { get; set; }
        public int Skill1 { get; set; }
        public int Skill2 { get; set; }
        public int Aggressiveness { get; set; }
        public Car LastAttacker { get; private set; }
        public bool GroovesFault { get; private set; }
        private int _attackedFrame = -10;

        public override int HealthPercent
        {
            get
            {
                if (_vehicleStartHitPoints == null)
                {
                    return Alive ? 100 : 0;
                }

                int startHealth = _vehicleStartHitPoints[(int)SystemType.Vehicle];
                if (startHealth <= 0)
                {
                    return Alive ? 100 : 0;
                }

                return Mathf.Clamp(GetComponentHealth(SystemType.Vehicle) * 100 / startHealth, 0, 100);
            }
        }
        
        public CarAI AI { get; private set; }

        private CarPhysics _carPhysics;

        private int GetComponentHealth(SystemType healthType)
        {
            return _vehicleHitPoints[(int)healthType];
        }

        public int GetPartHealth(SystemType healthType)
        {
            if (_vehicleHitPoints == null)
            {
                return 0;
            }

            return _vehicleHitPoints[(int)healthType];
        }

        private int GetHealthGroup(SystemType system)
        {
            int systemValue = (int)system;
            int healthGroupCount;
            int startHealth;

            if (system == SystemType.Vehicle)
            {
                healthGroupCount = _vehicleHealthGroups;
                startHealth = _vehicleStartHitPoints[systemValue];
            }
            else
            {
                healthGroupCount = 5;
                startHealth = _vehicleStartHitPoints[systemValue];
            }
            
            if (_vehicleHitPoints[systemValue] <= 0)
            {
                return healthGroupCount - 1;
            }

            --healthGroupCount;
            int healthGroup = Mathf.CeilToInt(_vehicleHitPoints[systemValue] / (float)startHealth * healthGroupCount);
            return healthGroupCount - healthGroup;
        }

        private void SetComponentHealth(SystemType system, int value)
        {
            if (!Alive)
            {
                return;
            }

            if (_healthUpdateDepth == 0)
            {
                _survivedDestruction = false;
            }

            _healthUpdateDepth++;
            try
            {
                _vehicleHitPoints[(int)system] = value;

                if (system == SystemType.Vehicle)
                {
                    SetHealthGroup(GetHealthGroup(system));
                    if (value <= 0)
                    {
                        if (DebugTimeControl.PreventDestruction && ShouldSurviveDestruction())
                        {
                            SurviveDestruction();
                            return;
                        }

                        GroovesFault = LastAttacker != null && LastAttacker.IsPlayer;
                        Explode();
                    }
                }
                else
                {
                    int newValue = _vehicleHitPoints[(int)system];
                    if (newValue < 0)
                    {
                        SystemType coreComponent = GetCoreComponent();
                        SetComponentHealth(coreComponent, _vehicleHitPoints[(int)coreComponent] + newValue);
                        if (_survivedDestruction)
                        {
                            return;
                        }

                        _vehicleHitPoints[(int)system] = 0;
                    }
                }

                // Update UI
                if (SystemsPanel != null && system != SystemType.Vehicle)
                {
                    SystemsPanel.SetSystemHealthGroup(system, GetHealthGroup(system), true);
                }
            }
            finally
            {
                _healthUpdateDepth--;
            }
        }

        private bool ShouldSurviveDestruction()
        {
            if (IsPlayer)
            {
                return true;
            }

            if (EntityManager.Instance == null)
            {
                return false;
            }

            foreach (Car car in EntityManager.Instance.Cars)
            {
                if (car != null && car.IsPlayer)
                {
                    return (TeamId & 7) == (car.TeamId & 7);
                }
            }

            return false;
        }

        private void SurviveDestruction()
        {
            _survivedDestruction = true;
            RestoreFullHealth();

            string label = IsPlayer ? "Player car" : gameObject.name;
            DebugTimeControl.ShowDebugMessage(label + " destroyed. Health restored.");
        }

        private void RestoreFullHealth()
        {
            if (_vehicleHitPoints == null || _vehicleStartHitPoints == null)
            {
                return;
            }

            int systemCount = (int)SystemType.TotalSystems;
            for (int i = 0; i < systemCount; ++i)
            {
                _vehicleHitPoints[i] = _vehicleStartHitPoints[i];
            }

            SetHealthGroup(GetHealthGroup(SystemType.Vehicle));

            if (SystemsPanel == null)
            {
                return;
            }

            for (int i = (int)SystemType.Engine; i < systemCount; ++i)
            {
                SystemType system = (SystemType)i;
                SystemsPanel.SetSystemHealthGroup(system, GetHealthGroup(system), true);
            }
        }

        private SystemType GetCoreComponent()
        {
            SystemType system;

            SystemType[] coreSystems =
            {
                SystemType.Vehicle,
                SystemType.Brakes,
                SystemType.Engine,
                SystemType.Suspension
            };

            int iterations = 0;
            const int maxIterations = 20;

            do
            {
                int coreIndex = Random.Range(0, coreSystems.Length);
                system = coreSystems[coreIndex];
                ++iterations;
            } while (GetComponentHealth(system) == 0 && iterations < maxIterations);

            if (iterations == maxIterations)
            {
                return SystemType.Vehicle;
            }

            return system;
        }

        public override void ApplyDamage(DamageType damageType, Vector3 normal, int damageAmount)
        {
            float angle = Quaternion.FromToRotation(Vector3.up, normal).eulerAngles.z;

            // TODO: Figure out how tire damage should be applied here.

            SystemType system;
            switch (damageType)
            {
                case DamageType.Force:
                    if (angle >= 45f && angle < 135f)
                    {
                        system = SystemType.RightChassis;
                    }
                    else if (angle >= 135f && angle < 225f)
                    {
                        system = SystemType.BackChassis;
                    }
                    else if (angle >= 225f && angle < 315f)
                    {
                        system = SystemType.LeftChassis;
                    }
                    else
                    {
                        system = SystemType.FrontChassis;
                    }
                    break;
                case DamageType.Projectile:
                    if (angle >= 45f && angle < 135f)
                    {
                        system = SystemType.RightArmor;
                    }
                    else if (angle >= 135f && angle < 225f)
                    {
                        system = SystemType.BackArmor;
                    }
                    else if (angle >= 225f && angle < 315f)
                    {
                        system = SystemType.LeftArmor;
                    }
                    else
                    {
                        system = SystemType.FrontArmor;
                    }
                    break;
                default:
                    throw new NotSupportedException("Invalid damage type.");
            }

            int currentHealth = GetComponentHealth(system);
            SetComponentHealth(system, currentHealth - damageAmount);
        }

        public void NoteHit(Car attacker)
        {
            Attacked = true;
            _attackedFrame = Time.frameCount;
            if (attacker != null)
            {
                LastAttacker = attacker;
            }
        }

        public bool ConsumeAttacked()
        {
            bool attacked = Attacked && Time.frameCount - _attackedFrame <= 1;
            Attacked = false;
            return attacked;
        }

        public void ToggleEngine()
        {
            if (_engineStartSound == null || _engineStartSound.isPlaying)
            {
                return;
            }

            if (EngineRunning)
            {
                _engineLoopSound.Stop();
                EngineRunning = false;
            }
            else
            {
                _engineStartSound.Play();
                _engineStarting = true;
                _engineStartTimer = 0f;
            }
        }

        private void Awake()
        {
            _transform = transform;
            _gameObject = gameObject;
            _cacheManager = CacheManager.Instance;
            _carPhysics = GetComponent<CarPhysics>();
            AI = new CarAI(this);
            if (CameraManager.Instance.MainCamera != null)
            {
                _camera = CameraManager.Instance.MainCamera.GetComponent<CameraController>();
            }
            _rigidBody = GetComponent<Rigidbody>();
            EngineRunning = true;
            _currentVehicleHealthGroup = 1;
        }

        public void Configure(Vdf vdf, Vcf vcf)
        {
            Vdf = vdf;
            Vcf = vcf;

            _vehicleHealthGroups = Vdf.PartsThirdPerson.Count;

            int systemCount = (int) SystemType.TotalSystems;
            _vehicleHitPoints = new int[systemCount];
            _vehicleStartHitPoints = new int[systemCount];

            _vehicleStartHitPoints[(int)SystemType.Vehicle] = VehicleStartHealth;
            _vehicleStartHitPoints[(int)SystemType.Suspension] = CoreStartHealth;
            _vehicleStartHitPoints[(int)SystemType.Brakes] = CoreStartHealth;
            _vehicleStartHitPoints[(int)SystemType.Engine] = CoreStartHealth;

            _vehicleStartHitPoints[(int)SystemType.FrontArmor] = (int)vcf.ArmorFront;
            _vehicleStartHitPoints[(int)SystemType.RightArmor] = (int)vcf.ArmorRight;
            _vehicleStartHitPoints[(int)SystemType.BackArmor] = (int)vcf.ArmorRear;
            _vehicleStartHitPoints[(int)SystemType.LeftArmor] = (int)vcf.ArmorLeft;

            _vehicleStartHitPoints[(int)SystemType.FrontChassis] = (int)vcf.ChassisFront;
            _vehicleStartHitPoints[(int)SystemType.RightChassis] = (int)vcf.ChassisRight;
            _vehicleStartHitPoints[(int)SystemType.BackChassis] = (int)vcf.ChassisRear;
            _vehicleStartHitPoints[(int)SystemType.LeftChassis] = (int)vcf.ChassisLeft;

            _vehicleStartHitPoints[(int)SystemType.TireFL] = TireStartHealth;
            _vehicleStartHitPoints[(int)SystemType.TireFR] = TireStartHealth;
            _vehicleStartHitPoints[(int)SystemType.TireBL] = TireStartHealth;
            _vehicleStartHitPoints[(int)SystemType.TireBR] = TireStartHealth;

            for (int i = 0; i < systemCount; ++i)
            {
                _vehicleHitPoints[i] = _vehicleStartHitPoints[i];
            }
        }

        private void Start()
        {
            EntityManager.Instance.RegisterCar(this);

            UpdateEngineSounds();

            Transform firstPersonTransform = _transform.Find("Chassis/FirstPerson");
            WeaponsController = new WeaponsController(this, Vcf, firstPersonTransform);
            SpecialsController = new SpecialsController(Vcf, firstPersonTransform);
            PlayerCarState.ApplyPending(this);
        }

        public int[] CopyHitPoints()
        {
            return _vehicleHitPoints == null ? null : (int[])_vehicleHitPoints.Clone();
        }

        public int[] CopyStartHitPoints()
        {
            return _vehicleStartHitPoints == null ? null : (int[])_vehicleStartHitPoints.Clone();
        }

        public void ApplyCarriedState(PlayerCarState state)
        {
            if (state == null || _vehicleHitPoints == null)
            {
                return;
            }

            if (state.HitPoints != null)
            {
                int count = Mathf.Min(state.HitPoints.Length, _vehicleHitPoints.Length);
                for (int i = 0; i < count; ++i)
                {
                    int value = state.HitPoints[i];
                    if (_vehicleStartHitPoints != null && i < _vehicleStartHitPoints.Length)
                    {
                        value = Mathf.Clamp(value, 0, _vehicleStartHitPoints[i]);
                    }

                    _vehicleHitPoints[i] = value;
                }

                SetHealthGroup(GetHealthGroup(SystemType.Vehicle));
                if (SystemsPanel != null)
                {
                    for (int i = (int)SystemType.Engine; i < (int)SystemType.TotalSystems; ++i)
                    {
                        SystemType system = (SystemType)i;
                        SystemsPanel.SetSystemHealthGroup(system, GetHealthGroup(system), true);
                    }
                }
            }

            if (WeaponsController != null && state.WeaponAmmo != null)
            {
                bool[] used = new bool[WeaponsController.WeaponCount];
                int count = Mathf.Min(state.WeaponAmmo.Length, WeaponsController.WeaponCount);
                for (int i = 0; i < count; ++i)
                {
                    int target = i;
                    if (state.WeaponFiles != null && i < state.WeaponFiles.Length && !string.IsNullOrEmpty(state.WeaponFiles[i]))
                    {
                        target = -1;
                        for (int w = 0; w < WeaponsController.WeaponCount; ++w)
                        {
                            if (used[w])
                            {
                                continue;
                            }

                            if (string.Equals(state.WeaponFiles[i], WeaponsController.GetWeaponFile(w), StringComparison.OrdinalIgnoreCase))
                            {
                                target = w;
                                break;
                            }
                        }
                    }

                    if (target < 0 || target >= WeaponsController.WeaponCount || used[target])
                    {
                        continue;
                    }

                    used[target] = true;
                    int health = state.WeaponHealth != null && i < state.WeaponHealth.Length ? state.WeaponHealth[i] : WeaponsController.GetHealth(target);
                    WeaponsController.SetWeaponState(target, state.WeaponAmmo[i], health);
                }
            }

            if (SpecialsController != null && state.SpecialAmmo != null)
            {
                int count = Mathf.Min(state.SpecialAmmo.Length, SpecialsController.SpecialCount);
                for (int i = 0; i < count; ++i)
                {
                    int health = state.SpecialHealth != null && i < state.SpecialHealth.Length ? state.SpecialHealth[i] : SpecialsController.GetHealth(i);
                    SpecialsController.SetSpecialState(i, state.SpecialAmmo[i], health);
                }
            }
        }

        public void InitPanels()
        {
            Transform firstPersonTransform = _transform.Find("Chassis/FirstPerson");
            SystemsPanel = new SystemsPanel(firstPersonTransform);
            GearPanel = new GearPanel(firstPersonTransform);
            _compassPanel = new CompassPanel(firstPersonTransform);
            RadarPanel = new RadarPanel(this, firstPersonTransform);
        }

        private void Update()
        {
            if (!Alive)
            {
                if (_gliding)
                {
                    EndGlide();
                }

                return;
            }

            if (EngineRunning)
            {
                // Simple and temporary engine pitch adjustment code based on rigidbody velocity - should be using wheels.
                const float firstGearTopSpeed = 40f;
                const float gearRatioAdjustment = 1.5f;
                const float minPitch = 0.6f;
                const float maxPitch = 1.2f;

                float velocity = _rigidBody.linearVelocity.magnitude;
                float gearMaxSpeed = firstGearTopSpeed;
                while (velocity / gearMaxSpeed > maxPitch - minPitch)
                {
                    gearMaxSpeed *= gearRatioAdjustment;
                }

                float enginePitch = minPitch + velocity / gearMaxSpeed;
                _engineLoopSound.pitch = enginePitch;
            }

            if (_engineStarting)
            {
                _engineStartTimer += Time.deltaTime;
                if (_engineStartTimer > _engineStartSound.clip.length - 0.5f)
                {
                    _engineLoopSound.Play();
                    EngineRunning = true;
                    _engineStarting = false;
                    _engineStartTimer = 0f;
                }
            }

            if (_camera.FirstPerson)
            {
                if (_compassPanel != null)
                {
                    _compassPanel.UpdateCompassHeading(_transform.eulerAngles.y);
                }
            }
            
            // Always process radar panel, even outside first person view.
            if (RadarPanel != null)
            {
                RadarPanel.Update();
            }

            bool glide = IsPlayer && DebugTimeControl.PlayerAutopilotActive && CameraManager.Instance.IsMainCameraActive;
            if (glide)
            {
                if (!_gliding)
                {
                    BeginGlide();
                }

                UpdateGlide();
            }
            else if (_gliding)
            {
                EndGlide();
            }

            if (!glide && (!IsPlayer || !CameraManager.Instance.IsMainCameraActive))
            {
                AI.Navigate();
            }

            if (!IsPlayer && WeaponsController != null)
            {
                bool firing = AI != null && AI.FighterInEngageRange() && AI.HasLivingAttackTarget() && (FireWeapons || AI.WantsFire);
                if (firing)
                {
                    WeaponsController.Fire(FireWeapons ? 0 : -1);
                }
                else
                {
                    WeaponsController.StopFiring();
                }
            }
        }
        
        private void SetHealthGroup(int healthGroupIndex)
        {
            _currentVehicleHealthGroup = healthGroupIndex;
            Transform parent = transform.Find("Chassis/ThirdPerson");
            for (int i = 0; i < _vehicleHealthGroups; ++i)
            {
                Transform child = parent.Find("Health " + i);
                child.gameObject.SetActive(healthGroupIndex == i);
            }
        }

        private void Explode()
        {
            _rigidBody.AddForce(Vector3.up * _rigidBody.mass * 5f, ForceMode.Impulse);

            CarInput carInputController = GetComponent<CarInput>();
            if (carInputController != null)
            {
                Destroy(carInputController);
            }

            AudioSource explosionSource = _cacheManager.GetAudioSource(_gameObject, "xcar");
            if (explosionSource != null)
            {
                GameAudioSettings.SetSfxVolume(explosionSource, 0.9f);
                explosionSource.Play();
            }

            EngineRunning = false;
            Destroy(_engineLoopSound);
            Destroy(_engineStartSound);

            if (_carPhysics != null)
            {
                _carPhysics.Destroy();
                Destroy(_carPhysics);
                _carPhysics = null;
            }

            AI = null;

            if (!_salvageCollected)
            {
                _salvageCollected = true;
                SalvageInventory.CollectWreck(this);
            }

            if (WeaponsController != null)
            {
                WeaponsController.StopFiring();
            }

            WeaponsController = null;
            SpecialsController = null;
            SystemsPanel = null;
            GearPanel = null;
            _compassPanel = null;
            RadarPanel = null;

            Destroy(transform.Find("FrontLeft").gameObject);
            Destroy(transform.Find("FrontRight").gameObject);
            Destroy(transform.Find("BackLeft").gameObject);
            Destroy(transform.Find("BackRight").gameObject);
        }

        public void Kill()
        {
            SetComponentHealth(SystemType.Vehicle, 0);
        }

        public void Sit()
        {
            _carPhysics.Brake = 1.0f;
            AI.Sit();
        }

        private void OnDrawGizmos()
        {
            if (AI != null)
            {
                AI.DrawGizmos();
            }
        }

        private void OnDestroy()
        {
            EntityManager.Instance.UnregisterCar(this);
        }

        public void SetSpeed(int targetSpeed)
        {
            if (_rigidBody == null || _rigidBody.isKinematic)
            {
                return;
            }

            _rigidBody.linearVelocity = _transform.forward * targetSpeed;
        }

        private void BeginGlide()
        {
            _gliding = true;
            _glidePhysicsEnabled = _carPhysics != null && _carPhysics.enabled;
            _glideDetectCollisions = _rigidBody.detectCollisions;
            _glideInterpolation = _rigidBody.interpolation;

            if (_carPhysics != null)
            {
                _carPhysics.Throttle = 0f;
                _carPhysics.Brake = 0f;
                _carPhysics.Steer = 0f;
                _carPhysics.enabled = false;
            }

            _glideColliders = GetComponentsInChildren<Collider>();
            _glideColliderEnabled = new bool[_glideColliders.Length];
            for (int i = 0; i < _glideColliders.Length; ++i)
            {
                _glideColliderEnabled[i] = _glideColliders[i] != null && _glideColliders[i].enabled;
                if (_glideColliders[i] != null)
                {
                    _glideColliders[i].enabled = false;
                }
            }

            if (!_rigidBody.isKinematic)
            {
                _rigidBody.linearVelocity = Vector3.zero;
                _rigidBody.angularVelocity = Vector3.zero;
            }

            _rigidBody.detectCollisions = false;
            _rigidBody.interpolation = RigidbodyInterpolation.None;
            _rigidBody.isKinematic = true;
        }

        private void UpdateGlide()
        {
            const float hoverHeight = 4f;
            const float followLengths = 4f;

            Vector3 position = _transform.position;
            Vector3 slot = position;
            Vector3 travel = _transform.forward;
            float targetSpeed = 20f;

            Car taurus = CarAI.FindTaurus();
            if (taurus != null && taurus.Alive)
            {
                CarAI.GetFollowSlot(taurus, followLengths, out slot, out travel, out targetSpeed);
            }

            slot.y = GlideGroundHeight(slot.x, slot.z, position.y) + hoverHeight;

            Vector3 flatDelta = slot - position;
            flatDelta.y = 0f;
            float distance = flatDelta.magnitude;
            float speed = Mathf.Max(targetSpeed, 16f);
            if (distance > 8f)
            {
                speed = Mathf.Max(speed, targetSpeed + 24f);
            }

            if (distance > 40f)
            {
                speed = Mathf.Max(speed, distance * 2f);
            }

            Vector3 next = Vector3.MoveTowards(position, slot, speed * Time.deltaTime);
            float hoverY = GlideGroundHeight(next.x, next.z, position.y) + hoverHeight;
            next.y = Mathf.MoveTowards(position.y, hoverY, 30f * Time.deltaTime);

            Vector3 face = distance > 2f ? flatDelta : travel;
            face.y = 0f;
            Quaternion rotation = _transform.rotation;
            if (face.sqrMagnitude > 0.01f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(face.normalized, Vector3.up);
                rotation = Quaternion.Slerp(_transform.rotation, targetRotation, 1f - Mathf.Exp(-8f * Time.deltaTime));
            }

            _rigidBody.position = next;
            _rigidBody.rotation = rotation;
            _transform.SetPositionAndRotation(next, rotation);
        }

        private void EndGlide()
        {
            Vector3 position = _transform.position;
            position.y = GlideGroundHeight(position.x, position.z, position.y) + 0.4f;

            Vector3 face = _transform.forward;
            face.y = 0f;
            Quaternion rotation = face.sqrMagnitude > 0.01f
                ? Quaternion.LookRotation(face.normalized, Vector3.up)
                : _transform.rotation;

            _rigidBody.position = position;
            _rigidBody.rotation = rotation;
            _transform.SetPositionAndRotation(position, rotation);
            Physics.SyncTransforms();

            if (_glideColliders != null)
            {
                for (int i = 0; i < _glideColliders.Length; ++i)
                {
                    if (_glideColliders[i] != null)
                    {
                        _glideColliders[i].enabled = _glideColliderEnabled[i];
                    }
                }
            }

            _rigidBody.isKinematic = false;
            _rigidBody.detectCollisions = _glideDetectCollisions;
            _rigidBody.interpolation = _glideInterpolation;

            Vector3 velocity = rotation * Vector3.forward * 0f;
            Car taurus = CarAI.FindTaurus();
            if (taurus != null && taurus.Alive)
            {
                Rigidbody taurusBody = taurus.GetComponent<Rigidbody>();
                if (taurusBody != null)
                {
                    Vector3 taurusVelocity = taurusBody.linearVelocity;
                    taurusVelocity.y = 0f;
                    velocity = rotation * Vector3.forward * taurusVelocity.magnitude;
                }
            }

            _rigidBody.linearVelocity = velocity;
            _rigidBody.angularVelocity = Vector3.zero;

            if (_carPhysics != null)
            {
                _carPhysics.enabled = _glidePhysicsEnabled;
                _carPhysics.Throttle = 0f;
                _carPhysics.Brake = 0f;
                _carPhysics.Steer = 0f;
            }

            _gliding = false;
            _glideColliders = null;
            _glideColliderEnabled = null;
        }

        private static float GlideGroundHeight(float x, float z, float fallbackY)
        {
            Vector3 origin = new Vector3(x, 1000f, z);
            int terrainMask = LayerMask.GetMask("Terrain");
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 2000f, terrainMask, QueryTriggerInteraction.Ignore))
            {
                return hit.point.y;
            }

            float ground = Utils.GroundHeightAtPoint(x, z);
            return ground != 0f ? ground : fallbackY;
        }

        public void TeleportTo(Vector3 position, Quaternion rotation, int targetSpeed)
        {
            // Interpolated bodies can snap back if only the transform is moved.
            RigidbodyInterpolation interpolation = _rigidBody.interpolation;
            _rigidBody.interpolation = RigidbodyInterpolation.None;
            _rigidBody.position = position;
            _rigidBody.rotation = rotation;
            _transform.SetPositionAndRotation(position, rotation);
            if (!_rigidBody.isKinematic)
            {
                _rigidBody.linearVelocity = rotation * Vector3.forward * targetSpeed;
                _rigidBody.angularVelocity = Vector3.zero;
            }
            _rigidBody.interpolation = interpolation;
            Physics.SyncTransforms();
            Arrived = false;
        }

        public bool AtFollowTarget()
        {
            if (AI != null)
            {
                return AI.AtFollowTarget();
            }

            return false;
        }

        public void SetFollowTarget(Car targetCar, int xOffset, int targetSpeed)
        {
            if (AI != null)
            {
                AI.SetFollowTarget(targetCar, xOffset, targetSpeed);
            }
        }

        public void SetTargetPath(FSMPath path, int targetSpeed)
        {
            if (AI != null)
            {
                AI.SetTargetPath(path, targetSpeed);
            }
        }

        public void SetAttackTarget(WorldEntity target)
        {
            if (AI != null)
            {
                AI.SetAttackTarget(target);
            }
        }

        public bool IsWithinNav(FSMPath path, int distance)
        {
            if (AI != null)
            {
                return AI.IsWithinNav(path, distance);
            }

            return false;
        }

        private void UpdateEngineSounds()
        {
            string engineStartSound;
            string engineLoopSound;

            switch (Vdf.VehicleSize)
            {
                case 1: // Small car
                    engineLoopSound = "eishp";
                    engineStartSound = "esshp";
                    engineStartSound += _currentVehicleHealthGroup;
                    break;
                case 2: // Medium car
                    engineLoopSound = "eihp";
                    engineStartSound = "eshp";
                    engineStartSound += _currentVehicleHealthGroup;
                    break;
                case 3: // Large car
                    engineLoopSound = "einp1";
                    engineStartSound = "esnp";
                    engineStartSound += _currentVehicleHealthGroup;
                    break;
                case 4: // Van
                    engineLoopSound = "eisv";
                    engineStartSound = "essv";
                    break;
                case 5: // Heavy vehicle
                    engineLoopSound = "eimarx";
                    engineStartSound = "esmarx";
                    break;
                case 6: // Tank
                    engineLoopSound = "eitank";
                    engineStartSound = "estank";
                    break;
                default:
                    Debug.LogWarningFormat("Unhandled vehicle size '{0}'. No vehicle sounds loaded.", Vdf.VehicleSize);
                    return;
            }

            engineStartSound += ".gpw";
            engineLoopSound += ".gpw";
            if (_engineStartSound == null || _engineStartSound.clip.name != engineStartSound)
            {
                if (_engineStartSound != null)
                {
                    Destroy(_engineStartSound);
                }

                _engineStartSound = _cacheManager.GetAudioSource(_gameObject, engineStartSound);
                if (_engineStartSound != null)
                {
                    GameAudioSettings.SetSfxVolume(_engineStartSound, 0.6f);
                }
            }

            if (_engineLoopSound == null || _engineLoopSound.clip.name != engineLoopSound)
            {
                if (_engineLoopSound != null)
                {
                    Destroy(_engineLoopSound);
                }

                _engineLoopSound = _cacheManager.GetAudioSource(_gameObject, engineLoopSound);
                if (_engineLoopSound != null)
                {
                    _engineLoopSound.loop = true;
                    GameAudioSettings.SetSfxVolume(_engineLoopSound, 0.6f);

                    if (EngineRunning)
                    {
                        _engineLoopSound.Play();
                    }
                }
            }
        }
    }
}