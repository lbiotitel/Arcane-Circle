using UnityEngine;

namespace UISystem
{
    // 컨테이너가 열고 닫는 UI의 기반 클래스, 스스로 닫을 때도 연 컨테이너를 거친다
    public abstract class UIBase : MonoBehaviour
    {
        private IUIContainer owner;   // 이 UI를 연 컨테이너

        public bool IsOpen => gameObject.activeSelf;
        public virtual bool LocksPlayer => true;   // 열려 있는 동안 플레이어를 잠글지

        /// <summary>연 컨테이너를 기억하고 UI를 켠 뒤 열림 훅을 호출한다 (컨테이너 전용).</summary>
        /// <param name="owner">이 UI를 연 컨테이너</param>
        internal void Open(IUIContainer owner)
        {
            this.owner = owner;
            gameObject.SetActive(true);
            OnOpen();
        }

        /// <summary>닫힘 훅을 호출하고 UI를 끈다 (컨테이너 전용).</summary>
        internal void Close()
        {
            OnClose();
            gameObject.SetActive(false);
        }

        /// <summary>연 컨테이너에 자신을 닫아 달라고 요청한다.</summary>
        protected void CloseSelf()
        {
            owner?.Close(this);
        }

        /// <summary>맨 위 팝업일 때 뒤로(ESC 등)를 누르면 호출된다, 기본은 닫기.</summary>
        protected internal virtual void OnBack()
        {
            CloseSelf();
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
