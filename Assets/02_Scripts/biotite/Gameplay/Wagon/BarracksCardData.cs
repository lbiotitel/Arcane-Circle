using Skills;
using UnityEngine;

namespace WagonSystem
{
    // 막사 카드, 쿨타임마다 병사를 내보낸다
    [CreateAssetMenu(fileName = "NewBarracksCard", menuName = "Wagon/Barracks Card")]
    public class BarracksCardData : WagonPartData
    {
        [SerializeField] private BasicAttackSkillData unitAttack;     // 병사 평타
        [SerializeField, Min(1f)] private float unitCooldown = 12f;   // 병사를 부르는 간격 (초)
        [SerializeField, Min(1f)] private float unitLifetime = 20f;   // 병사가 싸우는 시간 (초)
        [SerializeField, Min(1f)] private float unitRange = 6f;       // 병사 공격 거리 (m)
        [SerializeField] private RuntimeAnimatorController unitAnimator;   // 병사 모습 (Idle·Walk·Attack), 비우면 임시 도형

        public BasicAttackSkillData UnitAttack => unitAttack;
        public RuntimeAnimatorController UnitAnimator => unitAnimator;
        public float UnitCooldown => unitCooldown;
        public float UnitLifetime => unitLifetime;
        public float UnitRange => unitRange;
    }
}
