using UISystem;
using TMPro;
using UnityEngine;

namespace SkillTree.UI
{
    // 스킬 노드 툴팁, 받은 이름·종류·효과·비용·상태 문구만 그린다
    public class SkillNodeTooltipUI : TooltipUI
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text typeText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private TMP_Text costText;
        [SerializeField] private TMP_Text stateText;

        /// <summary>노드 정보를 그리고 마우스 옆에 놓는다.</summary>
        /// <param name="nodeName">노드 이름</param>
        /// <param name="type">노드 종류 문구</param>
        /// <param name="stats">효과 줄 (비면 숨김)</param>
        /// <param name="cost">비용 문구</param>
        /// <param name="state">할당 상태 문구</param>
        public void SetContent(string nodeName, string type, string stats, string cost, string state)
        {
            nameText.text = nodeName;
            typeText.text = type;
            statsText.text = stats;
            statsText.gameObject.SetActive(!string.IsNullOrEmpty(stats));
            costText.text = cost;
            stateText.text = state;
            Place();
        }
    }
}
