using System;
using System.IO;
using Playledger;
using UnityEngine;

/// <summary>
/// The file half of analytics: where the session file lives and how it is
/// written. Holds no analytics data; playledger writes what
/// <see cref="MonkobraReport"/> makes of it. A web player keeps no file, so
/// nothing is ever opened or written there.
/// </summary>
public class AnalyticsSessionFile {
    // Public Members  #########################################################
    /// <summary>
    /// folder every session file lands in
    /// </summary>
    public static string FolderPath {
        get {
            return Path.Combine(Application.persistentDataPath, FOLDER_NAME);
        }
    }

    /// <summary>
    /// full path of the session file, empty until one opens
    /// </summary>
    public string FilePath {
        get; private set;
    } = string.Empty;

    /// <summary>
    /// if a session file is open
    /// </summary>
    public bool IsOpen {
        get {
            return !string.IsNullOrEmpty(FilePath);
        }
    }

    // Public Methods  #########################################################
    /// <summary>
    /// whether the folder exists and <see cref="FilePath"/> now names the file
    /// of the session that started at <paramref name="start"/>; nothing is
    /// written yet. Never in a web player
    /// </summary>
    public bool Open(DateTime start) {
        // never open, so Save writes nothing either
        if (Application.platform == RuntimePlatform.WebGLPlayer) {
            return false;
        }

        try {
            Directory.CreateDirectory(FolderPath);
        } catch (Exception e) {
            FilePath = string.Empty;
            Debug.LogWarning("Analytics:\tfail to open session file: " + e);
            return false;
        }

        FilePath = Path.Combine(
            FolderPath,
            PlayledgerFile.GetFileName(start)
        );
        return true;
    }

    /// <summary>
    /// forgets the file, after a failed first save
    /// </summary>
    public void Close() {
        FilePath = string.Empty;
    }

    /// <summary>
    /// whether the whole <paramref name="session"/> was written to the open
    /// file
    /// </summary>
    public bool Save(SessionData session) {
        if (!IsOpen) {
            return false;
        }

        return PlayledgerFile.Save(
            FilePath,
            MonkobraReport.BuildSpec(),
            MonkobraReport.BuildSession(session, DateTime.Now)
        );
    }

    // constants  ##############################################################
    private const string FOLDER_NAME = "Analytics";
}
