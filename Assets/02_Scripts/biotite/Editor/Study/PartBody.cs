using System;

namespace Study
{
    // 몸: 체력을 들고 맞는다 (실제: CastleSystem.PartBody)
    public class PartBody
    {
        public PlacedPart Part { get; }   // 이 몸의 자리표
        public double Hp { get; private set; } = 30d;

        /// <summary>자리표를 받아 몸을 만든다.</summary>
        /// <param name="part">놓인 기물</param>
        public PartBody(PlacedPart part)
        {
            Part = part;
        }

        /// <summary>규칙을 보고 피해를 줄인 뒤 체력을 깎고, 0이 되면 부서진다.</summary>
        /// <param name="damage">들어온 피해</param>
        public void Hit(double damage)
        {
            double cap = Part.Rules.DamageCap;
            if (cap > 0d) damage = Math.Min(damage, cap);
            Hp = Math.Max(0d, Hp - damage);
            if (Hp <= 0d) Part.Duel.IsBroken = true;
        }
    }
}
