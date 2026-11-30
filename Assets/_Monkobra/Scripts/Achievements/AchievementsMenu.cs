using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The menu's Achievements: a button at the top right of the mode menu, a
/// copy of its Normal Play button so it looks & feels the same, w/ a red dot
/// while one is unread, & the page it opens: a rounded plate w/ every
/// achievement as a full-width row in a list that scrolls (mouse wheel, drag,
/// the bar, or up & down), the hidden ones last; a gold rim & trophy once
/// unlocked, a dim one & ??? while a hidden one is locked. Opening the page
/// reads them all. The page is on its own overlay canvas over the menu, at
/// the menu's reference size; built at run time by
/// <see cref="LevelSelectScreen"/>.
/// </summary>
public class AchievementsMenu: MonoBehaviour {
    // Public Methods  #########################################################
    /// <summary>Puts the button on the menu.</summary>
    /// <param name="template">a menu button to copy the look of</param>
    public static AchievementsMenu Create(Button template) {
        GameObject holder = new GameObject("AchievementsMenu");
        AchievementsMenu menu = holder.AddComponent<AchievementsMenu>();
        menu.template = template;
        menu.Build();
        return menu;
    }

    /// <returns>if the page is up, so Esc closes it, not the menu</returns>
    public bool IsOpen => page != null && page.activeSelf;

    /// <summary>Closes the page.</summary>
    public void Close() {
        if (page == null) {
            return;
        }
        page.SetActive(false);
        Select(null);
    }

    // private members  ########################################################
    // the menu canvas's reference size, so the copied buttons match
    private static readonly Vector2 REFERENCE = new Vector2(1280f, 720f);
    private static readonly Vector2 PLATE = new Vector2(1000f, 680f);
    private const float VIEW_W = 920f;
    private const float VIEW_H = 420f;
    private const float BAR_W = 12f;
    private const float ROW_W = 880f;
    private const float ROW_H = 100f;
    private const float ROW_GAP = 14f;
    // room above the first row & below the last, for the rim & shadow
    private const float LIST_PAD = 6f;
    private const float ICON = 74f;
    // up & down scroll this fast; units/s
    private const float KEY_SCROLL_PER_S = 900f;

    private Button template;
    private RectTransform root;
    private Button button;
    private GameObject redDot;
    private GameObject page;
    private ScrollRect scroll;
    private Button back;

    private void Build() {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = REFERENCE;
        scaler.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();
        root = (RectTransform)transform;
        BuildButton();
    }

    // a copy of a menu button, its own label & click
    private Button CopyButton(Transform parent, string name, string text,
        Vector2 size, UnityEngine.Events.UnityAction onClick) {
        GameObject copy = Instantiate(template.gameObject, parent, false);
        copy.name = name;
        copy.SetActive(true);
        RectTransform rect = (RectTransform)copy.transform;
        rect.localScale = Vector3.one;
        rect.sizeDelta = size;
        Button made = copy.GetComponent<Button>();
        made.interactable = true;
        made.onClick = new Button.ButtonClickedEvent();
        made.onClick.AddListener(onClick);
        TMP_Text label = copy.GetComponentInChildren<TMP_Text>(true);
        if (label != null) {
            label.text = text;
        }
        return made;
    }

    // the button at the top right of the menu, w/ its red dot while unread
    private void BuildButton() {
        if (template == null) {
            return;
        }
        Canvas menuCanvas = template.GetComponentInParent<Canvas>();
        Transform parent = menuCanvas != null
            ? menuCanvas.rootCanvas.transform : template.transform.parent;
        button = CopyButton(parent, "AchievementsButton", "Achievements",
            new Vector2(300f, 84f), Open);
        RectTransform rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-24f, -20f);

        // the unread dot, on the face's top right corner
        RectTransform dot = BossFightHudBuilder.CreateRect("RedDot", rect);
        dot.anchorMin = dot.anchorMax = new Vector2(1f, 1f);
        dot.anchoredPosition = new Vector2(-18f, -8f);
        dot.sizeDelta = Vector2.one * 30f;
        Image rim = BossFightHudBuilder.AddImage(dot, UIStyle.Brown);
        rim.sprite = HardcoreBuffIcons.Dot();
        RectTransform fill = BossFightHudBuilder.CreateRect("Fill", dot);
        BossFightHudBuilder.Stretch(fill);
        fill.offsetMin = Vector2.one * 4f;
        fill.offsetMax = -Vector2.one * 4f;
        Image red = BossFightHudBuilder.AddImage(fill,
            new Color(0.9f, 0.16f, 0.14f));
        red.sprite = HardcoreBuffIcons.Dot();
        redDot = dot.gameObject;
        redDot.SetActive(Achievements.HasUnread);
    }

    // the page, built on first use; opening it reads every achievement
    private void Open() {
        if (page == null) {
            BuildPage();
        }
        page.SetActive(true);
        scroll.verticalNormalizedPosition = 1f;
        Achievements.MarkRead();
        if (redDot != null) {
            redDot.SetActive(false);
        }
        Select(back != null ? back.gameObject : null);
    }

    private void BuildPage() {
        RectTransform panel = BossFightHudBuilder.CreateRect("Page", root);
        BossFightHudBuilder.Stretch(panel);
        Image dim = BossFightHudBuilder.AddImage(panel,
            BossFightHudBuilder.Tint(UIStyle.Background, 0.8f));
        dim.raycastTarget = true;
        page = panel.gameObject;

        RectTransform face = RoundedPlate.Build(panel, "Plate", PLATE,
            UIStyle.Panel, UIStyle.Gold, 4f);
        TMP_FontAsset bold = TitleFont();

        TextMeshProUGUI title = BossFightHudBuilder.CreateLabel("Title",
            face, "ACHIEVEMENTS", 46f, UIStyle.Gold);
        BossFightHudBuilder.UseFont(title, bold);
        title.outlineColor = UIStyle.Brown;
        title.outlineWidth = 0.2f;
        BossFightHudBuilder.PlaceLabel(title, new Vector2(0f, 282f),
            new Vector2(800f, 60f));
        TextMeshProUGUI count = BossFightHudBuilder.CreateLabel("Count",
            face, Achievements.UnlockedCount + " / "
                + Achievements.All.Length, 24f, UIStyle.Cream);
        BossFightHudBuilder.PlaceLabel(count, new Vector2(0f, 240f),
            new Vector2(400f, 34f));

        RectTransform content = BuildScroll(face);
        List<Achievements.Info> order = Ordered();
        content.sizeDelta = new Vector2(0f,
            order.Count * (ROW_H + ROW_GAP) - ROW_GAP + LIST_PAD * 2f);
        for (int i = 0; i < order.Count; i++) {
            BuildRow(content, order[i], bold,
                -LIST_PAD - i * (ROW_H + ROW_GAP));
        }

        if (template != null) {
            back = CopyButton(face, "Back", "Back", new Vector2(260f, 84f),
                Close);
            RectTransform rect = (RectTransform)back.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(0f, -284f);
            // the keys stay on the page
            back.navigation = new Navigation { mode = Navigation.Mode.None };
        }
    }

    // the shown ones in their order, then the hidden ones
    private static List<Achievements.Info> Ordered() {
        List<Achievements.Info> order = new List<Achievements.Info>();
        foreach (Achievements.Info info in Achievements.All) {
            if (!info.isHidden) {
                order.Add(info);
            }
        }
        foreach (Achievements.Info info in Achievements.All) {
            if (info.isHidden) {
                order.Add(info);
            }
        }
        return order;
    }

    // the scroll view w/ its bar at the right; returns the list's content
    private RectTransform BuildScroll(RectTransform face) {
        RectTransform view = BossFightHudBuilder.CreateRect("Scroll", face);
        view.sizeDelta = new Vector2(VIEW_W, VIEW_H);
        view.anchoredPosition = new Vector2(0f, 0f);
        // catches the wheel b/t the rows
        Image catcher = BossFightHudBuilder.AddImage(view, Color.clear);
        catcher.raycastTarget = true;

        RectTransform viewport = BossFightHudBuilder.CreateRect("Viewport",
            view);
        BossFightHudBuilder.Stretch(viewport);
        viewport.offsetMax = new Vector2(-BAR_W - 12f, 0f);
        viewport.gameObject.AddComponent<RectMask2D>();
        RectTransform content = BossFightHudBuilder.CreateRect("Content",
            viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;

        RectTransform bar = BossFightHudBuilder.CreateRect("Bar", view);
        bar.anchorMin = new Vector2(1f, 0f);
        bar.anchorMax = new Vector2(1f, 1f);
        bar.pivot = new Vector2(1f, 0.5f);
        bar.sizeDelta = new Vector2(BAR_W, 0f);
        bar.anchoredPosition = Vector2.zero;
        Image track = BossFightHudBuilder.AddImage(bar, UIStyle.Divider);
        RoundedPlate.Round(track, 16f);
        track.raycastTarget = true;
        RectTransform area = BossFightHudBuilder.CreateRect("Area", bar);
        BossFightHudBuilder.Stretch(area);
        RectTransform handle = BossFightHudBuilder.CreateRect("Handle", area);
        BossFightHudBuilder.Stretch(handle);
        Image knob = BossFightHudBuilder.AddImage(handle, UIStyle.Gold);
        RoundedPlate.Round(knob, 16f);
        knob.raycastTarget = true;
        Scrollbar scrollbar = bar.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = handle;
        scrollbar.targetGraphic = knob;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };
        ColorBlock colors = scrollbar.colors;
        colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f);
        scrollbar.colors = colors;

        scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 45f;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility =
            ScrollRect.ScrollbarVisibility.Permanent;
        return content;
    }

    // one row: a rounded plate, the trophy, the name & the line; a gold rim
    // once unlocked, dim while locked, ??? while a hidden one is locked
    private static void BuildRow(RectTransform content,
        Achievements.Info info, TMP_FontAsset bold, float top) {
        bool isUnlocked = Achievements.IsUnlocked(info.id);
        bool isSecret = info.isHidden && !isUnlocked;
        RectTransform holder = BossFightHudBuilder.CreateRect(
            info.id.ToString(), content);
        holder.anchorMin = holder.anchorMax = new Vector2(0.5f, 1f);
        holder.pivot = new Vector2(0.5f, 1f);
        holder.anchoredPosition = new Vector2(-3f, top);
        holder.sizeDelta = new Vector2(ROW_W, ROW_H);
        RectTransform face = RoundedPlate.Build(holder, "Plate",
            new Vector2(ROW_W, ROW_H),
            isUnlocked ? UIStyle.Panel : UIStyle.Background,
            isUnlocked ? UIStyle.Gold : UIStyle.Divider, 3f);
        BossFightHudBuilder.Stretch((RectTransform)face.parent);

        RectTransform icon = BossFightHudBuilder.CreateRect("Trophy", face);
        icon.anchorMin = icon.anchorMax = new Vector2(0f, 0.5f);
        icon.anchoredPosition = new Vector2(54f, 0f);
        icon.sizeDelta = Vector2.one * ICON;
        Image trophy = BossFightHudBuilder.AddImage(icon, Color.white);
        trophy.sprite = HardcoreBuffIcons.Trophy(isUnlocked);
        trophy.preserveAspect = true;

        float textX = 108f;
        Color nameColor = isUnlocked ? UIStyle.Gold : UIStyle.LockedFill;
        Color lineColor = isUnlocked ? UIStyle.Cream : UIStyle.LockedFill;
        TextMeshProUGUI name = BossFightHudBuilder.CreateLabel("Name", face,
            isSecret ? "???" : info.name, 32f, nameColor);
        BossFightHudBuilder.UseFont(name, bold);
        PlaceLeft(name, textX, 16f, 50f);
        TextMeshProUGUI line = BossFightHudBuilder.CreateLabel("Line", face,
            isSecret ? "Hidden achievement" : info.line, 22f, lineColor);
        PlaceLeft(line, textX, -22f, 40f);
        if (isUnlocked) {
            TextMeshProUGUI done = BossFightHudBuilder.CreateLabel("Done",
                face, "UNLOCKED", 18f, UIStyle.Green);
            BossFightHudBuilder.UseFont(done, bold);
            done.alignment = TextAlignmentOptions.Right;
            RectTransform rect = done.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-18f, -10f);
            rect.sizeDelta = new Vector2(160f, 26f);
        }
    }

    private static void PlaceLeft(TextMeshProUGUI label, float x, float y,
        float height) {
        // never cut: the menu font's tall lines would hide it all
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.overflowMode = TextOverflowModes.Overflow;
        RectTransform rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(ROW_W - x - 200f, height);
    }

    // the menu buttons' bold font, for the title & the names
    private TMP_FontAsset TitleFont() {
        if (template == null) {
            return null;
        }
        TMP_Text label = template.GetComponentInChildren<TMP_Text>(true);
        return label != null ? label.font : null;
    }

    private static void Select(GameObject selected) {
        EventSystem events = EventSystem.current;
        if (events != null) {
            events.SetSelectedGameObject(selected);
        }
    }

    // while the page is up: the keys stay on Back, & up or down scrolls
    private void Update() {
        if (!IsOpen) {
            return;
        }
        EventSystem events = EventSystem.current;
        if (events != null && back != null
            && events.currentSelectedGameObject != back.gameObject) {
            events.SetSelectedGameObject(back.gameObject);
        }
        float direction = 0f;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null) {
            if (keyboard.upArrowKey.isPressed || keyboard.wKey.isPressed) {
                direction += 1f;
            }
            if (keyboard.downArrowKey.isPressed || keyboard.sKey.isPressed) {
                direction -= 1f;
            }
        }
        Gamepad gamepad = Gamepad.current;
        if (gamepad != null) {
            direction += gamepad.leftStick.ReadValue().y
                + gamepad.dpad.ReadValue().y;
        }
        float range = scroll.content.rect.height
            - scroll.viewport.rect.height;
        if (Mathf.Abs(direction) < 0.2f || range <= 0f) {
            return;
        }
        scroll.velocity = Vector2.zero;
        scroll.verticalNormalizedPosition = Mathf.Clamp01(
            scroll.verticalNormalizedPosition
                + Mathf.Clamp(direction, -1f, 1f) * KEY_SCROLL_PER_S
                    * Time.unscaledDeltaTime / range);
    }
}
