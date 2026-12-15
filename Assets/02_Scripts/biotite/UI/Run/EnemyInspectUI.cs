using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using WagonSystem;

namespace UISystem
{
    // 적 마차 살펴보기, 적 부품을 누르고 있는 동안 툴팁을 띄운다 (적 마차를 볼 때만 켜진다)
    public class EnemyInspectUI : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;

        private WagonLayout layout;
        private RunnerWagon wagon;
        private PartTooltipUI tooltip;   // 떠 있는 툴팁, 없으면 null

        /// <summary>살펴볼 적 마차를 받는다.</summary>
        /// <param name="target">적 마차 조립 모델</param>
        /// <param name="wagonModel">적 마차 모형</param>
        public void Bind(WagonLayout target, RunnerWagon wagonModel)
        {
            layout = target;
            wagon = wagonModel;
        }

        /// <summary>꺼지면 툴팁을 닫는다.</summary>
        private void OnDisable()
        {
            HideTooltip();
        }

        /// <summary>적 부품을 누르면 툴팁을 띄우고 떼면 닫는다.</summary>
        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || layout == null) return;
            if (mouse.leftButton.wasPressedThisFrame) ShowTooltip(PartAt(mouse.position.ReadValue()));
            if (mouse.leftButton.wasReleasedThisFrame) HideTooltip();
        }

        /// <summary>부품 툴팁을 띄운다.</summary>
        /// <param name="part">누른 부품, 없으면 null</param>
        private void ShowTooltip(PlacedPart part)
        {
            if (part == null) return;
            tooltip = Managers.UI.Popup.Open<PartTooltipUI>();
            tooltip.OpenUI(layout, part, wagon);
        }

        /// <summary>떠 있는 툴팁을 닫는다.</summary>
        private void HideTooltip()
        {
            if (tooltip != null && tooltip.IsOpen) Managers.UI.Popup.Close(tooltip);
            tooltip = null;
        }

        /// <summary>포인터 아래 적 부품을 찾는다 (UI 위면 없음).</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        /// <returns>부품, 없으면 null</returns>
        private PlacedPart PartAt(Vector2 screenPosition)
        {
            if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject()) return null;
            if (!wagon.TryGetCellPoint(layout, viewCamera.ScreenPointToRay(screenPosition), out Vector2 point)) return null;
            return layout.GetPartAt(Vector2Int.FloorToInt(point));
        }
    }
}
