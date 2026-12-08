using Combat;
using Stats;

namespace Skills
{
    // 쿨타임이 찰 때마다 마나를 쓰고 대상에게 투사체를 날리는 스킬
    public class CooldownSkill : SkillBase
    {
        private readonly CooldownSkillData data;

        private float elapsed;    // 마지막 시전 후 지난 시간
        private float cooldown;   // 마지막 Tick에서 계산한 쿨타임 (쿨타임 가속 반영)
        private bool lacksMana;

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

        /// <summary>쿨타임이 찼고 대상과 마나가 있으면 마나를 쓰고 시전한다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        /// <param name="self">시전자</param>
        /// <param name="target">현재 대상, 없으면 null</param>
        public override void Tick(float deltaTime, Player self, ITargetable target)
        {
            if (elapsed < float.MaxValue)
            {
                elapsed += deltaTime;
            }
            StatContainer stats = self.Stats;
            cooldown = data.Cooldown / stats.GetValue(EStatType.CooldownAcceleration);
            float cost = data.ManaCost * stats.GetValue(EStatType.ManaCostMultiplier);
            lacksMana = stats.GetValue(EStatType.Mana) < cost;
            if (elapsed < cooldown || target == null || lacksMana)
            {
                return;
            }
            stats.Decrease(EStatType.Mana, cost);
            elapsed = 0f;
            DoSkill(self, target);
        }

        /// <summary>대상에게 투사체를 날린다.</summary>
        /// <param name="self">시전자</param>
        /// <param name="target">대상</param>
        protected override void DoSkill(Player self, ITargetable target)
        {
            caster.Launch(new SkillContext(self, target, data, data.SkillDamage));
        }
    }
}
