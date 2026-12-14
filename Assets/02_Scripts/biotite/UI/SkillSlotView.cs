using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// HUD 스킬 칸 하나, 평타를 칠수록 아이콘 위 충전 덮개가 시계 방향으로 걷히고 남은 평타 수를 보이며 다 차면 준비 테두리를 켠다, 마우스 올림·나감을 알린다
public class SkillSlotView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image icon;

    [SerializeField] private Image cooldownMask;    // Filled·Radial360, 남은 비율만큼 덮는다
    [SerializeField] private TMP_Text cooldownLabel;    // 남은 평타 수
    [SerializeField] private GameObject readyFrame;     // 다 찼을 때 켜는 금색 테두리, 비우면 표시 안 함

    private bool hovered;

    public event Action<SkillSlotView> OnHoverEntered;
    public event Action<SkillSlotView> OnHoverExited;

    /// <summary>아이콘을 넣는다. null이면 칸을 숨긴다.</summary>
    /// <param name="sprite">스킬 아이콘</param>
    public void SetIcon(Sprite sprite)
    {
        gameObject.SetActive(sprite != null);
        icon.sprite = sprite;
        cooldownMask.sprite = sprite;   // 덮개가 아이콘 모양 그대로 덮도록
        SetState(0f, 0);
    }

    /// <summary>충전 덮개와 남은 평타 수를 그린다.</summary>
    /// <param name="ratio">남은 충전 비율 (0~1)</param>
    /// <param name="hitsRemaining">시전까지 남은 평타 수</param>
    public void SetState(float ratio, int hitsRemaining)
    {
        cooldownMask.fillAmount = ratio;
        bool charging = hitsRemaining > 0;
        cooldownLabel.enabled = charging;
        if (charging) cooldownLabel.text = hitsRemaining.ToString();
        if (readyFrame != null && readyFrame.activeSelf != (ratio <= 0f)) readyFrame.SetActive(ratio <= 0f);
    }

    /// <summary>마우스가 올라왔음을 알린다.</summary>
    /// <param name="eventData">포인터 정보</param>
    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        OnHoverEntered?.Invoke(this);
    }

    /// <summary>마우스가 나갔음을 알린다.</summary>
    /// <param name="eventData">포인터 정보</param>
    public void OnPointerExit(PointerEventData eventData)
    {
        ExitHover();
    }

    /// <summary>올라와 있던 중에 꺼지면 나간 것으로 알린다.</summary>
    private void OnDisable()
    {
        ExitHover();
    }

    /// <summary>올라와 있었으면 나감을 한 번만 알린다.</summary>
    private void ExitHover()
    {
        if (!hovered) return;
        hovered = false;
        OnHoverExited?.Invoke(this);
    }
}
