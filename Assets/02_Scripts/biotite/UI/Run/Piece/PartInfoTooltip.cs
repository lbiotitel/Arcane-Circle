using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 블록에 마우스를 올리면 뜨는 설명 상자, 상점·창고와 도감이 쓰며 블록 옆이나 위에 화면을 벗어나지 않게 놓는다
    public class PartInfoTooltip : MonoBehaviour
    {
        private const float GAP = 14f;      // 블록과 상자 사이 (UI 단위)
        private const float GAP_ABOVE = 72f;   // 위에 띄울 때 간격, 블록 위로 한 칸 솟은 그림을 피한다
        private const float MARGIN = 10f;   // 화면 가장자리 여백

        [SerializeField] private PartTooltipBody body;

        private TooltipScroll scroll;   // 화면보다 긴 설명을 휠로 내린다
        private Vector2 origin;         // 내리기 전 자리
        private float fullHeight;       // 조합 상자까지 잰 높이
        public bool CanScroll => scroll != null && scroll.CanScroll;   // 화면보다 길어 휠로 내리는 중인지

        /// <summary>블록의 기물 이름·수치·효과를 띄운다.</summary>
        /// <param name="block">마우스를 올린 블록</param>
        /// <param name="above">블록 위에 띄울지, 아니면 오른쪽</param>
        public void Show(PartBlockView block, bool above)
        {
            Show(block.Rect, block.Data, above);
        }

        /// <summary>기물 이름·수치·효과를 그 칸 옆이나 위에 띄운다.</summary>
        /// <param name="anchor">마우스를 올린 칸</param>
        /// <param name="data">기물</param>
        /// <param name="above">칸 위에 띄울지, 아니면 오른쪽 (자리가 없으면 왼쪽)</param>
        public void Show(RectTransform anchor, WagonPartData data, bool above)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            body.Show(new EffectAccount(new PlacedPart(data, Vector2Int.zero, 0)), PartTooltipText.SubLine(data), PartTooltipText.Blocks(data));
            RectTransform rect = (RectTransform)transform;
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);   // 글 길이에 맞춘 높이로 자리를 잡는다
            RectTransform parent = (RectTransform)transform.parent;
            Vector3[] corners = new Vector3[4];
            anchor.GetWorldCorners(corners);
            Vector2 min = parent.InverseTransformPoint(corners[0]);
            Vector2 max = parent.InverseTransformPoint(corners[2]);
            Vector2 half = rect.rect.size * 0.5f;
            Vector2 center = (min + max) * 0.5f;
            Vector2 side = body.SideSize;
            float drop = Mathf.Max(0f, side.y - rect.rect.height);   // 조합 상자가 본문보다 아래로 내려오는 길이
            float anchorRight = above ? center.x + half.x : max.x + GAP + rect.rect.width;
            bool left = anchorRight + side.x + MARGIN > parent.rect.max.x;   // 조합 상자까지 오른쪽에 안 들어가면 왼쪽에 붙인다
            if (above) center.y = max.y + GAP_ABOVE + drop + half.y;
            else center.x = left ? min.x - GAP - half.x : max.x + GAP + half.x;
            body.SetSide(left);
            Vector2 limitMin = parent.rect.min + half + Vector2.one * MARGIN + new Vector2(left ? side.x : 0f, drop);
            Vector2 limitMax = parent.rect.max - half - Vector2.one * MARGIN - new Vector2(left ? 0f : side.x, 0f);
            origin = new Vector2(Mathf.Clamp(center.x, limitMin.x, limitMax.x), Mathf.Min(limitMax.y, Mathf.Max(limitMin.y, center.y)));   // 화면보다 길면 이름이 있는 위쪽을 보인다
            fullHeight = rect.rect.height + drop;
            scroll ??= new TooltipScroll(parent);
            scroll.Reset();
            Scroll();
        }

        /// <summary>화면보다 길면 휠로 내린다.</summary>
        private void Update()
        {
            if (CanScroll) Scroll();
        }

        /// <summary>휠만큼 올려 놓고 스크롤 바를 그린다.</summary>
        private void Scroll()
        {
            RectTransform rect = (RectTransform)transform;
            Rect area = ((RectTransform)rect.parent).rect;
            rect.localPosition = origin + Vector2.up * scroll.Tick(fullHeight, area.height - MARGIN * 2f);
            scroll.DrawBar(new Vector2(origin.x + rect.rect.width * 0.5f, area.yMax - MARGIN));
        }

        /// <summary>꺼질 때 스크롤 바도 끈다.</summary>
        private void OnDisable()
        {
            scroll?.Hide();
        }

        /// <summary>툴팁을 닫는다.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
