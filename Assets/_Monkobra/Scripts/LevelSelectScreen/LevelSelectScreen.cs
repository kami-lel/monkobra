using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// the mode menu: Normal Play, Hardcore Mode (locked until the Cobra King has
/// been beaten once), and Back to the title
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

        normalButton.onClick.AddListener(OnNormalClicked);
        hardcoreButton.onClick.AddListener(OnHardcoreClicked);
        backButton.onClick.AddListener(OnBackClicked);
    }

    private void Update() {
        if (cancelAction != null && cancelAction.action.WasPressedThisFrame()) {
            OnBackClicked();
        }
        UpdateHackKeys();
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
        // a NEW tag on the button till the first Hardcore run, so a player
        // who unlocked it notices it
        bool isNew = isUnlocked && !ProgressStore.HasPlayedHardcore;
        if (isNew && newTag == null) {
            newTag = CreateNewTag((RectTransform)hardcoreButton.transform);
        }
        if (newTag != null) {
            newTag.gameObject.SetActive(isNew);
        }
    }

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
