using UnityEngine;

namespace Enemies
{
    // 정해진 구역 안에서 무작위 지점으로 걸어가 잠시 쉬기를 반복하고, 걷는 방향에 맞춰 스프라이트를 좌우로 뒤집는다
    public class WanderMover : MonoBehaviour
    {
        private static readonly int IsWalkingId = Animator.StringToHash("IsWalking");

        [SerializeField, Min(0f)] private float speed = 2f;                     // 걷는 속도 (m/초)
        [SerializeField] private Vector2 idleRange = new Vector2(0.3f, 1.5f);   // 도착 후 쉬는 시간 최소·최대 (초)

        [SerializeField] private SpriteRenderer sprite;   // 방향에 맞춰 뒤집을 스프라이트, 비우면 안 뒤집음
        [SerializeField] private Animator animator;       // 걷는 중인지 알려 줄 애니메이터, 비우면 안 알림

        private Vector3 areaCenter;
        private Vector3 areaSize;
        private Vector3 destination;
        private float idle;   // 남은 쉬는 시간 (초)

        /// <summary>돌아다닐 구역을 받고 잠깐 쉰 뒤 걷기 시작하게 한다.</summary>
        /// <param name="center">구역 중심 (바닥 높이)</param>
        /// <param name="size">구역 크기 (y는 쓰지 않음)</param>
        public void Init(Vector3 center, Vector3 size)
        {
            areaCenter = center;
            areaSize = size;
            destination = transform.position;
            idle = Random.Range(idleRange.x, idleRange.y);
        }

        /// <summary>쉬는 중이면 기다리고, 아니면 목표로 걸어가며 도착하면 새 목표와 쉬는 시간을 정한다.</summary>
        private void Update()
        {
            if (idle > 0f)
            {
                idle -= Time.deltaTime;
                SetWalking(false);
                return;
            }
            Vector3 offset = destination - transform.position;
            if (offset.sqrMagnitude < 0.01f)
            {
                destination = PickPoint();
                idle = Random.Range(idleRange.x, idleRange.y);
                SetWalking(false);
                return;
            }
            SetWalking(true);
            transform.position = Vector3.MoveTowards(transform.position, destination, speed * Time.deltaTime);
            Camera cam = Camera.main;
            if (sprite != null && cam != null) sprite.flipX = Vector3.Dot(offset, cam.transform.right) < 0f;
        }

        /// <summary>애니메이터에 걷는 중인지 알린다.</summary>
        /// <param name="walking">걷는 중인지</param>
        private void SetWalking(bool walking)
        {
            if (animator != null && animator.runtimeAnimatorController != null) animator.SetBool(IsWalkingId, walking);
        }

        /// <summary>구역 안 바닥의 무작위 지점을 고른다.</summary>
        /// <returns>월드 위치</returns>
        private Vector3 PickPoint()
        {
            return areaCenter + new Vector3(Random.Range(-0.5f, 0.5f) * areaSize.x, 0f, Random.Range(-0.5f, 0.5f) * areaSize.z);
        }
    }
}
