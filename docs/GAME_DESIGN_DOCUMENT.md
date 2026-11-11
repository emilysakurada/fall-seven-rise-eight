















Fall Seven, Rise Eight (七転び八起き)
Game Design Document — Living Draft
Project: Official Unity Game Jam 2026
Theme: Lucky Number
Engine: Unity 2D / C#
Target: WebGL on itch.io
Developer / creative direction: Emily Sakurada
Status: Full level playable in Unity Editor; final QA and release pending
Document version: 1.0 — November 10, 2026

Design promise: Every fall makes the world a little kinder.

1. High concept
A small red daruma travels through a watercolor-inspired Japanese mountainside to reach a shrine bell. The player runs and jumps through a single side-scrolling level. When the daruma falls at an obstacle, that obstacle repairs or becomes easier. The change persists after respawn. Players can succeed with fewer than seven falls; after the seventh fall, remaining hazards are intended to become safe so the eighth attempt offers a lucky path to the shrine.

2. Theme and cultural inspiration
The Japanese proverb 七転び八起き (nanakorobi yaoki, “fall seven times, rise eight”) expresses persistence in the face of setbacks. The kanji 八 is also associated with expanding good fortune through its widening shape. The proverb itself is about resilience, not a literal lucky-number superstition. The game connects the jam's “Lucky Number” theme to an actual mechanic: seven falls can transform the route, and the eighth attempt is designed as a fortunate opportunity. Early success remains valid and celebrated.

3. Player experience and design pillars
Failure is progress: a fall repairs a hazard instead of merely resetting progress.
One changing world: the level is continuous; repairs persist during a run.
Readable, forgiving platforming: hazards are recognizable, jumps achievable, respawns safe.
Illustrated atmosphere: watercolor/gouache-inspired assets support the gameplay without hiding collision surfaces.
Small, complete scope: one character, one level, one destination, and a satisfying ending.
4. Core loop
Approach a platforming obstacle.
Attempt to cross it using movement and jump controls.
If successful, continue; no fall is required.
If the daruma falls, identify the responsible hazard, increment the fall count, and repair that hazard if not already repaired.
Respawn at a safe checkpoint with previous repairs preserved.
On the seventh fall, repair remaining dangerous obstacles (design requirement; verify against the latest Unity build).
Reach and interact with the shrine bell to finish.
Critical edge case: Repeated falls into the same hazard still count toward seven, but must not duplicate repair events or corrupt obstacle state.

5. Level outline
The planned continuous route uses seven repairable sections. Sections 01 and 02 were tested working; the remaining sections were subsequently generated and reported playable. Exact geometry, naming, and implementation should be checked against the final Unity scene.

Section	Original challenge	Persistent repair
01 — Broken Bridge	Missing or unsafe bridge span	Bridge restores across the gap
02 — Rising Stone	Deep pit	Stepping stone rises
03 — Crumbling Steps	Narrow or unstable stairs	Stable, wider steps
04 — Forest Crossing	Gap near a tree	Tree becomes a crossing
05 — Windy Passage	Difficult ledge / wind	Wind eases and/or landing widens
06 — Narrow Ledge	Difficult mountain jump	Ledge widens
07 — Shrine Approach	Broken final approach	Safe path appears
End point: Shrine bell. The planned ending includes eight bell strikes, completion of the daruma's second eye, and a short message. Verify which of these are present in the current build before marking complete.

6. Controls and camera
Horizontal movement: A/D or Left/Right (confirm final bindings).
Jump: Space (confirm final bindings).
Interact: E where used (confirm final bindings).
Pause: Esc if implemented.
Side-scrolling follow camera; boundaries extend to the shrine.
The daruma should feel responsive, with forgiving jumps and a wobbling/rolling character silhouette. The controller should avoid unpredictable physics that break scripted repairs.

7. Rules and state
Maintain a global fall count and per-hazard repair flags.
Repair only the obstacle responsible for a normal fall.
Preserve repairs across respawns.
Checkpoints must always respawn the player on solid terrain.
At seven falls, activate the global safety repair rule.
Allow zero-fall and low-fall victories.
Restart should reset the counter, repairs, checkpoints, and ending state.
Repair visuals and colliders must agree: a safe-looking bridge must actually be walkable.
8. Visual direction
Style: Japanese storybook watercolor with soft brushwork, muted atmospheric mountains, mossy stone, warm wood, gold repair accents, and a small vermilion daruma. The visual concept was planned in Figma and refined after early exports appeared too flat/vector-like.

Readability: foreground collision platforms need clear edges; background elements should remain subdued. Repaired obstacles should visibly connect to adjacent terrain. Character face and body layers should remain aligned during rotation.

Art pipeline: Figma concept → asset inventory → approved style samples → transparent Unity sprites → in-engine scale/readability review. Track source, licensing, and AI use for each asset.

9. Sound and atmosphere
Planned audio: subtle environmental ambience, jump/fall feedback, a magical repair cue, evolving weather, and a distinct shrine bell ending. Weather changes should be primarily cosmetic for this jam unless wind physics are already stable. Prioritize clarity and WebGL performance over complex audio systems.

10. Technical structure
The working prototype was created through Unity editor automation and then expanded with modular sections. Preserve one shared player, camera, game-state manager, and UI. Individual hazard sections should have unique IDs and separate original/repaired states. Scene builders must not silently overwrite working changes or create duplicate managers.

Version control: GitHub repository with stable commits/tags and feature branches. Keep Unity .meta files; ignore generated Library, Temp, Logs, and build folders.

11. Accessibility and usability
Readable text and UI contrast against painted backgrounds.
Obvious distinction between safe ground and gaps.
Forgiving controls and checkpoints to reduce unnecessary repetition.
Non-color-only cues for repaired obstacles (shape and structure change).
Clear control instructions and a restart path.
12. Release acceptance criteria
Complete playthrough from start to shrine in Unity.
Each obstacle repairs independently and remains repaired.
Repeated falls never duplicate objects or break counters.
Seventh fall safely repairs remaining hazards.
Eighth attempt is traversable; early completion also works.
All checkpoints respawn on solid ground.
Bridge/terrain artwork matches collider geometry.
Shrine ending triggers and restart works.
No blocking console errors.
WebGL build works in a browser, with audio and controls.
itch.io page includes controls, credits, and AI-use disclosure.
13. Scope boundaries
Must ship: functional level, repairs, checkpoints, shrine ending, WebGL build, credits.
Polish if time: weather transitions, ambient audio, parallax, richer repair animations, additional UI details.
Out of scope: combat, inventory, procedural levels, multiple worlds, complex enemy AI.

14. Open decisions
Confirm exact implemented obstacle names and geometry in the latest scene.
Confirm whether the global seventh-fall rule and ending are fully implemented or still need QA.
Confirm final Unity editor version and input bindings.
Record asset provenance and audio licenses before release.




⋮⋮⋮⋮⋮⋮⋮⋮