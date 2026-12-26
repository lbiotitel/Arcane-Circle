using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WagonSystem;

namespace UISystem
{
    // 창고 블록 줄, 블록을 폭에 맞춰 한 줄로 늘어놓고 마우스를 올리면 툴팁을 띄우며, 끄는 블록은 숨기고(3D 모형이 대신 보인다) 기물을 넣을 창고 자리를 보인다
    public class PartHandView : MonoBehaviour
    {
        private const float BADGE_SPACE = 40f;   // 블록 아래 등급 줄과 개수 글자가 들어갈 높이

        [SerializeField] private PartBlockView blockPrefab;
        [SerializeField, Min(0f)] private float spacing = 26f;        // 블록 사이 빈 간격 (UI 단위)
        [SerializeField, Min(100f)] private float maxWidth = 960f;   // 블록이 많으면 이 폭 안으로 줄인다
        [SerializeField, Min(1f)] private float followSpeed = 16f;    // 제자리로 따라가는 빠르기
        [SerializeField] private PartInfoTooltip tooltip;

        [SerializeField] private Image dropZone;      // 끄는 기물을 놓으면 창고로 가는 자리
        [SerializeField] private TMP_Text dropText;   // 자리 위에 뜨는 안내 글
        [SerializeField] private Color dropIdleColor = new Color(1f, 1f, 1f, 0.35f);
        [SerializeField] private Color dropHoverColor = new Color(0.55f, 1f, 0.6f, 0.9f);

        private readonly List<PartBlockView> blocks = new List<PartBlockView>();
        private int shownCount;
        public IReadOnlyList<PartBlockView> Blocks => blocks;   // 꺼진 블록 포함
        private PartBlockView hovered;
        private PartBlockView dragged;

        public event Action<PartBlockView> OnBlockBeginDragged;
        public event Action<Vector2> OnBlockDragged;                  // 포인터 화면 좌표
        public event Action<PartBlockView, Vector2> OnBlockEndDragged;
        public event Action<WagonPartData> OnBlockHovered;            // 마우스를 올린 블록의 기물, 벗어나면 null

        #region 블록 보여 주기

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

        #endregion

        #region 내려놓는 자리

        /// <summary>끄는 동안 창고 자리를 보이고, 포인터가 위에 있으면 밝히며 안내 글을 띄운다.</summary>
        /// <param name="visible">보일지</param>
        /// <param name="hovered">포인터가 위에 있는지</param>
        public void ShowDropZone(bool visible, bool hovered)
        {
            dropZone.gameObject.SetActive(visible);
            dropZone.color = hovered ? dropHoverColor : dropIdleColor;
            dropText.gameObject.SetActive(hovered);
        }

        /// <summary>화면 좌표가 창고 자리 위인지 확인한다.</summary>
        /// <param name="screenPosition">화면 좌표</param>
        /// <returns>창고 자리 위인지</returns>
        public bool IsOverDropZone(Vector2 screenPosition)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(dropZone.rectTransform, screenPosition);
        }

        #endregion

        #region 패드로 고르기

        public Vector2 DropPosition => dropZone.rectTransform.TransformPoint(dropZone.rectTransform.rect.center);   // 창고 자리 가운데 화면 좌표

        /// <summary>고른 블록에 테두리와 툴팁을 띄우고 나머지는 끈다.</summary>
        /// <param name="target">고른 블록, 없으면 null</param>
        public void Focus(PartBlockView target)
        {
            foreach (PartBlockView block in blocks) block.ShowFocus(block == target);
            if (hovered != null) HandleHoverExited(hovered);
            if (target != null) HandleHoverEntered(target);
        }

        /// <summary>든 블록을 숨기고 먼저 든 블록은 되돌린다.</summary>
        /// <param name="target">든 블록, 없으면 null</param>
        public void SetHeld(PartBlockView target)
        {
            if (dragged != null) dragged.transform.localScale = Vector3.one;
            dragged = target;
            if (dragged != null) dragged.transform.localScale = Vector3.zero;
        }

        #endregion

        #region 매 프레임과 정리

        /// <summary>블록을 가운데 정렬한 한 줄 자리로 부드럽게 옮긴다 (끄는 블록은 둔다).</summary>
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
                if (block == dragged) continue;
                block.transform.localPosition = Vector3.Lerp(block.transform.localPosition, position, step);
                block.transform.localScale = Vector3.Lerp(block.transform.localScale, Vector3.one * scale, step);
            }
        }

        /// <summary>창이 닫히면 올림과 툴팁을 버린다.</summary>
        private void OnDisable()
        {
            hovered = null;
            tooltip.Hide();
        }

        #endregion

        #region 마우스 입력

        /// <summary>끄는 블록으로 정하고 숨긴 뒤 알린다.</summary>
        /// <param name="block">끌기 시작한 블록</param>
        private void HandleBeginDrag(PartBlockView block)
        {
            dragged = block;
            hovered = null;
            tooltip.Hide();
            block.SetRaycast(false);
            block.transform.localScale = Vector3.zero;
            OnBlockBeginDragged?.Invoke(block);
        }

        /// <summary>포인터를 알린다.</summary>
        /// <param name="screenPosition">포인터 화면 좌표</param>
        private void HandleDrag(Vector2 screenPosition)
        {
            if (dragged != null) OnBlockDragged?.Invoke(screenPosition);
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
            OnBlockEndDragged?.Invoke(block, screenPosition);
        }

        /// <summary>끄는 중이 아니면 블록 위에 툴팁을 띄운다.</summary>
        /// <param name="block">마우스를 올린 블록</param>
        private void HandleHoverEntered(PartBlockView block)
        {
            if (dragged != null) return;
            hovered = block;
            tooltip.Show(block, true);
            OnBlockHovered?.Invoke(block.Data);
        }

        /// <summary>올린 블록에서 나가면 툴팁을 닫는다.</summary>
        /// <param name="block">마우스가 나간 블록</param>
        private void HandleHoverExited(PartBlockView block)
        {
            if (hovered != block) return;
            hovered = null;
            tooltip.Hide();
            OnBlockHovered?.Invoke(null);
        }

        #endregion
    }
}
