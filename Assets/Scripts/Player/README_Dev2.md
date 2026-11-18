# Dev 2 — Player Movement

## What shipped

| File | Role |
| --- | --- |
| `PlayerMotor.cs` | Icy Tower run / jump-from-speed / buffer / coyote / soda delay / crumb squat |
| `PlayerRunInput.cs` | A/D + Space |
| `ComboBarkDebugView.cs` | Temp bark words until Dev 6 UI |
| `PlayerMovementTestBootstrap.cs` | Greybox test harness |
| `../Data/MovementSettings.cs` | All tunable numbers |
| `../Shared/ZoneMovementModifiers.cs` | Hooks Dev 5 writes |
| `../Shared/PlayerGameplayEvents.cs` | Combo / jump / land events for Dev 6 |
| `../Shared/PlatformFloorMarker.cs` | Floor index on platforms (Dev 3 sets) |

## How to playtest in Unity

1. Open any scene (or create empty `Scenes/PlayerMovementTest`).
2. Create empty GameObject → add `PlayerMovementTestBootstrap`.
3. Press Play.
4. **A/D** run, **Space** jump. Build speed before jumping for height.
5. Zone modifier hotkeys: `1` clear · `2` soda · `3` coffee · `4` hair · `5` crumbs.

Optional: create `Movement Settings` via **Create → Stuck Shift → Movement Settings**, assign it on the bootstrap.

## Handoffs

**Give Dev 1:** player stack = `PlayerRunInput` + `BoxCollider2D` + `PlayerMotor` (+ sprite). Call `SetSettings` + `ResetMotor` on run start.

**Give Dev 3:** `KeyWidth` / `KeyHeight` from motor or settings (`PlayfieldWidth * KeyWidthFraction`). Platforms need `PlatformFloorMarker` + collider (trigger OK).

**Give Dev 5:** write `motor.Mods` or call `ApplyZoneModifiers(...)`.

**Give Dev 6:** subscribe to `PlayerGameplayEvents.ComboBark` (and jump/land if needed).

## Done checklist

- [x] A/D accelerate, reverse bleed, top speed
- [x] Jump height from horizontal speed + air steer
- [x] Buffer 0.10s, coyote 0.12s
- [x] Soda takeoff delay keeps press
- [x] Landing by any overlap with `PlatformFloorMarker`
- [x] Key ~1/5 playfield width
- [x] Land squash hook
- [x] Combo bark Hop→Spring (no score)
- [x] Modifier hooks for Dev 5
- [x] Numbers in `MovementSettings`, not magic literals
