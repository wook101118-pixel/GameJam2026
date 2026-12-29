using System;
using UnityEngine;

// The work places around a tile: which ant has reserved which of the six edges.
[RequireComponent(typeof(HexTile))]
public class DigSite : MonoBehaviour
{
    public const int EdgeCount = 6;
    public const int WorkerLimit = 2;

    private readonly AntController[] workers = new AntController[EdgeCount];

    public HexTile Tile { get; private set; }
    public int AssignedCount { get; private set; }
    public bool IsRequested { get; private set; }
    public bool IsDigging { get; private set; }

    // Raised when IsRequested or IsDigging changes.
    public event Action StateChanged;

    public AntController WorkerAt(int edge) => workers[edge];

    private void Awake()
    {
        Tile = GetComponent<HexTile>();
        Tile.Excavated += OnExcavated;
    }

    public void SetRequested(bool value)
    {
        IsRequested = value;
        StateChanged?.Invoke();
    }

    public bool TryReserve(AntController ant, int edge)
    {
        if (!ant || !Tile.CanBeDug || edge < 0 || edge >= EdgeCount) return false;
        if (AssignedCount >= WorkerLimit || workers[edge] || Array.IndexOf(workers, ant) >= 0) return false;

        workers[edge] = ant;
        AssignedCount++;
        return true;
    }

    public void Release(AntController ant)
    {
        int edge = Array.IndexOf(workers, ant);
        if (edge < 0) return;

        workers[edge] = null;
        AssignedCount--;
        if (IsDigging && CountDiggingWorkers() == 0) SetDigging(false);
    }

    public void Dig(AntController ant, int edge, float amount)
    {
        if (!ant || workers[edge] != ant || ant.State != EAntState.Dig || amount <= 0f) return;

        if (!IsDigging)
        {
            SetDigging(true);
            SoundManager1.Instance.PlaySFX3D(
                "SFX_dig", ant.transform.position, randomPitch: 0.06f, maxDuration: 1.05f);
        }
        Tile.TakeDamage(amount);
    }

    public int CountDiggingWorkers()
    {
        int count = 0;
        foreach (var worker in workers)
            if (worker && worker.State == EAntState.Dig) count++;
        return count;
    }

    private void SetDigging(bool value)
    {
        IsDigging = value;
        StateChanged?.Invoke();
    }

    private void OnExcavated()
    {
        IsRequested = false;
        // CancelDig calls Release, which empties the worker's edge.
        foreach (var worker in workers)
            if (worker) worker.CancelDig();
    }
}
