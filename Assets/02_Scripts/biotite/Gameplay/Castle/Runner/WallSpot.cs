using System;
using Combat;
using UnityEngine;

namespace CastleSystem
{
    // 성벽 앞면의 한 지점, 병사가 저마다 가까운 곳을 노리게 하고 맞은 피해는 성에 넘긴다
    public class WallSpot : MonoBehaviour, ITargetable, IDamageable
    {
        private const float HIT_HEIGHT = 0.5f;   // 투사체가 맞는 높이 (m)

        private Castle castle;       // 이 성벽의 성
        private Transform aimPoint;

        public Transform TargetPoint => aimPoint;
        public Vector3 Position => transform.position;
        public double Hp => castle.Hp;
        public bool IsTargetable => castle.IsTargetable;
        public bool IsAirborne => false;
        public bool IsLow => true;

        public event Action<Vector3> OnHit;   // 병사의 공격이 닿음 (맞은 자리)

        /// <summary>피해를 넘길 성을 받고 맞을 높이를 정한다.</summary>
        /// <param name="castle">이 성벽의 성</param>
        public void Init(Castle castle)
        {
            this.castle = castle;
            aimPoint = new GameObject("AimPoint").transform;
            aimPoint.SetParent(transform, false);
            aimPoint.localPosition = Vector3.up * HIT_HEIGHT;
        }

        /// <summary>맞은 공격을 성에 넘기고, 병사가 직접 때린 것이면 맞은 자리를 알린다.</summary>
        /// <param name="context">공격 정보</param>
        public void TakeDamage(DamageContext context)
        {
            castle.TakeDamage(context);
            if (context.Attacker is Unit && context.HitWeight > 0) OnHit?.Invoke(aimPoint.position);
        }
    }
}
