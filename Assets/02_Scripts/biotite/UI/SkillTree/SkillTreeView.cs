using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SkillTree.UI
{
    // 트리 레이아웃으로 노드·라인을 생성하고, 받은 상태만 그리며 노드·환불 버튼 클릭은 이벤트로 내보낸다
    public class SkillTreeView : MonoBehaviour
    {
        [SerializeField] private RectTransform lineRoot;
        [SerializeField] private Button refundButton;
        [SerializeField] private RectTransform nodeRoot;
        [SerializeField] private float positionScale = 1f;
        [SerializeField] private RectTransform content;       // Lines·Nodes의 부모, 확대·이동 대상
        [SerializeField] private float marginRatio = 0.2f;    // 트리 크기 대비 한쪽 여백
        [SerializeField] private float maxZoom = 2.5f;
        [SerializeField] private float zoomStep = 0.1f;       // 휠 한 칸당 배율 변화

        [SerializeField] private float lineGrowDuration = 0.25f;
        [SerializeField] private float nodeDropStagger = 0.06f;    // 새 노드가 여럿일 때 하나씩 떨어지는 간격

        private readonly Dictionary<int, List<int>> neighbors = new Dictionary<int, List<int>>();   // 노드별 연결된 노드 id
        private int startId = -1;
        private bool revealDirty;   // 할당이 바뀌어 보일 노드를 다시 정해야 하는지

        private readonly Dictionary<int, SkillNodeView> nodeViews = new Dictionary<int, SkillNodeView>();
        private readonly List<SkillLineView> lineViews = new List<SkillLineView>();
        private readonly HashSet<int> allocatedIds = new HashSet<int>();   // 라인 활성·밝기 판정용
        private Canvas canvas;
        private Vector2 treeSize;   // 여백을 포함한 트리 크기 (UI 단위)
        private float zoom = 1f;

        public event Action<int> OnNodeClicked;
        public event Action<int> OnNodeHovered;     // 마우스를 올린 노드 id
        public event Action OnNodeHoverEnded;
        public event Action OnRefundClicked;
        public event Action OnShown;   // 시트가 열려 화면에 보이기 시작함

        public bool IsShown => isActiveAndEnabled;

        /// <summary>화면 좌표 변환에 쓸 루트 캔버스를 찾고 환불 버튼 클릭을 연결한다.</summary>
        private void Awake()
        {
            canvas = GetComponentInParent<Canvas>().rootCanvas;
            refundButton.onClick.AddListener(HandleRefundClicked);
        }

        /// <summary>보이기 시작하면 알린다.</summary>
        private void OnEnable()
        {
            OnShown?.Invoke();
        }

        /// <summary>기존 노드·라인을 지우고 레이아웃으로 새로 생성한다.</summary>
        /// <param name="layout">그릴 트리 레이아웃</param>
        public void Build(SkillTreeAsset layout)
        {
            Clear();
            CreateViews(layout);
        }

        /// <summary>노드 색·랭크를 바꾸고 그 노드에 이어진 라인의 활성 여부를 갱신한다.</summary>
        /// <param name="nodeId">노드 id</param>
        /// <param name="allocated">1랭크 이상 찍었는지</param>
        /// <param name="canAllocate">지금 랭크를 올릴 수 있는지</param>
        /// <param name="rank">현재 랭크</param>
        /// <param name="maxRank">최대 랭크</param>
        public void SetNodeState(int nodeId, bool allocated, bool canAllocate, int rank, int maxRank)
        {
            if (!nodeViews.TryGetValue(nodeId, out SkillNodeView nodeView))
            {
                return;
            }
            nodeView.Refresh(allocated, canAllocate, rank, maxRank);
            bool changed = allocated ? allocatedIds.Add(nodeId) : allocatedIds.Remove(nodeId);
            if (changed) revealDirty = true;
            foreach (SkillLineView lineView in lineViews)
            {
                if (lineView.FromId == nodeId || lineView.ToId == nodeId)
                {
                    lineView.Refresh(allocatedIds.Contains(lineView.FromId) && allocatedIds.Contains(lineView.ToId));
                }
            }
        }

        /// <summary>할당이 바뀐 프레임 끝에 한 번만 보일 노드를 다시 정한다.</summary>
        private void LateUpdate()
        {
            if (!revealDirty) return;
            revealDirty = false;
            RefreshReveal();
        }

        /// <summary>시작·할당 노드와 그 이웃만 보이게 하고, 한쪽 끝이 할당된 라인만 보이게 한다. 새 노드는 떨어뜨리고 선은 착지 뒤 잇는다.</summary>
        private void RefreshReveal()
        {
            HashSet<int> lit = new HashSet<int>(allocatedIds) { startId };
            HashSet<int> shown = new HashSet<int>(lit);
            foreach (int id in lit) if (neighbors.TryGetValue(id, out List<int> list)) shown.UnionWith(list);
            Dictionary<int, float> landTimes = new Dictionary<int, float>();   // 새로 떨어지는 노드의 착지까지 남은 시간
            foreach (KeyValuePair<int, SkillNodeView> pair in nodeViews)
            {
                bool show = shown.Contains(pair.Key);
                bool appeared = show && !pair.Value.gameObject.activeSelf;
                pair.Value.gameObject.SetActive(show);
                if (appeared) landTimes[pair.Key] = pair.Value.PlayDrop(nodeDropStagger * landTimes.Count);
            }
            foreach (SkillLineView lineView in lineViews)
            {
                bool fromLit = lit.Contains(lineView.FromId);
                bool show = fromLit || lit.Contains(lineView.ToId);
                bool appeared = show && !lineView.gameObject.activeSelf;
                lineView.gameObject.SetActive(show);
                if (!appeared) continue;
                landTimes.TryGetValue(fromLit ? lineView.ToId : lineView.FromId, out float delay);
                lineView.PlayGrow(fromLit, lineGrowDuration, delay);
            }
        }

        /// <summary>포인터 아래 지점을 고정한 채 배율을 바꾼다.</summary>
        /// <param name="direction">휠 방향 (+1 확대, -1 축소)</param>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        public void Zoom(float direction, Vector2 screenPosition)
        {
            float newZoom = Mathf.Clamp(zoom * (1f + zoomStep * direction), GetMinZoom(), maxZoom);
            if (Mathf.Approximately(newZoom, zoom))
            {
                return;
            }
            Camera eventCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, screenPosition, eventCamera, out Vector2 pointer);
            Vector2 position = pointer - (pointer - content.anchoredPosition) * (newZoom / zoom);
            zoom = newZoom;
            content.localScale = Vector3.one * zoom;
            content.anchoredPosition = ClampPosition(position);
        }

        /// <summary>화면 픽셀 이동량만큼 트리를 이동한다.</summary>
        /// <param name="screenDelta">포인터 이동량 (화면 픽셀)</param>
        public void Pan(Vector2 screenDelta)
        {
            content.anchoredPosition = ClampPosition(content.anchoredPosition + screenDelta / canvas.scaleFactor);
        }

        /// <summary>여백 포함 트리 전체가 화면에 들어오는 배율을 구한다 (1보다 크게 잡지 않음).</summary>
        /// <returns>최소 배율</returns>
        private float GetMinZoom()
        {
            Vector2 view = ((RectTransform)transform).rect.size;
            return Mathf.Min(1f, view.x / treeSize.x, view.y / treeSize.y);   // 크기 0인 축은 Infinity라 무시된다
        }

        /// <summary>트리가 화면보다 크면 여백 끝까지만, 작으면 가운데에 오도록 위치를 제한한다.</summary>
        /// <param name="position">제한할 content 위치</param>
        /// <returns>제한된 위치</returns>
        private Vector2 ClampPosition(Vector2 position)
        {
            Vector2 view = ((RectTransform)transform).rect.size;
            Vector2 limit = Vector2.Max(Vector2.zero, (treeSize * zoom - view) * 0.5f);
            return new Vector2(Mathf.Clamp(position.x, -limit.x, limit.x), Mathf.Clamp(position.y, -limit.y, limit.y));
        }

        /// <summary>에셋의 연결과 노드마다 프리팹을 생성해 배치하고, 트리 크기와 화면 위치를 초기화한다.</summary>
        /// <param name="asset">그릴 트리 에셋</param>
        private void CreateViews(SkillTreeAsset asset)
        {
            Vector2 center = GetCenter(asset);
            treeSize = GetSize(asset) * positionScale * (1f + 2f * marginRatio);
            zoom = Mathf.Clamp(1f, GetMinZoom(), maxZoom);
            content.localScale = Vector3.one * zoom;
            content.anchoredPosition = Vector2.zero;
            SkillLineView linePrefab = Managers.Resource.Get<GameObject>(Defines.Resource.UI.SKILL_LINE).GetComponent<SkillLineView>();
            foreach (SkillConnection connection in asset.connections)
            {
                SkillTreeNode a = asset.GetNode(connection.a);
                SkillTreeNode b = asset.GetNode(connection.b);
                if (a == null || b == null)
                {
                    continue;
                }
                SkillLineView lineView = Instantiate(linePrefab, lineRoot);
                lineView.Init(a.id, b.id, ToUIPosition(a.position, center), ToUIPosition(b.position, center));
                lineViews.Add(lineView);
                AddNeighbor(a.id, b.id);
                AddNeighbor(b.id, a.id);
            }
            foreach (SkillTreeNode node in asset.nodes)
            {
                SkillNodeView nodeView = Instantiate(GetNodePrefab(node.type), nodeRoot);
                Vector2 uiPosition = ToUIPosition(node.position, center);
                ((RectTransform)nodeView.transform).anchoredPosition = uiPosition;
                nodeView.Init(node.id, node.data != null ? node.data.icon : null, HandleNodeClicked, HandleNodeHoverEntered, HandleNodeHoverExited);
                nodeViews.Add(node.id, nodeView);
                if (node.type == SkillNodeType.Start) startId = node.id;
            }
            revealDirty = true;
        }

        /// <summary>from 노드의 이웃 목록에 to를 넣는다.</summary>
        /// <param name="from">기준 노드 id</param>
        /// <param name="to">이어진 노드 id</param>
        private void AddNeighbor(int from, int to)
        {
            if (!neighbors.TryGetValue(from, out List<int> list)) neighbors[from] = list = new List<int>();
            list.Add(to);
        }

        /// <summary>이전에 생성한 노드·라인 뷰를 모두 파괴한다.</summary>
        private void Clear()
        {
            foreach (SkillNodeView nodeView in nodeViews.Values)
            {
                Destroy(nodeView.gameObject);
            }
            foreach (SkillLineView lineView in lineViews)
            {
                Destroy(lineView.gameObject);
            }
            nodeViews.Clear();
            lineViews.Clear();
            allocatedIds.Clear();
            neighbors.Clear();
            startId = -1;
        }

        /// <summary>노드 좌표 범위의 중심을 구한다.</summary>
        /// <param name="asset">트리 에셋</param>
        /// <returns>좌표 범위 중심, 노드가 없으면 0</returns>
        private Vector2 GetCenter(SkillTreeAsset asset)
        {
            GetBounds(asset, out Vector2 min, out Vector2 max);
            return (min + max) * 0.5f;
        }

        /// <summary>노드 좌표 범위의 크기를 구한다 (에셋 좌표 단위).</summary>
        /// <param name="asset">트리 에셋</param>
        /// <returns>좌표 범위 폭·높이, 노드가 없으면 0</returns>
        private Vector2 GetSize(SkillTreeAsset asset)
        {
            GetBounds(asset, out Vector2 min, out Vector2 max);
            return max - min;
        }

        /// <summary>노드 좌표의 최소·최대값을 구한다.</summary>
        /// <param name="asset">트리 에셋</param>
        /// <param name="min">최소 좌표, 노드가 없으면 0</param>
        /// <param name="max">최대 좌표, 노드가 없으면 0</param>
        private void GetBounds(SkillTreeAsset asset, out Vector2 min, out Vector2 max)
        {
            min = Vector2.zero;
            max = Vector2.zero;
            if (asset.nodes.Count == 0)
            {
                return;
            }
            min = asset.nodes[0].position;
            max = min;
            foreach (SkillTreeNode node in asset.nodes)
            {
                min = Vector2.Min(min, node.position);
                max = Vector2.Max(max, node.position);
            }
        }

        /// <summary>에디터 좌표(y 아래가 +)를 중심 기준 UI 좌표(y 위가 +)로 바꾼다.</summary>
        /// <param name="position">에셋의 노드 좌표</param>
        /// <param name="center">노드 좌표 범위 중심</param>
        /// <returns>UI anchoredPosition</returns>
        private Vector2 ToUIPosition(Vector2 position, Vector2 center)
        {
            return new Vector2(position.x - center.x, center.y - position.y) * positionScale;
        }

        /// <summary>노드 종류에 맞는 프리팹을 리소스 테이블에서 꺼낸다.</summary>
        /// <param name="type">노드 종류</param>
        /// <returns>노드 뷰 프리팹</returns>
        private SkillNodeView GetNodePrefab(SkillNodeType type)
        {
            string address = type switch
            {
                SkillNodeType.Start => Defines.Resource.UI.SKILL_NODE_START,
                SkillNodeType.Notable => Defines.Resource.UI.SKILL_NODE_NOTABLE,
                SkillNodeType.Keystone => Defines.Resource.UI.SKILL_NODE_KEYSTONE,
                _ => Defines.Resource.UI.SKILL_NODE_MINOR,      // Mastery 프리팹이 없어 Minor로 그린다
            };
            return Managers.Resource.Get<GameObject>(address).GetComponent<SkillNodeView>();
        }

        /// <summary>노드 클릭을 OnNodeClicked 이벤트로 내보낸다.</summary>
        /// <param name="nodeId">클릭된 노드 id</param>
        private void HandleNodeClicked(int nodeId)
        {
            OnNodeClicked?.Invoke(nodeId);
        }

        /// <summary>노드에 마우스가 올라오면 OnNodeHovered 이벤트로 내보낸다.</summary>
        /// <param name="nodeId">마우스를 올린 노드 id</param>
        private void HandleNodeHoverEntered(int nodeId)
        {
            OnNodeHovered?.Invoke(nodeId);
        }

        /// <summary>노드에서 마우스가 나가면 OnNodeHoverEnded 이벤트로 내보낸다.</summary>
        /// <param name="nodeId">마우스가 나간 노드 id</param>
        private void HandleNodeHoverExited(int nodeId)
        {
            OnNodeHoverEnded?.Invoke();
        }

        /// <summary>환불 버튼 클릭을 OnRefundClicked 이벤트로 내보낸다.</summary>
        private void HandleRefundClicked()
        {
            OnRefundClicked?.Invoke();
        }
    }
}
