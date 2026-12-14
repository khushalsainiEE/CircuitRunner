# Circuit Runner

A short 2D pixel-art speedrun platformer made in Unity.

A power surge has blown apart the lab's showcase circuit board. Pick a repair bot, collect the parts across three build steps (schematic, PCB, solder) and rebuild the board before the surge meter fills up. A full run takes about two minutes, and your best times are saved on your device.

## Features
- 3 levels, each one a step of building a circuit
- 7 playable bots, one for each electrical engineering specialization
- 5 abilities: Overclock, Double Jump, Multi-Bolt, Phase Shift and Jetpack
- Surge timer, enemies to stomp or zap, and moving platforms
- Score: 20 per zapped enemy, 40 per stomped enemy, 10 per part, plus a time bonus (100 for a run of 1:00 or less, 10 less for every 10 s after)
- Personal best-runs leaderboard (ranked by time, shows score)
- Original chiptune soundtrack and sound effects, all generated in code

## Controls
| Action | Keys |
|---|---|
| Move | A / D or Left / Right |
| Jump (hold for a higher jump) | Space, W or Up |
| Fire bolts | X or J |
| Phase Shift | Shift or K |
| Pause | Esc or P |
| Restart level | R |
| Mute music | M |
| Menus | Arrow keys, Enter, Esc, or the mouse |

## Running the project
1. Install Unity 6 (6000.x) through Unity Hub.
2. Open this folder as a project.
3. Open `Assets/Scenes/Main.unity` and press Play.

The game builds its levels from the text maps in `Assets/CircuitRunner/Scripts/Levels.cs`, so nothing needs to be placed in the scene.

## Project layout
| Path | Contents |
|---|---|
| `Assets/CircuitRunner/Scripts/` | Game code (C#) |
| `Assets/CircuitRunner/Editor/` | Editor tools: project setup, build menu, sprite importer |
| `Assets/Resources/Art/` | 16x16 pixel-art sprites |
| `tools/make_assets.py` | Python script that generates the sprites and level maps |
| `QA/` | Game spec, test cases, bug log and the automated smoke test |

## Testing
Build the Windows version (menu *Circuit Runner > Build Windows*), then run `QA/run_autotest.ps1`. It plays through the game with simulated input, checks 86 rules and prints PASS/FAIL for each.

## Credits
Made by Khushal Saini.
Font: [Press Start 2P](https://fonts.google.com/specimen/Press+Start+2P) by CodeMan38, SIL Open Font License (see `Assets/Resources/Fonts/PressStart2P_OFL.txt`).
