# Escort Follower (game feature, based on 4.B.2)

## 1. Overview

The elderly NPC (Grandma) that the player leads to the restroom. This is the game version of the 4.B.2 AI character: the same finite state machine idea and the same A* path finding, but non-violent. Instead of attacking, she slowly follows the player and asks the player to wait when they walk too far ahead.

The graded 4.B.2 mini project (`ChaserAI`, `MazeBuilder`, `PlayerHealth`, `B2_AICharacters.unity`) stays on the `feature/avrillu-mini-ai-characters` branch and is not part of this branch. Only the small `PathFollower` / `AStarGrid` helpers it added are included here, because Grandma uses them.

**State machine (`EscortState`)**

| State | What she does | Next state |
|---|---|---|
| `Waiting` | Stands still. When the player is within 2.5 m she turns to them and shows `[E] Help me to the restroom!` | Player presses **E** → `Following` (raises `GameEvents.RescueStarted`) |
| `Following` | A* path to a point 1.8 m behind the player (on the line from the player to her), re-path every 0.5 s or when the player moved more than 1 m. Stops when she is within 1.8 m, starts again when the player is more than 2.6 m away. Walk speed 1.2 m/s. | Player more than 8 m away → `PleaseWait` |
| `PleaseWait` | Stops, faces the player, shows `Wait for me!` | Player comes back within 4.5 m → `Following` |
| `EnteringRestroom` | The player has entered the restroom trigger: she walks into it herself | Within 1.2 m of the trigger, or after 6 s → `Arrived` |
| `Arrived` | Shows `Thank you!`, raises `GameEvents.RescueCompleted`, hides after 1.5 s | — |

`IRescueTarget.State` maps these to the shared `RescueState`: `Waiting`, `Following` (for Following / PleaseWait / EnteringRestroom), and `Arrived`.

**Restroom arrival.** She listens to `RestroomArrivalTrigger.PlayerArrived` (the Level owner's trigger) instead of making her own restroom check. When the player enters a restroom trigger and she is within 10 m of it, she walks in and completes the rescue. As a backup, she also completes the rescue if she walks into any trigger tagged `Restroom` herself (for example when she was too far behind when the player went in).

## 2. Files

| File | |
|---|---|
| `Scripts/Characters/Npc/EscortFollower.cs` | The NPC (`Game.Characters`, implements `IRescueTarget`) |
| `Scripts/Characters/Npc/RescueEventLogger.cs` | Test helper: logs `RescueStarted` / `RescueCompleted` to the Console |
| `Scripts/Characters/Editor/EscortFollowerSetupTool.cs` | Menu items that build the `Elder` prefab and the test scene |
| `Scripts/Characters/Pathfinding/PathFollower.cs` | Added `Stop()`, `HasPath`, `Grid`, `WalkSpeed` and an optional `LogPath` switch for the path logs (first three come from 4.B.2) |
| `Scripts/Characters/Pathfinding/AStarGrid.cs` | Added `NearestWalkable()` (from 4.B.2): when the target cell is blocked, use the closest walkable cell |
| `Assets/DenysAlmaral/CityPeople/...` | Only the files `elder_Female_A` needs, from *City People FREE Samples* |

## 3. Setup

The prefab, controller and test scene below are already in the repo. Run these steps again only if you change the setup tool or want to rebuild them (delete `ElderLocomotion.controller` first if you want a fresh controller).

1. Open the project (Unity 6000.3.23f1) on this branch and wait for scripts to compile.
2. **Tools → Characters → Create Elder Prefab.** This creates:
   - `Assets/_Project/Art/Characters/Animations/ElderLocomotion.controller` (1D blend tree on `Speed`: 0 = `idle_f_1`, 1.2 = `locom_f_slowWalk`)
   - `Assets/_Project/Prefabs/Characters/Elder.prefab`: `CharacterController` (1.6 m), `PathFollower`, `EscortFollower`, the `elder_Female_A` model scaled to 1.6 m, and a `Label` (TextMeshPro 3D text) above her head. The model's `CityPeople` script has **Auto Play Animations** turned off, so it does not play random clips.
3. **Tools → Characters → Build Escort Follower Test Scene.** This creates and saves `Assets/_Project/Scenes/Sandbox/MiniProjects_Characters/EscortFollower_Test.unity`: a 30 × 20 m floor with walls and pillars (Obstacle layer), an `AStarGrid` that covers it, the Player, Grandma, a `Restroom` trigger (tag `Restroom`, `RestroomArrivalTrigger`, "WC" sign), a `RescueEventLogger`, and the third-person camera.
   - The first time, if TMP asks to import **TMP Essentials**, click Import.
4. Commit the regenerated prefab, controller and scene (with their `.meta` files).

The tutorial NPC in the suit (`NpcSetupTool`, `NPC_Suit`) is not affected.

## 4. How to Test

1. Open `EscortFollower_Test.unity` and press **Play**.
2. Walk (W/A/S/D) to Grandma. Within 2.5 m she turns to you and shows `[E] Help me to the restroom!`.
3. Press **E**. The Console shows `[RescueEvent] Started: Grandma (Elderly) ...`. The rescue list / minimap (in the full game) now shows her as `Following`.
4. Walk slowly. She follows around the walls and stops about 1.8 m behind you instead of walking into you.
5. Run away (Shift). When you are more than 8 m ahead she stops and shows `Wait for me!`. Walk back to her; within 4.5 m she starts following again.
6. Lead her to the WC area (far corner) and walk into it. She walks in, shows `Thank you!`, the Console shows `[RescueEvent] Completed: Grandma (Elderly) ...`, and she disappears 1.5 s later.
7. Select Grandma in the Scene view to see her ranges: cyan = interact, green = follow distance, orange = "too far".

## 5. Putting Her in a Level

- Drag `Elder.prefab` into the level scene (or give it to the Level owner to place). She finds the scene's `AStarGrid` and the object tagged `Player` by herself.
- The restroom needs a trigger collider with `RestroomArrivalTrigger` (and preferably tag `Restroom`).
- `Id` defaults to the scene name + hierarchy path. Set it by hand if two elders could get the same path.
- Turn on **Log Path** in `EscortFollower` only for debugging; it prints a line every time she finds a path.
- Tunable in the Inspector: walk speed, follow / resume distance, "too far" / "come back" distance, restroom accept range, hide delay.

## 6. Known Limits

- Her state is not saved by Save & Load (`ISaveable` is not implemented). After loading, a rescued elder may stand in `Waiting` again (`GameManager` still counts her as rescued).
- If two elders are both near the player, one **E** press starts both.
- If she is more than 10 m behind when the player enters the restroom, and the trigger is not tagged `Restroom`, the player has to wait for her and walk in again (the trigger has a 3 s cooldown).

## 7. Reused vs New

- **Reused:** `AStarGrid`, `AStarPathfinder`, `PathFollower` (4.B.1); the FSM structure, re-path timing and `NearestWalkable` fallback from `ChaserAI` (4.B.2, on its own branch); shared `GameEvents`, `IRescueTarget`, `NpcType`, `RescueState` (Core); `RestroomArrivalTrigger` (Level); `CameraSetupTool`.
- **New:** `EscortFollower`, `RescueEventLogger`, `EscortFollowerSetupTool`, `ElderLocomotion.controller`.

## 8. Assets

- Grandma model, materials, textures and animations: **City People FREE Samples** by Denys Almaral, Unity Asset Store (Standard Unity Asset Store EULA). Only the files `elder_Female_A` depends on are in the repo.

## 9. AI Assistance

The code in this feature (`EscortFollower`, `RescueEventLogger`, `EscortFollowerSetupTool`, and the helpers added to `PathFollower` and `AStarGrid`) and this README were written by Claude (Claude Code, Anthropic) at the team member's request. The team member chose the design (non-violent follower, "wait for me" behaviour, the Grandma model and asset pack) and tested it in Unity. The prefab, controller and test scene were generated by running the setup tool in Unity batch mode, and the team member play-tested the behaviour in the Editor (`EscortFollower_Test.unity`).
