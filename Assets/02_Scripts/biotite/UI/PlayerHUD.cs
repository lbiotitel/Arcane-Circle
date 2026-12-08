using Currencies;
using UnityEngine;
using UnityEngine.UI;

// 플레이어 HUD, 왼쪽 위 재화 숫자와 조준점 아래 마나 막대를 받은 값대로 그린다
public class PlayerHUD : MonoBehaviour
{
    [SerializeField] private GameObject manaRoot;      // 전투 중에만 켜는 마나 막대 묶음
    [SerializeField] private RectTransform manaFill;   // 남은 비율만큼 가로로 줄어드는 막대
    [SerializeField] private Text manaLabel;
    [SerializeField] private Text goldLabel;
    [SerializeField] private Text essenceLabel;

    /// <summary>마나 막대와 숫자를 그린다.</summary>
    /// <param name="current">현재 마나</param>
    /// <param name="max">최대 마나</param>
    public void SetMana(float current, float max)
    {
        float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        manaFill.anchorMax = new Vector2(ratio, 1f);
        manaLabel.text = $"{current:0} / {max:0}";
    }

    /// <summary>마나 막대를 보이거나 숨긴다.</summary>
    /// <param name="visible">보일지</param>
    public void SetManaVisible(bool visible)
    {
        manaRoot.SetActive(visible);
    }

    /// <summary>재화 보유량을 그린다.</summary>
    /// <param name="type">재화 종류</param>
    /// <param name="amount">보유량</param>
    public void SetCurrency(ECurrencyType type, double amount)
    {
        switch (type)
        {
            case ECurrencyType.Gold:
                goldLabel.text = amount.ToString("N0");
                break;
            case ECurrencyType.Essence:
                essenceLabel.text = amount.ToString("N0");
                break;
        }
    }
}
