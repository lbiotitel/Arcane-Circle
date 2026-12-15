using System;

namespace WagonSystem
{
    // 카드 능력이 발동했을 때 하는 일의 부모
    [Serializable]
    public abstract class AbilityEffect
    {
        /// <summary>효과를 적용한다.</summary>
        /// <param name="context">발동 정보</param>
        public abstract void Apply(AbilityContext context);

        /// <summary>카드에 쓸 효과 문구를 만든다.</summary>
        /// <param name="scale">레벨 배율</param>
        /// <returns>예: "공격력 +5%"</returns>
        public abstract string Describe(double scale);
    }
}
