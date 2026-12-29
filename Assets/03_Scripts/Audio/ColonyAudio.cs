using UnityEngine;
using UnityEngine.UI;

// One soundscape per colony scene. The audio pool itself survives scene changes.
[DefaultExecutionOrder(200)]
public sealed class ColonyAudio : MonoBehaviour
{
    private static ColonyAudio active;
    private SoundManager1 sound;
    private Camera view;
    private float nextMovement;
    private bool quietStep;

    private void Start()
    {
        active = this;
        view = Camera.main;
        sound = SoundManager1.Instance;
        sound.PlayBGM("BGM", 0.3f);
        // Includes the chamber buttons created during BuildPanel.Start.
        foreach (var button in FindObjectsByType<Button>(FindObjectsInactive.Include))
            if (button.gameObject.scene == gameObject.scene) button.onClick.AddListener(Click);
    }

    public static void Click()
    {
        if (active) active.sound.PlaySFX("SFX_uiclick", 0.55f, cooldown: 0.06f, maxDuration: 0.18f);
    }

    // The orthographic camera is far above the map. Measure distance in the view
    // plane so the camera's clipping range never silences nearby effects.
    private float Gain(Vector3 position)
    {
        if (!view) return 0f;
        Vector3 p = view.WorldToViewportPoint(position);
        if (p.z < view.nearClipPlane || p.z > view.farClipPlane) return 0f;
        float edge = Mathf.Max(Mathf.Abs(p.x - 0.5f), Mathf.Abs(p.y - 0.5f));
        return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.6f, edge));
    }

    public static void At(string clip, Vector3 position, float volume, float cooldown, float duration = 0f)
    {
        if (!active) return;
        float gain = active.Gain(position);
        if (gain > 0f)
            active.sound.PlaySFX(clip, volume * gain, 0.06f, cooldown, duration);
    }

    public static void Step(Vector3 position)
    {
        if (!active || Time.timeScale == 0 || Time.unscaledTime < active.nextMovement) return;
        float gain = active.Gain(position);
        if (gain < 0.35f) return;
        active.nextMovement = Time.unscaledTime + 1.7f;
        active.quietStep = !active.quietStep;
        // Use a stronger passage of the much quieter first recording.
        if (active.quietStep)
            active.sound.PlaySFX("SFX_bugmove", gain, 0.05f, maxDuration: 1.5f, startAt: 13.3f);
        else
            active.sound.PlaySFX("SFX_bugmove2", gain * 0.21f, 0.05f, maxDuration: 1.5f);
    }

    private void OnDestroy()
    {
        if (active != this) return;
        active = null;
        if (sound) sound.StopAllSound();
    }
}
