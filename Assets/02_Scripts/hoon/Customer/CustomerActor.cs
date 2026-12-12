using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

namespace Customer
{
    // 창구에 걸어오고 떠나는 손님 스프라이트, 외형은 Animator 컨트롤러로 바꾼다
    public class CustomerActor : MonoBehaviour
    {
        [SerializeField] private Transform enterPoint;     // 걸어 들어오기 시작하는 곳
        [SerializeField] private Transform spot;           // 창구 앞에 서는 곳
        [SerializeField] private Transform exitPoint;      // 걸어 나가는 곳
        [SerializeField] private Animator animator;
        [SerializeField] private SpriteRenderer model;
        [SerializeField] private float walkSpeed = 2.2f;   // 초당 이동 거리 (m)

        /// <summary>손님 외형을 바꾼다.</summary>
        /// <param name="look">외형 Animator 컨트롤러</param>
        public void SetLook(RuntimeAnimatorController look)
        {
            animator.runtimeAnimatorController = look;
        }

        /// <summary>입장 지점에 나타나 창구 앞까지 걸어온다.</summary>
        /// <returns>도착하면 완료되는 작업</returns>
        public async UniTask WalkInAsync()
        {
            transform.position = enterPoint.position;
            gameObject.SetActive(true);
            await WalkToAsync(spot.position);
        }

        /// <summary>퇴장 지점까지 걸어가 사라진다.</summary>
        /// <returns>떠나면 완료되는 작업</returns>
        public async UniTask WalkOutAsync()
        {
            await WalkToAsync(exitPoint.position);
            gameObject.SetActive(false);
        }

        /// <summary>걷는 애니메이션으로 목적지까지 이동하고, 카메라 기준 진행 방향으로 스프라이트를 뒤집는다.</summary>
        /// <param name="target">목적지</param>
        /// <returns>도착하면 완료되는 작업</returns>
        private async UniTask WalkToAsync(Vector3 target)
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                model.flipX = Vector3.Dot(target - transform.position, cam.transform.right) < 0f;
            }
            animator.SetBool(Defines.AnimatorParam.IsWalkingId, true);
            float duration = Vector3.Distance(transform.position, target) / walkSpeed;
            Tween move = transform.DOMove(target, duration).SetEase(Ease.Linear);
            await UniTask.WaitUntil(() => !move.IsActive(), cancellationToken: destroyCancellationToken);
            animator.SetBool(Defines.AnimatorParam.IsWalkingId, false);
        }
    }
}
