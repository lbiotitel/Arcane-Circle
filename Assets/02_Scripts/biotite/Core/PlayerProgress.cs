using Currencies;
using Items;
using Skills;

// 씬이 바뀌어도 유지되는 플레이어 진행 데이터 (재화, 익힌 스킬, 전리품 보관함, 이번 판 기록)
public class PlayerProgress
{
    public CurrencyContainer Currency { get; } = new CurrencyContainer();
    public SkillContainer Skills { get; } = new SkillContainer();
    public LootContainer Loot { get; } = new LootContainer();   // 정산된 전리품 보관함
    public BattleRun Run { get; } = new BattleRun();            // 이번 판에서 모은 것, 정산하면 Loot로 옮긴다
}
