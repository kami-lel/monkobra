using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// A one-time card on the lose screen once the main line is done (the
/// Spider King beaten in Normal Play): it points to Hardcore Mode, the monkey
/// facing a king, a few words & one button to close it. Nothing is forced:
/// it only tells, & Hardcore is still started from the menu. Built at run
/// time over the lose screen; shown once ever (<see cref="ProgressStore"/>).
/// </summary>
public class HardcoreGuide: MonoBehaviour {
    // Public Methods  #########################################################
    /// <summary>Shows the card over the lose screen if it is due.</summary>
    /// <param name="loseScreen">the lose screen, under its canvas</param>
    public static void TryShow(Transform loseScreen) {
        bool isNormal = GameController.I == null
            || GameController.I.Mode != RunMode.Hardcore;
        if (!isNormal || !ProgressStore.IsMainLineDone
            || ProgressStore.HasSeenHardcoreGuide || loseScreen == null) {
            return;
        }
        Canvas canvas = loseScreen.GetComponentInParent<Canvas>();
        if (canvas == null) {
            return;
        }
        ProgressStore.MarkHardcoreGuideSeen();
        GameObject holder = new GameObject("HardcoreGuide",
            typeof(RectTransform));
        holder.layer = 5;
        holder.transform.SetParent(canvas.rootCanvas.transform, false);
        holder.AddComponent<HardcoreGuide>().Build();
    }

    // private members  ########################################################
    private const float CARD_W = 720f;
    private const float CARD_H = 430f;
    private const float ICON = 150f;

    private GameObject lastSelected;
    private Button okButton;

    private void Build() {
        RectTransform root = (RectTransform)transform;
        BossFightHudBuilder.Stretch(root);
        // on top of the lose screen, catching every click
        root.SetAsLastSibling();
        Image dim = BossFightHudBuilder.AddImage(root,
            BossFightHudBuilder.Tint(UIStyle.Background, 0.75f));
        dim.raycastTarget = true;

        RectTransform frame = BossFightHudBuilder.CreateRect("Frame", root);
        frame.sizeDelta = new Vector2(CARD_W, CARD_H);
        BossFightHudBuilder.AddImage(frame, UIStyle.Gold);
        RectTransform card = BossFightHudBuilder.CreateRect("Card", frame);
        BossFightHudBuilder.Stretch(card);
        card.offsetMin = Vector2.one * 10f;
        card.offsetMax = -Vector2.one * 10f;
        BossFightHudBuilder.AddImage(card, UIStyle.Panel);

        TextMeshProUGUI title = BossFightHudBuilder.CreateLabel("Title", card,
            "HARDCORE MODE", 52f, UIStyle.Gold);
        title.fontStyle = FontStyles.Bold;
        BossFightHudBuilder.PlaceLabel(title, new Vector2(0f, 160f),
            new Vector2(CARD_W - 60f, 64f));

        // the monkey facing a king
        AddIcon(card, HardcoreBuffIcons.Monkey(), new Vector2(-110f, 50f));
        AddIcon(card, HardcoreBuffIcons.King(), new Vector2(110f, 50f));
        TextMeshProUGUI versus = BossFightHudBuilder.CreateLabel("Vs", card,
            "VS", 40f, UIStyle.Cream);
        versus.fontStyle = FontStyles.Bold;
        BossFightHudBuilder.PlaceLabel(versus, new Vector2(0f, 50f),
            new Vector2(80f, 60f));

        TextMeshProUGUI line = BossFightHudBuilder.CreateLabel("Line", card,
            "Boss after boss, stronger each time.\nPick a boon after every win!",
            28f, UIStyle.Cream);
        line.textWrappingMode = TextWrappingModes.Normal;
        BossFightHudBuilder.PlaceLabel(line, new Vector2(0f, -65f),
            new Vector2(CARD_W - 80f, 80f));
        TextMeshProUGUI where = BossFightHudBuilder.CreateLabel("Where", card,
            "Try it from the Menu", 24f, UIStyle.GoldLight);
        BossFightHudBuilder.PlaceLabel(where, new Vector2(0f, -115f),
            new Vector2(CARD_W - 80f, 34f));

        GameObject ok = BossFightHudBuilder.CreateButton("Ok", card,
            "Got it!  [Space]", UIStyle.Gold, new Vector2(0f, -170f), Close,
            "Got it!", UIStyle.Brown);
        okButton = ok.GetComponent<Button>();

        // the keys land on this card, not on the lose screen's buttons below
        EventSystem events = EventSystem.current;
        if (events != null) {
            lastSelected = events.currentSelectedGameObject;
            events.SetSelectedGameObject(ok);
        }
    }

    private static void AddIcon(RectTransform parent, Sprite sprite,
        Vector2 position) {
        RectTransform icon = BossFightHudBuilder.CreateRect("Icon", parent);
        icon.sizeDelta = new Vector2(ICON, ICON);
        icon.anchoredPosition = position;
        Image image = BossFightHudBuilder.AddImage(icon, Color.white);
        image.sprite = sprite;
        image.preserveAspect = true;
    }

    // the pick stays on the OK button while the card is up, so Space &
    // Enter close it instead of pressing a lose screen button
    private void Update() {
        EventSystem events = EventSystem.current;
        if (events != null && okButton != null
            && events.currentSelectedGameObject != okButton.gameObject) {
            events.SetSelectedGameObject(okButton.gameObject);
        }
    }

    private void Close() {
        // the Space that closed the card must not also restart the run
        TextInputFocus.ProtectThisFrame();
        EventSystem events = EventSystem.current;
        Destroy(gameObject);
        if (events != null) {
            events.SetSelectedGameObject(lastSelected);
        }
    }
}
