using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One editable row of the session leaderboard prefab.</summary>
public class LeaderboardRowWidget: MonoBehaviour {
    // Public Methods  #########################################################
    public void ShowEntry(LeaderboardEntry entry, int rank) {
        if (rankLabel == null || nameLabel == null || scoreLabel == null
            || background == null) {
            return;
        }
        rankLabel.text = rank.ToString("D2");
        if (rank <= 0) {
            rankLabel.text = "--";
        }
        nameLabel.text = entry.Name;
        nameLabel.richText = false;
        scoreLabel.text = entry.Score.ToString("N0");
        Color textColor = entry.IsPlayer ? playerTextColor : normalTextColor;
        FontStyles style = entry.IsPlayer ? FontStyles.Bold : FontStyles.Normal;
        rankLabel.color = textColor;
        nameLabel.color = textColor;
        scoreLabel.color = textColor;
        rankLabel.fontStyle = style;
        nameLabel.fontStyle = style;
        scoreLabel.fontStyle = style;
        background.color = entry.IsPlayer ? playerBackground
            : rank % 2 == 0 ? alternateBackground : normalBackground;
    }

    // Inspector Fields  #######################################################
    [Header("References")]
    [SerializeField]
    [Tooltip("rank number text")]
    private TMP_Text rankLabel;
    [SerializeField]
    [Tooltip("player name text")]
    private TMP_Text nameLabel;
    [SerializeField]
    [Tooltip("score text")]
    private TMP_Text scoreLabel;
    [SerializeField]
    [Tooltip("row backdrop, tinted per row")]
    private Image background;

    [Header("Colors")]
    [SerializeField]
    [Tooltip("text tint of a rival's row")]
    private Color normalTextColor = new Color(0.88f, 0.92f, 0.9f, 1f);
    [SerializeField]
    [Tooltip("text tint of the player's own row")]
    private Color playerTextColor = new Color(1f, 0.81f, 0.35f, 1f);
    [SerializeField]
    [Tooltip("backdrop tint of an odd rank row")]
    private Color normalBackground = new Color(1f, 1f, 1f, 0.025f);
    [SerializeField]
    [Tooltip("backdrop tint of an even rank row")]
    private Color alternateBackground = new Color(1f, 1f, 1f, 0.055f);
    [SerializeField]
    [Tooltip("backdrop tint of the player's own row")]
    private Color playerBackground = new Color(1f, 0.72f, 0.2f, 0.18f);

    // MonoBehaviour Lifecycle  ################################################
    private void Awake() {
        // Inspector Assignment Guard  -----------------------------------------
        if (rankLabel == null || nameLabel == null || scoreLabel == null
            || background == null) {
            Debug.LogError(
                "LeaderboardRowWidget:\tmust assign all labels and background",
                this
            );
        }
    }
}
