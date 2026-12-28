using NUnit.Framework;
using UnityEditor;

// Catches content that was added to the enum but not filled in the table.
public class CellContentTableTests
{
    private CellContentTable table;

    [SetUp]
    public void LoadTable()
    {
        table = AssetDatabase.LoadAssetAtPath<CellContentTable>("Assets/01_Resources/DataBase/CellContentTable.asset");
    }

    [TestCase(CellContent.SoilBeetle)]
    [TestCase(CellContent.HuntingSpider)]
    [TestCase(CellContent.TermiteRaider)]
    [TestCase(CellContent.GiantCentipede)]
    [TestCase(CellContent.CaveSpider)]
    [TestCase(CellContent.ArmoredBeetle)]
    public void EnemyCell_SpawnsAnEnemy(CellContent content)
    {
        Assert.IsTrue(table.TryGet(content, out var entry));
        Assert.IsNotNull(entry.spawnPrefab);
        Assert.IsNotNull(entry.spawnPrefab.GetComponent<Enemy>());
    }

    [TestCase(CellContent.RootAphid)]
    [TestCase(CellContent.LanternLarva)]
    [TestCase(CellContent.DiggerWorm)]
    [TestCase(CellContent.ThornBeetle)]
    public void SymbiontCell_SpawnsASymbiontWithAnEffect(CellContent content)
    {
        Assert.IsTrue(table.TryGet(content, out var entry));
        Assert.IsNotNull(entry.spawnPrefab);
        Assert.IsNotNull(entry.spawnPrefab.GetComponent<Symbiont>());
        Assert.IsNotNull(entry.spawnPrefab.GetComponent<SymbiontEffect>());
    }

    [TestCase(CellContent.GiantCentipede, CellContent.Open)]
    [TestCase(CellContent.CaveSpider, CellContent.GiantCentipede)]
    [TestCase(CellContent.ArmoredBeetle, CellContent.CaveSpider)]
    public void Boss_IsUnlockedByThePreviousBoss(CellContent boss, CellContent previous)
    {
        Assert.IsTrue(table.TryGet(boss, out var entry));
        Assert.AreEqual(previous, entry.unlockedBy);
    }
}
