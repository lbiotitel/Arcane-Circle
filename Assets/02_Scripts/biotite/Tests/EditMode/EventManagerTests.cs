using GameEvents;
using NUnit.Framework;

// EventManager 구독·해제·발행 규칙 검증
public class EventManagerTests
{
    private struct TestEvent
    {
        public int Value;
    }

    private struct OtherEvent
    {
    }

    // 발행하면 구독한 핸들러가 모두 이벤트 값을 받는다
    [Test]
    public void Publish_InvokesAllSubscribers()
    {
        EventManager events = new EventManager();
        int first = 0;
        int second = 0;
        events.Subscribe<TestEvent>(evt => first = evt.Value);
        events.Subscribe<TestEvent>(evt => second = evt.Value);

        events.Publish(new TestEvent { Value = 7 });

        Assert.AreEqual(7, first);
        Assert.AreEqual(7, second);
    }

    // 해제한 핸들러는 더 이상 호출되지 않는다
    [Test]
    public void Unsubscribe_StopsReceiving()
    {
        EventManager events = new EventManager();
        int count = 0;
        System.Action<TestEvent> handler = _ => count++;
        events.Subscribe(handler);

        events.Unsubscribe(handler);
        events.Publish(new TestEvent());

        Assert.AreEqual(0, count);
    }

    // 다른 타입 이벤트는 받지 않고, 구독자가 없어도 발행은 예외 없이 끝난다
    [Test]
    public void Publish_OtherTypeOrNoSubscriber_DoesNothing()
    {
        EventManager events = new EventManager();
        int count = 0;
        events.Subscribe<TestEvent>(_ => count++);

        Assert.DoesNotThrow(() => events.Publish(new OtherEvent()));
        Assert.AreEqual(0, count);
    }
}
