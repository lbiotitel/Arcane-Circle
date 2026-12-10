using Items;
using Skills;
using TMPro;
using UnityEngine;

namespace UISystem
{
    // 마법서 툴팁, 공통 정보 아래에 담긴 스킬의 원소·피해 배율·마나·쿨타임을 그린다
    public class SpellBookTooltipUI : ItemTooltipUI
    {
        private const string DAMAGE_COLOR = "#FF4D4D";   // 피해 배율 글자색

        [SerializeField] private TMP_Text skillText;

        /// <summary>공통 정보를 그린 뒤 마법서 스킬 정보를 그린다.</summary>
        /// <param name="data">보여 줄 아이템 (마법서가 아니면 스킬 정보를 숨긴다)</param>
        protected override void Draw(ItemData data)
        {
            base.Draw(data);
            SkillData skill = data is SpellBookData book ? book.Skill : null;
            skillText.gameObject.SetActive(skill != null);
            if (skill == null)
            {
                return;
            }
            string text = $"스킬 {skill.DisplayName}\n원소 {GetElementName(skill.Element)}";
            if (skill is CooldownSkillData cooldownSkill)
            {
                text += $"\n<color={DAMAGE_COLOR}>피해 배율 ×{cooldownSkill.SkillDamage:0.##}</color>\n쿨타임 {cooldownSkill.Cooldown:0.##}초";
            }
            if (skill is ActiveSkillData activeSkill)
            {
                text += $"\n마나 {activeSkill.ManaCost:0.#}";
            }
            skillText.text = text;
        }

        /// <summary>원소의 한글 이름을 반환한다.</summary>
        /// <param name="element">스킬 원소</param>
        /// <returns>표시 이름</returns>
        private static string GetElementName(EElementType element)
        {
            switch (element)
            {
                case EElementType.Water:
                    return "물";
                case EElementType.Fire:
                    return "불";
                case EElementType.Earth:
                    return "땅";
                case EElementType.Light:
                    return "빛";
                default:
                    return "어둠";
            }
        }
    }
}
