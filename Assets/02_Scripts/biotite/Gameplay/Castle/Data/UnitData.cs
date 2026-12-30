using System.Collections.Generic;
using Skills;
using Stats;
using UnityEngine;

namespace CastleSystem
{
    // 병사 하나의 데이터: 모습, 스탯, 기본 공격, 스킬 (막사는 이 병사를 몇 명 내보낼지만 정한다)
    [CreateAssetMenu(fileName = "NewUnit", menuName = "Castle/Unit")]
    public class UnitData : ScriptableObject
    {
        [SerializeField] private RuntimeAnimatorController animator;   // 모습 (Idle·Walk·Attack), 비우면 아이콘 그림
        [SerializeField] private Sprite icon;                          // 툴팁에 띄울 그림 (Idle 첫 프레임)
        [SerializeField, Min(0.1f)] private float scale = 1f;          // 크기 배율

        [SerializeField] private EUnitMove move;             // 걸어가는지 날아가는지
        [SerializeField] private EAttackLayer attackLayer;   // 때릴 수 있는 층
        [SerializeField] private BasicAttackSkillData attack;   // 기본 공격, 비우면 때리지 않는다

        [SerializeField] private StatBlock stats = new StatBlock();   // 병사 스탯 시트의 값, 빠진 스탯은 공용 기본값
        [SerializeField] private List<StatModifier> statModifiers = new List<StatModifier>();   // 늘 걸려 있는 보정 (예: 최대 체력 +60%)

        [SerializeField] private List<PassiveAbility> passives = new List<PassiveAbility>();   // 늘 켜져 있는 스킬 (예: 첫 공격 피해 +100%)
        [SerializeField] private List<TriggerAbility> abilities = new List<TriggerAbility>();   // 조건이 맞으면 쓰는 스킬 (예: 쓰러지면 폭발)

        public RuntimeAnimatorController Animator => animator;
        public Sprite Icon => icon;
        public float Scale => scale;

        public EUnitMove Move => move;
        public EAttackLayer AttackLayer => attackLayer;
        public BasicAttackSkillData Attack => attack;

        public StatBlock Stats => stats;
        public IReadOnlyList<StatModifier> StatModifiers => statModifiers;
        public IReadOnlyList<PassiveAbility> Passives => passives;
        public IReadOnlyList<TriggerAbility> Abilities => abilities;
        public bool IsSelfDestruct => abilities.Exists(ability => ability.Trigger == ETrigger.SelfDestructed);   // 때리는 대신 부딪혀 자폭하는지
        public float Range => (float)stats.GetBaseValue(EStatType.AttackRange);   // 공격 거리 (m)
    }
}
