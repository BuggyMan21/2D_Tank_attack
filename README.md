# Tank One

A turn-based 2D artillery tank game built in Unity for Android and desktop. Pick a tank, line up your arc across destructible hills, and blow craters under your opponent before they do the same to you.

![Tank One Title Screen](Screenshots/v2_title.png)

## What's in the Game

- **Two Game Modes**
  - **VS Computer:** Progress through chapter-based campaign levels (5 levels per chapter) with escalating AI accuracy, boss battles every 5th level, and 10 rotating biomes (*Night Valley*, *Desert Canyon*, *Twilight Forest*, *Cyber City*, *Volcanic Citadel*, and more).
  - **VS Friend:** Local pass-and-play 2-player matches on the same screen.
- **5 Unlockable & Upgradable Tanks:** Start with **Abrams** and spend earned coins and gems to unlock **Blazer**, **Buratino**, **Coalition**, and **Titan**, then upgrade their **Speed** and **Power** (up to Lv. 5).
- **5 Weapons:**
  - **Shell** — Standard unlimited round
  - **Triple** — 3-shot spread volley
  - **Mega** — Heavy high-damage shell that carves deep craters
  - **Cluster** — Splits mid-flight into sub-munitions
  - **Barrage** — Calls down an aerial strike
- **Deformable 2D Terrain:** Every blast carves real-time craters into the hills (`EdgeCollider2D` + procedural mesh), dropping tanks into the pits they're standing on.

<p align="center">
  <img src="Screenshots/v2_battle_aim.png" width="48%" alt="Battle Gameplay" />
  <img src="Screenshots/02_tankselect.png" width="48%" alt="Tank Select Hangar" />
</p>

## Controls

The game supports both touch controls (Android) and keyboard/mouse (Editor & Desktop):

| Action | Touch (Android) | Keyboard / Mouse |
|---|---|---|
| **Move Tank** | Left virtual joystick (uses turn fuel) | `A` / `D` or `←` / `→` |
| **Aim Angle & Power** | Right aim joystick or drag directly on the battlefield | `W` / `S` or `↑` / `↓` (angle), `Q` / `E` (power) |
| **Switch Weapon** | Weapon swap button | `Tab` |
| **Fire** | `FIRE!` button | `Space` or `Enter` |

## Tech Stack & Project Structure

Built with **Unity 6 (`6000.6.7f1`)** using Universal Render Pipeline (URP), the new Input System, Cinemachine, and TextMeshPro.

```text
Assets/
├── Art/                  # Tank sprites, weapon icons, UI panels, and 10 battle backgrounds
├── Scenes/
│   └── SampleScene.unity # Main game scene (generated/wired by TankOneBuilder)
├── Scripts/
│   ├── Audio/            # SoundManager (procedural/SFX & music volume controls)
│   ├── Battle/           # BattleManager, TankController, DeformableTerrain, Projectile, AIController, CameraRigController
│   ├── Core/             # GameData (tanks, weapons, campaign levels, PlayerPrefs saves), TankPalette, Ease
│   ├── Editor/           # TankOneBuilder (scene builder + Android APK build pipeline)
│   ├── UI/               # GameShellUI, VirtualJoystick
│   └── VFX/              # VfxManager (explosions, smoke, muzzle flashes, damage popups)
└── Settings/             # URP mobile/PC pipeline & renderer assets
```

## Opening & Building the Project

1. Clone the repository:
   ```bash
   git clone https://github.com/BuggyMan21/2D_Tank_attack.git
   ```
2. Open the folder in **Unity 6000.6.7f1** (with the **Android Build Support**, SDK/NDK, and OpenJDK modules installed if building for mobile).
3. Open `Assets/Scenes/SampleScene.unity` and press **Play** to test in the Editor.
   - If you ever want to regenerate the scene and UI wiring from code, run **TankOne > Build Complete Game Scene** from the top menu bar.

### Building the Android APK

From the Unity menu bar, select **TankOne > Build Android APK** (or call `TankOne.Editor.TankOneBuilder.PerformAndroidBuild` in batch mode). It outputs `Builds/TankOne.apk` with:

- **Architectures:** Universal APK (`ARMv7` + `ARM64`)
- **Graphics API:** OpenGL ES 3
- **Application Entry:** `UnityPlayerActivity` (`Activity`)
- **Android SDK:** Min API 26 (Android 8.0) / Target API 34 (Android 14)

## Saving & Progress

Coins, gems, unlocked tanks, upgrades, campaign progress, and audio/shake settings are stored locally via `PlayerPrefs` (`GameData.cs`). To reset your save in the Editor, clear PlayerPrefs or call `GameData.ResetAll()`.
