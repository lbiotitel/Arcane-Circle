using System.Collections.Generic;
using Currencies;
using DG.Tweening;
using TMPro;
using UnityEngine;

// 플레이어 HUD, 왼쪽 위 재화 숫자와 화면 아래 마나 막대·스킬 칸·고른 스킬 이름을 받은 값대로 그린다
public class PlayerHUD : MonoBehaviour
{
    [SerializeField] private GameObject manaRoot;      // 전투 중에만 켜는 마나 막대 묶음
    [SerializeField] private RectTransform manaFill;   // 남은 비율만큼 가로로 줄어드는 막대
    [SerializeField] private TMP_Text manaLabel;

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

    [SerializeField] private GameObject skillRoot;           // 마나 막대 밑 스킬 칸 묶음 (전투 중에만)
    [SerializeField] private SkillSlotView[] skillSlots;
    [SerializeField] private TMP_Text selectedSkillLabel;    // 마나 막대 위 고른 스킬 이름 (전투 중에만)

    /// <summary>마나 막대와 숫자를 그린다.</summary>
    /// <param name="current">현재 마나</param>
    /// <param name="max">최대 마나</param>
    public void SetMana(double current, double max)
    {
        float ratio = max > 0d ? Mathf.Clamp01((float)(current / max)) : 0f;
        manaFill.anchorMax = new Vector2(ratio, 1f);
        manaLabel.text = $"{current:0} / {max:0}";
    }

    /// <summary>마나 막대를 보이거나 숨긴다.</summary>
    /// <param name="visible">보일지</param>
    public void SetManaVisible(bool visible)
    {
        manaRoot.SetActive(visible);
        skillRoot.SetActive(visible);
        selectedSkillLabel.gameObject.SetActive(visible);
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

    /// <summary>index 번째 스킬 칸만 고른 칸으로 그리고 마나 막대 위에 그 스킬 이름을 쓴다.</summary>
    /// <param name="index">고른 칸 순번</param>
    /// <param name="skillName">고른 스킬 이름, 없으면 빈 문자열</param>
    public void SetSelectedSkill(int index, string skillName)
    {
        for (int i = 0; i < skillSlots.Length; i++)
            skillSlots[i].SetSelected(i == index);
        selectedSkillLabel.text = skillName;
    }

    /// <summary>index 번째 스킬 칸의 쿨타임과 마나 부족 상태를 그린다.</summary>
    /// <param name="index">칸 순번</param>
    /// <param name="ratio">남은 쿨타임 비율 (0~1)</param>
    /// <param name="remaining">남은 쿨타임 (초)</param>
    /// <param name="lacksMana">마나가 모자란지</param>
    public void SetSkillState(int index, float ratio, float remaining, bool lacksMana)
    {
        if (index < skillSlots.Length)
        {
            skillSlots[index].SetState(ratio, remaining, lacksMana);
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
        GetLabel(type).text = amount.ToString("N0");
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
