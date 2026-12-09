using Breakables;
using Currencies;
using GameEvents;
using Skills;

// 씬이 바뀌어도 유지되는 플레이어 진행 데이터 (재화, 익힌 스킬, 파괴 기록)
public class PlayerProgress
{
    public CurrencyContainer Currency { get; } = new CurrencyContainer();
    public SkillContainer Skills { get; } = new SkillContainer();
    public BreakRecord Breaks { get; }

    /// <summary>파괴 기록이 구독할 이벤트 매니저를 받아 만든다.</summary>
    /// <param name="events">전역 이벤트 매니저</param>
    public PlayerProgress(EventManager events)
    {
        Breaks = new BreakRecord(events);
    }
}
