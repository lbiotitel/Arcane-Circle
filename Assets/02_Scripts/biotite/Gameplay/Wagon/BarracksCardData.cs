using Skills;
using UnityEngine;

namespace WagonSystem
{
    // 막사 카드, 쿨타임마다 호위병을 내보낸다
    [CreateAssetMenu(fileName = "NewBarracksCard", menuName = "Wagon/Barracks Card")]
    public class BarracksCardData : WagonPartData
    {
        [SerializeField] private BasicAttackSkillData unitAttack;     // 호위병 평타
        [SerializeField, Min(1f)] private float unitCooldown = 12f;   // 호위병을 부르는 간격 (초)
        [SerializeField, Min(1f)] private float unitLifetime = 20f;   // 호위병이 싸우는 시간 (초)
        [SerializeField, Min(1f)] private float unitRange = 6f;       // 호위병 공격 거리 (m)

        public BasicAttackSkillData UnitAttack => unitAttack;
        public float UnitCooldown => unitCooldown;
        public float UnitLifetime => unitLifetime;
        public float UnitRange => unitRange;
    }
}
