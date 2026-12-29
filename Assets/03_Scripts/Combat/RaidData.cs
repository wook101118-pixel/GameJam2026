using System;
using UnityEngine;

// When raids come and who takes part.
[CreateAssetMenu(fileName = "RaidData", menuName = "DataBase/RaidData")]
public class RaidData : ScriptableObject
{
    [Serializable]
    public struct Wave
    {
        public Enemy enemyPrefab;
        [Min(1)]
        public int count;
    }

    [SerializeField, Min(0f), Tooltip("Seconds")]
    private float firstDelay = 180f;
    [SerializeField, Min(1f), Tooltip("Seconds")]
    private float interval = 120f;
    [SerializeField, Min(0f), Tooltip("The attack point is shown this many seconds before")]
    private float warningTime = 20f;
    [SerializeField, Tooltip("After the last one it repeats, with one more enemy each time")]
    private Wave[] waves;

    public float FirstDelay => firstDelay;
    public float Interval => interval;
    public float WarningTime => warningTime;

    public Wave WaveAt(int index)
    {
        int last = waves.Length - 1;
        if (index <= last) return waves[index];

        Wave wave = waves[last];
        wave.count += index - last;
        return wave;
    }
}
