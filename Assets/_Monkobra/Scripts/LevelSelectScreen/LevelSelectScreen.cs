using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// the mode menu: Normal Play, Hardcore Mode (locked until the Cobra King has
/// been beaten once or the Spider King's fight reached), and Back to the title
/// </summary>
public class LevelSelectScreen: MonoBehaviour {
    // Inspector Fields  #######################################################
    [SerializeField]
    [Tooltip("loads the normal run")]
    private Button normalButton;

    [SerializeField]
    [Tooltip("loads the hardcore run, greyed out while locked")]
    [FormerlySerializedAs("endlessButton")]
    private Button hardcoreButton;

    [SerializeField]
    [Tooltip("returns to the title screen")]
    private Button backButton;

    [SerializeField]
    [Tooltip("unlock hint, shown only while Hardcore is locked")]
    [FormerlySerializedAs("endlessLockedHint")]
    private TMP_Text hardcoreLockedHint;

    [SerializeField]
    [Tooltip("goes back to the title, the UI/Cancel action (Esc, P)")]
    private InputActionReference cancelAction;

    [SerializeField]
    [Tooltip("the dev keys: one flips the Hardcore lock, and the hack layer toggle works here, as this scene has no hack key list")]
    private HackShortcutConfig hackShortcuts;

    // MonoBehaviour Lifecycle  ################################################
    private void Awake() {
        // Inspector Assignment Guard  -----------------------------------------
        if (normalButton == null || hardcoreButton == null
            || backButton == null) {
            Debug.LogError(
                "LevelSelectScreen:\tmust assign Inspector Fields: "
                    + "Normal Button, Hardcore Button, Back Button",
                this
            );
            enabled = false;
            return;
        }

        if (hardcoreLockedHint == null) {
            Debug.LogError(
                "LevelSelectScreen:\tmust assign Inspector Field: "
                    + "Hardcore Locked Hint",
                this
            );
        }

        if (cancelAction == null) {
            Debug.LogError(
                "LevelSelectScreen:\tmust assign Inspector Field: "
                    + "Cancel Action",
                this
            );
        }
    }

    private void OnEnable() {
        cancelAction?.action.Enable();
    }

    private void OnDisable() {
        cancelAction?.action.Disable();
    }

    private void Start() {
        RefreshHardcoreLock();
        // the Achievements button at the top right, a copy of Normal Play,
        // & its page
        achievements = AchievementsMenu.Create(normalButton);

        normalButton.onClick.AddListener(OnNormalClicked);
        hardcoreButton.onClick.AddListener(OnHardcoreClicked);
        backButton.onClick.AddListener(OnBackClicked);
    }

    private void Update() {
        if (cancelAction != null && cancelAction.action.WasPressedThisFrame()) {
            // Esc closes the achievements page first
            if (achievements != null && achievements.IsOpen) {
                achievements.Close();
            } else {
                OnBackClicked();
            }
        }
        UpdateHackKeys();
        UpdateNewGlow();
    }

    private void OnDestroy() {
        if (normalButton != null) {
            normalButton.onClick.RemoveListener(OnNormalClicked);
        }
        if (hardcoreButton != null) {
            hardcoreButton.onClick.RemoveListener(OnHardcoreClicked);
        }
        if (backButton != null) {
            backButton.onClick.RemoveListener(OnBackClicked);
        }
    }

    // private methods  ########################################################
    // the Hardcore button & its hint follow the saved unlock
    private void RefreshHardcoreLock() {
        bool isUnlocked = ProgressStore.IsHardcoreUnlocked;
        hardcoreButton.interactable = isUnlocked;
        if (hardcoreLockedHint != null) {
            hardcoreLockedHint.gameObject.SetActive(!isUnlocked);
        }
        // till the first Hardcore run the button wears a NEW tag & flashes
        // its hover highlight, so it draws the eye
        bool isNew = isUnlocked && !ProgressStore.HasPlayedHardcore;
        RectTransform button = (RectTransform)hardcoreButton.transform;
        if (isNew && newTag == null) {
            newTag = CreateNewTag(button);
            newGlow = CreateGlow(hardcoreButton);
        }
        if (newTag != null) {
            newTag.gameObject.SetActive(isNew);
            newGlow.gameObject.SetActive(isNew);
        }
    }

    // the button's own hover sprite (the cream ring & the lighter face) laid
    // over it, under the label, faded in & out
    private static Image CreateGlow(Button button) {
        RectTransform glow = BossFightHudBuilder.CreateRect("NewGlow",
            button.transform);
        glow.SetAsFirstSibling();
        BossFightHudBuilder.Stretch(glow);
        Image image = BossFightHudBuilder.AddImage(glow, Color.clear);
        image.sprite = button.spriteState.selectedSprite;
        image.type = Image.Type.Sliced;
        if (button.targetGraphic is Image face) {
            image.pixelsPerUnitMultiplier = face.pixelsPerUnitMultiplier;
        }
        return image;
    }

    // the highlight flashes, in real time
    private void UpdateNewGlow() {
        if (newGlow == null || !newGlow.gameObject.activeSelf) {
            return;
        }
        float pulse = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * GLOW_RATE);
        newGlow.color = new Color(1f, 1f, 1f, pulse);
    }

    // how fast the highlight flashes; rad/s
    private const float GLOW_RATE = 4f;
    private Image newGlow;

    // a tilted gold NEW! at the button's top right corner
    private static TMPro.TextMeshProUGUI CreateNewTag(RectTransform button) {
        TMPro.TextMeshProUGUI tag = BossFightHudBuilder.CreateLabel("NewTag",
            button, "NEW!", 30f, UIStyle.Gold);
        tag.fontStyle = TMPro.FontStyles.Bold;
        tag.outlineColor = UIStyle.Brown;
        tag.outlineWidth = 0.3f;
        RectTransform rect = tag.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(-10f, -2f);
        rect.sizeDelta = new Vector2(110f, 40f);
        rect.localRotation = Quaternion.Euler(0f, 0f, -12f);
        return tag;
    }

    private TMPro.TextMeshProUGUI newTag;
    private AchievementsMenu achievements;

    // the dev key flips the unlock at once; this scene has no hack key list,
    // so it also turns the hack layer on, as the gameplay scene's list does
    private void UpdateHackKeys() {
        if (hackShortcuts == null) {
            return;
        }
        hackShortcuts.TryToggleLayer();
        if (!hackShortcuts.WasPressedThisFrame(HackAction.ToggleHardcoreLock)) {
            return;
        }
        if (ProgressStore.IsHardcoreUnlocked) {
            ProgressStore.ResetProgress();
        } else {
            ProgressStore.MarkBossBeaten();
        }
        RefreshHardcoreLock();
        if (Debug.isDebugBuild) {
            Debug.Log("LevelSelectScreen:\thack key: Hardcore unlocked: "
                + ProgressStore.IsHardcoreUnlocked, this);
        }
    }

    // Event Handlers  #########################################################
    private void OnNormalClicked() {
        SceneNames.Load(SceneNames.GAMEPLAY, RunMode.Full);
    }

    private void OnHardcoreClicked() {
        if (ProgressStore.IsHardcoreUnlocked) {
            ProgressStore.MarkHardcorePlayed();
            SceneNames.Load(SceneNames.GAMEPLAY, RunMode.Hardcore);
        }
    }

    private void OnBackClicked() {
        SceneNames.Load(SceneNames.TITLE);
    }
}
