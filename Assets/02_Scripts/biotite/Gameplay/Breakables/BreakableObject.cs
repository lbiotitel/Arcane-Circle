using System;
using Combat;
using DG.Tweening;
using UnityEngine;

namespace Breakables
{
    // 파괴의 방에 생성되는 부술 대상, 맞을수록 금이 가고 튀어 오르며 Hp가 0이 되면 알린다
    public class BreakableObject : MonoBehaviour, IDamageable, ITargetable
    {
        private static readonly int CrackAmountId = Shader.PropertyToID("_CrackAmount");
        private static readonly int CrackSizeId = Shader.PropertyToID("_CrackSize");

        private const float PUNCH_SCALE = 1.6f;      // 맞을 때 튀는 최대 크기 배율
        private const float PUNCH_DURATION = 0.2f;   // 튀었다 돌아오는 시간 (초)

        [SerializeField] private Transform targetPoint;   // 비우면 자기 위치를 노린다

        [SerializeField] private Transform model;         // 균열 재질을 덧붙일 렌더러들의 루트
        [SerializeField] private Material crackMaterial;   // 모든 대상이 함께 쓰는 균열 덧칠 재질, 비우면 균열 없음
        private Renderer[] crackRenderers;   // 균열 재질을 덧붙인 렌더러
        private int[] crackIndices;          // 렌더러별 균열 재질 슬롯 번호
        private MaterialPropertyBlock crackBlock;

        private Vector3 modelBaseScale;   // 펀치가 돌아올 원래 크기

        public double Hp { get; private set; }
        public double MaxHp => Data != null ? Data.BaseHp : 0;
        public BreakableObjectData Data { get; private set; }
        public Transform TargetPoint => targetPoint != null ? targetPoint : transform;
        private Transform PunchTarget => model != null ? model : transform;

        public event Action<BreakableObject, DamageResult> OnDamaged;
        public event Action<BreakableObject> OnBroken;

        /// <summary>모델 렌더러마다 균열 재질을 덧붙이고 펀치가 돌아올 크기를 기억한다.</summary>
        private void Awake()
        {
            AttachCrack();
            modelBaseScale = PunchTarget.localScale;
        }

        /// <summary>풀에 돌아갈 때 펀치를 멈추고 원래 크기로 되돌린다.</summary>
        private void OnDisable()
        {
            PunchTarget.DOKill();
            PunchTarget.localScale = modelBaseScale;
        }

        /// <summary>데이터를 받고 Hp를 기본 체력으로 채운다.</summary>
        /// <param name="data">이번에 맡을 대상 데이터</param>
        public void Init(BreakableObjectData data)
        {
            Data = data;
            Hp = data.BaseHp;
            SetCrack(0f);
        }

        /// <summary>계산기에 피해를 맡기고 결과만큼 Hp를 줄이고 튀어 오른다. 0이 되면 부서졌다고 알린다.</summary>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        public void TakeDamage(DamageContext context)
        {
            if (Hp <= 0)
            {
                return;
            }
            DamageResult result = DamageCalculator.Calculate(context);
            Hp = Math.Max(0, Hp - result.Amount);
            SetCrack(MaxHp > 0 ? (float)(1 - Hp / MaxHp) : 1f);
            Punch();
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
