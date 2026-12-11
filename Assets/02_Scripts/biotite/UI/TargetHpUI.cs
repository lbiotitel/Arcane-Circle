using TMPro;
using UnityEngine;

// 현재 대상의 이름과 체력 막대를 보여 준다
public class TargetHpUI : MonoBehaviour
{
    [SerializeField] private TMP_Text nameLabel;   // 막대 위 대상 이름
    [SerializeField] private HpBarView hpBar;

    /// <summary>새 대상의 이름을 쓰고 체력 막대를 바로 맞춘 뒤 보이게 한다.</summary>
    /// <param name="displayName">대상 이름</param>
    /// <param name="hp">현재 체력</param>
    /// <param name="maxHp">최대 체력</param>
    public void Show(string displayName, double hp, double maxHp)
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
        nameLabel.text = displayName;
        hpBar.Snap(hp, maxHp);
    }

    /// <summary>맞은 체력을 막대에 그린다.</summary>
    /// <param name="hp">현재 체력</param>
    /// <param name="maxHp">최대 체력</param>
    public void SetHp(double hp, double maxHp)
    {
        hpBar.SetHp(hp, maxHp);
    }

    /// <summary>표시를 숨긴다.</summary>
    public void Hide()
    {
        if (gameObject.activeSelf) gameObject.SetActive(false);
    }
}
