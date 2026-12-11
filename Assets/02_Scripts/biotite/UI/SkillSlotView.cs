using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD 스킬 칸 하나, 아이콘 위로 쿨타임 덮개가 시계 방향으로 걷히고 마나가 모자라면 파랗게 어두워진다
public class SkillSlotView : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private Color lacksManaColor = new Color(0.3f, 0.4f, 0.9f);   // 마나 부족 시 아이콘 색

    [SerializeField] private Image cooldownMask;    // Filled·Radial360, 남은 비율만큼 덮는다
    [SerializeField] private TMP_Text cooldownLabel;    // 남은 초

    /// <summary>아이콘을 넣는다. null이면 칸을 숨긴다.</summary>
    /// <param name="sprite">스킬 아이콘</param>
    public void SetIcon(Sprite sprite)
    {
        gameObject.SetActive(sprite != null);
        icon.sprite = sprite;
        cooldownMask.sprite = sprite;   // 덮개가 아이콘 모양 그대로 덮도록
        SetState(0f, 0f, false);
    }

    /// <summary>쿨타임 덮개, 남은 초, 마나 부족 색을 그린다.</summary>
    /// <param name="ratio">남은 쿨타임 비율 (0~1)</param>
    /// <param name="remaining">남은 쿨타임 (초)</param>
    /// <param name="lacksMana">마나가 모자란지</param>
    public void SetState(float ratio, float remaining, bool lacksMana)
    {
        cooldownMask.fillAmount = ratio;
        bool cooling = ratio > 0f;
        cooldownLabel.enabled = cooling;
        if (cooling)
        {
            cooldownLabel.text = remaining >= 1f ? Mathf.CeilToInt(remaining).ToString() : remaining.ToString("0.0");
        }
        icon.color = lacksMana ? lacksManaColor : Color.white;
    }
}
