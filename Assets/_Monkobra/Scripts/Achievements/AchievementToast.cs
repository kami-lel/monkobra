using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The pop the moment an achievement unlocks: a rounded plate slides down at
/// the top of the screen, in the menu buttons' look (<see cref="RoundedPlate"/>:
/// a brown outline, a gold rim, a dark green face, the warm shadow; cream
/// text), a gold trophy, "ACHIEVEMENT UNLOCKED" & its name; it holds a
/// moment & slides back up; more in a row wait their turn. On its own
/// overlay canvas, kept across scenes, so a pop is never cut by a load; on
/// real time, so a paused or frozen game still shows it.
/// </summary>
public class AchievementToast: MonoBehaviour {
    // Public Methods  #########################################################
    /// <summary>Queues the pop of an achievement.</summary>
    public static void Show(Achievements.Info info) {
        if (instance == null) {
            GameObject holder = new GameObject("AchievementToast");
            DontDestroyOnLoad(holder);
            instance = holder.AddComponent<AchievementToast>();
            instance.Build();
        }
        instance.queue.Enqueue(info);
    }

    // MonoBehaviour Lifecycle  ################################################
    private void Update() {
        if (ageS < 0f) {
            if (queue.Count == 0) {
                return;
            }
            Achievements.Info info = queue.Dequeue();
            nameLabel.text = info.name;
            ageS = 0f;
            plate.gameObject.SetActive(true);
        }
        ageS += Time.unscaledDeltaTime;
        float total = IN_S + HOLD_S + OUT_S;
        float shown;
        if (ageS < IN_S) {
            float t = ageS / IN_S;
            shown = 1f - (1f - t) * (1f - t) * (1f - t);
        } else if (ageS < IN_S + HOLD_S) {
            shown = 1f;
        } else {
            float t = Mathf.Clamp01((ageS - IN_S - HOLD_S) / OUT_S);
            shown = 1f - t * t;
        }
        plate.anchoredPosition = new Vector2(0f,
            Mathf.Lerp(PLATE_H + 20f, -TOP_GAP, shown));
        // the trophy pops once it lands
        float pop = ageS > IN_S && ageS < IN_S + 0.3f
            ? Mathf.Sin((ageS - IN_S) / 0.3f * Mathf.PI) : 0f;
        trophy.localScale = Vector3.one * (1f + 0.25f * pop);
        if (ageS >= total) {
            ageS = -1f;
            plate.gameObject.SetActive(false);
        }
    }

    // private members  ########################################################
    private const float PLATE_W = 640f;
    private const float PLATE_H = 112f;
    private const float TOP_GAP = 24f;
    private const float RIM = 4f;
    private const float IN_S = 0.35f;
    private const float HOLD_S = 2.6f;
    private const float OUT_S = 0.3f;

    private static AchievementToast instance;

    private readonly Queue<Achievements.Info> queue =
        new Queue<Achievements.Info>();
    private RectTransform plate;
    private RectTransform trophy;
    private TextMeshProUGUI nameLabel;
    private float ageS = -1f;

    private void Build() {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // over every screen & popup of the game
        canvas.sortingOrder = 500;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform holder = BossFightHudBuilder.CreateRect("Toast",
            transform);
        BossFightHudBuilder.Stretch(holder);
        RectTransform inside = RoundedPlate.Build(holder, "Plate",
            new Vector2(PLATE_W, PLATE_H), UIStyle.Panel, UIStyle.Gold, RIM);
        plate = (RectTransform)inside.parent;
        plate.anchorMin = plate.anchorMax = new Vector2(0.5f, 1f);
        plate.pivot = new Vector2(0.5f, 1f);

        trophy = BossFightHudBuilder.CreateRect("Trophy", inside);
        trophy.anchorMin = trophy.anchorMax = new Vector2(0f, 0.5f);
        trophy.anchoredPosition = new Vector2(PLATE_H * 0.5f, 0f);
        trophy.sizeDelta = Vector2.one * (PLATE_H - 26f);
        Image icon = BossFightHudBuilder.AddImage(trophy, Color.white);
        icon.sprite = HardcoreBuffIcons.Trophy(true);
        icon.preserveAspect = true;

        float textX = PLATE_H + 4f;
        TextMeshProUGUI title = BossFightHudBuilder.CreateLabel("Title",
            inside, "ACHIEVEMENT UNLOCKED", 22f, UIStyle.Gold);
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 4f;
        PlaceLeft(title, textX, 22f);
        nameLabel = BossFightHudBuilder.CreateLabel("Name", inside, "", 36f,
            UIStyle.Cream);
        nameLabel.fontStyle = FontStyles.Bold;
        nameLabel.enableAutoSizing = true;
        nameLabel.fontSizeMin = 24f;
        nameLabel.fontSizeMax = 36f;
        PlaceLeft(nameLabel, textX, -16f);
        plate.gameObject.SetActive(false);
    }

    private static void PlaceLeft(TextMeshProUGUI label, float x, float y) {
        label.alignment = TextAlignmentOptions.Left;
        RectTransform rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(PLATE_W - x - 24f, 44f);
    }
}
