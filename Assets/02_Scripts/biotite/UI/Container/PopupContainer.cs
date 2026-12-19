using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UISystem
{
    // 팝업은 여러 개 쌓이고 마지막에 연 것이 맨 위에 온다
    public class PopupContainer : IUIContainer
    {
        private readonly UIPool pool;
        private readonly List<UIBase> opened = new List<UIBase>();
        private readonly Action onChanged;

        public bool IsOpen => opened.Exists(ui => ui.LocksPlayer);   // 플레이어를 잠그는 팝업이 열려 있는지 (툴팁 제외)

        /// <summary>팝업을 붙일 부모와 열림 상태 변경 알림을 받아 만든다.</summary>
        /// <param name="root">팝업 부모</param>
        /// <param name="onChanged">공개 Open·Close가 끝난 뒤 호출할 알림</param>
        public PopupContainer(Transform root, Action onChanged)
        {
            pool = new UIPool(root);
            this.onChanged = onChanged;
        }

        /// <summary>T 타입 팝업을 맨 위에 연다. 이미 열려 있으면 맨 위로 올리고 반환한다.</summary>
        /// <param name="onInit">새로 생성했을 때만 호출되는 초기화</param>
        /// <returns>열린 팝업</returns>
        public T Open<T>(Action<T> onInit = null) where T : UIBase
        {
            T ui = opened.Find(popup => popup is T) as T;
            if (ui != null)
            {
                opened.Remove(ui);
            }
            else
            {
                ui = pool.Get(onInit);
                ui.Open(this);
            }
            ui.transform.SetAsLastSibling();
            opened.Add(ui);
            onChanged?.Invoke();
            return ui;
        }

        /// <summary>열린 팝업이면 닫고 풀에 넣는다.</summary>
        /// <param name="ui">닫을 팝업</param>
        public void Close(UIBase ui)
        {
            if (!opened.Remove(ui))
            {
                return;
            }
            ui.Close();
            pool.Return(ui);
            onChanged?.Invoke();
        }

        /// <summary>플레이어를 잠그는 맨 위 팝업에 뒤로를 전한다 (툴팁은 건너뛴다).</summary>
        /// <returns>받은 팝업이 있었는지</returns>
        public bool Back()
        {
            UIBase top = opened.FindLast(ui => ui.LocksPlayer);
            if (top == null)
            {
                return false;
            }
            top.OnBack();
            return true;
        }

        /// <summary>열린 팝업과 풀의 팝업을 모두 파괴한다.</summary>
        public void Clear()
        {
            foreach (UIBase ui in opened)
            {
                if (ui != null)
                {
                    Object.Destroy(ui.gameObject);
                }
            }
            opened.Clear();
            pool.Clear();
        }
    }
}
