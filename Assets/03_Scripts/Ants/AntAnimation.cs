using UnityEngine;

// State names in the Ant_normal animator.
public static class AntAnimation
{
    public static readonly int Idle = Animator.StringToHash("Idle");
    public static readonly int Move = Animator.StringToHash("Move");
    public static readonly int Work = Animator.StringToHash("Working_01"); // Digging and attacking
}
