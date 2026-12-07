using UnityEngine;

namespace UISystem
{
    // 컨테이너가 열고 닫는 UI의 기반 클래스
    public abstract class UIBase : MonoBehaviour
    {
        public bool IsOpen => gameObject.activeSelf;

        /// <summary>UI를 켜고 열림 훅을 호출한다.</summary>
        public void Open()
        {
            gameObject.SetActive(true);
            OnOpen();
        }

        /// <summary>닫힘 훅을 호출하고 UI를 끈다.</summary>
        public void Close()
        {
            OnClose();
            gameObject.SetActive(false);
        }

        /// <summary>열린 직후 호출되는 훅.</summary>
        protected virtual void OnOpen()
        {
        }

        /// <summary>닫히기 직전 호출되는 훅.</summary>
        protected virtual void OnClose()
        {
        }
    }
}
