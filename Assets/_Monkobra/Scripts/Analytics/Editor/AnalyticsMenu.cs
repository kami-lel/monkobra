using System.IO;
using UnityEditor;

/// <summary>Editor menu items of analytics.</summary>
public static class AnalyticsMenu {
    // Public Methods  #########################################################
    /// <summary>opens the folder the session files land in, made when missing
    /// </summary>
    [MenuItem("Monkobra/Analytics/Open Session Folder", false, 202)]
    public static void OpenSessionFolder() {
        Directory.CreateDirectory(AnalyticsSessionFile.FolderPath);
        EditorUtility.OpenWithDefaultApp(AnalyticsSessionFile.FolderPath);
    }
}
