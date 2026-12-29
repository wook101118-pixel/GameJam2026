using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class TitleMenu : MonoBehaviour
{
    public ColonySave session;
    public Transform specimen;
    public Camera view;
    public GameObject main;
    public SettingsPanel settings;
    public Button start, options, exit;
    public Button clear, confirmClear, cancelClear;
    public GameObject confirmation;
    public TMP_Text warning;
    public Text status;
    private SoundManager1 sound;

    private void Start()
    {
        Time.timeScale = 1;
        sound = SoundManager1.Instance;
        sound.StopAllSFX();
        sound.PlayBGM("BGM", 0.3f);
        RefreshProgress();
        confirmation.SetActive(false);
        main.SetActive(true);
        settings.Show(false);
        start.onClick.AddListener(() =>
        {
            Click();
            if (!session.Begin()) { status.text = "저장 파일을 읽을 수 없습니다"; return; }
            start.interactable = options.interactable = exit.interactable = false;
            status.text = "군락을 불러오는 중...";
        });
        options.onClick.AddListener(() => ShowSettings(true));
        settings.back.onClick.AddListener(() => ShowSettings(false));
        clear.onClick.AddListener(() => Confirm(true));
        cancelClear.onClick.AddListener(() => Confirm(false));
        confirmClear.onClick.AddListener(() =>
        {
            if (!session.ClearProgress())
            {
                warning.text = "초기화하지 못했습니다. 다시 시도해 주세요.";
                return;
            }
            Confirm(false);
            RefreshProgress();
            settings.ShowHint("진행도를 초기화했습니다. 다음 시작 시 새 군락을 만듭니다.");
        });
        exit.onClick.AddListener(Quit);
        settings.reset.onClick.AddListener(Click);
        foreach (var key in settings.bindings) key.onClick.AddListener(Click);
        settings.sfx.onValueChanged.AddListener(_ => Click());
    }

    private void Click() => sound.PlaySFX("SFX_uiclick", 0.55f, cooldown: 0.12f, maxDuration: 0.18f);

    private void RefreshProgress()
    {
        status.text = session.HasSave ? "저장된 군락 이어하기" : "새 군락 시작";
        clear.interactable = session.HasSave;
    }

    private void Confirm(bool show)
    {
        Click();
        warning.text = "저장된 군락과 백업을 모두 삭제합니다.\n이 작업은 되돌릴 수 없습니다.";
        settings.Show(!show);
        confirmation.SetActive(show);
    }

    private void ShowSettings(bool show)
    {
        Click();
        main.SetActive(!show);
        settings.Show(show);
    }

    private void Update()
    {
        specimen.Rotate(Vector3.up, 15f * Time.unscaledDeltaTime, Space.World);
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (confirmation.activeSelf)
        {
            if (keyboard.escapeKey.wasPressedThisFrame) Confirm(false);
            return;
        }
        if (settings.isActiveAndEnabled && keyboard.escapeKey.wasPressedThisFrame && !settings.CancelListening())
            ShowSettings(false);
    }

    private void Quit()
    {
        sound.SaveVolume();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
