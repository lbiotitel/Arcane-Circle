using Currencies;
using Enemies;
using GameEvents;
using Items;
using Maps;
using RunSystem;
using Skills;

// 씬이 바뀌어도 유지되는 플레이어 진행 데이터 (재화, 익힌 스킬, 전리품 보관함, 이번 판 기록, 몬스터 도감, 던전 클리어 기록)
public class PlayerProgress
{
    public CurrencyContainer Currency { get; } = new CurrencyContainer();
    public SkillContainer Skills { get; } = new SkillContainer();
    public LootContainer Loot { get; } = new LootContainer();   // 정산된 전리품 보관함
    public BattleRun Run { get; } = new BattleRun();            // 이번 판에서 모은 것, 정산하면 Loot로 옮긴다
    public BestiaryRecord Bestiary { get; }                     // 스폰되어 본 몬스터 기록
    public DungeonRecord Dungeons { get; } = new DungeonRecord();   // 보스를 잡아 클리어한 던전
    public DungeonData SelectedDungeon { get; set; }            // 던전 지도에서 고른 이번 판 던전
    public EFaction? SelectedFaction { get; set; }              // 종족 선택 화면에서 고른 이번 판 종족, 없으면 러너 씬의 시험용 종족

    /// <summary>이벤트를 구독하는 하위 기록까지 만든다.</summary>
    /// <param name="events">도감 기록이 구독할 이벤트 매니저, 테스트처럼 없으면 null</param>
    public PlayerProgress(EventManager events = null)
    {
        Bestiary = new BestiaryRecord(events);
    }

    /// <summary>전투에서 번 재화를 지갑에 넣고 이번 판 기록에도 더한다.</summary>
    /// <param name="type">재화 종류</param>
    /// <param name="amount">번 양</param>
    public void EarnInBattle(ECurrencyType type, double amount)
    {
        Currency.Add(type, amount);
        Run.Earn(type, amount);
    }
}
