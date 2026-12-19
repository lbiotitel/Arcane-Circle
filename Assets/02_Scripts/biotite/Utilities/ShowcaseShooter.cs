using System.Collections;
using Skills;
using UnityEngine;

namespace WagonSystem
{
    // 모델 씬에서 평타 VFX를 전투와 같은 크기로 과녁까지 날리고 명중 VFX를 낸다 (피해 없음)
    public class ShowcaseShooter : MonoBehaviour
    {
        private Transform muzzle;
        private Transform target;

        /// <summary>VFX가 나갈 곳과 과녁을 정한다.</summary>
        /// <param name="muzzleTransform">VFX가 나갈 곳</param>
        /// <param name="targetTransform">과녁</param>
        public void Init(Transform muzzleTransform, Transform targetTransform)
        {
            muzzle = muzzleTransform;
            target = targetTransform;
        }

        /// <summary>한 번 공격한다 (연발이면 여러 발).</summary>
        /// <param name="vfx">공격 VFX 데이터</param>
        public void Fire(SkillVfxData vfx)
        {
            StartCoroutine(Volley(vfx));
        }

        /// <summary>데이터의 연발 수만큼 간격을 두고 쏜다.</summary>
        /// <param name="vfx">공격 VFX 데이터</param>
        /// <returns>코루틴</returns>
        private IEnumerator Volley(SkillVfxData vfx)
        {
            for (int i = 0; i < vfx.ShotsPerCast; i++)
            {
                if (i > 0) yield return new WaitForSeconds(vfx.ShotInterval);
                StartCoroutine(Fly(vfx));
            }
        }

        /// <summary>VFX를 궤적대로 과녁까지 날리고 도착 VFX를 낸다.</summary>
        /// <param name="vfx">공격 VFX 데이터</param>
        /// <returns>코루틴</returns>
        private IEnumerator Fly(SkillVfxData vfx)
        {
            Vector3 from = muzzle.position;
            Vector3 to = target.position;
            Vector3 jitter = Random.insideUnitSphere * vfx.SpawnSpread;
            GameObject shot = SkillCaster.CreateVfx(vfx.Prefab, vfx.Scale);
            shot.transform.position = SkillMotion.Evaluate(vfx, from, to, 0f, jitter, false);
            if (vfx.MotionType != ESkillMotionType.Impact) shot.transform.rotation = Quaternion.LookRotation(to - from);   // 빔은 움직이지 않으니 처음부터 과녁을 본다
            Destroy(shot, vfx.Lifetime);
            for (float time = 0f; time < vfx.Duration && shot != null; time += Time.deltaTime)
            {
                Vector3 next = SkillMotion.Evaluate(vfx, from, to, time / vfx.Duration, jitter, false);
                if ((next - shot.transform.position).sqrMagnitude > 0.0001f) shot.transform.rotation = Quaternion.LookRotation(next - shot.transform.position);
                shot.transform.position = next;
                yield return null;
            }
            if (vfx.ImpactPrefab == null) yield break;
            GameObject impact = SkillCaster.CreateVfx(vfx.ImpactPrefab, vfx.ImpactScale);
            impact.transform.position = to;
            Destroy(impact, vfx.ImpactLifetime);
        }
    }
}
