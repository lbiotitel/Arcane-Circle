using UnityEngine;

namespace Maps
{
    // 다음 방 하나를 가리키는 공중에 뜬 노드 종류 아이콘, 마우스를 올리면 커지고 밝아진다
    public class RouteSign : MonoBehaviour
    {
        private const float ICON_HEIGHT = 1.4f;        // 아이콘 가운데 높이 (m)
        private const float ICON_SIZE = 0.8f;          // 아이콘 긴 변 (m)
        private const float HIGHLIGHT_SCALE = 1.25f;   // 강조할 때 커지는 배율
        private static readonly Color NORMAL_COLOR = new Color(0.85f, 0.85f, 0.85f);

        private SpriteRenderer iconRenderer;
        private Vector3 iconScale;   // 강조하지 않을 때 크기

        public MapNode Node { get; private set; }

        /// <summary>아이콘과 클릭용 충돌체를 만들고 노드를 기억한다.</summary>
        /// <param name="node">가리킬 노드</param>
        /// <param name="icon">노드 종류 아이콘</param>
        public void Init(MapNode node, Sprite icon)
        {
            Node = node;
            iconRenderer = new GameObject("Icon").AddComponent<SpriteRenderer>();
            iconRenderer.transform.SetParent(transform, false);
            iconRenderer.transform.localPosition = new Vector3(0f, ICON_HEIGHT, 0f);
            iconRenderer.sprite = icon;
            iconRenderer.color = NORMAL_COLOR;
            Vector3 size = icon != null ? icon.bounds.size : Vector3.one;
            iconScale = Vector3.one * (ICON_SIZE / Mathf.Max(size.x, size.y, 0.001f));
            iconRenderer.transform.localScale = iconScale;
            BoxCollider clickArea = iconRenderer.gameObject.AddComponent<BoxCollider>();
            clickArea.size = new Vector3(size.x, size.y, 0.2f / iconScale.z);
        }

        /// <summary>아이콘을 키우고 밝히거나 원래대로 돌린다.</summary>
        /// <param name="highlighted">강조할지</param>
        public void SetHighlighted(bool highlighted)
        {
            iconRenderer.transform.localScale = highlighted ? iconScale * HIGHLIGHT_SCALE : iconScale;
            iconRenderer.color = highlighted ? Color.white : NORMAL_COLOR;
        }
    }
}
