using System;
using GameEvents;

// UI 열림·닫힘, 전투 모드 이벤트와 CrosshairUI를 잇는다: UI가 열려 있거나 전투 중이면 중앙 점을 숨기고, 전투 중 UI가 닫혀 있으면 마우스 커서를 크로스헤어로 바꾼다
public class CrosshairPresenter : IDisposable
{
    private readonly EventManager events;
    private readonly CrosshairUI view;

    private bool uiOpen;   // UI가 하나라도 열려 있는지
    private bool battle;   // 전투 중인지 (크로스헤어 커서로 적을 클릭하므로 중앙 점이 필요 없음)

    /// <summary>UI·전투 이벤트를 구독하고 점을 보이게 한다.</summary>
    /// <param name="events">UI 열림·닫힘, 전투 모드 이벤트를 받을 이벤트 매니저</param>
    /// <param name="view">점을 그리는 뷰</param>
    public CrosshairPresenter(EventManager events, CrosshairUI view)
    {
        this.events = events;
        this.view = view;
        view.SetVisible(true);
        events.Subscribe<UIOpenedEvent>(HandleUIOpened);
        events.Subscribe<UIAllClosedEvent>(HandleUIAllClosed);
        events.Subscribe<BattleModeChangedEvent>(HandleBattleModeChanged);
    }

    /// <summary>이벤트 구독을 해제한다.</summary>
    public void Dispose()
    {
        events.Unsubscribe<UIOpenedEvent>(HandleUIOpened);
        events.Unsubscribe<UIAllClosedEvent>(HandleUIAllClosed);
        events.Unsubscribe<BattleModeChangedEvent>(HandleBattleModeChanged);
    }

    /// <summary>UI가 열리면 점을 숨긴다.</summary>
    /// <param name="evt">UI 열림 이벤트</param>
    private void HandleUIOpened(UIOpenedEvent evt)
    {
        uiOpen = true;
        Refresh();
    }

    /// <summary>UI가 모두 닫히면 전투 중이 아닐 때 점을 보인다.</summary>
    /// <param name="evt">UI 모두 닫힘 이벤트</param>
    private void HandleUIAllClosed(UIAllClosedEvent evt)
    {
        uiOpen = false;
        Refresh();
    }

    /// <summary>전투가 시작되면 점을 숨기고 끝나면 다시 보인다.</summary>
    /// <param name="evt">전투 모드 변경 이벤트</param>
    private void HandleBattleModeChanged(BattleModeChangedEvent evt)
    {
        battle = evt.IsBattle;
        Refresh();
    }

    /// <summary>UI가 닫혀 있고 전투 중이 아닐 때만 점을 보이고, 전투 중이고 UI가 닫혀 있으면 커서를 크로스헤어로 바꾼다.</summary>
    private void Refresh()
    {
        view.SetVisible(!uiOpen && !battle);
        view.SetCursorCrosshair(battle && !uiOpen);
    }
}
