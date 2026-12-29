using System;
using System.Collections.Generic;
using UnityEngine;

// A cell on the hexagon grid in axial coordinates. The queen is at (0, 0).
public readonly struct HexCoord : IEquatable<HexCoord>
{
    public const int DirectionCount = 6;

    // Each direction is the next edge around the cell.
    private static readonly HexCoord[] Directions =
    {
        new HexCoord(1, 0),  new HexCoord(0, 1),  new HexCoord(-1, 1),
        new HexCoord(-1, 0), new HexCoord(0, -1), new HexCoord(1, -1)
    };

    public readonly int Q;
    public readonly int R;

    public HexCoord(int q, int r)
    {
        Q = q;
        R = r;
    }

    // Steps from the queen, crossing one edge at a time.
    public int DistanceFromCenter => Mathf.Max(Mathf.Abs(Q), Mathf.Abs(R), Mathf.Abs(Q + R));

    public int DistanceTo(HexCoord other) => new HexCoord(other.Q - Q, other.R - R).DistanceFromCenter;

    // Any number works: 6 is the same as 0, and -1 the same as 5.
    public static HexCoord Direction(int index)
    {
        int wrapped = (index % DirectionCount + DirectionCount) % DirectionCount;
        return Directions[wrapped];
    }

    // The cell that contains a point given in cell units.
    public static HexCoord Round(float q, float r)
    {
        int roundedQ = Mathf.RoundToInt(q);
        int roundedR = Mathf.RoundToInt(r);
        int roundedS = Mathf.RoundToInt(-q - r);

        // Q + R + S must be 0, so the value that was rounded the most is corrected.
        float errorQ = Mathf.Abs(roundedQ - q);
        float errorR = Mathf.Abs(roundedR - r);
        float errorS = Mathf.Abs(roundedS + q + r);
        if (errorQ > errorR && errorQ > errorS) roundedQ = -roundedR - roundedS;
        else if (errorR > errorS)               roundedR = -roundedQ - roundedS;

        return new HexCoord(roundedQ, roundedR);
    }

    public HexCoord Neighbor(int direction) => this + Direction(direction);

    // All cells at one distance, starting at the end of direction 0 and going around.
    public static IEnumerable<HexCoord> Ring(int distance)
    {
        if (distance == 0)
        {
            yield return new HexCoord(0, 0);
            yield break;
        }

        for (int side = 0; side < DirectionCount; side++)
        {
            HexCoord corner   = Direction(side) * distance;
            HexCoord nextStep = Direction(side + 2);
            for (int i = 0; i < distance; i++)
                yield return corner + nextStep * i;
        }
    }

    public static HexCoord operator +(HexCoord a, HexCoord b) => new HexCoord(a.Q + b.Q, a.R + b.R);
    public static HexCoord operator *(HexCoord a, int scale)  => new HexCoord(a.Q * scale, a.R * scale);
    public static bool operator ==(HexCoord a, HexCoord b)    => a.Equals(b);
    public static bool operator !=(HexCoord a, HexCoord b)    => !a.Equals(b);

    public bool Equals(HexCoord other)      => Q == other.Q && R == other.R;
    public override bool Equals(object obj) => obj is HexCoord other && Equals(other);
    public override int GetHashCode()       => Q * 397 ^ R;
    public override string ToString()       => $"({Q}, {R})";
}
