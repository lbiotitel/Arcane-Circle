using Items;

namespace UISystem
{
    // 아이템 툴팁 팝업 하나를 열고 닫는다, 같은 툴팁을 여러 칸이 번갈아 쓸 때 쓴다
    public class ItemTooltipOpener
    {
        private ItemTooltipUI tooltip;   // 열려 있는 툴팁, 없으면 null

        /// <summary>열린 툴팁을 닫고 data의 툴팁을 연다.</summary>
        /// <param name="data">보여 줄 아이템</param>
        public void Show(ItemData data)
        {
            Hide();
            if (data == null) return;
            tooltip = Managers.UI.Popup.Open<ItemTooltipUI>();
            tooltip.OpenUI(data);
        }

        /// <summary>열려 있으면 툴팁을 닫는다.</summary>
        public void Hide()
        {
            if (tooltip != null && tooltip.IsOpen) Managers.UI.Popup.Close(tooltip);
            tooltip = null;
        }
    }
}
