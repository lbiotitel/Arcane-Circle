using Stats;
using UnityEngine;

namespace Combat
{
    // 스킬을 쏘는 쪽 (병사 같은 전투 개체와 포탑), 시전기가 쓰는 것만 내놓는다
    public interface ISkillUser
    {
        public StatContainer Stats { get; }
        public Transform CastPoint { get; }    // 스킬이 나가는 손, null이면 자기 위치
        public Vector3 Position { get; }
        public LayerMask TargetMask { get; }   // 스킬로 맞힐 상대 레이어
        public bool IsDead { get; }            // 죽었으면 남은 연발을 쏘지 않는다

        /// <summary>자기 공격이 그 적에게 피해를 주는지 확인한다.</summary>
        /// <param name="hit">공격이 닿은 적</param>
        /// <returns>피해를 주는지</returns>
        public bool CanHit(IDamageable hit);
    }
}
