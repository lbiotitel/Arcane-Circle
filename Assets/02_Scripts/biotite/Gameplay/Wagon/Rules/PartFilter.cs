using System.Collections.Generic;

namespace WagonSystem
{
    // 종류·태그 목록으로 기물을 거른다
    public static class PartFilter
    {
        /// <summary>종류와 태그가 모두 맞는지 확인한다 (빈 목록은 모두 맞다).</summary>
        /// <param name="data">기물</param>
        /// <param name="kinds">받을 종류</param>
        /// <param name="tags">받을 태그, 하나라도 있으면 된다</param>
        /// <returns>맞는지</returns>
        public static bool Matches(WagonPartData data, IReadOnlyList<EWagonPartKind> kinds, IReadOnlyList<EPieceTag> tags)
        {
            bool kindMatches = kinds.Count == 0;
            foreach (EWagonPartKind kind in kinds) kindMatches |= kind == data.Kind;
            bool tagMatches = tags.Count == 0;
            foreach (EPieceTag tag in tags) tagMatches |= data.HasTag(tag);
            return kindMatches && tagMatches;
        }

        /// <summary>거르는 조건을 이름으로 쓴다.</summary>
        /// <param name="kinds">받을 종류</param>
        /// <param name="tags">받을 태그</param>
        /// <returns>예: "포탑·막사", "#폭발", 조건이 없으면 "기물"</returns>
        public static string Describe(IReadOnlyList<EWagonPartKind> kinds, IReadOnlyList<EPieceTag> tags)
        {
            List<string> names = new List<string>();
            if (kinds.Count > 0) names.Add(EquipmentText.KindNames(kinds));
            foreach (EPieceTag tag in tags) names.Add($"#{EquipmentText.TagName(tag)}");
            return names.Count > 0 ? string.Join(" ", names) : "기물";
        }
    }
}
