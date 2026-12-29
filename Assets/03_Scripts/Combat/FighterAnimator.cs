using UnityEngine;
using UnityEngine.AI;

// Plays idle, walk or attack to match what a fighter is doing.
[RequireComponent(typeof(Fighter), typeof(NavMeshAgent))]
public class FighterAnimator : MonoBehaviour
{
    [SerializeField]
    private Animator animator;

    private Fighter fighter;
    private NavMeshAgent agent;
    private int current;

    private void Awake()
    {
        fighter = GetComponent<Fighter>();
        agent   = GetComponent<NavMeshAgent>();
    }

    private void Update()
    {
        bool moving = agent.velocity.sqrMagnitude > 0.01f;
        int next = fighter.IsAttacking ? AntAnimation.Work : moving ? AntAnimation.Move : AntAnimation.Idle;
        if (current == next) return;

        current = next;
        animator.CrossFade(next, 0.1f);
    }
}
