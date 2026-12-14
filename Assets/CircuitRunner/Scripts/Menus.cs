using System.Collections.Generic;
using UnityEngine;

namespace CircuitRunner
{
    // Everything before the first level: title, main menu, about, settings, best runs,
    // choosing a bot and an ability, and the story intro. Works with keyboard and mouse.
    public partial class Game
    {
        // ---------- choices and settings (saved between sessions) ----------

        int discIndex, abilityIndex, menuIndex, settingsIndex;
        int musicVolume = 7, sfxVolume = 8;
        bool screenShake = true;
        const string PrefBot = "CircuitRunner.Bot", PrefAbility = "CircuitRunner.Ability",
                     PrefMusic = "CircuitRunner.MusicVolume", PrefSfx = "CircuitRunner.SfxVolume", PrefShake = "CircuitRunner.ScreenShake";

        Discipline Bot => Characters.All[discIndex];
        Ability ChosenAbility => (Ability)abilityIndex;

        List<(string speaker, string text)> story;
        Discipline storyBot; // the bot who speaks in the story (the log keeps their colors even if you switch)
        int storyLine, lastTextBlip;
        float storyChars, skipHold;
        List<RunRecord> bestRunsView = new List<RunRecord>();
        Vector2 lastMouse;
        bool mouseMoved;

        string[] MainItems => Application.platform == RuntimePlatform.WebGLPlayer
            ? new[] { "START RUN", "BEST RUNS", "SETTINGS", "ABOUT" }
            : new[] { "START RUN", "BEST RUNS", "SETTINGS", "ABOUT", "QUIT" };

        void LoadSettings()
        {
            discIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefBot, 0), 0, Characters.All.Length - 1);
            abilityIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefAbility, 0), 0, Characters.Abilities.Length - 1);
            musicVolume = Mathf.Clamp(PlayerPrefs.GetInt(PrefMusic, 7), 0, 10);
            sfxVolume = Mathf.Clamp(PlayerPrefs.GetInt(PrefSfx, 8), 0, 10);
            screenShake = PlayerPrefs.GetInt(PrefShake, 1) == 1;
        }

        void SaveSettings()
        {
            if (autotesting) return; // the smoke test never changes the player's saved choices
            PlayerPrefs.SetInt(PrefBot, discIndex);
            PlayerPrefs.SetInt(PrefAbility, abilityIndex);
            PlayerPrefs.SetInt(PrefMusic, musicVolume);
            PlayerPrefs.SetInt(PrefSfx, sfxVolume);
            PlayerPrefs.SetInt(PrefShake, screenShake ? 1 : 0);
            PlayerPrefs.Save();
        }

        // ---------- input ----------

        void UpdateMenus()
        {
            switch (state)
            {
                case State.Title:
                    if (Controls.AnyKey()) { menuIndex = 0; GoTo(State.Menu); }
                    break;

                case State.Menu:
                    if (Controls.Up()) Step(ref menuIndex, -1, MainItems.Length);
                    if (Controls.Down()) Step(ref menuIndex, 1, MainItems.Length);
                    if (Controls.Confirm()) ActivateMain(menuIndex);
                    else if (Controls.Back()) GoTo(State.Title);
                    break;

                case State.About:
                    if (Controls.Back() || Controls.Confirm()) GoTo(menuReturn);
                    break;

                case State.BestRuns:
                    if (Controls.Back() || Controls.Confirm()) GoTo(State.Menu);
                    break;

                case State.Paused: UpdatePause(); break;
                case State.StoryLog: UpdateStoryLog(); break;

                case State.Settings:
                    if (Controls.Up()) Step(ref settingsIndex, -1, 4);
                    if (Controls.Down()) Step(ref settingsIndex, 1, 4);
                    if (Controls.Left()) AdjustSetting(settingsIndex, -1);
                    if (Controls.Right()) AdjustSetting(settingsIndex, 1);
                    if (Controls.Confirm()) { if (settingsIndex == 3) GoTo(menuReturn); else AdjustSetting(settingsIndex, 1); }
                    else if (Controls.Back()) GoTo(menuReturn);
                    break;

                case State.SelectCharacter:
                    if (Controls.Left() || Controls.Up()) Step(ref discIndex, -1, Characters.All.Length);
                    if (Controls.Right() || Controls.Down()) Step(ref discIndex, 1, Characters.All.Length);
                    if (Controls.Confirm()) GoTo(State.SelectAbility);
                    else if (Controls.Back()) GoTo(State.Menu);
                    break;

                case State.SelectAbility:
                    if (Controls.Up()) Step(ref abilityIndex, -1, Characters.Abilities.Length);
                    if (Controls.Down()) Step(ref abilityIndex, 1, Characters.Abilities.Length);
                    if (Controls.Confirm()) BeginStory();
                    else if (Controls.Back()) GoTo(State.SelectCharacter);
                    break;

                case State.Story:
                    UpdateStory();
                    break;
            }
        }

        void GoTo(State next)
        {
            state = next;
            PlaySfx("tick");
        }

        void Step(ref int index, int delta, int count)
        {
            index = (index + delta + count) % count;
            PlaySfx("tick");
        }

        void ActivateMain(int i)
        {
            PlaySfx("pickup");
            menuReturn = State.Menu;
            switch (MainItems[i])
            {
                case "START RUN": GoTo(State.SelectCharacter); break;
                case "BEST RUNS": bestRunsView = LoadRuns(); GoTo(State.BestRuns); break;
                case "SETTINGS": settingsIndex = 0; GoTo(State.Settings); break;
                case "ABOUT": GoTo(State.About); break;
                case "QUIT": Application.Quit(); break;
            }
        }

        void AdjustSetting(int row, int delta)
        {
            if (row == 0) musicVolume = Mathf.Clamp(musicVolume + delta, 0, 10);
            else if (row == 1) { sfxVolume = Mathf.Clamp(sfxVolume + delta, 0, 10); PlaySfx("pickup"); }
            else if (row == 2) screenShake = !screenShake;
            else return;
            PlaySfx("tick");
            SaveSettings();
        }

        void BeginStory()
        {
            SaveSettings();
            story = Characters.Story(Bot, ChosenAbility);
            storyBot = Bot;
            storyLine = 0;
            storyChars = 0f;
            skipHold = 0f;
            lastTextBlip = 0;
            GoTo(State.Story);
            Debug.Log($"[{BuildVersion}] Chose {Bot.bot} ({Bot.field}) with {Characters.Abilities[abilityIndex].name}");
        }

        void UpdateStory()
        {
            string line = story[storyLine].text;
            storyChars = Mathf.Min(line.Length, storyChars + Time.deltaTime * 45f);
            // Talking sound every other letter, in the speaker's own pitch (skips spaces, like old RPGs).
            int letter = (int)storyChars;
            if (letter / 2 != lastTextBlip && letter < line.Length)
            {
                lastTextBlip = letter / 2;
                if (line[letter] != ' ') PlaySfx(TalkSound(story[storyLine].speaker));
            }

            if (Controls.Confirm()) AdvanceStory();
            else if (Controls.Back()) GoTo(State.SelectAbility);

            // Hold Space for a second to skip the whole intro.
            if (state == State.Story && Controls.SkipHeld())
            {
                skipHold += Time.deltaTime;
                if (skipHold >= 1f)
                {
                    Debug.Log($"[{BuildVersion}] Story skipped at line {storyLine + 1}/{story.Count}");
                    StartRun();
                }
            }
            else skipHold = 0f;
        }

        void AdvanceStory()
        {
            if (state != State.Story) return;
            if (storyChars < story[storyLine].text.Length) { storyChars = story[storyLine].text.Length; return; }
            storyLine++;
            storyChars = 0f;
            lastTextBlip = 0;
            if (storyLine >= story.Count) StartRun();
            else PlaySfx("tick");
        }

        // ---------- drawing ----------

        void DrawMenus(float w)
        {
            var e = Event.current;
            mouseMoved = e.type == EventType.Repaint && (e.mousePosition - lastMouse).sqrMagnitude > 1f;
            if (e.type == EventType.Repaint) lastMouse = e.mousePosition;

            switch (state)
            {
                case State.Title: DrawSplash(w); break;
                case State.Menu: DrawMainMenu(w); break;
                case State.About: DrawAbout(w); break;
                case State.Settings: DrawSettings(w); break;
                case State.BestRuns: DrawBestRuns(w); break;
                case State.SelectCharacter: DrawSelectCharacter(w); break;
                case State.SelectAbility: DrawSelectAbility(w); break;
                case State.Story: DrawStory(w); break;
                case State.Paused: DrawPause(w); break;
                case State.StoryLog: DrawStoryLog(w); break;
            }
        }

        bool Clicked(float x, float y, float width, float height)
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && R(x, y, width, height).Contains(e.mousePosition))
            {
                e.Use();
                return true;
            }
            return false;
        }

        bool Hovered(float x, float y, float width, float height) =>
            mouseMoved && R(x, y, width, height).Contains(Event.current.mousePosition);

        // A menu row: highlight when selected, select on hover, returns true when clicked.
        bool MenuRow(float x, float y, float width, float height, string label, bool selected, int size, ref int index, int myIndex)
        {
            if (Hovered(x, y, width, height) && index != myIndex) { index = myIndex; PlaySfx("tick"); }
            if (selected)
            {
                Box(x, y, width, height, new Color(1f, 0.82f, 0.25f, 0.14f));
                Box(x, y, 4, height, Yellow);
                Text(x, y, width, height, $"> {label} <", size, Yellow);
            }
            else Text(x, y, width, height, label, size, Color.white);
            return Clicked(x, y, width, height);
        }

        void Panel(float x, float y, float width, float height, Color border)
        {
            Box(x - 4, y - 4, width + 8, height + 8, border);
            Box(x, y, width, height, new Color(0.04f, 0.05f, 0.1f, 0.96f));
        }

        void Footer(float w, string hint) => Text(0, VH - 34, w, 20, hint, 8, new Color(0.7f, 0.75f, 0.85f));

        void DrawSplash(float w)
        {
            Box(0, 0, w, VH, new Color(0.02f, 0.03f, 0.07f, 0.8f));
            Text(0, 80, w, 60, "CIRCUIT RUNNER", 40, Yellow);
            Text(0, 145, w, 24, "A REPAIR BOT ADVENTURE", 10, Cyan);

            // The seven bots, bouncing in a wave.
            int n = Characters.All.Length;
            float size = 56f, gap = 72f, x0 = w * 0.5f - gap * (n - 1) * 0.5f - size * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 3f + i * 0.6f)) * -12f;
                Icon($"player_idle_{Characters.All[i].code}", x0 + i * gap, 220 + bob, size);
            }
            if (Blink) Text(0, 360, w, 30, "PRESS ANY KEY", 16, Color.white);
            if (Clicked(0, 0, w, VH)) { menuIndex = 0; GoTo(State.Menu); }
            Text(0, VH - 30, w - 12, 20, $"{Credit}  {BuildVersion}", 8, new Color(1f, 1f, 1f, 0.5f), TextAnchor.MiddleRight);
        }

        void DrawMainMenu(float w)
        {
            Box(0, 0, w, VH, new Color(0.02f, 0.03f, 0.07f, 0.86f));
            Text(0, 40, w, 50, "CIRCUIT RUNNER", 28, Yellow);
            Text(0, 92, w, 20, $"LAST BOT: {Bot.bot}  -  {Characters.Abilities[abilityIndex].name}", 8, new Color(0.7f, 0.75f, 0.85f));
            float bob = Mathf.Sin(Time.unscaledTime * 3f) * 4f;
            Icon($"player_idle_{Bot.code}", w * 0.5f - 290, 220 + bob, 96);
            Icon($"player_idle_{Characters.All[(discIndex + 3) % Characters.All.Length].code}", w * 0.5f + 194, 220 - bob, 96, 0.5f);

            var items = MainItems;
            for (int i = 0; i < items.Length; i++)
            {
                float y = 150 + i * 50;
                if (MenuRow(w * 0.5f - 150, y, 300, 40, items[i], i == menuIndex, 14, ref menuIndex, i)) ActivateMain(i);
            }
            Footer(w, "UP/DOWN: SELECT    ENTER: OK    ESC: BACK    MOUSE WORKS TOO");
        }

        void DrawAbout(float w)
        {
            Box(0, 0, w, VH, new Color(0.02f, 0.03f, 0.07f, 0.86f));
            float pw = 680, px = w * 0.5f - pw * 0.5f;
            Panel(px, 60, pw, 400, Cyan);
            Text(px, 80, pw, 30, "ABOUT CIRCUIT RUNNER", 16, Yellow);
            string[] lines =
            {
                "A 2D pixel-art platformer about rebuilding a circuit",
                "before a power surge fries it.",
                "",
                "Design, code, pixel art and music: Khushal Saini",
                "Electrical Engineering, Arizona State University",
                "",
                "Built in Unity (C#) as a QA testing project:",
                "game spec, test cases, bug log, automated smoke test.",
                "",
                "Font: Press Start 2P by CodeMan38 (SIL Open Font License)",
                $"Build {BuildVersion}",
            };
            for (int i = 0; i < lines.Length; i++)
                Text(px, 130 + i * 24, pw, 20, lines[i], 8, i == 3 ? Cyan : Color.white);
            if (MenuRow(w * 0.5f - 80, 420, 160, 30, "BACK", true, 10, ref menuIndex, menuIndex)) GoTo(menuReturn);
            Footer(w, "ENTER / ESC: BACK");
        }

        void DrawSettings(float w)
        {
            Box(0, 0, w, VH, new Color(0.02f, 0.03f, 0.07f, 0.86f));
            float pw = 620, px = w * 0.5f - pw * 0.5f;
            Panel(px, 70, pw, 360, Cyan);
            Text(px, 90, pw, 30, "SETTINGS", 16, Yellow);

            string[] labels = { "MUSIC VOLUME", "SOUND EFFECTS", "SCREEN SHAKE", "BACK" };
            for (int row = 0; row < 4; row++)
            {
                float y = 150 + row * 64;
                bool sel = row == settingsIndex;
                if (Hovered(px + 20, y, pw - 40, 48) && settingsIndex != row) { settingsIndex = row; PlaySfx("tick"); }
                if (sel) { Box(px + 20, y, pw - 40, 48, new Color(1f, 0.82f, 0.25f, 0.12f)); Box(px + 20, y, 4, 48, Yellow); }
                Color c = sel ? Yellow : Color.white;

                if (row == 3)
                {
                    Text(px, y, pw, 48, sel ? "> BACK <" : "BACK", 12, c);
                    if (Clicked(px + 20, y, pw - 40, 48)) GoTo(menuReturn);
                    continue;
                }
                Text(px + 40, y, 260, 48, labels[row], 10, c, TextAnchor.MiddleLeft);
                float vx = px + 300;
                if (row < 2)
                {
                    int value = row == 0 ? musicVolume : sfxVolume;
                    Text(vx, y, 24, 48, "<", 12, c);
                    for (int s = 0; s < 10; s++)
                        Box(vx + 30 + s * 20, y + 16, 16, 16, s < value ? (sel ? Yellow : LedGreen) : new Color(1f, 1f, 1f, 0.15f));
                    Text(vx + 232, y, 24, 48, ">", 12, c);
                    if (Clicked(vx, y, 26, 48)) { settingsIndex = row; AdjustSetting(row, -1); }
                    if (Clicked(vx + 230, y, 26, 48)) { settingsIndex = row; AdjustSetting(row, 1); }
                }
                else
                {
                    Text(vx, y, 256, 48, screenShake ? "< ON >" : "< OFF >", 12, c);
                    if (Clicked(vx, y, 256, 48)) { settingsIndex = row; AdjustSetting(row, 1); }
                }
            }
            Text(px, 408, pw, 16, "TIP: PRESS M ANYTIME TO MUTE THE MUSIC", 8, new Color(0.6f, 0.7f, 0.8f));
            Footer(w, "UP/DOWN: SELECT    LEFT/RIGHT: CHANGE    ESC: BACK");
        }

        void DrawBestRuns(float w)
        {
            Box(0, 0, w, VH, new Color(0.02f, 0.03f, 0.07f, 0.86f));
            float pw = 700, px = w * 0.5f - pw * 0.5f;
            Panel(px, 50, pw, 420, LedGreen);
            Text(px, 66, pw, 30, "YOUR BEST RUNS", 16, Yellow);
            if (bestRunsView.Count == 0)
            {
                Text(px, 200, pw, 24, "NO RUNS YET.", 12, Color.white);
                Text(px, 232, pw, 24, "FINISH ALL THREE STEPS TO GET ON THE BOARD!", 8, LedGreen);
            }
            else
            {
                Color head = new Color(0.5f, 0.75f, 0.55f);
                Text(px + 30, 110, pw - 60, 18, "#   TIME     BOT      ABILITY", 8, head, TextAnchor.MiddleLeft);
                Text(px + 30, 110, pw - 60, 18, "DEATHS  SCORE", 8, head, TextAnchor.MiddleRight);
                for (int i = 0; i < bestRunsView.Count && i < 10; i++)
                {
                    var r = bestRunsView[i];
                    float y = 136 + i * 28;
                    Color c = i == 0 ? Yellow : LedGreen;
                    string ab = r.ability >= 0 && r.ability < Characters.Abilities.Length ? Characters.Abilities[r.ability].name : "-";
                    Text(px + 30, y, pw - 60, 22, $"{i + 1,-3} {FormatTime(r.time)}  {r.bot,-8} {ab}", 10, c, TextAnchor.MiddleLeft);
                    Text(px + 30, y, pw - 60, 22, $"{r.deaths,3}  {(r.score >= 0 ? r.score.ToString() : "-"),5}", 10, c, TextAnchor.MiddleRight);
                }
            }
            Text(px, 436, pw, 18, $"RUNS COMPLETED ON THIS DEVICE: {PlayerPrefs.GetInt(RunsPlayedKey, 0)}", 8, Color.white);
            Footer(w, "ENTER / ESC: BACK");
        }

        void DrawSelectCharacter(float w)
        {
            Box(0, 0, w, VH, new Color(0.02f, 0.03f, 0.07f, 0.86f));
            Text(0, 30, w, 30, "CHOOSE YOUR SPECIALIZATION", 16, Yellow);
            Text(0, 62, w, 18, "STEP 1 OF 2", 8, Cyan);

            var d = Bot;
            float cw = 380, cx = w * 0.5f - cw * 0.5f;
            Panel(cx, 92, cw, 250, d.color);
            float bob = Mathf.Sin(Time.unscaledTime * 3f) * 5f;
            Icon($"player_idle_{d.code}", w * 0.5f - 56, 104 + bob, 112);
            Text(cx, 226, cw, 30, d.bot, 22, d.color);
            Text(cx, 262, cw, 20, d.field, 10, Color.white);
            var blurb = Wrap(d.blurb, (int)((cw - 30) / 8));
            for (int i = 0; i < blurb.Count; i++) Text(cx, 290 + i * 18, cw, 16, blurb[i], 8, new Color(0.75f, 0.8f, 0.9f));

            Text(cx - 70, 180, 50, 50, "<", 24, Color.white);
            Text(cx + cw + 20, 180, 50, 50, ">", 24, Color.white);
            if (Clicked(cx - 70, 180, 50, 50)) Step(ref discIndex, -1, Characters.All.Length);
            if (Clicked(cx + cw + 20, 180, 50, 50)) Step(ref discIndex, 1, Characters.All.Length);

            int n = Characters.All.Length;
            float size = 40f, gap = 58f, x0 = w * 0.5f - gap * (n - 1) * 0.5f - size * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float x = x0 + i * gap;
                if (i == discIndex) Box(x - 6, 366, size + 12, size + 12, new Color(1f, 0.82f, 0.25f, 0.3f));
                Icon($"player_idle_{Characters.All[i].code}", x, 372, size, i == discIndex ? 1f : 0.45f);
                if (Clicked(x - 6, 366, size + 12, size + 12)) { discIndex = i; PlaySfx("tick"); }
            }
            if (MenuRow(w * 0.5f - 100, 430, 200, 34, "NEXT", true, 12, ref discIndex, discIndex)) GoTo(State.SelectAbility);
            Footer(w, "LEFT/RIGHT: CHOOSE    ENTER: NEXT    ESC: BACK");
        }

        void DrawSelectAbility(float w)
        {
            Box(0, 0, w, VH, new Color(0.02f, 0.03f, 0.07f, 0.86f));
            Text(0, 30, w, 30, "CHOOSE YOUR ABILITY", 16, Yellow);
            Text(0, 62, w, 18, "STEP 2 OF 2", 8, Cyan);

            var d = Bot;
            float lx = w * 0.5f - 330;
            Panel(lx, 110, 170, 230, d.color);
            Icon($"player_idle_{d.code}{(ChosenAbility == Ability.MultiBolt ? "_zap" : "")}", lx + 37, 130, 96);
            Text(lx, 240, 170, 24, d.bot, 14, d.color);
            var f = Wrap(d.field, 16);
            for (int i = 0; i < f.Count; i++) Text(lx, 272 + i * 18, 170, 16, f[i], 8, Color.white);

            float rx = w * 0.5f - 120, rw = 450;
            for (int i = 0; i < Characters.Abilities.Length; i++)
            {
                var a = Characters.Abilities[i];
                float y = 100 + i * 52;
                bool sel = i == abilityIndex;
                if (Hovered(rx, y, rw, 44) && !sel) { abilityIndex = i; PlaySfx("tick"); }
                if (sel) { Box(rx, y, rw, 44, new Color(1f, 0.82f, 0.25f, 0.14f)); Box(rx, y, 4, 44, Yellow); }
                Icon(a.icon, rx + 16, y + 6, 32, sel ? 1f : 0.6f);
                Text(rx + 64, y, rw - 70, 44, a.name, 12, sel ? Yellow : Color.white, TextAnchor.MiddleLeft);
                if (Clicked(rx, y, rw, 44)) { if (sel) BeginStory(); else { abilityIndex = i; PlaySfx("tick"); } }
            }
            var desc = Wrap(Characters.Abilities[abilityIndex].desc, (int)(rw / 10));
            for (int i = 0; i < desc.Count; i++) Text(rx, 372 + i * 22, rw, 20, desc[i], 10, Cyan, TextAnchor.MiddleLeft);
            if (MenuRow(w * 0.5f - 100, 440, 200, 34, "START", true, 12, ref abilityIndex, abilityIndex)) BeginStory();
            Footer(w, "UP/DOWN: CHOOSE    ENTER: START    ESC: BACK");
        }

        void DrawStory(float w)
        {
            Box(0, 0, w, VH, new Color(0.02f, 0.03f, 0.07f, 0.7f));
            var (speaker, text) = story[storyLine];
            bool ai = speaker == "LAB AI";
            Color tag = ai ? LedGreen : Bot.color;

            // Hold-to-skip hint
            Text(w - 260, 16, 240, 16, "HOLD SPACE TO SKIP", 8, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleRight);
            Box(w - 180, 38, 160, 6, new Color(1f, 1f, 1f, 0.15f));
            Box(w - 180, 38, 160 * Mathf.Clamp01(skipHold), 6, Yellow);
            Text(20, 16, 400, 16, $"{Bot.bot}  -  {Bot.field}", 8, Bot.color, TextAnchor.MiddleLeft);

            // Dialogue box
            float bx = 40, by = 318, bw = w - 80, bh = 180;
            Panel(bx, by, bw, bh, tag);
            Box(bx + 16, by - 28, 160, 26, tag);
            Text(bx + 16, by - 28, 160, 26, speaker, 10, new Color(0.05f, 0.05f, 0.1f));
            Box(bx + 16, by + 20, 112, 112, new Color(0.12f, 0.14f, 0.2f));
            Icon(ai ? "lab_ai" : $"player_idle_{Bot.code}", bx + 24, by + 28, 96);

            float tx = bx + 150, tw = bw - 170;
            var lines = Wrap(text, (int)(tw / 10));
            int remaining = (int)storyChars;
            for (int i = 0; i < lines.Count && remaining > 0; i++)
            {
                string shown = lines[i].Length <= remaining ? lines[i] : lines[i].Substring(0, remaining);
                Text(tx, by + 22 + i * 26, tw, 22, shown, 10, Color.white, TextAnchor.MiddleLeft);
                remaining -= lines[i].Length + 1;
            }
            Text(bx, by + bh - 30, bw - 20, 20, $"{storyLine + 1}/{story.Count}", 8, new Color(1f, 1f, 1f, 0.4f), TextAnchor.MiddleRight);
            if (storyChars >= text.Length && Blink)
                Text(bx, by + bh - 30, bw - 80, 20, "ENTER >", 8, Yellow, TextAnchor.MiddleRight);
            if (Clicked(0, 0, w, VH)) AdvanceStory();
        }

        static List<string> Wrap(string text, int maxChars)
        {
            var lines = new List<string>();
            string line = "";
            foreach (var word in text.Split(' '))
            {
                if (line.Length == 0) line = word;
                else if (line.Length + 1 + word.Length <= maxChars) line += " " + word;
                else { lines.Add(line); line = word; }
            }
            if (line.Length > 0) lines.Add(line);
            return lines;
        }
    }
}
