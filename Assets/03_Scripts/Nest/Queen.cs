using UnityEngine;

// The colony lives as long as she does.
[RequireComponent(typeof(Health))]
public class Queen : MonoBehaviour
{
    [SerializeField, Min(1f)]
    private float maxHealth = 300f;

    public Health Health { get; private set; }
    private AntAnimation motion;

    private void Awake()
    {
        Health = GetComponent<Health>();
        Health.Initialize(maxHealth);
    }

    private void OnEnable()
    {
        motion ??= new AntAnimation(GetComponentInChildren<Animator>(), Health);
        if (TryGetComponent(out FoodStore store)) store.Deposited += motion.PlayAction;
    }

    private void OnDisable()
    {
        if (motion != null && TryGetComponent(out FoodStore store)) store.Deposited -= motion.PlayAction;
    }

    private void Update() => motion.Update(false);
}
