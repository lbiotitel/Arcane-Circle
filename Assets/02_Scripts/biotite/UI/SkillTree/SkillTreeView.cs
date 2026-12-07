using System.Collections.Generic;
using UnityEngine;

namespace SkillTree.UI
{
    // 런타임의 트리 에셋으로 노드·라인을 생성해 그리고, 노드 클릭은 런타임에 위임한다
    public class SkillTreeView : MonoBehaviour
    {
        [SerializeField] private RectTransform lineRoot;
        [SerializeField] private RectTransform nodeRoot;
        [SerializeField] private float positionScale = 1f;
        [SerializeField] private RectTransform content;       // Lines·Nodes의 부모, 확대·이동 대상
        [SerializeField] private float marginRatio = 0.2f;    // 트리 크기 대비 한쪽 여백
        [SerializeField] private float maxZoom = 2.5f;
        [SerializeField] private float zoomStep = 0.1f;       // 휠 한 칸당 배율 변화

        private readonly List<SkillNodeView> nodeViews = new List<SkillNodeView>();
        private readonly List<SkillLineView> lineViews = new List<SkillLineView>();
        private SkillTreeRuntime runtime;
        private Canvas canvas;
        private Vector2 treeSize;   // 여백을 포함한 트리 크기 (UI 단위)
        private float zoom = 1f;

        /// <summary>화면 좌표 변환에 쓸 루트 캔버스를 찾는다.</summary>
        private void Awake()
        {
            canvas = GetComponentInParent<Canvas>().rootCanvas;
        }

        /// <summary>런타임 이벤트 구독을 해제한다.</summary>
        private void OnDestroy()
        {
            if (runtime != null)
            {
                runtime.OnNodeChanged -= OnNodeChanged;
            }
        }

        /// <summary>바깥에서 만든 런타임을 연결하고 트리를 새로 생성해 그린다.</summary>
        /// <param name="runtime">표시할 스킬 트리 런타임</param>
        public void Init(SkillTreeRuntime runtime)
        {
            if (this.runtime != null)
            {
                this.runtime.OnNodeChanged -= OnNodeChanged;
            }
            this.runtime = runtime;
            Clear();
            Build(runtime.Asset);
            runtime.OnNodeChanged += OnNodeChanged;
            Refresh();
        }

        /// <summary>모든 노드·라인 뷰를 런타임 상태로 갱신한다.</summary>
        public void Refresh()
        {
            foreach (SkillNodeView nodeView in nodeViews)
            {
                nodeView.Refresh(runtime.IsAllocated(nodeView.NodeId), runtime.CanAllocate(nodeView.NodeId));
            }
            foreach (SkillLineView lineView in lineViews)
            {
                lineView.Refresh(runtime.IsAllocated(lineView.FromId) && runtime.IsAllocated(lineView.ToId));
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
        private void Build(SkillTreeAsset asset)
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
            }
            foreach (SkillTreeNode node in asset.nodes)
            {
                SkillNodeView nodeView = Instantiate(GetNodePrefab(node.type), nodeRoot);
                ((RectTransform)nodeView.transform).anchoredPosition = ToUIPosition(node.position, center);
                nodeView.Init(node.id, OnNodeClicked);
                nodeViews.Add(nodeView);
            }
        }

        /// <summary>이전에 생성한 노드·라인 뷰를 모두 파괴한다.</summary>
        private void Clear()
        {
            foreach (SkillNodeView nodeView in nodeViews)
            {
                Destroy(nodeView.gameObject);
            }
            foreach (SkillLineView lineView in lineViews)
            {
                Destroy(lineView.gameObject);
            }
            nodeViews.Clear();
            lineViews.Clear();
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

        /// <summary>클릭된 노드 할당을 런타임에 맡긴다. Init 전 클릭은 무시한다.</summary>
        /// <param name="nodeId">클릭된 노드 id</param>
        private void OnNodeClicked(int nodeId)
        {
            runtime?.Allocate(nodeId);
        }

        /// <summary>노드가 바뀌면 이웃·포인트 상태도 바뀌므로 전체를 다시 그린다.</summary>
        /// <param name="nodeId">바뀐 노드 id</param>
        private void OnNodeChanged(int nodeId)
        {
            Refresh();
        }
    }
}
