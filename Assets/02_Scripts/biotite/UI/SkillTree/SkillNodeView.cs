using System;
using DG.Tweening;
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

        [SerializeField] private float appearDuration = 0.35f;
        [SerializeField] private float appearAngle = 45f;   // 나타날 때 돌아오기 시작하는 각도
        private Vector3 baseScale;
        private Quaternion baseRotation;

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
            baseScale = transform.localScale;
            baseRotation = transform.localRotation;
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

        /// <summary>크기 0에서 튀어나오며 돌아 자리를 잡는다.</summary>
        /// <param name="delay">시작까지 기다릴 시간 (초)</param>
        public void PlayAppear(float delay)
        {
            transform.DOKill(true);
            transform.localScale = Vector3.zero;
            transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, appearAngle);
            transform.DOScale(baseScale, appearDuration).SetDelay(delay).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
            transform.DOLocalRotateQuaternion(baseRotation, appearDuration).SetDelay(delay).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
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

        /// <summary>꺼지면 나타나는 연출을 끝 상태로 마치고, 올라와 있었으면 나간 것으로 알린다.</summary>
        private void OnDisable()
        {
            transform.DOKill(true);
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
