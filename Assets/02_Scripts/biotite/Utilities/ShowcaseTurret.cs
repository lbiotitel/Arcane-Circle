using System.Collections;
using Skills;
using UnityEngine;

namespace WagonSystem
{
    // 모델 씬에서 포탑이 과녁을 향해 자기 투사체 VFX를 쏘는 모습만 보여 준다 (피해 없음)
    public class ShowcaseTurret : MonoBehaviour
    {
        private const float MIN_INTERVAL = 0.3f;   // 가장 짧은 발사 간격 (초)

        private BasicAttackSkillData attack;
        private Transform head;
        private Transform muzzle;
        private Transform target;
        private TurretMotion motion;   // 발사 동작, 동작이 없는 모형이면 null
        private float interval;
        private float wait;

        /// <summary>쏠 투사체·도는 머리·포구·과녁과 발사 간격을 정한다.</summary>
        /// <param name="attackData">포탑 평타</param>
        /// <param name="headTransform">과녁을 향해 돌 머리, 없으면 null</param>
        /// <param name="muzzleTransform">투사체가 나갈 곳</param>
        /// <param name="targetTransform">과녁</param>
        /// <param name="attackSpeed">초당 공격 횟수</param>
        public void Init(BasicAttackSkillData attackData, Transform headTransform, Transform muzzleTransform, Transform targetTransform, float attackSpeed)
        {
            attack = attackData;
            head = headTransform;
            muzzle = muzzleTransform;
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
            StartCoroutine(Volley(attack.Vfx));
            if (motion != null) motion.Play(attack.Vfx.ShotsPerCast, attack.Vfx.ShotInterval, 1f / interval);
        }

        /// <summary>데이터의 연발 수만큼 간격을 두고 쏜다.</summary>
        /// <param name="vfx">투사체 VFX 데이터</param>
        /// <returns>코루틴</returns>
        private IEnumerator Volley(SkillVfxData vfx)
        {
            for (int i = 0; i < vfx.ShotsPerCast; i++)
            {
                if (i > 0) yield return new WaitForSeconds(vfx.ShotInterval);
                StartCoroutine(Fly(vfx));
            }
        }

        /// <summary>투사체를 궤적대로 과녁까지 날리고 도착 VFX를 낸다.</summary>
        /// <param name="vfx">투사체 VFX 데이터</param>
        /// <returns>코루틴</returns>
        private IEnumerator Fly(SkillVfxData vfx)
        {
            Vector3 from = muzzle != null ? muzzle.position : transform.position;
            Vector3 to = target.position;
            Vector3 jitter = Random.insideUnitSphere * vfx.SpawnSpread;
            GameObject shot = Instantiate(vfx.Prefab, SkillMotion.Evaluate(vfx, from, to, 0f, jitter), Quaternion.LookRotation(to - from));   // 빔은 움직이지 않으니 처음부터 과녁을 본다
            shot.transform.localScale *= vfx.Scale;
            Destroy(shot, vfx.Lifetime);
            for (float time = 0f; time < vfx.Duration && shot != null; time += Time.deltaTime)
            {
                Vector3 next = SkillMotion.Evaluate(vfx, from, to, time / vfx.Duration, jitter);
                if ((next - shot.transform.position).sqrMagnitude > 0.0001f) shot.transform.rotation = Quaternion.LookRotation(next - shot.transform.position);
                shot.transform.position = next;
                yield return null;
            }
            if (vfx.ImpactPrefab == null) yield break;
            GameObject impact = Instantiate(vfx.ImpactPrefab, to, Quaternion.identity);
            impact.transform.localScale *= vfx.ImpactScale;
            Destroy(impact, vfx.ImpactLifetime);
        }
    }
}
