using Combat;
using Currencies;
using DG.Tweening;
using TMPro;
using UnityEngine;

// 플레이어 HUD, 맨 위 체력 막대·왼쪽 위 재화 숫자를 받은 값대로 그린다
public class PlayerHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text goldLabel;
    [SerializeField] private RectTransform goldIcon;      // 얻을 때 톡 튀는 아이콘
    private double goldShown;      // 지금 화면에 보이는 값 (카운트업 시작점)

    [SerializeField] private float countUpDuration = 0.2f;   // 얻은 숫자가 굴러 올라가는 시간

    [SerializeField] private GameObject battleRoot;   // 체력·행동력 막대 등 묶음 (전투 중에만)
    [SerializeField] private HpBarView hpBar;

    [SerializeField] private DamageTextSpawner damageText;   // 체력 막대 위에 띄울 받은 피해 숫자
    private readonly Vector3[] hpBarCorners = new Vector3[4];

    /// <summary>전투 중에만 쓰는 체력·행동력 막대 등을 보이거나 숨긴다.</summary>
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

    /// <summary>체력 막대 위에 보호막을 그린다.</summary>
    /// <param name="amount">보호막 양</param>
    public void SetShield(double amount)
    {
        hpBar.SetShield(amount);
    }

    /// <summary>체력 막대 아래 가운데에 받은 피해 숫자를 띄운다 (막대가 화면 맨 위라 아래로 떨어뜨림).</summary>
    /// <param name="result">받은 피해</param>
    public void ShowDamage(DamageResult result)
    {
        ((RectTransform)hpBar.transform).GetWorldCorners(hpBarCorners);   // 0: 왼쪽 아래, 3: 오른쪽 아래
        Vector3 bottom = (hpBarCorners[0] + hpBarCorners[3]) * 0.5f;
        damageText.ShowOnScreen(RectTransformUtility.WorldToScreenPoint(null, bottom), result, true);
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
            default:
                return 0d;
        }
    }
}
