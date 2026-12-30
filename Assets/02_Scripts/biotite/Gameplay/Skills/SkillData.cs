using CastleSystem;
using Items;
using UnityEngine;

namespace Skills
{
    // 스킬 하나의 데이터: 언제 누구에게 무엇을 하는지, 어떻게 보이고 들리는지 (평타는 공격 속도마다 쓰는 스킬이다)
    [CreateAssetMenu(fileName = "NewSkillData", menuName = "Skills/Skill Data")]
    public class SkillData : ScriptableObject
    {
        [SerializeField] private string id;   // 저장 데이터가 참조하는 고유 키
        [SerializeField] private string displayName;
        [SerializeField, TextArea(2, 4)] private string description;   // 툴팁에 보일 한 줄 설명
        [SerializeField] private EItemGrade grade;
        [SerializeField] private Sprite icon;

        [SerializeField] private TriggerAbility ability = new TriggerAbility();   // 쓰는 때와 받을 대상, 효과 (평타는 쓰는 때만 본다)
        [SerializeField, Min(0f)] private double skillDamage = 1d;                // 평타의 피해 배율, 피해 = 공격력 × 이 값 × ...

        [SerializeField] private SkillVfxData vfx;    // 평타는 투사체와 도착 VFX, 스킬은 쓰는 병사와 받는 병사의 VFX
        [SerializeField] private string castSfxKey;   // 시전할 때 효과음 주소, 비우면 무음
        [SerializeField] private string hitSfxKey;    // 도착할 때 효과음 주소, 비우면 무음

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public EItemGrade Grade => grade;
        public Sprite Icon => icon;

        public TriggerAbility Ability => ability;
        public bool IsAttack => ability.Trigger == ETrigger.AttackReady;   // 공격 속도마다 때리는 평타인지
        public double SkillDamage => skillDamage;

        public SkillVfxData Vfx => vfx;
        public string CastSfxKey => castSfxKey;
        public string HitSfxKey => hitSfxKey;
    }
}
