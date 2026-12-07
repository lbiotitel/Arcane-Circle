using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace UISystem
{
    // 닫힌 UI를 타입별로 보관하고, 없으면 리소스 테이블의 "UI/타입명" 프리팹으로 생성한다
    public class UIPool
    {
        private const string ADDRESS_PREFIX = "UI/";

        private readonly Transform root;
        private readonly Dictionary<Type, UIBase> closed = new Dictionary<Type, UIBase>();

        /// <summary>생성한 UI를 붙일 부모를 받아 만든다.</summary>
        /// <param name="root">UI 부모</param>
        public UIPool(Transform root)
        {
            this.root = root;
        }

        /// <summary>닫힌 풀에 있으면 꺼내고, 없으면 프리팹을 생성해 초기화한다.</summary>
        /// <param name="onInit">새로 생성했을 때만 호출되는 초기화</param>
        /// <returns>꺼내거나 생성한 UI</returns>
        public T Get<T>(Action<T> onInit) where T : UIBase
        {
            if (closed.Remove(typeof(T), out UIBase pooled))
            {
                return (T)pooled;
            }
            GameObject prefab = Managers.Resource.Get<GameObject>(ADDRESS_PREFIX + typeof(T).Name);
            T ui = Object.Instantiate(prefab, root, false).GetComponent<T>();
            onInit?.Invoke(ui);
            return ui;
        }

        /// <summary>닫힌 UI를 풀에 넣는다.</summary>
        /// <param name="ui">닫힌 UI</param>
        public void Return(UIBase ui)
        {
            closed[ui.GetType()] = ui;
        }

        /// <summary>풀에 있는 UI를 모두 파괴하고 비운다.</summary>
        public void Clear()
        {
            foreach (UIBase ui in closed.Values)
            {
                if (ui != null)
                {
                    Object.Destroy(ui.gameObject);
                }
            }
            closed.Clear();
        }
    }
}
