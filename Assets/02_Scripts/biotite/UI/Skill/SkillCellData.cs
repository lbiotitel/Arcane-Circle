using UnityEngine;

namespace Skills.UI
{
    // 스킬 칸 하나에 그릴 값
    public readonly struct SkillCellData
    {
        public readonly Sprite Icon;
        public readonly string Name;
        public readonly Color GradeColor;   // 이름 글자색

        /// <summary>칸에 그릴 값을 담는다.</summary>
        /// <param name="icon">스킬 아이콘, 없으면 null</param>
        /// <param name="name">표시 이름</param>
        /// <param name="gradeColor">등급 색</param>
        public SkillCellData(Sprite icon, string name, Color gradeColor)
        {
            Icon = icon;
            Name = name;
            GradeColor = gradeColor;
        }
    }
}
