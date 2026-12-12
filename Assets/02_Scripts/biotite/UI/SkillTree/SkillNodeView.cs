using System;
using DG.Tweening;
using TMPro;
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

        [SerializeField] private TMP_Text rankLabel;   // "2/5", 최대 랭크가 1이면 숨긴다

        [SerializeField] private float dropHeight = 200f;                              // 떨어지기 시작하는 높이 (제자리 위)
        [SerializeField] private float dropDuration = 0.3f;
        [SerializeField] private Vector2 stretchScale = new Vector2(0.85f, 1.15f);     // 떨어지는 동안 모양
        [SerializeField] private Vector2 squashScale = new Vector2(1.3f, 0.7f);        // 착지 순간 모양
        [SerializeField] private float squashDuration = 0.08f;
        [SerializeField] private float settleDuration = 0.45f;                         // 출렁이다 원래 크기로 돌아오는 시간
        private Vector3 baseScale;
        private Vector2 baseAnchoredPosition;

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
            baseAnchoredPosition = ((RectTransform)transform).anchoredPosition;
            icon.sprite = iconSprite;
            icon.enabled = iconSprite != null;
            button.onClick.AddListener(() => onClick(NodeId));
            onHoverEntered = onHoverEnter;
            onHoverExited = onHoverExit;
        }

        /// <summary>할당 상태에 맞는 색과 랭크 글자로 바꾼다.</summary>
        /// <param name="allocated">1랭크 이상 찍었는지</param>
        /// <param name="canAllocate">지금 랭크를 올릴 수 있는지</param>
        /// <param name="rank">현재 랭크</param>
        /// <param name="maxRank">최대 랭크</param>
        public void Refresh(bool allocated, bool canAllocate, int rank, int maxRank)
        {
            image.color = allocated ? allocatedColor : canAllocate ? availableColor : lockedColor;
            rankLabel.gameObject.SetActive(maxRank > 1);
            rankLabel.text = $"{rank}/{maxRank}";
        }

        /// <summary>기다렸다가 위에서 떨어져 착지하며 찌그러졌다 출렁이며 원래 모양으로 돌아온다.</summary>
        /// <param name="delay">떨어지기 시작할 때까지 기다릴 시간 (초, 그동안 안 보임)</param>
        /// <returns>지금부터 착지까지 걸리는 시간 (초)</returns>
        public float PlayDrop(float delay)
        {
            RectTransform rectTransform = (RectTransform)transform;
            rectTransform.DOKill(true);
            rectTransform.localScale = Vector3.zero;
            rectTransform.anchoredPosition = baseAnchoredPosition + Vector2.up * dropHeight;
            DOTween.Sequence()
                .AppendInterval(delay)
                .AppendCallback(() => rectTransform.localScale = Vector3.Scale(baseScale, new Vector3(stretchScale.x, stretchScale.y, 1f)))
                .Append(DOTween.To(() => rectTransform.anchoredPosition, value => rectTransform.anchoredPosition = value, baseAnchoredPosition, dropDuration).SetEase(Ease.InQuad))
                .Append(rectTransform.DOScale(Vector3.Scale(baseScale, new Vector3(squashScale.x, squashScale.y, 1f)), squashDuration).SetEase(Ease.OutQuad))
                .Append(rectTransform.DOScale(baseScale, settleDuration).SetEase(Ease.OutElastic))
                .SetTarget(rectTransform).SetUpdate(true).SetLink(gameObject);
            return delay + dropDuration;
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
