using UnityEngine;

namespace Combat
{
    // 스킬이 노리는 대상, 단일 투사체는 TargetPoint로 따라가고 광역·빔은 Position을 기준으로 판정한다
    public interface ITargetable
    {
        public Transform TargetPoint { get; }   // 단일 투사체가 날아가 맞힐 지점
        public Vector3 Position { get; }        // 광역·빔 판정의 기준이 되는 발밑 위치
        public bool IsTargetable { get; }       // 살아 있고 활성이라 노릴 수 있는지
        public bool IsAirborne { get; }     // 떠 있는지
        public bool IsLow { get; }          // 대지 공격이 닿는 높이인지
    }
}
