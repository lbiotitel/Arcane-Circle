using System;
using Currencies;
using Stats;

// 플레이어·재화와 PlayerHUD를 잇는다: 마나·최대 마나·재화 변경 → 표시 갱신, 전투 모드 → 마나 막대 표시
public class PlayerHUDPresenter : IDisposable
{
    private readonly Player player;
    private readonly StatContainer stats;
    private readonly CurrencyContainer currency;
    private readonly PlayerHUD view;

    /// <summary>현재 값을 그리고 스탯·재화·전투 모드 변경을 구독한다.</summary>
    /// <param name="player">스탯과 전투 모드를 가진 플레이어</param>
    /// <param name="currency">재화 컨테이너</param>
    /// <param name="view">그릴 HUD</param>
    public PlayerHUDPresenter(Player player, CurrencyContainer currency, PlayerHUD view)
    {
        this.player = player;
        stats = player.Stats;
        this.currency = currency;
        this.view = view;
        RefreshMana();
        view.SetManaVisible(player.IsBattle);
        foreach (ECurrencyType type in Enum.GetValues(typeof(ECurrencyType)))
        {
            if (type != ECurrencyType.None)
            {
                view.SetCurrency(type, currency.Get(type));
            }
        }
        stats.OnStatChanged += HandleStatChanged;
        currency.OnCurrencyChanged += HandleCurrencyChanged;
        player.OnBattleChanged += view.SetManaVisible;
    }

    /// <summary>스탯·재화·전투 모드 구독을 해제한다.</summary>
    public void Dispose()
    {
        if (player != null)
        {
            player.OnBattleChanged -= view.SetManaVisible;
        }
        stats.OnStatChanged -= HandleStatChanged;
        currency.OnCurrencyChanged -= HandleCurrencyChanged;
    }

    /// <summary>마나나 최대 마나가 바뀌면 마나 표시를 갱신한다.</summary>
    /// <param name="type">바뀐 스탯 종류</param>
    /// <param name="oldValue">변경 전 값</param>
    /// <param name="newValue">변경 후 값</param>
    private void HandleStatChanged(EStatType type, float oldValue, float newValue)
    {
        if (type == EStatType.Mana || type == EStatType.MaxMana)
        {
            RefreshMana();
        }
    }

    /// <summary>바뀐 재화 표시를 갱신한다.</summary>
    /// <param name="type">재화 종류</param>
    /// <param name="oldValue">변경 전 값</param>
    /// <param name="newValue">변경 후 값</param>
    private void HandleCurrencyChanged(ECurrencyType type, double oldValue, double newValue)
    {
        view.SetCurrency(type, newValue);
    }

    /// <summary>현재 마나와 최대 마나를 그린다.</summary>
    private void RefreshMana()
    {
        view.SetMana(stats.GetValue(EStatType.Mana), stats.GetValue(EStatType.MaxMana));
    }
}
