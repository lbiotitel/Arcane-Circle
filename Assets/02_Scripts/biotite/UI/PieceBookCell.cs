using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 도감의 기물 한 칸, 그림·이름·등급 색 줄을 그리고 마우스 올림을 알린다
    public class PieceBookCell : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Image gradeLine;

        public WagonPartData Data { get; private set; }

        public event Action<PieceBookCell> OnHoverEntered;
        public event Action OnHoverExited;

        /// <summary>기물을 그린다.</summary>
        /// <param name="data">기물</param>
        public void Show(WagonPartData data)
        {
            Data = data;
            icon.sprite = data.Icon;
            nameText.text = data.DisplayName;
            gradeLine.color = data.Kind == EWagonPartKind.Castle ? FactionStyle.GetColor(data.Faction) : GradeStyle.GetColor(data.Grade);   // 성은 등급이 없다
        }

        /// <summary>마우스가 올라옴을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerEnter(PointerEventData eventData)
        {
            OnHoverEntered?.Invoke(this);
        }

        /// <summary>마우스가 나감을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerExit(PointerEventData eventData)
        {
            OnHoverExited?.Invoke();
        }
    }
}
