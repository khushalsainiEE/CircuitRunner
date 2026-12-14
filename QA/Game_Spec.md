# Circuit Runner: game spec (build v0.6.0)

Write test cases from this page. If the game does something this spec doesn't say, or the reverse, that's a bug or a spec gap. Log it either way.

## Story
A power surge blew the prototype board apart. You are BOLT, a repair bot. Collect every part in each level before the SURGE meter hits 100% and the circuit overloads. Each level is one step of building a circuit:

| Level | Step | Theme | Surge limit | Parts | New thing introduced |
|---|---|---|---|---|---|
| 1 | Design the Schematic | Blueprint | 75 s | 3 | Platforms, a gap, spikes, one spark enemy (stomp it) |
| 2 | Lay Out the PCB | Green circuit board | 90 s | 3 | Zap Coil power-up, moving platform |
| 3 | Solder & Power Up | Hot metal | 120 s | 4 | Vertical lift, two enemies, a pit on the high ground |

After level 3 the 10 collected parts fly onto a board, the copper traces light up, an LED turns on, and an LED screen scrolls "THANK YOU FOR PLAYING CIRCUIT RUNNER * MADE BY KHUSHAL SAINI * FEEDBACK? …". Total time, deaths and sparks defeated are shown. Enter returns to the title.

## Menus and characters (v0.4.0)
1. **Title:** the seven bots bounce in a wave and "PRESS ANY KEY" blinks. Any key or a mouse click opens the main menu. Nothing else starts a run.
2. **Main menu:** START RUN, BEST RUNS, SETTINGS, ABOUT, QUIT (QUIT is hidden in the browser build). Up/Down or the mouse select; Enter or a click confirms; Esc/Backspace goes back.
3. **Choose your specialization (step 1 of 2):** Left/Right, the arrows or a click on the bot row picks one of 7 bots, each with its own colors, antenna and chest emblem:
   QUBIT (Quantum Engineering), VOLTA (Power Electronics), WAFER (Semiconductors), GRID (Power Systems), BYTE (Computer Engineering), FOURIER (Signals & Systems), ECHO (Communications).
4. **Choose your ability (step 2 of 2):**
   | Ability | Effect |
   |---|---|
   | Overclock | Run speed x1.25 |
   | Double Jump | One extra jump in mid-air (90% height), reset on landing |
   | Multi-Bolt | Starts with the zapper; each shot fires 3 bolts (straight, up-angled, down-angled); never lost on death |
   | Phase Shift | Shift or K: 2 s where sparks and spikes don't hurt (pits still do); 6 s recharge; bot turns see-through and bluish |
   | Jetpack | Hold jump while falling: thrust up for up to 1.2 s of fuel; refuels on the ground; flame shows under the bot |
5. **Story intro:** 7 dialogue lines between the Lab AI and the chosen bot (setting, what that bot is fighting for, the 9 AM deadline, a hint for the chosen ability, the bot's catchphrase). Text types out; Enter or a click shows the full line, then the next line. Hold Space for 1 s to skip the rest. Esc goes back to ability select.
6. **Settings:** music volume 0-10, sound effects 0-10, screen shake on/off. Saved between sessions. M still mutes the music anywhere.
7. **Best runs:** top 10 runs with time, bot, ability, deaths and sparks; runs completed on this device.
8. **About:** what the game is, who made it, font credit, build number.
9. The last chosen bot and ability are remembered and shown on the main menu.
10. The HUD shows the ability: FAST, 2X JUMP, Phase Shift recharge bar ("SHIFT/K" when ready, "GHOST!" while active), Jetpack fuel bar.
10a. **Score (v0.6.0):** bolt kill 20, stomp kill 40, each part 10. Time bonus at the end of a full run: 100 if the run time is 1:00 or less, minus 10 for every started 10 s after that, never below 0. Dying or RESTART LEVEL takes away the kill points earned on that attempt (the enemies come back). The HUD shows the live score (kills + parts); the ending shows the final score with its breakdown. The leaderboard is still ranked by time and shows each run's score ("-" for runs saved before v0.6.0).
11. The ending marquee starts with "<BOT> THE <SPECIALIZATION> BOT SAVED THE SHOWCASE BOARD". Leaderboard rows show the bot.
12. **Talking sounds (v0.5.0):** while a story line types out, a short blip plays every other letter (not on spaces). The Lab AI has a low, slightly falling blip; each bot has its own pitch (QUBIT 880 Hz, VOLTA 620, WAFER 760, GRID 520, BYTE 820, FOURIER 700, ECHO 980).

## Pause menu (v0.5.0)
1. Esc or P during a level or its intro card pauses: time, enemies and platforms stop, the controls are ignored, and the level music keeps playing at half volume. The paused level stays visible behind the menu with the HUD.
2. The menu shows the bot, ability, step, time and deaths, and these options:
   | Option | Result |
   |---|---|
   | RESUME (also Esc / P) | Back to the level, same time |
   | RESTART LEVEL | This level starts over with its intro card; the timer goes back to what it was when the level started; deaths stay |
   | RESTART RUN | Step 1 again; time, deaths and sparks go to zero; same bot and ability |
   | CHANGE BOT / ABILITY | Opens character select; time, deaths and sparks go to zero; the run starts over after choosing |
   | STORY LOG | Every line of the intro: the speaker's portrait, their name in their color (Lab AI green, each bot in its own color) and the line in white. Up/Down or the mouse wheel scrolls |
   | SETTINGS | Same settings as the main menu; Back returns to the pause menu |
   | ABOUT | Same About screen; Back returns to the pause menu |
   | QUIT TO MAIN MENU | Ends the run (not saved) and opens the main menu |
3. Leaving the pause menu by any option always restores normal game speed.
4. **Warnings (v0.5.1):** RESTART LEVEL, RESTART RUN, CHANGE BOT / ABILITY and QUIT TO MAIN MENU first open a warning that says what will be lost (for Restart Level it shows the exact time the timer goes back to). "NO, GO BACK" is selected by default; Esc also goes back. Nothing changes until YES is chosen.

## Controls
| Action | Keys |
|---|---|
| Move | A / D or Left / Right arrows |
| Jump | Space, W or Up arrow. Tap for a short hop, hold for a full jump |
| Zap (only with the Zap Coil) | X or J |
| Start, skip level intro, play again | Enter |
| Restart level | R |
| Pause menu | Esc or P |
| Phase Shift | Left/Right Shift or K |
| Music on/off (remembered between sessions) | M |
| Debug overlay (build, position, velocity, grounded, zap, surge, FPS) | F1 |
| Save a screenshot for a bug report | F12 |

## Rules
1. The title screen only waits for a key; runs start from START RUN in the main menu (see Menus and characters).
2. Each level opens with an intro card (step number, step name, surge limit) for about 3 s, or until Space or Enter is pressed (v0.5.1). The Space press that skips the card is not also a jump. The surge meter and the player are frozen during the card.
3. The HUD shows the step name, one icon per part (dim until collected), total time, deaths, sparks defeated and the SURGE meter.
4. The SURGE meter fills from 0% to 100% over the level's surge limit. Above 75% it turns red, flashes and beeps once per second. Above 85% the camera shakes. At 100% the level restarts with the banner "OVERLOAD! THE CIRCUIT FRIED" and a death is added.
5. The exit door shows a red light while locked and a green light once every part is collected, with the message "CIRCUIT CLOSED! GET TO THE EXIT DOOR". Touching a locked door does nothing.
6. Touching spikes or the side of a spark enemy, or falling into a pit, kills the player: the level restarts, the parts come back, the surge meter resets, DEATHS goes up by 1 and the Zap Coil is lost. A bot still standing in spikes or a spark when Phase Shift ends dies the same way.
7. Landing on top of a spark enemy defeats it and bounces the player up.
8. Collecting the Zap Coil turns BOLT's visor yellow and shows "ZAP COIL! PRESS X OR J TO FIRE". Bolts fly straight, defeat the first enemy they hit, stop at walls, and can be fired at most once every 0.3 s. The Zap Coil carries over to the next level until the player dies.
9. Pressing R restarts the level without adding a death.
10. Every finished run is saved on this device (PlayerPrefs: registry on Windows, browser storage on WebGL). The ending shows a "YOUR BEST RUNS" panel on the right: the 5 fastest runs (time, bot, deaths, sparks, and the ability in brackets on a second line; ties broken by fewer deaths), this run highlighted in yellow, "NEW PERSONAL BEST!" when it ranks #1, otherwise "THIS RUN: #n OF total", and the number of runs completed. Up to 20 runs are kept. In the Editor, *Circuit Runner → Clear My Best Runs* resets it.
11. Soundtrack: an original chiptune theme (Music.cs) plays everywhere. Title: calm version, no drums. Levels: full version at 150 BPM; it keeps playing through deaths and level changes. When SURGE passes 75% the music speeds up and rises in pitch, and returns to normal after a restart. Ending: triumphant version. Clearing a level plays a short rising jingle; dying plays a short falling jingle.
12. The timer runs during levels (not during intro cards or the title), keeps counting across levels and deaths, and stops at the ending.

## Movement
- Run speed: 6 tiles/second. The jump reaches about 2.8 tiles.
- The player can jump up to 0.1 s after walking off a ledge ("coyote time").
- A jump pressed up to 0.12 s before landing still happens ("jump buffer").
- No double jump in mid-air unless the Double Jump ability is chosen.
- The player rides moving platforms and lifts without sliding off.
- Jumping off a moving platform keeps its sideways speed, which fades slowly in the air. Jumping off a rising lift adds its upward speed.
- The player can't leave the level through its left or right edge.
- Footstep sounds play while running and a thud plays on hard landings.

## Platforms
Unity Editor (Windows), Windows build, and the WebGL build in the browser once exported.

## Automated smoke test
Run the Windows build with `-autotest`. It checks 86 rules and writes PASS/FAIL lines to the log. Exit code 0 means everything passed. See README.
- **Flow checks:** menus, story, every level (door starts locked, parts open it, death resets parts and surge, bolts defeat enemies), the ending and the leaderboard.
- **Input checks (v0.5.0):** the test presses keys through a simulated keyboard (`Controls.Sim`) and lets the real physics run. Every bot jumps; tap vs hold jump height; walking speed and footsteps; Overclock speed; Double Jump height; Jetpack airtime, fuel and refuel; Multi-Bolt fires 3 bolts; Phase Shift ignores spikes and the spikes kill once it ends; walking into the level 1 pit kills the bot; every pause menu option; recovery after a script reload.
