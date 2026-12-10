using System;
using Combat;
using DG.Tweening;
using UnityEngine;

namespace Enemies
{
    // 파괴의 방에 생성되는 부술 대상, 맞을수록 금이 가고 튀어 오르며 Hp가 0이 되면 알린다, 황금이면 금빛으로 칠하고 제한 시간이 지나면 사라진다
    public class Enemy : MonoBehaviour, IDamageable
    {
        private static readonly int CrackAmountId = Shader.PropertyToID("_CrackAmount");
        private static readonly int CrackSizeId = Shader.PropertyToID("_CrackSize");
        private static readonly int GoldenId = Shader.PropertyToID("_Golden");
        private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");

        private const float PUNCH_SCALE = 1.2f;      // 맞을 때 튀는 최대 크기 배율
        private const float PUNCH_DURATION = 0.2f;   // 튀었다 돌아오는 시간 (초)
        private const float POP_IN_DURATION = 0.15f; // 생길 때 0에서 원래 크기로 커지는 시간 (초)
        private const float HP_BAR_GAP = 0.3f;       // 스프라이트 머리 위로 체력 막대를 띄우는 높이 (m)
        private const float FLASH_DURATION = 0.12f;  // 맞았을 때 흰색에서 원래 색으로 돌아오는 시간 (초)

        [SerializeField] private Transform targetPoint;   // 피해 숫자·보상을 낼 위치, 비우면 자기 위치

        [SerializeField] private Transform model;         // 균열 재질을 덧붙일 렌더러들의 루트
        [SerializeField] private Material crackMaterial;   // 모든 대상이 함께 쓰는 균열 덧칠 재질, 비우면 균열 없음

        [SerializeField] private SpriteRenderer spriteRenderer;   // 스프라이트 적이면 애니메이션을 그릴 렌더러, 비우면 3D 모델
        [SerializeField] private Animator animator;               // 데이터의 컨트롤러를 끼울 애니메이터
        private RuntimeAnimatorController defaultController;      // 데이터에 컨트롤러가 없을 때 쓸 프리팹 기본값
        [SerializeField] private BoxCollider hitBox;              // 스프라이트 크기에 맞출 클릭·피격 판정
        [SerializeField] private Color goldenColor = new Color(1f, 0.85f, 0.3f);

        [SerializeField] private EnemyHpBar hpBar;   // 머리 위 자기 체력 막대, 비우면 표시 안 함
        private bool ownHpBar;                       // 이번에 자기 체력 막대를 쓰는지 (황금·보스는 위쪽 큰 막대)
        private Renderer[] crackRenderers;   // 균열 재질을 덧붙인 렌더러
        private int[] crackIndices;          // 렌더러별 균열 재질 슬롯 번호
        private MaterialPropertyBlock crackBlock;

        private Vector3 modelBaseScale;   // 펀치가 돌아올 원래 크기

        private MaterialPropertyBlock flashBlock;   // 스프라이트에 피격 흰색 정도를 넣을 블록

        private float escapeRemaining;    // 사라지기까지 남은 시간 (초)

        public double Hp { get; private set; }
        public double MaxHp { get; private set; }
        public bool IsGolden { get; private set; }
        public float EscapeRemaining => escapeRemaining;   // 사라지기까지 남은 시간 (초)
        public float TimeLimit { get; private set; }       // 제한 시간 (초), 0이면 없음
        public EnemyData Data { get; private set; }
        public Transform TargetPoint => targetPoint != null ? targetPoint : transform;
        private Transform PunchTarget => model != null ? model : transform;

        public event Action<Enemy, DamageResult> OnDamaged;
        public event Action<Enemy> OnBroken;
        public event Action<Enemy> OnEscaped;   // 제한 시간 안에 부서지지 않음

        /// <summary>모델 렌더러마다 균열 재질을 덧붙이고 펀치가 돌아올 크기와 기본 컨트롤러를 기억한다.</summary>
        private void Awake()
        {
            AttachCrack();
            modelBaseScale = PunchTarget.localScale;
            if (animator != null) defaultController = animator.runtimeAnimatorController;
            flashBlock = new MaterialPropertyBlock();
        }

        /// <summary>풀에 돌아갈 때 펀치·피격 흰색을 멈추고 원래대로 되돌린다.</summary>
        private void OnDisable()
        {
            PunchTarget.DOKill();
            PunchTarget.localScale = modelBaseScale;
            DOTween.Kill(flashBlock);
            SetFlash(0f);
        }

        /// <summary>데이터를 받고 체력·크기를 정한 뒤 톡 커지며 나타난다. 황금이면 금빛으로 칠하고, 제한 시간이 있으면 잰다.</summary>
        /// <param name="data">이번에 맡을 대상 데이터</param>
        /// <param name="golden">황금 대상인지</param>
        /// <param name="hpMultiplier">기본 체력에 곱할 배율</param>
        /// <param name="sizeMultiplier">크기 배율</param>
        /// <param name="timeLimit">사라지기까지의 시간 (초), 0이면 제한 없음</param>
        /// <param name="useOwnHpBar">머리 위 자기 체력 막대를 쓸지</param>
        public void Init(EnemyData data, bool golden, float hpMultiplier, float sizeMultiplier, float timeLimit, bool useOwnHpBar)
        {
            Data = data;
            IsGolden = golden;
            MaxHp = data.BaseHp * hpMultiplier;
            Hp = MaxHp;
            transform.localScale = Vector3.one * sizeMultiplier;
            TimeLimit = timeLimit;
            escapeRemaining = timeLimit;
            if (crackBlock != null) crackBlock.SetFloat(GoldenId, golden ? 1f : 0f);
            SetCrack(0f);   // 같은 블록을 렌더러에 넣으므로 _Golden도 함께 적용된다
            ApplyAnimation(data, golden);
            ownHpBar = useOwnHpBar;
            if (hpBar != null) hpBar.Hide();
            PopIn();
        }

        /// <summary>크기 0에서 원래 크기로 톡 커지며 나타난다.</summary>
        private void PopIn()
        {
            Transform target = PunchTarget;
            target.DOKill();
            target.localScale = Vector3.zero;
            target.DOScale(modelBaseScale, POP_IN_DURATION).SetEase(Ease.OutBack);
        }

        /// <summary>제한 시간이 있으면 줄이고 다 되면 사라졌다고 알린다.</summary>
        private void Update()
        {
            if (TimeLimit <= 0f || Hp <= 0) return;
            escapeRemaining -= Time.deltaTime;
            if (escapeRemaining <= 0f) OnEscaped?.Invoke(this);
        }

        /// <summary>계산기에 피해를 맡기고 결과만큼 Hp를 줄이고 튀어 오른다. 0이 되면 부서졌다고 알린다.</summary>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        public void TakeDamage(DamageContext context)
        {
            if (Hp <= 0 || !gameObject.activeInHierarchy) return;   // 풀에 돌아간 대상은 늦게 온 투사체에 맞지 않는다
            DamageResult result = DamageCalculator.Calculate(context);
            Hp = Math.Max(0, Hp - result.Amount);
            SetCrack(MaxHp > 0 ? (float)(1 - Hp / MaxHp) : 1f);
            Punch();
            Flash();
            if (ownHpBar && hpBar != null) hpBar.SetRatio(MaxHp > 0 ? (float)(Hp / MaxHp) : 0f);
            OnDamaged?.Invoke(this, result);
            if (Hp <= 0)
            {
                OnBroken?.Invoke(this);
            }
        }

        /// <summary>이전 펀치를 원래 크기로 되돌리고 PUNCH_SCALE배까지 튀었다 돌아오게 한다.</summary>
        private void Punch()
        {
            Transform target = PunchTarget;
            target.DOKill();
            target.localScale = modelBaseScale;
            target.DOPunchScale(modelBaseScale * (PUNCH_SCALE - 1f), PUNCH_DURATION, 6, 0.6f);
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

        /// <summary>모델 렌더러마다 재질 슬롯 끝에 균열 재질을 붙이고 무늬 크기를 모델 크기에 맞춘다.</summary>
        private void AttachCrack()
        {
            if (crackMaterial == null || model == null)
            {
                return;
            }
            crackRenderers = model.GetComponentsInChildren<Renderer>();
            crackIndices = new int[crackRenderers.Length];
            crackBlock = new MaterialPropertyBlock();
            Bounds bounds = new Bounds(model.position, Vector3.zero);
            for (int i = 0; i < crackRenderers.Length; i++)
            {
                Material[] materials = crackRenderers[i].sharedMaterials;
                Array.Resize(ref materials, materials.Length + 1);
                materials[materials.Length - 1] = crackMaterial;
                crackRenderers[i].sharedMaterials = materials;
                crackIndices[i] = materials.Length - 1;
                bounds.Encapsulate(crackRenderers[i].bounds);
            }
            crackBlock.SetFloat(CrackSizeId, bounds.size.magnitude);
        }

        /// <summary>데이터의 컨트롤러를 끼워 첫 프레임을 그리고 황금이면 금빛으로 칠한 뒤 판정 박스를 스프라이트 크기에 맞춘다.</summary>
        /// <param name="data">대상 데이터</param>
        /// <param name="golden">황금 대상인지</param>
        private void ApplyAnimation(EnemyData data, bool golden)
        {
            if (spriteRenderer == null) return;
            if (animator != null)
            {
                animator.runtimeAnimatorController = data.Animator != null ? data.Animator : defaultController;
                animator.Update(0f);   // 크기를 재기 전에 첫 Idle 프레임을 그려 둔다
            }
            spriteRenderer.color = golden ? goldenColor : Color.white;
            if (spriteRenderer.sprite == null) return;
            spriteRenderer.transform.localPosition = Vector3.zero;   // 피벗이 발이라 그대로 바닥에 선다
            Vector2 size = MeasureBody(spriteRenderer.sprite);
            if (hpBar != null) hpBar.SetAnchor(transform, size.y + HP_BAR_GAP);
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

        /// <summary>균열 정도를 바꾼다 (균열 재질 슬롯에만 적용).</summary>
        /// <param name="amount">0 = 멀쩡함, 1 = 최대 균열</param>
        private void SetCrack(float amount)
        {
            if (crackRenderers == null)
            {
                return;
            }
            crackBlock.SetFloat(CrackAmountId, amount);
            for (int i = 0; i < crackRenderers.Length; i++)
            {
                crackRenderers[i].SetPropertyBlock(crackBlock, crackIndices[i]);
            }
        }
    }
}
