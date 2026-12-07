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

        public int FromId { get; private set; }
        public int ToId { get; private set; }

        /// <summary>잇는 노드 id를 정하고 두 점 사이에 위치·길이·회전을 맞춘다. 두께는 프리팹 높이를 쓴다.</summary>
        /// <param name="fromId">시작 노드 id</param>
        /// <param name="toId">끝 노드 id</param>
        /// <param name="from">시작 노드 UI 좌표</param>
        /// <param name="to">끝 노드 UI 좌표</param>
        public void Init(int fromId, int toId, Vector2 from, Vector2 to)
        {
            FromId = fromId;
            ToId = toId;
            RectTransform rectTransform = (RectTransform)transform;
            Vector2 delta = to - from;
            rectTransform.anchoredPosition = (from + to) * 0.5f;
            rectTransform.sizeDelta = new Vector2(delta.magnitude, rectTransform.sizeDelta.y);
            rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        /// <summary>활성 여부에 맞는 색으로 바꾼다.</summary>
        /// <param name="active">양쪽 노드가 모두 할당됐는지</param>
        public void Refresh(bool active)
        {
            image.color = active ? activeColor : inactiveColor;
        }
    }
}
