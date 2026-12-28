using NUnit.Framework;

public class HexCoordTests
{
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
