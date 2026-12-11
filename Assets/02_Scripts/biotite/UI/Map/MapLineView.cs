using UnityEngine;
using UnityEngine.UI;

namespace Maps.UI
{
    // 두 노드를 잇는 선 하나의 배치와 표시만 담당한다
    public class MapLineView : MonoBehaviour
    {
        [SerializeField] private Image image;
        [SerializeField] private Sprite activeSprite;
        [SerializeField] private Sprite inactiveSprite;

        /// <summary>두 점 사이에 위치·길이·회전을 맞춘다. 두께는 프리팹 높이를 쓴다.</summary>
        /// <param name="from">시작 노드 UI 좌표</param>
        /// <param name="to">끝 노드 UI 좌표</param>
        public void Init(Vector2 from, Vector2 to)
        {
            RectTransform rectTransform = (RectTransform)transform;
            Vector2 delta = to - from;
            rectTransform.anchoredPosition = (from + to) * 0.5f;
            rectTransform.sizeDelta = new Vector2(delta.magnitude, rectTransform.sizeDelta.y);
            rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        /// <summary>지나온 경로면 활성 선으로 바꾼다.</summary>
        /// <param name="active">양 끝 노드를 모두 지나왔는지</param>
        public void Refresh(bool active)
        {
            image.sprite = active ? activeSprite : inactiveSprite;
        }
    }
}
