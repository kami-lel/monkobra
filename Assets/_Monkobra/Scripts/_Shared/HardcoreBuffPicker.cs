using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// The hardcore run's boon choice & what it leaves on screen, built at run
/// time on the game's UI canvas:
/// <list type="bullet">
/// <item>after a boss win, time stops on 2 cards side by side, each a big
/// icon in its kind's frame & a few words; A / D (or the arrows) move the
/// pick, Space (or Enter) takes it, a tap or click takes a card at once</item>
/// <item>a column at the left edge: the run's hearts, then each boon owned
/// (a count when stacked) & each waiting for the next fight (faded)</item>
/// <item>in a fight, the temporary armors left, under the column</item>
/// <item>the monkey blinks while it is invincible after a hit</item>
/// </list>
/// Made on the first offer & kept for the scene.
/// </summary>
public class HardcoreBuffPicker: MonoBehaviour {
    // Public Methods  #########################################################
    /// <summary>Stops time on a choice of 2 boons.</summary>
    public static void Show(HardcoreBuff[] options) {
        if (options == null || options.Length < 2) {
            return;
        }
        if (instance == null) {
            instance = new GameObject("HardcoreBuffPicker")
                .AddComponent<HardcoreBuffPicker>();
        }
        instance.Open(options);
    }

    /// <returns>if the boon choice is up</returns>
    public static bool IsChoosing => instance != null && instance.isChoosing;

    // MonoBehaviour Lifecycle  ################################################
    private void Update() {
        UpdateBlink();
        // in a fight its own heart row counts the hearts
        if (barHearts != null) {
            barHearts.SetActive(!MonkeyHearts.IsActive);
        }
        UpdateTempArmor();
        if (!isChoosing) {
            return;
        }
        // time stays stopped till a pick, even after a pause & resume
        bool isPaused = RunController.I != null && RunController.I.IsPaused;
        if (!isPaused) {
            Time.timeScale = 0f;
        }
        ageS += Time.unscaledDeltaTime;
        UpdateCards();
        if (isPaused || ageS < READY_S) {
            return;
        }
        ReadKeys();
    }

    private void OnDestroy() {
        if (instance == this) {
            instance = null;
        }
        SetMonkeyShown(true);
    }

    // private members  ########################################################
    // the cards wait this long b4 a key counts, so a Space mashed to close
    // the win popup never picks one; real s
    private const float READY_S = 0.5f;
    private const float CARD_W = 300f;
    private const float CARD_H = 400f;
    private const float CARD_GAP = 70f;
    private const float FRAME = 10f;
    private const float ICON_SIZE = 200f;
    private const float PICKED_SCALE = 1.08f;
    private const float BAR_ICON = 56f;
    private const float BLINK_HZ = 10f;
    // share of each blink the invincible monkey shows
    private const float BLINK_SHOWN_SHARE = 0.5f;

    private static HardcoreBuffPicker instance;

    private RectTransform root;
    private GameObject choicePanel;
    private readonly RectTransform[] cards = new RectTransform[2];
    private readonly Image[] cardRings = new Image[2];
    private readonly Image[] cardFrames = new Image[2];
    private readonly Image[] cardIcons = new Image[2];
    private readonly TextMeshProUGUI[] cardLines = new TextMeshProUGUI[2];
    private RectTransform heartRow;
    private RectTransform bar;
    private GameObject barHearts;
    private RectTransform tempArmor;
    private TextMeshProUGUI tempArmorCount;
    private HardcoreBuff[] options;
    private bool isChoosing;
    private int picked;
    private float ageS;
    private bool wasMoveHeld = true;
    private readonly List<Renderer> blinking = new List<Renderer>();

    // Choice  -----------------------------------------------------------------
    private void Open(HardcoreBuff[] next) {
        if (!Build()) {
            HardcoreBuffs.Take(next[0]);
            return;
        }
        options = next;
        for (int i = 0; i < 2; i++) {
            HardcoreBuff buff = options[i];
            cardIcons[i].sprite = HardcoreBuffIcons.For(buff);
            cardFrames[i].color = HardcoreBuffIcons.FrameOf(
                HardcoreBuffs.KindOf(buff));
            cardLines[i].text = HardcoreBuffs.LineOf(buff);
        }
        SyncHeartRow(heartRow, 44f);
        picked = 0;
        ageS = 0f;
        wasMoveHeld = true;
        isChoosing = true;
        choicePanel.SetActive(true);
        Time.timeScale = 0f;
    }

    private void Pick(int index) {
        if (!isChoosing || ageS < READY_S) {
            return;
        }
        isChoosing = false;
        choicePanel.SetActive(false);
        HardcoreBuffs.Take(options[index]);
        Time.timeScale = 1f;
        SyncBar();
        EventSystem events = EventSystem.current;
        if (events != null) {
            events.SetSelectedGameObject(null);
        }
    }

    // the UI map the event system reads: Navigate moves, Submit takes
    private void ReadKeys() {
        InputSystemUIInputModule module = EventSystem.current != null
            ? EventSystem.current.currentInputModule as InputSystemUIInputModule
            : null;
        if (module == null) {
            return;
        }
        InputAction move = module.move != null ? module.move.action : null;
        InputAction submit = module.submit != null ? module.submit.action
            : null;
        if (move != null) {
            float x = move.ReadValue<Vector2>().x;
            bool isHeld = Mathf.Abs(x) > 0.5f;
            if (isHeld && !wasMoveHeld) {
                picked = x < 0f ? 0 : 1;
            }
            wasMoveHeld = isHeld;
        }
        if (submit != null && submit.WasPressedThisFrame()) {
            Pick(picked);
        }
    }

    // the picked card grows & wears a gold ring
    private void UpdateCards() {
        for (int i = 0; i < 2; i++) {
            bool isPicked = i == picked;
            float target = isPicked ? PICKED_SCALE : 1f;
            float scale = Mathf.MoveTowards(cards[i].localScale.x, target,
                Time.unscaledDeltaTime * 1.5f);
            cards[i].localScale = Vector3.one * scale;
            cardRings[i].enabled = isPicked;
        }
    }

    // Building  ---------------------------------------------------------------
    private bool Build() {
        if (root != null) {
            return true;
        }
        Canvas canvas = BossFightHudBuilder.FindRootCanvas();
        if (canvas == null) {
            Debug.LogWarning("HardcoreBuffPicker:\tno UI canvas found", this);
            return false;
        }
        root = BossFightHudBuilder.CreateRect("HardcoreBuffs",
            canvas.transform);
        BossFightHudBuilder.Stretch(root);
        // over the boss HUD, under the pause & lose screens
        Transform screens =
            BossFightHudBuilder.FindChildNamed(canvas.transform, "Screen");
        if (screens != null) {
            root.SetSiblingIndex(screens.GetSiblingIndex());
        }
        BuildBar();
        BuildChoice();
        return true;
    }

    private void BuildChoice() {
        RectTransform panel = BossFightHudBuilder.CreateRect("Choice", root);
        BossFightHudBuilder.Stretch(panel);
        Image dim = BossFightHudBuilder.AddImage(panel,
            BossFightHudBuilder.Tint(UIStyle.Background, 0.8f));
        dim.raycastTarget = true;
        choicePanel = panel.gameObject;

        TextMeshProUGUI title = BossFightHudBuilder.CreateLabel("Title",
            panel, "PICK ONE", 56f, UIStyle.Gold);
        title.fontStyle = FontStyles.Bold;
        BossFightHudBuilder.PlaceLabel(title,
            new Vector2(0f, CARD_H * 0.5f + 120f), new Vector2(800f, 70f));

        // the hearts the run carries, to weigh a heal against the rest
        heartRow = BossFightHudBuilder.CreateRect("Hearts", panel);
        heartRow.anchoredPosition = new Vector2(0f, CARD_H * 0.5f + 55f);

        for (int i = 0; i < 2; i++) {
            BuildCard(panel, i);
        }
        choicePanel.SetActive(false);
    }

    private void BuildCard(RectTransform panel, int index) {
        RectTransform card = BossFightHudBuilder.CreateRect("Card" + index,
            panel);
        card.sizeDelta = new Vector2(CARD_W, CARD_H);
        card.anchoredPosition = new Vector2(
            (index == 0 ? -1f : 1f) * (CARD_W + CARD_GAP) * 0.5f, -20f);
        cards[index] = card;

        // the gold ring of the picked card, round the frame
        RectTransform ring = BossFightHudBuilder.CreateRect("Ring", card);
        BossFightHudBuilder.Stretch(ring);
        ring.offsetMin = -Vector2.one * 8f;
        ring.offsetMax = Vector2.one * 8f;
        cardRings[index] = BossFightHudBuilder.AddImage(ring, UIStyle.Gold);

        // the kind's color as a frame, the panel inside
        RectTransform frame = BossFightHudBuilder.CreateRect("Frame", card);
        BossFightHudBuilder.Stretch(frame);
        cardFrames[index] = BossFightHudBuilder.AddImage(frame, Color.white);
        cardFrames[index].raycastTarget = true;
        Button button = frame.gameObject.AddComponent<Button>();
        button.targetGraphic = cardFrames[index];
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(() => {
            picked = index;
            Pick(index);
        });

        RectTransform inside = BossFightHudBuilder.CreateRect("Inside", frame);
        BossFightHudBuilder.Stretch(inside);
        inside.offsetMin = Vector2.one * FRAME;
        inside.offsetMax = -Vector2.one * FRAME;
        BossFightHudBuilder.AddImage(inside, UIStyle.Panel);

        RectTransform icon = BossFightHudBuilder.CreateRect("Icon", inside);
        icon.sizeDelta = new Vector2(ICON_SIZE, ICON_SIZE);
        icon.anchoredPosition = new Vector2(0f, 55f);
        cardIcons[index] = BossFightHudBuilder.AddImage(icon, Color.white);
        cardIcons[index].preserveAspect = true;

        TextMeshProUGUI line = BossFightHudBuilder.CreateLabel("Line", inside,
            "", 30f, UIStyle.Cream);
        line.fontStyle = FontStyles.Bold;
        line.textWrappingMode = TextWrappingModes.Normal;
        line.enableAutoSizing = true;
        line.fontSizeMin = 20f;
        line.fontSizeMax = 30f;
        BossFightHudBuilder.PlaceLabel(line, new Vector2(0f, -120f),
            new Vector2(CARD_W - 40f, 100f));
        cardLines[index] = line;
    }

    // a heart per max heart, the lost ones dark
    private static void SyncHeartRow(RectTransform row, float size) {
        for (int i = row.childCount - 1; i >= 0; i--) {
            Destroy(row.GetChild(i).gameObject);
        }
        int max = HardcoreBuffs.MaxHearts;
        int hearts = HardcoreBuffs.Hearts;
        Sprite heart = HardcoreBuffIcons.Heart();
        float step = size * 1.1f;
        for (int i = 0; i < max; i++) {
            RectTransform one = BossFightHudBuilder.CreateRect("Heart" + i,
                row);
            one.sizeDelta = new Vector2(size, size);
            one.anchoredPosition = new Vector2(
                (i - (max - 1) * 0.5f) * step, 0f);
            Image image = BossFightHudBuilder.AddImage(one,
                i < hearts ? Color.white : new Color(0.3f, 0.3f, 0.35f, 0.6f));
            image.sprite = heart;
            image.preserveAspect = true;
        }
    }

    // Bar  --------------------------------------------------------------------
    private void BuildBar() {
        bar = BossFightHudBuilder.CreateRect("Owned", root);
        bar.anchorMin = bar.anchorMax = new Vector2(0f, 0.5f);
        bar.pivot = new Vector2(0f, 0.5f);
        bar.anchoredPosition = new Vector2(16f, 0f);
        SyncBar();

        // the temporary armors left in a fight, in the hearts' spot, which
        // a fight hides
        tempArmor = BossFightHudBuilder.CreateRect("TempArmor", root);
        tempArmor.pivot = new Vector2(0f, 1f);
        tempArmor.sizeDelta = new Vector2(BAR_ICON, BAR_ICON);
        Image image = BossFightHudBuilder.AddImage(tempArmor, Color.white);
        image.sprite = HardcoreBuffIcons.For(HardcoreBuff.TempArmor);
        image.preserveAspect = true;
        tempArmorCount = AddCount(tempArmor, "");
        tempArmor.gameObject.SetActive(false);
    }

    private void UpdateTempArmor() {
        if (tempArmor == null) {
            return;
        }
        int left = HardcoreBuffs.TempArmorLeft;
        bool isShown = left > 0 && MonkeyHearts.IsActive;
        if (tempArmor.gameObject.activeSelf != isShown) {
            tempArmor.gameObject.SetActive(isShown);
        }
        if (isShown) {
            tempArmorCount.text = "x" + left;
            if (barHearts != null) {
                tempArmor.position = barHearts.transform.position;
            }
        }
    }

    // the left column: the run's hearts, then the boons, top down
    private void SyncBar() {
        if (bar == null) {
            return;
        }
        for (int i = bar.childCount - 1; i >= 0; i--) {
            Destroy(bar.GetChild(i).gameObject);
        }
        float y = 0f;
        RectTransform hearts = BossFightHudBuilder.CreateRect("Hearts", bar);
        hearts.anchorMin = hearts.anchorMax = new Vector2(0f, 1f);
        Image heart = BossFightHudBuilder.AddImage(hearts, Color.white);
        heart.sprite = HardcoreBuffIcons.Heart();
        heart.preserveAspect = true;
        PlaceInBar(hearts, ref y);
        AddCount(hearts, HardcoreBuffs.Hearts + "/" + HardcoreBuffs.MaxHearts);
        barHearts = hearts.gameObject;

        foreach (HardcoreBuff buff in HardcoreBuffs.Owned) {
            RectTransform one = AddBarIcon(buff, 1f, ref y);
            int count = HardcoreBuffs.Stacks(buff);
            if (count > 1) {
                AddCount(one, "x" + count);
            }
        }
        foreach (HardcoreBuff buff in System.Enum.GetValues(
            typeof(HardcoreBuff))) {
            if (HardcoreBuffs.IsPending(buff)) {
                AddBarIcon(buff, 0.55f, ref y);
            }
        }
        bar.sizeDelta = new Vector2(BAR_ICON, -y);
    }

    private RectTransform AddBarIcon(HardcoreBuff buff, float alpha,
        ref float y) {
        RectTransform one = BossFightHudBuilder.CreateRect(buff.ToString(),
            bar);
        one.anchorMin = one.anchorMax = new Vector2(0f, 1f);
        Image image = BossFightHudBuilder.AddImage(one,
            new Color(1f, 1f, 1f, alpha));
        image.sprite = HardcoreBuffIcons.For(buff);
        image.preserveAspect = true;
        PlaceInBar(one, ref y);
        return one;
    }

    private static void PlaceInBar(RectTransform one, ref float y) {
        one.pivot = new Vector2(0f, 1f);
        one.sizeDelta = new Vector2(BAR_ICON, BAR_ICON);
        one.anchoredPosition = new Vector2(0f, y);
        y -= BAR_ICON + 6f;
    }

    // a small cream count to the right of a bar icon
    private static TextMeshProUGUI AddCount(RectTransform icon, string text) {
        TextMeshProUGUI count = BossFightHudBuilder.CreateLabel("Count", icon,
            text, 24f, UIStyle.Cream);
        count.fontStyle = FontStyles.Bold;
        count.alignment = TextAlignmentOptions.Left;
        RectTransform rect = count.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(4f, 0f);
        rect.sizeDelta = new Vector2(80f, 30f);
        count.outlineColor = UIStyle.Brown;
        count.outlineWidth = 0.25f;
        return count;
    }

    // Blink  ------------------------------------------------------------------
    // the monkey blinks while invincible after a hit; only the parts shown
    // when it began, so hidden ones stay hidden
    private void UpdateBlink() {
        bool isShielded = MonkeyHearts.IsInvulnerable;
        if (isShielded && blinking.Count == 0) {
            MonkeyController monkey = MonkeyController.I;
            if (monkey != null) {
                foreach (Renderer part in
                    monkey.GetComponentsInChildren<Renderer>()) {
                    if (part.enabled) {
                        blinking.Add(part);
                    }
                }
            }
        }
        if (blinking.Count == 0) {
            return;
        }
        if (!isShielded) {
            SetMonkeyShown(true);
            blinking.Clear();
            return;
        }
        bool isShown = Mathf.Repeat(Time.unscaledTime * BLINK_HZ, 1f)
            < BLINK_SHOWN_SHARE;
        SetMonkeyShown(isShown);
    }

    private void SetMonkeyShown(bool isShown) {
        foreach (Renderer part in blinking) {
            if (part != null) {
                part.enabled = isShown;
            }
        }
    }
}
