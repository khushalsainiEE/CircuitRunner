using UnityEngine;

namespace CircuitRunner
{
    // Mid-run pause menu, the Story Log, per-speaker talking sounds, and recovery after a script reload.
    public partial class Game
    {
        static readonly string[] PauseItems =
            { "RESUME", "RESTART LEVEL", "RESTART RUN", "CHANGE BOT / ABILITY", "STORY LOG", "SETTINGS", "ABOUT", "QUIT TO MAIN MENU" };

        State menuReturn = State.Menu;   // where SETTINGS and ABOUT go back to: the main menu or the pause menu
        int pauseIndex;
        string confirmItem;              // a pause option waiting for "are you sure?" (null = no popup)
        int confirmIndex;                // 0 = NO (the default, so Enter twice never wipes a run), 1 = YES
        float storyLogScroll;
        float levelStartRunTime;         // run timer when the current level began (RESTART LEVEL rewinds to it)
        bool levelStartZap;

        bool InPauseMenus => menuReturn == State.Paused &&
            (state == State.Paused || state == State.StoryLog || state == State.Settings || state == State.About);

        // ---------- pause ----------

        void OpenPause()
        {
            menuReturn = State.Paused;
            pauseIndex = 0;
            confirmItem = null;
            state = State.Paused;
            Time.timeScale = 0f;
            if (player != null) player.inputEnabled = false;
            Controls.Sim.Reset();
            PlaySfx("tick");
            Debug.Log($"[{BuildVersion}] Paused on level {levelIndex + 1} at {FormatTime(runTime)}");
        }

        void LeavePause()
        {
            Time.timeScale = 1f;
            menuReturn = State.Menu;
        }

        // What each risky option will do, shown before it happens.
        string[] ConfirmLines(string item)
        {
            switch (item)
            {
                case "RESTART LEVEL": return new[] {
                    $"STEP {levelIndex + 1} STARTS OVER FROM THE BEGINNING.",
                    $"YOUR TIMER GOES BACK TO {FormatTime(levelStartRunTime)} (WHEN THIS STEP STARTED).",
                    "PARTS YOU COLLECTED ON THIS STEP ARE LOST. DEATHS STAY." };
                case "RESTART RUN": return new[] {
                    "YOU GO BACK TO STEP 1 WITH THE SAME BOT AND ABILITY.",
                    "TIME, DEATHS AND SCORE RESET TO ZERO.",
                    "THIS RUN WILL NOT BE SAVED TO YOUR BEST RUNS." };
                case "CHANGE BOT / ABILITY": return new[] {
                    "THIS RUN ENDS AND WILL NOT BE SAVED.",
                    "TIME, DEATHS AND SCORE RESET TO ZERO.",
                    "YOU PICK A NEW BOT AND ABILITY, THEN START AT STEP 1." };
                case "QUIT TO MAIN MENU": return new[] {
                    "THIS RUN ENDS AND WILL NOT BE SAVED.",
                    "YOUR PROGRESS ON THIS RUN IS LOST." };
            }
            return null;
        }

        static string ConfirmYes(string item) =>
            item == "RESTART LEVEL" ? "YES, RESTART STEP" : item == "RESTART RUN" ? "YES, RESTART RUN" :
            item == "QUIT TO MAIN MENU" ? "YES, QUIT" : "YES, CHANGE";

        void PauseAction(string item, bool confirmed = false)
        {
            if (!confirmed && ConfirmLines(item) != null)
            {
                confirmItem = item;
                confirmIndex = 0;
                PlaySfx("alarm");
                return;
            }
            confirmItem = null;
            PlaySfx("pickup");
            switch (item)
            {
                case "RESUME":
                    LeavePause();
                    state = State.Playing;
                    if (player != null) player.inputEnabled = true;
                    break;

                case "RESTART LEVEL": // rewinds the run timer to when this level started
                    LeavePause();
                    runTime = levelStartRunTime;
                    boltKills = levelStartBolt; stompKills = levelStartStomp; // kills on this attempt don't count twice
                    zapCarried = levelStartZap;
                    Debug.Log($"[{BuildVersion}] Level {levelIndex + 1} restarted from the pause menu, timer back to {FormatTime(runTime)}");
                    BeginLevel(levelIndex);
                    break;

                case "RESTART RUN": // back to step 1 with the timer, deaths and sparks at zero
                    LeavePause();
                    Debug.Log($"[{BuildVersion}] Run restarted from the pause menu");
                    StartRun();
                    break;

                case "CHANGE BOT / ABILITY": // the run starts over after choosing
                    LeavePause();
                    runTime = 0f;
                    deaths = sparksDefeated = boltKills = stompKills = 0;
                    state = State.SelectCharacter;
                    BuildLevel(0);
                    break;

                case "STORY LOG":
                    storyLogScroll = 0f;
                    GoTo(State.StoryLog);
                    break;

                case "SETTINGS": settingsIndex = 0; GoTo(State.Settings); break;
                case "ABOUT": GoTo(State.About); break;

                case "QUIT TO MAIN MENU":
                    LeavePause();
                    menuIndex = 0;
                    state = State.Menu;
                    BuildLevel(0);
                    break;
            }
        }

        void UpdatePause()
        {
            if (confirmItem != null)
            {
                if (Controls.Left() || Controls.Right() || Controls.Up() || Controls.Down()) Step(ref confirmIndex, 1, 2);
                if (Controls.Confirm()) { if (confirmIndex == 1) PauseAction(confirmItem, true); else CancelConfirm(); }
                else if (Controls.Back() || Controls.Pause()) CancelConfirm();
                return;
            }
            if (Controls.Up()) Step(ref pauseIndex, -1, PauseItems.Length);
            if (Controls.Down()) Step(ref pauseIndex, 1, PauseItems.Length);
            if (Controls.Confirm()) PauseAction(PauseItems[pauseIndex]);
            else if (Controls.Pause() || Controls.Back()) PauseAction("RESUME");
        }

        void CancelConfirm()
        {
            confirmItem = null;
            PlaySfx("tick");
        }

        void UpdateStoryLog()
        {
            if (Controls.Up()) storyLogScroll = Mathf.Max(0f, storyLogScroll - 60f);
            if (Controls.Down()) storyLogScroll += 60f;
            if (Controls.Back() || Controls.Confirm()) GoTo(State.Paused);
        }

        void DrawPause(float w)
        {
            Box(0, 0, w, VH, new Color(0.02f, 0.03f, 0.07f, 0.75f));
            float pw = 420, px = w * 0.5f - pw * 0.5f;
            Panel(px, 40, pw, 460, Bot.color);
            Text(px, 56, pw, 30, "PAUSED", 20, Yellow);
            Text(px, 92, pw, 16, $"{Bot.bot}  -  {Characters.Abilities[abilityIndex].name}", 8, Bot.color);
            Text(px, 110, pw, 16, $"STEP {levelIndex + 1}   TIME {FormatTime(runTime)}   DEATHS {deaths}", 8, new Color(0.75f, 0.8f, 0.9f));
            for (int i = 0; i < PauseItems.Length; i++)
            {
                float y = 138 + i * 42;
                if (confirmItem != null) { Text(px + 20, y, pw - 40, 36, PauseItems[i], 11, new Color(1f, 1f, 1f, 0.3f)); continue; }
                if (MenuRow(px + 20, y, pw - 40, 36, PauseItems[i], i == pauseIndex, 11, ref pauseIndex, i))
                    PauseAction(PauseItems[i]);
            }
            if (confirmItem != null) { DrawConfirm(w); return; }
            Footer(w, "UP/DOWN: SELECT    ENTER: OK    ESC / P: RESUME");
        }

        void DrawConfirm(float w)
        {
            var warn = new Color(1f, 0.5f, 0.35f);
            var lines = ConfirmLines(confirmItem);
            float pw = Mathf.Min(w - 60, 700), px = w * 0.5f - pw * 0.5f, py = 150, ph = 140 + lines.Length * 24;
            Box(0, 0, w, VH, new Color(0f, 0f, 0f, 0.5f));
            Panel(px, py, pw, ph, warn);
            Text(px, py + 14, pw, 28, $"{confirmItem}?", 16, warn);
            for (int i = 0; i < lines.Length; i++)
                Text(px + 20, py + 56 + i * 24, pw - 40, 20, lines[i], 8, Color.white);
            float by = py + ph - 52, bw = 260;
            string[] options = { "NO, GO BACK", ConfirmYes(confirmItem) };
            for (int i = 0; i < 2; i++)
            {
                float bx = w * 0.5f + (i == 0 ? -bw - 10 : 10);
                if (MenuRow(bx, by, bw, 36, options[i], i == confirmIndex, 10, ref confirmIndex, i))
                {
                    if (i == 1) PauseAction(confirmItem, true); else CancelConfirm();
                    return;
                }
            }
            Footer(w, "LEFT/RIGHT: CHOOSE    ENTER: OK    ESC: GO BACK");
        }

        // Every line of the intro, who said it, in their color.
        void DrawStoryLog(float w)
        {
            Box(0, 0, w, VH, new Color(0.02f, 0.03f, 0.07f, 0.9f));
            float pw = Mathf.Min(w - 80, 860), px = w * 0.5f - pw * 0.5f, top = 70, bottom = 470;
            Panel(px, top - 30, pw, bottom - top + 50, Cyan);
            Text(px, top - 22, pw, 24, "STORY LOG", 14, Yellow);

            if (story == null || story.Count == 0) { Text(px, top, pw, 200, "NO DIALOGUE YET.", 10, Color.white); }
            else
            {
                var who = storyBot ?? Bot;
                var e = Event.current;
                if (e.type == EventType.ScrollWheel) { storyLogScroll += e.delta.y * 12f; e.Use(); }
                float textX = px + 84, textW = pw - 104;
                int perLine = Mathf.Max(20, (int)(textW / 8));
                // measure total height so scrolling stops at the end
                float total = 0f;
                foreach (var entry in story) total += Mathf.Max(28 + Wrap(entry.text, perLine).Count * 16, 60) + 12;
                float maxScroll = Mathf.Max(0f, total - (bottom - top - 24));
                storyLogScroll = Mathf.Clamp(storyLogScroll, 0f, maxScroll);

                GUI.BeginGroup(R(px, top + 8, pw, bottom - top - 24));
                float y = -storyLogScroll;
                foreach (var (speaker, text) in story)
                {
                    bool ai = speaker == "LAB AI";
                    var lines = Wrap(text, perLine);
                    float h = 28 + lines.Count * 16;
                    if (y + h > 0 && y < bottom - top)
                    {
                        BoxLocal(16, y, 56, 56, new Color(0.12f, 0.14f, 0.2f));
                        IconLocal(ai ? "lab_ai" : $"player_idle_{who.code}", 20, y + 4, 48);
                        TextLocal(84, y + 2, textW, 20, speaker, 10, ai ? LedGreen : who.color);
                        for (int i = 0; i < lines.Count; i++)
                            TextLocal(84, y + 26 + i * 16, textW, 16, lines[i], 8, Color.white);
                    }
                    y += Mathf.Max(h, 60) + 12;
                }
                GUI.EndGroup();
                if (storyLogScroll < maxScroll - 1f && Blink) Text(px, bottom + 2, pw - 16, 14, "MORE BELOW - DOWN", 8, Yellow, TextAnchor.MiddleRight);
                if (storyLogScroll > 1f) Text(px, top - 22, pw - 16, 24, "UP FOR MORE", 8, new Color(1f, 1f, 1f, 0.5f), TextAnchor.MiddleRight);
            }
            Footer(w, "UP/DOWN OR MOUSE WHEEL: SCROLL    ENTER / ESC: BACK");
        }

        // Group-relative drawing helpers (GUI.BeginGroup shifts the origin).
        void BoxLocal(float x, float y, float w, float h, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(x * ui, y * ui, w * ui, h * ui), Texture2D.whiteTexture);
            GUI.color = old;
        }

        void IconLocal(string spriteName, float x, float y, float size) =>
            GUI.DrawTexture(new Rect(x * ui, y * ui, size * ui, size * ui), GetSprite(spriteName).texture);

        void TextLocal(float x, float y, float w, float h, string text, int size, Color color)
        {
            var st = Style(size, TextAnchor.MiddleLeft);
            float s = Mathf.Max(1f, size / 8f);
            SetColor(st, new Color(0f, 0f, 0f, 0.85f));
            GUI.Label(new Rect((x + s) * ui, (y + s) * ui, w * ui, h * ui), text, st);
            SetColor(st, color);
            GUI.Label(new Rect(x * ui, y * ui, w * ui, h * ui), text, st);
        }

        // ---------- talking sounds ----------
        // A short square-wave blip per letter, Game Boy RPG style. Each speaker has their own pitch.

        static readonly float[] BlipHz = { 880f, 620f, 760f, 520f, 820f, 700f, 980f }; // QUBIT..ECHO

        void AddTalkSounds()
        {
            sounds["text_ai"] = (Tone(300f, 270f, 0.035f), 0.5f); // lower, slightly falling: the lab computer
            for (int i = 0; i < Characters.All.Length; i++)
                sounds["text_" + Characters.All[i].code] = (Tone(BlipHz[i % BlipHz.Length], BlipHz[i % BlipHz.Length], 0.03f), 0.45f);
        }

        string TalkSound(string speaker) => speaker == "LAB AI" ? "text_ai" : "text_" + Bot.code;

        // ---------- recovery after a script reload during Play ----------
        // If Unity recompiles while the game runs, static and dictionary state is wiped. Rebuild it instead of
        // throwing errors every frame (that was BUG-005: no sound, no jumping, no pit deaths).

        void OnEnable()
        {
            if (I != null && I != this) return;
            I = this;
            if (sounds.Count > 0) return; // normal start: Awake already did everything

            Debug.LogWarning($"[{BuildVersion}] Scripts reloaded during Play. Rebuilding the game state.");
            if (cam == null) cam = Camera.main;
            if (pixelFont == null) pixelFont = Resources.Load<Font>("Fonts/PressStart2P");
            styles.Clear();
            InitAudio();
            if (story == null) { story = Characters.Story(Bot, ChosenAbility); storyBot = Bot; }
            Time.timeScale = 1f;
            menuReturn = State.Menu;
            foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
                if (go.name.StartsWith("Level ") || go.name == "Finale Board") Destroy(go);
            levelRoot = null;

            if (state == State.Finale || state == State.Paused || state == State.StoryLog) state = State.Menu;
            if (state == State.Playing) state = State.LevelIntro;
            if (state == State.LevelIntro) introTimer = 2f;
            BuildLevel(state == State.LevelIntro ? levelIndex : 0);
        }
    }
}
