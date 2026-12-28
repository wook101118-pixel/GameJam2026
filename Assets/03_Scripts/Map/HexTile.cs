using System;
using UnityEngine;

// The rock itself: how much durability is left and when it is dug out.
public class HexTile : MonoBehaviour
{
    [SerializeField]
    private TileData data;

    public TileData Data => data;
    public float Durability { get; private set; }
    public float DugRatio => 1f - Durability / data.MaxDurability;
    public bool CanBeDug => isActiveAndEnabled && Durability > 0f;

    public event Action Damaged;
    public event Action Excavated;

    private void Awake()
    {
        Durability = data.MaxDurability;
        HexNavBlocker.Create(transform, GetComponent<MeshFilter>().sharedMesh.bounds);
    }

    public void TakeDamage(float amount)
    {
        if (!CanBeDug || amount <= 0f) return;

        Durability = Mathf.Max(0f, Durability - amount);
        if (Durability > 0f)
        {
            Damaged?.Invoke();
            return;
        }

        Excavated?.Invoke();
        gameObject.SetActive(false);
    }
}
