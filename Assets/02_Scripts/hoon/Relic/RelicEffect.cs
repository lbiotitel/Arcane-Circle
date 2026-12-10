using System;
using Stats;

namespace Relics
{
    // 유물 효과의 기반, RelicData에 SerializeReference로 여러 개 단다
    [Serializable]
    public abstract class RelicEffect
    {
        /// <summary>효과를 스탯에 건다.</summary>
        /// <param name="stats">플레이어 스탯</param>
        /// <param name="source">효과를 건 유물 (일괄 제거용)</param>
        public abstract void Apply(StatContainer stats, object source);

        /// <summary>UI에 보일 효과 문구를 만든다.</summary>
        /// <returns>한 줄 효과 설명</returns>
        public abstract string Describe();
    }
}
