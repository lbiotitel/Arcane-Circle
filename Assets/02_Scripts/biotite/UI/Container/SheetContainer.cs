using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UISystem
{
    // 시트는 한 번에 하나만 열고, 다른 시트를 열면 현재 시트를 닫는다
    public class SheetContainer : IUIContainer
    {
        private readonly UIPool pool;
        private UIBase current;

        /// <summary>시트를 붙일 부모를 받아 만든다.</summary>
        /// <param name="root">시트 부모</param>
        public SheetContainer(Transform root)
        {
            pool = new UIPool(root);
        }

        /// <summary>현재 시트를 닫고 T 타입 시트를 연다. 이미 열려 있으면 그대로 반환한다.</summary>
        /// <param name="onInit">새로 생성했을 때만 호출되는 초기화</param>
        /// <returns>열린 시트</returns>
        public T Open<T>(Action<T> onInit = null) where T : UIBase
        {
            if (current is T same)
            {
                return same;
            }
            if (current != null)
            {
                Close(current);
            }
            T ui = pool.Get(onInit);
            ui.Open();
            current = ui;
            return ui;
        }

        /// <summary>현재 시트면 닫고 풀에 넣는다.</summary>
        /// <param name="ui">닫을 시트</param>
        public void Close(UIBase ui)
        {
            if (ui != current)
            {
                return;
            }
            ui.Close();
            pool.Return(ui);
            current = null;
        }

        /// <summary>열린 시트와 풀의 시트를 모두 파괴한다.</summary>
        public void Clear()
        {
            if (current != null)
            {
                Object.Destroy(current.gameObject);
            }
            current = null;
            pool.Clear();
        }
    }
}
