using System;

namespace UISystem
{
    // UI를 열고 닫는 컨테이너
    public interface IUIContainer
    {
        /// <summary>T 타입 UI를 닫힌 풀에서 꺼내거나 새로 생성·초기화해 연다.</summary>
        /// <param name="onInit">새로 생성했을 때만 호출되는 초기화</param>
        /// <returns>열린 UI</returns>
        public T Open<T>(Action<T> onInit = null) where T : UIBase;

        /// <summary>UI를 닫고 닫힌 풀에 넣는다.</summary>
        /// <param name="ui">닫을 UI</param>
        public void Close(UIBase ui);
    }
}
