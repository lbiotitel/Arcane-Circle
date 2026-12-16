using System;
using System.Collections.Generic;
using Combat;
using Currencies;
using Skills;
using Stats;
using UISystem;
using UnityEngine;

// 플레이어·재화와 PlayerHUD를 잇는다: 체력·재화 변경 → 표시 갱신, 전투 모드 → 전투 HUD 표시, 전투 중 피격 → 받은 피해 숫자, 평타·스킬 → 칸 아이콘·충전, 평타·스킬 칸 마우스 올림 → 스킬 툴팁
public class PlayerHUDPresenter : IDisposable
{
    private readonly Player player;
    private readonly StatContainer stats;
    private readonly CurrencyContainer currency;
    private readonly PlayerHUD view;
    private readonly SkillCaster caster;
    private readonly List<Sprite> icons = new List<Sprite>();

    private readonly IUIContainer popup;
    private SkillTooltipUI tooltip;   // 열려 있는 툴팁, 없으면 null

    /// <summary>현재 값을 그리고 체력·재화·전투 모드·스킬 변경과 평타·스킬 칸 마우스 올림을 구독한다.</summary>
    /// <param name="player">스탯·시전기·전투 모드를 가진 플레이어</param>
    /// <param name="currency">재화 컨테이너</param>
    /// <param name="view">그릴 HUD</param>
    /// <param name="popup">툴팁을 열 팝업 컨테이너</param>
    public PlayerHUDPresenter(Player player, CurrencyContainer currency, PlayerHUD view, IUIContainer popup)
    {
        this.popup = popup;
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
        player.OnDamaged += HandleDamaged;
        caster.OnBuilt += RefreshSkills;
        view.OnSkillHovered += HandleSkillHovered;
        view.OnBasicAttackHovered += HandleBasicAttackHovered;
        view.OnSkillHoverEnded += HideTooltip;
    }

    /// <summary>툴팁을 닫고 체력·재화·전투 모드·스킬·마우스 올림 구독을 해제한다.</summary>
    public void Dispose()
    {
        HideTooltip();
        if (view != null)
        {
            view.OnSkillHovered -= HandleSkillHovered;
            view.OnBasicAttackHovered -= HandleBasicAttackHovered;
            view.OnSkillHoverEnded -= HideTooltip;
        }
        if (player != null)
        {
            player.OnBattleChanged -= view.SetBattleVisible;
            player.OnDamaged -= HandleDamaged;
        }
        stats.OnStatChanged -= HandleStatChanged;
        currency.OnCurrencyChanged -= HandleCurrencyChanged;
        caster.OnBuilt -= RefreshSkills;
    }

    /// <summary>전투 중에 맞으면 체력 막대 위에 받은 피해를 띄운다.</summary>
    /// <param name="entity">맞은 개체 (플레이어)</param>
    /// <param name="result">받은 피해</param>
    private void HandleDamaged(Entity entity, DamageResult result)
    {
        if (player.IsBattle) view.ShowDamage(result);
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

    /// <summary>마우스를 올린 칸에 스킬이 있으면 스킬 툴팁을 연다.</summary>
    /// <param name="index">스킬 칸 번호</param>
    private void HandleSkillHovered(int index)
    {
        IReadOnlyList<SkillBase> skills = caster.Skills;
        ShowTooltip(index >= 0 && index < skills.Count ? skills[index].Data : null);
    }

    /// <summary>평타가 있으면 평타 툴팁을 연다.</summary>
    private void HandleBasicAttackHovered()
    {
        ShowTooltip(caster.BasicAttack != null ? caster.BasicAttack.Data : null);
    }

    /// <summary>스킬 툴팁을 연다. 스킬이 없으면 닫는다.</summary>
    /// <param name="skill">보여 줄 스킬</param>
    private void ShowTooltip(SkillData skill)
    {
        if (skill == null)
        {
            HideTooltip();
            return;
        }
        if (tooltip == null || !tooltip.IsOpen) tooltip = popup.Open<SkillTooltipUI>();
        tooltip.OpenUI(skill);
    }

    /// <summary>열린 툴팁이 있으면 닫는다.</summary>
    private void HideTooltip()
    {
        if (tooltip != null && tooltip.IsOpen) popup.Close(tooltip);
        tooltip = null;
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
