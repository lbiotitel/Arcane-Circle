using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Skills.UI
{
    // 스킬 목록·슬롯의 칸 하나, 받은 값을 그리고 드래그·우클릭·마우스 올림 입력을 이벤트로 내보낸다
    public class SkillCellView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler, IPointerClickHandler,
        IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image background;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Sprite filledSprite;   // 스킬이 있을 때 배경
        [SerializeField] private Sprite emptySprite;    // 빈 칸 배경
        [SerializeField] private GameObject lockIcon;   // 잠긴 슬롯에 켜는 자물쇠, 목록 칸은 비워 둔다

        public bool IsSlot { get; private set; }
        public bool IsLocked { get; private set; }
        public int Index { get; private set; }
        public SkillCellData? Data { get; private set; }

        public event Action<SkillCellView> OnBeginDragged;
        public event Action<Vector2> OnDragged;              // 포인터 화면 좌표
        public event Action<SkillCellView> OnEndDragged;
        public event Action<SkillCellView> OnDropped;        // 이 칸 위에 드래그한 것이 놓임
        public event Action<SkillCellView> OnRightClicked;

        public event Action<SkillCellView> OnHoverEntered;   // 마우스가 칸 위에 올라옴
        public event Action<SkillCellView> OnHoverExited;    // 마우스가 칸에서 나감

        /// <summary>칸의 종류와 번호를 정한다.</summary>
        /// <param name="isSlot">슬롯 칸인지 (아니면 목록 칸)</param>
        /// <param name="index">목록 또는 슬롯 안의 번호</param>
        public void Bind(bool isSlot, int index)
        {
            IsSlot = isSlot;
            Index = index;
        }

        /// <summary>값을 그린다. null이면 빈 칸으로 그린다.</summary>
        /// <param name="data">그릴 값</param>
        public void Show(SkillCellData? data)
        {
            Data = data;
            background.sprite = data.HasValue ? filledSprite : emptySprite;
            icon.sprite = data.HasValue ? data.Value.Icon : null;
            icon.enabled = icon.sprite != null;
            nameText.text = data.HasValue ? data.Value.Name : string.Empty;
            nameText.color = data.HasValue ? data.Value.GradeColor : Color.clear;
        }

        /// <summary>칸을 잠그거나 연다. 잠긴 칸은 자물쇠만 보인다.</summary>
        /// <param name="locked">잠글지</param>
        public void SetLocked(bool locked)
        {
            IsLocked = locked;
            if (lockIcon != null) lockIcon.SetActive(locked);
        }

        /// <summary>드래그 시작을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnBeginDrag(PointerEventData eventData)
        {
            OnBeginDragged?.Invoke(this);
        }

        /// <summary>드래그 중 포인터 위치를 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnDrag(PointerEventData eventData)
        {
            OnDragged?.Invoke(eventData.position);
        }

        /// <summary>드래그 끝을 알린다 (OnDrop 다음에 호출된다).</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnEndDrag(PointerEventData eventData)
        {
            OnEndDragged?.Invoke(this);
        }

        /// <summary>이 칸 위에 드래그한 것이 놓였음을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnDrop(PointerEventData eventData)
        {
            OnDropped?.Invoke(this);
        }

        /// <summary>우클릭이면 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Right)
            {
                OnRightClicked?.Invoke(this);
            }
        }

        /// <summary>마우스가 칸 위에 올라왔음을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerEnter(PointerEventData eventData)
        {
            OnHoverEntered?.Invoke(this);
        }

        /// <summary>마우스가 칸에서 나갔음을 알린다.</summary>
        /// <param name="eventData">포인터 정보</param>
        public void OnPointerExit(PointerEventData eventData)
        {
            OnHoverExited?.Invoke(this);
        }
    }
}
