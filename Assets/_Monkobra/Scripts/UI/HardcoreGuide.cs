using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// A one-time card on the lose screen once the main line is done (the
/// Spider King beaten in Normal Play), after the player has seen the run's
/// results: it pops up in place of Restart or Exit, the first one pressed; the new Hardcore Mode in as few words
/// as can be, the monkey facing a king, & one Continue that goes to the mode
/// menu, where the Hardcore button shines w/ its NEW tag; nothing is forced,
/// the player still picks. Built at run time over the lose screen; shown
/// once ever (<see cref="ProgressStore"/>).
/// </summary>
public class HardcoreGuide: MonoBehaviour {
    // Public Methods  #########################################################
    /// <returns>if the card is due: Normal Play, the run lost, the main
    /// line done & the card never shown</returns>
    public static bool IsDue {
        get {
            bool isNormal = GameController.I == null
                || GameController.I.Mode != RunMode.Hardcore;
            return isNormal && RunController.I != null
                && RunController.I.State == GameState.Lost
                && ProgressStore.IsMainLineDone
                && !ProgressStore.HasSeenHardcoreGuide;
        }
    }

    /// <summary>
    /// Called as Restart or Exit is pressed on the lose screen: shows the
    /// card instead, if it is due, so the results were seen first.
    /// </summary>
    /// <param name="screen">the lose screen's menu, under its canvas</param>
    /// <returns>if the card was shown, so the press does nothing else
    /// </returns>
    public static bool TryShowInstead(Transform screen) {
        if (!IsDue || screen == null) {
            return false;
        }
        Canvas canvas = screen.GetComponentInParent<Canvas>();
        if (canvas == null) {
            return false;
        }
        ProgressStore.MarkHardcoreGuideSeen();
        // the press that opened it must not also act on the card
        TextInputFocus.ProtectThisFrame();
        GameObject holder = new GameObject("HardcoreGuide",
            typeof(RectTransform));
        holder.layer = 5;
        holder.transform.SetParent(canvas.rootCanvas.transform, false);
        holder.AddComponent<HardcoreGuide>().Build();
        return true;
    }

    // private members  ########################################################
    private const float CARD_W = 560f;
    private const float CARD_H = 400f;
    private const float ICON = 150f;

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
            "NEW MODE!", 54f, UIStyle.Gold);
        title.fontStyle = FontStyles.Bold;
        BossFightHudBuilder.PlaceLabel(title, new Vector2(0f, 145f),
            new Vector2(CARD_W - 60f, 64f));

        // the monkey facing a king
        AddIcon(card, HardcoreBuffIcons.Monkey(), new Vector2(-125f, 35f));
        AddIcon(card, HardcoreBuffIcons.King(), new Vector2(125f, 35f));
        TextMeshProUGUI versus = BossFightHudBuilder.CreateLabel("Vs", card,
            "VS", 40f, UIStyle.Cream);
        versus.fontStyle = FontStyles.Bold;
        BossFightHudBuilder.PlaceLabel(versus, new Vector2(0f, 35f),
            new Vector2(80f, 60f));

        TextMeshProUGUI line = BossFightHudBuilder.CreateLabel("Line", card,
            "Hardcore: endless bosses", 30f, UIStyle.Cream);
        BossFightHudBuilder.PlaceLabel(line, new Vector2(0f, -75f),
            new Vector2(CARD_W - 60f, 40f));

        GameObject ok = BossFightHudBuilder.CreateButton("Continue", card,
            "Continue  [Space]", UIStyle.Gold, new Vector2(0f, -145f),
            GoToMenu, "Continue", UIStyle.Brown);
        okButton = ok.GetComponent<Button>();

        // the keys land on this card, not on the lose screen's buttons below
        EventSystem events = EventSystem.current;
        if (events != null) {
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

    // straight to the mode menu, where the Hardcore button waits, shining
    private void GoToMenu() {
        // the Space that pressed Continue must not also restart the run
        TextInputFocus.ProtectThisFrame();
        SceneNames.Load(SceneNames.LEVEL_SELECT);
    }
}
