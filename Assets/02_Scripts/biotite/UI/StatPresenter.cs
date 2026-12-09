using System;
using Stats;

// 스탯 컨테이너와 StatGUI를 잇는다: 스탯 변경 → 표시 값 갱신
public class StatPresenter : IDisposable
{
    private readonly StatContainer stats;
    private readonly StatGUI view;

    /// <summary>모든 스탯 값을 뷰에 넣고 변경을 구독한다.</summary>
    /// <param name="stats">표시할 스탯 컨테이너</param>
    /// <param name="view">스탯을 그리는 뷰</param>
    public StatPresenter(StatContainer stats, StatGUI view)
    {
        this.stats = stats;
        this.view = view;
        foreach (EStatType type in Enum.GetValues(typeof(EStatType)))
        {
            if (type != EStatType.None)
            {
                view.SetStat(type, stats.GetValue(type));
            }
        }
        stats.OnStatChanged += HandleStatChanged;
    }

    /// <summary>스탯 변경 구독을 해제한다.</summary>
    public void Dispose()
    {
        stats.OnStatChanged -= HandleStatChanged;
    }

    /// <summary>바뀐 스탯 값을 뷰에 넣는다.</summary>
    /// <param name="type">바뀐 스탯 종류</param>
    /// <param name="oldValue">이전 값</param>
    /// <param name="newValue">새 값</param>
    private void HandleStatChanged(EStatType type, double oldValue, double newValue)
    {
        view.SetStat(type, newValue);
    }
}
