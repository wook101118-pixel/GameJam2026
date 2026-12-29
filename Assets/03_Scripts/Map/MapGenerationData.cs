using System;
using System.Collections.Generic;
using UnityEngine;

// The rules MapGenerator follows. All distances are counted from the queen.
[CreateAssetMenu(fileName = "MapGenerationData", menuName = "DataBase/MapGenerationData")]
public class MapGenerationData : ScriptableObject
{
    // Content that every map has, at a fixed distance from the queen.
    [Serializable]
    public class Reservation
    {
        public CellContent content;
        [Min(1)]
        public int distance;
        [Tooltip("Turns away from the first mushroom's direction. The seed decides which way is positive.")]
        public int turns;
        [Tooltip("Keep the straight line from the queen to this cell free of random content")]
        public bool clearPath;

        public Reservation(CellContent content, int distance, int turns, bool clearPath = false)
        {
            this.content   = content;
            this.distance  = distance;
            this.turns     = turns;
            this.clearPath = clearPath;
        }
    }

    [Serializable]
    public class EnemyZone
    {
        [Min(1)]
        public int fromDistance;
        public CellContent enemy;

        public EnemyZone(int fromDistance, CellContent enemy)
        {
            this.fromDistance = fromDistance;
            this.enemy        = enemy;
        }
    }

    [Header("Distances")]
    [SerializeField, Min(0)]
    private int openRadius = 1;
    [SerializeField, Min(0), Tooltip("No room cell or automatic entrance may enter this radius around the queen.")]
    private int roomExclusionRadius = 3;
    [SerializeField, Min(1), Tooltip("Random content is only placed beyond this distance")]
    private int soilRadius = 4;
    [SerializeField, Min(2)]
    private int boundaryDistance = 10;

    [Header("Fixed content")]
    [SerializeField]
    private Reservation[] reservations =
    {
        new Reservation(CellContent.FirstMushroom,  4,  0),
        new Reservation(CellContent.SoilBeetle,     4,  1),
        new Reservation(CellContent.RootAphid,      4, -1),
        // Keep this small room and its approach in place for seed-based saves.
        new Reservation(CellContent.Mushroom,       6,  0, true),
        new Reservation(CellContent.GiantCentipede, 6,  2, true),
        new Reservation(CellContent.DiggerWorm,     7,  1),
        new Reservation(CellContent.CaveSpider,     8,  3, true),
        new Reservation(CellContent.ThornBeetle,    8, -1),
        new Reservation(CellContent.ArmoredBeetle,  9,  4, true)
    };

    [Header("Random content, dealt from a shuffled bag")]
    [SerializeField, Min(0)]
    private int soilPerBag = 5;
    [SerializeField, Min(0)]
    private int mushroomsPerBag = 2;
    [SerializeField, Min(0)]
    private int enemiesPerBag = 3;
    [SerializeField, Tooltip("Sorted from near to far")]
    private EnemyZone[] enemyZones =
    {
        new EnemyZone(5, CellContent.SoilBeetle),
        new EnemyZone(7, CellContent.HuntingSpider),
        new EnemyZone(9, CellContent.TermiteRaider)
    };

    public int OpenRadius       => openRadius;
    public int RoomExclusionRadius => Math.Max(openRadius, roomExclusionRadius);
    public int SoilRadius       => soilRadius;
    public int BoundaryDistance => boundaryDistance;

    public bool Progressive { get; private set; }
    public const int FirstHostileRing = 8;

    internal MapGenerationData WithBoundary(int distance, bool progressive = false)
    {
        var copy = Instantiate(this);
        copy.boundaryDistance = distance;
        if (!progressive || distance < 24) return copy;

        copy.Progressive = true;
        copy.enemyZones = new[]
        {
            new EnemyZone(5, CellContent.Trilobite),
            new EnemyZone(FirstHostileRing, CellContent.SoilBeetle),
            new EnemyZone(13, CellContent.HuntingSpider),
            new EnemyZone(16, CellContent.MoleCricket),
            new EnemyZone(19, CellContent.TermiteRaider)
        };
        foreach (var room in copy.reservations)
        {
            switch (room.content)
            {
                case CellContent.SoilBeetle: room.content = CellContent.Trilobite; break;
                case CellContent.GiantCentipede: room.distance = 11; break;
                case CellContent.CaveSpider: room.distance = 17; break;
                case CellContent.ArmoredBeetle: room.distance = 23; break;
            }
        }
        return copy;
    }
    public int SoilPerBag       => soilPerBag;
    public int MushroomsPerBag  => mushroomsPerBag;
    public int EnemiesPerBag    => enemiesPerBag;
    public IReadOnlyList<Reservation> Reservations => reservations;

    public CellContent EnemyAt(int distance)
    {
        CellContent enemy = enemyZones[0].enemy;
        foreach (var zone in enemyZones)
            if (distance >= zone.fromDistance) enemy = zone.enemy;
        return enemy;
    }
}
