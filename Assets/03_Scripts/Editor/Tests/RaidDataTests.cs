using NUnit.Framework;
using UnityEditor;

public class RaidDataTests
{
    [Test]
    public void WavesAfterTheLast_KeepGrowing()
    {
        var data = AssetDatabase.LoadAssetAtPath<RaidData>("Assets/01_Resources/DataBase/RaidData.asset");

        int previous = data.WaveAt(100).count;
        Assert.IsNotNull(data.WaveAt(0).enemyPrefab);
        Assert.AreEqual(previous + 1, data.WaveAt(101).count);
        Assert.AreEqual(data.WaveAt(100).enemyPrefab, data.WaveAt(101).enemyPrefab);
    }
}
