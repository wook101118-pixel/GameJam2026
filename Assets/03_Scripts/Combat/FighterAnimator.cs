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
    private AntAnimation motion;

    private void OnEnable()
    {
        fighter = GetComponent<Fighter>();
        agent   = GetComponent<NavMeshAgent>();
        motion ??= new AntAnimation(animator, GetComponent<Health>());
        fighter.Attacked += motion.PlayAction;
    }

    private void OnDisable()
    {
        if (fighter && motion != null) fighter.Attacked -= motion.PlayAction;
    }

    private void Update()
    {
        motion.Update(agent.isActiveAndEnabled && agent.velocity.sqrMagnitude > 0.01f);
    }
}
