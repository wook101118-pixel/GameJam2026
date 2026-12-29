using UnityEngine;

// The colony lives as long as she does.
[RequireComponent(typeof(Health))]
public class Queen : MonoBehaviour, ITooltipSource
{
    [SerializeField]
    private string displayName;
    [SerializeField, TextArea, Tooltip("Shown in the tooltip")]
    private string description;
    [SerializeField, Min(1f)]
    private float maxHealth = 300f;

    public Health Health { get; private set; }
    public string TooltipName => displayName;
    public string TooltipDescription => description;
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
