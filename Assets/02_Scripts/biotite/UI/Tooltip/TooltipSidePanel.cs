using System.Collections.Generic;
using UnityEngine;
using CastleSystem;

namespace UISystem
{
    // 기물 툴팁 옆에 붙는 상자, 막사의 병사와 이 기물로 하는 합체, 이 기물을 만드는 법을 늘어놓는다
    public class TooltipSidePanel : MonoBehaviour
    {
        private const float GAP = 8f;   // 툴팁과 상자 사이 (UI 단위)

        [SerializeField] private TooltipSection[] unitSections;   // 막사가 부르는 병사의 능력치·스킬·스킬 설명

        [SerializeField] private TooltipSection fusionSection;   // 이 기물이 재료인 조합
        [SerializeField] private TooltipSection sourceSection;   // 이 기물이 결과인 조합

        public Vector2 Size => gameObject.activeSelf ? ((RectTransform)transform).rect.size + new Vector2(GAP, 0f) : Vector2.zero;   // 툴팁 옆에 더 차지하는 크기

        /// <summary>병사와 조합을 그리고 하나도 없으면 상자를 끈다.</summary>
        /// <param name="data">기물</param>
        /// <param name="units">병사 능력치·스킬 구역, 막사가 아니면 빈 목록</param>
        public void Show(PieceData data, IReadOnlyList<TooltipBlock> units)
        {
            IReadOnlyList<FusionRecipe> recipes = Managers.Resource.TryGet(Defines.Resource.Data.FUSION_TABLE, out FusionTable table) ? table.Recipes : System.Array.Empty<FusionRecipe>();
            string fusions = PartTooltipText.Fusions(data, recipes);
            string sources = PartTooltipText.Sources(data, recipes);
            gameObject.SetActive(units.Count > 0 || fusions.Length > 0 || sources.Length > 0);
            for (int i = 0; i < unitSections.Length; i++)
            {
                if (i < units.Count) unitSections[i].Show(units[i]);
                else unitSections[i].gameObject.SetActive(false);
            }
            ShowSection(fusionSection, "합체", fusions);
            ShowSection(sourceSection, "만드는 법", sources);
        }

        /// <summary>툴팁의 왼쪽이나 오른쪽에 위를 맞춰 붙인다.</summary>
        /// <param name="left">왼쪽에 붙일지</param>
        public void SetSide(bool left)
        {
            RectTransform rect = (RectTransform)transform;
            rect.anchorMin = rect.anchorMax = new Vector2(left ? 0f : 1f, 1f);
            rect.pivot = new Vector2(left ? 1f : 0f, 1f);
            rect.anchoredPosition = new Vector2(left ? -GAP : GAP, 0f);
        }

        /// <summary>구역에 글을 쓰고 글이 없으면 끈다.</summary>
        /// <param name="section">구역</param>
        /// <param name="title">제목</param>
        /// <param name="text">조합 글</param>
        private static void ShowSection(TooltipSection section, string title, string text)
        {
            if (text.Length > 0) section.Show(new TooltipBlock(ETooltipBlock.Effect, title, text));
            else section.gameObject.SetActive(false);
        }
    }
}
