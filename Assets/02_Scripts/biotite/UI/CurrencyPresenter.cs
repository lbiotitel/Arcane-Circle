using System;
using Currencies;

// 재화 컨테이너와 CurrencyGUI를 잇는다: 재화 변경 → 표시 값 갱신
public class CurrencyPresenter : IDisposable
{
    private readonly CurrencyContainer currency;
    private readonly CurrencyGUI view;

    /// <summary>모든 재화 보유량을 뷰에 넣고 변경을 구독한다.</summary>
    /// <param name="currency">표시할 재화 컨테이너</param>
    /// <param name="view">재화를 그리는 뷰</param>
    public CurrencyPresenter(CurrencyContainer currency, CurrencyGUI view)
    {
        this.currency = currency;
        this.view = view;
        foreach (ECurrencyType type in Enum.GetValues(typeof(ECurrencyType)))
        {
            if (type != ECurrencyType.None)
            {
                view.SetCurrency(type, currency.Get(type));
            }
        }
        currency.OnCurrencyChanged += HandleCurrencyChanged;
    }

    /// <summary>재화 변경 구독을 해제한다.</summary>
    public void Dispose()
    {
        currency.OnCurrencyChanged -= HandleCurrencyChanged;
    }

    /// <summary>바뀐 보유량을 뷰에 넣는다.</summary>
    /// <param name="type">바뀐 재화 종류</param>
    /// <param name="oldValue">이전 보유량</param>
    /// <param name="newValue">새 보유량</param>
    private void HandleCurrencyChanged(ECurrencyType type, double oldValue, double newValue)
    {
        view.SetCurrency(type, newValue);
    }
}
