using UnityEngine;

namespace Combat
{
    // 배틀존에서 공격 대상으로 찾을 수 있는 물체
    public interface ITargetable
    {
        public Transform TargetPoint { get; }   // 스킬이 노리는 위치
    }
}
