using System.Collections.Generic;
using Combat;
using DG.Tweening;
using Skills;
using Stats;
using UnityEngine;

namespace WagonSystem
{
    // 막사가 부른 작은 병사, 정해진 시간 동안 가장 가까운 상대 전투원(병사·마차)에게 진군해 평타를 치고, 시간이 끝나거나 쓰러지면 사라진다 (공격력은 마차를 따른다)
    public class RunnerEscort : Entity
    {
        private const float MOVE_SPEED = 4f;   // 움직이는 속도 (m/초)
        private const float FACE_THRESHOLD = 0.05f;   // 이보다 좌우 차이가 작으면 보는 방향을 바꾸지 않는다 (m)

        private IReadOnlyList<Entity> hostiles;   // 상대 진영 전투원
        private float range;
        private float lifeLeft;
        private readonly object statSource = new object();

        [SerializeField] private Animator animator;   // 스프라이트 모형 (Idle·Walk·Attack)
        private SpriteRenderer spriteRenderer;        // 보는 방향으로 뒤집을 그림

        public bool Expired => lifeLeft <= 0f || IsDead;

        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private const float FLASH_DURATION = 0.12f;   // 맞았을 때 흰색에서 원래 색으로 돌아오는 시간 (초)
        private const float PUNCH_SCALE = 0.2f;       // 맞을 때 튀는 크기 비율
        private const float PUNCH_DURATION = 0.15f;   // 튀었다 돌아오는 시간 (초)
        private MaterialPropertyBlock block;
        private Vector3 baseScale;
        private Tween flash;
        private Tween punch;

        private const float KNOCKBACK_DISTANCE = 1.2f;    // 한 번 밀려나는 거리 (m)
        private const float KNOCKBACK_DURATION = 0.15f;   // 밀려나는 시간 (초)
        private Vector3 knockbackVelocity;   // 지금 밀려나는 속도, 0으로 줄어든다

        /// <summary>원래 크기와 프로퍼티 블록을 준비한다.</summary>
        private void Awake()
        {
            baseScale = transform.localScale;
            block = new MaterialPropertyBlock();
        }

        /// <summary>남은 피격 연출을 끝낸다.</summary>
        private void OnDisable()
        {
            flash?.Kill();
            punch?.Kill();
        }

        /// <summary>평타·노릴 상대·공격 거리·싸우는 시간을 받아 스탯과 시전기를 만든다.</summary>
        /// <param name="attack">병사 평타</param>
        /// <param name="targets">노릴 상대 전투원 목록</param>
        /// <param name="attackRange">공격 거리 (m)</param>
        /// <param name="lifetime">싸우는 시간 (초)</param>
        public void Init(BasicAttackSkillData attack, IReadOnlyList<Entity> targets, float attackRange, float lifetime)
        {
            hostiles = targets;
            range = attackRange;
            lifeLeft = lifetime;
            InitStats(new StatBlock());
            Stats.Increase(EStatType.Hp, MaxHp);
            Caster.SetSkills(new List<SkillData>());
            Caster.SetBasicAttack(attack);
            Caster.BuildIfDirty();
        }

        /// <summary>스프라이트 모형의 애니메이션을 정한다, 없으면 스프라이트 모형을 숨긴다.</summary>
        /// <param name="controller">병사 애니메이터 컨트롤러</param>
        public void SetLook(RuntimeAnimatorController controller)
        {
            if (animator == null) return;
            animator.gameObject.SetActive(controller != null);
            if (controller != null) animator.runtimeAnimatorController = controller;
            spriteRenderer = animator.GetComponent<SpriteRenderer>();
        }

        /// <summary>공격력을 마차와 같게 맞추고 막사가 주는 스탯을 다시 건다.</summary>
        /// <param name="wagonAttack">마차 공격력</param>
        /// <param name="bonuses">걸 스탯 (막사 자기 스탯·이웃 보너스)</param>
        public void Configure(double wagonAttack, IReadOnlyList<EquipmentStat> bonuses)
        {
            Stats.RemoveModifier(statSource);
            AddBonuses(Stats, wagonAttack, bonuses, statSource);
        }

        /// <summary>나가기 전 병사의 스탯을 미리 계산한다 (툴팁용).</summary>
        /// <param name="wagonAttack">마차 공격력</param>
        /// <param name="bonuses">걸 스탯</param>
        /// <returns>병사가 나가면 가질 스탯</returns>
        public static StatContainer PreviewStats(double wagonAttack, IReadOnlyList<EquipmentStat> bonuses)
        {
            DefaultStats defaults = Managers.Resource.Get<DefaultStats>(Defines.Resource.Data.DEFAULT_STATS);
            StatContainer preview = new StatBlock().CreateStats(defaults != null ? defaults.Stats : null);
            AddBonuses(preview, wagonAttack, bonuses, preview);
            return preview;
        }

        /// <summary>공격력을 마차와 같게 맞추고 막사가 주는 스탯을 더한다.</summary>
        /// <param name="target">걸 스탯</param>
        /// <param name="wagonAttack">마차 공격력</param>
        /// <param name="bonuses">더할 스탯</param>
        /// <param name="source">수정자 출처</param>
        private static void AddBonuses(StatContainer target, double wagonAttack, IReadOnlyList<EquipmentStat> bonuses, object source)
        {
            target.AddModifier(EStatType.Attack, new StatModifier(wagonAttack - target.GetValue(EStatType.Attack), EStatModType.Flat, source));
            foreach (EquipmentStat stat in bonuses) target.AddModifier(stat.Type, new StatModifier(stat.Value, stat.ModType, source));
        }

        /// <summary>시간을 줄이고, 가장 가까운 상대에게 진군해 닿는 거리(마차면 몸 둘레까지) 안이면 평타를 친다.</summary>
        private void Update()
        {
            Caster.Tick(Time.deltaTime);
            lifeLeft -= Time.deltaTime;
            if (Expired || hostiles == null) return;
            if (knockbackVelocity != Vector3.zero)
            {
                transform.position += knockbackVelocity * Time.deltaTime;
                knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, 2f * KNOCKBACK_DISTANCE / (KNOCKBACK_DURATION * KNOCKBACK_DURATION) * Time.deltaTime);
                return;
            }
            Entity target = FindTarget();
            if (target == null) return;
            Vector3 offset = target.Position - transform.position;
            offset.y = 0f;
            float stop = range * 0.8f + target.BodyRadius;
            bool moving = offset.magnitude > stop;
            if (moving) transform.position += offset.normalized * Mathf.Min(MOVE_SPEED * Time.deltaTime, offset.magnitude - stop);
            if (offset.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(offset);
            bool attacked = offset.magnitude <= range + target.BodyRadius && Caster.TryBasicAttack(target.Position, target, null);
            UpdateAnimation(attacked);
            UpdateFacing(offset);
        }

        /// <summary>바라볼 곳이 화면 왼쪽이면 그림을 뒤집는다 (그림은 오른쪽을 본다).</summary>
        /// <param name="offset">나에서 바라볼 곳까지</param>
        private void UpdateFacing(Vector3 offset)
        {
            Camera cam = Camera.main;
            if (spriteRenderer == null || cam == null) return;
            float side = Vector3.Dot(offset, cam.transform.right);
            if (Mathf.Abs(side) > FACE_THRESHOLD) spriteRenderer.flipX = side < 0f;
        }

        /// <summary>달리는 마차들과 나란히 가야 하니 늘 걷는 동작을 두고, 평타가 나갔으면 공격 동작을 튼다.</summary>
        /// <param name="attacked">이번 프레임에 평타가 나갔는지</param>
        private void UpdateAnimation(bool attacked)
        {
            if (animator == null || !animator.isActiveAndEnabled) return;
            animator.SetBool(Defines.AnimatorParam.IsWalkingId, true);
            if (attacked) animator.SetTrigger(Defines.AnimatorParam.AttackId);
        }

        /// <summary>맞으면 톡 튀고 하얗게 번쩍이며, 넉백이 터졌으면 보던 반대쪽으로 밀려난다.</summary>
        /// <param name="result">받은 피해</param>
        protected override void PlayHitFeedback(DamageResult result)
        {
            punch?.Kill();
            transform.localScale = baseScale;
            punch = transform.DOPunchScale(baseScale * PUNCH_SCALE, PUNCH_DURATION, 6, 0.6f);
            flash?.Kill();
            flash = DOVirtual.Float(1f, 0f, FLASH_DURATION, SetFlash);
            if (result.IsKnockback && knockbackVelocity == Vector3.zero) knockbackVelocity = -transform.forward * (2f * KNOCKBACK_DISTANCE / KNOCKBACK_DURATION);
        }

        /// <summary>스프라이트의 피격 흰색 정도를 바꾼다.</summary>
        /// <param name="amount">0 = 원래 색, 1 = 완전히 흰색</param>
        private void SetFlash(float amount)
        {
            if (spriteRenderer == null) return;
            spriteRenderer.GetPropertyBlock(block);
            block.SetFloat(FlashAmountId, amount);
            spriteRenderer.SetPropertyBlock(block);
        }

        /// <summary>가장 가까운 살아 있는 상대 전투원을 찾는다 (마차는 몸 둘레 기준).</summary>
        /// <returns>노릴 상대, 없으면 null</returns>
        private Entity FindTarget()
        {
            float nearestSqr = float.MaxValue;
            Entity nearest = null;
            foreach (Entity enemy in hostiles)
            {
                if (enemy == null || !enemy.IsTargetable) continue;
                float gap = Mathf.Max(0f, (enemy.Position - transform.position).magnitude - enemy.BodyRadius);
                float sqr = gap * gap;
                if (sqr >= nearestSqr) continue;
                nearestSqr = sqr;
                nearest = enemy;
            }
            return nearest;
        }
    }
}
