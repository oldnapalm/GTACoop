using System;
using System.Collections.Generic;
using GTA;
using GTA.Math;
using ProtoBuf;

namespace GTACoOp
{
    public enum PacketType
    {
        VehiclePositionData = 0,
        ChatData = 1,
        PlayerDisconnect = 2,
        PedPositionData = 3,
        NpcVehPositionData = 4,
        NpcPedPositionData = 5,
        WorldSharingStop = 6,
        DiscoveryResponse = 7,
        ConnectionRequest = 8,
        NativeCall = 9,
        NativeResponse = 10,
        PlayerKilled = 11,
        NativeTick = 12,
        NativeTickRecall = 13,
        NativeOnDisconnect = 14,
        NativeOnDisconnectRecall = 15,
        VoiceChatData = 16,
        WorldCleanUpRequest = 17,
        PluginMessage = 18,
        PlayerHit = 19,
    }

    public enum ScriptVersion // Please only increment this/add versions on changes that may break the protocol.
    {
        VERSION_UNKNOWN = 0,
        VERSION_0_6 = 1,
        VERSION_0_6_1 = 2,
        VERSION_0_7 = 3,
        VERSION_0_8_1 = 4,
        VERSION_0_9 = 5,
        VERSION_0_9_1 = 6,
        VERSION_0_9_2 = 7,
        VERSION_0_9_3 = 8,
        VERSION_0_9_4 = 9
    }

    [ProtoContract]
    public class DiscoveryResponse
    {
        [ProtoMember(1)]
        public string ServerName { get; set; }
        [ProtoMember(2)]
        public int MaxPlayers { get; set; }
        [ProtoMember(3)]
        public int PlayerCount { get; set; }
        [ProtoMember(4)]
        public bool PasswordProtected { get; set; }
        [ProtoMember(5)]
        public int Port { get; set; }
        [ProtoMember(6)]
        public string Gamemode { get; set; }
        [ProtoMember(7)]
        public ScriptVersion Version { get; set; }
    }

    [ProtoContract]
    public class ConnectionRequest
    {
        [ProtoMember(1)]
        public string Name { get; set; }

        [ProtoMember(2)]
        public string Password { get; set; }

        [ProtoMember(3)]
        public string DisplayName { get; set; }

        [ProtoMember(4)]
        public int GameVersion { get; set; }

        [ProtoMember(5)]
        public byte ScriptVersion { get; set; }
    }

    [Flags]
    public enum VehicleDataFlags
    {
        PressingHorn = 1 << 0,
        SirenActive = 1 << 1,
        LightsOn = 1 << 2,
        HighBeamsOn = 1 << 3,
        InBurnout = 1 << 4,
        EngineRunning = 1 << 5
    }

    [ProtoContract]
    public class VehicleData
    {
        [ProtoMember(1)]
        public long Id { get; set; }
        [ProtoMember(2)]
        public string Name { get; set; }
        [ProtoMember(3)]
        public int VehicleModelHash { get; set; }
        [ProtoMember(4)]
        public int PedModelHash { get; set; }
        [ProtoMember(5)]
        public int PrimaryColor { get; set; }
        [ProtoMember(6)]
        public int SecondaryColor { get; set; }
        [ProtoMember(7)]
        public LVector3 Position { get; set; }
        [ProtoMember(8)]
        public LQuaternion Quaternion { get; set; }
        [ProtoMember(9)]
        public int VehicleSeat { get; set; }
        [ProtoMember(10)]
        public int VehicleHealth { get; set; }
        [ProtoMember(11)]
        public int PlayerHealth { get; set; }
        [ProtoMember(12)]
        public float Latency { get; set; }
        [ProtoMember(13)]
        public Dictionary<int, int> VehicleMods { get; set; }
        [ProtoMember(14)]
        public float Speed { get; set; }
        [ProtoMember(15)]
        public float WheelSpeed { get; set; }
        [ProtoMember(16)]
        public float Steering { get; set; }
        [ProtoMember(17)]
        public int RadioStation { get; set; }
        [ProtoMember(18)]
        public string Plate { get; set; }
        [ProtoMember(19)]
        public LVector3 Velocity { get; set; }
        [ProtoMember(20)]
        public Dictionary<int, int> PedProps { get; set; }
        [ProtoMember(21)]
        public byte? Flag { get; set; } = 0;
        [ProtoMember(22)]
        public VehicleLandingGearState LandingGearState { get; set; }
        [ProtoMember(23)]
        public int Livery { get; set; }
        [ProtoMember(24)]
        public int VehicleHandle { get; set; }
        [ProtoMember(25)]
        public bool IsAiming { get; set; }
        [ProtoMember(26)]
        public bool IsShooting { get; set; }
        [ProtoMember(27)]
        public LVector3 AimCoords { get; set; }
        [ProtoMember(28)]
        public int WeaponHash { get; set; }
        [ProtoMember(29)]
        public bool IsDucking { get; set; }
    }

    [Flags]
    public enum PedDataFlags
    {
        IsJumping = 1 << 0,
        IsShooting = 1 << 1,
        IsAiming = 1 << 2,
        IsParachuteOpen = 1 << 3,
        IsInParachuteFreeFall = 1 << 4,
        IsFalling = 1 << 5
    }

    [Flags]
    public enum PedExtendedFlags : uint
    {
        None = 0,
        IsRagdoll = 1u << 0,
        IsDead = 1u << 1,
        IsOnFire = 1u << 2,
        IsReloading = 1u << 3,
        IsInMeleeCombat = 1u << 4,
        IsStealth = 1u << 5,
        IsInCover = 1u << 6,
        IsCoverFacingLeft = 1u << 7,
        IsSwimming = 1u << 8,
        IsSwimmingUnderWater = 1u << 9,
        IsDiving = 1u << 10,
        IsClimbing = 1u << 11,
        IsVaulting = 1u << 12,
        IsOnLadder = 1u << 13,
        IsGettingUp = 1u << 14,
        IsWalking = 1u << 15,
        IsRunning = 1u << 16,
        IsSprinting = 1u << 17,
        IsEnteringVehicle = 1u << 18,
        IsExitingVehicle = 1u << 19
    }

    [ProtoContract]
    public class PedData
    {
        [ProtoMember(1)]
        public long Id { get; set; }
        [ProtoMember(2)]
        public string Name { get; set; }
        [ProtoMember(3)]
        public int PedModelHash { get; set; }
        [ProtoMember(4)]
        public LVector3 Position { get; set; }
        [ProtoMember(5)]
        public LQuaternion Quaternion { get; set; }
        [ProtoMember(6)]
        public LVector3 AimCoords { get; set; }
        [ProtoMember(7)]
        public int WeaponHash { get; set; }
        [ProtoMember(8)]
        public int PlayerHealth { get; set; }
        [ProtoMember(9)]
        public float Latency { get; set; }
        [ProtoMember(10)]
        public Dictionary<int, int> PedProps { get; set; }
        [ProtoMember(11)]
        public byte? Flag { get; set; } = 0;
        [ProtoMember(12)]
        public LVector3 Velocity { get; set; }
        [ProtoMember(13)]
        public uint ExtendedFlag { get; set; }
        [ProtoMember(14)]
        public float MoveBlendRatio { get; set; }
        [ProtoMember(15)]
        public int Armor { get; set; }
        [ProtoMember(16)]
        public int EnteringVehicleModel { get; set; }
        [ProtoMember(17)]
        public int EnteringVehicleSeat { get; set; }
        [ProtoMember(18)]
        public LVector3 EnteringVehiclePos { get; set; }
        [ProtoMember(19)]
        public string AnimDict { get; set; }
        [ProtoMember(20)]
        public string AnimName { get; set; }
    }

    [ProtoContract]
    public class PlayerHitData
    {
        [ProtoMember(1)]
        public long TargetId { get; set; }
        [ProtoMember(2)]
        public long AttackerId { get; set; }
        [ProtoMember(3)]
        public int Damage { get; set; }
        [ProtoMember(4)]
        public LVector3 Impulse { get; set; }
        [ProtoMember(5)]
        public byte HitType { get; set; }
        [ProtoMember(6)]
        public int WeaponHash { get; set; }
        [ProtoMember(7)]
        public int RagdollDuration { get; set; }
    }

    [ProtoContract]
    public class PlayerDisconnect
    {
        [ProtoMember(1)]
        public long Id { get; set; }
    }

    [ProtoContract]
    public class LVector3
    {
        [ProtoMember(1)]
        public float X { get; set; }
        [ProtoMember(2)]
        public float Y { get; set; }
        [ProtoMember(3)]
        public float Z { get; set; }

        public Vector3 ToVector()
        {
            return new Vector3(X, Y, Z);
        }
    }

    [ProtoContract]
    public class LQuaternion
    {
        [ProtoMember(1)]
        public float X { get; set; }
        [ProtoMember(2)]
        public float Y { get; set; }
        [ProtoMember(3)]
        public float Z { get; set; }
        [ProtoMember(4)]
        public float W { get; set; }

        public Quaternion ToQuaternion()
        {
            return new Quaternion(X, Y, Z, W);
        }
    }

    public static class VectorExtensions
    {
        public static LVector3 ToLVector(this Vector3 vec)
        {
            return new LVector3()
            {
                X = vec.X,
                Y = vec.Y,
                Z = vec.Z,
            };
        }

        public static LQuaternion ToLQuaternion(this Quaternion vec)
        {
            return new LQuaternion()
            {
                X = vec.X,
                Y = vec.Y,
                Z = vec.Z,
                W = vec.W,
            };
        }
    }
}
