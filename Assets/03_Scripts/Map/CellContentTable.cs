using System;
using UnityEngine;

// What each kind of content is called, and what the player gets for digging it out.
[CreateAssetMenu(fileName = "CellContentTable", menuName = "DataBase/CellContentTable")]
public class CellContentTable : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public CellContent content;
        public string displayName;
        public Color color = Color.white;
        public Sprite entranceIcon;

        [Header("Appears when the tile is dug out")]
        public GameObject spawnPrefab;
        [Tooltip("Cannot be dug until this boss is defeated. Open = Not sealed")]
        public CellContent unlockedBy = CellContent.Open;

        [Header("Reward, on top of the excavated soil")]
        public ResourceType rewardType;
        [Min(0), Tooltip("0 = No reward")]
        public int rewardAmount;
    }

    [SerializeField]
    private Entry[] entries = Array.Empty<Entry>();

    public bool TryGet(CellContent content, out Entry entry)
    {
        entry = Array.Find(entries, e => e.content == content);
        return entry != null;
    }
}
