using Combat;
using DG.Tweening;
using Enemies;
using UnityEngine;

namespace WagonSystem
{
    // 병사의 모습과 연출, 같은 오브젝트의 병사를 보고 그린다: 나올 때 커지고, 걷고 때리고, 맞으면 번쩍이며 튀고, 쓰러지면 떨어진다
    public class UnitVisual : MonoBehaviour
    {
        [SerializeField] private Animator animator;   // 스프라이트 모형 (Idle·Walk·Attack)
        [SerializeField] private UnitWings wings;
        private SpriteRenderer spriteRenderer;        // 보는 방향으로 뒤집을 그림
        private Unit unit;                            // 보고 그릴 병사

        private const float EMERGE_SCALE = 0.1f;      // 막사에서 나오기 시작할 때 크기 비율
        private const float EMERGE_DURATION = 0.35f;  // 막사에서 나오며 커지는 시간 (초)
        private const float ELITE_SIZE = 1.3f;        // 정예의 크기 배율
        private Vector3 baseScale;

        private const float FACE_THRESHOLD = 0.05f;   // 이보다 좌우 차이가 작으면 보는 방향을 바꾸지 않는다 (m)

        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private const float FLASH_DURATION = 0.12f;   // 맞았을 때 흰색에서 원래 색으로 돌아오는 시간 (초)
        private const float PUNCH_SCALE = 0.2f;       // 맞을 때 튀는 크기 비율
        private const float PUNCH_DURATION = 0.15f;   // 튀었다 돌아오는 시간 (초)
        private const float PUSH_DISTANCE = 0.5f;     // 맞을 때 그림이 뒤로 밀렸다 돌아오는 거리 (크기 1 기준, m)
        [SerializeField] private ParticleSystem hitSpark;   // 맞을 때 튀는 불꽃
        private MaterialPropertyBlock block;
        private Tween flash;
        private Tween punch;
        private Tween push;

        private const float FALL_HEIGHT = 1.5f;        // 쓰러져 떨어지는 높이 (m)
        private const float FALL_DURATION = 0.5f;      // 떨어지는 시간 (초)
        private const float FALL_SPIN = 540f;          // 떨어지며 도는 각도 (도)
        private const float TOPPLE_ANGLE = 90f;        // 지상군이 쓰러지며 눕는 각도 (도)
        private const float FALL_SHRINK_START = 0.6f;  // 떨어지는 시간 중 작아지기 시작하는 때 (비율)

        #region 준비와 정리

        /// <summary>병사의 알림을 받기 시작하고 작게 나와 커진다.</summary>
        private void Awake()
        {
            unit = GetComponent<Unit>();
            spriteRenderer = animator.GetComponent<SpriteRenderer>();
            block = new MaterialPropertyBlock();
            unit.OnAttacked += PlayAttack;
            unit.OnDamaged += HandleDamaged;
            unit.OnPromoted += HandlePromoted;
            unit.OnFell += Fall;
            baseScale = transform.localScale;
            transform.localScale = baseScale * EMERGE_SCALE;
            PlayGrow();
        }

        /// <summary>남은 피격 연출을 끝낸다.</summary>
        private void OnDisable()
        {
            flash?.Kill();
            punch?.Kill();
            push?.Kill();
        }

        /// <summary>병사의 알림을 그만 받는다.</summary>
        private void OnDestroy()
        {
            if (unit == null) return;
            unit.OnAttacked -= PlayAttack;
            unit.OnDamaged -= HandleDamaged;
            unit.OnPromoted -= HandlePromoted;
            unit.OnFell -= Fall;
        }

        /// <summary>막사 기물의 병사 그림·날개·크기로 바꾼다 (날개를 다는 공중군만 날개를 단다).</summary>
        /// <param name="piece">병사의 모습을 가진 막사 기물</param>
        /// <param name="size">크기 배율</param>
        /// <param name="move">이 병사의 이동</param>
        public void SetLook(BarracksPieceData piece, float size, EUnitMove move)
        {
            if (piece.UnitAnimator != null) animator.runtimeAnimatorController = piece.UnitAnimator;
            wings.SetFaction(piece.Faction);
            wings.enabled = move == EUnitMove.Flying;
            wings.Renderer.enabled = wings.enabled;
            float scale = piece.UnitScale * size;
            if (scale != 1f) Grow(scale);
        }

        #endregion

        #region 움직임과 방향

        /// <summary>병사의 걷기·방향·상태이상 색을 그림에 옮긴다.</summary>
        private void LateUpdate()
        {
            animator.SetBool(Defines.AnimatorParam.IsWalkingId, unit.IsWalking);
            Face(unit.Facing);
            spriteRenderer.color = StatusStyle.GetColor(unit.Status);
        }

        /// <summary>바라볼 곳이 화면 왼쪽이면 그림을 뒤집는다 (그림은 오른쪽을 본다).</summary>
        /// <param name="direction">바라볼 방향</param>
        private void Face(Vector3 direction)
        {
            Camera cam = Camera.main;
            if (cam == null) return;
            float side = Vector3.Dot(direction, cam.transform.right);
            if (Mathf.Abs(side) > FACE_THRESHOLD) spriteRenderer.flipX = side < 0f;
        }

        #endregion

        #region 커지기와 공격

        /// <summary>원래 크기에 배율을 곱하고 그 크기까지 커지게 한다.</summary>
        /// <param name="factor">곱할 배율</param>
        private void Grow(float factor)
        {
            baseScale *= factor;
            PlayGrow();
        }

        /// <summary>지금 크기에서 원래 크기까지 커지게 한다.</summary>
        private void PlayGrow()
        {
            punch?.Kill();
            punch = transform.DOScale(baseScale, EMERGE_DURATION).SetEase(Ease.OutBack);
        }

        /// <summary>공격 동작을 튼다.</summary>
        private void PlayAttack()
        {
            animator.SetTrigger(Defines.AnimatorParam.AttackId);
        }

        /// <summary>정예가 되면 커진다.</summary>
        private void HandlePromoted()
        {
            Grow(ELITE_SIZE);
        }

        #endregion

        #region 맞고 쓰러지기

        /// <summary>맞으면 상대 요새 반대쪽으로 튀는 연출을 한다.</summary>
        /// <param name="entity">맞은 병사</param>
        /// <param name="result">받은 피해</param>
        private void HandleDamaged(Entity entity, DamageResult result)
        {
            PlayHit(unit.GetKnockbackDirection());
        }

        /// <summary>맞으면 톡 튀고 그림이 뒤로 살짝 밀리며 하얗게 번쩍이고 불꽃이 튄다.</summary>
        /// <param name="away">그림이 밀릴 방향 (월드)</param>
        private void PlayHit(Vector3 away)
        {
            punch?.Kill();
            transform.localScale = baseScale;
            punch = transform.DOPunchScale(baseScale * PUNCH_SCALE, PUNCH_DURATION, 6, 0.6f);
            push?.Kill();
            animator.transform.localPosition = Vector3.zero;
            push = animator.transform.DOPunchPosition(transform.InverseTransformDirection(away) * PUSH_DISTANCE, PUNCH_DURATION, 1, 0f);
            hitSpark.Play();
            flash?.Kill();
            flash = DOVirtual.Float(1f, 0f, FLASH_DURATION, SetFlash).SetLink(gameObject);   // 쓰러진 뒤 시작돼도 사라질 때 함께 멈춘다
        }

        /// <summary>공중군은 빙글 돌며 떨어지고 지상군은 옆으로 넘어진 뒤 작아져 사라진다.</summary>
        private void Fall()
        {
            enabled = false;   // 병사를 그만 따라 그리고 남은 피격 연출을 끝낸다
            bool isWalker = unit.IsWalker;
            SetFlash(0f);
            animator.enabled = false;
            wings.enabled = false;
            Transform model = animator.transform;
            model.GetComponent<SpriteBillboard>().enabled = false;
            Quaternion facing = model.rotation;
            float turn = (Random.value < 0.5f ? -1f : 1f) * (isWalker ? TOPPLE_ANGLE : FALL_SPIN);
            DOTween.Sequence().SetLink(gameObject)
                .Append(transform.DOMoveY(isWalker ? 0f : -FALL_HEIGHT, FALL_DURATION).SetRelative().SetEase(Ease.InQuad))
                .Join(DOVirtual.Float(0f, turn, FALL_DURATION, angle => model.rotation = facing * Quaternion.Euler(0f, 0f, angle)))
                .Insert(FALL_DURATION * FALL_SHRINK_START, transform.DOScale(0f, FALL_DURATION * (1f - FALL_SHRINK_START)))
                .OnComplete(() => Destroy(gameObject));
        }

        /// <summary>몸과 날개의 피격 흰색 정도를 바꾼다.</summary>
        /// <param name="amount">0 = 원래 색, 1 = 완전히 흰색</param>
        private void SetFlash(float amount)
        {
            SetFlash(spriteRenderer, amount);
            SetFlash(wings.Renderer, amount);
        }

        /// <summary>그림 하나의 피격 흰색 정도를 바꾼다.</summary>
        /// <param name="renderer">몸이나 날개 그림</param>
        /// <param name="amount">0 = 원래 색, 1 = 완전히 흰색</param>
        private void SetFlash(SpriteRenderer renderer, float amount)
        {
            renderer.GetPropertyBlock(block);
            block.SetFloat(FlashAmountId, amount);
            renderer.SetPropertyBlock(block);
        }

        #endregion
    }
}
