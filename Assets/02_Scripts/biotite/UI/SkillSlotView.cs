using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD 스킬 칸 하나, 아이콘 위로 쿨타임 덮개가 시계 방향으로 걷히고 마나가 모자라면 파랗게 어두워지며 고른 칸은 테두리가 바뀌고 위로 올라간다
public class SkillSlotView : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private Color lacksManaColor = new Color(0.3f, 0.4f, 0.9f);   // 마나 부족 시 아이콘 색

    [SerializeField] private Image cooldownMask;    // Filled·Radial360, 남은 비율만큼 덮는다
    [SerializeField] private TMP_Text cooldownLabel;    // 남은 초

    [SerializeField] private Image frame;            // 칸 테두리
    [SerializeField] private Sprite normalFrame;
    [SerializeField] private Sprite selectedFrame;   // 1~8로 고른 칸의 테두리

    [SerializeField] private RectTransform body;                // 선택되면 위로 올라가는 칸 내용물 (테두리·아이콘·쿨타임)
    [SerializeField] private float selectedLift = 14f;          // 선택된 칸이 올라가는 높이 (px)
    [SerializeField, Min(0f)] private float liftDuration = 0.1f;

    /// <summary>아이콘을 넣는다. null이면 칸을 숨긴다.</summary>
    /// <param name="sprite">스킬 아이콘</param>
    public void SetIcon(Sprite sprite)
    {
        gameObject.SetActive(sprite != null);
        icon.sprite = sprite;
        cooldownMask.sprite = sprite;   // 덮개가 아이콘 모양 그대로 덮도록
        SetState(0f, 0f, false);
    }

    /// <summary>고른 칸이면 강조 테두리로 바꾸고 조금 위로 올리며, 아니면 제자리로 내린다.</summary>
    /// <param name="selected">고른 칸인지</param>
    public void SetSelected(bool selected)
    {
        frame.sprite = selected ? selectedFrame : normalFrame;
        body.DOKill();
        DOVirtual.Float(body.anchoredPosition.y, selected ? selectedLift : 0f, liftDuration, y => body.anchoredPosition = new Vector2(body.anchoredPosition.x, y)).SetTarget(body);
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
