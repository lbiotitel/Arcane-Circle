using Combat;
using DG.Tweening;
using Stats;
using UnityEngine;

namespace Enemies
{
    // 전투에 세우는 일반 스프라이트 적, 데이터 스탯으로 체력·공격력을 갖고 공격 간격마다 대상에게 평타를 치며(스킬은 평타 횟수로 충전) 뒤로 뺐다 찌르는 연출을 낸다, 종류별 배율은 자식이 정한다
    public class Enemy : Entity
    {
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private static readonly int PrismId = Shader.PropertyToID("_Prism");
        private static readonly int OutlineId = Shader.PropertyToID("_Outline");

        private const float PUNCH_SCALE = 1.2f;      // 맞을 때 튀는 최대 크기 배율
        private const float PUNCH_DURATION = 0.2f;   // 튀었다 돌아오는 시간 (초)
        private const float POP_IN_DURATION = 0.15f; // 생길 때 0에서 원래 크기로 커지는 시간 (초)
        private const float HP_BAR_GAP = 0.3f;       // 스프라이트 머리 위로 체력 막대를 띄우는 높이 (m)
        private const float FLASH_DURATION = 0.12f;  // 맞았을 때 흰색에서 원래 색으로 돌아오는 시간 (초)

        [SerializeField] private Transform targetPoint;   // 스킬이 맞힐·피해 숫자·보상을 낼 위치 (몸 가운데로 맞춘다), 비우면 자기 위치

        [SerializeField] private Transform model;         // 펀치·팝인·공격 연출로 움직일 루트, 비우면 자기 자신
        private Vector3 modelBaseScale;                   // 펀치가 돌아올 원래 크기
        private Tween scaleTween;                         // 팝인·펀치 크기 연출 (공격 연출과 따로 멈추려고 보관)

        [SerializeField] private SpriteRenderer spriteRenderer;   // 스프라이트 적이면 애니메이션을 그릴 렌더러, 비우면 3D 모델
        [SerializeField] private Animator animator;               // 데이터의 컨트롤러를 끼울 애니메이터
        private RuntimeAnimatorController defaultController;      // 데이터에 컨트롤러가 없을 때 쓸 프리팹 기본값
        [SerializeField] private BoxCollider hitBox;              // 스프라이트 크기에 맞출 클릭·피격 판정

        [SerializeField] private EnemyHpBar hpBar;   // 머리 위 자기 체력 막대, 비우면 표시 안 함

        private MaterialPropertyBlock flashBlock;   // 스프라이트에 피격 흰색 정도·프리즘 여부를 넣을 블록

        [SerializeField] private Vector2 firstAttackDelay = new Vector2(0.5f, 1.5f);   // 생긴 뒤 첫 공격까지 기다리는 시간 최소·최대 (초), 다 같이 쏘지 않게
        [SerializeField, Min(0f)] private float windUpDistance = 0.3f;     // 공격 전에 뒤로 빼는 거리 (m)
        [SerializeField, Min(0f)] private float windUpDuration = 0.12f;
        [SerializeField, Min(0f)] private float lungeDistance = 0.6f;      // 앞으로 찌르는 거리 (m)
        [SerializeField, Min(0f)] private float lungeDuration = 0.08f;
        [SerializeField, Min(0f)] private float recoverDuration = 0.15f;   // 제자리로 돌아오는 시간 (초)
        private Entity target;           // 공격할 대상, Init으로 받는다
        private float attackWait;        // 첫 공격까지 남은 시간 (초)
        private Sequence attackSequence;

        public virtual bool IsPrism => false;
        public virtual double RewardMultiplier => 1d;        // 처치 보상 배율
        protected virtual float HpMultiplier => 1f;          // 데이터 최대 체력에 곱할 배율
        protected virtual float SizeMultiplier => 1f;
        protected virtual bool UsesOwnHpBar => true;         // 머리 위 자기 체력 막대를 쓸지 (보스는 위쪽 큰 막대)
        protected override string DefaultStatsKey => Defines.Resource.Data.DEFAULT_ENEMY_STATS;   // 적은 플레이어와 따로 적 기본 스탯을 쓴다
        public EnemyData Data { get; private set; }
        public FloorScale FloorScale { get; private set; } = FloorScale.One;   // 층 배율, 체력·정수 보상·공격력에 곱한다
        public override Transform TargetPoint => targetPoint != null ? targetPoint : transform;
        private Transform PunchTarget => model != null ? model : transform;

        /// <summary>펀치가 돌아올 크기와 기본 컨트롤러를 기억한다.</summary>
        private void Awake()
        {
            modelBaseScale = PunchTarget.localScale;
            if (animator != null) defaultController = animator.runtimeAnimatorController;
            flashBlock = new MaterialPropertyBlock();
        }

        /// <summary>풀에 돌아갈 때 연출을 멈춰 원래대로 되돌리고 날아가던 투사체를 거둔다.</summary>
        private void OnDisable()
        {
            scaleTween?.Kill();
            PunchTarget.localScale = modelBaseScale;
            StopAttackMotion();
            DOTween.Kill(flashBlock);
            SetFlash(0f);
            SetHighlighted(false);
            Caster?.Stop();
        }

        /// <summary>데이터 스탯에 종류별·층 체력 배율과 층 공격력 배율을 걸고 스킬을 준비한 뒤 톡 커지며 나타난다.</summary>
        /// <param name="data">이번에 맡을 적 데이터</param>
        /// <param name="attackTarget">공격할 대상, 없으면 공격하지 않음</param>
        /// <param name="floorScale">층 배율 (체력·정수·공격력)</param>
        public void Init(EnemyData data, Entity attackTarget, FloorScale floorScale)
        {
            Data = data;
            FloorScale = floorScale;
            InitStats(data.Stats);
            float hpScale = HpMultiplier * floorScale.Hp;
            if (!Mathf.Approximately(hpScale, 1f)) Stats.AddModifier(EStatType.MaxHp, new StatModifier(hpScale - 1d, EStatModType.PercentMult, this));   // 최대치가 늘면 체력도 같이 찬다
            if (!Mathf.Approximately(floorScale.Attack, 1f)) Stats.AddModifier(EStatType.Attack, new StatModifier(floorScale.Attack - 1d, EStatModType.PercentMult, this));
            Caster.SetSkills(data.Skills);
            Caster.SetBasicAttack(data.BasicAttack);
            Caster.BuildIfDirty();
            target = attackTarget;
            attackWait = Random.Range(firstAttackDelay.x, firstAttackDelay.y);
            transform.localScale = Vector3.one * SizeMultiplier;
            ApplyAnimation(data);
            if (hpBar != null) hpBar.Hide();
            OnInit();
            PopIn();
        }

        /// <summary>Init 끝에 종류별로 덧붙일 준비, 자식이 필요하면 바꾼다.</summary>
        protected virtual void OnInit()
        {
        }

        /// <summary>크기 0에서 원래 크기로 톡 커지며 나타난다.</summary>
        private void PopIn()
        {
            scaleTween?.Kill();
            PunchTarget.localScale = Vector3.zero;
            scaleTween = PunchTarget.DOScale(modelBaseScale, POP_IN_DURATION).SetEase(Ease.OutBack);
        }

        /// <summary>스킬 쿨타임·투사체를 돌리며 쓸 수 있는 스킬을 대상에게 쓴다.</summary>
        private void Update()
        {
            if (IsDead) return;
            float deltaTime = Time.deltaTime;
            TickAttack(deltaTime);
        }

        /// <summary>첫 공격 대기가 끝났고 대상이 살아 있으면 평타(와 충전된 스킬)를 치고, 쳤으면 공격 연출을 낸다.</summary>
        /// <param name="deltaTime">지난 프레임 이후 시간 (초)</param>
        private void TickAttack(float deltaTime)
        {
            Caster.Tick(deltaTime);
            if (target == null || target.IsDead) return;
            if (attackWait > 0f)
            {
                attackWait -= deltaTime;
                return;
            }
            Vector3 aim = target.transform.position;
            if (Caster.TryBasicAttack(aim, target, target)) PlayAttack(aim);
        }

        /// <summary>공격 애니메이션을 틀고 모델을 대상 반대쪽으로 뺐다가 대상 쪽으로 찌른 뒤 제자리로 돌린다.</summary>
        /// <param name="aim">공격한 대상 위치</param>
        private void PlayAttack(Vector3 aim)
        {
            if (animator != null) animator.SetTrigger(Defines.AnimatorParam.AttackId);
            Vector3 direction = aim - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            Vector3 local = transform.InverseTransformVector(direction.normalized);   // 크기 배율을 빼고 모델 기준 방향으로
            Transform motionTarget = PunchTarget;
            StopAttackMotion();
            attackSequence = DOTween.Sequence()
                .Append(motionTarget.DOLocalMove(-local * windUpDistance, windUpDuration).SetEase(Ease.OutQuad))
                .Append(motionTarget.DOLocalMove(local * lungeDistance, lungeDuration).SetEase(Ease.InQuad))
                .Append(motionTarget.DOLocalMove(Vector3.zero, recoverDuration).SetEase(Ease.OutQuad));
        }

        /// <summary>진행 중인 공격 연출을 멈추고 모델을 제자리에 둔다.</summary>
        private void StopAttackMotion()
        {
            attackSequence?.Kill();
            attackSequence = null;
            if (model != null) model.localPosition = Vector3.zero;
        }

        /// <summary>튀어 오르고 하얗게 번쩍이며 머리 위 체력 막대를 갱신한다.</summary>
        /// <param name="result">받은 피해</param>
        protected override void PlayHitFeedback(DamageResult result)
        {
            Punch();
            Flash();
            if (UsesOwnHpBar && hpBar != null) hpBar.SetRatio(MaxHp > 0 ? (float)(Hp / MaxHp) : 0f);
        }

        /// <summary>이전 펀치를 원래 크기로 되돌리고 PUNCH_SCALE배까지 튀었다 돌아오게 한다.</summary>
        private void Punch()
        {
            scaleTween?.Kill();
            PunchTarget.localScale = modelBaseScale;
            scaleTween = PunchTarget.DOPunchScale(modelBaseScale * (PUNCH_SCALE - 1f), PUNCH_DURATION, 6, 0.6f);
        }

        /// <summary>스프라이트를 하얗게 칠했다가 FLASH_DURATION 동안 원래 색으로 돌린다. 연달아 맞으면 처음부터 다시 한다.</summary>
        private void Flash()
        {
            if (spriteRenderer == null) return;
            DOTween.Kill(flashBlock);
            DOVirtual.Float(1f, 0f, FLASH_DURATION, SetFlash).SetTarget(flashBlock);
        }

        /// <summary>스프라이트의 피격 흰색 정도를 바꾼다.</summary>
        /// <param name="amount">0 = 원래 색, 1 = 완전히 흰색</param>
        private void SetFlash(float amount)
        {
            if (spriteRenderer == null) return;
            spriteRenderer.GetPropertyBlock(flashBlock);
            flashBlock.SetFloat(FlashAmountId, amount);
            spriteRenderer.SetPropertyBlock(flashBlock);
        }

        /// <summary>조준 중이면 스프라이트에 빨간 아웃라인을 켠다.</summary>
        /// <param name="highlighted">조준 중인지</param>
        public override void SetHighlighted(bool highlighted)
        {
            if (spriteRenderer == null) return;
            spriteRenderer.GetPropertyBlock(flashBlock);
            flashBlock.SetFloat(OutlineId, highlighted ? 1f : 0f);
            spriteRenderer.SetPropertyBlock(flashBlock);
        }

        /// <summary>셰이더의 프리즘 무지개를 켜거나 끈다.</summary>
        /// <param name="prism">켤지</param>
        protected void SetPrism(bool prism)
        {
            if (spriteRenderer == null) return;
            spriteRenderer.GetPropertyBlock(flashBlock);
            flashBlock.SetFloat(PrismId, prism ? 1f : 0f);
            spriteRenderer.SetPropertyBlock(flashBlock);
        }

        /// <summary>데이터의 컨트롤러를 끼워 첫 프레임을 그린 뒤 판정 박스를 스프라이트 크기에 맞춘다.</summary>
        /// <param name="data">적 데이터</param>
        private void ApplyAnimation(EnemyData data)
        {
            if (spriteRenderer == null) return;
            if (animator != null)
            {
                animator.runtimeAnimatorController = data.Animator != null ? data.Animator : defaultController;
                animator.Update(0f);   // 크기를 재기 전에 첫 Idle 프레임을 그려 둔다
            }
            if (spriteRenderer.sprite == null) return;
            spriteRenderer.transform.localPosition = Vector3.zero;   // 피벗이 발이라 그대로 바닥에 선다
            Vector2 size = MeasureBody(spriteRenderer.sprite);
            if (hpBar != null) hpBar.SetAnchor(transform, size.y + HP_BAR_GAP);
            if (targetPoint != null) targetPoint.localPosition = Vector3.up * size.y * 0.5f;   // 발밑이 아니라 몸 가운데를 맞힌다
            if (hitBox == null) return;
            hitBox.size = new Vector3(size.x, size.y, size.x);
            hitBox.center = Vector3.up * size.y * 0.5f;
        }

        /// <summary>Tight 메시 꼭짓점으로 빈 칸을 뺀 실제 몸의 폭과 발에서 머리 끝까지의 키를 잰다.</summary>
        /// <param name="sprite">잴 스프라이트 (피벗이 발)</param>
        /// <returns>(폭, 키) (m)</returns>
        private static Vector2 MeasureBody(Sprite sprite)
        {
            Vector2[] vertices = sprite.vertices;
            float minX = float.MaxValue, maxX = float.MinValue, maxY = 0f;
            foreach (Vector2 v in vertices)
            {
                minX = Mathf.Min(minX, v.x);
                maxX = Mathf.Max(maxX, v.x);
                maxY = Mathf.Max(maxY, v.y);
            }
            return vertices.Length > 0 ? new Vector2(maxX - minX, maxY) : (Vector2)sprite.bounds.size;
        }
    }
}
