# Mini Project 4.C.4 — Character Interaction with Objects

## 1. Overview

This mini project demonstrates character interaction with a ball pit in an indoor playground built in Unity. Each ball is an obstacle with a `SphereCollider` and a `Rigidbody`. The balls fall in batches, collide, and settle into a pile. Walking into the pile pushes nearby balls aside and can trigger a chain of ball-to-ball collisions.

The interaction allows the character to walk on the pool floor. Nearby balls can move and collide, while settled balls farther from the player hold their positions.

## 2. Scene

**Scene:** `A_InteractionObjects_Demo.unity`

**Location:** `Assets/_Project/Scenes/Sandbox/MiniProjects_A/`

The scene reuses the indoor playground from the Hierarchical Model demo. It includes the ball pit, trampoline area, curved toy-car track, and ceiling-mounted plane ride. The ball pit is the demonstration area for this exercise.

The demo targets **6,000 balls**, with up to **20 per batch**. The scene uses the same ball-pit interaction scripts as the final project's toy floor.

## 3. How to Run

1. Open the Unity project and load `A_InteractionObjects_Demo.unity`.
2. Press **Play** and wait for the batches of balls to fall and settle.
3. Check the Console to confirm that at least **100 obstacles** were generated. A completed run logs `Finished spawning … balls.` If the spawner runs out of room, `Cannot find space for ball N` identifies the first ball it could not place.
4. Use **W/A/S/D** and the **mouse** to approach the ball pit. Walk into a dense patch to demonstrate the character pushing balls aside and at least **10 balls** colliding with one another.
5. Stop inside the pit and observe how moving balls respond to contact with the stationary character. Walk away and return to see distant balls settle and become movable again as the player approaches.

## 4. Implemented Features

### Batched Spawning and Ball-to-Ball Collisions

- The spawner samples random positions inside the pool and checks each position for existing colliders before creating a ball.
- Balls are released in batches. Unity gravity and collisions determine where they land and how they pile up.
- Each ball has a sphere collider. A ball pushed by the character can transfer motion to neighboring balls through physical contact.

### Player Interaction — Push Aside and Lift

- A capsule query covers the character's lower body and extends slightly forward while the player is moving. Nearby movable balls are pushed outward or diagonally to either side.
- When the horizontal paths are blocked and there is space above, a ball can be lifted with an upward speed of **2.7 Unity units per second**. Each ball has a **0.5-second** lift cooldown.
- The movement controller ignores the ball colliders so it can stay on the pool floor. When the player stops, a separate kinematic capsule limited to the ball layer receives natural ball contacts. The scripted push applies only while the player is moving horizontally.

### Local Physics

- After spawning ends, balls within **2.5 Unity units** of the player can become dynamic.
- Beyond **3 Unity units**, balls that have settled become kinematic. They keep their position and collider, so rolling balls can still contact them.
- The separate activation and freeze radii reduce repeated switching when the player moves along the boundary.

## 5. Scripts

**Location:** `Assets/_Project/Scripts/Level/`

| Script | Purpose |
|---|---|
| `LocalizedBallPit.cs` | Generates and tracks the balls, switches settled balls between dynamic and kinematic states, and connects the player interaction. |
| `BallPitPlayerPush.cs` | Detects balls near the player's feet, handles outward pushes and lifts, and manages the ball-only collision capsule while the player is stationary. |

**Reused scripts**

| Script | Purpose |
|---|---|
| `EnvironmentPlayerMovement.cs` | Controls player movement, jumping, and animation. |
| `CameraFollow.cs` | Follows the player and handles camera controls. |
| `CameraObstacleAvoidance.cs` | Moves the camera closer when scene geometry blocks the view. |

## 6. Original and Reused Work

### New Implementation

- Dynamic and kinematic ball states based on player distance and whether each ball has settled.
- Directional pushes that try the available horizontal paths and lift a ball when those paths are blocked.
- A ball-only stationary collision capsule that lets balls respond to the player while the movement controller stays supported by the floor.
- Integration of the same interaction in the standalone demo and the final project's toy floor.

### Reused or Adapted Components

- The playground layout, camera, player controller, and ride from earlier mini projects.
- The ball prefab and randomized batch-spawning approach from the Environment Effects mini project. The spawning logic was adapted into the standalone `LocalizedBallPit` component.
- Unity's `Rigidbody`, `SphereCollider`, `CapsuleCollider`, and physics queries.

## 7. Controls

| Input | Action |
|---|---|
| W / A / S / D | Move the player and push nearby balls while walking through the pit |
| Mouse | Control the camera |
| Mouse scroll | Zoom the camera |
| C | Toggle first-person / third-person view |
| R | Jump |
| Esc | Exit Play Mode |

## 8. Assets and References

The following external assets were used in the project:

- **Kenney — Toy Car Kit**  
  `https://kenney.nl/assets/toy-car-kit`  
  Toy car and track-related models.

- **Unity Asset Store — Claw Machine Free**  
  `https://assetstore.unity.com/packages/3d/props/claw-machine-free-409820`  
  Claw-machine prop.

- **Unity Asset Store — 9t5 Low Poly Playground**  
  `https://assetstore.unity.com/packages/3d/characters/9t5-low-poly-playground-102503`  
  Playground assets.

- **reodesuxz — Low Poly Playground & Park Pack**  
  `https://reodesuxz.itch.io/low-poly-playground-park-pack`  
  Low-poly playground and park props.

- **3DAssets.dev — Trampoline Park and Soft Play**  
  `https://3dassets.dev/packs/trampoline-park-and-soft-play`  
  Trampoline and indoor soft-play models.

- **3DAssets.dev — Nursery and Primary Classroom**  
  `https://3dassets.dev/packs/nursery-and-primary-classroom`  
  Classroom and play-area props.

- **Hooded Adventurer — Quaternius / Poly Pizza**  
  `https://poly.pizza/m/y9KWOVG21R`  
  Player character model reused from the previous mini project.

- **Daniel Dormin — Free Low Poly Airplane**  
  `https://daniel-dormin.itch.io/free-low-poly-airplane`  
  Low-poly airplane model (`plane.fbx`) used for the six planes on the hierarchical ride.

- **Unity Built-in Components**  
  `Transform` hierarchy, primitive meshes, `Light` components, `CharacterController`, colliders, trigger events, `Rigidbody`, `Physics.OverlapCapsule`, and Gizmos.
