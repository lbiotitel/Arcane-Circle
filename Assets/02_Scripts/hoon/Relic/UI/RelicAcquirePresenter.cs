using System;
using System.Collections.Generic;
using UISystem;

namespace Relics.UI
{
    // 유물을 얻으면 획득 팝업을 열고, 여러 개면 확인할 때마다 다음 유물을 보여 준다
    public class RelicAcquirePresenter : IDisposable
    {
        private readonly RelicCollection relics;
        private readonly IUIContainer popup;
        private readonly Queue<RelicData> pending = new Queue<RelicData>();
        private RelicAcquirePopup view;   // 열려 있는 팝업, 없으면 null

        /// <summary>유물 획득을 구독한다.</summary>
        /// <param name="relics">가진 유물 컬렉션</param>
        /// <param name="popup">팝업 컨테이너</param>
        public RelicAcquirePresenter(RelicCollection relics, IUIContainer popup)
        {
            this.relics = relics;
            this.popup = popup;
            relics.OnAcquired += HandleAcquired;
        }

        /// <summary>구독을 해제하고 열린 팝업을 닫는다.</summary>
        public void Dispose()
        {
            relics.OnAcquired -= HandleAcquired;
            if (view != null)
            {
                view.OnConfirm -= HandleConfirm;
                popup.Close(view);
                view = null;
            }
        }

        /// <summary>얻은 유물을 대기열에 넣고 팝업이 없으면 바로 연다.</summary>
        /// <param name="relic">얻은 유물</param>
        private void HandleAcquired(RelicData relic)
        {
            pending.Enqueue(relic);
            if (view == null)
            {
                view = popup.Open<RelicAcquirePopup>();
                view.OnConfirm += HandleConfirm;
                view.Show(pending.Dequeue());
            }
        }

        /// <summary>다음 유물이 있으면 보여 주고, 없으면 팝업을 닫는다.</summary>
        private void HandleConfirm()
        {
            if (pending.Count > 0)
            {
                view.Show(pending.Dequeue());
                return;
            }
            view.OnConfirm -= HandleConfirm;
            popup.Close(view);
            view = null;
        }
    }
}
