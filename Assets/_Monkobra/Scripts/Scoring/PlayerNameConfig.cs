using System;
using UnityEngine;

/// <summary>
/// Word board for a new player's random name: 2 different words, joined
/// with no space. Each word stays within 8 letters, so any pair fits the
/// 16-character name rule.
/// </summary>
[CreateAssetMenu(
    fileName = "PlayerNameConfig",
    menuName = "Scriptable Objects/PlayerNameConfig"
)]
public class PlayerNameConfig: ScriptableObject {
    // Public Methods  #########################################################
    /// <returns>a random name, eg BananaSwinger</returns>
    public string PickName() {
        if (words == null || words.Length < 2) {
            throw new InvalidOperationException(
                "Name word board needs at least 2 words.");
        }
        int first = UnityEngine.Random.Range(0, words.Length);
        // draw from the Other Words, so a name never doubles one
        int second = UnityEngine.Random.Range(0, words.Length - 1);
        if (second >= first) {
            ++second;
        }
        return words[first] + words[second];
    }

    // Inspector Fields  #######################################################
    [SerializeField]
    [Tooltip("both halves of a name; unique, letters only, at most 8 each")]
    private string[] words = new string[0];
}
