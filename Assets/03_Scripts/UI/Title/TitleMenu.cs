using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

public sealed class TitleMenu : MonoBehaviour
{
    public ColonySave session;
    public Transform specimen;
    public Camera view;
    public GameObject main, settings;
    public Button start, tutorial, newGame, options, exit, back, reset;
    public Button clear, confirmClear, cancelClear;
    public GameObject confirmation;
    public TextMeshProUGUI heading, warning, status, keyHint;
    public Slider bgm, sfx;
    public TextMeshProUGUI bgmValue, sfxValue;
    public Button[] bindings;
    private SoundManager1 sound;
    private int listening = -1;
    private bool replaceSave;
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
        start.onClick.AddListener(() => Launch(false));
        tutorial.onClick.AddListener(() => Launch(true));
        newGame.onClick.AddListener(() => Confirm(true, true));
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
            if (replaceSave)
            {
                confirmation.SetActive(false);
                main.SetActive(true);
                RefreshProgress();
                Launch(false);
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

    private void Launch(bool lesson)
    {
        Click();
        if (!(lesson ? session.BeginTutorial() : session.Begin()))
        {
            status.text = "군락을 불러오지 못했습니다.";
            return;
        }
        start.interactable = tutorial.interactable = newGame.interactable = options.interactable = exit.interactable = false;
        status.text = lesson ? "연습을 준비하고 있습니다" : "군락을 불러오는 중…";
    }

    private void RefreshProgress()
    {
        bool saved = session.HasSave;
        start.GetComponentInChildren<TMP_Text>(true).text = saved ? "이어하기" : "새 군락 시작";
        tutorial.GetComponentInChildren<TMP_Text>(true).text = saved ? "다시 배우기" : "처음 배우기";
        newGame.gameObject.SetActive(saved);
        clear.interactable = saved;
        status.text = saved ? "군락을 30초마다 자동 저장합니다" : "처음 배우기에서 굴착과 전투를 익힐 수 있습니다";
        foreach (var item in new Transform[] { options.transform, exit.transform, status.transform })
        {
            var rect = (RectTransform)item;
            float y = item == status.transform ? -363f : -289f;
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, saved ? y : y + 84f);
        }
    }

    private void Confirm(bool show, bool fromMain = false)
    {
        Click();
        Listen(-1);
        if (show) replaceSave = fromMain;
        heading.text = replaceSave ? "새 군락 시작" : "저장 데이터 초기화";
        warning.text = replaceSave
            ? "현재 군락과 백업을 모두 삭제하고 새로 시작합니다.\n이 작업은 되돌릴 수 없습니다."
            : "저장된 군락과 백업을 모두 삭제합니다.\n이 작업은 되돌릴 수 없습니다.";
        confirmClear.GetComponentInChildren<TMP_Text>(true).text = replaceSave ? "삭제 후 시작" : "삭제하기";
        main.SetActive(!show && replaceSave);
        settings.SetActive(!show && !replaceSave);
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
            bindings[i].GetComponentInChildren<TMP_Text>(true).text = i == index ? "..." : GameKeys.Get((GameKeys.Action)i).ToString();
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
