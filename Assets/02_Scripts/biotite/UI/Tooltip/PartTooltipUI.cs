using UnityEngine;
using WagonSystem;

namespace UISystem
{
    // 마차에 놓인 기물 툴팁, 강화·이웃 보너스가 모두 걸린 지금 능력치와 받는 효과를 그린다
    public class PartTooltipUI : TooltipUI
    {
        [SerializeField] private PartTooltipBody body;

        protected override Vector2 SideSize => body.SideSize;

        /// <summary>기물 정보를 그리고 마우스 옆에 놓는다.</summary>
        /// <param name="layout">기물이 놓인 마차 조립 모델</param>
        /// <param name="part">놓인 기물</param>
        /// <param name="wagonController">전투 스탯을 읽을 마차 모형</param>
        public void OpenUI(WagonLayout layout, PlacedPart part, WagonController wagonController)
        {
            body.Show(layout.EffectBank.Of(part), $"{PartTooltipText.SubLine(part.Data)}{(part.IsLocked ? " · 합체 잠금" : string.Empty)}", PartTooltipText.Blocks(layout, part, wagonController.FindBody(part)?.PartAction?.GetCombatStats(), wagonController.EnergyRegen));
            Place();
        }

        /// <summary>조합 상자를 본문의 왼쪽이나 오른쪽에 붙인다.</summary>
        /// <param name="left">왼쪽에 붙일지</param>
        protected override void SetSide(bool left)
        {
            body.SetSide(left);
        }
    }
}
