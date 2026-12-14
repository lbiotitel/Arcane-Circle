using System.Collections.Generic;
using Skills;
using Stats;
using UnityEngine;

namespace Enemies
{
    // 전투에 세울 적 하나의 데이터 (모습, 스탯, 평타·스킬, 정수·전리품 보상)
    [CreateAssetMenu(fileName = "NewEnemyData", menuName = "Enemies/Enemy Data")]
    public class EnemyData : ScriptableObject
    {
        private const double ESSENCE_HP_RATE = 0.5;   // 정수 = 최대 체력 × 이 값 × 정수 배율

        [SerializeField] private string id;                         // 저장 데이터가 참조하는 고유 키
        [SerializeField] private string displayName;
        [SerializeField, TextArea(2, 4)] private string description;   // 도감에 보일 설명
        [SerializeField] private Sprite portrait;                       // 도감에 보일 대표 그림
        [SerializeField] private RuntimeAnimatorController animator;   // Idle·Walk·Attack 애니메이션, 비우면 적 프리팹의 기본 컨트롤러

        [SerializeField] private StatBlock statBlock = new StatBlock();             // 체력·공격력 등, 빠진 스탯은 공용 기본값
        [SerializeField] private BasicAttackSkillData basicAttack;                   // 공격 간격마다 플레이어에게 치는 평타
        [SerializeField] private List<SkillData> skills = new List<SkillData>();    // 평타 횟수로 충전되면 플레이어에게 쓰는 스킬

        [SerializeField, Min(0)] private float essenceMultiplier = 1f;   // 정수 공식에 곱하는 배율
        [SerializeField] private LootTable lootTable = new LootTable();   // 처치하면 떨어뜨리는 부산물

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Portrait => portrait;
        public RuntimeAnimatorController Animator => animator;
        public StatBlock Stats => statBlock;
        public BasicAttackSkillData BasicAttack => basicAttack;
        public IReadOnlyList<SkillData> Skills => skills;
        public double BaseHp => statBlock.GetBaseValue(EStatType.MaxHp);   // 처치 수·배율 보정 전 최대 체력
        public float EssenceMultiplier => essenceMultiplier;
        public double EssenceReward => BaseHp * ESSENCE_HP_RATE * essenceMultiplier;   // 처치당 기본 정수 (획득량 스탯 적용 전)
        public LootTable LootTable => lootTable;
    }
}
