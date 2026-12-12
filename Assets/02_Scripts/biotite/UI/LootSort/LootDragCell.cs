using System;
using Items;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UISystem
{
    // 정리 화면의 전리품 칸 하나(획득 목록 칸 또는 가방 자리), 아이콘·개수를 그리고 드래그·마우스 올림을 알린다
    public class LootDragCell : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text countLabel;   // 2개 이상일 때만 "×n"

        public LootData Loot { get; private set; }
        public BackpackItem Item { get; private set; }   // 가방 자리면 그 자리, 획득 목록 칸이면 null
        public RectTransform Rect => (RectTransform)transform;

        public event Action<LootDragCell> OnBeginDragged;
        public event Action<Vector2> OnDragged;               // 포인터 화면 좌표
        public event Action<LootDragCell, Vector2> OnEndDragged;
        public event Action<LootDragCell> OnHoverEntered;
        public event Action<LootDragCell> OnHoverExited;

        /// <summary>전리품과 개수를 그린다.</summary>
        /// <param name="loot">전리품</param>
        /// <param name="count">개수</param>
        /// <param name="item">가방 자리면 그 자리, 아니면 null</param>
        public void Show(LootData loot, int count, BackpackItem item)
        {
            Loot = loot;
            Item = item;
            icon.sprite = loot.Icon;
            countLabel.text = count > 1 ? $"×{count}" : string.Empty;
        }

        /// <summary>아이콘 색을 바꾼다 (드래그 고스트의 놓기 가능 표시).</summary>
        /// <param name="color">색</param>
        public void SetTint(Color color)
        {
            icon.color = color;
        }

        /// <summary>드래그 시작을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) OnBeginDragged?.Invoke(this);
        }

        /// <summary>드래그 중 포인터 위치를 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnDrag(PointerEventData eventData)
        {
            OnDragged?.Invoke(eventData.position);
        }

        /// <summary>드래그를 놓은 위치를 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnEndDrag(PointerEventData eventData)
        {
            OnEndDragged?.Invoke(this, eventData.position);
        }

        /// <summary>마우스가 올라왔음을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerEnter(PointerEventData eventData)
        {
            OnHoverEntered?.Invoke(this);
        }

        /// <summary>마우스가 나갔음을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerExit(PointerEventData eventData)
        {
            OnHoverExited?.Invoke(this);
        }
    }
}
