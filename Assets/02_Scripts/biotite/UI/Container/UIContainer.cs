using UnityEngine;

namespace UISystem
{
    // Managers가 합성하는 UI 루트, 시트·팝업 컨테이너를 가진다
    public class UIContainer
    {
        private const string SHEET_ROOT_NAME = "SheetRoot";
        private const string POPUP_ROOT_NAME = "PopupRoot";

        private SheetContainer sheet;
        private PopupContainer popup;

        public IUIContainer Sheet => sheet;
        public IUIContainer Popup => popup;

        /// <summary>이름으로 시트·팝업 부모를 찾아 각 컨테이너를 만든다.</summary>
        public void Init()
        {
            sheet = new SheetContainer(FindRoot(SHEET_ROOT_NAME));
            popup = new PopupContainer(FindRoot(POPUP_ROOT_NAME));
        }

        /// <summary>열린 UI와 닫힌 풀의 UI를 모두 파괴한다.</summary>
        public void Clear()
        {
            sheet.Clear();
            popup.Clear();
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
