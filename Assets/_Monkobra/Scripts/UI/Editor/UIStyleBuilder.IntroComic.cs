using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The intro comic's UI look, for <c>Monkobra/Build/Intro Comic</c>
/// (<see cref="IntroComicBuilder"/>): its caption on the plate, made opaque so
/// the words read the same on the sunny panels and in the dark jungle, and a
/// small Skip <c>MenuButton</c>.
/// </summary>
public static partial class UIStyleBuilder {
    // Public Members  #########################################################
    // the olive the see-through Panel plate shows over the comic's dry ground,
    // opaque so every panel's caption matches
    internal static readonly Color IntroCaptionPlate =
        new Color32(0x35, 0x3D, 0x23, 0xFF);

    // the caption plate on an Image, the words a child inset from its sides
    internal static TMP_Text StyleIntroCaption(Image plate, float insetX) {
        MakePlate(plate, 1f);
        plate.color = IntroCaptionPlate;

        RectTransform wordsRect = FindOrCreate("Text", plate.transform);
        wordsRect.anchorMin = Vector2.zero;
        wordsRect.anchorMax = Vector2.one;
        wordsRect.offsetMin = new Vector2(insetX, 0f);
        wordsRect.offsetMax = new Vector2(-insetX, 0f);
        TMP_Text words = GetOrAdd<TextMeshProUGUI>(wordsRect.gameObject);
        StyleText(words, SemiBold, BODY_SIZE, UIStyle.Cream);
        words.alignment = TextAlignmentOptions.Center;
        words.textWrappingMode = TextWrappingModes.Normal;
        words.lineSpacing = INTRO_CAPTION_LINE_SPACING;
        words.raycastTarget = false;
        return words;
    }

    // a small MenuButton with a label; a hover never selects it, so Space,
    // which turns the comic's page, can never press it
    internal static Button MakeIntroSkipButton(
        Transform parent, Vector2 size, string label
    ) {
        GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(
            Load<GameObject>(MENU_BUTTON_PREFAB), parent
        );
        go.name = "Skip";
        Button button = go.GetComponent<Button>();
        StyleMenuButton(button);
        ((RectTransform)go.transform).sizeDelta = size;

        TMP_Text words = go.GetComponentInChildren<TMP_Text>(true);
        if (words != null) {
            StyleText(words, ExtraBold, INTRO_SKIP_SIZE, UIStyle.Brown);
            words.text = label;
        }
        MenuButtonHover hover = go.GetComponent<MenuButtonHover>();
        if (hover != null) {
            hover.enabled = false;
        }
        return button;
    }

    // the hold ring on the left of the Skip button: a dim track w/ a gold
    // fill child; their ring sprite & radial fill are set by the screen at
    // runtime
    internal static Image MakeIntroSkipRing(Button skip, float size) {
        RectTransform track = FindOrCreate("SkipRing", skip.transform);
        track.anchorMin = track.anchorMax = new Vector2(0f, 0.5f);
        track.pivot = new Vector2(1f, 0.5f);
        track.sizeDelta = new Vector2(size, size);
        track.anchoredPosition = new Vector2(-INTRO_SKIP_RING_GAP, 0f);
        Image trackImage = GetOrAdd<Image>(track.gameObject);
        Color dim = UIStyle.Cream;
        dim.a = 0.35f;
        trackImage.color = dim;
        trackImage.raycastTarget = false;

        RectTransform fill = FindOrCreate("Fill", track);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.offsetMin = fill.offsetMax = Vector2.zero;
        Image fillImage = GetOrAdd<Image>(fill.gameObject);
        fillImage.color = UIStyle.Gold;
        fillImage.raycastTarget = false;
        track.gameObject.SetActive(false);
        return fillImage;
    }

    // The plate: a rounded Panel fill, see-through, and a gold rim drawn by
    // its own child. Not an Outline effect: that repeats the whole fill
    // under it in gold, which shows through a see-through plate.
    private static void MakePlate(Image plate, float alpha) {
        foreach (Shadow effect in plate.GetComponents<Shadow>()) {
            Object.DestroyImmediate(effect); // Outline is a Shadow too
        }
        plate.sprite = Load<Sprite>(SPRITES + "Plate_Fill.png");
        plate.type = Image.Type.Sliced;
        plate.pixelsPerUnitMultiplier = 1f;
        Color fill = UIStyle.Panel;
        fill.a = alpha;
        plate.color = fill;
        plate.raycastTarget = false;

        RectTransform rimRect = FindOrCreate("Rim", plate.transform);
        rimRect.SetAsFirstSibling();
        rimRect.anchorMin = Vector2.zero;
        rimRect.anchorMax = Vector2.one;
        rimRect.offsetMin = rimRect.offsetMax = Vector2.zero;
        Image rim = GetOrAdd<Image>(rimRect.gameObject);
        rim.sprite = Load<Sprite>(SPRITES + "Plate_Rim.png");
        rim.type = Image.Type.Sliced;
        rim.pixelsPerUnitMultiplier = 1f;
        rim.color = UIStyle.Gold;
        rim.raycastTarget = false;
    }

    // constants  ##############################################################
    // as the leaderboard's small SAVE button
    private const float INTRO_SKIP_SIZE = 22f;
    // between the hold ring & the Skip button; canvas units
    private const float INTRO_SKIP_RING_GAP = 10f;
    // Baloo 2's tall 1.6 line, tightened to the previews' 38 units at size 30
    private const float INTRO_CAPTION_LINE_SPACING = -30f;
}
