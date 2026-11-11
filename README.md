# 七転び八起き — Fall Seven, Rise Eight

**A watercolor-inspired 2D platformer where every fall makes the world a little kinder.**

Developed for the **Official Unity Game Jam 2026**, inspired by the theme *Lucky Number*.

**Engine:** Unity 6 (2D)  
**Language:** C#  
**Platform:** WebGL (planned)  
**Genre:** 2D Platformer / Environmental Puzzle  
**Development:** Solo, AI-assisted  
**Status:** Playable development build — Version 0.1

---

## About the Game

*Fall Seven, Rise Eight* (七転び八起き) follows a small daruma doll on a journey through a Japanese-inspired mountainside landscape.

Its goal is simple: reach the shrine at the end of the path and ring the sacred bell.

But the journey is filled with broken bridges, dangerous gaps, unstable platforms, and other obstacles.

Unlike traditional platformers, falling isn't simply a setback.

**Every time the daruma falls, the world changes to help it succeed.**

Bridges repair themselves. New platforms emerge. Dangerous pathways become safer.

The environment remembers the player's struggles, transforming failure into progress.

Players can complete the game with fewer than seven falls. However, after the seventh fall, the remaining obstacles are repaired, making the eighth attempt the daruma's lucky opportunity.

The game explores perseverance, fortune, and the idea that success can emerge from repeated setbacks.

## Cultural Inspiration

The title comes from the Japanese proverb:

**七転び八起き (ななころびやおき)**

*Fall seven times, rise eight.*

The proverb expresses resilience and the determination to keep going despite adversity.

The number eight (八) also holds positive cultural significance in Japan. Its widening shape is associated with expanding prosperity and good fortune.

These ideas inspired the game's central mechanic.

Rather than treating failure as punishment, the game uses each fall to improve the world.

## Core Gameplay

Players guide the daruma through a single continuous side-scrolling level.

The game includes:

- 2D platforming with movement and jumping.
- Multiple environmental obstacles.
- Persistent world repairs triggered by falling.
- Checkpoints and respawning.
- A fall counter and lucky-number progression.
- A shrine destination and completion sequence.
- Watercolor-inspired Japanese environments.

### The World-Repair Mechanic

Each obstacle has an original and repaired state.

When the daruma falls into an obstacle, the game identifies the corresponding hazard and triggers a repair.

The repair remains active for the rest of the run.

Examples include:

| Obstacle | Transformation |
|---|---|
| Broken Bridge | Missing sections are restored |
| Deep Pit | A stepping platform rises |
| Crumbling Steps | Unstable steps become safe |
| Forest Crossing | A fallen tree creates a bridge |
| Windy Passage | The crossing becomes easier |
| Narrow Ledge | A safer landing surface appears |
| Shrine Approach | The final path is restored |

The player is not required to fail at every obstacle.

### The Eighth Attempt

The number eight is central to the gameplay.

After seven falls, the remaining obstacles are repaired, creating a safer route to the shrine.

The player may reach the shrine earlier through skill, but the eighth attempt represents the game's central idea: persistence creates opportunity.

## Controls

| Input | Action |
|---|---|
| A / D or Arrow Keys | Move |
| Space | Jump |
| E | Interact, where applicable |
| Esc | Pause, if enabled |

*Controls should be verified against the final Unity build before release.*

## Art Direction

The visual direction is inspired by traditional Japanese watercolor and gouache illustration.

The environment uses:

- Soft atmospheric mountain backgrounds.
- Hand-painted stone platforms.
- Moss-covered terrain.
- Traditional Japanese architectural elements.
- Seasonal and weather-inspired environmental details.
- A red daruma protagonist with expressive facial animations.

The visual goal is to create a small, playable Japanese storybook.

### Visual Development

Figma was used for concept development, visual planning, and art-direction consistency.

The production process involved translating the illustrated concept into modular Unity-compatible sprites.

The design prioritizes gameplay readability while preserving the atmosphere of the original artwork.

## Technical Design

The game is developed in Unity 6 using C#.

### Key Systems

**Player Controller**

Handles character movement, jumping, and animation behavior.

**Game State Management**

Tracks player falls, progression, and game completion.

**Repairable Obstacles**

Each obstacle has a unique identifier and an independent repair state.

**Respawn and Checkpoint System**

Returns the player to a safe location while preserving world changes.

**World Transformation**

Updates environmental objects in response to player failure.

**Unity Editor Automation**

Custom editor scripts assist with assembling gameplay sections and configuring scene objects.

### Level Architecture

The game uses one continuous side-scrolling level rather than multiple separately loaded stages.

Gameplay sections share the same player controller, camera, and game-state systems.

This modular structure allows new obstacles to be added without rebuilding existing gameplay.

## Development Process

The project was developed during a seven-day game jam using an iterative, AI-assisted workflow.

### Phase 1 — Concept and Design

- Interpreted the Lucky Number theme through Japanese cultural symbolism.
- Developed the daruma protagonist and perseverance-based gameplay concept.
- Created the initial game design document.
- Planned the continuous level and world-repair system.

### Phase 2 — Visual Development

- Established the watercolor-inspired art direction.
- Developed visual concepts in Figma.
- Created an asset inventory and production specifications.
- Refined sprites for visual consistency and Unity compatibility.

### Phase 3 — Unity Prototype

- Implemented daruma movement and jumping.
- Built the first repairable bridge.
- Tested falling, repairing, and respawning.
- Adjusted bridge geometry and collider alignment.

### Phase 4 — Level Development

- Expanded the prototype into a continuous platforming level.
- Added additional repairable obstacles.
- Implemented checkpoint and progression systems.
- Connected the gameplay to the shrine destination.

### Phase 5 — Polish and Release

In progress:

- Final gameplay testing.
- Visual and audio polish.
- WebGL build validation.
- itch.io submission.

## AI-Assisted Development

This game was developed through a human-directed, AI-assisted workflow.

**Human responsibilities included:**

- Game concept and creative direction.
- Core mechanic design and gameplay decisions.
- Cultural research and thematic interpretation.
- Art direction and visual review.
- Unity integration and hands-on testing.
- Iterative feedback, debugging, and quality assurance.

**AI assistance included:**

- C# code generation and development support.
- Unity editor automation.
- Asset production and refinement.
- Technical documentation.
- Design iteration and troubleshooting.

Tools used during development include Claude, ChatGPT, Figma, Unity, and Visual Studio Code.

AI-generated and third-party assets will be documented in the final release credits.

## Project Structure

The Unity project follows a standard project structure:

```text
FallSevenRiseEightGame/
├── Assets/
│   └── FallSevenRiseEight/
│       ├── Art/
│       ├── Physics/
│       ├── Scenes/
│       └── Scripts/
├── Packages/
├── ProjectSettings/
├── .gitignore
└── README.md
```

The folder structure may evolve during development.

## Installation and Development

1. Clone the repository.
2. Open the project in Unity Hub.
3. Use the Unity 6 editor version specified by the project.
4. Allow Unity to import the required assets and packages.
5. Open the main gameplay scene.
6. Press Play to test the game.

If the scene is generated through a custom Unity editor tool, follow the project's scene-building instructions.

## Current Status

**Version 0.1 — First Complete Playable Build**

The main gameplay level has been assembled and tested in the Unity Editor.

Final polish, browser testing, and release preparation remain in progress.

## Credits

**Game Design, Creative Direction, Development Integration, and Testing:** Emily Sakurada

**AI-Assisted Development:** Claude and ChatGPT

**Visual Design and Planning:** Figma

**Game Engine:** Unity

Additional artwork, sound, and external asset credits will be included as they are finalized.

## Links

- **Game Jam:** https://itch.io/jam/official-unity-game-jam-2026
- **Portfolio:** https://sakuradaworks.com
- **Playable Game:** Coming soon

---

*Sometimes, falling is how we find our way forward.*

**七転び八起き — Fall Seven, Rise Eight**