using UnityEngine;
using CastleSystem;

namespace UISystem
{
    // 조립 화면(상점·조립판·창고)에서 기물을 다루는 조작 방식 하나 (마우스·패드)
    public interface IPieceInput
    {
        public Vector2 TooltipPosition { get; }   // 놓인 기물의 툴팁을 띄울 화면 좌표

        /// <summary>이 방식으로 조작을 시작한다 (고른 자리를 보인다).</summary>
        public void Begin();

        /// <summary>조작을 멈춘다 (고른 자리를 숨기고 누름을 잊는다).</summary>
        public void End();

        /// <summary>지금 가리키는 놓인 기물을 찾는다.</summary>
        /// <returns>기물, 없으면 null</returns>
        public PlacedPart FindHovered();

        /// <summary>기물을 들지 않은 동안의 조작을 처리한다.</summary>
        /// <param name="hovered">가리키는 기물, 없으면 null</param>
        public void TickHover(PlacedPart hovered);

        /// <summary>기물을 든 동안의 조작을 처리한다.</summary>
        public void TickCarry();
    }
}
