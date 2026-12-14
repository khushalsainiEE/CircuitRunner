using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CircuitRunner
{
    // Runs the whole game: title and story, building levels from Levels.cs, the surge meter, parts,
    // power-ups, camera, sounds, HUD and the board-assembly ending. It creates itself when you press Play.
    public partial class Game : MonoBehaviour
    {
        public const string BuildVersion = "v0.6.0"; // bump this every build you test, and put it in bug reports
        public const string Credit = "MADE BY KHUSHAL SAINI";
        public const string FeedbackLine = "FEEDBACK? LINKEDIN.COM/IN/KHUSHAL-SAINI1";
        public static Game I { get; private set; }

        // Each level is one step of building a real circuit.
        static readonly string[] StepTitles = { "DESIGN THE SCHEMATIC", "LAY OUT THE PCB", "SOLDER & POWER UP" };
        static readonly string[] StepLines =
        {
            "Find the parts the schematic calls for.",
            "Carry them across the green board.",
            "Solder it all together before it overheats!"
        };
        static readonly float[] SurgeLimits = { 75f, 90f, 120f }; // seconds until the circuit overloads

        enum State { Title, Menu, About, Settings, BestRuns, SelectCharacter, SelectAbility, Story, LevelIntro, Playing, Paused, StoryLog, Finale }
        State state = State.Title;

        int levelIndex, deaths, sparksDefeated, mapHeight, mapWidth;
        // ---------- score ----------
        // Bolt kill 20, stomp kill 40, each part 10, plus a time bonus at the end:
        // 100 for a full run in 1:00 or less, 10 less for every 10 s (or part of it) after that.
        public const int BoltPoints = 20, StompPoints = 40, PartPoints = 10, MaxTimeBonus = 100;
        int boltKills, stompKills, levelStartBolt, levelStartStomp;
        static int TimeBonus(float t) => t <= 60f ? MaxTimeBonus : Mathf.Max(0, MaxTimeBonus - 10 * Mathf.CeilToInt((t - 60f) / 10f - 0.0001f));
        int KillScore => boltKills * BoltPoints + stompKills * StompPoints;
        int PartScore => (assembledParts.Count + (state == State.Playing || state == State.Paused ? PartsCollected : 0)) * PartPoints;
        int LiveScore => KillScore + PartScore;
        int FinalScore => KillScore + assembledParts.Count * PartPoints + TimeBonus(runTime);
        float runTime, levelTime, introTimer, fps = 60f, bannerUntil;
        int lastAlarmSecond = -1, inputFromFrame;
        bool showDebug, zapCarried, finaleDone;
        string bannerText = "", finaleCaption = "";
        Color bannerColor = Color.white;
        float ledScroll;

        Transform levelRoot;
        PlayerController player;
        ExitDoor door;
        Camera cam;
        AudioSource audioSource, musicSource;
        AudioClip musicTitle, musicLevel, musicFinale;
        bool musicMuted;
        const string MutedKey = "CircuitRunner.MusicMuted";
        Font pixelFont;
        readonly List<Pickup> levelPickups = new List<Pickup>();
        readonly List<string> assembledParts = new List<string>(); // sprite names, in the order collected
        readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        readonly Dictionary<string, (AudioClip clip, float volume)> sounds = new Dictionary<string, (AudioClip, float)>();
        readonly Dictionary<string, int> sfxPlayed = new Dictionary<string, int>(); // lets the autotest see which sounds fired

        int Theme => levelIndex % 3 + 1;
        float SurgeLimit => levelIndex < SurgeLimits.Length ? SurgeLimits[levelIndex] : 120f;
        float Surge => Mathf.Clamp01(levelTime / SurgeLimit);
        int PartsTotal => levelPickups.Count;
        int PartsCollected { get { int n = 0; foreach (var p in levelPickups) if (p != null && !p.gameObject.activeSelf) n++; return n; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            Controls.Sim.active = false; // statics survive between Play sessions when domain reload is off
            Controls.Sim.Reset();
            Time.timeScale = 1f;
            if (FindAnyObjectByType<Game>() == null) new GameObject("Circuit Runner").AddComponent<Game>();
        }

        void Awake()
        {
            I = this;
            Time.timeScale = 1f;
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                cam = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color32(14, 16, 26, 255);
            pixelFont = Resources.Load<Font>("Fonts/PressStart2P");

            InitAudio();

            LoadSettings();
            BuildLevel(0); // shown behind the title screen
            Debug.Log($"[{BuildVersion}] Circuit Runner started");
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-autotest") >= 0) StartCoroutine(AutoTest());
        }

        // Sound effects and the three soundtrack versions, all generated in code. Reuses the AudioSources
        // if they already exist (after a script reload).
        void InitAudio()
        {
            var sources = GetComponents<AudioSource>();
            audioSource = sources.Length > 0 ? sources[0] : gameObject.AddComponent<AudioSource>();
            musicSource = sources.Length > 1 ? sources[1] : gameObject.AddComponent<AudioSource>();
            sounds.Clear();
            sounds["jump"] = (Tone(330, 660, 0.12f), 1f);
            sounds["pickup"] = (Tone(880, 1320, 0.1f), 1f);
            sounds["door"] = (Tone(440, 880, 0.35f), 1f);
            sounds["die"] = (Music.DeathJingle(), 1f);
            sounds["level"] = (Music.LevelClearJingle(), 1f);
            sounds["step"] = (Noise(0.035f), 0.35f);
            sounds["land"] = (Tone(160, 60, 0.08f), 0.8f);
            sounds["zap"] = (Tone(1600, 500, 0.12f), 0.7f);
            sounds["pop"] = (Noise(0.15f), 1f);
            sounds["powerup"] = (Tone(300, 1500, 0.45f), 1f);
            sounds["alarm"] = (Tone(950, 950, 0.08f), 0.6f);
            sounds["tick"] = (Tone(1200, 1300, 0.03f), 0.5f);
            AddTalkSounds();

            // Soundtrack: the Circuit Runner theme (see Music.cs). Title, level and ending versions.
            musicTitle = Music.Title();
            musicLevel = Music.Level();
            musicFinale = Music.Finale();
            musicSource.loop = true;
            musicSource.clip = null; // UpdateMusic picks and starts the right one
            musicMuted = PlayerPrefs.GetInt(MutedKey, 0) == 1;
            musicSource.mute = musicMuted;
        }

        // ---------- automated smoke test ----------
        // Run a build with -autotest (see QA/README). It drives the game through every level without
        // keyboard input, checks the core rules, logs PASS/FAIL lines and quits with exit code 0 if all passed.

        int testsPassed, testsFailed;

        void Check(bool ok, string what)
        {
            if (ok) testsPassed++; else testsFailed++;
            Debug.Log($"[AUTOTEST] {(ok ? "PASS" : "FAIL")} {what}");
        }

        IEnumerator AutoTest()
        {
            Debug.Log($"[AUTOTEST] Starting smoke test on build {BuildVersion}");
            autotesting = true;
            Controls.Sim.active = true; // the test "presses keys" through Controls.Sim, never the real keyboard
            Application.runInBackground = true; // keep testing even if the window loses focus
            PlayerPrefs.DeleteKey(RunsKey);
            PlayerPrefs.DeleteKey(RunsPlayedKey);
            bool shots = Array.IndexOf(Environment.GetCommandLineArgs(), "-shots") >= 0;
            yield return new WaitForSeconds(shots ? 1f : 0f);
            if (shots) ScreenCapture.CaptureScreenshot("autotest_title.png");
            yield return null;
            Check(state == State.Title, "Game opens on the title screen");
            Check(musicTitle.length > 20f && musicLevel.length > 20f && musicFinale.length > 20f, $"Soundtrack versions rendered (level {musicLevel.length:F1}s)");
            Check(Music.Peak(musicLevel) > 0.2f && Music.Peak(musicLevel) <= 1f, "Level theme is audible and not clipping past full scale");
            Check(musicSource.clip == musicTitle, "Title screen plays the title version of the theme");
            int savedBot = PlayerPrefs.GetInt(PrefBot, 0);
            foreach (var d in Characters.All)
                foreach (var pose in new[] { "idle", "walk", "jump" })
                    if (Resources.Load<Texture2D>($"Art/player_{pose}_{d.code}") == null || Resources.Load<Texture2D>($"Art/player_{pose}_{d.code}_zap") == null)
                        Check(false, $"Sprite missing for {d.bot} ({pose})");
            Check(true, $"All {Characters.All.Length} bots have idle/walk/jump sprites");
            UpdateMenus(); // no key pressed: stays on title
            Check(state == State.Title, "Title waits for a key");
            state = State.Menu; menuIndex = 0;
            if (shots) { yield return new WaitForSeconds(0.3f); ScreenCapture.CaptureScreenshot("autotest_menu.png"); yield return null; yield return null; }
            ActivateMain(0);
            Check(state == State.SelectCharacter, "START RUN opens character select");
            discIndex = 5;
            if (shots) { yield return new WaitForSeconds(0.3f); ScreenCapture.CaptureScreenshot("autotest_character.png"); yield return null; yield return null; }
            state = State.SelectAbility;
            abilityIndex = (int)Ability.MultiBolt;
            if (shots) { yield return new WaitForSeconds(0.3f); ScreenCapture.CaptureScreenshot("autotest_ability.png"); yield return null; yield return null; }
            BeginStory();
            Check(state == State.Story && story.Count >= 5, $"Story intro starts ({story.Count} lines)");
            Check(story[2].speaker == Bot.bot, "Story has a line spoken by the chosen bot");
            if (shots) { yield return new WaitForSeconds(1.5f); ScreenCapture.CaptureScreenshot("autotest_story.png"); yield return null; yield return null; }
            Check(PlayerPrefs.GetInt(PrefBot, 0) == savedBot, "Autotest did not overwrite the saved bot choice");
            StartRun();
            Check(state == State.LevelIntro, "Finishing the story shows the level intro card");
            Check(player != null && player.ability == Ability.MultiBolt && player.hasZap && player.botCode == "ss",
                  "Player uses the chosen bot and ability (FOURIER, Multi-Bolt)");
            if (shots) { yield return new WaitForSeconds(0.2f); ScreenCapture.CaptureScreenshot("autotest_intro.png"); }
            int expectedParts = 0;

            for (int i = 0; i < Levels.All.Length; i++)
            {
                yield return new WaitForSeconds(0.3f);
                state = State.Playing;
                player.inputEnabled = true;
                yield return new WaitForSeconds(0.5f);
                if (shots) { ScreenCapture.CaptureScreenshot($"autotest_level{i + 1}.png"); yield return null; }
                Check(levelIndex == i, $"L{i + 1}: level index is correct");
                Check(PartsTotal > 0, $"L{i + 1}: level has parts ({PartsTotal})");
                Check(door != null && !door.IsOpen, $"L{i + 1}: exit door starts locked");
                Check(player != null && player.Grounded, $"L{i + 1}: player spawns standing on ground");
                Check(Surge > 0f && Surge < 0.1f, $"L{i + 1}: surge meter is running from zero");

                if (i == 0)
                {
                    Collect(levelPickups[0]);
                    int deathsBefore = deaths;
                    PlayerDied(player, "Autotest death");
                    yield return null;
                    Check(deaths == deathsBefore + 1, "L1: dying adds one death");
                    Check(PartsCollected == 0, "L1: dying resets collected parts");
                    Check(levelTime < 0.1f, "L1: dying resets the surge meter");
                }

                var enemy = levelRoot.GetComponentInChildren<Enemy>();
                if (enemy != null)
                {
                    int before = sparksDefeated;
                    FireBolt(enemy.transform.position + Vector3.left * 0.3f, 1f);
                    yield return new WaitForSeconds(0.1f);
                    Check(sparksDefeated == before + 1, $"L{i + 1}: a bolt defeats a spark enemy");
                    if (i == 0) Check(boltKills == 1 && KillScore == BoltPoints, "Score: a bolt kill is worth 20");
                }

                if (stompKills == 0)
                {
                    Enemy e2 = null;
                    foreach (var e in levelRoot.GetComponentsInChildren<Enemy>()) if (!e.Dead) { e2 = e; break; }
                    int k = KillScore;
                    if (e2 != null) { e2.Die("Stomped"); Check(stompKills == 1 && KillScore == k + StompPoints, "Score: a stomp kill is worth 40"); }
                }
                int ps = PartScore;
                foreach (var p in levelPickups.ToArray()) Collect(p);
                Check(PartScore == ps + PartsTotal * PartPoints, $"L{i + 1}: each part adds 10 to the score");
                Check(door != null && door.IsOpen, $"L{i + 1}: door opens after every part is collected");
                expectedParts += PartsTotal;
                LevelComplete(player);
            }

            float waited = 0f;
            while (!finaleDone && waited < 30f) { waited += Time.deltaTime; yield return null; }
            if (shots) { yield return new WaitForSeconds(2f); ScreenCapture.CaptureScreenshot("autotest_ending.png"); yield return new WaitForSeconds(0.5f); }
            Check(state == State.Finale && finaleDone, "Ending sequence finishes");
            Check(assembledParts.Count == expectedParts, $"Ending assembles every collected part ({assembledParts.Count}/{expectedParts})");
            Check(runRank == 0 && topRuns.Count == 1 && topRuns[0].id == currentRunId, "First finished run is #1 on the personal leaderboard");
            Check(LoadRuns()[0].bot == "FOURIER" && LoadRuns()[0].ability == (int)Ability.MultiBolt, "Saved run remembers the bot and ability");
            Check(LoadRuns().Count == 1 && runsPlayed == 1, "Finished run is saved and counted");
            Check(stompKills > 0, "Score: a stomp kill was tested");
            Check(LoadRuns()[0].score == FinalScore && FinalScore == KillScore + assembledParts.Count * PartPoints + TimeBonus(runTime), "Saved run keeps the final score");
            Check(TimeBonus(45f) == 100 && TimeBonus(60f) == 100 && TimeBonus(60.5f) == 90 && TimeBonus(70f) == 90 && TimeBonus(95f) == 60 && TimeBonus(160f) == 0 && TimeBonus(400f) == 0,
                "Time bonus: 100 up to 1:00, minus 10 per 10 s after, never below 0");
            PlayerPrefs.DeleteKey(RunsKey);
            PlayerPrefs.DeleteKey(RunsPlayedKey);

            yield return StartCoroutine(InputTests(shots));

            Debug.Log($"[AUTOTEST] DONE {testsPassed} passed, {testsFailed} failed");
            Application.Quit(testsFailed == 0 ? 0 : 1);
        }

        // ---------- input tests: real physics, simulated key presses ----------

        float testPeak, testAir;

        // Fresh copy of level 1 with the given bot and ability, player standing at the start.
        IEnumerator TestLevel(int bot, Ability ab)
        {
            Controls.Sim.Reset();
            Time.timeScale = 1f;
            discIndex = bot;
            abilityIndex = (int)ab;
            state = State.Playing;
            BuildLevel(0);
            yield return new WaitForSeconds(0.4f);
        }

        // Press jump and hold it for holdTime seconds (optionally a second press mid-air), then record the
        // highest point reached and the time spent in the air.
        IEnumerator TestJump(float holdTime, bool secondPress, float seconds)
        {
            float y0 = player.transform.position.y, t = 0f;
            bool second = false;
            testPeak = 0f; testAir = 0f;
            Controls.Sim.PressJump();
            while (t < seconds)
            {
                yield return null;
                t += Time.deltaTime;
                if (t >= holdTime) Controls.Sim.jumpHeld = false;
                if (player == null) break;
                testPeak = Mathf.Max(testPeak, player.transform.position.y - y0);
                if (!player.Grounded) testAir += Time.deltaTime;
                if (secondPress && !second && t > 0.3f) { second = true; Controls.Sim.PressJump(); }
            }
            Controls.Sim.Reset();
        }

        IEnumerator InputTests(bool shots)
        {
            Debug.Log("[AUTOTEST] Input tests: real physics with simulated key presses");

            // Every bot: sounds loaded, right sprite, and an actual jump off the ground.
            string[] wantSounds = { "jump", "step", "land", "die", "pickup", "zap", "powerup", "text_ai" };
            bool allSounds = true;
            foreach (var k in wantSounds) allSounds &= sounds.ContainsKey(k);
            foreach (var d in Characters.All) allSounds &= sounds.ContainsKey("text_" + d.code);
            Check(allSounds, $"All sound effects and talk blips are loaded ({sounds.Count})");
            Check(sounds["text_ai"].clip.name != sounds["text_qe"].clip.name && sounds["text_qe"].clip.name != sounds["text_pe"].clip.name,
                  "Lab AI and each bot talk in different pitches");

            float baseJump = 0f, baseAir = 0f;
            for (int i = 0; i < Characters.All.Length; i++)
            {
                var ab = (Ability)(i % Characters.Abilities.Length);
                if (ab == Ability.DoubleJump || ab == Ability.Jetpack) ab = Ability.Overclock; // plain jump here
                yield return TestLevel(i, ab);
                int jumps = SfxCount("jump");
                bool sprite = player.GetComponent<SpriteRenderer>().sprite.name.Contains("_" + Characters.All[i].code);
                yield return TestJump(99f, false, 1.4f);
                Check(sprite && testPeak > 2.3f && SfxCount("jump") == jumps + 1 && player.Grounded,
                      $"{Characters.All[i].bot}: jumps {testPeak:F2} tiles, plays the jump sound, lands");
                if (i == 0) { baseJump = testPeak; baseAir = testAir; }
            }

            // Short hop: tapping jump goes lower than holding it.
            yield return TestLevel(0, Ability.Overclock);
            yield return TestJump(0.1f, false, 1.2f); // a quick tap
            Check(testPeak < baseJump - 0.5f && testPeak > 0.4f, $"Tapping jump is a short hop ({testPeak:F2} vs {baseJump:F2} tiles)");

            // Walking: footsteps, normal speed vs Overclock.
            yield return TestLevel(1, Ability.MultiBolt);
            int steps = SfxCount("step");
            Controls.Sim.x = 1f;
            yield return new WaitForSeconds(0.4f);
            float normalSpeed = player.Velocity.x;
            Controls.Sim.Reset();
            Check(Mathf.Abs(normalSpeed - 6f) < 0.3f && SfxCount("step") > steps, $"Walking right moves at {normalSpeed:F1} tiles/s with footstep sounds");
            yield return TestLevel(1, Ability.Overclock);
            Controls.Sim.x = 1f;
            yield return new WaitForSeconds(0.4f);
            Check(Mathf.Abs(player.Velocity.x - 7.5f) < 0.3f, $"Overclock runs 25% faster ({player.Velocity.x:F1} tiles/s)");
            Controls.Sim.Reset();

            // Double jump
            yield return TestLevel(2, Ability.DoubleJump);
            int jumpsBefore = SfxCount("jump");
            yield return TestJump(99f, true, 2f);
            Check(testPeak > baseJump + 1.2f && SfxCount("jump") == jumpsBefore + 2, $"Double jump reaches {testPeak:F2} tiles (single {baseJump:F2})");

            // Jetpack: hold jump to keep flying, uses fuel, refuels on landing.
            yield return TestLevel(0, Ability.Jetpack);
            yield return TestJump(1.4f, false, 1.4f);
            Check(player.JetFuel < PlayerController.JetFuelMax * 0.9f, $"Jetpack burns fuel while jump is held ({player.JetFuel:F2}s left)");
            float waitLand = 0f;
            while (!player.Grounded && waitLand < 4f) { waitLand += Time.deltaTime; yield return null; }
            testAir += waitLand;
            Check(testAir > baseAir + 0.6f, $"Jetpack keeps the bot in the air longer ({testAir:F2}s vs {baseAir:F2}s)");
            yield return new WaitForSeconds(0.8f);
            Check(player.JetFuel >= PlayerController.JetFuelMax - 0.01f, "Jetpack refuels after landing");

            // Multi-Bolt fires three bolts
            yield return TestLevel(5, Ability.MultiBolt);
            int zaps = SfxCount("zap");
            Controls.Sim.PressFire();
            yield return null; yield return null;
            Check(FindObjectsByType<Bolt>(FindObjectsSortMode.None).Length == 3 && SfxCount("zap") == zaps + 1, "Multi-Bolt fires 3 bolts with one press");

            // Phase Shift: spikes don't hurt while phasing, they do once it ends.
            yield return TestLevel(3, Ability.PhaseShift);
            int deathsBefore = deaths;
            Controls.Sim.PressAbility();
            yield return null; yield return null;
            Check(player.Phasing, "SHIFT/K turns Phase Shift on");
            var spike = MakeSprite("spike", player.transform.position, 5);
            var spikeCol = spike.AddComponent<BoxCollider2D>();
            spikeCol.isTrigger = true;
            spikeCol.size = new Vector2(0.8f, 0.4f);
            spikeCol.offset = new Vector2(0f, -0.3f);
            spike.AddComponent<Hazard>().label = "Spikes";
            yield return new WaitForSeconds(0.5f);
            Check(deaths == deathsBefore, "Phasing bot passes through spikes unharmed");
            yield return new WaitForSeconds(PlayerController.PhaseDuration);
            Check(deaths == deathsBefore + 1, "Standing in spikes when the phase ends is a death");

            // Falling into the pit on level 1 (12 tiles right of the start).
            for (int b = 0; b < 2; b++)
            {
                var ab = b == 0 ? Ability.Jetpack : Ability.DoubleJump;
                yield return TestLevel(b == 0 ? 0 : 6, ab);
                var walker = player;
                deathsBefore = deaths;
                int dieSounds = SfxCount("die");
                Controls.Sim.x = 1f;
                float waited = 0f;
                while (deaths == deathsBefore && waited < 6f) { waited += Time.deltaTime; yield return null; }
                Controls.Sim.Reset();
                Check(deaths == deathsBefore + 1 && SfxCount("die") == dieSounds + 1 && player != walker && player != null,
                      $"{Characters.All[b == 0 ? 0 : 6].bot}: walking into the pit kills the bot and restarts the level");
            }

            // Pause menu
            yield return TestLevel(0, Ability.Overclock);
            levelStartRunTime = runTime = 0f;
            runTime = 12f; deaths = 3;
            OpenPause();
            Check(state == State.Paused && Time.timeScale == 0f && !player.inputEnabled, "Pause stops time and the controls");
            Check(musicSource.clip == musicLevel, "Level music keeps playing (quieter) while paused");
            if (shots) { yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot("autotest_pause.png"); yield return null; yield return null; }
            PauseAction("STORY LOG");
            Check(state == State.StoryLog && story != null && story.Count >= 5 && storyBot != null && storyBot.bot == "FOURIER",
                  "Story Log opens from the pause menu and keeps the speaking bot (FOURIER)");
            if (shots) { yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot("autotest_storylog.png"); yield return null; yield return null; }
            GoTo(State.Paused);
            PauseAction("SETTINGS");
            AdjustSetting(0, -1);
            Check(state == State.Settings && InPauseMenus, "Settings opens from the pause menu");
            GoTo(menuReturn);
            Check(state == State.Paused, "Back from Settings returns to the pause menu");
            PauseAction("RESUME");
            Check(state == State.Playing && Time.timeScale == 1f && player.inputEnabled && runTime == 12f, "Resume continues with the same time");

            // Risky options ask first, and NO is selected by default.
            state = State.Playing;
            OpenPause();
            float before = runTime;
            PauseAction("RESTART RUN");
            Check(state == State.Paused && confirmItem == "RESTART RUN" && confirmIndex == 0 && runTime == before,
                  "Restart Run shows a warning first and changes nothing yet");
            if (shots) { yield return new WaitForSecondsRealtime(0.3f); ScreenCapture.CaptureScreenshot("autotest_confirm.png"); yield return null; yield return null; }
            CancelConfirm();
            Check(state == State.Paused && confirmItem == null && runTime == before, "Choosing NO on the warning keeps the run");
            PauseAction("RESUME");

            // Space on the step card starts the level right away, without making the bot jump.
            BeginLevel(1);
            yield return new WaitForSeconds(0.3f);
            Controls.Sim.PressSpace();
            yield return null; yield return null; yield return null;
            float skipY = player.transform.position.y;
            Check(state == State.Playing && introTimer > 1f && player.inputEnabled, "Space skips the step intro card");
            yield return new WaitForSeconds(0.4f);
            Check(Mathf.Abs(player.transform.position.y - skipY) < 0.05f, "The Space that skips the card does not also jump");
            Controls.Sim.Reset();

            BeginLevel(1);
            state = State.Playing;
            float startOfL2 = runTime;
            runTime += 20f;
            OpenPause();
            PauseAction("RESTART LEVEL", true);
            Check(state == State.LevelIntro && levelIndex == 1 && Mathf.Approximately(runTime, startOfL2) && Time.timeScale == 1f,
                  "Restart Level rewinds the timer to the start of that level");
            state = State.Playing;
            OpenPause();
            PauseAction("RESTART RUN", true);
            Check(levelIndex == 0 && runTime == 0f && deaths == 0 && state == State.LevelIntro, "Restart Run goes back to step 1 with time and deaths at zero");
            state = State.Playing;
            runTime = 30f;
            OpenPause();
            PauseAction("CHANGE BOT / ABILITY", true);
            Check(state == State.SelectCharacter && runTime == 0f && Time.timeScale == 1f, "Change Bot / Ability resets the run and opens character select");
            state = State.Playing; BuildLevel(0);
            OpenPause();
            PauseAction("QUIT TO MAIN MENU", true);
            Check(state == State.Menu && Time.timeScale == 1f && !InPauseMenus, "Quit to Main Menu leaves the pause menu");

            // Recovery after a script reload while playing (BUG-005)
            yield return TestLevel(0, Ability.Jetpack);
            I = null; sounds.Clear(); story = null;
            OnEnable();
            yield return new WaitForSeconds(0.2f);
            Check(I == this && sounds.Count > 10 && story != null && player != null && state == State.LevelIntro,
                  "Game rebuilds sounds, story and level after a script reload");
            Controls.Sim.Reset();
        }

        // ---------- game flow ----------

        void Update()
        {
            fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f), 0.05f);
            if (Controls.ToggleDebug()) showDebug = !showDebug;
            if (Controls.Screenshot()) TakeBugScreenshot();
            if (Controls.ToggleMusic())
            {
                musicMuted = !musicMuted;
                musicSource.mute = musicMuted;
                PlayerPrefs.SetInt(MutedKey, musicMuted ? 1 : 0);
                ShowBanner(musicMuted ? "MUSIC OFF" : "MUSIC ON", Color.white, 1f);
            }
            UpdateMusic();

            switch (state)
            {
                default:
                    UpdateMenus();
                    break;

                case State.LevelIntro:
                    if (Controls.Pause()) { OpenPause(); break; }
                    introTimer -= Time.deltaTime;
                    if (introTimer <= 0f || Controls.Confirm() || Controls.SkipPressed())
                    {
                        state = State.Playing;
                        inputFromFrame = Time.frameCount + 1; // so the Space that skipped the card isn't also a jump
                    }
                    break;

                case State.Playing:
                    if (Controls.Pause()) { OpenPause(); break; }
                    if (player != null && !player.inputEnabled && Time.frameCount >= inputFromFrame) player.inputEnabled = true;
                    runTime += Time.deltaTime;
                    levelTime += Time.deltaTime;
                    if (Surge > 0.75f && (int)levelTime != lastAlarmSecond)
                    {
                        lastAlarmSecond = (int)levelTime;
                        PlaySfx("alarm");
                    }
                    if (Surge >= 1f && player != null) PlayerDied(player, "Circuit overloaded");
                    else if (Controls.Restart())
                    {
                        Debug.Log($"[{BuildVersion}] Level {levelIndex + 1} restarted by player");
                        BuildLevel(levelIndex);
                    }
                    break;

                case State.Finale:
                    ledScroll += Time.deltaTime;
                    if (finaleDone && Controls.Confirm())
                    {
                        state = State.Menu;
                        BuildLevel(0);
                    }
                    break;
            }
        }

        // Picks the right version of the theme for the current screen, and speeds it up when the surge is high.
        void UpdateMusic()
        {
            AudioClip want = state == State.Finale ? musicFinale
                : state == State.LevelIntro || state == State.Playing || InPauseMenus ? musicLevel : musicTitle;
            musicSource.volume = 0.5f * musicVolume / 10f * (InPauseMenus ? 0.5f : 1f); // quieter while paused
            if (musicSource.clip != want)
            {
                musicSource.clip = want;
                musicSource.pitch = 1f;
                musicSource.Play();
            }
            float target = state == State.Playing && Surge > 0.75f ? 1.15f : 1f; // hurry-up!
            musicSource.pitch = Mathf.MoveTowards(musicSource.pitch, target, Time.unscaledDeltaTime * 0.5f);
        }

        void StartRun()
        {
            deaths = sparksDefeated = boltKills = stompKills = 0;
            runTime = 0f;
            zapCarried = false;
            assembledParts.Clear();
            BeginLevel(0);
        }

        void BeginLevel(int index)
        {
            state = State.LevelIntro;
            introTimer = 2.8f;
            levelStartRunTime = runTime;
            levelStartBolt = boltKills; levelStartStomp = stompKills;
            levelStartZap = zapCarried;
            BuildLevel(index);
        }

        public void PlayerDied(PlayerController who, string cause)
        {
            if (who != player || state != State.Playing) return; // ignore a player that's already being replaced
            deaths++;
            boltKills = levelStartBolt; stompKills = levelStartStomp; // enemies come back, so their points do too
            zapCarried = false;
            Debug.Log($"[{BuildVersion}] Death #{deaths} on level {levelIndex + 1} at {who.transform.position:F1}: {cause}");
            PlaySfx("die");
            ShowBanner(cause == "Circuit overloaded" ? "OVERLOAD! THE CIRCUIT FRIED" : cause.ToUpperInvariant() + "!", new Color(1f, 0.4f, 0.35f), 1.4f);
            BuildLevel(levelIndex);
        }

        public void Collect(Pickup p)
        {
            if (p == null || !p.gameObject.activeSelf) return;
            p.gameObject.SetActive(false);
            PlaySfx("pickup");
            Debug.Log($"[{BuildVersion}] Collected {p.partName} ({PartsCollected}/{PartsTotal})");
            if (PartsCollected == PartsTotal && door != null)
            {
                door.Open();
                PlaySfx("door");
            }
        }

        public void CollectPowerUp(PlayerController who, PowerUp power)
        {
            if (who != player || !power.gameObject.activeSelf) return;
            power.gameObject.SetActive(false);
            who.hasZap = zapCarried = true;
            PlaySfx("powerup");
            ShowBanner("ZAP COIL! PRESS X OR J TO FIRE", new Color(0.5f, 0.9f, 1f), 2.2f);
            Debug.Log($"[{BuildVersion}] Zap Coil collected on level {levelIndex + 1}");
        }

        public void FireBolt(Vector3 pos, float direction, float rise = 0f)
        {
            var go = MakeSprite("bolt", pos, 8);
            var bolt = go.AddComponent<Bolt>();
            bolt.direction = direction;
            bolt.rise = rise;
            if (rise == 0f) PlaySfx("zap");
        }

        public void EnemyDefeated(string how)
        {
            sparksDefeated++;
            if (how == "Stomped") stompKills++; else boltKills++;
            PlaySfx("pop");
            Debug.Log($"[{BuildVersion}] Spark defeated ({how}) on level {levelIndex + 1}");
        }

        public void LevelComplete(PlayerController who)
        {
            if (who != player || state != State.Playing) return;
            Debug.Log($"[{BuildVersion}] Level {levelIndex + 1} complete at {runTime:F1}s, deaths so far {deaths}");
            foreach (var p in levelPickups) assembledParts.Add(p.spriteName);
            PlaySfx("level");
            if (levelIndex + 1 < Levels.All.Length) BeginLevel(levelIndex + 1);
            else StartCoroutine(Finale());
        }

        void ShowBanner(string text, Color color, float seconds)
        {
            bannerText = text;
            bannerColor = color;
            bannerUntil = Time.time + seconds;
        }

        // ---------- level building ----------

        void BuildLevel(int index)
        {
            if (levelRoot != null) Destroy(levelRoot.gameObject);
            levelIndex = index;
            levelTime = 0f;
            lastAlarmSecond = -1;
            levelPickups.Clear();
            door = null;
            player = null;
            levelRoot = new GameObject($"Level {index + 1}").transform;

            string[] map = Levels.All[index];
            mapHeight = map.Length;
            mapWidth = map[0].Length;

            // One big tiled background, much larger than the level, so it never runs out at the screen edges.
            var bg = MakeSprite($"bg_{Theme}", new Vector2((mapWidth - 1) * 0.5f, (mapHeight - 1) * 0.5f), -10);
            var bgr = bg.GetComponent<SpriteRenderer>();
            bgr.drawMode = SpriteDrawMode.Tiled;
            bgr.size = new Vector2(mapWidth + 40, mapHeight + 20);

            for (int row = 0; row < mapHeight; row++)
            {
                int runStart = -1;
                for (int col = 0; col <= mapWidth; col++)
                {
                    char ch = col < mapWidth ? map[row][col] : '.';
                    if (col < mapWidth) MakeTile(map, row, col, ch);

                    // One collider per horizontal run of ground, so the player doesn't snag on tile seams.
                    if (ch == '#' && runStart < 0) runStart = col;
                    if (ch != '#' && runStart >= 0)
                    {
                        var g = new GameObject("Ground collider");
                        g.transform.SetParent(levelRoot);
                        g.transform.position = Cell(runStart, row) + new Vector2((col - runStart - 1) * 0.5f, 0f);
                        g.AddComponent<BoxCollider2D>().size = new Vector2(col - runStart, 1f);
                        runStart = -1;
                    }
                }
            }

            // Invisible walls at both ends of the level.
            foreach (float x in new[] { -1f, mapWidth })
            {
                var wall = new GameObject("Edge wall");
                wall.transform.SetParent(levelRoot);
                wall.transform.position = new Vector2(x, mapHeight);
                wall.AddComponent<BoxCollider2D>().size = new Vector2(1f, mapHeight * 3f);
            }

            if (player != null)
            {
                player.Setup(ChosenAbility, Bot.code, zapCarried);
                player.inputEnabled = state == State.Playing;
            }
            cam.orthographicSize = mapHeight * 0.5f; // the level fills the screen top to bottom
            SnapCamera();
            Debug.Log($"[{BuildVersion}] Level {index + 1} loaded ({mapWidth}x{mapHeight}, {PartsTotal} parts)");
        }

        Vector2 Cell(int col, int row) => new Vector2(col, mapHeight - 1 - row);

        void MakeTile(string[] map, int row, int col, char ch)
        {
            Vector2 pos = Cell(col, row);
            switch (ch)
            {
                case '#':
                    bool top = row == 0 || map[row - 1][col] != '#';
                    MakeSprite(top ? $"ground_top_{Theme}" : $"ground_{Theme}", pos, 0);
                    break;

                case 'P':
                    var p = MakeSprite($"player_idle_{Bot.code}", pos, 10);
                    p.name = $"{Bot.bot} (Player)";
                    var rb = p.AddComponent<Rigidbody2D>();
                    rb.gravityScale = 3f;
                    rb.freezeRotation = true;
                    rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                    rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                    rb.sleepMode = RigidbodySleepMode2D.NeverSleep; // keeps touch checks running while standing still
                    var cap = p.AddComponent<CapsuleCollider2D>();
                    cap.size = new Vector2(0.62f, 0.9f);
                    cap.offset = new Vector2(0f, -0.05f);
                    cap.sharedMaterial = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
                    player = p.AddComponent<PlayerController>();
                    break;

                case 'B': MakePickup("battery", "Battery", pos); break;
                case 'R': MakePickup("resistor", "Resistor", pos); break;
                case 'C': MakePickup("capacitor", "Capacitor", pos); break;

                case 'Z':
                    var z = MakeSprite("zap", pos, 7);
                    var zc = z.AddComponent<CircleCollider2D>();
                    zc.isTrigger = true;
                    zc.radius = 0.4f;
                    z.AddComponent<PowerUp>();
                    break;

                case '^':
                    var s = MakeSprite("spike", pos, 5);
                    var sc = s.AddComponent<BoxCollider2D>();
                    sc.isTrigger = true;
                    sc.size = new Vector2(0.8f, 0.4f);
                    sc.offset = new Vector2(0f, -0.3f);
                    s.AddComponent<Hazard>().label = "Spikes";
                    break;

                case 'D':
                    var d = MakeSprite("door_closed", pos, 4);
                    var dc = d.AddComponent<BoxCollider2D>();
                    dc.isTrigger = true;
                    dc.size = new Vector2(0.6f, 1f);
                    door = d.AddComponent<ExitDoor>();
                    break;

                case 'E':
                    var e = MakeSprite("enemy_a", pos, 6);
                    e.name = "Spark";
                    var erb = e.AddComponent<Rigidbody2D>();
                    erb.bodyType = RigidbodyType2D.Kinematic;
                    var ec = e.AddComponent<CircleCollider2D>();
                    ec.isTrigger = true;
                    ec.radius = 0.35f;
                    e.AddComponent<Enemy>();
                    break;

                case 'M': MakePlatform(pos, new Vector2(5f, 0f)); break;
                case 'V': MakePlatform(pos, new Vector2(0f, 4f)); break;
            }
        }

        GameObject MakeSprite(string spriteName, Vector2 pos, int order)
        {
            var go = new GameObject(spriteName);
            go.transform.SetParent(levelRoot);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = GetSprite(spriteName);
            sr.sortingOrder = order;
            return go;
        }

        void MakePickup(string spriteName, string partName, Vector2 pos)
        {
            var go = MakeSprite(spriteName, pos, 7);
            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.4f;
            var p = go.AddComponent<Pickup>();
            p.partName = partName;
            p.spriteName = spriteName;
            levelPickups.Add(p);
        }

        void MakePlatform(Vector2 leftCell, Vector2 travel)
        {
            var go = new GameObject("Moving platform");
            go.transform.SetParent(levelRoot);
            go.transform.position = leftCell + Vector2.right; // 3 tiles wide, starting at the marked cell
            for (int i = -1; i <= 1; i++)
            {
                var tile = MakeSprite("platform", Vector2.zero, 3);
                tile.transform.SetParent(go.transform, false);
                tile.transform.localPosition = new Vector3(i, 0f, 0f);
            }
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            go.AddComponent<BoxCollider2D>().size = new Vector2(3f, 1f);
            go.AddComponent<MovingPlatform>().travel = travel;
        }

        // ---------- ending: the collected parts assemble the board ----------

        IEnumerator Finale()
        {
            state = State.Finale;
            finaleDone = false;
            finaleCaption = "";
            ledScroll = 0f;
            if (levelRoot != null) Destroy(levelRoot.gameObject);
            player = null;
            door = null;
            levelPickups.Clear();
            levelRoot = new GameObject("Finale Board").transform;
            Debug.Log($"[{BuildVersion}] Run complete: {FormatTime(runTime)}, {deaths} deaths, {sparksDefeated} sparks ({boltKills} zapped, {stompKills} stomped), {assembledParts.Count} parts, score {FinalScore}");

            RecordRun();
            PlaceFinaleCamera();
            var bg = MakeSprite("bg_2", new Vector2(4f, -0.5f), -10).GetComponent<SpriteRenderer>();
            bg.drawMode = SpriteDrawMode.Tiled;
            bg.size = new Vector2(80f, 40f);

            for (int x = -8; x <= 8; x++)
                for (int y = -4; y <= 1; y++)
                    MakeSprite("ground_2", new Vector2(x, y), 0);

            // A closed copper loop around the board; it lights up once every part is in place.
            // trace_corner joins right+down; rotating it gives the other three corners.
            var tracePath = new List<(Vector2 pos, string sprite, float rot)> { (new Vector2(-7, 0), "trace_corner", 0f) };
            for (int x = -6; x <= 6; x++) tracePath.Add((new Vector2(x, 0), "trace", 0f));
            tracePath.Add((new Vector2(7, 0), "trace_corner", -90f));
            tracePath.Add((new Vector2(7, -1), "trace", 90f));
            tracePath.Add((new Vector2(7, -2), "trace_corner", 180f));
            for (int x = 6; x >= -6; x--) tracePath.Add((new Vector2(x, -2), "trace", 0f));
            tracePath.Add((new Vector2(-7, -2), "trace_corner", 90f));
            tracePath.Add((new Vector2(-7, -1), "trace", 90f));
            var traces = new List<SpriteRenderer>();
            foreach (var t in tracePath)
            {
                var sr = MakeSprite(t.sprite, t.pos, 1).GetComponent<SpriteRenderer>();
                sr.color = new Color(0.35f, 0.35f, 0.35f);
                sr.transform.rotation = Quaternion.Euler(0f, 0f, t.rot);
                traces.Add(sr);
            }
            var led = MakeSprite("led_off", new Vector2(0f, 1f), 5).GetComponent<SpriteRenderer>();

            yield return new WaitForSeconds(0.8f);
            finaleCaption = "ASSEMBLING THE BOARD...";
            var slots = new List<Vector2>();
            foreach (int y in new[] { 0, -2 })
                foreach (int x in new[] { -6, -3, 0, 3, 6 })
                    slots.Add(new Vector2(x, y));

            for (int i = 0; i < assembledParts.Count && i < slots.Count; i++)
            {
                var part = MakeSprite(assembledParts[i], new Vector2(slots[i].x, -8f), 6).transform;
                Vector3 from = part.position, to = slots[i];
                for (float t = 0f; t < 1f; t += Time.deltaTime / 0.35f)
                {
                    part.position = Vector3.Lerp(from, to, 1f - (1f - t) * (1f - t));
                    yield return null;
                }
                part.position = to;
                PlaySfx("pickup");
                yield return new WaitForSeconds(0.12f);
            }

            finaleCaption = "POWERING UP...";
            yield return new WaitForSeconds(0.4f);
            for (int i = 0; i < traces.Count; i++)
            {
                traces[i].color = Color.white;
                if (i % 3 == 0) PlaySfx("tick");
                yield return new WaitForSeconds(0.04f);
            }
            led.sprite = GetSprite("led_on");
            PlaySfx("powerup");
            finaleCaption = "";
            finaleDone = true;
        }

        // ---------- camera ----------

        void LateUpdate()
        {
            if (state == State.Finale) { PlaceFinaleCamera(); return; }
            if (player == null) return;
            Vector3 target = CameraTarget();
            Vector3 pos = Vector3.Lerp(cam.transform.position, target, 1f - Mathf.Exp(-8f * Time.deltaTime));
            if (state == State.Playing && Surge > 0.85f && screenShake)
                pos += (Vector3)(UnityEngine.Random.insideUnitCircle * (0.08f * (Surge - 0.85f) / 0.15f));
            cam.transform.position = pos;
        }

        // Ending layout: the board fills the left ~60% of the screen, the leaderboard panel sits on the right.
        // Recomputed every frame so it adapts if the window is resized.
        void PlaceFinaleCamera()
        {
            float viewW = 17f / 0.6f;
            float size = Mathf.Max(viewW / (2f * cam.aspect), 7.5f);
            viewW = 2f * size * cam.aspect;
            float camX = -8.5f - 0.04f * viewW + viewW * 0.5f;
            float camY = -1.5f + 0.08f * 2f * size;
            cam.orthographicSize = size;
            cam.transform.position = new Vector3(camX, camY, -10f);
        }

        void SnapCamera()
        {
            if (player != null) cam.transform.position = CameraTarget();
        }

        Vector3 CameraTarget()
        {
            float halfWidth = cam.orthographicSize * cam.aspect;
            float minX = halfWidth - 0.5f, maxX = mapWidth - 0.5f - halfWidth;
            float x = minX > maxX ? (mapWidth - 1) * 0.5f : Mathf.Clamp(player.transform.position.x, minX, maxX);
            return new Vector3(x, (mapHeight - 1) * 0.5f, -10f);
        }

        // ---------- assets ----------

        public Sprite GetSprite(string spriteName)
        {
            if (sprites.TryGetValue(spriteName, out var s)) return s;
            var tex = Resources.Load<Texture2D>("Art/" + spriteName);
            if (tex == null)
            {
                Debug.LogError($"[{BuildVersion}] Missing sprite Resources/Art/{spriteName}.png");
                tex = Texture2D.whiteTexture;
            }
            tex.filterMode = FilterMode.Point; // keeps pixel art sharp
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
            s.name = spriteName;
            sprites[spriteName] = s;
            return s;
        }

        public void PlaySfx(string key)
        {
            if (!sounds.TryGetValue(key, out var sfx)) { Debug.LogWarning($"[{BuildVersion}] No sound called '{key}'"); return; }
            audioSource.PlayOneShot(sfx.clip, sfx.volume * sfxVolume / 10f);
            sfxPlayed[key] = SfxCount(key) + 1;
        }

        int SfxCount(string key) => sfxPlayed.TryGetValue(key, out int n) ? n : 0;

        // Retro square-wave beep that slides from f0 to f1 Hz. No audio files needed.
        static AudioClip Tone(float f0, float f1, float seconds)
        {
            const int rate = 44100;
            int n = (int)(rate * seconds);
            var data = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                phase += Mathf.Lerp(f0, f1, t) / rate;
                data[i] = (phase % 1.0 < 0.5 ? 1f : -1f) * 0.15f * (1f - t);
            }
            var clip = AudioClip.Create($"tone{f0}-{f1}", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Short burst of noise: footsteps and pops.
        static AudioClip Noise(float seconds)
        {
            const int rate = 44100;
            int n = (int)(rate * seconds);
            var data = new float[n];
            var rng = new System.Random(7);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                data[i] = (float)(rng.NextDouble() * 2 - 1) * 0.18f * (1f - t) * (1f - t);
            }
            var clip = AudioClip.Create($"noise{seconds}", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ---------- QA helpers ----------

        void TakeBugScreenshot()
        {
            string file = $"bug_{BuildVersion}_L{levelIndex + 1}_{DateTime.Now:yyyyMMdd_HHmmss}.png";
            ScreenCapture.CaptureScreenshot(file);
            Debug.Log($"[{BuildVersion}] Screenshot saved: {file}");
        }

        // ---------- HUD and screens ----------
        // Layout uses a virtual 540-pixel-tall screen; everything is scaled to the real window size.

        float ui;          // pixels per virtual pixel
        float VW => Screen.width / ui;
        const float VH = 540f;
        readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        float stylesBuiltFor;

        static readonly Color Yellow = new Color(1f, 0.82f, 0.25f);
        static readonly Color Cyan = new Color(0.45f, 0.9f, 1f);
        static readonly Color LedGreen = new Color(0.35f, 1f, 0.5f);

        Rect R(float x, float y, float w, float h) => new Rect(x * ui, y * ui, w * ui, h * ui);

        GUIStyle Style(int size, TextAnchor anchor, bool wrap = false)
        {
            if (!Mathf.Approximately(stylesBuiltFor, ui)) { styles.Clear(); stylesBuiltFor = ui; }
            int key = size * 100 + (int)anchor * 2 + (wrap ? 1 : 0);
            if (!styles.TryGetValue(key, out var st))
            {
                st = new GUIStyle
                {
                    font = pixelFont,
                    fontSize = Mathf.Max(6, Mathf.RoundToInt(size * ui)),
                    alignment = anchor,
                    wordWrap = wrap,
                    richText = false
                };
                styles[key] = st;
            }
            return st;
        }

        void Text(float x, float y, float w, float h, string text, int size, Color color,
                  TextAnchor anchor = TextAnchor.MiddleCenter, bool wrap = false)
        {
            var st = Style(size, anchor, wrap);
            float shadow = Mathf.Max(1f, size / 8f);
            SetColor(st, new Color(0f, 0f, 0f, 0.85f));
            GUI.Label(R(x + shadow, y + shadow, w, h), text, st);
            SetColor(st, color);
            GUI.Label(R(x, y, w, h), text, st);
        }

        // Same color in every state, so hovering the mouse over text never changes how it's drawn.
        static void SetColor(GUIStyle st, Color c)
        {
            st.normal.textColor = st.hover.textColor = st.active.textColor = st.focused.textColor = c;
        }

        void Box(float x, float y, float w, float h, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(R(x, y, w, h), Texture2D.whiteTexture);
            GUI.color = old;
        }

        void Icon(string spriteName, float x, float y, float size, float alpha = 1f)
        {
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(R(x, y, size, size), GetSprite(spriteName).texture);
            GUI.color = old;
        }

        static bool Blink => Time.unscaledTime % 1f < 0.6f;

        void OnGUI()
        {
            ui = Screen.height / VH;
            float w = VW;

            switch (state)
            {
                case State.LevelIntro: DrawHud(w); DrawIntro(w); break;
                case State.Playing: DrawHud(w); break;
                case State.Finale: DrawFinale(w); break;
                default:
                    if (InPauseMenus) DrawHud(w); // the paused level stays visible behind the menu
                    DrawMenus(w);
                    break;
            }

            if (Time.time < bannerUntil && (state == State.Playing || state == State.LevelIntro))
            {
                Box(0, 230, w, 56, new Color(0f, 0f, 0f, 0.55f));
                Text(0, 230, w, 56, bannerText, 16, bannerColor);
            }

            if (showDebug && player != null)
            {
                Vector3 p = player.transform.position;
                Vector2 v = player.Velocity;
                Box(0, VH - 26, w, 26, new Color(0f, 0f, 0f, 0.6f));
                Text(10, VH - 26, w - 20, 26,
                    $"BUILD {BuildVersion}  LVL {levelIndex + 1}  POS {p.x:F2},{p.y:F2}  VEL {v.x:F1},{v.y:F1}  GND {player.Grounded}  ZAP {player.hasZap}  SURGE {Surge * 100f:F0}%  FPS {fps:F0}",
                    8, Color.white, TextAnchor.MiddleLeft);
            }
        }

        void DrawAbilityHud(float x)
        {
            var a = Characters.Abilities[(int)player.ability];
            if (player.ability == Ability.MultiBolt) return; // the zap icon already shows it
            Icon(a.icon, x, 26, 22, 1f);
            switch (player.ability)
            {
                case Ability.Overclock: Text(x + 28, 26, 120, 22, "FAST", 8, Yellow, TextAnchor.MiddleLeft); break;
                case Ability.DoubleJump: Text(x + 28, 26, 120, 22, "2X JUMP", 8, LedGreen, TextAnchor.MiddleLeft); break;
                case Ability.PhaseShift:
                    float r = player.PhaseReady01;
                    Box(x + 28, 33, 60, 8, new Color(1f, 1f, 1f, 0.15f));
                    Box(x + 28, 33, 60 * r, 8, player.Phasing ? Cyan : r >= 1f ? LedGreen : new Color(0.5f, 0.6f, 0.8f));
                    Text(x + 94, 26, 120, 22, player.Phasing ? "GHOST!" : r >= 1f ? "SHIFT/K" : "", 8, Cyan, TextAnchor.MiddleLeft);
                    break;
                case Ability.Jetpack:
                    Box(x + 28, 33, 60, 8, new Color(1f, 1f, 1f, 0.15f));
                    Box(x + 28, 33, 60 * player.JetFuel / PlayerController.JetFuelMax, 8, new Color(1f, 0.6f, 0.2f));
                    break;
            }
        }

        void DrawIntro(float w)
        {
            Box(0, 0, w, VH, new Color(0.02f, 0.03f, 0.07f, 0.7f));
            Text(0, 170, w, 24, $"STEP {levelIndex + 1} OF {Levels.All.Length}", 12, Cyan);
            string title = levelIndex < StepTitles.Length ? StepTitles[levelIndex] : "BONUS STAGE";
            string line = levelIndex < StepLines.Length ? StepLines[levelIndex] : "Keep that circuit alive!";
            Text(0, 205, w, 50, title, 24, Yellow);
            Text(0, 265, w, 24, line, 10, Color.white);
            Text(0, 300, w, 24, $"OVERLOAD IN {SurgeLimit:F0} SECONDS", 10, new Color(1f, 0.5f, 0.4f));
            if (Blink) Text(0, 350, w, 20, "PRESS SPACE OR ENTER TO START NOW", 8, Cyan);
        }

        void DrawHud(float w)
        {
            Box(0, 0, w, 52, new Color(0.02f, 0.03f, 0.07f, 0.7f));
            string title = levelIndex < StepTitles.Length ? StepTitles[levelIndex] : "BONUS STAGE";
            Text(12, 6, 500, 18, $"STEP {levelIndex + 1}: {title}", 10, Yellow, TextAnchor.MiddleLeft);

            float x = 12;
            foreach (var p in levelPickups)
            {
                if (p == null) continue;
                bool got = !p.gameObject.activeSelf;
                Icon(p.spriteName, x, 26, 22, got ? 1f : 0.25f);
                x += 26;
            }
            if (player != null && player.hasZap)
            {
                Icon("zap", x + 12, 26, 22);
                Text(x + 38, 26, 120, 22, "X/J", 8, Cyan, TextAnchor.MiddleLeft);
                x += 70;
            }
            if (player != null) DrawAbilityHud(x + 12);

            Text(w * 0.5f - 160, 6, 320, 18, $"TIME {FormatTime(runTime)}", 10, Color.white);
            Text(w * 0.5f - 160, 28, 320, 18, $"SCORE {LiveScore}   DEATHS {deaths}   SPARKS {sparksDefeated}", 8, new Color(0.8f, 0.85f, 0.95f));

            // Surge meter: green -> yellow -> red, flashing near the end.
            float s = Surge;
            float bx = w - 232, by = 26, bw = 220, bh = 16;
            Text(bx, 6, bw, 18, $"SURGE {s * 100f:F0}%", 10, s > 0.75f ? new Color(1f, 0.4f, 0.35f) : Color.white, TextAnchor.MiddleRight);
            Box(bx - 2, by - 2, bw + 4, bh + 4, new Color(0f, 0f, 0f, 0.8f));
            Color fill = s < 0.5f ? Color.Lerp(LedGreen, Yellow, s * 2f) : Color.Lerp(Yellow, new Color(1f, 0.25f, 0.2f), (s - 0.5f) * 2f);
            if (s > 0.75f && !Blink) fill *= 0.6f;
            Box(bx, by, bw * s, bh, fill);

            if (door != null && door.IsOpen && Blink)
                Text(0, 60, w, 22, "CIRCUIT CLOSED! GET TO THE EXIT DOOR", 10, LedGreen);
        }

        void DrawFinale(float w)
        {
            // LED matrix screen
            float sx = 60, sy = 24, sw = w - 120, sh = 92;
            Box(sx - 6, sy - 6, sw + 12, sh + 12, new Color(0.25f, 0.27f, 0.32f));
            Box(sx, sy, sw, sh, new Color(0.02f, 0.05f, 0.03f));
            if (finaleDone)
            {
                string msg = $"{Bot.bot} THE {Bot.field} BOT SAVED THE SHOWCASE BOARD   *   THANK YOU FOR PLAYING CIRCUIT RUNNER   *   {Credit}   *   {FeedbackLine}   *   ";
                var st = Style(20, TextAnchor.MiddleLeft);
                float textW = st.CalcSize(new GUIContent(msg)).x / ui;
                float offset = (ledScroll * 90f) % (textW + sw);
                GUI.BeginGroup(R(sx, sy, sw, sh));
                SetColor(st, LedGreen);
                GUI.Label(new Rect((sw - offset) * ui, 0, (textW + 40) * ui, sh * ui), msg, st);
                GUI.EndGroup();
            }
            else Text(sx, sy, sw, sh, "BOARD OFFLINE", 14, new Color(0.5f, 0.15f, 0.12f));
            for (float gx = sx; gx < sx + sw; gx += 4) Box(gx, sy, 1, sh, new Color(0f, 0f, 0f, 0.35f));
            for (float gy = sy; gy < sy + sh; gy += 4) Box(sx, gy, sw, 1, new Color(0f, 0f, 0f, 0.35f));

            // Under the board
            Vector2 boardBL = WorldToGui(new Vector3(-8.5f, -4.5f)), boardBR = WorldToGui(new Vector3(8.5f, -4.5f));
            float bx = boardBL.x, bw = boardBR.x - boardBL.x, by = boardBL.y;
            if (!string.IsNullOrEmpty(finaleCaption)) Text(bx, by + 14, bw, 24, finaleCaption, 12, Yellow);
            if (finaleDone)
            {
                Text(bx, by + 4, bw, 20, $"TIME {FormatTime(runTime)}   DEATHS {deaths}   SCORE {FinalScore}", 10, Color.white);
                Text(bx, by + 24, bw, 16, $"TIME +{TimeBonus(runTime)}  PARTS +{assembledParts.Count * PartPoints}  ZAPPED {boltKills}x{BoltPoints}  STOMPED {stompKills}x{StompPoints}", 8, new Color(0.75f, 0.85f, 1f));
                if (Blink) Text(bx, by + 44, bw, 24, "PRESS ENTER TO PLAY AGAIN", 10, Cyan);
            }

            DrawLeaderboard(w, sy + sh + 24, by + 40);
        }

        // Private leaderboard: this player's own best runs, stored on this device.
        void DrawLeaderboard(float w, float top, float bottom)
        {
            float px = WorldToGui(new Vector3(9.4f, 0f)).x, pw = w - px - 24, ph = bottom - top;
            if (pw < 150f) return; // window too narrow for a side panel
            Box(px - 6, top - 6, pw + 12, ph + 12, new Color(0.25f, 0.27f, 0.32f));
            Box(px, top, pw, ph, new Color(0.02f, 0.05f, 0.03f));
            int size = pw >= 250f ? 10 : 8;
            Text(px, top + 10, pw, 18, "YOUR BEST RUNS", size, Yellow);

            if (!finaleDone)
                Text(px, top, pw, ph, "CALCULATING...", 8, new Color(0.3f, 0.6f, 0.35f));
            else
            {
                float y = top + 38;
                Text(px + 12, y, pw - 24, 16, "#  TIME", 8, new Color(0.5f, 0.75f, 0.55f), TextAnchor.MiddleLeft);
                Text(px + 12, y, pw - 24, 16, "DTH SCORE", 8, new Color(0.5f, 0.75f, 0.55f), TextAnchor.MiddleRight);
                y += 22;
                for (int i = 0; i < 5; i++)
                {
                    if (i < topRuns.Count)
                    {
                        var r = topRuns[i];
                        Color c = r.id == currentRunId ? Yellow : LedGreen;
                        Text(px + 12, y, pw - 24, 18, $"{i + 1} {FormatTime(r.time)} {r.bot}", size, c, TextAnchor.MiddleLeft);
                        Text(px + 12, y, pw - 24, 18, $"{r.deaths,3} {(r.score >= 0 ? r.score.ToString() : "-"),5}", size, c, TextAnchor.MiddleRight);
                        if (r.ability >= 0 && r.ability < Characters.Abilities.Length)
                            Text(px + 12 + size * 2, y + 18, pw - 24, 14, $"({Characters.Abilities[r.ability].name})", 8, c * 0.8f, TextAnchor.MiddleLeft);
                    }
                    else Text(px + 12, y, pw - 24, 18, $"{i + 1}  --:--.-", size, new Color(0.25f, 0.45f, 0.3f), TextAnchor.MiddleLeft);
                    y += 36;
                }
                y += 6;
                if (runRank == 0) { if (Blink) Text(px, y, pw, 16, "NEW PERSONAL BEST!", 8, Yellow); }
                else Text(px, y, pw, 16, $"THIS RUN: #{runRank + 1} OF {runsPlayed}", 8, Color.white);
                Text(px, y + 20, pw, 16, $"RUNS COMPLETED: {runsPlayed}", 8, new Color(0.5f, 0.75f, 0.55f));
            }
            for (float gx = px; gx < px + pw; gx += 4) Box(gx, top, 1, ph, new Color(0f, 0f, 0f, 0.3f));
            for (float gy = top; gy < top + ph; gy += 4) Box(px, gy, pw, 1, new Color(0f, 0f, 0f, 0.3f));
        }

        Vector2 WorldToGui(Vector3 world)
        {
            Vector3 sp = cam.WorldToScreenPoint(world);
            return new Vector2(sp.x / ui, (Screen.height - sp.y) / ui);
        }

        // ---------- personal best runs (saved with PlayerPrefs: registry on Windows, browser storage on WebGL) ----------

        struct RunRecord
        {
            public float time;
            public int deaths, sparks, score;
            public long id;
            public string bot;
            public int ability;
        }

        const string RunsKeyMain = "CircuitRunner.Runs", RunsPlayedKeyMain = "CircuitRunner.RunsPlayed";
        bool autotesting; // the smoke test uses its own keys so it never touches real scores
        string RunsKey => autotesting ? RunsKeyMain + ".Autotest" : RunsKeyMain;
        string RunsPlayedKey => autotesting ? RunsPlayedKeyMain + ".Autotest" : RunsPlayedKeyMain;
        List<RunRecord> topRuns = new List<RunRecord>();
        int runRank, runsPlayed;
        long currentRunId;

        List<RunRecord> LoadRuns()
        {
            var list = new List<RunRecord>();
            foreach (var entry in PlayerPrefs.GetString(RunsKey, "").Split(';'))
            {
                var f = entry.Split('|');
                if (f.Length >= 4 &&
                    float.TryParse(f[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float t) &&
                    int.TryParse(f[1], out int d) && int.TryParse(f[2], out int s) && long.TryParse(f[3], out long id))
                    list.Add(new RunRecord
                    {
                        time = t, deaths = d, sparks = s, id = id,
                        bot = f.Length > 4 ? f[4] : "BOLT",               // runs saved before v0.4.0 had no bot
                        ability = f.Length > 5 && int.TryParse(f[5], out int ab) ? ab : -1,
                        score = f.Length > 6 && int.TryParse(f[6], out int sc) ? sc : -1 // runs saved before v0.6.0 had no score
                    });
            }
            return list;
        }

        void RecordRun()
        {
            var runs = LoadRuns();
            currentRunId = DateTime.Now.Ticks;
            runs.Add(new RunRecord { time = runTime, deaths = deaths, sparks = sparksDefeated, score = FinalScore, id = currentRunId, bot = Bot.bot, ability = abilityIndex });
            runs.Sort((a, b) => a.time != b.time ? a.time.CompareTo(b.time) : a.deaths.CompareTo(b.deaths));
            runRank = runs.FindIndex(r => r.id == currentRunId);
            if (runs.Count > 20) runs.RemoveRange(20, runs.Count - 20);
            topRuns = runs.GetRange(0, Mathf.Min(5, runs.Count));

            runsPlayed = PlayerPrefs.GetInt(RunsPlayedKey, 0) + 1;
            PlayerPrefs.SetInt(RunsPlayedKey, runsPlayed);
            var parts = new List<string>();
            foreach (var r in runs)
                parts.Add($"{r.time.ToString("R", CultureInfo.InvariantCulture)}|{r.deaths}|{r.sparks}|{r.id}|{r.bot}|{r.ability}|{r.score}");
            PlayerPrefs.SetString(RunsKey, string.Join(";", parts));
            PlayerPrefs.Save();
            Debug.Log($"[{BuildVersion}] Run saved: rank #{runRank + 1}, {runsPlayed} runs completed on this device");
        }

        static string FormatTime(float t) => $"{(int)(t / 60):00}:{t % 60:00.0}";
    }
}
