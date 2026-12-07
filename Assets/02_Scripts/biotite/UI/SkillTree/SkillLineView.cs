using UnityEngine;
using UnityEngine.UI;

namespace SkillTree.UI
{
    // 두 노드를 잇는 라인 하나의 표시만 담당한다
    public class SkillLineView : MonoBehaviour
    {
        [SerializeField] private int fromId;
        [SerializeField] private int toId;
        [SerializeField] private Image image;
        [SerializeField] private Color inactiveColor = Color.gray;
        [SerializeField] private Color activeColor = Color.yellow;

        public int FromId => fromId;
        public int ToId => toId;

        /// <summary>활성 여부에 맞는 색으로 바꾼다.</summary>
        /// <param name="active">양쪽 노드가 모두 할당됐는지</param>
        public void Refresh(bool active)
        {
            image.color = active ? activeColor : inactiveColor;
        }
    }
}
