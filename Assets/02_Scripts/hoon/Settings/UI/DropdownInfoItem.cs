using UnityEngine;
using UnityEngine.EventSystems;

namespace SettingsSystem.UI
{
    // 드롭다운 목록 칸 틀에 붙어, 마우스가 올라오거나 방향키로 골라지면 몇 번째 칸인지 설명 창에 알린다
    public class DropdownInfoItem : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        /// <summary>마우스가 올라오면 설명을 띄운다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerEnter(PointerEventData eventData)
        {
            Report();
        }

        /// <summary>방향키 등으로 골라지면 설명을 띄운다.</summary>
        /// <param name="eventData">선택 정보</param>
        public void OnSelect(BaseEventData eventData)
        {
            Report();
        }

        /// <summary>목록 안 순서로 칸 번호를 구해 설명 창에 알린다 (첫 자식은 꺼진 칸 틀).</summary>
        private void Report()
        {
            GetComponentInParent<DropdownInfoPanel>().Show(transform.GetSiblingIndex() - 1, (RectTransform)transform);
        }
    }
}
