using UnityEngine;
using UnityEngine.InputSystem;

public sealed class SoundTestHotkeys : MonoBehaviour
{
    [Range(0f, 1f)] public float bgmVolume = 0.3f;
    private SoundManager1 audioManager;
    private string current;
    private bool paused;

    private void Start()
    {
        audioManager = SoundManager1.Instance;
        audioManager.PlayBGM("BGM", bgmVolume, true);
    }

    private void Update()
    {
        var kb = Keyboard.current;
        if (kb == null || !audioManager) return;

        if (kb.bKey.wasPressedThisFrame)
        {
            paused = !paused;
            if (paused) audioManager.PauseBGM();
            else audioManager.ResumeBGM();
        }

        if (kb.spaceKey.wasPressedThisFrame) StopEffect();
        else if (kb.qKey.wasPressedThisFrame) Preview("SFX_acid");
        else if (kb.wKey.wasPressedThisFrame) Preview("SFX_armyantclosemouth");
        else if (kb.eKey.wasPressedThisFrame) Preview("SFX_bugmove");
        else if (kb.rKey.wasPressedThisFrame) Preview("SFX_bugmove2");
        else if (kb.tKey.wasPressedThisFrame) Preview("SFX_dig");
        else if (kb.yKey.wasPressedThisFrame) Preview("SFX_jinditmul");
        else if (kb.uKey.wasPressedThisFrame) Preview("SFX_queenegg");
        else if (kb.iKey.wasPressedThisFrame) Preview("SFX_uiclick");
    }

    private void Preview(string clip)
    {
        StopEffect();
        current = clip;
        audioManager.PlaySFX(clip, cooldown: 0f);
    }

    private void StopEffect()
    {
        if (current != null) audioManager.StopSFX(current);
        current = null;
    }

    private void OnDestroy()
    {
        if (!audioManager) return;
        StopEffect();
        audioManager.StopBGM();
    }
}
