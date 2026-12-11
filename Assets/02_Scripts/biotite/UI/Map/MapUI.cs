using System;
using System.Collections.Generic;
using UISystem;
using UnityEngine;
using UnityEngine.UI;

namespace Maps.UI
{
    // 지도 시트: 지도로 노드·선을 만들고 받은 상태만 그리며, 노드 클릭은 이벤트로 내보낸다
    public class MapUI : UIBase
    {
        // 노드 종류별 아이콘
        [Serializable]
        private class NodeTypeIcon
        {
            [SerializeField] private EMapNodeType type;
            [SerializeField] private Sprite sprite;

            public EMapNodeType Type => type;
            public Sprite Sprite => sprite;
        }

        [SerializeField] private Button closeButton;

        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private RectTransform content;   // 지도 높이에 맞춰 늘어나는 스크롤 내용
        [SerializeField] private RectTransform lineRoot;   // content 아래 가운데 기준
        [SerializeField] private RectTransform nodeRoot;   // content 아래 가운데 기준
        [SerializeField] private MapNodeView nodePrefab;
        [SerializeField] private MapLineView linePrefab;

        [SerializeField] private Vector2 spacing = new Vector2(130f, 130f);   // 열·층 간격
        [SerializeField] private float jitter = 15f;                           // 노드 위치 흔들림 최대치
        [SerializeField] private float padding = 70f;                          // 맨 아래·맨 위 노드와 content 끝 사이 여백

        [SerializeField] private List<NodeTypeIcon> icons = new List<NodeTypeIcon>();

        private readonly Dictionary<MapNode, MapNodeView> nodeViews = new Dictionary<MapNode, MapNodeView>();
        private readonly List<(MapNode from, MapNode to, MapLineView view)> lineViews = new List<(MapNode, MapNode, MapLineView)>();
        private readonly HashSet<MapNode> visitedNodes = new HashSet<MapNode>();   // 선 활성 판정용

        public event Action<MapNode> OnNodeClicked;

        /// <summary>닫기 버튼을 연결한다.</summary>
        private void Awake()
        {
            closeButton.onClick.AddListener(CloseSelf);
        }

        /// <summary>기존 노드·선을 지우고 지도로 새로 만든 뒤 맨 아래(0층)로 스크롤한다. 흔들림은 지도 시드로 정해 매번 같다.</summary>
        /// <param name="graph">그릴 지도</param>
        public void Build(MapGraph graph)
        {
            Clear();
            content.sizeDelta = new Vector2(content.sizeDelta.x, padding * 2f + (graph.FloorCount - 1) * spacing.y);
            System.Random random = new System.Random(graph.Seed);
            Dictionary<MapNode, Vector2> positions = new Dictionary<MapNode, Vector2>();
            for (int floor = 0; floor < graph.FloorCount; floor++)
            {
                foreach (MapNode node in graph.GetFloor(floor))
                {
                    positions[node] = GetPosition(node, graph, random);
                    CreateNode(node, positions[node]);
                }
            }
            foreach (KeyValuePair<MapNode, Vector2> pair in positions)
            {
                foreach (MapNode next in pair.Key.Next) CreateLine(pair.Key, next, pair.Value, positions[next]);
            }
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 0f;
        }

        /// <summary>닫기 버튼을 보이거나 숨긴다.</summary>
        /// <param name="closable">닫을 수 있는지</param>
        public void SetClosable(bool closable)
        {
            closeButton.gameObject.SetActive(closable);
        }

        /// <summary>노드 표시 상태를 바꾸고 그 노드에 이어진 선을 갱신한다.</summary>
        /// <param name="node">바꿀 노드</param>
        /// <param name="state">표시 상태</param>
        public void SetNodeState(MapNode node, EMapNodeState state)
        {
            if (!nodeViews.TryGetValue(node, out MapNodeView view)) return;
            view.Refresh(state);
            if (state == EMapNodeState.Visited) visitedNodes.Add(node);
            else visitedNodes.Remove(node);
            foreach ((MapNode from, MapNode to, MapLineView lineView) in lineViews)
            {
                if (from == node || to == node) lineView.Refresh(visitedNodes.Contains(from) && visitedNodes.Contains(to));
            }
        }

        /// <summary>격자 위치에 흔들림을 더한 UI 좌표를 구한다. 0층이 아래, 보스는 가운데에 흔들림 없이 둔다.</summary>
        /// <param name="node">위치를 구할 노드</param>
        /// <param name="graph">노드가 속한 지도</param>
        /// <param name="random">흔들림 난수</param>
        /// <returns>content 아래 가운데 기준 좌표</returns>
        private Vector2 GetPosition(MapNode node, MapGraph graph, System.Random random)
        {
            float y = padding + node.Floor * spacing.y;
            if (node.Type == EMapNodeType.Boss) return new Vector2(0f, y);
            float x = (node.Column - (graph.ColumnCount - 1) * 0.5f) * spacing.x;
            Vector2 offset = new Vector2((float)(random.NextDouble() * 2d - 1d), (float)(random.NextDouble() * 2d - 1d)) * jitter;
            return new Vector2(x, y) + offset;
        }

        /// <summary>노드 뷰를 만들어 배치하고 클릭을 이벤트로 잇는다.</summary>
        /// <param name="node">만들 노드</param>
        /// <param name="position">UI 좌표</param>
        private void CreateNode(MapNode node, Vector2 position)
        {
            MapNodeView view = Instantiate(nodePrefab, nodeRoot);
            ((RectTransform)view.transform).anchoredPosition = position;
            view.Init(GetIcon(node.Type), () => OnNodeClicked?.Invoke(node));
            nodeViews.Add(node, view);
        }

        /// <summary>두 노드를 잇는 선을 만든다.</summary>
        /// <param name="from">아래 노드</param>
        /// <param name="to">위 노드</param>
        /// <param name="fromPosition">아래 노드 UI 좌표</param>
        /// <param name="toPosition">위 노드 UI 좌표</param>
        private void CreateLine(MapNode from, MapNode to, Vector2 fromPosition, Vector2 toPosition)
        {
            MapLineView view = Instantiate(linePrefab, lineRoot);
            view.Init(fromPosition, toPosition);
            view.Refresh(false);
            lineViews.Add((from, to, view));
        }

        /// <summary>종류에 맞는 아이콘을 찾는다.</summary>
        /// <param name="type">노드 종류</param>
        /// <returns>아이콘, 없으면 null</returns>
        private Sprite GetIcon(EMapNodeType type)
        {
            foreach (NodeTypeIcon icon in icons)
            {
                if (icon.Type == type) return icon.Sprite;
            }
            return null;
        }

        /// <summary>만든 노드·선을 모두 지운다.</summary>
        private void Clear()
        {
            foreach (MapNodeView view in nodeViews.Values) Destroy(view.gameObject);
            foreach ((MapNode _, MapNode _, MapLineView view) in lineViews) Destroy(view.gameObject);
            nodeViews.Clear();
            lineViews.Clear();
            visitedNodes.Clear();
        }
    }
}
