using CastleSystem;
using UnityEngine;

namespace UISystem
{
    // 성에 놓인 기물에 커서가 머물면 툴팁을 띄운다, 내 성과 구경하는 성이 함께 쓴다
    public class PartHoverTooltip
    {
        private readonly CastleBoardView board;
        private readonly float delay;    // 툴팁이 뜰 때까지 커서가 머무는 시간 (초)

        private PlacedPart hoverPart;    // 툴팁을 보일 커서 아래 기물, 없으면 null
        private float hoverTime;         // 커서가 올라온 시각
        private PartTooltipUI tooltip;   // 떠 있는 툴팁, 없으면 null

        /// <summary>기물의 화면 자리를 아는 조립판과 기다릴 시간을 받는다.</summary>
        /// <param name="board">조립판</param>
        /// <param name="delay">커서가 머물 시간 (초)</param>
        public PartHoverTooltip(CastleBoardView board, float delay)
        {
            this.board = board;
            this.delay = delay;
        }

        /// <summary>커서가 머문 기물의 툴팁을 띄우고, 이미 떠 있으면 바로 바꾸며, 벗어나면 닫는다.</summary>
        /// <param name="layout">기물이 놓인 조립 모델</param>
        /// <param name="castleController">전투 스탯을 읽을 성 모형</param>
        /// <param name="part">커서 아래 기물, 없으면 null</param>
        public void Tick(CastleLayout layout, CastleController castleController, PlacedPart part)
        {
            if (part == null || !HasInfo(part.Data))
            {
                Hide();
                return;
            }
            bool isNew = part != hoverPart;
            if (isNew)
            {
                hoverPart = part;
                hoverTime = Time.unscaledTime;
            }
            bool isOpen = tooltip != null;
            if (isOpen ? !isNew : isNew || Time.unscaledTime - hoverTime < delay) return;
            if (!isOpen) tooltip = Managers.UI.Popup.Open<PartTooltipUI>();
            tooltip.OpenUI(layout, part, castleController, board.GetScreenRect(part), board.GetStarRect(part));
        }

        /// <summary>떠 있는 툴팁을 다음 프레임에 새 값으로 다시 쓰게 한다.</summary>
        public void MarkChanged()
        {
            hoverPart = null;
        }

        /// <summary>떠 있는 툴팁을 닫는다.</summary>
        public void Hide()
        {
            if (tooltip != null && tooltip.IsOpen) Managers.UI.Popup.Close(tooltip);
            tooltip = null;
            hoverPart = null;
        }

        /// <summary>툴팁에 쓸 것이 있는 기물인지 확인한다 (효과 없는 판자는 뺀다).</summary>
        /// <param name="data">기물</param>
        /// <returns>쓸 것이 있는지</returns>
        private static bool HasInfo(PieceData data)
        {
            return !data.IsPlank || data.Passives.Count > 0 || data.Abilities.Count > 0 || data.Stats.Count > 0 || data.RoundGold > 0f;
        }
    }
}
