using Combat;
using UnityEngine;

namespace WagonSystem
{
    // 마차에 놓인 부품 하나의 몸, 자기 체력을 들고 상대가 노리고 맞으며 피해는 마차에 넘겨 나누게 한다 (0이 되면 대결이 끝날 때까지 부서진다)
    public class RunnerPart : MonoBehaviour, IDamageable, ITargetable
    {
        private const float BODY_HEIGHT = 1f;      // 판정 상자 높이 (m)
        private const float AIM_HEIGHT = 0.45f;    // 바닥에서 노릴 지점까지 높이 (m)
        private const float BODY_INSET = 0.86f;    // 차지 칸에서 판정 상자가 채우는 비율 (옆 부품과 겹치지 않게)

        private Wagon wagon;
        private BoxCollider body;
        private Transform center;

        public PlacedPart Part { get; private set; }
        public double Hp { get; private set; }
        public double MaxHp { get; private set; }
        public float HpRatio => MaxHp > 0d ? (float)(Hp / MaxHp) : 0f;
        public float HalfWidth { get; private set; }   // 좌우 절반 폭 (m)

        public Transform TargetPoint => center;
        public Vector3 Position => transform.position;
        public bool IsTargetable => Hp > 0d && body != null && body.enabled && wagon.IsTargetable;

        /// <summary>부품과 마차를 받아 차지 칸 크기의 판정 상자와 노릴 지점을 만든다.</summary>
        /// <param name="part">놓인 부품</param>
        /// <param name="owner">피해를 넘길 마차</param>
        public void Init(PlacedPart part, Wagon owner)
        {
            Part = part;
            wagon = owner;
            gameObject.layer = owner.gameObject.layer;
            Vector2 size = (Vector2)part.Size * RunnerWagon.CELL_SIZE;
            HalfWidth = size.x * 0.5f;
            body = gameObject.AddComponent<BoxCollider>();
            body.center = Vector3.up * (BODY_HEIGHT * 0.5f);
            body.size = new Vector3(size.x * BODY_INSET, BODY_HEIGHT, size.y * BODY_INSET);
            center = new GameObject("AimPoint").transform;
            center.SetParent(transform, false);
            center.localPosition = Vector3.up * AIM_HEIGHT;
        }

        /// <summary>최대 체력을 정하고 가득 채워 고친다.</summary>
        /// <param name="maxHp">최대 체력</param>
        public void Repair(double maxHp)
        {
            MaxHp = maxHp;
            Hp = maxHp;
            Part.IsBroken = maxHp <= 0d;
        }

        /// <summary>상대가 맞힐 수 있는지 정한다 (성은 다른 부품이 다 부서져야 맞는다).</summary>
        /// <param name="on">맞힐 수 있는지</param>
        public void SetExposed(bool on)
        {
            body.enabled = on;
        }

        /// <summary>맞은 피해를 마차에 넘긴다.</summary>
        /// <param name="context">피해 계산에 필요한 공격 정보</param>
        public void TakeDamage(DamageContext context)
        {
            wagon.Strike(this, context);
        }

        /// <summary>체력을 깎고 0이 되면 부서진 것으로 표시한다.</summary>
        /// <param name="amount">받을 피해</param>
        /// <returns>부서지고 남은 피해</returns>
        public double Absorb(double amount)
        {
            double taken = System.Math.Min(Hp, amount);
            Hp -= taken;
            if (Hp <= 0d) Part.IsBroken = true;
            return amount - taken;
        }

        /// <summary>부서지지 않았으면 체력을 회복한다.</summary>
        /// <param name="amount">회복할 양</param>
        /// <returns>쓰고 남은 회복량</returns>
        public double Heal(double amount)
        {
            if (Hp <= 0d) return amount;
            double healed = System.Math.Min(MaxHp - Hp, amount);
            Hp += healed;
            return amount - healed;
        }
    }
}
