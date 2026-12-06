# Mini Project 4.E.1 — Save & Load

## 1. Overview
JSON save system for *Duty Calls: Restroom Rescue*. Progress is written to `Application.persistentDataPath/save.json`; the main menu's **Continue** button resumes from it.

## 2. How to Run
1. Open `Main.unity` (regenerate with **Game > Setup Main Scene** so it contains `SaveLoadToast`), press **Play**.
2. Rescue someone — the game auto-saves (also at the start of every level). **F5** saves manually, **F9** loads the last save.
3. Stop, open `E_MainMenu_Demo.unity`: **Continue** is now enabled and restores level, time left, rescued NPCs, player position and every `ISaveable`.

## 3. What is saved
Level index, time left, rescued NPC ids, player position/rotation, and one entry per `ISaveable` (`SaveId` + its own JSON from `CaptureState()`).

## 4. Implemented features
- `SaveData` / `SaveEntry`: versioned, `JsonUtility`-serialised data.
- `SaveSystem`: atomic write (temp file then replace), tolerant reads (corrupt / wrong version = no save, no exception).
- `GameManager.SaveGame()` / `LoadSavedGame()`: collects every `ISaveable` in all loaded scenes; restore runs after the level's objects have started.
- Auto-save at level start and after each rescue; F5 / F9 hotkeys; Continue from the main menu.
- `SaveableTransform`: drop-in `ISaveable` for NPCs and pushable obstacles (position, rotation, active).
- `SaveLoadToast`: on-screen "saved / loaded" message.
- Reloading the same level (Restart or load) now unloads the old copy first.

## 5. New vs. Reused
**Newly written:** `Core/SaveData.cs`, `Core/SaveSystem.cs`, `Core/SaveableTransform.cs`, `UI/SaveLoadToast.cs`, save/load additions in `Core/GameManager.cs`, Continue wiring in `UI/MainMenuController.cs`.
**Reused:** `ISaveable` interface (spec), main menu from 4.E.2.

## 6. Notes
- Components owned by others (NPCs, pushables) must be given `SaveableTransform` (or their own `ISaveable`) to be restored.
- Not yet verified in the Unity Editor (no compile / play test was run).
