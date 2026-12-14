using System;
using Combat;
using DG.Tweening;
using Enemies;
using Items;
using Stats;
using UnityEngine;

namespace Prototype.Runner
{
    // 러너 전용 적, 플레이어 앞쪽으로 달려들어 몸에 닿으면 큰 피해를 주고 사라진다 (기존 Enemy는 그대로 둔다)
    public class RunnerEnemy : Entity
    {
        private static readonly int OutlineId = Shader.PropertyToID("_Outline");

        private const float PUNCH_SCALE = 0.2f;      // 맞을 때 튀는 크기 비율
        private const float PUNCH_DURATION = 0.15f;  // 튀었다 돌아오는 시간 (초)

        [SerializeField] private Transform targetPoint;   // 맞힐 몸 가운데, 비우면 발밑

        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        private MaterialPropertyBlock block;
        private Vector3 baseScale;
        private Tween punch;

        [SerializeField, Min(0f)] private float moveSpeed = 3f;        // 달려드는 속도 (m/초)
        private float contactRange = 0.8f;   // 이 거리 안에 닿으면 터진다 (m), 스포너가 마차 크기로 정한다
        [SerializeField, Min(0f)] private float contactDamage = 10f;      // 닿았을 때 주는 피해
        [SerializeField, Range(0f, 90f)] private float maxSideAngle = 60f;   // 걷는 방향에서 벌어져 설 수 있는 최대 각도 (도)
        private float carrySpeed;       // 대상이 앞으로 걷는 속도 (m/초), 이만큼 더해 따라온다
        private Vector3 walkDirection;  // 대상이 걷는 방향, 이 방향 ±maxSideAngle 안에서만 선다
        private Entity target;

        private float holdRange;       // 영주: 이 거리에 멈춰 서서 때린다 (0이면 보통 적처럼 닿아 터짐)
        private float strikeWait;      // 영주: 다음 일격까지 남은 시간 (초)
        private const float LORD_STRIKE_INTERVAL = 2f;   // 영주 일격 간격 (초)
        private const float LORD_STRIKE_SCALE = 2f;      // 영주 일격 피해 배율 (닿는 피해 기준)

        public bool IsLord => holdRange > 0f;

        [SerializeField, Min(0f)] private float knockbackDistance = 1.2f;     // 한 번 맞을 때 밀려나는 거리 (m)
        [SerializeField, Min(0.01f)] private float knockbackDuration = 0.15f; // 밀려나는 시간 (초)
        [SerializeField, Min(0f)] private float knockbackCooldown = 0.3f;     // 밀린 뒤 다시 밀리지 않는 시간 (초)
        private Vector3 knockbackVelocity;   // 지금 밀려나는 속도, 0으로 줄어든다
        private float knockbackWait;         // 다시 밀릴 수 있을 때까지 남은 시간 (초)

        public EnemyData Data { get; private set; }

        public event Action<RunnerEnemy> OnContact;   // 몸에 닿아 피해를 주고 사라짐 (보상 없음)

        public override Transform TargetPoint => targetPoint != null ? targetPoint : transform;
        protected override string DefaultStatsKey => Defines.Resource.Data.DEFAULT_ENEMY_STATS;

        /// <summary>원래 크기와 프로퍼티 블록을 준비한다.</summary>
        private void Awake()
        {
            baseScale = transform.localScale;
            block = new MaterialPropertyBlock();
        }

        /// <summary>풀에 돌아갈 때 연출과 투사체를 정리한다.</summary>
        private void OnDisable()
        {
            punch?.Kill();
            transform.localScale = baseScale;
            SetHighlighted(false);
            Caster?.Stop();
            knockbackVelocity = Vector3.zero;
            knockbackWait = 0f;
        }

        /// <summary>데이터 스탯에 체력 배율을 걸고 애니메이션을 준비한다.</summary>
        /// <param name="data">적 데이터</param>
        /// <param name="attackTarget">달려들어 공격할 대상</param>
        /// <param name="scale">거리에 따른 배율</param>
        public void Init(EnemyData data, Entity attackTarget, FloorScale scale)
        {
            Data = data;
            InitStats(data.Stats);
            if (!Mathf.Approximately(scale.Hp, 1f)) Stats.AddModifier(EStatType.MaxHp, new StatModifier(scale.Hp - 1d, EStatModType.PercentMult, this));
            target = attackTarget;
            if (animator != null && data.Animator != null) animator.runtimeAnimatorController = data.Animator;
        }

        /// <summary>대상이 걷는 방향·속도와 닿는 거리를 받아 그 앞쪽에서 따라오게 한다.</summary>
        /// <param name="direction">대상이 걷는 방향</param>
        /// <param name="speed">대상의 전진 속도 (m/초)</param>
        /// <param name="contact">이 거리 안에 닿으면 터진다 (m)</param>
        public void SetFollow(Vector3 direction, float speed, float contact)
        {
            walkDirection = direction;
            carrySpeed = speed;
            contactRange = Mathf.Max(0.3f, contact);
            holdRange = 0f;
        }

        /// <summary>영주로 만든다: 닿아 터지지 않고 마차 앞 일정 거리에 서서 주기적으로 세게 때린다.</summary>
        /// <param name="hold">멈춰 설 거리 (m)</param>
        public void SetLord(float hold)
        {
            holdRange = hold;
            strikeWait = LORD_STRIKE_INTERVAL;
        }

        /// <summary>밀려나는 중이면 밀리기만 하고, 아니면 대상 앞쪽 자리로 달려가 몸에 닿으면 피해를 주고 사라짐을 알린다 (영주는 멈춰 서서 주기적으로 때린다).</summary>
        private void Update()
        {
            if (IsDead || target == null) return;
            float deltaTime = Time.deltaTime;
            knockbackWait -= deltaTime;
            if (knockbackVelocity != Vector3.zero)
            {
                transform.position += knockbackVelocity * deltaTime;
                knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, 2f * knockbackDistance / (knockbackDuration * knockbackDuration) * deltaTime);
                return;
            }
            Vector3 slot = FrontSlot();
            Vector3 toSlot = slot - transform.position;
            toSlot.y = 0f;
            bool chasing = toSlot.magnitude > 0.1f;
            if (chasing) transform.position = Vector3.MoveTowards(transform.position, slot, (moveSpeed + carrySpeed) * deltaTime);
            if (animator != null) animator.SetBool(Defines.AnimatorParam.IsWalkingId, chasing);
            Vector3 toTarget = target.Position - transform.position;
            toTarget.y = 0f;
            if (IsLord)
            {
                strikeWait -= deltaTime;
                if (target.IsDead || strikeWait > 0f || toTarget.magnitude > holdRange + 1f) return;
                strikeWait = LORD_STRIKE_INTERVAL;
                target.TakeDamage(new DamageContext(contactDamage * LORD_STRIKE_SCALE, 1d, EItemGrade.Normal, 1d, 1d, 0d, 1d));
                return;
            }
            if (target.IsDead || toTarget.magnitude > contactRange + 0.3f) return;
            target.TakeDamage(new DamageContext(contactDamage, 1d, EItemGrade.Normal, 1d, 1d, 0d, 1d));   // 계산식 그대로 contactDamage만큼 들어간다
            OnContact?.Invoke(this);
        }

        /// <summary>대상 둘레 닿는 거리 위에서, 지금 방향을 걷는 방향 ±maxSideAngle로 좁힌 자리를 구한다.</summary>
        /// <returns>설 자리 (월드)</returns>
        private Vector3 FrontSlot()
        {
            Vector3 fromTarget = transform.position - target.Position;
            fromTarget.y = 0f;
            float angle = Mathf.Clamp(Vector3.SignedAngle(walkDirection, fromTarget, Vector3.up), -maxSideAngle, maxSideAngle);
            Vector3 slot = target.Position + Quaternion.AngleAxis(angle, Vector3.up) * walkDirection * (IsLord ? holdRange : contactRange);
            slot.y = transform.position.y;
            return slot;
        }

        /// <summary>맞으면 톡 튀고 뒤로 밀려난다.</summary>
        /// <param name="result">받은 피해</param>
        protected override void PlayHitFeedback(DamageResult result)
        {
            punch?.Kill();
            transform.localScale = baseScale;
            punch = transform.DOPunchScale(baseScale * PUNCH_SCALE, PUNCH_DURATION, 6, 0.6f);
            Knockback();
        }

        /// <summary>다시 밀릴 수 있으면 대상 반대쪽으로 밀려나는 속도를 준다.</summary>
        private void Knockback()
        {
            if (knockbackWait > 0f || target == null) return;
            Vector3 away = transform.position - target.Position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f) away = walkDirection;
            knockbackVelocity = away.normalized * (2f * knockbackDistance / knockbackDuration);   // 고르게 줄어들며 정확히 knockbackDistance만큼 간다
            knockbackWait = knockbackCooldown;
        }

        /// <summary>조준 중이면 빨간 아웃라인을 켠다.</summary>
        /// <param name="highlighted">조준 중인지</param>
        public override void SetHighlighted(bool highlighted)
        {
            if (spriteRenderer == null || block == null) return;
            spriteRenderer.GetPropertyBlock(block);
            block.SetFloat(OutlineId, highlighted ? 1f : 0f);
            spriteRenderer.SetPropertyBlock(block);
        }
    }
}
