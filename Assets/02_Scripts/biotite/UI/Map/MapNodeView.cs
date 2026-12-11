using System;
using UnityEngine;
using UnityEngine.UI;

namespace Maps.UI
{
    // 지도 노드 하나의 바탕·아이콘 표시와 클릭 전달만 담당한다
    public class MapNodeView : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image background;
        [SerializeField] private Image icon;

        [SerializeField] private Sprite visitedSprite;
        [SerializeField] private Sprite movableSprite;
        [SerializeField] private Sprite reachableSprite;
        [SerializeField] private Sprite lockedSprite;
        [SerializeField] private Color lockedIconColor = new Color(1f, 1f, 1f, 0.35f);

        /// <summary>종류 아이콘을 정하고 클릭 콜백을 연결한다.</summary>
        /// <param name="iconSprite">노드 종류 아이콘, null이면 숨긴다</param>
        /// <param name="onClick">클릭 콜백</param>
        public void Init(Sprite iconSprite, Action onClick)
        {
            icon.sprite = iconSprite;
            icon.enabled = iconSprite != null;
            button.onClick.AddListener(() => onClick());
        }

        /// <summary>상태에 맞는 바탕으로 바꾸고 갈 수 있을 때만 클릭을 받는다.</summary>
        /// <param name="state">표시 상태</param>
        public void Refresh(EMapNodeState state)
        {
            background.sprite = state switch
            {
                EMapNodeState.Visited => visitedSprite,
                EMapNodeState.Movable => movableSprite,
                EMapNodeState.Reachable => reachableSprite,
                _ => lockedSprite,
            };
            icon.color = state == EMapNodeState.Locked ? lockedIconColor : Color.white;
            button.interactable = state == EMapNodeState.Movable;
        }
    }
}
