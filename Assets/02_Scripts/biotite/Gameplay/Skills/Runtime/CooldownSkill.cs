using Combat;
using Stats;
using UnityEngine;

namespace Skills
{
    // 쿨타임이 찼을 때 클릭한 대상에게 마나를 쓰고 투사체를 날리는 스킬, 여러 발이면 간격을 두고 나눠 쏜다
    public class CooldownSkill : SkillBase
    {
        private readonly CooldownSkillData data;

        private float elapsed;    // 마지막 시전 후 지난 시간
        private float cooldown;   // 마지막 Tick에서 계산한 쿨타임 (쿨타임 가속 반영)
        private bool lacksMana;

        private int pendingShots;         // 이번 시전에서 아직 안 쏜 발 수
        private float shotTimer;          // 다음 발까지 남은 시간
        private ITargetable shotTarget;   // 이번 시전에서 남은 발을 쏠 대상

        public override float CooldownRemaining => elapsed < cooldown ? cooldown - elapsed : 0f;
        public override float CooldownRatio => cooldown > 0f ? CooldownRemaining / cooldown : 0f;
        public override bool LacksMana => lacksMana;

        /// <summary>쿨타임 스킬 데이터로 만들고 바로 시전할 수 있게 둔다.</summary>
        /// <param name="data">쿨타임 스킬 데이터</param>
        /// <param name="caster">투사체를 만들어 줄 시전기</param>
        public CooldownSkill(CooldownSkillData data, SkillCaster caster) : base(data, caster)
        {
            this.data = data;
            elapsed = float.MaxValue;
        }

        /// <summary>쿨타임과 마나 부족 여부를 갱신하고 남은 발을 쏜다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        /// <param name="self">시전자</param>
        public override void Tick(float deltaTime, Player self)
        {
            if (elapsed < float.MaxValue) elapsed += deltaTime;
            StatContainer stats = self.Stats;
            cooldown = (float)(data.Cooldown / stats.GetValue(EStatType.CooldownAcceleration));
            lacksMana = stats.GetValue(EStatType.Mana) < GetCost(stats);
            TickShots(deltaTime, self);
        }

        /// <summary>쿨타임이 찼고 마나가 있으면 마나를 쓰고 대상에게 첫 발을 쏜다.</summary>
        /// <param name="self">시전자</param>
        /// <param name="target">클릭한 대상</param>
        /// <returns>시전했는지</returns>
        public override bool TryCast(Player self, ITargetable target)
        {
            if (elapsed < cooldown || lacksMana || target == null) return false;
            self.Stats.Decrease(EStatType.Mana, GetCost(self.Stats));
            elapsed = 0f;
            shotTarget = target;
            pendingShots = data.ShotCount;
            shotTimer = 0f;
            TickShots(0f, self);
            return true;
        }

        /// <summary>소모 배율을 반영한 마나 소모량을 구한다.</summary>
        /// <param name="stats">시전자 스탯</param>
        /// <returns>마나 소모량</returns>
        private double GetCost(StatContainer stats)
        {
            return data.ManaCost * stats.GetValue(EStatType.ManaCostMultiplier);
        }

        /// <summary>남은 발을 간격마다 발 수로 나눈 피해로 쏜다. 대상이 부서져 사라졌으면 남은 발을 버린다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        /// <param name="self">시전자</param>
        private void TickShots(float deltaTime, Player self)
        {
            if (pendingShots <= 0) return;
            if (shotTarget is Component component && (component == null || !component.gameObject.activeInHierarchy))
            {
                pendingShots = 0;
                return;
            }
            shotTimer -= deltaTime;
            while (pendingShots > 0 && shotTimer <= 0f)
            {
                caster.Launch(new SkillContext(self, shotTarget, data, data.SkillDamage / data.ShotCount));
                pendingShots--;
                shotTimer += data.ShotInterval;
            }
        }
    }
}
