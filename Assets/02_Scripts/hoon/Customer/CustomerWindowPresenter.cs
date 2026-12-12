using System;

namespace Customer
{
    // CustomerWindow와 CustomerWindowView를 잇는다: 요청·수락 가능 여부·손님 수 변경 → 표시, 칸 선택 → 수락·거절
    public class CustomerWindowPresenter : IDisposable
    {
        private readonly CustomerWindow window;
        private readonly CustomerWindowView view;

        /// <summary>창구 이벤트와 뷰 선택 이벤트를 구독한다.</summary>
        /// <param name="window">손님 창구</param>
        /// <param name="view">창구 월드 UI</param>
        public CustomerWindowPresenter(CustomerWindow window, CustomerWindowView view)
        {
            this.window = window;
            this.view = view;
            window.OnRequestShown += HandleRequestShown;
            window.OnAcceptableChanged += view.SetAcceptable;
            window.OnRequestClosed += view.HideRequest;
            window.OnQueueChanged += view.ShowQueue;
            view.OnAcceptSelected += window.Accept;
            view.OnDeclineSelected += window.Decline;
        }

        /// <summary>구독을 해제한다.</summary>
        public void Dispose()
        {
            if (window != null)
            {
                window.OnRequestShown -= HandleRequestShown;
                window.OnAcceptableChanged -= view.SetAcceptable;
                window.OnRequestClosed -= view.HideRequest;
                window.OnQueueChanged -= view.ShowQueue;
            }
            if (view != null)
            {
                view.OnAcceptSelected -= window.Accept;
                view.OnDeclineSelected -= window.Decline;
            }
        }

        /// <summary>요청 문구와 선택 칸을 보여 준다.</summary>
        /// <param name="request">손님 요청</param>
        /// <param name="canAccept">수락할 수 있는지</param>
        private void HandleRequestShown(CustomerRequest request, bool canAccept)
        {
            view.ShowRequest(request.Text, request.AcceptLabel, request.DeclineLabel, canAccept, request.BlockedReason);
        }
    }
}
