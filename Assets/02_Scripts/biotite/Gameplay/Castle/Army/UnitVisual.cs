using Combat;
using DG.Tweening;
using Enemies;
using SettingsSystem;
using UnityEngine;

namespace CastleSystem
{
    // 병사의 모습과 연출, 같은 오브젝트의 병사를 보고 그리고, 병사가 꺼져 있으면 받은 대로 그린다: 나올 때 커지고, 걷고 때리고, 맞으면 번쩍이고 넉백에는 튀고, 쓰러지면 떨어진다
    public class UnitVisual : MonoBehaviour
    {
        [SerializeField] private Animator animator;   // 스프라이트 모형 (Idle·Walk·Attack)
        private SpriteRenderer spriteRenderer;        // 보는 방향으로 뒤집을 그림
        private Unit unit;                            // 보고 그릴 병사

        private const float EMERGE_SCALE = 0.1f;      // 막사에서 나오기 시작할 때 크기 비율
        private const float EMERGE_DURATION = 0.35f;  // 막사에서 나오며 커지는 시간 (초)
        private Vector3 baseScale;

        private const float GIANT_FALL_SLOW = 3f;     // 거대 병사가 쓰러지는 시간 배율
        private const float GIANT_FLASH = 0.35f;      // 거대 병사가 맞을 때 하얘지는 정도

        private const float FACE_THRESHOLD = 0.05f;   // 이보다 좌우 차이가 작으면 보는 방향을 바꾸지 않는다 (m)

        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
        private const float FLASH_DURATION = 0.12f;   // 맞았을 때 흰색에서 원래 색으로 돌아오는 시간 (초)
        private const float BLESS_SCALE = 0.35f;      // 시작 효과를 받아 튀는 크기 비율
        private const float BLESS_DURATION = 0.4f;    // 시작 효과를 받아 빛나는 시간 (초)
        private const float PUNCH_SCALE = 0.2f;       // 넉백에 튀는 크기 비율
        private const float PUNCH_DURATION = 0.15f;   // 튀었다 돌아오는 시간 (초)
        private const float PUSH_DISTANCE = 0.5f;     // 넉백에 그림이 뒤로 밀렸다 돌아오는 거리 (크기 1 기준, m)
        [SerializeField] private ParticleSystem hitSpark;   // 맞을 때 튀는 불꽃
        private static readonly int OutlineId = Shader.PropertyToID("_Outline");   // 적 병사에 두르는 빨간 외곽선
        private MaterialPropertyBlock block;
        private Tween flash;
        private Tween punch;
        private Tween push;

        private StatusData status;            // 지금 보이는 상태이상, 없으면 null
        private ParticleSystem statusVfx;     // 지금 나오는 상태이상 파티클, 없으면 null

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
            unit.OnGrown += Grow;
            unit.OnFell += HandleFell;
            unit.OnSideChanged += HandleSideChanged;
            baseScale = transform.localScale;
            transform.localScale = baseScale * EMERGE_SCALE;
            PlayGrow();
        }

        /// <summary>남은 피격 연출과 상태이상 파티클을 끝낸다.</summary>
        private void OnDisable()
        {
            flash?.Kill();
            punch?.Kill();
            push?.Kill();
            StopStatusVfx();
        }

        /// <summary>병사의 알림을 그만 받는다.</summary>
        private void OnDestroy()
        {
            if (unit == null) return;
            unit.OnAttacked -= PlayAttack;
            unit.OnDamaged -= HandleDamaged;
            unit.OnGrown -= Grow;
            unit.OnFell -= HandleFell;
            unit.OnSideChanged -= HandleSideChanged;
        }

        /// <summary>병사 그림과 크기를 자기 병사 데이터에 맞추고 적이면 외곽선을 두른다 (병사를 준비한 뒤 부른다).</summary>
        public void RefreshLook()
        {
            SetLook(unit.Data, unit.Size);
            HandleSideChanged(unit);
        }

        /// <summary>병사 데이터의 그림과 크기, 공격이 나가는 자리로 맞춘다.</summary>
        /// <param name="data">병사 데이터</param>
        /// <param name="size">크기 배율</param>
        public void SetLook(UnitData data, float size)
        {
            if (data.Animator != null) animator.runtimeAnimatorController = data.Animator;
            else if (data.Icon != null) ShowStill(data.Icon);
            unit.CastPoint.localPosition = data.FireOffset;
            if (size != 1f) Grow(size);
        }

        /// <summary>지금 적 편이면 외곽선을 켜고 아니면 끈다.</summary>
        /// <param name="changed">편을 볼 병사</param>
        private void HandleSideChanged(Unit changed)
        {
            SetOutline(changed.IsEnemy);
        }

        /// <summary>적을 알리는 외곽선을 켜거나 끈다.</summary>
        /// <param name="isEnemy">적 편인지</param>
        public void SetOutline(bool isEnemy)
        {
            SetShaderValue(OutlineId, isEnemy ? 1f : 0f);
        }

        #endregion

        #region 움직임과 방향

        /// <summary>움직이지 않는 그림 하나로 보인다 (방책·허수아비).</summary>
        /// <param name="picture">보일 그림</param>
        private void ShowStill(Sprite picture)
        {
            animator.enabled = false;
            spriteRenderer.sprite = picture;
        }

        /// <summary>병사의 걷기·방향·상태이상을 그림에 옮기고, 공격 동작이 끝났는지 병사에 적는다.</summary>
        private void LateUpdate()
        {
            if (!unit.enabled) return;   // 싸우지 않는 병사는 받은 대로만 그린다
            Move(unit.IsWalking, unit.Facing);
            unit.IsAttacking = animator.enabled && animator.GetCurrentAnimatorStateInfo(0).shortNameHash == Defines.AnimatorParam.AttackId;
            ShowStatus(unit.Status.FindTop());
        }

        /// <summary>걷는 동작을 맞추고 그쪽을 바라본다.</summary>
        /// <param name="isWalking">걷는 중인지</param>
        /// <param name="direction">바라볼 방향</param>
        public void Move(bool isWalking, Vector3 direction)
        {
            if (animator.enabled) animator.SetBool(Defines.AnimatorParam.IsWalkingId, isWalking);
            Face(direction);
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

        #region 상태이상

        /// <summary>상태이상이 바뀌었으면 색을 입히고 파티클을 바꾼다 (효과 양이 줄임이면 색만).</summary>
        /// <param name="next">보일 상태이상, 없으면 null</param>
        public void ShowStatus(StatusData next)
        {
            if (status == next) return;
            status = next;
            spriteRenderer.color = status != null ? status.Color : Color.white;
            StopStatusVfx();
            if (status == null || status.VfxPrefab == null || Managers.Settings.Graphics.Effects == EEffectAmount.Low) return;
            statusVfx = Instantiate(status.VfxPrefab, transform);
        }

        /// <summary>파티클을 새로 내보내기를 멈춘다 (남은 알갱이가 사라지면 프리팹 설정대로 스스로 없어진다).</summary>
        private void StopStatusVfx()
        {
            if (statusVfx != null) statusVfx.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            statusVfx = null;
        }

        #endregion

        #region 커지기와 공격

        /// <summary>원래 크기에 배율을 곱하고 그 크기까지 커지게 한다.</summary>
        /// <param name="factor">곱할 배율</param>
        public void Grow(float factor)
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

        /// <summary>시작 효과를 받아 하얗게 빛나며 튄다.</summary>
        public void PlayBlessed()
        {
            punch?.Kill();
            transform.localScale = baseScale;
            punch = transform.DOPunchScale(baseScale * BLESS_SCALE, BLESS_DURATION, 4, 0.5f);
            PlayFlash(1f, BLESS_DURATION);
        }

        /// <summary>공격 동작을 튼다.</summary>
        public void PlayAttack()
        {
            if (animator.enabled) animator.SetTrigger(Defines.AnimatorParam.AttackId);
        }

        #endregion

        #region 맞고 쓰러지기

        /// <summary>맞으면 번쩍이고 넉백 공격에는 상대 성 반대쪽으로 튀며, 거대 병사는 살짝 번쩍이기만 한다.</summary>
        /// <param name="entity">맞은 병사</param>
        /// <param name="result">받은 피해</param>
        private void HandleDamaged(Entity entity, DamageResult result)
        {
            PlayHit(unit.IsGiant);
            if (unit.IsGiant) return;
            if (result.KnockbackPower > 0d) PlayKnock(unit.GetKnockbackDirection());
        }

        /// <summary>제자리에서 하얗게 번쩍이고 불꽃이 튄다, 거대 병사는 살짝 번쩍이기만 한다.</summary>
        /// <param name="isGiant">거대 병사인지</param>
        public void PlayHit(bool isGiant)
        {
            if (isGiant)
            {
                PlayFlash(GIANT_FLASH);
                return;
            }
            hitSpark.Play();
            PlayFlash(1f);
        }

        /// <summary>몸이 출렁이고 그림이 뒤로 밀렸다 돌아온다.</summary>
        /// <param name="away">그림이 밀릴 방향 (월드)</param>
        private void PlayKnock(Vector3 away)
        {
            punch?.Kill();
            transform.localScale = baseScale;
            punch = transform.DOPunchScale(baseScale * PUNCH_SCALE, PUNCH_DURATION, 6, 0.6f);
            push?.Kill();
            animator.transform.localPosition = Vector3.zero;
            push = animator.transform.DOPunchPosition(transform.InverseTransformDirection(away) * PUSH_DISTANCE, PUNCH_DURATION, 1, 0f);
        }

        /// <summary>하얗게 번쩍였다가 원래 색으로 돌아온다.</summary>
        /// <param name="amount">하얘지는 정도 (0~1)</param>
        /// <param name="duration">원래 색으로 돌아오는 시간 (초)</param>
        private void PlayFlash(float amount, float duration = FLASH_DURATION)
        {
            flash?.Kill();
            flash = DOVirtual.Float(amount, 0f, duration, SetFlash).SetLink(gameObject);   // 쓰러진 뒤 시작돼도 사라질 때 함께 멈춘다
        }

        /// <summary>병사가 쓰러지면 그 병사에 맞게 쓰러뜨린다.</summary>
        private void HandleFell()
        {
            Fall(unit.IsWalker, unit.IsGiant);
        }

        /// <summary>공중군은 빙글 돌며 떨어지고 지상군은 옆으로 넘어진 뒤 작아져 사라진다.</summary>
        /// <param name="isWalker">땅을 걷는 병사인지</param>
        /// <param name="isGiant">천천히 쓰러지는 거대 병사인지</param>
        public void Fall(bool isWalker, bool isGiant)
        {
            enabled = false;   // 병사를 그만 따라 그리고 남은 피격 연출을 끝낸다
            float duration = isGiant ? FALL_DURATION * GIANT_FALL_SLOW : FALL_DURATION;
            SetFlash(0f);
            animator.enabled = false;
            Transform model = animator.transform;
            model.GetComponent<SpriteBillboard>().enabled = false;
            Quaternion facing = model.rotation;
            float turn = (Random.value < 0.5f ? -1f : 1f) * (isWalker ? TOPPLE_ANGLE : FALL_SPIN);
            DOTween.Sequence().SetLink(gameObject)
                .Append(transform.DOMoveY(isWalker ? 0f : -FALL_HEIGHT, duration).SetRelative().SetEase(Ease.InQuad))
                .Join(DOVirtual.Float(0f, turn, duration, angle => model.rotation = facing * Quaternion.Euler(0f, 0f, angle)))
                .Insert(duration * FALL_SHRINK_START, transform.DOScale(0f, duration * (1f - FALL_SHRINK_START)))
                .OnComplete(() => Destroy(gameObject));
        }

        /// <summary>그림의 피격 흰색 정도를 바꾼다.</summary>
        /// <param name="amount">0 = 원래 색, 1 = 완전히 흰색</param>
        private void SetFlash(float amount)
        {
            SetShaderValue(FlashAmountId, amount);
        }

        /// <summary>이 병사 그림에만 셰이더 값을 넣는다.</summary>
        /// <param name="id">셰이더 속성 번호</param>
        /// <param name="value">넣을 값</param>
        private void SetShaderValue(int id, float value)
        {
            spriteRenderer.GetPropertyBlock(block);
            block.SetFloat(id, value);
            spriteRenderer.SetPropertyBlock(block);
        }

        #endregion
    }
}
