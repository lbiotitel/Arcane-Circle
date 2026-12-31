using UnityEngine;
using UnityEngine.UI;
using CastleSystem;

namespace UISystem
{
    // 놓지 않은 기물에 마우스를 올리면 뜨는 설명 상자, 그 칸이나 카드 바로 옆에 놓는다
    public class PartInfoTooltip : MonoBehaviour
    {
        [SerializeField] private PartTooltipBody body;

        private TooltipScroll scroll;   // 화면보다 긴 설명을 휠로 내린다
        private Rect pointed;           // 가리키는 것의 화면 자리
        private Rect kept;              // 비울 화면 자리
        private Vector2 origin;         // 내리기 전 자리
        private float fullHeight;       // 병사 상자까지 잰 높이
        public bool CanScroll => scroll != null && scroll.CanScroll;   // 화면보다 길어 휠로 내리는 중인지

        /// <summary>기물 이름·수치·효과를 마우스를 올린 칸이나 카드 바로 옆에 띄운다.</summary>
        /// <param name="anchor">마우스를 올린 칸이나 카드</param>
        /// <param name="data">기물</param>
        public void Show(RectTransform anchor, PieceData data)
        {
            Rect pointed = TooltipPlacer.ToScreen(anchor);
            Show(pointed, pointed, data);
        }

        /// <summary>기물 이름·수치·효과를 비울 자리를 피해 가리키는 것 옆에 띄운다.</summary>
        /// <param name="pointed">가리키는 것의 화면 자리</param>
        /// <param name="kept">비울 화면 자리</param>
        /// <param name="data">기물</param>
        public void Show(Rect pointed, Rect kept, PieceData data)
        {
            this.pointed = pointed;
            this.kept = kept;
            Draw(data);
            Place();
        }

        /// <summary>글에 높이를 맞추고 가리키는 것 옆에 놓는다.</summary>
        private void Place()
        {
            RectTransform rect = (RectTransform)transform;
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            RectTransform parent = (RectTransform)rect.parent;
            Vector2 size = rect.rect.size;
            TooltipSpot spot = TooltipPlacer.Find(parent.rect, size, body.SideSize, TooltipPlacer.ToLocal(parent, pointed), TooltipPlacer.ToLocal(parent, kept));
            body.SetSide(spot);
            Open(spot.Corner + size * 0.5f);
        }

        /// <summary>상자를 맨 앞에 켜고 기물 글을 채운다.</summary>
        /// <param name="data">기물</param>
        private void Draw(PieceData data)
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            body.Show(new EffectAccount(new PlacedPart(data, Vector2Int.zero, 0)), PartTooltipText.SubLine(data), PartTooltipText.Blocks(data));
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
            rect.localPosition = origin + Vector2.up * scroll.Tick(fullHeight, area.height - TooltipPlacer.MARGIN * 2f);
            scroll.DrawBar(new Vector2(origin.x + rect.rect.width * 0.5f, area.yMax - TooltipPlacer.MARGIN));
        }

        /// <summary>자세히 보기를 켜고 끌 때 자리를 다시 잡는다.</summary>
        private void OnEnable()
        {
            body.OnRedrawn += Place;
        }

        /// <summary>꺼질 때 구독을 풀고 스크롤 바도 끈다.</summary>
        private void OnDisable()
        {
            body.OnRedrawn -= Place;
            scroll?.Hide();
        }

        /// <summary>툴팁을 닫는다.</summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
