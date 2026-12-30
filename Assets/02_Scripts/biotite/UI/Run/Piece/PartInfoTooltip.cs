using UnityEngine;
using UnityEngine.UI;
using CastleSystem;

namespace UISystem
{
    // 놓지 않은 기물에 마우스를 올리면 뜨는 설명 상자, 상점·창고는 화면 아래 구석에, 도감·종족 선택은 칸 옆에 놓는다
    public class PartInfoTooltip : MonoBehaviour
    {
        private const float GAP = 14f;      // 블록과 상자 사이 (UI 단위)
        private const float MARGIN = 10f;   // 화면 가장자리 여백

        [SerializeField] private PartTooltipBody body;

        private TooltipScroll scroll;   // 화면보다 긴 설명을 휠로 내린다
        private Vector2 origin;         // 내리기 전 자리
        private float fullHeight;       // 조합 상자까지 잰 높이
        public bool CanScroll => scroll != null && scroll.CanScroll;   // 화면보다 길어 휠로 내리는 중인지

        /// <summary>기물 이름·수치·효과를 화면 왼쪽 아래에 띄운다, 카드를 가리면 오른쪽 아래 (상점·창고).</summary>
        /// <param name="card">가리지 않을 카드</param>
        /// <param name="data">기물</param>
        public void ShowInCorner(RectTransform card, PieceData data)
        {
            RectTransform rect = Draw(data);
            RectTransform parent = (RectTransform)rect.parent;
            Vector3[] corners = new Vector3[4];
            card.GetWorldCorners(corners);
            Bounds cardArea = new Bounds(corners[0], Vector3.zero);   // 기운 카드도 모서리를 모두 감싼다
            foreach (Vector3 point in corners) cardArea.Encapsulate(point);
            Rect avoided = TooltipCorner.ToLocal(parent, new Rect(cardArea.min, cardArea.size));
            Vector2 corner = TooltipCorner.Find(parent.rect, rect.rect.size, body.SideSize, avoided, out bool isRight);
            body.SetSide(isRight);
            Open(corner + rect.rect.size * 0.5f);
        }

        /// <summary>기물 이름·수치·효과를 그 칸 오른쪽에 띄운다, 자리가 없으면 왼쪽 (도감·종족 선택).</summary>
        /// <param name="anchor">마우스를 올린 칸</param>
        /// <param name="data">기물</param>
        public void Show(RectTransform anchor, PieceData data)
        {
            RectTransform rect = Draw(data);
            RectTransform parent = (RectTransform)rect.parent;
            Vector3[] corners = new Vector3[4];
            anchor.GetWorldCorners(corners);
            Vector2 min = parent.InverseTransformPoint(corners[0]);
            Vector2 max = parent.InverseTransformPoint(corners[2]);
            Vector2 half = rect.rect.size * 0.5f;
            Vector2 side = body.SideSize;
            float drop = Mathf.Max(0f, side.y - rect.rect.height);   // 조합 상자가 본문보다 아래로 내려오는 길이
            bool left = max.x + GAP + rect.rect.width + side.x + MARGIN > parent.rect.max.x;   // 조합 상자까지 오른쪽에 안 들어가면 왼쪽에 붙인다
            Vector2 center = new Vector2(left ? min.x - GAP - half.x : max.x + GAP + half.x, (min.y + max.y) * 0.5f);
            body.SetSide(left);
            Vector2 limitMin = parent.rect.min + half + Vector2.one * MARGIN + new Vector2(left ? side.x : 0f, drop);
            Vector2 limitMax = parent.rect.max - half - Vector2.one * MARGIN - new Vector2(left ? 0f : side.x, 0f);
            Open(new Vector2(Mathf.Clamp(center.x, limitMin.x, limitMax.x), Mathf.Min(limitMax.y, Mathf.Max(limitMin.y, center.y))));   // 화면보다 길면 이름이 있는 위쪽을 보인다
        }

        /// <summary>상자를 맨 앞에 켜고 기물 글을 채워 높이를 맞춘다.</summary>
        /// <param name="data">기물</param>
        /// <returns>크기가 정해진 상자</returns>
        private RectTransform Draw(PieceData data)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            body.Show(new EffectAccount(new PlacedPart(data, Vector2Int.zero, 0)), PartTooltipText.SubLine(data), PartTooltipText.Blocks(data));
            RectTransform rect = (RectTransform)transform;
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            return rect;
        }

        /// <summary>상자를 정한 자리에 놓고 맨 위부터 보인다.</summary>
        /// <param name="center">상자 가운데 (부모 기준)</param>
        private void Open(Vector2 center)
        {
            origin = center;
            fullHeight = Mathf.Max(((RectTransform)transform).rect.height, body.SideSize.y);
            scroll ??= new TooltipScroll((RectTransform)transform.parent);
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
