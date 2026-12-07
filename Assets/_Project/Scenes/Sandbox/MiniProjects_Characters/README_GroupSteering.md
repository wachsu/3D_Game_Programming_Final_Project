# Mini Project 4.C.2 — Group Steering Behaviors

## 1. Overview

This mini project shows a group of 36 children (capsules) moving with steering behaviors.

Each child is a simple vehicle: it has a mass, a velocity, a top speed and a maximum steering force. Every frame, a steering force is computed for each child and its position is updated with Euler integration. Press 1–4 to switch the whole group between four behaviors: Wander, Pursuit (chase the player), Evasion (run away from the player) and Arrival (run to a toy and stop). Separation is always on, and a position fix runs every frame, so the children never overlap each other or the player. In Wander mode, Cohesion makes them walk around in small groups. The children change color with the behavior, and an overview camera shows all of them at once.

## 2. Scene

**Scene:** `C2_GroupSteering.unity`

Located in `Assets/_Project/Scenes/Sandbox/MiniProjects_Characters/`.

## 3. How to Run

1. Open the Unity project (Unity 6000.3.23f1).
2. Open `C2_GroupSteering.unity`.
3. Press **Play**. 36 yellow children appear in a 6 × 6 grid and run to the rocking toy. The Console shows `[KidGroup] 生出 36 個小孩，模式 = Arrival` ("36 kids created, mode = Arrival").
4. Click the Game view so it gets keyboard input.
5. Press **1** (Wander, green), **2** (Pursuit, red), **3** (Evasion, blue) or **4** (Arrival, yellow). The top-left label shows the current mode in the same color.
6. Move the player with **W/A/S/D** (Left Shift to run).
   - In Pursuit, walk sideways: the children cut in front of you instead of following behind.
   - In Evasion, walk into the group: children within 8 m run away and stop again when you are far enough.
7. Press **C** to switch between the overview camera (whole floor) and the third-person camera.
8. To see the debug lines, open the **Scene** view during Play (Gizmos on): green = velocity, red = steering force, yellow = predicted target (Pursuit/Evasion), cyan and magenta = wander circle.

## 4. Implemented Features

### Vehicle Model and Euler Integration (`SteeringAgent.Step`)
Follows the course slides (p.15–19):

```
force        = Truncate(force, maxForce)
acceleration = force / mass
velocity     = Truncate(velocity + acceleration × dt, maxSpeed)
position     = position + velocity × dt
```

- Movement is only on the ground (the y part of every force is set to 0).
- The child turns to face its velocity. It only turns when its speed is above 0.3 m/s, so children standing in a crowd do not shake their heads.
- No Rigidbody or CharacterController is used; the integration is written by hand.

### Steering Behaviors (`SteeringAgent`)

| Behavior | How it works | Slide |
|---|---|---|
| Seek | desired velocity = direction to target × maxSpeed; force = desired − velocity | p.21 |
| Flee | Seek in the opposite direction | p.22 |
| Arrival | Same as Seek outside a 3 m slowing distance. Inside it, the desired speed goes down with the distance (maxSpeed × distance / 3), so the child stops at the target. The force is multiplied by a gain k = 4 (slide p.21) so the child does not overshoot. | p.21, p.23 |
| Pursuit | Predicts where the player will be in T seconds, with T = D × c (D = distance, c = 0.25, at most 2 s), and goes there with Arrival | p.24, p.47 |
| Evasion | When the player is within 8 m, Flee from the player's predicted position; otherwise brake and stop | p.24 |
| Wander | A circle (radius 1 m) is placed 2 m in front of the child. A target point on the circle moves by a random angle of up to ±15° each frame, and the angle is kept between frames. The child Seeks this point. With these sizes the point is at most 30° to the side, so the path is smooth. | p.33 |
| Containment | If a child leaves the area (±17 m × ±12 m on the 40 × 30 m floor), it Seeks back to the center | p.37 |
| Separation | For each neighbor within 1.5 m: direction away from it × 1/(k + distance), with k = 0.1, summed | p.43 |
| Cohesion | Seek to the average position of the neighbors within 5 m | p.44 |

### Group Control (`KidGroup`)
- Two nested `for` loops create a 6 × 6 grid of 36 children from the `Kid` prefab, centered on the `KidGroup` object.
- Every frame, for each child, the forces are added together (slide p.48, "Combining Behaviors"):
  - force = (current behavior) + Containment + 3 × Separation
  - In Wander mode, the behavior part is Wander + 0.5 × Cohesion, so the children walk around in small groups.
- The player's velocity is computed from the change in the player's position each frame (velocity = movement / dt). This way `KidGroup` does not depend on the player's scripts.
- Keys 1–4 change the mode with the Input System (`Keyboard.current.digit1Key.wasPressedThisFrame`). Each mode has its own color, and the label at the top left shows the mode name in that color.

### No Overlapping
Two layers make sure the children never overlap:
1. **Separation (steering force):** keeps space between the children in a smooth way. On its own it cannot always stop overlaps, because the force is limited by maxForce.
2. **Position fix (`ResolveOverlaps`):** after all children have moved, every pair closer than 0.6 m (2 × radius 0.3 m) is pushed apart, each by half of the overlap. This runs 2 times per frame (630 pairs each time). Children are also pushed out of the player (radius 0.3 m). The player does not move, so the child moves the full overlap.

With Separation weight 3, the children gather around the toy in a disc and come to rest within a few seconds. With weight 0 they still do not overlap, but they keep pushing and shaking. You can show this live by changing `Separation Weight` on `KidGroup` during Play.

### Camera and UI
- **Overview camera:** a Cinemachine Camera at (0, 26, −20), looking down at 55°, with a 60° field of view. It shows the whole floor, so all 36 children are in the viewport. Its Priority (10) is higher than the third-person camera, so it is used while it is active.
- **C key** (`OverviewCameraToggle`): turns the overview camera on and off, and Cinemachine blends to the third-person camera from 4.A.2. W/A/S/D still moves the player relative to the camera, so W moves up the screen in the overview.
- **Label:** TextMeshPro text at the top left, for example `Mode: Pursuit   Kids: 36`, with the key list underneath.

## 5. Requirement Checklist (Project Exercises PDF, 4.C.2)

| Requirement | How it is met |
|---|---|
| At least three steering behaviors for a group | Wander, Pursuit, Evasion and Arrival (four). Seek, Flee, Containment, Separation and Cohesion are also used. |
| Sometimes the agents must move close to each other | Arrival: they gather around the toy. Pursuit: they surround the player. Wander + Cohesion: they move in small groups. |
| The agents must not overlap | Separation force plus a position fix every frame (between children, and between children and the player) |
| At least 30 agents | 36 children, created with two nested loops |
| All agents seen clearly in the viewport | The overview camera shows the whole floor; the children cannot leave the area because of Containment |
| Agent model: sphere, character, cube or cylinder | Capsules, 1.1 m tall (the child height in the team spec) |
| Key events change the steering behavior | Keys 1–4; the color and the on-screen label show the current behavior |

## 6. Scripts

New scripts are in `Assets/_Project/Scripts/MiniProjects/C/`.

| Script | Purpose |
|---|---|
| `SteeringAgent.cs` | The vehicle model, Euler integration and all steering behaviors (Seek, Flee, Arrival, Pursuit, Evasion, Wander, Separation, Cohesion). Has a test mode (`Test Target`) to show one agent doing Seek vs. Arrival. |
| `KidGroup.cs` | Creates the 36 children, combines the forces, Containment, the overlap fix, player velocity, key input, colors and the label. |
| `OverviewCameraToggle.cs` | Switches between the overview camera and the third-person camera with C. |

## 7. Original and Reused Work

### New Implementation
- All three scripts above: the vehicle model and Euler integration, the eight steering behaviors, combining forces, the overlap fix, Containment, mode switching and the label.
- The `Kid` prefab (`Assets/_Project/Prefabs/Characters/Kid.prefab`): a scaled capsule with no collider.
- The scene setup: `KidGroup`, `ToySpot`, the overview camera, and the UI canvas.

### Reused from Mini Project 4.A.2
- `Player.prefab` with `PlayerMotor` (W/A/S/D, run, jump) and the Idle/Walk/Run animation.
- The third-person Cinemachine camera and `ThirdPersonCameraInput`.
- The scene was copied from `A2_CharacterNavigation.unity`; the obstacles and the NPC were removed.

### Reused or External Components
- Rocking toy model (`116-rocking-toy.prefab`): toy-floor asset added to the shared project by a teammate.
- Cinemachine 3, Input System, and TextMeshPro packages.
- Unity built-in capsule for the children.

### AI Assistance
- Claude (Anthropic) was used as a step-by-step tutor: it explained the course slides, provided fill-in-the-blank code templates, reviewed and helped debug my code, and ran small numeric simulations to choose parameter values (the Arrival gain and the Separation weight).
- I filled in the templates, set up the scene, the `Kid` prefab, the cameras and the UI in the Unity Editor, and tested every behavior.
- Claude also drafted this README.

## 8. Controls

| Input | Action |
|---|---|
| 1 | Wander (green) |
| 2 | Pursuit — chase the player (red) |
| 3 | Evasion — run away from the player (blue) |
| 4 | Arrival — go to the toy and stop (yellow) |
| C | Switch between the overview and third-person cameras |
| W/A/S/D | Move the player (relative to the camera) |
| Left Shift | Run |
| R | Jump |
| Mouse | Turn the third-person camera (click the Game view first) |
| Esc | Release the cursor |
