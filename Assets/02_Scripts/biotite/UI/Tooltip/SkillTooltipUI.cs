using Skills;
using TMPro;
using UnityEngine;

namespace UISystem
{
    // 스킬 툴팁, 이름·등급·종류(평타·충전 스킬)·설명과 원소·피해 배율·충전 횟수를 그린다 (등록 창·HUD 스킬 칸·평타 칸)
    public class SkillTooltipUI : TooltipUI
    {
        private const string DAMAGE_COLOR = "#FF4D4D";   // 피해 배율 글자색

        [SerializeField] private Color basicAttackColor = new Color32(0x9F, 0xD3, 0xFF, 0xFF);   // 종류 줄 "평타" 색
        [SerializeField] private Color chargeSkillColor = new Color32(0xFF, 0xD3, 0x6B, 0xFF);   // 종류 줄 "충전 스킬" 색

        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text gradeText;
        [SerializeField] private TMP_Text typeText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text skillText;

        /// <summary>스킬 정보를 그리고 마우스 옆에 놓는다.</summary>
        /// <param name="skill">보여 줄 스킬</param>
        public void OpenUI(SkillData skill)
        {
            nameText.text = string.IsNullOrEmpty(skill.DisplayName) ? skill.name : skill.DisplayName;
            gradeText.text = GradeStyle.GetName(skill.Grade);
            gradeText.color = GradeStyle.GetColor(skill.Grade);
            DrawType(skill);
            descriptionText.text = skill.Description;
            descriptionText.gameObject.SetActive(!string.IsNullOrEmpty(skill.Description));
            skillText.text = BuildStats(skill);
            Place();
        }

        /// <summary>스킬 종류 줄을 그린다. 평타·충전 스킬이 아니면 숨긴다.</summary>
        /// <param name="skill">스킬</param>
        private void DrawType(SkillData skill)
        {
            bool basic = skill is BasicAttackSkillData;
            bool charge = skill is CooldownSkillData;
            typeText.gameObject.SetActive(basic || charge);
            typeText.text = basic ? "[평타]" : "[충전 스킬]";
            typeText.color = basic ? basicAttackColor : chargeSkillColor;
        }

        /// <summary>원소·피해 배율·충전 횟수 줄을 만든다.</summary>
        /// <param name="skill">스킬</param>
        /// <returns>표시 문구</returns>
        private static string BuildStats(SkillData skill)
        {
            string element = $"원소 {ElementStyle.GetName(skill.Element)}";
            if (skill is CooldownSkillData cooldownSkill) return $"{element}\n{FormatDamage(cooldownSkill.SkillDamage)}\n평타 {cooldownSkill.HitsRequired}회마다 자동 발동";
            if (skill is BasicAttackSkillData basicAttack) return $"{element}\n{FormatDamage(basicAttack.SkillDamage)}";
            return element;
        }

        /// <summary>피해 배율 줄을 피해 색으로 만든다.</summary>
        /// <param name="damage">피해 배율</param>
        /// <returns>표시 문구</returns>
        private static string FormatDamage(double damage)
        {
            return $"<color={DAMAGE_COLOR}>피해 배율 ×{damage:0.##}</color>";
        }
    }
}
