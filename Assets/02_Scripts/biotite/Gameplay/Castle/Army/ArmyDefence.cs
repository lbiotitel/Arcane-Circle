using System;
using System.Collections.Generic;
using Stats;

namespace CastleSystem
{
    // 부대의 방어: 놓인 기물들이 병사에게 주는 회피·반사·피해 한도·가시를 모은다 (병사가 맞을 때 읽는다)
    public class ArmyDefence
    {
        private const double MAX_EVASION = 0.4d;   // 기물들이 병사에게 주는 회피의 최대
        private const double MAX_REFLECT = 0.4d;   // 기물들이 병사에게 주는 반사 확률의 최대

        public double Evasion { get; private set; }         // 병사의 회피에 더할 확률
        public double ReflectChance { get; private set; }   // 직접 공격을 막고 돌려줄 확률
        public double DamageCap { get; private set; }       // 병사가 한 번에 받는 피해의 최대, 0이면 제한 없음

        public double Thorns { get; private set; }          // 병사를 때린 적 병사에게 주는 피해
        public double ShieldThorns { get; private set; }    // 맞은 병사에게 보호막이 있으면 더할 가시
        public PlacedPart ThornsPart { get; private set; }  // 가시 피해를 자기 몫으로 셀 기물

        /// <summary>기물들의 회피·반사·가시·피해 한도를 다시 모은다.</summary>
        /// <param name="bodies">놓인 기물의 몸</param>
        public void Refresh(IReadOnlyList<PartBody> bodies)
        {
            double evasion = 0d;
            double reflect = 0d;
            double cap = 0d;
            double thorns = 0d;
            double shieldThorns = 0d;
            double most = 0d;
            ThornsPart = null;
            foreach (PartBody body in bodies)
            {
                EffectAccount account = body.EffectAccount;
                evasion += account.Evasion;
                reflect += account.Get(EStatType.ReflectChance);
                double limit = account.Get(EStatType.DamageCap);
                if (limit > 0d) cap = cap > 0d ? Math.Min(cap, limit) : limit;
                double own = account.Thorns + account.Get(EStatType.ShieldThorns);
                thorns += account.Thorns;
                shieldThorns += account.Get(EStatType.ShieldThorns);
                if (own <= most) continue;
                most = own;
                ThornsPart = body.Part;
            }
            Evasion = Math.Min(MAX_EVASION, evasion);
            ReflectChance = Math.Min(MAX_REFLECT, reflect);
            DamageCap = cap;
            Thorns = thorns;
            ShieldThorns = shieldThorns;
        }
    }
}
