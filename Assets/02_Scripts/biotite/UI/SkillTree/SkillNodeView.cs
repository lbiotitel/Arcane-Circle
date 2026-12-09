using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SkillTree.UI
{
    // 스킬 노드 하나의 표시와 클릭·마우스 올림 전달만 담당한다
    public class SkillNodeView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Button button;
        [SerializeField] private Image image;
        [SerializeField] private Color lockedColor = Color.gray;
        [SerializeField] private Color availableColor = Color.white;
        [SerializeField] private Color allocatedColor = Color.yellow;

        private Action<int> onHoverEntered;
        private Action<int> onHoverExited;
        private bool hovered;

        private Color stateColor = Color.white;   // 할당 상태 색
        private float visibility = 1f;             // 거리 기반 밝기 (0~1)

        public int NodeId { get; private set; }

        /// <summary>노드 id를 정하고 클릭·마우스 올림 시 그 id를 넘길 콜백을 연결한다.</summary>
        /// <param name="nodeId">표시할 노드 id</param>
        /// <param name="onClick">노드 id를 받는 클릭 콜백</param>
        /// <param name="onHoverEnter">마우스가 올라왔을 때 콜백</param>
        /// <param name="onHoverExit">마우스가 나갔을 때 콜백</param>
        public void Init(int nodeId, Action<int> onClick, Action<int> onHoverEnter, Action<int> onHoverExit)
        {
            NodeId = nodeId;
            button.onClick.AddListener(() => onClick(NodeId));
            onHoverEntered = onHoverEnter;
            onHoverExited = onHoverExit;
        }

        /// <summary>할당 상태에 맞는 색으로 바꾼다.</summary>
        /// <param name="allocated">할당됐는지</param>
        /// <param name="canAllocate">지금 할당 가능한지</param>
        public void Refresh(bool allocated, bool canAllocate)
        {
            stateColor = allocated ? allocatedColor : canAllocate ? availableColor : lockedColor;
            ApplyColor();
        }

        /// <summary>거리 기반 밝기를 정한다.</summary>
        /// <param name="alpha">밝기 (0 안 보임 ~ 1 완전히 보임)</param>
        public void SetVisibility(float alpha)
        {
            visibility = alpha;
            ApplyColor();
        }

        /// <summary>상태 색에 밝기를 곱해 이미지에 넣는다.</summary>
        private void ApplyColor()
        {
            Color color = stateColor;
            color.a *= visibility;
            image.color = color;
        }

        /// <summary>마우스가 노드 위에 올라왔음을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            onHoverEntered?.Invoke(NodeId);
        }

        /// <summary>마우스가 노드에서 나갔음을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerExit(PointerEventData eventData)
        {
            ExitHover();
        }

        /// <summary>올라와 있던 중에 꺼지면(트리 닫힘) 나간 것으로 알린다.</summary>
        private void OnDisable()
        {
            ExitHover();
        }

        /// <summary>올라와 있었으면 나감을 한 번만 알린다.</summary>
        private void ExitHover()
        {
            if (!hovered) return;
            hovered = false;
            onHoverExited?.Invoke(NodeId);
        }
    }
}
