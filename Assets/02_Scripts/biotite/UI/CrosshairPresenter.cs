using System;
using GameEvents;

// UI 열림·모두 닫힘 이벤트와 CrosshairGUI를 잇는다: UI가 열리면 숨기고 모두 닫히면 보인다
public class CrosshairPresenter : IDisposable
{
    private readonly EventManager events;
    private readonly CrosshairGUI view;

    /// <summary>UI 이벤트를 구독하고 점을 보이게 한다.</summary>
    /// <param name="events">UI 열림·닫힘 이벤트를 받을 이벤트 매니저</param>
    /// <param name="view">점을 그리는 뷰</param>
    public CrosshairPresenter(EventManager events, CrosshairGUI view)
    {
        this.events = events;
        this.view = view;
        view.SetVisible(true);
        events.Subscribe<UIOpenedEvent>(HandleUIOpened);
        events.Subscribe<UIAllClosedEvent>(HandleUIAllClosed);
    }

    /// <summary>UI 이벤트 구독을 해제한다.</summary>
    public void Dispose()
    {
        events.Unsubscribe<UIOpenedEvent>(HandleUIOpened);
        events.Unsubscribe<UIAllClosedEvent>(HandleUIAllClosed);
    }

    /// <summary>UI가 열리면 점을 숨긴다.</summary>
    /// <param name="evt">UI 열림 이벤트</param>
    private void HandleUIOpened(UIOpenedEvent evt)
    {
        view.SetVisible(false);
    }

    /// <summary>UI가 모두 닫히면 점을 보인다.</summary>
    /// <param name="evt">UI 모두 닫힘 이벤트</param>
    private void HandleUIAllClosed(UIAllClosedEvent evt)
    {
        view.SetVisible(true);
    }
}
