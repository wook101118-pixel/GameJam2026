using NUnit.Framework;

public class HexCoordTests
{
    [Test]
    public void DistanceTo_CountsSteps()
    {
        var cell = new HexCoord(2, -3);
        Assert.AreEqual(0, cell.DistanceTo(cell));
        Assert.AreEqual(3, new HexCoord(0, 0).DistanceTo(cell));
        for (int direction = 0; direction < HexCoord.DirectionCount; direction++)
            Assert.AreEqual(1, cell.DistanceTo(cell.Neighbor(direction)));
    }

    [Test]
    public void Round_FindsTheCellAroundAPoint()
    {
        for (int distance = 0; distance <= 10; distance++)
            foreach (var cell in HexCoord.Ring(distance))
            {
                Assert.AreEqual(cell, HexCoord.Round(cell.Q, cell.R));
                Assert.AreEqual(cell, HexCoord.Round(cell.Q + 0.3f, cell.R - 0.15f));
            }
    }
}
