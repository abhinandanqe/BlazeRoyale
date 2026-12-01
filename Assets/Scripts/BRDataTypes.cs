using System;
using UnityEngine;

namespace BlazeRoyale
{
    public enum WeaponType
    {
        AssaultRifle,
        Shotgun,
        Sniper
    }

    public enum LootType
    {
        Weapon,
        Medkit,
        Armor,
        GlooWall,
        Ammo
    }

    public enum GameState
    {
        Lobby,
        ParachuteDrop,
        Playing,
        Victory,
        Defeat
    }

    [Serializable]
    public struct WeaponStats
    {
        public WeaponType type;
        public string displayName;
        public float damage;
        public float headshotMultiplier;
        public float fireInterval;
        public float range;
        public float spreadAngle;
        public int pellets;
        public int magSize;
        public int maxReserve;
        public float reloadTime;
        public float adsFov;
        public Color accentColor;

        public static WeaponStats GetPreset(WeaponType type)
        {
            switch (type)
            {
                case WeaponType.Shotgun:
                    return new WeaponStats
                    {
                        type = WeaponType.Shotgun,
                        displayName = "M1887 FURY",
                        damage = 22f,
                        headshotMultiplier = 1.8f,
                        fireInterval = 0.72f,
                        range = 28f,
                        spreadAngle = 6.2f,
                        pellets = 7,
                        magSize = 6,
                        maxReserve = 42,
                        reloadTime = 1.6f,
                        adsFov = 50f,
                        accentColor = new Color(1f, 0.45f, 0.12f)
                    };
                case WeaponType.Sniper:
                    return new WeaponStats
                    {
                        type = WeaponType.Sniper,
                        displayName = "AWM APEX",
                        damage = 95f,
                        headshotMultiplier = 2.5f,
                        fireInterval = 1.25f,
                        range = 180f,
                        spreadAngle = 0.15f,
                        pellets = 1,
                        magSize = 5,
                        maxReserve = 30,
                        reloadTime = 2.0f,
                        adsFov = 24f,
                        accentColor = new Color(0.2f, 0.95f, 0.65f)
                    };
                default:
                    return new WeaponStats
                    {
                        type = WeaponType.AssaultRifle,
                        displayName = "M4 BLAZE",
                        damage = 26f,
                        headshotMultiplier = 2.2f,
                        fireInterval = 0.115f,
                        range = 115f,
                        spreadAngle = 1.6f,
                        pellets = 1,
                        magSize = 30,
                        maxReserve = 180,
                        reloadTime = 1.55f,
                        adsFov = 40f,
                        accentColor = new Color(0.15f, 0.78f, 1f)
                    };
            }
        }
    }

    public class WeaponInstance
    {
        public WeaponStats stats;
        public int magAmmo;
        public int reserveAmmo;

        public WeaponInstance(WeaponType type)
        {
            stats = WeaponStats.GetPreset(type);
            magAmmo = stats.magSize;
            reserveAmmo = stats.magSize * 3;
        }
    }

    public interface IDamageable
    {
        bool IsAlive { get; }
        Transform AimTarget { get; }
        void TakeDamage(float amount, bool isHeadshot, string attackerName, Vector3 hitPoint);
    }
}