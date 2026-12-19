using System;
using System.Collections.Generic;
using Stats;

namespace WagonSystem
{
    // 규칙이 기물에 거는 효과의 부모, 필요한 시점의 메서드만 채운다
    [Serializable]
    public abstract class PieceEffect
    {
        public virtual bool CountsRounds => false;   // 놓은 뒤 지난 판을 세는지

        /// <summary>조립할 때: 받는 기물에 줄 스탯을 더한다.</summary>
        /// <param name="rule">이 효과를 담은 규칙</param>
        /// <param name="layout">마차 조립 모델</param>
        /// <param name="giver">규칙을 가진 기물</param>
        /// <param name="toUnit">기물이 아니라 그 병사가 받을 스탯을 모으는지</param>
        /// <param name="result">스탯을 담을 목록 (비우지 않고 덧붙인다)</param>
        public virtual void CollectStats(PieceRule rule, WagonLayout layout, PlacedPart giver, bool toUnit, List<StatModifier> result)
        {
        }

        /// <summary>쏠 때: 이번 공격을 고쳐 쓴다.</summary>
        /// <param name="shot">이번 공격</param>
        /// <param name="scale">수치 배율 (준 기물의 배율 × 센 개수)</param>
        public virtual void ModifyShot(Shot shot, double scale)
        {
        }

        /// <summary>효과가 하는 일을 쓴다.</summary>
        /// <param name="scale">수치 배율</param>
        /// <returns>문구</returns>
        public abstract string Describe(double scale);
    }
}
