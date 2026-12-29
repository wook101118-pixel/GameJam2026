using System;
using System.Collections.Generic;

// What the whole colony shares: defeated bosses, upgrades, symbionts and messages to the player.
public class Colony : Singleton<Colony>
{
    private const float StrengthPerLevel = 0.25f;

    private readonly HashSet<CellContent> defeatedBosses = new HashSet<CellContent>();
    private readonly List<Symbiont> symbionts = new List<Symbiont>();
    private readonly Dictionary<AntData, int> levels = new Dictionary<AntData, int>();

    public float DigMultiplier { get; private set; } = 1f;

    public event Action BossDefeated;
    public event Action<Symbiont> SymbiontFound;
    public event Action<string> Announced;

    public void Announce(string message) => Announced?.Invoke(message);

    public bool IsBossDefeated(CellContent boss) => defeatedBosses.Contains(boss);

    public void ReportBossDefeated(CellContent boss, string displayName)
    {
        if (!defeatedBosses.Add(boss)) return;
        Announce($"{displayName} 처치!");
        BossDefeated?.Invoke();
    }

    public void ReportSymbiontFound(Symbiont symbiont)
    {
        symbionts.Add(symbiont);
        SymbiontFound?.Invoke(symbiont);
    }

    public bool HasSymbiontIn(UndergroundHexMap map, HexCoord cell) =>
        symbionts.Exists(symbiont => symbiont && map.WorldToCell(symbiont.transform.position) == cell);

    public void MultiplyDigPower(float multiplier) => DigMultiplier *= multiplier;

    public int LevelOf(AntData kind) => levels.TryGetValue(kind, out int level) ? level : 0;
    internal void RestoreLevel(AntData kind, int level) => levels[kind] = level;
    public float StrengthOf(AntData kind) => 1f + LevelOf(kind) * StrengthPerLevel;
    public int UpgradeCostOf(AntData kind) => kind.UpgradeCost * (LevelOf(kind) + 1);

    // Only ants that hatch later are stronger.
    public bool TryUpgrade(AntData kind)
    {
        if (!ResourceManager.Instance.UseResource(ResourceType.Protein, UpgradeCostOf(kind)))
        {
            Announce("단백질이 부족합니다");
            return false;
        }

        levels[kind] = LevelOf(kind) + 1;
        Announce($"이제 더 강한 {kind.DisplayName} 부화");
        return true;
    }
}
