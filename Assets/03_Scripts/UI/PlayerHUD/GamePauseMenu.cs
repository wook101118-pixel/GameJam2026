using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public sealed class GamePauseMenu : MonoBehaviour
{
    public ColonySave fallback;
    public GameObject overlay, main, confirmation;
    public SettingsPanel settings;
    public Button resume, save, options, load, title, quit, accept, cancel;
    public TMP_Text status, question;

    public static bool IsOpen { get; private set; }
    private ColonySave session;
    private RTSController rts;
    private CameraController cameraControl;
    private BossConfirmPanel boss;
    private ResultPanel result;
    private float priorSpeed;
    private bool cameraEnabled, leaving;
    private enum Choice { Load, Title, Quit }
    private Choice choice;

    private void Start()
    {
        overlay.SetActive(false);
        rts = FindAnyObjectByType<RTSController>();
        cameraControl = Camera.main.GetComponent<CameraController>();
        boss = FindAnyObjectByType<BossConfirmPanel>();
        result = FindAnyObjectByType<ResultPanel>();

        resume.onClick.AddListener(Close);
        save.onClick.AddListener(() =>
        {
            bool saved = session.Save();
            status.text = saved ? "개미집을 저장했습니다." : "저장 실패 · 저장 공간을 확인하세요.";
            load.interactable = session.HasSave;
        });
        options.onClick.AddListener(ShowSettings);
        settings.back.onClick.AddListener(ShowMain);
        load.onClick.AddListener(() => Ask(Choice.Load));
        title.onClick.AddListener(() => Ask(Choice.Title));
        quit.onClick.AddListener(() => Ask(Choice.Quit));
        accept.onClick.AddListener(Confirm);
        cancel.onClick.AddListener(ShowMain);
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || leaving) return;
        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            if (!IsOpen) Open();
            else if (!settings.CancelListening()) Close();
        }
    }

    private void Open()
    {
        if (!rts.isActiveAndEnabled || (boss && boss.IsOpen) || (result && result.IsOpen)) return;
        if (!session) session = ColonySave.ForGame(fallback);
        priorSpeed = Time.timeScale;
        cameraEnabled = cameraControl.enabled;
        IsOpen = session.MenuOpen = true;
        Time.timeScale = 0;
        cameraControl.enabled = false;
        rts.Input.DisableInput();
        EventSystem.current?.SetSelectedGameObject(null);
        overlay.SetActive(true);
        ShowMain();
    }

    private void Close()
    {
        if (leaving) return;
        overlay.SetActive(false);
        IsOpen = session.MenuOpen = false;
        Time.timeScale = priorSpeed;
        cameraControl.enabled = cameraEnabled;
        if (rts.isActiveAndEnabled) rts.Input.EnableInput();
    }

    private void ShowMain()
    {
        settings.Show(false);
        confirmation.SetActive(false);
        main.SetActive(true);
        load.interactable = session.HasSave;
        status.text = session.HasSave ? "ESC  ·  게임으로 돌아가기" : "저장된 개미집이 없습니다.";
    }

    private void Ask(Choice action)
    {
        choice = action;
        main.SetActive(false);
        confirmation.SetActive(true);
        question.text = action switch
        {
            Choice.Load => "마지막 저장을 불러올까요?\n저장하지 않은 진행 상황은 사라집니다.",
            Choice.Title => "개미집을 저장하고\n메인메뉴로 나갈까요?",
            _ => "개미집을 저장하고\n게임을 종료할까요?"
        };
    }

    private void Confirm()
    {
        if (leaving) return;
        bool reload = choice == Choice.Load;
        if (!(reload ? session.ReloadLast() : session.Save()))
        {
            ShowMain();
            status.text = reload ? "저장 파일을 불러올 수 없습니다." : "저장 실패 · 게임을 계속합니다.";
            return;
        }
        leaving = true;
        if (reload) return;
        if (choice == Choice.Title) session.ReturnToTitle();
        else
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    private void ShowSettings()
    {
        main.SetActive(false);
        settings.Show(true);
    }

    private void OnDestroy()
    {
        IsOpen = false;
    }
}
