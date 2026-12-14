using System;
using UISystem;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Prototype.Runner
{
    // 장비 한 칸, 아이콘·등급 테두리를 그리고 좌클릭·우클릭·마우스 올림을 알린다
    public class EquipmentCellView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image frame;
        [SerializeField] private Image icon;
        [SerializeField] private Color emptyColor = new Color(1f, 1f, 1f, 0.25f);

        public int Index { get; set; }   // 대기열 칸 번호 또는 EEquipSlot 값

        public event Action<EquipmentCellView> OnLeftClicked;
        public event Action<EquipmentCellView> OnRightClicked;
        public event Action<EquipmentCellView> OnHoverEntered;
        public event Action<EquipmentCellView> OnHoverExited;

        /// <summary>장비 아이콘과 등급 색 테두리를 그린다. 없으면 흐린 빈칸으로 둔다.</summary>
        /// <param name="data">그릴 장비, 없으면 null</param>
        public void Show(EquipmentData data)
        {
            if (data != null) Show(data.Icon, GradeStyle.GetColor(data.Grade));
            else Show(null, emptyColor);
        }

        /// <summary>아이콘과 테두리 색을 그린다. 아이콘이 없으면 숨긴다.</summary>
        /// <param name="sprite">아이콘, 없으면 null</param>
        /// <param name="frameColor">테두리 색</param>
        public void Show(Sprite sprite, Color frameColor)
        {
            icon.enabled = sprite != null;
            icon.sprite = sprite;
            frame.color = frameColor;
        }

        /// <summary>좌클릭·우클릭을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) OnLeftClicked?.Invoke(this);
            else if (eventData.button == PointerEventData.InputButton.Right) OnRightClicked?.Invoke(this);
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
