using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SettingsSystem.UI
{
    // 슬라이더에 붙어 마우스로 누르고 있는지와 손을 뗀 순간을 알린다
    public class SliderDrag : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public bool IsHeld { get; private set; }

        public event Action OnReleased;

        /// <summary>누르기 시작하면 누르는 중으로 둔다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerDown(PointerEventData eventData)
        {
            IsHeld = true;
        }

        /// <summary>손을 떼면 누르는 중을 풀고 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerUp(PointerEventData eventData)
        {
            IsHeld = false;
            OnReleased?.Invoke();
        }
    }
}
