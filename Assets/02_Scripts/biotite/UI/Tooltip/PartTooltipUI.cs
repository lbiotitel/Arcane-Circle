using UnityEngine;
using CastleSystem;

namespace UISystem
{
    // 성에 놓인 기물 툴팁, 강화·이웃 보너스가 모두 걸린 지금 능력치와 받는 효과를 그린다
    public class PartTooltipUI : TooltipUI
    {
        [SerializeField] private PartTooltipBody body;

        protected override Vector2 SideSize => body.SideSize;

        /// <summary>기물 정보를 그리고 자리 옆에 놓는다.</summary>
        /// <param name="layout">기물이 놓인 성 조립 모델</param>
        /// <param name="part">놓인 기물</param>
        /// <param name="castleController">전투 스탯을 읽을 성 모형</param>
        public void OpenUI(CastleLayout layout, PlacedPart part, CastleController castleController)
        {
            body.Show(layout.EffectBank.Of(part), PartTooltipText.SubLine(part.Data), PartTooltipText.Blocks(layout, part, castleController.FindBody(part)?.PartAction?.GetCombatStats()));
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
