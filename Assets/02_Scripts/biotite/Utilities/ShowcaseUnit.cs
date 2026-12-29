using System.Collections;
using Skills;
using UnityEngine;

namespace CastleSystem
{
    // 모델 씬에서 병사가 과녁을 공격하는 모습만 보여 준다, 근접 공중군은 내려와 때리고 다시 떠오른다 (피해 없음)
    public class ShowcaseUnit : MonoBehaviour
    {
        private const float MIN_INTERVAL = 0.3f;   // 가장 짧은 공격 간격 (초)

        private const float DIVE_SPEED = 4f;       // 오르내리는 속도 (m/초)
        private const float DIVE_HEIGHT = 0.3f;    // 때릴 때 내려올 높이 (m)
        private const float DIVE_HOLD = 0.4f;      // 때린 뒤 머무는 시간 (초)
        private bool dives;                        // 내려와서 때리는지
        private float flyHeight;                   // 떠 있을 높이

        private SkillVfxData vfx;
        private ShowcaseShooter shooter;
        private Animator animator;
        private float interval;

        /// <summary>공격 VFX·그림과 공격 간격, 내려와 때리는지를 정하고 공격을 시작한다.</summary>
        /// <param name="attackVfx">공격 VFX 데이터</param>
        /// <param name="unitShooter">VFX를 낼 발사기</param>
        /// <param name="unitAnimator">병사 그림</param>
        /// <param name="attackSpeed">초당 공격 횟수</param>
        /// <param name="diveAttack">내려와서 때리는지</param>
        public void Init(SkillVfxData attackVfx, ShowcaseShooter unitShooter, Animator unitAnimator, float attackSpeed, bool diveAttack)
        {
            vfx = attackVfx;
            shooter = unitShooter;
            animator = unitAnimator;
            interval = Mathf.Max(MIN_INTERVAL, attackSpeed > 0f ? 1f / attackSpeed : 1f);
            dives = diveAttack;
            flyHeight = transform.localPosition.y;
            StartCoroutine(AttackLoop());
        }

        /// <summary>간격마다 공격하고, 내려와 때리는 병사는 앞뒤로 오르내린다.</summary>
        /// <returns>코루틴</returns>
        private IEnumerator AttackLoop()
        {
            yield return new WaitForSeconds(Random.value * interval);
            while (true)
            {
                if (dives) yield return MoveTo(DIVE_HEIGHT);
                animator.SetTrigger(Defines.AnimatorParam.AttackId);
                shooter.Fire(vfx);
                if (dives)
                {
                    yield return new WaitForSeconds(DIVE_HOLD);
                    yield return MoveTo(flyHeight);
                }
                yield return new WaitForSeconds(interval);
            }
        }

        /// <summary>그 높이까지 오르내린다.</summary>
        /// <param name="height">갈 높이 (m)</param>
        /// <returns>코루틴</returns>
        private IEnumerator MoveTo(float height)
        {
            Vector3 position = transform.localPosition;
            while (!Mathf.Approximately(position.y, height))
            {
                position.y = Mathf.MoveTowards(position.y, height, DIVE_SPEED * Time.deltaTime);
                transform.localPosition = position;
                yield return null;
            }
        }
    }
}
