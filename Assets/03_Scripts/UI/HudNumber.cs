using System;
using DG.Tweening;

// Keep gameplay values exact. Only the displayed number interpolates.
internal sealed class HudNumber
{
    private Tween tween;
    private int target;
    private bool initialized;
    public int Value { get; private set; }

    public void Set(int value, Action render)
    {
        if (initialized && target == value) return;
        target = value;
        tween?.Kill();
        if (!initialized || value == Value)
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
