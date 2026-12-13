using System;
using System.Collections.Generic;
using Combat;
using Currencies;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

// 플레이어 HUD, 맨 위 체력 막대·왼쪽 위 재화 숫자·왼쪽 아래 평타 칸·아래 가운데 스킬 칸을 받은 값대로 그린다
public class PlayerHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text goldLabel;
    [SerializeField] private RectTransform goldIcon;      // 얻을 때 톡 튀는 아이콘
    private double goldShown;      // 지금 화면에 보이는 값 (카운트업 시작점)

    [SerializeField] private TMP_Text essenceLabel;
    [SerializeField] private RectTransform essenceIcon;
    private double essenceShown;

    [SerializeField] private TMP_Text ticketLabel;
    [SerializeField] private RectTransform ticketIcon;
    private double ticketShown;

    [SerializeField] private float countUpDuration = 0.2f;   // 얻은 숫자가 굴러 올라가는 시간

    [SerializeField, FormerlySerializedAs("skillRoot")] private GameObject battleRoot;   // 체력 막대·평타 칸·스킬 칸 묶음 (전투 중에만)
    [SerializeField] private HpBarView hpBar;
    [SerializeField] private SkillSlotView basicAttackSlot;
    [SerializeField] private SkillSlotView[] skillSlots;

    [SerializeField] private DamageTextSpawner damageText;   // 체력 막대 위에 띄울 받은 피해 숫자
    private readonly Vector3[] hpBarCorners = new Vector3[4];

    public event Action<int> OnSkillHovered;   // 마우스를 올린 스킬 칸 번호
    public event Action OnBasicAttackHovered;
    public event Action OnSkillHoverEnded;     // 스킬 칸·평타 칸에서 나감

    /// <summary>평타 칸·스킬 칸의 마우스 올림·나감을 구독한다.</summary>
    private void Awake()
    {
        basicAttackSlot.OnHoverEntered += HandleBasicAttackHoverEntered;
        basicAttackSlot.OnHoverExited += HandleSlotHoverExited;
        foreach (SkillSlotView slot in skillSlots)
        {
            slot.OnHoverEntered += HandleSlotHoverEntered;
            slot.OnHoverExited += HandleSlotHoverExited;
        }
    }

    /// <summary>평타 칸·스킬 칸 구독을 해제한다.</summary>
    private void OnDestroy()
    {
        if (basicAttackSlot != null)
        {
            basicAttackSlot.OnHoverEntered -= HandleBasicAttackHoverEntered;
            basicAttackSlot.OnHoverExited -= HandleSlotHoverExited;
        }
        foreach (SkillSlotView slot in skillSlots)
        {
            if (slot == null) continue;
            slot.OnHoverEntered -= HandleSlotHoverEntered;
            slot.OnHoverExited -= HandleSlotHoverExited;
        }
    }

    /// <summary>마우스를 올린 칸 번호를 알린다.</summary>
    /// <param name="slot">마우스를 올린 칸</param>
    private void HandleSlotHoverEntered(SkillSlotView slot)
    {
        OnSkillHovered?.Invoke(Array.IndexOf(skillSlots, slot));
    }

    /// <summary>평타 칸에 마우스가 올라왔음을 알린다.</summary>
    /// <param name="slot">평타 칸</param>
    private void HandleBasicAttackHoverEntered(SkillSlotView slot)
    {
        OnBasicAttackHovered?.Invoke();
    }

    /// <summary>칸에서 나갔음을 알린다.</summary>
    /// <param name="slot">마우스가 나간 칸</param>
    private void HandleSlotHoverExited(SkillSlotView slot)
    {
        OnSkillHoverEnded?.Invoke();
    }

    /// <summary>전투 중에만 쓰는 체력 막대·평타 칸·스킬 칸을 보이거나 숨긴다.</summary>
    /// <param name="visible">보일지</param>
    public void SetBattleVisible(bool visible)
    {
        battleRoot.SetActive(visible);
    }

    /// <summary>플레이어 체력 막대를 그린다.</summary>
    /// <param name="hp">현재 체력</param>
    /// <param name="maxHp">최대 체력</param>
    public void SetHp(double hp, double maxHp)
    {
        hpBar.SetHp(hp, maxHp);
    }

    /// <summary>체력 막대 아래 가운데에 받은 피해 숫자를 띄운다 (막대가 화면 맨 위라 아래로 떨어뜨림).</summary>
    /// <param name="result">받은 피해</param>
    public void ShowDamage(DamageResult result)
    {
        ((RectTransform)hpBar.transform).GetWorldCorners(hpBarCorners);   // 0: 왼쪽 아래, 3: 오른쪽 아래
        Vector3 bottom = (hpBarCorners[0] + hpBarCorners[3]) * 0.5f;
        damageText.ShowOnScreen(RectTransformUtility.WorldToScreenPoint(null, bottom), result, true);
    }

    /// <summary>평타 칸에 아이콘을 넣는다. null이면 칸을 숨긴다.</summary>
    /// <param name="icon">평타 아이콘</param>
    public void SetBasicAttack(Sprite icon)
    {
        basicAttackSlot.SetIcon(icon);
    }

    /// <summary>평타 칸의 남은 공격 간격을 그린다.</summary>
    /// <param name="ratio">남은 간격 비율 (0~1)</param>
    public void SetBasicAttackState(float ratio)
    {
        basicAttackSlot.SetState(ratio, 0);
    }

    /// <summary>등록 스킬 아이콘을 칸에 차례로 넣고 남는 칸은 숨긴다.</summary>
    /// <param name="icons">스킬 순서대로의 아이콘</param>
    public void SetSkills(IReadOnlyList<Sprite> icons)
    {
        for (int i = 0; i < skillSlots.Length; i++)
        {
            skillSlots[i].SetIcon(i < icons.Count ? icons[i] : null);
        }
    }

    /// <summary>index 번째 스킬 칸의 남은 충전을 그린다.</summary>
    /// <param name="index">칸 순번</param>
    /// <param name="ratio">남은 충전 비율 (0~1)</param>
    /// <param name="hitsRemaining">시전까지 남은 평타 수</param>
    public void SetSkillState(int index, float ratio, int hitsRemaining)
    {
        if (index < skillSlots.Length)
        {
            skillSlots[index].SetState(ratio, hitsRemaining);
        }
    }

    /// <summary>재화 보유량을 그린다.</summary>
    /// <param name="type">재화 종류</param>
    /// <param name="amount">보유량</param>
    public void SetCurrency(ECurrencyType type, double amount)
    {
        TMP_Text label = GetLabel(type);
        if (label == null)
        {
            return;
        }
        label.DOKill();
        SetShown(type, amount);
    }

    /// <summary>재화를 얻은 연출: 아이콘이 톡 튀고 숫자가 보이던 값에서 amount까지 굴러 올라간다.</summary>
    /// <param name="type">재화 종류</param>
    /// <param name="amount">새 보유량</param>
    public void PlayGain(ECurrencyType type, double amount)
    {
        TMP_Text label = GetLabel(type);
        if (label == null)
        {
            return;
        }
        double from = GetShown(type);
        label.DOKill();
        DOVirtual.Float(0f, 1f, countUpDuration, t => SetShown(type, from + (amount - from) * t)).SetTarget(label);
        RectTransform icon = GetIcon(type);
        if (icon != null)
        {
            icon.DOComplete();
            icon.DOPunchScale(Vector3.one * 0.35f, 0.25f, 6, 0.8f);
        }
    }

    /// <summary>보이는 값을 기억하고 숫자로 그린다.</summary>
    /// <param name="type">재화 종류</param>
    /// <param name="amount">그릴 값</param>
    private void SetShown(ECurrencyType type, double amount)
    {
        switch (type)
        {
            case ECurrencyType.Gold:
                goldShown = amount;
                break;
            case ECurrencyType.Essence:
                essenceShown = amount;
                break;
            case ECurrencyType.Ticket:
                ticketShown = amount;
                break;
        }
        GetLabel(type).text = NumberFormatter.ToKorean(amount);
    }

    /// <summary>재화 종류의 숫자 라벨을 반환한다.</summary>
    /// <param name="type">재화 종류</param>
    /// <returns>라벨, 표시하지 않는 종류면 null</returns>
    private TMP_Text GetLabel(ECurrencyType type)
    {
        switch (type)
        {
            case ECurrencyType.Gold:
                return goldLabel;
            case ECurrencyType.Essence:
                return essenceLabel;
            case ECurrencyType.Ticket:
                return ticketLabel;
            default:
                return null;
        }
    }

    /// <summary>재화 종류의 아이콘을 반환한다.</summary>
    /// <param name="type">재화 종류</param>
    /// <returns>아이콘, 표시하지 않는 종류면 null</returns>
    private RectTransform GetIcon(ECurrencyType type)
    {
        switch (type)
        {
            case ECurrencyType.Gold:
                return goldIcon;
            case ECurrencyType.Essence:
                return essenceIcon;
            case ECurrencyType.Ticket:
                return ticketIcon;
            default:
                return null;
        }
    }

    /// <summary>재화 종류의 지금 화면에 보이는 값을 반환한다.</summary>
    /// <param name="type">재화 종류</param>
    /// <returns>보이는 값</returns>
    private double GetShown(ECurrencyType type)
    {
        switch (type)
        {
            case ECurrencyType.Gold:
                return goldShown;
            case ECurrencyType.Essence:
                return essenceShown;
            case ECurrencyType.Ticket:
                return ticketShown;
            default:
                return 0d;
        }
    }
}
