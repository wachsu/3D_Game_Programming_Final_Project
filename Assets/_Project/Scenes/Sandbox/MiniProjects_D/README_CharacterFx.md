# Mini Project 4.D.3 — Character Particle & Sound Effects

## 1. Overview

Particle and sound feedback for the player and rescued NPCs of *Duty Calls: Restroom Rescue*:

- **Restroom found:** when an NPC reaches the restroom, a golden/cyan flash of star particles bursts upward at the NPC, the door-open sound plays, then a rising C-E-G chime.
- **Jump / landing:** jump sound + dust puff at take-off; landing sound + dust puff on touch-down. Heavier falls give a deeper thud and more dust.

All audio is synthesised in code (`ProceduralAudio`), so no audio assets are required. A real `AudioClip` can be dropped into the optional override fields later.

## 2. Scene

**Scene:** `D_CharacterFx_Demo.unity` (`Assets/_Project/Scenes/Sandbox/MiniProjects_D/`)

Regenerate it from the Unity menu **Game > Build Character Fx Demo Scene** (`CharacterFxDemoSceneBuilder`). It contains 24 jump steps of increasing height (generated in a loop), a restroom door marker, the Player and three demo NPCs.

## 3. How to Run

1. Open `D_CharacterFx_Demo.unity` and press **Play**.
2. **WASD** move, mouse look, **R** jump. Jump off the low and the tall steps and listen to the light vs heavy landing.
3. Walk near an NPC and press **E** (follow), then **E** again (arrive): flash + door sound + chime at the NPC.

## 4. Implemented Features

- `CharacterJumpFx` (on the Player): detects take-off / landing from `CharacterController.isGrounded` and velocity, so it works for the R key, `IPlayerMotor.Jump()` and trampolines alike. It never references `PlayerMotor`. Landing ignores tiny drops (< 0.12 s airborne) and scales sound/dust with fall speed.
- `EffectsManager` (next to `GameManager`): subscribes only to `GameEvents.RescueCompleted` and plays the restroom-found effect at the NPC's `Transform`.
- `ParticleFactory`: builds the flash and dust `ParticleSystem`s in code (burst emission, cone/circle shape, colour and size over lifetime, auto-destroy).
- `ProceduralAudio`: synthesises jump (rising sweep), landing (low thud + filtered noise), door (creak + click) and chime clips.
- `MainSceneBuilder` adds both components to `Main.unity` (Game > Setup Main Scene), so the effects are live in the real game.

## 5. New vs Reused

**New (written for this mini project):** `ProceduralAudio`, `ParticleFactory`, `EffectsManager`, `CharacterJumpFx`, `CharacterFxDemoSceneBuilder`, the two-line hook in `MainSceneBuilder`.

**Reused:** `GameEvents`, `IRescueTarget` (Core interfaces); Player prefab, `PlayerMotor`, Third Person Camera setup tool (mini project 4.A.2); `DemoRescueNpc` and `GameUiDemoDriver` (from 4.E.3) to simulate the rescue flow; the in-code audio-synthesis idea from `MenuSfx` (4.E.2).

## 6. Notes

- The default particle material uses `Shader.Find` (URP Particles/Unlit, falling back to Sprites/Default). If a player build strips it, assign a material to the `Particle Material` field on `EffectsManager` / `CharacterJumpFx`.
- Not covered here (other items in the proposal's effects list): moaning NPCs, low-time screen shake / heartbeat, push sounds, flashlight.
