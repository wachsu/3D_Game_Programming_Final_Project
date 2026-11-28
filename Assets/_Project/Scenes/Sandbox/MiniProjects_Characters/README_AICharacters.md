# Mini Project 4.B.2 — AI Characters

## 1. Overview

This mini project shows AI characters that chase the player through a maze and attack when they get close.

The maze is built from a text layout when the game starts. It has many loops, so there is always more than one way from an AI to the player. Four AI characters start in the four corners. Each one is a finite state machine (Idle → Chase → Attack → Cooldown). While chasing, it finds a path to the player with the A* search from mini project 4.B.1 and finds a new path every 0.5 s, so it keeps following the player around corners. When it gets close it stops, turns to the player, and throws a punch. A hit costs the player HP and knocks them back.

## 2. Scene

**Scene:** `B2_AICharacters.unity`

Located in `Assets/_Project/Scenes/Sandbox/MiniProjects_Characters/`.

## 3. How to Run

1. Open the Unity project (Unity 6000.3.23f1).
2. Open `B2_AICharacters.unity`.
3. Press **Play**. The maze and four AI characters appear. The Console shows `[MazeBuilder] 生出 155 面牆、4 隻 AI`.
4. Move with **W/A/S/D**. Click the Game view to lock the cursor, then move the mouse to turn the camera.
5. Walk toward an AI. When you are within 15 m, the label above its head changes from `Idle` to `Chase` and it follows you through the maze.
6. Let it catch you. It stops, punches (`Attack`, red label), and the Console shows `[PlayerHealth] 被打中！HP 90/100`.
7. Run away around a loop of the maze. The AI takes a different corridor to follow you.
8. To see the blocked grid cells, open the **Scene** view during Play (Gizmos on). Select an AI to see its detect, lose, and attack ranges.

## 4. Implemented Features

### Maze (`MazeBuilder`)
- The maze is a 20 × 15 text layout: `#` = wall, `.` = corridor, `E` = AI start, `P` = player start.
- Each cell is 2 m, so the maze is 40 × 30 m, the same size as the A* grid.
- Two nested `for` loops go through the layout and create a wall from a prefab for every `#`. That makes 155 walls, all on the `Obstacle` layer.
- The layout has 15 loops (closed corridors). Because of them, there are several different paths between any AI and the player.
- After the walls are created, it calls `Physics.SyncTransforms()` and rebuilds the A* grid, so the grid knows where the new walls are.
- It creates one AI at each `E` (four corners, facing the center) and moves the player to `P` with `IPlayerMotor.Teleport`.

### AI State Machine (`ChaserAI`)
Four states. `ChangeState` does the one-time work when a state starts. `Update` does the per-frame work and checks when to switch.

| State | What it does | Switches to |
|---|---|---|
| Idle | Stands still | Chase when the player is within 15 m |
| Chase | Follows an A* path to the player | Attack within 1.3 m; Idle if the player is more than 22 m away |
| Attack | Stops, turns to the player, plays the punch animation; 0.35 s in, checks for a hit once | Cooldown after 0.9 s |
| Cooldown | Waits and keeps facing the player | Attack again if still within 1.3 m, otherwise Chase (after 0.8 s) |

- The lose range (22 m) is larger than the detect range (15 m), so the AI does not switch back and forth at the edge.
- The hit check uses a slightly larger range (1.7 m) than the attack range, so a punch still lands if the player steps back a little during the swing.
- A text label above each AI shows its current state in a different color (white / yellow / red / orange) and always faces the camera.

### Following the Player Through the Maze
- In Chase, the AI finds a new path every 0.5 s, or right away if the player has moved more than 1 m since the last path.
- It finds the path with the A* search from 4.B.1 (`AStarPathfinder`), then straightens and smooths it (Catmull-Rom).
- When the player stands next to a wall, the player's own cell may count as blocked, because the grid keeps a margin around obstacles. Then the AI goes to the nearest walkable cell instead (`AStarGrid.NearestWalkable`, searching outward ring by ring).
- If a path ends without reaching the player, it waits at least 0.15 s before searching again, so A* does not run every frame when no path is found.

### Attack and Player Health (`PlayerHealth`)
- A hit takes 10 HP. For 0.8 s after a hit the player cannot be hit again, so several AIs cannot take all the HP at once.
- Knockback: the player is pushed 1.2 m away from the attacker over 0.2 s with `CharacterController.Move`, so they cannot be pushed through walls.
- When HP reaches 0, the player goes back to the start position with full HP.
- Optional UI fields: an HP text and a red full-screen flash that fades after each hit.

### Smooth Animation
- Movement comes from 4.B.1's `PathFollower`: the character moves a small step every frame, speeds up and slows down smoothly, and turns at most 360° per second.
- When it stops to attack, it turns to the player at up to 540° per second.
- `ChaserAnimator` has the Idle/Walk/Run Blend Tree (by `Speed`) and a `Punch` state. Any State → Punch is triggered by the `Attack` trigger, and Punch goes back to Locomotion at 90 % of the clip.

### Camera
- Third-person Cinemachine camera from 4.A.2 with mouse orbit, set higher (50°) so you can see over the walls.
- The walls are 1.5 m high, a little lower than the characters (1.7 m), so the camera can see the AI coming.
- The Cinemachine Deoccluder is turned off in this scene. In the narrow maze it kept pulling the camera in and out.

## 5. Requirement Checklist (Project Exercises PDF, 4.B.2)

| Requirement | How it is met |
|---|---|
| The characters are controlled by the system | Four `ChaserAI` characters, each a 4-state FSM; no player input |
| They follow the user-controlled character | Chase state: A* path to the player, a new path every 0.5 s or when the player moves 1 m |
| Maze-like environment | 20 × 15 maze, 155 walls created in a loop from a text layout |
| Multiple paths to the controlled character | The layout has 15 loops; the AI picks the shortest path each time, so it changes corridor as the player moves |
| Smooth character animation | Continuous movement and limited turn speed, Idle/Walk Blend Tree, punch animation with blended transitions |
| Attack the user character when near | Attack state within 1.3 m: punch animation, 10 damage, knockback |

## 6. Scripts

New scripts are in `Assets/_Project/Scripts/MiniProjects/B/`.

| Script | Purpose |
|---|---|
| `MazeBuilder.cs` | Builds the maze from the text layout, rebuilds the A* grid, places the AI and the player. |
| `ChaserAI.cs` | The 4-state FSM: detect, chase with A*, attack, cooldown; state label. |
| `PlayerHealth.cs` | HP, knockback, hit cooldown, respawn, optional HP text and hit flash. |

Changed scripts from 4.B.1 (additions only, 4.B.1 still works the same):

| Script | Added |
|---|---|
| `PathFollower.cs` | `Stop()`, `HasPath`, a `Grid` property (so a prefab can be given the scene's grid), and a switch to turn off path logs |
| `AStarGrid.cs` | `NearestWalkable()`: nearest walkable cell to a position |

## 7. Original and Reused Work

### New Implementation
- The maze layout and `MazeBuilder`: walls created in a loop, grid rebuild, AI and player placement.
- The `ChaserAI` state machine, finding a new path while chasing, the nearest-walkable-cell fallback, the attack timing and hit check.
- `PlayerHealth`: damage, knockback, hit cooldown, respawn.
- `PathFollower.Stop()` and `AStarGrid.NearestWalkable()`.
- The `Chaser` prefab, the `MazeWall` prefab and material, the `ChaserAnimator` controller (Punch state and `Attack` trigger), and the camera settings for the maze.

### Reused from Mini Project 4.B.1
- The A* grid, A* search, straight path, and Catmull-Rom smooth path (`AStarGrid`, `AStarPathfinder`, `GridNode`).
- `PathFollower` for moving, turning, and animating the AI along a path.
- The scene was copied from `B1_AStarPathfinding.unity`; the 13 obstacles and the click-to-move input were removed.

### Reused from Mini Project 4.A.2
- `Player.prefab` with `PlayerMotor` (W/A/S/D, run, jump) and the Idle/Walk/Run Blend Tree, which `ChaserAnimator` was copied from.
- The third-person Cinemachine camera and `ThirdPersonCameraInput`.

### Reused or External Components
- Character models and animation clips (including `Man_Punch`): Quaternius Animated Men Pack (CC0).
- Cinemachine 3, Input System, and TextMeshPro packages.
- Unity built-in cube for the walls.

### AI Assistance
- Claude (Anthropic) wrote the code for this mini project: `MazeBuilder`, `ChaserAI`, `PlayerHealth`, and the additions to `PathFollower` and `AStarGrid`. It also designed the maze layout and set the camera values in the scene.
- I set up the scene, the `Chaser` and `MazeWall` prefabs, and the `ChaserAnimator` controller in the Unity Editor, tested the result, and read through the code.
- Claude also drafted this README.

## 8. Controls

| Input | Action |
|---|---|
| W/A/S/D | Move (relative to the camera) |
| Left Shift | Run |
| R | Jump |
| Mouse | Turn the camera (click the Game view first) |
| Scroll wheel | Zoom the camera |
| Esc | Release the cursor |

## 9. Assets and References

- **Course slides:** 05_3DGP_PathFinding (A* search, straight and smooth paths, reused from 4.B.1).
- **Quaternius — Animated Men Pack (CC0):** https://quaternius.com/packs/animatedmen.html
- **Unity Cinemachine 3:** https://docs.unity3d.com/Packages/com.unity.cinemachine@3.1/manual/index.html
- **Unity Input System:** https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/index.html
- **Unity Animator Controller:** https://docs.unity3d.com/Manual/class-AnimatorController.html

## 10. Notes

This is an independent mini project demo scene and can be tested separately from the final level scenes. In the final game this will become the "Escort Follower" AI (an elderly NPC follows the player); the same state machine will be kept and the Attack state replaced with a non-violent one (for example, asking the player to wait).
