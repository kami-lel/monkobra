using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor menu items that forget saved progress for a test, in or out of
/// Play mode: everything (the Hardcore unlock, the main line, the Hardcore
/// guide seen, Hardcore played & the achievements), or only the achievements.
/// </summary>
public static class ProgressResetMenu {
    [MenuItem("Monkobra/Reset Progress & Achievements", false, 202)]
    private static void ResetAll() {
        ProgressStore.ResetProgress();
        Debug.Log("ProgressResetMenu:\tprogress, Hardcore guide & achievements "
            + "reset");
    }

    [MenuItem("Monkobra/Reset Achievements Only", false, 203)]
    private static void ResetAchievements() {
        Achievements.ResetAll();
        Debug.Log("ProgressResetMenu:\tachievements reset");
    }
}
