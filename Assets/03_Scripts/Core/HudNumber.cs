using System;
using DG.Tweening;

// Keep gameplay values exact. Only the displayed number interpolates.
public sealed class HudNumber
{
    private Tween tween;
    private int target;
    private bool initialized;
    public int Value { get; private set; }

    // Pass false when the text starts to show something else, such as another group.
    public void Set(int value, Action render, bool animate = true)
    {
        if (initialized && target == value && animate) return;
        target = value;
        tween?.Kill();
        if (!initialized || !animate || value == Value)
        {
            initialized = true;
            Value = value;
            render();
            return;
        }
        tween = DOTween.To(() => Value, n =>
        {
            if (Value == n) return;
            Value = n;
            render();
        }, value, 0.28f).SetEase(Ease.OutQuad).SetUpdate(true)
            .OnKill(() => tween = null);
    }

    public void Stop() => tween?.Kill();
}
