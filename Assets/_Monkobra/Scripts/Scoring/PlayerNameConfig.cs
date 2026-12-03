using System;
using UnityEngine;

/// <summary>
/// Word lists for a new player's random name: 1 first word and 1 second
/// word, joined with no space. Each word stays within 8 letters, so any
/// pair fits the 16-character name rule.
/// </summary>
[CreateAssetMenu(
    fileName = "PlayerNameConfig",
    menuName = "Scriptable Objects/PlayerNameConfig"
)]
public class PlayerNameConfig: ScriptableObject {
    // Public Methods  #########################################################
    /// <returns>a random name, eg BananaSwinger</returns>
    public string PickName() {
        return PickWord(firstWords) + PickWord(secondWords);
    }

    // Inspector Fields  #######################################################
    [SerializeField]
    [Tooltip("first half of a name; letters only, at most 8 each")]
    private string[] firstWords = new string[0];
    [SerializeField]
    [Tooltip("second half of a name; letters only, at most 8 each")]
    private string[] secondWords = new string[0];

    // private methods  ########################################################
    private static string PickWord(string[] words) {
        if (words == null || words.Length == 0) {
            throw new InvalidOperationException("Name word list is empty.");
        }
        return words[UnityEngine.Random.Range(0, words.Length)];
    }
}
