using System;
using UnityEngine;
using UnityEngine.UI;

namespace SkillTree.UI
{
    // 스킬 노드 하나의 표시와 클릭 전달만 담당한다
    public class SkillNodeView : MonoBehaviour
    {
        [SerializeField] private int nodeId;
        [SerializeField] private Button button;
        [SerializeField] private Image image;
        [SerializeField] private Color lockedColor = Color.gray;
        [SerializeField] private Color availableColor = Color.white;
        [SerializeField] private Color allocatedColor = Color.yellow;

        public int NodeId => nodeId;

        /// <summary>클릭 시 노드 id를 넘길 콜백을 연결한다.</summary>
        /// <param name="onClick">노드 id를 받는 클릭 콜백</param>
        public void Init(Action<int> onClick)
        {
            button.onClick.AddListener(() => onClick(nodeId));
        }

        /// <summary>할당 상태에 맞는 색으로 바꾼다.</summary>
        /// <param name="allocated">할당됐는지</param>
        /// <param name="canAllocate">지금 할당 가능한지</param>
        public void Refresh(bool allocated, bool canAllocate)
        {
            image.color = allocated ? allocatedColor : canAllocate ? availableColor : lockedColor;
        }
    }
}
