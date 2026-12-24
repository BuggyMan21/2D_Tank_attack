using UnityEngine;

namespace TankOne
{
    /// <summary>
    /// Single-source Art Bible palette for TANK ONE. All materials, sprites, VFX, and UI read from here.
    /// </summary>
    public static class TankPalette
    {
        public static readonly Color White = Hex("#FFFFFF");
        public static readonly Color Clear = new Color(0f, 0f, 0f, 0f);

        // Hangar & Menu
        public static readonly Color HangarBgDark = Hex("#2A0B22");
        public static readonly Color HangarWallMid = Hex("#4E163B");
        public static readonly Color HangarSpotGlow = Hex("#C92E63");
        public static readonly Color SidebarPurple = Hex("#7B0084");
        public static readonly Color SidebarStripe = Hex("#680070");
        public static readonly Color SidebarBorder = Hex("#C98CE0");
        public static readonly Color ScrimDark = new Color(0.10f, 0.02f, 0.10f, 0.78f);
        public static readonly Color CardContainer = new Color(0.84f, 0.75f, 0.88f, 0.68f);

        // Battlefield
        public static readonly Color SkyDeep = Hex("#0A0B6E");
        public static readonly Color SkyMid = Hex("#1426B5");
        public static readonly Color SkyHorizon = Hex("#1E46DE");
        public static readonly Color TerrainSoil = Hex("#9B432E");
        public static readonly Color TerrainPebble = Hex("#7C3120");
        public static readonly Color TerrainGrass = Hex("#84F200");

        // UI Accents & Buttons
        public static readonly Color AccentLime = Hex("#A8EB00");
        public static readonly Color AccentLimeDark = Hex("#77B300");
        public static readonly Color AccentGold = Hex("#FFD600");
        public static readonly Color AccentGoldDark = Hex("#D49C00");
        public static readonly Color AccentViolet = Hex("#6356DF");
        public static readonly Color RibbonViolet = Hex("#7557EB");
        public static readonly Color AccentCyan = Hex("#1BD4F5");
        public static readonly Color AccentGem = Hex("#F24AFF");
        public static readonly Color AccentOrange = Hex("#EB821E");
        public static readonly Color HealthBarBg = Hex("#5E005E");
        public static readonly Color HealthBarFill = Hex("#84F200");
        public static readonly Color HealthBarLow = Hex("#FF3D2E");
        public static readonly Color FuelBarBg = Hex("#592A1E");
        public static readonly Color FuelBarFill = Hex("#FFD600");

        // Typography
        public static readonly Color TextLight = Hex("#FFFFFF");
        public static readonly Color TextMuted = new Color(1f, 1f, 1f, 0.75f);
        public static readonly Color TextDark = Hex("#3A3D00");
        public static readonly Color TextShadow = Hex("#1A051D");

        // VFX & Projectiles
        public static readonly Color TrajectoryDot = Hex("#FFE62B");
        public static readonly Color ExplosionCore = Hex("#FFF380");
        public static readonly Color ExplosionMid = Hex("#FF7B1A");
        public static readonly Color ExplosionSmoke = Hex("#5E3A4D");
        public static readonly Color MuzzleFlash = Hex("#FFE14D");
        public static readonly Color DamagePopup = Hex("#FF4E2E");
        public static readonly Color DirectHitPopup = Hex("#FFD600");

        // Campaign & Bosses
        public static readonly Color BossCrimson = Hex("#D9164A");
        public static readonly Color BossGold = Hex("#FFB800");
        public static readonly Color LockedGray = Hex("#4B344D");
        public static readonly Color BossTankTint = Hex("#FF9E9E");

        public static readonly string[] LevelBiomeNames =
        {
            "NIGHT VALLEY",
            "DESERT CANYON",
            "TWILIGHT FOREST",
            "CYBER CITY",
            "VOLCANIC CITADEL",
            "AURORA PEAKS",
            "GOLDEN SAVANNA",
            "TOXIC WASTELAND",
            "SYNTHWAVE RIDGE",
            "ECLIPSE FORTRESS"
        };

        public static readonly Color[] LevelGrassColors =
        {
            Hex("#84F200"), // 1: Night Valley - classic lime
            Hex("#FFB833"), // 2: Desert Canyon - golden ochre
            Hex("#35F29E"), // 3: Twilight Forest - mint emerald
            Hex("#1BD4F5"), // 4: Cyber City - electric cyan
            Hex("#FF5E1A"), // 5: Volcanic Citadel - molten orange
            Hex("#74F2FF"), // 6: Aurora Peaks - glacial ice
            Hex("#A8EB00"), // 7: Golden Savanna - sunlit grass
            Hex("#B6FF3B"), // 8: Toxic Wasteland - acid lime
            Hex("#FF4DD2"), // 9: Synthwave Ridge - neon magenta
            Hex("#FFD600")  // 10: Eclipse Fortress - solar gold
        };

        public static readonly Color[] LevelSoilTints =
        {
            Hex("#FFFFFF"), // 1: Classic terracotta
            Hex("#E6B88A"), // 2: Warm sandstone
            Hex("#7A9E84"), // 3: Mossy earth
            Hex("#6D6E96"), // 4: Cyber slate
            Hex("#8A5454"), // 5: Volcanic basalt
            Hex("#88A6C9"), // 6: Frost stone
            Hex("#D99A6C"), // 7: Savanna clay
            Hex("#8E9170"), // 8: Ash waste
            Hex("#7C5A8C"), // 9: Synth plum rock
            Hex("#74688A")  // 10: Obsidian rock
        };

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var c) ? c : new Color(1f, 0f, 1f, 1f);
        }
    }
}
