# Circuit Runner: how it works and what to do next

A 2D pixel-art platformer in Unity (C#). You're a small robot collecting circuit components (battery, resistor, capacitor) to power the exit door, across 3 levels.

## Unity in 2 minutes
- **Scene:** the world you're editing. Press **Play** (▶ at the top) to run it, and press it again to stop. Changes you make *while playing* are thrown away when you stop.
- **GameObject:** anything in the scene (player, a tile, the camera). Listed in the **Hierarchy** window.
- **Component:** a piece of behavior attached to a GameObject, shown in the **Inspector**. Examples: `SpriteRenderer` (draws an image), `Rigidbody2D` (gravity and physics), `BoxCollider2D` (solid shape), and your own C# scripts.
- **Don't edit scripts while the game is playing.** Unity reloads the code and the running game breaks: no sound, no jumping (that was BUG-005). This project now sets *Edit → Preferences → General → Script Changes While Playing* to **Stop Playing and Recompile**, so Play mode stops by itself. If the Console fills with red errors, press Play to stop, click **Clear**, and press Play again.
- **Console** window: where `Debug.Log` messages and errors appear. Every log line in this game starts with the build number, e.g. `[v0.1.0] Death #2 on level 1 ... Spikes`.

## Where things are
| Path (inside `Assets/`) | What it is |
|---|---|
| `CircuitRunner/Scripts/Levels.cs` | The 3 levels as text maps. One character = one tile. **Edit these to change levels.** |
| `CircuitRunner/Scripts/Game.cs` | Builds the level from the map, tracks parts/deaths/time, camera, sounds, HUD, QA tools |
| `CircuitRunner/Scripts/PlayerController.cs` | Running and jumping (coyote time, jump buffer, short hops, riding platforms) |
| `CircuitRunner/Scripts/LevelObjects.cs` | Pickups, door, moving platforms, spark enemy, hazards |
| `CircuitRunner/Scripts/Controls.cs` | Keyboard input, plus `Controls.Sim`, the fake keyboard the autotest uses |
| `CircuitRunner/Scripts/Menus.cs` | Title, main menu, settings, character and ability select, story intro |
| `CircuitRunner/Scripts/Pause.cs` | Pause menu, Story Log, talking sounds, recovery after a script reload |
| `CircuitRunner/Scripts/Characters.cs` | The 7 bots, the 5 abilities and the story lines |
| `CircuitRunner/Editor/PixelArtImporter.cs` | Makes every PNG in `Resources/Art` import as sharp pixel art |
| `Resources/Art/*.png` | 16×16 sprites. Open them in any pixel editor (Aseprite, Piskel, LibreSprite) and redraw them |
| `tools/make_assets.py` (outside Assets) | Regenerates the default art and `Levels.cs` |

The game builds itself when you press Play, so there's nothing to drag into the scene.

## Easy first changes (to make it yours)
1. **Tune the feel:** in `PlayerController.cs`, change `moveSpeed` or `jumpVelocity`, press Play and feel the difference. Write down what you changed. That's a test cycle.
2. **Edit a level:** in `Levels.cs`, move a `B` or add `^^` spikes. Keep every row the same length.
3. **Add a 4th level:** copy a level block in `Levels.cs` and change it. The game picks it up automatically.
4. **Redraw a sprite:** open `Resources/Art/player_idle.png` in Piskel (free, in the browser) and save over it.
5. **Bump `BuildVersion`** in `Game.cs` every time you change something you'll test (v0.1.1, v0.1.2 …).

## QA workflow (this is the resume part)
Files are in `QA/`:
1. Read `Game_Spec.md`. It's the "system specification".
2. `Test_Cases.csv` has 10 starter cases. **Write the rest yourself** (aim for 30+: each rule, each level, edge cases like jumping at the exact edge of a platform, holding both A and D, pressing R on the win screen, resizing the window). Open it in Excel or import it into a Jira/Zephyr test project.
3. Run every case, fill in *Actual Result* and *Status*, and log failures in Jira with `Bug_Report_Template.md`. Attach the F12 screenshot and the Console lines.
4. After a fix, bump the build number and **re-run all cases** (regression). Record which build each result came from.
5. After you publish the WebGL build, run the cases again on the live build in a second browser (post-release testing).

6. **Automated smoke test:** in Unity use *Circuit Runner → Build Windows*, then right-click `QA/run_autotest.ps1` → *Run with PowerShell*. It plays through all levels, presses keys through a fake keyboard to test jumping and every ability, checks 78 rules and prints PASS/FAIL. Run it after every change, before your manual regression pass.
7. `QA/Bug_Log.csv` already holds the bugs and improvements found so far (BUG-001 to BUG-007, IMP-001 to IMP-017). Copy them into Jira for practice.

Keep a short testing log as you go (date, build, what you tested, what you found). That's "logs documenting testing phases and defects" from the job posting, and it's what you'll talk about in the interview.

## Talking points for the interview
- Levels are data (text maps), so a designer can change a level without touching code. That's also why regression tests matter after every level edit.
- Every log line and screenshot carries the build number, so each bug report can be traced to the build it came from.
- BUG-005 is a good story: the old smoke test passed 41/41 while the controls were broken, because it never pressed a key. The fix was to add a simulated keyboard and test what the player actually does (jump height, airtime, speed). A green test suite only proves what it checks.
- The F1 debug overlay shows position, velocity and grounded state. It helps you reproduce movement bugs precisely instead of saying "the jump felt weird".
