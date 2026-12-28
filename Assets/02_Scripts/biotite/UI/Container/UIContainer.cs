using System;
using GameEvents;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace UISystem
{
    // Managers가 합성하는 UI 루트, 시트·팝업 컨테이너를 가진다
    public class UIContainer
    {
        private const string SHEET_ROOT_NAME = "SheetRoot";
        private const string POPUP_ROOT_NAME = "PopupRoot";

        private SheetContainer sheet;
        private PopupContainer popup;
        private EventManager events;
        private bool wasOpen;   // 직전에 열린 UI가 하나라도 있었는지

        public IUIContainer Sheet => sheet;
        public IUIContainer Popup => popup;
        public bool IsOpen => sheet.IsOpen || popup.IsOpen;   // 조작을 막는 UI가 열려 있는지

        public Func<bool> BackHandler { get; set; }   // 열린 팝업이 없을 때 뒤로를 먼저 받을 곳, 받았으면 true (든 기물 놓기)

        /// <summary>이름으로 시트·팝업 부모를 찾아 각 컨테이너를 만든다.</summary>
        /// <param name="events">UI 열림·모두 닫힘 이벤트를 보낼 이벤트 매니저</param>
        public void Init(EventManager events)
        {
            this.events = events;
            sheet = new SheetContainer(FindRoot(SHEET_ROOT_NAME), Refresh);
            popup = new PopupContainer(FindRoot(POPUP_ROOT_NAME), Refresh);
        }

        /// <summary>뒤로를 맨 위 팝업, 먼저 받을 곳 순서로 전하고, 받은 곳이 없으면 뒤로 눌림 이벤트를 보낸다 (글자 입력 중이면 무시).</summary>
        public void Back()
        {
            if (IsTyping())
            {
                return;
            }
            if (!popup.Back() && !(BackHandler?.Invoke() ?? false))
            {
                events?.Publish(new BackPressedEvent());
            }
        }

        /// <summary>입력칸에 글자를 넣는 중인지 본다.</summary>
        /// <returns>입력 중인지</returns>
        public static bool IsTyping()
        {
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            return selected != null && selected.TryGetComponent(out TMP_InputField input) && input.isFocused;
        }

        /// <summary>열린 UI와 닫힌 풀의 UI를 모두 파괴한다.</summary>
        public void Clear()
        {
            sheet.Clear();
            popup.Clear();
            Refresh();
        }

        /// <summary>열린 UI 수가 0↔1로 바뀌었으면 열림 또는 모두 닫힘 이벤트를 보낸다.</summary>
        private void Refresh()
        {
            bool isOpen = IsOpen;
            if (isOpen == wasOpen)
            {
                return;
            }
            wasOpen = isOpen;
            if (isOpen)
            {
                events?.Publish(new UIOpenedEvent());
            }
            else
            {
                events?.Publish(new UIAllClosedEvent());
            }
        }

        /// <summary>이름으로 활성 오브젝트를 찾아 Transform을 반환한다.</summary>
        /// <param name="name">찾을 오브젝트 이름</param>
        /// <returns>찾은 Transform, 없으면 null</returns>
        private static Transform FindRoot(string name)
        {
            GameObject root = GameObject.Find(name);
            return root != null ? root.transform : null;
        }
    }
}
