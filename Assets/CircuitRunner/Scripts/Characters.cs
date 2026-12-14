using System.Collections.Generic;
using UnityEngine;

namespace CircuitRunner
{
    public enum Ability { Overclock, DoubleJump, MultiBolt, PhaseShift, Jetpack }

    // One playable bot per electrical engineering specialization.
    public class Discipline
    {
        public string code;        // sprite suffix: player_idle_<code>.png
        public string bot;         // the bot's name
        public string field;       // the specialization
        public string blurb;       // one line for the character select screen
        public Color color;
        public string botLine;     // what the bot says about the disaster
        public string aiLine;      // what the Lab AI says is at stake
        public string catchphrase; // the bot's last line before the run starts
    }

    public static class Characters
    {
        public static readonly Discipline[] All =
        {
            new Discipline { code = "qe", bot = "QUBIT", field = "QUANTUM ENGINEERING", color = new Color(0.77f, 0.69f, 0.94f),
                blurb = "Keeps qubits cold and calm. Thinks in superposition.",
                botLine = "My qubits were mid-experiment. Decoherence I can handle. A blown board, I cannot.",
                aiLine = "The cryo controller runs on that board. If it stays dark, months of entanglement data are gone.",
                catchphrase = "Let's collapse this problem." },
            new Discipline { code = "pe", bot = "VOLTA", field = "POWER ELECTRONICS", color = new Color(0.96f, 0.67f, 0.33f),
                blurb = "Lives between the switch and the inductor. Fears no spike.",
                botLine = "That surge came straight through my converter stage. This one is personal.",
                aiLine = "Rebuild it, and prove your new design can take a hit like that.",
                catchphrase = "Switching on." },
            new Discipline { code = "sc", bot = "WAFER", field = "SEMICONDUCTORS", color = new Color(0.67f, 0.87f, 0.84f),
                blurb = "Grew up in the cleanroom. Knows every layer of every chip.",
                botLine = "Those diodes came out of the cleanroom last week. I know every layer in them.",
                aiLine = "Then you know there's no time to fab new ones. Save the parts we have.",
                catchphrase = "Etching a path through." },
            new Discipline { code = "ps", bot = "GRID", field = "POWER SYSTEMS", color = new Color(0.89f, 0.36f, 0.32f),
                blurb = "Keeps the lights on for the whole building.",
                botLine = "The surge came in from the substation feed. Half the building is on backup power.",
                aiLine = "Bring the board back and the load comes back with it. The whole floor is counting on you.",
                catchphrase = "Restoring power." },
            new Discipline { code = "ce", bot = "BYTE", field = "COMPUTER ENGINEERING", color = new Color(0.59f, 0.83f, 0.52f),
                blurb = "Half hardware, half firmware, all logic.",
                botLine = "The firmware is fine, I checked. It's the hardware that's scattered across the floor.",
                aiLine = "No board, no boot. Put it back together and I'll flash it the moment it powers up.",
                catchphrase = "Booting up." },
            new Discipline { code = "ss", bot = "FOURIER", field = "SIGNALS & SYSTEMS", color = new Color(0.52f, 0.79f, 0.95f),
                blurb = "Hears the world as frequencies. Hates noise.",
                botLine = "I saw the spike on my scope right before everything went dark. Pure noise since then.",
                aiLine = "Filter out the chaos and find the parts. The signal path has to be clean by morning.",
                catchphrase = "Locking onto the signal." },
            new Discipline { code = "cm", bot = "ECHO", field = "COMMUNICATIONS", color = new Color(0.48f, 0.59f, 0.95f),
                blurb = "Talks to satellites. Never drops a packet.",
                botLine = "That board was our only link to the field sensors. Right now we're transmitting nothing.",
                aiLine = "Rebuild it and get the uplink back online.",
                catchphrase = "Over and out." },
        };

        public static readonly (string name, string icon, string desc, string hint)[] Abilities =
        {
            ("OVERCLOCK", "ab_overclock", "Run 25% faster. Built for speedruns.", "You run 25% faster. Every second counts."),
            ("DOUBLE JUMP", "ab_doublejump", "Jump again in mid-air.", "Press jump again in mid-air for a second jump."),
            ("MULTI-BOLT", "ab_multibolt", "Start with the zapper. Fires 3 bolts at once.", "You start with the zapper and fire three bolts at once. Press X or J."),
            ("PHASE SHIFT", "ab_phase", "Ghost through sparks and spikes for 2 s.", "Press SHIFT or K to phase through sparks and spikes for 2 seconds. It recharges in 6."),
            ("JETPACK", "ab_jetpack", "Hold jump while falling to fly.", "Hold jump while falling to fire the jetpack. It refuels when you land."),
        };

        // The story intro for this bot and ability: (speaker, line). Speaker "LAB AI" uses the monitor portrait.
        public static List<(string speaker, string text)> Story(Discipline d, Ability a)
        {
            var ab = Abilities[(int)a];
            return new List<(string, string)>
            {
                ("LAB AI", "3:07 AM. A power surge just tore through the lab."),
                ("LAB AI", "The showcase prototype board blew apart. Its parts are scattered across the workshop."),
                (d.bot, d.botLine),
                ("LAB AI", d.aiLine),
                ("LAB AI", "Three build steps: schematic, PCB, solder. The showcase starts at 9 AM, and the SURGE meter won't wait."),
                ("LAB AI", $"Your edge this run: {ab.name}. {ab.hint}"),
                (d.bot, d.catchphrase),
            };
        }
    }
}
