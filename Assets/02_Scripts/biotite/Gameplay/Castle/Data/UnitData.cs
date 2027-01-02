using System.Collections.Generic;
using System.Linq;
using Skills;
using Stats;
using UnityEngine;

namespace CastleSystem
{
    // 병사 하나의 데이터: 모습, 스탯, 평타와 스킬 (막사는 이 병사를 몇 명 내보낼지만 정한다)
    [CreateAssetMenu(fileName = "NewUnit", menuName = "Castle/Unit")]
    public class UnitData : ScriptableObject
    {
        [SerializeField] private RuntimeAnimatorController animator;   // 모습 (Idle·Walk·Attack), 비우면 아이콘 그림
        [SerializeField] private Sprite icon;                          // 툴팁에 띄울 그림 (Idle 첫 프레임)
        [SerializeField, Min(0.1f)] private float scale = 1f;          // 크기 배율
        [SerializeField] private Vector3 fireOffset = new Vector3(0f, 0.5f, 0.6f);   // 공격이 나가는 자리 (크기 1일 때 발밑에서 y 위, z 앞), 병사 크기를 따라 커진다

        [SerializeField] private EUnitType type;             // 어떤 병사인지 (근접·지원·거대 등)
        [SerializeField] private EUnitMove move;             // 걸어가는지 날아가는지
        [SerializeField] private EAttackLayer attackLayer;   // 때릴 수 있는 층

        [SerializeField] private StatBlock stats = new StatBlock();   // 병사 스탯 시트의 값, 빠진 스탯은 공용 기본값
        [SerializeField] private List<StatModifier> statModifiers = new List<StatModifier>();   // 늘 걸려 있는 보정 (예: 최대 체력 +60%)

        [SerializeField] private List<TriggerAbility> traits = new List<TriggerAbility>();   // 대결을 시작할 때 갖는 특성 (예: 첫 공격 피해 +100%), 모습과 소리가 없다
        [SerializeField] private bool isSelfDestruct;          // 때리는 대신 부딪혀 쓰러지는지 (폭발은 쓰러질 때 내는 스킬이 맡는다)
        [SerializeField] private List<SkillData> skills = new List<SkillData>();   // 평타와 조건이 맞으면 쓰는 스킬 (예: 쓰러지면 폭발), 평타가 없으면 때리지 않는다

        public RuntimeAnimatorController Animator => animator;
        public Sprite Icon => icon;
        public float Scale => scale;
        public Vector3 FireOffset => fireOffset;

        public EUnitType Type => type;
        public EUnitMove Move => move;
        public EAttackLayer AttackLayer => attackLayer;

        public StatBlock Stats => stats;
        public IReadOnlyList<StatModifier> StatModifiers => statModifiers;
        public IReadOnlyList<SkillData> Skills => skills;
        public SkillData Attack => skills.Find(skill => skill.IsAttack);   // 평타, 없으면 null
        public IReadOnlyList<TriggerAbility> Abilities => traits.Concat(skills.Where(skill => !skill.IsAttack).Select(skill => skill.Ability)).ToList();   // 특성과 평타를 뺀 스킬이 하는 일
        public bool IsSelfDestruct => isSelfDestruct;   // 때리는 대신 부딪혀 쓰러지는지
        public float Range => (float)stats.GetBaseValue(EStatType.AttackRange);   // 공격 거리 (m)

        /// <summary>그 능력을 담은 스킬을 찾는다.</summary>
        /// <param name="ability">능력</param>
        /// <returns>스킬, 이 병사의 것이 아니면 null</returns>
        public SkillData FindSkill(TriggerAbility ability)
        {
            return skills.Find(skill => skill.Ability == ability);
        }
    }
}
