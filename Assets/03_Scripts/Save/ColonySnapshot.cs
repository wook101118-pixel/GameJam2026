using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
internal sealed class ColonySnapshot
{
    [Serializable] public struct Point
    {
        public int q, r;
        public Point(HexCoord cell) { q = cell.Q; r = cell.R; }
        public HexCoord Cell => new HexCoord(q, r);
    }
    [Serializable] public struct Work { public Point point; public float damage; public bool requested; }
    [Serializable] public struct Stock { public ResourceType type; public int amount, max; }
    [Serializable] public struct Chamber { public Point point; public string kind; }
    [Serializable] public struct Brood { public Point point; public float paidTime; public bool attack, reinforce; }
    [Serializable] public struct Upgrade { public string kind; public int level; }
    [Serializable] public struct Ant
    {
        public string kind;
        public Vector3 position;
        public float hp, max;
        public int brood, squad, cargo;
        public ResourceType resource;
    }
    [Serializable] public struct Creature { public CellContent kind; public Vector3 position; public float hp; public bool raid, contracted, adult; }
    [Serializable] public struct Food { public Vector3 position; public ResourceType type; public int amount; }

    public int version, seed, radius, raid;
    public bool progressiveMap;
    public float queen, raidTime, zoom;
    public bool hasHarvested;
    public int emergencyEggs;
    public float emergencyElapsed;
    public Vector3 camera;
    public bool surface, gather;
    public List<Point> open = new();
    public List<Work> work = new();
    public List<Stock> stocks = new();
    public List<Chamber> buildings = new();
    public List<Brood> broods = new();
    public List<Ant> ants = new();
    public List<Creature> creatures = new();
    public List<Food> food = new();
    public List<Upgrade> upgrades = new();
    public List<CellContent> bosses = new();
}
