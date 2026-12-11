using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace Maps
{
    // 방 끝에 다음 방 표지판을 줄지어 세우고, 마우스를 올린 표지판을 강조하며 클릭하면 그 노드를 이벤트로 내보낸다
    public class RouteSignBoard : MonoBehaviour
    {
        private const float CLICK_DISTANCE = 30f;   // 표지판을 찾는 최대 거리 (m)
        private const float POP_DURATION = 0.35f;
        private const float POP_STAGGER = 0.1f;     // 표지판마다 튀어나오는 시간 차 (초)

        // 노드 종류별 아이콘
        [Serializable]
        private class NodeTypeIcon
        {
            [SerializeField] private EMapNodeType type;
            [SerializeField] private Sprite sprite;

            public EMapNodeType Type => type;
            public Sprite Sprite => sprite;
        }

        [SerializeField] private List<NodeTypeIcon> icons = new List<NodeTypeIcon>();
        [SerializeField] private Material woodMaterial;
        [SerializeField] private Material outlineMaterial;
        [SerializeField, Min(0.5f)] private float spacing = 2f;   // 표지판 사이 좌우 간격 (m)

        private readonly List<RouteSign> signs = new List<RouteSign>();
        private RouteSign hovered;
        private Player player;   // 포인터·카메라·입력을 읽을 플레이어, Init으로 받는다

        public event Action<MapNode> OnSelected;

        /// <summary>포인터를 읽을 플레이어를 받는다.</summary>
        /// <param name="target">플레이어</param>
        public void Init(Player target)
        {
            player = target;
        }

        /// <summary>입력 구독을 해제한다.</summary>
        private void OnDestroy()
        {
            if (player != null) player.Input.OnUse -= HandleUse;
        }

        /// <summary>표지판이 있으면 포인터 아래 표지판을 찾아 강조한다.</summary>
        private void Update()
        {
            if (signs.Count == 0) return;
            RouteSign next = player.IsLocked ? null : FindPointed();
            if (next == hovered) return;
            if (hovered != null) hovered.SetHighlighted(false);
            hovered = next;
            if (hovered != null) hovered.SetHighlighted(true);
        }

        /// <summary>이전 표지판을 치우고 노드마다 표지판을 왼쪽부터 세워 튀어나오게 한 뒤 클릭을 받는다.</summary>
        /// <param name="nodes">고를 수 있는 노드 (열 순서)</param>
        /// <param name="center">표지판 줄 가운데 바닥 위치</param>
        /// <param name="facing">플레이어가 바라보는 방향</param>
        public void Show(IReadOnlyList<MapNode> nodes, Vector3 center, Quaternion facing)
        {
            Hide();
            Vector3 right = facing * Vector3.right;
            for (int i = 0; i < nodes.Count; i++)
            {
                RouteSign sign = new GameObject("RouteSign").AddComponent<RouteSign>();
                sign.transform.SetParent(transform, false);
                sign.transform.SetPositionAndRotation(center + right * ((i - (nodes.Count - 1) * 0.5f) * spacing), facing);   // 판자 앞면(-z)이 플레이어 쪽
                sign.Init(nodes[i], GetIcon(nodes[i].Type), woodMaterial, outlineMaterial);
                sign.transform.localScale = Vector3.zero;
                sign.transform.DOScale(1f, POP_DURATION).SetDelay(i * POP_STAGGER).SetEase(Ease.OutBack).SetLink(sign.gameObject);
                signs.Add(sign);
            }
            player.Input.OnUse += HandleUse;
        }

        /// <summary>표지판을 모두 치우고 클릭을 그만 받는다.</summary>
        public void Hide()
        {
            if (player != null) player.Input.OnUse -= HandleUse;
            foreach (RouteSign sign in signs) Destroy(sign.gameObject);
            signs.Clear();
            hovered = null;
        }

        /// <summary>강조된 표지판을 클릭했으면 그 노드를 알린다.</summary>
        private void HandleUse()
        {
            if (hovered != null && !player.IsLocked) OnSelected?.Invoke(hovered.Node);
        }

        /// <summary>포인터 아래 가장 가까운 표지판을 찾는다.</summary>
        /// <returns>표지판, 없으면 null</returns>
        private RouteSign FindPointed()
        {
            Ray ray = player.PlayerCamera.Camera.ScreenPointToRay(player.Input.PointerPosition);
            return Physics.Raycast(ray, out RaycastHit hit, CLICK_DISTANCE, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.collider.GetComponentInParent<RouteSign>() : null;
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
    }
}
