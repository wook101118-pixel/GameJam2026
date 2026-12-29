using UnityEngine;
using UnityEngine.AI;

// Keeps an ant or enemy from moving and attacking for a while. Added when it is hit, removed when it ends.
public class Stun : MonoBehaviour
{
    private NavMeshAgent agent;
    private Fighter      fighter; // Workers have none.
    private GameObject   effect;
    private float        normalSpeed;
    private float        endTime;

    public static void Apply(Health target, float seconds, GameObject effectPrefab)
    {
        if (!target.TryGetComponent(out Stun stun))
        {
            stun = target.gameObject.AddComponent<Stun>();
            stun.effect = Instantiate(effectPrefab, target.GroundPosition, Quaternion.identity, target.transform);
        }
        stun.endTime = Mathf.Max(stun.endTime, Time.time + seconds);
    }

    private void Awake()
    {
        agent       = GetComponent<NavMeshAgent>();
        fighter     = GetComponent<Fighter>();
        normalSpeed = agent.speed;

        // Without speed it keeps its path, and goes on when the stun ends.
        agent.speed    = 0f;
        agent.velocity = Vector3.zero;
        if (fighter) fighter.IsStunned = true;
    }

    private void Update()
    {
        if (Time.time >= endTime) Destroy(this);
    }

    private void OnDestroy()
    {
        if (agent)   agent.speed = normalSpeed;
        if (fighter) fighter.IsStunned = false;
        Destroy(effect);
    }
}
