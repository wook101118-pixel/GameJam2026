using UnityEngine;

// Each creature has its own controller. Resolve state names once, including the old ant rig.
public sealed class AntAnimation
{
    private const float MovementBlend = 0.2f;
    private const float ActionBlend = 0.12f;
    private const float DeathBlend = 0.15f;
    private readonly Animator animator;
    private readonly int idle, walk, work, death;
    private readonly float actionDuration, deathDuration;
    private float busyUntil;
    private int current;
    private bool dead;

    public AntAnimation(Animator animator, Health health)
    {
        this.animator = animator;
        if (!animator || !animator.runtimeAnimatorController) return;
        idle = Find("Idle", "IDLE");
        walk = Find("Walk", "WALK", "Move");
        work = Find("AttackCollect", "Attack", "ATTACK", "Eat", "Working_01");
        death = Find("DEATH");
        foreach (var clip in animator.runtimeAnimatorController.animationClips)
        {
            int hash = Animator.StringToHash(clip.name);
            if (hash == work) actionDuration = clip.length;
            if (hash == death) deathDuration = clip.length;
        }
        if (death != 0 && health) health.Died += Die;
    }

    private int Find(params string[] names)
    {
        foreach (var name in names)
        {
            int hash = Animator.StringToHash(name);
            if (animator.HasState(0, hash)) return hash;
        }
        return 0;
    }

    public void Update(bool moving, bool digging = false)
    {
        if (dead || !animator || Time.time < busyUntil) return;
        if (moving && !digging) ColonyAudio.Step(animator.transform.position);
        int next = digging && work != 0 ? work : moving && walk != 0 ? walk : idle;
        if (next == 0 || current == next) return;
        float blend = work != 0 && (next == work || current == work) ? ActionBlend : MovementBlend;
        current = next;
        animator.CrossFadeInFixedTime(next, blend, 0, 0f);
    }

    // One strike per actual attack, including ranged shots. Digging uses the looping work clip.
    public void PlayAction()
    {
        if (dead || !animator || work == 0) return;
        busyUntil = Time.time + actionDuration;
        current = work;
        animator.CrossFadeInFixedTime(work, ActionBlend, 0, 0f);
    }

    private void Die()
    {
        if (dead || !animator) return;
        dead = true;
        // Only detach the visual. Health, navigation, rewards and selection end immediately.
        animator.transform.SetParent(null, true);
        animator.CrossFadeInFixedTime(death, DeathBlend, 0, 0f);
        Object.Destroy(animator.gameObject, deathDuration + 0.08f);
    }
}
