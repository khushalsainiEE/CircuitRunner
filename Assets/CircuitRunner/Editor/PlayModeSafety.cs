using UnityEditor;
using UnityEngine;

namespace CircuitRunner.EditorTools
{
    // Unity's default is to recompile scripts *while the game is playing* and keep going. That leaves the
    // running game half-reloaded (no sound, no controls, errors every frame). This switches
    // Preferences > General > Script Changes While Playing to "Stop Playing and Recompile".
    [InitializeOnLoad]
    static class PlayModeSafety
    {
        const string Key = "ScriptCompilationDuringPlay"; // 0 = recompile and continue, 1 = after playing, 2 = stop playing
        static PlayModeSafety()
        {
            if (EditorPrefs.GetInt(Key, 0) == 2) return;
            EditorPrefs.SetInt(Key, 2);
            Debug.Log("Circuit Runner: set 'Script Changes While Playing' to 'Stop Playing and Recompile' " +
                      "(Edit > Preferences > General) so code changes never run on a half-reloaded game.");
        }
    }
}
