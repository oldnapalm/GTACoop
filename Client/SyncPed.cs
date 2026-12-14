using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;
using LemonUI.Elements;

namespace GTACoOp
{
    public enum TrafficMode
    {
        None,
        Parked,
        All,
    }

    public class SyncPed
    {
        // Verified GTA V 64-bit native hashes (compatible with all SHVDN3 builds)
        private const Hash N_IS_PED_RAGDOLL = Hash.IS_PED_RAGDOLL;
        private const Hash N_IS_PED_RUNNING_RAGDOLL_TASK = Hash.IS_PED_RUNNING_RAGDOLL_TASK;
        private const Hash N_SET_PED_TO_RAGDOLL = Hash.SET_PED_TO_RAGDOLL;
        private const Hash N_IS_ENTITY_ON_FIRE = Hash.IS_ENTITY_ON_FIRE;
        private const Hash N_START_ENTITY_FIRE = Hash.START_ENTITY_FIRE;
        private const Hash N_STOP_ENTITY_FIRE = Hash.STOP_ENTITY_FIRE;
        private const Hash N_TASK_RELOAD_WEAPON = Hash.TASK_RELOAD_WEAPON;
        private const Hash N_SET_PED_STEALTH_MOVEMENT = Hash.SET_PED_STEALTH_MOVEMENT;
        private const Hash N_TASK_PUT_PED_DIRECTLY_INTO_COVER = Hash.TASK_PUT_PED_DIRECTLY_INTO_COVER;
        private const Hash N_TASK_CLIMB = Hash.TASK_CLIMB;
        private const Hash N_TASK_CLIMB_LADDER = Hash.TASK_CLIMB_LADDER;
        private const Hash N_GET_IS_TASK_ACTIVE = Hash.GET_IS_TASK_ACTIVE;
        private const Hash N_IS_ENTITY_TOUCHING_ENTITY = Hash.IS_ENTITY_TOUCHING_ENTITY;
        private const Hash N_HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY = Hash.HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY;
        private const Hash N_CLEAR_ENTITY_LAST_DAMAGE_ENTITY = Hash.CLEAR_ENTITY_LAST_DAMAGE_ENTITY;
        private const Hash N_CLEAR_PED_LAST_WEAPON_DAMAGE = Hash.CLEAR_PED_LAST_WEAPON_DAMAGE;
        private const Hash N_GET_PED_LAST_DAMAGE_BONE = Hash.GET_PED_LAST_DAMAGE_BONE;
        private const Hash N_CLEAR_PED_LAST_DAMAGE_BONE = Hash.CLEAR_PED_LAST_DAMAGE_BONE;
        private const Hash N_SET_PED_SUFFERS_CRITICAL_HITS = Hash.SET_PED_SUFFERS_CRITICAL_HITS;
        private const Hash N_SET_PED_DIES_IN_WATER = Hash.SET_PED_DIES_IN_WATER;
        private const Hash N_REQUEST_ANIM_DICT = Hash.REQUEST_ANIM_DICT;
        private const Hash N_HAS_ANIM_DICT_LOADED = Hash.HAS_ANIM_DICT_LOADED;
        private const Hash N_TASK_PLAY_ANIM = Hash.TASK_PLAY_ANIM;

        private const int REMOTE_HEALTH_BUFFER = 10000;

        public long RemoteId;
        public bool IsNpc;
        public long Host;
        public MaxMind.GeoIP2.Responses.CountryResponse geoIP;
        public Ped Character;
        public Vector3 Position;
        public Vector3 Velocity;
        public Quaternion Rotation;
        public bool IsInVehicle;
        public bool IsJumping;
        public int ModelHash;
        public int CurrentWeapon;
        public bool IsShooting;
        public bool IsAiming;
        public Vector3 AimCoords;
        public float Latency;
        public bool IsHornPressed;
        public Vehicle MainVehicle { get; set; }

        public int VehicleSeat;
        public int PedHealth;
        public int PedArmor;

        public int VehicleHealth;
        public int VehicleHash;
        public Quaternion VehicleRotation;
        public Vector3 VehicleVelocity;
        public int VehiclePrimaryColor;
        public int VehicleSecondaryColor;
        public string Name;
        public bool Siren;
        public bool IsEngineRunning;
        public bool IsInBurnout;
        public bool HighBeamsOn;
        public bool LightsOn;
        public VehicleLandingGearState LandingGear;
        public int Livery;

        public float Steering;
        public float WheelSpeed;
        public string Plate;
        public int RadioStation;
        private int _stopTime;
        private bool _lastBurnout;

        public float Speed
        {
            get { return _speed; }
            set
            {
                _lastSpeed = _speed;
                _speed = value;
            }
        }

        public bool IsParachuteOpen;
        public bool IsInParachuteFreeFall;
        public bool IsFalling;

        // Extended animation & state sync
        public uint ExtendedFlags;
        public float MoveBlendRatio;
        public int EnteringVehicleModel;
        public int EnteringVehicleSeat;
        public Vector3 EnteringVehiclePos;
        public string AnimDict;
        public string AnimName;

        // Vehicle combat & NPC vehicle deduplication
        public int RemoteVehicleHandle;
        public bool IsVehicleAiming;
        public bool IsVehicleShooting;
        public Vector3 VehicleAimCoords;
        public int VehicleWeaponHash;

        public static Dictionary<string, Vehicle> NpcVehicles = new Dictionary<string, Vehicle>();

        public bool IsRagdoll => (ExtendedFlags & (uint)PedExtendedFlags.IsRagdoll) != 0;
        public bool IsDeadFlag => (ExtendedFlags & (uint)PedExtendedFlags.IsDead) != 0;
        public bool IsOnFire => (ExtendedFlags & (uint)PedExtendedFlags.IsOnFire) != 0;
        public bool IsReloading => (ExtendedFlags & (uint)PedExtendedFlags.IsReloading) != 0;
        public bool IsInMeleeCombat => (ExtendedFlags & (uint)PedExtendedFlags.IsInMeleeCombat) != 0;
        public bool IsStealth => (ExtendedFlags & (uint)PedExtendedFlags.IsStealth) != 0;
        public bool IsInCover => (ExtendedFlags & (uint)PedExtendedFlags.IsInCover) != 0;
        public bool IsCoverFacingLeft => (ExtendedFlags & (uint)PedExtendedFlags.IsCoverFacingLeft) != 0;
        public bool IsSwimming => (ExtendedFlags & (uint)PedExtendedFlags.IsSwimming) != 0;
        public bool IsSwimmingUnderWater => (ExtendedFlags & (uint)PedExtendedFlags.IsSwimmingUnderWater) != 0;
        public bool IsDiving => (ExtendedFlags & (uint)PedExtendedFlags.IsDiving) != 0;
        public bool IsClimbing => (ExtendedFlags & (uint)PedExtendedFlags.IsClimbing) != 0;
        public bool IsVaulting => (ExtendedFlags & (uint)PedExtendedFlags.IsVaulting) != 0;
        public bool IsOnLadder => (ExtendedFlags & (uint)PedExtendedFlags.IsOnLadder) != 0;
        public bool IsGettingUp => (ExtendedFlags & (uint)PedExtendedFlags.IsGettingUp) != 0;
        public bool IsWalking => (ExtendedFlags & (uint)PedExtendedFlags.IsWalking) != 0;
        public bool IsRunning => (ExtendedFlags & (uint)PedExtendedFlags.IsRunning) != 0;
        public bool IsSprinting => (ExtendedFlags & (uint)PedExtendedFlags.IsSprinting) != 0;
        public bool IsEnteringVehicle => (ExtendedFlags & (uint)PedExtendedFlags.IsEnteringVehicle) != 0;
        public bool IsExitingVehicle => (ExtendedFlags & (uint)PedExtendedFlags.IsExitingVehicle) != 0;

        public double AverageLatency
        {
            get { return _latencyAverager.Count > 0 ? _latencyAverager.Average() : 0; }
        }

        public int LastUpdateReceived
        {
            get { return _lastUpdateReceived; }
            set
            {
                if (_lastUpdateReceived != 0)
                {
                    _latencyAverager.Enqueue(value - _lastUpdateReceived);
                    if (_latencyAverager.Count >= 10)
                        _latencyAverager.Dequeue();
                }

                _lastUpdateReceived = value;
            }
        }

        public Dictionary<int, int> VehicleMods
        {
            get { return _vehicleMods; }
            set
            {
                if (value == null) return;
                _vehicleMods = value;
            }
        }

        public Dictionary<int, int> PedProps
        {
            get { return _pedProps; }
            set
            {
                if (value == null) return;
                _pedProps = value;
            }
        }

        private Vector3 _lastVehiclePos;
        public Vector3 VehiclePosition
        {
            get { return _vehiclePosition; }
            set
            {
                _lastVehiclePos = _vehiclePosition;
                _vehiclePosition = value;
            }
        }

        public bool Blip
        {
            set
            {
                _blip = value;

                if (_mainBlip != null && !_blip)
                {
                    _mainBlip.Delete();
                    _mainBlip = null;
                }

                if (Character?.AttachedBlip != null && !_blip)
                {
                    Character.AttachedBlip.Delete();
                }
            }
        }

        private bool _lastVehicle;
        private bool _lastAiming;
        private float _lastSpeed;
        private bool _lastShooting;
        private bool _lastJumping;
        private bool _lastInParachuteFreeFall;
        private bool _lastRagdoll;
        private bool _lastStealth;
        private bool _lastReloading;
        private bool _lastClimbing;
        private bool _lastInCover;
        private bool _wasMoving;
        private bool _blip;
        private bool _justEnteredVeh;
        private static RelationshipGroup _sharedRelGroup;
        private static bool _relGroupInitialized;
        private DateTime _enterVehicleStarted;
        private Vector3 _vehiclePosition;
        private Dictionary<int, int> _vehicleMods;
        private Dictionary<int, int> _appliedVehicleMods = new Dictionary<int, int>();
        private Dictionary<int, int> _pedProps;

        private Queue<double> _latencyAverager;

        private bool _isStreamedIn;
        private Blip _mainBlip;
        private bool _lastHorn;
        private Prop _parachuteProp;
        private ScaledText _nameTagText;

        private int _lastUpdateReceived;
        private int _lastDisplayTime;
        private int _lastMoveTaskTime;
        private int _lastCombatTaskTime;
        private int _lastMeleeAnimTime;
        private int _lastLocalRamTime;
        private int _lastLocalDamageTime;
        private int _localHitIgnoreUntil;
        private int _exitingVehicleUntil;
        private int _enteringVehicleUntil;
        private string _lastSyncedAnimDict;
        private string _lastSyncedAnimName;
        private int _appliedPrimaryColor = int.MinValue;
        private int _appliedSecondaryColor = int.MinValue;
        private int _appliedLivery = int.MinValue;
        private bool _wasRemoteDead;
        private float _speed;

        public SyncPed(int hash, Vector3 pos, Quaternion rot, bool blip = true)
        {
            Position = pos;
            Rotation = rot;
            ModelHash = hash;
            _blip = blip;
            _lastDisplayTime = Game.GameTime;

            _latencyAverager = new Queue<double>();

            if (!_relGroupInitialized)
            {
                _sharedRelGroup = World.AddRelationshipGroup("SYNCPED");
                if (Game.Player?.Character != null)
                {
                    Game.Player.Character.RelationshipGroup.SetRelationshipBetweenGroups(_sharedRelGroup, Relationship.Neutral, true);
                }
                _relGroupInitialized = true;
            }
        }

        private static bool EnsureModelLoaded(int modelHash, out Model model)
        {
            model = default(Model);
            if (modelHash == 0) return false;
            model = new Model(modelHash);
            if (!model.IsValid || !model.IsInCdImage) return false;
            if (!model.IsLoaded)
            {
                model.Request(500);
            }
            return model.IsLoaded;
        }

        private void ApplyPedProps()
        {
            if (PedProps == null || Character == null || !Character.Exists()) return;
            for (int i = 0; i < 12; i++)
            {
                if (PedProps.ContainsKey(i) && PedProps[i] != Function.Call<int>(Hash.GET_PED_DRAWABLE_VARIATION, Character.Handle, i))
                {
                    Function.Call(Hash.SET_PED_COMPONENT_VARIATION, Character.Handle, i, PedProps[i],
                        PedProps.ContainsKey(i + 12) ? PedProps[i + 12] : 0,
                        PedProps.ContainsKey(i + 24) ? PedProps[i + 24] : 0);
                }
            }
            int[] propSlots = { 0, 1, 2, 6, 7 };
            foreach (int slot in propSlots)
            {
                if (!PedProps.ContainsKey(100 + slot)) continue;
                int desiredProp = PedProps[100 + slot];
                int currentProp = Function.Call<int>(Hash.GET_PED_PROP_INDEX, Character.Handle, slot);
                if (desiredProp < 0)
                {
                    if (currentProp >= 0) Function.Call(Hash.CLEAR_PED_PROP, Character.Handle, slot);
                }
                else if (currentProp != desiredProp)
                {
                    int tex = PedProps.ContainsKey(110 + slot) ? PedProps[110 + slot] : 0;
                    Function.Call(Hash.SET_PED_PROP_INDEX, Character.Handle, slot, desiredProp, tex, true);
                }
            }
        }

        public void SetBlipName(Blip blip, string text)
        {
            Function.Call(Hash.BEGIN_TEXT_COMMAND_SET_BLIP_NAME, "STRING");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, text);
            Function.Call(Hash.END_TEXT_COMMAND_SET_BLIP_NAME, blip);
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        private static float SmoothFactor(float rate, float dt)
        {
            return 1f - (float)Math.Exp(-rate * dt);
        }

        private Vector3 GetPredictedPosition(Vector3 basePos, Vector3 vel, float maxExtrapolationDist)
        {
            float timeSinceUpdate = Clamp((Game.GameTime - LastUpdateReceived) / 1000f, 0f, 0.22f);
            float halfLatency = Clamp(Latency * 0.5f, 0f, 0.12f);
            Vector3 offset = vel * (timeSinceUpdate + halfLatency);
            float len = offset.Length();
            if (len > maxExtrapolationDist && len > 0.001f)
            {
                offset = offset * (maxExtrapolationDist / len);
            }
            return basePos + offset;
        }

        private void EnsureRemotePedSetup()
        {
            Character.BlockPermanentEvents = true;
            Character.RelationshipGroup = _sharedRelGroup;
            Function.Call(N_SET_PED_SUFFERS_CRITICAL_HITS, Character.Handle, false);
            Function.Call(N_SET_PED_DIES_IN_WATER, Character.Handle, false);

            if (!IsNpc && RemoteId != 0)
            {
                // High buffered HP so local bullets/melee/cars trigger real GTA damage events without accidentally killing remote ped
                Character.IsInvincible = false;
                Character.MaxHealth = REMOTE_HEALTH_BUFFER;
                Character.Health = REMOTE_HEALTH_BUFFER;
            }
            else
            {
                Character.IsInvincible = true;
            }

            Character.CanRagdoll = false;
        }

        private void CheckLocalHits()
        {
            if (IsNpc || RemoteId == 0 || Character == null || !Character.Exists() || Character.IsDead)
                return;

            Ped localPlayer = Game.Player.Character;
            if (localPlayer == null || !localPlayer.Exists())
                return;

            int now = Game.GameTime;

            // 1. Vehicle Ram Hit Detection
            if (!IsInVehicle && localPlayer.IsInVehicle())
            {
                Vehicle localVeh = localPlayer.CurrentVehicle;
                if (localVeh != null && localVeh.Exists() && localVeh.GetPedOnSeat(GTA.VehicleSeat.Driver) == localPlayer)
                {
                    float vehSpeed = localVeh.Speed;
                    if (vehSpeed > 3.0f && now - _lastLocalRamTime > 650)
                    {
                        bool touching = Function.Call<bool>(N_IS_ENTITY_TOUCHING_ENTITY, localVeh.Handle, Character.Handle);
                        bool damagedByVeh = Function.Call<bool>(N_HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, Character.Handle, localVeh.Handle, true);

                        if (touching || (damagedByVeh && localVeh.Position.DistanceTo(Character.Position) < 4.5f))
                        {
                            _lastLocalRamTime = now;
                            _localHitIgnoreUntil = now + 600;

                            Vector3 vehVel = localVeh.Velocity;
                            float lift = Clamp(1.5f + vehSpeed * 0.22f, 1.5f, 6.5f);
                            Vector3 impulse = vehVel * 1.15f + new Vector3(0f, 0f, lift);

                            int damage = vehSpeed < 6.0f ? 8 : (int)Clamp(vehSpeed * 3.2f, 10f, 95f);
                            int ragdollMs = (int)Clamp(1300f + vehSpeed * 75f, 1300f, 3500f);

                            // Immediate local prediction so victim flies naturally instead of snapping back
                            Character.CanRagdoll = true;
                            Function.Call(N_SET_PED_TO_RAGDOLL, Character.Handle, ragdollMs, ragdollMs, 0, false, false, false);
                            Character.Velocity = impulse;

                            Main.SendPlayerHit(RemoteId, damage, impulse, 1, localVeh.Model.Hash, ragdollMs);
                            Main.RegisterCombatAction();

                            Character.Health = REMOTE_HEALTH_BUFFER;
                            Function.Call(N_CLEAR_ENTITY_LAST_DAMAGE_ENTITY, Character.Handle);
                            Function.Call(N_CLEAR_PED_LAST_WEAPON_DAMAGE, Character.Handle);
                            Function.Call(N_CLEAR_PED_LAST_DAMAGE_BONE, Character.Handle);
                            return;
                        }
                    }
                }
            }

            // 2. Weapon / Melee Hit Detection
            int lostHealth = REMOTE_HEALTH_BUFFER - Character.Health;
            bool damagedByPlayer = Function.Call<bool>(N_HAS_ENTITY_BEEN_DAMAGED_BY_ENTITY, Character.Handle, localPlayer.Handle, true);

            if (lostHealth > 0 || damagedByPlayer)
            {
                if (damagedByPlayer && now - _lastLocalDamageTime > 70 && now - _lastLocalRamTime > 300)
                {
                    _lastLocalDamageTime = now;

                    WeaponHash currentWeapon = localPlayer.Weapons.Current.Hash;
                        int wepHash = unchecked((int)currentWeapon);
                        bool isMelee = currentWeapon == WeaponHash.Unarmed ||
                                   (!localPlayer.IsShooting && Character.Position.DistanceTo(localPlayer.Position) < 2.8f);

                    int damage = lostHealth > 0 ? lostHealth : (isMelee ? 15 : 20);

                    var boneOut = new OutputArgument();
                    bool hasBone = Function.Call<bool>(N_GET_PED_LAST_DAMAGE_BONE, Character.Handle, boneOut);
                    int boneId = hasBone ? boneOut.GetResult<int>() : 0;
                    if (!isMelee && boneId == 31086) // SKEL_Head
                    {
                        damage = Math.Min(200, (int)(damage * 2.5f));
                    }
                    damage = Math.Min(200, Math.Max(1, damage));

                    Vector3 impulse = Vector3.Zero;
                    int ragdollMs = 0;

                    if (!IsInVehicle)
                    {
                        Vector3 pushDir = Character.Position - localPlayer.Position;
                        if (pushDir.Length() > 0.01f) pushDir.Normalize();

                        if (isMelee)
                        {
                            impulse = pushDir * 3.8f + new Vector3(0f, 0f, 1.2f);
                            ragdollMs = damage >= 25 ? 1000 : 0;
                        }
                        else if (damage >= 70)
                        {
                            impulse = pushDir * 5.0f + new Vector3(0f, 0f, 1.5f);
                            ragdollMs = 1100;
                        }

                        if (ragdollMs > 0)
                        {
                            _localHitIgnoreUntil = now + 450;
                            Character.CanRagdoll = true;
                            Function.Call(N_SET_PED_TO_RAGDOLL, Character.Handle, ragdollMs, ragdollMs, 0, false, false, false);
                            Character.Velocity = impulse;
                        }
                    }

                    Main.SendPlayerHit(RemoteId, damage, impulse, (byte)(isMelee ? 2 : 0), wepHash, ragdollMs);
                    Main.RegisterCombatAction();
                }

                // Always restore buffer health so random local hazards never kill remote players
                Character.Health = REMOTE_HEALTH_BUFFER;
                Function.Call(N_CLEAR_ENTITY_LAST_DAMAGE_ENTITY, Character.Handle);
                Function.Call(N_CLEAR_PED_LAST_WEAPON_DAMAGE, Character.Handle);
                Function.Call(N_CLEAR_PED_LAST_DAMAGE_BONE, Character.Handle);
            }
        }

        private void SyncFireState()
        {
            bool currentlyOnFire = Function.Call<bool>(N_IS_ENTITY_ON_FIRE, Character.Handle);
            if (IsOnFire && !currentlyOnFire)
            {
                Function.Call(N_START_ENTITY_FIRE, Character.Handle);
            }
            else if (!IsOnFire && currentlyOnFire)
            {
                Function.Call(N_STOP_ENTITY_FIRE, Character.Handle);
            }
        }

        private void PlayAnimIfLoaded(string dict, string name, float blendIn, float blendOut, int duration, int flags)
        {
            if (string.IsNullOrEmpty(dict) || string.IsNullOrEmpty(name)) return;
            if (!Function.Call<bool>(Hash.DOES_ANIM_DICT_EXIST, dict)) return;
            if (!Function.Call<bool>(N_HAS_ANIM_DICT_LOADED, dict))
            {
                Function.Call(N_REQUEST_ANIM_DICT, dict);
                return;
            }
            if (!Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, Character.Handle, dict, name, 3))
            {
                Function.Call(N_TASK_PLAY_ANIM, Character.Handle, dict, name, blendIn, blendOut, duration, flags, 0f, false, false, false);
            }
        }

        public void DisplayLocally()
        {
            try
            {
                int now = Game.GameTime;
                float dt = Clamp((now - _lastDisplayTime) / 1000f, 0.001f, 0.1f);
                _lastDisplayTime = now;

                var isPlane = VehicleHash != 0 && Function.Call<bool>(Hash.IS_THIS_MODEL_A_PLANE, VehicleHash);
                float hRange = isPlane ? 1200f : 400f;

                var gPos = IsInVehicle ? VehiclePosition : Position;
                var localPlayer = Game.Player.Character;
                if (localPlayer == null || !localPlayer.Exists()) return;
                var inRange = isPlane ? true : localPlayer.IsInRange(gPos, hRange);

                if (inRange && !_isStreamedIn)
                {
                    _isStreamedIn = true;
                    if (_mainBlip != null)
                    {
                        _mainBlip.Delete();
                        _mainBlip = null;
                    }
                }
                else if (!inRange && _isStreamedIn)
                {
                    Clear();
                    _isStreamedIn = false;
                }

                if (!inRange)
                {
                    if (_mainBlip == null && _blip)
                    {
                        _mainBlip = World.CreateBlip(gPos);
                        _mainBlip.Color = BlipColor.White;
                        _mainBlip.Scale = 0.8f;
                        SetBlipName(_mainBlip, Name == null ? "<nameless>" : Name);
                    }
                    if (_blip && _mainBlip != null)
                        _mainBlip.Position = gPos;
                    return;
                }

                bool remoteAlive = !IsDeadFlag && PedHealth > 0;
                if (Character == null || !Character.Exists() ||
                    (!Character.IsInRange(gPos, hRange) && now - LastUpdateReceived < 5000) ||
                    Character.Model.Hash != ModelHash ||
                    (Character.IsDead && remoteAlive))
                {
                    if (Character != null && Character.Exists())
                    {
                        Character.Task.ClearAllImmediately();
                        Character.Delete();
                    }

                    Model pedModel;
                    if (!EnsureModelLoaded(ModelHash, out pedModel)) return;

                    Character = World.CreatePed(pedModel, gPos, Rotation.Z);
                    pedModel.MarkAsNoLongerNeeded();
                    if (Character == null || !Character.Exists()) return;

                    EnsureRemotePedSetup();

                    if (_blip)
                    {
                        Character.AddBlip();
                        if (Character.AttachedBlip != null)
                        {
                            Character.AttachedBlip.Color = BlipColor.White;
                            Character.AttachedBlip.Scale = 0.8f;
                            SetBlipName(Character.AttachedBlip, Name ?? "<nameless>");
                        }
                    }

                    ApplyPedProps();

                    if (!IsInVehicle)
                    {
                        return;
                    }
                }

                // Overhead nametag (safe draw origin + cached ScaledText)
                if (!IsNpc && !string.IsNullOrEmpty(Name) && !Character.IsOccluded && Character.IsInRange(localPlayer.Position, 20f))
                {
                    Vector3 targetPos = Character.Bones[Bone.IKHead].Position + new Vector3(0, 0, 0.5f);
                    targetPos += Character.Velocity * dt;

                    Function.Call(Hash.SET_DRAW_ORIGIN, targetPos.X, targetPos.Y, targetPos.Z, 0);
                    try
                    {
                        float sizeOffset = Math.Max(1f - ((GameplayCamera.Position - Character.Position).Length() / 30f), 0.3f);
                        if (_nameTagText == null)
                        {
                            _nameTagText = new ScaledText(new Point(0, 0), Name, 0.4f * sizeOffset, GTA.UI.Font.ChaletLondon)
                            {
                                Outline = true,
                                Alignment = GTA.UI.Alignment.Center,
                                Color = Color.WhiteSmoke
                            };
                        }
                        else
                        {
                            _nameTagText.Text = Name;
                            _nameTagText.Scale = 0.4f * sizeOffset;
                        }
                        _nameTagText.Draw();
                    }
                    finally
                    {
                        Function.Call(Hash.CLEAR_DRAW_ORIGIN);
                    }
                }

                // Remote death sync
                if (!remoteAlive)
                {
                    if (!_wasRemoteDead)
                    {
                        _wasRemoteDead = true;
                        if (!IsNpc && !string.IsNullOrEmpty(Name) && !Main.WasKillfeedRecentlyShown(RemoteId))
                        {
                            Notification.Show("~b~" + Name + " ~w~погиб.");
                        }
                    }

                    if (_parachuteProp != null)
                    {
                        if (_parachuteProp.Exists()) _parachuteProp.Delete();
                        _parachuteProp = null;
                    }

                    Character.IsPositionFrozen = false;
                    Character.CanRagdoll = true;
                    Character.IsInvincible = false;

                    if (!Character.IsDead)
                    {
                        Character.Health = 0;
                    }

                    SyncFireState();
                    _lastVehicle = IsInVehicle;
                    return;
                }
                _wasRemoteDead = false;

                // Detect local player hitting/shooting/ramming this remote player
                CheckLocalHits();
                SyncFireState();

                // Enter/Switch vehicle logic
                if ((!_lastVehicle && IsInVehicle && VehicleHash != 0) ||
                    (_lastVehicle && IsInVehicle && (MainVehicle == null || !MainVehicle.Exists() || (!Character.IsInVehicle(MainVehicle) && !Function.Call<bool>(N_GET_IS_TASK_ACTIVE, Character.Handle, 160)) || MainVehicle.Model.Hash != VehicleHash || (Character.IsInVehicle(MainVehicle) && VehicleSeat != Util.GetPedSeat(Character)))))
                {
                    if (MainVehicle != null && MainVehicle.Exists() && Util.IsVehicleEmpty(MainVehicle) &&
                        !(localPlayer.IsInVehicle() && localPlayer.CurrentVehicle?.Handle == MainVehicle.Handle))
                    {
                        MainVehicle.MarkAsNoLongerNeeded();
                        MainVehicle.Delete();
                    }

                    MainVehicle = null;
                    string npcVehKey = (IsNpc && RemoteVehicleHandle != 0) ? (Host + ":" + RemoteVehicleHandle) : null;
                    if (npcVehKey != null && NpcVehicles.TryGetValue(npcVehKey, out var existingNpcVeh))
                    {
                        if (existingNpcVeh != null && existingNpcVeh.Exists() && existingNpcVeh.Model.Hash == VehicleHash)
                        {
                            MainVehicle = existingNpcVeh;
                        }
                        else
                        {
                            NpcVehicles.Remove(npcVehKey);
                        }
                    }

                    if (MainVehicle == null)
                    {
                        Model vehModel;
                        if (EnsureModelLoaded(VehicleHash, out vehModel))
                        {
                            Vehicle veh = null;
                            if (!IsNpc)
                            {
                                veh = World.GetClosestVehicle(gPos, 6f, vehModel);
                            }
                            if (veh != null && veh.Exists())
                            {
                                MainVehicle = veh;
                            }
                            else
                            {
                                MainVehicle = World.CreateVehicle(vehModel, gPos);
                            }
                            vehModel.MarkAsNoLongerNeeded();

                            if (npcVehKey != null && MainVehicle != null && MainVehicle.Exists())
                            {
                                NpcVehicles[npcVehKey] = MainVehicle;
                            }
                        }
                    }

                    if (MainVehicle != null && MainVehicle.Exists())
                    {
                        _appliedVehicleMods.Clear();
                        _appliedPrimaryColor = VehiclePrimaryColor;
                        _appliedSecondaryColor = VehicleSecondaryColor;
                        _appliedLivery = Livery;
                        Function.Call(Hash.SET_VEHICLE_COLOURS, MainVehicle, VehiclePrimaryColor, VehicleSecondaryColor);
                        MainVehicle.Mods.Livery = Livery;
                        MainVehicle.Quaternion = VehicleRotation;
                        MainVehicle.Velocity = VehicleVelocity;
                        MainVehicle.IsEngineRunning = IsEngineRunning;
                        MainVehicle.IsInvincible = !IsNpc;

                        if (!IsNpc && Character.IsInRange(MainVehicle.Position, 6f) && !Character.IsInVehicle(MainVehicle))
                        {
                            Character.Task.EnterVehicle(MainVehicle, (VehicleSeat)VehicleSeat, 4000, 1.5f, EnterVehicleFlags.None);
                            _justEnteredVeh = true;
                            _enterVehicleStarted = DateTime.Now;
                        }
                        else
                        {
                            Character.SetIntoVehicle(MainVehicle, (VehicleSeat)VehicleSeat);
                            _justEnteredVeh = false;
                        }
                    }

                    _lastVehicle = true;
                }

                if (_lastVehicle && _justEnteredVeh && IsInVehicle && MainVehicle != null && MainVehicle.Exists() && !Character.IsInVehicle(MainVehicle))
                {
                    if (IsNpc || DateTime.Now.Subtract(_enterVehicleStarted).TotalSeconds > 3.5)
                    {
                        Character.SetIntoVehicle(MainVehicle, (VehicleSeat)VehicleSeat);
                        _justEnteredVeh = false;
                    }
                }
                else if (Character.IsInVehicle())
                {
                    _justEnteredVeh = false;
                }

                if (_lastVehicle && !IsInVehicle && MainVehicle != null && MainVehicle.Exists())
                {
                    if (Character != null && Character.Exists() && Character.IsInVehicle())
                    {
                        bool normalDoorExit = IsExitingVehicle || (!IsRagdoll && !IsFalling && Velocity.Length() < 4.0f && Position.DistanceTo(MainVehicle.Position) < 3.0f);
                        if (normalDoorExit)
                        {
                            Character.Task.LeaveVehicle(MainVehicle, false);
                            _exitingVehicleUntil = now + 2200;
                        }
                        else
                        {
                            // Passenger/driver ejected through windshield or knocked out in crash
                            _exitingVehicleUntil = 0;
                            Character.Task.ClearAllImmediately();
                            Character.PositionNoOffset = Position;
                            if (IsRagdoll)
                            {
                                Character.CanRagdoll = true;
                                Function.Call(N_SET_PED_TO_RAGDOLL, Character.Handle, 2200, 2200, 0, false, false, false);
                            }
                            Character.Velocity = Velocity;
                        }
                    }
                }

                if (IsInVehicle)
                {
                    _lastInParachuteFreeFall = false;
                    _lastRagdoll = false;
                    _localHitIgnoreUntil = 0;
                    _exitingVehicleUntil = 0;

                    if (MainVehicle == null || !MainVehicle.Exists())
                    {
                        _lastVehicle = IsInVehicle;
                        return;
                    }

                    // Ensure NPCs stay seated in their vehicle if GTA AI tried to pull them out
                    if (IsNpc && !Character.IsInVehicle(MainVehicle))
                    {
                        Character.SetIntoVehicle(MainVehicle, (VehicleSeat)VehicleSeat);
                    }

                    // Drive-by aiming / shooting sync inside vehicle
                    if ((IsVehicleAiming || IsVehicleShooting) && Character.IsInVehicle(MainVehicle))
                    {
                        if (VehicleWeaponHash != 0 && (int)Character.Weapons.Current.Hash != VehicleWeaponHash)
                        {
                            var wep = Character.Weapons.Give((WeaponHash)VehicleWeaponHash, 9999, true, true);
                            if (wep != null) Character.Weapons.Select(wep);
                        }
                        if (now - _lastCombatTaskTime > 160)
                        {
                            _lastCombatTaskTime = now;
                            Function.Call(Hash.TASK_DRIVE_BY, Character.Handle, 0, 0, VehicleAimCoords.X, VehicleAimCoords.Y, VehicleAimCoords.Z, 100f, 100, true, (uint)FiringPattern.FullAuto);
                        }
                    }

                    var responsible = GetResponsiblePed(MainVehicle);
                    if ((responsible != null && responsible.Handle == Character.Handle) ||
                        (IsNpc && (VehicleSeat == (int)GTA.VehicleSeat.Driver || responsible == null)))
                    {
                        int safeVehHealth = Math.Max(0, VehicleHealth);
                        if (MainVehicle.IsAlive)
                        {
                            MainVehicle.Health = safeVehHealth;
                        }
                        if (safeVehHealth <= 0)
                        {
                            MainVehicle.IsInvincible = false;
                        }
                        else
                        {
                            MainVehicle.IsInvincible = !IsNpc;
                            if (MainVehicle.IsDead && !IsNpc)
                                MainVehicle.Repair();
                        }

                        MainVehicle.IsEngineRunning = IsEngineRunning;

                        if (!string.IsNullOrEmpty(Plate) && MainVehicle.Mods.LicensePlate != Plate)
                        {
                            MainVehicle.Mods.LicensePlate = Plate;
                        }

                        if (RadioStation >= 0 && !IsNpc)
                        {
                            var radioStations = Util.GetRadioStations();
                            if (radioStations != null && RadioStation < radioStations.Length && radioStations[RadioStation] != null)
                            {
                                Function.Call(Hash.SET_VEH_RADIO_STATION, radioStations[RadioStation]);
                            }
                        }

                        if (VehicleMods != null && !IsNpc && localPlayer.IsInRange(VehiclePosition, 30f))
                        {
                            bool modKitSet = false;
                            foreach (KeyValuePair<int, int> mod in VehicleMods)
                            {
                                int applied;
                                if (_appliedVehicleMods.TryGetValue(mod.Key, out applied) && applied == mod.Value)
                                    continue;
                                _appliedVehicleMods[mod.Key] = mod.Value;
                                try
                                {
                                    if (mod.Value >= -1 && MainVehicle.Mods[(VehicleModType)mod.Key].Index != mod.Value)
                                    {
                                        if (!modKitSet)
                                        {
                                            Function.Call(Hash.SET_VEHICLE_MOD_KIT, MainVehicle.Handle, 0);
                                            modKitSet = true;
                                        }
                                        MainVehicle.Mods[(VehicleModType)mod.Key].Index = mod.Value;
                                    }
                                }
                                catch { }
                            }
                        }

                        if (IsHornPressed && !_lastHorn)
                        {
                            _lastHorn = true;
                            MainVehicle.SoundHorn(99999);
                        }

                        if (!IsHornPressed && _lastHorn)
                        {
                            _lastHorn = false;
                            MainVehicle.SoundHorn(1);
                        }

                        if (IsInBurnout && !_lastBurnout)
                        {
                            Function.Call(Hash.SET_VEHICLE_BURNOUT, MainVehicle, true);
                            Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, Character, MainVehicle, 23, 120000);
                        }
                        else if (!IsInBurnout && _lastBurnout)
                        {
                            Function.Call(Hash.SET_VEHICLE_BURNOUT, MainVehicle, false);
                            Character.Task.ClearAll();
                        }

                        _lastBurnout = IsInBurnout;

                        Function.Call(Hash.SET_VEHICLE_BRAKE_LIGHTS, MainVehicle, Speed > 0.2f && _lastSpeed > Speed);

                        MainVehicle.AreLightsOn = LightsOn;
                        MainVehicle.AreHighBeamsOn = HighBeamsOn;
                        MainVehicle.IsSirenActive = Siren;
                        MainVehicle.SteeringAngle = (Steering > 5f || Steering < -5f) ? Steering : 0f;
                        if (_appliedLivery != Livery)
                        {
                            _appliedLivery = Livery;
                            Function.Call(Hash.SET_VEHICLE_LIVERY, MainVehicle, Livery);
                        }
                        if (_appliedPrimaryColor != VehiclePrimaryColor || _appliedSecondaryColor != VehicleSecondaryColor)
                        {
                            _appliedPrimaryColor = VehiclePrimaryColor;
                            _appliedSecondaryColor = VehicleSecondaryColor;
                            Function.Call(Hash.SET_VEHICLE_COLOURS, MainVehicle, VehiclePrimaryColor, VehicleSecondaryColor);
                        }

                        if (MainVehicle.Model.IsPlane && LandingGear != MainVehicle.LandingGearState)
                        {
                            MainVehicle.LandingGearState = LandingGear;
                        }

                        if (Character.IsOnBike && MainVehicle.ClassType == VehicleClass.Cycles)
                        {
                            var isPedaling = IsPedaling(false);
                            var isFastPedaling = IsPedaling(true);
                            if (Speed < 2f)
                            {
                                if (isPedaling)
                                    StopPedalingAnim(false);
                                else if (isFastPedaling)
                                    StopPedalingAnim(true);
                            }
                            else if (Speed < 11f && !isPedaling)
                                StartPedalingAnim(false);
                            else if (Speed >= 11f && !isFastPedaling)
                                StartPedalingAnim(true);
                        }

                        // Frame-rate independent vehicle interpolation + latency prediction
                        Vector3 predictedVehPos = GetPredictedPosition(VehiclePosition, VehicleVelocity, 4.5f);
                        float vehDist = MainVehicle.Position.DistanceTo(predictedVehPos);
                        float rotAlpha = SmoothFactor(14f, dt);

                        if (vehDist > 12.0f)
                        {
                            MainVehicle.PositionNoOffset = predictedVehPos;
                            MainVehicle.Quaternion = VehicleRotation;
                            MainVehicle.Velocity = VehicleVelocity;
                            _stopTime = now;
                        }
                        else if (Speed > 0.25f || IsInBurnout)
                        {
                            Vector3 posError = predictedVehPos - MainVehicle.Position;
                            MainVehicle.Velocity = VehicleVelocity + posError * 4.5f;
                            MainVehicle.Quaternion = Quaternion.Slerp(MainVehicle.Quaternion, VehicleRotation, rotAlpha);
                            _stopTime = now;
                        }
                        else
                        {
                            float stopAlpha = SmoothFactor(10f, dt);
                            MainVehicle.PositionNoOffset = MainVehicle.Position + (VehiclePosition - MainVehicle.Position) * stopAlpha;
                            MainVehicle.Quaternion = Quaternion.Slerp(MainVehicle.Quaternion, VehicleRotation, rotAlpha);
                            MainVehicle.Velocity = VehicleVelocity;
                        }
                    }
                }
                else
                {
                    // Sync ped clothing/props (including hats, glasses, ears)
                    if (PedProps != null && localPlayer.IsInRange(Position, 30f))
                        ApplyPedProps();

                    // Sync current weapon safely
                    if (CurrentWeapon != 0 && (int)Character.Weapons.Current.Hash != CurrentWeapon)
                    {
                        if ((WeaponHash)CurrentWeapon == WeaponHash.Unarmed)
                        {
                            Character.Weapons.Select(WeaponHash.Unarmed);
                        }
                        else
                        {
                            var wep = Character.Weapons.Give((WeaponHash)CurrentWeapon, 9999, true, true);
                            if (wep != null) Character.Weapons.Select(wep);
                        }
                    }

                    // If victim confirmed ragdoll over network, cancel local hit prediction timer
                    if (IsRagdoll && _localHitIgnoreUntil != 0)
                    {
                        _localHitIgnoreUntil = 0;
                    }

                    // Local hit prediction window: let victim fly cleanly without rubberbanding back
                    if (now < _localHitIgnoreUntil)
                    {
                        _lastVehicle = IsInVehicle;
                        return;
                    }

                    // Vehicle Exit Animation window: let door-open & step-out finish without snapping
                    // Cancel immediately if ragdoll/falling (e.g. windshield ejection)
                    if (IsRagdoll || IsFalling) _exitingVehicleUntil = 0;
                    bool activeExitTask = !IsRagdoll && !IsFalling && Function.Call<bool>(N_GET_IS_TASK_ACTIVE, Character.Handle, 2);
                    if (IsExitingVehicle || activeExitTask || (now < _exitingVehicleUntil && Character.IsInVehicle()))
                    {
                        _wasMoving = false;
                        _lastVehicle = IsInVehicle;
                        return;
                    }

                    // Vehicle Enter Animation: start EnterVehicle as soon as sender begins entering!
                    bool activeEnterTask = Function.Call<bool>(N_GET_IS_TASK_ACTIVE, Character.Handle, 160);
                    if (IsEnteringVehicle)
                    {
                        if (!activeEnterTask && EnteringVehicleModel != 0)
                        {
                            Model enterModel = new Model(EnteringVehicleModel);
                            Vehicle targetVeh = World.GetClosestVehicle(EnteringVehiclePos, 8f, enterModel);
                            if (targetVeh != null && targetVeh.Exists())
                            {
                                MainVehicle = targetVeh;
                                Character.Task.EnterVehicle(targetVeh, (VehicleSeat)EnteringVehicleSeat, 5000, 2.0f, EnterVehicleFlags.None);
                                _enteringVehicleUntil = now + 4500;
                            }
                        }
                        if (Function.Call<bool>(N_GET_IS_TASK_ACTIVE, Character.Handle, 160) || now < _enteringVehicleUntil)
                        {
                            _wasMoving = false;
                            _lastVehicle = IsInVehicle;
                            return;
                        }
                    }

                    Vector3 predictedPos = GetPredictedPosition(Position, Velocity, 2.5f);
                    float rotAlpha = SmoothFactor(14f, dt);
                    float posAlpha = SmoothFactor(12f, dt);

                    if (IsParachuteOpen)
                    {
                        if (_parachuteProp == null || !_parachuteProp.Exists())
                        {
                            _parachuteProp = World.CreateProp(new Model(1740193300), Character.Position, Character.Rotation, false, false);
                            _parachuteProp.IsPositionFrozen = true;
                            Function.Call(Hash.SET_ENTITY_COLLISION, _parachuteProp.Handle, false, 0);
                        }

                        Character.CanRagdoll = false;
                        Character.IsPositionFrozen = true;

                        Vector3 targetChutePos = predictedPos - new Vector3(0, 0, 1f);
                        if (Character.Position.DistanceTo(targetChutePos) > 6.0f)
                            Character.PositionNoOffset = targetChutePos;
                        else
                            Character.PositionNoOffset = Character.Position + (targetChutePos - Character.Position) * posAlpha;

                        Character.Quaternion = Quaternion.Slerp(Character.Quaternion, Rotation, rotAlpha);
                        _parachuteProp.Position = Character.Position + new Vector3(0, 0, 3.7f);
                        _parachuteProp.Quaternion = Character.Quaternion;

                        PlayAnimIfLoaded("skydive@parachute@first_person", "chute_idle_right", 8f, -8f, -1, 1);
                    }
                    else
                    {
                        Character.IsPositionFrozen = false;

                        if (_parachuteProp != null)
                        {
                            if (_parachuteProp.Exists()) _parachuteProp.Delete();
                            _parachuteProp = null;
                        }

                        if (IsRagdoll)
                        {
                            Character.CanRagdoll = true;

                            bool inRagdoll = Function.Call<bool>(N_IS_PED_RAGDOLL, Character.Handle) ||
                                             Function.Call<bool>(N_IS_PED_RUNNING_RAGDOLL_TASK, Character.Handle);
                            if (!inRagdoll)
                            {
                                Function.Call(N_SET_PED_TO_RAGDOLL, Character.Handle, 2500, 2500, 0, false, false, false);
                            }

                            float ragDist = Character.Position.DistanceTo(predictedPos);
                            if (ragDist > 4.5f)
                            {
                                Character.PositionNoOffset = predictedPos;
                                Character.Velocity = Velocity;
                            }
                            else
                            {
                                Character.Velocity = Velocity + (predictedPos - Character.Position) * 6.0f;
                            }
                        }
                        else if (IsInParachuteFreeFall)
                        {
                            Character.CanRagdoll = false;
                            if (!Function.Call<bool>(Hash.IS_PED_IN_PARACHUTE_FREE_FALL, Character.Handle))
                            {
                                Function.Call(Hash.TASK_SKY_DIVE, Character.Handle, true);
                            }

                            Character.Quaternion = Quaternion.Slerp(Character.Quaternion, Rotation, rotAlpha);

                            float freeFallDist = Character.Position.DistanceTo(predictedPos);
                            if (freeFallDist > 6.0f)
                                Character.PositionNoOffset = predictedPos;
                            else
                                Character.PositionNoOffset = Character.Position + (predictedPos - Character.Position) * posAlpha;
                        }
                        else if (IsOnLadder || IsClimbing || IsVaulting)
                        {
                            Character.CanRagdoll = false;

                            if (IsOnLadder)
                            {
                                if (!Function.Call<bool>(N_GET_IS_TASK_ACTIVE, Character.Handle, 1))
                                {
                                    Function.Call(N_TASK_CLIMB_LADDER, Character.Handle, 1);
                                }
                            }
                            else if (!_lastClimbing)
                            {
                                Function.Call(N_TASK_CLIMB, Character.Handle, true);
                            }

                            Character.Quaternion = Quaternion.Slerp(Character.Quaternion, Rotation, rotAlpha);
                            float climbDist = Character.Position.DistanceTo(predictedPos);
                            if (climbDist > 3.5f)
                                Character.PositionNoOffset = predictedPos;
                            else
                                Character.PositionNoOffset = Character.Position + (predictedPos - Character.Position) * posAlpha;
                        }
                        else if (IsSwimming || IsSwimmingUnderWater || IsDiving)
                        {
                            Character.CanRagdoll = false;
                            Character.Quaternion = Quaternion.Slerp(Character.Quaternion, Rotation, rotAlpha);

                            float swimDist = Character.Position.DistanceTo(predictedPos);
                            if (swimDist > 6.0f)
                            {
                                Character.PositionNoOffset = predictedPos;
                                Character.Velocity = Velocity;
                            }
                            else
                            {
                                Character.Velocity = Velocity + (predictedPos - Character.Position) * 4.0f;
                                if (!IsSwimmingUnderWater && swimDist > 0.6f && now - _lastMoveTaskTime > 200)
                                {
                                    _lastMoveTaskTime = now;
                                    Function.Call(Hash.TASK_GO_STRAIGHT_TO_COORD, Character.Handle, predictedPos.X, predictedPos.Y, predictedPos.Z, 2.0f, -1, Character.Heading, 0.0f);
                                }
                            }
                        }
                        else if (IsFalling)
                        {
                            Character.CanRagdoll = false;
                            if (_lastInParachuteFreeFall)
                            {
                                Character.Task.ClearAllImmediately();
                            }

                            Character.Quaternion = Quaternion.Slerp(Character.Quaternion, Rotation, rotAlpha);

                            float fallDist = Character.Position.DistanceTo(predictedPos);
                            if (fallDist > 5.0f)
                            {
                                Character.PositionNoOffset = predictedPos;
                                Character.Velocity = Velocity;
                            }
                            else
                            {
                                Character.Velocity = Velocity + (predictedPos - Character.Position) * 6.0f;
                            }
                        }
                        else if (IsGettingUp)
                        {
                            Character.CanRagdoll = false;
                            Character.Quaternion = Quaternion.Slerp(Character.Quaternion, Rotation, rotAlpha);
                            if (Character.Position.DistanceTo(Position) > 3.0f)
                                Character.PositionNoOffset = Position;
                        }
                        else
                        {
                            // Clean recovery out of ragdoll or skydive
                            if (_lastRagdoll || (_lastInParachuteFreeFall && Function.Call<bool>(Hash.IS_PED_IN_PARACHUTE_FREE_FALL, Character.Handle)))
                            {
                                Character.Task.ClearAllImmediately();
                            }
                            Character.CanRagdoll = false;

                            // Stealth / crouch sync
                            if (IsStealth != _lastStealth)
                            {
                                Function.Call(N_SET_PED_STEALTH_MOVEMENT, Character.Handle, IsStealth, "DEFAULT_ACTION");
                            }

                            // Jump trigger
                            if (!_lastJumping && IsJumping)
                            {
                                Character.Task.Jump();
                            }

                            // Reload trigger
                            if (!_lastReloading && IsReloading)
                            {
                                Function.Call(N_TASK_RELOAD_WEAPON, Character.Handle, true);
                            }

                            // Cover sync (with left/right facing direction)
                            if (IsInCover)
                            {
                                if (!_lastInCover || Character.Position.DistanceTo(Position) > 1.2f)
                                {
                                    Function.Call(N_TASK_PUT_PED_DIRECTLY_INTO_COVER, Character.Handle, Position.X, Position.Y, Position.Z, -1, false, 0f, true, IsCoverFacingLeft, 0, false);
                                }

                                if (IsShooting && now - _lastCombatTaskTime > 150)
                                {
                                    _lastCombatTaskTime = now;
                                    Function.Call(Hash.TASK_SHOOT_AT_COORD, Character.Handle, AimCoords.X, AimCoords.Y, AimCoords.Z, 400, (uint)FiringPattern.FullAuto);
                                }
                                else if (IsAiming && !IsShooting && now - _lastCombatTaskTime > 150)
                                {
                                    _lastCombatTaskTime = now;
                                    Character.Task.AimAt(AimCoords, 300);
                                }
                            }
                            else if (IsInMeleeCombat)
                            {
                                Character.Quaternion = Quaternion.Slerp(Character.Quaternion, Rotation, rotAlpha);
                                float meleeDist = Character.Position.DistanceTo(predictedPos);
                                if (meleeDist > 3.5f)
                                    Character.PositionNoOffset = predictedPos;
                                else if (meleeDist > 0.25f)
                                    Character.PositionNoOffset = Character.Position + (predictedPos - Character.Position) * posAlpha;

                                if (now - _lastMeleeAnimTime > 450)
                                {
                                    _lastMeleeAnimTime = now;
                                    PlayAnimIfLoaded("melee@unarmed@streamed_core", "heavy_punch_a", 8f, -4f, 650, 48);
                                }
                            }
                            else if (IsAiming || IsShooting)
                            {
                                float aimDist = Character.Position.DistanceTo(predictedPos);
                                bool stateChanged = (IsShooting != _lastShooting) || (IsAiming != _lastAiming);

                                if (aimDist > 6.0f)
                                {
                                    Character.PositionNoOffset = predictedPos;
                                }

                                if (stateChanged || now - _lastCombatTaskTime > 160)
                                {
                                    _lastCombatTaskTime = now;

                                    if (aimDist > 0.45f)
                                    {
                                        Function.Call(Hash.TASK_GO_TO_COORD_WHILE_AIMING_AT_COORD, Character.Handle,
                                            predictedPos.X, predictedPos.Y, predictedPos.Z,
                                            AimCoords.X, AimCoords.Y, AimCoords.Z,
                                            2.0f, IsShooting ? 1 : 0, 0x3F000000, 0x40800000, 1, IsShooting ? 0 : 512, 0,
                                            (uint)FiringPattern.FullAuto);
                                    }
                                    else if (IsShooting)
                                    {
                                        Function.Call(Hash.TASK_SHOOT_AT_COORD, Character.Handle, AimCoords.X, AimCoords.Y, AimCoords.Z, 400, (uint)FiringPattern.FullAuto);
                                    }
                                    else
                                    {
                                        Character.Task.AimAt(AimCoords, 300);
                                    }
                                }
                            }
                            else if (!string.IsNullOrEmpty(AnimDict) && !string.IsNullOrEmpty(AnimName) && !IsJumping && !IsReloading && Velocity.Length() < 0.35f)
                            {
                                float idlePosAlpha = SmoothFactor(8f, dt);
                                Character.PositionNoOffset = Character.Position + (Position - Character.Position) * idlePosAlpha;
                                Character.Quaternion = Quaternion.Slerp(Character.Quaternion, Rotation, rotAlpha);
                                PlayAnimIfLoaded(AnimDict, AnimName, 8f, -8f, -1, 1);
                                _lastSyncedAnimDict = AnimDict;
                                _lastSyncedAnimName = AnimName;
                            }
                            else if (!IsJumping && !IsReloading)
                            {
                                if (!string.IsNullOrEmpty(_lastSyncedAnimDict) && !string.IsNullOrEmpty(_lastSyncedAnimName))
                                {
                                    Character.Task.ClearAnimation(_lastSyncedAnimDict, _lastSyncedAnimName);
                                    _lastSyncedAnimDict = null;
                                    _lastSyncedAnimName = null;
                                }
                                // Accurate locomotion using sender's real MoveBlendRatio + velocity prediction
                                float distance = Character.Position.DistanceTo(predictedPos);
                                bool senderMoving = MoveBlendRatio >= 0.4f || Velocity.Length() > 0.35f || IsWalking || IsRunning || IsSprinting;

                                if (distance > 6.5f)
                                {
                                    Character.PositionNoOffset = predictedPos;
                                    Character.Quaternion = Rotation;
                                    _wasMoving = false;
                                }
                                else if (senderMoving || distance > 0.35f)
                                {
                                    float blend = MoveBlendRatio;
                                    if (blend < 0.5f)
                                    {
                                        if (IsSprinting || distance > 2.4f) blend = 3.0f;
                                        else if (IsRunning || distance > 1.2f) blend = 2.0f;
                                        else blend = 1.0f;
                                    }

                                    if (now - _lastMoveTaskTime > 100 || !_wasMoving)
                                    {
                                        _lastMoveTaskTime = now;
                                        Vector3 moveTarget = predictedPos + Velocity * 0.25f;
                                        Function.Call(Hash.TASK_GO_STRAIGHT_TO_COORD, Character.Handle, moveTarget.X, moveTarget.Y, moveTarget.Z, blend, -1, Character.Heading, 0.0f);
                                    }

                                    Function.Call(Hash.SET_PED_DESIRED_MOVE_BLEND_RATIO, Character.Handle, blend);
                                    Character.Quaternion = Quaternion.Slerp(Character.Quaternion, Rotation, rotAlpha);

                                    // Gentle drift correction so ped stays synced without breaking foot animations
                                    if (distance > 0.65f)
                                    {
                                        float driftAlpha = SmoothFactor(5f, dt);
                                        Character.PositionNoOffset = Character.Position + (predictedPos - Character.Position) * driftAlpha;
                                    }

                                    _wasMoving = true;
                                }
                                else
                                {
                                    if (_wasMoving)
                                    {
                                        Character.Task.ClearAll();
                                        _wasMoving = false;
                                    }

                                    float idlePosAlpha = SmoothFactor(8f, dt);
                                    Character.PositionNoOffset = Character.Position + (Position - Character.Position) * idlePosAlpha;
                                    Character.Quaternion = Quaternion.Slerp(Character.Quaternion, Rotation, rotAlpha);
                                }
                            }
                        }
                    }

                    _lastJumping = IsJumping;
                    _lastShooting = IsShooting;
                    _lastAiming = IsAiming;
                    _lastInParachuteFreeFall = IsInParachuteFreeFall;
                    _lastRagdoll = IsRagdoll;
                    _lastStealth = IsStealth;
                    _lastReloading = IsReloading;
                    _lastClimbing = IsClimbing || IsVaulting;
                    _lastInCover = IsInCover;
                }
                _lastVehicle = IsInVehicle;
            }
            catch (Exception ex)
            {
                Notification.Show("Sync error: " + ex.Message);
                Main.Logger.WriteException("Exception in SyncPed code", ex);
            }
        }

        public static Ped GetResponsiblePed(Vehicle veh)
        {
            if (veh == null || veh.Handle == 0 || !veh.Exists()) return null;

            var driver = veh.GetPedOnSeat(GTA.VehicleSeat.Driver);
            if (driver != null) return driver;

            for (int i = 0; i < veh.PassengerCapacity; i++)
            {
                var passenger = veh.GetPedOnSeat((VehicleSeat)i);
                if (passenger != null) return passenger;
            }

            return null;
        }

        private string PedalingAnimDict()
        {
            string anim;
            switch ((VehicleHash)MainVehicle.Model.Hash)
            {
                case GTA.VehicleHash.Bmx:
                    anim = "veh@bicycle@bmx@front@base";
                    break;
                case GTA.VehicleHash.Cruiser:
                    anim = "veh@bicycle@cruiserfront@base";
                    break;
                case GTA.VehicleHash.Scorcher:
                    anim = "veh@bicycle@mountainfront@base";
                    break;
                default:
                    anim = "veh@bicycle@roadfront@base";
                    break;
            }
            return anim;
        }

        private string PedalingAnimName(bool fast)
        {
            return fast ? "fast_pedal_char" : "cruise_pedal_char";
        }

        private bool IsPedaling(bool fast)
        {
            return Function.Call<bool>(Hash.IS_ENTITY_PLAYING_ANIM, Character.Handle, PedalingAnimDict(), PedalingAnimName(fast), 3);
        }

        private void StartPedalingAnim(bool fast)
        {
            Character.Task.PlayAnimation(PedalingAnimDict(), PedalingAnimName(fast), 8.0f, -8.0f, -1, AnimationFlags.Loop | AnimationFlags.Secondary, 5.0f);
        }

        private void StopPedalingAnim(bool fast)
        {
            Character.Task.ClearAnimation(PedalingAnimDict(), PedalingAnimName(fast));
        }

        public void Clear()
        {
            try
            {
                _lastInParachuteFreeFall = false;
                _lastRagdoll = false;
                _wasMoving = false;
                _localHitIgnoreUntil = 0;

                if (Character != null && Character.Exists())
                {
                    Character.Task.ClearAllImmediately();
                    Character.Model.MarkAsNoLongerNeeded();
                    Character.Delete();
                }
                if (_mainBlip != null)
                {
                    if (_mainBlip.Exists()) _mainBlip.Delete();
                    _mainBlip = null;
                }
                var localChar = Game.Player?.Character;
                bool localInThisVeh = localChar != null && localChar.Exists() && MainVehicle != null && MainVehicle.Exists() && localChar.IsInVehicle(MainVehicle);
                if (MainVehicle != null && MainVehicle.Exists() && !localInThisVeh && Util.IsVehicleEmpty(MainVehicle))
                {
                    if (IsNpc && RemoteVehicleHandle != 0)
                    {
                        NpcVehicles.Remove(Host + ":" + RemoteVehicleHandle);
                    }
                    MainVehicle.Model.MarkAsNoLongerNeeded();
                    MainVehicle.Delete();
                }
                _appliedVehicleMods.Clear();
                if (_parachuteProp != null)
                {
                    if (_parachuteProp.Exists()) _parachuteProp.Delete();
                    _parachuteProp = null;
                }
            }
            catch (Exception ex)
            {
                Notification.Show("Clear sync error: " + ex.Message);
            }
        }
    }
}
