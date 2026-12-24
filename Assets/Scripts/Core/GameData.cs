using System;
using System.Collections.Generic;
using UnityEngine;

namespace TankOne
{
    public enum GameMode
    {
        VsComputer,
        VsFriend
    }

    public enum GameState
    {
        Title,
        LevelSelect,
        TankSelect,
        Upgrade,
        Playing,
        Paused,
        Ended
    }

    [Serializable]
    public class LevelDefinition
    {
        public int LevelNumber;
        public int Chapter;
        public bool IsBoss;
        public int EnemyTankIndex;
        public string EnemyTitle;
        public string BiomeName;
        public int EnemyHp;
        public float EnemyPowerMultiplier;
        public float AimJitterDeg;
        public int RewardCoins;
        public int RewardGems;
    }

    [Serializable]
    public class TankDefinition
    {
        public string Id;
        public string DisplayName;
        public int BaseHp;
        public float BaseSpeed;
        public float BasePowerMultiplier;
        public int UnlockCostCoins;
        public string Tagline;
    }

    [Serializable]
    public class WeaponDefinition
    {
        public string Id;
        public string DisplayName;
        public int BaseDamage;
        public float BlastRadius;
        public float CraterDepth;
        public int ProjectileCount;
        public float SpreadAngleDeg;
        public bool IsCluster;
        public bool IsAirStrike;
        public int StartingAmmo; // -1 = unlimited
        public string IconResourceName;
    }

    /// <summary>
    /// Persistent progression, tank catalog, weapon arsenal, and user preferences.
    /// </summary>
    public static class GameData
    {
        private const string PrefCoins = "TankOne_Coins";
        private const string PrefGems = "TankOne_Gems";
        private const string PrefUnlockedPrefix = "TankOne_Unlocked_";
        private const string PrefSpeedPrefix = "TankOne_SpeedLvl_";
        private const string PrefPowerPrefix = "TankOne_PowerLvl_";
        private const string PrefMusicVol = "TankOne_MusicVol";
        private const string PrefSfxVol = "TankOne_SfxVol";
        private const string PrefScreenShake = "TankOne_Shake";
        private const string PrefUnlockedLevel = "TankOne_UnlockedLevel";
        private const string PrefInit = "TankOne_Initialized_v1";

        public static int SelectedLevel { get; set; } = 1;

        public static readonly List<TankDefinition> Tanks = new List<TankDefinition>
        {
            new TankDefinition
            {
                Id = "Abrams",
                DisplayName = "ABRAMS",
                BaseHp = 1050,
                BaseSpeed = 4.2f,
                BasePowerMultiplier = 1.0f,
                UnlockCostCoins = 0,
                Tagline = "Twin-cannon all-rounder"
            },
            new TankDefinition
            {
                Id = "Blazer",
                DisplayName = "BLAZER",
                BaseHp = 950,
                BaseSpeed = 5.0f,
                BasePowerMultiplier = 1.05f,
                UnlockCostCoins = 30,
                Tagline = "Fast agile striker"
            },
            new TankDefinition
            {
                Id = "Buratino",
                DisplayName = "BURATINO",
                BaseHp = 1100,
                BaseSpeed = 3.8f,
                BasePowerMultiplier = 1.12f,
                UnlockCostCoins = 40,
                Tagline = "Heavy armored artillery"
            },
            new TankDefinition
            {
                Id = "Coalition",
                DisplayName = "COALITION",
                BaseHp = 800,
                BaseSpeed = 4.4f,
                BasePowerMultiplier = 1.25f,
                UnlockCostCoins = 50,
                Tagline = "High-velocity twin railgun"
            },
            new TankDefinition
            {
                Id = "Titan",
                DisplayName = "TITAN",
                BaseHp = 1250,
                BaseSpeed = 3.4f,
                BasePowerMultiplier = 1.18f,
                UnlockCostCoins = 80,
                Tagline = "Siege juggernaut"
            }
        };

        public static readonly List<WeaponDefinition> Weapons = new List<WeaponDefinition>
        {
            new WeaponDefinition
            {
                Id = "Standard",
                DisplayName = "SHELL",
                BaseDamage = 210,
                BlastRadius = 1.35f,
                CraterDepth = 0.85f,
                ProjectileCount = 1,
                SpreadAngleDeg = 0f,
                StartingAmmo = -1,
                IconResourceName = "Wep_Standard"
            },
            new WeaponDefinition
            {
                Id = "Triple",
                DisplayName = "TRIPLE",
                BaseDamage = 110,
                BlastRadius = 1.05f,
                CraterDepth = 0.65f,
                ProjectileCount = 3,
                SpreadAngleDeg = 7.5f,
                StartingAmmo = 3,
                IconResourceName = "Wep_Triple"
            },
            new WeaponDefinition
            {
                Id = "Heavy",
                DisplayName = "MEGA",
                BaseDamage = 340,
                BlastRadius = 2.0f,
                CraterDepth = 1.35f,
                ProjectileCount = 1,
                SpreadAngleDeg = 0f,
                StartingAmmo = 2,
                IconResourceName = "Wep_Heavy"
            },
            new WeaponDefinition
            {
                Id = "Cluster",
                DisplayName = "CLUSTER",
                BaseDamage = 125,
                BlastRadius = 1.15f,
                CraterDepth = 0.7f,
                ProjectileCount = 1,
                IsCluster = true,
                StartingAmmo = 2,
                IconResourceName = "Wep_Cluster"
            },
            new WeaponDefinition
            {
                Id = "AirStrike",
                DisplayName = "BARRAGE",
                BaseDamage = 135,
                BlastRadius = 1.2f,
                CraterDepth = 0.75f,
                ProjectileCount = 1,
                IsAirStrike = true,
                StartingAmmo = 1,
                IconResourceName = "Wep_AirStrike"
            }
        };

        public static void EnsureInitialized()
        {
            if (PlayerPrefs.GetInt(PrefInit, 0) == 1) return;
            PlayerPrefs.SetInt(PrefInit, 1);
            PlayerPrefs.SetInt(PrefCoins, 150);
            PlayerPrefs.SetInt(PrefGems, 35);
            PlayerPrefs.SetInt(PrefUnlockedPrefix + "Abrams", 1);
            PlayerPrefs.SetInt(PrefSpeedPrefix + "Abrams", 1);
            PlayerPrefs.SetInt(PrefPowerPrefix + "Abrams", 1);
            PlayerPrefs.SetFloat(PrefMusicVol, 0.65f);
            PlayerPrefs.SetFloat(PrefSfxVol, 0.85f);
            PlayerPrefs.SetInt(PrefScreenShake, 1);
            PlayerPrefs.SetInt(PrefUnlockedLevel, 1);
            PlayerPrefs.Save();
        }

        public static int UnlockedLevel
        {
            get { EnsureInitialized(); return Mathf.Max(1, PlayerPrefs.GetInt(PrefUnlockedLevel, 1)); }
            set { EnsureInitialized(); PlayerPrefs.SetInt(PrefUnlockedLevel, Mathf.Max(1, value)); PlayerPrefs.Save(); }
        }

        public static bool IsBossLevel(int levelNumber) => levelNumber >= 5 && levelNumber % 5 == 0;

        public static void MarkLevelCleared(int levelNumber)
        {
            if (levelNumber >= UnlockedLevel)
            {
                UnlockedLevel = levelNumber + 1;
            }
        }

        public static LevelDefinition GetLevel(int levelNumber)
        {
            levelNumber = Mathf.Max(1, levelNumber);
            int chapter = ((levelNumber - 1) / 5) + 1;
            bool isBoss = IsBossLevel(levelNumber);

            int enemyIdx;
            if (isBoss)
            {
                // Rotate heavyweight boss chassis every 5 levels (Titan, Coalition, Buratino, Blazer, Abrams)
                int[] bossCycle = { 4, 3, 2, 1, 0 };
                enemyIdx = bossCycle[((levelNumber / 5) - 1) % bossCycle.Length];
            }
            else
            {
                enemyIdx = (levelNumber - 1) % Tanks.Count;
            }

            var baseTank = Tanks[enemyIdx];
            float hpScale = 1f + (levelNumber - 1) * 0.12f;
            int enemyHp = Mathf.RoundToInt(baseTank.BaseHp * hpScale * (isBoss ? 2.15f : 1f));
            float powerMult = baseTank.BasePowerMultiplier * (1f + (levelNumber - 1) * 0.055f) * (isBoss ? 1.22f : 1f);
            float jitter = Mathf.Max(isBoss ? 1.0f : 1.5f, 4.4f - levelNumber * 0.25f - (isBoss ? 0.8f : 0f));

            string title = isBoss
                ? $"BOSS {baseTank.DisplayName}"
                : $"{baseTank.DisplayName} LV.{levelNumber}";

            int coins = isBoss ? (120 + levelNumber * 15) : (45 + levelNumber * 8);
            int gems = isBoss ? (20 + levelNumber * 3) : (5 + levelNumber);

            return new LevelDefinition
            {
                LevelNumber = levelNumber,
                Chapter = chapter,
                IsBoss = isBoss,
                EnemyTankIndex = enemyIdx,
                EnemyTitle = title,
                BiomeName = TankPalette.LevelBiomeNames[(levelNumber - 1) % TankPalette.LevelBiomeNames.Length],
                EnemyHp = enemyHp,
                EnemyPowerMultiplier = powerMult,
                AimJitterDeg = jitter,
                RewardCoins = coins,
                RewardGems = gems
            };
        }

        public static void ResetAll()
        {
            PlayerPrefs.DeleteAll();
            EnsureInitialized();
        }

        public static int Coins
        {
            get { EnsureInitialized(); return PlayerPrefs.GetInt(PrefCoins, 150); }
            set { EnsureInitialized(); PlayerPrefs.SetInt(PrefCoins, Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int Gems
        {
            get { EnsureInitialized(); return PlayerPrefs.GetInt(PrefGems, 35); }
            set { EnsureInitialized(); PlayerPrefs.SetInt(PrefGems, Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static float MusicVolume
        {
            get { EnsureInitialized(); return PlayerPrefs.GetFloat(PrefMusicVol, 0.65f); }
            set { EnsureInitialized(); PlayerPrefs.SetFloat(PrefMusicVol, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static float SfxVolume
        {
            get { EnsureInitialized(); return PlayerPrefs.GetFloat(PrefSfxVol, 0.85f); }
            set { EnsureInitialized(); PlayerPrefs.SetFloat(PrefSfxVol, Mathf.Clamp01(value)); PlayerPrefs.Save(); }
        }

        public static bool ScreenShakeEnabled
        {
            get { EnsureInitialized(); return PlayerPrefs.GetInt(PrefScreenShake, 1) == 1; }
            set { EnsureInitialized(); PlayerPrefs.SetInt(PrefScreenShake, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool IsTankUnlocked(string tankId)
        {
            EnsureInitialized();
            if (tankId == "Abrams") return true;
            return PlayerPrefs.GetInt(PrefUnlockedPrefix + tankId, 0) == 1;
        }

        public static bool TryUnlockTank(TankDefinition tank)
        {
            if (IsTankUnlocked(tank.Id)) return true;
            if (Coins < tank.UnlockCostCoins) return false;
            Coins -= tank.UnlockCostCoins;
            PlayerPrefs.SetInt(PrefUnlockedPrefix + tank.Id, 1);
            PlayerPrefs.SetInt(PrefSpeedPrefix + tank.Id, 1);
            PlayerPrefs.SetInt(PrefPowerPrefix + tank.Id, 1);
            PlayerPrefs.Save();
            return true;
        }

        public static int GetSpeedLevel(string tankId)
        {
            EnsureInitialized();
            return Mathf.Max(1, PlayerPrefs.GetInt(PrefSpeedPrefix + tankId, 1));
        }

        public static int GetPowerLevel(string tankId)
        {
            EnsureInitialized();
            return Mathf.Max(1, PlayerPrefs.GetInt(PrefPowerPrefix + tankId, 1));
        }

        public static int GetSpeedUpgradeCostCoins(string tankId)
        {
            int lvl = GetSpeedLevel(tankId);
            return 100 * lvl;
        }

        public static int GetPowerUpgradeCostGems(string tankId)
        {
            int lvl = GetPowerLevel(tankId);
            return 5 * lvl;
        }

        public static int GetSpeedMultiplierDisplay(int level) => 1 + level; // x2 at lvl 1 -> next x4 etc. matching screenshot
        public static int GetPowerMultiplierDisplay(int level) => level * 2; // x2, x4, x6...

        public static bool TryUpgradeSpeed(string tankId)
        {
            int lvl = GetSpeedLevel(tankId);
            if (lvl >= 5) return false;
            int cost = GetSpeedUpgradeCostCoins(tankId);
            if (Coins < cost) return false;
            Coins -= cost;
            PlayerPrefs.SetInt(PrefSpeedPrefix + tankId, lvl + 1);
            PlayerPrefs.Save();
            return true;
        }

        public static bool TryUpgradePower(string tankId)
        {
            int lvl = GetPowerLevel(tankId);
            if (lvl >= 5) return false;
            int cost = GetPowerUpgradeCostGems(tankId);
            if (Gems < cost) return false;
            Gems -= cost;
            PlayerPrefs.SetInt(PrefPowerPrefix + tankId, lvl + 1);
            PlayerPrefs.Save();
            return true;
        }

        public static float GetEffectiveSpeed(TankDefinition tank)
        {
            int lvl = GetSpeedLevel(tank.Id);
            return tank.BaseSpeed * (1f + (lvl - 1) * 0.22f);
        }

        public static float GetEffectivePowerMultiplier(TankDefinition tank)
        {
            int lvl = GetPowerLevel(tank.Id);
            return tank.BasePowerMultiplier * (1f + (lvl - 1) * 0.18f);
        }

        public static TankDefinition GetTankById(string id)
        {
            foreach (var t in Tanks)
            {
                if (t.Id == id) return t;
            }
            return Tanks[0];
        }
    }
}
