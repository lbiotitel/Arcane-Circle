using Currencies;
using RunSystem;

// 씬이 바뀌어도 유지되는 플레이어 진행 데이터 (재화, 고른 종족)
public class PlayerProgress
{
    public CurrencyContainer Currency { get; } = new CurrencyContainer();
    public EFaction? SelectedFaction { get; set; }   // 종족 선택 화면에서 고른 이번 판 종족, 없으면 러너 씬의 시험용 종족
}
