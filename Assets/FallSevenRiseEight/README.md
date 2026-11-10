# 七転び八起き — Vertical Slice (first playable test)

This folder builds a small playable level: start ground → broken rope bridge → far ground.
Fall through the bridge gap and you respawn just before it; the bridge is now repaired with gold
and stays repaired. The fall counter and the 八 rise seal update with each fall.

## Setup (about 5 minutes)

1. Use **Unity 6** or **Unity 2022.3 LTS** with a **2D** project (Built-in or URP both work).
2. Unzip, then drag the whole `FallSevenRiseEight` folder into your project's `Assets` folder
   (final path: `Assets/FallSevenRiseEight/`).
3. Wait for Unity to finish importing. The sprites set themselves up automatically
   (100 pixels per unit, the right pivots, 9-slice borders) — you don't need to touch the import settings.
4. In the top menu choose **Fall Seven ▸ Build Vertical Slice Scene**.
   It creates and saves `Assets/FallSevenRiseEight/Scenes/VerticalSlice.unity` and adds it to Build Settings.
5. Press **Play**.

Controls: **A / D** or **arrow keys** to move · **Space**, **W** or **Up** to jump · gamepad left stick + south button.

If Unity reports an input error, open **Edit ▸ Project Settings ▸ Player ▸ Active Input Handling** and choose **Both**.

## Test checklist

- [ ] The daruma walks left and right, leans into movement and wobbles when standing still.
- [ ] Jump height changes with how long you hold jump; landing gives a small squash.
- [ ] Walking into the bridge gap: the daruma tumbles, the fall counter goes to × 1, the first pip fills, the seal fills one seventh.
- [ ] A gold glow pulses on the bridge, and the daruma pops back up (happy face) just before the bridge.
- [ ] The bridge now shows gold-seamed planks and can be walked across. It stays repaired.
- [ ] Walking off the far left edge also counts as a fall (safety net), but repairs nothing.
- [ ] The camera follows smoothly and does not drop into the pit.

## What's where

| Script | Job |
|---|---|
| `PlayerController` | Run, jump (coyote time + jump buffer + variable height), fall → respawn |
| `DarumaVisual` | All character animation through transforms + face-sprite swap |
| `RepairableObstacle` | Two child states (Original / Repaired), each with its own sprite and colliders |
| `FallZone` | Trigger under a gap; credits the fall to its obstacle |
| `RespawnPoint` | Trigger that updates where the daruma reappears |
| `GameState` | Counts falls; the 7th fall repairs every obstacle |
| `FallHUD`, `CameraFollow2D`, `ParallaxLayer`, `GlowPulse`, `InputReader` | HUD, camera, background scroll, repair glow, input |
| `Editor/SpriteImportRules` | Enforces the Frame 07 import spec on everything in `Art/` |
| `Editor/VerticalSliceBuilder` | The menu command that builds the scene |

Tuning lives in the Inspector on the **Daruma** object (`PlayerController`): move speed 5.5, jump height 2.4 units, etc.

## Known limits of this slice

- The far background is a **temporary painted stand-in**, not the final B01 painting.
- HUD text uses Unity's built-in font, so it shows "× 3" instead of "転 × 3" and the seal has no 八 yet.
  These switch to TextMesh Pro once the Japanese font assets are built.
- One sorting layer with ordered depths (BG −30, haze −20, hazard −5, gameplay 0, FX 5, player 10).
- The bridge gap is easy to clear on purpose — it's a mechanics test, not level design.
