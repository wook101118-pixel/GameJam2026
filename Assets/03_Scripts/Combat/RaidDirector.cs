using UnityEngine;

// Sends growing waves of enemies from the far end of the tunnels to the queen.
public class RaidDirector : MonoBehaviour
{
    private const float SpawnSpread = 2f;

    [SerializeField]
    private RaidData data;
    [SerializeField]
    private UndergroundHexMap map;
    [SerializeField]
    private Queen queen;
    [SerializeField]
    private ContentLabel warningPrefab;

    private ContentLabel warning;
    private Vector3 attackPoint;

    public int RaidNumber { get; private set; } = 1;
    public float TimeLeft { get; private set; }
    public bool IsWarning => warning;
    public Vector3 AttackPoint => attackPoint;
    public event System.Action<string> Alert;
    public event System.Action CountdownChanged;

    private void Awake() => TimeLeft = data.FirstDelay;

    internal void RestoreRaid(int number, float seconds)
    {
        RaidNumber = number;
        TimeLeft = seconds;
        CountdownChanged?.Invoke();
    }

    private void Update()
    {
        if (!queen) return;

        int previous = Mathf.CeilToInt(TimeLeft);
        bool warned = IsWarning;
        TimeLeft -= Time.deltaTime;
        if (!warning && TimeLeft <= data.WarningTime) Warn();
        bool arrived = TimeLeft <= 0f;
        if (arrived) Attack();
        if (arrived || warned != IsWarning || previous != Mathf.CeilToInt(TimeLeft))
        {
            if (warning) warning.Show($"!! 습격 {Mathf.CeilToInt(TimeLeft)}초", Color.red);
            CountdownChanged?.Invoke();
        }
    }

    private void Warn()
    {
        attackPoint = map.CellToWorld(map.FindFarthestOpenCell());
        warning = Instantiate(warningPrefab, attackPoint, Quaternion.identity);
        if (Camera.main && Camera.main.TryGetComponent(out CameraController cameraControl))
            cameraControl.PreviewRaid(attackPoint);
        Alert?.Invoke($"{RaidNumber}차 습격까지 {Mathf.CeilToInt(TimeLeft)}초! 표시된 입구를 방어하세요");
    }

    private void Attack()
    {
        RaidData.Wave wave = data.WaveAt(RaidNumber - 1);
        for (int i = 0; i < wave.count; i++)
        {
            Vector2 offset = Random.insideUnitCircle * SpawnSpread;
            Vector3 point = attackPoint + new Vector3(offset.x, 0f, offset.y);
            Instantiate(wave.enemyPrefab, point, Quaternion.identity).JoinRaid();
        }

        Alert?.Invoke($"{RaidNumber}차 습격 시작!");
        Destroy(warning.gameObject);
        warning  = null;
        TimeLeft = data.Interval;
        RaidNumber++;
    }
}
