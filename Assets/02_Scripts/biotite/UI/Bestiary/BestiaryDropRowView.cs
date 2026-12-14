using System;
using Items;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Enemies.UI
{
    // 몬스터 도감의 드롭 한 줄, 전리품 아이콘·이름·확률·개수를 그리고 마우스 올림·나감을 알린다
    public class BestiaryDropRowView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text label;

        private bool hovered;

        public LootData Data { get; private set; }

        public event Action<BestiaryDropRowView> OnHoverEntered;
        public event Action<BestiaryDropRowView> OnHoverExited;

        /// <summary>드롭 한 줄을 그린다.</summary>
        /// <param name="drop">드롭 테이블 한 줄</param>
        public void Show(LootDrop drop)
        {
            Data = drop.Loot;
            icon.sprite = drop.Loot.Icon;
            int min = drop.CountRange.x;
            int max = Mathf.Max(min, drop.CountRange.y);
            string count = min == max ? $"×{min}" : $"×{min}~{max}";
            label.text = $"{drop.Loot.DisplayName}  <color=#FFE9C2>{drop.Chance * 100f:0.#}%</color>  {count}";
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
}
