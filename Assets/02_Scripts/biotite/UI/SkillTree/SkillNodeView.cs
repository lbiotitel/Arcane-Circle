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
        [SerializeField] private Image icon;   // 노드 데이터 아이콘, 없으면 숨긴다
        [SerializeField] private Color lockedColor = Color.gray;
        [SerializeField] private Color availableColor = Color.white;
        [SerializeField] private Color allocatedColor = Color.yellow;

        private Action<int> onHoverEntered;
        private Action<int> onHoverExited;
        private bool hovered;

        public int NodeId { get; private set; }

        /// <summary>노드 id와 아이콘을 정하고 클릭·마우스 올림 시 그 id를 넘길 콜백을 연결한다.</summary>
        /// <param name="nodeId">표시할 노드 id</param>
        /// <param name="iconSprite">노드 데이터 아이콘, null이면 아이콘을 숨긴다</param>
        /// <param name="onClick">노드 id를 받는 클릭 콜백</param>
        /// <param name="onHoverEnter">마우스가 올라왔을 때 콜백</param>
        /// <param name="onHoverExit">마우스가 나갔을 때 콜백</param>
        public void Init(int nodeId, Sprite iconSprite, Action<int> onClick, Action<int> onHoverEnter, Action<int> onHoverExit)
        {
            NodeId = nodeId;
            icon.sprite = iconSprite;
            icon.enabled = iconSprite != null;
            button.onClick.AddListener(() => onClick(NodeId));
            onHoverEntered = onHoverEnter;
            onHoverExited = onHoverExit;
        }

        /// <summary>할당 상태에 맞는 색으로 바꾼다.</summary>
        /// <param name="allocated">할당됐는지</param>
        /// <param name="canAllocate">지금 할당 가능한지</param>
        public void Refresh(bool allocated, bool canAllocate)
        {
            image.color = allocated ? allocatedColor : canAllocate ? availableColor : lockedColor;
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
