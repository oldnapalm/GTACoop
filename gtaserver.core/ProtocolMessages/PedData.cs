using System;
using System.Collections.Generic;
using ProtoBuf;

namespace GTAServer.ProtocolMessages
{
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
        public Vector3 Position { get; set; }
        [ProtoMember(5)]
        public Quaternion Quaternion { get; set; }
        [ProtoMember(6)]
        public Vector3 AimCoords { get; set; }
        [ProtoMember(7)]
        public int WeaponHash { get; set; }
        [ProtoMember(8)]
        public int PlayerHealth { get; set; }
        [ProtoMember(9)]
        public float Latency { get; set; }
        [ProtoMember(10)]
        public Dictionary<int, int> PedProps { get; set; }
        [ProtoMember(11)]
        public byte? Flag { get; set; }
        [ProtoMember(12)]
        public Vector3 Velocity { get; set; }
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
        public Vector3 EnteringVehiclePos { get; set; }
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
        public Vector3 Impulse { get; set; }
        [ProtoMember(5)]
        public byte HitType { get; set; } // 0 = Weapon, 1 = VehicleRam, 2 = Melee
        [ProtoMember(6)]
        public int WeaponHash { get; set; }
        [ProtoMember(7)]
        public int RagdollDuration { get; set; }
    }
}
