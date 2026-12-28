using UnityEngine;

// The colony lives as long as she does.
[RequireComponent(typeof(Health))]
public class Queen : MonoBehaviour
{
    [SerializeField, Min(1f)]
    private float maxHealth = 300f;

    public Health Health { get; private set; }

    private void Awake()
    {
        Health = GetComponent<Health>();
        Health.Initialize(maxHealth);
    }
}
