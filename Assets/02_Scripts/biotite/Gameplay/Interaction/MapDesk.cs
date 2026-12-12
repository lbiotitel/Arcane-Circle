using GameEvents;
using UnityEngine;

// 던전 지도를 펼쳐 둔 책상, F로 상호작용하면 던전 지도를 열어 달라고 요청한다
public class MapDesk : MonoBehaviour, IInteractable
{
    public string PromptText => "던전 지도";

    /// <summary>던전 지도 열기 요청을 보낸다.</summary>
    public void Interact()
    {
        Managers.Event.Publish(new DungeonMapOpenRequestedEvent());
    }
}
