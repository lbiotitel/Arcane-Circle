using Combat;
using Stats;
using UnityEngine;

namespace Skills
{
    // 공격 간격(공격 속도 반영)마다 노린 대상(없으면 조준점)으로 한 발 쏘는 평타
    public class BasicAttackSkill : SkillBase
    {
        private const float BASE_INTERVAL = 1f;    // 공격 속도 1(초당 1회)일 때 간격 (초)
        private const float MIN_INTERVAL = 0.1f;   // 공격 속도가 아무리 높아도 이보다 짧아지지 않는 간격 (초)

        private readonly BasicAttackSkillData data;
        private float wait;       // 다음 평타까지 남은 시간 (초)
        private float interval;   // 마지막 평타에 쓴 간격 (초)
        private double multiplier = 1d;    // 다음 평타의 피해 배율
        private double critChance = -1d;   // 다음 평타의 크리티컬 확률, 음수면 시전자 스탯

        public bool IsReady => wait <= 0f;
        public float Interval => interval;

        public override float CooldownRatio => interval > 0f ? Mathf.Clamp01(wait / interval) : 0f;

        /// <summary>평타 데이터로 만들고 바로 칠 수 있게 둔다.</summary>
        /// <param name="data">평타 데이터</param>
        /// <param name="caster">투사체를 만들어 줄 시전기</param>
        public BasicAttackSkill(BasicAttackSkillData data, SkillCaster caster) : base(data, caster)
        {
            this.data = data;
        }

        /// <summary>다음 평타까지 남은 시간을 줄인다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        /// <param name="self">시전자</param>
        public override void Tick(float deltaTime, ISkillUser self)
        {
            if (wait > 0f) wait -= deltaTime;
        }

        /// <summary>간격이 지났으면 대상(없으면 조준점)으로 평타를 쏘고 공격 속도로 나눈 간격을 다시 센다.</summary>
        /// <param name="self">시전자</param>
        /// <param name="target">노린 대상, 없으면 null</param>
        /// <param name="aimPoint">대상이 없을 때 쏠 조준점</param>
        /// <returns>쳤는지</returns>
        public override bool TryCast(ISkillUser self, ITargetable target, Vector3 aimPoint)
        {
            if (wait > 0f || data.Vfx == null) return false;
            Skip(self);
            caster.Launch(new SkillContext(self, data, data.SkillDamage * multiplier, aimPoint, target, null, critChance));
            return true;
        }

        /// <summary>다음 평타의 피해 배율과 크리티컬 확률을 정한다.</summary>
        /// <param name="damageMultiplier">피해 배율</param>
        /// <param name="chance">크리티컬 확률, 음수면 시전자 스탯</param>
        public void SetShot(double damageMultiplier, double chance)
        {
            multiplier = damageMultiplier;
            critChance = chance;
        }

        /// <summary>쏘지 않고 다음 평타까지 기다리게 한다.</summary>
        /// <param name="self">시전자</param>
        public void Skip(ISkillUser self)
        {
            interval = GetInterval(self.Stats);
            wait = interval;
        }

        /// <summary>공격 속도 스탯(초당 평타 횟수)으로 평타 간격을 구한다. 스탯이 없으면 기준 간격이다.</summary>
        /// <param name="stats">시전자 스탯</param>
        /// <returns>평타 간격 (초)</returns>
        private float GetInterval(StatContainer stats)
        {
            double speed = stats.Contains(EStatType.AttackSpeed) ? stats.GetValue(EStatType.AttackSpeed) : 1d;
            return speed > 0d ? Mathf.Max(MIN_INTERVAL, (float)(BASE_INTERVAL / speed)) : BASE_INTERVAL;
        }
    }
}
