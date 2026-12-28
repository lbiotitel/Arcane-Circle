using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UISystem
{
    // 버튼이 있는 창에 붙이면 패드를 쓰는 동안 그 창의 버튼 하나를 늘 골라 둔다 (창이 겹치면 맨 위 창만)
    public class PadFocus : MonoBehaviour
    {
        private static readonly List<PadFocus> opened = new List<PadFocus>();   // 켜진 창, 나중에 켜진 창이 뒤

        [SerializeField] private Selectable first;   // 처음 고를 버튼
        private GameObject last;                     // 마지막으로 골랐던 버튼

        private bool isInPopup;   // 팝업 안에 있는지, 아니면 팝업이 떠 있는 동안 쉰다

        /// <summary>팝업 안에 있는지 본다.</summary>
        private void Awake()
        {
            isInPopup = GetComponentInParent<UIBase>(true) != null;
        }

        /// <summary>맨 위 창이 되어 첫 버튼부터 고르게 한다.</summary>
        private void OnEnable()
        {
            opened.Add(this);
            last = first.gameObject;
        }

        /// <summary>창 목록에서 빠진다.</summary>
        private void OnDisable()
        {
            opened.Remove(this);
        }

        /// <summary>고른 버튼이 이 창을 벗어났거나 사라졌으면 마지막 버튼을 다시 고른다.</summary>
        private void Update()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null || !Managers.Input.IsPad || opened[opened.Count - 1] != this) return;
            GameObject current = eventSystem.currentSelectedGameObject;
            bool isMine = current != null && current.transform.IsChildOf(transform);
            if (!isInPopup && Managers.UI.IsOpen)
            {
                if (isMine) eventSystem.SetSelectedGameObject(null);   // 팝업 뒤의 버튼이 눌리지 않게
                return;
            }
            if (isMine && current.activeInHierarchy) last = current;
            else eventSystem.SetSelectedGameObject(last != null && last.activeInHierarchy ? last : first.gameObject);
        }
    }
}
