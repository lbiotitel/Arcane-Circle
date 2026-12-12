using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace SkillTree.UI
{
    // 두 노드를 잇는 라인 하나의 배치와 표시만 담당한다
    public class SkillLineView : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private Color inactiveColor = Color.gray;
        [SerializeField] private Color activeColor = Color.yellow;

        private Vector2 fromPosition;
        private Vector2 toPosition;

        public int FromId { get; private set; }
        public int ToId { get; private set; }

        /// <summary>잇는 노드 id와 양 끝 좌표를 정하고 두 점 사이에 위치·길이·회전을 맞춘다. 두께는 프리팹 높이를 쓴다.</summary>
        /// <param name="fromId">시작 노드 id</param>
        /// <param name="toId">끝 노드 id</param>
        /// <param name="from">시작 노드 UI 좌표</param>
        /// <param name="to">끝 노드 UI 좌표</param>
        public void Init(int fromId, int toId, Vector2 from, Vector2 to)
        {
            FromId = fromId;
            ToId = toId;
            fromPosition = from;
            toPosition = to;
            Vector2 delta = to - from;
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            SetGrowth(1f, true);
        }

        /// <summary>한쪽 끝에서 다른 끝으로 길이 0부터 뻗어 나가게 한다.</summary>
        /// <param name="fromStart">시작 노드 쪽에서 뻗는지 (false면 끝 노드 쪽에서)</param>
        /// <param name="duration">다 뻗기까지 걸리는 시간 (초)</param>
        /// <param name="delay">뻗기 시작할 때까지 기다릴 시간 (초, 그동안 길이 0)</param>
        public void PlayGrow(bool fromStart, float duration, float delay)
        {
            transform.DOKill(true);
            SetGrowth(0f, fromStart);
            DOTween.To(t => SetGrowth(t, fromStart), 0f, 1f, duration).SetDelay(delay).SetEase(Ease.OutQuad).SetTarget(transform).SetUpdate(true).SetLink(gameObject);
        }

        /// <summary>뻗은 비율만큼 위치와 길이를 맞춘다.</summary>
        /// <param name="ratio">뻗은 비율 (0~1)</param>
        /// <param name="fromStart">시작 노드 쪽에서 뻗는지</param>
        private void SetGrowth(float ratio, bool fromStart)
        {
            Vector2 origin = fromStart ? fromPosition : toPosition;
            Vector2 tip = Vector2.Lerp(origin, fromStart ? toPosition : fromPosition, ratio);
            RectTransform rectTransform = (RectTransform)transform;
            rectTransform.anchoredPosition = (origin + tip) * 0.5f;
            rectTransform.sizeDelta = new Vector2((tip - origin).magnitude, rectTransform.sizeDelta.y);
        }

        /// <summary>뻗는 중에 꺼지면 다 뻗은 상태로 끝낸다.</summary>
        private void OnDisable()
        {
            transform.DOKill(true);
        }

        /// <summary>활성 여부에 맞는 색으로 바꾼다.</summary>
        /// <param name="active">양쪽 노드가 모두 할당됐는지</param>
        public void Refresh(bool active)
        {
            image.color = active ? activeColor : inactiveColor;
        }
    }
}
