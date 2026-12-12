using System;
using DG.Tweening;
using Items;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 전리품 한 칸: 아이콘과 개수를 그리고 마우스를 올리고 내림을 알린다
public class LootRowView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text countLabel;

    [SerializeField] private float popScale = 0.3f;      // 얻었을 때 튀는 크기 비율
    [SerializeField] private float popDuration = 0.25f;

    private bool hovered;

    public LootData Data { get; private set; }

    public event Action<LootRowView> OnHoverEntered;
    public event Action<LootRowView> OnHoverExited;

    /// <summary>전리품의 아이콘과 개수를 그린다.</summary>
    /// <param name="data">그릴 전리품</param>
    /// <param name="count">가진 개수</param>
    public void Show(LootData data, int count)
    {
        Data = data;
        icon.sprite = data.Icon;
        countLabel.text = $"×{NumberFormatter.ToKorean(count)}";
    }

    /// <summary>얻었음을 알리도록 톡 튄다.</summary>
    public void Pop()
    {
        transform.DOComplete();
        transform.DOPunchScale(Vector3.one * popScale, popDuration, 6, 0.8f).SetUpdate(true).SetLink(gameObject);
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
