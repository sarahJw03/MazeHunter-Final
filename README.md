# Maze Hunter

Welcome, This document provides essential information about the game, including how to play, game mechanics, controls, and additional notes.

---

### Team
- **Game Name**: Maze Hunter
- **Participants**:
  -
  -
  -

---

### Table of Contents
1. [Game Overview](#game-overview)
2. [Credits](#credits)
3. [How to Play](#how-to-play)
4. [Controls](#controls)
5. [Objectives & Goals](#objectives--goals)
6. [Game Mechanics & Features](#game-mechanics--features)
7. [System Requirements](#system-requirements)
8. [Known Issues & Troubleshooting](#known-issues--troubleshooting)
9. [Additional Notes](#additional-notes)
10. [Media](#media)

---

## Game Overview
- **Genre**: Top-down 3D maze, stealth and action
- **Platform**: Windows (built with Unity 6000.6.10f1, Universal Render Pipeline)
- **Team**:

Maze Hunter puts the player inside three mazes that grow larger and more dangerous. Every maze hides keys, and the exit door only opens when all of them are collected. Hunters patrol the corridors with Unity NavMesh AI: they walk their routes, notice the player, chase, search the last place they saw the player and give up when the player escapes. Coins are scattered everywhere and are saved between levels. The player spends them on four special abilities (Speed Boost, Extra Life, Freeze Enemies, Eliminate Enemy) and decides when to use each one, because every ability needs time to recharge.

---

## Credits
All assets were created for this project inside Unity. No Asset Store packages or third-party files are used. The editor tool in `Assets/MazeHunter/Editor/MazeHunterBuilder*.cs` generates them from code.

| Asset type | Assets | Source |
|---|---|---|
| 3D models | Player, enemy, key, coin, exit door and maze, built from Unity primitives (`Assets/MazeHunter/Prefabs`) | Made for this project |
| Materials | Floor (one per level), wall, player, visor, enemy, enemy eyes, key, coin, door, door frame, exit pad, particle (`Art/Materials`) | Made for this project |
| Textures and icons | Floor tile, soft particle, 4 ability icons, coin, key, heart, lock, circle, rounded panel (`Art/Textures`, `Art/Icons`) | Drawn by code for this project |
| Sound effects | Coin, key, door, hit, unlock, speed boost, extra life, freeze, eliminate, denied, UI click, UI hover, level complete, game over, victory (`Audio`) | Synthesised by code for this project |
| Music | 16-second background loop (`Audio/Music.wav`) | Synthesised by code for this project |
| Audio Mixer | `MazeHunterMixer` with Music and SFX groups and exposed volumes | Made for this project |
| Animations | Player Idle/Run, Enemy Patrol/Chase/Frozen, Door Closed/Open, Coin Spin, Key Float with five Animator Controllers (`Animations`) | Made for this project |
| Particle effects | Coin pickup, key pickup, enemy eliminated, speed trail | Made for this project |
| Post processing | Bloom and vignette volume profile (`Data/PostProcessing.asset`) | Made for this project |
| Font | Liberation Sans SDF | TextMesh Pro default font, SIL Open Font License |

---

## How to Play
1. **Starting the Game**: Run `MazeHunter.exe` from the Windows build, or open the project in Unity 6000.6.10f1, open `Assets/MazeHunter/Scenes/MainMenu.unity` and press Play. In the main menu press **Start Game**. **How to Play** explains the rules, **Settings** changes the volumes and full screen, **Credits** shows the credits and **Exit Game** closes the game.
2. **Gameplay Basics**: Move through the maze, pick up every key and as many coins as you can, and stay out of sight of the hunters. Open the shop with **B** to unlock abilities with coins and use them with **1-4**. When all keys are collected the exit door sinks into the floor: walk through it onto the green pad.
3. **Levels/Stages**: There are three levels in three scenes (`Level1`, `Level2`, `Level3`). After each level a Level Complete window offers Next Level, Play Level Again, Main Menu or Exit Game. Finishing Level 3 shows the You Win window.

| | Level 1 | Level 2 | Level 3 |
|---|---|---|---|
| Maze size (cells) | 6 x 6 | 8 x 8 | 10 x 10 |
| Keys | 3 | 4 | 5 |
| Coins | 25 | 35 | 45 |
| Enemies | 2 | 4 | 6 |
| Enemy patrol / chase speed | 2.0 / 3.6 | 2.6 / 4.6 | 3.2 / 5.4 |
| Sight range / hearing range (m) | 6 / 0 | 8 / 2.5 | 10 / 4 |
| Gives up the chase after | 1.5 s | 2.5 s | 3.5 s |

The player runs at 6 m/s. In Level 1 enemies are slow, their patrol routes stay far from the start, and they are easy to escape, which teaches the controls. In Level 3 enemies are almost as fast as the player, notice the player through walls and keep searching longer, so the abilities have to be used strategically. Together the three levels contain 105 coins, enough to unlock all four abilities (100 coins) if the player explores well. The mazes are sized for roughly 2-4 minutes each, so a full playthrough takes about 6-12 minutes depending on how many coins the player collects.

The mazes are generated once by the editor tool with a fixed seed per level (recursive backtracker algorithm, then some dead ends are opened so there are loops for escaping enemies) and saved as normal scenes, so every player gets the same three levels.

---

## Controls
| Key | Action |
|---|---|
| W A S D / Arrow keys | Move |
| 1, 2, 3, 4 | Use ability (Speed Boost, Extra Life, Freeze Enemies, Eliminate Enemy) |
| B or Tab | Open / close the ability shop (the game pauses) |
| Esc or P | Pause menu |
| F1 | Cheat Manager (Unity Editor and Development Build only) |
| Mouse | Menus and buttons |

The same controls are shown in the game on the **How to Play** screen and in the top right corner of the HUD.

---

## Objectives & Goals
- **Main Objective**: Collect all the keys in each maze, open the exit door and escape all three levels.
- **Secondary Goals**: Collect coins to unlock the four abilities, and use them well enough to survive Level 3 without being caught.
- **Win condition**: Reach the exit of Level 3 (You Win window).
- **Lose condition**: An enemy touches the player when no lives are left (Game Over window). Each touch costs one life; the player starts every level with 1 life and can hold up to 3 with the Extra Life ability.

---

## Game Mechanics & Features

### The 5 gameplay mechanics
1. **Player movement and maze navigation** (`PlayerController`)
   The player moves with a `CharacterController`, so it slides along walls instead of passing through them. The model turns smoothly toward the direction of movement, and an Animator switches between Idle and Run. A smooth top-down camera (`CameraFollow`) follows the player and shakes when the player is hit.

2. **Keys and exit door** (`KeyPickup`, `LevelManager`, `ExitDoor`, `ExitTrigger`)
   `LevelManager` counts the keys placed in the scene when the level starts. Every key picked up raises an event that updates the HUD. When the last key is collected, the door's Animator plays the Open animation and its blocking collider is switched off. Only then does the exit trigger behind the door finish the level.

3. **Enemies with NavMesh AI** (`EnemyAI`)
   Every enemy is a `NavMeshAgent` controlled by a small state machine:
   * **Patrol**: walks between its own waypoints.
   * **Chase**: the enemy sees the player (raycast against the Walls layer, so walls block its view) or hears the player at close range. It turns bright red and runs after the player.
   * **Search**: the enemy lost sight of the player, walks to the last known position, looks around, then returns to patrol.
   * **Frozen**: stopped by the Freeze Enemies ability. Frozen enemies are harmless.
   Touching the player costs a life (`PlayerHealth`).

4. **Coins saved between levels** (`CoinPickup`, `GameData`)
   Coins are stored with `PlayerPrefs`, shown in the HUD and kept from level to level. When a level starts, `GameData` saves a snapshot of the coins and abilities. Restart and Try Again go back to that snapshot, so the player cannot collect the same coins twice by restarting. Start Game in the main menu begins a new run with 0 coins.

5. **Unlocking and activating special abilities** (`AbilitySystem`, `AbilityDefinition`, `ShopUI`)
   In the shop (B) the player spends coins to unlock abilities. Unlocks are saved and stay for the next levels. Abilities never run by themselves: the player presses 1-4 to use them, and each one then has a cooldown shown as a radial timer on its HUD icon.

   | Ability | Cost | Effect | Cooldown |
   |---|---|---|---|
   | Speed Boost | 10 | 60% faster for 5 s | 12 s |
   | Extra Life | 20 | +1 life (maximum 3) | 45 s |
   | Freeze Enemies | 30 | All enemies stop for 5 s and cannot hurt the player | 25 s |
   | Eliminate Enemy | 40 | Destroys the closest enemy within 6 m | 35 s |

   If an ability cannot be used (no enemy in range, lives already at maximum) no cooldown is spent and a message explains why.

### Menus, UI and HUD
* **Main Menu** scene: Start Game, How to Play, Settings, Credits, Exit Game.
* **HUD**: coins, keys (collected / required), lives, level number, objective text, four ability icons (lock and price while locked, hotkey number, radial cooldown, glow while active), pop-up messages and control hints.
* **Pause menu** (Esc): Resume, Restart, Settings, Exit to Main Menu. The game is paused with `Time.timeScale = 0`.
* **Ability Shop** (B): the four abilities with icon, description, price and Unlock button.
* **Level Complete**: Next Level, Play Level Again, Main Menu, Exit Game.
* **Game Over**: Try Again, Main Menu, Exit Game.
* **You Win** (after Level 3): Play Again, Main Menu, Exit Game.
* **Settings** (main menu and pause menu): music volume, effects volume, full screen. Values are saved with `PlayerPrefs`.

All canvases use *Scale With Screen Size* (reference 1920 x 1080), so the layout keeps its proportions on any resolution. Every button grows slightly on hover and plays hover and click sounds (`UIButtonFeedback`). Scene changes fade to black and back (`SceneLoader`).

### Cheat Manager (bonus)
Press **F1** in the Editor or in a Development Build to open the cheat window: +50 coins, unlock all abilities, no ability cooldowns, invincibility, collect all keys, teleport to the exit door, freeze all enemies, +1 life, skip level, lose (Game Over), reset saved data. The whole `CheatManager.cs` file is wrapped in `#if UNITY_EDITOR || DEVELOPMENT_BUILD`, so it does not exist in a normal release build. The manager creates itself with `RuntimeInitializeOnLoadMethod`, so no scene contains a reference to it and a release build has no missing scripts.

### AI (bonus)
The enemies use the Unity **AI Navigation** package: each level has a `NavMeshSurface` baked from the maze, and every enemy is a `NavMeshAgent` with the Patrol, Chase, Search and Frozen state machine described in mechanic 3. Sight is a raycast against the Walls layer, so enemies cannot see through walls, while hearing (Levels 2 and 3) lets them notice a player who is very close even behind a wall.

### Scripts and systems
```
Assets/MazeHunter/Scripts
  Core/       GameData, GameInput, LevelManager, SceneLoader, SystemsBootstrap,
              AudioManager, SoundLibrary, CameraFollow, GameState, SceneNames
  Player/     PlayerController, PlayerHealth
  Enemies/    EnemyAI
  Pickups/    Pickup (base class), CoinPickup, KeyPickup, ExitDoor, ExitTrigger
  Abilities/  AbilityDefinition (ScriptableObject), AbilitySystem
  UI/         HUDController, AbilitySlotUI, GameplayMenus, ShopUI,
              MainMenuController, SettingsPanel, UIButtonFeedback
  Cheats/     CheatManager (Editor / Development Build only)
Assets/MazeHunter/Editor
  MazeHunterBuilder*.cs  (editor tool that generates assets, prefabs and scenes)
```

* **LevelManager** is the referee of a level. It owns the game state (`Playing`, `Paused`, `LevelComplete`, `GameOver`, `Victory`), counts keys, opens the door and changes `Time.timeScale`. It raises C# events (`KeysChanged`, `StateChanged`, `MessageShown`) that the HUD and menus listen to, so no UI script searches the scene every frame.
* **GameData** is a static class that wraps every `PlayerPrefs` key: coins, unlocked abilities (stored as a bit mask), level-start snapshots and settings.
* **SceneLoader** loads scenes asynchronously behind a fade. **SystemsBootstrap** instantiates the `MazeHunterSystems` prefab (SceneLoader + AudioManager) once with `DontDestroyOnLoad` before the first scene loads, so there is never a duplicate manager after returning to the menu or restarting.
* **AudioManager** plays music and effects through the Audio Mixer groups. Sound effects use a fixed set of eight reused `AudioSource` components, so no objects are created while playing. Volumes from Settings are converted to decibels and applied to the mixer's exposed parameters.
* **GameInput** is the only script that reads the keyboard (new Input System, with a fallback to the old Input Manager).
* **EnemyAI** is described in mechanic 3. Its static `Active` list is how the Freeze and Eliminate abilities find enemies.
* **Pickup** is an abstract base class: it handles the trigger, sound, particle effect and disabling. `CoinPickup` and `KeyPickup` only define what happens when collected.
* **AbilityDefinition** assets hold the numbers for each ability (cost, cooldown, duration, power, icon), so balancing does not require code changes.
* Particle effects destroy themselves when finished (`stopAction = Destroy`), enemies are destroyed only by Eliminate Enemy, and pickups are disabled, so the number of objects never grows during play.

### Unity concepts used
Scenes and Build Settings, prefabs, ScriptableObjects, `CharacterController`, colliders and triggers, layers and raycasts, NavMesh (AI Navigation `NavMeshSurface`, baked per level) and `NavMeshAgent`, Animator Controllers with parameters and transitions (bool, float, trigger, Any State), Audio Mixer with exposed parameters, uGUI with TextMesh Pro, Canvas Scaler, Event System with the Input System UI module, particle systems, URP post processing (bloom, vignette), `PlayerPrefs`, coroutines, C# events, `DontDestroyOnLoad`, `RuntimeInitializeOnLoadMethod` and conditional compilation.

---

## System Requirements
- **Tested on**: Windows 11 64-bit, Unity 6000.6.10f1. The Windows build is about 100 MB.
- **To open the project**: Unity 6000.6.10f1 (Unity Hub). Required packages (Universal Render Pipeline, Input System, AI Navigation, uGUI / TextMesh Pro) are listed in `Packages/manifest.json` and install automatically.

---

## Known Issues & Troubleshooting
- No known bugs at the time of submission.
- **The project shows errors after opening in another Unity version**: open it with Unity 6000.6.10f1. Older versions (for example 2022.3) cannot open a Unity 6 project.

### Running the project in Unity
1. Open the project folder with **Unity 6000.6.10f1** (Unity Hub > Add > select the folder). Required packages (Universal Render Pipeline, Input System, AI Navigation, uGUI / TextMesh Pro) are listed in `Packages/manifest.json` and install automatically.
2. Open `Assets/MazeHunter/Scenes/MainMenu.unity` and press Play.
3. To make a build: File > Build Profiles. The four scenes are already in the scene list in this order: MainMenu, Level1, Level2, Level3. Choose Windows and press Build.

Any level scene can also be played directly in the Editor: the persistent systems (scene loader and audio) are created automatically by `SystemsBootstrap`.

---

## Additional Notes
- **Game Version**: 1.0
- **Last Update**:
- **Contact Information**:

---

## Media
**Video (5-10 min, narrated):**

| Main menu | Level 1 |
|---|---|
| ![Main menu](Docs/Screenshots/MainMenu.png) | ![Level 1](Docs/Screenshots/Level1.png) |
| **Ability shop** | **Level 3** |
| ![Shop](Docs/Screenshots/Shop.png) | ![Level 3](Docs/Screenshots/Level3.png) |
