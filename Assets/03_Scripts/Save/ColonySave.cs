using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Snapshot = ColonySnapshot;

// Kept across the title -> game transition so prefab references survive in builds.
public sealed class ColonySave : MonoBehaviour
{
    public AntData[] kinds;
    public CellContentTable contents;
    public FoodPile pile;
    public const string GameScene = "DevScene(UnderGroundMap)";
    public const string TutorialScene = "DevScene(Tutorial)";
    public const string TitleScene = "TitleScene";
    private static ColonySave active;
    private static bool startingAfterTutorial;
    public static ColonySave Current => active;
    internal static ColonySnapshot Resume { get; private set; }
    internal static bool Restoring => Resume != null;
    private UndergroundHexMap map;
    private RTSController rts;
    private ChamberBuilder builder;
    private Queen queen;
    private RaidDirector raids;
    private bool playing;
    private bool manualOnly;
    public bool MenuOpen { get; set; }
    private float nextSave;
    private string filePath;
    private static string DefaultPath => Path.Combine(Application.persistentDataPath, "colony.json");
    private string FilePath => filePath ??= DefaultPath;
    private static bool SaveExists(string path) => File.Exists(path) || File.Exists(path + ".bak");
    public bool HasSave => SaveExists(FilePath);
    public static bool IsTutorialReplay => active ? active.HasSave : SaveExists(DefaultPath);

    public bool ClearProgress()
    {
        if (active || SceneManager.GetActiveScene().name != TitleScene) return false;
        try
        {
            File.Delete(FilePath + ".tmp");
            File.Delete(FilePath + ".bak");
            File.Delete(FilePath);
            Resume = null;
            return !HasSave;
        }
        catch (Exception e)
        {
            Debug.LogWarning("진행도 초기화 실패 " + e.Message);
            return false;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() { active = null; Resume = null; startingAfterTutorial = false; }

    private Snapshot Read(string path)
    {
        if (!File.Exists(path)) return null;
        try
        {
            var s = JsonUtility.FromJson<Snapshot>(File.ReadAllText(path));
            if (s == null || s.version != 1 || s.queen <= 0 || s.radius < 2 ||
                s.open == null || s.open.Count == 0 || s.stocks == null || s.stocks.Count == 0 ||
                s.broods == null || s.broods.Count == 0 || s.ants == null ||
                s.work == null || s.buildings == null || s.creatures == null || s.food == null ||
                s.bosses == null || s.upgrades == null || s.zoom <= 0 ||
                s.ants.Any(a => !kinds.Any(k => k.name == a.kind) || a.brood >= s.broods.Count ||
                    a.squad >= SquadRoster.SlotCount || a.hp <= 0 || a.max <= 0)) return null;
            return s;
        }
        catch (Exception e) { Debug.LogWarning("저장 파일 읽기 실패 " + e.Message); return null; }
    }

    public bool Begin()
    {
        if (active) return false;
        Resume = Read(FilePath) ?? Read(FilePath + ".bak");
        if (HasSave && Resume == null) return false;
        KeepSession();
        SceneManager.LoadSceneAsync(GameScene);
        return true;
    }

    public bool BeginTutorial()
    {
        if (active) return false;
        Resume = null;
        KeepSession();
        SceneManager.LoadSceneAsync(TutorialScene);
        return true;
    }

    public static void FinishTutorial()
    {
        // Replaying a lesson must leave the real colony untouched.
        if (IsTutorialReplay)
        {
            if (active) active.ReturnToTitle();
            else SceneManager.LoadScene(TitleScene);
            return;
        }

        startingAfterTutorial = !active;
        Time.timeScale = 1f;
        SceneManager.LoadSceneAsync(GameScene);
    }

    private void Awake()
    {
        // A tutorial launched directly in the editor has no title session.
        // Adopt the main map's save component before its sceneLoaded callback.
        if (!startingAfterTutorial || gameObject.scene.name != GameScene) return;
        startingAfterTutorial = false;
        KeepSession();
    }

    private void KeepSession()
    {
        active = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += Loaded;
        Time.timeScale = 1;
    }

    // A direct scene launch has no title session. Don't overwrite a real save
    // during editor tests unless the player explicitly saves or loads.
    public static ColonySave ForGame(ColonySave fallback)
    {
        if (active) return active;
        fallback.manualOnly = true;
        fallback.Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        return fallback;
    }

    public bool ReloadLast()
    {
        var snapshot = Read(FilePath) ?? Read(FilePath + ".bak");
        if (!playing || snapshot == null || snapshot.radius != map.BoundaryDistance) return false;
        if (!active) KeepSession();
        playing = false;
        MenuOpen = false;
        Resume = snapshot;
        Time.timeScale = 1;
        SceneManager.LoadSceneAsync(GameScene);
        return true;
    }

    public static void Restart()
    {
        Resume = null;
        if (!active) return;
        active.playing = false;
        active.MenuOpen = false;
    }

    public static void FinishGame()
    {
        // The persistent title session must not save over the colony from the ending.
        if (!active) return;
        active.playing = false;
        SceneManager.sceneLoaded -= active.Loaded;
        Destroy(active.gameObject);
        ResetSession();
    }

    private void Loaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != GameScene) return;
        map = FindAnyObjectByType<UndergroundHexMap>();
        rts = FindAnyObjectByType<RTSController>();
        builder = rts.GetComponent<ChamberBuilder>();
        queen = FindAnyObjectByType<Queen>();
        raids = FindAnyObjectByType<RaidDirector>();
        if (Resume != null)
        {
            if (Resume.radius != map.BoundaryDistance)
            {
                Debug.LogWarning("저장된 맵 크기가 다릅니다. 기존 파일을 보존합니다.");
                ReturnToTitle();
                return;
            }
            try { Restore(Resume); }
            catch (Exception e)
            {
                Debug.LogWarning("저장본 복원 실패. 기존 파일을 보존합니다. " + e.Message);
                ReturnToTitle();
                return;
            }
        }
        nextSave = Time.unscaledTime + 30f;
        playing = true;
    }

    private void LateUpdate()
    {
        if (!playing) return;
        if (Resume != null)
        {
            var cam = Camera.main;
            cam.GetComponent<CameraController>().SetSurface(Resume.surface);
            cam.transform.position = Resume.camera;
            cam.orthographicSize = Resume.zoom;
            Resume = null;
        }
        if (MenuOpen) return;
        bool leave = GameKeys.Pressed(GameKeys.Action.Title);
        bool manual = GameKeys.Pressed(GameKeys.Action.Save);
        if (!queen || !queen.Health.IsAlive)
        {
            if (leave) ReturnToTitle();
            return;
        }
        if (!leave && !manual && (manualOnly || Time.unscaledTime < nextSave)) return;
        nextSave = Time.unscaledTime + 30f;
        if (!Save()) Colony.Instance.Announce("저장 실패 · 저장 공간을 확인하세요");
        else if (leave) ReturnToTitle();
        else if (manual) Colony.Instance.Announce("저장 완료");
    }

    public void ReturnToTitle()
    {
        playing = false;
        SceneManager.sceneLoaded -= Loaded;
        ResetSession();
        Time.timeScale = 1;
        SceneManager.LoadScene(TitleScene);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= Loaded;
        if (active == this) ResetSession();
    }

    private void OnApplicationPause(bool paused) { if (paused && playing && !manualOnly && !MenuOpen) Save(); }
    private void OnApplicationQuit() { if (playing && !manualOnly && !MenuOpen) Save(); }

    public bool Save()
    {
        if (!playing || Restoring || !queen || !queen.Health.IsAlive || !map || !rts) return false;
        try
        {
            var json = JsonUtility.ToJson(Capture(), true);
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, json);
            if (!File.Exists(FilePath)) File.Move(temp, FilePath);
            else File.Replace(temp, FilePath, Read(FilePath) != null ? FilePath + ".bak" : null);
            nextSave = Time.unscaledTime + 30f;
            return true;
        }
        catch (Exception e) { Debug.LogWarning("저장 실패 " + e.Message); return false; }
    }

    private Snapshot Capture()
    {
        var s = new Snapshot
        {
            version = 1, seed = map.Seed, radius = map.BoundaryDistance, queen = queen.Health.Current,
            progressiveMap = map.ProgressiveMap,
            camera = Camera.main.transform.position, zoom = Camera.main.orthographicSize,
            surface = Camera.main.GetComponent<CameraController>().IsSurface,
            gather = rts.GetComponent<FoodTaskManager>().SurfaceGather
        };
        if (raids) { s.raid = raids.RaidNumber; s.raidTime = raids.TimeLeft; }
        queen.GetComponent<EmergencyHatching>()?.Capture(s);
        foreach (var cell in map.OpenCells) s.open.Add(new Snapshot.Point(cell));
        foreach (var (cell, content) in map.Tiles)
        {
            if (!content || !content.isActiveAndEnabled) continue;
            var tile = content.GetComponent<HexTile>();
            bool requested = tile.GetComponent<DigSite>().IsRequested;
            if (requested || tile.DugRatio > 0)
                s.work.Add(new Snapshot.Work { point = new Snapshot.Point(cell), requested = requested,
                    damage = tile.Data.MaxDurability - tile.Durability });
        }

        var rm = ResourceManager.Instance;
        foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
            s.stocks.Add(new Snapshot.Stock { type = type, amount = rm.GetResource(type), max = rm.GetMaxResource(type) });
        foreach (var (cell, kind) in builder.BuiltKinds)
            s.buildings.Add(new Snapshot.Chamber { point = new Snapshot.Point(cell), kind = kind.name });
        foreach (var kind in kinds)
            s.upgrades.Add(new Snapshot.Upgrade { kind = kind.name, level = Colony.Instance.LevelOf(kind) });
        foreach (CellContent c in Enum.GetValues(typeof(CellContent)))
            if (Colony.Instance.IsBossDefeated(c)) s.bosses.Add(c);

        var homes = new Dictionary<UnitController, int>();
        foreach (var brood in FindObjectsByType<BroodChamber>())
        {
            foreach (var child in brood.Children) if (child) homes[child] = s.broods.Count;
            s.broods.Add(new Snapshot.Brood { point = new Snapshot.Point(map.WorldToCell(brood.transform.position)),
                paidTime = brood.PaidTime, attack = brood.Group?.AttackEnabled ?? true,
                reinforce = brood.Group?.Reinforce ?? true });
        }
        foreach (var unit in rts.UnitList)
        {
            if (!unit || !unit.Health.IsAlive) continue;
            var ant = new Snapshot.Ant { kind = unit.Kind.name, position = unit.transform.position,
                hp = unit.Health.Current, max = unit.Health.Max, squad = -1,
                brood = homes.TryGetValue(unit, out int index) ? index : -1 };
            for (int i = 0; i < SquadRoster.SlotCount; i++)
                if (rts.Squads[i].Contains(unit)) ant.squad = i;
            if (unit.TryGetComponent<AntCarrier>(out var carrier) && carrier.IsHolding)
            {
                ant.resource = carrier.CargoType;
                ant.cargo = carrier.ReservedAmount;
            }
            s.ants.Add(ant);
        }
        foreach (var enemy in FindObjectsByType<Enemy>())
        {
            var hp = enemy.GetComponent<Health>();
            if (hp.IsAlive) s.creatures.Add(new Snapshot.Creature { kind = enemy.Data.Content,
                position = hp.GroundPosition, hp = hp.Current, adult = enemy.IsAdult,
                raid = float.IsPositiveInfinity(enemy.GetComponent<Fighter>().SightRange) });
        }
        foreach (var friend in Symbiont.Active)
        {
            var cell = map.WorldToCell(friend.transform.position);
            if (map.Tiles.TryGetValue(cell, out var tile))
                s.creatures.Add(new Snapshot.Creature { kind = tile.Content, position = friend.transform.position, contracted = friend.IsContracted });
        }
        foreach (var food in FoodPile.Active)
            if (food.Amount > 0) s.food.Add(new Snapshot.Food { type = food.Type, amount = food.Amount, position = food.transform.position });
        return s;
    }

    private void Restore(Snapshot s)
    {
        var rm = ResourceManager.Instance;
        foreach (var stock in s.stocks)
        {
            rm.SetMaxResource(stock.type, stock.max);
            rm.UseResource(stock.type, rm.GetResource(stock.type));
            rm.AddResource(stock.type, stock.amount);
        }
        queen.Health.RestoreHealth(s.queen);
        queen.GetComponent<EmergencyHatching>()?.Restore(s);
        if (raids && s.raid > 0) raids.RestoreRaid(s.raid, s.raidTime);
        foreach (var boss in s.bosses) Colony.Instance.ReportBossDefeated(boss, boss.ToString());
        foreach (var upgrade in s.upgrades)
            Colony.Instance.RestoreLevel(kinds.First(k => k.name == upgrade.kind), upgrade.level);
        foreach (var building in s.buildings)
            builder.Build(builder.Choices.First(k => k.name == building.kind), building.point.Cell);
        var broods = FindObjectsByType<BroodChamber>().ToDictionary(x => map.WorldToCell(x.transform.position));
        foreach (var state in s.broods)
        {
            var home = broods[state.point.Cell];
            home.RestoreHatch(state.paidTime);
            if (home.Group == null) continue;
            home.Group.Reinforce = state.reinforce;
            home.Group.SetAttack(state.attack);
        }
        foreach (var ant in s.ants)
        {
            var kind = kinds.First(k => k.name == ant.kind);
            var unit = Instantiate(kind.UnitPrefab, ant.position, Quaternion.identity);
            unit.Strengthen(ant.max / kind.Combat.maxHealth);
            unit.Health.RestoreHealth(ant.hp);
            rts.AddUnit(unit);
            if (ant.brood >= 0) broods[s.broods[ant.brood].point.Cell].Track(unit);
            else if (unit is SoldierController soldier) builder.JoinReserve(soldier);
            if (ant.squad >= 0) rts.Squads.Save(ant.squad, new HashSet<UnitController> { unit });
            if (ant.cargo > 0) unit.GetComponent<AntCarrier>().RestoreCargo(ant.resource, ant.cargo);
        }
        rts.Squads.Deselect();
        rts.GetComponent<FoodTaskManager>().SetSurfaceGather(s.gather);
        foreach (var creature in s.creatures)
        {
            if (!contents.TryGet(creature.kind, out var entry) || !entry.spawnPrefab) continue;
            var obj = Instantiate(entry.spawnPrefab, creature.position, Quaternion.identity);
            if (obj.TryGetComponent<Enemy>(out var enemy))
            {
                if (creature.adult) enemy.MakeAdult();
                enemy.GetComponent<Health>().RestoreHealth(creature.hp);
                if (creature.raid) enemy.JoinRaid();
            }
            else if (creature.contracted) obj.GetComponent<Symbiont>().RestoreContract();
        }
        foreach (var food in s.food) pile.Drop(food.type, food.amount, food.position);
        var digging = rts.GetComponent<AntTaskManager>();
        foreach (var work in s.work)
        {
            if (!map.Tiles.TryGetValue(work.point.Cell, out var site) || !site.isActiveAndEnabled) continue;
            var tile = site.GetComponent<HexTile>();
            if (work.damage > 0 && work.damage < tile.Durability) tile.TakeDamage(work.damage);
            if (work.requested) digging.RequestDig(tile);
        }
    }
}
