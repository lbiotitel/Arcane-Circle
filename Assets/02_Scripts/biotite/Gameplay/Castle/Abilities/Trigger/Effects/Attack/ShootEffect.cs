using System;
using Combat;
using Skills;
using UnityEngine;

namespace CastleSystem
{
    // 사건을 일으킨 병사가 특수 탄을 쏜다, 피해와 폭발은 탄이 도착했을 때 SkillCaster가 낸다
    [Serializable]
    public class ShootEffect : TriggerEffect
    {
        [SerializeField] private SkillData shot;        // 쏠 탄 (모습·반경·피해 배율)
        [SerializeField] private bool isRearAimed;      // 지금 때리는 대상 대신 적 뒷줄을 노리는지

        /// <summary>병사가 노리는 대상이나 적 뒷줄로 특수 탄을 쏜다.</summary>
        /// <param name="context">발동 정보</param>
        public override void Apply(TriggerContext context)
        {
            Unit shooter = context.Event.Unit;
            if (shooter == null || shooter.IsDead || shooter.Caster == null) return;
            ITargetable target = isRearAimed ? null : FindTarget(shooter);
            if (!isRearAimed && target == null) return;
            Vector3 aim = isRearAimed ? context.CastleController.Army.FindRear() : target.Position;
            double damage = shot.SkillDamage * context.Scale * context.OwnerAccount.BlastRate;
            shooter.Caster.Launch(new SkillContext(shooter, shot, damage, aim, target));
        }

        /// <summary>병사가 지금 때리는 대상을 찾는다.</summary>
        /// <param name="shooter">쏘는 병사</param>
        /// <returns>때릴 수 있는 대상, 없으면 null</returns>
        private static ITargetable FindTarget(Unit shooter)
        {
            return shooter.Target != null && shooter.Target.IsTargetable ? shooter.Target : null;
        }

        /// <summary>쏘는 탄과 피해를 쓴다.</summary>
        /// <param name="scale">효과 배율</param>
        /// <returns>예: "폭발 포탄 발사 (공격력의 70%)"</returns>
        public override string Describe(double scale)
        {
            string where = isRearAimed ? "적 뒷줄에 " : string.Empty;
            return $"{where}{shot.DisplayName} 발사 (공격력의 {shot.SkillDamage * scale * 100d:0}%)";
        }
    }
}
