using GameEvents;
using TMPro;
using UnityEngine;

// 파괴의 방에 있는 동안 현재 단계와 Q/E로 옮길 수 있는지를 한 줄로 보여 준다
public class StageUI : MonoBehaviour
{
    private const string DIM = "<alpha=#44>";
    private const string BRIGHT = "<alpha=#FF>";

    [SerializeField] private TMP_Text label;   // 켜고 끄는 글자 (이 오브젝트는 이벤트를 받으려고 항상 켜 둔다)

    private EventManager events;   // 해제할 때 Managers 없이도 쓰려고 보관

    /// <summary>파괴의 방 출입 이벤트를 구독하고 글자를 숨긴다.</summary>
    private void Awake()
    {
        events = Managers.Event;
        events.Subscribe<DestructionRoomChangedEvent>(HandleRoomChanged);
        label.gameObject.SetActive(false);
    }

    /// <summary>이벤트 구독을 해제한다.</summary>
    private void OnDestroy()
    {
        events?.Unsubscribe<DestructionRoomChangedEvent>(HandleRoomChanged);
        events = null;
    }

    /// <summary>단계 번호·이름을 쓰고, 옮길 수 없는 쪽 키는 흐리게 쓴다.</summary>
    /// <param name="stage">현재 단계 순번 (0부터)</param>
    /// <param name="displayName">단계 적 이름</param>
    /// <param name="canPrev">이전 단계로 옮길 수 있는지</param>
    /// <param name="canNext">다음 단계로 옮길 수 있는지</param>
    public void SetStage(int stage, string displayName, bool canPrev, bool canNext)
    {
        label.text = $"{(canPrev ? BRIGHT : DIM)}[Q]   {BRIGHT}{stage + 1}단계 · {displayName}   {(canNext ? BRIGHT : DIM)}[E]";
    }

    /// <summary>파괴의 방에 들어오면 보이고 나가면 숨긴다.</summary>
    /// <param name="e">파괴의 방 출입 이벤트</param>
    private void HandleRoomChanged(DestructionRoomChangedEvent e)
    {
        label.gameObject.SetActive(e.IsInside);
    }
}
