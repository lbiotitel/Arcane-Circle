using Skills;
using UnityEngine;

namespace CastleSystem
{
    // 모델 씬에서 포탑이 과녁을 향해 자기 투사체 VFX를 쏘는 모습만 보여 준다 (피해 없음)
    public class ShowcaseTurret : MonoBehaviour
    {
        private const float MIN_INTERVAL = 0.3f;   // 가장 짧은 발사 간격 (초)

        private BasicAttackSkillData attack;
        private Transform head;
        private ShowcaseShooter shooter;
        private Transform target;
        private TurretMotion motion;   // 발사 동작, 동작이 없는 모형이면 null
        private float interval;
        private float wait;

        /// <summary>쏠 투사체·도는 머리·발사기·과녁과 발사 간격을 정한다.</summary>
        /// <param name="attackData">포탑 평타</param>
        /// <param name="headTransform">과녁을 향해 돌 머리, 없으면 null</param>
        /// <param name="turretShooter">투사체를 날릴 발사기</param>
        /// <param name="targetTransform">과녁</param>
        /// <param name="attackSpeed">초당 공격 횟수</param>
        public void Init(BasicAttackSkillData attackData, Transform headTransform, ShowcaseShooter turretShooter, Transform targetTransform, float attackSpeed)
        {
            attack = attackData;
            head = headTransform;
            shooter = turretShooter;
            target = targetTransform;
            motion = GetComponentInChildren<TurretMotion>();
            interval = Mathf.Max(MIN_INTERVAL, attackSpeed > 0f ? 1f / attackSpeed : 1f);
            wait = Random.value * interval;
        }

        /// <summary>머리를 과녁으로 돌리고 간격마다 한 번(연발이면 여러 발) 쏜다.</summary>
        private void Update()
        {
            if (target == null) return;
            if (head != null)
            {
                Vector3 look = target.position - head.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.001f) head.rotation = Quaternion.LookRotation(look);
            }
            wait -= Time.deltaTime;
            if (wait > 0f) return;
            wait = interval;
            if (attack == null || attack.Vfx == null || attack.Vfx.Prefab == null) return;
            shooter.Fire(attack.Vfx);
            if (motion != null) motion.Play(attack.Vfx.ShotsPerCast, attack.Vfx.ShotInterval, 1f / interval);
        }
    }
}
