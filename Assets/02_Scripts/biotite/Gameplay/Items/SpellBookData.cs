using Skills;
using UnityEngine;

namespace Items
{
    // 마법서 아이템 데이터, 등록하면 가진 스킬을 익힌다
    [CreateAssetMenu(fileName = "NewSpellBookData", menuName = "Items/Spell Book Data")]
    public class SpellBookData : ItemData
    {
        [SerializeField] private SkillData skill;

        public SkillData Skill => skill;
    }
}
