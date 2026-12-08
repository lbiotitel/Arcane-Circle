using DG.Tweening;
using UnityEngine;

namespace Combat
{
    // 배틀필드에 세워 두는 연습용 더미, Hp가 매우 높고 0이 되면 더는 줄지 않는다
    public class TrainingDummy : MonoBehaviour, IDamageable, ITargetable
    {
        [SerializeField] private double maxHp = 1e15;
        [SerializeField] private Transform targetPoint;   // 비우면 자기 위치를 노린다
        [SerializeField] private Transform model;         // 맞을 때 흔들 모델 (콜라이더가 있는 루트는 그대로)
        [SerializeField] private DamageTextSpawner damageText;
        [SerializeField] private string hitSfxKey = Defines.Resource.Audio.SFX_HIT;   // 맞을 때 효과음 주소, 비우면 무음

        public double Hp { get; private set; }
        public Transform TargetPoint => targetPoint != null ? targetPoint : transform;

        /// <summary>Hp를 최대치로 채운다.</summary>
        private void Awake()
        {
            Hp = maxHp;
        }

        /// <summary>계산기에 피해를 맡기고 결과만큼 Hp를 줄인 뒤 피격 연출과 데미지 숫자를 띄운다.</summary>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        public void TakeDamage(DamageContext context)
        {
            if (Hp <= 0)
            {
                return;
            }
            DamageResult result = DamageCalculator.Calculate(context);
            Hp = System.Math.Max(0, Hp - result.Amount);
            PlayHit();
            if (damageText != null)
            {
                damageText.Show(TargetPoint.position, result);
            }
        }

        /// <summary>피격음을 내고 모델을 움찔하게 한다. 연달아 맞으면 앞 연출을 끝내고 다시 시작한다.</summary>
        private void PlayHit()
        {
            if (model == null)
            {
                return;
            }
            if (!string.IsNullOrEmpty(hitSfxKey))
            {
                Managers.Audio.PlaySfx(hitSfxKey);
            }
            model.DOComplete();
            model.DOPunchScale(new Vector3(0.12f, -0.08f, 0.12f), 0.25f, 8, 0.8f);
            model.DOPunchRotation(new Vector3(0f, 0f, 6f), 0.3f, 10, 1f);
        }
    }
}
