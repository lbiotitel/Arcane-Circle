using Currencies;
using Skills;

// 씬이 바뀌어도 유지되는 플레이어 진행 데이터 (재화, 익힌 스킬)
public class PlayerProgress
{
    public CurrencyContainer Currency { get; } = new CurrencyContainer();
    public SkillContainer Skills { get; } = new SkillContainer();
}
