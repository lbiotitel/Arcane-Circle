using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 블록에 마우스를 올리면 뜨는 설명 상자와 그 아래 아이콘 설명, 상점·창고와 도감이 쓰며 블록 옆이나 위에 화면을 벗어나지 않게 놓는다
    public class PartInfoTooltip : MonoBehaviour
    {
        private const float GAP = 14f;      // 블록과 상자 사이 (UI 단위)
        private const float GAP_ABOVE = 72f;   // 위에 띄울 때 간격, 블록 위로 한 칸 솟은 그림을 피한다
        private const float MARGIN = 10f;   // 화면 가장자리 여백

        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text statText;     // 기본 수치
        [SerializeField] private TMP_Text effectText;   // 조건 소제목과 효과

        [SerializeField] private PieceShapeView shapeView;   // 돌리지 않은 칸 모양과 효과 범위

        [SerializeField] private Image frame;           // 등급 색 테두리
        [SerializeField] private KeywordPanel keywords;   // 아이콘 설명

        [SerializeField] private TMP_Text gradeText;   // 맨 아래 왼쪽
        [SerializeField] private TMP_Text typeText;    // 맨 아래 오른쪽 종류·태그

        /// <summary>블록의 기물 이름·수치·효과를 띄운다.</summary>
        /// <param name="block">마우스를 올린 블록</param>
        /// <param name="above">블록 위에 띄울지, 아니면 오른쪽</param>
        public void Show(PartBlockView block, bool above)
        {
            Show(block.Rect, block.Data, block.Level, above);
        }

        /// <summary>기물 이름·수치·효과를 그 칸 옆이나 위에 띄운다.</summary>
        /// <param name="anchor">마우스를 올린 칸</param>
        /// <param name="data">기물</param>
        /// <param name="level">레벨</param>
        /// <param name="above">칸 위에 띄울지, 아니면 오른쪽 (자리가 없으면 왼쪽)</param>
        public void Show(RectTransform anchor, WagonPartData data, int level, bool above)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Write(data, level);
            RectTransform rect = (RectTransform)transform;
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);   // 글 길이에 맞춘 높이로 자리를 잡는다
            RectTransform parent = (RectTransform)transform.parent;
            Vector3[] corners = new Vector3[4];
            anchor.GetWorldCorners(corners);
            Vector2 min = parent.InverseTransformPoint(corners[0]);
            Vector2 max = parent.InverseTransformPoint(corners[2]);
            Vector2 half = rect.rect.size * 0.5f;
            Vector2 center = (min + max) * 0.5f;
            if (above) center.y = max.y + GAP_ABOVE + half.y;
            else center.x = max.x + GAP + rect.rect.width + MARGIN <= parent.rect.max.x ? max.x + GAP + half.x : min.x - GAP - half.x;
            Vector2 limitMin = parent.rect.min + half + Vector2.one * MARGIN;
            Vector2 limitMax = parent.rect.max - half - Vector2.one * MARGIN;
            rect.localPosition = new Vector2(Mathf.Clamp(center.x, limitMin.x, limitMax.x), Mathf.Clamp(center.y, limitMin.y, limitMax.y));
        }

        /// <summary>툴팁을 닫는다.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }

        /// <summary>그 레벨의 글을 구역마다 쓰고 쓸 것이 없는 구역은 끈다.</summary>
        /// <param name="data">기물</param>
        /// <param name="level">레벨</param>
        private void Write(WagonPartData data, int level)
        {
            bool castle = data.Kind == EWagonPartKind.Castle;   // 성은 등급이 없다
            nameText.text = level > 1 ? $"{data.DisplayName} Lv{level}" : data.DisplayName;
            nameText.color = castle ? FactionStyle.GetColor(data.Faction) : GradeStyle.GetColor(data.Grade);
            frame.color = nameText.color;
            shapeView.Show(new PlacedPart(data, Vector2Int.zero, 0));
            statText.text = PartTooltipText.BaseStats(data, level);
            effectText.text = PartTooltipText.Effects(data, level);
            effectText.gameObject.SetActive(effectText.text.Length > 0);
            keywords.Show(statText.text + effectText.text, PartTooltipText.Statuses(data, level));
            gradeText.text = castle ? string.Empty : GradeStyle.GetName(data.Grade);
            gradeText.color = nameText.color;
            typeText.text = EquipmentText.TypeLine(data);
        }
    }
}
