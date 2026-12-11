using System;
using System.Collections.Generic;
using Currencies;
using Skills;
using Stats;
using UnityEngine;

// 플레이어·재화와 PlayerHUD를 잇는다: 체력·재화 변경 → 표시 갱신, 전투 모드 → 전투 HUD 표시, 평타·스킬 → 칸 아이콘·충전
public class PlayerHUDPresenter : IDisposable
{
    private readonly Player player;
    private readonly StatContainer stats;
    private readonly CurrencyContainer currency;
    private readonly PlayerHUD view;
    private readonly SkillCaster caster;
    private readonly List<Sprite> icons = new List<Sprite>();

    /// <summary>현재 값을 그리고 체력·재화·전투 모드·스킬 변경을 구독한다.</summary>
    /// <param name="player">스탯·시전기·전투 모드를 가진 플레이어</param>
    /// <param name="currency">재화 컨테이너</param>
    /// <param name="view">그릴 HUD</param>
    public PlayerHUDPresenter(Player player, CurrencyContainer currency, PlayerHUD view)
    {
        this.player = player;
        stats = player.Stats;
        this.currency = currency;
        this.view = view;
        caster = player.Caster;
        RefreshSkills();
        RefreshHp();
        view.SetBattleVisible(player.IsBattle);
        foreach (ECurrencyType type in Enum.GetValues(typeof(ECurrencyType)))
        {
            if (type != ECurrencyType.None)
            {
                view.SetCurrency(type, currency.Get(type));
            }
        }
        stats.OnStatChanged += HandleStatChanged;
        currency.OnCurrencyChanged += HandleCurrencyChanged;
        player.OnBattleChanged += view.SetBattleVisible;
        caster.OnBuilt += RefreshSkills;
    }

    /// <summary>체력·재화·전투 모드·스킬 구독을 해제한다.</summary>
    public void Dispose()
    {
        if (player != null)
        {
            player.OnBattleChanged -= view.SetBattleVisible;
        }
        stats.OnStatChanged -= HandleStatChanged;
        currency.OnCurrencyChanged -= HandleCurrencyChanged;
        caster.OnBuilt -= RefreshSkills;
    }

    /// <summary>매 프레임 평타 칸의 남은 간격과 스킬 칸의 남은 충전을 그린다.</summary>
    public void Tick()
    {
        if (caster.BasicAttack != null) view.SetBasicAttackState(caster.BasicAttack.CooldownRatio);
        IReadOnlyList<SkillBase> skills = caster.Skills;
        for (int i = 0; i < skills.Count; i++)
        {
            SkillBase skill = skills[i];
            view.SetSkillState(i, skill.CooldownRatio, skill.HitsRemaining);
        }
    }

    /// <summary>평타·스킬을 다시 만들었으면 아이콘을 새로 그린다.</summary>
    private void RefreshSkills()
    {
        view.SetBasicAttack(caster.BasicAttack != null ? caster.BasicAttack.Data.Icon : null);
        icons.Clear();
        foreach (SkillBase skill in caster.Skills)
        {
            icons.Add(skill.Data.Icon);
        }
        view.SetSkills(icons);
    }

    /// <summary>체력이나 최대 체력이 바뀌면 체력 막대를 갱신한다.</summary>
    /// <param name="type">바뀐 스탯 종류</param>
    /// <param name="oldValue">변경 전 값</param>
    /// <param name="newValue">변경 후 값</param>
    private void HandleStatChanged(EStatType type, double oldValue, double newValue)
    {
        if (type == EStatType.Hp || type == EStatType.MaxHp) RefreshHp();
    }

    /// <summary>현재 체력과 최대 체력을 그린다.</summary>
    private void RefreshHp()
    {
        view.SetHp(stats.GetValue(EStatType.Hp), stats.GetValue(EStatType.MaxHp));
    }

    /// <summary>바뀐 재화 표시를 갱신한다. 늘었으면 얻는 연출로 그린다.</summary>
    /// <param name="type">재화 종류</param>
    /// <param name="oldValue">변경 전 값</param>
    /// <param name="newValue">변경 후 값</param>
    private void HandleCurrencyChanged(ECurrencyType type, double oldValue, double newValue)
    {
        if (newValue > oldValue)
        {
            view.PlayGain(type, newValue);
        }
        else
        {
            view.SetCurrency(type, newValue);
        }
    }
}
