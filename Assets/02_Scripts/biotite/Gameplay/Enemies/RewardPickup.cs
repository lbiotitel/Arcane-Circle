using System;
using DG.Tweening;
using UnityEngine;

namespace Enemies
{
    // 부서진 자리에 흩뿌려졌다가 lifetime 뒤 플레이어 쪽으로 빨려 들어와 닿으면 알리는 보상 조각 (무엇을 주는지는 스포너가 정한다)
    public class RewardPickup : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer iconRenderer;   // 전리품 아이콘을 그릴 빌보드, 정수 조각은 비워 둔다

        [SerializeField] private float scatterRadius = 1.2f;    // 흩어지는 반경
        [SerializeField] private float jumpPower = 1f;          // 흩어질 때 튀는 높이
        [SerializeField] private float scatterDuration = 0.45f;
        private float waitTime;     // 쫓기 시작까지 남은 시간

        [SerializeField] private float startSpeed = 2f;          // 쫓기 시작 속도
        [SerializeField] private float acceleration = 30f;       // 쫓는 동안 초당 늘어나는 속도
        private Transform target;
        private float targetHeight;   // target 위치에 더할 높이
        private float speed;
        private bool chasing;

        [SerializeField] private float arriveDistance = 0.25f;   // 이 거리 안이면 도착
        [SerializeField] private float arriveScale = 0.3f;       // 도착 직전 크기 비율 (다가올수록 작아짐)
        private float chaseStartDistance;   // 쫓기 시작할 때 거리 (작아지는 비율 기준)
        private Vector3 baseScale;

        public event Action<RewardPickup> OnArrived;

        /// <summary>원래 크기를 기억한다.</summary>
        private void Awake()
        {
            baseScale = transform.localScale;
        }

        /// <summary>아이콘 빌보드의 스프라이트를 바꾼다.</summary>
        /// <param name="icon">그릴 아이콘</param>
        public void SetIcon(Sprite icon)
        {
            if (iconRenderer != null) iconRenderer.sprite = icon;
        }

        /// <summary>from에서 주변으로 흩뿌리고, lifetime 뒤 target을 쫓게 한다.</summary>
        /// <param name="from">흩어지기 시작할 위치</param>
        /// <param name="chaseTarget">쫓아갈 대상</param>
        /// <param name="chaseHeight">대상 위치에서 위로 더할 높이</param>
        /// <param name="lifetime">흩어진 뒤 쫓기 전까지 머무는 시간</param>
        public void Launch(Vector3 from, Transform chaseTarget, float chaseHeight, float lifetime)
        {
            target = chaseTarget;
            targetHeight = chaseHeight;
            transform.position = from;
            Vector2 offset = UnityEngine.Random.insideUnitCircle * scatterRadius;
            Vector3 landing = new Vector3(from.x + offset.x, from.y * 0.5f, from.z + offset.y);
            waitTime = scatterDuration + lifetime * UnityEngine.Random.Range(0.8f, 1.2f);   // 조각마다 출발이 조금씩 다르게
            speed = startSpeed;
            chasing = false;
            transform.localScale = baseScale;
            transform.DOKill();
            transform.DOJump(landing, jumpPower, 1, scatterDuration).SetEase(Ease.OutQuad);
        }

        /// <summary>대기 시간이 지나면 가속하며 대상을 쫓고, 닿으면 알린다.</summary>
        private void Update()
        {
            if (!chasing)
            {
                waitTime -= Time.deltaTime;
                if (waitTime > 0f)
                {
                    return;
                }
                chasing = true;
                transform.DOKill();
                chaseStartDistance = Mathf.Max(Vector3.Distance(transform.position, ChasePoint()), 0.01f);
            }
            Vector3 chasePoint = ChasePoint();
            speed += acceleration * Time.deltaTime;
            transform.position = Vector3.MoveTowards(transform.position, chasePoint, speed * Time.deltaTime);
            float distance = Vector3.Distance(transform.position, chasePoint);
            transform.localScale = baseScale * Mathf.Lerp(arriveScale, 1f, distance / chaseStartDistance);
            if (distance <= arriveDistance)
            {
                OnArrived?.Invoke(this);
            }
        }

        /// <summary>쫓아갈 지점: 대상 위치에서 높이만 더한 곳.</summary>
        /// <returns>월드 위치</returns>
        private Vector3 ChasePoint()
        {
            return target.position + Vector3.up * targetHeight;
        }

        /// <summary>풀에 돌아갈 때 남은 트윈을 멈춘다.</summary>
        private void OnDisable()
        {
            transform.DOKill();
        }
    }
}
