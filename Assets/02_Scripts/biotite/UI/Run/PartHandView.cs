using System;
using System.Collections.Generic;
using UnityEngine;

namespace UISystem
{
    // 창고 블록 줄, 블록을 폭에 맞춰 한 줄로 늘어놓고 마우스를 올리면 툴팁을 띄우며, 끄는 블록은 포인터를 따라가게 한다
    public class PartHandView : MonoBehaviour
    {
        private const float BADGE_SPACE = 40f;   // 블록 아래 등급 줄과 개수 글자가 들어갈 높이

        [SerializeField] private PartBlockView blockPrefab;
        [SerializeField, Min(0f)] private float spacing = 26f;        // 블록 사이 빈 간격 (UI 단위)
        [SerializeField, Min(100f)] private float maxWidth = 960f;   // 블록이 많으면 이 폭 안으로 줄인다
        [SerializeField, Min(1f)] private float followSpeed = 16f;    // 제자리로 따라가는 빠르기
        [SerializeField] private PartInfoTooltip tooltip;

        private readonly List<PartBlockView> blocks = new List<PartBlockView>();
        private int shownCount;
        private PartBlockView hovered;
        private PartBlockView dragged;
        private Vector2 pointer;

        public event Action<PartBlockView> OnBlockBeginDragged;
        public event Action<Vector2> OnBlockDragged;                  // 포인터 화면 좌표
        public event Action<PartBlockView, Vector2> OnBlockEndDragged;

        /// <summary>패의 index번째 블록을 켜서 돌려준다 (모자라면 만든다).</summary>
        /// <param name="index">블록 번호</param>
        /// <returns>켠 블록</returns>
        public PartBlockView Get(int index)
        {
            while (blocks.Count <= index) blocks.Add(CreateBlock());
            blocks[index].gameObject.SetActive(true);
            return blocks[index];
        }

        /// <summary>count번째부터 남은 블록을 끈다.</summary>
        /// <param name="count">켜 둘 블록 수</param>
        public void HideFrom(int count)
        {
            shownCount = count;
            for (int i = count; i < blocks.Count; i++) blocks[i].gameObject.SetActive(false);
            hovered = null;
            tooltip.Hide();
        }

        /// <summary>끄는 블록을 보일지 정한다 (격자 위에서는 부품 모양 유령이 대신 보인다).</summary>
        /// <param name="visible">보일지</param>
        public void SetDraggedVisible(bool visible)
        {
            if (dragged != null) dragged.transform.localScale = visible ? Vector3.one : Vector3.zero;
        }

        /// <summary>끄는 블록을 회전한 모양으로 바꾼다.</summary>
        /// <param name="rotation">회전 단계</param>
        public void SetDraggedRotation(int rotation)
        {
            if (dragged != null) dragged.SetRotation(rotation);
        }

        /// <summary>창이 닫히면 올림과 툴팁을 버린다.</summary>
        private void OnDisable()
        {
            hovered = null;
            tooltip.Hide();
        }

        /// <summary>블록을 가운데 정렬한 한 줄 자리로 부드럽게 옮기고 끄는 블록은 포인터에 붙인다.</summary>
        private void Update()
        {
            float step = 1f - Mathf.Exp(-followSpeed * Time.unscaledDeltaTime);
            float total = Mathf.Max(0, shownCount - 1) * spacing;
            for (int i = 0; i < shownCount; i++) total += blocks[i].Rect.sizeDelta.x;
            float scale = total > maxWidth ? maxWidth / total : 1f;
            float left = -total * scale * 0.5f;
            for (int i = 0; i < shownCount; i++)
            {
                PartBlockView block = blocks[i];
                Vector2 size = block.Rect.sizeDelta * scale;
                Vector3 position = new Vector3(left + size.x * 0.5f, BADGE_SPACE + size.y * 0.5f, 0f);
                left += size.x + spacing * scale;
                if (block == dragged)
                {
                    block.transform.position = pointer;
                    continue;
                }
                block.transform.localPosition = Vector3.Lerp(block.transform.localPosition, position, step);
                block.transform.localScale = Vector3.Lerp(block.transform.localScale, Vector3.one * scale, step);
            }
        }

        /// <summary>블록을 만들고 이벤트를 붙인다.</summary>
        /// <returns>만든 블록</returns>
        private PartBlockView CreateBlock()
        {
            PartBlockView block = Instantiate(blockPrefab, transform);
            block.transform.localPosition = Vector3.zero;
            block.OnBeginDragged += HandleBeginDrag;
            block.OnDragged += HandleDrag;
            block.OnEndDragged += HandleEndDrag;
            block.OnHoverEntered += HandleHoverEntered;
            block.OnHoverExited += HandleHoverExited;
            return block;
        }

        /// <summary>끄는 블록으로 정하고 맨 위로 올린 뒤 알린다.</summary>
        /// <param name="block">끌기 시작한 블록</param>
        private void HandleBeginDrag(PartBlockView block)
        {
            dragged = block;
            hovered = null;
            tooltip.Hide();
            block.SetRaycast(false);
            block.transform.SetAsLastSibling();
            OnBlockBeginDragged?.Invoke(block);
        }

        /// <summary>포인터를 기억하고 알린다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        private void HandleDrag(Vector2 screenPosition)
        {
            if (dragged == null) return;
            pointer = screenPosition;
            OnBlockDragged?.Invoke(screenPosition);
        }

        /// <summary>블록을 패로 돌려놓고 놓은 위치를 알린다.</summary>
        /// <param name="block">끌던 블록</param>
        /// <param name="screenPosition">놓은 화면 좌표</param>
        private void HandleEndDrag(PartBlockView block, Vector2 screenPosition)
        {
            if (dragged != block) return;
            dragged = null;
            block.SetRaycast(true);
            block.transform.localScale = Vector3.one;
            block.SetRotation(0);
            OnBlockEndDragged?.Invoke(block, screenPosition);
        }

        /// <summary>끄는 중이 아니면 블록 위에 툴팁을 띄운다.</summary>
        /// <param name="block">마우스를 올린 블록</param>
        private void HandleHoverEntered(PartBlockView block)
        {
            if (dragged != null) return;
            hovered = block;
            tooltip.Show(block, true);
        }

        /// <summary>올린 블록에서 나가면 툴팁을 닫는다.</summary>
        /// <param name="block">마우스가 나간 블록</param>
        private void HandleHoverExited(PartBlockView block)
        {
            if (hovered != block) return;
            hovered = null;
            tooltip.Hide();
        }
    }
}
