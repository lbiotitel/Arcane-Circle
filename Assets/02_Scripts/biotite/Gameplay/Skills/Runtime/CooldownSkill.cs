using Combat;
using Stats;
using UnityEngine;

namespace Skills
{
    // 평타 횟수만큼 충전되면 대상에게 투사체를 날리는 스킬, 여러 발이면 간격을 두고 나눠 쏜다
    public class CooldownSkill : SkillBase
    {
        private readonly CooldownSkillData data;

        private float charge;             // 지금까지 쌓인 충전 (평타 1회 = 쿨타임 가속만큼)
        private float chargePerHit = 1f;  // 마지막 Tick에서 읽은 평타 1회당 충전량

        private int pendingShots;         // 이번 시전에서 아직 안 쏜 발 수
        private float shotTimer;          // 다음 발까지 남은 시간
        private ITargetable shotTarget;   // 이번 시전에서 남은 발을 쏠 대상
        private Vector3 shotAim;          // 대상이 사라졌을 때 쏠 마지막 위치

        public override int HitsRemaining => charge >= data.HitsRequired ? 0 : Mathf.CeilToInt((data.HitsRequired - charge) / chargePerHit);
        public override float CooldownRatio => Mathf.Clamp01(1f - charge / data.HitsRequired);

        /// <summary>충전 스킬 데이터로 만들고 빈 충전에서 시작한다.</summary>
        /// <param name="data">충전 스킬 데이터</param>
        /// <param name="caster">투사체를 만들어 줄 시전기</param>
        public CooldownSkill(CooldownSkillData data, SkillCaster caster) : base(data, caster)
        {
            this.data = data;
        }

        /// <summary>평타 1회당 충전량을 갱신하고 남은 발을 쏜다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        /// <param name="self">시전자</param>
        public override void Tick(float deltaTime, Entity self)
        {
            StatContainer stats = self.Stats;
            chargePerHit = stats.Contains(EStatType.CooldownAcceleration) ? Mathf.Max(0.01f, (float)stats.GetValue(EStatType.CooldownAcceleration)) : 1f;
            TickShots(deltaTime, self);
        }

        /// <summary>평타 1회분 충전을 쌓는다. 대상이 없어 못 쓰는 동안은 필요 횟수의 두 배까지만 쌓는다.</summary>
        /// <param name="self">시전자</param>
        public override void OnBasicAttack(Entity self)
        {
            charge = Mathf.Min(charge + chargePerHit, data.HitsRequired * 2f);
        }

        /// <summary>충전이 다 찼으면 필요 횟수만큼 빼고 대상에게 첫 발을 쏜다. 남은 충전은 필요 횟수까지만 이어진다.</summary>
        /// <param name="self">시전자</param>
        /// <param name="target">노린 대상, 없으면 null</param>
        /// <param name="aimPoint">대상이 없을 때 쏠 조준점</param>
        /// <returns>시전했는지</returns>
        public override bool TryCast(Entity self, ITargetable target, Vector3 aimPoint)
        {
            if (charge < data.HitsRequired || data.Vfx == null) return false;
            charge = Mathf.Min(charge - data.HitsRequired, data.HitsRequired);
            shotTarget = target;
            shotAim = aimPoint;
            pendingShots = data.ShotCount;
            shotTimer = 0f;
            TickShots(0f, self);
            return true;
        }

        /// <summary>남은 발을 간격마다 발 수로 나눈 피해로 대상에게 쏜다. 대상이 사라졌으면 마지막 위치로 쏜다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        /// <param name="self">시전자</param>
        private void TickShots(float deltaTime, Entity self)
        {
            if (pendingShots <= 0) return;
            shotTimer -= deltaTime;
            while (pendingShots > 0 && shotTimer <= 0f)
            {
                if (shotTarget != null && shotTarget.IsTargetable) shotAim = shotTarget.Position;
                else shotTarget = null;
                caster.Launch(new SkillContext(self, data, data.SkillDamage / data.ShotCount, shotAim, shotTarget));
                pendingShots--;
                shotTimer += data.ShotInterval;
            }
        }
    }
}
