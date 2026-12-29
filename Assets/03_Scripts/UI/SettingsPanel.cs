using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Volume and key settings, shared by the title screen and the in-game pause menu.
// The owner decides when it is shown and what Back and Esc do.
public sealed class SettingsPanel : MonoBehaviour
{
    public Button back, reset;
    public Slider bgm, sfx;
    public TMP_Text keyHint, bgmValue, sfxValue;
    public Button[] bindings;
    private SoundManager1 sound;
    private int listening = -1;

    private void Awake()
    {
        sound = SoundManager1.Instance;
        reset.onClick.AddListener(() => { GameKeys.Reset(); Listen(-1); });
        bgm.onValueChanged.AddListener(value => { sound.SetBGMVolume(value); ShowVolume(); });
        sfx.onValueChanged.AddListener(value => { sound.SetSFXVolume(value); ShowVolume(); });
        for (int i = 0; i < bindings.Length; i++)
        {
            int index = i;
            bindings[i].onClick.AddListener(() => Listen(index));
        }
    }

    private void OnEnable()
    {
        bgm.SetValueWithoutNotify(sound.BGMVolume);
        sfx.SetValueWithoutNotify(sound.SFXVolume);
        ShowVolume();
        Listen(-1);
    }

    private void OnDisable()
    {
        listening = -1;
        if (sound) sound.SaveVolume();
    }

    public void Show(bool show) => gameObject.SetActive(show);

    public void ShowHint(string text) => keyHint.text = text;

    // True when Esc was used up by a pending key change.
    public bool CancelListening()
    {
        if (listening < 0) return false;
        Listen(-1);
        return true;
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (listening < 0 || keyboard == null || keyboard.escapeKey.wasPressedThisFrame) return;
        foreach (var key in keyboard.allKeys)
        {
            if (!key.wasPressedThisFrame) continue;
            if (GameKeys.Bind((GameKeys.Action)listening, key.keyCode)) Listen(-1);
            else ShowHint("영문, 방향키, F1~F12, Space, Home, Tab 중 선택하세요.");
            break;
        }
    }

    private void ShowVolume()
    {
        bgmValue.text = Mathf.RoundToInt(bgm.value * 100) + "%";
        sfxValue.text = Mathf.RoundToInt(sfx.value * 100) + "%";
    }

    private void Listen(int index)
    {
        listening = index;
        ShowHint(index < 0 ? "버튼을 누르고 새 키를 입력하세요." : "새 키 입력 대기 중   ·   ESC 취소");
        for (int i = 0; i < bindings.Length; i++)
            bindings[i].GetComponentInChildren<TMP_Text>().text =
                i == index ? "..." : GameKeys.Get((GameKeys.Action)i).ToString();
    }
}
