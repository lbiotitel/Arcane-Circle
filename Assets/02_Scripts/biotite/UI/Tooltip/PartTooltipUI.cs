using UnityEngine;
using UnityEngine.UI;
using CastleSystem;

namespace UISystem
{
    // 성에 놓인 기물 툴팁, 강화·이웃 보너스가 모두 걸린 지금 능력치와 받는 효과를 화면 왼쪽 아래(그 기물을 가리면 오른쪽 아래)에 그린다
    public class PartTooltipUI : UIBase
    {
        [SerializeField] private RectTransform panel;   // 툴팁 본체
        [SerializeField] private PartTooltipBody body;

        private TooltipScroll scroll;   // 화면보다 긴 툴팁을 휠로 내린다

        private Rect avoided;          // 가리지 않을 화면 자리

        public override bool LocksPlayer => false;   // 툴팁은 떠 있어도 조작을 막지 않는다

        /// <summary>기물 정보를 그리고 맨 위부터 보인다.</summary>
        /// <param name="layout">기물이 놓인 성 조립 모델</param>
        /// <param name="part">놓인 기물</param>
        /// <param name="castleController">전투 스탯을 읽을 성 모형</param>
        /// <param name="screenRect">가리지 않을 화면 자리 (그 기물)</param>
        public void OpenUI(CastleLayout layout, PlacedPart part, CastleController castleController, Rect screenRect)
        {
            avoided = screenRect;
            body.Show(layout.EffectBank.Of(part), PartTooltipText.SubLine(part.Data), PartTooltipText.Blocks(layout, part, castleController.FindBody(part)?.PartAction?.GetCombatStats()));
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            scroll ??= new TooltipScroll((RectTransform)panel.parent);
            scroll.Reset();
            Place();
        }

        /// <summary>열려 있는 동안 자리를 지키고 휠을 받는다.</summary>
        private void LateUpdate()
        {
            Place();
        }

        /// <summary>기물을 가리지 않는 아래 구석에 놓고, 화면보다 길면 휠만큼 내린다.</summary>
        private void Place()
        {
            if (scroll == null) return;
            RectTransform parent = (RectTransform)panel.parent;
            Rect area = parent.rect;
            Vector2 size = panel.rect.size;
            float sideHeight = body.SideSize.y;
            Vector2 corner = TooltipCorner.Find(area, size, body.SideSize, TooltipCorner.ToLocal(parent, avoided), out bool isRight);
            body.SetSide(isRight);
            corner.y += scroll.Tick(Mathf.Max(size.y, sideHeight), area.height);
            panel.pivot = Vector2.zero;
            panel.localPosition = corner;
            scroll.DrawBar(new Vector2(corner.x + size.x, area.yMax));
        }
    }
}
