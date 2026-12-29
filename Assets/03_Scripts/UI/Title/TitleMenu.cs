using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed class TitleMenu : MonoBehaviour
{
    public ColonySave session;
    public Transform specimen;
    public Camera view;
    public GameObject main, settings;
    public Button start, options, exit, back, reset;
    public Button clear, confirmClear, cancelClear;
    public GameObject confirmation;
    public Text warning;
    public Text status, keyHint;
    public Slider bgm, sfx;
    public Text bgmValue, sfxValue;
    public Button[] bindings;
    private SoundManager1 sound;
    private int listening = -1;
    private const string Hint = "키를 선택한 뒤 새 키를 누르세요   /   Esc 취소";

    private void Start()
    {
        Time.timeScale = 1;
        sound = SoundManager1.Instance;
        sound.StopAllSFX();
        sound.PlayBGM("BGM", 0.3f);
        RefreshProgress();
        confirmation.SetActive(false);
        main.SetActive(true);
        settings.SetActive(false);
        start.onClick.AddListener(() =>
        {
            Click();
            if (!session.Begin()) { status.text = "저장 파일을 읽을 수 없습니다"; return; }
            start.interactable = options.interactable = exit.interactable = false;
            status.text = "군락을 불러오는 중...";
        });
        options.onClick.AddListener(() => ShowSettings(true));
        back.onClick.AddListener(() => ShowSettings(false));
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
            keyHint.text = "진행도를 초기화했습니다. 다음 시작 시 새 군락을 만듭니다.";
        });
        exit.onClick.AddListener(Quit);
        reset.onClick.AddListener(() => { Click(); GameKeys.Reset(); Listen(-1); });
        bgm.SetValueWithoutNotify(sound.BGMVolume);
        sfx.SetValueWithoutNotify(sound.SFXVolume);
        bgm.onValueChanged.AddListener(value => { sound.SetBGMVolume(value); ShowVolume(); });
        sfx.onValueChanged.AddListener(value => { sound.SetSFXVolume(value); ShowVolume(); Click(); });
        ShowVolume();
        for (int i = 0; i < bindings.Length; i++)
        {
            int index = i;
            bindings[i].onClick.AddListener(() => { Click(); Listen(index); });
        }
        Listen(-1);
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
        Listen(-1);
        warning.text = "저장된 군락과 백업을 모두 삭제합니다.\n이 작업은 되돌릴 수 없습니다.";
        settings.SetActive(!show);
        confirmation.SetActive(show);
    }
    private void ShowVolume()
    {
        bgmValue.text = Mathf.RoundToInt(bgm.value * 100) + "%";
        sfxValue.text = Mathf.RoundToInt(sfx.value * 100) + "%";
    }

    private void ShowSettings(bool show)
    {
        Click();
        main.SetActive(!show);
        settings.SetActive(show);
        Listen(-1);
        sound.SaveVolume();
    }

    private void Listen(int index)
    {
        listening = index;
        keyHint.text = index < 0 ? Hint : "새 키 입력 대기 중   /   중복 키는 서로 교체됩니다";
        for (int i = 0; i < bindings.Length; i++)
            bindings[i].GetComponentInChildren<Text>(true).text = i == index ? "..." : GameKeys.Get((GameKeys.Action)i).ToString();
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
        if (!settings.activeSelf) return;
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (listening >= 0) Listen(-1);
            else ShowSettings(false);
            return;
        }
        if (listening < 0) return;
        foreach (var key in keyboard.allKeys)
        {
            if (!key.wasPressedThisFrame) continue;
            if (GameKeys.Bind((GameKeys.Action)listening, key.keyCode)) Listen(-1);
            else keyHint.text = "영문, 방향키, F1~F12, Space, Home, Tab 중 선택하세요";
            break;
        }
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
