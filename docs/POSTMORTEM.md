Fall Seven, Rise Eight — Development Postmortem
Status: Working draft — finalize after game jam submission and playtesting.
Project: Official Unity Game Jam 2026
Developer / creative direction: Emily Sakurada
Engine: Unity 2D
Theme: Lucky Number
Project thesis: A platformer where failure changes the environment in the player's favor.

1. Project overview
Fall Seven, Rise Eight is a short Japanese-inspired platformer about a daruma attempting to reach a shrine bell. When the player falls into an obstacle, that obstacle repairs, creating a safer route on the next attempt. The mechanic reinterprets 七転び八起き (“fall seven times, rise eight”) and the auspicious symbolism of eight as a gameplay system rather than simply a visual reference.

Original constraint: Create a complete Unity game within a seven-day jam.
Final submission URL: To add
Final build/version: To add
Actual playtime: To measure
Total development time: To record
2. What went well (observed so far)
A focused mechanic emerged from iteration
The first design required seven scripted falls. Reframing the game as a continuous platformer with optional failure made the concept more interactive and allowed players to succeed in different numbers of attempts. The core thematic promise remained intact.
The vertical-slice-first approach worked
A small playable prototype proved the essential chain: fall → repair → respawn → retry. Testing it in Unity exposed a bridge-alignment problem early, before more obstacles depended on the same system.
AI-assisted Unity automation accelerated implementation
Claude generated C# scripts and an editor tool capable of assembling a Unity scene from the supplied assets. Hands-on Unity testing confirmed that the first repair interaction worked. Later modular additions were reported to function well.
Visual feedback improved consistency
The first exports drifted toward a flat vector style. Comparing them with the Figma concept and requesting watercolor-specific revisions helped establish a clearer production direction.
Git reduced iteration risk
The Unity project was pushed to GitHub before the remaining level was built, creating a recovery point for subsequent changes.
3. What was challenging (observed so far)
Translating concept art into sprites
Problem: Early production sprites did not fully match the painterly reference.
Response: Introduced an explicit watercolor revision pass and prioritized a few representative samples before generating more assets.
Aligning art and collision geometry
Problem: The repaired bridge looked suspended rather than anchored to terrain.
Response: Adjusted the bridge span and alignment and requested that the change be incorporated into the Unity scene builder, not just applied manually.
Keeping generated changes safe
Risk: A full-scene generator could replace working content or create duplicates.
Response: Adopted modular section organization, version-control checkpoints, and incremental testing.
GitHub authentication
Problem: Push access was denied because the wrong GitHub identity was active.
Response: Corrected the sign-in and restarted the editor before pushing successfully.
4. What still needs evaluation
Do not treat these as failures or successes until tested:
- Gameplay clarity: Can a first-time player understand why falling repairs the world?
- Balance: Is the level enjoyable without falling? Is the eighth attempt truly safe?
- Checkpoint quality: Does respawning minimize frustration without removing challenge?
- Visual readability: Can players distinguish gaps, safe surfaces, and repaired obstacles?
- Performance: Does the Unity WebGL build run smoothly in common browsers?
- Ending: Does the shrine bell sequence clearly reward both early and eighth-attempt success?
- Accessibility: Are controls, text, contrast, and non-color cues sufficient?
5. Human–AI collaboration reflection
This project used a human-directed AI-assisted workflow. The creative direction, mechanic decisions, visual standards, and in-engine acceptance tests were guided by the developer; AI tools supported code generation, editor automation, asset refinement, and documentation.

Questions to answer after submission:
1. Which AI-generated outputs saved the most time?
2. Which outputs required the most correction or rework?
3. What instructions prevented regressions most effectively?
4. Which Unity concepts became easier to understand through hands-on testing?
5. What would be built manually or differently in a future project?
6. What I would do differently next time — provisional
- Lock the gameplay camera scale and collision standards before generating a large art batch.
- Require a side-by-side comparison of approved concept art and production sprites.
- Maintain a single source of truth for current Unity scripts and scene-builder versions.
- Include an automated or repeatable smoke-test checklist for every new obstacle.
- Build a browser version early rather than waiting for final polish.
These are provisional recommendations; revisit them after the release.
7. Outcomes and evidence — complete after release
Measure	Result
Submitted by deadline?	Pending
itch.io URL	Pending
WebGL browser test	Pending
Number of playable hazards	Verify final build
Playtesters	To record
Median completion time	To measure
Bugs found / fixed	To record
Most common player confusion	To record
Most successful mechanic	To evaluate


8. Final reflection — write after submission
What I set out to create:
What I actually shipped:
Most important design decision:
Biggest technical lesson:
Biggest surprise:
What players responded to:
What I would improve with one more week:
What this project demonstrates in my portfolio:
The goal of this document is an accurate retrospective, not a polished success story. Record what actually happened—including bugs, compromises, and unfinished ideas.