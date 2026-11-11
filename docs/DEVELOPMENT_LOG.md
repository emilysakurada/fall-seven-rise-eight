Fall Seven, Rise Eight — Development Log
Project: Official Unity Game Jam 2026
Purpose: Record design decisions, implementation milestones, tests, issues, and next actions.
Note: Dates below are based on our documented conversations. They are not a complete commit history; consult Git for exact changes.
November 6–7, 2026 — Theme and concept
Milestone: Chose the daruma concept for the “Lucky Number” theme.
- Explored Japanese cultural associations with numbers and the proverb 七転び八起き.
- Initial proposal: seven scripted falls would transform a shrine path before an eighth rise.
- Revised the concept to a single Mario-like platforming level: falls are optional, and the specific obstacle responsible for a fall repairs itself.
- Decided that the player may win with fewer than seven falls; the seventh fall should repair remaining obstacles so the eighth attempt becomes a fortunate route.
Why this changed: A player-driven platformer offers more agency and replayability than seven mandatory scripted transformations, while keeping one reusable environment.
November 7, 2026 — Preproduction and art direction
Milestone: Drafted GDD, level map, obstacle sequence, and Unity architecture.
- Established the shrine bell as the destination and the daruma's second painted eye as a possible ending motif.
- Chose watercolor/gouache-inspired Japanese storybook visuals.
- Used Figma for concept planning and an asset inventory for production tracking.
- Reviewed early sprite exports and identified a mismatch: they looked flatter than the approved concept.
- Requested watercolor revisions to terrain, bridge, and daruma assets.
Lesson: A beautiful concept image does not automatically translate into consistent production sprites. Compare exports at gameplay scale before approving a full batch.
November 7, 2026 — First Unity vertical slice
Milestone: Claude produced a Unity package containing C# scripts, sprites, and an editor scene builder.
- Prototype scope: daruma movement and jumping, a broken bridge, fall detection, repair, respawn, camera, and UI.
- The scene-builder workflow assembled the first playable test in Unity.
- The package was inspected, but its actual runtime behavior was not confirmed until later hands-on testing.
Risk identified: Scene-generation tools can overwrite manual scene changes if they rebuild rather than extend existing content.
November 10, 2026 — Bridge prototype validated
Milestone: Played the Unity vertical slice successfully.

Observed in Unity:
- The daruma moved through the scene.
- Falling through the broken bridge triggered a gold repair effect.
- The bridge repaired and the daruma respawned.
Issue: The bridge initially appeared to float above the gap rather than connect naturally to the stone platforms.

Resolution: Requested that Claude extend and align the bridge with the terrain and update the builder so the adjustment would persist. The revised bridge was subsequently reported to look good.
November 10, 2026 — GitHub repository established
Milestone: Set up Git version control and successfully pushed the Unity project.

Issue: Initial push returned HTTP 403 because GitHub authentication used the Baylor account instead of the personal account owning the repository.

Resolution: Restarting VS Code allowed the corrected sign-in to take effect; the push succeeded.

Lesson: Verify both the Git remote and the authenticated GitHub identity. Commit working milestones before AI-generated changes.
November 10, 2026 — Section 02 completed
Milestone: Added the Rising Stone pit to the existing continuous level.
- Section 01 bridge remained intact.
- Section 02 was reported working in Unity.
- Adopted modular additions rather than a separate Unity scene for each obstacle.
Next action at that point: Expand the remaining level without duplicating managers or overwriting the working sections.
November 10, 2026 — Full playable level reported
Milestone: Claude generated the remaining level sections; hands-on feedback reported that the full level worked well.

Confirmed from feedback: The level expansion was successful enough to play and evaluate.

Not yet independently documented: Results of all edge-case tests, exact ending behavior, WebGL performance, and the seventh-fall global repair rule.

Next actions:
- [ ] Commit and tag the complete playable milestone (v0.1-playable if not already used).
- [ ] Test zero-fall, few-fall, seventh-fall, and repeated-fall routes.
- [ ] Test the shrine ending and restart.
- [ ] Check all section boundaries, colliders, and camera transitions.
- [ ] Add sound, weather, and visual polish only after gameplay QA.
- [ ] Produce and test a WebGL build.
- [ ] Prepare itch.io page, credits, and AI disclosure.
Future entry template
YYYY-MM-DD — Milestone title
Goal:
Changes made:
Tests performed and results:
Issues found:
Decisions and rationale:
Git commit / tag:
Next action:
Suggested evidence to collect
- Screenshot of the original bridge prototype.
- Before/after bridge repair screenshots.
- Figma concept compared with approved watercolor sprites.
- Full-level screenshot or short playthrough capture.
- Git commit/tag references for key milestones.
- Browser screenshot of the submitted WebGL build.