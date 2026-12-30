using System.Collections.Generic;
using UnityEngine;

namespace UISystem
{
    // 막사 툴팁 옆에 붙는 상자, 병사의 능력치와 스킬을 늘어놓는다
    public class TooltipSidePanel : MonoBehaviour
    {
        private const float GAP = 8f;   // 툴팁과 상자 사이 (UI 단위)

        [SerializeField] private TooltipSection[] unitSections;   // 막사가 부르는 병사의 능력치·스킬·스킬 설명

        public Vector2 Size => gameObject.activeSelf ? ((RectTransform)transform).rect.size + new Vector2(GAP, 0f) : Vector2.zero;   // 툴팁 옆에 더 차지하는 크기

        /// <summary>병사 구역을 그리고 막사가 아니면 상자를 끈다.</summary>
        /// <param name="units">병사 능력치·스킬 구역, 막사가 아니면 빈 목록</param>
        public void Show(IReadOnlyList<TooltipBlock> units)
        {
            gameObject.SetActive(units.Count > 0);
            for (int i = 0; i < unitSections.Length; i++)
            {
                if (i < units.Count) unitSections[i].Show(units[i]);
                else unitSections[i].gameObject.SetActive(false);
            }
        }

        /// <summary>툴팁의 왼쪽이나 오른쪽에 위를 맞춰 붙인다.</summary>
        /// <param name="left">왼쪽에 붙일지</param>
        /// <param name="shift">툴팁에서 더 뗄 거리 (별 범위 건너편에 둘 때)</param>
        public void SetSide(bool left, float shift)
        {
            RectTransform rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = new Vector2(left ? 0f : 1f, 1f);
            rect.pivot = new Vector2(left ? 1f : 0f, 1f);
            rect.anchoredPosition = new Vector2(left ? -GAP - shift : GAP + shift, 0f);
        }
    }
}
