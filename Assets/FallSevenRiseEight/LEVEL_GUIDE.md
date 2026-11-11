# 七転び八起き — Full Level Guide (Sections 01–07 + Shrine)

Branch: `main` (merged from `feature/full-level`). Unity 6000.5, Input System, URP, WebGL-safe (no new packages).

## Install into the existing scene

1. Open the project, let it compile, and check the Console has no errors.
2. Open `Assets/FallSevenRiseEight/Scenes/VerticalSlice.unity`.
3. **Fall Seven ▸ Level ▸ Install or Update Full Level (Sections 03–07 + Shrine)**
   - If Section 02 is not in the scene yet, it is installed first, automatically.
   - The validator runs, then a dialog asks whether to **Save** the scene. Choose Save.
   - Everything is undoable (Cmd/Ctrl+Z) until you close Unity.
4. Press Play.

Rerunning the installer is safe. It rebuilds only the roots it owns, so nothing is duplicated.

| Menu | What it does |
|---|---|
| Level ▸ Install or Update Full Level | Rebuilds Sections 03–07, the shrine and the backdrop extension |
| Level ▸ Rebuild ▸ From Section 0N / Shrine Ending Only | Rebuilds that section and every later one (they chain off its exit) |
| Level ▸ Validate Full Level | Automatic geometry, collider, checkpoint and ID checks (Console report) |
| Level ▸ Remove Sections 03–07 + Shrine | Removes them, then restores Section 02's end wall and camera limit |
| Debug ▸ Go To Section 0N / Shrine (Play mode) | Teleports the daruma to that checkpoint |
| Debug ▸ Count A Fall (Play mode) | Adds a fall without repairing anything (for testing the 7th-fall rule) |

⚠️ **Fall Seven ▸ Build Vertical Slice Scene** still regenerates the scene from scratch, deleting Sections 02–07. It now asks for confirmation first. Don't use it for updates.

## What the installer touches

Owns (rebuilt each run): `Section_03_CrumblingSteps`, `Section_04_FallenTree`, `Section_05_WindyPassage`, `Section_06_NarrowLedge`,
`Section_07_ShrineApproach`, `Shrine_Ending`, `Level_BackdropExtension`, and the HUD children `BellPrompt` and `EndingPanel`.

Small, undoable edits to existing objects:
- groups `Ground_A`, `Bridge_Repairable`, `Ground_B`, `RespawnPoint_BeforeBridge` under `Section_01_Bridge` (world positions unchanged)
- removes `Section_02_RisingStone/EndWall_Temporary` (Section 03 continues the level there)
- sets `CameraFollow2D.maxX` so the camera reaches the shrine
- adds an `EventSystem` (for the Restart button) and an `AudioListener` on the camera, **only if the scene has none**.

## Layout (units; daruma: speed 5.5, jump 2.4, flat running-jump reach ≈ 3.97)

| Section | Unrepaired challenge | Repaired | Repair ID |
|---|---|---|---|
| 01 Bridge | broken bridge opening | gold-seamed bridge | `S01_Bridge` |
| 02 Rising Stone | 3.3 pit | stone rises flush | `S02_RisingStone` |
| 03 Crumbling Steps | floating steps +1 / +2 (1.2 wide) / +3 (1.4 wide) over a 10.25 pit, up to a +3 plateau | 4 solid steps, 0.75 high, no gaps | `S03_CrumblingSteps` |
| 04 Fallen Tree | 3.5 gap down 0.5 to a forest ledge | cedar topples; trunk is a sloped walkway | `S04_FallenTree` |
| 05 Windy Passage | 3 stones (1.6 wide), gaps 2.2–2.4; gusts push back **only while airborne** (calm 2.4 s → warning 0.7 s → gust 1.3 s) | continuous causeway, wind at 20 % | `S05_WindyPassage` |
| 06 Narrow Ledge | 1.0-wide ledge at +1, then +0.5 to the upper path | ledge grows into a 5.2-wide shelf (+0.75 steps) | `S06_NarrowLedge` |
| 07 Shrine Approach | one final 3.0 jump | three stepping stones rise; walk across | `S07_ShrineApproach` |
| Shrine | torii, hall, bell; press **E / S / ↓ / Enter** under the bell | — | — |

Checkpoints (they only move forward): before the bridge, before the pit, then `Checkpoint_03`…`_07` and `Checkpoint_Shrine`, each on solid ground before its challenge.

## Lucky-number rules (as implemented)

- Every fall adds 1 to the counter (`GameState`). A fall into a section's pit repairs only that section's obstacle (its `FallZone` names it).
- Each obstacle repairs once, and repairs last for the whole run.
- On the 7th fall, `GameState` repairs every obstacle. With everything repaired the level is one continuous surface from start to bell, with steps no taller than 0.75. The validator checks this.
- Falls after the 7th still count, but there is nothing left to fall into. Walking off the far left counts a fall and repairs nothing.
- The ending works with any number of falls. Restart reloads the scene, which resets the obstacles, checkpoints and counter.

## Manual test checklist (Unity Editor)

Run **Validate Full Level** first; it should report PASSED.

- [ ] Walk from the start to the bell without falling (every section can be cleared).
- [ ] S03: fall from a step → only "repaired S03_CrumblingSteps" in the Console; stone steps rise; respawn at Checkpoint_03.
- [ ] S04: fall into the gap → the tree topples; walk across the trunk without snagging.
- [ ] S05: jump during calm (works) and into a gust (falls short). Wind streaks warn before each gust. After the repair, the causeway rises and the wind is weak.
- [ ] S06: land on the narrow ledge by letting go of the run key in the air. After the repair, the shelf grows; climb it with small hops.
- [ ] S07: make the final jump. After the repair, the stepping stones rise; walk across without jumping.
- [ ] Each repair names only its own ID in the Console; earlier repairs stay repaired after later falls.
- [ ] Checkpoints never move backward (walk back past an earlier one, fall, and respawn at the later one).
- [ ] Use **Debug ▸ Count A Fall** to reach 6 falls, then fall once: every remaining obstacle repairs (fall 7). Walk to the bell with no hard jumps (attempt 8).
- [ ] Ring the bell with 0 falls, with 3, and with 7+: eight distinct rings, the bell swings, the second eye is painted, and the card shows the right count.
- [ ] Restart (button, E or Enter): the counter is 0, all obstacles are broken again, and you start at the beginning.
- [ ] The Hierarchy shows one each of: Daruma, GameState, Main Camera, HUD, EventSystem, and each Section root.
- [ ] Console: no new errors. A WebGL build plays the bell sounds after the first key press.

## Placeholders to replace later (all marked `_placeholder` or "(placeholder)")

`Art/Obstacles/spr_obs_tree_cedar_placeholder.png`, `Art/Props/spr_prop_torii_placeholder.png`,
`Art/Props/spr_prop_shrine_hall_placeholder.png`, `Art/Props/spr_prop_bell_placeholder.png`, `Art/FX/fx_wind_streak_placeholder.png`,
`Audio/sfx_bell_ring_01…08_placeholder.wav` (synthesised bells, yo pentatonic D E G A B), and the far backdrop extension (a mirrored copy of the temporary painting).
Reused existing art: stone modules, floating stone, underfill, pit shade, repair glow.

## Known limitations

- The narrow steps and ledge use the floating-stone sprite squashed horizontally (placeholder).
- The fallen trunk's painted top sits up to 5 cm below its collider near the cliff edge (not visible in play).
- The ending's English text uses the built-in font; the Japanese title is an image, so it renders in WebGL without a CJK font.
- With 16:9 framing assumed, the camera's right limit is computed for a 19.2-unit-wide view.

## Audio

Install with **Fall Seven ▸ Audio ▸ Install or Update Game Audio**, then save the scene. This adds one `Game_Audio` object; rerunning it replaces that object.

| Trigger (PlayerController event) | Sound | Notes |
|---|---|---|
| Scene start | `Assets/Issho__Together__source_3264238.wav` | Loops, fades in over 1.5 s at volume 0.35, and drops to 30 % while the shrine bell rings |
| `Jumped`: the moment the daruma leaves the ground | `Casual_Game_Jumps_source_2795776`, all 6 | Random, never the same clip twice in a row, ±5 % pitch |
| `Fell`: the tumble starts (fall zone or kill height) | `Magical Game Fall 1, 3, 4` | Random |
| `Respawned`: the daruma reappears at its checkpoint | `FallSevenRiseEight/Audio/sfx_respawn_rise.wav` | Made from `Magical Game Fall 5`: its first 0.75 s reversed so it rises, plus a short sparkle |

Volumes are in the Inspector on `Game_Audio` (GameAudio). Import settings are set for WebGL: the music is Vorbis, compressed in memory and loaded in the background; the effects are mono and decoded on load. Browsers hold back all audio until the first key press or click, so music starts on the first input in a WebGL build.
Record the licences for the music and sound packs before release (see GAME_DESIGN_DOCUMENT §asset provenance).
