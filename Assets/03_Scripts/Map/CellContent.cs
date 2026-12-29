// What a map cell holds before the player digs it out.
// Assets store these numbers, so add new entries without changing old ones.
public enum CellContent
{
    Open     = 0, // Start area, already dug out
    Soil     = 1,
    Boundary = 2, // Edge of the map, cannot be dug

    FirstMushroom = 10,
    Mushroom      = 11,

    SoilBeetle     = 20, // 흙빛풍뎅이
    HuntingSpider  = 21, // 굴사냥거미
    TermiteRaider  = 22, // 흰개미 돌격병
    Trilobite      = 23, // 삼엽충
    MoleCricket    = 24, // 땅강아지

    RootAphid      = 30, // 뿌리진딧물
    // 31 is retired. Old saves may still contain this ID.
    DiggerWorm     = 32, // 흙손지렁이
    ThornBeetle    = 33, // 가시등딱정벌레

    GiantCentipede = 40, // 붉은턱 거대 지네
    CaveSpider     = 41, // 실바늘 동굴거미
    ArmoredBeetle  = 42  // 철갑 장수풍뎅이
}
