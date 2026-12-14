using System;
using System.Collections.Generic;
using UnityEngine;

namespace CircuitRunner
{
    // The Circuit Runner theme: an original chiptune, synthesized in code the way NES-era consoles did it
    // (two square-wave channels, a triangle-wave bass and noise drums). No audio files, no licensing.
    //
    // The melody is written as one token per eighth note:  C5 = note,  - = hold the previous note,  . = rest.
    // Chords are given per half bar and drive the bass and the arpeggio channel.
    public static class Music
    {
        // A section (8 bars): the main hook, a rising "power-up" arpeggio.
        const string MelodyA =
            "G4 - C5 - E5 G5 - E5   A5 - G5 E5 - C5 D5 -   F5 - A5 - G5 F5 E5 -   D5 - - B4 - D5 G5 -  " +
            "G4 - C5 - E5 G5 - E5   A5 - C6 - B5 A5 G5 -   A5 G5 F5 - D5 E5 F5 -   E5 - C5 - G4 - C5 . ";
        // B section (8 bars): the answer, climbing back into the hook.
        const string MelodyB =
            "C5 - E5 - A5 - G5 E5   F5 - E5 - D5 - C5 -   E5 - G5 - C6 - B5 G5   A5 - G5 - - - D5 -  " +
            "C5 - E5 - A5 - G5 E5   F5 - A5 - C6 - A5 F5   G5 - F5 E5 D5 - B4 -   D5 - G5 - B5 - D6 . ";
        static readonly string[] ChordsA = { "C", "C", "Am", "Am", "F", "F", "G", "G", "C", "C", "Am", "Am", "F", "G", "C", "C" };
        static readonly string[] ChordsB = { "Am", "Am", "F", "F", "C", "C", "G", "G", "Am", "Am", "F", "F", "G", "G", "G", "G" };
        const string DrumBar = "k h s h k k s h";

        const int Rate = 22050;

        // Bass root (MIDI note, octave 2) and arpeggio triad (octave 3-4) for each chord.
        static readonly Dictionary<string, (int root, int[] triad)> Chords = new Dictionary<string, (int, int[])>
        {
            ["C"] = (36, new[] { 60, 64, 67 }),
            ["Am"] = (45, new[] { 57, 60, 64 }),
            ["F"] = (41, new[] { 53, 57, 60 }),
            ["G"] = (43, new[] { 55, 59, 62 }),
        };

        public static AudioClip Title() => RenderSong("theme_title", 112f, drums: false, leadDuty: 0.5f, leadVolume: 0.17f);
        public static AudioClip Level() => RenderSong("theme_level", 150f, drums: true, leadDuty: 0.25f, leadVolume: 0.2f);
        public static AudioClip Finale() => RenderSong("theme_finale", 120f, drums: true, leadDuty: 0.5f, leadVolume: 0.2f);
        public static AudioClip LevelClearJingle() => RenderLead("jingle_clear", "G5 C6 E6 G6 - - E6 G6 - - - .", 320f, 0.5f, 0.25f);
        public static AudioClip DeathJingle() => RenderLead("jingle_death", "C5 B4 Bb4 A4 - G4 - - .", 260f, 0.5f, 0.22f);

        static AudioClip RenderSong(string name, float bpm, bool drums, float leadDuty, float leadVolume)
        {
            string melody = MelodyA + MelodyB;
            var chords = new List<string>(ChordsA);
            chords.AddRange(ChordsB);
            var notes = Parse(melody);
            int steps = notes[notes.Count - 1].start; // song length in eighth notes
            float stepSec = 60f / bpm / 2f;
            var buf = new float[Mathf.CeilToInt(steps * stepSec * Rate)];

            // Lead: square wave with a touch of vibrato on long notes.
            AddVoice(buf, notes, stepSec, f => Square(f, leadDuty), leadVolume, vibrato: true);

            for (int half = 0; half < chords.Count; half++)
            {
                var (root, triad) = Chords[chords[half]];
                for (int i = 0; i < 4; i++)
                {
                    int step = half * 4 + i;
                    // Bass: triangle wave bouncing between root and octave.
                    AddNote(buf, step * stepSec, stepSec * 0.9f, Freq(root + (i % 2 == 0 ? 0 : 12)), Triangle, 0.28f);
                    // Arpeggio: thin square, quiet, up and down the chord.
                    int[] order = { 0, 1, 2, 1 };
                    AddNote(buf, step * stepSec, stepSec * 0.8f, Freq(triad[order[i]] + 12), Square125, 0.06f);
                }
            }

            if (drums)
            {
                var hits = DrumBar.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var rng = new System.Random(11);
                for (int step = 0; step < steps; step++)
                {
                    float t = step * stepSec;
                    switch (hits[step % hits.Length])
                    {
                        case "k": AddKick(buf, t); break;
                        case "s": AddNoise(buf, t, 0.12f, 0.16f, rng); break;
                        case "h": AddNoise(buf, t, 0.03f, 0.05f, rng); break;
                    }
                }
            }
            return ToClip(name, buf);
        }

        static AudioClip RenderLead(string name, string tokens, float bpm, float duty, float volume)
        {
            var notes = Parse(tokens);
            float stepSec = 60f / bpm / 2f;
            var buf = new float[Mathf.CeilToInt(notes[notes.Count - 1].start * stepSec * Rate) + Rate / 10];
            AddVoice(buf, notes, stepSec, f => Square(f, duty), volume, vibrato: false);
            return ToClip(name, buf);
        }

        // ---------- synthesis ----------

        delegate float Wave(float phase);
        static Wave Square(float _, float duty) => p => p < duty ? 1f : -1f;
        static float Square125(float p) => p < 0.125f ? 1f : -1f;
        static float Triangle(float p) => 4f * Mathf.Abs(p - 0.5f) - 1f;

        // Token list -> (start step, length in steps, frequency); frequency 0 = rest.
        static List<(int start, int len, float freq)> Parse(string tokens)
        {
            var list = new List<(int, int, float)>();
            var parts = tokens.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i] == "-" || parts[i] == ".") continue;
                int len = 1;
                while (i + len < parts.Length && parts[i + len] == "-") len++;
                list.Add((i, len, Freq(Midi(parts[i]))));
            }
            // Store total length as a final zero-length marker so callers know the song length.
            list.Add((parts.Length, 0, 0f));
            return list;
        }

        static void AddVoice(float[] buf, List<(int start, int len, float freq)> notes, float stepSec,
                             Func<float, Wave> waveFor, float volume, bool vibrato)
        {
            foreach (var n in notes)
            {
                if (n.len == 0) continue;
                float dur = n.len * stepSec * 0.92f;
                AddNote(buf, n.start * stepSec, dur, n.freq, waveFor(n.freq), volume, vibrato && n.len >= 3);
            }
        }

        static void AddNote(float[] buf, float start, float dur, float freq, Wave wave, float volume, bool vibrato = false)
        {
            int s0 = (int)(start * Rate), count = (int)(dur * Rate);
            double phase = 0;
            for (int i = 0; i < count && s0 + i < buf.Length; i++)
            {
                float t = (float)i / Rate;
                float f = freq;
                if (vibrato && t > 0.15f) f *= 1f + 0.006f * Mathf.Sin(t * 2f * Mathf.PI * 6f);
                phase += f / Rate;
                phase -= Math.Floor(phase);
                // Envelope: quick attack, slight decay, short release at the end.
                float env = Mathf.Min(1f, t / 0.004f) * Mathf.Lerp(1f, 0.75f, Mathf.Min(1f, t / 0.15f));
                float remaining = dur - t;
                if (remaining < 0.02f) env *= remaining / 0.02f;
                buf[s0 + i] += wave((float)phase) * volume * env;
            }
        }

        static void AddKick(float[] buf, float start)
        {
            int s0 = (int)(start * Rate), count = (int)(0.12f * Rate);
            double phase = 0;
            for (int i = 0; i < count && s0 + i < buf.Length; i++)
            {
                float k = (float)i / count;
                phase += Mathf.Lerp(140f, 40f, k) / Rate;
                buf[s0 + i] += Mathf.Sin((float)(phase * 2 * Math.PI)) * 0.45f * (1f - k);
            }
        }

        static void AddNoise(float[] buf, float start, float dur, float volume, System.Random rng)
        {
            int s0 = (int)(start * Rate), count = (int)(dur * Rate);
            for (int i = 0; i < count && s0 + i < buf.Length; i++)
            {
                float k = (float)i / count;
                buf[s0 + i] += (float)(rng.NextDouble() * 2 - 1) * volume * (1f - k) * (1f - k);
            }
        }

        static AudioClip ToClip(string name, float[] buf)
        {
            for (int i = 0; i < buf.Length; i++) buf[i] = Mathf.Clamp(buf[i], -1f, 1f);
            var clip = AudioClip.Create(name, buf.Length, 1, Rate, false);
            clip.SetData(buf, 0);
            return clip;
        }

        public static float Peak(AudioClip clip)
        {
            var data = new float[clip.samples];
            clip.GetData(data, 0);
            float peak = 0f;
            foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            return peak;
        }

        // ---------- note names ----------

        static int Midi(string name)
        {
            int[] semis = { 9, 11, 0, 2, 4, 5, 7 }; // A B C D E F G
            int i = 0;
            int semi = semis[char.ToUpperInvariant(name[i++]) - 'A'];
            if (name[i] == '#') { semi++; i++; }
            else if (name[i] == 'b') { semi--; i++; }
            int octave = int.Parse(name.Substring(i));
            return 12 * (octave + 1) + semi;
        }

        static float Freq(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);
    }
}
